using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Partners;

public enum StatementEntryKind { Invoice, CreditNote, Payment, PaymentCancellation, SupplierInvoice, SupplierCreditNote, Refund, RefundCancellation }

/// <summary>
/// One movement of the account. For a customer the balance grows with debits (invoices) and falls with credits
/// (credit notes, payments); for a supplier it grows with credits (its invoices) and falls with debits (our payments).
/// Either way <see cref="Balance"/> is the running amount still owed, with the sign used by the partners list.
/// </summary>
public sealed record StatementEntry(DateOnly Date, StatementEntryKind Kind, Guid DocumentId, string Number, string? Reference, PaymentMethod? Method,
    decimal Debit, decimal Credit, decimal Balance);

public sealed record PartnerStatement(PartnerKind Kind, Guid PartnerId, string PartnerCode, string PartnerName, DateOnly From, DateOnly To,
    decimal OpeningBalance, IReadOnlyList<StatementEntry> Entries, decimal TotalDebit, decimal TotalCredit, decimal ClosingBalance);

/// <summary>Account statement over a period; <c>From</c> defaults to 1 January of the year of <c>To</c>, and <c>To</c> to today.</summary>
public sealed record GetPartnerStatement(PartnerKind Kind, Guid Id, DateOnly? From, DateOnly? To) : IQuery<PartnerStatement>;

public sealed record ExportPartnerStatement(PartnerKind Kind, Guid Id, DateOnly? From, DateOnly? To, DocumentLanguage Language) : IQuery<DocumentFile>;

public interface IStatementSpreadsheet
{
    byte[] Write(PartnerStatement statement, DocumentLanguage language);
}

/// <summary>Builds the statement; shared by the screen, the Excel export and the PDF.</summary>
public interface IPartnerStatements
{
    Task<PartnerStatement> BuildAsync(PartnerKind kind, Guid id, DateOnly? from, DateOnly? to, CancellationToken cancellationToken);
}

internal sealed class PartnerStatementHandlers(IPartnerStatements statements, IStatementSpreadsheet sheet)
    : IQueryHandler<GetPartnerStatement, PartnerStatement>, IQueryHandler<ExportPartnerStatement, DocumentFile>
{
    public Task<PartnerStatement> Handle(GetPartnerStatement q, CancellationToken ct) => statements.BuildAsync(q.Kind, q.Id, q.From, q.To, ct);

    public async Task<DocumentFile> Handle(ExportPartnerStatement q, CancellationToken ct)
    {
        var statement = await statements.BuildAsync(q.Kind, q.Id, q.From, q.To, ct);
        return new DocumentFile(sheet.Write(statement, q.Language), $"{PartnerStatements.FileStem(statement)}.xlsx");
    }
}

internal sealed class PartnerStatements(IAppDbContext db) : IPartnerStatements
{
    private sealed record Movement(DateOnly Date, StatementEntryKind Kind, Guid Id, string Number, string? Reference, PaymentMethod? Method, decimal Amount, DateTime At);

    public static string FileStem(PartnerStatement s) =>
        $"releve-{string.Concat(s.PartnerCode.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'))}-{s.From:yyyyMMdd}-{s.To:yyyyMMdd}";

    public async Task<PartnerStatement> BuildAsync(PartnerKind kind, Guid id, DateOnly? fromDate, DateOnly? toDate, CancellationToken ct)
    {
        var to = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = fromDate ?? new DateOnly(to.Year, 1, 1);
        if (from > to) throw new DomainException("INVALID_PERIOD", "The start of the period is after its end.");

        var partner = kind == PartnerKind.Customer
            ? await db.Customers.AsNoTracking().Where(c => c.Id == id).Select(c => new { c.Code, c.Name }).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Customer", id)
            : await db.Suppliers.AsNoTracking().Where(c => c.Id == id).Select(c => new { c.Code, c.Name }).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Supplier", id);

        // Amounts are signed as they move the balance: + increases what is owed, − reduces it.
        var movements = kind == PartnerKind.Customer ? await CustomerMovementsAsync(id, to, ct) : await SupplierMovementsAsync(id, to, ct);
        var ordered = movements.Where(m => m.Date <= to).OrderBy(m => m.Date).ThenBy(m => m.At).ThenBy(m => m.Number, StringComparer.Ordinal).ToList();

        var opening = ordered.Where(m => m.Date < from).Sum(m => m.Amount);
        var balance = opening;
        var entries = new List<StatementEntry>();
        foreach (var m in ordered.Where(m => m.Date >= from))
        {
            balance += m.Amount;
            var increases = m.Amount >= 0;

            // A customer account is debited by what it owes; a supplier account is credited by what we owe.
            var debit = kind == PartnerKind.Customer ? (increases ? m.Amount : 0) : (increases ? 0 : -m.Amount);
            var credit = kind == PartnerKind.Customer ? (increases ? 0 : -m.Amount) : (increases ? m.Amount : 0);
            entries.Add(new StatementEntry(m.Date, m.Kind, m.Id, m.Number, m.Reference, m.Method, debit, credit, balance));
        }

        return new PartnerStatement(kind, id, partner.Code, partner.Name, from, to, opening, entries, entries.Sum(e => e.Debit), entries.Sum(e => e.Credit), balance);
    }

