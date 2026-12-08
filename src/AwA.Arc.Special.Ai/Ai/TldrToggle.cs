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

/// <summary>Display mode of <see cref="TldrToggle"/>.</summary>
public enum TldrMode
{
    Full,
    Summary,
    KeyPoints,
}

/// <summary>One paragraph of a <see cref="TldrArticle"/> addressable by <see cref="Id"/>.</summary>
public sealed record TldrParagraph(string Id, string Text);

/// <summary>Bullet takeaway linked back to a source paragraph in <see cref="TldrArticle"/>.</summary>
public sealed record TldrKeyPoint(string? SourceId, string Text);

/// <summary>Article content displayed and summarized by <see cref="TldrToggle"/>.</summary>
public sealed record TldrArticle(
    string Title,
    IReadOnlyList<TldrParagraph> Paragraphs,
    string? SourceName = null,
    string? AuthorName = null,
    string? Date = null,
    string? ReadingTime = null,
    string? SummaryText = null,
    IReadOnlyList<TldrKeyPoint>? KeyPoints = null);

/// <summary>
/// Reading-mode switcher for articles: toggles smoothly between Full text, AI Summary (with
/// adjustable length 1–5 and paced streaming), and Key Points that jump directly back to source paragraphs.
/// </summary>
public sealed partial class TldrToggle : Component
{
    private static readonly (TldrMode ModeVal, string Label)[] s_modeItems =
    [
        (TldrMode.Full, "Full"),
        (TldrMode.Summary, "TL;DR"),
        (TldrMode.KeyPoints, "Key points"),
    ];

    private static readonly TldrArticle s_defaultArticle = new(
        "Designing Zero-Allocation Vector UI Pipelines",
        [
            new("intro", "Modern desktop and mobile interfaces increasingly combine declarative layout trees with live vector graphics. Avoiding per-frame heap churn keeps frame pacing rock solid even on constrained devices."),
            new("display-list", "Recording paint operations into compact display lists decouples UI layout from rasterization. Solid fills, rounded rectangles, and clipped paths encode directly into pooled byte buffers."),
            new("motion", "Driving animations through a unified UI clock allows reduced-motion accessibility settings to snap cleanly without branching throughout component render logic."),
            new("results", "Across our 40-component benchmark suite, display-list recording cut p99 frame build time from 6.4ms down to 1.8ms while dropping Gen0 allocations by 78%."),
        ],
        "Arc Engineering",
        "Devon Brooks",
        "Oct 21, 2026",
        "3 min read",
        "Recording vector paint commands into pooled display lists decouples UI layout from rasterization, cuts p99 frame time from 6.4ms to 1.8ms, and reduces Gen0 allocations by 78% while keeping reduced-motion accessibility centralized.",
        [
            new("intro", "Eliminating per-frame heap allocations keeps declarative + vector UI frame pacing smooth."),
            new("display-list", "Display lists encode solid fills and vector paths straight into pooled byte buffers."),
            new("motion", "A single UI clock handles reduced-motion snapping uniformly across components."),
            new("results", "Benchmarks show p99 frame build times dropping from 6.4ms to 1.8ms (-78% Gen0 allocations)."),
        ]);

    private readonly State<TldrMode> _mode = new(TldrMode.Summary);
    private readonly State<int> _length = new(3);
    private readonly State<string?> _highlightedParagraph = new((string?)null);
    private readonly State<int> _revealedWords = new(int.MaxValue);
    private IDisposable? _timer;

