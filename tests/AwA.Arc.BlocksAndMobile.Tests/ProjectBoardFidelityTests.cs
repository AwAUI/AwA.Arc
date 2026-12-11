using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class ProjectBoardFidelityTests
{
    [Fact]
    public void OfficialDataset_MatchesReferenceTidewaterWorkspace()
    {
        Assert.Equal(16, ProjectBoard.DefaultPeople.Count);
        Assert.Equal(4, ProjectBoard.DefaultProjects.Count);
        Assert.Equal("checkout", ProjectBoard.DefaultProjects[0].Id);
        Assert.Equal("Checkout redesign", ProjectBoard.DefaultProjects[0].Name);
        Assert.Equal("mobile", ProjectBoard.DefaultProjects[1].Id);
        Assert.Equal("api", ProjectBoard.DefaultProjects[2].Id);
        Assert.Equal("brand", ProjectBoard.DefaultProjects[3].Id);

        Assert.Equal(16, ProjectBoard.DefaultMilestones.Count);
        Assert.Equal(43, ProjectBoard.DefaultTasks.Count);
        Assert.Equal(18, ProjectBoard.DefaultActivity.Count);

        Assert.Equal("Nov 12", ProjectBoard.FormatShortDate("2026-11-12"));
        Assert.Equal("Sep 29", ProjectBoard.FormatShortDate("2026-09-29"));
    }

    [Fact]
    public void StageToggle_MilestoneFilter_DragMove_And_Views_RunAt60Hz_WithZeroRootRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 860f);
        ProjectBoard? board = null;
        var moves = new List<(string TaskId, string Stage)>();

        host.Mount(new ProjectBoard
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = b => board = b,
            OnTaskMove = (id, stage) => moves.Add((id, stage)),
        });

        Assert.NotNull(board);
        Assert.Equal("checkout", board!.ActiveProjectId);
        Assert.Equal("overview", board.ActiveView);
        Assert.Equal("chk-address", board.SelectedMilestoneId);
        Assert.False(board.IsAnimationLoopActive);

        // Verify root slot and single retained DrawingSurface
        Assert.NotNull(host.FindBySlot("arc-screen-project-board"));
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
        var surfEl = surfaces[0];

        int buildsBaseline = board.BuildCount;

        // 1. Idle check: zero animation ticks when at rest
        int idleTicks = board.FrameTickCount;
        for (int i = 0; i < 12; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, board.FrameTickCount);
        Assert.False(board.IsAnimationLoopActive);

        // 2. Click task stage icon directly on the retained DrawingSurface -> completes CHK-137 with 60Hz springs & 0 BuildCount rebuilds
        Assert.True(board.TryGetTaskStageButtonRect("CHK-137", out var stageBtnLocal));
        var surfRect = GetBounds(surfEl);
        int paintsBefore = board.PaintCount;
        host.ClickPoint(new Point(
            surfRect.X + stageBtnLocal.X + stageBtnLocal.Width * 0.5f,
            surfRect.Y + stageBtnLocal.Y + stageBtnLocal.Height * 0.5f));

        Assert.Equal("Done", board.Tasks.First(t => t.Id == "CHK-137").Stage);
        Assert.Contains(("CHK-137", "Done"), moves);
        Assert.Equal(buildsBaseline, board.BuildCount);
        Assert.True(board.IsAnimationLoopActive);

        AdvanceFrames(host, 95);
        Assert.Equal(buildsBaseline, board.BuildCount);
        Assert.True(board.PaintCount > paintsBefore);
        Assert.False(board.IsAnimationLoopActive); // Zero idle timers after settle!

        // Reopen CHK-137 back to In progress
        board.ToggleTaskDone("CHK-137");
        Assert.Equal("In progress", board.Tasks.First(t => t.Id == "CHK-137").Stage);
        AdvanceFrames(host, 95);
        Assert.Equal(buildsBaseline, board.BuildCount);
        Assert.False(board.IsAnimationLoopActive);

        // 3. Click Milestone Track card directly on the DrawingSurface -> selects chk-beta, clicking again clears filter
        Assert.True(board.TryGetMilestoneRect("chk-beta", out var betaLocal));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(
            surfRect.X + betaLocal.X + betaLocal.Width * 0.5f,
            surfRect.Y + betaLocal.Y + betaLocal.Height * 0.5f));

        Assert.Equal("chk-beta", board.SelectedMilestoneId);
        Assert.Equal(buildsBaseline, board.BuildCount);
        AdvanceFrames(host, 80);
        Assert.False(board.IsAnimationLoopActive);

        // Click chk-beta again -> clears milestone filter to show all project tasks
        Assert.True(board.TryGetMilestoneRect("chk-beta", out betaLocal));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(
            surfRect.X + betaLocal.X + betaLocal.Width * 0.5f,
            surfRect.Y + betaLocal.Y + betaLocal.Height * 0.5f));
        Assert.Null(board.SelectedMilestoneId);
        Assert.Equal(buildsBaseline, board.BuildCount);
        AdvanceFrames(host, 80);

        // Restore chk-address milestone for drag test
        board.SelectMilestone("chk-address");
        AdvanceFrames(host, 80);

        // 4. Pointer drag via grip handle moves CHK-135 from "In progress" to "Review" with 0 root rebuilds
        Assert.True(board.TryGetTaskGripRect("CHK-135", out var gripLocal));
        Assert.True(board.TryGetTaskRowRect("CHK-132", out var reviewTargetLocal));
        surfRect = GetBounds(surfEl);
        var dragFrom = new Point(surfRect.X + gripLocal.X + gripLocal.Width * 0.5f, surfRect.Y + gripLocal.Y + gripLocal.Height * 0.5f);
        var dragTo = new Point(surfRect.X + reviewTargetLocal.X + 40f, surfRect.Y + reviewTargetLocal.Y + reviewTargetLocal.Height * 0.75f);
        DragPoints(host, dragFrom, dragTo);

        Assert.Equal("Review", board.Tasks.First(t => t.Id == "CHK-135").Stage);
        Assert.Equal(buildsBaseline, board.BuildCount);
        AdvanceFrames(host, 90);
        Assert.False(board.IsAnimationLoopActive);

        // 5. Collapsible stage header click
        Assert.True(board.TryGetStageHeaderRect("Planned", out var plannedHdr));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(surfRect.X + plannedHdr.X + 30f, surfRect.Y + plannedHdr.Y + plannedHdr.Height * 0.5f));
        Assert.Equal(buildsBaseline, board.BuildCount);
        AdvanceFrames(host, 60);
        Assert.False(board.IsAnimationLoopActive);

        // 6. Switch view tabs: Tasks -> Activity -> Projects -> Overview (0 root rebuilds!)
        var tasksTab = FindTab(host, "tasks");
        Assert.NotNull(tasksTab);
        host.Click(tasksTab!);
        Assert.Equal("tasks", board.ActiveView);
        Assert.Equal(buildsBaseline, board.BuildCount);

        var activityTab = FindTab(host, "activity");
        Assert.NotNull(activityTab);
        host.Click(activityTab!);
        Assert.Equal("activity", board.ActiveView);
        Assert.Equal(buildsBaseline, board.BuildCount);

        var projectsTab = FindTab(host, "projects");
        Assert.NotNull(projectsTab);
        host.Click(projectsTab!);
        Assert.Equal("projects", board.ActiveView);
        Assert.Equal(buildsBaseline, board.BuildCount);

        // Click Mobile app 3.0 row in Projects portfolio directory -> navigates to Mobile Overview!
        Assert.True(board.TryGetProjectRowRect("mobile", out var mobRow));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(surfRect.X + mobRow.X + 60f, surfRect.Y + mobRow.Y + mobRow.Height * 0.5f));
        Assert.Equal("mobile", board.ActiveProjectId);
        Assert.Equal("overview", board.ActiveView);
        Assert.Equal(buildsBaseline, board.BuildCount);
        AdvanceFrames(host, 95);
        Assert.False(board.IsAnimationLoopActive);

        // Switch back to Checkout via left sidebar button
        var checkoutSidebarBtn = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-project-sidebar-item", StringComparison.Ordinal)
            && e.TextContent.Contains("Checkout redesign", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(checkoutSidebarBtn);
        host.Click(checkoutSidebarBtn!);
        Assert.Equal("checkout", board.ActiveProjectId);
        Assert.Equal(buildsBaseline, board.BuildCount);
        AdvanceFrames(host, 95);
        Assert.False(board.IsAnimationLoopActive);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 10000);
    }

    [Fact]
    public void TaskDetailDrawer_TeamFilter_And_StatusSwitcher_WorkWithoutRebuildingRoot()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 860f);
        ProjectBoard? board = null;
        host.Mount(new ProjectBoard
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = b => board = b,
        });

        Assert.NotNull(board);
        int buildsBaseline = board!.BuildCount;

        // 1. Right panel initially renders Project Details (Team + Links)
        Assert.NotNull(host.FindBySlot("arc-project-details-panel"));
        Assert.Null(host.FindBySlot("arc-project-task-drawer"));

        // 2. Click a teammate in the Team panel -> filters tasks by that teammate
        var teamMembers = host.FindAllBySlot("arc-project-team-member");
        Assert.Equal(6, teamMembers.Count);
        host.Click(teamMembers[1]); // Emma Collins
        Assert.Equal("emma-collins", board.PersonFilterId);
        Assert.Equal(buildsBaseline, board.BuildCount);

        // Clicking same teammate again clears person filter
        host.Click(host.FindAllBySlot("arc-project-team-member")[1]);
        Assert.Null(board.PersonFilterId);
        Assert.Equal(buildsBaseline, board.BuildCount);

        // 3. Cycle project status via header status button
        var statusBtn = host.FindBySlot("arc-project-status-button");
        Assert.NotNull(statusBtn);
        host.Click(statusBtn!);
        Assert.Equal("At risk", board.Projects.First(p => p.Id == "checkout").Status);
        Assert.Equal(buildsBaseline, board.BuildCount);

        // 4. Click CHK-137 row on DrawingSurface -> opens isolated Task Detail Drawer
        var surfEl = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        Assert.True(board.TryGetTaskRowRect("CHK-137", out var rowLocal));
        var surfRect = GetBounds(surfEl);
        host.ClickPoint(new Point(surfRect.X + rowLocal.X + 120f, surfRect.Y + rowLocal.Y + rowLocal.Height * 0.5f));

        Assert.Equal("CHK-137", board.SelectedTaskId);
        Assert.NotNull(host.FindBySlot("arc-project-task-drawer"));
        Assert.Equal(buildsBaseline, board.BuildCount);

        // 5. Toggle subtask checkbox inside drawer & add a subtask & post a comment
        var chkTaskBefore = board.Tasks.First(t => t.Id == "CHK-137");
        int doneSubsBefore = chkTaskBefore.Subtasks!.Count(s => s.Done);
        var checkboxes = host.FindAll(static e => string.Equals(e.GetAttribute("data-slot"), "arc-checkbox", StringComparison.Ordinal));
        Assert.Equal(4, checkboxes.Count);
        host.Click(checkboxes[2]); // 3rd subtask was false -> now true
        Assert.Equal(doneSubsBefore + 1, board.Tasks.First(t => t.Id == "CHK-137").Subtasks!.Count(s => s.Done));

        board.AddSubtask("CHK-137", "Verify VoiceOver focus order");
        Assert.Equal(5, board.Tasks.First(t => t.Id == "CHK-137").Subtasks!.Count);

        int commentsBefore = board.Activity.Count(a => a.TaskId == "CHK-137" && a.Kind == "comment");
        board.AddComment("CHK-137", "Looks crisp in dark mode as well.");
        Assert.Equal(commentsBefore + 1, board.Activity.Count(a => a.TaskId == "CHK-137" && a.Kind == "comment"));
        Assert.Equal(buildsBaseline, board.BuildCount);

        // 6. Close drawer via Back button
        var closeBtn = host.FindBySlot("arc-project-drawer-close");
        Assert.NotNull(closeBtn);
        host.Click(closeBtn!);
        Assert.Null(board.SelectedTaskId);
        Assert.Null(host.FindBySlot("arc-project-task-drawer"));
        Assert.NotNull(host.FindBySlot("arc-project-details-panel"));
        Assert.Equal(buildsBaseline, board.BuildCount);

        // Reduced motion never starts an animation loop
        Assert.False(board.IsAnimationLoopActive);
        Assert.Equal(0, board.FrameTickCount);
    }

    [Fact]
    public void ResponsiveNarrow_DarkTheme_And_OptionalSnapshots_RenderCleanly()
    {
        // Narrow light layout (440px)
        using (var host = new BlocksAndMobileHost(width: 440f, height: 920f))
        {
            ProjectBoard? board = null;
            host.Mount(new ProjectBoard
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = b => board = b,
            });
            Assert.NotNull(board);
            Assert.NotNull(host.FindBySlot("arc-screen-project-board"));
            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 5000);
        }

        // Wide dark layout (1280px)
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 860f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new ProjectBoard { MotionLevel = ArcMotionLevel.Reduced });
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 10000);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            System.IO.Directory.CreateDirectory(snapDir);

            // 1. Wide Light (Overview with Sidebar + Stats + Milestones + Tasks + Team Panel)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 860f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new ProjectBoard { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(
                    System.IO.Path.Combine(snapDir, "project_wide_light.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (Overview with Task Detail Drawer open on CHK-137)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 860f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                ProjectBoard? pb = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new ProjectBoard { MotionLevel = ArcMotionLevel.Reduced, OnReady = b => pb = b }],
                });
                pb!.OpenTask("CHK-137");
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(
                    System.IO.Path.Combine(snapDir, "project_wide_dark.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (440px compact responsive layout)
            using (var host = new BlocksAndMobileHost(width: 440f, height: 920f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new ProjectBoard { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                System.IO.File.WriteAllBytes(
                    System.IO.Path.Combine(snapDir, "project_narrow_light.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }

    private static Element? FindTab(BlocksAndMobileHost host, string tabId)
        => host.FindAll(e =>
            string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase)
            && string.Equals(e.GetAttribute("data-tab"), tabId, StringComparison.Ordinal)).FirstOrDefault();

    private static Rect GetBounds(Element el)
    {
        var r = el.BoundingRect;
        return r.IsFinite && r.Width > 0f ? r : el.GetBoundingClientRect();
    }

    private static void AdvanceFrames(BlocksAndMobileHost host, int count)
    {
        for (int i = 0; i < count; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static void DragPoints(BlocksAndMobileHost host, Point from, Point to)
    {
        var t = host.Clock.Now + TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, from, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, from, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        for (int step = 1; step <= 4; step++)
        {
            float frac = step / 4f;
            var mid = new Point(from.X + (to.X - from.X) * frac, from.Y + (to.Y - from.Y) * frac);
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, mid, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        }
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, to, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();
    }
}
