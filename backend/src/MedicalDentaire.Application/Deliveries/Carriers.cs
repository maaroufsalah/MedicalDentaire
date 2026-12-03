using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Deliveries;

// ---------- Carrier integration (Phase 2 adds real carrier APIs behind the same contract) ----------

public sealed record CarrierShipmentRequest(Guid ShipmentId, string Number, string? TrackingNumber, string CustomerName, string Address, string City, string? Phone,
    int Parcels, decimal? WeightKg, decimal CodAmount);

public sealed record CarrierShipmentResult(string? TrackingNumber);

/// <remarks><c>Status</c> null = the carrier gives no status (manual updates).</remarks>
public sealed record CarrierTracking(string? TrackingNumber, ShipmentStatus? Status, string? RawStatus);

/// <summary>
/// One carrier integration, registered by key. The domain never references a carrier: a shipment only stores the
/// carrier id and tracking number; the adapter chosen by <see cref="Carrier.AdapterKey"/> talks to the carrier.
/// </summary>
public interface ICarrierAdapter
{
    string Key { get; }

    Task<CarrierShipmentResult> CreateShipmentAsync(Carrier carrier, CarrierShipmentRequest request, CancellationToken cancellationToken);

    Task<CarrierTracking> GetTrackingAsync(Carrier carrier, string? trackingNumber, CancellationToken cancellationToken);

    Task CancelAsync(Carrier carrier, string? trackingNumber, CancellationToken cancellationToken);
}

public interface ICarrierAdapters
{
    IReadOnlyList<string> Keys { get; }

    ICarrierAdapter Get(string key);
}

internal sealed class CarrierAdapters(IEnumerable<ICarrierAdapter> adapters) : ICarrierAdapters
{
    private readonly Dictionary<string, ICarrierAdapter> byKey = adapters.ToDictionary(a => a.Key, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> Keys => byKey.Keys.Order(StringComparer.Ordinal).ToList();

    public ICarrierAdapter Get(string key) =>
        byKey.TryGetValue(key, out var adapter) ? adapter : throw new DomainException("CARRIER_ADAPTER_UNKNOWN", $"No carrier integration '{key}'.", new Dictionary<string, object?> { ["key"] = key });
}

/// <summary>No API: the user types the carrier's tracking number and updates the status by hand.</summary>
internal sealed class ManualCarrierAdapter : ICarrierAdapter
{
    public const string AdapterKey = "manual";

    public string Key => AdapterKey;

    public Task<CarrierShipmentResult> CreateShipmentAsync(Carrier carrier, CarrierShipmentRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new CarrierShipmentResult(request.TrackingNumber));

    public Task<CarrierTracking> GetTrackingAsync(Carrier carrier, string? trackingNumber, CancellationToken cancellationToken) =>
        Task.FromResult(new CarrierTracking(trackingNumber, null, null));

    public Task CancelAsync(Carrier carrier, string? trackingNumber, CancellationToken cancellationToken) => Task.CompletedTask;
}

// ---------- Carriers reference data ----------

public sealed record CarrierDto(Guid Id, string Name, string? Phone, string? TrackingUrlTemplate, decimal DefaultFee, decimal CodCommissionPercent, decimal CodCommissionFixed,
    decimal CodCommissionMin, string AdapterKey, bool IsActive);

public sealed record CarrierInput(string Name, string? Phone, string? TrackingUrlTemplate, decimal DefaultFee, decimal CodCommissionPercent, decimal CodCommissionFixed,
    decimal CodCommissionMin, string AdapterKey, bool IsActive);

public sealed record ListCarriers(PageRequest Page, bool? ActiveOnly) : IQuery<PagedResult<CarrierDto>>;
public sealed record ListCarrierAdapters : IQuery<IReadOnlyList<string>>;
public sealed record SaveCarrier(Guid? Id, CarrierInput Carrier) : ICommand<CarrierDto>;
public sealed record DeleteCarrier(Guid Id) : ICommand<Unit>;

public sealed record DeliverySettingsDto(Guid? FeeVariantId, string? FeeVariantSku, string? FeeVariantName);
public sealed record GetDeliverySettings : IQuery<DeliverySettingsDto>;
public sealed record SaveDeliverySettings(Guid? FeeVariantId) : ICommand<DeliverySettingsDto>;

internal sealed class SaveCarrierValidator : AbstractValidator<SaveCarrier>
{
    public SaveCarrierValidator(ICarrierAdapters adapters)
    {
        RuleFor(x => x.Carrier.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Carrier.Phone).MaximumLength(40).Phone();
        RuleFor(x => x.Carrier.TrackingUrlTemplate).MaximumLength(300)
            .Must(t => string.IsNullOrWhiteSpace(t) || (t.Contains("{tracking}", StringComparison.Ordinal) && Uri.TryCreate(t.Replace("{tracking}", "x"), UriKind.Absolute, out var u) && u.Scheme is "http" or "https"))
            .WithErrorCode(ValidationCodes.TrackingUrlTemplate).WithMessage("The tracking URL must be an http(s) link containing {tracking}.");
        RuleFor(x => x.Carrier.DefaultFee).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Carrier.CodCommissionPercent).InclusiveBetween(0, 100);
        RuleFor(x => x.Carrier.CodCommissionFixed).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Carrier.CodCommissionMin).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Carrier.AdapterKey).NotEmpty().Must(k => adapters.Keys.Contains(k, StringComparer.OrdinalIgnoreCase))
            .WithErrorCode(ValidationCodes.CarrierAdapterUnknown).WithMessage("Unknown carrier integration.");
    }
}

