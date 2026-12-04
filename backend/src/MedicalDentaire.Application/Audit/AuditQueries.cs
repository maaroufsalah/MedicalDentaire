using System.Linq.Expressions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Accounting;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Audit;
using MedicalDentaire.Domain;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Audit;

/// <summary>One journal entry, structured: the screen turns it into a sentence in the reader's language.</summary>
public sealed record AuditEntryDto(
    Guid Id,
    DateTime At,
    Guid? UserId,
    string? UserName,
    string? UserRole,
    string Module,
    string Kind,
    string Action,
    string EntityType,
    string? EntityId,
    string? EntityLabel,
    string? ParentType,
    string? ParentId,
    string? ParentLabel,
    AuditPayload? Payload,
    string? Ip);

public sealed record AuditFilter(Guid? UserId = null, string? Module = null, string? Kind = null, string? Document = null, DateOnly? From = null, DateOnly? To = null);

/// <summary>Journal d'activité (Settings): every action of the tenant, filtered and paged on the server.</summary>
public sealed record ListAuditLogs(PageRequest Page, AuditFilter Filter) : IQuery<PagedResult<AuditEntryDto>>;

/// <summary>Same filters as the list, without paging (capped), for the Excel export.</summary>
public sealed record ExportAuditLogs(PageRequest Page, AuditFilter Filter) : IQuery<IReadOnlyList<AuditEntryDto>>;

/// <summary>« Historique » tab of a record or document page: its own entries and those of the records it owns.</summary>
public sealed record GetEntityHistory(IReadOnlyList<string> EntityTypes, Guid Id, PageRequest Page) : IQuery<PagedResult<AuditEntryDto>>;

public sealed record AuditActor(Guid Id, string Name);

/// <summary>People who appear in the journal (filter list), including users deactivated since.</summary>
public sealed record ListAuditActors : IQuery<IReadOnlyList<AuditActor>>;

/// <summary>
/// Writes rows the screen has already rendered in the reader's language as an Excel sheet (shared Excel writer), so the
/// export reads exactly like the journal on screen. Holds no data of its own: the rows come from the tenant's list.
/// </summary>
public sealed record RenderJournalSheet(string Title, string FileName, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string?>> Rows) : IQuery<DocumentFile>;

