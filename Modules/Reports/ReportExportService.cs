using System.Net;
using System.Text;
using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.Sales.Models;

namespace AdvancedAccounting.Modules.Reports;

public sealed class ReportExportService(
    LanguageService languageService)
{
    public byte[] BuildCsv(IReadOnlyCollection<Invoice> invoices)
    {
        ArgumentNullException.ThrowIfNull(invoices);
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(
            ',',
            Headers.Select(EscapeCsv)));

        foreach (var invoice in invoices)
        {
            builder.AppendLine(string.Join(
                ',',
                GetRow(invoice).Select(EscapeCsv)));
        }

        return Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(builder.ToString()))
            .ToArray();
    }

    public byte[] BuildExcel(IReadOnlyCollection<Invoice> invoices)
    {
        ArgumentNullException.ThrowIfNull(invoices);
        var html = BuildTableDocument(
            invoices,
            includePrintStyles: false);
        return Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(html))
            .ToArray();
    }

    public string BuildPrintableHtml(
        IReadOnlyCollection<Invoice> invoices)
    {
        ArgumentNullException.ThrowIfNull(invoices);
        return BuildTableDocument(
            invoices,
            includePrintStyles: true);
    }

    private string BuildTableDocument(
        IReadOnlyCollection<Invoice> invoices,
        bool includePrintStyles)
    {
        var direction = languageService.Direction;
        var font = languageService.FontFamily;
        var builder = new StringBuilder();
        builder.Append(
            $$"""
            <!doctype html>
            <html lang="{{Encode(languageService.CurrentLanguage)}}" dir="{{direction}}">
            <head>
                <meta charset="utf-8">
                <title>{{Encode(languageService.T("SalesProfitReports"))}}</title>
                <style>
                    @page { size: A4 landscape; margin: 10mm; }
                    * { box-sizing: border-box; }
                    body {
                        margin: 0;
                        color: #0f172a;
                        background: #fff;
                        font-family: "{{Encode(font)}}", "Segoe UI", sans-serif;
                        font-size: 11px;
                    }
                    h1 { margin: 0 0 18px; font-size: 20px; }
                    table { width: 100%; border-collapse: collapse; }
                    th, td {
                        padding: 7px;
                        border: 1px solid #cbd5e1;
                        text-align: start;
                        white-space: nowrap;
                    }
                    th { background: #f1f5f9; font-weight: 800; }
                    .number { direction: ltr; text-align: end; }
                    tfoot { background: #eef2ff; font-weight: 800; }
                    {{(includePrintStyles
                        ? "body{print-color-adjust:exact;-webkit-print-color-adjust:exact}"
                        : string.Empty)}}
                </style>
            </head>
            <body>
                <h1>{{Encode(languageService.T("SalesProfitReports"))}}</h1>
                <table>
                    <thead><tr>
            """);

        foreach (var header in Headers)
        {
            builder.Append("<th>")
                .Append(Encode(header))
                .Append("</th>");
        }

        builder.Append("</tr></thead><tbody>");

        foreach (var invoice in invoices)
        {
            builder.Append("<tr>");
            var row = GetRow(invoice);

            for (var index = 0; index < row.Count; index++)
            {
                builder.Append(index >= 5
                        ? "<td class=\"number\">"
                        : "<td>")
                    .Append(Encode(row[index]))
                    .Append("</td>");
            }

            builder.Append("</tr>");
        }

        builder.Append("<tfoot><tr><td colspan=\"8\">")
            .Append(Encode(languageService.T("TotalRevenue")))
            .Append("</td><td class=\"number\">")
            .Append(Encode(languageService.FormatCurrency(
                invoices
                    .Where(invoice =>
                        invoice.Status != InvoiceStatus.Voided)
                    .Sum(invoice => invoice.FinalAmount))))
            .Append("</td></tr></tfoot></table></body></html>");

        return builder.ToString();
    }

    private IReadOnlyList<string> Headers =>
    [
        languageService.T("Invoice"),
        languageService.T("Date"),
        languageService.T("Customer"),
        languageService.T("Status"),
        languageService.T("Payment"),
        languageService.T("Items"),
        languageService.T("Discount"),
        languageService.T("Tax"),
        languageService.T("FinalAmount")
    ];

    private IReadOnlyList<string> GetRow(Invoice invoice)
    {
        return
        [
            invoice.InvoiceNumber,
            languageService.FormatDate(
                invoice.CreatedAt.ToLocalTime(),
                "yyyy/MM/dd HH:mm"),
            invoice.CustomerName,
            languageService.T(invoice.Status switch
            {
                InvoiceStatus.Settled => "Settled",
                InvoiceStatus.Pending => "Pending",
                InvoiceStatus.Voided => "Voided",
                _ => "Status"
            }),
            languageService.T(invoice.PaymentType switch
            {
                PaymentType.Cash => "Cash",
                PaymentType.Card => "Card",
                PaymentType.Credit => "Credit",
                _ => "Payment"
            }),
            languageService.FormatNumber(
                Convert.ToDecimal(invoice.Items.Count),
                "N0"),
            languageService.FormatCurrency(
                invoice.Discount +
                invoice.Items.Sum(item => item.LineDiscount)),
            languageService.FormatCurrency(
                invoice.TaxAmount +
                invoice.Items.Sum(item => item.LineTax)),
            languageService.FormatCurrency(invoice.FinalAmount)
        ];
    }

    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    private static string EscapeCsv(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return escaped.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{escaped}\""
            : escaped;
    }
}
