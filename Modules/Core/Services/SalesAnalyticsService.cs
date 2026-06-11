using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Reports.Extensions;
using AdvancedAccounting.Modules.Reports.Models;
using AdvancedAccounting.Modules.Sales.Models;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class SalesAnalyticsService(
    IDbContextFactory<AppDbContext> dbContextFactory,
    IAuthenticationService authenticationService)
    : ISalesAnalyticsService
{
    public async Task<decimal> GetSalespersonTotalSalesAsync(
        Guid salespersonId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        authenticationService.RequireManager();
        ValidateRange(fromDate, toDate);

        var filter = new ReportFilterParams
        {
            FromDate = fromDate,
            ToDate = toDate,
            SalespersonId = salespersonId
        };

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var values = await dbContext.Invoices
            .AsNoTracking()
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided)
            .ApplyReportFilter(filter)
            .Select(invoice => invoice.FinalAmount)
            .ToListAsync(cancellationToken);

        return values.Sum();
    }

    public async Task<List<AttendanceLog>>
        GetUserAttendanceHistoryAsync(
            Guid userId,
            DateTime fromDate,
            DateTime toDate,
            CancellationToken cancellationToken = default)
    {
        authenticationService.RequireManager();
        ValidateRange(fromDate, toDate);

        var fromUtc = ToUtc(fromDate);
        var toUtc = ToUtc(toDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.AttendanceLogs
            .AsNoTracking()
            .Include(log => log.User)
            .Where(log =>
                log.UserId == userId &&
                log.LoginTime >= fromUtc &&
                log.LoginTime < toUtc)
            .OrderByDescending(log => log.LoginTime)
            .ToListAsync(cancellationToken);
    }

    private static void ValidateRange(
        DateTime fromDate,
        DateTime toDate)
    {
        if (toDate <= fromDate)
        {
            throw new ArgumentException(
                "The end date must be later than the start date.",
                nameof(toDate));
        }
    }

    private static DateTime ToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(
                value,
                DateTimeKind.Local).ToUniversalTime()
        };
    }
}
