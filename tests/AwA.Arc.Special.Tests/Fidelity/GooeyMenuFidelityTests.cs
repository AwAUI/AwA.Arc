using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Input;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class GooeyMenuFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static IReadOnlyList<GooeyMenuItem> ThreeItems() =>
    [
        new GooeyMenuItem { Id = "note", Label = "Note", Glyph = ArcIcons.FileText, Shortcut = "n" },
        new GooeyMenuItem { Id = "photo", Label = "Photo", Glyph = ArcIcons.Camera, Shortcut = "p" },
        new GooeyMenuItem { Id = "voice", Label = "Voice memo", Glyph = ArcIcons.Mic, Shortcut = "v" },
    ];

    private static IReadOnlyList<GooeyMenuItem> PreviewItems() =>
    [
        new GooeyMenuItem { Id = "note", Label = "New note", Glyph = ArcIcons.FilePlus, Shortcut = "N" },
        new GooeyMenuItem { Id = "upload", Label = "Upload file", Glyph = ArcIcons.Upload, Shortcut = "U" },
        new GooeyMenuItem { Id = "share", Label = "Share link", Glyph = ArcIcons.Share2, Shortcut = "S" },
        new GooeyMenuItem { Id = "delete", Label = "Delete draft", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true },
    ];

    // ---- Analytical metaball math ----------------------------------------------------------------------------------

    [Fact]
    public void GooeyMenu_MetaballBridge_NarrowsSmoothlyPinchesOffCleanlyAndIsRotationallyInvariant()
    {
        const double r1 = 28.0;
        const double r2 = 22.4;
        const double gap = 14.0;
        double reach = GooeyMenuMetaball.BridgeReach(r1, r2, gap);

        // Cleanly separated at the 14px rest gap, yet reachable when a hovered bubble swells 12% (~11.3px gap).
        Assert.True(reach < gap, $"Expected reach ({reach:F2}) < gap ({gap})");
        Assert.True(reach > 11.35, $"Expected reach ({reach:F2}) > 11.35 for +12% hover swell bridge");

        // Concentric / contained circle produces no bridge.
        Assert.False(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point(3, 0), r2, reach, out _));

        // Overlapping circles produce a smooth thick liquid fillet.
        Assert.True(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point(30, 0), r2, reach, out var overlap));
        Assert.True(overlap.WaistHalfWidth > 10.0);
        Assert.Equal(0.0, overlap.SeparationRatio);

        // As circles pull apart from touching to just before snap-off, waist thins monotonically without crossing 0.
        double previousWaist = double.PositiveInfinity;
        double sumR = r1 + r2;
        for (int step = 0; step <= 18; step++)
        {
            double frac = step / 20.0;
            double dist = sumR + reach * frac;
            Assert.True(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point((float)dist, 0), r2, reach, out var bridge));
            Assert.True(bridge.WaistHalfWidth > 0.0);
            Assert.True(bridge.WaistHalfWidth < previousWaist);
            previousWaist = bridge.WaistHalfWidth;
        }

        // Right before snap-off, neck is pinched very thin; at or past threshold, it snaps cleanly.
        Assert.True(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point((float)(sumR + reach * 0.96), 0), r2, reach, out var nearSnap));
        Assert.True(nearSnap.WaistHalfWidth < 1.5);
        Assert.False(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point((float)(sumR + reach), 0), r2, reach, out _));
        Assert.False(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point((float)(sumR + gap), 0), r2, reach, out _));

        // Rotational invariance across all 4 cardinal directions.
        const float d = 55f;
        const double invReach = 12.8;
        Assert.True(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point(0, -d), r2, invReach, out var up));
        Assert.True(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point(0, d), r2, invReach, out var down));
        Assert.True(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point(-d, 0), r2, invReach, out var left));
        Assert.True(GooeyMenuMetaball.TryComputeBridge(new Point(0, 0), r1, new Point(d, 0), r2, invReach, out var right));

        Assert.InRange(down.WaistHalfWidth, up.WaistHalfWidth - 1e-6, up.WaistHalfWidth + 1e-6);
        Assert.InRange(left.WaistHalfWidth, up.WaistHalfWidth - 1e-6, up.WaistHalfWidth + 1e-6);
        Assert.InRange(right.WaistHalfWidth, up.WaistHalfWidth - 1e-6, up.WaistHalfWidth + 1e-6);
    }

    // ---- Footprint and directional layout --------------------------------------------------------------------------

    [Fact]
    public void GooeyMenu_FootprintAndDirections_PlaceFirstBubbleNearestTriggerAt80PercentSize()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        var openEvents = new List<bool>();
        var dirState = new State<GooeyMenuDirection>(GooeyMenuDirection.Up);
        GooeyMenu? menuRef = null;

        host.Mount(() =>
        {
            var m = new GooeyMenu
            {
                Items = ThreeItems(),
                Direction = dirState.Value,
                LabelSide = GooeyMenuLabelSide.Start,
                Label = "Create",
                OnOpenChange = v => openEvents.Add(v),
            };
            menuRef ??= m;
            return new Div { Style = "padding: 280px;", Children = [m] };
        });

        var rootEl = host.FindBySlot("arc-gooey-menu")!;
        var rect = rootEl.GetBoundingClientRect();
        Assert.InRange(rect.Width, 55.5f, 56.5f);
        Assert.InRange(rect.Height, 55.5f, 56.5f);
        Assert.False(menuRef!.CurrentIsOpen);
        Assert.Equal(0.0, menuRef.TriggerRotation);
        Assert.Empty(host.FindAllBySlot("arc-gooey-menu-item"));

        menuRef.Open();
        host.Frame();
        Assert.True(menuRef.CurrentIsOpen);
        Assert.Equal(45.0, menuRef.TriggerRotation);
        Assert.InRange(rootEl.GetBoundingClientRect().Width, 55.5f, 56.5f);
        Assert.InRange(rootEl.GetBoundingClientRect().Height, 55.5f, 56.5f);

        // Up: first bubble at triggerY - (28 + 14 + 22.4) = 28 - 64.4 = -36.4, radius = 22.4.
        Assert.InRange(menuRef.BubbleRadius(0), 22.35, 22.45);
        Assert.InRange(menuRef.BubbleCenter(0).X, 27.99f, 28.01f);
        Assert.InRange(menuRef.BubbleCenter(0).Y, (float)(28.0 - 64.4) - 0.1f, (float)(28.0 - 64.4) + 0.1f);
        Assert.True(menuRef.BubbleCenter(1).Y < menuRef.BubbleCenter(0).Y);
        Assert.True(menuRef.BubbleCenter(2).Y < menuRef.BubbleCenter(1).Y);

        dirState.Value = GooeyMenuDirection.Down;
        host.Frame();
        Assert.InRange(menuRef.BubbleCenter(0).Y, (float)(28.0 + 64.4) - 0.1f, (float)(28.0 + 64.4) + 0.1f);
        Assert.True(menuRef.BubbleCenter(2).Y > menuRef.BubbleCenter(1).Y);

        dirState.Value = GooeyMenuDirection.Left;
        host.Frame();
        Assert.InRange(menuRef.BubbleCenter(0).X, (float)(28.0 - 64.4) - 0.1f, (float)(28.0 - 64.4) + 0.1f);
        Assert.InRange(menuRef.BubbleCenter(0).Y, 27.99f, 28.01f);
        Assert.True(menuRef.BubbleCenter(2).X < menuRef.BubbleCenter(1).X);

        dirState.Value = GooeyMenuDirection.Right;
        host.Frame();
        Assert.InRange(menuRef.BubbleCenter(0).X, (float)(28.0 + 64.4) - 0.1f, (float)(28.0 + 64.4) + 0.1f);
        Assert.True(menuRef.BubbleCenter(2).X > menuRef.BubbleCenter(1).X);

        menuRef.Toggle();
        host.Frame();
        Assert.False(menuRef.CurrentIsOpen);
        Assert.Equal(0.0, menuRef.TriggerRotation);
        Assert.Equal(new[] { true, false }, openEvents);
        Assert.Empty(host.Diagnostics);
    }

    // ---- Pointer interaction, commands, label clicks, outside dismissal --------------------------------------------

    [Fact]
    public void GooeyMenu_PointerInteraction_ClickTriggerBubbleLabelCommandAndOutsideDismissal()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        object? commandParam = null;
        var items = new List<GooeyMenuItem>(ThreeItems());
        items[1].CommandParameter = "cam-1";
        items[1].Command = new RelayCommandProbe(p => commandParam = p);

        GooeyMenuItem? invokedItem = null;
        int invokedIdx = -1;
        var closeOutside = new State<bool>(true);
        GooeyMenu? menuRef = null;

        host.Mount(() =>
        {
            var m = new GooeyMenu
            {
                Items = items,
                Direction = GooeyMenuDirection.Up,
                LabelSide = GooeyMenuLabelSide.Start,
                CloseOnOutsideClick = closeOutside.Value,
                OnItemInvoked = (item, idx) =>
                {
                    invokedItem = item;
                    invokedIdx = idx;
                },
            };
            menuRef ??= m;
            return new Div { Style = "padding: 280px;", Children = [m] };
        });

        // Click trigger to open
        host.Click(host.FindBySlot("arc-gooey-menu-trigger")!);
        Assert.True(menuRef!.CurrentIsOpen);

        // Click bubble 1 (Photo) -> invokes callback + ICommand and closes
        var bubbles = host.FindAllBySlot("arc-gooey-menu-item");
        Assert.Equal(3, bubbles.Count);
        host.Click(bubbles[1]);
        Assert.Same(items[1], invokedItem);
        Assert.Equal(1, invokedIdx);
        Assert.Equal("cam-1", commandParam);
        Assert.False(menuRef.CurrentIsOpen);

        // Open again and click vertical floating label pill 0 -> invokes Note!
        invokedItem = null;
        host.Click(host.FindBySlot("arc-gooey-menu-trigger")!);
        Assert.True(menuRef.CurrentIsOpen);
        var labels = host.FindAllBySlot("arc-gooey-menu-label");
        Assert.Equal(3, labels.Count);
        host.Click(labels[0]);
        Assert.Same(items[0], invokedItem);
        Assert.False(menuRef.CurrentIsOpen);

        // Outside click closes when CloseOnOutsideClick == true
        menuRef.Open();
        host.Frame();
        Assert.True(menuRef.CurrentIsOpen);
        host.PointerDown(new Point(20f, 20f));
        host.PointerUp(new Point(20f, 20f));
        Assert.False(menuRef.CurrentIsOpen);

        // Outside click leaves menu open when CloseOnOutsideClick == false
        closeOutside.Value = false;
        host.Frame();
        menuRef.Open();
        host.Frame();
        Assert.True(menuRef.CurrentIsOpen);
        host.PointerDown(new Point(20f, 20f));
        host.PointerUp(new Point(20f, 20f));
        Assert.True(menuRef.CurrentIsOpen);
        Assert.Empty(host.Diagnostics);
    }

    // ---- Hidden & disabled items + keyboard navigation -------------------------------------------------------------

    [Fact]
    public void GooeyMenu_HiddenAndDisabledItems_SkipInLayoutAndKeyboardNavigation()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        var items = new List<GooeyMenuItem>(ThreeItems())
        {
            new GooeyMenuItem { Id = "delete", Label = "Delete", Glyph = ArcIcons.Trash2, IsDanger = true },
        };
        items[1].IsVisible = false; // Photo hidden -> takes no slot
        items[2].IsEnabled = false; // Voice disabled -> keeps visible slot 1, inert

        var invoked = new List<GooeyMenuItem>();
        var menu = new GooeyMenu
        {
            Items = items,
            Direction = GooeyMenuDirection.Up,
            LabelSide = GooeyMenuLabelSide.Start,
            OnItemInvoked = (item, _) => invoked.Add(item),
        };
        host.Mount(new Div { Style = "padding: 280px;", Children = [menu] });

        Assert.Equal(3, menu.VisibleCount);
        menu.Open();
        host.Frame();

        // Clicking disabled Voice (visible slot 1) does nothing and leaves menu open
        var bubbles = host.FindAllBySlot("arc-gooey-menu-item");
        Assert.Equal(3, bubbles.Count);
        host.Click(bubbles[1]);
        Assert.Empty(invoked);
        Assert.True(menu.CurrentIsOpen);

        menu.Close();
        host.Frame();

        // Keyboard: Enter opens onto visible 0 (Note), ArrowUp skips disabled visible 1 -> visible 2 (Delete), Enter invokes
        var trigger = host.FindBySlot("arc-gooey-menu-trigger")!;
        host.KeyDown(trigger, "Enter");
        Assert.True(menu.CurrentIsOpen);
        Assert.Equal(0, menu.FocusedVisibleIndex);

        host.KeyDown(trigger, "ArrowUp");
        Assert.Equal(2, menu.FocusedVisibleIndex);

        host.KeyDown(trigger, "Enter");
        Assert.Single(invoked);
        Assert.Equal("delete", invoked[0].Id);
        Assert.False(menu.CurrentIsOpen);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GooeyMenu_KeyboardNavigation_OpensWrapsHomeEndShortcutsEscapeAndTab()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        var invoked = new List<string>();
        var menu = new GooeyMenu
        {
            Items = ThreeItems(),
            Direction = GooeyMenuDirection.Up,
            OnItemInvoked = (item, _) => invoked.Add(item.Id),
        };
        host.Mount(new Div { Style = "padding: 280px;", Children = [menu] });

        var trigger = host.FindBySlot("arc-gooey-menu-trigger")!;
        trigger.Focus();
        host.Frame();

        // ArrowUp on closed trigger opens onto first action
        host.KeyDown(trigger, "ArrowUp");
        Assert.True(menu.CurrentIsOpen);
        Assert.Equal(0, menu.FocusedVisibleIndex);

        // ArrowUp walks outward and wraps; ArrowDown wraps backward; Home/End jump
        host.KeyDown(trigger, "ArrowUp");
        Assert.Equal(1, menu.FocusedVisibleIndex);
        host.KeyDown(trigger, "End");
        Assert.Equal(2, menu.FocusedVisibleIndex);
        host.KeyDown(trigger, "ArrowUp");
        Assert.Equal(0, menu.FocusedVisibleIndex);
        host.KeyDown(trigger, "ArrowDown");
        Assert.Equal(2, menu.FocusedVisibleIndex);
        host.KeyDown(trigger, "Home");
        Assert.Equal(0, menu.FocusedVisibleIndex);

        // Escape closes and returns focus to trigger
        host.KeyDown(trigger, "Escape");
        Assert.False(menu.CurrentIsOpen);
        Assert.Equal(-1, menu.FocusedVisibleIndex);
        Assert.Same(trigger, host.Focused);

        // Space opens, shortcut "p" invokes Photo directly
        host.KeyDown(trigger, " ");
        Assert.True(menu.CurrentIsOpen);
        host.KeyDown(trigger, "p");
        Assert.Equal(new[] { "photo" }, invoked);
        Assert.False(menu.CurrentIsOpen);

        // Enter opens, Tab closes
        host.KeyDown(trigger, "Enter");
        Assert.True(menu.CurrentIsOpen);
        host.KeyDown(trigger, "Tab");
        Assert.False(menu.CurrentIsOpen);
        Assert.Empty(host.Diagnostics);
    }

    // ---- Label visibility rules ------------------------------------------------------------------------------------

    [Fact]
    public void GooeyMenu_LabelVisibility_VerticalShowsAllHorizontalShowsHoveredOrFocusedOnly()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        var dirState = new State<GooeyMenuDirection>(GooeyMenuDirection.Up);
        GooeyMenu? menuRef = null;
        host.Mount(() =>
        {
            var m = new GooeyMenu { Items = ThreeItems(), Direction = dirState.Value };
            menuRef ??= m;
            return new Div { Style = "padding: 280px;", Children = [m] };
        });

        menuRef!.Open();
        host.Frame();
        Assert.Equal(1.0, menuRef.LabelOpacity(0));
        Assert.Equal(1.0, menuRef.LabelOpacity(1));
        Assert.Equal(1.0, menuRef.LabelOpacity(2));

        // Switch to horizontal: labels hide until hovered or keyboard-focused
        dirState.Value = GooeyMenuDirection.Right;
        host.Frame();
        Assert.Equal(0.0, menuRef.LabelOpacity(0));
        Assert.Equal(0.0, menuRef.LabelOpacity(1));
        Assert.Equal(0.0, menuRef.LabelOpacity(2));

        var bubbles = host.FindAllBySlot("arc-gooey-menu-item");
        host.MoveTo(bubbles[1].GetBoundingClientRect().Center);
        Assert.Equal(0.0, menuRef.LabelOpacity(0));
        Assert.Equal(1.0, menuRef.LabelOpacity(1));
        Assert.Equal(0.0, menuRef.LabelOpacity(2));
        Assert.Empty(host.Diagnostics);
    }

    // ---- Full motion, hover swell, press dip, reverse close, zero DOM rebuilds -------------------------------------

    [Fact]
    public void GooeyMenu_FullMotion_BudsOutWithStaggerOvershootMetaballBridgesHoverSwellPressDipAndReverseClose()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var menu = new GooeyMenu
        {
            Items = ThreeItems(),
            Direction = GooeyMenuDirection.Up,
            LabelSide = GooeyMenuLabelSide.Start,
        };
        host.Mount(new Div { Style = "padding: 280px;", Children = [menu] });

        var surfaceBefore = host.FindBySlot("arc-gooey-menu-surface") as DrawingSurfaceElement;
        Assert.NotNull(surfaceBefore);

        menu.Open();
        host.Frame();

        // Mid-bud-out (~80ms): staggered travel (0 > 1 >= 2) and active metaball neck connecting budding bubbles
        for (int i = 0; i < 5; i++) host.AdvanceClock(16);
        Assert.True(menu.BubbleTravel(0) > menu.BubbleTravel(1),
            $"Expected stagger travel[0]={menu.BubbleTravel(0):F3} > travel[1]={menu.BubbleTravel(1):F3}");
        Assert.True(menu.BubbleTravel(1) >= menu.BubbleTravel(2));
        Assert.True(menu.HasActiveBridge, "Expected active analytical metaball bridge mid-bud-out");
        Assert.True(menu.TriggerRotation > 0.0 && menu.TriggerRotation < 45.0);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-gooey-menu-surface"));

        // Sample peak bounce overshoot (> 1.01) of bounce-0.32 spring on bubble 0
        double peakTravel = menu.BubbleTravel(0);
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
            peakTravel = Math.Max(peakTravel, menu.BubbleTravel(0));
        }
        Assert.True(peakTravel > 1.01, $"Expected bounce overshoot > 1.01, got {peakTravel:F4}");

        // Fully settled: cleanly pinched off (no bridge), rotation at 45 deg, timer asleep
        for (int i = 0; i < 120; i++) host.AdvanceClock(16);
        Assert.InRange(menu.BubbleTravel(2), 0.99, 1.01);
        Assert.InRange(menu.TriggerRotation, 44.9, 45.1);
        Assert.False(menu.HasActiveBridge, "Expected clean surface-tension pinch-off at 14px rest gap");
        Assert.False(menu.IsMotionRunning);

        // Hovering bubble 1 swells it 12% and creates an organic liquid bulge toward its neighbours
        var bubbles = host.FindAllBySlot("arc-gooey-menu-item");
        Point b1 = bubbles[1].GetBoundingClientRect().Center;
        host.MoveTo(b1);
        for (int i = 0; i < 38; i++) host.AdvanceClock(16);
        Assert.InRange(menu.BubbleRadius(1), 22.4 * 1.12 - 0.18, 22.4 * 1.12 + 0.18);
        Assert.True(menu.HasActiveBridge, "Expected +12% hover swell to bulge a metaball bridge toward neighbours");
        Assert.Same(surfaceBefore, host.FindBySlot("arc-gooey-menu-surface"));

        // Pressing bubble 1 dips its scale below 1.0
        host.PointerDown(b1);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(menu.BubbleRadius(1) < 22.4, $"Expected press dip radius < 22.4, got {menu.BubbleRadius(1):F2}");

        // Release off-target so menu stays open before testing reverse close
        host.PointerUp(new Point(20f, 20f));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(menu.CurrentIsOpen);

        // Closing pulls bubbles back in reverse order (outermost bubble 2 leads bubble 0) with active bridge mid-merge
        menu.Close();
        host.Frame();
        for (int i = 0; i < 4; i++) host.AdvanceClock(16);
        Assert.True(menu.BubbleTravel(2) < menu.BubbleTravel(0),
            $"Expected reverse-order close travel[2]={menu.BubbleTravel(2):F3} < travel[0]={menu.BubbleTravel(0):F3}");

        for (int i = 0; i < 8; i++) host.AdvanceClock(16);
        Assert.True(menu.HasActiveBridge, "Expected active metaball bridge during reverse liquid merge");

        for (int i = 0; i < 120; i++) host.AdvanceClock(16);
        Assert.InRange(menu.BubbleTravel(0), -0.005, 0.005);
        Assert.InRange(menu.TriggerRotation, -0.05, 0.05);
        Assert.False(menu.HasActiveBridge);
        Assert.False(menu.IsMotionRunning);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-gooey-menu-surface"));
        Assert.Empty(host.Diagnostics);
    }

    // ---- Reduced motion --------------------------------------------------------------------------------------------

    [Fact]
    public void GooeyMenu_ReducedMotion_FadesInPlaceWithoutMetaballBridgesOrTravel()
    {
        using var host = new SpecialTestHost(width: 640f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        var menu = new GooeyMenu { Items = ThreeItems(), Direction = GooeyMenuDirection.Up };
        host.Mount(new Div { Style = "padding: 280px;", Children = [menu] });

        menu.Open();
        host.Frame();
        for (int i = 0; i < 4; i++) host.AdvanceClock(16);

        Assert.Equal(1.0, menu.BubbleTravel(0));
        Assert.Equal(1.0, menu.BubbleTravel(2));
        Assert.True(menu.BubbleOpacity(0) > 0.0 && menu.BubbleOpacity(0) < 1.0);
        Assert.False(menu.HasActiveBridge);
        Assert.Equal(45.0, menu.TriggerRotation);

        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, menu.BubbleOpacity(2));
        Assert.Empty(host.Diagnostics);
    }

    // ---- 2x Retina Real-Font Visual Verification -------------------------------------------------------------------

    [Fact]
    public void GooeyMenu_VisualShots_RenderDefaultInteractiveAndDarkAt2xRetina()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode: Official ArcGallery Preview (closed + expanded Up with floating label pills & shortcuts)
        RenderVisualShot(
            Path.Combine(ShotDir, "GooeyMenu_default.png"),
            width: 900f,
            height: 492f,
            appearance: ArcAppearance.Light,
            rootNode: BuildDefaultGalleryScene(isDark: false));

        // 2. Interactive Light Mode: Mid-bud-out metaball bridges, +12% hover swell bulge + tooltip, keyboard focus ring, disabled item
        GooeyMenu? budMenu = null;
        GooeyMenu? hoverMenu = null;
        GooeyMenu? focusMenu = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "GooeyMenu_interactive.png"),
            width: 860f,
            height: 520f,
            appearance: ArcAppearance.Light,
            rootNode: BuildInteractiveScene(out budMenu, out hoverMenu, out focusMenu),
            interact: (root, clock, runFrames) =>
            {
                // Order animations longest-to-shortest on the shared clock so Card 3 & Card 2 are settled while
                // Card 1 is captured right in mid-bud-out with visible analytical cubic-Bezier metaball necks.

                // Card 3: Keyboard focus on satellite bubble 1 (ArrowRight -> 0 -> ArrowRight -> 1)
                var triggers = FindAllBySlot(root.RootElement!, "arc-gooey-menu-trigger");
                var focusTrigger = triggers[2];
                focusTrigger.Focus();
                runFrames();
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(10), "ArrowRight"));
                runFrames();
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(30), "ArrowRight"));
                runFrames();
                for (int i = 0; i < 60; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Card 2: Hover bubble 1 (+12% swell -> organic metaball bulge + floating horizontal tooltip pill above bubble)
                var hoverItems = FindAllBySlot(root.RootElement!, "arc-gooey-menu-item");
                Element? hoverTarget = null;
                foreach (var el in hoverItems)
                {
                    if (string.Equals(el.GetAttribute("data-item-id"), "hover-upload", StringComparison.Ordinal))
                    {
                        hoverTarget = el;
                        break;
                    }
                }
                Assert.NotNull(hoverTarget);
                var pt = hoverTarget!.GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(1000)));
                runFrames();
                for (int i = 0; i < 24; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Card 1: Open mid-bud-out so analytical cubic-Bezier metaball necks visibly connect trigger & bubbles
                budMenu!.Open();
                runFrames();
                for (int i = 0; i < 9; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                Assert.True(budMenu.HasActiveBridge, "Expected visible metaball bridges in mid-bud-out shot");
                Assert.True(hoverMenu!.HasActiveBridge, "Expected visible hover-swell metaball bulge in interactive shot");
                Assert.Equal(1, focusMenu!.FocusedVisibleIndex);
            });

        // 3. Dark Mode: Official Preview expanded + mid-flight metaball bridges + Cobalt accent
        GooeyMenu? darkBudMenu = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "GooeyMenu_dark.png"),
            width: 900f,
            height: 460f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildDarkScene(out darkBudMenu),
            interact: (_, clock, runFrames) =>
            {
                darkBudMenu!.Open();
                runFrames();
                for (int i = 0; i < 8; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                Assert.True(darkBudMenu.HasActiveBridge);
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "GooeyMenu_default.png")).Length > 2000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "GooeyMenu_interactive.png")).Length > 2000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "GooeyMenu_dark.png")).Length > 2000);
    }

    private static Node BuildDefaultGalleryScene(bool isDark)
    {
        var dirOptions = new SegmentedOption[]
        {
            new("up", "Up"),
            new("down", "Down"),
            new("left", "Left"),
            new("right", "Right"),
        };

        return new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Style = "gap: 14px;",
            Children =
            [
                new UIText(isDark ? "GooeyMenu — Official ArcGallery Preview (Dark)" : "GooeyMenu — Official ArcGallery Preview (Light)")
                {
                    Class = "text-sm font-medium text-foreground",
                },
                new Div
                {
                    Class = "grid grid-cols-2 w-full",
                    Style = "gap: 16px;",
                    Children =
                    [
                        // Left card: Expanded Preview (Up, LabelSide.Start, Size 54, Gap 14)
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap: 10px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "relative rounded-surface border border-border bg-surface-muted",
                                    Style = "height: 350px; overflow: visible;",
                                    Children =
                                    [
                                        BuildStatusPill(ArcIcons.Sparkles, "Open the menu or press N, U, S, D"),
                                        new Div
                                        {
                                            Class = "absolute",
                                            Style = "right: 32px; bottom: 22px;",
                                            Children =
                                            [
                                                new GooeyMenu
                                                {
                                                    Label = "Quick actions",
                                                    Direction = GooeyMenuDirection.Up,
                                                    LabelSide = GooeyMenuLabelSide.Start,
                                                    Size = 54f,
                                                    Gap = 14f,
                                                    DefaultOpen = true,
                                                    CloseOnOutsideClick = false,
                                                    Items = PreviewItems(),
                                                },
                                            ],
                                        },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex items-center",
                                    Style = "gap: 10px;",
                                    Children =
                                    [
                                        new ArcSegmentedControl { Options = dirOptions, Value = "up" },
                                        new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("Close menu")] },
                                    ],
                                },
                            ],
                        },
                        // Right card: Closed Preview + Down/End variant
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap: 10px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "relative rounded-surface border border-border bg-surface-muted",
                                    Style = "height: 350px; overflow: visible;",
                                    Children =
                                    [
                                        BuildStatusPill(ArcIcons.FilePlus, "Invoked: New note (N)"),
                                        new Div
                                        {
                                            Class = "absolute",
                                            Style = "left: 32px; top: 68px;",
                                            Children =
                                            [
                                                new GooeyMenu
                                                {
                                                    Label = "Down actions",
                                                    Direction = GooeyMenuDirection.Down,
                                                    LabelSide = GooeyMenuLabelSide.End,
                                                    Size = 52f,
                                                    Gap = 14f,
                                                    DefaultOpen = true,
                                                    CloseOnOutsideClick = false,
                                                    Items = ThreeItems(),
                                                },
                                            ],
                                        },
                                        new Div
                                        {
                                            Class = "absolute",
                                            Style = "right: 32px; bottom: 22px;",
                                            Children =
                                            [
                                                new GooeyMenu
                                                {
                                                    Label = "Collapsed trigger",
                                                    Direction = GooeyMenuDirection.Up,
                                                    LabelSide = GooeyMenuLabelSide.Start,
                                                    Size = 54f,
                                                    Gap = 14f,
                                                    Items = PreviewItems(),
                                                },
                                            ],
                                        },
                                    ],
                                },
                                new UIText("Down · LabelSide.End (left) and resting collapsed + trigger (right)")
                                {
                                    Class = "text-xs text-muted",
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildInteractiveScene(out GooeyMenu budMenu, out GooeyMenu hoverMenu, out GooeyMenu focusMenu)
    {
        var cobalt = ArcPalette.Resolve(ArcAccentPreset.Blue, isDark: false);

        budMenu = new GooeyMenu
        {
            Label = "Budding menu",
            Direction = GooeyMenuDirection.Right,
            Size = 56f,
            Gap = 14f,
            CloseOnOutsideClick = false,
            Items = PreviewItems(),
        };

        hoverMenu = new GooeyMenu
        {
            Label = "Hover swell menu",
            Direction = GooeyMenuDirection.Right,
            Size = 56f,
            Gap = 14f,
            DefaultOpen = true,
            CloseOnOutsideClick = false,
            Items =
            [
                new GooeyMenuItem { Id = "hover-note", Label = "New note", Glyph = ArcIcons.FilePlus, Shortcut = "N" },
                new GooeyMenuItem { Id = "hover-upload", Label = "Upload file", Glyph = ArcIcons.Upload, Shortcut = "U" },
                new GooeyMenuItem { Id = "hover-share", Label = "Share link", Glyph = ArcIcons.Share2, Shortcut = "S" },
                new GooeyMenuItem { Id = "hover-delete", Label = "Delete draft", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true },
            ],
        };

        focusMenu = new GooeyMenu
        {
            Label = "Keyboard focus menu",
            Direction = GooeyMenuDirection.Right,
            Size = 54f,
            Gap = 14f,
            CloseOnOutsideClick = false,
            LiquidColor = cobalt.Accent,
            LiquidForeground = cobalt.AccentForeground,
            Items =
            [
                new GooeyMenuItem { Id = "k-note", Label = "Note", Glyph = ArcIcons.FileText, Shortcut = "N" },
                new GooeyMenuItem { Id = "k-photo", Label = "Photo", Glyph = ArcIcons.Camera, Shortcut = "P" },
                new GooeyMenuItem { Id = "k-voice", Label = "Voice memo", Glyph = ArcIcons.Mic, Shortcut = "V" },
                new GooeyMenuItem { Id = "k-lock", Label = "Locked", Glyph = ArcIcons.Lock, Shortcut = "L", IsEnabled = false },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Style = "gap: 16px;",
            Children =
            [
                new UIText("GooeyMenu — Live Metaball Bridges, +12% Hover Swell Bulge & Keyboard Focus Ring")
                {
                    Class = "text-sm font-medium text-foreground",
                },
                BuildInteractiveRow("1. Mid-bud-out staggered spring (analytical cubic-Bezier metaball necks)", budMenu, heightPx: 120),
                BuildInteractiveRow("2. Hovered bubble (+12% swell -> organic metaball bulge + floating pill above)", hoverMenu, heightPx: 144),
                BuildInteractiveRow("3. Keyboard focus ring + Cobalt accent + disabled bubble (42% glyph alpha)", focusMenu, heightPx: 144),
            ],
        };
    }

    private static Node BuildInteractiveRow(string caption, GooeyMenu menu, int heightPx)
    {
        return new Div
        {
            Class = "relative flex flex-col rounded-panel border border-border-subtle bg-surface-muted px-6 py-4",
            Style = $"height: {heightPx}px; overflow: visible;",
            Children =
            [
                new UIText(caption) { Class = "text-xs font-medium text-muted" },
                new Div
                {
                    Class = "absolute",
                    Style = "left: 36px; bottom: 20px;",
                    Children = [menu],
                },
            ],
        };
    }

    private static Node BuildDarkScene(out GooeyMenu darkBudMenu)
    {
        var cobaltDark = ArcPalette.Resolve(ArcAccentPreset.Blue, isDark: true);

        darkBudMenu = new GooeyMenu
        {
            Label = "Dark budding menu",
            Direction = GooeyMenuDirection.Right,
            Size = 56f,
            Gap = 14f,
            CloseOnOutsideClick = false,
            LiquidColor = cobaltDark.Accent,
            LiquidForeground = cobaltDark.AccentForeground,
            Items = ThreeItems(),
        };

        return new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Style = "gap: 14px;",
            Children =
            [
                new UIText("GooeyMenu — Dark Mode (Floating Pills, Danger Ink & Cobalt Metaball Bridges)")
                {
                    Class = "text-sm font-medium text-foreground",
                },
                new Div
                {
                    Class = "grid grid-cols-2 w-full",
                    Style = "gap: 16px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "relative rounded-surface border border-border bg-surface-muted",
                            Style = "height: 365px; overflow: visible;",
                            Children =
                            [
                                BuildStatusPill(ArcIcons.Sparkles, "Open the menu or press N, U, S, D"),
                                new Div
                                {
                                    Class = "absolute",
                                    Style = "right: 34px; bottom: 22px;",
                                    Children =
                                    [
                                        new GooeyMenu
                                        {
                                            Label = "Quick actions",
                                            Direction = GooeyMenuDirection.Up,
                                            LabelSide = GooeyMenuLabelSide.Start,
                                            Size = 54f,
                                            Gap = 14f,
                                            DefaultOpen = true,
                                            CloseOnOutsideClick = false,
                                            Items = PreviewItems(),
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap: 14px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "relative rounded-surface border border-border bg-surface-muted p-4",
                                    Style = "height: 175px; overflow: visible;",
                                    Children =
                                    [
                                        new UIText("Mid-bud-out metaball necks (Cobalt accent)") { Class = "text-xs font-medium text-muted" },
                                        new Div
                                        {
                                            Class = "absolute",
                                            Style = "left: 28px; bottom: 36px;",
                                            Children = [darkBudMenu],
                                        },
                                    ],
                                },
                                new Div
                                {
                                    Class = "relative rounded-surface border border-border bg-surface-muted p-4",
                                    Style = "height: 175px; overflow: visible;",
                                    Children =
                                    [
                                        new UIText("Horizontal expanded (Left) + disabled bubble") { Class = "text-xs font-medium text-muted" },
                                        new Div
                                        {
                                            Class = "absolute",
                                            Style = "right: 28px; bottom: 36px;",
                                            Children =
                                            [
                                                new GooeyMenu
                                                {
                                                    Label = "Left actions",
                                                    Direction = GooeyMenuDirection.Left,
                                                    Size = 52f,
                                                    Gap = 14f,
                                                    DefaultOpen = true,
                                                    CloseOnOutsideClick = false,
                                                    Items =
                                                    [
                                                        new GooeyMenuItem { Id = "d-note", Label = "Note", Glyph = ArcIcons.FileText, Shortcut = "N" },
                                                        new GooeyMenuItem { Id = "d-lock", Label = "Locked", Glyph = ArcIcons.Lock, IsEnabled = false },
                                                        new GooeyMenuItem { Id = "d-del", Label = "Delete", Glyph = ArcIcons.Trash2, IsDanger = true },
                                                    ],
                                                },
                                            ],
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildStatusPill(AwAUI.Svg.SvgDocument glyph, string text)
    {
        var icon = new AwAUI.UI.Svg(glyph) { Class = "size-3.5 shrink-0 text-accent pointer-events-none" };
        icon.Attributes["aria-hidden"] = "true";
        return new Div
        {
            Class = "absolute left-4 top-4 inline-flex items-center gap-2 rounded-pill border border-border-subtle bg-surface px-3 py-2",
            Children =
            [
                icon,
                new UIText(text) { Class = "text-xs font-medium text-secondary" },
            ],
        };
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

        const float scale = 2f;
        var textEngine = CreateShotTextEngine();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), scale);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        var diagnostics = new List<UIDiagnostic>();
        root.Diagnostic += diagnostics.Add;
        ArcTheme.Attach(root);

        void RunFrames()
        {
            for (int i = 0; i < 20; i++)
            {
                root.RunFrame();
                if (!root.NeedsFrame) return;
            }
        }

        try
        {
            root.Mount(rootNode);
            RunFrames();
            interact?.Invoke(root, clock, RunFrames);
            RunFrames();

            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));
            File.WriteAllBytes(outputPath, AwAUI.Imaging.PngCodec.Encode(target.Bitmap));
            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static TextEngine CreateShotTextEngine()
    {
        string[] candidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var fc = new FontCollection();
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > 0)
                {
                    string[] families = [.. fc.FamilyNames];
                    fc.SetGenericFamily("sans-serif", families);
                    fc.SetGenericFamily("system-ui", families);
                    fc.SetGenericFamily("ui-sans-serif", families);
                    fc.SetGenericFamily("monospace", families);
                    return new DefaultTextEngine(fc, defaultFontFamilies: families);
                }
            }
            catch
            {
                // Fall back to next candidate or TestTextEngine
            }
        }
        return new TestTextEngine();
    }

    private static List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }

    private sealed class RelayCommandProbe : ICommand
    {
        private readonly Action<object?> _run;

        public RelayCommandProbe(Action<object?> run) => _run = run;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _run(parameter);
    }
}
