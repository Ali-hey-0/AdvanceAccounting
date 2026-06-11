using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Repositories;
using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.Inventory.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Inventory.Repositories;

public sealed class SqliteWarehouseRepository(
    IDbContextFactory<AppDbContext> dbContextFactory,
    IAuditLogRepository auditLogRepository,
    INotificationService notificationService,
    IAuthenticationService authenticationService)
    : IWarehouseRepository
{
    public async Task<IEnumerable<Warehouse>> GetAllAsync()
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.Warehouses
            .AsNoTracking()
            .OrderBy(warehouse => warehouse.Name)
            .ThenBy(warehouse => warehouse.Code)
            .ToListAsync();
    }

    public async Task<IEnumerable<WarehouseStock>> GetStocksAsync(
        Guid warehouseId)
    {
        if (warehouseId == Guid.Empty)
        {
            return [];
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.WarehouseStocks
            .AsNoTracking()
            .Include(stock => stock.Product)
            .Where(stock => stock.WarehouseId == warehouseId)
            .OrderBy(stock => stock.Product.Name)
            .ThenBy(stock => stock.Product.Sku)
            .ToListAsync();
    }

    public async Task<double> GetAvailableStockAsync(
        Guid productId,
        Guid warehouseId)
    {
        if (productId == Guid.Empty ||
            warehouseId == Guid.Empty)
        {
            return 0d;
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.WarehouseStocks
            .AsNoTracking()
            .Where(stock =>
                stock.ProductId == productId &&
                stock.WarehouseId == warehouseId)
            .Select(stock => stock.CurrentStock)
            .SingleOrDefaultAsync();
    }

    public async Task TransferStockAsync(
        Guid productId,
        Guid fromWarehouseId,
        Guid toWarehouseId,
        double quantity)
    {
        authenticationService.RequireManager();
        ValidateTransfer(
            productId,
            fromWarehouseId,
            toWarehouseId,
            quantity);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        LowStockSnapshot? lowStockAlert = null;

        try
        {
            var product = await dbContext.Products
                .SingleOrDefaultAsync(item => item.Id == productId)
                ?? throw new InvalidOperationException(
                    "The selected product does not exist.");

            var warehouseIds = new[]
            {
                fromWarehouseId,
                toWarehouseId
            };
            var warehouses = await dbContext.Warehouses
                .Where(warehouse =>
                    warehouseIds.Contains(warehouse.Id))
                .ToDictionaryAsync(warehouse => warehouse.Id);

            if (warehouses.Count != 2)
            {
                throw new InvalidOperationException(
                    "The source or destination warehouse does not exist.");
            }

            var stockRows = await dbContext.WarehouseStocks
                .IgnoreQueryFilters()
                .Where(stock =>
                    stock.ProductId == productId &&
                    warehouseIds.Contains(stock.WarehouseId))
                .ToDictionaryAsync(stock => stock.WarehouseId);

            if (!stockRows.TryGetValue(
                    fromWarehouseId,
                    out var sourceStock) ||
                sourceStock.IsDeleted ||
                double.IsNaN(sourceStock.CurrentStock) ||
                double.IsInfinity(sourceStock.CurrentStock) ||
                sourceStock.CurrentStock < quantity)
            {
                throw new InvalidOperationException(
                    "The source warehouse does not have enough stock.");
            }

            if (!stockRows.TryGetValue(
                    toWarehouseId,
                    out var destinationStock))
            {
                destinationStock = new WarehouseStock
                {
                    ProductId = productId,
                    WarehouseId = toWarehouseId,
                    CurrentStock = 0d
                };
                dbContext.WarehouseStocks.Add(destinationStock);
            }
            else if (destinationStock.IsDeleted)
            {
                destinationStock.IsDeleted = false;
                destinationStock.CurrentStock = 0d;
            }

            if (double.IsNaN(destinationStock.CurrentStock) ||
                double.IsInfinity(destinationStock.CurrentStock))
            {
                throw new InvalidOperationException(
                    "The destination warehouse stock is invalid.");
            }

            sourceStock.CurrentStock -= quantity;
            destinationStock.CurrentStock += quantity;
            var utcNow = DateTime.UtcNow;
            var referenceNumber =
                $"TRF-{utcNow:yyyyMMddHHmmssfff}";

            dbContext.InventoryMovements.AddRange(
                new InventoryMovement
                {
                    ProductId = productId,
                    Product = product,
                    WarehouseId = fromWarehouseId,
                    MovementType = InventoryMovementType.TransferOut,
                    Quantity = quantity,
                    UnitCost = product.PurchasePrice,
                    OccurredAt = utcNow,
                    ReferenceNumber = referenceNumber
                },
                new InventoryMovement
                {
                    ProductId = productId,
                    Product = product,
                    WarehouseId = toWarehouseId,
                    MovementType = InventoryMovementType.TransferIn,
                    Quantity = quantity,
                    UnitCost = product.PurchasePrice,
                    OccurredAt = utcNow,
                    ReferenceNumber = referenceNumber
                });

            if (sourceStock.CurrentStock <= sourceStock.ReorderPoint)
            {
                lowStockAlert = new LowStockSnapshot(
                    product.Id,
                    product.Name,
                    sourceStock.WarehouseId,
                    warehouses[fromWarehouseId].Name,
                    sourceStock.CurrentStock,
                    sourceStock.ReorderPoint);
            }

            auditLogRepository.AddToContext(
                dbContext,
                "TRANSFER_STOCK",
                nameof(WarehouseStock),
                productId.ToString(),
                JsonSerializer.Serialize(new
                {
                    ProductId = productId,
                    FromWarehouseId = fromWarehouseId,
                    FromWarehouse = warehouses[fromWarehouseId].Name,
                    ToWarehouseId = toWarehouseId,
                    ToWarehouse = warehouses[toWarehouseId].Name,
                    Quantity = quantity,
                    SourceBalance = sourceStock.CurrentStock,
                    DestinationBalance =
                        destinationStock.CurrentStock
                }));

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        if (lowStockAlert is not null)
        {
            notificationService.PublishLowStock(
                lowStockAlert.ProductId,
                lowStockAlert.ProductName,
                lowStockAlert.WarehouseId,
                lowStockAlert.WarehouseName,
                lowStockAlert.CurrentStock,
                lowStockAlert.ReorderPoint);
        }
    }

    private static void ValidateTransfer(
        Guid productId,
        Guid fromWarehouseId,
        Guid toWarehouseId,
        double quantity)
    {
        if (productId == Guid.Empty)
        {
            throw new ArgumentException(
                "Product ID is required.",
                nameof(productId));
        }

        if (fromWarehouseId == Guid.Empty)
        {
            throw new ArgumentException(
                "Source warehouse ID is required.",
                nameof(fromWarehouseId));
        }

        if (toWarehouseId == Guid.Empty)
        {
            throw new ArgumentException(
                "Destination warehouse ID is required.",
                nameof(toWarehouseId));
        }

        if (fromWarehouseId == toWarehouseId)
        {
            throw new ArgumentException(
                "Source and destination warehouses must be different.",
                nameof(toWarehouseId));
        }

        if (double.IsNaN(quantity) ||
            double.IsInfinity(quantity) ||
            quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Transfer quantity must be a positive finite number.");
        }
    }

    private sealed record LowStockSnapshot(
        Guid ProductId,
        string ProductName,
        Guid WarehouseId,
        string WarehouseName,
        double CurrentStock,
        double ReorderPoint);
}
