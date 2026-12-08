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

/// <summary>Lifecycle status of <see cref="SpeculativeDecoding"/>.</summary>
public enum SpeculativeDecodingStatus
{
    Running,
    Completed,
    Error,
}

/// <summary>Single token with draft acceptance probability and fallback wrong guess.</summary>
public sealed record DecodeToken(string Text, double Ease, string? WrongGuess = null);

/// <summary>
/// Animated explainer of speculative decoding: a fast draft model proposes K tokens ahead and the target model
/// verifies them in one parallel forward pass, comparing speedup against autoregressive baseline decoding.
/// </summary>
public sealed partial class SpeculativeDecoding : Component
{
    private static readonly IReadOnlyList<DecodeToken> DefaultTokens =
    [
        new("Tomorrow", 0.97),
        new(" at", 0.97),
        new(" 7", 0.15, " 9"),
        new(",", 0.97),
        new(" the", 0.97),
        new(" east", 0.18, " north"),
        new(" wing", 0.85, " side"),
        new(" switches", 0.82, " moves"),
        new(" to", 0.97),
        new(" backup", 0.80, " main"),
        new(" power", 0.90, " lights"),
        new(" for", 0.95),
        new(" 25", 0.55, " 30"),
        new(" minutes", 0.95),
        new(",", 0.97),
        new(" while", 0.75, " and"),
        new(" crews", 0.20, " we"),
        new(" replace", 0.86, " check"),
        new(" two", 0.65, " the"),
        new(" old", 0.82, " main"),
        new(" panels", 0.90, " fuses"),
        new(".", 0.99),
    ];

    private static readonly int[] DraftOptions = [2, 3, 4, 6];

    private sealed record PlannedRound(int StartIdx, int DraftCount, int AcceptedCount, bool HasRejection, string? RejectedGuess);

    private readonly State<int> _tick = new(0);
    private readonly State<int> _draftLength = new(4);
    private readonly State<bool> _playing = new(true);
    private IDisposable? _timer;
    private double _roundClock;
    private bool _doneNotified;
    private bool _userControlled;

    public string Title { get; set; } = "Speculative decoding";
    public string DraftLabel { get; set; } = "Draft 1.5B";
    public string TargetLabel { get; set; } = "Target 70B";
    public IReadOnlyList<DecodeToken>? Tokens { get; set; }
    public int DraftLength { get; set; } = 4;
    public bool IsComparing { get; set; } = true;
    public bool AutoPlay { get; set; } = true;
    public Action<int, int, double>? OnCompleted { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _draftLength.Value = Math.Clamp(DraftLength, 2, 6);
        if (!AutoPlay || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _playing.Value = false;
            var rounds = BuildRounds(GetTokens(), _draftLength.Peek());
            _roundClock = rounds.Count;
            _tick.Value = _tick.Peek() + 1;
            return;
        }
        _playing.Value = true;
        ScheduleTick();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<DecodeToken> GetTokens() => Tokens is { Count: > 0 } t ? t : DefaultTokens;

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private static List<PlannedRound> BuildRounds(IReadOnlyList<DecodeToken> toks, int k)
    {
        var rounds = new List<PlannedRound>();
        int idx = 0;
        while (idx < toks.Count)
        {
            int draft = Math.Min(k, toks.Count - idx);
            int accepted = 0;
            bool rejected = false;
            string? wrong = null;
            for (int j = 0; j < draft; j++)
            {
                var tk = toks[idx + j];
                if (tk.Ease < 0.45 && tk.WrongGuess is not null)
                {
                    rejected = true;
                    wrong = tk.WrongGuess;
                    break;
                }
                accepted++;
            }
            rounds.Add(new PlannedRound(idx, draft, accepted, rejected, wrong));
            idx += accepted + 1; // +1 bonus/corrected token from target pass
        }
        return rounds;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek()) return;

        var toks = GetTokens();
        int k = _draftLength.Peek();
        var rounds = BuildRounds(toks, k);
        _roundClock += 0.033 * 0.72;
        if (_roundClock >= rounds.Count && !_doneNotified)
        {
            _doneNotified = true;
            double speedup = ComputeSpeedup(toks.Count, rounds.Count, k);
            OnCompleted?.Invoke(toks.Count, rounds.Count, speedup);
        }
        if (_roundClock >= rounds.Count + 2.0)
        {
            _roundClock = 0.0;
            _doneNotified = false;
        }

        _tick.Value = _tick.Peek() + 1;
        ScheduleTick();
    }

    private static double ComputeSpeedup(int tokenCount, int passes, int k)
    {
        double draftOverhead = k * 0.08;
        double effectivePasses = passes * (1.0 + draftOverhead);
        return effectivePasses > 0 ? tokenCount / effectivePasses : 1.0;
    }

