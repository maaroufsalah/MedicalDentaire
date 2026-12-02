namespace MedicalDentaire.Domain.Common;

/// <summary>
/// Base of every persisted object. Ids are UUID v7: generated in the app (no round trip),
/// time-ordered so B-tree inserts stay append-only, and not guessable like integer ids.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
}

/// <summary>Row belongs to one tenant. The DbContext filters and stamps <see cref="TenantId"/> automatically.</summary>
public interface ITenantOwned
{
    Guid TenantId { get; set; }
}

/// <summary>Who/when columns, stamped by the DbContext on SaveChanges.</summary>
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    Guid? CreatedBy { get; set; }
    DateTime? UpdatedAt { get; set; }
    Guid? UpdatedBy { get; set; }
}

/// <summary>Reference data is never physically deleted: documents keep pointing at it.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
    Guid? DeletedBy { get; set; }
}

/// <summary>Tenant-owned, audited entity: the default base of business objects.</summary>
public abstract class TenantEntity : Entity, ITenantOwned, IAuditable
{
    public Guid TenantId { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}

/// <summary>Tenant-owned reference data with soft delete.</summary>
public abstract class ReferenceEntity : TenantEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
