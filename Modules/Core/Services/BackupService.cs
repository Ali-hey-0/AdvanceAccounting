using AdvancedAccounting.Modules.Core.Repositories;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class BackupService(
    IAuditLogRepository auditLogRepository)
    : IBackupService
{
    private const string BackupExtension = ".db3";
    private readonly SemaphoreSlim _operationLock = new(1, 1);

    public string DatabasePath => LocalDatabasePaths.DatabasePath;

    public string GetDefaultBackupPath()
    {
        var backupDirectory = GetDefaultBackupDirectory();
        var timestamp = DateTime.Now.ToString(
            "yyyyMMdd-HHmmss",
            System.Globalization.CultureInfo.InvariantCulture);
        var fileName =
            $"AdvancedAccounting-{timestamp}{BackupExtension}";

        return Path.Combine(backupDirectory, fileName);
    }

    public string ExportBackup(string targetPath)
    {
        var normalizedTargetPath = NormalizeTargetPath(targetPath);

        _operationLock.Wait();

        try
        {
            if (!File.Exists(DatabasePath))
            {
                throw new FileNotFoundException(
                    "The active accounting database does not exist.",
                    DatabasePath);
            }

            if (PathsEqual(DatabasePath, normalizedTargetPath))
            {
                throw new InvalidOperationException(
                    "The backup path cannot be the active database path.");
            }

            var targetDirectory = Path.GetDirectoryName(
                normalizedTargetPath);

            if (string.IsNullOrWhiteSpace(targetDirectory))
            {
                throw new ArgumentException(
                    "A valid backup directory is required.",
                    nameof(targetPath));
            }

            Directory.CreateDirectory(targetDirectory);

            var stagingPath = Path.Combine(
                targetDirectory,
                $".{Path.GetFileName(normalizedTargetPath)}." +
                $"{Guid.NewGuid():N}.tmp");

            try
            {
                CreateConsistentBackup(stagingPath);
                File.Move(
                    stagingPath,
                    normalizedTargetPath,
                    overwrite: true);
            }
            finally
            {
                TryDelete(stagingPath);
            }

            return normalizedTargetPath;
        }
        finally
        {
            _operationLock.Release();
        }
    }

    public void RestoreBackup(string sourcePath)
    {
        var normalizedSourcePath = NormalizeSourcePath(sourcePath);

        _operationLock.Wait();

        try
        {
            if (PathsEqual(normalizedSourcePath, DatabasePath))
            {
                throw new InvalidOperationException(
                    "The selected backup is already the active database.");
            }

            ValidateDatabase(normalizedSourcePath);

            Directory.CreateDirectory(FileSystem.AppDataDirectory);

            var stagingPath = Path.Combine(
                FileSystem.AppDataDirectory,
                $".restore-{Guid.NewGuid():N}{BackupExtension}");
            var rollbackPath = Path.Combine(
                FileSystem.AppDataDirectory,
                $".rollback-{Guid.NewGuid():N}{BackupExtension}");
            var activeDatabaseMoved = false;
            var replacementInstalled = false;
            var cleanupRollback = true;

            try
            {
                File.Copy(
                    normalizedSourcePath,
                    stagingPath,
                    overwrite: true);
                ValidateDatabase(stagingPath);

                PrepareActiveDatabaseForReplacement();
                SqliteConnection.ClearAllPools();
                DeleteDatabaseSidecars(DatabasePath);

                if (File.Exists(DatabasePath))
                {
                    File.Move(
                        DatabasePath,
                        rollbackPath,
                        overwrite: true);
                    activeDatabaseMoved = true;
                }

                File.Move(
                    stagingPath,
                    DatabasePath,
                    overwrite: true);
                replacementInstalled = true;
                ValidateDatabase(DatabasePath);

                auditLogRepository.AppendAsync(
                    "RESTORE_BACKUP",
                    "Database",
                    LocalDatabasePaths.DatabaseFileName,
                    JsonSerializer.Serialize(new
                    {
                        SourceFile = Path.GetFileName(
                            normalizedSourcePath),
                        RestoredAtUtc = DateTime.UtcNow
                    })).GetAwaiter().GetResult();

                DeleteIfExists(rollbackPath);
            }
            catch (Exception restoreException)
            {
                SqliteConnection.ClearAllPools();
                DeleteDatabaseSidecars(DatabasePath);

                if (activeDatabaseMoved &&
                    File.Exists(rollbackPath))
                {
                    try
                    {
                        DeleteIfExists(DatabasePath);
                        File.Move(
                            rollbackPath,
                            DatabasePath,
                            overwrite: true);
                    }
                    catch (Exception rollbackException)
                    {
                        cleanupRollback = false;

                        throw new AggregateException(
                            "Restore failed and automatic rollback also " +
                            $"failed. Recovery file: {rollbackPath}",
                            restoreException,
                            rollbackException);
                    }
                }
                else if (replacementInstalled)
                {
                    DeleteIfExists(DatabasePath);
                }

                throw;
            }
            finally
            {
                TryDelete(stagingPath);

                if (cleanupRollback)
                {
                    TryDelete(rollbackPath);
                }

                SqliteConnection.ClearAllPools();
            }
        }
        finally
        {
            _operationLock.Release();
        }
    }

    private void CreateConsistentBackup(string targetPath)
    {
        DeleteIfExists(targetPath);

        var sourceConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString();

        var targetConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = targetPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString();

        using var sourceConnection =
            new SqliteConnection(sourceConnectionString);
        using var targetConnection =
            new SqliteConnection(targetConnectionString);

        sourceConnection.Open();
        targetConnection.Open();
        sourceConnection.BackupDatabase(targetConnection);
    }

    private void PrepareActiveDatabaseForReplacement()
    {
        if (!File.Exists(DatabasePath))
        {
            return;
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";

        using var reader = command.ExecuteReader();

        if (reader.Read() &&
            reader.GetInt32(0) != 0)
        {
            throw new InvalidOperationException(
                "The database is busy. Finish the current data operation " +
                "before restoring a backup.");
        }
    }

    private static void ValidateDatabase(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException(
                "The selected backup file does not exist.",
                databasePath);
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";

        var result = command.ExecuteScalar()?.ToString();

        if (!string.Equals(
                result,
                "ok",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"The selected database backup failed integrity validation: " +
                $"{result ?? "unknown error"}.");
        }

        using var schemaCommand = connection.CreateCommand();
        schemaCommand.CommandText =
            """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table'
              AND name IN (
                  'Products',
                  'Invoices',
                  'InvoiceItems',
                  'AuditLogs',
                  '__EFMigrationsHistory');
            """;

        var tableCount = Convert.ToInt32(
            schemaCommand.ExecuteScalar());

        if (tableCount != 5)
        {
            throw new InvalidDataException(
                "The selected SQLite file is not a compatible " +
                "AdvancedAccounting backup.");
        }
    }

    private static string NormalizeTargetPath(string targetPath)
    {
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            throw new ArgumentException(
                "A backup target path is required.",
                nameof(targetPath));
        }

        var fullPath = Path.GetFullPath(targetPath.Trim());

        return string.IsNullOrWhiteSpace(Path.GetExtension(fullPath))
            ? fullPath + BackupExtension
            : fullPath;
    }

    private static string NormalizeSourcePath(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException(
                "A backup source path is required.",
                nameof(sourcePath));
        }

        return Path.GetFullPath(sourcePath.Trim());
    }

    private static string GetDefaultBackupDirectory()
    {
        var desktopDirectory = Environment.GetFolderPath(
            Environment.SpecialFolder.DesktopDirectory);

        if (!string.IsNullOrWhiteSpace(desktopDirectory) &&
            Directory.Exists(desktopDirectory))
        {
            return desktopDirectory;
        }

        var documentsDirectory = Environment.GetFolderPath(
            Environment.SpecialFolder.MyDocuments);

        if (!string.IsNullOrWhiteSpace(documentsDirectory))
        {
            Directory.CreateDirectory(documentsDirectory);
            return documentsDirectory;
        }

        return FileSystem.AppDataDirectory;
    }

    private static void DeleteDatabaseSidecars(string databasePath)
    {
        DeleteIfExists(databasePath + "-wal");
        DeleteIfExists(databasePath + "-shm");
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            DeleteIfExists(path);
        }
        catch
        {
            // Cleanup is best-effort and must not hide the primary result.
        }
    }

    private static bool PathsEqual(string left, string right)
    {
        return string.Equals(
            Path.GetFullPath(left),
            Path.GetFullPath(right),
            OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal);
    }
}
