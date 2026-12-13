using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Ribbon;

/// <summary>
/// Office-style adaptive Ribbon component: optional <see cref="QuickAccessToolBar"/> (above or below),
/// optional Application/File button, tab strip with contextual tab groups and gliding active indicator,
/// progressive collapse layout engine (<see cref="RibbonResponsiveLayout"/>), minimize/expand toggle
/// (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.
/// </summary>
public sealed partial class Ribbon : Component
{
    private readonly ControllableState<int> _selectedIndex = new();
    private readonly ControllableState<bool> _isMinimized = new();
    private readonly ControllableState<RibbonQuickAccessPlacement> _qaPlacement = new();
    private readonly State<IReadOnlyList<string>?> _localPinnedIds = new((IReadOnlyList<string>?)null);
    private readonly State<bool> _minimizedFlyoutOpen = new(false);
    private readonly State<bool> _appMenuOpen = new(false);
    private readonly State<double> _measuredWidth = new(double.PositiveInfinity);
    private readonly State<(float Left, float Width, bool Ready)> _indicator = new((0f, 0f, false));
    private readonly State<int> _tabDirection = new(0);
    private readonly Ref<Element> _indicatorRef = new();
    private float _appliedIndicatorLeft;
    private float _appliedIndicatorWidth;
    private float _lastStripWidth = float.NaN;
    private float _lastTabRelLeft = float.NaN;
    private float _lastTabWidth = float.NaN;
    private string? _lastMeasuredTabKey;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _tabStripRef = new();
    private readonly Ref<Element> _contentHostRef = new();
    private Dictionary<string, Ref<Element>>? _tabHeaderRefs;

    private string? _lastClickedTabId;
    private TimeSpan _lastClickTime;
    private bool _hasLastClickTime;
    private bool _suppressNextDoubleTap;

    /// <summary>Ordered tabs displayed in the ribbon.</summary>
    public IReadOnlyList<RibbonTab> Tabs { get; set; } = Array.Empty<RibbonTab>();

    /// <summary>Controlled selected tab index.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Initial uncontrolled selected tab index (default <c>0</c>).</summary>
    public int DefaultSelectedIndex { get; set; }

    /// <summary>Optional controlled selected tab identifier (takes precedence over <see cref="SelectedIndex"/> when set).</summary>
    public string? SelectedTabId { get; set; }

    /// <summary>Invoked whenever the selected tab changes.</summary>
    public Action<RibbonSelectionChangedEventArgs>? OnSelectionChanged { get; set; }

    /// <summary>Invoked whenever the selected tab index changes.</summary>
    public Action<int>? OnSelectedIndexChange { get; set; }

    /// <summary>Invoked whenever any command across the ribbon, a collapsed group popup, or the Quick Access Toolbar runs.</summary>
    public Action<RibbonItemInvokedEventArgs>? OnItemInvoked { get; set; }

    /// <summary>Controlled minimized (collapsed to tab row) state.</summary>
    public bool? IsMinimized { get; set; }

    /// <summary>Initial uncontrolled minimized state (default <c>false</c>).</summary>
    public bool DefaultIsMinimized { get; set; }

    /// <summary>Invoked whenever <see cref="IsMinimized"/> changes.</summary>
    public Action<bool>? OnIsMinimizedChange { get; set; }

    /// <summary>Shows the integrated <see cref="QuickAccessToolBar"/> (default <c>true</c>).</summary>
    public bool ShowQuickAccessToolBar { get; set; } = true;

    /// <summary>Controlled placement of the <see cref="QuickAccessToolBar"/>.</summary>
    public RibbonQuickAccessPlacement? QuickAccessPlacement { get; set; }

    /// <summary>Initial uncontrolled placement of the <see cref="QuickAccessToolBar"/> (default <see cref="RibbonQuickAccessPlacement.Above"/>).</summary>
    public RibbonQuickAccessPlacement DefaultQuickAccessPlacement { get; set; } = RibbonQuickAccessPlacement.Above;

    /// <summary>Invoked when the user switches the Quick Access Toolbar between Above and Below the ribbon.</summary>
    public Action<RibbonQuickAccessPlacement>? OnQuickAccessPlacementChange { get; set; }

    /// <summary>Controlled list of command IDs pinned to the Quick Access Toolbar.</summary>
    public IReadOnlyList<string>? PinnedCommandIds { get; set; }

    /// <summary>Initial uncontrolled pinned command IDs.</summary>
    public IReadOnlyList<string>? DefaultPinnedCommandIds { get; set; }

    /// <summary>Invoked whenever commands are pinned or unpinned on the Quick Access Toolbar.</summary>
    public Action<IReadOnlyList<string>>? OnPinnedCommandIdsChange { get; set; }

    /// <summary>Optional always-visible commands rendered at the start of the Quick Access Toolbar.</summary>
    public IReadOnlyList<RibbonCommandItem>? QuickAccessStaticItems { get; set; }

    /// <summary>Optional label for the Application / File button at the start of the tab row (e.g. <c>"File"</c>).</summary>
    public string? ApplicationButtonLabel { get; set; }

