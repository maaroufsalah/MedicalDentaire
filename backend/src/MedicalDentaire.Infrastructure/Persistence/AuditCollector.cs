using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Audit;
using MedicalDentaire.Domain.Audit;
using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Stock;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace MedicalDentaire.Infrastructure.Persistence;

/// <summary>
/// Builds the activity journal in the same transaction as the change it describes. One row per business record touched
/// by a SaveChanges: its lines (order lines, allocations, contacts…) are folded into the row of their document instead of
/// getting rows of their own, and an explicit event queued through <see cref="IAuditTrail"/> for the same record is merged
/// into that row (no double entry). Everything the journal needs to render later is snapshotted now: actor name and
/// role, document number or record name, field values already resolved to names, and the stock movements a validation
/// produced (quantity, product, lot, location).
/// </summary>
public sealed class AuditCollector(IHttpContextAccessor httpContextAccessor) : IAuditTrail
{
    /// <summary>Technical or derived columns that never make a business change on their own.</summary>
    private static readonly HashSet<string> Ignored = new(StringComparer.Ordinal)
    {
        "Id", "TenantId", nameof(IAuditable.CreatedAt), nameof(IAuditable.CreatedBy), nameof(IAuditable.UpdatedAt), nameof(IAuditable.UpdatedBy),
        nameof(ISoftDeletable.IsDeleted), nameof(ISoftDeletable.DeletedAt), nameof(ISoftDeletable.DeletedBy), "Version", "Position",
        nameof(ProductVariant.AverageCost), nameof(User.ConcurrencyStamp), nameof(User.SecurityStamp), nameof(User.NormalizedEmail),
        nameof(User.NormalizedUserName), nameof(Role.NormalizedName), nameof(User.AccessFailedCount), nameof(User.LockoutEnd), nameof(User.LockoutEnabled),
        nameof(User.EmailConfirmed), nameof(User.PhoneNumberConfirmed), nameof(User.TwoFactorEnabled), "LastLoginAt", "TotalHt", "TotalTax",
    };

    /// <summary>Changed but never shown (the journal says « modifié », without values).</summary>
    private static readonly HashSet<string> Secret = new(StringComparer.Ordinal)
    {
        nameof(User.PasswordHash), "ConsumerSecret", "TokenHash", "PasswordProtected", "SmtpPassword", "Password",
    };

    /// <summary>Rows that are not business records: counters, caches, queues, the journals themselves.</summary>
    private static readonly HashSet<string> Skipped = new(StringComparer.Ordinal)
    {
        nameof(AuditLog), nameof(StockMovement), nameof(StockLevel), nameof(StockReservation), nameof(OutboxMessage), nameof(RefreshToken),
        "DocumentSequence", "FileObject", "OutboundEmail", "OutboundEmailAttachment", "OutboundEmailDocument", "GoodsReceiptLineSerial",
        "ShipmentEvent", "Tenant", "TenantDomain", "ContactRequest",
    };

    /// <summary>Created by the system as a side effect of a validation (shown through the validation's lines instead).</summary>
    private static readonly HashSet<string> SystemCreated = new(StringComparer.Ordinal) { nameof(Lot), nameof(SerialNumber) };

    private static readonly string[] LabelProperties = ["Number", "Name", "FullName", "LotNumber", "Code", "Sku", "Serial", "Email", "Label", "Permission", "Title", "City"];

    private static readonly ConcurrentDictionary<IEntityType, IForeignKey[]> Ownership = new();

    private readonly List<(string Action, string EntityType, Guid? EntityId, object? Details)> _pending = [];
    private readonly List<StockMovement> _movements = [];
    private readonly Dictionary<(Type, Guid), Resolved> _labels = [];
    private (Guid? UserId, string? Name, string? Role)? _actor;

    public void Record(string action, string entityType, Guid? entityId, object? details = null) =>
        _pending.Add((action, entityType, entityId, details));

    private sealed record Resolved(string? Label, string TypeName, string? Unit = null);

    private sealed class Row
    {
        public required string EntityType { get; set; }
        public required Type? ClrType { get; set; }
        public string? EntityId { get; init; }
        public string? Label { get; set; }
        public required string Action { get; set; }
        public required string Kind { get; set; }
        public string? ParentType { get; set; }
        public string? ParentId { get; set; }
        public string? ParentLabel { get; set; }
        public List<AuditFieldChange> Fields { get; } = [];
        public List<AuditLineChange> Lines { get; } = [];
        public int LinesTotal { get; set; }
        public Dictionary<string, string?> Details { get; } = new(StringComparer.Ordinal);
        public bool Dropped { get; set; }
    }

