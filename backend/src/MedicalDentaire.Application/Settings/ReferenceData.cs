using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Settings;

// ---------- Company profile ----------

public sealed record CompanyProfileDto(
    string LegalName, string? TradeName, string? Ice, string? IdentifiantFiscal, string? Rc, string? Patente, string? Cnss,
    string? Address, string? City, string? Phone, string? Email, string? Website, string? BankName, string? Rib,
    string Currency, string InternalBarcodePrefix, Guid? LogoFileId, decimal? ShareCapital = null,
    string? Sector = null, string? BrandColor = null, Guid? FaviconFileId = null);

public sealed record GetCompanyProfile : IQuery<CompanyProfileDto>;

public sealed record UpdateCompanyProfile(CompanyProfileDto Profile) : ICommand<CompanyProfileDto>;

internal sealed class CompanyProfileValidator : AbstractValidator<UpdateCompanyProfile>
{
    public CompanyProfileValidator()
    {
        RuleFor(x => x.Profile.LegalName).NotEmpty().MaximumLength(200);
        // ICE: 15 digits (Identifiant Commun de l'Entreprise).
        RuleFor(x => x.Profile.Ice).Ice();
        RuleFor(x => x.Profile.InternalBarcodePrefix).NotEmpty().Matches("^2[0-9]$").WithErrorCode(ValidationCodes.BarcodePrefixRange).WithMessage("Internal barcode prefix must be 20-29.");
        RuleFor(x => x.Profile.Email).OptionalEmail();
        RuleFor(x => x.Profile.Phone).Phone();
        RuleFor(x => x.Profile.Rib).Rib();
        RuleFor(x => x.Profile.TradeName).MaximumLength(200);
        RuleFor(x => x.Profile.IdentifiantFiscal).MaximumLength(20);
        RuleFor(x => x.Profile.Rc).MaximumLength(50);
        RuleFor(x => x.Profile.Patente).MaximumLength(50);
        RuleFor(x => x.Profile.Cnss).MaximumLength(50);
        RuleFor(x => x.Profile.Address).MaximumLength(ValidationRules.Text);
        RuleFor(x => x.Profile.City).MaximumLength(100);
        RuleFor(x => x.Profile.Website).MaximumLength(200);
        RuleFor(x => x.Profile.BankName).MaximumLength(100);
        RuleFor(x => x.Profile.Currency).NotEmpty().Length(3);
        RuleFor(x => x.Profile.ShareCapital).GreaterThanOrEqualTo(0).LessThan(1_000_000_000_000m);
        RuleFor(x => x.Profile.Sector).Must(s => s is null || Showcase.Sectors.IsKnown(s)).WithErrorCode("SECTOR_UNKNOWN").WithMessage("Unknown business sector.");
        RuleFor(x => x.Profile.BrandColor).Matches("^(#[0-9a-fA-F]{6})?$").WithErrorCode("COLOR_FORMAT").WithMessage("Colour must be #RRGGBB.");
    }
}

/// <summary>Logo (documents, ERP header, public pages) or favicon (browser tab) of the tenant's identity.</summary>
public enum BrandAsset { Logo, Favicon }

/// <summary>
/// Replaces the logo or the favicon. The file goes to the regular file storage, marked public (it is shown on the
/// sign-in page and the public homepage); the profile points at it.
/// </summary>
public sealed record SetCompanyLogo(byte[] Content, string ContentType, string FileName, BrandAsset Asset = BrandAsset.Logo) : ICommand<CompanyProfileDto>;

public sealed record RemoveCompanyLogo(BrandAsset Asset = BrandAsset.Logo) : ICommand<CompanyProfileDto>;

internal sealed class SetCompanyLogoValidator : AbstractValidator<SetCompanyLogo>
{
    public const int MaxBytes = 500 * 1024;

    public SetCompanyLogoValidator()
    {
        RuleFor(x => x.Content).NotEmpty().Must(c => c.Length <= MaxBytes).WithErrorCode("LOGO_TOO_LARGE").WithMessage("The logo must be 500 KB or less.");

        // The declared type is client-supplied: the bytes must really be a PNG or a JPEG, or the PDF would fail to embed it.
        RuleFor(x => x).Must(x => Sniff(x.Content) is { } actual && actual == x.ContentType.ToLowerInvariant())
            .WithName("ContentType").WithErrorCode("LOGO_INVALID_TYPE").WithMessage("The logo must be a PNG or JPEG image.");
    }

