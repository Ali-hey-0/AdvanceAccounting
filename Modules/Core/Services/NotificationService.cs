using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class NotificationService : INotificationService
{
    private const int Capacity = 200;
    private readonly object _syncRoot = new();
    private readonly LinkedList<SystemNotification> _notifications = [];

    public event Action<SystemNotification>? NotificationPublished;

    public IReadOnlyList<SystemNotification> GetRecent(int count = 50)
    {
        if (count <= 0)
        {
            return [];
        }

        lock (_syncRoot)
        {
            return _notifications
                .Take(Math.Min(count, Capacity))
                .ToList();
        }
    }

    public void Publish(SystemNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        lock (_syncRoot)
        {
            _notifications.AddFirst(notification);

            while (_notifications.Count > Capacity)
            {
                _notifications.RemoveLast();
            }
        }

        NotificationPublished?.Invoke(notification);
    }

    public void PublishLowStock(
        Guid productId,
        string productName,
        Guid warehouseId,
        string warehouseName,
        double currentStock,
        double reorderPoint)
    {
        Publish(new SystemNotification(
            Guid.NewGuid(),
            $"LOW_STOCK:{warehouseId:N}:{productId:N}",
            "LowStockAlert",
            "LowStockNotificationMessage",
            new Dictionary<string, string>
            {
                ["ProductId"] = productId.ToString(),
                ["ProductName"] = productName,
                ["WarehouseId"] = warehouseId.ToString(),
                ["WarehouseName"] = warehouseName,
                ["CurrentStock"] = currentStock.ToString(
                    "0.####",
                    System.Globalization.CultureInfo.InvariantCulture),
                ["ReorderPoint"] = reorderPoint.ToString(
                    "0.####",
                    System.Globalization.CultureInfo.InvariantCulture)
            },
            NotificationSeverity.Warning,
            DateTime.UtcNow));
    }
}
