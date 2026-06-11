namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed record InventoryAnalytics(
    decimal TotalInventoryValue,
    decimal TotalPotentialValue,
    decimal PotentialProfit);
