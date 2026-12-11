using System;
using System.IO;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class GanttTimelineFidelityTests
{
    [Fact]
    public void OfficialDataset_Statuses_And_Conflicts_MatchReferenceSpec()
    {
        Assert.Equal(4, GanttTimeline.DefaultPhases.Count);
        Assert.Equal(4, GanttTimeline.DefaultTeams.Count);
        Assert.Equal(18, GanttTimeline.DefaultTasks.Count);
        Assert.Equal(8, GanttTimeline.DefaultUpdates.Count);
        Assert.Equal(4, GanttTimeline.DefaultTasks.Count(t => t.IsMilestone));

        using var host = new BlocksAndMobileHost(width: 1280f, height: 860f);
        GanttTimeline? screen = null;
        host.Mount(new GanttTimeline
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = g => screen = g,
        });

        Assert.NotNull(screen);
        Assert.Equal("timeline", screen!.ActiveView);
        Assert.Equal("week", screen.ActiveZoom);
        Assert.Equal("phase", screen.ActiveGrouping);
        Assert.Contains("discovery", screen.CollapsedLanes);
        Assert.Equal(1, screen.ConflictCount);
        Assert.Equal(GanttTaskStatus.Conflict, screen.GetTaskStatus("onboarding"));
        Assert.Equal(GanttTaskStatus.Behind, screen.GetTaskStatus("prototype"));
        Assert.Equal(GanttTaskStatus.Done, screen.GetTaskStatus("contracts"));
        Assert.Equal(GanttTaskStatus.OnTrack, screen.GetTaskStatus("payments"));
        Assert.Equal(GanttTaskStatus.Done, screen.GetTaskStatus("readout"));
        Assert.Equal(GanttTaskStatus.Upcoming, screen.GetTaskStatus("handoff"));

        Assert.NotNull(host.FindBySlot("arc-screen-gantt-timeline"));
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
    }

    [Fact]
    public void Zoom_Grouping_ViewSwitch_And_CollapsibleLanes_RunWithZeroMainRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 860f);
        GanttTimeline? screen = null;
        string? lastZoom = null;

        host.Mount(new GanttTimeline
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = g => screen = g,
            OnZoomChange = z => lastZoom = z,
        });

        Assert.NotNull(screen);
        int buildsBefore = screen!.BuildCount;
        Assert.False(screen.IsAnimationLoopActive);

        // 1. Idle check: zero timer ticks at rest
        int idleTicks = screen.FrameTickCount;
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, screen.FrameTickCount);
        Assert.False(screen.IsAnimationLoopActive);

        // 2. Zoom switches: Day -> Month -> Week via UI buttons (60Hz spring, 0 main rebuilds)
        int paintsBefore = screen.PaintCount;
        var dayBtn = host.FindButtonByText("Day");
        Assert.NotNull(dayBtn);
        host.Click(dayBtn!);
        Assert.Equal("day", screen.ActiveZoom);
        Assert.Equal("day", lastZoom);
        Assert.Equal(buildsBefore, screen.BuildCount);
        Assert.True(screen.IsAnimationLoopActive);

        SettleClock(host, screen, maxSteps: 120);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.True(screen.CurrentScale > 33.5 && screen.CurrentScale < 34.5);
        Assert.True(screen.PaintCount > paintsBefore);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var monthBtn = host.FindButtonByText("Month");
        Assert.NotNull(monthBtn);
        host.Click(monthBtn!);
        Assert.Equal("month", screen.ActiveZoom);
        SettleClock(host, screen, maxSteps: 120);
        Assert.True(screen.CurrentScale > 4.5 && screen.CurrentScale < 5.5);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var weekBtn = host.FindButtonByText("Week");
        Assert.NotNull(weekBtn);
        host.Click(weekBtn!);
        SettleClock(host, screen, maxSteps: 120);
        Assert.True(screen.CurrentScale > 14.5 && screen.CurrentScale < 15.5);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Group by Team -> Owner -> Phase (0 main rebuilds)
        var teamBtn = host.FindButtonByText("Team");
        Assert.NotNull(teamBtn);
        host.Click(teamBtn!);
        Assert.Equal("team", screen.ActiveGrouping);
        SettleClock(host, screen, maxSteps: 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var ownerBtn = host.FindButtonByText("Owner");
        Assert.NotNull(ownerBtn);
        host.Click(ownerBtn!);
        Assert.Equal("owner", screen.ActiveGrouping);
        SettleClock(host, screen, maxSteps: 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var phaseBtn = host.FindButtonByText("Phase");
        Assert.NotNull(phaseBtn);
        host.Click(phaseBtn!);
        Assert.Equal("phase", screen.ActiveGrouping);
        SettleClock(host, screen, maxSteps: 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Collapsible lane toggle via real pointer click on the retained DrawingSurface
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = GetClientRect(surface);
        Assert.True(screen.CollapsedLanes.Contains("discovery"));
        Assert.True(screen.TryGetLaneToggleRect("discovery", out var laneRect));

        host.ClickPoint(new Point(surfRect.X + laneRect.X + 40f, surfRect.Y + laneRect.Y + laneRect.Height * 0.5f));
        Assert.False(screen.CollapsedLanes.Contains("discovery"));
        Assert.Equal(buildsBefore, screen.BuildCount);
        SettleClock(host, screen, maxSteps: 90);
        Assert.False(screen.IsAnimationLoopActive);

        // Collapse discovery back
        Assert.True(screen.TryGetLaneToggleRect("discovery", out laneRect));
        host.ClickPoint(new Point(surfRect.X + laneRect.X + 40f, surfRect.Y + laneRect.Y + laneRect.Height * 0.5f));
        Assert.True(screen.CollapsedLanes.Contains("discovery"));
        SettleClock(host, screen, maxSteps: 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. View switcher: List (sortable) -> Activity -> Timeline (0 main rebuilds!)
        var listBtn = host.FindButtonByText("List");
        Assert.NotNull(listBtn);
        host.Click(listBtn!);
        Assert.Equal("list", screen.ActiveView);
        Assert.NotNull(host.FindBySlot("arc-gantt-list-view"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var dueSortBtn = host.FindButtonByText("Due");
        Assert.NotNull(dueSortBtn);
        host.Click(dueSortBtn!);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var activityBtn = host.FindButtonByText("Activity");
        Assert.NotNull(activityBtn);
        host.Click(activityBtn!);
        Assert.Equal("activity", screen.ActiveView);
        Assert.NotNull(host.FindBySlot("arc-gantt-activity-view"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var timelineBtn = host.FindButtonByText("Timeline");
        Assert.NotNull(timelineBtn);
        host.Click(timelineBtn!);
        Assert.Equal("timeline", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void PointerDragReschedule_EdgeDragResize_ConflictDetection_And_Undo_ZeroMainRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 860f);
        GanttTimeline? screen = null;

        host.Mount(new GanttTimeline
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = g => screen = g,
        });

        Assert.NotNull(screen);
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = GetClientRect(surface);
        int buildsBefore = screen!.BuildCount;

        // 1. Real pointer drag-to-reschedule on "payments" bar body (+45px = +3 days at 15px/day)
        Assert.True(screen.TryGetTask("payments", out var paymentsOrig));
        Assert.True(screen.TryGetTaskBarRect("payments", out var payRect));

        var dragStart = new Point(surfRect.X + payRect.X + payRect.Width * 0.5f, surfRect.Y + payRect.Y + payRect.Height * 0.5f);
        var dragEnd = new Point(dragStart.X + 45f, dragStart.Y);
        int paintsBeforeDrag = screen.PaintCount;

        var clockOffset = TimeSpan.FromSeconds(1);
        DispatchDrag(host, dragStart, dragEnd, steps: 6, ref clockOffset);

        Assert.True(screen.TryGetTask("payments", out var paymentsMoved));
        Assert.Equal(paymentsOrig.StartDay + 3, paymentsMoved.StartDay);
        Assert.Equal(paymentsOrig.DurationDays, paymentsMoved.DurationDays);
        Assert.Equal(1, screen.UndoCount);
        Assert.True(screen.PaintCount > paintsBeforeDrag);
        Assert.Equal(buildsBefore, screen.BuildCount);

        SettleClock(host, screen, maxSteps: 90);
        Assert.False(screen.IsAnimationLoopActive);

        // 2. Real pointer edge drag-to-resize on "payments" right handle (+30px = +2 days duration)
        Assert.True(screen.TryGetTaskBarRect("payments", out var movedRect));
        var rightHandleStart = new Point(surfRect.X + movedRect.Right - 2f, surfRect.Y + movedRect.Y + movedRect.Height * 0.5f);
        var rightHandleEnd = new Point(rightHandleStart.X + 30f, rightHandleStart.Y);

        DispatchDrag(host, rightHandleStart, rightHandleEnd, steps: 5, ref clockOffset);

        Assert.True(screen.TryGetTask("payments", out var paymentsResized));
        Assert.Equal(paymentsMoved.StartDay, paymentsResized.StartDay);
        Assert.Equal(paymentsMoved.DurationDays + 2, paymentsResized.DurationDays);
        Assert.Equal(2, screen.UndoCount);
        Assert.Equal(buildsBefore, screen.BuildCount);

        SettleClock(host, screen, maxSteps: 90);
        Assert.False(screen.IsAnimationLoopActive);

        // 3. Real pointer left-edge resize on "sync" backwards into "contracts" -> triggers conflict!
        Assert.Equal(1, screen.ConflictCount);
        Assert.Equal(GanttTaskStatus.OnTrack, screen.GetTaskStatus("sync"));
        Assert.True(screen.TryGetTask("sync", out var syncOrig));
        Assert.True(screen.TryGetTaskBarRect("sync", out var syncRect));

        var leftHandleStart = new Point(surfRect.X + syncRect.Left + 2f, surfRect.Y + syncRect.Y + syncRect.Height * 0.5f);
        var leftHandleEnd = new Point(leftHandleStart.X - 60f, leftHandleStart.Y); // -4 days -> starts before contracts ends (day 47)

        DispatchDrag(host, leftHandleStart, leftHandleEnd, steps: 6, ref clockOffset);

        Assert.True(screen.TryGetTask("sync", out var syncConflicted));
        Assert.Equal(syncOrig.StartDay - 4, syncConflicted.StartDay);
        Assert.Equal(syncOrig.DurationDays + 4, syncConflicted.DurationDays);
        Assert.Equal(2, screen.ConflictCount);
        Assert.Equal(GanttTaskStatus.Conflict, screen.GetTaskStatus("sync"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        SettleClock(host, screen, maxSteps: 90);
        Assert.False(screen.IsAnimationLoopActive);

        // 4. Undo restores "sync" and clears the newly introduced conflict with 0 main rebuilds
        var undoBtn = host.FindButtonByText("Undo");
        Assert.NotNull(undoBtn);
        host.Click(undoBtn!);

        Assert.True(screen.TryGetTask("sync", out var syncRestored));
        Assert.Equal(syncOrig.StartDay, syncRestored.StartDay);
        Assert.Equal(syncOrig.DurationDays, syncRestored.DurationDays);
        Assert.Equal(1, screen.ConflictCount);
        Assert.Equal(GanttTaskStatus.OnTrack, screen.GetTaskStatus("sync"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        SettleClock(host, screen, maxSteps: 90);
        Assert.False(screen.IsAnimationLoopActive);
    }

    [Fact]
    public void ReducedMotion_Dark_Narrow_And_OptionalSnapshots_RenderCleanly()
    {
        // Reduced motion + narrow viewport (440px)
        using (var host = new BlocksAndMobileHost(width: 440f, height: 840f))
        {
            GanttTimeline? screen = null;
            host.Mount(new GanttTimeline
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = g => screen = g,
            });
            Assert.NotNull(screen);
            int builds = screen!.BuildCount;

            screen.SetZoom("day");
            screen.ToggleLane("discovery");
            screen.SetGrouping("team");
            host.Frame();

            Assert.Equal("day", screen.ActiveZoom);
            Assert.Equal("team", screen.ActiveGrouping);
            Assert.False(screen.IsAnimationLoopActive);
            Assert.Equal(0, screen.FrameTickCount);
            Assert.Equal(builds, screen.BuildCount);

            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 4000);
        }

        // Wide Dark layout
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 860f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            GanttTimeline? screen = null;
            host.Mount(new GanttTimeline
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = g => screen = g,
            });
            Assert.NotNull(screen);
            screen!.SelectTask("onboarding", openPanel: true);
            host.Frame();

            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 6000);
        }

        // Optional PNG snapshot export when AWA_SCREEN_SNAPSHOT_DIR is set
        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light (1280x900) — Project Health summary + Gantt canvas
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 900f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new GanttTimeline { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "gantt_wide_light.png"), PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x900) — Onboarding conflict selected in Details panel
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 900f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                GanttTimeline? screen = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new GanttTimeline { MotionLevel = ArcMotionLevel.Reduced, OnReady = g => screen = g }],
                });
                screen!.SelectTask("onboarding", openPanel: true);
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "gantt_wide_dark.png"), PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (440x860) — Compact left column, side panel auto-hidden
            using (var host = new BlocksAndMobileHost(width: 440f, height: 860f))
            {
                host.Mount(new Div
                {
                    Class = "p-2 bg-background",
                    Children = [new GanttTimeline { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "gantt_narrow_light.png"), PngCodec.Encode(bmp));
            }
        }
    }

    private static void SettleClock(BlocksAndMobileHost host, GanttTimeline screen, int maxSteps)
    {
        for (int i = 0; i < maxSteps && screen.IsAnimationLoopActive; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static Rect GetClientRect(Element el)
    {
        var r = el.BoundingRect;
        if (!r.IsFinite || r.Width <= 0f) r = el.GetBoundingClientRect();
        return r;
    }

    private static void DispatchDrag(BlocksAndMobileHost host, Point from, Point to, int steps, ref TimeSpan time)
    {
        time += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, from, PointerButtons.None, PointerButtons.None, KeyModifiers.None, time));
        host.Frame();

        time += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, from, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, time));
        host.Frame();

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            var pt = new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
            time += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, time));
            host.Frame();
        }

        time += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, to, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, time));
        host.Frame();
    }
}
