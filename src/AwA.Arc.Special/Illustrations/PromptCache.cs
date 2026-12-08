using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Cache evaluation outcome for a request in <see cref="PromptCache"/>.</summary>
public enum PromptCacheState
{
    Cold,
    Warm,
    Hit,
    Invalidated,
    Expired,
}

/// <summary>Named prefix segment inside <see cref="PromptCache"/>.</summary>
public sealed record PromptCacheSegment(string Id, string Label, int Tokens);

/// <summary>Turn sent against the shared prompt prefix in <see cref="PromptCache"/>.</summary>
public sealed record PromptCacheRequest(string Prompt, int Tokens, double DelaySeconds = 35);

/// <summary>
/// Interactive prompt caching illustration: shows proportional prefix token segments, cache writes vs cache hits,
/// mid-prefix invalidation toggling, live TTL countdown, and token cost/latency savings.
/// </summary>
public sealed partial class PromptCache : Component
{
    private static readonly IReadOnlyList<PromptCacheSegment> DefaultSegments =
    [
        new("tools", "Tool schemas", 4_100),
        new("rules", "Instructions", 2_200),
        new("kb", "Knowledge base", 33_800),
        new("history", "Chat history", 5_400),
    ];

    private static readonly IReadOnlyList<PromptCacheRequest> DefaultRequests =
    [
        new("List the parcels held at customs today", 190, 0),
        new("Draft a delay notice for the Pinewood order", 260, 38),
        new("Compare the two freight quotes in the sheet", 420, 33),
        new("Which depots are short on pallet wrap?", 160, 54),
    ];

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _requestIndex = new(0);
    private readonly State<bool> _changeArmed = new(false);
    private readonly State<bool> _playing = new(true);
    private IDisposable? _timer;
    private double _scanProgress;
    private bool _userControlled;

    public string Title { get; set; } = "Prompt cache";
    public string ModelName { get; set; } = "Nimbus 4 Pro";
    public IReadOnlyList<PromptCacheSegment>? Segments { get; set; }
    public IReadOnlyList<PromptCacheRequest>? Requests { get; set; }
    public double TtlSeconds { get; set; } = 300;
    public string ChangeSegmentId { get; set; } = "rules";
    public bool AutoPlay { get; set; } = true;
    public Action<int, PromptCacheState, double>? OnRequestCompleted { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        bool play = AutoPlay && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        _playing.Value = play;
        if (play) ScheduleTick();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<PromptCacheSegment> GetSegments() => Segments is { Count: > 0 } s ? s : DefaultSegments;
    private IReadOnlyList<PromptCacheRequest> GetRequests() => Requests is { Count: > 0 } r ? r : DefaultRequests;

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek()) return;

