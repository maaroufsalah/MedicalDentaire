namespace MedicalDentaire.Application.Documents;

/// <summary>
/// Spells a dirham amount in French or Arabic, as required at the foot of Moroccan invoices
/// ("Arrêtée la présente facture à la somme de …"). Pure and culture-independent.
/// </summary>
public static class AmountInWords
{
    public static string French(decimal amount)
    {
        var (negative, whole, cents) = Split(amount);
        var parts = new List<string>();
        if (whole > 0 || cents == 0)
        {
            // "un million de dirhams": a round million/milliard is a noun, so the currency takes "de".
            var unit = whole <= 1 ? "dirham" : "dirhams";
            var of = whole >= 1_000_000 && whole % 1_000_000 == 0 ? "de " : "";
            parts.Add($"{FrenchNumber(whole)} {of}{unit}");
        }

        if (cents > 0) parts.Add($"{FrenchNumber(cents)} {(cents == 1 ? "centime" : "centimes")}");
        return (negative ? "moins " : "") + string.Join(" et ", parts);
    }

    public static string Arabic(decimal amount)
    {
        var (negative, whole, cents) = Split(amount);
        var parts = new List<string>();
        if (whole > 0 || cents == 0) parts.Add(ArabicCounted(whole, Dirham));
        if (cents > 0) parts.Add(ArabicCounted(cents, Centime));
        return (negative ? "ناقص " : "") + string.Join(" و", parts);
    }

    private static (bool Negative, long Whole, int Cents) Split(decimal amount)
    {
        var rounded = Math.Round(Math.Abs(amount), 2, MidpointRounding.AwayFromZero);
        var whole = (long)Math.Truncate(rounded);
        return (amount < 0 && rounded > 0, whole, (int)((rounded - whole) * 100));
    }

    // ---------- French (traditional spelling: hyphens only below 100) ----------

    private static readonly string[] FrUnits =
        ["zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf", "dix", "onze", "douze", "treize", "quatorze", "quinze", "seize"];

    private static readonly string[] FrTens = ["", "", "vingt", "trente", "quarante", "cinquante", "soixante"];

    public static string FrenchNumber(long n)
    {
        if (n == 0) return FrUnits[0];
        var words = new List<string>();
        var milliards = n / 1_000_000_000;
        var millions = n / 1_000_000 % 1000;
        var thousands = n / 1000 % 1000;
        var units = n % 1000;

        // Million and milliard are nouns (plural, and "vingts/cents" keep their s before them);
        // mille is an invariable adjective ("deux mille", "quatre-vingt mille").
        if (milliards > 0) words.Add(milliards == 1 ? "un milliard" : $"{FrenchNumber(milliards)} milliards");
        if (millions > 0) words.Add(millions == 1 ? "un million" : $"{FrBelow1000((int)millions, true)} millions");
        if (thousands > 0) words.Add(thousands == 1 ? "mille" : $"{FrBelow1000((int)thousands, false)} mille");
        if (units > 0) words.Add(FrBelow1000((int)units, true));
        return string.Join(' ', words);
    }

    /// <param name="final">False when followed by "mille": "cent" and "vingt" then stay singular.</param>
    private static string FrBelow1000(int n, bool final)
    {
        var hundreds = n / 100;
        var rest = n % 100;
        var restWords = rest == 0 ? null : FrBelow100(rest, final);
        if (hundreds == 0) return restWords!;
        var cent = hundreds == 1 ? "cent" : $"{FrUnits[hundreds]} cent{(rest == 0 && final ? "s" : "")}";
        return restWords is null ? cent : $"{cent} {restWords}";
    }

    private static string FrBelow100(int n, bool final)
    {
        if (n <= 16) return FrUnits[n];
        if (n < 20) return $"dix-{FrUnits[n - 10]}";
        var tens = n / 10;
        var unit = n % 10;
        return tens switch
        {
            <= 6 => unit switch
            {
                0 => FrTens[tens],
                1 => $"{FrTens[tens]} et un",
                _ => $"{FrTens[tens]}-{FrUnits[unit]}",
            },
            7 => unit == 1 ? "soixante et onze" : $"soixante-{FrBelow100(10 + unit, final)}",
            8 => unit == 0 ? (final ? "quatre-vingts" : "quatre-vingt") : $"quatre-vingt-{FrUnits[unit]}",
            _ => $"quatre-vingt-{FrBelow100(10 + unit, final)}",
        };
    }

