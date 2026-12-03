using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Stock;

public sealed record LocationDto(Guid? Id, string Code, string? Name, LocationKind Kind, bool IsDefault);

public sealed record WarehouseDto(Guid? Id, string Code, string Name, string? Address, bool IsDefault, IReadOnlyList<LocationDto> Locations);

public sealed record ListWarehouses : IQuery<IReadOnlyList<WarehouseDto>>;

public sealed record SaveWarehouse(WarehouseDto Warehouse) : ICommand<WarehouseDto>;

/// <summary>Resolves a scanned location label (its code, unique per warehouse).</summary>
public sealed record LookupLocation(Guid WarehouseId, string Code) : IQuery<LocationDto?>;

internal sealed class SaveWarehouseValidator : AbstractValidator<SaveWarehouse>
{
    public SaveWarehouseValidator()
    {
        RuleFor(x => x.Warehouse.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Warehouse.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Warehouse.Locations).Must(l => l.Select(x => x.Code.Trim().ToUpperInvariant()).Distinct().Count() == l.Count).WithErrorCode(ValidationCodes.LocationCodeDuplicate).WithMessage("Two locations have the same code.");
        RuleForEach(x => x.Warehouse.Locations).ChildRules(l => l.RuleFor(x => x.Code).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9._-]+$"));
    }
}

internal sealed class WarehouseHandlers(IAppDbContext db)
    : IQueryHandler<ListWarehouses, IReadOnlyList<WarehouseDto>>, ICommandHandler<SaveWarehouse, WarehouseDto>, IQueryHandler<LookupLocation, LocationDto?>
{
    public async Task<IReadOnlyList<WarehouseDto>> Handle(ListWarehouses q, CancellationToken ct)
    {
        var rows = await db.Warehouses.AsNoTracking().Include(w => w.Locations.Where(l => !l.IsDeleted)).OrderByDescending(w => w.IsDefault).ThenBy(w => w.Name).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<WarehouseDto> Handle(SaveWarehouse c, CancellationToken ct)
    {
        var input = c.Warehouse;
        var w = input.Id is { } id
            ? await db.Warehouses.Include(x => x.Locations).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Warehouse", id)
            : db.Warehouses.Add(new Warehouse()).Entity;
        w.Code = input.Code.Trim().ToUpperInvariant();
        w.Name = input.Name.Trim();
        w.Address = input.Address;
        if (input.IsDefault)
        {
            await db.Warehouses.Where(x => x.Id != w.Id && x.IsDefault).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false), ct);
        }

        w.IsDefault = input.IsDefault;

        var keep = input.Locations.Where(l => l.Id != null).Select(l => l.Id!.Value).ToHashSet();
        foreach (var removed in w.Locations.Where(l => !keep.Contains(l.Id)).ToList())
        {
            if (await db.StockLevels.AnyAsync(s => s.LocationId == removed.Id && s.OnHand > 0, ct))
            {
                throw new ConflictException("LOCATION_NOT_EMPTY", $"Location {removed.Code} still holds stock.", new Dictionary<string, object?> { ["location"] = removed.Code });
            }

            db.Remove(removed);
        }

        var locations = input.Locations.Count == 0 ? [new LocationDto(null, "STOCK", null, LocationKind.Storage, true)] : input.Locations;
        foreach (var dto in locations)
        {
            var l = dto.Id is { } lid ? w.Locations.First(x => x.Id == lid) : Add(w, new Location());
            l.Code = dto.Code.Trim().ToUpperInvariant();
            l.Name = dto.Name;
            l.Kind = dto.Kind;
            l.IsDefault = dto.IsDefault;
        }

        var live = w.Locations.Where(l => !l.IsDeleted).ToList();
        if (!live.Any(l => l.IsDefault)) live.First().IsDefault = true;
        await db.SaveChangesAsync(ct);
        return ToDto(w);
    }

    public async Task<LocationDto?> Handle(LookupLocation q, CancellationToken ct)
    {
        var code = q.Code.Trim().ToUpperInvariant();
        return await db.Locations.AsNoTracking().Where(l => l.WarehouseId == q.WarehouseId && l.Code == code)
            .Select(l => new LocationDto(l.Id, l.Code, l.Name, l.Kind, l.IsDefault)).FirstOrDefaultAsync(ct);
    }

    private static Location Add(Warehouse w, Location l)
    {
        w.Locations.Add(l);
        return l;
    }

    private static WarehouseDto ToDto(Warehouse w) => new(w.Id, w.Code, w.Name, w.Address, w.IsDefault,
        w.Locations.Where(l => !l.IsDeleted).OrderByDescending(l => l.IsDefault).ThenBy(l => l.Code)
            .Select(l => new LocationDto(l.Id, l.Code, l.Name, l.Kind, l.IsDefault)).ToList());
}
