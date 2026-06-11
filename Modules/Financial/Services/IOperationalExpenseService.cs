using AdvancedAccounting.Modules.Financial.Models;

namespace AdvancedAccounting.Modules.Financial.Services;

public interface IOperationalExpenseService
{
    Task<OperationalExpense> CreateAsync(
        OperationalExpense expense,
        CancellationToken cancellationToken = default);
}