internal sealed class CarrierHandlers(IAppDbContext db, IAuditTrail audit, ICarrierAdapters adapters)
    : IQueryHandler<ListCarriers, PagedResult<CarrierDto>>, IQueryHandler<ListCarrierAdapters, IReadOnlyList<string>>, ICommandHandler<SaveCarrier, CarrierDto>,
        ICommandHandler<DeleteCarrier, Unit>, IQueryHandler<GetDeliverySettings, DeliverySettingsDto>, ICommandHandler<SaveDeliverySettings, DeliverySettingsDto>
{
    public Task<PagedResult<CarrierDto>> Handle(ListCarriers q, CancellationToken ct)
    {
        var src = db.Carriers.AsNoTracking();
        if (q.ActiveOnly == true) src = src.Where(c => c.IsActive);
        if (q.Page.Like is { } like) src = src.Where(c => EF.Functions.ILike(c.Name, like) || (c.Phone != null && EF.Functions.ILike(c.Phone, like)));
        return src.OrderBy(c => c.Name)
            .Select(c => new CarrierDto(c.Id, c.Name, c.Phone, c.TrackingUrlTemplate, c.DefaultFee, c.CodCommissionPercent, c.CodCommissionFixed, c.CodCommissionMin, c.AdapterKey, c.IsActive))
            .ToPageAsync(q.Page, ct);
    }

    public Task<IReadOnlyList<string>> Handle(ListCarrierAdapters q, CancellationToken ct) => Task.FromResult(adapters.Keys);

    public async Task<CarrierDto> Handle(SaveCarrier c, CancellationToken ct)
    {
        var name = c.Carrier.Name.Trim();
        if (await db.Carriers.AnyAsync(x => x.Name == name && x.Id != c.Id, ct)) throw new ConflictException("DUPLICATE", "A carrier with this name exists.");
        var x = c.Id is { } id ? await db.Carriers.FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw new NotFoundException("Carrier", id) : db.Carriers.Add(new Carrier()).Entity;
        x.Name = name;
        x.Phone = c.Carrier.Phone?.Trim();
        x.TrackingUrlTemplate = string.IsNullOrWhiteSpace(c.Carrier.TrackingUrlTemplate) ? null : c.Carrier.TrackingUrlTemplate.Trim();
        x.DefaultFee = c.Carrier.DefaultFee;
        x.CodCommissionPercent = c.Carrier.CodCommissionPercent;
        x.CodCommissionFixed = c.Carrier.CodCommissionFixed;
        x.CodCommissionMin = c.Carrier.CodCommissionMin;
        x.AdapterKey = c.Carrier.AdapterKey.ToLowerInvariant();
        x.IsActive = c.Carrier.IsActive;
        audit.Record(c.Id is null ? "CarrierCreated" : "CarrierUpdated", nameof(Carrier), x.Id, new { x.Name, x.DefaultFee, x.CodCommissionPercent, x.CodCommissionFixed, x.CodCommissionMin });
        await db.SaveChangesAsync(ct);
        return new CarrierDto(x.Id, x.Name, x.Phone, x.TrackingUrlTemplate, x.DefaultFee, x.CodCommissionPercent, x.CodCommissionFixed, x.CodCommissionMin, x.AdapterKey, x.IsActive);
    }

    public async Task<Unit> Handle(DeleteCarrier c, CancellationToken ct)
    {
        var x = await db.Carriers.FirstOrDefaultAsync(e => e.Id == c.Id, ct) ?? throw new NotFoundException("Carrier", c.Id);

        // Soft delete: shipments and remittances keep pointing at it.
        db.Remove(x);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    public async Task<DeliverySettingsDto> Handle(GetDeliverySettings q, CancellationToken ct)
    {
        var feeVariantId = await db.DeliverySettings.AsNoTracking().Select(s => s.FeeVariantId).FirstOrDefaultAsync(ct);
        return await ToDto(feeVariantId, ct);
    }

    public async Task<DeliverySettingsDto> Handle(SaveDeliverySettings c, CancellationToken ct)
    {
        if (c.FeeVariantId is { } vid && !await db.Variants.AnyAsync(v => v.Id == vid, ct)) throw new NotFoundException("Variant", vid);
        var settings = await db.DeliverySettings.FirstOrDefaultAsync(ct) ?? db.DeliverySettings.Add(new DeliverySettings()).Entity;
        settings.FeeVariantId = c.FeeVariantId;
        audit.Record("DeliverySettingsUpdated", nameof(DeliverySettings), settings.Id, new { c.FeeVariantId });
        await db.SaveChangesAsync(ct);
        return await ToDto(settings.FeeVariantId, ct);
    }

    private async Task<DeliverySettingsDto> ToDto(Guid? feeVariantId, CancellationToken ct)
    {
        if (feeVariantId is not { } vid) return new DeliverySettingsDto(null, null, null);
        var v = await db.Variants.AsNoTracking().Where(x => x.Id == vid)
            .Select(x => new { x.Sku, Name = x.Name == null ? x.Product!.Name : x.Product!.Name + " — " + x.Name }).FirstOrDefaultAsync(ct);
        return new DeliverySettingsDto(vid, v?.Sku, v?.Name);
    }
}
