using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Reports.Extensions;
using AdvancedAccounting.Modules.Reports.Models;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Reports;

public sealed class ReportQueryService(
    IDbContextFactory<AppDbContext> dbContextFactory)
    : IReportQueryService
{
    public async Task<PagedResult<GeneralLedgerEntry>>
        GetLedgerEntriesAsync(
            ReportFilterParams filter,
            int pageIndex,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        ValidatePage(pageIndex, pageSize);
        filter ??= new ReportFilterParams();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.GeneralLedgerEntries
            .AsNoTracking()
            .ApplyReportFilter(filter);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(entry => entry.TransactionDate)
            .ThenBy(entry => entry.JournalNumber)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return PagedResult<GeneralLedgerEntry>.Create(
            items,
            totalCount,
            pageIndex,
            pageSize);
    }

    public async Task<PagedResult<InventoryMovement>>
        GetInventoryMovementsAsync(
            ReportFilterParams filter,
            int pageIndex,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        ValidatePage(pageIndex, pageSize);
        filter ??= new ReportFilterParams();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.InventoryMovements
            .AsNoTracking()
            .ApplyReportFilter(filter);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(movement => movement.Product)
            .Include(movement => movement.Warehouse)
            .OrderByDescending(movement => movement.OccurredAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return PagedResult<InventoryMovement>.Create(
            items,
            totalCount,
            pageIndex,
            pageSize);
    }

    private static void ValidatePage(int pageIndex, int pageSize)
    {
        if (pageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (pageSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }
    }
}
