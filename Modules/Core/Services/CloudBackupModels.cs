namespace AdvancedAccounting.Modules.Core.Services;

public sealed record EncryptedBackupPackage(
    string FileName,
    byte[] Content,
    DateTime CreatedAtUtc,
    string ContentType);

public interface ICloudBackupTarget
{
    Task<string> UploadAsync(
        EncryptedBackupPackage package,
        CancellationToken cancellationToken = default);
}

public interface ICloudBackupService
{
    Task<EncryptedBackupPackage> CreateEncryptedBackupAsync(
        string password,
        CancellationToken cancellationToken = default);

    Task<string> UploadAsync(
        EncryptedBackupPackage package,
        ICloudBackupTarget target,
        CancellationToken cancellationToken = default);
}
