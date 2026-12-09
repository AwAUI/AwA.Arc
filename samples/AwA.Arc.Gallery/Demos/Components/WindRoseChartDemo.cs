using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="WindRoseChart"/>, porting all 6 official
/// <c>ArcGallery/Demos/AdvancedCharts/WindRoseChart/</c> examples (<c>Meteorological</c>, <c>SectorCounts</c>,
/// <c>CountAxis</c>, <c>CustomBins</c>, <c>Selection</c>, and <c>LiveUpdate</c>) with TKCode.Arc's exact
/// deterministic xorshift64 harbour station dataset, plus compact/empty states, an interactive playground,
/// and full API reference.
/// </summary>
public static partial class WindRoseChartDemo
{
    /// <summary>Hours in each month of a non-leap year.</summary>
    private static readonly int[] s_monthHours = [744, 672, 744, 720, 744, 720, 744, 744, 720, 744, 720, 744];

    /// <summary>Month names cycled by <see cref="LiveUpdateDemo"/>.</summary>
    public static readonly string[] MonthNames =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    private static readonly Lazy<WindObservation[]> s_yearReadings = new(() => Year());
    private static readonly Lazy<WindObservation[]> s_januaryReadings = new(() => Month(0));

    private static readonly SegmentedOption[] s_sectorOptions =
    [
        new("8", "8 sectors"),
        new("16", "16 sectors"),
        new("32", "32 sectors"),
    ];

    private static readonly SegmentedOption[] s_axisOptions =
    [
        new("percent", "Percent of hours"),
        new("count", "Hours"),
    ];

    /// <summary>Custom knots bins from official <c>CustomBins.axaml</c>.</summary>
    public static readonly IReadOnlyList<WindRoseBin> SailingBins =
    [
        new(1, "Light (1–6 kn)", Color.FromRgb(0x7F, 0xC8, 0xB8)),
        new(7, "Moderate (7–16 kn)", Color.FromRgb(0x2A, 0x9D, 0x8F)),
        new(17, "Strong (17–27 kn)", Color.FromRgb(0x1D, 0x5C, 0x7A)),
        new(28, "Gale (28+ kn)", Color.FromRgb(0xE9, 0xA2, 0x3B)),
    ];

    /// <summary>Custom sailing club wide rows from official <c>CustomBins.axaml</c>.</summary>
    public static readonly IReadOnlyList<WindRoseRow> SailingRows =
    [
        new("N", 4, 3, 1, 0),
        new("NE", 6, 5, 1, 0),
        new("E", 3, 2, 0, 0),
        new("SE", 2, 1, 0, 0),
        new("S", 5, 6, 2, 0),
        new("SW", 9, 14, 7, 1),
        new("W", 7, 9, 4, 1),
        new("NW", 4, 4, 2, 0),
    ];

    /// <summary>
    /// Exact 1:1 port of official <c>WindRoseDemoData.Year</c>: 8,760 deterministic hourly readings for a
    /// harbour station where a south-westerly sea wind dominates, a westerly follows, a light north-easterly
    /// land breeze blows at night, and winter brings northerly gusts.
    /// </summary>
    public static WindObservation[] Year(int seed = 2025)
    {
        var all = new List<WindObservation>(8760);
        for (int month = 0; month < 12; month++)
        {
            all.AddRange(Month(month, seed));
        }
        return all.ToArray();
    }

