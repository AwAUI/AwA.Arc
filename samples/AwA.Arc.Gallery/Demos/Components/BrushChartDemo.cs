using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="BrushChart"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the Track 3 fallback.
/// Demonstrates dense single-series density crossfading, event annotations, quick range presets,
/// multi-series monotone cubic / linear modes, and 10,000-point pixel-bucket decimation.
/// </summary>
public static partial class BrushChartDemo
{
    private static readonly DateTimeOffset s_origin = new(2025, 10, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly BrushTimePreset[] s_defaultPresets =
    [
        BrushTimePreset.Days(14),
        BrushTimePreset.Days(30),
        BrushTimePreset.Days(90),
        BrushTimePreset.Months(6),
        BrushTimePreset.All(),
    ];

    private static readonly PlaygroundChoice[] s_curveChoices =
    [
        new("Smooth", "Smooth (Monotone)"),
        new("Linear", "Linear"),
    ];

    private static readonly PlaygroundChoice[] s_datasetChoices =
    [
        new("Single365", "Daily Users (365d)"),
        new("MultiLatency", "Multi-Series Latency"),
        new("HighDensity10k", "10,000-pt Telemetry"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("brush-chart", BuildSpec);
    }

    /// <summary>Builds a deterministic 365-day active-user dataset with realistic weekly cadence and milestones.</summary>
    public static (BrushSeries[] Series, ChartAnnotation[] Annotations) BuildDailyActiveUsersData(int days = 365)
    {
        var rng = new Random(4207);
        var pts = new List<BrushPoint>(days);
        double level = 4_200.0;
        for (int i = 0; i < days; i++)
        {
            var d = s_origin.AddDays(i);
            double weekly = Math.Sin(i / 7.0 * Math.PI * 2.0) * 420.0;
            double seasonal = Math.Sin(i / 90.0 * Math.PI * 2.0) * 580.0;
            double stepBoost = (i >= 85 ? 1_450.0 : 0.0) + (i >= 210 ? 1_900.0 : 0.0);
            double spike = i == 88 ? 2_200.0 : (i == 214 ? 2_600.0 : (i == 305 ? -950.0 : 0.0));
            level += 9.5 + (rng.NextDouble() - 0.48) * 140.0;
            double val = Math.Max(900.0, Math.Round(level + weekly + seasonal + stepBoost + spike + (rng.NextDouble() - 0.5) * 680.0));
            pts.Add(new BrushPoint(d, val));
        }

        var annotations = new[]
        {
            new ChartAnnotation(s_origin.AddDays(85), "v2.0 launch", "Redesigned onboarding lifted daily signups by 34%."),
            new ChartAnnotation(s_origin.AddDays(160), "EU region", "Frankfurt cluster cut European p95 latency in half."),
            new ChartAnnotation(s_origin.AddDays(210), "Mobile app", "iOS & Android launch drove sustained weekend traffic."),
            new ChartAnnotation(s_origin.AddDays(305), "CDN maintenance", "Scheduled edge cutover window."),
        };

        return ([new BrushSeries("Daily active users", pts)], annotations);
    }

    /// <summary>Builds a multi-series API latency percentile dataset (P99 / P95 / P50).</summary>
    public static (BrushSeries[] Series, ChartAnnotation[] Annotations) BuildLatencySeriesData(int days = 120)
    {
        var rng = new Random(9012);
        var p99 = new List<BrushPoint>(days);
        var p95 = new List<BrushPoint>(days);
        var p50 = new List<BrushPoint>(days);

        for (int i = 0; i < days; i++)
        {
            var d = s_origin.AddDays(i);
            double wave = Math.Sin(i * 0.22) * 8.0 + Math.Cos(i * 0.09) * 5.0;
            double incident = i is >= 46 and <= 49 ? 36.0 - Math.Abs(i - 47.5) * 9.0 : 0.0;
            double afterCache = i >= 82 ? -11.0 : 0.0;

            double v50 = Math.Max(6.0, 16.0 + wave * 0.35 + afterCache * 0.25 + (rng.NextDouble() - 0.5) * 3.0);
            double v95 = Math.Max(v50 + 6.0, 34.0 + wave * 0.8 + incident * 0.55 + afterCache * 0.6 + (rng.NextDouble() - 0.5) * 6.0);
            double v99 = Math.Max(v95 + 8.0, 56.0 + wave * 1.25 + incident + afterCache + (rng.NextDouble() - 0.5) * 11.0);

            p50.Add(new BrushPoint(d, Math.Round(v50, 1)));
            p95.Add(new BrushPoint(d, Math.Round(v95, 1)));
            p99.Add(new BrushPoint(d, Math.Round(v99, 1)));
        }

        var annotations = new[]
        {
            new ChartAnnotation(s_origin.AddDays(47), "Failover drill", "Primary region drained for 40 minutes."),
            new ChartAnnotation(s_origin.AddDays(82), "Edge cache v3", "Reduced tail latency across global PoPs."),
        };

        return ([new BrushSeries("P99", p99), new BrushSeries("P95", p95), new BrushSeries("P50", p50)], annotations);
    }

    /// <summary>Builds a 10,000-point high-frequency telemetry stream with sharp spikes for min/max decimation testing.</summary>
    public static (BrushSeries[] Series, ChartAnnotation[] Annotations) BuildHighDensityData(int pointCount = 10_000)
    {
        var rng = new Random(1337);
        var pts = new List<BrushPoint>(pointCount);
        var start = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        for (int i = 0; i < pointCount; i++)
        {
            var d = start.AddMinutes(i * 5);
            double baseVal = 48.0 + Math.Sin(i * 0.008) * 16.0 + Math.Sin(i * 0.065) * 7.0;
            double noise = (rng.NextDouble() - 0.5) * 9.0;
            double burst = (i == 2400 || i == 6150 || i == 8420) ? 58.0 : 0.0;
            pts.Add(new BrushPoint(d, Math.Max(4.0, baseVal + noise + burst)));
        }

        var annotations = new[]
        {
            new ChartAnnotation(start.AddMinutes(2400 * 5), "Traffic surge", "Flash sale peak captured intact by min/max decimation."),
            new ChartAnnotation(start.AddMinutes(6150 * 5), "Autoscaler step", "Cluster scaled from 12 to 24 nodes."),
        };

        return ([new BrushSeries("CPU %", pts)], annotations);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Daily active users with density crossfade",
                "Drag the overview window to pan, drag the raised grip handles to resize, click empty track to recenter, scroll to zoom anchored at the cursor, or pick a quick time-range preset. Zoomed out, a 7-day moving average and its low-to-high band crossfade smoothly over the raw line; zoom in to inspect every daily spike and event marker.",
                _ => new DailyActiveUsersDemo(),
                """
                new BrushChart
                {
                    Title = "Daily active users",
                    Unit = "users",
                    Series = [new BrushSeries("Daily active users", dailyPoints)],
                    Annotations =
                    [
                        new ChartAnnotation(launchDate, "v2.0 launch", "Redesigned onboarding lifted daily signups by 34%."),
                        new ChartAnnotation(mobileDate, "Mobile app", "iOS & Android launch drove sustained weekend traffic."),
                    ],
                    Presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.Days(90), BrushTimePreset.All()],
                    OnRangeChanged = range => UpdateSelection(range),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Multi-series latency percentiles & curve modes",
                "Compare multiple correlated series with monotone cubic Hermite curves or crisp linear segments, dynamic spring-rescaling Y-axis nice ticks, and multi-row focus tooltips.",
                _ => new MultiSeriesLatencyDemo(),
                """
                new BrushChart
                {
                    Title = "API latency percentiles (ms)",
                    Unit = "ms",
                    CurveMode = BrushCurveMode.Smooth,
                    ShowArea = true,
                    InitialStartFraction = 0.25,
                    InitialEndFraction = 0.85,
                    Series = [new BrushSeries("P99", p99), new BrushSeries("P95", p95), new BrushSeries("P50", p50)],
                    Annotations = [new ChartAnnotation(failoverDate, "Failover drill")],
                };
                """),
            new ComponentDemoSection(
                "10,000-point telemetry with pixel-bucket decimation",
                "Pixel-bucket min/max decimation caps rendered vertices to at most 2× plot width while preserving every burst and trough — dragging, handle resizing, and wheel zooming stay locked at 60 fps with zero per-frame DOM rebuilds.",
                _ => new HighDensityTelemetryDemo(),
                """
                new BrushChart
                {
                    Title = "Cluster CPU telemetry (10,000 samples)",
                    Unit = "%",
                    EnableDensitySmoothing = false,
                    Series = [new BrushSeries("CPU %", tenThousandPoints)],
                    Annotations = annotations,
                };
                """),
        ],
        [
            new("Series", "IReadOnlyList<BrushSeries>", "[]", "One or more timestamped numeric series rendered in both focus and overview canvases."),
            new("Annotations", "IReadOnlyList<ChartAnnotation>?", "null", "Vertical event markers with collision-free inline labels and hover callout cards."),
            new("Range", "ChartTimeRange?", "null", "Optional controlled visible time range; updates glide smoothly on a spring."),
            new("MinSpan", "TimeSpan?", "Auto (7d / 4%)", "Smallest allowed window span during handle resize, wheel zoom, or keyboard narrowing."),
            new("InitialStartFraction / InitialEndFraction", "double", "0.0 / 1.0", "Initial normalized brush window fractions in [0..1]."),
            new("Presets", "IReadOnlyList<BrushTimePreset>?", "null", "Optional quick time-range buttons (e.g. 14D, 30D, 90D, All) in the header."),
            new("CurveMode", "BrushCurveMode", "Smooth", "Monotone cubic Bezier curves (never overshoots) or crisp Linear segments."),
            new("ShowArea", "bool", "true", "Draws vertical gradient area washes beneath series curves."),
            new("ShowGrid", "bool", "true", "Draws horizontal nice-tick Y-axis gridlines behind the plot."),
            new("ShowOverview", "bool", "true", "Shows the interactive overview minimap brush strip below the date axis."),
            new("EnableDensitySmoothing", "bool", "true", "Crossfades a 7-point average and low-to-high band when zoomed far out on dense single-series data."),
            new("EnableWheelZoom", "bool", "true", "Enables cursor-anchored mouse-wheel zoom and Shift+Wheel / horizontal scroll panning."),
            new("PlotHeight / Height", "float", "240", "Focus plot height in logical pixels."),
            new("OverviewHeight", "float", "52", "Overview minimap strip height in logical pixels."),
            new("Unit", "string?", "null", "Optional unit appended to tooltip values and screen-reader announcements."),
            new("OnRangeChanged", "Action<ChartTimeRange>?", "null", "Invoked when the visible window changes via drag, resize, wheel, preset, reset, or keyboard."),
        ],
        Guidance: "Use BrushChart for dense time series spanning weeks, months, or thousands of telemetry points where users need both global context and local detail. Pair with quick Presets for common lookbacks and Annotations to explain step changes or incidents.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "BrushChart",
        [
            new PlaygroundKnob("Dataset", PlaygroundKnobKind.Choice, "Single365", Group: "Data", Choices: s_datasetChoices),
            new PlaygroundKnob("CurveMode", PlaygroundKnobKind.Choice, "Smooth", Group: "Appearance", Choices: s_curveChoices),
            new PlaygroundKnob("ShowArea", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowGrid", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowOverview", PlaygroundKnobKind.Switch, true, Group: "Layout"),
            new PlaygroundKnob("EnableDensitySmoothing", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
        ],
        (knobs, _) =>
        {
            string ds = knobs.TryGetValue("Dataset", out var dv) ? Convert.ToString(dv, CultureInfo.InvariantCulture) ?? "Single365" : "Single365";
            string curveStr = knobs.TryGetValue("CurveMode", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            var curve = curveStr == "Linear" ? BrushCurveMode.Linear : BrushCurveMode.Smooth;
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool showOverview = !knobs.TryGetValue("ShowOverview", out var so) || Convert.ToBoolean(so, CultureInfo.InvariantCulture);
            bool density = !knobs.TryGetValue("EnableDensitySmoothing", out var dn) || Convert.ToBoolean(dn, CultureInfo.InvariantCulture);

            var (series, annotations, title, unit) = ds switch
            {
                "MultiLatency" => BuildWithMeta(BuildLatencySeriesData(), "API latency percentiles", "ms"),
                "HighDensity10k" => BuildWithMeta(BuildHighDensityData(), "Cluster CPU telemetry (10k pts)", "%"),
                _ => BuildWithMeta(BuildDailyActiveUsersData(), "Daily active users", "users"),
            };

            return new BrushChart
            {
                Title = title,
                Unit = unit,
                Series = series,
                Annotations = annotations,
                Presets = s_defaultPresets,
                CurveMode = curve,
                ShowArea = showArea,
                ShowGrid = showGrid,
                ShowOverview = showOverview,
                EnableDensitySmoothing = density,
            };
        },
        knobs =>
        {
            string curveStr = knobs.TryGetValue("CurveMode", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool showOverview = !knobs.TryGetValue("ShowOverview", out var so) || Convert.ToBoolean(so, CultureInfo.InvariantCulture);
            bool density = !knobs.TryGetValue("EnableDensitySmoothing", out var dn) || Convert.ToBoolean(dn, CultureInfo.InvariantCulture);
            return $"<BrushChart Title=\"Daily active users\" Unit=\"users\" CurveMode=\"BrushCurveMode.{curveStr}\" ShowArea=\"{(showArea ? "true" : "false")}\" ShowGrid=\"{(showGrid ? "true" : "false")}\" ShowOverview=\"{(showOverview ? "true" : "false")}\" EnableDensitySmoothing=\"{(density ? "true" : "false")}\" />";
        },
        knobs =>
        {
            string curveStr = knobs.TryGetValue("CurveMode", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool showOverview = !knobs.TryGetValue("ShowOverview", out var so) || Convert.ToBoolean(so, CultureInfo.InvariantCulture);
            bool density = !knobs.TryGetValue("EnableDensitySmoothing", out var dn) || Convert.ToBoolean(dn, CultureInfo.InvariantCulture);
            return $$"""
                new BrushChart
                {
                    Title = "Daily active users",
                    Unit = "users",
                    CurveMode = BrushCurveMode.{{curveStr}},
                    ShowArea = {{(showArea ? "true" : "false")}},
                    ShowGrid = {{(showGrid ? "true" : "false")}},
                    ShowOverview = {{(showOverview ? "true" : "false")}},
                    EnableDensitySmoothing = {{(density ? "true" : "false")}},
                    Series = series,
                    Annotations = annotations,
                    Presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.Days(90), BrushTimePreset.All()],
                };
                """;
        });

    private static (BrushSeries[] Series, ChartAnnotation[] Annotations, string Title, string Unit) BuildWithMeta(
        (BrushSeries[] Series, ChartAnnotation[] Annotations) data,
        string title,
        string unit) => (data.Series, data.Annotations, title, unit);

    public sealed partial class DailyActiveUsersDemo : Component
    {
        private static readonly (BrushSeries[] Series, ChartAnnotation[] Annotations) s_data = BuildDailyActiveUsersData();
        private readonly State<string> _rangeSummary = new("Showing full 365-day history · drag overview, resize handles, or scroll to zoom");

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full flex-col gap-2.5",
                Children =
                [
                    new BrushChart
                    {
                        Title = "Daily active users",
                        Description = _rangeSummary.Value,
                        Unit = "users",
                        Series = s_data.Series,
                        Annotations = s_data.Annotations,
                        Presets = s_defaultPresets,
                        OnRangeChanged = r => _rangeSummary.Value = $"{r.Start:MMM d, yyyy} – {r.End:MMM d, yyyy} ({Math.Max(1, (int)Math.Round(r.Span.TotalDays))} days)",
                    },
                ],
            };
        }
    }

    public sealed partial class MultiSeriesLatencyDemo : Component
    {
        private static readonly (BrushSeries[] Series, ChartAnnotation[] Annotations) s_data = BuildLatencySeriesData();
        private readonly State<BrushCurveMode> _curveMode = new(BrushCurveMode.Smooth);
        private readonly State<bool> _showArea = new(true);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = _curveMode.Value == BrushCurveMode.Smooth ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                                OnClick = _ => _curveMode.Value = BrushCurveMode.Smooth,
                                Children = [new UIText("Smooth")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = _curveMode.Value == BrushCurveMode.Linear ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                                OnClick = _ => _curveMode.Value = BrushCurveMode.Linear,
                                Children = [new UIText("Linear")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _showArea.Value = !_showArea.Value,
                                Children = [new UIText(_showArea.Value ? "Area: On" : "Area: Off")],
                            },
                        ],
                    },
                    new BrushChart
                    {
                        Title = "API latency percentiles (ms)",
                        Description = "Multi-series monotone cubic curves · focused on days 30–102",
                        Unit = "ms",
                        CurveMode = _curveMode.Value,
                        ShowArea = _showArea.Value,
                        InitialStartFraction = 0.25,
                        InitialEndFraction = 0.85,
                        Series = s_data.Series,
                        Annotations = s_data.Annotations,
                        Presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.Days(60), BrushTimePreset.All()],
                    },
                ],
            };
        }
    }

    public sealed partial class HighDensityTelemetryDemo : Component
    {
        private static readonly (BrushSeries[] Series, ChartAnnotation[] Annotations) s_data = BuildHighDensityData();

        protected override Node Build()
        {
            return new BrushChart
            {
                Title = "Cluster CPU telemetry (10,000 samples)",
                Description = "Pixel-bucket min/max decimation keeps every spike intact at 60 fps",
                Unit = "%",
                EnableDensitySmoothing = false,
                InitialStartFraction = 0.15,
                InitialEndFraction = 0.75,
                Series = s_data.Series,
                Annotations = s_data.Annotations,
                Presets = [BrushTimePreset.Days(3, "3D"), BrushTimePreset.Days(7, "7D"), BrushTimePreset.Days(14, "14D"), BrushTimePreset.All()],
            };
        }
    }
}
