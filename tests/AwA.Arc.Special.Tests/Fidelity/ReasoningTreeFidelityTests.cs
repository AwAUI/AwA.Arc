using System;
using System.Collections.Generic;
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

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="ReasoningTree"/>, <see cref="ReasoningTreeSearch"/>,
/// <see cref="ReasoningTreeLayout"/>, <see cref="ReasoningTreeScene"/>, <see cref="ReasoningTreePainter"/>,
/// playback/beam/seed/hover/keyboard interactions, Reduced/Off motion compliance, zero-DOM-rebuild animation
/// stability, and 2x Retina real-font PNG visual snapshots.
/// </summary>
[Collection("SpecialTheme")]
public sealed class ReasoningTreeFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ReasoningTreeSearch_SampleStory_BuildTime_SeededScores_AndTieBreaking_MatchOfficialArc()
    {
        // 1. Official built-in 21-thought archive move story
        var sample = ReasoningTreeSamples.CreateThoughts();
        var model = ReasoningTreeModel.Build(ReasoningTreeSamples.Question, ReasoningTreeSamples.QuestionDetail, sample, seed: 7);
        Assert.Equal(21, model.ThoughtCount);
        Assert.Equal(22, model.Nodes.Count);

        var r1 = ReasoningTreeSearch.Run(model, 1);
        var r2 = ReasoningTreeSearch.Run(model, 2);
        var r3 = ReasoningTreeSearch.Run(model, 3);

        // Greedy beam 1 settles for Done by Sunday (0.88) via Copy in batches -> Oldest albums first
        Assert.Equal("Done by Sunday", model.Nodes[r1.Answer].Label);
        Assert.Equal(0.88, model.Nodes[r1.Answer].Score, precision: 6);
        Assert.Equal(["Copy in batches", "Oldest albums first", "Done by Sunday"], r1.Path.Select(i => model.Nodes[i].Label).ToArray());

        // Beam 2 and 3 discover Small region first (0.93) via Mirror, then switch -> Switch by region
        Assert.Equal("Small region first", model.Nodes[r2.Answer].Label);
        Assert.Equal(0.93, model.Nodes[r2.Answer].Score, precision: 6);
        Assert.Equal(["Mirror, then switch", "Switch by region", "Small region first"], r2.Path.Select(i => model.Nodes[i].Label).ToArray());
        Assert.Equal(r2.Answer, r3.Answer);
        Assert.Equal(3, r2.Depths.Count);
        Assert.True(r2.Depths[2].IsFinal);
        Assert.Equal(3, r2.Depths[0].Candidates.Length);
        Assert.Equal(2, r2.Depths[0].Kept.Length);
        Assert.Single(r2.Depths[0].Pruned);
        Assert.Equal(4, r2.Depths[1].Candidates.Length);
        Assert.Equal(2, r2.Depths[1].Kept.Length);
        Assert.Equal(4, r2.Depths[2].Candidates.Length);

        // 2. Official BuildTime custom story: each beam width finds a different answer (0.84, 0.89, 0.95)
        var buildThoughts = CreateBuildTimeThoughts();
        var buildModel = ReasoningTreeModel.Build("How do we halve the nightly build?", null, buildThoughts, seed: 7);
        var b1 = ReasoningTreeSearch.Run(buildModel, 1);
        var b2 = ReasoningTreeSearch.Run(buildModel, 2);
        var b3 = ReasoningTreeSearch.Run(buildModel, 3);
        Assert.Equal(("Weekly refresh", 0.84), (buildModel.Nodes[b1.Answer].Label, buildModel.Nodes[b1.Answer].Score));
        Assert.Equal(("Rebalance nightly", 0.89), (buildModel.Nodes[b2.Answer].Label, buildModel.Nodes[b2.Answer].Score));
        Assert.Equal(("Shared build cache", 0.95), (buildModel.Nodes[b3.Answer].Label, buildModel.Nodes[b3.Answer].Score));

        // 3. Deterministic FNV-1a + Mulberry32 seeded scoring & key stability
        double sA = ReasoningTreeSearch.SeededScore(7, "early/invites/mon");
        double sB = ReasoningTreeSearch.SeededScore(7, "early/invites/mon");
        double sOtherSeed = ReasoningTreeSearch.SeededScore(8, "early/invites/mon");
        Assert.Equal(sA, sB, precision: 6);
        Assert.InRange(sA, 0.05, 0.99);
        Assert.NotEqual(sA, sOtherSeed);

        // Renaming label when Key is present preserves seeded score
        var mKey1 = ReasoningTreeModel.Build("Q", null, [ReasoningThought.Create("Alpha", null, key: "k1")], seed: 7);
        var mKey2 = ReasoningTreeModel.Build("Q", null, [ReasoningThought.Create("Beta", null, key: "k1")], seed: 7);
        Assert.Equal(mKey1.Nodes[1].Score, mKey2.Nodes[1].Score, precision: 6);
        Assert.True(mKey1.Nodes[1].IsSeeded);

        // 4. Tie-breaking keeps document order & clamping enforces [0, 0.99]
        var tieModel = ReasoningTreeModel.Build("Tie", null,
        [
            ReasoningThought.Create("First", 1.50),
            ReasoningThought.Create("Second", 0.99),
            ReasoningThought.Create("Third", -0.2),
        ], seed: 7);
        Assert.Equal(0.99, tieModel.Nodes[1].Score, precision: 6);
        Assert.Equal(0.0, tieModel.Nodes[3].Score, precision: 6);
        var tieRes = ReasoningTreeSearch.Run(tieModel, 1);
        Assert.Equal(1, tieRes.Answer); // First wins tie, early final depth since no children
        Assert.Single(tieRes.Depths);
        Assert.True(tieRes.Depths[0].IsFinal);
    }

    [Fact]
    public void ReasoningTreeLayout_WideColumns_HeightInvariance_CollisionFree_AndNarrowOutline_MatchOfficialArc()
    {
        var model = ReasoningTreeModel.Build(ReasoningTreeSamples.Question, ReasoningTreeSamples.QuestionDetail, ReasoningTreeSamples.CreateThoughts(), 7);
        var allResults = new[]
        {
            ReasoningTreeSearch.Run(model, 1),
            ReasoningTreeSearch.Run(model, 2),
            ReasoningTreeSearch.Run(model, 3),
        };

        // Breakpoint
        Assert.True(ReasoningTreeLayout.IsWide(620));
        Assert.False(ReasoningTreeLayout.IsWide(619));

        // Wide column shares sum to 1.0: 0.19 + 3*0.225 + 3*0.045 = 1.0
        var (c0x, c0w) = ReasoningTreeLayout.Column(0, 694);
        var (c3x, c3w) = ReasoningTreeLayout.Column(3, 694);
        Assert.Equal(0.0, c0x, precision: 6);
        Assert.Equal(694.0 * 0.19, c0w, precision: 4);
        Assert.Equal(694.0, c3x + c3w, precision: 4);

        // WideHeight accommodates tallest column across all beams (beam 3 depth 2/3 has 6 rows: 30 + 6*62 - 8 = 394)
        double wideH = ReasoningTreeLayout.WideHeight(model, allResults);
        Assert.Equal(394.0, wideH, precision: 4);

        // Non-overlapping shown nodes in every column for every beam width
        foreach (var res in allResults)
        {
            var rects = ReasoningTreeLayout.Wide(model, res, 694, wideH);
            for (int depth = 1; depth <= 3; depth++)
            {
                var col = model.Nodes
                    .Where(n => n.Depth == depth && res.IsShown(n.Index))
                    .Select(n => rects[n.Index])
                    .OrderBy(r => r.Y)
                    .ToList();
                for (int i = 0; i < col.Count; i++)
                {
                    Assert.True(col[i].Y >= ReasoningTreeLayout.ContentTop - 0.1);
                    Assert.True(col[i].Bottom <= wideH + 0.1);
                    if (i > 0)
                    {
                        Assert.True(col[i].Y - col[i - 1].Y >= ReasoningTreeLayout.Pitch - 0.1);
                    }
                }
            }

            // Wide edge and best path arc-length slicing
            var path = new ReasoningTreePath();
            var chain = new List<Rect> { rects[0] };
            chain.AddRange(res.Path.Select(i => rects[i]));
            ReasoningTreeLayout.WidePath(path, chain);
            Assert.True(path.Length > 200.0);
            Assert.NotNull(path.Slice(0, path.Length * 0.5));
            Assert.NotNull(path.Slice(path.Length * 0.43, path.Length * 0.5));
            Assert.Null(path.Slice(0, 0.01));
        }

        // Narrow outline order & height
        var narrowOrder = ReasoningTreeLayout.OutlineOrder(model, allResults[1]);
        Assert.Equal(0, narrowOrder[0]);
        Assert.Equal(1 + allResults[1].ShownThoughtCount, narrowOrder.Length);
        Assert.Equal(62.0 + 50.0 * allResults[1].ShownThoughtCount, ReasoningTreeLayout.NarrowHeight(allResults[1]), precision: 4);

        var narrowPath = new ReasoningTreePath();
        var narrowChain = new List<Rect>
        {
            ReasoningTreeLayout.NarrowRect(model.Nodes[0], 0, 326),
            ReasoningTreeLayout.NarrowRect(model.Nodes[allResults[1].Path[0]], 0, 326),
            ReasoningTreeLayout.NarrowRect(model.Nodes[allResults[1].Path[1]], 1, 326),
            ReasoningTreeLayout.NarrowRect(model.Nodes[allResults[1].Path[2]], 2, 326),
        };
        ReasoningTreeLayout.NarrowPath(narrowPath, narrowChain);
        Assert.True(narrowPath.Length > 100.0);
    }

    [Fact]
    public void ReasoningTreeScene_Channels_PressCurve_AndReducedMotion_MatchOfficialArc()
    {
        var model = ReasoningTreeModel.Build(ReasoningTreeSamples.Question, ReasoningTreeSamples.QuestionDetail, ReasoningTreeSamples.CreateThoughts(), 7);
        var result = ReasoningTreeSearch.Run(model, 2);
        var scene = new ReasoningTreeScene();
        scene.Reset(model.Nodes.Count, now: 0.0, animate: true);

        Assert.Equal(ReasoningTreeBeat.Ready, scene.Beat);
        Assert.Equal(1.0, scene.Nodes[0].Opacity.Value(0.0), precision: 4);
        Assert.Equal(ReasoningThoughtFate.Hidden, scene.Nodes[1].Fate);

        // Propose Depth 1
        scene.Propose(model, result.Depths[0], now: 1.0, animate: true, wide: true);
        Assert.Equal(ReasoningTreeBeat.Propose, scene.Beat);
        Assert.Equal(ReasoningThoughtFate.Candidate, scene.Nodes[result.Depths[0].Candidates[0]].Fate);
        Assert.Equal(1.0, scene.Nodes[result.Depths[0].Candidates[0]].Edge.Value(1.5), precision: 4);
        Assert.Equal(1.0, scene.Nodes[result.Depths[0].Candidates[0]].Opacity.Value(1.5), precision: 4);

        // Score Depth 1
        scene.Score(model, result.Depths[0], now: 2.0, animate: true);
        int c0 = result.Depths[0].Candidates[0];
        Assert.Equal(ReasoningThoughtFate.Scored, scene.Nodes[c0].Fate);
        Assert.Equal(model.Nodes[c0].Score, scene.Nodes[c0].Fill.Value(3.0), precision: 4);
        Assert.Equal(model.Nodes[c0].Score, scene.Nodes[c0].Count.Value(3.0), precision: 4);

        // Keep Depth 1 -> pruned fades to 0.4 and retracts edge to 0
        scene.Keep(result.Depths[0], "2 of 3 kept", now: 3.0, animate: true);
        int pruned = result.Depths[0].Pruned[0];
        Assert.Equal(ReasoningThoughtFate.Pruned, scene.Nodes[pruned].Fate);
        Assert.Equal(0.4, scene.Nodes[pruned].Opacity.Value(3.5), precision: 4);
        Assert.Equal(0.0, scene.Nodes[pruned].Edge.Value(3.5), precision: 4);

        // Answer beat + press curve exact dip to 0.965 at 45% of 380ms
        scene.Answer(result, "Best of 4", now: 4.0, animate: true);
        Assert.True(scene.HasPath);
        var answerState = scene.Nodes[result.Answer];
        Assert.Equal(ReasoningThoughtFate.Answer, answerState.Fate);
        double dipTime = answerState.PressAt + ReasoningTreeScene.PressDuration * ReasoningTreeScene.PressTurn;
        Assert.Equal(ReasoningTreeScene.PressDepth, ReasoningTreeScene.Press(answerState, dipTime), precision: 4);
        Assert.Equal(1.0, ReasoningTreeScene.Press(answerState, answerState.PressAt - 0.01), precision: 4);
        Assert.Equal(1.0, ReasoningTreeScene.Press(answerState, answerState.PressAt + ReasoningTreeScene.PressDuration + 0.01), precision: 4);
        Assert.Equal(1.0, scene.PathDrawn.Value(6.0), precision: 4);
        Assert.Equal(0.0, scene.SheenOpacity.Value(6.0), precision: 4);
    }

    [Fact]
    public void ReasoningTree_Lifecycle_Step_BeamSwitch_Seed_Hover_Keyboard_ReducedMotion_AndZeroDomRebuild()
    {
        // 1. Live playback, StepForward, Pause, Restart, BeamWidth switching, OnAnswered & OnAnsweredDetail, Hover & Keyboard
        using (var host = new SpecialTestHost(width: 820f, height: 640f))
        {
            ReasoningTree? tree = null;
            ReasoningThought? legacyAnswer = null;
            ReasoningTreeAnsweredEventArgs? detailedAnswer = null;
            int? changedBeam = null;

            host.Mount(new ReasoningTree
            {
                OnReady = t => tree = t,
                OnAnswered = a => legacyAnswer = a,
                OnAnsweredDetail = e => detailedAnswer = e,
                OnBeamWidthChanged = b => changedBeam = b,
            });

            Assert.NotNull(tree);
            Assert.True(tree!.IsPlaying);
            Assert.Equal(2, tree.ActiveBeamWidth);

            var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
            Assert.True(surfacesBefore.Count >= 2); // Status + Stage DrawingSurfaces

            // Step through beats without DOM rebuild of DrawingSurfaces
            tree.Pause();
            Assert.False(tree.IsPlaying);
            tree.StepForward(); // Depth 1 Propose
            Assert.Equal(ReasoningTreeBeat.Propose, tree.Scene.Beat);
            Assert.Equal(1, tree.Scene.BeatDepth);

            tree.StepForward(); // Depth 1 Score
            Assert.Equal(ReasoningTreeBeat.Score, tree.Scene.Beat);

            tree.StepForward(); // Depth 1 Keep
            Assert.Equal(ReasoningTreeBeat.Keep, tree.Scene.Beat);

            // Advance wall clock frames to animate tweens and confirm DrawingSurface identity stays intact
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);
            var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
            Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
            for (int i = 0; i < surfacesBefore.Count; i++) Assert.Same(surfacesBefore[i], surfacesAfter[i]);

            // Hover a shown node -> activates floating inspection tag
            int firstDepth1 = tree.Result!.Depths[0].Candidates[0];
            tree.SetHoveredNode(firstDepth1);
            Assert.Equal(firstDepth1, tree.ActiveTagNodeIndex);
            host.AdvanceClock(64);
            tree.SetHoveredNode(-1);
            Assert.Equal(-1, tree.ActiveTagNodeIndex);

            // Jump to end -> fires both OnAnswered and OnAnsweredDetail with winning path
            tree.JumpToEnd();
            Assert.True(tree.IsFinished);
            Assert.False(tree.CanStep);
            Assert.NotNull(legacyAnswer);
            Assert.NotNull(detailedAnswer);
            Assert.Equal("Small region first", legacyAnswer!.Label);
            Assert.Equal(0.93, detailedAnswer!.Score, precision: 4);
            Assert.Equal(3, detailedAnswer.Path.Count);

            // Switch beam width to 1 -> restarts and finds Done by Sunday (0.88)
            tree.SetBeamWidth(1);
            Assert.Equal(1, changedBeam);
            Assert.Equal(1, tree.ActiveBeamWidth);
            tree.JumpToEnd();
            Assert.Equal("Done by Sunday", tree.Answer?.Label);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Reduced motion opens directly on finished search; beam switch jumps to new answer immediately
        using (var host = new SpecialTestHost(width: 820f, height: 640f))
        {
            ReasoningTree? reduced = null;
            host.Mount(new ReasoningTree
            {
                BeamWidth = 3,
                MotionLevelOverride = ArcMotionLevel.Reduced,
                OnReady = t => reduced = t,
            });

            Assert.NotNull(reduced);
            Assert.True(reduced!.IsFinished);
            Assert.False(reduced.IsPlaying);
            Assert.Equal("Small region first", reduced.Answer?.Label);

            reduced.SetBeamWidth(1);
            Assert.True(reduced.IsFinished);
            Assert.Equal("Done by Sunday", reduced.Answer?.Label);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ReasoningTree_VisualSnapshots_Render2xRetinaLightInteractiveAndDark()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Shot: Finished built-in Beam-2 archive move search showing full 4-column tree,
        //    column counts ("2 of 3 kept", "2 of 4 kept", "Best of 4"), pruned 40% dead ends, illuminated
        //    winning path, green answer check + success tint, and footer transport + Beam width segmented control.
        ReasoningTree? defaultTree = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "ReasoningTree_default.png"),
            width: 820f,
            height: 600f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full items-center justify-center p-7 bg-background",
                Children =
                [
                    new ReasoningTree
                    {
                        AutoPlay = false,
                        BeamWidth = 2,
                        OnReady = t => defaultTree = t,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                defaultTree!.JumpToEnd();
                for (int i = 0; i < 8; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 2. Interactive Composite Shot:
        //    Top: Active mid-animation Depth 2 scoring + Depth 1 pruning with hovered inspection tag bubble!
        //    Bottom-left: Official 360px NarrowColumn outline layout with indented rows, rounded elbows & hover tag!
        //    Bottom-right: Official BuildTime Beam-3 tree (Shared build cache 0.95) mid-path sheen draw!
        ReasoningTree? midWaveTree = null;
        ReasoningTree? narrowTree = null;
        ReasoningTree? buildTree = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "ReasoningTree_interactive.png"),
            width: 1180f,
            height: 1400f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 p-7 bg-background",
                Children =
                [
                    new ReasoningTree
                    {
                        AutoPlay = true,
                        BeamWidth = 2,
                        OnReady = t => midWaveTree = t,
                    },
                    new Div
                    {
                        Class = "flex w-full items-start justify-center gap-6",
                        Children =
                        [
                            new ReasoningTree
                            {
                                Width = 360f,
                                BeamWidth = 2,
                                AutoPlay = false,
                                OnReady = t => narrowTree = t,
                            },
                            new ReasoningTree
                            {
                                Question = "How do we halve the nightly build?",
                                QuestionDetail = "The nightly build takes 84 minutes. How do we get it under 40 without dropping a single test suite?",
                                BeamWidth = 3,
                                AutoPlay = false,
                                Thoughts = CreateBuildTimeThoughts(),
                                OnReady = t => buildTree = t,
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Top: Step through Depth 1 (Propose -> Score -> Keep) and into Depth 2 (Propose -> Score)
                midWaveTree!.Pause();
                midWaveTree.StepForward(); // D1 Propose
                midWaveTree.StepForward(); // D1 Score
                midWaveTree.StepForward(); // D1 Keep (prunes Pause uploads, keeps Copy in batches & Mirror, then switch)
                midWaveTree.StepForward(); // D2 Propose
                midWaveTree.StepForward(); // D2 Score (bars actively filling & counting!)
                // Hover one of the Depth 2 nodes to display the crisp inverted inspection tag
                int d2HoverNode = midWaveTree.Result!.Depths[1].Candidates[1];
                midWaveTree.SetHoveredNode(d2HoverNode);

                // Bottom-left Narrow: Finished Beam 2 outline with hover tag on winning answer
                narrowTree!.JumpToEnd();
                narrowTree.SetHoveredNode(narrowTree.Result!.Answer);

                // Bottom-right BuildTime Beam 3: Trigger Answer beat with animation so path + sheen are actively drawing!
                buildTree!.AdvanceStory(10.0, animateBeats: true);

                // Advance ~0.48s of wall time so Depth 2 score bars are ~75% filled, hover tags are settled, and BuildTime path sheen is mid-flight!
                for (int i = 0; i < 30; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Mode Shot:
        //    Top: Finished Beam-2 archive move tree in dark theme with floating inverted inspection tag on winning answer.
        //    Bottom: Active winning path sheen draw on BuildTime Beam-2 ("Rebalance nightly" 0.89).
        ReasoningTree? darkFinished = null;
        ReasoningTree? darkMidPath = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "ReasoningTree_dark.png"),
            width: 820f,
            height: 1120f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 p-7 bg-background",
                Children =
                [
                    new ReasoningTree
                    {
                        AutoPlay = false,
                        BeamWidth = 2,
                        OnReady = t => darkFinished = t,
                    },
                    new ReasoningTree
                    {
                        Question = "How do we halve the nightly build?",
                        QuestionDetail = "The nightly build takes 84 minutes. How do we get it under 40 without dropping a single test suite?",
                        BeamWidth = 2,
                        AutoPlay = false,
                        Thoughts = CreateBuildTimeThoughts(),
                        OnReady = t => darkMidPath = t,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                darkFinished!.JumpToEnd();
                darkFinished.SetHoveredNode(darkFinished.Result!.Answer);

                // Advance darkMidPath right up to Answer beat so path + sheen draw visibly
                darkMidPath!.AdvanceStory(10.0, animateBeats: true);
                for (int i = 0; i < 34; i++) // ~0.54s wall time -> PathDrawn ~60% with luminous dark-mode sheen head
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "ReasoningTree_default.png")).Length > 10_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ReasoningTree_interactive.png")).Length > 10_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ReasoningTree_dark.png")).Length > 10_000);
    }

    private static IReadOnlyList<ReasoningThought> CreateBuildTimeThoughts() =>
    [
        ReasoningThought.Create(
            "Cache dependencies", 0.78,
            "Restore packages and toolchains from a shared cache instead of downloading them every night.",
            [
                ReasoningThought.Create(
                    "Pin lockfiles", 0.81,
                    "Pin every lockfile so the cache key only changes when a dependency really does.",
                    [
                        ReasoningThought.Create("Weekly refresh", 0.84, "Rebuild the cache once a week and whenever a lockfile changes."),
                        ReasoningThought.Create("Per-branch caches", 0.66, "Keep one cache per release branch so hotfix builds never start cold."),
                    ]),
                ReasoningThought.Create(
                    "Warm the cache", 0.52,
                    "Run a small job before midnight that fills the cache for the nightly run.",
                    [
                        ReasoningThought.Create("Prefetch images", 0.48, "Pull the build container images onto every agent before the run starts."),
                        ReasoningThought.Create("Mirror registries", 0.57, "Serve packages from a registry mirror inside the build network."),
                    ]),
            ]),
        ReasoningThought.Create(
            "Split the tests", 0.71,
            "Run the slow integration suites on four agents in parallel instead of one.",
            [
                ReasoningThought.Create(
                    "Shard by duration", 0.77,
                    "Balance the shards by last week's timings so no agent waits on another.",
                    [
                        ReasoningThought.Create("Rebalance nightly", 0.89, "Recompute the shard plan every night from the previous run's timings."),
                        ReasoningThought.Create("Four fixed shards", 0.72, "Split the suites into four shards once and keep that plan."),
                    ]),
                ReasoningThought.Create(
                    "Shard by folder", 0.62,
                    "Give each agent a fixed set of test folders.",
                    [
                        ReasoningThought.Create("Merge small folders", 0.58, "Group the small folders so every shard runs about as long as the others."),
                        ReasoningThought.Create("Split the big folder", 0.75, "Break the one huge payments folder into four parts of its own."),
                    ]),
            ]),
        ReasoningThought.Create(
            "Build what changed", 0.66,
            "Skip the projects whose inputs did not change since the last green build.",
            [
                ReasoningThought.Create(
                    "Hash the inputs", 0.79,
                    "Hash each project's sources and settings to decide what has to be rebuilt.",
                    [
                        ReasoningThought.Create("Shared build cache", 0.95, "Share build outputs across agents so unchanged projects come straight from the cache."),
                        ReasoningThought.Create("Local cache only", 0.61, "Keep build outputs on each agent's own disk between runs."),
                    ]),
                ReasoningThought.Create(
                    "Trust timestamps", 0.35,
                    "Rebuild a project only when one of its files has a newer timestamp.",
                    [
                        ReasoningThought.Create("Touch on checkout", 0.30, "Reset every file's timestamp to its last commit time after checkout."),
                        ReasoningThought.Create("Ignore generated files", 0.41, "Leave generated sources out of the timestamp check."),
                    ]),
            ]),
    ];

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
