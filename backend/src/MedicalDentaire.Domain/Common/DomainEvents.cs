namespace MedicalDentaire.Domain.Common;

/// <summary>Something that happened in the domain and that other modules (or external channels) may react to.</summary>
public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}

/// <summary>Entity that records domain events; the DbContext turns them into outbox messages in the same SaveChanges.</summary>
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}

/// <summary>Tenant-owned aggregate root that raises domain events.</summary>
public abstract class AggregateRoot : TenantEntity, IHasDomainEvents
{
    private readonly List<IDomainEvent> events = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => events;

    protected void Raise(IDomainEvent domainEvent) => events.Add(domainEvent);

    public void ClearDomainEvents() => events.Clear();
}

/// <summary>
/// Transactional outbox row: written in the same transaction as the business change, read later by a
/// publisher (Phase 2: WooCommerce sync, carrier webhooks). Never updated by business code.
/// </summary>
public sealed class OutboxMessage : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "{}";
    public DateTime OccurredAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int Attempts { get; set; }
    public string? Error { get; set; }
}
