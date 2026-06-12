namespace AdvancedAccounting.Modules.Core.Models;

public sealed record LicenseRenewalResult(
    bool IsSuccess,
    LicenseStatus Status,
    string MessageKey,
    string? BackupPath = null,
    string? ErrorDetail = null);
