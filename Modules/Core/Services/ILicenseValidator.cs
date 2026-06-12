using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public interface ILicenseValidator
{
    event Action? LicenseStateChanged;

    LicenseModel? CurrentLicense { get; }

    LicenseStatus Status { get; }

    bool IsLicenseValid { get; }

    bool HasPremiumAccess { get; }

    Task InitializeAsync(
        CancellationToken cancellationToken = default);

    Task<string> GetDeviceFingerprintAsync(
        CancellationToken cancellationToken = default);

    Task<LicenseActivationResult> ActivateAsync(
        string licenseKey,
        CancellationToken cancellationToken = default);

    Task<LicenseActivationResult> ValidateKeyAsync(
        string licenseKey,
        CancellationToken cancellationToken = default);
}
