using System.Text.Json;

namespace MedicalDentaire.Api.Endpoints;

/// <summary>
/// Optional body <c>{ "creditOverrideReason": "…" }</c> of the actions checked against the customer's credit limit
/// (confirm an order, validate a delivery note, issue an invoice). The same routes still accept an empty body.
/// </summary>
internal static class CreditOverride
{
    private sealed record Body(string? CreditOverrideReason);

    public static async Task<string?> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        if (request.ContentLength is null or 0 || request.HasJsonContentType() is false) return null;
        try
        {
            var body = await request.ReadFromJsonAsync<Body>(JsonSerializerOptions.Web, ct);
            return string.IsNullOrWhiteSpace(body?.CreditOverrideReason) ? null : body.CreditOverrideReason.Trim();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