    private static string? Sniff(byte[] c) =>
        c.Length >= 8 && c[0] == 0x89 && c[1] == 0x50 && c[2] == 0x4E && c[3] == 0x47 ? "image/png"
        : c.Length >= 3 && c[0] == 0xFF && c[1] == 0xD8 && c[2] == 0xFF ? "image/jpeg"
        : null;
}

internal sealed class CompanyProfileHandlers(IAppDbContext db, IAuditTrail audit, IFileStorage storage)
    : IQueryHandler<GetCompanyProfile, CompanyProfileDto>, ICommandHandler<UpdateCompanyProfile, CompanyProfileDto>,
        ICommandHandler<SetCompanyLogo, CompanyProfileDto>, ICommandHandler<RemoveCompanyLogo, CompanyProfileDto>
{
    public async Task<CompanyProfileDto> Handle(GetCompanyProfile query, CancellationToken ct) =>
        ToDto(await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct) ?? new CompanyProfile());

    public async Task<CompanyProfileDto> Handle(UpdateCompanyProfile command, CancellationToken ct)
    {
        var entity = await db.CompanyProfiles.FirstOrDefaultAsync(ct);
        if (entity is null)
        {
            entity = new CompanyProfile();
            db.CompanyProfiles.Add(entity);
        }

        var p = command.Profile;
        entity.LegalName = p.LegalName.Trim();
        entity.TradeName = p.TradeName;
        entity.Ice = p.Ice;
        entity.IdentifiantFiscal = p.IdentifiantFiscal;
        entity.Rc = p.Rc;
        entity.Patente = p.Patente;
        entity.Cnss = p.Cnss;
        entity.Address = p.Address;
        entity.City = p.City;
        entity.Phone = p.Phone;
        entity.Email = p.Email;
        entity.Website = p.Website;
        entity.BankName = p.BankName;
        entity.Rib = p.Rib;
        entity.InternalBarcodePrefix = p.InternalBarcodePrefix;
        entity.ShareCapital = p.ShareCapital;
        // Older clients do not send the sector: keep it rather than resetting it to generic.
        if (p.Sector is not null) entity.Sector = p.Sector;
        entity.BrandColor = string.IsNullOrWhiteSpace(p.BrandColor) ? null : p.BrandColor.ToUpperInvariant();

        // LogoFileId is deliberately not taken from the form: only the logo endpoints (validated upload) change it.
        audit.Record("CompanyProfileUpdated", nameof(CompanyProfile), entity.Id);
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<CompanyProfileDto> Handle(SetCompanyLogo command, CancellationToken ct)
    {
        var entity = await db.CompanyProfiles.FirstOrDefaultAsync(ct) ?? db.CompanyProfiles.Add(new CompanyProfile()).Entity;
        var extension = command.ContentType == "image/png" ? ".png" : ".jpg";
        var name = (command.Asset == BrandAsset.Favicon ? "favicon" : "logo") + extension;
        using var stream = new MemoryStream(command.Content, writable: false);
        var key = await storage.SaveAsync(stream, name, ct);
        var file = db.StoredFiles.Add(new StoredFile { Key = key, FileName = name, ContentType = command.ContentType, Size = command.Content.Length, IsPublic = true }).Entity;
        if (command.Asset == BrandAsset.Favicon) entity.FaviconFileId = file.Id;
        else entity.LogoFileId = file.Id;
        audit.Record(command.Asset == BrandAsset.Favicon ? "CompanyFaviconChanged" : "CompanyLogoChanged", nameof(CompanyProfile), entity.Id, new { file.Size, file.ContentType });
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<CompanyProfileDto> Handle(RemoveCompanyLogo command, CancellationToken ct)
    {
        var entity = await db.CompanyProfiles.FirstOrDefaultAsync(ct);
        if (entity is null) return ToDto(new CompanyProfile());
        if (command.Asset == BrandAsset.Favicon) entity.FaviconFileId = null;
        else entity.LogoFileId = null;
        audit.Record(command.Asset == BrandAsset.Favicon ? "CompanyFaviconRemoved" : "CompanyLogoRemoved", nameof(CompanyProfile), entity.Id);
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static CompanyProfileDto ToDto(CompanyProfile e) => new(
        e.LegalName, e.TradeName, e.Ice, e.IdentifiantFiscal, e.Rc, e.Patente, e.Cnss, e.Address, e.City, e.Phone, e.Email,
        e.Website, e.BankName, e.Rib, e.Currency, e.InternalBarcodePrefix, e.LogoFileId, e.ShareCapital, e.Sector, e.BrandColor, e.FaviconFileId);
}

// ---------- Tax rates ----------

public sealed record TaxRateDto(Guid Id, string Code, string Name, decimal Rate, bool IsDefault, bool IsActive);

public sealed record ListTaxRates : IQuery<IReadOnlyList<TaxRateDto>>;

public sealed record SaveTaxRate(Guid? Id, string Code, string Name, decimal Rate, bool IsDefault, bool IsActive) : ICommand<TaxRateDto>;

public sealed record DeleteTaxRate(Guid Id) : ICommand<Unit>;

internal sealed class SaveTaxRateValidator : AbstractValidator<SaveTaxRate>
{
    public SaveTaxRateValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Rate).InclusiveBetween(0, 100);
    }
}

