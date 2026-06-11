using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class Warehouse : SyncEntity
{
    public static readonly Guid DefaultWarehouseId =
        Guid.Parse("7f765f85-5d6c-4bb0-9462-3bf5dd89b326");

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public List<WarehouseStock> Stocks { get; set; } = [];
}
