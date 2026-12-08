using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc's signature elastic slider: stretches with <see cref="RubberBand.Apply"/> when dragged past either end,
/// springs back via <see cref="MotionValue"/> (<see cref="SpringSpec.FromVisual"/> 0.5s / 0.42 bounce),
/// swells its thumb on drag, and displays a velocity-swaying floating value bubble.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue instances are disposed in Component.OnUnmount.")]
public sealed partial class ElasticSlider : Component
{
    private const double MaxStretchPx = 26.0;
    private const double MaxTiltDeg = 11.0;
    private const int TiltDecayDelayMs = 48;

    private static readonly SpringSpec ElasticReturnSpring = SpringSpec.FromVisual(0.5, 0.42);
    private static readonly SpringSpec TiltSpring = SpringSpec.FromVisual(0.28, 0.32);

    private readonly ControllableState<double> _value = new();
    private readonly State<bool> _dragging = new(false);
    private readonly MotionValue _stretch = new(0);
    private readonly MotionValue _tilt = new(0);
    private readonly Ref<Element> _trackRef = new();
    private DragState? _drag;
    private IDisposable? _tiltDecayTimer;
    private double _lastPointerX;
    private TimeSpan _lastPointerTime;
    private bool _hasLastPointer;

    public double? Value { get; set; }
    public double? DefaultValue { get; set; }
    public Action<double>? ValueChanged { get; set; }
    public double Min { get; set; }
    public double Max { get; set; } = 100;
    public double Step { get; set; } = 1;
    public SvgDocument? LeadingIcon { get; set; }
    public SvgDocument? TrailingIcon { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }

    protected override void OnUnmount()
    {
        ReleaseDrag(animateBack: false);
        _tiltDecayTimer?.Dispose();
        _tiltDecayTimer = null;
        _stretch.Dispose();
        _tilt.Dispose();
    }

