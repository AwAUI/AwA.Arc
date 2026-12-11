using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="RangeHistogramSlider"/>, porting every official
/// ArcGallery demo (<c>PriceFilter.axaml</c>, <c>FreeThumbs.axaml</c>, <c>Disabled.axaml</c>) plus
/// band-drag / live match count showcase, interactive playground, and complete API reference.
/// </summary>
public static partial class RangeHistogramSliderDemo
{
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");

    public static readonly double[] PriceData = BuildPriceData();
    public static readonly double[] LatencyData = BuildLatencyData();
    public static readonly double[] TeamSizeData =
        [3, 4, 5, 5, 6, 8, 8, 9, 12, 14, 15, 15, 18, 22, 24, 26, 30, 34, 38, 41, 44, 48, 55, 60];

    private static double[] BuildPriceData()
    {
        // Exact official ArcGallery PriceFilter.axaml.cs dataset:
        // Two groups of listings: city rooms around $140 and larger homes around $380.
        var random = new Random(7);
        var prices = new double[320];
        for (int i = 0; i < prices.Length; i++)
        {
            double center = i % 3 == 0 ? 380.0 : 140.0;
            double spread = i % 3 == 0 ? 70.0 : 45.0;
            double offset = (random.NextDouble() + random.NextDouble() + random.NextDouble() - 1.5) * spread;
            prices[i] = Math.Clamp(center + offset, 20.0, 600.0);
        }
        return prices;
    }

