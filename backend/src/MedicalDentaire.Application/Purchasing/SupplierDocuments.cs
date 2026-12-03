using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Purchasing;

// ---------- Supplier invoices ----------

public sealed record SupplierInvoiceDto(Guid Id, string Number, Guid SupplierId, string SupplierName, string? SupplierReference, DateOnly DocumentDate, DateOnly? DueDate,
    SupplierInvoiceStatus Status, string? Notes, decimal TotalHt, decimal TotalTax, decimal TotalTtc, decimal PaidAmount, decimal Balance, IReadOnlyList<DocLineDto> Lines,
    decimal CreditedAmount = 0, decimal PriceVariance = 0);

public sealed record ListSupplierInvoices(PageRequest Page, SupplierInvoiceStatus? Status, Guid? SupplierId) : IQuery<PagedResult<DocumentRow>>;

public sealed record GetSupplierInvoice(Guid Id) : IQuery<SupplierInvoiceDto>;

/// <summary>Draft invoice from validated receipts: one line per accepted, not yet invoiced receipt line.</summary>
public sealed record CreateSupplierInvoiceFromReceipts(IReadOnlyList<Guid> ReceiptIds) : ICommand<SupplierInvoiceDto>;

public sealed record SaveSupplierInvoice(Guid? Id, Guid SupplierId, string? SupplierReference, DateOnly DocumentDate, DateOnly? DueDate, string? Notes, IReadOnlyList<LineInput> Lines) : ICommand<SupplierInvoiceDto>;

public sealed record ValidateSupplierInvoice(Guid Id) : ICommand<SupplierInvoiceDto>;

internal sealed class CreateSupplierInvoiceFromReceiptsValidator : AbstractValidator<CreateSupplierInvoiceFromReceipts>
{
    public CreateSupplierInvoiceFromReceiptsValidator() => RuleFor(x => x.ReceiptIds).NotEmpty();
}

internal sealed class SaveSupplierInvoiceValidator : AbstractValidator<SaveSupplierInvoice>
{
    public SaveSupplierInvoiceValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.SupplierReference).MaximumLength(100);
        RuleFor(x => x.DueDate).NotBefore(x => x.DocumentDate, ValidationCodes.DueBeforeDocumentDate, "The due date cannot precede the invoice date.");
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.DocumentNotes);
        RuleForEach(x => x.Lines).SetValidator(new LineInputValidator());
    }
}

