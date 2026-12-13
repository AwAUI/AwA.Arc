using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first mobile slider with a 44px tall interactive hit track, 28px elevated thumb,
/// pointer drag and keyboard stepping, optional label and readout, and step/endpoint <see cref="Haptics"/>.
/// </summary>
public sealed partial class TouchSlider : Component
{
    private readonly ControllableState<double> _value = new();
    private readonly State<bool> _dragging = new(false);
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _trackRef = new();
    private readonly Ref<Element> _fillRef = new();
    private readonly Ref<Element> _thumbRef = new();
    private readonly Ref<Element> _interactiveRef = new();
    private long? _pointerId;
    private Element? _captureHost;
    private bool _imperativeDrag;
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
    public string? Label { get; set; }
    public bool ShowValue { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => StopDrag();

    protected override Node Build()
    {
        _buildCount++;
        double min = double.IsFinite(Min) ? Min : 0;
        double max = double.IsFinite(Max) && Max >= min ? Max : min;
        double step = double.IsFinite(Step) && Step > 0 ? Step : 1;

        double defaultVal = Clamp(DefaultValue ?? min, min, max);
        double current = Clamp(_value.Sync(Value, defaultVal, ValueChanged), min, max);
        double fraction = max > min ? (current - min) / (max - min) : 0;
        string pct = (fraction * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
        bool dragging = _dragging.Value && !Disabled;

        var fill = new Div
        {
            Ref = _fillRef,
            Class = "pointer-events-none absolute inset-y-0 left-0 rounded-pill bg-accent",
            Style = "width: " + pct,
        };
        fill.Attributes["data-slot"] = "arc-mobile-touch-slider-fill";

        var track = new Div
        {
            Ref = _trackRef,
            Class = "relative h-2 w-full overflow-hidden rounded-pill bg-control-track",
            Children = [fill],
        };
        track.Attributes["data-slot"] = "arc-mobile-touch-slider-track";

        var thumb = new Div
        {
            Ref = _thumbRef,
            Class = "pointer-events-none absolute top-1/2 size-7 rounded-full border border-border-subtle bg-surface-raised shadow-floating",
            Style = "left: " + pct + "; transform: translate(-50%, -50%)",
        };
        thumb.Attributes["data-slot"] = "arc-mobile-touch-slider-thumb";

        var rail = new Div
        {
            Class = "relative flex h-7 w-full items-center",
            Children = [track, thumb],
        };
        rail.Attributes["aria-hidden"] = "true";

        var interactive = new UIButton
        {
            Ref = _interactiveRef,
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "relative flex min-h-[44px] w-full flex-1 items-center border-0 bg-transparent px-3.5 py-0 touch-none select-none outline-none cursor-pointer rounded-pill focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
            Children = [rail],
            OnPointerDown = e =>
            {
                if (!Disabled) StartDrag(e, min, max, step);
            },
            OnPointerMove = e =>
            {
                if (!Disabled && _pointerId == e.PointerId)
                {
                    if (TryPointerFraction(e, out double frac))
                    {
                        ApplyFraction(frac, min, max, step, commit: !_imperativeDrag);
                    }
                }
            },
            OnPointerUp = e => EndDrag(e, min, max, step, commit: !Disabled),
            OnPointerCancel = e => EndDrag(e, min, max, step, commit: false),
            OnKeyDown = e => HandleKeyDown(e, current, min, max, step),
        };
        interactive.Attributes["type"] = "button";
        interactive.Attributes["data-slot"] = "arc-mobile-touch-slider-control";
        interactive.Attributes["data-state"] = Disabled ? "disabled" : dragging ? "dragging" : "idle";
        interactive.Attributes["aria-orientation"] = "horizontal";
        interactive.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        interactive.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        interactive.Attributes["aria-valuenow"] = current.ToString("R", CultureInfo.InvariantCulture);
        if (!string.IsNullOrEmpty(Label))
        {
            interactive.Attributes["aria-label"] = Label;
        }
        MobileParts.TouchTarget(interactive);

        var wrapperChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label) || ShowValue)
        {
            var headerChildren = new NodeList();
            if (!string.IsNullOrEmpty(Label))
            {
                headerChildren.Add(new UIText(Label)
                {
                    Class = "text-sm font-medium text-foreground",
                });
            }
            if (ShowValue)
            {
                var valText = new UIText(current.ToString("0.##", CultureInfo.InvariantCulture))
                {
                    Class = "text-sm font-semibold tabular-nums text-secondary ml-auto",
                };
                valText.Attributes["data-slot"] = "arc-mobile-touch-slider-value";
                headerChildren.Add(valText);
            }
            wrapperChildren.Add(new Div
            {
                Class = "flex w-full items-center justify-between gap-2 px-1",
                Children = headerChildren,
            });
        }
        wrapperChildren.Add(interactive);

        var root = new Div { Ref = _rootRef, Children = wrapperChildren };
        root.Attributes["data-value"] = current.ToString("R", CultureInfo.InvariantCulture);

        return MobileParts.Style(
            root,
            "arc-mobile-touch-slider",
            "flex w-full flex-col gap-1",
            Class,
            Rest);
    }

