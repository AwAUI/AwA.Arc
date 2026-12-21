using AwA.Arc;
using AwA.Arc.Mobile;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using MobileButton = AwA.Arc.Mobile.Button;
using MobileButtonVariant = AwA.Arc.Mobile.ButtonVariant;
using MobileCheckbox = AwA.Arc.Mobile.Checkbox;
using MobileDialog = AwA.Arc.Mobile.Dialog;
using MobileNavigationKind = AwA.Arc.Mobile.NavigationKind;
using MobileNavigationStack = AwA.Arc.Mobile.NavigationStack;
using MobileRadioCards = AwA.Arc.Mobile.RadioCards;
using MobileSwitch = AwA.Arc.Mobile.Switch;
using MobileTextArea = AwA.Arc.Mobile.TextArea;
using MobileToast = AwA.Arc.Mobile.Toast;
using MobileToastTone = AwA.Arc.Mobile.ToastTone;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class MobileControlsTests
{
    private sealed class RecordingHaptics : IHapticsPlatform
    {
        public List<HapticKind> Events { get; } = [];
        public void Trigger(HapticKind kind) => Events.Add(kind);
    }

    private sealed class RecordingEditMenuPlatform : ITextEditMenuPlatform
    {
        public int ShowCount { get; private set; }
        public int HideCount { get; private set; }
        public bool TryShow(Element target, double x, double y)
        {
            ShowCount++;
            return true;
        }
        public void Hide(Element target) => HideCount++;
    }

    [Fact]
    public void Haptics_RespectsEnabledFlagAndDispatchesAllKinds()
    {
        var previousPlatform = Haptics.Platform;
        var previousEnabled = Haptics.IsEnabled;
        try
        {
            var recorder = new RecordingHaptics();
            Haptics.Platform = recorder;
            Haptics.IsEnabled = true;

            foreach (var kind in Enum.GetValues<HapticKind>())
            {
                Haptics.Trigger(kind);
            }
            Assert.Equal(7, recorder.Events.Count);

            Haptics.IsEnabled = false;
            Haptics.Trigger(HapticKind.Heavy);
            Assert.Equal(7, recorder.Events.Count);

            Haptics.Platform = null;
            Haptics.IsEnabled = true;
            Haptics.Trigger(HapticKind.Selection); // no-op when null
        }
        finally
        {
            Haptics.Platform = previousPlatform;
            Haptics.IsEnabled = previousEnabled;
        }
    }

    [Fact]
    public void MobileBackNavigation_PrioritizesOverlayOverNavigationAndLifoWithinTier()
    {
        var log = new List<string>();
        using var nav1 = MobileBackNavigation.Register(MobileBackPriority.Navigation, () => { log.Add("nav1"); return true; });
        using var nav2 = MobileBackNavigation.Register(MobileBackPriority.Navigation, () => { log.Add("nav2"); return true; });
        using var overlay1 = MobileBackNavigation.Register(MobileBackPriority.Overlay, () => { log.Add("overlay1"); return false; });
        using var overlay2 = MobileBackNavigation.Register(MobileBackPriority.Overlay, () => { log.Add("overlay2"); return true; });

        Assert.True(MobileBackNavigation.DispatchBack());
        Assert.Equal(["overlay2"], log);

        overlay2.Dispose();
        log.Clear();
        Assert.True(MobileBackNavigation.DispatchBack());
        Assert.Equal(["overlay1", "nav2"], log);

        nav2.Dispose();
        nav1.Dispose();
        overlay1.Dispose();
        Assert.False(MobileBackNavigation.DispatchBack());
    }

    [Fact]
    public void SelectionGlider_TracksBoundsAndBuildsStyle()
    {
        var glider = new MobileSelectionGlider();
        Assert.True(glider.Update(1, 3, new GliderBounds(100, 0, 80, 36)));
        Assert.Equal(1, glider.ActiveIndex);
        Assert.NotNull(glider.BuildHorizontalStyle());
        glider.Clear();
        Assert.Equal(-1, glider.ActiveIndex);
    }

    [Fact]
    public void Actions_ButtonAndIconButton_Enforce44pxTouchTargetAndFireHaptics()
    {
        var recorder = new RecordingHaptics();
        var prevPlatform = Haptics.Platform;
        Haptics.Platform = recorder;
        try
        {
            Assert.Equal(44d, MobileButton.MinTouchTarget);
            Assert.Equal(44d, IconButton.MinTouchTarget);

            using var host = new BlocksAndMobileHost(430f, 800f);
            int clicks = 0;
            int iconClicks = 0;
            host.Mount(new Div
            {
                Class = "flex flex-wrap gap-3 p-4",
                Children =
                [
                    new MobileButton { Label = "Continue", Variant = MobileButtonVariant.Filled, OnClick = _ => clicks++ },
                    new MobileButton { Label = "Secondary", Variant = MobileButtonVariant.Tinted },
                    new MobileButton { Label = "Skip", Variant = MobileButtonVariant.Plain, Disabled = true, OnClick = _ => clicks += 100 },
                    new IconButton { Icon = ArcIcons.Plus, AriaLabel = "Add", Variant = IconButtonVariant.Filled, OnClick = _ => iconClicks++ },
                ],
            });

            var btn = host.FindButtonByText("Continue");
            Assert.NotNull(btn);
            Assert.Equal("44", btn.GetAttribute("data-touch-target"));
            Assert.True(btn.BoundingRect.Height >= 43.5f, $"Expected >=44px height, got {btn.BoundingRect.Height}");
            host.Click(btn);
            Assert.Equal(1, clicks);

            var iconBtn = host.FindBySlot("arc-mobile-icon-button");
            Assert.NotNull(iconBtn);
            Assert.Equal("44", iconBtn.GetAttribute("data-touch-target"));
            host.Click(iconBtn);
            Assert.Equal(1, iconClicks);
            Assert.True(recorder.Events.Count >= 2);
        }
        finally
        {
            Haptics.Platform = prevPlatform;
        }
    }

    [Fact]
    public void Lists_AllSevenListControlsMountInteractAndRender()
    {
        using var host = new BlocksAndMobileHost(430f, 900f);
        int cellClicks = 0;
        int itemClicks = 0;
        int refreshCount = 0;
        int loadMoreCount = 0;
        int pageIdx = 0;

        var swipeRow = new SwipeableRow
        {
            LeadingActions = [new SwipeRowAction("Pin", ArcIcons.Pin)],
            TrailingActions = [new SwipeRowAction("Delete", ArcIcons.Trash2, Destructive: true)],
            Children = [new Div { Class = "p-3", Children = [new UIText("Swipe me")] }],
        };
        var ptr = new PullToRefresh
        {
            OnRefresh = () => refreshCount++,
            Children = [new Div { Class = "p-3", Children = [new UIText("Feed content")] }],
        };
        var inf = new InfiniteScroll
        {
            HasMore = true,
            OnLoadMore = () => loadMoreCount++,
            Children = [new Div { Class = "p-2", Children = [new UIText("Row 1")] }],
        };
        var pager = new CarouselPager
        {
            SelectedIndexChanged = i => pageIdx = i,
            Items =
            [
                new Div { Class = "p-4", Children = [new UIText("Slide 1")] },
                new Div { Class = "p-4", Children = [new UIText("Slide 2")] },
                new Div { Class = "p-4", Children = [new UIText("Slide 3")] },
            ],
        };

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new ListGroup
                {
                    Header = "Settings",
                    Footer = "Touch rows",
                    Children =
                    [
                        new ListCell { Title = "Wi-Fi", Value = "ArcNet", ShowChevron = true, OnClick = _ => cellClicks++ },
                        new ListItem { Title = "Notifications", Description = "Alerts and sounds", ShowChevron = true, OnClick = _ => itemClicks++ },
                    ],
                },
                swipeRow,
                ptr,
                inf,
                pager,
            ],
        });

        var cell = host.FindBySlot("arc-mobile-list-cell");
        Assert.NotNull(cell);
        host.Click(cell);
        Assert.Equal(1, cellClicks);

        var item = host.FindBySlot("arc-mobile-list-item");
        Assert.NotNull(item);
        host.Click(item);
        Assert.Equal(1, itemClicks);

        swipeRow.OpenTrailing();
        host.Frame();
        swipeRow.Close();
        host.Frame();

        ptr.TriggerRefresh();
        Assert.Equal(1, refreshCount);

        Assert.True(inf.TryLoadMore());
        Assert.Equal(1, loadMoreCount);

        pager.Next();
        host.Frame();
        Assert.Equal(1, pageIdx);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);
    }

    [Fact]
    public void Overlays_AllSixMobileOverlaysMountAndRender()
    {
        using var host = new BlocksAndMobileHost(430f, 840f);
        int actionInvoked = 0;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-3 p-4",
            Children =
            [
                new BannerNotification { Open = true, Title = "Synced", Message = "All drafts backed up", Tone = BannerTone.Success, ActionLabel = "View", OnAction = () => actionInvoked++ },
                new MobileToast { Open = true, Message = "Saved to collection", Tone = MobileToastTone.Success },
                new ActionSheet
                {
                    Open = true,
                    Title = "Share document",
                    Actions = [new ActionSheetItem("Copy link", ArcIcons.Copy), new ActionSheetItem("Delete", ArcIcons.Trash2, Destructive: true)],
                },
            ],
        });

        Assert.NotNull(host.FindBySlot("arc-mobile-banner-notification"));
        Assert.NotNull(host.FindBySlot("arc-mobile-toast"));
        Assert.NotNull(host.FindBySlot("arc-mobile-action-sheet"));
        using (var bmp = host.RenderBitmap(Color.White))
        {
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);
        }

        host.Mount(new MobileDialog
        {
            Open = true,
            Title = "Delete project?",
            Message = "This action cannot be undone.",
            Actions = [new DialogAction("Cancel", MobileButtonVariant.Plain), new DialogAction("Delete", MobileButtonVariant.Filled, Destructive: true)],
        });
        Assert.NotNull(host.FindBySlot("arc-mobile-dialog"));

        host.Mount(new ModalPage
        {
            Open = true,
            Title = "New Task",
            Children = [new Div { Class = "p-4", Children = [new UIText("Modal body")] }],
        });
        Assert.NotNull(host.FindBySlot("arc-mobile-modal-page"));

        host.Mount(new Sheet
        {
            Open = true,
            Title = "Filter options",
            Detents = [0.4, 0.85],
            Children = [new Div { Class = "p-4", Children = [new UIText("Sheet body")] }],
        });
        Assert.NotNull(host.FindBySlot("arc-mobile-sheet"));
        using (var bmp = host.RenderBitmap(Color.White))
        {
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);
        }
    }

    [Fact]
    public void Selection_AllTenSelectionControlsMountInteractAndRender()
    {
        using var host = new BlocksAndMobileHost(430f, 1200f);
        bool checkedVal = false;
        bool switchVal = false;
        string radioVal = "a";
        string cardVal = "pro";
        string segVal = "day";
        double stepperVal = 2;
        DateOnly pickedDate = new(2025, 2, 15);

        host.Mount(new Div
        {
            Class = "flex flex-col gap-3 p-4",
            Children =
            [
                new MobileCheckbox { Label = "Accept terms", DefaultChecked = false, CheckedChanged = v => checkedVal = v },
                new MobileSwitch { Label = "Push notifications", DefaultChecked = false, CheckedChanged = v => switchVal = v },
                new Radio
                {
                    DefaultValue = "a",
                    ValueChanged = v => radioVal = v,
                    Options = [new RadioOption("a", "Standard"), new RadioOption("b", "Express")],
                },
                new MobileRadioCards
                {
                    DefaultValue = "pro",
                    ValueChanged = v => cardVal = v,
                    Options = [new MobileRadioCardOption("starter", "Starter", "$9/mo"), new MobileRadioCardOption("pro", "Pro", "$29/mo", "Popular")],
                },
                new Segmented
                {
                    DefaultValue = "day",
                    ValueChanged = v => segVal = v,
                    Items = [new SegmentedItem("day", "Day"), new SegmentedItem("week", "Week"), new SegmentedItem("month", "Month")],
                },
                new TouchSlider { Label = "Volume", DefaultValue = 40, Min = 0, Max = 100, Step = 5 },
                new NumberStepper { Label = "Guests", DefaultValue = 2, Min = 1, Max = 5, Step = 1, ValueChanged = v => stepperVal = v },
                new WheelPicker { Items = ["Small", "Medium", "Large"], DefaultSelectedIndex = 1 },
                new DateWheelPicker { DefaultValue = pickedDate, ValueChanged = d => pickedDate = d },
                new Picker
                {
                    Label = "Country",
                    DefaultValue = "us",
                    Options = [new PickerOption("us", "United States"), new PickerOption("jp", "Japan")],
                },
            ],
        });

        var cb = host.FindBySlot("arc-mobile-checkbox");
        Assert.NotNull(cb);
        host.Click(cb);
        Assert.True(checkedVal);

        var sw = host.FindBySlot("arc-mobile-switch");
        Assert.NotNull(sw);
        host.Click(sw);
        Assert.True(switchVal);

        var expressBtn = host.FindButtonByText("Express");
        Assert.NotNull(expressBtn);
        host.Click(expressBtn);
        Assert.Equal("b", radioVal);

        var starterBtn = host.FindButtonByText("Starter");
        Assert.NotNull(starterBtn);
        host.Click(starterBtn);
        Assert.Equal("starter", cardVal);

        var weekBtn = host.FindButtonByText("Week");
        Assert.NotNull(weekBtn);
        host.Click(weekBtn);
        Assert.Equal("week", segVal);

        var plusBtn = host.FindAll(e => string.Equals(e.GetAttribute("aria-label"), "Increase", StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
        Assert.NotNull(plusBtn);
        host.Click(plusBtn);
        Assert.Equal(3d, stepperVal);

        Assert.NotNull(host.FindBySlot("arc-mobile-touch-slider"));
        Assert.NotNull(host.FindBySlot("arc-mobile-wheel-picker"));
        Assert.NotNull(host.FindBySlot("arc-mobile-date-wheel-picker"));
        Assert.NotNull(host.FindBySlot("arc-mobile-picker"));

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);
    }

    [Fact]
    public void Shell_NavigationStackPageNavbarTabbarToolbarAndSideDrawerWorkEndToEnd()
    {
        using var host = new BlocksAndMobileHost(430f, 840f);
        var kb = new KeyboardInsetSource();
        kb.Set(280);
        Assert.Equal(280d, kb.InsetHeight);

        var events = new List<MobileNavigationKind>();
        var stack = new MobileNavigationStack
        {
            Root = new Page
            {
                Title = "Home",
                KeyboardSource = kb,
                Header = new Navbar { Title = "Home", LargeTitle = true },
                Footer = new Tabbar
                {
                    DefaultActiveId = "home",
                    Items =
                    [
                        new TabbarItem("home", "Home", ArcIcons.House),
                        new TabbarItem("inbox", "Inbox", ArcIcons.Inbox, BadgeCount: 3),
                        new TabbarItem("settings", "Settings", ArcIcons.Settings),
                    ],
                },
                Children =
                [
                    new Toolbar
                    {
                        Leading = new IconButton { Icon = ArcIcons.Menu, AriaLabel = "Menu" },
                        Center = new UIText("Workspace"),
                        Trailing = new IconButton { Icon = ArcIcons.Plus, AriaLabel = "New" },
                    },
                ],
            },
            OnNavigated = e => events.Add(e.Kind),
        };

        host.Mount(stack);
        Assert.False(stack.CanGoBack);
        Assert.Equal(1, stack.Depth);

        stack.Push(new Page { Title = "Detail", Header = new Navbar { Title = "Detail", ShowBackButton = true } });
        host.Frame();
        Assert.True(stack.CanGoBack);
        Assert.Equal(2, stack.Depth);
        Assert.Equal([MobileNavigationKind.Push], events);

        // System back gesture pops the pushed page
        Assert.True(MobileBackNavigation.DispatchBack());
        host.Frame();
        Assert.False(stack.CanGoBack);
        Assert.Equal(1, stack.Depth);
        Assert.Equal([MobileNavigationKind.Push, MobileNavigationKind.Pop], events);

        host.Mount(new SideDrawer
        {
            Open = true,
            DrawerContent = new Div { Class = "p-4", Children = [new UIText("Navigation drawer")] },
            Children = [new Div { Class = "p-4", Children = [new UIText("Main content")] }],
        });
        Assert.NotNull(host.FindBySlot("arc-mobile-side-drawer"));

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);
    }

    [Fact]
    public void TextFields_AllFiveMobileTextControlsAndEditMenuWork()
    {
        var platform = new RecordingEditMenuPlatform();
        var prev = TextEditMenuPresenter.Platform;
        TextEditMenuPresenter.Platform = platform;
        try
        {
            using var host = new BlocksAndMobileHost(430f, 840f);
            TextEditMenuAction? invoked = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-3 p-4",
                Children =
                [
                    new TextField { Label = "Email", DefaultValue = "ada@arc.dev", Clearable = true, HelperText = "Work address" },
                    new MobileTextArea { Label = "Notes", DefaultValue = "Hello mobile", MaxLength = 120, ShowCount = true },
                    new Searchbar { DefaultValue = "design", ShowCancelButton = true },
                    new PinInput { Length = 6, DefaultValue = "1234" },
                    new TextEditMenu { Open = true, X = 40, Y = 40, OnAction = a => invoked = a },
                ],
            });

            Assert.NotNull(host.FindBySlot("arc-mobile-text-field"));
            Assert.NotNull(host.FindBySlot("arc-mobile-text-area"));
            Assert.NotNull(host.FindBySlot("arc-mobile-searchbar"));
            Assert.NotNull(host.FindBySlot("arc-mobile-pin-input"));
            Assert.NotNull(host.FindBySlot("arc-mobile-text-edit-menu"));

            var copyBtn = host.FindButtonByText("Copy");
            Assert.NotNull(copyBtn);
            host.Click(copyBtn);
            Assert.Equal(TextEditMenuAction.Copy, invoked);

            Assert.True(TextEditMenuPresenter.TryShowPlatform(host.Root.RootElement, 10, 20));
            Assert.Equal(1, platform.ShowCount);
            TextEditMenuPresenter.HidePlatform(host.Root.RootElement);
            Assert.Equal(1, platform.HideCount);

            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);
        }
        finally
        {
            TextEditMenuPresenter.Platform = prev;
        }
    }

    [Fact]
    public void MobileGestures_SwipeableRow_CarouselPager_AndSheet_DragWithZeroPerMoveRebuilds()
    {
        using var host = new BlocksAndMobileHost(430f, 840f);

        // 1. SwipeableRow: 20 pointer moves -> 0 VDOM rebuilds while tracking finger, snaps trailing open on up
        var swipeRow = new SwipeableRow
        {
            LeadingActions = [new SwipeRowAction("Pin", ArcIcons.Pin)],
            TrailingActions = [new SwipeRowAction("Delete", ArcIcons.Trash2, Destructive: true)],
            Children = [new Div { Style = "height: 52px;", Children = [new UIText("Inbox message")] }],
        };
        host.Mount(new Div { Style = "width: 400px; padding: 16px;", Children = [swipeRow] });

        var content = host.FindBySlot("arc-mobile-swipeable-content")!;
        var startSwipe = content.BoundingRect.Center;
        int swipeBuilds = swipeRow.BuildCount;

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Down, AwAUI.Platform.PointerType.Touch, 1,
            startSwipe, AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        for (int i = 1; i <= 20; i++)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Move, AwAUI.Platform.PointerType.Touch, 1,
                new Point(startSwipe.X - i * 3f, startSwipe.Y), AwAUI.Platform.PointerButtons.None, AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(16 + i * 16)));
            host.Frame();
        }
        Assert.Equal(swipeBuilds, swipeRow.BuildCount);
        Assert.True(swipeRow.SwipeOffset < -40.0);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Up, AwAUI.Platform.PointerType.Touch, 1,
            new Point(startSwipe.X - 60f, startSwipe.Y), AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.None,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(400)));
        host.Frame();
        Assert.Equal(SwipeRowSide.Trailing, swipeRow.RevealedSide);

        // 2. CarouselPager: 20 pointer moves -> 0 VDOM rebuilds, advances page on release
        int pageIdx = 0;
        var pager = new CarouselPager
        {
            SelectedIndexChanged = i => pageIdx = i,
            Items =
            [
                new Div { Style = "height: 160px;", Children = [new UIText("Slide 1")] },
                new Div { Style = "height: 160px;", Children = [new UIText("Slide 2")] },
                new Div { Style = "height: 160px;", Children = [new UIText("Slide 3")] },
            ],
        };
        host.Mount(new Div { Style = "width: 400px; padding: 16px;", Children = [pager] });

        var viewport = host.FindBySlot("arc-mobile-carousel-viewport")!;
        var vpPt = viewport.BoundingRect.Center;
        int pagerBuilds = pager.BuildCount;

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Down, AwAUI.Platform.PointerType.Touch, 2,
            vpPt, AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(500)));
        for (int i = 1; i <= 20; i++)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Move, AwAUI.Platform.PointerType.Touch, 2,
                new Point(vpPt.X - i * 4f, vpPt.Y), AwAUI.Platform.PointerButtons.None, AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(500 + i * 16)));
            host.Frame();
        }
        Assert.Equal(pagerBuilds, pager.BuildCount);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Up, AwAUI.Platform.PointerType.Touch, 2,
            new Point(vpPt.X - 80f, vpPt.Y), AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.None,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(900)));
        host.Frame();
        Assert.Equal(1, pageIdx);

        // 3. Sheet: 20 vertical grabber drag moves -> 0 VDOM rebuilds, snaps to taller detent on release
        int activeDetent = 0;
        var sheet = new Sheet
        {
            DefaultOpen = true,
            Title = "Options",
            Detents = [0.4, 0.85],
            ActiveDetentIndexChanged = idx => activeDetent = idx,
            Children = [new Div { Style = "height: 120px;", Children = [new UIText("Sheet body")] }],
        };
        host.Mount(sheet);

        var grabber = host.FindBySlot("arc-mobile-sheet-grabber")!;
        var grabPt = grabber.BoundingRect.Center;
        int sheetBuilds = sheet.BuildCount;

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Down, AwAUI.Platform.PointerType.Touch, 3,
            grabPt, AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.Left,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(1000)));
        for (int i = 1; i <= 20; i++)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Move, AwAUI.Platform.PointerType.Touch, 3,
                new Point(grabPt.X, grabPt.Y - i * 8f), AwAUI.Platform.PointerButtons.None, AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(1000 + i * 16)));
            host.Frame();
        }
        Assert.Equal(sheetBuilds, sheet.BuildCount);

        host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
            AwAUI.Platform.RawPointerEventType.Up, AwAUI.Platform.PointerType.Touch, 3,
            new Point(grabPt.X, grabPt.Y - 160f), AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.None,
            AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(1400)));
        host.Frame();
        Assert.Equal(1, activeDetent);
    }

    [Fact]
    public void MobileGestures_RemainingEightControls_ZeroRebuildsDuringDrag_AndWheelPickerMomentumSettle()
    {
        using var host = new BlocksAndMobileHost(430f, 840f);
        long tMs = 16;

        void Drag(int pointerId, Point from, float totalDx, float totalDy, int steps, int stepMs = 16, Action? afterDown = null, Action? beforeUp = null)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Down, AwAUI.Platform.PointerType.Touch, pointerId,
                from, AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(tMs)));
            host.Frame();
            afterDown?.Invoke();
            for (int i = 1; i <= steps; i++)
            {
                tMs += stepMs;
                float frac = (float)i / steps;
                host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                    AwAUI.Platform.RawPointerEventType.Move, AwAUI.Platform.PointerType.Touch, pointerId,
                    new Point(from.X + totalDx * frac, from.Y + totalDy * frac),
                    AwAUI.Platform.PointerButtons.None, AwAUI.Platform.PointerButtons.Left,
                    AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(tMs)));
                host.Frame();
            }
            beforeUp?.Invoke();
            tMs += stepMs;
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Up, AwAUI.Platform.PointerType.Touch, pointerId,
                new Point(from.X + totalDx, from.Y + totalDy),
                AwAUI.Platform.PointerButtons.Left, AwAUI.Platform.PointerButtons.None,
                AwAUI.Platform.KeyModifiers.None, TimeSpan.FromMilliseconds(tMs)));
            host.Frame();
        }

        // 1. PullToRefresh: 20 moves within Pulling phase -> 0 per-pixel rebuilds (at most 1 discrete Idle->Pulling phase change)
        int refreshed = 0;
        var ptr = new PullToRefresh
        {
            PullThreshold = 80,
            OnRefresh = () => refreshed++,
            Children = [new Div { Style = "height: 240px;", Children = [new UIText("Feed")] }],
        };
        host.Mount(new Div { Style = "width: 400px;", Children = [ptr] });
        var ptrRect = host.FindBySlot("arc-mobile-pull-to-refresh")!.GetBoundingClientRect();
        int ptrBuildsAfterStart = 0;
        Drag(10, new Point(ptrRect.Center.X, ptrRect.Top + 40f), 0f, 45f, steps: 20,
            afterDown: () => ptrBuildsAfterStart = ptr.BuildCount,
            beforeUp: () => Assert.True(ptr.BuildCount <= ptrBuildsAfterStart + 1,
                $"Expected at most 1 discrete phase build during 20 PullToRefresh moves, got {ptr.BuildCount - ptrBuildsAfterStart}."));
        Assert.Equal(0, refreshed);

        // 2. NavigationStack: 20 left-edge swipe-back moves -> 0 rebuilds during move + spring snap-back with 0 per-frame rebuilds
        var navStack = new MobileNavigationStack
        {
            Root = new Page { Title = "Root", Children = [new UIText("Root page")] },
        };
        host.Mount(navStack);
        navStack.Push(new Page { Title = "Child", Children = [new UIText("Child page")] });
        host.Frame();
        var navRect = host.FindBySlot("arc-mobile-navigation-stack")!.GetBoundingClientRect();
        int navBuildsAfterDown = 0;
        Drag(11, new Point(navRect.Left + 8f, navRect.Center.Y), 72f, 0f, steps: 20, stepMs: 24,
            afterDown: () => navBuildsAfterDown = navStack.BuildCount,
            beforeUp: () => Assert.Equal(navBuildsAfterDown, navStack.BuildCount));
        Assert.Equal(2, navStack.Depth);
        int navBuildsBeforeSpring = navStack.BuildCount;
        for (int f = 0; f < 10; f++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(navBuildsBeforeSpring, navStack.BuildCount);
        host.Clock.Advance(TimeSpan.FromMilliseconds(1000));
        host.Frame();
        Assert.False(navStack.IsAnimating);

        // 3. SideDrawer: 20 leftward closing drag moves -> 0 rebuilds during drag, closes past threshold
        bool drawerOpen = true;
        var drawer = new SideDrawer
        {
            DefaultOpen = true,
            OpenChanged = v => drawerOpen = v,
            DrawerContent = new Div { Class = "p-4", Children = [new UIText("Drawer")] },
            Children = [new Div { Class = "p-4", Children = [new UIText("Main")] }],
        };
        host.Mount(drawer);
        var panelRect = host.FindBySlot("arc-mobile-side-drawer-panel")!.GetBoundingClientRect();
        int drawerBuilds = drawer.BuildCount;
        Drag(12, panelRect.Center, -120f, 0f, steps: 20,
            beforeUp: () => Assert.Equal(drawerBuilds, drawer.BuildCount));
        Assert.False(drawerOpen);

        // 4. ModalPage: 20 downward grabber drag moves -> 0 rebuilds during drag, dismisses past threshold
        bool modalOpen = true;
        var modal = new ModalPage
        {
            DefaultOpen = true,
            Title = "Details",
            OpenChanged = v => modalOpen = v,
            Children = [new Div { Class = "p-4", Children = [new UIText("Body")] }],
        };
        host.Mount(modal);
        var modalGrab = host.FindBySlot("arc-mobile-modal-page-grabber")!.GetBoundingClientRect();
        int modalBuilds = modal.BuildCount;
        Drag(13, modalGrab.Center, 0f, 140f, steps: 20,
            beforeUp: () => Assert.Equal(modalBuilds, modal.BuildCount));
        Assert.False(modalOpen);

        // 5. BannerNotification: 20 upward swipe moves -> 0 rebuilds during drag, dismisses past threshold
        int bannerDismissed = 0;
        var banner = new BannerNotification
        {
            DefaultOpen = true,
            Title = "Synced",
            Message = "Draft saved",
            OnDismiss = () => bannerDismissed++,
        };
        host.Mount(new Div { Class = "p-4", Children = [banner] });
        var bannerRect = host.FindBySlot("arc-mobile-banner-card")!.GetBoundingClientRect();
        int bannerBuilds = banner.BuildCount;
        Drag(14, bannerRect.Center, 0f, -60f, steps: 20,
            beforeUp: () => Assert.Equal(bannerBuilds, banner.BuildCount));
        Assert.Equal(1, bannerDismissed);

        // 6. MobileToast: 20 horizontal swipe moves -> 0 rebuilds during drag, dismisses past threshold
        int toastDismissed = 0;
        var mobileToast = new MobileToast
        {
            DefaultOpen = true,
            Message = "Copied link",
            OnDismiss = () => toastDismissed++,
        };
        host.Mount(new Div { Class = "p-4", Children = [mobileToast] });
        var pillRect = host.FindBySlot("arc-mobile-toast-pill")!.GetBoundingClientRect();
        int toastBuilds = mobileToast.BuildCount;
        Drag(15, pillRect.Center, 96f, 0f, steps: 20,
            beforeUp: () => Assert.Equal(toastBuilds, mobileToast.BuildCount));
        Assert.Equal(1, toastDismissed);

        // 7. TouchSlider (uncontrolled without ValueChanged/ShowValue): 20 moves -> 0 rebuilds during drag
        var slider = new TouchSlider
        {
            Min = 0,
            Max = 100,
            Step = 1,
            DefaultValue = 25,
            ShowValue = false,
        };
        host.Mount(new Div { Style = "width: 360px; padding: 16px;", Children = [slider] });
        var sliderCtrl = host.FindBySlot("arc-mobile-touch-slider-control")!;
        var sliderTrack = host.FindBySlot("arc-mobile-touch-slider-track")!;
        var sliderRect = sliderTrack.GetBoundingClientRect();
        int sliderBuilds = slider.BuildCount;
        Drag(16, new Point(sliderRect.Left + sliderRect.Width * 0.25f, sliderRect.Center.Y),
            sliderRect.Width * 0.5f, 0f, steps: 20,
            beforeUp: () => Assert.Equal(sliderBuilds, slider.BuildCount));
        Assert.Equal("75", sliderCtrl.GetAttribute("aria-valuenow"));

        // 8. WheelPicker: continuous sub-step drag -> 0 rebuilds; fast flick projects momentum & springs smoothly with 0 per-frame rebuilds
        int selectedWheel = 2;
        var wheel = new WheelPicker
        {
            Items = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct"],
            DefaultSelectedIndex = 2,
            SelectedIndexChanged = idx => selectedWheel = idx,
        };
        host.Mount(new Div { Style = "width: 240px; padding: 16px;", Children = [wheel] });
        var wheelEl = host.FindBySlot("arc-mobile-wheel-picker")!;
        var wheelRect = wheelEl.GetBoundingClientRect();

        // Sub-step drag (20px < 40px row height): 15 moves -> 0 VDOM rebuilds
        int wheelBuildsSubStep = wheel.BuildCount;
        Drag(17, wheelRect.Center, 0f, -20f, steps: 15, stepMs: 24,
            beforeUp: () => Assert.Equal(wheelBuildsSubStep, wheel.BuildCount));
        // Spring snaps residual sub-step offset back to 0 with 0 per-frame rebuilds
        int wheelBuildsSpring = wheel.BuildCount;
        Assert.True(wheel.IsAnimating, "Expected WheelPicker residual offset spring settle after release.");
        for (int f = 0; f < 10; f++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(wheelBuildsSpring, wheel.BuildCount);
        host.Clock.Advance(TimeSpan.FromMilliseconds(1000));
        host.Frame();
        Assert.False(wheel.IsAnimating);

        // Fast upward flick -> projects forward across multiple rows
        Drag(18, wheelRect.Center, 0f, -90f, steps: 4, stepMs: 8);
        host.Clock.Advance(TimeSpan.FromMilliseconds(1000));
        host.Frame();
        Assert.True(selectedWheel > 3, $"Expected fast upward flick to project past index 3, got {selectedWheel}.");
        Assert.False(wheel.IsAnimating);
    }

    [Fact]
    public void Mobile_drag_containers_do_not_swallow_child_clicks_and_pull_to_refresh_preserves_page_scroll()
    {
        using var host = new BlocksAndMobileHost(390f, 600f);

        void TouchTap(long pointerId, Point point)
        {
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Down,
                AwAUI.Platform.PointerType.Touch,
                pointerId,
                point,
                AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.KeyModifiers.None,
                TimeSpan.FromMilliseconds(10)));
            host.Root.Input.DispatchPointer(new AwAUI.Platform.RawPointerEvent(
                AwAUI.Platform.RawPointerEventType.Up,
                AwAUI.Platform.PointerType.Touch,
                pointerId,
                point,
                AwAUI.Platform.PointerButtons.Left,
                AwAUI.Platform.PointerButtons.None,
                AwAUI.Platform.KeyModifiers.None,
                TimeSpan.FromMilliseconds(30)));
            host.Frame();
        }

        // 1. PullToRefresh inside a scrollable Page must not collapse overflow or swallow child ListItem clicks
        int itemClicks = 0;
        var rows = new NodeList();
        for (int i = 0; i < 16; i++)
        {
            int idx = i;
            rows.Add(new ListItem
            {
                Title = "Row " + idx,
                ShowChevron = true,
                OnClick = _ => itemClicks++,
            });
        }
        host.Mount(new Page
        {
            Title = "Account",
            Scrollable = true,
            Children =
            [
                new PullToRefresh
                {
                    Children = [new Div { Class = "flex flex-col gap-2 p-3", Children = rows }],
                },
            ],
        });

        var pageBody = host.FindBySlot("arc-mobile-page-body")!;
        Assert.True(pageBody.ScrollController.MaxOffset.Y > 0, $"Expected PullToRefresh inside Page to remain scrollable, got MaxOffset.Y={pageBody.ScrollController.MaxOffset.Y}");

        var firstItem = host.FindBySlot("arc-mobile-list-item")!;
        TouchTap(101, firstItem.GetBoundingClientRect().Center);
        Assert.Equal(1, itemClicks);

        // 2. SwipeableRow, CarouselPager, SideDrawer, BannerNotification, and Toast must allow tapping child buttons
        int swipeChildClicks = 0;
        int carouselChildClicks = 0;
        int drawerChildClicks = 0;
        int bannerActionClicks = 0;
        int toastActionClicks = 0;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-3 p-3",
            Children =
            [
                new SwipeableRow
                {
                    TrailingActions = [new SwipeRowAction("Delete", ArcIcons.Trash2, Destructive: true)],
                    Children = [new ListItem { Title = "Swipe Row", OnClick = _ => swipeChildClicks++ }],
                },
                new CarouselPager
                {
                    Items =
                    [
                        new MobileButton { Label = "Slide 1 Action", OnClick = _ => carouselChildClicks++ },
                        new MobileButton { Label = "Slide 2 Action" },
                    ],
                },
            ],
        });

        TouchTap(102, host.FindBySlot("arc-mobile-list-item")!.GetBoundingClientRect().Center);
        Assert.Equal(1, swipeChildClicks);

        TouchTap(103, host.FindBySlot("arc-mobile-button")!.GetBoundingClientRect().Center);
        Assert.Equal(1, carouselChildClicks);

        host.Mount(new SideDrawer
        {
            DefaultOpen = true,
            DrawerContent = new ListItem { Title = "Drawer Item", OnClick = _ => drawerChildClicks++ },
            Children = [new Div()],
        });
        TouchTap(104, host.FindBySlot("arc-mobile-list-item")!.GetBoundingClientRect().Center);
        Assert.Equal(1, drawerChildClicks);

        host.Mount(new BannerNotification
        {
            DefaultOpen = true,
            Title = "Update",
            ActionLabel = "Open",
            OnAction = () => bannerActionClicks++,
        });
        TouchTap(105, host.FindBySlot("arc-mobile-banner-action")!.GetBoundingClientRect().Center);
        Assert.Equal(1, bannerActionClicks);

        host.Mount(new MobileToast
        {
            DefaultOpen = true,
            Message = "Saved",
            ActionLabel = "Undo",
            OnAction = () => toastActionClicks++,
        });
        TouchTap(106, host.FindBySlot("arc-mobile-toast-action")!.GetBoundingClientRect().Center);
        Assert.Equal(1, toastActionClicks);
    }
}
