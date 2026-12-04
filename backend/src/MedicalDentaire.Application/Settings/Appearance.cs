using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Settings;

/// <summary>
/// Colour palettes of the ERP (Apparence). The colours themselves live in the front end's design tokens; the API only
/// knows the ids, so a stored value is always one the screens can render.
/// </summary>
public static class Palettes
{
    /// <summary>Product default: the tokens the ERP had before palettes existed.</summary>
    public const string Default = "medical";

    public static readonly IReadOnlyList<string> Ids = [Default, "blue", "orange", "navy", "turquoise", "violet", "slate", "graphite"];

    public static bool IsKnown(string? id) => id is not null && Ids.Contains(id);

    /// <summary>
    /// Palette a user sees: their own pick when the tenant allows it, else the tenant default, else the product default.
    /// Unknown stored values (a palette removed later) fall back the same way.
    /// </summary>
    public static string Effective(string? preferred, string? tenantDefault, bool allowUserPalette) =>
        allowUserPalette && IsKnown(preferred) ? preferred! : IsKnown(tenantDefault) ? tenantDefault! : Default;
}

public sealed record AppearanceDto(string DefaultPalette, bool AllowUserPalette, IReadOnlyList<string> Palettes);

public sealed record GetAppearance : IQuery<AppearanceDto>;

/// <summary>Paramètres → Société → Identité visuelle: default palette of the tenant and whether users may pick their own.</summary>
public sealed record UpdateAppearance(string DefaultPalette, bool AllowUserPalette) : ICommand<AppearanceDto>;

internal sealed class UpdateAppearanceValidator : AbstractValidator<UpdateAppearance>
{
    public UpdateAppearanceValidator() =>
        RuleFor(x => x.DefaultPalette).Must(Palettes.IsKnown).WithErrorCode("PALETTE_UNKNOWN").WithMessage("Unknown colour palette.");
}

internal sealed class AppearanceHandlers(IAppDbContext db, IAuditTrail audit)
    : IQueryHandler<GetAppearance, AppearanceDto>, ICommandHandler<UpdateAppearance, AppearanceDto>
{
    public async Task<AppearanceDto> Handle(GetAppearance query, CancellationToken ct)
    {
        var profile = await db.CompanyProfiles.AsNoTracking()
            .Select(p => new { p.DefaultPalette, p.AllowUserPalette }).FirstOrDefaultAsync(ct);
        return Dto(profile?.DefaultPalette, profile?.AllowUserPalette ?? true);
    }

    public async Task<AppearanceDto> Handle(UpdateAppearance command, CancellationToken ct)
    {
        var entity = await db.CompanyProfiles.FirstOrDefaultAsync(ct);
        if (entity is null)
        {
            entity = new CompanyProfile();
            db.CompanyProfiles.Add(entity);
        }

        var before = new { Palette = entity.DefaultPalette ?? Palettes.Default, entity.AllowUserPalette };
        // The product default is stored as null so a later change of the product default reaches tenants that never chose.
        entity.DefaultPalette = command.DefaultPalette == Palettes.Default ? null : command.DefaultPalette;
        entity.AllowUserPalette = command.AllowUserPalette;
        audit.Record("AppearanceUpdated", nameof(CompanyProfile), entity.Id,
            new { From = before, To = new { Palette = command.DefaultPalette, command.AllowUserPalette } });
        await db.SaveChangesAsync(ct);
        return Dto(entity.DefaultPalette, entity.AllowUserPalette);
    }

    private static AppearanceDto Dto(string? defaultPalette, bool allow) =>
        new(Palettes.IsKnown(defaultPalette) ? defaultPalette! : Palettes.Default, allow, Palettes.Ids);
}
