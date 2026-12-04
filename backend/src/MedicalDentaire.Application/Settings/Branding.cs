using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Files;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Settings;

/// <summary>
/// One logo per use (Paramètres → Société → Identité visuelle). Each slot is optional: an empty slot falls back to
/// another one (see <see cref="BrandSlots.Resolve"/>), so a tenant with a single logo still looks right everywhere.
/// </summary>
public enum BrandSlot { Primary, Vertical, Dark, Symbol, Monochrome, Favicon, AppIcon180, AppIcon512 }

/// <summary>File id per slot, as uploaded (null = empty).</summary>
public sealed record BrandSlots(Guid? Primary, Guid? Vertical, Guid? Dark, Guid? Symbol, Guid? Monochrome, Guid? Favicon, Guid? AppIcon180, Guid? AppIcon512)
{
    public static readonly BrandSlots Empty = new(null, null, null, null, null, null, null, null);

    /// <summary>
    /// The file each use should show once fallbacks are applied: vertical, dark and monochrome fall back to the main
    /// logo; the favicon and app icons fall back to the symbol. A null primary or symbol means « text »: the tenant's
    /// name, or its first letter for the symbol. <see cref="MonochromeIsFallback"/> tells printers to grey the logo.
    /// </summary>
    public ResolvedBrandLogos Resolve() => new(
        Primary,
        Vertical ?? Primary,
        Dark ?? Primary,
        Symbol,
        Monochrome ?? Primary,
        Monochrome is null && Primary is not null,
        Favicon ?? Symbol,
        AppIcon180 ?? AppIcon512 ?? Symbol,
        AppIcon512 ?? AppIcon180 ?? Symbol);

    public Guid? Get(BrandSlot slot) => slot switch
    {
        BrandSlot.Primary => Primary,
        BrandSlot.Vertical => Vertical,
        BrandSlot.Dark => Dark,
        BrandSlot.Symbol => Symbol,
        BrandSlot.Monochrome => Monochrome,
        BrandSlot.Favicon => Favicon,
        BrandSlot.AppIcon180 => AppIcon180,
        BrandSlot.AppIcon512 => AppIcon512,
        _ => null,
    };
}

public sealed record ResolvedBrandLogos(Guid? Primary, Guid? Vertical, Guid? Dark, Guid? Symbol, Guid? Monochrome, bool MonochromeIsFallback,
    Guid? Favicon, Guid? AppIcon180, Guid? AppIcon512);

public static class BrandSlotNames
{
    /// <summary>Stored in <see cref="FileObject.Variant"/> and used in the URLs: stable, lower-case.</summary>
    public static string Key(this BrandSlot slot) => slot switch
    {
        BrandSlot.Primary => "primary",
        BrandSlot.Vertical => "vertical",
        BrandSlot.Dark => "dark",
        BrandSlot.Symbol => "symbol",
        BrandSlot.Monochrome => "monochrome",
        BrandSlot.Favicon => "favicon",
        BrandSlot.AppIcon180 => "app-icon-180",
        BrandSlot.AppIcon512 => "app-icon-512",
        _ => "other",
    };

    public static BrandSlot? Parse(string? value) => Enum.GetValues<BrandSlot>().Cast<BrandSlot?>().FirstOrDefault(s => s!.Value.Key() == value?.ToLowerInvariant());
}

public interface IBrandingReader
{
    /// <summary>Slots of the current tenant (the query filter scopes it).</summary>
    Task<BrandSlots> SlotsAsync(CancellationToken ct);

    /// <summary>Slots of a tenant given explicitly (anonymous public pages, sign-in).</summary>
    Task<BrandSlots> SlotsAsync(Guid tenantId, CancellationToken ct);
}

internal sealed class BrandingReader(IAppDbContext db, ITenantContext tenant) : IBrandingReader
{
    public Task<BrandSlots> SlotsAsync(CancellationToken ct) => FromAsync(db.Files.AsNoTracking(), ct);

    public async Task<BrandSlots> SlotsAsync(Guid tenantId, CancellationToken ct)
    {
        // Row-level security only shows the tenant in scope: enter the requested one.
        using var _ = tenant.Enter(tenantId);
        return await FromAsync(db.Files.AsNoTracking(), ct);
    }

