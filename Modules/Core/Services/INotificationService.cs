using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public interface INotificationService
{
    event Action<SystemNotification>? NotificationPublished;

    IReadOnlyList<SystemNotification> GetRecent(int count = 50);

    void Publish(SystemNotification notification);

    void PublishLowStock(
        Guid productId,
        string productName,
        Guid warehouseId,
        string warehouseName,
        double currentStock,
        double reorderPoint);
}
