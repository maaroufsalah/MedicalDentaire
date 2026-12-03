using MedicalDentaire.Application.Payments;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Sales;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    /// <summary>A few sales through the real flow so the dashboard, balances and recall screens have data.</summary>
    private async partial Task SeedSalesAsync(CancellationToken cancellationToken)
    {
        var ct = cancellationToken;
        await SeedCashRegisterAsync(ct);
        if (await db.SalesOrders.AnyAsync(ct)) return;
        var mainWarehouse = await db.Warehouses.FirstAsync(w => w.IsDefault, ct);
        var customers = await db.Customers.Where(c => c.Code != "COMPTOIR").OrderBy(c => c.Code).ToListAsync(ct);
        var variants = await db.Variants.Include(v => v.Product).Where(v => !v.Product!.TrackSerials).OrderBy(v => v.Sku).ToListAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        for (var i = 0; i < 6; i++)
        {
            var customer = customers[i % customers.Count];
            var picks = variants.Skip(i * 2 % variants.Count).Take(3).ToList();
            var lines = new List<LineInput>();
            foreach (var v in picks)
            {
                var price = await dispatcher.Query(new GetCustomerPrice(customer.Id, v.Id, 2 + i), ct);
                lines.Add(new LineInput(null, v.Id, 2 + i, price.UnitPriceHt, i % 3 == 0 ? 5 : 0));
            }

            var order = await dispatcher.Send(new SaveSalesOrder(null, customer.Id, mainWarehouse.Id, today.AddDays(-12 + (i * 2)), null, lines), ct);
            await dispatcher.Send(new ConfirmSalesOrder(order.Id), ct);
            if (i == 5) continue; // one order left to deliver

            var delivery = await dispatcher.Send(new CreateDelivery(order.Id), ct);
            await dispatcher.Send(new ValidateDelivery(delivery.Id), ct);
            if (i == 4) continue; // one delivery left to invoice

            var invoice = await dispatcher.Send(new CreateInvoiceFromDeliveries([delivery.Id]), ct);
            invoice = await dispatcher.Send(new IssueInvoice(invoice.Id), ct);
            if (i % 2 == 0)
            {
                await dispatcher.Send(new RecordPayment(PaymentDirection.In, customer.Id, null, i == 0 ? PaymentMethod.Transfer : PaymentMethod.Cheque,
                    i == 2 ? Math.Round(invoice.TotalTtc / 2, 2) : invoice.TotalTtc, today, "REF-" + (1000 + i), i == 0 ? null : today.AddDays(30), null, null), ct);
            }
        }

        var quoteCustomer = customers.First(c => c.Type == CustomerType.Clinic);
        var quoteLines = new List<LineInput>();
        foreach (var v in variants.Take(4))
        {
            quoteLines.Add(new LineInput(null, v.Id, 10, (await dispatcher.Query(new GetCustomerPrice(quoteCustomer.Id, v.Id, 10), ct)).UnitPriceHt, 0));
        }

        var quote = await dispatcher.Send(new SaveQuote(null, quoteCustomer.Id, today, today.AddDays(30), "Devis annuel consommables", quoteLines), ct);
        await dispatcher.Send(new ChangeQuoteStatus(quote.Id, QuoteStatus.Sent), ct);
    }

    /// <summary>Counter cash register CAISSE-1 on the default warehouse.</summary>
    private async Task SeedCashRegisterAsync(CancellationToken ct)
    {
        if (await db.CashRegisters.AnyAsync(ct)) return;
        var warehouse = await db.Warehouses.FirstAsync(w => w.IsDefault, ct);
        db.CashRegisters.Add(new CashRegister { Code = "CAISSE-1", Name = "Caisse comptoir", WarehouseId = warehouse.Id });
        await db.SaveChangesAsync(ct);
    }
}
