using AwA.Arc.Ribbon;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests.Issue24Workbench;

[Collection("ProductivityTheme")]
public sealed class Issue24RibbonTests
{
    private static List<RibbonTab> CreateKeyTipTabs(out List<string> invoked)
    {
        var calls = new List<string>();
        invoked = calls;

        var home = new RibbonTab
        {
            Id = "home",
            Header = "Home",
            KeyTip = "H",
            Groups =
            [
                new RibbonGroup
                {
                    Id = "clip",
                    Header = "Clipboard",
                    DialogLauncherKeyTip = "FL",
                    DialogLauncherCallback = () => calls.Add("launcher:clip"),
                    Items =
                    [
                        new RibbonCommandItem
                        {
                            Id = "paste",
                            Label = "Paste",
                            KeyTip = "P",
                            Size = RibbonItemSize.Large,
                            Icon = ArcIcons.Copy,
                            OnClick = () => calls.Add("cmd:paste"),
                        },
                        new RibbonCommandItem
                        {
                            Id = "painter",
                            Label = "Painter",
                            KeyTip = "PT",
                            Size = RibbonItemSize.Medium,
                            Icon = ArcIcons.Pin,
                            OnClick = () => calls.Add("cmd:painter"),
                        },
                        new RibbonCommandItem
                        {
                            Id = "cut",
                            Label = "Cut",
                            KeyTip = "X",
                            Size = RibbonItemSize.Medium,
                            Icon = ArcIcons.Trash2,
                            OnClick = () => calls.Add("cmd:cut"),
                        },
                        new RibbonCommandItem
                        {
                            Id = "copy",
                            Label = "Copy",
                            KeyTip = "C",
                            Size = RibbonItemSize.Medium,
                            Icon = ArcIcons.Copy,
                            OnClick = () => calls.Add("cmd:copy"),
                        },
                    ],
                },
            ],
        };

        var insert = new RibbonTab
        {
            Id = "insert",
            Header = "Insert",
            KeyTip = "N",
            Groups =
            [
                new RibbonGroup
                {
                    Id = "tables",
                    Header = "Tables",
                    Items =
                    [
                        new RibbonCommandItem
                        {
                            Id = "table",
                            Label = "Table",
                            KeyTip = "T",
                            Size = RibbonItemSize.Large,
                            Icon = ArcIcons.Database,
                            OnClick = () => calls.Add("cmd:table"),
                        },
                    ],
                },
            ],
        };

        var layout = new RibbonTab
        {
            Id = "layout",
            Header = "Page Layout",
            KeyTip = "PL",
            Groups =
            [
                new RibbonGroup
                {
                    Id = "margins",
                    Header = "Margins",
                    Items =
                    [
                        new RibbonCommandItem
                        {
                            Id = "margin",
                            Label = "Margins",
                            KeyTip = "M",
                            Size = RibbonItemSize.Large,
                            Icon = ArcIcons.Box,
                            OnClick = () => calls.Add("cmd:margin"),
                        },
                    ],
                },
            ],
        };

        return [home, insert, layout];
    }

