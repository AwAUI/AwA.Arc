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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class ImageTrailFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static ImageTrailModel CreateModel(int capacity = 6)
        => new(capacity) { Spacing = 50.0, Lifetime = 0.5, Pictures = 3 };

    // --- ImageTrailModel algorithmic 1:1 parity tests (matching TKCode.Arc ImageTrailTests) ---

    [Fact]
    public void Model_FirstPointDropsImmediately_ThenEveryExactSpacing()
    {
        var model = CreateModel();
        Assert.Equal(1, model.MoveTo(0, 0));
        Assert.Equal(0, model.MoveTo(30, 0));
        Assert.Equal(1, model.MoveTo(60, 0));
        Assert.Equal(50.0, model.X(1), precision: 9);
        Assert.Equal(1, model.MoveTo(100, 0));
        Assert.Equal(100.0, model.X(2), precision: 9);
    }

    [Fact]
    public void Model_FastFlickLeavesEvenInterpolatedTrail()
    {
        var model = CreateModel(capacity: 10);
        model.MoveTo(0, 0);
        Assert.Equal(4, model.MoveTo(0, 210));
        for (int i = 1; i <= 4; i++)
        {
            Assert.Equal(i * 50.0, model.Y(i), precision: 9);
        }
    }

    [Fact]
    public void Model_PicturesCycleInOrder_AndOldestGivesWay()
    {
        var model = CreateModel(capacity: 4);
        for (int x = 0; x <= 250; x += 50)
        {
            model.MoveTo(x, 0);
        }
        Assert.Equal(6, model.Dropped);
        Assert.Equal(4, model.LiveCount);
        Assert.Equal(4 % 3, model.Picture(0));
        Assert.Equal(5 % 3, model.Picture(1));
        Assert.Equal(2, model.Oldest);
    }

    [Fact]
    public void Model_MoveLongerThanPoolDropsOnlyLastCapacityPictures()
    {
        var model = CreateModel(capacity: 3);
        model.MoveTo(0, 0);
        Assert.Equal(3, model.MoveTo(1000, 0));
        Assert.Equal(900.0, model.X(1), precision: 9);
        Assert.Equal(950.0, model.X(2), precision: 9);
        Assert.Equal(1000.0, model.X(0), precision: 9);
    }

    [Fact]
    public void Model_LiftingPointerStartsFreshPath()
    {
        var model = CreateModel();
        model.MoveTo(0, 0);
        model.Lift();
        Assert.Equal(1, model.MoveTo(500, 500));
        Assert.Equal(500.0, model.X(1), precision: 9);
        Assert.Equal(500.0, model.Y(1), precision: 9);
    }

    [Fact]
    public void Model_PicturePopsInWithOvershoot_Rests_AndSinksAway()
    {
        var model = CreateModel();
        model.MoveTo(0, 0);

        model.Pose(0, moves: true, out double opacity, out double scale, out double sink);
        Assert.Equal(0.0, opacity, precision: 9);
        Assert.Equal(0.6, scale, precision: 9);
        Assert.Equal(0.0, sink, precision: 9);

        model.Step(ImageTrailModel.EnterSeconds * 0.7);
        model.Pose(0, moves: true, out _, out scale, out _);
        Assert.True(scale > 1.0, $"Expected overshoot scale > 1.0 during pop-in, got {scale:F4}");

        model.Step(0.2);
        model.Pose(0, moves: true, out opacity, out scale, out sink);
        Assert.Equal(1.0, opacity, precision: 9);
        Assert.Equal(1.0, scale, precision: 9);
        Assert.Equal(0.0, sink, precision: 9);

        model.Step(0.5);
        model.Pose(0, moves: true, out opacity, out scale, out sink);
        Assert.True(opacity < 1.0, $"Expected fading opacity < 1.0, got {opacity:F4}");
        Assert.True(scale < 1.0, $"Expected shrinking scale < 1.0, got {scale:F4}");
        Assert.True(sink > 0.0, $"Expected downward sink > 0, got {sink:F4}");

        Assert.False(model.Step(1.0));
        Assert.Equal(0, model.LiveCount);
    }

    [Fact]
    public void Model_ReducedMotionOnlyFadesWithoutPopOrSink()
    {
        var model = CreateModel();
        model.MoveTo(0, 0);
        model.Step(0.05);
        model.Pose(0, moves: false, out double opacity, out double scale, out double sink);
        Assert.InRange(opacity, 0.01, 0.99);
        Assert.Equal(1.0, scale, precision: 9);
        Assert.Equal(0.0, sink, precision: 9);

        // Exit phase under reduced motion also fades without scaling or sinking
        model.Step(0.65);
        model.Pose(0, moves: false, out opacity, out scale, out sink);
        Assert.InRange(opacity, 0.01, 0.99);
        Assert.Equal(1.0, scale, precision: 9);
        Assert.Equal(0.0, sink, precision: 9);
    }

    // --- Component interaction, accessibility, motion levels, and zero-DOM-rebuild tests ---

    [Fact]
    public void ImageTrail_PointerMoveLeavesPicturesThatFade_WithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 600f, height: 400f);
        var trail = new ImageTrail
        {
            Width = 400f,
            Height = 300f,
            Spacing = 40.0,
            Sources = ImageTrailArt.DefaultPhotos,
            Children = [new UIText("Move here") { Id = "trail-heading" }],
        };
        host.Mount(trail);

        var rootBefore = host.FindBySlot("arc-image-trail")!;
        var surfaceBefore = host.FindBySlot("arc-image-trail-canvas") as DrawingSurfaceElement;
        Assert.NotNull(surfaceBefore);
        Assert.Equal("image trail", rootBefore.GetAttribute("aria-roledescription"));
        Assert.Equal("Image trail", rootBefore.GetAttribute("aria-label"));
        Assert.Equal(0, trail.VisibleImages);

        var r = rootBefore.GetBoundingClientRect();
        for (float x = 20f; x <= 220f; x += 10f)
        {
            host.MoveTo(new Point(r.Left + x, r.Top + 100f));
        }

        Assert.Equal(6, trail.VisibleImages);

        // Step 2 full seconds in 16ms frames — all pictures should fade and expire with zero DOM rebuilds
        for (int i = 0; i < 125; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(0, trail.VisibleImages);
        Assert.Same(rootBefore, host.FindBySlot("arc-image-trail"));
        Assert.Same(surfaceBefore, host.FindBySlot("arc-image-trail-canvas"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ImageTrail_ArrowKeysEnterSpaceEscape_WalkVirtualCursorAndClear()
    {
        using var host = new SpecialTestHost(width: 600f, height: 400f);
        var trail = new ImageTrail
        {
            Width = 400f,
            Height = 300f,
            Spacing = 40.0,
            Sources = ImageTrailArt.DefaultPhotos,
            Children = [new UIText("Keyboard trail")],
        };
        host.Mount(trail);

        var rootEl = host.FindBySlot("arc-image-trail")!;
        rootEl.Focus();
        host.Frame();

        host.KeyDown(rootEl, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, trail.DroppedCount);
        Assert.InRange(trail.Model.X(0), 199.0, 201.0);

        // Second ArrowRight crosses 40px spacing (24 + 24 = 48 >= 40)
        host.KeyDown(rootEl, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(2, trail.DroppedCount);

        // Enter drops immediately at virtual cursor
        host.KeyDown(rootEl, PhysicalKey.Enter, "Enter");
        Assert.Equal(3, trail.DroppedCount);

        // Shift+ArrowRight jumps 72px (3 * 24)
        host.KeyDown(rootEl, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.True(trail.DroppedCount >= 4);

        // Escape clears the trail
        host.KeyDown(rootEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(0, trail.VisibleImages);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ImageTrail_MotionOffSuppressesTrail_AndEmptySourcesDropsNothing()
    {
        using var host = new SpecialTestHost(width: 600f, height: 400f);
        var motionOff = new ImageTrail
        {
            Width = 300f,
            Height = 200f,
            MotionLevelOverride = ArcMotionLevel.Off,
            Sources = ImageTrailArt.DefaultPhotos,
            Children = [new UIText("Motion off")],
        };
        var emptySources = new ImageTrail
        {
            Width = 300f,
            Height = 200f,
            Sources = [],
            Children = [new UIText("No pictures")],
        };
        host.Mount(new Div
        {
            Class = "flex flex-col gap-4",
            Children = [motionOff, emptySources],
        });

        var r1 = host.FindAllBySlot("arc-image-trail")[0].GetBoundingClientRect();
        host.MoveTo(new Point(r1.Left + 20f, r1.Top + 20f));
        host.MoveTo(new Point(r1.Left + 200f, r1.Top + 140f));
        Assert.Equal(0, motionOff.VisibleImages);

        emptySources.DropAt(new Point(40f, 40f));
        Assert.Equal(0, emptySources.VisibleImages);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ImageTrail_ContentRemainsClickableUnderTrail_AndSupportsBitmapsAndLegacyCards()
    {
        using var host = new SpecialTestHost(width: 720f, height: 480f);
        int clicks = 0;

        using var customBmp = new Bitmap(new PixelSize(32, 24), PixelFormat.Rgba8888);
        for (int y = 0; y < 24; y++)
        {
            var row = customBmp.GetRow(y);
            for (int x = 0; x < 32; x++)
            {
                int o = x * 4;
                row[o] = 0x3B;
                row[o + 1] = 0x82;
                row[o + 2] = 0xF6;
                row[o + 3] = 0xFF;
            }
        }

        var trail = new ImageTrail
        {
            Width = 360f,
            Height = 260f,
            MaxImages = 3,
            Spacing = 32.0,
            Sources = [ImageTrailPicture.FromBitmap(customBmp, "Blue plate"), ImageTrailPicture.Placeholder()],
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    OnClick = _ => clicks++,
                    Children = [new UIText("Open album")],
                },
            ],
        };
        var legacy = new ImageTrail
        {
            Width = 300f,
            Height = 200f,
            Cards =
            [
                new ImageTrailCard("Amber", Color.FromRgba(0xB4, 0x53, 0x09, 0xFF), Color.FromRgba(0xFD, 0xE6, 0x8A, 0xFF)),
            ],
        };

        host.Mount(new Div { Class = "flex gap-4", Children = [trail, legacy] });

        var cta = host.FindAll(static e => e.Tag == "button" && e.TextContent == "Open album")[0];
        host.Click(cta);
        Assert.Equal(1, clicks);

        var r = host.FindAllBySlot("arc-image-trail")[0].GetBoundingClientRect();
        for (float x = 20f; x <= 320f; x += 15f)
        {
            host.MoveTo(new Point(r.Left + x, r.Top + 120f));
        }
        Assert.Equal(3, trail.VisibleImages);

        legacy.SweepDemo();
        Assert.True(legacy.VisibleImages > 0);
        host.AdvanceClock(120);

        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.Empty(host.Diagnostics);
    }

    // --- 2x Retina Real-Font Visual Verification Screenshots ---

    [Fact]
    public void ImageTrail_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview ("Field notes") + Dense ("Studio snapshots")
        RenderVisualShot(
            Path.Combine(ShotDir, "ImageTrail_default.png"),
            width: 760f,
            height: 684f,
            appearance: ArcAppearance.Light,
            rootNode: BuildShowcaseStage());

        // 2. Interactive Light state: Mid-sweep across both Preview (4:3 landscapes) and Dense (1:1 squares)
        RenderVisualShot(
            Path.Combine(ShotDir, "ImageTrail_interactive.png"),
            width: 760f,
            height: 684f,
            appearance: ArcAppearance.Light,
            rootNode: BuildShowcaseStage(),
            interact: (root, clock, runFrame) =>
            {
                var trails = FindAllBySlot(root.RootElement, "arc-image-trail");
                SweepNaturalArc(root, clock, runFrame, trails[0], steps: 26, msPerStep: 24, startX: 0.14f, endX: 0.86f, baseY: 0.62f, arcAmp: 0.30f, settleMs: 60);
                SweepNaturalArc(root, clock, runFrame, trails[1], steps: 20, msPerStep: 24, startX: 0.16f, endX: 0.84f, baseY: 0.56f, arcAmp: 0.22f, settleMs: 180);
            });

        // 3. Dark theme state: Active trails + keyboard focus ring on Preview + tight trail on Dense
        RenderVisualShot(
            Path.Combine(ShotDir, "ImageTrail_dark.png"),
            width: 760f,
            height: 684f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildShowcaseStage(),
            interact: (root, clock, runFrame) =>
            {
                var trails = FindAllBySlot(root.RootElement, "arc-image-trail");
                SweepNaturalArc(root, clock, runFrame, trails[0], steps: 24, msPerStep: 24, startX: 0.15f, endX: 0.85f, baseY: 0.58f, arcAmp: 0.26f, settleMs: 60);
                SweepNaturalArc(root, clock, runFrame, trails[1], steps: 20, msPerStep: 24, startX: 0.18f, endX: 0.82f, baseY: 0.56f, arcAmp: 0.20f, settleMs: 180);
                trails[0].Focus();
                runFrame();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ImageTrail_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ImageTrail_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ImageTrail_dark.png")));
    }

    private static Node BuildShowcaseStage()
    {
        var preview = new ImageTrail
        {
            Label = "Field notes, autumn",
            Height = 360f,
            MaxWidth = 720f,
            Class = "w-full cursor-crosshair border border-border bg-surface",
            Sources = ImageTrailArt.DefaultPhotos,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 6px; padding: 24px;",
                    Children =
                    [
                        new UIText("Field notes")
                        {
                            Class = "font-semibold tracking-tight text-foreground text-center",
                            Style = "font-size: 40px; line-height: 1.1;",
                        },
                        new UIText("Twelve walks, one season")
                        {
                            Class = "text-sm text-secondary text-center",
                        },
                    ],
                },
            ],
        };

        var dense = new ImageTrail
        {
            Label = "Studio snapshots",
            Height = 260f,
            MaxWidth = 560f,
            ImageSize = 84f,
            Spacing = 36.0,
            Lifetime = TimeSpan.FromMilliseconds(500),
            MaxImages = 10,
            Class = "w-full cursor-crosshair border-0 bg-surface-muted",
            Sources = ImageTrailArt.DefaultSquares,
            Children =
            [
                new UIText("Studio snapshots")
                {
                    Class = "text-secondary text-center",
                    Style = "font-size: 18px; line-height: 1.3;",
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center bg-background",
            Style = "gap: 24px; padding: 20px;",
            Children = [preview, dense],
        };
    }

    private static void SweepNaturalArc(
        UIRoot root,
        ManualUIClock clock,
        Action runFrame,
        Element trailEl,
        int steps,
        int msPerStep,
        float startX,
        float endX,
        float baseY,
        float arcAmp,
        int settleMs = 110)
    {
        var rect = trailEl.GetBoundingClientRect();
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float x = rect.Left + rect.Width * (startX + (endX - startX) * t);
            float y = rect.Top + rect.Height * (baseY - arcAmp * MathF.Sin(t * MathF.PI * 1.15f) + 0.08f * MathF.Sin(t * MathF.PI * 2.4f));
            clock.Advance(TimeSpan.FromMilliseconds(msPerStep));
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move,
                PointerType.Mouse,
                1,
                new Point(x, y),
                PointerButtons.None,
                PointerButtons.None,
                KeyModifiers.None,
                clock.Now));
            runFrame();
        }
        // Advance a short beat so the final card settles cleanly while earlier cards hold/fade gracefully
        clock.Advance(TimeSpan.FromMilliseconds(settleMs));
        runFrame();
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
