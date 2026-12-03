using System.Globalization;
using System.Text;
using MedicalDentaire.Application.Catalog;
using MedicalDentaire.Application.Stock;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MedicalDentaire.Infrastructure.Pdf;

internal sealed class LabelRenderer : ILabelRenderer
{
    /// <summary>"1 234,50 MAD": the French number format used on every document (ZPL gets a plain space: printer fonts may lack the no-break space).</summary>
    private static string Price(decimal value, string groupSeparator) =>
        value.ToString("#,##0.00", new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = groupSeparator }) + groupSeparator + "MAD";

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
                if (label.PriceTtc is { } price) row.AutoItem().Text(Price(price, " ")).Bold();
            });
            if (label.LotNumber is not null || label.ExpiryDate is not null)
            {
                col.Item().Text($"{(label.LotNumber is null ? "" : "LOT " + label.LotNumber)}  {(label.ExpiryDate is { } e ? "EXP " + e.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "")}".Trim()).FontSize(6);
            }

            col.Item().Height(9, Unit.Millimetre).Svg(BarcodeSvg.Render(label.Barcode, (int)(widthMm * 8), 72));
            col.Item().AlignCenter().Text(label.Barcode).FontSize(6).LetterSpacing(0.1f);
        });

    /// <summary>
    /// Shelf labels: big location code, its name, and a Code-128 of the code alone so a scan in the count or
    /// receipt screen selects the location. A4 sheet (same 3 × 8 grid as products) or one label per thermal page.
    /// </summary>
    public byte[] RenderLocationPdf(IReadOnlyList<LocationLabelData> labels, LabelFormat format)
    {
        PdfSetup.EnsureInitialised();
        if (format == LabelFormat.A4Sheet24)
        {
            return Document.Create(doc => doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginVertical(13, Unit.Millimetre);
                page.MarginHorizontal(0);
                page.DefaultTextStyle(t => t.FontFamily(PdfSetup.Font).FontSize(8));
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
                        table.Cell().Height(37, Unit.Millimetre).Padding(3, Unit.Millimetre).Element(c => LocationLabel(c, label, 64, 16, 14));
                    }
                });
            })).GeneratePdf();
        }

        var (w, h) = format == LabelFormat.Thermal50x30 ? (50f, 30f) : (40f, 25f);
        return Document.Create(doc =>
        {
            foreach (var label in labels)
            {
                doc.Page(page =>
                {
                    page.Size(w, h, Unit.Millimetre);
                    page.Margin(1.5f, Unit.Millimetre);
                    page.DefaultTextStyle(t => t.FontFamily(PdfSetup.Font).FontSize(6.5f));
                    page.Content().Element(c => LocationLabel(c, label, w - 3, format == LabelFormat.Thermal50x30 ? 13 : 11, format == LabelFormat.Thermal50x30 ? 11 : 8));
                });
            }
        }).GeneratePdf();
    }

    /// <summary>The barcode takes whatever height the code and name leave, so every label size fits (the Arabic-capable font has tall lines).</summary>
    private static void LocationLabel(IContainer container, LocationLabelData label, float widthMm, float codeSize, float barHeightMm) =>
        container.Decoration(d =>
        {
            d.Before().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text(label.Code).FontSize(codeSize).Bold().LineHeight(1);
                    row.AutoItem().AlignBottom().Text(label.WarehouseCode).FontSize(6).LineHeight(1);
                });
                if (!string.IsNullOrWhiteSpace(label.Name)) col.Item().Text(label.Name).LineHeight(1).ClampLines(1);
            });
            d.Content().PaddingTop(1, Unit.Millimetre).AlignCenter().AlignMiddle()
                .Svg(BarcodeSvg.Render(label.Code, (int)(widthMm * 8), (int)(barHeightMm * 8), code128: true)).FitArea();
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
                sb.Append(CultureInfo.InvariantCulture, $"^FO{w - 150},60^A0N,22,22^FD{Price(price, " ")}^FS");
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
