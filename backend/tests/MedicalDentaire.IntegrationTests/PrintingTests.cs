using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

/// <summary>Purchasing and POS printouts, location labels and the company logo used in document headers.</summary>
[Collection(ApiCollection.Name)]
public sealed class PrintingTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>1 × 1 transparent PNG.</summary>
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    internal sealed record Created(Guid Id, string Number);
    internal sealed record Receipt(Guid InvoiceId, string InvoiceNumber, decimal TotalTtc, decimal Paid, decimal Change);
    internal sealed record Register(Guid Id, string Code, Guid? OpenSessionId);
    internal sealed record Session(Guid Id);
    internal sealed record Page<T>(List<T> Items);
    internal sealed record Supplier(Guid Id);
    internal sealed record Profile(Guid? LogoFileId, decimal? ShareCapital);

    private static async Task<byte[]> PdfAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url, Ct);
        response.StatusCode.Should().Be(HttpStatusCode.OK, url + " " + await response.Content.ReadAsStringAsync(Ct));
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        var bytes = await response.Content.ReadAsByteArrayAsync(Ct);
        System.Text.Encoding.ASCII.GetString(bytes, 0, 4).Should().Be("%PDF", url);
        return bytes;
    }

    [Fact]
    public async Task Purchase_order_and_goods_receipt_print_in_french_and_arabic()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var variant = await StockTests.VariantAsync(client, "SEP-AIG30C");
        var supplier = (await client.GetFromJsonAsync<Page<Supplier>>("/api/partners/suppliers?q=Septodont", Ct))!.Items[0].Id;
        var order = await (await client.PostAsJsonAsync("/api/purchasing/orders", new
        {
            supplierId = supplier, warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 10m, unitPriceHt = 100m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<Created>(Ct);
        (await client.PostAsJsonAsync($"/api/purchasing/orders/{order!.Id}/status", new { status = "Confirmed" }, Ct)).EnsureSuccessStatusCode();
        var receipt = await (await client.PostAsJsonAsync("/api/purchasing/receipts", new { purchaseOrderId = order.Id }, Ct)).Content.ReadFromJsonAsync<Created>(Ct);
        var lot = "PR-" + Guid.NewGuid().ToString("N")[..6];
        (await client.PostAsJsonAsync($"/api/purchasing/receipts/{receipt!.Id}/scan", new { variantId = variant.VariantId, quantity = 7m, lotNumber = lot, expiryDate = "2029-06-30" }, Ct))
            .EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/purchasing/receipts/{receipt.Id}/validate", null, Ct)).EnsureSuccessStatusCode();

        foreach (var lang in new[] { "fr", "ar", "ar-fr" })
        {
            await PdfAsync(client, $"/api/documents/purchase-order/{order.Id}/pdf?lang={lang}");
            await PdfAsync(client, $"/api/documents/goods-receipt/{receipt.Id}/pdf?lang={lang}");
        }

        (await client.GetAsync($"/api/documents/goods-receipt/{Guid.NewGuid()}/pdf", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Pos_ticket_prints_for_the_cashier_in_french_and_arabic()
    {
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var register = (await cashier.GetFromJsonAsync<List<Register>>("/api/cash/registers", Ct))!.Single(r => r.Code == "CAISSE-1");
        var sessionId = register.OpenSessionId
            ?? (await (await cashier.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 0m }, Ct)).Content.ReadFromJsonAsync<Session>(Ct))!.Id;
        var variant = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        var sale = await cashier.PostAsJsonAsync("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = variant.VariantId, quantity = 1m, discountPercent = 0m } },
            payments = new[] { new { method = "Cash", amount = 500m } },
        }, Ct);
        sale.IsSuccessStatusCode.Should().BeTrue(await sale.Content.ReadAsStringAsync(Ct));
        var receipt = (await sale.Content.ReadFromJsonAsync<Receipt>(Ct))!;

        await PdfAsync(cashier, $"/api/documents/pos-ticket/{receipt.InvoiceId}/pdf?lang=fr&tendered=500");
        await PdfAsync(cashier, $"/api/documents/pos-ticket/{receipt.InvoiceId}/pdf?lang=ar");
        (await cashier.GetAsync($"/api/documents/pos-ticket/{Guid.NewGuid()}/pdf", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Location_labels_print_for_selected_locations()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var url = $"/api/stock/warehouses/{main.Id}/location-labels";
        foreach (var body in new object[] { new { locationIds = new[] { main.Locations[0].Id }, format = "A4Sheet24" }, new { locationIds = (Guid[]?)null, format = "Thermal50x30" } })
        {
            var response = await client.PostAsJsonAsync(url, body, Ct);
            response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        }
    }

    [Fact]
    public async Task Company_logo_upload_checks_size_and_type_and_prints()
    {
        var client = await factory.LoginAsync();
        static MultipartFormDataContent Form(byte[] bytes, string type, string name)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue(type);
            return new MultipartFormDataContent { { file, "file", name } };
        }

        var tooLarge = Png.Concat(new byte[1100 * 1024]).ToArray();
        (await client.PostAsync("/api/settings/company/logo", Form(tooLarge, "image/png", "logo.png"), Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PostAsync("/api/settings/company/logo", Form("GIF89a......"u8.ToArray(), "image/gif", "logo.gif"), Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PostAsync("/api/settings/company/logo", Form("not an image"u8.ToArray(), "image/png", "logo.png"), Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var uploaded = await client.PostAsync("/api/settings/company/logo", Form(Png, "image/png", "logo.png"), Ct);
        uploaded.StatusCode.Should().Be(HttpStatusCode.OK, await uploaded.Content.ReadAsStringAsync(Ct));
        (await uploaded.Content.ReadFromJsonAsync<Profile>(Ct))!.LogoFileId.Should().NotBeNull();

        // The form keeps the logo it did not send and stores the share capital.
        var profile = (await client.GetFromJsonAsync<JsonObject>("/api/settings/company", Ct))!;
        profile["shareCapital"] = 100000m;
        profile["logoFileId"] = null;
        var saved = await (await client.PutAsJsonAsync("/api/settings/company", profile, Ct)).Content.ReadFromJsonAsync<Profile>(Ct);
        saved!.ShareCapital.Should().Be(100000m);
        saved.LogoFileId.Should().NotBeNull();

        var invoices = (await client.GetFromJsonAsync<Page<Created>>("/api/sales/invoices", Ct))!.Items;
        if (invoices.Count > 0) await PdfAsync(client, $"/api/documents/invoice/{invoices[0].Id}/pdf?lang=ar-fr");

        var removed = await client.DeleteAsync("/api/settings/company/logo", Ct);
        (await removed.Content.ReadFromJsonAsync<Profile>(Ct))!.LogoFileId.Should().BeNull();

        var cashier = await factory.LoginAsync("caisse@demo.ma");
        (await cashier.PostAsync("/api/settings/company/logo", Form(Png, "image/png", "logo.png"), Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