    internal async Task CollectAsync(AppDbContext context, ICurrentUser currentUser, ITenantContext tenantContext, CancellationToken ct)
    {
        var tenantId = tenantContext.TenantId;
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
        _movements.AddRange(entries.Where(e => e is { State: EntityState.Added, Entity: StockMovement }).Select(e => (StockMovement)e.Entity));

        var audited = entries.Where(e => e.Entity is ITenantOwned && (e.Entity is IAuditable or User or Role or RolePermission))
            .Where(e => !Skipped.Contains(e.Entity.GetType().Name))
            .Where(e => !(e.State == EntityState.Added && SystemCreated.Contains(e.Entity.GetType().Name)))
            .ToList();
        if (audited.Count == 0 && _pending.Count == 0 && !UserRoleEntries(context).Any()) return;
        if (tenantId is null || tenantId == Guid.Empty)
        {
            tenantId = audited.Select(e => ((ITenantOwned)e.Entity).TenantId).FirstOrDefault(t => t != Guid.Empty);
            if (tenantId is null || tenantId == Guid.Empty)
            {
                _pending.Clear();
                return;
            }
        }

        await ResolveLabelsAsync(context, audited, ct);

        var rows = new List<Row>();
        var byId = new Dictionary<string, Row>(StringComparer.Ordinal);
        var foldedInto = new Dictionary<string, Row>(StringComparer.Ordinal);

        // 1. Records (documents, products, partners…): one row each.
        foreach (var entry in audited)
        {
            var (fk, folded) = OwnershipOf(entry);
            if (folded) continue;
            var fields = Describe(entry);
            var row = new Row
            {
                EntityType = entry.Entity.GetType().Name,
                ClrType = entry.Entity.GetType(),
                EntityId = IdOf(entry),
                Label = LabelOf(entry.Entity),
                Action = "Updated",
                Kind = AuditKinds.Update,
            };
            row.Fields.AddRange(fields);
            if (entry.State == EntityState.Added)
            {
                (row.Action, row.Kind) = ("Created", AuditKinds.Create);
            }
            else if (entry.State == EntityState.Deleted || entry.Entity is ISoftDeletable { IsDeleted: true } && fields.Any(f => f.Name == nameof(ISoftDeletable.IsDeleted)))
            {
                (row.Action, row.Kind) = ("Deleted", AuditKinds.Delete);
            }
            else if (fields.Any(f => f.Name == "Status"))
            {
                (row.Action, row.Kind) = ("StatusChanged", AuditKinds.Status);
            }

            if (fk is not null && ForeignKeyValue(entry, fk) is { } parentId)
            {
                var parent = Lookup(fk.PrincipalEntityType.ClrType, parentId);
                row.ParentType = parent?.TypeName ?? fk.PrincipalEntityType.ClrType.Name;
                row.ParentId = parentId.ToString();
                row.ParentLabel = parent?.Label;
            }

            rows.Add(row);
            if (row.EntityId is not null) byId[row.EntityId] = row;
        }

        // 2. Lines: folded into their document's row (created when only a line changed).
        foreach (var entry in audited)
        {
            var (fk, folded) = OwnershipOf(entry);
            if (!folded || fk is null || ForeignKeyValue(entry, fk) is not { } parentId) continue;
            var key = parentId.ToString();
            if (!byId.TryGetValue(key, out var parent))
            {
                var resolved = Lookup(fk.PrincipalEntityType.ClrType, parentId);
                var tracked = context.ChangeTracker.Entries().FirstOrDefault(e => e.Metadata.FindProperty("Id") is not null && Equals(e.Property("Id").CurrentValue, parentId));
                parent = new Row
                {
                    EntityType = tracked?.Entity.GetType().Name ?? resolved?.TypeName ?? fk.PrincipalEntityType.ClrType.Name,
                    ClrType = tracked?.Entity.GetType() ?? fk.PrincipalEntityType.ClrType,
                    EntityId = key,
                    Label = tracked is not null ? LabelOf(tracked.Entity) : resolved?.Label,
                    Action = "Updated",
                    Kind = AuditKinds.Update,
                };
                rows.Add(parent);
                byId[key] = parent;
            }

            if (IdOf(entry) is { } lineId) foldedInto[lineId] = parent;
            var line = LineOf(entry);
            if (line is null) continue;
            parent.LinesTotal++;
            if (parent.Lines.Count < AuditRules.MaxLines) parent.Lines.Add(line);
        }

        // Role assignments (Identity link rows, no tenant column): lines of the user's row.
        foreach (var link in UserRoleEntries(context))
        {
            var key = link.Entity.UserId.ToString();
            if (!byId.TryGetValue(key, out var user))
            {
                user = new Row
                {
                    EntityType = nameof(User), ClrType = typeof(User), EntityId = key, Label = Lookup(typeof(User), link.Entity.UserId)?.Label,
                    Action = "Updated", Kind = AuditKinds.Update,
                };
                rows.Add(user);
                byId[key] = user;
            }

            user.LinesTotal++;
            user.Lines.Add(new AuditLineChange(link.State == EntityState.Added ? "added" : "removed", Lookup(typeof(Role), link.Entity.RoleId)?.Label, "role"));
        }

        // 3. Explicit business events: merged into the row of the same record, else a row of their own.
        foreach (var (action, entityType, entityId, details) in _pending)
        {
            var key = entityId?.ToString();
            Row? row = null;
            if (key is not null && (byId.TryGetValue(key, out row) || foldedInto.TryGetValue(key, out row)))
            {
                if (!AuditRules.RestatesCrud(action))
                {
                    row.Action = action;
                    var kind = AuditRules.KindOf(action);
                    if (kind != AuditKinds.Other || row.Kind is AuditKinds.Update) row.Kind = kind;
                }
            }
            else
            {
                var clr = context.Model.GetEntityTypes().FirstOrDefault(t => t.ClrType.Name == entityType)?.ClrType;
                var tracked = key is null ? null : context.ChangeTracker.Entries().FirstOrDefault(e => e.Metadata.FindProperty("Id") is not null && Equals(e.Property("Id").CurrentValue, entityId));
                row = new Row
                {
                    EntityType = entityType,
                    ClrType = tracked?.Entity.GetType() ?? clr,
                    EntityId = key,
                    Label = tracked is not null ? LabelOf(tracked.Entity) : null,
                    Action = action,
                    Kind = AuditRules.KindOf(action),
                };

                // Same-type rows of this save without an id of their own (bulk settings saves): become its lines.
                if (key is null)
                {
                    foreach (var same in rows.Where(r => r.EntityType == entityType && !r.Dropped).ToList())
                    {
                        same.Dropped = true;
                        row.LinesTotal++;
                        if (row.Lines.Count < AuditRules.MaxLines) row.Lines.Add(new AuditLineChange(OpOf(same.Kind), same.Label, Fields: same.Fields));
                    }
                }

                rows.Add(row);
                if (key is not null) byId[key] = row;
            }

            foreach (var (name, value) in Flatten(details)) row.Details.TryAdd(name, value);
            if (row.Label is null && row.Details.TryGetValue("Number", out var number)) row.Label = number;
            if (row.Label is null && row.Details.TryGetValue("Name", out var named)) row.Label = named;
        }

        _pending.Clear();

        // 4. Stock movements a validation produced (posted earlier in the same unit of work): its line summary.
        if (_movements.Count > 0)
        {
            await ResolveMovementLabelsAsync(context, ct);
            foreach (var row in rows.Where(r => r.EntityId is not null))
            {
                var produced = _movements.Where(m => m.SourceDocumentId.ToString() == row.EntityId).ToList();
                if (produced.Count == 0) continue;
                _movements.RemoveAll(produced.Contains);
                foreach (var m in produced)
                {
                    row.LinesTotal++;
                    if (row.Lines.Count >= AuditRules.MaxLines) continue;
                    var variant = Lookup(typeof(ProductVariant), m.VariantId);
                    var signed = m.FromLocationId is not null && m.ToLocationId is null ? -m.Quantity : m.Quantity;
                    var quantity = (m.FromLocationId is null ? "+" : "") + Invariant(signed);
                    if (m.FromLocationId is not null && m.ToLocationId is not null) quantity = Invariant(m.Quantity);
                    row.Lines.Add(new AuditLineChange("moved", variant?.Label, m.Type.ToString(), quantity, variant?.Unit,
                        m.LotId is { } lot ? Lookup(typeof(Lot), lot)?.Label : null,
                        Lookup(typeof(Location), m.FromLocationId ?? m.ToLocationId ?? Guid.Empty)?.Label,
                        m.FromLocationId is not null && m.ToLocationId is { } to ? Lookup(typeof(Location), to)?.Label : null));
                }
            }
        }

        var actor = await ActorAsync(context, currentUser, ct);
        var http = httpContextAccessor.HttpContext;
        var ip = http?.Connection.RemoteIpAddress?.ToString();
        var userAgent = http?.Request.Headers.UserAgent.ToString();
        var now = DateTime.UtcNow;
        foreach (var row in rows.Where(r => !r.Dropped))
        {
            if (row.Kind == AuditKinds.Update && row.Action == "Updated" && row.Fields.Count == 0 && row.Lines.Count == 0 && row.Details.Count == 0) continue;
            context.Set<AuditLog>().Add(new AuditLog
            {
                TenantId = tenantId.Value,
                UserId = actor.UserId,
                UserName = Truncate(actor.Name, 200),
                UserRole = Truncate(actor.Role, 200),
                Action = row.Action,
                Kind = row.Kind,
                Module = AuditRules.ModuleOf(row.ClrType),
                EntityType = row.EntityType,
                EntityId = row.EntityId,
                EntityLabel = Truncate(row.Label, 300),
                ParentType = row.ParentType,
                ParentId = row.ParentId,
                ParentLabel = Truncate(row.ParentLabel, 300),
                Changes = new AuditPayload(row.Fields, row.Lines, row.LinesTotal, row.Details.Count == 0 ? null : row.Details).Serialize(),
                Ip = ip,
                UserAgent = Truncate(userAgent, 300),
                At = now,
            });
        }
    }

