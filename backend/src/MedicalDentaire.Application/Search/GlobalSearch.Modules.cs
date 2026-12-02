namespace MedicalDentaire.Application.Search;

internal sealed partial class GlobalSearchHandler
{
    private partial Task AddModuleHitsAsync(List<SearchHit> hits, string term, string like, CancellationToken ct) => Task.CompletedTask;
}
