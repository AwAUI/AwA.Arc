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

[Collection("SpecialTheme")]
public sealed class GestureOnboardingFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void CoachChoreography_MatchesOfficialTimingsAndKeyPoses()
    {
        Assert.Equal(2.85, GestureOnboardingCoach.LoopDuration(GestureKind.Swipe), 4);
        Assert.Equal(3.0, GestureOnboardingCoach.LoopDuration(GestureKind.PressAndHold), 4);
        Assert.Equal(2.65, GestureOnboardingCoach.LoopDuration(GestureKind.DoubleTap), 4);
        Assert.Equal(3.05, GestureOnboardingCoach.LoopDuration(GestureKind.PullToRefresh), 4);

        // Swipe key pose (t = 1.18): pressed, dragging left, active trail & swipe offset
        var swipeKey = GestureOnboardingCoach.SampleCoach(GestureKind.Swipe, GestureOnboardingCoach.KeyPoseTime(GestureKind.Swipe));
        Assert.Equal(1.0, swipeKey.Opacity, 3);
        Assert.Equal(1.0, swipeKey.Press, 3);
        Assert.True(swipeKey.SwipeOffset < -90.0, $"Expected swipe key pose offset < -90, got {swipeKey.SwipeOffset}");
        Assert.True(swipeKey.TrailProgress > 0.5, $"Expected active swipe trail, got {swipeKey.TrailProgress}");
        Assert.Equal(0.0, GestureOnboardingCoach.SampleCoach(GestureKind.Swipe, 2.4).Opacity, 4);

        // Press & hold key pose (t = 1.24): pressed, ring filling ~0.61, ripple active
        var holdKey = GestureOnboardingCoach.SampleCoach(GestureKind.PressAndHold, GestureOnboardingCoach.KeyPoseTime(GestureKind.PressAndHold));
        Assert.Equal(1.0, holdKey.Opacity, 3);
        Assert.Equal(1.0, holdKey.Press, 3);
        Assert.InRange(holdKey.HoldProgress, 0.55, 0.70);
        Assert.True(holdKey.Ripple2 > 0.5, $"Expected second hold ripple active, got {holdKey.Ripple2}");

        // Double tap key pose (t = 0.72): second tap active, dual ripples + preview heart
        var tapKey = GestureOnboardingCoach.SampleCoach(GestureKind.DoubleTap, GestureOnboardingCoach.KeyPoseTime(GestureKind.DoubleTap));
        Assert.Equal(1.0, tapKey.Opacity, 3);
        Assert.True(tapKey.Press > 0.5, $"Expected second tap press > 0.5, got {tapKey.Press}");
        Assert.True(tapKey.Ripple1 > 0.5 && tapKey.Ripple2 > 0.1);
        Assert.True(tapKey.PreviewHeart > 0.1, $"Expected preview heart visible, got {tapKey.PreviewHeart}");

        // Pull to refresh key pose (t = 1.22): rubber-banded downward pull + trail
        var pullKey = GestureOnboardingCoach.SampleCoach(GestureKind.PullToRefresh, GestureOnboardingCoach.KeyPoseTime(GestureKind.PullToRefresh));
        Assert.Equal(1.0, pullKey.Opacity, 3);
        Assert.Equal(1.0, pullKey.Press, 3);
        Assert.True(pullKey.PullRaw > 75.0, $"Expected pullRaw > 75, got {pullKey.PullRaw}");
        Assert.True(pullKey.TrailProgress > 0.5);
    }

    [Fact]
    public void AllFourGestures_InteractPhysically_CompleteTour_AndRetainDrawingSurfaces()
    {
        using var host = new SpecialTestHost(width: 900f, height: 640f);
        var completedSteps = new List<string>();
        bool tourCompleted = false;
        GestureOnboarding? onboarding = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new GestureOnboarding
                {
                    AutoAdvance = false,
                    OnReady = inst => onboarding = inst,
                    OnStepCompleted = (step, _) => completedSteps.Add(step.Id),
                    OnCompleted = () => tourCompleted = true,
                },
            ],
        });

        Assert.NotNull(onboarding);
        var rootEl = host.FindBySlot("arc-gesture-onboarding")!;
        Assert.Equal("false", rootEl.GetAttribute("data-compact"));
        Assert.Equal("false", rootEl.GetAttribute("data-completed"));

        var stage = host.FindBySlot("arc-gesture-onboarding-stage")!;
        var ring = host.FindBySlot("arc-gesture-onboarding-progress-ring")!;
        Assert.IsType<DrawingSurfaceElement>(stage);
        Assert.IsType<DrawingSurfaceElement>(ring);

        // Advance coach animation 30 frames -> zero DOM rebuilds
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Same(stage, host.FindBySlot("arc-gesture-onboarding-stage"));
        Assert.Same(ring, host.FindBySlot("arc-gesture-onboarding-progress-ring"));

        // 1. Swipe left on Stage 0 past threshold
        var sr = stage.GetBoundingClientRect();
        var swipeStart = new Point(sr.Left + sr.Width * 0.78f, sr.Top + sr.Height * 0.38f);
        host.PointerDown(swipeStart);
        host.AdvanceClock(16);
        host.PointerMove(new Point(swipeStart.X - 40f, swipeStart.Y));
        host.AdvanceClock(16);
        host.PointerMove(new Point(swipeStart.X - 150f, swipeStart.Y));
        host.AdvanceClock(16);
        host.PointerUp(new Point(swipeStart.X - 150f, swipeStart.Y));
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);

        Assert.Contains("swipe", completedSteps);
        Assert.True(onboarding!.Simulation.CurrentSwipeArchived);
        Assert.NotNull(host.FindBySlot("arc-gesture-onboarding-done-pill"));
        Assert.Same(stage, host.FindBySlot("arc-gesture-onboarding-stage"));

        // 2. Next -> Press and hold for > 600ms -> peek opens, Escape closes peek
        host.Click(host.FindBySlot("arc-gesture-onboarding-next")!);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        var holdPt = new Point(sr.Center.X, sr.Top + sr.Height * 0.42f);
        host.PointerDown(holdPt);
        for (int i = 0; i < 45; i++) host.AdvanceClock(16); // 720ms > 600ms
        host.PointerUp(holdPt);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Contains("press-and-hold", completedSteps);
        Assert.True(onboarding.Simulation.IsPeekOpen);

        stage.Focus();
        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.False(onboarding.Simulation.IsPeekOpen);

        // 3. Next -> Double tap within 450ms -> liked
        host.Click(host.FindBySlot("arc-gesture-onboarding-next")!);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        var tapPt = new Point(sr.Center.X, sr.Center.Y);
        host.PointerDown(tapPt);
        host.PointerUp(tapPt);
        host.AdvanceClock(120);
        host.PointerDown(tapPt);
        host.PointerUp(tapPt);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Contains("double-tap", completedSteps);
        Assert.True(onboarding.Simulation.CurrentTapLiked);

        // 4. Next -> Pull to refresh downward -> spins 680ms -> refreshes
        host.Click(host.FindBySlot("arc-gesture-onboarding-next")!);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        var pullStart = new Point(sr.Center.X, sr.Top + sr.Height * 0.28f);
        host.PointerDown(pullStart);
        host.AdvanceClock(16);
        host.PointerMove(new Point(pullStart.X, pullStart.Y + 60f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(pullStart.X, pullStart.Y + 195f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(pullStart.X, pullStart.Y + 195f));
        for (int i = 0; i < 60; i++) host.AdvanceClock(16); // > 680ms refresh duration

        Assert.Contains("pull-to-refresh", completedSteps);
        Assert.True(onboarding.Simulation.CurrentPullRefreshed);
        Assert.Equal(4, completedSteps.Count);

        // 5. Click Finish -> Summary celebration -> Replay resets everything
        host.Click(host.FindBySlot("arc-gesture-onboarding-next")!);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(tourCompleted);
        Assert.Equal("true", host.FindBySlot("arc-gesture-onboarding")!.GetAttribute("data-completed"));
        Assert.NotNull(host.FindBySlot("arc-gesture-onboarding-summary-emblem"));

        var replayBtn = host.FindBySlot("arc-gesture-onboarding-replay");
        Assert.NotNull(replayBtn);
        host.Click(replayBtn!);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal("false", host.FindBySlot("arc-gesture-onboarding")!.GetAttribute("data-completed"));
        Assert.Equal("0", host.FindBySlot("arc-gesture-onboarding")!.GetAttribute("data-index"));
        Assert.False(onboarding.Simulation.CurrentSwipeArchived);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedMotion_FreezesCoachAtKeyPose_AndSnapsCompletionsImmediately()
    {
        using var host = new SpecialTestHost(width: 900f, height: 640f);
        GestureOnboarding? onboarding = null;
        int completedCount = 0;

        host.Mount(new GestureOnboarding
        {
            MotionLevel = ArcMotionLevel.Reduced,
            AutoAdvance = false,
            OnReady = inst => onboarding = inst,
            OnStepCompleted = (_, _) => completedCount++,
        });

        Assert.NotNull(onboarding);
        var expectedKey = GestureOnboardingCoach.SampleCoach(GestureKind.Swipe, GestureOnboardingCoach.KeyPoseTime(GestureKind.Swipe));
        Assert.Equal(expectedKey.X, onboarding!.Simulation.ActiveCoachPose.X, 3);
        Assert.Equal(expectedKey.SwipeOffset, onboarding.Simulation.ActiveCoachPose.SwipeOffset, 3);

        // Advancing clock keeps coach frozen at canonical key pose
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(expectedKey.X, onboarding.Simulation.ActiveCoachPose.X, 3);

        // Keyboard completion still works and snaps immediately
        var stage = host.FindBySlot("arc-gesture-onboarding-stage")!;
        stage.Focus();
        host.KeyDown(stage, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(1, completedCount);
        Assert.True(onboarding.Simulation.CurrentSwipeArchived);
        Assert.Equal(-440.0, onboarding.Simulation.CurrentSwipeOffset, 3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CompactMode_SwitchesToStackedLayoutAndDotIndicators()
    {
        using var host = new SpecialTestHost(width: 440f, height: 760f);
        host.Mount(new GestureOnboarding());

        var root = host.FindBySlot("arc-gesture-onboarding")!;
        Assert.Equal("true", root.GetAttribute("data-compact"));
        var steps = host.FindAllBySlot("arc-gesture-onboarding-step");
        Assert.Equal(4, steps.Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GestureOnboarding_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Wide 820px carousel on Slide 1 mid-coach swipe (showing glassy hand, trail, ripple, Inbox + Archive reveal!)
        GestureOnboarding? defaultInst = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "GestureOnboarding_default.png"),
            width: 880f,
            height: 460f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Children =
                [
                    new GestureOnboarding
                    {
                        OnReady = inst => defaultInst = inst,
                    },
                ],
            },
            interact: (_, _, runFrame) =>
            {
                defaultInst?.StepSimulation(GestureOnboardingCoach.KeyPoseTime(GestureKind.Swipe));
                runFrame();
            });

        // 2. Interactive Light state: 2x2 showcase of active live states:
        //    Top-Left: Press & Hold peek preview open with Quick Menu + floating Done pill
        //    Top-Right: Double Tap mid-heart burst with sparkle dots & liked footer
        //    Bottom-Left: Pull to Refresh mid-pull / armed with spinning ring & coach trail
        //    Bottom-Right: Compact stacked mode on Pull to Refresh after refresh (new Deploy row!)
        GestureOnboarding? holdInst = null;
        GestureOnboarding? tapInst = null;
        GestureOnboarding? pullInst = null;
        GestureOnboarding? compactInst = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "GestureOnboarding_interactive.png"),
            width: 1320f,
            height: 1080f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "grid h-full w-full items-center justify-items-center bg-background p-6",
                Style = "grid-template-columns:1fr 1fr;gap:20px;",
                Children =
                [
                    new GestureOnboarding
                    {
                        CurrentIndex = 1,
                        AutoAdvance = false,
                        AccentColor = Color.FromRgb(0x2E, 0x6F, 0xE8),
                        OnReady = inst => holdInst = inst,
                    },
                    new GestureOnboarding
                    {
                        CurrentIndex = 2,
                        AutoAdvance = false,
                        AccentColor = Color.FromRgb(0xE0, 0x53, 0x3D),
                        OnReady = inst => tapInst = inst,
                    },
                    new GestureOnboarding
                    {
                        CurrentIndex = 3,
                        AutoAdvance = false,
                        AccentColor = Color.FromRgb(0x0F, 0x9D, 0x7A),
                        OnReady = inst => pullInst = inst,
                    },
                    new GestureOnboarding
                    {
                        Compact = true,
                        CurrentIndex = 3,
                        AutoAdvance = false,
                        Style = "max-width:340px;",
                        OnReady = inst => compactInst = inst,
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Top-left: complete Press & Hold and let peek spring settle open
                holdInst?.CompleteCurrentStep();
                // Top-right: trigger Double Tap heart burst
                tapInst?.CompleteCurrentStep();
                // Bottom-right: complete Pull to Refresh so "Deploy #412 succeeded" New row is visible
                compactInst?.CompleteCurrentStep();
                runFrame();

                // Advance clock 240ms so CSS color transitions on primary Next button settle cleanly
                clock.Advance(TimeSpan.FromMilliseconds(240));
                runFrame();

                // Fine-tune exact animation timestamps for crisp mid-action visual capture
                holdInst?.StepSimulation(0.8);
                // Re-trigger Double Tap heart burst so it's captured right at peak spring pop with 6 sparkle dots!
                tapInst?.Simulation.TriggerCurrentStepSuccess(fullMotion: true);
                tapInst?.StepSimulation(0.16);
                // Bottom-left: advance Pull to Refresh coach right to armed key pose
                pullInst?.StepSimulation(GestureOnboardingCoach.KeyPoseTime(GestureKind.PullToRefresh));
                // Bottom-right: finish refresh spin & slide in "Deploy #412 succeeded"
                compactInst?.StepSimulation(1.1);
                runFrame();
            });

        // 3. Dark theme state: Wide Slide 2 (Press & Hold mid-coach ring fill) + Completed 4/4 Summary Celebration
        GestureOnboarding? darkHoldInst = null;
        GestureOnboarding? darkSummaryInst = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "GestureOnboarding_dark.png"),
            width: 880f,
            height: 860f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-6 gap-5",
                Children =
                [
                    new GestureOnboarding
                    {
                        CurrentIndex = 1,
                        AutoAdvance = false,
                        OnReady = inst => darkHoldInst = inst,
                    },
                    new GestureOnboarding
                    {
                        AutoAdvance = false,
                        OnReady = inst => darkSummaryInst = inst,
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                darkHoldInst?.StepSimulation(GestureOnboardingCoach.KeyPoseTime(GestureKind.PressAndHold));
                if (darkSummaryInst is not null)
                {
                    for (int s = 0; s < 4; s++)
                    {
                        darkSummaryInst.GoTo(s);
                        darkSummaryInst.CompleteCurrentStep();
                    }
                    darkSummaryInst.Next(); // enters Summary celebration with 4 of 4 practiced!
                    runFrame();
                    clock.Advance(TimeSpan.FromMilliseconds(450));
                    darkSummaryInst.StepSimulation(0.8);
                }
                runFrame();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "GestureOnboarding_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GestureOnboarding_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GestureOnboarding_dark.png")));
    }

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
