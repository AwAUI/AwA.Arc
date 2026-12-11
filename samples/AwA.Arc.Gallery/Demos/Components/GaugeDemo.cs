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
/// Dedicated 1:1 ArcGallery showcase for <see cref="Gauge"/>, featuring the official TKCode.Arc
/// "Disk usage" threshold gauge (Healthy / Filling up / Critical with OKLab color transitions and
/// rolling digits), configurable sweep angles (270°, 220°, 180° semi-circle), threshold color bands,
/// scale ticks, target benchmark marker, needle indicator, custom ranges, telemetry cluster,
/// and interactive Playground.
/// </summary>
public static partial class GaugeDemo
{
    public static readonly GaugeThreshold[] DiskThresholds =
    [
        new(0, GaugeTone.Success, "Healthy"),
        new(60, GaugeTone.Warning, "Filling up"),
        new(85, GaugeTone.Danger, "Critical"),
    ];

    public static readonly GaugeThreshold[] HealthScoreThresholds =
    [
        new(300, GaugeTone.Danger, "At risk"),
        new(520, GaugeTone.Warning, "Fair"),
        new(700, GaugeTone.Success, "Strong"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("gauge", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "Gauge",
            [
                new PlaygroundKnob("Value", PlaygroundKnobKind.Number, 72, Group: "Reading", Min: 0, Max: 100, Step: 1, IsInteger: true),
                new PlaygroundKnob(
                    "SweepAngle",
                    PlaygroundKnobKind.Choice,
                    "270",
                    Group: "Geometry",
                    Choices:
                    [
                        new("270", "270° Arc"),
                        new("220", "220° Dial"),
                        new("180", "180° Semi"),
                    ]),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Thresholds",
                    Group: "Reading",
                    Choices:
                    [
                        new("Thresholds", "Thresholds"),
                        new("Accent", "Accent"),
                        new("Success", "Success"),
                        new("Warning", "Warning"),
                        new("Danger", "Danger"),
                    ]),
                new PlaygroundKnob("ShowThresholdBands", PlaygroundKnobKind.Switch, false, Group: "Overlays"),
                new PlaygroundKnob("ShowTicks", PlaygroundKnobKind.Switch, false, Group: "Overlays"),
                new PlaygroundKnob("ShowNeedle", PlaygroundKnobKind.Switch, false, Group: "Overlays"),
                new PlaygroundKnob("ShowTarget", PlaygroundKnobKind.Switch, false, Group: "Overlays"),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 176, Group: "Geometry", Min: 112, Max: 240, Step: 8, IsInteger: true),
            ],
            (values, _) =>
            {
                int val = KnobInt(values, "Value", 72);
                double sweep = KnobDouble(values, "SweepAngle", 270.0);
                string toneMode = KnobString(values, "Tone", "Thresholds");
                bool showBands = KnobBool(values, "ShowThresholdBands", false);
                bool showTicks = KnobBool(values, "ShowTicks", false);
                bool showNeedle = KnobBool(values, "ShowNeedle", false);
                bool showTarget = KnobBool(values, "ShowTarget", false);
                int size = KnobInt(values, "Size", 176);

                var gauge = new Gauge
                {
                    Value = val,
                    Min = 0,
                    Max = 100,
                    Label = "Disk usage",
                    Detail = $"{Math.Round(val * 5.0):0} of 500 GB",
                    Size = size,
                    SweepAngle = sweep,
                    ShowThresholdBands = showBands,
                    ShowTicks = showTicks,
                    ShowNeedle = showNeedle,
                    Target = showTarget ? 80.0 : null,
                };

                if (toneMode == "Thresholds")
                {
                    gauge.Thresholds = DiskThresholds;
                }
                else
                {
                    gauge.Tone = ParseTone(toneMode);
                }

                return gauge;
            },
            values =>
            {
                int val = KnobInt(values, "Value", 72);
                int sweep = (int)KnobDouble(values, "SweepAngle", 270.0);
                string toneMode = KnobString(values, "Tone", "Thresholds");
                bool showBands = KnobBool(values, "ShowThresholdBands", false);
                bool showTicks = KnobBool(values, "ShowTicks", false);
                bool showNeedle = KnobBool(values, "ShowNeedle", false);
                bool showTarget = KnobBool(values, "ShowTarget", false);
                int size = KnobInt(values, "Size", 176);

                string toneAttr = toneMode == "Thresholds"
                    ? "\n       Thresholds=\"@GaugeDemo.DiskThresholds\""
                    : $"\n       Tone=\"GaugeTone.{toneMode}\"";
                string extras = string.Concat(
                    sweep != 270 ? $"\n       SweepAngle=\"{sweep}\"" : "",
                    showBands ? "\n       ShowThresholdBands=\"true\"" : "",
                    showTicks ? "\n       ShowTicks=\"true\"" : "",
                    showNeedle ? "\n       ShowNeedle=\"true\"" : "",
                    showTarget ? "\n       Target=\"80\"" : "",
                    size != 176 ? $"\n       Size=\"{size}\"" : "");

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <Gauge Value="{0}"
                           Label="Disk usage"
                           Detail="{1} of 500 GB"{2}{3} />
                    """,
                    val,
                    val * 5,
                    toneAttr,
                    extras);
            },
            values =>
            {
                int val = KnobInt(values, "Value", 72);
                int sweep = (int)KnobDouble(values, "SweepAngle", 270.0);
                string toneMode = KnobString(values, "Tone", "Thresholds");
                bool showBands = KnobBool(values, "ShowThresholdBands", false);
                bool showTicks = KnobBool(values, "ShowTicks", false);
                bool showNeedle = KnobBool(values, "ShowNeedle", false);
                bool showTarget = KnobBool(values, "ShowTarget", false);
                int size = KnobInt(values, "Size", 176);

                string toneLine = toneMode == "Thresholds"
                    ? "    Thresholds = [new(0, GaugeTone.Success, \"Healthy\"), new(60, GaugeTone.Warning, \"Filling up\"), new(85, GaugeTone.Danger, \"Critical\")],"
                    : $"    Tone = GaugeTone.{toneMode},";

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new Gauge
                    {{
                        Value = {0},
                        Label = "Disk usage",
                        Detail = "{1} of 500 GB",
                        Size = {2}f,
                        SweepAngle = {3},
                        ShowThresholdBands = {4},
                        ShowTicks = {5},
                        ShowNeedle = {6},{7}
                    {8}
                    }};
                    """,
                    val,
                    val * 5,
                    size,
                    sweep,
                    showBands ? "true" : "false",
                    showTicks ? "true" : "false",
                    showNeedle ? "true" : "false",
                    showTarget ? "\n    Target = 80," : "",
                    toneLine);
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Thresholds & OKLab live sweep",
                    "270° Arc ring gauge with critically-damped first-view reveal, rolling digits, BlurSwap threshold status, and perceptually uniform OKLab color interpolation triggered the instant the moving count crosses a band. Hover anywhere along the arc to inspect scale values.",
                    _ => new InteractiveGaugeHeroDemo(),
                    """
                    new Gauge
                    {
                        Value = 72,
                        Label = "Disk usage",
                        Detail = "360 of 500 GB",
                        Thresholds =
                        [
                            new(0, GaugeTone.Success, "Healthy"),
                            new(60, GaugeTone.Warning, "Filling up"),
                            new(85, GaugeTone.Danger, "Critical"),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Gauge Value="@_value.Value"
                           Label="Disk usage"
                           Detail="360 of 500 GB"
                           Thresholds="@GaugeDemo.DiskThresholds" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Sweep geometry, bands, ticks, target & needle",
                    "Configure SweepAngle for 180° semi-circles, 220° radial dials, or 270° Arc rings, and layer cached threshold zone bands, scale ticks, target benchmark notches, and a precision needle indicator.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-end justify-center gap-8",
                        Children =
                        [
                            new Gauge
                            {
                                Value = 78,
                                Label = "Semi-circle",
                                Detail = "Target 80%",
                                Size = 168f,
                                SweepAngle = 180.0,
                                ShowThresholdBands = true,
                                Target = 80.0,
                                Thresholds = DiskThresholds,
                            },
                            new Gauge
                            {
                                Value = 64,
                                Label = "220° Telemetry",
                                Detail = "With ticks & needle",
                                Size = 168f,
                                SweepAngle = 220.0,
                                ShowThresholdBands = true,
                                ShowTicks = true,
                                ShowNeedle = true,
                                Target = 75.0,
                                Thresholds = DiskThresholds,
                            },
                            new Gauge
                            {
                                Value = 91,
                                Label = "270° Arc ring",
                                Detail = "Critical band",
                                Size = 168f,
                                SweepAngle = 270.0,
                                ShowTicks = true,
                                Target = 85.0,
                                Thresholds = DiskThresholds,
                            },
                        ],
                    },
                    """
                    new Gauge
                    {
                        Value = 64,
                        Label = "220° Telemetry",
                        SweepAngle = 220,
                        ShowThresholdBands = true,
                        ShowTicks = true,
                        ShowNeedle = true,
                        Target = 75,
                        Thresholds = GaugeDemo.DiskThresholds,
                    };
                    """),
                new ComponentDemoSection(
                    "Custom ranges & multi-metric cluster",
                    "Map arbitrary domains (such as 300–850 health scores) to whole percentages or display custom units like ms and GB directly beside the rolling readout.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-8",
                        Children =
                        [
                            new Gauge
                            {
                                Value = 740,
                                Min = 300,
                                Max = 850,
                                Label = "Health score",
                                Detail = "740 of 850",
                                Size = 152f,
                                Thresholds = HealthScoreThresholds,
                            },
                            new Gauge
                            {
                                Value = 42,
                                Max = 100,
                                Label = "CPU",
                                Unit = "%",
                                Size = 144f,
                                Tone = GaugeTone.Success,
                            },
                            new Gauge
                            {
                                Value = 184,
                                Max = 250,
                                Label = "P99 Latency",
                                Detail = "Budget 200 ms",
                                Unit = "ms",
                                Size = 144f,
                                Tone = GaugeTone.Warning,
                                Target = 200,
                            },
                        ],
                    },
                    """
                    new Gauge
                    {
                        Value = 740,
                        Min = 300,
                        Max = 850,
                        Label = "Health score",
                        Detail = "740 of 850",
                        Thresholds = GaugeDemo.HealthScoreThresholds,
                    };
                    """),
            ],
            [
                new("Value", "double", "0", "Current reading clamped between Min and Max; animates with Morph sweep and Smooth counting."),
                new("Min / Minimum", "double", "0", "Lower scale bound."),
                new("Max / Maximum", "double", "100", "Upper scale bound."),
                new("Thresholds", "IList<GaugeThreshold>", "Empty", "Named bands (From, Tone, Label, Color) driving live OKLab ring color and status subtitle."),
                new("Tone", "GaugeTone", "Accent", "Semantic tone (Accent, Success, Warning, Danger) when no threshold band applies."),
                new("Label", "string?", "null", "Primary caption under the dial and accessible meter name."),
                new("Detail", "string?", "null", "Secondary muted caption below Label (e.g. \"360 of 500 GB\")."),
                new("Unit", "string?", "\"%\"", "Baseline-aligned unit suffix; custom units automatically display raw values."),
                new("Size / DialMaxWidth", "float / double", "176", "Dial width in logical pixels."),
                new("StrokeWidth / Thickness", "float", "Scaled (9/100)", "Explicit stroke thickness in pixels; defaults to TKCode.Arc's viewBox-scaled RingThickness (9)."),
                new("SweepAngle", "double", "270", "Radial arc sweep in degrees (180° semi-circle, 220° dial, 270° Arc default, up to 360°)."),
                new("ShowThresholdBands", "bool", "false", "Renders tinted threshold zone segments and boundary notches along the track."),
                new("ShowTicks / TickCount", "bool / int", "false / 10", "Draws cached radial scale ticks along the inner rim plus major threshold ticks."),
                new("Target", "double?", "null", "Optional benchmark value rendered as a crisp notch across the ring."),
                new("ShowNeedle", "bool", "false", "Draws a precision pointer indicator tracking the animated sweep angle."),
                new("FillColor", "Color?", "null", "Optional explicit ring color override."),
                new("AnimateOnMount", "bool", "true", "Plays the critically-damped first-view reveal fill on mount under Full motion."),
            ],
            Guidance: "Pair Gauge with named GaugeThreshold bands whenever a bounded reading has operational limits (disk, CPU, quota, health score) so state communicates through both OKLab color and text.");
    }

    private static GaugeTone ParseTone(string name) => name switch
    {
        "Success" => GaugeTone.Success,
        "Warning" => GaugeTone.Warning,
        "Danger" => GaugeTone.Danger,
        _ => GaugeTone.Accent,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string name, double fallback)
    {
        if (!values.TryGetValue(name, out var v))
        {
            return fallback;
        }
        return v is string s && double.TryParse(s, CultureInfo.InvariantCulture, out double parsed)
            ? parsed
            : Convert.ToDouble(v, CultureInfo.InvariantCulture);
    }

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private sealed partial class InteractiveGaugeHeroDemo : Component
    {
        private readonly State<double> _value = new(72.0);
        private readonly State<int> _replaySeed = new(0);

        protected override Node Build()
        {
            double val = _value.Value;
            int seed = _replaySeed.Value;
            int gb = (int)Math.Round(val * 5.0);

            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new Gauge
                    {
                        Key = $"hero-gauge-{seed}",
                        Value = val,
                        Min = 0,
                        Max = 100,
                        Label = "Disk usage",
                        Detail = $"{gb} of 500 GB",
                        Thresholds = DiskThresholds,
                        Target = 80.0,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            PresetButton("34% Healthy", 34.0),
                            PresetButton("72% Filling up", 72.0),
                            PresetButton("92% Critical", 92.0),
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _replaySeed.Value = _replaySeed.Peek() + 1,
                                Children = [new UIText("Replay reveal")],
                            },
                        ],
                    },
                ],
            };
        }

        private Node PresetButton(string label, double target)
        {
            bool active = Math.Abs(_value.Value - target) < 0.5;
            return new ArcButton
            {
                Size = ControlSize.Small,
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
                OnClick = _ => _value.Value = target,
                Children = [new UIText(label)],
            };
        }
    }
}