internal sealed class AuditQueryHandlers(IAppDbContext db, IReportSpreadsheet spreadsheet)
    : IQueryHandler<ListAuditLogs, PagedResult<AuditEntryDto>>, IQueryHandler<ExportAuditLogs, IReadOnlyList<AuditEntryDto>>,
        IQueryHandler<GetEntityHistory, PagedResult<AuditEntryDto>>, IQueryHandler<ListAuditActors, IReadOnlyList<AuditActor>>,
        IQueryHandler<RenderJournalSheet, DocumentFile>
{
    private static readonly Dictionary<string, Expression<Func<AuditLog, object?>>> Sortable = new(StringComparer.OrdinalIgnoreCase)
    {
        ["at"] = a => a.At,
        ["user"] = a => a.UserName,
        ["module"] = a => a.Module,
        ["action"] = a => a.Kind,
        ["document"] = a => a.EntityLabel,
    };

    public async Task<PagedResult<AuditEntryDto>> Handle(ListAuditLogs q, CancellationToken ct)
    {
        var query = Sorted(Filtered(q.Filter, q.Page.Like), q.Page);
        var total = await query.CountAsync(ct);
        var rows = await query.Skip((q.Page.SafePage - 1) * q.Page.SafePageSize).Take(q.Page.SafePageSize).ToListAsync(ct);
        return new PagedResult<AuditEntryDto>(rows.Select(ToDto).ToList(), total, q.Page.SafePage, q.Page.SafePageSize);
    }

    public async Task<IReadOnlyList<AuditEntryDto>> Handle(ExportAuditLogs q, CancellationToken ct)
    {
        var rows = await Sorted(Filtered(q.Filter, q.Page.Like), q.Page).Take(AuditRules.ExportLimit).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<PagedResult<AuditEntryDto>> Handle(GetEntityHistory q, CancellationToken ct)
    {
        var id = q.Id.ToString();
        var types = q.EntityTypes.ToList();
        var query = db.AuditLogs.AsNoTracking()
            .Where(a => (a.EntityId == id && types.Contains(a.EntityType)) || (a.ParentId == id && a.ParentType != null && types.Contains(a.ParentType)))
            .OrderByDescending(a => a.At).ThenByDescending(a => a.Id);
        var total = await query.CountAsync(ct);
        var rows = await query.Skip((q.Page.SafePage - 1) * q.Page.SafePageSize).Take(q.Page.SafePageSize).ToListAsync(ct);
        return new PagedResult<AuditEntryDto>(rows.Select(ToDto).ToList(), total, q.Page.SafePage, q.Page.SafePageSize);
    }

    public async Task<IReadOnlyList<AuditActor>> Handle(ListAuditActors q, CancellationToken ct)
    {
        var actors = await db.AuditLogs.AsNoTracking().Where(a => a.UserId != null)
            .GroupBy(a => a.UserId!.Value)
            .Select(g => new { Id = g.Key, Name = g.OrderByDescending(a => a.At).Select(a => a.UserName).FirstOrDefault() })
            .ToListAsync(ct);
        return actors.Select(a => new AuditActor(a.Id, a.Name ?? "—")).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public Task<DocumentFile> Handle(RenderJournalSheet q, CancellationToken ct)
    {
        if (q.Headers.Count is 0 or > 20) throw new DomainException("EXPORT_INVALID", "Between 1 and 20 columns.");
        if (q.Rows.Count > AuditRules.ExportLimit) throw new DomainException("EXPORT_TOO_LARGE", $"At most {AuditRules.ExportLimit} rows.");
        var rows = q.Rows.Select(r => r.Take(q.Headers.Count).Select(c => (object?)Clip(c)).ToArray()).ToList();
        var sheet = new ReportSheet(Clip(q.Title, 31) ?? "Export", Clip(q.Title, 200) ?? "", [], q.Headers.Select(h => new ReportColumn(Clip(h, 100) ?? "")).ToList(), rows);
        var name = new string((q.FileName ?? "export").Where(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_').Take(80).ToArray());
        return Task.FromResult(new DocumentFile(spreadsheet.Write([sheet]), (name.Length == 0 ? "export" : name) + ".xlsx"));
    }

    private static string? Clip(string? value, int max = 4000) => value is not null && value.Length > max ? value[..max] : value;

    private IQueryable<AuditLog> Filtered(AuditFilter f, string? like)
    {
        var query = db.AuditLogs.AsNoTracking();
        if (f.UserId is { } userId) query = query.Where(a => a.UserId == userId);
        if (!string.IsNullOrWhiteSpace(f.Module)) query = query.Where(a => a.Module == f.Module);
        if (!string.IsNullOrWhiteSpace(f.Kind)) query = query.Where(a => a.Kind == f.Kind);
        if (f.From is { } from)
        {
            var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(a => a.At >= fromUtc);
        }

        if (f.To is { } to)
        {
            var toUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(a => a.At < toUtc);
        }

        if (!string.IsNullOrWhiteSpace(f.Document))
        {
            var doc = new PageRequest(Q: f.Document).Like!;
            query = query.Where(a => (a.EntityLabel != null && EF.Functions.ILike(a.EntityLabel, doc)) || (a.ParentLabel != null && EF.Functions.ILike(a.ParentLabel, doc)));
        }

        if (like is not null)
        {
            query = query.Where(a => (a.EntityLabel != null && EF.Functions.ILike(a.EntityLabel, like))
                                     || (a.ParentLabel != null && EF.Functions.ILike(a.ParentLabel, like))
                                     || (a.UserName != null && EF.Functions.ILike(a.UserName, like))
                                     || (a.UserRole != null && EF.Functions.ILike(a.UserRole, like))
                                     || (a.Ip != null && EF.Functions.ILike(a.Ip, like)));
        }

        return query;
    }

    private static IQueryable<AuditLog> Sorted(IQueryable<AuditLog> query, PageRequest page)
    {
        var sorted = (IOrderedQueryable<AuditLog>)query.SortBy(page, Sortable, "at", defaultDescending: true);
        return sorted.ThenByDescending(a => a.At).ThenByDescending(a => a.Id);
    }

    private static AuditEntryDto ToDto(AuditLog a) => new(
        a.Id, a.At, a.UserId, a.UserName, a.UserRole, a.Module, a.Kind, a.Action, a.EntityType, a.EntityId, a.EntityLabel,
        a.ParentType, a.ParentId, a.ParentLabel, AuditPayload.TryParse(a.Changes), a.Ip);
}
