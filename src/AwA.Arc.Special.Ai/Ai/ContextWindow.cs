using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Token budget category inside <see cref="ContextWindow"/>.</summary>
public enum ContextWindowCategory
{
    System,
    Tools,
    Files,
    Summary,
    Messages,
}

/// <summary>Compaction activity phase of <see cref="ContextWindow"/>.</summary>
public enum ContextWindowPhase
{
    Idle,
    Summarizing,
}

/// <summary>Selectable LLM context window budget specification.</summary>
public sealed record ContextWindowModel(
    string Id,
    string Name,
    long WindowTokens,
    long ReserveTokens);

/// <summary>One token-consuming item inside <see cref="ContextWindow"/>.</summary>
public sealed record ContextWindowItem(
    string Id,
    string Label,
    ContextWindowCategory Category,
    long Tokens);

/// <summary>
/// Interactive LLM context-window budget visualizer: 200-cell color-coded occupancy grid,
/// model budget switcher, per-category token breakdown, Send turn / Attach file simulation,
/// and one-click Compact action that folds older messages into a condensed summary.
/// </summary>
public sealed partial class ContextWindow : Component
{
    private static readonly TimeSpan CompactDelay = TimeSpan.FromMilliseconds(650);

    private static readonly ContextWindowModel[] s_defaultModels =
    [
        new("sonnet", "Claude Sonnet · 200K", 200_000, 16_000),
        new("gpt4o", "GPT-4o · 128K", 128_000, 12_000),
        new("haiku", "Claude Haiku · 64K", 64_000, 8_000),
    ];

    private static readonly ContextWindowItem[] s_defaultItems =
    [
        new("sys", "System prompt", ContextWindowCategory.System, 6_400),
        new("tools", "18 MCP tool schemas", ContextWindowCategory.Tools, 14_200),
        new("f1", "architecture.md", ContextWindowCategory.Files, 18_500),
        new("m1", "Turn 1 · Initial spec", ContextWindowCategory.Messages, 12_400),
        new("m2", "Turn 2 · Schema diff", ContextWindowCategory.Messages, 16_800),
        new("m3", "Turn 3 · Test output", ContextWindowCategory.Messages, 19_200),
    ];

    private readonly State<int> _modelIndex = new(0);
    private readonly State<List<ContextWindowItem>> _items = new(() => new List<ContextWindowItem>(s_defaultItems));
    private readonly State<ContextWindowPhase> _phase = new(ContextWindowPhase.Idle);
    private readonly State<int> _turnCounter = new(4);
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;

