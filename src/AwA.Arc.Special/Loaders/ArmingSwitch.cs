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

/// <summary>Stage of the guarded <see cref="ArmingSwitch"/> ritual.</summary>
public enum ArmingSwitchStatus
{
    Safe,
    Open,
    Armed,
    Running,
    Done,
    Failed,
}

/// <summary>
/// Aircraft-style guarded confirmation switch: lift the hinged safety cover, snap the bat toggle up to arm,
/// then press and hold the illuminated lamp to execute a high-stakes action without accidental triggers.
/// </summary>
public sealed partial class ArmingSwitch : Component
{
    private readonly State<int> _tick = new(0);
    private readonly State<ArmingSwitchStatus> _status = new(ArmingSwitchStatus.Safe);
    private IDisposable? _timer;
    private double _coverAngle;
    private double _coverVel;
    private double _togglePos;
    private double _toggleVel;
    private double _holdProgress;
    private bool _holding;
    private double _runningElapsed;
    private double _doneElapsed;

    public string Title { get; set; } = "Deploy to production";
    public string Description { get; set; } = "Lift cover, arm toggle, and hold lamp to confirm.";
    public string SafeLabel { get; set; } = "Safe";
    public string ArmLabel { get; set; } = "Arm";
    public string HoldLabel { get; set; } = "Hold to confirm";
    public int HoldDurationMs { get; set; } = 900;
    public bool IsAutoSafeEnabled { get; set; } = true;
    public bool IsLocked { get; set; }
    public Func<bool>? OnConfirm { get; set; }
    public Action<ArmingSwitchStatus>? OnStatusChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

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

    private void SetStatus(ArmingSwitchStatus next)
    {
        if (_status.Peek() == next) return;
        _status.Value = next;
        OnStatusChanged?.Invoke(next);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        var st = _status.Peek();
        double targetCover = st is ArmingSwitchStatus.Open or ArmingSwitchStatus.Armed or ArmingSwitchStatus.Running or ArmingSwitchStatus.Failed ? 1.0 : 0.0;
        double targetToggle = st is ArmingSwitchStatus.Armed or ArmingSwitchStatus.Running or ArmingSwitchStatus.Failed ? 1.0 : 0.0;

        bool moving = false;
        moving |= ArcSpecialParts.StepSpring(ref _coverAngle, ref _coverVel, targetCover, 0.025, ArcMotionPresets.Snappy);
        moving |= ArcSpecialParts.StepSpring(ref _togglePos, ref _toggleVel, targetToggle, 0.025, ArcMotionPresets.Responsive);

        if (_holding && (st == ArmingSwitchStatus.Armed || st == ArmingSwitchStatus.Failed))
        {
            double durSec = Math.Max(0.25, HoldDurationMs / 1000.0);
            _holdProgress = Math.Min(1.0, _holdProgress + 0.025 / durSec);
            moving = true;
            if (_holdProgress >= 1.0)
            {
                _holding = false;
                _runningElapsed = 0.0;
                SetStatus(ArmingSwitchStatus.Running);
            }
        }
        else if (!_holding && _holdProgress > 0.0 && st != ArmingSwitchStatus.Running)
        {
            _holdProgress = Math.Max(0.0, _holdProgress - 0.025 * 2.8);
            if (_holdProgress > 0.001) moving = true;
        }

        if (_status.Peek() == ArmingSwitchStatus.Running)
        {
            _runningElapsed += 0.025;
            moving = true;
            if (_runningElapsed >= 0.65)
            {
                bool ok = OnConfirm is null || OnConfirm();
                _holdProgress = 0.0;
                _doneElapsed = 0.0;
                SetStatus(ok ? ArmingSwitchStatus.Done : ArmingSwitchStatus.Failed);
            }
        }
        else if (_status.Peek() == ArmingSwitchStatus.Done && IsAutoSafeEnabled)
        {
            _doneElapsed += 0.025;
            moving = true;
            if (_doneElapsed >= 1.8)
            {
                SetStatus(ArmingSwitchStatus.Safe);
            }
        }

        _tick.Value = _tick.Peek() + 1;
        if (moving) ScheduleTick();
    }

