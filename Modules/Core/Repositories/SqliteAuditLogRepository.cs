using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Core.Repositories;

public sealed class SqliteAuditLogRepository(
    IDbContextFactory<AppDbContext> dbContextFactory)
    : IAuditLogRepository
{
    public void AddToContext(
        AppDbContext dbContext,
        string actionType,
        string entityName,
        string entityId,
        string details)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        var auditLog = CreateLog(
            actionType,
            entityName,
            entityId,
            details);

        dbContext.AuditLogs.Add(auditLog);
    }

    public async Task AppendAsync(
        string actionType,
        string entityName,
        string entityId,
        string details,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        dbContext.AuditLogs.Add(CreateLog(
            actionType,
            entityName,
            entityId,
            details));

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> GetRecentAsync(
        int count,
        CancellationToken cancellationToken = default)
    {
        if (count <= 0)
        {
            return [];
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(log => log.Timestamp)
            .Take(Math.Min(count, 500))
            .ToListAsync(cancellationToken);
    }

    private static AuditLog CreateLog(
        string actionType,
        string entityName,
        string entityId,
        string details)
    {
        if (string.IsNullOrWhiteSpace(actionType))
        {
            throw new ArgumentException(
                "Audit action type is required.",
                nameof(actionType));
        }

        if (string.IsNullOrWhiteSpace(entityName))
        {
            throw new ArgumentException(
                "Audit entity name is required.",
                nameof(entityName));
        }

        return new AuditLog
        {
            Timestamp = DateTime.UtcNow,
            ActionType = actionType.Trim(),
            EntityName = entityName.Trim(),
            EntityId = entityId?.Trim() ?? string.Empty,
            Details = string.IsNullOrWhiteSpace(details)
                ? "{}"
                : details,
            IsSynced = false,
            IsDeleted = false
        };
    }
}
