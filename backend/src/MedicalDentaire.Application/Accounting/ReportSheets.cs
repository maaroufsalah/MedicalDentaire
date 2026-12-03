using System.Globalization;
using System.Text;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Domain.Payments;

namespace MedicalDentaire.Application.Accounting;

public enum ReportColumnKind { Text, Date, Money, Integer, Percent }

public sealed record ReportColumn(string Header, ReportColumnKind Kind = ReportColumnKind.Text);

/// <summary>One worksheet of an accounting export: title lines, typed columns, rows and an optional totals row.</summary>
public sealed record ReportSheet(string Name, string Title, IReadOnlyList<string> Subtitle, IReadOnlyList<ReportColumn> Columns, IReadOnlyList<object?[]> Rows, object?[]? Totals = null);

/// <summary>Writes report sheets as an Excel workbook (numbers stay numeric, dates are dates).</summary>
public interface IReportSpreadsheet
{
    byte[] Write(IReadOnlyList<ReportSheet> sheets);
}

public static class ReportFormat
{
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string Method(PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => "Espèces",
        PaymentMethod.Card => "Carte bancaire",
        PaymentMethod.Cheque => "Chèque",
        PaymentMethod.Transfer => "Virement",
        _ => "Contre remboursement",
    };

    /// <summary>
    /// CSV for accounting software: semicolon separator, dot decimals, ISO dates, UTF-8 with BOM (opens correctly in Excel FR).
    /// </summary>
    public static byte[] Csv(ReportSheet sheet)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', sheet.Columns.Select(c => Escape(c.Header))));
        foreach (var row in sheet.Rows) sb.AppendLine(string.Join(';', row.Select(Cell)));
        var preamble = Encoding.UTF8.GetPreamble();
        return [.. preamble, .. Encoding.UTF8.GetBytes(sb.ToString())];

        static string Cell(object? v) => v switch
        {
            null => "",
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            decimal m => m.ToString("0.00", CultureInfo.InvariantCulture),
            int i => i.ToString(CultureInfo.InvariantCulture),
            _ => Escape(Convert.ToString(v, CultureInfo.InvariantCulture) ?? ""),
        };
    }

    private static string Escape(string s) =>
        s.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : s;

    /// <summary>In-memory paging of a computed report (reports aggregate before they can be paged).</summary>
    public static PagedResult<T> Page<T>(IReadOnlyList<T> rows, PageRequest page) =>
        new(rows.Skip((page.SafePage - 1) * page.SafePageSize).Take(page.SafePageSize).ToList(), rows.Count, page.SafePage, page.SafePageSize);

    /// <summary>Case-insensitive free-text filter of a computed report.</summary>
    public static bool Matches(PageRequest page, params string?[] values) =>
        string.IsNullOrWhiteSpace(page.Q) || values.Any(v => v is not null && v.Contains(page.Q.Trim(), StringComparison.OrdinalIgnoreCase));
}

/// <summary>A date range for the accounting reports (month, quarter or free dates), validated once.</summary>
public static class Periods
{
    public static void Ensure(DateOnly from, DateOnly to)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366 * 2)
        {
            throw new Domain.DomainException(ValidationCodes.PeriodRange, "The period must end after it starts and span two years at most.");
        }
    }

    public static (DateOnly From, DateOnly To) Month(int year, int month)
    {
        if (month is < 1 or > 12 || year is < 2000 or > 2100) throw new Domain.DomainException(ValidationCodes.PeriodRange, "Invalid month.");
        var from = new DateOnly(year, month, 1);
        return (from, from.AddMonths(1).AddDays(-1));
    }

    public static (DateOnly From, DateOnly To) Quarter(int year, int quarter)
    {
        if (quarter is < 1 or > 4 || year is < 2000 or > 2100) throw new Domain.DomainException(ValidationCodes.PeriodRange, "Invalid quarter.");
        var from = new DateOnly(year, ((quarter - 1) * 3) + 1, 1);
        return (from, from.AddMonths(3).AddDays(-1));
    }
}
