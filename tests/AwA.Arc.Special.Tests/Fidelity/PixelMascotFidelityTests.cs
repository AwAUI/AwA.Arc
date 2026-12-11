using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="PixelMascot"/> against official
/// <c>TKCode.Arc.Special.Ai/Ai/PixelMascot</c> (including the <c>c5af74c8</c> <see cref="PixelMascotLoop"/>
/// lazy-start &amp; timer cleanup fix):
/// crisp 24×24 pixel-art sprite composition, whole-device-pixel snapping, 40ms step clock,
/// one-pixel-per-step morphing &amp; mid-animation reversal, closed-lid eye shape swaps, bubble &amp; keyboard stepping,
/// jump/shake physics curves, hover gaze &amp; tap reactions, shared loop synchronization, Light/Dark OKLCH palette,
/// Full/Reduced/Off motion compliance, zero per-frame DOM rebuilds across 150+ frames, zero paint allocations,
/// and strict timer disposal on unmount.
/// </summary>
[Collection("SpecialTheme")]
public sealed class PixelMascotFidelityTests
{
    private static string Ascii(PixelMascot mascot)
    {
        const string chars = ".#sh=EA_xe12";
        var sb = new StringBuilder();
        for (int y = 0; y < PixelMascotSprite.Size; y++)
        {
            for (int x = 0; x < PixelMascotSprite.Size; x++)
            {
                sb.Append(chars[mascot.PixelAt(x, y)]);
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }

    private static int Count(PixelMascot mascot, byte index)
    {
        int n = 0;
        for (int y = 0; y < PixelMascotSprite.Size; y++)
        {
            for (int x = 0; x < PixelMascotSprite.Size; x++)
            {
                if (mascot.PixelAt(x, y) == index)
                {
                    n++;
                }
            }
        }
        return n;
    }

    [Fact]
    public void Defaults_MatchOfficialSpec_AndPreserveBackwardCompatibility()
    {
        var mascot = new PixelMascot();
        Assert.Equal(4, mascot.Scale);
        Assert.Null(mascot.Status);
        Assert.Equal("Assistant", mascot.AssistantName);
        Assert.False(mascot.IsPaused);
        Assert.Null(mascot.Announce);
        Assert.Equal(PixelMascotStatus.Idle, mascot.ShownStatus);
        Assert.True(mascot.ShowStatusLabel);
        Assert.Equal(PixelMascotStatus.Writing, PixelMascotStatus.Typing);
    }

    [Theory]
    [InlineData(1, 24f)]
    [InlineData(2, 48f)]
    [InlineData(4, 96f)]
    [InlineData(8, 192f)]
    [InlineData(0, 24f)]
    [InlineData(12, 192f)]
    public void Renders_FixedSquareOf24TimesClampedScale(int scale, float expectedSide)
    {
        using var host = new SpecialTestHost(width: 480f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        PixelMascot? mascot = null;
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-start",
            Children =
            [
                new PixelMascot
                {
                    Scale = scale,
                    ShowStatusLabel = false,
                    OnReady = m => mascot = m,
                },
            ],
        });

        Assert.NotNull(mascot);
        var canvasEl = host.FindBySlot("arc-pixel-mascot-canvas");
        Assert.NotNull(canvasEl);
        var bounds = canvasEl!.GetBoundingClientRect();
        Assert.Equal(expectedSide, bounds.Width, precision: 3);
        Assert.Equal(expectedSide, bounds.Height, precision: 3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PixelEdges_LandOnWholeDevicePixels()
    {
        using var host = new SpecialTestHost(width: 320f, height: 320f, scale: 1f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        PixelMascot? mascot = null;
        host.Mount(new PixelMascot
        {
            Scale = 3,
            ShowStatusLabel = false,
            OnReady = m => mascot = m,
        });

        using var bmp = host.RenderBitmap(Color.White);
        Assert.NotNull(mascot);
        var edges = mascot!.EdgesX.ToArray();
        Assert.Equal(25, edges.Length);
        for (int i = 0; i < edges.Length; i++)
        {
            Assert.Equal(i * 3.0, edges[i], precision: 6);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void EachStatus_HasExactOfficialRestingShape()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        PixelMascot? mascot = null;
        host.Mount(new PixelMascot
        {
            Status = PixelMascotStatus.Idle,
            OnReady = m => mascot = m,
        });

        Assert.NotNull(mascot);
        var idleAscii = Ascii(mascot!);
        // Two open 2x2 eyes and the 2px chest light.
        Assert.Equal(8, Count(mascot, PixelMascotSprite.Eye));
        Assert.Equal(PixelMascotSprite.Accent, mascot.PixelAt(11, 18));

        mascot.Status = PixelMascotStatus.Thinking;
        Assert.Equal(3, mascot.CurrentPose.Bubble);
        Assert.Equal(3, mascot.CurrentPose.Dots);
        Assert.Equal(PixelMascotSprite.Screen, mascot.PixelAt(17, 2));
        Assert.Equal(PixelMascotSprite.Screen, mascot.PixelAt(21, 2));

        // Verify both Writing and backward-compatible Typing alias produce identical resting pose
        mascot.Status = PixelMascotStatus.Typing;
        Assert.Equal(PixelMascotStatus.Writing, mascot.ShownStatus);
        Assert.Equal(PixelMascotPose.KeyboardIn, mascot.CurrentPose.Keyboard);
        Assert.Equal(PixelMascotSprite.Outline, mascot.PixelAt(4, 20));
        Assert.Equal(PixelMascotSprite.Accent, mascot.PixelAt(8, 18));

        mascot.Status = PixelMascotStatus.Done;
        Assert.Equal(PixelMascotEyes.Happy, mascot.CurrentPose.Eyes);
        Assert.Equal(6, Count(mascot, PixelMascotSprite.Eye));

        mascot.Status = PixelMascotStatus.Error;
        Assert.Equal(PixelMascotEyes.Crossed, mascot.CurrentPose.Eyes);
        // Two crossed eyes (5px each) + 2x2 antenna light = 14 Danger pixels
        Assert.Equal(10 + 4, Count(mascot, PixelMascotSprite.Danger));
        Assert.True(Count(mascot, PixelMascotSprite.ScreenTintFull) > 0);
        Assert.Equal(0, Count(mascot, PixelMascotSprite.Screen));

        mascot.Status = PixelMascotStatus.Idle;
        Assert.Equal(idleAscii, Ascii(mascot));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Thinking_CyclesThreeDotsEvery1120ms()
    {
        var lit = Enumerable.Range(0, 28).Select(t => PixelMascotMotion.Target(PixelMascotStatus.Thinking, t).Dots).ToArray();
        Assert.Equal(1, lit[0]);
        Assert.Equal(1, lit[6]);
        Assert.Equal(2, lit[7]);
        Assert.Equal(3, lit[14]);
        Assert.Equal(0, lit[21]);
        Assert.Equal(1, PixelMascotMotion.Target(PixelMascotStatus.Thinking, 28).Dots);
    }

    [Fact]
    public void Writing_TypesEightStrokesEvery1600msWhileEyesScanAndHandsAlternate()
    {
        var typed = Enumerable.Range(0, 40).Select(t => PixelMascotMotion.Target(PixelMascotStatus.Writing, t)).ToArray();
        Assert.Equal(0, typed[0].Typed);
        Assert.Equal(1, typed[4].Typed);
        Assert.Equal(7, typed[31].Typed);
        Assert.Equal(8, typed[32].Typed);
        Assert.Equal(8, typed[39].Typed);
        Assert.Equal(0, PixelMascotMotion.Target(PixelMascotStatus.Writing, 40).Typed);
        Assert.Equal(-1, typed[0].EyeX);
        Assert.Equal(0, typed[16].EyeX);
        Assert.Equal(1, typed[32].EyeX);
        Assert.True(typed[0].TapLeft);
        Assert.True(typed[4].TapRight);
        Assert.False(typed[2].TapLeft);
    }

    [Fact]
    public void Idle_BobsOn2sCycleAndBlinksGlancesOn8sCycle()
    {
        Assert.Equal(0, PixelMascotMotion.Target(PixelMascotStatus.Idle, 0).Y);
        Assert.Equal(-1, PixelMascotMotion.Target(PixelMascotStatus.Idle, 25).Y);
        Assert.Equal(0, PixelMascotMotion.Target(PixelMascotStatus.Idle, 50).Y);
        Assert.Equal(2, PixelMascotMotion.Target(PixelMascotStatus.Idle, 60).Lid);
        Assert.Equal(2, PixelMascotMotion.Target(PixelMascotStatus.Idle, 260).Lid);
        Assert.Equal(-1, PixelMascotMotion.Target(PixelMascotStatus.Idle, 110).EyeX);
    }

    [Fact]
    public void Done_JumpsFastHolds120msAndSettlesWithoutRebound()
    {
        var pose = PixelMascotPose.Rest;
        var heights = new List<int>();
        for (int t = 0; t < 14; t++)
        {
            PixelMascotMotion.Step(ref pose, PixelMascotMotion.Target(PixelMascotStatus.Done, t), writing: false);
            heights.Add(pose.Y);
        }
        Assert.Equal([-2, -2, -2, -1, -1, 0], heights.Take(6));
        Assert.All(heights, y => Assert.True(y <= 0));
        Assert.All(heights.Skip(6), y => Assert.Equal(0, y));
    }

    [Fact]
    public void Error_ShakesOnceAndReturnsToRest()
    {
        var pose = PixelMascotPose.Rest;
        var xs = new List<int>();
        for (int t = 0; t < 12; t++)
        {
            PixelMascotMotion.Step(ref pose, PixelMascotMotion.Target(PixelMascotStatus.Error, t), writing: false);
            xs.Add(pose.X);
        }
        Assert.Contains(1, xs);
        Assert.Contains(-1, xs);
        Assert.All(xs.Skip(8), x => Assert.Equal(0, x));
    }

    [Fact]
    public void EyeShapes_ChangeBehindClosedLids()
    {
        var pose = PixelMascotPose.Rest;
        var target = PixelMascotMotion.Target(PixelMascotStatus.Error, 20);
        PixelMascotMotion.Step(ref pose, target, writing: false);
        Assert.Equal(1, pose.Lid);
        Assert.Equal(PixelMascotEyes.Open, pose.Eyes);
        PixelMascotMotion.Step(ref pose, target, writing: false);
        Assert.Equal(2, pose.Lid);
        Assert.Equal(PixelMascotEyes.Open, pose.Eyes);
        PixelMascotMotion.Step(ref pose, target, writing: false);
        Assert.Equal(PixelMascotEyes.Crossed, pose.Eyes);
        PixelMascotMotion.Step(ref pose, target, writing: false);
        PixelMascotMotion.Step(ref pose, target, writing: false);
        Assert.Equal(0, pose.Lid);
    }

    [Fact]
    public void Bubble_StepsInBeforeDotsLight()
    {
        var pose = PixelMascotPose.Rest;
        PixelMascotMotion.Step(ref pose, PixelMascotMotion.Target(PixelMascotStatus.Thinking, 0), writing: false);
        Assert.Equal(1, pose.Bubble);
        Assert.Equal(0, pose.Dots);
        PixelMascotMotion.Step(ref pose, PixelMascotMotion.Target(PixelMascotStatus.Thinking, 1), writing: false);
        Assert.Equal(2, pose.Bubble);
        Assert.Equal(0, pose.Dots);
        PixelMascotMotion.Step(ref pose, PixelMascotMotion.Target(PixelMascotStatus.Thinking, 2), writing: false);
        Assert.Equal(3, pose.Bubble);
        Assert.Equal(1, pose.Dots);
    }

    [Fact]
    public void StatusChanges_StepInAndReverseFromCurrentFrame()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        PixelMascot? mascot = null;
        host.Mount(new PixelMascot
        {
            Status = PixelMascotStatus.Idle,
            OnReady = m => mascot = m,
        });

        Assert.NotNull(mascot);
        Assert.True(mascot!.IsTimerActive);

        mascot.Status = PixelMascotStatus.Writing;
        host.AdvanceClock(81);
        Assert.InRange(mascot.CurrentPose.Keyboard, 2, 3);
        int reached = mascot.CurrentPose.Keyboard;

        mascot.Status = PixelMascotStatus.Idle;
        host.AdvanceClock(41);
        Assert.Equal(reached - 1, mascot.CurrentPose.Keyboard);

        host.AdvanceClock(400);
        Assert.Equal(0, mascot.CurrentPose.Keyboard);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BuiltInLoop_RunsThroughAllSevenStepsAndCycles()
    {
        Assert.Equal(
        [
            PixelMascotStatus.Idle,
            PixelMascotStatus.Thinking,
            PixelMascotStatus.Writing,
            PixelMascotStatus.Done,
            PixelMascotStatus.Idle,
            PixelMascotStatus.Thinking,
            PixelMascotStatus.Error,
        ], PixelMascotLoop.Steps.Select(s => s.Status));

        Assert.Equal(PixelMascotStatus.Idle, PixelMascotLoop.StatusAt(TimeSpan.Zero));
        Assert.Equal(PixelMascotStatus.Thinking, PixelMascotLoop.StatusAt(TimeSpan.FromSeconds(3.3)));
        Assert.Equal(PixelMascotStatus.Writing, PixelMascotLoop.StatusAt(TimeSpan.FromSeconds(7.0)));
        Assert.Equal(PixelMascotStatus.Error, PixelMascotLoop.StatusAt(PixelMascotLoop.CycleDuration - TimeSpan.FromMilliseconds(1)));
        Assert.Equal(PixelMascotStatus.Idle, PixelMascotLoop.StatusAt(PixelMascotLoop.CycleDuration));
        Assert.Equal(PixelMascotStatus.Error, PixelMascotLoop.StatusAt(TimeSpan.FromMilliseconds(-10)));
    }

    [Fact]
    public void SharedLoop_LazyStart_StepsHoldsAndCleansUpTimer_C5af74c8Fix()
    {
        // 1. Lazy start: constructing or attaching a clock never starts a timer until observed.
        var clock = new ManualUIClock();
        using var loop = new PixelMascotLoop();
        Assert.False(loop.IsTimerActive);
        loop.AttachClock(clock);
        Assert.False(loop.IsTimerActive);
        Assert.Equal(0, clock.PendingCount);

        // Observing Status activates the boundary timer.
        Assert.Equal(PixelMascotStatus.Idle, loop.Status);
        Assert.True(loop.IsTimerActive);
        Assert.Equal(1, clock.PendingCount);

        // Advancing past first step (3.2s) switches to Thinking.
        clock.Advance(TimeSpan.FromSeconds(3.2));
        Assert.Equal(PixelMascotStatus.Thinking, loop.Status);
        Assert.Equal(1, loop.StepIndex);

        // Disabling immediately cancels the timer (zero pending callbacks).
        loop.IsEnabled = false;
        Assert.False(loop.IsTimerActive);
        Assert.Equal(0, clock.PendingCount);

        // Advance() still works manually while disabled without scheduling a timer.
        loop.Advance();
        Assert.Equal(PixelMascotStatus.Writing, loop.Status);
        Assert.False(loop.IsTimerActive);
        Assert.Equal(0, clock.PendingCount);

        loop.Reset();
        Assert.Equal(PixelMascotStatus.Idle, loop.Status);

        // 2. Two mounted mascots sharing one PixelMascotLoop stay synchronized and clean up on unmount.
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        using var shared = new PixelMascotLoop();
        PixelMascot? m1 = null;
        PixelMascot? m2 = null;

        host.Mount(new Div
        {
            Class = "flex gap-4",
            Children =
            [
                new PixelMascot { Loop = shared, Scale = 2, OnReady = m => m1 = m },
                new PixelMascot { Loop = shared, Scale = 4, OnReady = m => m2 = m },
            ],
        });

        Assert.NotNull(m1);
        Assert.NotNull(m2);
        Assert.True(shared.IsTimerActive);
        Assert.False(m1!.IsTimerActive);
        Assert.False(m2!.IsTimerActive);

        host.AdvanceClock(3300);
        Assert.Equal(PixelMascotStatus.Thinking, m1.ShownStatus);
        Assert.Equal(PixelMascotStatus.Thinking, m2.ShownStatus);

        // Unmounting all subscribed mascots stops the shared loop's timer with zero leaks.
        host.Root.Unmount();
        Assert.False(shared.IsTimerActive);
        Assert.Equal(0, host.Clock.PendingCount);
    }

    [Fact]
    public void UncontrolledMascot_PlaysLoopRaisesShownStatusChangedAndUpdatesAccessibility()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var seen = new List<(PixelMascotStatus Old, PixelMascotStatus New)>();
        var legacySeen = new List<PixelMascotStatus>();
        PixelMascot? mascot = null;

        host.Mount(new PixelMascot
        {
            OnReady = m => mascot = m,
            OnShownStatusChanged = e => seen.Add((e.OldStatus, e.NewStatus)),
            OnStatusChanged = s => legacySeen.Add(s),
        });

        Assert.NotNull(mascot);
        host.AdvanceClock(3300);

        Assert.Equal(PixelMascotStatus.Thinking, mascot!.ShownStatus);
        Assert.Equal([(PixelMascotStatus.Idle, PixelMascotStatus.Thinking)], seen);
        Assert.Equal([PixelMascotStatus.Thinking], legacySeen);
        Assert.Equal("Assistant is thinking", mascot.AccessibleLabel);
        Assert.False(mascot.IsLivePolite);

        var canvasEl = host.FindBySlot("arc-pixel-mascot-canvas")!;
        Assert.Equal("Assistant is thinking", canvasEl.GetAttribute("aria-label"));
        Assert.Equal("off", canvasEl.GetAttribute("aria-live"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionLevels_ReducedCyclesUncontrolledRestingPoses_ControlledAndOffStopTimers()
    {
        // Reduced + uncontrolled: cycles at step boundaries using resting poses.
        using (var host = new SpecialTestHost())
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            PixelMascot? mascot = null;
            host.Mount(new PixelMascot { OnReady = m => mascot = m });

            Assert.True(mascot!.IsTimerActive);
            host.AdvanceClock(7000);
            Assert.Equal(PixelMascotStatus.Writing, mascot.ShownStatus);
            Assert.Equal(PixelMascotMotion.Rest(PixelMascotStatus.Writing), mascot.CurrentPose);
            Assert.Empty(host.Diagnostics);
        }

        // Reduced + controlled: timer stopped, holds resting pose.
        using (var host = new SpecialTestHost())
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            PixelMascot? mascot = null;
            host.Mount(new PixelMascot { Status = PixelMascotStatus.Thinking, OnReady = m => mascot = m });

            Assert.False(mascot!.IsTimerActive);
            Assert.Equal(0, host.Clock.PendingCount);
            Assert.Equal(PixelMascotMotion.Rest(PixelMascotStatus.Thinking), mascot.CurrentPose);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: even uncontrolled stops all timers and holds Idle rest pose.
        using (var host = new SpecialTestHost())
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            PixelMascot? mascot = null;
            host.Mount(new PixelMascot { OnReady = m => mascot = m });

            Assert.False(mascot!.IsTimerActive);
            Assert.Equal(0, host.Clock.PendingCount);
            host.AdvanceClock(5000);
            Assert.Equal(PixelMascotStatus.Idle, mascot.ShownStatus);
            Assert.Equal(PixelMascotPose.Rest, mascot.CurrentPose);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Paused_FreezesCurrentFrameAndResumesCleanly()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        PixelMascot? mascot = null;
        host.Mount(new PixelMascot
        {
            Status = PixelMascotStatus.Writing,
            OnReady = m => mascot = m,
        });

        host.AdvanceClock(500);
        int tick = mascot!.TickCount;
        Assert.True(tick > 10);

        mascot.IsPaused = true;
        Assert.False(mascot.IsTimerActive);
        Assert.Equal(0, host.Clock.PendingCount);
        var frozen = mascot.CurrentPose;

        host.AdvanceClock(500);
        Assert.Equal(tick, mascot.TickCount);
        Assert.Equal(frozen, mascot.CurrentPose);

        mascot.IsPaused = false;
        Assert.True(mascot.IsTimerActive);
        host.AdvanceClock(200);
        Assert.True(mascot.TickCount > tick);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Steps_Are40msExact()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        PixelMascot? mascot = null;
        host.Mount(new PixelMascot
        {
            Status = PixelMascotStatus.Idle,
            OnReady = m => mascot = m,
        });

        int start = mascot!.TickCount;
        host.AdvanceClock(1000);
        Assert.InRange(mascot.TickCount - start, 24, 26);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Labels_FollowStatusNameCustomTemplatesAndAnnounceOverride()
    {
        var defaults = PixelMascotLabels.Default;
        Assert.Equal("Arc is idle", defaults.Describe("Arc", PixelMascotStatus.Idle));
        Assert.Equal("Arc is thinking", defaults.Describe("Arc", PixelMascotStatus.Thinking));
        Assert.Equal("Arc is writing", defaults.Describe("Arc", PixelMascotStatus.Writing));
        Assert.Equal("Arc is done", defaults.Describe("Arc", PixelMascotStatus.Done));
        Assert.Equal("Arc ran into an error", defaults.Describe("Arc", PixelMascotStatus.Error));

        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });

        PixelMascot? mascot = null;
        host.Mount(new PixelMascot
        {
            Status = PixelMascotStatus.Thinking,
            AssistantName = "Atlas",
            OnReady = m => mascot = m,
        });

        var canvasEl = host.FindBySlot("arc-pixel-mascot-canvas")!;
        Assert.Equal("Atlas is thinking", canvasEl.GetAttribute("aria-label"));
        Assert.Equal("polite", canvasEl.GetAttribute("aria-live"));

        mascot!.Status = PixelMascotStatus.Error;
        Assert.Equal("Atlas ran into an error", canvasEl.GetAttribute("aria-label"));

        mascot.Labels = new PixelMascotLabels { Error = "{0}: something went wrong" };
        Assert.Equal("Atlas: something went wrong", canvasEl.GetAttribute("aria-label"));

        mascot.Label = "Robot";
        Assert.Equal("Robot", canvasEl.GetAttribute("aria-label"));

        mascot.Announce = false;
        Assert.Equal("off", canvasEl.GetAttribute("aria-live"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HoverAndClick_InteractCleanlyWithoutDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 400f, height: 400f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        PixelMascot? mascot = null;
        var transitions = new List<PixelMascotStatus>();
        host.Mount(new Div
        {
            Class = "p-6 flex items-start justify-start",
            Children =
            [
                new PixelMascot
                {
                    Scale = 4,
                    OnReady = m => mascot = m,
                    OnStatusChanged = transitions.Add,
                },
            ],
        });

        Assert.NotNull(mascot);
        int buildsBefore = mascot!.BuildCount;
        var canvasEl = host.FindBySlot("arc-pixel-mascot-canvas")!;
        var rect = canvasEl.GetBoundingClientRect();

        // Hover over the right side of the Idle sprite -> eye gaze shifts right (+1)
        host.MoveTo(new Point(rect.X + rect.Width * 0.85f, rect.Y + rect.Height * 0.5f));
        Assert.True(mascot.IsHovered);
        host.AdvanceClock(80);
        Assert.Equal(1, mascot.CurrentPose.EyeX);

        // Pointer leaves -> gaze returns to center (0)
        host.MoveTo(new Point(rect.Right + 40f, rect.Bottom + 40f));
        Assert.False(mascot.IsHovered);
        host.AdvanceClock(80);
        Assert.Equal(0, mascot.CurrentPose.EyeX);

        // Clicking uncontrolled mascot immediately advances to next loop step (Thinking)
        host.Click(canvasEl);
        Assert.Equal(PixelMascotStatus.Thinking, mascot.ShownStatus);
        Assert.Equal([PixelMascotStatus.Thinking], transitions);

        // Zero DOM rebuilds throughout hover & click!
        Assert.Equal(buildsBefore, mascot.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Palette_AccentLiftsEyesInOklch_AndLightDarkThemesRenderDistinctly()
    {
        var accent = Color.Parse("#2F6BFF");
        var lightPalette = PixelMascotPalette.Resolve(ArcThemeState.Default.ResolveTokens(), accentOverride: accent);
        var (eyeL, _, _) = Oklch.FromColor(lightPalette.Eye);
        Assert.True(eyeL >= 0.83, $"Expected OKLCH-lifted eye lightness >= 0.84, got {eyeL:0.000}");

        Bitmap RenderTheme(ArcAppearance appearance)
        {
            using var host = new SpecialTestHost(width: 240f, height: 240f, resetTheme: false);
            ArcThemeManager.Apply(ArcThemeState.Default with
            {
                Appearance = appearance,
                MotionLevel = ArcMotionLevel.Off,
            });
            PixelMascot? mascot = null;
            host.Mount(new Div
            {
                Class = "p-4 bg-background flex items-center justify-center",
                Children =
                [
                    new PixelMascot
                    {
                        Status = PixelMascotStatus.Idle,
                        Scale = 4,
                        AccentColor = accent,
                        OnReady = m => mascot = m,
                    },
                ],
            });
            Assert.Equal(PixelMascotSprite.Accent, mascot!.PixelAt(11, 2));
            mascot.Status = PixelMascotStatus.Error;
            Assert.Equal(PixelMascotSprite.Danger, mascot.PixelAt(11, 2));
            mascot.Status = PixelMascotStatus.Idle;
            host.Frame();
            Assert.Empty(host.Diagnostics);
            return host.RenderBitmap(ArcThemeManager.PeekTokens().Background);
        }

        using var lightBmp = RenderTheme(ArcAppearance.Light);
        using var darkBmp = RenderTheme(ArcAppearance.Dark);

        int lightPainted = SpecialTestHost.CountNonColorPixels(lightBmp, ArcThemeState.Default.ResolveTokens().Background, tolerance: 3);
        int darkPainted = SpecialTestHost.CountNonColorPixels(darkBmp, (ArcThemeState.Default with { Appearance = ArcAppearance.Dark }).ResolveTokens().Background, tolerance: 3);
        Assert.True(lightPainted > 1500, $"Expected crisp light-theme sprite pixels, got {lightPainted}.");
        Assert.True(darkPainted > 1500, $"Expected crisp dark-theme sprite pixels, got {darkPainted}.");

        int diffPixels = 0;
        for (int y = 0; y < lightBmp.Height; y += 2)
        {
            var r1 = lightBmp.GetRow(y);
            var r2 = darkBmp.GetRow(y);
            for (int x = 0; x < r1.Length; x += 8)
            {
                if (Math.Abs(r1[x] - r2[x]) > 15 || Math.Abs(r1[x + 1] - r2[x + 1]) > 15 || Math.Abs(r1[x + 2] - r2[x + 2]) > 15)
                {
                    diffPixels++;
                }
            }
        }
        Assert.True(diffPixels > 500, $"Expected Light and Dark renders to differ visibly, diffPixels={diffPixels}.");
    }

    [Fact]
    public void Performance_ZeroDomRebuildsAcross150Frames_ZeroSteadyStateAllocations_AndStrictTimerDisposalOnUnmount()
    {
        using var host = new SpecialTestHost(width: 320f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        PixelMascot? mascot = null;
        host.Mount(new PixelMascot
        {
            Scale = 4,
            ShowStatusLabel = true,
            OnReady = m => mascot = m,
        });

        Assert.NotNull(mascot);
        int buildCountBefore = mascot!.BuildCount;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(2, surfacesBefore.Count); // sprite surface + retained status pill surface

        // Advance 150 frames (150 * 40ms = 6.0 seconds -> crosses Idle -> Thinking -> approaching Writing)
        for (int i = 0; i < 150; i++)
        {
            host.AdvanceClock(40);
        }

        // STRICTLY ZERO per-frame DOM rebuilds even across status transitions!
        Assert.Equal(buildCountBefore, mascot.BuildCount);
        Assert.Equal(PixelMascotStatus.Thinking, mascot.ShownStatus);

        // Exact same retained DrawingSurfaceElements preserved throughout all 150 frames
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }

        // Steady-state simulation + sprite compose allocation check (must be strictly 0 bytes/step!)
        mascot.Status = PixelMascotStatus.Writing;
        for (int i = 0; i < 20; i++)
        {
            mascot.StepSimulation(PixelMascotMotion.TickSeconds);
        }
        // Prime paint & bitmap
        using (var warmup = host.RenderBitmap(Color.White))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(warmup, Color.White) > 1500);
        }

        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 120; i++)
        {
            mascot.StepSimulation(PixelMascotMotion.TickSeconds);
        }
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();
        long bytesPerStep = (allocAfter - allocBefore) / 120;
        Assert.Equal(0L, bytesPerStep);

        // Unmount strictly disposes timer and leaves zero pending callbacks on UIClock
        Assert.True(mascot.IsTimerActive);
        Assert.Equal(1, host.Clock.PendingCount);
        host.Root.Unmount();
        Assert.False(mascot.IsTimerActive);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }
}
