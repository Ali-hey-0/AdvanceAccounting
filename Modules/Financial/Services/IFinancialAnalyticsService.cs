using AdvancedAccounting.Modules.Financial.Models;

namespace AdvancedAccounting.Modules.Financial.Services;

public interface IFinancialAnalyticsService
{
    Task<ProfitLossResult> GetProfitLossAsync(
        DateTime startDate,
        DateTime endDate,
        CostingStrategy costingStrategy,
        CancellationToken cancellationToken = default);

    InflationValuationResult CalculateInflationAdjustedValue(
        decimal historicalValue,
        decimal baselineIndex,
        decimal currentIndex);

    Task<IReadOnlyList<TrialBalanceRow>> GetTrialBalanceAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default);
}
