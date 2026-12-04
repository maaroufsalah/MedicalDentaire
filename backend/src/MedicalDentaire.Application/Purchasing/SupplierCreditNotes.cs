using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Purchasing;

public sealed record SupplierCreditLineDto(Guid Id, Guid VariantId, string Sku, string Description, decimal Quantity, decimal UnitPriceHt, decimal DiscountPercent,
    decimal TaxRate, decimal TotalHt, decimal TotalTax, decimal TotalTtc, decimal Processed, Guid? GoodsReceiptLineId, string? LotNumber);

/// <summary>Where a credit note went: an invoice it settles (Kind "Invoice") or a refund paid to the customer (Kind "Refund", DocumentId = payment).</summary>
public sealed record CreditAllocationDto(Guid Id, Guid DocumentId, string Number, DateOnly Date, decimal Amount, string Kind = "Invoice");

public sealed record SupplierCreditNoteDto(Guid Id, string Number, Guid SupplierId, string SupplierName, SupplierCreditNoteType Type, SupplierCreditNoteStatus Status,
    DateOnly DocumentDate, string? SupplierReference, string Reason, string? Notes, Guid? SupplierInvoiceId, string? SupplierInvoiceNumber,
    Guid? SupplierReturnId, string? SupplierReturnNumber, ReceiptStatus? SupplierReturnStatus, decimal TotalHt, decimal TotalTax, decimal TotalTtc,
    decimal AllocatedAmount, decimal Available, decimal StockAdjustment, decimal PriceVariance,
    IReadOnlyList<SupplierCreditLineDto> Lines, IReadOnlyList<CreditAllocationDto> Allocations);

public sealed record SupplierCreditLineInput(Guid? Id, Guid VariantId, decimal Quantity, decimal UnitPriceHt, decimal DiscountPercent, string? Description = null, Guid? GoodsReceiptLineId = null);

public sealed record CreditAllocationInput(Guid DocumentId, decimal Amount);

public sealed record ListSupplierCreditNotes(PageRequest Page, SupplierCreditNoteStatus? Status, Guid? SupplierId) : IQuery<PagedResult<DocumentRow>>;

public sealed record GetSupplierCreditNote(Guid Id) : IQuery<SupplierCreditNoteDto>;

/// <summary>"Return" credit note for a supplier return: one line per returned line, priced at the invoiced price (receipt cost if not invoiced yet).</summary>
public sealed record CreateSupplierCreditNoteFromReturn(Guid SupplierReturnId) : ICommand<SupplierCreditNoteDto>;

/// <summary>"Discount" credit note on a validated supplier invoice: its lines with a zero price, to be filled with the discount per unit.</summary>
public sealed record CreateSupplierCreditNoteFromInvoice(Guid SupplierInvoiceId) : ICommand<SupplierCreditNoteDto>;

public sealed record SaveSupplierCreditNote(Guid? Id, Guid SupplierId, SupplierCreditNoteType Type, DateOnly DocumentDate, string? SupplierReference, string Reason,
    Guid? SupplierInvoiceId, string? Notes, IReadOnlyList<SupplierCreditLineInput> Lines) : ICommand<SupplierCreditNoteDto>;

/// <summary>
/// Validates the credit note: a return posts the stock exit of its supplier return (if still a draft); a discount lowers the
/// cost (CUMP pro rata of what is still in stock, the rest as a price variance). The amount then goes to the origin invoice.
/// </summary>
public sealed record ValidateSupplierCreditNote(Guid Id) : ICommand<SupplierCreditNoteDto>;

public sealed record CancelSupplierCreditNote(Guid Id) : ICommand<SupplierCreditNoteDto>;

/// <summary>Applies the available part of a validated credit note to open invoices of the same supplier.</summary>
public sealed record AllocateSupplierCreditNote(Guid Id, IReadOnlyList<CreditAllocationInput> Allocations) : ICommand<SupplierCreditNoteDto>;

