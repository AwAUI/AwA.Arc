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

/// <summary>Interaction state of <see cref="SlideToConfirm"/>.</summary>
public enum SlideToConfirmState
{
    Idle,
    Dragging,
    Pending,
    Confirmed,
    Error,
}

/// <summary>
/// Tactile slide-to-confirm capsule track: drag the circular handle past the threshold (or press Enter/Space)
/// with spring return on early release, liquid progress fill, track swell physics, and confirmation feedback.
/// </summary>
public sealed partial class SlideToConfirm : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<SlideToConfirmState> _state = new(SlideToConfirmState.Idle);
    private readonly Ref<Element> _trackRef = new();
    private IDisposable? _timer;
    private double _progress;
    private double _progressVel;
    private double _targetProgress;
    private double _shimmerPhase;
    private double _stateElapsed;
    private long _activePointerId = -1;
    private bool _isDragging;

    public string Label { get; set; } = "Slide to confirm";
    public string PendingLabel { get; set; } = "Confirming...";
    public string ConfirmedLabel { get; set; } = "Confirmed";
    public string ErrorLabel { get; set; } = "Failed — slide again";
    public double Threshold { get; set; } = 0.85;
    public int? ResetAfterMs { get; set; } = 2400;
    public Color? AccentColor { get; set; }
    public Func<bool>? OnConfirm { get; set; }
    public Action? OnConfirmed { get; set; }
    public Action<SlideToConfirmState>? OnStateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            ScheduleTick();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(25), OnTick);
    }

    private void SetState(SlideToConfirmState next)
    {
        if (_state.Peek() == next) return;
        _state.Value = next;
        _stateElapsed = 0.0;
        OnStateChanged?.Invoke(next);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        var st = _state.Peek();
        _shimmerPhase = (_shimmerPhase + 0.025 * 0.75) % 1.0;

        bool active = st == SlideToConfirmState.Idle && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!_isDragging)
        {
            active |= ArcSpecialParts.StepSpring(ref _progress, ref _progressVel, _targetProgress, 0.025, ArcMotionPresets.Snappy);
        }

        if (st == SlideToConfirmState.Pending)
        {
            _stateElapsed += 0.025;
            active = true;
            if (_stateElapsed >= 0.55)
            {
                bool ok = OnConfirm is null || OnConfirm();
                if (ok)
                {
                    SetState(SlideToConfirmState.Confirmed);
                    OnConfirmed?.Invoke();
                }
                else
                {
                    _targetProgress = 0.0;
                    SetState(SlideToConfirmState.Error);
                }
            }
        }
        else if (st is SlideToConfirmState.Confirmed or SlideToConfirmState.Error && ResetAfterMs is { } ms && ms > 0)
        {
            _stateElapsed += 0.025;
            active = true;
            if (_stateElapsed >= ms / 1000.0)
            {
                _targetProgress = 0.0;
                SetState(SlideToConfirmState.Idle);
            }
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (active || _isDragging) ScheduleTick();
    }

    private double PointerFraction(PointerEvent e)
    {
        if (_trackRef.Current is not { } el) return _progress;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float pad = 26f;
        float span = MathF.Max(1f, rect.Width - pad * 2f);
        return Math.Clamp((e.Position.X - rect.Left - pad) / span, 0.0, 1.0);
    }

    private void OnPointerDownTrack(PointerEvent e)
    {
        var st = _state.Peek();
        if (st is SlideToConfirmState.Pending or SlideToConfirmState.Confirmed) return;
        _isDragging = true;
        _activePointerId = e.PointerId;
        _progress = PointerFraction(e);
        _targetProgress = _progress;
        _progressVel = 0.0;
        SetState(SlideToConfirmState.Dragging);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private void OnPointerMoveTrack(PointerEvent e)
    {
        if (!_isDragging || e.PointerId != _activePointerId) return;
        _progress = PointerFraction(e);
        _targetProgress = _progress;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void OnPointerEndTrack(PointerEvent e, bool commit)
    {
        if (!_isDragging || e.PointerId != _activePointerId) return;
        _isDragging = false;
        _activePointerId = -1;

        double threshold = Math.Clamp(Threshold, 0.5, 0.98);
        if (commit && _progress >= threshold)
        {
            TriggerConfirm();
        }
        else
        {
            _targetProgress = 0.0;
            SetState(SlideToConfirmState.Idle);
            ScheduleTick();
        }
    }

    private void TriggerConfirm()
    {
        _targetProgress = 1.0;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _progress = 1.0;
            bool ok = OnConfirm is null || OnConfirm();
            SetState(ok ? SlideToConfirmState.Confirmed : SlideToConfirmState.Error);
            if (ok) OnConfirmed?.Invoke();
            return;
        }
        SetState(SlideToConfirmState.Pending);
        ScheduleTick();
    }

    protected override Node Build()
    {
        var state = _state.Value;
        float progress = (float)Math.Clamp(_progress, 0.0, 1.0);

        string labelText = state switch
        {
            SlideToConfirmState.Pending => PendingLabel,
            SlideToConfirmState.Confirmed => ConfirmedLabel,
            SlideToConfirmState.Error => ErrorLabel,
            _ => Label,
        };

        var surface = new DrawingSurface(ctx =>
        {
            var curTokens = ArcThemeManager.Tokens;
            DrawTrack(ctx.DrawingContext, ctx.ContentBox, curTokens, AccentColor ?? curTokens.Accent, (float)Math.Clamp(_progress, 0.0, 1.0), (float)_shimmerPhase, _state.Peek());
        })
        {
            Ref = _surfaceRef,
            Width = 300f,
            Height = 56f,
            Style = "width: 100%; height: 56px;",
            Class = "block pointer-events-none",
        };

        var labelOverlay = new Div
        {
            Class = "pointer-events-none absolute inset-0 flex items-center justify-center px-14 text-center",
            Children =
            [
                new UIText(labelText)
                {
                    Class = ArcSpecialParts.Cn(
                        "text-xs font-semibold tracking-wide truncate transition-opacity",
                        state == SlideToConfirmState.Confirmed
                            ? "text-accent-foreground"
                            : state == SlideToConfirmState.Error
                                ? "text-danger"
                                : "text-foreground"),
                    Style = state == SlideToConfirmState.Dragging
                        ? FormattableString.Invariant($"opacity: {Math.Max(0.15f, 1f - progress * 1.15f):0.###};")
                        : null,
                },
            ],
        };

        var track = new UIButton
        {
            Ref = _trackRef,
            Role = Role.Slider,
            Class = "relative flex h-14 w-full max-w-xs items-center overflow-hidden rounded-pill border-0 bg-transparent p-0 select-none touch-none cursor-grab active:cursor-grabbing outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = OnPointerDownTrack,
            OnPointerMove = OnPointerMoveTrack,
            OnPointerUp = e => OnPointerEndTrack(e, commit: true),
            OnPointerCancel = e => OnPointerEndTrack(e, commit: false),
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    if (state is SlideToConfirmState.Idle or SlideToConfirmState.Error) TriggerConfirm();
                }
            },
            Children = [surface, labelOverlay],
        };
        track.Attributes["type"] = "button";
        track.Attributes["aria-label"] = labelText;
        track.Attributes["aria-valuemin"] = "0";
        track.Attributes["aria-valuemax"] = "100";
        track.Attributes["aria-valuenow"] = Math.Round(progress * 100.0).ToString(CultureInfo.InvariantCulture);
        track.Attributes["data-slot"] = "arc-slide-to-confirm-track";
        track.Attributes["data-state"] = state switch
        {
            SlideToConfirmState.Dragging => "dragging",
            SlideToConfirmState.Pending => "pending",
            SlideToConfirmState.Confirmed => "confirmed",
            SlideToConfirmState.Error => "error",
            _ => "idle",
        };

        return ArcSpecialParts.Style(track, "arc-slide-to-confirm", null, Class, Rest);
    }

    private static void DrawTrack(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        Color accent,
        float progress,
        float shimmer,
        SlideToConfirmState state)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float r = h * 0.5f;

        Color fillColor = state switch
        {
            SlideToConfirmState.Confirmed => tokens.Success,
            SlideToConfirmState.Error => tokens.Danger,
            _ => accent,
        };

        // Capsule background & border
        var outer = new Rect(1f, 1f, w - 2f, h - 2f);
        dc.FillRoundRect(new RoundRect(outer, r - 1f), tokens.SurfaceMuted);
        dc.StrokeRoundRect(new RoundRect(outer, r - 1f), state == SlideToConfirmState.Confirmed ? tokens.Success : tokens.BorderStrong, new Stroke(1.5f));

        // Animated liquid fill behind knob
        float knobR = (h - 10f) * 0.5f;
        float minCx = 5f + knobR;
        float maxCx = w - 5f - knobR;
        float cx = minCx + (maxCx - minCx) * progress;
        float cy = h * 0.5f;

        float fillW = MathF.Max(h - 4f, cx + knobR + 2f);
        var fillRect = new Rect(2f, 2f, MathF.Min(w - 4f, fillW), h - 4f);
        dc.FillRoundRect(
            new RoundRect(fillRect, r - 2f),
            ArcSpecialParts.WithAlpha(fillColor, state == SlideToConfirmState.Confirmed ? 0.92f : 0.22f + progress * 0.45f));

        // Subtle shimmer sweep while idle
        if (state == SlideToConfirmState.Idle)
        {
            float sx = minCx + shimmer * (maxCx - minCx);
            ArcSpecialParts.DrawCircle(dc, sx, cy, 14f, ArcSpecialParts.WithAlpha(fillColor, 0.12f));
        }

        // Elevated circular thumb handle
        ArcSpecialParts.DrawCircle(dc, cx, cy, knobR + 2f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0.1f));
        ArcSpecialParts.DrawCircle(dc, cx, cy, knobR, tokens.SurfaceRaised);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, knobR, fillColor, new Stroke(2f));

        // Inner arrow / checkmark glyph
        if (state == SlideToConfirmState.Confirmed)
        {
            var chk = new PathBuilder();
            chk.MoveTo(cx - 6f, cy + 0.5f);
            chk.LineTo(cx - 1.5f, cy + 5f);
            chk.LineTo(cx + 7f, cy - 4.5f);
            dc.StrokePath(chk.ToPath(), tokens.Success, new Stroke(2.4f, StrokeCap.Round, StrokeJoin.Round));
        }
        else if (state == SlideToConfirmState.Pending)
        {
            var spin = ArcSpecialParts.BuildArcPath(cx, cy, 7.5f, shimmer * Math.PI * 2.0, Math.PI * 1.35, 24);
            dc.StrokePath(spin, fillColor, new Stroke(2.4f, StrokeCap.Round));
        }
        else
        {
            var arr = new PathBuilder();
            arr.MoveTo(cx - 5f, cy);
            arr.LineTo(cx + 5f, cy);
            arr.MoveTo(cx + 1f, cy - 4.5f);
            arr.LineTo(cx + 5.5f, cy);
            arr.LineTo(cx + 1f, cy + 4.5f);
            dc.StrokePath(arr.ToPath(), fillColor, new Stroke(2.2f, StrokeCap.Round, StrokeJoin.Round));
        }
    }
}
