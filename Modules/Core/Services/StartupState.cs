namespace AdvancedAccounting.Modules.Core.Services;

public sealed class StartupState
{
    public bool HasDatabaseError { get; private set; }

    public string UserMessage { get; private set; } = string.Empty;

    public string? DiagnosticLogPath { get; private set; }

    public void RecordDatabaseFailure(
        Exception exception,
        string? diagnosticLogPath)
    {
        ArgumentNullException.ThrowIfNull(exception);

        HasDatabaseError = true;
        UserMessage =
            "The local database could not be initialized. " +
            "The application opened in recovery mode and no data was changed.";
        DiagnosticLogPath = diagnosticLogPath;
    }
}
