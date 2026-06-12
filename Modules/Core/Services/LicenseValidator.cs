using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class LicenseValidator(
    IDeviceFingerprintService deviceFingerprintService,
    IDbContextFactory<AppDbContext> dbContextFactory)
    : ILicenseValidator
{
    private const string KeyPrefix = "AA1";
    private const string LocalProvisionPrefix = "LOCAL1";
    private const string LocalProvisionDomain =
        "AdvancedAccounting.LocalFreeLicense.v1";
    private const string LicenseFileName = "license.dat";
    private static readonly DateTime LocalProvisionExpiration =
        new(2099, 12, 31, 23, 59, 59, DateTimeKind.Utc);
    private const string PublicKeyPem =
        """
        -----BEGIN PUBLIC KEY-----
        MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEAusjC2WjRF8ey1I21udrC
        mIY6wLlJJkMRHNKdCTUCzJCtXCOMj7TKrfDiBaOSmMmB+3mNVSP7elOydH3fjEfm
        /sD+D7vdPIPfSOJfrJ6dN8zXG+pOTiREeHUxaWFkqYYyV/F0xBz2mU/2IvmY405O
        9318kcmzukI8Vrv0d6k9t8laQxiNgFWOM+8/Cu524obc2T4lcMTMod9Zhf2UoLpP
        C/Xy7ULegfML3H81nL5CBJ1Cyh+OzKa/N6E9HRFVhz897tfDofhg1k2Vfqv7teVi
        jxGk1cmlRzEZZotQw6e0xnaifDDG1EDTWLZIxRXjdGmdkT/TxAViATOjLcH8Yf41
        LUOoe+C66fDwbsL2m4Ht0dLWK6sPRBcpXReSwDU/rV7JFKtTdRd9BjJF341LRNhQ
        rGu5VviE8He08caBnBFV7q4kh+CwrFeNOCXCy5heG+oXC3KqS25GLnyBzJRLgyEt
        YKxv+1QZasqTQptNNdVCNh7+07gF/WtLyYjvHUEU1IQdAgMBAAE=
        -----END PUBLIC KEY-----
        """;

    private readonly SemaphoreSlim _stateGate = new(1, 1);
    private bool _initialized;

    public event Action? LicenseStateChanged;

    public LicenseModel? CurrentLicense { get; private set; }

    public LicenseStatus Status { get; private set; } =
        LicenseStatus.Uninitialized;

    public bool IsLicenseValid =>
        Status == LicenseStatus.Valid &&
        CurrentLicense is not null &&
        CurrentLicense.ExpirationDate > DateTime.UtcNow;

    public bool HasPremiumAccess =>
        IsLicenseValid &&
        CurrentLicense?.LicenseType == LicenseType.Premium;

    private static string LicenseFilePath =>
        Path.Combine(
            FileSystem.AppDataDirectory,
            LicenseFileName);

    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await _stateGate.WaitAsync(cancellationToken);
        var notifyStateChanged = false;

        try
        {
            if (_initialized)
            {
                return;
            }

            var configuration = await ReadStoredConfigurationAsync(
                cancellationToken);
            ValidationResult validation;

            if (configuration is not null)
            {
                validation = IsLocalProvisionKey(
                    configuration.LicenseKey)
                    ? await ValidateLocalConfigurationAsync(
                        configuration,
                        cancellationToken)
                    : await ValidateCoreAsync(
                        configuration.LicenseKey,
                        cancellationToken);
            }
            else
            {
                var compatibilityKey =
                    await ReadCompatibilityLicenseKeyAsync(
                        cancellationToken);

                if (string.IsNullOrWhiteSpace(compatibilityKey))
                {
                    validation = await ProvisionLocalLicenseAsync(
                        cancellationToken);
                }
                else
                {
                    validation = await ValidateCoreAsync(
                        compatibilityKey,
                        cancellationToken);

                    if (validation.Status == LicenseStatus.Valid &&
                        validation.License is not null)
                    {
                        var normalizedKey =
                            LicenseKeyNormalizer.Normalize(
                                compatibilityKey);
                        await PersistConfigurationAsync(
                            validation.License,
                            normalizedKey,
                            cancellationToken);
                    }
                }
            }

            SetState(validation.License, validation.Status);
            _initialized = true;
            notifyStateChanged = true;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            SetState(null, LicenseStatus.Invalid);
            notifyStateChanged = true;
        }
        finally
        {
            _stateGate.Release();
        }

        if (notifyStateChanged)
        {
            LicenseStateChanged?.Invoke();
        }
    }

    public Task<string> GetDeviceFingerprintAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.Run(
            deviceFingerprintService.GetDeviceFingerprint,
            cancellationToken);
    }

    public async Task<LicenseActivationResult> ActivateAsync(
        string licenseKey,
        CancellationToken cancellationToken = default)
    {
        var normalizedKey =
            LicenseKeyNormalizer.Normalize(licenseKey);

        if (string.IsNullOrWhiteSpace(normalizedKey))
        {
            return new LicenseActivationResult(
                false,
                LicenseStatus.Missing,
                "LicenseKeyRequired");
        }

        var structureError =
            GetStructureErrorMessageKey(normalizedKey);

        if (structureError is not null)
        {
            return new LicenseActivationResult(
                false,
                LicenseStatus.Invalid,
                structureError);
        }

        await _stateGate.WaitAsync(cancellationToken);

        try
        {
            var validation = await ValidateCoreAsync(
                normalizedKey,
                cancellationToken);

            if (validation.Status != LicenseStatus.Valid ||
                validation.License is null)
            {
                return new LicenseActivationResult(
                    false,
                    validation.Status,
                    GetMessageKey(validation.Status));
            }

            await PersistConfigurationAsync(
                validation.License,
                normalizedKey,
                cancellationToken);
            await WriteCompatibilityFileAsync(
                normalizedKey,
                cancellationToken);

            validation.License.LicenseKey = normalizedKey;
            SetState(validation.License, LicenseStatus.Valid);
        }
        finally
        {
            _stateGate.Release();
        }

        LicenseStateChanged?.Invoke();

        return new LicenseActivationResult(
            true,
            LicenseStatus.Valid,
            "LicenseActivated");
    }

    public async Task<LicenseActivationResult> ValidateKeyAsync(
        string licenseKey,
        CancellationToken cancellationToken = default)
    {
        var normalizedKey =
            LicenseKeyNormalizer.Normalize(licenseKey);

        if (string.IsNullOrWhiteSpace(normalizedKey))
        {
            return new LicenseActivationResult(
                false,
                LicenseStatus.Missing,
                "LicenseKeyRequired");
        }

        var structureError =
            GetStructureErrorMessageKey(normalizedKey);

        if (structureError is not null)
        {
            return new LicenseActivationResult(
                false,
                LicenseStatus.Invalid,
                structureError);
        }

        var validation = await ValidateCoreAsync(
            normalizedKey,
            cancellationToken);

        return new LicenseActivationResult(
            validation.Status == LicenseStatus.Valid &&
            validation.License is not null,
            validation.Status,
            validation.Status == LicenseStatus.Valid
                ? "LicenseValid"
                : GetMessageKey(validation.Status));
    }

    private async Task<ValidationResult> ValidateCoreAsync(
        string licenseKey,
        CancellationToken cancellationToken)
    {
        var normalizedKey =
            LicenseKeyNormalizer.Normalize(licenseKey);
        var segments = normalizedKey
            .Split(
                '.',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

        if (segments.Length != 3 ||
            !string.Equals(
                segments[0],
                KeyPrefix,
                StringComparison.Ordinal))
        {
            return ValidationResult.Invalid;
        }

        try
        {
            var payloadBytes = DecodeBase64Url(segments[1]);
            var signatureBytes = DecodeBase64Url(segments[2]);

            using var rsa = RSA.Create();
            rsa.ImportFromPem(PublicKeyPem);

            if (!rsa.VerifyData(
                    payloadBytes,
                    signatureBytes,
                    HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pss))
            {
                return ValidationResult.Invalid;
            }

            var license = JsonSerializer.Deserialize<LicenseModel>(
                payloadBytes,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (license is null ||
                license.Version != 1 ||
                string.IsNullOrWhiteSpace(
                    license.TargetDeviceFingerprint) ||
                !Enum.IsDefined(license.LicenseType))
            {
                return ValidationResult.Invalid;
            }

            if (license.ExpirationDate.Kind != DateTimeKind.Utc)
            {
                license.ExpirationDate =
                    license.ExpirationDate.ToUniversalTime();
            }

            if (license.ExpirationDate <= DateTime.UtcNow)
            {
                return new ValidationResult(
                    null,
                    LicenseStatus.Expired);
            }

            var localFingerprint =
                await GetDeviceFingerprintAsync(cancellationToken);

            if (!FingerprintsMatch(
                    license.TargetDeviceFingerprint,
                    localFingerprint))
            {
                return new ValidationResult(
                    null,
                    LicenseStatus.DeviceMismatch);
            }

            license.LicenseKey = normalizedKey;

            return new ValidationResult(
                license,
                LicenseStatus.Valid);
        }
        catch (FormatException)
        {
            return ValidationResult.Invalid;
        }
        catch (JsonException)
        {
            return ValidationResult.Invalid;
        }
        catch (CryptographicException)
        {
            return ValidationResult.Invalid;
        }
    }

    private async Task<LicenseConfiguration?>
        ReadStoredConfigurationAsync(
        CancellationToken cancellationToken)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.LicenseConfigurations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item =>
                    item.Id == LicenseConfiguration.SingletonId,
                cancellationToken);
    }

    private static async Task<string?>
        ReadCompatibilityLicenseKeyAsync(
            CancellationToken cancellationToken)
    {
        if (!File.Exists(LicenseFilePath))
        {
            return null;
        }

        return await File.ReadAllTextAsync(
            LicenseFilePath,
            cancellationToken);
    }

    private async Task<ValidationResult> ProvisionLocalLicenseAsync(
        CancellationToken cancellationToken)
    {
        var localFingerprint =
            await GetDeviceFingerprintAsync(cancellationToken);
        var license = CreateLocalLicense(localFingerprint);
        var localProvisionKey =
            CreateLocalProvisionKey(localFingerprint);

        await PersistConfigurationAsync(
            license,
            localProvisionKey,
            cancellationToken);

        license.LicenseKey = localProvisionKey;
        return new ValidationResult(
            license,
            LicenseStatus.Valid);
    }

    private async Task<ValidationResult>
        ValidateLocalConfigurationAsync(
            LicenseConfiguration configuration,
            CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(
                configuration.DeviceFingerprint))
        {
            return ValidationResult.Invalid;
        }

        var localFingerprint =
            await GetDeviceFingerprintAsync(cancellationToken);

        if (!FingerprintsMatch(
                configuration.DeviceFingerprint,
                localFingerprint))
        {
            return new ValidationResult(
                null,
                LicenseStatus.DeviceMismatch);
        }

        var expectedKey =
            CreateLocalProvisionKey(localFingerprint);

        if (!FixedTimeTextEquals(
                expectedKey,
                configuration.LicenseKey))
        {
            return ValidationResult.Invalid;
        }

        var license = CreateLocalLicense(localFingerprint);
        license.LicenseKey = expectedKey;

        return new ValidationResult(
            license,
            LicenseStatus.Valid);
    }

    private static LicenseModel CreateLocalLicense(
        string deviceFingerprint)
    {
        return new LicenseModel
        {
            Version = 1,
            TargetDeviceFingerprint =
                deviceFingerprint.Trim().ToUpperInvariant(),
            LicenseType = LicenseType.Free,
            ExpirationDate = LocalProvisionExpiration
        };
    }

    private static string CreateLocalProvisionKey(
        string deviceFingerprint)
    {
        var normalizedFingerprint =
            deviceFingerprint.Trim().ToUpperInvariant();
        var payload =
            $"{LocalProvisionPrefix}.{normalizedFingerprint}";
        var proofBytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(
                $"{LocalProvisionDomain}|{payload}"));
        var proof = Convert.ToHexString(proofBytes);

        return $"{payload}.{proof}";
    }

    private static bool IsLocalProvisionKey(string? licenseKey)
    {
        return !string.IsNullOrWhiteSpace(licenseKey) &&
               licenseKey.StartsWith(
                   $"{LocalProvisionPrefix}.",
                   StringComparison.Ordinal);
    }

    private static bool FingerprintsMatch(
        string expected,
        string actual)
    {
        return FixedTimeTextEquals(
            expected.Trim().ToUpperInvariant(),
            actual.Trim().ToUpperInvariant());
    }

    private static bool FixedTimeTextEquals(
        string expected,
        string actual)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);

        return expectedBytes.Length == actualBytes.Length &&
               CryptographicOperations.FixedTimeEquals(
                   expectedBytes,
                   actualBytes);
    }

    private async Task PersistConfigurationAsync(
        LicenseModel license,
        string licenseKey,
        CancellationToken cancellationToken)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var configuration = await dbContext.LicenseConfigurations
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == LicenseConfiguration.SingletonId,
                    cancellationToken);
            var now = DateTime.UtcNow;

            if (configuration is null)
            {
                configuration = new LicenseConfiguration
                {
                    Id = LicenseConfiguration.SingletonId,
                    ActivatedAt = now
                };
                dbContext.LicenseConfigurations.Add(configuration);
            }

            configuration.LicenseKey = licenseKey;
            configuration.DeviceFingerprint =
                license.TargetDeviceFingerprint
                    .Trim()
                    .ToUpperInvariant();
            configuration.LicenseType = license.LicenseType;
            configuration.ExpirationDate =
                license.ExpirationDate.ToUniversalTime();
            configuration.UpdatedAt = now;

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task WriteCompatibilityFileAsync(
        string licenseKey,
        CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(FileSystem.AppDataDirectory);
            var temporaryPath = $"{LicenseFilePath}.tmp";

            await File.WriteAllTextAsync(
                temporaryPath,
                licenseKey,
                Encoding.UTF8,
                cancellationToken);
            File.Move(
                temporaryPath,
                LicenseFilePath,
                overwrite: true);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(
                $"License compatibility file update failed: {exception}");
        }
    }

    private void SetState(
        LicenseModel? license,
        LicenseStatus status)
    {
        CurrentLicense = license;
        Status = status;
    }

    private static string GetMessageKey(LicenseStatus status)
    {
        return status switch
        {
            LicenseStatus.Expired => "LicenseExpired",
            LicenseStatus.DeviceMismatch =>
                "LicenseDeviceMismatch",
            LicenseStatus.Missing => "LicenseKeyRequired",
            _ => "LicenseInvalid"
        };
    }

    private static string? GetStructureErrorMessageKey(
        string normalizedKey)
    {
        if (normalizedKey.Length == 64 &&
            normalizedKey.All(Uri.IsHexDigit))
        {
            return "LicenseFingerprintNotKey";
        }

        var segments = normalizedKey.Split('.');

        if (segments.Length != 3 ||
            !string.Equals(
                segments[0],
                KeyPrefix,
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(segments[1]) ||
            string.IsNullOrWhiteSpace(segments[2]))
        {
            return "LicenseKeyStructureInvalid";
        }

        return null;
    }

    private static byte[] DecodeBase64Url(string input)
    {
        var base64 = input
            .Replace('-', '+')
            .Replace('_', '/');
        var padding = base64.Length % 4;

        if (padding > 0)
        {
            base64 = base64.PadRight(
                base64.Length + 4 - padding,
                '=');
        }

        return Convert.FromBase64String(base64);
    }

    private sealed record ValidationResult(
        LicenseModel? License,
        LicenseStatus Status)
    {
        public static ValidationResult Invalid { get; } =
            new(null, LicenseStatus.Invalid);
    }
}