    /// <summary>Optional icon displayed inside the Application / File button.</summary>
    public SvgDocument? ApplicationButtonIcon { get; set; }

    /// <summary>Click handler invoked when the Application / File button is pressed.</summary>
    public Action? OnApplicationButtonClick { get; set; }

    /// <summary>Optional menu items opened in a dropdown when clicking the Application / File button.</summary>
    public IReadOnlyList<RibbonMenuItem>? ApplicationMenuItems { get; set; }

    /// <summary>Callback invoked when an entry in <see cref="ApplicationMenuItems"/> is selected.</summary>
    public Action<RibbonMenuItem>? OnApplicationMenuSelect { get; set; }

    /// <summary>Optional custom content placed at the start of the tab row (after the Application button).</summary>
    public Node? LeftContent { get; set; }

    /// <summary>Optional custom content placed at the trailing end of the tab row (before the minimize toggle).</summary>
    public Node? RightContent { get; set; }

    /// <summary>
    /// Optional explicit available width (in logical px) for the progressive collapse layout solver.
    /// When <c>null</c>, the ribbon measures its own mounted width via <see cref="Ref{Element}"/>.
    /// </summary>
    public double? AvailableWidth { get; set; }

    /// <summary>Spacing between adjacent groups in logical pixels (default <c>8</c>).</summary>
    public double GroupSpacing { get; set; } = RibbonLayoutMetrics.DefaultGroupSpacing;

    /// <summary>Optional custom layout metrics passed to <see cref="RibbonResponsiveLayout"/>.</summary>
    public RibbonLayoutMetrics? LayoutMetrics { get; set; }

    /// <summary>Shows Office-style <see cref="RibbonCommandItem.KeyTip"/> badges on commands when <c>true</c>.</summary>
    public bool ShowKeyTips { get; set; }

    /// <summary>Additional Tailwind classes merged onto the ribbon root.</summary>
    public string? Class { get; set; }

