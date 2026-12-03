using System.Globalization;
using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Mail;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Mail;

/// <summary>One overdue invoice of Ventes → Relances, with its reminder state.</summary>
public sealed record DunningRow(Guid InvoiceId, string Number, Guid CustomerId, string CustomerName, string CustomerCode, bool HasEmail,
    DateOnly DocumentDate, DateOnly DueDate, int DaysOverdue, decimal TotalTtc, decimal Balance, int? LastLevel, DateTime? LastAt,
    int? SuggestedLevel, DateOnly? NextDate);

public sealed record DunningInvoice(Guid InvoiceId, string Number, DateOnly DueDate, int DaysOverdue, decimal Balance, int? LastLevel);

/// <summary>One reminder e-mail to prepare: a customer and its selected overdue invoices.</summary>
public sealed record DunningGroupDto(Guid CustomerId, string CustomerName, int Level, IReadOnlyList<string> To, IReadOnlyList<RecipientSuggestion> Suggestions,
    string Subject, string Body, IReadOnlyList<DunningInvoice> Invoices, decimal Total);

public sealed record DunningPreviewDto(bool Enabled, int Levels, IReadOnlyList<DunningGroupDto> Groups);

public sealed record DunningGroupInput(Guid CustomerId, IReadOnlyList<Guid> InvoiceIds, int Level, IReadOnlyList<string> To, IReadOnlyList<string>? Cc,
    string Subject, string Body);

public sealed record DunningSendResult(int Emails, int Invoices);

public sealed record DunningHistoryItem(MailHistoryItem Mail, IReadOnlyList<string> Invoices);

public sealed record GetDunningList(PageRequest Page, Guid? CustomerId, int? MinDays, int? Level, bool OnlySuggested) : IQuery<PagedResult<DunningRow>>;

/// <summary>Groups the selected invoices by customer and renders each reminder; <paramref name="Level"/> null = the suggested level.</summary>
public sealed record PreviewDunning(IReadOnlyList<Guid> InvoiceIds, int? Level, MailLanguage Language) : IQuery<DunningPreviewDto>;

public sealed record SendDunning(MailLanguage Language, bool AttachStatement, IReadOnlyList<DunningGroupInput> Groups) : ICommand<DunningSendResult>;

public sealed record GetCustomerDunningHistory(Guid CustomerId) : IQuery<IReadOnlyList<DunningHistoryItem>>;

internal sealed class PreviewDunningValidator : AbstractValidator<PreviewDunning>
{
    public PreviewDunningValidator()
    {
        RuleFor(x => x.InvoiceIds).NotEmpty().Must(i => i.Count <= 500);
        RuleFor(x => x.Level).InclusiveBetween(1, 5).When(x => x.Level is not null);
        RuleFor(x => x.Language).IsInEnum();
    }
}

internal sealed class SendDunningValidator : AbstractValidator<SendDunning>
{
    public SendDunningValidator()
    {
        RuleFor(x => x.Language).IsInEnum();
        RuleFor(x => x.Groups).NotEmpty().Must(g => g.Count <= 200);
        RuleForEach(x => x.Groups).ChildRules(g =>
        {
            g.RuleFor(x => x.InvoiceIds).NotEmpty();
            g.RuleFor(x => x.Level).InclusiveBetween(1, 5);
            g.RuleFor(x => x.Subject).NotEmpty().MaximumLength(300);
            g.RuleFor(x => x.Body).NotEmpty().MaximumLength(10000);
        });
    }
}

