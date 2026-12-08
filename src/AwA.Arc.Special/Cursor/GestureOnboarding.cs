using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Interactive gesture practiced in a <see cref="GestureOnboardingStep"/>.</summary>
public enum GestureKind
{
    Swipe,
    PressAndHold,
    DoubleTap,
    PullToRefresh,
}

/// <summary>One interactive onboarding slide for <see cref="GestureOnboarding"/>.</summary>
public sealed record GestureOnboardingStep(
    string Id,
    GestureKind Gesture,
    string Title,
    string Description,
    string Hint,
    string CompletedLabel,
    string? Label = null);

/// <summary>
/// Interactive gesture-teaching onboarding carousel featuring live mini-interface stages
/// (swipe to archive, press-and-hold to peek, double-tap to like, pull to refresh) with an animated coach indicator.
/// </summary>
public sealed partial class GestureOnboarding : Component
{
    private static readonly TimeSpan s_tick = TimeSpan.FromMilliseconds(33);
    private static readonly GestureOnboardingStep[] s_defaultSteps =
    [
        new("swipe", GestureKind.Swipe, "Swipe to archive",
            "Drag the unread message left past the threshold to tuck it out of your inbox cleanly.",
            "Swipe the top card left", "Archived", "Swipe"),
        new("press-and-hold", GestureKind.PressAndHold, "Press and hold to peek",
            "Hold down on the highlighted tile until the radial ring fills to lift a quick preview.",
            "Press and hold the photo tile", "Peek opened", "Press & hold"),
        new("double-tap", GestureKind.DoubleTap, "Double tap to like",
            "Tap twice anywhere on the photo post to drop a springy heart reaction.",
            "Double tap the photo card", "Liked", "Double tap"),
        new("pull-to-refresh", GestureKind.PullToRefresh, "Pull to refresh",
            "Drag the activity feed downward until the ring turns active, then release to refresh.",
            "Pull the feed downward", "Refreshed", "Pull"),
    ];

    private readonly Ref<Element> _stageRef = new();
    private readonly State<int> _currentIndex = new(0);
    private readonly State<bool> _tourCompleted = new(false);
    private readonly State<int> _doneVersion = new(0);

    private readonly HashSet<string> _doneIds = new(StringComparer.Ordinal);
    private double _coachPhase;
    private bool _dragging;
    private long _pointerId = -1;
    private Point _dragStart;
    private float _swipeOffset;
    private float _pullOffset;
    private bool _holding;
    private double _holdProgress;
    private double _lastTapSec = -10.0;
    private double _clockSec;
    private double _heartBurst;
    private IDisposable? _timer;
    private IDisposable? _advanceTimer;

    /// <summary>Optional custom slides; defaults to the four curated gesture steps.</summary>
    public IReadOnlyList<GestureOnboardingStep>? Steps { get; set; }

    /// <summary>Optional controlled active slide index.</summary>
    public int? CurrentIndex { get; set; }

    /// <summary>Whether completing a step automatically advances to the next slide (default true).</summary>
    public bool AutoAdvance { get; set; } = true;

    /// <summary>Whether to show the Skip control (default true).</summary>
    public bool ShowSkip { get; set; } = true;

    /// <summary>Whether to show the step progress selector pills (default true).</summary>
    public bool ShowProgress { get; set; } = true;

    /// <summary>Accessible name for the onboarding carousel.</summary>
    public string Label { get; set; } = "Gesture onboarding";

    /// <summary>Invoked whenever an individual gesture step is completed.</summary>
    public Action<GestureOnboardingStep, int>? OnStepCompleted { get; set; }

    /// <summary>Invoked when the entire tour finishes.</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Invoked when the user skips the tour.</summary>
    public Action? OnSkipped { get; set; }

