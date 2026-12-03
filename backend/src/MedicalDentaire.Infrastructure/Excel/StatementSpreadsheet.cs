using ClosedXML.Excel;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Domain.Payments;

namespace MedicalDentaire.Infrastructure.Excel;

/// <summary>Account statement workbook: numbers stay numeric so the accountant can sum and filter them.</summary>
internal sealed class StatementSpreadsheet : IStatementSpreadsheet
{
    private const string MoneyFormat = "#,##0.00";

    public byte[] Write(PartnerStatement s, DocumentLanguage language)
    {
        string T(string fr, string ar) => language == DocumentLanguage.Ar ? ar : fr;

        using var workbook = new XLWorkbook();
        var ws = workbook.AddWorksheet(T("Relevé", "كشف الحساب"));
        if (language == DocumentLanguage.Ar) ws.RightToLeft = true;

        ws.Cell(1, 1).Value = s.Kind == PartnerKind.Customer ? T("Relevé de compte client", "كشف حساب الزبون") : T("Relevé de compte fournisseur", "كشف حساب المورد");
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = $"{s.PartnerCode} — {s.PartnerName}";
        ws.Cell(3, 1).Value = T("Période", "الفترة");
        ws.Cell(3, 2).Value = s.From.ToDateTime(TimeOnly.MinValue);
        ws.Cell(3, 3).Value = s.To.ToDateTime(TimeOnly.MinValue);
        ws.Range(3, 2, 3, 3).Style.DateFormat.Format = "dd/MM/yyyy";

        string[] headers =
        [
            T("Date", "التاريخ"), T("Opération", "العملية"), T("N°", "الرقم"), T("Référence", "المرجع"),
            T("Débit", "مدين"), T("Crédit", "دائن"), T("Solde", "الرصيد"),
        ];
        const int head = 5;
        for (var i = 0; i < headers.Length; i++) ws.Cell(head, i + 1).Value = headers[i];
        var headerRow = ws.Range(head, 1, head, headers.Length);
        headerRow.Style.Font.Bold = true;
        headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#E7F6F0");

        var r = head + 1;
        Summary(ws, r++, T("Solde initial", "الرصيد الافتتاحي"), null, null, s.OpeningBalance);
        foreach (var e in s.Entries)
        {
            ws.Cell(r, 1).Value = e.Date.ToDateTime(TimeOnly.MinValue);
            ws.Cell(r, 2).Value = Kind(e.Kind, language);
            ws.Cell(r, 3).Value = e.Number;
            ws.Cell(r, 4).Value = string.Join(" · ", new[] { e.Method is { } m ? Method(m, language) : null, e.Reference }.Where(x => !string.IsNullOrWhiteSpace(x)));
            if (e.Debit != 0) ws.Cell(r, 5).Value = e.Debit;
            if (e.Credit != 0) ws.Cell(r, 6).Value = e.Credit;
            ws.Cell(r, 7).Value = e.Balance;
            r++;
        }

        Summary(ws, r++, T("Totaux de la période", "مجاميع الفترة"), s.TotalDebit, s.TotalCredit, s.ClosingBalance);
        Summary(ws, r, T("Solde final", "الرصيد النهائي"), null, null, s.ClosingBalance);

        ws.Column(1).Style.DateFormat.Format = "dd/MM/yyyy";
        ws.Range(head + 1, 5, r, 7).Style.NumberFormat.Format = MoneyFormat;
        ws.SheetView.FreezeRows(head);
        ws.Columns().AdjustToContents(head, r);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void Summary(IXLWorksheet ws, int row, string label, decimal? debit, decimal? credit, decimal balance)
    {
        ws.Cell(row, 1).Value = label;
        if (debit is { } d) ws.Cell(row, 5).Value = d;
        if (credit is { } c) ws.Cell(row, 6).Value = c;
        ws.Cell(row, 7).Value = balance;
        ws.Range(row, 1, row, 7).Style.Font.Bold = true;
        ws.Range(row, 1, row, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#F3F4F6");
    }

    private static string Kind(StatementEntryKind kind, DocumentLanguage language)
    {
        var (fr, ar) = kind switch
        {
            StatementEntryKind.Invoice => ("Facture", "فاتورة"),
            StatementEntryKind.CreditNote => ("Avoir", "إشعار دائن"),
            StatementEntryKind.Payment => ("Règlement", "أداء"),
            StatementEntryKind.PaymentCancellation => ("Annulation de règlement", "إلغاء أداء"),
            StatementEntryKind.SupplierCreditNote => ("Avoir fournisseur", "إشعار دائن من المورد"),
            StatementEntryKind.Refund => ("Remboursement", "استرداد"),
            StatementEntryKind.RefundCancellation => ("Annulation de remboursement", "إلغاء استرداد"),
            _ => ("Facture fournisseur", "فاتورة المورد"),
        };
        return language == DocumentLanguage.Ar ? ar : fr;
    }

    private static string Method(PaymentMethod method, DocumentLanguage language)
    {
        var (fr, ar) = method switch
        {
            PaymentMethod.Cash => ("Espèces", "نقدا"),
            PaymentMethod.Card => ("Carte bancaire", "بطاقة بنكية"),
            PaymentMethod.Cheque => ("Chèque", "شيك"),
            PaymentMethod.Transfer => ("Virement", "تحويل بنكي"),
            _ => ("Contre-remboursement", "الدفع عند التسليم"),
        };
        return language == DocumentLanguage.Ar ? ar : fr;
    }
}
