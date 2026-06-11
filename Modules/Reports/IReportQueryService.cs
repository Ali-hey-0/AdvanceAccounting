using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Reports.Models;

namespace AdvancedAccounting.Modules.Reports;

public interface IReportQueryService
{
    Task<PagedResult<GeneralLedgerEntry>> GetLedgerEntriesAsync(
        ReportFilterParams filter,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResult<InventoryMovement>> GetInventoryMovementsAsync(
        ReportFilterParams filter,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
