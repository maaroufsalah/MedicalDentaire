using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Stock;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

/// <summary>Store POS: tickets and invoices at the counter, conversion, returns with refunds, settings and tenant isolation.</summary>
[Collection(ApiCollection.Name)]
public sealed class PosStoreTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Register(Guid Id, string Code, Guid WarehouseId, Guid? OpenSessionId);
    internal sealed record Session(Guid Id, decimal ExpectedAmount);
    internal sealed record Receipt(Guid InvoiceId, string InvoiceNumber, decimal TotalTtc, decimal Paid, decimal Change, decimal StampDuty, string Kind);
    internal sealed record Created(Guid Id);
    internal sealed record TicketLine(Guid Id, Guid VariantId, decimal Quantity, decimal CreditedQuantity, decimal UnitPriceHt, decimal DiscountPercent, decimal TaxRate,
        decimal TotalTtc, string? LotNumber, List<string> Serials);
    internal sealed record TicketPayment(string Method, string Direction, decimal Amount, decimal StampDuty);
    internal sealed record TicketReturn(Guid Id, string Number, decimal TotalTtc, decimal Refunded, decimal Available);
    internal sealed record Ticket(Guid Id, string Number, string Kind, string? TicketNumber, Guid CustomerId, bool IsWalkIn, decimal TotalTtc, decimal PaidAmount, string Status,
        List<TicketLine> Lines, List<TicketPayment> Payments, List<TicketReturn> Returns);
    internal sealed record Page<T>(List<T> Items, int Total);
    internal sealed record Row(Guid Id, string Number, string Kind);
    internal sealed record ReturnReceipt(Guid CreditNoteId, string CreditNoteNumber, decimal TotalTtc, decimal AppliedToBalance, decimal Refunded, decimal CustomerCredit);
    internal sealed record Settings(List<string> PaymentMethods, List<decimal> QuickAmounts, bool AutoPrint, string TicketWidth, string? TicketFooter);

    [Fact]
    public async Task A_ticket_sale_paid_in_cash_takes_the_stamp_duty_and_its_own_number()
    {
        var admin = await factory.LoginAsync();
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(cashier);
        var variant = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        var before = await cashier.GetFromJsonAsync<Session>($"/api/cash/sessions/{sessionId}", Ct);

        await WithStampDutyAsync(admin, async () =>
        {
            var receipt = await SellAsync(cashier, sessionId, [Line(variant.VariantId, 2)], [new { method = "Cash", amount = 500m }]);
            receipt.Kind.Should().Be("Ticket");
            receipt.InvoiceNumber.Should().StartWith("TK-");
            var duty = Money.Round(receipt.TotalTtc * 0.25m / 100m);
            receipt.StampDuty.Should().Be(duty);
            receipt.Paid.Should().Be(receipt.TotalTtc);
            receipt.Change.Should().Be(500m - receipt.TotalTtc - duty);

            var after = await cashier.GetFromJsonAsync<Session>($"/api/cash/sessions/{sessionId}", Ct);
            after!.ExpectedAmount.Should().Be(before!.ExpectedAmount + receipt.TotalTtc + duty, "the drawer holds the sale and the duty paid on top");
            var ticket = await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{receipt.InvoiceId}", Ct);
            ticket!.Payments.Should().ContainSingle(p => p.Method == "Cash" && p.StampDuty == duty);

            // Tickets stay out of the legal invoice list and show in the ticket history.
            (await admin.GetFromJsonAsync<Page<Row>>($"/api/sales/invoices?q={receipt.InvoiceNumber}", Ct))!.Total.Should().Be(0);
            (await cashier.GetFromJsonAsync<Page<Row>>($"/api/cash/pos/tickets?q={receipt.InvoiceNumber}", Ct))!.Items.Should().ContainSingle(r => r.Id == receipt.InvoiceId);
            (await cashier.GetAsync($"/api/documents/pos-ticket/{receipt.InvoiceId}/pdf?lang=fr", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        });
    }

    [Fact]
    public async Task A_split_payment_records_each_mode_and_gives_change_on_the_cash_part()
    {
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(cashier);
        var variant = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        var receipt = await SellAsync(cashier, sessionId, [Line(variant.VariantId, 1)],
            [new { method = "Card", amount = 30m, reference = "TPE-42" }, new { method = "Cash", amount = 100m }]);

        receipt.Paid.Should().Be(receipt.TotalTtc);
        receipt.Change.Should().Be(130m - receipt.TotalTtc);
        var ticket = await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{receipt.InvoiceId}", Ct);
        ticket!.Status.Should().Be("Paid");
        ticket.Payments.Should().HaveCount(2);
        ticket.Payments.Single(p => p.Method == "Card").Amount.Should().Be(30m);
        ticket.Payments.Single(p => p.Method == "Cash").Amount.Should().Be(receipt.TotalTtc - 30m);
    }

    [Fact]
    public async Task An_invoice_at_the_counter_needs_a_customer_with_an_ice()
    {
        var admin = await factory.LoginAsync();
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(cashier);
        var variant = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        object[] cash = [new { method = "Cash", amount = 500m }];

        var walkIn = await cashier.PostAsJsonAsync("/api/cash/pos", new { sessionId, lines = new[] { Line(variant.VariantId, 1) }, payments = cash, document = "Invoice" }, Ct);
        walkIn.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await walkIn.Content.ReadAsStringAsync(Ct)).Should().Contain("INVOICE_REQUIRES_ICE");

        var noIce = await NewCustomerAsync(admin, null);
        var refused = await cashier.PostAsJsonAsync("/api/cash/pos", new { sessionId, customerId = noIce, lines = new[] { Line(variant.VariantId, 1) }, payments = cash, document = "Invoice" }, Ct);
        (await refused.Content.ReadAsStringAsync(Ct)).Should().Contain("INVOICE_REQUIRES_ICE");

        var withIce = await NewCustomerAsync(admin, NewIce());
        var receipt = await SellAsync(cashier, sessionId, [Line(variant.VariantId, 1)], cash, withIce, "Invoice");
        receipt.Kind.Should().Be("Invoice");
        receipt.InvoiceNumber.Should().StartWith("FA-");
    }

    [Fact]
    public async Task A_ticket_becomes_an_invoice_of_the_customer_with_ice_and_keeps_its_ticket_number()
    {
        var admin = await factory.LoginAsync();
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(cashier);
        var variant = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        var receipt = await SellAsync(cashier, sessionId, [Line(variant.VariantId, 1)], [new { method = "Cash", amount = 500m }]);

        // The walk-in customer has no ICE: the buyer must be named.
        var refused = await cashier.PostAsJsonAsync($"/api/cash/pos/tickets/{receipt.InvoiceId}/invoice", new { customerId = (Guid?)null }, Ct);
        (await refused.Content.ReadAsStringAsync(Ct)).Should().Contain("INVOICE_REQUIRES_ICE");

        var buyer = await NewCustomerAsync(admin, NewIce());
        var converted = await cashier.PostAsJsonAsync($"/api/cash/pos/tickets/{receipt.InvoiceId}/invoice", new { customerId = buyer }, Ct);
        converted.IsSuccessStatusCode.Should().BeTrue(await converted.Content.ReadAsStringAsync(Ct));
        var invoice = (await converted.Content.ReadFromJsonAsync<Ticket>(Ct))!;
        invoice.Kind.Should().Be("Invoice");
        invoice.Number.Should().StartWith("FA-");
        invoice.TicketNumber.Should().Be(receipt.InvoiceNumber);
        invoice.CustomerId.Should().Be(buyer);
        invoice.Status.Should().Be("Paid", "the ticket's payments moved with it");

        (await admin.GetFromJsonAsync<Page<Row>>($"/api/sales/invoices?customerId={buyer}", Ct))!.Items.Should().ContainSingle(r => r.Id == receipt.InvoiceId);
        (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/find?code={receipt.InvoiceNumber}", Ct))!.Id.Should().Be(receipt.InvoiceId);
        (await cashier.PostAsJsonAsync($"/api/cash/pos/tickets/{receipt.InvoiceId}/invoice", new { customerId = buyer }, Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await cashier.GetAsync($"/api/documents/invoice/{receipt.InvoiceId}/pdf?lang=fr", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_partial_return_is_credited_pro_rata_with_the_discount_and_puts_the_lot_and_serial_back()
    {
        var admin = await factory.LoginAsync();
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (register, sessionId) = await OpenSessionAsync(cashier);
        var warehouse = (await admin.GetFromJsonAsync<List<StockTests.Warehouse>>("/api/stock/warehouses", Ct))!.Single(w => w.Id == register.WarehouseId);
        var shelf = warehouse.Locations.Single(l => l.Code == "A-02");
        var gloves = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        var tensio = await StockTests.VariantAsync(admin, "OMR-M3-TENS");
        var serial = "SN-RET-" + Guid.NewGuid().ToString("N")[..8];
        (await StockTests.AdjustAsync(admin, warehouse.Id, shelf.Id, tensio.VariantId, 1, null, null, [serial])).Status.Should().Be("Validated");

        var receipt = await SellAsync(cashier, sessionId,
            [Line(gloves.VariantId, 3, 10m), new { variantId = tensio.VariantId, quantity = 1m, discountPercent = 0m, serials = new[] { serial } }],
            [new { method = "Cash", amount = 5000m }]);
        var ticket = (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{receipt.InvoiceId}", Ct))!;
        var gloveLine = ticket.Lines.First(l => l.VariantId == gloves.VariantId);
        var serialLine = ticket.Lines.Single(l => l.VariantId == tensio.VariantId);
        serialLine.Serials.Should().Equal(serial);
        gloveLine.LotNumber.Should().NotBeNull("gloves are lot-tracked");
        var lotStockBefore = await LotStockAsync(warehouse.Id, gloves.VariantId, gloveLine.LotNumber!);

        var returned = await cashier.PostAsJsonAsync("/api/cash/pos/returns", new
        {
            sessionId, invoiceId = receipt.InvoiceId, reason = "Erreur de taille", restock = true, refund = "Cash",
            lines = new[] { new { invoiceLineId = gloveLine.Id, quantity = 1m }, new { invoiceLineId = serialLine.Id, quantity = 1m } },
        }, Ct);
        returned.IsSuccessStatusCode.Should().BeTrue(await returned.Content.ReadAsStringAsync(Ct));
        var credit = (await returned.Content.ReadFromJsonAsync<ReturnReceipt>(Ct))!;

        // One glove box out of three, at the ticket's price less its 10 % discount, plus the serialised item.
        var expected = Money.ComputeLine(1, gloveLine.UnitPriceHt, 10m, gloveLine.TaxRate).TotalTtc + serialLine.TotalTtc;
        credit.TotalTtc.Should().Be(expected);
        credit.Refunded.Should().Be(expected);
        credit.CustomerCredit.Should().Be(0);

        (await LotStockAsync(warehouse.Id, gloves.VariantId, gloveLine.LotNumber!)).Should().Be(lotStockBefore + 1);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(await DemoTenantAsync(db));
            var back = await db.SerialNumbers.SingleAsync(s => s.VariantId == tensio.VariantId && s.Serial == serial, Ct);
            back.Status.Should().Be(SerialStatus.InStock);
            (await db.Locations.Where(l => l.Id == back.LocationId).Select(l => l.WarehouseId).SingleAsync(Ct)).Should().Be(warehouse.Id);
        }

        var after = (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{receipt.InvoiceId}", Ct))!;
        after.Lines.Single(l => l.Id == gloveLine.Id).CreditedQuantity.Should().Be(1);
        after.Returns.Should().ContainSingle(r => r.Id == credit.CreditNoteId && r.Refunded == expected);

        // What is left on the line can still be returned, never more.
        var tooMuch = await cashier.PostAsJsonAsync("/api/cash/pos/returns", new
        {
            sessionId, invoiceId = receipt.InvoiceId, reason = "Encore", restock = true, refund = "Cash",
            lines = new[] { new { invoiceLineId = gloveLine.Id, quantity = gloveLine.Quantity } },
        }, Ct);
        (await tooMuch.Content.ReadAsStringAsync(Ct)).Should().Contain("CREDIT_TOO_LARGE");
    }

    [Fact]
    public async Task A_return_is_refunded_in_cash_from_the_drawer_or_kept_as_customer_credit()
    {
        var admin = await factory.LoginAsync();
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(cashier);
        var gloves = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        object[] cash = [new { method = "Cash", amount = 500m }];

        // Walk-in ticket refunded in cash: the money leaves the drawer.
        var walkIn = await SellAsync(cashier, sessionId, [Line(gloves.VariantId, 1)], cash);
        var walkInLine = (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{walkIn.InvoiceId}", Ct))!.Lines[0];
        var noCredit = await ReturnAsync(cashier, sessionId, walkIn.InvoiceId, walkInLine.Id, "CustomerCredit");
        noCredit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await noCredit.Content.ReadAsStringAsync(Ct)).Should().Contain("CREDIT_NEEDS_CUSTOMER");

        var drawer = (await cashier.GetFromJsonAsync<Session>($"/api/cash/sessions/{sessionId}", Ct))!.ExpectedAmount;
        var refunded = (await (await ReturnAsync(cashier, sessionId, walkIn.InvoiceId, walkInLine.Id, "Cash")).Content.ReadFromJsonAsync<ReturnReceipt>(Ct))!;
        refunded.Refunded.Should().Be(walkIn.TotalTtc);
        (await cashier.GetFromJsonAsync<Session>($"/api/cash/sessions/{sessionId}", Ct))!.ExpectedAmount.Should().Be(drawer - walkIn.TotalTtc);

        // Named customer: the credit stays available on the credit note, nothing leaves the drawer.
        var customer = await NewCustomerAsync(admin, null);
        var named = await SellAsync(cashier, sessionId, [Line(gloves.VariantId, 1)], cash, customer);
        var namedLine = (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{named.InvoiceId}", Ct))!.Lines[0];
        drawer = (await cashier.GetFromJsonAsync<Session>($"/api/cash/sessions/{sessionId}", Ct))!.ExpectedAmount;
        var kept = (await (await ReturnAsync(cashier, sessionId, named.InvoiceId, namedLine.Id, "CustomerCredit")).Content.ReadFromJsonAsync<ReturnReceipt>(Ct))!;
        kept.Refunded.Should().Be(0);
        kept.CustomerCredit.Should().Be(named.TotalTtc);
        (await cashier.GetFromJsonAsync<Session>($"/api/cash/sessions/{sessionId}", Ct))!.ExpectedAmount.Should().Be(drawer);
        var ticket = (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{named.InvoiceId}", Ct))!;
        ticket.Returns.Should().ContainSingle(r => r.Available == named.TotalTtc);
    }

    [Fact]
    public async Task Pos_settings_are_saved_by_the_administrator_and_drive_the_accepted_modes()
    {
        var admin = await factory.LoginAsync();
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var original = await admin.GetFromJsonAsync<JsonObject>("/api/settings/pos", Ct);
        (await cashier.PutAsJsonAsync("/api/settings/pos", original, Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        try
        {
            var saved = await admin.PutAsJsonAsync("/api/settings/pos", new
            {
                paymentMethods = new[] { "Cash", "Card" }, quickAmounts = new[] { 50m, 20m }, categoryIds = Array.Empty<Guid>(), autoPrint = false, ticketWidth = "Mm58",
                ticketFooter = "Merci de votre visite",
            }, Ct);
            saved.IsSuccessStatusCode.Should().BeTrue(await saved.Content.ReadAsStringAsync(Ct));
            var read = await cashier.GetFromJsonAsync<Settings>("/api/cash/pos/settings", Ct);
            read!.PaymentMethods.Should().Equal("Cash", "Card");
            read.QuickAmounts.Should().Equal(20m, 50m);
            read.TicketWidth.Should().Be("Mm58");

            var (_, sessionId) = await OpenSessionAsync(cashier);
            var gloves = await StockTests.VariantAsync(cashier, "MED-GNT-M");
            var cheque = await cashier.PostAsJsonAsync("/api/cash/pos", new
            {
                sessionId, lines = new[] { Line(gloves.VariantId, 1) }, payments = new[] { new { method = "Cheque", amount = 500m, reference = "CHQ-1" } },
            }, Ct);
            (await cheque.Content.ReadAsStringAsync(Ct)).Should().Contain("PAYMENT_METHOD_DISABLED");
            var receipt = await SellAsync(cashier, sessionId, [Line(gloves.VariantId, 1)], [new { method = "Cash", amount = 500m }]);
            (await cashier.GetAsync($"/api/documents/pos-ticket/{receipt.InvoiceId}/pdf?lang=ar", Ct)).StatusCode.Should().Be(HttpStatusCode.OK, "58 mm ticket with the footer");

            var invalid = await admin.PutAsJsonAsync("/api/settings/pos", new
            {
                paymentMethods = new[] { "CashOnDelivery" }, quickAmounts = new[] { 0m }, categoryIds = Array.Empty<Guid>(), autoPrint = true, ticketWidth = "Mm80",
            }, Ct);
            invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
        finally
        {
            (await admin.PutAsJsonAsync("/api/settings/pos", original, Ct)).EnsureSuccessStatusCode();
        }
    }

    [Fact]
    public async Task The_product_grid_lists_products_with_their_sellable_stock_and_variants()
    {
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (register, _) = await OpenSessionAsync(cashier);
        var categories = await cashier.GetFromJsonAsync<List<JsonObject>>("/api/cash/pos/categories", Ct);
        categories.Should().NotBeEmpty();
        var page = await cashier.GetFromJsonAsync<JsonObject>($"/api/cash/pos/products?warehouseId={register.WarehouseId}&q=Gants&pageSize=50", Ct);
        var gloves = page!["items"]!.AsArray().Single()!.AsObject();
        gloves["variantCount"]!.GetValue<int>().Should().Be(3);
        gloves["available"]!.GetValue<decimal>().Should().BeGreaterThan(0);
        var variants = await cashier.GetFromJsonAsync<List<JsonObject>>($"/api/cash/pos/products/{gloves["productId"]}/variants?warehouseId={register.WarehouseId}", Ct);
        variants.Should().HaveCount(3);
        variants!.Select(v => v["variant"]!["sku"]!.GetValue<string>()).Should().Contain("MED-GNT-M");
    }

    [Fact]
    public async Task Another_tenant_cannot_read_or_return_the_tickets()
    {
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var (_, sessionId) = await OpenSessionAsync(cashier);
        var gloves = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        var receipt = await SellAsync(cashier, sessionId, [Line(gloves.VariantId, 1)], [new { method = "Cash", amount = 500m }]);
        var line = (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{receipt.InvoiceId}", Ct))!.Lines[0];

        var email = $"pos-{Guid.NewGuid():N}"[..16] + "@other.test";
        await CreateOtherTenantAdminAsync(email);
        var other = await factory.LoginAsync(email);
        (await other.GetFromJsonAsync<Page<Row>>("/api/cash/pos/tickets?pageSize=200", Ct))!.Total.Should().Be(0);
        (await other.GetAsync($"/api/cash/pos/tickets/{receipt.InvoiceId}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await (await other.GetAsync($"/api/cash/pos/tickets/find?code={receipt.InvoiceNumber}", Ct)).Content.ReadAsStringAsync(Ct)).Should().Contain("POS_TICKET_NOT_FOUND");
        (await other.PostAsJsonAsync($"/api/cash/pos/tickets/{receipt.InvoiceId}/invoice", new { customerId = (Guid?)null }, Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var foreignReturn = await other.PostAsJsonAsync("/api/cash/pos/returns", new
        {
            sessionId, invoiceId = receipt.InvoiceId, reason = "Test", restock = true, refund = "Cash", lines = new[] { new { invoiceLineId = line.Id, quantity = 1m } },
        }, Ct);
        foreignReturn.IsSuccessStatusCode.Should().BeFalse();
        (await other.GetAsync($"/api/documents/pos-ticket/{receipt.InvoiceId}/pdf?lang=fr", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Tenant A still sees its ticket untouched.
        (await cashier.GetFromJsonAsync<Ticket>($"/api/cash/pos/tickets/{receipt.InvoiceId}", Ct))!.Returns.Should().BeEmpty();
    }

    // ----- helpers -----

    private static object Line(Guid variantId, decimal quantity, decimal discount = 0m) => new { variantId, quantity, discountPercent = discount };

    private static async Task<Receipt> SellAsync(HttpClient client, Guid sessionId, object[] lines, object[] payments, Guid? customerId = null, string document = "Ticket")
    {
        var sale = await client.PostAsJsonAsync("/api/cash/pos", new { sessionId, customerId, lines, payments, document }, Ct);
        sale.IsSuccessStatusCode.Should().BeTrue(await sale.Content.ReadAsStringAsync(Ct));
        return (await sale.Content.ReadFromJsonAsync<Receipt>(Ct))!;
    }

    private static Task<HttpResponseMessage> ReturnAsync(HttpClient client, Guid sessionId, Guid invoiceId, Guid lineId, string refund) =>
        client.PostAsJsonAsync("/api/cash/pos/returns", new
        {
            sessionId, invoiceId, reason = "Retour client", restock = true, refund, lines = new[] { new { invoiceLineId = lineId, quantity = 1m } },
        }, Ct);

    private static string NewIce() => string.Concat(Enumerable.Range(0, 15).Select(_ => (char)('0' + Random.Shared.Next(10))));

    private static async Task<Guid> NewCustomerAsync(HttpClient admin, string? ice)
    {
        var response = await admin.PostAsJsonAsync("/api/partners/customers", new
        {
            name = "Cabinet Comptoir " + Guid.NewGuid().ToString("N")[..6], ice, type = "Clinic", isActive = true, creditLimit = 0m,
            contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
        }, Ct);
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<Created>(Ct))!.Id;
    }

    /// <summary>Turns the droit de timbre on (0.25 %, cent rounding, paid by the customer) for the action, then restores the settings.</summary>
    private static async Task WithStampDutyAsync(HttpClient admin, Func<Task> action)
    {
        var original = (await admin.GetFromJsonAsync<JsonObject>("/api/accounting/settings", Ct))!;
        var changed = original.DeepClone().AsObject();
        changed["stampDutyEnabled"] = true;
        changed["stampDutyRate"] = 0.25m;
        changed["stampDutyRounding"] = "Cent";
        changed["stampDutyMinimum"] = null;
        changed["stampDutyChargedToCustomer"] = true;
        (await admin.PutAsJsonAsync("/api/accounting/settings", changed, Ct)).EnsureSuccessStatusCode();
        try
        {
            await action();
        }
        finally
        {
            (await admin.PutAsJsonAsync("/api/accounting/settings", original, Ct)).EnsureSuccessStatusCode();
        }
    }

    private async Task<decimal> LotStockAsync(Guid warehouseId, Guid variantId, string lotNumber)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(await DemoTenantAsync(db));
        return await (from l in db.StockLevels
                      join lot in db.Lots on l.LotId equals lot.Id
                      join loc in db.Locations on l.LocationId equals loc.Id
                      where l.VariantId == variantId && lot.LotNumber == lotNumber && loc.WarehouseId == warehouseId
                      select l.OnHand).SumAsync(Ct);
    }

    private static Task<Guid> DemoTenantAsync(AppDbContext db) => db.Tenants.Where(t => t.Slug == "demo").Select(t => t.Id).FirstAsync(Ct);

    private async Task CreateOtherTenantAdminAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = new Tenant("Other POS", "other-pos-" + Guid.NewGuid().ToString("N")[..6]);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(Ct);
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenant.Id);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User { TenantId = tenant.Id, Email = email, UserName = email, FullName = "Other POS" };
        (await users.CreateAsync(user, DemoSeeder.DemoPassword)).Succeeded.Should().BeTrue();
        var role = new Role { Name = "Administrator", NormalizedName = "ADMINISTRATOR", TenantId = tenant.Id, IsSystem = true };
        db.Roles.Add(role);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(Ct);
    }

    /// <summary>The open session of CAISSE-1, opened when there is none.</summary>
    private static async Task<(Register Register, Guid SessionId)> OpenSessionAsync(HttpClient client)
    {
        var register = (await client.GetFromJsonAsync<List<Register>>("/api/cash/registers", Ct))!.Single(r => r.Code == "CAISSE-1");
        if (register.OpenSessionId is { } open) return (register, open);
        var response = await client.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 2000m }, Ct);
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync(Ct));
        return (register, (await response.Content.ReadFromJsonAsync<Session>(Ct))!.Id);
    }
}
