namespace AdvancedAccounting.Modules.Core.Services;

public interface IBackupService
{
    string DatabasePath { get; }

    string GetDefaultBackupPath();

    string GetPreRenewalBackupPath();

    Task<string> ExportBackupAsync(
        string targetPath,
        CancellationToken cancellationToken = default);

    Task RestoreBackupAsync(
        string sourcePath,
        CancellationToken cancellationToken = default);
}
