using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Financial.Models;

namespace AdvancedAccounting.Modules.Financial.Services;

public interface IFiscalYearService
{
    Task<FiscalYear> GetOrCreateActiveAsync(
        DateTime transactionDate,
        CancellationToken cancellationToken = default);

    Task<FiscalYear> EnsureTransactionAllowedAsync(
        AppDbContext dbContext,
        DateTime transactionDate,
        CancellationToken cancellationToken = default);

    Task CloseAsync(
        Guid fiscalYearId,
        CancellationToken cancellationToken = default);
}
