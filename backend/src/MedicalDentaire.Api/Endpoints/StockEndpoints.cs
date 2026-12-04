using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain.Stock;

namespace MedicalDentaire.Api.Endpoints;

internal static class StockEndpoints
{
    public sealed record OpenCountRequest(Guid WarehouseId, CountScope Scope, string? Notes);
    public sealed record RecordCountRequest(Guid VariantId, Guid LocationId, string? LotNumber, DateOnly? ExpiryDate, decimal Quantity, bool Replace);
    public sealed record LotStatusRequest(LotStatus Status);
    public sealed record MovementQuery(Guid? VariantId, Guid? ProductId, MovementType? Type, Guid? LotId, string? Lot, Guid? WarehouseId, Guid? UserId, DateOnly? From, DateOnly? To)
    {
        public MovementFilter ToFilter() => new(VariantId, ProductId, Type, LotId, Lot, WarehouseId, UserId, From, To);
    }

    public sealed record LocationLabelsRequest(IReadOnlyList<Guid>? LocationIds, Application.Catalog.LabelFormat Format);

    public static void MapStock(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/stock").WithTags("Stock");

        g.MapGet("/warehouses", (IDispatcher d, CancellationToken ct) => d.Query(new ListWarehouses(), ct)).RequirePermission(Permissions.Stock.View);
        g.MapPost("/warehouses", (WarehouseDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveWarehouse(b with { Id = null }), ct)).RequirePermission(Permissions.Stock.ManageWarehouses);
        g.MapPut("/warehouses/{id:guid}", (Guid id, WarehouseDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveWarehouse(b with { Id = id }), ct)).RequirePermission(Permissions.Stock.ManageWarehouses);
        g.MapPost("/warehouses/{id:guid}/location-labels", async (Guid id, LocationLabelsRequest b, IDispatcher d, CancellationToken ct) =>
        {
            var file = await d.Query(new GenerateLocationLabels(id, b.LocationIds, b.Format), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission(Permissions.Stock.View);
        g.MapGet("/warehouses/{id:guid}/locations/{code}", async (Guid id, string code, IDispatcher d, CancellationToken ct) =>
            await d.Query(new LookupLocation(id, code), ct) is { } l ? Results.Ok(l) : Results.Problem(statusCode: 404, detail: "Unknown location.", extensions: new Dictionary<string, object?> { ["code"] = "UNKNOWN_LOCATION" }))
            .RequirePermission(Permissions.Stock.View);

        g.MapGet("/levels", ([AsParameters] PageRequest page, Guid? warehouseId, Guid? categoryId, StockState? state, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListStock(page, warehouseId, categoryId, state), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/levels/{variantId:guid}", (Guid variantId, Guid? warehouseId, IDispatcher d, CancellationToken ct) => d.Query(new GetVariantStock(variantId, warehouseId), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/movements", ([AsParameters] PageRequest page, [AsParameters] MovementQuery f, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListMovements(page, f.ToFilter()), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/movements/export", ([AsParameters] PageRequest page, [AsParameters] MovementQuery f, IDispatcher d, CancellationToken ct) =>
            d.Query(new ExportMovements(page, f.ToFilter()), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/movements/actors", (IDispatcher d, CancellationToken ct) => d.Query(new ListMovementActors(), ct)).RequirePermission(Permissions.Stock.View);
        g.MapPost("/movements/xlsx", (AuditEndpoints.SheetRequest b, IDispatcher d, CancellationToken ct) => AuditEndpoints.Sheet(b, d, ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/lots", ([AsParameters] PageRequest page, Guid? variantId, bool? inStock, IDispatcher d, CancellationToken ct) => d.Query(new ListLots(page, variantId, inStock ?? false), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/serials", (Guid variantId, Guid? locationId, Guid? lotId, IDispatcher d, CancellationToken ct) => d.Query(new ListSerialsInStock(variantId, locationId, lotId), ct)).RequirePermission(Permissions.Stock.View);
        g.MapPut("/lots/{id:guid}/status", (Guid id, LotStatusRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SetLotStatus(id, b.Status), ct)).RequirePermission(Permissions.Stock.Recall);
        g.MapGet("/alerts", (int? days, IDispatcher d, CancellationToken ct) => d.Query(new GetStockAlerts(days ?? 90), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/valuation", (Guid? warehouseId, IDispatcher d, CancellationToken ct) => d.Query(new GetStockValuation(warehouseId), ct)).RequirePermission(Permissions.Stock.ViewValuation);
        g.MapGet("/recall", (string code, IDispatcher d, CancellationToken ct) => d.Query(new RecallLot(code), ct)).RequirePermission(Permissions.Stock.Recall);

        g.MapGet("/adjustments", ([AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListAdjustments(page), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/adjustments/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetAdjustment(id), ct)).RequirePermission(Permissions.Stock.View);
        g.MapPost("/adjustments", (AdjustmentDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveAdjustment(b with { Id = null }), ct)).RequirePermission(Permissions.Stock.Adjust);
        g.MapPut("/adjustments/{id:guid}", (Guid id, AdjustmentDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveAdjustment(b with { Id = id }), ct)).RequirePermission(Permissions.Stock.Adjust);
        g.MapPost("/adjustments/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateAdjustment(id), ct)).RequirePermission(Permissions.Stock.ValidateAdjustment);

        g.MapGet("/transfers", ([AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListTransfers(page), ct)).RequirePermission(Permissions.Stock.View);
        g.MapGet("/transfers/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetTransfer(id), ct)).RequirePermission(Permissions.Stock.View);
        g.MapPost("/transfers", (TransferDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveTransfer(b with { Id = null }), ct)).RequirePermission(Permissions.Stock.Transfer);
        g.MapPut("/transfers/{id:guid}", (Guid id, TransferDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveTransfer(b with { Id = id }), ct)).RequirePermission(Permissions.Stock.Transfer);
        g.MapPost("/transfers/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateTransfer(id), ct)).RequirePermission(Permissions.Stock.Transfer);

        g.MapGet("/counts", ([AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListCounts(page), ct)).RequirePermission(Permissions.Stock.Count);
        g.MapGet("/counts/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetCount(id), ct)).RequirePermission(Permissions.Stock.Count);
        g.MapPost("/counts", (OpenCountRequest b, IDispatcher d, CancellationToken ct) => d.Send(new OpenCount(b.WarehouseId, b.Scope, b.Notes), ct)).RequirePermission(Permissions.Stock.Count);
        g.MapPost("/counts/{id:guid}/lines", (Guid id, RecordCountRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new RecordCount(id, b.VariantId, b.LocationId, b.LotNumber, b.ExpiryDate, b.Quantity, b.Replace), ct)).RequirePermission(Permissions.Stock.Count);
        g.MapPost("/counts/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateCount(id), ct)).RequirePermission(Permissions.Stock.ValidateCount);
        g.MapPost("/counts/{id:guid}/cancel", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CancelCount(id), ct)).RequirePermission(Permissions.Stock.ValidateCount);
    }
}
