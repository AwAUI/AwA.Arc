using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Morphable card item displayed across the six layouts in <see cref="LayoutMorph"/>.</summary>
public sealed record MorphCardItem(string Id, string Title, string Category, string Metric, string Detail, int ColorIndex);

/// <summary>
/// Interactive card collection that morphs smoothly across 6 layout modes
/// (Grid, List, Stack, Ring, Helix, Compact) via a segmented view switcher,
/// paired with an active card inspector.
/// </summary>
public sealed partial class LayoutMorph : Component
{
    private static readonly SegmentedOption[] LayoutOptions =
    [
        new("grid", "Grid"),
        new("list", "List"),
        new("stack", "Stack"),
        new("ring", "Ring"),
        new("helix", "Helix"),
        new("compact", "Compact"),
    ];

    private readonly State<string> _mode = new("grid");
    private readonly State<string> _activeId = new("m1");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Multi-layout card morph";
    public string Subtitle { get; set; } = "Rearrange one shared collection across six spatial arrangements without losing selection context.";
    public IReadOnlyList<MorphCardItem> Items { get; set; } = DefaultItems;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<MorphCardItem>();
        if (items.Count == 0)
        {
            return BlockParts.Shell("arc-block-layout-morph", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        string mode = _mode.Value;
        string activeId = _activeId.Value;
        var active = items.FirstOrDefault(x => string.Equals(x.Id, activeId, StringComparison.Ordinal)) ?? items[0];

        var trailing = new SegmentedControl
        {
            Options = LayoutOptions,
            Value = mode,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _mode.Value = v;
                _announcement.Value = "Morphed layout to " + v + " view.";
            },
        };

        Node stage = mode switch
        {
            "list" => BuildListLayout(items, active.Id),
            "compact" => BuildCompactLayout(items, active.Id),
            "grid" => BuildGridLayout(items, active.Id),
            _ => BuildSpatialStage(items, active.Id, mode),
        };

        // Active card inspector bar
        Color activeColor = BlockParts.SeriesColor(active.ColorIndex);
        var inspector = new Div
        {
            Class = "flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3 min-w-0",
                    Children =
                    [
                        new Div { Class = "size-3 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(activeColor) + ";" },
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 flex-wrap",
                                    Children =
                                    [
                                        new UIText(active.Title) { Class = "text-sm font-semibold text-foreground" },
                                        new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(active.Category)] },
                                    ],
                                },
                                new UIText(active.Detail) { Class = "text-xs text-secondary" },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 shrink-0",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(active.Metric)] },
                        BlockParts.PillButton("Next card →", false, () =>
                        {
                            int curIdx = 0;
                            for (int i = 0; i < items.Count; i++)
                            {
                                if (string.Equals(items[i].Id, active.Id, StringComparison.Ordinal)) { curIdx = i; break; }
                            }
                            var next = items[(curIdx + 1) % items.Count];
                            _activeId.Value = next.Id;
                            _announcement.Value = "Selected card " + next.Title;
                        }),
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-layout-morph",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.LayoutTemplate),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children = [stage, inspector],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private Node BuildGridLayout(IReadOnlyList<MorphCardItem> items, string activeId)
    {
        var cards = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool isSel = string.Equals(item.Id, activeId, StringComparison.Ordinal);
            Color dot = BlockParts.SeriesColor(item.ColorIndex);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-layer flex flex-col gap-2 rounded-panel border p-4 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-accent-subtle/35 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => SelectCard(item),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div { Class = "size-2.5 rounded-pill", Style = "background-color: " + Oklch.ToCssHex(dot) + ";" },
                            new UIText(item.Category) { Class = "text-[11px] text-muted" },
                        ],
                    },
                    new UIText(item.Title) { Class = "text-sm font-semibold text-foreground" },
                    new UIText(item.Metric) { Class = "text-lg font-bold text-foreground tabular-nums" },
                    new UIText(item.Detail) { Class = "text-xs text-secondary line-clamp-2" },
                ],
            };
            btn.Attributes["type"] = "button";
            cards.Add(btn);
        }

        return new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3", Children = cards };
    }

    private Node BuildListLayout(IReadOnlyList<MorphCardItem> items, string activeId)
    {
        var rows = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool isSel = string.Equals(item.Id, activeId, StringComparison.Ordinal);
            Color dot = BlockParts.SeriesColor(item.ColorIndex);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-layer flex items-center justify-between gap-3 rounded-control border px-4 py-3 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-accent-subtle/35" : "border-border bg-surface-raised hover:bg-surface-muted"),
                OnClick = _ => SelectCard(item),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            new Div { Class = "size-2.5 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(dot) + ";" },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(item.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(item.Detail) { Class = "text-[11px] text-secondary truncate" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Default, Children = [new UIText(item.Category)] },
                            new UIText(item.Metric) { Class = "text-xs font-bold text-foreground tabular-nums w-20 text-right" },
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            rows.Add(btn);
        }

        return new Div { Class = "flex flex-col gap-2", Children = rows };
    }

    private Node BuildCompactLayout(IReadOnlyList<MorphCardItem> items, string activeId)
    {
        var pills = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool isSel = string.Equals(item.Id, activeId, StringComparison.Ordinal);
            Color dot = BlockParts.SeriesColor(item.ColorIndex);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-layer flex items-center justify-between gap-2 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-accent-subtle/40" : "border-border bg-surface-raised hover:bg-surface-muted"),
                OnClick = _ => SelectCard(item),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(dot) + ";" },
                            new UIText(item.Title) { Class = "text-xs font-medium text-foreground truncate" },
                        ],
                    },
                    new UIText(item.Metric) { Class = "text-xs font-semibold text-secondary tabular-nums shrink-0" },
                ],
            };
            btn.Attributes["type"] = "button";
            pills.Add(btn);
        }

        return new Div { Class = "grid grid-cols-2 sm:grid-cols-4 gap-2", Children = pills };
    }

    private Node BuildSpatialStage(IReadOnlyList<MorphCardItem> items, string activeId, string mode)
    {
        int n = items.Count;
        var positioned = new NodeList(n);

        for (int i = 0; i < n; i++)
        {
            var item = items[i];
            bool isSel = string.Equals(item.Id, activeId, StringComparison.Ordinal);
            Color dot = BlockParts.SeriesColor(item.ColorIndex);

            double xPct, yPct, rotDeg, scale;
            int zIndex;

            if (mode == "stack")
            {
                double offset = i - (n - 1) * 0.5;
                xPct = 50.0 + offset * 7.5;
                yPct = 52.0 + Math.Abs(offset) * 3.8;
                rotDeg = offset * 6.5;
                scale = isSel ? 1.06 : 0.94;
                zIndex = isSel ? 30 : 10 + i;
            }
            else if (mode == "ring")
            {
                double angle = (i / (double)n) * Math.PI * 2.0 - Math.PI * 0.5;
                xPct = 50.0 + Math.Cos(angle) * 34.0;
                yPct = 50.0 + Math.Sin(angle) * 32.0;
                rotDeg = Math.Cos(angle) * 8.0;
                scale = isSel ? 1.08 : (0.86 + (Math.Sin(angle) + 1.0) * 0.08);
                zIndex = isSel ? 30 : (int)(12 + Math.Sin(angle) * 10);
            }
            else // helix
            {
                double frac = n <= 1 ? 0.5 : i / (double)(n - 1);
                double phase = frac * Math.PI * 2.2;
                xPct = 14.0 + frac * 72.0;
                yPct = 50.0 + Math.Sin(phase) * 26.0;
                rotDeg = Math.Cos(phase) * 12.0;
                scale = isSel ? 1.08 : (0.84 + (Math.Cos(phase) + 1.0) * 0.10);
                zIndex = isSel ? 30 : (int)(12 + Math.Cos(phase) * 10);
            }

            string transformStyle = string.Format(
                CultureInfo.InvariantCulture,
                "left: {0:0.##}%; top: {1:0.##}%; z-index: {2}; transform: translate(-50%, -50%) rotate({3:0.##}deg) scale({4:0.###}); width: 156px;",
                xPct,
                yPct,
                zIndex,
                rotDeg,
                scale);

            var card = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-layer absolute flex flex-col gap-1.5 rounded-panel border p-3 text-left cursor-pointer shadow-raised outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-surface ring-2 ring-accent/40" : "border-border bg-surface-raised hover:border-border-strong"),
                Style = transformStyle,
                OnClick = _ => SelectCard(item),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-1.5",
                        Children =
                        [
                            new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(dot) + ";" },
                            new UIText(item.Category) { Class = "text-[10px] text-muted truncate" },
                        ],
                    },
                    new UIText(item.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                    new UIText(item.Metric) { Class = "text-sm font-bold text-foreground tabular-nums" },
                ],
            };
            card.Attributes["type"] = "button";
            positioned.Add(card);
        }

        return new Div
        {
            Class = "relative w-full overflow-hidden rounded-panel border border-border bg-surface-muted/40",
            Style = "height: 310px;",
            Children = positioned,
        };
    }

    private void SelectCard(MorphCardItem item)
    {
        _activeId.Value = item.Id;
        _announcement.Value = "Selected " + item.Title + " (" + item.Metric + ").";
    }

    private static readonly MorphCardItem[] DefaultItems =
    [
        new("m1", "Checkout Flow", "Commerce", "99.4%", "Stripe & Apple Pay conversion rate across web and mobile.", 0),
        new("m2", "Realtime Sync", "Core", "38 ms", "Median CRDT delta propagation across 14 edge PoPs.", 1),
        new("m3", "Search Engine", "Discovery", "1.4M/d", "Semantic + lexical queries served with zero timeouts.", 2),
        new("m4", "Billing Ledger", "Finance", "$418K", "Automated metered invoicing with real-time dunning.", 3),
        new("m5", "Webhook Bus", "Developer", "99.98%", "Signed event delivery with exponential backoff queues.", 4),
        new("m6", "AI Copilot", "Assistant", "4.8/5", "Inline workflow suggestions rated by active builders.", 5),
        new("m7", "Audit Trail", "Security", "SOC2 II", "Immutable append-only activity stream with exports.", 0),
        new("m8", "Asset CDN", "Media", "94% hit", "AVIF/WebP image transforms cached at the edge.", 1),
    ];
}
