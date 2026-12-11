using System;
using System.Collections.Generic;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance tests for <see cref="AiSpark"/>, <see cref="AiSparkPose"/>,
/// <see cref="AiSparkRay"/>, <see cref="AiSparkMark"/>, <see cref="AiSparkLabels"/>, and <see cref="AiSparkSamples"/>
/// against official <c>TKCode.Arc.Special.Ai</c>:
/// exact pose math, seamless loops, continuous-velocity critically damped status blends, monotonic cubic-Hermite spin
/// glide, done gather, error shake &amp; OKLab danger tone easing, optical weight hinting, diagonal dots (&lt; 18 px),
/// writing satellite particles (&gt;= 40 px), all five variants (Mark, Pill, Avatar, Button, Inline), Light &amp; Dark
/// OKLCH themes, Full/Reduced/Off motion compliance, zero per-frame DOM rebuilds across 150+ frames, zero simulation
/// allocations, and clean <c>OnUnmount()</c> / <c>Off</c> motion timer teardown.
/// </summary>
[Collection("SpecialTheme")]
public sealed class AiSparkFidelityTests
{
    private static double[] Snapshot(AiSparkMark mark) => mark.Pose.ToArray();

    private static double MaxDifference(double[] a, double[] b)
    {
        double max = 0.0;
        for (int i = 0; i < a.Length; i++)
        {
            max = Math.Max(max, Math.Abs(a[i] - b[i]));
        }
        return max;
    }

