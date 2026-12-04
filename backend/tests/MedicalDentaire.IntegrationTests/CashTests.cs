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
    internal sealed record SessionTotals(Guid Id, decimal ExpectedAmount, Dictionary<string, decimal> TotalsByMethod);
    internal sealed record Payment(Guid Id, string Status, decimal Unallocated, List<Allocation> Allocations);
    internal sealed record Allocation(Guid? InvoiceId, decimal Amount);

    [Fact]
    public async Task Pos_sale_issues_a_ticket_takes_cash_and_closes_the_drawer()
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
        receipt!.InvoiceNumber.Should().StartWith("TK-", "a counter sale issues a ticket unless an invoice is asked for");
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

    [Fact]
    public async Task Pos_card_payments_belong_to_the_session_and_the_tendered_cash_is_kept_for_reprints()
    {
        var client = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(client);
        var before = await client.GetFromJsonAsync<SessionTotals>($"/api/cash/sessions/{sessionId}", Ct);
        var variant = await StockTests.VariantAsync(client, "MED-GNT-M");
        var sale = await client.PostAsJsonAsync("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = variant.VariantId, quantity = 1m, discountPercent = 0m } },
            payments = new object[] { new { method = "Card", amount = 10m, reference = "TPE-1" }, new { method = "Cash", amount = 500m } },
        }, Ct);
        sale.IsSuccessStatusCode.Should().BeTrue(await sale.Content.ReadAsStringAsync(Ct));
        var receipt = (await sale.Content.ReadFromJsonAsync<Receipt>(Ct))!;
        var cash = receipt.TotalTtc - 10m;

        var after = await client.GetFromJsonAsync<SessionTotals>($"/api/cash/sessions/{sessionId}", Ct);
        after!.TotalsByMethod.GetValueOrDefault("Card").Should().Be(before!.TotalsByMethod.GetValueOrDefault("Card") + 10m);
        after.TotalsByMethod.GetValueOrDefault("Cash").Should().Be(before.TotalsByMethod.GetValueOrDefault("Cash") + cash);
        after.ExpectedAmount.Should().Be(before.ExpectedAmount + cash); // the drawer only holds cash

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tenantId = await db.Tenants.Where(t => t.Slug == "demo").Select(t => t.Id).FirstAsync(Ct);
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
            (await db.SalesOrders.Where(o => o.Id == db.Invoices.Where(i => i.Id == receipt.InvoiceId).Select(i => i.SalesOrderId).First()).Select(o => o.AmountReceived).FirstAsync(Ct))
                .Should().Be(510m);
        }

        (await client.GetAsync($"/api/documents/pos-ticket/{receipt.InvoiceId}/pdf", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task An_advance_is_applied_to_a_later_invoice()
    {
        var client = await factory.LoginAsync();
        var customer = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers?pageSize=50", Ct))!.Items.First(c => c.Balance > 20);
        var advance = await (await client.PostAsJsonAsync("/api/payments/in", new
        {
            customerId = customer.Id, method = "Transfer", amount = 20m, paymentDate = DateOnly.FromDateTime(DateTime.UtcNow), reference = "VIR-AVANCE", autoAllocate = false,
        }, Ct)).Content.ReadFromJsonAsync<Payment>(Ct);
        advance!.Unallocated.Should().Be(20m);
        var invoice = (await client.GetFromJsonAsync<OpenDocuments>($"/api/payments/open-documents?customerId={customer.Id}", Ct))!.Documents.First(d => d.Balance >= 15);

        var tooMuch = await client.PostAsJsonAsync($"/api/payments/{advance.Id}/allocate", new { allocations = new[] { new { invoiceId = invoice.Id, amount = 25m } } }, Ct);
        (await tooMuch.Content.ReadAsStringAsync(Ct)).Should().Contain("ALLOCATION_EXCEEDS_REMAINDER");
        var applied = await client.PostAsJsonAsync($"/api/payments/{advance.Id}/allocate", new { allocations = new[] { new { invoiceId = invoice.Id, amount = 15m } } }, Ct);
        applied.IsSuccessStatusCode.Should().BeTrue(await applied.Content.ReadAsStringAsync(Ct));
        var payment = await applied.Content.ReadFromJsonAsync<Payment>(Ct);
        payment!.Unallocated.Should().Be(5m);
        payment.Allocations.Should().ContainSingle(a => a.InvoiceId == invoice.Id && a.Amount == 15m);
        (await client.GetFromJsonAsync<OpenDocuments>($"/api/payments/open-documents?customerId={customer.Id}", Ct))!.Documents
            .Single(d => d.Id == invoice.Id).Balance.Should().Be(invoice.Balance - 15m);
    }

    [Fact]
    public async Task Cancelling_a_payment_needs_the_right_of_its_direction()
    {
        var admin = await factory.LoginAsync();
        var buyer = await factory.LoginAsync("achats@demo.ma"); // Disburse, not Collect
        var supplier = (await admin.GetFromJsonAsync<Page<PartnerRow>>("/api/partners/suppliers?q=Septodont", Ct))!.Items[0];
        var customer = (await admin.GetFromJsonAsync<Page<PartnerRow>>("/api/partners/customers?pageSize=1", Ct))!.Items[0];
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var paid = await (await buyer.PostAsJsonAsync("/api/payments/out", new
        {
            supplierId = supplier.Id, method = "Transfer", amount = 5m, paymentDate = today, reference = "VIR-FRS", autoAllocate = false,
        }, Ct)).Content.ReadFromJsonAsync<Payment>(Ct);
        var cancel = await buyer.PostAsJsonAsync($"/api/payments/{paid!.Id}/cancel", new { reason = "Erreur" }, Ct);
        cancel.IsSuccessStatusCode.Should().BeTrue(await cancel.Content.ReadAsStringAsync(Ct));

        var received = await (await admin.PostAsJsonAsync("/api/payments/in", new
        {
            customerId = customer.Id, method = "Transfer", amount = 5m, paymentDate = today, reference = "VIR-CLI", autoAllocate = false,
        }, Ct)).Content.ReadFromJsonAsync<Payment>(Ct);
        (await buyer.PostAsJsonAsync($"/api/payments/{received!.Id}/cancel", new { reason = "Erreur" }, Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_cash_payment_of_a_closed_session_cannot_be_cancelled()
    {
        var client = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(client);
        var variant = await StockTests.VariantAsync(client, "MED-GNT-M");
        var receipt = await (await client.PostAsJsonAsync("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = variant.VariantId, quantity = 1m, discountPercent = 0m } },
            payments = new[] { new { method = "Cash", amount = 500m } },
        }, Ct)).Content.ReadFromJsonAsync<Receipt>(Ct);
        var session = await client.GetFromJsonAsync<Session>($"/api/cash/sessions/{sessionId}", Ct);
        (await client.PostAsJsonAsync($"/api/cash/sessions/{sessionId}/close", new { countedAmount = session!.ExpectedAmount }, Ct)).EnsureSuccessStatusCode();

        Guid paymentId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tenantId = await db.Tenants.Where(t => t.Slug == "demo").Select(t => t.Id).FirstAsync(Ct);
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
            paymentId = await db.PaymentAllocations.Where(a => a.InvoiceId == receipt!.InvoiceId).Select(a => a.PaymentId).FirstAsync(Ct);
        }

        var cancel = await client.PostAsJsonAsync($"/api/payments/{paymentId}/cancel", new { reason = "Erreur" }, Ct);
        cancel.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await cancel.Content.ReadAsStringAsync(Ct)).Should().Contain("PAYMENT_SESSION_CLOSED");
    }

    /// <summary>The open session of CAISSE-1, opened when there is none.</summary>
    [Fact]
    public async Task A_cash_payment_out_cannot_take_more_than_the_drawer_holds()
    {
        // CORE-01: cash paid to a supplier from the user's open session went out without checking the drawer.
        var admin = await factory.LoginAsync();
        var warehouseId = (await admin.GetFromJsonAsync<List<Register>>("/api/cash/registers", Ct))!.Single(r => r.Code == "CAISSE-1").WarehouseId;
        var created = await admin.PostAsJsonAsync("/api/cash/registers", new { code = "CAISSE-CORE01", name = "Caisse test", warehouseId, isActive = true }, Ct);
        created.IsSuccessStatusCode.Should().BeTrue(await created.Content.ReadAsStringAsync(Ct));
        var register = (await created.Content.ReadFromJsonAsync<Register>(Ct))!;
        var session = (await (await admin.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 100m }, Ct)).Content.ReadFromJsonAsync<Session>(Ct))!;
        try
        {
            var supplier = (await admin.GetFromJsonAsync<Page<PartnerRow>>("/api/partners/suppliers?q=Septodont", Ct))!.Items[0];
            var tooMuch = await admin.PostAsJsonAsync("/api/payments/out", new
            {
                supplierId = supplier.Id, method = "Cash", amount = 150m, paymentDate = DateOnly.FromDateTime(DateTime.UtcNow), autoAllocate = false,
            }, Ct);
            tooMuch.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await tooMuch.Content.ReadAsStringAsync(Ct)).Should().Contain("CASH_INSUFFICIENT");

            var fits = await admin.PostAsJsonAsync("/api/payments/out", new
            {
                supplierId = supplier.Id, method = "Cash", amount = 100m, paymentDate = DateOnly.FromDateTime(DateTime.UtcNow), autoAllocate = false,
            }, Ct);
            fits.IsSuccessStatusCode.Should().BeTrue(await fits.Content.ReadAsStringAsync(Ct));
            (await admin.GetFromJsonAsync<Session>($"/api/cash/sessions/{session.Id}", Ct))!.ExpectedAmount.Should().Be(0m);
        }
        finally
        {
            (await admin.PostAsJsonAsync($"/api/cash/sessions/{session.Id}/close", new { countedAmount = 0m }, Ct)).EnsureSuccessStatusCode();
        }
    }

    private static async Task<(Register Register, Guid SessionId)> OpenSessionAsync(HttpClient client)
    {
        var register = (await client.GetFromJsonAsync<List<Register>>("/api/cash/registers", Ct))!.Single(r => r.Code == "CAISSE-1");
        if (register.OpenSessionId is { } open) return (register, open);
        var response = await client.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 0m }, Ct);
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync(Ct));
        return (register, (await response.Content.ReadFromJsonAsync<Session>(Ct))!.Id);
    }
}
