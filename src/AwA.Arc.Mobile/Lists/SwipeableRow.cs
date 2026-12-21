using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Gestures;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Which side of a <see cref="SwipeableRow"/> is currently revealed.</summary>
public enum SwipeRowSide
{
    None,
    Leading,
    Trailing,
}

/// <summary>An action revealed behind a <see cref="SwipeableRow"/> when swiped horizontally.</summary>
public sealed record SwipeRowAction(
    string Label,
    SvgDocument? Icon = null,
    bool Destructive = false,
    Action? OnInvoke = null,
    bool Primary = false,
    bool ClosesOnInvoke = true,
    bool Disabled = false);

/// <summary>
/// Mobile list row that slides horizontally to reveal <see cref="LeadingActions"/> (swipe right)
/// and <see cref="TrailingActions"/> (swipe left), with rubber-band stretch, threshold reveal,
/// full-swipe primary action invoke, and haptic feedback.
/// </summary>
public sealed partial class SwipeableRow : Component
{
    private const double RubberStretch = 64;
    private const double FullSwipeExtra = 48;
    private const double DragSlop = 8;

    private readonly State<SwipeRowSide> _revealedSide = new(SwipeRowSide.None);
    private readonly State<double> _offsetX = new(0);
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _contentRef = new();
    private readonly Ref<Element> _leadingTrayRef = new();
    private readonly Ref<Element> _trailingTrayRef = new();

