using System;
using System.Collections.Generic;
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
/// 1:1 fidelity verification suite for <see cref="CardStack"/> covering TKCode.Arc math,
/// grab-point torque rotation, vertical rubber-band resistance, Pass/Keep stamp curves,
/// continuous underneath-card lift &amp; shade, velocity-projected throws vs Morph snap-back,
/// Undo from exit vector, deepest-first Reset, keyboard navigation, responsive compact/narrow layout,
/// zero per-frame DOM rebuilds, Gallery demo registration, and 2x real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class CardStackFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static CardStackFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void CardStackMath_MatchesTkCodeArcEquations_1To1()
    {
        // Constants match TKCode.Arc CardStackMath
        Assert.Equal(4, CardStackMath.Visible);
        Assert.Equal(12.0, CardStackMath.Peek);
        Assert.Equal(0.05, CardStackMath.Shrink);
        Assert.Equal(0.4, CardStackMath.Lift);
        Assert.Equal(160.0, CardStackMath.LiftDistance);
        Assert.Equal(0.065, CardStackMath.Rotate);
        Assert.Equal(500.0, CardStackMath.Flick);
        Assert.Equal(48.0, CardStackMath.FreeY);
        Assert.Equal(140.0, CardStackMath.StretchY);

        // Vertical rubber band: free within +/-48px, resisted asymptotically below 48+140=188px, exact inverse
        Assert.Equal(32.0, CardStackMath.ResistY(32.0), 10);
        Assert.Equal(-48.0, CardStackMath.ResistY(-48.0), 10);
        double resisted = CardStackMath.ResistY(160.0);
        Assert.True(resisted > 48.0 && resisted < 48.0 + 140.0);
        Assert.Equal(160.0, CardStackMath.UnresistY(resisted), 4);
        Assert.Equal(-160.0, CardStackMath.UnresistY(CardStackMath.ResistY(-160.0)), 4);

        // Lift, Presence, Shade, Stamps
        Assert.Equal(0.0, CardStackMath.LiftFor(0.0, 0.0), 10);
        Assert.Equal(1.0, CardStackMath.LiftFor(160.0, 0.0), 10);
        Assert.Equal(1.0, CardStackMath.LiftFor(0.0, 320.0), 10);
        Assert.Equal(1.0, CardStackMath.Presence(0.0), 10);
        Assert.Equal(1.0, CardStackMath.Presence(2.0), 10);
        Assert.Equal(0.5, CardStackMath.Presence(2.5), 10);
        Assert.Equal(0.0, CardStackMath.Presence(3.0), 10);
        Assert.Equal(0.0, CardStackMath.Shade(0.0), 10);
        Assert.Equal(0.5, CardStackMath.Shade(1.0), 10);
        Assert.Equal(1.0, CardStackMath.Shade(2.0), 10);

        Assert.Equal(0.0, CardStackMath.KeepStamp(16.0), 10);
        Assert.Equal(0.5, CardStackMath.KeepStamp(56.0), 10);
        Assert.Equal(1.0, CardStackMath.KeepStamp(96.0), 10);
        Assert.Equal(0.0, CardStackMath.PassStamp(-16.0), 10);
        Assert.Equal(0.5, CardStackMath.PassStamp(-56.0), 10);
        Assert.Equal(1.0, CardStackMath.PassStamp(-96.0), 10);

        // Release rules: short slow drag -> 0, far drag (> 35% of 320 = 112px) -> +1,
        // far drag flung back (> 300px/s opposite) -> 0, fast flick (> 500px/s, |dx| > 12) -> +1/-1
        Assert.Equal(0, CardStackMath.ReleaseDirection(50.0, 0.0, 100.0, 0.0, 320.0));
        Assert.Equal(1, CardStackMath.ReleaseDirection(120.0, 0.0, 20.0, 0.0, 320.0));
        Assert.Equal(0, CardStackMath.ReleaseDirection(120.0, 0.0, -450.0, 0.0, 320.0));
        Assert.Equal(1, CardStackMath.ReleaseDirection(24.0, 0.0, 620.0, -50.0, 320.0));
        Assert.Equal(-1, CardStackMath.ReleaseDirection(-24.0, 0.0, -620.0, 20.0, 320.0));

        // Exit geometry: distance = 1.6 * width, horizontal unit component clamped to >= 0.45
        var (ex, ey) = CardStackMath.ExitFor(10.0, 0.0, 20.0, -2000.0, 1, 320.0);
        double dist = Math.Sqrt((ex - 10.0) * (ex - 10.0) + ey * ey);
        Assert.Equal(320.0 * 1.6, dist, 3);
        Assert.True((ex - 10.0) / dist >= 0.449);
    }

    [Fact]
    public void DragPhysics_GrabPointTorque_Stamps_UnderneathLift_SnapBack_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 520f, height: 500f);
        var stack = new CardStack
        {
            Label = "Destinations",
            Items = CardStackDemo.DestinationItems,
            ItemTemplate = CardStackDemo.BuildDestinationCard,
        };
        host.Mount(stack);

        // Realizes ONLY top 4 cards out of 6
        var cards = host.FindAllBySlot("arc-card-stack-card");
        Assert.Equal(4, cards.Count);

        var stage = host.FindBySlot("arc-card-stack-stage")!;
        var stageRect = stage.GetBoundingClientRect();

        // 1. Grab TOP half of top card and drag rightward (+80px, +90px) -> ZERO DOM rebuilds!
        int buildsBeforeDrag = stack.BuildCount;
        float topGrabX = stageRect.X + stageRect.Width * 0.5f;
        float topGrabY = stageRect.Y + 60f; // upper half (< 152px)

        host.PointerDown(new Point(topGrabX, topGrabY));
        for (int step = 1; step <= 8; step++)
        {
            host.PointerMove(new Point(topGrabX + step * 10f, topGrabY + step * 11.25f));
        }

        Assert.Equal(buildsBeforeDrag, stack.BuildCount);
        Assert.True(stack.TryGetCardMotion(0, out double x0, out double y0, out _, out _, out double tilt0, out double keep0, out double pass0));
        Assert.Equal(80.0, x0, 1);
        Assert.True(y0 > 48.0 && y0 < 90.0, $"Expected rubber-band resisted Y in (48, 90), got {y0:F2}");
        Assert.Equal(1.0, tilt0, 6); // top half -> clockwise tilt (+1)
        Assert.Equal(CardStackMath.KeepStamp(80.0), keep0, 3);
        Assert.Equal(0.0, pass0, 6);

        // Advance clock while holding -> card behind (index 1) rises toward 1 - lift*0.4 with ZERO DOM rebuilds!
        for (int i = 0; i < 16; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsBeforeDrag, stack.BuildCount);
        Assert.True(stack.TryGetCardMotion(1, out _, out _, out double depth1, out _, out _, out _, out _));
        Assert.True(depth1 < 0.88, $"Expected underneath card 1 to rise below 0.88, got {depth1:F3}");

        // Release below commit threshold (80px < 112px, paused so velocity is stale -> 0) -> snaps back with ZERO rebuilds!
        host.AdvanceClock(80); // pause > 60ms staleness window
        host.PointerUp(new Point(topGrabX + 80f, topGrabY + 90f));
        Assert.Equal(0, stack.CurrentIndex);
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsBeforeDrag, stack.BuildCount);
        Assert.True(stack.TryGetCardMotion(0, out double snappedX, out double snappedY, out _, out _, out _, out _, out _));
        Assert.True(Math.Abs(snappedX) < 1.0 && Math.Abs(snappedY) < 1.0, $"Expected card to snap home, got ({snappedX:F2}, {snappedY:F2})");
        Assert.True(stack.TryGetCardMotion(1, out _, out _, out double settledDepth1, out _, out _, out _, out _));
        Assert.True(Math.Abs(settledDepth1 - 1.0) < 0.02, $"Expected underneath card 1 to sink back to depth 1.0, got {settledDepth1:F3}");

        // 2. Grab BOTTOM half of top card and drag leftward -> opposite grab-point torque (-1) and Pass stamp!
        float bottomGrabY = stageRect.Y + 240f; // lower half (> 152px)
        host.PointerDown(new Point(topGrabX, bottomGrabY));
        host.PointerMove(new Point(topGrabX - 72f, bottomGrabY));
        Assert.Equal(buildsBeforeDrag, stack.BuildCount);
        Assert.True(stack.TryGetCardMotion(0, out double negX, out _, out _, out _, out double bottomTilt, out double keepNeg, out double passNeg));
        Assert.Equal(-72.0, negX, 1);
        Assert.Equal(-1.0, bottomTilt, 6);
        Assert.Equal(0.0, keepNeg, 6);
        Assert.Equal(CardStackMath.PassStamp(-72.0), passNeg, 3);
        host.AdvanceClock(80);
        host.PointerUp(new Point(topGrabX - 72f, bottomGrabY));
    }

    [Fact]
    public void KeyboardNavigation_ThrowFlight_UndoFromExit_EmptyState_AndReset_Work1To1()
    {
        using var host = new ArcTestHost(width: 520f, height: 500f);
        var events = new List<string>();
        var stack = new CardStack
        {
            Label = "Destinations",
            LeftOutcome = "skipped",
            RightOutcome = "shortlisted",
            Items = CardStackDemo.DestinationItems.Take(3).ToArray(),
            ItemTemplate = CardStackDemo.BuildDestinationCard,
            OnDecided = (item, d) => events.Add($"decide:{item.Id}:{d}"),
            OnDecisionUndone = (item, d) => events.Add($"undo:{item.Id}:{d}"),
            OnReset = () => events.Add("reset"),
        };
        host.Mount(stack);

        var stage = host.FindBySlot("arc-card-stack-stage")!;

        // 1. Keyboard ArrowRight decides Lisbon -> starts flying
        host.KeyDown(stage, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, stack.CurrentIndex);
        Assert.True(stack.CanUndo);
        Assert.Equal("Lisbon shortlisted. 2 left.", stack.LastAnnouncement);
        Assert.Contains(0, stack.FlyingIndices);

        // Advance clock past throw fade (120ms delay + 220ms fade = 340ms) -> Lisbon finishes flying & recycles
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Empty(stack.FlyingIndices);

        // 2. Keyboard Backspace undoes Lisbon -> flies back from its exit vector!
        host.KeyDown(stage, PhysicalKey.Backspace, "Backspace");
        Assert.Equal(0, stack.CurrentIndex);
        Assert.False(stack.CanUndo);
        Assert.Equal("Lisbon restored.", stack.LastAnnouncement);
        Assert.True(stack.TryGetCardMotion(0, out double undoStartX, out _, out _, out _, out _, out _, out _));
        Assert.True(undoStartX > 100.0, $"Undone card should fly back from rightward exit vector, got x={undoStartX:F1}");

        // Settle Undo flight
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.True(stack.TryGetCardMotion(0, out double undoHomeX, out _, out _, out double undoHomeFade, out _, out _, out _));
        Assert.True(Math.Abs(undoHomeX) < 1.5, $"Expected undone card to settle home, got x={undoHomeX:F2}");
        Assert.Equal(1.0, undoHomeFade, 2);

        // 3. Decide all 3 cards via keyboard -> reaches reviewed empty state
        host.KeyDown(stage, PhysicalKey.ArrowLeft, "ArrowLeft");
        host.KeyDown(stage, PhysicalKey.ArrowRight, "ArrowRight");
        host.KeyDown(stage, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(3, stack.CurrentIndex);
        Assert.Contains("All cards reviewed.", stack.LastAnnouncement, StringComparison.Ordinal);

        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal("true", host.FindBySlot("arc-card-stack")?.GetAttribute("data-reviewed"));
        Assert.NotNull(host.FindBySlot("arc-card-stack-empty"));

        // 4. Click Start over -> deals cards back deepest-first and resets state
        host.Click(host.FindBySlot("arc-card-stack-reset")!);
        Assert.Equal(0, stack.CurrentIndex);
        Assert.False(stack.CanUndo);
        Assert.Equal("All cards are back in the stack.", stack.LastAnnouncement);
        Assert.Contains("reset", events);
    }

    [Fact]
    public void GalleryDemoRegistration_AndResponsiveBreakpoints_WorkEndToEnd()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "card-stack");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Shortlist", spec.Examples[0].Title);
        Assert.Equal("Custom actions & empty state", spec.Examples[1].Title);
        Assert.Equal("Product listing review", spec.Examples[2].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // Narrow 320px host triggers both compact (< 416px) and narrow (< 360px icon-only Undo)
        using var host = new ArcTestHost(width: 320f, height: 480f);
        host.Mount(new CardStack
        {
            Items = CardStackDemo.DestinationItems,
            ItemTemplate = CardStackDemo.BuildDestinationCard,
        });

        var root = host.FindBySlot("arc-card-stack")!;
        Assert.Equal("true", root.GetAttribute("data-compact"));
        Assert.Equal("true", root.GetAttribute("data-narrow"));
        var undoBtn = host.FindBySlot("arc-card-stack-undo")!;
        Assert.DoesNotContain("Undo", undoBtn.TextContent, StringComparison.Ordinal);
        Assert.Equal("Undo", undoBtn.GetAttribute("aria-label"));
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: Shortlist hero + Product listing review side by side
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 820f,
            height: 490f,
            clear: ArcThemeManager.Tokens.Background,
            node: new Div
            {
                Class = "flex h-full w-full items-start justify-center gap-10 bg-background p-7",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-[360px] flex-col items-center",
                        Children = [new CardStackDemo.ShortlistDemo()],
                    },
                    new Div
                    {
                        Class = "flex w-[360px] flex-col items-center",
                        Children = [new CardStackDemo.ProductReviewDemo()],
                    },
                ],
            },
            outPath: Path.Combine(ShotDir, "CardStack_default.png"));

        // 2. Interactive mid-swipe state: LEFT card dragged right (+96px -> Keep stamp + tilt + rising card behind),
        //    RIGHT card dragged left (-96px -> Pass stamp + opposite tilt + rising card behind)
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "CardStack_interactive.png"));

        // 3. Dark theme state: Shortlist + Product listing review rendered in dark appearance
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 820f,
                height: 490f,
                clear: ArcThemeManager.Tokens.Background,
                node: new Div
                {
                    Class = "flex h-full w-full items-start justify-center gap-10 bg-background p-7",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex w-[360px] flex-col items-center",
                            Children = [new CardStackDemo.ShortlistDemo()],
                        },
                        new Div
                        {
                            Class = "flex w-[360px] flex-col items-center",
                            Children = [new CardStackDemo.ProductReviewDemo()],
                        },
                    ],
                },
                outPath: Path.Combine(ShotDir, "CardStack_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "CardStack_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "CardStack_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "CardStack_dark.png")).Length > 2_000);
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
        pipeline.SetViewport(new Size(1060f, 540f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var passStack = new CardStack
        {
            Label = "Candidates (Pass swipe)",
            LeftLabel = "Not now",
            RightLabel = "Interview",
            Items = CardStackDemo.CandidateItems,
            ItemTemplate = static item => new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center gap-3.5 p-6 text-center",
                Children =
                [
                    new Avatar { Name = item.Title, Size = ControlSize.Large, Class = "size-16 text-lg" },
                    new AwAUI.UI.Text(item.Title) { Class = "text-[18px] font-medium text-foreground" },
                    new AwAUI.UI.Text(item.Subtitle ?? "") { Class = "text-[14px] text-secondary" },
                ],
            },
        };

        var keepStack = new CardStack
        {
            Label = "Destinations (Keep swipe)",
            LeftLabel = "Pass",
            RightLabel = "Keep",
            Items = CardStackDemo.DestinationItems,
            ItemTemplate = CardStackDemo.BuildDestinationCard,
        };

        root.Mount(new Div
        {
            Class = "flex h-full w-full items-start justify-center gap-24 bg-background px-16 pt-12 pb-8",
            Children =
            [
                new Div
                {
                    Class = "flex w-[360px] flex-col items-center gap-3",
                    Children =
                    [
                        passStack,
                        new AwAUI.UI.Text("Dragging left (-96 px · Not now stamp · Grace rising)") { Class = "text-xs text-secondary" },
                    ],
                },
                new Div
                {
                    Class = "flex w-[360px] flex-col items-center gap-3",
                    Children =
                    [
                        keepStack,
                        new AwAUI.UI.Text("Dragging right (+96 px · Keep stamp · Kyoto rising)") { Class = "text-xs text-secondary" },
                    ],
                },
            ],
        });
        RunFrames(root);

        var stages = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-card-stack-stage");
        Assert.Equal(2, stages.Count);

        var r0 = stages[0].GetBoundingClientRect();
        var r1 = stages[1].GetBoundingClientRect();
        TimeSpan t = TimeSpan.FromMilliseconds(16);

        // Drag LEFT stack outward leftward (-96px, -10px) -> "Not now" stamp + counter-clockwise tilt + Grace rising
        float x0 = r0.X + r0.Width * 0.5f;
        float y0 = r0.Y + 80f;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(x0, y0), PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(x0, y0), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(x0 - 96f, y0 - 10f), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));

        // Drag RIGHT stack outward rightward (+96px, -12px) -> "Keep" stamp + clockwise tilt + Kyoto rising
        float x1 = r1.X + r1.Width * 0.5f;
        float y1 = r1.Y + 80f;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(x1, y1), PointerButtons.None, PointerButtons.None, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, new Point(x1, y1), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(x1 + 96f, y1 - 12f), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));

        // Advance clock so shadow lift and underneath card depth springs settle cleanly for the snapshot
        for (int i = 0; i < 20; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(keepStack.TryGetCardMotion(0, out double kx, out _, out _, out _, out _, out double kStamp, out _));
        Assert.Equal(96.0, kx, 1);
        Assert.Equal(1.0, kStamp, 2);

        Assert.True(passStack.TryGetCardMotion(0, out double px0, out _, out _, out _, out _, out _, out double pStamp));
        Assert.Equal(-96.0, px0, 1);
        Assert.Equal(1.0, pStamp, 2);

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

    private static List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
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
