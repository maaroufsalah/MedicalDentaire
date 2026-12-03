using System.Globalization;
using System.Net;
using System.Text;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Mail;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Mail;

/// <summary>
/// Built-in e-mail templates (French and Arabic) and their placeholders. A tenant overrides any of them in
/// Paramètres → E-mail; a key nobody edited keeps its default. Placeholders keep their French names in every language.
/// </summary>
public static class MailTemplateCatalog
{
    public const string DunningPrefix = "Dunning.";

    public static string DocumentKey(MailDocumentType type) => type.ToString();

    public static string DunningKey(int level) => DunningPrefix + level.ToString(CultureInfo.InvariantCulture);

    public static readonly IReadOnlyList<string> DocumentPlaceholders = ["client", "numero", "date", "montant", "echeance", "reste", "societe"];

    public static readonly IReadOnlyList<string> DunningPlaceholders = ["client", "niveau", "factures", "total", "numero", "echeance", "jours", "societe"];

    /// <summary>Every editable key: the documents, then one key per configured reminder level.</summary>
    public static IReadOnlyList<string> Keys(int dunningLevels) =>
        [.. Enum.GetValues<MailDocumentType>().Select(DocumentKey), .. Enumerable.Range(1, dunningLevels).Select(DunningKey)];

    public static (string Subject, string Body) Default(string key, MailLanguage language)
    {
        if (key.StartsWith(DunningPrefix, StringComparison.Ordinal))
        {
            var level = int.TryParse(key[DunningPrefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var l) ? l : 1;
            return language == MailLanguage.Ar ? DunningAr(level) : DunningFr(level);
        }

        var type = Enum.Parse<MailDocumentType>(key);
        return language == MailLanguage.Ar ? DocumentAr(type) : DocumentFr(type);
    }

    private static (string, string) DocumentFr(MailDocumentType type) => type switch
    {
        MailDocumentType.Quote => ("Devis {numero} — {societe}",
            "Bonjour {client},\n\nVeuillez trouver ci-joint notre devis {numero} du {date}, d'un montant de {montant} TTC.\n\nNous restons à votre disposition pour toute question.\n\nCordialement,\n{societe}"),
        MailDocumentType.Invoice => ("Facture {numero} — {societe}",
            "Bonjour {client},\n\nVeuillez trouver ci-joint notre facture {numero} du {date}, d'un montant de {montant} TTC, à régler au plus tard le {echeance}.\n\nNous vous remercions de votre confiance.\n\nCordialement,\n{societe}"),
        MailDocumentType.CreditNote => ("Avoir {numero} — {societe}",
            "Bonjour {client},\n\nVeuillez trouver ci-joint notre avoir {numero} du {date}, d'un montant de {montant} TTC.\n\nCordialement,\n{societe}"),
        MailDocumentType.CustomerStatement => ("Relevé de compte — {societe}",
            "Bonjour {client},\n\nVeuillez trouver ci-joint votre relevé de compte au {date}. Solde à ce jour : {montant}.\n\nNous restons à votre disposition pour tout rapprochement.\n\nCordialement,\n{societe}"),
        _ => ("Bon de commande {numero} — {societe}",
            "Bonjour,\n\nVeuillez trouver ci-joint notre bon de commande {numero} du {date}, d'un montant de {montant} TTC.\nMerci de nous confirmer la date de livraison.\n\nCordialement,\n{societe}"),
    };

    private static (string, string) DocumentAr(MailDocumentType type) => type switch
    {
        MailDocumentType.Quote => ("عرض أسعار {numero} — {societe}",
            "السلام عليكم {client}،\n\nتجدون رفقته عرض الأسعار رقم {numero} بتاريخ {date}، بمبلغ {montant} شامل للضريبة.\n\nنبقى رهن إشارتكم لأي استفسار.\n\nمع خالص التحيات،\n{societe}"),
        MailDocumentType.Invoice => ("فاتورة {numero} — {societe}",
            "السلام عليكم {client}،\n\nتجدون رفقته الفاتورة رقم {numero} بتاريخ {date}، بمبلغ {montant} شامل للضريبة، تستحق الأداء في أجل أقصاه {echeance}.\n\nنشكركم على ثقتكم.\n\nمع خالص التحيات،\n{societe}"),
        MailDocumentType.CreditNote => ("إشعار دائن {numero} — {societe}",
            "السلام عليكم {client}،\n\nتجدون رفقته الإشعار الدائن رقم {numero} بتاريخ {date}، بمبلغ {montant} شامل للضريبة.\n\nمع خالص التحيات،\n{societe}"),
        MailDocumentType.CustomerStatement => ("كشف الحساب — {societe}",
            "السلام عليكم {client}،\n\nتجدون رفقته كشف حسابكم بتاريخ {date}. الرصيد إلى حدود اليوم: {montant}.\n\nنبقى رهن إشارتكم لأي مطابقة.\n\nمع خالص التحيات،\n{societe}"),
        _ => ("طلب شراء {numero} — {societe}",
            "السلام عليكم،\n\nتجدون رفقته طلب الشراء رقم {numero} بتاريخ {date}، بمبلغ {montant} شامل للضريبة.\nنرجو تأكيد تاريخ التسليم.\n\nمع خالص التحيات،\n{societe}"),
    };

    private static (string, string) DunningFr(int level) => level switch
    {
        1 => ("Première relance : factures échues — {societe}",
            "Bonjour {client},\n\nSauf erreur de notre part, les factures suivantes restent impayées à ce jour :\n\n{factures}\n\nTotal restant dû : {total}.\n\nNous vous remercions de bien vouloir procéder à leur règlement dans les meilleurs délais. Si votre paiement a été effectué entre-temps, merci de ne pas tenir compte de ce message.\n\nCordialement,\n{societe}"),
        2 => ("Deuxième relance : factures impayées — {societe}",
            "Bonjour {client},\n\nMalgré notre première relance, les factures suivantes restent impayées :\n\n{factures}\n\nTotal restant dû : {total}.\n\nNous vous prions de régulariser cette situation sous 8 jours. Pour toute difficulté, n'hésitez pas à nous contacter.\n\nCordialement,\n{societe}"),
        _ => ("Dernière relance avant mise en demeure — {societe}",
            "Bonjour {client},\n\nNos précédentes relances sont restées sans réponse. Les factures suivantes sont toujours impayées :\n\n{factures}\n\nTotal restant dû : {total}.\n\nSans règlement de votre part sous 8 jours, nous serons contraints de suspendre vos livraisons et d'engager une procédure de recouvrement.\n\nCordialement,\n{societe}"),
    };

    private static (string, string) DunningAr(int level) => level switch
    {
        1 => ("تذكير: فواتير حل أجلها — {societe}",
            "السلام عليكم {client}،\n\nما لم نكن مخطئين، لا تزال الفواتير التالية غير مؤداة إلى حدود اليوم:\n\n{factures}\n\nالمبلغ الإجمالي المتبقي: {total}.\n\nنرجو منكم التفضل بتسويتها في أقرب الآجال. إذا تم الأداء في الأثناء، يرجى عدم اعتبار هذه الرسالة.\n\nمع خالص التحيات،\n{societe}"),
        2 => ("تذكير ثان: فواتير غير مؤداة — {societe}",
            "السلام عليكم {client}،\n\nرغم تذكيرنا السابق، لا تزال الفواتير التالية غير مؤداة:\n\n{factures}\n\nالمبلغ الإجمالي المتبقي: {total}.\n\nنرجو تسوية هذه الوضعية داخل أجل 8 أيام. لا تترددوا في الاتصال بنا في حال وجود أي صعوبة.\n\nمع خالص التحيات،\n{societe}"),
        _ => ("تذكير أخير قبل الإنذار — {societe}",
            "السلام عليكم {client}،\n\nلم نتوصل بأي رد على تذكيراتنا السابقة. لا تزال الفواتير التالية غير مؤداة:\n\n{factures}\n\nالمبلغ الإجمالي المتبقي: {total}.\n\nفي غياب الأداء داخل أجل 8 أيام، سنضطر إلى تعليق عمليات التسليم واتخاذ إجراءات التحصيل.\n\nمع خالص التحيات،\n{societe}"),
    };

    /// <summary>The tenant's template of a key and language, or the default.</summary>
    public static async Task<(string Subject, string Body)> LoadAsync(IAppDbContext db, string key, MailLanguage language, CancellationToken ct)
    {
        var stored = await db.MailTemplates.AsNoTracking().FirstOrDefaultAsync(t => t.Key == key && t.Language == language, ct);
        return stored is null ? Default(key, language) : (stored.Subject, stored.Body);
    }
}

/// <summary>Placeholder substitution and value formatting shared by documents and reminders.</summary>
public static class MailText
{
    /// <summary>Replaces each {name} by its value; unknown placeholders are left as typed.</summary>
    public static string Render(string template, IReadOnlyDictionary<string, string> values)
    {
        var sb = new StringBuilder(template.Length + 64);
        var i = 0;
        while (i < template.Length)
        {
            var open = template.IndexOf('{', i);
            if (open < 0) { sb.Append(template, i, template.Length - i); break; }
            var close = template.IndexOf('}', open + 1);
            if (close < 0) { sb.Append(template, i, template.Length - i); break; }
            sb.Append(template, i, open - i);
            var name = template[(open + 1)..close];
            if (values.TryGetValue(name, out var value)) sb.Append(value);
            else sb.Append(template, open, close - open + 1);
            i = close + 1;
        }

        return sb.ToString();
    }

