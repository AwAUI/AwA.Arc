using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class HeatmapDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("heatmap", BuildSpec);

    private static readonly string[] s_days = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
    private static readonly string[] s_services = ["API", "Auth", "Billing", "Search"];
    private static readonly IReadOnlyList<double?>[] s_latency =
    [
        [42.0, 48.0, 55.0, 61.0, 58.0, 31.0, 29.0],
        [18.0, 19.0, 21.0, 24.0, 22.0, 15.0, 14.0],
        [74.0, 88.0, 92.0, 110.0, 95.0, null, 45.0],
        [33.0, 37.0, 41.0, 49.0, 44.0, 28.0, 26.0],
    ];

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Service latency matrix",
                "Generic 2D category heatmap with sequential scale, explicit missing cells, contrast-aware cell labels, interactive legend bands, and SVG/PNG export.",
                toasts => new Heatmap
                {
                    Class = "w-full",
                    Title = "P95 Latency (ms)",
                    Description = "Weekly distribution across core services (Saturday Billing missing).",
                    XLabels = s_days,
                    YLabels = s_services,
                    Values = s_latency,
                    ColorScale = HeatmapColorScale.Sequential,
                    ShowCellValues = true,
                    FormatValue = v => $"{v:0}",
                    OnCellSelected = info => toasts.Show(new ToastOptions
                    {
                        Title = $"{info.RowLabel} · {info.ColumnLabel}",
                        Description = info.Value is null ? "No data" : $"{info.Value:0} ms",
                        DurationMs = 1800,
                    }),
                },
                """
                new Heatmap
                {
                    Title = "P95 Latency (ms)",
                    XLabels = ["Mon", "Tue", "Wed", "Thu", "Fri"],
                    YLabels = ["API", "Auth", "Billing"],
                    Values = matrix,
                    ColorScale = HeatmapColorScale.Sequential,
                    ShowCellValues = true,
                };
                """,
                IsHero: true),
            new(
                "Diverging variance scale",
                "Highlight positive and negative variance symmetrically around CenterValue = 0.",
                _ => new Heatmap
                {
                    Class = "w-full",
                    Title = "Budget Variance (%)",
                    XLabels = ["Q1", "Q2", "Q3", "Q4"],
                    YLabels = ["R&D", "Cloud", "Sales"],
                    Values =
                    [
                        [-6.2, 2.4, 4.1, -1.5],
                        [8.5, 5.0, -3.2, -7.4],
                        [1.2, -4.8, 3.6, 6.9],
                    ],
                    ColorScale = HeatmapColorScale.Diverging,
                    CenterValue = 0.0,
                    ShowCellValues = true,
                    FormatValue = v => $"{v:+0.0;-0.0;0}%",
                },
                """
                new Heatmap
                {
                    ColorScale = HeatmapColorScale.Diverging,
                    CenterValue = 0.0,
                    ShowCellValues = true,
                    FormatValue = v => $"{v:+0.0;-0.0;0}%",
                };
                """),
        ],
        [
            new("XLabels / YLabels", "IReadOnlyList<string>", "[]", "Column and row category labels."),
            new("Values", "IReadOnlyList<IReadOnlyList<double?>>?", "null", "Dense 2D matrix values (null/NaN render as missing)."),
            new("Cells", "IReadOnlyList<HeatmapCell>?", "null", "Sparse cell overrides."),
            new("ColorScale", "HeatmapColorScale", "Sequential", "Sequential, Diverging, or OKLCH ThemePalette."),
            new("ShowCellValues", "bool", "false", "Draws formatted values inside cells with contrast-aware ink."),
            new("ShowLegend / ShowTooltip", "bool", "true", "Enables interactive legend band filtering and hover tooltip."),
        ]);
}
