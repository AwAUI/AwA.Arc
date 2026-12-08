using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Mobile cylindrical wheel picker drum showing a centered selection band, previous/next 44px controls,
/// direct row tap selection, vertical pointer drag stepping, keyboard navigation, and <see cref="HapticKind.Selection"/> feedback.
/// </summary>
public sealed partial class WheelPicker : Component
{
    private const double StepDragPx = 28;

    private readonly ControllableState<int> _selectedIndex = new();
    private long? _pointerId;
    private double _lastStepY;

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

    protected override Node Build()
    {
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

            int targetIdx = idx;
            string text = Items![idx];
            var rowBtn = new UIButton
            {
                Key = "row-" + idx.ToString(CultureInfo.InvariantCulture),
                Disabled = Disabled,
                Class = MobileParts.Cn(
                    "relative z-10 flex min-h-[44px] w-full items-center justify-center border-0 bg-transparent px-3 text-center select-none outline-none cursor-pointer transition-opacity focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring disabled:pointer-events-none",
                    opacityClass),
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
            Children = [highlightBand, new Div { Class = "relative z-10 flex w-full flex-col", Children = rows }],
            OnPointerDown = e =>
            {
                if (Disabled || count <= 1) return;
                _pointerId = e.PointerId;
                _lastStepY = e.Position.Y;
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId || Disabled || count <= 1) return;
                double delta = e.Position.Y - _lastStepY;
                if (delta <= -StepDragPx)
                {
                    _lastStepY = e.Position.Y;
                    SelectNext();
                }
                else if (delta >= StepDragPx)
                {
                    _lastStepY = e.Position.Y;
                    SelectPrevious();
                }
            },
            OnPointerUp = e =>
            {
                if (_pointerId == e.PointerId) _pointerId = null;
            },
            OnPointerCancel = e =>
            {
                if (_pointerId == e.PointerId) _pointerId = null;
            },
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
}
