using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory factory)
{
    [Fact]
    public async Task Login_sets_cookies_and_me_returns_permissions()
    {
        var client = await factory.LoginAsync();

        var me = await client.GetFromJsonAsync<MeDto>("/api/auth/me", TestContext.Current.CancellationToken);

        me!.Email.Should().Be("admin@demo.ma");
        me.Permissions.Should().Contain("Stock.Adjust");
    }

    [Fact]
    public async Task Wrong_password_is_rejected_with_401()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "admin@demo.ma", password = "nope" }, TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_rotates_the_session()
    {
        var client = await factory.LoginAsync("ventes@demo.ma");
        var first = await client.PostAsync("/api/auth/refresh", null, TestContext.Current.CancellationToken);
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await client.PostAsync("/api/auth/refresh", null, TestContext.Current.CancellationToken);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Anonymous_call_is_401()
    {
        var response = await factory.CreateClient().GetAsync("/api/auth/me", TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private sealed record MeDto(string Email, string[] Permissions);
}
