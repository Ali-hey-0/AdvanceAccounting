using AdvancedAccounting.Modules.Financial.Models;

namespace AdvancedAccounting.Modules.Financial.Repositories;

public interface IFinancialRepository
{
    Task<decimal> GetTotalSalesAsync(
        DateTime startDate,
        DateTime endDate);

    Task<decimal> GetNetProfitAsync(
        DateTime startDate,
        DateTime endDate);

    Task<decimal> GetTotalDiscountsAsync(
        DateTime startDate,
        DateTime endDate);

    Task<Dictionary<string, decimal>> GetDailyDashboardStatsAsync();

    Task<IReadOnlyList<DailyFinancialTrendPoint>>
        GetDailyFinancialTrendAsync(
            DateTime startDate,
            DateTime endDate);

    Task<IEnumerable<ProductSalesDto>> GetTopSellingProductsAsync(
        int count);

    Task<IEnumerable<Cheque>> GetUpcomingChequesAsync(int daysAhead);
}
