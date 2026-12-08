using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Blocks;
using AwA.Arc.Mobile;
using AwAUI.UI;
using MobileButton = AwA.Arc.Mobile.Button;
using MobileButtonVariant = AwA.Arc.Mobile.ButtonVariant;
using MobileCheckbox = AwA.Arc.Mobile.Checkbox;
using MobileDialog = AwA.Arc.Mobile.Dialog;
using MobileNavigationStack = AwA.Arc.Mobile.NavigationStack;
using MobileRadioCards = AwA.Arc.Mobile.RadioCards;
using MobileSwitch = AwA.Arc.Mobile.Switch;
using MobileTextArea = AwA.Arc.Mobile.TextArea;
using MobileToast = AwA.Arc.Mobile.Toast;
using MobileToastTone = AwA.Arc.Mobile.ToastTone;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterBlocksAndMobile(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. Blocks & Screens: register all 27 BlockCatalog groups (covering all 153 blocks & screens)
        foreach (var group in BlockCatalog.AllGroups)
        {
            bool isScreen = BlockCatalog.IsScreenGroup(group.Code);
            string slug = (isScreen ? "screens-" : "blocks-") + ToKebab(group.Code);
            var blocks = BlockCatalog.AllBlocks
                .Where(b => string.Equals(b.Group, group.Code, StringComparison.Ordinal))
                .ToArray();

            var capturedGroup = group;
            var capturedBlocks = blocks;
            string firstClass = blocks.Length > 0 ? blocks[0].ClassName : group.Code;

            var apiProps = blocks
                .Select(b => new ApiPropSpec(
                    b.ClassName,
                    isScreen ? "Screen" : (b.IsArcPort ? "Block (Arc port)" : "Block"),
                    $"slug: {b.Slug}",
                    b.Description))
                .ToArray();

            map[slug] = new ComponentPageSpec(
                [
                    new ComponentDemoSection(
                        $"{(isScreen ? "Full-Page Screens" : "Page Blocks")} · {group.Title} ({blocks.Length})",
                        $"Browse all {blocks.Length} real interactive {(isScreen ? "screens" : "blocks")} in BlockCatalog.{group.Code} ({group.ChineseTitle}) instantiated via BlockRegistry.",
                        _ => new BlockGroupShowcase
                        {
                            Group = capturedGroup,
                            Blocks = capturedBlocks,
                            IsScreenGroup = isScreen,
                        },
                        $"""
                        using AwA.Arc.Blocks;

                        // Direct instantiation or AOT-safe BlockRegistry lookup:
                        var block = new {firstClass}();
                        var byName = BlockRegistry.Create("{firstClass}");
                        """,
                        IsHero: true),
                ],
                apiProps);
        }

        // 2. Mobile: 6 pages covering all 36 AwA.Arc.Mobile touch controls in a phone preview frame
        map["mobile-shell"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Phone Shell & Navigation (6 controls)",
                    "Interactive NavigationStack, Page, Navbar, Toolbar, Tabbar and SideDrawer framed inside a 390px mobile preview viewport.",
                    _ => new MobileShellGalleryDemo(),
                    """
                    using AwA.Arc.Mobile;

                    var stack = new NavigationStack
                    {
                        Root = new Page
                        {
                            Title = "Home",
                            Header = new Navbar { Title = "Home", LargeTitle = true },
                            Footer = new Tabbar { DefaultActiveId = "home", Items = items },
                            Children = [new Toolbar { Center = new Text("Workspace") }],
                        },
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Page", "AwA.Arc.Mobile", "—", "Full-height mobile screen container with Header, Footer, safe areas and keyboard inset."),
                new("Navbar", "AwA.Arc.Mobile", "—", "Top navigation bar supporting large titles, back button and trailing actions."),
                new("Tabbar", "AwA.Arc.Mobile", "—", "Bottom tab navigation strip with Lucide icons, active pill and badge counts."),
                new("Toolbar", "AwA.Arc.Mobile", "—", "Compact horizontal mobile action bar with Leading, Center and Trailing slots."),
                new("NavigationStack", "AwA.Arc.Mobile", "—", "Push/pop mobile screen stack integrated with MobileBackNavigation."),
                new("SideDrawer", "AwA.Arc.Mobile", "—", "Swipe-to-close left/right slide-over navigation drawer."),
            ]);

        map["mobile-actions"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Touch Actions (2 controls)",
                    "44px minimum touch-target Button and IconButton variants with haptic feedback hooks.",
                    toasts => new MobileActionsGalleryDemo { Toasts = toasts },
                    """
                    using AwA.Arc.Mobile;

                    new AwA.Arc.Mobile.Button { Label = "Continue", Variant = AwA.Arc.Mobile.ButtonVariant.Filled };
                    new IconButton { Icon = ArcIcons.Plus, AriaLabel = "Add", Variant = IconButtonVariant.Tinted };
                    """,
                    IsHero: true),
            ],
            [
                new("Button", "AwA.Arc.Mobile", "MinTouchTarget = 44", "Touch-first mobile button in Filled, Tinted and Plain variants with haptics."),
                new("IconButton", "AwA.Arc.Mobile", "MinTouchTarget = 44", "44x44 minimum circular/rounded icon button with haptic tap response."),
            ]);

        map["mobile-text-fields"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Mobile Text Inputs (5 controls)",
                    "Touch-sized TextField, TextArea, Searchbar, 6-digit PinInput and floating TextEditMenu inside a phone frame.",
                    _ => new MobileTextFieldsGalleryDemo(),
                    """
                    using AwA.Arc.Mobile;

                    new TextField { Label = "Email", DefaultValue = "ada@arc.dev", Clearable = true };
                    new AwA.Arc.Mobile.TextArea { Label = "Notes", MaxLength = 120, ShowCount = true };
                    new Searchbar { DefaultValue = "design", ShowCancelButton = true };
                    new PinInput { Length = 6, DefaultValue = "1234" };
                    """,
                    IsHero: true),
            ],
            [
                new("TextField", "AwA.Arc.Mobile", "—", "Single-line mobile text field with clear button and helper/error copy."),
                new("TextArea", "AwA.Arc.Mobile", "—", "Multi-line mobile text editor with character counter and max-length clamp."),
                new("Searchbar", "AwA.Arc.Mobile", "—", "Rounded pill mobile search input with animated Cancel button."),
                new("PinInput", "AwA.Arc.Mobile", "Length = 6", "Segmented OTP/PIN code boxes with paste and numeric keyboard hints."),
                new("TextEditMenu", "AwA.Arc.Mobile", "—", "Floating Copy / Cut / Paste / Select All callout bar."),
            ]);

        map["mobile-selection"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Selection & Wheel Pickers (10 controls)",
                    "All 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.",
                    _ => new MobileSelectionGalleryDemo(),
                    """
                    using AwA.Arc.Mobile;

                    new AwA.Arc.Mobile.Switch { Label = "Push notifications", DefaultChecked = true };
                    new TouchSlider { Label = "Volume", DefaultValue = 60, Min = 0, Max = 100 };
                    new WheelPicker { Items = ["Small", "Medium", "Large"], DefaultSelectedIndex = 1 };
                    new DateWheelPicker { DefaultValue = new DateOnly(2026, 6, 15) };
                    """,
                    IsHero: true),
            ],
            [
                new("Checkbox", "AwA.Arc.Mobile", "—", "44px touch-target mobile checkbox with haptic confirmation."),
                new("Switch", "AwA.Arc.Mobile", "—", "iOS-style pill toggle switch with spring thumb travel."),
                new("Radio", "AwA.Arc.Mobile", "—", "Grouped mobile radio option list."),
                new("RadioCards", "AwA.Arc.Mobile", "—", "Selectable rich cards with accent borders and badge pills."),
                new("Segmented", "AwA.Arc.Mobile", "—", "Gliding pill segmented bar backed by MobileSelectionGlider."),
                new("TouchSlider", "AwA.Arc.Mobile", "—", "Thumb-friendly range slider with step snapping."),
                new("NumberStepper", "AwA.Arc.Mobile", "—", "Increment/decrement counter pill with min/max bounds."),
                new("WheelPicker", "AwA.Arc.Mobile", "—", "Scroll-wheel drum picker with inertia snapping."),
                new("DateWheelPicker", "AwA.Arc.Mobile", "—", "Three-column Year/Month/Day wheel date selector."),
                new("Picker", "AwA.Arc.Mobile", "—", "Inline trigger opening a mobile option picker sheet."),
            ]);

        map["mobile-lists"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Lists, Swipe & Paging (7 controls)",
                    "ListGroup, ListCell, ListItem, SwipeableRow, PullToRefresh, InfiniteScroll and CarouselPager inside a phone viewport.",
                    _ => new MobileListsGalleryDemo(),
                    """
                    using AwA.Arc.Mobile;

                    new ListGroup
                    {
                        Header = "Settings",
                        Children =
                        [
                            new ListCell { Title = "Wi-Fi", Value = "ArcNet", ShowChevron = true },
                            new ListItem { Title = "Notifications", Description = "Alerts and sounds", ShowChevron = true },
                        ],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("ListGroup", "AwA.Arc.Mobile", "—", "Inset grouped section container with Header and Footer captions."),
                new("ListCell", "AwA.Arc.Mobile", "—", "Key-value settings row with optional disclosure chevron."),
                new("ListItem", "AwA.Arc.Mobile", "—", "Two-line title + description list row with 44px+ hit target."),
                new("SwipeableRow", "AwA.Arc.Mobile", "—", "Row revealing leading/trailing swipe actions (Pin / Delete)."),
                new("PullToRefresh", "AwA.Arc.Mobile", "—", "Pull-down refresh wrapper with TriggerRefresh() control."),
                new("InfiniteScroll", "AwA.Arc.Mobile", "—", "Scrollable feed loader triggering OnLoadMore when reaching bottom."),
                new("CarouselPager", "AwA.Arc.Mobile", "—", "Horizontal snap-paging deck with dot indicators."),
            ]);

        map["mobile-overlays"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Overlays, Sheets & Notifications (6 controls)",
                    "Interactive phone preview showcasing BannerNotification, Toast, ActionSheet, Dialog, ModalPage and multi-detent Sheet.",
                    _ => new MobileOverlaysGalleryDemo(),
                    """
                    using AwA.Arc.Mobile;

                    new Sheet { Open = open, Title = "Filter options", Detents = [0.45, 0.85], Children = [...] };
                    new ActionSheet { Open = sheetOpen, Title = "Share document", Actions = [...] };
                    new BannerNotification { Open = true, Title = "Synced", Tone = BannerTone.Success };
                    """,
                    IsHero: true),
            ],
            [
                new("BannerNotification", "AwA.Arc.Mobile", "—", "Top-anchored swipe-dismissible status banner with optional CTA."),
                new("Toast", "AwA.Arc.Mobile", "—", "Bottom-anchored compact mobile notification pill."),
                new("ActionSheet", "AwA.Arc.Mobile", "—", "Bottom grouped action menu with separated Cancel pill."),
                new("Dialog", "AwA.Arc.Mobile", "—", "Centered mobile alert dialog with stacked/horizontal actions."),
                new("ModalPage", "AwA.Arc.Mobile", "—", "Slide-up full-height sheet page with title bar and close button."),
                new("Sheet", "AwA.Arc.Mobile", "Detents = [0.45, 0.85]", "Multi-detent draggable bottom sheet with grabber and back-nav."),
            ]);
    }

    private static string ToKebab(string pascal)
    {
        var chars = new List<char>(pascal.Length + 4);
        for (int i = 0; i < pascal.Length; i++)
        {
            char c = pascal[i];
            if (i > 0 && char.IsUpper(c)) chars.Add('-');
            chars.Add(char.ToLowerInvariant(c));
        }
        return new string(chars.ToArray());
    }
}

