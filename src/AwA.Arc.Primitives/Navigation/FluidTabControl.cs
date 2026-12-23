using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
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
/// Fluid tab strip and panel host with a true gliding active indicator capsule/underline
/// (zero post-mount VDOM rebuilds on glide updates), blur-swapped tab content, and full keyboard
/// arrow/Home/End navigation.
/// </summary>
public sealed partial class FluidTabControl : Component
{
    private ControllableState<string> _activeId => field ??= new(StringComparer.Ordinal);
    private Ref<Element> _listRef => field ??= new();
    private Ref<Element> _indicatorRef => field ??= new();
    private State<(float Left, float Width, bool Ready)> _indicator => field ??= new((0f, 0f, false));
    private Dictionary<string, Ref<Element>>? _tabRefs;
    private float _lastListWidth = float.NaN;
    private float _lastTabRelLeft = float.NaN;
    private float _lastTabWidth = float.NaN;
    private string? _lastMeasuredId;
    private float _appliedLeft;
    private float _appliedWidth;
    private int _prevActiveIndex = -1;
    private int _buildCount;

    internal int BuildCount => _buildCount;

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

    protected override void OnUnmount()
    {
        _tabRefs?.Clear();
        _tabRefs = null;
    }

    private Ref<Element> GetTabRef(string id)
    {
        _tabRefs ??= new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        if (!_tabRefs.TryGetValue(id, out var tabRef))
        {
            tabRef = new Ref<Element>();
            _tabRefs[id] = tabRef;
        }
        return tabRef;
    }

