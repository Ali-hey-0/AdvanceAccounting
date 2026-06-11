using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Reports.Models;

namespace AdvancedAccounting.Modules.Inventory.Repositories;

public interface IPurchaseInvoiceRepository
{
    Task CreateAsync(
        PurchaseInvoice invoice,
        IReadOnlyCollection<PurchaseInvoiceItem> items,
        CancellationToken cancellationToken = default);

    Task<PurchaseInvoice?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResult<PurchaseInvoice>> GetPagedAsync(
        ReportFilterParams filter,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
