namespace AdvancedAccounting.Modules.Financial.Models;

public sealed record ProfitLossResult(
    decimal GrossRevenue,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal OperationalExpenses,
    decimal NetProfit,
    decimal NetProfitMarginPercentage);

public sealed record InflationValuationResult(
    decimal HistoricalValue,
    decimal BaselineIndex,
    decimal CurrentIndex,
    decimal InflationAdjustedValue,
    decimal ValueDifference);

public sealed record TrialBalanceRow(
    string AccountCode,
    string AccountName,
    LedgerAccountCategory Category,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal Balance);