        _scanProgress += 0.033 * 0.55;
        if (_scanProgress >= 1.35)
        {
            _scanProgress = 0.0;
            var reqs = GetRequests();
            int next = (_requestIndex.Peek() + 1) % reqs.Count;
            _requestIndex.Value = next;
            var state = ComputeState(next, _changeArmed.Peek());
            OnRequestCompleted?.Invoke(next, state, ComputeCostDollars(GetSegments(), reqs[next], next, _changeArmed.Peek(), ChangeSegmentId));
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private static PromptCacheState ComputeState(int reqIdx, bool invalidated)
    {
        if (reqIdx == 0) return PromptCacheState.Warm;
        if (invalidated && reqIdx == 2) return PromptCacheState.Invalidated;
        return PromptCacheState.Hit;
    }

    private static double ComputeCostDollars(
        IReadOnlyList<PromptCacheSegment> segs,
        PromptCacheRequest req,
        int reqIdx,
        bool invalidated,
        string changeId)
    {
        const double inputPerM = 3.00;
        const double writePerM = 3.75;
        const double readPerM = 0.30;

        int hitTokens = 0;
        int writeTokens = 0;
        bool broken = reqIdx == 0;
        for (int i = 0; i < segs.Count; i++)
        {
            if (invalidated && reqIdx == 2 && string.Equals(segs[i].Id, changeId, StringComparison.Ordinal))
            {
                broken = true;
            }
            if (broken) writeTokens += segs[i].Tokens;
            else hitTokens += segs[i].Tokens;
        }
        return (hitTokens * readPerM + writeTokens * writePerM + req.Tokens * inputPerM) / 1_000_000.0;
    }

    private void SelectRequest(int idx)
    {
        _userControlled = true;
        _playing.Value = false;
        _timer?.Dispose();
        _timer = null;
        _requestIndex.Value = idx;
        _scanProgress = 1.0;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void TogglePlay()
    {
        _userControlled = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next) ScheduleTick();
    }

    protected override Node Build()
    {
        var segs = GetSegments();
        var reqs = GetRequests();
        int reqIdx = Math.Clamp(_requestIndex.Value, 0, reqs.Count - 1);
        var currentReq = reqs[reqIdx];
        bool changeArmed = _changeArmed.Value;
        bool isPlaying = _userControlled ? _playing.Value : (AutoPlay && _playing.Value);

        var state = ComputeState(reqIdx, changeArmed);
        int changeIndex = -1;
        int totalPrefix = 0;
        for (int i = 0; i < segs.Count; i++)
        {
            totalPrefix += segs[i].Tokens;
            if (string.Equals(segs[i].Id, ChangeSegmentId, StringComparison.Ordinal)) changeIndex = i;
        }

        int cachedTokens = 0;
        if (state == PromptCacheState.Hit)
        {
            cachedTokens = totalPrefix;
        }
        else if (state == PromptCacheState.Invalidated && changeIndex > 0)
        {
            for (int i = 0; i < changeIndex; i++) cachedTokens += segs[i].Tokens;
        }

        double cost = ComputeCostDollars(segs, currentReq, reqIdx, changeArmed, ChangeSegmentId);
        double uncachedCost = (totalPrefix + currentReq.Tokens) * 3.00 / 1_000_000.0;
        double savingsPct = uncachedCost > 0 ? Math.Max(0, (1.0 - cost / uncachedCost) * 100.0) : 0;
        int ttftMs = state == PromptCacheState.Hit ? 310 : state == PromptCacheState.Invalidated ? 1180 : 1420;
        double ttlLeft = Math.Max(0, TtlSeconds - reqIdx * 42.0);

        string badgeText = state switch
        {
            PromptCacheState.Hit => FormattableString.Invariant($"Cache HIT · {savingsPct:0}% saved"),
            PromptCacheState.Invalidated => "Prefix invalidated",
            _ => "Cache WRITE (cold)",
        };
        string badgeClass = state switch
        {
            PromptCacheState.Hit => "border-success/35 bg-success-subtle text-success",
            PromptCacheState.Invalidated => "border-warning/40 bg-warning-subtle text-warning",
            _ => "border-accent/35 bg-accent-subtle text-accent",
        };

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Database, "size-4 text-accent"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span(ModelName) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] text-secondary" },
                    ],
                },
                new Span(badgeText)
                {
                    Class = ArcSpecialParts.Cn("rounded-pill border px-2.5 py-0.5 text-xs font-semibold tabular-nums", badgeClass),
                },
            ],
        };

        var surface = new DrawingSurface(ctx =>
            DrawPrefixBlocks(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, segs, currentReq.Tokens, state, changeIndex, (float)Math.Clamp(_scanProgress, 0.0, 1.0), (float)(ttlLeft / Math.Max(1.0, TtlSeconds))))
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = 108f,
            Style = "width: 100%; height: 108px;",
            Class = "block",
        };

        // Request selector pills
        var reqList = new Div { Class = "grid grid-cols-1 sm:grid-cols-2 gap-1.5" };
        for (int i = 0; i < reqs.Count; i++)
        {
            int idx = i;
            bool active = i == reqIdx;
            var st = ComputeState(i, changeArmed);
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "flex items-center justify-between gap-2 rounded-control border px-2.5 py-1.5 text-left text-xs cursor-pointer transition-colors",
                    active ? "border-accent bg-accent-subtle/60 text-foreground" : "border-border-subtle bg-surface-muted/40 text-secondary hover:bg-surface-muted"),
                OnClick = _ => SelectRequest(idx),
                Children =
                [
                    new UIText(FormattableString.Invariant($"#{i + 1} {reqs[i].Prompt}")) { Class = "truncate font-medium" },
                    new Span(st == PromptCacheState.Hit ? "HIT" : st == PromptCacheState.Invalidated ? "BUST" : "WRITE")
                    {
                        Class = ArcSpecialParts.Cn(
                            "rounded-pill px-1.5 py-0.5 text-[10px] font-semibold shrink-0",
                            st == PromptCacheState.Hit ? "bg-success-subtle text-success" : st == PromptCacheState.Invalidated ? "bg-warning-subtle text-warning" : "bg-accent-subtle text-accent"),
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-prompt-cache-request";
            reqList.Children.Add(btn);
        }

        var metrics = new Div
        {
            Class = "grid grid-cols-3 gap-2",
            Children =
            [
                MakeMetric("Cached prefix", FormattableString.Invariant($"{cachedTokens:N0} / {totalPrefix:N0}")),
                MakeMetric("Request cost", FormattableString.Invariant($"${cost:0.0000}")),
                MakeMetric("TTFT", FormattableString.Invariant($"{ttftMs} ms")),
            ],
        };

        var invalidateBtn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 text-xs font-medium cursor-pointer transition-colors",
                changeArmed ? "border-warning bg-warning-subtle text-warning" : "border-border bg-surface-raised text-secondary hover:text-foreground"),
            OnClick = _ => { _changeArmed.Value = !_changeArmed.Peek(); },
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.TriangleAlert, "size-3.5"),
                new UIText(changeArmed ? "Prefix edit armed (turn #3)" : "Simulate prefix edit"),
            ],
        };
        invalidateBtn.Attributes["type"] = "button";
        invalidateBtn.Attributes["data-slot"] = "arc-prompt-cache-invalidate";

        var playBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => TogglePlay(),
            Children = [ArcSpecialParts.Glyph(isPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3.5"), new UIText(isPlaying ? "Pause" : "Play")],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-prompt-cache-play";

        var root = new Div
        {
            Children =
            [
                header,
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/35 p-3",
                    Children = [surface],
                },
                reqList,
                metrics,
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        invalidateBtn,
                        playBtn,
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-prompt-cache",
            "flex flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static Div MakeMetric(string label, string val)
        => new()
        {
            Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-2",
            Children =
            [
                new UIText(label) { Class = "text-[11px] text-muted" },
                new UIText(val) { Class = "text-xs font-semibold tabular-nums text-foreground" },
            ],
        };

    private static void DrawPrefixBlocks(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        IReadOnlyList<PromptCacheSegment> segs,
        int queryTokens,
        PromptCacheState state,
        int changeIndex,
        float scan,
        float ttlFraction)
    {
        float w = bounds.Width;
        float barY = 16f;
        float barH = 44f;
        float gap = 5f;
        int totalBlocks = segs.Count + 1;
        float usableW = MathF.Max(60f, w - gap * (totalBlocks - 1));

        // Give readable minimum widths using sqrt weights so huge KB segment doesn't crush smaller segments
        double weightSum = Math.Sqrt(Math.Max(100, queryTokens));
        var weights = new double[segs.Count];
        for (int i = 0; i < segs.Count; i++)
        {
            weights[i] = Math.Sqrt(Math.Max(200, segs[i].Tokens));
            weightSum += weights[i];
        }

        float x = 0f;
        float scanX = scan * w;
        for (int i = 0; i < segs.Count; i++)
        {
            float bw = (float)(usableW * (weights[i] / weightSum));
            bool isHit = state == PromptCacheState.Hit || (state == PromptCacheState.Invalidated && changeIndex >= 0 && i < changeIndex);
            bool isBroken = state == PromptCacheState.Invalidated && changeIndex >= 0 && i >= changeIndex;
            Color col = isHit ? tokens.Success : isBroken ? tokens.Warning : tokens.Accent;
            float fillRatio = Math.Clamp((scanX - x) / MathF.Max(1f, bw), 0f, 1f);

            var rect = new Rect(x, barY, bw, barH);
            dc.FillRoundRect(new RoundRect(rect, 9f), ArcSpecialParts.WithAlpha(col, 0.14f));
            if (fillRatio > 0.01f)
            {
                var fillRect = new Rect(x, barY, bw * fillRatio, barH);
                dc.FillRoundRect(new RoundRect(fillRect, 9f), ArcSpecialParts.WithAlpha(col, 0.34f));
            }
            dc.StrokeRoundRect(new RoundRect(rect, 9f), col, new Stroke(1.6f));
            x += bw + gap;
        }

        // Trailing user query block
        float qw = MathF.Max(18f, w - x);
        var qRect = new Rect(x, barY, qw, barH);
        dc.FillRoundRect(new RoundRect(qRect, 9f), ArcSpecialParts.WithAlpha(tokens.Series2, 0.2f));
        dc.StrokeRoundRect(new RoundRect(qRect, 9f), tokens.Series2, new Stroke(1.6f));

        // Scan cursor beam
        if (scan > 0.02f && scan < 0.98f)
        {
            dc.DrawLine(new Point(scanX, barY - 6f), new Point(scanX, barY + barH + 6f), tokens.Foreground, new Stroke(2f, StrokeCap.Round));
        }

        // TTL countdown track below
        float ttlY = barY + barH + 22f;
        var ttlBg = new Rect(0f, ttlY, w, 7f);
        dc.FillRoundRect(new RoundRect(ttlBg, 3.5f), tokens.ControlTrack);
        float ttlW = w * Math.Clamp(ttlFraction, 0.05f, 1f);
        dc.FillRoundRect(new RoundRect(new Rect(0f, ttlY, ttlW, 7f), 3.5f), state == PromptCacheState.Invalidated ? tokens.Warning : tokens.Success);
    }
}
