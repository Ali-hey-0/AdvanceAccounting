using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Core.Models;

public sealed class AuditLog : SyncEntity
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public string ActionType { get; set; } = string.Empty;

    public string EntityName { get; set; } = string.Empty;

    public string EntityId { get; set; } = string.Empty;

    public string Details { get; set; } = "{}";
}
