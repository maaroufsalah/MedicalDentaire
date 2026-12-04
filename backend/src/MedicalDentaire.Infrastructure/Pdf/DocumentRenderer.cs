using System.Globalization;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MedicalDentaire.Infrastructure.Pdf;

/// <summary>
/// A4 business document template shared by every printable type: company header, partner block,
/// lines, totals with VAT per rate, amount in words and the Moroccan legal mentions in the footer
/// (repeated on every page). The POS ticket is a separate 80 mm continuous layout in the same class
/// so both share the labels and number formats.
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
            if (UsableLogo(document.Watermark) is { } mark)
            {
                // A white veil over the symbol: QuestPDF draws images opaque, the veil fades it to a light watermark.
                page.Background().AlignCenter().AlignMiddle().Width(90, Unit.Millimetre).Height(90, Unit.Millimetre).Layers(layers =>
                {
                    layers.PrimaryLayer().Image(mark).FitArea();
                    layers.Layer().Background("#F0FFFFFF");
                });
            }

            page.Header().Element(view.Header);
            page.Content().PaddingVertical(8).Element(view.Body);
            page.Footer().Element(view.Footer);
        })).GeneratePdf();
    }

    /// <summary>
    /// 80 mm thermal receipt: continuous page (the height follows the content), 72 mm printable width,
    /// black only. Same labels, bidi isolation and number formats as the A4 documents.
    /// </summary>
    public byte[] RenderTicket(PosTicket t, DocumentLanguage language)
    {
        PdfSetup.EnsureInitialised();
        var l = new Labels(language);
        var logo = UsableLogo(t.Logo);
        var c = t.Company;
        // 58 mm rolls print about 48 mm: narrower margins, the same layout.
        var narrow = t.Width == TicketWidth.Mm58;
        return Document.Create(container => container.Page(page =>
        {
            page.ContinuousSize(narrow ? 58 : 80, Unit.Millimetre);
            page.MarginHorizontal(narrow ? 2.5f : 4, Unit.Millimetre);
            page.MarginVertical(5, Unit.Millimetre);
            page.DefaultTextStyle(x => x.FontFamily(PdfSetup.Font).FontSize(8).FontColor(Colors.Black));
            if (language == DocumentLanguage.Ar) page.ContentFromRightToLeft();
            page.Content().Column(col =>
            {
                col.Spacing(2);
                if (logo is not null) col.Item().AlignCenter().Height(16, Unit.Millimetre).Image(logo).FitArea();
                col.Item().AlignCenter().Text(Iso(c.TradeName ?? c.LegalName)).FontSize(11).Bold();
                if (c.TradeName is not null && c.TradeName != c.LegalName) col.Item().AlignCenter().Text(Iso(c.LegalName));
                var address = Join(", ", c.Address, c.City);
                if (address.Length > 0) col.Item().AlignCenter().Text(address).FontSize(7.5f);
                if (Labelled(l.Get(Key.Phone), c.Phone) is { } phone) col.Item().AlignCenter().Text(phone).FontSize(7.5f);
                if (Labelled(l.Get(Key.Ice), c.Ice) is { } ice) col.Item().AlignCenter().Text(ice).FontSize(7.5f).Bold();

                Dashes(col);
                col.Item().AlignCenter().Text(l.Title(t.Kind == InvoiceKind.Invoice ? PrintableType.Invoice : PrintableType.PosTicket)).FontSize(10).Bold();
                Line(col, l.Get(Key.Number), Iso(t.Number));
                if (t.TicketReference is { Length: > 0 }) Line(col, l.Field(DocumentFieldKey.TicketNumber), Iso(t.TicketReference));
                Line(col, l.Get(Key.Date), Iso(t.At.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)));
                if (t.Cashier is { Length: > 0 }) Line(col, l.Get(Key.Cashier), Iso(t.Cashier));
                if (t.Register is { Length: > 0 }) Line(col, l.Get(Key.Register), Iso(t.Register));
                if (t.Customer is { Length: > 0 }) Line(col, l.Get(Key.Customer), Iso(t.Customer));
                if (t.CustomerIce is { Length: > 0 }) Line(col, l.Get(Key.Ice), Iso(t.CustomerIce));

                Dashes(col);
                foreach (var line in t.Lines)
                {
                    col.Item().Text(Iso(line.Designation)).SemiBold();
                    var detail = $"{Format.Quantity(line.Quantity)} × {Format.Money(line.UnitPriceTtc)}";
                    if (line.DiscountPercent > 0) detail += $"  (-{Format.Percent(line.DiscountPercent)})";
                    Line(col, Iso(detail), Format.Money(line.TotalTtc), muted: true);
                    if (line.Serials.Count > 0) col.Item().Text(Labelled(l.Get(Key.Serials), string.Join(", ", line.Serials))).FontSize(7);
                }

                Dashes(col);
                Line(col, l.Get(Key.TotalHt), Format.Money(t.Totals.TotalHt));
                foreach (var tax in t.Totals.Taxes) Line(col, $"{l.Get(Key.VatAmount)} {Format.Percent(tax.Rate)}", Format.Money(tax.Tax));
                col.Item().PaddingTop(2).Row(row =>
                {
                    row.RelativeItem().Text($"{l.Get(Key.TotalTtc)} ({c.Currency})").FontSize(10.5f).Bold();
                    row.AutoItem().Text(Format.Money(t.Totals.TotalTtc)).FontSize(10.5f).Bold();
                });

                Dashes(col);
                foreach (var p in t.Payments) Line(col, l.Method(p.Method), Format.Money(p.Amount));
                if (t.StampDuty > 0)
                {
                    var duty = $"{l.Get(Key.StampDuty)} ({Format.Percent(t.StampDutyRate)})";
                    Line(col, t.StampDutyChargedToCustomer ? duty : $"{duty} — {l.Get(Key.StampDutyBorne)}", Format.Money(t.StampDuty));
                    if (t.StampDutyChargedToCustomer) Line(col, l.Get(Key.TotalPaid), Format.Money(t.Paid), strong: true);
                }

                Line(col, l.Get(Key.AmountReceived), Format.Money(t.Received));
                Line(col, l.Get(Key.Change), Format.Money(t.Received - t.Paid), strong: true);

                foreach (var (prefix, words) in l.AmountInWords(PrintableType.PosTicket, t.Totals.TotalTtc))
                {
                    col.Item().PaddingTop(2).Text(text =>
                    {
                        text.DefaultTextStyle(x => x.FontSize(7));
                        text.Span(prefix + " ");
                        text.Span(words).Italic();
                    });
                }

                Dashes(col);
                // The tenant's own footer (POS settings) replaces the generic thanks line.
                if (t.Footer is { Length: > 0 }) col.Item().AlignCenter().Text(Iso(t.Footer)).Bold();
                else col.Item().AlignCenter().Text(l.Get(Key.Thanks)).Bold();
                col.Item().PaddingTop(3).AlignCenter().Text(Join("  ·  ", c.LegalName, Capital(l, c))).FontSize(6.5f);
                var ids = LegalIds(l, c);
                if (ids.Length > 0) col.Item().AlignCenter().Text(ids).FontSize(6.5f);
            });
        })).GeneratePdf();
    }

    /// <summary>
    /// Feuille de route: A4 landscape, one row per stop in route order, with the amount to collect and an empty
    /// signature column the customer signs on delivery. Same fonts, labels and number formats as the A4 documents.
    /// </summary>
    public byte[] RenderRouteSheet(RouteSheet sheet, DocumentLanguage language)
    {
        PdfSetup.EnsureInitialised();
        var l = new Labels(language);
        var logo = UsableLogo(sheet.Logo);
        var c = sheet.Company;
        return Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.MarginHorizontal(12, Unit.Millimetre);
            page.MarginVertical(10, Unit.Millimetre);
            page.DefaultTextStyle(t => t.FontFamily(PdfSetup.Font).FontSize(8.5f).FontColor(Ink));
            if (language == DocumentLanguage.Ar) page.ContentFromRightToLeft();
            page.Header().PaddingBottom(6).Row(row =>
            {
                row.Spacing(10);
                if (logo is not null) row.ConstantItem(55).MaxHeight(45).Image(logo).FitArea();
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(Iso(c.TradeName ?? c.LegalName)).FontSize(12).Bold();
                    var contact = Join("  ·  ", Join(", ", c.Address, c.City), Labelled(l.Get(Key.Phone), c.Phone));
                    if (contact.Length > 0) col.Item().Text(contact).FontColor(Muted);
                });
                row.ConstantItem(260).Background(Shade).Padding(6).Column(col =>
                {
                    col.Item().Text(l.Title(PrintableType.RouteSheet)).FontSize(14).Bold();
                    col.Item().Text(text => RoutePair(text, l.Field(DocumentFieldKey.Driver), sheet.DriverName));
                    col.Item().Text(text => RoutePair(text, l.Get(Key.Date), Format.Date(sheet.Date)));
                    col.Item().Text(text => RoutePair(text, l.Get(Key.Stops), sheet.Stops.Count.ToString(CultureInfo.InvariantCulture)));
                    col.Item().Text(text => RoutePair(text, l.Field(DocumentFieldKey.Parcels), sheet.Stops.Sum(s => s.Parcels).ToString(CultureInfo.InvariantCulture)));
                    col.Item().Text(text => RoutePair(text, $"{l.Field(DocumentFieldKey.CashOnDelivery)} ({c.Currency})", Format.Money(sheet.Stops.Sum(s => s.Cod))));
                });
            });
            page.Content().Table(table =>
            {
                table.ColumnsDefinition(cd =>
                {
                    cd.ConstantColumn(22);
                    cd.ConstantColumn(78);
                    cd.RelativeColumn(2.2f);
                    cd.RelativeColumn(3);
                    cd.RelativeColumn(1.6f);
                    cd.ConstantColumn(36);
                    cd.ConstantColumn(62);
                    cd.RelativeColumn(1.8f);
                });
                table.Header(h =>
                {
                    foreach (var (key, number) in new[] { (Key.Order, false), (Key.Shipment, false), (Key.Customer, false), (Key.Address, false), (Key.Phone, false),
                                 (Key.ParcelsShort, true), (Key.ToCollect, true), (Key.Signature, false) })
                    {
                        var t = h.Cell().Background(Shade).BorderBottom(0.8f).BorderColor(Rule).PaddingVertical(4).PaddingHorizontal(3).Text(l.Head(key)).FontSize(7.5f).Bold();
                        if (number) t.AlignEnd();
                    }
                });
                foreach (var stop in sheet.Stops)
                {
                    static IContainer Cell(IContainer cell) => cell.BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(5).PaddingHorizontal(3).MinHeight(34);
                    Cell(table.Cell()).Text(stop.Order.ToString(CultureInfo.InvariantCulture)).Bold();
                    Cell(table.Cell()).Column(col =>
                    {
                        col.Item().Text(Iso(stop.Number)).FontSize(7.5f);
                        if (stop.DeliveryNotes.Length > 0) col.Item().Text(Iso(stop.DeliveryNotes)).FontSize(6.5f).FontColor(Muted);
                    });
                    Cell(table.Cell()).Column(col =>
                    {
                        col.Item().Text(Iso(stop.Customer)).SemiBold();
                        if (stop.Contact is { Length: > 0 }) col.Item().Text(Iso(stop.Contact)).FontSize(7.5f).FontColor(Muted);
                    });
                    Cell(table.Cell()).Column(col =>
                    {
                        col.Item().Text(Iso(stop.Address));
                        if (stop.TimeSlot != Domain.Deliveries.TimeSlot.AllDay) col.Item().Text(l.Slot(stop.TimeSlot)).FontSize(7.5f).FontColor(Muted);
                    });
                    Cell(table.Cell()).Text(Iso(stop.Phone ?? ""));
                    Cell(table.Cell()).Text(stop.Parcels.ToString(CultureInfo.InvariantCulture)).AlignEnd();
                    Cell(table.Cell()).Text(stop.Cod > 0 ? Format.Money(stop.Cod) : "—").AlignEnd().Bold();
                    Cell(table.Cell()).Text("");
                }
            });
            page.Footer().Column(col =>
            {
                col.Item().PaddingBottom(14).Row(row =>
                {
                    row.Spacing(30);
                    row.RelativeItem().Height(42).Border(0.6f).BorderColor(Rule).Padding(5).Text(l.Get(Key.CarrierSignature)).FontSize(7.5f).FontColor(Muted);
                    row.RelativeItem().Height(42).Border(0.6f).BorderColor(Rule).Padding(5).Text(l.Get(Key.ReturnCheck)).FontSize(7.5f).FontColor(Muted);
                });
                col.Item().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(s => s.FontSize(7).FontColor(Muted));
                    text.Span(l.Get(Key.Page) + " ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        })).GeneratePdf();
    }

    private static void RoutePair(TextDescriptor text, string label, string value)
    {
        text.Span(label + " : ").FontColor(Muted);
        text.Span(Iso(value)).Bold();
    }

    private static void Dashes(ColumnDescriptor col) =>
        col.Item().PaddingVertical(2).LineHorizontal(0.6f).LineColor(Colors.Black).LineDashPattern([2f, 2f]);

    private static void Line(ColumnDescriptor col, string label, string value, bool strong = false, bool muted = false) => col.Item().Row(row =>
    {
        row.Spacing(4);
        var left = row.RelativeItem().Text(label);
        var right = row.AutoItem().Text(value);
        if (strong)
        {
            left.Bold().FontSize(9.5f);
            right.Bold().FontSize(9.5f);
        }
        else if (muted)
        {
            left.FontSize(7.5f);
        }
    });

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

    private sealed class View(PrintableDocument doc, Labels l)
    {
        private readonly byte[]? logo = UsableLogo(doc.Logo);
        private bool Priced => doc.Totals is not null;
        private bool Traced => doc.Lines.Any(x => x.LotNumber is not null || x.Serials is { Count: > 0 });
        private bool IsPurchase => doc.Type is PrintableType.PurchaseOrder or PrintableType.GoodsReceipt or PrintableType.SupplierStatement or PrintableType.SupplierCreditNote;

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
                    c.Item().Text(l.Get(IsPurchase ? Key.Supplier : doc.Type == PrintableType.ShipmentSlip ? Key.ShipTo : Key.Customer)).FontSize(7.5f).FontColor(Muted);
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
            if (doc.Statement is { } statement)
            {
                col.Item().Element(c => StatementLines(c, statement));
                if (doc.PaymentTerms is { Length: > 0 }) col.Item().Text(text => Pair(text, l.Get(Key.PaymentTerms), doc.PaymentTerms));
                return;
            }

            col.Item().Element(doc.Type == PrintableType.GoodsReceipt ? ReceiptLines : Lines);
            if (doc.Totals is { } totals) col.Item().ShowEntire().Element(c => Totals(c, totals));
            else if (doc.Notes is { Length: > 0 }) col.Item().Text(text => Pair(text, l.Get(Key.Notes), doc.Notes));
            if (doc.Type == PrintableType.DeliveryNote) col.Item().PaddingTop(20).Element(c => Signatures(c, Key.ShipperSignature, Key.CustomerSignature));
            if (doc.Type == PrintableType.ShipmentSlip) col.Item().PaddingTop(20).Element(c => Signatures(c, Key.CarrierSignature, Key.CustomerSignature));
            if (doc.Type == PrintableType.GoodsReceipt) col.Item().PaddingTop(20).Element(c => Signatures(c, Key.CarrierSignature, Key.ReceiverSignature));
        });

        /// <summary>Goods receipt: ordered vs received, rejected units and the discrepancy noted at the dock; no prices.</summary>
        private void ReceiptLines(IContainer container) => container.Table(table =>
        {
            var rejected = doc.Lines.Any(x => x.RejectedQuantity > 0);
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(62);
                c.RelativeColumn(3);
                if (Traced) c.RelativeColumn(2);
                c.ConstantColumn(44);
                c.ConstantColumn(44);
                if (rejected) c.ConstantColumn(44);
                c.RelativeColumn(1.6f);
            });

            table.Header(h =>
            {
                HeadCell(h.Cell(), l.Head(Key.Code), false);
                HeadCell(h.Cell(), l.Head(Key.Designation), false);
                if (Traced) HeadCell(h.Cell(), l.Head(Key.LotSerial), false);
                HeadCell(h.Cell(), l.Head(Key.Ordered), true);
                HeadCell(h.Cell(), l.Head(Key.Received), true);
                if (rejected) HeadCell(h.Cell(), l.Head(Key.Rejected), true);
                HeadCell(h.Cell(), l.Head(Key.Discrepancy), false);
            });

            foreach (var line in doc.Lines)
            {
                Cell(table.Cell()).Text(Iso(line.Code)).FontSize(7.5f);
                Cell(table.Cell()).Text(Iso(line.Designation));
                if (Traced) Cell(table.Cell()).Element(c => Tracing(c, line));
                Number(table.Cell(), line.OrderedQuantity is { } ordered ? Format.Quantity(ordered) : "");
                Number(table.Cell(), Format.Quantity(line.Quantity));
                if (rejected) Number(table.Cell(), line.RejectedQuantity > 0 ? Format.Quantity(line.RejectedQuantity) : "");
                Cell(table.Cell()).Column(c =>
                {
                    if (line.Discrepancy != DiscrepancyType.None) c.Item().Text(l.Discrepancy(line.Discrepancy)).FontSize(7.5f).Bold();
                    if (line.DiscrepancyReason is { Length: > 0 }) c.Item().Text(Iso(line.DiscrepancyReason)).FontSize(7.5f);
                });
            }
        });

        private void Tracing(IContainer container, PrintLine line) => container.Column(c =>
        {
            if (line.LotNumber is not null)
            {
                c.Item().Text(Join("  ·  ", Labelled(l.Get(Key.Lot), line.LotNumber), line.ExpiryDate is { } e ? Labelled(l.Get(Key.Expiry), Format.Month(e)) : null)).FontSize(7.5f);
            }

            if (line.Serials is { Count: > 0 }) c.Item().Text(Labelled(l.Get(Key.Serials), string.Join(", ", line.Serials))).FontSize(7.5f);
        });

        /// <summary>Account statement: opening balance, movements with the running balance, period totals and closing balance.</summary>
        private void StatementLines(IContainer container, PartnerStatement s) => container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(52);
                c.RelativeColumn(1.4f);
                c.RelativeColumn(1.1f);
                c.RelativeColumn(1.4f);
                c.ConstantColumn(64);
                c.ConstantColumn(64);
                c.ConstantColumn(70);
            });

            table.Header(h =>
            {
                HeadCell(h.Cell(), l.Head(Key.Date), false);
                HeadCell(h.Cell(), l.Head(Key.Movement), false);
                HeadCell(h.Cell(), l.Head(Key.Number), false);
                HeadCell(h.Cell(), l.Head(Key.Reference), false);
                HeadCell(h.Cell(), l.Head(Key.Debit), true);
                HeadCell(h.Cell(), l.Head(Key.Credit), true);
                HeadCell(h.Cell(), l.Head(Key.Balance), true);
            });

            void Summary(string label, decimal? debit, decimal? credit, decimal balance)
            {
                table.Cell().ColumnSpan(4).Background(Shade).BorderBottom(0.5f).BorderColor(Rule).Padding(3).Text(label).Bold();
                foreach (var amount in new[] { debit, credit })
                {
                    table.Cell().Background(Shade).BorderBottom(0.5f).BorderColor(Rule).Padding(3).Text(amount is { } a ? Format.Money(a) : "").AlignEnd().Bold();
                }

                table.Cell().Background(Shade).BorderBottom(0.5f).BorderColor(Rule).Padding(3).Text(Format.Money(balance)).AlignEnd().Bold();
            }

            Summary($"{l.Get(Key.OpeningBalance)} ({Format.Date(s.From)})", null, null, s.OpeningBalance);
            foreach (var e in s.Entries)
            {
                Cell(table.Cell()).Text(Format.Date(e.Date));
                Cell(table.Cell()).Text(l.Movement(e.Kind));
                Cell(table.Cell()).Text(Iso(e.Number)).FontSize(7.5f);
                Cell(table.Cell()).Text(Join(" · ", e.Method is { } m ? l.Method(m) : null, e.Reference)).FontSize(7.5f);
                Number(table.Cell(), e.Debit == 0 ? "" : Format.Money(e.Debit));
                Number(table.Cell(), e.Credit == 0 ? "" : Format.Money(e.Credit));
                Number(table.Cell(), Format.Money(e.Balance));
            }

            Summary(l.Get(Key.PeriodTotals), s.TotalDebit, s.TotalCredit, s.ClosingBalance);
            Summary($"{l.Get(Key.ClosingBalance)} ({Format.Date(s.To)}, {doc.Company.Currency})", null, null, s.ClosingBalance);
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
                if (Traced) Cell(table.Cell()).Element(c => Tracing(c, line));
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

        private void Signatures(IContainer container, params Key[] keys) => container.Row(row =>
        {
            row.Spacing(30);
            foreach (var key in keys)
            {
                row.RelativeItem().Height(60).Border(0.6f).BorderColor(Rule).Padding(5).Text(l.Get(key)).FontSize(7.5f).FontColor(Muted);
            }
        });

        public void Footer(IContainer container) => container.Column(col =>
        {
            var c = doc.Company;
            col.Item().LineHorizontal(0.6f).LineColor(Rule);
            col.Item().PaddingTop(3).AlignCenter().Text(Join("  ·  ", c.LegalName, Capital(l, c), Join(", ", c.Address, c.City), Labelled(l.Get(Key.Phone), c.Phone), c.Email))
                .FontSize(7).FontColor(Muted);
            col.Item().AlignCenter().Text(LegalIds(l, c)).FontSize(7).FontColor(Muted);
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

    }

    /// <summary>"Capital : 100 000,00 MAD": the share capital as Moroccan commercial documents state it.</summary>
    private static string? Capital(Labels l, CompanyBlock c) =>
        c.ShareCapital is { } capital ? Labelled(l.Get(Key.Capital), $"{Format.Money(capital)}\u00A0{(c.Currency == "MAD" ? l.Get(Key.Dirham) : c.Currency)}") : null;

    private static string LegalIds(Labels l, CompanyBlock c) => Join("  ·  ", Labelled(l.Get(Key.Rc), c.Rc), Labelled(l.Get(Key.If), c.IdentifiantFiscal),
        Labelled(l.Get(Key.Ice), c.Ice), Labelled(l.Get(Key.Patente), c.Patente), Labelled(l.Get(Key.Cnss), c.Cnss));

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
        Supplier, Capital, Dirham, Ordered, Received, Rejected, Discrepancy, CarrierSignature, ReceiverSignature,
        Cashier, Register, AmountReceived, Change, Thanks, Time, StampDuty, StampDutyBorne, TotalPaid,
        Movement, Reference, Debit, Credit, Balance, OpeningBalance, PeriodTotals, ClosingBalance,
        ShipTo, Stops, Order, Shipment, Address, ParcelsShort, ToCollect, Signature, ReturnCheck,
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
            [Key.Phone] = ("Tél.", "الهاتف"),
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
            [Key.Expiry] = ("DLC", "الصلاحية"),
            [Key.Serials] = ("N° de série", "الأرقام التسلسلية"),
            [Key.Quantity] = ("Qté", "الكمية"),
            [Key.UnitPrice] = ("P.U. HT", "ث.و دون رسوم"),
            [Key.Discount] = ("Remise", "الخصم"),
            [Key.Vat] = ("TVA", "ض.ق.م"),
            [Key.LineTotal] = ("Total HT", "المجموع دون رسوم"),
            [Key.TotalHt] = ("Total HT", "المجموع دون احتساب الرسوم"),
            [Key.VatAmount] = ("TVA", "ض.ق.م"),
            [Key.Base] = ("base", "الأساس"),
            [Key.TotalTtc] = ("Total TTC", "المجموع مع احتساب الرسوم"),
            [Key.ShipperSignature] = ("Cachet et signature de l'expéditeur", "خاتم وتوقيع المرسل"),
            [Key.CustomerSignature] = ("Reçu par (nom, date, signature)", "تسلمه (الاسم، التاريخ، التوقيع)"),
            [Key.Supplier] = ("Fournisseur", "المورد"),
            [Key.Capital] = ("Capital", "رأس المال"),
            [Key.Dirham] = ("MAD", "درهم"),
            [Key.Ordered] = ("Commandé", "المطلوب"),
            [Key.Received] = ("Reçu", "المستلم"),
            [Key.Rejected] = ("Refusé", "المرفوض"),
            [Key.Discrepancy] = ("Écart", "الفارق"),
            [Key.CarrierSignature] = ("Livreur (nom, signature)", "الناقل (الاسم، التوقيع)"),
            [Key.ReceiverSignature] = ("Réceptionné par (nom, date, signature)", "استلمه (الاسم، التاريخ، التوقيع)"),
            [Key.Cashier] = ("Caissier", "أمين الصندوق"),
            [Key.Register] = ("Caisse", "الصندوق"),
            [Key.AmountReceived] = ("Montant reçu", "المبلغ المستلم"),
            [Key.Change] = ("Monnaie rendue", "الباقي"),
            [Key.StampDuty] = ("Droit de timbre", "واجب التنبر"),
            [Key.StampDutyBorne] = ("à la charge de la société", "على حساب الشركة"),
            [Key.TotalPaid] = ("Total payé", "المجموع المؤدى"),
            [Key.Thanks] = ("Merci de votre visite", "شكرا على زيارتكم"),
            [Key.Time] = ("Heure", "الساعة"),
            [Key.Movement] = ("Opération", "العملية"),
            [Key.Reference] = ("Référence", "المرجع"),
            [Key.Debit] = ("Débit", "مدين"),
            [Key.Credit] = ("Crédit", "دائن"),
            [Key.Balance] = ("Solde", "الرصيد"),
            [Key.OpeningBalance] = ("Solde initial", "الرصيد الافتتاحي"),
            [Key.PeriodTotals] = ("Totaux de la période", "مجاميع الفترة"),
            [Key.ClosingBalance] = ("Solde final", "الرصيد النهائي"),
            [Key.ShipTo] = ("Livrer à", "التسليم إلى"),
            [Key.Stops] = ("Arrêts", "عدد التوقفات"),
            [Key.Order] = ("N°", "الرقم"),
            [Key.Shipment] = ("Expédition", "الإرسالية"),
            [Key.Address] = ("Adresse", "العنوان"),
            [Key.ParcelsShort] = ("Colis", "الطرود"),
            [Key.ToCollect] = ("À encaisser", "المبلغ المستحق"),
            [Key.Signature] = ("Nom et signature du client", "اسم وتوقيع الزبون"),
            [Key.ReturnCheck] = ("Retour à l'entrepôt : fonds et colis remis (visa)", "العودة إلى المستودع: تسليم الأموال والطرود (تأشيرة)"),
        };

        private static readonly Dictionary<DiscrepancyType, (string Fr, string Ar)> Discrepancies = new()
        {
            [DiscrepancyType.Missing] = ("Manquant", "ناقص"),
            [DiscrepancyType.Excess] = ("Excédent", "زائد"),
            [DiscrepancyType.Damaged] = ("Endommagé", "تالف"),
            [DiscrepancyType.NonCompliant] = ("Non conforme", "غير مطابق"),
        };

        private static readonly Dictionary<PaymentMethod, (string Fr, string Ar)> Methods = new()
        {
            [PaymentMethod.Cash] = ("Espèces", "نقدا"),
            [PaymentMethod.Card] = ("Carte bancaire", "بطاقة بنكية"),
            [PaymentMethod.Cheque] = ("Chèque", "شيك"),
            [PaymentMethod.Transfer] = ("Virement", "تحويل بنكي"),
            [PaymentMethod.CashOnDelivery] = ("Contre-remboursement", "الدفع عند التسليم"),
        };

        private static readonly Dictionary<PrintableType, (string Fr, string Ar)> Titles = new()
        {
            [PrintableType.Quote] = ("Devis", "عرض أسعار"),
            [PrintableType.SalesOrder] = ("Commande client", "طلبية"),
            [PrintableType.DeliveryNote] = ("Bon de livraison", "سند التسليم"),
            [PrintableType.Invoice] = ("Facture", "فاتورة"),
            [PrintableType.CreditNote] = ("Avoir", "إشعار دائن"),
            [PrintableType.PurchaseOrder] = ("Bon de commande", "طلبية شراء"),
            [PrintableType.GoodsReceipt] = ("Bon de réception", "سند الاستلام"),
            [PrintableType.PosTicket] = ("Ticket de caisse", "تذكرة الصندوق"),
            [PrintableType.CustomerStatement] = ("Relevé de compte client", "كشف حساب الزبون"),
            [PrintableType.SupplierStatement] = ("Relevé de compte fournisseur", "كشف حساب المورد"),
            [PrintableType.SupplierCreditNote] = ("Avoir fournisseur", "إشعار دائن من المورد"),
            [PrintableType.ShipmentSlip] = ("Bordereau d'expédition", "وصل الإرسال"),
            [PrintableType.RouteSheet] = ("Feuille de route", "ورقة الطريق"),
        };

        private static readonly Dictionary<StatementEntryKind, (string Fr, string Ar)> Movements = new()
        {
            [StatementEntryKind.Invoice] = ("Facture", "فاتورة"),
            [StatementEntryKind.CreditNote] = ("Avoir", "إشعار دائن"),
            [StatementEntryKind.Payment] = ("Règlement", "أداء"),
            [StatementEntryKind.PaymentCancellation] = ("Annulation de règlement", "إلغاء أداء"),
            [StatementEntryKind.SupplierInvoice] = ("Facture fournisseur", "فاتورة المورد"),
            [StatementEntryKind.SupplierCreditNote] = ("Avoir fournisseur", "إشعار دائن من المورد"),
            [StatementEntryKind.Refund] = ("Remboursement", "استرداد"),
            [StatementEntryKind.RefundCancellation] = ("Annulation de remboursement", "إلغاء استرداد"),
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
            [DocumentFieldKey.ExpectedDate] = ("Livraison prévue", "التسليم المرتقب"),
            [DocumentFieldKey.Warehouse] = ("Entrepôt", "المستودع"),
            [DocumentFieldKey.SupplierDeliveryReference] = ("N° BL fournisseur", "سند تسليم المورد"),
            [DocumentFieldKey.Period] = ("Période", "الفترة"),
            [DocumentFieldKey.SupplierReference] = ("Réf. fournisseur", "مرجع المورد"),
            [DocumentFieldKey.ReturnNumber] = ("Retour fournisseur", "إرجاع إلى المورد"),
            [DocumentFieldKey.DeliveryNotes] = ("Bons de livraison", "سندات التسليم"),
            [DocumentFieldKey.ScheduledSlot] = ("Livraison prévue", "موعد التسليم"),
            [DocumentFieldKey.Parcels] = ("Colis", "الطرود"),
            [DocumentFieldKey.Weight] = ("Poids", "الوزن"),
            [DocumentFieldKey.Carrier] = ("Transporteur", "الناقل"),
            [DocumentFieldKey.Driver] = ("Livreur", "السائق"),
            [DocumentFieldKey.Tracking] = ("N° de suivi", "رقم التتبع"),
            [DocumentFieldKey.CashOnDelivery] = ("À encaisser", "المبلغ المستحق عند التسليم"),
            [DocumentFieldKey.Contact] = ("Contact", "جهة الاتصال"),
            [DocumentFieldKey.TicketNumber] = ("Réf. ticket", "مرجع التذكرة"),
        };

        private static readonly Dictionary<PrintableType, (string Fr, string Ar)> InWords = new()
        {
            [PrintableType.Quote] = ("Arrêté le présent devis à la somme de :", "حُصر عرض الأسعار هذا في مبلغ:"),
            [PrintableType.SalesOrder] = ("Arrêtée la présente commande à la somme de :", "حُصرت هذه الطلبية في مبلغ:"),
            [PrintableType.Invoice] = ("Arrêtée la présente facture à la somme de :", "حُصرت هذه الفاتورة في مبلغ:"),
            [PrintableType.CreditNote] = ("Arrêté le présent avoir à la somme de :", "حُصر هذا الإشعار الدائن في مبلغ:"),
            [PrintableType.SupplierCreditNote] = ("Arrêté le présent avoir à la somme de :", "حُصر هذا الإشعار الدائن في مبلغ:"),
            [PrintableType.PurchaseOrder] = ("Arrêté le présent bon de commande à la somme de :", "حُصرت طلبية الشراء هذه في مبلغ:"),
            [PrintableType.PosTicket] = ("Arrêté le présent ticket à la somme de :", "حُصرت هذه التذكرة في مبلغ:"),
        };

        public string Get(Key key) => Pick(Texts[key], " / ");

        /// <summary>Table headers stack both languages instead of widening the columns.</summary>
        public string Head(Key key) => Pick(Texts[key], "\n");

        public string Title(PrintableType type) => Pick(Titles[type], " / ");

        public string Field(DocumentFieldKey key) => Pick(Fields[key], " / ");

        private static readonly Dictionary<Domain.Deliveries.TimeSlot, (string Fr, string Ar)> Slots = new()
        {
            [Domain.Deliveries.TimeSlot.AllDay] = ("Journée", "طوال اليوم"),
            [Domain.Deliveries.TimeSlot.Morning] = ("Matin (9h-12h)", "صباحا (9-12)"),
            [Domain.Deliveries.TimeSlot.Afternoon] = ("Après-midi (14h-18h)", "بعد الظهر (14-18)"),
            [Domain.Deliveries.TimeSlot.Evening] = ("Soir (18h-20h)", "مساء (18-20)"),
        };

        public string Slot(Domain.Deliveries.TimeSlot slot) => Pick(Slots[slot], " / ");

        public string Discrepancy(DiscrepancyType type) => Pick(Discrepancies[type], " / ");

        public string Method(PaymentMethod method) => Pick(Methods[method], " / ");

        public string Movement(StatementEntryKind kind) => Pick(Movements[kind], " / ");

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
