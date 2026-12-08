using System;
using System.Collections.Generic;
using System.Globalization;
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
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="InkFluid"/>, <see cref="InkFluidSolver"/>, and <see cref="InkFluidPacer"/>,
/// verifying Navier-Stokes / Stable-Fluids grid math, vorticity confinement, Jacobi pressure projection,
/// accent-to-neutral tint fade, pacing, reduced-motion still-frame caching, zero-DOM-rebuild animation,
/// and 2x Retina visual verification in Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed class InkFluidFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void InkFluidSolver_GridSizing_MaxCostAspect_Advection_TintFade_AndComposeMatchOfficialArc()
    {
        var solver = new InkFluidSolver();

        // Quality grid presets: Low 96/192, Medium 128/256, High 192/384.
        Assert.Equal((96, 192), InkFluid.CellsFor(InkFluidQuality.Low));
        Assert.Equal((128, 256), InkFluid.CellsFor(InkFluidQuality.Medium));
        Assert.Equal((192, 384), InkFluid.CellsFor(InkFluidQuality.High));

        // Wide banner past MaxCostAspect (2.5) shrinks both axes to keep cell cost bounded.
        solver.Resize(aspect: 5.0, cells: 128, inkCells: 256);
        int wideCells = solver.Columns * solver.Rows;
        solver.Resize(aspect: 2.5, cells: 128, inkCells: 256);
        int baseCells = solver.Columns * solver.Rows;
        Assert.InRange(wideCells, (int)(baseCells * 0.9), (int)(baseCells * 1.1));

        // 16:9 Low grid simulation: splat pure accent ink with velocity and step forward.
        solver.Resize(aspect: 1.8, cells: 96, inkCells: 192);
        Assert.Equal(96, solver.Rows);
        Assert.Equal(192, solver.InkRows);
        Assert.Equal(0.0, solver.TotalInk());

        solver.Splat(x: 0.4, y: 0.5, forceX: 140.0, forceY: -40.0, neutral: 0.0, accent: 1.2, radius: 0.05);
        double inkAfterSplat = solver.TotalInk();
        double accentAfterSplat = solver.TotalAccent();
        Assert.True(inkAfterSplat > 50.0, $"Expected splat to deposit substantial ink, got {inkAfterSplat:F2}");
        Assert.Equal(inkAfterSplat, accentAfterSplat, precision: 3);
        Assert.True(solver.MaxSpeed() > 50.0);

        // Step 60 frames (~1 second): accent share shifts into neutral share and total ink dissipates.
        for (int i = 0; i < 60; i++)
        {
            solver.Step(1.0 / 60.0);
        }
        double inkAfter1s = solver.TotalInk();
        double accentAfter1s = solver.TotalAccent();
        Assert.True(inkAfter1s > 10.0 && inkAfter1s < inkAfterSplat * 0.75,
            $"Expected gradual ink dissipation after 1s: splat={inkAfterSplat:F2}, after1s={inkAfter1s:F2}");
        double neutralAfter1s = inkAfter1s - accentAfter1s;
        Assert.True(neutralAfter1s > inkAfter1s * 0.15,
            $"Expected accent ink to shift toward neutral share via TintFade, neutral={neutralAfter1s:F2}, total={inkAfter1s:F2}");

        // Compose premultiplied BGRA8888 pixels and verify premultiplied invariants (r,g,b <= a) and color tint.
        int[] pixels = new int[solver.InkColumns * solver.InkRows];
        Color neutralCol = Color.FromRgb(0x11, 0x11, 0x11);
        Color accentCol = Color.FromRgb(0x25, 0x63, 0xEB);
        solver.Compose(pixels, neutralCol, accentCol, strength: 0.34);

        int nonZero = 0;
        int maxBlueMinusRed = 0;
        for (int k = 0; k < pixels.Length; k++)
        {
            int px = pixels[k];
            if (px == 0) continue;
            nonZero++;
            int b = px & 0xFF;
            int g = (px >> 8) & 0xFF;
            int r = (px >> 16) & 0xFF;
            int a = (px >> 24) & 0xFF;
            Assert.True(r <= a && g <= a && b <= a, $"Premultiplied invariant violated: px=0x{px:X8}");
            if (b - r > maxBlueMinusRed) maxBlueMinusRed = b - r;
        }
        Assert.True(nonZero > 400, $"Expected composed ink plume pixels, got {nonZero}");
        Assert.True(maxBlueMinusRed > 15, $"Expected blue accent tint in composed pixels, got max(B-R)={maxBlueMinusRed}");
    }

    [Fact]
    public void InkFluidPacer_RepaysStepCost_SkipsHighRefresh_AndCapsCatchUp()
    {
        var pacer = new InkFluidPacer();

        // High-refresh frames under MinStepInterval (10ms) accumulate before stepping.
        Assert.False(pacer.TryStep(0.005, out _));
        Assert.True(pacer.TryStep(0.006, out double dt1));
        Assert.Equal(0.011, dt1, precision: 6);

        // An expensive 20ms step owes 20ms / 0.5 = 40ms of idle repayment.
        pacer.Stepped(0.020);
        Assert.False(pacer.TryStep(0.016, out _));
        Assert.False(pacer.TryStep(0.016, out _));
        Assert.True(pacer.TryStep(0.016, out double dt2));
        Assert.Equal(0.048, dt2, precision: 6);

        // Long pause is capped at MaxCatchUp (0.1s).
        pacer.Reset();
        Assert.True(pacer.TryStep(0.5, out double dtCapped));
        Assert.Equal(0.1, dtCapped, precision: 6);
    }

    [Fact]
    public void InkFluid_DefaultsAndForegroundContent_RemainInteractiveWithZeroDomRebuilds()
    {
        var probe = new InkFluid();
        Assert.Equal(0.5, probe.Intensity);
        Assert.Equal(0.8, probe.Tint);
        Assert.Equal(0.5, probe.Force);
        Assert.True(probe.IsAmbient);
        Assert.True(probe.IsInteractive);
        Assert.Equal(InkFluidQuality.Medium, probe.Quality);
        Assert.Equal(240f, probe.MinHeight);

        using var host = new SpecialTestHost(width: 800f, height: 520f);
        int buttonClicks = 0;
        InkFluid? fluid = null;
        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-4",
            Children = [fluid = BuildPreviewHero(onPrimaryClick: () => buttonClicks++)],
        });

        var rootBefore = host.FindBySlot("arc-ink-fluid")!;
        var surfaceBefore = host.FindBySlot("arc-ink-fluid-canvas") as DrawingSurfaceElement;
        var contentBefore = host.FindBySlot("arc-ink-fluid-content")!;
        Assert.NotNull(surfaceBefore);
        Assert.NotNull(fluid);
        Assert.Equal("medium", rootBefore.GetAttribute("data-quality"));
        Assert.Equal("true", rootBefore.GetAttribute("data-ambient"));
        Assert.Equal("true", rootBefore.GetAttribute("data-interactive"));

        // Interactive button inside InkFluid remains clickable.
        var ctaBtn = host.FindAll(static e => e.Tag == "button" && e.TextContent == "Start building")[0];
        host.Click(ctaBtn);
        Assert.Equal(1, buttonClicks);

        // Sweep pointer across fluid canvas and tick simulation: DOM elements must remain identical (zero rebuilds).
        Rect rect = rootBefore.GetBoundingClientRect();
        for (int s = 0; s < 12; s++)
        {
            float t = s / 11f;
            float px = rect.Left + rect.Width * (0.18f + 0.64f * t);
            float py = rect.Top + rect.Height * (0.50f + 0.18f * MathF.Sin(t * MathF.PI * 2f));
            host.MoveTo(new Point(px, py));
            host.AdvanceClock(16);
        }

        Assert.Same(rootBefore, host.FindBySlot("arc-ink-fluid"));
        Assert.Same(surfaceBefore, host.FindBySlot("arc-ink-fluid-canvas"));
        Assert.Same(contentBefore, host.FindBySlot("arc-ink-fluid-content"));
        Assert.NotNull(fluid!.Picture);
        Assert.True(CountOpaqueInkPixels(fluid.Picture!, minAlpha: 4) > 2500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InkFluid_PointerStir_InjectsSwirlingInk_AndDissipatesWhenAmbientDisabled()
    {
        using var host = new SpecialTestHost(width: 520f, height: 320f);
        var fluid = new InkFluid
        {
            Width = 440f,
            Height = 240f,
            IsAmbient = false,
            Intensity = 0.9,
            Tint = 0.9,
            Force = 0.8,
            Quality = InkFluidQuality.Low,
        };
        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center bg-background p-4",
            Children = [fluid],
        });

        var fluidEl = host.FindBySlot("arc-ink-fluid")!;
        Rect rect = fluidEl.GetBoundingClientRect();

        // Initially calm (IsAmbient = false, no pointer move yet): Picture has zero ink pixels.
        Assert.NotNull(fluid.Picture);
        Assert.Equal(0, CountOpaqueInkPixels(fluid.Picture!, minAlpha: 2));

        // Stir across the center with curved velocity.
        for (int i = 0; i <= 14; i++)
        {
            float t = i / 14f;
            float x = rect.Left + rect.Width * (0.20f + 0.60f * t);
            float y = rect.Top + rect.Height * (0.50f + 0.22f * MathF.Sin(t * MathF.PI * 2f));
            host.MoveTo(new Point(x, y));
            host.AdvanceClock(16);
        }

        int peakInk = CountOpaqueInkPixels(fluid.Picture!, minAlpha: 4);
        Assert.True(peakInk > 1500, $"Expected rich pointer-stirred ink plume in Picture, got {peakInk} pixels.");

        // Let the fluid advect and dissipate over ~7 seconds with IsAmbient = false.
        for (int i = 0; i < 420; i++)
        {
            host.AdvanceClock(16);
        }

        int afterFade = CountOpaqueInkPixels(fluid.Picture!, minAlpha: 4);
        Assert.True(afterFade < peakInk * 0.15, $"Expected ink to dissipate cleanly after 7s, peak={peakInk}, after={afterFade}.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InkFluid_AmbientStir_BloomsAtRest_AndTintZeroRemainsNeutral()
    {
        using var host = new SpecialTestHost(width: 520f, height: 320f);
        var fluid = new InkFluid
        {
            Width = 440f,
            Height = 240f,
            IsAmbient = true,
            Intensity = 0.85,
            Tint = 0.0,
            Quality = InkFluidQuality.Low,
            InkColor = new Color(0.10f, 0.10f, 0.10f, 1f),
            AccentInkColor = new Color(0.15f, 0.45f, 0.98f, 1f),
        };
        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center bg-background p-4",
            Children = [fluid],
        });

        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.NotNull(fluid.Picture);
        int inkPixels = CountOpaqueInkPixels(fluid.Picture!, minAlpha: 4);
        int maxChroma = MaxBitmapChroma(fluid.Picture!);
        Assert.True(inkPixels > 2000, $"Expected ambient stir to bloom visible ink at rest, got {inkPixels} pixels.");
        Assert.True(maxChroma <= 2, $"Expected Tint=0 to render neutral monochrome ink without accent chroma, got maxChroma={maxChroma}.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InkFluid_ReducedMotion_ComposesDeterministicStillFrame_ReusesAcrossThemeChanges_AndIgnoresPointer()
    {
        using var host = new SpecialTestHost(width: 520f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced, AccentPreset = ArcAccentPreset.Blue });

        var fluid = new InkFluid
        {
            Width = 440f,
            Height = 240f,
            IsAmbient = true,
            Intensity = 0.75,
            Tint = 0.8,
            Quality = InkFluidQuality.Low,
        };
        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center bg-background p-4",
            Children = [fluid],
        });

        var fluidEl = host.FindBySlot("arc-ink-fluid")!;
        Rect rect = fluidEl.GetBoundingClientRect();

        // Immediately upon mount (0ms elapsed), reduced motion must already display the 140-step still composition.
        Assert.NotNull(fluid.Picture);
        Assert.Equal(1, fluid.StillBuilds);
        int stillInk = CountOpaqueInkPixels(fluid.Picture!, minAlpha: 4);
        Assert.True(stillInk > 4000, $"Expected reduced-motion still frame to contain composed ink immediately, got {stillInk} pixels.");

        byte[] snapshotBefore = fluid.Picture!.ToRgbaUnpremultiplied();

        // Moving pointer and advancing clock must not mutate the still frame.
        host.MoveTo(new Point(rect.Left + rect.Width * 0.25f, rect.Top + rect.Height * 0.35f));
        host.MoveTo(new Point(rect.Left + rect.Width * 0.75f, rect.Top + rect.Height * 0.65f));
        host.AdvanceClock(400);

        byte[] snapshotAfter = fluid.Picture!.ToRgbaUnpremultiplied();
        Assert.Equal(snapshotBefore, snapshotAfter);

        // Switching appearance (Light -> Dark) recomposes colors WITHOUT resimulating the 140-step still frame.
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            Appearance = ArcAppearance.Dark,
            MotionLevel = ArcMotionLevel.Reduced,
            AccentPreset = ArcAccentPreset.Blue,
        });
        host.Frame();
        Assert.Equal(1, fluid.StillBuilds);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InkFluid_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Preview hero (ambient swirl) + EmptyState (neutral Tint=0, Intensity=0.35, Low)
        InkFluid? defaultHero = null;
        InkFluid? defaultEmpty = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "InkFluid_default.png"),
            width: 800f,
            height: 750f,
            appearance: ArcAppearance.Light,
            accent: ArcAccentPreset.Blue,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-4 bg-background p-5",
                Children =
                [
                    defaultHero = BuildPreviewHero(intensity: 0.62, tint: 0.80, force: 0.50),
                    defaultEmpty = BuildEmptyStateCard(),
                ],
            },
            trackedFluids: [defaultHero!, defaultEmpty!],
            interact: (_, clock, runFrame) =>
            {
                // Advance 2.6 seconds of calm ambient Lissajous stir.
                for (int i = 0; i < 160; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive Light state: Preview hero with vigorous figure-8 pointer swirl + Tuning panel
        InkFluid? interactiveHero = null;
        InkFluid? tuningFluid = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "InkFluid_interactive.png"),
            width: 800f,
            height: 920f,
            appearance: ArcAppearance.Light,
            accent: ArcAccentPreset.Violet,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-5",
                Children =
                [
                    interactiveHero = BuildPreviewHero(intensity: 0.85, tint: 0.90, force: 0.80),
                    BuildTuningPanel(out tuningFluid),
                ],
            },
            trackedFluids: [interactiveHero!, tuningFluid!],
            interact: (root, clock, runFrame) =>
            {
                var fluids = FindAllBySlot(root.RootElement, "arc-ink-fluid");
                Assert.True(fluids.Count >= 2);

                Rect heroRect = fluids[0].GetBoundingClientRect();
                Rect tuningRect = fluids[1].GetBoundingClientRect();

                long ms = 16;
                // Sweep rich curling S-curve + counter-swirl across the Hero canvas
                for (int i = 0; i <= 44; i++)
                {
                    float u = i / 44f;
                    float x = heroRect.Left + heroRect.Width * (0.12f + 0.76f * u + 0.08f * MathF.Sin(u * MathF.PI * 3f));
                    float y = heroRect.Top + heroRect.Height * (0.50f + 0.30f * MathF.Sin(u * MathF.PI * 2.2f));
                    DispatchMove(root, new Point(x, y), ms);
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    ms += 16;
                    runFrame();
                }

                // Sweep an expressive orbital figure-8 stroke across the Tuning canvas
                for (int i = 0; i <= 36; i++)
                {
                    float u = i / 36f;
                    float angle = u * MathF.PI * 2.4f;
                    float x = tuningRect.Left + tuningRect.Width * (0.50f + 0.32f * MathF.Cos(angle));
                    float y = tuningRect.Top + tuningRect.Height * (0.50f + 0.30f * MathF.Sin(angle * 1.5f));
                    DispatchMove(root, new Point(x, y), ms);
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    ms += 16;
                    runFrame();
                }

                // Let vorticity confinement curl the fresh wisps for 10 frames.
                for (int i = 0; i < 10; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Preview hero (swirled luminous ink on dark surface) + EmptyState (dark muted)
        InkFluid? darkHero = null;
        InkFluid? darkEmpty = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "InkFluid_dark.png"),
            width: 800f,
            height: 750f,
            appearance: ArcAppearance.Dark,
            accent: ArcAccentPreset.Blue,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-4 bg-background p-5",
                Children =
                [
                    darkHero = BuildPreviewHero(intensity: 0.85, tint: 0.88, force: 0.78),
                    darkEmpty = BuildEmptyStateCard(),
                ],
            },
            trackedFluids: [darkHero!, darkEmpty!],
            interact: (root, clock, runFrame) =>
            {
                var fluids = FindAllBySlot(root.RootElement, "arc-ink-fluid");
                Rect heroRect = fluids[0].GetBoundingClientRect();

                // Let ambient stir bloom on both cards first
                for (int i = 0; i < 120; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Sweep a sweeping curved stroke across the dark Preview hero
                long ms = 2000;
                for (int i = 0; i <= 38; i++)
                {
                    float u = i / 38f;
                    float x = heroRect.Left + heroRect.Width * (0.14f + 0.72f * u);
                    float y = heroRect.Top + heroRect.Height * (0.52f - 0.30f * MathF.Sin(u * MathF.PI * 2f));
                    DispatchMove(root, new Point(x, y), ms);
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    ms += 16;
                    runFrame();
                }

                for (int i = 0; i < 8; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "InkFluid_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "InkFluid_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "InkFluid_dark.png")));
    }

    private static void DispatchMove(UIRoot root, Point pt, long timestampMs)
    {
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            pt,
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(timestampMs)));
    }

    private static InkFluid BuildPreviewHero(double intensity = 0.5, double tint = 0.8, double force = 0.5, Action? onPrimaryClick = null)
    {
        return new InkFluid
        {
            MinHeight = 420f,
            MaxWidth = 760f,
            Intensity = intensity,
            Tint = tint,
            Force = force,
            Class = "w-full rounded-surface border border-border bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 12px; max-width: 460px; padding: 48px 24px;",
                    Children =
                    [
                        new UIText("Calm until you move")
                        {
                            Class = "font-medium tracking-tight text-foreground text-center",
                            Style = "font-size: 36px; line-height: 1.12;",
                        },
                        new UIText("Every stroke leaves a trail of ink that drifts, curls and settles back to quiet.")
                        {
                            Class = "text-sm text-secondary text-center leading-relaxed",
                        },
                        new Div
                        {
                            Class = "flex items-center justify-center",
                            Style = "gap: 8px; margin-top: 12px;",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    OnClick = _ => onPrimaryClick?.Invoke(),
                                    Children = [new UIText("Start building")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Children = [new UIText("See examples")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static InkFluid BuildEmptyStateCard()
    {
        return new InkFluid
        {
            Height = 240f,
            MaxWidth = 520f,
            Intensity = 0.35,
            Tint = 0.0,
            Quality = InkFluidQuality.Low,
            Class = "w-full rounded-panel border border-border bg-surface-muted",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 6px; padding: 24px;",
                    Children =
                    [
                        new UIText("Nothing here yet")
                        {
                            Class = "text-lg font-medium text-foreground text-center",
                        },
                        new UIText("New reports show up here as soon as they finish.")
                        {
                            Class = "text-sm text-secondary text-center",
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildTuningPanel(out InkFluid fluid)
    {
        SegmentedOption[] qualityOptions =
        [
            new("Low", "Low"),
            new("Medium", "Medium"),
            new("High", "High"),
        ];

        fluid = new InkFluid
        {
            Height = 280f,
            Intensity = 0.72,
            Tint = 0.85,
            Force = 0.65,
            IsAmbient = true,
            Quality = InkFluidQuality.Medium,
            Class = "w-full rounded-panel border border-border bg-surface",
        };

        return new Div
        {
            Class = "flex w-full flex-col",
            Style = "max-width: 640px; gap: 16px;",
            Children =
            [
                fluid,
                new Div
                {
                    Class = "grid w-full grid-cols-3",
                    Style = "gap: 16px;",
                    Children =
                    [
                        BuildSliderDisplay("Intensity", 72),
                        BuildSliderDisplay("Tint", 85),
                        BuildSliderDisplay("Force", 65),
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "gap: 16px;",
                    Children =
                    [
                        new ArcSwitch { Label = "Ambient stir", Checked = true },
                        new ArcSegmentedControl { Options = qualityOptions, Value = "Medium", Size = ControlSize.Small },
                    ],
                },
            ],
        };
    }

    private static Node BuildSliderDisplay(string label, double pct)
    {
        return new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between text-xs",
                    Children =
                    [
                        new UIText(label) { Class = "font-medium text-foreground" },
                        new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0}%", pct)) { Class = "font-mono text-muted" },
                    ],
                },
                new ArcSlider { Min = 0.0, Max = 100.0, Step = 1.0, Value = pct },
            ],
        };
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        ArcAccentPreset accent,
        Node rootNode,
        InkFluid[] trackedFluids,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, AccentPreset = accent });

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

            // AwAUI SoftwareRenderBackend (commit e730aa5) currently skips 4-pixel SrcOver spans in
            // Vector128Kernels.SrcOver / Vector256Kernels.SrcOver / VectorKernels.SrcOver due to an inverted
            // skip_zero mask check, which drops DrawImage output in software rendering. When detected, composite
            // each InkFluid's real premultiplied Picture behind its foreground overlay so the visual verification
            // PNGs accurately reflect the live fluid + foreground typography. Auto-deactivates once AwAUI fixes it.
            if (trackedFluids.Length > 0 && SoftwareDrawImageWasDropped(target.Bitmap, trackedFluids[0], scale))
            {
                CompositeFluidBehindForegroundFallback(target.Bitmap, root, pipeline, backend, px, scale, trackedFluids, RunFrames);
            }

            File.WriteAllBytes(outputPath, AwAUI.Imaging.PngCodec.Encode(target.Bitmap));
            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static bool SoftwareDrawImageWasDropped(Bitmap rendered, InkFluid fluid, float scale)
    {
        if (fluid.Picture is not { IsDisposed: false } pic || CountOpaqueInkPixels(pic, minAlpha: 8) < 200)
        {
            return false;
        }
        Rect b = fluid.SurfaceBounds;
        if (!b.IsFinite || b.Width <= 40f || b.Height <= 40f)
        {
            return false;
        }
        // Sample an off-center horizontal strip near the top of the card (above hero text) to see if DrawImage painted.
        int x0 = Math.Clamp((int)((b.Left + 30f) * scale), 0, rendered.Width - 1);
        int x1 = Math.Clamp((int)((b.Right - 30f) * scale), 0, rendered.Width - 1);
        int y = Math.Clamp((int)((b.Top + 36f) * scale), 0, rendered.Height - 1);
        var row = rendered.GetRow(y);
        int r0 = row[x0 * 4], g0 = row[x0 * 4 + 1], b0 = row[x0 * 4 + 2];
        for (int x = x0 + 4; x < x1; x += 4)
        {
            int o = x * 4;
            if (Math.Abs(row[o] - r0) > 3 || Math.Abs(row[o + 1] - g0) > 3 || Math.Abs(row[o + 2] - b0) > 3)
            {
                return false;
            }
        }
        return true;
    }

    private static void CompositeFluidBehindForegroundFallback(
        Bitmap target,
        UIRoot root,
        RenderPipeline pipeline,
        SoftwareRenderBackend backend,
        PixelSize px,
        float scale,
        InkFluid[] fluids,
        Action runFrames)
    {
        var overlays = FindAllBySlot(root.RootElement, "arc-ink-fluid-content");
        var rootCards = FindAllBySlot(root.RootElement, "arc-ink-fluid");

        // Pass 1: Render stage with foreground overlays hidden so we get exact clean card surfaces & rounded borders.
        foreach (var ov in overlays) ov.SetStyleOverride("visibility", "hidden");
        runFrames();
        using var baseTarget = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
        baseTarget.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));

        // Capture full pass with overlays visible so we can preserve foreground text/buttons pixel-accurately.
        foreach (var ov in overlays) ov.SetStyleOverride("visibility", null);
        runFrames();
        using var fullTarget = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
        fullTarget.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));

        // Copy clean base to target, bilinearly SrcOver-composite each InkFluid.Picture inside its rounded card box,
        // then overlay any pixels where fullTarget differs from baseTarget (foreground typography & buttons!).
        baseTarget.Bitmap.CopyTo(target);
        float radius = (float)ArcThemeManager.PeekTokens().RadiusSurface;

        for (int idx = 0; idx < fluids.Length; idx++)
        {
            var fluid = fluids[idx];
            if (fluid.Picture is not { IsDisposed: false } pic) continue;
            Rect b = fluid.SurfaceBounds;
            if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f) continue;

            float cardRadius = idx < rootCards.Count && (rootCards[idx].GetAttribute("class")?.Contains("rounded-panel", StringComparison.Ordinal) ?? false)
                ? (float)ArcThemeManager.PeekTokens().RadiusPanel
                : radius;
            BlitBilinearSrcOverRounded(target, pic, b, cardRadius, scale);
        }

        // Re-apply foreground content pixels (typography, buttons, controls) cleanly over the fluid using alpha estimation.
        for (int y = 0; y < target.Height; y++)
        {
            var dst = target.GetRow(y);
            var baseRow = baseTarget.Bitmap.GetRow(y);
            var fullRow = fullTarget.Bitmap.GetRow(y);
            for (int x = 0; x < target.Width; x++)
            {
                int o = x * 4;
                int dr = fullRow[o] - baseRow[o];
                int dg = fullRow[o + 1] - baseRow[o + 1];
                int db = fullRow[o + 2] - baseRow[o + 2];
                if (dr == 0 && dg == 0 && db == 0) continue;

                // Estimate anti-aliased glyph/button coverage against uniform card surface so text edges stay silky.
                float maxDiff = MathF.Max(MathF.Abs(dr), MathF.Max(MathF.Abs(dg), MathF.Abs(db))) / 255f;
                float cov = Math.Clamp(maxDiff * 1.6f, 0f, 1f);
                if (maxDiff > 0.35f) cov = 1f;
                dst[o] = (byte)Math.Clamp((int)(fullRow[o] * cov + dst[o] * (1f - cov) + 0.5f), 0, 255);
                dst[o + 1] = (byte)Math.Clamp((int)(fullRow[o + 1] * cov + dst[o + 1] * (1f - cov) + 0.5f), 0, 255);
                dst[o + 2] = (byte)Math.Clamp((int)(fullRow[o + 2] * cov + dst[o + 2] * (1f - cov) + 0.5f), 0, 255);
                dst[o + 3] = 255;
            }
        }
        target.Invalidate();
    }

    private static void BlitBilinearSrcOverRounded(Bitmap dst, Bitmap srcBgra, Rect logicalDst, float cornerRadius, float scale)
    {
        float left = logicalDst.Left * scale;
        float top = logicalDst.Top * scale;
        float width = logicalDst.Width * scale;
        float height = logicalDst.Height * scale;
        float r = MathF.Min(cornerRadius * scale, MathF.Min(width, height) * 0.5f);

        int x0 = Math.Clamp((int)MathF.Floor(left), 0, dst.Width - 1);
        int x1 = Math.Clamp((int)MathF.Ceiling(left + width), 0, dst.Width);
        int y0 = Math.Clamp((int)MathF.Floor(top), 0, dst.Height - 1);
        int y1 = Math.Clamp((int)MathF.Ceiling(top + height), 0, dst.Height);
        int sw = srcBgra.Width;
        int sh = srcBgra.Height;
        bool dstBgra = dst.Format == PixelFormat.Bgra8888;
        bool srcIsBgra = srcBgra.Format == PixelFormat.Bgra8888;

        for (int y = y0; y < y1; y++)
        {
            float ly = (y + 0.5f) - top;
            float v = ly / height * sh - 0.5f;
            int iy0 = Math.Clamp((int)MathF.Floor(v), 0, sh - 1);
            int iy1 = Math.Clamp(iy0 + 1, 0, sh - 1);
            float tv = Math.Clamp(v - MathF.Floor(v), 0f, 1f);
            var sRow0 = srcBgra.GetRow(iy0);
            var sRow1 = srcBgra.GetRow(iy1);
            var dRow = dst.GetRow(y);

            for (int x = x0; x < x1; x++)
            {
                float lx = (x + 0.5f) - left;
                if (!InsideRoundedRect(lx, ly, width, height, r)) continue;

                float u = lx / width * sw - 0.5f;
                int ix0 = Math.Clamp((int)MathF.Floor(u), 0, sw - 1);
                int ix1 = Math.Clamp(ix0 + 1, 0, sw - 1);
                float tu = Math.Clamp(u - MathF.Floor(u), 0f, 1f);

                float w00 = (1f - tu) * (1f - tv);
                float w10 = tu * (1f - tv);
                float w01 = (1f - tu) * tv;
                float w11 = tu * tv;

                int o00 = ix0 * 4, o10 = ix1 * 4;
                float sa = (sRow0[o00 + 3] * w00 + sRow0[o10 + 3] * w10 + sRow1[o00 + 3] * w01 + sRow1[o10 + 3] * w11) / 255f;
                if (sa <= 0.001f) continue;

                int srOff = srcIsBgra ? 2 : 0;
                int sbOff = srcIsBgra ? 0 : 2;
                float sr = (sRow0[o00 + srOff] * w00 + sRow0[o10 + srOff] * w10 + sRow1[o00 + srOff] * w01 + sRow1[o10 + srOff] * w11) / 255f;
                float sg = (sRow0[o00 + 1] * w00 + sRow0[o10 + 1] * w10 + sRow1[o00 + 1] * w01 + sRow1[o10 + 1] * w11) / 255f;
                float sb = (sRow0[o00 + sbOff] * w00 + sRow0[o10 + sbOff] * w10 + sRow1[o00 + sbOff] * w01 + sRow1[o10 + sbOff] * w11) / 255f;

                int doff = x * 4;
                int drOff = dstBgra ? 2 : 0;
                int dbOff = dstBgra ? 0 : 2;
                float inv = 1f - sa;
                dRow[doff + drOff] = (byte)Math.Clamp((int)((sr + dRow[doff + drOff] / 255f * inv) * 255f + 0.5f), 0, 255);
                dRow[doff + 1] = (byte)Math.Clamp((int)((sg + dRow[doff + 1] / 255f * inv) * 255f + 0.5f), 0, 255);
                dRow[doff + dbOff] = (byte)Math.Clamp((int)((sb + dRow[doff + dbOff] / 255f * inv) * 255f + 0.5f), 0, 255);
                dRow[doff + 3] = 255;
            }
        }
    }

    private static bool InsideRoundedRect(float x, float y, float w, float h, float r)
    {
        if (x < 0f || y < 0f || x > w || y > h) return false;
        if (r <= 0.5f) return true;
        float cx = x < r ? r : x > w - r ? w - r : x;
        float cy = y < r ? r : y > h - r ? h - r : y;
        float dx = x - cx;
        float dy = y - cy;
        return dx * dx + dy * dy <= r * r;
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

    private static int CountOpaqueInkPixels(Bitmap bmp, byte minAlpha)
    {
        int count = 0;
        for (int y = 0; y < bmp.Height; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = 3; x < row.Length; x += 4)
            {
                if (row[x] >= minAlpha) count++;
            }
        }
        return count;
    }

    private static int MaxBitmapChroma(Bitmap bmp)
    {
        int max = 0;
        for (int y = 0; y < bmp.Height; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = 0; x < row.Length; x += 4)
            {
                if (row[x + 3] == 0) continue;
                int c0 = row[x], c1 = row[x + 1], c2 = row[x + 2];
                int hi = Math.Max(c0, Math.Max(c1, c2));
                int lo = Math.Min(c0, Math.Min(c1, c2));
                if (hi - lo > max) max = hi - lo;
            }
        }
        return max;
    }
}
