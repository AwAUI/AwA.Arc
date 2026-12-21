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
/// 1:1 Fidelity tests for <see cref="BranchGraph"/>, <see cref="BranchGraphPlan"/>, <see cref="BranchGraphModel"/>,
/// <see cref="BranchGraphMotion"/>, <see cref="BranchGraphStageEngine"/>, and <see cref="BranchGraphSamples"/>,
/// plus 2x Retina real-font PNG visual verification in Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class BranchGraphFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static readonly IReadOnlyList<BranchGraphCommit> s_mergePreviewCommits =
    [
        new("a41c0e7", "main", "Publish the help center", "Ines Duarte", "a41c0e7", "2 days ago", Additions: 512, Deletions: 0)
        {
            Files = 27,
        },
        new("6d2e9b1", "feat/search", "Index articles on save", "Ines Duarte", "6d2e9b1", "Yesterday", Additions: 186, Deletions: 11)
        {
            Body = "Each saved article is added to the search index right away.",
            Files = 6,
        },
        new("f03b58c", "main", "Upgrade to .NET 10", "Ines Duarte", "f03b58c", "3 hours ago", Additions: 9, Deletions: 9)
        {
            Parents = "a41c0e7",
            Files = 2,
        },
        new("b7a4e20", "feat/search", "Rank results by freshness", "Ines Duarte", "b7a4e20", "1 hour ago", Additions: 58, Deletions: 7)
        {
            Body = "Newer articles come first when two match equally well.",
            Files = 3,
        },
    ];

    private sealed partial class ControlledBranchGraphHarness : Component
    {
        private State<BranchGraphStrategy>? _strategy;
        public BranchGraphStrategy Initial { get; set; } = BranchGraphStrategy.Merge;
        public BranchGraph? Graph { get; private set; }

        public void SetStrategy(BranchGraphStrategy next) => (_strategy ??= new(Initial)).Value = next;

        protected override Node Build()
        {
            _strategy ??= new(Initial);
            return new BranchGraph
            {
                Strategy = _strategy.Value,
                MotionLevelOverride = ArcMotionLevel.Reduced,
                OnReady = g => Graph = g,
            };
        }
    }

    [Fact]
    public void ControlledStrategy_MountsAndSwitchesInSingleFrameWithoutBuildWrites()
    {
        using var host = new SpecialTestHost(width: 960f, height: 760f);
        var harness = new ControlledBranchGraphHarness { Initial = BranchGraphStrategy.Merge };
        host.Root.Mount(harness);
        host.Root.RunFrame();

        Assert.NotNull(harness.Graph);
        Assert.Equal(BranchGraphStrategy.Merge, harness.Graph!.CurrentStrategy);
        Assert.Equal(9.0, harness.Graph.StageEngine.RowsShown, precision: 4);
        Assert.False(host.Root.NeedsFrame);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");

        harness.SetStrategy(BranchGraphStrategy.Squash);
        host.Root.RunFrame();

        Assert.Equal(BranchGraphStrategy.Squash, harness.Graph.CurrentStrategy);
        Assert.Equal(6.0, harness.Graph.StageEngine.RowsShown, precision: 4);
        Assert.False(host.Root.NeedsFrame);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void BranchGraphPlanAndModel_MatchOfficialArcTopologyLanesAndStrategies()
    {
        var commits = BranchGraphSamples.CreateCommits();
        Assert.Equal(8, commits.Count);

        var plan = BranchGraphPlan.Build(commits);
        Assert.Equal(8, plan.Nodes.Length);
        Assert.Equal(3, plan.LaneCount);
        Assert.Equal(1, plan.MergeCount);
        Assert.Equal(["main", "feat/filters", "fix/currency"], plan.Branches);

        // main stays lane 0, feat/filters gets lane 1, fix/currency gets lane 2 (since feat/filters is still active)
        Assert.Equal(0, plan.Nodes[0].Lane);
        Assert.Equal(1, plan.Nodes[2].Lane);
        Assert.Equal(2, plan.Nodes[3].Lane);
        Assert.Equal(BranchGraphCommitKind.Merge, plan.Nodes[4].Kind);
        Assert.Equal(0, plan.Nodes[4].Lane);

        // Lane reuse test: short-lived branch merges and frees lane 1 for the next branch
        var reuseHistory = new List<BranchGraphCommit>
        {
            new("c1", "main", "Init"),
            new("c2", "fix/a", "Fix A"),
            new("c3", "main", "Merge A") { Parents = "c1, c2" },
            new("c4", "feat/b", "Feature B"),
        };
        var reusePlan = BranchGraphPlan.Build(reuseHistory);
        Assert.Equal(2, reusePlan.LaneCount);
        Assert.Equal(1, reusePlan.Nodes[1].Lane);
        Assert.Equal(1, reusePlan.Nodes[3].Lane);

        // Model builds all 4 official strategies with exact row counts, ahead/behind, pills, and FNV-1a hashes
        var labels = new BranchGraphLabels();
        var model = BranchGraphModel.Build(
            commits,
            labels,
            BranchGraphSamples.PullRequestTitle,
            BranchGraphSamples.PullRequestNumber,
            null,
            null);

        Assert.Equal("main", model.Target);
        Assert.Equal("feat/filters", model.Source);
        Assert.Equal(3, model.Ahead);
        Assert.Equal(3, model.Behind);
        Assert.Equal(3, model.PullRequest.Length);
        Assert.True(model.MergeItem >= 0);
        Assert.True(model.SquashItem >= 0);

        var before = model[BranchGraphStrategy.Before];
        var merge = model[BranchGraphStrategy.Merge];
        var rebase = model[BranchGraphStrategy.Rebase];
        var squash = model[BranchGraphStrategy.Squash];

        Assert.Equal(8, before.RowCount);
        Assert.Equal(9, merge.RowCount);
        Assert.Equal(8, rebase.RowCount);
        Assert.Equal(6, squash.RowCount);

        Assert.Equal("feat/filters is 3 commits ahead of main and 3 behind.", before.Summary);
        Assert.Equal("One merge commit joins 3 commits to main, and both lines of history stay.", merge.Summary);
        Assert.Equal("3 commits move onto the tip of main with new hashes, in one straight line.", rebase.Summary);
        Assert.Equal("3 commits become a single commit on main.", squash.Summary);

        // Rebase puts all 3 PR commits on lane 0 with fresh 7-hex hashes distinct from originals
        foreach (int idx in model.PullRequest)
        {
            Assert.Equal(0, rebase.Lane[idx]);
            Assert.Equal(7, rebase.Hash[idx].Length);
            Assert.NotEqual(before.Hash[idx], rebase.Hash[idx]);
            Assert.Equal("main", rebase.Group[idx]);
        }

        // Merge puts synthetic merge commit at row 0 with main pill
        Assert.Equal(model.MergeItem, merge.RowItems[0]);
        Assert.Contains(merge.Pills[model.MergeItem], p => p.Text == "main");

        // Squash puts synthetic squash commit at row 0 with main pill and removes feat/filters pill
        Assert.Equal(model.SquashItem, squash.RowItems[0]);
        Assert.Contains(squash.Pills[model.SquashItem], p => p.Text == "main");
        Assert.DoesNotContain(squash.Pills[model.SquashItem], p => p.Text == "feat/filters");
    }

    [Fact]
    public void BranchGraphMotionAndPath_MatchOfficialChoreographyCurves()
    {
        // Spline boundary invariants
        Assert.Equal(0.0, BranchGraphMotion.Reflow.Ease(0.0), precision: 6);
        Assert.Equal(1.0, BranchGraphMotion.Reflow.Ease(1.0), precision: 6);
        Assert.InRange(BranchGraphMotion.Reflow.Ease(0.5), 0.7, 0.9);
        Assert.InRange(BranchGraphMotion.FlightY.Ease(0.5), 0.45, 0.55);

        // Landing ring expands from 5 -> 15 on OutExpo over 0.6s
        var (r0, a0) = BranchGraphMotion.RingAt(0.0);
        var (rMid, aMid) = BranchGraphMotion.RingAt(0.3);
        var (rEnd, aEnd) = BranchGraphMotion.RingAt(0.6);
        Assert.Equal(5.0, r0, precision: 6);
        Assert.Equal(0.5, a0, precision: 6);
        Assert.True(rMid > 12.0 && rMid < 15.0);
        Assert.Equal(0.25, aMid, precision: 4);
        Assert.Equal(0.0, aEnd, precision: 6);

        // Flight track lifts, arcs, and sets down cleanly
        var track = new BranchGraphTrack
        {
            Kind = BranchGraphTrackKind.Fly,
            From = BranchGraphPose.Shown(40, 176),
            To = BranchGraphPose.Shown(22, 88),
            Start = 0.03,
            Land = 0.03 + BranchGraphMotion.FlightDelay + BranchGraphMotion.FlightSeconds,
            Ring = 0.03 + BranchGraphMotion.FlightDelay + BranchGraphMotion.FlightSeconds,
        };
        var pLift = BranchGraphMotion.Evaluate(track, 0.03 + BranchGraphMotion.LiftSeconds);
        Assert.Equal(1.0, pLift.Lift, precision: 4);
        Assert.Equal(BranchGraphMotion.LiftScale, pLift.Scale, precision: 4);

        var pMid = BranchGraphMotion.Evaluate(track, track.Land - BranchGraphMotion.FlightSeconds * 0.5);
        Assert.InRange(pMid.X, 22.0, 40.0);
        Assert.InRange(pMid.RowY, 88.0, 176.0);
        Assert.Equal(1.0, pMid.Lift, precision: 4);

        var pDone = BranchGraphMotion.Evaluate(track, track.Land + BranchGraphMotion.SetDownSeconds);
        Assert.Equal(22.0, pDone.X, precision: 4);
        Assert.Equal(88.0, pDone.RowY, precision: 4);
        Assert.Equal(0.0, pDone.Lift, precision: 4);
        Assert.Equal(1.0, pDone.Scale, precision: 4);

        // Path arc length & partial slicing
        var path = new BranchGraphPath()
            .MoveTo(new Point(22f, 200f))
            .CubicTo(new Point(22f, 180f), new Point(40f, 180f), new Point(40f, 160f), 16)
            .LineTo(new Point(40f, 100f));
        Assert.True(path.Length > 100.0);
        Assert.Null(path.SliceFromStart(0.0));
        var half = path.SliceFromStart(path.Length * 0.5);
        Assert.NotNull(half);
        Assert.Same(path.FullPath, path.SliceFromStart(path.Length));
    }

    [Fact]
    public void BranchGraph_AnimationsHoverInspectionKeyboardAndReducedMotion_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 960f, height: 760f);
        BranchGraph? graph = null;
        BranchGraphStrategy? lastStrategy = null;
        BranchGraphCommit? selectedCommit = null;
        int drawnCallbacks = 0;

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Children =
            [
                new BranchGraph
                {
                    OnReady = g => graph = g,
                    OnStrategyChanged = s => lastStrategy = s,
                    OnSelectCommit = c => selectedCommit = c,
                    OnCommitDrawn = (_, _, _) => drawnCallbacks++,
                },
            ],
        });

        Assert.NotNull(graph);
        var stageBefore = host.FindBySlot("arc-branch-graph-stage") as DrawingSurfaceElement;
        Assert.NotNull(stageBefore);

        // Advance through first-load sweep (~1s) with zero DOM rebuilds
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(18);
        }
        var stageAfterSweep = host.FindBySlot("arc-branch-graph-stage") as DrawingSurfaceElement;
        Assert.Same(stageBefore, stageAfterSweep);
        Assert.Equal(8, graph!.RevealedCount);
        Assert.Equal(8, drawnCallbacks);

        // Click Rebase -> verify lifted flying commit cards mid-transition and same DrawingSurfaceElement
        host.Click(host.FindBySlot("arc-branch-graph-strategy-rebase")!);
        Assert.Equal(BranchGraphStrategy.Rebase, lastStrategy);
        Assert.False(graph.IsPlaying); // user pick stops autoplay

        for (int i = 0; i < 18; i++)
        {
            host.AdvanceClock(24);
        }
        var stageMidFlight = host.FindBySlot("arc-branch-graph-stage") as DrawingSurfaceElement;
        Assert.Same(stageBefore, stageMidFlight);

        bool anyLifted = false;
        foreach (int prIdx in graph.GraphModel!.PullRequest)
        {
            if (graph.StageEngine.PoseOf(prIdx).Lift > 0.5)
            {
                anyLifted = true;
                break;
            }
        }
        Assert.True(anyLifted, "Expected at least one PR commit lifted mid-Rebase flight.");

        // Finish transition & test Squash height shrinkage
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(25);
        }
        host.Click(host.FindBySlot("arc-branch-graph-strategy-squash")!);
        Assert.Equal(BranchGraphStrategy.Squash, lastStrategy);
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(25);
        }
        Assert.Equal(6.0, graph.StageEngine.RowsShown, precision: 2);

        // Test Play/Pause & Step buttons in footer
        host.Click(host.FindBySlot("arc-branch-graph-play")!);
        Assert.True(graph.IsPlaying);
        host.Click(host.FindBySlot("arc-branch-graph-play")!);
        Assert.False(graph.IsPlaying);
        host.Click(host.FindBySlot("arc-branch-graph-step")!);
        Assert.Equal(BranchGraphStrategy.Before, lastStrategy);

        // Settle Before and test hover + click commit inspection
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(25);
        }
        var stageRect = stageBefore!.GetBoundingClientRect();
        var row0Center = new Point(stageRect.Left + 180f, stageRect.Top + 30f);
        host.MoveTo(row0Center);
        host.AdvanceClock(120);
        Assert.True(graph.StageEngine.InspectedItem >= 0);
        Assert.True(graph.StageEngine.CardItem >= 0);

        host.ClickAt(row0Center);
        Assert.NotNull(selectedCommit);
        Assert.True(graph.StageEngine.ActiveItem >= 0);

        // Keyboard ArrowDown advances active commit, Escape clears pinned commit
        int activeAfterClick = graph.StageEngine.ActiveItem;
        host.KeyDown(stageBefore, "ArrowDown");
        Assert.NotEqual(activeAfterClick, graph.StageEngine.ActiveItem);
        host.KeyDown(stageBefore, "Escape");
        Assert.Equal(-1, graph.StageEngine.ActiveItem);
        Assert.Empty(host.Diagnostics);

        // Reduced motion renders all commits immediately without sweep or autoplay
        using var reducedHost = new SpecialTestHost(width: 960f, height: 760f);
        BranchGraph? reducedGraph = null;
        reducedHost.Mount(new BranchGraph
        {
            MotionLevelOverride = ArcMotionLevel.Reduced,
            OnReady = g => reducedGraph = g,
        });
        Assert.NotNull(reducedGraph);
        Assert.Equal(8, reducedGraph!.RevealedCount);
        Assert.False(reducedGraph.IsPlaying);
        Assert.False(reducedGraph.StageEngine.IsSweeping);
        reducedGraph.SelectStrategy(BranchGraphStrategy.Squash);
        Assert.Equal(6.0, reducedGraph.StageEngine.RowsShown, precision: 4);
        Assert.Empty(reducedHost.Diagnostics);
    }

    [Fact]
    public void BranchGraph_RenderRetinaVisualVerificationShots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Theme shot: official #317 Search filters settled in Before state
        CaptureRetinaShot(
            Path.Combine(ShotDir, "BranchGraph_default.png"),
            width: 960f,
            height: 540f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background p-6",
                Children =
                [
                    new BranchGraph
                    {
                        StartsFinished = true,
                    },
                ],
            });

        // 2. Interactive Light Theme shot:
        //    Top: #317 Search filters mid-flight Rebase (lifted card shadow + arc flight + landing ring + flashed hash)
        //    Bottom: Official MergePreview (#1024 Article search) in Merge state with hovered commit detail card!
        BranchGraph? flyingGraph = null;
        BranchGraph? inspectGraph = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "BranchGraph_interactive.png"),
            width: 960f,
            height: 880f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full h-full flex-col items-center justify-center gap-6 bg-background p-6",
                Children =
                [
                    new BranchGraph
                    {
                        StartsFinished = true,
                        OnReady = g => flyingGraph = g,
                    },
                    new BranchGraph
                    {
                        PullRequestTitle = "Article search",
                        PullRequestNumber = 1024,
                        SourceBranch = "feat/search",
                        AutoPlay = false,
                        StartsFinished = true,
                        Commits = s_mergePreviewCommits,
                        OnReady = g => inspectGraph = g,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // First switch bottom graph to Merge, settle it, and inspect row 1 ("Rank results by freshness" with body & diff stats)
                inspectGraph!.SelectStrategy(BranchGraphStrategy.Merge, fromUser: true);
                for (int i = 0; i < 70; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(20));
                    runFrames();
                }
                int targetItem = inspectGraph.GraphModel![BranchGraphStrategy.Merge].RowItems[1];
                inspectGraph.SelectItem(targetItem);
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Now trigger animated Rebase on top graph and advance ~560ms into mid-flight so lifted cards, shadows & arcs are captured!
                flyingGraph!.SelectStrategy(BranchGraphStrategy.Rebase, fromUser: true);
                for (int i = 0; i < 35; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Theme shot: #317 Search filters in Merge state with floating detail card + #1024 in Squash state
        BranchGraph? darkMerge = null;
        BranchGraph? darkSquash = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "BranchGraph_dark.png"),
            width: 960f,
            height: 880f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full h-full flex-col items-center justify-center gap-6 bg-background p-6",
                Children =
                [
                    new BranchGraph
                    {
                        StartsFinished = true,
                        DefaultStrategy = BranchGraphStrategy.Merge,
                        OnReady = g => darkMerge = g,
                    },
                    new BranchGraph
                    {
                        PullRequestTitle = "Article search",
                        PullRequestNumber = 1024,
                        SourceBranch = "feat/search",
                        AutoPlay = false,
                        StartsFinished = true,
                        DefaultStrategy = BranchGraphStrategy.Squash,
                        Commits = s_mergePreviewCommits,
                        OnReady = g => darkSquash = g,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Inspect the newest feat/filters commit ("Remember filters in the link") in dark mode to show card + dimming
                int item = darkMerge!.GraphModel![BranchGraphStrategy.Merge].RowItems[1];
                darkMerge.SelectItem(item);
                Assert.NotNull(darkSquash);
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "BranchGraph_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "BranchGraph_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "BranchGraph_dark.png")));
    }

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
        var fc = new FontCollection();
        string[] sansCandidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        string[] monoCandidates =
        [
            "/System/Library/Fonts/SFNSMono.ttf",
            "/System/Library/Fonts/Menlo.ttc",
            "/System/Library/Fonts/Monaco.ttf",
        ];

        string[]? sansFamilies = null;
        foreach (string path in sansCandidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                int before = fc.FamilyNames.Count;
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > before)
                {
                    sansFamilies = [.. fc.FamilyNames];
                    break;
                }
            }
            catch
            {
                // Fall back to next candidate
            }
        }

        string[]? monoFamilies = null;
        if (sansFamilies is not null)
        {
            var existing = new HashSet<string>(sansFamilies, StringComparer.OrdinalIgnoreCase);
            foreach (string path in monoCandidates)
            {
                if (!File.Exists(path)) continue;
                try
                {
                    fc.Register(File.ReadAllBytes(path));
                    var added = new List<string>();
                    foreach (string name in fc.FamilyNames)
                    {
                        if (!existing.Contains(name))
                        {
                            added.Add(name);
                        }
                    }
                    if (added.Count > 0)
                    {
                        monoFamilies = [.. added];
                        break;
                    }
                }
                catch
                {
                    // Fall back to next candidate
                }
            }

            fc.SetGenericFamily("sans-serif", sansFamilies);
            fc.SetGenericFamily("system-ui", sansFamilies);
            fc.SetGenericFamily("ui-sans-serif", sansFamilies);
            fc.SetGenericFamily("monospace", monoFamilies ?? sansFamilies);
            fc.SetGenericFamily("ui-monospace", monoFamilies ?? sansFamilies);
            return new DefaultTextEngine(fc, defaultFontFamilies: sansFamilies);
        }

        return new TestTextEngine();
    }
}