    private void ToggleCover()
    {
        if (IsLocked) return;
        var st = _status.Peek();
        if (st == ArmingSwitchStatus.Running) return;
        _holding = false;
        _holdProgress = 0.0;
        if (st is ArmingSwitchStatus.Safe or ArmingSwitchStatus.Done)
        {
            SetStatus(ArmingSwitchStatus.Open);
        }
        else
        {
            SetStatus(ArmingSwitchStatus.Safe);
        }
        ScheduleTick();
    }

    private void ToggleArm()
    {
        if (IsLocked) return;
        var st = _status.Peek();
        if (st == ArmingSwitchStatus.Open)
        {
            SetStatus(ArmingSwitchStatus.Armed);
            ScheduleTick();
        }
        else if (st is ArmingSwitchStatus.Armed or ArmingSwitchStatus.Failed)
        {
            _holding = false;
            _holdProgress = 0.0;
            SetStatus(ArmingSwitchStatus.Open);
            ScheduleTick();
        }
    }

    private void BeginHold()
    {
        if (IsLocked) return;
        var st = _status.Peek();
        if (st is not (ArmingSwitchStatus.Armed or ArmingSwitchStatus.Failed)) return;
        _holding = true;
        ScheduleTick();
    }

    private void EndHold()
    {
        if (!_holding) return;
        _holding = false;
        ScheduleTick();
    }

    private void MakeSafe()
    {
        if (_status.Peek() == ArmingSwitchStatus.Running) return;
        _holding = false;
        _holdProgress = 0.0;
        SetStatus(ArmingSwitchStatus.Safe);
        ScheduleTick();
    }

    protected override Node Build()
    {
        _ = _tick.Value;
        var tokens = ArcThemeManager.Tokens;
        var status = _status.Value;

        string statusLabel = status switch
        {
            ArmingSwitchStatus.Safe => "SAFE",
            ArmingSwitchStatus.Open => "COVER OPEN",
            ArmingSwitchStatus.Armed => "ARMED",
            ArmingSwitchStatus.Running => "RUNNING",
            ArmingSwitchStatus.Done => "CONFIRMED",
            _ => "FAILED",
        };
        string pillClass = status switch
        {
            ArmingSwitchStatus.Done => "border-success/40 bg-success-subtle text-success",
            ArmingSwitchStatus.Armed or ArmingSwitchStatus.Running => "border-danger/40 bg-danger-subtle text-danger",
            ArmingSwitchStatus.Failed => "border-warning/40 bg-warning-subtle text-warning",
            ArmingSwitchStatus.Open => "border-accent/40 bg-accent-subtle text-accent",
            _ => "border-border bg-surface-muted text-secondary",
        };

        float cover = (float)Math.Clamp(_coverAngle, 0.0, 1.0);
        float tog = (float)Math.Clamp(_togglePos, 0.0, 1.0);
        float hold = (float)Math.Clamp(_holdProgress, 0.0, 1.0);

        var surface = new PaintSurface((dc, bounds) => DrawSwitchPlate(dc, bounds, tokens, cover, tog, hold, status))
        {
            Width = 300f,
            Height = 132f,
            Style = "width: 100%; height: 132px;",
            Class = "block",
        };

        bool coverOpen = status is ArmingSwitchStatus.Open or ArmingSwitchStatus.Armed or ArmingSwitchStatus.Running or ArmingSwitchStatus.Failed;
        bool canArm = !IsLocked && status is ArmingSwitchStatus.Open or ArmingSwitchStatus.Armed or ArmingSwitchStatus.Failed;
        bool canHold = !IsLocked && status is ArmingSwitchStatus.Armed or ArmingSwitchStatus.Failed;

        var coverBtn = new UIButton
        {
            Disabled = IsLocked || status == ArmingSwitchStatus.Running,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-1.5 rounded-control border px-3 py-1.5 text-xs font-medium cursor-pointer transition-colors disabled:opacity-45",
                coverOpen ? "border-warning/50 bg-warning-subtle text-warning" : "border-border bg-surface-raised text-foreground hover:bg-surface-muted"),
            OnClick = _ => ToggleCover(),
            Children = [ArcSpecialParts.Glyph(coverOpen ? ArcIcons.LockOpen : ArcIcons.Shield, "size-3.5"), new UIText(coverOpen ? "Close cover" : "1. Lift cover")],
        };
        coverBtn.Attributes["type"] = "button";
        coverBtn.Attributes["data-slot"] = "arc-arming-switch-cover";

