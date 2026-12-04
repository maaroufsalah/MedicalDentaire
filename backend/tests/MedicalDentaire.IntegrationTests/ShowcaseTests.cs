using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ShowcaseTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Host = "altima.ma";

    [Fact]
    public async Task Public_site_is_anonymous_and_comes_from_the_tenant_settings()
    {
        var anonymous = factory.CreateClient();
        var site = (await anonymous.GetFromJsonAsync<JsonObject>($"/api/public/site?host={Host}", Ct))!;

        site["published"]!.GetValue<bool>().Should().BeTrue();
        site["sector"]!.GetValue<string>().Should().Be("medical-dental");
        // Name from the company settings (trade name), never the product's.
        site["branding"]!["name"]!.GetValue<string>().Should().Be("Medical Dentaire");
        site["company"]!["ice"].Should().BeNull("legal identifiers are hidden on the public site unless the tenant shows them");
        var content = site["content"]!;
        content["sections"]!.AsArray().Select(s => s!["key"]!.GetValue<string>())
            .Should().Equal("hero", "products", "services", "why", "brands", "about", "contact");
        content["hero"]!["title"]!["ar"]!.GetValue<string>().Should().NotBeEmpty();
        content["serviceItems"]!.AsArray().Should().HaveCount(5);
    }

    [Fact]
    public async Task Admin_edits_the_site_and_the_public_page_follows()
    {
        var admin = await factory.LoginAsync();
        var settings = (await admin.GetFromJsonAsync<JsonObject>("/api/settings/showcase", Ct))!;
        var content = settings["content"]!.AsObject();

        // Links on a public page must be real web addresses.
        content["shopUrl"] = "javascript:alert(1)";
        var refused = await admin.PutAsJsonAsync("/api/settings/showcase", new { isPublished = true, content }, Ct);
        refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        content["shopUrl"] = "https://boutique.example.ma";
        content["hero"]!["title"]!["fr"] = "  Titre modifié  ";
        content["figures"]!.AsArray().Add(new JsonObject { ["value"] = "", ["label"] = new JsonObject { ["fr"] = "vide", ["ar"] = "" } });
        var image = await UploadAsync(admin);
        content["about"]!["imageId"] = image;
        var saved = await admin.PutAsJsonAsync("/api/settings/showcase", new { isPublished = true, content }, Ct);
        saved.IsSuccessStatusCode.Should().BeTrue(await saved.Content.ReadAsStringAsync(Ct));

        var anonymous = factory.CreateClient();
        var site = (await anonymous.GetFromJsonAsync<JsonObject>($"/api/public/site?host={Host}", Ct))!;
        site["content"]!["hero"]!["title"]!["fr"]!.GetValue<string>().Should().Be("Titre modifié");
        site["content"]!["shopUrl"]!.GetValue<string>().Should().Be("https://boutique.example.ma");
        site["content"]!["figures"]!.AsArray().Should().HaveCount(4, "a figure without value is dropped");

        // The uploaded image is public; an ordinary upload is not.
        (await anonymous.GetAsync($"/api/public/files/{image}", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        var privateFile = await UploadAsync(admin, "/api/files");
        (await anonymous.GetAsync($"/api/public/files/{privateFile}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // An image id that was not uploaded through the site screen is refused.
        content["hero"]!["imageId"] = privateFile;
        (await admin.PutAsJsonAsync("/api/settings/showcase", new { isPublished = true, content }, Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        content["hero"]!["imageId"] = null;

        // Switched off: no content, the root shows the sign-in page; branding stays available for it.
        (await admin.PutAsJsonAsync("/api/settings/showcase", new { isPublished = false, content }, Ct)).EnsureSuccessStatusCode();
        var off = (await anonymous.GetFromJsonAsync<JsonObject>($"/api/public/site?host={Host}", Ct))!;
        off["published"]!.GetValue<bool>().Should().BeFalse();
        off["content"].Should().BeNull();
        off["branding"]!["name"]!.GetValue<string>().Should().NotBeEmpty();

        // Back to the sector template, published.
        (await admin.PostAsync("/api/settings/showcase/reset", null, Ct)).EnsureSuccessStatusCode();
        var reset = (await admin.GetFromJsonAsync<JsonObject>("/api/settings/showcase", Ct))!;
        (await admin.PutAsJsonAsync("/api/settings/showcase", new { isPublished = true, content = reset["content"] }, Ct)).EnsureSuccessStatusCode();
        reset["content"]!["hero"]!["title"]!["fr"]!.GetValue<string>().Should().NotBe("Titre modifié");
    }

    [Fact]
    public async Task Contact_form_lands_in_the_sales_list_and_robots_are_ignored()
    {
        var anonymous = factory.CreateClient();
        var marker = "Cabinet " + Guid.NewGuid().ToString("N")[..8];

        // Honeypot filled: same answer, nothing stored.
        (await anonymous.PostAsJsonAsync("/api/public/contact", new
        {
            host = Host, name = "Robot", organization = marker + " robot", email = "bot@example.test", message = "Buy now", locale = "fr", website = "http://spam.example",
        }, Ct)).StatusCode.Should().Be(HttpStatusCode.Accepted);

        // No phone and no e-mail: nobody could answer.
        (await anonymous.PostAsJsonAsync("/api/public/contact", new { host = Host, name = "Dr Benali", message = "Bonjour, un devis svp", locale = "fr" }, Ct))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await anonymous.PostAsJsonAsync("/api/public/contact", new
        {
            host = Host, name = "Dr Benali", organization = marker, phone = "+212 600 00 00 00", message = "Demande de devis pour des gants nitrile.", locale = "ar",
        }, Ct)).StatusCode.Should().Be(HttpStatusCode.Accepted);

        // The sales role sees and follows it up; the robot's message is not there.
        var sales = await factory.LoginAsync("ventes@demo.ma");
        var page = (await sales.GetFromJsonAsync<JsonObject>($"/api/contact-requests?q={Uri.EscapeDataString(marker)}", Ct))!;
        page["total"]!.GetValue<int>().Should().Be(1);
        var row = page["items"]![0]!;
        row["status"]!.GetValue<string>().Should().Be("New");
        row["locale"]!.GetValue<string>().Should().Be("ar");

        var updated = await sales.PutAsJsonAsync($"/api/contact-requests/{row["id"]}", new { status = "Done", notes = "Rappelé, devis envoyé." }, Ct);
        updated.IsSuccessStatusCode.Should().BeTrue(await updated.Content.ReadAsStringAsync(Ct));

        // The warehouse role has no access.
        var warehouse = await factory.LoginAsync("magasin@demo.ma");
        (await warehouse.GetAsync("/api/contact-requests", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    internal static readonly byte[] Png =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
        0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x63, 0x60, 0x00, 0x02, 0x00,
        0x00, 0x05, 0x00, 0x01, 0xE9, 0xFA, 0xDC, 0xD8, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82,
    ];

    private static async Task<string> UploadAsync(HttpClient client, string url = "/api/settings/showcase/images")
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "photo.png");
        var response = await client.PostAsync(url, form, Ct);
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<JsonObject>(Ct))!["id"]!.GetValue<string>();
    }
}
