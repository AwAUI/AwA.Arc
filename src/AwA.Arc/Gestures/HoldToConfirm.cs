using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// P22 + P29 press-and-hold confirmation button: sweeps a solid edge-inverted fill layer across the label
/// over <see cref="HoldDurationMs"/>, springs smoothly back on early release via <see cref="MotionValue"/>,
/// and morphs to an <see cref="ArcStrokeDraw"/> check + blur-swapped confirmation label on completion.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class HoldToConfirm : Component
{
    private const int StepIntervalMs = 16;
    private const int ConfirmedResetMs = 1400;
    private const string CheckPathData = "M20 6 9 17l-5-5";

    private static readonly Cva<ButtonVariant, ControlSize> Variants = new(
        "relative inline-flex shrink-0 items-center justify-center overflow-hidden rounded-control border font-medium whitespace-nowrap outline-none select-none cursor-pointer " +
        "arc-press-97 focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:pointer-events-none disabled:opacity-50",
        new Dictionary<ButtonVariant, string>
        {
            [ButtonVariant.Primary] = "bg-foreground text-background border-foreground",
            [ButtonVariant.Secondary] = "bg-surface text-foreground border-border hover:bg-surface-muted",
            [ButtonVariant.Ghost] = "bg-transparent text-secondary border-border hover:bg-surface-muted hover:text-foreground",
            [ButtonVariant.Danger] = "bg-surface text-danger border-danger/60 hover:border-danger",
            [ButtonVariant.Text] = "bg-transparent text-secondary border-border hover:text-foreground",
        },
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "min-h-[var(--arc-control-sm)] px-3 text-[13px] gap-1.5",
            [ControlSize.Medium] = "min-h-[var(--arc-control-md)] px-4 text-sm gap-2",
            [ControlSize.Large] = "min-h-[var(--arc-control-lg)] px-5 text-[15px] gap-2.5",
        });

    private readonly MotionValue _progress = new(0d);
    private readonly State<bool> _holding = new(false);
    private readonly State<bool> _confirmed = new(false);
    private readonly Ref<Element> _fillRef = new();

    private IDisposable? _tickTimer;
    private IDisposable? _resetTimer;
    private TimeSpan _startedAt;
    private bool _isHolding;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _tickTimer is not null || _progress.IsAnimating;

    public string Label { get; set; } = "Hold to confirm";
    public string? ConfirmingLabel { get; set; }
    public string? ConfirmedLabel { get; set; }
    public SvgDocument? Icon { get; set; }
    public int HoldDurationMs { get; set; } = 900;
    public ButtonVariant Variant { get; set; } = ButtonVariant.Danger;
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public Action? OnConfirm { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        _progress.OnUpdate ??= ApplyProgressOverride;
        var tokens = ArcThemeManager.Tokens;
        double progress = Math.Clamp(_progress.Peek(), 0d, 1d);
        bool holding = _holding.Value;
        bool confirmed = _confirmed.Value;

        string gapClass = Size switch
        {
            ControlSize.Small => "gap-1.5",
            ControlSize.Large => "gap-2.5",
            _ => "gap-2",
        };

        string iconSizeClass = Size switch
        {
            ControlSize.Small => "size-3.5 shrink-0 pointer-events-none",
            ControlSize.Large => "size-5 shrink-0 pointer-events-none",
            _ => "size-4 shrink-0 pointer-events-none",
        };

        NodeList children;
        if (confirmed)
        {
            var confirmedFill = new Div
            {
                Class = "pointer-events-none absolute inset-0 bg-success-subtle",
            };
            confirmedFill.Attributes["data-slot"] = "arc-hold-fill";
            confirmedFill.Attributes["aria-hidden"] = "true";

            float checkSize = Size switch
            {
                ControlSize.Small => 14f,
                ControlSize.Large => 18f,
                _ => 16f,
            };

            var confirmedLabelNode = new Span(ConfirmedLabel ?? "Confirmed")
            {
                Key = "confirmed-label",
                Class = "inline-block whitespace-nowrap animate-arc-blur-swap",
            };

            var confirmedContent = new Div
            {
                Class = ArcParts.Cn("relative z-10 inline-flex items-center justify-center pointer-events-none whitespace-nowrap", gapClass),
                Children =
                [
                    new ArcStrokeDraw
                    {
                        PathData = CheckPathData,
                        Size = checkSize,
                        StrokeWidth = 2.2f,
                        StrokeColor = tokens.Success,
                    },
                    confirmedLabelNode,
                ],
            };

            children = [confirmedFill, confirmedContent];
        }
        else
        {
            string activeLabel = holding ? (ConfirmingLabel ?? Label) : Label;

            var baseContent = new Div
            {
                Class = ArcParts.Cn("relative z-10 inline-flex items-center justify-center pointer-events-none whitespace-nowrap", gapClass),
                Children = BuildFaceChildren(activeLabel, iconSizeClass),
            };

            string invertedSurfaceClass = Variant switch
            {
                ButtonVariant.Danger => "bg-danger text-white",
                _ => "bg-accent text-accent-foreground",
            };

            double rightInset = Math.Clamp((1d - progress) * 100d, 0d, 100d);
            var invertedOverlay = new Div
            {
                Ref = _fillRef,
                Class = ArcParts.Cn(
                    "pointer-events-none absolute inset-0 z-20 flex items-center justify-center overflow-hidden whitespace-nowrap",
                    gapClass,
                    invertedSurfaceClass),
                Style = FormattableString.Invariant($"clip-path: inset(0 {rightInset:0.##}% 0 0);"),
                Children = BuildFaceChildren(activeLabel, iconSizeClass),
            };
            invertedOverlay.Attributes["data-slot"] = "arc-hold-fill";
            invertedOverlay.Attributes["aria-hidden"] = "true";

            children = [baseContent, invertedOverlay];
        }

        var button = ArcParts.Style(
            new UIButton
            {
                Disabled = Disabled,
                OnPointerDown = HandlePointerDown,
                OnPointerUp = _ => CancelHold(),
                OnPointerLeave = _ => CancelHold(),
                OnPointerCancel = _ => CancelHold(),
                OnKeyDown = HandleKeyDown,
                OnKeyUp = HandleKeyUp,
                OnBlur = _ => CancelHold(),
                Children = children,
            },
            "arc-hold-to-confirm",
            ArcParts.Cn(
                Variants.Of(Variant, Size),
                confirmed ? "border-success text-success" : null),
            Class,
            Rest);

        button.Attributes["type"] = "button";
        button.Attributes["data-state"] = confirmed ? "confirmed" : holding ? "holding" : "idle";
        button.Attributes["aria-valuenow"] = Math.Round(progress * 100d).ToString("0", CultureInfo.InvariantCulture);
        button.Attributes["data-disabled"] = Disabled ? "" : null;
        return button;
    }

    protected override void OnUnmount()
    {
        _isHolding = false;
        _tickTimer?.Dispose();
        _tickTimer = null;
        _resetTimer?.Dispose();
        _resetTimer = null;
        _progress.Dispose();
    }

    private void ApplyProgressOverride(double value)
    {
        if (_fillRef.Current is not { IsAttached: true } fill) return;
        double p = Math.Clamp(value, 0d, 1d);
        double rightInset = Math.Clamp((1d - p) * 100d, 0d, 100d);
        fill.SetStyleOverride("clip-path", FormattableString.Invariant($"inset(0 {rightInset:0.##}% 0 0)"));
    }

    private NodeList BuildFaceChildren(string text, string iconSizeClass)
    {
        var nodes = new NodeList(Icon is not null ? 2 : 1);
        if (Icon is not null)
        {
            nodes.Add(ArcParts.Glyph(Icon, iconSizeClass));
        }
        nodes.Add(new UIText(text));
        return nodes;
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (Disabled || e.DefaultPrevented || _confirmed.Peek())
        {
            return;
        }

        _resetTimer?.Dispose();
        _resetTimer = null;
        _tickTimer?.Dispose();
        _tickTimer = null;
        _progress.Stop();

        int durationMs = Math.Max(100, HoldDurationMs);

        if (Root?.Clock is not { } clock)
        {
            CompleteHold();
            return;
        }

        double existingProgress = Math.Clamp(_progress.Peek(), 0d, 0.99d);
        _isHolding = true;
        _startedAt = clock.Now - TimeSpan.FromMilliseconds(existingProgress * durationMs);
        _holding.Value = true;
        _progress.Jump(existingProgress);

        ScheduleStep(clock, durationMs);
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (Disabled || e.DefaultPrevented || _confirmed.Peek() || _isHolding) return;
        if (e.Key is not (" " or "Enter")) return;
        e.PreventDefault();

        _resetTimer?.Dispose();
        _resetTimer = null;
        _tickTimer?.Dispose();
        _tickTimer = null;
        _progress.Stop();

        int durationMs = Math.Max(100, HoldDurationMs);
        if (Root?.Clock is not { } clock)
        {
            CompleteHold();
            return;
        }

        double existingProgress = Math.Clamp(_progress.Peek(), 0d, 0.99d);
        _isHolding = true;
        _startedAt = clock.Now - TimeSpan.FromMilliseconds(existingProgress * durationMs);
        _holding.Value = true;
        _progress.Jump(existingProgress);
        ScheduleStep(clock, durationMs);
    }

    private void HandleKeyUp(KeyEvent e)
    {
        if (e.Key is " " or "Enter")
        {
            CancelHold();
        }
    }

    private void ScheduleStep(UIClock clock, int durationMs)
    {
        _tickTimer = clock.Schedule(TimeSpan.FromMilliseconds(StepIntervalMs), () =>
        {
            _tickTimer = null;
            if (!IsMounted || !_isHolding || Disabled)
            {
                return;
            }

            double elapsed = (clock.Now - _startedAt).TotalMilliseconds;
            double ratio = Math.Clamp(elapsed / durationMs, 0d, 1d);
            if (ratio >= 1d)
            {
                CompleteHold();
            }
            else
            {
                _progress.Jump(ratio);
                ScheduleStep(clock, durationMs);
            }
        });
    }

    private void CompleteHold()
    {
        _isHolding = false;
        _tickTimer?.Dispose();
        _tickTimer = null;
        _holding.Value = false;
        _progress.Jump(1d);
        _confirmed.Value = true;

        OnConfirm?.Invoke();

        if (Root?.Clock is { } clock)
        {
            _resetTimer?.Dispose();
            _resetTimer = clock.Schedule(TimeSpan.FromMilliseconds(ConfirmedResetMs), () =>
            {
                _resetTimer = null;
                if (!IsMounted) return;
                _confirmed.Value = false;
                _progress.Jump(0d);
            });
        }
    }

    private void CancelHold()
    {
        if (!_isHolding)
        {
            return;
        }

        _isHolding = false;
        _tickTimer?.Dispose();
        _tickTimer = null;
        _holding.Value = false;
        _progress.AnimateTo(Root?.Clock, 0d, ArcSpring.Smooth);
    }
}