internal sealed partial class BlockGroupShowcase : Component
{
    private readonly State<int> _activeIndex = new(0);
    private readonly State<bool> _showAll = new(false);

    public BlockGroup Group { get; set; } = new("Analytics", "Analytics", "分析");
    public BlockInfo[] Blocks { get; set; } = [];
    public bool IsScreenGroup { get; set; }

    protected override Node Build()
    {
        if (Blocks.Length == 0)
        {
            return new UIText("No blocks found in this group.") { Class = "text-sm text-muted" };
        }

        int idx = Math.Clamp(_activeIndex.Value, 0, Blocks.Length - 1);
        bool showAll = _showAll.Value;

        var selectorPills = new NodeList();
        for (int i = 0; i < Blocks.Length; i++)
        {
            int captured = i;
            var block = Blocks[i];
            bool isSelected = !showAll && captured == idx;
            var pill = new UIButton
            {
                Class = isSelected
                    ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                    : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                OnClick = _ =>
                {
                    _showAll.Value = false;
                    _activeIndex.Value = captured;
                },
                Children = [new UIText(block.Title)],
            };
            pill.Attributes["type"] = "button";
            selectorPills.Add(pill);
        }

        if (Blocks.Length > 1)
        {
            var allBtn = new UIButton
            {
                Class = showAll
                    ? "inline-flex h-7 items-center rounded-full bg-accent px-3 text-xs font-medium text-accent-foreground transition-colors cursor-pointer outline-none"
                    : "inline-flex h-7 items-center rounded-full border border-border bg-surface-muted px-3 text-xs font-medium text-foreground hover:bg-surface transition-colors cursor-pointer outline-none",
                OnClick = _ => _showAll.Value = !_showAll.Value,
                Children = [new UIText(showAll ? "Single view" : $"Stack all ({Blocks.Length})")],
            };
            allBtn.Attributes["type"] = "button";
            selectorPills.Add(allBtn);
        }

        var previewNodes = new NodeList();
        if (showAll)
        {
            for (int i = 0; i < Blocks.Length; i++)
            {
                previewNodes.Add(BuildBlockFrame(Blocks[i], i));
            }
        }
        else
        {
            previewNodes.Add(BuildBlockFrame(Blocks[idx], idx));
        }

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children = selectorPills,
                },
                new Div
                {
                    Class = "flex w-full flex-col gap-5",
                    Children = previewNodes,
                },
            ],
        };
    }

    private Node BuildBlockFrame(BlockInfo info, int index)
    {
        var badges = new NodeList
        {
            new UIText(info.Title) { Class = "text-sm font-semibold text-foreground" },
            new Span
            {
                Class = "rounded-md bg-surface-muted px-1.5 py-0.5 font-mono text-[11px] text-secondary",
                Children = [new UIText(info.ClassName)],
            },
        };
        if (info.IsArcPort)
        {
            badges.Add(new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("Arc port")] });
        }

        var navControls = new NodeList();
        if (!_showAll.Value && Blocks.Length > 1)
        {
            var prev = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-md border border-border-subtle bg-surface px-2 text-xs text-secondary hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => _activeIndex.Value = (index - 1 + Blocks.Length) % Blocks.Length,
                Children = [new UIText("← Prev")],
            };
            prev.Attributes["type"] = "button";
            var next = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-md border border-border-subtle bg-surface px-2 text-xs text-secondary hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => _activeIndex.Value = (index + 1) % Blocks.Length,
                Children = [new UIText("Next →")],
            };
            next.Attributes["type"] = "button";
            navControls.Add(prev);
            navControls.Add(next);
        }

        Node liveBlock = BlockRegistry.Create(info.ClassName);

        return new Div
        {
            Key = $"block-frame-{info.ClassName}",
            Class = "flex w-full flex-col gap-3 rounded-[18px] border border-border-subtle bg-surface p-4 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-2 border-b border-border-subtle pb-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-1 min-w-0 flex-1",
                            Children =
                            [
                                new Div { Class = "flex flex-wrap items-center gap-2", Children = badges },
                                new UIText(info.Description) { Class = "text-xs leading-relaxed text-secondary" },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5 shrink-0", Children = navControls },
                    ],
                },
                new Div
                {
                    Class = IsScreenGroup
                        ? "w-full overflow-x-auto rounded-[14px] border border-border bg-background p-3"
                        : "w-full overflow-x-auto rounded-[14px] bg-surface-muted/50 p-4",
                    Children = [liveBlock],
                },
            ],
        };
    }
}