    // ---------- Structure ----------

    /// <summary>
    /// Aggregate membership from the EF model: a foreign key whose principal lists this entity in a collection makes it part
    /// of that principal (a contact belongs to the customer or the supplier whose key it carries). Lines are folded into the
    /// principal's row; soft-deletable members (product variants, locations) keep rows of their own, linked to the
    /// principal so its history shows them.
    /// </summary>
    private static (IForeignKey? Fk, bool Folded) OwnershipOf(EntityEntry entry)
    {
        var candidates = Ownership.GetOrAdd(entry.Metadata, t => t.GetForeignKeys()
            .Where(f => f.PrincipalToDependent is { IsCollection: true } && f.PrincipalEntityType != t)
            .OrderBy(f => f.DeleteBehavior is DeleteBehavior.Cascade or DeleteBehavior.ClientCascade ? 0 : 1)
            .ToArray());
        var fk = candidates.FirstOrDefault(f => ForeignKeyValue(entry, f) is not null);
        return fk is null ? (null, false) : (fk, !typeof(ISoftDeletable).IsAssignableFrom(entry.Metadata.ClrType));
    }

    private static Guid? ForeignKeyValue(EntityEntry entry, IForeignKey fk)
    {
        // Last property: composite tenant keys (D142) are (TenantId, XId).
        var property = entry.Property(fk.Properties[^1].Name);
        var value = entry.State == EntityState.Deleted ? property.OriginalValue : property.CurrentValue;
        return value is Guid g && g != Guid.Empty ? g : null;
    }

