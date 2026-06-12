using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Data.Common;
using System.Globalization;

namespace AdvancedAccounting.Modules.Core.Data;

public sealed class DataMigrationHelper
{
    private const string MigrationKey =
        "legacy-product-stock-to-warehouse-stock-v1";
    private const string LegacyStockTable = "LegacyProductStocks";

    public async Task EnsureStockDataMigratedAsync(
        AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!await TableExistsAsync(
                context,
                "Products") ||
            !await TableExistsAsync(
                context,
                "Warehouses") ||
            !await TableExistsAsync(
                context,
                "WarehouseStocks"))
        {
            return;
        }

        await using var transaction =
            await context.Database.BeginTransactionAsync();
        var dbTransaction = transaction.GetDbTransaction();

        try
        {
            await EnsureMigrationLedgerAsync(
                context,
                dbTransaction);

            if (await IsMigrationCompletedAsync(
                    context,
                    dbTransaction))
            {
                await transaction.CommitAsync();
                return;
            }

            var warehouse = await EnsureDefaultWarehouseAsync(
                context);
            var missingStockCount = await GetMissingStockCountAsync(
                context,
                dbTransaction,
                warehouse.Id);

            if (missingStockCount > 0)
            {
                var stockSource = await ResolveLegacyStockSourceAsync(
                    context,
                    dbTransaction);

                if (stockSource is null)
                {
                    throw new InvalidOperationException(
                        "Legacy products require warehouse-stock migration, " +
                        "but neither Products.CurrentStock nor the " +
                        "LegacyProductStocks staging table exists.");
                }

                var legacyStocks = await ReadLegacyStocksAsync(
                    context,
                    dbTransaction,
                    warehouse.Id,
                    stockSource);

                if (legacyStocks.Count != missingStockCount)
                {
                    throw new InvalidOperationException(
                        "Legacy stock staging is incomplete. The number of " +
                        "migratable product balances does not match the " +
                        "number of products without default-warehouse stock.");
                }

                await ApplyLegacyStocksAsync(
                    context,
                    warehouse.Id,
                    legacyStocks);
            }

            await MarkMigrationCompletedAsync(
                context,
                dbTransaction);
            await DropLegacyStockTableAsync(
                context,
                dbTransaction);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task EnsureAdministratorRoleAsync(
        AppDbContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!await TableExistsAsync(
                context,
                "AppUsers"))
        {
            return;
        }

        var hasAdministrator = await context.AppUsers
            .IgnoreQueryFilters()
            .AnyAsync(
                user =>
                    user.Role == UserRole.Administrator &&
                    user.IsActive,
                cancellationToken);

        if (hasAdministrator)
        {
            return;
        }

        await using var transaction =
            await context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var legacyManager = await context.AppUsers
                .IgnoreQueryFilters()
                .Where(user =>
                    user.Role == UserRole.SalesManager &&
                    user.IsActive)
                .OrderBy(user => user.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (legacyManager is not null)
            {
                legacyManager.Role = UserRole.Administrator;
                legacyManager.UpdatedAt = DateTime.UtcNow;
                legacyManager.IsSynced = false;
                await context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task<Warehouse> EnsureDefaultWarehouseAsync(
        AppDbContext context)
    {
        var warehouse = await context.Warehouses
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(item =>
                item.Id == Warehouse.DefaultWarehouseId);

        if (warehouse is not null)
        {
            if (warehouse.IsDeleted)
            {
                warehouse.IsDeleted = false;
                warehouse.IsSynced = false;
                await context.SaveChangesAsync();
            }

            return warehouse;
        }

        var conflictingCode = await context.Warehouses
            .IgnoreQueryFilters()
            .AnyAsync(item =>
                item.Code == "MAIN");

        if (conflictingCode)
        {
            throw new InvalidOperationException(
                "A warehouse with code MAIN already exists with a " +
                "different ID. Resolve the warehouse identity conflict " +
                "before migrating legacy stock.");
        }

        warehouse = new Warehouse
        {
            Id = Warehouse.DefaultWarehouseId,
            Name = "Main Warehouse / انبار مرکزی",
            Code = "MAIN"
        };
        context.Warehouses.Add(warehouse);
        await context.SaveChangesAsync();

        return warehouse;
    }

    private static async Task ApplyLegacyStocksAsync(
        AppDbContext context,
        Guid warehouseId,
        IReadOnlyCollection<LegacyStockRow> legacyStocks)
    {
        var productIds = legacyStocks
            .Select(stock => stock.ProductId)
            .ToList();
        var existingRows = await context.WarehouseStocks
            .IgnoreQueryFilters()
            .Where(stock =>
                stock.WarehouseId == warehouseId &&
                productIds.Contains(stock.ProductId))
            .ToDictionaryAsync(stock => stock.ProductId);

        foreach (var legacyStock in legacyStocks)
        {
            if (double.IsNaN(legacyStock.CurrentStock) ||
                double.IsInfinity(legacyStock.CurrentStock))
            {
                throw new InvalidOperationException(
                    $"Product {legacyStock.ProductId} has an invalid " +
                    "legacy stock value.");
            }

            if (existingRows.TryGetValue(
                    legacyStock.ProductId,
                    out var existingStock))
            {
                existingStock.CurrentStock =
                    legacyStock.CurrentStock;
                existingStock.IsDeleted = false;
                existingStock.IsSynced = false;
                continue;
            }

            context.WarehouseStocks.Add(new WarehouseStock
            {
                ProductId = legacyStock.ProductId,
                WarehouseId = warehouseId,
                CurrentStock = legacyStock.CurrentStock
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task<string?> ResolveLegacyStockSourceAsync(
        AppDbContext context,
        DbTransaction transaction)
    {
        if (await ColumnExistsAsync(
                context,
                transaction,
                "Products",
                "CurrentStock"))
        {
            return "Products";
        }

        return await TableExistsAsync(
            context,
            LegacyStockTable,
            transaction)
            ? LegacyStockTable
            : null;
    }

    private static async Task<List<LegacyStockRow>>
        ReadLegacyStocksAsync(
            AppDbContext context,
            DbTransaction transaction,
            Guid warehouseId,
            string source)
    {
        var sql = source == "Products"
            ? """
              SELECT p.Id, COALESCE(p.CurrentStock, 0)
              FROM Products p
              WHERE NOT EXISTS (
                  SELECT 1
                  FROM WarehouseStocks ws
                  WHERE ws.ProductId = p.Id
                    AND ws.WarehouseId = $warehouseId
                    AND ws.IsDeleted = 0);
              """
            : """
              SELECT legacy.ProductId, COALESCE(legacy.CurrentStock, 0)
              FROM LegacyProductStocks legacy
              INNER JOIN Products p
                  ON p.Id = legacy.ProductId
              WHERE NOT EXISTS (
                  SELECT 1
                  FROM WarehouseStocks ws
                  WHERE ws.ProductId = legacy.ProductId
                    AND ws.WarehouseId = $warehouseId
                    AND ws.IsDeleted = 0);
              """;
        await using var command = CreateCommand(
            context,
            transaction,
            sql);
        AddParameter(
            command,
            "$warehouseId",
            warehouseId.ToString());
        await using var reader = await command.ExecuteReaderAsync();
        var result = new List<LegacyStockRow>();

        while (await reader.ReadAsync())
        {
            result.Add(new LegacyStockRow(
                ReadGuid(reader.GetValue(0)),
                Convert.ToDouble(
                    reader.GetValue(1),
                    CultureInfo.InvariantCulture)));
        }

        return result;
    }

    private static async Task<int> GetMissingStockCountAsync(
        AppDbContext context,
        DbTransaction transaction,
        Guid warehouseId)
    {
        const string sql =
            """
            SELECT COUNT(*)
            FROM Products p
            WHERE NOT EXISTS (
                SELECT 1
                FROM WarehouseStocks ws
                WHERE ws.ProductId = p.Id
                  AND ws.WarehouseId = $warehouseId
                  AND ws.IsDeleted = 0);
            """;
        await using var command = CreateCommand(
            context,
            transaction,
            sql);
        AddParameter(
            command,
            "$warehouseId",
            warehouseId.ToString());

        return Convert.ToInt32(
            await command.ExecuteScalarAsync(),
            CultureInfo.InvariantCulture);
    }

    private static async Task EnsureMigrationLedgerAsync(
        AppDbContext context,
        DbTransaction transaction)
    {
        const string sql =
            """
            CREATE TABLE IF NOT EXISTS LocalDataMigrations (
                MigrationKey TEXT NOT NULL PRIMARY KEY,
                CompletedAtUtc TEXT NOT NULL
            );
            """;
        await ExecuteNonQueryAsync(
            context,
            transaction,
            sql);
    }

    private static async Task<bool> IsMigrationCompletedAsync(
        AppDbContext context,
        DbTransaction transaction)
    {
        const string sql =
            """
            SELECT COUNT(*)
            FROM LocalDataMigrations
            WHERE MigrationKey = $migrationKey;
            """;
        await using var command = CreateCommand(
            context,
            transaction,
            sql);
        AddParameter(
            command,
            "$migrationKey",
            MigrationKey);

        return Convert.ToInt32(
            await command.ExecuteScalarAsync(),
            CultureInfo.InvariantCulture) > 0;
    }

    private static async Task MarkMigrationCompletedAsync(
        AppDbContext context,
        DbTransaction transaction)
    {
        const string sql =
            """
            INSERT OR REPLACE INTO LocalDataMigrations (
                MigrationKey,
                CompletedAtUtc)
            VALUES (
                $migrationKey,
                $completedAtUtc);
            """;
        await using var command = CreateCommand(
            context,
            transaction,
            sql);
        AddParameter(
            command,
            "$migrationKey",
            MigrationKey);
        AddParameter(
            command,
            "$completedAtUtc",
            DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
    }

    private static Task DropLegacyStockTableAsync(
        AppDbContext context,
        DbTransaction transaction)
    {
        return ExecuteNonQueryAsync(
            context,
            transaction,
            "DROP TABLE IF EXISTS LegacyProductStocks;");
    }

    private static async Task<bool> TableExistsAsync(
        AppDbContext context,
        string tableName,
        DbTransaction? transaction = null)
    {
        const string sql =
            """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table'
              AND name = $tableName;
            """;
        await using var command = CreateCommand(
            context,
            transaction,
            sql);
        AddParameter(
            command,
            "$tableName",
            tableName);

        return Convert.ToInt32(
            await command.ExecuteScalarAsync(),
            CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<bool> ColumnExistsAsync(
        AppDbContext context,
        DbTransaction transaction,
        string tableName,
        string columnName)
    {
        await using var command = CreateCommand(
            context,
            transaction,
            $"PRAGMA table_info(\"{tableName}\");");
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            if (string.Equals(
                    reader.GetString(1),
                    columnName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task ExecuteNonQueryAsync(
        AppDbContext context,
        DbTransaction transaction,
        string sql)
    {
        await using var command = CreateCommand(
            context,
            transaction,
            sql);
        await command.ExecuteNonQueryAsync();
    }

    private static DbCommand CreateCommand(
        AppDbContext context,
        DbTransaction? transaction,
        string sql)
    {
        var connection = context.Database.GetDbConnection();

        if (connection.State != System.Data.ConnectionState.Open)
        {
            connection.Open();
        }

        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        return command;
    }

    private static void AddParameter(
        DbCommand command,
        string name,
        object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private static Guid ReadGuid(object value)
    {
        return value switch
        {
            Guid guid => guid,
            string text => Guid.Parse(text),
            byte[] bytes when bytes.Length == 16 => new Guid(bytes),
            _ => Guid.Parse(
                Convert.ToString(
                    value,
                    CultureInfo.InvariantCulture) ??
                throw new InvalidDataException(
                    "A legacy product ID could not be read."))
        };
    }

    private sealed record LegacyStockRow(
        Guid ProductId,
        double CurrentStock);
}
