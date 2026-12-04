using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Files;
using MedicalDentaire.Application.Settings;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Documents;

/// <summary>Business documents that can be printed. The POS ticket is an 80 mm receipt; every other type uses the A4 template.</summary>
public enum PrintableType { Quote, SalesOrder, DeliveryNote, Invoice, CreditNote, PurchaseOrder, GoodsReceipt, PosTicket, CustomerStatement, SupplierStatement, SupplierCreditNote, ShipmentSlip, RouteSheet }

/// <summary>Print language: French, Arabic (right to left) or bilingual labels "Facture / فاتورة".</summary>
public enum DocumentLanguage { Fr, Ar, ArFr }

/// <summary>Header facts printed under the title; the renderer owns their translated labels.</summary>
public enum DocumentFieldKey { ValidUntil, DueDate, DeliveryDate, OrderNumber, InvoiceNumber, CustomerReference, Reason, ExpectedDate, Warehouse, SupplierDeliveryReference, Period, SupplierReference, ReturnNumber,
    DeliveryNotes, ScheduledSlot, Parcels, Weight, Carrier, Driver, Tracking, CashOnDelivery, Contact, TicketNumber }

public sealed record DocumentField(DocumentFieldKey Key, string Value);

public sealed record CompanyBlock(string LegalName, string? TradeName, string? Address, string? City, string? Phone, string? Email, string? Website,
    string? Ice, string? IdentifiantFiscal, string? Rc, string? Patente, string? Cnss, string? BankName, string? Rib, string Currency, decimal? ShareCapital = null);

public sealed record PartnerBlock(string Name, string? Code, string? Address, string? City, string? Phone, string? Email, string? Ice, string? IdentifiantFiscal, string? Rc);

/// <summary>
/// A printed line. Price columns are null on unpriced documents (delivery notes, goods receipts).
/// Goods receipts also carry the ordered quantity, the rejected part and the discrepancy noted at the dock.
/// </summary>
public sealed record PrintLine(string Code, string Designation, decimal Quantity, decimal? UnitPriceHt, decimal? DiscountPercent, decimal? TaxRate, decimal? TotalHt,
    string? LotNumber = null, DateOnly? ExpiryDate = null, IReadOnlyList<string>? Serials = null,
    decimal? OrderedQuantity = null, decimal RejectedQuantity = 0, DiscrepancyType Discrepancy = DiscrepancyType.None, string? DiscrepancyReason = null);

public sealed record TaxBreakdown(decimal Rate, decimal Base, decimal Tax);

public sealed record PrintTotals(decimal TotalHt, decimal TotalTax, decimal TotalTtc, IReadOnlyList<TaxBreakdown> Taxes);

/// <remarks>An account statement has no lines: its movements travel in <paramref name="Statement"/> and replace the lines table.</remarks>
public sealed record PrintableDocument(PrintableType Type, string Number, DateOnly Date, bool IsDraft, CompanyBlock Company, byte[]? Logo, PartnerBlock Partner,
    IReadOnlyList<DocumentField> Fields, IReadOnlyList<PrintLine> Lines, PrintTotals? Totals, string? PaymentTerms, string? Notes, PartnerStatement? Statement = null)
{
    /// <summary>Symbol of the tenant printed very faintly behind the page (only when a symbol was uploaded).</summary>
    public byte[]? Watermark { get; init; }
}

public sealed record TicketLine(string Designation, decimal Quantity, decimal UnitPriceTtc, decimal DiscountPercent, decimal TotalTtc, IReadOnlyList<string> Serials);

public sealed record TicketPayment(PaymentMethod Method, decimal Amount);

/// <summary>
/// Counter-sale receipt (80 or 58 mm, from the POS settings). <paramref name="At"/> is local (Morocco) time; Received − Paid is the change
/// handed back. <paramref name="Kind"/> titles it ticket or invoice; a converted ticket prints its former ticket number as reference.
/// </summary>
public sealed record PosTicket(CompanyBlock Company, byte[]? Logo, string Number, DateTime At, string? Cashier, string? Register, string? Customer,
    IReadOnlyList<TicketLine> Lines, PrintTotals Totals, IReadOnlyList<TicketPayment> Payments, decimal Paid, decimal Received, decimal StampDuty = 0, decimal StampDutyRate = 0,
    bool StampDutyChargedToCustomer = true, InvoiceKind Kind = InvoiceKind.Ticket, string? CustomerIce = null, string? TicketReference = null, TicketWidth Width = TicketWidth.Mm80,
    string? Footer = null);

public sealed record DocumentFile(byte[] Content, string FileName);

/// <summary>One stop of a driver's route sheet; <paramref name="Cod"/> is the amount to collect (0 = nothing).</summary>
public sealed record RouteStop(int Order, string Number, string Customer, string Address, string? Contact, string? Phone, int Parcels, decimal Cod, string DeliveryNotes,
    Domain.Deliveries.TimeSlot TimeSlot);

/// <summary>Feuille de route: a driver's stops for one day, in route order, with a signature column.</summary>
public sealed record RouteSheet(CompanyBlock Company, byte[]? Logo, DateOnly Date, string DriverName, IReadOnlyList<RouteStop> Stops);

