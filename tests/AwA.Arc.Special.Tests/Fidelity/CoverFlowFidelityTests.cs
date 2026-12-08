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
public sealed class CoverFlowFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void Projection_PoseAndMatrix_MatchOfficialArcGeometryAndUnprojectRoundtrip()
    {
        // Centre cover: zero offset, zero yaw, unit scale
        var center = CoverFlowProjection.Pose(0.0, 180.0, 0.62, 52.0, 55.0, 0.86);
        Assert.Equal(0.0, center.OffsetX, 6);
        Assert.Equal(0.0, center.Yaw, 6);
        Assert.Equal(1.0, center.Scale, 6);

        // First right cover: offset = 0.62 * 180 = 111.6, yaw = +55, scale = 0.86
        var right1 = CoverFlowProjection.Pose(1.0, 180.0, 0.62, 52.0, 55.0, 0.86);
        Assert.Equal(111.6, right1.OffsetX, 6);
        Assert.Equal(55.0, right1.Yaw, 6);
        Assert.Equal(0.86, right1.Scale, 6);

        // Second right cover: offset = 111.6 + 52 = 163.6
        var right2 = CoverFlowProjection.Pose(2.0, 180.0, 0.62, 52.0, 55.0, 0.86);
        Assert.Equal(163.6, right2.OffsetX, 6);
        Assert.Equal(55.0, right2.Yaw, 6);
        Assert.Equal(0.86, right2.Scale, 6);

        // Symmetric left cover
        var left1 = CoverFlowProjection.Pose(-1.0, 180.0, 0.62, 52.0, 55.0, 0.86);
        Assert.Equal(-111.6, left1.OffsetX, 6);
        Assert.Equal(-55.0, left1.Yaw, 6);
        Assert.Equal(0.86, left1.Scale, 6);

        // Mid-transition interpolation at d = 0.5
        var mid = CoverFlowProjection.Pose(0.5, 180.0, 0.62, 52.0, 55.0, 0.86);
        Assert.Equal(55.8, mid.OffsetX, 6);
        Assert.Equal(27.5, mid.Yaw, 6);
        Assert.Equal(0.93, mid.Scale, 6);

        // Right-side cover perspective foreshortening: inner (left) edge is taller than outer (right) edge
        var mRight = CoverFlowProjection.CoverMatrix4x4(180.0, 180.0, 400.0 + right1.OffsetX, 110.0, right1.Scale, right1.Yaw, 650.0);
        var tl = CoverFlowProjection.Apply(in mRight, new Point(0f, 0f));
        var bl = CoverFlowProjection.Apply(in mRight, new Point(0f, 180f));
        var tr = CoverFlowProjection.Apply(in mRight, new Point(180f, 0f));
        var br = CoverFlowProjection.Apply(in mRight, new Point(180f, 180f));

        float leftEdgeH = bl.Y - tl.Y;
        float rightEdgeH = br.Y - tr.Y;
        Assert.True(leftEdgeH > rightEdgeH + 15f, $"Expected right cover's inner (left) edge ({leftEdgeH:F1}) to be taller than outer (right) edge ({rightEdgeH:F1}).");

        // Exact unprojection roundtrip for interior and corner points
        Point[] testPoints = [new(0f, 0f), new(90f, 90f), new(142.5f, 37.25f), new(180f, 180f)];
        foreach (var pt in testPoints)
        {
            var projected = CoverFlowProjection.Apply(in mRight, pt);
            Assert.True(CoverFlowProjection.TryUnproject(in mRight, projected, out var recovered));
            Assert.InRange(MathF.Abs(recovered.X - pt.X), 0f, 0.02f);
            Assert.InRange(MathF.Abs(recovered.Y - pt.Y), 0f, 0.02f);
        }

        // Rubber-band clamp resists past bounds asynchronously and never exceeds bound + dimension
        double stretched = CoverFlowProjection.RubberBandClamp(-4.0, 0.0, 11.0, 3.0);
        Assert.True(stretched < 0.0 && stretched > -3.0, $"Expected rubber-band stretch in (-3, 0), got {stretched:F3}.");

        // Fast flick (> 3 covers/s) always advances at least 1 cover even from small displacement
        int flickTarget = CoverFlowProjection.SelectSnapIndex(12, position: 4.05, velocity: 3.5, fromIndex: 4);
        Assert.Equal(5, flickTarget);
    }

    [Fact]
    public void CoverFlow_3DHomographyClickAndKeyboardNavigation_SelectAndInvokeAccurately()
    {
        using var host = new SpecialTestHost(width: 820f, height: 420f);
        int selected = -1;
        string? invokedTitle = null;

        var flow = new CoverFlow
        {
            DefaultSelectedIndex = 4,
            CoverWidth = 180f,
            OnSelectionChanged = (i, _) => selected = i,
            OnItemInvoked = (_, item) => invokedTitle = item.Title,
        };
        host.Mount(flow);

        var stage = host.FindBySlot("arc-cover-flow-stage")!;
        var stageRect = stage.GetBoundingClientRect();
        Assert.True(stageRect.Width > 600f && stageRect.Height > 220f, $"Unexpected stage bounds: {stageRect}");

        // 1. Click centred cover (index 4: "Glass Garden") -> invokes ItemInvoked
        var centerPt = new Point(stageRect.Left + stageRect.Width * 0.5f, stageRect.Top + 100f);
        DispatchClick(host, centerPt);
        Assert.Equal("Glass Garden", invokedTitle);

        // 2. Click first right side cover (offsetX = +111.6px) -> selects index 5 ("Slow Orbit")
        var rightCoverPt = new Point(stageRect.Left + stageRect.Width * 0.5f + 125f, stageRect.Top + 100f);
        DispatchClick(host, rightCoverPt);
        Assert.Equal(5, selected);

        // Advance spring to settle at index 5
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.InRange(Math.Abs(flow.CurrentPosition - 5.0), 0.0, 0.02);

        // 3. Click far-left stacked cover (e.g. ~2 covers left) -> selects cover directly via 3D homography
        var leftStackPt = new Point(stageRect.Left + stageRect.Width * 0.5f - 175f, stageRect.Top + 100f);
        DispatchClick(host, leftStackPt);
        Assert.True(selected < 5, $"Expected clicking left side cover to move left of 5, got {selected}.");

        // 4. Keyboard navigation: Home, End, PageDown, PageUp, ArrowLeft, ArrowRight, Enter
        host.KeyDown(stage, "Home");
        Assert.Equal(0, selected);

        host.KeyDown(stage, "PageDown");
        Assert.Equal(5, selected);

        host.KeyDown(stage, "ArrowRight");
        Assert.Equal(6, selected);

        host.KeyDown(stage, "ArrowLeft");
        Assert.Equal(5, selected);

        host.KeyDown(stage, "PageUp");
        Assert.Equal(0, selected);

        host.KeyDown(stage, "End");
        Assert.Equal(11, selected);

        invokedTitle = null;
        host.KeyDown(stage, "Enter");
        Assert.Equal("Second Summer", invokedTitle);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CoverFlow_DragFlickAndSpringSettle_AnimateWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 820f, height: 420f);
        int selected = 4;

        var flow = new CoverFlow
        {
            DefaultSelectedIndex = 4,
            CoverWidth = 180f,
            OnSelectionChanged = (i, _) => selected = i,
        };
        host.Mount(flow);

        var stageBefore = host.FindBySlot("arc-cover-flow-stage")!;
        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement)[0];
        var stageRect = stageBefore.GetBoundingClientRect();
        float startX = stageRect.Left + stageRect.Width * 0.5f;
        float y = stageRect.Top + 100f;

        // Pointer down + drag left by 120px across 3 frames (fast leftward drag moves forward to higher index)
        DispatchPointer(host, RawPointerEventType.Down, new Point(startX, y), PointerButtons.Left, 16);
        DispatchPointer(host, RawPointerEventType.Move, new Point(startX - 40f, y), PointerButtons.Left, 32);
        DispatchPointer(host, RawPointerEventType.Move, new Point(startX - 85f, y), PointerButtons.Left, 48);
        DispatchPointer(host, RawPointerEventType.Move, new Point(startX - 135f, y), PointerButtons.Left, 64);

        // During drag, continuous position moved smoothly with ZERO DOM rebuilds
        Assert.True(flow.CurrentPosition > 5.0, $"Expected drag left to advance position past 5.0, got {flow.CurrentPosition:F2}");
        Assert.Same(stageBefore, host.FindBySlot("arc-cover-flow-stage"));
        Assert.Same(surfaceBefore, host.FindAll(static e => e is DrawingSurfaceElement)[0]);

        // Release: flick momentum coasts past current position and springs cleanly to snap target
        DispatchPointer(host, RawPointerEventType.Up, new Point(startX - 135f, y), PointerButtons.None, 80);
        Assert.True(selected >= 6, $"Expected flick momentum to coast to index >= 6, got {selected}.");

        // Advance spring frames: verify element identity stays identical (zero per-frame DOM rebuilds)
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
            Assert.Same(surfaceBefore, host.FindAll(static e => e is DrawingSurfaceElement)[0]);
        }

        Assert.InRange(Math.Abs(flow.CurrentPosition - selected), 0.0, 0.01);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CoverFlow_ReflectionToggle_PaintsAndHidesFloorReflectionPixels()
    {
        int reflPixelsWith = MeasureReflectionBandPixels(showsReflection: true);
        int reflPixelsWithout = MeasureReflectionBandPixels(showsReflection: false);

        Assert.True(reflPixelsWith > 400, $"Expected visible floor reflection pixels when ShowsReflection=true, got {reflPixelsWith}.");
        Assert.True(reflPixelsWithout == 0, $"Expected zero reflection pixels when ShowsReflection=false, got {reflPixelsWithout}.");
    }

    [Fact]
    public void CoverFlow_ReducedMotion_JumpsImmediatelyWithoutSpringFrames()
    {
        using var host = new SpecialTestHost(width: 820f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        var flow = new CoverFlow { DefaultSelectedIndex = 2 };
        host.Mount(flow);

        host.Click(host.FindBySlot("arc-cover-flow-next")!);
        Assert.Equal(3.0, flow.CurrentPosition, 4);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CoverFlow_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview (square albums with reflections) + Books (2:3, 40deg, no reflection)
        RenderVisualShot(
            Path.Combine(ShotDir, "CoverFlow_default.png"),
            width: 860f,
            height: 820f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildSection(
                        "Preview — Albums (180px · 55° · Reflection)",
                        new CoverFlow
                        {
                            Label = "Albums",
                            DefaultSelectedIndex = 4,
                            CoverWidth = 180f,
                            CoverAspectRatio = 1f,
                            TiltAngle = 55f,
                            ShowsReflection = true,
                        }),
                    BuildSection(
                        "Books — Reading List (140px · 2:3 · 40° · No Reflection)",
                        new CoverFlow
                        {
                            Label = "Reading list",
                            DefaultSelectedIndex = 2,
                            CoverWidth = 140f,
                            CoverAspectRatio = 0.6667f,
                            TiltAngle = 40f,
                            ShowsReflection = false,
                            Items = CoverFlowArt.DefaultBooks,
                        }),
                ],
            });

        // 2. Interactive state: Mid-drag fractional perspective turn (~4.45) + Invoked readout
        RenderVisualShot(
            Path.Combine(ShotDir, "CoverFlow_interactive.png"),
            width: 860f,
            height: 820f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildSection(
                        "Interactive — Mid-Drag 3D Perspective Turn",
                        new CoverFlow
                        {
                            Label = "Albums",
                            DefaultSelectedIndex = 4,
                            CoverWidth = 180f,
                            ShowsReflection = true,
                        }),
                    BuildSection(
                        "Invoked — Playing Glass Garden by Ayla Brook",
                        new Div
                        {
                            Class = "flex w-full flex-col items-center gap-2",
                            Children =
                            [
                                new CoverFlow
                                {
                                    Label = "Albums",
                                    DefaultSelectedIndex = 4,
                                    CoverWidth = 150f,
                                    ShowsReflection = true,
                                },
                                new UIText("Playing Glass Garden by Ayla Brook.")
                                {
                                    Class = "text-xs font-medium text-accent text-center",
                                },
                            ],
                        }),
                ],
            },
            interact: (root, _, runFrame) =>
            {
                var stages = FindAllBySlot(root.RootElement, "arc-cover-flow-stage");
                var topRect = stages[0].GetBoundingClientRect();
                float sx = topRect.Left + topRect.Width * 0.5f;
                float sy = topRect.Top + 100f;
                // Drag ~36px left so position is ~4.50 (both covers turning smoothly through centre)
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(sx, sy), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(sx - 36f, sy), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();
            });

        // 3. Dark theme state: Dark glossy floor reflections (0.32 opacity) + deeper side shade (0.45)
        RenderVisualShot(
            Path.Combine(ShotDir, "CoverFlow_dark.png"),
            width: 860f,
            height: 820f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildSection(
                        "Dark Mode — Albums with Glossy Floor Reflections",
                        new CoverFlow
                        {
                            Label = "Albums",
                            DefaultSelectedIndex = 4,
                            CoverWidth = 180f,
                            ShowsReflection = true,
                        }),
                    BuildSection(
                        "Dark Mode — Books (2:3 · 40° · No Reflection)",
                        new CoverFlow
                        {
                            Label = "Reading list",
                            DefaultSelectedIndex = 2,
                            CoverWidth = 140f,
                            CoverAspectRatio = 0.6667f,
                            TiltAngle = 40f,
                            ShowsReflection = false,
                            Items = CoverFlowArt.DefaultBooks,
                        }),
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "CoverFlow_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CoverFlow_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CoverFlow_dark.png")));
    }

    private static Node BuildSection(string heading, Node content)
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-2 rounded-panel border border-border-subtle bg-surface px-4 py-3",
            Children =
            [
                new UIText(heading) { Class = "text-xs font-medium text-muted" },
                content,
            ],
        };
    }

    private static int MeasureReflectionBandPixels(bool showsReflection)
    {
        using var host = new SpecialTestHost(width: 720f, height: 360f, scale: 1f);
        host.Mount(new Div
        {
            Class = "w-full",
            Style = "background: #FFFFFF;",
            Children =
            [
                new CoverFlow
                {
                    DefaultSelectedIndex = 4,
                    CoverWidth = 160f,
                    ShowsReflection = showsReflection,
                    ShowNavigationControls = false,
                },
            ],
        });

        var stage = host.FindBySlot("arc-cover-flow-stage")!;
        var stageRect = stage.GetBoundingClientRect();
        using var bmp = host.RenderBitmap(Color.White);

        // Measure strictly inside the stage below the cover bottom edge (topPad 14 + coverH 160 + gap 3 = 177px)
        int yStart = Math.Clamp((int)MathF.Ceiling(stageRect.Top + 178f), 0, bmp.Height - 1);
        int yEnd = Math.Clamp((int)MathF.Floor(MathF.Min(stageRect.Bottom - 2f, stageRect.Top + 216f)), 0, bmp.Height - 1);
        int xStart = Math.Clamp((int)(stageRect.Left + stageRect.Width * 0.5f - 65f), 0, bmp.Width - 1);
        int xEnd = Math.Clamp((int)(stageRect.Left + stageRect.Width * 0.5f + 65f), 0, bmp.Width - 1);

        int nonWhite = 0;
        for (int y = yStart; y < yEnd; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = xStart; x < xEnd; x++)
            {
                int off = x * 4;
                byte b = row[off];
                byte g = row[off + 1];
                byte r = row[off + 2];
                if (r < 252 || g < 252 || b < 252)
                {
                    nonWhite++;
                }
            }
        }
        return nonWhite;
    }

    private static void DispatchClick(SpecialTestHost host, Point pt)
    {
        DispatchPointer(host, RawPointerEventType.Down, pt, PointerButtons.Left, 16);
        DispatchPointer(host, RawPointerEventType.Up, pt, PointerButtons.None, 32);
    }

    private static void DispatchPointer(SpecialTestHost host, RawPointerEventType type, Point pt, PointerButtons buttons, int timeMs)
    {
        var changed = type is RawPointerEventType.Down or RawPointerEventType.Up ? PointerButtons.Left : PointerButtons.None;
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            type,
            PointerType.Mouse,
            pointerId: 1,
            pt,
            changed,
            buttons,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(timeMs)));
        host.Frame();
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
