using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Financial.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AdvancedAccounting.Modules.Financial.Services;

public sealed class FiscalYearService(
    IDbContextFactory<AppDbContext> dbContextFactory)
    : IFiscalYearService
{
    public async Task<FiscalYear> GetOrCreateActiveAsync(
        DateTime transactionDate,
        CancellationToken cancellationToken = default)
    {
        var transactionUtc = ToUtc(transactionDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var fiscalYear = await EnsureTransactionAllowedAsync(
                dbContext,
                transactionUtc,
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return fiscalYear;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<FiscalYear> EnsureTransactionAllowedAsync(
        AppDbContext dbContext,
        DateTime transactionDate,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        var transactionUtc = ToUtc(transactionDate);
        var fiscalYear = await dbContext.FiscalYears
            .SingleOrDefaultAsync(
                year =>
                    !year.IsClosed &&
                    transactionUtc >= year.StartDate &&
                    transactionUtc <= year.EndDate,
                cancellationToken);

        if (fiscalYear is not null)
        {
            return fiscalYear;
        }

        var containingClosedYear = await dbContext.FiscalYears
            .AsNoTracking()
            .AnyAsync(
                year =>
                    year.IsClosed &&
                    transactionUtc >= year.StartDate &&
                    transactionUtc <= year.EndDate,
                cancellationToken);

        if (containingClosedYear)
        {
            throw new InvalidOperationException(
                "The transaction date belongs to a closed fiscal year.");
        }

        var anotherOpenYear = await dbContext.FiscalYears
            .AsNoTracking()
            .AnyAsync(
                year => !year.IsClosed,
                cancellationToken);

        if (anotherOpenYear)
        {
            throw new InvalidOperationException(
                "Close the current fiscal year before opening a new period.");
        }

        var startDate = new DateTime(
            transactionUtc.Year,
            1,
            1,
            0,
            0,
            0,
            DateTimeKind.Utc);
        var endDate = startDate.AddYears(1).AddTicks(-1);

        var overlapsExisting = await dbContext.FiscalYears
            .AsNoTracking()
            .AnyAsync(
                year =>
                    startDate <= year.EndDate &&
                    endDate >= year.StartDate,
                cancellationToken);

        if (overlapsExisting)
        {
            throw new InvalidOperationException(
                "A fiscal year already overlaps the requested period.");
        }

        fiscalYear = new FiscalYear
        {
            YearName = transactionUtc.Year.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            StartDate = startDate,
            EndDate = endDate,
            IsClosed = false
        };
        dbContext.FiscalYears.Add(fiscalYear);
        return fiscalYear;
    }

    public async Task CloseAsync(
        Guid fiscalYearId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var fiscalYear = await dbContext.FiscalYears
            .SingleOrDefaultAsync(
                year => year.Id == fiscalYearId,
                cancellationToken)
            ?? throw new InvalidOperationException(
                "The fiscal year does not exist.");

        fiscalYear.IsClosed = true;
        await dbContext.SaveChangesAsync(cancellationToken);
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