    private List<AuditFieldChange> Describe(EntityEntry entry)
    {
        var result = new List<AuditFieldChange>();
        foreach (var property in entry.Properties)
        {
            var meta = property.Metadata;
            var name = meta.Name;
            if (meta.IsShadowProperty() || Ignored.Contains(name)) continue;
            if (name == nameof(ISoftDeletable.IsDeleted)) continue;
            var clr = Nullable.GetUnderlyingType(meta.ClrType) ?? meta.ClrType;
            if (clr == typeof(DateTime) || clr == typeof(DateTimeOffset) || clr == typeof(byte[])) continue;
            var fk = meta.GetContainingForeignKeys().FirstOrDefault();
            if (clr == typeof(Guid) && fk is null) continue;
            var type = Secret.Contains(name) ? "secret" : fk is not null ? "ref" : TypeOf(name, clr);

            switch (entry.State)
            {
                case EntityState.Added when property.CurrentValue is not null && type != "secret":
                    result.Add(new AuditFieldChange(name, type, null, Format(property.CurrentValue, fk)));
                    break;
                case EntityState.Modified when property.IsModified && !Equals(property.OriginalValue, property.CurrentValue):
                    result.Add(type == "secret"
                        ? new AuditFieldChange(name, type, null, null)
                        : new AuditFieldChange(name, type, Format(property.OriginalValue, fk), Format(property.CurrentValue, fk)));
                    break;
            }
        }

        // Soft delete shows as a deletion, not as a field change.
        if (entry.State == EntityState.Modified && entry.Entity is ISoftDeletable { IsDeleted: true }
            && entry.Property(nameof(ISoftDeletable.IsDeleted)) is { IsModified: true, OriginalValue: false })
        {
            result.Add(new AuditFieldChange(nameof(ISoftDeletable.IsDeleted), "bool", "false", "true"));
        }

        return result;
    }

