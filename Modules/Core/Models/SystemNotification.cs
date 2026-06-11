namespace AdvancedAccounting.Modules.Core.Models;

public enum NotificationSeverity
{
    Information = 0,
    Warning = 1,
    Error = 2
}

public sealed record SystemNotification(
    Guid Id,
    string Code,
    string TitleKey,
    string MessageKey,
    IReadOnlyDictionary<string, string> Arguments,
    NotificationSeverity Severity,
    DateTime CreatedAtUtc);
