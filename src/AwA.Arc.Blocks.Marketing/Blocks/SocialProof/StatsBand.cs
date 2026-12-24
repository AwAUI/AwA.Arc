using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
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

            var tileBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "w-full text-left p-5 flex flex-col items-stretch justify-between gap-3 cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                    grid
                        ? (active ? "border-0 bg-surface-muted" : "border-0 bg-surface hover:bg-surface-muted")
                        : (active ? "rounded-panel border border-accent bg-accent-subtle/20" : "rounded-panel border border-transparent bg-transparent hover:bg-surface-muted/40")),
                OnClick = _ => _focusedId.Value = capturedId,
                OnFocus = _ => _focusedId.Value = capturedId,
                OnPointerEnter = _ => _focusedId.Value = capturedId,
                Children =
                [
                    new Div
                    {
                        Class = "w-full flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(s.Label)] },
                            new Badge { Key = "bdg-" + s.Id, Variant = BadgeVariant.Success, Children = [new UIText(s.Delta)] },
                        ],
                    },
                    new AnimatedCounter
                    {
                        Key = "cnt-" + s.Id,
                        Value = s.Value,
                        Format = s.Format,
                        Prefix = s.Prefix,
                        Suffix = s.Suffix,
                        AnimateOnView = true,
                        Class = "text-3xl font-bold tracking-tight text-foreground tabular-nums",
                    },
                    new Sparkline
                    {
                        Key = "sp-" + s.Id,
                        Values = s.Trend,
                        Width = 140f,
                        Height = 30f,
                        ShowArea = true,
                        ShowEndDot = true,
                        AnimateOnMount = true,
                        IsInteractive = false,
                        Rest = new AttributeDictionary { ["aria-hidden"] = "true" },
                    },
                ],
            };
            tileBtn.Attributes["type"] = "button";
            tileBtn.Attributes["aria-pressed"] = active ? "true" : "false";
            tiles.Add(tileBtn);
        }

        // gap-px over bg-border-subtle draws crisp row & column hairlines across 1-col, 2x2, and 4-col layouts.
        var bandContainer = grid
            ? new Div
            {
                Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-px bg-border-subtle border-b border-border-subtle",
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
