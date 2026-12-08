using System;
using System.Collections.Generic;
using System.IO;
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
public sealed class LiquidTabBarFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static IReadOnlyList<LiquidTabBarItem> PreviewItems() =>
    [
        new LiquidTabBarItem { Id = "feed", Value = "feed", Label = "Feed", Glyph = ArcIcons.House },
        new LiquidTabBarItem { Id = "likes", Value = "likes", Label = "Likes", Glyph = ArcIcons.Heart },
        new LiquidTabBarItem { Id = "alerts", Value = "alerts", Label = "Alerts", Glyph = ArcIcons.Bell, BadgeCount = 3, BadgeLabel = "3 new" },
        new LiquidTabBarItem { Id = "account", Value = "account", Label = "Account", Glyph = ArcIcons.User },
    ];

    private static IReadOnlyList<LiquidTabBarItem> LibraryItems() =>
    [
        new LiquidTabBarItem { Id = "listen", Value = "listen", Label = "Listen", Glyph = ArcIcons.Music },
        new LiquidTabBarItem { Id = "search", Value = "search", Label = "Search", Glyph = ArcIcons.Search },
        new LiquidTabBarItem { Id = "starred", Value = "starred", Label = "Starred", Glyph = ArcIcons.Star },
    ];

    private static IReadOnlyList<LiquidTabBarItem> WorkspaceItems(int mailBadge = 8, int taskBadge = 1) =>
    [
        new LiquidTabBarItem { Id = "board", Value = "board", Label = "Board", Glyph = ArcIcons.LayoutGrid },
        new LiquidTabBarItem { Id = "mail", Value = "mail", Label = "Mail", Glyph = ArcIcons.Mail, BadgeCount = mailBadge, BadgeLabel = $"{mailBadge} unread" },
        new LiquidTabBarItem { Id = "tasks", Value = "tasks", Label = "Tasks", Glyph = ArcIcons.ListTodo, BadgeCount = taskBadge, BadgeLabel = $"{taskBadge} due today" },
        new LiquidTabBarItem { Id = "team", Value = "team", Label = "Team", Glyph = ArcIcons.Users },
    ];

    private static IReadOnlyList<LiquidTabBarItem> StorageItems() =>
    [
        new LiquidTabBarItem { Id = "projects", Value = "projects", Label = "Projects", Glyph = ArcIcons.Folder, ActiveGlyph = ArcIcons.FolderOpen },
        new LiquidTabBarItem { Id = "schedule", Value = "schedule", Label = "Schedule", Glyph = ArcIcons.Calendar, ActiveGlyph = ArcIcons.CalendarCheck },
        new LiquidTabBarItem { Id = "vault", Value = "vault", Label = "Vault", Glyph = ArcIcons.Lock, ActiveGlyph = ArcIcons.LockOpen },
    ];

    [Fact]
    public void LiquidTabBar_Metrics_EdgeAtIndexAtResistAndLabelOpacity_MatchArcFormula()
    {
        double[] centers = [50.0, 120.47, 166.47, 212.47];
        for (double idx = -0.5; idx <= 3.5; idx += 0.25)
        {
            double x = LiquidTabBarMetrics.EdgeAt(centers, idx);
            double roundTrip = LiquidTabBarMetrics.IndexAt(centers, x);
            Assert.InRange(roundTrip, idx - 1e-6, idx + 1e-6);
        }

        // Rubber-band resistance at 46px end pitch: matches Arc's measured damping curve
        double[] uniform = [26.0, 72.0, 118.0];
        double overSmall = (LiquidTabBarMetrics.Resist(-8.3 / 46.0, 3, uniform) - 0.0) * 46.0;
        double overMid = (LiquidTabBarMetrics.Resist(-28.3 / 46.0, 3, uniform) - 0.0) * 46.0;
        double overFar = (LiquidTabBarMetrics.Resist(-68.3 / 46.0, 3, uniform) - 0.0) * 46.0;
        Assert.InRange(Math.Abs(overSmall), 3.4, 4.1);
        Assert.InRange(Math.Abs(overMid), 8.4, 9.4);
        Assert.InRange(Math.Abs(overFar), 12.8, 13.9);

        // Label opacity stays 0 until openness > 0.90, then rises linearly to 1.0, capped by fade
        Assert.Equal(0.0, LiquidTabBarMetrics.LabelOpacity(0.89, 1.0));
        Assert.InRange(LiquidTabBarMetrics.LabelOpacity(0.95, 1.0), 0.49, 0.51);
        Assert.Equal(1.0, LiquidTabBarMetrics.LabelOpacity(1.0, 1.0));
        Assert.Equal(0.2, LiquidTabBarMetrics.LabelOpacity(1.0, 0.2));
    }

    [Fact]
    public void LiquidTabBar_HoverLeanPressSqueezeAndClickSlide_AnimateWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        int selectedCallbackIdx = -1;
        var bar = new LiquidTabBar
        {
            Items = PreviewItems(),
            OnSelect = (i, _) => selectedCallbackIdx = i,
        };
        host.Mount(new Div { Class = "p-6", Children = [bar] });

        var rootBefore = host.FindBySlot("arc-liquid-tab-bar")!;
        var surfaceBefore = host.FindBySlot("arc-liquid-tab-bar-canvas") as DrawingSurfaceElement;
        var tabs = host.FindAllBySlot("arc-liquid-tab-bar-tab");
        Assert.NotNull(surfaceBefore);
        Assert.Equal(4, tabs.Count);
        Assert.Equal("true", tabs[0].GetAttribute("aria-selected"));
        Assert.Equal("0", tabs[0].GetAttribute("tabindex"));
        Assert.Equal("-1", tabs[1].GetAttribute("tabindex"));

        // 1. Hover over tab 2 (Alerts): lens should lean positively toward it
        var tab2Rect = tabs[2].GetBoundingClientRect();
        host.MoveTo(tab2Rect.Center);
        for (int i = 0; i < 18; i++) host.AdvanceClock(16);

        Assert.True(bar.Lean > 0.08, $"Expected positive lean toward hovered tab 2, got {bar.Lean:F4}");
        Assert.Same(surfaceBefore, host.FindBySlot("arc-liquid-tab-bar-canvas"));

        // 2. Press down on selected tab 0: squeeze draws lens inward and clears hover lean
        var tab0Rect = tabs[0].GetBoundingClientRect();
        host.PointerDown(tab0Rect.Center);
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);

        Assert.True(bar.Squeeze > 0.5, $"Expected lens squeeze while pressed, got {bar.Squeeze:F4}");
        host.PointerUp(tab0Rect.Center);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(bar.Squeeze < 0.05, $"Expected lens squeeze to relax on release, got {bar.Squeeze:F4}");

        // 3. Click tab 2: lens glides on spring, tab 0 label fades out within 50ms, tab 2 opens
        host.Click(tabs[2]);
        Assert.Equal(2, selectedCallbackIdx);
        Assert.Equal(2, bar.CurrentSelectedIndex);
        Assert.Equal("true", tabs[2].GetAttribute("aria-selected"));
        Assert.Equal("false", tabs[0].GetAttribute("aria-selected"));

        // Advance 4 frames (~64ms): departing tab 0 label must already be gone while arriving tab 2 is still opening
        for (int i = 0; i < 4; i++) host.AdvanceClock(16);
        Assert.True(bar.GetTabLabelOpacity(0) < 0.05, $"Departing label should fade within 50ms, got {bar.GetTabLabelOpacity(0):F3}");
        Assert.True(bar.LensEdges.Left > 0.1 && bar.LensEdges.Right < 1.98,
            $"Expected lens mid-flight between 0 and 2, got ({bar.LensEdges.Left:F2}, {bar.LensEdges.Right:F2})");

        // Settle completely
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.InRange(bar.LensEdges.Left, 1.98, 2.02);
        Assert.InRange(bar.LensEdges.Right, 1.98, 2.02);
        Assert.InRange(bar.GetTabOpenness(2), 0.99, 1.01);
        Assert.InRange(bar.GetTabOpenness(0), -0.01, 0.01);

        Assert.Same(rootBefore, host.FindBySlot("arc-liquid-tab-bar"));
        Assert.Same(surfaceBefore, host.FindBySlot("arc-liquid-tab-bar-canvas"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiquidTabBar_DragScrubbingWithAsymmetricEdgesRubberBandAndFlick_LandsAccurately()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        var bar = new LiquidTabBar { Items = PreviewItems() };
        host.Mount(new Div { Class = "p-6", Children = [bar] });

        var tabs = host.FindAllBySlot("arc-liquid-tab-bar-tab");
        var tab0 = tabs[0].GetBoundingClientRect();
        var tab2 = tabs[2].GetBoundingClientRect();
        var rootEl = host.FindBySlot("arc-liquid-tab-bar")!;

        // Press selected tab 0 and move < 9px: should NOT start dragging yet
        host.PointerDown(tab0.Center);
        host.PointerMove(new Point(tab0.Center.X + 6f, tab0.Center.Y));
        Assert.False(bar.IsDragging);
        Assert.Equal("false", rootEl.GetAttribute("data-dragging"));

        // Move past 9px threshold to start dragging rightward
        host.PointerMove(new Point(tab0.Center.X + 24f, tab0.Center.Y));
        Assert.True(bar.IsDragging);
        Assert.Equal("true", rootEl.GetAttribute("data-dragging"));

        // Continue scrubbing swiftly toward tab 2: leading right edge (0.08) leads trailing left edge (0.21)
        host.PointerMove(new Point(tab2.Center.X, tab2.Center.Y));
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        var edgesMid = bar.LensEdges;
        Assert.True(edgesMid.Right > edgesMid.Left + 0.05,
            $"Expected leading right edge to outpace trailing left edge during rightward drag, got ({edgesMid.Left:F3}, {edgesMid.Right:F3})");

        // Drag far past left end: rubber-band resistance bounds overstretch strictly within Resistance (0.45)
        host.PointerMove(new Point(tab0.Left - 140f, tab0.Center.Y));
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(bar.LensEdges.Left < 0.0 && bar.LensEdges.Left > -LiquidTabBarMetrics.Resistance,
            $"Expected rubber-band overstretch in (-0.45, 0), got {bar.LensEdges.Left:F3}");

        // Now flick briskly rightward across the bar and release: velocity flick lands on a later tab
        host.PointerMove(new Point(tab0.Center.X + 20f, tab0.Center.Y));
        host.PointerMove(new Point(tab0.Center.X + 50f, tab0.Center.Y));
        host.PointerMove(new Point(tab0.Center.X + 85f, tab0.Center.Y));
        host.PointerUp(new Point(tab0.Center.X + 85f, tab0.Center.Y));
        Assert.False(bar.IsDragging);
        Assert.True(bar.CurrentSelectedIndex >= 1, $"Expected flick to advance tab, got index {bar.CurrentSelectedIndex}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiquidTabBar_KeyboardNavigation_SkipsDisabledTabsAndWraps()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        var items = new LiquidTabBarItem[]
        {
            new() { Id = "a", Label = "One", Glyph = ArcIcons.House },
            new() { Id = "b", Label = "Disabled", Glyph = ArcIcons.Heart, IsEnabled = false },
            new() { Id = "c", Label = "Three", Glyph = ArcIcons.Bell },
            new() { Id = "d", Label = "Four", Glyph = ArcIcons.User },
        };
        var bar = new LiquidTabBar { Items = items };
        host.Mount(new Div { Class = "p-6", Children = [bar] });

        var tabs = host.FindAllBySlot("arc-liquid-tab-bar-tab");
        Assert.Equal(0, bar.CurrentSelectedIndex);

        // ArrowRight from 0 skips disabled index 1 -> lands on 2
        host.KeyDown(tabs[0], "ArrowRight");
        Assert.Equal(2, bar.CurrentSelectedIndex);
        Assert.Equal("0", tabs[2].GetAttribute("tabindex"));

        // ArrowRight -> 3, then wraps around -> 0
        host.KeyDown(tabs[2], "ArrowRight");
        Assert.Equal(3, bar.CurrentSelectedIndex);
        host.KeyDown(tabs[3], "ArrowRight");
        Assert.Equal(0, bar.CurrentSelectedIndex);

        // ArrowLeft wraps backward -> 3
        host.KeyDown(tabs[0], "ArrowLeft");
        Assert.Equal(3, bar.CurrentSelectedIndex);

        // Home -> 0, End -> 3
        host.KeyDown(tabs[3], "Home");
        Assert.Equal(0, bar.CurrentSelectedIndex);
        host.KeyDown(tabs[0], "End");
        Assert.Equal(3, bar.CurrentSelectedIndex);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiquidTabBar_ReducedMotion_SnapsInstantlyWithoutLeanOrSqueeze()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        var bar = new LiquidTabBar { Items = PreviewItems() };
        host.Mount(new Div { Class = "p-6", Children = [bar] });

        var tabs = host.FindAllBySlot("arc-liquid-tab-bar-tab");
        host.MoveTo(tabs[2].GetBoundingClientRect().Center);
        host.AdvanceClock(64);
        Assert.Equal(0.0, bar.Lean);

        host.PointerDown(tabs[0].GetBoundingClientRect().Center);
        host.AdvanceClock(64);
        Assert.Equal(0.0, bar.Squeeze);
        host.PointerUp(tabs[0].GetBoundingClientRect().Center);

        host.Click(tabs[2]);
        Assert.Equal(2, bar.CurrentSelectedIndex);
        Assert.Equal(2.0, bar.LensEdges.Left);
        Assert.Equal(2.0, bar.LensEdges.Right);
        Assert.Equal(1.0, bar.GetTabOpenness(2));
        Assert.Equal(0.0, bar.GetTabOpenness(0));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiquidTabBar_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: all 4 ArcGallery demos (Preview + Labels + Badges + ActiveGlyph)
        RenderVisualShot(
            Path.Combine(ShotDir, "LiquidTabBar_default.png"),
            width: 720f,
            height: 680f,
            appearance: ArcAppearance.Light,
            rootNode: BuildFullShowcaseScene());

        // 2. Interactive state: mid-flight slide over badge, active pointer drag scrub, hover lean, and keyboard focus ring
        RenderVisualShot(
            Path.Combine(ShotDir, "LiquidTabBar_interactive.png"),
            width: 720f,
            height: 540f,
            appearance: ArcAppearance.Light,
            rootNode: BuildInteractiveScene(),
            interact: (root, clock, runFrame) =>
            {
                var bars = FindAllBySlot(root.RootElement, "arc-liquid-tab-bar");

                // Bar 0: click tab 2 (Alerts with badge 3) and capture mid-flight while lens sweeps over tab 1/2
                var bar0Tabs = FindAllBySlot(bars[0], "arc-liquid-tab-bar-tab");
                var b0t2 = bar0Tabs[2].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, b0t2, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, b0t2, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, b0t2, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();

                // Bar 1 (Always labels): grab selected tab 0 and drag midway over tab 1 ("Search") to show asymmetric drag stretch + crisp inverted color crossfade clip!
                var bar1Tabs = FindAllBySlot(bars[1], "arc-liquid-tab-bar-tab");
                var b1t0 = bar1Tabs[0].GetBoundingClientRect().Center;
                var b1t1 = bar1Tabs[1].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, b1t0, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(64)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(b1t0.X + 18f, b1t0.Y), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(80)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point((b1t0.X + b1t1.X) * 0.5f + 18f, b1t1.Y), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(96)));
                runFrame();

                // Bar 2: hover over tab 2 (Alerts) to show hover lean + foreground hover tint
                var bar2Tabs = FindAllBySlot(bars[2], "arc-liquid-tab-bar-tab");
                var b2t2 = bar2Tabs[2].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 3, b2t2, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(112)));
                runFrame();

                // Bar 3 (ActiveGlyph): focus tab 2 ("Vault", Lock -> LockOpen) via keyboard so focus ring wraps settled active pill
                var bar3Tabs = FindAllBySlot(bars[3], "arc-liquid-tab-bar-tab");
                bar3Tabs[2].Focus();
                runFrame();

                // Advance 6 frames (~96ms): Bar 0 is mid-glide, Bar 1 is actively dragged & stretched, Bar 2 is leaning, Bar 3 is animating to Vault with focus ring!
                for (int i = 0; i < 6; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: full showcase in Dark mode + Accent custom lens tint
        RenderVisualShot(
            Path.Combine(ShotDir, "LiquidTabBar_dark.png"),
            width: 720f,
            height: 680f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildFullShowcaseScene(includeAccentLens: true));

        Assert.True(File.Exists(Path.Combine(ShotDir, "LiquidTabBar_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "LiquidTabBar_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "LiquidTabBar_dark.png")));
    }

    private static Node BuildFullShowcaseScene(bool includeAccentLens = false)
    {
        var accentPalette = ArcPalette.Resolve(ArcAccentPreset.Blue, isDark: true);
        return new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Style = "gap: 20px;",
            Children =
            [
                // 1. Preview card
                new Div
                {
                    Class = "flex flex-col items-center rounded-panel border border-border-subtle bg-surface p-5",
                    Style = "gap: 14px;",
                    Children =
                    [
                        new UIText("Preview — Selected label + badge") { Class = "text-xs font-medium text-muted self-start" },
                        new LiquidTabBar
                        {
                            Items = PreviewItems(),
                            DefaultSelectedValue = "feed",
                            Labels = LiquidTabBarLabels.Active,
                            AriaLabel = "App sections",
                        },
                        new UIText("New from people you follow") { Class = "text-sm text-muted" },
                        new ArcSegmentedControl
                        {
                            Options =
                            [
                                new SegmentedOption("Active", "Selected label"),
                                new SegmentedOption("Always", "Every label"),
                                new SegmentedOption("None", "Glyphs only"),
                            ],
                            Value = "Active",
                        },
                    ],
                },

                // 2. Labels card (Active / Always / None)
                new Div
                {
                    Class = "flex flex-col rounded-panel border border-border-subtle bg-surface p-5",
                    Style = "gap: 12px;",
                    Children =
                    [
                        new UIText("Labels — Active / Always / None") { Class = "text-xs font-medium text-muted" },
                        BuildLabelsRow("Active", LiquidTabBarLabels.Active),
                        BuildLabelsRow("Always", LiquidTabBarLabels.Always),
                        BuildLabelsRow("None", LiquidTabBarLabels.None),
                    ],
                },

                // 3. Badges + ActiveGlyph row
                new Div
                {
                    Class = "grid grid-cols-2",
                    Style = "gap: 16px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface p-5",
                            Style = "gap: 12px;",
                            Children =
                            [
                                new UIText("Badges (selected on Mail)") { Class = "text-xs font-medium text-muted self-start" },
                                new LiquidTabBar
                                {
                                    Items = WorkspaceItems(mailBadge: 8, taskBadge: 1),
                                    DefaultSelectedIndex = 1,
                                    AriaLabel = "Workspace",
                                },
                                new Div
                                {
                                    Class = "flex items-center",
                                    Style = "gap: 6px;",
                                    Children =
                                    [
                                        new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("Receive mail")] },
                                        new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new UIText("Mark all read")] },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface p-5",
                            Style = "gap: 12px;",
                            Children =
                            [
                                new UIText(includeAccentLens ? "ActiveGlyph + Accent Lens" : "ActiveGlyph (FolderOpen)") { Class = "text-xs font-medium text-muted self-start" },
                                new LiquidTabBar
                                {
                                    Items = StorageItems(),
                                    DefaultSelectedIndex = 0,
                                    LensBackground = includeAccentLens ? accentPalette.Accent : null,
                                    LensForeground = includeAccentLens ? accentPalette.AccentForeground : null,
                                    AriaLabel = "Storage",
                                },
                                new UIText("Closed folder opens inside the lens") { Class = "text-xs text-muted" },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildLabelsRow(string label, LiquidTabBarLabels mode)
    {
        return new Div
        {
            Class = "flex items-center",
            Style = "gap: 16px;",
            Children =
            [
                new UIText(label) { Class = "text-sm text-secondary shrink-0", Style = "width: 56px;" },
                new LiquidTabBar
                {
                    Items = LibraryItems(),
                    Labels = mode,
                    TrackAnchor = 0.0,
                    AriaLabel = "Library",
                },
            ],
        };
    }

    private static Node BuildInteractiveScene()
    {
        return new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Style = "gap: 18px;",
            Children =
            [
                BuildInteractiveCard("1. Mid-flight liquid slide (Feed -> Alerts)", new LiquidTabBar
                {
                    Items = PreviewItems(),
                    Labels = LiquidTabBarLabels.Active,
                }),
                BuildInteractiveCard("2. Active pointer drag-scrub (asymmetric DragLead / DragTrail + inverted clip crossfade)", new LiquidTabBar
                {
                    Items = LibraryItems(),
                    Labels = LiquidTabBarLabels.Always,
                }),
                BuildInteractiveCard("3. Mouse hover lean (lens tips toward hovered Alerts tab)", new LiquidTabBar
                {
                    Items = PreviewItems(),
                    Labels = LiquidTabBarLabels.Active,
                }),
                BuildInteractiveCard("4. Keyboard focus ring + ActiveGlyph (Lock -> LockOpen)", new LiquidTabBar
                {
                    Items = StorageItems(),
                    DefaultSelectedIndex = 2,
                    Labels = LiquidTabBarLabels.Active,
                }),
            ],
        };
    }

    private static Node BuildInteractiveCard(string caption, LiquidTabBar bar)
    {
        return new Div
        {
            Class = "flex flex-col items-start rounded-panel border border-border-subtle bg-surface px-5 py-4",
            Style = "gap: 10px;",
            Children =
            [
                new UIText(caption) { Class = "text-xs font-medium text-muted" },
                bar,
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
}
