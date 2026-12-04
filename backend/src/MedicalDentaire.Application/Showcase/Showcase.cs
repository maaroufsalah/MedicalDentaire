using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Mail;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Mail;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Showcase;

// ---------- Public view (anonymous, the endpoint has entered the tenant resolved from the host) ----------

/// <summary>
/// Identity shown on every public page and on the sign-in page. <see cref="Logos"/> gives the file of each use with
/// fallbacks applied; <see cref="LogoId"/> and <see cref="FaviconId"/> repeat the main logo and the tab icon.
/// </summary>
public sealed record PublicBranding(string Name, Guid? LogoId, Guid? FaviconId, string? Color, Settings.ResolvedBrandLogos Logos);

/// <summary>
/// Footer identity. ICE, RC and IF are confidential by default: null unless « Afficher les mentions légales sur le
/// site » is on (documents always print them, from the same settings).
/// </summary>
public sealed record PublicCompany(
    string LegalName, string? Ice, string? Rc, string? IdentifiantFiscal, string? Address, string? City, string? Phone, string? Email, string? Website);

/// <summary>
/// Content is null when the tenant has switched its public site off (the root then shows the sign-in page).
/// <see cref="Catalog"/> and <see cref="Services"/> come from the catalogue and the services list, not from the page texts.
/// </summary>
public sealed record PublicSiteDto(bool Published, string Sector, PublicBranding Branding, PublicCompany Company, ShowcaseContent? Content,
    PublicCatalog? Catalog = null, IReadOnlyList<PublicService>? Services = null);

public sealed record GetPublicSite : IQuery<PublicSiteDto>;

public static class TenantBranding
{
    /// <summary>Name shown everywhere (ERP header, sign-in, public site): trade name, else legal name, else the tenant's name.</summary>
    public static PublicBranding Of(CompanyProfile? c, string? tenantName, Settings.BrandSlots slots)
    {
        var logos = slots.Resolve();
        return new(new[] { c?.TradeName, c?.LegalName, tenantName }.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? "",
            logos.Primary, logos.Favicon, c?.BrandColor, logos);
    }
}

// ---------- Administration (Paramètres → Site vitrine) ----------

public sealed record ShowcaseSettingsDto(
    bool IsPublished, string Sector, bool FromTemplate, ShowcaseContent Content, PublicBranding Branding, PublicCompany Company,
    IReadOnlyList<string> Sectors, IReadOnlyList<string> Icons, bool ShowPrices = false, bool ShowLegalMentions = false,
    IReadOnlyList<ShowcaseServiceDto>? Services = null, bool ServicesFromTemplate = false);

public sealed record GetShowcaseSettings : IQuery<ShowcaseSettingsDto>;

/// <summary>Null display options keep their current value (older clients do not send them).</summary>
public sealed record SaveShowcase(bool IsPublished, ShowcaseContent Content, bool? ShowPrices = null, bool? ShowLegalMentions = null) : ICommand<ShowcaseSettingsDto>;

/// <summary>Replaces the content by the template of the tenant's sector (texts typed so far are lost; audited).</summary>
public sealed record ResetShowcaseToTemplate : ICommand<ShowcaseSettingsDto>;

public sealed record UploadShowcaseImage(byte[] Content, string ContentType, string FileName) : ICommand<UploadedImage>;

public sealed record UploadedImage(Guid Id);

