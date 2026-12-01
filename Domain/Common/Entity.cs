namespace ErpMinero.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; protected init; }

    protected Entity()
    {
    }

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw DomainException.Validation("entity.invalid_id", "Entity Id cannot be empty.");
        }

        Id = id;
    }
}

public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; }
    bool IsDeleted => DeletedAt.HasValue;
}

public abstract class AuditableEntity : Entity, ISoftDeletable
{
    public DateTimeOffset CreatedAt { get; protected init; }
    public DateTimeOffset UpdatedAt { get; protected set; }
    public DateTimeOffset? DeletedAt { get; protected set; }

    protected AuditableEntity()
    {
    }

    protected AuditableEntity(Guid id, DateTimeOffset? now = null)
        : base(id)
    {
        var timestamp = now ?? DateTimeOffset.UtcNow;
        CreatedAt = timestamp;
        UpdatedAt = timestamp;
    }

    protected void Touch(DateTimeOffset? now = null)
    {
        UpdatedAt = now ?? DateTimeOffset.UtcNow;
    }

    public virtual void SoftDelete(DateTimeOffset? now = null)
    {
        if (DeletedAt.HasValue)
        {
            return;
        }

        var timestamp = now ?? DateTimeOffset.UtcNow;
        DeletedAt = timestamp;
        UpdatedAt = timestamp;
    }
}
