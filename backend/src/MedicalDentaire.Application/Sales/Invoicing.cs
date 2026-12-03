using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Sales;

public sealed record ListInvoices(PageRequest Page, InvoiceStatus? Status, Guid? CustomerId, bool? Overdue) : IQuery<PagedResult<DocumentRow>>;
public sealed record GetInvoice(Guid Id) : IQuery<SalesDocumentDto>;

/// <summary>Draft invoice from validated delivery notes of one customer (what is delivered and not yet invoiced).</summary>
public sealed record CreateInvoiceFromDeliveries(IReadOnlyList<Guid> DeliveryIds) : ICommand<SalesDocumentDto>;
public sealed record SaveInvoice(Guid? Id, Guid CustomerId, DateOnly DocumentDate, DateOnly? DueDate, string? Notes, IReadOnlyList<LineInput> Lines) : ICommand<SalesDocumentDto>;

/// <summary>Assigns the legal number (gapless) and locks the invoice.</summary>
public sealed record IssueInvoice(Guid Id) : ICommand<SalesDocumentDto>;
public sealed record DeleteDraftInvoice(Guid Id) : ICommand<Unit>;

public sealed record CreditLineInput(Guid InvoiceLineId, decimal Quantity);
public sealed record ListCreditNotes(PageRequest Page, CreditNoteStatus? Status, Guid? CustomerId) : IQuery<PagedResult<DocumentRow>>;
public sealed record GetCreditNote(Guid Id) : IQuery<SalesDocumentDto>;
public sealed record CreateCreditNote(Guid InvoiceId, string Reason, bool Restock, IReadOnlyList<CreditLineInput> Lines) : ICommand<SalesDocumentDto>;
public sealed record IssueCreditNote(Guid Id) : ICommand<SalesDocumentDto>;

internal sealed class SaveInvoiceValidator : AbstractValidator<SaveInvoice>
{
    public SaveInvoiceValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.DueDate).NotBefore(x => x.DocumentDate, ValidationCodes.DueBeforeDocumentDate, "The due date cannot precede the invoice date.");
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.DocumentNotes);
        RuleForEach(x => x.Lines).SetValidator(new LineInputValidator());
    }
}

internal sealed class CreateInvoiceFromDeliveriesValidator : AbstractValidator<CreateInvoiceFromDeliveries>
{
    public CreateInvoiceFromDeliveriesValidator() => RuleFor(x => x.DeliveryIds).NotEmpty();
}

internal sealed class CreateCreditNoteValidator : AbstractValidator<CreateCreditNote>
{
    public CreateCreditNoteValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(l => l.RuleFor(x => x.Quantity).GreaterThan(0));
        RuleFor(x => x.Lines).Must(l => l.Select(x => x.InvoiceLineId).Distinct().Count() == l.Count)
            .WithErrorCode(ValidationCodes.DuplicateEntries).WithMessage("An invoice line appears twice.");
    }
}

