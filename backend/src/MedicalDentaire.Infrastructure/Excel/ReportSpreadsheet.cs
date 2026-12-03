using ClosedXML.Excel;
using MedicalDentaire.Application.Accounting;

namespace MedicalDentaire.Infrastructure.Excel;

/// <summary>Accounting exports: one worksheet per sheet, typed cells (numbers stay numeric for the accountant), frozen header.</summary>
internal sealed class ReportSpreadsheet : IReportSpreadsheet
{
    private const string MoneyFormat = "#,##0.00";

    public byte[] Write(IReadOnlyList<ReportSheet> sheets)
    {
        using var workbook = new XLWorkbook();
        foreach (var sheet in sheets)
        {
            var ws = workbook.AddWorksheet(sheet.Name.Length > 31 ? sheet.Name[..31] : sheet.Name);
            ws.Cell(1, 1).Value = sheet.Title;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;
            var r = 2;
            foreach (var line in sheet.Subtitle) ws.Cell(r++, 1).Value = line;

            var head = r + 1;
            for (var c = 0; c < sheet.Columns.Count; c++) ws.Cell(head, c + 1).Value = sheet.Columns[c].Header;
            var header = ws.Range(head, 1, head, sheet.Columns.Count);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E7F6F0");

            r = head + 1;
            foreach (var row in sheet.Rows) Write(ws, r++, row, sheet.Columns);
            if (sheet.Totals is { } totals)
            {
                Write(ws, r, totals, sheet.Columns);
                ws.Range(r, 1, r, sheet.Columns.Count).Style.Font.Bold = true;
                ws.Range(r, 1, r, sheet.Columns.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#F3F4F6");
            }

            ws.SheetView.FreezeRows(head);
            ws.Columns().AdjustToContents(head, Math.Max(head, r));
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void Write(IXLWorksheet ws, int row, object?[] values, IReadOnlyList<ReportColumn> columns)
    {
        for (var c = 0; c < values.Length && c < columns.Count; c++)
        {
            var cell = ws.Cell(row, c + 1);
            switch (values[c])
            {
                case null: break;
                case DateOnly d:
                    cell.Value = d.ToDateTime(TimeOnly.MinValue);
                    cell.Style.DateFormat.Format = "dd/MM/yyyy";
                    break;
                case decimal m:
                    cell.Value = m;
                    cell.Style.NumberFormat.Format = columns[c].Kind == ReportColumnKind.Percent ? "0.00%" : MoneyFormat;
                    break;
                case int i:
                    cell.Value = i;
                    break;
                default:
                    cell.Value = Convert.ToString(values[c], System.Globalization.CultureInfo.InvariantCulture);
                    break;
            }
        }
    }
}
