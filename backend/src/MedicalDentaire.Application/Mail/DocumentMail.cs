using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Mail;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Mail;

public sealed record RecipientSuggestion(string Name, string Email);

/// <summary>What the « Envoyer par e-mail » dialog opens with: recipients, subject and body from the template.</summary>
public sealed record MailDraftDto(bool Enabled, MailLanguage Language, IReadOnlyList<string> To, IReadOnlyList<RecipientSuggestion> Suggestions,
    string Subject, string Body, string Attachment);

public sealed record MailHistoryItem(Guid Id, DateTime At, string To, string? Cc, string Subject, OutboundEmailStatus Status, int Attempts, string? LastError,
    DateTime? SentAt, string? UserName, MailPurpose Purpose, int? DunningLevel, MailLanguage Language, IReadOnlyList<string> Attachments);

/// <summary>Statement period (customer statements only).</summary>
public sealed record GetDocumentMailDraft(MailDocumentType Type, Guid Id, MailLanguage? Language, DateOnly? From = null, DateOnly? To = null) : IQuery<MailDraftDto>;

public sealed record SendDocumentMail(MailDocumentType Type, Guid Id, MailLanguage Language, IReadOnlyList<string> To, IReadOnlyList<string>? Cc,
    string Subject, string Body, DateOnly? From = null, DateOnly? Until = null) : ICommand<MailHistoryItem>;

public sealed record GetDocumentMailHistory(MailDocumentType Type, Guid Id) : IQuery<IReadOnlyList<MailHistoryItem>>;

internal sealed class SendDocumentMailValidator : AbstractValidator<SendDocumentMail>
{
    public SendDocumentMailValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Language).IsInEnum();
        RuleFor(x => x.To).NotEmpty();
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(10000);
    }
}

internal sealed class DocumentMailHandlers(IAppDbContext db, ICurrentUser user, IAuditTrail audit, IDispatcher dispatcher, IPartnerStatements statements)
    : IQueryHandler<GetDocumentMailDraft, MailDraftDto>, ICommandHandler<SendDocumentMail, MailHistoryItem>,
        IQueryHandler<GetDocumentMailHistory, IReadOnlyList<MailHistoryItem>>
{
    private sealed record Context(Guid PartnerId, bool Supplier, string PartnerName, string Number, DateOnly Date, decimal Amount, DateOnly? DueDate, decimal? Balance);

    public async Task<MailDraftDto> Handle(GetDocumentMailDraft q, CancellationToken ct)
    {
        var context = await LoadAsync(q.Type, q.Id, q.From, q.To, ct);
        var language = q.Language ?? MailLanguage.Fr;
        var (subject, body) = await RenderAsync(q.Type, context, language, ct);
        var suggestions = await MailRecipients.SuggestAsync(db, context.PartnerId, context.Supplier, ct);
        var settings = await MailSettingsLoader.LoadAsync(db, ct);
        return new MailDraftDto(MailSettingsLoader.IsReady(settings), language, MailRecipients.Default(suggestions), suggestions, subject, body,
            q.Type == MailDocumentType.CustomerStatement ? context.PartnerName : context.Number);
    }

    public async Task<MailHistoryItem> Handle(SendDocumentMail c, CancellationToken ct)
    {
        await MailSettingsLoader.RequireSendableAsync(db, ct);
        var (to, cc) = MailQueue.Recipients(c.To, c.Cc);
        var context = await LoadAsync(c.Type, c.Id, c.From, c.Until, ct);

        // The PDF is rendered now, in the chosen language, and travels with the queued e-mail.
        var language = c.Language == MailLanguage.Ar ? DocumentLanguage.Ar : DocumentLanguage.Fr;
        var file = c.Type == MailDocumentType.CustomerStatement
            ? await dispatcher.Query(new GetStatementPdf(PartnerKind.Customer, c.Id, c.From, c.Until, language), ct)
            : await dispatcher.Query(new GetDocumentPdf(Printable(c.Type), c.Id, language), ct);

        var email = MailQueue.Enqueue(db, user, MailPurpose.Document, context.PartnerId, c.Language, to, cc, c.Subject.Trim(), c.Body.Trim(),
            [new EmailAttachment(file.FileName, "application/pdf", file.Content)], [new MailDocumentRef(c.Type, c.Id)]);
        audit.Record("EmailQueued", nameof(OutboundEmail), email.Id, new { DocumentType = c.Type, DocumentId = c.Id, context.Number, To = email.To, email.Cc, email.Subject });
        await db.SaveChangesAsync(ct);
        return (await MailHistory.QueryAsync(db, db.OutboundEmails.Where(e => e.Id == email.Id), ct))[0];
    }

    public Task<IReadOnlyList<MailHistoryItem>> Handle(GetDocumentMailHistory q, CancellationToken ct) =>
        MailHistory.QueryAsync(db, db.OutboundEmails.Where(e => e.Documents.Any(d => d.DocumentType == q.Type && d.DocumentId == q.Id)), ct);

    private static PrintableType Printable(MailDocumentType type) => type switch
    {
        MailDocumentType.Quote => PrintableType.Quote,
        MailDocumentType.Invoice => PrintableType.Invoice,
        MailDocumentType.CreditNote => PrintableType.CreditNote,
        _ => PrintableType.PurchaseOrder,
    };

    private async Task<(string Subject, string Body)> RenderAsync(MailDocumentType type, Context x, MailLanguage language, CancellationToken ct)
    {
        var (subjectTemplate, bodyTemplate) = await MailTemplateCatalog.LoadAsync(db, MailTemplateCatalog.DocumentKey(type), language, ct);
        var company = await MailRecipients.CompanyAsync(db, ct);
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["client"] = x.PartnerName, ["fournisseur"] = x.PartnerName, ["numero"] = x.Number, ["date"] = MailText.Date(x.Date),
            ["montant"] = MailText.Money(x.Amount, company.Currency), ["echeance"] = MailText.Date(x.DueDate),
            ["reste"] = MailText.Money(x.Balance ?? x.Amount, company.Currency), ["societe"] = company.Name,
        };
        return (MailText.Render(subjectTemplate, values), MailText.Render(bodyTemplate, values));
    }

    private async Task<Context> LoadAsync(MailDocumentType type, Guid id, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        Context? context = type switch
        {
            MailDocumentType.Quote => await db.Quotes.AsNoTracking().Where(d => d.Id == id)
                .Select(d => new Context(d.CustomerId, false, d.Customer!.Name, d.Number, d.DocumentDate, d.TotalTtc, d.ValidUntil, null)).FirstOrDefaultAsync(ct),
            MailDocumentType.Invoice => await InvoiceAsync(id, ct),
            MailDocumentType.CreditNote => await CreditNoteAsync(id, ct),
            MailDocumentType.PurchaseOrder => await db.PurchaseOrders.AsNoTracking().Where(d => d.Id == id)
                .Select(d => new Context(d.SupplierId, true, d.Supplier!.Name, d.Number, d.DocumentDate, d.TotalTtc, d.ExpectedDate, null)).FirstOrDefaultAsync(ct),
            MailDocumentType.CustomerStatement => await StatementAsync(id, from, to, ct),
            _ => null,
        };
        return context ?? throw new NotFoundException(type.ToString(), id);
    }

    private async Task<Context?> InvoiceAsync(Guid id, CancellationToken ct)
    {
        var x = await db.Invoices.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { d.Status, C = new Context(d.CustomerId, false, d.Customer!.Name, d.Number, d.DocumentDate, d.TotalTtc, d.DueDate, d.TotalTtc - d.PaidAmount - d.CreditedAmount) })
            .FirstOrDefaultAsync(ct);
        if (x?.Status == InvoiceStatus.Draft) throw new DomainException("MAIL_DOCUMENT_DRAFT", "Issue the invoice before sending it.");
        return x?.C;
    }

    private async Task<Context?> CreditNoteAsync(Guid id, CancellationToken ct)
    {
        var x = await db.CreditNotes.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { d.Status, C = new Context(d.CustomerId, false, d.Customer!.Name, d.Number, d.DocumentDate, d.TotalTtc, null, null) })
            .FirstOrDefaultAsync(ct);
        if (x?.Status == CreditNoteStatus.Draft) throw new DomainException("MAIL_DOCUMENT_DRAFT", "Issue the credit note before sending it.");
        return x?.C;
    }

    private async Task<Context?> StatementAsync(Guid customerId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct)) return null;
        var s = await statements.BuildAsync(PartnerKind.Customer, customerId, from, to, ct);
        return new Context(customerId, false, s.PartnerName, s.PartnerCode, s.To, s.ClosingBalance, null, s.ClosingBalance);
    }
}

