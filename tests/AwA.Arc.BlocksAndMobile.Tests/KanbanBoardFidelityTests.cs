using System;
using System.IO;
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
public sealed class KanbanBoardFidelityTests
{
    [Fact]
    public void Views_Filters_Swimlanes_And_QuickAdd_WorkWithZeroBoardRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        KanbanBoard? board = null;

        host.Mount(new KanbanBoard
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = b => board = b,
        });

        Assert.NotNull(board);
        Assert.NotNull(host.FindBySlot("arc-screen-kanban-board"));
        Assert.Equal("p-checkout", board!.ActiveView);
        Assert.Equal(4, board.Columns.Count);
        Assert.Equal(4, board.Projects.Count);
        Assert.False(board.IsAnimationLoopActive);

        // Single retained DrawingSurface renders the entire board
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);

        int buildsBefore = board.BuildCount;
        Assert.Equal(1, buildsBefore);

        // 0 idle ticks at rest
        int idleTicks = board.FrameTickCount;
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, board.FrameTickCount);
        Assert.False(board.IsAnimationLoopActive);

        // 1. Switch Saved Views via sidebar buttons (All issues, My issues, High priority, Active cycle)
        var allBtn = host.FindButtonByText("All issues");
        Assert.NotNull(allBtn);
        host.Click(allBtn!);
        Assert.Equal("all", board.ActiveView);
        Assert.True(board.VisibleCards.Count >= 25);
        Assert.Equal(buildsBefore, board.BuildCount);

        var myBtn = host.FindButtonByText("My issues");
        Assert.NotNull(myBtn);
        host.Click(myBtn!);
        Assert.Equal("my", board.ActiveView);
        Assert.All(board.VisibleCards, c => Assert.Equal(board.CurrentUserId, c.AssigneeId));
        Assert.Equal(buildsBefore, board.BuildCount);

        var highBtn = host.FindButtonByText("High priority");
        Assert.NotNull(highBtn);
        host.Click(highBtn!);
        Assert.Equal("high", board.ActiveView);
        Assert.All(board.VisibleCards, c => Assert.True(c.Priority is "urgent" or "high"));
        Assert.Equal(buildsBefore, board.BuildCount);

        // Switch project via sidebar
        var iosBtn = host.FindButtonByText("iOS 4.2");
        Assert.NotNull(iosBtn);
        host.Click(iosBtn!);
        Assert.Equal("p-ios", board.ActiveView);
        Assert.All(board.VisibleCards, c => Assert.Equal("ios", c.ProjectId));
        Assert.Equal(buildsBefore, board.BuildCount);

        // Switch back to Checkout v3
        var chkBtn = host.FindButtonByText("Checkout v3");
        Assert.NotNull(chkBtn);
        host.Click(chkBtn!);
        Assert.Equal("p-checkout", board.ActiveView);
        Assert.Equal(buildsBefore, board.BuildCount);

        // 2. Search filtering by title/ID + Priority filtering + Clear filters (0 KanbanBoard rebuilds)
        int fullCheckoutCount = board.VisibleCards.Count;
        board.SetSearchQuery("3DS");
        host.Frame();
        Assert.Single(board.VisibleCards);
        Assert.Equal("CHK-221", board.VisibleCards[0].Id);
        Assert.Equal(buildsBefore, board.BuildCount);

        board.SetSearchQuery("");
        board.TogglePriorityFilter("urgent");
        host.Frame();
        Assert.NotEmpty(board.VisibleCards);
        Assert.All(board.VisibleCards, c => Assert.Equal("urgent", c.Priority));
        Assert.Equal(buildsBefore, board.BuildCount);

        var clearBtn = host.FindBySlot("arc-kanban-filter-clear");
        Assert.NotNull(clearBtn);
        host.Click(clearBtn!);
        Assert.Equal(fullCheckoutCount, board.VisibleCards.Count);
        Assert.False(board.HasActiveFilters);
        Assert.Equal(buildsBefore, board.BuildCount);

        // 3. Group by swimlanes (Priority, Assignee, Project, None)
        var assigneeGroupBtn = host.FindButtonByText("Assignee");
        Assert.NotNull(assigneeGroupBtn);
        host.Click(assigneeGroupBtn!);
        Assert.Equal(KanbanGroupBy.Assignee, board.GroupBy);
        Assert.Equal(buildsBefore, board.BuildCount);

        board.SetGroupBy(KanbanGroupBy.Priority);
        host.Frame();
        Assert.Equal(KanbanGroupBy.Priority, board.GroupBy);
        Assert.Equal(buildsBefore, board.BuildCount);

        board.SetGroupBy(KanbanGroupBy.Project);
        host.Frame();
        Assert.Equal(KanbanGroupBy.Project, board.GroupBy);
        Assert.Equal(buildsBefore, board.BuildCount);

        board.SetGroupBy(KanbanGroupBy.None);
        host.Frame();
        Assert.Equal(buildsBefore, board.BuildCount);

        // 4. Column '+' trigger on DrawingSurface opens inline quick-add composer & creates card
        var surfRect = surfaces[0].BoundingRect;
        if (!surfRect.IsFinite) surfRect = surfaces[0].GetBoundingClientRect();
        Assert.True(board.TryGetColumnAddRect("backlog", out var addLocalRect));
        host.ClickPoint(new Point(surfRect.X + addLocalRect.Center.X, surfRect.Y + addLocalRect.Center.Y));
        Assert.Equal("backlog", board.ComposerColumnId);
        Assert.NotNull(host.FindBySlot("arc-kanban-composer"));
        Assert.Equal(buildsBefore, board.BuildCount);

        var created = board.CreateCard("backlog", "Support Apple Pay Express");
        host.Frame();
        Assert.NotNull(created);
        Assert.StartsWith("CHK-", created!.Id, StringComparison.Ordinal);
        Assert.Null(board.ComposerColumnId);
        Assert.Equal(buildsBefore, board.BuildCount);
    }

    [Fact]
    public void PointerDragAndDrop_MovesCardAcrossColumns_WithSpringSettle_ZeroRebuilds_AndZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        KanbanBoard? board = null;

        host.Mount(new KanbanBoard
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = b => board = b,
        });

        Assert.NotNull(board);
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();

        // Grab CHK-221 (in Backlog) and drag it into In Progress (which has 4/4 -> crosses WIP limit to 5/4!)
        Assert.True(board!.TryGetCardRect("CHK-221", out var cardLocal));
        Assert.True(board.TryGetColumnRect("progress", out var targetColLocal));

        var startPt = new Point(surfRect.X + cardLocal.Center.X, surfRect.Y + cardLocal.Center.Y);
        var midPt = new Point(surfRect.X + (cardLocal.Center.X + targetColLocal.Center.X) * 0.5f, surfRect.Y + cardLocal.Center.Y + 4f);
        var endPt = new Point(surfRect.X + targetColLocal.Center.X, surfRect.Y + targetColLocal.Y + 60f);

        int buildsBefore = board.BuildCount;
        int paintsBefore = board.PaintCount;
        var t = TimeSpan.FromMilliseconds(16);

        // Pointer Down
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, startPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, startPt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        Assert.False(board.IsDragging); // Below drag threshold

        // Drag across past 5px threshold into target column
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, midPt, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        Assert.True(board.IsDragging);
        Assert.Equal(buildsBefore, board.BuildCount);

        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, endPt, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        host.Frame();
        Assert.True(board.IsDragging);
        Assert.True(board.PaintCount > paintsBefore);
        Assert.Equal(buildsBefore, board.BuildCount);

        // Pointer Up -> triggers smooth spring settle into target column
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, endPt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();
        Assert.True(board.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, board.BuildCount);

        // Step 60Hz clock until spring settles
        for (int i = 0; i < 90; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.False(board.IsDragging);
        Assert.False(board.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, board.BuildCount); // ZERO KanbanBoard rebuilds across entire drag + drop + settle!

        var movedCard = board.Cards.First(c => c.Id == "CHK-221");
        Assert.Equal("progress", movedCard.ColumnId);
        Assert.Equal(5, board.VisibleCards.Count(c => c.ColumnId == "progress")); // Over WIP limit (5/4)

        // Confirm zero idle ticks after settling
        int settledTicks = board.FrameTickCount;
        for (int i = 0; i < 10; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(settledTicks, board.FrameTickCount);
    }

    [Fact]
    public void PeekDrawer_Subtasks_Comments_And_KeyboardNavigation_WorkWithZeroBoardRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        KanbanBoard? board = null;

        host.Mount(new KanbanBoard
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = b => board = b,
        });

        Assert.NotNull(board);
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();

        int buildsBefore = board!.BuildCount;

        // Click CHK-208 on DrawingSurface -> opens right Peek Details Panel
        Assert.True(board.TryGetCardRect("CHK-208", out var cardLocal));
        host.ClickPoint(new Point(surfRect.X + cardLocal.Center.X, surfRect.Y + cardLocal.Center.Y));
        Assert.Equal("CHK-208", board.SelectedCardId);
        Assert.NotNull(host.FindBySlot("arc-kanban-peek"));
        Assert.Equal(buildsBefore, board.BuildCount);

        // Toggle a subtask checkbox inside Peek drawer
        var beforeCard = board.Cards.First(c => c.Id == "CHK-208");
        int doneBefore = beforeCard.Subtasks!.Count(s => s.Done);
        var checkboxes = host.FindAll(static e => string.Equals(e.GetAttribute("data-slot"), "arc-checkbox", StringComparison.Ordinal));
        Assert.NotEmpty(checkboxes);
        // Click an unchecked subtask checkbox
        var uncheckedBox = checkboxes.First(e => string.Equals(e.GetAttribute("aria-checked"), "false", StringComparison.Ordinal));
        host.Click(uncheckedBox);

        var afterSubCard = board.Cards.First(c => c.Id == "CHK-208");
        Assert.Equal(doneBefore + 1, afterSubCard.Subtasks!.Count(s => s.Done));
        Assert.Equal(buildsBefore, board.BuildCount);

        // Post a comment & verify activity feed + comment count increment
        int commentsBefore = afterSubCard.CommentCount;
        int actBefore = board.GetCardActivity("CHK-208").Count;
        board.AddComment("CHK-208", "Verified checkout flow on Safari iOS.");
        host.Frame();

        var afterCommentCard = board.Cards.First(c => c.Id == "CHK-208");
        Assert.Equal(commentsBefore + 1, afterCommentCard.CommentCount);
        Assert.Equal(actBefore + 1, board.GetCardActivity("CHK-208").Count);
        Assert.Contains(board.GetCardActivity("CHK-208"), a => a.Kind == "comment" && a.Text.Contains("Safari iOS", StringComparison.Ordinal));
        Assert.Equal(buildsBefore, board.BuildCount);

        // Keyboard navigation & Escape close on board surface
        surface.Focus();
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Escape, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        Assert.Null(board.SelectedCardId);
        Assert.Equal(buildsBefore, board.BuildCount);

        // ArrowRight + Enter opens focused card
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(32)));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(48)));
        host.Frame();
        Assert.NotNull(board.SelectedCardId);
        Assert.Equal(buildsBefore, board.BuildCount);

        // Reduced motion never starts an idle timer
        Assert.False(board.IsAnimationLoopActive);
        Assert.Equal(0, board.FrameTickCount);
    }

    [Fact]
    public void LightDarkNarrow_RenderCleanly_AndOptionalSnapshotsExport()
    {
        // Wide Light
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            host.Mount(new KanbanBoard { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }

        // Wide Dark
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new KanbanBoard { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.Black) > 5000);
        }

        // Narrow Light
        using (var host = new BlocksAndMobileHost(width: 440f, height: 840f))
        {
            host.Mount(new KanbanBoard { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 3000);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light (Checkout v3 with CHK-208 peek closed so all 4 columns shine)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new KanbanBoard { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "kanban_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (with CHK-208 Peek Details Panel open!)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                KanbanBoard? kb = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new KanbanBoard { MotionLevel = ArcMotionLevel.Reduced, OnReady = b => kb = b }],
                });
                kb!.SelectCard("CHK-208");
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "kanban_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (440px responsive layout)
            using (var host = new BlocksAndMobileHost(width: 440f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new KanbanBoard { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "kanban_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }
}
