namespace AdvancedAccounting.Shared.Domain;

public abstract class SyncEntity : ISyncEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public bool IsSynced { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Guid? ServerId { get; set; }
}