    protected override Node Build()
    {
        double min = double.IsFinite(Min) ? Min : 0;
        double max = double.IsFinite(Max) && Max >= min ? Max : min;
        double step = double.IsFinite(Step) && Step > 0 ? Step : 1;

        double defaultVal = Clamp(DefaultValue ?? min, min, max);
        double current = Clamp(_value.Sync(Value, defaultVal, ValueChanged), min, max);
        double fraction = max > min ? (current - min) / (max - min) : 0;
        string percent = (fraction * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";

        bool dragging = _dragging.Value && !Disabled;
        double stretch = _stretch.Value;
        double absStretch = Math.Abs(stretch);
        double tiltDeg = Math.Clamp(_tilt.Value, -MaxTiltDeg, MaxTiltDeg);

        UseEffect(() =>
        {
            if (Disabled) ReleaseDrag(animateBack: false);
            return null;
        }, Disabled);

        double scaleX = 1.0 + absStretch / 180.0;
        double scaleY = Math.Max(0.76, 1.0 - absStretch / 150.0);
        double translateX = stretch * 0.45;
        double thumbOffsetPx = stretch * 0.55;
        string origin = stretch < 0 ? "right center" : stretch > 0 ? "left center" : "center center";

        string trackTransform = absStretch > 0.01
            ? FormattableString.Invariant(
                $"transform: translateX({translateX:0.##}px) scaleX({scaleX:0.####}) scaleY({scaleY:0.####}); transform-origin: {origin};")
            : "";

        var fill = new Div
        {
            Class = "pointer-events-none absolute inset-y-0 left-0 rounded-pill bg-control-fill",
            Style = "width: " + percent,
        };
        fill.Attributes["data-slot"] = "arc-elastic-slider-fill";

        var track = new Div
        {
            Ref = _trackRef,
            Class = ArcParts.Cn(
                "relative w-full overflow-hidden rounded-pill bg-control-track transition-[height,background-color] duration-150",
                dragging ? "h-4 bg-control-track-hover" : "h-2.5 group-hover/elastic:h-3.5"),
            Style = trackTransform,
            Children = [fill],
        };
        track.Attributes["data-slot"] = "arc-elastic-slider-track";

        string thumbStyle = Math.Abs(thumbOffsetPx) > 0.01
            ? FormattableString.Invariant(
                $"left: {percent}; transform: translateX({thumbOffsetPx:0.##}px) translate(-50%, -50%);")
            : FormattableString.Invariant(
                $"left: {percent}; transform: translate(-50%, -50%);");

        var thumbVisual = new Div
        {
            Class = "size-5 rounded-pill border border-border-subtle bg-control-thumb shadow-thumb",
        };
        thumbVisual.Attributes["data-slot"] = "arc-elastic-slider-thumb-visual";

        var thumb = new Div
        {
            Class = "pointer-events-none absolute top-1/2 z-10 flex items-center justify-center shrink-0",
            Style = thumbStyle,
            Children = [thumbVisual],
        };
        thumb.Attributes["data-slot"] = "arc-elastic-slider-thumb";
        thumb.Attributes["aria-hidden"] = "true";

        var railChildren = new NodeList(dragging ? 3 : 2) { track, thumb };

        if (dragging)
        {
            string bubbleStyle = Math.Abs(thumbOffsetPx) > 0.01
                ? FormattableString.Invariant(
                    $"left: {percent}; transform: translateX({thumbOffsetPx:0.##}px) translateX(-50%) rotate({tiltDeg:0.##}deg); transform-origin: center bottom;")
                : FormattableString.Invariant(
                    $"left: {percent}; transform: translateX(-50%) rotate({tiltDeg:0.##}deg); transform-origin: center bottom;");

            var bubble = new Div
            {
                Class = "pointer-events-none absolute -top-9 z-30 flex items-center justify-center rounded-pill bg-foreground px-2.5 py-1 text-xs font-semibold tabular-nums text-background shadow-raised whitespace-nowrap animate-arc-pop-in",
                Style = bubbleStyle,
                Children = [new UIText(current.ToString("0.##", CultureInfo.InvariantCulture))],
            };
            bubble.Attributes["data-slot"] = "arc-elastic-slider-bubble";
            bubble.Attributes["aria-hidden"] = "true";
            railChildren.Add(bubble);
        }

        var rail = new Div
        {
            Class = "relative flex h-8 w-full items-center",
            Children = railChildren,
        };

        var sliderHost = new UIButton
        {
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "group/elastic relative flex h-8 min-w-0 flex-1 touch-none items-center border-0 bg-transparent px-0.5 py-0 select-none outline-none cursor-pointer " +
                    "rounded-pill focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none",
            Children = [rail],
            OnPointerDown = e =>
            {
                if (!Disabled) StartDrag(e, min, max, step);
            },
            OnPointerMove = e =>
            {
                if (!Disabled && _drag is { } drag && drag.PointerId == e.PointerId)
                {
                    MoveDrag(e, drag, min, max, step);
                }
            },
            OnPointerUp = e => EndDrag(e, min, max, step, commit: !Disabled),
            OnPointerCancel = e => EndDrag(e, min, max, step, commit: false),
            OnKeyDown = e => HandleKeyDown(e, current, min, max, step),
        };
        sliderHost.Attributes["type"] = "button";
        sliderHost.Attributes["data-slot"] = "arc-elastic-slider-control";
        sliderHost.Attributes["data-state"] = Disabled ? "disabled" : dragging ? "dragging" : "idle";
        sliderHost.Attributes["aria-orientation"] = "horizontal";
        sliderHost.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        sliderHost.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        sliderHost.Attributes["aria-valuenow"] = current.ToString("R", CultureInfo.InvariantCulture);

        var root = new Div
        {
            Class = ArcParts.Cn(
                "flex w-full items-center gap-3",
                Disabled ? "opacity-50" : null,
                Class),
        };
        root.Attributes["data-slot"] = "arc-elastic-slider";
        if (Disabled) root.Attributes["data-disabled"] = "true";

        if (LeadingIcon is not null)
        {
            double leftNudge = stretch < 0 ? stretch * 0.45 : 0;
            double leftScale = stretch < 0 ? 1.0 + absStretch / 130.0 : 1.0;
            var leadingWrap = new Div
            {
                Class = "flex shrink-0 items-center justify-center text-secondary",
                Style = stretch < -0.01
                    ? FormattableString.Invariant($"transform: translateX({leftNudge:0.##}px) scale({leftScale:0.###});")
                    : "",
                Children = [ArcParts.Glyph(LeadingIcon, "size-4 pointer-events-none")],
            };
            leadingWrap.Attributes["data-slot"] = "arc-elastic-slider-leading";
            root.Children.Add(leadingWrap);
        }

        root.Children.Add(sliderHost);

        if (TrailingIcon is not null)
        {
            double rightNudge = stretch > 0 ? stretch * 0.45 : 0;
            double rightScale = stretch > 0 ? 1.0 + absStretch / 130.0 : 1.0;
            var trailingWrap = new Div
            {
                Class = "flex shrink-0 items-center justify-center text-secondary",
                Style = stretch > 0.01
                    ? FormattableString.Invariant($"transform: translateX({rightNudge:0.##}px) scale({rightScale:0.###});")
                    : "",
                Children = [ArcParts.Glyph(TrailingIcon, "size-4 pointer-events-none")],
            };
            trailingWrap.Attributes["data-slot"] = "arc-elastic-slider-trailing";
            root.Children.Add(trailingWrap);
        }

        return root;
    }

    private void StartDrag(PointerEvent e, double min, double max, double step)
    {
        if (e.Button != PointerButtons.Left && (e.PointerType == PointerType.Mouse || e.Button != PointerButtons.None))
        {
            return;
        }
        if (e.CurrentTarget is not { } host || !TryPointerMetrics(e, out double fraction, out double width, out double localX))
        {
            return;
        }

        host.SetPointerCapture(e.PointerId);
        _drag = new DragState(host, e.PointerId);
        _dragging.Value = true;
        _lastPointerX = localX;
        _lastPointerTime = Root?.Clock?.Now ?? TimeSpan.Zero;
        _hasLastPointer = true;
        _tiltDecayTimer?.Dispose();
        _tiltDecayTimer = null;
        _tilt.Jump(0);

        ApplyPointer(fraction, width, min, max, step);
    }

    private void MoveDrag(PointerEvent e, DragState drag, double min, double max, double step)
    {
        if (!drag.Host.HasPointerCapture(drag.PointerId))
        {
            ReleaseDrag(animateBack: true);
            return;
        }
        if (TryPointerMetrics(e, out double fraction, out double width, out double localX))
        {
            UpdateVelocityTilt(localX);
            ApplyPointer(fraction, width, min, max, step);
        }
    }

    private void EndDrag(PointerEvent e, double min, double max, double step, bool commit)
    {
        var drag = _drag;
        if (drag is null || drag.PointerId != e.PointerId) return;
        try
        {
            if (commit && !e.DefaultPrevented && TryPointerMetrics(e, out double fraction, out double width, out _))
            {
                ApplyPointer(fraction, width, min, max, step);
            }
        }
        finally
        {
            ReleaseDrag(animateBack: true);
        }
    }

    private void ReleaseDrag(bool animateBack)
    {
        var drag = _drag;
        if (drag is not null)
        {
            _drag = null;
            drag.Host.ReleasePointerCapture(drag.PointerId);
        }
        _hasLastPointer = false;
        _tiltDecayTimer?.Dispose();
        _tiltDecayTimer = null;

        if (_dragging.Peek())
        {
            _dragging.Value = false;
        }
        if (animateBack)
        {
            _stretch.AnimateTo(Root?.Clock, 0, ElasticReturnSpring);
            _tilt.AnimateTo(Root?.Clock, 0, TiltSpring);
        }
        else
        {
            _stretch.Jump(0);
            _tilt.Jump(0);
        }
    }

    private void UpdateVelocityTilt(double localX)
    {
        var clock = Root?.Clock;
        TimeSpan now = clock?.Now ?? TimeSpan.Zero;
        if (_hasLastPointer && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            double dx = localX - _lastPointerX;
            double dtSec = (now - _lastPointerTime).TotalSeconds;
            if (dtSec <= 0.001)
            {
                dtSec = 0.016;
            }

            double velocityPxPerSec = dx / dtSec;
            double targetTilt = Math.Clamp(-velocityPxPerSec * 0.018, -MaxTiltDeg, MaxTiltDeg);
            double blended = Math.Clamp(_tilt.Peek() * 0.6 + targetTilt * 0.4, -MaxTiltDeg, MaxTiltDeg);
            _tilt.Jump(blended);

            _tiltDecayTimer?.Dispose();
            _tiltDecayTimer = clock?.Schedule(TimeSpan.FromMilliseconds(TiltDecayDelayMs), () =>
            {
                _tiltDecayTimer = null;
                if (_dragging.Peek())
                {
                    _tilt.AnimateTo(Root?.Clock, 0, TiltSpring);
                }
            });
        }

        _lastPointerX = localX;
        _lastPointerTime = now;
        _hasLastPointer = true;
    }

    private void ApplyPointer(double fraction, double trackWidth, double min, double max, double step)
    {
        if (fraction < 0)
        {
            double overflowPx = fraction * trackWidth;
            _stretch.Jump(RubberBand.Apply(overflowPx, MaxStretchPx, RubberBand.DefaultFactor));
            _value.Set(min);
        }
        else if (fraction > 1)
        {
            double overflowPx = (fraction - 1.0) * trackWidth;
            _stretch.Jump(RubberBand.Apply(overflowPx, MaxStretchPx, RubberBand.DefaultFactor));
            _value.Set(max);
        }
        else
        {
            if (Math.Abs(_stretch.Peek()) > 1e-4)
            {
                _stretch.Jump(0);
            }
            double raw = min + fraction * (max - min);
            _value.Set(SnapToStep(raw, min, max, step));
        }
    }

    private void HandleKeyDown(KeyEvent e, double current, double min, double max, double step)
    {
        if (e.Key is "Enter" or " ")
        {
            e.PreventDefault();
            return;
        }
        if (Disabled || (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta | KeyModifiers.AltGraph)) != 0)
        {
            return;
        }

        double page = (max - min) / 10.0;
        double? next = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => SnapToStep(current - step, min, max, step),
            "ArrowRight" or "ArrowUp" => SnapToStep(current + step, min, max, step),
            "PageDown" => SnapToStep(current - page, min, max, step),
            "PageUp" => SnapToStep(current + page, min, max, step),
            "Home" => min,
            "End" => max,
            _ => null,
        };
        if (next is null) return;

