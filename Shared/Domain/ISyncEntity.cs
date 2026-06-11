namespace AdvancedAccounting.Shared.Domain;

public interface ISyncEntity
{
    Guid Id { get; set; }

    bool IsSynced { get; set; }

    bool IsDeleted { get; set; }

    DateTime CreatedAt { get; set; }

    DateTime UpdatedAt { get; set; }

    Guid? ServerId { get; set; }
}
