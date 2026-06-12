using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Inventory.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id);

    Task<IEnumerable<Product>> GetAllAsync();

    Task AddAsync(Product product);

    Task UpdateAsync(Product product);

    Task DeleteAsync(Guid id);

    Task<InventoryAnalytics> GetInventoryAnalyticsAsync();

    Task<PagedResult<Product>> GetPagedAsync(
        string? searchQuery,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Product>> GetPagedAsync(
        InventoryFilterParams filters,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