public interface IDocumentRenderer
{
    byte[] Render(PrintableDocument document, DocumentLanguage language);

    byte[] RenderTicket(PosTicket ticket, DocumentLanguage language);

    byte[] RenderRouteSheet(RouteSheet sheet, DocumentLanguage language);
}

/// <summary>
/// Renders a stored business document as PDF. Totals are the stored ones, never recomputed.
/// <paramref name="Tendered"/> only matters for the POS ticket: the cash handed over is not stored (only the amount due is
/// recorded as a payment), so the till passes it right after the sale to print the change; a reprint shows the amount paid.
/// </summary>
public sealed record GetDocumentPdf(PrintableType Type, Guid Id, DocumentLanguage Language, decimal? Tendered = null) : IQuery<DocumentFile>;

/// <summary>Route sheet of a driver for a day. <paramref name="AsDriver"/>: the caller's own route only.</summary>
public sealed record GetRouteSheetPdf(DateOnly Date, Guid? DriverId, DocumentLanguage Language, bool AsDriver = false) : IQuery<DocumentFile>;

/// <summary>Customer or supplier account statement over a period, printed on the A4 template.</summary>
public sealed record GetStatementPdf(PartnerKind Kind, Guid Id, DateOnly? From, DateOnly? To, DocumentLanguage Language) : IQuery<DocumentFile>;

