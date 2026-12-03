using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Catalog;

public enum LabelFormat
{
    /// <summary>A4 sheet, 3 columns × 8 rows (70 × 37 mm labels).</summary>
    A4Sheet24,

    /// <summary>Thermal roll label 50 × 30 mm.</summary>
    Thermal50x30,

    /// <summary>Thermal roll label 40 × 25 mm.</summary>
    Thermal40x25,
}

public sealed record LabelRequestItem(Guid VariantId, int Quantity, string? LotNumber = null, DateOnly? ExpiryDate = null);

public sealed record LabelData(string Name, string Sku, string Barcode, decimal? PriceTtc, string? LotNumber, DateOnly? ExpiryDate);

public sealed record LabelFile(byte[] Content, string ContentType, string FileName);

/// <summary>Builds labels as PDF (A4 sheet or thermal) or as ZPL for Zebra printers.</summary>
public sealed record GenerateLabels(IReadOnlyList<LabelRequestItem> Items, LabelFormat Format, bool ShowPrice, bool Zpl) : IQuery<LabelFile>;

public interface ILabelRenderer
{
    byte[] RenderPdf(IReadOnlyList<LabelData> labels, LabelFormat format);
    string RenderZpl(IReadOnlyList<LabelData> labels, LabelFormat format);

    byte[] RenderLocationPdf(IReadOnlyList<Stock.LocationLabelData> labels, LabelFormat format);
}

internal sealed class GenerateLabelsValidator : AbstractValidator<GenerateLabels>
{
    public GenerateLabelsValidator()
    {
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i => i.RuleFor(x => x.Quantity).InclusiveBetween(1, 1000));
        RuleFor(x => x.Items.Sum(i => i.Quantity)).LessThanOrEqualTo(5000).WithErrorCode(ValidationCodes.LabelsTooMany).WithMessage("At most 5000 labels at once.");
    }
}

internal sealed class GenerateLabelsHandler(IAppDbContext db, ILabelRenderer renderer) : IQueryHandler<GenerateLabels, LabelFile>
{
    public async Task<LabelFile> Handle(GenerateLabels q, CancellationToken ct)
    {
        var ids = q.Items.Select(i => i.VariantId).Distinct().ToList();
        var variants = await ProductHandlers.Project(db.Variants.AsNoTracking().Where(v => ids.Contains(v.Id))).ToDictionaryAsync(v => v.VariantId, ct);
        var labels = new List<LabelData>();
        foreach (var item in q.Items)
        {
            if (!variants.TryGetValue(item.VariantId, out var v)) continue;
            var priceTtc = q.ShowPrice ? Domain.Common.Money.Round(v.SalePrice * (1 + (v.TaxRate / 100m))) : (decimal?)null;
            var data = new LabelData(v.Name, v.Sku, v.Barcode ?? v.Sku, priceTtc, item.LotNumber, item.ExpiryDate);
            labels.AddRange(Enumerable.Repeat(data, item.Quantity));
        }

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture);
        return q.Zpl
            ? new LabelFile(System.Text.Encoding.UTF8.GetBytes(renderer.RenderZpl(labels, q.Format)), "text/plain; charset=utf-8", $"labels-{stamp}.zpl")
            : new LabelFile(renderer.RenderPdf(labels, q.Format), "application/pdf", $"labels-{stamp}.pdf");
    }
}