    public TldrArticle? Article { get; set; }
    public Action<TldrMode>? OnModeChanged { get; set; }
    public Action<int>? OnLengthChanged { get; set; }
    public Action<string>? OnJumpToParagraph { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var article = Article ?? s_defaultArticle;
        var mode = _mode.Value;
        int length = Math.Clamp(_length.Value, 1, 5);
        string? highlighted = _highlightedParagraph.Value;

        var modeGroup = new Div { Class = "inline-flex items-center rounded-control border border-border-subtle bg-surface-muted/60 p-0.5" };
        modeGroup.Attributes["data-slot"] = "arc-tldr-toggle-modes";
        for (int i = 0; i < s_modeItems.Length; i++)
        {
            var item = s_modeItems[i];
            bool active = item.ModeVal == mode;
            var btn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded-control px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                OnClick = _ => SwitchMode(item.ModeVal, article, length),
                Children = [new UIText(item.Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            modeGroup.Children.Add(btn);
        }

        var toolbarRight = new Div { Class = "flex items-center gap-1.5" };
        if (mode != TldrMode.Full)
        {
            var decBtn = StepButton(ArcIcons.Minus, "Shorter", length > 1, () => ChangeLength(length - 1, article));
            var incBtn = StepButton(ArcIcons.Plus, "Longer", length < 5, () => ChangeLength(length + 1, article));
            toolbarRight.Children.Add(new UIText(FormattableString.Invariant($"Depth {length}/5")) { Class = "text-[11px] font-medium tabular-nums text-muted" });
            toolbarRight.Children.Add(decBtn);
            toolbarRight.Children.Add(incBtn);
        }

        var body = new Div { Class = "flex flex-col gap-2.5" };
        body.Attributes["data-slot"] = "arc-tldr-toggle-body";

        if (mode == TldrMode.Full)
        {
            for (int i = 0; i < article.Paragraphs.Count; i++)
            {
                var p = article.Paragraphs[i];
                bool isHit = string.Equals(p.Id, highlighted, StringComparison.Ordinal);
                body.Children.Add(new Div
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-control px-2.5 py-1.5 text-xs leading-relaxed transition-colors",
                        isHit ? "bg-accent-subtle/60 text-foreground border border-accent/40" : "text-secondary"),
                    Children = [new UIText(p.Text)],
                });
            }
        }
        else if (mode == TldrMode.Summary)
        {
            string summary = BuildSummary(article, length);
            string[] words = summary.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int shown = Math.Min(words.Length, _revealedWords.Value);
            string display = shown >= words.Length ? summary : string.Join(' ', words, 0, shown);

            body.Children.Add(new Div
            {
                Class = "flex flex-col gap-2 rounded-control border border-border-subtle bg-surface-muted/40 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 text-[11px] font-medium text-accent",
                        Children = [ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0"), new UIText("AI Summary")],
                    },
                    new UIText(display) { Class = "text-xs leading-relaxed text-foreground" },
                ],
            });
        }
        else
        {
            var points = article.KeyPoints ?? DerivePoints(article);
            int maxPoints = Math.Min(points.Count, Math.Max(2, length + 1));
            for (int i = 0; i < maxPoints; i++)
            {
                var pt = points[i];
                var row = new Div
                {
                    Class = "flex items-start justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted/30 px-3 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-start gap-2 min-w-0",
                            Children =
                            [
                                ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3.5 shrink-0 text-accent mt-0.5"),
                                new UIText(pt.Text) { Class = "text-xs leading-relaxed text-foreground" },
                            ],
                        },
                    ],
                };
                if (!string.IsNullOrEmpty(pt.SourceId))
                {
                    string targetId = pt.SourceId;
                    var jumpBtn = new UIButton
                    {
                        Class = "inline-flex items-center gap-0.5 rounded-pill border border-border-subtle bg-surface px-2 py-0.5 text-[10px] font-medium text-muted hover:text-accent cursor-pointer shrink-0",
                        OnClick = _ =>
                        {
                            _highlightedParagraph.Value = targetId;
                            _mode.Value = TldrMode.Full;
                            OnJumpToParagraph?.Invoke(targetId);
                            OnModeChanged?.Invoke(TldrMode.Full);
                        },
                        Children = [new UIText("Source"), ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-2.5")],
                    };
                    jumpBtn.Attributes["type"] = "button";
                    jumpBtn.Attributes["data-slot"] = "arc-tldr-toggle-jump";
                    row.Children.Add(jumpBtn);
                }
                body.Children.Add(row);
            }
        }

        string metaLine = string.Join(
            " · ",
            CollectNonEmpty(article.SourceName, article.AuthorName, article.Date, article.ReadingTime));

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new UIText(metaLine) { Class = "text-[11px] text-muted" },
                            new UIText(article.Title) { Class = "text-sm font-semibold text-foreground leading-snug" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 border-y border-border-subtle py-2",
                        Children = [modeGroup, toolbarRight],
                    },
                    body,
                ],
            },
            "arc-tldr-toggle",
            "flex w-full max-w-[540px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void SwitchMode(TldrMode next, TldrArticle article, int length)
    {
        _mode.Value = next;
        if (next != TldrMode.Full) _highlightedParagraph.Value = null;
        OnModeChanged?.Invoke(next);
        if (next == TldrMode.Summary) StartSummaryReveal(BuildSummary(article, length));
    }

    private void ChangeLength(int next, TldrArticle article)
    {
        int clamped = Math.Clamp(next, 1, 5);
        _length.Value = clamped;
        OnLengthChanged?.Invoke(clamped);
        if (_mode.Peek() == TldrMode.Summary) StartSummaryReveal(BuildSummary(article, clamped));
    }

    private void StartSummaryReveal(string text)
    {
        _timer?.Dispose();
        _timer = null;
        var clock = Root?.Clock;
        if (clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _revealedWords.Value = int.MaxValue;
            return;
        }

        int total = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        int current = 0;
        _revealedWords.Value = 0;

        void Tick()
        {
            current = Math.Min(total, current + 4);
            _revealedWords.Value = current;
            if (current >= total)
            {
                _timer = null;
                return;
            }
            _timer = clock.Schedule(TimeSpan.FromMilliseconds(36), Tick);
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(36), Tick);
    }

    private static UIButton StepButton(AwAUI.Svg.SvgDocument icon, string label, bool enabled, Action onClick)
    {
        var btn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex size-6 items-center justify-center rounded-control border border-border-subtle bg-surface text-secondary transition-colors",
                enabled ? "hover:bg-surface-muted hover:text-foreground cursor-pointer" : "opacity-40 pointer-events-none"),
            OnClick = _ => onClick(),
            Children = [ArcSpecialAiParts.Glyph(icon, "size-3")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        return btn;
    }

    private static string BuildSummary(TldrArticle article, int length)
    {
        string baseText = article.SummaryText ?? (article.Paragraphs.Count > 0 ? article.Paragraphs[0].Text : "");
        if (length >= 4 && article.Paragraphs.Count > 1)
        {
            return baseText + " " + article.Paragraphs[^1].Text;
        }
        if (length <= 2)
        {
            int dot = baseText.IndexOf('.', StringComparison.Ordinal);
            if (dot > 20) return baseText[..(dot + 1)];
        }
        return baseText;
    }

    private static IReadOnlyList<TldrKeyPoint> DerivePoints(TldrArticle article)
    {
        var list = new List<TldrKeyPoint>(article.Paragraphs.Count);
        for (int i = 0; i < article.Paragraphs.Count; i++)
        {
            list.Add(new TldrKeyPoint(article.Paragraphs[i].Id, article.Paragraphs[i].Text));
        }
        return list;
    }

    private static List<string> CollectNonEmpty(params string?[] items)
    {
        var list = new List<string>(items.Length);
        for (int i = 0; i < items.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(items[i])) list.Add(items[i]!);
        }
        return list;
    }
}
