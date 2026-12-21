using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance test suite for <see cref="GhostMascot"/> verifying exact <c>TKCode.Arc</c>
/// pose math (400ms velocity-preserving cubic Hermite blend, two-wave cubic Hermite hem, inward spiral swirl,
/// word-by-word writing pen &amp; erase cycle, twin four-point sparkle, softened error wobble, critically damped eye spring,
/// playful tap bounce), compact vs regular layout under 56px, self-play sequence and events, accessibility labels &amp;
/// polite live region, Light &amp; Dark OKLab tones, pointer follow &amp; tap bounce, Full/Reduced/Off motion compliance,
/// zero per-frame DOM rebuilds across 150+ frames, and clean unmount clock stop.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class GhostMascotFidelityTests
{
    private const double Frame = 1.0 / 60.0;

    private sealed partial class GhostStatusHarness : Component
    {
        private State<GhostMascotStatus>? _status;
        public GhostMascotStatus InitialStatus { get; set; } = GhostMascotStatus.Thinking;
        public GhostMascot? Mascot { get; private set; }

        public void SetStatus(GhostMascotStatus next) => (_status ??= new(InitialStatus)).Value = next;

        protected override Node Build()
        {
            _status ??= new(InitialStatus);
            return new GhostMascot
            {
                Status = _status.Value,
                MotionLevelOverride = ArcMotionLevel.Off,
                OnReady = m => Mascot = m,
            };
        }
    }

    [Fact]
    public void GhostMascot_FirstFrame_AndControlledUpdates_RenderRealStatusWithoutBuildWrites()
    {
        using var host = new SpecialTestHost(width: 480f, height: 360f);
        var harness = new GhostStatusHarness { InitialStatus = GhostMascotStatus.Thinking };
        host.Root.Mount(harness);
        host.Root.RunFrame();

        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        Assert.False(host.Root.NeedsFrame);
        var label = host.FindBySlot("arc-ghost-mascot-label");
        Assert.NotNull(label);
        Assert.Equal("Thinking", label!.TextContent);
        Assert.Equal("thinking", host.FindBySlot("arc-ghost-mascot")?.GetAttribute("data-status"));

        harness.SetStatus(GhostMascotStatus.Done);
        host.Root.RunFrame();

        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        Assert.Equal("Done", host.FindBySlot("arc-ghost-mascot-label")?.TextContent);
        Assert.Equal("done", host.FindBySlot("arc-ghost-mascot")?.GetAttribute("data-status"));
    }

    private static void Run(GhostMascot ghost, double seconds)
    {
        for (var t = 0.0; t < seconds - 1e-9; t += Frame)
        {
            ghost.Advance(Frame);
        }
    }

    // Every pose value except the eye spring's stiffness, which switches at once by design.
    private static double[] Snapshot(GhostMascot ghost)
    {
        var arr = ghost.Pose.ToArray();
        return arr.Where((_, i) => i != GhostMascotPose.GazeStiffness).ToArray();
    }

    private static double MaxDifference(double[] a, double[] b)
    {
        var max = 0.0;
        for (var i = 0; i < a.Length; i++)
        {
            max = Math.Max(max, Math.Abs(a[i] - b[i]));
        }
        return max;
    }

    private static (SpecialTestHost Host, GhostMascot Ghost) Open(
        ArcMotionLevel level = ArcMotionLevel.Off,
        Action<GhostMascot>? setup = null,
        bool isDark = false)
    {
        var host = new SpecialTestHost(width: 480f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            MotionLevel = level,
            Appearance = isDark ? ArcAppearance.Dark : ArcAppearance.Light,
        });
        var ghost = new GhostMascot();
        setup?.Invoke(ghost);
        GhostMascot? ready = null;
        ghost.OnReady = g => ready = g;
        host.Mount(new Div
        {
            Class = "p-6 flex items-center justify-center bg-background",
            Children = [ghost],
        });
        Assert.NotNull(ready);
        return (host, ready!);
    }

    [Fact]
    public void Defaults_SelfPlayIdle_96px_Accent()
    {
        var (host, ghost) = Open();
        using (host)
        {
            Assert.Null(ghost.Status);
            Assert.Equal(GhostMascotStatus.Idle, ghost.EffectiveStatus);
            Assert.True(ghost.IsSelfPlaying);
            Assert.Equal(96f, ghost.Size);
            Assert.Equal(GhostMascotTone.Accent, ghost.Tone);
            Assert.True(ghost.ShowGround);
            Assert.False(ghost.Announce);
            Assert.False(ghost.IsPaused);
            Assert.Equal("Assistant", ghost.AssistantName);
            Assert.False(ghost.IsCompact);
            Assert.Same(GhostMascotLayout.Regular, ghost.Layout);

            var root = host.FindBySlot("arc-ghost-mascot");
            Assert.NotNull(root);
            Assert.Equal("idle", root!.GetAttribute("data-status"));
            Assert.Null(root.GetAttribute("data-compact"));

            var canvas = host.FindBySlot("arc-ghost-mascot-canvas");
            Assert.NotNull(canvas);
            Assert.Equal(96f, canvas!.GetBoundingClientRect().Width, precision: 1);
            Assert.Equal(96f, canvas.GetBoundingClientRect().Height, precision: 1);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Size_IsAFixedSquare_AndUnder56UsesTheCompactDrawing()
    {
        var (host, ghost) = Open(setup: g => g.Size = 24f);
        using (host)
        {
            var canvas = host.FindBySlot("arc-ghost-mascot-canvas")!;
            Assert.Equal(24f, canvas.GetBoundingClientRect().Width, precision: 1);
            Assert.Equal(24f, canvas.GetBoundingClientRect().Height, precision: 1);
            Assert.True(ghost.IsCompact);
            Assert.Same(GhostMascotLayout.Compact, ghost.Layout);
            Assert.Equal("true", host.FindBySlot("arc-ghost-mascot")!.GetAttribute("data-compact"));
            Assert.False(GhostMascotLayout.Compact.HasGround);
            Assert.True(GhostMascotLayout.Compact.EyeScale > 1.0);
            Assert.True(GhostMascotLayout.Compact.Stroke > 1.0);

            ghost.Size = 56f;
            Assert.False(ghost.IsCompact);
            Assert.Same(GhostMascotLayout.Regular, ghost.Layout);
            Assert.Null(host.FindBySlot("arc-ghost-mascot")!.GetAttribute("data-compact"));

            ghost.Size = float.NaN;
            Assert.Equal(96f, ghost.Size);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Status_SetsEffectiveStatus_DataAttributes_AndSpokenName()
    {
        var (host, ghost) = Open(setup: g => g.AssistantName = "Atlas");
        using (host)
        {
            var root = host.FindBySlot("arc-ghost-mascot")!;
            var canvas = host.FindBySlot("arc-ghost-mascot-canvas")!;

            ghost.Status = GhostMascotStatus.Thinking;
            Assert.Equal(GhostMascotStatus.Thinking, ghost.EffectiveStatus);
            Assert.False(ghost.IsSelfPlaying);
            Assert.Equal("thinking", root.GetAttribute("data-status"));
            Assert.Equal("Atlas, thinking", ghost.SpokenName);
            Assert.Equal("Atlas, thinking", canvas.GetAttribute("aria-label"));
            Assert.Equal("off", canvas.GetAttribute("aria-live"));

            foreach (var (status, word) in new[]
                     {
                         (GhostMascotStatus.Listening, "listening"),
                         (GhostMascotStatus.Writing, "writing"),
                         (GhostMascotStatus.Done, "done"),
                         (GhostMascotStatus.Error, "error"),
                         (GhostMascotStatus.Sleeping, "sleeping"),
                         (GhostMascotStatus.Idle, "idle"),
                     })
            {
                ghost.Status = status;
                Assert.Equal("Atlas, " + word, ghost.SpokenName);
                Assert.Equal("Atlas, " + word, canvas.GetAttribute("aria-label"));
                Assert.Equal(word, root.GetAttribute("data-status"));
            }

            ghost.Announce = true;
            Assert.Equal("polite", canvas.GetAttribute("aria-live"));
            ghost.AccessibleName = "Your assistant";
            Assert.Equal("Your assistant", ghost.SpokenName);
            Assert.Equal("Your assistant", canvas.GetAttribute("aria-label"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Labels_TranslateTheWordsAndThePattern()
    {
        var labels = new GhostMascotLabels { Thinking = "denkt nach", LabelFormat = "{0} {1}" };
        Assert.Equal("Atlas denkt nach", labels.LabelFor("Atlas", GhostMascotStatus.Thinking));
        Assert.Equal("Atlas, done", new GhostMascotLabels().LabelFor("Atlas", GhostMascotStatus.Done));
        Assert.Equal("Atlas, idle", new GhostMascotLabels { LabelFormat = "{5}" }.LabelFor("Atlas", GhostMascotStatus.Idle));

        var (host, ghost) = Open(setup: g =>
        {
            g.Status = GhostMascotStatus.Thinking;
            g.Labels = labels;
        });
        using (host)
        {
            Assert.Equal("Assistant denkt nach", ghost.SpokenName);
            Assert.Equal("Assistant denkt nach", host.FindBySlot("arc-ghost-mascot-canvas")!.GetAttribute("aria-label"));
        }
    }

    [Fact]
    public void SelfPlay_StepsThroughEveryState_AndRaisesStatusChanged()
    {
        var (host, ghost) = Open();
        using (host)
        {
            var seenEvent = new List<GhostMascotStatus>();
            var seenCallback = new List<GhostMascotStatus>();
            ghost.StatusChanged += (_, e) => seenEvent.Add(e.Status);
            ghost.OnStatusChanged = s => seenCallback.Add(s);

            var total = 0.0;
            for (var i = 0; i < GhostMascotSamples.Count; i++)
            {
                total += GhostMascotSamples.SecondsAt(i);
            }
            Run(ghost, total + 0.05);

            GhostMascotStatus[] expected =
            [
                GhostMascotStatus.Listening,
                GhostMascotStatus.Thinking,
                GhostMascotStatus.Writing,
                GhostMascotStatus.Done,
                GhostMascotStatus.Error,
                GhostMascotStatus.Idle,
            ];
            Assert.Equal(expected, seenEvent);
            Assert.Equal(expected, seenCallback);
            Assert.Equal(GhostMascotStatus.Idle, ghost.EffectiveStatus);

            // Setting an explicit status stops self-play and raises nothing.
            seenEvent.Clear();
            ghost.Status = GhostMascotStatus.Writing;
            Run(ghost, 10.0);
            Assert.Empty(seenEvent);
            Assert.Equal(GhostMascotStatus.Writing, ghost.EffectiveStatus);

            // Clearing Status restarts self-play from Idle.
            ghost.Status = null;
            Assert.Equal(GhostMascotStatus.Idle, ghost.EffectiveStatus);
        }
    }

    [Fact]
    public void NoMotion_SwitchesInPlace_ToTheStillPose()
    {
        var (host, ghost) = Open(ArcMotionLevel.Off, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            Assert.True(ghost.IsStill);
            Assert.False(ghost.IsLoopActive);

            ghost.Status = GhostMascotStatus.Thinking;
            Assert.False(ghost.IsBlending);
            Assert.Equal(1.0, ghost.Pose[GhostMascotPose.Swirl]);
            Assert.Equal(0.68, ghost.Pose[GhostMascotPose.Opacity]);
            Assert.Equal((0.0, 0.5), ghost.SwirlNow);
            Assert.Equal(0.5, ghost.WritingNow.Written, precision: 9);
            Assert.Equal(0.0, ghost.WritingNow.PenLift, precision: 9);
            Assert.Equal(1.0, ghost.SparkleGrowNow);
            Assert.Equal(0.0, ghost.FloatOffset);
            Assert.Equal(-1.0, ghost.Gaze.Y);

            ghost.Status = GhostMascotStatus.Error;
            Assert.Equal(0.0, ghost.WobbleNow);
            Assert.Equal(1.0, ghost.Pose[GhostMascotPose.Droop]);
            Assert.False(ghost.IsLoopActive);
        }
    }

    [Fact]
    public void ReducedMotion_LoopsOnlyToSelfPlay_AndRepaintsTheStillPose()
    {
        var (host, ghost) = Open(ArcMotionLevel.Reduced, g => g.Status = GhostMascotStatus.Thinking);
        using (host)
        {
            Assert.True(ghost.IsStill);
            Assert.False(ghost.NeedsFrames());
            Assert.False(ghost.IsLoopActive);

            ghost.Status = GhostMascotStatus.Done;
            Assert.False(ghost.IsBlending);
            Assert.Equal(1.0, ghost.Pose[GhostMascotPose.Sparkle]);

            ghost.Status = null;
            Assert.True(ghost.NeedsFrames());
            Assert.True(ghost.IsLoopActive);
            var phase = ghost.FloatPhase;
            Run(ghost, 3.1);
            Assert.Equal(GhostMascotStatus.Listening, ghost.EffectiveStatus);
            Assert.Equal(phase, ghost.FloatPhase);
            Assert.False(ghost.IsBlending);
        }
    }

    [Fact]
    public void FullMotion_StatusChangeBlendsFromTheFrameOnScreen_Over400ms()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            Assert.False(ghost.IsStill);
            Assert.True(ghost.NeedsFrames());
            Assert.True(ghost.IsLoopActive);

            Run(ghost, 0.5);
            var before = Snapshot(ghost);
            ghost.Status = GhostMascotStatus.Thinking;
            Assert.True(ghost.IsBlending);

            // No jump: one frame later the pose is still next to where it was.
            ghost.Advance(Frame);
            Assert.True(MaxDifference(before, Snapshot(ghost)) < 0.6);

            Run(ghost, 0.2 - Frame);
            var mid = ghost.Pose[GhostMascotPose.Opacity];
            Assert.InRange(mid, 0.6801, 0.9999);

            Run(ghost, 0.21);
            Assert.False(ghost.IsBlending);
            Assert.Equal(0.68, ghost.Pose[GhostMascotPose.Opacity], precision: 9);
            Assert.Equal(1.0, ghost.Pose[GhostMascotPose.Swirl], precision: 9);
        }
    }

    [Fact]
    public void FullMotion_InterruptedBlend_KeepsValueAndVelocity()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            Run(ghost, 0.3);
            ghost.Status = GhostMascotStatus.Done;
            Run(ghost, 0.15);
            var a = ghost.Pose[GhostMascotPose.Lift];
            ghost.Advance(Frame);
            var b = ghost.Pose[GhostMascotPose.Lift];
            var slope = b - a;
            Assert.True(slope < 0);

            // Interrupt mid-blend: next frame continues in the same direction at about the same speed.
            ghost.Status = GhostMascotStatus.Error;
            ghost.Advance(Frame);
            var c = ghost.Pose[GhostMascotPose.Lift];
            Assert.True(c - b < 0);
            Assert.True(Math.Abs((c - b) - slope) < Math.Abs(slope) * 0.5);

            Run(ghost, 0.5);
            Assert.Equal(4.0, ghost.Pose[GhostMascotPose.Lift], precision: 9);
        }
    }

    [Fact]
    public void FullMotion_PhasesOnlyGrow_AndRatesBlendWithoutJumps()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            Run(ghost, 0.5);
            ghost.Status = GhostMascotStatus.Writing;
            var lastFloat = ghost.FloatPhase;
            var lastWrite = ghost.WritePhase;
            var lastRate = ghost.Pose[GhostMascotPose.FloatRate];
            for (var i = 0; i < 60; i++)
            {
                ghost.Advance(Frame);
                Assert.True(ghost.FloatPhase > lastFloat);
                Assert.True(ghost.WritePhase > lastWrite);
                Assert.True(Math.Abs(ghost.Pose[GhostMascotPose.FloatRate] - lastRate) < 0.02);
                lastFloat = ghost.FloatPhase;
                lastWrite = ghost.WritePhase;
                lastRate = ghost.Pose[GhostMascotPose.FloatRate];
            }
        }
    }

    [Fact]
    public void FullMotion_HemRipplesInPlace_AndReusesBodyPathWhenStill()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            var geometry = ghost.BodyGeometry;
            var before = ghost.HemEnd(2);
            // A ghost that has not moved keeps its cached path instance.
            Assert.Same(geometry, ghost.BodyGeometry);

            Run(ghost, 0.4);
            Assert.NotEqual(before, ghost.HemEnd(2));
            Assert.NotSame(geometry, ghost.BodyGeometry);

            // The hem runs from right to left in equal steps near the hem line.
            for (var i = 0; i < 9; i++)
            {
                Assert.True(ghost.HemEnd(i + 1).X < ghost.HemEnd(i).X);
                Assert.InRange(ghost.HemEnd(i).Y, 70f, 86f);
            }
        }
    }

    [Fact]
    public void FullMotion_Gaze_FollowsThePenWhileWriting_AndDriftsUpWhileThinking()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Writing);
        using (host)
        {
            Run(ghost, 1.0);
            Assert.True(ghost.Gaze.X > 0.2);
            Assert.True(ghost.Gaze.Y > 0.2);

            ghost.Status = GhostMascotStatus.Thinking;
            Run(ghost, 0.2);
            // A slow drift: still well short of the top after 200ms.
            Assert.True(ghost.Gaze.Y > -0.6);
            Run(ghost, 2.0);
            Assert.True(ghost.Gaze.Y < -0.8);
        }
    }

    [Fact]
    public void FullMotion_DoneGrowsTheSparkle_AndErrorWobblesOnce()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Writing);
        using (host)
        {
            Run(ghost, 0.2);
            ghost.Status = GhostMascotStatus.Done;
            Assert.Equal(0.0, ghost.SparkleGrowNow, precision: 9);
            Run(ghost, 0.16);
            Assert.True(ghost.SparkleGrowNow > 0.6);
            Run(ghost, 0.2);
            Assert.Equal(1.0, ghost.SparkleGrowNow);

            ghost.Status = GhostMascotStatus.Error;
            Assert.Equal(0.0, ghost.WobbleNow);
            var peak = 0.0;
            for (var t = 0.0; t < 1.3; t += Frame)
            {
                ghost.Advance(Frame);
                peak = Math.Max(peak, Math.Abs(ghost.WobbleNow));
            }
            Assert.True(peak > 2.0);
            Assert.Equal(0.0, ghost.WobbleNow);
        }
    }

    [Fact]
    public void Paused_StopsTheLoop_AndResumeKeepsTheFrame()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            Assert.True(ghost.IsLoopActive);
            ghost.IsPaused = true;
            Assert.False(ghost.IsLoopActive);

            var clock = ghost.Clock;
            host.AdvanceClock(240);
            Assert.Equal(clock, ghost.Clock);

            ghost.IsPaused = false;
            Assert.True(ghost.IsLoopActive);
            host.AdvanceClock(100);
            Assert.True(ghost.Clock > clock);
        }
    }

    [Fact]
    public void Tones_PickThemeInks_AndCustomColorsOverrideWithOklabMix()
    {
        var (host, ghost) = Open(ArcMotionLevel.Off, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            var tokens = ArcThemeManager.PeekTokens();

            // Default Accent tone
            Assert.Equal(tokens.Accent, ghost.ResolvedBodyColor);
            Assert.Equal(tokens.AccentForeground, ghost.ResolvedEyeColor);
            Assert.Equal(tokens.Accent, ghost.ResolvedMarkColor);
            Assert.False(ghost.HasHairline);

            // Official Sheet tone
            ghost.Tone = GhostMascotTone.Sheet;
            Assert.Equal(tokens.SurfaceRaised, ghost.ResolvedBodyColor);
            Assert.Equal(tokens.Foreground, ghost.ResolvedEyeColor);
            Assert.Equal(tokens.Accent, ghost.ResolvedMarkColor);
            Assert.True(ghost.HasHairline);

            // Official Ink tone
            ghost.Tone = GhostMascotTone.Ink;
            Assert.Equal(tokens.Foreground, ghost.ResolvedBodyColor);
            Assert.Equal(tokens.Background, ghost.ResolvedEyeColor);
            Assert.Equal(tokens.Foreground, ghost.ResolvedMarkColor);
            Assert.False(ghost.HasHairline);

            // Legacy Muted tone
            ghost.Tone = GhostMascotTone.Muted;
            Assert.Equal(tokens.SurfaceMuted, ghost.ResolvedBodyColor);
            Assert.Equal(tokens.Foreground, ghost.ResolvedEyeColor);
            Assert.True(ghost.HasHairline);

            // Custom SheetColor -> OKLab dark-mixed eyes, no hairline
            var violet = Color.FromRgb(0x77, 0x47, 0xFF);
            ghost.SheetColor = violet;
            Assert.Equal(violet, ghost.ResolvedBodyColor);
            Assert.False(ghost.HasHairline);
            Assert.True(Oklch.FromColor(ghost.ResolvedEyeColor).L < Oklch.FromColor(violet).L);

            // Custom EyeColor and MarkColor
            ghost.EyeColor = Color.White;
            Assert.Equal(Color.White, ghost.ResolvedEyeColor);
            var orange = Color.FromRgb(0xFF, 0x88, 0x00);
            ghost.MarkColor = orange;
            Assert.Equal(orange, ghost.ResolvedMarkColor);

            // Dark mode tokens adjust ground & shade opacity (0.32 dark vs 0.14 light)
            double lightGroundAlpha = ghost.ResolvedGroundColor.A;
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Off });
            host.Frame();
            double darkGroundAlpha = ghost.ResolvedGroundColor.A;
            Assert.True(darkGroundAlpha > lightGroundAlpha + 0.1);
        }
    }

    [Fact]
    public void PointerFollow_AndTapBounce_RespondSmoothlyAndSettle()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Status = GhostMascotStatus.Idle);
        using (host)
        {
            var canvas = host.FindBySlot("arc-ghost-mascot-canvas")!;
            var rect = canvas.GetBoundingClientRect();

            // Move pointer to top-right corner of the mascot -> eyes spring toward (+X, -Y)
            host.MoveTo(new Point(rect.Right - 4f, rect.Top + 4f));
            Run(ghost, 0.35);
            Assert.True(ghost.Gaze.X > 0.35, $"Expected rightward gaze, got {ghost.Gaze.X:0.000}");
            Assert.True(ghost.Gaze.Y < -0.35, $"Expected upward gaze, got {ghost.Gaze.Y:0.000}");

            // Trigger tap bounce via click -> upward hop and squash/stretch that settles cleanly
            host.PointerDown(rect.Center);
            double minHop = 0.0;
            double maxStretch = 0.0;
            for (var t = 0.0; t < GhostMascotPose.BounceDuration + 0.1; t += Frame)
            {
                ghost.Advance(Frame);
                var (hop, sx, sy) = ghost.BounceNow;
                minHop = Math.Min(minHop, hop);
                maxStretch = Math.Max(maxStretch, Math.Abs(sy - sx));
            }
            Assert.True(minHop < -1.5, $"Expected visible upward hop, got {minHop:0.00}");
            Assert.True(maxStretch > 0.04, $"Expected squash-and-stretch deformation, got {maxStretch:0.000}");
            Assert.Equal((0.0, 1.0, 1.0), ghost.BounceNow);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void AllStatuses_LightAndDarkThemes_SoftwareRasterizeCleanlyWithZeroDiagnostics()
    {
        foreach (bool isDark in new[] { false, true })
        {
            var clear = isDark ? Color.FromRgb(0x11, 0x11, 0x13) : Color.White;
            var (host, ghost) = Open(ArcMotionLevel.Full, g => g.Size = 96f, isDark: isDark);
            using (host)
            {
                foreach (GhostMascotStatus status in Enum.GetValues<GhostMascotStatus>())
                {
                    ghost.Status = status;
                    Run(ghost, 0.45);
                    using var bmp = host.RenderBitmap(clear);
                    int pixels = SpecialTestHost.CountNonColorPixels(bmp, clear);
                    Assert.True(pixels > 150, $"Expected visible rasterized pixels for {status} (dark={isDark}), got {pixels}.");
                }

                // Compact 24px mode rasterizes cleanly too
                ghost.Size = 24f;
                ghost.Status = GhostMascotStatus.Done;
                Run(ghost, 0.2);
                using var compactBmp = host.RenderBitmap(clear);
                Assert.True(SpecialTestHost.CountNonColorPixels(compactBmp, clear) > 40);
                Assert.Empty(host.Diagnostics);
            }
        }
    }

    [Fact]
    public void ExtremePerformance_ZeroDomRebuildsAcross150Frames_AndCleanUnmountClockStop()
    {
        var (host, ghost) = Open(ArcMotionLevel.Full); // Self-play enabled (Status == null)
        using (host)
        {
            int buildCountBefore = ghost.BuildCount;
            var surfaceBefore = host.FindBySlot("arc-ghost-mascot-canvas") as DrawingSurfaceElement;
            Assert.NotNull(surfaceBefore);
            Assert.True(ghost.IsLoopActive);

            // Advance 150 frames (~3.75 seconds -> includes float, hem waves, glances, blinks, AND self-play Idle->Listening!)
            for (int i = 0; i < 150; i++)
            {
                host.AdvanceClock(25);
            }

            // Verify self-play actually transitioned AND label updated while BuildCount stayed strictly constant!
            Assert.Equal(GhostMascotStatus.Listening, ghost.EffectiveStatus);
            var labelEl = host.FindBySlot("arc-ghost-mascot-label");
            Assert.NotNull(labelEl);
            Assert.Equal("Listening", labelEl!.TextContent);

            // ZERO per-frame DOM rebuilds!
            Assert.Equal(buildCountBefore, ghost.BuildCount);
            var surfaceAfter = host.FindBySlot("arc-ghost-mascot-canvas") as DrawingSurfaceElement;
            Assert.Same(surfaceBefore, surfaceAfter);

            // Off motion immediately stops the UIClock timer
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            host.Frame();
            Assert.False(ghost.IsLoopActive);

            // Re-enable Full motion, then unmount and verify clean timer cleanup
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
            host.Frame();
            Assert.True(ghost.IsLoopActive);

            host.Mount(new Div());
            Assert.False(ghost.IsLoopActive);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void PureMath_Blend_Spring_Swirl_Writing_Hem_Sparkle_Wobble_TapBounce_Poses()
    {
        // Blend
        Assert.Equal(0.5, GhostMascotPose.Blend(0, 0, 1, 0.5).X, precision: 9);
        Assert.Equal(0.0, GhostMascotPose.Blend(0, 0, 1, 0).V, precision: 9);
        Assert.Equal((1.0, 0.0), GhostMascotPose.Blend(0, 0, 1, 1));
        Assert.InRange(Math.Abs(GhostMascotPose.Blend(0, 0, 1, 0.999).V), 0.0, 0.05);
        Assert.Equal((2.0, 3.0), GhostMascotPose.Blend(2, 3, 5, 0));
        var (bx, _) = GhostMascotPose.Blend(0, 3, 0, 0.001);
        Assert.InRange(bx / (0.001 * GhostMascotPose.BlendDuration), 2.95, 3.05);

        // Critically damped spring
        double x = 0, v = 0;
        for (var i = 0; i < 300; i++)
        {
            (x, v) = GhostMascotPose.Spring(x, v, 1, 30, Frame);
            Assert.True(x <= 1.0 + 1e-9);
        }
        Assert.Equal(1.0, x, precision: 6);
        (x, _) = GhostMascotPose.Spring(0, 0, 1, 40, 0.1);
        Assert.InRange(x, 0.0, 1.0);

        // Swirl window and spiral endpoints
        var (tail0, head0) = GhostMascotPose.SwirlWindow(0);
        Assert.Equal(0.0, head0 - tail0);
        var (tail1, head1) = GhostMascotPose.SwirlWindow(0.9999);
        Assert.True(head1 - tail1 < 0.001);
        var (tailMid, headMid) = GhostMascotPose.SwirlWindow(0.5);
        Assert.True(headMid - tailMid > 0.5);
        var outer = GhostMascot.SwirlPoint(Point.Zero, 10, 0);
        var inner = GhostMascot.SwirlPoint(Point.Zero, 10, 1);
        Assert.Equal(10.0, Math.Sqrt(outer.X * outer.X + outer.Y * outer.Y), precision: 4);
        Assert.Equal(2.0, Math.Sqrt(inner.X * inner.X + inner.Y * inner.Y), precision: 4);

        // Writing cycle
        Assert.Equal(0.0, GhostMascotPose.Writing(0).Written);
        Assert.True(GhostMascotPose.Writing(0.9999).Written < 0.001);
        var inWord = GhostMascotPose.Writing(0.1 * GhostMascotPose.WriteShare);
        Assert.Equal(0.0, inWord.PenLift);
        Assert.Equal(0.1, inWord.Pen, precision: 9);
        var inGap = GhostMascotPose.Writing(0.3 * GhostMascotPose.WriteShare);
        Assert.True(inGap.PenLift > 1.0);
        var erasing = GhostMascotPose.Writing(GhostMascotPose.WriteShare + (1 - GhostMascotPose.WriteShare) / 2);
        Assert.Equal(0.5, erasing.Written, precision: 9);
        Assert.True(erasing.PenLift > 1.0);

        // Hem analytic slope matches finite difference
        const double h = 1e-5;
        foreach (var hx in new[] { 24.0, 37.5, 50.0, 71.0 })
        {
            var (y1, slope) = GhostMascotPose.Hem(hx, 78, 1, 0.37);
            var (y2, _) = GhostMascotPose.Hem(hx + h, 78, 1, 0.37);
            Assert.Equal(slope, (y2 - y1) / h, precision: 3);
            Assert.True(Math.Abs(y1 - 78) <= 3.5 + 1e-9);
        }
        Assert.Equal((78.0, 0.0), GhostMascotPose.Hem(40, 78, 0, 0.2));

        // Sparkle, Wobble, Blink, TapBounce
        Assert.Equal(0.0, GhostMascotPose.SparkleGrow(0));
        Assert.Equal(1.0, GhostMascotPose.SparkleGrow(GhostMascotPose.SparkleGrowDuration));
        Assert.True(GhostMascotPose.SparkleGrow(GhostMascotPose.SparkleGrowDuration / 2) > 0.5);
        Assert.True(Math.Abs(GhostMascotPose.Wobble(0.005)) < 0.3);
        Assert.True(Math.Abs(GhostMascotPose.Wobble(0.11)) > 2.0);
        Assert.Equal(0.0, GhostMascotPose.Wobble(GhostMascotPose.WobbleDuration));
        Assert.Equal(1.0, GhostMascotPose.BlinkClosure(GhostMascotPose.BlinkDuration / 2), precision: 9);
        Assert.Equal(0.0, GhostMascotPose.BlinkClosure(GhostMascotPose.BlinkDuration));
        Assert.Equal((0.0, 1.0, 1.0), GhostMascotPose.TapBounce(0));
        Assert.True(GhostMascotPose.TapBounce(0.12).HopY < -1.0);
        Assert.Equal((0.0, 1.0, 1.0), GhostMascotPose.TapBounce(GhostMascotPose.BounceDuration));

        // Pose vectors
        Span<double> pose = stackalloc double[GhostMascotPose.Count];
        GhostMascotPose.Write(GhostMascotStatus.Thinking, pose);
        Assert.Equal(1.0, pose[GhostMascotPose.Swirl]);
        Assert.True(pose[GhostMascotPose.Opacity] < 1.0);
        Assert.True(pose[GhostMascotPose.Lift] < 0.0);

        GhostMascotPose.Write(GhostMascotStatus.Writing, pose);
        Assert.Equal(1.0, pose[GhostMascotPose.Pen]);
        Assert.Equal(0.0, pose[GhostMascotPose.Swirl]);

        GhostMascotPose.Write(GhostMascotStatus.Done, pose);
        Assert.Equal(1.0, pose[GhostMascotPose.Sparkle]);
        Assert.Equal(1.0, pose[GhostMascotPose.Happy]);

        GhostMascotPose.Write(GhostMascotStatus.Listening, pose);
        Assert.True(pose[GhostMascotPose.Scale] > 1.0);
        Assert.True(pose[GhostMascotPose.EyeSize] > 1.0);

        GhostMascotPose.Write(GhostMascotStatus.Error, pose);
        Assert.Equal(1.0, pose[GhostMascotPose.Droop]);
        Assert.True(pose[GhostMascotPose.Lift] > 0.0);

        GhostMascotPose.Write(GhostMascotStatus.Sleeping, pose);
        Assert.Equal(1.0, pose[GhostMascotPose.Sleep]);
        Assert.True(pose[GhostMascotPose.EyeOpen] < 0.2);

        GhostMascotPose.Write(GhostMascotStatus.Idle, pose);
        Assert.Equal(1.0, pose[GhostMascotPose.Blink]);
        Assert.Equal(1.0, pose[GhostMascotPose.Glance]);
    }
}