internal sealed class TaxRateHandlers(IAppDbContext db)
    : IQueryHandler<ListTaxRates, IReadOnlyList<TaxRateDto>>, ICommandHandler<SaveTaxRate, TaxRateDto>, ICommandHandler<DeleteTaxRate, Unit>
{
    public async Task<IReadOnlyList<TaxRateDto>> Handle(ListTaxRates query, CancellationToken ct) =>
        await db.TaxRates.AsNoTracking().OrderByDescending(t => t.Rate)
            .Select(t => new TaxRateDto(t.Id, t.Code, t.Name, t.Rate, t.IsDefault, t.IsActive)).ToListAsync(ct);

    public async Task<TaxRateDto> Handle(SaveTaxRate c, CancellationToken ct)
    {
        var entity = c.Id is { } id ? await db.TaxRates.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException("TaxRate", id) : new TaxRate();
        if (c.Id is null) db.TaxRates.Add(entity);
        entity.Code = c.Code.Trim().ToUpperInvariant();
        entity.Name = c.Name.Trim();
        entity.Rate = c.Rate;
        entity.IsActive = c.IsActive;
        if (c.IsDefault)
        {
            // Exactly one default rate: the one applied to new products.
            await db.TaxRates.Where(t => t.Id != entity.Id && t.IsDefault).ExecuteUpdateAsync(s => s.SetProperty(t => t.IsDefault, false), ct);
        }

        entity.IsDefault = c.IsDefault;
        await db.SaveChangesAsync(ct);
        return new TaxRateDto(entity.Id, entity.Code, entity.Name, entity.Rate, entity.IsDefault, entity.IsActive);
    }

    public async Task<Unit> Handle(DeleteTaxRate c, CancellationToken ct)
    {
        var entity = await db.TaxRates.FirstOrDefaultAsync(t => t.Id == c.Id, ct) ?? throw new NotFoundException("TaxRate", c.Id);
        db.TaxRates.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

// ---------- Payment terms ----------

public sealed record PaymentTermDto(Guid Id, string Name, int Days, bool EndOfMonth);

public sealed record ListPaymentTerms : IQuery<IReadOnlyList<PaymentTermDto>>;

public sealed record SavePaymentTerm(Guid? Id, string Name, int Days, bool EndOfMonth) : ICommand<PaymentTermDto>;

public sealed record DeletePaymentTerm(Guid Id) : ICommand<Unit>;

internal sealed class SavePaymentTermValidator : AbstractValidator<SavePaymentTerm>
{
    public SavePaymentTermValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Days).InclusiveBetween(0, 365);
    }
}

