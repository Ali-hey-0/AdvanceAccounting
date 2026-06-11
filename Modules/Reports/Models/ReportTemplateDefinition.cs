namespace AdvancedAccounting.Modules.Reports.Models;

public sealed class ReportTemplateDefinition
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    public string PageSize { get; set; } = "A4";

    public bool Landscape { get; set; }

    public List<ReportColumnDefinition> Columns { get; set; } = [];

    public ReportCrossTabDefinition? CrossTab { get; set; }

    public List<string> FooterLines { get; set; } = [];
}

public sealed class ReportColumnDefinition
{
    public string Field { get; set; } = string.Empty;

    public string Header { get; set; } = string.Empty;

    public string DataType { get; set; } = "text";

    public string? Format { get; set; }

    public string Alignment { get; set; } = "start";

    public bool IncludeInGrandTotal { get; set; }
}

public sealed class ReportCrossTabDefinition
{
    public string RowField { get; set; } = string.Empty;

    public string ColumnField { get; set; } = string.Empty;

    public string ValueField { get; set; } = string.Empty;

    public string Aggregation { get; set; } = "sum";
}

public sealed class CompiledReport
{
    public required ReportTemplateDefinition Template { get; init; }

    public required string Html { get; init; }

    public required byte[] CsvBytes { get; init; }
}
