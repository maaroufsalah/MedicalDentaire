using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Purchasing;

public sealed record LineInput(Guid? Id, Guid VariantId, decimal Quantity, decimal UnitPriceHt, decimal DiscountPercent, string? Description = null);

public sealed record DocLineDto(Guid Id, Guid VariantId, string Sku, string Description, decimal Quantity, decimal UnitPriceHt, decimal DiscountPercent,
    decimal TaxRate, decimal TotalHt, decimal TotalTax, decimal TotalTtc, decimal Processed);

public sealed record PurchaseOrderDto(Guid Id, string Number, Guid SupplierId, string SupplierName, Guid WarehouseId, DateOnly DocumentDate, DateOnly? ExpectedDate,
    PurchaseOrderStatus Status, string? Notes, decimal TotalHt, decimal TotalTax, decimal TotalTtc, IReadOnlyList<DocLineDto> Lines);

public sealed record DocumentRow(Guid Id, string Number, DateOnly Date, Guid PartnerId, string PartnerName, decimal TotalTtc, string Status, decimal Progress, string? Reference = null, decimal Balance = 0);

public sealed record ListPurchaseOrders(PageRequest Page, PurchaseOrderStatus? Status, Guid? SupplierId) : IQuery<PagedResult<DocumentRow>>;

public sealed record GetPurchaseOrder(Guid Id) : IQuery<PurchaseOrderDto>;

public sealed record SavePurchaseOrder(Guid? Id, Guid SupplierId, Guid WarehouseId, DateOnly DocumentDate, DateOnly? ExpectedDate, string? Notes, IReadOnlyList<LineInput> Lines) : ICommand<PurchaseOrderDto>;

public sealed record ChangePurchaseOrderStatus(Guid Id, PurchaseOrderStatus Status) : ICommand<PurchaseOrderDto>;

internal sealed class SavePurchaseOrderValidator : AbstractValidator<SavePurchaseOrder>
{
    public SavePurchaseOrderValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.ExpectedDate).NotBefore(x => x.DocumentDate, ValidationCodes.ExpectedBeforeDate, "The expected date cannot precede the order date.");
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.DocumentNotes);
        RuleForEach(x => x.Lines).SetValidator(new LineInputValidator());
    }
}

internal sealed class ChangePurchaseOrderStatusValidator : AbstractValidator<ChangePurchaseOrderStatus>
{
    public ChangePurchaseOrderStatusValidator() => RuleFor(x => x.Status).IsInEnum();
}

/// <summary>Fills description and VAT rate of document lines from the catalogue.</summary>
internal static class LineFiller
{
    public static async Task<Dictionary<Guid, (string Sku, string Name, decimal TaxRate, decimal PurchasePrice, decimal SalePrice)>> VariantsAsync(IAppDbContext db, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        var found = await db.Variants.AsNoTracking().Where(v => list.Contains(v.Id))
            .Select(v => new { v.Id, v.Sku, Name = v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name, v.Product.TaxRate!.Rate, v.PurchasePrice, v.SalePrice })
            .ToDictionaryAsync(v => v.Id, v => (v.Sku, v.Name, v.Rate, v.PurchasePrice, v.SalePrice), ct);
        // An article of another tenant is invisible here (query filter + row-level security): same answer as an unknown one (CORE-03).
        var missing = list.FirstOrDefault(id => !found.ContainsKey(id));
        if (missing != Guid.Empty) throw new NotFoundException("Variant", missing);
        return found;
    }
}

