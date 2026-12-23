using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>
/// Interactive star rating control with zero-rebuild hover preview, keyboard stepping, and optional read-only mode.
/// </summary>
public sealed partial class Rating : Component
{
    private ControllableState<int> _value => field ??= new();
    private List<Ref<Element>> _starRefs => field ??= new(5);
    private int _hovered;
    private int _renderedMax;
    private int _currentValue;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public int? Value { get; set; }
    public int DefaultValue { get; set; }
    public Action<int>? ValueChanged { get; set; }
    public int Max { get; set; } = 5;
    public bool ReadOnly { get; set; }
    public bool Disabled { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        int max = Math.Max(1, Max);
        int rawValue = _value.Sync(Value, DefaultValue, ValueChanged);
        int current = Math.Clamp(rawValue, 0, max);
        bool interactive = !ReadOnly && !Disabled;
        _currentValue = current;
        _renderedMax = max;
        if (!interactive) _hovered = 0;
        int preview = interactive && _hovered > 0 ? Math.Clamp(_hovered, 1, max) : current;

        for (int i = 0; i < _starRefs.Count; i++)
        {
            _starRefs[i].Current?.SetAttributeOverride("data-filled", null);
        }
        while (_starRefs.Count < max)
        {
            _starRefs.Add(new Ref<Element>());
        }

        string starGlyphClass = Size switch
        {
            ControlSize.Small => "size-4 shrink-0 pointer-events-none",
            ControlSize.Large => "size-6 shrink-0 pointer-events-none",
            _ => "size-5 shrink-0 pointer-events-none",
        };

        var stars = new NodeList();
        for (int i = 1; i <= max; i++)
        {
            int star = i;
            bool filled = star <= preview;
            bool selected = star == current;

            var button = new UIButton
            {
                Key = star,
                Ref = _starRefs[i - 1],
                Role = Role.Radio,
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex items-center justify-center rounded-[10px] bg-transparent border-0 p-1 transition-[transform,color] duration-[467ms] ease-[var(--ease-arc-snappy)] outline-none select-none " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45",
                    interactive ? "cursor-pointer hover:scale-[1.12] active:scale-[0.86]" : "cursor-default"),
                OnPointerEnter = _ =>
                {
                    if (interactive) UpdateHoverPreview(star);
                },
                OnClick = e =>
                {
                    if (!e.DefaultPrevented && interactive)
                    {
                        _value.Set(star);
                    }
                },
                OnKeyDown = e =>
                {
                    if (!interactive)
                    {
                        return;
                    }
                    if (e.Key is "ArrowRight" or "ArrowUp")
                    {
                        e.PreventDefault();
                        _value.Set(Math.Min(max, current + 1));
                    }
                    else if (e.Key is "ArrowLeft" or "ArrowDown")
                    {
                        e.PreventDefault();
                        _value.Set(Math.Max(1, current - 1));
                    }
                },
                Children = [ArcParts.Glyph(ArcIcons.Star, starGlyphClass)],
            };
            button.Attributes["type"] = "button";
            button.Attributes["data-slot"] = "arc-rating-star";
            button.Attributes["data-filled"] = filled ? "true" : "false";
            button.Attributes["aria-checked"] = selected ? "true" : "false";
            button.Attributes["aria-label"] = star.ToString(CultureInfo.InvariantCulture) + " of " + max.ToString(CultureInfo.InvariantCulture);
            stars.Add(button);
        }

        var root = ArcParts.Style(
            new Div
            {
                OnPointerLeave = _ => UpdateHoverPreview(0),
                Children = stars,
            },
            "arc-rating",
            "inline-flex w-fit items-center gap-1",
            Class,
            Rest);
        root.Attributes["role"] = "radiogroup";
        root.Attributes["aria-label"] ??= "Rating";
        root.Attributes["data-readonly"] = ReadOnly ? "true" : null;
        root.Attributes["data-disabled"] = Disabled ? "" : null;
        return root;
    }

    private void UpdateHoverPreview(int nextHover)
    {
        if (_hovered == nextHover) return;
        _hovered = nextHover;
        int preview = nextHover > 0 ? Math.Clamp(nextHover, 1, _renderedMax) : _currentValue;
        int count = Math.Min(_renderedMax, _starRefs.Count);
        for (int i = 0; i < count; i++)
        {
            _starRefs[i].Current?.SetAttributeOverride("data-filled", (i + 1) <= preview ? "true" : "false");
        }
    }
}
