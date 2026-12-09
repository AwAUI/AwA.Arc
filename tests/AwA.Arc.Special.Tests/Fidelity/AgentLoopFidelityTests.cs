using System;
using System.Collections.Generic;
using System.IO;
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

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="AgentLoop"/>, <see cref="AgentLoopTimeline"/>, <see cref="AgentLoopGeometry"/>,
/// <see cref="AgentLoopLabels"/>, <see cref="AgentLoopPainter"/>, interactive playback &amp; hover inspection,
/// Reduced/Off motion compliance, zero-DOM-rebuild animation stability, and 2x Retina real-font PNG visual snapshots.
/// </summary>
[Collection("SpecialTheme")]
public sealed class AgentLoopFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void AgentLoopTimeline_BeatTimings_Stops_Easing_AndTrailGap_MatchOfficialArc()
    {
        var sample = AgentLoopDefaults.CreateIterations();
        Assert.Equal(3, sample.Count);

        var shapes = new AgentLoopShape[]
        {
            new(1, false),
            new(2, true),
            new(2, true),
        };
        var tl = AgentLoopTimeline.Build(shapes);

        Assert.Equal(3, tl.Count);
        Assert.False(tl.IsStopped);
        Assert.Equal(9, tl.Travels.Count); // 3 legs per loop

        // Loop 0 exact beat timestamps
        var l0 = tl.Loops[0];
        Assert.Equal(0.22, l0.GatherAt, precision: 6);
        Assert.Equal(0.22 + 0.115, l0.BlockAt, precision: 6);
        Assert.Equal(0.22 + 0.85, l0.LeaveGather, precision: 6);
        Assert.Equal(l0.LeaveGather + 0.7, l0.ActAt, precision: 6);
        Assert.Single(l0.CallIn);
        Assert.Equal(l0.ActAt + 0.1, l0.CallIn[0], precision: 6);
        Assert.Equal(l0.CallIn[0] + 0.75, l0.Result[0], precision: 6);
        Assert.Equal(l0.ActAt + 1.35, l0.LeaveAct, precision: 6);
        Assert.Equal(l0.LeaveAct + 0.5, l0.VerifyAt, precision: 6);
        Assert.Equal(l0.VerifyAt + 0.1, l0.CheckIn, precision: 6);
        Assert.Equal(l0.VerifyAt + 0.95, l0.LeaveVerify, precision: 6);

        // ActDwell scaling for 0, 1, 2, 3, 5 calls
        Assert.Equal(1.35, AgentLoopTimeline.ActDwell(0), precision: 6);
        Assert.Equal(1.35, AgentLoopTimeline.ActDwell(1), precision: 6);
        Assert.Equal(2.50, AgentLoopTimeline.ActDwell(2), precision: 6);
        Assert.Equal(3.65, AgentLoopTimeline.ActDwell(3), precision: 6);
        Assert.Equal(3.65, AgentLoopTimeline.ActDwell(5), precision: 6);

        // Loop 1 starts right when Verify -> Gather travel finishes
        Assert.Equal(l0.LeaveVerify + 0.7, tl.Loops[1].GatherAt, precision: 6);
        Assert.Equal(2, tl.Loops[1].CallIn.Length);
        Assert.Equal(tl.Loops[1].CallIn[0] + 1.15, tl.Loops[1].CallIn[1], precision: 6);

        // Stops: per loop (Gather + each call Result + Verify) + 1 final End stop
        // (1+1+1) + (1+2+1) + (1+2+1) + 1 = 12 stops
        Assert.Equal(12, tl.Stops.Count);
        Assert.Equal(tl.End, tl.Stops[^1], precision: 6);

        // HeadAt resting vs travelling
        var restGather = tl.HeadAt(l0.GatherAt + 0.1);
        Assert.False(restGather.IsTravelling);
        Assert.Equal(AgentLoopStation.Gather, restGather.From);

        var midTravel = tl.HeadAt(l0.LeaveGather + 0.35);
        Assert.True(midTravel.IsTravelling);
        Assert.Equal(AgentLoopStation.Gather, midTravel.From);
        Assert.Equal(AgentLoopStation.Act, midTravel.To);
        Assert.Equal(0.5, midTravel.Progress, precision: 6);

        // EaseInOutCubic symmetry & monotonicity
        Assert.Equal(0.0, AgentLoopTimeline.EaseInOutCubic(0.0), precision: 6);
        Assert.Equal(0.5, AgentLoopTimeline.EaseInOutCubic(0.5), precision: 6);
        Assert.Equal(1.0, AgentLoopTimeline.EaseInOutCubic(1.0), precision: 6);
        Assert.True(AgentLoopTimeline.EaseInOutCubic(0.25) < 0.25);
        Assert.True(AgentLoopTimeline.EaseInOutCubic(0.75) > 0.75);

        // TrailGap peaks at 0.5 and vanishes at endpoints
        Assert.Equal(0.0, AgentLoopTimeline.TrailGap(120, 0), precision: 6);
        Assert.Equal(72.0, AgentLoopTimeline.TrailGap(120, 0.5), precision: 6);
        Assert.Equal(56.0, AgentLoopTimeline.TrailGap(80, 0.5), precision: 6);
        Assert.Equal(0.0, AgentLoopTimeline.TrailGap(120, 1), precision: 6);

        // Stopped run flag when final check fails
        var stoppedTl = AgentLoopTimeline.Build([new(1, false), new(2, false)]);
        Assert.True(stoppedTl.IsStopped);
    }

    [Fact]
    public void AgentLoopGeometry_Breakpoints_RadiusSolver_Pins_Lanes_AndFormatting_MatchOfficialArc()
    {
        // Arrangements
        Assert.Equal(AgentLoopArrangement.Wide, AgentLoopGeometry.ArrangementFor(694));
        Assert.Equal(AgentLoopArrangement.Wide, AgentLoopGeometry.ArrangementFor(640));
        Assert.Equal(AgentLoopArrangement.StackedTwoColumns, AgentLoopGeometry.ArrangementFor(639));
        Assert.Equal(AgentLoopArrangement.StackedTwoColumns, AgentLoopGeometry.ArrangementFor(460));
        Assert.Equal(AgentLoopArrangement.StackedOneColumn, AgentLoopGeometry.ArrangementFor(459));
        Assert.Equal(AgentLoopArrangement.StackedOneColumn, AgentLoopGeometry.ArrangementFor(306));

        // Ring column widths
        Assert.Equal(406.0, AgentLoopGeometry.RingColumnWidth(694), precision: 6);
        Assert.Equal(500.0, AgentLoopGeometry.RingColumnWidth(500), precision: 6);

        // Speed label & CardPadding
        Assert.True(AgentLoopGeometry.ShowsSpeedLabel(400));
        Assert.False(AgentLoopGeometry.ShowsSpeedLabel(399));
        Assert.Equal(24.0, AgentLoopGeometry.CardPadding(744), precision: 6);
        Assert.Equal(16.0, AgentLoopGeometry.CardPadding(340), precision: 6);

        // Wide ring solve (~406px column)
        var wide = AgentLoopGeometry.Solve(406, 98, 62);
        Assert.False(wide.IsCompact);
        Assert.Equal(120.0, wide.LowerAngle, precision: 6);
        Assert.InRange(wide.Radius, 80.0, AgentLoopGeometry.MaxRadius);
        Assert.Equal((60.0, 180.0, 300.0), wide.ChevronAngles);
        var (checks, calls) = wide.Lanes;
        Assert.Equal(0f, checks.X, precision: 3);
        Assert.Equal(checks.Width, calls.Width, precision: 3);
        Assert.Equal(checks.Right + 12f, calls.X, precision: 3);

        // Narrow 340px card -> content ~306px -> compact (< 360), lower stations drop to 140°/220°
        var narrow = AgentLoopGeometry.Solve(306, 66, 36);
        Assert.True(narrow.IsCompact);
        Assert.InRange(narrow.Radius, AgentLoopGeometry.MinRadius, AgentLoopGeometry.MaxRadius);
        var (nChecks, nCalls) = narrow.Lanes;
        Assert.Equal(nChecks, nCalls); // Single merged lane
        Assert.Equal(306f, nChecks.Width, precision: 3);

        // Very narrow column (< 270px) forces 140°/220°
        var tiny = AgentLoopGeometry.Solve(250, 66, 36);
        Assert.Equal(140.0, tiny.LowerAngle, precision: 6);
        Assert.Equal((70.0, 180.0, 290.0), tiny.ChevronAngles);

        // Pin geometry starts 9px below station node and ends at LaneTop
        var (pinFrom, pinTo) = wide.PinOf(AgentLoopStation.Act);
        var actNode = wide.NodeOf(AgentLoopStation.Act);
        Assert.Equal(actNode.X, pinFrom.X, precision: 3);
        Assert.Equal(actNode.Y + 9f, pinFrom.Y, precision: 3);
        Assert.Equal((float)wide.LaneTop, pinTo.Y, precision: 3);

        // Token formatting
        Assert.Equal("0", AgentLoopLabels.FormatCompact(0));
        Assert.Equal("993", AgentLoopLabels.FormatCompact(993));
        Assert.Equal("1.0K", AgentLoopLabels.FormatCompact(1000));
        Assert.Equal("1.4K", AgentLoopLabels.FormatCompact(1400));
        Assert.Equal("15.8K", AgentLoopLabels.FormatCompact(15800));
        Assert.Equal("1.2M", AgentLoopLabels.FormatCompact(1_200_000));
    }

    [Fact]
    public void AgentLoop_Lifecycle_Playback_StepForward_StoppedRun_EmptyRun_AndReducedMotion()
    {
        // 1. Sample run AutoPlay, StationChanged, Pause, StepForward, Restart, Finished(Done)
        using (var host = new SpecialTestHost(width: 820f, height: 640f))
        {
            AgentLoop? loop = null;
            var stations = new List<(int Loop, AgentLoopStation Station)>();
            AgentLoopPhase? finishedPhase = null;

            host.Mount(new AgentLoop
            {
                OnReady = l => loop = l,
                OnStationChanged = (i, s) => stations.Add((i, s)),
                OnFinished = p => finishedPhase = p,
            });

            Assert.NotNull(loop);
            Assert.True(loop!.IsPlaying);
            Assert.Equal(AgentLoopPhase.Running, loop.Phase);

            // Advance past first Gather beat (0.22s + 0.115s)
            loop.AdvanceStory(0.45);
            Assert.Equal(0, loop.CurrentLoop);
            Assert.Equal(AgentLoopStation.Gather, loop.ActiveStation);
            Assert.Equal(1400, loop.TotalTokens);
            Assert.Contains((0, AgentLoopStation.Gather), stations);

            // Pause freezes story time
            loop.Pause();
            Assert.False(loop.IsPlaying);
            Assert.Equal(AgentLoopPhase.Paused, loop.Phase);
            double pausedAt = loop.StoryTime;
            host.AdvanceClock(240);
            Assert.Equal(pausedAt, loop.StoryTime, precision: 6);

            // StepForward plays through to the next stop beat
            loop.StepForward();
            Assert.True(loop.IsStepping);
            for (int i = 0; i < 40; i++) host.AdvanceClock(16);
            Assert.True(loop.StoryTime > pausedAt);

            // Restart rewinds cleanly
            loop.Restart();
            Assert.Equal(0.0, loop.StoryTime, precision: 6);
            Assert.Equal(0, loop.TotalTokens);
            Assert.True(loop.IsPlaying);

            // Run to completion -> Done
            loop.AdvanceStory(loop.Timeline.End + 0.1);
            Assert.True(loop.IsFinished);
            Assert.Equal(AgentLoopPhase.Done, loop.Phase);
            Assert.Equal(AgentLoopPhase.Done, finishedPhase);
            Assert.Equal(15800, loop.TotalTokens);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Stopped run ends with AgentLoopPhase.Stopped
        using (var host = new SpecialTestHost(width: 820f, height: 640f))
        {
            AgentLoop? loop = null;
            AgentLoopPhase? finishedPhase = null;
            host.Mount(new AgentLoop
            {
                Title = "Flaky test",
                Iterations =
                [
                    new AgentLoopIteration(
                        new AgentLoopContext("Test history", "7 failures in 70 runs", 3100, ArcIcons.ChartBar),
                        [new AgentLoopCall("CI", "Rerun with logs", "Passed 20 times in a row", AgentLoopCallStatus.Ok, ArcIcons.GitBranch)],
                        new AgentLoopCheck(false, "Failure not reproduced")),
                    new AgentLoopIteration(
                        new AgentLoopContext("Test source", "checkout.spec, 140 lines", 2200, ArcIcons.FileCode),
                        [new AgentLoopCall("CI", "Run under load", "Runner ran out of time", AgentLoopCallStatus.Error, ArcIcons.GitBranch)],
                        new AgentLoopCheck(false, "Cause still unknown")),
                ],
                OnReady = l => loop = l,
                OnFinished = p => finishedPhase = p,
            });

            loop!.AdvanceStory(loop.Timeline.End + 0.1);
            Assert.True(loop.IsFinished);
            Assert.Equal(AgentLoopPhase.Stopped, loop.Phase);
            Assert.Equal(AgentLoopPhase.Stopped, finishedPhase);
            Assert.Equal(5300, loop.TotalTokens);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Empty iterations keeps card in Ready with disabled playback buttons
        using (var host = new SpecialTestHost(width: 820f, height: 640f))
        {
            AgentLoop? loop = null;
            host.Mount(new AgentLoop
            {
                Iterations = Array.Empty<AgentLoopIteration>(),
                OnReady = l => loop = l,
            });
            Assert.Equal(AgentLoopPhase.Ready, loop!.Phase);
            Assert.False(loop.IsPlaying);
            Assert.False(loop.CanStep);
            var playBtn = host.FindBySlot("arc-agent-loop-play");
            Assert.NotNull(playBtn);
            Assert.NotNull(playBtn!.GetAttribute("disabled"));
            Assert.Empty(host.Diagnostics);
        }

        // 4. Reduced motion opens directly on finished state and steps in place
        using (var host = new SpecialTestHost(width: 820f, height: 640f))
        {
            AgentLoop? loop = null;
            host.Mount(new AgentLoop
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
                OnReady = l => loop = l,
            });

            Assert.True(loop!.IsFinished);
            Assert.Equal(AgentLoopPhase.Done, loop.Phase);
            Assert.Equal(15800, loop.TotalTokens);

            // Restart + StepForward applies immediately without stepping animation
            loop.Restart();
            loop.Pause();
            loop.StepForward();
            Assert.False(loop.IsStepping);
            Assert.Equal(0, loop.CurrentLoop);
            Assert.Equal(1400, loop.TotalTokens);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void AgentLoop_HoverInspection_AndZeroDomRebuildAcrossFrames()
    {
        using var host = new SpecialTestHost(width: 840f, height: 640f);
        AgentLoop? loop = null;
        host.Mount(new AgentLoop { OnReady = l => loop = l });

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(2, surfacesBefore.Count); // status surface + stage surface

        // Advance 35 continuous frames across Gather -> travel -> Act without rebuilding DrawingSurfaceElements
        for (int i = 0; i < 35; i++)
        {
            host.AdvanceClock(24);
        }

        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }

        // Pointer hover over Gather station node triggers hover inspection state cleanly
        var stageEl = host.FindBySlot("arc-agent-loop-stage");
        Assert.NotNull(stageEl);
        var stageRect = stageEl!.GetBoundingClientRect();
        var gatherNode = loop!.LastGeometry!.NodeOf(AgentLoopStation.Gather);
        host.MoveTo(new Point(stageRect.X + gatherNode.X, stageRect.Y + gatherNode.Y));
        Assert.Equal(AgentLoopStation.Gather, loop.HoveredStation);

        // Moving pointer outside clears hover
        host.MoveTo(new Point(stageRect.Right + 20f, stageRect.Bottom + 20f));
        host.AdvanceClock(100);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AgentLoop_VisualSnapshots_LightInteractiveAndDark_2xRetinaRealFont()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode (744px wide Sample run mid-loop 2 at Take action with active error/ok call chips, check chip, 2 context blocks, 7.2K tokens)
        AgentLoop? defaultLoop = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "AgentLoop_default.png"),
            width: 800f,
            height: 540f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center p-7 bg-background",
                Children =
                [
                    new AgentLoop
                    {
                        AutoPlay = true,
                        OnReady = l => defaultLoop = l,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Advance to loop 2 Take action, second tool call actively calling (spinner + shimmer + live pin + active halo + settled 7.2K tokens!)
                var l1 = defaultLoop!.Timeline.Loops[1];
                defaultLoop.AdvanceStory(l1.BlockAt + 0.05, animateBeats: true);
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                double rem = (l1.CallIn[1] + 0.12) - defaultLoop.StoryTime;
                if (rem > 0) defaultLoop.AdvanceStory(rem, animateBeats: true);
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 2. Interactive Showcase Light Mode:
        //    Top: mid-flight peak 72° luminous comet trail travelling Gather -> Act + compact hovered station inspector pill
        //    Bottom: side-by-side Narrow 340px card (error chip in merged lane, compact 140°/220°, stacked blocks, wrapped speed) + Done state Build fix card
        AgentLoop? travelLoop = null;
        AgentLoop? narrowLoop = null;
        AgentLoop? doneLoop = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "AgentLoop_interactive.png"),
            width: 880f,
            height: 1260f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 p-7 bg-background",
                Children =
                [
                    new AgentLoop
                    {
                        AutoPlay = true,
                        OnReady = l => travelLoop = l,
                    },
                    new Div
                    {
                        Class = "flex w-full items-start justify-center gap-6",
                        Style = "max-width: 820px;",
                        Children =
                        [
                            new AgentLoop
                            {
                                Width = 340f,
                                AutoPlay = false,
                                OnReady = l => narrowLoop = l,
                            },
                            new AgentLoop
                            {
                                Width = 456f,
                                Title = "Build fix",
                                Task = "Fix the failing nightly build and tell #builds.",
                                Summary = "The build cache key had changed. Clearing it fixed the build, and #builds has the details.",
                                Model = new AgentLoopModel("Quill 2 Mini", ArcIcons.Sparkles),
                                AutoPlay = false,
                                Iterations =
                                [
                                    new AgentLoopIteration(
                                        new AgentLoopContext("Build log", "Stage 3 of 7 failed", 2900, ArcIcons.Terminal),
                                        [new AgentLoopCall("CI", "Read pipeline run", "Cache key changed", AgentLoopCallStatus.Ok, ArcIcons.GitBranch)],
                                        new AgentLoopCheck(false, "Fix not applied yet")),
                                    new AgentLoopIteration(
                                        new AgentLoopContext("Pipeline file", "build.yml, 62 lines", 1700, ArcIcons.FileCode),
                                        [
                                            new AgentLoopCall("CI", "Clear cache and rerun", "Build passed in 4m 05s", AgentLoopCallStatus.Ok, ArcIcons.GitBranch),
                                            new AgentLoopCall("Chat", "Post update", "Posted in #builds", AgentLoopCallStatus.Ok, ArcIcons.MessageCircle),
                                        ],
                                        new AgentLoopCheck(true, "Build green, team told")),
                                ],
                                OnReady = l => doneLoop = l,
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Top: peak 72° comet trail halfway from Gather -> Act in Loop 2 + hover Gather inspector
                var t1 = travelLoop!.Timeline.Loops[1];
                travelLoop.AdvanceStory(t1.BlockAt + 0.05, animateBeats: true);
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                double rem = (t1.LeaveGather + 0.08) - travelLoop.StoryTime;
                if (rem > 0) travelLoop.AdvanceStory(rem, animateBeats: true);
                travelLoop.SetHoveredStation(AgentLoopStation.Gather);

                // Bottom-left Narrow: Loop 2 resolved Warehouse error chip at full opacity (paused right after Result[0])
                var n1 = narrowLoop!.Timeline.Loops[1];
                narrowLoop.AdvanceStory(n1.Result[0] + 0.06, animateBeats: true);

                // Bottom-right Build fix: finished Done state with full accent ring
                doneLoop!.JumpToEnd();

                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Mode Showcase:
        //    Top: Sample run mid-flight with peak luminous #55ADFF comet trail + settled 15.8K tokens
        //    Bottom: Stopped run ("Flaky test", neutral ring, Stopped warning status, error chip, stopped summary)
        AgentLoop? darkActive = null;
        AgentLoop? darkStopped = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "AgentLoop_dark.png"),
            width: 820f,
            height: 1020f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 p-7 bg-background",
                Children =
                [
                    new AgentLoop
                    {
                        AutoPlay = true,
                        OnReady = l => darkActive = l,
                    },
                    new AgentLoop
                    {
                        Title = "Flaky test",
                        Task = "Find out why the checkout test fails one run in ten.",
                        Summary = "Two passes found no cause. The agent stopped and left the test quarantined for a person to look at.",
                        AutoPlay = false,
                        Iterations =
                        [
                            new AgentLoopIteration(
                                new AgentLoopContext("Test history", "7 failures in 70 runs", 3100, ArcIcons.ChartBar),
                                [new AgentLoopCall("CI", "Rerun with logs", "Passed 20 times in a row", AgentLoopCallStatus.Ok, ArcIcons.GitBranch)],
                                new AgentLoopCheck(false, "Failure not reproduced")),
                            new AgentLoopIteration(
                                new AgentLoopContext("Test source", "checkout.spec, 140 lines", 2200, ArcIcons.FileCode),
                                [
                                    new AgentLoopCall("CI", "Run under load", "Runner ran out of time", AgentLoopCallStatus.Error, ArcIcons.GitBranch),
                                    new AgentLoopCall("Tracker", "Quarantine test", "Marked as flaky", AgentLoopCallStatus.Ok, ArcIcons.Flag),
                                ],
                                new AgentLoopCheck(false, "Cause still unknown")),
                        ],
                        OnReady = l => darkStopped = l,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                var d2 = darkActive!.Timeline.Loops[2];
                darkActive.AdvanceStory(d2.BlockAt + 0.05, animateBeats: true);
                darkStopped!.JumpToEnd();
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                double rem = (d2.LeaveGather + 0.14) - darkActive.StoryTime;
                if (rem > 0) darkActive.AdvanceStory(rem, animateBeats: true);
                for (int i = 0; i < 16; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "AgentLoop_default.png")).Length > 10_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "AgentLoop_interactive.png")).Length > 10_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "AgentLoop_dark.png")).Length > 10_000);
    }

    // ------------------------------------------------------------------ Retina Screenshot Helper

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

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