    /// <summary>Exact 1:1 port of official <c>WindRoseDemoData.Month</c> (<paramref name="month"/> is 0 for January).</summary>
    public static WindObservation[] Month(int month, int seed = 2025)
    {
        var random = new Rng((ulong)(seed * 31 + month + 1));
        double winter = (Math.Cos(month / 12.0 * 2.0 * Math.PI) + 1.0) / 2.0;
        Regime[] regimes =
        [
            new(225, 22, 6.2 + 1.2 * winter, 2.0, 0.40 - 0.10 * winter), // south-westerly sea wind
            new(275, 18, 5.2 + 1.0 * winter, 2.0, 0.20),                 // westerly
            new(45, 20, 3.4 + 0.8 * winter, 2.2, 0.16 + 0.06 * winter),  // north-easterly land breeze
            new(160, 28, 3.0, 1.8, 0.14 - 0.06 * winter),                // south-south-easterly
            new(355, 15, 4.0 + 3.0 * winter, 1.9, 0.04 + 0.10 * winter), // northerly, gusty in winter
        ];
        double totalWeight = regimes.Sum(r => r.Weight);
        var readings = new WindObservation[s_monthHours[month]];
        for (int i = 0; i < readings.Length; i++)
        {
            if (random.Next() < 0.04 + 0.025 * (1.0 - winter))
            {
                readings[i] = new WindObservation(0, random.Next() * 0.45);
                continue;
            }
            double pick = random.Next() * totalWeight;
            var regime = regimes[^1];
            foreach (var candidate in regimes)
            {
                if (pick < candidate.Weight)
                {
                    regime = candidate;
                    break;
                }
                pick -= candidate.Weight;
            }
            double direction = regime.Direction + regime.Spread * random.Normal();
            double speed = regime.Scale * Math.Pow(-Math.Log(1.0 - random.Next()), 1.0 / regime.Shape);
            readings[i] = new WindObservation((direction % 360.0 + 360.0) % 360.0, Math.Round(speed, 1));
        }
        return readings;
    }

    public static WindObservation[] CachedYear => s_yearReadings.Value;
    public static WindObservation[] CachedJanuary => s_januaryReadings.Value;

    private readonly record struct Regime(double Direction, double Spread, double Scale, double Shape, double Weight);

    private struct Rng(ulong seed)
    {
        private ulong _state = seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;

        public double Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 7;
            _state ^= _state << 17;
            return (_state >> 11) * (1.0 / (1UL << 53));
        }

