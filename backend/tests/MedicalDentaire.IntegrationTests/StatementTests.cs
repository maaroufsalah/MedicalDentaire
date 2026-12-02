using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class StatementTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Partner(Guid Id, string Code, decimal Balance);
    internal sealed record Page<T>(List<T> Items);
    internal sealed record Line(Guid Id, decimal TotalTtc);
    internal sealed record Doc(Guid Id, string Number, decimal TotalTtc, List<Line> Lines);
    internal sealed record Entry(DateOnly Date, string Kind, string Number, decimal Debit, decimal Credit, decimal Balance);
    internal sealed record Statement(DateOnly From, DateOnly To, decimal OpeningBalance, List<Entry> Entries, decimal TotalDebit, decimal TotalCredit, decimal ClosingBalance);

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Customer_statement_runs_the_balance_and_closes_on_the_list_balance()
    {
        var client = await factory.LoginAsync();
        var created = await client.PostAsJsonAsync("/api/partners/customers", new
        {
            name = "Cabinet Relevé " + Guid.NewGuid().ToString("N")[..6], type = "Clinic", isActive = true, creditLimit = 0m,
            contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
        }, Ct);
        created.IsSuccessStatusCode.Should().BeTrue(await created.Content.ReadAsStringAsync(Ct));
        var customer = (await created.Content.ReadFromJsonAsync<Partner>(Ct))!;
        var variant = await StockTests.VariantAsync(client, "HAR-DES-1L"); // 20 % VAT

        // 833.33 + 166.67 HT → 1 000.00 + 200.00 TTC: the second line alone is the 200 credit note.
        var draft = await (await client.PostAsJsonAsync("/api/sales/invoices", new
        {
            customerId = customer.Id, documentDate = Today,
            lines = new[]
            {
                new { variantId = variant.VariantId, quantity = 1m, unitPriceHt = 833.33m, discountPercent = 0m },
                new { variantId = variant.VariantId, quantity = 1m, unitPriceHt = 166.67m, discountPercent = 0m },
            },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        var invoice = await (await client.PostAsync($"/api/sales/invoices/{draft!.Id}/issue", null, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        invoice!.TotalTtc.Should().Be(1200m);

        (await client.PostAsJsonAsync("/api/payments/in", new { customerId = customer.Id, method = "Transfer", amount = 500m, paymentDate = Today, reference = "VIR-REL" }, Ct))
            .EnsureSuccessStatusCode();
        var creditLine = invoice.Lines.Single(l => l.TotalTtc == 200m);
        var credit = await (await client.PostAsJsonAsync("/api/sales/credit-notes", new
        {
            invoiceId = invoice.Id, reason = "Geste commercial", restock = false, lines = new[] { new { invoiceLineId = creditLine.Id, quantity = 1m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/sales/credit-notes/{credit!.Id}/issue", null, Ct)).EnsureSuccessStatusCode();

        var statement = await client.GetFromJsonAsync<Statement>($"/api/partners/customers/{customer.Id}/statement", Ct);
        statement!.From.Should().Be(new DateOnly(Today.Year, 1, 1));
        statement.To.Should().Be(Today);
        statement.OpeningBalance.Should().Be(0);
        statement.Entries.Select(e => (e.Kind, e.Debit, e.Credit, e.Balance)).Should().Equal(
            ("Invoice", 1200m, 0m, 1200m), ("Payment", 0m, 500m, 700m), ("CreditNote", 0m, 200m, 500m));
        statement.TotalDebit.Should().Be(1200m);
        statement.TotalCredit.Should().Be(700m);
        statement.ClosingBalance.Should().Be(500m);

        var listed = (await client.GetFromJsonAsync<Page<Partner>>($"/api/partners/customers?q={customer.Code}", Ct))!.Items.Single(p => p.Id == customer.Id);
        listed.Balance.Should().Be(statement.ClosingBalance);

        // A period starting after the movements carries them in the opening balance.
        var later = await client.GetFromJsonAsync<Statement>($"/api/partners/customers/{customer.Id}/statement?from={Today.AddDays(1):yyyy-MM-dd}&to={Today.AddDays(2):yyyy-MM-dd}", Ct);
        later!.OpeningBalance.Should().Be(500m);
        later.Entries.Should().BeEmpty();
        later.ClosingBalance.Should().Be(500m);

        (await client.GetAsync($"/api/partners/customers/{customer.Id}/statement?from={Today:yyyy-MM-dd}&to={Today.AddDays(-1):yyyy-MM-dd}", Ct))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var xlsx = await client.GetAsync($"/api/partners/customers/{customer.Id}/statement/xlsx?lang=ar", Ct);
        xlsx.StatusCode.Should().Be(HttpStatusCode.OK);
        (await xlsx.Content.ReadAsByteArrayAsync(Ct))[..2].Should().Equal((byte)'P', (byte)'K');
        foreach (var lang in new[] { "fr", "ar" })
        {
            var pdf = await client.GetAsync($"/api/documents/customer-statement/{customer.Id}/pdf?lang={lang}&from={Today.AddMonths(-1):yyyy-MM-dd}", Ct);
            pdf.StatusCode.Should().Be(HttpStatusCode.OK, lang);
            System.Text.Encoding.ASCII.GetString(await pdf.Content.ReadAsByteArrayAsync(Ct), 0, 4).Should().Be("%PDF");
        }
    }

    [Fact]
    public async Task Every_seeded_partner_statement_closes_on_its_list_balance()
    {
        var client = await factory.LoginAsync();
        var to = Today.AddYears(5).ToString("yyyy-MM-dd");
        foreach (var kind in new[] { "customers", "suppliers" })
        {
            var partners = (await client.GetFromJsonAsync<Page<Partner>>($"/api/partners/{kind}?pageSize=100", Ct))!.Items;
            partners.Should().NotBeEmpty();
            foreach (var p in partners)
            {
                var s = await client.GetFromJsonAsync<Statement>($"/api/partners/{kind}/{p.Id}/statement?from=2000-01-01&to={to}", Ct);
                s!.ClosingBalance.Should().Be(p.Balance, $"{kind} {p.Code}");
                s.ClosingBalance.Should().Be(s.OpeningBalance + (kind == "customers" ? s.TotalDebit - s.TotalCredit : s.TotalCredit - s.TotalDebit));
            }
        }

        var supplier = (await client.GetFromJsonAsync<Page<Partner>>("/api/partners/suppliers", Ct))!.Items[0];
        (await client.GetAsync($"/api/documents/supplier-statement/{supplier.Id}/pdf?lang=ar-fr", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_statement_needs_the_payments_view()
    {
        var client = await factory.LoginAsync("magasin@demo.ma");
        var customer = (await client.GetFromJsonAsync<Page<Partner>>("/api/partners/customers", Ct))!.Items[0]; // warehouse role: partners, no payments
        (await client.GetAsync($"/api/partners/customers/{customer.Id}/statement", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
