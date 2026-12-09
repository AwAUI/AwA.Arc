using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Motion;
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
public sealed partial class MorphLoaderFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";
    private const double Frame = 1.0 / 60.0;

    private static MorphLoaderStroke[] Rest(MorphLoaderShape shape, double strokeWidth = 2.5)
    {
        var strokes = new MorphLoaderStroke[4];
        MorphLoaderShapes.WriteRest(shape, strokeWidth, 4.0, 3.0, strokes);
        return strokes;
    }

    private static void RunEngine(MorphLoaderEngine engine, double seconds)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += Frame)
        {
            engine.Step(Frame);
        }
    }

    // =========================================================================
    // 1. Pure Geometry & Timing (1:1 with official MorphLoaderShapesTests)
    // =========================================================================

    [Fact]
    public void MorphLoaderShapes_RestingShapes_MatchOfficial24UnitGrid()
    {
        // Dots: 3 dots 7 apart, hidden 4th stroke at center
        var dots = Rest(MorphLoaderShape.Dots);
        Assert.Equal(5.0, dots[0].Cx, 9);
        Assert.Equal(12.0, dots[1].Cx, 9);
        Assert.Equal(19.0, dots[2].Cx, 9);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(12.0, dots[i].Cy, 9);
            Assert.Equal(0.0, dots[i].Length, 9);
            Assert.Equal(4.0, dots[i].Width, 9);
            Assert.Equal(1.0, dots[i].Opacity, 9);
        }
        Assert.Equal(new MorphLoaderStroke(12, 12, 0, 0, 0, 0, 0), dots[3]);

        // Bars: 4 vertical lines at 4.5, 9.5, 14.5, 19.5; length 12, width 3
        var bars = Rest(MorphLoaderShape.Bars);
        Assert.Equal([4.5, 9.5, 14.5, 19.5], bars.Select(b => b.Cx).ToArray());
        Assert.All(bars, b =>
        {
            Assert.Equal(12.0, b.Cy, 9);
            Assert.Equal(12.0, b.Length, 9);
            Assert.Equal(90.0, b.Angle, 9);
            Assert.Equal(3.0, b.Width, 9);
            Assert.Equal(0.0, b.Bend, 9);
        });

        // Ring: 4 × 64° arcs of radius 8.5 circle
        var ring = Rest(MorphLoaderShape.Ring);
        Assert.InRange(MorphLoaderShapes.RingChord, 9.007, 9.009);
        Assert.InRange(ring[0].Cy, 4.791, 4.793);
        Assert.InRange(ring[1].Cx, 19.207, 19.209);
        Assert.InRange(ring[2].Cy, 19.207, 19.209);
        Assert.InRange(ring[3].Cx, 4.791, 4.793);
        Assert.Equal([0.0, 90.0, 180.0, -90.0], ring.Select(r => r.Angle).ToArray());
        Assert.All(ring, r =>
        {
            Assert.Equal(1.0 / 8.5, r.Bend, 12);
            Assert.Equal(2.5, r.Width, 9);
        });

        // Square: closed 14 box (5..19)
        var square = Rest(MorphLoaderShape.Square, 3.0);
        Assert.Equal(new MorphLoaderStroke(12, 5, 14, 0, 0, 3, 1), square[0]);
        Assert.Equal(new MorphLoaderStroke(19, 12, 14, 90, 0, 3, 1), square[1]);
        Assert.Equal(new MorphLoaderStroke(12, 19, 14, 180, 0, 3, 1), square[2]);
        Assert.Equal(new MorphLoaderStroke(5, 12, 14, -90, 0, 3, 1), square[3]);

        // Check & Cross
        var check = Rest(MorphLoaderShape.Check);
        Assert.InRange(check[0].Length, 3.676, 3.678);
        Assert.InRange(check[1].Length, 3.676, 3.678);
        Assert.InRange(check[2].Length, 6.735, 6.737);
        Assert.InRange(check[3].Length, 6.735, 6.737);
        Assert.Equal(45.0, check[0].Angle, 9);
        Assert.InRange(check[2].Angle, -49.215, -49.213);
        Assert.InRange(check[3].Angle, -49.215, -49.213);
        Assert.Equal(8.9, check[1].Cx, 9);

        var cross = Rest(MorphLoaderShape.Cross);
        Assert.All(cross, c => Assert.InRange(c.Length, 7.777, 7.779));
        Assert.Equal([45.0, 45.0, 135.0, 135.0], cross.Select(c => c.Angle).ToArray());
        Assert.Equal(9.25, cross[0].Cx, 9);
        Assert.Equal(14.75, cross[3].Cy, 9);
    }

    [Fact]
    public void MorphLoaderShapes_Loops_AimAngle_Pop_ArcSample_And_BusyPulse_MatchOfficial()
    {
        // Dots wave: 900ms period, 450ms hop, 3.2 lift, 116.7ms stagger, 0.1875 growth
        Assert.Equal(3.2, MorphLoaderShapes.DotLiftAt(0.225, 0), 9);
        Assert.Equal(0.0, MorphLoaderShapes.DotLiftAt(0.5, 0), 9);
        Assert.Equal(3.2, MorphLoaderShapes.DotLiftAt(0.225 + 0.1167, 1), 9);
        Assert.Equal(3.2, MorphLoaderShapes.DotLiftAt(0.225 + 2 * 0.1167, 2), 9);
        var dots = Rest(MorphLoaderShape.Dots);
        MorphLoaderShapes.ApplyLoop(MorphLoaderVariant.Dots, 0.225, 1.0, dots);
        Assert.Equal(8.8, dots[0].Cy, 9);
        Assert.Equal(4.6, dots[0].Width, 9);
        Assert.Equal(0.0, dots[3].Width, 9);

        // Bars wave: 4.5 .. 12 over 950ms, 0.7rad lag
        double[] barLens = Enumerable.Range(0, 950).Select(ms => 12.0 - MorphLoaderShapes.BarShortening(ms / 1000.0, 0)).ToArray();
        Assert.InRange(barLens.Min(), 4.499, 4.501);
        Assert.InRange(barLens.Max(), 11.999, 12.001);
        double lag = 0.7 / (2.0 * Math.PI) * 0.95;
        Assert.Equal(MorphLoaderShapes.BarShortening(0.3, 0), MorphLoaderShapes.BarShortening(0.3 + lag, 1), 9);

        // Ring breath & turn rate
        double[] chords = Enumerable.Range(0, 1400).Select(ms => MorphLoaderShapes.RingChord - MorphLoaderShapes.RingShortening(ms / 1000.0)).ToArray();
        Assert.InRange(chords.Min(), 5.807, 5.809);
        Assert.InRange(chords.Max(), 9.007, 9.009);
        Assert.Equal(330.0, MorphLoaderShapes.LoopTurnRate(MorphLoaderVariant.Ring, 0.4), 9);

        // Square hold 180ms + 720ms smoothstep tumble + peak speed 187.5°/s
        Assert.Equal(0.0, MorphLoaderShapes.SquareTurns(0.18), 9);
        Assert.Equal(0.5, MorphLoaderShapes.SquareTurns(0.54), 9);
        Assert.Equal(1.0, MorphLoaderShapes.SquareTurns(0.9), 9);
        Assert.Equal(8.0, MorphLoaderShapes.SquareShortening(0.54), 9);
        Assert.Equal(0.0, MorphLoaderShapes.LoopTurnRate(MorphLoaderVariant.Square, 0.1), 9);
        Assert.Equal(187.5, MorphLoaderShapes.LoopTurnRate(MorphLoaderVariant.Square, 0.54), 9);

        // AimAngle: straight modulo 180, bent modulo 360
        Assert.Equal(130.786, MorphLoaderShapes.AimAngle(90, 0, -49.214, 0), 9);
        Assert.Equal(225.0, MorphLoaderShapes.AimAngle(180, 0, 45, 0), 9);
        Assert.Equal(310.786, MorphLoaderShapes.AimAngle(180, 1.0 / 8.5, -49.214, 0), 9);
        Assert.Equal(-225.0, MorphLoaderShapes.AimAngle(-90, 1.0 / 8.5, 135, 0), 9);

        // NextUpright
        Assert.Equal(0.0, MorphLoaderShapes.NextUpright(0), 9);
        Assert.Equal(360.0, MorphLoaderShapes.NextUpright(39), 9);
        Assert.Equal(2160.0, MorphLoaderShapes.NextUpright(1856.65), 9);
        Assert.Equal(0.0, MorphLoaderShapes.NextUpright(-30), 9);

        // PopAt: 1 -> 1.14 at 35.2% -> 1 at 420ms
        Assert.Equal(1.0, MorphLoaderShapes.PopAt(0), 9);
        Assert.Equal(1.14, MorphLoaderShapes.PopAt(0.42 * 0.352), 5);
        Assert.Equal(1.0, MorphLoaderShapes.PopAt(0.42), 9);

        // Ring arc sampling lies on radius 8.5 circle and bulges outward
        var ring = Rest(MorphLoaderShape.Ring);
        var pts = new MorphLoaderPoint[24];
        int count = MorphLoaderShapes.Sample(ring[0], ring[0].Length, pts);
        Assert.True(count > 5);
        for (int i = 0; i < count; i++)
        {
            double dx = pts[i].X - 12.0;
            double dy = pts[i].Y - 12.0;
            Assert.Equal(8.5, Math.Sqrt(dx * dx + dy * dy), 9);
        }
        Assert.InRange(pts.Take(count).Min(p => p.Y), 3.48, 3.52);

        // Overlong chord clamps to half circle
        var bent = new MorphLoaderStroke(12, 12, 20, 0, 1.0 / 8.5, 3, 1);
        int bentCount = MorphLoaderShapes.Sample(bent, 20, pts);
        Assert.InRange(pts.Take(bentCount).Min(p => p.Y), 1.95, 2.05);

        // BusyPulse: 1 at 0, 0.45 at 0.9s, 1 at 1.8s
        Assert.Equal(1.0, MorphLoaderShapes.BusyPulseOpacity(0), 9);
        Assert.Equal(0.45, MorphLoaderShapes.BusyPulseOpacity(0.9), 9);
        Assert.Equal(1.0, MorphLoaderShapes.BusyPulseOpacity(1.8), 9);
    }

    // =========================================================================
    // 2. 28-Spring Engine Choreography (1:1 with official MorphLoaderEngineTests)
    // =========================================================================

    [Fact]
    public void MorphLoaderEngine_Springs_Stagger_TurnUpright_Interruptions_And_Gather_MatchOfficial()
    {
        // Fitted critically-damped spring constants
        Assert.InRange(MorphLoaderEngine.ShapeSpring.Stiffness, 129.1, 132.1);
        Assert.InRange(MorphLoaderEngine.ShapeSpring.Damping, 22.6, 23.2);
        Assert.InRange(MorphLoaderEngine.ResultSpring.Stiffness, 99.8, 102.8);
        Assert.InRange(MorphLoaderEngine.ResultSpring.Damping, 19.83, 20.43);
        Assert.InRange(MorphLoaderEngine.TurnSpring.Stiffness, 74.8, 77.8);
        Assert.InRange(MorphLoaderEngine.TurnSpring.Damping, 17.2, 17.8);
        foreach (var spec in new[] { MorphLoaderEngine.ShapeSpring, MorphLoaderEngine.ResultSpring, MorphLoaderEngine.TurnSpring, MorphLoaderEngine.WeightSpring })
        {
            Assert.Equal(1.0, spec.DampingRatio, 9);
        }

        // Stalled frame clamps to MaxStep (1/16 s)
        var clampEngine = new MorphLoaderEngine();
        clampEngine.Step(0.5);
        Assert.Equal(1.0 / 16.0, clampEngine.LoopTime, 12);

        // Result freezes loop immediately, staggers strokes 35ms apart, follows exact closed-form ResultSpring, and pops to 1.14
        var engine = new MorphLoaderEngine();
        RunEngine(engine, 1.0);
        engine.MorphTo(MorphLoaderVariant.Dots, MorphLoaderStatus.Success);
        Assert.Equal(0.0, engine.LoopWeight, 9);
        double frozenClock = engine.LoopTime;

        engine.Step(Frame);
        Assert.False(engine.IsWaiting(0));
        Assert.True(engine.IsWaiting(1));
        Assert.True(engine.BaseOf(0, MorphLoaderStroke.CxIndex) > 5.0);
        Assert.Equal(12.0, engine.BaseOf(1, MorphLoaderStroke.CyIndex), 9);

        engine.Step(Frame);
        engine.Step(Frame);
        Assert.False(engine.IsWaiting(1));
        Assert.True(engine.IsWaiting(2));

        var check = Rest(MorphLoaderShape.Check);
        var (d, _) = SpringSolver.Evaluate(MorphLoaderEngine.ResultSpring, 5.0 - check[0].Cx, 0.0, 3 * Frame);
        Assert.Equal(check[0].Cx + d, engine.BaseOf(0, MorphLoaderStroke.CxIndex), 9);

        double peakScale = 1.0;
        for (int i = 0; i < 30; i++)
        {
            engine.Step(Frame);
            peakScale = Math.Max(peakScale, engine.Scale);
        }
        Assert.InRange(peakScale, 1.135, 1.142);

        RunEngine(engine, 2.0);
        Assert.Equal(frozenClock, engine.LoopTime, 9);
        Assert.False(engine.IsSettling);
        Assert.False(engine.NeedsFrames);
        for (int s = 0; s < 4; s++)
        {
            Assert.InRange(engine.Strokes[s].Cx, check[s].Cx - 1e-3, check[s].Cx + 1e-3);
            Assert.InRange(engine.Strokes[s].Cy, check[s].Cy - 1e-3, check[s].Cy + 1e-3);
            Assert.InRange(engine.Strokes[s].Length, check[s].Length - 1e-3, check[s].Length + 1e-3);
            Assert.InRange(engine.Strokes[s].Width, 2.499, 2.501);
            Assert.InRange(engine.Strokes[s].Opacity, 0.999, 1.001);
        }

        // Ring turns 330°/s and carries velocity forward to NextUpright on result
        var ringEngine = new MorphLoaderEngine();
        ringEngine.MorphTo(MorphLoaderVariant.Ring, MorphLoaderStatus.Loading);
        RunEngine(ringEngine, 0.5);
        Assert.InRange(ringEngine.Rotation, 164.5, 165.5);
        Assert.Equal(330.0, ringEngine.RotationVelocity, 9);
        double thetaAtResult = ringEngine.Rotation;
        ringEngine.MorphTo(MorphLoaderVariant.Ring, MorphLoaderStatus.Success);
        Assert.Equal(330.0, ringEngine.RotationVelocity, 9);
        ringEngine.Step(Frame);
        Assert.True(ringEngine.Rotation > thetaAtResult);
        RunEngine(ringEngine, 2.5);
        Assert.Equal(MorphLoaderShapes.NextUpright(thetaAtResult), ringEngine.Rotation, 3);

        // Return to loading: gathers together (no stagger) and fades loop weight in within 100ms
        ringEngine.MorphTo(MorphLoaderVariant.Ring, MorphLoaderStatus.Loading);
        Assert.Equal(0.0, ringEngine.LoopWeight, 9);
        for (int s = 0; s < 4; s++)
        {
            Assert.False(ringEngine.IsWaiting(s));
        }
        ringEngine.Step(Frame);
        ringEngine.Step(Frame);
        Assert.InRange(ringEngine.LoopWeight, 0.44, 0.56);
        RunEngine(ringEngine, 0.067);
        Assert.True(ringEngine.LoopWeight > 0.95);

        // Leaving Dots starts length at -DotWidth (-4) so dots travel before stretching, and 4th stroke fades in
        var dotLeave = new MorphLoaderEngine();
        dotLeave.MorphTo(MorphLoaderVariant.Bars, MorphLoaderStatus.Loading);
        Assert.Equal(-4.0, dotLeave.BaseOf(0, MorphLoaderStroke.LengthIndex), 9);
        Assert.Equal(0.0, dotLeave.Strokes[3].Opacity, 9);
        RunEngine(dotLeave, 0.1);
        Assert.InRange(dotLeave.Strokes[3].Opacity, 0.01, 0.9);

        // Interrupted morph keeps velocity continuously
        var interrupt = new MorphLoaderEngine();
        interrupt.MorphTo(MorphLoaderVariant.Square, MorphLoaderStatus.Loading);
        RunEngine(interrupt, 0.184);
        double pos = interrupt.BaseOf(0, MorphLoaderStroke.CxIndex);
        double vel = interrupt.VelocityOf(0, MorphLoaderStroke.CxIndex);
        Assert.NotEqual(0.0, vel);
        interrupt.MorphTo(MorphLoaderVariant.Dots, MorphLoaderStatus.Loading);
        Assert.Equal(pos, interrupt.BaseOf(0, MorphLoaderStroke.CxIndex), 12);
        Assert.Equal(vel, interrupt.VelocityOf(0, MorphLoaderStroke.CxIndex), 12);
    }

    // =========================================================================
    // 3. Mounted Control Lifecycle, Zero DOM Rebuilds, Tones, Reduced Motion & A11y
    // =========================================================================

    [Fact]
    public void MorphLoader_FullMotion_Loops_Morphs_FiresSettled_And_HasZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 400f, height: 300f);
        var variant = new State<MorphLoaderVariant>(MorphLoaderVariant.Ring);
        var status = new State<MorphLoaderStatus>(MorphLoaderStatus.Loading);
        var settled = new List<MorphLoaderStatus>();
        MorphLoader? instance = null;

        host.Mount(() => new Div
        {
            Class = "flex items-center justify-center p-8",
            Children =
            [
                new MorphLoader
                {
                    Size = 72f,
                    Variant = variant.Value,
                    Status = status.Value,
                    Foreground = Color.Black,
                    OnReady = m => instance = m,
                    OnSettled = e => settled.Add(e.Status),
                },
            ],
        });

        Assert.NotNull(instance);
        var rootEl = host.FindBySlot("arc-morph-loader")!;
        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaceBefore);
        Assert.Equal(72f, surfaceBefore[0].GetBoundingClientRect().Width, 1);
        Assert.Equal(72f, surfaceBefore[0].GetBoundingClientRect().Height, 1);
        Assert.Equal("loading", rootEl.GetAttribute("data-status"));
        Assert.Equal("Loading", rootEl.GetAttribute("aria-label"));
        Assert.Equal("polite", rootEl.GetAttribute("aria-live"));
        Assert.True(instance!.IsLooping);
        Assert.False(instance.IsPulsing);

        // Advance 30 frames while looping: zero DOM rebuilds
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(instance.Engine.LoopTime > 0.4);
        Assert.Same(surfaceBefore[0], host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // Transition to Success: OKLab tone tweens over 240ms, Settled fires once settled, loop stops
        status.Value = MorphLoaderStatus.Success;
        host.Frame();
        Assert.Equal("success", rootEl.GetAttribute("data-status"));
        Assert.Equal("Done", rootEl.GetAttribute("aria-label"));
        Assert.Equal(72f, surfaceBefore[0].GetBoundingClientRect().Width, 1);

        Color successToken = ArcThemeManager.PeekTokens().Success;
        for (int i = 0; i < 6; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Empty(settled);
        Assert.NotEqual(Color.Black, instance.InkColor);
        Assert.NotEqual(successToken, instance.InkColor);
        Assert.True(instance.Engine.IsSettling);

        for (int i = 0; i < 110; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal([MorphLoaderStatus.Success], settled);
        Assert.False(instance.IsLooping);
        Assert.Equal(successToken, instance.InkColor);
        Assert.Same(surfaceBefore[0], host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // Back to Loading resumes loop and does not re-fire Settled
        status.Value = MorphLoaderStatus.Loading;
        host.Frame();
        Assert.True(instance.IsLooping);
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Single(settled);
        Assert.Equal(Color.Black, instance.InkColor);
        Assert.Same(surfaceBefore[0], host.FindAll(static e => e is DrawingSurfaceElement).Single());
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MorphLoader_ReducedMotion_MotionOff_ToneOff_And_Decorative_MatchOfficial()
    {
        using var host = new SpecialTestHost(width: 400f, height: 300f);
        var status = new State<MorphLoaderStatus>(MorphLoaderStatus.Loading);
        var settled = new List<MorphLoaderStatus>();
        MorphLoader? reducedLoader = null;
        MorphLoader? offLoader = null;
        MorphLoader? toneOffLoader = null;

        host.Mount(() => new Div
        {
            Class = "flex items-center gap-6 p-6",
            Children =
            [
                new MorphLoader
                {
                    Variant = MorphLoaderVariant.Dots,
                    Status = status.Value,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    Labels = new MorphLoaderLabels { Loading = "Saving", Success = "Saved", Error = "Couldn't save" },
                    OnReady = m => reducedLoader = m,
                    OnSettled = e => settled.Add(e.Status),
                },
                new MorphLoader
                {
                    Variant = MorphLoaderVariant.Ring,
                    Status = status.Value,
                    MotionLevelOverride = ArcMotionLevel.Off,
                    IsDecorative = true,
                    OnReady = m => offLoader = m,
                },
                new MorphLoader
                {
                    Variant = MorphLoaderVariant.Bars,
                    Status = MorphLoaderStatus.Error,
                    Foreground = Color.FromRgb(0x1E, 0x3A, 0x8A),
                    Tone = false,
                    OnReady = m => toneOffLoader = m,
                },
            ],
        });

        Assert.NotNull(reducedLoader);
        Assert.NotNull(offLoader);
        Assert.NotNull(toneOffLoader);

        // Reduced motion breathes opacity while loading without moving strokes
        Assert.False(reducedLoader!.IsLooping);
        Assert.True(reducedLoader.IsPulsing);
        var initialStrokes = reducedLoader.Engine.Strokes.ToArray();
        for (int i = 0; i < 56; i++) // ~900ms = half a 1.8s breath
        {
            host.AdvanceClock(16);
        }
        Assert.True(reducedLoader.PulseOpacity < 0.50, $"Expected dimmed pulse opacity < 0.50, got {reducedLoader.PulseOpacity}");
        Assert.True(reducedLoader.PulseOpacity >= MorphLoaderShapes.BusyPulseMinOpacity - 1e-6);
        Assert.Equal(initialStrokes, reducedLoader.Engine.Strokes.ToArray());
        Assert.Equal(0.0, reducedLoader.Engine.Rotation, 9);

        // Motion off stays still & opaque
        Assert.False(offLoader!.IsLooping);
        Assert.False(offLoader.IsPulsing);
        Assert.Equal(1.0, offLoader.PulseOpacity, 9);

        // Tone=false keeps explicit Foreground on Error
        Assert.Equal(Color.FromRgb(0x1E, 0x3A, 0x8A), toneOffLoader!.InkColor);

        // Accessibility: custom labels on first loader, decorative hidden on second
        var slots = host.FindAllBySlot("arc-morph-loader");
        Assert.Equal("Saving", slots[0].GetAttribute("aria-label"));
        Assert.Equal("polite", slots[0].GetAttribute("aria-live"));
        Assert.Equal("true", slots[1].GetAttribute("aria-hidden"));
        Assert.Null(slots[1].GetAttribute("aria-label"));

        // Reduced motion switches to Success instantaneously, fires Settled immediately, stops pulsing
        status.Value = MorphLoaderStatus.Success;
        host.Frame();
        Assert.Equal([MorphLoaderStatus.Success], settled);
        Assert.False(reducedLoader.IsPulsing);
        Assert.Equal(1.0, reducedLoader.PulseOpacity, 9);
        Assert.Equal(ArcThemeManager.PeekTokens().Success, reducedLoader.InkColor);
        Assert.Equal("Saved", slots[0].GetAttribute("aria-label"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MorphLoader_VariantChangeDuringResult_And_AllStatesRenderCleanly()
    {
        using var host = new SpecialTestHost(width: 600f, height: 300f);
        var variant = new State<MorphLoaderVariant>(MorphLoaderVariant.Dots);
        var status = new State<MorphLoaderStatus>(MorphLoaderStatus.Loading);
        MorphLoader? loader = null;

        host.Mount(() => new Div
        {
            Class = "flex items-center justify-center p-6",
            Children =
            [
                new MorphLoader
                {
                    Size = 48f,
                    Variant = variant.Value,
                    Status = status.Value,
                    OnReady = m => loader = m,
                },
            ],
        });

        Assert.NotNull(loader);
        foreach (MorphLoaderVariant v in Enum.GetValues<MorphLoaderVariant>())
        {
            variant.Value = v;
            host.Frame();
            for (int i = 0; i < 8; i++) host.AdvanceClock(16);
        }

        // Transition to Success, change Variant during result, then return to Loading -> picks up new variant
        status.Value = MorphLoaderStatus.Success;
        host.Frame();
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        variant.Value = MorphLoaderVariant.Square;
        host.Frame();
        status.Value = MorphLoaderStatus.Loading;
        host.Frame();
        Assert.Equal(14.0, loader!.Engine.TargetOf(0, MorphLoaderStroke.LengthIndex), 9);
        Assert.True(loader.Engine.RotationFollowsLoop);

        // Success -> Error re-folds with new pop
        status.Value = MorphLoaderStatus.Error;
        host.Frame();
        host.AdvanceClock(16);
        Assert.True(loader.Engine.Scale > 1.0);
        for (int i = 0; i < 100; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, loader.Engine.Scale, 9);

        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 50);
        Assert.Empty(host.Diagnostics);
    }

    // =========================================================================
    // 4. Mandatory 2x Retina Real-Font Visual Verification Screenshots
    // =========================================================================

    [Fact]
    public void MorphLoader_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Hero 72px Accent + All 6 States & Tone-off row + Sizes row (16/24/32/48)
        RenderVisualShot(
            Path.Combine(ShotDir, "MorphLoader_default.png"),
            width: 860f,
            height: 500f,
            appearance: ArcAppearance.Light,
            rootNode: new OverviewShotHost(isDark: false),
            interact: static (_, clock, runFrame) =>
            {
                // Advance 225ms so Dots, Bars, Ring, and Square show expressive resting/looping silhouettes
                for (int i = 0; i < 14; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive Light state: Mid-animation choreography strip — active hopping Dots, sine Bars,
        //    turning Ring, tumbling open-corner Square, mid-fold Ring→Check (1.14× pop + OKLab mid-tween + stagger),
        //    mid-fold Bars→Cross, plus live InButton upload showcase!
        var midCheckStatus = new State<MorphLoaderStatus>(MorphLoaderStatus.Loading);
        var midCrossStatus = new State<MorphLoaderStatus>(MorphLoaderStatus.Loading);
        var morphStageVariant = new State<MorphLoaderVariant>(MorphLoaderVariant.Dots);
        RenderVisualShot(
            Path.Combine(ShotDir, "MorphLoader_interactive.png"),
            width: 880f,
            height: 520f,
            appearance: ArcAppearance.Light,
            rootNode: new InteractiveShotHost(midCheckStatus, midCrossStatus, morphStageVariant),
            interact: (_, clock, runFrame) =>
            {
                // Run initial loading loops for ~360ms so Ring/Square are mid-turn
                for (int i = 0; i < 22; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Trigger live morphs: Ring -> Check, Bars -> Cross, Dots -> Square
                midCheckStatus.Value = MorphLoaderStatus.Success;
                midCrossStatus.Value = MorphLoaderStatus.Error;
                morphStageVariant.Value = MorphLoaderVariant.Square;
                runFrame();
                // Advance ~144ms (9 frames) right onto the 1.14× pop peak & mid-staggered fold & mid-OKLab color tween!
                for (int i = 0; i < 9; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Full dark-mode showcase (Accent hero, all 6 states + Tone off, Sizes row)
        RenderVisualShot(
            Path.Combine(ShotDir, "MorphLoader_dark.png"),
            width: 860f,
            height: 500f,
            appearance: ArcAppearance.Dark,
            rootNode: new OverviewShotHost(isDark: true),
            interact: static (_, clock, runFrame) =>
            {
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "MorphLoader_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "MorphLoader_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "MorphLoader_dark.png")));
    }

    private sealed partial class OverviewShotHost(bool isDark) : Component
    {
        protected override Node Build()
        {
            var tokens = ArcThemeManager.Tokens;
            return new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 24px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap: 6px;",
                        Children =
                        [
                            new UIText(isDark ? "MorphLoader — Dark Theme" : "MorphLoader — Default & States")
                            {
                                Class = "text-sm font-semibold text-foreground",
                            },
                            new UIText("24-unit grid · 28 critically damped springs · 4 continuous strokes")
                            {
                                Class = "text-xs text-muted",
                            },
                        ],
                    },
                    // Top row: 72px Accent Hero + 6-state matrix (with Tone off row)
                    new Div
                    {
                        Class = "flex w-full items-center justify-center",
                        Style = "gap: 24px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center justify-center rounded-[16px] border border-border bg-surface",
                                Style = "width: 184px; height: 176px; gap: 14px;",
                                Children =
                                [
                                    new MorphLoader
                                    {
                                        Size = 72f,
                                        Variant = MorphLoaderVariant.Ring,
                                        Foreground = tokens.Accent,
                                    },
                                    new UIText("72 px · Accent") { Class = "text-xs text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center justify-center rounded-[16px] border border-border bg-surface",
                                Style = "width: 556px; height: 176px; padding: 20px 24px; gap: 22px;",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex w-full items-center",
                                        Children =
                                        [
                                            ShotCell("Dots", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Dots }),
                                            ShotCell("Bars", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Bars }),
                                            ShotCell("Ring", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Ring }),
                                            ShotCell("Square", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Square }),
                                            ShotCell("Success", new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Success }),
                                            ShotCell("Error", new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Error }),
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = "flex w-full items-center",
                                        Children =
                                        [
                                            new Div
                                            {
                                                Class = "flex items-center justify-center",
                                                Style = "flex: 4 1 0;",
                                                Children = [new UIText("Tone off") { Class = "text-xs text-muted text-center" }],
                                            },
                                            new Div
                                            {
                                                Class = "flex items-center justify-center",
                                                Style = "flex: 1 1 0;",
                                                Children = [new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Success, Tone = false }],
                                            },
                                            new Div
                                            {
                                                Class = "flex items-center justify-center",
                                                Style = "flex: 1 1 0;",
                                                Children = [new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Error, Tone = false }],
                                            },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    // Bottom row: Sizes (16 / 24 / 32 / 48)
                    new Div
                    {
                        Class = "flex items-center justify-center rounded-[16px] border border-border bg-surface",
                        Style = "width: 764px; padding: 18px 28px; gap: 48px;",
                        Children =
                        [
                            new UIText("Sizes") { Class = "text-xs font-medium text-secondary" },
                            SizeShotCell("16 (sw 3)", 16f, 3f),
                            SizeShotCell("24", 24f, 2.5f),
                            SizeShotCell("32", 32f, 2.5f),
                            SizeShotCell("48", 48f, 2.5f),
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class InteractiveShotHost(
        State<MorphLoaderStatus> midCheckStatus,
        State<MorphLoaderStatus> midCrossStatus,
        State<MorphLoaderVariant> morphStageVariant) : Component
    {
        protected override Node Build()
        {
            var tokens = ArcThemeManager.Tokens;
            return new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 24px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "gap: 6px;",
                        Children =
                        [
                            new UIText("MorphLoader — Live Mid-Transition Choreography")
                            {
                                Class = "text-sm font-semibold text-foreground",
                            },
                            new UIText("Active loops, 1.14× pop + 35 ms staggered result folds, OKLab tone tween, and reduced-motion breath")
                            {
                                Class = "text-xs text-muted",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "grid w-full grid-cols-4 items-center rounded-[16px] border border-border bg-surface",
                        Style = "max-width: 780px; padding: 24px 20px; gap: 16px;",
                        Children =
                        [
                            ShotTile("Dots → Square (morphing)", new MorphLoader { Size = 56f, Variant = morphStageVariant.Value, Foreground = tokens.Accent }),
                            ShotTile("Ring → Check (pop 1.14×)", new MorphLoader { Size = 56f, Variant = MorphLoaderVariant.Ring, Status = midCheckStatus.Value, Foreground = tokens.Accent }),
                            ShotTile("Bars → Cross (staggered)", new MorphLoader { Size = 56f, Variant = MorphLoaderVariant.Bars, Status = midCrossStatus.Value, Foreground = tokens.Accent }),
                            ShotTile("Square (open corners)", new MorphLoader { Size = 56f, Variant = MorphLoaderVariant.Square, Foreground = tokens.Foreground }),
                        ],
                    },
                    new Div
                    {
                        Class = "flex w-full items-center justify-center",
                        Style = "max-width: 780px; gap: 20px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center rounded-[14px] border border-border bg-surface",
                                Style = "padding: 14px 20px; gap: 14px;",
                                Children =
                                [
                                    new MorphLoader { Size = 18f, Variant = MorphLoaderVariant.Ring, IsDecorative = true },
                                    new UIText("Uploading report…") { Class = "text-sm font-medium text-foreground" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center rounded-[14px] border border-border bg-surface",
                                Style = "padding: 14px 20px; gap: 14px;",
                                Children =
                                [
                                    new MorphLoader { Size = 18f, Variant = MorphLoaderVariant.Ring, Status = MorphLoaderStatus.Success, IsDecorative = true },
                                    new UIText("Uploaded") { Class = "text-sm font-medium text-foreground" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center rounded-[14px] border border-border bg-surface",
                                Style = "padding: 14px 20px; gap: 14px;",
                                Children =
                                [
                                    new MorphLoader { Size = 24f, Variant = MorphLoaderVariant.Square, MotionLevelOverride = ArcMotionLevel.Reduced },
                                    new UIText("Reduced motion (pulse)") { Class = "text-xs text-secondary" },
                                ],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private static Node ShotCell(string caption, Node loader) => new Div
    {
        Class = "flex flex-col items-center justify-center",
        Style = "flex: 1 1 0; gap: 10px;",
        Children =
        [
            loader,
            new UIText(caption) { Class = "text-xs text-muted text-center" },
        ],
    };

    private static Node ShotTile(string caption, Node loader) => new Div
    {
        Class = "flex flex-col items-center justify-center",
        Style = "gap: 14px; min-height: 112px;",
        Children =
        [
            loader,
            new UIText(caption) { Class = "text-xs text-secondary text-center" },
        ],
    };

    private static Node SizeShotCell(string caption, float size, float strokeWidth) => new Div
    {
        Class = "flex flex-col items-center",
        Style = "gap: 10px;",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "height: 48px;",
                Children = [new MorphLoader { Variant = MorphLoaderVariant.Ring, Size = size, StrokeWidth = strokeWidth }],
            },
            new UIText(caption) { Class = "text-xs text-muted text-center" },
        ],
    };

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
}
