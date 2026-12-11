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
/// Dedicated 1:1 ArcGallery showcase for <see cref="Sparkline"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the fallback demo.
/// Showcases Fritsch–Carlson monotone-cubic / linear / step curves, vertical gradient area wash,
/// 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing, interactive pointer and
/// keyboard scrubbing with dimmed future trail, rolling KPI captions, dashed reference line,
/// min/max highlights, floating scrub tooltip pill, and high-density table sparklines.
/// </summary>
public static partial class SparklineDemo
{
    private static readonly DateTime s_today = new(2026, 9, 30);
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    private static readonly PlaygroundChoice[] s_toneChoices =
    [
        new("Accent", "Accent"),
        new("Success", "Success"),
        new("Warning", "Warning"),
        new("Danger", "Danger"),
    ];

    private static readonly PlaygroundChoice[] s_curveChoices =
    [
        new("Smooth", "Smooth"),
        new("Linear", "Linear"),
        new("Step", "Step"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("sparkline", BuildSpec);
    }

    /// <summary>Builds deterministic sparkline series and matching date labels for a given day window.</summary>
    public static (string[] Labels, double[] Values) BuildSeries(int days, double baseline, double swing, int seed, double drift = 0.0)
    {
        days = Math.Max(2, days);
        var start = s_today.AddDays(-(days - 1));
        var labels = new string[days];
        var values = new double[days];
        var rng = new Random(seed);
        for (int i = 0; i < days; i++)
        {
            labels[i] = start.AddDays(i).ToString("MMM d", s_enUs);
            double wave = Math.Sin(i / 6.0 * Math.PI * 2.0) * swing * 0.45;
            double noise = (rng.NextDouble() - 0.5) * swing;
            values[i] = Math.Round(Math.Max(0.1, baseline + wave + drift * i + noise), 1);
        }
        return (labels, values);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Interactive KPI sparklines",
                "Scrub across any sparkline with pointer or keyboard arrows: the crosshair springs between samples, future points dim, and the headline and aside roll live with zero DOM rebuilds. Switch time windows or simulate live ticks to watch the 161-point shared-grid spring morph.",
                _ => new KpiSparklineGridDemo(),
                """
                new Sparkline
                {
                    Label = "Revenue",
                    Value = "$48.2K",
                    Change = "+4.1%",
                    Tone = ChartTone.Success,
                    Curve = ChartCurve.Smooth,
                    Values = revenuePoints,
                    PointLabels = dateLabels,
                    FormatValue = v => $"${v:0.0}K",
                    Width = 0f,
                    Height = 52f,
                    AnimateOnMount = true,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Reference target, extrema & tooltip pill",
                "Combine a dashed reference threshold with Min/Max highlights and an inline floating scrub tooltip for SLA or latency sparklines without a caption header.",
                _ => new ReferenceAndExtremaDemo(),
                """
                new Sparkline
                {
                    Values = latencyMs,
                    PointLabels = hours,
                    Tone = ChartTone.Warning,
                    ReferenceValue = 180.0,
                    ReferenceLabel = "SLA 180 ms",
                    ShowMinMax = true,
                    ShowTooltip = true,
                    FormatValue = v => $"{v:0} ms",
                    Width = 0f,
                    Height = 56f,
                };
                """),
            new ComponentDemoSection(
                "Dense table sparklines",
                "Turn off IsInteractive in dense tables and watchlists to drop tab stops and pointer overhead while keeping cached VectorPath curves and zero idle timers.",
                _ => new DenseTableSparklinesDemo(),
                """
                new Sparkline
                {
                    Values = row.Trend,
                    Tone = row.Positive ? ChartTone.Success : ChartTone.Danger,
                    Width = 96f,
                    Height = 26f,
                    ShowArea = false,
                    ShowEndDot = false,
                    ShowBaseline = false,
                    IsInteractive = false,
                };
                """),
        ],
        [
            new("Values", "IReadOnlyList<double>", "[]", "Ordered numeric points plotted along the horizontal axis."),
            new("Tone", "ChartTone", "Accent", "Semantic tone (Accent, Success, Warning, Danger) for the stroke, area wash, dot, and resting change."),
            new("StrokeColor / Color", "Color?", "null", "Optional explicit color override taking precedence over Tone."),
            new("Curve", "ChartCurve", "Smooth", "Interpolation mode: Smooth (Fritsch–Carlson monotone cubic), Linear, or Step."),
            new("Width", "float", "140", "Fixed width in logical pixels; set to 0 for responsive container width."),
            new("Height", "float", "36", "Plot height in logical pixels (official Arc card sparkline uses 52)."),
            new("StrokeWidth", "float", "2.5", "Line stroke width in logical pixels."),
            new("ShowArea", "bool", "true", "Draws a translucent vertical gradient area wash beneath the curve."),
            new("ShowEndDot", "bool", "true", "Draws a crisp glowing end dot at the latest point (expands into the scrub handle while scrubbing)."),
            new("ShowBaseline", "bool", "true", "Draws the 1 px hairline baseline along the bottom of the plot."),
            new("ShowMinMax", "bool", "false", "Highlights minimum and maximum extrema points along the curve."),
            new("ReferenceValue / ReferenceLabel", "double? / string?", "null", "Optional dashed horizontal target/baseline threshold with an optional compact label."),
            new("Label / Value / Change", "string?", "null", "Optional TKCode.Arc caption header whose headline and aside roll live while scrubbing."),
            new("PointLabels", "IReadOnlyList<string>?", "null", "Optional per-point labels (e.g. dates) shown in the aside or tooltip while scrubbing."),
            new("FormatValue", "Func<double, string>?", "null", "Custom numeric formatter for scrubbed values (defaults to #,##0.###)."),
            new("IsInteractive", "bool", "true", "Enables pointer and keyboard scrubbing; disable in dense tables to remove tab stop and pointer handling."),
            new("ShowTooltip", "bool", "false", "Shows a compact floating value pill above the scrub handle while scrubbing."),
            new("AnimateOnMount", "bool", "false", "Plays the 840 ms pen-stroke left-to-right draw-on reveal on mount under Full motion."),
            new("OnActiveIndexChanged / OnScrubChanged", "Action<int?>? / Action<int?, double?>?", "null", "Live callbacks invoked as pointer or keyboard scrubbing moves between points."),
        ],
        Guidance: "Place a Sparkline beside its current KPI reading so direction and magnitude read at a glance. Use Label/Value/Change for interactive KPI cards, add ReferenceValue and ShowMinMax for SLA telemetry, and disable IsInteractive in high-density data tables.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "Sparkline",
        [
            new PlaygroundKnob("Tone", PlaygroundKnobKind.Choice, "Success", Group: "Appearance", Choices: s_toneChoices),
            new PlaygroundKnob("Curve", PlaygroundKnobKind.Choice, "Smooth", Group: "Appearance", Choices: s_curveChoices),
            new PlaygroundKnob("ShowArea", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowEndDot", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowBaseline", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowMinMax", PlaygroundKnobKind.Switch, false, Group: "Annotations"),
            new PlaygroundKnob("ShowTooltip", PlaygroundKnobKind.Switch, true, Group: "Interaction"),
            new PlaygroundKnob("IsInteractive", PlaygroundKnobKind.Switch, true, Group: "Interaction"),
            new PlaygroundKnob("Width", PlaygroundKnobKind.Number, 240, Group: "Dimensions", Min: 120, Max: 360, Step: 20, IsInteger: true),
            new PlaygroundKnob("Height", PlaygroundKnobKind.Number, 52, Group: "Dimensions", Min: 28, Max: 88, Step: 4, IsInteger: true),
        ],
        (knobs, _) =>
        {
            string toneStr = knobs.TryGetValue("Tone", out var tv) ? Convert.ToString(tv, CultureInfo.InvariantCulture) ?? "Success" : "Success";
            var tone = toneStr switch
            {
                "Success" => ChartTone.Success,
                "Warning" => ChartTone.Warning,
                "Danger" => ChartTone.Danger,
                _ => ChartTone.Accent,
            };
            string curveStr = knobs.TryGetValue("Curve", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            var curve = curveStr switch
            {
                "Linear" => ChartCurve.Linear,
                "Step" => ChartCurve.Step,
                _ => ChartCurve.Smooth,
            };
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showEndDot = !knobs.TryGetValue("ShowEndDot", out var sd) || Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showBaseline = !knobs.TryGetValue("ShowBaseline", out var sb) || Convert.ToBoolean(sb, CultureInfo.InvariantCulture);
            bool showMinMax = knobs.TryGetValue("ShowMinMax", out var smm) && Convert.ToBoolean(smm, CultureInfo.InvariantCulture);
            bool showTooltip = !knobs.TryGetValue("ShowTooltip", out var st) || Convert.ToBoolean(st, CultureInfo.InvariantCulture);
            bool isInteractive = !knobs.TryGetValue("IsInteractive", out var ii) || Convert.ToBoolean(ii, CultureInfo.InvariantCulture);
            float width = knobs.TryGetValue("Width", out var wv) && float.TryParse(Convert.ToString(wv, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out float pw)
                ? pw
                : 240f;
            float height = knobs.TryGetValue("Height", out var hv) && float.TryParse(Convert.ToString(hv, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out float ph)
                ? ph
                : 52f;

            var (labels, values) = BuildSeries(14, 42.0, 12.0, 31, 0.55);
            return new Div
            {
                Class = "inline-flex rounded-panel border border-border bg-surface px-5 py-4 shadow-resting",
                Children =
                [
                    new Sparkline
                    {
                        Label = "Revenue",
                        Value = $"${values[^1]:0.0}K",
                        Change = "+4.1%",
                        Tone = tone,
                        Curve = curve,
                        Values = values,
                        PointLabels = labels,
                        FormatValue = v => $"${v:0.0}K",
                        ShowArea = showArea,
                        ShowEndDot = showEndDot,
                        ShowBaseline = showBaseline,
                        ShowMinMax = showMinMax,
                        ShowTooltip = showTooltip,
                        IsInteractive = isInteractive,
                        Width = width,
                        Height = height,
                        AnimateOnMount = true,
                    },
                ],
            };
        },
        knobs =>
        {
            string toneStr = knobs.TryGetValue("Tone", out var tv) ? Convert.ToString(tv, CultureInfo.InvariantCulture) ?? "Success" : "Success";
            string curveStr = knobs.TryGetValue("Curve", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showEndDot = !knobs.TryGetValue("ShowEndDot", out var sd) || Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showMinMax = knobs.TryGetValue("ShowMinMax", out var smm) && Convert.ToBoolean(smm, CultureInfo.InvariantCulture);
            return $"<Sparkline Label=\"Revenue\" Value=\"$48.2K\" Change=\"+4.1%\" Tone=\"ChartTone.{toneStr}\" Curve=\"ChartCurve.{curveStr}\" ShowArea=\"{(showArea ? "true" : "false")}\" ShowEndDot=\"{(showEndDot ? "true" : "false")}\" ShowMinMax=\"{(showMinMax ? "true" : "false")}\" AnimateOnMount=\"true\" />";
        },
        knobs =>
        {
            string toneStr = knobs.TryGetValue("Tone", out var tv) ? Convert.ToString(tv, CultureInfo.InvariantCulture) ?? "Success" : "Success";
            string curveStr = knobs.TryGetValue("Curve", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showEndDot = !knobs.TryGetValue("ShowEndDot", out var sd) || Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showMinMax = knobs.TryGetValue("ShowMinMax", out var smm) && Convert.ToBoolean(smm, CultureInfo.InvariantCulture);
            return $$"""
                new Sparkline
                {
                    Label = "Revenue",
                    Value = "$48.2K",
                    Change = "+4.1%",
                    Tone = ChartTone.{{toneStr}},
                    Curve = ChartCurve.{{curveStr}},
                    ShowArea = {{(showArea ? "true" : "false")}},
                    ShowEndDot = {{(showEndDot ? "true" : "false")}},
                    ShowMinMax = {{(showMinMax ? "true" : "false")}},
                    Values = values,
                    PointLabels = dateLabels,
                    AnimateOnMount = true,
                };
                """;
        });

    /// <summary>Hero interactive KPI grid demonstrating rolling captions, range spring morphing, and live ticks.</summary>
    public sealed partial class KpiSparklineGridDemo : Component
    {
        private readonly State<int> _days = new(14);
        private readonly State<int> _tick = new(0);
        private readonly State<int> _replayKey = new(0);
        private readonly State<ChartCurve> _curve = new(ChartCurve.Smooth);

        protected override Node Build()
        {
            int days = _days.Value;
            int tick = _tick.Value;
            int replay = _replayKey.Value;
            var curve = _curve.Value;

            var (labels, rev) = BuildSeries(days, 39.0 + tick * 0.4, 9.5, 11 + tick, 0.55);
            var (_, users) = BuildSeries(days, 12.4 + tick * 0.2, 3.2, 23 + tick, 0.18);
            var (_, lat) = BuildSeries(days, 178.0, 26.0, 37 + tick, -0.8);
            var (_, err) = BuildSeries(days, 1.4, 0.9, 53 + tick, 0.04);

            return new Div
            {
                Class = "w-full flex flex-col gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    WindowBtn(7, "7d", days),
                                    WindowBtn(14, "14d", days),
                                    WindowBtn(30, "30d", days),
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    CurveBtn(ChartCurve.Smooth, "Smooth", curve),
                                    CurveBtn(ChartCurve.Linear, "Linear", curve),
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Small,
                                        OnClick = _ => _tick.Value = _tick.Peek() + 1,
                                        Children = [new UIText("Morph data")],
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Ghost,
                                        Size = ControlSize.Small,
                                        OnClick = _ => _replayKey.Value = _replayKey.Peek() + 1,
                                        Children = [new UIText("Replay")],
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
                        Children =
                        [
                            KpiTile($"rev-{replay}", "Revenue", $"${rev[^1]:0.0}K", "+4.1%", ChartTone.Success, curve, rev, labels, v => $"${v:0.0}K"),
                            KpiTile($"usr-{replay}", "Active users", $"{users[^1]:0.0}K", "+8.6%", ChartTone.Accent, curve, users, labels, v => $"{v:0.0}K"),
                            KpiTile($"lat-{replay}", "P95 latency", $"{lat[^1]:0} ms", "−6 ms", ChartTone.Warning, curve, lat, labels, v => $"{v:0} ms"),
                            KpiTile($"err-{replay}", "Error rate", $"{err[^1]:0.0}%", "+0.3 pts", ChartTone.Danger, curve, err, labels, v => $"{v:0.0}%"),
                        ],
                    },
                ],
            };
        }

        private Node WindowBtn(int val, string label, int active) => new ArcButton
        {
            Variant = active == val ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _days.Value = val,
            Children = [new UIText(label)],
        };

        private Node CurveBtn(ChartCurve val, string label, ChartCurve active) => new ArcButton
        {
            Variant = active == val ? ButtonVariant.Primary : ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ => _curve.Value = val,
            Children = [new UIText(label)],
        };

        private static Node KpiTile(
            string key,
            string label,
            string value,
            string change,
            ChartTone tone,
            ChartCurve curve,
            double[] values,
            string[] pointLabels,
            Func<double, string> format) => new Div
        {
            Class = "rounded-panel border border-border bg-surface p-4 shadow-resting",
            Children =
            [
                new Sparkline
                {
                    Key = key,
                    Label = label,
                    Value = value,
                    Change = change,
                    Tone = tone,
                    Curve = curve,
                    Values = values,
                    PointLabels = pointLabels,
                    FormatValue = format,
                    Width = 0f,
                    Height = 52f,
                    ShowArea = true,
                    ShowEndDot = true,
                    ShowBaseline = true,
                    AnimateOnMount = true,
                },
            ],
        };
    }

    /// <summary>Reference line + min/max highlights + floating tooltip pill demo.</summary>
    public sealed partial class ReferenceAndExtremaDemo : Component
    {
        private static readonly double[] s_latency = [142, 158, 151, 169, 194, 182, 164, 148, 136, 154, 176, 189, 168, 152];
        private static readonly string[] s_hours = ["00:00", "02:00", "04:00", "06:00", "08:00", "10:00", "12:00", "14:00", "16:00", "18:00", "20:00", "22:00", "23:00", "Now"];

        protected override Node Build() => new Div
        {
            Class = "w-full rounded-panel border border-border bg-surface p-5 shadow-resting flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText("API gateway latency (24h)") { Class = "text-sm font-medium text-foreground" },
                        new UIText("Hover to inspect · Min 136 ms · Max 194 ms") { Class = "text-xs text-muted tabular-nums" },
                    ],
                },
                new Sparkline
                {
                    Values = s_latency,
                    PointLabels = s_hours,
                    Tone = ChartTone.Warning,
                    ReferenceValue = 180.0,
                    ReferenceLabel = "SLA 180 ms",
                    ShowMinMax = true,
                    ShowTooltip = true,
                    ShowArea = true,
                    ShowEndDot = true,
                    ShowBaseline = true,
                    FormatValue = v => $"{v:0} ms",
                    Width = 0f,
                    Height = 64f,
                },
            ],
        };
    }

    /// <summary>High-density table row sparklines with zero tab stops and zero idle timers.</summary>
    public sealed partial class DenseTableSparklinesDemo : Component
    {
        private readonly record struct TickerRow(string Symbol, string Name, string Price, string Delta, bool Positive, double[] Trend);

        private static readonly TickerRow[] s_rows =
        [
            new("ARCA", "Arc Compute", "$184.40", "+3.2%", true, [171, 174, 173, 177, 179, 178, 181, 184.4]),
            new("NUVA", "Nuva Cloud", "$92.15", "+1.4%", true, [89, 90, 89.5, 91, 90.8, 91.4, 91.9, 92.15]),
            new("KRNL", "Kernel Labs", "$64.80", "−2.1%", false, [68, 67.5, 67.8, 66.9, 66.2, 65.8, 65.1, 64.8]),
            new("VECT", "Vector Mesh", "$219.05", "+5.8%", true, [198, 201, 204, 203, 209, 212, 216, 219.05]),
        ];

        protected override Node Build()
        {
            var items = new NodeList(s_rows.Length);
            foreach (var row in s_rows)
            {
                items.Add(new Div
                {
                    Class = "flex items-center justify-between gap-4 py-2.5 border-b border-border last:border-b-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-[110px]",
                            Children =
                            [
                                new UIText(row.Symbol) { Class = "text-xs font-semibold text-foreground" },
                                new UIText(row.Name) { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Sparkline
                        {
                            Key = "dense-" + row.Symbol,
                            Values = row.Trend,
                            Tone = row.Positive ? ChartTone.Success : ChartTone.Danger,
                            Width = 96f,
                            Height = 26f,
                            ShowArea = false,
                            ShowEndDot = false,
                            ShowBaseline = false,
                            IsInteractive = false,
                        },
                        new Div
                        {
                            Class = "flex flex-col items-end min-w-[72px] tabular-nums",
                            Children =
                            [
                                new UIText(row.Price) { Class = "text-xs font-semibold text-foreground" },
                                new UIText(row.Delta) { Class = row.Positive ? "text-[11px] font-medium text-success" : "text-[11px] font-medium text-danger" },
                            ],
                        },
                    ],
                });
            }

            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface px-5 py-2 shadow-resting",
                Children = items,
            };
        }
    }
}