    private static void SendKey(ProductivityHost host, PhysicalKey key, KeyModifiers mods, string text, ref int ms)
    {
        ms += 16;
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, mods, false, 0, TimeSpan.FromMilliseconds(ms), text));
        ms += 16;
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, mods, false, 0, TimeSpan.FromMilliseconds(ms), text));
        host.Frame();
    }

    [Fact]
    public void Ribbon_KeyTips_AltMode_MultiCharPrefix_TabAppLauncherAndEscapeStepBack()
    {
        using var host = new ProductivityHost(1100, 320);
        int appClicks = 0;
        var tabs = CreateKeyTipTabs(out var invoked);

        var ribbon = new AwA.Arc.Ribbon.Ribbon
        {
            Tabs = tabs,
            ApplicationButtonLabel = "File",
            ApplicationButtonKeyTip = "F",
            OnApplicationButtonClick = () => appClicks++,
            AvailableWidth = 1040,
        };
        host.Mount(new Div { Class = "w-[1100px] p-2", Children = [ribbon] });

        var ribbonEl = host.FindBySlot("arc-ribbon")!;
        Assert.Equal("inactive", ribbonEl.GetAttribute("data-keytip-mode"));

        // Focus a tab header so root key handler receives bubbled events
        var firstTab = host.FindAllBySlot("arc-ribbon-tab").First();
        firstTab.Focus();
        host.Frame();

        int ms = 0;
        // Press Alt -> enters KeyTip mode and displays KeyTip badges on App button & tabs
        SendKey(host, PhysicalKey.AltLeft, KeyModifiers.None, "Alt", ref ms);
        Assert.True(ribbon.IsKeyTipModeActive);
        Assert.Equal("active", host.FindBySlot("arc-ribbon")!.GetAttribute("data-keytip-mode"));
        var keyTipBadges = host.FindAllBySlot("arc-ribbon-keytip");
        Assert.Contains(keyTipBadges, b => b.GetAttribute("data-keytip-value") == "F");
        Assert.Contains(keyTipBadges, b => b.GetAttribute("data-keytip-value") == "H");
        Assert.Contains(keyTipBadges, b => b.GetAttribute("data-keytip-value") == "N");

        // Multi-char prefix: typing 'P' matches prefix of "PT" (painter) and "PL" (layout tab) so it waits
        SendKey(host, PhysicalKey.KeyP, KeyModifiers.None, "p", ref ms);
        Assert.True(ribbon.IsKeyTipModeActive);
        Assert.Equal("P", ribbon.ActiveKeyTipPrefix);
        Assert.Empty(invoked);

        // Escape steps back prefix "P" -> ""
        SendKey(host, PhysicalKey.Escape, KeyModifiers.None, "Escape", ref ms);
        Assert.True(ribbon.IsKeyTipModeActive);
        Assert.Equal(string.Empty, ribbon.ActiveKeyTipPrefix);

        // Press 'N' -> selects Insert tab and drills into tab scope
        SendKey(host, PhysicalKey.KeyN, KeyModifiers.None, "n", ref ms);
        Assert.True(ribbon.IsKeyTipModeActive);
        Assert.True(ribbon.IsKeyTipTabScoped);
        Assert.Equal("insert", host.FindBySlot("arc-ribbon")!.GetAttribute("data-selected-tab"));

        // Escape from tab scope steps back to root scope (stays in KeyTip mode)
        SendKey(host, PhysicalKey.Escape, KeyModifiers.None, "Escape", ref ms);
        Assert.True(ribbon.IsKeyTipModeActive);
        Assert.False(ribbon.IsKeyTipTabScoped);

        // Press 'F' -> dispatches Application button and exits KeyTip mode
        SendKey(host, PhysicalKey.KeyF, KeyModifiers.None, "f", ref ms);
        Assert.Equal(1, appClicks);
        Assert.False(ribbon.IsKeyTipModeActive);

        // Enter KeyTip mode, select Home ('H'), then invoke dialog launcher ("FL")
        SendKey(host, PhysicalKey.AltLeft, KeyModifiers.None, "Alt", ref ms);
        SendKey(host, PhysicalKey.KeyH, KeyModifiers.None, "h", ref ms);
        Assert.Equal("home", host.FindBySlot("arc-ribbon")!.GetAttribute("data-selected-tab"));
        SendKey(host, PhysicalKey.KeyF, KeyModifiers.None, "f", ref ms);
        Assert.Equal("F", ribbon.ActiveKeyTipPrefix);
        SendKey(host, PhysicalKey.KeyL, KeyModifiers.None, "l", ref ms);
        Assert.Contains("launcher:clip", invoked);
        Assert.False(ribbon.IsKeyTipModeActive);

        // Enter KeyTip mode, select Home ('H'), then multi-char command "PT" -> dispatches Painter
        SendKey(host, PhysicalKey.AltLeft, KeyModifiers.None, "Alt", ref ms);
        SendKey(host, PhysicalKey.KeyH, KeyModifiers.None, "h", ref ms);
        SendKey(host, PhysicalKey.KeyP, KeyModifiers.None, "p", ref ms);
        SendKey(host, PhysicalKey.KeyT, KeyModifiers.None, "t", ref ms);
        Assert.Contains("cmd:painter", invoked);
        Assert.False(ribbon.IsKeyTipModeActive);
    }

    [Fact]
    public void Ribbon_ArrowUpDown_RovesFocusBetweenStackedButtonsInColumn()
    {
        using var host = new ProductivityHost(1100, 320);
        var tabs = CreateKeyTipTabs(out _);

        var ribbon = new AwA.Arc.Ribbon.Ribbon
        {
            Tabs = tabs,
            AvailableWidth = 1040,
        };
        host.Mount(new Div { Class = "w-[1100px] p-2", Children = [ribbon] });

        var stackedCol = host.FindBySlot("arc-ribbon-column");
        Assert.NotNull(stackedCol);

        var buttons = new List<Element>();
        void CollectButtons(Element el)
        {
            if (string.Equals(el.Tag, "button", StringComparison.OrdinalIgnoreCase) && !el.IsDisabled)
            {
                buttons.Add(el);
                return;
            }
            foreach (var c in el.Children)
            {
                if (c is Element ce) CollectButtons(ce);
            }
        }
        CollectButtons(stackedCol!);
        Assert.Equal(3, buttons.Count);

        buttons[0].Focus();
        host.Frame();
        Assert.Same(buttons[0], host.Root.FocusManager.FocusedElement);

        int ms = 0;
        SendKey(host, PhysicalKey.ArrowDown, KeyModifiers.None, "ArrowDown", ref ms);
        Assert.Same(buttons[1], host.Root.FocusManager.FocusedElement);

        SendKey(host, PhysicalKey.ArrowDown, KeyModifiers.None, "ArrowDown", ref ms);
        Assert.Same(buttons[2], host.Root.FocusManager.FocusedElement);

        // Wraps around at bottom
        SendKey(host, PhysicalKey.ArrowDown, KeyModifiers.None, "ArrowDown", ref ms);
        Assert.Same(buttons[0], host.Root.FocusManager.FocusedElement);

        // Wraps around at top on ArrowUp
        SendKey(host, PhysicalKey.ArrowUp, KeyModifiers.None, "ArrowUp", ref ms);
        Assert.Same(buttons[2], host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void Ribbon_TabOverflowDropdown_AppearsWhenTabsExceedWidthAndSelectsHiddenTab()
    {
        using var host = new ProductivityHost(420, 320);
        var tabs = new List<RibbonTab>
        {
            new() { Id = "home", Header = "Home", KeyTip = "H" },
            new() { Id = "insert", Header = "Insert Elements", KeyTip = "N" },
            new() { Id = "design", Header = "Page Design", KeyTip = "G" },
            new() { Id = "layout", Header = "Print Layout", KeyTip = "P" },
            new() { Id = "review", Header = "Review Changes", KeyTip = "R" },
            new() { Id = "view", Header = "View Options", KeyTip = "W" },
        };

        var ribbon = new AwA.Arc.Ribbon.Ribbon
        {
            Tabs = tabs,
            ApplicationButtonLabel = "File",
            AvailableWidth = 340,
        };
        host.Mount(new Div { Class = "w-[420px] p-2", Children = [ribbon] });

        var overflowBtn = host.FindBySlot("arc-ribbon-tab-overflow-button");
        Assert.NotNull(overflowBtn);
        int overflowCount = int.Parse(overflowBtn!.GetAttribute("data-overflow-count")!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(overflowCount >= 2);

        host.Click(overflowBtn);
        var menu = host.FindBySlot("arc-ribbon-tab-overflow-menu");
        Assert.NotNull(menu);

        var viewItem = host.FindAllBySlot("arc-ribbon-tab-overflow-item")
            .First(e => e.GetAttribute("data-tab-id") == "view");
        host.Click(viewItem);

        Assert.Equal("view", host.FindBySlot("arc-ribbon")!.GetAttribute("data-selected-tab"));

        // Wide width hides the overflow button completely
        host.Mount(new Div
        {
            Class = "w-[1200px] p-2",
            Children = [new AwA.Arc.Ribbon.Ribbon { Tabs = tabs, ApplicationButtonLabel = "File", AvailableWidth = 1150 }],
        });
        Assert.Null(host.FindBySlot("arc-ribbon-tab-overflow-button"));
    }
}
