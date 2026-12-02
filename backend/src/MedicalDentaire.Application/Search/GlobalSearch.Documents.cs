namespace MedicalDentaire.Application.Search;

internal sealed partial class GlobalSearchHandler
{
    private partial Task AddDocumentHitsAsync(List<SearchHit> hits, string term, string like, CancellationToken ct) => Task.CompletedTask;
}
