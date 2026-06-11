using AdvancedAccounting.Modules.Inventory.Models;

namespace AdvancedAccounting.Modules.Inventory.Repositories;

public interface IWarehouseRepository
{
    Task<IEnumerable<Warehouse>> GetAllAsync();

    Task<IEnumerable<WarehouseStock>> GetStocksAsync(
        Guid warehouseId);

    Task<double> GetAvailableStockAsync(
        Guid productId,
        Guid warehouseId);

    Task TransferStockAsync(
        Guid productId,
        Guid fromWarehouseId,
        Guid toWarehouseId,
        double quantity);
}
