using AdvancedAccounting.Modules.Sales.Models;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Reports.Models;

namespace AdvancedAccounting.Modules.Sales.Repositories;

public interface IInvoiceRepository
{
    Task CreateInvoiceAsync(
        Invoice invoice,
        List<InvoiceItem> items);

    Task<IEnumerable<Invoice>> GetAllInvoicesAsync();

    Task<IEnumerable<Invoice>> GetInvoicesAsync(
        DateTime startDate,
        DateTime endDate);

    Task<Invoice?> GetInvoiceByIdAsync(Guid id);

    Task VoidInvoiceAsync(Guid id, string reason);

    Task<PagedResult<Invoice>> GetPagedAsync(
        ReportFilterParams filter,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
