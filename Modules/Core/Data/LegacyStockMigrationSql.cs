namespace AdvancedAccounting.Modules.Core.Data;

public static class LegacyStockMigrationSql
{
    public const string StageLegacyProductStock =
        """
        CREATE TABLE IF NOT EXISTS LegacyProductStocks (
            ProductId TEXT NOT NULL PRIMARY KEY,
            CurrentStock REAL NOT NULL
        );

        INSERT OR REPLACE INTO LegacyProductStocks (
            ProductId,
            CurrentStock)
        SELECT
            Id,
            COALESCE(CurrentStock, 0)
        FROM Products;
        """;
}
