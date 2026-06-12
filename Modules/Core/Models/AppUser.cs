using AdvancedAccounting.Modules.Sales.Models;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Core.Models;

public sealed class AppUser : SyncEntity
{
    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Salesperson;

    public bool IsActive { get; set; } = true;

    public List<AttendanceLog> AttendanceLogs { get; set; } = [];

    public List<Invoice> CreatedInvoices { get; set; } = [];
}
