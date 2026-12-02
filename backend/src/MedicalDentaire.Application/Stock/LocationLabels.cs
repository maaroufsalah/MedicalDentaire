using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Catalog;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Stock;

/// <summary>What a shelf label shows: the location code (also the Code-128 payload scanned by the count and receipt screens) and its name.</summary>
public sealed record LocationLabelData(string Code, string? Name, string WarehouseCode);

/// <summary>Labels for the selected locations of a warehouse (all of them when none is selected).</summary>
public sealed record GenerateLocationLabels(Guid WarehouseId, IReadOnlyList<Guid>? LocationIds, LabelFormat Format) : IQuery<LabelFile>;

internal sealed class GenerateLocationLabelsValidator : AbstractValidator<GenerateLocationLabels>
{
    public GenerateLocationLabelsValidator() => RuleFor(x => x.LocationIds!.Count).LessThanOrEqualTo(1000).When(x => x.LocationIds is not null);
}

internal sealed class GenerateLocationLabelsHandler(IAppDbContext db, ILabelRenderer renderer) : IQueryHandler<GenerateLocationLabels, LabelFile>
{
    public async Task<LabelFile> Handle(GenerateLocationLabels q, CancellationToken ct)
    {
        var warehouse = await db.Warehouses.AsNoTracking().Where(w => w.Id == q.WarehouseId).Select(w => new { w.Code }).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Warehouse", q.WarehouseId);
        var query = db.Locations.AsNoTracking().Where(l => l.WarehouseId == q.WarehouseId);
        if (q.LocationIds is { Count: > 0 } ids) query = query.Where(l => ids.Contains(l.Id));
        var labels = await query.OrderBy(l => l.Code).Select(l => new LocationLabelData(l.Code, l.Name, warehouse.Code)).ToListAsync(ct);
        if (labels.Count == 0) throw new NotFoundException("Location", q.WarehouseId);

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture);
        return new LabelFile(renderer.RenderLocationPdf(labels, q.Format), "application/pdf", $"locations-{warehouse.Code}-{stamp}.pdf");
    }
}