    private static async Task<BrandSlots> FromAsync(IQueryable<FileObject> files, CancellationToken ct)
    {
        // The latest upload of a slot wins; replaced files are soft-deleted anyway.
        var rows = await files.Where(f => f.Category == FileCategory.Branding && f.Variant != null)
            .GroupBy(f => f.Variant!)
            .Select(g => new { Slot = g.Key, Id = g.OrderByDescending(f => f.CreatedAt).Select(f => f.Id).First() })
            .ToListAsync(ct);
        Guid? Of(BrandSlot slot) => rows.FirstOrDefault(r => r.Slot == slot.Key())?.Id;
        return new BrandSlots(Of(BrandSlot.Primary), Of(BrandSlot.Vertical), Of(BrandSlot.Dark), Of(BrandSlot.Symbol), Of(BrandSlot.Monochrome),
            Of(BrandSlot.Favicon), Of(BrandSlot.AppIcon180), Of(BrandSlot.AppIcon512));
    }
}

// ---------- Paramètres → Société → Identité visuelle ----------

public sealed record BrandingDto(BrandSlots Slots, ResolvedBrandLogos Resolved);

public sealed record GetBranding : IQuery<BrandingDto>;

public sealed record SetBrandLogo(BrandSlot Slot, byte[] Content, string? FileName) : ICommand<BrandingDto>;

public sealed record RemoveBrandLogo(BrandSlot Slot) : ICommand<BrandingDto>;

internal sealed class BrandingHandlers(IAppDbContext db, IFileService files, IBrandingReader reader, IAuditTrail audit, TimeProvider clock, ICurrentUser user)
    : IQueryHandler<GetBranding, BrandingDto>, ICommandHandler<SetBrandLogo, BrandingDto>, ICommandHandler<RemoveBrandLogo, BrandingDto>
{
    /// <summary>Per-slot size limit: icons are small by nature, a 2 MB favicon is a mistake.</summary>
    private static long MaxBytes(BrandSlot slot) => slot is BrandSlot.Favicon or BrandSlot.AppIcon180 ? 256 * 1024 : 1024 * 1024;

    public async Task<BrandingDto> Handle(GetBranding query, CancellationToken ct) => Dto(await reader.SlotsAsync(ct));

    public async Task<BrandingDto> Handle(SetBrandLogo command, CancellationToken ct)
    {
        if (command.Content.Length > MaxBytes(command.Slot))
        {
            throw new DomainException("FILE_TOO_LARGE", "This image is too large for this slot.", new Dictionary<string, object?> { ["maxKb"] = MaxBytes(command.Slot) / 1024 });
        }

        // ICO only makes sense in the browser tab; PDFs and tickets cannot embed it.
        var kind = FileKinds.Detect(command.Content);
        if (kind == FileKind.Ico && command.Slot != BrandSlot.Favicon)
        {
            throw new DomainException("FILE_TYPE_NOT_ALLOWED", "ICO is only accepted for the favicon.", new Dictionary<string, object?> { ["allowed"] = "PNG, JPG, WEBP" });
        }

        var file = await files.StoreAsync(new FileUpload(FileCategory.Branding, command.Content, command.FileName, "CompanyProfile", null, command.Slot.Key()), ct);
        await RetireAsync(command.Slot, file.Id, ct);
        audit.Record("BrandLogoChanged", nameof(FileObject), file.Id, new { Slot = command.Slot.Key(), file.Size, file.ContentType });
        await db.SaveChangesAsync(ct);
        return Dto(await reader.SlotsAsync(ct));
    }

    public async Task<BrandingDto> Handle(RemoveBrandLogo command, CancellationToken ct)
    {
        await RetireAsync(command.Slot, null, ct);
        audit.Record("BrandLogoRemoved", nameof(FileObject), null, new { Slot = command.Slot.Key() });
        await db.SaveChangesAsync(ct);
        return Dto(await reader.SlotsAsync(ct));
    }

    /// <summary>Soft-deletes the slot's previous files (kept on disk for the audit trail; documents already archived keep their copy).</summary>
    private async Task RetireAsync(BrandSlot slot, Guid? keep, CancellationToken ct)
    {
        var key = slot.Key();
        var previous = await db.Files.Where(f => f.Category == FileCategory.Branding && f.Variant == key && f.Id != keep).ToListAsync(ct);
        foreach (var f in previous)
        {
            f.IsDeleted = true;
            f.DeletedAt = clock.GetUtcNow().UtcDateTime;
            f.DeletedBy = user.UserId;
        }
    }

    private static BrandingDto Dto(BrandSlots slots) => new(slots, slots.Resolve());
}