internal sealed class SupplierInvoiceHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit, IPurchaseCostAdjuster costs)
    : IQueryHandler<ListSupplierInvoices, PagedResult<DocumentRow>>, IQueryHandler<GetSupplierInvoice, SupplierInvoiceDto>,
        ICommandHandler<CreateSupplierInvoiceFromReceipts, SupplierInvoiceDto>, ICommandHandler<SaveSupplierInvoice, SupplierInvoiceDto>, ICommandHandler<ValidateSupplierInvoice, SupplierInvoiceDto>
{
    public Task<PagedResult<DocumentRow>> Handle(ListSupplierInvoices q, CancellationToken ct)
    {
        var src = db.SupplierInvoices.AsNoTracking();
        if (q.Status is { } status) src = src.Where(i => i.Status == status);
        if (q.SupplierId is { } supplier) src = src.Where(i => i.SupplierId == supplier);
        if (q.Page.Like is { } like) src = src.Where(i => EF.Functions.ILike(i.Number, like) || EF.Functions.ILike(i.Supplier!.Name, like) || (i.SupplierReference != null && EF.Functions.ILike(i.SupplierReference, like)));
        return src.OrderByDescending(i => i.DocumentDate).ThenByDescending(i => i.Number)
            .Select(i => new DocumentRow(i.Id, i.Number, i.DocumentDate, i.SupplierId, i.Supplier!.Name, i.TotalTtc, i.Status.ToString(), i.TotalTtc == 0 ? 0 : (i.PaidAmount + i.CreditedAmount) / i.TotalTtc, i.SupplierReference, i.TotalTtc - i.PaidAmount - i.CreditedAmount))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<SupplierInvoiceDto> Handle(GetSupplierInvoice q, CancellationToken ct)
    {
        var i = await db.SupplierInvoices.AsNoTracking().Include(x => x.Lines).Include(x => x.Supplier).FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("SupplierInvoice", q.Id);
        var variants = await LineFiller.VariantsAsync(db, i.Lines.Select(l => l.VariantId), ct);
        var variance = await db.PurchasePriceVariances.Where(v => v.SupplierInvoiceId == i.Id).SumAsync(v => (decimal?)v.Amount, ct) ?? 0;
        return new SupplierInvoiceDto(i.Id, i.Number, i.SupplierId, i.Supplier!.Name, i.SupplierReference, i.DocumentDate, i.DueDate, i.Status, i.Notes, i.TotalHt, i.TotalTax, i.TotalTtc, i.PaidAmount, i.Balance,
            i.Lines.OrderBy(l => l.Position).Select(l => new DocLineDto(l.Id, l.VariantId, variants.GetValueOrDefault(l.VariantId).Sku ?? "", l.Description, l.Quantity, l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax, l.TotalTtc, 0)).ToList(),
            i.CreditedAmount, variance);
    }

    public async Task<SupplierInvoiceDto> Handle(CreateSupplierInvoiceFromReceipts c, CancellationToken ct)
    {
        var receipts = await db.GoodsReceipts.Include(r => r.Lines).Where(r => c.ReceiptIds.Contains(r.Id) && r.Status == ReceiptStatus.Validated).ToListAsync(ct);
        if (receipts.Count == 0) throw new DomainException("NOTHING_TO_INVOICE", "Select validated receipts.");
        if (receipts.Select(r => r.SupplierId).Distinct().Count() > 1) throw new DomainException("MIXED_SUPPLIERS", "All receipts must come from the same supplier.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var invoice = new SupplierInvoice { Number = await numbers.NextAsync(DocumentType.SupplierInvoice, today, ct), SupplierId = receipts[0].SupplierId, DocumentDate = today };
        var lines = receipts.SelectMany(r => r.Lines).Where(l => l.AcceptedQuantity - l.ReturnedQuantity - l.InvoicedQuantity > 0).ToList();
        if (lines.Count == 0) throw new DomainException("NOTHING_TO_INVOICE", "These receipts are already fully invoiced.");
        var variants = await LineFiller.VariantsAsync(db, lines.Select(l => l.VariantId), ct);
        var position = 0;
        foreach (var l in lines)
        {
            var v = variants[l.VariantId];
            invoice.Lines.Add(new SupplierInvoiceLine
            {
                GoodsReceiptLineId = l.Id, VariantId = l.VariantId, Description = v.Name + (l.LotNumber is null ? "" : $" (lot {l.LotNumber})"),
                Quantity = l.AcceptedQuantity - l.ReturnedQuantity - l.InvoicedQuantity, UnitPriceHt = l.UnitCost, TaxRate = v.TaxRate, Position = position++,
            });
        }

        invoice.DueDate = await DueDateAsync(invoice.SupplierId, today, ct);
        invoice.Recalculate();
        db.SupplierInvoices.Add(invoice);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierInvoice(invoice.Id), ct);
    }

    private async Task<DateOnly> DueDateAsync(Guid supplierId, DateOnly date, CancellationToken ct)
    {
        // Law 69-21 (D72): the supplier's payment term, or else the default delay setting.
        var term = await db.Suppliers.Where(s => s.Id == supplierId).Select(s => s.PaymentTerm).FirstOrDefaultAsync(ct);
        return term?.DueDate(date) ?? date.AddDays((await Accounting.AccountingSettingsLoader.LoadAsync(db, ct)).DefaultPaymentDays);
    }

    public async Task<SupplierInvoiceDto> Handle(SaveSupplierInvoice c, CancellationToken ct)
    {
        var i = c.Id is { } id
            ? await db.SupplierInvoices.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("SupplierInvoice", id)
            : db.SupplierInvoices.Add(new SupplierInvoice { Number = await numbers.NextAsync(DocumentType.SupplierInvoice, c.DocumentDate, ct) }).Entity;
        if (i.Status != SupplierInvoiceStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "A validated invoice cannot be edited.");
        i.SupplierId = c.SupplierId;
        i.SupplierReference = c.SupplierReference;
        i.DocumentDate = c.DocumentDate;
        i.DueDate = c.DueDate ?? await DueDateAsync(c.SupplierId, c.DocumentDate, ct);
        i.Notes = c.Notes;
        var variants = await LineFiller.VariantsAsync(db, c.Lines.Select(l => l.VariantId), ct);
        var keep = c.Lines.Where(l => l.Id != null).Select(l => l.Id!.Value).ToHashSet();
        i.Lines.RemoveAll(l => !keep.Contains(l.Id));
        var position = 0;
        foreach (var l in c.Lines)
        {
            var line = l.Id is { } lid ? i.Lines.First(x => x.Id == lid) : Add(i.Lines, new SupplierInvoiceLine { VariantId = l.VariantId, TaxRate = variants[l.VariantId].TaxRate });
            line.Description = string.IsNullOrWhiteSpace(l.Description) ? variants[l.VariantId].Name : l.Description;
            line.Quantity = l.Quantity;
            line.UnitPriceHt = l.UnitPriceHt;
            line.DiscountPercent = l.DiscountPercent;
            line.Position = position++;
        }

        i.Recalculate();
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierInvoice(i.Id), ct);
    }

    public async Task<SupplierInvoiceDto> Handle(ValidateSupplierInvoice c, CancellationToken ct)
    {
        var i = await db.SupplierInvoices.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("SupplierInvoice", c.Id);
        if (i.Status != SupplierInvoiceStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "Already validated.");
        if (i.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        var receiptLineIds = i.Lines.Where(l => l.GoodsReceiptLineId != null).Select(l => l.GoodsReceiptLineId!.Value).ToList();
        var receiptLines = await db.GoodsReceiptLines.Where(l => receiptLineIds.Contains(l.Id)).ToListAsync(ct);
        foreach (var line in i.Lines.Where(l => l.GoodsReceiptLineId != null))
        {
            var receiptLine = receiptLines.First(r => r.Id == line.GoodsReceiptLineId);
            receiptLine.InvoicedQuantity += line.Quantity;

            // Invoiced at another price than received (Q1): the CUMP follows for what is still in stock, the rest is a variance.
            await costs.AdjustAsync(receiptLine, line.VariantId, line.Quantity, line.NetUnitPrice - receiptLine.UnitCost, i.Id, null, i.DocumentDate, ct);
        }

        i.Status = SupplierInvoiceStatus.Validated;
        audit.Record("SupplierInvoiceValidated", nameof(SupplierInvoice), i.Id, new { i.Number, i.TotalTtc });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierInvoice(i.Id), ct);
    }

    private static T Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return item;
    }
}

