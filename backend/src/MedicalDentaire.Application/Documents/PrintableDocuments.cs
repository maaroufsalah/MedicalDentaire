using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Documents;

/// <summary>Business documents that can be printed. Purchasing and POS documents are added next to these.</summary>
public enum PrintableType { Quote, SalesOrder, DeliveryNote, Invoice, CreditNote }

/// <summary>Print language: French, Arabic (right to left) or bilingual labels "Facture / فاتورة".</summary>
public enum DocumentLanguage { Fr, Ar, ArFr }

/// <summary>Header facts printed under the title; the renderer owns their translated labels.</summary>
public enum DocumentFieldKey { ValidUntil, DueDate, DeliveryDate, OrderNumber, InvoiceNumber, CustomerReference, Reason }

public sealed record DocumentField(DocumentFieldKey Key, string Value);

public sealed record CompanyBlock(string LegalName, string? TradeName, string? Address, string? City, string? Phone, string? Email, string? Website,
    string? Ice, string? IdentifiantFiscal, string? Rc, string? Patente, string? Cnss, string? BankName, string? Rib, string Currency);

public sealed record PartnerBlock(string Name, string? Code, string? Address, string? City, string? Phone, string? Email, string? Ice, string? IdentifiantFiscal, string? Rc);

/// <summary>A printed line. Price columns are null on unpriced documents (delivery notes).</summary>
public sealed record PrintLine(string Code, string Designation, decimal Quantity, decimal? UnitPriceHt, decimal? DiscountPercent, decimal? TaxRate, decimal? TotalHt,
    string? LotNumber = null, DateOnly? ExpiryDate = null, IReadOnlyList<string>? Serials = null);

public sealed record TaxBreakdown(decimal Rate, decimal Base, decimal Tax);

public sealed record PrintTotals(decimal TotalHt, decimal TotalTax, decimal TotalTtc, IReadOnlyList<TaxBreakdown> Taxes);

public sealed record PrintableDocument(PrintableType Type, string Number, DateOnly Date, bool IsDraft, CompanyBlock Company, byte[]? Logo, PartnerBlock Partner,
    IReadOnlyList<DocumentField> Fields, IReadOnlyList<PrintLine> Lines, PrintTotals? Totals, string? PaymentTerms, string? Notes);

public sealed record DocumentFile(byte[] Content, string FileName);

public interface IDocumentRenderer
{
    byte[] Render(PrintableDocument document, DocumentLanguage language);
}

/// <summary>Renders a stored business document as PDF. Totals are the stored ones, never recomputed.</summary>
public sealed record GetDocumentPdf(PrintableType Type, Guid Id, DocumentLanguage Language) : IQuery<DocumentFile>;

internal sealed class GetDocumentPdfHandler(IAppDbContext db, IFileStorage storage, IDocumentRenderer renderer) : IQueryHandler<GetDocumentPdf, DocumentFile>
{
    private sealed record Header(string Number, DateOnly Date, bool Draft, Guid CustomerId, decimal TotalHt, decimal TotalTax, decimal TotalTtc, string? Notes);

    private sealed record LineRow(string Code, string Designation, decimal Quantity, decimal UnitPriceHt, decimal DiscountPercent, decimal TaxRate, decimal TotalHt, decimal TotalTax,
        Guid? LotId, List<string>? Serials, Guid? DeliveryLineId);

    private sealed record Customer(PartnerBlock Block, string? PaymentTerm);

    public async Task<DocumentFile> Handle(GetDocumentPdf q, CancellationToken ct)
    {
        var document = q.Type switch
        {
            PrintableType.Quote => await Quote(q.Id, ct),
            PrintableType.SalesOrder => await SalesOrder(q.Id, ct),
            PrintableType.DeliveryNote => await DeliveryNote(q.Id, ct),
            PrintableType.Invoice => await Invoice(q.Id, ct),
            PrintableType.CreditNote => await CreditNote(q.Id, ct),
            _ => throw new NotFoundException("Document type", q.Type),
        };
        var safe = string.Concat(document.Number.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
        return new DocumentFile(renderer.Render(document, q.Language), $"{safe}.pdf");
    }

    private async Task<PrintableDocument> Quote(Guid id, CancellationToken ct)
    {
        var x = await db.Quotes.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { H = new Header(d.Number, d.DocumentDate, d.Status == QuoteStatus.Draft, d.CustomerId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes), d.ValidUntil })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Quote", id);
        var lines = await Priced(db.Quotes.Where(d => d.Id == id).SelectMany(d => d.Lines), ct);
        var fields = new List<DocumentField>();
        if (x.ValidUntil is { } until) fields.Add(new(DocumentFieldKey.ValidUntil, Date(until)));
        return await Build(PrintableType.Quote, x.H, fields, lines, ct);
    }