internal sealed class GetDocumentPdfHandler(IAppDbContext db, IFileService files, IBrandingReader branding, IDocumentArchive archive, IDocumentRenderer renderer,
    IPartnerStatements statements, ICurrentUser user)
    : IQueryHandler<GetDocumentPdf, DocumentFile>, IQueryHandler<GetStatementPdf, DocumentFile>, IQueryHandler<GetRouteSheetPdf, DocumentFile>
{
    public async Task<DocumentFile> Handle(GetRouteSheetPdf q, CancellationToken ct)
    {
        var driverId = (q.AsDriver ? user.UserId : q.DriverId) ?? throw new DomainException("DRIVER_REQUIRED", "Choose a driver.");
        var driver = await db.Users.AsNoTracking().Where(u => u.Id == driverId).Select(u => u.FullName).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Driver", driverId);
        var rows = await (from s in db.Shipments.AsNoTracking()
                          where s.DriverId == driverId && s.ScheduledDate == q.Date
                                && s.Status != Domain.Deliveries.ShipmentStatus.Cancelled && s.Status != Domain.Deliveries.ShipmentStatus.Returned
                          join c in db.Customers on s.CustomerId equals c.Id
                          orderby s.RouteOrder, s.TimeSlot, s.Number
                          select new { s.Id, s.RouteOrder, s.Number, Customer = c.Name, s.AddressLine1, s.AddressLine2, s.PostalCode, s.City, s.ContactName,
                              Phone = s.ContactPhone ?? c.Phone, s.Parcels, s.CodAmount, s.TimeSlot }).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var notes = (await (from n in db.ShipmentDeliveryNotes.AsNoTracking()
                            where ids.Contains(n.ShipmentId)
                            join d in db.DeliveryNotes on n.DeliveryNoteId equals d.Id
                            select new { n.ShipmentId, d.Number }).ToListAsync(ct))
            .GroupBy(n => n.ShipmentId).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(n => n.Number).Order()));
        var order = 0;
        var stops = rows.Select(r => new RouteStop(++order, r.Number, r.Customer,
            string.Join(", ", new[] { r.AddressLine1, r.AddressLine2, string.Join(" ", new[] { r.PostalCode, r.City }.Where(x => !string.IsNullOrWhiteSpace(x))) }.Where(x => !string.IsNullOrWhiteSpace(x))),
            r.ContactName, r.Phone, r.Parcels, r.CodAmount, notes.GetValueOrDefault(r.Id) ?? "", r.TimeSlot)).ToList();
        var (company, logo) = await Company(ct, LogoUse.Primary);
        var sheet = new RouteSheet(company, logo, q.Date, driver, stops);
        return new DocumentFile(renderer.RenderRouteSheet(sheet, q.Language), $"feuille-de-route-{q.Date:yyyy-MM-dd}.pdf");
    }

    public async Task<DocumentFile> Handle(GetStatementPdf q, CancellationToken ct)
    {
        var statement = await statements.BuildAsync(q.Kind, q.Id, q.From, q.To, ct);
        var party = q.Kind == PartnerKind.Customer ? await LoadCustomer(q.Id, ct) : await LoadSupplier(q.Id, ct);
        var (company, logo) = await Company(ct);
        var type = q.Kind == PartnerKind.Customer ? PrintableType.CustomerStatement : PrintableType.SupplierStatement;
        var fields = new List<DocumentField> { new(DocumentFieldKey.Period, $"{Date(statement.From)} - {Date(statement.To)}") };
        var document = new PrintableDocument(type, statement.PartnerCode, DateOnly.FromDateTime(DateTime.UtcNow), false, company, logo, party.Block, fields, [], null,
            party.PaymentTerm, null, statement);
        return new DocumentFile(renderer.Render(document, q.Language), $"{PartnerStatements.FileStem(statement)}.pdf");
    }

    private sealed record Header(string Number, DateOnly Date, bool Draft, Guid PartnerId, decimal TotalHt, decimal TotalTax, decimal TotalTtc, string? Notes);

    private sealed record LineRow(string Code, string Designation, decimal Quantity, decimal UnitPriceHt, decimal DiscountPercent, decimal TaxRate, decimal TotalHt, decimal TotalTax,
        Guid? LotId, List<string>? Serials, Guid? DeliveryLineId);

    private sealed record Party(PartnerBlock Block, string? PaymentTerm);

    /// <summary>
    /// A validated document is rendered once, archived with its SHA-256, then always served from the archive, byte for
    /// byte, whatever changes later (logo, address, prices). Drafts are rendered on every request. The ticket printed
    /// right after a sale shows the cash handed over and the change: that live print is not the archived copy.
    /// </summary>
    public async Task<DocumentFile> Handle(GetDocumentPdf q, CancellationToken ct)
    {
        var archivable = DocumentArchive.IsArchived(q.Type) && !(q.Type == PrintableType.PosTicket && q.Tendered is not null);
        if (archivable && await archive.FindAsync(q.Type, q.Id, q.Language, ct) is { } archived) return archived;

        if (q.Type == PrintableType.PosTicket)
        {
            var ticket = await Ticket(q.Id, q.Tendered, ct);
            var ticketFile = new DocumentFile(renderer.RenderTicket(ticket, q.Language), $"{SafeName(ticket.Number)}-ticket.pdf");
            return archivable ? await archive.StoreAsync(q.Type, q.Id, q.Language, DateOnly.FromDateTime(ticket.At), ticket.Number, ticketFile, ct) : ticketFile;
        }

        var document = q.Type switch
        {
            PrintableType.Quote => await Quote(q.Id, ct),
            PrintableType.SalesOrder => await SalesOrder(q.Id, ct),
            PrintableType.DeliveryNote => await DeliveryNote(q.Id, ct),
            PrintableType.Invoice => await Invoice(q.Id, ct),
            PrintableType.CreditNote => await CreditNote(q.Id, ct),
            PrintableType.PurchaseOrder => await PurchaseOrder(q.Id, ct),
            PrintableType.GoodsReceipt => await GoodsReceipt(q.Id, ct),
            PrintableType.SupplierCreditNote => await SupplierCreditNote(q.Id, ct),
            PrintableType.ShipmentSlip => await ShipmentSlip(q.Id, ct),
            _ => throw new NotFoundException("Document type", q.Type),
        };
        document = document with { Watermark = await WatermarkAsync(ct) };
        var file = new DocumentFile(renderer.Render(document, q.Language), $"{SafeName(document.Number)}.pdf");
        return archivable && !document.IsDraft ? await archive.StoreAsync(q.Type, q.Id, q.Language, document.Date, document.Number, file, ct) : file;
    }

    /// <summary>Only an uploaded symbol: the first-letter fallback would make a poor watermark.</summary>
    private async Task<byte[]?> WatermarkAsync(CancellationToken ct) =>
        (await branding.SlotsAsync(ct)).Symbol is { } symbol ? await RasterAsync(symbol, ct) : null;

    private static string SafeName(string number) => string.Concat(number.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));

    private async Task<PrintableDocument> PurchaseOrder(Guid id, CancellationToken ct)
    {
        var x = await db.PurchaseOrders.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new
            {
                H = new Header(d.Number, d.DocumentDate, d.Status == PurchaseOrderStatus.Draft, d.SupplierId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes),
                d.ExpectedDate,
                Warehouse = db.Warehouses.Where(w => w.Id == d.WarehouseId).Select(w => w.Name).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("PurchaseOrder", id);
        var lines = await Priced(db.PurchaseOrders.Where(d => d.Id == id).SelectMany(d => d.Lines), ct);
        var fields = new List<DocumentField>();
        if (x.ExpectedDate is { } expected) fields.Add(new(DocumentFieldKey.ExpectedDate, Date(expected)));
        if (x.Warehouse is not null) fields.Add(new(DocumentFieldKey.Warehouse, x.Warehouse));
        return await Build(PrintableType.PurchaseOrder, x.H, fields, lines, await LoadSupplier(x.H.PartnerId, ct), ct);
    }

    private async Task<PrintableDocument> SupplierCreditNote(Guid id, CancellationToken ct)
    {
        var x = await db.SupplierCreditNotes.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new
            {
                H = new Header(d.Number, d.DocumentDate, d.Status == SupplierCreditNoteStatus.Draft, d.SupplierId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes),
                d.Reason, d.SupplierReference,
                Invoice = db.SupplierInvoices.Where(i => i.Id == d.SupplierInvoiceId).Select(i => i.Number).FirstOrDefault(),
                Return = db.SupplierReturns.Where(r => r.Id == d.SupplierReturnId).Select(r => r.Number).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("SupplierCreditNote", id);
        var lines = await Priced(db.SupplierCreditNotes.Where(d => d.Id == id).SelectMany(d => d.Lines), ct);
        var fields = new List<DocumentField>();
        if (x.Invoice is not null) fields.Add(new(DocumentFieldKey.InvoiceNumber, x.Invoice));
        if (x.Return is not null) fields.Add(new(DocumentFieldKey.ReturnNumber, x.Return));
        if (!string.IsNullOrWhiteSpace(x.SupplierReference)) fields.Add(new(DocumentFieldKey.SupplierReference, x.SupplierReference));
        if (!string.IsNullOrWhiteSpace(x.Reason)) fields.Add(new(DocumentFieldKey.Reason, x.Reason));
        return await Build(PrintableType.SupplierCreditNote, x.H, fields, lines, await LoadSupplier(x.H.PartnerId, ct), ct);
    }

    /// <summary>Goods receipts are printed without prices: the dock checks quantities, lots, expiry and serials against the order.</summary>
    private async Task<PrintableDocument> GoodsReceipt(Guid id, CancellationToken ct)
    {
        var x = await db.GoodsReceipts.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new
            {
                d.Number, d.ReceiptDate, Draft = d.Status == ReceiptStatus.Draft, d.SupplierId, d.Notes, d.SupplierDeliveryRef,
                Order = d.PurchaseOrder == null ? null : d.PurchaseOrder.Number,
                Warehouse = db.Warehouses.Where(w => w.Id == d.WarehouseId).Select(w => w.Name).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("GoodsReceipt", id);
        var lines = await (from l in db.GoodsReceiptLines.AsNoTracking()
                           where l.GoodsReceiptId == id
                           join v in db.Variants on l.VariantId equals v.Id
                           orderby l.CreatedAt
                           select new PrintLine(v.Sku, v.Product!.Name, l.ReceivedQuantity, null, null, null, null, l.LotNumber, l.ExpiryDate, l.Serials,
                               l.PurchaseOrderLineId == null ? null : l.ExpectedQuantity, l.RejectedQuantity, l.DiscrepancyType, l.DiscrepancyReason))
            .ToListAsync(ct);
        var fields = new List<DocumentField>();
        if (x.Order is not null) fields.Add(new(DocumentFieldKey.OrderNumber, x.Order));
        if (!string.IsNullOrWhiteSpace(x.SupplierDeliveryRef)) fields.Add(new(DocumentFieldKey.SupplierDeliveryReference, x.SupplierDeliveryRef));
        if (x.Warehouse is not null) fields.Add(new(DocumentFieldKey.Warehouse, x.Warehouse));
        var (company, logo) = await Company(ct);
        var supplier = await LoadSupplier(x.SupplierId, ct);
        return new PrintableDocument(PrintableType.GoodsReceipt, x.Number, x.ReceiptDate, x.Draft, company, logo, supplier.Block, fields, lines, null, null, x.Notes);
    }

    /// <summary>Only invoices of counter sales print as tickets, so the POS permission cannot be used to read other invoices.</summary>
    private async Task<PosTicket> Ticket(Guid invoiceId, decimal? tendered, CancellationToken ct)
    {
        var x = await db.Invoices.AsNoTracking().Where(d => d.Id == invoiceId && db.SalesOrders.Any(o => o.Id == d.SalesOrderId && o.Channel == SalesChannel.Pos))
            .Select(d => new
            {
                d.Number, d.CreatedAt, d.CreatedBy, d.TotalHt, d.TotalTax, d.TotalTtc, d.Kind, d.TicketNumber,
                Received = db.SalesOrders.Where(o => o.Id == d.SalesOrderId).Select(o => o.AmountReceived).FirstOrDefault(),
                Customer = db.Customers.Where(c => c.Id == d.CustomerId).Select(c => new { c.Code, c.Name, c.Ice }).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("PosTicket", invoiceId);
        var rows = await (from l in db.InvoiceLines.AsNoTracking()
                          where l.InvoiceId == invoiceId
                          join v in db.Variants on l.VariantId equals v.Id
                          orderby l.Position
                          select new LineRow(v.Sku, l.Description != "" ? l.Description : v.Product!.Name, l.Quantity, l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax,
                              null, null, l.DeliveryNoteLineId)).ToListAsync(ct);
        var deliveryIds = rows.Where(r => r.DeliveryLineId != null).Select(r => r.DeliveryLineId!.Value).ToList();
        var serials = (await db.DeliveryNoteLines.AsNoTracking().Where(l => deliveryIds.Contains(l.Id)).Select(l => new { l.Id, l.Serials }).ToListAsync(ct))
            .ToDictionary(l => l.Id, l => l.Serials);
        var lines = rows.Select(r => new TicketLine(r.Designation, r.Quantity, r.Quantity == 0 ? 0 : Math.Round((r.TotalHt + r.TotalTax) / r.Quantity, 2), r.DiscountPercent,
            r.TotalHt + r.TotalTax, r.DeliveryLineId is { } dl && serials.TryGetValue(dl, out var s) ? s : [])).ToList();
        var taxes = DocumentTotals.VatByRate(rows, r => r.TaxRate, r => r.TotalHt, r => r.TotalTax).Select(v => new TaxBreakdown(v.Rate, v.BaseHt, v.Tax)).ToList();

        var payments = await (from a in db.PaymentAllocations.AsNoTracking()
                              where a.InvoiceId == invoiceId
                              join p in db.Payments on a.PaymentId equals p.Id
                              where p.Status == PaymentStatus.Validated
                              orderby p.CreatedAt
                              select new { p.Id, p.Method, a.Amount, p.CashSessionId, p.StampDuty, p.StampDutyChargedToCustomer }).ToListAsync(ct);
        var sessionId = payments.Select(p => p.CashSessionId).FirstOrDefault(s => s != null);
        var register = sessionId is null ? null
            : await db.CashSessions.AsNoTracking().Where(s => s.Id == sessionId).Select(s => s.CashRegister!.Name).FirstOrDefaultAsync(ct);
        var cashier = x.CreatedBy is { } userId ? await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(ct) : null;
        var paid = payments.Sum(p => p.Amount);

        // Droit de timbre (D71): printed apart; when the customer paid it on top, it is part of what was handed over.
        var duties = payments.Where(p => p.StampDuty > 0).DistinctBy(p => p.Id).ToList();
        var duty = duties.Sum(p => p.StampDuty);
        var dutyOnTop = duties.Where(p => p.StampDutyChargedToCustomer).Sum(p => p.StampDuty);
        var dutyRate = duty > 0 ? (await Accounting.AccountingSettingsLoader.LoadAsync(db, ct)).StampDutyRate : 0;

        var (company, logo) = await Company(ct, LogoUse.Ticket);
        var pos = await Payments.PosSettingsLoader.LoadAsync(db, ct);
        var named = x.Customer is not null && x.Customer.Code != Payments.PosRules.WalkInCode;
        return new PosTicket(company, logo, x.Number, LocalTime(x.CreatedAt), cashier, register,
            named ? x.Customer!.Name : null,
            lines, new PrintTotals(x.TotalHt, x.TotalTax, x.TotalTtc, taxes),
            payments.GroupBy(p => p.Method).Select(g => new TicketPayment(g.Key, g.Sum(p => p.Amount))).ToList(),
            paid + dutyOnTop, (tendered ?? x.Received) is { } t && t > paid + dutyOnTop ? t : paid + dutyOnTop, duty, dutyRate, duties.All(p => p.StampDutyChargedToCustomer),
            x.Kind, named ? x.Customer!.Ice : null, x.TicketNumber, pos.TicketWidth, pos.TicketFooter);
    }

    /// <summary>Tickets show the shop's wall-clock time (Morocco), not UTC.</summary>
    private static DateTime LocalTime(DateTime utc)
    {
        var at = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.TryFindSystemTimeZoneById("Africa/Casablanca", out var zone) ? TimeZoneInfo.ConvertTimeFromUtc(at, zone) : at;
    }

    private async Task<PrintableDocument> Quote(Guid id, CancellationToken ct)
    {
        var x = await db.Quotes.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { H = new Header(d.Number, d.DocumentDate, d.Status == QuoteStatus.Draft, d.CustomerId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes), d.ValidUntil })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Quote", id);
        var lines = await Priced(db.Quotes.Where(d => d.Id == id).SelectMany(d => d.Lines), ct);
        var fields = new List<DocumentField>();
        if (x.ValidUntil is { } until) fields.Add(new(DocumentFieldKey.ValidUntil, Date(until)));
        return await Build(PrintableType.Quote, x.H, fields, lines, await LoadCustomer(x.H.PartnerId, ct), ct);
    }

    private async Task<PrintableDocument> SalesOrder(Guid id, CancellationToken ct)
    {
        var x = await db.SalesOrders.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { H = new Header(d.Number, d.DocumentDate, d.Status == SalesOrderStatus.Draft, d.CustomerId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes), d.ExternalReference })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("SalesOrder", id);
        var lines = await Priced(db.SalesOrders.Where(d => d.Id == id).SelectMany(d => d.Lines), ct);
        var fields = new List<DocumentField>();
        if (!string.IsNullOrWhiteSpace(x.ExternalReference)) fields.Add(new(DocumentFieldKey.CustomerReference, x.ExternalReference));
        return await Build(PrintableType.SalesOrder, x.H, fields, lines, await LoadCustomer(x.H.PartnerId, ct), ct);
    }

    private async Task<PrintableDocument> Invoice(Guid id, CancellationToken ct)
    {
        var x = await db.Invoices.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new
            {
                H = new Header(d.Number, d.DocumentDate, d.Status == InvoiceStatus.Draft, d.CustomerId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes),
                d.DueDate, d.TicketNumber,
                Order = db.SalesOrders.Where(o => o.Id == d.SalesOrderId).Select(o => o.Number).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Invoice", id);
        var lines = await (from l in db.InvoiceLines.AsNoTracking()
                           where l.InvoiceId == id
                           join v in db.Variants on l.VariantId equals v.Id
                           orderby l.Position
                           select new LineRow(v.Sku, l.Description != "" ? l.Description : v.Product!.Name, l.Quantity, l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax,
                               null, null, l.DeliveryNoteLineId)).ToListAsync(ct);
        var fields = new List<DocumentField>();
        if (x.Order is not null) fields.Add(new(DocumentFieldKey.OrderNumber, x.Order));
        if (x.TicketNumber is not null) fields.Add(new(DocumentFieldKey.TicketNumber, x.TicketNumber));
        if (x.DueDate is { } due) fields.Add(new(DocumentFieldKey.DueDate, Date(due)));
        return await Build(PrintableType.Invoice, x.H, fields, lines, await LoadCustomer(x.H.PartnerId, ct), ct);
    }

    private async Task<PrintableDocument> CreditNote(Guid id, CancellationToken ct)
    {
        var x = await db.CreditNotes.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new
            {
                H = new Header(d.Number, d.DocumentDate, d.Status == CreditNoteStatus.Draft, d.CustomerId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes),
                d.Reason,
                InvoiceNumber = db.Invoices.Where(i => i.Id == d.InvoiceId).Select(i => i.Number).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("CreditNote", id);
        var lines = await (from l in db.CreditNotes.Where(d => d.Id == id).SelectMany(d => d.Lines).AsNoTracking()
                           join v in db.Variants on l.VariantId equals v.Id
                           orderby l.Position
                           select new LineRow(v.Sku, l.Description != "" ? l.Description : v.Product!.Name, l.Quantity, l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax,
                               l.LotId, l.Serials, null)).ToListAsync(ct);
        var fields = new List<DocumentField>();
        if (x.InvoiceNumber is not null) fields.Add(new(DocumentFieldKey.InvoiceNumber, x.InvoiceNumber));
        if (!string.IsNullOrWhiteSpace(x.Reason)) fields.Add(new(DocumentFieldKey.Reason, x.Reason));
        return await Build(PrintableType.CreditNote, x.H, fields, lines, await LoadCustomer(x.H.PartnerId, ct), ct);
    }

    /// <summary>Delivery notes are printed without prices: they travel with the goods; lots and serials are what matters.</summary>
    private async Task<PrintableDocument> DeliveryNote(Guid id, CancellationToken ct)
    {
        var x = await db.DeliveryNotes.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { d.Number, d.DeliveryDate, Draft = d.Status == DeliveryStatus.Draft, d.CustomerId, d.Notes, Order = d.SalesOrder!.Number, d.SalesOrder.ExternalReference })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("DeliveryNote", id);
        var rows = await (from l in db.DeliveryNoteLines.AsNoTracking()
                          where l.DeliveryNoteId == id
                          join o in db.SalesOrderLines on l.SalesOrderLineId equals o.Id
                          join v in db.Variants on l.VariantId equals v.Id
                          orderby o.Position
                          select new LineRow(v.Sku, o.Description != "" ? o.Description : v.Product!.Name, l.Quantity, 0, 0, 0, 0, 0, l.LotId, l.Serials, null))
            .ToListAsync(ct);
        var lots = await Lots(rows.Select(r => r.LotId), ct);
        var lines = rows.Select(r =>
        {
            var lot = r.LotId is { } lid && lots.TryGetValue(lid, out var found) ? found : ((string Number, DateOnly? Expiry)?)null;
            return new PrintLine(r.Code, r.Designation, r.Quantity, null, null, null, null, lot?.Number, lot?.Expiry, r.Serials ?? []);
        }).ToList();
        var fields = new List<DocumentField> { new(DocumentFieldKey.OrderNumber, x.Order) };
        if (!string.IsNullOrWhiteSpace(x.ExternalReference)) fields.Add(new(DocumentFieldKey.CustomerReference, x.ExternalReference));
        var (company, logo) = await Company(ct);
        var customer = await LoadCustomer(x.CustomerId, ct);
        return new PrintableDocument(PrintableType.DeliveryNote, x.Number, x.DeliveryDate, x.Draft, company, logo, customer.Block, fields, lines, null, null, x.Notes);
    }

    /// <summary>Bordereau d'expédition: delivery address and contact, parcels, amount to collect, and the goods of its delivery notes (no prices).</summary>
    private async Task<PrintableDocument> ShipmentSlip(Guid id, CancellationToken ct)
    {
        var x = await db.Shipments.AsNoTracking().Where(s => s.Id == id)
            .Select(s => new
            {
                s.Number, s.ScheduledDate, s.TimeSlot, s.Status, s.CustomerId, s.Mode, s.TrackingNumber, s.AddressLine1, s.AddressLine2, s.PostalCode, s.City,
                s.ContactName, s.ContactPhone, s.Parcels, s.WeightKg, s.CodAmount, s.Notes,
                Driver = db.Users.Where(u => u.Id == s.DriverId).Select(u => u.FullName).FirstOrDefault(),
                Carrier = db.Carriers.Where(k => k.Id == s.CarrierId).Select(k => k.Name).FirstOrDefault(),
                NoteIds = s.DeliveryNotes.Select(n => n.DeliveryNoteId).ToList(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Shipment", id);
        var notes = await db.DeliveryNotes.AsNoTracking().Where(d => x.NoteIds.Contains(d.Id)).OrderBy(d => d.Number).Select(d => d.Number).ToListAsync(ct);
        var rows = await (from l in db.DeliveryNoteLines.AsNoTracking()
                          where x.NoteIds.Contains(l.DeliveryNoteId)
                          join o in db.SalesOrderLines on l.SalesOrderLineId equals o.Id
                          join v in db.Variants on l.VariantId equals v.Id
                          orderby o.Position
                          select new LineRow(v.Sku, o.Description != "" ? o.Description : v.Product!.Name, l.Quantity, 0, 0, 0, 0, 0, l.LotId, l.Serials, null))
            .ToListAsync(ct);
        var lots = await Lots(rows.Select(r => r.LotId), ct);
        var lines = rows.Select(r =>
        {
            var lot = r.LotId is { } lid && lots.TryGetValue(lid, out var found) ? found : ((string Number, DateOnly? Expiry)?)null;
            return new PrintLine(r.Code, r.Designation, r.Quantity, null, null, null, null, lot?.Number, lot?.Expiry, r.Serials ?? []);
        }).ToList();

        var fields = new List<DocumentField> { new(DocumentFieldKey.DeliveryNotes, string.Join(", ", notes)), new(DocumentFieldKey.ScheduledSlot, Date(x.ScheduledDate) + " · " + SlotText(x.TimeSlot)) };
        if (x.Mode == Domain.Deliveries.DeliveryMode.Carrier && x.Carrier is not null) fields.Add(new(DocumentFieldKey.Carrier, x.Carrier));
        if (x.Mode == Domain.Deliveries.DeliveryMode.Driver && x.Driver is not null) fields.Add(new(DocumentFieldKey.Driver, x.Driver));
        if (!string.IsNullOrWhiteSpace(x.TrackingNumber)) fields.Add(new(DocumentFieldKey.Tracking, x.TrackingNumber));
        fields.Add(new(DocumentFieldKey.Parcels, x.Parcels.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (x.WeightKg is { } kg) fields.Add(new(DocumentFieldKey.Weight, kg.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " kg"));
        if (x.CodAmount > 0) fields.Add(new(DocumentFieldKey.CashOnDelivery, x.CodAmount.ToString("#,##0.00", new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "\u00A0" })));

        var (company, logo) = await Company(ct);
        var customer = await LoadCustomer(x.CustomerId, ct);

        // The address block is the delivery address and the person to ask for, not the billing address.
        var contact = string.Join(" · ", new[] { x.ContactName, x.ContactPhone }.Where(v => !string.IsNullOrWhiteSpace(v)));
        var partner = customer.Block with
        {
            Address = string.Join(", ", new[] { x.AddressLine1, x.AddressLine2 }.Where(v => !string.IsNullOrWhiteSpace(v))),
            City = string.Join(" ", new[] { x.PostalCode, x.City }.Where(v => !string.IsNullOrWhiteSpace(v))),
            Phone = contact.Length > 0 ? contact : customer.Block.Phone, Email = null, Ice = null, IdentifiantFiscal = null, Rc = null,
        };
        var draft = x.Status is Domain.Deliveries.ShipmentStatus.Cancelled;
        return new PrintableDocument(PrintableType.ShipmentSlip, x.Number, x.ScheduledDate, draft, company, logo, partner, fields, lines, null, null, x.Notes);
    }

    /// <summary>Slot text printed in the header (French and Arabic share the hours).</summary>
    private static string SlotText(Domain.Deliveries.TimeSlot slot) => slot switch
    {
        Domain.Deliveries.TimeSlot.Morning => "09h-12h",
        Domain.Deliveries.TimeSlot.Afternoon => "14h-18h",
        Domain.Deliveries.TimeSlot.Evening => "18h-20h",
        _ => "—",
    };

    private Task<List<LineRow>> Priced<TLine>(IQueryable<TLine> lines, CancellationToken ct) where TLine : PricedLine =>
        (from l in lines.AsNoTracking()
         join v in db.Variants on l.VariantId equals v.Id
         orderby l.Position
         select new LineRow(v.Sku, l.Description != "" ? l.Description : v.Product!.Name, l.Quantity, l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax,
             null, null, null)).ToListAsync(ct);

    private async Task<PrintableDocument> Build(PrintableType type, Header h, List<DocumentField> fields, List<LineRow> rows, Party partner, CancellationToken ct)
    {
        // Invoice lines coming from delivery notes inherit the lot and serials that physically left.
        var deliveryIds = rows.Where(r => r.DeliveryLineId != null).Select(r => r.DeliveryLineId!.Value).ToList();
        var delivered = deliveryIds.Count == 0
            ? new Dictionary<Guid, (Guid? LotId, List<string> Serials)>()
            : (await db.DeliveryNoteLines.AsNoTracking().Where(l => deliveryIds.Contains(l.Id)).Select(l => new { l.Id, l.LotId, l.Serials }).ToListAsync(ct))
                .ToDictionary(l => l.Id, l => (l.LotId, l.Serials));
        rows = rows.Select(r => r.DeliveryLineId is { } dl && delivered.TryGetValue(dl, out var d) ? r with { LotId = d.LotId, Serials = d.Serials } : r).ToList();
        var lots = await Lots(rows.Select(r => r.LotId), ct);

        var lines = rows.Select(r =>
        {
            var lot = r.LotId is { } lid && lots.TryGetValue(lid, out var found) ? found : ((string Number, DateOnly? Expiry)?)null;
            return new PrintLine(r.Code, r.Designation, r.Quantity, r.UnitPriceHt, r.DiscountPercent, r.TaxRate, r.TotalHt, lot?.Number, lot?.Expiry, r.Serials ?? []);
        }).ToList();

        // VAT per rate from the stored (rounded) lines: their sums are exactly the stored header totals.
        var taxes = DocumentTotals.VatByRate(rows, r => r.TaxRate, r => r.TotalHt, r => r.TotalTax).Select(v => new TaxBreakdown(v.Rate, v.BaseHt, v.Tax)).ToList();
        var totals = new PrintTotals(h.TotalHt, h.TotalTax, h.TotalTtc, taxes);

        var (company, logo) = await Company(ct);
        return new PrintableDocument(type, h.Number, h.Date, h.Draft, company, logo, partner.Block, fields, lines, totals, partner.PaymentTerm, h.Notes);
    }

    private async Task<Dictionary<Guid, (string Number, DateOnly? Expiry)>> Lots(IEnumerable<Guid?> ids, CancellationToken ct)
    {
        var list = ids.Where(i => i != null).Select(i => i!.Value).Distinct().ToList();
        if (list.Count == 0) return [];
        return (await db.Lots.AsNoTracking().Where(l => list.Contains(l.Id)).Select(l => new { l.Id, l.LotNumber, l.ExpiryDate }).ToListAsync(ct))
            .ToDictionary(l => l.Id, l => (l.LotNumber, l.ExpiryDate));
    }

    private async Task<Party> LoadSupplier(Guid id, CancellationToken ct)
    {
        var c = await db.Suppliers.AsNoTracking().Where(c => c.Id == id)
            .Select(c => new
            {
                c.Name, c.Code, c.Phone, c.Email, c.City, c.Ice, c.IdentifiantFiscal, c.Rc,
                Term = c.PaymentTerm == null ? null : c.PaymentTerm.Name,
                Address = c.Addresses.OrderBy(a => a.Kind == AddressKind.Billing ? 0 : 1).Select(a => new { a.Line1, a.Line2, a.PostalCode, a.City }).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Supplier", id);
        var address = c.Address is null ? null : string.Join(", ", new[] { c.Address.Line1, c.Address.Line2 }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var city = c.Address is null ? c.City : string.Join(" ", new[] { c.Address.PostalCode, c.Address.City }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return new Party(new PartnerBlock(c.Name, c.Code, address, city, c.Phone, c.Email, c.Ice, c.IdentifiantFiscal, c.Rc), c.Term);
    }

    private async Task<Party> LoadCustomer(Guid id, CancellationToken ct)
    {
        var c = await db.Customers.AsNoTracking().Where(c => c.Id == id)
            .Select(c => new
            {
                c.Name, c.Code, c.Phone, c.Email, c.City, c.Ice, c.IdentifiantFiscal, c.Rc,
                Term = c.PaymentTerm == null ? null : c.PaymentTerm.Name,
                Address = c.Addresses.OrderBy(a => a.Kind == AddressKind.Billing ? 0 : 1).Select(a => new { a.Line1, a.Line2, a.PostalCode, a.City }).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Customer", id);
        var address = c.Address is null ? null : string.Join(", ", new[] { c.Address.Line1, c.Address.Line2 }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var city = c.Address is null ? c.City : string.Join(" ", new[] { c.Address.PostalCode, c.Address.City }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return new Party(new PartnerBlock(c.Name, c.Code, address, city, c.Phone, c.Email, c.Ice, c.IdentifiantFiscal, c.Rc), c.Term);
    }

    private enum LogoUse { Document, Ticket, Primary }

    /// <summary>
    /// Company block and the logo fitting the print: A4 documents take the vertical / square logo (falls back to the
    /// main one), tickets the monochrome logo (thermal printers print the main one in grey when there is none).
    /// </summary>
    private async Task<(CompanyBlock Company, byte[]? Logo)> Company(CancellationToken ct, LogoUse use = LogoUse.Document)
    {
        var p = await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var logos = (await branding.SlotsAsync(ct)).Resolve();
        var logoId = use switch { LogoUse.Ticket => logos.Monochrome, LogoUse.Primary => logos.Primary, _ => logos.Vertical };
        var logo = logoId is { } id ? await RasterAsync(id, ct) : null;
        if (p is null) return (new CompanyBlock("", null, null, null, null, null, null, null, null, null, null, null, null, null, "MAD"), logo);
        var company = new CompanyBlock(p.LegalName, p.TradeName, p.Address, p.City, p.Phone, p.Email, p.Website, p.Ice, p.IdentifiantFiscal, p.Rc, p.Patente, p.Cnss, p.BankName, p.Rib, p.Currency, p.ShareCapital);
        return (company, logo);
    }

    /// <summary>Raster images only (PNG/JPEG/WebP); a missing or unreadable file just prints no logo.</summary>
    private async Task<byte[]?> RasterAsync(Guid fileId, CancellationToken ct)
    {
        var type = await db.Files.AsNoTracking().Where(f => f.Id == fileId).Select(f => f.ContentType).FirstOrDefaultAsync(ct);
        return type is "image/png" or "image/jpeg" or "image/webp" ? await files.ReadAsync(fileId, ct) : null;
    }

    private static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
}