internal sealed class PaymentTermHandlers(IAppDbContext db)
    : IQueryHandler<ListPaymentTerms, IReadOnlyList<PaymentTermDto>>, ICommandHandler<SavePaymentTerm, PaymentTermDto>, ICommandHandler<DeletePaymentTerm, Unit>
{
    public async Task<IReadOnlyList<PaymentTermDto>> Handle(ListPaymentTerms query, CancellationToken ct) =>
        await db.PaymentTerms.AsNoTracking().OrderBy(t => t.Days).ThenBy(t => t.Name)
            .Select(t => new PaymentTermDto(t.Id, t.Name, t.Days, t.EndOfMonth)).ToListAsync(ct);

    public async Task<PaymentTermDto> Handle(SavePaymentTerm c, CancellationToken ct)
    {
        var entity = c.Id is { } id ? await db.PaymentTerms.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException("PaymentTerm", id) : new PaymentTerm();
        if (c.Id is null) db.PaymentTerms.Add(entity);
        entity.Name = c.Name.Trim();
        entity.Days = c.Days;
        entity.EndOfMonth = c.EndOfMonth;
        await db.SaveChangesAsync(ct);
        return new PaymentTermDto(entity.Id, entity.Name, entity.Days, entity.EndOfMonth);
    }

    public async Task<Unit> Handle(DeletePaymentTerm c, CancellationToken ct)
    {
        var entity = await db.PaymentTerms.FirstOrDefaultAsync(t => t.Id == c.Id, ct) ?? throw new NotFoundException("PaymentTerm", c.Id);
        db.PaymentTerms.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

// ---------- Document sequences ----------

public sealed record SequenceDto(Guid Id, DocumentType DocumentType, int Year, string Prefix, long NextNumber, int Padding, string Preview);

public sealed record ListSequences : IQuery<IReadOnlyList<SequenceDto>>;

/// <summary>Only the prefix and padding are editable: the counter itself must never go backwards.</summary>
public sealed record UpdateSequence(Guid Id, string Prefix, int Padding) : ICommand<SequenceDto>;

internal sealed class UpdateSequenceValidator : AbstractValidator<UpdateSequence>
{
    public UpdateSequenceValidator()
    {
        RuleFor(x => x.Prefix).NotEmpty().MaximumLength(10).Matches("^[A-Z0-9]+$");
        RuleFor(x => x.Padding).InclusiveBetween(3, 10);
    }
}

internal sealed class SequenceHandlers(IAppDbContext db, IAuditTrail audit)
    : IQueryHandler<ListSequences, IReadOnlyList<SequenceDto>>, ICommandHandler<UpdateSequence, SequenceDto>
{
    public async Task<IReadOnlyList<SequenceDto>> Handle(ListSequences query, CancellationToken ct)
    {
        var rows = await db.DocumentSequences.AsNoTracking().Where(s => s.DocumentType != DocumentType.InternalBarcode)
            .OrderByDescending(s => s.Year).ThenBy(s => s.DocumentType).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<SequenceDto> Handle(UpdateSequence c, CancellationToken ct)
    {
        var entity = await db.DocumentSequences.FirstOrDefaultAsync(s => s.Id == c.Id, ct) ?? throw new NotFoundException("DocumentSequence", c.Id);
        entity.Prefix = c.Prefix;
        entity.Padding = c.Padding;
        audit.Record("SequenceUpdated", nameof(DocumentSequence), entity.Id, new { c.Prefix, c.Padding });
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static SequenceDto ToDto(DocumentSequence s) =>
        new(s.Id, s.DocumentType, s.Year, s.Prefix, s.NextNumber, s.Padding, $"{s.Prefix}-{s.Year}-{s.NextNumber.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(s.Padding, '0')}");
}

// ---------- Units, brands, categories ----------

public sealed record NamedDto(Guid Id, string Name, string? Code = null, string? NameAr = null, Guid? ParentId = null, string? ParentName = null);

public enum NamedKind { Unit, Brand, Category }

public sealed record ListNamed(NamedKind Kind, PageRequest Page) : IQuery<PagedResult<NamedDto>>;

public sealed record SaveNamed(NamedKind Kind, Guid? Id, string Name, string? Code, string? NameAr, Guid? ParentId) : ICommand<NamedDto>;

public sealed record DeleteNamed(NamedKind Kind, Guid Id) : ICommand<Unit>;

internal sealed class SaveNamedValidator : AbstractValidator<SaveNamed>
{
    public SaveNamedValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.NameAr).MaximumLength(150);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20).When(x => x.Kind == NamedKind.Unit);
        RuleFor(x => x.ParentId).Must((c, parent) => parent != c.Id || parent is null).WithErrorCode(ValidationCodes.CategorySelfParent).WithMessage("A category cannot be its own parent.");
    }
}

internal sealed class NamedHandlers(IAppDbContext db)
    : IQueryHandler<ListNamed, PagedResult<NamedDto>>, ICommandHandler<SaveNamed, NamedDto>, ICommandHandler<DeleteNamed, Unit>
{
    public Task<PagedResult<NamedDto>> Handle(ListNamed query, CancellationToken ct)
    {
        // Order on the entity, then project: EF cannot sort on a member of a constructor-built DTO.
        var like = query.Page.Like;
        var desc = query.Page.Descending;
        switch (query.Kind)
        {
            case NamedKind.Unit:
            {
                var q = db.Units.AsNoTracking();
                if (like != null) q = q.Where(x => EF.Functions.ILike(x.Name, like) || EF.Functions.ILike(x.Code, like));
                return (desc ? q.OrderByDescending(x => x.Name) : q.OrderBy(x => x.Name))
                    .Select(x => new NamedDto(x.Id, x.Name, x.Code, null, null, null)).ToPageAsync(query.Page, ct);
            }

            case NamedKind.Brand:
            {
                var q = db.Brands.AsNoTracking();
                if (like != null) q = q.Where(x => EF.Functions.ILike(x.Name, like));
                return (desc ? q.OrderByDescending(x => x.Name) : q.OrderBy(x => x.Name))
                    .Select(x => new NamedDto(x.Id, x.Name, null, null, null, null)).ToPageAsync(query.Page, ct);
            }

            default:
            {
                var q = db.Categories.AsNoTracking();
                if (like != null) q = q.Where(x => EF.Functions.ILike(x.Name, like) || (x.NameAr != null && EF.Functions.ILike(x.NameAr, like)));
                return (desc ? q.OrderByDescending(x => x.Name) : q.OrderBy(x => x.Name))
                    .Select(x => new NamedDto(x.Id, x.Name, null, x.NameAr, x.ParentId, x.Parent != null ? x.Parent.Name : null)).ToPageAsync(query.Page, ct);
            }
        }
    }

    public async Task<NamedDto> Handle(SaveNamed c, CancellationToken ct)
    {
        switch (c.Kind)
        {
            case NamedKind.Unit:
            {
                var e = c.Id is { } id ? await db.Units.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Unit", id) : db.Units.Add(new UnitOfMeasure()).Entity;
                e.Name = c.Name.Trim();
                e.Code = c.Code!.Trim();
                await db.SaveChangesAsync(ct);
                return new NamedDto(e.Id, e.Name, e.Code);
            }

            case NamedKind.Brand:
            {
                var e = c.Id is { } id ? await db.Brands.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Brand", id) : db.Brands.Add(new Brand()).Entity;
                e.Name = c.Name.Trim();
                await db.SaveChangesAsync(ct);
                return new NamedDto(e.Id, e.Name);
            }

            default:
            {
                var e = c.Id is { } id ? await db.Categories.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Category", id) : db.Categories.Add(new Category()).Entity;
                if (c.ParentId is { } parentId && await IsDescendant(parentId, e.Id, ct))
                {
                    throw new DomainException("CATEGORY_CYCLE", "A category cannot be moved under one of its own sub-categories.");
                }

                e.Name = c.Name.Trim();
                e.NameAr = string.IsNullOrWhiteSpace(c.NameAr) ? null : c.NameAr.Trim();
                e.ParentId = c.ParentId;
                await db.SaveChangesAsync(ct);
                return new NamedDto(e.Id, e.Name, null, e.NameAr, e.ParentId);
            }
        }
    }

    private async Task<bool> IsDescendant(Guid candidate, Guid ancestor, CancellationToken ct)
    {
        Guid? current = candidate;
        for (var depth = 0; current is not null && depth < 20; depth++)
        {
            if (current == ancestor) return true;
            current = await db.Categories.AsNoTracking().Where(x => x.Id == current).Select(x => x.ParentId).FirstOrDefaultAsync(ct);
        }

        return false;
    }

    public async Task<Unit> Handle(DeleteNamed c, CancellationToken ct)
    {
        object entity = c.Kind switch
        {
            NamedKind.Unit => await db.Units.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Unit", c.Id),
            NamedKind.Brand => await db.Brands.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Brand", c.Id),
            _ => await db.Categories.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Category", c.Id),
        };
        db.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
