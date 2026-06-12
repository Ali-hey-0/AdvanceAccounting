using System.ComponentModel.DataAnnotations.Schema;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Inventory.Models;

public sealed class Product : SyncEntity
{
    public string Name { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Category { get; set; } = string.Empty;

    public string? ImagePath { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal RetailPrice { get; set; }

    public decimal WholesalePrice { get; set; }

    public decimal PartnerPrice { get; set; }

    public string Unit { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public List<ProductBarcode> Barcodes { get; set; } = [];

    public List<WarehouseStock> WarehouseStocks { get; set; } = [];

    public void UpdatePrice(
        decimal purchasePrice,
        decimal retailPrice,
        decimal wholesalePrice,
        decimal partnerPrice,
        UserRole actorRole)
    {
        if (actorRole is not
            (UserRole.SalesManager or UserRole.Administrator))
        {
            throw new UnauthorizedAccessException(
                "Only a manager can update product prices.");
        }

        if (purchasePrice < 0 ||
            retailPrice < 0 ||
            wholesalePrice < 0 ||
            partnerPrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(purchasePrice),
                "Product prices cannot be negative.");
        }

        PurchasePrice = purchasePrice;
        RetailPrice = retailPrice;
        WholesalePrice = wholesalePrice;
        PartnerPrice = partnerPrice;
    }

    public void UpdatePrices(
        decimal purchasePrice,
        decimal retailPrice,
        decimal wholesalePrice,
        decimal partnerPrice,
        UserRole actorRole)
    {
        UpdatePrice(
            purchasePrice,
            retailPrice,
            wholesalePrice,
            partnerPrice,
            actorRole);
    }

    [NotMapped]
    public double TotalStock => WarehouseStocks
        .Where(stock => !stock.IsDeleted)
        .Sum(stock => stock.CurrentStock);
}
