using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Sales.Models;
using AdvancedAccounting.Shared.Domain;

namespace AdvancedAccounting.Modules.Financial.Models;

public sealed class FiscalYear : SyncEntity
{
    public string YearName { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public bool IsClosed { get; set; }

    public List<Invoice> SalesInvoices { get; set; } = [];

    public List<PurchaseInvoice> PurchaseInvoices { get; set; } = [];
}