        var toggleBtn = new UIButton
        {
            Disabled = !canArm,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-1.5 rounded-control border px-3 py-1.5 text-xs font-medium cursor-pointer transition-colors disabled:opacity-40",
                status is ArmingSwitchStatus.Armed or ArmingSwitchStatus.Failed
                    ? "border-danger/50 bg-danger-subtle text-danger"
                    : "border-border bg-surface-raised text-foreground hover:bg-surface-muted"),
            OnClick = _ => ToggleArm(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Zap, "size-3.5"), new UIText(status == ArmingSwitchStatus.Armed ? SafeLabel : FormattableString.Invariant($"2. {ArmLabel}"))],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["data-slot"] = "arc-arming-switch-toggle";

        var lampBtn = new UIButton
        {
            Disabled = !canHold,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-1.5 rounded-control border px-3 py-1.5 text-xs font-semibold cursor-pointer select-none transition-colors disabled:opacity-40",
                canHold ? "border-danger bg-danger text-accent-foreground" : "border-border bg-surface-muted text-muted"),
            OnPointerDown = _ => BeginHold(),
            OnPointerUp = _ => EndHold(),
            OnPointerLeave = _ => EndHold(),
            OnPointerCancel = _ => EndHold(),
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    BeginHold();
                }
                else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    MakeSafe();
                }
            },
            OnKeyUp = _ => EndHold(),
            Children = [ArcSpecialParts.Glyph(status == ArmingSwitchStatus.Done ? ArcIcons.ShieldCheck : ArcIcons.TriangleAlert, "size-3.5"), new UIText(FormattableString.Invariant($"3. {HoldLabel}"))],
        };
        lampBtn.Attributes["type"] = "button";
        lampBtn.Attributes["data-slot"] = "arc-arming-switch-lamp";

        var root = new Div
        {
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal)) MakeSafe();
            },
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(Title) { Class = "text-sm font-semibold text-foreground truncate" },
                                new UIText(Description) { Class = "text-xs text-secondary truncate" },
                            ],
                        },
                        new Span(statusLabel) { Class = ArcSpecialParts.Cn("rounded-pill border px-2.5 py-0.5 text-[11px] font-mono font-semibold shrink-0", pillClass) },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/45 p-2.5",
                    Children = [surface],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children = [coverBtn, toggleBtn, lampBtn],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-arming-switch",
            "flex flex-col gap-3.5 rounded-surface border border-border bg-surface p-4 shadow-resting max-w-md",
            Class,
            Rest);
    }

    private static void DrawSwitchPlate(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        float coverOpen,
        float togglePos,
        float holdProgress,
        ArmingSwitchStatus status)
    {
        float w = bounds.Width;
        float h = bounds.Height;

        // Brushed housing plate with corner rivets
        var plate = new Rect(6f, 8f, w - 12f, h - 16f);
        dc.FillRoundRect(new RoundRect(plate, 14f), tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(plate, 14f), tokens.BorderStrong, new Stroke(1.5f));
        float rx1 = plate.Left + 11f, rx2 = plate.Right - 11f, ry1 = plate.Top + 11f, ry2 = plate.Bottom - 11f;
        ArcSpecialParts.DrawCircle(dc, rx1, ry1, 2.5f, tokens.BorderStrong);
        ArcSpecialParts.DrawCircle(dc, rx2, ry1, 2.5f, tokens.BorderStrong);
        ArcSpecialParts.DrawCircle(dc, rx1, ry2, 2.5f, tokens.BorderStrong);
        ArcSpecialParts.DrawCircle(dc, rx2, ry2, 2.5f, tokens.BorderStrong);

        // Toggle switch housing (left-center)
        float swX = w * 0.34f;
        float swY = h * 0.54f;
        ArcSpecialParts.DrawCircle(dc, swX, swY, 24f, tokens.SurfaceMuted);
        ArcSpecialParts.StrokeCircle(dc, swX, swY, 24f, tokens.BorderStrong, new Stroke(2f));

        // Metallic bat lever rotating from down (-1) to up (+1)
        float leverDy = 20f - togglePos * 40f;
        Color batCol = togglePos > 0.5f ? tokens.Danger : tokens.Foreground;
        dc.DrawLine(new Point(swX, swY), new Point(swX, swY + leverDy), batCol, new Stroke(7f, StrokeCap.Round));
        ArcSpecialParts.DrawCircle(dc, swX, swY + leverDy, 6.5f, batCol);

        // Translucent hinged red safety guard cover over toggle
        float guardH = 66f * (1f - coverOpen * 0.78f);
        float guardY = swY - 34f - coverOpen * 16f;
        var guardRect = new Rect(swX - 28f, guardY, 56f, MathF.Max(14f, guardH));
        Color guardCol = tokens.Danger;
        dc.FillRoundRect(new RoundRect(guardRect, 10f), ArcSpecialParts.WithAlpha(guardCol, 0.24f - coverOpen * 0.08f));
        dc.StrokeRoundRect(new RoundRect(guardRect, 10f), ArcSpecialParts.WithAlpha(guardCol, 0.78f), new Stroke(2f));

        // Illuminated confirmation lamp (right-center) + radial hold ring
        float lampX = w * 0.72f;
        float lampY = h * 0.52f;
        float lampR = 22f;
        Color lampCol = status switch
        {
            ArmingSwitchStatus.Done => tokens.Success,
            ArmingSwitchStatus.Armed or ArmingSwitchStatus.Running => tokens.Danger,
            ArmingSwitchStatus.Failed => tokens.Warning,
            _ => tokens.TextMuted,
        };
        bool lit = status is ArmingSwitchStatus.Armed or ArmingSwitchStatus.Running or ArmingSwitchStatus.Done or ArmingSwitchStatus.Failed;
        if (lit)
        {
            ArcSpecialParts.DrawCircle(dc, lampX, lampY, lampR + 12f, ArcSpecialParts.WithAlpha(lampCol, 0.22f));
        }
        ArcSpecialParts.StrokeCircle(dc, lampX, lampY, lampR + 7f, tokens.ControlTrack, new Stroke(4f));
        if (holdProgress > 0.01f || status == ArmingSwitchStatus.Running || status == ArmingSwitchStatus.Done)
        {
            float frac = status is ArmingSwitchStatus.Running or ArmingSwitchStatus.Done ? 1f : holdProgress;
            var arc = ArcSpecialParts.BuildArcPath(lampX, lampY, lampR + 7f, -Math.PI * 0.5, Math.PI * 2.0 * frac, 48);
            dc.StrokePath(arc, lampCol, new Stroke(4f, StrokeCap.Round));
        }
        ArcSpecialParts.DrawCircle(dc, lampX, lampY, lampR, ArcSpecialParts.WithAlpha(lampCol, lit ? 0.85f : 0.22f));
        ArcSpecialParts.StrokeCircle(dc, lampX, lampY, lampR, tokens.BorderStrong, new Stroke(1.5f));
        ArcSpecialParts.DrawCircle(dc, lampX - 6f, lampY - 6f, 5f, ArcSpecialParts.WithAlpha(tokens.Background, 0.35f));
    }
}
