using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Mobile cylindrical wheel picker drum showing a centered selection band, previous/next 44px controls,
/// direct row tap selection, vertical pointer drag stepping, keyboard navigation, and <see cref="HapticKind.Selection"/> feedback.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class WheelPicker : Component
{
    private const double RowHeightPx = 44.0;
    private const double RubberStretch = 40.0;

    private readonly ControllableState<int> _selectedIndex = new();
    private readonly MotionValue _springOffsetY = new(0.0);
    private readonly Ref<Element> _drumListRef = new();
    private long? _pointerId;
    private double _lastY;
    private TimeSpan _lastTime;
    private double _dragRemainderY;
    private double _velocityY;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _springOffsetY.IsAnimating;

    public IReadOnlyList<string>? Items { get; set; }
    public int? SelectedIndex { get; set; }
    public int DefaultSelectedIndex { get; set; }
    public Action<int>? SelectedIndexChanged { get; set; }
    public int VisibleCount { get; set; } = 5;
    public string? AriaLabel { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Moves selection one item upward.</summary>
    public void SelectPrevious()
    {
        int count = Items?.Count ?? 0;
        if (Disabled || count <= 1) return;
        int current = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, count - 1);
        SelectIndex(current - 1);
    }

    /// <summary>Moves selection one item downward.</summary>
    public void SelectNext()
    {
        int count = Items?.Count ?? 0;
        if (Disabled || count <= 1) return;
        int current = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, count - 1);
        SelectIndex(current + 1);
    }

    /// <summary>Selects the clamped item index with selection haptic feedback.</summary>
    public void SelectIndex(int index)
    {
        int count = Items?.Count ?? 0;
        if (Disabled || count == 0) return;
        int clamped = Math.Clamp(index, 0, count - 1);
        int current = SelectedIndex ?? _selectedIndex.Value;
        if (clamped != current)
        {
            Haptics.Trigger(HapticKind.Selection);
            _selectedIndex.Set(clamped);
        }
    }

    protected override void OnUnmount()
    {
        _springOffsetY.Dispose();
    }

    private void ApplyDrumOffset(double offsetY)
    {
        if (_drumListRef.Current is not { IsAttached: true } el) return;
        el.SetStyleOverride(
            "transform",
            Math.Abs(offsetY) > 0.05 ? FormattableString.Invariant($"translate3d(0, {offsetY:0.##}px, 0)") : null);
    }

    protected override Node Build()
    {
        _buildCount++;
        _springOffsetY.OnUpdate ??= ApplyDrumOffset;
        int count = Items?.Count ?? 0;
        int fallbackDefault = count > 0 ? Math.Clamp(DefaultSelectedIndex, 0, count - 1) : 0;
        int current = count > 0
            ? Math.Clamp(_selectedIndex.Sync(SelectedIndex, fallbackDefault, SelectedIndexChanged), 0, count - 1)
            : 0;

        int visible = Math.Max(3, VisibleCount | 1); // ensure odd count >= 3
        int half = visible / 2;

        var rows = new NodeList();
        for (int offset = -half; offset <= half; offset++)
        {
            int idx = current + offset;
            bool isCenter = offset == 0;
            bool hasItem = idx >= 0 && idx < count;
            int distance = Math.Abs(offset);

            string opacityClass = distance switch
            {
                0 => "opacity-100 font-semibold text-foreground text-[16px]",
                1 => "opacity-65 font-normal text-secondary text-[14px]",
                _ => "opacity-35 font-normal text-muted text-[13px]",
            };

            if (!hasItem)
            {
                var spacer = new Div
                {
                    Key = "empty-" + offset.ToString(CultureInfo.InvariantCulture),
                    Class = "flex min-h-[44px] w-full items-center justify-center",
                };
                spacer.Attributes["aria-hidden"] = "true";
                rows.Add(spacer);
                continue;
            }

            string scaleStyle = distance switch
            {
                0 => "transform: scale(1);",
                1 => "transform: scale(0.94);",
                _ => "transform: scale(0.86);",
            };

            int targetIdx = idx;
            string text = Items![idx];
            var rowBtn = new UIButton
            {
                Key = "row-" + idx.ToString(CultureInfo.InvariantCulture),
                Disabled = Disabled,
                Class = MobileParts.Cn(
                    "relative z-10 flex min-h-[44px] w-full items-center justify-center border-0 bg-transparent px-3 text-center select-none outline-none cursor-pointer transition-[opacity,transform] duration-150 focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring disabled:pointer-events-none",
                    opacityClass),
                Style = scaleStyle,
                Children = [new UIText(text) { Class = "truncate" }],
                OnClick = _ => SelectIndex(targetIdx),
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["role"] = "option";
            rowBtn.Attributes["aria-selected"] = isCenter ? "true" : "false";
            rowBtn.Attributes["data-slot"] = "arc-mobile-wheel-item";
            rowBtn.Attributes["data-selected"] = isCenter ? "true" : "false";
            MobileParts.TouchTarget(rowBtn);
            rows.Add(rowBtn);
        }

        var highlightBand = new Div
        {
            Class = "pointer-events-none absolute inset-x-1 top-1/2 -translate-y-1/2 h-[44px] rounded-[12px] bg-surface-muted border border-border-subtle z-0",
        };
        highlightBand.Attributes["data-slot"] = "arc-mobile-wheel-band";
        highlightBand.Attributes["aria-hidden"] = "true";

        var drum = new Div
        {
            Class = "relative flex w-full flex-col overflow-hidden rounded-[16px] bg-surface touch-none select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Children = [highlightBand, new Div { Ref = _drumListRef, Class = "relative z-10 flex w-full flex-col", Children = rows }],
            OnPointerDown = e =>
            {
                if (Disabled || count <= 1) return;
                _springOffsetY.Stop();
                _pointerId = e.PointerId;
                _lastY = e.Position.Y;
                _lastTime = e.Timestamp;
                _dragRemainderY = 0;
                _velocityY = 0;
                e.CurrentTarget?.SetPointerCapture(e.PointerId);
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId || Disabled || count <= 1) return;
                double dy = e.Position.Y - _lastY;
                double dt = (e.Timestamp - _lastTime).TotalSeconds;
                if (dt > 0.001)
                {
                    double instV = dy / dt;
                    _velocityY = _velocityY * 0.4 + instV * 0.6;
                }
                _lastY = e.Position.Y;
                _lastTime = e.Timestamp;
                _dragRemainderY += dy;

                int activeIdx = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, count - 1);
                int steps = 0;
                while (_dragRemainderY <= -RowHeightPx && activeIdx + steps < count - 1)
                {
                    _dragRemainderY += RowHeightPx;
                    steps++;
                }
                while (_dragRemainderY >= RowHeightPx && activeIdx + steps > 0)
                {
                    _dragRemainderY -= RowHeightPx;
                    steps--;
                }

                if (steps != 0)
                {
                    SelectIndex(activeIdx + steps);
                }

                int nextIdx = Math.Clamp(activeIdx + steps, 0, count - 1);
                double visualOffset = _dragRemainderY;
                if ((nextIdx == 0 && visualOffset > 0) || (nextIdx == count - 1 && visualOffset < 0))
                {
                    visualOffset = Math.Sign(visualOffset) * RubberBand.Apply(Math.Abs(visualOffset), RubberStretch);
                }
                ApplyDrumOffset(visualOffset);
            },
            OnPointerUp = e => FinishDrag(e, count, cancelled: false),
            OnPointerCancel = e => FinishDrag(e, count, cancelled: true),
            OnKeyDown = e =>
            {
                if (Disabled || count <= 1) return;
                switch (e.Key)
                {
                    case "ArrowUp":
                        e.PreventDefault();
                        SelectPrevious();
                        break;
                    case "ArrowDown":
                        e.PreventDefault();
                        SelectNext();
                        break;
                    case "Home":
                        e.PreventDefault();
                        SelectIndex(0);
                        break;
                    case "End":
                        e.PreventDefault();
                        SelectIndex(count - 1);
                        break;
                }
            },
        };
        drum.Attributes["tabindex"] = Disabled ? "-1" : "0";
        drum.Attributes["role"] = "listbox";
        if (!string.IsNullOrEmpty(AriaLabel))
        {
            drum.Attributes["aria-label"] = AriaLabel;
        }
        drum.Attributes["data-selected-index"] = current.ToString(CultureInfo.InvariantCulture);
        if (Disabled) drum.Attributes["data-disabled"] = "true";

        return MobileParts.Style(
            drum,
            "arc-mobile-wheel-picker",
            MobileParts.Cn(Disabled ? "opacity-50" : null),
            Class,
            Rest);
    }

    private void FinishDrag(PointerEvent e, int count, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);

        double rem = _dragRemainderY;
        double vel = _velocityY;
        _dragRemainderY = 0;
        _velocityY = 0;

        if (!cancelled && count > 1 && Math.Abs(vel) > 120.0)
        {
            double projected = MomentumProjector.Project(vel, TimeSpan.FromMilliseconds(160));
            int momentumSteps = -(int)Math.Round(projected / RowHeightPx);
            if (momentumSteps != 0)
            {
                int activeIdx = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, count - 1);
                SelectIndex(activeIdx + momentumSteps);
            }
        }

        if (Math.Abs(rem) > 0.5 && !MobileParts.IsReducedMotion && Root?.Clock is { } clock)
        {
            _springOffsetY.Jump(Math.Clamp(rem, -RubberStretch, RubberStretch));
            _springOffsetY.AnimateTo(clock, 0.0, ArcSpring.Snappy, initialVelocity: vel * 0.25);
        }
        else
        {
            ApplyDrumOffset(0);
        }
    }
}
