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
public sealed partial class DotGridFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static readonly SegmentedOption[] s_densityOptions =
    [
        new("14", "Dense"),
        new("22", "Default"),
        new("32", "Loose"),
    ];

    private static DotGridSimulation CreateField(double width = 720, double height = 420, double gap = 22)
    {
        var field = new DotGridSimulation();
        field.Build(width, height, gap);
        return field;
    }

    private static void RunSim(DotGridSimulation field, double seconds)
    {
        for (double t = 0.0; t < seconds; t += 1.0 / 60.0)
        {
            field.Step(1.0 / 60.0);
        }
    }

    private static int Nearest(DotGridSimulation field, double x, double y)
    {
        int best = 0;
        double bestDistSq = double.MaxValue;
        for (int i = 0; i < field.Count; i++)
        {
            double dx = field.HomeX(i) - x;
            double dy = field.HomeY(i) - y;
            double dSq = dx * dx + dy * dy;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = i;
            }
        }
        return best;
    }

    [Fact]
    public void Simulation_GridFitsFieldAndIsCentered()
    {
        var field = CreateField();
        // 720 / 22 -> 32 gaps -> 33 columns; 420 / 22 -> 19 gaps -> 20 rows.
        Assert.Equal(33, field.Columns);
        Assert.Equal(20, field.Rows);
        Assert.Equal(660, field.Count);

        double left = field.HomeX(0);
        double right = field.HomeX(field.Columns - 1);
        Assert.InRange(left + right, 719.99, 720.01);
        Assert.InRange(field.HomeY(0) + field.HomeY(field.Count - 1), 419.99, 420.01);
    }

    [Fact]
    public void Simulation_DenserGapBuildsMoreDots_AndTinyGapClampedToMinimum()
    {
        Assert.True(CreateField(gap: 14).Count > 1500);

        var tiny = CreateField(gap: 1);
        Assert.Equal(DotGridSimulation.MinimumGap, tiny.Gap);
    }

    [Fact]
    public void Simulation_LensPushesDotsOutwardAndLightsThem()
    {
        var field = CreateField();
        field.PointerMoved(360, 210);
        RunSim(field, 1.5);

        Assert.Equal(1.0, field.LensPower, 3);
        // Dot at roughly one-third of Radius (50px from centre) receives peak push ~= Strength (16px).
        int index = Nearest(field, 360 + 50, 210);
        double pushed = field.X(index) - field.HomeX(index);
        Assert.InRange(pushed, 12.0, 17.0);
        Assert.True(field.Glow(index) > 0.3);

        // Dots beyond Radius stay put and unlit.
        int far = Nearest(field, 60, 40);
        Assert.InRange(Math.Abs(field.X(far) - field.HomeX(far)), 0.0, 0.05);
        Assert.InRange(field.Glow(far), 0.0, 0.01);
    }

    [Fact]
    public void Simulation_SettlesUnderRestingPointer_AndStaysLit()
    {
        var field = CreateField();
        field.PointerMoved(360, 210);
        bool moving = true;
        for (int i = 0; i < 600 && moving; i++)
        {
            moving = field.Step(1.0 / 60.0);
        }

        Assert.False(moving);
        Assert.Equal(1.0, field.LensPower, 3);
        Assert.True(field.Glow(Nearest(field, 360, 210)) > 0.5);

        // Moving the pointer wakes the simulation immediately.
        field.PointerMoved(380, 210);
        Assert.True(field.Step(1.0 / 60.0));
    }

    [Fact]
    public void Simulation_SettlesAfterPointerLeaves()
    {
        var field = CreateField();
        field.PointerMoved(360, 210);
        RunSim(field, 1.0);
        field.PointerLeft();

        bool moving = true;
        for (int i = 0; i < 600 && moving; i++)
        {
            moving = field.Step(1.0 / 60.0);
        }

        Assert.False(moving);
        Assert.Equal(0.0, field.LensPower, 3);
        int index = Nearest(field, 410, 210);
        Assert.InRange(Math.Abs(field.X(index) - field.HomeX(index)), 0.0, 0.1);
    }

    [Fact]
    public void Simulation_RippleTravelsAt620PxPerSecond_AndExpiresAfterLife()
    {
        var field = CreateField();
        Assert.True(field.AddRipple(360, 210));
        RunSim(field, 0.25);

        // After 0.25s the crest is at 0.25 * 620 = 155px out: dots on the crest are lit, origin is dim.
        int crest = Nearest(field, 360 + 154, 210);
        Assert.True(field.Glow(crest) > 0.25, $"Expected ripple crest glow > 0.25, got {field.Glow(crest):F3}");
        Assert.True(field.Glow(Nearest(field, 360, 210)) < 0.15);

        RunSim(field, 1.4);
        Assert.Equal(0, field.RippleCount);
    }

    [Fact]
    public void Simulation_AtMostSixRipplesOverlap()
    {
        var field = CreateField();
        for (int i = 0; i < 9; i++)
        {
            field.AddRipple(100 + i * 10, 100);
        }
        Assert.Equal(DotGridSimulation.MaxRipples, field.RippleCount);
    }

    [Fact]
    public void Simulation_WithoutMotion_DotsStayHomeButLensStillLightsThem()
    {
        var field = CreateField();
        field.CanMove = false;
        Assert.False(field.AddRipple(360, 210));
        field.PointerMoved(360, 210);
        RunSim(field, 1.0);

        int index = Nearest(field, 410, 210);
        Assert.Equal(field.HomeX(index), field.X(index));
        Assert.True(field.Glow(index) > 0.3);
    }

    [Fact]
    public void DotGrid_ZeroDomRebuilds_PointerAndRippleOverInteractiveContent()
    {
        using var host = new SpecialTestHost(width: 760f, height: 480f);
        int buttonClicks = 0;
        DotGrid? grid = null;

        host.Mount(() =>
        {
            grid = new DotGrid
            {
                Width = 520f,
                Height = 320f,
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        OnClick = _ => buttonClicks++,
                        Children = [new UIText("Start a project")],
                    },
                ],
            };
            return grid;
        });

        Assert.NotNull(grid);
        var rootElBefore = host.FindBySlot("arc-dot-grid")!;
        var surfaceBefore = host.FindBySlot("arc-dot-grid-canvas") as DrawingSurfaceElement;
        var buttonEl = host.FindBySlot("arc-button")!;
        Assert.NotNull(surfaceBefore);
        Assert.True(grid!.Simulation.Count > 200);

        // Decoration semantics when Label is unset: no Role="group" on root, child keeps its text/semantics.
        Assert.Null(rootElBefore.GetAttribute("role"));
        Assert.Null(rootElBefore.GetAttribute("aria-label"));

        // Move and click directly on the foreground Button: button fires AND dot grid receives lens + ripple!
        var btnRect = buttonEl.GetBoundingClientRect();
        var btnCenter = new Point(btnRect.Left + btnRect.Width * 0.5f, btnRect.Top + btnRect.Height * 0.5f);
        host.MoveTo(btnCenter);
        for (int i = 0; i < 16; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(grid.Simulation.PointerInside);
        Assert.True(grid.Simulation.LensPower > 0.7);

        host.Click(buttonEl);
        Assert.Equal(1, buttonClicks);
        Assert.Equal(1, grid.Simulation.RippleCount);

        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }

        // Zero DOM rebuilds: exact same retained root and DrawingSurfaceElement across animation frames.
        Assert.Same(rootElBefore, host.FindBySlot("arc-dot-grid"));
        Assert.Same(surfaceBefore, host.FindBySlot("arc-dot-grid-canvas"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DotGrid_RipplesToggle_AndReducedAndOffMotionLevels()
    {
        // 1. IsRippleEnabled = false suppresses ripples; true allows imperative Ripple().
        using (var host = new SpecialTestHost(width: 520f, height: 360f))
        {
            var grid = new DotGrid { Width = 400f, Height = 300f, IsRippleEnabled = false };
            host.Mount(grid);
            grid.Ripple(new Point(120, 120));
            Assert.Equal(0, grid.Simulation.RippleCount);

            grid.IsRippleEnabled = true;
            grid.Ripple(new Point(120, 120));
            Assert.Equal(1, grid.Simulation.RippleCount);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Reduced motion: clicks never ripple, dots stay home, lens still lights dots near pointer.
        using (var host = new SpecialTestHost(width: 520f, height: 360f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var grid = new DotGrid { Width = 400f, Height = 300f };
            host.Mount(grid);

            var rootEl = host.FindBySlot("arc-dot-grid")!;
            var rect = rootEl.GetBoundingClientRect();
            var center = new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f);
            host.MoveTo(center);
            host.Click(rootEl);
            for (int i = 0; i < 30; i++)
            {
                host.AdvanceClock(16);
            }

            Assert.Equal(0, grid.Simulation.RippleCount);
            int idx = Nearest(grid.Simulation, 240, 150);
            Assert.Equal(grid.Simulation.HomeX(idx), grid.Simulation.X(idx));
            Assert.True(grid.Simulation.Glow(idx) > 0.2);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Motion Off: field stays completely still.
        using (var host = new SpecialTestHost(width: 520f, height: 360f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var grid = new DotGrid { Width = 400f, Height = 300f };
            host.Mount(grid);

            var rootEl = host.FindBySlot("arc-dot-grid")!;
            var rect = rootEl.GetBoundingClientRect();
            var center = new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f);
            host.MoveTo(center);
            host.Click(rootEl);
            host.AdvanceClock(240);

            Assert.Equal(0, grid.Simulation.RippleCount);
            Assert.Equal(0.0, grid.Simulation.LensPower);
            int idx = Nearest(grid.Simulation, 200, 150);
            Assert.Equal(0.0, grid.Simulation.Glow(idx));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DotGrid_GapChangeRebuildsLattice_AndEdgeFadeMasksCorners()
    {
        // Elliptical edge fade check: centre is opaque (1.0), corners fade out to 0.
        float invRx = 1f / (0.7f * 720f);
        float invRy = 1f / (0.7f * 420f);
        Assert.Equal(1f, DotGrid.ComputeEdgeFade(360f, 210f, 360f, 210f, invRx, invRy));
        Assert.Equal(0f, DotGrid.ComputeEdgeFade(0f, 0f, 360f, 210f, invRx, invRy));
        Assert.InRange(DotGrid.ComputeEdgeFade(0f, 210f, 360f, 210f, invRx, invRy), 0.45f, 0.50f);

        // Dynamic Gap update via state rebuilds the dot lattice cleanly (400x300 at gap 22 -> 19 x 14 = 266 dots).
        using var host = new SpecialTestHost(width: 760f, height: 480f);
        var harness = new GapSwitchHarness();
        host.Mount(harness);

        int countDefault = harness.MountedGrid!.Simulation.Count;
        Assert.Equal(266, countDefault);

        harness.SetGap(32.0);
        host.Frame();
        int countLoose = harness.MountedGrid!.Simulation.Count;
        Assert.True(countLoose < countDefault, $"Expected Loose gap count ({countLoose}) < Default ({countDefault}).");

        harness.SetGap(14.0);
        host.Frame();
        int countDense = harness.MountedGrid!.Simulation.Count;
        Assert.True(countDense > countDefault, $"Expected Dense gap count ({countDense}) > Default ({countDefault}).");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DotGrid_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Preview (22px gap + SegmentedControl) + Hero (26px gap + typography/buttons) + Colors (18px, Series2, no fade)
        RenderVisualShot(
            Path.Combine(ShotDir, "DotGrid_default.png"),
            width: 760f,
            height: 980f,
            appearance: ArcAppearance.Light,
            buildRoot: BuildShowcaseStack);

        // 2. Interactive Light state: Active pointer lens bulge + mid-flight 620 px/s circular click shockwave crest
        RenderVisualShot(
            Path.Combine(ShotDir, "DotGrid_interactive.png"),
            width: 760f,
            height: 980f,
            appearance: ArcAppearance.Light,
            buildRoot: BuildShowcaseStack,
            interact: (root, clock, runFrame) =>
            {
                var grids = FindAllBySlot(root.RootElement, "arc-dot-grid");
                Assert.Equal(3, grids.Count);

                // Grid 0 (Preview): emit ripple on right & hover on left so lens + circular crest are both visible.
                var r0 = grids[0].GetBoundingClientRect();
                var r1 = grids[1].GetBoundingClientRect();
                var r2 = grids[2].GetBoundingClientRect();

                var p0Click = new Point(r0.Left + r0.Width * 0.68f, r0.Top + r0.Height * 0.44f);
                var p0Hover = new Point(r0.Left + r0.Width * 0.27f, r0.Top + r0.Height * 0.44f);
                var p1Click = new Point(r1.Left + r1.Width * 0.50f, r1.Top + r1.Height * 0.46f);
                var p2Hover = new Point(r2.Left + r2.Width * 0.50f, r2.Top + r2.Height * 0.50f);

                // Hover Grid 0 first to build up lens, click to emit ripple, then keep pointer on Grid 2 right before capture
                // so Grid 0 shows active lens + expanding ring, Grid 1 shows expanding ring behind hero copy, and Grid 2 shows full Series2 lens!
                DispatchMouse(root, RawPointerEventType.Move, p0Hover, PointerButtons.None, PointerButtons.None, 16);
                runFrame();
                for (int i = 0; i < 18; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                DispatchMouse(root, RawPointerEventType.Down, p0Click, PointerButtons.Left, PointerButtons.Left, 320);
                DispatchMouse(root, RawPointerEventType.Up, p0Click, PointerButtons.Left, PointerButtons.None, 328);
                DispatchMouse(root, RawPointerEventType.Down, p1Click, PointerButtons.Left, PointerButtons.Left, 336);
                DispatchMouse(root, RawPointerEventType.Up, p1Click, PointerButtons.Left, PointerButtons.None, 344);
                DispatchMouse(root, RawPointerEventType.Move, p2Hover, PointerButtons.None, PointerButtons.None, 352);
                runFrame();

                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: All three demos rendered in Dark appearance with live pointer lens & ripple
        RenderVisualShot(
            Path.Combine(ShotDir, "DotGrid_dark.png"),
            width: 760f,
            height: 980f,
            appearance: ArcAppearance.Dark,
            buildRoot: BuildShowcaseStack,
            interact: (root, clock, runFrame) =>
            {
                var grids = FindAllBySlot(root.RootElement, "arc-dot-grid");
                Assert.Equal(3, grids.Count);

                var r0 = grids[0].GetBoundingClientRect();
                var r1 = grids[1].GetBoundingClientRect();
                var r2 = grids[2].GetBoundingClientRect();

                var p0Hover = new Point(r0.Left + r0.Width * 0.28f, r0.Top + r0.Height * 0.44f);
                var p0Click = new Point(r0.Left + r0.Width * 0.66f, r0.Top + r0.Height * 0.44f);
                var p1Click = new Point(r1.Left + r1.Width * 0.50f, r1.Top + r1.Height * 0.46f);
                var p2Hover = new Point(r2.Left + r2.Width * 0.50f, r2.Top + r2.Height * 0.50f);

                // Warm up Grid 0 lens, emit simultaneous ripples on Grid 0 and Grid 1, and hold live Series2 lens on Grid 2
                DispatchMouse(root, RawPointerEventType.Move, p0Hover, PointerButtons.None, PointerButtons.None, 16);
                runFrame();
                for (int i = 0; i < 18; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                DispatchMouse(root, RawPointerEventType.Down, p0Click, PointerButtons.Left, PointerButtons.Left, 320);
                DispatchMouse(root, RawPointerEventType.Up, p0Click, PointerButtons.Left, PointerButtons.None, 328);
                DispatchMouse(root, RawPointerEventType.Down, p1Click, PointerButtons.Left, PointerButtons.Left, 336);
                DispatchMouse(root, RawPointerEventType.Up, p1Click, PointerButtons.Left, PointerButtons.None, 344);
                DispatchMouse(root, RawPointerEventType.Move, p2Hover, PointerButtons.None, PointerButtons.None, 352);
                runFrame();

                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "DotGrid_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DotGrid_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DotGrid_dark.png")));
    }

    private static void DispatchMouse(
        UIRoot root,
        RawPointerEventType type,
        Point pt,
        PointerButtons button,
        PointerButtons buttons,
        long ms)
    {
        root.Input.DispatchPointer(new RawPointerEvent(
            type,
            PointerType.Mouse,
            1,
            pt,
            button,
            buttons,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(ms)));
    }

    private static Node BuildShowcaseStack()
    {
        var tokens = ArcThemeManager.PeekTokens();

        // 1. Preview (Dense/Default/Loose SegmentedControl at bottom)
        var preview = new DotGrid
        {
            Height = 320f,
            MaxWidth = 720f,
            Gap = 22.0,
            Class = "w-full rounded-surface border border-border bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex h-full w-full flex-1 flex-col items-center justify-end",
                    Style = "padding-bottom: 20px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_densityOptions,
                            DefaultValue = "22",
                        },
                    ],
                },
            ],
        };

        // 2. Hero ("Built to be poked at" + actions)
        var hero = new DotGrid
        {
            Height = 310f,
            MaxWidth = 720f,
            Gap = 26.0,
            Class = "w-full rounded-surface border border-border bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 12px; max-width: 440px; padding: 24px;",
                    Children =
                    [
                        new UIText("Built to be poked at")
                        {
                            Class = "font-medium tracking-tight text-foreground text-center",
                            Style = "font-size: 36px; line-height: 1.12;",
                        },
                        new UIText("Move across the field to bend it, and click to send a ripple.")
                        {
                            Class = "text-sm text-secondary text-center leading-relaxed",
                        },
                        new Div
                        {
                            Class = "flex items-center justify-center",
                            Style = "gap: 8px; margin-top: 8px;",
                            Children =
                            [
                                new ArcButton { Variant = ButtonVariant.Primary, Children = [new UIText("Start a project")] },
                                new ArcButton { Variant = ButtonVariant.Ghost, Children = [new UIText("Read the guide")] },
                            ],
                        },
                    ],
                },
            ],
        };

        // 3. Colors (Series2, Border, Radius 200, Strength 24, no fade, no ripple, muted panel)
        var colors = new DotGrid
        {
            Height = 260f,
            MaxWidth = 720f,
            Gap = 18.0,
            DotSize = 1.8,
            Radius = 200.0,
            Strength = 24.0,
            IsFadeEnabled = false,
            IsRippleEnabled = false,
            DotColor = tokens.Border,
            ActiveDotColor = tokens.Series2,
            Class = "w-full rounded-panel border border-border bg-surface-muted",
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4 bg-background p-5",
            Children = [preview, hero, colors],
        };
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Func<Node> buildRoot,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
        Node rootNode = buildRoot();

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

    private sealed partial class GapSwitchHarness : Component
    {
        private readonly State<double> _gap = new(22.0);

        public DotGrid? MountedGrid { get; private set; }

        public void SetGap(double gap) => _gap.Value = gap;

        protected override Node Build()
        {
            var node = new DotGrid
            {
                Width = 400f,
                Height = 300f,
                Gap = _gap.Value,
            };
            MountedGrid ??= node;
            return node;
        }
    }
}
