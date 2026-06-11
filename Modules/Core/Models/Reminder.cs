using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Core.Models;

public sealed class Reminder : SyncEntity
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime TargetDate { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int IntervalDays { get; set; }

    public int RepeatCount { get; set; }

    public int RemainingRepeats { get; set; }

    public Guid? SeriesId { get; set; }
}
