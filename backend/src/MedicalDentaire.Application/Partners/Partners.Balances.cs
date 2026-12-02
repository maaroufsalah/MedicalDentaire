namespace MedicalDentaire.Application.Partners;

internal sealed partial class PartnerHandlers
{
    private partial Task<Dictionary<Guid, decimal>> BalancesAsync(PartnerKind kind, List<Guid> ids, CancellationToken ct) =>
        Task.FromResult(new Dictionary<Guid, decimal>());
}
