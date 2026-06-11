using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class PurchaseInvoice : SyncEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public Guid WarehouseId { get; set; }

    public Guid FiscalYearId { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal Discount { get; set; }

    public decimal Tax { get; set; }

    public decimal FinalAmount { get; set; }

    public Warehouse Warehouse { get; set; } = null!;

    public FiscalYear FiscalYear { get; set; } = null!;

    public List<PurchaseInvoiceItem> Items { get; set; } = [];

    public List<InventoryMovement> InventoryMovements { get; set; } = [];

    public List<GeneralLedgerEntry> GeneralLedgerEntries { get; set; } = [];
}
