using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class LicenseRenewalService(
    ILicenseValidator licenseValidator,
    IBackupService backupService)
{
    private readonly SemaphoreSlim _renewalGate = new(1, 1);

    public async Task<LicenseRenewalResult> RenewAsync(
        string licenseKey,
        CancellationToken cancellationToken = default)
    {
        await _renewalGate.WaitAsync(cancellationToken);

        try
        {
            var validation = await licenseValidator.ValidateKeyAsync(
                licenseKey,
                cancellationToken);

            if (!validation.IsSuccess)
            {
                return new LicenseRenewalResult(
                    false,
                    validation.Status,
                    validation.MessageKey);
            }

            string backupPath;

            try
            {
                backupPath =
                    await backupService.ExportBackupAsync(
                        backupService.GetPreRenewalBackupPath(),
                        cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                return new LicenseRenewalResult(
                    false,
                    validation.Status,
                    "PreRenewalBackupFailed",
                    ErrorDetail: exception.Message);
            }

            var activation = await licenseValidator.ActivateAsync(
                licenseKey,
                cancellationToken);

            return new LicenseRenewalResult(
                activation.IsSuccess,
                activation.Status,
                activation.MessageKey,
                backupPath);
        }
        finally
        {
            _renewalGate.Release();
        }
    }
}
