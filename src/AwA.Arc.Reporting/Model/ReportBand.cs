using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Reporting;

/// <summary>Supported structural band kinds in a band-based report.</summary>
public enum ReportBandKind
{
    ReportHeader = 0,
    PageHeader = 1,
    GroupHeader = 2,
    Detail = 3,
    GroupFooter = 4,
    PageFooter = 5,
    ReportFooter = 6,
    Subreport = 7,
    CrossTab = 8,
}

/// <summary>Aggregation function computed inside a <see cref="CrossTabDefinition"/> pivot matrix.</summary>
public enum CrossTabAggregate
{
    Sum = 0,
    Count = 1,
    Avg = 2,
    Min = 3,
    Max = 4,
}

/// <summary>Dynamic row/column/measure pivot matrix configuration for a <see cref="ReportBandKind.CrossTab"/> band.</summary>
public sealed class CrossTabDefinition
{
    public string RowField { get; set; } = string.Empty;
    public string ColumnField { get; set; } = string.Empty;
    public string ValueField { get; set; } = string.Empty;
    public CrossTabAggregate Aggregate { get; set; } = CrossTabAggregate.Sum;
    /// <summary>Optional named sub-dataset key; when empty, aggregates the active band rows.</summary>
    public string? DataKey { get; set; }
    public bool ShowRowTotals { get; set; } = true;
    public bool ShowColumnTotals { get; set; } = true;
    public bool ShowGrandTotal { get; set; } = true;
    public string CornerLabel { get; set; } = string.Empty;
    public string TotalLabel { get; set; } = "Total";
    public string? Format { get; set; }
    public double RowHeaderWidthMm { get; set; } = 36.0;
    public double ColumnWidthMm { get; set; } = 24.0;
    public double RowHeightMm { get; set; } = 7.5;
    public string HeaderBackgroundColor { get; set; } = "#EEF2F7";
    public string TotalBackgroundColor { get; set; } = "#F4F6F9";
    public string BorderColor { get; set; } = "#CBD5E1";
    public double FontSizePt { get; set; } = 8.5;

    public CrossTabDefinition Clone() => new()
    {
        RowField = RowField,
        ColumnField = ColumnField,
        ValueField = ValueField,
        Aggregate = Aggregate,
        DataKey = DataKey,
        ShowRowTotals = ShowRowTotals,
        ShowColumnTotals = ShowColumnTotals,
        ShowGrandTotal = ShowGrandTotal,
        CornerLabel = CornerLabel,
        TotalLabel = TotalLabel,
        Format = Format,
        RowHeaderWidthMm = RowHeaderWidthMm,
        ColumnWidthMm = ColumnWidthMm,
        RowHeightMm = RowHeightMm,
        HeaderBackgroundColor = HeaderBackgroundColor,
        TotalBackgroundColor = TotalBackgroundColor,
        BorderColor = BorderColor,
        FontSizePt = FontSizePt,
    };
}

/// <summary>Horizontal band container within a <see cref="ReportDefinition"/>.</summary>
public sealed class ReportBand
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Name { get; set; } = string.Empty;
    public ReportBandKind Kind { get; set; } = ReportBandKind.Detail;
    public double HeightMm { get; set; } = 12.0;
    public bool Visible { get; set; } = true;
    public bool KeepTogether { get; set; }
    public bool PageBreakBefore { get; set; }
    public bool PageBreakAfter { get; set; }

    // Grouping configuration (used by GroupHeader / GroupFooter)
    public string? GroupExpression { get; set; }
    public int GroupLevel { get; set; }
    public bool RepeatOnEveryPage { get; set; }
    /// <summary>When set, sorts rows by the group key ascending (true) or descending (false); null preserves input order.</summary>
    public bool? SortAscending { get; set; }

    // Visual styling
    public string? BackgroundColor { get; set; }
    public string? BorderColor { get; set; }
    public double BorderWidthMm { get; set; }

    // Child elements
    public List<ReportElement> Elements { get; set; } = new();

    // Subreport band configuration
    public ReportDefinition? SubreportDefinition { get; set; }
    public string? SubreportDataKey { get; set; }

    // CrossTab pivot band configuration
    public CrossTabDefinition? CrossTab { get; set; }

    public ReportBand Clone() => new()
    {
        Id = Id,
        Name = Name,
        Kind = Kind,
        HeightMm = HeightMm,
        Visible = Visible,
        KeepTogether = KeepTogether,
        PageBreakBefore = PageBreakBefore,
        PageBreakAfter = PageBreakAfter,
        GroupExpression = GroupExpression,
        GroupLevel = GroupLevel,
        RepeatOnEveryPage = RepeatOnEveryPage,
        SortAscending = SortAscending,
        BackgroundColor = BackgroundColor,
        BorderColor = BorderColor,
        BorderWidthMm = BorderWidthMm,
        Elements = Elements.Select(static e => e.Clone()).ToList(),
        SubreportDefinition = SubreportDefinition?.Clone(),
        SubreportDataKey = SubreportDataKey,
        CrossTab = CrossTab?.Clone(),
    };
}
