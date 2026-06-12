namespace AdvancedAccounting.Modules.Core.Models;

public sealed record LicenseActivationResult(
    bool IsSuccess,
    LicenseStatus Status,
    string MessageKey);
