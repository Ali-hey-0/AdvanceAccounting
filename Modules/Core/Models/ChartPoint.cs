namespace AdvancedAccounting.Modules.Core.Models;

public sealed record ChartPoint(
    string Key,
    string Label,
    decimal Value,
    DateTime? Date = null);