internal static class MobilePhoneFrame
{
    public static Node Wrap(string screenTitle, Node screenContent, int heightPx = 640)
    {
        return new Div
        {
            Class = "mx-auto flex w-[390px] max-w-full flex-col overflow-hidden rounded-[40px] border-[6px] border-foreground/85 bg-background shadow-elevated",
            Children =
            [
                // Status bar + Dynamic Island pill
                new Div
                {
                    Class = "flex h-11 shrink-0 items-center justify-between bg-surface px-6 text-[11px] font-semibold text-foreground select-none",
                    Children =
                    [
                        new UIText("9:41"),
                        new Div { Class = "h-5 w-24 rounded-full bg-foreground/90" },
                        new UIText(screenTitle) { Class = "text-[10px] font-medium text-muted" },
                    ],
                },
                // Interactive screen viewport (relative + overflow-hidden keeps mobile overlays framed inside)
                new Div
                {
                    Class = "relative flex flex-col overflow-y-auto overflow-x-hidden bg-background",
                    Style = $"height: {heightPx}px;",
                    Children = [screenContent],
                },
                // Home indicator bar
                new Div
                {
                    Class = "flex h-6 shrink-0 items-center justify-center bg-surface",
                    Children = [new Div { Class = "h-1 w-28 rounded-full bg-foreground/30" }],
                },
            ],
        };
    }
}

