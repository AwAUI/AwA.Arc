using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A headline stat tile displayed in <see cref="StatsBand"/>.</summary>
public sealed record StatBandItem(
    string Id,
    string Label,
    double Value,
    string Format,
    string? Prefix,
    string? Suffix,
    string Delta,
    string ContextLine,
    double[] Trend);

/// <summary>
/// Headline metrics strip with <see cref="AnimatedCounter"/> values, mini sparkline visuals per stat,
/// a context line revealed on click/focus, and Plain vs Hairline Grid layout toggle.
/// </summary>
public sealed partial class StatsBand : Component
{
    private static readonly StatBandItem[] DefaultStats =
    [
        new("s1", "Active workspaces", 18400, "N0", null, "+", "+24% YoY", "Verified across 42 countries with enterprise SSO enabled.", [112, 125, 138, 149, 162, 171, 184]),
        new("s2", "Median cold start", 38, "N0", null, " ms", "-52% vs legacy", "Measured on Apple M3 & Windows x64 NativeAOT release builds.", [82, 74, 65, 58, 49, 43, 38]),
        new("s3", "Production uptime", 99.99, "N2", null, "%", "0 Sev-1 incidents", "Audited trailing 12-month SLA across edge and desktop telemetry.", [99.95, 99.97, 99.98, 99.98, 99.99, 99.99, 99.99]),
        new("s4", "Annualized savings", 4.8, "N1", "$", "M", "avg 4.2× ROI", "Engineering hours saved across design-system adoption surveys.", [1.9, 2.4, 2.9, 3.3, 3.9, 4.3, 4.8]),
    ];

    private readonly State<bool> _hairlineGrid = new(true);
    private readonly State<string> _focusedId = new("s1");

    public string Heading { get; set; } = "Proven at production scale";
    public string Subheading { get; set; } = "Click any stat to inspect its methodology and sparkline trajectory.";
    public IReadOnlyList<StatBandItem>? Stats { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var stats = Stats is { Count: > 0 } ? Stats : DefaultStats;
        bool grid = _hairlineGrid.Value;
        string focusedId = _focusedId.Value;

        var layoutToggle = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                BlockParts.PillButton("Hairline Grid", grid, () => _hairlineGrid.Value = true),
                BlockParts.PillButton("Plain", !grid, () => _hairlineGrid.Value = false),
            ],
        };

        var tiles = new NodeList();
        StatBandItem? focused = null;
        for (int i = 0; i < stats.Count; i++)
        {
            var s = stats[i];
            bool active = s.Id == focusedId;
            if (active) focused = s;
            string capturedId = s.Id;

            tiles.Add(new Div
            {
                Class = BlockParts.Cn(
                    "p-5 flex flex-col justify-between gap-3 cursor-pointer transition-colors",
                    grid
                        ? (active ? "bg-accent-subtle/25" : "bg-surface hover:bg-surface-muted/40")
                        : (active ? "rounded-panel border border-accent bg-accent-subtle/20" : "rounded-panel border border-transparent hover:bg-surface-muted/40")),
                OnClick = _ => _focusedId.Value = capturedId,
                OnPointerEnter = _ => _focusedId.Value = capturedId,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(s.Label)] },
                            new Badge { Variant = BadgeVariant.Success, Children = [new UIText(s.Delta)] },
                        ],
                    },
                    new AnimatedCounter
                    {
                        Value = s.Value,
                        Format = s.Format,
                        Prefix = s.Prefix,
                        Suffix = s.Suffix,
                        Class = "text-3xl font-bold tracking-tight text-foreground tabular-nums",
                    },
                    new Sparkline { Values = s.Trend, Width = 140f, Height = 30f, ShowArea = true, ShowEndDot = true },
                ],
            });
        }

        var bandContainer = grid
            ? new Div
            {
                Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 divide-y sm:divide-y-0 sm:divide-x divide-border-subtle border-b border-border-subtle",
                Children = tiles,
            }
            : new Div
            {
                Class = "p-5 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4",
                Children = tiles,
            };

        var contextBar = new Div
        {
            Class = "px-5 py-3 bg-surface-muted/35 text-xs text-secondary flex items-center gap-2",
            Children =
            [
                BlockParts.Glyph(ArcIcons.Info, "size-3.5 text-accent shrink-0"),
                new UIText(focused is not null ? focused.Label + ": " + focused.ContextLine : "Select a metric for methodology details."),
            ],
        };

        return BlockParts.Shell(
            "arc-block-stats-band",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, layoutToggle, ArcIcons.ChartBar),
                bandContainer,
                contextBar,
            ]);
    }
}