    private AuditLineChange? LineOf(EntityEntry entry)
    {
        var entity = entry.Entity;
        var op = entry.State switch { EntityState.Added => "added", EntityState.Deleted => "removed", _ => "updated" };
        List<AuditFieldChange>? fields = null;
        if (op == "updated")
        {
            fields = Describe(entry);
            if (fields.Count == 0) return null;
        }

        string? label = null, unit = null, kind = null;
        if (Get(entity, "VariantId") is Guid variantId && Lookup(typeof(ProductVariant), variantId) is { } variant)
        {
            (label, unit) = (variant.Label, variant.Unit);
        }

        label ??= LabelOf(entity);
        if (entity is RolePermission) kind = "permission";
        var quantity = entity.GetType().GetProperties()
            .Where(p => p.PropertyType == typeof(decimal) && p.Name.EndsWith("Quantity", StringComparison.Ordinal) && !p.Name.StartsWith("Expected", StringComparison.Ordinal))
            .OrderBy(p => p.Name == "Quantity" ? 0 : p.Name is "ReceivedQuantity" or "CountedQuantity" ? 1 : 2)
            .Select(p => (decimal?)p.GetValue(entity)).FirstOrDefault();
        var lot = Get(entity, "LotNumber") as string ?? (Get(entity, "LotId") is Guid lotId ? Lookup(typeof(Lot), lotId)?.Label : null);
        var location = Get(entity, "LocationId") is Guid locationId ? Lookup(typeof(Location), locationId)?.Label : null;
        return new AuditLineChange(op, label, kind, op == "updated" || quantity is null ? null : Invariant(quantity.Value), unit, lot, location, Fields: fields);
    }

    private static IEnumerable<EntityEntry<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>> UserRoleEntries(AppDbContext context) =>
        context.ChangeTracker.Entries<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>().Where(e => e.State is EntityState.Added or EntityState.Deleted);

    private static string? IdOf(EntityEntry entry) => entry.Metadata.FindProperty("Id") is null ? null : entry.Property("Id").CurrentValue?.ToString();

    private static string OpOf(string kind) => kind switch { AuditKinds.Create => "added", AuditKinds.Delete => "removed", _ => "updated" };

    private static string TypeOf(string name, Type clr)
    {
        if (clr.IsEnum) return "enum:" + clr.Name;
        if (clr == typeof(bool)) return "bool";
        if (clr == typeof(DateOnly)) return "date";
        if (clr == typeof(int) || clr == typeof(long) || clr == typeof(short)) return "number";
        if (clr == typeof(decimal))
        {
            if (name.Contains("Percent", StringComparison.Ordinal) || name.EndsWith("Rate", StringComparison.Ordinal)) return "percent";
            if (name.Contains("Quantity", StringComparison.Ordinal) || name.EndsWith("Stock", StringComparison.Ordinal) || name.EndsWith("Qty", StringComparison.Ordinal)) return "qty";
            return "money";
        }

        return "text";
    }

    private string? Format(object? value, IForeignKey? fk)
    {
        if (value is null) return null;
        if (fk is not null && value is Guid id) return Lookup(fk.PrincipalEntityType.ClrType, id)?.Label;
        return value switch
        {
            decimal d => Invariant(d),
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            bool b => b ? "true" : "false",
            Enum e => e.ToString(),
            string s => s.Length > 300 ? s[..300] + "…" : s,
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
    }

    private static string Invariant(decimal d) => d.ToString("0.############", CultureInfo.InvariantCulture);

    private static object? Get(object entity, string property) => entity.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance)?.GetValue(entity);

