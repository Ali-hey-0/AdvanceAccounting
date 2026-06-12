namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class InventoryFilterParams
{
    public string? SearchQuery { get; set; }

    public DateTime? DateFrom { get; set; }

    public DateTime? DateTo { get; set; }

    public InventoryDateField DateField { get; set; } =
        InventoryDateField.CreatedAt;

    public double? MinimumStock { get; set; }

    public double? MaximumStock { get; set; }

    public InventoryOperationalStatus OperationalStatus { get; set; } =
        InventoryOperationalStatus.All;
}
