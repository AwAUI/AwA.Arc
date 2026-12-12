using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Visual style variant for <see cref="FluidTabControl"/>.</summary>
public enum FluidTabVariant
{
    Pill,
    Underline,
}

/// <summary>Single tab item inside <see cref="FluidTabControl"/>.</summary>
public sealed record FluidTabItem(
    string Id,
    string Label,
    Node? Content = null,
    SvgDocument? Icon = null,
    string? Badge = null,
    bool Disabled = false);

/// <summary>
/// Fluid tab strip and panel host with a gliding active indicator capsule, blur-swapped tab content,
/// and full keyboard arrow/Home/End navigation.
/// </summary>
public sealed partial class FluidTabControl : Component
{
    private readonly ControllableState<string> _activeId = new();

    /// <summary>Ordered tab items.</summary>
    public IReadOnlyList<FluidTabItem> Items { get; set; } = Array.Empty<FluidTabItem>();

    /// <summary>Controlled active tab identifier.</summary>
    public string? ActiveId { get; set; }

    /// <summary>Initial uncontrolled active tab identifier.</summary>
    public string? DefaultActiveId { get; set; }

    /// <summary>Invoked whenever the active tab changes.</summary>
    public Action<string>? ActiveIdChanged { get; set; }

    /// <summary>Visual style of the tab strip (default <see cref="FluidTabVariant.Pill"/>).</summary>
    public FluidTabVariant Variant { get; set; } = FluidTabVariant.Pill;

    /// <summary>Stretches tabs evenly across the available width when true.</summary>
    public bool FullWidth { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<FluidTabItem>();
        string fallbackId = items.Count > 0 ? items[0].Id : "";
        string activeId = _activeId.Sync(ActiveId, DefaultActiveId ?? fallbackId, ActiveIdChanged);

        int activeIdx = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Id, activeId, StringComparison.Ordinal))
            {
                activeIdx = i;
                break;
            }
        }
        if (activeIdx < 0 && items.Count > 0)
        {
            activeIdx = 0;
            activeId = items[0].Id;
        }

        bool isPill = Variant == FluidTabVariant.Pill;
        var tabButtons = new NodeList(items.Count);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int idx = i;
            bool selected = i == activeIdx;
            string tabId = item.Id;

            var btnChildren = new NodeList(3);
            if (item.Icon is not null)
            {
                btnChildren.Add(ArcParts.Glyph(
                    item.Icon,
                    ArcParts.Cn("size-3.5 shrink-0 pointer-events-none", selected ? "text-accent" : "text-muted")));
            }
            btnChildren.Add(new UIText(item.Label) { Class = "truncate" });
            if (!string.IsNullOrEmpty(item.Badge))
            {
                btnChildren.Add(new Span(item.Badge)
                {
                    Class = ArcParts.Cn(
                        "rounded-pill px-1.5 py-0.5 text-[10px] font-semibold tabular-nums",
                        selected ? "bg-accent-subtle text-accent" : "bg-surface-muted text-muted"),
                });
            }

            string tabClass = isPill
                ? ArcParts.Cn(
                    "relative z-10 inline-flex h-8 items-center justify-center gap-1.5 rounded-pill px-3.5 text-xs font-medium transition-all outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer disabled:opacity-40",
                    FullWidth ? "flex-1" : null,
                    selected ? "bg-surface text-foreground shadow-resting" : "text-secondary hover:text-foreground")
                : ArcParts.Cn(
                    "relative inline-flex h-9 items-center justify-center gap-1.5 border-b-2 px-3.5 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer disabled:opacity-40",
                    FullWidth ? "flex-1" : null,
                    selected ? "border-accent text-foreground" : "border-transparent text-secondary hover:border-border-strong hover:text-foreground");

            var btn = new UIButton
            {
                Key = item.Id,
                Role = Role.Tab,
                Disabled = item.Disabled,
                Class = tabClass,
                OnClick = _ => _activeId.Set(tabId),
                OnKeyDown = e => HandleKeyDown(e, idx, items),
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-selected"] = selected ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-fluid-tab";
            btn.Attributes["data-tab-id"] = item.Id;
            if (selected) btn.Attributes["data-state"] = "active";
            tabButtons.Add(btn);
        }

        var tabList = new Div
        {
            Role = Role.TabList,
            Class = isPill
                ? ArcParts.Cn("relative inline-flex items-center gap-1 rounded-pill border border-border bg-surface-muted p-1", FullWidth ? "w-full" : "w-fit")
                : "relative flex w-full items-center gap-1 border-b border-border",
            Children = tabButtons,
        };
        tabList.Attributes["data-slot"] = "arc-fluid-tab-list";

        var rootChildren = new NodeList(2) { tabList };

        if (activeIdx >= 0 && items[activeIdx].Content is { } activeContent)
        {
            var panel = new Div
            {
                Role = Role.TabPanel,
                Class = "mt-3 w-full rounded-panel border border-border bg-surface p-4",
                Children =
                [
                    new ArcBlurSwap
                    {
                        ContentKey = activeId,
                        Mode = ArcSwapMode.BlurSwap,
                        Content = activeContent,
                    },
                ],
            };
            panel.Attributes["data-slot"] = "arc-fluid-tab-panel";
            panel.Attributes["data-active-tab"] = activeId;
            rootChildren.Add(panel);
        }

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-fluid-tab-control",
            "flex w-full flex-col",
            Class,
            Rest);
        root.Attributes["data-active-id"] = activeId;
        root.Attributes["data-active-index"] = activeIdx.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-variant"] = Variant.ToString().ToLowerInvariant();
        return root;
    }

    private void HandleKeyDown(KeyEvent e, int currentIndex, IReadOnlyList<FluidTabItem> items)
    {
        if (items.Count <= 1) return;
        int next = currentIndex;
        switch (e.Key)
        {
            case "ArrowRight":
                next = FindNextEnabled(items, currentIndex, +1);
                break;
            case "ArrowLeft":
                next = FindNextEnabled(items, currentIndex, -1);
                break;
            case "Home":
                next = FindNextEnabled(items, items.Count - 1, +1);
                break;
            case "End":
                next = FindNextEnabled(items, 0, -1);
                break;
            default:
                return;
        }
        e.PreventDefault();
        if (next != currentIndex && next >= 0 && next < items.Count)
        {
            _activeId.Set(items[next].Id);
        }
    }

    private static int FindNextEnabled(IReadOnlyList<FluidTabItem> items, int start, int dir)
    {
        int n = items.Count;
        for (int step = 1; step <= n; step++)
        {
            int idx = ((start + dir * step) % n + n) % n;
            if (!items[idx].Disabled) return idx;
        }
        return start;
    }
}