internal sealed class SaveSupplierCreditNoteValidator : AbstractValidator<SaveSupplierCreditNote>
{
    public SaveSupplierCreditNoteValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
        RuleFor(x => x.SupplierReference).MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.DocumentNotes);
        RuleForEach(x => x.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.VariantId).NotEmpty();
            l.RuleFor(x => x.Quantity).GreaterThan(0);
            l.RuleFor(x => x.UnitPriceHt).GreaterThanOrEqualTo(0);
            l.RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100);
            l.RuleFor(x => x.Description).MaximumLength(ValidationRules.Text);
        });
    }
}

internal sealed class AllocateSupplierCreditNoteValidator : AbstractValidator<AllocateSupplierCreditNote>
{
    public AllocateSupplierCreditNoteValidator()
    {
        RuleFor(x => x.Allocations).NotEmpty();
        RuleForEach(x => x.Allocations).ChildRules(a => a.RuleFor(x => x.Amount).GreaterThan(0));
    }
}

internal sealed class SupplierCreditNoteHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit, ICurrentUser user, IPurchaseCostAdjuster costs,
    SupplierReturnHandlers returns)
    : IQueryHandler<ListSupplierCreditNotes, PagedResult<DocumentRow>>, IQueryHandler<GetSupplierCreditNote, SupplierCreditNoteDto>,
        ICommandHandler<CreateSupplierCreditNoteFromReturn, SupplierCreditNoteDto>, ICommandHandler<CreateSupplierCreditNoteFromInvoice, SupplierCreditNoteDto>,
        ICommandHandler<SaveSupplierCreditNote, SupplierCreditNoteDto>, ICommandHandler<ValidateSupplierCreditNote, SupplierCreditNoteDto>,
        ICommandHandler<CancelSupplierCreditNote, SupplierCreditNoteDto>, ICommandHandler<AllocateSupplierCreditNote, SupplierCreditNoteDto>
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public Task<PagedResult<DocumentRow>> Handle(ListSupplierCreditNotes q, CancellationToken ct)
    {
        var src = db.SupplierCreditNotes.AsNoTracking();
        if (q.Status is { } status) src = src.Where(x => x.Status == status);
        if (q.SupplierId is { } supplier) src = src.Where(x => x.SupplierId == supplier);
        if (q.Page.Like is { } like)
        {
            src = src.Where(x => EF.Functions.ILike(x.Number, like) || EF.Functions.ILike(x.Supplier!.Name, like) || (x.SupplierReference != null && EF.Functions.ILike(x.SupplierReference, like)));
        }

        return src.OrderByDescending(x => x.DocumentDate).ThenByDescending(x => x.Number)
            .Select(x => new DocumentRow(x.Id, x.Number, x.DocumentDate, x.SupplierId, x.Supplier!.Name, x.TotalTtc, x.Status.ToString(),
                x.TotalTtc == 0 ? 0 : x.AllocatedAmount / x.TotalTtc, x.Type.ToString(), x.TotalTtc - x.AllocatedAmount))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<SupplierCreditNoteDto> Handle(GetSupplierCreditNote q, CancellationToken ct)
    {
        var x = await db.SupplierCreditNotes.AsNoTracking().Include(d => d.Lines).Include(d => d.Supplier).FirstOrDefaultAsync(d => d.Id == q.Id, ct)
            ?? throw new NotFoundException("SupplierCreditNote", q.Id);
        var invoice = x.SupplierInvoiceId is { } iid ? await db.SupplierInvoices.Where(i => i.Id == iid).Select(i => i.Number).FirstOrDefaultAsync(ct) : null;
        var ret = x.SupplierReturnId is { } rid ? await db.SupplierReturns.Where(r => r.Id == rid).Select(r => new { r.Number, r.Status }).FirstOrDefaultAsync(ct) : null;
        var variants = await LineFiller.VariantsAsync(db, x.Lines.Select(l => l.VariantId), ct);
        var receiptLineIds = x.Lines.Where(l => l.GoodsReceiptLineId != null).Select(l => l.GoodsReceiptLineId!.Value).ToList();
        var lots = await db.GoodsReceiptLines.AsNoTracking().Where(l => receiptLineIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.LotNumber, ct);
        var allocations = await (from a in db.SupplierCreditAllocations.AsNoTracking()
                                 where a.SupplierCreditNoteId == x.Id
                                 join i in db.SupplierInvoices on a.SupplierInvoiceId equals i.Id
                                 orderby a.CreatedAt
                                 select new CreditAllocationDto(a.Id, i.Id, i.Number, a.AllocationDate, a.Amount)).ToListAsync(ct);
        var variance = await db.PurchasePriceVariances.Where(v => v.SupplierCreditNoteId == x.Id)
            .GroupBy(_ => 1).Select(g => new { Stock = g.Sum(v => v.StockAdjustment), Amount = g.Sum(v => v.Amount) }).FirstOrDefaultAsync(ct);
        return new SupplierCreditNoteDto(x.Id, x.Number, x.SupplierId, x.Supplier!.Name, x.Type, x.Status, x.DocumentDate, x.SupplierReference, x.Reason, x.Notes,
            x.SupplierInvoiceId, invoice, x.SupplierReturnId, ret?.Number, ret?.Status, x.TotalHt, x.TotalTax, x.TotalTtc, x.AllocatedAmount, x.Available,
            variance?.Stock ?? 0, variance?.Amount ?? 0,
            x.Lines.OrderBy(l => l.Position).Select(l => new SupplierCreditLineDto(l.Id, l.VariantId, variants.GetValueOrDefault(l.VariantId).Sku ?? "", l.Description, l.Quantity,
                l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax, l.TotalTtc, 0, l.GoodsReceiptLineId,
                l.GoodsReceiptLineId is { } rl ? lots.GetValueOrDefault(rl) : null)).ToList(),
            allocations);
    }

    public async Task<SupplierCreditNoteDto> Handle(CreateSupplierCreditNoteFromReturn c, CancellationToken ct)
    {
        var ret = await db.SupplierReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == c.SupplierReturnId, ct) ?? throw new NotFoundException("SupplierReturn", c.SupplierReturnId);
        if (await db.SupplierCreditNotes.AnyAsync(x => x.SupplierReturnId == ret.Id && x.Status != SupplierCreditNoteStatus.Cancelled, ct))
        {
            throw new DomainException("RETURN_ALREADY_CREDITED", "This supplier return already has a credit note.");
        }

        var receiptLineIds = ret.Lines.Select(l => l.GoodsReceiptLineId).ToList();
        var receiptLines = await db.GoodsReceiptLines.AsNoTracking().Where(l => receiptLineIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);

        // The supplier credits what it invoiced: take the price of the validated invoice line when there is one.
        var invoiced = await (from i in db.SupplierInvoices.AsNoTracking()
                              where i.Status != SupplierInvoiceStatus.Draft && i.Status != SupplierInvoiceStatus.Cancelled
                              from l in i.Lines
                              where l.GoodsReceiptLineId != null && receiptLineIds.Contains(l.GoodsReceiptLineId.Value)
                              select new { ReceiptLineId = l.GoodsReceiptLineId!.Value, l.UnitPriceHt, l.DiscountPercent, i.Id, i.DocumentDate }).ToListAsync(ct);
        var variants = await LineFiller.VariantsAsync(db, receiptLines.Values.Select(l => l.VariantId), ct);
        var note = new SupplierCreditNote
        {
            Number = await numbers.NextAsync(DocumentType.SupplierCreditNote, Today, ct), SupplierId = ret.SupplierId, Type = SupplierCreditNoteType.Return,
            DocumentDate = Today, Reason = ret.Reason, SupplierReturnId = ret.Id,
            SupplierInvoiceId = invoiced.OrderByDescending(i => i.DocumentDate).Select(i => (Guid?)i.Id).FirstOrDefault(),
        };
        var position = 0;
        foreach (var l in ret.Lines)
        {
            var rl = receiptLines[l.GoodsReceiptLineId];
            var price = invoiced.Where(i => i.ReceiptLineId == rl.Id).OrderByDescending(i => i.DocumentDate).FirstOrDefault();
            var v = variants[rl.VariantId];
            note.Lines.Add(new SupplierCreditNoteLine
            {
                GoodsReceiptLineId = rl.Id, VariantId = rl.VariantId, Description = v.Name + (rl.LotNumber is null ? "" : $" (lot {rl.LotNumber})"), Quantity = l.Quantity,
                UnitPriceHt = price?.UnitPriceHt ?? rl.UnitCost, DiscountPercent = price?.DiscountPercent ?? 0, TaxRate = v.TaxRate, Position = position++,
            });
        }

        note.Recalculate();
        db.SupplierCreditNotes.Add(note);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierCreditNote(note.Id), ct);
    }

    public async Task<SupplierCreditNoteDto> Handle(CreateSupplierCreditNoteFromInvoice c, CancellationToken ct)
    {
        var invoice = await db.SupplierInvoices.AsNoTracking().Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == c.SupplierInvoiceId, ct)
            ?? throw new NotFoundException("SupplierInvoice", c.SupplierInvoiceId);
        if (invoice.Status is SupplierInvoiceStatus.Draft or SupplierInvoiceStatus.Cancelled) throw new DomainException("INVOICE_NOT_ISSUED", "Only a validated invoice can be credited.");
        var note = new SupplierCreditNote
        {
            Number = await numbers.NextAsync(DocumentType.SupplierCreditNote, Today, ct), SupplierId = invoice.SupplierId, Type = SupplierCreditNoteType.Discount,
            DocumentDate = Today, Reason = "", SupplierInvoiceId = invoice.Id,
        };
        foreach (var l in invoice.Lines.OrderBy(l => l.Position))
        {
            note.Lines.Add(new SupplierCreditNoteLine
            {
                GoodsReceiptLineId = l.GoodsReceiptLineId, VariantId = l.VariantId, Description = l.Description, Quantity = l.Quantity, UnitPriceHt = 0, TaxRate = l.TaxRate, Position = l.Position,
            });
        }

        note.Recalculate();
        db.SupplierCreditNotes.Add(note);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierCreditNote(note.Id), ct);
    }

    public async Task<SupplierCreditNoteDto> Handle(SaveSupplierCreditNote c, CancellationToken ct)
    {
        var x = c.Id is { } id
            ? await db.SupplierCreditNotes.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw new NotFoundException("SupplierCreditNote", id)
            : db.SupplierCreditNotes.Add(new SupplierCreditNote { Number = await numbers.NextAsync(DocumentType.SupplierCreditNote, c.DocumentDate, ct), Type = c.Type }).Entity;
        if (x.Status != SupplierCreditNoteStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "A validated credit note cannot be edited.");
        if (x.Type != c.Type && x.SupplierReturnId is not null) throw new DomainException("CREDIT_TYPE_LOCKED", "A credit note created from a return stays a return.");
        if (c.Type == SupplierCreditNoteType.Return && x.SupplierReturnId is null) throw new DomainException("RETURN_REQUIRED", "A return credit note is created from a supplier return.");
        if (c.SupplierInvoiceId is { } invoiceId && !await db.SupplierInvoices.AnyAsync(i => i.Id == invoiceId && i.SupplierId == c.SupplierId, ct))
        {
            throw new NotFoundException("SupplierInvoice", invoiceId);
        }

        x.SupplierId = c.SupplierId;
        x.Type = c.Type;
        x.DocumentDate = c.DocumentDate;
        x.SupplierReference = string.IsNullOrWhiteSpace(c.SupplierReference) ? null : c.SupplierReference.Trim();
        x.Reason = c.Reason.Trim();
        x.SupplierInvoiceId = c.SupplierInvoiceId;
        x.Notes = c.Notes;

        // Lines of a return follow the returned goods: only their prices can change.
        var variants = await LineFiller.VariantsAsync(db, c.Lines.Select(l => l.VariantId), ct);
        var keep = c.Lines.Where(l => l.Id != null).Select(l => l.Id!.Value).ToHashSet();
        if (x.Type == SupplierCreditNoteType.Return && (c.Lines.Any(l => l.Id is null) || x.Lines.Any(l => !keep.Contains(l.Id))))
        {
            throw new DomainException("RETURN_LINES_LOCKED", "The lines of a return credit note come from the supplier return.");
        }

        x.Lines.RemoveAll(l => !keep.Contains(l.Id));
        var position = 0;
        foreach (var l in c.Lines)
        {
            var line = l.Id is { } lid
                ? x.Lines.FirstOrDefault(i => i.Id == lid) ?? throw new NotFoundException("SupplierCreditNoteLine", lid)
                : Add(x.Lines, new SupplierCreditNoteLine { VariantId = l.VariantId, TaxRate = variants[l.VariantId].TaxRate, GoodsReceiptLineId = l.GoodsReceiptLineId });
            if (x.Type != SupplierCreditNoteType.Return) line.Quantity = l.Quantity;
            line.Description = string.IsNullOrWhiteSpace(l.Description) ? variants[l.VariantId].Name : l.Description;
            line.UnitPriceHt = l.UnitPriceHt;
            line.DiscountPercent = l.DiscountPercent;
            line.Position = position++;
        }

        x.Recalculate();
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierCreditNote(x.Id), ct);
    }

    public async Task<SupplierCreditNoteDto> Handle(ValidateSupplierCreditNote c, CancellationToken ct)
    {
        var x = await db.SupplierCreditNotes.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("SupplierCreditNote", c.Id);
        Transitions.EnsureIn(x.Status, SupplierCreditNoteStatus.Draft);
        if (x.Lines.Count == 0 || x.TotalTtc <= 0) throw new DomainException("EMPTY_DOCUMENT", "The credit note has no amount.");
        if (string.IsNullOrWhiteSpace(x.Reason)) throw new DomainException("REASON_REQUIRED", "A reason is required.");
        var receiptLineIds = x.Lines.Where(l => l.GoodsReceiptLineId != null).Select(l => l.GoodsReceiptLineId!.Value).ToList();
        var receiptLines = await db.GoodsReceiptLines.Where(l => receiptLineIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        var today = Today;

        if (x.Type == SupplierCreditNoteType.Return)
        {
            var ret = await db.SupplierReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == x.SupplierReturnId, ct) ?? throw new DomainException("RETURN_REQUIRED", "A return credit note needs its supplier return.");
            foreach (var group in x.Lines.GroupBy(l => l.GoodsReceiptLineId))
            {
                var returned = ret.Lines.Where(l => l.GoodsReceiptLineId == group.Key).Sum(l => l.Quantity);
                if (group.Key is null || group.Sum(l => l.Quantity) > returned) throw new DomainException("CREDIT_TOO_LARGE", "Cannot credit more than was returned.");
            }

            // The credit note "return" is the commercial side of the supplier return: a draft return leaves the stock now.
            if (ret.Status == ReceiptStatus.Draft)
            {
                if (!user.Can(Security.Permissions.Purchasing.ManageReturns)) throw new ForbiddenException($"This action requires the {Security.Permissions.Purchasing.ManageReturns} permission.");
                await returns.ValidateAsync(ret, ct);
            }
            else if (ret.Status != ReceiptStatus.Validated)
            {
                throw new DomainException("RETURN_CANCELLED", "The supplier return is cancelled.");
            }

            // The returned units already left at their receipt cost: a credited price below (or above) that cost is a variance.
            foreach (var line in x.Lines)
            {
                var rl = receiptLines[line.GoodsReceiptLineId!.Value];
                await costs.AdjustAsync(rl, line.VariantId, line.Quantity, rl.UnitCost - line.NetUnitPrice, null, x.Id, today, ct, revalueStock: false);
            }
        }
        else
        {
            // A discount lowers the cost: CUMP for what is still in stock, price variance (gain) for the rest.
            foreach (var line in x.Lines)
            {
                var rl = line.GoodsReceiptLineId is { } rid ? receiptLines.GetValueOrDefault(rid) : null;
                await costs.AdjustAsync(rl, line.VariantId, line.Quantity, -line.NetUnitPrice, null, x.Id, today, ct);
            }
        }

        x.Status = SupplierCreditNoteStatus.Validated;
        x.ValidatedAt = DateTime.UtcNow;

        // Like a customer credit note, it first settles the invoice it comes from; any excess stays available.
        if (x.SupplierInvoiceId is { } invoiceId)
        {
            var invoice = await db.SupplierInvoices.FirstAsync(i => i.Id == invoiceId, ct);
            var amount = Math.Min(x.Available, Math.Max(0, invoice.Balance));
            if (amount > 0 && invoice.Status is not (SupplierInvoiceStatus.Draft or SupplierInvoiceStatus.Cancelled)) Allocate(x, invoice, amount, today);
        }

        audit.Record("SupplierCreditNoteValidated", nameof(SupplierCreditNote), x.Id, new { x.Number, Type = x.Type.ToString(), x.TotalTtc, x.SupplierReturnId, x.SupplierInvoiceId });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierCreditNote(x.Id), ct);
    }

    public async Task<SupplierCreditNoteDto> Handle(CancelSupplierCreditNote c, CancellationToken ct)
    {
        var x = await db.SupplierCreditNotes.FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("SupplierCreditNote", c.Id);
        Transitions.EnsureIn(x.Status, SupplierCreditNoteStatus.Draft);
        x.Status = SupplierCreditNoteStatus.Cancelled;
        audit.Record("SupplierCreditNoteCancelled", nameof(SupplierCreditNote), x.Id, new { x.Number });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierCreditNote(x.Id), ct);
    }

    public async Task<SupplierCreditNoteDto> Handle(AllocateSupplierCreditNote c, CancellationToken ct)
    {
        var x = await db.SupplierCreditNotes.FirstOrDefaultAsync(d => d.Id == c.Id, ct) ?? throw new NotFoundException("SupplierCreditNote", c.Id);
        Transitions.EnsureIn(x.Status, SupplierCreditNoteStatus.Validated);
        if (Domain.Payments.Allocation.Exceeds(c.Allocations.Sum(a => a.Amount), x.Available)) throw new DomainException("ALLOCATION_EXCEEDS_REMAINDER", "Allocations exceed the available amount of the credit note.");
        if (c.Allocations.Select(a => a.DocumentId).Distinct().Count() != c.Allocations.Count) throw new DomainException("ALLOCATION_DUPLICATE", "An invoice appears twice.");
        foreach (var a in c.Allocations)
        {
            var invoice = await db.SupplierInvoices.FirstOrDefaultAsync(i => i.Id == a.DocumentId && i.SupplierId == x.SupplierId, ct) ?? throw new NotFoundException("SupplierInvoice", a.DocumentId);
            if (invoice.Status is SupplierInvoiceStatus.Draft or SupplierInvoiceStatus.Cancelled) throw new DomainException("INVOICE_NOT_ISSUED", "Only validated invoices can be settled.");
            if (Domain.Payments.Allocation.Exceeds(a.Amount, invoice.Balance))
            {
                throw new DomainException("ALLOCATION_TOO_LARGE", $"{invoice.Number}: amount exceeds the balance.", new Dictionary<string, object?> { ["number"] = invoice.Number, ["balance"] = invoice.Balance });
            }

            Allocate(x, invoice, a.Amount, Today);
        }

        audit.Record("SupplierCreditNoteAllocated", nameof(SupplierCreditNote), x.Id, new { x.Number, Allocations = c.Allocations });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetSupplierCreditNote(x.Id), ct);
    }

    private void Allocate(SupplierCreditNote note, SupplierInvoice invoice, decimal amount, DateOnly date)
    {
        note.AllocatedAmount += amount;
        invoice.ApplyCredit(amount);
        db.SupplierCreditAllocations.Add(new SupplierCreditAllocation { SupplierCreditNoteId = note.Id, SupplierInvoiceId = invoice.Id, Amount = amount, AllocationDate = date });
    }

    private static T Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return item;
    }
}
