using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public interface ISalesAnalyticsService
{
    Task<decimal> GetSalespersonTotalSalesAsync(
        Guid salespersonId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);

    Task<List<AttendanceLog>> GetUserAttendanceHistoryAsync(
        Guid userId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);
}
