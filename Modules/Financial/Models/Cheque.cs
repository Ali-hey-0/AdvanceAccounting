using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Financial.Models;

public sealed class Cheque : SyncEntity
{
    public string ChequeNumber { get; set; } = string.Empty;

    public string BankName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateTime DueDate { get; set; }

    public ChequeType Type { get; set; }

    public ChequeStatus Status { get; set; } = ChequeStatus.Registered;

    public string CustomerName { get; set; } = string.Empty;
}
