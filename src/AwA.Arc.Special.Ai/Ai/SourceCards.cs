using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Retrieval status of <see cref="SourceCards"/>.</summary>
public enum SourceCardsStatus
{
    Searching,
    Ready,
    Error,
}

/// <summary>One cited web or documentation source rendered by <see cref="SourceCards"/>.</summary>
public sealed record SourceCardsSource(
    string Title,
    string Url,
    string? Site = null,
    string? Snippet = null,
    string? Published = null);

/// <summary>
/// Grounded citation cards for AI answers: displays a compact source summary bar,
/// numbered source cards with domain monograms, expandable list toggle, and an inline excerpt preview.
/// </summary>
public sealed partial class SourceCards : Component
{
    private static readonly SourceCardsSource[] s_defaultSources =
    [
        new(
            "Streaming Responses & Chunked Encoding Guide",
            "https://docs.arc.dev/streaming/chunked-flushes",
            "Arc Docs",
            "Flush status frames as soon as headers are committed so clients render the first token under 180ms even when downstream tools are still warming up.",
            "Oct 9, 2026"),
        new(
            "Edge Cold-Start Benchmarks (Q3 Report)",
            "https://engineering.northstar.io/edge-cold-start-2026",
            "Northstar Engineering",
            "Keeping the cold boot payload below 40 KB reduced p95 initialization from 310ms down to 68ms across 24 edge PoPs.",
            "Sep 22, 2026"),
        new(
            "HTTP/2 Multiplexing and Connection Pre-Warming",
            "https://web.dev/articles/h2-prewarm-pools",
            "web.dev",
            "Reusing TLS session tickets across regional upstream pools removes a full round-trip on the first proxied request.",
            "Aug 14, 2026"),
        new(
            "Structured Citation UX Patterns for Search",
            "https://design.arc.dev/patterns/source-cards",
            "Arc Design",
            "Inline numbered citations paired with hover or click passage previews increase reader verification rates by 2.4x.",
            "Oct 2, 2026"),
    ];

    private readonly State<int> _selectedIndex = new(0);
    private readonly State<bool> _expanded = new(false);

