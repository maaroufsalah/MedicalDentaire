using QuestPDF.Drawing;
using QuestPDF.Infrastructure;
using ZXing;
using ZXing.Common;
using ZXing.Rendering;

namespace MedicalDentaire.Infrastructure.Pdf;

/// <summary>QuestPDF licence and embedded fonts, initialised once per process.</summary>
public static class PdfSetup
{
    /// <summary>IBM Plex Sans Arabic also covers Latin, so one family renders FR and AR consistently.</summary>
    public const string Font = "IBM Plex Sans Arabic";

    private static readonly Lazy<bool> Initialised = new(() =>
    {
        // Community licence: see docs/ARCHITECTURE.md open points (to validate with the client).
        QuestPDF.Settings.License = LicenseType.Community;
        var assembly = typeof(PdfSetup).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            FontManager.RegisterFontFromStream(stream);
        }

        return true;
    });

    public static void EnsureInitialised() => _ = Initialised.Value;
}

/// <summary>Barcodes rendered as SVG (vector: crisp on thermal printers and in PDFs).</summary>
public static class BarcodeSvg
{
    /// <param name="code128">Forces Code-128 (location codes that happen to be 8 or 13 digits must not become EAN).</param>
    public static string Render(string code, int width, int height, bool code128 = false)
    {
        var format = code128 ? BarcodeFormat.CODE_128
            : code.Length == 13 && code.All(char.IsAsciiDigit) ? BarcodeFormat.EAN_13
            : code.Length == 8 && code.All(char.IsAsciiDigit) ? BarcodeFormat.EAN_8
            : BarcodeFormat.CODE_128;
        var writer = new BarcodeWriterSvg
        {
            Format = format,
            Options = new EncodingOptions { Width = width, Height = height, Margin = 0, PureBarcode = true },
        };
        return writer.Write(code).Content;
    }
}