    private static double[] BuildLatencyData()
    {
        // Exact official ArcGallery FreeThumbs.axaml.cs dataset:
        // A long tail: most requests are quick, a few take far longer.
        var random = new Random(11);
        var times = new double[500];
        for (int i = 0; i < times.Length; i++)
        {
            times[i] = 40.0 - 90.0 * Math.Log(1.0 - random.NextDouble());
        }
        return times;
    }

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("range-histogram-slider", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Price per night",
                "Two thumbs over a live histogram of 320 listings clustered around $140 and $380. Bars inside the range light up and cut cleanly at each thumb; releasing within 9 px of a bar edge settles onto that edge.",
                _ => new PriceFilterDemo(),
                """
                new RangeHistogramSlider
                {
                    Label = "Price per night",
                    Data = prices,
                    Minimum = 0,
                    Maximum = 600,
                    Step = 5,
                    LowerValue = 120,
                    UpperValue = 340,
                    ValueFormatter = v => $"${v:N0}",
                    Class = "max-w-[460px]",
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Bar edges and thumb separation",
                "Turn SnapToBins off when any value on the Step grid is equally valid, and raise MinStepsBetweenThumbs to enforce a minimum window across long-tail distributions.",
                _ => new FreeThumbsDemo(),
                """
                new RangeHistogramSlider
                {
                    Label = "Response time",
                    Data = responseTimes,
                    Bins = 48,
                    SnapToBins = false,
                    MinStepsBetweenThumbs = 20,
                    LowerThumbName = "Fastest response",
                    UpperThumbName = "Slowest response",
                    ValueFormatter = v => $"{v:N0} ms",
                    Class = "max-w-[460px]",
                };
                """),
            new ComponentDemoSection(
                "Band dragging & live match count",
                "Enable AllowBandDrag to pan the entire selected window across the histogram (or hold Shift while dragging the lit band at any time) alongside an inline observation count.",
                _ => new BandDragDemo(),
                """
                new RangeHistogramSlider
                {
                    Label = "Price window",
                    Data = prices,
                    Minimum = 0,
                    Maximum = 600,
                    Step = 5,
                    DefaultLowerValue = 100,
                    DefaultUpperValue = 260,
                    AllowBandDrag = true,
                    ShowMatchCount = true,
                    ValueFormatter = v => $"${v:N0}",
                    Class = "max-w-[460px]",
                };
                """),
            new ComponentDemoSection(
                "Disabled",
                "Disabled keeps the bars and active range legible at half opacity while blocking drag/keyboard interaction and removing both thumbs from the tab order.",
                _ => new DisabledDemo(),
                """
                new RangeHistogramSlider
                {
                    Label = "Team size",
                    Data = teamSizes,
                    Bins = 12,
                    LowerValue = 10,
                    UpperValue = 40,
                    Disabled = true,
                    Class = "max-w-[460px]",
                };
                """),
        ],
        [
            new("Data", "IReadOnlyList<double>", "[]", "Raw numeric observations counted into histogram bars; assign a new list to redraw."),
            new("Label", "string?", "null", "Visible heading label above the histogram; also names the thumbs unless overridden."),
            new("LowerValue / UpperValue", "double?", "null", "Lower and upper range bounds; null defaults to the scale endpoints."),
            new("DefaultLowerValue / DefaultUpperValue", "double?", "null", "Initial uncontrolled lower and upper bounds."),
            new("Minimum / Min", "double?", "null", "Scale start; when null, derived from Data floored and never above 0."),
            new("Maximum / Max", "double?", "null", "Scale end; when null, derived from Data ceiled."),
            new("Step", "double", "1", "Step grid values rest on and arrow keys advance by."),
            new("Bins", "int", "32", "Number of equal-width histogram bars drawn across the scale."),
            new("SnapToBins", "bool", "true", "Settles a released thumb within 9 px of a bar edge onto that bar edge."),
            new("MinStepsBetweenThumbs", "int", "1", "Minimum allowed separation between thumbs, counted in Step increments."),
            new("HistogramHeight", "float", "76", "Height of the histogram chart area in logical pixels."),
            new("ThumbDiameter / TrackThickness / BarGap", "double", "22 / 4 / 2", "Geometry tokens for thumbs, track height, and inter-bar gap."),
            new("ValueFormatter", "Func<double, string>?", "null", "Formats header readouts and spoken accessible value text."),
            new("LowerThumbName / UpperThumbName", "string?", "null", "Accessible names for each thumb (default \"{Label}, minimum/maximum\")."),
            new("AllowBandDrag", "bool", "false", "Allows dragging the active lit band to pan both thumbs together (Shift+drag always works)."),
            new("ShowMatchCount", "bool", "false", "Shows the live matching observation count next to the header readout."),
            new("Disabled", "bool", "false", "Renders at 50% opacity, disables input, and removes both thumbs from tab order."),
            new("RangeChanged", "Action<double, double>?", "null", "Raised on every change during drag, keyboard input, or programmatic update."),
            new("ValueCommitted", "Action<double, double>?", "null", "Raised once when a drag releases or a key commits a range change."),
        ],
        Guidance: "Use RangeHistogramSlider when picking a lower and upper filter over real data so users see where observations cluster before narrowing the range (listing prices, response latencies, team sizes). For a range without backing data, use Slider; for a single precision measurement, use RulerSlider.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "RangeHistogramSlider",
        [
            new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Price per night", Group: "Content"),
            new PlaygroundKnob("Bins", PlaygroundKnobKind.Number, 32d, Group: "Histogram", Min: 8, Max: 48, Step: 4, IsInteger: true),
            new PlaygroundKnob("Step", PlaygroundKnobKind.Number, 5d, Group: "Behavior", Min: 1, Max: 25, Step: 1, IsInteger: true),
            new PlaygroundKnob("MinStepsBetweenThumbs", PlaygroundKnobKind.Number, 1d, Group: "Behavior", Min: 0, Max: 10, Step: 1, IsInteger: true),
            new PlaygroundKnob("SnapToBins", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            new PlaygroundKnob("AllowBandDrag", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
            new PlaygroundKnob("ShowMatchCount", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
            new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
        ],
        (knobs, _) =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Price per night";
            int bins = knobs.TryGetValue("Bins", out var bv) ? Convert.ToInt32(bv, CultureInfo.InvariantCulture) : 32;
            double step = knobs.TryGetValue("Step", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 5.0;
            int minSteps = knobs.TryGetValue("MinStepsBetweenThumbs", out var ms) ? Convert.ToInt32(ms, CultureInfo.InvariantCulture) : 1;
            bool snap = !knobs.TryGetValue("SnapToBins", out var sb) || Convert.ToBoolean(sb, CultureInfo.InvariantCulture);
            bool band = knobs.TryGetValue("AllowBandDrag", out var ab) && Convert.ToBoolean(ab, CultureInfo.InvariantCulture);
            bool count = knobs.TryGetValue("ShowMatchCount", out var sc) && Convert.ToBoolean(sc, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);

            return new PriceFilterDemo
            {
                CustomLabel = label,
                Bins = Math.Clamp(bins, 4, 64),
                Step = Math.Max(1.0, step),
                MinSteps = Math.Max(0, minSteps),
                SnapToBins = snap,
                AllowBandDrag = band,
                ShowMatchCount = count,
                Disabled = disabled,
            };
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Price per night";
            int bins = knobs.TryGetValue("Bins", out var bv) ? Convert.ToInt32(bv, CultureInfo.InvariantCulture) : 32;
            double step = knobs.TryGetValue("Step", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 5.0;
            int minSteps = knobs.TryGetValue("MinStepsBetweenThumbs", out var ms) ? Convert.ToInt32(ms, CultureInfo.InvariantCulture) : 1;
            bool snap = !knobs.TryGetValue("SnapToBins", out var sb) || Convert.ToBoolean(sb, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<RangeHistogramSlider Label=\"{label}\" Minimum=\"0\" Maximum=\"600\" Step=\"{step:0}\" Bins=\"{bins}\" SnapToBins=\"{(snap ? "true" : "false")}\" MinStepsBetweenThumbs=\"{minSteps}\" Disabled=\"{(disabled ? "true" : "false")}\" />");
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Price per night";
            int bins = knobs.TryGetValue("Bins", out var bv) ? Convert.ToInt32(bv, CultureInfo.InvariantCulture) : 32;
            double step = knobs.TryGetValue("Step", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 5.0;
            int minSteps = knobs.TryGetValue("MinStepsBetweenThumbs", out var ms) ? Convert.ToInt32(ms, CultureInfo.InvariantCulture) : 1;
            bool snap = !knobs.TryGetValue("SnapToBins", out var sb) || Convert.ToBoolean(sb, CultureInfo.InvariantCulture);
            bool band = knobs.TryGetValue("AllowBandDrag", out var ab) && Convert.ToBoolean(ab, CultureInfo.InvariantCulture);
            bool count = knobs.TryGetValue("ShowMatchCount", out var sc) && Convert.ToBoolean(sc, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);

            string extra = "";
            if (!snap) extra += "\n    SnapToBins = false,";
            if (minSteps != 1) extra += $"\n    MinStepsBetweenThumbs = {minSteps},";
            if (band) extra += "\n    AllowBandDrag = true,";
            if (count) extra += "\n    ShowMatchCount = true,";
            if (disabled) extra += "\n    Disabled = true,";

            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new RangeHistogramSlider
                {
                    Label = "{{label}}",
                    Data = prices,
                    Minimum = 0,
                    Maximum = 600,
                    Step = {{step:0}},
                    Bins = {{bins}},
                    LowerValue = 120,
                    UpperValue = 340,
                    ValueFormatter = v => $"${v:N0}",{{extra}}
                };
                """);
        });

    private static string FormatDollar(double value) => string.Format(s_culture, "${0:N0}", value);
    private static string FormatMs(double value) => string.Format(s_culture, "{0:N0} ms", value);

    private static int CountMatches(double[] data, double lo, double hi)
    {
        int count = 0;
        for (int i = 0; i < data.Length; i++)
        {
            if (data[i] >= lo && data[i] <= hi) count++;
        }
        return count;
    }

    /// <summary>Official ArcGallery PriceFilter.axaml demo: 320 bimodal listings ($140 &amp; $380).</summary>
    public sealed partial class PriceFilterDemo : Component
    {
        private readonly State<double> _lo = new(120.0);
        private readonly State<double> _hi = new(340.0);
        private readonly State<bool> _committed = new(true);

        public string? CustomLabel { get; set; } = "Price per night";
        public int Bins { get; set; } = 32;
        public double Step { get; set; } = 5.0;
        public int MinSteps { get; set; } = 1;
        public bool SnapToBins { get; set; } = true;
        public bool AllowBandDrag { get; set; }
        public bool ShowMatchCount { get; set; }
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            int matched = CountMatches(PriceData, _lo.Value, _hi.Value);
            string status = _committed.Value
                ? string.Format(s_culture, "{0} of {1} listings match", matched, PriceData.Length)
                : string.Format(s_culture, "Filtering: {0} of {1} listings", matched, PriceData.Length);

            return new Div
            {
                Class = "flex w-full max-w-[460px] flex-col gap-4",
                Children =
                [
                    new RangeHistogramSlider
                    {
                        Label = CustomLabel,
                        Data = PriceData,
                        Minimum = 0,
                        Maximum = 600,
                        Step = Step,
                        Bins = Bins,
                        SnapToBins = SnapToBins,
                        MinStepsBetweenThumbs = MinSteps,
                        LowerValue = _lo.Value,
                        UpperValue = _hi.Value,
                        AllowBandDrag = AllowBandDrag,
                        ShowMatchCount = ShowMatchCount,
                        Disabled = Disabled,
                        ValueFormatter = FormatDollar,
                        RangeChanged = (a, b) =>
                        {
                            _lo.Value = a;
                            _hi.Value = b;
                            _committed.Value = false;
                        },
                        ValueCommitted = (a, b) =>
                        {
                            _lo.Value = a;
                            _hi.Value = b;
                            _committed.Value = true;
                        },
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3",
                        Children =
                        [
                            new UIText(status) { Class = "text-xs tabular-nums text-muted" },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = Disabled,
                                Children = [new UIText("Reset")],
                                OnClick = _ =>
                                {
                                    _lo.Value = 120.0;
                                    _hi.Value = 340.0;
                                    _committed.Value = true;
                                },
                            },
                        ],
                    },
                ],
            };
        }
    }

    /// <summary>Official ArcGallery FreeThumbs.axaml demo: 500 long-tail response times, 48 bins, SnapToBins=false.</summary>
    public sealed partial class FreeThumbsDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[460px] flex-col",
            Children =
            [
                new RangeHistogramSlider
                {
                    Label = "Response time",
                    Data = LatencyData,
                    Bins = 48,
                    SnapToBins = false,
                    MinStepsBetweenThumbs = 20,
                    LowerThumbName = "Fastest response",
                    UpperThumbName = "Slowest response",
                    ValueFormatter = FormatMs,
                },
            ],
        };
    }

    /// <summary>Band drag + inline observation match count showcase.</summary>
    public sealed partial class BandDragDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[460px] flex-col",
            Children =
            [
                new RangeHistogramSlider
                {
                    Label = "Price window",
                    Data = PriceData,
                    Minimum = 0,
                    Maximum = 600,
                    Step = 5,
                    DefaultLowerValue = 100,
                    DefaultUpperValue = 260,
                    AllowBandDrag = true,
                    ShowMatchCount = true,
                    ValueFormatter = FormatDollar,
                },
            ],
        };
    }

    /// <summary>Official ArcGallery Disabled.axaml demo: Team size with 12 bins at half opacity.</summary>
    public sealed partial class DisabledDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[460px] flex-col",
            Children =
            [
                new RangeHistogramSlider
                {
                    Label = "Team size",
                    Data = TeamSizeData,
                    Bins = 12,
                    LowerValue = 10,
                    UpperValue = 40,
                    Disabled = true,
                },
            ],
        };
    }
}
