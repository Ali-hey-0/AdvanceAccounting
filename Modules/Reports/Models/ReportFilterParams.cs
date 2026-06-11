namespace AdvancedAccounting.Modules.Reports.Models;

public sealed class ReportFilterParams
{
    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public Guid? WarehouseId { get; set; }

    public Guid? ContactId { get; set; }

    public Guid? SalespersonId { get; set; }

    public decimal? MinAmount { get; set; }

    public decimal? MaxAmount { get; set; }

    public string SearchQuery { get; set; } = string.Empty;
}
