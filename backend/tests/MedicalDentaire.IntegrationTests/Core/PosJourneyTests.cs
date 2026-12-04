using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using static MedicalDentaire.IntegrationTests.Core.Api;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>
/// Counter journey: session opened with a float → cash ticket → card ticket turned into an invoice → cash return →
/// session closed on the expected cash. Checks stock, drawer, numbers and the journal, then that a closed session is frozen.
/// </summary>
[Collection(CoreCollection.Name)]
public sealed class PosJourneyTests(ApiFactory factory)
{
    [Fact]
    public async Task Session_open_to_close_balances_the_drawer_and_the_stock()
    {
        var api = new Api(await factory.LoginAsync());
        var (main, shelf) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("JC-GNT");
        await api.AdjustAsync(main, shelf, variant, 10, "C-" + sku, new DateOnly(2030, 3, 31));
        var buyer = await api.NewCustomerAsync("Cabinet Dr Benali", ice: "0" + Random.Shared.NextInt64(10_000_000_000_000, 99_999_999_999_999));

        var code = "CORE-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var register = await api.Post("/api/cash/registers", new { code, name = "Caisse " + code, warehouseId = main, isActive = true });
        var session = await api.Post("/api/cash/sessions", new { cashRegisterId = G(register, "id"), openingFloat = 200m });
        var sessionId = G(session, "id");
        Seq(S(session, "number"), "CS");
        D(session, "expectedAmount").Should().Be(200m);

        // 1. Cash ticket: 2 units, 500 tendered.
        var sale1 = await api.Post("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = variant, quantity = 2m, discountPercent = 0m } }, payments = new[] { new { method = "Cash", amount = 500m } },
        });
        var ticket1 = S(sale1, "invoiceNumber");
        var ticketSeq = Seq(ticket1, "TK");
        var total1 = D(sale1, "totalTtc");
        D(sale1, "change").Should().Be(500m - total1);
        (await api.LevelAsync(sku)).OnHand.Should().Be(8);
        D(await api.Get($"/api/cash/sessions/{sessionId}"), "expectedAmount").Should().Be(200m + total1, "only the price stays in the drawer");

        // 2. Card ticket of 1 unit, then turned into an invoice for a customer with an ICE.
        var sale2 = await api.Post("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = variant, quantity = 1m, discountPercent = 0m } }, payments = new[] { new { method = "Card", amount = total1 / 2, reference = "TPE-" + sku } },
        });
        Seq(S(sale2, "invoiceNumber"), "TK").Should().Be(ticketSeq + 1);
        var converted = await api.Post($"/api/cash/pos/tickets/{G(sale2, "invoiceId")}/invoice", new { customerId = buyer });
        Seq(S(converted, "number"), "FA");
        S(converted, "ticketNumber").Should().Be(S(sale2, "invoiceNumber"));
        (await api.BalanceAsync("customers", buyer)).Should().Be(0, "the ticket was paid by card");
        (await api.LevelAsync(sku)).OnHand.Should().Be(7);
        var afterCard = await api.Get($"/api/cash/sessions/{sessionId}");
        D(afterCard, "expectedAmount").Should().Be(200m + total1, "card payments do not enter the drawer");
        afterCard["totalsByMethod"]!["Card"]!.GetValue<decimal>().Should().Be(total1 / 2);

        // 3. Return of 1 unit of the cash ticket, refunded in cash, back in stock.
        var invoiceLine = Items(await api.Get($"/api/cash/pos/tickets/{G(sale1, "invoiceId")}")).Single();
        var ret = await api.Post("/api/cash/pos/returns", new
        {
            sessionId, invoiceId = G(sale1, "invoiceId"), reason = "Taille", restock = true, refund = "Cash", lines = new[] { new { invoiceLineId = G(invoiceLine, "id"), quantity = 1m } },
        });
        Seq(S(ret, "creditNoteNumber"), "AV");
        D(ret, "refunded").Should().Be(total1 / 2);
        (await api.LevelAsync(sku)).OnHand.Should().Be(8);
        var expected = 200m + total1 - (total1 / 2);
        D(await api.Get($"/api/cash/sessions/{sessionId}"), "expectedAmount").Should().Be(expected);

        // 4. Close on the counted cash: no difference.
        var closed = await api.Post($"/api/cash/sessions/{sessionId}/close", new { countedAmount = expected });
        S(closed, "status").Should().Be("Closed");
        D(closed, "difference").Should().Be(0);
        await api.AssertStatusLoggedAsync("cash-sessions", sessionId, "Open", "Closed");

        // A closed session takes nothing more.
        (await api.RawPost("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = variant, quantity = 1m, discountPercent = 0m } }, payments = new[] { new { method = "Cash", amount = 500m } },
        })).StatusCode.IsClientError().Should().BeTrue();
        (await api.RawPost($"/api/cash/sessions/{sessionId}/movements", new { type = "CashIn", amount = 10m, reason = "Test" })).StatusCode.IsClientError().Should().BeTrue();
        (await api.RawPost($"/api/cash/sessions/{sessionId}/close", new { countedAmount = 0m })).StatusCode.IsClientError().Should().BeTrue();
        D(await api.Get($"/api/cash/sessions/{sessionId}"), "countedAmount").Should().Be(expected);
        (await api.LevelAsync(sku)).OnHand.Should().Be(8);
    }
}
