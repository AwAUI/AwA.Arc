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
    private readonly Ref<Element> _trackRef = new();
    private long? _pointerId;
    private Element? _captureHost;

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
                        ApplyFraction(frac, min, max, step);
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

        var root = new Div { Children = wrapperChildren };
        root.Attributes["data-value"] = current.ToString("R", CultureInfo.InvariantCulture);

        return MobileParts.Style(
            root,
            "arc-mobile-touch-slider",
            "flex w-full flex-col gap-1",
            Class,
            Rest);
    }

    private void StartDrag(PointerEvent e, double min, double max, double step)
    {
        if (e.CurrentTarget is not { } host) return;
        host.SetPointerCapture(e.PointerId);
        _pointerId = e.PointerId;
        _captureHost = host;
        _dragging.Value = true;
        if (TryPointerFraction(e, out double frac))
        {
            ApplyFraction(frac, min, max, step);
        }
    }

    private void EndDrag(PointerEvent e, double min, double max, double step, bool commit)
    {
        if (_pointerId != e.PointerId) return;
        try
        {
            if (commit && TryPointerFraction(e, out double frac))
            {
                ApplyFraction(frac, min, max, step);
            }
        }
        finally
        {
            StopDrag();
        }
    }

    private void StopDrag()
    {
        if (_pointerId is { } pid && _captureHost is { } host)
        {
            host.ReleasePointerCapture(pid);
        }
        _pointerId = null;
        _captureHost = null;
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

    private void ApplyFraction(double fraction, double min, double max, double step)
    {
        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        double snapped = SnapToStep(min + clamped * (max - min), min, max, step);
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
