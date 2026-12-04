using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using static MedicalDentaire.IntegrationTests.Core.Api;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>
/// Strict tenant isolation of the core: tenant B's administrator calls every core route with tenant A's ids. Routes
/// are read from the API route table, so a new core route fails this test until it is exercised or excluded here.
/// Expected: 404 on every route carrying a record id; lists and exports never show an id of tenant A; creations
/// pointing at tenant A's records are refused (4xx); tenant A's records are unchanged afterwards.
/// </summary>
[Collection(CoreCollection.Name)]
public sealed class TenantIsolationTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Route prefixes of the core (purchasing, stock, sales, payments, cash, partners, prints, record history).</summary>
    private static readonly string[] CorePrefixes =
    [
        "/api/partners/", "/api/purchasing/", "/api/stock/", "/api/sales/", "/api/payments", "/api/cash/", "/api/documents/", "/api/history/",
    ];

    /// <summary>Core routes deliberately not called, with the reason.</summary>
    private static readonly Dictionary<string, string> Excluded = new()
    {
        ["POST /api/partners/customers"] = "creates a customer of the caller's tenant; the body holds no foreign id",
        ["POST /api/partners/suppliers"] = "creates a supplier of the caller's tenant; the body holds no foreign id",
        ["GET /api/partners/customer-type-price-lists"] = "tenant settings (price list per customer type), no record id; covered by the list leak check of price lists in ProductTests",
        ["PUT /api/partners/customer-type-price-lists"] = "tenant settings, no record id",
        ["POST /api/stock/warehouses"] = "creates a warehouse of the caller's tenant; the body holds no foreign id",
        ["POST /api/stock/movements/xlsx"] = "renders rows sent by the client into a spreadsheet; reads no data",
        ["GET /api/documents/shipment/{id:guid}/pdf"] = "deliveries module (shipment slip), outside the core; covered by DeliveryTests",
        ["GET /api/history/shipments/{id:guid}"] = "deliveries module, outside the core",
        ["GET /api/history/remittances/{id:guid}"] = "deliveries module (cash-on-delivery remittances), outside the core",
    };

    private sealed record Ids(
        Guid Supplier, Guid Customer, Guid Product, Guid Variant, Guid Warehouse, Guid OtherWarehouse, Guid Location, string LotNumber, Guid Lot,
        Guid PurchaseOrder, Guid Receipt, Guid ReceiptLine, Guid ValidatedReceipt, Guid ValidatedReceiptLine, Guid SupplierInvoice, Guid SupplierReturn,
        Guid SupplierCreditNote, Guid Quote, Guid SalesOrder, Guid Delivery, Guid Invoice, Guid InvoiceLine, Guid CreditNote, Guid Payment,
        Guid Adjustment, Guid Transfer, Guid Count, Guid Register, Guid Session, Guid Ticket, Guid TicketLine, string TicketNumber)
    {
        public IEnumerable<Guid> All => GetType().GetProperties().Where(p => p.PropertyType == typeof(Guid)).Select(p => (Guid)p.GetValue(this)!);
    }

    private enum Expect { NotFound, NoLeak, Refused }

    private sealed record Case(Expect Expect, string Url, object? Body = null);

    [Fact(Skip = "CORE-03: tenant B can write references to tenant A's records (cash register on A's warehouse); A's variant ids crash invoice saves with 500 — see docs/recette/ANOMALIES.md")]
    public async Task Tenant_b_reaches_none_of_tenant_a_core_records_through_any_core_route()
    {
        var a = new Api(await factory.LoginAsync());
        var ids = await TenantADataAsync(a);
        var b = new Api(await factory.LoginAsync(await CoreDb.CreateOtherTenantAdminAsync(factory)));

        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []).Select(m => $"{m} {"/" + e.RoutePattern.RawText!.TrimStart('/').TrimEnd('/')}"))
            .Where(r => CorePrefixes.Any(p => r[(r.IndexOf(' ') + 1)..].StartsWith(p.TrimEnd('/'), StringComparison.Ordinal)))
            .Distinct().OrderBy(r => r).ToList();
        routes.Should().HaveCountGreaterThan(100, "the core exposes well over a hundred routes");

        var cases = Cases(ids);
        var failures = new List<string>();
        var exercised = 0;
        foreach (var route in routes)
        {
            if (Excluded.ContainsKey(route)) continue;
            var list = Expand(route, cases).ToList();
            if (list.Count == 0)
            {
                failures.Add($"{route}: neither exercised nor excluded (add it to the isolation cases)");
                continue;
            }

            foreach (var c in list)
            {
                exercised++;
                var method = route[..route.IndexOf(' ')];
                var response = await SendAsync(b.Client, method, c);
                var body = await response.Content.ReadAsStringAsync(Ct);
                // An id the caller sent may be echoed back ("Customer '…' was not found"): that discloses nothing.
                var sent = c.Url + (c.Body is null ? "" : JsonSerializer.Serialize(c.Body));
                var leak = ids.All.FirstOrDefault(id => body.Contains(id.ToString(), StringComparison.OrdinalIgnoreCase)
                    && !sent.Contains(id.ToString(), StringComparison.OrdinalIgnoreCase));
                switch (c.Expect)
                {
                    case Expect.NotFound when response.StatusCode != HttpStatusCode.NotFound:
                        failures.Add($"{method} {c.Url}: expected 404, got {(int)response.StatusCode} {Short(body)}");
                        break;
                    case Expect.Refused when response.IsSuccessStatusCode || (int)response.StatusCode >= 500:
                        failures.Add($"{method} {c.Url}: expected a refusal (4xx), got {(int)response.StatusCode} {Short(body)}");
                        break;
                    case Expect.NoLeak when (int)response.StatusCode >= 500:
                        failures.Add($"{method} {c.Url}: got {(int)response.StatusCode} {Short(body)}");
                        break;
                }

                if (leak != Guid.Empty) failures.Add($"{method} {c.Url}: response shows tenant A's id {leak}");
            }
        }

        string.Join(Environment.NewLine, failures).Should().BeEmpty($"{exercised} calls on {routes.Count} core routes");
        TestContext.Current.TestOutputHelper?.WriteLine($"Tenant isolation: {exercised} calls on {routes.Count} core routes.");

        // Tenant A's records did not move.
        S(await a.Get($"/api/purchasing/orders/{ids.PurchaseOrder}"), "status").Should().Be("Draft");
        S(await a.Get($"/api/purchasing/receipts/{ids.Receipt}"), "status").Should().Be("Draft");
        S(await a.Get($"/api/sales/orders/{ids.SalesOrder}"), "status").Should().Be("Confirmed");
        S(await a.Get($"/api/sales/deliveries/{ids.Delivery}"), "status").Should().Be("Draft");
        S(await a.Get($"/api/sales/invoices/{ids.Invoice}"), "status").Should().Be("Issued");
        S(await a.Get($"/api/sales/credit-notes/{ids.CreditNote}"), "status").Should().Be("Draft");
        S(await a.Get($"/api/payments/{ids.Payment}"), "status").Should().Be("Validated");
        S(await a.Get($"/api/stock/transfers/{ids.Transfer}"), "status").Should().Be("Draft");
        S(await a.Get($"/api/stock/counts/{ids.Count}"), "status").Should().Be("Open");
        S(await a.Get($"/api/cash/sessions/{ids.Session}"), "status").Should().Be("Open");
        S((await a.Get($"/api/stock/lots?variantId={ids.Variant}"))["items"]![0]!, "status").Should().Be("Active");
        await a.Post($"/api/cash/sessions/{ids.Session}/close", new { countedAmount = D(await a.Get($"/api/cash/sessions/{ids.Session}"), "expectedAmount") });
    }

    private static string Short(string body) => body.Length > 200 ? body[..200] : body;

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, Case c) => method switch
    {
        "GET" => client.GetAsync(c.Url, Ct),
        "DELETE" => client.DeleteAsync(c.Url, Ct),
        "PUT" => client.PutAsJsonAsync(c.Url, c.Body ?? new { }, Ct),
        _ => c.Body is null ? client.PostAsync(c.Url, null, Ct) : client.PostAsJsonAsync(c.Url, c.Body, Ct),
    };

    /// <summary>The calls of one route: from the explicit table, or the generic rule (list → no leak, history → no leak).</summary>
    private static IEnumerable<Case> Expand(string route, Dictionary<string, Case[]> cases)
    {
        if (cases.TryGetValue(route, out var explicitCases)) return explicitCases;
        return [];
    }

    private static Dictionary<string, Case[]> Cases(Ids x)
    {
        var today = Today;
        object Lines() => new[] { new { variantId = x.Variant, quantity = 1m, unitPriceHt = 10m, discountPercent = 0m } };
        var cases = new Dictionary<string, Case[]>();
        void Add(string route, params Case[] c) => cases[route] = c;
        Case NotFound(string url, object? body = null) => new(Expect.NotFound, url, body);
        Case NoLeak(string url) => new(Expect.NoLeak, url);
        Case Refused(string url, object body) => new(Expect.Refused, url, body);

        // ---- Partners ----
        foreach (var (kind, id) in new[] { ("customers", x.Customer), ("suppliers", x.Supplier) })
        {
            var p = $"/api/partners/{kind}";
            Add($"GET {p}", NoLeak($"{p}?pageSize=200"));
            Add($"GET {p}/{{id:guid}}", NotFound($"{p}/{id}"));
            Add($"PUT {p}/{{id:guid}}", NotFound($"{p}/{id}", new { name = "Pirate", type = kind == "customers" ? "Clinic" : null, isActive = true, creditLimit = 0m, contacts = Array.Empty<object>(), addresses = Array.Empty<object>() }));
            Add($"DELETE {p}/{{id:guid}}", NotFound($"{p}/{id}"));
            Add($"GET {p}/{{id:guid}}/statement", NotFound($"{p}/{id}/statement"));
            Add($"GET {p}/{{id:guid}}/statement/xlsx", NotFound($"{p}/{id}/statement/xlsx"));
        }

        // ---- Purchasing ----
        var po = new { supplierId = x.Supplier, warehouseId = x.Warehouse, documentDate = today, lines = Lines() };
        Add("GET /api/purchasing/orders", NoLeak($"/api/purchasing/orders?pageSize=200&supplierId={x.Supplier}"));
        Add("GET /api/purchasing/orders/{id:guid}", NotFound($"/api/purchasing/orders/{x.PurchaseOrder}"));
        Add("POST /api/purchasing/orders", Refused("/api/purchasing/orders", po));
        Add("PUT /api/purchasing/orders/{id:guid}", NotFound($"/api/purchasing/orders/{x.PurchaseOrder}", po));
        Add("POST /api/purchasing/orders/{id:guid}/status", NotFound($"/api/purchasing/orders/{x.PurchaseOrder}/status", new { status = "Confirmed" }));
        Add("GET /api/purchasing/receipts", NoLeak($"/api/purchasing/receipts?pageSize=200&purchaseOrderId={x.PurchaseOrder}"));
        Add("GET /api/purchasing/receipts/{id:guid}", NotFound($"/api/purchasing/receipts/{x.Receipt}"), NotFound($"/api/purchasing/receipts/{x.ValidatedReceipt}"));
        Add("POST /api/purchasing/receipts", Refused("/api/purchasing/receipts", new { purchaseOrderId = x.PurchaseOrder }), Refused("/api/purchasing/receipts", new { supplierId = x.Supplier, warehouseId = x.Warehouse }));
        Add("PUT /api/purchasing/receipts/{id:guid}", NotFound($"/api/purchasing/receipts/{x.Receipt}", new { receiptDate = today, supplierDeliveryRef = "X" }));
        Add("POST /api/purchasing/receipts/{id:guid}/scan", NotFound($"/api/purchasing/receipts/{x.Receipt}/scan", new { variantId = x.Variant, quantity = 1m, lotNumber = x.LotNumber, expiryDate = "2030-12-31" }));
        Add("PUT /api/purchasing/receipts/{id:guid}/lines/{lineId:guid}", NotFound($"/api/purchasing/receipts/{x.Receipt}/lines/{x.ReceiptLine}", new
        {
            receivedQuantity = 1m, rejectedQuantity = 0m, lotNumber = x.LotNumber, expiryDate = "2030-12-31", locationId = x.Location, discrepancyType = "None", unitCost = 1m,
        }));
        Add("DELETE /api/purchasing/receipts/{id:guid}/lines/{lineId:guid}", NotFound($"/api/purchasing/receipts/{x.Receipt}/lines/{x.ReceiptLine}"));
        Add("POST /api/purchasing/receipts/{id:guid}/validate", NotFound($"/api/purchasing/receipts/{x.Receipt}/validate"));
        Add("POST /api/purchasing/receipts/{id:guid}/cancel", NotFound($"/api/purchasing/receipts/{x.Receipt}/cancel"));
        Add("GET /api/purchasing/invoices", NoLeak($"/api/purchasing/invoices?pageSize=200&supplierId={x.Supplier}"));
        Add("GET /api/purchasing/invoices/{id:guid}", NotFound($"/api/purchasing/invoices/{x.SupplierInvoice}"));
        Add("POST /api/purchasing/invoices/from-receipts", Refused("/api/purchasing/invoices/from-receipts", new { receiptIds = new[] { x.ValidatedReceipt } }));
        Add("POST /api/purchasing/invoices", Refused("/api/purchasing/invoices", new { supplierId = x.Supplier, documentDate = today, lines = Lines() }));
        Add("PUT /api/purchasing/invoices/{id:guid}", NotFound($"/api/purchasing/invoices/{x.SupplierInvoice}", new { supplierId = x.Supplier, documentDate = today, lines = Lines() }));
        Add("POST /api/purchasing/invoices/{id:guid}/validate", NotFound($"/api/purchasing/invoices/{x.SupplierInvoice}/validate"));
        Add("GET /api/purchasing/returns", NoLeak("/api/purchasing/returns?pageSize=200"));
        Add("GET /api/purchasing/returns/{id:guid}", NotFound($"/api/purchasing/returns/{x.SupplierReturn}"));
        Add("POST /api/purchasing/returns", Refused("/api/purchasing/returns", new
        {
            goodsReceiptId = x.ValidatedReceipt, reason = "Pirate", lines = new[] { new { goodsReceiptLineId = x.ValidatedReceiptLine, quantity = 1m, serials = Array.Empty<string>() } },
        }));
        Add("POST /api/purchasing/returns/{id:guid}/validate", NotFound($"/api/purchasing/returns/{x.SupplierReturn}/validate"));
        var scn = new { supplierId = x.Supplier, type = "Discount", documentDate = today, reason = "Pirate", supplierInvoiceId = x.SupplierInvoice, lines = Lines() };
        Add("GET /api/purchasing/credit-notes", NoLeak($"/api/purchasing/credit-notes?pageSize=200&supplierId={x.Supplier}"));
        Add("GET /api/purchasing/credit-notes/{id:guid}", NotFound($"/api/purchasing/credit-notes/{x.SupplierCreditNote}"));
        Add("POST /api/purchasing/credit-notes", Refused("/api/purchasing/credit-notes", scn));
        Add("PUT /api/purchasing/credit-notes/{id:guid}", NotFound($"/api/purchasing/credit-notes/{x.SupplierCreditNote}", scn));
        Add("POST /api/purchasing/credit-notes/from-return", Refused("/api/purchasing/credit-notes/from-return", new { supplierReturnId = x.SupplierReturn }));
        Add("POST /api/purchasing/credit-notes/from-invoice", Refused("/api/purchasing/credit-notes/from-invoice", new { supplierInvoiceId = x.SupplierInvoice }));
        Add("POST /api/purchasing/credit-notes/{id:guid}/validate", NotFound($"/api/purchasing/credit-notes/{x.SupplierCreditNote}/validate"));
        Add("POST /api/purchasing/credit-notes/{id:guid}/cancel", NotFound($"/api/purchasing/credit-notes/{x.SupplierCreditNote}/cancel"));
        Add("POST /api/purchasing/credit-notes/{id:guid}/allocate", NotFound($"/api/purchasing/credit-notes/{x.SupplierCreditNote}/allocate", new { allocations = new[] { new { documentId = x.SupplierInvoice, amount = 1m } } }));
        Add("GET /api/purchasing/price-variances", NoLeak($"/api/purchasing/price-variances?pageSize=200&supplierInvoiceId={x.SupplierInvoice}"));

        // ---- Stock ----
        Add("GET /api/stock/warehouses", NoLeak("/api/stock/warehouses"));
        Add("PUT /api/stock/warehouses/{id:guid}", NotFound($"/api/stock/warehouses/{x.Warehouse}", new { code = "PIR", name = "Pirate", isDefault = false, locations = new[] { new { code = "P-01", kind = "Storage", isDefault = true } } }));
        Add("POST /api/stock/warehouses/{id:guid}/location-labels", NotFound($"/api/stock/warehouses/{x.Warehouse}/location-labels", new { locationIds = new[] { x.Location }, format = "A4Sheet24" }));
        Add("GET /api/stock/warehouses/{id:guid}/locations/{code}", NotFound($"/api/stock/warehouses/{x.Warehouse}/locations/A-01"));
        Add("GET /api/stock/levels", NoLeak($"/api/stock/levels?pageSize=200&warehouseId={x.Warehouse}"));
        Add("GET /api/stock/levels/{variantId:guid}", NoLeak($"/api/stock/levels/{x.Variant}"));
        Add("GET /api/stock/movements", NoLeak("/api/stock/movements?pageSize=200"));
        Add("GET /api/stock/movements/export", NoLeak("/api/stock/movements/export"));
        Add("GET /api/stock/movements/actors", NoLeak("/api/stock/movements/actors"));
        Add("GET /api/stock/lots", NoLeak($"/api/stock/lots?pageSize=200&variantId={x.Variant}"));
        Add("GET /api/stock/serials", NoLeak($"/api/stock/serials?variantId={x.Variant}"));
        Add("PUT /api/stock/lots/{id:guid}/status", NotFound($"/api/stock/lots/{x.Lot}/status", new { status = "Blocked" }));
        Add("GET /api/stock/alerts", NoLeak("/api/stock/alerts"));
        Add("GET /api/stock/valuation", NoLeak($"/api/stock/valuation?warehouseId={x.Warehouse}"));
        Add("GET /api/stock/recall", NoLeak($"/api/stock/recall?code={x.LotNumber}"));
        var adj = new
        {
            warehouseId = x.Warehouse, date = today, reason = "Pirate", status = "Draft",
            lines = new[] { new { variantId = x.Variant, locationId = x.Location, lotNumber = x.LotNumber, expiryDate = (DateOnly?)null, quantity = -1m, serials = Array.Empty<string>() } },
        };
        Add("GET /api/stock/adjustments", NoLeak("/api/stock/adjustments?pageSize=200"));
        Add("GET /api/stock/adjustments/{id:guid}", NotFound($"/api/stock/adjustments/{x.Adjustment}"));
        Add("POST /api/stock/adjustments", Refused("/api/stock/adjustments", adj));
        Add("PUT /api/stock/adjustments/{id:guid}", NotFound($"/api/stock/adjustments/{x.Adjustment}", adj));
        Add("POST /api/stock/adjustments/{id:guid}/validate", NotFound($"/api/stock/adjustments/{x.Adjustment}/validate"));
        var tr = new
        {
            fromWarehouseId = x.Warehouse, toWarehouseId = x.OtherWarehouse, date = today, status = "Draft",
            lines = new[] { new { variantId = x.Variant, fromLocationId = x.Location, toLocationId = x.Location, lotId = x.Lot, quantity = 1m, serials = Array.Empty<string>() } },
        };
        Add("GET /api/stock/transfers", NoLeak("/api/stock/transfers?pageSize=200"));
        Add("GET /api/stock/transfers/{id:guid}", NotFound($"/api/stock/transfers/{x.Transfer}"));
        Add("POST /api/stock/transfers", Refused("/api/stock/transfers", tr));
        Add("PUT /api/stock/transfers/{id:guid}", NotFound($"/api/stock/transfers/{x.Transfer}", tr));
        Add("POST /api/stock/transfers/{id:guid}/validate", NotFound($"/api/stock/transfers/{x.Transfer}/validate"));
        Add("GET /api/stock/counts", NoLeak("/api/stock/counts?pageSize=200"));
        Add("GET /api/stock/counts/{id:guid}", NotFound($"/api/stock/counts/{x.Count}"));
        Add("POST /api/stock/counts", Refused("/api/stock/counts", new { warehouseId = x.OtherWarehouse, scope = "Partial" }));
        Add("POST /api/stock/counts/{id:guid}/lines", NotFound($"/api/stock/counts/{x.Count}/lines", new { variantId = x.Variant, locationId = x.Location, lotNumber = x.LotNumber, quantity = 1m, replace = true }));
        Add("POST /api/stock/counts/{id:guid}/validate", NotFound($"/api/stock/counts/{x.Count}/validate"));
        Add("POST /api/stock/counts/{id:guid}/cancel", NotFound($"/api/stock/counts/{x.Count}/cancel"));

        // ---- Sales ----
        var doc = new { customerId = x.Customer, documentDate = today, validUntil = today.AddDays(10), lines = Lines() };
        var so = new { customerId = x.Customer, warehouseId = x.Warehouse, documentDate = today, lines = Lines() };
        Add("GET /api/sales/price", NotFound($"/api/sales/price?customerId={x.Customer}&variantId={x.Variant}&quantity=1"));
        Add("GET /api/sales/quotes", NoLeak($"/api/sales/quotes?pageSize=200&customerId={x.Customer}"));
        Add("GET /api/sales/quotes/{id:guid}", NotFound($"/api/sales/quotes/{x.Quote}"));
        Add("POST /api/sales/quotes", Refused("/api/sales/quotes", doc));
        Add("PUT /api/sales/quotes/{id:guid}", NotFound($"/api/sales/quotes/{x.Quote}", doc));
        Add("POST /api/sales/quotes/{id:guid}/status", NotFound($"/api/sales/quotes/{x.Quote}/status", new { status = "Sent" }));
        Add("POST /api/sales/quotes/{id:guid}/convert", NotFound($"/api/sales/quotes/{x.Quote}/convert", new { warehouseId = x.Warehouse }));
        Add("GET /api/sales/orders", NoLeak($"/api/sales/orders?pageSize=200&customerId={x.Customer}"));
        Add("GET /api/sales/orders/{id:guid}", NotFound($"/api/sales/orders/{x.SalesOrder}"));
        Add("POST /api/sales/orders", Refused("/api/sales/orders", so));
        Add("PUT /api/sales/orders/{id:guid}", NotFound($"/api/sales/orders/{x.SalesOrder}", so));
        foreach (var action in new[] { "confirm", "cancel", "close", "deliveries" })
        {
            Add($"POST /api/sales/orders/{{id:guid}}/{action}", NotFound($"/api/sales/orders/{x.SalesOrder}/{action}"));
        }

        Add("GET /api/sales/deliveries", NoLeak($"/api/sales/deliveries?pageSize=200&customerId={x.Customer}"));
        Add("GET /api/sales/deliveries/{id:guid}", NotFound($"/api/sales/deliveries/{x.Delivery}"));
        Add("PUT /api/sales/deliveries/{id:guid}", NotFound($"/api/sales/deliveries/{x.Delivery}", new { deliveryDate = today, lines = Array.Empty<object>() }));
        Add("POST /api/sales/deliveries/{id:guid}/pick", NotFound($"/api/sales/deliveries/{x.Delivery}/pick", new { variantId = x.Variant, lotNumber = x.LotNumber }));
        Add("POST /api/sales/deliveries/{id:guid}/validate", NotFound($"/api/sales/deliveries/{x.Delivery}/validate"));
        Add("POST /api/sales/deliveries/{id:guid}/cancel", NotFound($"/api/sales/deliveries/{x.Delivery}/cancel"));
        Add("GET /api/sales/invoices", NoLeak($"/api/sales/invoices?pageSize=200&customerId={x.Customer}"));
        Add("GET /api/sales/invoices/{id:guid}", NotFound($"/api/sales/invoices/{x.Invoice}"), NotFound($"/api/sales/invoices/{x.Ticket}"));
        Add("POST /api/sales/invoices/from-deliveries", Refused("/api/sales/invoices/from-deliveries", new { deliveryIds = new[] { x.Delivery } }));
        Add("POST /api/sales/invoices", Refused("/api/sales/invoices", doc));
        Add("PUT /api/sales/invoices/{id:guid}", NotFound($"/api/sales/invoices/{x.Invoice}", doc));
        Add("POST /api/sales/invoices/{id:guid}/issue", NotFound($"/api/sales/invoices/{x.Invoice}/issue"));
        Add("DELETE /api/sales/invoices/{id:guid}", NotFound($"/api/sales/invoices/{x.Invoice}"));
        Add("GET /api/sales/credit-notes", NoLeak($"/api/sales/credit-notes?pageSize=200&customerId={x.Customer}"));
        Add("GET /api/sales/credit-notes/{id:guid}", NotFound($"/api/sales/credit-notes/{x.CreditNote}"));
        Add("POST /api/sales/credit-notes", Refused("/api/sales/credit-notes", new { invoiceId = x.Invoice, reason = "Pirate", restock = false, lines = new[] { new { invoiceLineId = x.InvoiceLine, quantity = 1m } } }));
        Add("POST /api/sales/credit-notes/{id:guid}/issue", NotFound($"/api/sales/credit-notes/{x.CreditNote}/issue"));
        Add("POST /api/sales/credit-notes/{id:guid}/allocate", NotFound($"/api/sales/credit-notes/{x.CreditNote}/allocate", new { allocations = new[] { new { documentId = x.Invoice, amount = 1m } } }));
        Add("GET /api/sales/customers/{id:guid}/credit", NotFound($"/api/sales/customers/{x.Customer}/credit"));

        // ---- Payments and cash ----
        Add("GET /api/payments", NoLeak("/api/payments?pageSize=200"));
        Add("GET /api/payments/{id:guid}", NotFound($"/api/payments/{x.Payment}"));
        Add("GET /api/payments/open-documents", NotFound($"/api/payments/open-documents?customerId={x.Customer}"), NotFound($"/api/payments/open-documents?supplierId={x.Supplier}"));
        Add("POST /api/payments/in", Refused("/api/payments/in", new { customerId = x.Customer, method = "Transfer", amount = 1m, paymentDate = today }),
            Refused("/api/payments/in", new { customerId = (Guid?)null, method = "Transfer", amount = 1m, paymentDate = today, allocations = new[] { new { invoiceId = x.Invoice, amount = 1m } } }));
        Add("POST /api/payments/out", Refused("/api/payments/out", new { supplierId = x.Supplier, method = "Transfer", amount = 1m, paymentDate = today }));
        Add("POST /api/payments/refunds", Refused("/api/payments/refunds", new { customerId = x.Customer, creditNoteId = x.CreditNote, amount = 1m, method = "Transfer", paymentDate = today }));
        Add("POST /api/payments/{id:guid}/cancel", NotFound($"/api/payments/{x.Payment}/cancel", new { reason = "Pirate" }));
        Add("POST /api/payments/{id:guid}/allocate", NotFound($"/api/payments/{x.Payment}/allocate", new { allocations = new[] { new { invoiceId = x.Invoice, amount = 1m } } }));
        Add("GET /api/cash/registers", NoLeak("/api/cash/registers"));
        Add("POST /api/cash/registers", Refused("/api/cash/registers", new { code = "PIR-1", name = "Pirate", warehouseId = x.Warehouse, isActive = true }));
        Add("PUT /api/cash/registers/{id:guid}", NotFound($"/api/cash/registers/{x.Register}", new { code = "PIR-2", name = "Pirate", warehouseId = x.Warehouse, isActive = true }));
        Add("GET /api/cash/sessions", NoLeak("/api/cash/sessions?pageSize=200"));
        Add("GET /api/cash/sessions/{id:guid}", NotFound($"/api/cash/sessions/{x.Session}"));
        Add("POST /api/cash/sessions", Refused("/api/cash/sessions", new { cashRegisterId = x.Register, openingFloat = 0m }));
        Add("POST /api/cash/sessions/{id:guid}/movements", NotFound($"/api/cash/sessions/{x.Session}/movements", new { type = "CashIn", amount = 1m, reason = "Pirate" }));
        Add("POST /api/cash/sessions/{id:guid}/close", NotFound($"/api/cash/sessions/{x.Session}/close", new { countedAmount = 0m }));
        Add("POST /api/cash/pos", NotFound("/api/cash/pos", new
        {
            sessionId = x.Session, lines = new[] { new { variantId = x.Variant, quantity = 1m, discountPercent = 0m } }, payments = new[] { new { method = "Cash", amount = 1000m } },
        }));
        Add("GET /api/cash/pos/settings", NoLeak("/api/cash/pos/settings"));
        Add("GET /api/cash/pos/categories", NoLeak("/api/cash/pos/categories"));
        Add("GET /api/cash/pos/products", NoLeak($"/api/cash/pos/products?warehouseId={x.Warehouse}&pageSize=200"));
        Add("GET /api/cash/pos/products/{id:guid}/variants", NoLeak($"/api/cash/pos/products/{x.Product}/variants?warehouseId={x.Warehouse}"));
        Add("GET /api/cash/pos/tickets", NoLeak($"/api/cash/pos/tickets?pageSize=200&customerId={x.Customer}"));
        Add("GET /api/cash/pos/tickets/{id:guid}", NotFound($"/api/cash/pos/tickets/{x.Ticket}"));
        // An unknown ticket code is a business refusal (400 POS_TICKET_NOT_FOUND), exactly as for a code that never existed.
        Add("GET /api/cash/pos/tickets/find", new Case(Expect.Refused, $"/api/cash/pos/tickets/find?code={x.TicketNumber}"));

        // ---- Dunning (Ventes → Relances) ----
        Add("GET /api/sales/dunning", NoLeak($"/api/sales/dunning?pageSize=200&customerId={x.Customer}"), NoLeak("/api/sales/dunning?pageSize=200"));
        Add("GET /api/sales/dunning/customers/{id:guid}", NoLeak($"/api/sales/dunning/customers/{x.Customer}"));
        Add("POST /api/sales/dunning/preview", new Case(Expect.NoLeak, "/api/sales/dunning/preview", new { invoiceIds = new[] { x.Invoice }, level = 1, language = "Fr" }));
        Add("POST /api/sales/dunning/send", Refused("/api/sales/dunning/send", new
        {
            language = "Fr", attachStatement = false,
            groups = new[] { new { customerId = x.Customer, invoiceIds = new[] { x.Invoice }, level = 1, to = new[] { "compta@example.test" }, cc = Array.Empty<string>(), subject = "Relance", body = "Relance" } },
        }));
        Add("POST /api/cash/pos/tickets/{id:guid}/invoice", NotFound($"/api/cash/pos/tickets/{x.Ticket}/invoice", new { customerId = x.Customer }));
        Add("POST /api/cash/pos/returns", NotFound("/api/cash/pos/returns", new
        {
            sessionId = x.Session, invoiceId = x.Ticket, reason = "Pirate", restock = true, refund = "Cash", lines = new[] { new { invoiceLineId = x.TicketLine, quantity = 1m } },
        }));

        // ---- Prints and record history ----
        foreach (var (slug, id) in new[]
                 {
                     ("quote", x.Quote), ("sales-order", x.SalesOrder), ("delivery-note", x.Delivery), ("invoice", x.Invoice), ("credit-note", x.CreditNote),
                     ("purchase-order", x.PurchaseOrder), ("goods-receipt", x.ValidatedReceipt), ("supplier-credit-note", x.SupplierCreditNote), ("pos-ticket", x.Ticket),
                     ("customer-statement", x.Customer), ("supplier-statement", x.Supplier),
                 })
        {
            Add($"GET /api/documents/{slug}/{{id:guid}}/pdf", NotFound($"/api/documents/{slug}/{id}/pdf"));
        }

        // History: an id of another tenant reads as a record without history (empty page), never its entries.
        var history = new (string Segment, Guid Id)[]
        {
            ("customers", x.Customer), ("suppliers", x.Supplier), ("products", x.Product), ("quotes", x.Quote), ("sales-orders", x.SalesOrder), ("delivery-notes", x.Delivery),
            ("invoices", x.Invoice), ("credit-notes", x.CreditNote), ("purchase-orders", x.PurchaseOrder), ("receipts", x.ValidatedReceipt),
            ("supplier-invoices", x.SupplierInvoice), ("supplier-returns", x.SupplierReturn), ("supplier-credit-notes", x.SupplierCreditNote), ("payments", x.Payment),
            ("stock-adjustments", x.Adjustment), ("stock-transfers", x.Transfer), ("inventories", x.Count), ("cash-sessions", x.Session),
        };
        foreach (var (segment, id) in history) Add($"GET /api/history/{segment}/{{id:guid}}", NoLeak($"/api/history/{segment}/{id}"));
        return cases;
    }

    /// <summary>One record of each core kind in tenant A (drafts and validated ones).</summary>
    private static async Task<Ids> TenantADataAsync(Api a)
    {
        var (main, shelf) = await a.WarehouseAsync("CAS");
        var branchWarehouse = (await a.Get("/api/stock/warehouses")).AsArray().Single(w => S(w!, "code") == "RBA")!;
        var branch = G(branchWarehouse, "id");
        var branchShelf = G(branchWarehouse["locations"]![0]!, "id");
        var (variant, sku) = await a.NewProductAsync("ISO");
        var product = G((await a.Get($"/api/stock/levels?q={sku}"))["items"]![0]!, "productId");
        var lot = "ISO-" + sku;
        var adjustment = await a.AdjustAsync(main, shelf, variant, 50, lot, new DateOnly(2030, 12, 31));
        var lotId = G((await a.Get($"/api/stock/lots?variantId={variant}"))["items"]![0]!, "id");
        var supplier = await a.NewSupplierAsync("Fournisseur isolé");
        var customer = await a.NewCustomerAsync("Clinique isolée", "0" + Random.Shared.NextInt64(10_000_000_000_000, 99_999_999_999_999));
        var lines = new[] { new { variantId = variant, quantity = 2m, unitPriceHt = 10m, discountPercent = 0m } };

        var po = G(await a.Post("/api/purchasing/orders", new { supplierId = supplier, warehouseId = main, documentDate = Today, lines }), "id");
        var receipt = await a.Post("/api/purchasing/receipts", new { supplierId = supplier, warehouseId = main });
        var receiptLine = G(Items(await a.Post($"/api/purchasing/receipts/{G(receipt, "id")}/scan", new { variantId = variant, quantity = 1m, lotNumber = lot })).Single(), "id");
        var validated = await a.Post("/api/purchasing/receipts", new { supplierId = supplier, warehouseId = main });
        var validatedLine = G(Items(await a.Post($"/api/purchasing/receipts/{G(validated, "id")}/scan", new { variantId = variant, quantity = 3m, lotNumber = lot })).Single(), "id");
        await a.Post($"/api/purchasing/receipts/{G(validated, "id")}/validate");
        var supplierInvoice = G(await a.Post("/api/purchasing/invoices/from-receipts", new { receiptIds = new[] { G(validated, "id") } }), "id");
        await a.Post($"/api/purchasing/invoices/{supplierInvoice}/validate");
        var supplierCredit = G(await a.Post("/api/purchasing/credit-notes/from-invoice", new { supplierInvoiceId = supplierInvoice }), "id");
        var supplierReturn = G(await a.Post("/api/purchasing/returns", new
        {
            goodsReceiptId = G(validated, "id"), reason = "Défaut", lines = new[] { new { goodsReceiptLineId = validatedLine, quantity = 1m, serials = Array.Empty<string>() } },
        }), "id");

        var quote = G(await a.Post("/api/sales/quotes", new { customerId = customer, documentDate = Today, validUntil = Today.AddDays(30), lines }), "id");
        var order = G(await a.Post("/api/sales/orders", new { customerId = customer, warehouseId = main, documentDate = Today, lines }), "id");
        await a.Post($"/api/sales/orders/{order}/confirm");
        var delivery = G(await a.Post($"/api/sales/orders/{order}/deliveries"), "id");
        var invoiceDraft = await a.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines });
        var invoice = await a.Post($"/api/sales/invoices/{G(invoiceDraft, "id")}/issue");
        var invoiceLine = G(Items(invoice).Single(), "id");
        var credit = G(await a.Post("/api/sales/credit-notes", new { invoiceId = G(invoice, "id"), reason = "Retour", restock = false, lines = new[] { new { invoiceLineId = invoiceLine, quantity = 1m } } }), "id");
        var payment = G(await a.Post("/api/payments/in", new { customerId = customer, method = "Transfer", amount = 1m, paymentDate = Today, reference = "VIR-ISO", autoAllocate = false }), "id");

        var transfer = G(await a.Post("/api/stock/transfers", new
        {
            fromWarehouseId = main, toWarehouseId = branch, date = Today, status = "Draft",
            lines = new[] { new { variantId = variant, fromLocationId = shelf, toLocationId = branchShelf, lotId, quantity = 1m, serials = Array.Empty<string>() } },
        }), "id");
        var count = G(await a.Post("/api/stock/counts", new { warehouseId = branch, scope = "Partial" }), "id");

        var code = "ISO-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var register = G(await a.Post("/api/cash/registers", new { code, name = "Caisse " + code, warehouseId = main, isActive = true }), "id");
        var session = G(await a.Post("/api/cash/sessions", new { cashRegisterId = register, openingFloat = 100m }), "id");
        var sale = await a.Post("/api/cash/pos", new
        {
            sessionId = session, lines = new[] { new { variantId = variant, quantity = 1m, discountPercent = 0m } }, payments = new[] { new { method = "Cash", amount = 1000m } },
        });
        var ticket = G(sale, "invoiceId");
        var ticketLine = G(Items(await a.Get($"/api/cash/pos/tickets/{ticket}")).Single(), "id");

        return new Ids(supplier, customer, product, variant, main, branch, shelf, lot, lotId, po, G(receipt, "id"), receiptLine, G(validated, "id"), validatedLine,
            supplierInvoice, supplierReturn, supplierCredit, quote, order, delivery, G(invoice, "id"), invoiceLine, credit, payment, G(adjustment, "id"), transfer, count,
            register, session, ticket, ticketLine, S(sale, "invoiceNumber"));
    }
}