        e.PreventDefault();
        _value.Set(Clamp(next.Value, min, max));
    }

    private bool TryPointerMetrics(PointerEvent e, out double fraction, out double width, out double localX)
    {
        fraction = 0;
        width = 0;
        localX = 0;
        if (_trackRef.Current is not { IsAttached: true } track) return false;
        var bounds = track.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 0) return false;
        var position = e.Position;
        if (track.Root?.Pipeline is RenderPipeline pipeline && !pipeline.TryMapToElement(track, position, out position))
        {
            return false;
        }
        width = bounds.Width;
        localX = (double)position.X - bounds.Left;
        fraction = localX / bounds.Width;
        return double.IsFinite(fraction);
    }

    private static double Clamp(double value, double min, double max)
        => double.IsNaN(value) ? min : Math.Clamp(value, min, max);

    private static double SnapToStep(double value, double min, double max, double step)
    {
        if (value <= min || max <= min) return min;
        if (value >= max) return max;
        double index = Math.Round((value - min) / step, MidpointRounding.AwayFromZero);
        double snapped = min + index * step;
        int decimals = DecimalPlaces(step);
        if (decimals <= 12)
        {
            snapped = Math.Round(snapped, decimals, MidpointRounding.AwayFromZero);
        }
        return Math.Clamp(snapped, min, max);
    }

    private static int DecimalPlaces(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int expIndex = text.IndexOf('E', StringComparison.OrdinalIgnoreCase);
        int end = expIndex < 0 ? text.Length : expIndex;
        int dot = text.IndexOf('.', StringComparison.Ordinal);
        int places = dot < 0 ? 0 : end - dot - 1;
        if (expIndex >= 0 && int.TryParse(text.AsSpan(expIndex + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int exp))
        {
            places -= exp;
        }
        return Math.Max(0, places);
    }

    private sealed class DragState(Element host, long pointerId)
    {
        internal Element Host { get; } = host;
        internal long PointerId { get; } = pointerId;
    }
}
