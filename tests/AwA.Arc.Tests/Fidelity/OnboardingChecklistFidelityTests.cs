using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class OnboardingChecklistFidelityTests
{
    private static OnboardingStep[] CreateSteps() =>
    [
        new("account", "Create workspace", "Pick a name and region.", ActionLabel: "Create", EstimatedTime: "1 min"),
        new("domain", "Connect domain", "Point DNS to AwAUI edge.", ActionLabel: "Verify DNS", EstimatedTime: "2 min"),
        new("team", "Invite team", "Add maintainers and reviewers.", ActionLabel: "Invite", EstimatedTime: "1 min"),
        new("ship", "Deploy snapshot", "Push your first production build.", ActionLabel: "Deploy", EstimatedTime: "3 min"),
    ];

    [Fact]
    public void InitialState_AutoExpandsFirstIncomplete_And_LazilySkipsClosedPanels()
    {
        using var host = new ArcTestHost(width: 520f, height: 480f);
        OnboardingChecklist? checklist = null;

        host.Mount(new OnboardingChecklist
        {
            Title = "Get started",
            MotionLevel = ArcMotionLevel.Off,
            Steps =
            [
                new("s1", "Already done", "Hidden in completed group", Completed: true, ActionLabel: "No-op"),
                new("s2", "Next up", "Expanded by default", Completed: false, ActionLabel: "Continue"),
                new("s3", "Later", "Collapsed until clicked", Completed: false, ActionLabel: "Later"),
            ],
            OnReady = c => checklist = c,
        });

        Assert.NotNull(checklist);
        Assert.Equal("s2", checklist!.ExpandedStepId);
        Assert.False(checklist.IsComplete);
        Assert.False(checklist.IsCompletedGroupOpen);

        // Lazy subtrees: only s2's panel is mounted (1 panel), completed rows NOT mounted while group is closed
        Assert.Single(host.FindAllBySlot("arc-onboarding-step-panel"));
        Assert.Empty(host.FindAllBySlot("arc-onboarding-completed-item"));
        Assert.NotNull(host.FindBySlot("arc-onboarding-completed-toggle"));
    }

    [Fact]
    public void Check_SettlesIntoCompletedGroup_AutoAdvances_And_ReopensFromCompletedGroup()
    {
        using var host = new ArcTestHost(width: 520f, height: 520f);
        OnboardingChecklist? checklist = null;
        IReadOnlyList<string>? lastCompleted = null;

        host.Mount(new OnboardingChecklist
        {
            Title = "Setup",
            DoneTitle = "All done!",
            MotionLevel = ArcMotionLevel.Full,
            SettleDelayMs = 720,
            Steps = CreateSteps(),
            CompletedChanged = done => lastCompleted = done,
            OnReady = c => checklist = c,
        });

        Assert.NotNull(checklist);
        Assert.Equal("account", checklist!.ExpandedStepId);

        // Check first step -> stays in open list (settling) and auto-expands "domain"
        var checks = host.FindAllBySlot("arc-onboarding-step-check");
        Assert.Equal(4, checks.Count);
        host.Click(checks[0]);

        Assert.Equal("domain", checklist.ExpandedStepId);
        Assert.Equal(["account"], lastCompleted);
        Assert.Equal(1, checklist.PendingSettleCount);
        Assert.Empty(host.FindAllBySlot("arc-onboarding-completed-toggle"));

        // Advance clock past 720ms settle window -> folds into completed group
        for (int i = 0; i < 55; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.Equal(0, checklist.PendingSettleCount);
        var groupToggle = host.FindBySlot("arc-onboarding-completed-toggle");
        Assert.NotNull(groupToggle);
        Assert.Equal(3, host.FindAllBySlot("arc-onboarding-step").Count);
        Assert.Empty(host.FindAllBySlot("arc-onboarding-completed-item"));

        // Open completed group -> completed row mounts lazily
        host.Click(groupToggle!);
        Assert.True(checklist.IsCompletedGroupOpen);
        var completedItems = host.FindAllBySlot("arc-onboarding-completed-item");
        Assert.Single(completedItems);

        // Reopen from completed group -> returns to open list, expands, and closes empty group
        var reopenCheck = completedItems[0].FindFirstDescendant(e => e.GetAttribute("data-slot") == "arc-onboarding-step-check");
        Assert.NotNull(reopenCheck);
        host.Click(reopenCheck!);

        Assert.Empty(lastCompleted!);
        Assert.Equal("account", checklist.ExpandedStepId);
        Assert.False(checklist.IsCompletedGroupOpen);
        Assert.Null(host.FindBySlot("arc-onboarding-completed-toggle"));
    }

    [Fact]
    public void AsyncStepAction_ShowsPending_RecoversFromError_And_CompletesOnRetry()
    {
        using var host = new ArcTestHost(width: 520f, height: 480f);
        OnboardingChecklist? checklist = null;
        int attempts = 0;
        TaskCompletionSource? gate = null;

        host.Mount(new OnboardingChecklist
        {
            Title = "Async setup",
            MotionLevel = ArcMotionLevel.Off,
            Steps =
            [
                new("dns", "Verify DNS", "Check records", ActionLabel: "Verify")
                {
                    AsyncAction = async () =>
                    {
                        attempts++;
                        if (gate is not null)
                        {
                            await gate.Task;
                        }
                        if (attempts == 1)
                        {
                            throw new InvalidOperationException("DNS timeout");
                        }
                    },
                },
            ],
            OnReady = c => checklist = c,
        });

        Assert.NotNull(checklist);

        // Attempt 1: throws -> surfaces inline error alert and keeps step open
        host.Click(host.FindBySlot("arc-onboarding-step-action")!);
        host.Frame();
        var err = host.FindBySlot("arc-onboarding-step-error");
        Assert.NotNull(err);
        Assert.Contains("DNS timeout", err!.TextContent);
        Assert.False(checklist!.IsComplete);

        // Attempt 2: pending while awaiting gate, then completes on resolve
        gate = new TaskCompletionSource();
        host.Click(host.FindBySlot("arc-onboarding-step-action")!);
        host.Frame();
        Assert.Equal("true", host.FindBySlot("arc-onboarding-step-action")?.GetAttribute("data-pending"));

        gate.SetResult();
        host.Frame();
        Assert.True(checklist.IsComplete);
        Assert.NotNull(host.FindBySlot("arc-onboarding-complete-banner"));
    }

    [Fact]
    public void KeyboardNavigation_WalksOpenStepTitles_WithArrowsHomeEnd()
    {
        using var host = new ArcTestHost(width: 520f, height: 480f);

        host.Mount(new OnboardingChecklist
        {
            Title = "Keyboard test",
            MotionLevel = ArcMotionLevel.Off,
            Steps = CreateSteps(),
        });

        var titles = host.FindAllBySlot("arc-onboarding-step-title");
        Assert.Equal(4, titles.Count);

        titles[0].Focus();
        host.Frame();
        Assert.Same(titles[0], host.Focused);

        host.KeyDown(titles[0], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(titles[1], host.Focused);

        host.KeyDown(titles[1], PhysicalKey.End, "End");
        Assert.Same(titles[3], host.Focused);

        host.KeyDown(titles[3], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(titles[0], host.Focused);

        host.KeyDown(titles[0], PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Same(titles[3], host.Focused);

        host.KeyDown(titles[3], PhysicalKey.Home, "Home");
        Assert.Same(titles[0], host.Focused);
    }

    [Fact]
    public void Collapse_Dismiss_And_NarrowResponsiveMode_Work()
    {
        using var host = new ArcTestHost(width: 340f, height: 480f);
        bool? lastHidden = null;
        bool dismissed = false;

        host.Mount(new OnboardingChecklist
        {
            Title = "Narrow card",
            Dismissible = true,
            MotionLevel = ArcMotionLevel.Off,
            Steps = CreateSteps(),
            HiddenChanged = h => lastHidden = h,
            OnDismiss = () => dismissed = true,
        });

        host.Frame();
        var root = host.FindBySlot("arc-onboarding-checklist")!;
        Assert.Equal("true", root.GetAttribute("data-narrow"));

        // Hide body -> lazy: open list is unmounted
        host.Click(host.FindBySlot("arc-onboarding-toggle")!);
        Assert.True(lastHidden);
        Assert.Equal("true", root.GetAttribute("data-collapsed"));
        Assert.Null(host.FindBySlot("arc-onboarding-open-list"));

        // Show body again
        host.Click(host.FindBySlot("arc-onboarding-toggle")!);
        Assert.False(lastHidden);
        Assert.NotNull(host.FindBySlot("arc-onboarding-open-list"));

        // Dismiss
        host.Click(host.FindBySlot("arc-onboarding-dismiss")!);
        Assert.True(dismissed);
        Assert.Null(host.FindBySlot("arc-onboarding-checklist"));
    }

    [Fact]
    public void ExtremePerf_RingAndTickAnimation_ZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new ArcTestHost(width: 520f, height: 480f);
        OnboardingChecklist? checklist = null;

        host.Mount(new OnboardingChecklist
        {
            Title = "Perf test",
            MotionLevel = ArcMotionLevel.Full,
            SettleDelayMs = 0, // immediate settle so only ring + tick + rolling count animate
            Steps =
            [
                new("s1", "Only step", "Completing triggers ring sweep + tick draw."),
            ],
            OnReady = c => checklist = c,
        });

        Assert.NotNull(checklist);
        // Idle at mount -> zero idle timers!
        Assert.False(checklist!.IsAnimationLoopActive);
        int idleTicksBefore = checklist.FrameTickCount;
        for (int i = 0; i < 20; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicksBefore, checklist.FrameTickCount);

        // Complete step -> starts spring animation
        checklist.CompleteStep("s1");
        host.Frame();
        Assert.True(checklist.IsComplete);
        Assert.True(checklist.IsAnimationLoopActive);

        int buildsAfterCheck = checklist.BuildCount;
        int paintsBefore = checklist.RingPaintCount;

        // Drive 60 animation frames -> ZERO DOM rebuilds while ring & tick animate on retained DrawingSurface!
        for (int i = 0; i < 60; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.Equal(buildsAfterCheck, checklist.BuildCount);
        Assert.True(checklist.RingPaintCount > paintsBefore);

        // Once animation settles -> loop auto-stops (zero idle timers!)
        for (int i = 0; i < 60; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(checklist.IsAnimationLoopActive);
    }

    [Fact]
    public void RendersCrispPixels_InLightAndDarkThemes()
    {
        foreach (var dark in new[] { false, true })
        {
            using var host = new ArcTestHost(width: 520f, height: 480f, resetTheme: false);
            ArcThemeManager.ApplyToRoot(host.Root, ArcThemeState.Default with { Appearance = dark ? ArcAppearance.Dark : ArcAppearance.Light });

            host.Mount(new OnboardingChecklist
            {
                Title = "Workspace launch",
                MotionLevel = ArcMotionLevel.Off,
                Steps =
                [
                    new("s1", "Choose theme", Completed: true),
                    new("s2", "Verify domain", "Add a TXT record to DNS.", ActionLabel: "Verify DNS", EstimatedTime: "2 min"),
                    new("s3", "Invite team", "Add reviewers.", EstimatedTime: "1 min"),
                ],
            });

            var bg = dark ? Color.Black : Color.White;
            using var bmp = host.RenderBitmap(bg);
            int nonBg = ArcTestHost.CountNonColorPixels(bmp, bg);
            Assert.True(nonBg > 1200, $"Expected rich rendered pixels in {(dark ? "dark" : "light")} theme, got {nonBg}.");
        }
    }
}

internal static class OnboardingChecklistTestExtensions
{
    public static Element? FindFirstDescendant(this Element root, Func<Element, bool> predicate)
    {
        for (int i = 0; i < root.Children.Count; i++)
        {
            var child = root.Children[i];
            if (predicate(child)) return child;
            var nested = child.FindFirstDescendant(predicate);
            if (nested is not null) return nested;
        }
        return null;
    }
}
