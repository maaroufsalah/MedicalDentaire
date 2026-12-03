using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Catalog;

public sealed record PriceListDto(Guid Id, string Code, string Name, bool IsDefault, int ItemCount);

public sealed record PriceListItemDto(Guid Id, Guid VariantId, string Sku, string VariantName, decimal PriceHt, decimal MinQuantity, decimal BaseSalePrice);

public sealed record ListPriceLists : IQuery<IReadOnlyList<PriceListDto>>;

public sealed record SavePriceList(Guid? Id, string Code, string Name, bool IsDefault) : ICommand<PriceListDto>;

public sealed record DeletePriceList(Guid Id) : ICommand<Unit>;

public sealed record ListPriceListItems(Guid PriceListId, PageRequest Page) : IQuery<PagedResult<PriceListItemDto>>;

public sealed record SavePriceListItem(Guid PriceListId, Guid? Id, Guid VariantId, decimal PriceHt, decimal MinQuantity) : ICommand<PriceListItemDto>;

public sealed record DeletePriceListItem(Guid PriceListId, Guid Id) : ICommand<Unit>;

internal sealed class SavePriceListValidator : AbstractValidator<SavePriceList>
{
    public SavePriceListValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

internal sealed class SavePriceListItemValidator : AbstractValidator<SavePriceListItem>
{
    public SavePriceListItemValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.PriceHt).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MinQuantity).GreaterThan(0);
    }
}

/// <summary>Unit HT price for a variant: the price list's best quantity break, else the variant's base sale price.</summary>
public interface IPriceResolver
{
    Task<decimal> ResolveAsync(Guid variantId, Guid? priceListId, decimal quantity, CancellationToken cancellationToken);

    /// <summary>Same rule as <see cref="ResolveAsync"/> for a whole cart, in two queries whatever its size.</summary>
    Task<IReadOnlyDictionary<(Guid VariantId, decimal Quantity), decimal>> ResolveManyAsync(IReadOnlyCollection<(Guid VariantId, decimal Quantity)> items, Guid? priceListId, CancellationToken cancellationToken);
}

internal sealed class PriceResolver(IAppDbContext db) : IPriceResolver
{
    public async Task<decimal> ResolveAsync(Guid variantId, Guid? priceListId, decimal quantity, CancellationToken ct)
    {
        var listId = priceListId ?? await db.PriceLists.Where(p => p.IsDefault).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
        if (listId is not null)
        {
            var price = await db.PriceListItems.Where(i => i.PriceListId == listId && i.VariantId == variantId && i.MinQuantity <= Math.Max(quantity, 1))
                .OrderByDescending(i => i.MinQuantity).Select(i => (decimal?)i.PriceHt).FirstOrDefaultAsync(ct);
            if (price is not null) return price.Value;
        }

        return await db.Variants.Where(v => v.Id == variantId).Select(v => v.SalePrice).FirstAsync(ct);
    }

    public async Task<IReadOnlyDictionary<(Guid VariantId, decimal Quantity), decimal>> ResolveManyAsync(
        IReadOnlyCollection<(Guid VariantId, decimal Quantity)> items, Guid? priceListId, CancellationToken ct)
    {
        var variantIds = items.Select(i => i.VariantId).Distinct().ToList();
        var listId = priceListId ?? await db.PriceLists.Where(p => p.IsDefault).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
        var variants = await db.Variants.AsNoTracking().Where(v => variantIds.Contains(v.Id))
            .Select(v => new
            {
                v.Id, v.SalePrice,
                Tiers = db.PriceListItems.Where(i => i.PriceListId == listId && i.VariantId == v.Id).Select(i => new { i.MinQuantity, i.PriceHt }).ToList(),
            }).ToDictionaryAsync(v => v.Id, ct);
        var result = new Dictionary<(Guid, decimal), decimal>();
        foreach (var item in items.Distinct())
        {
            var v = variants.GetValueOrDefault(item.VariantId) ?? throw new NotFoundException("Variant", item.VariantId);
            result[item] = v.Tiers.Where(t => t.MinQuantity <= Math.Max(item.Quantity, 1)).MaxBy(t => t.MinQuantity)?.PriceHt ?? v.SalePrice;
        }

        return result;
    }
}

