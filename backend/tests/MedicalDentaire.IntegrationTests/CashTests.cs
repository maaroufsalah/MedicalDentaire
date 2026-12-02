using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Stock;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class CashTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Register(Guid Id, string Code, Guid WarehouseId, Guid? OpenSessionId);
    internal sealed record Session(Guid Id, string Status, decimal ExpectedAmount, decimal? Difference);
    internal sealed record Receipt(Guid InvoiceId, string InvoiceNumber, decimal TotalTtc, decimal Paid, decimal Change);
    internal sealed record Invoice(string Status, decimal Balance);
    internal sealed record Customer(Guid Id, decimal Balance);
    internal sealed record Page<T>(List<T> Items);
    internal sealed record PartnerRow(Guid Id, string Code, string Name);
    internal sealed record OpenDocuments(Guid PartnerId, string PartnerCode, string PartnerName, List<OpenDocument> Documents);
    internal sealed record OpenDocument(Guid Id, string Number, decimal Balance);
    internal sealed record Created(Guid Id);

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

    [Fact]
    public async Task Open_documents_name_the_partner_for_a_user_without_partner_rights()
    {
        var admin = await factory.LoginAsync();
        var customer = (await admin.GetFromJsonAsync<Page<PartnerRow>>("/api/partners/customers?pageSize=1", Ct))!.Items.Single();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var role = await admin.PostAsJsonAsync("/api/roles", new
        {
            name = $"Cash only {suffix}", description = (string?)null,
            permissions = new[] { "Payments.View", "Payments.Collect", "Cash.View", "Cash.Operate", "Cash.Pos" },
        }, Ct);
        role.IsSuccessStatusCode.Should().BeTrue(await role.Content.ReadAsStringAsync(Ct));
        var roleId = (await role.Content.ReadFromJsonAsync<Created>(Ct))!.Id;
        var email = $"cash-only-{suffix}@demo.ma";
        var user = await admin.PostAsJsonAsync("/api/users", new { email, fullName = "Cash Only", password = DemoSeeder.DemoPassword, preferredLocale = "fr", roleIds = new[] { roleId } }, Ct);
        user.IsSuccessStatusCode.Should().BeTrue(await user.Content.ReadAsStringAsync(Ct));

        var cashier = await factory.LoginAsync(email);
        (await cashier.GetAsync($"/api/partners/customers/{customer.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var open = await cashier.GetFromJsonAsync<OpenDocuments>($"/api/payments/open-documents?customerId={customer.Id}", Ct);
        open!.PartnerId.Should().Be(customer.Id);
        open.PartnerName.Should().Be(customer.Name);
        open.PartnerCode.Should().Be(customer.Code);
    }

    [Fact]
    public async Task A_register_cannot_have_two_open_sessions()
    {
        var client = await factory.LoginAsync("caisse@demo.ma");
        var (register, _) = await OpenSessionAsync(client);
        var second = await client.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 0m }, Ct);
        ((int)second.StatusCode).Should().Be(409);
        (await second.Content.ReadAsStringAsync(Ct)).Should().Contain("CASH_SESSION_OPEN");
    }

    [Fact]
    public async Task Pos_sale_of_a_serialised_item_delivers_the_scanned_serial()
    {
        var admin = await factory.LoginAsync();
        var client = await factory.LoginAsync("caisse@demo.ma");
        var (register, sessionId) = await OpenSessionAsync(client);
        var warehouse = (await admin.GetFromJsonAsync<List<StockTests.Warehouse>>("/api/stock/warehouses", Ct))!.Single(w => w.Id == register.WarehouseId);
        var shelf = warehouse.Locations.Single(l => l.Code == "A-02");
        var tensio = await StockTests.VariantAsync(admin, "OMR-M3-TENS");
        var thermo = await StockTests.VariantAsync(admin, "OMR-THERM-IR");
        var sold = "SN-" + Guid.NewGuid().ToString("N")[..8];
        var other = "SN-" + Guid.NewGuid().ToString("N")[..8];
        (await StockTests.AdjustAsync(admin, warehouse.Id, shelf.Id, tensio.VariantId, 1, null, null, [sold])).Status.Should().Be("Validated");
        (await StockTests.AdjustAsync(admin, warehouse.Id, shelf.Id, thermo.VariantId, 1, null, null, [other])).Status.Should().Be("Validated");

        Task<HttpResponseMessage> Sell(decimal quantity, params string[] serials) => client.PostAsJsonAsync("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = tensio.VariantId, quantity, discountPercent = 0m, serials } },
            payments = new[] { new { method = "Cash", amount = 5000m } },
        }, Ct);

        var sale = await Sell(1, sold);
        sale.IsSuccessStatusCode.Should().BeTrue(await sale.Content.ReadAsStringAsync(Ct));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tenantId = await db.Tenants.Where(t => t.Slug == "demo").Select(t => t.Id).FirstAsync(Ct);
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
            var serial = await db.SerialNumbers.SingleAsync(s => s.VariantId == tensio.VariantId && s.Serial == sold, Ct);
            serial.Status.Should().Be(SerialStatus.Delivered);
            serial.LocationId.Should().BeNull();
        }

        (await (await Sell(1, sold)).Content.ReadAsStringAsync(Ct)).Should().Contain("SERIAL_NOT_AVAILABLE");
        (await (await Sell(1, "SN-UNKNOWN-" + Guid.NewGuid().ToString("N")[..6])).Content.ReadAsStringAsync(Ct)).Should().Contain("SERIAL_UNKNOWN");
        (await (await Sell(1, other)).Content.ReadAsStringAsync(Ct)).Should().Contain("SERIAL_OTHER_PRODUCT");
        (await (await Sell(2, other, other)).Content.ReadAsStringAsync(Ct)).Should().Contain("SERIAL_SCANNED_TWICE");
        (await (await Sell(1)).Content.ReadAsStringAsync(Ct)).Should().Contain("SERIALS_REQUIRED");
    }

    /// <summary>The open session of CAISSE-1, opened when there is none.</summary>
    private static async Task<(Register Register, Guid SessionId)> OpenSessionAsync(HttpClient client)
    {
        var register = (await client.GetFromJsonAsync<List<Register>>("/api/cash/registers", Ct))!.Single(r => r.Code == "CAISSE-1");
        if (register.OpenSessionId is { } open) return (register, open);
        var response = await client.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 0m }, Ct);
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync(Ct));
        return (register, (await response.Content.ReadFromJsonAsync<Session>(Ct))!.Id);
    }
}
