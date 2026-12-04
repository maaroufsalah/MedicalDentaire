using System.Net;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using static MedicalDentaire.IntegrationTests.Core.Api;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>
/// Races through the real API: parallel requests on separate clients (separate connections, separate transactions).
/// A refused duplicate must be a 4xx (never a 500) and leave exactly one effect.
/// </summary>
[Collection(CoreCollection.Name)]
public sealed class ConcurrencyTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Api[]> ClientsAsync(int count) => await Task.WhenAll(Enumerable.Range(0, count).Select(async _ => new Api(await factory.LoginAsync())));

    private static async Task<HttpResponseMessage[]> RaceAsync(Api[] clients, Func<Api, Task<HttpResponseMessage>> call)
    {
        using var start = new SemaphoreSlim(0);
        var tasks = clients.Select(async c => { await start.WaitAsync(Ct); return await call(c); }).ToArray();
        start.Release(clients.Length);
        return await Task.WhenAll(tasks);
    }

    private static async Task ExactlyOneSucceeds(HttpResponseMessage[] responses)
    {
        var bodies = await Task.WhenAll(responses.Select(async r => $"{(int)r.StatusCode} {await r.Content.ReadAsStringAsync(Ct)}"));
        responses.Count(r => r.IsSuccessStatusCode).Should().Be(1, string.Join(" | ", bodies));
        responses.Where(r => !r.IsSuccessStatusCode).Should().OnlyContain(r => r.StatusCode.IsClientError(), string.Join(" | ", bodies));
    }

    [Fact]
    public async Task A_receipt_validated_twice_at_once_enters_the_stock_once()
    {
        var clients = await ClientsAsync(2);
        var api = clients[0];
        var (main, _) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("CC-REC");
        var receipt = await api.Post("/api/purchasing/receipts", new { supplierId = await api.NewSupplierAsync("Fournisseur course"), warehouseId = main });
        var id = G(receipt, "id");
        await api.Post($"/api/purchasing/receipts/{id}/scan", new { variantId = variant, quantity = 5m, lotNumber = "R-" + sku, expiryDate = "2030-12-31" });

        await ExactlyOneSucceeds(await RaceAsync(clients, c => c.RawPost($"/api/purchasing/receipts/{id}/validate")));
        (await api.LevelAsync(sku)).OnHand.Should().Be(5);
        (await api.MovementsAsync(S(await api.Get($"/api/purchasing/receipts/{id}"), "number"))).Should().ContainSingle();
    }

    [Fact]
    public async Task A_delivery_validated_twice_at_once_leaves_the_stock_once()
    {
        var clients = await ClientsAsync(2);
        var api = clients[0];
        var (main, shelf) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("CC-DEL");
        await api.AdjustAsync(main, shelf, variant, 10, "D-" + sku, new DateOnly(2030, 12, 31));
        var order = await api.Post("/api/sales/orders", new
        {
            customerId = await api.NewCustomerAsync("Clinique course"), warehouseId = main, documentDate = Today,
            lines = new[] { new { variantId = variant, quantity = 4m, unitPriceHt = 10m, discountPercent = 0m } },
        });
        await api.Post($"/api/sales/orders/{G(order, "id")}/confirm");
        var delivery = await api.Post($"/api/sales/orders/{G(order, "id")}/deliveries");
        var id = G(delivery, "id");

        await ExactlyOneSucceeds(await RaceAsync(clients, c => c.RawPost($"/api/sales/deliveries/{id}/validate")));
        (await api.LevelAsync(sku)).Should().BeEquivalentTo(new { OnHand = 6m, Reserved = 0m });
    }

    [Fact]
    public async Task An_invoice_issued_twice_at_once_takes_one_number()
    {
        var clients = await ClientsAsync(2);
        var api = clients[0];
        var (variant, _) = await api.NewProductAsync("CC-INV");
        var customer = await api.NewCustomerAsync("Cabinet course");
        var draft = await api.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 1m, unitPriceHt = 100m, discountPercent = 0m } } });
        var id = G(draft, "id");

        await ExactlyOneSucceeds(await RaceAsync(clients, c => c.RawPost($"/api/sales/invoices/{id}/issue")));
        var issued = await api.Get($"/api/sales/invoices/{id}");
        var seq = Seq(S(issued, "number"), "FA");

        // The next invoice takes the next number: the refused issue did not burn one.
        var other = await api.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 1m, unitPriceHt = 100m, discountPercent = 0m } } });
        Seq(S(await api.Post($"/api/sales/invoices/{G(other, "id")}/issue"), "number"), "FA").Should().Be(seq + 1);
        (await api.BalanceAsync("customers", customer)).Should().Be(2 * D(issued, "totalTtc"));
    }

    [Fact]
    public async Task One_invoice_collected_twice_at_once_is_paid_once()
    {
        var clients = await ClientsAsync(2);
        var api = clients[0];
        var (variant, _) = await api.NewProductAsync("CC-PAY");
        var customer = await api.NewCustomerAsync("Cabinet double encaissement");
        var draft = await api.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 1m, unitPriceHt = 100m, discountPercent = 0m } } });
        var invoice = await api.Post($"/api/sales/invoices/{G(draft, "id")}/issue");
        var invoiceId = G(invoice, "id");
        var total = D(invoice, "totalTtc");

        var responses = await RaceAsync(clients, c => c.RawPost("/api/payments/in", new
        {
            customerId = customer, method = "Transfer", amount = total, paymentDate = Today, reference = "VIR-DOUBLE", autoAllocate = false,
            allocations = new[] { new { invoiceId, amount = total } },
        }));
        await ExactlyOneSucceeds(responses);
        var paid = await api.Get($"/api/sales/invoices/{invoiceId}");
        D(paid, "paidAmount").Should().Be(total);
        D(paid, "balance").Should().Be(0);
        S(paid, "status").Should().Be("Paid");
        (await api.BalanceAsync("customers", customer)).Should().Be(0);
    }

    [Fact]
    public async Task Two_exits_racing_for_the_last_unit_leave_one_refused()
    {
        var clients = await ClientsAsync(2);
        var api = clients[0];
        var (main, shelf) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("CC-LAST");
        var lot = "Z-" + sku;
        await api.AdjustAsync(main, shelf, variant, 1, lot, new DateOnly(2030, 12, 31));
        var drafts = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => api.Post("/api/stock/adjustments", new
        {
            warehouseId = main, date = Today, reason = "Casse", status = "Draft",
            lines = new[] { new { variantId = variant, locationId = shelf, lotNumber = lot, expiryDate = (DateOnly?)null, quantity = -1m, serials = Array.Empty<string>() } },
        })));

        var responses = await RaceAsync(clients, c => c.RawPost($"/api/stock/adjustments/{G(drafts[Array.IndexOf(clients, c)], "id")}/validate"));
        await ExactlyOneSucceeds(responses);
        (await api.LevelAsync(sku)).OnHand.Should().Be(0, "stock never goes negative");
    }

    [Fact]
    public async Task Two_counter_sales_racing_for_the_last_unit_leave_one_refused()
    {
        var clients = await ClientsAsync(2);
        var api = clients[0];
        var (main, shelf) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("CC-POS");
        await api.AdjustAsync(main, shelf, variant, 1, "P-" + sku, new DateOnly(2030, 12, 31));
        var code = "RACE-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var registers = new List<Guid>();
        for (var i = 0; i < 2; i++)
        {
            var register = await api.Post("/api/cash/registers", new { code = code + i, name = "Caisse " + code + i, warehouseId = main, isActive = true });
            registers.Add(G(await api.Post("/api/cash/sessions", new { cashRegisterId = G(register, "id"), openingFloat = 0m }), "id"));
        }

        var responses = await RaceAsync(clients, c => c.RawPost("/api/cash/pos", new
        {
            sessionId = registers[Array.IndexOf(clients, c)], lines = new[] { new { variantId = variant, quantity = 1m, discountPercent = 0m } },
            payments = new[] { new { method = "Cash", amount = 1000m } },
        }));
        await ExactlyOneSucceeds(responses);
        (await api.LevelAsync(sku)).OnHand.Should().Be(0);
        foreach (var session in registers)
        {
            var s = await api.Get($"/api/cash/sessions/{session}");
            await api.Post($"/api/cash/sessions/{session}/close", new { countedAmount = D(s, "expectedAmount") });
        }
    }

    [Fact]
    public async Task Twenty_invoices_issued_in_parallel_get_contiguous_unique_numbers()
    {
        const int n = 20;
        var clients = await ClientsAsync(n);
        var api = clients[0];
        var (variant, _) = await api.NewProductAsync("CC-NUM");
        var customer = await api.NewCustomerAsync("Cabinet numérotation");
        var drafts = new List<Guid>();
        for (var i = 0; i < n; i++)
        {
            drafts.Add(G(await api.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 1m, unitPriceHt = 10m + i, discountPercent = 0m } } }), "id"));
        }

        var responses = await RaceAsync(clients, c => c.RawPost($"/api/sales/invoices/{drafts[Array.IndexOf(clients, c)]}/issue"));
        var bodies = await Task.WhenAll(responses.Select(async r => await r.Content.ReadAsStringAsync(Ct)));
        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK, string.Join(" | ", bodies));
        var numbers = bodies.Select(b => System.Text.Json.Nodes.JsonNode.Parse(b)!["number"]!.GetValue<string>()).ToList();
        var seqs = numbers.Select(x => Seq(x, "FA")).OrderBy(x => x).ToList();
        seqs.Should().OnlyHaveUniqueItems();
        (seqs[^1] - seqs[0]).Should().Be(n - 1, "contiguous: no gap");
    }
}
