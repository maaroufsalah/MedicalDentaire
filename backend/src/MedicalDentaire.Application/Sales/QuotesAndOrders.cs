using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Catalog;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Sales;

public sealed record SalesDocumentDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, DateOnly DocumentDate, string Status, string? Notes,
    decimal TotalHt, decimal TotalTax, decimal TotalTtc, IReadOnlyList<DocLineDto> Lines,
    DateOnly? ValidUntil = null, Guid? WarehouseId = null, Guid? SourceId = null, string? SourceNumber = null, DateOnly? DueDate = null,
    decimal PaidAmount = 0, decimal CreditedAmount = 0, decimal Balance = 0, string? Reason = null, bool Restock = false, SalesChannel? Channel = null,
    IReadOnlyList<CreditAllocationDto>? Allocations = null, string? CreditOverrideReason = null);

public sealed record CustomerPrice(Guid VariantId, decimal UnitPriceHt, Guid? PriceListId);

/// <summary>Unit HT price for a customer: its price list (own, type, default) with quantity breaks, else the base price.</summary>
public sealed record GetCustomerPrice(Guid CustomerId, Guid VariantId, decimal Quantity) : IQuery<CustomerPrice>;

public sealed record ListQuotes(PageRequest Page, QuoteStatus? Status, Guid? CustomerId) : IQuery<PagedResult<DocumentRow>>;
public sealed record GetQuote(Guid Id) : IQuery<SalesDocumentDto>;
public sealed record SaveQuote(Guid? Id, Guid CustomerId, DateOnly DocumentDate, DateOnly? ValidUntil, string? Notes, IReadOnlyList<LineInput> Lines) : ICommand<SalesDocumentDto>;
public sealed record ChangeQuoteStatus(Guid Id, QuoteStatus Status) : ICommand<SalesDocumentDto>;
public sealed record ConvertQuoteToOrder(Guid Id, Guid WarehouseId) : ICommand<SalesDocumentDto>;

public sealed record ListSalesOrders(PageRequest Page, SalesOrderStatus? Status, Guid? CustomerId, SalesChannel? Channel) : IQuery<PagedResult<DocumentRow>>;
public sealed record GetSalesOrder(Guid Id) : IQuery<SalesDocumentDto>;
public sealed record SaveSalesOrder(Guid? Id, Guid CustomerId, Guid WarehouseId, DateOnly DocumentDate, string? Notes, IReadOnlyList<LineInput> Lines) : ICommand<SalesDocumentDto>;
/// <summary>Confirms a draft order; refused beyond the customer's credit limit unless <paramref name="CreditOverrideReason"/> is given with Sales.OverrideCreditLimit.</summary>
public sealed record ConfirmSalesOrder(Guid Id, string? CreditOverrideReason = null) : ICommand<SalesDocumentDto>;
public sealed record CancelSalesOrder(Guid Id) : ICommand<SalesDocumentDto>;

/// <summary>Settles a partly delivered order: the rest is given up, its reservations released and its draft delivery notes cancelled.</summary>
public sealed record CloseSalesOrder(Guid Id) : ICommand<SalesDocumentDto>;

internal sealed class SalesLinesValidator : AbstractValidator<SaveSalesOrder>
{
    public SalesLinesValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.DocumentNotes);
        RuleForEach(x => x.Lines).SetValidator(new LineInputValidator());
    }
}

internal sealed class QuoteLinesValidator : AbstractValidator<SaveQuote>
{
    public QuoteLinesValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ValidUntil).NotBefore(x => x.DocumentDate, ValidationCodes.ValidUntilBeforeDate, "The validity date cannot precede the quote date.");
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.DocumentNotes);
        RuleForEach(x => x.Lines).SetValidator(new LineInputValidator());
    }
}

internal sealed class ChangeQuoteStatusValidator : AbstractValidator<ChangeQuoteStatus>
{
    public ChangeQuoteStatusValidator() => RuleFor(x => x.Status).IsInEnum();
}

