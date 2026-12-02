using ClosedXML.Excel;
using MedicalDentaire.Application.Catalog;

namespace MedicalDentaire.Infrastructure.Excel;

/// <summary>Product import/export template. Headers are matched by name, so columns may be reordered.</summary>
internal sealed class ProductSpreadsheet : IProductSpreadsheet
{
    private static readonly string[] Headers =
    [
        "Produit", "Nom arabe", "SKU", "Variante", "Catégorie", "Marque", "Unité", "TVA %", "Prix achat HT", "Prix vente HT",
        "Code-barres", "Stock min", "Stock max", "Lots", "Péremption", "Séries", "Fabricant", "Réf. fabricant", "Classe DM", "N° enregistrement",
    ];

    public IReadOnlyList<ProductSheetRow> Read(Stream content)
    {
        using var workbook = new XLWorkbook(content);
        var ws = workbook.Worksheets.First();
        var header = ws.Row(1).CellsUsed().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
        string? S(IXLRow row, string name) => header.TryGetValue(name, out var col) && !row.Cell(col).IsEmpty() ? row.Cell(col).GetString().Trim() : null;
        decimal? D(IXLRow row, string name) => S(row, name) is { } v && decimal.TryParse(v.Replace(',', '.'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
        bool? B(IXLRow row, string name) => S(row, name)?.ToUpperInvariant() switch { "OUI" or "YES" or "1" or "X" or "TRUE" => true, "NON" or "NO" or "0" or "FALSE" => false, _ => null };

        return ws.RowsUsed().Skip(1).Select(row => new ProductSheetRow(
            row.RowNumber(), S(row, "Produit"), S(row, "Nom arabe"), S(row, "SKU"), S(row, "Variante"), S(row, "Catégorie"), S(row, "Marque"),
            S(row, "Unité"), D(row, "TVA %"), D(row, "Prix achat HT"), D(row, "Prix vente HT"), S(row, "Code-barres"), D(row, "Stock min"),
            D(row, "Stock max"), B(row, "Lots"), B(row, "Péremption"), B(row, "Séries"), S(row, "Fabricant"), S(row, "Réf. fabricant"),
            S(row, "Classe DM"), S(row, "N° enregistrement"))).ToList();
    }

    public byte[] Write(IReadOnlyList<ProductSheetRow> rows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.AddWorksheet("Produits");
        for (var i = 0; i < Headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = Headers[i];
        }

        var r = 2;
        foreach (var p in rows)
        {
            object?[] values =
            [
                p.ProductName, p.NameAr, p.Sku, p.VariantName, p.Category, p.Brand, p.Unit, p.VatRate, p.PurchasePrice, p.SalePrice,
                p.Barcode, p.MinStock, p.MaxStock, YesNo(p.TrackLots), YesNo(p.TrackExpiry), YesNo(p.TrackSerials), p.Manufacturer,
                p.ManufacturerRef, p.DeviceClass, p.RegistrationNumber,
            ];
            for (var c = 0; c < values.Length; c++)
            {
                // Barcodes and SKUs stay text: Excel would otherwise turn 6111234567890 into 6.11E+12.
                ws.Cell(r, c + 1).Value = values[c] switch
                {
                    decimal d => d,
                    null => Blank.Value,
                    var v => v.ToString(),
                };
            }

            r++;
        }

        ws.Column(3).Style.NumberFormat.Format = "@";
        ws.Column(11).Style.NumberFormat.Format = "@";
        var headerRow = ws.Range(1, 1, 1, Headers.Length);
        headerRow.Style.Font.Bold = true;
        headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#E7F6F0");
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents(1, Math.Min(r, 200));
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string? YesNo(bool? value) => value switch { true => "Oui", false => "Non", null => null };
}
