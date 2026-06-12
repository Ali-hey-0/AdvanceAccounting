using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Data;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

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
        await dataMigrationHelper.EnsureAdministratorRoleAsync(
            dbContext,
            cancellationToken);
        await ValidateRequiredSchemaAsync(
            dbContext,
            cancellationToken);
        if (DatabaseSeeder.IsQaSeedingEnabled())
        {
            await DatabaseSeeder.SeedDatabaseAsync(
                dbContext,
                cancellationToken);
        }
    }

    private static async Task ValidateRequiredSchemaAsync(
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var requiredTables = new[]
        {
            "Products",
            "Warehouses",
            "WarehouseStocks",
            "Invoices",
            "InvoiceItems",
            "GeneralLedgerEntries",
            "FiscalYears",
            "InventoryMovements",
            "PurchaseInvoices",
            "PurchaseInvoiceItems",
            "AppUsers",
            "AttendanceLogs",
            "LicenseConfigurations"
        };
        var missingTables = new List<string>();
        var missingColumns = new List<string>();
        var connection = dbContext.Database.GetDbConnection();

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        foreach (var tableName in requiredTables)
        {
            if (!await TableExistsAsync(
                    connection,
                    tableName,
                    cancellationToken))
            {
                missingTables.Add(tableName);
            }
        }

        if (!missingTables.Contains("Products"))
        {
            foreach (var columnName in new[]
                     {
                         "Category",
                         "ImagePath"
                     })
            {
                if (!await ColumnExistsAsync(
                        connection,
                        "Products",
                        columnName,
                        cancellationToken))
                {
                    missingColumns.Add($"Products.{columnName}");
                }
            }
        }

        if (!missingTables.Contains("AppUsers") &&
            !await ColumnExistsAsync(
                connection,
                "AppUsers",
                "Email",
                cancellationToken))
        {
            missingColumns.Add("AppUsers.Email");
        }

        if (missingTables.Count > 0 ||
            missingColumns.Count > 0)
        {
            var details = new List<string>();

            if (missingTables.Count > 0)
            {
                details.Add(
                    $"Missing tables: {string.Join(", ", missingTables)}.");
            }

            if (missingColumns.Count > 0)
            {
                details.Add(
                    $"Missing columns: {string.Join(", ", missingColumns)}.");
            }

            throw new InvalidOperationException(
                "The local database schema is older than the application " +
                $"model. {string.Join(" ", details)} " +
                "Create and review the pending EF Core migration before " +
                "publishing the application.");
        }
    }

    private static async Task<bool> TableExistsAsync(
        DbConnection connection,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table'
              AND name = $tableName;
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$tableName";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);

        var count = Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            System.Globalization.CultureInfo.InvariantCulture);

        return count > 0;
    }

    private static async Task<bool> ColumnExistsAsync(
        DbConnection connection,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*)
            FROM pragma_table_info($tableName)
            WHERE name = $columnName;
            """;
        var tableParameter = command.CreateParameter();
        tableParameter.ParameterName = "$tableName";
        tableParameter.Value = tableName;
        command.Parameters.Add(tableParameter);
        var columnParameter = command.CreateParameter();
        columnParameter.ParameterName = "$columnName";
        columnParameter.Value = columnName;
        command.Parameters.Add(columnParameter);

        var count = Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            System.Globalization.CultureInfo.InvariantCulture);

        return count > 0;
    }
}
