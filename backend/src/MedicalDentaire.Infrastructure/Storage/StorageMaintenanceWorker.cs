using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MedicalDentaire.Infrastructure.Storage;

/// <summary>
/// Background housekeeping of the file storage, every <c>Storage:MaintenanceMinutes</c> (5 by default):
/// archives the PDF of documents validated recently and not printed yet (so the copy matches the day of validation,
/// not the day of the first print), and purges temporary exports older than 7 days.
/// </summary>
internal sealed class StorageMaintenanceWorker(IServiceScopeFactory scopes, IConfiguration configuration, TimeProvider clock, ILogger<StorageMaintenanceWorker> logger)
    : BackgroundService
{
    public static readonly TimeSpan ExportLifetime = TimeSpan.FromDays(7);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Storage:Maintenance", true)) return;
        var interval = TimeSpan.FromMinutes(Math.Max(1, configuration.GetValue("Storage:MaintenanceMinutes", 5)));
        try
        {
            // Let the API finish starting (migrations, warm-up) before the first pass.
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Storage maintenance pass failed");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    internal async Task RunOnceAsync(CancellationToken ct)
    {
        // Tenant by tenant (the tenants table is not tenant-scoped): row-level security shows each pass its own rows only.
        List<Guid> tenantIds;
        await using (var scope = scopes.CreateAsyncScope())
        {
            tenantIds = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Tenants.AsNoTracking().Select(t => t.Id).ToListAsync(ct);
        }

        foreach (var tenantId in tenantIds)
        {
            await using var scope = scopes.CreateAsyncScope();
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
            await RelocateLegacyAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), scope.ServiceProvider.GetRequiredService<IFileStorage>(), ct);
            await ArchiveRecentAsync(tenantId, ct);
            await PurgeExportsAsync(scope.ServiceProvider, tenantId, ct);
        }
    }

    /// <summary>
    /// Files stored before the tenant tree (« yyyy/MM/guid.ext ») move to « tenants/{tenantId}/{category}/… » and get
    /// their SHA-256. Copy, record, then delete the old copy: a crash in between leaves a duplicate, never a lost file.
    /// </summary>
    internal async Task<int> RelocateLegacyAsync(AppDbContext db, IFileStorage storage, CancellationToken ct)
    {
        var legacy = await db.Files.IgnoreQueryFilters([AppDbContext.SoftDeleteFilter]).Where(f => !f.StorageKey.StartsWith("tenants/")).OrderBy(f => f.CreatedAt).Take(200).ToListAsync(ct);
        foreach (var file in legacy)
        {
            await using var source = await storage.OpenAsync(file.StorageKey, ct);
            if (source is null)
            {
                logger.LogWarning("Legacy file {Id} is missing at {Key}", file.Id, file.StorageKey);
                continue;
            }

            using var buffer = new MemoryStream();
            await source.CopyToAsync(buffer, ct);
            var bytes = buffer.ToArray();
            var kind = Application.Files.FileKinds.Detect(bytes);
            var oldKey = file.StorageKey;
            var newKey = Application.Files.FileKeys.For(file.TenantId, file.Category, kind ?? Application.Files.FileKind.Png, file.EntityType, file.EntityId, file.CreatedAt);
            if (kind is null) newKey = Path.ChangeExtension(newKey, Path.GetExtension(oldKey));
            using (var copy = new MemoryStream(bytes, writable: false)) await storage.SaveAsync(newKey, copy, ct);
            file.StorageKey = newKey;
            file.Sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes));
            await db.SaveChangesAsync(ct);
            await source.DisposeAsync();
            await storage.DeleteAsync(oldKey, ct);
        }

        if (legacy.Count > 0) logger.LogInformation("Moved {Count} legacy files into the tenant storage tree", legacy.Count);
        return legacy.Count;
    }

    private async Task ArchiveRecentAsync(Guid tenantId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        using var _ = tenant.Enter(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();
        var since = clock.GetUtcNow().UtcDateTime.AddDays(-2);
        var archived = db.Files.Where(f => f.Category == FileCategory.Document && f.Variant == "fr");

        IQueryable<Guid> Pending<T>(IQueryable<T> documents, PrintableType type) where T : TenantEntity
        {
            var name = type.ToString();
            return documents.Where(d => (d.UpdatedAt ?? d.CreatedAt) >= since && !archived.Any(f => f.EntityType == name && f.EntityId == d.Id)).Select(d => d.Id);
        }

        var work = new List<(PrintableType Type, Guid Id)>();
        async Task Add(IQueryable<Guid> ids, PrintableType type) => work.AddRange((await ids.Take(50).ToListAsync(ct)).Select(id => (type, id)));
        await Add(Pending(db.Invoices.Where(d => d.Status != Domain.Sales.InvoiceStatus.Draft), PrintableType.Invoice), PrintableType.Invoice);
        await Add(Pending(db.CreditNotes.Where(d => d.Status != Domain.Sales.CreditNoteStatus.Draft), PrintableType.CreditNote), PrintableType.CreditNote);
        await Add(Pending(db.DeliveryNotes.Where(d => d.Status != Domain.Sales.DeliveryStatus.Draft), PrintableType.DeliveryNote), PrintableType.DeliveryNote);
        await Add(Pending(db.SalesOrders.Where(d => d.Status != Domain.Sales.SalesOrderStatus.Draft), PrintableType.SalesOrder), PrintableType.SalesOrder);
        await Add(Pending(db.Quotes.Where(d => d.Status != Domain.Sales.QuoteStatus.Draft), PrintableType.Quote), PrintableType.Quote);
        await Add(Pending(db.PurchaseOrders.Where(d => d.Status != Domain.Purchasing.PurchaseOrderStatus.Draft), PrintableType.PurchaseOrder), PrintableType.PurchaseOrder);
        await Add(Pending(db.GoodsReceipts.Where(d => d.Status != Domain.Purchasing.ReceiptStatus.Draft), PrintableType.GoodsReceipt), PrintableType.GoodsReceipt);
        await Add(Pending(db.SupplierCreditNotes.Where(d => d.Status != Domain.Purchasing.SupplierCreditNoteStatus.Draft), PrintableType.SupplierCreditNote), PrintableType.SupplierCreditNote);

        foreach (var (type, id) in work)
        {
            try
            {
                // The PDF query archives a validated document on its first rendering.
                await dispatcher.Query(new GetDocumentPdf(type, id, DocumentLanguage.Fr), ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not archive {Type} {Id}", type, id);
            }
        }
    }

    private async Task PurgeExportsAsync(IServiceProvider services, Guid tenantId, CancellationToken ct)
    {
        var storage = services.GetRequiredService<IFileStorage>();
        var db = services.GetRequiredService<AppDbContext>();
        var limit = clock.GetUtcNow().UtcDateTime - ExportLifetime;

        // Exports are temporary by nature: their rows go too (hard delete, nothing to audit in a download copy).
        await db.Files.IgnoreQueryFilters([AppDbContext.SoftDeleteFilter]).Where(f => f.Category == FileCategory.Export && f.CreatedAt < limit).ExecuteDeleteAsync(ct);
        await foreach (var key in storage.ListOlderThanAsync(Application.Files.FileKeys.Exports(tenantId), limit, ct)) await storage.DeleteAsync(key, ct);
    }
}