internal sealed partial class MobileShellGalleryDemo : Component
{
    private readonly State<bool> _drawerOpen = new(false);
    private readonly State<string> _activeTab = new("home");
    private readonly State<int> _depth = new(1);
    private MobileNavigationStack? _stack;

    protected override Node Build()
    {
        var rootPage = new Page
        {
            Title = "Workspace",
            Header = new Navbar { Title = "Workspace", LargeTitle = true },
            Footer = new Tabbar
            {
                ActiveId = _activeTab.Value,
                ActiveIdChanged = id => _activeTab.Value = id,
                Items =
                [
                    new TabbarItem("home", "Home", ArcIcons.House),
                    new TabbarItem("inbox", "Inbox", ArcIcons.Inbox, BadgeCount: 4),
                    new TabbarItem("settings", "Settings", ArcIcons.Settings),
                ],
            },
            Children =
            [
                new Toolbar
                {
                    Leading = new IconButton { Icon = ArcIcons.Menu, AriaLabel = "Menu", OnClick = _ => _drawerOpen.Value = true },
                    Center = new UIText($"Tab: {_activeTab.Value}") { Class = "text-xs font-medium text-secondary" },
                    Trailing = new IconButton { Icon = ArcIcons.Plus, AriaLabel = "Push detail", OnClick = _ => PushDetail() },
                },
                new Div
                {
                    Class = "flex flex-col gap-3 p-4",
                    Children =
                    [
                        new UIText($"NavigationStack depth: {_depth.Value}") { Class = "text-xs text-muted" },
                        new MobileButton
                        {
                            Label = "Push Detail Page →",
                            Variant = MobileButtonVariant.Filled,
                            OnClick = _ => PushDetail(),
                        },
                        new MobileButton
                        {
                            Label = "Open SideDrawer",
                            Variant = MobileButtonVariant.Tinted,
                            OnClick = _ => _drawerOpen.Value = true,
                        },
                    ],
                },
            ],
        };

        _stack ??= new MobileNavigationStack
        {
            Root = rootPage,
            OnNavigated = _ => _depth.Value = _stack?.Depth ?? 1,
        };

        var drawer = new SideDrawer
        {
            Open = _drawerOpen.Value,
            OpenChanged = v => _drawerOpen.Value = v,
            Class = "absolute inset-0 z-30 flex",
            DrawerWidth = 240,
            DrawerContent = new Div
            {
                Class = "flex flex-col gap-3 p-4",
                Children =
                [
                    new UIText("SideDrawer") { Class = "text-sm font-semibold text-foreground" },
                    new UIText("Swipe or tap scrim to dismiss.") { Class = "text-xs text-secondary" },
                    new MobileButton { Label = "Close Drawer", Variant = MobileButtonVariant.Tinted, OnClick = _ => _drawerOpen.Value = false },
                ],
            },
            Children = [_stack],
        };

        return MobilePhoneFrame.Wrap("Shell", drawer, heightPx: 540);
    }

