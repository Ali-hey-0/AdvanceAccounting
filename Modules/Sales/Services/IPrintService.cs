using AdvancedAccounting.Modules.Sales.Models;

namespace AdvancedAccounting.Modules.Sales.Services;

public interface IPrintService
{
    string BuildInvoiceHtml(
        Invoice invoice,
        PrintPaperSize paperSize = PrintPaperSize.Thermal80);

    Task PrintInvoiceAsync(
        Invoice invoice,
        PrintPaperSize paperSize = PrintPaperSize.Thermal80);

    Task PrintTestInvoiceAsync(
        PrintPaperSize paperSize = PrintPaperSize.Thermal80);
}
