using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Repositories;

public interface IAuditLogRepository
{
    void AddToContext(
        AppDbContext dbContext,
        string actionType,
        string entityName,
        string entityId,
        string details);

    Task AppendAsync(
        string actionType,
        string entityName,
        string entityId,
        string details,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetRecentAsync(
        int count,
        CancellationToken cancellationToken = default);
}
