namespace AdvancedAccounting.Modules.Core.Services;

public sealed class StartupState
{
    private readonly object _syncRoot = new();
    private StartupStatus _status = StartupStatus.Initializing;
    private string _userMessage = string.Empty;
    private string? _diagnosticLogPath;

    public event Action? StateChanged;

    public bool IsInitializing
    {
        get
        {
            lock (_syncRoot)
            {
                return _status == StartupStatus.Initializing;
            }
        }
    }

    public bool IsReady
    {
        get
        {
            lock (_syncRoot)
            {
                return _status == StartupStatus.Ready;
            }
        }
    }

    public bool HasDatabaseError
    {
        get
        {
            lock (_syncRoot)
            {
                return _status == StartupStatus.Failed;
            }
        }
    }

    public string UserMessage
    {
        get
        {
            lock (_syncRoot)
            {
                return _userMessage;
            }
        }
    }

    public string? DiagnosticLogPath
    {
        get
        {
            lock (_syncRoot)
            {
                return _diagnosticLogPath;
            }
        }
    }

    public void MarkInitializing()
    {
        Update(
            StartupStatus.Initializing,
            string.Empty,
            null);
    }

    public void MarkReady()
    {
        Update(
            StartupStatus.Ready,
            string.Empty,
            null);
    }

    public void RecordDatabaseFailure(
        Exception exception,
        string? diagnosticLogPath = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        Update(
            StartupStatus.Failed,
            "The local database could not be initialized. " +
            "The application opened in recovery mode and no data was changed.",
            diagnosticLogPath);
    }

    private void Update(
        StartupStatus status,
        string userMessage,
        string? diagnosticLogPath)
    {
        var changed = false;

        lock (_syncRoot)
        {
            if (_status != status ||
                !string.Equals(
                    _userMessage,
                    userMessage,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    _diagnosticLogPath,
                    diagnosticLogPath,
                    StringComparison.Ordinal))
            {
                _status = status;
                _userMessage = userMessage;
                _diagnosticLogPath = diagnosticLogPath;
                changed = true;
            }
        }

        if (changed)
        {
            StateChanged?.Invoke();
        }
    }

    private enum StartupStatus
    {
        Initializing = 1,
        Ready = 2,
        Failed = 3
    }
}