    private void PushDetail()
    {
        if (_stack is null) return;
        int nextNum = _stack.Depth + 1;
        _stack.Push(new Page
        {
            Title = $"Detail #{nextNum}",
            Header = new Navbar
            {
                Title = $"Detail #{nextNum}",
                ShowBackButton = true,
                OnBack = () => _stack.Pop(),
            },
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3 p-4",
                    Children =
                    [
                        new UIText($"Pushed screen level {nextNum}.") { Class = "text-sm text-secondary" },
                        new MobileButton { Label = "← Pop Back", Variant = MobileButtonVariant.Tinted, OnClick = _ => _stack.Pop() },
                    ],
                },
            ],
        });
    }
}

internal sealed partial class MobileActionsGalleryDemo : Component
{
    private readonly State<int> _taps = new(0);

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var content = new Div
        {
            Class = "flex flex-col gap-5 p-5",
            Children =
            [
                new UIText("44px Touch Targets") { Class = "text-base font-semibold text-foreground" },
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new MobileButton
                        {
                            Label = "Filled Primary Action",
                            Variant = MobileButtonVariant.Filled,
                            OnClick = _ =>
                            {
                                _taps.Value++;
                                Toasts?.Show(new ToastOptions { Title = "Haptic tap", Description = $"Total taps: {_taps.Value}", DurationMs = 1500 });
                            },
                        },
                        new MobileButton
                        {
                            Label = "Tinted Secondary Action",
                            Variant = MobileButtonVariant.Tinted,
                            OnClick = _ => _taps.Value++,
                        },
                        new MobileButton
                        {
                            Label = "Plain Action",
                            Variant = MobileButtonVariant.Plain,
                            OnClick = _ => _taps.Value++,
                        },
                        new MobileButton
                        {
                            Label = "Disabled Button",
                            Variant = MobileButtonVariant.Filled,
                            Disabled = true,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new UIText("IconButton Variants") { Class = "text-xs font-medium text-muted" },
                        new Div
                        {
                            Class = "flex items-center gap-3",
                            Children =
                            [
                                new IconButton { Icon = ArcIcons.Plus, AriaLabel = "Add", Variant = IconButtonVariant.Filled, OnClick = _ => _taps.Value++ },
                                new IconButton { Icon = ArcIcons.Heart, AriaLabel = "Like", Variant = IconButtonVariant.Tinted, OnClick = _ => _taps.Value++ },
                                new IconButton { Icon = ArcIcons.Share2, AriaLabel = "Share", Variant = IconButtonVariant.Plain, OnClick = _ => _taps.Value++ },
                            ],
                        },
                    ],
                },
                new UIText($"Interactive taps recorded: {_taps.Value}") { Class = "text-xs text-muted" },
            ],
        };

        return MobilePhoneFrame.Wrap("Actions", content, heightPx: 460);
    }
}