internal static class MailRecipients
{
    public sealed record Company(string Name, string Currency);

    public static async Task<Company> CompanyAsync(IAppDbContext db, CancellationToken ct) =>
        await db.CompanyProfiles.AsNoTracking().Select(p => new Company(p.TradeName ?? p.LegalName, p.Currency)).FirstOrDefaultAsync(ct) ?? new Company("", "MAD");

    /// <summary>The partner's own address first, then its contacts' addresses.</summary>
    public static async Task<IReadOnlyList<RecipientSuggestion>> SuggestAsync(IAppDbContext db, Guid partnerId, bool supplier, CancellationToken ct)
    {
        var partner = supplier
            ? await db.Suppliers.AsNoTracking().Where(p => p.Id == partnerId).Select(p => new { p.Name, p.Email }).FirstOrDefaultAsync(ct)
            : await db.Customers.AsNoTracking().Where(p => p.Id == partnerId).Select(p => new { p.Name, p.Email }).FirstOrDefaultAsync(ct);
        var contacts = await db.Contacts.AsNoTracking()
            .Where(c => (supplier ? c.SupplierId == partnerId : c.CustomerId == partnerId) && c.Email != null && c.Email != "")
            .OrderBy(c => c.Name).Select(c => new RecipientSuggestion(c.Name, c.Email!)).ToListAsync(ct);
        var list = new List<RecipientSuggestion>();
        if (!string.IsNullOrWhiteSpace(partner?.Email)) list.Add(new RecipientSuggestion(partner.Name, partner.Email.Trim()));
        list.AddRange(contacts.Where(c => list.All(x => !string.Equals(x.Email, c.Email, StringComparison.OrdinalIgnoreCase))));
        return list;
    }

    /// <summary>Prefilled « À » field: the partner's address, else its first contact's.</summary>
    public static IReadOnlyList<string> Default(IReadOnlyList<RecipientSuggestion> suggestions) => suggestions.Count == 0 ? [] : [suggestions[0].Email];
}

internal static class MailHistory
{
    public static async Task<IReadOnlyList<MailHistoryItem>> QueryAsync(IAppDbContext db, IQueryable<OutboundEmail> emails, CancellationToken ct) =>
        await (from e in emails.AsNoTracking()
               join u in db.Users on e.CreatedBy equals (Guid?)u.Id into users
               from u in users.DefaultIfEmpty()
               orderby e.CreatedAt descending
               select new MailHistoryItem(e.Id, e.CreatedAt, e.To, e.Cc, e.Subject, e.Status, e.Attempts, e.LastError, e.SentAt, u != null ? u.FullName : null,
                   e.Purpose, e.DunningLevel, e.Language, e.Attachments.Select(a => a.FileName).ToList()))
            .Take(100).ToListAsync(ct);
}
