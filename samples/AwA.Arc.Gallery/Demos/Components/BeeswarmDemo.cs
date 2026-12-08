using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="Beeswarm"/>, ported directly from official
/// <c>TKCode.Arc.Gallery/Demos/AdvancedCharts/Beeswarm/Preview.axaml(.cs)</c> and registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/>.
/// </summary>
public static partial class BeeswarmDemo
{
    private const string DefaultStatus =
        "Drag horizontally across the plot to brush a range, click a dot to inspect, or toggle categories below.";

    private static readonly string[] s_accountNames =
    [
        "Alder Systems", "Boreal Cloud", "Cairn Analytics", "Driftwood Labs",
        "Elmstreet Bio", "Fieldwork AI", "Grove Logistics", "Harborline Health",
        "Ironwood Pay", "Juniper Robotics", "Kestrel Energy", "Linden Security",
        "Mariner Freight", "Northstar Data", "Oakhaven Retail", "Pinecone Studio",
        "Quarry Finance", "Redwood Media", "Sequoia Compute", "Timberline Ops",
        "Upland Networks", "Verdant Grid", "Wayfarer Travel", "Yarrow Commerce",
        "Acorn Payments", "Birchleaf Audio", "Cedarworks CAD", "Dune Telemetry",
        "Estuary Legal", "Fjord Storage", "Glacier Search", "Heathland Care",
        "Inlet Robotics", "Jasper Billing", "Kelp Shipping", "Larkspur HR",
        "Meadowbrook Food", "Nautilus Bio", "Orchard Print", "Prairie Solar",
        "Quartz Support", "Ridgeline Maps", "Sandstone Dev", "Tidepool Video",
        "Umber Design", "Valley Transit", "Willow Voice", "Zephyr Cargo",
        "Amber Metrics", "Basalt Core", "Clover Mail", "Delta Foundry",
        "Echo Ledger", "Flint Imaging", "Granite Rail", "Haven Fleet",
        "Ivory Docs", "Kodiak Sensors", "Lagoon Craft", "Monarch Supply",
    ];

    public static readonly BeeswarmCategory[] AccountCategories =
    [
        new("enterprise", "Enterprise"),
        new("growth", "Growth"),
        new("starter", "Starter"),
        new("trial", "Trial"),
    ];

    public static readonly BeeswarmMetric[] AccountMetrics =
    [
        new(
            "mrr",
            "Monthly recurring revenue",
            BeeswarmScale.Log,
            FormatCurrency,
            FormatCompactCurrency),
        new(
            "seats",
            "Active seats",
            BeeswarmScale.Linear,
            v => string.Create(CultureInfo.InvariantCulture, $"{v:N0} seats"),
            v => string.Create(CultureInfo.InvariantCulture, $"{v:N0}")),
        new(
            "health",
            "Account health",
            BeeswarmScale.Linear,
            v => string.Create(CultureInfo.InvariantCulture, $"{v:0}%"),
            v => string.Create(CultureInfo.InvariantCulture, $"{v:0}%")),
    ];

    public static readonly Dictionary<string, IReadOnlyList<string>> AccountGroupOrder = new(StringComparer.Ordinal)
    {
        ["region"] = ["North America", "Europe", "APAC"],
        ["billing"] = ["Annual", "Monthly"],
    };

    private static readonly Lazy<IReadOnlyList<BeeswarmItem>> s_accounts = new(BuildAccounts);

