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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class GlassTabBarFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static IReadOnlyList<GlassTab> CreateCanonicalTabs() =>
    [
        new GlassTab { Id = "home", Label = "Home", Icon = ArcIcons.House },
        new GlassTab { Id = "search", Label = "Search", Icon = ArcIcons.Search },
        new GlassTab { Id = "saved", Label = "Saved", Icon = ArcIcons.Bookmark, Badge = "" },
        new GlassTab { Id = "inbox", Label = "Inbox", Icon = ArcIcons.Inbox, Badge = "3" },
    ];

    private static IReadOnlyList<GlassTab> CreateIconsOnlyTabs() =>
    [
        new GlassTab { Id = "inbox", Label = "Inbox", Icon = ArcIcons.Inbox, Badge = "3" },
        new GlassTab { Id = "calendar", Label = "Calendar", Icon = ArcIcons.Calendar },
        new GlassTab { Id = "messages", Label = "Messages", Icon = ArcIcons.MessageCircle, Badge = "" },
        new GlassTab { Id = "files", Label = "Files", Icon = ArcIcons.Folder },
        new GlassTab { Id = "settings", Label = "Settings", Icon = ArcIcons.Settings },
    ];

    [Fact]
    public void GlassTabBar_TabsShareEqualWidth_AndLensStartsOnFirst()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        var bar = new GlassTabBar { Tabs = CreateCanonicalTabs() };
        host.Mount(new Div { Class = "flex items-center justify-center p-6", Children = [bar] });

        var tabs = host.FindAllBySlot("arc-glass-tab-bar-tab");
        Assert.Equal(4, tabs.Count);

        var r0 = tabs[0].GetBoundingClientRect();
        var r3 = tabs[3].GetBoundingClientRect();
        Assert.True(r0.Width >= 64f, $"Expected tab width >= 64px, got {r0.Width:F2}");
        Assert.True(MathF.Abs(r0.Width - r3.Width) < 1f, $"Expected equal tab widths, got {r0.Width:F2} vs {r3.Width:F2}");
        Assert.True(MathF.Abs(r0.Height - 52f) < 1f, $"Expected tab height 52px, got {r0.Height:F2}");

        // Paint once so DrawingSurface initializes the lens synchronously on frame 1
        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 200);
        Assert.Equal("true", tabs[0].GetAttribute("data-selected"));
        Assert.Equal("true", tabs[0].GetAttribute("data-under-lens"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassTabBar_TapSelectsTab_StretchesLensMidFlight_WithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        int selectedIndex = -1;
        GlassTab? selectedTab = null;
        var tabsData = CreateCanonicalTabs();

        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-6",
            Children =
            [
                new GlassTabBar
                {
                    Tabs = tabsData,
                    OnSelect = (idx, tab) =>
                    {
                        selectedIndex = idx;
                        selectedTab = tab;
                    },
                },
            ],
        });
        using (host.RenderBitmap()) { }

        var barBefore = host.FindBySlot("arc-glass-tab-bar")!;
        var surfaceBefore = host.FindBySlot("arc-glass-tab-bar-lens") as DrawingSurfaceElement;
        var tabsBefore = host.FindAllBySlot("arc-glass-tab-bar-tab");
        Assert.NotNull(surfaceBefore);

        // Tap the 4th tab (index 3)
        host.Click(tabsBefore[3]);
        Assert.Equal(3, selectedIndex);
        Assert.Equal("inbox", selectedTab?.Id);

        // Verify independent leading/trailing spring physics directly on GlassTabBarTrack:
        // moving from slot 0 (0..70) to slot 3 (210..280) stretches wider than 70px mid-flight.
        var track = new GlassTabBarTrack();
        track.MoveTo(new Rect(5f, 5f, 70f, 52f), animate: false, ArcMotionLevel.Full);
        track.MoveTo(new Rect(215f, 5f, 70f, 52f), animate: true, ArcMotionLevel.Full);
        float maxWidthMidFlight = 0f;
        for (int f = 0; f < 20; f++)
        {
            track.StepFrame(1.0 / 60.0);
            if (track.CurrentRect.Width > maxWidthMidFlight)
            {
                maxWidthMidFlight = track.CurrentRect.Width;
            }
        }
        Assert.True(maxWidthMidFlight > 78f, $"Expected leading edge to stretch lens wider than 70px mid-flight, got maxWidth={maxWidthMidFlight:F2}");

        // Advance clock across all spring frames on the live component and verify ZERO DOM rebuilds!
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
            Assert.Same(barBefore, host.FindBySlot("arc-glass-tab-bar"));
            Assert.Same(surfaceBefore, host.FindBySlot("arc-glass-tab-bar-lens"));
        }

        Assert.Equal("true", host.FindAllBySlot("arc-glass-tab-bar-tab")[3].GetAttribute("data-selected"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassTabBar_DragLens_LiftsAndScrubsAcrossTabs_CommitsOnRelease()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        int selectedIndex = 0;
        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-6",
            Children =
            [
                new GlassTabBar
                {
                    Tabs = CreateCanonicalTabs(),
                    OnSelect = (idx, _) => selectedIndex = idx,
                },
            ],
        });
        using (host.RenderBitmap()) { }

        var bar = host.FindBySlot("arc-glass-tab-bar")!;
        var surface = host.FindBySlot("arc-glass-tab-bar-lens")!;
        var tabs = host.FindAllBySlot("arc-glass-tab-bar-tab");
        var start = tabs[0].GetBoundingClientRect().Center;
        var mid = new Point(start.X + 20f, start.Y);
        var end = tabs[2].GetBoundingClientRect().Center;

        // Press on selected tab (0) -> lifts lens
        host.PointerDown(start);
        host.AdvanceClock(48);
        Assert.Same(surface, host.FindBySlot("arc-glass-tab-bar-lens"));

        // Drag past DragSlop across to Tab 2 -> scrubs without rebuilding DOM
        host.PointerMove(mid, PointerButtons.Left);
        host.PointerMove(end, PointerButtons.Left);
        for (int i = 0; i < 16; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(bar, host.FindBySlot("arc-glass-tab-bar"));
        Assert.Same(surface, host.FindBySlot("arc-glass-tab-bar-lens"));
        Assert.Equal("true", bar.GetAttribute("data-dragging"));
        Assert.Equal("true", tabs[2].GetAttribute("data-under-lens"));
        Assert.Equal("false", tabs[0].GetAttribute("data-under-lens"));
        Assert.Equal(0, selectedIndex); // Not yet committed until release

        // Release over Tab 2 -> commits selection
        host.PointerUp(end);
        host.AdvanceClock(32);

        Assert.Equal("false", bar.GetAttribute("data-dragging"));
        Assert.Equal(2, selectedIndex);
        Assert.Equal("true", host.FindAllBySlot("arc-glass-tab-bar-tab")[2].GetAttribute("data-selected"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassTabBar_KeyboardNavigation_WrapsSkipsDisabled_AndSupportsRtl()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        int selectedIndex = 0;
        var tabsData = new GlassTab[]
        {
            new() { Id = "home", Label = "Home", Icon = ArcIcons.House },
            new() { Id = "disabled", Label = "Disabled", Icon = ArcIcons.Search, IsDisabled = true },
            new() { Id = "saved", Label = "Saved", Icon = ArcIcons.Bookmark },
            new() { Id = "profile", Label = "Profile", Icon = ArcIcons.User },
        };

        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-6",
            Children =
            [
                new GlassTabBar
                {
                    Tabs = tabsData,
                    OnSelect = (idx, _) => selectedIndex = idx,
                },
            ],
        });

        var tabs = host.FindAllBySlot("arc-glass-tab-bar-tab");
        Assert.Equal("true", tabs[1].GetAttribute("aria-disabled"));

        // ArrowRight from 0 skips disabled index 1 -> lands on 2
        host.KeyDown(tabs[0], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(2, selectedIndex);
        Assert.Same(host.FindAllBySlot("arc-glass-tab-bar-tab")[2], host.Focused);

        // ArrowRight -> 3
        host.KeyDown(host.Focused, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(3, selectedIndex);

        // ArrowRight wraps -> 0
        host.KeyDown(host.Focused, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(0, selectedIndex);

        // End -> 3, Home -> 0
        host.KeyDown(host.Focused, PhysicalKey.End, "End");
        Assert.Equal(3, selectedIndex);
        host.KeyDown(host.Focused, PhysicalKey.Home, "Home");
        Assert.Equal(0, selectedIndex);

        // RTL mode: ArrowLeft moves forward (0 -> 2 skipping disabled 1)
        using var rtlHost = new SpecialTestHost(width: 640f, height: 220f);
        int rtlSelected = 0;
        rtlHost.Mount(new Div
        {
            Class = "flex items-center justify-center p-6",
            Children =
            [
                new GlassTabBar
                {
                    Tabs = tabsData,
                    IsRightToLeft = true,
                    OnSelect = (idx, _) => rtlSelected = idx,
                },
            ],
        });
        var rtlTabs = rtlHost.FindAllBySlot("arc-glass-tab-bar-tab");
        rtlHost.KeyDown(rtlTabs[0], PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(2, rtlSelected);
        Assert.Empty(host.Diagnostics);
        Assert.Empty(rtlHost.Diagnostics);
    }

    [Fact]
    public void GlassTabBar_BadgesAndCompactMode_MatchTokenGeometryAndAccessibleNames()
    {
        using var host = new SpecialTestHost(width: 640f, height: 220f);
        host.Mount(new Div
        {
            Class = "flex flex-col items-center gap-4 p-6",
            Children =
            [
                new GlassTabBar { Tabs = CreateCanonicalTabs(), ShowLabels = true },
                new GlassTabBar { Tabs = CreateCanonicalTabs(), ShowLabels = false },
            ],
        });

        var bars = host.FindAllBySlot("arc-glass-tab-bar");
        Assert.Equal(2, bars.Count);
        var standardBar = bars[0];
        var compactBar = bars[1];
        Assert.Equal("false", standardBar.GetAttribute("data-compact"));
        Assert.Equal("true", compactBar.GetAttribute("data-compact"));

        var stdTabs = FindAllBySlot(standardBar, "arc-glass-tab-bar-tab");
        var cmpTabs = FindAllBySlot(compactBar, "arc-glass-tab-bar-tab");

        Assert.Equal("Home", stdTabs[0].GetAttribute("aria-label"));
        Assert.Equal("Saved, new", stdTabs[2].GetAttribute("aria-label"));
        Assert.Equal("Inbox, 3", stdTabs[3].GetAttribute("aria-label"));
        Assert.Equal("true", stdTabs[2].GetAttribute("data-badge-dot"));
        Assert.Equal("true", stdTabs[3].GetAttribute("data-badge-count"));
        Assert.Equal("false", stdTabs[0].GetAttribute("data-badge-dot"));

        // Compact bar has 44px tab height vs 52px standard, and no visible label nodes
        Assert.True(MathF.Abs(stdTabs[0].GetBoundingClientRect().Height - 52f) < 1f);
        Assert.True(MathF.Abs(cmpTabs[0].GetBoundingClientRect().Height - 44f) < 1f);
        Assert.Equal(4, FindAllBySlot(standardBar, "arc-glass-tab-bar-label").Count);
        Assert.Empty(FindAllBySlot(compactBar, "arc-glass-tab-bar-label"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassTabBar_MotionLevels_ReducedFadesAndOffJumpsImmediately()
    {
        // Off: jumps immediately, not moving
        var offTrack = new GlassTabBarTrack();
        offTrack.MoveTo(new Rect(5f, 5f, 70f, 52f), animate: false, ArcMotionLevel.Off);
        offTrack.MoveTo(new Rect(145f, 5f, 70f, 52f), animate: true, ArcMotionLevel.Off);
        Assert.False(offTrack.IsLensMoving);
        Assert.Equal(145f, offTrack.CurrentRect.Left, 2);
        Assert.Equal(1.0, offTrack.CurrentOpacity, 3);

        // Reduced: fades opacity down to 0, jumps to new rect, fades back to 1
        var reducedTrack = new GlassTabBarTrack();
        reducedTrack.MoveTo(new Rect(5f, 5f, 70f, 52f), animate: false, ArcMotionLevel.Reduced);
        reducedTrack.MoveTo(new Rect(145f, 5f, 70f, 52f), animate: true, ArcMotionLevel.Reduced);
        Assert.True(reducedTrack.IsLensMoving);

        double minOpacity = 1.0;
        for (int i = 0; i < 20; i++)
        {
            reducedTrack.StepFrame(1.0 / 60.0);
            if (reducedTrack.CurrentOpacity < minOpacity) minOpacity = reducedTrack.CurrentOpacity;
        }
        Assert.True(minOpacity < 0.25, $"Expected reduced-motion fade to drop opacity near 0, got min={minOpacity:F3}");
        Assert.False(reducedTrack.IsLensMoving);
        Assert.Equal(145f, reducedTrack.CurrentRect.Left, 2);
        Assert.Equal(1.0, reducedTrack.CurrentOpacity, 3);
    }

    [Fact]
    public void GlassTabBar_Optics_FrostedBlursBackdrop_NoBackdropKeepsSharp_ReduceTransparencyIsOpaque()
    {
        double frostedDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: false);
        double noBackdropDelta = MeasureStripeEdgeSharpness(noBackdrop: true, reduceTransparency: false);
        double solidDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: true);

        Assert.True(noBackdropDelta > frostedDelta * 1.4,
            $"Expected NoBackdrop edge delta ({noBackdropDelta:F2}) to be substantially sharper than Frosted ({frostedDelta:F2}).");
        Assert.True(solidDelta < 2.0,
            $"Expected ReduceTransparency opaque bar to hide stripes completely, got delta={solidDelta:F2}.");
    }

    [Fact]
    public void GlassTabBar_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview phone shell (Discover feed) + Official IconsOnly + NoBackdrop/ReduceTransparency
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassTabBar_default.png"),
            width: 820f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full items-start justify-center gap-6 bg-background p-6",
                Children =
                [
                    BuildDiscoverPhoneShell(selectedIndex: 0),
                    new Div
                    {
                        Class = "flex flex-1 flex-col gap-5",
                        Children =
                        [
                            BuildIconsOnlyAmbientStage(selectedIndex: 2),
                            BuildFallbacksStripeStage(),
                        ],
                    },
                ],
            });

        // 2. Interactive state:
        //    Left phone shell: mid-flight spring glide from Home (0) -> Profile (3) showing stretched lens capsule!
        //    Right top: active pointer-scrubbed & lifted lens capsule with specular pointer sheen over ambient orbs!
        //    Right bottom: hovered tab bar over dark vibrant tidewater gradient showing luminous specular rim!
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassTabBar_interactive.png"),
            width: 820f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full items-start justify-center gap-6 bg-background p-6",
                Children =
                [
                    BuildDiscoverPhoneShell(selectedIndex: 0),
                    new Div
                    {
                        Class = "flex flex-1 flex-col gap-5",
                        Children =
                        [
                            BuildIconsOnlyAmbientStage(selectedIndex: 0),
                            BuildVibrantGradientStage(selectedIndex: 1),
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var bars = FindAllBySlot(root.RootElement, "arc-glass-tab-bar");

                // Bar 0 (Discover shell): tap Profile (index 3) and capture mid-flight stretch (~48ms = 3 frames)
                var bar0Tabs = FindAllBySlot(bars[0], "arc-glass-tab-bar-tab");
                var ptTab3 = bar0Tabs[3].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, ptTab3, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, ptTab3, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, ptTab3, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();

                // Bar 1 (IconsOnly): press Tab 0 and drag smoothly halfway between Tab 2 and Tab 3 so lens is lifted & scrubbing!
                var bar1Tabs = FindAllBySlot(bars[1], "arc-glass-tab-bar-tab");
                var dragStart = bar1Tabs[0].GetBoundingClientRect().Center;
                var dragMid = new Point(
                    (bar1Tabs[2].GetBoundingClientRect().Center.X + bar1Tabs[3].GetBoundingClientRect().Center.X) * 0.5f,
                    dragStart.Y);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, dragStart, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, dragStart, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(dragStart.X + 18f, dragStart.Y), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(40)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, dragMid, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();

                // Bar 2 (Vibrant gradient): hover pointer on right side for bright radial sheen & rim glow
                var bar2Rect = bars[2].GetBoundingClientRect();
                var hoverPt = new Point(bar2Rect.Left + bar2Rect.Width * 0.72f, bar2Rect.Top + bar2Rect.Height * 0.35f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 3, hoverPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(56)));
                runFrame();

                // Advance 4 frames (64ms): Bar 0 lens is visibly stretching mid-glide, Bar 1 lens is lifted & scrubbing, Bar 2 sheen is visible!
                for (int i = 0; i < 4; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Discover phone shell + IconsOnly over moody gradient + NoBackdrop/ReduceTransparency
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassTabBar_dark.png"),
            width: 820f,
            height: 620f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full items-start justify-center gap-6 bg-background p-6",
                Children =
                [
                    BuildDiscoverPhoneShell(selectedIndex: 2),
                    new Div
                    {
                        Class = "flex flex-1 flex-col gap-5",
                        Children =
                        [
                            BuildIconsOnlyAmbientStage(selectedIndex: 2, darkBackdrop: true),
                            BuildFallbacksStripeStage(),
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var bars = FindAllBySlot(root.RootElement, "arc-glass-tab-bar");
                var bar0Rect = bars[0].GetBoundingClientRect();
                var hoverPt = new Point(bar0Rect.Left + bar0Rect.Width * 0.32f, bar0Rect.Top + bar0Rect.Height * 0.30f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, hoverPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 16; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassTabBar_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassTabBar_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassTabBar_dark.png")));
    }

    private static Node BuildDiscoverPhoneShell(int selectedIndex)
    {
        var previewTabs = new GlassTab[]
        {
            new() { Id = "home", Label = "Home", Icon = ArcIcons.House },
            new() { Id = "search", Label = "Search", Icon = ArcIcons.Search },
            new() { Id = "saved", Label = "Saved", Icon = ArcIcons.Bookmark, Badge = "" },
            new() { Id = "profile", Label = "Profile", Icon = ArcIcons.User },
        };

        return new Div
        {
            Class = "relative shrink-0 overflow-hidden border border-border bg-background",
            Style = "width: 360px; height: 560px; border-radius: 32px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col",
                    Style = "gap: 12px; padding: 20px 16px 110px 16px;",
                    Children =
                    [
                        new UIText("Discover")
                        {
                            Class = "font-semibold text-foreground",
                            Style = "font-size: 26px; line-height: 1.2; margin: 0 0 4px 4px;",
                        },
                        BuildFeedCard("Coastal walks", 180, "#E07A5F", "#FFFFFF"),
                        BuildFeedCard("Night markets", 120, "#3D405B", "#FFFFFF"),
                        BuildFeedCard("Lake cabins", 180, "#81B29A", "#FFFFFF"),
                        BuildFeedCard("Bakeries", 140, "#F2CC8F", "#3D405B"),
                    ],
                },
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 bottom-0 flex justify-center",
                    Style = "padding-bottom: 18px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-auto",
                            Children =
                            [
                                new GlassTabBar
                                {
                                    Tabs = previewTabs,
                                    DefaultSelectedIndex = selectedIndex,
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildFeedCard(string title, int heightPx, string bgHex, string fgHex) => new Div
    {
        Class = "flex w-full shrink-0 items-end",
        Style = $"height: {heightPx}px; border-radius: 20px; background: {bgHex}; padding: 16px;",
        Children =
        [
            new UIText(title)
            {
                Class = "font-semibold",
                Style = $"font-size: 20px; line-height: 1.2; color: {fgHex};",
            },
        ],
    };

    private static Node BuildIconsOnlyAmbientStage(int selectedIndex, bool darkBackdrop = false)
    {
        string bg = darkBackdrop
            ? "linear-gradient(135deg, #1E2A4A 0%, #3B2F5C 55%, #0F3B45 100%)"
            : "linear-gradient(135deg, #FDE2C4 0%, #C7E3F2 100%)";

        return new Div
        {
            Class = "relative flex w-full items-end justify-center overflow-hidden",
            Style = $"height: 220px; border-radius: 16px; background: {bg}; padding-bottom: 24px;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 50px; top: 80px; width: 140px; height: 140px; border-radius: 9999px; background: #E76F51;",
                },
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 220px; top: 100px; width: 120px; height: 120px; border-radius: 9999px; background: #2A9D8F;",
                },
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 160px; top: 18px; width: 90px; height: 90px; border-radius: 9999px; background: #F5D46A;",
                },
                new Div
                {
                    Class = "relative z-10",
                    Children =
                    [
                        new GlassTabBar
                        {
                            Tabs = CreateIconsOnlyTabs(),
                            ShowLabels = false,
                            DefaultSelectedIndex = selectedIndex,
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildVibrantGradientStage(int selectedIndex)
    {
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 318px; border-radius: 16px; background: linear-gradient(135deg, #1E2A4A 0%, #3B2F5C 55%, #0F3B45 100%);",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 36px; top: 44px; width: 160px; height: 160px; border-radius: 9999px; background: #F28C6B;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 220px; top: 130px; width: 180px; height: 180px; border-radius: 9999px; background: #5DC8C0;" },
                new Div
                {
                    Class = "relative z-10",
                    Children =
                    [
                        new GlassTabBar
                        {
                            Tabs = CreateCanonicalTabs(),
                            DefaultSelectedIndex = selectedIndex,
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildFallbacksStripeStage()
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-center overflow-hidden bg-surface-muted",
            Style = "height: 318px; border-radius: 16px; padding: 20px;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 flex flex-col justify-center",
                    Style = "top: 0; bottom: 0; gap: 16px;",
                    Children =
                    [
                        new Div { Style = "height: 20px; width: 100%; background: #4C7DD9;" },
                        new Div { Style = "height: 20px; width: 100%; background: #E3A63B;" },
                        new Div { Style = "height: 20px; width: 100%; background: #47A57A;" },
                        new Div { Style = "height: 20px; width: 100%; background: #C8506B;" },
                        new Div { Style = "height: 20px; width: 100%; background: #6A5ACD;" },
                        new Div { Style = "height: 20px; width: 100%; background: #E76F51;" },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex flex-col items-center gap-6",
                    Children =
                    [
                        new GlassTabBar
                        {
                            Tabs = CreateCanonicalTabs(),
                            NoBackdrop = true,
                            DefaultSelectedIndex = 1,
                        },
                        new GlassTabBar
                        {
                            Tabs = CreateIconsOnlyTabs(),
                            ShowLabels = false,
                            ReduceTransparency = true,
                            DefaultSelectedIndex = 2,
                        },
                    ],
                },
            ],
        };
    }

    private static double MeasureStripeEdgeSharpness(bool noBackdrop, bool reduceTransparency)
    {
        using var host = new SpecialTestHost(width: 520f, height: 220f, scale: 1f);
        host.Mount(new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 220px; background: #FFFFFF;",
            Children =
            [
                // Hard high-contrast horizontal split right through the vertical center of the pill bar
                new Div { Style = "position: absolute; left: 0; right: 0; top: 0; height: 110px; background: #102A70;" },
                new Div { Style = "position: absolute; left: 0; right: 0; top: 110px; height: 110px; background: #F5D46A;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children =
                    [
                        new GlassTabBar
                        {
                            // Place selected lens on tab 0 and sample through unselected tab 2 where there is no text/icon at the exact split
                            Tabs =
                            [
                                new GlassTab { Id = "a", Label = "One" },
                                new GlassTab { Id = "b", Label = "Two" },
                                new GlassTab { Id = "c", Label = "Three" },
                                new GlassTab { Id = "d", Label = "Four" },
                            ],
                            ShowLabels = false,
                            DefaultSelectedIndex = 0,
                            NoBackdrop = noBackdrop,
                            ReduceTransparency = reduceTransparency,
                        },
                    ],
                },
            ],
        });

        using var bmp = host.RenderBitmap(Color.White);
        var tab2 = host.FindAllBySlot("arc-glass-tab-bar-tab")[2].GetBoundingClientRect();
        int sampleX = Math.Clamp((int)MathF.Round(tab2.Left + tab2.Width * 0.5f), 0, bmp.Width - 1);
        double maxRowDelta = 0.0;
        for (int y = 102; y < 118; y++)
        {
            var r0 = ReadPixelRgb(bmp, sampleX, y);
            var r1 = ReadPixelRgb(bmp, sampleX, y + 1);
            double d = Math.Abs(r0.R - r1.R) + Math.Abs(r0.G - r1.G) + Math.Abs(r0.B - r1.B);
            if (d > maxRowDelta) maxRowDelta = d;
        }
        return maxRowDelta;
    }

    private static (int R, int G, int B) ReadPixelRgb(Bitmap bmp, int x, int y)
    {
        var row = bmp.GetRow(y);
        int off = x * 4;
        return bmp.Format == PixelFormat.Bgra8888
            ? (row[off + 2], row[off + 1], row[off])
            : (row[off], row[off + 1], row[off + 2]);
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