internal sealed class DunningHandlers(IAppDbContext db, ICurrentUser user, IAuditTrail audit, IDispatcher dispatcher)
    : IQueryHandler<GetDunningList, PagedResult<DunningRow>>, IQueryHandler<PreviewDunning, DunningPreviewDto>, ICommandHandler<SendDunning, DunningSendResult>,
        IQueryHandler<GetCustomerDunningHistory, IReadOnlyList<DunningHistoryItem>>
{
    private static readonly Dictionary<string, Func<DunningRow, object?>> Sortable = new(StringComparer.Ordinal)
    {
        ["number"] = r => r.Number, ["customer"] = r => r.CustomerName, ["dueDate"] = r => r.DueDate, ["daysOverdue"] = r => r.DaysOverdue,
        ["balance"] = r => r.Balance, ["lastAt"] = r => r.LastAt, ["suggestedLevel"] = r => r.SuggestedLevel,
    };

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public async Task<PagedResult<DunningRow>> Handle(GetDunningList q, CancellationToken ct)
    {
        var settings = await MailSettingsLoader.LoadAsync(db, ct);
        var invoices = Overdue();
        if (q.CustomerId is { } customerId) invoices = invoices.Where(i => i.CustomerId == customerId);
        if (q.Page.Like is { } like)
        {
            invoices = invoices.Where(i => EF.Functions.ILike(i.Number, like) || EF.Functions.ILike(i.Customer!.Name, like) || EF.Functions.ILike(i.Customer!.Code, like));
        }

        // The suggested level depends on the reminders already sent: computed in memory over the (bounded) set of overdue invoices.
        var rows = await RowsAsync(invoices, settings.DunningLevelDays, ct);
        IEnumerable<DunningRow> filtered = rows;
        if (q.MinDays is { } min) filtered = filtered.Where(r => r.DaysOverdue >= min);
        if (q.Level is { } level) filtered = filtered.Where(r => r.SuggestedLevel == level);
        if (q.OnlySuggested) filtered = filtered.Where(r => r.SuggestedLevel is not null);

        var key = q.Page.SortBy is not null && Sortable.ContainsKey(q.Page.SortBy) ? q.Page.SortBy : "daysOverdue";
        var descending = q.Page.SortBy is null || q.Page.Descending;
        var sorted = (descending ? filtered.OrderByDescending(Sortable[key]) : filtered.OrderBy(Sortable[key])).ThenBy(r => r.Number, StringComparer.Ordinal).ToList();
        var page = q.Page;
        return new PagedResult<DunningRow>(sorted.Skip((page.SafePage - 1) * page.SafePageSize).Take(page.SafePageSize).ToList(), sorted.Count, page.SafePage, page.SafePageSize);
    }

    public async Task<DunningPreviewDto> Handle(PreviewDunning q, CancellationToken ct)
    {
        var settings = await MailSettingsLoader.LoadAsync(db, ct);
        var levels = settings.DunningLevelDays.Count;
        var ids = q.InvoiceIds.Distinct().ToList();
        var rows = await RowsAsync(Overdue().Where(i => ids.Contains(i.Id)), settings.DunningLevelDays, ct);
        if (rows.Count == 0) throw new DomainException(MailErrors.DunningNothing, "None of the selected invoices is overdue anymore.");

        var groups = new List<DunningGroupDto>();
        foreach (var group in rows.GroupBy(r => r.CustomerId).OrderBy(g => g.First().CustomerName, StringComparer.CurrentCulture))
        {
            var list = group.OrderBy(r => r.DueDate).ToList();
            var level = Math.Clamp(q.Level ?? SuggestedGroupLevel(list), 1, levels);
            var (subject, body, total) = await RenderAsync(list, level, q.Language, ct);
            var suggestions = await MailRecipients.SuggestAsync(db, group.Key, false, ct);
            groups.Add(new DunningGroupDto(group.Key, list[0].CustomerName, level, MailRecipients.Default(suggestions), suggestions, subject, body,
                list.Select(r => new DunningInvoice(r.InvoiceId, r.Number, r.DueDate, r.DaysOverdue, r.Balance, r.LastLevel)).ToList(), total));
        }

        return new DunningPreviewDto(MailSettingsLoader.IsReady(settings), levels, groups);
    }

    public async Task<DunningSendResult> Handle(SendDunning c, CancellationToken ct)
    {
        var settings = await MailSettingsLoader.RequireSendableAsync(db, ct);
        var levels = settings.DunningLevelDays.Count;
        var language = c.Language == MailLanguage.Ar ? DocumentLanguage.Ar : DocumentLanguage.Fr;
        var invoiceCount = 0;
        var emails = 0;
        foreach (var group in c.Groups)
        {
            if (group.Level > levels)
            {
                throw new DomainException(ValidationCodes.DunningLevels, $"Level {group.Level} is not configured.", new Dictionary<string, object?> { ["level"] = group.Level });
            }

            var (to, cc) = MailQueue.Recipients(group.To, group.Cc);
            var ids = group.InvoiceIds.Distinct().ToList();
            // Only invoices of this customer that are still overdue (a payment may have arrived since the preview).
            var still = await Overdue().Where(i => ids.Contains(i.Id) && i.CustomerId == group.CustomerId).Select(i => new { i.Id, i.Number }).ToListAsync(ct);
            if (still.Count == 0) continue;

            var attachments = new List<EmailAttachment>();
            if (c.AttachStatement)
            {
                var file = await dispatcher.Query(new GetStatementPdf(PartnerKind.Customer, group.CustomerId, null, null, language), ct);
                attachments.Add(new EmailAttachment(file.FileName, "application/pdf", file.Content));
            }

            var email = MailQueue.Enqueue(db, user, MailPurpose.Dunning, group.CustomerId, c.Language, to, cc, group.Subject.Trim(), group.Body.Trim(), attachments,
                still.Select(i => new MailDocumentRef(MailDocumentType.Invoice, i.Id)).ToList(), group.Level);
            audit.Record("DunningSent", nameof(OutboundEmail), email.Id,
                new { group.CustomerId, group.Level, Invoices = still.Select(i => i.Number).ToList(), To = email.To, email.Cc, c.AttachStatement });
            invoiceCount += still.Count;
            emails++;
        }

        if (emails == 0) throw new DomainException(MailErrors.DunningNothing, "None of the selected invoices is overdue anymore.");
        await db.SaveChangesAsync(ct);
        return new DunningSendResult(emails, invoiceCount);
    }

    public async Task<IReadOnlyList<DunningHistoryItem>> Handle(GetCustomerDunningHistory q, CancellationToken ct)
    {
        var mails = await MailHistory.QueryAsync(db, db.OutboundEmails.Where(e => e.PartnerId == q.CustomerId && e.Purpose == MailPurpose.Dunning), ct);
        var ids = mails.Select(m => m.Id).ToList();
        var numbers = await (from d in db.OutboundEmailDocuments.AsNoTracking()
                             join i in db.Invoices on d.DocumentId equals i.Id
                             where ids.Contains(d.OutboundEmailId) && d.DocumentType == MailDocumentType.Invoice
                             select new { d.OutboundEmailId, i.Number }).ToListAsync(ct);
        return mails.Select(m => new DunningHistoryItem(m, numbers.Where(n => n.OutboundEmailId == m.Id).Select(n => n.Number).Order(StringComparer.Ordinal).ToList())).ToList();
    }

    /// <summary>Issued invoices with a balance whose due date has passed (69-21 due dates, D72).</summary>
    private IQueryable<Invoice> Overdue()
    {
        var today = Today;
        return db.Invoices.AsNoTracking()
            .Where(i => (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid) && i.DueDate != null && i.DueDate < today
                && i.TotalTtc - i.PaidAmount - i.CreditedAmount > 0);
    }

    private async Task<List<DunningRow>> RowsAsync(IQueryable<Invoice> invoices, IReadOnlyList<int> levelDays, CancellationToken ct)
    {
        var today = Today;
        var list = await invoices.Select(i => new
        {
            i.Id, i.Number, i.CustomerId, CustomerName = i.Customer!.Name, CustomerCode = i.Customer!.Code,
            HasEmail = (i.Customer!.Email != null && i.Customer!.Email != "") || i.Customer!.Contacts.Any(c => c.Email != null && c.Email != ""),
            i.DocumentDate, DueDate = i.DueDate!.Value, i.TotalTtc, Balance = i.TotalTtc - i.PaidAmount - i.CreditedAmount,
        }).ToListAsync(ct);
        var ids = list.Select(i => i.Id).ToList();

        // Last reminder per invoice: e-mails not failed (a queued reminder counts: it is on its way).
        var reminders = await (from d in db.OutboundEmailDocuments.AsNoTracking()
                               join e in db.OutboundEmails on d.OutboundEmailId equals e.Id
                               where d.DocumentType == MailDocumentType.Invoice && ids.Contains(d.DocumentId)
                                     && e.Purpose == MailPurpose.Dunning && e.Status != OutboundEmailStatus.Failed
                               group e by d.DocumentId into g
                               select new { InvoiceId = g.Key, Level = g.Max(e => e.DunningLevel ?? 0), At = g.Max(e => e.CreatedAt) }).ToListAsync(ct);
        var last = reminders.ToDictionary(r => r.InvoiceId);

        return list.Select(i =>
        {
            var reminder = last.GetValueOrDefault(i.Id);
            var lastLevel = reminder?.Level ?? 0;
            var lastDate = reminder is null ? (DateOnly?)null : DateOnly.FromDateTime(reminder.At);
            var suggestion = DunningRule.Suggest(i.DueDate, today, levelDays, lastLevel, lastDate);
            return new DunningRow(i.Id, i.Number, i.CustomerId, i.CustomerName, i.CustomerCode, i.HasEmail, i.DocumentDate, i.DueDate, today.DayNumber - i.DueDate.DayNumber,
                i.TotalTtc, i.Balance, lastLevel == 0 ? null : lastLevel, reminder?.At, suggestion.Level, suggestion.NextDate);
        }).ToList();
    }

    /// <summary>Highest level suggested among the customer's invoices; when none is due yet, the level after the highest already sent.</summary>
    private static int SuggestedGroupLevel(IReadOnlyList<DunningRow> rows) =>
        rows.Max(r => r.SuggestedLevel) ?? (rows.Max(r => r.LastLevel) ?? 0) + 1;

    private async Task<(string Subject, string Body, decimal Total)> RenderAsync(IReadOnlyList<DunningRow> rows, int level, MailLanguage language, CancellationToken ct)
    {
        var (subjectTemplate, bodyTemplate) = await MailTemplateCatalog.LoadAsync(db, MailTemplateCatalog.DunningKey(level), language, ct);
        var company = await MailRecipients.CompanyAsync(db, ct);
        var total = rows.Sum(r => r.Balance);
        var lines = rows.Select(r => language == MailLanguage.Ar
            ? $"- {r.Number} بتاريخ {MailText.Date(r.DocumentDate)}، تاريخ الاستحقاق {MailText.Date(r.DueDate)}: الباقي {MailText.Money(r.Balance, company.Currency)} ({r.DaysOverdue} يوم تأخير)"
            : $"- {r.Number} du {MailText.Date(r.DocumentDate)}, échéance {MailText.Date(r.DueDate)} : reste dû {MailText.Money(r.Balance, company.Currency)} ({r.DaysOverdue} jours de retard)");
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["client"] = rows[0].CustomerName, ["niveau"] = level.ToString(CultureInfo.InvariantCulture), ["factures"] = string.Join("\n", lines),
            ["total"] = MailText.Money(total, company.Currency), ["montant"] = MailText.Money(total, company.Currency),
            ["numero"] = string.Join(", ", rows.Select(r => r.Number)), ["echeance"] = MailText.Date(rows.Min(r => r.DueDate)),
            ["jours"] = rows.Max(r => r.DaysOverdue).ToString(CultureInfo.InvariantCulture), ["societe"] = company.Name,
        };
        return (MailText.Render(subjectTemplate, values), MailText.Render(bodyTemplate, values), total);
    }
}
