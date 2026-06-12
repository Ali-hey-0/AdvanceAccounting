using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Repositories;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.Inventory.Models;
using Microsoft.EntityFrameworkCore;
using AdvancedAccounting.Modules.Core.Utils;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Inventory.Repositories;

public sealed class SqliteProductRepository(
    IDbContextFactory<AppDbContext> dbContextFactory,
    IAuditLogRepository auditLogRepository,
    INotificationService notificationService,
    IAuthenticationService authenticationService)
    : IProductRepository
{
    public async Task<Product?> GetByIdAsync(Guid id)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.Products
            .AsNoTracking()
            .Include(product => product.Barcodes)
            .Include(product => product.WarehouseStocks)
                .ThenInclude(stock => stock.Warehouse)
            .SingleOrDefaultAsync(product => product.Id == id);
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        return await dbContext.Products
            .AsNoTracking()
            .Include(product => product.Barcodes)
            .Include(product => product.WarehouseStocks)
                .ThenInclude(stock => stock.Warehouse)
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Sku)
            .ToListAsync();
    }

    public async Task AddAsync(Product product)
    {
        authenticationService.RequireManager();
        Validate(product);
        PrepareNewProductGraph(product);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        dbContext.Products.Add(product);
        var openingMovements = product.WarehouseStocks
            .Where(stock => stock.CurrentStock > 0d)
            .Select(stock => new InventoryMovement
            {
                ProductId = product.Id,
                Product = product,
                WarehouseId = stock.WarehouseId,
                MovementType = InventoryMovementType.AdjustmentIn,
                Quantity = stock.CurrentStock,
                UnitCost = product.PurchasePrice,
                OccurredAt = DateTime.UtcNow,
                ReferenceNumber = $"OPEN-{product.Sku}"
            })
            .ToList();
        dbContext.InventoryMovements.AddRange(openingMovements);
        auditLogRepository.AddToContext(
            dbContext,
            "CREATE_PRODUCT",
            nameof(Product),
            product.Id.ToString(),
            JsonSerializer.Serialize(new
            {
                NewValue = CreateAuditSnapshot(product)
            }));

        await dbContext.SaveChangesAsync();

        foreach (var stock in product.WarehouseStocks.Where(stock =>
                     stock.CurrentStock <= stock.ReorderPoint))
        {
            notificationService.PublishLowStock(
                product.Id,
                product.Name,
                stock.WarehouseId,
                stock.WarehouseId.ToString(),
                stock.CurrentStock,
                stock.ReorderPoint);
        }
    }

    public async Task UpdateAsync(Product product)
    {
        var manager = authenticationService.RequireManager();
        Validate(product);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var persistedProduct = await dbContext.Products
            .Include(item => item.WarehouseStocks)
            .SingleOrDefaultAsync(item => item.Id == product.Id)
            ?? throw new InvalidOperationException(
                "The product no longer exists.");

        await dbContext.ProductBarcodes
            .IgnoreQueryFilters()
            .Where(barcode => barcode.ProductId == product.Id)
            .LoadAsync();

        var oldValue = CreateAuditSnapshot(persistedProduct);
        var entry = dbContext.Entry(persistedProduct);
        entry.Property(item => item.UpdatedAt).OriginalValue =
            product.UpdatedAt;

        MapEditableValues(
            product,
            persistedProduct,
            manager.Role);
        SynchronizeBarcodes(
            dbContext,
            product,
            persistedProduct);

        auditLogRepository.AddToContext(
            dbContext,
            "UPDATE_PRODUCT",
            nameof(Product),
            persistedProduct.Id.ToString(),
            JsonSerializer.Serialize(new
            {
                OldValue = oldValue,
                NewValue = CreateAuditSnapshot(persistedProduct)
            }));

        await dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        authenticationService.RequireManager();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var product = await dbContext.Products
            .Include(item => item.Barcodes)
            .Include(item => item.WarehouseStocks)
            .SingleOrDefaultAsync(product => product.Id == id);

        if (product is null)
        {
            return;
        }

        var oldValue = CreateAuditSnapshot(product);
        product.IsDeleted = true;

        foreach (var barcode in product.Barcodes)
        {
            barcode.IsDeleted = true;
        }

        foreach (var stock in product.WarehouseStocks)
        {
            stock.IsDeleted = true;
        }

        auditLogRepository.AddToContext(
            dbContext,
            "DELETE_PRODUCT",
            nameof(Product),
            product.Id.ToString(),
            JsonSerializer.Serialize(new
            {
                OldValue = oldValue,
                SoftDeleted = true
            }));

        await dbContext.SaveChangesAsync();
    }

    public async Task<InventoryAnalytics> GetInventoryAnalyticsAsync()
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync();

        var inventoryItems = await dbContext.WarehouseStocks
            .AsNoTracking()
            .Where(stock => !stock.Product.IsDeleted)
            .Select(stock => new
            {
                stock.Product.PurchasePrice,
                stock.Product.RetailPrice,
                stock.CurrentStock
            })
            .ToListAsync();

        var totalInventoryValue = 0m;
        var totalPotentialValue = 0m;
        var potentialProfit = 0m;

        foreach (var item in inventoryItems)
        {
            var stock = Convert.ToDecimal(item.CurrentStock);

            totalInventoryValue += item.PurchasePrice * stock;
            totalPotentialValue += item.RetailPrice * stock;
            potentialProfit +=
                (item.RetailPrice - item.PurchasePrice) * stock;
        }

        return new InventoryAnalytics(
            totalInventoryValue,
            totalPotentialValue,
            potentialProfit);
    }

    public async Task<PagedResult<Product>> GetPagedAsync(
        string? searchQuery,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await GetPagedAsync(
            new InventoryFilterParams
            {
                SearchQuery = searchQuery
            },
            pageIndex,
            pageSize,
            cancellationToken);
    }

    public async Task<PagedResult<Product>> GetPagedAsync(
        InventoryFilterParams filters,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filters);

        if (pageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (pageSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        ValidateFilters(filters);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Products.AsNoTracking();

        if (filters.DateFrom.HasValue)
        {
            var dateFromUtc = ToUtcStart(filters.DateFrom.Value);
            query = filters.DateField == InventoryDateField.UpdatedAt
                ? query.Where(product =>
                    product.UpdatedAt >= dateFromUtc)
                : query.Where(product =>
                    product.CreatedAt >= dateFromUtc);
        }

        if (filters.DateTo.HasValue)
        {
            var dateToExclusiveUtc = ToUtcStart(
                filters.DateTo.Value.Date.AddDays(1));
            query = filters.DateField == InventoryDateField.UpdatedAt
                ? query.Where(product =>
                    product.UpdatedAt < dateToExclusiveUtc)
                : query.Where(product =>
                    product.CreatedAt < dateToExclusiveUtc);
        }

        if (filters.MinimumStock.HasValue)
        {
            var minimumStock = filters.MinimumStock.Value;
            query = query.Where(product =>
                (product.WarehouseStocks
                    .Select(stock => (double?)stock.CurrentStock)
                    .Sum() ?? 0d) >= minimumStock);
        }

        if (filters.MaximumStock.HasValue)
        {
            var maximumStock = filters.MaximumStock.Value;
            query = query.Where(product =>
                (product.WarehouseStocks
                    .Select(stock => (double?)stock.CurrentStock)
                    .Sum() ?? 0d) <= maximumStock);
        }

        query = filters.OperationalStatus switch
        {
            InventoryOperationalStatus.Active =>
                query.Where(product => product.IsActive),
            InventoryOperationalStatus.Inactive =>
                query.Where(product => !product.IsActive),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(filters.SearchQuery))
        {
            var candidates = await query
                .Include(product => product.Barcodes)
                .Include(product => product.WarehouseStocks)
                    .ThenInclude(stock => stock.Warehouse)
                .ToListAsync(cancellationToken);
            var rankedProducts = candidates
                .Select(product => new
                {
                    Product = product,
                    Score = FuzzySearch.Score(
                        filters.SearchQuery,
                        product.Name,
                        product.Sku,
                        product.Category,
                        product.Description,
                        string.Join(
                            ' ',
                            product.Barcodes.Select(
                                barcode => barcode.Value)))
                })
                .Where(result => result.Score > 0)
                .OrderByDescending(result => result.Score)
                .ThenBy(result => result.Product.Name)
                .Select(result => result.Product)
                .ToList();

            return PagedResult<Product>.Create(
                rankedProducts
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToList(),
                rankedProducts.Count,
                pageIndex,
                pageSize);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var products = await query
            .Include(product => product.Barcodes)
            .Include(product => product.WarehouseStocks)
                .ThenInclude(stock => stock.Warehouse)
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Sku)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return PagedResult<Product>.Create(
            products,
            totalCount,
            pageIndex,
            pageSize);
    }

    private static void ValidateFilters(
        InventoryFilterParams filters)
    {
        if (filters.DateFrom.HasValue &&
            filters.DateTo.HasValue &&
            filters.DateFrom.Value.Date >
            filters.DateTo.Value.Date)
        {
            throw new ArgumentException(
                "Start date cannot be after end date.",
                nameof(filters));
        }

        if (filters.MinimumStock is < 0d ||
            double.IsNaN(filters.MinimumStock ?? 0d) ||
            double.IsInfinity(filters.MinimumStock ?? 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(filters.MinimumStock));
        }

        if (filters.MaximumStock is < 0d ||
            double.IsNaN(filters.MaximumStock ?? 0d) ||
            double.IsInfinity(filters.MaximumStock ?? 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(filters.MaximumStock));
        }

        if (filters.MinimumStock.HasValue &&
            filters.MaximumStock.HasValue &&
            filters.MinimumStock.Value > filters.MaximumStock.Value)
        {
            throw new ArgumentException(
                "Minimum stock cannot be greater than maximum stock.",
                nameof(filters));
        }
    }

    private static DateTime ToUtcStart(DateTime value)
    {
        var localValue = DateTime.SpecifyKind(
            value.Date,
            DateTimeKind.Local);
        return localValue.ToUniversalTime();
    }

    private static void Validate(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (string.IsNullOrWhiteSpace(product.Name))
        {
            throw new ArgumentException(
                "Product name is required.",
                nameof(Product.Name));
        }

        if (string.IsNullOrWhiteSpace(product.Sku))
        {
            throw new ArgumentException(
                "Product SKU is required.",
                nameof(Product.Sku));
        }

        if (string.IsNullOrWhiteSpace(product.Unit))
        {
            throw new ArgumentException(
                "Product unit is required.",
                nameof(Product.Unit));
        }

        if (product.Category?.Length > 100)
        {
            throw new ArgumentException(
                "Product category cannot exceed 100 characters.",
                nameof(Product.Category));
        }

        if (product.ImagePath?.Length > 300)
        {
            throw new ArgumentException(
                "Product image path cannot exceed 300 characters.",
                nameof(Product.ImagePath));
        }

        if (product.PurchasePrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Product.PurchasePrice),
                "Purchase price cannot be negative.");
        }

        if (product.RetailPrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Product.RetailPrice),
                "Retail price cannot be negative.");
        }

        if (product.WholesalePrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Product.WholesalePrice),
                "Wholesale price cannot be negative.");
        }

        if (product.PartnerPrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Product.PartnerPrice),
                "Partner price cannot be negative.");
        }

        var duplicateBarcode = product.Barcodes
            .Where(barcode =>
                !barcode.IsDeleted &&
                !string.IsNullOrWhiteSpace(barcode.Value))
            .GroupBy(
                barcode => barcode.Value.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1)
            ?.Key;

        if (duplicateBarcode is not null)
        {
            throw new ArgumentException(
                $"Barcode '{duplicateBarcode}' appears more than once.",
                nameof(Product.Barcodes));
        }

        var duplicateWarehouseId = product.WarehouseStocks
            .Where(stock => !stock.IsDeleted)
            .GroupBy(stock => stock.WarehouseId)
            .FirstOrDefault(group => group.Count() > 1)
            ?.Key;

        if (duplicateWarehouseId.HasValue)
        {
            throw new ArgumentException(
                $"Warehouse {duplicateWarehouseId.Value} appears more than once.",
                nameof(Product.WarehouseStocks));
        }

        foreach (var stock in product.WarehouseStocks)
        {
            if (stock.ProductId == Guid.Empty)
            {
                stock.ProductId = product.Id;
            }

            if (stock.WarehouseId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Warehouse ID is required for initial stock.",
                    nameof(Product.WarehouseStocks));
            }

            if (double.IsNaN(stock.CurrentStock) ||
                double.IsInfinity(stock.CurrentStock) ||
                stock.CurrentStock < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(WarehouseStock.CurrentStock),
                    "Warehouse stock must be a non-negative finite number.");
            }

            if (double.IsNaN(stock.ReorderPoint) ||
                double.IsInfinity(stock.ReorderPoint) ||
                stock.ReorderPoint < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(WarehouseStock.ReorderPoint),
                    "Reorder point must be a non-negative finite number.");
            }
        }
    }

    private static void MapEditableValues(
        Product source,
        Product target,
        UserRole actorRole)
    {
        target.Name = source.Name.Trim();
        target.Sku = source.Sku.Trim();
        target.Description = string.IsNullOrWhiteSpace(source.Description)
            ? null
            : source.Description.Trim();
        target.Category = string.IsNullOrWhiteSpace(source.Category)
            ? string.Empty
            : source.Category.Trim();
        target.ImagePath = NormalizeImagePath(source.ImagePath);
        target.UpdatePrice(
            source.PurchasePrice,
            source.RetailPrice,
            source.WholesalePrice,
            source.PartnerPrice,
            actorRole);
        target.Unit = source.Unit.Trim();
        target.IsActive = source.IsActive;
    }

    private static void PrepareNewProductGraph(Product product)
    {
        product.Name = product.Name.Trim();
        product.Sku = product.Sku.Trim();
        product.Description = string.IsNullOrWhiteSpace(product.Description)
            ? null
            : product.Description.Trim();
        product.Category = string.IsNullOrWhiteSpace(product.Category)
            ? string.Empty
            : product.Category.Trim();
        product.ImagePath = NormalizeImagePath(product.ImagePath);
        product.Unit = product.Unit.Trim();
        product.Barcodes = product.Barcodes
            .Where(barcode =>
                !string.IsNullOrWhiteSpace(barcode.Value))
            .Select(barcode =>
            {
                barcode.ProductId = product.Id;
                barcode.Value = barcode.Value.Trim();
                return barcode;
            })
            .ToList();

        foreach (var stock in product.WarehouseStocks)
        {
            stock.ProductId = product.Id;
        }
    }

    private static object CreateAuditSnapshot(Product product)
    {
        return new
        {
            product.Id,
            product.Name,
            product.Sku,
            product.Description,
            product.Category,
            product.ImagePath,
            product.PurchasePrice,
            product.RetailPrice,
            product.WholesalePrice,
            product.PartnerPrice,
            TotalStock = product.TotalStock,
            WarehouseStocks = product.WarehouseStocks
                .Where(stock => !stock.IsDeleted)
                .Select(stock => new
                {
                    stock.WarehouseId,
                    stock.CurrentStock,
                    stock.ReorderPoint
                }),
            Barcodes = product.Barcodes
                .Where(barcode => !barcode.IsDeleted)
                .Select(barcode => barcode.Value),
            product.Unit,
            product.IsActive,
            product.IsDeleted,
            product.UpdatedAt
        };
    }

    private static string? NormalizeImagePath(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return null;
        }

        var normalized = imagePath
            .Trim()
            .Replace('\\', '/');

        if (normalized.Contains(
                "..",
                StringComparison.Ordinal) ||
            Uri.TryCreate(
                normalized,
                UriKind.Absolute,
                out _))
        {
            throw new ArgumentException(
                "Product image path must reference a local application asset.",
                nameof(imagePath));
        }

        if (!normalized.StartsWith('/'))
        {
            normalized = $"/{normalized.TrimStart('/')}";
        }

        if (!normalized.StartsWith(
                "/images/",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Product image path must be located under /images/.",
                nameof(imagePath));
        }

        return normalized;
    }

    private static void SynchronizeBarcodes(
        AppDbContext dbContext,
        Product source,
        Product target)
    {
        var requestedValues = source.Barcodes
            .Where(barcode =>
                !string.IsNullOrWhiteSpace(barcode.Value))
            .Select(barcode => barcode.Value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var existingBarcode in target.Barcodes)
        {
            if (requestedValues.Contains(existingBarcode.Value))
            {
                existingBarcode.IsDeleted = false;
                existingBarcode.Value = existingBarcode.Value.Trim();
            }
            else
            {
                existingBarcode.IsDeleted = true;
            }
        }

        var existingValues = target.Barcodes
            .Where(barcode => !barcode.IsDeleted)
            .Select(barcode => barcode.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var requestedValue in requestedValues)
        {
            if (existingValues.Contains(requestedValue))
            {
                continue;
            }

            dbContext.ProductBarcodes.Add(new ProductBarcode
            {
                ProductId = target.Id,
                Value = requestedValue
            });
        }
    }
}
