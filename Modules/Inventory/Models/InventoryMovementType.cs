namespace AdvancedAccounting.Modules.Inventory.Models;

public enum InventoryMovementType
{
    Purchase = 0,
    Sale = 1,
    TransferIn = 2,
    TransferOut = 3,
    AdjustmentIn = 4,
    AdjustmentOut = 5,
    SaleVoid = 6
}
