using System;
using System.Collections.Generic;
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

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="ModelTraining"/> verifying exact <c>TKCode.Arc</c> timeline arithmetic,
/// parametric and custom loss curves, 2.5D wide/narrow network geometry and deterministic weight assignment,
/// interactive play/pause/step/hover spring-rate slowing, live iteration events, Reduced/Off motion compliance,
/// zero per-frame DOM rebuilds, and 2x Retina real-font PNG visual verification across Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed class ModelTrainingFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void Timeline_DefaultRun_MatchesOfficialScheduleCurveAndEvaluationMath()
    {
        var timeline = new ModelTrainingTimeline();
        timeline.Build(steps: 6, epochs: 12, lossFrom: 0.69, lossTo: 0.08, losses: null, accuracy: 94.2, target: 90.0, learningRate: 0.05);

        // Default 6 steps: EpochsLength = 4 * 1.34 + 1.8 = 7.16; EvaluateStart = 16.36; Length = 21.46
        Assert.Equal(6, timeline.Steps);
        Assert.Equal(12, timeline.Epochs);
        Assert.Equal(0.35, timeline.Rate, precision: 6);
        Assert.Equal(7.16, timeline.EpochsLength, precision: 6);
        Assert.Equal(16.36, timeline.EvaluateStart, precision: 6);
        Assert.Equal(21.46, timeline.Length, precision: 6);
        Assert.Equal(5.89, timeline.FirstMeasure, precision: 6);
        Assert.True(timeline.PassesTarget);
        Assert.Equal(0.08 + (0.69 - 0.08) * 0.05, timeline.ValidationLoss, precision: 6);

        // Stage boundaries
        Assert.Equal(0, timeline.StageAt(0.0));
        Assert.Equal(0, timeline.StageAt(3.19));
        Assert.Equal(1, timeline.StageAt(3.2));
        Assert.Equal(2, timeline.StageAt(6.2));
        Assert.Equal(3, timeline.StageAt(9.2));
        Assert.Equal(4, timeline.StageAt(16.36));

        // ReadoutTime shows finished run until SwapAt (0.35s) during looping relax
        Assert.Equal(timeline.Length, timeline.ReadoutTime(0.1), precision: 6);
        Assert.Equal(0.5, timeline.ReadoutTime(0.5), precision: 6);
        Assert.True(timeline.IsMeasured(0.1));
        Assert.False(timeline.IsMeasured(1.0));
        Assert.True(timeline.IsMeasured(timeline.FirstMeasure));

        // Epoch progression: 0 before FirstMeasure, 1 at FirstMeasure, 12 at end
        Assert.Equal(0, timeline.EpochAt(1.0));
        Assert.Equal(1, timeline.EpochAt(timeline.FirstMeasure));
        Assert.Equal(12, timeline.EpochAt(timeline.Length));

        // Loss starts at LossFrom (0.69) and ends at LossTo (0.08)
        Assert.Equal(0.69, timeline.LossAt(0.0), precision: 6);
        Assert.Equal(0.08, timeline.LossAt(1.0), precision: 6);
        Assert.True(timeline.LossAt(0.5) < timeline.LossAt(0.1));

        // Winner probability rises from 0.50 -> ~0.97 after evaluation passes
        Assert.Equal(0.5, timeline.WinnerProbability(1.0), precision: 6);
        Assert.Equal(0.52, timeline.WinnerProbability(timeline.FirstMeasure), precision: 6);
        Assert.Equal(0.97, timeline.WinnerProbability(timeline.Length), precision: 6);

        // Evaluation states: 0 pending, 1 scoring, 2 finished
        Assert.Equal(0, timeline.EvalStateAt(10.0));
        Assert.Equal(1, timeline.EvalStateAt(timeline.EvaluateStart + 0.5));
        Assert.Equal(2, timeline.EvalStateAt(timeline.EvaluateStart + 2.65));
        Assert.Equal(94.2, timeline.ScoreAt(timeline.Length), precision: 6);
        Assert.Equal(1.0, timeline.CheckAt(timeline.Length), precision: 6);
        Assert.Equal(1.0, timeline.ValidationAlpha(timeline.Length), precision: 6);

        // Weight updates relax during [0, 0.8) and accumulate across backward passes
        Assert.Equal(6.0, timeline.UpdatesAt(0, 0.0), precision: 6);
        Assert.Equal(0.0, timeline.UpdatesAt(0, 0.8), precision: 6);
        Assert.Equal(6.0, timeline.UpdatesAt(0, timeline.EvaluateStart), precision: 6);
        Assert.Equal(1.0, timeline.LearnedShare(6.0), precision: 6);
        Assert.Equal(0.0, timeline.LearnedShare(0.0), precision: 6);
    }

    [Fact]
    public void Timeline_CustomLossValues_InterpolatesSmoothlyAndHonorsFailedTarget()
    {
        double[] losses = [1.12, 0.71, 0.52, 0.44, 0.4, 0.38, 0.37];
        var timeline = new ModelTrainingTimeline();
        timeline.Build(steps: 6, epochs: 20, lossFrom: 0.69, lossTo: 0.08, losses: losses, accuracy: 88.6, target: 92.0, learningRate: 0.05);

        Assert.Equal(1.12, timeline.LossFrom, precision: 6);
        Assert.Equal(0.37, timeline.LossTo, precision: 6);
        Assert.False(timeline.PassesTarget);
        Assert.Equal(1.12, timeline.LossAt(0.0), precision: 6);
        Assert.Equal(0.44, timeline.LossAt(0.5), precision: 6);
        Assert.Equal(0.37, timeline.LossAt(1.0), precision: 6);
        Assert.True(timeline.ChartMax > 1.12);
    }

    [Fact]
    public void LayoutAndNetwork_WideAndNarrowGeometry_DeterministicWeightsAndHitTesting_MatchOfficialSpec()
    {
        var layout = new ModelTrainingLayout();
        layout.SetNetwork([3, 4, 4, 2], seed: 1);

        // Edge count = 3*4 + 4*4 + 4*2 = 12 + 16 + 8 = 36
        Assert.Equal(36, layout.Edges.Count);
        int strongCount = 0;
        foreach (var edge in layout.Edges)
        {
            Assert.True(edge.StartWidth >= 0.72 && edge.StartWidth <= 1.27);
            Assert.True(edge.LearnedWidth >= 1.96 && edge.LearnedWidth <= 2.27);
            if (edge.Learned > 0) strongCount++;
        }
        Assert.True(strongCount >= 6 && strongCount <= 20, $"Expected sparse learned paths, got {strongCount} strong edges.");

        // Wide solve (>= 480)
        Assert.True(layout.Solve(640));
        Assert.False(layout.IsNarrow);
        Assert.Equal(316, layout.Height, precision: 2);
        Assert.Equal(96, layout.SheetWidth, precision: 2);
        Assert.Equal(65.28, layout.SheetHeight, precision: 2);
        Assert.True(layout.Edges[0].Path.Length > 20.0);
        Assert.NotNull(layout.Edges[0].Path.BuildSubPath(4.0, 24.0));

        // Hit-test regions
        Assert.Equal(ModelTrainingRegion.TrainingSet, layout.HitTestRegion(layout.TrainingFront));
        Assert.Equal(ModelTrainingRegion.HeldOutSet, layout.HitTestRegion(layout.HeldOutFront));
        Assert.Equal(ModelTrainingRegion.Layer0, layout.HitTestRegion(layout.Node(0, 1)));
        Assert.Equal(ModelTrainingRegion.Layer1, layout.HitTestRegion(layout.Node(1, 1)));
        Assert.Equal(ModelTrainingRegion.Layer2, layout.HitTestRegion(layout.Node(2, 1)));
        Assert.Equal(ModelTrainingRegion.Layer3, layout.HitTestRegion(layout.Node(3, 0)));

        // Narrow solve (< 480)
        Assert.True(layout.Solve(420));
        Assert.True(layout.IsNarrow);
        Assert.Equal(301, layout.Height, precision: 2);
        Assert.Equal(64, layout.SheetWidth, precision: 2);
        Assert.Equal(41, layout.SheetHeight, precision: 2);
        Assert.Equal(ModelTrainingRegion.TrainingSet, layout.HitTestRegion(layout.TrainingFront));
        Assert.Equal(ModelTrainingRegion.HeldOutSet, layout.HitTestRegion(layout.HeldOutFront));
    }

    [Fact]
    public void InteractiveControls_PlaybackHoverSlowingIterationEventsAndZeroDomRebuilds_WorkCleanly()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        ModelTraining? mt = null;
        var completedIterations = new List<(int Iteration, double Loss)>();
        var phases = new List<ModelTrainingPhase>();
        int finishedCount = 0;

        host.Mount(new Div
        {
            Class = "p-6 bg-background w-full flex justify-center",
            Children =
            [
                new ModelTraining
                {
                    Speed = 2.0,
                    OnReady = c => mt = c,
                    OnIterationCompleted = e => completedIterations.Add((e.Iteration, e.Loss)),
                    OnPhaseChanged = (p, _) => phases.Add(p),
                    OnFinished = () => finishedCount++,
                },
            ],
        });

        Assert.NotNull(mt);
        Assert.True(mt!.IsPlaying);
        Assert.NotNull(host.FindBySlot("arc-model-training"));
        Assert.NotNull(host.FindBySlot("arc-model-training-play"));
        Assert.NotNull(host.FindBySlot("arc-model-training-step-0"));
        Assert.NotNull(host.FindBySlot("arc-model-training-step-4"));

        // Capture DrawingSurfaceElements before animation
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(4, surfacesBefore.Count);

        // Advance through a full 21.46s run at Speed = 2.0 (~11.5s wall time = 230 steps of 50ms)
        for (int i = 0; i < 235; i++)
        {
            host.AdvanceClock(50);
        }

        // ZERO per-frame DOM rebuilds! Every DrawingSurfaceElement instance must remain identical
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }

        Assert.True(completedIterations.Count >= 6, $"Expected at least 6 iteration completions, got {completedIterations.Count}");
        Assert.Equal(1, completedIterations[0].Iteration);
        Assert.Equal(6, completedIterations[5].Iteration);
        Assert.True(completedIterations[5].Loss < completedIterations[0].Loss);
        Assert.True(finishedCount >= 1, $"Expected OnFinished to fire on loop completion, got {finishedCount}");
        Assert.Contains(ModelTrainingPhase.Forward, phases);
        Assert.Contains(ModelTrainingPhase.Backward, phases);
        Assert.Contains(ModelTrainingPhase.Evaluate, phases);

        // Hover slowing: hovering over Layer1 eases PaceRate toward HoverRate (0.6) via critically damped spring
        mt.SetHoveredRegion(ModelTrainingRegion.Layer1);
        Assert.Equal("4 units, 12 weights in, ReLU", mt.DetailOf(ModelTrainingRegion.Layer1));
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(25);
        }
        Assert.True(mt.PaceRate < 0.65, $"Expected hover PaceRate near 0.6, got {mt.PaceRate:0.000}");

        // Leaving hover recovers PaceRate back toward 1.0
        mt.SetHoveredRegion(ModelTrainingRegion.None);
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(25);
        }
        Assert.True(mt.PaceRate > 0.95, $"Expected unhovered PaceRate near 1.0, got {mt.PaceRate:0.000}");

        // Pause via Play/Pause button click, then jump to Step 2 (Backward pass) -> still frame!
        host.Click(host.FindBySlot("arc-model-training-play")!);
        Assert.False(mt.IsPlaying);

        host.Click(host.FindBySlot("arc-model-training-step-2")!);
        Assert.Equal(2, mt.CurrentStep);
        Assert.Equal(mt.Timeline.StillTime(2), mt.RenderTime, precision: 4);
        Assert.Contains("Backward pass", mt.CaptionText, StringComparison.Ordinal);

        // Backwards compatibility checks: TargetAccuracy + enum aliases
        Assert.Equal(ModelTrainingPhase.Batch, ModelTrainingPhase.BatchInput);
        Assert.Equal(ModelTrainingPhase.Forward, ModelTrainingPhase.ForwardPass);
        Assert.Equal(ModelTrainingPhase.Loss, ModelTrainingPhase.ComputeLoss);
        Assert.Equal(ModelTrainingPhase.Backward, ModelTrainingPhase.Backprop);
        Assert.Equal(0.90, mt.TargetAccuracy, precision: 6);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedAndOffMotion_HidesPlayButton_OpensOnFinishedStillAndJumpsCleanly()
    {
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new SpecialTestHost(width: 960f, height: 560f);
            ModelTraining? mt = null;

            host.Mount(new Div
            {
                Class = "p-6 bg-background w-full flex justify-center",
                Children =
                [
                    new ModelTraining
                    {
                        MotionLevelOverride = level,
                        OnReady = c => mt = c,
                    },
                ],
            });

            Assert.NotNull(mt);
            Assert.False(mt!.IsPlaying);
            Assert.Null(host.FindBySlot("arc-model-training-play"));
            Assert.Equal(4, mt.CurrentStep);
            Assert.Equal(mt.Timeline.Length, mt.RenderTime, precision: 4);

            // Step click jumps cleanly to that step's still frame without starting playback
            host.Click(host.FindBySlot("arc-model-training-step-1")!);
            Assert.False(mt.IsPlaying);
            Assert.Equal(1, mt.CurrentStep);
            Assert.Equal(mt.Timeline.StillTime(1), mt.RenderTime, precision: 4);

            // Advancing clock does not advance story time
            host.AdvanceClock(500);
            Assert.Equal(mt.Timeline.StillTime(1), mt.RenderTime, precision: 4);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void VisualVerification_Render2xRetinaScreenshots_DefaultInteractiveAndDark()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Theme — finished, evaluated model (classic official Arc hero still frame!)
        CaptureRetinaShot(
            Path.Combine(ShotDir, "ModelTraining_default.png"),
            width: 960f,
            height: 492f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            motionLevel: ArcMotionLevel.Full,
            rootNode: new Div
            {
                Class = "flex items-start justify-center p-7 bg-background w-full h-full",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 904px;",
                        Children =
                        [
                            new ModelTraining
                            {
                                AutoPlay = false,
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light Showcase — top: active mid-backprop with hover detail pill + error dashes & rings;
        //    bottom: official OwnLosses spam filter (4 inputs, 48k emails, 88.6% Below target red cross + pill!)
        ModelTraining? activeCard = null;
        ModelTraining? ownLossesCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "ModelTraining_interactive.png"),
            width: 960f,
            height: 940f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            motionLevel: ArcMotionLevel.Full,
            rootNode: new Div
            {
                Class = "flex flex-col items-center gap-8 p-7 bg-background w-full h-full",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 904px;",
                        Children =
                        [
                            new ModelTraining
                            {
                                AutoPlay = false,
                                OnReady = c => activeCard = c,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "w-full border-t border-border-subtle pt-6",
                        Style = "max-width: 904px;",
                        Children =
                        [
                            new ModelTraining
                            {
                                AutoPlay = false,
                                InputCount = 4,
                                Samples = 48000,
                                HeldOutSamples = 6000,
                                BatchSize = 64,
                                Epochs = 20,
                                Accuracy = 88.6,
                                Target = 92,
                                ClassNames = ["Spam", "Inbox"],
                                Labels = new ModelTrainingLabels { Unit = "emails" },
                                LossValues = [1.12, 0.71, 0.52, 0.44, 0.4, 0.38, 0.37],
                                OnReady = c => ownLossesCard = c,
                            },
                        ],
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                // Active mid-backward pass during Epochs stage (simultaneous forward + backward + learned weights + hover pill!)
                double midEpochs = ModelTrainingTimeline.EpochsStart + 2 * ModelTrainingTimeline.CyclePeriod + 1.24;
                activeCard!.SeekStoryTime(midEpochs);
                activeCard.SetHoveredRegion(ModelTrainingRegion.Layer1);

                // OwnLosses at finished evaluation (88.6% < 92% -> red X cross + Below target pill + Validation 0.41)
                ownLossesCard!.SeekStoryTime(ownLossesCard.Timeline.Length);
                runFrames();
            });

        // 3. Dark Theme — mid-epochs active forward/backward choreography + hovered TrainingSet detail pill
        ModelTraining? darkCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "ModelTraining_dark.png"),
            width: 960f,
            height: 492f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            motionLevel: ArcMotionLevel.Full,
            rootNode: new Div
            {
                Class = "flex items-start justify-center p-7 bg-background w-full h-full",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 904px;",
                        Children =
                        [
                            new ModelTraining
                            {
                                AutoPlay = false,
                                OnReady = c => darkCard = c,
                            },
                        ],
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                // Mid-epochs with active flying batch + forward signals + backward error dashes + growing learned weights!
                double t = ModelTrainingTimeline.EpochsStart + 3 * ModelTrainingTimeline.CyclePeriod + 0.72;
                darkCard!.SeekStoryTime(t);
                darkCard.SetHoveredRegion(ModelTrainingRegion.Layer2);
                runFrames();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ModelTraining_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ModelTraining_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ModelTraining_dark.png")));
    }

    // ------------------------------------------------------------------ Retina Real-Font Shot Harness

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        ArcMotionLevel motionLevel,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            Appearance = appearance,
            MotionLevel = motionLevel,
        });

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
