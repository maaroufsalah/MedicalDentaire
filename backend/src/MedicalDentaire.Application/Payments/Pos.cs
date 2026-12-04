using System.Text.Json;
using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Catalog;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Sales;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Payments;

// ----- Settings -----

public sealed record PosSettingsDto(IReadOnlyList<PaymentMethod> PaymentMethods, IReadOnlyList<decimal> QuickAmounts, IReadOnlyList<Guid> CategoryIds, bool AutoPrint,
    TicketWidth TicketWidth, string? TicketFooter);

public sealed record GetPosSettings : IQuery<PosSettingsDto>;

public sealed record SavePosSettings(IReadOnlyList<PaymentMethod> PaymentMethods, IReadOnlyList<decimal> QuickAmounts, IReadOnlyList<Guid> CategoryIds, bool AutoPrint,
    TicketWidth TicketWidth, string? TicketFooter) : ICommand<PosSettingsDto>;

internal sealed class SavePosSettingsValidator : AbstractValidator<SavePosSettings>
{
    /// <summary>Modes a till can take; cash on delivery belongs to the delivery module.</summary>
    internal static readonly PaymentMethod[] Allowed = [PaymentMethod.Cash, PaymentMethod.Card, PaymentMethod.Cheque, PaymentMethod.Transfer];

    public SavePosSettingsValidator()
    {
        RuleFor(x => x.PaymentMethods).NotEmpty();
        RuleForEach(x => x.PaymentMethods).Must(m => Allowed.Contains(m)).WithErrorCode(ValidationCodes.PosPaymentMethod).WithMessage("Cash, card, cheque or transfer only.");
        RuleFor(x => x.PaymentMethods).Must(m => m.Distinct().Count() == m.Count).WithErrorCode(ValidationCodes.DuplicateEntries).WithMessage("A payment mode appears twice.");
        RuleFor(x => x.QuickAmounts).NotNull().Must(a => a.Count <= 8).WithErrorCode(ValidationCodes.PosQuickAmounts).WithMessage("Up to 8 quick amounts, each above 0.");
        RuleForEach(x => x.QuickAmounts).InclusiveBetween(0.01m, 1_000_000m);
        RuleFor(x => x.CategoryIds).NotNull().Must(c => c.Count <= 50);
        RuleFor(x => x.TicketWidth).IsInEnum();
        RuleFor(x => x.TicketFooter).MaximumLength(300);
    }
}

public static class PosSettingsLoader
{
    /// <summary>The tenant's POS settings, or the defaults when nothing was saved yet.</summary>
    public static async Task<PosSettings> LoadAsync(IAppDbContext db, CancellationToken ct) =>
        await db.PosSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? new PosSettings();
}

/// <summary>Rules shared by the counter sale, the ticket conversion and the returns.</summary>
public static class PosRules
{
    /// <summary>Code of the anonymous counter customer (one per tenant).</summary>
    public const string WalkInCode = "COMPTOIR";

    /// <summary>An invoice names its buyer: a customer with an ICE is required (a ticket needs none).</summary>
    public static async Task EnsureInvoiceableAsync(IAppDbContext db, Guid? customerId, CancellationToken ct)
    {
        var customer = customerId is { } id ? await db.Customers.Where(c => c.Id == id).Select(c => new { c.Code, c.Ice }).FirstOrDefaultAsync(ct) : null;
        if (customer is null || customer.Code == WalkInCode || string.IsNullOrWhiteSpace(customer.Ice))
        {
            throw new DomainException("INVOICE_REQUIRES_ICE", "An invoice needs a customer with an ICE.");
        }
    }
}

// ----- Product grid -----

public sealed record PosCategoryDto(Guid Id, string Name, string? NameAr);

public sealed record ListPosCategories : IQuery<IReadOnlyList<PosCategoryDto>>;

/// <summary>A tile of the grid: the lowest variant price (HT, base price list), stock available in the register's warehouse.</summary>
public sealed record PosProductTile(Guid ProductId, string Name, string? NameAr, Guid CategoryId, Guid? ImageFileId, decimal SalePriceHt, decimal TaxRate, int VariantCount,
    bool TrackSerials, decimal Available, Guid? VariantId);