    private string? LabelOf(object entity)
    {
        if (entity is ProductVariant v)
        {
            var product = v.Product?.Name ?? Lookup(typeof(Product), v.ProductId)?.Label;
            return string.IsNullOrWhiteSpace(v.Name) ? product ?? v.Sku : $"{product} — {v.Name}";
        }

        if (entity is Location location)
        {
            var warehouse = location.Warehouse?.Name ?? Lookup(typeof(Warehouse), location.WarehouseId)?.Label;
            return warehouse is null ? location.Code : $"{warehouse} / {location.Code}";
        }

        foreach (var name in LabelProperties)
        {
            if (Get(entity, name) is string { Length: > 0 } s) return s;
        }

        return null;
    }

    // ---------- Name resolution (batched: one query per referenced table) ----------

    private Resolved? Lookup(Type type, Guid id)
    {
        for (var t = type; t is not null && t != typeof(object); t = t.BaseType)
        {
            if (_labels.TryGetValue((t, id), out var found)) return found;
        }

        return null;
    }

    private async Task ResolveLabelsAsync(AppDbContext context, List<EntityEntry> audited, CancellationToken ct)
    {
        var wanted = new Dictionary<Type, HashSet<Guid>>();
        void Want(Type type, object? value)
        {
            if (value is not Guid id || id == Guid.Empty || Lookup(type, id) is not null) return;
            if (!wanted.TryGetValue(type, out var set)) wanted[type] = set = [];
            set.Add(id);
        }

        foreach (var entry in audited)
        {
            foreach (var property in entry.Properties)
            {
                if (property.Metadata.GetContainingForeignKeys().FirstOrDefault() is not { } fk) continue;
                Want(fk.PrincipalEntityType.ClrType, property.CurrentValue);
                if (entry.State != EntityState.Added) Want(fk.PrincipalEntityType.ClrType, property.OriginalValue);
            }

            var (owner, _) = OwnershipOf(entry);
            if (owner is not null) Want(owner.PrincipalEntityType.ClrType, ForeignKeyValue(entry, owner));
            Want(typeof(ProductVariant), Get(entry.Entity, "VariantId"));
            Want(typeof(Lot), Get(entry.Entity, "LotId"));
            Want(typeof(Location), Get(entry.Entity, "LocationId"));
            if (entry.Entity is ProductVariant pv) Want(typeof(Product), pv.ProductId);
            if (entry.Entity is Location loc) Want(typeof(Warehouse), loc.WarehouseId);
        }

        foreach (var pending in _pending.Where(p => p.EntityId is not null))
        {
            var clr = context.Model.GetEntityTypes().FirstOrDefault(t => t.ClrType.Name == pending.EntityType)?.ClrType;
            if (clr is not null) Want(clr, pending.EntityId);
        }

        foreach (var link in UserRoleEntries(context))
        {
            Want(typeof(Role), link.Entity.RoleId);
            Want(typeof(User), link.Entity.UserId);
        }

        await LoadAsync(context, wanted, ct);
    }

    private async Task ResolveMovementLabelsAsync(AppDbContext context, CancellationToken ct)
    {
        var wanted = new Dictionary<Type, HashSet<Guid>>();
        void Want(Type type, Guid? id)
        {
            if (id is not { } g || g == Guid.Empty || Lookup(type, g) is not null) return;
            if (!wanted.TryGetValue(type, out var set)) wanted[type] = set = [];
            set.Add(g);
        }

        foreach (var m in _movements)
        {
            Want(typeof(ProductVariant), m.VariantId);
            Want(typeof(Lot), m.LotId);
            Want(typeof(Location), m.FromLocationId);
            Want(typeof(Location), m.ToLocationId);
        }

        await LoadAsync(context, wanted, ct);
    }