internal sealed partial class MobileTextFieldsGalleryDemo : Component
{
    private readonly State<bool> _editMenuOpen = new(false);
    private readonly State<string> _lastAction = new("Tap 'Toggle TextEditMenu' to preview floating edit actions.");

    protected override Node Build()
    {
        var content = new Div
        {
            Class = "relative flex flex-col gap-4 p-4",
            Children =
            [
                new Searchbar { DefaultValue = "Arc mobile", ShowCancelButton = true },
                new TextField { Label = "Work Email", DefaultValue = "ada@awaui.com", Clearable = true, HelperText = "Used for workspace alerts" },
                new MobileTextArea { Label = "Release Notes", DefaultValue = "Touch-first mobile text editing.", MaxLength = 120, ShowCount = true },
                new PinInput { Length = 6, DefaultValue = "4829" },
                new MobileButton
                {
                    Label = _editMenuOpen.Value ? "Hide TextEditMenu" : "Show TextEditMenu",
                    Variant = MobileButtonVariant.Tinted,
                    OnClick = _ => _editMenuOpen.Value = !_editMenuOpen.Value,
                },
                new TextEditMenu
                {
                    Open = _editMenuOpen.Value,
                    X = 24,
                    Y = 260,
                    OnAction = a =>
                    {
                        _lastAction.Value = $"TextEditMenu action: {a}";
                        _editMenuOpen.Value = false;
                    },
                },
                new UIText(_lastAction.Value) { Class = "text-xs text-muted" },
            ],
        };

        return MobilePhoneFrame.Wrap("Inputs", content, heightPx: 560);
    }
}

