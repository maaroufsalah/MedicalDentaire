using System.Net;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

/// <summary>
/// Calls every parameterless GET endpoint as the admin: catches queries EF Core cannot translate,
/// which only fail at runtime and slip through when a screen has no dedicated test.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ReadEndpointSmokeTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Binary outputs (PDF, spreadsheets, files) are covered by the printing tests.</summary>
    private static readonly string[] BinaryMarkers = ["pdf", "xlsx", "csv", "export", "print", "label", "files", "logo", "template"];

    [Theory]
    [InlineData("/api/stock/valuation")]
    [InlineData("/api/stock/alerts")]
    [InlineData("/api/dashboard")]
    [InlineData("/api/accounting/vat?side=Collected&from=2026-01-01&to=2026-12-31")]
    [InlineData("/api/accounting/vat?side=Deductible&from=2026-01-01&to=2026-12-31")]
    [InlineData("/api/accounting/entries?from=2026-01-01&to=2026-12-31")]
    [InlineData("/api/accounting/aged-balance?kind=Customer")]
    [InlineData("/api/accounting/aged-balance?kind=Supplier")]
    [InlineData("/api/accounting/late-payments?year=2026&quarter=4")]
    [InlineData("/api/accounting/stamp-duty?year=2026&month=12")]
    public async Task Stock_and_dashboard_reads_succeed_for_the_admin(string url)
    {
        var client = await factory.LoginAsync();
        var response = await client.GetAsync(url, Ct);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Every_parameterless_get_endpoint_answers_without_a_server_error()
    {
        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true
                        && e.RoutePattern.Parameters.Count == 0
                        && e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains("GET") == true)
            .Select(e => e.RoutePattern.RawText!)
            .Where(r => !BinaryMarkers.Any(m => r.Contains(m, StringComparison.OrdinalIgnoreCase)))
            .Distinct()
            .ToList();
        routes.Should().Contain("/api/stock/valuation");

        var client = await factory.LoginAsync();
        var failures = new List<string>();
        foreach (var route in routes)
        {
            var response = await client.GetAsync(route, Ct);
            if ((int)response.StatusCode >= 500) failures.Add($"{route}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync(Ct)}");
        }

        failures.Should().BeEmpty();
    }
}
