using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Sales;

/// <summary>
/// Customer outstanding (encours) against its credit limit. <see cref="Remaining"/> is null when the customer has no limit (0).
/// Outstanding = unpaid balance of issued invoices + TTC value of confirmed orders not invoiced yet − unallocated advances
/// − available credit notes, never below zero.
/// </summary>
public sealed record CustomerCreditStatus(Guid CustomerId, decimal CreditLimit, decimal InvoicesBalance, decimal Uninvoiced, decimal Advances, decimal AvailableCredit,
    decimal Outstanding, decimal? Remaining);

public sealed record GetCustomerCredit(Guid CustomerId) : IQuery<CustomerCreditStatus>;

public interface ICustomerCredit
{
    Task<CustomerCreditStatus> StatusAsync(Guid customerId, CancellationToken cancellationToken);

    /// <summary>
    /// Refuses (CREDIT_LIMIT_EXCEEDED) when outstanding + <paramref name="amount"/> exceeds the limit, unless an override reason is
    /// given by a user holding Sales.OverrideCreditLimit (audited). Returns the reason when an override was used.
    /// </summary>
    Task<string?> EnsureWithinLimitAsync(Guid customerId, decimal amount, string? overrideReason, string documentType, Guid documentId, string number, CancellationToken cancellationToken);
}

internal sealed class CustomerCredit(IAppDbContext db, ICurrentUser user, IAuditTrail audit) : ICustomerCredit, IQueryHandler<GetCustomerCredit, CustomerCreditStatus>
{
    public const int MaxReasonLength = 300;

    public Task<CustomerCreditStatus> Handle(GetCustomerCredit q, CancellationToken ct) => StatusAsync(q.CustomerId, ct);

    public async Task<CustomerCreditStatus> StatusAsync(Guid customerId, CancellationToken ct)
    {
        var limit = await db.Customers.AsNoTracking().Where(c => c.Id == customerId).Select(c => (decimal?)c.CreditLimit).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Customer", customerId);
        var invoices = await db.Invoices.AsNoTracking()
            .Where(i => i.CustomerId == customerId && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid))
            .SumAsync(i => (decimal?)(i.TotalTtc - i.PaidAmount - i.CreditedAmount), ct) ?? 0;

        // Committed but not invoiced, counted once from the order lines: an order line is either still to invoice (here) or invoiced
        // (in the invoice balance). Delivery notes are part of their order line, and a draft invoice changes nothing until issued.
        // A closed order keeps only its delivered part.
        var lines = db.SalesOrders.AsNoTracking().Where(o => o.CustomerId == customerId).SelectMany(o => o.Lines, (o, l) => new { o.Status, l });
        var open = await lines
            .Where(x => (x.Status == SalesOrderStatus.Confirmed || x.Status == SalesOrderStatus.PartiallyDelivered || x.Status == SalesOrderStatus.Delivered)
                && x.l.Quantity > x.l.InvoicedQuantity && x.l.Quantity > 0)
            .SumAsync(x => (decimal?)((x.l.Quantity - x.l.InvoicedQuantity) * x.l.TotalTtc / x.l.Quantity), ct) ?? 0;
        var closed = await lines
            .Where(x => x.Status == SalesOrderStatus.Closed && x.l.DeliveredQuantity > x.l.InvoicedQuantity && x.l.Quantity > 0)
            .SumAsync(x => (decimal?)((x.l.DeliveredQuantity - x.l.InvoicedQuantity) * x.l.TotalTtc / x.l.Quantity), ct) ?? 0;
        var uninvoiced = Math.Round(open + closed, 2, MidpointRounding.AwayFromZero);

        var advances = await db.Payments.AsNoTracking()
            .Where(p => p.CustomerId == customerId && p.Direction == PaymentDirection.In && p.Status == PaymentStatus.Validated)
            .SumAsync(p => (decimal?)(p.Amount - p.Allocations.Sum(a => a.Amount)), ct) ?? 0;
        var credit = await db.CreditNotes.AsNoTracking()
            .Where(c => c.CustomerId == customerId && c.Status == CreditNoteStatus.Issued)
            .SumAsync(c => (decimal?)(c.TotalTtc - c.AllocatedAmount - c.RefundedAmount), ct) ?? 0;

        var outstanding = CreditLimitRule.Outstanding(invoices, uninvoiced, advances, credit);
        return new CustomerCreditStatus(customerId, limit, invoices, uninvoiced, advances, credit, outstanding, CreditLimitRule.Remaining(limit, outstanding));
    }

    public async Task<string?> EnsureWithinLimitAsync(Guid customerId, decimal amount, string? overrideReason, string documentType, Guid documentId, string number, CancellationToken ct)
    {
        var status = await StatusAsync(customerId, ct);

        // A limit of 0 means "no limit set" (customer form, knowledge base).
        if (!CreditLimitRule.IsExceeded(status.CreditLimit, status.Outstanding, amount)) return null;
        var reason = overrideReason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            throw new DomainException("CREDIT_LIMIT_EXCEEDED",
                $"Credit limit exceeded: outstanding {status.Outstanding:0.00} + {amount:0.00} > limit {status.CreditLimit:0.00}.",
                new Dictionary<string, object?>
                {
                    // Rounded to 2 decimals: the params are shown as-is in the translated message.
                    ["outstanding"] = Math.Round(status.Outstanding, 2), ["amount"] = Math.Round(amount, 2), ["limit"] = Math.Round(status.CreditLimit, 2),
                    ["total"] = Math.Round(status.Outstanding + amount, 2),
                });
        }

        if (!user.Can(Security.Permissions.Sales.OverrideCreditLimit))
        {
            throw new ForbiddenException($"This action requires the {Security.Permissions.Sales.OverrideCreditLimit} permission.");
        }

        if (reason.Length > MaxReasonLength) reason = reason[..MaxReasonLength];
        audit.Record("CreditLimitOverridden", documentType, documentId,
            new { Number = number, CustomerId = customerId, status.Outstanding, Amount = amount, status.CreditLimit, Reason = reason });
        return reason;
    }
}