internal sealed partial class MobileSelectionGalleryDemo : Component
{
    protected override Node Build()
    {
        var content = new Div
        {
            Class = "flex flex-col gap-4 p-4 pb-8",
            Children =
            [
                new Segmented
                {
                    DefaultValue = "week",
                    Items = [new SegmentedItem("day", "Day"), new SegmentedItem("week", "Week"), new SegmentedItem("month", "Month")],
                },
                new MobileCheckbox { Label = "Accept release checklist", DefaultChecked = true },
                new MobileSwitch { Label = "Haptic feedback", DefaultChecked = true },
                new Radio
                {
                    DefaultValue = "express",
                    Options = [new RadioOption("standard", "Standard delivery"), new RadioOption("express", "Express delivery")],
                },
                new MobileRadioCards
                {
                    DefaultValue = "pro",
                    Options =
                    [
                        new MobileRadioCardOption("starter", "Starter", "$9/mo"),
                        new MobileRadioCardOption("pro", "Pro", "$29/mo", "Popular"),
                    ],
                },
                new TouchSlider { Label = "Brightness", DefaultValue = 65, Min = 0, Max = 100, Step = 5 },
                new NumberStepper { Label = "Seats", DefaultValue = 3, Min = 1, Max = 12, Step = 1 },
                new Picker
                {
                    Label = "Region",
                    DefaultValue = "us",
                    Options = [new PickerOption("us", "United States"), new PickerOption("jp", "Japan"), new PickerOption("de", "Germany")],
                },
                new WheelPicker { Items = ["Compact", "Balanced", "Spacious"], DefaultSelectedIndex = 1 },
                new DateWheelPicker { DefaultValue = new DateOnly(2026, 6, 15) },
            ],
        };

        return MobilePhoneFrame.Wrap("Selection", content, heightPx: 660);
    }
}

internal sealed partial class MobileListsGalleryDemo : Component
{
    private readonly State<int> _refreshes = new(0);
    private readonly State<int> _loadedPages = new(1);

    protected override Node Build()
    {
        var swipeRow = new SwipeableRow
        {
            LeadingActions = [new SwipeRowAction("Pin", ArcIcons.Pin)],
            TrailingActions = [new SwipeRowAction("Delete", ArcIcons.Trash2, Destructive: true)],
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between bg-surface px-4 py-3",
                    Children =
                    [
                        new UIText("Swipeable message row") { Class = "text-sm text-foreground" },
                        new UIText("← Swipe →") { Class = "text-xs text-muted" },
                    ],
                },
            ],
        };

        var ptr = new PullToRefresh
        {
            OnRefresh = () => _refreshes.Value++,
            Children = [new Div { Class = "p-3 text-xs text-secondary", Children = [new UIText($"PullToRefresh feed (refreshes: {_refreshes.Value})")] }],
        };

        var inf = new InfiniteScroll
        {
            HasMore = _loadedPages.Value < 4,
            OnLoadMore = () => _loadedPages.Value++,
            Children = [new Div { Class = "p-3 text-xs text-secondary", Children = [new UIText($"InfiniteScroll loaded pages: {_loadedPages.Value} / 4")] }],
        };

        var content = new Div
        {
            Class = "flex flex-col gap-4 p-4 pb-8",
            Children =
            [
                new ListGroup
                {
                    Header = "Connectivity",
                    Footer = "Grouped 44px touch rows",
                    Children =
                    [
                        new ListCell { Title = "Wi-Fi", Value = "ArcNet-5G", ShowChevron = true },
                        new ListItem { Title = "Notifications", Description = "Banners, badges & haptics", ShowChevron = true },
                    ],
                },
                swipeRow,
                new CarouselPager
                {
                    Items =
                    [
                        new Div { Class = "rounded-xl bg-accent-subtle p-4 text-center text-sm font-medium text-accent", Children = [new UIText("Slide 1 · Gesture Pager")] },
                        new Div { Class = "rounded-xl bg-surface-muted p-4 text-center text-sm font-medium text-foreground", Children = [new UIText("Slide 2 · Snap Inertia")] },
                        new Div { Class = "rounded-xl bg-surface-muted p-4 text-center text-sm font-medium text-foreground", Children = [new UIText("Slide 3 · Dot Indicators")] },
                    ],
                },
                ptr,
                new Div
                {
                    Class = "flex gap-2",
                    Children =
                    [
                        new MobileButton { Label = "Refresh", Variant = MobileButtonVariant.Tinted, OnClick = _ => ptr.TriggerRefresh() },
                        new MobileButton { Label = "Load more", Variant = MobileButtonVariant.Plain, OnClick = _ => inf.TryLoadMore() },
                    ],
                },
                inf,
            ],
        };

        return MobilePhoneFrame.Wrap("Lists", content, heightPx: 620);
    }
}

internal sealed partial class MobileOverlaysGalleryDemo : Component
{
    private readonly State<bool> _bannerOpen = new(true);
    private readonly State<bool> _toastOpen = new(true);
    private readonly State<bool> _actionSheetOpen = new(false);
    private readonly State<bool> _dialogOpen = new(false);
    private readonly State<bool> _modalPageOpen = new(false);
    private readonly State<bool> _sheetOpen = new(false);