internal sealed class PurchaseOrderHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit)
    : IQueryHandler<ListPurchaseOrders, PagedResult<DocumentRow>>, IQueryHandler<GetPurchaseOrder, PurchaseOrderDto>,
        ICommandHandler<SavePurchaseOrder, PurchaseOrderDto>, ICommandHandler<ChangePurchaseOrderStatus, PurchaseOrderDto>
{
    public Task<PagedResult<DocumentRow>> Handle(ListPurchaseOrders q, CancellationToken ct)
    {
        var src = db.PurchaseOrders.AsNoTracking();
        if (q.Status is { } status) src = src.Where(o => o.Status == status);
        if (q.SupplierId is { } supplier) src = src.Where(o => o.SupplierId == supplier);
        if (q.Page.Like is { } like) src = src.Where(o => EF.Functions.ILike(o.Number, like) || EF.Functions.ILike(o.Supplier!.Name, like));
        return src.OrderByDescending(o => o.DocumentDate).ThenByDescending(o => o.Number)
            .Select(o => new DocumentRow(o.Id, o.Number, o.DocumentDate, o.SupplierId, o.Supplier!.Name, o.TotalTtc, o.Status.ToString(),
                o.Lines.Sum(l => l.Quantity) == 0 ? 0 : o.Lines.Sum(l => l.ReceivedQuantity) / o.Lines.Sum(l => l.Quantity), null, 0))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<PurchaseOrderDto> Handle(GetPurchaseOrder q, CancellationToken ct)
    {
        var o = await db.PurchaseOrders.AsNoTracking().Include(x => x.Lines).Include(x => x.Supplier).FirstOrDefaultAsync(x => x.Id == q.Id, ct)
            ?? throw new NotFoundException("PurchaseOrder", q.Id);
        var variants = await LineFiller.VariantsAsync(db, o.Lines.Select(l => l.VariantId), ct);
        return new PurchaseOrderDto(o.Id, o.Number, o.SupplierId, o.Supplier!.Name, o.WarehouseId, o.DocumentDate, o.ExpectedDate, o.Status, o.Notes, o.TotalHt, o.TotalTax, o.TotalTtc,
            o.Lines.OrderBy(l => l.Position).Select(l => new DocLineDto(l.Id, l.VariantId, variants.GetValueOrDefault(l.VariantId).Sku ?? "", l.Description, l.Quantity, l.UnitPriceHt,
                l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax, l.TotalTtc, l.ReceivedQuantity)).ToList());
    }

    public async Task<PurchaseOrderDto> Handle(SavePurchaseOrder c, CancellationToken ct)
    {
        var o = c.Id is { } id
            ? await db.PurchaseOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("PurchaseOrder", id)
            : db.PurchaseOrders.Add(new PurchaseOrder { Number = await numbers.NextAsync(DocumentType.PurchaseOrder, c.DocumentDate, ct) }).Entity;
        if (o.Status != PurchaseOrderStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "Only a draft purchase order can be edited.");
        o.SupplierId = c.SupplierId;
        o.WarehouseId = c.WarehouseId;
        o.DocumentDate = c.DocumentDate;
        o.ExpectedDate = c.ExpectedDate;
        o.Notes = c.Notes;
        var variants = await LineFiller.VariantsAsync(db, c.Lines.Select(l => l.VariantId), ct);
        o.Lines.Clear();
        var position = 0;
        foreach (var l in c.Lines)
        {
            var v = variants.GetValueOrDefault(l.VariantId);
            if (v.Sku is null) throw new NotFoundException("Variant", l.VariantId);
            o.Lines.Add(new PurchaseOrderLine
            {
                VariantId = l.VariantId, Description = string.IsNullOrWhiteSpace(l.Description) ? v.Name : l.Description, Quantity = l.Quantity,
                UnitPriceHt = l.UnitPriceHt, DiscountPercent = l.DiscountPercent, TaxRate = v.TaxRate, Position = position++,
            });
        }

        o.Recalculate();
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPurchaseOrder(o.Id), ct);
    }

    public async Task<PurchaseOrderDto> Handle(ChangePurchaseOrderStatus c, CancellationToken ct)
    {
        var o = await db.PurchaseOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("PurchaseOrder", c.Id);
        if (c.Status == PurchaseOrderStatus.Confirmed && o.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        if (c.Status == PurchaseOrderStatus.Cancelled && o.Lines.Any(l => l.ReceivedQuantity > 0))
        {
            throw new DomainException("ORDER_PARTIALLY_RECEIVED", "A purchase order with receipts can only be closed, not cancelled.");
        }

        o.MoveTo(c.Status);
        audit.Record($"PurchaseOrder{c.Status}", nameof(PurchaseOrder), o.Id, new { o.Number });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPurchaseOrder(o.Id), ct);
    }
}