internal sealed class SaveShowcaseValidator : AbstractValidator<SaveShowcase>
{
    public SaveShowcaseValidator()
    {
        RuleFor(x => x.Content).NotNull();
        When(x => x.Content is not null, () =>
        {
            RuleFor(x => x.Content.Sections).NotNull();
            RuleFor(x => x.Content.Hero).NotNull().SetValidator(new HeroValidator());
            RuleFor(x => x.Content.Products).NotNull().SetValidator(new IntroValidator());
            RuleFor(x => x.Content.Services).NotNull().SetValidator(new IntroValidator());
            RuleFor(x => x.Content.Why).NotNull().SetValidator(new IntroValidator());
            RuleFor(x => x.Content.Brands).NotNull().SetValidator(new IntroValidator());
            RuleFor(x => x.Content.Categories).NotNull().Must(l => l.Count <= ShowcaseRules.MaxCards).WithErrorCode("SHOWCASE_TOO_MANY_ITEMS");
            RuleForEach(x => x.Content.Categories).SetValidator(new CardValidator());
            RuleFor(x => x.Content.ServiceItems).NotNull().Must(l => l.Count <= ShowcaseRules.MaxCards).WithErrorCode("SHOWCASE_TOO_MANY_ITEMS");
            RuleForEach(x => x.Content.ServiceItems).SetValidator(new CardValidator());
            RuleFor(x => x.Content.Figures).NotNull().Must(l => l.Count(f => !string.IsNullOrWhiteSpace(f?.Value)) <= ShowcaseRules.MaxFigures).WithErrorCode("SHOWCASE_TOO_MANY_ITEMS");
            RuleForEach(x => x.Content.Figures).ChildRules(f =>
            {
                // A row left blank is dropped on save, not refused.
                f.RuleFor(x => x.Value).MaximumLength(20);
                f.RuleFor(x => x.Label).NotNull().MaxLocalized(ShowcaseRules.TitleMax);
            });
            RuleFor(x => x.Content.BrandItems).NotNull().Must(l => l.Count <= ShowcaseRules.MaxBrands).WithErrorCode("SHOWCASE_TOO_MANY_ITEMS");
            RuleForEach(x => x.Content.BrandItems).ChildRules(b =>
            {
                b.RuleFor(x => x.Name).MaximumLength(100);
                b.RuleFor(x => x.Url).WebUrl();
            });
            RuleFor(x => x.Content.ShopUrl).WebUrl();
            RuleFor(x => x.Content.About).NotNull().ChildRules(a =>
            {
                a.RuleFor(x => x.Title).NotNull().MaxLocalized(ShowcaseRules.TitleMax);
                a.RuleFor(x => x.Text).NotNull().MaxLocalized(ShowcaseRules.LongTextMax);
            });
            RuleFor(x => x.Content.Contact).NotNull().ChildRules(c =>
            {
                c.RuleFor(x => x.Title).NotNull().MaxLocalized(ShowcaseRules.TitleMax);
                c.RuleFor(x => x.Text).NotNull().MaxLocalized(ShowcaseRules.TextMax);
                c.RuleFor(x => x.Address).NotNull().MaxLocalized(ShowcaseRules.TextMax);
                c.RuleFor(x => x.Hours).NotNull().MaxLocalized(ShowcaseRules.TitleMax * 2);
                c.RuleFor(x => x.Phone).Phone();
                c.RuleFor(x => x.Whatsapp).Phone();
                c.RuleFor(x => x.Email).OptionalEmail();
                c.RuleFor(x => x.MapsUrl).WebUrl();
                c.RuleFor(x => x.Social).NotNull().ChildRules(s =>
                {
                    s.RuleFor(x => x.Facebook).WebUrl();
                    s.RuleFor(x => x.Instagram).WebUrl();
                    s.RuleFor(x => x.Linkedin).WebUrl();
                    s.RuleFor(x => x.Youtube).WebUrl();
                    s.RuleFor(x => x.Tiktok).WebUrl();
                    s.RuleFor(x => x.X).WebUrl();
                });
            });
            RuleFor(x => x.Content.Seo).NotNull().ChildRules(s =>
            {
                s.RuleFor(x => x.Title).NotNull().MaxLocalized(70);
                s.RuleFor(x => x.Description).NotNull().MaxLocalized(300);
            });
        });
    }

    private sealed class IntroValidator : AbstractValidator<IntroBlock>
    {
        public IntroValidator()
        {
            RuleFor(x => x.Title).NotNull().MaxLocalized(ShowcaseRules.TitleMax);
            RuleFor(x => x.Text).NotNull().MaxLocalized(ShowcaseRules.TextMax);
        }
    }

    private sealed class HeroValidator : AbstractValidator<HeroBlock>
    {
        public HeroValidator()
        {
            RuleFor(x => x.Title).NotNull().MaxLocalized(ShowcaseRules.TitleMax);
            RuleFor(x => x.Text).NotNull().MaxLocalized(ShowcaseRules.TextMax);
            RuleFor(x => x.PrimaryCta).NotNull().MaxLocalized(40);
            RuleFor(x => x.SecondaryCta).NotNull().MaxLocalized(40);
        }
    }