// ---------- Supplier returns ----------

public sealed record SupplierReturnLineInput(Guid GoodsReceiptLineId, decimal Quantity, IReadOnlyList<string> Serials);

public sealed record SupplierReturnDto(Guid Id, string Number, Guid GoodsReceiptId, string ReceiptNumber, string SupplierName, DateOnly ReturnDate, string Reason, ReceiptStatus Status,
    IReadOnlyList<SupplierReturnLineDto> Lines, Guid SupplierId = default, Guid? CreditNoteId = null, string? CreditNoteNumber = null);

public sealed record SupplierReturnLineDto(Guid Id, Guid GoodsReceiptLineId, string Sku, string Name, string? LotNumber, decimal Quantity, IReadOnlyList<string> Serials);

public sealed record ListSupplierReturns(PageRequest Page) : IQuery<PagedResult<DocumentRow>>;

public sealed record GetSupplierReturn(Guid Id) : IQuery<SupplierReturnDto>;

public sealed record CreateSupplierReturn(Guid GoodsReceiptId, string Reason, IReadOnlyList<SupplierReturnLineInput> Lines) : ICommand<SupplierReturnDto>;

public sealed record ValidateSupplierReturn(Guid Id) : ICommand<SupplierReturnDto>;

internal sealed class CreateSupplierReturnValidator : AbstractValidator<CreateSupplierReturn>
{
    public CreateSupplierReturnValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(ValidationRules.Text);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(l => l.RuleFor(x => x.Quantity).GreaterThan(0));
    }
}

