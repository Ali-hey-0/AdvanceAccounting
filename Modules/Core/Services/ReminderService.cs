using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class ReminderService(
    IDbContextFactory<AppDbContext> dbContextFactory,
    INotificationService notificationService)
    : IReminderService
{
    public async Task<Reminder> CreateAsync(
        Reminder reminder,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        Validate(reminder);

        reminder.Title = reminder.Title.Trim();
        reminder.Description = string.IsNullOrWhiteSpace(reminder.Description)
            ? null
            : reminder.Description.Trim();
        reminder.TargetDate = ToUtc(reminder.TargetDate);
        reminder.IsCompleted = false;
        reminder.CompletedAt = null;

        if (reminder.RepeatCount > 0 &&
            reminder.RemainingRepeats == 0)
        {
            reminder.RemainingRepeats = reminder.RepeatCount;
        }

        reminder.SeriesId ??= reminder.Id == Guid.Empty
            ? Guid.NewGuid()
            : reminder.Id;

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        dbContext.Reminders.Add(reminder);
        await dbContext.SaveChangesAsync(cancellationToken);
        return reminder;
    }

    public async Task<IReadOnlyList<Reminder>> GetDueAsync(
        DateTime throughDate,
        CancellationToken cancellationToken = default)
    {
        var throughUtc = ToUtc(throughDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.Reminders
            .AsNoTracking()
            .Where(reminder =>
                !reminder.IsCompleted &&
                reminder.TargetDate <= throughUtc)
            .OrderBy(reminder => reminder.TargetDate)
            .ThenBy(reminder => reminder.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task<Reminder?> CompleteAsync(
        Guid reminderId,
        CancellationToken cancellationToken = default)
    {
        if (reminderId == Guid.Empty)
        {
            throw new ArgumentException(
                "Reminder ID is required.",
                nameof(reminderId));
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        Reminder? nextReminder = null;

        try
        {
            var reminder = await dbContext.Reminders
                .SingleOrDefaultAsync(
                    item => item.Id == reminderId,
                    cancellationToken);

            if (reminder is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            if (reminder.IsCompleted)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            reminder.IsCompleted = true;
            reminder.CompletedAt = DateTime.UtcNow;

            if (reminder.RemainingRepeats > 0)
            {
                nextReminder = new Reminder
                {
                    Title = reminder.Title,
                    Description = reminder.Description,
                    TargetDate = reminder.TargetDate.AddDays(
                        reminder.IntervalDays),
                    IntervalDays = reminder.IntervalDays,
                    RepeatCount = reminder.RepeatCount,
                    RemainingRepeats = reminder.RemainingRepeats - 1,
                    SeriesId = reminder.SeriesId ?? reminder.Id
                };
                dbContext.Reminders.Add(nextReminder);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        if (nextReminder is not null)
        {
            notificationService.Publish(new SystemNotification(
                Guid.NewGuid(),
                $"REMINDER_SCHEDULED:{nextReminder.Id:N}",
                "ReminderScheduled",
                "ReminderScheduledMessage",
                new Dictionary<string, string>
                {
                    ["Title"] = nextReminder.Title,
                    ["TargetDate"] = nextReminder.TargetDate.ToString("O")
                },
                NotificationSeverity.Information,
                DateTime.UtcNow));
        }

        return nextReminder;
    }

    private static void Validate(Reminder reminder)
    {
        if (string.IsNullOrWhiteSpace(reminder.Title))
        {
            throw new ArgumentException(
                "Reminder title is required.",
                nameof(Reminder.Title));
        }

        if (reminder.TargetDate == default)
        {
            throw new ArgumentException(
                "Reminder target date is required.",
                nameof(Reminder.TargetDate));
        }

        if (reminder.RepeatCount < 0 ||
            reminder.RemainingRepeats < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reminder),
                "Reminder repeat values cannot be negative.");
        }

        if (reminder.RemainingRepeats > reminder.RepeatCount)
        {
            throw new ArgumentException(
                "Remaining repeats cannot exceed repeat count.",
                nameof(reminder));
        }

        if (reminder.RemainingRepeats > 0 &&
            reminder.IntervalDays <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Reminder.IntervalDays),
                "Recurring reminders require a positive interval.");
        }
    }

    private static DateTime ToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(
                value,
                DateTimeKind.Local).ToUniversalTime()
        };
    }
}