    private sealed class CardValidator : AbstractValidator<CardItem>
    {
        public CardValidator()
        {
            RuleFor(x => x.Title).NotNull().MaxLocalized(ShowcaseRules.TitleMax);
            RuleFor(x => x.Text).NotNull().MaxLocalized(ShowcaseRules.TextMax);
            RuleFor(x => x.Icon).Must(i => i is null || ShowcaseRules.Icons.Contains(i)).WithErrorCode("SHOWCASE_ICON_UNKNOWN");
        }
    }
}

internal static class ShowcaseValidation
{
    /// <summary>Both languages within <paramref name="max"/> characters (a rule, not a validator class: the assembly scan would try to build one).</summary>
    public static IRuleBuilderOptions<T, Localized> MaxLocalized<T>(this IRuleBuilder<T, Localized> rule, int max) =>
        rule.Must(l => l is null || ((l.Fr ?? "").Length <= max && (l.Ar ?? "").Length <= max))
            .WithErrorCode("TEXT_TOO_LONG").WithMessage($"Each language is limited to {max} characters.");

    /// <summary>Absolute http(s) address or empty: no « javascript: » or relative links on the public page.</summary>
    public static IRuleBuilderOptions<T, string?> WebUrl<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(500).Must(u => string.IsNullOrWhiteSpace(u)
                || (Uri.TryCreate(u.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
            .WithErrorCode("URL_FORMAT").WithMessage("Enter a full web address starting with https://.");
}

internal sealed class ShowcaseHandlers(IAppDbContext db, Files.IFileService files, Settings.IBrandingReader brandingReader, IAuditTrail audit, ITenantContext tenant)
    : IQueryHandler<GetPublicSite, PublicSiteDto>, IQueryHandler<GetShowcaseSettings, ShowcaseSettingsDto>,
        ICommandHandler<SaveShowcase, ShowcaseSettingsDto>, ICommandHandler<ResetShowcaseToTemplate, ShowcaseSettingsDto>,
        ICommandHandler<UploadShowcaseImage, UploadedImage>
{
    public async Task<PublicSiteDto> Handle(GetPublicSite query, CancellationToken ct)
    {
        var site = await db.ShowcaseSites.AsNoTracking().FirstOrDefaultAsync(ct);
        var (company, branding, legal) = await IdentityAsync(site?.ShowLegalMentions ?? false, ct);
        var published = site?.IsPublished ?? true;
        if (!published) return new PublicSiteDto(false, company?.Sector ?? Sectors.Generic, branding, legal, null);
        var content = await ContentAsync(site, company, ct);
        var catalog = await ShowcaseCatalogQueries.CatalogAsync(db, site?.ShowPrices ?? false, ct);
        var services = ShowcaseCatalogQueries.Visible((await ShowcaseCatalogQueries.ServicesAsync(db, company?.Sector, ct)).Items);
        return new PublicSiteDto(true, company?.Sector ?? Sectors.Generic, branding, legal, content, catalog, services);
    }

    public async Task<ShowcaseSettingsDto> Handle(GetShowcaseSettings query, CancellationToken ct) =>
        await SettingsAsync(await db.ShowcaseSites.AsNoTracking().FirstOrDefaultAsync(ct), ct);

    public async Task<ShowcaseSettingsDto> Handle(SaveShowcase command, CancellationToken ct)
    {
        var company = await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var content = Clean(ShowcaseJson.Normalize(command.Content, ShowcaseTemplates.For(company?.Sector)));
        await EnsureImagesAsync(content, ct);

        var site = await db.ShowcaseSites.FirstOrDefaultAsync(ct) ?? db.ShowcaseSites.Add(new ShowcaseSite()).Entity;
        site.IsPublished = command.IsPublished;
        site.Content = ShowcaseJson.Serialize(content);
        if (command.ShowPrices is { } prices) site.ShowPrices = prices;
        if (command.ShowLegalMentions is { } legal && legal != site.ShowLegalMentions)
        {
            site.ShowLegalMentions = legal;
            audit.Record(legal ? "ShowcaseLegalMentionsShown" : "ShowcaseLegalMentionsHidden", nameof(ShowcaseSite), site.Id);
        }
        await db.SaveChangesAsync(ct);
        return await SettingsAsync(site, ct);
    }

    public async Task<ShowcaseSettingsDto> Handle(ResetShowcaseToTemplate command, CancellationToken ct)
    {
        var company = await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var site = await db.ShowcaseSites.FirstOrDefaultAsync(ct) ?? db.ShowcaseSites.Add(new ShowcaseSite()).Entity;
        site.Content = ShowcaseJson.Serialize(await DefaultContentAsync(company, ct));
        audit.Record("ShowcaseTemplateApplied", nameof(ShowcaseSite), site.Id, new { Sector = company?.Sector ?? Sectors.Generic });
        await db.SaveChangesAsync(ct);
        return await SettingsAsync(site, ct);
    }

    public async Task<UploadedImage> Handle(UploadShowcaseImage command, CancellationToken ct)
    {
        var file = await files.StoreAsync(new Files.FileUpload(FileCategory.Showcase, command.Content, command.FileName, nameof(ShowcaseSite)), ct);
        await db.SaveChangesAsync(ct);
        return new UploadedImage(file.Id);
    }

    private async Task<ShowcaseSettingsDto> SettingsAsync(ShowcaseSite? site, CancellationToken ct)
    {
        // The administrator sees every identifier, whatever the public option says.
        var (company, branding, legal) = await IdentityAsync(true, ct);
        var content = await ContentAsync(site, company, ct);
        var (services, fromTemplate) = await ShowcaseCatalogQueries.ServicesAsync(db, company?.Sector, ct);
        return new ShowcaseSettingsDto(site?.IsPublished ?? true, company?.Sector ?? Sectors.Generic, site is null, content, branding, legal, Sectors.All, ShowcaseRules.Icons,
            site?.ShowPrices ?? false, site?.ShowLegalMentions ?? false, services, fromTemplate);
    }

    private async Task<(CompanyProfile? Company, PublicBranding Branding, PublicCompany Legal)> IdentityAsync(bool withLegalIds, CancellationToken ct)
    {
        var company = await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        // Tenants are not tenant-filtered: pick the current one explicitly.
        var tenantName = await db.Tenants.AsNoTracking().Where(t => t.Id == tenant.TenantId).Select(t => t.Name).FirstOrDefaultAsync(ct);
        var slots = await brandingReader.SlotsAsync(ct);
        return (company, TenantBranding.Of(company, tenantName, slots), LegalOf(company, tenantName, withLegalIds));
    }

    private static PublicCompany LegalOf(CompanyProfile? c, string? tenantName, bool withLegalIds) =>
        new(FirstNonEmpty(c?.LegalName, tenantName) ?? "", withLegalIds ? c?.Ice : null, withLegalIds ? c?.Rc : null, withLegalIds ? c?.IdentifiantFiscal : null,
            c?.Address, c?.City, c?.Phone, c?.Email, c?.Website);

    private static string? FirstNonEmpty(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

    private async Task<ShowcaseContent> ContentAsync(ShowcaseSite? site, CompanyProfile? company, CancellationToken ct) =>
        site is null
            ? await DefaultContentAsync(company, ct)
            : ShowcaseJson.Deserialize(site.Content, ShowcaseTemplates.For(company?.Sector));

    /// <summary>
    /// What a tenant shows before editing anything: its sector template, completed with what the ERP already knows
    /// (catalogue brands, phone, e-mail, address), so a new tenant gets a credible page on day one.
    /// </summary>
    private async Task<ShowcaseContent> DefaultContentAsync(CompanyProfile? company, CancellationToken ct)
    {
        var template = ShowcaseTemplates.For(company?.Sector);
        var brands = template.BrandItems;
        if (brands.Count == 0)
        {
            brands = (await db.Brands.AsNoTracking().OrderBy(b => b.Name).Select(b => b.Name).Take(12).ToListAsync(ct))
                .Select(n => new BrandItem(n)).ToList();
        }

        var address = string.Join(", ", new[] { company?.Address, company?.City }.Where(v => !string.IsNullOrWhiteSpace(v)));
        var contact = template.Contact with
        {
            Phone = template.Contact.Phone ?? company?.Phone,
            Email = template.Contact.Email ?? company?.Email,
            Address = string.IsNullOrEmpty(template.Contact.Address.Fr) && address.Length > 0 ? new Localized(address, address) : template.Contact.Address,
        };
        return template with { BrandItems = brands, Contact = contact };
    }

    /// <summary>Trims every free text and drops empty list rows, so the page never shows a blank card.</summary>
    private static ShowcaseContent Clean(ShowcaseContent c)
    {
        static Localized T(Localized l) => new(l.Fr.Trim(), l.Ar.Trim());
        static string? U(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        static IntroBlock I(IntroBlock i) => new(T(i.Title), T(i.Text));
        static List<CardItem> Cards(IEnumerable<CardItem> items) => items
            .Select(i => i with { Title = T(i.Title), Text = T(i.Text) })
            .Where(i => i.Title.Fr.Length > 0 || i.Title.Ar.Length > 0).ToList();

        return c with
        {
            Hero = c.Hero with { Title = T(c.Hero.Title), Text = T(c.Hero.Text), PrimaryCta = T(c.Hero.PrimaryCta), SecondaryCta = T(c.Hero.SecondaryCta) },
            Products = I(c.Products), Categories = Cards(c.Categories), ShopUrl = U(c.ShopUrl),
            Services = I(c.Services), ServiceItems = Cards(c.ServiceItems),
            Why = I(c.Why), Figures = c.Figures.Select(f => new FigureItem(f.Value.Trim(), T(f.Label))).Where(f => f.Value.Length > 0).ToList(),
            Brands = I(c.Brands), BrandItems = c.BrandItems.Select(b => new BrandItem(b.Name.Trim(), b.LogoId, U(b.Url))).Where(b => b.Name.Length > 0).ToList(),
            About = c.About with { Title = T(c.About.Title), Text = T(c.About.Text) },
            Contact = c.Contact with
            {
                Title = T(c.Contact.Title), Text = T(c.Contact.Text), Address = T(c.Contact.Address), Hours = T(c.Contact.Hours),
                Phone = U(c.Contact.Phone), Whatsapp = U(c.Contact.Whatsapp), Email = U(c.Contact.Email), MapsUrl = U(c.Contact.MapsUrl),
                Social = new SocialLinks(U(c.Contact.Social.Facebook), U(c.Contact.Social.Instagram), U(c.Contact.Social.Linkedin),
                    U(c.Contact.Social.Youtube), U(c.Contact.Social.Tiktok), U(c.Contact.Social.X)),
            },
            Seo = c.Seo with { Title = T(c.Seo.Title), Description = T(c.Seo.Description) },
        };
    }

    /// <summary>Every image of the content must be a public file of this tenant (uploaded through the site screen).</summary>
    private async Task EnsureImagesAsync(ShowcaseContent c, CancellationToken ct)
    {
        var ids = new[] { c.Hero.ImageId, c.About.ImageId, c.Seo.ImageId }
            .Concat(c.Categories.Select(i => i.ImageId)).Concat(c.ServiceItems.Select(i => i.ImageId)).Concat(c.BrandItems.Select(b => b.LogoId))
            .Where(id => id is not null).Select(id => id!.Value).Distinct().ToList();
        if (ids.Count == 0) return;
        var known = await db.Files.AsNoTracking().CountAsync(f => ids.Contains(f.Id) && f.IsPublic, ct);
        if (known != ids.Count) throw new Domain.DomainException("SHOWCASE_IMAGE_UNKNOWN", "An image of the page was not uploaded through the public site screen.");
    }
}

// ---------- Contact requests (public form → sales follow-up) ----------

public sealed record SubmitContactRequest(string Name, string? Organization, string? Phone, string? Email, string Message, string Locale) : ICommand<Unit>;

public sealed record ContactRequestDto(
    Guid Id, DateTime CreatedAt, string Name, string? Organization, string? Phone, string? Email, string Message, string Locale,
    ContactRequestStatus Status, string? Notes);

public sealed record ListContactRequests(PageRequest Page, ContactRequestStatus? Status) : IQuery<PagedResult<ContactRequestDto>>;

public sealed record UpdateContactRequest(Guid Id, ContactRequestStatus Status, string? Notes) : ICommand<ContactRequestDto>;

internal sealed class SubmitContactRequestValidator : AbstractValidator<SubmitContactRequest>
{
    public SubmitContactRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Organization).MaximumLength(160);
        RuleFor(x => x.Phone).MaximumLength(30).Phone();
        RuleFor(x => x.Email).OptionalEmail();
        RuleFor(x => x.Message).NotEmpty().MinimumLength(5).MaximumLength(4000);
        RuleFor(x => x.Locale).Locale();
        // Without a way to answer, the request is useless to the sales team.
        RuleFor(x => x).Must(x => !string.IsNullOrWhiteSpace(x.Phone) || !string.IsNullOrWhiteSpace(x.Email))
            .WithName("Phone").WithErrorCode("CONTACT_REACH_REQUIRED").WithMessage("Leave a phone number or an e-mail address.");
    }
}

internal sealed class UpdateContactRequestValidator : AbstractValidator<UpdateContactRequest>
{
    public UpdateContactRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

internal sealed class ContactRequestHandlers(IAppDbContext db, ICurrentUser user)
    : ICommandHandler<SubmitContactRequest, Unit>, IQueryHandler<ListContactRequests, PagedResult<ContactRequestDto>>,
        ICommandHandler<UpdateContactRequest, ContactRequestDto>
{
    public async Task<Unit> Handle(SubmitContactRequest c, CancellationToken ct)
    {
        var request = new ContactRequest
        {
            Name = c.Name.Trim(), Organization = Blank(c.Organization), Phone = Blank(c.Phone), Email = Blank(c.Email),
            Message = c.Message.Trim(), Locale = c.Locale,
        };
        db.ContactRequests.Add(request);
        await NotifyAsync(request, ct);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    /// <summary>Copy by e-mail to the site's contact address (else the company's), only when the tenant's SMTP is on.</summary>
    private async Task NotifyAsync(ContactRequest r, CancellationToken ct)
    {
        var mail = await db.MailSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        if (mail is not { Enabled: true }) return;

        var company = await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var site = await db.ShowcaseSites.AsNoTracking().FirstOrDefaultAsync(ct);
        var siteEmail = site is null ? null : ShowcaseJson.Deserialize(site.Content, ShowcaseTemplates.For(company?.Sector)).Contact.Email;
        var to = Blank(siteEmail) ?? Blank(company?.Email);
        if (to is null || !MailText.IsValidAddress(to)) return;

        var body = string.Join('\n',
            "Nouvelle demande de contact reçue depuis le site.", "",
            $"Nom : {r.Name}", $"Cabinet / clinique : {r.Organization ?? "—"}", $"Téléphone : {r.Phone ?? "—"}", $"E-mail : {r.Email ?? "—"}", "",
            r.Message, "",
            "À traiter dans Ventes → Demandes de contact.");
        MailQueue.Enqueue(db, user, MailPurpose.ContactRequest, null, MailLanguage.Fr, [to], [], $"Demande de contact — {r.Name}", body, [], []);
    }

    public async Task<PagedResult<ContactRequestDto>> Handle(ListContactRequests q, CancellationToken ct)
    {
        var rows = db.ContactRequests.AsNoTracking();
        if (q.Status is { } status) rows = rows.Where(r => r.Status == status);
        if (q.Page.Like is { } like)
        {
            rows = rows.Where(r => EF.Functions.ILike(r.Name, like) || (r.Organization != null && EF.Functions.ILike(r.Organization, like))
                || (r.Email != null && EF.Functions.ILike(r.Email, like)) || (r.Phone != null && EF.Functions.ILike(r.Phone, like)));
        }

        return await rows.SortBy(q.Page, new Dictionary<string, System.Linq.Expressions.Expression<Func<ContactRequest, object?>>>
            {
                ["createdAt"] = r => r.CreatedAt, ["name"] = r => r.Name, ["status"] = r => r.Status,
            }, "createdAt", defaultDescending: true)
            .Select(r => new ContactRequestDto(r.Id, r.CreatedAt, r.Name, r.Organization, r.Phone, r.Email, r.Message, r.Locale, r.Status, r.Notes))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<ContactRequestDto> Handle(UpdateContactRequest c, CancellationToken ct)
    {
        var r = await db.ContactRequests.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new Domain.NotFoundException(nameof(ContactRequest), c.Id);
        r.Status = c.Status;
        r.Notes = Blank(c.Notes);
        await db.SaveChangesAsync(ct);
        return new ContactRequestDto(r.Id, r.CreatedAt, r.Name, r.Organization, r.Phone, r.Email, r.Message, r.Locale, r.Status, r.Notes);
    }

    private static string? Blank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}
