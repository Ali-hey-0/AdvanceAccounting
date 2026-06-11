using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class PurchaseInvoiceItem : SyncEntity
{
    public Guid PurchaseInvoiceId { get; set; }

    public Guid ProductId { get; set; }

    public double Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public decimal LineDiscount { get; set; }

    public decimal LineTax { get; set; }

    public decimal TotalLineAmount { get; set; }

    public decimal? RetailPriceAfterPurchase { get; set; }

    public PurchaseInvoice PurchaseInvoice { get; set; } = null!;

    public Product Product { get; set; } = null!;
}
