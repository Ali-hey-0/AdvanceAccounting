using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Sales.Models;
using Microsoft.JSInterop;
using System.Net;
using System.Text;

namespace AdvancedAccounting.Modules.Sales.Services;

public sealed class WinPrintService(
    IJSRuntime jsRuntime,
    LanguageService languageService)
    : IPrintService
{
    public string BuildInvoiceHtml(
        Invoice invoice,
        PrintPaperSize paperSize = PrintPaperSize.Thermal80)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        if (invoice.Items.Count == 0)
        {
            throw new ArgumentException(
                "The invoice must contain at least one item to print.",
                nameof(invoice));
        }

        var direction = languageService.Direction;
        var language = languageService.CurrentLanguage;
        var fontFamily = languageService.FontFamily;
        var paperCss = GetPaperCss(paperSize);
        var isThermal = paperSize is
            PrintPaperSize.Thermal58 or
            PrintPaperSize.Thermal80;
        var builder = new StringBuilder();

        builder.Append(
            $$"""
            <!DOCTYPE html>
            <html lang="{{Encode(language)}}" dir="{{Encode(direction)}}">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <base href="/">
                <title>{{Encode(T("PrintInvoice"))}} {{Encode(invoice.InvoiceNumber)}}</title>
                <style>
                    @page { {{paperCss}} }
                    @font-face {
                        font-family: "Vazirmatn";
                        src: url("fonts/Vazirmatn-Variable.ttf") format("truetype");
                        font-weight: 100 900;
                        font-style: normal;
                        font-display: swap;
                    }
                    @font-face {
                        font-family: "Inter";
                        src: url("fonts/Inter-Variable.ttf") format("truetype");
                        font-weight: 100 900;
                        font-style: normal;
                        font-display: swap;
                    }
                    * { box-sizing: border-box; }
                    html, body {
                        margin: 0;
                        padding: 0;
                        color: #111827;
                        background: #fff;
                        font-family: "{{Encode(fontFamily)}}", Tahoma, "Segoe UI", Arial, sans-serif;
                        direction: {{direction}};
                    }
                    body {
                        width: 100%;
                        font-size: {{(isThermal ? "10px" : "12px")}};
                        line-height: 1.55;
                    }
                    .invoice-document {
                        width: 100%;
                        margin: 0 auto;
                        padding: {{(isThermal ? "2mm" : "8mm")}};
                    }
                    .invoice-header {
                        text-align: center;
                        padding-bottom: 3mm;
                        border-bottom: 1px dashed #64748b;
                    }
                    .invoice-header h1 {
                        margin: 0;
                        font-size: {{(isThermal ? "15px" : "22px")}};
                    }
                    .invoice-header p {
                        margin: 1mm 0 0;
                        color: #475569;
                    }
                    .meta-grid {
                        display: grid;
                        grid-template-columns: repeat(2, minmax(0, 1fr));
                        gap: 1.5mm 3mm;
                        margin: 3mm 0;
                    }
                    .meta-item {
                        min-width: 0;
                    }
                    .meta-label {
                        display: block;
                        color: #64748b;
                        font-size: 0.85em;
                    }
                    .meta-value {
                        display: block;
                        overflow-wrap: anywhere;
                        font-weight: 700;
                    }
                    table {
                        width: 100%;
                        border-collapse: collapse;
                        table-layout: fixed;
                    }
                    th, td {
                        padding: {{(isThermal ? "1.2mm 0.7mm" : "2mm")}};
                        border-bottom: 1px solid #cbd5e1;
                        text-align: {{(direction == "rtl" ? "right" : "left")}};
                        vertical-align: top;
                        overflow-wrap: anywhere;
                    }
                    th {
                        color: #334155;
                        background: #f8fafc;
                        font-size: 0.82em;
                    }
                    .product-column { width: 30%; }
                    .thermal thead {
                        display: none;
                    }
                    .thermal table,
                    .thermal tbody,
                    .thermal tr,
                    .thermal td {
                        display: block;
                        width: 100%;
                    }
                    .thermal tr {
                        padding: 1.5mm 0;
                        border-bottom: 1px dashed #94a3b8;
                    }
                    .thermal td {
                        display: flex;
                        align-items: flex-start;
                        justify-content: space-between;
                        gap: 2mm;
                        padding: 0.4mm 0;
                        border: 0;
                    }
                    .thermal td::before {
                        content: attr(data-label);
                        color: #64748b;
                        font-size: 0.85em;
                    }
                    .thermal td.product-cell {
                        display: block;
                        padding-bottom: 1mm;
                        font-size: 1.05em;
                        font-weight: 800;
                    }
                    .thermal td.product-cell::before {
                        display: none;
                    }
                    .numeric-column {
                        text-align: end;
                        direction: ltr;
                        unicode-bidi: isolate;
                    }
                    .summary {
                        width: {{(isThermal ? "100%" : "48%")}};
                        margin: 3mm 0 0 auto;
                    }
                    [dir="rtl"] .summary {
                        margin-right: auto;
                        margin-left: 0;
                    }
                    .summary-row {
                        display: flex;
                        justify-content: space-between;
                        gap: 3mm;
                        padding: 1mm 0;
                    }
                    .summary-row strong {
                        direction: ltr;
                        unicode-bidi: isolate;
                    }
                    .summary-final {
                        margin-top: 1mm;
                        padding-top: 2mm;
                        border-top: 2px solid #111827;
                        font-size: 1.18em;
                        font-weight: 800;
                    }
                    .invoice-footer {
                        margin-top: 5mm;
                        padding-top: 3mm;
                        border-top: 1px dashed #64748b;
                        color: #475569;
                        text-align: center;
                    }
                    @media print {
                        html, body {
                            width: 100%;
                            min-height: 0;
                            print-color-adjust: exact;
                            -webkit-print-color-adjust: exact;
                        }
                        .invoice-document {
                            break-inside: avoid;
                        }
                    }
                </style>
            </head>
            <body class="{{(isThermal ? "thermal" : "standard")}}">
                <main class="invoice-document">
                    <header class="invoice-header">
                        <h1>{{Encode(T("AppName"))}}</h1>
                        <p>{{Encode(T("PrintInvoice"))}}</p>
                    </header>

                    <section class="meta-grid">
                        <div class="meta-item">
                            <span class="meta-label">{{Encode(T("Invoice"))}}</span>
                            <span class="meta-value">{{Encode(invoice.InvoiceNumber)}}</span>
                        </div>
                        <div class="meta-item">
                            <span class="meta-label">{{Encode(T("Date"))}}</span>
                            <span class="meta-value numeric-column">{{Encode(FormatDate(invoice.CreatedAt))}}</span>
                        </div>
                        <div class="meta-item">
                            <span class="meta-label">{{Encode(T("Customer"))}}</span>
                            <span class="meta-value">{{Encode(invoice.CustomerName)}}</span>
                        </div>
                        <div class="meta-item">
                            <span class="meta-label">{{Encode(T("Payment"))}}</span>
                            <span class="meta-value">{{Encode(GetPaymentText(invoice.PaymentType))}}</span>
                        </div>
                    </section>

                    <table>
                        <thead>
                            <tr>
                                <th class="product-column">{{Encode(T("Product"))}}</th>
                                <th>{{Encode(T("Quantity"))}}</th>
                                <th>{{Encode(T("UnitPrice"))}}</th>
                                <th>{{Encode(T("LineDiscount"))}}</th>
                                <th>{{Encode(T("LineTax"))}}</th>
                                <th>{{Encode(T("LineTotal"))}}</th>
                            </tr>
                        </thead>
                        <tbody>
            """);

        foreach (var item in invoice.Items)
        {
            builder.Append(
                $$"""
                            <tr>
                                <td class="product-cell">{{Encode(GetProductName(item))}}</td>
                                <td class="numeric-column" data-label="{{Encode(T("Quantity"))}}">{{Encode(FormatNumber(item.Quantity))}}</td>
                                <td class="numeric-column" data-label="{{Encode(T("UnitPrice"))}}">{{Encode(FormatMoney(item.UnitPrice))}}</td>
                                <td class="numeric-column" data-label="{{Encode(T("LineDiscount"))}}">{{Encode(FormatMoney(item.LineDiscount))}}</td>
                                <td class="numeric-column" data-label="{{Encode(T("LineTax"))}}">{{Encode(FormatMoney(item.LineTax))}}</td>
                                <td class="numeric-column" data-label="{{Encode(T("LineTotal"))}}">{{Encode(FormatMoney(item.TotalLineAmount))}}</td>
                            </tr>
                """);
        }

        var lineDiscountTotal = invoice.Items.Sum(
            item => item.LineDiscount);
        var lineTaxTotal = invoice.Items.Sum(
            item => item.LineTax);

        builder.Append(
            $$"""
                        </tbody>
                    </table>

                    <section class="summary">
                        <div class="summary-row">
                            <span>{{Encode(T("Subtotal"))}}</span>
                            <strong>{{Encode(FormatMoney(invoice.TotalAmount))}}</strong>
                        </div>
                        <div class="summary-row">
                            <span>{{Encode(T("LineDiscount"))}}</span>
                            <strong>- {{Encode(FormatMoney(lineDiscountTotal))}}</strong>
                        </div>
                        <div class="summary-row">
                            <span>{{Encode(T("Discount"))}}</span>
                            <strong>- {{Encode(FormatMoney(invoice.Discount))}}</strong>
                        </div>
                        <div class="summary-row">
                            <span>{{Encode(T("LineTax"))}}</span>
                            <strong>{{Encode(FormatMoney(lineTaxTotal))}}</strong>
                        </div>
                        <div class="summary-row">
                            <span>{{Encode(T("TaxAmount"))}}</span>
                            <strong>{{Encode(FormatMoney(invoice.TaxAmount))}}</strong>
                        </div>
                        <div class="summary-row">
                            <span>{{Encode(T("Shipping"))}}</span>
                            <strong>{{Encode(FormatMoney(invoice.ShippingCost))}}</strong>
                        </div>
                        <div class="summary-row summary-final">
                            <span>{{Encode(T("FinalAmount"))}}</span>
                            <strong>{{Encode(FormatMoney(invoice.FinalAmount))}}</strong>
                        </div>
                    </section>

                    <footer class="invoice-footer">
                        {{Encode(T("PrintFooter"))}}
                    </footer>
                </main>
            </body>
            </html>
            """);

        return builder.ToString();
    }

    public async Task PrintInvoiceAsync(
        Invoice invoice,
        PrintPaperSize paperSize = PrintPaperSize.Thermal80)
    {
        var html = BuildInvoiceHtml(invoice, paperSize);

        await jsRuntime.InvokeVoidAsync(
            "advancedAccountingPrint.printHtml",
            html);
    }

    public Task PrintTestInvoiceAsync(
        PrintPaperSize paperSize = PrintPaperSize.Thermal80)
    {
        var firstProduct = new Product
        {
            Name = T("PrintTestProductOne"),
            Sku = "TEST-001",
            Unit = T("Unit")
        };
        var secondProduct = new Product
        {
            Name = T("PrintTestProductTwo"),
            Sku = "TEST-002",
            Unit = T("Unit")
        };
        var invoice = new Invoice
        {
            InvoiceNumber = "TEST-PRINT-001",
            CustomerName = T("PrintTestCustomer"),
            CreatedAt = DateTime.UtcNow,
            PaymentType = PaymentType.Cash,
            TotalAmount = 450_000m,
            Discount = 20_000m,
            TaxAmount = 37_350m,
            ShippingCost = 10_000m,
            FinalAmount = 488_350m,
            Items =
            [
                new InvoiceItem
                {
                    Product = firstProduct,
                    ProductId = firstProduct.Id,
                    Quantity = 2,
                    UnitPrice = 150_000m,
                    LineDiscount = 10_000m,
                    LineTax = 18_000m,
                    TotalLineAmount = 308_000m
                },
                new InvoiceItem
                {
                    Product = secondProduct,
                    ProductId = secondProduct.Id,
                    Quantity = 1,
                    UnitPrice = 150_000m,
                    LineDiscount = 5_000m,
                    LineTax = 8_000m,
                    TotalLineAmount = 153_000m
                }
            ]
        };

        return PrintInvoiceAsync(invoice, paperSize);
    }

    private string T(string key)
    {
        return languageService.T(key);
    }

    private string FormatMoney(decimal value)
    {
        return languageService.FormatCurrency(value);
    }

    private string FormatNumber(double value)
    {
        return languageService.FormatNumber(value, "N2");
    }

    private string FormatDate(DateTime value)
    {
        var localDate = value.Kind == DateTimeKind.Local
            ? value
            : value.ToLocalTime();

        return languageService.FormatDate(
            localDate,
            "yyyy/MM/dd HH:mm");
    }

    private string GetPaymentText(PaymentType paymentType)
    {
        return paymentType switch
        {
            PaymentType.Cash => T("Cash"),
            PaymentType.Card => T("Card"),
            PaymentType.Credit => T("Credit"),
            _ => paymentType.ToString()
        };
    }

    private string GetProductName(InvoiceItem item)
    {
        return string.IsNullOrWhiteSpace(item.Product?.Name)
            ? $"{T("Product")} {item.ProductId:N}"
            : item.Product.Name;
    }

    private static string GetPaperCss(PrintPaperSize paperSize)
    {
        return paperSize switch
        {
            PrintPaperSize.Thermal58 =>
                "size: 58mm auto; margin: 1.5mm;",
            PrintPaperSize.Thermal80 =>
                "size: 80mm auto; margin: 2mm;",
            PrintPaperSize.A5 =>
                "size: A5 portrait; margin: 8mm;",
            PrintPaperSize.A4 =>
                "size: A4 portrait; margin: 10mm;",
            _ => throw new ArgumentOutOfRangeException(
                nameof(paperSize),
                paperSize,
                "Unsupported print paper size.")
        };
    }

    private static string Encode(string? value)
    {
        return WebUtility.HtmlEncode(value ?? string.Empty);
    }
}
