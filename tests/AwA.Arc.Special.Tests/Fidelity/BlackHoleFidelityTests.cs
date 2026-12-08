using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="BlackHole"/>: verifies measured Arc physics constants
/// (<see cref="BlackHoleMath"/>), 4-pass CPU gravitational lensing &amp; logarithmic spiral mesh
/// rasterizer (<see cref="BlackHoleRenderer"/>), arbitrary child wrapping with real
/// <see cref="Element.CaptureSnapshot"/>, custom origin, reduced motion, queue serialization,
/// and renders real PNG visual verification screenshots.
/// </summary>
[Collection("SpecialTheme")]
public sealed class BlackHoleFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void BlackHoleMath_HoleTimeline_MatchesMeasuredArcConstants()
    {
        const double radius = 5.5;
        const double growth = 0.4;
        const double shockRadius = 90.0;
        const double shockPeak = 0.6;

        // Closed before OpenStart (15 ms)
        var s0 = BlackHoleMath.Hole(0, radius, growth, shockRadius, shockPeak);
        Assert.Equal(0, s0.CoreRadius);
        Assert.Equal(0, s0.ShockOpacity);

        var s15 = BlackHoleMath.Hole(15, radius, growth, shockRadius, shockPeak);
        Assert.Equal(0, s15.CoreRadius);

        // EaseOutBack overshoots past resting radius around p = 0.66 (~140 ms)
        var sOvershoot = BlackHoleMath.Hole(15 + 190 * 0.66, radius, growth, shockRadius, shockPeak);
        Assert.True(sOvershoot.CoreRadius > radius * 1.08, $"Expected EaseOutBack overshoot > 1.08*R, got {sOvershoot.CoreRadius}");

        // Settled at resting radius between 205..240 ms
        var sRest = BlackHoleMath.Hole(220, radius, growth, shockRadius, shockPeak);
        Assert.Equal(radius, sRest.CoreRadius, precision: 6);

        // Linear growth +40% from 240..1080 ms
        var sMidGrow = BlackHoleMath.Hole(660, radius, growth, shockRadius, shockPeak);
        Assert.Equal(radius * 1.2, sMidGrow.CoreRadius, precision: 5);

        // Peak hold 1080..1110 ms (5.5 -> 7.7 DIP)
        var sPeak = BlackHoleMath.Hole(1095, radius, growth, shockRadius, shockPeak);
        Assert.Equal(radius * 1.4, sPeak.CoreRadius, precision: 5);

        // Collapse ease-in power 2.5 over 1110..1205 ms
        var sCollapsing = BlackHoleMath.Hole(1157.5, radius, growth, shockRadius, shockPeak);
        Assert.True(sCollapsing.CoreRadius > 0 && sCollapsing.CoreRadius < radius * 1.4);

        // Post-collapse shockwave 1140..1300 ms
        var sShock = BlackHoleMath.Hole(1220, radius, growth, shockRadius, shockPeak);
        Assert.Equal(0, sShock.CoreRadius);
        Assert.True(sShock.ShockRadius > 50 && sShock.ShockRadius < shockRadius);
        Assert.Equal(shockPeak * 0.25, sShock.ShockOpacity, precision: 5);

        // End of reference duration: everything cleared
        var sEnd = BlackHoleMath.Hole(1300, radius, growth, shockRadius, shockPeak);
        Assert.Equal(0, sEnd.CoreRadius);
        Assert.Equal(0, sEnd.ShockOpacity);
    }

    [Fact]
    public void BlackHoleMath_SpiralLensStaggerAndRelease_FollowExactPhysics()
    {
        // Point-mass lens: image on Einstein ring maps to centre (0, 0)
        var (lx, ly) = BlackHoleMath.LensSource(22.0, 0.0, 22.0);
        Assert.Equal(0.0, lx, precision: 6);
        Assert.Equal(0.0, ly, precision: 6);

        // Inside Einstein ring mirrors to far side
        var (mx, _) = BlackHoleMath.LensSource(11.0, 0.0, 22.0);
        Assert.True(mx < 0, $"Expected mirrored negative offset inside Einstein ring, got {mx}");

        // Logarithmic spiral rotates clockwise as radius shrinks
        var (sx0, sy0) = BlackHoleMath.Spiral(100.0, 0.0, 1.0);
        Assert.Equal(100.0, sx0, precision: 6);
        Assert.Equal(0.0, sy0, precision: 6);

        var (sxHalf, syHalf) = BlackHoleMath.Spiral(100.0, 0.0, 0.5);
        double expectedTheta = -BlackHoleMath.SpiralPitch * Math.Log(0.5);
        Assert.Equal(50.0 * Math.Cos(expectedTheta), sxHalf, precision: 5);
        Assert.Equal(50.0 * Math.Sin(expectedTheta), syHalf, precision: 5);

        // Stagger caps at 1.84 ms/DIP and compresses for large distances so farthest vertex arrives by LastArrival
        Assert.Equal(BlackHoleMath.FallStagger, BlackHoleMath.Stagger(100.0), precision: 6);
        double farStagger = BlackHoleMath.Stagger(500.0);
        Assert.True(farStagger < BlackHoleMath.FallStagger);
        Assert.Equal(BlackHoleMath.LastArrival, BlackHoleMath.FallStart(500.0, farStagger) + BlackHoleMath.FallLength, precision: 5);

        // Release plays swallow backwards over ReleaseSpeed * duration
        Assert.Equal(1300.0, BlackHoleMath.SwallowTimeForRelease(0.0, 1300.0, 0.92), precision: 5);
        Assert.Equal(0.0, BlackHoleMath.SwallowTimeForRelease(1300.0 * 0.92, 1300.0, 0.92), precision: 5);
    }

    [Fact]
    public void BlackHoleRenderer_LensingMeshCoreAndShockwave_RendersAccuratePixels()
    {
        const int w = 240;
        const int h = 180;
        var renderer = new BlackHoleRenderer(w, h, scale: 1.0, redFirst: true);

        // Checkerboard background in Rest so gravitational lensing deflection is measurable
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool dark = ((x / 12) + (y / 12)) % 2 == 0;
                renderer.Rest[y * w + x] = dark ? 0xFFE8ECEFu : 0xFFFFFFFFu;
            }
        }

        // Colored item rectangle in Items
        var target = new Rect(40f, 60f, 160f, 52f);
        for (int y = 60; y < 112; y++)
        {
            for (int x = 40; x < 200; x++)
            {
                renderer.Items[y * w + x] = 0xFFDD6633u;
            }
        }

        var center = target.Center;
        var look = BlackHoleLook.FromTheme(isDarkMode: false, coreRadius: 5.5, shockRadius: 72.0);
        renderer.BuildMesh([target], center, look);

        Assert.True(renderer.VertexCount > 100);
        Assert.True(renderer.TriangleCount > 100);

        // Mid-swallow frame (t = 520 ms): pure black core at center + spiral triangles + lensed background
        renderer.Render(520.0);
        uint centerPx = renderer.Output[(int)center.Y * w + (int)center.X];
        Assert.Equal(0xFF000000u, centerPx);

        // Verify vertices actually spiraled inward from their initial positions
        var v0Start = renderer.VertexAt(0, 0.0);
        var v0Mid = renderer.VertexAt(0, 520.0);
        double dStart = double.Hypot(v0Start.X - center.X, v0Start.Y - center.Y);
        double dMid = double.Hypot(v0Mid.X - center.X, v0Mid.Y - center.Y);
        Assert.True(dMid < dStart, $"Expected vertex to spiral inward: dStart={dStart:F2}, dMid={dMid:F2}");

        // Post-collapse shockwave frame (t = 1220 ms > CollapseStart+CollapseLength=1205 ms): core closed, shockwave ring visible
        renderer.Render(1220.0);
        Assert.Equal(0, renderer.LastHole.CoreRadius);
        Assert.True(renderer.LastHole.ShockRadius > 30);
        Assert.True(renderer.LastHole.ShockOpacity > 0.1);

        // Verify worker thread renders cleanly without failure
        using (var worker = new BlackHoleFrameWorker(renderer))
        {
            worker.Start(420.0);
            Assert.True(worker.Wait());
            Assert.Equal(1, worker.Painted);
        }
    }

    [Fact]
    public void BlackHole_WrapperMode_SwallowsAndReleasesArbitraryChildNodes_WithZeroDomRebuildsDuringAnimation()
    {
        using var host = new SpecialTestHost(width: 640f, height: 420f);
        BlackHole? hole = null;
        var card1Ref = new Ref<Element>();
        var card2Ref = new Ref<Element>();
        var card3Ref = new Ref<Element>();
        var events = new List<string>();

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new BlackHole
                {
                    OnReady = h =>
                    {
                        hole = h;
                        h.TransitionStarted += (_, e) => events.Add($"start:{e.Direction}:{e.Count}");
                        h.TransitionCompleted += (_, e) => events.Add($"end:{e.Direction}:{e.Count}");
                    },
                    Child = new Div
                    {
                        Class = "flex flex-col gap-2 rounded-surface border border-border bg-surface p-3",
                        Children =
                        [
                            new Div { Ref = card1Ref, Class = "rounded-[14px] bg-surface-muted px-4 py-3", Children = [new UIText("Alpha row")] },
                            new Div { Ref = card2Ref, Class = "rounded-[14px] bg-surface px-4 py-3 border border-border-subtle", Children = [new UIText("Beta row")] },
                            new Div { Ref = card3Ref, Class = "rounded-[14px] bg-surface-muted px-4 py-3", Children = [new UIText("Gamma row")] },
                        ],
                    },
                },
            ],
        });

        Assert.NotNull(hole);
        var stageBefore = hole!.StageSurface;
        Assert.NotNull(stageBefore);

        // Queue Swallow then immediately queue Release: verify serialized execution
        var swallowTask = hole.SwallowAsync([card1Ref.Current!, card3Ref.Current!]);
        var releaseTask = hole.ReleaseAsync([card1Ref.Current!, card3Ref.Current!]);
        Assert.True(hole.IsRunning);

        // Step mid-swallow: verify stage is active and exact same DrawingSurfaceElement instance is reused
        host.AdvanceClock(480);
        Assert.True(hole.StageActive);
        Assert.Same(stageBefore, hole.StageSurface);
        Assert.True(hole.StageFrames >= 10, $"Expected animated stage frames, got {hole.StageFrames}");

        // Finish both queued transitions
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(48);
        }

        Assert.True(swallowTask.IsCompletedSuccessfully);
        Assert.True(releaseTask.IsCompletedSuccessfully);
        Assert.False(hole.IsRunning);
        Assert.False(hole.StageActive);
        Assert.Same(stageBefore, hole.StageSurface);
        Assert.Equal(["start:Swallow:2", "end:Swallow:2", "start:Release:2", "end:Release:2"], events);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BlackHole_CustomOriginElement_CentersHoleOnOriginElement()
    {
        using var host = new SpecialTestHost(width: 640f, height: 420f);
        BlackHole? hole = null;
        var originBtnRef = new Ref<Element>();
        var targetRef = new Ref<Element>();

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new BlackHole
                {
                    OnReady = h => hole = h,
                    Duration = TimeSpan.FromSeconds(2),
                    Child = new Div
                    {
                        Class = "flex flex-col gap-3 rounded-surface border border-border bg-surface p-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between",
                                Children =
                                [
                                    new UIText("Origin Test") { Class = "text-sm font-medium text-foreground" },
                                    new UIButton { Ref = originBtnRef, Class = "rounded-control border border-border px-3 py-1 text-xs", Children = [new UIText("Delete 1")] },
                                ],
                            },
                            new Div { Ref = targetRef, Class = "rounded-[16px] bg-surface-muted px-4 py-4", Children = [new UIText("Target row")] },
                        ],
                    },
                },
            ],
        });

        Assert.NotNull(hole);
        var hostRect = hole!.ContentHost!.GetBoundingClientRect();
        var btnRect = originBtnRef.Current!.GetBoundingClientRect();
        var expectedOrigin = new Point(btnRect.Center.X - hostRect.X, btnRect.Center.Y - hostRect.Y);

        var task = hole.SwallowAsync([targetRef.Current!], new BlackHoleOptions { OriginElement = originBtnRef.Current });
        Assert.NotNull(hole.Renderer);
        Assert.InRange(Math.Abs(hole.Renderer!.Center.X - expectedOrigin.X), 0f, 1.5f);
        Assert.InRange(Math.Abs(hole.Renderer!.Center.Y - expectedOrigin.Y), 0f, 1.5f);

        for (int i = 0; i < 50; i++) host.AdvanceClock(48);
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BlackHole_ReducedMotion_FadesWithoutSpiraling()
    {
        using var host = new SpecialTestHost(width: 640f, height: 420f);
        BlackHole? hole = null;
        var targetRef = new Ref<Element>();

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new BlackHole
                {
                    OnReady = h => hole = h,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    Child = new Div
                    {
                        Class = "p-3 bg-surface rounded-surface border border-border",
                        Children =
                        [
                            new Div { Ref = targetRef, Class = "rounded-[16px] bg-surface-muted p-4", Children = [new UIText("Fade me")] },
                        ],
                    },
                },
            ],
        });

        Assert.NotNull(hole);
        var swallowTask = hole!.SwallowAsync([targetRef.Current!]);
        host.AdvanceClock(100);
        // No pixel-warp stage frames in Reduced mode; target fades via opacity override
        Assert.Equal(0, hole.StageFrames);
        Assert.False(hole.StageActive);
        string? midOpacity = targetRef.Current!.GetStyleOverride("opacity");
        Assert.NotNull(midOpacity);
        Assert.True(double.TryParse(midOpacity, System.Globalization.CultureInfo.InvariantCulture, out double op) && op > 0.1 && op < 0.9,
            $"Expected mid-fade opacity between 0.1 and 0.9, got '{midOpacity}'");

        host.AdvanceClock(160);
        Assert.True(swallowTask.IsCompletedSuccessfully);
        Assert.Equal("0", targetRef.Current!.GetStyleOverride("opacity"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BlackHole_VisualVerification_CapturesDefaultInteractiveAndDarkScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode: clean official Arc Mailbox card (m2 & m4 pre-selected, Delete 2 button, dual-layer HSL avatars)
        using (var host = new SpecialTestHost(width: 600f, height: 520f, scale: 2f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
            host.Mount(new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background p-8",
                Children = [new BlackHole()],
            });

            string defaultPath = Path.Combine(ShotDir, "BlackHole_default.png");
            host.SavePng(defaultPath, ArcThemeManager.Tokens.Background);
            Assert.True(File.Exists(defaultPath));
            Assert.True(new FileInfo(defaultPath).Length > 2000);
            Assert.Empty(host.Diagnostics);

            // 2. Interactive Light Mode: mid-swallow (~620 ms into real pixel-warp spiral + Einstein lensing + black core + photon ring!)
            var deleteBtn = host.FindBySlot("arc-black-hole-swallow");
            Assert.NotNull(deleteBtn);
            host.Click(deleteBtn!);
            host.AdvanceClock(620);

            string interactivePath = Path.Combine(ShotDir, "BlackHole_interactive.png");
            host.SavePng(interactivePath, ArcThemeManager.Tokens.Background);
            Assert.True(File.Exists(interactivePath));
            Assert.True(new FileInfo(interactivePath).Length > 2000);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Dark Mode: mid-swallow (~500 ms) verifying dark surface, light-gray photon ring (#B0B2B2), and spiral lensing contrast
        using (var host = new SpecialTestHost(width: 600f, height: 520f, scale: 2f, resetTheme: false))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background p-8",
                Children = [new BlackHole()],
            });

            var deleteBtn = host.FindBySlot("arc-black-hole-swallow");
            Assert.NotNull(deleteBtn);
            host.Click(deleteBtn!);
            host.AdvanceClock(560);

            string darkPath = Path.Combine(ShotDir, "BlackHole_dark.png");
            host.SavePng(darkPath, ArcThemeManager.Tokens.Background);
            Assert.True(File.Exists(darkPath));
            Assert.True(new FileInfo(darkPath).Length > 2000);
            Assert.Empty(host.Diagnostics);
        }

        // Restore default theme for subsequent tests
        ArcThemeManager.Apply(ArcThemeState.Default);
    }
}