    public static IReadOnlyList<BeeswarmItem> Accounts => s_accounts.Value;

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("beeswarm", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Customer accounts distribution",
                "Sixty customer accounts packed collision-free along MRR (log), active seats, or health score. Switch lenses or row grouping to watch every dot flow on an interruptible spring, drag horizontally to brush a cohort, or hover/click legend items to isolate and filter plans.",
                _ => new AccountsPreviewDemo(),
                """
                new Beeswarm
                {
                    Label = "Customer accounts distribution",
                    PlotHeight = 300,
                    Categories = categories,
                    Metrics = metrics,
                    MetricKey = activeMetric,
                    GroupBy = activeGroup == "none" ? null : activeGroup,
                    GroupOrder = groupOrder,
                    Items = accounts,
                    OnBrushChanged = (range, items) => UpdateBrushStatus(range, items),
                    OnItemInvokedDetail = e => UpdateSelectedStatus(e),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Grouped cohorts & target reference line",
                "Split the swarm into ordered horizontal bands with GroupBy and GroupOrder while anchoring a dashed vertical target reference line across every cohort alongside per-row median markers.",
                _ => new GroupedTargetDemo(),
                """
                new Beeswarm
                {
                    Label = "Regional MRR cohorts vs $5,000 target",
                    PlotHeight = 300,
                    Categories = AccountCategories,
                    Metrics = AccountMetrics,
                    MetricKey = "mrr",
                    GroupBy = "region",
                    GroupOrder = AccountGroupOrder,
                    ReferenceValue = 5_000,
                    ReferenceLabel = "Target",
                    Items = Accounts,
                };
                """),
            new ComponentDemoSection(
                "Area size encoding & logarithmic latency outliers",
                "Combine BeeswarmScale.Log with BeeswarmItem.Size so dot area scales proportionally with payload volume while guaranteeing zero overlap across orders of magnitude.",
                _ => new SizeEncodedLatencyDemo(),
                """
                new Beeswarm
                {
                    Label = "API endpoint latency (log ms, sized by req/min)",
                    PlotHeight = 220,
                    Scale = BeeswarmScale.Log,
                    ValueFormatter = v => $"{v:0} ms",
                    Categories = latencyCategories,
                    Items = latencyItems,
                };
                """),
        ],
        [
            new("Items", "IReadOnlyList<BeeswarmItem>", "[]", "Items plotted as collision-free dots; stable Id values let dots flow along springs across metric and grouping changes."),
            new("Metrics", "IReadOnlyList<BeeswarmMetric>?", "null", "Named measures the x axis can display, each with its own Linear/Log scale and value/tick formatters."),
            new("Metric / MetricKey", "BeeswarmMetric? / string?", "null", "Active measure key on the x axis; changing the metric clears any active brush and flows dots on springs."),
            new("Categories", "IReadOnlyList<BeeswarmCategory>?", "null", "Category definitions controlling legend order and Series1..4 dot colors."),
            new("GroupBy", "string?", "null", "Attribute key in BeeswarmItem.Groups used to split the swarm into horizontal row bands."),
            new("GroupOrder", "IDictionary<string, IReadOnlyList<string>>?", "null", "Preferred row ordering per GroupBy attribute; unlisted values follow in order of appearance."),
            new("Scale", "BeeswarmScale", "Linear", "Fallback horizontal scale (Linear or Log) when no active BeeswarmMetric overrides it."),
            new("PlotHeight", "double?", "240", "Plot height in logical pixels shared across all rows (official Arc Preview uses 300)."),
            new("ShowReferenceLine / ReferenceValue / ReferenceLabel", "bool / double? / string?", "true / null / \"Median\"", "Draws a dashed vertical guide across all rows—visible median by default, or an explicit target value."),
            new("ShowMedian", "bool", "true", "Shows overall median reference and per-row median ticks in grouped mode."),
            new("IsSummaryVisible / Summarize", "bool / Func<...>", "true / null", "Shows the live summary readout and clickable Clear brush pill above the plot."),
            new("IsLegendVisible / ShowLegend", "bool", "true", "Shows interactive category legend chips below the x axis (hover isolates, click hides/restores)."),
            new("Brush / BrushStart / BrushEnd", "BeeswarmRange? / double?", "null", "Controlled horizontal value range selection; also updated interactively via plot drag, resize grips, and panning."),
            new("OnBrushChanged", "Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>?", "null", "Raised live while creating, resizing, moving, or clearing the horizontal range brush."),
            new("OnItemInvoked / OnItemInvokedDetail", "Action<...>", "null", "Raised when a dot is clicked or activated via Enter/Space."),
            new("OnActiveItemChanged", "Action<BeeswarmItemEventArgs>?", "null", "Raised when the hovered or keyboard-focused dot changes."),
            new("OnHiddenCategoriesChanged", "Action<IReadOnlyList<string>>?", "null", "Raised when legend toggles hide or restore categories."),
        ],
        Guidance: "Use Beeswarm to reveal the true shape of a distribution—clusters, multimodal gaps, and individual outliers—without hiding records inside histogram bins. Pair multi-metric lenses with stable item Ids so switching measures or grouping cohorts animates every dot smoothly on springs.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "Beeswarm",
        [
            new PlaygroundKnob("Metric", PlaygroundKnobKind.Choice, "mrr", Group: "Lens", Choices: [new("mrr", "MRR (log)"), new("seats", "Seats"), new("health", "Health")]),
            new PlaygroundKnob("GroupBy", PlaygroundKnobKind.Choice, "none", Group: "Lens", Choices: [new("none", "All"), new("region", "By region"), new("billing", "By billing")]),
            new PlaygroundKnob("ShowReferenceLine", PlaygroundKnobKind.Switch, true, Group: "Visual"),
            new PlaygroundKnob("IsSummaryVisible", PlaygroundKnobKind.Switch, true, Group: "Visual"),
            new PlaygroundKnob("IsLegendVisible", PlaygroundKnobKind.Switch, true, Group: "Visual"),
            new PlaygroundKnob("PlotHeight", PlaygroundKnobKind.Number, 300.0, Group: "Layout", Min: 180, Max: 420, Step: 20, IsInteger: true),
        ],
        (knobs, _) =>
        {
            string metric = knobs.TryGetValue("Metric", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "mrr" : "mrr";
            string group = knobs.TryGetValue("GroupBy", out var gv) ? Convert.ToString(gv, CultureInfo.InvariantCulture) ?? "none" : "none";
            bool showRef = !knobs.TryGetValue("ShowReferenceLine", out var rv) || Convert.ToBoolean(rv, CultureInfo.InvariantCulture);
            bool showSummary = !knobs.TryGetValue("IsSummaryVisible", out var sv) || Convert.ToBoolean(sv, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var lv) || Convert.ToBoolean(lv, CultureInfo.InvariantCulture);
            double plotH = knobs.TryGetValue("PlotHeight", out var hv) ? Convert.ToDouble(hv, CultureInfo.InvariantCulture) : 300.0;

            return new Div
            {
                Class = "w-full max-w-[760px] rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Beeswarm
                    {
                        Label = "Customer accounts distribution",
                        PlotHeight = plotH,
                        Categories = AccountCategories,
                        Metrics = AccountMetrics,
                        MetricKey = metric,
                        GroupBy = group == "none" ? null : group,
                        GroupOrder = AccountGroupOrder,
                        ShowReferenceLine = showRef,
                        IsSummaryVisible = showSummary,
                        IsLegendVisible = showLegend,
                        Items = Accounts,
                    },
                ],
            };
        },
        knobs =>
        {
            string metric = knobs.TryGetValue("Metric", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "mrr" : "mrr";
            string group = knobs.TryGetValue("GroupBy", out var gv) ? Convert.ToString(gv, CultureInfo.InvariantCulture) ?? "none" : "none";
            bool showRef = !knobs.TryGetValue("ShowReferenceLine", out var rv) || Convert.ToBoolean(rv, CultureInfo.InvariantCulture);
            double plotH = knobs.TryGetValue("PlotHeight", out var hv) ? Convert.ToDouble(hv, CultureInfo.InvariantCulture) : 300.0;
            string grpAttr = group == "none" ? string.Empty : $" GroupBy=\"{group}\"";
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<Beeswarm Label=\"Customer accounts distribution\" MetricKey=\"{metric}\"{grpAttr} PlotHeight=\"{plotH:0}\" ShowReferenceLine=\"{(showRef ? "true" : "false")}\" />");
        },
        knobs =>
        {
            string metric = knobs.TryGetValue("Metric", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "mrr" : "mrr";
            string group = knobs.TryGetValue("GroupBy", out var gv) ? Convert.ToString(gv, CultureInfo.InvariantCulture) ?? "none" : "none";
            bool showRef = !knobs.TryGetValue("ShowReferenceLine", out var rv) || Convert.ToBoolean(rv, CultureInfo.InvariantCulture);
            bool showSummary = !knobs.TryGetValue("IsSummaryVisible", out var sv) || Convert.ToBoolean(sv, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var lv) || Convert.ToBoolean(lv, CultureInfo.InvariantCulture);
            double plotH = knobs.TryGetValue("PlotHeight", out var hv) ? Convert.ToDouble(hv, CultureInfo.InvariantCulture) : 300.0;
            string grpLine = group == "none" ? "null" : $"\"{group}\"";
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new Beeswarm
                {
                    Label = "Customer accounts distribution",
                    PlotHeight = {{plotH:0}},
                    MetricKey = "{{metric}}",
                    GroupBy = {{grpLine}},
                    ShowReferenceLine = {{(showRef ? "true" : "false")}},
                    IsSummaryVisible = {{(showSummary ? "true" : "false")}},
                    IsLegendVisible = {{(showLegend ? "true" : "false")}},
                    Categories = categories,
                    Metrics = metrics,
                    GroupOrder = groupOrder,
                    Items = accounts,
                };
                """);
        });

    private static List<BeeswarmItem> BuildAccounts()
    {
        var random = new Random(19);
        string[] regions = ["North America", "Europe", "APAC"];
        var items = new List<BeeswarmItem>(s_accountNames.Length);

        for (int i = 0; i < s_accountNames.Length; i++)
        {
            string category;
            double mrr;
            double seats;
            double health;
            string billing;

            if (i < 12)
            {
                category = "enterprise";
                mrr = Math.Round(12_000 + random.NextDouble() * 34_000, 0);
                seats = Math.Round(95 + random.NextDouble() * 260, 0);
                health = Math.Round(72 + random.NextDouble() * 26, 0);
                billing = random.NextDouble() < 0.85 ? "Annual" : "Monthly";
            }
            else if (i < 30)
            {
                category = "growth";
                mrr = Math.Round(2_200 + random.NextDouble() * 9_400, 0);
                seats = Math.Round(24 + random.NextDouble() * 88, 0);
                health = Math.Round(58 + random.NextDouble() * 38, 0);
                billing = random.NextDouble() < 0.65 ? "Annual" : "Monthly";
            }
            else if (i < 48)
            {
                category = "starter";
                mrr = Math.Round(420 + random.NextDouble() * 1_650, 0);
                seats = Math.Round(5 + random.NextDouble() * 24, 0);
                health = Math.Round(46 + random.NextDouble() * 44, 0);
                billing = random.NextDouble() < 0.35 ? "Annual" : "Monthly";
            }
            else
            {
                category = "trial";
                mrr = Math.Round(140 + random.NextDouble() * 320, 0);
                seats = Math.Round(2 + random.NextDouble() * 10, 0);
                health = Math.Round(34 + random.NextDouble() * 48, 0);
                billing = "Monthly";
            }

            string region = regions[i % regions.Length];
            var values = new KeyValuePair<string, double>[]
            {
                new("mrr", mrr),
                new("seats", seats),
                new("health", health),
            };
            var groups = new KeyValuePair<string, string>[]
            {
                new("region", region),
                new("billing", billing),
            };

            items.Add(new BeeswarmItem($"acct-{i + 1:00}", s_accountNames[i], category, values, groups));
        }

        return items;
    }

    internal static string FormatCurrency(double value)
        => string.Create(CultureInfo.InvariantCulture, $"${value:N0}");

    internal static string FormatCompactCurrency(double value)
    {
        if (value >= 1000.0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"${value / 1000.0:0.#}k");
        }
        return string.Create(CultureInfo.InvariantCulture, $"${value:N0}");
    }

    /// <summary>Official ArcGallery Preview.axaml demo: 60 customer accounts with metric/group pickers, Clear brush, and live readout.</summary>
    public sealed partial class AccountsPreviewDemo : Component
    {
        private readonly State<string> _metric = new("mrr");
        private readonly State<string> _group = new("none");
        private readonly State<bool> _hasBrush = new(false);
        private readonly State<string> _status = new(DefaultStatus);
        private Beeswarm? _chart;

        public string InitialMetric { get; set; } = "mrr";
        public string InitialGroup { get; set; } = "none";
        private bool _appliedInitial;

        protected override Node Build()
        {
            if (!_appliedInitial)
            {
                _appliedInitial = true;
                if (InitialMetric != "mrr") _metric.Value = InitialMetric;
                if (InitialGroup != "none") _group.Value = InitialGroup;
            }

            string metricKey = _metric.Value;
            string groupKey = _group.Value;
            bool hasBrush = _hasBrush.Value;

            var chart = new Beeswarm
            {
                Label = "Customer accounts distribution",
                PlotHeight = 300,
                Categories = AccountCategories,
                Metrics = AccountMetrics,
                MetricKey = metricKey,
                GroupBy = groupKey == "none" ? null : groupKey,
                GroupOrder = AccountGroupOrder,
                Items = Accounts,
                OnBrushChanged = (range, selected) =>
                {
                    _hasBrush.Value = range.HasValue;
                    if (range is null)
                    {
                        _status.Value = DefaultStatus;
                        return;
                    }
                    double totalMrr = 0.0;
                    for (int i = 0; i < selected.Count; i++)
                    {
                        totalMrr += selected[i].ValueOf("mrr");
                    }
                    string noun = selected.Count == 1 ? "account" : "accounts";
                    _status.Value = $"Brushed {selected.Count} {noun} · Combined MRR {FormatCurrency(totalMrr)}";
                },
                OnItemInvokedDetail = e =>
                {
                    if (e.Item is not { } item)
                    {
                        return;
                    }
                    string rowSuffix = string.IsNullOrEmpty(e.Row) ? string.Empty : $" · {e.Row}";
                    string mrr = FormatCurrency(item.ValueOf("mrr"));
                    string seats = string.Create(CultureInfo.InvariantCulture, $"{item.ValueOf("seats"):N0} seats");
                    string health = string.Create(CultureInfo.InvariantCulture, $"{item.ValueOf("health"):0}% health");
                    _status.Value = $"Selected {item.Label} ({e.Category}{rowSuffix}) · {mrr} · {seats} · {health}";
                },
            };
            _chart = chart;

            return new Div
            {
                Class = "flex w-full max-w-[760px] flex-col gap-4 rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = metricKey,
                                ValueChanged = v => _metric.Value = v,
                                Options =
                                [
                                    new("mrr", "MRR (log)"),
                                    new("seats", "Seats"),
                                    new("health", "Health"),
                                ],
                            },
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = groupKey,
                                ValueChanged = v => _group.Value = v,
                                Options =
                                [
                                    new("none", "All"),
                                    new("region", "By region"),
                                    new("billing", "By billing"),
                                ],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = !hasBrush,
                                Children = [new UIText("Clear brush")],
                                OnClick = _ => _chart?.ClearBrush(),
                            },
                        ],
                    },
                    chart,
                    new UIText(_status.Value)
                    {
                        Class = "text-xs tabular-nums text-muted",
                    },
                ],
            };
        }
    }

    /// <summary>Grouped cohort view with explicit dashed target reference line and per-row median ticks.</summary>
    public sealed partial class GroupedTargetDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[760px] flex-col gap-3 rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new Beeswarm
                {
                    Label = "Regional MRR cohorts vs $5,000 target",
                    PlotHeight = 290,
                    Categories = AccountCategories,
                    Metrics = AccountMetrics,
                    MetricKey = "mrr",
                    GroupBy = "region",
                    GroupOrder = AccountGroupOrder,
                    ReferenceValue = 5_000,
                    ReferenceLabel = "Target",
                    Items = Accounts,
                },
            ],
        };
    }

    /// <summary>Variable area size encoding paired with logarithmic latency outliers.</summary>
    public sealed partial class SizeEncodedLatencyDemo : Component
    {
        private static readonly BeeswarmCategory[] s_latencyCategories =
        [
            new("hit", "Cache hit"),
            new("miss", "Origin fetch"),
            new("cold", "Cold start"),
        ];

        private static readonly BeeswarmItem[] s_latencyItems =
        [
            new("l01", "GET /tokens", "hit", 4, size: 1200),
            new("l02", "GET /meta", "hit", 5.5, size: 840),
            new("l03", "GET /health", "hit", 6, size: 2400),
            new("l04", "GET /docs/en", "hit", 8.5, size: 1650),
            new("l05", "GET /docs/zh", "hit", 11, size: 920),
            new("l06", "GET /assets/font", "hit", 13, size: 610),
            new("l07", "GET /profile", "hit", 17, size: 480),
            new("l08", "POST /search", "miss", 42, size: 1950),
            new("l09", "GET /feed", "miss", 54, size: 1480),
            new("l10", "POST /render", "miss", 68, size: 730),
            new("l11", "POST /sync", "miss", 82, size: 510),
            new("l12", "GET /export", "miss", 115, size: 390),
            new("l13", "POST /bundle", "miss", 165, size: 640),
            new("l14", "POST /webhook", "miss", 210, size: 290),
            new("l15", "POST /pdf", "cold", 520, size: 210),
            new("l16", "POST /report", "cold", 680, size: 340),
            new("l17", "POST /video", "cold", 1320, size: 140),
            new("l18", "POST /archive", "cold", 2150, size: 95),
        ];

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[760px] flex-col gap-3 rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new Beeswarm
                {
                    Label = "API endpoint latency (log ms, dot area = req/min)",
                    PlotHeight = 220,
                    Scale = BeeswarmScale.Log,
                    ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"{v:0.#} ms"),
                    TickFormatter = v => v >= 1000.0
                        ? string.Create(CultureInfo.InvariantCulture, $"{v / 1000.0:0.#}s")
                        : string.Create(CultureInfo.InvariantCulture, $"{v:0} ms"),
                    Categories = s_latencyCategories,
                    Items = s_latencyItems,
                },
            ],
        };
    }
}