    /// <summary>Invoked when the active slide index changes.</summary>
    public Action<int>? OnSelectionChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Creates the four default gesture onboarding slides.</summary>
    public static IReadOnlyList<GestureOnboardingStep> CreateDefaultSteps() => s_defaultSteps;

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
        _advanceTimer?.Dispose();
        _advanceTimer = null;
    }

    protected override Node Build()
    {
        _ = _doneVersion.Value;
        var steps = Steps is { Count: > 0 } custom ? custom : s_defaultSteps;
        bool completed = _tourCompleted.Value;
        int idx = Math.Clamp(CurrentIndex ?? _currentIndex.Value, 0, steps.Count - 1);
        var step = steps[idx];
        bool stepDone = _doneIds.Contains(step.Id);

        if (!completed && ArcThemeManager.MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer(steps, idx);
        }

        if (completed)
        {
            var replayBtn = new UIButton
            {
                Class = "inline-flex h-9 items-center gap-1.5 rounded-pill bg-foreground px-4 text-xs font-semibold text-background hover:opacity-90 cursor-pointer",
                OnClick = _ => Replay(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none"), new UIText("Replay tour")],
            };
            replayBtn.Attributes["type"] = "button";
            replayBtn.Attributes["data-slot"] = "arc-gesture-onboarding-replay";

            var summary = new Div
            {
                Role = Role.Region,
                AriaLabel = Label,
                Children =
                [
                    new Div
                    {
                        Class = "flex size-12 items-center justify-center rounded-pill bg-success-subtle text-success",
                        Children = [ArcSpecialParts.Glyph(ArcIcons.Check, "size-6 pointer-events-none")],
                    },
                    new UIText("You're all set") { Class = "text-lg font-semibold text-foreground" },
                    new UIText(FormattableString.Invariant($"Completed {_doneIds.Count} of {steps.Count} gesture exercises."))
                    {
                        Class = "text-xs text-secondary text-center max-w-[260px]",
                    },
                    replayBtn,
                ],
            };
            return ArcSpecialParts.Style(
                summary,
                "arc-gesture-onboarding",
                "flex w-full max-w-[420px] flex-col items-center justify-center gap-3 rounded-surface border border-border bg-surface-raised p-8 text-foreground shadow-raised",
                Class,
                Rest);
        }

        const float stageW = 340f;
        const float stageH = 220f;

        var surface = new DrawingSurface(ctx =>
        {
            var curSteps = Steps is { Count: > 0 } c ? c : s_defaultSteps;
            int curIdx = Math.Clamp(CurrentIndex ?? _currentIndex.Peek(), 0, curSteps.Count - 1);
            var curStep = curSteps[curIdx];
            PaintStage(ctx.DrawingContext, ctx.ContentBox, curStep.Gesture, _doneIds.Contains(curStep.Id), ArcThemeManager.Tokens);
        })
        {
            Ref = _stageRef,
            Width = stageW,
            Height = stageH,
            TabIndex = 0,
            AriaLabel = step.Hint,
            Class = "block cursor-grab active:cursor-grabbing select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[18px]",
            Style = FormattableString.Invariant($"width:{stageW:0}px;height:{stageH:0}px;"),
            OnPointerDown = e => HandlePointerDown(e, steps, idx),
            OnPointerMove = e => HandlePointerMove(e, steps, idx),
            OnPointerUp = e => HandlePointerUp(e, steps, idx),
            OnPointerCancel = e => HandlePointerUp(e, steps, idx),
            OnKeyDown = e => HandleKeyDown(e, steps, idx),
        };
        surface.Attributes["data-slot"] = "arc-gesture-onboarding-stage";

        var stageFrame = new Div
        {
            Class = "relative overflow-hidden rounded-[20px] border border-border bg-surface-muted/60 p-1.5",
            Children =
            [
                surface,
                new Div
                {
                    Class = ArcSpecialParts.Cn(
                        "pointer-events-none absolute top-3 right-3 inline-flex items-center gap-1 rounded-pill px-2.5 py-1 text-[11px] font-semibold shadow-resting",
                        stepDone ? "bg-success text-accent-foreground" : "bg-surface-raised/90 text-secondary border border-border"),
                    Children = stepDone
                        ? [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none"), new UIText(step.CompletedLabel)]
                        : [new UIText(step.Hint)],
                },
            ],
        };

        var children = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new UIText(FormattableString.Invariant($"STEP {idx + 1} OF {steps.Count}"))
                    {
                        Class = "text-[11px] font-semibold tracking-wider text-muted uppercase tabular-nums",
                    },
                    new UIText(FormattableString.Invariant($"{_doneIds.Count}/{steps.Count} mastered"))
                    {
                        Class = "text-xs font-medium text-accent tabular-nums",
                    },
                ],
            },
            stageFrame,
            new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new UIText(step.Title) { Class = "text-base font-semibold text-foreground" },
                    new UIText(step.Description) { Class = "text-xs leading-relaxed text-secondary" },
                ],
            },
        };

        if (ShowProgress)
        {
            var pills = new NodeList();
            for (int i = 0; i < steps.Count; i++)
            {
                int captured = i;
                var s = steps[i];
                bool isCurrent = i == idx;
                bool isDone = _doneIds.Contains(s.Id);
                var pill = new UIButton
                {
                    Key = s.Id,
                    Class = ArcSpecialParts.Cn(
                        "inline-flex h-7 items-center gap-1 rounded-pill px-2.5 text-[11px] font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isCurrent
                            ? "bg-foreground text-background"
                            : isDone
                                ? "bg-success-subtle text-success"
                                : "bg-surface-muted text-secondary hover:text-foreground"),
                    OnClick = _ => SelectStep(captured),
                    Children = isDone
                        ? [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none"), new UIText(s.Label ?? s.Title)]
                        : [new UIText(s.Label ?? s.Title)],
                };
                pill.Attributes["type"] = "button";
                pill.Attributes["data-slot"] = "arc-gesture-onboarding-step";
                pills.Add(pill);
            }
            children.Add(new Div { Class = "flex flex-wrap items-center gap-1.5", Children = pills });
        }

        var prevBtn = new UIButton
        {
            Disabled = idx == 0,
            Class = "inline-flex h-8 items-center gap-1 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 disabled:pointer-events-none cursor-pointer",
            OnClick = _ => SelectStep(Math.Max(0, idx - 1)),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-3.5 pointer-events-none"), new UIText("Back")],
        };
        prevBtn.Attributes["type"] = "button";
        prevBtn.Attributes["data-slot"] = "arc-gesture-onboarding-prev";

        var rightBtns = new NodeList();
        if (ShowSkip)
        {
            var skipBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center rounded-pill px-2.5 text-xs font-medium text-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _tourCompleted.Value = true;
                    OnSkipped?.Invoke();
                },
                Children = [new UIText("Skip")],
            };
            skipBtn.Attributes["type"] = "button";
            skipBtn.Attributes["data-slot"] = "arc-gesture-onboarding-skip";
            rightBtns.Add(skipBtn);
        }

        bool isLast = idx == steps.Count - 1;
        var nextBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1 rounded-pill bg-accent px-3.5 text-xs font-semibold text-accent-foreground hover:bg-accent-strong cursor-pointer",
            OnClick = _ =>
            {
                if (isLast)
                {
                    _tourCompleted.Value = true;
                    OnCompleted?.Invoke();
                }
                else
                {
                    SelectStep(idx + 1);
                }
            },
            Children = isLast
                ? [new UIText("Finish"), ArcSpecialParts.Glyph(ArcIcons.Check, "size-3.5 pointer-events-none")]
                : [new UIText("Next"), ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5 pointer-events-none")],
        };
        nextBtn.Attributes["type"] = "button";
        nextBtn.Attributes["data-slot"] = "arc-gesture-onboarding-next";
        rightBtns.Add(nextBtn);

        children.Add(new Div
        {
            Class = "flex items-center justify-between pt-1",
            Children = [prevBtn, new Div { Class = "flex items-center gap-1.5", Children = rightBtns }],
        });

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children = children,
        };
        return ArcSpecialParts.Style(
            root,
            "arc-gesture-onboarding",
            "flex w-full max-w-[388px] flex-col gap-3 rounded-surface border border-border bg-surface-raised p-4 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private void SelectStep(int next)
    {
        _dragging = false;
        _holding = false;
        _swipeOffset = 0f;
        _pullOffset = 0f;
        _holdProgress = 0.0;
        _heartBurst = 0.0;
        _currentIndex.Value = next;
        OnSelectionChanged?.Invoke(next);
    }

    private void Replay()
    {
        _doneIds.Clear();
        _tourCompleted.Value = false;
        SelectStep(0);
    }

    private void CompleteStep(IReadOnlyList<GestureOnboardingStep> steps, int idx)
    {
        var step = steps[idx];
        bool added = _doneIds.Add(step.Id);
        if (added)
        {
            OnStepCompleted?.Invoke(step, idx);
        }
        _doneVersion.Update(v => v + 1);
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (AutoAdvance && Root?.Clock is not null)
        {
            _advanceTimer?.Dispose();
            _advanceTimer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(750), () =>
            {
                _advanceTimer = null;
                if (_currentIndex.Peek() != idx || _tourCompleted.Peek()) return;
                if (idx + 1 < steps.Count)
                {
                    SelectStep(idx + 1);
                }
                else
                {
                    _tourCompleted.Value = true;
                    OnCompleted?.Invoke();
                }
            });
        }
    }

    private void EnsureTimer(IReadOnlyList<GestureOnboardingStep> steps, int idx)
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_tick, () => Tick(steps, idx));
    }

    private void Tick(IReadOnlyList<GestureOnboardingStep> steps, int idx)
    {
        _timer = null;
        if (_tourCompleted.Peek()) return;
        double dt = s_tick.TotalSeconds;
        _clockSec += dt;
        _coachPhase = (_coachPhase + dt * 0.45) % 1.0;

        if (_holding)
        {
            _holdProgress = Math.Min(1.0, _holdProgress + dt / 0.55);
            if (_holdProgress >= 1.0)
            {
                _holding = false;
                CompleteStep(steps, idx);
            }
        }
        else if (_holdProgress > 0.0)
        {
            _holdProgress = Math.Max(0.0, _holdProgress - dt * 2.5);
        }

        if (_heartBurst > 0.0)
        {
            _heartBurst = Math.Max(0.0, _heartBurst - dt * 1.6);
        }

        if (!_dragging)
        {
            _swipeOffset *= 0.82f;
            _pullOffset *= 0.82f;
        }

        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer(steps, CurrentIndex ?? _currentIndex.Peek());
        }
    }

    private void HandlePointerDown(PointerEvent e, IReadOnlyList<GestureOnboardingStep> steps, int idx)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        var step = steps[idx];
        var pt = ToLocalPoint(e);
        _pointerId = e.PointerId;
        _dragStart = pt;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);

        if (step.Gesture == GestureKind.Swipe || step.Gesture == GestureKind.PullToRefresh)
        {
            _dragging = true;
        }
        else if (step.Gesture == GestureKind.PressAndHold)
        {
            _holding = true;
            _holdProgress = 0.05;
            EnsureTimer(steps, idx);
        }
        else if (step.Gesture == GestureKind.DoubleTap)
        {
            if (_clockSec - _lastTapSec <= 0.45)
            {
                _heartBurst = 1.0;
                _lastTapSec = -10.0;
                CompleteStep(steps, idx);
            }
            else
            {
                _lastTapSec = _clockSec;
            }
        }
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandlePointerMove(PointerEvent e, IReadOnlyList<GestureOnboardingStep> steps, int idx)
    {
        if (!_dragging || e.PointerId != _pointerId) return;
        var pt = ToLocalPoint(e);
        var gesture = steps[idx].Gesture;
        if (gesture == GestureKind.Swipe)
        {
            _swipeOffset = Math.Clamp(pt.X - _dragStart.X, -150f, 12f);
        }
        else if (gesture == GestureKind.PullToRefresh)
        {
            float raw = MathF.Max(0f, pt.Y - _dragStart.Y);
            _pullOffset = 72f * (1f - MathF.Exp(-raw / 72f));
        }
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandlePointerUp(PointerEvent e, IReadOnlyList<GestureOnboardingStep> steps, int idx)
    {
        if (e.PointerId != _pointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _pointerId = -1;
        var gesture = steps[idx].Gesture;

        if (_dragging && gesture == GestureKind.Swipe && _swipeOffset < -72f)
        {
            CompleteStep(steps, idx);
        }
        else if (_dragging && gesture == GestureKind.PullToRefresh && _pullOffset > 44f)
        {
            CompleteStep(steps, idx);
        }
        _dragging = false;
        _holding = false;
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandleKeyDown(KeyEvent e, IReadOnlyList<GestureOnboardingStep> steps, int idx)
    {
        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
        {
            e.PreventDefault();
            CompleteStep(steps, idx);
        }
    }

    private void PaintStage(DrawingContext dc, Rect rect, GestureKind gesture, bool done, ArcDesignTokens tokens)
    {
        dc.FillRoundRect(new RoundRect(rect, 16f), tokens.Surface);
        float pad = 18f;
        float w = rect.Width - pad * 2f;

        if (gesture == GestureKind.Swipe)
        {
            // Archive tray revealed behind row 0
            var row0 = new Rect(rect.Left + pad, rect.Top + 44f, w, 46f);
            dc.FillRoundRect(new RoundRect(row0, 12f), tokens.Accent);

            float dx = done ? -w * 0.85f : _swipeOffset;
            var card0 = new Rect(row0.Left + dx, row0.Top, row0.Width, row0.Height);
            dc.FillRoundRect(new RoundRect(card0, 12f), tokens.SurfaceRaised);
            dc.StrokeRoundRect(new RoundRect(card0, 12f), tokens.Border, new Stroke(1f));
            ArcSpecialParts.DrawCircle(dc, card0.Left + 22f, card0.Center.Y, 10f, tokens.AccentSubtle);
            dc.FillRoundRect(new RoundRect(new Rect(card0.Left + 42f, card0.Top + 12f, 110f, 8f), 4f), tokens.Foreground);
            dc.FillRoundRect(new RoundRect(new Rect(card0.Left + 42f, card0.Top + 26f, 160f, 6f), 3f), tokens.TextMuted);

            for (int r = 1; r <= 2; r++)
            {
                var row = new Rect(rect.Left + pad, rect.Top + 44f + r * 54f, w, 44f);
                dc.FillRoundRect(new RoundRect(row, 12f), tokens.SurfaceMuted);
                dc.FillRoundRect(new RoundRect(new Rect(row.Left + 16f, row.Top + 13f, 96f, 7f), 3.5f), tokens.TextSecondary);
                dc.FillRoundRect(new RoundRect(new Rect(row.Left + 16f, row.Top + 26f, 140f, 5f), 2.5f), ArcSpecialParts.WithAlpha(tokens.TextMuted, 0.6f));
            }

            if (!done && !_dragging)
            {
                float u = (float)_coachPhase;
                float cx = row0.Right - 42f - u * 110f;
                DrawCoachDot(dc, cx, row0.Center.Y, 1f - MathF.Abs(u * 2f - 1f), tokens.Accent);
            }
        }
        else if (gesture == GestureKind.PressAndHold)
        {
            float tileW = (w - 10f) * 0.5f;
            float tileH = 74f;
            Color[] tileColors = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                var tile = new Rect(rect.Left + pad + col * (tileW + 10f), rect.Top + 42f + row * (tileH + 10f), tileW, tileH);
                float lift = i == 0 && (done || _holding) ? 4f : 0f;
                var lifted = new Rect(tile.Left - lift * 0.5f, tile.Top - lift * 0.5f, tile.Width + lift, tile.Height + lift);
                dc.FillRoundRect(new RoundRect(lifted, 12f), ArcSpecialParts.WithAlpha(tileColors[i], i == 0 ? 0.85f : 0.32f));
                if (i == 0 && (_holdProgress > 0.02 || done))
                {
                    double sweep = (done ? 1.0 : _holdProgress) * Math.PI * 2.0;
                    var arc = ArcSpecialParts.BuildArcPath(lifted.Center.X, lifted.Center.Y, 18f, -Math.PI * 0.5, sweep, 32);
                    dc.StrokePath(arc, Color.FromRgba(255, 255, 255, 235), new Stroke(3.2f, StrokeCap.Round));
                }
            }
            if (!done && !_holding)
            {
                float pulse = 0.5f + 0.5f * MathF.Sin((float)(_coachPhase * Math.PI * 2.0));
                DrawCoachDot(dc, rect.Left + pad + tileW * 0.5f, rect.Top + 42f + tileH * 0.5f, pulse, Color.FromRgba(255, 255, 255, 230));
            }
        }
        else if (gesture == GestureKind.DoubleTap)
        {
            var card = new Rect(rect.Left + pad, rect.Top + 40f, w, 152f);
            var bg = new LinearGradientBrush(
                new Point(card.Left, card.Top),
                new Point(card.Right, card.Bottom),
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Series1, 0.85f)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Series2, 0.9f)),
                ]);
            dc.FillRoundRect(new RoundRect(card, 14f), (Paint)bg);
            ArcSpecialParts.DrawCircle(dc, card.Left + 54f, card.Top + 44f, 18f, Color.FromRgba(255, 240, 200, 170));

            if (done || _heartBurst > 0.01)
            {
                float scale = done ? 1.0f : (float)(0.6 + 0.6 * _heartBurst);
                ArcSpecialParts.DrawCircle(dc, card.Center.X, card.Center.Y, 24f * scale, Color.FromRgba(255, 255, 255, 235));
                ArcSpecialParts.DrawCircle(dc, card.Center.X, card.Center.Y, 12f * scale, tokens.Danger);
            }
            else
            {
                float tap = (float)(_coachPhase * 2.0 % 1.0);
                DrawCoachDot(dc, card.Center.X, card.Center.Y, 1f - tap, Color.FromRgba(255, 255, 255, 230));
            }
        }
        else
        {
            float pull = done ? 26f : _pullOffset;
            float ringAlpha = Math.Clamp(pull / 44f, 0.25f, 1f);
            var spinArc = ArcSpecialParts.BuildArcPath(rect.Center.X, rect.Top + 48f, 10f, -Math.PI * 0.5 + _coachPhase * Math.PI * 2.0, Math.PI * 1.4 * ringAlpha, 24);
            dc.StrokePath(spinArc, pull > 40f || done ? tokens.Accent : tokens.TextMuted, new Stroke(2.5f, StrokeCap.Round));

            int rows = done ? 3 : 2;
            for (int r = 0; r < rows; r++)
            {
                var row = new Rect(rect.Left + pad, rect.Top + 70f + pull + r * 44f, w, 36f);
                if (row.Bottom > rect.Bottom - 6f) break;
                bool isNew = done && r == 0;
                dc.FillRoundRect(new RoundRect(row, 10f), isNew ? tokens.AccentSubtle : tokens.SurfaceMuted);
                dc.FillRoundRect(new RoundRect(new Rect(row.Left + 14f, row.Center.Y - 3.5f, isNew ? 130f : 108f, 7f), 3.5f), isNew ? tokens.Accent : tokens.TextSecondary);
            }

            if (!done && !_dragging)
            {
                float u = (float)_coachPhase;
                DrawCoachDot(dc, rect.Center.X, rect.Top + 82f + u * 64f, 1f - MathF.Abs(u * 2f - 1f), tokens.Accent);
            }
        }
    }

    private static void DrawCoachDot(DrawingContext dc, float x, float y, float alpha, Color accent)
    {
        float a = Math.Clamp(alpha, 0.1f, 1f);
        ArcSpecialParts.DrawCircle(dc, x, y, 16f, ArcSpecialParts.WithAlpha(accent, a * 0.22f));
        ArcSpecialParts.StrokeCircle(dc, x, y, 11f, ArcSpecialParts.WithAlpha(accent, a * 0.85f), new Stroke(2f));
        ArcSpecialParts.DrawCircle(dc, x, y, 4.5f, ArcSpecialParts.WithAlpha(accent, a));
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _stageRef.Current ?? e.CurrentTarget;
        if (el is null) return e.Position;
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f) b = el.GetBoundingClientRect();
        return new Point(Math.Clamp(e.Position.X - b.Left, 0f, MathF.Max(0f, b.Width)),
                         Math.Clamp(e.Position.Y - b.Top, 0f, MathF.Max(0f, b.Height)));
    }
}
