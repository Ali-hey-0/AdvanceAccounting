using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Core.Models;

public sealed class AttendanceLog : SyncEntity
{
    public Guid UserId { get; set; }

    public DateTime LoginTime { get; set; }

    public DateTime? LogoutTime { get; set; }

    public double TotalWorkingHours { get; set; }

    public DateOnly DateStamp { get; set; }

    public AppUser User { get; set; } = null!;
}
