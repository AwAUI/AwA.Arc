using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="Ridgeline"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the batch fallback.
/// Mirrors <c>DistributionsByMonth.axaml</c> and <c>Untinted.axaml</c> from official <c>TKCode.Arc.Gallery</c>.
/// </summary>
public static partial class RidgelineDemo
{
    private static readonly string[] s_months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    public static readonly RidgelineSeries[] ZurichHighs = BuildSeasonalHighs([3, 5, 10, 14, 19, 22, 25, 24, 20, 14, 8, 4], 3.2, 4);

    public static readonly RidgelineSeries[] LisbonHighs = BuildSeasonalHighs([15, 16, 19, 20, 22, 26, 28, 29, 27, 23, 18, 15], 2.4, 9);

    public static readonly RidgelineSeries[] RegionResponseTimes = BuildBimodalLatencies();

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ridgeline", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Distributions by month",
                "Twelve monthly daily-high distributions shaded by median on a fixed −5°C to 35°C axis. Switch cities to morph every density curve smoothly on a shared 96-point KDE grid; hover or use ↑ / ↓ and ← / → to lift a ridge, inspect its middle half, and read cumulative percentiles.",
                _ => new DistributionsByMonthDemo(),
                """
                new Ridgeline
                {
                    Label = "Daily highs in Zurich",
                    Unit = "°C",
                    DomainMinimum = -5,
                    DomainMaximum = 35,
                    Series = zurichMonths,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Untinted",
                "Disable median tinting when every group shares the same weight and the story is the shape itself — here three regional response-time distributions whose slow tail forms a distinct second hump.",
                _ => new UntintedDemo(),
                """
                new Ridgeline
                {
                    Label = "Response time by region",
                    IsTinted = false,
                    RowHeight = 36,
                    Overlap = 1.8,
                    ValueFormatter = v => $"{v:0} ms",
                    Series = regionResponseTimes,
                };
                """),
            new ComponentDemoSection(
                "Overlap, bandwidth & median guides",
                "Tune vertical overlap, toggle median reference lines, or override Silverman's rule-of-thumb bandwidth manually to inspect fine multimodal structure.",
                _ => new OverlapAndBandwidthDemo(),
                """
                new Ridgeline
                {
                    Title = "API latency distributions",
                    Overlap = 2.4,
                    ShowMedian = true,
                    ValueFormatter = v => $"{v:0} ms",
                    Series = regionResponseTimes,
                };
                """),
        ],
        [
            new("Series", "IReadOnlyList<RidgelineSeries>", "[]", "Groups of raw observations drawn top-to-bottom as Gaussian kernel density curves."),
            new("Label", "string?", "null", "Accessible chart label (e.g. \"Daily highs in Zurich\"). Falls back to Title."),
            new("Unit", "string?", "null", "Optional unit suffix appended after default formatted values (e.g. \"°C\")."),
            new("ValueFormatter / FormatValue", "Func<double, string>?", "null", "Custom formatter for axis ticks, tooltip readouts, and accessible summaries."),
            new("DomainMinimum / DomainMaximum", "double", "NaN (auto)", "Fixed value-axis bounds. Fixing the domain keeps the axis steady across dataset morphs."),
            new("Overlap", "double", "2.4", "How far the tallest density peak rises into rows above, in row-height units."),
            new("RowHeight", "double", "30", "Vertical spacing per row in logical pixels."),
            new("Bandwidth", "double?", "Auto (Silverman)", "Manual Gaussian kernel bandwidth in value units; null computes Silverman's rule per series."),
            new("IsTinted", "bool", "true", "Shades each ridge by its median in OKLab and shows the right-aligned 5-swatch median scale."),
            new("ShowMedian", "bool", "true", "Draws the vertical median marker on resting and lifted ridges."),
            new("ActiveId", "string?", "null", "Optional controlled id of the lifted ridge."),
            new("Lift", "double", "6", "Upward elevation offset in pixels for the hovered or keyboard-selected lens ridge."),
            new("EmptyLabel", "string", "\"No data yet\"", "Centered placeholder shown when no series contain finite observations."),
            new("OnActiveChanged", "Action<string?, RidgelineSeries?>?", "null", "Invoked when the active/lifted ridge changes."),
        ],
        Guidance: "Use Ridgeline when comparing the shape, skew, and multimodality of four or more distributions on a common numeric scale. Keep DomainMinimum and DomainMaximum fixed whenever users switch datasets so curves morph in place against a steady axis.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "Ridgeline",
        [
            new PlaygroundKnob("City", PlaygroundKnobKind.Choice, "Zurich", Group: "Data", Choices: [new("Zurich", "Zurich"), new("Lisbon", "Lisbon")]),
            new PlaygroundKnob("Overlap", PlaygroundKnobKind.Number, 2.4, Group: "Layout", Min: 1.0, Max: 3.4, Step: 0.2),
            new PlaygroundKnob("RowHeight", PlaygroundKnobKind.Number, 30.0, Group: "Layout", Min: 20, Max: 44, Step: 2, IsInteger: true),
            new PlaygroundKnob("IsTinted", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowMedian", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
        ],
        (knobs, _) =>
        {
            string city = knobs.TryGetValue("City", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Zurich" : "Zurich";
            double overlap = knobs.TryGetValue("Overlap", out var ov) ? Convert.ToDouble(ov, CultureInfo.InvariantCulture) : 2.4;
            double rowHeight = knobs.TryGetValue("RowHeight", out var rh) ? Convert.ToDouble(rh, CultureInfo.InvariantCulture) : 30.0;
            bool isTinted = !knobs.TryGetValue("IsTinted", out var it) || Convert.ToBoolean(it, CultureInfo.InvariantCulture);
            bool showMedian = !knobs.TryGetValue("ShowMedian", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);

            return new Div
            {
                Class = "w-full max-w-[580px] rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Ridgeline
                    {
                        Label = $"Daily highs in {city}",
                        Unit = "°C",
                        DomainMinimum = -5,
                        DomainMaximum = 35,
                        Overlap = overlap,
                        RowHeight = rowHeight,
                        IsTinted = isTinted,
                        ShowMedian = showMedian,
                        Series = string.Equals(city, "Lisbon", StringComparison.Ordinal) ? LisbonHighs : ZurichHighs,
                    },
                ],
            };
        },
        knobs =>
        {
            double overlap = knobs.TryGetValue("Overlap", out var ov) ? Convert.ToDouble(ov, CultureInfo.InvariantCulture) : 2.4;
            double rowHeight = knobs.TryGetValue("RowHeight", out var rh) ? Convert.ToDouble(rh, CultureInfo.InvariantCulture) : 30.0;
            bool isTinted = !knobs.TryGetValue("IsTinted", out var it) || Convert.ToBoolean(it, CultureInfo.InvariantCulture);
            bool showMedian = !knobs.TryGetValue("ShowMedian", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<Ridgeline Label=\"Daily highs in Zurich\" Unit=\"°C\" DomainMinimum=\"-5\" DomainMaximum=\"35\" Overlap=\"{overlap:0.#}\" RowHeight=\"{rowHeight:0}\" IsTinted=\"{(isTinted ? "true" : "false")}\" ShowMedian=\"{(showMedian ? "true" : "false")}\" />");
        },
        knobs =>
        {
            string city = knobs.TryGetValue("City", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Zurich" : "Zurich";
            double overlap = knobs.TryGetValue("Overlap", out var ov) ? Convert.ToDouble(ov, CultureInfo.InvariantCulture) : 2.4;
            double rowHeight = knobs.TryGetValue("RowHeight", out var rh) ? Convert.ToDouble(rh, CultureInfo.InvariantCulture) : 30.0;
            bool isTinted = !knobs.TryGetValue("IsTinted", out var it) || Convert.ToBoolean(it, CultureInfo.InvariantCulture);
            bool showMedian = !knobs.TryGetValue("ShowMedian", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new Ridgeline
                {
                    Label = "Daily highs in {{city}}",
                    Unit = "°C",
                    DomainMinimum = -5,
                    DomainMaximum = 35,
                    Overlap = {{overlap:0.#}},
                    RowHeight = {{rowHeight:0}},
                    IsTinted = {{(isTinted ? "true" : "false")}},
                    ShowMedian = {{(showMedian ? "true" : "false")}},
                    Series = {{city.ToLowerInvariant()}}Highs,
                };
                """);
        });

    /// <summary>Exact deterministic Box-Muller seasonal daily highs from official <c>DistributionsByMonth.axaml.cs</c>.</summary>
    private static RidgelineSeries[] BuildSeasonalHighs(double[] means, double spread, int seed)
    {
        var random = new Random(seed);
        double Normal() => Math.Sqrt(-2.0 * Math.Log(1.0 - random.NextDouble())) * Math.Cos(2.0 * Math.PI * random.NextDouble());
        return means.Select((mean, month) => new RidgelineSeries(
            s_months[month].ToLowerInvariant(),
            s_months[month],
            Enumerable.Range(0, 30)
                .Select(_ => Math.Round(mean + Normal() * spread * (month is 0 or 11 ? 1.3 : 1.0), 1))
                .ToArray())).ToArray();
    }

    /// <summary>Exact deterministic bimodal regional response times from official <c>Untinted.axaml.cs</c>.</summary>
    private static RidgelineSeries[] BuildBimodalLatencies()
    {
        var random = new Random(2);
        var specs = new[]
        {
            ("eu", "Europe", 120.0, 30.0),
            ("us", "Americas", 160.0, 45.0),
            ("ap", "Asia Pacific", 210.0, 70.0),
        };
        return specs.Select(spec => new RidgelineSeries(
            spec.Item1,
            spec.Item2,
            Enumerable.Range(0, 80)
                .Select(i => spec.Item3 + (random.NextDouble() - 0.5) * spec.Item4 + (i % 9 == 0 ? spec.Item4 * 1.6 : 0.0))
                .ToArray())).ToArray();
    }

    /// <summary>Official ArcGallery hero demo: Zurich vs Lisbon 12-month daily high morphing.</summary>
    public sealed partial class DistributionsByMonthDemo : Component
    {
        private readonly State<string> _city = new("Zurich");

        protected override Node Build()
        {
            bool isLisbon = string.Equals(_city.Value, "Lisbon", StringComparison.Ordinal);
            var series = isLisbon ? LisbonHighs : ZurichHighs;

            return new Div
            {
                Class = "flex w-full max-w-[580px] flex-col gap-4 rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Ridgeline
                    {
                        Label = isLisbon ? "Daily highs in Lisbon" : "Daily highs in Zurich",
                        Unit = "°C",
                        DomainMinimum = -5,
                        DomainMaximum = 35,
                        Series = series,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = !isLisbon ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _city.Value = "Zurich",
                                Children = [new UIText("Zurich")],
                            },
                            new ArcButton
                            {
                                Variant = isLisbon ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _city.Value = "Lisbon",
                                Children = [new UIText("Lisbon")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    /// <summary>Official ArcGallery secondary demo: untinted bimodal regional response times.</summary>
    public sealed partial class UntintedDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[580px] flex-col rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new Ridgeline
                {
                    Label = "Response time by region",
                    IsTinted = false,
                    RowHeight = 36,
                    Overlap = 1.8,
                    ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"{v:0} ms"),
                    Series = RegionResponseTimes,
                },
            ],
        };
    }

    /// <summary>Interactive overlap, bandwidth, and median guide tuning demo.</summary>
    public sealed partial class OverlapAndBandwidthDemo : Component
    {
        private readonly State<string> _overlap = new("2.4");
        private readonly State<string> _bandwidth = new("auto");
        private readonly State<bool> _showMedian = new(true);

        protected override Node Build()
        {
            double ov = double.TryParse(_overlap.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedOv) ? parsedOv : 2.4;
            double? bw = _bandwidth.Value switch
            {
                "sharp" => 8.0,
                "smooth" => 26.0,
                _ => null,
            };

            return new Div
            {
                Class = "flex w-full max-w-[580px] flex-col gap-4 rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _overlap.Value,
                                ValueChanged = v => _overlap.Value = v,
                                Options = [new("1.2", "Spaced"), new("1.8", "Balanced"), new("2.4", "Joyplot")],
                            },
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _bandwidth.Value,
                                ValueChanged = v => _bandwidth.Value = v,
                                Options = [new("sharp", "Sharp"), new("auto", "Silverman"), new("smooth", "Smooth")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _showMedian.Value = !_showMedian.Value,
                                Children = [new UIText(_showMedian.Value ? "Medians: On" : "Medians: Off")],
                            },
                        ],
                    },
                    new Ridgeline
                    {
                        Label = "Regional latency density",
                        Overlap = ov,
                        RowHeight = 34,
                        Bandwidth = bw,
                        ShowMedian = _showMedian.Value,
                        ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"{v:0} ms"),
                        Series = RegionResponseTimes,
                    },
                ],
            };
        }
    }
}