    private bool CanUseImperativeDrag()
        => !Value.HasValue
           && ValueChanged is null
           && !ShowValue
           && _fillRef.Current is { IsAttached: true }
           && _thumbRef.Current is { IsAttached: true };

    private void StartDrag(PointerEvent e, double min, double max, double step)
    {
        if (e.CurrentTarget is not { } host) return;
        host.SetPointerCapture(e.PointerId);
        _pointerId = e.PointerId;
        _captureHost = host;
        _imperativeDrag = CanUseImperativeDrag();
        _hasLiveDragValue = false;
        _liveDragValue = _value.Value;
        if (_imperativeDrag)
        {
            _interactiveRef.Current?.SetAttributeOverride("data-state", "dragging");
        }
        else
        {
            _dragging.Value = true;
        }
        if (TryPointerFraction(e, out double frac))
        {
            ApplyFraction(frac, min, max, step, commit: !_imperativeDrag);
        }
    }

    private void EndDrag(PointerEvent e, double min, double max, double step, bool commit)
    {
        if (_pointerId != e.PointerId) return;
        double? committedValue = null;
        try
        {
            if (commit && TryPointerFraction(e, out double frac))
            {
                committedValue = SnapToStep(min + Math.Clamp(frac, 0.0, 1.0) * (max - min), min, max, step);
            }
            else if (commit && _imperativeDrag && _hasLiveDragValue)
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
            CommitValue(committedValue.Value, min, max);
        }
    }

    private void StopDrag()
    {
        if (_pointerId is { } pid && _captureHost is { } host)
        {
            host.ReleasePointerCapture(pid);
        }
        bool wasImperative = _imperativeDrag;
        _pointerId = null;
        _captureHost = null;
        _imperativeDrag = false;
        _hasLiveDragValue = false;
        if (wasImperative)
        {
            _fillRef.Current?.SetStyleOverride("width", null);
            _thumbRef.Current?.SetStyleOverride("left", null);
            _interactiveRef.Current?.SetAttributeOverride("data-state", null);
            _interactiveRef.Current?.SetAttributeOverride("aria-valuenow", null);
            _rootRef.Current?.SetAttributeOverride("data-value", null);
        }
        if (_dragging.Peek())
        {
            _dragging.Value = false;
        }
    }

    private void HandleKeyDown(KeyEvent e, double current, double min, double max, double step)
    {
        if (Disabled) return;
        double page = Math.Max(step, (max - min) / 10.0);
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
        CommitValue(next.Value, min, max);
    }

    private bool TryPointerFraction(PointerEvent e, out double fraction)
    {
        fraction = 0;
        if (_trackRef.Current is not { IsAttached: true } track) return false;
        var bounds = track.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 0) return false;
        var pos = e.Position;
        if (track.Root?.Pipeline is RenderPipeline pipeline && !pipeline.TryMapToElement(track, pos, out pos))
        {
            return false;
        }
        fraction = ((double)pos.X - bounds.Left) / bounds.Width;
        return double.IsFinite(fraction);
    }

    private void ApplyFraction(double fraction, double min, double max, double step, bool commit = true)
    {
        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        double snapped = SnapToStep(min + clamped * (max - min), min, max, step);
        if (!commit && _fillRef.Current is { IsAttached: true } fillEl && _thumbRef.Current is { IsAttached: true } thumbEl)
        {
            if (!_hasLiveDragValue || Math.Abs(snapped - _liveDragValue) > 1e-9)
            {
                _liveDragValue = snapped;
                _hasLiveDragValue = true;
                bool atEdge = Math.Abs(snapped - min) <= 1e-9 || Math.Abs(snapped - max) <= 1e-9;
                Haptics.Trigger(atEdge ? HapticKind.Light : HapticKind.Selection);
                double frac = max > min ? (snapped - min) / (max - min) : 0.0;
                string pct = (frac * 100.0).ToString("0.####", CultureInfo.InvariantCulture) + "%";
                fillEl.SetStyleOverride("width", pct);
                thumbEl.SetStyleOverride("left", pct);
                string valStr = snapped.ToString("R", CultureInfo.InvariantCulture);
                _interactiveRef.Current?.SetAttributeOverride("aria-valuenow", valStr);
                _rootRef.Current?.SetAttributeOverride("data-value", valStr);
            }
            return;
        }
        CommitValue(snapped, min, max);
    }

    private void CommitValue(double next, double min, double max)
    {
        double prev = _value.Value;
        double clamped = Clamp(next, min, max);
        if (Math.Abs(clamped - prev) > 1e-9)
        {
            bool atEdge = Math.Abs(clamped - min) <= 1e-9 || Math.Abs(clamped - max) <= 1e-9;
            Haptics.Trigger(atEdge ? HapticKind.Light : HapticKind.Selection);
            _value.Set(clamped);
        }
    }

    private static double Clamp(double value, double min, double max)
        => double.IsNaN(value) ? min : Math.Clamp(value, min, max);

    private static double SnapToStep(double value, double min, double max, double step)
    {
        if (value <= min || max <= min) return min;
        if (value >= max) return max;
        double idx = Math.Round((value - min) / step, MidpointRounding.AwayFromZero);
        return Math.Clamp(min + idx * step, min, max);
    }
}