    private void SetDraftK(int k)
    {
        _userControlled = true;
        _draftLength.Value = k;
        _roundClock = 0.0;
        _doneNotified = false;
        _playing.Value = true;
        _tick.Value = _tick.Peek() + 1;
        ScheduleTick();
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
        _ = _tick.Value;
        var tokens = ArcThemeManager.Tokens;
        var toks = GetTokens();
        int k = _draftLength.Value;
        var rounds = BuildRounds(toks, k);
        bool isPlaying = _userControlled ? _playing.Value : (AutoPlay && _playing.Value);

        bool completed = _roundClock >= rounds.Count;
        int curRoundIdx = completed ? Math.Max(0, rounds.Count - 1) : Math.Clamp((int)_roundClock, 0, Math.Max(0, rounds.Count - 1));
        float subT = completed ? 1f : (float)Math.Clamp(_roundClock - curRoundIdx, 0.0, 1.0);
        var curRound = rounds.Count > 0 ? rounds[curRoundIdx] : new PlannedRound(0, 0, 0, false, null);

        int emittedCount = completed
            ? toks.Count
            : Math.Min(toks.Count, curRound.StartIdx + (subT >= 0.65f ? curRound.AcceptedCount + 1 : 0));
        int totalDrafted = 0;
        int totalAccepted = 0;
        for (int i = 0; i <= curRoundIdx && i < rounds.Count; i++)
        {
            totalDrafted += rounds[i].DraftCount;
            totalAccepted += rounds[i].AcceptedCount;
        }
        double acceptRate = totalDrafted > 0 ? (totalAccepted / (double)totalDrafted) * 100.0 : 0;
        double speedup = ComputeSpeedup(toks.Count, Math.Max(1, rounds.Count), k);
        double baselineFrac = Math.Clamp((curRoundIdx + subT) / Math.Max(1.0, toks.Count), 0.0, 1.0);
        double specFrac = Math.Clamp(emittedCount / (double)Math.Max(1, toks.Count), 0.0, 1.0);

        var kBar = new Div { Class = "inline-flex items-center rounded-pill border border-border bg-surface-muted p-0.5 gap-0.5" };
        for (int i = 0; i < DraftOptions.Length; i++)
        {
            int opt = DraftOptions[i];
            bool active = k == opt;
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-pill px-2 py-0.5 text-xs font-medium border-0 cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
                OnClick = _ => SetDraftK(opt),
                Children = [new UIText(FormattableString.Invariant($"K={opt}"))],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = FormattableString.Invariant($"arc-speculative-decoding-k-{opt}");
            kBar.Children.Add(btn);
        }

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
                        ArcSpecialParts.Glyph(ArcIcons.Zap, "size-4 text-accent"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span(FormattableString.Invariant($"{speedup:0.0}× faster"))
                        {
                            Class = "rounded-pill bg-success-subtle px-2 py-0.5 text-[11px] font-semibold tabular-nums text-success",
                        },
                    ],
                },
                kBar,
            ],
        };

        bool comparing = IsComparing;
        var surface = new PaintSurface((dc, bounds) =>
            DrawPipeline(dc, bounds, tokens, curRound, subT, specFrac, baselineFrac, comparing))
        {
            Width = 520f,
            Height = 148f,
            Style = "width: 100%; height: 148px;",
            Class = "block",
        };

        // Token output stream
        var stream = new Div { Class = "flex flex-wrap items-baseline gap-1 rounded-control border border-border-subtle bg-surface-muted/40 p-2.5 min-h-[54px]" };
        for (int i = 0; i < toks.Count; i++)
        {
            bool emitted = i < emittedCount;
            bool inDraft = !completed && i >= curRound.StartIdx && i < curRound.StartIdx + curRound.DraftCount && !emitted;
            if (!emitted && !inDraft) continue;
            bool wasCorrected = emitted && toks[i].Ease < 0.45 && toks[i].WrongGuess is not null;
            stream.Children.Add(new Span(toks[i].Text)
            {
                Class = ArcSpecialParts.Cn(
                    "rounded px-1 py-0.5 text-xs font-mono transition-colors",
                    inDraft
                        ? "border border-dashed border-accent/60 bg-accent-subtle text-accent"
                        : wasCorrected
                            ? "bg-warning-subtle text-warning font-semibold"
                            : "bg-success-subtle/70 text-foreground"),
            });
        }

        var statsRow = new Div
        {
            Class = "grid grid-cols-3 gap-2",
            Children =
            [
                MakeMetric("Pass", FormattableString.Invariant($"{Math.Min(curRoundIdx + 1, rounds.Count)} / {rounds.Count}")),
                MakeMetric("Acceptance", FormattableString.Invariant($"{acceptRate:0}% ({totalAccepted}/{totalDrafted})")),
                MakeMetric("Tokens / pass", FormattableString.Invariant($"{toks.Count / (double)Math.Max(1, rounds.Count):0.0}")),
            ],
        };

        var playBtn = MakeBtn(isPlaying ? ArcIcons.Pause : ArcIcons.Play, isPlaying ? "Pause" : "Play", "arc-speculative-decoding-play", TogglePlay);
        var stepBtn = MakeBtn(ArcIcons.ChevronRight, "Step", "arc-speculative-decoding-step", () =>
        {
            _userControlled = true;
            _playing.Value = false;
            _roundClock = Math.Floor(_roundClock + 0.01) + 1.0;
            if (_roundClock > rounds.Count) _roundClock = 0.0;
            _tick.Value = _tick.Peek() + 1;
        });
        var restartBtn = MakeBtn(ArcIcons.RotateCcw, "Restart", "arc-speculative-decoding-restart", () => SetDraftK(k));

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
                stream,
                statsRow,
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{DraftLabel} drafts {k} → {TargetLabel} verifies in parallel"))
                        {
                            Class = "text-xs text-secondary flex-1 min-w-[180px]",
                        },
                        new Div { Class = "flex items-center gap-1.5", Children = [playBtn, stepBtn, restartBtn] },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-speculative-decoding",
            "flex flex-col gap-3.5 rounded-surface border border-border bg-surface p-5 shadow-resting",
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

    private static UIButton MakeBtn(AwAUI.Svg.SvgDocument glyph, string label, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(glyph, "size-3.5"), new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static void DrawPipeline(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        PlannedRound round,
        float subT,
        double specFrac,
        double baselineFrac,
        bool isComparing)
    {
        float w = bounds.Width;
        float draftBoxW = 68f;
        float targetBoxW = 78f;
        float stageY = 16f;
        float stageH = 68f;

        // Draft model box (left)
        var draftRect = new Rect(6f, stageY + 10f, draftBoxW, stageH - 20f);
        dc.FillRoundRect(new RoundRect(draftRect, 10f), ArcSpecialParts.WithAlpha(tokens.Accent, 0.14f));
        dc.StrokeRoundRect(new RoundRect(draftRect, 10f), tokens.Accent, new Stroke(1.8f));

        // Target verifier box (right)
        var targetRect = new Rect(w - targetBoxW - 6f, stageY, targetBoxW, stageH);
        dc.FillRoundRect(new RoundRect(targetRect, 12f), ArcSpecialParts.WithAlpha(tokens.Success, 0.12f));
        dc.StrokeRoundRect(new RoundRect(targetRect, 12f), tokens.Success, new Stroke(2f));

        // Draft token slots flying in the middle lane
        float laneL = draftRect.Right + 16f;
        float laneR = targetRect.Left - 16f;
        float laneW = MathF.Max(40f, laneR - laneL);
        int count = Math.Max(1, round.DraftCount);
        float gap = 6f;
        float slotW = MathF.Min(42f, (laneW - gap * (count - 1)) / count);
        float totalSlotsW = slotW * count + gap * (count - 1);
        float startX = laneL + (laneW - totalSlotsW) * 0.5f;
        float cy = stageY + stageH * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float sx = startX + i * (slotW + gap);
            bool verified = subT >= 0.55f;
            bool accepted = i < round.AcceptedCount;
            bool rejected = round.HasRejection && i == round.AcceptedCount;
            Color c = !verified
                ? tokens.Accent
                : accepted
                    ? tokens.Success
                    : rejected
                        ? tokens.Danger
                        : tokens.TextMuted;

            float slideOffset = subT < 0.45f ? (1f - Math.Clamp(subT / 0.45f, 0f, 1f)) * -18f : 0f;
            var r = new Rect(sx + slideOffset, cy - 16f, slotW, 32f);
            dc.FillRoundRect(new RoundRect(r, 8f), ArcSpecialParts.WithAlpha(c, verified && !accepted && !rejected ? 0.08f : 0.22f));
            dc.StrokeRoundRect(new RoundRect(r, 8f), c, new Stroke(1.6f));
            ArcSpecialParts.DrawCircle(dc, r.Center.X, r.Center.Y, 4f, c);
        }

        // Speed race bars at bottom
        if (isComparing)
        {
            float barY1 = stageY + stageH + 22f;
            float barY2 = barY1 + 18f;
            float trackW = MathF.Max(40f, w - 12f);

            dc.FillRoundRect(new RoundRect(new Rect(6f, barY1, trackW, 8f), 4f), tokens.ControlTrack);
            dc.FillRoundRect(new RoundRect(new Rect(6f, barY1, trackW * (float)specFrac, 8f), 4f), tokens.Success);

            dc.FillRoundRect(new RoundRect(new Rect(6f, barY2, trackW, 8f), 4f), tokens.ControlTrack);
            dc.FillRoundRect(new RoundRect(new Rect(6f, barY2, trackW * (float)baselineFrac, 8f), 4f), tokens.Series3);
        }
    }
}
