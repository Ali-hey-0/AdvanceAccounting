using AdvancedAccounting.Modules.Sales.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Financial.Models;

public sealed class GeneralLedgerEntry : SyncEntity
{
    public Guid? InvoiceId { get; set; }

    public Guid? PurchaseInvoiceId { get; set; }

    public Guid? FiscalYearId { get; set; }

    public Guid? ContactId { get; set; }

    public string JournalNumber { get; set; } = string.Empty;

    public int SequenceNumber { get; set; }

    public string AccountCode { get; set; } = string.Empty;

    public string AccountName { get; set; } = string.Empty;

    public LedgerAccountCategory Category { get; set; }

    public decimal DebitAmount { get; set; }

    public decimal CreditAmount { get; set; }

    public DateTime TransactionDate { get; set; }

    public string Description { get; set; } = string.Empty;

    public bool IsReversal { get; set; }

    public Invoice? Invoice { get; set; }

    public PurchaseInvoice? PurchaseInvoice { get; set; }

    public FiscalYear? FiscalYear { get; set; }
}
