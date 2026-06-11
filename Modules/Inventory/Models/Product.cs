using System.ComponentModel.DataAnnotations.Schema;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class Product : SyncEntity
{
    public string Name { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal RetailPrice { get; set; }

    public decimal WholesalePrice { get; set; }

    public decimal PartnerPrice { get; set; }

    public string Unit { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public List<ProductBarcode> Barcodes { get; set; } = [];

    public List<WarehouseStock> WarehouseStocks { get; set; } = [];

    [NotMapped]
    public double TotalStock => WarehouseStocks
        .Where(stock => !stock.IsDeleted)
        .Sum(stock => stock.CurrentStock);
}
