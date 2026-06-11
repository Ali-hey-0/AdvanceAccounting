using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class DatabaseInitializationService(
    IDbContextFactory<AppDbContext> dbContextFactory,
    DataMigrationHelper dataMigrationHelper)
{
    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.MigrateAsync(cancellationToken);
        await dataMigrationHelper.EnsureStockDataMigratedAsync(
            dbContext);
    }
}
