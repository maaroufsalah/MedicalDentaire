using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using static MedicalDentaire.IntegrationTests.Core.Api;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>
/// Validated documents, closed cash sessions and stock movements cannot be changed nor deleted: the API refuses (4xx)
/// and so does the database (triggers), while the legitimate transitions after validation still work.
/// </summary>
[Collection(CoreCollection.Name)]
public sealed class ImmutabilityTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task Refused(Task<HttpResponseMessage> call, string what)
    {
        var response = await call;
        response.StatusCode.IsClientError().Should().BeTrue($"{what} must be refused, got {(int)response.StatusCode} {await response.Content.ReadAsStringAsync(Ct)}");
    }

    [Fact]
    public async Task An_issued_invoice_and_its_credit_note_are_frozen_but_still_get_paid_and_credited()
    {
        var api = new Api(await factory.LoginAsync());
        var (variant, _) = await api.NewProductAsync("IM-INV");
        var customer = await api.NewCustomerAsync("Cabinet figé");
        var draft = await api.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 2m, unitPriceHt = 100m, discountPercent = 0m } } });
        var id = G(draft, "id");
        var invoice = await api.Post($"/api/sales/invoices/{id}/issue");
        var line = G(Items(invoice).Single(), "id");

        await Refused(api.Client.PutAsJsonAsync($"/api/sales/invoices/{id}", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 9m, unitPriceHt = 1m, discountPercent = 0m } } }, Ct), "editing an issued invoice");
        await Refused(api.Client.DeleteAsync($"/api/sales/invoices/{id}", Ct), "deleting an issued invoice");
        await Refused(api.RawPost($"/api/sales/invoices/{id}/issue"), "issuing twice");

        await CoreDb.ExpectRefusedAsync(factory, "UPDATE invoices SET total_ttc = 1 WHERE id = @p0", id);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE invoice_lines SET quantity = 9 WHERE id = @p0", line);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM invoice_lines WHERE id = @p0", line);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM invoices WHERE id = @p0", id);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE invoices SET status = 'Draft' WHERE id = @p0", id);

        // Legitimate changes after issue: payment status, credited quantities and amounts.
        await api.Post("/api/payments/in", new { customerId = customer, method = "Transfer", amount = 50m, paymentDate = Today, reference = "VIR-IM" });
        var credit = await api.Post("/api/sales/credit-notes", new { invoiceId = id, reason = "Retour", restock = false, lines = new[] { new { invoiceLineId = line, quantity = 1m } } });
        var creditId = G(credit, "id");
        var issued = await api.Post($"/api/sales/credit-notes/{creditId}/issue");
        S(await api.Get($"/api/sales/invoices/{id}"), "status").Should().Be("PartiallyPaid");
        await Refused(api.RawPost($"/api/sales/credit-notes/{creditId}/issue"), "issuing a credit note twice");
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE credit_notes SET total_ttc = 0 WHERE id = @p0", creditId);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE credit_note_line SET quantity = 2 WHERE credit_note_id = @p0", creditId);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM credit_notes WHERE id = @p0", creditId);
        D(issued, "totalTtc").Should().BeGreaterThan(0);

        // The application itself (EF) still writes the allowed columns: the remaining balance is paid in full.
        var balance = D(await api.Get($"/api/sales/invoices/{id}"), "balance");
        await api.Post("/api/payments/in", new { customerId = customer, method = "Transfer", amount = balance, paymentDate = Today, reference = "VIR-IM2" });
        S(await api.Get($"/api/sales/invoices/{id}"), "status").Should().Be("Paid");
    }

    [Fact]
    public async Task A_validated_receipt_and_supplier_invoice_are_frozen_but_can_still_be_invoiced_returned_and_paid()
    {
        var api = new Api(await factory.LoginAsync());
        var (main, _) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("IM-REC");
        var supplier = await api.NewSupplierAsync("Fournisseur figé");
        var receipt = await api.Post("/api/purchasing/receipts", new { supplierId = supplier, warehouseId = main });
        var id = G(receipt, "id");
        var lot = "IM-" + sku;
        var scanned = await api.Post($"/api/purchasing/receipts/{id}/scan", new { variantId = variant, quantity = 4m, lotNumber = lot, expiryDate = "2030-12-31" });
        var line = Items(scanned).Single();
        await api.Post($"/api/purchasing/receipts/{id}/validate");

        await Refused(api.RawPost($"/api/purchasing/receipts/{id}/scan", new { variantId = variant, quantity = 1m, lotNumber = lot }), "scanning into a validated receipt");
        await Refused(api.Client.PutAsJsonAsync($"/api/purchasing/receipts/{id}/lines/{G(line, "id")}", new
        {
            receivedQuantity = 9m, rejectedQuantity = 0m, lotNumber = lot, expiryDate = "2030-12-31", locationId = G(line, "locationId"), discrepancyType = "None", unitCost = 1m,
        }, Ct), "editing a validated receipt line");
        await Refused(api.Client.DeleteAsync($"/api/purchasing/receipts/{id}/lines/{G(line, "id")}", Ct), "deleting a validated receipt line");
        await Refused(api.RawPost($"/api/purchasing/receipts/{id}/validate"), "validating twice");
        await Refused(api.RawPost($"/api/purchasing/receipts/{id}/cancel"), "cancelling a validated receipt");
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE goods_receipt_lines SET received_quantity = 9 WHERE goods_receipt_id = @p0", id);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE goods_receipts SET warehouse_id = gen_random_uuid() WHERE id = @p0", id);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM goods_receipts WHERE id = @p0", id);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE stock_movements SET quantity = 999 WHERE source_document_id = @p0", id);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM stock_movements WHERE source_document_id = @p0", id);

        // Still allowed after validation: invoicing (invoiced quantity), paying, returning.
        var invoice = await api.Post("/api/purchasing/invoices/from-receipts", new { receiptIds = new[] { id } });
        var invoiceId = G(invoice, "id");
        var validated = await api.Post($"/api/purchasing/invoices/{invoiceId}/validate");
        await Refused(api.Client.PutAsJsonAsync($"/api/purchasing/invoices/{invoiceId}", new
        {
            supplierId = supplier, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 4m, unitPriceHt = 1m, discountPercent = 0m } },
        }, Ct), "editing a validated supplier invoice");
        await Refused(api.RawPost($"/api/purchasing/invoices/{invoiceId}/validate"), "validating a supplier invoice twice");
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE supplier_invoices SET total_ttc = 1 WHERE id = @p0", invoiceId);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE supplier_invoice_line SET unit_price_ht = 1 WHERE supplier_invoice_id = @p0", invoiceId);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM supplier_invoices WHERE id = @p0", invoiceId);

        await api.Post("/api/payments/out", new { supplierId = supplier, method = "Transfer", amount = D(validated, "totalTtc"), paymentDate = Today, reference = "VIR-IMF" });
        S(await api.Get($"/api/purchasing/invoices/{invoiceId}"), "status").Should().Be("Paid");
        var ret = await api.Post("/api/purchasing/returns", new
        {
            goodsReceiptId = id, reason = "Défaut", lines = new[] { new { goodsReceiptLineId = G(line, "id"), quantity = 1m, serials = Array.Empty<string>() } },
        });
        await api.Post($"/api/purchasing/returns/{G(ret, "id")}/validate");
        (await api.LevelAsync(sku)).OnHand.Should().Be(3);
    }

    [Fact]
    public async Task Validated_stock_operations_and_a_closed_cash_session_are_frozen()
    {
        var api = new Api(await factory.LoginAsync());
        var (main, shelf) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("IM-STK");
        var adjustment = await api.AdjustAsync(main, shelf, variant, 3, "IM-" + sku, new DateOnly(2030, 12, 31));
        var adjustmentId = G(adjustment, "id");
        await Refused(api.Client.PutAsJsonAsync($"/api/stock/adjustments/{adjustmentId}", new
        {
            warehouseId = main, date = Today, reason = "Modif", status = "Draft",
            lines = new[] { new { variantId = variant, locationId = shelf, lotNumber = "IM-" + sku, expiryDate = new DateOnly(2030, 12, 31), quantity = 30m, serials = Array.Empty<string>() } },
        }, Ct), "editing a validated adjustment");
        await Refused(api.RawPost($"/api/stock/adjustments/{adjustmentId}/validate"), "validating an adjustment twice");
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE stock_adjustment_line SET quantity = 30 WHERE adjustment_id = @p0", adjustmentId);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM stock_adjustments WHERE id = @p0", adjustmentId);
        (await api.LevelAsync(sku)).OnHand.Should().Be(3);

        var code = "IMC-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var register = await api.Post("/api/cash/registers", new { code, name = "Caisse " + code, warehouseId = main, isActive = true });
        var session = await api.Post("/api/cash/sessions", new { cashRegisterId = G(register, "id"), openingFloat = 50m });
        var sessionId = G(session, "id");
        await api.Post($"/api/cash/sessions/{sessionId}/movements", new { type = "CashIn", amount = 20m, reason = "Appoint" });
        await api.Post($"/api/cash/sessions/{sessionId}/close", new { countedAmount = 70m });
        await Refused(api.RawPost($"/api/cash/sessions/{sessionId}/movements", new { type = "CashOut", amount = 10m, reason = "Après clôture" }), "a movement in a closed session");
        await Refused(api.RawPost($"/api/cash/sessions/{sessionId}/close", new { countedAmount = 0m }), "closing twice");
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE cash_sessions SET counted_amount = 0 WHERE id = @p0", sessionId);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE cash_sessions SET status = 'Open' WHERE id = @p0", sessionId);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM cash_sessions WHERE id = @p0", sessionId);
        await CoreDb.ExpectRefusedAsync(factory, "UPDATE cash_movements SET amount = 1 WHERE cash_session_id = @p0", sessionId);
        await CoreDb.ExpectRefusedAsync(factory, "DELETE FROM cash_movements WHERE cash_session_id = @p0", sessionId);
        await CoreDb.ExpectRefusedAsync(factory,
            "INSERT INTO cash_movements (id, tenant_id, cash_session_id, type, amount, reason, at, created_at) SELECT gen_random_uuid(), tenant_id, id, 'CashIn', 5, 'x', now(), now() FROM cash_sessions WHERE id = @p0",
            sessionId);
        D(await api.Get($"/api/cash/sessions/{sessionId}"), "expectedAmount").Should().Be(70m);
    }

    [Fact]
    public void The_stock_journal_has_no_write_route()
    {
        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("api/stock/movements", StringComparison.OrdinalIgnoreCase) == true
                        || e.RoutePattern.RawText?.StartsWith("/api/stock/movements", StringComparison.OrdinalIgnoreCase) == true)
            .SelectMany(e => e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()?.HttpMethods ?? [])
            .ToList();
        routes.Should().NotBeEmpty();
        // The only POST is the Excel export of rows already on screen (no data written).
        routes.Should().OnlyContain(m => m == "GET" || m == "POST");
        routes.Should().NotContain(["PUT", "DELETE", "PATCH"]);
    }
}
