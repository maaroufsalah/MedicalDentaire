using System.Globalization;
using System.Text;
using MedicalDentaire.Application.Catalog;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MedicalDentaire.Infrastructure.Pdf;

internal sealed class LabelRenderer : ILabelRenderer
{
    public byte[] RenderPdf(IReadOnlyList<LabelData> labels, LabelFormat format)
    {
        PdfSetup.EnsureInitialised();
        return format == LabelFormat.A4Sheet24 ? Sheet(labels) : Thermal(labels, format);
    }

    private static byte[] Sheet(IReadOnlyList<LabelData> labels) =>
        Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginVertical(13, Unit.Millimetre);
            page.MarginHorizontal(0);
            page.DefaultTextStyle(t => t.FontFamily(PdfSetup.Font).FontSize(7));
            page.Content().Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn();
                    c.RelativeColumn();
                    c.RelativeColumn();
                });
                foreach (var label in labels)
                {
                    table.Cell().Height(37, Unit.Millimetre).Padding(3, Unit.Millimetre).Element(c => Label(c, label, 60));
                }
            });
        })).GeneratePdf();

    private static byte[] Thermal(IReadOnlyList<LabelData> labels, LabelFormat format)
    {
        var (w, h) = format == LabelFormat.Thermal50x30 ? (50f, 30f) : (40f, 25f);
        return Document.Create(doc =>
        {
            foreach (var label in labels)
            {
                doc.Page(page =>
                {
                    page.Size(w, h, Unit.Millimetre);
                    page.Margin(1.5f, Unit.Millimetre);
                    page.DefaultTextStyle(t => t.FontFamily(PdfSetup.Font).FontSize(format == LabelFormat.Thermal50x30 ? 6.5f : 5.5f));
                    page.Content().Element(c => Label(c, label, w - 3));
                });
            }
        }).GeneratePdf();
    }

    private static void Label(IContainer container, LabelData label, float widthMm) =>
        container.Column(col =>
        {
            col.Spacing(1);
            col.Item().Text(label.Name).SemiBold().ClampLines(2);
            col.Item().Row(row =>
            {
                row.RelativeItem().Text(label.Sku).FontSize(6);
                if (label.PriceTtc is { } price) row.AutoItem().Text($"{price.ToString("N2", CultureInfo.InvariantCulture)} MAD").Bold();
            });
            if (label.LotNumber is not null || label.ExpiryDate is not null)
            {
                col.Item().Text($"{(label.LotNumber is null ? "" : "LOT " + label.LotNumber)}  {(label.ExpiryDate is { } e ? "EXP " + e.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "")}".Trim()).FontSize(6);
            }

            col.Item().Height(9, Unit.Millimetre).Svg(BarcodeSvg.Render(label.Barcode, (int)(widthMm * 8), 72));
            col.Item().AlignCenter().Text(label.Barcode).FontSize(6).LetterSpacing(0.1f);
        });

    /// <summary>
    /// ZPL II for Zebra printers at 203 dpi (8 dots/mm). EAN-13 uses ^BE, everything else Code-128 (^BC).
    /// ^CI28 switches the printer to UTF-8 so accented product names print correctly.
    /// </summary>
    public string RenderZpl(IReadOnlyList<LabelData> labels, LabelFormat format)
    {
        var (w, h) = format == LabelFormat.Thermal40x25 ? (320, 200) : (400, 240);
        var sb = new StringBuilder();
        foreach (var l in labels)
        {
            var ean = l.Barcode.Length == 13 && l.Barcode.All(char.IsAsciiDigit);
            sb.Append("^XA^CI28").Append(CultureInfo.InvariantCulture, $"^PW{w}^LL{h}")
              .Append(CultureInfo.InvariantCulture, $"^FO12,10^A0N,22,22^FB{w - 24},2,0,L^FD{Escape(l.Name)}^FS")
              .Append(CultureInfo.InvariantCulture, $"^FO12,60^A0N,18,18^FD{Escape(l.Sku)}^FS");
            if (l.PriceTtc is { } price)
            {
                sb.Append(CultureInfo.InvariantCulture, $"^FO{w - 150},60^A0N,22,22^FD{price.ToString("N2", CultureInfo.InvariantCulture)} MAD^FS");
            }

            if (l.LotNumber is not null || l.ExpiryDate is not null)
            {
                var lot = $"{(l.LotNumber is null ? "" : "LOT " + l.LotNumber)} {(l.ExpiryDate is { } e ? "EXP " + e.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "")}".Trim();
                sb.Append(CultureInfo.InvariantCulture, $"^FO12,84^A0N,16,16^FD{Escape(lot)}^FS");
            }

            sb.Append(CultureInfo.InvariantCulture, $"^FO30,{h - 110}^BY2")
              .Append(ean ? $"^BEN,70,Y,N^FD{l.Barcode[..12]}^FS" : $"^BCN,70,Y,N,N^FD{Escape(l.Barcode)}^FS")
              .Append("^XZ\n");
        }

        return sb.ToString();
    }

    private static string Escape(string value) => value.Replace("^", " ", StringComparison.Ordinal).Replace("~", " ", StringComparison.Ordinal);
}