    private async Task<PrintableDocument> SalesOrder(Guid id, CancellationToken ct)
    {
        var x = await db.SalesOrders.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new { H = new Header(d.Number, d.DocumentDate, d.Status == SalesOrderStatus.Draft, d.CustomerId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes), d.ExternalReference })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("SalesOrder", id);
        var lines = await Priced(db.SalesOrders.Where(d => d.Id == id).SelectMany(d => d.Lines), ct);
        var fields = new List<DocumentField>();
        if (!string.IsNullOrWhiteSpace(x.ExternalReference)) fields.Add(new(DocumentFieldKey.CustomerReference, x.ExternalReference));
        return await Build(PrintableType.SalesOrder, x.H, fields, lines, ct);
    }

    private async Task<PrintableDocument> Invoice(Guid id, CancellationToken ct)
    {
        var x = await db.Invoices.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new
            {
                H = new Header(d.Number, d.DocumentDate, d.Status == InvoiceStatus.Draft, d.CustomerId, d.TotalHt, d.TotalTax, d.TotalTtc, d.Notes),
                d.DueDate,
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
        if (x.DueDate is { } due) fields.Add(new(DocumentFieldKey.DueDate, Date(due)));
        return await Build(PrintableType.Invoice, x.H, fields, lines, ct);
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
        return await Build(PrintableType.CreditNote, x.H, fields, lines, ct);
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

    private Task<List<LineRow>> Priced<TLine>(IQueryable<TLine> lines, CancellationToken ct) where TLine : PricedLine =>
        (from l in lines.AsNoTracking()
         join v in db.Variants on l.VariantId equals v.Id
         orderby l.Position
         select new LineRow(v.Sku, l.Description != "" ? l.Description : v.Product!.Name, l.Quantity, l.UnitPriceHt, l.DiscountPercent, l.TaxRate, l.TotalHt, l.TotalTax,
             null, null, null)).ToListAsync(ct);

    private async Task<PrintableDocument> Build(PrintableType type, Header h, List<DocumentField> fields, List<LineRow> rows, CancellationToken ct)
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
        var taxes = rows.GroupBy(r => r.TaxRate).OrderBy(g => g.Key).Select(g => new TaxBreakdown(g.Key, g.Sum(r => r.TotalHt), g.Sum(r => r.TotalTax))).ToList();
        var totals = new PrintTotals(h.TotalHt, h.TotalTax, h.TotalTtc, taxes);

        var (company, logo) = await Company(ct);
        var customer = await LoadCustomer(h.CustomerId, ct);
        return new PrintableDocument(type, h.Number, h.Date, h.Draft, company, logo, customer.Block, fields, lines, totals, customer.PaymentTerm, h.Notes);
    }

    private async Task<Dictionary<Guid, (string Number, DateOnly? Expiry)>> Lots(IEnumerable<Guid?> ids, CancellationToken ct)
    {
        var list = ids.Where(i => i != null).Select(i => i!.Value).Distinct().ToList();
        if (list.Count == 0) return [];
        return (await db.Lots.AsNoTracking().Where(l => list.Contains(l.Id)).Select(l => new { l.Id, l.LotNumber, l.ExpiryDate }).ToListAsync(ct))
            .ToDictionary(l => l.Id, l => (l.LotNumber, l.ExpiryDate));
    }

    private async Task<Customer> LoadCustomer(Guid id, CancellationToken ct)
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
        return new Customer(new PartnerBlock(c.Name, c.Code, address, city, c.Phone, c.Email, c.Ice, c.IdentifiantFiscal, c.Rc), c.Term);
    }

    private async Task<(CompanyBlock Company, byte[]? Logo)> Company(CancellationToken ct)
    {
        var p = await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        if (p is null) return (new CompanyBlock("", null, null, null, null, null, null, null, null, null, null, null, null, null, "MAD"), null);
        var company = new CompanyBlock(p.LegalName, p.TradeName, p.Address, p.City, p.Phone, p.Email, p.Website, p.Ice, p.IdentifiantFiscal, p.Rc, p.Patente, p.Cnss, p.BankName, p.Rib, p.Currency);
        return (company, p.LogoFileId is { } logoId ? await Logo(logoId, ct) : null);
    }

    /// <summary>Raster logo only (PNG/JPEG/WebP); a missing or unreadable file just prints no logo.</summary>
    private async Task<byte[]?> Logo(Guid fileId, CancellationToken ct)
    {
        var file = await db.StoredFiles.AsNoTracking().Where(f => f.Id == fileId).Select(f => new { f.Key, f.ContentType }).FirstOrDefaultAsync(ct);
        if (file is null || file.ContentType is not ("image/png" or "image/jpeg" or "image/webp")) return null;
        await using var stream = await storage.OpenAsync(file.Key, ct);
        if (stream is null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    private static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
}
