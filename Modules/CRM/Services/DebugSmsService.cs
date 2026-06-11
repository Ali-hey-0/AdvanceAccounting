using System.Diagnostics;

namespace AdvancedAccounting.Modules.CRM.Services;

public sealed class DebugSmsService : ISmsService
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public string ApiKey { get; set; } = string.Empty;

    public async Task SendTransactionalSmsAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new ArgumentException(
                "Phone number is required.",
                nameof(phoneNumber));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException(
                "SMS message is required.",
                nameof(message));
        }

        var logLine =
            $"{DateTime.UtcNow:O}\t{phoneNumber.Trim()}\t{message.Trim()}" +
            Environment.NewLine;
        var logPath = Path.Combine(
            FileSystem.AppDataDirectory,
            "transactional-sms-debug.log");

        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            await File.AppendAllTextAsync(
                logPath,
                logLine,
                cancellationToken);
            Debug.WriteLine($"SMS DEBUG: {logLine.TrimEnd()}");
        }
        finally
        {
            _writeLock.Release();
        }
    }
}
