using AdvancedAccounting.Modules.Sales.Models;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class InventoryMovement : SyncEntity
{
    public Guid ProductId { get; set; }

    public Guid WarehouseId { get; set; }

    public Guid? PurchaseInvoiceId { get; set; }

    public Guid? InvoiceId { get; set; }

    public InventoryMovementType MovementType { get; set; }

    public double Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public DateTime OccurredAt { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public Product Product { get; set; } = null!;

    public Warehouse Warehouse { get; set; } = null!;

    public PurchaseInvoice? PurchaseInvoice { get; set; }

    public Invoice? Invoice { get; set; }
}