    protected override Node Build()
    {
        _buildCount++;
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

        int direction = _prevActiveIndex >= 0 && activeIdx >= 0 && activeIdx != _prevActiveIndex
            ? (activeIdx > _prevActiveIndex ? 1 : -1)
            : 1;
        _prevActiveIndex = activeIdx;

        bool isPill = Variant == FluidTabVariant.Pill;
        var indicator = _indicator.Value;
        bool indicatorReady = indicator.Ready;
        var itemsHash = new HashCode();
        itemsHash.Add(items.Count);

        var tabButtons = new NodeList(items.Count + 1);

        if (indicatorReady && activeIdx >= 0)
        {
            float left = _appliedWidth > 0f ? _appliedLeft : indicator.Left;
            float width = _appliedWidth > 0f ? _appliedWidth : indicator.Width;
            var glidingIndicator = new Span
            {
                Key = "__arc-fluid-tab-indicator",
                Ref = _indicatorRef,
                Class = isPill
                    ? "pointer-events-none absolute top-1 bottom-1 left-0 z-0 rounded-pill border border-border bg-surface shadow-resting"
                    : "pointer-events-none absolute -bottom-px left-0 z-0 h-[2px] rounded-pill bg-accent",
                Style = string.Concat(
                    "transform: translateX(",
                    left.ToString("0.##", CultureInfo.InvariantCulture),
                    "px) translateY(0px); width: ",
                    width.ToString("0.##", CultureInfo.InvariantCulture),
                    "px;"),
            };
            glidingIndicator.Attributes["aria-hidden"] = "true";
            glidingIndicator.Attributes["data-slot"] = "arc-fluid-tab-indicator";
            tabButtons.Add(glidingIndicator);
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int idx = i;
            bool selected = i == activeIdx;
            string tabId = item.Id;
            itemsHash.Add(tabId, StringComparer.Ordinal);
            itemsHash.Add(item.Label, StringComparer.Ordinal);
            itemsHash.Add(item.Badge ?? "", StringComparer.Ordinal);

            var btnChildren = new NodeList(3);
            if (item.Icon is not null)
            {
                btnChildren.Add(ArcParts.Glyph(
                    item.Icon,
                    ArcParts.Cn("size-3.5 shrink-0 pointer-events-none transition-colors", selected ? "text-accent" : "text-muted")));
            }
            btnChildren.Add(new UIText(item.Label) { Class = "truncate" });
            if (!string.IsNullOrEmpty(item.Badge))
            {
                btnChildren.Add(new Span(item.Badge)
                {
                    Class = ArcParts.Cn(
                        "rounded-pill px-1.5 py-0.5 text-[10px] font-semibold tabular-nums transition-colors",
                        selected ? "bg-accent-subtle text-accent" : "bg-surface-muted text-muted"),
                });
            }

            string tabClass = isPill
                ? ArcParts.Cn(
                    "relative z-10 inline-flex h-8 items-center justify-center gap-1.5 rounded-pill px-3.5 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer disabled:opacity-40",
                    FullWidth ? "flex-1" : null,
                    selected
                        ? (indicatorReady ? "text-foreground" : "bg-surface text-foreground shadow-resting")
                        : "text-secondary hover:text-foreground")
                : ArcParts.Cn(
                    "relative z-10 inline-flex h-9 items-center justify-center gap-1.5 border-b-2 -mb-px px-3.5 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer disabled:opacity-40",
                    FullWidth ? "flex-1" : null,
                    selected
                        ? (indicatorReady ? "border-transparent text-foreground" : "border-accent text-foreground")
                        : "border-transparent text-secondary hover:text-foreground");

            var btn = new UIButton
            {
                Key = item.Id,
                Ref = GetTabRef(tabId),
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

        int itemsSignature = itemsHash.ToHashCode();

        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;
                if (_listRef.Current is not { IsAttached: true } listEl) return;
                if (activeId.Length == 0 || _tabRefs is null || !_tabRefs.TryGetValue(activeId, out var activeRef) || activeRef.Current is not { IsAttached: true } tabEl)
                {
                    if (_indicator.Peek().Ready) _indicator.Value = (0f, 0f, false);
                    return;
                }

                var listRect = listEl.BoundingRect;
                var tabRect = tabEl.BoundingRect;
                if (!listRect.IsFinite || !tabRect.IsFinite || tabRect.Width <= 0f) return;

                float relLeft = tabRect.Left - listRect.Left;
                if (string.Equals(_lastMeasuredId, activeId, StringComparison.Ordinal)
                    && _indicator.Peek().Ready
                    && Math.Abs(_lastListWidth - listRect.Width) <= 0.25f
                    && Math.Abs(_lastTabRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastTabWidth - tabRect.Width) <= 0.25f)
                {
                    return;
                }
                _lastMeasuredId = activeId;
                _lastListWidth = listRect.Width;
                _lastTabRelLeft = relLeft;
                _lastTabWidth = tabRect.Width;

                float borderLeft = listEl.ComputedStyle is { } cs
                    && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? cs.BorderLeftWidth
                    : 0f;
                float left = relLeft - borderLeft;
                float width = tabRect.Width;
                _appliedLeft = left;
                _appliedWidth = width;

                // Zero-rebuild imperative glide once the indicator span is mounted!
                if (_indicator.Peek().Ready && _indicatorRef.Current is { IsAttached: true } indEl)
                {
                    indEl.SetStyleOverrides([
                        new("transform", FormattableString.Invariant($"translateX({left:0.##}px) translateY(0px)")),
                        new("width", FormattableString.Invariant($"{width:0.##}px")),
                    ]);
                    return;
                }

                var prev = _indicator.Peek();
                if (!prev.Ready || Math.Abs(prev.Left - left) > 0.5f || Math.Abs(prev.Width - width) > 0.5f)
                {
                    _indicator.Value = (left, width, true);
                }
            }

            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => Measure();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(Measure);
                Measure();
                return () => root.LayoutCompleted -= onLayout;
            }

            Measure();
            return null;
        }, activeId, Variant, FullWidth, itemsSignature);

        var tabList = new Div
        {
            Ref = _listRef,
            Role = Role.TabList,
            Class = isPill
                ? ArcParts.Cn("relative isolate inline-flex items-center gap-1 rounded-pill border border-border bg-surface-muted p-1", FullWidth ? "w-full" : "w-fit")
                : "relative isolate flex w-full items-center gap-1 border-b border-border",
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
            panel.Attributes["data-direction"] = direction < 0 ? "prev" : "next";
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
            string targetId = items[next].Id;
            _activeId.Set(targetId);
            if (_tabRefs is not null && _tabRefs.TryGetValue(targetId, out var tabRef))
            {
                tabRef.Current?.Focus();
            }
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