internal sealed class InvoicingHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit)
    : IQueryHandler<ListInvoices, PagedResult<DocumentRow>>, IQueryHandler<GetInvoice, SalesDocumentDto>, ICommandHandler<CreateInvoiceFromDeliveries, SalesDocumentDto>,
        ICommandHandler<SaveInvoice, SalesDocumentDto>, ICommandHandler<IssueInvoice, SalesDocumentDto>, ICommandHandler<DeleteDraftInvoice, Unit>,
        IQueryHandler<ListCreditNotes, PagedResult<DocumentRow>>, IQueryHandler<GetCreditNote, SalesDocumentDto>, ICommandHandler<CreateCreditNote, SalesDocumentDto>,
        ICommandHandler<IssueCreditNote, SalesDocumentDto>
{
    private static string DraftNumber() => "PROV-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    public Task<PagedResult<DocumentRow>> Handle(ListInvoices q, CancellationToken ct)
    {
        var src = db.Invoices.AsNoTracking();
        if (q.Status is { } s) src = src.Where(x => x.Status == s);
        if (q.CustomerId is { } c) src = src.Where(x => x.CustomerId == c);
        if (q.Overdue == true)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            src = src.Where(x => (x.Status == InvoiceStatus.Issued || x.Status == InvoiceStatus.PartiallyPaid) && x.DueDate < today);
        }

        if (q.Page.Like is { } like) src = src.Where(x => EF.Functions.ILike(x.Number, like) || EF.Functions.ILike(x.Customer!.Name, like));
        return src.OrderByDescending(x => x.DocumentDate).ThenByDescending(x => x.Number)
            .Select(x => new DocumentRow(x.Id, x.Number, x.DocumentDate, x.CustomerId, x.Customer!.Name, x.TotalTtc, x.Status.ToString(),
                x.TotalTtc == 0 ? 0 : (x.PaidAmount + x.CreditedAmount) / x.TotalTtc, null, x.TotalTtc - x.PaidAmount - x.CreditedAmount))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<SalesDocumentDto> Handle(GetInvoice q, CancellationToken ct)
    {
        var x = await db.Invoices.AsNoTracking().Include(d => d.Lines).Include(d => d.Customer).FirstOrDefaultAsync(d => d.Id == q.Id, ct) ?? throw new NotFoundException("Invoice", q.Id);
        var order = x.SalesOrderId is { } oid ? await db.SalesOrders.Where(o => o.Id == oid).Select(o => new { o.Number, o.Channel }).FirstOrDefaultAsync(ct) : null;

        // The channel tells the screen a counter-sale invoice can also be reprinted as a POS ticket.
        return new SalesDocumentDto(x.Id, x.Number, x.CustomerId, x.Customer!.Name, x.DocumentDate, x.Status.ToString(), x.Notes, x.TotalHt, x.TotalTax, x.TotalTtc,
            await SalesMapping.LinesAsync(db, x.Lines, l => l.CreditedQuantity, ct), SourceId: x.SalesOrderId, SourceNumber: order?.Number, DueDate: x.DueDate,
            PaidAmount: x.PaidAmount, CreditedAmount: x.CreditedAmount, Balance: x.Balance, Channel: order?.Channel);
    }

    // Payment terms per customer, read once per request (issuing compares the draft's due date with the terms).
    private readonly Dictionary<Guid, PaymentTerm?> _terms = [];

    private async Task<DateOnly> DueDateAsync(Guid customerId, DateOnly date, CancellationToken ct)
    {
        if (!_terms.TryGetValue(customerId, out var term))
        {
            _terms[customerId] = term = await db.Customers.Where(c => c.Id == customerId).Select(c => c.PaymentTerm).FirstOrDefaultAsync(ct);
        }

        return term?.DueDate(date) ?? date;
    }

    public async Task<SalesDocumentDto> Handle(CreateInvoiceFromDeliveries c, CancellationToken ct)
    {
        var deliveries = await db.DeliveryNotes.Include(d => d.Lines).Where(d => c.DeliveryIds.Contains(d.Id) && d.Status == DeliveryStatus.Validated).ToListAsync(ct);
        if (deliveries.Count == 0) throw new DomainException("NOTHING_TO_INVOICE", "Select validated delivery notes.");
        if (deliveries.Select(d => d.CustomerId).Distinct().Count() > 1) throw new DomainException("MIXED_CUSTOMERS", "All delivery notes must belong to the same customer.");
        var orderLineIds = deliveries.SelectMany(d => d.Lines).Select(l => l.SalesOrderLineId).Distinct().ToList();
        var orderLines = await db.SalesOrderLines.Where(l => orderLineIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        var invoice = await DraftFromDeliveriesAsync(deliveries, orderLines, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetInvoice(invoice.Id), ct);
    }

    /// <summary>Draft invoice of what the validated deliveries have not invoiced yet; the caller saves.</summary>
    internal async Task<Invoice> DraftFromDeliveriesAsync(IReadOnlyList<DeliveryNote> deliveries, IReadOnlyDictionary<Guid, SalesOrderLine> orderLines, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var invoice = new Invoice
        {
            Number = DraftNumber(), CustomerId = deliveries[0].CustomerId, DocumentDate = today,
            SalesOrderId = deliveries.Select(d => d.SalesOrderId).Distinct().Count() == 1 ? deliveries[0].SalesOrderId : null,
        };
        var position = 0;
        foreach (var dl in deliveries.SelectMany(d => d.Lines).Where(l => l.Quantity > l.InvoicedQuantity))
        {
            var ol = orderLines[dl.SalesOrderLineId];
            invoice.Lines.Add(new InvoiceLine
            {
                DeliveryNoteLineId = dl.Id, SalesOrderLineId = ol.Id, VariantId = dl.VariantId, Description = ol.Description, Quantity = dl.Quantity - dl.InvoicedQuantity,
                UnitPriceHt = ol.UnitPriceHt, DiscountPercent = ol.DiscountPercent, TaxRate = ol.TaxRate, Position = position++,
            });
        }

        if (invoice.Lines.Count == 0) throw new DomainException("NOTHING_TO_INVOICE", "These delivery notes are already invoiced.");
        invoice.DueDate = await DueDateAsync(invoice.CustomerId, today, ct);
        invoice.Recalculate();
        db.Invoices.Add(invoice);
        return invoice;
    }

    public async Task<SalesDocumentDto> Handle(SaveInvoice c, CancellationToken ct)
    {
        var x = c.Id is { } id
            ? await db.Invoices.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw new NotFoundException("Invoice", id)
            : db.Invoices.Add(new Invoice { Number = DraftNumber() }).Entity;
        if (x.Status != InvoiceStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "An issued invoice cannot be edited: create a credit note.");
        x.CustomerId = c.CustomerId;
        x.DocumentDate = c.DocumentDate;
        x.DueDate = c.DueDate ?? await DueDateAsync(c.CustomerId, c.DocumentDate, ct);
        x.Notes = c.Notes;
        // Lines coming from deliveries keep their link; new manual lines are added.
        var linked = x.Lines.Where(l => l.DeliveryNoteLineId != null).ToDictionary(l => l.Id);
        var keptIds = c.Lines.Where(l => l.Id != null).Select(l => l.Id!.Value).ToHashSet();
        x.Lines.RemoveAll(l => !keptIds.Contains(l.Id));
        var variants = await LineFiller.VariantsAsync(db, c.Lines.Select(l => l.VariantId), ct);
        var position = 0;
        foreach (var l in c.Lines)
        {
            var line = l.Id is { } lid ? x.Lines.First(i => i.Id == lid) : Add(x.Lines, new InvoiceLine { VariantId = l.VariantId, TaxRate = variants[l.VariantId].TaxRate });
            if (!linked.ContainsKey(line.Id)) line.Quantity = l.Quantity;
            line.Description = string.IsNullOrWhiteSpace(l.Description) ? variants[l.VariantId].Name : l.Description;
            line.UnitPriceHt = l.UnitPriceHt;
            line.DiscountPercent = l.DiscountPercent;
            line.Position = position++;
        }

        x.Recalculate();
        await db.SaveChangesAsync(ct);
        return await Handle(new GetInvoice(x.Id), ct);
    }

    public async Task<SalesDocumentDto> Handle(IssueInvoice c, CancellationToken ct)
    {
        var x = await db.Invoices.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("Invoice", c.Id);
        Domain.Common.Transitions.EnsureIn(x.Status, InvoiceStatus.Draft);
        if (x.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        var deliveryLineIds = x.Lines.Where(l => l.DeliveryNoteLineId != null).Select(l => l.DeliveryNoteLineId!.Value).ToList();
        var deliveryLines = await db.DeliveryNoteLines.Where(l => deliveryLineIds.Contains(l.Id)).ToListAsync(ct);
        var orderLineIds = x.Lines.Where(l => l.SalesOrderLineId != null).Select(l => l.SalesOrderLineId!.Value).Distinct().ToList();
        var orders = await db.SalesOrders.Include(o => o.Lines).Where(o => o.Lines.Any(l => orderLineIds.Contains(l.Id))).ToListAsync(ct);
        await IssueAsync(x, deliveryLines, orders, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetInvoice(x.Id), ct);
    }

    /// <summary>
    /// Gives the draft its legal number and marks the delivered and ordered quantities as invoiced.
    /// The caller passes the delivery lines and orders behind the invoice lines, and saves.
    /// </summary>
    internal async Task IssueAsync(Invoice x, IReadOnlyList<DeliveryNoteLine> deliveryLines, IReadOnlyList<SalesOrder> orders, CancellationToken ct)
    {
        Domain.Common.Transitions.EnsureIn(x.Status, InvoiceStatus.Draft);
        if (x.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        // The invoice is dated the day it is issued; a due date that came from the payment terms follows
        // that date, while a due date typed by hand on the draft is kept.
        var draftDate = x.DocumentDate;
        var fromTerms = x.DueDate is null || x.DueDate == await DueDateAsync(x.CustomerId, draftDate, ct);
        x.DocumentDate = DateOnly.FromDateTime(DateTime.UtcNow);
        x.Number = await numbers.NextAsync(DocumentType.Invoice, x.DocumentDate, ct);
        if (fromTerms) x.DueDate = await DueDateAsync(x.CustomerId, x.DocumentDate, ct);
        x.Status = InvoiceStatus.Issued;
        x.IssuedAt = DateTime.UtcNow;
        x.Recalculate();

        foreach (var line in x.Lines.Where(l => l.DeliveryNoteLineId != null))
        {
            var dl = deliveryLines.First(d => d.Id == line.DeliveryNoteLineId);
            if (dl.InvoicedQuantity + line.Quantity > dl.Quantity) throw new DomainException("ALREADY_INVOICED", "Part of these deliveries is already invoiced.");
            dl.InvoicedQuantity += line.Quantity;
        }

        foreach (var line in x.Lines.Where(l => l.SalesOrderLineId != null))
        {
            orders.SelectMany(o => o.Lines).First(l => l.Id == line.SalesOrderLineId).InvoicedQuantity += line.Quantity;
        }

        foreach (var o in orders) o.RefreshStatus();
        audit.Record("InvoiceIssued", nameof(Invoice), x.Id, new { x.Number, x.TotalTtc });
    }

    public async Task<Unit> Handle(DeleteDraftInvoice c, CancellationToken ct)
    {
        var x = await db.Invoices.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("Invoice", c.Id);
        if (x.Status != InvoiceStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "An issued invoice cannot be deleted: create a credit note.");
        x.Lines.Clear();
        db.Remove(x);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    // ----- Credit notes -----

    public Task<PagedResult<DocumentRow>> Handle(ListCreditNotes q, CancellationToken ct)
    {
        var src = db.CreditNotes.AsNoTracking();
        if (q.Status is { } s) src = src.Where(x => x.Status == s);
        if (q.CustomerId is { } c) src = src.Where(x => x.CustomerId == c);
        if (q.Page.Like is { } like) src = src.Where(x => EF.Functions.ILike(x.Number, like) || EF.Functions.ILike(x.Customer!.Name, like));
        return (from x in src
                join i in db.Invoices on x.InvoiceId equals i.Id
                orderby x.DocumentDate descending, x.Number descending
                select new DocumentRow(x.Id, x.Number, x.DocumentDate, x.CustomerId, x.Customer!.Name, x.TotalTtc, x.Status.ToString(), 0, i.Number, x.TotalTtc - x.RefundedAmount))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<SalesDocumentDto> Handle(GetCreditNote q, CancellationToken ct)
    {
        var x = await db.CreditNotes.AsNoTracking().Include(d => d.Lines).Include(d => d.Customer).FirstOrDefaultAsync(d => d.Id == q.Id, ct) ?? throw new NotFoundException("CreditNote", q.Id);
        var invoiceNumber = await db.Invoices.Where(i => i.Id == x.InvoiceId).Select(i => i.Number).FirstAsync(ct);
        return new SalesDocumentDto(x.Id, x.Number, x.CustomerId, x.Customer!.Name, x.DocumentDate, x.Status.ToString(), x.Notes, x.TotalHt, x.TotalTax, x.TotalTtc,
            await SalesMapping.LinesAsync(db, x.Lines, _ => 0, ct), WarehouseId: x.WarehouseId, SourceId: x.InvoiceId, SourceNumber: invoiceNumber,
            PaidAmount: x.RefundedAmount, Balance: x.TotalTtc - x.RefundedAmount, Reason: x.Reason, Restock: x.Restock);
    }

    public async Task<SalesDocumentDto> Handle(CreateCreditNote c, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == c.InvoiceId, ct) ?? throw new NotFoundException("Invoice", c.InvoiceId);
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled) throw new DomainException("INVOICE_NOT_ISSUED", "Only an issued invoice can be credited.");
        var warehouse = invoice.SalesOrderId is { } oid ? await db.SalesOrders.Where(o => o.Id == oid).Select(o => (Guid?)o.WarehouseId).FirstOrDefaultAsync(ct)
            : await db.Warehouses.Where(w => w.IsDefault).Select(w => (Guid?)w.Id).FirstOrDefaultAsync(ct);
        var credit = new CreditNote
        {
            Number = await numbers.NextAsync(DocumentType.CreditNote, DateOnly.FromDateTime(DateTime.UtcNow), ct), CustomerId = invoice.CustomerId, InvoiceId = invoice.Id,
            DocumentDate = DateOnly.FromDateTime(DateTime.UtcNow), Reason = c.Reason.Trim(), Restock = c.Restock, WarehouseId = warehouse,
        };
        var deliveryLineIds = invoice.Lines.Where(l => l.DeliveryNoteLineId != null).Select(l => l.DeliveryNoteLineId!.Value).ToList();
        var lots = await db.DeliveryNoteLines.Where(l => deliveryLineIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => (l.LotId, l.Serials), ct);
        var position = 0;
        foreach (var input in c.Lines)
        {
            var il = invoice.Lines.FirstOrDefault(l => l.Id == input.InvoiceLineId) ?? throw new NotFoundException("InvoiceLine", input.InvoiceLineId);
            if (input.Quantity > il.Quantity - il.CreditedQuantity) throw new DomainException("CREDIT_TOO_LARGE", "Cannot credit more than invoiced.");
            var source = il.DeliveryNoteLineId is { } dlId && lots.TryGetValue(dlId, out var s) ? s : (null, []);
            credit.Lines.Add(new CreditNoteLine
            {
                InvoiceLineId = il.Id, VariantId = il.VariantId, Description = il.Description, Quantity = input.Quantity, UnitPriceHt = il.UnitPriceHt,
                DiscountPercent = il.DiscountPercent, TaxRate = il.TaxRate, Position = position++, LotId = source.Item1,
                Serials = source.Item2.Take((int)Math.Floor(input.Quantity)).ToList(),
            });
        }

        credit.Recalculate();
        db.CreditNotes.Add(credit);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetCreditNote(credit.Id), ct);
    }

    public async Task<SalesDocumentDto> Handle(IssueCreditNote c, CancellationToken ct)
    {
        var credit = await db.CreditNotes.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("CreditNote", c.Id);
        Domain.Common.Transitions.EnsureIn(credit.Status, CreditNoteStatus.Draft);
        var invoice = await db.Invoices.Include(i => i.Lines).FirstAsync(i => i.Id == credit.InvoiceId, ct);
        foreach (var line in credit.Lines)
        {
            var il = invoice.Lines.First(l => l.Id == line.InvoiceLineId);
            if (line.Quantity > il.Quantity - il.CreditedQuantity) throw new DomainException("CREDIT_TOO_LARGE", "Cannot credit more than invoiced.");
            il.CreditedQuantity += line.Quantity;
        }

        // The credit reduces what the customer owes on that invoice; any excess stays as a customer credit to refund.
        var applied = Math.Min(credit.TotalTtc, Math.Max(0, invoice.Balance));
        invoice.CreditedAmount += applied;
        invoice.RefreshPaymentStatus();

        if (credit.Restock && credit.WarehouseId is { } wh)
        {
            var location = await db.Locations.Where(l => l.WarehouseId == wh).OrderByDescending(l => l.IsDefault).Select(l => l.Id).FirstAsync(ct);
            var customer = await db.Customers.Where(x => x.Id == credit.CustomerId).Select(x => x.Name).FirstAsync(ct);
            await stock.PostAsync(new StockPosting(MovementType.CustomerReturn, nameof(CreditNote), credit.Id, credit.Number,
                credit.Lines.Select(l => new StockLine(l.VariantId, l.Quantity, null, location, l.LotId, Serials: l.Serials, SourceLineId: l.Id)).ToList(),
                credit.CustomerId, customer, credit.Reason), ct);
        }

        credit.Status = CreditNoteStatus.Issued;
        credit.IssuedAt = DateTime.UtcNow;
        credit.RefundedAmount = applied;
        audit.Record("CreditNoteIssued", nameof(CreditNote), credit.Id, new { credit.Number, Invoice = invoice.Number, credit.TotalTtc, credit.Restock });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetCreditNote(credit.Id), ct);
    }

    private static T Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return item;
    }
}
