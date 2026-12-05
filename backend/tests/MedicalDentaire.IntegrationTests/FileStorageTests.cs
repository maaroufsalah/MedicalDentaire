using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class FileStorageTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<HttpResponseMessage> PostFileAsync(HttpClient client, string url, byte[] bytes, string name, string type = "image/png")
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        form.Add(file, "file", name);
        return await client.PostAsync(url, form, Ct);
    }

    [Fact]
    public async Task Uploads_are_checked_by_their_real_content_not_by_their_name()
    {
        var admin = await factory.LoginAsync();
        var svg = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");
        var refusedSvg = await PostFileAsync(admin, "/api/files", svg, "logo.svg", "image/svg+xml");
        refusedSvg.StatusCode.Should().NotBe(HttpStatusCode.OK);
        (await refusedSvg.Content.ReadAsStringAsync(Ct)).Should().Contain("FILE_TYPE_NOT_ALLOWED");

        // An executable renamed as a picture, with a picture's declared type.
        var exe = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00 };
        (await (await PostFileAsync(admin, "/api/files", exe, "photo.png")).Content.ReadAsStringAsync(Ct)).Should().Contain("FILE_TYPE_NOT_ALLOWED");

        var ok = await PostFileAsync(admin, "/api/files?entityType=GoodsReceiptLine&entityId=" + Guid.NewGuid(), ShowcaseTests.Png, "../../etc/passwd.png");
        ok.IsSuccessStatusCode.Should().BeTrue(await ok.Content.ReadAsStringAsync(Ct));
        var id = (await ok.Content.ReadFromJsonAsync<JsonObject>(Ct))!["id"]!.GetValue<Guid>();

        using var scope = factory.Services.CreateScope();
        var file = await factory.OwnerServices.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>().Files.IgnoreQueryFilters().SingleAsync(f => f.Id == id, Ct);
        file.Category.Should().Be(FileCategory.Attachment);
        file.StorageKey.Should().StartWith($"tenants/{file.TenantId:D}/attachments/goodsreceiptline/").And.NotContain("passwd").And.NotContain("..");
        file.OriginalName.Should().Be("passwd.png");
        file.Sha256.Should().HaveLength(64);

        var download = await admin.GetAsync($"/api/files/{id}", Ct);
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        download.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
    }

    [Fact]
    public async Task Private_files_stay_inside_their_tenant_and_signed_links_expire_with_their_token()
    {
        var admin = await factory.LoginAsync();
        var id = (await (await PostFileAsync(admin, "/api/files", ShowcaseTests.Png, "proof.png")).Content.ReadFromJsonAsync<JsonObject>(Ct))!["id"]!.GetValue<Guid>();

        var otherEmail = $"files-{Guid.NewGuid():N}@tenant.test";
        await CreateOtherTenantAdminAsync(otherEmail);
        var other = await factory.LoginAsync(otherEmail);
        (await other.GetAsync($"/api/files/{id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await other.GetAsync($"/api/files/{id}/link", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var anonymous = factory.CreateClient();
        (await anonymous.GetAsync($"/api/files/{id}", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonymous.GetAsync($"/api/public/files/{id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound, "an attachment is never public");

        var link = (await admin.GetFromJsonAsync<JsonObject>($"/api/files/{id}/link", Ct))!["url"]!.GetValue<string>();
        (await anonymous.GetAsync(link, Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await anonymous.GetAsync(link[..^4] + "AAAA", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Each_logo_slot_falls_back_and_the_public_footer_hides_legal_ids_by_default()
    {
        var admin = await factory.LoginAsync();
        // Other tests may have filled slots: start from the main logo only.
        foreach (var slot in new[] { "vertical", "dark", "symbol", "monochrome", "favicon", "app-icon-180", "app-icon-512" })
        {
            (await admin.DeleteAsync($"/api/settings/branding/{slot}", Ct)).EnsureSuccessStatusCode();
        }

        (await PostFileAsync(admin, "/api/settings/branding/primary", ShowcaseTests.Png, "logo.png")).EnsureSuccessStatusCode();
        var branding = (await admin.GetFromJsonAsync<JsonObject>("/api/settings/branding", Ct))!;
        var primary = branding["slots"]!["primary"]!.GetValue<Guid>();
        branding["resolved"]!["vertical"]!.GetValue<Guid>().Should().Be(primary, "the vertical logo falls back to the main one");
        branding["resolved"]!["dark"]!.GetValue<Guid>().Should().Be(primary);
        branding["resolved"]!["monochromeIsFallback"]!.GetValue<bool>().Should().BeTrue();

        // ICO is only for the browser tab.
        var ico = new byte[] { 0, 0, 1, 0, 1, 0, 16, 16, 0, 0, 1, 0, 32, 0 };
        (await (await PostFileAsync(admin, "/api/settings/branding/dark", ico, "x.ico", "image/x-icon")).Content.ReadAsStringAsync(Ct)).Should().Contain("FILE_TYPE_NOT_ALLOWED");
        (await PostFileAsync(admin, "/api/settings/branding/symbol", ShowcaseTests.Png, "s.png")).EnsureSuccessStatusCode();

        var site = (await factory.CreateClient().GetFromJsonAsync<JsonObject>("/api/public/site?host=altima.ma", Ct))!;
        var logos = site["branding"]!["logos"]!;
        logos["primary"]!.GetValue<Guid>().Should().Be(primary);
        logos["favicon"]!.GetValue<Guid>().Should().Be(logos["symbol"]!.GetValue<Guid>(), "the favicon falls back to the symbol");
        (await factory.CreateClient().GetAsync($"/api/public/files/{primary}", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        site["company"]!["ice"].Should().BeNull("ICE, RC and IF are confidential unless the tenant chooses to show them");
        site["company"]!["rc"].Should().BeNull();

        // Replacing a slot retires the previous file from the public endpoint.
        (await PostFileAsync(admin, "/api/settings/branding/primary", ShowcaseTests.Png, "logo2.png")).EnsureSuccessStatusCode();
        (await factory.CreateClient().GetAsync($"/api/public/files/{primary}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Validated_documents_are_archived_once_and_served_identically_afterwards()
    {
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var register = (await cashier.GetFromJsonAsync<List<PrintingTests.Register>>("/api/cash/registers", Ct))!.Single(r => r.Code == "CAISSE-1");
        var sessionId = register.OpenSessionId
            ?? (await (await cashier.PostAsJsonAsync("/api/cash/sessions", new { cashRegisterId = register.Id, openingFloat = 0m }, Ct)).Content.ReadFromJsonAsync<PrintingTests.Session>(Ct))!.Id;
        var variant = await StockTests.VariantAsync(cashier, "MED-GNT-M");
        var sale = await cashier.PostAsJsonAsync("/api/cash/pos", new
        {
            sessionId, lines = new[] { new { variantId = variant.VariantId, quantity = 1m, discountPercent = 0m } },
            payments = new[] { new { method = "Cash", amount = 500m } },
        }, Ct);
        sale.IsSuccessStatusCode.Should().BeTrue(await sale.Content.ReadAsStringAsync(Ct));
        var invoiceId = (await sale.Content.ReadFromJsonAsync<PrintingTests.Receipt>(Ct))!.InvoiceId;

        var admin = await factory.LoginAsync();
        var first = await admin.GetByteArrayAsync($"/api/documents/invoice/{invoiceId}/pdf?lang=fr", Ct);
        // The identity changes after issue: the archived copy must not.
        (await PostFileAsync(admin, "/api/settings/branding/vertical", ShowcaseTests.Png, "v.png")).EnsureSuccessStatusCode();
        var second = await admin.GetByteArrayAsync($"/api/documents/invoice/{invoiceId}/pdf?lang=fr", Ct);
        second.Should().Equal(first);

        using var scope = factory.Services.CreateScope();
        var archive = await factory.OwnerServices.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>().Files.IgnoreQueryFilters()
            .Where(f => f.Category == FileCategory.Document && f.EntityId == invoiceId).ToListAsync(Ct);
        archive.Should().ContainSingle();
        archive[0].StorageKey.Should().MatchRegex($"^tenants/{archive[0].TenantId:D}/documents/invoice/\\d{{4}}/[^/]+\\.pdf$");

        // The archive is never served through the generic file endpoint (no document permission check there).
        (await admin.GetAsync($"/api/files/{archive[0].Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task CreateOtherTenantAdminAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = new Tenant("Other", "other-" + Guid.NewGuid().ToString("N")[..6]);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(Ct);
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenant.Id);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User { TenantId = tenant.Id, Email = email, UserName = email, FullName = "Other" };
        (await users.CreateAsync(user, DemoSeeder.DemoPassword)).Succeeded.Should().BeTrue();
        var role = new Role { Name = "Administrator", NormalizedName = "ADMINISTRATOR", TenantId = tenant.Id, IsSystem = true };
        db.Roles.Add(role);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(Ct);
    }
}