    public IReadOnlyList<ContextWindowModel>? Models { get; set; }
    public IReadOnlyList<ContextWindowItem>? InitialItems { get; set; }
    public double Threshold { get; set; } = 0.80;
    public Action<ContextWindowModel>? OnModelChanged { get; set; }
    public Action<long>? OnCompacted { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void CompactMessages()
    {
        StopTimer();
        var cur = _items.Peek();
        int msgCount = 0;
        for (int i = 0; i < cur.Count; i++)
        {
            if (cur[i].Category == ContextWindowCategory.Messages) msgCount++;
        }
        if (msgCount <= 1) return;

        _phase.Value = ContextWindowPhase.Summarizing;

        void FinishCompact()
        {
            var list = _items.Peek();
            var next = new List<ContextWindowItem>(list.Count);
            long foldedTokens = 0;
            ContextWindowItem? newestMsg = null;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].Category == ContextWindowCategory.Messages && newestMsg is null)
                {
                    newestMsg = list[i];
                }
            }

            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                if (it.Category == ContextWindowCategory.Messages && !ReferenceEquals(it, newestMsg))
                {
                    foldedTokens += it.Tokens;
                }
                else
                {
                    next.Add(it);
                }
            }

            long summaryTokens = Math.Max(1_800, foldedTokens / 6);
            next.Insert(Math.Min(next.Count, 3), new ContextWindowItem(ArcSpecialAiParts.NextId("sum"), "Compacted conversation summary", ContextWindowCategory.Summary, summaryTokens));
            _items.Value = next;
            _phase.Value = ContextWindowPhase.Idle;
            OnCompacted?.Invoke(Math.Max(0, foldedTokens - summaryTokens));
        }

        if (Root?.Clock is not { } clock)
        {
            FinishCompact();
            return;
        }

        _timer = clock.Schedule(CompactDelay, () =>
        {
            _timer = null;
            if (!IsMounted) return;
            FinishCompact();
        });
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var models = Models is { Count: > 0 } m ? m : s_defaultModels;
        int modelIdx = _modelIndex.Value % models.Count;
        var model = models[modelIdx];
        var items = _items.Value;
        var phase = _phase.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                if (InitialItems is { Count: > 0 } init)
                {
                    _items.Value = new List<ContextWindowItem>(init);
                }
            }
            return null;
        });

        // Sum by category
        var catTotals = new long[5];
        long used = 0;
        int msgCount = 0;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            catTotals[(int)it.Category] += it.Tokens;
            used += it.Tokens;
            if (it.Category == ContextWindowCategory.Messages) msgCount++;
        }

        long usableWindow = Math.Max(1, model.WindowTokens - model.ReserveTokens);
        double pct = Math.Clamp(used / (double)usableWindow, 0.0, 1.0);
        long freeTokens = Math.Max(0, usableWindow - used);
        bool nearLimit = pct >= Threshold;

        // Build 200-cell category map (20 cols x 10 rows)
        const int totalCells = 200;
        var cellTypes = new int[totalCells]; // 0..4 = category, 5 = free, 6 = reserve
        int reserveCells = (int)Math.Clamp(Math.Round(model.ReserveTokens / (double)Math.Max(1, model.WindowTokens) * totalCells), 4, 40);
        int cursor = 0;
        for (int c = 0; c < 5; c++)
        {
            int count = (int)Math.Round(catTotals[c] / (double)Math.Max(1, model.WindowTokens) * totalCells);
            if (catTotals[c] > 0 && count == 0) count = 1;
            for (int k = 0; k < count && cursor < totalCells - reserveCells; k++)
            {
                cellTypes[cursor++] = c;
            }
        }
        while (cursor < totalCells - reserveCells) cellTypes[cursor++] = 5;
        while (cursor < totalCells) cellTypes[cursor++] = 6;

        Color[] catColors =
        [
            tokens.Foreground,       // System
            tokens.Series1,          // Tools
            tokens.Series2,          // Files
            tokens.Success,          // Summary
            tokens.Accent,           // Messages
        ];

        var gridCanvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            const int cols = 20;
            const int rows = 10;
            float gap = 3f;
            float cellW = MathF.Max(4f, (rect.Width - (cols - 1) * gap) / cols);
            float cellH = MathF.Max(4f, (rect.Height - (rows - 1) * gap) / rows);
            float r = MathF.Min(3f, MathF.Min(cellW, cellH) * 0.32f);
            var resStroke = new Stroke(1f);

            for (int i = 0; i < totalCells; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float x = col * (cellW + gap);
                float y = row * (cellH + gap);
                var rr = new RoundRect(new Rect(x, y, cellW, cellH), r);
                int kind = cellTypes[i];
                if (kind < 5)
                {
                    float alpha = phase == ContextWindowPhase.Summarizing && kind == (int)ContextWindowCategory.Messages ? 0.45f : 0.92f;
                    dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(catColors[kind], alpha));
                }
                else if (kind == 5)
                {
                    dc.FillRoundRect(rr, tokens.SurfaceMuted);
                }
                else
                {
                    dc.StrokeRoundRect(rr, tokens.BorderStrong, resStroke);
                }
            }
            dc.Restore();
        })
        {
            Width = 420f,
            Height = 112f,
            Class = "block w-full",
        };
        gridCanvas.Attributes["data-slot"] = "arc-context-window-grid";

        // Model selector pills
        var modelPills = new NodeList(models.Count);
        for (int i = 0; i < models.Count; i++)
        {
            int idx = i;
            var mdl = models[i];
            bool active = idx == modelIdx;
            var btn = new UIButton(mdl.Name)
            {
                Key = mdl.Id,
                Disabled = phase == ContextWindowPhase.Summarizing,
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill border px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border-subtle bg-surface-muted/50 text-secondary hover:text-foreground"),
                OnClick = _ =>
                {
                    _modelIndex.Value = idx;
                    OnModelChanged?.Invoke(mdl);
                },
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-context-window-model";
            modelPills.Add(btn);
        }

        // Category legend
        var legendNodes = new NodeList(5);
        for (int c = 0; c < 5; c++)
        {
            if (catTotals[c] == 0) continue;
            legendNodes.Add(new Span
            {
                Key = "cat-" + c.ToString(CultureInfo.InvariantCulture),
                Class = "inline-flex items-center gap-1.5 text-[11px] text-secondary tabular-nums",
                Children =
                [
                    new Span { Class = "size-2 rounded-pill", Style = "background:" + ArcSpecialAiParts.CssColor(catColors[c]) + ";" },
                    new UIText(((ContextWindowCategory)c).ToString()) { Class = "font-medium text-foreground" },
                    new UIText(FormatTokens(catTotals[c])) { Class = "text-muted" },
                ],
            });
        }

        // Action buttons
        var addTurnBtn = new UIButton("+ Send turn")
        {
            Disabled = phase == ContextWindowPhase.Summarizing,
            Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                int n = _turnCounter.Peek();
                _turnCounter.Value = n + 1;
                var list = new List<ContextWindowItem>(_items.Peek())
                {
                    new(ArcSpecialAiParts.NextId("m"), FormattableString.Invariant($"Turn {n}"), ContextWindowCategory.Messages, 14_500),
                };
                _items.Value = list;
            },
        };
        addTurnBtn.Attributes["type"] = "button";
        addTurnBtn.Attributes["data-slot"] = "arc-context-window-add-turn";

        var addFileBtn = new UIButton("+ Attach file")
        {
            Disabled = phase == ContextWindowPhase.Summarizing,
            Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                var list = new List<ContextWindowItem>(_items.Peek())
                {
                    new(ArcSpecialAiParts.NextId("f"), "trace-dump.json", ContextWindowCategory.Files, 11_000),
                };
                _items.Value = list;
            },
        };
        addFileBtn.Attributes["type"] = "button";
        addFileBtn.Attributes["data-slot"] = "arc-context-window-add-file";

        var compactBtn = new UIButton
        {
            Disabled = phase == ContextWindowPhase.Summarizing || msgCount <= 1,
            Class = ArcSpecialAiParts.Cn(
                "inline-flex h-7 items-center gap-1.5 rounded-control border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer disabled:opacity-40",
                nearLimit
                    ? "bg-warning text-foreground"
                    : "bg-accent text-accent-foreground hover:bg-accent-strong"),
            OnClick = _ => CompactMessages(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-3", phase == ContextWindowPhase.Summarizing ? "arc-ai-pulse" : null)),
                new UIText(phase == ContextWindowPhase.Summarizing ? "Compacting..." : "Compact now"),
            ],
        };
        compactBtn.Attributes["type"] = "button";
        compactBtn.Attributes["data-slot"] = "arc-context-window-compact";

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("Context window") { Class = "text-sm font-semibold text-foreground" },
                                    new UIText(FormattableString.Invariant($"{FormatTokens(used)} used · {FormatTokens(freeTokens)} free · {FormatTokens(model.ReserveTokens)} reply reserve"))
                                    {
                                        Class = "text-[11px] text-muted tabular-nums",
                                    },
                                ],
                            },
                            new Span(FormattableString.Invariant($"{pct * 100:0}%"))
                            {
                                Class = ArcSpecialAiParts.Cn(
                                    "rounded-pill px-2.5 py-0.5 text-xs font-semibold tabular-nums",
                                    nearLimit ? "bg-warning-subtle text-warning" : "bg-surface-muted text-foreground"),
                            },
                        ],
                    },
                    new Div { Class = "flex flex-wrap items-center gap-1.5", Children = modelPills },
                    gridCanvas,
                    new Div { Class = "flex flex-wrap items-center gap-3", Children = legendNodes },
                    new Div { Class = "flex flex-wrap items-center gap-2 border-t border-border-subtle pt-3", Children = [addTurnBtn, addFileBtn, compactBtn] },
                ],
            },
            "arc-context-window",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static string FormatTokens(long n) => n >= 1000
        ? FormattableString.Invariant($"{n / 1000.0:0.#}k")
        : n.ToString(CultureInfo.InvariantCulture);
}