internal sealed class ConvertQuoteToOrderValidator : AbstractValidator<ConvertQuoteToOrder>
{
    public ConvertQuoteToOrderValidator() => RuleFor(x => x.WarehouseId).NotEmpty();
}

internal static class SalesMapping
{
    public static async Task<List<DocLineDto>> LinesAsync<T>(IAppDbContext db, IEnumerable<T> lines, Func<T, decimal> processed, CancellationToken ct) where T : PricedLine
    {
        var list = lines.OrderBy(l => l.Position).ToList();
        var variants = await LineFiller.VariantsAsync(db, list.Select(l => l.VariantId), ct);
        return list.Select(l => new DocLineDto(l.Id, l.VariantId, variants.GetValueOrDefault(l.VariantId).Sku ?? "", l.Description, l.Quantity, l.UnitPriceHt,
            l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax, l.TotalTtc, processed(l))).ToList();
    }

    /// <summary>Replaces the lines of a draft from the input, filling description and VAT rate from the catalogue.</summary>
    public static async Task FillAsync<T>(IAppDbContext db, List<T> target, IReadOnlyList<LineInput> input, Func<T> create, CancellationToken ct) where T : PricedLine
    {
        var variants = await LineFiller.VariantsAsync(db, input.Select(l => l.VariantId), ct);
        target.Clear();
        var position = 0;
        foreach (var l in input)
        {
            var v = variants.GetValueOrDefault(l.VariantId);
            if (v.Sku is null) throw new NotFoundException("Variant", l.VariantId);
            var line = create();
            line.VariantId = l.VariantId;
            line.Description = string.IsNullOrWhiteSpace(l.Description) ? v.Name : l.Description.Trim();
            line.Quantity = l.Quantity;
            line.UnitPriceHt = l.UnitPriceHt;
            line.DiscountPercent = l.DiscountPercent;
            line.TaxRate = v.TaxRate;
            line.Position = position++;
            target.Add(line);
        }
    }
}

