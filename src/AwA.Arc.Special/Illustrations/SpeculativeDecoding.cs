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
/// verifies them in one parallel forward pass with a luminous verification beam and speed-comparison bars.
/// Continuous frames paint via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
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

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _phaseKey = new(0);
    private readonly State<int> _draftLength = new(4);
    private readonly State<bool> _playing = new(true);
    private IDisposable? _timer;
    private double _roundClock;
    private bool _doneNotified;
    private bool _userControlled;
    private int _lastPhaseKey = -1;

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
            SyncDiscretePhase(rounds.Count);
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
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(28), OnTick);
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
            idx += accepted + 1;
        }
        return rounds;
    }

    private void SyncDiscretePhase(int roundCount)
    {
        bool completed = _roundClock >= roundCount;
        int curRoundIdx = completed ? Math.Max(0, roundCount - 1) : Math.Clamp((int)_roundClock, 0, Math.Max(0, roundCount - 1));
        float subT = completed ? 1f : (float)Math.Clamp(_roundClock - curRoundIdx, 0.0, 1.0);
        int subPhase = completed ? 2 : (subT >= 0.65f ? 1 : 0);
        int key = curRoundIdx * 10 + subPhase;
        if (key != _lastPhaseKey)
        {
            _lastPhaseKey = key;
            _phaseKey.Value = key;
        }
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek() || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;

        var toks = GetTokens();
        int k = _draftLength.Peek();
        var rounds = BuildRounds(toks, k);
        _roundClock += 0.028 * 0.72;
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

        SyncDiscretePhase(rounds.Count);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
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
        _lastPhaseKey = -1;
        _playing.Value = true;
        SyncDiscretePhase(BuildRounds(GetTokens(), k).Count);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private void TogglePlay()
    {
        _userControlled = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next) ScheduleTick();
        else
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    protected override Node Build()
    {
        _ = _phaseKey.Value;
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

        var surface = new DrawingSurface(ctx =>
        {
            var curToks = GetTokens();
            var curRounds = BuildRounds(curToks, _draftLength.Peek());
            bool comp = _roundClock >= curRounds.Count;
            int ri = comp ? Math.Max(0, curRounds.Count - 1) : Math.Clamp((int)_roundClock, 0, Math.Max(0, curRounds.Count - 1));
            float st = comp ? 1f : (float)Math.Clamp(_roundClock - ri, 0.0, 1.0);
            var rnd = curRounds.Count > 0 ? curRounds[ri] : new PlannedRound(0, 0, 0, false, null);
            int emit = comp ? curToks.Count : Math.Min(curToks.Count, rnd.StartIdx + (st >= 0.65f ? rnd.AcceptedCount + 1 : 0));
            double baseFrac = Math.Clamp((ri + st) / Math.Max(1.0, curToks.Count), 0.0, 1.0);
            double spFrac = Math.Clamp(emit / (double)Math.Max(1, curToks.Count), 0.0, 1.0);
            DrawPipeline(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, rnd, st, spFrac, baseFrac, IsComparing);
        })
        {
            Ref = _surfaceRef,
            Width = 540f,
            Height = 160f,
            Style = "width: 100%; height: 160px;",
            Class = "block",
        };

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
            _timer?.Dispose();
            _timer = null;
            _roundClock = Math.Floor(_roundClock + 0.01) + 1.0;
            if (_roundClock > rounds.Count) _roundClock = 0.0;
            SyncDiscretePhase(rounds.Count);
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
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
        float draftBoxW = 72f;
        float targetBoxW = 82f;
        float stageY = 14f;
        float stageH = 74f;
        float cy = stageY + stageH * 0.5f;

        // Data-flow conduit rails linking Draft -> Slots -> Target
        var draftRect = new Rect(6f, stageY + 11f, draftBoxW, stageH - 22f);
        var targetRect = new Rect(w - targetBoxW - 6f, stageY, targetBoxW, stageH);

        dc.DrawLine(new Point(draftRect.Right, cy), new Point(targetRect.Left, cy), ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.45f), new Stroke(1.6f));

        // Draft model node (left) with luminous gradient
        var draftGrad = new LinearGradientBrush(
            draftRect.TopLeft,
            draftRect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.24f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.08f)),
            ]);
        dc.FillRoundRect(new RoundRect(draftRect, 11f), new Paint(draftGrad));
        dc.StrokeRoundRect(new RoundRect(draftRect, 11f), tokens.Accent, new Stroke(1.8f));
        // Draft mini neural layers
        for (int b = 0; b < 3; b++)
        {
            float bx = draftRect.Left + 18f + b * 17f;
            ArcSpecialParts.DrawCircle(dc, bx, cy - 8f, 3f, tokens.Accent);
            ArcSpecialParts.DrawCircle(dc, bx, cy + 8f, 3f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.65f));
        }

        // Target 70B parallel verifier node (right)
        var targetGrad = new LinearGradientBrush(
            targetRect.TopLeft,
            targetRect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Success, 0.24f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Series2, 0.08f)),
            ]);
        dc.FillRoundRect(new RoundRect(targetRect, 13f), new Paint(targetGrad));
        dc.StrokeRoundRect(new RoundRect(targetRect, 13f), tokens.Success, new Stroke(2f));
        for (int r = 0; r < 3; r++)
        {
            float ry = targetRect.Top + 18f + r * 18f;
            dc.FillRoundRect(new RoundRect(new Rect(targetRect.Left + 14f, ry, targetBoxW - 28f, 5f), 2.5f),
                ArcSpecialParts.WithAlpha(tokens.Success, subT >= 0.48f ? 0.85f : 0.35f));
        }

        // Draft token slots flying in the middle lane
        float laneL = draftRect.Right + 16f;
        float laneR = targetRect.Left - 16f;
        float laneW = MathF.Max(40f, laneR - laneL);
        int count = Math.Max(1, round.DraftCount);
        float gap = 7f;
        float slotW = MathF.Min(44f, (laneW - gap * (count - 1)) / count);
        float totalSlotsW = slotW * count + gap * (count - 1);
        float startX = laneL + (laneW - totalSlotsW) * 0.5f;

        // Parallel verification scan wave sweeping left-to-right during subT 0.45..0.72
        if (subT >= 0.44f && subT <= 0.78f)
        {
            float beamU = (subT - 0.44f) / 0.34f;
            float beamX = startX - 6f + beamU * (totalSlotsW + 12f);
            var beamGrad = new LinearGradientBrush(
                new Point(beamX - 24f, cy),
                new Point(beamX + 6f, cy),
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Success, 0f)),
                    new GradientStop(0.8f, ArcSpecialParts.WithAlpha(tokens.Success, 0.36f)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Success, 0f)),
                ]);
            dc.FillRect(new Rect(beamX - 24f, stageY + 6f, 30f, stageH - 12f), new Paint(beamGrad));
            dc.DrawLine(new Point(beamX, stageY + 8f), new Point(beamX, stageY + stageH - 8f), tokens.Success, new Stroke(2f, StrokeCap.Round));
        }

        for (int i = 0; i < count; i++)
        {
            float sx = startX + i * (slotW + gap);
            bool verified = subT >= 0.50f + (i / (float)Math.Max(1, count)) * 0.20f;
            bool accepted = i < round.AcceptedCount;
            bool rejected = round.HasRejection && i == round.AcceptedCount;
            Color c = !verified
                ? tokens.Accent
                : accepted
                    ? tokens.Success
                    : rejected
                        ? tokens.Danger
                        : tokens.TextMuted;

            float launchDelay = i * 0.06f;
            float slideU = Math.Clamp((subT - launchDelay) / 0.32f, 0f, 1f);
            float slideOffset = (1f - slideU) * (1f - slideU) * -22f;
            var r = new Rect(sx + slideOffset, cy - 18f, slotW, 36f);

            if (verified && (accepted || rejected))
            {
                dc.FillRoundRect(new RoundRect(r.Inflate(3f), 10f), ArcSpecialParts.WithAlpha(c, 0.14f));
            }
            dc.FillRoundRect(new RoundRect(r, 9f), ArcSpecialParts.WithAlpha(c, verified && !accepted && !rejected ? 0.08f : 0.22f));
            dc.StrokeRoundRect(new RoundRect(r, 9f), c, new Stroke(verified && (accepted || rejected) ? 2f : 1.5f));
            ArcSpecialParts.DrawCircle(dc, r.Center.X, r.Center.Y, verified && accepted ? 4.8f : 3.8f, c);
        }

        // Speed race comparison bars at bottom
        if (isComparing)
        {
            float barY1 = stageY + stageH + 22f;
            float barY2 = barY1 + 19f;
            float trackW = MathF.Max(40f, w - 12f);

            dc.FillRoundRect(new RoundRect(new Rect(6f, barY1, trackW, 9f), 4.5f), tokens.ControlTrack);
            float specW = MathF.Max(8f, trackW * (float)specFrac);
            var specGrad = new LinearGradientBrush(
                new Point(6f, barY1),
                new Point(6f + specW, barY1),
                [
                    new GradientStop(0f, tokens.Accent),
                    new GradientStop(1f, tokens.Success),
                ]);
            dc.FillRoundRect(new RoundRect(new Rect(6f, barY1, specW, 9f), 4.5f), new Paint(specGrad));

            dc.FillRoundRect(new RoundRect(new Rect(6f, barY2, trackW, 8f), 4f), tokens.ControlTrack);
            dc.FillRoundRect(new RoundRect(new Rect(6f, barY2, MathF.Max(6f, trackW * (float)baselineFrac), 8f), 4f), tokens.Series3);
        }
    }
}
