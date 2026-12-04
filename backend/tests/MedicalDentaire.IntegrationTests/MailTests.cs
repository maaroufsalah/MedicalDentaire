using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class MailTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Partner(Guid Id);
    internal sealed record Doc(Guid Id, string Number, decimal TotalTtc);
    internal sealed record Draft(bool Enabled, List<string> To, string Subject, string Body, string Attachment);
    internal sealed record History(Guid Id, string To, string Subject, string Status, int? DunningLevel, List<string> Attachments);
    internal sealed record Row(Guid InvoiceId, string Number, int DaysOverdue, decimal Balance, int? LastLevel, int? SuggestedLevel, DateOnly? NextDate);
    internal sealed record Page(List<Row> Items, int Total);
    internal sealed record Group(Guid CustomerId, int Level, List<string> To, string Subject, string Body, decimal Total);
    internal sealed record Preview(bool Enabled, int Levels, List<Group> Groups);

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Invoice_e_mail_and_customer_reminder_go_through_the_queue()
    {
        var client = await factory.LoginAsync();
        var email = $"compta{Guid.NewGuid():N}"[..14] + "@clinique-atlas.ma";
        var customer = (await (await client.PostAsJsonAsync("/api/partners/customers", new
        {
            name = "Clinique Atlas " + Guid.NewGuid().ToString("N")[..6], type = "Clinic", isActive = true, creditLimit = 0m, email,
            contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
        }, Ct)).Content.ReadFromJsonAsync<Partner>(Ct))!;
        var variant = await StockTests.VariantAsync(client, "HAR-DES-1L");
        var draft = await (await client.PostAsJsonAsync("/api/sales/invoices", new
        {
            customerId = customer.Id, documentDate = Today,
            lines = new[] { new { variantId = variant.VariantId, quantity = 2m, unitPriceHt = 500m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        var invoice = (await (await client.PostAsync($"/api/sales/invoices/{draft!.Id}/issue", null, Ct)).Content.ReadFromJsonAsync<Doc>(Ct))!;

        // Disabled by default: refused with a stable code.
        var refused = await client.PostAsJsonAsync($"/api/mail/documents/invoice/{invoice.Id}/send",
            new { language = "Fr", to = new[] { email }, subject = "Facture", body = "Bonjour" }, Ct);
        refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await refused.Content.ReadFromJsonAsync<JsonObject>(Ct))!["code"]!.GetValue<string>().Should().Be("MAIL_DISABLED");

        var saved = await client.PutAsJsonAsync("/api/mail/settings", new
        {
            enabled = true, host = "smtp.example.test", port = 587, security = "StartTls", username = "erp", password = "s3cret-Smtp",
            clearPassword = false, senderName = "Medical Dentaire", senderAddress = "ventes@example.test", replyTo = (string?)null, dunningLevelDays = new[] { 0, 15, 30 },
        }, Ct);
        saved.IsSuccessStatusCode.Should().BeTrue(await saved.Content.ReadAsStringAsync(Ct));
        var settingsJson = await client.GetStringAsync("/api/mail/settings", Ct);
        settingsJson.Should().Contain("\"hasPassword\":true").And.NotContain("s3cret");

        try
        {
            var prepared = (await client.GetFromJsonAsync<Draft>($"/api/mail/documents/invoice/{invoice.Id}/draft?lang=Fr", Ct))!;
            prepared.Enabled.Should().BeTrue();
            prepared.To.Should().Equal(email);
            prepared.Subject.Should().Contain(invoice.Number);
            prepared.Body.Should().Contain("1 200,00 MAD");

            var sent = await client.PostAsJsonAsync($"/api/mail/documents/invoice/{invoice.Id}/send",
                new { language = "Fr", to = prepared.To, cc = new[] { "direction@clinique-atlas.ma" }, subject = prepared.Subject, body = prepared.Body }, Ct);
            sent.IsSuccessStatusCode.Should().BeTrue(await sent.Content.ReadAsStringAsync(Ct));
            (await sent.Content.ReadFromJsonAsync<History>(Ct))!.Status.Should().Be("Queued");

            var history = await WaitAsync(() => client.GetFromJsonAsync<List<History>>($"/api/mail/documents/invoice/{invoice.Id}/history", Ct), h => h![0].Status != "Queued");
            history![0].Status.Should().Be("Sent");
            history[0].Attachments.Should().ContainSingle().Which.Should().EndWith(".pdf");
            var fake = factory.Services.GetRequiredService<FakeEmailSender>();
            var message = fake.Sent.Last(m => m.Message.Subject == prepared.Subject);
            message.Smtp.Password.Should().Be("s3cret-Smtp");
            message.Message.Cc.Should().Equal("direction@clinique-atlas.ma");
            message.Message.Attachments.Single().Content.Take(4).Should().Equal("%PDF"u8.ToArray());

            // 40 days overdue, never reminded → level 1; after sending, level 2 comes 15 days later.
            await using (var connection = new NpgsqlConnection(factory.OwnerConnectionString))
            {
                await connection.OpenAsync(Ct);
                await using var update = new NpgsqlCommand("UPDATE invoices SET due_date = @due WHERE id = @id", connection);
                update.Parameters.AddWithValue("due", Today.AddDays(-40));
                update.Parameters.AddWithValue("id", invoice.Id);
                await update.ExecuteNonQueryAsync(Ct);
            }

            var row = (await client.GetFromJsonAsync<Page>($"/api/sales/dunning?q={invoice.Number}", Ct))!.Items.Single();
            row.DaysOverdue.Should().Be(40);
            row.SuggestedLevel.Should().Be(1);
            row.LastLevel.Should().BeNull();

            var preview = (await (await client.PostAsJsonAsync("/api/sales/dunning/preview", new { invoiceIds = new[] { invoice.Id }, language = "Fr" }, Ct))
                .Content.ReadFromJsonAsync<Preview>(Ct))!;
            var group = preview.Groups.Single();
            group.Level.Should().Be(1);
            group.Total.Should().Be(1200m);
            group.Body.Should().Contain(invoice.Number).And.Contain("40 jours de retard");

            var reminded = await client.PostAsJsonAsync("/api/sales/dunning/send", new
            {
                language = "Fr", attachStatement = true,
                groups = new[] { new { group.CustomerId, invoiceIds = new[] { invoice.Id }, group.Level, group.To, group.Subject, group.Body } },
            }, Ct);
            reminded.IsSuccessStatusCode.Should().BeTrue(await reminded.Content.ReadAsStringAsync(Ct));

            var after = (await client.GetFromJsonAsync<Page>($"/api/sales/dunning?q={invoice.Number}", Ct))!.Items.Single();
            after.LastLevel.Should().Be(1);
            after.SuggestedLevel.Should().BeNull();
            after.NextDate.Should().Be(Today.AddDays(15));

            var customerHistory = await client.GetStringAsync($"/api/sales/dunning/customers/{customer.Id}", Ct);
            customerHistory.Should().Contain(invoice.Number);
        }
        finally
        {
            (await client.PutAsJsonAsync("/api/mail/settings", new
            {
                enabled = false, host = "smtp.example.test", port = 587, security = "StartTls", username = "erp", password = (string?)null,
                clearPassword = true, senderName = "Medical Dentaire", senderAddress = "ventes@example.test", replyTo = (string?)null, dunningLevelDays = new[] { 0, 15, 30 },
            }, Ct)).EnsureSuccessStatusCode();
        }
    }

    private static async Task<T> WaitAsync<T>(Func<Task<T>> read, Func<T, bool> done)
    {
        var value = await read();
        for (var i = 0; i < 60 && !done(value); i++)
        {
            await Task.Delay(250, Ct);
            value = await read();
        }

        return value;
    }
}
