using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc range slider with custom track, accent fill, elevated thumb, pointer drag, and keyboard control.</summary>
public sealed partial class Slider : Component
{
    private ControllableState<double> _value => field ??= new();
    private State<bool> _dragging => field ??= new(false);
    private State<string?> _liveValueLabel => field ??= new((string?)null);
    private Ref<Element> _trackRef => field ??= new();
    private Ref<Element> _fillRef => field ??= new();
    private Ref<Element> _thumbRef => field ??= new();
    private Ref<Element> _interactiveRef => field ??= new();
    private DragState? _drag;
    private double _liveDragValue;
    private bool _hasLiveDragValue;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public double? Value { get; set; }
    public double? DefaultValue { get; set; }
    public Action<double>? ValueChanged { get; set; }
    public double Min { get; set; }
    public double Max { get; set; } = 100;
    public double Step { get; set; } = 1;
    public bool ShowValue { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        double min = double.IsFinite(Min) ? Min : 0;
        double max = double.IsFinite(Max) && Max >= min ? Max : min;
        double step = double.IsFinite(Step) && Step > 0 ? Step : 1;

        double defaultVal = Clamp(DefaultValue ?? min, min, max);
        double current = Clamp(_value.Sync(Value, defaultVal, ValueChanged), min, max);
        double fraction = max > min ? (current - min) / (max - min) : 0;
        string percent = (fraction * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
        bool dragging = _dragging.Value && !Disabled;

        UseEffect(() =>
        {
            if (Disabled) StopDrag();
            return StopDrag;
        }, Disabled);

        var fill = new Div
        {
            Ref = _fillRef,
            Class = "pointer-events-none absolute inset-y-0 left-0 rounded-pill bg-control-fill",
            Style = "width: " + percent,
        };
        fill.Attributes["data-slot"] = "arc-slider-fill";

        var track = new Div
        {
            Ref = _trackRef,
            Class = "relative h-1.5 w-full grow overflow-hidden rounded-pill bg-control-track transition-colors group-hover/slider:bg-control-track-hover",
            Children = [fill],
        };
        track.Attributes["data-slot"] = "arc-slider-track";

        var thumbVisual = new Div
        {
            Class = "size-[22px] rounded-pill border border-border-subtle bg-control-thumb shadow-thumb",
        };
        thumbVisual.Attributes["data-slot"] = "arc-slider-thumb-visual";

        var thumb = new Div
        {
            Ref = _thumbRef,
            Class = "pointer-events-none absolute top-1/2 flex items-center justify-center shrink-0",
            Style = "left: " + percent + "; transform: translate(-50%, -50%)",
            Children = [thumbVisual],
        };
        thumb.Attributes["data-slot"] = "arc-slider-thumb";

        var rail = new Div
        {
            Class = "relative flex h-6 w-full flex-1 items-center",
            Children = [track, thumb],
        };
        rail.Attributes["aria-hidden"] = "true";

        var interactive = new UIButton
        {
            Ref = _interactiveRef,
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "group/slider relative flex h-7 w-full min-w-0 flex-1 touch-none items-center border-0 bg-transparent px-2.5 py-0 select-none outline-none cursor-pointer " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring rounded-pill disabled:pointer-events-none disabled:opacity-50",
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
        interactive.Attributes["type"] = "button";
        interactive.Attributes["data-slot"] = "arc-slider-control";
        interactive.Attributes["data-state"] = Disabled ? "disabled" : dragging ? "dragging" : "idle";
        interactive.Attributes["aria-orientation"] = "horizontal";
        interactive.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        interactive.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        interactive.Attributes["aria-valuenow"] = current.ToString("R", CultureInfo.InvariantCulture);

        if (!ShowValue)
        {
            return ArcParts.Style(interactive, "arc-slider", null, Class, Rest);
        }

        string formattedValue = current.ToString("0.##", CultureInfo.InvariantCulture);
        var valueLabel = new SliderValueText
        {
            FallbackText = formattedValue,
            LiveTextState = _liveValueLabel,
        };

        return ArcParts.Style(
            new Div { Children = [interactive, valueLabel] },
            "arc-slider",
            "flex w-full items-center gap-3",
            Class,
            Rest);
    }

    private void StartDrag(PointerEvent e, double min, double max, double step)
    {
        if (e.Button != PointerButtons.Left && (e.PointerType == PointerType.Mouse || e.Button != PointerButtons.None))
        {
            return;
        }
        if (e.CurrentTarget is not { } host || !TryPointerFraction(e, out double fraction))
        {
            return;
        }

        host.SetPointerCapture(e.PointerId);
        bool imperativeFastPath = CanUseImperativeDrag();
        _drag = new DragState(host, e.PointerId, imperativeFastPath);
        _hasLiveDragValue = false;
        if (imperativeFastPath)
        {
            _interactiveRef.Current?.SetAttributeOverride("data-state", "dragging");
        }
        else
        {
            _dragging.Value = true;
        }
        ApplyFraction(fraction, min, max, step, commit: !imperativeFastPath);
    }

    private void MoveDrag(PointerEvent e, DragState drag, double min, double max, double step)
    {
        if (!drag.Host.HasPointerCapture(drag.PointerId))
        {
            StopDrag();
            return;
        }
        if (TryPointerFraction(e, out double fraction))
        {
            ApplyFraction(fraction, min, max, step, commit: !drag.ImperativeFastPath);
        }
    }

    private void EndDrag(PointerEvent e, double min, double max, double step, bool commit)
    {
        var drag = _drag;
        if (drag is null || drag.PointerId != e.PointerId) return;
        double? committedValue = null;
        try
        {
            if (commit && !e.DefaultPrevented && TryPointerFraction(e, out double fraction))
            {
                committedValue = ComputeSnapped(fraction, min, max, step);
            }
            else if (commit && drag.ImperativeFastPath && _hasLiveDragValue)
            {
                committedValue = _liveDragValue;
            }
        }
        finally
        {
            StopDrag();
        }
        if (committedValue.HasValue)
        {
            _value.Set(committedValue.Value);
        }
    }

    private void StopDrag()
    {
        var drag = _drag;
        if (drag is null) return;
        _drag = null;
        _hasLiveDragValue = false;
        drag.Host.ReleasePointerCapture(drag.PointerId);
        if (drag.ImperativeFastPath)
        {
            _fillRef.Current?.SetStyleOverride("width", null);
            _thumbRef.Current?.SetStyleOverride("left", null);
            _interactiveRef.Current?.SetAttributeOverride("data-state", null);
            _interactiveRef.Current?.SetAttributeOverride("aria-valuenow", null);
            if (_liveValueLabel.Peek() is not null)
            {
                _liveValueLabel.Value = null;
            }
        }
        if (_dragging.Peek())
        {
            _dragging.Value = false;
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

    private bool TryPointerFraction(PointerEvent e, out double fraction)
    {
        fraction = 0;
        if (_trackRef.Current is not { IsAttached: true } track) return false;
        var bounds = track.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 0) return false;
        var position = e.Position;
        if (track.Root?.Pipeline is RenderPipeline pipeline && !pipeline.TryMapToElement(track, position, out position))
        {
            return false;
        }
        fraction = ((double)position.X - bounds.Left) / bounds.Width;
        return double.IsFinite(fraction);
    }

    private bool CanUseImperativeDrag()
        => !Value.HasValue
           && ValueChanged is null
           && _fillRef.Current is { IsAttached: true }
           && _thumbRef.Current is { IsAttached: true };

    private static double ComputeSnapped(double fraction, double min, double max, double step)
    {
        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        double raw = min + clamped * (max - min);
        return SnapToStep(raw, min, max, step);
    }

    private void ApplyFraction(double fraction, double min, double max, double step, bool commit)
    {
        double snapped = ComputeSnapped(fraction, min, max, step);
        if (!commit && _fillRef.Current is { IsAttached: true } fillEl && _thumbRef.Current is { IsAttached: true } thumbEl)
        {
            _liveDragValue = snapped;
            _hasLiveDragValue = true;
            double frac = max > min ? (snapped - min) / (max - min) : 0.0;
            string percent = (frac * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
            fillEl.SetStyleOverride("width", percent);
            thumbEl.SetStyleOverride("left", percent);
            _interactiveRef.Current?.SetAttributeOverride("aria-valuenow", snapped.ToString("R", CultureInfo.InvariantCulture));
            if (ShowValue)
            {
                string nextText = snapped.ToString("0.##", CultureInfo.InvariantCulture);
                if (!string.Equals(_liveValueLabel.Peek(), nextText, StringComparison.Ordinal))
                {
                    _liveValueLabel.Value = nextText;
                }
            }
            return;
        }
        _value.Set(snapped);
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

    private sealed class DragState(Element host, long pointerId, bool imperativeFastPath)
    {
        internal Element Host { get; } = host;
        internal long PointerId { get; } = pointerId;
        internal bool ImperativeFastPath { get; } = imperativeFastPath;
    }

    /// <summary>Isolated 1-node leaf for <see cref="Slider.ShowValue"/> so live drag updates never rebuild the outer slider.</summary>
    private sealed partial class SliderValueText : Component
    {
        public string FallbackText { get; set; } = "";
        public State<string?>? LiveTextState { get; set; }

        protected override Node Build()
        {
            string display = LiveTextState?.Value ?? FallbackText;
            var label = new UIText(display)
            {
                Class = "min-w-[2.5rem] shrink-0 text-right text-xs font-medium tabular-nums text-secondary",
            };
            label.Attributes["data-slot"] = "arc-slider-value";
            return label;
        }
    }
}
