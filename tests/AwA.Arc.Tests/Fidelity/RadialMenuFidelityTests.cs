using System;
using System.IO;
using System.Linq;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="RadialMenu"/> covering TKCode.Arc geometry &amp; fillet math,
/// polar hit-testing with dead zone, zero-DOM-rebuild spring highlight/open/close motion, press-drag-release
/// marking gestures, keyboard navigation + type-ahead, official 5-section Gallery registration,
/// and 2x Retina real-font visual PNG snapshots (default, interactive, dark theme).
/// </summary>
[Collection("ArcTheme")]
public sealed class RadialMenuFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static RadialMenuFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void LayoutMath_MatchesTkCodeArcGeometry_SlotsAnglesFilletPathsAndEdgeAvoidance()
    {
        // 1. Full circle (4 items, StartAngle 0): centered at North (0), East (90), South (180), West (270)
        Assert.Equal(-45.0, RadialMenuLayout.FirstEdge(4, 0, 360), 6);
        Assert.Equal(0.0, RadialMenuLayout.Normalize(RadialMenuLayout.Slot(0, 4, 0, 360).Mid), 6);
        Assert.Equal(90.0, RadialMenuLayout.Normalize(RadialMenuLayout.Slot(1, 4, 0, 360).Mid), 6);
        Assert.Equal(180.0, RadialMenuLayout.Normalize(RadialMenuLayout.Slot(2, 4, 0, 360).Mid), 6);
        Assert.Equal(270.0, RadialMenuLayout.Normalize(RadialMenuLayout.Slot(3, 4, 0, 360).Mid), 6);

        Assert.Equal(0, RadialMenuLayout.IndexAt(0, 4, 0, 360));
        Assert.Equal(0, RadialMenuLayout.IndexAt(350, 4, 0, 360));
        Assert.Equal(1, RadialMenuLayout.IndexAt(90, 4, 0, 360));
        Assert.Equal(2, RadialMenuLayout.IndexAt(180, 4, 0, 360));
        Assert.Equal(3, RadialMenuLayout.IndexAt(270, 4, 0, 360));

        // 2. Sector (5 items, StartAngle -90, SweepAngle 180): leading edge at -90 (270°), step = 36°
        Assert.Equal(-90.0, RadialMenuLayout.FirstEdge(5, -90, 180), 6);
        Assert.Equal(0, RadialMenuLayout.IndexAt(288, 5, -90, 180));
        Assert.Equal(2, RadialMenuLayout.IndexAt(0, 5, -90, 180));
        Assert.Equal(4, RadialMenuLayout.IndexAt(72, 5, -90, 180));
        Assert.Equal(-1, RadialMenuLayout.IndexAt(180, 5, -90, 180));
        // Forgiving gesture end-tolerance (half step = 18°)
        Assert.Equal(4, RadialMenuLayout.IndexAt(100, 5, -90, 180, tolerance: 18));
        Assert.Equal(0, RadialMenuLayout.IndexAt(260, 5, -90, 180, tolerance: 18));
        Assert.Equal(-1, RadialMenuLayout.IndexAt(180, 5, -90, 180, tolerance: 18));

        // 3. Sector paths: rounded wedge, whole ring (EvenOdd), and narrow apex fallback
        var center = new Point(130f, 130f);
        var wedge = RadialMenuLayout.BuildSectorPath(center, 44, 124, RadialMenuLayout.Slot(0, 8, 0, 360), 2.0, 10.0);
        Assert.False(wedge.IsEmpty);

        var ring = RadialMenuLayout.BuildSectorPath(center, 44, 124, new RadialMenuSlot(0, 360), 2.0, 10.0, wholeRing: true);
        Assert.Equal(FillRule.EvenOdd, ring.FillRule);
        Assert.False(ring.IsEmpty);

        var narrow = RadialMenuLayout.BuildSectorPath(center, 4, 124, new RadialMenuSlot(0, 10), 8.0, 10.0);
        Assert.False(narrow.IsEmpty);

        // 4. Edge-avoidance Shift: near top-left corner shifts inside viewport margin
        var bounds = new Rect(8f, 8f, 384f, 284f);
        var fullExtent = RadialMenuLayout.Extent(44, 124, 6, 0, 360);
        var shift = RadialMenuLayout.Shift(new Point(30f, 40f), fullExtent, bounds);
        Assert.Equal(130f + 8f - 30f, shift.X, 1e-2f);
        Assert.Equal(130f + 8f - 40f, shift.Y, 1e-2f);

        // Sector extent for upward half-ring (-90, 180) only needs inner disc below center (44px), not 130px
        var sectorExtent = RadialMenuLayout.Extent(44, 124, 6, -90, 180);
        Assert.True(sectorExtent.Bottom <= 45f, $"Expected upward sector bottom extent <= 45px, got {sectorExtent.Bottom}");
        Assert.True(sectorExtent.Top <= -129f, $"Expected upward sector top extent <= -129px, got {sectorExtent.Top}");
    }

    [Fact]
    public void PolarHitTesting_HoverSpringScale_ClickSelection_AndZeroDomRebuildMotion()
    {
        using var host = new ArcTestHost(width: 400f, height: 400f);
        RadialMenuItem? hovered = null;
        RadialMenuItem? selected = null;
        bool invokeRan = false;

        var menu = new RadialMenu
        {
            CenterLabel = "Tools",
            Items =
            [
                new("north", "Select", ArcIcons.Move),
                new("east", "Pen", ArcIcons.Pencil, OnInvoke: () => invokeRan = true),
                new("south", "Locked", ArcIcons.Lock, Disabled: true),
                new("west", "Delete", ArcIcons.Trash2, Danger: true),
            ],
            OnSelectionChanged = item => hovered = item,
            OnItemSelected = item => selected = item,
        };
        host.Mount(menu);

        int buildsAfterMount = menu.BuildCount;
        var plate = host.FindBySlot("arc-radial-menu-plate")!;
        var box = plate.GetBoundingClientRect();
        var center = box.Center;

        // 1. Hover East sector (mid radius = 84px right of center) -> highlights index 1, spring scales toward 1.04
        var eastPt = new Point(center.X + 84f, center.Y);
        host.MoveTo(eastPt);
        Assert.Equal(1, menu.HighlightedIndex);
        Assert.Equal("east", hovered?.Id);
        Assert.Equal("1", host.FindBySlot("arc-radial-menu")?.GetAttribute("data-active-index"));

        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(menu.SectorScaleOf(1) > 1.025, $"Expected highlighted sector spring scale near 1.04, got {menu.SectorScaleOf(1):F4}");
        Assert.Equal(buildsAfterMount, menu.BuildCount);

        // 2. Hover disabled South sector -> clears highlight (disabled cannot be highlighted)
        var southPt = new Point(center.X, center.Y + 84f);
        host.MoveTo(southPt);
        Assert.Equal(-1, menu.HighlightedIndex);
        Assert.Null(hovered);

        // Clicking disabled sector does not invoke
        host.ClickAt(southPt);
        Assert.Null(selected);

        // 3. Click East sector -> invokes OnInvoke + OnItemSelected with zero DOM rebuilds
        host.ClickAt(eastPt);
        Assert.True(invokeRan);
        Assert.Equal("east", selected?.Id);
        Assert.Equal(buildsAfterMount, menu.BuildCount);

        // 4. Click center dead zone -> closes menu (data-open="false") and runs exit spring with zero DOM rebuilds
        host.ClickAt(center);
        Assert.False(menu.CurrentIsOpen);
        Assert.Equal("false", host.FindBySlot("arc-radial-menu")?.GetAttribute("data-open"));
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, menu.RingOpacity, 2);
        Assert.Equal(buildsAfterMount, menu.BuildCount);

        // 5. Click collapsed hub -> reopens with snappy spring expansion (0.86 -> 1.0)
        host.ClickAt(center);
        Assert.True(menu.CurrentIsOpen);
        Assert.Equal("true", host.FindBySlot("arc-radial-menu")?.GetAttribute("data-open"));
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, menu.RingOpacity, 2);
        Assert.True(Math.Abs(menu.RingScale - 1.0) < 0.02);
        Assert.Equal(buildsAfterMount, menu.BuildCount);
    }

    [Fact]
    public void MarkingGesture_FlickBeyondRingSelects_DeadZoneCancels_AndHoldTimerOpens()
    {
        using var host = new ArcTestHost(width: 640f, height: 360f);
        RadialMenuItem? chosen = null;

        var zone = new RadialMenuTriggerZone
        {
            Label = "Edit",
            Class = "h-[300px] w-[600px]",
            Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold,
            DrawGestureTrail = true,
            Items =
            [
                new("copy", "Copy", ArcIcons.Copy),
                new("redo", "Redo", ArcIcons.Redo2),
                new("paste", "Paste", ArcIcons.ClipboardPaste),
                new("undo", "Undo", ArcIcons.Undo2),
            ],
            OnItemSelected = item => chosen = item,
        };
        host.Mount(zone);

        var zoneEl = host.FindBySlot("arc-radial-menu-zone")!;
        var box = zoneEl.GetBoundingClientRect();
        var origin = new Point(box.X + 260f, box.Y + 150f);

        // 1. Right-press opens menu at pointer; flick 210px East (far beyond outer radius 124) & release -> chooses Redo
        host.PointerDown(origin, PointerButtons.Right);
        Assert.True(zone.IsOpenState);
        var farEast = new Point(origin.X + 210f, origin.Y);
        host.PointerMove(farEast, PointerButtons.Right);
        Assert.Equal(1, zone.FloatingMenu?.HighlightedIndex);
        host.PointerUp(farEast, PointerButtons.Right);
        Assert.Equal("redo", chosen?.Id);
        Assert.False(zone.IsOpenState);

        // 2. Right-press, drag out East, then return inside dead zone & release -> cancels without choosing
        chosen = null;
        host.PointerDown(origin, PointerButtons.Right);
        Assert.True(zone.IsOpenState);
        host.PointerMove(new Point(origin.X + 90f, origin.Y), PointerButtons.Right);
        host.PointerMove(new Point(origin.X + 10f, origin.Y), PointerButtons.Right);
        host.PointerUp(new Point(origin.X + 10f, origin.Y), PointerButtons.Right);
        Assert.Null(chosen);
        Assert.False(zone.IsOpenState);

        // 3. Plain right-click (never leaves dead zone) -> keeps menu open for click!
        host.PointerDown(origin, PointerButtons.Right);
        host.PointerUp(origin, PointerButtons.Right);
        Assert.True(zone.IsOpenState);
        zone.CloseMenu();
        host.Frame();
        Assert.False(zone.IsOpenState);

        // 4. Press-and-hold 400ms with left button opens menu at press point
        host.PointerDown(origin, PointerButtons.Left);
        host.AdvanceClock(200);
        Assert.False(zone.IsOpenState);
        host.AdvanceClock(250);
        Assert.True(zone.IsOpenState);
        host.PointerMove(new Point(origin.X, origin.Y - 100f), PointerButtons.Left); // North = Copy
        host.PointerUp(new Point(origin.X, origin.Y - 100f), PointerButtons.Left);
        Assert.Equal("copy", chosen?.Id);
    }

    [Fact]
    public void KeyboardNavigation_ArrowsHomeEndTypeAheadEnterEscape_SkipsDisabled()
    {
        using var host = new ArcTestHost(width: 400f, height: 400f);
        RadialMenuItem? chosen = null;

        var menu = new RadialMenu
        {
            CenterLabel = "Tools",
            CloseOnSelect = true,
            Items =
            [
                new("select", "Select", ArcIcons.Move),
                new("locked", "Locked", ArcIcons.Lock, Disabled: true),
                new("pen", "Pen", ArcIcons.Pencil),
                new("duplicate", "Duplicate", ArcIcons.Copy),
            ],
            OnItemSelected = item => chosen = item,
        };
        host.Mount(menu);

        var root = host.FindBySlot("arc-radial-menu")!;

        // ArrowRight starts at index 0 (Select), next ArrowRight skips disabled index 1 -> lands on 2 (Pen)
        host.KeyDown(root, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(0, menu.HighlightedIndex);
        host.KeyDown(root, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(2, menu.HighlightedIndex);

        // End jumps to last enabled (Duplicate = 3), Home jumps to first enabled (Select = 0)
        host.KeyDown(root, PhysicalKey.End, "End");
        Assert.Equal(3, menu.HighlightedIndex);
        host.KeyDown(root, PhysicalKey.Home, "Home");
        Assert.Equal(0, menu.HighlightedIndex);

        // ArrowLeft wraps to 3 (Duplicate)
        host.KeyDown(root, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(3, menu.HighlightedIndex);

        // Type-ahead 'p' jumps to Pen (2)
        host.KeyDown(root, PhysicalKey.KeyP, "p");
        Assert.Equal(2, menu.HighlightedIndex);

        // Enter invokes Pen and closes (CloseOnSelect = true)
        host.KeyDown(root, PhysicalKey.Enter, "Enter");
        Assert.Equal("pen", chosen?.Id);
        Assert.False(menu.CurrentIsOpen);

        // Reopen and press Escape -> closes
        menu.OpenMenu(animate: false);
        Assert.True(menu.CurrentIsOpen);
        host.KeyDown(root, PhysicalKey.Escape, "Escape");
        Assert.False(menu.CurrentIsOpen);
    }

    [Fact]
    public void GalleryDemoRegistration_AndMvvmControls_WorkEndToEnd()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "radial-menu");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.Equal(5, spec.Examples.Count);
        Assert.Equal("Canvas tools", spec.Examples[0].Title);
        Assert.Equal("Sector layout", spec.Examples[1].Title);
        Assert.Equal("Marking menus", spec.Examples[2].Title);
        Assert.Equal("Custom item content", spec.Examples[3].Title);
        Assert.Equal("Commands and dynamic tools", spec.Examples[4].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 18);

        // Mount MvvmDemo and verify Add/Remove tool + Lock canvas switch
        using var host = new ArcTestHost(width: 680f, height: 420f);
        host.Mount(new RadialMenuDemo.MvvmDemo());
        Assert.Equal(5, host.FindAllBySlot("arc-radial-menu-item").Count);

        var addBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Add a tool", StringComparison.Ordinal)).First();
        host.Click(addBtn);
        Assert.Equal(6, host.FindAllBySlot("arc-radial-menu-item").Count);

        var removeBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Remove a tool", StringComparison.Ordinal)).First();
        host.Click(removeBtn);
        Assert.Equal(5, host.FindAllBySlot("arc-radial-menu-item").Count);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: 8-tool Canvas Tools ring + 180° Sector arc + Color Swatches
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 720f,
            height: 680f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildShowcaseGrid(),
            outPath: Path.Combine(ShotDir, "RadialMenu_default.png"));

        // 2. Interactive state: Hovered stepped-out active sector + Pressed sector + Live Marking Gesture trail
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "RadialMenu_interactive.png"));

        // 3. Dark theme state: full ring + 180° Sector + Color Swatches in dark appearance
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 720f,
                height: 680f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildShowcaseGrid(),
                outPath: Path.Combine(ShotDir, "RadialMenu_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "RadialMenu_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RadialMenu_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RadialMenu_dark.png")).Length > 2_000);
    }

    private static Node BuildShowcaseGrid()
    {
        RadialMenuItem[] tools =
        [
            new("select", "Select", ArcIcons.Move),
            new("pen", "Pen", ArcIcons.Pencil),
            new("text", "Text", ArcIcons.Type),
            new("shape", "Shape", ArcIcons.Square),
            new("image", "Image", ArcIcons.Image),
            new("comment", "Comment", ArcIcons.MessageSquare),
            new("duplicate", "Duplicate", ArcIcons.Copy),
            new("delete", "Delete", ArcIcons.Trash2, Danger: true),
        ];

        RadialMenuItem[] sectorItems =
        [
            new("photo", "Photo", ArcIcons.Image),
            new("camera", "Camera", ArcIcons.Camera),
            new("file", "File", ArcIcons.File),
            new("link", "Link", ArcIcons.Link),
            new("note", "Note", ArcIcons.SquarePen),
        ];

        RadialMenuItem[] swatches =
        [
            new("coral", "Coral", SwatchColor: Color.FromRgb(0xF2, 0x66, 0x5A)),
            new("amber", "Amber", SwatchColor: Color.FromRgb(0xF5, 0xA5, 0x24)),
            new("lime", "Lime", SwatchColor: Color.FromRgb(0x7C, 0xC2, 0x3D)),
            new("teal", "Teal", SwatchColor: Color.FromRgb(0x14, 0xA3, 0x9A)),
            new("sky", "Sky", SwatchColor: Color.FromRgb(0x2E, 0x9B, 0xEA)),
            new("indigo", "Indigo", SwatchColor: Color.FromRgb(0x5B, 0x5B, 0xD6)),
            new("violet", "Violet", SwatchColor: Color.FromRgb(0x9A, 0x55, 0xE0)),
            new("rose", "Rose", SwatchColor: Color.FromRgb(0xE5, 0x48, 0x7D)),
        ];

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center gap-6",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center gap-2 rounded-[18px] border border-border bg-surface-muted p-6",
                            Children =
                            [
                                new RadialMenu
                                {
                                    Label = "Canvas tools",
                                    CenterLabel = "Tools",
                                    Items = tools,
                                },
                                new Text("Full ring (8 canvas tools)") { Class = "text-xs font-medium text-secondary" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-center gap-2 rounded-[18px] border border-border bg-surface-muted p-6",
                            Children =
                            [
                                new RadialMenu
                                {
                                    Label = "Highlight color",
                                    CenterLabel = "Sky",
                                    IsItemLabelVisible = false,
                                    SelectedId = "sky",
                                    Items = swatches,
                                },
                                new Text("Custom color swatches") { Class = "text-xs font-medium text-secondary" },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex w-full flex-col items-center gap-2 rounded-[18px] border border-border bg-surface-muted px-6 py-4",
                    Children =
                    [
                        new RadialMenu
                        {
                            Label = "Add to note",
                            CenterLabel = "Add",
                            StartAngle = -90,
                            SweepAngle = 180,
                            Items = sectorItems,
                        },
                        new Text("180° sector layout (StartAngle = -90, SweepAngle = 180)") { Class = "text-xs font-medium text-secondary -mt-12" },
                    ],
                },
            ],
        };
    }

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(720f, 380f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var hoveredRing = new RadialMenu
        {
            Label = "Canvas tools",
            CenterLabel = "Tools",
            Items =
            [
                new("select", "Select", ArcIcons.Move),
                new("pen", "Pen", ArcIcons.Pencil),
                new("text", "Text", ArcIcons.Type),
                new("shape", "Shape", ArcIcons.Square),
                new("image", "Image", ArcIcons.Image),
                new("comment", "Comment", ArcIcons.MessageSquare),
                new("duplicate", "Duplicate", ArcIcons.Copy),
                new("delete", "Delete", ArcIcons.Trash2, Danger: true),
            ],
        };

        var pressedMarkingRing = new RadialMenu
        {
            Label = "Edit",
            CenterLabel = "Edit",
            ShowGestureTrail = true,
            Items =
            [
                new("copy", "Copy", ArcIcons.Copy),
                new("redo", "Redo", ArcIcons.Redo2),
                new("paste", "Paste", ArcIcons.ClipboardPaste),
                new("undo", "Undo", ArcIcons.Undo2),
            ],
        };

        root.Mount(new Div
        {
            Class = "flex w-full items-center justify-center gap-6 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center gap-2 rounded-[18px] border border-border bg-surface-muted p-6",
                    Children =
                    [
                        hoveredRing,
                        new Text("Active sector hover (scale 1.04 + center label)") { Class = "text-xs font-medium text-secondary" },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col items-center gap-2 rounded-[18px] border border-border bg-surface-muted p-6",
                    Children =
                    [
                        pressedMarkingRing,
                        new Text("Live marking gesture flick + accent trail") { Class = "text-xs font-medium text-secondary" },
                    ],
                },
            ],
        });
        RunFrames(root);

        var plates = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-radial-menu-plate");
        Assert.Equal(2, plates.Count);

        // Hover index 1 ("Pen", 45° NE) on left ring -> full highlight + spring step-out
        var box0 = plates[0].GetBoundingClientRect();
        var dir45 = RadialMenuLayout.Direction(45.0);
        var hoverPt = new Point(box0.Center.X + (float)(dir45.X * 84.0), box0.Center.Y + (float)(dir45.Y * 84.0));

        // Start a live marking gesture from center -> East ("Redo") on right ring
        var box1 = plates[1].GetBoundingClientRect();
        var center1 = box1.Center;

        TimeSpan t = TimeSpan.FromMilliseconds(16);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, center1, PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(center1.X + 35f, center1.Y - 12f), PointerButtons.None, PointerButtons.Right, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(center1.X + 75f, center1.Y - 6f), PointerButtons.None, PointerButtons.Right, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(center1.X + 112f, center1.Y + 4f), PointerButtons.None, PointerButtons.Right, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        // Highlight index 1 ("Pen", 45° NE) on left ring without stealing mouse hover from right ring's live marking gesture
        hoveredRing.SetHighlightedIndex(1);
        _ = hoverPt;

        for (int i = 0; i < 25; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.Equal(1, hoveredRing.HighlightedIndex);
        Assert.True(hoveredRing.SectorScaleOf(1) > 1.03);
        Assert.True(pressedMarkingRing.IsGestureActive);
        Assert.Equal(1, pressedMarkingRing.HighlightedIndex);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RenderWithRealFonts(float width, float height, Color clear, Node node, string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(node);
        RunFrames(root);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }

    private static System.Collections.Generic.List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new System.Collections.Generic.List<Element>();
        var stack = new System.Collections.Generic.Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (predicate(e)) result.Add(e);
            for (int i = e.Children.Count - 1; i >= 0; i--) stack.Push(e.Children[i]);
        }
        return result;
    }
}
