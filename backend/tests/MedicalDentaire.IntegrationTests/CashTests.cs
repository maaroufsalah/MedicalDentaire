using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class CashTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Register(Guid Id, string Code, Guid? OpenSessionId);
    internal sealed record Session(Guid Id, string Status, decimal ExpectedAmount, decimal? Difference);
    internal sealed record Receipt(Guid InvoiceId, string InvoiceNumber, decimal TotalTtc, decimal Paid, decimal Change);
    internal sealed record Invoice(string Status, decimal Balance);
    internal sealed record Customer(Guid Id, decimal Balance);
    internal sealed record Page<T>(List<T> Items);

    [Fact]
    public async Task Pos_sale_issues_an_invoice_takes_cash_and_closes_the_drawer()
    {
        var client = await factory.LoginAsync("caisse@demo.ma");
        var register = (await client.GetFromJsonAsync<List<Register>>("/api/cash/registers", Ct))!.Single(r => r.Code == "CAISSE-1");
        var session = register.OpenSessionId is { } open
            ? await client.GetFromJsonAsync<Session>($"/api/cash/sessions/{open}", Ct)
            : await (await client.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 500m }, Ct)).Content.ReadFromJsonAsync<Session>(Ct);
        var startExpected = session!.ExpectedAmount;
        var variant = await StockTests.VariantAsync(client, "MED-GNT-M");

        var sale = await client.PostAsJsonAsync("/api/cash/pos", new
        {
            sessionId = session.Id, lines = new[] { new { variantId = variant.VariantId, quantity = 2m, discountPercent = 0m } },
            payments = new[] { new { method = "Cash", amount = 200m } },
        }, Ct);
        sale.IsSuccessStatusCode.Should().BeTrue(await sale.Content.ReadAsStringAsync(Ct));
        var receipt = await sale.Content.ReadFromJsonAsync<Receipt>(Ct);
        receipt!.InvoiceNumber.Should().StartWith("FA-");
        receipt.Paid.Should().Be(receipt.TotalTtc);
        receipt.Change.Should().Be(200m - receipt.TotalTtc);

        var admin = await factory.LoginAsync();
        (await admin.GetFromJsonAsync<Invoice>($"/api/sales/invoices/{receipt.InvoiceId}", Ct))!.Status.Should().Be("Paid");

        var closed = await (await client.PostAsJsonAsync($"/api/cash/sessions/{session.Id}/close", new { countedAmount = startExpected + receipt.TotalTtc - 1 }, Ct)).Content.ReadFromJsonAsync<Session>(Ct);
        closed!.Status.Should().Be("Closed");
        closed.ExpectedAmount.Should().Be(startExpected + receipt.TotalTtc);
        closed.Difference.Should().Be(-1);
    }

    [Fact]
    public async Task Payment_auto_allocates_to_the_oldest_open_invoices()
    {
        var client = await factory.LoginAsync();
        var customers = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers?pageSize=50", Ct))!.Items.Where(c => c.Balance > 10).ToList();
        customers.Should().NotBeEmpty();
        var customer = customers[0];
        var payment = await client.PostAsJsonAsync("/api/payments/in", new
        {
            customerId = customer.Id, method = "Transfer", amount = 10m, paymentDate = DateOnly.FromDateTime(DateTime.UtcNow), reference = "VIR-TEST",
        }, Ct);
        payment.IsSuccessStatusCode.Should().BeTrue(await payment.Content.ReadAsStringAsync(Ct));
        var after = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers?pageSize=50", Ct))!.Items.Single(c => c.Id == customer.Id);
        after.Balance.Should().Be(customer.Balance - 10);
    }
}