public sealed record ListPosProducts(PageRequest Page, Guid WarehouseId, Guid? CategoryId) : IQuery<PagedResult<PosProductTile>>;

/// <summary>A variant of the picker: generic attributes (size, colour, shade…), its label and the sellable stock.</summary>
public sealed record PosVariantDto(VariantInfo Variant, IReadOnlyDictionary<string, string> Attributes, string? Label, bool IsActive, decimal Available);

public sealed record ListPosVariants(Guid ProductId, Guid WarehouseId) : IQuery<IReadOnlyList<PosVariantDto>>;

// ----- Ticket history -----

public sealed record PosTicketRow(Guid Id, string Number, InvoiceKind Kind, string? TicketNumber, DateTime At, Guid CustomerId, string CustomerName, bool IsWalkIn,
    decimal TotalTtc, decimal CreditedAmount, string Status, string? CashierName);

public sealed record ListPosTickets(PageRequest Page, DateOnly? From, DateOnly? To, InvoiceKind? Kind, Guid? CustomerId) : IQuery<PagedResult<PosTicketRow>>;

public sealed record PosTicketLineDto(Guid Id, Guid VariantId, string Sku, string Description, decimal Quantity, decimal CreditedQuantity, decimal UnitPriceHt,
    decimal DiscountPercent, decimal TaxRate, decimal TotalHt, decimal TotalTtc, string? LotNumber, IReadOnlyList<string> Serials);

public sealed record PosTicketPaymentDto(PaymentMethod Method, PaymentDirection Direction, decimal Amount, decimal StampDuty, DateTime At);

public sealed record PosTicketReturnDto(Guid Id, string Number, DateOnly Date, decimal TotalTtc, decimal Refunded, decimal Available);

public sealed record PosTicketDto(Guid Id, string Number, InvoiceKind Kind, string? TicketNumber, DateTime At, Guid CustomerId, string CustomerName, string? CustomerIce,
    bool IsWalkIn, decimal TotalHt, decimal TotalTax, decimal TotalTtc, decimal PaidAmount, decimal CreditedAmount, string Status, string? CashierName, string? RegisterName,
    IReadOnlyList<PosTicketLineDto> Lines, IReadOnlyList<PosTicketPaymentDto> Payments, IReadOnlyList<PosTicketReturnDto> Returns);

public sealed record GetPosTicket(Guid Id) : IQuery<PosTicketDto>;

/// <summary>Ticket or invoice of a counter sale by its number (typed or scanned), or its former ticket number.</summary>
public sealed record FindPosTicket(string Code) : IQuery<PosTicketDto>;

/// <summary>
/// Turns a counter ticket into an invoice: legal invoice number, the ticket number kept as reference. The buyer must have
/// an ICE: either the ticket's customer or the one given (the ticket then moves to that customer with its payments).
/// </summary>
public sealed record ConvertTicketToInvoice(Guid Id, Guid? CustomerId) : ICommand<PosTicketDto>;

// ----- Returns -----

public enum PosRefundMode { Cash, Card, CustomerCredit }

public sealed record PosReturnLine(Guid InvoiceLineId, decimal Quantity);

/// <summary>
/// Return at the counter: credit note of the chosen lines (pro rata, original discount included), goods back in stock
/// (exact lot / serials) when <paramref name="Restock"/>, then refunded in cash or by card, or kept as customer credit.
/// </summary>
public sealed record PosReturn(Guid SessionId, Guid InvoiceId, string Reason, bool Restock, IReadOnlyList<PosReturnLine> Lines, PosRefundMode Refund, string? Reference = null)
    : ICommand<PosReturnReceipt>;

/// <summary><paramref name="AppliedToBalance"/> settled what was still owed on the ticket; the rest was refunded or kept as credit.</summary>
public sealed record PosReturnReceipt(Guid CreditNoteId, string CreditNoteNumber, decimal TotalTtc, decimal AppliedToBalance, decimal Refunded, decimal CustomerCredit,
    PosRefundMode Refund);

