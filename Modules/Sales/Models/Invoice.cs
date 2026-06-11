using AdvancedAccounting.Shared.Domain;
using AdvancedAccounting.Modules.CRM.Models;
using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Sales.Models;

public sealed class Invoice : SyncEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string? CustomerPhone { get; set; }

    public Guid? CustomerClubCardId { get; set; }

    public Guid FiscalYearId { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public Guid WarehouseId { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal Discount { get; set; }

    public decimal TaxRate { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingCost { get; set; }

    public decimal OverheadCost { get; set; }

    public decimal FinalAmount { get; set; }

    public PaymentType PaymentType { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Settled;

    public PriceTier PriceTier { get; set; } = PriceTier.Retail;

    public AdvancedAccounting.Modules.Inventory.Models.Warehouse Warehouse
    {
        get;
        set;
    } = null!;

    public List<InvoiceItem> Items { get; set; } = [];

    public List<AdvancedAccounting.Modules.Financial.Models.GeneralLedgerEntry>
        GeneralLedgerEntries { get; set; } = [];

    public CustomerClubCard? CustomerClubCard { get; set; }

    public AppUser? CreatedByUser { get; set; }

    public AdvancedAccounting.Modules.Financial.Models.FiscalYear FiscalYear
    {
        get;
        set;
    } = null!;

    public List<AdvancedAccounting.Modules.Inventory.Models.InventoryMovement>
        InventoryMovements { get; set; } = [];
}
