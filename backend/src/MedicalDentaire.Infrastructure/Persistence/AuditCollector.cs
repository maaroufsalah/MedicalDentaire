using System.Text.Json;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Audit;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace MedicalDentaire.Infrastructure.Persistence;

/// <summary>
/// Builds the automatic audit trail: one row per changed auditable entity (before/after of the
/// modified columns), written in the same transaction as the change. Explicit business events
/// queued through <see cref="IAuditTrail"/> are flushed at the same time.
/// </summary>
public sealed class AuditCollector(IHttpContextAccessor httpContextAccessor) : IAuditTrail
{
    private static readonly HashSet<string> Redacted = new(StringComparer.Ordinal)
    {
        nameof(User.PasswordHash), nameof(User.SecurityStamp), nameof(User.ConcurrencyStamp), "ConsumerSecret", "TokenHash", "PasswordProtected",
    };

    private static readonly HashSet<string> Ignored = new(StringComparer.Ordinal)
    {
        nameof(IAuditable.CreatedAt), nameof(IAuditable.CreatedBy), nameof(IAuditable.UpdatedAt), nameof(IAuditable.UpdatedBy),
    };

    private readonly List<(string Action, string EntityType, Guid? EntityId, object? Details)> _pending = [];

    public void Record(string action, string entityType, Guid? entityId, object? details = null) =>
        _pending.Add((action, entityType, entityId, details));

    internal void Collect(DbContext context, ICurrentUser currentUser, ITenantContext tenantContext)
    {
        var http = httpContextAccessor.HttpContext;
        var ip = http?.Connection.RemoteIpAddress?.ToString();
        var userAgent = http?.Request.Headers.UserAgent.ToString();
        var now = DateTime.UtcNow;
        var logs = new List<AuditLog>();

        foreach (var entry in context.ChangeTracker.Entries()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                     .Where(e => e.Entity is IAuditable or User or Role)
                     .ToList())
        {
            var tenantId = (entry.Entity as ITenantOwned)?.TenantId ?? tenantContext.TenantId;
            if (tenantId is null || tenantId == Guid.Empty) continue;

            var changes = Describe(entry);
            if (entry.State == EntityState.Modified && changes.Count == 0) continue;

            logs.Add(new AuditLog
            {
                TenantId = tenantId.Value,
                UserId = currentUser.UserId,
                Action = entry.State switch
                {
                    EntityState.Added => "Created",
                    EntityState.Deleted => "Deleted",
                    _ => entry.Entity is ISoftDeletable { IsDeleted: true } ? "Deleted" : "Updated",
                },
                EntityType = entry.Entity.GetType().Name,
                EntityId = entry.Property("Id").CurrentValue?.ToString(),
                Changes = JsonSerializer.Serialize(changes),
                Ip = ip,
                UserAgent = Truncate(userAgent),
                At = now,
            });
        }

        foreach (var (action, entityType, entityId, details) in _pending)
        {
            var tenantId = tenantContext.TenantId;
            if (tenantId is null) continue;
            logs.Add(new AuditLog
            {
                TenantId = tenantId.Value,
                UserId = currentUser.UserId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId?.ToString(),
                Changes = details is null ? null : JsonSerializer.Serialize(details),
                Ip = ip,
                UserAgent = Truncate(userAgent),
                At = now,
            });
        }

        _pending.Clear();
        context.Set<AuditLog>().AddRange(logs);
    }

    private static Dictionary<string, object?> Describe(EntityEntry entry)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in entry.Properties)
        {
            var name = property.Metadata.Name;
            if (Ignored.Contains(name)) continue;
            var redacted = Redacted.Contains(name);
            switch (entry.State)
            {
                case EntityState.Added:
                    if (property.CurrentValue is not null) result[name] = redacted ? "***" : property.CurrentValue;
                    break;
                case EntityState.Deleted:
                    result[name] = redacted ? "***" : property.OriginalValue;
                    break;
                case EntityState.Modified when property.IsModified && !Equals(property.OriginalValue, property.CurrentValue):
                    result[name] = redacted
                        ? "***"
                        : new { from = property.OriginalValue, to = property.CurrentValue };
                    break;
            }
        }

        return result;
    }

    private static string? Truncate(string? value) => value is { Length: > 300 } ? value[..300] : value;
}