        public double Normal()
        {
            double u = 1.0 - Next();
            return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * Next());
        }
    }

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("wind-rose-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Harbour station, hourly wind in 2025",
                "Official Arc preview (Meteorological): 8,760 hourly readings binned into 16 compass sectors and 6 speed bands (m/s) with a sequential OKLab ramp, central Calm disc, surface-pill frequency rings, hover sector/bin spotlighting, and interactive legend filtering.",
                _ => new MeteorologicalDemo(),
                """
                var year = WindRoseBinning.Bin(WindRoseChartDemo.CachedYear, sectorCount: 16);
                new WindRoseChart
                {
                    Label = "Harbour station, hourly wind in 2025",
                    Rows = year.Rows,
                    Calm = year.Calm,
                    Size = 340,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Sector resolution (8 / 16 / 32 points)",
                "Official Arc SectorCounts demo: re-bin the same 8,760 readings into 8, 16, or 32 compass directions. Each new petal springs from the old sector covering its direction, and direction labels thin automatically while preserving N/E/S/W.",
                _ => new SectorCountsDemo(),
                """
                var data = WindRoseBinning.Bin(readings, sectorCount);
                new WindRoseChart
                {
                    Label = "Harbour station, hourly wind in 2025",
                    SectorCount = sectorCount,
                    Rows = data.Rows,
                    Calm = data.Calm,
                };
                """),
            new ComponentDemoSection(
                "Percent vs Count radial axis",
                "Official Arc CountAxis demo: switch between Percent of hours (calm included) and raw Hours on January's 744 observations — nice integer ring steps and petals spring smoothly to the new radial scale.",
                _ => new CountAxisDemo(),
                """
                var january = WindRoseBinning.Bin(WindRoseChartDemo.CachedJanuary, sectorCount: 16);
                new WindRoseChart
                {
                    Label = "Harbour station, January 2025",
                    SectorCount = 16,
                    RadialAxis = WindRoseRadialAxis.Count,
                    Rows = january.Rows,
                    Calm = january.Calm,
                    Size = 300,
                };
                """),
            new ComponentDemoSection(
                "Custom speed bins, knots & fixed rings",
                "Official Arc CustomBins demo: define custom Beaufort-style knot bands with explicit palette colors, textual compass row directions (N..NW), and fixed RadialMaximum = 30 / RadialStep = 10.",
                _ => new CustomBinsDemo(),
                """
                new WindRoseChart
                {
                    Label = "Sailing club, summer weekend afternoons",
                    SectorCount = 8,
                    Unit = "kn",
                    Calm = 6,
                    RadialMaximum = 30,
                    RadialStep = 10,
                    Size = 300,
                    Bins =
                    [
                        new WindRoseBin(1, "Light (1–6 kn)", Color.FromRgb(0x7F, 0xC8, 0xB8)),
                        new WindRoseBin(7, "Moderate (7–16 kn)", Color.FromRgb(0x2A, 0x9D, 0x8F)),
                        new WindRoseBin(17, "Strong (17–27 kn)", Color.FromRgb(0x1D, 0x5C, 0x7A)),
                        new WindRoseBin(28, "Gale (28+ kn)", Color.FromRgb(0xE9, 0xA2, 0x3B)),
                    ],
                    Rows =
                    [
                        new WindRoseRow("N", 4, 3, 1, 0),
                        new WindRoseRow("SW", 9, 14, 7, 1),
                    ],
                };
                """),
            new ComponentDemoSection(
                "Sector selection & directional readout",
                "Official Arc Selection demo: set IsSelectionEnabled = true so clicking or pressing Enter outlines the chosen petal in 2px Foreground ink and reports its angular bounds, share, hours, and modal speed band.",
                _ => new SelectionDemo(),
                """
                var year = WindRoseBinning.Bin(readings, sectorCount: 8);
                new WindRoseChart
                {
                    Label = "Harbour station, hourly wind in 2025",
                    SectorCount = 8,
                    IsSelectionEnabled = true,
                    Size = 280,
                    Rows = year.Rows,
                    Calm = year.Calm,
                    OnSelectionChanged = e => Inspect(e.NewItem),
                };
                """),
            new ComponentDemoSection(
                "Live month-by-month playback",
                "Official Arc LiveUpdate demo: cycles through January–December so winter northerly gusts and summer south-westerly sea winds morph across all 16×6 petals on a single damped spring.",
                _ => new LiveUpdateDemo(),
                """
                // Updating Rows + Calm springs every speed band from its current length to the new month.
                var monthData = WindRoseBinning.Bin(WindRoseChartDemo.Month(monthIndex), sectorCount: 16);
                new WindRoseChart
                {
                    Label = "Harbour station, month by month",
                    SectorCount = 16,
                    Rows = monthData.Rows,
                    Calm = monthData.Calm,
                };
                """),
            new ComponentDemoSection(
                "Compact & empty states",
                "Below 360px wide, WindRoseChart automatically tightens its label gap to 6px and thins labels cleanly; with no observations or calm amount, it centers EmptyLabel and hides the legend.",
                _ => new Div
                {
                    Class = "flex flex-wrap items-start justify-center gap-6",
                    Children =
                    [
                        new Div
                        {
                            Class = "w-[300px]",
                            Children =
                            [
                                new WindRoseChart
                                {
                                    Title = "Compact (< 360px)",
                                    Description = "Tighter 6px label gap & thinned compass points",
                                    Size = 220,
                                    SectorCount = 16,
                                    Rows = WindRoseBinning.Bin(CachedJanuary, 16).Rows,
                                    Calm = WindRoseBinning.Bin(CachedJanuary, 16).Calm,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "w-[280px]",
                            Children =
                            [
                                new WindRoseChart
                                {
                                    Title = "Station offline",
                                    Description = "Empty dataset centers EmptyLabel cleanly",
                                    EmptyLabel = "No data",
                                    Rows = Array.Empty<WindRoseRow>(),
                                    Calm = 0,
                                },
                            ],
                        },
                    ],
                },
                """
                new WindRoseChart
                {
                    Title = "Station offline",
                    EmptyLabel = "No data",
                    Rows = [],
                    Calm = 0,
                };
                """),
        ],
        [
            new("Rows / Records", "IReadOnlyList<WindRoseRow> / IReadOnlyList<WindRoseRecord>?", "[] / null", "Wide-form per-direction rows (numeric degrees or compass names) and optional long-form (direction, bin, value) records."),
            new("Bins", "IReadOnlyList<WindRoseBin>?", "Default (0.5..10)", "Speed bins inner-to-outer with Minimum, optional Label, and optional explicit Color (otherwise OKLab sequential ramp)."),
            new("Calm", "double", "0", "Calm observation count or percentage displayed inside the central Calm disc and included in the 100% percent denominator."),
            new("SectorCount", "int", "16", "Number of directional sectors (4..72). 4, 8, 16, and 32 automatically receive compass abbreviations; others use degrees."),
            new("DirectionLabels", "IReadOnlyList<string>?", "null", "Optional custom labels per sector from sector 0."),
            new("StartAngle / SweepDirection", "double / WindRoseSweepDirection", "0 / Clockwise", "Screen angle (degrees clockwise from 12 o'clock) for sector 0 and sector sweep direction."),
            new("RadialAxis", "WindRoseRadialAxis", "Percent", "Percent of all observations (calm included) or raw Count."),
            new("RadialMaximum / RadialStep", "double / double", "NaN / NaN", "Fixed outer ring maximum and ring step; NaN picks nice 1/2/2.5/5 × 10ⁿ steps for at most 5 rings."),
            new("Unit", "string", "\"m/s\"", "Speed unit appended to auto-generated bin labels."),
            new("ValueFormatter", "Func<double, string>?", "null", "Formats displayed values in rings, calm center, tooltips, and accessible readings."),
            new("ActiveIndex / SelectedIndex", "int / int", "-1 / -1", "Controlled active reading sector and selected sector (-1 for none)."),
            new("IsSelectionEnabled", "bool", "false", "Enables click/tap/Enter sector selection with a 2px Foreground envelope outline."),
            new("Size", "float", "320", "Maximum rose diameter in logical pixels; shrinks automatically so direction labels never clip."),
            new("IsLegendVisible / ShowLegend", "bool? / bool", "true", "Shows the interactive speed-bin legend below the rose (hover isolates a bin; click toggles visibility)."),
            new("OnSelectionChanged / OnItemInvoked / OnSectorSelected", "Action<...>?", "null", "Callbacks raised on sector selection change, invocation (with exact bin index), and backwards-compatible sector selection."),
            new("EmptyLabel", "string", "\"No data\"", "Message centered when no positive observations or calm readings exist."),
            new("Frameless", "bool", "false", "Omits the outer card border/background/shadow for embedding inside custom surfaces."),
        ],
        Guidance: "Use WindRoseChart to show directional frequency coupled with a magnitude breakdown (wind speed, wave height, acoustic bearing, or directional traffic). Keep calm readings in the Calm disc rather than assigning them to North, and prefer 8 or 16 sectors unless you have thousands of observations.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "WindRoseChart",
        [
            new PlaygroundKnob(
                "SectorCount",
                PlaygroundKnobKind.Choice,
                "16",
                Group: "Data",
                Choices: [new("8", "8"), new("16", "16"), new("32", "32")]),
            new PlaygroundKnob(
                "RadialAxis",
                PlaygroundKnobKind.Choice,
                "Percent",
                Group: "Scale",
                Choices: [new("Percent", "Percent"), new("Count", "Count")]),
            new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 340.0, Group: "Layout", Min: 220, Max: 400, Step: 20, IsInteger: true),
            new PlaygroundKnob("HoleRatio", PlaygroundKnobKind.Number, 0.18, Group: "Layout", Min: 0.10, Max: 0.30, Step: 0.02),
            new PlaygroundKnob("IsLegendVisible", PlaygroundKnobKind.Switch, true, Group: "Layout"),
        ],
        (knobs, _) =>
        {
            int sectors = knobs.TryGetValue("SectorCount", out var sc) ? Convert.ToInt32(sc, CultureInfo.InvariantCulture) : 16;
            string axisStr = knobs.TryGetValue("RadialAxis", out var ax) ? Convert.ToString(ax, CultureInfo.InvariantCulture) ?? "Percent" : "Percent";
            float size = knobs.TryGetValue("Size", out var sz) ? Convert.ToSingle(sz, CultureInfo.InvariantCulture) : 340f;
            double holeRatio = knobs.TryGetValue("HoleRatio", out var hr) ? Convert.ToDouble(hr, CultureInfo.InvariantCulture) : 0.18;
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);

            return new MeteorologicalDemo
            {
                SectorCount = sectors,
                RadialAxis = string.Equals(axisStr, "Count", StringComparison.Ordinal) ? WindRoseRadialAxis.Count : WindRoseRadialAxis.Percent,
                Size = size,
                HoleRatio = holeRatio,
                IsLegendVisible = showLegend,
            };
        },
        knobs =>
        {
            int sectors = knobs.TryGetValue("SectorCount", out var sc) ? Convert.ToInt32(sc, CultureInfo.InvariantCulture) : 16;
            string axisStr = knobs.TryGetValue("RadialAxis", out var ax) ? Convert.ToString(ax, CultureInfo.InvariantCulture) ?? "Percent" : "Percent";
            float size = knobs.TryGetValue("Size", out var sz) ? Convert.ToSingle(sz, CultureInfo.InvariantCulture) : 340f;
            double holeRatio = knobs.TryGetValue("HoleRatio", out var hr) ? Convert.ToDouble(hr, CultureInfo.InvariantCulture) : 0.18;
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<WindRoseChart Label=\"Harbour station, hourly wind in 2025\" SectorCount=\"{sectors}\" RadialAxis=\"{axisStr}\" Size=\"{size:0}\" HoleRatio=\"{holeRatio:0.00}\" IsLegendVisible=\"{(showLegend ? "true" : "false")}\" />");
        },
        knobs =>
        {
            int sectors = knobs.TryGetValue("SectorCount", out var sc) ? Convert.ToInt32(sc, CultureInfo.InvariantCulture) : 16;
            string axisStr = knobs.TryGetValue("RadialAxis", out var ax) ? Convert.ToString(ax, CultureInfo.InvariantCulture) ?? "Percent" : "Percent";
            float size = knobs.TryGetValue("Size", out var sz) ? Convert.ToSingle(sz, CultureInfo.InvariantCulture) : 340f;
            double holeRatio = knobs.TryGetValue("HoleRatio", out var hr) ? Convert.ToDouble(hr, CultureInfo.InvariantCulture) : 0.18;
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                var year = WindRoseBinning.Bin(readings, sectorCount: {{sectors}});
                new WindRoseChart
                {
                    Label = "Harbour station, hourly wind in 2025",
                    SectorCount = {{sectors}},
                    RadialAxis = WindRoseRadialAxis.{{axisStr}},
                    Size = {{size:0}},
                    HoleRatio = {{holeRatio:0.00}},
                    IsLegendVisible = {{(showLegend ? "true" : "false")}},
                    Rows = year.Rows,
                    Calm = year.Calm,
                };
                """);
        });

    /// <summary>1:1 port of official <c>Meteorological.axaml</c>.</summary>
    public sealed partial class MeteorologicalDemo : Component
    {
        public int SectorCount { get; set; } = 16;
        public WindRoseRadialAxis RadialAxis { get; set; } = WindRoseRadialAxis.Percent;
        public float Size { get; set; } = 340f;
        public double HoleRatio { get; set; } = 0.18;
        public bool IsLegendVisible { get; set; } = true;
        public bool AnimateOnMount { get; set; } = true;

        protected override Node Build()
        {
            var year = WindRoseBinning.Bin(CachedYear, SectorCount);
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-2 rounded-surface border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new WindRoseChart
                    {
                        Title = "Harbour station, hourly wind in 2025",
                        Description = "16 compass sectors · sequential OKLab speed ramp · calm disc in center",
                        Label = "Harbour station, hourly wind in 2025",
                        Frameless = true,
                        SectorCount = SectorCount,
                        RadialAxis = RadialAxis,
                        Size = Size,
                        HoleRatio = HoleRatio,
                        IsLegendVisible = IsLegendVisible,
                        AnimateOnMount = AnimateOnMount,
                        Rows = year.Rows,
                        Calm = year.Calm,
                    },
                    new UIText($"{year.Total:N0} hourly readings (synthetic data); petals show the share of all hours, calm included.")
                    {
                        Class = "text-center text-xs text-muted",
                    },
                ],
            };
        }
    }

    /// <summary>1:1 port of official <c>SectorCounts.axaml</c>.</summary>
    public sealed partial class SectorCountsDemo : Component
    {
        private readonly State<string> _sectorText = new("16");
        public bool AnimateOnMount { get; set; } = true;

        protected override Node Build()
        {
            int count = _sectorText.Value switch { "8" => 8, "32" => 32, _ => 16 };
            var data = WindRoseBinning.Bin(CachedYear, count);

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_sectorOptions,
                        Value = _sectorText.Value,
                        ValueChanged = v => _sectorText.Value = v,
                    },
                    new WindRoseChart
                    {
                        Label = "Harbour station, hourly wind in 2025",
                        Frameless = true,
                        SectorCount = count,
                        AnimateOnMount = AnimateOnMount,
                        Rows = data.Rows,
                        Calm = data.Calm,
                    },
                ],
            };
        }
    }

    /// <summary>1:1 port of official <c>CountAxis.axaml</c>.</summary>
    public sealed partial class CountAxisDemo : Component
    {
        private readonly State<string> _axisMode = new("percent");
        public bool AnimateOnMount { get; set; } = true;

        protected override Node Build()
        {
            var january = WindRoseBinning.Bin(CachedJanuary, 16);
            var axis = string.Equals(_axisMode.Value, "count", StringComparison.Ordinal)
                ? WindRoseRadialAxis.Count
                : WindRoseRadialAxis.Percent;

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_axisOptions,
                        Value = _axisMode.Value,
                        ValueChanged = v => _axisMode.Value = v,
                    },
                    new WindRoseChart
                    {
                        Label = "Harbour station, January 2025",
                        Frameless = true,
                        SectorCount = 16,
                        RadialAxis = axis,
                        Size = 300f,
                        AnimateOnMount = AnimateOnMount,
                        Rows = january.Rows,
                        Calm = january.Calm,
                    },
                ],
            };
        }
    }

    /// <summary>1:1 port of official <c>CustomBins.axaml</c>.</summary>
    public sealed partial class CustomBinsDemo : Component
    {
        public float Size { get; set; } = 300f;
        public bool AnimateOnMount { get; set; } = true;

        protected override Node Build() => new WindRoseChart
        {
            Title = "Sailing club, summer weekend afternoons",
            Description = "8 sectors · custom Beaufort knot bins · fixed 30% max / 10% step",
            Label = "Sailing club, summer weekend afternoons",
            SectorCount = 8,
            Unit = "kn",
            Calm = 6,
            RadialMaximum = 30,
            RadialStep = 10,
            Size = Size,
            AnimateOnMount = AnimateOnMount,
            Bins = SailingBins,
            Rows = SailingRows,
        };
    }

    /// <summary>1:1 port of official <c>Selection.axaml</c>.</summary>
    public sealed partial class SelectionDemo : Component
    {
        private readonly State<string> _details = new("Choose a direction to see where its wind comes from.");
        public bool AnimateOnMount { get; set; } = true;

        protected override Node Build()
        {
            var year = WindRoseBinning.Bin(CachedYear, 8);
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new WindRoseChart
                    {
                        Label = "Harbour station, hourly wind in 2025",
                        Frameless = true,
                        SectorCount = 8,
                        IsSelectionEnabled = true,
                        Size = 280f,
                        AnimateOnMount = AnimateOnMount,
                        Rows = year.Rows,
                        Calm = year.Calm,
                        OnSelectionChanged = e =>
                        {
                            if (e.NewItem is not { } sector)
                            {
                                _details.Value = "Choose a direction to see where its wind comes from.";
                                return;
                            }
                            int strongest = 0;
                            for (int b = 1; b < sector.Values.Count; b++)
                            {
                                if (sector.Values[b] > sector.Values[strongest]) strongest = b;
                            }
                            var bins = WindRoseBinning.DefaultBinMinimums;
                            string band = strongest + 1 < bins.Count
                                ? $"{bins[strongest]:0.#}–{bins[strongest + 1]:0.#} m/s"
                                : $"{bins[strongest]:0.#} m/s or more";
                            _details.Value = $"{sector.Label} ({sector.From:0.#}°–{sector.To:0.#}°): {sector.Share:P1} of all hours, {sector.Total:N0} hours, most often {band}.";
                        },
                    },
                    new UIText(_details.Value)
                    {
                        Class = "text-center text-xs text-secondary",
                    },
                ],
            };
        }
    }

    /// <summary>1:1 port of official <c>LiveUpdate.axaml</c> cycling through all 12 months on <c>UIClock</c>.</summary>
    public sealed partial class LiveUpdateDemo : Component
    {
        private static readonly TimeSpan s_interval = TimeSpan.FromSeconds(1.6);
        private readonly State<int> _month = new(0);
        private readonly State<bool> _paused = new(false);
        private IDisposable? _timer;

        public bool AnimateOnMount { get; set; } = true;

        protected override void OnMount()
        {
            ScheduleNext();
        }

        protected override void OnUnmount()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void ScheduleNext()
        {
            _timer?.Dispose();
            _timer = null;
            if (!IsMounted || _paused.Peek() || Root?.Clock is not { } clock) return;
            _timer = clock.Schedule(s_interval, OnTick);
        }

        private void OnTick()
        {
            _timer = null;
            if (!IsMounted || _paused.Peek()) return;
            _month.Value = (_month.Peek() + 1) % 12;
            ScheduleNext();
        }

        private void TogglePause()
        {
            bool next = !_paused.Peek();
            _paused.Value = next;
            if (next)
            {
                _timer?.Dispose();
                _timer = null;
            }
            else
            {
                ScheduleNext();
            }
        }

        protected override Node Build()
        {
            int monthIndex = _month.Value;
            bool paused = _paused.Value;
            var monthData = WindRoseBinning.Bin(Month(monthIndex), 16);

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-center gap-3",
                        Children =
                        [
                            new UIText(MonthNames[monthIndex]) { Class = "text-sm font-medium text-foreground min-w-[84px] text-right" },
                            new Button
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => TogglePause(),
                                Children = [new UIText(paused ? "Play" : "Pause")],
                            },
                        ],
                    },
                    new WindRoseChart
                    {
                        Label = "Harbour station, month by month",
                        Frameless = true,
                        SectorCount = 16,
                        AnimateOnMount = AnimateOnMount,
                        Rows = monthData.Rows,
                        Calm = monthData.Calm,
                    },
                ],
            };
        }
    }
}
