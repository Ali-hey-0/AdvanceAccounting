using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public interface IReminderService
{
    Task<Reminder> CreateAsync(
        Reminder reminder,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reminder>> GetDueAsync(
        DateTime throughDate,
        CancellationToken cancellationToken = default);

    Task<Reminder?> CompleteAsync(
        Guid reminderId,
        CancellationToken cancellationToken = default);
}
