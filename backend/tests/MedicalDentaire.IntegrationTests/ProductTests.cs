using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Application.Catalog;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ProductTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Named(Guid Id, string Name);
    internal sealed record PageOf<T>(List<T> Items, int Total);
    internal sealed record TaxRate(Guid Id, decimal Rate, bool IsDefault);
    internal sealed record Barcode(string Code, string Source, bool IsPrimary);
    internal sealed record Variant(Guid? Id, string Sku, List<Barcode> Barcodes);
    internal sealed record Product(Guid Id, string Name, List<Variant> Variants);
    internal sealed record Lookup(Guid VariantId, string Sku);

    internal static async Task<object> NewProductBody(HttpClient client, string sku, string? barcode = null, bool serials = false)
    {
        var category = (await client.GetFromJsonAsync<PageOf<Named>>("/api/catalog/categories?pageSize=1", Ct))!.Items[0];
        var unit = (await client.GetFromJsonAsync<PageOf<Named>>("/api/catalog/units?pageSize=1", Ct))!.Items[0];
        var tax = (await client.GetFromJsonAsync<List<TaxRate>>("/api/settings/tax-rates", Ct))!.First(t => t.IsDefault);
        return new
        {
            name = "Produit test " + sku, categoryId = category.Id, unitId = unit.Id, taxRateId = tax.Id, taxRate = tax.Rate,
            trackLots = !serials, trackExpiry = !serials, trackSerials = serials, isActive = true,
            variants = new[]
            {
                new
                {
                    sku, purchasePrice = 100m, salePrice = 150m, averageCost = 0m, minStock = 0m, maxStock = 0m, isActive = true,
                    barcodes = barcode is null ? Array.Empty<object>() : new object[] { new { code = barcode, symbology = "Ean13", source = "Supplier", isPrimary = true } },
                },
            },
        };
    }

    [Fact]
    public async Task Creating_a_product_without_barcode_generates_an_internal_ean13()
    {
        var client = await factory.LoginAsync();
        var response = await client.PostAsJsonAsync("/api/catalog/products", await NewProductBody(client, "TST-GEN-1"), Ct);
        response.EnsureSuccessStatusCode();
        var product = await response.Content.ReadFromJsonAsync<Product>(Ct);

        var code = product!.Variants.Single().Barcodes.Single();
        code.Source.Should().Be("Internal");
        code.Code.Should().HaveLength(13).And.StartWith("21");

        var hit = await client.GetFromJsonAsync<Lookup>($"/api/catalog/lookup/{code.Code}", Ct);
        hit!.Sku.Should().Be("TST-GEN-1");
    }

    [Fact]
    public async Task A_barcode_cannot_belong_to_two_products()
    {
        var client = await factory.LoginAsync();
        (await client.PostAsJsonAsync("/api/catalog/products", await NewProductBody(client, "TST-DUP-1", "4006381333931"), Ct)).EnsureSuccessStatusCode();
        var second = await client.PostAsJsonAsync("/api/catalog/products", await NewProductBody(client, "TST-DUP-2", "4006381333931"), Ct);
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task An_invalid_ean_check_digit_is_rejected()
    {
        var client = await factory.LoginAsync();
        var response = await client.PostAsJsonAsync("/api/catalog/products", await NewProductBody(client, "TST-BAD-1", "4006381333932"), Ct);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Labels_render_as_pdf_and_zpl()
    {
        var client = await factory.LoginAsync();
        var variant = (await client.GetFromJsonAsync<PageOf<Lookup>>("/api/catalog/variants?pageSize=1", Ct))!.Items[0];
        var body = new { items = new[] { new { variantId = variant.VariantId, quantity = 3, lotNumber = "L123" } }, format = "Thermal50x30", showPrice = true };

        var pdf = await client.PostAsJsonAsync("/api/catalog/labels", body, Ct);
        pdf.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        (await pdf.Content.ReadAsByteArrayAsync(Ct)).Take(4).Should().Equal("%PDF"u8.ToArray());

        var zpl = await (await client.PostAsJsonAsync("/api/catalog/labels?zpl=true", body, Ct)).Content.ReadAsStringAsync(Ct);
        zpl.Split("^XZ").Length.Should().Be(4);
    }

    [Fact]
    public async Task Excel_export_can_be_imported_back()
    {
        var client = await factory.LoginAsync();
        var file = await client.GetByteArrayAsync("/api/catalog/products/export", Ct);
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(content, "file", "produits.xlsx");

        var result = await (await client.PostAsync("/api/catalog/products/import", form, Ct)).Content.ReadFromJsonAsync<ImportResult>(Ct);
        result!.Errors.Should().BeEmpty();
        result.Created.Should().Be(0);
        result.Updated.Should().BeGreaterThan(10);
    }

    [Fact]
    public async Task Import_report_returns_a_code_and_params_per_rejected_row()
    {
        var client = await factory.LoginAsync();
        using var scope = factory.Services.CreateScope();
        var sheet = scope.ServiceProvider.GetRequiredService<IProductSpreadsheet>();
        ProductSheetRow Row(int n, string? name, string? sku, string? category = "Import test") =>
            new(n, name, null, sku, null, category, null, null, null, 1m, 2m, null, null, null, null, null, null, null, null, null, null);
        var sku = "IMP-" + Guid.NewGuid().ToString("N")[..8];
        var file = sheet.Write([Row(0, "Produit importé", sku), Row(0, "Produit importé", sku), Row(0, "Sans SKU", null), Row(0, "Mauvais SKU", "A B")]);

        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(content, "file", "produits.xlsx");
        var result = await (await client.PostAsync("/api/catalog/products/import", form, Ct)).Content.ReadFromJsonAsync<CodedImportResult>(Ct);

        result!.Created.Should().Be(1);
        result.Errors.Select(e => e.Code).Should().BeEquivalentTo("IMPORT_SKU_DUPLICATE_IN_FILE", "IMPORT_SKU_REQUIRED", "IMPORT_SKU_FORMAT");
        result.Errors.Single(e => e.Code == "IMPORT_SKU_DUPLICATE_IN_FILE").Params!["sku"].ToString().Should().Be(sku);
        result.Errors.Should().OnlyContain(e => e.Row > 1);
    }

    internal sealed record ImportResult(int Created, int Updated, List<object> Errors);

    internal sealed record CodedImportError(int Row, string Code, Dictionary<string, object>? Params, string Message);

    internal sealed record CodedImportResult(int Created, int Updated, List<CodedImportError> Errors);
}