    private long? _pointerId;
    private double _startX;
    private double _startY;
    private double _originOffset;
    private double _liveOffsetX;
    private bool _isDragging;
    private bool _pointerCaptured;
    private bool _fullSwipeArmed;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public IReadOnlyList<SwipeRowAction>? LeadingActions { get; set; }
    public IReadOnlyList<SwipeRowAction>? TrailingActions { get; set; }
    public bool AllowFullSwipe { get; set; } = true;
    public double ActionWidth { get; set; } = 76;
    public bool Disabled { get; set; }
    public Action<SwipeRowAction, SwipeRowSide>? OnActionInvoked { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Which action tray side is currently revealed.</summary>
    public SwipeRowSide RevealedSide => _revealedSide.Value;

    /// <summary>Current horizontal content offset in pixels.</summary>
    public double SwipeOffset => _isDragging ? _liveOffsetX : _offsetX.Value;

    private double LeadingWidth => (LeadingActions?.Count ?? 0) * Math.Max(MobileParts.MinTouchTarget, ActionWidth);
    private double TrailingWidth => (TrailingActions?.Count ?? 0) * Math.Max(MobileParts.MinTouchTarget, ActionWidth);

    /// <summary>Reveals <see cref="LeadingActions"/> if present.</summary>
    public void OpenLeading()
    {
        double w = LeadingWidth;
        if (w <= 0) return;
        _revealedSide.Value = SwipeRowSide.Leading;
        _offsetX.Value = w;
    }

    /// <summary>Reveals <see cref="TrailingActions"/> if present.</summary>
    public void OpenTrailing()
    {
        double w = TrailingWidth;
        if (w <= 0) return;
        _revealedSide.Value = SwipeRowSide.Trailing;
        _offsetX.Value = -w;
    }

    /// <summary>Closes any revealed action tray and returns the row to rest.</summary>
    public void Close()
    {
        _pointerId = null;
        _isDragging = false;
        _liveOffsetX = 0;
        _fullSwipeArmed = false;
        ClearDragOverrides();
        _revealedSide.Value = SwipeRowSide.None;
        _offsetX.Value = 0;
    }

    protected override Node Build()
    {
        _buildCount++;
        var side = _revealedSide.Value;
        double offset = _offsetX.Value;
        double actionW = Math.Max(MobileParts.MinTouchTarget, ActionWidth);
        bool disabled = Disabled;

        var layers = new NodeList();

        if (LeadingActions is { Count: > 0 })
        {
            layers.Add(BuildTray(LeadingActions, SwipeRowSide.Leading, actionW, offset > 0.5 || side == SwipeRowSide.Leading));
        }

        if (TrailingActions is { Count: > 0 })
        {
            layers.Add(BuildTray(TrailingActions, SwipeRowSide.Trailing, actionW, offset < -0.5 || side == SwipeRowSide.Trailing));
        }

        string transformStyle = string.Concat(
            "transform: translateX(",
            offset.ToString("0.##", CultureInfo.InvariantCulture),
            "px)");

        var contentHost = new Div
        {
            Ref = _contentRef,
            Class = "relative z-10 w-full min-h-[44px] bg-surface touch-pan-y select-none" +
                    (_pointerId is null && !MobileParts.IsReducedMotion ? " transition-transform duration-200" : ""),
            Style = transformStyle,
            Children = Children ?? new NodeList(),
            OnPointerDown = e =>
            {
                if (disabled) return;
                BeginDrag(e);
            },
            OnPointerMove = e =>
            {
                if (disabled) return;
                MoveDrag(e);
            },
            OnPointerUp = e => EndDrag(e, cancelled: false),
            OnPointerCancel = e => EndDrag(e, cancelled: true),
        };
        contentHost.Attributes["data-slot"] = "arc-mobile-swipeable-content";
        MobileParts.TouchTarget(contentHost);
        layers.Add(contentHost);

        var root = new Div
        {
            Ref = _rootRef,
            Children = layers,
        };
        root.Attributes["data-revealed-side"] = side switch
        {
            SwipeRowSide.Leading => "leading",
            SwipeRowSide.Trailing => "trailing",
            _ => "none",
        };
        root.Attributes["data-swipe-offset"] = offset.ToString("0.##", CultureInfo.InvariantCulture);

        return MobileParts.Style(
            root,
            "arc-mobile-swipeable-row",
            "relative w-full min-h-[44px] overflow-hidden bg-surface",
            Class,
            Rest);
    }

    private Div BuildTray(IReadOnlyList<SwipeRowAction> actions, SwipeRowSide side, double actionWidth, bool visible)
    {
        var buttons = new NodeList();
        for (int i = 0; i < actions.Count; i++)
        {
            var action = actions[i];
            var btnChildren = new NodeList();
            if (action.Icon is not null)
            {
                btnChildren.Add(MobileParts.Glyph(action.Icon, "size-5 shrink-0 pointer-events-none"));
            }
            if (!string.IsNullOrEmpty(action.Label))
            {
                btnChildren.Add(new UIText(action.Label)
                {
                    Class = "text-xs font-semibold leading-tight truncate max-w-full",
                });
            }

            string colorClass = action.Destructive
                ? "bg-danger text-accent-foreground"
                : action.Primary
                    ? "bg-accent text-accent-foreground"
                    : "bg-surface-muted text-foreground";

            var btn = new UIButton
            {
                Key = side.ToString() + "-" + i.ToString(CultureInfo.InvariantCulture),
                Disabled = action.Disabled,
                Class = MobileParts.Cn(
                    "arc-mobile-press flex h-full min-h-[44px] min-w-[44px] flex-col items-center justify-center gap-1 border-0 px-2 outline-none cursor-pointer disabled:opacity-45",
                    colorClass),
                Style = "width: " + actionWidth.ToString("0.##", CultureInfo.InvariantCulture) + "px",
                Children = btnChildren,
                OnClick = e =>
                {
                    e.StopPropagation();
                    InvokeAction(action, side);
                },
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-mobile-swipe-action";
            btn.Attributes["data-destructive"] = action.Destructive ? "true" : "false";
            MobileParts.TouchTarget(btn);
            buttons.Add(btn);
        }

        string alignClass = side == SwipeRowSide.Leading
            ? "left-0 justify-start"
            : "right-0 justify-end";

        var tray = new Div
        {
            Ref = side == SwipeRowSide.Leading ? _leadingTrayRef : _trailingTrayRef,
            Class = MobileParts.Cn(
                "absolute inset-y-0 z-0 flex items-stretch",
                alignClass,
                visible ? "opacity-100 pointer-events-auto" : "opacity-0 pointer-events-none"),
            Children = buttons,
        };
        tray.Attributes["data-slot"] = side == SwipeRowSide.Leading
            ? "arc-mobile-swipeable-leading"
            : "arc-mobile-swipeable-trailing";
        return tray;
    }

    private void BeginDrag(PointerEvent e)
    {
        if (LeadingWidth <= 0 && TrailingWidth <= 0)
        {
            return;
        }
        _pointerId = e.PointerId;
        _startX = e.Position.X;
        _startY = e.Position.Y;
        _originOffset = _offsetX.Peek();
        _liveOffsetX = _originOffset;
        _isDragging = false;
        _pointerCaptured = false;
        _fullSwipeArmed = false;
    }

    private void MoveDrag(PointerEvent e)
    {
        if (_pointerId != e.PointerId)
        {
            return;
        }
        double delta = e.Position.X - _startX;
        if (!_isDragging)
        {
            double deltaY = e.Position.Y - _startY;
            if (Math.Abs(delta) <= DragSlop || Math.Abs(deltaY) > Math.Abs(delta))
            {
                return;
            }
            _isDragging = true;
            _pointerCaptured = true;
            _contentRef.Current?.SetStyleOverride("transition", "none");
            e.CurrentTarget?.SetPointerCapture(e.PointerId);
        }
        double raw = _originOffset + delta;
        double leadW = LeadingWidth;
        double trailW = TrailingWidth;

        double clamped;
        if (raw > 0)
        {
            if (leadW <= 0)
            {
                clamped = 0;
            }
            else if (raw <= leadW)
            {
                clamped = raw;
            }
            else
            {
                clamped = leadW + RubberBand.Apply(raw - leadW, RubberStretch);
            }
        }
        else if (raw < 0)
        {
            if (trailW <= 0)
            {
                clamped = 0;
            }
            else if (-raw <= trailW)
            {
                clamped = raw;
            }
            else
            {
                clamped = -(trailW + RubberBand.Apply(-raw - trailW, RubberStretch));
            }
        }
        else
        {
            clamped = 0;
        }

        if (AllowFullSwipe)
        {
            bool armed = (leadW > 0 && raw >= leadW + FullSwipeExtra)
                      || (trailW > 0 && -raw >= trailW + FullSwipeExtra);
            if (armed && !_fullSwipeArmed)
            {
                Haptics.Trigger(HapticKind.Medium);
            }
            _fullSwipeArmed = armed;
        }

        _liveOffsetX = clamped;
        if (_contentRef.Current is { IsAttached: true } contentEl)
        {
            contentEl.SetStyleOverride("transform", FormattableString.Invariant($"translateX({clamped:0.##}px)"));
        }
        _rootRef.Current?.SetAttributeOverride("data-swipe-offset", clamped.ToString("0.##", CultureInfo.InvariantCulture));
        if (_leadingTrayRef.Current is { IsAttached: true } leadEl)
        {
            bool showLead = clamped > 0.5;
            leadEl.SetStyleOverrides(
            [
                new("opacity", showLead ? "1" : "0"),
                new("pointer-events", showLead ? "auto" : "none"),
            ]);
        }
        if (_trailingTrayRef.Current is { IsAttached: true } trailEl)
        {
            bool showTrail = clamped < -0.5;
            trailEl.SetStyleOverrides(
            [
                new("opacity", showTrail ? "1" : "0"),
                new("pointer-events", showTrail ? "auto" : "none"),
            ]);
        }
    }

    private void EndDrag(PointerEvent e, bool cancelled)
    {
        if (_pointerId != e.PointerId)
        {
            return;
        }
        _pointerId = null;
        bool wasDragging = _isDragging;
        _isDragging = false;
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        }
        if (!wasDragging)
        {
            return;
        }

        double current = _liveOffsetX;
        bool armed = _fullSwipeArmed;
        _fullSwipeArmed = false;
        ClearDragOverrides();

        if (cancelled)
        {
            Close();
            return;
        }

        double leadW = LeadingWidth;
        double trailW = TrailingWidth;

        if (armed && AllowFullSwipe)
        {
            if (current > 0 && FirstEnabled(LeadingActions) is { } leadAction)
            {
                InvokeAction(leadAction, SwipeRowSide.Leading);
                return;
            }
            if (current < 0 && FirstEnabled(TrailingActions) is { } trailAction)
            {
                InvokeAction(trailAction, SwipeRowSide.Trailing);
                return;
            }
        }

        if (leadW > 0 && current >= leadW * 0.45)
        {
            _revealedSide.Value = SwipeRowSide.Leading;
            _offsetX.Value = leadW;
            Haptics.Trigger(HapticKind.Light);
            return;
        }

        if (trailW > 0 && -current >= trailW * 0.45)
        {
            _revealedSide.Value = SwipeRowSide.Trailing;
            _offsetX.Value = -trailW;
            Haptics.Trigger(HapticKind.Light);
            return;
        }

        Close();
    }

    private void ClearDragOverrides()
    {
        _rootRef.Current?.SetAttributeOverride("data-swipe-offset", null);
        if (_contentRef.Current is { } contentEl)
        {
            contentEl.SetStyleOverride("transform", null);
            contentEl.SetStyleOverride("transition", null);
        }
        if (_leadingTrayRef.Current is { } leadEl)
        {
            leadEl.SetStyleOverride("opacity", null);
            leadEl.SetStyleOverride("pointer-events", null);
        }
        if (_trailingTrayRef.Current is { } trailEl)
        {
            trailEl.SetStyleOverride("opacity", null);
            trailEl.SetStyleOverride("pointer-events", null);
        }
    }

    private void InvokeAction(SwipeRowAction action, SwipeRowSide side)
    {
        if (action.Disabled)
        {
            return;
        }
        Haptics.Trigger(action.Destructive ? HapticKind.Warning : HapticKind.Light);
        action.OnInvoke?.Invoke();
        OnActionInvoked?.Invoke(action, side);
        if (action.ClosesOnInvoke)
        {
            Close();
        }
    }

    private static SwipeRowAction? FirstEnabled(IReadOnlyList<SwipeRowAction>? actions)
    {
        if (actions is null) return null;
        for (int i = 0; i < actions.Count; i++)
        {
            if (!actions[i].Disabled)
            {
                return actions[i];
            }
        }
        return null;
    }
}
