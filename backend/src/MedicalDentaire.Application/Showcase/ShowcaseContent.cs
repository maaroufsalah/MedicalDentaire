using System.Reflection;
using System.Text.Json;

namespace MedicalDentaire.Application.Showcase;

/// <summary>A text typed in French and in Arabic; English pages show the French text.</summary>
public sealed record Localized(string Fr = "", string Ar = "")
{
    public static readonly Localized Empty = new();
}

public sealed record SectionState(string Key, bool Enabled);

public sealed record HeroBlock(Localized Title, Localized Text, Localized PrimaryCta, Localized SecondaryCta, Guid? ImageId);

public sealed record IntroBlock(Localized Title, Localized Text);

/// <summary>Card of a list (product category, service). Icon: one of <see cref="ShowcaseRules.Icons"/>.</summary>
public sealed record CardItem(Localized Title, Localized Text, Guid? ImageId = null, string? Icon = null);

/// <summary>Key figure: the value is shown as typed (« 2 500+ », « 48 h »).</summary>
public sealed record FigureItem(string Value, Localized Label);

public sealed record BrandItem(string Name, Guid? LogoId = null, string? Url = null);

public sealed record AboutBlock(Localized Title, Localized Text, Guid? ImageId);

public sealed record SocialLinks(string? Facebook = null, string? Instagram = null, string? Linkedin = null, string? Youtube = null, string? Tiktok = null, string? X = null);

public sealed record ContactBlock(
    Localized Title, Localized Text, Localized Address, string? Phone, string? Whatsapp, string? Email, Localized Hours,
    string? MapsUrl, SocialLinks Social);

public sealed record SeoBlock(Localized Title, Localized Description, Guid? ImageId);

/// <summary>
/// Everything the public homepage shows, per tenant. Stored as one JSON document; the order of
/// <see cref="Sections"/> is the order on the page. Header and footer are always shown.
/// </summary>
public sealed record ShowcaseContent(
    IReadOnlyList<SectionState> Sections,
    HeroBlock Hero,
    IntroBlock Products,
    IReadOnlyList<CardItem> Categories,
    string? ShopUrl,
    IntroBlock Services,
    IReadOnlyList<CardItem> ServiceItems,
    IntroBlock Why,
    IReadOnlyList<FigureItem> Figures,
    IntroBlock Brands,
    IReadOnlyList<BrandItem> BrandItems,
    AboutBlock About,
    ContactBlock Contact,
    SeoBlock Seo);

public static class ShowcaseRules
{
    public static readonly string[] SectionKeys = ["hero", "products", "services", "why", "brands", "about", "contact"];

    /// <summary>Line icons offered for services (the front maps each key to one icon).</summary>
    public static readonly string[] Icons =
        ["truck", "advice", "quote", "traceability", "support", "warehouse", "shield", "clock", "box", "award", "map", "card"];

    public const int TitleMax = 160;
    public const int TextMax = 1200;
    public const int LongTextMax = 4000;
    public const int MaxCards = 12;
    public const int MaxFigures = 4;
    public const int MaxBrands = 24;
}

/// <summary>
/// Business sectors a tenant can choose. Each one may ship templates (public site today; categories, variant
/// attributes, units and vocabulary later). A sector without its own template uses the generic one.
/// </summary>
public static class Sectors
{
    public const string Generic = "generic";
    public const string MedicalDental = "medical-dental";

    public static readonly string[] All =
        [MedicalDental, "parapharmacy", "cosmetics", "food", "clothing", "footwear", "sport", "services", Generic];

    public static bool IsKnown(string? code) => code is not null && All.Contains(code);
}

