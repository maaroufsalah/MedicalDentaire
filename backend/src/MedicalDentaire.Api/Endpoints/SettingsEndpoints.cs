using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Identity;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Application.Settings;

namespace MedicalDentaire.Api.Endpoints;

internal static class SettingsEndpoints
{
    public sealed record SaveRequest(string Name, string? Code, string? NameAr, Guid? ParentId);
    public sealed record TaxRateRequest(string Code, string Name, decimal Rate, bool IsDefault, bool IsActive);
    public sealed record PaymentTermRequest(string Name, int Days, bool EndOfMonth);
    public sealed record SequenceRequest(string Prefix, int Padding);
    public sealed record UserUpdateRequest(string FullName, bool IsActive, string PreferredLocale, IReadOnlyList<Guid> RoleIds);
    public sealed record PasswordRequest(string Password);
    public sealed record RoleRequest(string Name, string? Description, IReadOnlyList<string> Permissions);

    public static void MapSettings(this IEndpointRouteBuilder api)
    {
        var settings = api.MapGroup("/settings").WithTags("Settings");

        settings.MapGet("/company", (IDispatcher d, CancellationToken ct) => d.Query(new GetCompanyProfile(), ct)).RequirePermission(Permissions.Settings.View);
        settings.MapPut("/company", (CompanyProfileDto body, IDispatcher d, CancellationToken ct) => d.Send(new UpdateCompanyProfile(body), ct)).RequirePermission(Permissions.Settings.Manage);
        settings.MapPost("/company/logo", async (IFormFile file, IDispatcher d, CancellationToken ct) =>
        {
            // Read one byte past the limit at most: enough for the validator to reject an oversized file without buffering it whole.
            await using var input = file.OpenReadStream();
            var buffer = new byte[Math.Min(file.Length, 500 * 1024 + 1)];
            await input.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);
            return await d.Send(new SetCompanyLogo(buffer, file.ContentType ?? "", file.FileName), ct);
        }).DisableAntiforgery().RequirePermission(Permissions.Settings.Manage);
        settings.MapDelete("/company/logo", (IDispatcher d, CancellationToken ct) => d.Send(new RemoveCompanyLogo(), ct)).RequirePermission(Permissions.Settings.Manage);
        settings.MapPost("/company/favicon", async (IFormFile file, IDispatcher d, CancellationToken ct) =>
        {
            await using var input = file.OpenReadStream();
            var buffer = new byte[Math.Min(file.Length, 500 * 1024 + 1)];
            await input.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);
            return await d.Send(new SetCompanyLogo(buffer, file.ContentType ?? "", file.FileName, BrandAsset.Favicon), ct);
        }).DisableAntiforgery().RequirePermission(Permissions.Settings.Manage);
        settings.MapDelete("/company/favicon", (IDispatcher d, CancellationToken ct) => d.Send(new RemoveCompanyLogo(BrandAsset.Favicon), ct)).RequirePermission(Permissions.Settings.Manage);

        settings.MapGet("/tax-rates", (IDispatcher d, CancellationToken ct) => d.Query(new ListTaxRates(), ct)).RequirePermission(Permissions.Catalog.View);
        settings.MapPost("/tax-rates", (TaxRateRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveTaxRate(null, b.Code, b.Name, b.Rate, b.IsDefault, b.IsActive), ct)).RequirePermission(Permissions.Settings.Manage);
        settings.MapPut("/tax-rates/{id:guid}", (Guid id, TaxRateRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveTaxRate(id, b.Code, b.Name, b.Rate, b.IsDefault, b.IsActive), ct)).RequirePermission(Permissions.Settings.Manage);
        settings.MapDelete("/tax-rates/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeleteTaxRate(id), ct)).RequirePermission(Permissions.Settings.Manage);

        settings.MapGet("/payment-terms", (IDispatcher d, CancellationToken ct) => d.Query(new ListPaymentTerms(), ct)).RequirePermission(Permissions.Partners.View);
        settings.MapPost("/payment-terms", (PaymentTermRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePaymentTerm(null, b.Name, b.Days, b.EndOfMonth), ct)).RequirePermission(Permissions.Settings.Manage);
        settings.MapPut("/payment-terms/{id:guid}", (Guid id, PaymentTermRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePaymentTerm(id, b.Name, b.Days, b.EndOfMonth), ct)).RequirePermission(Permissions.Settings.Manage);
        settings.MapDelete("/payment-terms/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeletePaymentTerm(id), ct)).RequirePermission(Permissions.Settings.Manage);

        settings.MapGet("/sequences", (IDispatcher d, CancellationToken ct) => d.Query(new ListSequences(), ct)).RequirePermission(Permissions.Settings.View);
        settings.MapPut("/sequences/{id:guid}", (Guid id, SequenceRequest b, IDispatcher d, CancellationToken ct) => d.Send(new UpdateSequence(id, b.Prefix, b.Padding), ct)).RequirePermission(Permissions.Settings.Manage);

        // Units, brands and categories share one shape.
        foreach (var (path, kind) in new[] { ("units", NamedKind.Unit), ("brands", NamedKind.Brand), ("categories", NamedKind.Category) })
        {
            var g = api.MapGroup($"/catalog/{path}").WithTags("Catalog");
            g.MapGet("/", ([AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListNamed(kind, page), ct)).RequirePermission(Permissions.Catalog.View);
            g.MapPost("/", (SaveRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveNamed(kind, null, b.Name, b.Code, b.NameAr, b.ParentId), ct)).RequirePermission(Permissions.Catalog.Manage);
            g.MapPut("/{id:guid}", (Guid id, SaveRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveNamed(kind, id, b.Name, b.Code, b.NameAr, b.ParentId), ct)).RequirePermission(Permissions.Catalog.Manage);
            g.MapDelete("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeleteNamed(kind, id), ct)).RequirePermission(Permissions.Catalog.Manage);
        }

        var users = api.MapGroup("/users").WithTags("Users");
        users.MapGet("/", ([AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListUsers(page), ct)).RequirePermission(Permissions.Users.View);
        users.MapPost("/", (CreateUser b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Users.Manage);
        users.MapPut("/{id:guid}", (Guid id, UserUpdateRequest b, IDispatcher d, CancellationToken ct) => d.Send(new UpdateUser(id, b.FullName, b.IsActive, b.PreferredLocale, b.RoleIds), ct)).RequirePermission(Permissions.Users.Manage);
        users.MapPut("/{id:guid}/password", (Guid id, PasswordRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ResetUserPassword(id, b.Password), ct)).RequirePermission(Permissions.Users.Manage);

        var roles = api.MapGroup("/roles").WithTags("Users");
        roles.MapGet("/", (IDispatcher d, CancellationToken ct) => d.Query(new ListRoles(), ct)).RequirePermission(Permissions.Users.View);
        roles.MapGet("/permissions", () => Permissions.All).RequirePermission(Permissions.Users.View);
        roles.MapPost("/", (RoleRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveRole(null, b.Name, b.Description, b.Permissions), ct)).RequirePermission(Permissions.Users.ManageRoles);
        roles.MapPut("/{id:guid}", (Guid id, RoleRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveRole(id, b.Name, b.Description, b.Permissions), ct)).RequirePermission(Permissions.Users.ManageRoles);
        roles.MapDelete("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeleteRole(id), ct)).RequirePermission(Permissions.Users.ManageRoles);

        api.MapGet("/audit-logs", ([AsParameters] PageRequest page, string? entityType, Guid? userId, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListAuditLogs(page, entityType, userId, from, to), ct)).WithTags("Audit").RequirePermission(Permissions.Audit.View);
    }
}
