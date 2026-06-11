using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class ProductBarcode : SyncEntity
{
    public Guid ProductId { get; set; }

    public string Value { get; set; } = string.Empty;

    public Product Product { get; set; } = null!;
}