    /// <summary>
    /// Mirrors the partners list balance: issued invoices, minus issued credit notes (their full amount: an excess is customer
    /// credit), minus payments received, plus refunds paid back. A cancelled payment shows twice (received, then reversed) so the
    /// history stays readable.
    /// </summary>
    private async Task<List<Movement>> CustomerMovementsAsync(Guid id, DateOnly to, CancellationToken ct)
    {
        var invoices = await db.Invoices.AsNoTracking()
            .Where(i => i.CustomerId == id && i.Status != InvoiceStatus.Draft && i.Status != InvoiceStatus.Cancelled && i.DocumentDate <= to)
            .Select(i => new Movement(i.DocumentDate, StatementEntryKind.Invoice, i.Id, i.Number, null, null, i.TotalTtc, i.CreatedAt)).ToListAsync(ct);

        var credits = await (from c in db.CreditNotes.AsNoTracking()
                             where c.CustomerId == id && c.Status == CreditNoteStatus.Issued && c.DocumentDate <= to
                             join i in db.Invoices on c.InvoiceId equals i.Id
                             select new Movement(c.DocumentDate, StatementEntryKind.CreditNote, c.Id, c.Number, i.Number, null, -c.TotalTtc, c.CreatedAt)).ToListAsync(ct);
        var payments = await PaymentMovementsAsync(db.Payments.Where(p => p.CustomerId == id), PaymentDirection.In, ct);
        return [.. invoices, .. credits, .. payments];
    }

    private async Task<List<Movement>> SupplierMovementsAsync(Guid id, DateOnly to, CancellationToken ct)
    {
        var invoices = await db.SupplierInvoices.AsNoTracking()
            .Where(i => i.SupplierId == id && i.Status != SupplierInvoiceStatus.Draft && i.Status != SupplierInvoiceStatus.Cancelled && i.DocumentDate <= to)
            .Select(i => new Movement(i.DocumentDate, StatementEntryKind.SupplierInvoice, i.Id, i.Number, i.SupplierReference, null, i.TotalTtc, i.CreatedAt)).ToListAsync(ct);
        var credits = await db.SupplierCreditNotes.AsNoTracking()
            .Where(c => c.SupplierId == id && c.Status == SupplierCreditNoteStatus.Validated && c.DocumentDate <= to)
            .Select(c => new Movement(c.DocumentDate, StatementEntryKind.SupplierCreditNote, c.Id, c.Number, c.SupplierReference, null, -c.TotalTtc, c.CreatedAt)).ToListAsync(ct);
        var payments = await PaymentMovementsAsync(db.Payments.Where(p => p.SupplierId == id), PaymentDirection.Out, ct);
        return [.. invoices, .. credits, .. payments];
    }

    /// <summary>The cancellation date is the payment's last update: a cancelled payment can no longer be changed.</summary>
    /// <remarks>A payment in the settling direction reduces the balance; one the other way (a customer refund) increases it.</remarks>
    private static async Task<List<Movement>> PaymentMovementsAsync(IQueryable<Payment> source, PaymentDirection settling, CancellationToken ct)
    {
        var rows = await source.AsNoTracking()
            .Select(p => new { p.Id, p.Number, p.Reference, p.Method, p.Amount, p.PaymentDate, p.Status, p.Direction, p.CreatedAt, p.UpdatedAt }).ToListAsync(ct);
        var list = new List<Movement>();
        foreach (var p in rows)
        {
            var settles = p.Direction == settling;
            var amount = settles ? -p.Amount : p.Amount;
            list.Add(new Movement(p.PaymentDate, settles ? StatementEntryKind.Payment : StatementEntryKind.Refund, p.Id, p.Number, p.Reference, p.Method, amount, p.CreatedAt));
            if (p.Status != PaymentStatus.Cancelled) continue;
            var at = p.UpdatedAt ?? p.CreatedAt;
            var date = DateOnly.FromDateTime(at);
            list.Add(new Movement(date < p.PaymentDate ? p.PaymentDate : date, settles ? StatementEntryKind.PaymentCancellation : StatementEntryKind.RefundCancellation,
                p.Id, p.Number, p.Reference, p.Method, -amount, at));
        }

        return list;
    }
}
