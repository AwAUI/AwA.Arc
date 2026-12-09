using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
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
public sealed class OrbitLogosFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void OrbitLogosSimulation_Distribution_CounterRotation_Damping_AndStepAside()
    {
        var sim = new OrbitLogosSimulation();
        sim.Build(14);

        // 14 logos: round(14 * 0.4) = 6 inner, 8 outer
        Assert.Equal(14, sim.Count);
        Assert.Equal(6, sim.RingCount(0));
        Assert.Equal(8, sim.RingCount(1));

        // 2 logos: all on outer ring
        var small = new OrbitLogosSimulation();
        small.Build(2);
        Assert.Equal(0, small.RingCount(0));
        Assert.Equal(2, small.RingCount(1));

        // Counter-rotation: inner CW (+1, 64s period), outer CCW (-1, 88s period)
        double innerBefore = sim.RingAngle(0);
        double outerBefore = sim.RingAngle(1);
        for (int i = 0; i < 60; i++)
        {
            Assert.True(sim.Step(1.0 / 60.0));
        }
        double innerDelta = sim.RingAngle(0) - innerBefore;
        double outerDelta = sim.RingAngle(1) - outerBefore;
        Assert.InRange(innerDelta, Math.PI * 2.0 / 64.0 - 0.002, Math.PI * 2.0 / 64.0 + 0.002);
        Assert.InRange(outerDelta, -Math.PI * 2.0 / 88.0 - 0.002, -Math.PI * 2.0 / 88.0 + 0.002);

        // Smooth velocity damping on hold (does NOT jump instantly to 0)
        sim.Held = true;
        sim.Step(1.0 / 60.0);
        Assert.True(sim.Spin > 0.8 && sim.Spin < 1.0, $"Expected smooth spin damping on hold, got {sim.Spin}");
        for (int i = 0; i < 120; i++)
        {
            sim.Step(1.0 / 60.0);
        }
        Assert.Equal(0.0, sim.Spin, 3);

        // Release eases spin smoothly back to 1
        sim.Held = false;
        sim.Step(1.0 / 60.0);
        Assert.True(sim.Spin > 0.0 && sim.Spin < 0.25, $"Expected smooth spin recovery, got {sim.Spin}");
        for (int i = 0; i < 120; i++)
        {
            sim.Step(1.0 / 60.0);
        }
        Assert.Equal(1.0, sim.Spin, 3);

        // Selecting an outer ring logo parks it at DetailAngle (0) and steps inner ring aside to a gap
        int outerIdx = -1;
        for (int i = 0; i < sim.Count; i++)
        {
            if (sim.RingOf(i) == 1)
            {
                outerIdx = i;
                break;
            }
        }
        Assert.True(outerIdx >= 0);
        sim.DetailAngle = 0.0;
        sim.Retarget(outerIdx, matches: null, snap: false);
        Assert.True(sim.HasTarget(0));
        Assert.True(sim.HasTarget(1));

        for (int i = 0; i < 180; i++)
        {
            sim.Step(1.0 / 60.0);
        }
        Assert.Equal(0.0, OrbitLogosSimulation.Wrap(sim.Angle(outerIdx) - sim.DetailAngle), 3);

        // Verify no inner chip is sitting right on DetailAngle (0) — minimum angular clearance >= half gap (~π/6 - eps)
        double minInnerClearance = double.MaxValue;
        for (int i = 0; i < sim.Count; i++)
        {
            if (sim.RingOf(i) == 0)
            {
                minInnerClearance = Math.Min(minInnerClearance, Math.Abs(OrbitLogosSimulation.Wrap(sim.Angle(i) - sim.DetailAngle)));
            }
        }
        Assert.True(minInnerClearance > Math.PI / 6.0 - 0.05, $"Expected inner ring gap around DetailAngle, got min clearance {minInnerClearance}");

        // Reduced motion: CanMove = false snaps immediately and returns false from Step
        sim.CanMove = false;
        sim.Retarget(0, matches: null, snap: false);
        Assert.Equal(0.0, OrbitLogosSimulation.Wrap(sim.Angle(0) - sim.DetailAngle), 4);
        Assert.False(sim.Step(1.0 / 60.0));
        Assert.Equal(0.0, sim.Spin, 4);
    }

    [Fact]
    public void OrbitLogosMetrics_AndMarks_MatchOfficialSpec()
    {
        var desktop = OrbitLogosMetrics.FromStageSide(460.0, 900.0, isSideBySide: true);
        Assert.Equal(55.2, desktop.ChipSize, 2);
        Assert.Equal(119.6, desktop.DiscSize, 2);
        Assert.Equal(196.4, desktop.OuterRadius, 2);
        Assert.Equal(59.8 + (196.4 - 59.8) * 0.48, desktop.InnerRadius, 2);

        var phone = OrbitLogosMetrics.FromStageSide(360.0, 360.0, isSideBySide: false);
        Assert.Equal(44.0, phone.ChipSize, 2);

        // All official SVG marks parse cleanly to non-empty vector documents
        Assert.NotNull(OrbitLogosMarks.DefaultCenterMark);
        Assert.False(OrbitLogosMarks.DefaultCenterMark.IsEmpty);
        foreach (var logo in OrbitLogosMarks.PreviewLogos)
        {
            var doc = OrbitLogosMarks.ResolveMark(logo);
            Assert.NotNull(doc);
            Assert.False(doc!.IsEmpty);
        }
        foreach (var logo in OrbitLogosMarks.CenterLogos)
        {
            Assert.NotNull(OrbitLogosMarks.ResolveMark(logo));
        }
        foreach (var logo in OrbitLogosMarks.ConnectLogos)
        {
            Assert.NotNull(OrbitLogosMarks.ResolveMark(logo));
        }
        Assert.Null(OrbitLogosMarks.TryParsePath("\" onload=\"evil"));
    }

    [Fact]
    public void OrbitLogos_Interaction_HoverTag_CategoryFilter_Keyboard_Connect_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        OrbitLogo? selectedLogo = null;
        int selectedIdx = -1;
        OrbitLogo? connectedLogo = null;
        bool connectedVal = false;
        var orbit = new OrbitLogos
        {
            Logos = OrbitLogosMarks.PreviewLogos,
            OnSelectionChanged = (logo, idx) =>
            {
                selectedLogo = logo;
                selectedIdx = idx;
            },
            OnConnect = (logo, ok) =>
            {
                connectedLogo = logo;
                connectedVal = ok;
            },
        };

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children = [orbit],
        });

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 2, "Expected stage DrawingSurface + category gliding pill DrawingSurface.");

        // 1. Free spin advances both rings in opposite directions with ZERO DOM rebuilds
        double inner0 = orbit.Simulation.RingAngle(0);
        double outer0 = orbit.Simulation.RingAngle(1);
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(orbit.Simulation.RingAngle(0) > inner0);
        Assert.True(orbit.Simulation.RingAngle(1) < outer0);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Hovering over a logo chip damps spin smoothly and displays floating name tag
        var stageEl = host.FindBySlot("arc-orbit-logos-stage")!;
        var stageRect = stageEl.GetBoundingClientRect();
        var (ox0, oy0) = orbit.Simulation.Offset(0, orbit.Metrics.InnerRadius, orbit.Metrics.OuterRadius);
        var chip0Pt = new Point(stageRect.Center.X + (float)ox0, stageRect.Center.Y + (float)oy0);
        host.MoveTo(chip0Pt);
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(0, orbit.HoveredIndex);
        Assert.Equal(0, orbit.TagIndex);
        Assert.True(orbit.TagOpacity > 0.9, $"Expected floating name tag to fade in, got {orbit.TagOpacity}");
        Assert.True(orbit.Simulation.Spin < 0.15, $"Expected spin to ease down on hover, got {orbit.Simulation.Spin}");
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Clicking logo 1 (Ledgerly, outer ring, not connected) opens card and draws accent connector
        var (ox1, oy1) = orbit.Simulation.Offset(1, orbit.Metrics.InnerRadius, orbit.Metrics.OuterRadius);
        var chip1Pt = new Point(stageRect.Center.X + (float)ox1, stageRect.Center.Y + (float)oy1);
        host.ClickAt(chip1Pt);
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.NotNull(selectedLogo);
        Assert.Equal("Ledgerly", selectedLogo!.Name);
        Assert.Equal(1, selectedIdx);
        Assert.True(orbit.ConnectProgress > 0.95, $"Expected connector to extend to selected logo, got {orbit.ConnectProgress}");
        Assert.NotNull(host.FindBySlot("arc-orbit-logos-card"));
        Assert.Contains("Not connected", host.FindBySlot("arc-orbit-logos-status")!.TextContent, StringComparison.Ordinal);

        // 4. Click Connect -> simulated 900ms -> transitions to Connected!
        var connectBtn = host.FindBySlot("arc-orbit-logos-connect")!;
        host.Click(connectBtn);
        Assert.Contains("Connecting", host.FindBySlot("arc-orbit-logos-status")!.TextContent, StringComparison.Ordinal);
        host.AdvanceClock(950);
        Assert.Contains("Connected", host.FindBySlot("arc-orbit-logos-status")!.TextContent, StringComparison.Ordinal);
        Assert.Equal("Ledgerly", connectedLogo?.Name);
        Assert.True(connectedVal);
        Assert.Null(host.FindBySlot("arc-orbit-logos-connect")); // Connect button hides once connected

        // 5. Category filter ("Payments") updates category and keeps Ledgerly open (also Payments), then "Dev" closes card
        var catChips = host.FindAllBySlot("arc-orbit-logos-chip");
        Assert.Equal(6, catChips.Count); // All + Payments, Dev, Comms, Design, Storage
        host.Click(catChips[1]); // Payments
        Assert.Equal(1, orbit.ActiveCategoryIndex);
        Assert.Equal(1, orbit.SelectedIndex); // Ledgerly is in Payments

        host.Click(catChips[2]); // Dev
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(2, orbit.ActiveCategoryIndex);
        Assert.Equal(-1, orbit.SelectedIndex); // Ledgerly closed because it's not in Dev
        Assert.NotNull(host.FindBySlot("arc-orbit-logos-idle"));
        Assert.Contains("3 Dev integrations", host.FindBySlot("arc-orbit-logos-idle")!.TextContent, StringComparison.Ordinal);

        // 6. Keyboard navigation: focus stage, Enter opens first Dev logo, ArrowRight steps, Escape closes
        stageEl.Focus();
        host.Frame();
        host.KeyDown(stageEl, PhysicalKey.Enter, "Enter");
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.Equal("Gitpost", orbit.SelectedLogo?.Name);

        host.KeyDown(stageEl, PhysicalKey.ArrowRight, "ArrowRight");
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.Equal("Buildkit", orbit.SelectedLogo?.Name);

        host.KeyDown(stageEl, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(-1, orbit.SelectedIndex);
        Assert.Contains("Buildkit closed", orbit.LiveAnnouncement, StringComparison.Ordinal);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OrbitLogos_CustomConnectHandler_FailureAndRetry_AndReducedMotion()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        int attempts = 0;
        var orbit = new OrbitLogos
        {
            Label = "Shipping tools",
            DefaultSelected = "parcel",
            MotionLevelOverride = ArcMotionLevel.Reduced,
            Logos = OrbitLogosMarks.ConnectLogos,
            ConnectHandler = _ => attempts++ == 0
                ? Task.FromException(new InvalidOperationException("Refused"))
                : Task.CompletedTask,
        };

        host.Mount(new Div { Class = "p-6", Children = [orbit] });

        // Reduced motion: pre-selected logo parked at DetailAngle immediately, connector at 1, rings do not turn
        Assert.Equal(0, orbit.SelectedIndex);
        Assert.Equal(1.0, orbit.ConnectProgress, 3);
        double a0 = orbit.Simulation.RingAngle(0);
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.Equal(a0, orbit.Simulation.RingAngle(0), 5);

        // First attempt fails -> "Could not connect" + "Try again"
        host.Click(host.FindBySlot("arc-orbit-logos-connect")!);
        host.Frame();
        Assert.Contains("Could not connect", host.FindBySlot("arc-orbit-logos-status")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("Try again", host.FindBySlot("arc-orbit-logos-connect")!.TextContent, StringComparison.Ordinal);

        // Second attempt succeeds -> "Connected"
        host.Click(host.FindBySlot("arc-orbit-logos-connect")!);
        host.Frame();
        Assert.Contains("Connected", host.FindBySlot("arc-orbit-logos-status")!.TextContent, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OrbitLogos_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview (14 integrations, idle summary panel, gliding All pill, sparkle center)
        RenderVisualShot(
            Path.Combine(ShotDir, "OrbitLogos_default.png"),
            width: 960f,
            height: 560f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 880px;",
                        Children = [new OrbitLogos { Logos = OrbitLogosMarks.PreviewLogos }],
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Advance briefly so gentle initial rotation settles cleanly
                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive Light state: Selected outer-ring logo (Gitpost, with Docs button + inner gap step-aside + accent tether)
        //    AND pointer hovering an adjacent medallion so the floating inverse-pill name tag is visible!
        var interactiveOrbit = new OrbitLogos
        {
            Logos = OrbitLogosMarks.PreviewLogos,
        };
        RenderVisualShot(
            Path.Combine(ShotDir, "OrbitLogos_interactive.png"),
            width: 960f,
            height: 560f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 880px;",
                        Children = [interactiveOrbit],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Select Gitpost (index 3, outer ring, has Docs href) so inner ring steps aside & accent tether extends cleanly
                interactiveOrbit.Select(3);
                runFrame();
                for (int i = 0; i < 55; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Hover Nimbus (index 0, inner ring) to pop its scale + shadow + floating dark-pill name tag!
                var stageEl = FindAllBySlot(root.RootElement, "arc-orbit-logos-stage")[0];
                var rect = stageEl.GetBoundingClientRect();
                var (ox, oy) = interactiveOrbit.Simulation.Offset(0, interactiveOrbit.Metrics.InnerRadius, interactiveOrbit.Metrics.OuterRadius);
                var pt = new Point(rect.Center.X + (float)ox, rect.Center.Y + (float)oy);
                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Move, PointerType.Mouse, 1, pt,
                    PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(950)));
                runFrame();
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Official Center demo (custom "Acme" center hub, Quillpen selected) + Preview filtered to Payments
        var darkCategoryOrbit = new OrbitLogos
        {
            Logos = OrbitLogosMarks.PreviewLogos,
        };
        RenderVisualShot(
            Path.Combine(ShotDir, "OrbitLogos_dark.png"),
            width: 960f,
            height: 920f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-6",
                Style = "gap: 28px;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 860px;",
                        Children =
                        [
                            new OrbitLogos
                            {
                                Speed = 0.5,
                                DefaultSelected = "Quillpen",
                                MaxStageSize = 360.0,
                                Center = new UIText("Acme") { Class = "text-lg font-semibold text-foreground select-none" },
                                Logos = OrbitLogosMarks.CenterLogos,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 860px;",
                        Children = [darkCategoryOrbit],
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Filter bottom dark orbit to "Payments" (index 1) so gliding accent pill slides and non-matching dim to 0.30!
                darkCategoryOrbit.SelectCategory(1);
                runFrame();
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "OrbitLogos_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "OrbitLogos_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "OrbitLogos_dark.png")));
    }

    private static void AssertSameElements(IReadOnlyList<Element> expected, IReadOnlyList<Element> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            Assert.Same(expected[i], actual[i]);
        }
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