    // ---------- Arabic (standard Arabic, nominative; numbers 3-10 take the feminine form for masculine nouns) ----------

    /// <summary>Forms of a counted masculine noun: singular, dual, plural (3-10), accusative singular (11-99).</summary>
    private sealed record Noun(string Singular, string Dual, string Plural, string Accusative, string DualConstruct = "");

    private static readonly Noun Dirham = new("درهم", "درهمان", "دراهم", "درهما");
    private static readonly Noun Centime = new("سنتيم", "سنتيمان", "سنتيمات", "سنتيما");
    private static readonly Noun Thousand = new("ألف", "ألفان", "آلاف", "ألفا", "ألفا");
    private static readonly Noun Million = new("مليون", "مليونان", "ملايين", "مليونا", "مليونا");
    private static readonly Noun Milliard = new("مليار", "ملياران", "مليارات", "مليارا", "مليارا");

    private static readonly string[] ArUnits = ["", "واحد", "اثنان", "ثلاثة", "أربعة", "خمسة", "ستة", "سبعة", "ثمانية", "تسعة", "عشرة"];
    private static readonly string[] ArTens = ["", "عشرة", "عشرون", "ثلاثون", "أربعون", "خمسون", "ستون", "سبعون", "ثمانون", "تسعون"];
    private static readonly string[] ArHundreds = ["", "مائة", "مائتان", "ثلاثمائة", "أربعمائة", "خمسمائة", "ستمائة", "سبعمائة", "ثمانمائة", "تسعمائة"];

    /// <summary>A number followed by its counted noun, e.g. "درهمان", "ثلاثة دراهم", "أحد عشر درهما", "مائتا درهم".</summary>
    private static string ArabicCounted(long n, Noun noun)
    {
        if (n == 0) return $"صفر {noun.Singular}";
        if (n == 1) return $"{noun.Singular} واحد";
        if (n == 2) return noun.Dual;
        return $"{ArabicNumber(n)} {NounAfter(n, noun)}";
    }

    /// <summary>Number without its counted noun; a trailing dual takes the construct form (مائتا, ألفا) since a noun follows.</summary>
    public static string ArabicNumber(long n)
    {
        if (n == 0) return "صفر";
        var groups = new (long Value, Noun? Scale)[]
        {
            (n / 1_000_000_000, Milliard), (n / 1_000_000 % 1000, Million), (n / 1000 % 1000, Thousand), (n % 1000, null),
        };
        var lastNonZero = Array.FindLastIndex(groups, g => g.Value > 0);
        var words = new List<string>();
        for (var i = 0; i < groups.Length; i++)
        {
            var (value, scale) = groups[i];
            if (value == 0) continue;
            var last = i == lastNonZero;
            if (scale is null)
            {
                words.Add(ArBelow1000((int)value, construct: true));
                continue;
            }

            words.Add(value switch
            {
                1 => scale.Singular,
                2 => last ? scale.DualConstruct : scale.Dual,
                // When the currency follows directly, the scale is in construct state: "أحد عشر ألف درهم".
                _ => $"{ArBelow1000((int)value, construct: true)} {(last && value % 100 > 10 ? scale.Singular : NounAfter(value, scale))}",
            });
        }

        return string.Join(" و", words);
    }

    private static string NounAfter(long n, Noun noun) => (n % 100) switch
    {
        0 => noun.Singular,
        1 or 2 => noun.Singular,
        <= 10 => noun.Plural,
        _ => noun.Accusative,
    };

    private static string ArBelow1000(int n, bool construct)
    {
        var hundreds = n / 100;
        var rest = n % 100;
        var words = new List<string>();
        if (hundreds > 0) words.Add(hundreds == 2 && rest == 0 && construct ? "مائتا" : ArHundreds[hundreds]);
        if (rest > 0) words.Add(ArBelow100(rest));
        return string.Join(" و", words);
    }

    private static string ArBelow100(int n)
    {
        if (n <= 10) return ArUnits[n];
        if (n == 11) return "أحد عشر";
        if (n == 12) return "اثنا عشر";
        if (n < 20) return $"{ArUnits[n - 10]} عشر";
        var unit = n % 10;
        return unit == 0 ? ArTens[n / 10] : $"{ArUnits[unit]} و{ArTens[n / 10]}";
    }
}
