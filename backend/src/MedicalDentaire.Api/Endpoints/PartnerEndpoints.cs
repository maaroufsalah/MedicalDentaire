using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Partners;

namespace MedicalDentaire.Api.Endpoints;

internal static class PartnerEndpoints
{
    public static void MapPartners(this IEndpointRouteBuilder api)
    {
        foreach (var (path, kind) in new[] { ("customers", PartnerKind.Customer), ("suppliers", PartnerKind.Supplier) })
        {
            var g = api.MapGroup($"/partners/{path}").WithTags("Partners");
            g.MapGet("/", ([AsParameters] PageRequest page, CustomerType? type, bool? active, IDispatcher d, CancellationToken ct) =>
                d.Query(new ListPartners(kind, page, type, active), ct)).RequirePermission(Permissions.Partners.View);
            g.MapGet("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetPartner(kind, id), ct)).RequirePermission(Permissions.Partners.View);
            g.MapPost("/", (PartnerDto body, IDispatcher d, CancellationToken ct) => d.Send(new SavePartner(kind, body with { Id = null }), ct)).RequirePermission(Permissions.Partners.Manage);
            g.MapPut("/{id:guid}", (Guid id, PartnerDto body, IDispatcher d, CancellationToken ct) => d.Send(new SavePartner(kind, body with { Id = id }), ct)).RequirePermission(Permissions.Partners.Manage);
            g.MapDelete("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeletePartner(kind, id), ct)).RequirePermission(Permissions.Partners.Manage);
        }

        api.MapGet("/partners/customer-type-price-lists", (IDispatcher d, CancellationToken ct) => d.Query(new ListTypePriceLists(), ct))
            .WithTags("Partners").RequirePermission(Permissions.Partners.View);
        api.MapPut("/partners/customer-type-price-lists", (IReadOnlyList<TypePriceListDto> items, IDispatcher d, CancellationToken ct) => d.Send(new SaveTypePriceLists(items), ct))
            .WithTags("Partners").RequirePermission(Permissions.Catalog.ManagePrices);
    }
}