    /// <summary>"1 234,50 MAD": French grouping with Western digits in both languages (same as the documents).</summary>
    public static string Money(decimal amount, string currency)
    {
        var nfi = (NumberFormatInfo)CultureInfo.GetCultureInfo("fr-FR").NumberFormat.Clone();
        nfi.NumberGroupSeparator = " ";
        return amount.ToString("N2", nfi) + " " + currency;
    }

    public static string Date(DateOnly? date) => date?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "—";

    /// <summary>HTML version of a plain-text body: escaped, line breaks kept, right-to-left for Arabic.</summary>
    public static string Html(string text, MailLanguage language)
    {
        var body = WebUtility.HtmlEncode(text).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "<br>\n", StringComparison.Ordinal);
        var dir = language == MailLanguage.Ar ? "rtl" : "ltr";
        return $"<!DOCTYPE html><html><body><div dir=\"{dir}\" style=\"font-family:Arial,Helvetica,sans-serif;font-size:14px;line-height:1.5\">{body}</div></body></html>";
    }

    /// <summary>Splits "a@x.ma; b@y.ma, c@z.ma" into trimmed distinct addresses.</summary>
    public static IReadOnlyList<string> Split(string? addresses) => string.IsNullOrWhiteSpace(addresses)
        ? []
        : addresses.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static bool IsValidAddress(string address)
    {
        if (address.Length is < 3 or > 200 || address.Any(char.IsWhiteSpace)) return false;
        var at = address.IndexOf('@');
        return at > 0 && at == address.LastIndexOf('@') && address.IndexOf('.', at) > at + 1 && !address.EndsWith('.');
    }
}
