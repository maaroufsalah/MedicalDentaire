using System.Text.Json;
using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Catalog;

public sealed record BarcodeDto(Guid? Id, string Code, BarcodeSymbology Symbology, BarcodeSource Source, bool IsPrimary);

public sealed record VariantDto(
    Guid? Id, string Sku, string? Name, Dictionary<string, string>? Attributes, decimal PurchasePrice, decimal SalePrice,
    decimal AverageCost, decimal MinStock, decimal MaxStock, bool IsActive, IReadOnlyList<BarcodeDto> Barcodes);

public sealed record ProductDto(
    Guid? Id, string Name, string? NameAr, string? Description, Guid CategoryId, string? CategoryName, Guid? BrandId, string? BrandName,
    Guid UnitId, string? UnitName, Guid TaxRateId, decimal TaxRate, string? Manufacturer, string? ManufacturerRef, DeviceClass? DeviceClass,
    string? RegistrationNumber, bool TrackLots, bool TrackExpiry, bool TrackSerials, bool IsActive, IReadOnlyList<VariantDto> Variants,
    bool IsFeaturedOnSite = false, Guid? ImageFileId = null);

public sealed record ProductRow(
    Guid Id, string Name, string? NameAr, string? Sku, int VariantCount, string? CategoryName, string? BrandName, decimal? SalePrice,
    decimal TaxRate, bool TrackLots, bool TrackExpiry, bool TrackSerials, bool IsActive);

/// <summary>What a scan or a line picker needs to know about a variant.</summary>
public sealed record VariantInfo(
    Guid VariantId, Guid ProductId, string Sku, string Name, string? Barcode, string? UnitName, decimal PurchasePrice, decimal SalePrice,
    decimal AverageCost, decimal TaxRate, bool TrackLots, bool TrackExpiry, bool TrackSerials);

public sealed record ListProducts(PageRequest Page, Guid? CategoryId, Guid? BrandId, bool? Active) : IQuery<PagedResult<ProductRow>>;

public sealed record GetProduct(Guid Id) : IQuery<ProductDto>;

public sealed record SaveProduct(ProductDto Product, bool GenerateMissingBarcodes = true) : ICommand<ProductDto>;

public sealed record DeleteProduct(Guid Id) : ICommand<Unit>;

public sealed record ListVariants(PageRequest Page, bool? ActiveOnly = true) : IQuery<PagedResult<VariantInfo>>;

/// <summary>Resolves a scanned code (barcode or SKU) to a variant. Null when unknown.</summary>
public sealed record LookupCode(string Code) : IQuery<VariantInfo?>;

internal sealed class SaveProductValidator : AbstractValidator<SaveProduct>
{
    public SaveProductValidator()
    {
        RuleFor(x => x.Product.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Product.NameAr).MaximumLength(250);
        RuleFor(x => x.Product.Description).MaximumLength(4000);
        RuleFor(x => x.Product.Manufacturer).MaximumLength(200);
        RuleFor(x => x.Product.ManufacturerRef).MaximumLength(100);
        RuleFor(x => x.Product.RegistrationNumber).MaximumLength(100);
        RuleFor(x => x.Product.DeviceClass).IsInEnum();
        RuleFor(x => x.Product.CategoryId).NotEmpty();
        RuleFor(x => x.Product.UnitId).NotEmpty();
        RuleFor(x => x.Product.TaxRateId).NotEmpty();
        RuleFor(x => x.Product.Variants).NotEmpty().WithErrorCode(ValidationCodes.VariantRequired).WithMessage("A product needs at least one variant.");
        RuleForEach(x => x.Product.Variants).ChildRules(v =>
        {
            v.RuleFor(x => x.Sku).NotEmpty().MaximumLength(64).Matches("^[A-Za-z0-9._/-]+$").WithErrorCode(ValidationCodes.SkuFormat).WithMessage("SKU may only contain letters, digits and . _ / -");
            v.RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0);
            v.RuleFor(x => x.SalePrice).GreaterThanOrEqualTo(0);
            v.RuleFor(x => x.Name).MaximumLength(200);
            v.RuleFor(x => x.MinStock).GreaterThanOrEqualTo(0);
            v.RuleFor(x => x.MaxStock).GreaterThanOrEqualTo(0);
            v.RuleFor(x => x.MaxStock).GreaterThanOrEqualTo(x => x.MinStock).When(x => x.MaxStock > 0);
            v.RuleForEach(x => x.Barcodes).ChildRules(b => b.RuleFor(x => x.Code).NotEmpty().MaximumLength(64));
        });
        RuleFor(x => x.Product.Variants).Must(v => v.Select(x => x.Sku.Trim().ToUpperInvariant()).Distinct().Count() == v.Count)
            .WithErrorCode(ValidationCodes.SkuDuplicateInProduct).WithMessage("Two variants have the same SKU.");
    }
}

