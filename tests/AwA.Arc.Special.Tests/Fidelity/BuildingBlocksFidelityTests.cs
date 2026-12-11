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
/// 1:1 Fidelity and extreme performance tests for <see cref="BuildingBlocks"/>, <see cref="BuildingBlocksSchedule"/>,
/// <see cref="BuildingBlocksStage"/>, <see cref="BuildingBlocksMark"/>, <see cref="BuildingBlocksTween"/>, and
/// <see cref="BuildingBlocksLabels"/> against official <c>TKCode.Arc.Special.Ai</c>:
/// schedule math, status transitions, fast-forward on Done, sizing &amp; narrow-width clamping, Replay, custom labels,
/// Tone/Tint OKLCH contrast, critically damped 520 ms fly-in with 40 ms stagger and zero overshoot, Full/Reduced/Off
/// motion compliance, Light &amp; Dark software rendering, 0 per-frame DOM rebuilds across 180+ frames, 0 steady-state
/// paint allocations, and clean <c>OnUnmount()</c> / <c>Off</c> / <c>IsPaused</c> timer teardown.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class BuildingBlocksFidelityTests
{
    private static (SpecialTestHost Host, BuildingBlocks Blocks) MountBlocks(
        ArcMotionLevel level = ArcMotionLevel.Off,
        float hostWidth = 800f,
        float hostHeight = 600f,
        Action<BuildingBlocks>? setup = null)
    {
        var host = new SpecialTestHost(width: hostWidth, height: hostHeight);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
        BuildingBlocks? mounted = null;
        var blocks = new BuildingBlocks
        {
            OnReady = b => mounted = b,
        };
        setup?.Invoke(blocks);
        host.Mount(new Div
        {
            Class = "w-full p-6 flex items-start justify-center bg-background",
            Children = [blocks],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    // ---- Schedule 1:1 parity ----

    [Fact]
    public void Schedule_SplitsDurationEvenlyOverThreePhases_AndHandlesHoldFadeAndClearing()
    {
        const double d = 4.8;
        Assert.Equal(BuildingBlocksStep.Layout, BuildingBlocksSchedule.StepAt(0, d, BuildingBlocksMode.Sample, true));
        Assert.Equal(BuildingBlocksStep.Layout, BuildingBlocksSchedule.StepAt(1.59, d, BuildingBlocksMode.Sample, true));
        Assert.Equal(BuildingBlocksStep.Components, BuildingBlocksSchedule.StepAt(1.61, d, BuildingBlocksMode.Sample, true));
        Assert.Equal(BuildingBlocksStep.Styling, BuildingBlocksSchedule.StepAt(3.21, d, BuildingBlocksMode.Sample, true));
        Assert.Equal(BuildingBlocksStep.Ready, BuildingBlocksSchedule.StepAt(4.8, d, BuildingBlocksMode.Sample, true));
        Assert.Equal(BuildingBlocksStep.Clearing, BuildingBlocksSchedule.StepAt(4.8 + BuildingBlocksSchedule.Hold, d, BuildingBlocksMode.Sample, true));
        Assert.Equal(BuildingBlocksStep.Ready, BuildingBlocksSchedule.StepAt(100, d, BuildingBlocksMode.Sample, false));
        Assert.Equal(BuildingBlocksStep.Clearing, BuildingBlocksSchedule.StepAt(-0.1, d, BuildingBlocksMode.Sample, true));
    }

    [Fact]
    public void Schedule_AppBuildsReassembleWhileLooping_AndHoldOnStylingOtherwise()
    {
        Assert.Equal(BuildingBlocksStep.Clearing, BuildingBlocksSchedule.StepAt(4.9, 4.8, BuildingBlocksMode.Building, true));
        Assert.Equal(BuildingBlocksStep.Styling, BuildingBlocksSchedule.StepAt(60, 4.8, BuildingBlocksMode.Building, false));
        Assert.Equal(BuildingBlocksStep.Empty, BuildingBlocksSchedule.StepAt(1, 4.8, BuildingBlocksMode.Idle, true));
        Assert.Equal(BuildingBlocksStep.Ready, BuildingBlocksSchedule.StepAt(1, 4.8, BuildingBlocksMode.Done, true));
    }

    [Fact]
    public void Schedule_DurationFloorIs24Seconds_AndNaNFallsBackToDefault()
    {
        var schedule = new BuildingBlocksSchedule { Duration = 1.0 };
        Assert.Equal(BuildingBlocksSchedule.MinimumDuration, schedule.Duration);
        schedule.Duration = double.NaN;
        Assert.Equal(BuildingBlocksSchedule.DefaultDuration, schedule.Duration);
    }

    [Fact]
    public void Schedule_SampleHoldsReady_FadesOutKeepingPhase_AndStartsNextCycle()
    {
        var schedule = new BuildingBlocksSchedule { Loops = true, Duration = 3.0 };
        schedule.SetMode(BuildingBlocksMode.Sample, blocksShown: false);
        int cycle = schedule.Cycle;
        Assert.Equal(BuildingBlocksStep.Layout, schedule.Step);

        schedule.Advance(3.05);
        Assert.Equal(BuildingBlocksStep.Ready, schedule.Step);
        Assert.Equal(BuildingBlocksPhase.Ready, schedule.Phase);

        schedule.Advance(BuildingBlocksSchedule.Hold);
        Assert.Equal(BuildingBlocksStep.Clearing, schedule.Step);
        // Clearing keeps the phase it had.
        Assert.Equal(BuildingBlocksPhase.Ready, schedule.Phase);

        schedule.Advance(BuildingBlocksSchedule.Fade);
        Assert.Equal(BuildingBlocksStep.Layout, schedule.Step);
        Assert.Equal(cycle + 1, schedule.Cycle);
    }

    [Fact]
    public void Schedule_NonLoopingBuildStopsAtEnd_AndRestartOverVisibleBlocksClearsFirst()
    {
        var nonLoop = new BuildingBlocksSchedule { Loops = false, Duration = 3.0 };
        nonLoop.SetMode(BuildingBlocksMode.Building, blocksShown: false);
        Assert.True(nonLoop.IsRunning);
        nonLoop.Advance(10.0);
        Assert.Equal(BuildingBlocksStep.Styling, nonLoop.Step);
        Assert.False(nonLoop.IsRunning);
        Assert.Equal(3.0, nonLoop.Time, precision: 6);

        var restart = new BuildingBlocksSchedule();
        restart.SetMode(BuildingBlocksMode.Building, blocksShown: true);
        Assert.Equal(BuildingBlocksStep.Clearing, restart.Step);
        restart.Advance(BuildingBlocksSchedule.Fade + 0.01);
        Assert.Equal(BuildingBlocksStep.Layout, restart.Step);
    }

    // ---- Control behavior 1:1 parity ----

    [Fact]
    public void WithNoStatus_PlaysSimulatedBuildThroughAllPhases_WithAccessibleDescription()
    {
        var (host, blocks) = MountBlocks(ArcMotionLevel.Off);
        using (host)
        {
            Assert.Equal(BuildingBlocksPhase.Layout, blocks.Phase);
            Assert.Equal("Laying out", blocks.DisplayedLabel);
            Assert.Equal("Simulated build, nothing was generated", host.FindBySlot("arc-building-blocks")!.GetAttribute("aria-description"));

            blocks.Advance(1.7);
            Assert.Equal(BuildingBlocksPhase.Components, blocks.Phase);
            Assert.Equal("Adding components", blocks.DisplayedLabel);

            blocks.Advance(1.6);
            Assert.Equal(BuildingBlocksPhase.Styling, blocks.Phase);
            Assert.Equal("Styling", blocks.DisplayedLabel);

            blocks.Advance(1.6);
            Assert.Equal(BuildingBlocksPhase.Ready, blocks.Phase);
            Assert.Equal("Ready", blocks.DisplayedLabel);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void PhaseChanged_AndOnPhaseChanged_ReportEveryTransitionWithOldPhase()
    {
        using var host = new SpecialTestHost(width: 800f, height: 600f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        var seen = new List<(BuildingBlocksPhase Old, BuildingBlocksPhase New)>();
        var callbacks = new List<BuildingBlocksPhase>();
        BuildingBlocks? mounted = null;

        var node = new BuildingBlocks
        {
            Key = "bb-events",
            OnReady = b => mounted = b,
            OnPhaseChanged = p => callbacks.Add(p),
        };
        node.PhaseChanged += (_, e) => seen.Add((e.OldPhase, e.Phase));

        host.Mount(node);
        Assert.NotNull(mounted);

        mounted!.Advance(5.0);
        Assert.Equal(
        [
            (BuildingBlocksPhase.Idle, BuildingBlocksPhase.Layout),
            (BuildingBlocksPhase.Layout, BuildingBlocksPhase.Ready),
        ], seen);
        Assert.Equal([BuildingBlocksPhase.Layout, BuildingBlocksPhase.Ready], callbacks);

        // Switch status to Building via re-render on same component instance (same Key)
        var node2 = new BuildingBlocks
        {
            Key = "bb-events",
            Status = BuildingBlocksStatus.Building,
            OnPhaseChanged = p => callbacks.Add(p),
        };
        node2.PhaseChanged += (_, e) => seen.Add((e.OldPhase, e.Phase));
        host.Mount(node2);

        mounted.Advance(BuildingBlocksSchedule.Fade + 0.01);
        mounted.Advance(1.7);
        Assert.Equal((BuildingBlocksPhase.Ready, BuildingBlocksPhase.Layout), seen[^2]);
        Assert.Equal((BuildingBlocksPhase.Layout, BuildingBlocksPhase.Components), seen[^1]);
    }

    [Fact]
    public void Idle_ClearsFrameToSlots_AndDoneMidBuildFastForwardsToReady()
    {
        // Idle opens empty
        {
            var (host, blocks) = MountBlocks(ArcMotionLevel.Off, setup: b => b.Status = BuildingBlocksStatus.Idle);
            using (host)
            {
                Assert.Equal(BuildingBlocksPhase.Idle, blocks.Phase);
                Assert.Equal("Waiting for a prompt", blocks.DisplayedLabel);
                Assert.False(blocks.Stage.HasVisibleBlocks);
                Assert.Equal(BuildingBlocksPhase.Idle, blocks.Mark.Phase);
                Assert.Null(host.FindBySlot("arc-building-blocks")!.GetAttribute("aria-description"));
            }
        }

        // Done mid-build fast-forwards all 6 blocks & knob to Ready
        {
            using var host = new SpecialTestHost(width: 800f, height: 600f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            BuildingBlocks? blocks = null;
            host.Mount(new BuildingBlocks
            {
                Key = "bb-ff",
                Status = BuildingBlocksStatus.Building,
                OnReady = b => blocks = b,
            });
            Assert.NotNull(blocks);
            blocks!.Advance(0.5);
            Assert.Equal(BuildingBlocksPhase.Layout, blocks.Phase);
            Assert.Equal(0.0, blocks.Stage.ContentOf(0));

            host.Mount(new BuildingBlocks
            {
                Key = "bb-ff",
                Status = BuildingBlocksStatus.Done,
            });
            Assert.Equal(BuildingBlocksPhase.Ready, blocks.Phase);
            for (int i = 0; i < BuildingBlocksStage.BlockCount; i++)
            {
                Assert.Equal(1.0, blocks.Stage.ShownOf(i));
                Assert.Equal(1.0, blocks.Stage.ContentOf(i));
                Assert.Equal(1.0, blocks.Stage.StyledOf(i));
            }
            Assert.Equal(1.0, blocks.Stage.KnobOf());
            Assert.Equal(BuildingBlocksPhase.Ready, blocks.Mark.Phase);
        }
    }

    [Fact]
    public void BuildingWithoutFullMotion_HoldsOnStyling_AndReSettingBuildingDoesNotRestart()
    {
        using var host = new SpecialTestHost(width: 800f, height: 600f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        BuildingBlocks? blocks = null;
        host.Mount(new BuildingBlocks
        {
            Key = "bb-hold",
            Status = BuildingBlocksStatus.Building,
            OnReady = b => blocks = b,
        });
        Assert.NotNull(blocks);
        Assert.False(blocks!.Schedule.Loops);
        blocks.Advance(2.0);
        double t = blocks.Schedule.Time;

        // Re-mounting with same Status = Building must NOT restart
        host.Mount(new BuildingBlocks
        {
            Key = "bb-hold",
            Status = BuildingBlocksStatus.Building,
        });
        Assert.Equal(t, blocks.Schedule.Time, precision: 6);

        blocks.Advance(30.0);
        Assert.Equal(BuildingBlocksPhase.Styling, blocks.Phase);
        Assert.False(blocks.Schedule.IsRunning);
    }

    [Fact]
    public void Duration_AndDurationSeconds_PaceTheThreePhases()
    {
        var (host, blocks) = MountBlocks(
            ArcMotionLevel.Off,
            setup: b =>
            {
                b.Status = BuildingBlocksStatus.Building;
                b.Duration = TimeSpan.FromSeconds(9);
            });
        using (host)
        {
            blocks.Advance(2.9);
            Assert.Equal(BuildingBlocksPhase.Layout, blocks.Phase);
            blocks.Advance(0.2);
            Assert.Equal(BuildingBlocksPhase.Components, blocks.Phase);
        }
    }

    [Fact]
    public void FrameSizing_ClampsToContainer_SetsNarrow_AndNeverFollowsLabelWidth()
    {
        using var host = new SpecialTestHost(width: 800f, height: 600f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        BuildingBlocks? blocks = null;

        // Medium: 400 x 280
        host.Mount(new Div
        {
            Class = "flex items-start justify-start",
            Children = [new BuildingBlocks { Key = "bb-size", OnReady = b => blocks = b }],
        });
        Assert.NotNull(blocks);
        var stageEl = (DrawingSurfaceElement)host.FindBySlot("arc-building-blocks-stage")!;
        Assert.Equal(400f, stageEl.LastMeasuredSize.Width, precision: 1);
        Assert.Equal(280f, stageEl.LastMeasuredSize.Height, precision: 1);
        Assert.False(blocks!.IsNarrow);

        // Large: 560 x 392
        host.Mount(new Div
        {
            Class = "flex items-start justify-start",
            Children = [new BuildingBlocks { Key = "bb-size", Size = BuildingBlocksSize.Large }],
        });
        Assert.Equal(560f, stageEl.LastMeasuredSize.Width, precision: 1);
        Assert.Equal(392f, stageEl.LastMeasuredSize.Height, precision: 1);

        // Small: 280 x 196 + narrow
        host.Mount(new Div
        {
            Class = "flex items-start justify-start",
            Children = [new BuildingBlocks { Key = "bb-size", Size = BuildingBlocksSize.Small }],
        });
        Assert.Equal(280f, stageEl.LastMeasuredSize.Width, precision: 1);
        Assert.True(blocks.IsNarrow);
        Assert.Equal("true", host.FindBySlot("arc-building-blocks")!.GetAttribute("data-narrow"));

        // Explicit StageWidth: 480
        host.Mount(new Div
        {
            Class = "flex items-start justify-start",
            Children = [new BuildingBlocks { Key = "bb-size", StageWidth = 480f }],
        });
        Assert.Equal(480f, stageEl.LastMeasuredSize.Width, precision: 1);
        Assert.False(blocks.IsNarrow);

        // Narrow 300px container clamps width <= 300 and activates narrow mode
        host.Mount(new Div
        {
            Style = "width: 300px;",
            Children = [new BuildingBlocks { Key = "bb-size", StageWidth = 480f }],
        });
        Assert.True(stageEl.LastMeasuredSize.Width <= 300.5f, $"Expected stage width <= 300, got {stageEl.LastMeasuredSize.Width}");
        Assert.True(blocks.IsNarrow);

        // Super-long custom label must NOT stretch the frame width
        host.Mount(new Div
        {
            Class = "flex items-start justify-start",
            Children =
            [
                new BuildingBlocks
                {
                    Key = "bb-size",
                    Size = BuildingBlocksSize.Medium,
                    Labels = new BuildingBlocksLabels
                    {
                        Layout = "Laying out a very long and detailed customer relationship manager with dozens of modules and views",
                    },
                },
            ],
        });
        Assert.Equal(400f, stageEl.LastMeasuredSize.Width, precision: 1);
    }

    [Fact]
    public void Replay_ShowsOnReadyForOneShotSample_AndRestartsOnKeyboardOrClick()
    {
        int replayCount = 0;
        int eventCount = 0;
        var (host, blocks) = MountBlocks(
            ArcMotionLevel.Off,
            setup: b =>
            {
                b.IsLooping = false;
                b.OnReplay = () => replayCount++;
                b.ReplayRequested += (_, _) => eventCount++;
            });
        using (host)
        {
            Assert.False(blocks.ShowsReplay);
            var replayBtn = host.FindBySlot("arc-building-blocks-replay")!;
            Assert.Equal("false", replayBtn.GetAttribute("data-visible"));

            blocks.Advance(5.0);
            Assert.Equal(BuildingBlocksPhase.Ready, blocks.Phase);
            Assert.True(blocks.ShowsReplay);
            Assert.Equal("true", replayBtn.GetAttribute("data-visible"));

            host.KeyDown(replayBtn, PhysicalKey.Enter);
            Assert.Equal(1, replayCount);
            Assert.Equal(1, eventCount);

            // Clearing runs first, then Layout resumes
            blocks.Advance(BuildingBlocksSchedule.Fade + 0.01);
            Assert.Equal(BuildingBlocksPhase.Layout, blocks.Phase);
            Assert.False(blocks.ShowsReplay);
            Assert.Equal("false", replayBtn.GetAttribute("data-visible"));
        }
    }

    [Fact]
    public void AllowsReplay_Labels_IsLabelVisible_Focus_AndToneTintContrast_MatchOfficialSpec()
    {
        // Backward-compatible alias: Monochrome == Neutral
        Assert.Equal(BuildingBlocksTone.Neutral, BuildingBlocksTone.Monochrome);

        // AllowsReplay on app-driven Done + custom labels
        {
            var (host, blocks) = MountBlocks(
                ArcMotionLevel.Off,
                setup: b =>
                {
                    b.Status = BuildingBlocksStatus.Done;
                    b.AllowsReplay = true;
                    b.Labels = new BuildingBlocksLabels { Ready = "Your CRM is ready", Replay = "Build again" };
                });
            using (host)
            {
                Assert.True(blocks.ShowsReplay);
                Assert.Equal("Your CRM is ready", blocks.DisplayedLabel);
                var replayBtn = host.FindBySlot("arc-building-blocks-replay")!;
                Assert.Contains("Build again", replayBtn.TextContent, StringComparison.Ordinal);
                var labelEl = host.FindBySlot("arc-building-blocks-label")!;
                Assert.Equal("Your CRM is ready", labelEl.GetAttribute("aria-label"));
                Assert.Equal("polite", labelEl.GetAttribute("aria-live"));

                // Stage never takes keyboard focus
                var stageEl = host.FindBySlot("arc-building-blocks-stage")!;
                Assert.Equal("-1", stageEl.GetAttribute("tabindex"));
                Assert.Equal("true", stageEl.GetAttribute("aria-hidden"));

                // App-driven Ready is left alone by Replay()
                blocks.Replay();
                Assert.Equal(BuildingBlocksPhase.Ready, blocks.Phase);
            }
        }

        // IsLabelVisible = false omits status row
        {
            var (host, _) = MountBlocks(ArcMotionLevel.Off, setup: b => b.IsLabelVisible = false);
            using (host)
            {
                Assert.Null(host.FindBySlot("arc-building-blocks-status"));
                Assert.Null(host.FindBySlot("arc-building-blocks-replay"));
            }
        }

        // Tone & Tint color resolution + WCAG contrast foreground
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var stage = new BuildingBlocksStage();
        Assert.Equal(tokens.Foreground, stage.ResolveTint(tokens, BuildingBlocksTone.Neutral, null));
        Assert.Equal(tokens.Accent, stage.ResolveTint(tokens, BuildingBlocksTone.Accent, null));
        var green = Color.Parse("#16A34A");
        var indigo = Color.Parse("#1E3A8A");
        Assert.Equal(green, stage.ResolveTint(tokens, BuildingBlocksTone.Accent, green));
        Assert.Equal(Color.Black, BuildingBlocksPalette.OnTint(green, BuildingBlocksTone.Accent, tokens.AccentForeground, tokens.Background));
        Assert.Equal(Color.White, BuildingBlocksPalette.OnTint(indigo, BuildingBlocksTone.Accent, tokens.AccentForeground, tokens.Background));
    }

    // ---- Motion 1:1 parity ----

    [Fact]
    public void FullMotion_BlocksFlyIn40msApart_WithZeroOvershoot_ThenFillAndStyle()
    {
        var (host, blocks) = MountBlocks(
            ArcMotionLevel.Full,
            setup: b =>
            {
                b.Status = BuildingBlocksStatus.Building;
                b.IsLooping = false;
            });
        using (host)
        {
            var stage = blocks.Stage;
            Assert.Equal(0.0, stage.FlightOf(0));

            blocks.Advance(0.1);
            Assert.True(stage.FlightOf(0) > 0.0);
            // Block 5 leaves 200ms after block 0
            Assert.Equal(0.0, stage.FlightOf(5));

            double last = 0.0;
            for (int f = 0; f < 60; f++)
            {
                blocks.Advance(1.0 / 60.0);
                double flight = stage.FlightOf(5);
                Assert.True(flight >= last - 1e-9, $"Flight regressed: {flight} < {last}");
                Assert.True(flight <= 1.0 + 1e-9, $"Flight overshot 1.0: {flight}");
                last = flight;
            }

            for (int i = 0; i < BuildingBlocksStage.BlockCount; i++)
            {
                Assert.InRange(stage.FlightOf(i), 0.99, 1.0);
            }
            Assert.Equal(0.0, stage.ContentOf(0));

            // Cross into Components phase (at 1.6s total)
            blocks.Advance(0.6);
            Assert.Equal(BuildingBlocksPhase.Components, blocks.Phase);

            blocks.Advance(BuildingBlocksStage.ContentDuration / 2.0);
            Assert.InRange(stage.ContentOf(0), 0.05, 0.99);
            Assert.Equal(0.0, stage.ContentOf(5)); // waits 5 * 60ms

            blocks.Advance(1.0);
            Assert.Equal(1.0, stage.ContentOf(5), precision: 6);
            Assert.InRange(stage.DrawnOf(2), 0.99, 1.0);
            Assert.Equal(0.0, stage.StyledOf(0));

            // Cross into Styling phase (at 3.2s total)
            blocks.Advance(0.55);
            Assert.Equal(BuildingBlocksPhase.Styling, blocks.Phase);

            // Switch knob (block 4) starts sliding at 4 * 50ms into styling
            blocks.Advance(4 * BuildingBlocksStage.StyleStagger + BuildingBlocksStage.StyleDuration / 2.0);
            Assert.InRange(stage.KnobOf(), 0.05, 0.99);

            blocks.Advance(1.0);
            Assert.Equal(1.0, stage.StyledOf(5), precision: 6);
            Assert.Equal(1.0, stage.KnobOf(), precision: 6);
        }
    }

    [Fact]
    public void FullMotion_LoopingAppBuildReassembles_AndReducedMotionPlaysOnceWithoutTravel()
    {
        // Looping app build in Full motion
        {
            var (host, blocks) = MountBlocks(
                ArcMotionLevel.Full,
                setup: b =>
                {
                    b.Status = BuildingBlocksStatus.Building;
                    b.Duration = TimeSpan.FromSeconds(3.0);
                });
            using (host)
            {
                Assert.True(blocks.Schedule.Loops);
                int cycle = blocks.Schedule.Cycle;
                blocks.Advance(2.5);
                blocks.Advance(0.6);
                Assert.Equal(BuildingBlocksStep.Clearing, blocks.Schedule.Step);
                Assert.Equal(BuildingBlocksPhase.Styling, blocks.Phase);

                blocks.Advance(BuildingBlocksSchedule.Fade);
                Assert.Equal(cycle + 1, blocks.Schedule.Cycle);
                Assert.Equal(BuildingBlocksPhase.Layout, blocks.Phase);
                Assert.Equal(0.0, blocks.Stage.ContentOf(0));
            }
        }

        // Reduced motion: 240ms crossfades, no flight travel, one-shot
        {
            var (host, blocks) = MountBlocks(ArcMotionLevel.Reduced);
            using (host)
            {
                Assert.False(blocks.Schedule.Loops);
                var stage = blocks.Stage;
                blocks.Advance(0.12);
                Assert.Equal(1.0, stage.FlightOf(5));
                Assert.InRange(stage.ShownOf(5), 0.05, 0.99);

                blocks.Advance(10.0);
                Assert.Equal(BuildingBlocksPhase.Ready, blocks.Phase);
                blocks.Advance(BuildingBlocksStage.ReducedDuration);
                Assert.Equal(1.0, stage.KnobOf());
                Assert.False(blocks.Mark.IsLightRunning);
            }
        }
    }

    [Fact]
    public void Mark_FillsOneBlockPerPhaseWithoutLight_AndRunsClockwiseAt300msInFullMotion()
    {
        var mark = new BuildingBlocksMark();
        mark.Show(BuildingBlocksPhase.Layout, ArcMotionLevel.Reduced);
        Assert.Equal(1.0, mark.BlockOpacity(0));
        Assert.Equal(BuildingBlocksMark.RestOpacity, mark.BlockOpacity(1));

        mark.Show(BuildingBlocksPhase.Styling, ArcMotionLevel.Reduced);
        Assert.Equal(1.0, mark.BlockOpacity(2));
        Assert.Equal(BuildingBlocksMark.RestOpacity, mark.BlockOpacity(3));

        mark.Show(BuildingBlocksPhase.Styling, ArcMotionLevel.Full);
        Assert.Equal(1.0, mark.BlockOpacity(0), precision: 9);
        mark.Advance(BuildingBlocksMark.BeatSeconds);
        Assert.Equal(1.0, mark.BlockOpacity(1), precision: 9);
        Assert.Equal(BuildingBlocksMark.RestOpacity, mark.BlockOpacity(3), precision: 9);
    }

    // ---- Extreme Performance & Lifecycle ----

    [Fact]
    public void ExtremePerf_ZeroDomRebuildsAcross180Frames_AndCleanClockStopOnOffPausedAndUnmount()
    {
        var (host, blocks) = MountBlocks(ArcMotionLevel.Full);
        using (host)
        {
            Assert.True(blocks.IsLoopActive);
            int initialBuilds = blocks.BuildCount;
            Assert.Equal(1, initialBuilds);

            // Drive 180 real UIClock frames (180 * 16ms = 2.88s, crossing Layout -> Components -> Styling!)
            for (int f = 0; f < 180; f++)
            {
                host.AdvanceClock(16);
            }

            // ZERO per-frame DOM rebuilds — BuildCount stays strictly constant!
            Assert.Equal(initialBuilds, blocks.BuildCount);
            Assert.Equal(2.88, blocks.Schedule.Time, precision: 2);
            Assert.Equal(BuildingBlocksPhase.Components, blocks.Phase);

            // Continue past Styling -> Ready -> Clearing -> next cycle Layout (another 320 frames)
            for (int f = 0; f < 320; f++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(initialBuilds, blocks.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // After host disposal (OnUnmount), timer must be cleanly stopped
        Assert.False(blocks.IsLoopActive);

        // MotionLevel.Off stops the clock cleanly
        {
            var (hostOff, blocksOff) = MountBlocks(ArcMotionLevel.Off);
            using (hostOff)
            {
                Assert.False(blocksOff.IsLoopActive);
            }
        }

        // IsPaused stops the clock cleanly
        {
            var (hostPaused, blocksPaused) = MountBlocks(ArcMotionLevel.Full, setup: b => b.IsPaused = true);
            using (hostPaused)
            {
                Assert.False(blocksPaused.IsLoopActive);
                double before = blocksPaused.Schedule.Time;
                hostPaused.AdvanceClock(500);
                Assert.Equal(before, blocksPaused.Schedule.Time, precision: 6);
            }
        }

        // Idle & Done stop the clock cleanly
        {
            var (hostIdle, blocksIdle) = MountBlocks(ArcMotionLevel.Full, setup: b => b.Status = BuildingBlocksStatus.Idle);
            using (hostIdle)
            {
                Assert.False(blocksIdle.IsLoopActive);
            }
        }
        {
            var (hostDone, blocksDone) = MountBlocks(ArcMotionLevel.Full, setup: b => b.Status = BuildingBlocksStatus.Done);
            using (hostDone)
            {
                Assert.False(blocksDone.IsLoopActive);
            }
        }
    }

    [Fact]
    public void ExtremePerf_ZeroHeapAllocationsDuringSteadyStateStageAndMarkPaint()
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var stage = new BuildingBlocksStage();
        var mark = new BuildingBlocksMark();
        stage.Show(BuildingBlocksStep.Styling, ArcMotionLevel.Full);
        stage.Advance(0.25);
        mark.Show(BuildingBlocksPhase.Styling, ArcMotionLevel.Full);
        mark.Advance(0.15);

        var stageBox = new Rect(0f, 0f, 400f, 280f);
        var markBox = new Rect(0f, 0f, 16f, 16f);

        // Warm-up passes build cached geometry, gradient paints, and internal DrawingContext buffers
        using (var dc = new DrawingContext(4096))
        {
            stage.Paint(dc, stageBox, tokens, BuildingBlocksTone.Accent, null);
            mark.Paint(dc, markBox, tokens, BuildingBlocksTone.Accent, null);
        }

        // Measure stage + mark paint into a pre-sized DrawingContext (no resizing)
        using var steadyDc = new DrawingContext(16384);
        // Prime DrawingContext internal resource dictionary once
        stage.Paint(steadyDc, stageBox, tokens, BuildingBlocksTone.Accent, null);
        mark.Paint(steadyDc, markBox, tokens, BuildingBlocksTone.Accent, null);

        long before = GC.GetAllocatedBytesForCurrentThread();
        stage.Advance(0.016);
        mark.Advance(0.016);
        stage.Paint(steadyDc, stageBox, tokens, BuildingBlocksTone.Accent, null);
        mark.Paint(steadyDc, markBox, tokens, BuildingBlocksTone.Accent, null);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
    }

    [Fact]
    public void SoftwareRasterization_RendersCrisplyInLightAndDarkThemesAcrossPhases()
    {
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            var bg = appearance == ArcAppearance.Dark ? Color.Parse("#0B0B0D") : Color.White;
            using var host = new SpecialTestHost(width: 640f, height: 420f);
            ArcThemeManager.Apply(ArcThemeState.Default with
            {
                Appearance = appearance,
                MotionLevel = ArcMotionLevel.Full,
            });
            BuildingBlocks? blocks = null;
            host.Mount(new Div
            {
                Class = "p-6 flex items-start justify-center bg-background",
                Children = [new BuildingBlocks { OnReady = b => blocks = b }],
            });
            Assert.NotNull(blocks);

            // Layout phase
            blocks!.Advance(0.35);
            using var bmpLayout = host.RenderBitmap(bg);
            int pxLayout = SpecialTestHost.CountNonColorPixels(bmpLayout, bg);
            Assert.True(pxLayout > 5000, $"{appearance} Layout: expected visible pixels, got {pxLayout}");

            // Components phase
            blocks.Advance(1.8);
            using var bmpComp = host.RenderBitmap(bg);
            int pxComp = SpecialTestHost.CountNonColorPixels(bmpComp, bg);
            Assert.True(pxComp > 5000, $"{appearance} Components: expected visible pixels, got {pxComp}");

            // Ready phase (styled gradients, portraits, chart area, CTA pill, check mark)
            blocks.Advance(3.2);
            Assert.Equal(BuildingBlocksPhase.Ready, blocks.Phase);
            using var bmpReady = host.RenderBitmap(bg);
            int pxReady = SpecialTestHost.CountNonColorPixels(bmpReady, bg);
            Assert.True(pxReady > 5000, $"{appearance} Ready: expected visible pixels, got {pxReady}");
            Assert.Empty(host.Diagnostics);
        }
    }
}
