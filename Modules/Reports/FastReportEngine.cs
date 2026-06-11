using AdvancedAccounting.Modules.Core.Services;
using AdvancedAccounting.Modules.Reports.Models;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Reports;

public sealed class FastReportEngine(LanguageService languageService)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ReportTemplateDefinition ParseTemplate(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException(
                "Report template JSON is required.",
                nameof(json));
        }

        var template =
            JsonSerializer.Deserialize<ReportTemplateDefinition>(
                json,
                JsonOptions)
            ?? throw new InvalidDataException(
                "The report template could not be parsed.");

        ValidateTemplate(template);
        return template;
    }

    public CompiledReport Compile(
        ReportTemplateDefinition template,
        IReadOnlyCollection<IReadOnlyDictionary<string, object?>> rows)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(rows);
        ValidateTemplate(template);

        var materializedRows = rows.ToList();
        var html = CompileHtml(template, materializedRows);
        var csv = CompileCsv(template, materializedRows);

        return new CompiledReport
        {
            Template = template,
            Html = html,
            CsvBytes = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv))
                .ToArray()
        };
    }

    private string CompileHtml(
        ReportTemplateDefinition template,
        IReadOnlyCollection<IReadOnlyDictionary<string, object?>> rows)
    {
        var direction = languageService.IsRtl ? "rtl" : "ltr";
        var builder = new StringBuilder();
        builder.Append("<!doctype html><html dir=\"")
            .Append(direction)
            .Append("\"><head><meta charset=\"utf-8\"><style>")
            .Append("body{font-family:Segoe UI,Tahoma,sans-serif;color:#0f172a;margin:24px}")
            .Append("header{text-align:center;margin-bottom:22px}")
            .Append("h1{font-size:22px;margin:0}p{color:#64748b}")
            .Append("table{width:100%;border-collapse:collapse;font-size:12px}")
            .Append("th,td{border:1px solid #cbd5e1;padding:8px}")
            .Append("th{background:#f1f5f9}.number{direction:ltr;text-align:right}")
            .Append("tfoot{font-weight:700;background:#eef2ff}")
            .Append("footer{margin-top:24px;border-top:1px solid #cbd5e1;padding-top:10px}")
            .Append("@page{size:")
            .Append(WebUtility.HtmlEncode(template.PageSize))
            .Append(template.Landscape ? " landscape" : string.Empty)
            .Append(";margin:12mm}</style></head><body><header><h1>")
            .Append(WebUtility.HtmlEncode(template.Title))
            .Append("</h1>");

        if (!string.IsNullOrWhiteSpace(template.Subtitle))
        {
            builder.Append("<p>")
                .Append(WebUtility.HtmlEncode(template.Subtitle))
                .Append("</p>");
        }

        builder.Append("</header>");

        if (template.CrossTab is null)
        {
            AppendDataBand(builder, template, rows);
        }
        else
        {
            AppendCrossTab(builder, template.CrossTab, rows);
        }

        if (template.FooterLines.Count > 0)
        {
            builder.Append("<footer>");

            foreach (var line in template.FooterLines)
            {
                builder.Append("<div>")
                    .Append(WebUtility.HtmlEncode(line))
                    .Append("</div>");
            }

            builder.Append("</footer>");
        }

        builder.Append("</body></html>");
        return builder.ToString();
    }

    private void AppendDataBand(
        StringBuilder builder,
        ReportTemplateDefinition template,
        IReadOnlyCollection<IReadOnlyDictionary<string, object?>> rows)
    {
        builder.Append("<table><thead><tr>");

        foreach (var column in template.Columns)
        {
            builder.Append("<th>")
                .Append(WebUtility.HtmlEncode(column.Header))
                .Append("</th>");
        }

        builder.Append("</tr></thead><tbody>");

        foreach (var row in rows)
        {
            builder.Append("<tr>");

            foreach (var column in template.Columns)
            {
                row.TryGetValue(column.Field, out var value);
                builder.Append("<td class=\"")
                    .Append(IsNumeric(column.DataType) ? "number" : string.Empty)
                    .Append("\">")
                    .Append(WebUtility.HtmlEncode(
                        FormatValue(value, column)))
                    .Append("</td>");
            }

            builder.Append("</tr>");
        }

        builder.Append("</tbody>");
        var totalColumns = template.Columns
            .Where(column => column.IncludeInGrandTotal)
            .ToList();

        if (totalColumns.Count > 0)
        {
            builder.Append("<tfoot><tr>");

            foreach (var column in template.Columns)
            {
                if (!column.IncludeInGrandTotal)
                {
                    builder.Append("<td></td>");
                    continue;
                }

                var total = rows.Sum(row =>
                    TryDecimal(
                        row.GetValueOrDefault(column.Field)));
                builder.Append("<td class=\"number\">")
                    .Append(WebUtility.HtmlEncode(
                        FormatValue(total, column)))
                    .Append("</td>");
            }

            builder.Append("</tr></tfoot>");
        }

        builder.Append("</table>");
    }

    private void AppendCrossTab(
        StringBuilder builder,
        ReportCrossTabDefinition definition,
        IReadOnlyCollection<IReadOnlyDictionary<string, object?>> rows)
    {
        var columnKeys = rows
            .Select(row => Convert.ToString(
                row.GetValueOrDefault(definition.ColumnField),
                CultureInfo.InvariantCulture) ?? string.Empty)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value)
            .ToList();
        var rowGroups = rows
            .GroupBy(row => Convert.ToString(
                row.GetValueOrDefault(definition.RowField),
                CultureInfo.InvariantCulture) ?? string.Empty)
            .OrderBy(group => group.Key);

        builder.Append("<table><thead><tr><th>")
            .Append(WebUtility.HtmlEncode(definition.RowField))
            .Append("</th>");

        foreach (var columnKey in columnKeys)
        {
            builder.Append("<th>")
                .Append(WebUtility.HtmlEncode(columnKey))
                .Append("</th>");
        }

        builder.Append("<th>Total</th></tr></thead><tbody>");

        foreach (var rowGroup in rowGroups)
        {
            builder.Append("<tr><td>")
                .Append(WebUtility.HtmlEncode(rowGroup.Key))
                .Append("</td>");
            var rowTotal = 0m;

            foreach (var columnKey in columnKeys)
            {
                var values = rowGroup
                    .Where(row => string.Equals(
                        Convert.ToString(
                            row.GetValueOrDefault(
                                definition.ColumnField),
                            CultureInfo.InvariantCulture),
                        columnKey,
                        StringComparison.OrdinalIgnoreCase))
                    .Select(row => TryDecimal(
                        row.GetValueOrDefault(
                            definition.ValueField)))
                    .ToList();
                var value = Aggregate(values, definition.Aggregation);
                rowTotal += value;
                builder.Append("<td class=\"number\">")
                    .Append(WebUtility.HtmlEncode(
                        languageService.FormatNumber(value)))
                    .Append("</td>");
            }

            builder.Append("<td class=\"number\">")
                .Append(WebUtility.HtmlEncode(
                    languageService.FormatNumber(rowTotal)))
                .Append("</td></tr>");
        }

        builder.Append("</tbody></table>");
    }

    private string CompileCsv(
        ReportTemplateDefinition template,
        IReadOnlyCollection<IReadOnlyDictionary<string, object?>> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(
            ",",
            template.Columns.Select(column =>
                EscapeCsv(column.Header))));

        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(
                ",",
                template.Columns.Select(column =>
                {
                    row.TryGetValue(column.Field, out var value);
                    return EscapeCsv(FormatValue(value, column));
                })));
        }

        return builder.ToString();
    }

    private string FormatValue(
        object? value,
        ReportColumnDefinition column)
    {
        if (value is null)
        {
            return string.Empty;
        }

        return column.DataType.ToLowerInvariant() switch
        {
            "currency" => languageService.FormatCurrency(
                TryDecimal(value)),
            "number" => languageService.FormatNumber(
                TryDecimal(value),
                column.Format ?? "N2"),
            "date" when value is DateTime date =>
                languageService.FormatDate(
                    date,
                    column.Format ?? "yyyy/MM/dd"),
            _ when value is IFormattable formattable =>
                formattable.ToString(
                    column.Format,
                    CultureInfo.InvariantCulture) ??
                string.Empty,
            _ => value.ToString() ?? string.Empty
        };
    }

    private static decimal Aggregate(
        IReadOnlyCollection<decimal> values,
        string aggregation)
    {
        return aggregation.ToLowerInvariant() switch
        {
            "average" or "avg" =>
                values.Count == 0 ? 0m : values.Average(),
            "count" => values.Count,
            "min" => values.Count == 0 ? 0m : values.Min(),
            "max" => values.Count == 0 ? 0m : values.Max(),
            _ => values.Sum()
        };
    }

    private static decimal TryDecimal(object? value)
    {
        if (value is null)
        {
            return 0m;
        }

        return value is decimal decimalValue
            ? decimalValue
            : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    }

    private static bool IsNumeric(string dataType)
    {
        return dataType.Equals(
                   "number",
                   StringComparison.OrdinalIgnoreCase) ||
               dataType.Equals(
                   "currency",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static string EscapeCsv(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return escaped.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{escaped}\""
            : escaped;
    }

    private static void ValidateTemplate(
        ReportTemplateDefinition template)
    {
        if (string.IsNullOrWhiteSpace(template.Id) ||
            string.IsNullOrWhiteSpace(template.Title))
        {
            throw new InvalidDataException(
                "Report template ID and title are required.");
        }

        if (template.Columns.Count == 0 &&
            template.CrossTab is null)
        {
            throw new InvalidDataException(
                "A report requires columns or a cross-tab definition.");
        }

        if (template.Columns.Any(column =>
                string.IsNullOrWhiteSpace(column.Field) ||
                string.IsNullOrWhiteSpace(column.Header)))
        {
            throw new InvalidDataException(
                "Every report column requires a field and header.");
        }
    }
}
