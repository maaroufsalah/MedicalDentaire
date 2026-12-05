using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MedicalDentaire.IntegrationTests;

/// <summary>Activity journal: capture, functional content, immutability and tenant isolation (with the stock journal).</summary>
[Collection(ApiCollection.Name)]
public sealed class AuditTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Field(string Name, string Type, string? Old, string? New);
    internal sealed record Line(string Op, string? Label, string? Kind, string? Quantity, string? Unit, string? Lot, string? Location);
    internal sealed record Payload(List<Field> Fields, List<Line> Lines, int LinesTotal);
    internal sealed record Entry(Guid Id, DateTime At, Guid? UserId, string? UserName, string? UserRole, string Module, string Kind, string Action,
        string EntityType, string? EntityId, string? EntityLabel, string? ParentType, string? ParentId, string? ParentLabel, Payload? Payload);
    internal sealed record Page<T>(List<T> Items, int Total);
    internal sealed record Movement(Guid Id, string? SourceNumber, string? UserName, Guid? UserId);
    private sealed record Created(Guid Id);

    [Fact]
    public async Task A_price_change_is_recorded_field_by_field_with_old_and_new_values()
    {
        var admin = await factory.LoginAsync();
        var sku = "AUD-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var body = await ProductTests.NewProductBody(admin, sku);
        var created = await admin.PostAsJsonAsync("/api/catalog/products", body, Ct);
        created.StatusCode.Should().Be(HttpStatusCode.OK, await created.Content.ReadAsStringAsync(Ct));
        var product = (await created.Content.ReadFromJsonAsync<ProductTests.Product>(Ct))!;
        var variant = product.Variants.Single();

        var update = await admin.PutAsJsonAsync($"/api/catalog/products/{product.Id}", await UpdatedBody(admin, product.Name, variant, 135m), Ct);
        update.StatusCode.Should().Be(HttpStatusCode.OK, await update.Content.ReadAsStringAsync(Ct));

        var history = (await admin.GetFromJsonAsync<Page<Entry>>($"/api/history/products/{product.Id}", Ct))!;
        history.Items.Should().Contain(e => e.EntityType == "Product" && e.Kind == "create", "the creation is in the product's history");
        var change = history.Items.Single(e => e.EntityType == "ProductVariant" && e.Kind == "update");
        change.ParentType.Should().Be("Product");
        change.EntityLabel.Should().Be(product.Name);
        change.UserName.Should().Be("Administrateur Démo");
        change.UserRole.Should().Be("Administrator");
        change.Module.Should().Be("catalog");
        var price = change.Payload!.Fields.Single(f => f.Name == "SalePrice");
        price.Type.Should().Be("money");
        decimal.Parse(price.Old!, System.Globalization.CultureInfo.InvariantCulture).Should().Be(150m);
        decimal.Parse(price.New!, System.Globalization.CultureInfo.InvariantCulture).Should().Be(135m);

        // The explicit « product saved » event of the handler merges into the automatic entry: one entry per save.
        history.Items.Count(e => e.EntityType == "Product" && e.Kind == "create").Should().Be(1);
    }

    [Fact]
    public async Task A_receipt_validation_reads_as_one_entry_with_what_was_received()
    {
        var admin = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(admin);
        var variant = await StockTests.VariantAsync(admin, "SEP-AIG30C");
        var supplier = (await admin.GetFromJsonAsync<Page<Created>>("/api/partners/suppliers?q=Septodont", Ct))!.Items[0].Id;
        var order = await (await admin.PostAsJsonAsync("/api/purchasing/orders", new
        {
            supplierId = supplier, warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 5m, unitPriceHt = 80m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<PurchasingTests.Order>(Ct);
        (await admin.PostAsJsonAsync($"/api/purchasing/orders/{order!.Id}/status", new { status = "Confirmed" }, Ct)).EnsureSuccessStatusCode();
        var receipt = await (await admin.PostAsJsonAsync("/api/purchasing/receipts", new { purchaseOrderId = order.Id }, Ct)).Content.ReadFromJsonAsync<PurchasingTests.Receipt>(Ct);
        var lot = "AUD-" + Guid.NewGuid().ToString("N")[..6];
        (await admin.PostAsJsonAsync($"/api/purchasing/receipts/{receipt!.Id}/scan", new { variantId = variant.VariantId, quantity = 5m, lotNumber = lot, expiryDate = "2029-06-30" }, Ct))
            .EnsureSuccessStatusCode();
        var validated = await admin.PostAsync($"/api/purchasing/receipts/{receipt.Id}/validate", null, Ct);
        validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));

        var history = (await admin.GetFromJsonAsync<Page<Entry>>($"/api/history/receipts/{receipt.Id}", Ct))!.Items;
        var entry = history.Single(e => e.Kind == "status");
        entry.Action.Should().Be("GoodsReceiptValidated");
        entry.EntityLabel.Should().Be(receipt.Number);
        entry.Module.Should().Be("purchasing");
        entry.UserName.Should().Be("Administrateur Démo");
        entry.Payload!.Fields.Should().Contain(f => f.Name == "Status" && f.Old == "Draft" && f.New == "Validated");
        var moved = entry.Payload.Lines.Single(l => l.Op == "moved");
        moved.Quantity.Should().Be("+5");
        moved.Lot.Should().Be(lot);
        moved.Kind.Should().Be("Receipt");
        moved.Label.Should().NotBeNullOrWhiteSpace();
        moved.Unit.Should().NotBeNullOrWhiteSpace();
        moved.Location.Should().Contain(" / ", "warehouse name and location code");

        // The same validation in the journal, filtered by document number.
        var journal = (await admin.GetFromJsonAsync<Page<Entry>>($"/api/audit-logs?document={receipt.Number}&kind=status", Ct))!;
        journal.Items.Should().ContainSingle(e => e.Id == entry.Id);

        // The stock journal shows who and which document for every movement of the receipt.
        var movements = (await admin.GetFromJsonAsync<Page<Movement>>($"/api/stock/movements?q={receipt.Number}", Ct))!.Items;
        movements.Should().NotBeEmpty().And.OnlyContain(m => m.SourceNumber == receipt.Number && m.UserName == "Administrateur Démo");
    }

    [Fact]
    public async Task The_database_refuses_to_update_or_delete_journal_entries()
    {
        var admin = await factory.LoginAsync();
        (await admin.PostAsJsonAsync("/api/catalog/units", new { name = "Sachet " + Guid.NewGuid().ToString("N")[..4], code = "S" + Guid.NewGuid().ToString("N")[..4] }, Ct))
            .EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Inside the tenant: row-level security would otherwise show no row for the trigger to refuse.
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>()
            .Enter(await db.Tenants.Where(t => t.Slug == DemoSeeder.DemoTenantSlug).Select(t => t.Id).SingleAsync(Ct));
        var update = () => db.Database.ExecuteSqlRawAsync("UPDATE audit_logs SET action = 'Tampered'", Ct);
        (await update.Should().ThrowAsync<PostgresException>()).Which.MessageText.Should().Contain("append-only");
        var delete = () => db.Database.ExecuteSqlRawAsync("DELETE FROM audit_logs", Ct);
        (await delete.Should().ThrowAsync<PostgresException>()).Which.MessageText.Should().Contain("append-only");
    }

    [Fact]
    public async Task Another_tenant_never_sees_the_journal_nor_the_stock_movements()
    {
        var admin = await factory.LoginAsync();
        var products = (await admin.GetFromJsonAsync<Page<Created>>("/api/catalog/products?pageSize=1", Ct))!.Items;
        var productId = products[0].Id;
        (await admin.PostAsJsonAsync("/api/catalog/units", new { name = "Flacon " + Guid.NewGuid().ToString("N")[..4], code = "F" + Guid.NewGuid().ToString("N")[..4] }, Ct))
            .EnsureSuccessStatusCode();
        var ownJournal = (await admin.GetFromJsonAsync<Page<Entry>>("/api/audit-logs?pageSize=200", Ct))!;
        ownJournal.Total.Should().BeGreaterThan(0);
        (await admin.GetFromJsonAsync<Page<Movement>>("/api/stock/movements", Ct))!.Total.Should().BeGreaterThan(0);

        var email = $"audit-{Guid.NewGuid():N}@other.test";
        await CreateOtherTenantAdminAsync(email);
        var other = await factory.LoginAsync(email);

        var journal = (await other.GetFromJsonAsync<Page<Entry>>("/api/audit-logs?pageSize=200", Ct))!;
        journal.Items.Select(e => e.Id).Should().NotIntersectWith(ownJournal.Items.Select(e => e.Id));
        journal.Items.Should().OnlyContain(e => e.UserName == null || e.UserName == "Other");
        var export = (await other.GetFromJsonAsync<List<Entry>>("/api/audit-logs/export", Ct))!;
        export.Select(e => e.Id).Should().NotIntersectWith(ownJournal.Items.Select(e => e.Id));
        (await other.GetFromJsonAsync<List<object>>("/api/audit-logs/actors", Ct))!.Should().HaveCountLessThanOrEqualTo(1);
        (await other.GetFromJsonAsync<Page<Entry>>($"/api/history/products/{productId}", Ct))!.Total.Should().Be(0);

        (await other.GetFromJsonAsync<Page<Movement>>("/api/stock/movements", Ct))!.Total.Should().Be(0);
        (await other.GetFromJsonAsync<List<Movement>>("/api/stock/movements/export", Ct))!.Should().BeEmpty();
        (await other.GetFromJsonAsync<List<object>>("/api/stock/movements/actors", Ct))!.Should().BeEmpty();
    }

    [Fact]
    public async Task Record_history_needs_the_permission_on_the_record_not_the_journal_one()
    {
        var warehouse = await factory.LoginAsync("magasin@demo.ma");
        var receipts = (await warehouse.GetFromJsonAsync<Page<Created>>("/api/purchasing/receipts?pageSize=1", Ct))!.Items;
        (await warehouse.GetAsync($"/api/history/receipts/{receipts[0].Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await warehouse.GetAsync("/api/audit-logs", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await warehouse.GetAsync($"/api/history/payments/{receipts[0].Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<object> UpdatedBody(HttpClient client, string name, ProductTests.Variant variant, decimal salePrice)
    {
        var template = await ProductTests.NewProductBody(client, variant.Sku);
        var json = System.Text.Json.JsonSerializer.SerializeToNode(template)!.AsObject();
        json["name"] = name;
        var v = json["variants"]![0]!.AsObject();
        v["id"] = variant.Id;
        v["salePrice"] = salePrice;
        v["barcodes"] = System.Text.Json.JsonSerializer.SerializeToNode(variant.Barcodes.Select(b => new { code = b.Code, symbology = "Ean13", source = b.Source, isPrimary = b.IsPrimary }));
        return json;
    }

    private async Task CreateOtherTenantAdminAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = new Tenant("Other", "other-" + Guid.NewGuid().ToString("N")[..6]);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(Ct);
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenant.Id);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User { TenantId = tenant.Id, Email = email, UserName = email, FullName = "Other" };
        (await users.CreateAsync(user, DemoSeeder.DemoPassword)).Succeeded.Should().BeTrue();
        var role = new Role { Name = "Administrator", NormalizedName = "ADMINISTRATOR", TenantId = tenant.Id, IsSystem = true };
        db.Roles.Add(role);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(Ct);
    }
}
