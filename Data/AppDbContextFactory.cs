using AdvancedAccounting.Modules.Core.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AdvancedAccounting.Data;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var designTimeDatabasePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            LocalDatabasePaths.DatabaseFileName);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = designTimeDatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        }.ToString();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
