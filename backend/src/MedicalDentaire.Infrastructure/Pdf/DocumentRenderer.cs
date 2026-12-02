using System.Globalization;
using MedicalDentaire.Application.Documents;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MedicalDentaire.Infrastructure.Pdf;

/// <summary>
/// A4 business document template shared by every printable type: company header, partner block,
/// lines, totals with VAT per rate, amount in words and the Moroccan legal mentions in the footer.
/// </summary>
internal sealed class DocumentRenderer : IDocumentRenderer
{
    private const string Ink = "#1F2937";
    private const string Muted = "#6B7280";
    private const string Rule = "#D1D5DB";
    private const string Shade = "#F3F4F6";

    public byte[] Render(PrintableDocument document, DocumentLanguage language)
    {
        PdfSetup.EnsureInitialised();
        var view = new View(document, new Labels(language));
        return Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginHorizontal(14, Unit.Millimetre);
            page.MarginVertical(12, Unit.Millimetre);
            page.DefaultTextStyle(t => t.FontFamily(PdfSetup.Font).FontSize(8.5f).FontColor(Ink));
            if (language == DocumentLanguage.Ar) page.ContentFromRightToLeft();
            page.Header().Element(view.Header);
            page.Content().PaddingVertical(8).Element(view.Body);
            page.Footer().Element(view.Footer);
        })).GeneratePdf();
    }

    private sealed class View(PrintableDocument doc, Labels l)
    {
        private readonly byte[]? logo = UsableLogo(doc.Logo);
        private bool Priced => doc.Totals is not null;
        private bool Traced => doc.Lines.Any(x => x.LotNumber is not null || x.Serials is { Count: > 0 });

        public void Header(IContainer container) => container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.Spacing(10);
                if (logo is not null) row.ConstantItem(65).MaxHeight(55).Image(logo).FitArea();
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text(doc.Company.TradeName ?? doc.Company.LegalName).FontSize(13).Bold();
                    if (doc.Company.TradeName is not null && doc.Company.TradeName != doc.Company.LegalName) c.Item().Text(doc.Company.LegalName).FontColor(Muted);
                    var address = Join(", ", doc.Company.Address, doc.Company.City);
                    if (address.Length > 0) c.Item().Text(address);
                    var contact = Join("  ·  ", Labelled(l.Get(Key.Phone), doc.Company.Phone), doc.Company.Email, doc.Company.Website);
                    if (contact.Length > 0) c.Item().Text(contact).FontColor(Muted);
                });
                row.ConstantItem(190).Column(c =>
                {
                    c.Item().Background(Shade).Padding(6).Column(t =>
                    {
                        t.Item().Text(l.Title(doc.Type)).FontSize(14).Bold();
                        if (doc.IsDraft) t.Item().Text(l.Get(Key.Draft)).FontSize(8).Bold().FontColor(Colors.Red.Darken2);
                        t.Item().PaddingTop(3).Text(text => Pair(text, l.Get(Key.Number), doc.Number));
                        t.Item().Text(text => Pair(text, l.Get(Key.Date), Format.Date(doc.Date)));
                        foreach (var field in doc.Fields) t.Item().Text(text => Pair(text, l.Field(field.Key), field.Value));
                    });
                });
            });
            col.Item().PaddingTop(8).Row(row =>
            {
                row.RelativeItem();
                row.ConstantItem(250).Border(0.6f).BorderColor(Rule).Padding(6).Column(c =>
                {
                    c.Item().Text(l.Get(Key.Customer)).FontSize(7.5f).FontColor(Muted);
                    c.Item().Text(doc.Partner.Name).FontSize(10).Bold();
                    if (doc.Partner.Address is { Length: > 0 }) c.Item().Text(Iso(doc.Partner.Address));
                    if (doc.Partner.City is { Length: > 0 }) c.Item().Text(Iso(doc.Partner.City));
                    var contact = Join("  ·  ", doc.Partner.Phone, doc.Partner.Email);
                    if (contact.Length > 0) c.Item().Text(contact).FontColor(Muted);
                    var ids = Join("  ·  ", Labelled(l.Get(Key.Ice), doc.Partner.Ice), Labelled(l.Get(Key.If), doc.Partner.IdentifiantFiscal), Labelled(l.Get(Key.Rc), doc.Partner.Rc));
                    if (ids.Length > 0) c.Item().PaddingTop(2).Text(ids).FontSize(7.5f);
                });
            });
        });

        public void Body(IContainer container) => container.Column(col =>
        {
            col.Spacing(10);
            col.Item().Element(Lines);
            if (doc.Totals is { } totals) col.Item().ShowEntire().Element(c => Totals(c, totals));
            else if (doc.Notes is { Length: > 0 }) col.Item().Text(text => Pair(text, l.Get(Key.Notes), doc.Notes));
            if (doc.Type == PrintableType.DeliveryNote) col.Item().PaddingTop(20).Element(Signatures);
        });

        private void Lines(IContainer container) => container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(62);
                c.RelativeColumn(3);
                if (Traced) c.RelativeColumn(1.8f);
                c.ConstantColumn(38);
                if (Priced)
                {
                    c.ConstantColumn(58);
                    c.ConstantColumn(36);
                    c.ConstantColumn(34);
                    c.ConstantColumn(64);
                }
            });

            table.Header(h =>
            {
                HeadCell(h.Cell(), l.Head(Key.Code), false);
                HeadCell(h.Cell(), l.Head(Key.Designation), false);
                if (Traced) HeadCell(h.Cell(), l.Head(Key.LotSerial), false);
                HeadCell(h.Cell(), l.Head(Key.Quantity), true);
                if (!Priced) return;
                HeadCell(h.Cell(), l.Head(Key.UnitPrice), true);
                HeadCell(h.Cell(), l.Head(Key.Discount), true);
                HeadCell(h.Cell(), l.Head(Key.Vat), true);
                HeadCell(h.Cell(), l.Head(Key.LineTotal), true);
            });

            foreach (var line in doc.Lines)
            {
                Cell(table.Cell()).Text(Iso(line.Code)).FontSize(7.5f);
                Cell(table.Cell()).Text(Iso(line.Designation));
                if (Traced) Cell(table.Cell()).Column(c =>
                {
                    if (line.LotNumber is not null)
                    {
                        c.Item().Text(Join("  ·  ", Labelled(l.Get(Key.Lot), line.LotNumber), line.ExpiryDate is { } e ? Labelled(l.Get(Key.Expiry), Format.Month(e)) : null)).FontSize(7.5f);
                    }

                    if (line.Serials is { Count: > 0 }) c.Item().Text(Labelled(l.Get(Key.Serials), string.Join(", ", line.Serials))).FontSize(7.5f);
                });
                Number(table.Cell(), Format.Quantity(line.Quantity));
                if (!Priced) continue;
                Number(table.Cell(), Format.Money(line.UnitPriceHt ?? 0));
                Number(table.Cell(), line.DiscountPercent is > 0 ? Format.Percent(line.DiscountPercent.Value) : "");
                Number(table.Cell(), Format.Percent(line.TaxRate ?? 0));
                Number(table.Cell(), Format.Money(line.TotalHt ?? 0));
            }
        });

        private void Totals(IContainer container, PrintTotals totals) => container.Row(row =>
        {
            row.Spacing(14);
            row.RelativeItem().Column(c =>
            {
                c.Spacing(4);
                foreach (var (prefix, words) in l.AmountInWords(doc.Type, totals.TotalTtc))
                {
                    c.Item().Text(text =>
                    {
                        text.Span(prefix + " ").FontColor(Muted);
                        text.Span(words).Bold();
                    });
                }

                if (doc.PaymentTerms is { Length: > 0 }) c.Item().PaddingTop(4).Text(text => Pair(text, l.Get(Key.PaymentTerms), doc.PaymentTerms));
                if (doc.Notes is { Length: > 0 }) c.Item().Text(text => Pair(text, l.Get(Key.Notes), doc.Notes));
            });
            row.ConstantItem(215).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn();
                    c.ConstantColumn(80);
                });
                TotalRow(table, $"{l.Get(Key.TotalHt)} ({doc.Company.Currency})", totals.TotalHt, false);
                foreach (var tax in totals.Taxes)
                {
                    TotalRow(table, $"{l.Get(Key.VatAmount)} {Format.Percent(tax.Rate)} ({l.Get(Key.Base)} {Format.Money(tax.Base)})", tax.Tax, false);
                }

                TotalRow(table, $"{l.Get(Key.TotalTtc)} ({doc.Company.Currency})", totals.TotalTtc, true);
            });
        });

        private static void TotalRow(TableDescriptor table, string label, decimal amount, bool strong)
        {
            var labelCell = table.Cell().BorderBottom(0.5f).BorderColor(Rule).Background(strong ? Shade : Colors.Transparent).Padding(3);
            var amountCell = table.Cell().BorderBottom(0.5f).BorderColor(Rule).Background(strong ? Shade : Colors.Transparent).Padding(3);

            var text = labelCell.Text(label).FontSize(strong ? 9.5f : 8);
            if (strong) text.Bold();
            var value = amountCell.Text(Format.Money(amount)).AlignEnd().FontSize(strong ? 9.5f : 8);
            if (strong) value.Bold();
        }

        private void Signatures(IContainer container) => container.Row(row =>
        {
            row.Spacing(30);
            foreach (var key in new[] { Key.ShipperSignature, Key.CustomerSignature })
            {
                row.RelativeItem().Height(60).Border(0.6f).BorderColor(Rule).Padding(5).Text(l.Get(key)).FontSize(7.5f).FontColor(Muted);
            }
        });

        public void Footer(IContainer container) => container.Column(col =>
        {
            var c = doc.Company;
            col.Item().LineHorizontal(0.6f).LineColor(Rule);
            col.Item().PaddingTop(3).AlignCenter().Text(Join("  ·  ", c.LegalName, Join(", ", c.Address, c.City), Labelled(l.Get(Key.Phone), c.Phone), c.Email))
                .FontSize(7).FontColor(Muted);
            col.Item().AlignCenter().Text(Join("  ·  ", Labelled(l.Get(Key.Rc), c.Rc), Labelled(l.Get(Key.If), c.IdentifiantFiscal), Labelled(l.Get(Key.Ice), c.Ice),
                Labelled(l.Get(Key.Patente), c.Patente), Labelled(l.Get(Key.Cnss), c.Cnss))).FontSize(7).FontColor(Muted);
            var bank = Join("  ·  ", Labelled(l.Get(Key.Bank), c.BankName), Labelled(l.Get(Key.Rib), c.Rib));
            if (bank.Length > 0) col.Item().AlignCenter().Text(bank).FontSize(7).FontColor(Muted);
            col.Item().AlignCenter().Text(text =>
            {
                text.DefaultTextStyle(s => s.FontSize(7).FontColor(Muted));
                text.Span(l.Get(Key.Page) + " ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        });

        private static void HeadCell(IContainer cell, string text, bool number)
        {
            var t = cell.Background(Shade).BorderBottom(0.8f).BorderColor(Rule).PaddingVertical(4).PaddingHorizontal(3).Text(text).FontSize(7.5f).Bold();
            if (number) t.AlignEnd();
        }

        private static IContainer Cell(IContainer cell) => cell.BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(3).PaddingHorizontal(3);

        private static void Number(IContainer cell, string value) => Cell(cell).Text(value).AlignEnd();

        private static void Pair(TextDescriptor text, string label, string value)
        {
            text.Span(label + " : ").FontColor(Muted);
            text.Span(Iso(value)).Bold();
        }

        private static byte[]? UsableLogo(byte[]? bytes)
        {
            if (bytes is null) return null;
            try
            {
                _ = Image.FromBinaryData(bytes);
                return bytes;
            }
            catch (Exception)
            {
                // A corrupt upload must not prevent printing the document.
                return null;
            }
        }
    }

    private static string? Labelled(string label, string? value) => string.IsNullOrWhiteSpace(value) ? null : $"{label} : {Iso(value)}";

    private static string Join(string separator, params string?[] parts)
    {
        var joined = string.Join(separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => Iso(p!)));
        return joined.Length == 0 ? "" : Iso(joined);
    }

    /// <summary>
    /// Wraps data in a bidi isolate so a Latin value keeps its own order inside an Arabic line
    /// ("+212 522 00 00 00", "30 jours", "12, Rue ..." would otherwise be reordered right to left).
    /// Values without Arabic letters get an explicit left-to-right isolate: digits carry no strong
    /// direction, so a first-strong isolate would fall back to the surrounding Arabic direction.
    /// </summary>
    private static string Iso(string value) =>
        value.Any(c => c is >= '\u0600' and <= '\u06FF') ? $"\u2068{value}\u2069" : $"\u2066{value}\u2069";

    /// <summary>fr-MA style numbers with Western digits: "1 234,50". The group separator is a no-break space so bidi keeps numbers whole in RTL.</summary>
    private static class Format
    {
        private static readonly NumberFormatInfo Numbers = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "\u00A0", NegativeSign = "-" };

        public static string Money(decimal value) => value.ToString("#,##0.00", Numbers);

        public static string Quantity(decimal value) => value.ToString("#,##0.###", Numbers);

        public static string Percent(decimal value) => value.ToString("0.##", Numbers) + "\u00A0%";

        public static string Date(DateOnly value) => value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        public static string Month(DateOnly value) => value.ToString("MM/yyyy", CultureInfo.InvariantCulture);
    }

    private enum Key
    {
        Number, Date, Draft, Customer, Phone, Ice, If, Rc, Patente, Cnss, Bank, Rib, Page, Notes, PaymentTerms,
        Code, Designation, LotSerial, Lot, Expiry, Serials, Quantity, UnitPrice, Discount, Vat, LineTotal,
        TotalHt, VatAmount, Base, TotalTtc, ShipperSignature, CustomerSignature,
    }

    /// <summary>Printed labels. They live with the template (not in the UI message files) because the PDF is produced server-side.</summary>
    private sealed class Labels(DocumentLanguage language)
    {
        private static readonly Dictionary<Key, (string Fr, string Ar)> Texts = new()
        {
            [Key.Number] = ("N°", "الرقم"),
            [Key.Date] = ("Date", "التاريخ"),
            [Key.Draft] = ("BROUILLON", "مسودة"),
            [Key.Customer] = ("Client", "الزبون"),
            [Key.Phone] = ("Tél", "الهاتف"),
            [Key.Ice] = ("ICE", "ICE"),
            [Key.If] = ("IF", "IF"),
            [Key.Rc] = ("RC", "RC"),
            [Key.Patente] = ("Patente", "الضريبة المهنية"),
            [Key.Cnss] = ("CNSS", "CNSS"),
            [Key.Bank] = ("Banque", "البنك"),
            [Key.Rib] = ("RIB", "رقم الحساب البنكي"),
            [Key.Page] = ("Page", "صفحة"),
            [Key.Notes] = ("Notes", "ملاحظات"),
            [Key.PaymentTerms] = ("Conditions de paiement", "شروط الأداء"),
            [Key.Code] = ("Code", "الرمز"),
            [Key.Designation] = ("Désignation", "البيان"),
            [Key.LotSerial] = ("Lot / N° de série", "الحصة / الرقم التسلسلي"),
            [Key.Lot] = ("Lot", "الحصة"),
            [Key.Expiry] = ("Exp.", "الصلاحية"),
            [Key.Serials] = ("N° série", "الأرقام التسلسلية"),
            [Key.Quantity] = ("Qté", "الكمية"),
            [Key.UnitPrice] = ("PU HT", "ث.و دون رسوم"),
            [Key.Discount] = ("Remise", "الخصم"),
            [Key.Vat] = ("TVA", "ض.ق.م"),
            [Key.LineTotal] = ("Total HT", "المجموع دون رسوم"),
            [Key.TotalHt] = ("Total HT", "المجموع دون احتساب الرسوم"),
            [Key.VatAmount] = ("TVA", "ض.ق.م"),
            [Key.Base] = ("base", "الأساس"),
            [Key.TotalTtc] = ("Total TTC", "المجموع مع احتساب الرسوم"),
            [Key.ShipperSignature] = ("Cachet et signature de l'expéditeur", "خاتم وتوقيع المرسل"),
            [Key.CustomerSignature] = ("Reçu par (nom, date, signature)", "تسلمه (الاسم، التاريخ، التوقيع)"),
        };

        private static readonly Dictionary<PrintableType, (string Fr, string Ar)> Titles = new()
        {
            [PrintableType.Quote] = ("Devis", "عرض أسعار"),
            [PrintableType.SalesOrder] = ("Bon de commande", "طلبية"),
            [PrintableType.DeliveryNote] = ("Bon de livraison", "سند التسليم"),
            [PrintableType.Invoice] = ("Facture", "فاتورة"),
            [PrintableType.CreditNote] = ("Avoir", "إشعار دائن"),
        };

        private static readonly Dictionary<DocumentFieldKey, (string Fr, string Ar)> Fields = new()
        {
            [DocumentFieldKey.ValidUntil] = ("Valable jusqu'au", "صالح إلى غاية"),
            [DocumentFieldKey.DueDate] = ("Échéance", "تاريخ الاستحقاق"),
            [DocumentFieldKey.DeliveryDate] = ("Date de livraison", "تاريخ التسليم"),
            [DocumentFieldKey.OrderNumber] = ("Commande", "الطلبية"),
            [DocumentFieldKey.InvoiceNumber] = ("Facture d'origine", "الفاتورة الأصلية"),
            [DocumentFieldKey.CustomerReference] = ("Réf. client", "مرجع الزبون"),
            [DocumentFieldKey.Reason] = ("Motif", "السبب"),
        };

        private static readonly Dictionary<PrintableType, (string Fr, string Ar)> InWords = new()
        {
            [PrintableType.Quote] = ("Arrêté le présent devis à la somme de :", "حُصر عرض الأسعار هذا في مبلغ:"),
            [PrintableType.SalesOrder] = ("Arrêtée la présente commande à la somme de :", "حُصرت هذه الطلبية في مبلغ:"),
            [PrintableType.Invoice] = ("Arrêtée la présente facture à la somme de :", "حُصرت هذه الفاتورة في مبلغ:"),
            [PrintableType.CreditNote] = ("Arrêté le présent avoir à la somme de :", "حُصر هذا الإشعار الدائن في مبلغ:"),
        };

        public string Get(Key key) => Pick(Texts[key], " / ");

        /// <summary>Table headers stack both languages instead of widening the columns.</summary>
        public string Head(Key key) => Pick(Texts[key], "\n");

        public string Title(PrintableType type) => Pick(Titles[type], " / ");

        public string Field(DocumentFieldKey key) => Pick(Fields[key], " / ");

        public IEnumerable<(string Prefix, string Words)> AmountInWords(PrintableType type, decimal amount)
        {
            var prefix = InWords.GetValueOrDefault(type, InWords[PrintableType.Invoice]);
            if (language != DocumentLanguage.Ar) yield return (prefix.Fr, Capitalise(Application.Documents.AmountInWords.French(amount)));
            if (language != DocumentLanguage.Fr) yield return (prefix.Ar, Application.Documents.AmountInWords.Arabic(amount));
        }

        private string Pick((string Fr, string Ar) text, string separator) => language switch
        {
            DocumentLanguage.Fr => text.Fr,
            DocumentLanguage.Ar => text.Ar,
            _ => text.Fr == text.Ar ? text.Fr : $"{text.Fr}{separator}{text.Ar}",
        };

        private static string Capitalise(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    }
}