internal sealed class SupplierReturnHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit)
    : IQueryHandler<ListSupplierReturns, PagedResult<DocumentRow>>, IQueryHandler<GetSupplierReturn, SupplierReturnDto>,
        ICommandHandler<CreateSupplierReturn, SupplierReturnDto>, ICommandHandler<ValidateSupplierReturn, SupplierReturnDto>
{
    public Task<PagedResult<DocumentRow>> Handle(ListSupplierReturns q, CancellationToken ct) =>
        (from r in db.SupplierReturns.AsNoTracking()
         join s in db.Suppliers on r.SupplierId equals s.Id
         join g in db.GoodsReceipts on r.GoodsReceiptId equals g.Id
         orderby r.ReturnDate descending, r.Number descending
         select new DocumentRow(r.Id, r.Number, r.ReturnDate, r.SupplierId, s.Name, 0, r.Status.ToString(), 0, g.Number, 0)).ToPageAsync(q.Page, ct);

    public async Task<SupplierReturnDto> Handle(GetSupplierReturn q, CancellationToken ct)
    {
        var r = await db.SupplierReturns.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("SupplierReturn", q.Id);
        var receipt = await db.GoodsReceipts.AsNoTracking().Include(g => g.Lines).Include(g => g.Supplier).FirstAsync(g => g.Id == r.GoodsReceiptId, ct);
        var variants = await LineFiller.VariantsAsync(db, receipt.Lines.Select(l => l.VariantId), ct);
        var credit = await db.SupplierCreditNotes.AsNoTracking().Where(c => c.SupplierReturnId == r.Id && c.Status != SupplierCreditNoteStatus.Cancelled)
            .Select(c => new { c.Id, c.Number }).FirstOrDefaultAsync(ct);
        return new SupplierReturnDto(r.Id, r.Number, r.GoodsReceiptId, receipt.Number, receipt.Supplier!.Name, r.ReturnDate, r.Reason, r.Status,
            r.Lines.Select(l =>
            {
                var rl = receipt.Lines.First(x => x.Id == l.GoodsReceiptLineId);
                var v = variants[rl.VariantId];
                return new SupplierReturnLineDto(l.Id, l.GoodsReceiptLineId, v.Sku, v.Name, rl.LotNumber, l.Quantity, l.Serials);
            }).ToList(), r.SupplierId, credit?.Id, credit?.Number);
    }

    public async Task<SupplierReturnDto> Handle(CreateSupplierReturn c, CancellationToken ct)
    {
        var receipt = await db.GoodsReceipts.Include(g => g.Lines).FirstOrDefaultAsync(g => g.Id == c.GoodsReceiptId, ct) ?? throw new NotFoundException("GoodsReceipt", c.GoodsReceiptId);
        if (receipt.Status != ReceiptStatus.Validated) throw new DomainException("RECEIPT_NOT_VALIDATED", "Only a validated receipt can be returned.");
        foreach (var l in c.Lines)
        {
            var rl = receipt.Lines.FirstOrDefault(x => x.Id == l.GoodsReceiptLineId) ?? throw new NotFoundException("GoodsReceiptLine", l.GoodsReceiptLineId);
            if (l.Quantity > rl.AcceptedQuantity - rl.ReturnedQuantity) throw new DomainException("RETURN_TOO_LARGE", "Cannot return more than was received.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var ret = new SupplierReturn { Number = await numbers.NextAsync(DocumentType.SupplierReturn, today, ct), GoodsReceiptId = receipt.Id, SupplierId = receipt.SupplierId, ReturnDate = today, Reason = c.Reason.Trim() };
        ret.Lines.AddRange(c.Lines.Select(l => new SupplierReturnLine { GoodsReceiptLineId = l.GoodsReceiptLineId, Quantity = l.Quantity, Serials = l.Serials.ToList() }));
        db.SupplierReturns.Add(ret);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierReturn(ret.Id), ct);
    }

    public async Task<SupplierReturnDto> Handle(ValidateSupplierReturn c, CancellationToken ct)
    {
        var ret = await db.SupplierReturns.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("SupplierReturn", c.Id);
        await ValidateAsync(ret, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierReturn(ret.Id), ct);
    }

    /// <summary>Posts the stock exit of a draft return (also called by a "return" supplier credit note); the caller saves.</summary>
    internal async Task ValidateAsync(SupplierReturn ret, CancellationToken ct)
    {
        if (ret.Status != ReceiptStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "Already validated.");
        var receipt = await db.GoodsReceipts.Include(g => g.Lines).FirstAsync(g => g.Id == ret.GoodsReceiptId, ct);
        var supplier = await db.Suppliers.Where(s => s.Id == ret.SupplierId).Select(s => s.Name).FirstAsync(ct);
        var stockLines = ret.Lines.Select(l =>
        {
            var rl = receipt.Lines.First(x => x.Id == l.GoodsReceiptLineId);
            rl.ReturnedQuantity += l.Quantity;
            return new StockLine(rl.VariantId, l.Quantity, rl.LocationId, null, rl.LotId, rl.LotNumber, Serials: l.Serials, UnitCost: rl.UnitCost, SourceLineId: l.Id);
        }).ToList();
        await stock.PostAsync(new StockPosting(MovementType.SupplierReturn, nameof(SupplierReturn), ret.Id, ret.Number, stockLines, ret.SupplierId, supplier, ret.Reason), ct);
        ret.Status = ReceiptStatus.Validated;
        audit.Record("SupplierReturnValidated", nameof(SupplierReturn), ret.Id, new { ret.Number, ret.Reason });
    }
}