/// <summary>Allocates internal EAN-13 codes from the tenant's prefix and a dedicated counter.</summary>
public interface IBarcodeAllocator
{
    Task<string> NextInternalAsync(CancellationToken cancellationToken);
}

internal sealed class BarcodeAllocator(IAppDbContext db, INumberSequence sequence) : IBarcodeAllocator
{
    public async Task<string> NextInternalAsync(CancellationToken ct)
    {
        var prefix = await db.CompanyProfiles.Select(c => c.InternalBarcodePrefix).FirstOrDefaultAsync(ct) ?? "21";
        // A dedicated counter with no yearly reset (year 1), skipping any code already used by a supplier barcode.
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var counter = long.Parse(await sequence.NextAsync(DocumentType.InternalBarcode, new DateOnly(1, 1, 1), ct), System.Globalization.CultureInfo.InvariantCulture);
            var code = Ean.Internal(prefix, counter);
            if (!await db.Barcodes.AnyAsync(b => b.Code == code, ct)) return code;
        }

        throw new DomainException("BARCODE_EXHAUSTED", "Could not allocate an internal barcode.");
    }
}

internal sealed class ProductHandlers(IAppDbContext db, IBarcodeAllocator barcodes, IAuditTrail audit)
    : IQueryHandler<ListProducts, PagedResult<ProductRow>>, IQueryHandler<GetProduct, ProductDto>, ICommandHandler<SaveProduct, ProductDto>,
        ICommandHandler<DeleteProduct, Unit>, IQueryHandler<ListVariants, PagedResult<VariantInfo>>, IQueryHandler<LookupCode, VariantInfo?>
{
    public Task<PagedResult<ProductRow>> Handle(ListProducts q, CancellationToken ct)
    {
        var products = db.Products.AsNoTracking();
        if (q.CategoryId is { } category) products = products.Where(p => p.CategoryId == category || p.Category!.ParentId == category);
        if (q.BrandId is { } brand) products = products.Where(p => p.BrandId == brand);
        if (q.Active is { } active) products = products.Where(p => p.IsActive == active);
        if (q.Page.Like is { } like)
        {
            var exact = q.Page.Q!.Trim();
            products = products.Where(p => EF.Functions.ILike(p.Name, like) || (p.NameAr != null && EF.Functions.ILike(p.NameAr, like))
                || p.Variants.Any(v => EF.Functions.ILike(v.Sku, like) || v.Barcodes.Any(b => b.Code == exact)));
        }

        var sorted = (q.Page.SortBy, q.Page.Descending) switch
        {
            ("category", false) => products.OrderBy(p => p.Category!.Name).ThenBy(p => p.Name),
            ("category", true) => products.OrderByDescending(p => p.Category!.Name).ThenBy(p => p.Name),
            (_, true) => products.OrderByDescending(p => p.Name),
            _ => products.OrderBy(p => p.Name),
        };

        return sorted.Select(p => new ProductRow(
                p.Id, p.Name, p.NameAr,
                p.Variants.OrderBy(v => v.Sku).Select(v => v.Sku).FirstOrDefault(),
                p.Variants.Count,
                p.Category!.Name, p.Brand != null ? p.Brand.Name : null,
                p.Variants.OrderBy(v => v.Sku).Select(v => (decimal?)v.SalePrice).FirstOrDefault(),
                p.TaxRate!.Rate, p.TrackLots, p.TrackExpiry, p.TrackSerials, p.IsActive))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<ProductDto> Handle(GetProduct q, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking()
            .Include(x => x.Category).Include(x => x.Brand).Include(x => x.Unit).Include(x => x.TaxRate)
            .Include(x => x.Variants).ThenInclude(v => v.Barcodes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("Product", q.Id);
        return ToDto(p);
    }

    public async Task<ProductDto> Handle(SaveProduct command, CancellationToken ct)
    {
        var input = command.Product;
        var product = input.Id is { } id
            ? await db.Products.Include(p => p.Variants).ThenInclude(v => v.Barcodes).FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("Product", id)
            : db.Products.Add(new Product()).Entity;

        product.Name = input.Name.Trim();
        product.NameAr = Blank(input.NameAr);
        product.Description = Blank(input.Description);
        product.CategoryId = input.CategoryId;
        product.BrandId = input.BrandId;
        product.UnitId = input.UnitId;
        product.TaxRateId = input.TaxRateId;
        product.Manufacturer = Blank(input.Manufacturer);
        product.ManufacturerRef = Blank(input.ManufacturerRef);
        product.DeviceClass = input.DeviceClass;
        product.RegistrationNumber = Blank(input.RegistrationNumber);
        product.TrackLots = input.TrackLots;
        product.TrackExpiry = input.TrackExpiry;
        product.TrackSerials = input.TrackSerials;
        product.IsActive = input.IsActive;

        // Variants absent from the input are soft-deleted (documents keep pointing at them).
        var keep = input.Variants.Where(v => v.Id is not null).Select(v => v.Id!.Value).ToHashSet();
        foreach (var removed in product.Variants.Where(v => !keep.Contains(v.Id)).ToList())
        {
            db.Remove(removed);
        }

        var allCodes = input.Variants.SelectMany(v => v.Barcodes.Select(b => b.Code.Trim())).ToList();
        if (allCodes.Count != allCodes.Distinct(StringComparer.Ordinal).Count())
        {
            throw new ConflictException("BARCODE_DUPLICATE", "The same barcode is used twice in this product.");
        }

        var variantIds = product.Variants.Select(v => v.Id).ToList();
        var taken = await db.Barcodes.Where(b => allCodes.Contains(b.Code) && !variantIds.Contains(b.VariantId)).Select(b => b.Code).FirstOrDefaultAsync(ct);
        if (taken is not null) throw new ConflictException("BARCODE_TAKEN", $"Barcode {taken} already belongs to another product.", new Dictionary<string, object?> { ["code"] = taken });

        foreach (var v in input.Variants)
        {
            var variant = v.Id is { } vid ? product.Variants.FirstOrDefault(x => x.Id == vid) ?? throw new NotFoundException("Variant", vid) : null;
            if (variant is null)
            {
                variant = new ProductVariant();
                product.Variants.Add(variant);
            }

            variant.Sku = v.Sku.Trim().ToUpperInvariant();
            variant.Name = Blank(v.Name);
            variant.Attributes = v.Attributes is { Count: > 0 } ? JsonSerializer.Serialize(v.Attributes) : null;
            variant.PurchasePrice = v.PurchasePrice;
            variant.SalePrice = v.SalePrice;
            variant.MinStock = v.MinStock;
            variant.MaxStock = v.MaxStock;
            variant.IsActive = v.IsActive;
            if (variant.AverageCost == 0) variant.AverageCost = v.PurchasePrice;

            var codes = v.Barcodes.Select(b => b.Code.Trim()).ToHashSet(StringComparer.Ordinal);
            variant.Barcodes.RemoveAll(b => !codes.Contains(b.Code));
            foreach (var b in v.Barcodes)
            {
                var code = b.Code.Trim();
                var existing = variant.Barcodes.FirstOrDefault(x => x.Code == code);
                if (existing is null)
                {
                    var symbology = Ean.Detect(code);
                    if (code.Length is 8 or 12 or 13 && code.All(char.IsAsciiDigit) && !Ean.IsValidGtin(code))
                    {
                        throw new DomainException("BARCODE_CHECK_DIGIT", $"Barcode {code} has an invalid check digit.", new Dictionary<string, object?> { ["code"] = code });
                    }

                    existing = new Barcode { Code = code, Symbology = symbology, Source = b.Source };
                    variant.Barcodes.Add(existing);
                }

                existing.IsPrimary = b.IsPrimary;
            }

            if (command.GenerateMissingBarcodes && variant.Barcodes.Count == 0)
            {
                variant.Barcodes.Add(new Barcode { Code = await barcodes.NextInternalAsync(ct), Symbology = BarcodeSymbology.Ean13, Source = BarcodeSource.Internal, IsPrimary = true });
            }

            if (variant.Barcodes.Count > 0 && !variant.Barcodes.Any(b => b.IsPrimary)) variant.Barcodes[0].IsPrimary = true;
        }

        await EnsureSkusFreeAsync(product, ct);
        audit.Record(input.Id is null ? "ProductCreated" : "ProductUpdated", nameof(Product), product.Id, new { product.Name, Skus = product.Variants.Select(v => v.Sku) });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetProduct(product.Id), ct);
    }

    private async Task EnsureSkusFreeAsync(Product product, CancellationToken ct)
    {
        var skus = product.Variants.Select(v => v.Sku).ToList();
        var ids = product.Variants.Select(v => v.Id).ToList();
        var taken = await db.Variants.Where(v => skus.Contains(v.Sku) && !ids.Contains(v.Id)).Select(v => v.Sku).FirstOrDefaultAsync(ct);
        if (taken is not null) throw new ConflictException("SKU_TAKEN", $"SKU {taken} is already used.", new Dictionary<string, object?> { ["sku"] = taken });
    }

    public async Task<Unit> Handle(DeleteProduct c, CancellationToken ct)
    {
        var product = await db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == c.Id, ct) ?? throw new NotFoundException("Product", c.Id);
        foreach (var v in product.Variants) db.Remove(v);
        db.Remove(product);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    public Task<PagedResult<VariantInfo>> Handle(ListVariants q, CancellationToken ct)
    {
        var variants = db.Variants.AsNoTracking();
        if (q.ActiveOnly == true) variants = variants.Where(v => v.IsActive && v.Product!.IsActive);
        if (q.Page.Like is { } like)
        {
            var exact = q.Page.Q!.Trim();
            variants = variants.Where(v => EF.Functions.ILike(v.Sku, like) || EF.Functions.ILike(v.Product!.Name, like)
                || (v.Name != null && EF.Functions.ILike(v.Name, like)) || v.Barcodes.Any(b => b.Code == exact));
        }

        return Project(variants.OrderBy(v => v.Product!.Name).ThenBy(v => v.Sku)).ToPageAsync(q.Page, ct);
    }

    public async Task<VariantInfo?> Handle(LookupCode q, CancellationToken ct)
    {
        var code = q.Code.Trim();
        var upper = code.ToUpperInvariant();
        return await Project(db.Variants.AsNoTracking().Where(v => v.Barcodes.Any(b => b.Code == code) || v.Sku == upper)).FirstOrDefaultAsync(ct);
    }

    internal static IQueryable<VariantInfo> Project(IQueryable<ProductVariant> variants) =>
        variants.Select(v => new VariantInfo(
            v.Id, v.ProductId, v.Sku,
            v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name,
            v.Barcodes.Where(b => b.IsPrimary).Select(b => b.Code).FirstOrDefault(),
            v.Product.Unit!.Name, v.PurchasePrice, v.SalePrice, v.AverageCost, v.Product.TaxRate!.Rate,
            v.Product.TrackLots, v.Product.TrackExpiry, v.Product.TrackSerials));

    private static ProductDto ToDto(Product p) => new(
        p.Id, p.Name, p.NameAr, p.Description, p.CategoryId, p.Category?.Name, p.BrandId, p.Brand?.Name, p.UnitId, p.Unit?.Name,
        p.TaxRateId, p.TaxRate?.Rate ?? 0, p.Manufacturer, p.ManufacturerRef, p.DeviceClass, p.RegistrationNumber,
        p.TrackLots, p.TrackExpiry, p.TrackSerials, p.IsActive,
        p.Variants.OrderBy(v => v.Sku).Select(v => new VariantDto(
            v.Id, v.Sku, v.Name, v.Attributes is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(v.Attributes),
            v.PurchasePrice, v.SalePrice, v.AverageCost, v.MinStock, v.MaxStock, v.IsActive,
            v.Barcodes.OrderByDescending(b => b.IsPrimary).Select(b => new BarcodeDto(b.Id, b.Code, b.Symbology, b.Source, b.IsPrimary)).ToList())).ToList(),
        p.IsFeaturedOnSite, p.ImageFileId);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
