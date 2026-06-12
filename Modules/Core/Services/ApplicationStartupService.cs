namespace AdvancedAccounting.Modules.Core.Services;

public sealed class ApplicationStartupService(
    DatabaseInitializationService databaseInitializationService,
    ILicenseValidator licenseValidator,
    FirstRunState firstRunState,
    StartupState startupState)
{
    private readonly object _syncRoot = new();
    private Task? _initializationTask;

    public Task StartAsync(
        CancellationToken cancellationToken = default)
    {
        lock (_syncRoot)
        {
            _initializationTask ??=
                InitializeInBackgroundAsync(cancellationToken);

            return _initializationTask;
        }
    }

    private async Task InitializeInBackgroundAsync(
        CancellationToken cancellationToken)
    {
        startupState.MarkInitializing();

        try
        {
            await Task.Run(
                    async () =>
                    {
                        await databaseInitializationService
                            .InitializeAsync(cancellationToken)
                            .ConfigureAwait(false);
                        var licenseTask =
                            licenseValidator.InitializeAsync(
                                cancellationToken);
                        await firstRunState
                            .InitializeAsync(cancellationToken)
                            .ConfigureAwait(false);
                        await licenseTask.ConfigureAwait(false);
                    },
                    cancellationToken)
                .ConfigureAwait(false);

            startupState.MarkReady();
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            startupState.RecordDatabaseFailure(
                new InvalidOperationException(
                    "Database initialization was cancelled."));
        }
        catch (Exception exception)
        {
            var logPath = TryWriteDiagnosticLog(exception);
            startupState.RecordDatabaseFailure(exception, logPath);
        }
    }

    private static string? TryWriteDiagnosticLog(Exception exception)
    {
        System.Diagnostics.Debug.WriteLine(
            $"Database initialization error: {exception}");

        try
        {
            var logPath = Path.Combine(
                FileSystem.AppDataDirectory,
                "app-error.log");
            File.AppendAllText(
                logPath,
                $"[{DateTime.UtcNow:O}] " +
                $"Database initialization error:{Environment.NewLine}" +
                $"{exception}{Environment.NewLine}{Environment.NewLine}");

            return logPath;
        }
        catch (Exception logException)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Startup log write failed: {logException}");
            return null;
        }
    }
}