public static class ShowcaseJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(ShowcaseContent content) => JsonSerializer.Serialize(content, Options);

    /// <summary>Reads a stored document; anything missing (older shape, hand edits) is taken from <paramref name="fallback"/>.</summary>
    public static ShowcaseContent Deserialize(string json, ShowcaseContent fallback)
    {
        ShowcaseContent? read;
        try
        {
            read = JsonSerializer.Deserialize<ShowcaseContent>(json, Options);
        }
        catch (JsonException)
        {
            read = null;
        }

        return Normalize(read, fallback);
    }

    public static ShowcaseContent Normalize(ShowcaseContent? c, ShowcaseContent fallback)
    {
        if (c is null) return fallback;

        // Every known section exactly once, in the stored order; a section added to the product later is appended.
        var sections = (c.Sections ?? []).Where(s => s?.Key is not null && ShowcaseRules.SectionKeys.Contains(s.Key))
            .DistinctBy(s => s.Key).ToList();
        sections.AddRange(fallback.Sections.Where(f => sections.All(s => s.Key != f.Key)));

        return c with
        {
            Sections = sections,
            Hero = c.Hero is null ? fallback.Hero : c.Hero with
            {
                Title = c.Hero.Title ?? Localized.Empty, Text = c.Hero.Text ?? Localized.Empty,
                PrimaryCta = c.Hero.PrimaryCta ?? Localized.Empty, SecondaryCta = c.Hero.SecondaryCta ?? Localized.Empty,
            },
            Products = Intro(c.Products, fallback.Products),
            Categories = Cards(c.Categories),
            Services = Intro(c.Services, fallback.Services),
            ServiceItems = Cards(c.ServiceItems),
            Why = Intro(c.Why, fallback.Why),
            Figures = (c.Figures ?? []).Where(f => f is not null).Select(f => f with { Value = f.Value ?? "", Label = f.Label ?? Localized.Empty }).ToList(),
            Brands = Intro(c.Brands, fallback.Brands),
            BrandItems = (c.BrandItems ?? []).Where(b => b is not null).Select(b => b with { Name = b.Name ?? "" }).ToList(),
            About = c.About is null ? fallback.About : c.About with { Title = c.About.Title ?? Localized.Empty, Text = c.About.Text ?? Localized.Empty },
            Contact = c.Contact is null ? fallback.Contact : c.Contact with
            {
                Title = c.Contact.Title ?? Localized.Empty, Text = c.Contact.Text ?? Localized.Empty,
                Address = c.Contact.Address ?? Localized.Empty, Hours = c.Contact.Hours ?? Localized.Empty,
                Social = c.Contact.Social ?? new SocialLinks(),
            },
            Seo = c.Seo is null ? fallback.Seo : c.Seo with { Title = c.Seo.Title ?? Localized.Empty, Description = c.Seo.Description ?? Localized.Empty },
        };

        static IntroBlock Intro(IntroBlock? i, IntroBlock f) => i is null ? f : new IntroBlock(i.Title ?? Localized.Empty, i.Text ?? Localized.Empty);

        static List<CardItem> Cards(IReadOnlyList<CardItem>? items) =>
            (items ?? []).Where(i => i is not null).Select(i => i with { Title = i.Title ?? Localized.Empty, Text = i.Text ?? Localized.Empty }).ToList();
    }
}

/// <summary>Sector templates of the public site: JSON resources embedded next to this file (data, not code).</summary>
public static class ShowcaseTemplates
{
    private static readonly Lazy<Dictionary<string, string>> Raw = new(Load);

    public static bool Has(string sector) => Raw.Value.ContainsKey(sector);

    /// <summary>The sector's template, or the generic one when the sector has none yet.</summary>
    public static ShowcaseContent For(string? sector)
    {
        var json = sector is not null && Raw.Value.TryGetValue(sector, out var own) ? own : Raw.Value[Sectors.Generic];
        return JsonSerializer.Deserialize<ShowcaseContent>(json, ShowcaseJson.Options)
            ?? throw new InvalidOperationException($"Showcase template '{sector}' is empty.");
    }

    private static Dictionary<string, string> Load()
    {
        var assembly = typeof(ShowcaseTemplates).Assembly;
        const string prefix = "MedicalDentaire.Application.Showcase.Templates.";
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(prefix, StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            result[name[prefix.Length..^".json".Length]] = reader.ReadToEnd();
        }

        return result;
    }
}
