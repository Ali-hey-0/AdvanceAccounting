namespace AdvancedAccounting.Modules.Financial.Models;

public sealed record DailyFinancialTrendPoint(
    DateTime Date,
    decimal Revenue,
    decimal NetProfit);