internal sealed class QuoteAndOrderHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit, ICustomerPricing pricing, IPriceResolver prices, ICustomerCredit credit)
    : IQueryHandler<GetCustomerPrice, CustomerPrice>,
        IQueryHandler<ListQuotes, PagedResult<DocumentRow>>, IQueryHandler<GetQuote, SalesDocumentDto>, ICommandHandler<SaveQuote, SalesDocumentDto>,
        ICommandHandler<ChangeQuoteStatus, SalesDocumentDto>, ICommandHandler<ConvertQuoteToOrder, SalesDocumentDto>,
        IQueryHandler<ListSalesOrders, PagedResult<DocumentRow>>, IQueryHandler<GetSalesOrder, SalesDocumentDto>, ICommandHandler<SaveSalesOrder, SalesDocumentDto>,
        ICommandHandler<ConfirmSalesOrder, SalesDocumentDto>, ICommandHandler<CancelSalesOrder, SalesDocumentDto>, ICommandHandler<CloseSalesOrder, SalesDocumentDto>
{
    public async Task<CustomerPrice> Handle(GetCustomerPrice q, CancellationToken ct)
    {
        var list = await pricing.PriceListForAsync(q.CustomerId, ct);
        return new CustomerPrice(q.VariantId, await prices.ResolveAsync(q.VariantId, list, q.Quantity, ct), list);
    }

    // ----- Quotes -----

    public Task<PagedResult<DocumentRow>> Handle(ListQuotes q, CancellationToken ct)
    {
        var src = db.Quotes.AsNoTracking();
        var today = Today;
        // "Expired" and "Sent" are filtered on the computed status (a sent quote past its validity date is expired).
        if (q.Status == QuoteStatus.Expired) src = src.Where(x => x.Status == QuoteStatus.Expired || (x.Status == QuoteStatus.Sent && x.ValidUntil < today));
        else if (q.Status == QuoteStatus.Sent) src = src.Where(x => x.Status == QuoteStatus.Sent && !(x.ValidUntil < today));
        else if (q.Status is { } s) src = src.Where(x => x.Status == s);
        if (q.CustomerId is { } c) src = src.Where(x => x.CustomerId == c);
        if (q.Page.Like is { } like) src = src.Where(x => EF.Functions.ILike(x.Number, like) || EF.Functions.ILike(x.Customer!.Name, like));
        return src.OrderByDescending(x => x.DocumentDate).ThenByDescending(x => x.Number)
            .Select(x => new DocumentRow(x.Id, x.Number, x.DocumentDate, x.CustomerId, x.Customer!.Name, x.TotalTtc,
                x.Status == QuoteStatus.Sent && x.ValidUntil < today ? nameof(QuoteStatus.Expired) : x.Status.ToString(), 0, null, 0)).ToPageAsync(q.Page, ct);
    }

    public async Task<SalesDocumentDto> Handle(GetQuote q, CancellationToken ct)
    {
        var x = await db.Quotes.AsNoTracking().Include(d => d.Lines).Include(d => d.Customer).FirstOrDefaultAsync(d => d.Id == q.Id, ct) ?? throw new NotFoundException("Quote", q.Id);
        return new SalesDocumentDto(x.Id, x.Number, x.CustomerId, x.Customer!.Name, x.DocumentDate, x.EffectiveStatus(Today).ToString(), x.Notes, x.TotalHt, x.TotalTax, x.TotalTtc,
            await SalesMapping.LinesAsync(db, x.Lines, _ => 0, ct), ValidUntil: x.ValidUntil);
    }

    public async Task<SalesDocumentDto> Handle(SaveQuote c, CancellationToken ct)
    {
        var x = c.Id is { } id
            ? await db.Quotes.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw new NotFoundException("Quote", id)
            : db.Quotes.Add(new Quote { Number = await numbers.NextAsync(DocumentType.Quote, c.DocumentDate, ct) }).Entity;
        if (x.Status is not (QuoteStatus.Draft or QuoteStatus.Sent or QuoteStatus.Expired)) throw new DomainException("DOCUMENT_LOCKED", "This quote can no longer be edited.");
        x.CustomerId = c.CustomerId;
        x.DocumentDate = c.DocumentDate;
        x.ValidUntil = c.ValidUntil ?? c.DocumentDate.AddDays(30);
        // Extending an expired quote puts it back among the sent quotes.
        if (x.Status == QuoteStatus.Expired && x.ValidUntil >= Today) x.Status = QuoteStatus.Sent;
        x.Notes = c.Notes;
        await SalesMapping.FillAsync(db, x.Lines, c.Lines, () => new QuoteLine(), ct);
        x.Recalculate();
        await db.SaveChangesAsync(ct);
        return await Handle(new GetQuote(x.Id), ct);
    }

    public async Task<SalesDocumentDto> Handle(ChangeQuoteStatus c, CancellationToken ct)
    {
        var x = await db.Quotes.FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("Quote", c.Id);
        if (c.Status == QuoteStatus.Accepted) EnsureNotExpired(x);
        x.MoveTo(c.Status);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetQuote(x.Id), ct);
    }

    public async Task<SalesDocumentDto> Handle(ConvertQuoteToOrder c, CancellationToken ct)
    {
        var quote = await db.Quotes.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("Quote", c.Id);
        EnsureNotExpired(quote);
        if (quote.Status is QuoteStatus.Draft or QuoteStatus.Sent) quote.MoveTo(QuoteStatus.Accepted);
        quote.MoveTo(QuoteStatus.Converted);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var order = new SalesOrder
        {
            Number = await numbers.NextAsync(DocumentType.SalesOrder, today, ct), CustomerId = quote.CustomerId, QuoteId = quote.Id, WarehouseId = c.WarehouseId,
            DocumentDate = today, Notes = quote.Notes, PriceListId = await pricing.PriceListForAsync(quote.CustomerId, ct),
        };
        order.Lines.AddRange(quote.Lines.OrderBy(l => l.Position).Select(l => new SalesOrderLine
        {
            QuoteLineId = l.Id, VariantId = l.VariantId, Description = l.Description, Quantity = l.Quantity, UnitPriceHt = l.UnitPriceHt,
            DiscountPercent = l.DiscountPercent, TaxRate = l.TaxRate, Position = l.Position,
        }));
        order.Recalculate();
        db.SalesOrders.Add(order);
        audit.Record("QuoteConverted", nameof(Quote), quote.Id, new { quote.Number, Order = order.Number });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSalesOrder(order.Id), ct);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    /// <summary>An expired quote is not accepted or converted as is: prices may have changed, so its validity date is extended first.</summary>
    private static void EnsureNotExpired(Quote quote)
    {
        if (quote.IsExpired(Today)) throw new DomainException("QUOTE_EXPIRED", "This quote has expired: extend its validity date before accepting or converting it.");
    }

    // ----- Orders -----

    public Task<PagedResult<DocumentRow>> Handle(ListSalesOrders q, CancellationToken ct)
    {
        var src = db.SalesOrders.AsNoTracking();
        if (q.Status is { } s) src = src.Where(x => x.Status == s);
        if (q.CustomerId is { } c) src = src.Where(x => x.CustomerId == c);
        if (q.Channel is { } ch) src = src.Where(x => x.Channel == ch);
        if (q.Page.Like is { } like) src = src.Where(x => EF.Functions.ILike(x.Number, like) || EF.Functions.ILike(x.Customer!.Name, like));
        return src.OrderByDescending(x => x.DocumentDate).ThenByDescending(x => x.Number)
            .Select(x => new DocumentRow(x.Id, x.Number, x.DocumentDate, x.CustomerId, x.Customer!.Name, x.TotalTtc, x.Status.ToString(),
                x.Lines.Sum(l => l.Quantity) == 0 ? 0 : x.Lines.Sum(l => l.DeliveredQuantity) / x.Lines.Sum(l => l.Quantity), x.Channel.ToString(), 0)).ToPageAsync(q.Page, ct);
    }

    public async Task<SalesDocumentDto> Handle(GetSalesOrder q, CancellationToken ct)
    {
        var x = await db.SalesOrders.AsNoTracking().Include(d => d.Lines).Include(d => d.Customer).FirstOrDefaultAsync(d => d.Id == q.Id, ct) ?? throw new NotFoundException("SalesOrder", q.Id);
        var quoteNumber = x.QuoteId is { } qid ? await db.Quotes.Where(d => d.Id == qid).Select(d => d.Number).FirstOrDefaultAsync(ct) : null;
        return new SalesDocumentDto(x.Id, x.Number, x.CustomerId, x.Customer!.Name, x.DocumentDate, x.Status.ToString(), x.Notes, x.TotalHt, x.TotalTax, x.TotalTtc,
            await SalesMapping.LinesAsync(db, x.Lines, l => l.DeliveredQuantity, ct), WarehouseId: x.WarehouseId, SourceId: x.QuoteId, SourceNumber: quoteNumber, Channel: x.Channel,
            CreditOverrideReason: x.CreditOverrideReason);
    }

    public async Task<SalesDocumentDto> Handle(SaveSalesOrder c, CancellationToken ct)
    {
        var x = await SaveOrderAsync(c, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSalesOrder(x.Id), ct);
    }

    /// <summary>Creates or updates the draft order in the change tracker; the caller saves.</summary>
    internal async Task<SalesOrder> SaveOrderAsync(SaveSalesOrder c, CancellationToken ct)
    {
        var x = c.Id is { } id
            ? await db.SalesOrders.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw new NotFoundException("SalesOrder", id)
            : db.SalesOrders.Add(new SalesOrder { Number = await numbers.NextAsync(DocumentType.SalesOrder, c.DocumentDate, ct) }).Entity;
        if (x.Status != SalesOrderStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "Only a draft order can be edited.");
        x.CustomerId = c.CustomerId;
        x.WarehouseId = c.WarehouseId;
        x.DocumentDate = c.DocumentDate;
        x.Notes = c.Notes;
        x.PriceListId = await pricing.PriceListForAsync(c.CustomerId, ct);
        await SalesMapping.FillAsync(db, x.Lines, c.Lines, () => new SalesOrderLine(), ct);
        x.Recalculate();
        return x;
    }

    public async Task<SalesDocumentDto> Handle(ConfirmSalesOrder c, CancellationToken ct)
    {
        var x = await db.SalesOrders.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("SalesOrder", c.Id);
        Transitions.EnsureIn(x.Status, SalesOrderStatus.Draft);

        // Q3: the whole order is new commitment (a draft is not part of the outstanding). The counter sale, paid on the spot, is not checked.
        x.CreditOverrideReason = await credit.EnsureWithinLimitAsync(x.CustomerId, x.TotalTtc, c.CreditOverrideReason, nameof(SalesOrder), x.Id, x.Number, ct);
        await ConfirmAsync(x, reserve: true, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSalesOrder(x.Id), ct);
    }

    /// <summary>
    /// Confirms a draft order. A counter sale passes <paramref name="reserve"/> = false: its stock leaves in the
    /// same transaction, and the exit itself checks the free quantity under a row lock, so a reservation
    /// would only be written to be consumed a moment later.
    /// </summary>
    internal async Task ConfirmAsync(SalesOrder x, bool reserve, CancellationToken ct)
    {
        Transitions.EnsureIn(x.Status, SalesOrderStatus.Draft);
        if (x.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        // Reserve what is available (FEFO); a shortage stays visible as an unreserved quantity.
        foreach (var line in x.Lines.Where(_ => reserve))
        {
            line.ReservedQuantity = await stock.ReserveAsync(line.Id, line.VariantId, x.WarehouseId, line.Quantity, ct);
        }

        x.Status = SalesOrderStatus.Confirmed;
        audit.Record("SalesOrderConfirmed", nameof(SalesOrder), x.Id, new { x.Number, x.TotalTtc });
    }

    public async Task<SalesDocumentDto> Handle(CancelSalesOrder c, CancellationToken ct)
    {
        var x = await db.SalesOrders.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("SalesOrder", c.Id);
        Transitions.EnsureIn(x.Status, SalesOrderStatus.Draft, SalesOrderStatus.Confirmed);
        if (x.Lines.Any(l => l.DeliveredQuantity > 0)) throw new DomainException("ORDER_PARTIALLY_DELIVERED", "A partly delivered order cannot be cancelled.");
        var drafts = await ReleaseRestAsync(x, ct);
        x.Status = SalesOrderStatus.Cancelled;
        audit.Record("SalesOrderCancelled", nameof(SalesOrder), x.Id, new { x.Number, CancelledDeliveries = drafts });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSalesOrder(x.Id), ct);
    }

    public async Task<SalesDocumentDto> Handle(CloseSalesOrder c, CancellationToken ct)
    {
        var x = await db.SalesOrders.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("SalesOrder", c.Id);
        Transitions.EnsureIn(x.Status, SalesOrderStatus.PartiallyDelivered);
        var drafts = await ReleaseRestAsync(x, ct);
        x.Status = SalesOrderStatus.Closed;
        audit.Record("SalesOrderClosed", nameof(SalesOrder), x.Id, new
        {
            x.Number, CancelledDeliveries = drafts,
            Undelivered = x.Lines.Where(l => l.Quantity > l.DeliveredQuantity).Select(l => new { l.VariantId, Quantity = l.Quantity - l.DeliveredQuantity }).ToList(),
        });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSalesOrder(x.Id), ct);
    }

    /// <summary>
    /// Releases what is still reserved for the order and cancels its draft delivery notes, so nothing
    /// keeps stock promised (or serials held) for a rest that will never leave. Returns the cancelled note numbers.
    /// </summary>
    private async Task<List<string>> ReleaseRestAsync(SalesOrder x, CancellationToken ct)
    {
        foreach (var line in x.Lines)
        {
            await stock.ReleaseAsync(line.Id, null, ct);
            line.ReservedQuantity = 0;
        }

        var drafts = await db.DeliveryNotes.Where(d => d.SalesOrderId == x.Id && d.Status == DeliveryStatus.Draft).ToListAsync(ct);
        foreach (var d in drafts) d.Status = DeliveryStatus.Cancelled;
        return drafts.Select(d => d.Number).ToList();
    }
}