    /// <summary>Extra attributes forwarded to the ribbon root.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _tabHeaderRefs?.Clear();
        _tabHeaderRefs = null;
    }

    private Ref<Element> GetTabHeaderRef(string tabKey)
    {
        _tabHeaderRefs ??= new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        if (!_tabHeaderRefs.TryGetValue(tabKey, out var r))
        {
            r = new Ref<Element>();
            _tabHeaderRefs[tabKey] = r;
        }
        return r;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tabs = Tabs ?? Array.Empty<RibbonTab>();
        int resolvedIndex = ResolveSelectedIndex(tabs);
        RibbonTab? activeTab = resolvedIndex >= 0 && resolvedIndex < tabs.Count ? tabs[resolvedIndex] : null;
        string activeTabKey = activeTab is not null ? TabKeyOf(activeTab, resolvedIndex) : "";

        bool minimized = _isMinimized.Sync(IsMinimized, DefaultIsMinimized, OnIsMinimizedChange);
        bool flyoutOpen = minimized && _minimizedFlyoutOpen.Value && activeTab is not null;
        var qaPlacement = _qaPlacement.Sync(QuickAccessPlacement, DefaultQuickAccessPlacement, OnQuickAccessPlacementChange);
        IReadOnlyList<string> pinnedIds = ResolvePinnedIds();
        var catalog = CollectCommandCatalog(tabs);

        double effectiveWidth = AvailableWidth is { } explicitW && !double.IsNaN(explicitW)
            ? Math.Max(0.0, explicitW)
            : _measuredWidth.Value;

        RibbonResponsiveLayoutResult? activeLayout = activeTab is not null
            ? RibbonResponsiveLayout.Solve(activeTab.Groups, effectiveWidth, GroupSpacing, LayoutMetrics)
            : null;

        // Track width and gliding tab indicator via mounted Element refs after layout
        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;

                if (AvailableWidth is null && _rootRef.Current is { IsAttached: true } rootEl)
                {
                    var rect = rootEl.BoundingRect;
                    if (rect.IsFinite && rect.Width > 0f)
                    {
                        double contentW = Math.Max(0.0, rect.Width - 16.0);
                        double prevW = _measuredWidth.Peek();
                        if (double.IsInfinity(prevW) || Math.Abs(prevW - contentW) > 1.0)
                        {
                            _measuredWidth.Value = contentW;
                        }
                    }
                }

                if (_tabStripRef.Current is not { IsAttached: true } stripEl)
                {
                    return;
                }

                bool showIndicator = !string.IsNullOrEmpty(activeTabKey) && (!minimized || flyoutOpen);
                if (!showIndicator || _tabHeaderRefs is null
                    || !_tabHeaderRefs.TryGetValue(activeTabKey, out var tabRef)
                    || tabRef.Current is not { IsAttached: true } tabEl)
                {
                    if (_indicator.Peek().Ready)
                    {
                        _indicator.Value = (0f, 0f, false);
                    }
                    return;
                }

                var stripRect = stripEl.BoundingRect;
                var tabRect = tabEl.BoundingRect;
                if (!stripRect.IsFinite || !tabRect.IsFinite || tabRect.Width <= 0f)
                {
                    return;
                }

                float relLeft = tabRect.Left - stripRect.Left;
                if (string.Equals(_lastMeasuredTabKey, activeTabKey, StringComparison.Ordinal)
                    && _indicator.Peek().Ready
                    && Math.Abs(_lastStripWidth - stripRect.Width) <= 0.25f
                    && Math.Abs(_lastTabRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastTabWidth - tabRect.Width) <= 0.25f)
                {
                    return;
                }
                _lastMeasuredTabKey = activeTabKey;
                _lastStripWidth = stripRect.Width;
                _lastTabRelLeft = relLeft;
                _lastTabWidth = tabRect.Width;

                float borderLeft = stripEl.ComputedStyle is { } cs
                    && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? cs.BorderLeftWidth
                    : 0f;
                float inset = 8f;
                float left = relLeft - borderLeft + inset;
                float width = Math.Max(0f, tabRect.Width - inset * 2f);
                _appliedIndicatorLeft = left;
                _appliedIndicatorWidth = width;
                var prev = _indicator.Peek();
                if (prev.Ready && _indicatorRef.Current is { IsAttached: true } indEl)
                {
                    indEl.SetStyleOverrides([
                        new("transform", FormattableString.Invariant($"translateX({left:0.##}px)")),
                        new("width", FormattableString.Invariant($"{width:0.##}px")),
                    ]);
                    return;
                }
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
        }, activeTabKey, minimized, flyoutOpen, tabs.Count, AvailableWidth);

        var rootChildren = new NodeList(4);

        // 1. Optional QuickAccessToolBar ABOVE
        if (ShowQuickAccessToolBar && qaPlacement == RibbonQuickAccessPlacement.Above)
        {
            rootChildren.Add(BuildQuickAccessRow(catalog, pinnedIds, qaPlacement, isBelow: false));
        }

        // 2. Tab Row (Application/File button + LeftContent + Tabs with contextual banners + RightContent + Minimize toggle)
        var tabRow = BuildTabRow(tabs, resolvedIndex, activeTab, minimized, flyoutOpen);

        if (minimized)
        {
            // Wrap tab row as anchor for minimized flyout popup
            var flyoutAttrs = ArcRibbonParts.AttributesFor(
                "arc-ribbon-minimized-flyout",
                "z-50 w-full min-w-[320px] rounded-b-panel border border-border bg-surface-raised px-2 py-1.5 shadow-floating outline-none arc-ribbon-flyout",
                null,
                null);
            flyoutAttrs["data-state"] = flyoutOpen ? "open" : "closed";

            string? flyoutWidthStyle = _rootRef.Current is { IsAttached: true } re && re.BoundingRect.Width > 0f
                ? FormattableString.Invariant($"width: {re.BoundingRect.Width:0.##}px;")
                : AvailableWidth is { } aw && aw > 0
                    ? FormattableString.Invariant($"width: {aw:0.##}px;")
                    : null;

            rootChildren.Add(new PopoverPrimitive.Root
            {
                Key = "ribbon-minimized-popover",
                Open = flyoutOpen,
                OnOpenChange = next =>
                {
                    _minimizedFlyoutOpen.Value = next;
                    if (!next)
                    {
                        FocusTabHeader(activeTabKey);
                    }
                },
                Children =
                [
                    new PopoverPrimitive.Anchor
                    {
                        AsChild = true,
                        Children = [tabRow],
                    },
                    new PopoverPrimitive.Portal
                    {
                        Children =
                        [
                            new PopoverPrimitive.Content
                            {
                                Side = Side.Bottom,
                                Align = PopperAlign.Start,
                                SideOffset = 2f,
                                CollisionPadding = 8f,
                                Attributes = flyoutAttrs,
                                Children =
                                [
                                    new Div
                                    {
                                        Style = flyoutWidthStyle,
                                        OnKeyDown = e =>
                                        {
                                            if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                                            {
                                                e.PreventDefault();
                                                _minimizedFlyoutOpen.Value = false;
                                                FocusTabHeader(activeTabKey);
                                            }
                                        },
                                        Children =
                                        [
                                            activeTab is not null && activeLayout is not null
                                                ? BuildGroupsSurface(activeTab, activeLayout, pinnedIds, isMinimizedFlyout: true)
                                                : new Div { Class = "h-[96px]" },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            });
        }
        else
        {
            rootChildren.Add(tabRow);

            // 3. Expanded command surface
            var contentArea = new Div
            {
                Ref = _contentHostRef,
                Role = Role.TabPanel,
                Class = "relative flex min-h-[100px] w-full items-stretch overflow-x-auto border-t border-border-subtle bg-surface px-2 py-1",
                Children =
                [
                    activeTab is not null && activeLayout is not null
                        ? BuildGroupsSurface(activeTab, activeLayout, pinnedIds, isMinimizedFlyout: false)
                        : new Div { Class = "h-[96px]" },
                ],
            };
            contentArea.Attributes["data-slot"] = "arc-ribbon-content";
            if (activeTab is not null)
            {
                contentArea.Attributes["data-active-tab"] = activeTab.Id;
                contentArea.Attributes["aria-label"] = activeTab.Header;
            }
            rootChildren.Add(contentArea);
        }

        // 4. Optional QuickAccessToolBar BELOW
        if (ShowQuickAccessToolBar && qaPlacement == RibbonQuickAccessPlacement.Below)
        {
            rootChildren.Add(BuildQuickAccessRow(catalog, pinnedIds, qaPlacement, isBelow: true));
        }

        var root = ArcRibbonParts.Style(
            new Div
            {
                Ref = _rootRef,
                Role = Role.Region,
                OnKeyDown = e => HandleRootKeyDown(e, tabs, resolvedIndex, minimized, flyoutOpen, activeTabKey),
                Children = rootChildren,
            },
            "arc-ribbon",
            "relative flex w-full flex-col rounded-panel border border-border bg-surface text-foreground shadow-resting select-none",
            Class,
            Rest);

        root.Attributes["aria-label"] = "Ribbon";
        root.Attributes["data-minimized"] = minimized ? "true" : "false";
        root.Attributes["data-state"] = flyoutOpen ? "open" : (minimized ? "minimized" : "expanded");
        root.Attributes["data-qat-placement"] = qaPlacement == RibbonQuickAccessPlacement.Below ? "below" : "above";
        if (activeTab is not null)
        {
            root.Attributes["data-selected-tab"] = activeTab.Id;
        }

        return root;
    }

    private Node BuildQuickAccessRow(
        IReadOnlyList<RibbonCommandItem> catalog,
        IReadOnlyList<string> pinnedIds,
        RibbonQuickAccessPlacement placement,
        bool isBelow)
    {
        var bar = new QuickAccessToolBar
        {
            Key = isBelow ? "ribbon-qat-below" : "ribbon-qat-above",
            PinnedCommandIds = pinnedIds,
            AvailableCommands = catalog,
            StaticItems = QuickAccessStaticItems ?? Array.Empty<RibbonCommandItem>(),
            Placement = placement,
            OnPinnedCommandIdsChange = UpdatePinnedIds,
            OnPlacementChange = next => _qaPlacement.Set(next),
            OnItemInvoked = args => OnItemInvoked?.Invoke(args),
        };

        var row = new Div
        {
            Class = isBelow
                ? "flex w-full items-center border-t border-border-subtle bg-surface-muted/40 px-1.5 py-0.5 rounded-b-panel"
                : "flex w-full items-center border-b border-border-subtle bg-surface-muted/40 px-1.5 py-0.5 rounded-t-panel",
            Children = [bar],
        };
        row.Attributes["data-slot"] = isBelow ? "arc-ribbon-qat-below" : "arc-ribbon-qat-above";
        return row;
    }

    private Node BuildTabRow(
        IReadOnlyList<RibbonTab> tabs,
        int selectedIndex,
        RibbonTab? activeTab,
        bool minimized,
        bool flyoutOpen)
    {
        bool hasAnyContextual = false;
        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i].IsVisible && tabs[i].IsContextual)
            {
                hasAnyContextual = true;
                break;
            }
        }

        var tabStripChildren = new NodeList(tabs.Count + 2);

        // Group consecutive visible contextual tabs under shared contextual group header banners
        int idx = 0;
        while (idx < tabs.Count)
        {
            var tab = tabs[idx];
            if (!tab.IsVisible)
            {
                idx++;
                continue;
            }

            if (tab.IsContextual)
            {
                string ctxName = tab.ContextualGroup!;
                string? ctxAccent = tab.ContextualAccent;
                var groupButtons = new NodeList();

                while (idx < tabs.Count
                    && tabs[idx].IsVisible
                    && tabs[idx].IsContextual
                    && string.Equals(tabs[idx].ContextualGroup, ctxName, StringComparison.Ordinal))
                {
                    groupButtons.Add(BuildTabButton(tabs, idx, tabs[idx], idx == selectedIndex, minimized, flyoutOpen));
                    idx++;
                }

                string accentColor = string.IsNullOrWhiteSpace(ctxAccent) ? "var(--arc-accent)" : ctxAccent!;
                var banner = new Div
                {
                    Class = "flex h-[16px] items-center justify-center rounded-t-[4px] px-2 text-[10px] font-semibold tracking-wide text-accent-foreground",
                    Style = "background-color: " + accentColor + ";",
                    Children = [new UIText(ctxName) { Class = "truncate leading-none" }],
                };
                banner.Attributes["data-slot"] = "arc-ribbon-contextual-banner";

                var ctxContainer = new Div
                {
                    Key = "ctx-" + ctxName,
                    Class = "inline-flex flex-col items-stretch rounded-t-[5px] border-x border-t border-border-subtle/70 bg-surface-muted/40",
                    Style = "border-top-color: " + accentColor + ";",
                    Children =
                    [
                        banner,
                        new Div { Class = "inline-flex items-center gap-0.5 px-0.5", Children = groupButtons },
                    ],
                };
                ctxContainer.Attributes["data-slot"] = "arc-ribbon-contextual-group";
                ctxContainer.Attributes["data-contextual-group"] = ctxName;
                tabStripChildren.Add(ctxContainer);
            }
            else
            {
                var btn = BuildTabButton(tabs, idx, tab, idx == selectedIndex, minimized, flyoutOpen);
                if (hasAnyContextual)
                {
                    tabStripChildren.Add(new Div
                    {
                        Key = "wrap-" + TabKeyOf(tab, idx),
                        Class = "inline-flex flex-col justify-end self-end",
                        Children = [btn],
                    });
                }
                else
                {
                    tabStripChildren.Add(btn);
                }
                idx++;
            }
        }

        // Gliding active tab underline indicator
        var indicator = _indicator.Value;
        if (indicator.Ready && activeTab is not null && (!minimized || flyoutOpen))
        {
            float indLeft = _appliedIndicatorWidth > 0f ? _appliedIndicatorLeft : indicator.Left;
            float indWidth = _appliedIndicatorWidth > 0f ? _appliedIndicatorWidth : indicator.Width;
            string indicatorStyle = string.Concat(
                "transform: translateX(",
                indLeft.ToString("0.##", CultureInfo.InvariantCulture),
                "px); width: ",
                indWidth.ToString("0.##", CultureInfo.InvariantCulture),
                "px;",
                !string.IsNullOrWhiteSpace(activeTab.ContextualAccent)
                    ? " background-color: " + activeTab.ContextualAccent + ";"
                    : "");

            var indicatorEl = new Span
            {
                Key = "__arc-ribbon-indicator",
                Ref = _indicatorRef,
                Class = "pointer-events-none absolute bottom-0 left-0 z-10 h-[2px] rounded-pill bg-accent arc-ribbon-indicator",
                Style = indicatorStyle,
            };
            indicatorEl.Attributes["aria-hidden"] = "true";
            indicatorEl.Attributes["data-slot"] = "arc-ribbon-indicator";
            tabStripChildren.Add(indicatorEl);
        }

        var tabStrip = new Div
        {
            Ref = _tabStripRef,
            Role = Role.TabList,
            Class = "relative inline-flex flex-1 min-w-0 items-end gap-0.5 overflow-x-auto",
            Children = tabStripChildren,
        };
        tabStrip.Attributes["aria-label"] = "Ribbon Tabs";
        tabStrip.Attributes["aria-orientation"] = "horizontal";
        tabStrip.Attributes["data-slot"] = "arc-ribbon-tab-strip";

        var rowChildren = new NodeList(5);

        if (!string.IsNullOrWhiteSpace(ApplicationButtonLabel)
            || ApplicationMenuItems is { Count: > 0 }
            || OnApplicationButtonClick is not null)
        {
            rowChildren.Add(BuildApplicationButton());
        }

        if (LeftContent is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "inline-flex shrink-0 items-center self-end pb-1",
                Children = [LeftContent],
            });
        }

        rowChildren.Add(tabStrip);

        if (RightContent is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "inline-flex shrink-0 items-center self-end pb-1",
                Children = [RightContent],
            });
        }

        rowChildren.Add(BuildMinimizeToggleButton(minimized));

        var tabRow = new Div
        {
            Class = "flex w-full items-end gap-1.5 bg-surface px-2 pt-1",
            Children = rowChildren,
        };
        tabRow.Attributes["data-slot"] = "arc-ribbon-tab-row";
        return tabRow;
    }

    private Node BuildApplicationButton()
    {
        string label = string.IsNullOrWhiteSpace(ApplicationButtonLabel) ? "File" : ApplicationButtonLabel!;
        var items = ApplicationMenuItems;
        bool hasMenu = items is { Count: > 0 };
        bool open = _appMenuOpen.Value && hasMenu;

        var btnChildren = new NodeList(2);
        if (ApplicationButtonIcon is not null)
        {
            btnChildren.Add(ArcRibbonParts.Glyph(ApplicationButtonIcon, "size-3.5 shrink-0 pointer-events-none"));
        }
        btnChildren.Add(new UIText(label) { Class = "text-xs font-semibold leading-none" });

        var appBtn = new UIButton
        {
            Class = "mb-1 inline-flex h-[26px] shrink-0 items-center gap-1.5 rounded-control border-0 bg-accent px-3 text-accent-foreground hover:bg-accent-strong transition-colors outline-none select-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                if (e.DefaultPrevented) return;
                OnApplicationButtonClick?.Invoke();
            },
            Children = btnChildren,
        };
        appBtn.Attributes["type"] = "button";
        appBtn.Attributes["data-slot"] = "arc-ribbon-app-button";

        if (!hasMenu)
        {
            return appBtn;
        }

        appBtn.Attributes["aria-haspopup"] = "menu";
        appBtn.Attributes["aria-expanded"] = open ? "true" : "false";

        var itemNodes = ArcRibbonParts.BuildMenuItemNodes(
            items!,
            selected =>
            {
                _appMenuOpen.Value = false;
                OnApplicationMenuSelect?.Invoke(selected);
                OnItemInvoked?.Invoke(new RibbonItemInvokedEventArgs(
                    itemId: selected.Id,
                    label: selected.Label,
                    menuItem: selected,
                    source: "application-menu"));
            });

        var menuAttrs = ArcRibbonParts.AttributesFor(
            "arc-ribbon-app-menu",
            ArcRibbonParts.MenuSurfaceClass,
            null,
            null);
        menuAttrs["role"] = "menu";

        return new PopoverPrimitive.Root
        {
            Key = "ribbon-app-menu-root",
            Open = open,
            OnOpenChange = next => _appMenuOpen.Value = next,
            Children =
            [
                new PopoverPrimitive.Trigger
                {
                    AsChild = true,
                    Children = [appBtn],
                },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 4f,
                            CollisionPadding = 10f,
                            Attributes = menuAttrs,
                            Children = [new Div { Class = "flex flex-col gap-0.5", Children = itemNodes }],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildTabButton(
        IReadOnlyList<RibbonTab> tabs,
        int index,
        RibbonTab tab,
        bool isSelected,
        bool minimized,
        bool flyoutOpen)
    {
        string tabKey = TabKeyOf(tab, index);
        var headerRef = GetTabHeaderRef(tabKey);
        bool visuallyActive = isSelected && (!minimized || flyoutOpen);

        var tabBtn = new UIButton
        {
            Key = tabKey,
            Ref = headerRef,
            Role = Role.Tab,
            Disabled = !tab.IsEnabled,
            TabIndex = isSelected ? 0 : -1,
            Class = ArcRibbonParts.Cn(
                "relative inline-flex h-[30px] shrink-0 items-center justify-center rounded-t-control border-0 bg-transparent px-3 text-xs font-medium transition-colors outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40",
                visuallyActive
                    ? "font-semibold text-foreground"
                    : "text-secondary hover:bg-surface-muted/70 hover:text-foreground"),
            OnClick = e =>
            {
                if (!tab.CanSelect || e.DefaultPrevented) return;
                HandleTabClick(tabs, index, tab, isSelected, minimized, flyoutOpen);
            },
            OnDoubleTap = e =>
            {
                if (!tab.CanSelect || e.DefaultPrevented) return;
                if (_suppressNextDoubleTap)
                {
                    _suppressNextDoubleTap = false;
                    return;
                }
                ToggleMinimized(minimized);
            },
            OnKeyDown = e => HandleTabHeaderKeyDown(e, tabs, index, minimized),
            Children = [new UIText(tab.Header) { Class = "whitespace-nowrap leading-none" }],
        };

        tabBtn.Attributes["type"] = "button";
        tabBtn.Attributes["aria-selected"] = visuallyActive ? "true" : "false";
        tabBtn.Attributes["data-slot"] = "arc-ribbon-tab";
        tabBtn.Attributes["data-tab-id"] = tab.Id;
        tabBtn.Attributes["data-state"] = visuallyActive ? "active" : "inactive";
        if (tab.IsContextual)
        {
            tabBtn.Attributes["data-contextual"] = "true";
        }

        return tabBtn;
    }

    private Node BuildMinimizeToggleButton(bool minimized)
    {
        string label = minimized ? "Expand the Ribbon" : "Collapse the Ribbon";
        var btn = new UIButton
        {
            Class = "mb-1 inline-flex size-[26px] shrink-0 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                if (e.DefaultPrevented) return;
                ToggleMinimized(minimized);
            },
            Children =
            [
                ArcRibbonParts.Glyph(
                    minimized ? ArcIcons.ChevronDown : ArcIcons.ChevronUp,
                    "size-4 pointer-events-none"),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["data-slot"] = "arc-ribbon-minimize-button";
        btn.Attributes["data-minimized"] = minimized ? "true" : "false";

        return ArcRibbonParts.WrapTooltip(btn, label + " (Ctrl+F1)");
    }

    private Node BuildGroupsSurface(
        RibbonTab tab,
        RibbonResponsiveLayoutResult layout,
        IReadOnlyList<string> pinnedIds,
        bool isMinimizedFlyout)
    {
        var groups = tab.Groups ?? Array.Empty<RibbonGroup>();
        var groupNodes = new NodeList(groups.Count);

        for (int i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            var assignedVariant = i < layout.Assignments.Count
                ? layout.Assignments[i].Variant
                : RibbonGroupVariant.Large;
            bool isLast = i == groups.Count - 1;

            groupNodes.Add(new RibbonGroup
            {
                Key = string.IsNullOrEmpty(g.Id) ? "grp-" + i.ToString(CultureInfo.InvariantCulture) : g.Id,
                Id = g.Id,
                Header = g.Header,
                Icon = g.Icon,
                CollapsePriority = g.CollapsePriority,
                CanCollapse = g.CanCollapse,
                DialogLauncherCallback = g.DialogLauncherCallback,
                Items = g.Items,
                Variant = assignedVariant,
                ShowKeyTips = ShowKeyTips,
                ShowTrailingDivider = !isLast,
                LayoutMetrics = LayoutMetrics,
                IsPinnedToQuickAccess = key => QuickAccessToolBar.IsPinned(pinnedIds, key),
                OnToggleQuickAccessPin = key =>
                {
                    var next = QuickAccessToolBar.TogglePinnedCommand(PeekPinnedIds(), key);
                    UpdatePinnedIds(next);
                },
                OnItemInvoked = args =>
                {
                    if (isMinimizedFlyout && args.Command?.Kind != RibbonCommandKind.Toggle)
                    {
                        _minimizedFlyoutOpen.Value = false;
                    }
                    OnItemInvoked?.Invoke(args);
                },
            });
        }

        int dir = _tabDirection.Value;
        string animClass = !isMinimizedFlyout && dir != 0
            ? (dir > 0 ? "arc-ribbon-tab-next" : "arc-ribbon-tab-prev")
            : "";

        var panel = new Div
        {
            Key = "panel-" + tab.Id,
            Class = ArcRibbonParts.Cn("flex min-h-[96px] items-stretch", animClass),
            Style = FormattableString.Invariant($"gap: {Math.Max(0.0, GroupSpacing):0.##}px;"),
            Children = groupNodes,
        };
        panel.Attributes["data-slot"] = "arc-ribbon-groups";
        return panel;
    }

    private void HandleTabClick(
        IReadOnlyList<RibbonTab> tabs,
        int index,
        RibbonTab tab,
        bool wasSelected,
        bool minimized,
        bool flyoutOpen)
    {
        string tabKey = TabKeyOf(tab, index);

        // Rapid double-click detection fallback (in case synthetic clicks are dispatched without DoubleTap gesture)
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastClickTime
                && string.Equals(_lastClickedTabId, tabKey, StringComparison.Ordinal)
                && (now - _lastClickTime) <= TimeSpan.FromMilliseconds(350))
            {
                _hasLastClickTime = false;
                _lastClickedTabId = null;
                _suppressNextDoubleTap = true;
                SelectTab(tabs, index);
                ToggleMinimized(minimized);
                return;
            }

            _lastClickedTabId = tabKey;
            _lastClickTime = now;
            _hasLastClickTime = true;
        }

        SelectTab(tabs, index);

        if (minimized)
        {
            _minimizedFlyoutOpen.Value = !(wasSelected && flyoutOpen);
        }
    }

    private void HandleTabHeaderKeyDown(KeyEvent e, IReadOnlyList<RibbonTab> tabs, int currentIndex, bool minimized)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None)
        {
            return;
        }

        int target = e.Key switch
        {
            "ArrowLeft" => FindNextSelectableTab(tabs, currentIndex, -1),
            "ArrowRight" => FindNextSelectableTab(tabs, currentIndex, 1),
            "Home" => FindNextSelectableTab(tabs, -1, 1),
            "End" => FindNextSelectableTab(tabs, tabs.Count, -1),
            _ => -2,
        };

        if (target != -2)
        {
            e.PreventDefault();
            if (target >= 0)
            {
                SelectTab(tabs, target);
                FocusTabHeader(TabKeyOf(tabs[target], target));
            }
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                if (minimized)
                {
                    _minimizedFlyoutOpen.Value = true;
                }
                else
                {
                    FocusFirstCommand(_contentHostRef.Current);
                }
                break;

            case "Enter":
            case " ":
                if (minimized)
                {
                    e.PreventDefault();
                    _minimizedFlyoutOpen.Value = true;
                }
                break;

            case "Escape":
                if (minimized && _minimizedFlyoutOpen.Peek())
                {
                    e.PreventDefault();
                    _minimizedFlyoutOpen.Value = false;
                }
                break;
        }
    }

    private void HandleRootKeyDown(
        KeyEvent e,
        IReadOnlyList<RibbonTab> tabs,
        int selectedIndex,
        bool minimized,
        bool flyoutOpen,
        string activeTabKey)
    {
        if (e.DefaultPrevented)
        {
            return;
        }

        // Ctrl+F1 toggles minimized ribbon
        if (string.Equals(e.Key, "F1", StringComparison.OrdinalIgnoreCase)
            && (e.Modifiers & KeyModifiers.Control) != 0)
        {
            e.PreventDefault();
            ToggleMinimized(minimized);
            return;
        }

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (flyoutOpen)
            {
                e.PreventDefault();
                _minimizedFlyoutOpen.Value = false;
            }
            FocusTabHeader(activeTabKey);
            return;
        }

        // Left/Right arrow roving between enabled commands inside the expanded command surface
        if (e.Modifiers == KeyModifiers.None
            && (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal)
                || string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
            && _contentHostRef.Current is { IsAttached: true } host
            && e.Target is { } target
            && host.IsInclusiveAncestorOf(target))
        {
            var commands = new List<Element>();
            CollectFocusableCommands(host, commands);
            int cur = commands.IndexOf(target);
            if (cur >= 0 && commands.Count > 1)
            {
                e.PreventDefault();
                int step = string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal) ? 1 : -1;
                int next = ((cur + step) % commands.Count + commands.Count) % commands.Count;
                commands[next].Focus();
            }
        }
    }

    private static void FocusFirstCommand(Element? root)
    {
        if (root is null) return;
        var commands = new List<Element>();
        CollectFocusableCommands(root, commands);
        if (commands.Count > 0)
        {
            commands[0].Focus();
        }
    }

    private static void CollectFocusableCommands(Element root, List<Element> list)
    {
        for (int i = 0; i < root.Children.Count; i++)
        {
            var child = root.Children[i];
            if (string.Equals(child.Tag, "button", StringComparison.OrdinalIgnoreCase) && !child.IsDisabled)
            {
                list.Add(child);
                continue;
            }
            CollectFocusableCommands(child, list);
        }
    }

    private void ToggleMinimized(bool currentMinimized)
    {
        bool next = !currentMinimized;
        _isMinimized.Set(next);
        if (!next)
        {
            _minimizedFlyoutOpen.Value = false;
        }
    }

    private void SelectTab(IReadOnlyList<RibbonTab> tabs, int newIndex)
    {
        if (newIndex < 0 || newIndex >= tabs.Count || !tabs[newIndex].CanSelect)
        {
            return;
        }

        int oldIndex = ResolveSelectedIndex(tabs);
        if (oldIndex == newIndex)
        {
            return;
        }

        var oldTab = oldIndex >= 0 && oldIndex < tabs.Count ? tabs[oldIndex] : null;
        var newTab = tabs[newIndex];

        _tabDirection.Value = oldIndex < 0 ? 0 : Math.Sign(newIndex - oldIndex);
        _selectedIndex.Set(newIndex);
        OnSelectionChanged?.Invoke(new RibbonSelectionChangedEventArgs(oldIndex, newIndex, oldTab, newTab));
    }

    private int ResolveSelectedIndex(IReadOnlyList<RibbonTab> tabs)
    {
        if (tabs.Count == 0)
        {
            return -1;
        }

        if (!string.IsNullOrEmpty(SelectedTabId))
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                if (string.Equals(tabs[i].Id, SelectedTabId, StringComparison.Ordinal) && tabs[i].CanSelect)
                {
                    return i;
                }
            }
        }

        int candidate = _selectedIndex.Sync(SelectedIndex, DefaultSelectedIndex, OnSelectedIndexChange);
        if (candidate >= 0 && candidate < tabs.Count && tabs[candidate].CanSelect)
        {
            return candidate;
        }

        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i].CanSelect)
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindNextSelectableTab(IReadOnlyList<RibbonTab> tabs, int from, int step)
    {
        int count = tabs.Count;
        if (count == 0) return -1;

        for (int i = 1; i <= count; i++)
        {
            int index = ((from + step * i) % count + count) % count;
            if (tabs[index].CanSelect)
            {
                return index;
            }
        }
        return -1;
    }

    private void FocusTabHeader(string tabKey)
    {
        if (string.IsNullOrEmpty(tabKey) || _tabHeaderRefs is null)
        {
            return;
        }
        if (_tabHeaderRefs.TryGetValue(tabKey, out var r))
        {
            r.Current?.Focus();
        }
    }

    private IReadOnlyList<string> ResolvePinnedIds()
    {
        if (PinnedCommandIds is not null)
        {
            return PinnedCommandIds;
        }
        return _localPinnedIds.Value ?? DefaultPinnedCommandIds ?? Array.Empty<string>();
    }

    private IReadOnlyList<string> PeekPinnedIds()
    {
        if (PinnedCommandIds is not null)
        {
            return PinnedCommandIds;
        }
        return _localPinnedIds.Peek() ?? DefaultPinnedCommandIds ?? Array.Empty<string>();
    }

    private void UpdatePinnedIds(IReadOnlyList<string> next)
    {
        if (PinnedCommandIds is null)
        {
            _localPinnedIds.Value = next;
        }
        OnPinnedCommandIdsChange?.Invoke(next);
    }

    private static List<RibbonCommandItem> CollectCommandCatalog(IReadOnlyList<RibbonTab> tabs)
    {
        var list = new List<RibbonCommandItem>();
        for (int t = 0; t < tabs.Count; t++)
        {
            var groups = tabs[t].Groups;
            if (groups is null) continue;
            for (int g = 0; g < groups.Count; g++)
            {
                var items = groups[g].Items;
                if (items is null) continue;
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item.Kind != RibbonCommandKind.Separator && item.CanPinToQuickAccess)
                    {
                        list.Add(item);
                    }
                }
            }
        }
        return list;
    }

    private static string TabKeyOf(RibbonTab tab, int index)
        => string.IsNullOrEmpty(tab.Id)
            ? "tab-" + index.ToString(CultureInfo.InvariantCulture)
            : tab.Id;
}
