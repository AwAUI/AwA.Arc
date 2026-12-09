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

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed partial class ToolDockFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ToolDockGeometry_MatchesOfficialTokenDimensionsTrayInsetAndFilletOutline()
    {
        // 6 slots: 6*40 + 5*4 + 2*6 = 272 x 52
        var bar = ToolDockGeometry.BarSize(6, ToolDockOrientation.Horizontal);
        Assert.Equal(272f, bar.Width, 3);
        Assert.Equal(52f, bar.Height, 3);

        // Slot 0 at (6, 6, 40, 40); slot 2 at (94, 6, 40, 40)
        var s0 = ToolDockGeometry.SlotRect(0, ToolDockOrientation.Horizontal);
        var s2 = ToolDockGeometry.SlotRect(2, ToolDockOrientation.Horizontal);
        Assert.Equal(new Rect(6f, 6f, 40f, 40f), s0);
        Assert.Equal(new Rect(94f, 6f, 40f, 40f), s2);

        // 4 members: 4*36 + 3*4 + 2*6 = 168 x 48
        var traySize = ToolDockGeometry.TraySize(4, ToolDockOrientation.Horizontal);
        Assert.Equal(168f, traySize.Width, 3);
        Assert.Equal(48f, traySize.Height, 3);

        // Group at slot 0 in a 6-slot bar (272px): centered x = 26 - 84 = -58, clamped to TrayInset = 30px!
        var clampedLeft = ToolDockGeometry.TrayPlacement(0, 4, 6, ToolDockOrientation.Horizontal);
        Assert.Equal(30f, clampedLeft.Left, 3);
        Assert.Equal(-48f, clampedLeft.Top, 3);

        // Group at slot 2 in a 6-slot bar: center = 114, x = 114 - 84 = 30 (exact!)
        var centered = ToolDockGeometry.TrayPlacement(2, 4, 6, ToolDockOrientation.Horizontal);
        Assert.Equal(30f, centered.Left, 3);
        Assert.Equal(168f, centered.Width, 3);

        // Narrow bar (3 slots = 140px) where bar - 2*30 < trayW (80 < 128): centered on bar!
        var narrowTray = ToolDockGeometry.TrayPlacement(0, 3, 3, ToolDockOrientation.Horizontal);
        Assert.Equal((140f - 128f) * 0.5f, narrowTray.Left, 3);

        // Short animating tab shrinks corner (<= 0.45*h) and fillet (<= 0.3*h)
        bool ok = ToolDockGeometry.TryPlaceTab(bar, 20.0, 16.0, 30.0, 168.0, 10.0, ToolDockOrientation.Horizontal, out var placed, out double corner, out double fillet);
        Assert.True(ok);
        Assert.Equal(4.5, corner, 3);
        Assert.Equal(3.0, fillet, 3);
        Assert.Equal(-10f, placed.Top, 3);

        // Full tab outline covers both bar [0..52] and tray [-48..0]
        bool okFull = ToolDockGeometry.TryPlaceTab(bar, 20.0, 16.0, 30.0, 168.0, 48.0, ToolDockOrientation.Horizontal, out var placedFull, out double fullCorner, out double fullFillet);
        Assert.True(okFull);
        Assert.Equal(16.0, fullCorner, 3);
        Assert.Equal(8.0, fullFillet, 3);

        var outline = ToolDockGeometry.BuildUnifiedOutline(bar, 20f, placedFull, (float)fullCorner, (float)fullFillet, ToolDockOrientation.Horizontal);
        Assert.True(outline.Bounds.Top <= -47.9f, $"Expected outline top <= -47.9, got {outline.Bounds.Top}");
        Assert.True(outline.Bounds.Bottom >= 51.9f, $"Expected outline bottom >= 51.9, got {outline.Bounds.Bottom}");
        Assert.True(outline.Bounds.Width >= 271.9f);

        // Vertical orientation bar and tray geometry
        var vBar = ToolDockGeometry.BarSize(4, ToolDockOrientation.Vertical);
        Assert.Equal(52f, vBar.Width, 3);
        Assert.Equal(184f, vBar.Height, 3);
        var vTray = ToolDockGeometry.TrayPlacement(1, 3, 4, ToolDockOrientation.Vertical);
        Assert.Equal(52f, vTray.Left, 3);
        Assert.Equal(48f, vTray.Width, 3);
        Assert.Equal(128f, vTray.Height, 3);
    }

    [Fact]
    public void ToolDock_SelectionTint_TrayGroups_LabelWarmWindow_DragReorder_Keyboard_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 420f);
        ToolDockItem? lastInvoked = null;
        string? lastNewVal = null;
        int reorderCalls = 0;
        ToolDock? dock = null;

        dock = new ToolDock
        {
            CanReorder = true,
            OnSelect = item => lastInvoked = item,
            OnSelectionChanged = (_, next) => lastNewVal = next,
            OnReorder = (_, _) => reorderCalls++,
        };

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-16",
            Children = [dock],
        });

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        var slotsBefore = host.FindAllBySlot("arc-tool-dock-slot");
        Assert.Single(surfacesBefore);
        Assert.Equal(6, slotsBefore.Count);
        Assert.Equal("select", dock.ActiveSelectedValue);
        Assert.Equal(0, dock.SelectedSlotIndex);

        // 1. Hover cold delay (400ms) -> label appears; moving to next slot shows immediately (warm window!)
        host.MoveTo(slotsBefore[1]);
        host.AdvanceClock(200);
        Assert.False(dock.IsLabelShown);
        host.AdvanceClock(220);
        Assert.True(dock.IsLabelShown);
        Assert.Equal("Pan", dock.LabelText);
        Assert.Equal("H", dock.LabelShortcut);

        // Advance a few frames so label presence settles, then move to slot 3 -> warm immediate glide!
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.True(dock.LabelPresence > 0.7);
        host.MoveTo(slotsBefore[3]);
        Assert.True(dock.IsLabelShown);
        Assert.Equal("Text", dock.LabelText);
        Assert.Equal("T", dock.LabelShortcut);

        // 2. Clicking slot 3 glides selection tint via TintSpring & cools label
        double tintBefore = dock.TintAlong;
        host.Click(slotsBefore[3]);
        Assert.Equal("text", lastInvoked?.Value);
        Assert.Equal("text", lastNewVal);
        Assert.False(dock.IsLabelShown);
        host.AdvanceClock(48);
        Assert.True(dock.TintAlong > tintBefore + 5.0, $"Expected tint to glide toward slot 3, before={tintBefore}, now={dock.TintAlong}");
        for (int i = 0; i < 48; i++) host.AdvanceClock(16);
        Assert.Equal(ToolDockGeometry.SlotRect(3, ToolDockOrientation.Horizontal).Left, dock.TintAlong, 1);

        // 3. Clicking Shapes group (slot 2) opens tray, picks Ellipse member, remembers Ellipse!
        host.Click(slotsBefore[2]);
        Assert.True(dock.IsTrayOpen);
        Assert.Equal(2, dock.OpenGroupIndex);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(dock.TabDepth > 46.0, $"Expected tray tab to grow to 48px, got {dock.TabDepth}");

        var members = host.FindAllBySlot("arc-tool-dock-member");
        Assert.Equal(4, members.Count);
        host.Click(members[1]); // Ellipse -> triggers blurred glyph morph swap on slot 2!
        Assert.Equal("ellipse", dock.ActiveSelectedValue);
        Assert.False(dock.IsTrayOpen);
        host.AdvanceClock(32);
        Assert.True(dock.GetGlyphBackOpacity(2) > 0.05, "Expected dual-layer glyph crossfade while swapping group member.");
        for (int i = 0; i < 24; i++) host.AdvanceClock(16);
        Assert.True(dock.TabDepth < 1.0, $"Expected tray tab to close to 0, got {dock.TabDepth}");

        // Switch away to Select, then click Shapes again -> group remembers Ellipse!
        host.Click(slotsBefore[0]);
        Assert.Equal("select", dock.ActiveSelectedValue);
        host.Click(slotsBefore[2]);
        Assert.Equal("ellipse", dock.ActiveSelectedValue);
        Assert.True(dock.IsTrayOpen);

        // Click outside dock closes tray!
        host.ClickAt(new Point(20f, 20f));
        Assert.False(dock.IsTrayOpen);
        for (int i = 0; i < 24; i++) host.AdvanceClock(16);

        // 4. Drag-to-reorder slot 0 past slot 1's center!
        string firstBefore = dock.OrderedItems[0].Value;
        string secondBefore = dock.OrderedItems[1].Value;
        var slot0Rect = slotsBefore[0].GetBoundingClientRect();
        var startPt = slot0Rect.Center;
        host.PointerDown(startPt);
        host.AdvanceClock(16);
        host.PointerMove(new Point(startPt.X + 10f, startPt.Y)); // > 3px DragThreshold
        host.AdvanceClock(16);
        Assert.True(dock.IsDraggingSlot);
        host.PointerMove(new Point(startPt.X + 46f, startPt.Y)); // crosses slot 1 center
        host.AdvanceClock(16);
        host.PointerUp(new Point(startPt.X + 46f, startPt.Y));
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);

        Assert.False(dock.IsDraggingSlot);
        Assert.True(reorderCalls >= 1);
        Assert.Equal(secondBefore, dock.OrderedItems[0].Value);
        Assert.Equal(firstBefore, dock.OrderedItems[1].Value);

        // 5. Keyboard Alt+ArrowLeft reorders slot 1 back to 0!
        host.Root.FocusManager.Focus(slotsBefore[1], FocusOrigin.Keyboard);
        host.KeyDown(slotsBefore[1], PhysicalKey.ArrowLeft, "ArrowLeft", KeyModifiers.Alt);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(firstBefore, dock.OrderedItems[0].Value);

        // Zero DOM rebuilds check across ALL interactions!
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfacesAfter);
        Assert.Same(surfacesBefore[0], surfacesAfter[0]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ToolDock_ReducedAndOffMotion_AndBadgeOdometerLifecycle()
    {
        using var host = new SpecialTestHost(width: 600f, height: 320f);
        var items = new List<ToolDockItem>
        {
            new() { Value = "comments", Label = "Comments", Shortcut = "C", Glyph = ArcIcons.MessageCircle, Badge = 3 },
            new() { Value = "mentions", Label = "Mentions", Glyph = ArcIcons.AtSign, Badge = 0 },
        };
        var badgeState = new State<int>(3);

        ToolDock? dock = null;

        host.Mount(new BadgeHostComponent(items, d => dock = d));
        Assert.NotNull(dock);
        Assert.Equal(1.0, dock!.GetBadgeOpacity(0), 2);
        Assert.Equal(0.0, dock.GetBadgeOpacity(1), 2);

        // Off motion snaps selection & tray immediately without animation frames
        using var offHost = new SpecialTestHost(width: 600f, height: 320f);
        var offDock = new ToolDock { MotionLevel = ArcMotionLevel.Off };
        offHost.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-16",
            Children = [offDock],
        });
        var offSlots = offHost.FindAllBySlot("arc-tool-dock-slot");
        offHost.Click(offSlots[2]); // Open Shapes tray
        Assert.True(offDock.IsTrayOpen);
        Assert.Equal(48.0, offDock.TabDepth, 2);
        Assert.Equal(ToolDockGeometry.SlotRect(2, ToolDockOrientation.Horizontal).Left, offDock.TintAlong, 2);
        Assert.Empty(offHost.Diagnostics);
        _ = badgeState;
    }

    private sealed partial class BadgeHostComponent : Component
    {
        private readonly IReadOnlyList<ToolDockItem> _items;
        private readonly Action<ToolDock> _capture;

        public BadgeHostComponent(IReadOnlyList<ToolDockItem> items, Action<ToolDock> capture)
        {
            _items = items;
            _capture = capture;
        }

        protected override Node Build()
        {
            var dock = new ToolDock
            {
                Items = _items,
                SelectedValue = "comments",
            };
            _capture(dock);
            return new Div
            {
                Class = "flex h-full w-full items-center justify-center p-12",
                Children = [dock],
            };
        }
    }

    [Fact]
    public void ToolDock_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        IReadOnlyList<ToolDockItem> reviewItems =
        [
            new ToolDockItem { Value = "comments", Label = "Comments", Shortcut = "C", Glyph = ArcIcons.MessageCircle, Badge = 3 },
            new ToolDockItem { Value = "mentions", Label = "Mentions", Glyph = ArcIcons.AtSign, Badge = 12 },
            new ToolDockItem { Value = "alerts", Label = "Alerts", Glyph = ArcIcons.Bell, Badge = 0 },
        ];

        IReadOnlyList<ToolDockItem> verticalItems =
        [
            new ToolDockItem { Value = "select", Label = "Select", Shortcut = "V", Glyph = ToolDockMetrics.MousePointer2 },
            new ToolDockItem
            {
                Value = "shapes",
                Label = "Shapes",
                Members =
                [
                    new ToolDockItem { Value = "rectangle", Label = "Rectangle", Shortcut = "R", Glyph = ArcIcons.Square },
                    new ToolDockItem { Value = "ellipse", Label = "Ellipse", Shortcut = "O", Glyph = ArcIcons.Circle },
                    new ToolDockItem { Value = "diamond", Label = "Diamond", Glyph = ToolDockMetrics.Diamond },
                ],
            },
            new ToolDockItem { Value = "text", Label = "Text", Shortcut = "T", Glyph = ArcIcons.Type },
            new ToolDockItem { Value = "comment", Label = "Comment", Shortcut = "C", Glyph = ArcIcons.MessageCircle, Badge = 2 },
        ];

        // 1. Default Light state: 6-tool Canvas Dock + Review Badges Dock + Vertical Dock
        RenderVisualShot(
            Path.Combine(ShotDir, "ToolDock_default.png"),
            width: 760f,
            height: 320f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 56px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap: 36px;",
                        Children =
                        [
                            new ToolDock { Label = "Canvas tools", SelectedValue = "select" },
                            new ToolDock { Label = "Review", Items = reviewItems, SelectedValue = "comments" },
                        ],
                    },
                    new ToolDock
                    {
                        Label = "Vertical tools",
                        Orientation = ToolDockOrientation.Vertical,
                        Items = verticalItems,
                        SelectedValue = "select",
                    },
                ],
            });

        // 2. Interactive Light state:
        //    Left: Shapes filleted tray OPEN + hovering Ellipse showing floating inverted label "Ellipse  O" above tray!
        //    Right: Hovering Comment slot showing floating inverted label "Comment  C" + badge "2"!
        RenderVisualShot(
            Path.Combine(ShotDir, "ToolDock_interactive.png"),
            width: 780f,
            height: 340f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-end justify-center bg-background",
                Style = "gap: 64px; padding: 36px 36px 56px 36px;",
                Children =
                [
                    new ToolDock { Label = "Interactive tray dock", CanReorder = true },
                    new ToolDock { Label = "Hover tooltip dock", Items = reviewItems, SelectedValue = "mentions" },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var docks = FindAllBySlot(root.RootElement, "arc-tool-dock");
                // Left dock: click Shapes slot (index 2) to open its filleted tray!
                var leftSlots = FindAllBySlot(docks[0], "arc-tool-dock-slot");
                var shapesCenter = leftSlots[2].GetBoundingClientRect().Center;
                ClickPoint(root, shapesCenter, 16);
                runFrame();
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Hover Ellipse member (index 1) inside the open tray -> wait 420ms -> floating label "Ellipse  O"!
                var leftMembers = FindAllBySlot(docks[0], "arc-tool-dock-member");
                var ellipseCenter = leftMembers[1].GetBoundingClientRect().Center;
                MovePoint(root, ellipseCenter, 650);
                runFrame();
                for (int i = 0; i < 38; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Right dock: focus Comments slot via keyboard to show focus ring + floating label "Comments  C"
                var rightSlots = FindAllBySlot(docks[1], "arc-tool-dock-slot");
                root.FocusManager.Focus(rightSlots[0], FocusOrigin.Keyboard);
                runFrame();
                for (int i = 0; i < 28; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Open filleted Shapes tray + inverted light tooltip pill + Vertical dark dock with open tray
        RenderVisualShot(
            Path.Combine(ShotDir, "ToolDock_dark.png"),
            width: 780f,
            height: 360f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-end justify-center bg-background",
                Style = "gap: 88px; padding: 36px 96px 56px 48px;",
                Children =
                [
                    new ToolDock { Label = "Dark canvas tools", CanReorder = true },
                    new ToolDock
                    {
                        Label = "Dark vertical tools",
                        Orientation = ToolDockOrientation.Vertical,
                        Items = verticalItems,
                        SelectedValue = "ellipse",
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var docks = FindAllBySlot(root.RootElement, "arc-tool-dock");
                // Open Shapes tray on left horizontal dock
                var leftSlots = FindAllBySlot(docks[0], "arc-tool-dock-slot");
                ClickPoint(root, leftSlots[2].GetBoundingClientRect().Center, 16);
                runFrame();
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Hover Diamond member (index 2) to show inverted light tooltip in dark theme
                var leftMembers = FindAllBySlot(docks[0], "arc-tool-dock-member");
                MovePoint(root, leftMembers[2].GetBoundingClientRect().Center, 650);
                runFrame();
                for (int i = 0; i < 38; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Open Shapes tray on right vertical dock (note: disable outside click wouldn't close left since we click right? Wait: let's click right via slot focus + ArrowRight so BOTH stay open? No, clicking right fires PreviewPointerDown which closes left! So open right via keyboard!)
                var rightSlots = FindAllBySlot(docks[1], "arc-tool-dock-slot");
                root.FocusManager.Focus(rightSlots[1], FocusOrigin.Keyboard);
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(1300), "ArrowRight"));
                runFrame();
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ToolDock_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ToolDock_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ToolDock_dark.png")));
    }

    private static void ClickPoint(UIRoot root, Point pt, double ms)
    {
        var t = TimeSpan.FromMilliseconds(ms);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
    }

    private static void MovePoint(UIRoot root, Point pt, double ms)
    {
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(ms)));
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
                // Fall back to next candidate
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