    protected override Node Build()
    {
        var content = new Div
        {
            Class = "relative flex h-full w-full flex-col justify-center gap-2.5 p-5",
            Children =
            [
                new UIText("Tap any trigger to present the mobile overlay inside this phone frame:")
                {
                    Class = "text-xs text-secondary text-center mb-1",
                },
                new MobileButton { Label = "Open Multi-Detent Sheet", Variant = MobileButtonVariant.Filled, OnClick = _ => _sheetOpen.Value = true },
                new MobileButton { Label = "Open ActionSheet", Variant = MobileButtonVariant.Tinted, OnClick = _ => _actionSheetOpen.Value = true },
                new MobileButton { Label = "Open Alert Dialog", Variant = MobileButtonVariant.Tinted, OnClick = _ => _dialogOpen.Value = true },
                new MobileButton { Label = "Open ModalPage", Variant = MobileButtonVariant.Tinted, OnClick = _ => _modalPageOpen.Value = true },
                new Div
                {
                    Class = "flex gap-2 justify-center",
                    Children =
                    [
                        new MobileButton { Label = "Toggle Banner", Variant = MobileButtonVariant.Plain, OnClick = _ => _bannerOpen.Value = !_bannerOpen.Value },
                        new MobileButton { Label = "Toggle Toast", Variant = MobileButtonVariant.Plain, OnClick = _ => _toastOpen.Value = !_toastOpen.Value },
                    ],
                },

                new BannerNotification
                {
                    Open = _bannerOpen.Value,
                    OpenChanged = v => _bannerOpen.Value = v,
                    Class = "absolute inset-x-0 top-0 z-20 p-3 pointer-events-auto",
                    Title = "Synced",
                    Message = "All drafts backed up",
                    Tone = BannerTone.Success,
                    ActionLabel = "View",
                    OnAction = () => _bannerOpen.Value = false,
                },
                new MobileToast
                {
                    Open = _toastOpen.Value,
                    OpenChanged = v => _toastOpen.Value = v,
                    Class = "absolute inset-x-0 bottom-0 z-20 p-4 pointer-events-auto",
                    Message = "Saved to mobile collection",
                    Tone = MobileToastTone.Success,
                },
                new ActionSheet
                {
                    Open = _actionSheetOpen.Value,
                    OpenChanged = v => _actionSheetOpen.Value = v,
                    Class = "absolute inset-0 z-30 flex flex-col justify-end",
                    Title = "Share document",
                    Actions =
                    [
                        new ActionSheetItem("Copy link", ArcIcons.Copy),
                        new ActionSheetItem("Export PDF", ArcIcons.FileText),
                        new ActionSheetItem("Delete", ArcIcons.Trash2, Destructive: true),
                    ],
                },
                new MobileDialog
                {
                    Open = _dialogOpen.Value,
                    OpenChanged = v => _dialogOpen.Value = v,
                    Class = "absolute inset-0 z-30 flex items-center justify-center p-5",
                    Title = "Archive project?",
                    Message = "You can restore archived projects from settings at any time.",
                    Actions =
                    [
                        new DialogAction("Cancel", MobileButtonVariant.Plain),
                        new DialogAction("Archive", MobileButtonVariant.Filled, Destructive: true),
                    ],
                },
                new ModalPage
                {
                    Open = _modalPageOpen.Value,
                    OpenChanged = v => _modalPageOpen.Value = v,
                    Class = "absolute inset-0 z-30 flex flex-col justify-end",
                    Title = "New Task",
                    Children = [new Div { Class = "p-4 text-sm text-secondary", Children = [new UIText("Full-height slide-up ModalPage body.")] }],
                },
                new Sheet
                {
                    Open = _sheetOpen.Value,
                    OpenChanged = v => _sheetOpen.Value = v,
                    Class = "absolute inset-0 z-30 flex flex-col justify-end",
                    Title = "Filter options",
                    Detents = [0.45, 0.85],
                    Children = [new Div { Class = "p-4 text-sm text-secondary", Children = [new UIText("Drag grabber or tap scrim to snap detents and dismiss.")] }],
                },
            ],
        };

        return MobilePhoneFrame.Wrap("Overlays", content, heightPx: 580);
    }
}
