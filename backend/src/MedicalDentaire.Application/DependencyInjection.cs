using FluentValidation;
using MedicalDentaire.Application.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddScoped<IDispatcher, Dispatcher>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton(services, TimeProvider.System);
        services.AddScoped<Files.IFileService, Files.FileService>();
        services.AddScoped<Settings.IBrandingReader, Settings.BrandingReader>();
        services.AddScoped<Documents.IDocumentArchive, Documents.DocumentArchive>();
        services.AddScoped<Catalog.IBarcodeAllocator, Catalog.BarcodeAllocator>();
        services.AddScoped<Catalog.IPriceResolver, Catalog.PriceResolver>();
        services.AddScoped<Partners.ICustomerPricing, Partners.CustomerPricing>();
        services.AddScoped<Partners.IPartnerStatements, Partners.PartnerStatements>();
        services.AddScoped<Stock.IStockEngine, Stock.StockEngine>();
        services.AddScoped<Purchasing.IPurchaseCostAdjuster, Purchasing.PurchaseCostAdjuster>();
        services.AddScoped<Sales.ICustomerCredit, Sales.CustomerCredit>();
        services.AddScoped<Mail.IOutboundEmailProcessor, Mail.OutboundEmailProcessor>();

        // Carrier integrations by key; Phase 2 registers the real carrier APIs next to the manual one.
        services.AddScoped<Deliveries.ICarrierAdapter, Deliveries.ManualCarrierAdapter>();
        services.AddScoped<Deliveries.ICarrierAdapters, Deliveries.CarrierAdapters>();
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Register every command/query handler by convention.
        var handlerInterfaces = new[] { typeof(ICommandHandler<,>), typeof(IQueryHandler<,>) };
        foreach (var type in assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false }))
        {
            foreach (var contract in type.GetInterfaces()
                         .Where(i => i.IsGenericType && handlerInterfaces.Contains(i.GetGenericTypeDefinition())))
            {
                services.AddScoped(contract, type);
            }
        }

        // Handlers whose steps are composed by another handler in the same unit of work (the counter sale).
        foreach (var type in new[] { typeof(Sales.QuoteAndOrderHandlers), typeof(Sales.DeliveryHandlers), typeof(Sales.InvoicingHandlers), typeof(Payments.PaymentHandlers), typeof(Purchasing.SupplierReturnHandlers) })
        {
            services.AddScoped(type);
        }

        return services;
    }
}
