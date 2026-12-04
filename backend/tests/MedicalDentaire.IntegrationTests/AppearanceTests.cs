using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AppearanceTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record Session(string Palette, string? PreferredPalette, string DefaultPalette, bool AllowUserPalette);
    private sealed record Appearance(string DefaultPalette, bool AllowUserPalette, List<string> Palettes);

    private static async Task<Session> SessionAsync(HttpClient client) => (await client.GetFromJsonAsync<Session>("/api/auth/me", Ct))!;

    [Fact]
    public async Task User_palette_follows_the_profile_and_the_tenant_rules()
    {
        var admin = await factory.LoginAsync();
        try
        {
            // Nothing chosen: the product default, which is the historical look.
            var appearance = (await admin.GetFromJsonAsync<Appearance>("/api/settings/appearance", Ct))!;
            appearance.Palettes.Should().Contain(["medical", "blue", "slate"]);
            (await SessionAsync(admin)).Palette.Should().Be("medical");

            // The user's pick is saved on the profile; an unknown id is ignored.
            (await admin.PutAsJsonAsync("/api/auth/me/preferences", new { palette = "blue" }, Ct)).EnsureSuccessStatusCode();
            (await admin.PutAsJsonAsync("/api/auth/me/preferences", new { palette = "neon" }, Ct)).EnsureSuccessStatusCode();
            var mine = await SessionAsync(admin);
            mine.PreferredPalette.Should().Be("blue");
            mine.Palette.Should().Be("blue");

            // Tenant default: applies to users who chose nothing, not to this one.
            (await admin.PutAsJsonAsync("/api/settings/appearance", new { defaultPalette = "slate", allowUserPalette = true }, Ct)).EnsureSuccessStatusCode();
            mine = await SessionAsync(admin);
            mine.DefaultPalette.Should().Be("slate");
            mine.Palette.Should().Be("blue");
            (await admin.PutAsJsonAsync("/api/settings/appearance", new { defaultPalette = "neon", allowUserPalette = true }, Ct))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Choice disabled: the tenant default wins and a new pick is ignored, the former pick is kept for later.
            (await admin.PutAsJsonAsync("/api/settings/appearance", new { defaultPalette = "slate", allowUserPalette = false }, Ct)).EnsureSuccessStatusCode();
            (await admin.PutAsJsonAsync("/api/auth/me/preferences", new { palette = "violet" }, Ct)).EnsureSuccessStatusCode();
            mine = await SessionAsync(admin);
            mine.AllowUserPalette.Should().BeFalse();
            mine.Palette.Should().Be("slate");
            mine.PreferredPalette.Should().Be("blue");

            // Allowed again: the user's own pick comes back; « default » follows the tenant again.
            (await admin.PutAsJsonAsync("/api/settings/appearance", new { defaultPalette = "slate", allowUserPalette = true }, Ct)).EnsureSuccessStatusCode();
            (await SessionAsync(admin)).Palette.Should().Be("blue");
            (await admin.PutAsJsonAsync("/api/auth/me/preferences", new { palette = "default" }, Ct)).EnsureSuccessStatusCode();
            mine = await SessionAsync(admin);
            mine.PreferredPalette.Should().BeNull();
            mine.Palette.Should().Be("slate");
        }
        finally
        {
            // Shared demo tenant: leave it as other tests expect it.
            await admin.PutAsJsonAsync("/api/settings/appearance", new { defaultPalette = "medical", allowUserPalette = true }, Ct);
            await admin.PutAsJsonAsync("/api/auth/me/preferences", new { palette = "default" }, Ct);
        }
    }

    [Fact]
    public async Task Tenant_palette_needs_the_settings_rights()
    {
        var anonymous = factory.CreateClient();
        (await anonymous.GetAsync("/api/settings/appearance", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonymous.PutAsJsonAsync("/api/settings/appearance", new { defaultPalette = "blue", allowUserPalette = true }, Ct))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