    public IReadOnlyList<SourceCardsSource>? Sources { get; set; }
    public SourceCardsStatus Status { get; set; } = SourceCardsStatus.Ready;
    public string? Query { get; set; } = "edge worker cold start streaming latency";
    public int DurationMs { get; set; } = 420;
    public int MaxCollapsed { get; set; } = 3;
    public string? ErrorText { get; set; }
    public Action<SourceCardsSource, int>? OnOpenSource { get; set; }
    public Action? OnRetry { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Sources ?? s_defaultSources;
        bool expanded = _expanded.Value;
        int maxShown = expanded ? items.Count : Math.Min(items.Count, Math.Max(1, MaxCollapsed));
        int selected = _selectedIndex.Value;
        if (selected >= items.Count) selected = items.Count > 0 ? 0 : -1;

        var tokens = ArcThemeManager.Tokens;

        string headerText = Status switch
        {
            SourceCardsStatus.Searching => "Searching sources...",
            SourceCardsStatus.Error => ErrorText ?? "Could not fetch citations",
            _ => FormattableString.Invariant($"{items.Count} sources · {DurationMs}ms"),
        };

        AwAUI.Svg.SvgDocument statusIcon = Status switch
        {
            SourceCardsStatus.Searching => ArcIcons.Sparkles,
            SourceCardsStatus.Error => ArcIcons.CircleAlert,
            _ => ArcIcons.BookOpen,
        };

        var headerRight = new Div { Class = "flex items-center gap-1.5" };
        if (Status == SourceCardsStatus.Error)
        {
            var retryBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2 py-0.5 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => OnRetry?.Invoke(),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-3"), new UIText("Retry")],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-source-cards-retry";
            headerRight.Children.Add(retryBtn);
        }
        else if (items.Count > MaxCollapsed)
        {
            var expandBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-pill px-2 py-0.5 text-[11px] font-medium text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _expanded.Value = !_expanded.Peek(),
                Children =
                [
                    new UIText(expanded ? "Show less" : FormattableString.Invariant($"+{items.Count - MaxCollapsed} more")),
                    ArcSpecialAiParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3"),
                ],
            };
            expandBtn.Attributes["type"] = "button";
            expandBtn.Attributes["data-slot"] = "arc-source-cards-expand";
            headerRight.Children.Add(expandBtn);
        }

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 text-xs font-medium text-secondary",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(statusIcon, ArcSpecialAiParts.Cn("size-3.5 shrink-0", Status == SourceCardsStatus.Error ? "text-danger" : "text-accent", Status == SourceCardsStatus.Searching ? "arc-ai-pulse" : null)),
                        new UIText(headerText),
                    ],
                },
                headerRight,
            ],
        };

        var cardsGrid = new Div { Class = "grid grid-cols-1 gap-2 sm:grid-cols-3" };
        cardsGrid.Attributes["data-slot"] = "arc-source-cards-grid";

        for (int i = 0; i < maxShown; i++)
        {
            int idx = i;
            var src = items[i];
            bool isSelected = idx == selected;
            string host = ExtractHost(src.Url);
            Color badgeColor = ArcSpecialAiParts.SeriesColor(tokens, idx);

            var card = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "flex flex-col items-start gap-1.5 rounded-control border p-2.5 text-left transition-colors cursor-pointer",
                    isSelected
                        ? "border-accent bg-accent-subtle/40"
                        : "border-border-subtle bg-surface-muted/40 hover:border-border hover:bg-surface-muted"),
                OnClick = _ => _selectedIndex.Value = idx,
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-1.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex size-4 shrink-0 items-center justify-center rounded-pill text-[10px] font-bold text-surface",
                                        Style = "background-color: " + ArcSpecialAiParts.CssColor(badgeColor) + ";",
                                        Children = [new UIText(HostLetter(host))],
                                    },
                                    new UIText(src.Site ?? host) { Class = "truncate text-[11px] font-medium text-muted" },
                                ],
                            },
                            new UIText(FormattableString.Invariant($"[{idx + 1}]")) { Class = "text-[10px] font-semibold tabular-nums text-accent shrink-0" },
                        ],
                    },
                    new UIText(src.Title) { Class = "line-clamp-2 text-xs font-medium leading-snug text-foreground" },
                ],
            };
            card.Attributes["type"] = "button";
            card.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            card.Attributes["data-slot"] = "arc-source-cards-item";
            cardsGrid.Children.Add(card);
        }

        var children = new NodeList(4) { header, cardsGrid };

        if (selected >= 0 && selected < items.Count && Status != SourceCardsStatus.Error)
        {
            var active = items[selected];
            string host = ExtractHost(active.Url);
            var openBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2 py-1 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer shrink-0",
                OnClick = _ => OnOpenSource?.Invoke(active, selected),
                Children = [new UIText("Open"), ArcSpecialAiParts.Glyph(ArcIcons.ExternalLink, "size-3")],
            };
            openBtn.Attributes["type"] = "button";
            openBtn.Attributes["data-slot"] = "arc-source-cards-open";

            var preview = new Div
            {
                Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface-muted/50 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 min-w-0",
                                Children =
                                [
                                    new UIText(FormattableString.Invariant($"[{selected + 1}]")) { Class = "text-xs font-semibold text-accent shrink-0" },
                                    new UIText(active.Site ?? host) { Class = "truncate text-xs font-medium text-foreground" },
                                    new UIText(active.Published is not null ? "· " + active.Published : "") { Class = "text-[11px] text-muted shrink-0" },
                                ],
                            },
                            openBtn,
                        ],
                    },
                    new UIText(active.Snippet ?? active.Url) { Class = "text-xs leading-relaxed text-secondary" },
                ],
            };
            preview.Attributes["data-slot"] = "arc-source-cards-preview";
            children.Add(preview);
        }

        if (!string.IsNullOrEmpty(Query))
        {
            children.Add(new UIText("Query: " + Query) { Class = "text-[11px] text-muted truncate" });
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-source-cards",
            "flex w-full max-w-[560px] flex-col gap-2.5 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static string ExtractHost(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && !string.IsNullOrEmpty(uri.Host))
        {
            string h = uri.Host;
            return h.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? h[4..] : h;
        }
        return url;
    }

    private static string HostLetter(string host)
        => string.IsNullOrWhiteSpace(host) ? "S" : new string(char.ToUpperInvariant(host[0]), 1);
}
