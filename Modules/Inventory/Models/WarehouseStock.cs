using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class WarehouseStock : SyncEntity
{
    public Guid ProductId { get; set; }

    public Guid WarehouseId { get; set; }

    public double CurrentStock { get; set; }

    public double ReorderPoint { get; set; }

    public Product Product { get; set; } = null!;

    public Warehouse Warehouse { get; set; } = null!;
}
