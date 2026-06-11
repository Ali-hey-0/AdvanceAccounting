using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Financial.Models;

public sealed class OperationalExpense : SyncEntity
{
    public Guid FiscalYearId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string AccountCode { get; set; } = "510100";

    public decimal Amount { get; set; }

    public DateTime ExpenseDate { get; set; }

    public FiscalYear FiscalYear { get; set; } = null!;
}
