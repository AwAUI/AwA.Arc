using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>A destination tab item inside a mobile <see cref="Tabbar"/>.</summary>
public sealed record TabbarItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    int BadgeCount = 0,
    bool Disabled = false);

/// <summary>
/// Mobile bottom tab bar with 44px+ touch tab buttons, <see cref="SelectionGlider"/> active pill highlight,
/// numeric badges, and <see cref="HapticKind.Selection"/> feedback on tab switches.
/// </summary>
public sealed partial class Tabbar : Component
{
    private readonly ControllableState<string> _activeId = new(StringComparer.Ordinal);
    private readonly SelectionGlider _glider = new();

    public IReadOnlyList<TabbarItem>? Items { get; set; }
    public string? ActiveId { get; set; }
    public string? DefaultActiveId { get; set; }
    public Action<string>? ActiveIdChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Glider state helper tracking the active tab index.</summary>
    internal SelectionGlider Glider => _glider;

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<TabbarItem>();
        string fallback = !string.IsNullOrEmpty(DefaultActiveId)
            ? DefaultActiveId!
            : (items.Count > 0 ? items[0].Id : "");

        string activeId = _activeId.Sync(ActiveId, fallback, ActiveIdChanged);
        int activeIndex = -1;

        var tabButtons = new NodeList();
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool active = string.Equals(item.Id, activeId, StringComparison.Ordinal);
            if (active) activeIndex = i;

            var inner = new NodeList();
            if (item.Icon is not null)
            {
                var iconWrapChildren = new NodeList
                {
                    MobileParts.Glyph(item.Icon, "size-[22px] pointer-events-none"),
                };
                if (item.BadgeCount > 0)
                {
                    string badgeText = item.BadgeCount > 99
                        ? "99+"
                        : item.BadgeCount.ToString(CultureInfo.InvariantCulture);
                    var badge = new Span
                    {
                        Class = "absolute -top-1.5 -right-2.5 flex min-w-[18px] h-[18px] items-center justify-center rounded-pill bg-danger px-1 text-[10px] font-bold text-accent-foreground leading-none",
                        Children = [new UIText(badgeText)],
                    };
                    badge.Attributes["data-slot"] = "arc-mobile-tabbar-badge";
                    iconWrapChildren.Add(badge);
                }
                inner.Add(new Span
                {
                    Class = "relative inline-flex items-center justify-center",
                    Children = iconWrapChildren,
                });
            }

            if (!string.IsNullOrEmpty(item.Label))
            {
                inner.Add(new UIText(item.Label)
                {
                    Class = "text-[11px] font-semibold leading-tight truncate max-w-full",
                });
            }

            var tabBtn = new UIButton
            {
                Key = item.Id.Length > 0 ? item.Id : i.ToString(CultureInfo.InvariantCulture),
                Role = Role.Tab,
                Disabled = item.Disabled,
                Class = MobileParts.Cn(
                    "arc-mobile-press relative z-10 flex min-h-[48px] min-w-[44px] flex-1 flex-col items-center justify-center gap-0.5 rounded-[14px] border-0 bg-transparent px-2 py-1 select-none outline-none cursor-pointer transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 disabled:pointer-events-none",
                    active ? "text-accent" : "text-secondary"),
                Children = inner,
                OnClick = e =>
                {
                    if (item.Disabled)
                    {
                        e.PreventDefault();
                        return;
                    }
                    if (!active)
                    {
                        Haptics.Trigger(HapticKind.Selection);
                        _activeId.Set(item.Id);
                    }
                },
            };
            tabBtn.Attributes["type"] = "button";
            tabBtn.Attributes["data-slot"] = "arc-mobile-tabbar-item";
            tabBtn.Attributes["data-state"] = active ? "active" : "inactive";
            tabBtn.Attributes["aria-selected"] = active ? "true" : "false";
            if (item.Disabled) tabBtn.Attributes["data-disabled"] = "true";
            MobileParts.TouchTarget(tabBtn);
            tabButtons.Add(tabBtn);
        }

        _glider.Update(activeIndex, items.Count);

        var trackChildren = new NodeList();
        if (_glider.BuildHorizontalStyle(4) is { } gliderStyle)
        {
            var pill = new Span
            {
                Key = "__arc-mobile-tabbar-glider",
                Class = "arc-mobile-glider pointer-events-none absolute top-1 bottom-1 z-0 rounded-[14px] bg-accent-subtle/60",
                Style = gliderStyle,
            };
            pill.Attributes["data-slot"] = "arc-mobile-tabbar-glider";
            pill.Attributes["aria-hidden"] = "true";
            trackChildren.Add(pill);
        }

        for (int i = 0; i < tabButtons.Count; i++)
        {
            trackChildren.Add(tabButtons[i]);
        }

        var track = new Div
        {
            Class = "relative flex w-full items-center p-1",
            Children = trackChildren,
        };
        track.Attributes["role"] = "tablist";
        track.Attributes["data-active-id"] = activeId;
        track.Attributes["data-active-index"] = activeIndex.ToString(CultureInfo.InvariantCulture);

        return MobileParts.Style(
            track,
            "arc-mobile-tabbar",
            "w-full border-t border-border-subtle bg-surface/95 text-foreground",
            Class,
            Rest);
    }
}