    private static void Run(AiSparkMark mark, double seconds, double frame = 1.0 / 60.0)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += frame)
        {
            mark.Advance(frame);
        }
    }

    private static (SpecialTestHost Host, AiSpark Spark) MountSpark(
        ArcMotionLevel level = ArcMotionLevel.Off,
        Action<AiSpark>? setup = null)
    {
        var host = new SpecialTestHost(width: 480f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
        AiSpark? mounted = null;
        var spark = new AiSpark
        {
            OnReady = s => mounted = s,
        };
        setup?.Invoke(spark);
        host.Mount(new Div
        {
            Class = "p-6 flex items-center justify-center bg-background",
            Children = [spark],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    [Fact]
    public void Defaults_SelfPlayIdle_Accent_24px_AndStatusAliasCompatibility()
    {
        Assert.Equal(AiSparkStatus.Writing, AiSparkStatus.Generating);

        var (host, spark) = MountSpark(ArcMotionLevel.Off);
        using (host)
        {
            Assert.Null(spark.Status);
            Assert.Equal(AiSparkStatus.Idle, spark.EffectiveStatus);
            Assert.True(spark.Mark.IsSelfPlaying);
            Assert.Equal(AiSparkVariant.Mark, spark.Variant);
            Assert.Equal(AiSparkTone.Accent, spark.Tone);
            Assert.Equal(1.0, spark.Speed);
            Assert.True(spark.Twinkle);
            Assert.True(spark.Announce);
            Assert.Equal(24f, spark.ResolvedSize);

            var rootEl = host.FindBySlot("arc-ai-spark");
            Assert.NotNull(rootEl);
            Assert.Equal("idle", rootEl!.GetAttribute("data-status"));
            Assert.Equal("mark", rootEl.GetAttribute("data-variant"));
            Assert.Equal("AI is ready", rootEl.GetAttribute("aria-label"));
            Assert.Null(rootEl.GetAttribute("aria-live")); // self-play never speaks as live region

            var surfaceEl = host.FindBySlot("arc-ai-spark-mark") as DrawingSurfaceElement;
            Assert.NotNull(surfaceEl);
            Assert.Equal(24f, surfaceEl!.LastMeasuredSize.Width, precision: 2);
            Assert.Equal(24f, surfaceEl.LastMeasuredSize.Height, precision: 2);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void VariantsAndSizes_ResolveOfficialDimensions_AndPillIs28pxHigh()
    {
        // Avatar default 32px with tinted tile
        {
            var (host, spark) = MountSpark(ArcMotionLevel.Off, s =>
            {
                s.Variant = AiSparkVariant.Avatar;
                s.Status = AiSparkStatus.Idle;
            });
            using (host)
            {
                Assert.Equal(32f, spark.ResolvedSize);
                Assert.True(spark.Mark.IsTile);
                Assert.True(spark.Mark.TileColor.A > 0f && spark.Mark.TileColor.A < 0.35f);
                var surface = (DrawingSurfaceElement)host.FindBySlot("arc-ai-spark-mark")!;
                Assert.Equal(32f, surface.LastMeasuredSize.Width, precision: 2);
                Assert.Equal(32f, surface.LastMeasuredSize.Height, precision: 2);
            }
        }

        // Pill default 16px mark inside 28px high capsule, with labels for every status
        {
            using var host = new SpecialTestHost(width: 480f, height: 240f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var expected = new (AiSparkStatus Status, string Text, bool Busy)[]
            {
                (AiSparkStatus.Idle, "Ready", false),
                (AiSparkStatus.Thinking, "Thinking", true),
                (AiSparkStatus.Writing, "Writing", true),
                (AiSparkStatus.Done, "Done", false),
                (AiSparkStatus.Error, "Couldn't finish", false),
            };

            AiSpark? spark = null;
            foreach (var (status, text, busy) in expected)
            {
                host.Mount(new AiSpark
                {
                    Variant = AiSparkVariant.Pill,
                    Status = status,
                    OnReady = s => spark = s,
                });
                Assert.NotNull(spark);
                Assert.Equal(16f, spark!.ResolvedSize);
                Assert.False(spark.Mark.IsTile);
                Assert.Equal(text, spark.LabelText);
                Assert.Equal(busy, spark.IsLabelShimmering);
                var surface = (DrawingSurfaceElement)host.FindBySlot("arc-ai-spark-mark")!;
                Assert.Equal(28f, surface.LastMeasuredSize.Height, precision: 2);
                Assert.True(surface.LastMeasuredSize.Width > 50f);
            }

            // Custom label keeps its text across status change (no crossfade) and only stops shimmering
            AiSpark? customSpark = null;
            host.Mount(new AiSpark
            {
                Key = "pill-custom",
                Variant = AiSparkVariant.Pill,
                Status = AiSparkStatus.Thinking,
                Label = "Searching 4 sources",
                OnReady = s => customSpark = s,
            });
            Assert.NotNull(customSpark);
            Assert.Equal("Searching 4 sources", customSpark!.LabelText);
            Assert.True(customSpark.IsLabelShimmering);
            host.Mount(new AiSpark
            {
                Key = "pill-custom",
                Variant = AiSparkVariant.Pill,
                Status = AiSparkStatus.Done,
                Label = "Searching 4 sources",
            });
            Assert.Equal("Searching 4 sources", customSpark.LabelText);
            Assert.False(customSpark.IsLabelShimmering);
            Assert.False(customSpark.IsLabelCrossfading);
        }

        // Button (32px capsule, keyboard focusable & activatable) and Inline (14px mark)
        {
            bool clicked = false;
            var (host, spark) = MountSpark(ArcMotionLevel.Full, s =>
            {
                s.Variant = AiSparkVariant.Button;
                s.Status = AiSparkStatus.Idle;
                s.Label = "Ask AI";
                s.OnClick = () => clicked = true;
            });
            using (host)
            {
                Assert.Equal(16f, spark.ResolvedSize);
                var surface = (DrawingSurfaceElement)host.FindBySlot("arc-ai-spark-mark")!;
                Assert.Equal(32f, surface.LastMeasuredSize.Height, precision: 2);
                var rootEl = host.FindBySlot("arc-ai-spark")!;
                host.KeyDown(rootEl, PhysicalKey.Enter);
                Assert.True(clicked);
                Assert.Empty(host.Diagnostics);
            }
        }

        {
            var (host, spark) = MountSpark(ArcMotionLevel.Off, s =>
            {
                s.Variant = AiSparkVariant.Inline;
                s.Status = AiSparkStatus.Writing;
                s.Label = "drafting";
            });
            using (host)
            {
                Assert.Equal(14f, spark.ResolvedSize);
                Assert.Equal("drafting", spark.LabelText);
                var surface = (DrawingSurfaceElement)host.FindBySlot("arc-ai-spark-mark")!;
                Assert.True(surface.LastMeasuredSize.Width > 30f);
                Assert.True(surface.LastMeasuredSize.Height >= 14f);
            }
        }
    }

    [Fact]
    public void CustomLabels_AndAccessibilityLiveRegion_MatchOfficialBehavior()
    {
        var customLabels = new AiSparkLabels { Writing = "Rédaction", WritingPhrase = "L'IA rédige" };
        {
            var (host, spark) = MountSpark(ArcMotionLevel.Off, s =>
            {
                s.Variant = AiSparkVariant.Pill;
                s.Status = AiSparkStatus.Generating;
                s.Labels = customLabels;
            });
            using (host)
            {
                Assert.Equal("Rédaction", spark.LabelText);
                Assert.Equal("Rédaction", spark.SpokenName);
                var rootEl = host.FindBySlot("arc-ai-spark")!;
                Assert.Equal("polite", rootEl.GetAttribute("aria-live"));
                Assert.Equal("Rédaction", rootEl.GetAttribute("aria-label"));
            }
        }

        {
            var (host, spark) = MountSpark(ArcMotionLevel.Off, s =>
            {
                s.Variant = AiSparkVariant.Mark;
                s.Status = AiSparkStatus.Generating;
                s.Labels = customLabels;
                s.Announce = false;
                s.AccessibleName = "Assistant";
            });
            using (host)
            {
                Assert.Equal("Assistant", spark.SpokenName);
                var rootEl = host.FindBySlot("arc-ai-spark")!;
                Assert.Null(rootEl.GetAttribute("aria-live"));
                Assert.Equal("Assistant", rootEl.GetAttribute("aria-label"));
            }
        }
    }

    [Fact]
    public void PoseMath_LoopsCrestHeartbeatStillGatherShakeAndWeight_MatchOfficialSpec()
    {
        // Seamless loops across Idle (6.4s), Thinking (1.9s), and Writing (1.04s)
        Span<double> a = stackalloc double[AiSparkPose.Count];
        Span<double> b = stackalloc double[AiSparkPose.Count];
        foreach (var (status, period) in new[]
                 {
                     (AiSparkStatus.Idle, AiSparkPose.IdlePeriod),
                     (AiSparkStatus.Thinking, AiSparkPose.ThinkingPeriod),
                     (AiSparkStatus.Generating, AiSparkPose.BeatPeriod),
                 })
        {
            foreach (double t in new[] { 0.0, 0.37, 1.21 })
            {
                AiSparkPose.Write(status, true, false, t, a);
                AiSparkPose.Write(status, true, false, t + period * 3.0, b);
                for (int i = 0; i < AiSparkPose.Count; i++)
                {
                    Assert.Equal(a[i], b[i], precision: 9);
                }
            }
        }

        // Thinking crest travels clockwise: 12 o'clock at t=0, 3 o'clock a quarter period later
        AiSparkPose.Write(AiSparkStatus.Thinking, true, false, 0.0, a);
        Assert.True(a[AiSparkPose.Primary] > a[AiSparkPose.Primary + 1]);
        AiSparkPose.Write(AiSparkStatus.Thinking, true, false, AiSparkPose.ThinkingPeriod / 4.0, a);
        Assert.True(a[AiSparkPose.Primary + 1] > a[AiSparkPose.Primary]);

        // Writing heartbeat fires vertical axis first; dub (0.17) weaker than lub (0)
        AiSparkPose.Write(AiSparkStatus.Generating, true, false, 0.0, a);
        Assert.True(a[AiSparkPose.Primary] > a[AiSparkPose.Primary + 1]);
        Assert.True(AiSparkPose.Beat(0.17, 0.0) < AiSparkPose.Beat(0.0, 0.0));
        Assert.True(AiSparkPose.Beat(0.17, 0.0) > 0.5);

        // Still poses do not move; Error rays shorter & diagonals dimmer; Idle with twinkle=false is all 1s
        foreach (AiSparkStatus status in new[] { AiSparkStatus.Idle, AiSparkStatus.Thinking, AiSparkStatus.Writing, AiSparkStatus.Done, AiSparkStatus.Error })
        {
            AiSparkPose.Write(status, true, true, 0.0, a);
            AiSparkPose.Write(status, true, true, 2.3, b);
            Assert.Equal(a.ToArray(), b.ToArray());
        }
        AiSparkPose.Write(AiSparkStatus.Error, true, true, 0.0, a);
        Assert.True(a[AiSparkPose.Primary] < 1.0);
        Assert.True(a[AiSparkPose.DiagonalTone] < 1.0);
        AiSparkPose.Write(AiSparkStatus.Idle, false, false, 1.7, b);
        Assert.All(b.ToArray(), v => Assert.Equal(1.0, v));

        // Gather envelope: 0 -> 1 at 170ms -> monotonically 0 at 680ms with no overshoot
        Assert.Equal(0.0, AiSparkPose.Gather(0.0));
        Assert.Equal(1.0, AiSparkPose.Gather(AiSparkPose.GatherIn), precision: 9);
        Assert.Equal(0.0, AiSparkPose.Gather(AiSparkPose.GatherIn + AiSparkPose.GatherOut));
        double last = 1.0;
        for (double t = AiSparkPose.GatherIn; t < AiSparkPose.GatherIn + AiSparkPose.GatherOut; t += 0.01)
        {
            double g = AiSparkPose.Gather(t);
            Assert.True(g >= 0.0);
            Assert.True(g <= last + 1e-12);
            last = g;
        }

        // Shake envelope: non-zero at 50ms, decays cleanly, 0 at 460ms
        Assert.NotEqual(0.0, AiSparkPose.Shake(0.05));
        Assert.Equal(0.0, AiSparkPose.Shake(AiSparkPose.ShakeDuration));
        Assert.True(Math.Abs(AiSparkPose.Shake(0.4)) < Math.Abs(AiSparkPose.Shake(0.05)));

        // Optical weight hinting: 1 at 32px, heavier below, clamped to [0.92, 1.5]
        Assert.Equal(1.0, AiSparkPose.Weight(32.0), precision: 9);
        Assert.True(AiSparkPose.Weight(16.0) > AiSparkPose.Weight(24.0));
        Assert.True(AiSparkPose.Weight(12.0) <= 1.5);
        Assert.True(AiSparkPose.Weight(120.0) >= 0.92);
    }

    [Fact]
    public void RayGeometry_SkipsSubThresholdChanges_AndBuildsClosedTaperedPath()
    {
        var ray = new AiSparkRay();
        Assert.True(ray.Update(4.0, 46.0, 7.2));
        var first = ray.GetPath();
        Assert.False(first.IsEmpty);
        Assert.Equal(FillRule.EvenOdd, first.FillRule);

        // Sub-0.01 delta is a no-op and returns the exact cached VectorPath instance
        Assert.False(ray.Update(4.004, 46.005, 7.203));
        Assert.Same(first, ray.GetPath());

        // Significant delta rebuilds geometry cleanly
        Assert.True(ray.Update(4.0, 38.0, 7.2));
        var updated = ray.GetPath();
        Assert.NotSame(first, updated);
        Assert.False(updated.IsEmpty);
    }

    [Fact]
    public void SelfPlay_StepsThroughOfficialSequence_AndStopsWhenExplicitStatusSet()
    {
        var (host, spark) = MountSpark(ArcMotionLevel.Full);
        using (host)
        {
            var mark = spark.Mark;
            Assert.Equal(AiSparkStatus.Idle, spark.EffectiveStatus);
            Run(mark, 2.5);
            Assert.Equal(AiSparkStatus.Thinking, spark.EffectiveStatus);
            Run(mark, 3.6);
            Assert.Equal(AiSparkStatus.Writing, spark.EffectiveStatus);
            Run(mark, 4.2);
            Assert.Equal(AiSparkStatus.Done, spark.EffectiveStatus);
            Run(mark, 2.4);
            Assert.Equal(AiSparkStatus.Idle, spark.EffectiveStatus);
        }
    }

    [Fact]
    public void Blend_StartsExactlyWhereMarkIs_AndPreservesContinuityAcrossInterruptions()
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var mark = new AiSparkMark();
        mark.SetMounted(true, ArcMotionLevel.Full);
        mark.Configure(AiSparkStatus.Thinking, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        Run(mark, 1.3);

        double[] before = Snapshot(mark);
        mark.Configure(AiSparkStatus.Generating, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        Assert.True(mark.IsBlending);
        Assert.True(MaxDifference(Snapshot(mark), before) < 1e-9);

        // One frame later: smooth movement, no jump
        mark.Advance(1.0 / 60.0);
        Assert.True(MaxDifference(Snapshot(mark), before) < 0.05);

        // Interrupt mid-blend -> starts from live blended pose with zero jump
        Run(mark, 0.15);
        double[] mid = Snapshot(mark);
        mark.Configure(AiSparkStatus.Idle, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        Assert.True(MaxDifference(Snapshot(mark), mid) < 1e-9);

        Run(mark, 1.2);
        Assert.False(mark.IsBlending);
    }

    [Fact]
    public void Done_GathersThenSettles_AndSpinGlidesHomeWithMonotonicallyFallingSpeed()
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var mark = new AiSparkMark();
        mark.SetMounted(true, ArcMotionLevel.Full);
        mark.Configure(AiSparkStatus.Generating, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        Run(mark, 1.1);
        Assert.True(mark.SpinSpeedNow > 40.0);

        mark.Configure(AiSparkStatus.Done, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        double lastSpeed = mark.SpinSpeedNow;
        double peakGather = 0.0;
        for (int i = 0; i < 360; i++)
        {
            mark.Advance(1.0 / 60.0);
            peakGather = Math.Max(peakGather, mark.GatherNow);
            Assert.True(mark.SpinSpeedNow <= lastSpeed + 1e-9);
            lastSpeed = mark.SpinSpeedNow;
        }
        Assert.True(peakGather > 0.95);
        Assert.Equal(0.0, mark.GatherNow);
        Assert.Equal(0.0, mark.SpinSpeedNow);
        Assert.Equal(0.0, mark.Angle % 90.0, precision: 6);
        Run(mark, 1.0);
        Assert.False(mark.NeedsFrames());
        Assert.All(Snapshot(mark), v => Assert.True(Math.Abs(v - 1.0) < 1e-3));
    }

    [Fact]
    public void Error_ShakesOnce_EasesToMutedDangerInOklab_AndRecoversCleanly()
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var mark = new AiSparkMark();
        mark.SetMounted(true, ArcMotionLevel.Full);
        mark.Configure(AiSparkStatus.Idle, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        Color accent = mark.RayColor;

        mark.Configure(AiSparkStatus.Error, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        mark.Advance(0.05);
        Assert.NotEqual(0.0, mark.ShakeNow);
        Assert.InRange(mark.ErrorMix, 0.01, 0.99);

        Run(mark, 0.5);
        Assert.Equal(0.0, mark.ShakeNow);
        Assert.Equal(1.0, mark.ErrorMix, precision: 6);
        Assert.NotEqual(accent, mark.RayColor);

        Run(mark, 1.0);
        Assert.False(mark.NeedsFrames());
        Assert.True(mark.Pose[AiSparkPose.Primary] < 0.8);

        // Recovering eases tone back to accent
        mark.Configure(AiSparkStatus.Idle, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        Run(mark, 0.5);
        Assert.Equal(0.0, mark.ErrorMix, precision: 6);
        Assert.Equal(accent, mark.RayColor);
    }

    [Fact]
    public void Particles_Speed_Tones_AndMotionLevels_MatchOfficialSpec()
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);

        // Particles show while writing from 40px up, not at 24px
        var big = new AiSparkMark();
        big.SetMounted(true, ArcMotionLevel.Full);
        big.Configure(AiSparkStatus.Generating, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 48.0, tokens, ArcMotionLevel.Full);
        Run(big, 0.5);
        Assert.Equal(1.0, big.ParticleOpacity, precision: 6);

        var small = new AiSparkMark();
        small.SetMounted(true, ArcMotionLevel.Full);
        small.Configure(AiSparkStatus.Generating, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 24.0, tokens, ArcMotionLevel.Full);
        Run(small, 0.5);
        Assert.Equal(0.0, small.ParticleOpacity, precision: 6);

        // Speed multiplies spin
        var fast = new AiSparkMark();
        fast.SetMounted(true, ArcMotionLevel.Full);
        fast.Configure(AiSparkStatus.Thinking, AiSparkTone.Accent, null, null, 2.0, true, false, false, true, 32.0, tokens, ArcMotionLevel.Full);
        Run(fast, 2.0);
        Assert.InRange(fast.SpinSpeedNow, AiSparkPose.ThinkingSpin * 2.0 - 2.0, AiSparkPose.ThinkingSpin * 2.0 + 2.0);

        // Tones pick their ink and MarkColor overrides
        var toned = new AiSparkMark();
        toned.SetMounted(true, ArcMotionLevel.Off);
        toned.Configure(AiSparkStatus.Idle, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 24.0, tokens, ArcMotionLevel.Off);
        Assert.Equal(tokens.Accent, toned.RayColor);
        toned.Configure(AiSparkStatus.Idle, AiSparkTone.Muted, null, null, 1.0, true, false, false, true, 24.0, tokens, ArcMotionLevel.Off);
        Assert.Equal(tokens.TextMuted, toned.RayColor);
        Color inherit = Color.FromRgb(10, 20, 30);
        toned.Configure(AiSparkStatus.Idle, AiSparkTone.Inherit, null, inherit, 1.0, true, false, false, true, 24.0, tokens, ArcMotionLevel.Off);
        Assert.Equal(inherit, toned.RayColor);
        Color custom = Color.FromRgb(200, 100, 0);
        toned.Configure(AiSparkStatus.Idle, AiSparkTone.Accent, custom, null, 1.0, true, false, false, true, 24.0, tokens, ArcMotionLevel.Off);
        Assert.Equal(custom, toned.RayColor);

        // Reduced motion: still poses, no spin/shake/particles, 200ms blend
        var reduced = new AiSparkMark();
        reduced.SetMounted(true, ArcMotionLevel.Reduced);
        reduced.Configure(AiSparkStatus.Idle, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 48.0, tokens, ArcMotionLevel.Reduced);
        reduced.Configure(AiSparkStatus.Generating, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 48.0, tokens, ArcMotionLevel.Reduced);
        Run(reduced, 1.0);
        Assert.Equal(0.0, reduced.Angle);
        Assert.Equal(0.0, reduced.ParticleOpacity);
        double[] settled = Snapshot(reduced);
        Run(reduced, 0.5);
        Assert.Equal(settled, Snapshot(reduced));
        Assert.False(reduced.NeedsFrames());

        reduced.Configure(AiSparkStatus.Error, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 48.0, tokens, ArcMotionLevel.Reduced);
        reduced.Advance(0.1);
        Assert.Equal(0.0, reduced.ShakeNow);
        Assert.True(reduced.IsBlending);
        reduced.Advance(0.11);
        Assert.False(reduced.IsBlending);
        Assert.Equal(1.0, reduced.ErrorMix, precision: 6);

        // Off motion: instant changes, no loop
        var off = new AiSparkMark();
        off.SetMounted(true, ArcMotionLevel.Off);
        off.Configure(AiSparkStatus.Idle, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 48.0, tokens, ArcMotionLevel.Off);
        off.Configure(AiSparkStatus.Error, AiSparkTone.Accent, null, null, 1.0, true, false, false, true, 48.0, tokens, ArcMotionLevel.Off);
        Assert.False(off.IsBlending);
        Assert.Equal(1.0, off.ErrorMix, precision: 6);
        Assert.Equal(0.74, off.Pose[AiSparkPose.Primary], precision: 9);
        Assert.False(off.NeedsFrames());
    }

    [Fact]
    public void ExtremePerf_ZeroDomRebuildsAcross150Frames_ZeroSimAllocations_AndCleanClockStop()
    {
        // Pill self-play across 150 frames (~3.75s -> crosses Idle -> Thinking transition + label crossfade + shimmer!)
        var (host, spark) = MountSpark(ArcMotionLevel.Full, s =>
        {
            s.Variant = AiSparkVariant.Pill;
            s.Size = 48f; // also exercises orbiting particles when writing
        });

        using (host)
        {
            int buildCountBefore = spark.BuildCount;
            var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
            Assert.Single(surfacesBefore);
            Assert.True(spark.IsLoopActive);

            for (int i = 0; i < 150; i++)
            {
                host.AdvanceClock(25);
            }

            // Self-play advanced into Thinking with ZERO DOM rebuilds!
            Assert.Equal(AiSparkStatus.Thinking, spark.EffectiveStatus);
            Assert.Equal(buildCountBefore, spark.BuildCount);
            var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
            Assert.Single(surfacesAfter);
            Assert.Same(surfacesBefore[0], surfacesAfter[0]);

            // Live data-status attribute updated imperatively without rebuilding
            Assert.Equal("thinking", host.FindBySlot("arc-ai-spark")!.GetAttribute("data-status"));

            // Zero per-frame steady-state simulation allocations in AiSparkMark.Advance
            var mark = spark.Mark;
            for (int i = 0; i < 30; i++)
            {
                mark.Advance(1.0 / 60.0);
            }
            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 120; i++)
            {
                mark.Advance(1.0 / 60.0);
            }
            long allocAfter = GC.GetAllocatedBytesForCurrentThread();
            double bytesPerStep = (allocAfter - allocBefore) / 120.0;
            Assert.True(bytesPerStep < 16.0, $"Expected 0 B/step steady-state simulation allocation, got {bytesPerStep:0.0} B/step.");

            // Unmount cleanly stops clock timer
            host.Root.Unmount();
            Assert.False(spark.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion never starts a timer
        var (offHost, offSpark) = MountSpark(ArcMotionLevel.Off, s =>
        {
            s.Variant = AiSparkVariant.Pill;
            s.Status = AiSparkStatus.Thinking;
        });
        using (offHost)
        {
            Assert.False(offSpark.IsLoopActive);
            Assert.Empty(offHost.Diagnostics);
        }

        // Paused spark never runs a timer
        var (pausedHost, pausedSpark) = MountSpark(ArcMotionLevel.Full, s =>
        {
            s.Variant = AiSparkVariant.Mark;
            s.Status = AiSparkStatus.Thinking;
            s.IsPaused = true;
        });
        using (pausedHost)
        {
            Assert.False(pausedSpark.IsLoopActive);
            Assert.Empty(pausedHost.Diagnostics);
        }
    }

    [Fact]
    public void LightAndDarkOklchThemes_RenderAllVariantsDistinctlyWithoutDiagnostics()
    {
        Bitmap RenderAllVariants(ArcAppearance appearance)
        {
            using var host = new SpecialTestHost(width: 640f, height: 220f, resetTheme: false);
            ArcThemeManager.Apply(ArcThemeState.Default with
            {
                Appearance = appearance,
                MotionLevel = ArcMotionLevel.Full,
            });
            host.Mount(new Div
            {
                Class = "p-6 bg-background flex flex-wrap items-center gap-6",
                Children =
                [
                    new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 48f },
                    new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking },
                    new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Idle, Size = 40f },
                    new AiSpark { Variant = AiSparkVariant.Button, Status = AiSparkStatus.Done, Label = "Ask AI" },
                    new AiSpark { Variant = AiSparkVariant.Inline, Status = AiSparkStatus.Error },
                ],
            });
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
            return host.RenderBitmap(ArcThemeManager.PeekTokens().Background);
        }

        using var lightBmp = RenderAllVariants(ArcAppearance.Light);
        using var darkBmp = RenderAllVariants(ArcAppearance.Dark);

        int lightPainted = SpecialTestHost.CountNonColorPixels(lightBmp, ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }).Background, tolerance: 3);
        int darkPainted = SpecialTestHost.CountNonColorPixels(darkBmp, ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }).Background, tolerance: 3);
        Assert.True(lightPainted > 1500, $"Expected rich light-theme pixels, got {lightPainted}.");
        Assert.True(darkPainted > 1500, $"Expected rich dark-theme pixels, got {darkPainted}.");

        int diffPixels = 0;
        for (int y = 0; y < lightBmp.Height; y += 4)
        {
            var r1 = lightBmp.GetRow(y);
            var r2 = darkBmp.GetRow(y);
            for (int x = 0; x < r1.Length; x += 16)
            {
                if (Math.Abs(r1[x] - r2[x]) > 15 || Math.Abs(r1[x + 1] - r2[x + 1]) > 15 || Math.Abs(r1[x + 2] - r2[x + 2]) > 15)
                {
                    diffPixels++;
                }
            }
        }
        Assert.True(diffPixels > 400, $"Expected Light and Dark renders to differ significantly, diffPixels={diffPixels}.");
    }
}
