using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Sales.Models;

public sealed class InvoiceItem : SyncEntity
{
    public Guid InvoiceId { get; set; }

    public Guid ProductId { get; set; }

    public double Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal PurchasePriceAtSale { get; set; }

    public decimal LineDiscount { get; set; }

    public decimal LineTax { get; set; }

    public decimal TotalLineAmount { get; set; }

    public Invoice Invoice { get; set; } = null!;

    public Product Product { get; set; } = null!;
}
