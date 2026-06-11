namespace AdvancedAccounting.Modules.CRM.Services;

public interface ISmsService
{
    string ApiKey { get; set; }

    Task SendTransactionalSmsAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default);
}