    private async Task LoadAsync(AppDbContext context, Dictionary<Type, HashSet<Guid>> wanted, CancellationToken ct)
    {
        // Rows created in this very save are not in the database yet: read them from the change tracker.
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Metadata.FindProperty("Id") is null || entry.Property("Id").CurrentValue is not Guid id) continue;
            foreach (var (type, ids) in wanted)
            {
                // Variants and locations need joined names (product, unit, warehouse): from the database unless brand new.
                if (!type.IsInstanceOfType(entry.Entity) || !ids.Contains(id) || entry.Entity is ProductVariant or Location && entry.State != EntityState.Added) continue;
                _labels[(type, id)] = new Resolved(LabelOf(entry.Entity), entry.Entity.GetType().Name);
                ids.Remove(id);
            }
        }

        foreach (var (type, set) in wanted.Where(w => w.Value.Count > 0))
        {
            var ids = set.ToList();
            if (type == typeof(ProductVariant))
            {
                var variants = await context.Set<ProductVariant>().IgnoreQueryFilters([AppDbContext.SoftDeleteFilter]).AsNoTracking()
                    .Where(v => ids.Contains(v.Id))
                    .Select(v => new { v.Id, v.Name, v.Sku, Product = v.Product!.Name, Unit = v.Product.Unit!.Name })
                    .ToListAsync(ct);
                foreach (var v in variants)
                {
                    _labels[(type, v.Id)] = new Resolved(string.IsNullOrWhiteSpace(v.Name) ? v.Product : $"{v.Product} — {v.Name}", nameof(ProductVariant), v.Unit);
                }
            }
            else if (type == typeof(Location))
            {
                var locations = await context.Set<Location>().IgnoreQueryFilters([AppDbContext.SoftDeleteFilter]).AsNoTracking()
                    .Where(l => ids.Contains(l.Id)).Select(l => new { l.Id, l.Code, Warehouse = l.Warehouse!.Name }).ToListAsync(ct);
                foreach (var l in locations) _labels[(type, l.Id)] = new Resolved($"{l.Warehouse} / {l.Code}", nameof(Location));
            }
            else if (context.Model.FindEntityType(type) is not null)
            {
                var method = typeof(AuditCollector).GetMethod(nameof(LoadEntitiesAsync), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(type);
                var loaded = await (Task<List<object>>)method.Invoke(null, [context, ids, ct])!;
                foreach (var entity in loaded)
                {
                    if (Get(entity, "Id") is Guid id) _labels[(type, id)] = new Resolved(LabelOf(entity), entity.GetType().Name);
                }
            }
        }
    }

    private static async Task<List<object>> LoadEntitiesAsync<T>(AppDbContext context, List<Guid> ids, CancellationToken ct) where T : class =>
        (await context.Set<T>().IgnoreQueryFilters([AppDbContext.SoftDeleteFilter]).AsNoTracking()
            .Where(e => ids.Contains(EF.Property<Guid>(e, "Id"))).ToListAsync(ct)).Cast<object>().ToList();

    // ---------- Actor ----------

    /// <summary>Name and role of the actor now, kept on the row: renaming the user or the role later does not rewrite history.</summary>
    private async Task<(Guid? UserId, string? Name, string? Role)> ActorAsync(AppDbContext context, ICurrentUser currentUser, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (_actor is { } known && known.UserId == userId) return known;
        if (userId is null) return (_actor = (null, null, null)).Value;
        var name = await context.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(ct);
        var roles = await (from ur in context.UserRoles.AsNoTracking()
                           join r in context.Roles.IgnoreQueryFilters().AsNoTracking() on ur.RoleId equals r.Id
                           where ur.UserId == userId
                           orderby r.Name
                           select r.Name).ToListAsync(ct);
        return (_actor = (userId, name, roles.Count == 0 ? null : string.Join(", ", roles))).Value;
    }

    // ---------- Details of explicit events ----------

    /// <summary>Top-level simple values of an explicit event's details (ids and nested lists are left out).</summary>
    private static IEnumerable<(string Name, string? Value)> Flatten(object? details)
    {
        if (details is null) yield break;
        var element = JsonSerializer.SerializeToElement(details);
        if (element.ValueKind != JsonValueKind.Object) yield break;
        foreach (var p in element.EnumerateObject())
        {
            if (p.Name.EndsWith("Id", StringComparison.Ordinal) || p.Name.EndsWith("Ids", StringComparison.Ordinal)) continue;
            string? value = p.Value.ValueKind switch
            {
                JsonValueKind.String => p.Value.GetString(),
                JsonValueKind.Number => p.Value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null,
            };
            if (value is null) continue;
            if (Guid.TryParse(value, out _)) continue;
            yield return (p.Name, value.Length > 300 ? value[..300] + "…" : value);
        }
    }

    private static string? Truncate(string? value, int max) => value is not null && value.Length > max ? value[..max] : value;
}
