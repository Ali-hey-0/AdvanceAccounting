namespace AdvancedAccounting.Modules.Core.Services;

public interface IBackupService
{
    string DatabasePath { get; }

    string GetDefaultBackupPath();

    string ExportBackup(string targetPath);

    void RestoreBackup(string sourcePath);
}
