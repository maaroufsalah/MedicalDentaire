using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Purchasing;

/// <summary>
/// Applies a cost change known after the receipt (supplier invoice at another price, discount credit note) to the
/// weighted average cost (CUMP), pro rata to what is still in stock, and books the rest as a price variance.
/// </summary>
public interface IPurchaseCostAdjuster
{
    /// <summary>
    /// <paramref name="unitDifference"/> is the change of unit cost HT (+ more expensive, − cheaper) on <paramref name="quantity"/>
    /// units of the receipt line. Records the variance in the caller's unit of work (the caller saves); null when nothing changes.
    /// <paramref name="revalueStock"/> = false for units that already left (a return credited at another price): all goes to the variance.
    /// </summary>
    Task<PurchasePriceVariance?> AdjustAsync(GoodsReceiptLine? receiptLine, Guid variantId, decimal quantity, decimal unitDifference,
        Guid? supplierInvoiceId, Guid? supplierCreditNoteId, DateOnly date, CancellationToken cancellationToken, bool revalueStock = true);
}

internal sealed class PurchaseCostAdjuster(IAppDbContext db, IAuditTrail audit) : IPurchaseCostAdjuster
{
    public async Task<PurchasePriceVariance?> AdjustAsync(GoodsReceiptLine? receiptLine, Guid variantId, decimal quantity, decimal unitDifference,
        Guid? supplierInvoiceId, Guid? supplierCreditNoteId, DateOnly date, CancellationToken ct, bool revalueStock = true)
    {
        unitDifference = Math.Round(unitDifference, 4, MidpointRounding.AwayFromZero);
        if (unitDifference == 0 || quantity <= 0) return null;

        var variant = await db.Variants.FirstAsync(v => v.Id == variantId, ct);
        var onHand = await db.StockLevels.Where(l => l.VariantId == variantId).SumAsync(l => (decimal?)l.OnHand, ct) ?? 0;

        // Units of this receipt still in stock: what the receipt brought (net of returns), capped by what is on hand for its
        // lot (lot-tracked items) or for the whole variant. The CUMP mixes receipts, so units sold are assumed to be the oldest
        // ones first: the latest receipt is the one most likely still on the shelf. Without a receipt line nothing is revalued.
        var inStock = 0m;
        if (revalueStock && receiptLine is not null && onHand > 0)
        {
            var fromReceipt = Math.Max(0, receiptLine.AcceptedQuantity - receiptLine.ReturnedQuantity);
            var shelf = receiptLine.LotId is { } lotId
                ? await db.StockLevels.Where(l => l.VariantId == variantId && l.LotId == lotId).SumAsync(l => (decimal?)l.OnHand, ct) ?? 0
                : onHand;
            inStock = Math.Max(0, Math.Min(quantity, Math.Min(fromReceipt, Math.Min(shelf, onHand))));
        }

        var before = variant.AverageCost;
        var after = before;
        var stockAdjustment = 0m;
        if (inStock > 0)
        {
            // New CUMP = (on hand × CUMP + units in stock × unit difference) / on hand; never below zero.
            after = Math.Max(0, Math.Round(((onHand * before) + (inStock * unitDifference)) / onHand, 4, MidpointRounding.AwayFromZero));
            stockAdjustment = Money.Round((after - before) * onHand);
        }

        var variance = new PurchasePriceVariance
        {
            VariantId = variantId, GoodsReceiptId = receiptLine?.GoodsReceiptId, GoodsReceiptLineId = receiptLine?.Id,
            SupplierInvoiceId = supplierInvoiceId, SupplierCreditNoteId = supplierCreditNoteId, VarianceDate = date,
            Quantity = quantity, StockQuantity = inStock, UnitDifference = unitDifference, StockAdjustment = stockAdjustment,

            // Whatever did not go into the stock value (sold or consumed units, rounding of the CUMP) is the variance: no silent loss.
            Amount = Money.Round(quantity * unitDifference) - stockAdjustment,
            AverageCostBefore = before, AverageCostAfter = after,
        };
        variant.AverageCost = after;
        db.PurchasePriceVariances.Add(variance);
        audit.Record("PurchaseCostAdjusted", nameof(PurchasePriceVariance), variance.Id,
            new { variantId, quantity, inStock, unitDifference, before, after, variance.StockAdjustment, variance.Amount, supplierInvoiceId, supplierCreditNoteId });
        return variance;
    }
}

public sealed record PriceVarianceRow(Guid Id, DateOnly Date, Guid VariantId, string Sku, string Name, Guid? ReceiptId, string? ReceiptNumber,
    Guid? SupplierInvoiceId, Guid? SupplierCreditNoteId, string? SourceNumber, decimal Quantity, decimal StockQuantity, decimal UnitDifference,
    decimal StockAdjustment, decimal Amount, decimal AverageCostBefore, decimal AverageCostAfter);

/// <summary>Price variances, newest first; filtered by source document or free text (product, receipt, document number).</summary>
public sealed record ListPriceVariances(PageRequest Page, Guid? SupplierInvoiceId, Guid? SupplierCreditNoteId, DateOnly? From, DateOnly? To) : IQuery<PagedResult<PriceVarianceRow>>;

internal sealed class PriceVarianceHandlers(IAppDbContext db) : IQueryHandler<ListPriceVariances, PagedResult<PriceVarianceRow>>
{
    public Task<PagedResult<PriceVarianceRow>> Handle(ListPriceVariances q, CancellationToken ct)
    {
        var src = db.PurchasePriceVariances.AsNoTracking();
        if (q.SupplierInvoiceId is { } invoice) src = src.Where(v => v.SupplierInvoiceId == invoice);
        if (q.SupplierCreditNoteId is { } credit) src = src.Where(v => v.SupplierCreditNoteId == credit);
        if (q.From is { } from) src = src.Where(v => v.VarianceDate >= from);
        if (q.To is { } to) src = src.Where(v => v.VarianceDate <= to);
        var rows = from v in src
                   join p in db.Variants on v.VariantId equals p.Id
                   join r in db.GoodsReceipts on v.GoodsReceiptId equals r.Id into rs
                   from r in rs.DefaultIfEmpty()
                   join i in db.SupplierInvoices on v.SupplierInvoiceId equals i.Id into ins
                   from i in ins.DefaultIfEmpty()
                   join c in db.SupplierCreditNotes on v.SupplierCreditNoteId equals c.Id into cs
                   from c in cs.DefaultIfEmpty()
                   select new { v, p.Sku, Name = p.Name == null ? p.Product!.Name : p.Product!.Name + " — " + p.Name, Receipt = r != null ? r.Number : null, Source = i != null ? i.Number : c != null ? c.Number : null };
        if (q.Page.Like is { } like)
        {
            rows = rows.Where(x => EF.Functions.ILike(x.Sku, like) || EF.Functions.ILike(x.Name, like) || (x.Receipt != null && EF.Functions.ILike(x.Receipt, like))
                || (x.Source != null && EF.Functions.ILike(x.Source, like)));
        }

        return rows.OrderByDescending(x => x.v.VarianceDate).ThenByDescending(x => x.v.CreatedAt)
            .Select(x => new PriceVarianceRow(x.v.Id, x.v.VarianceDate, x.v.VariantId, x.Sku, x.Name, x.v.GoodsReceiptId, x.Receipt, x.v.SupplierInvoiceId, x.v.SupplierCreditNoteId,
                x.Source, x.v.Quantity, x.v.StockQuantity, x.v.UnitDifference, x.v.StockAdjustment, x.v.Amount, x.v.AverageCostBefore, x.v.AverageCostAfter))
            .ToPageAsync(q.Page, ct);
    }
}
