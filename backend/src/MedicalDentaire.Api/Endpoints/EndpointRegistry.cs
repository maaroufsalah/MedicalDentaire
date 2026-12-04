namespace MedicalDentaire.Api.Endpoints;

internal static class EndpointRegistry
{
    /// <summary>Every module registers its routes here, under /api.</summary>
    public static void MapModules(this IEndpointRouteBuilder api)
    {
        api.MapAuth();
        api.MapSettings();
        api.MapAudit();
        api.MapCatalog();
        api.MapPartners();
        api.MapStock();
        api.MapPurchasing();
        api.MapSales();
        api.MapDeliveries();
        api.MapPayments();
        api.MapAccounting();
        api.MapDocuments();
        api.MapMail();
        api.MapFiles();
        api.MapDashboard();
        api.MapShowcase();
    }
}
