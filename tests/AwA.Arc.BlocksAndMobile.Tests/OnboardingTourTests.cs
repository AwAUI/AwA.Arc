using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class OnboardingTourTests
{
    [Theory]
    [InlineData(1200f, 760f, false, false, false)]
    [InlineData(1200f, 760f, true, false, false)]
    [InlineData(680f, 700f, false, true, false)]
    [InlineData(680f, 700f, true, true, false)]
    [InlineData(480f, 700f, false, true, true)]
    [InlineData(480f, 700f, true, true, true)]
    public void RendersCleanly_AcrossViewportsAndThemes_WithResponsiveBreakpointsAndVisibleTargets(
        float width,
        float height,
        bool darkMode,
        bool expectSidebarHidden,
        bool expectCompactHeader)
    {
        using var host = new BlocksAndMobileHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            Appearance = darkMode ? ArcAppearance.Dark : ArcAppearance.Light,
        });

        var tour = new OnboardingTour();
        host.Mount(tour);
        AdvanceFrames(host, 4);

        var root = host.FindBySlot("arc-block-onboarding-tour");
        Assert.NotNull(root);
        Assert.Equal(expectSidebarHidden ? "true" : "false", root!.GetAttribute("data-sidebar-hidden"));
        Assert.Equal(expectCompactHeader ? "true" : "false", root.GetAttribute("data-compact-header"));

        var sidebar = host.FindBySlot("arc-onboarding-tour-sidebar");
        if (expectSidebarHidden)
        {
            Assert.Null(sidebar);
        }
        else
        {
            Assert.NotNull(sidebar);
        }

        // Every data-tour target remains mounted & visible at desktop, tablet, and compact widths
        foreach (string target in new[] { "create", "invite", "connect", "filter" })
        {
            var targetEl = host.FindAll(e => string.Equals(e.GetAttribute("data-tour"), target, StringComparison.Ordinal)).FirstOrDefault();
            Assert.NotNull(targetEl);
            var rect = targetEl!.GetBoundingClientRect();
            Assert.True(rect.Width > 16f && rect.Height > 16f, $"Target '{target}' should have visible bounds at {width}x{height}, got {rect}");
        }

        // Single morphing shell starts in Card region mode and fits within the frame
        var shell = host.FindBySlot("arc-onboarding-tour-shell");
        Assert.NotNull(shell);
        Assert.Equal("card", shell!.GetAttribute("data-shell-mode"));
        Assert.Equal("region", shell.GetAttribute("role"));
        var shellRect = shell.GetBoundingClientRect();
        Assert.True(shellRect.Width > 180f && shellRect.Width <= width, $"Shell width {shellRect.Width} out of bounds for viewport {width}");

        // Renders rich pixels in both light and dark themes
        var clearBg = darkMode ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(clearBg);
        int nonBg = BlocksAndMobileHost.CountNonColorPixels(bmp, clearBg);
        Assert.True(nonBg > 4000, $"Expected rich visual rendering at {width}x{height} (dark={darkMode}), got {nonBg} non-bg pixels");
    }

    [Fact]
    public void StartTour_EntersNonModalDialog_FocusesPrimaryButton_MorphsShellAndClosesIris_WithZeroRebuildFlight()
    {
        using var host = new BlocksAndMobileHost(width: 1200f, height: 760f);
        var tour = new OnboardingTour();
        host.Mount(tour);
        AdvanceFrames(host, 4);

        var cardRectBefore = tour.CurrentShellRect;
        Assert.Equal(TourShellMode.Card, tour.CurrentMode);
        Assert.False(tour.IsAnimationLoopActive);

        // Start tour from checklist CTA
        var cta = host.FindBySlot("arc-onboarding-tour-cta");
        Assert.NotNull(cta);
        Assert.Contains("Start tour", cta!.TextContent, StringComparison.OrdinalIgnoreCase);
        host.Click(cta);

        Assert.Equal(TourShellMode.Tour, tour.CurrentMode);
        Assert.Equal("create", tour.ActiveStepId);
        Assert.True(tour.IsAnimationLoopActive);

        var shell = host.FindBySlot("arc-onboarding-tour-shell");
        Assert.NotNull(shell);
        Assert.Equal("tour", shell!.GetAttribute("data-shell-mode"));
        Assert.Equal("dialog", shell.GetAttribute("role"));
        Assert.Equal("false", shell.GetAttribute("aria-modal"));

        // Focus moves to the primary tooltip button when the tour starts
        var primaryBtn = host.FindBySlot("arc-onboarding-tour-primary");
        Assert.NotNull(primaryBtn);
        Assert.Same(primaryBtn, host.Root.FocusManager.FocusedElement);

        // Polite live region announces the active step
        var announcer = host.FindBySlot("arc-block-announcer");
        Assert.NotNull(announcer);
        Assert.Equal("status", announcer!.GetAttribute("role"));
        Assert.Equal("polite", announcer.GetAttribute("aria-live"));
        Assert.Contains("Create your first project", announcer.TextContent, StringComparison.OrdinalIgnoreCase);

        // Verify 60Hz spring flight morphs shell & closes iris with ZERO DOM rebuilds
        int buildsDuringFlight = tour.BuildCount;
        int ticksBefore = tour.FrameTickCount;
        AdvanceFrames(host, 45);
        Assert.Equal(buildsDuringFlight, tour.BuildCount);
        Assert.True(tour.FrameTickCount > ticksBefore);

        // Let spring settle completely -> zero idle timers!
        AdvanceFrames(host, 90);
        Assert.False(tour.IsAnimationLoopActive);
        Assert.True(tour.CurrentScrimOpacity > 0.95f);

        // Shell moved from bottom-right corner card toward the top-right New project target
        var tooltipRectAfter = tour.CurrentShellRect;
        Assert.True(tooltipRectAfter.Top < cardRectBefore.Top - 50f,
            $"Expected tooltip ({tooltipRectAfter.Top}) to fly upward from card ({cardRectBefore.Top})");

        // Renders spotlight + tooltip cleanly
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void PerformingRealTargetControls_CompletesSteps_FiresOnProgress_ShowsDoneFeedback_AndAdvancesThroughFinish()
    {
        using var host = new BlocksAndMobileHost(width: 1200f, height: 760f);
        var progressHistory = new List<IReadOnlyList<string>>();

        var tour = new OnboardingTour
        {
            OnProgress = ids => progressHistory.Add(ids.ToArray()),
        };
        host.Mount(tour);
        AdvanceFrames(host, 4);

        // Start tour (step 1: "create")
        host.Click(host.FindBySlot("arc-onboarding-tour-cta")!);
        AdvanceFrames(host, 60);
        Assert.Equal("create", tour.ActiveStepId);

        // Click the REAL highlighted [data-tour="create"] button directly through the spotlight cutout!
        var createTarget = host.FindBySlot("arc-onboarding-tour-target-create");
        Assert.NotNull(createTarget);
        host.Click(createTarget!);

        // Immediately completes step, fires OnProgress, shows "Done" feedback in tooltip
        Assert.Single(progressHistory);
        Assert.Equal(["create"], progressHistory[0]);
        Assert.Equal("done", host.FindBySlot("arc-onboarding-tour-shell")!.GetAttribute("data-step-feedback"));

        // After brief feedback beat (~600ms), tour automatically flies to step 2 ("invite")
        AdvanceFrames(host, 45);
        Assert.Equal(TourShellMode.Tour, tour.CurrentMode);
        Assert.Equal("invite", tour.ActiveStepId);
        AdvanceFrames(host, 60);

        // Step 2: click real Invite button
        host.Click(host.FindBySlot("arc-onboarding-tour-target-invite")!);
        Assert.Equal(2, progressHistory.Count);
        Assert.Equal(["create", "invite"], progressHistory[1]);
        AdvanceFrames(host, 45);
        Assert.Equal("connect", tour.ActiveStepId);
        AdvanceFrames(host, 60);

        // Step 3: click real Connect repo button
        host.Click(host.FindBySlot("arc-onboarding-tour-target-connect")!);
        Assert.Equal(3, progressHistory.Count);
        Assert.Equal(["create", "invite", "connect"], progressHistory[2]);
        AdvanceFrames(host, 45);
        Assert.Equal("filter", tour.ActiveStepId);
        AdvanceFrames(host, 60);

        // Step 4: click real Status filter button -> finishes all steps and returns to celebration Card!
        host.Click(host.FindBySlot("arc-onboarding-tour-target-filter")!);
        Assert.Equal(4, progressHistory.Count);
        Assert.Equal(["create", "invite", "connect", "filter"], progressHistory[3]);

        AdvanceFrames(host, 120);
        Assert.Equal(TourShellMode.Card, tour.CurrentMode);
        Assert.Equal("true", host.FindBySlot("arc-block-onboarding-tour")!.GetAttribute("data-complete"));
        Assert.True(tour.CurrentScrimOpacity < 0.01f);
        Assert.NotNull(host.FindBySlot("arc-onboarding-tour-reset"));
        Assert.False(tour.IsAnimationLoopActive);
    }

    [Fact]
    public void SkipButton_And_EscapeKey_ReturnToChecklistWithResume_And_InvokeOnSkip()
    {
        using var host = new BlocksAndMobileHost(width: 1200f, height: 760f);
        var skippedIds = new List<string>();

        var tour = new OnboardingTour
        {
            OnSkip = id => skippedIds.Add(id),
        };
        host.Mount(tour);
        AdvanceFrames(host, 4);

        // Jump directly to step "invite" via "Show me" link
        var showMeInvite = host.FindAllBySlot("arc-onboarding-tour-show-me")
            .FirstOrDefault(e => string.Equals(e.GetAttribute("data-step-id"), "invite", StringComparison.Ordinal));
        Assert.NotNull(showMeInvite);
        host.Click(showMeInvite!);
        AdvanceFrames(host, 30);
        Assert.Equal(TourShellMode.Tour, tour.CurrentMode);
        Assert.Equal("invite", tour.ActiveStepId);

        // 1. Click Skip button -> returns to Card with Resume CTA & fires OnSkip("invite")
        var skipBtn = host.FindBySlot("arc-onboarding-tour-skip");
        Assert.NotNull(skipBtn);
        host.Click(skipBtn!);
        AdvanceFrames(host, 60);

        Assert.Equal(TourShellMode.Card, tour.CurrentMode);
        Assert.Equal(["invite"], skippedIds);
        Assert.True(tour.HasSkipped);
        var resumeBtn = host.FindBySlot("arc-onboarding-tour-cta");
        Assert.NotNull(resumeBtn);
        Assert.Contains("Resume", resumeBtn!.TextContent, StringComparison.OrdinalIgnoreCase);

        // Clicking Resume picks up right where they left off ("invite")
        host.Click(resumeBtn);
        AdvanceFrames(host, 30);
        Assert.Equal(TourShellMode.Tour, tour.CurrentMode);
        Assert.Equal("invite", tour.ActiveStepId);

        // 2. Press Escape key -> skips tour and returns to checklist with Resume & fires OnSkip("invite")
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            PhysicalKey.Escape,
            KeyModifiers.None,
            false,
            0,
            host.Clock.Now,
            "Escape"));
        host.Frame();
        AdvanceFrames(host, 80);

        Assert.Equal(TourShellMode.Card, tour.CurrentMode);
        Assert.Equal(["invite", "invite"], skippedIds);
        Assert.Contains("Resume", host.FindBySlot("arc-onboarding-tour-cta")!.TextContent, StringComparison.OrdinalIgnoreCase);
        Assert.True(tour.CurrentScrimOpacity < 0.01f);
        Assert.False(tour.IsAnimationLoopActive);
    }

    [Fact]
    public void MinimizeAndExpandPill_MorphsSingleShellBetweenCardAndCompactPill()
    {
        using var host = new BlocksAndMobileHost(width: 1200f, height: 760f);
        var tour = new OnboardingTour();
        host.Mount(tour);
        AdvanceFrames(host, 4);

        var cardRect = tour.CurrentShellRect;
        Assert.Equal(TourShellMode.Card, tour.CurrentMode);

        // Minimize to floating pill
        var minBtn = host.FindBySlot("arc-onboarding-tour-minimize");
        Assert.NotNull(minBtn);
        host.Click(minBtn!);

        Assert.Equal(TourShellMode.Minimized, tour.CurrentMode);
        Assert.Equal("minimized", host.FindBySlot("arc-onboarding-tour-shell")!.GetAttribute("data-shell-mode"));

        AdvanceFrames(host, 90);
        Assert.False(tour.IsAnimationLoopActive);
        var pillRect = tour.CurrentShellRect;
        Assert.True(pillRect.Width < cardRect.Width - 60f, $"Pill width {pillRect.Width} should shrink from card width {cardRect.Width}");
        Assert.True(pillRect.Height < cardRect.Height - 60f, $"Pill height {pillRect.Height} should shrink from card height {cardRect.Height}");

        // Expand pill back to checklist card
        var pillBtn = host.FindBySlot("arc-onboarding-tour-pill");
        Assert.NotNull(pillBtn);
        host.Click(pillBtn!);

        Assert.Equal(TourShellMode.Card, tour.CurrentMode);
        AdvanceFrames(host, 90);
        Assert.False(tour.IsAnimationLoopActive);
        Assert.NotNull(host.FindBySlot("arc-onboarding-tour-cta"));
    }

    [Fact]
    public void DefaultCompleted_SeedsProgressWithoutAW1005_AndStartsAtFirstOpenStep()
    {
        using var host = new BlocksAndMobileHost(width: 1200f, height: 760f);
        var customSteps = new TourStep[]
        {
            new("create", "Create workspace", "Set up your space.", "create", Done: true),
            new("invite", "Invite team", "Add collaborators.", "invite"),
            new("connect", "Connect Git", "Sync deployments.", "connect"),
            new("filter", "Filter views", "Focus on active work.", "filter"),
        };

        var tour = new OnboardingTour
        {
            Steps = customSteps,
            DefaultCompleted = ["invite"],
        };
        host.Mount(tour);
        AdvanceFrames(host, 4);

        // Both step.Done ("create") and DefaultCompleted ("invite") are seeded immediately
        var root = host.FindBySlot("arc-block-onboarding-tour");
        Assert.NotNull(root);
        Assert.Equal("2", root!.GetAttribute("data-completed-count"));
        Assert.Equal(["create", "invite"], tour.CurrentCompletedIds);

        // Starting the tour automatically targets the first incomplete step ("connect")
        host.Click(host.FindBySlot("arc-onboarding-tour-cta")!);
        AdvanceFrames(host, 30);
        Assert.Equal(TourShellMode.Tour, tour.CurrentMode);
        Assert.Equal("connect", tour.ActiveStepId);
    }

    [Fact]
    public void ReducedAndOffMotion_JumpShellAndSpotlightImmediately()
    {
        // 1. Reduced motion: shell & iris jump immediately into target geometry, keeping only short fade
        using (var host = new BlocksAndMobileHost(width: 1200f, height: 760f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var tour = new OnboardingTour();
            host.Mount(tour);
            AdvanceFrames(host, 2);

            var cardTop = tour.CurrentShellRect.Top;
            host.Click(host.FindBySlot("arc-onboarding-tour-cta")!);

            // Immediately snapped to tooltip position (no multi-frame spring travel needed)
            Assert.Equal(TourShellMode.Tour, tour.CurrentMode);
            Assert.True(tour.CurrentShellRect.Top < cardTop - 50f,
                "Reduced motion should jump shell immediately into tooltip position");

            // Short fade completes within ~250ms (16 frames)
            AdvanceFrames(host, 18);
            Assert.False(tour.IsAnimationLoopActive);
            Assert.True(tour.CurrentScrimOpacity > 0.98f);
        }

        // 2. Off motion: jumps shell, iris, scrim, AND advances steps immediately with zero animation loop
        using (var host = new BlocksAndMobileHost(width: 1200f, height: 760f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var progress = new List<IReadOnlyList<string>>();
            var tour = new OnboardingTour { OnProgress = ids => progress.Add(ids.ToArray()) };
            host.Mount(tour);

            int ticksBefore = tour.FrameTickCount;
            host.Click(host.FindBySlot("arc-onboarding-tour-cta")!);

            Assert.Equal(TourShellMode.Tour, tour.CurrentMode);
            Assert.Equal("create", tour.ActiveStepId);
            Assert.False(tour.IsAnimationLoopActive);
            Assert.Equal(1f, tour.CurrentScrimOpacity, precision: 2);
            Assert.Equal(ticksBefore, tour.FrameTickCount);

            // Completing real target advances immediately with motion Off
            host.Click(host.FindBySlot("arc-onboarding-tour-target-create")!);
            Assert.Single(progress);
            Assert.Equal("invite", tour.ActiveStepId);
            Assert.False(tour.IsAnimationLoopActive);
        }
    }

    [Fact]
    public void TooltipPlacement_FlipsAboveWhenNoRoomBelow_AndClampsToFrameEdges()
    {
        var frame = new Size(480f, 600f);

        // Target near bottom-right corner -> flips above target and clamps horizontally inside frame
        var bottomRightTarget = new Rect(400f, 520f, 64f, 36f);
        var flipped = OnboardingTourMotionEngine.ComputeTooltipPlacement(bottomRightTarget, frame, 180f);
        Assert.True(flipped.PlacedAbove);
        Assert.True(flipped.Y + flipped.Height <= bottomRightTarget.Top);
        Assert.True(flipped.X >= OnboardingTourMotionEngine.CompactEdgePadding);
        Assert.True(flipped.X + flipped.Width <= frame.Width - OnboardingTourMotionEngine.CompactEdgePadding + 0.5f);

        // Target near top-left corner -> stays below target and clamps left edge cleanly
        var topLeftTarget = new Rect(8f, 24f, 60f, 32f);
        var below = OnboardingTourMotionEngine.ComputeTooltipPlacement(topLeftTarget, frame, 180f);
        Assert.False(below.PlacedAbove);
        Assert.True(below.Y >= topLeftTarget.Bottom);
        Assert.True(below.X >= OnboardingTourMotionEngine.CompactEdgePadding);
    }

    private static void AdvanceFrames(BlocksAndMobileHost host, int count)
    {
        for (int i = 0; i < count; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }
}
