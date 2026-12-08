using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>An option item in a mobile <see cref="Segmented"/> control.</summary>
public sealed record SegmentedItem(
    string Value,
    string Label,
    SvgDocument? Icon = null,
    bool Disabled = false);

/// <summary>
/// Touch-first mobile segmented control with 44px touch targets, <see cref="SelectionGlider"/> active highlight pill,
/// and <see cref="HapticKind.Selection"/> feedback on segment switch.
/// </summary>
public sealed partial class Segmented : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);
    private readonly SelectionGlider _glider = new();

    public IReadOnlyList<SegmentedItem>? Items { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public bool FullWidth { get; set; } = true;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Glider state helper tracking the active segment index.</summary>
    internal SelectionGlider Glider => _glider;

    protected override Node Build()
    {
        string fallback = DefaultValue.Length > 0
            ? DefaultValue
            : (Items is { Count: > 0 } ? Items[0].Value : "");

        string selectedValue = _value.Sync(Value, fallback, ValueChanged);
        int count = Items?.Count ?? 0;
        int activeIndex = -1;

        var segmentNodes = new NodeList();
        if (Items is not null)
        {
            for (int i = 0; i < count; i++)
            {
                var item = Items[i];
                bool active = string.Equals(item.Value, selectedValue, StringComparison.Ordinal);
                if (active) activeIndex = i;
                bool disabled = Disabled || item.Disabled;

                var itemContent = new NodeList();
                if (item.Icon is not null)
                {
                    itemContent.Add(MobileParts.Glyph(item.Icon, "size-4 shrink-0 pointer-events-none"));
                }
                if (!string.IsNullOrEmpty(item.Label))
                {
                    itemContent.Add(new UIText(item.Label));
                }

                var segBtn = new UIButton
                {
                    Key = item.Value.Length > 0 ? item.Value : i.ToString(CultureInfo.InvariantCulture),
                    Role = Role.Radio,
                    Disabled = disabled,
                    Class = MobileParts.Cn(
                        "relative z-10 inline-flex min-h-[44px] min-w-[44px] items-center justify-center gap-1.5 rounded-[12px] border-0 bg-transparent px-3 text-sm font-semibold whitespace-nowrap select-none outline-none cursor-pointer transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
                        active ? "text-foreground" : "text-secondary",
                        FullWidth ? "flex-1" : null),
                    Children = itemContent,
                    OnClick = e =>
                    {
                        if (disabled)
                        {
                            e.PreventDefault();
                            return;
                        }
                        if (!active)
                        {
                            Haptics.Trigger(HapticKind.Selection);
                            _value.Set(item.Value);
                        }
                    },
                };
                segBtn.Attributes["type"] = "button";
                segBtn.Attributes["data-slot"] = "arc-mobile-segmented-item";
                segBtn.Attributes["data-state"] = active ? "active" : "inactive";
                segBtn.Attributes["aria-checked"] = active ? "true" : "false";
                if (disabled) segBtn.Attributes["data-disabled"] = "true";
                MobileParts.TouchTarget(segBtn);
                segmentNodes.Add(segBtn);
            }
        }

        _glider.Update(activeIndex, count);

        var trackChildren = new NodeList();
        if (_glider.BuildHorizontalStyle(3) is { } gliderStyle)
        {
            var pill = new Span
            {
                Key = "__arc-mobile-segmented-glider",
                Class = "arc-mobile-glider pointer-events-none absolute top-[3px] bottom-[3px] z-0 rounded-[12px] border border-border bg-surface-raised shadow-resting",
                Style = gliderStyle,
            };
            pill.Attributes["data-slot"] = "arc-mobile-segmented-glider";
            pill.Attributes["aria-hidden"] = "true";
            trackChildren.Add(pill);
        }

        for (int i = 0; i < segmentNodes.Count; i++)
        {
            trackChildren.Add(segmentNodes[i]);
        }

        var track = new Div { Children = trackChildren };
        track.Attributes["role"] = "radiogroup";
        track.Attributes["data-value"] = selectedValue;
        track.Attributes["data-active-index"] = activeIndex.ToString(CultureInfo.InvariantCulture);

        return MobileParts.Style(
            track,
            "arc-mobile-segmented",
            MobileParts.Cn(
                "relative inline-flex min-h-[50px] items-center rounded-[15px] bg-surface-muted p-[3px]",
                FullWidth ? "w-full flex" : null),
            Class,
            Rest);
    }
}
