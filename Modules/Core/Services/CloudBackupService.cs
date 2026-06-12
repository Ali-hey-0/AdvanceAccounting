using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class CloudBackupService(
    IBackupService backupService,
    RegionService regionService,
    LanguageService languageService)
    : ICloudBackupService
{
    private static readonly byte[] Magic =
        Encoding.ASCII.GetBytes("AACLOUD1");
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 210_000;
    private readonly SemaphoreSlim _operationLock = new(1, 1);

    public async Task<EncryptedBackupPackage> CreateEncryptedBackupAsync(
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 12)
        {
            throw new ArgumentException(
                "Backup password must contain at least 12 characters.",
                nameof(password));
        }

        await _operationLock.WaitAsync(cancellationToken);
        var tempDatabasePath = Path.Combine(
            FileSystem.CacheDirectory,
            $"cloud-backup-{Guid.NewGuid():N}.db3");

        try
        {
            await backupService.ExportBackupAsync(
                tempDatabasePath,
                cancellationToken);
            var compressedBytes = await CreateArchiveAsync(
                tempDatabasePath,
                cancellationToken);
            var encryptedBytes = Encrypt(
                compressedBytes,
                password);
            var createdAtUtc = DateTime.UtcNow;

            return new EncryptedBackupPackage(
                $"AdvancedAccounting-{createdAtUtc:yyyyMMdd-HHmmss}.aabackup",
                encryptedBytes,
                createdAtUtc,
                "application/octet-stream");
        }
        finally
        {
            TryDelete(tempDatabasePath);
            _operationLock.Release();
        }
    }

    public Task<string> UploadAsync(
        EncryptedBackupPackage package,
        ICloudBackupTarget target,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(target);

        if (package.Content.Length == 0)
        {
            throw new ArgumentException(
                "Backup package is empty.",
                nameof(package));
        }

        return target.UploadAsync(package, cancellationToken);
    }

    private async Task<byte[]> CreateArchiveAsync(
        string databasePath,
        CancellationToken cancellationToken)
    {
        await using var output = new MemoryStream();

        using (var archive = new ZipArchive(
                   output,
                   ZipArchiveMode.Create,
                   leaveOpen: true))
        {
            var databaseEntry = archive.CreateEntry(
                "AdvancedAccounting.db3",
                CompressionLevel.Optimal);

            await using (var entryStream = databaseEntry.Open())
            await using (var databaseStream = File.OpenRead(databasePath))
            {
                await databaseStream.CopyToAsync(
                    entryStream,
                    cancellationToken);
            }

            var metadataEntry = archive.CreateEntry(
                "metadata.json",
                CompressionLevel.Optimal);
            await using var metadataStream = metadataEntry.Open();
            var metadata = JsonSerializer.SerializeToUtf8Bytes(new
            {
                Schema = "AdvancedAccounting.CloudBackup.v1",
                CreatedAtUtc = DateTime.UtcNow,
                Region = regionService.CurrentRegion.ToString(),
                LanguageCode = languageService.CurrentLanguage,
                regionService.CurrencyCode,
                regionService.CurrencySymbol,
                regionService.CalendarType,
                regionService.BaseUnitsPerCurrencyUnit
            });
            await metadataStream.WriteAsync(
                metadata,
                cancellationToken);
        }

        return output.ToArray();
    }

    private static byte[] Encrypt(
        byte[] content,
        string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);
        var cipher = new byte[content.Length];
        var tag = new byte[TagSize];

        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, content, cipher, tag, Magic);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        using var output = new MemoryStream(
            Magic.Length +
            sizeof(int) +
            SaltSize +
            NonceSize +
            TagSize +
            cipher.Length);
        using var writer = new BinaryWriter(
            output,
            Encoding.UTF8,
            leaveOpen: true);
        writer.Write(Magic);
        writer.Write(Iterations);
        writer.Write(salt);
        writer.Write(nonce);
        writer.Write(tag);
        writer.Write(cipher);
        writer.Flush();
        return output.ToArray();
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Temporary backup cleanup is best-effort.
        }
    }
}