internal sealed class PosReturnValidator : AbstractValidator<PosReturn>
{
    public PosReturnValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(l => l.RuleFor(x => x.Quantity).GreaterThan(0));
        RuleFor(x => x.Lines).Must(l => l.Select(x => x.InvoiceLineId).Distinct().Count() == l.Count)
            .WithErrorCode(ValidationCodes.DuplicateEntries).WithMessage("A line appears twice.");
        RuleFor(x => x.Refund).IsInEnum();
        RuleFor(x => x.Reference).MaximumLength(100);
    }
}

internal sealed class PosHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit, InvoicingHandlers invoicing, PaymentHandlers payments)
    : IQueryHandler<GetPosSettings, PosSettingsDto>, ICommandHandler<SavePosSettings, PosSettingsDto>, IQueryHandler<ListPosCategories, IReadOnlyList<PosCategoryDto>>,
        IQueryHandler<ListPosProducts, PagedResult<PosProductTile>>, IQueryHandler<ListPosVariants, IReadOnlyList<PosVariantDto>>,
        IQueryHandler<ListPosTickets, PagedResult<PosTicketRow>>, IQueryHandler<GetPosTicket, PosTicketDto>, IQueryHandler<FindPosTicket, PosTicketDto>,
        ICommandHandler<ConvertTicketToInvoice, PosTicketDto>, ICommandHandler<PosReturn, PosReturnReceipt>
{
    public async Task<PosSettingsDto> Handle(GetPosSettings q, CancellationToken ct) => ToDto(await PosSettingsLoader.LoadAsync(db, ct));

    public async Task<PosSettingsDto> Handle(SavePosSettings c, CancellationToken ct)
    {
        var s = await db.PosSettings.FirstOrDefaultAsync(ct) ?? db.PosSettings.Add(new PosSettings()).Entity;
        s.PaymentMethods = c.PaymentMethods.Select(m => m.ToString()).ToList();
        s.QuickAmounts = c.QuickAmounts.Distinct().Order().ToList();
        s.CategoryIds = c.CategoryIds.Distinct().ToList();
        s.AutoPrint = c.AutoPrint;
        s.TicketWidth = c.TicketWidth;
        s.TicketFooter = string.IsNullOrWhiteSpace(c.TicketFooter) ? null : c.TicketFooter.Trim();
        audit.Record("PosSettingsUpdated", nameof(PosSettings), s.Id, c);
        await db.SaveChangesAsync(ct);
        return ToDto(s);
    }

    private static PosSettingsDto ToDto(PosSettings s) => new(
        s.PaymentMethods.Select(m => Enum.TryParse<PaymentMethod>(m, out var method) ? method : (PaymentMethod?)null).OfType<PaymentMethod>().ToList(),
        s.QuickAmounts, s.CategoryIds, s.AutoPrint, s.TicketWidth, s.TicketFooter);

    // ----- Product grid -----

    public async Task<IReadOnlyList<PosCategoryDto>> Handle(ListPosCategories q, CancellationToken ct)
    {
        var chosen = (await PosSettingsLoader.LoadAsync(db, ct)).CategoryIds;
        var categories = db.Categories.AsNoTracking().Where(c => db.Products.Any(p => p.CategoryId == c.Id && p.IsActive));
        if (chosen.Count > 0) categories = categories.Where(c => chosen.Contains(c.Id));
        var rows = await categories.Select(c => new PosCategoryDto(c.Id, c.Name, c.NameAr)).ToListAsync(ct);

        // The settings order the tabs; without a choice they follow the alphabet.
        return chosen.Count > 0 ? rows.OrderBy(r => chosen.IndexOf(r.Id)).ToList() : rows.OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Sellable = on hand minus reserved, outside quarantine (same places the counter delivery picks from).</summary>
    private IQueryable<StockLevel> Sellable(Guid warehouseId) =>
        db.StockLevels.Where(l => db.Locations.Any(loc => loc.Id == l.LocationId && loc.WarehouseId == warehouseId && loc.Kind != LocationKind.Quarantine));

    public async Task<PagedResult<PosProductTile>> Handle(ListPosProducts q, CancellationToken ct)
    {
        var products = db.Products.AsNoTracking().Where(p => p.IsActive && p.Variants.Any(v => v.IsActive));
        if (q.CategoryId is { } categoryId)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }
        else
        {
            var chosen = (await PosSettingsLoader.LoadAsync(db, ct)).CategoryIds;
            if (chosen.Count > 0) products = products.Where(p => chosen.Contains(p.CategoryId));
        }

        if (q.Page.Like is { } like)
        {
            var exact = q.Page.Q!.Trim();
            products = products.Where(p => EF.Functions.ILike(p.Name, like) || (p.NameAr != null && EF.Functions.ILike(p.NameAr, like))
                || p.Variants.Any(v => EF.Functions.ILike(v.Sku, like) || (v.Name != null && EF.Functions.ILike(v.Name, like)) || v.Barcodes.Any(b => b.Code == exact)));
        }

        var sellable = Sellable(q.WarehouseId);
        return await products.OrderBy(p => p.Name)
            .Select(p => new PosProductTile(p.Id, p.Name, p.NameAr, p.CategoryId, p.ImageFileId,
                p.Variants.Where(v => v.IsActive).Min(v => v.SalePrice), p.TaxRate!.Rate, p.Variants.Count(v => v.IsActive), p.TrackSerials,
                sellable.Where(l => p.Variants.Any(v => v.IsActive && v.Id == l.VariantId)).Sum(l => (decimal?)(l.OnHand - l.Reserved)) ?? 0,
                p.Variants.Count(v => v.IsActive) == 1 ? p.Variants.Where(v => v.IsActive).Select(v => (Guid?)v.Id).FirstOrDefault() : null))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<IReadOnlyList<PosVariantDto>> Handle(ListPosVariants q, CancellationToken ct)
    {
        var infos = await ProductHandlers.Project(db.Variants.AsNoTracking().Where(v => v.ProductId == q.ProductId && v.IsActive).OrderBy(v => v.Sku)).ToListAsync(ct);
        var ids = infos.Select(i => i.VariantId).ToList();
        var extra = await db.Variants.AsNoTracking().Where(v => ids.Contains(v.Id)).Select(v => new { v.Id, v.Name, v.Attributes, v.IsActive }).ToDictionaryAsync(v => v.Id, ct);
        var stock = await Sellable(q.WarehouseId).Where(l => ids.Contains(l.VariantId)).GroupBy(l => l.VariantId)
            .Select(g => new { g.Key, Available = g.Sum(l => l.OnHand - l.Reserved) }).ToDictionaryAsync(g => g.Key, g => g.Available, ct);
        return infos.Select(i =>
        {
            var v = extra[i.VariantId];
            return new PosVariantDto(i, ParseAttributes(v.Attributes), v.Name, v.IsActive, Math.Max(0, stock.GetValueOrDefault(i.VariantId)));
        }).ToList();
    }

    private static IReadOnlyDictionary<string, string> ParseAttributes(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, string>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }

    // ----- Ticket history -----

    /// <summary>Issued sales documents of counter sales only: the POS rights never open the other invoices.</summary>
    private IQueryable<Invoice> PosDocuments() =>
        db.Invoices.AsNoTracking().Where(i => i.Status != InvoiceStatus.Draft && db.SalesOrders.Any(o => o.Id == i.SalesOrderId && o.Channel == SalesChannel.Pos));

    public Task<PagedResult<PosTicketRow>> Handle(ListPosTickets q, CancellationToken ct)
    {
        var src = PosDocuments();
        if (q.Kind is { } kind) src = src.Where(i => i.Kind == kind);
        if (q.CustomerId is { } customerId) src = src.Where(i => i.CustomerId == customerId);
        if (q.From is { } from) src = src.Where(i => i.DocumentDate >= from);
        if (q.To is { } to) src = src.Where(i => i.DocumentDate <= to);
        if (q.Page.Like is { } like)
        {
            src = src.Where(i => EF.Functions.ILike(i.Number, like) || (i.TicketNumber != null && EF.Functions.ILike(i.TicketNumber, like)) || EF.Functions.ILike(i.Customer!.Name, like));
        }

        return src.OrderByDescending(i => i.CreatedAt)
            .Select(i => new PosTicketRow(i.Id, i.Number, i.Kind, i.TicketNumber, i.CreatedAt, i.CustomerId, i.Customer!.Name, i.Customer.Code == PosRules.WalkInCode,
                i.TotalTtc, i.CreditedAmount, i.Status.ToString(), db.Users.Where(u => u.Id == i.CreatedBy).Select(u => u.FullName).FirstOrDefault()))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<PosTicketDto> Handle(GetPosTicket q, CancellationToken ct)
    {
        var id = await PosDocuments().Where(i => i.Id == q.Id).Select(i => (Guid?)i.Id).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("PosTicket", q.Id);
        return await TicketAsync(id, ct);
    }

    public async Task<PosTicketDto> Handle(FindPosTicket q, CancellationToken ct)
    {
        var code = q.Code.Trim().ToUpperInvariant();
        var id = await PosDocuments().Where(i => i.Number.ToUpper() == code || (i.TicketNumber != null && i.TicketNumber.ToUpper() == code))
            .Select(i => (Guid?)i.Id).FirstOrDefaultAsync(ct) ?? throw new DomainException("POS_TICKET_NOT_FOUND", $"No ticket or invoice {q.Code}.",
            new Dictionary<string, object?> { ["code"] = q.Code.Trim() });
        return await TicketAsync(id, ct);
    }

    private async Task<PosTicketDto> TicketAsync(Guid id, CancellationToken ct)
    {
        var x = await db.Invoices.AsNoTracking().Where(i => i.Id == id)
            .Select(i => new
            {
                i.Id, i.Number, i.Kind, i.TicketNumber, i.CreatedAt, i.CreatedBy, i.CustomerId, Customer = i.Customer!.Name, i.Customer.Code, i.Customer.Ice,
                i.TotalHt, i.TotalTax, i.TotalTtc, i.PaidAmount, i.CreditedAmount, i.Status,
            }).FirstAsync(ct);
        var rows = await (from l in db.InvoiceLines.AsNoTracking()
                          where l.InvoiceId == id
                          join v in db.Variants on l.VariantId equals v.Id
                          join d in db.DeliveryNoteLines on l.DeliveryNoteLineId equals (Guid?)d.Id into dl
                          from d in dl.DefaultIfEmpty()
                          orderby l.Position
                          select new
                          {
                              l.Id, l.VariantId, v.Sku, l.Description, l.Quantity, l.CreditedQuantity, l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax,
                              Lot = d == null ? null : db.Lots.Where(lot => lot.Id == d.LotId).Select(lot => lot.LotNumber).FirstOrDefault(),
                              Serials = d == null ? null : d.Serials,
                          }).ToListAsync(ct);
        var paid = await (from a in db.PaymentAllocations.AsNoTracking()
                          where a.InvoiceId == id
                          join p in db.Payments on a.PaymentId equals p.Id
                          where p.Status == PaymentStatus.Validated
                          orderby p.CreatedAt
                          select new { p.Id, p.Method, p.Direction, a.Amount, p.StampDuty, p.CreatedAt, p.CashSessionId }).ToListAsync(ct);
        var returns = await db.CreditNotes.AsNoTracking().Where(c => c.InvoiceId == id && c.Status == CreditNoteStatus.Issued).OrderBy(c => c.CreatedAt)
            .Select(c => new { c.Id, c.Number, c.DocumentDate, c.TotalTtc, c.RefundedAmount, c.AllocatedAmount }).ToListAsync(ct);
        var returnIds = returns.Select(r => r.Id).ToList();
        var refunds = await (from a in db.PaymentAllocations.AsNoTracking()
                             where a.CreditNoteId != null && returnIds.Contains(a.CreditNoteId.Value)
                             join p in db.Payments on a.PaymentId equals p.Id
                             where p.Status == PaymentStatus.Validated
                             select new { p.Id, p.Method, p.Direction, a.Amount, p.CreatedAt, p.CashSessionId }).ToListAsync(ct);
        var sessionId = paid.Select(p => p.CashSessionId).FirstOrDefault(s => s != null);
        var register = sessionId is null ? null : await db.CashSessions.AsNoTracking().Where(s => s.Id == sessionId).Select(s => s.CashRegister!.Name).FirstOrDefaultAsync(ct);
        var cashier = x.CreatedBy is { } userId ? await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(ct) : null;

        return new PosTicketDto(x.Id, x.Number, x.Kind, x.TicketNumber, x.CreatedAt, x.CustomerId, x.Customer, x.Ice, x.Code == PosRules.WalkInCode, x.TotalHt, x.TotalTax,
            x.TotalTtc, x.PaidAmount, x.CreditedAmount, x.Status.ToString(), cashier, register,
            rows.Select(r => new PosTicketLineDto(r.Id, r.VariantId, r.Sku, r.Description, r.Quantity, r.CreditedQuantity, r.UnitPriceHt, r.DiscountPercent, r.TaxRate,
                r.TotalHt, r.TotalHt + r.TotalTax, r.Lot, r.Serials ?? [])).ToList(),
            [.. paid.Select(p => new PosTicketPaymentDto(p.Method, p.Direction, p.Amount, p.StampDuty, p.CreatedAt)),
                .. refunds.Select(p => new PosTicketPaymentDto(p.Method, p.Direction, p.Amount, 0, p.CreatedAt))],
            returns.Select(r => new PosTicketReturnDto(r.Id, r.Number, r.DocumentDate, r.TotalTtc, r.RefundedAmount, r.TotalTtc - r.AllocatedAmount - r.RefundedAmount)).ToList());
    }

    // ----- Ticket → invoice -----

    public async Task<PosTicketDto> Handle(ConvertTicketToInvoice c, CancellationToken ct)
    {
        var invoice = await db.Invoices.FirstOrDefaultAsync(i => i.Id == c.Id && db.SalesOrders.Any(o => o.Id == i.SalesOrderId && o.Channel == SalesChannel.Pos), ct)
            ?? throw new NotFoundException("PosTicket", c.Id);
        if (invoice.Kind != InvoiceKind.Ticket) throw new DomainException("NOT_A_TICKET", "This document is already an invoice.");
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled) throw new DomainException("INVOICE_NOT_ISSUED", "Only an issued ticket can be converted.");
        var customerId = c.CustomerId ?? invoice.CustomerId;
        await PosRules.EnsureInvoiceableAsync(db, customerId, ct);

        var previousCustomer = invoice.CustomerId;
        if (customerId != invoice.CustomerId) await MoveToCustomerAsync(invoice, customerId, ct);

        // The legal number is taken on conversion; the sale date stays the document date (VAT and accounting do not move).
        invoice.TicketNumber = invoice.Number;
        invoice.Number = await numbers.NextAsync(DocumentType.Invoice, DateOnly.FromDateTime(DateTime.UtcNow), ct);
        invoice.Kind = InvoiceKind.Invoice;
        invoice.ConvertedAt = DateTime.UtcNow;
        audit.Record("PosTicketConverted", nameof(Invoice), invoice.Id, new { Ticket = invoice.TicketNumber, Invoice = invoice.Number, PreviousCustomer = previousCustomer, Customer = customerId });
        await db.SaveChangesAsync(ct);
        return await TicketAsync(invoice.Id, ct);
    }

    /// <summary>
    /// A ticket sold to the walk-in customer (or to a customer without ICE) is invoiced to the real buyer: the order, its
    /// delivery and the payments of the ticket follow. Refused once goods were returned or a payment also settles other documents.
    /// </summary>
    private async Task MoveToCustomerAsync(Invoice invoice, Guid customerId, CancellationToken ct)
    {
        if (await db.CreditNotes.AnyAsync(cn => cn.InvoiceId == invoice.Id && cn.Status != CreditNoteStatus.Cancelled, ct))
        {
            throw new DomainException("TICKET_HAS_RETURNS", "A ticket with a return cannot change customer.");
        }

        var paymentIds = await db.PaymentAllocations.Where(a => a.InvoiceId == invoice.Id).Select(a => a.PaymentId).Distinct().ToListAsync(ct);
        var linked = await db.Payments.Include(p => p.Allocations).Where(p => paymentIds.Contains(p.Id)).ToListAsync(ct);
        if (linked.Any(p => p.Allocations.Any(a => a.InvoiceId != invoice.Id)))
        {
            throw new DomainException("TICKET_PAYMENT_SHARED", "A payment of this ticket also settles other documents.");
        }

        foreach (var p in linked) p.CustomerId = customerId;
        if (invoice.SalesOrderId is { } orderId)
        {
            var order = await db.SalesOrders.FirstAsync(o => o.Id == orderId, ct);
            order.CustomerId = customerId;
            foreach (var d in await db.DeliveryNotes.Where(d => d.SalesOrderId == orderId).ToListAsync(ct)) d.CustomerId = customerId;
        }

        invoice.CustomerId = customerId;
    }

    // ----- Returns -----

    public async Task<PosReturnReceipt> Handle(PosReturn c, CancellationToken ct)
    {
        var session = await db.CashSessions.Include(s => s.Movements).FirstOrDefaultAsync(s => s.Id == c.SessionId, ct) ?? throw new NotFoundException("CashSession", c.SessionId);
        if (session.Status != CashSessionStatus.Open) throw new DomainException("CASH_SESSION_CLOSED", "Open the cash register first.");
        var invoice = await db.Invoices.Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == c.InvoiceId && db.SalesOrders.Any(o => o.Id == i.SalesOrderId && o.Channel == SalesChannel.Pos), ct)
            ?? throw new DomainException("NOT_A_POS_DOCUMENT", "Only a counter ticket or invoice can be returned here.");
        var customer = await db.Customers.Where(x => x.Id == invoice.CustomerId).Select(x => new { x.Code }).FirstAsync(ct);
        if (c.Refund == PosRefundMode.CustomerCredit && customer.Code == PosRules.WalkInCode)
        {
            throw new DomainException("CREDIT_NEEDS_CUSTOMER", "Customer credit needs a named customer: refund in cash or by card.");
        }

        var credit = await invoicing.DraftCreditNoteAsync(invoice, c.Reason, c.Restock, c.Lines.Select(l => new CreditLineInput(l.InvoiceLineId, l.Quantity)).ToList(), ct);
        await invoicing.IssueCreditNoteAsync(credit, invoice, ct);
        var applied = credit.AllocatedAmount;
        var refundable = credit.Available;

        // The credit note must exist before a refund can be allocated to it (same transaction).
        await db.SaveChangesAsync(ct);
        var refunded = 0m;
        if (refundable > 0 && c.Refund != PosRefundMode.CustomerCredit)
        {
            var method = c.Refund == PosRefundMode.Cash ? PaymentMethod.Cash : PaymentMethod.Card;
            if (method == PaymentMethod.Cash && session.OpeningFloat + session.Movements.Sum(m => m.Amount) < refundable)
            {
                throw new DomainException("CASH_INSUFFICIENT", "Not enough cash in the drawer.");
            }

            await payments.RecordAsync(new RecordPayment(PaymentDirection.Out, invoice.CustomerId, null, method, refundable, DateOnly.FromDateTime(DateTime.UtcNow), c.Reference,
                null, credit.Number, [new AllocationInput(null, null, refundable, credit.Id)], session.Id, AutoAllocate: false), ct);
            refunded = refundable;
        }

        audit.Record("PosReturn", nameof(CreditNote), credit.Id, new
        {
            credit.Number, Document = invoice.Number, credit.TotalTtc, Refund = c.Refund.ToString(), Refunded = refunded, Session = session.Number,
            Lines = c.Lines,
        });
        await db.SaveChangesAsync(ct);
        return new PosReturnReceipt(credit.Id, credit.Number, credit.TotalTtc, applied, refunded, credit.Available, c.Refund);
    }
}