internal sealed class PriceListHandlers(IAppDbContext db, IAuditTrail audit)
    : IQueryHandler<ListPriceLists, IReadOnlyList<PriceListDto>>, ICommandHandler<SavePriceList, PriceListDto>, ICommandHandler<DeletePriceList, Unit>,
        IQueryHandler<ListPriceListItems, PagedResult<PriceListItemDto>>, ICommandHandler<SavePriceListItem, PriceListItemDto>, ICommandHandler<DeletePriceListItem, Unit>
{
    public async Task<IReadOnlyList<PriceListDto>> Handle(ListPriceLists q, CancellationToken ct) =>
        await db.PriceLists.AsNoTracking().OrderByDescending(p => p.IsDefault).ThenBy(p => p.Name)
            .Select(p => new PriceListDto(p.Id, p.Code, p.Name, p.IsDefault, p.Items.Count)).ToListAsync(ct);

    public async Task<PriceListDto> Handle(SavePriceList c, CancellationToken ct)
    {
        var e = c.Id is { } id ? await db.PriceLists.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("PriceList", id) : db.PriceLists.Add(new PriceList()).Entity;
        e.Code = c.Code.Trim().ToUpperInvariant();
        e.Name = c.Name.Trim();
        if (c.IsDefault)
        {
            await db.PriceLists.Where(p => p.Id != e.Id && p.IsDefault).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsDefault, false), ct);
        }

        e.IsDefault = c.IsDefault;
        await db.SaveChangesAsync(ct);
        return new PriceListDto(e.Id, e.Code, e.Name, e.IsDefault, 0);
    }

    public async Task<Unit> Handle(DeletePriceList c, CancellationToken ct)
    {
        var e = await db.PriceLists.FirstOrDefaultAsync(p => p.Id == c.Id, ct) ?? throw new NotFoundException("PriceList", c.Id);
        db.Remove(e);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    public Task<PagedResult<PriceListItemDto>> Handle(ListPriceListItems q, CancellationToken ct)
    {
        var items = db.PriceListItems.AsNoTracking().Where(i => i.PriceListId == q.PriceListId);
        if (q.Page.Like is { } like) items = items.Where(i => EF.Functions.ILike(i.Variant!.Sku, like) || EF.Functions.ILike(i.Variant.Product!.Name, like));
        return items.OrderBy(i => i.Variant!.Product!.Name).ThenBy(i => i.Variant!.Sku).ThenBy(i => i.MinQuantity)
            .Select(i => new PriceListItemDto(i.Id, i.VariantId, i.Variant!.Sku,
                i.Variant.Name == null ? i.Variant.Product!.Name : i.Variant.Product!.Name + " — " + i.Variant.Name,
                i.PriceHt, i.MinQuantity, i.Variant.SalePrice))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<PriceListItemDto> Handle(SavePriceListItem c, CancellationToken ct)
    {
        _ = await db.PriceLists.AnyAsync(p => p.Id == c.PriceListId, ct) ? true : throw new NotFoundException("PriceList", c.PriceListId);
        var e = c.Id is { } id
            ? await db.PriceListItems.FirstOrDefaultAsync(i => i.Id == id && i.PriceListId == c.PriceListId, ct) ?? throw new NotFoundException("PriceListItem", id)
            : db.PriceListItems.Add(new PriceListItem { PriceListId = c.PriceListId }).Entity;
        e.VariantId = c.VariantId;
        e.PriceHt = c.PriceHt;
        e.MinQuantity = c.MinQuantity;
        audit.Record("PriceListPriceSaved", nameof(PriceListItem), e.Id, new { c.PriceListId, c.VariantId, c.PriceHt, c.MinQuantity });
        await db.SaveChangesAsync(ct);
        return (await Handle(new ListPriceListItems(c.PriceListId, new PageRequest(1, 200)), ct)).Items.First(i => i.Id == e.Id);
    }

    public async Task<Unit> Handle(DeletePriceListItem c, CancellationToken ct)
    {
        var e = await db.PriceListItems.FirstOrDefaultAsync(i => i.Id == c.Id && i.PriceListId == c.PriceListId, ct) ?? throw new NotFoundException("PriceListItem", c.Id);
        db.Remove(e);
        audit.Record("PriceListPriceDeleted", nameof(PriceListItem), e.Id, new { c.PriceListId, e.VariantId, e.PriceHt, e.MinQuantity });
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
