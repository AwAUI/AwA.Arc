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
public sealed class MonthCalendarFidelityTests
{
    [Fact]
    public void OfficialDataset_And_Formatting_MatchReferenceSpec()
    {
        Assert.Equal(new DateOnly(2026, 11, 12), MonthCalendar.DefaultToday);
        Assert.Equal(5, MonthCalendar.DefaultCalendars.Count);
        Assert.Equal(12, MonthCalendar.DefaultPeople.Count);
        Assert.Equal(48, MonthCalendar.DefaultEvents.Count);
        Assert.Equal(3, MonthCalendar.DefaultEvents.Count(e => e.Rsvp == MonthCalendarRsvp.Pending));
        Assert.True(MonthCalendar.DefaultEvents.Count(e => e.IsMultiDay) >= 4);

        // Compact & 12h/24h InvariantCulture time & duration formatting
        Assert.Equal("9:30a", MonthCalendar.FormatShortTime(9 * 60 + 30));
        Assert.Equal("2p", MonthCalendar.FormatShortTime(14 * 60));
        Assert.Equal("12p", MonthCalendar.FormatShortTime(12 * 60));
        Assert.Equal("9:30 AM", MonthCalendar.FormatTime12(9 * 60 + 30));
        Assert.Equal("2:00 PM", MonthCalendar.FormatTime12(14 * 60));
        Assert.Equal("14:05", MonthCalendar.FormatTime24(14 * 60 + 5));
        Assert.True(MonthCalendar.TryParseTime24("16:45", out int parsed));
        Assert.Equal(16 * 60 + 45, parsed);
        Assert.False(MonthCalendar.TryParseTime24("25:99", out _));
        Assert.Equal("1h 30m", MonthCalendar.FormatDuration(90));
        Assert.Equal("2h", MonthCalendar.FormatDuration(120));
        Assert.Equal("45m", MonthCalendar.FormatDuration(45));
    }

    [Fact]
    public void Navigation_Filters_Search_And_Views_OperateWithZeroShellRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        MonthCalendar? screen = null;

        host.Mount(new MonthCalendar
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.NotNull(host.FindBySlot("arc-screen-month-calendar"));
        Assert.Equal(new DateOnly(2026, 11, 1), screen!.VisibleMonth);
        Assert.Equal(new DateOnly(2026, 11, 12), screen.SelectedDate);
        Assert.Equal(3, screen.PendingInvitationCount);
        Assert.False(screen.IsAnimationLoopActive);

        // Single retained DrawingSurface renders the entire 35/42-cell month grid
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);

        // 1. Zero idle timers at rest
        int idleTicks = screen.FrameTickCount;
        for (int i = 0; i < 12; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, screen.FrameTickCount);
        Assert.False(screen.IsAnimationLoopActive);

        int buildsBefore = screen.BuildCount;

        // 2. Prev / Next / Today month navigation with 60Hz spring settling and 0 MonthCalendar rebuilds
        var prevBtn = host.FindBySlot("arc-month-prev");
        var nextBtn = host.FindBySlot("arc-month-next");
        var todayBtn = host.FindBySlot("arc-month-today");
        Assert.NotNull(prevBtn);
        Assert.NotNull(nextBtn);
        Assert.NotNull(todayBtn);

        host.Click(prevBtn!);
        Assert.Equal(new DateOnly(2026, 10, 1), screen.VisibleMonth);
        Assert.Equal(buildsBefore, screen.BuildCount);
        Assert.True(screen.IsAnimationLoopActive);

        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(nextBtn!);
        host.Click(nextBtn!);
        Assert.Equal(new DateOnly(2026, 12, 1), screen.VisibleMonth);
        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);

        host.Click(todayBtn!);
        Assert.Equal(new DateOnly(2026, 11, 1), screen.VisibleMonth);
        Assert.Equal(new DateOnly(2026, 11, 12), screen.SelectedDate);
        SettleClock(host, 90);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 3. Calendar toggle + "Only" solo filter
        var workToggle = host.FindBySlot("arc-month-cal-toggle-work");
        Assert.NotNull(workToggle);
        Assert.Equal("true", workToggle!.GetAttribute("aria-pressed"));
        host.Click(workToggle);
        Assert.Equal("false", host.FindBySlot("arc-month-cal-toggle-work")!.GetAttribute("aria-pressed"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        var launchOnly = host.FindBySlot("arc-month-cal-only-launch");
        Assert.NotNull(launchOnly);
        host.Click(launchOnly!);
        Assert.Equal("launch", screen.SoloCalendarId);
        Assert.Equal("All", host.FindBySlot("arc-month-cal-only-launch")!.TextContent);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Clicking "All" restores all calendars
        host.Click(host.FindBySlot("arc-month-cal-only-launch")!);
        Assert.Null(screen.SoloCalendarId);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Live search filtering without rebuilding MonthCalendar
        int paintsBeforeSearch = screen.PaintCount;
        screen.SetSearchQuery("Lumen");
        host.Frame();
        Assert.Equal("Lumen", screen.SearchQuery);
        Assert.Equal(buildsBefore, screen.BuildCount);
        Assert.True(screen.PaintCount > paintsBeforeSearch);
        screen.SetSearchQuery("");
        host.Frame();

        // 5. Upcoming & Invitations views + accepting an invite + Undo
        var upcomingNav = host.FindBySlot("arc-month-nav-upcoming");
        var invitesNav = host.FindBySlot("arc-month-nav-invites");
        var calNav = host.FindBySlot("arc-month-nav-calendar");
        Assert.NotNull(upcomingNav);
        Assert.NotNull(invitesNav);
        Assert.NotNull(calNav);

        host.Click(upcomingNav!);
        Assert.Equal("upcoming", screen.ActiveView);
        Assert.NotNull(host.FindBySlot("arc-month-upcoming-view"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        host.Click(invitesNav!);
        Assert.Equal("invites", screen.ActiveView);
        Assert.NotNull(host.FindBySlot("arc-month-invites-view"));
        Assert.Equal(3, screen.PendingInvitationCount);

        var acceptBtn = host.FindButtonByText("Accept");
        Assert.NotNull(acceptBtn);
        host.Click(acceptBtn!);
        Assert.Equal(2, screen.PendingInvitationCount);
        Assert.Equal(buildsBefore, screen.BuildCount);

        var undoBtn = host.FindBySlot("arc-month-toast-undo");
        Assert.NotNull(undoBtn);
        host.Click(undoBtn!);
        Assert.Equal(3, screen.PendingInvitationCount);

        host.Click(calNav!);
        Assert.Equal("calendar", screen.ActiveView);
        Assert.Equal(buildsBefore, screen.BuildCount);
    }

    [Fact]
    public void DayPanel_QuickBlock_EventDetail_And_DragToReschedule_WithZeroRebuilds_AndUndo()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        MonthCalendar? screen = null;

        host.Mount(new MonthCalendar
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        var surface = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();

        int buildsBefore = screen!.BuildCount;

        // 1. Click Nov 12 cell -> right Day Panel shows busy strip & free-gap Quick-Block
        Assert.NotNull(host.FindBySlot("arc-month-busy-strip"));
        var quickBlockBtn = host.FindBySlot("arc-month-quick-block");
        Assert.NotNull(quickBlockBtn);

        int countBeforeBlock = screen.Events.Count;
        host.Click(quickBlockBtn!);
        Assert.Equal(countBeforeBlock + 1, screen.Events.Count);
        Assert.Contains(screen.Events, e => e.Title == "Focus time" && e.StartDate == new DateOnly(2026, 11, 12));
        Assert.Equal(buildsBefore, screen.BuildCount);
        SettleClock(host, 90);

        // Undo removes the quick-blocked focus event
        var undoFocus = host.FindBySlot("arc-month-toast-undo");
        Assert.NotNull(undoFocus);
        host.Click(undoFocus!);
        Assert.Equal(countBeforeBlock, screen.Events.Count);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 2. Real pointer drag-to-reschedule on the retained DrawingSurface (e15 "Press kit review": Nov 10 -> Nov 13)
        surfRect = surface.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surface.GetBoundingClientRect();
        Assert.True(screen.TryGetEventChipRect("e15", out var chipLocalRect));
        Assert.True(screen.TryGetDayCellRect(new DateOnly(2026, 11, 13), out var targetLocalRect));

        var startPt = new Point(
            surfRect.X + chipLocalRect.X + chipLocalRect.Width * 0.5f,
            surfRect.Y + chipLocalRect.Y + chipLocalRect.Height * 0.5f);
        var midPt = new Point(
            (startPt.X + surfRect.X + targetLocalRect.X + targetLocalRect.Width * 0.5f) * 0.5f,
            startPt.Y + 8f);
        var endPt = new Point(
            surfRect.X + targetLocalRect.X + targetLocalRect.Width * 0.5f,
            surfRect.Y + targetLocalRect.Y + targetLocalRect.Height * 0.5f);

        int paintsBeforeDrag = screen.PaintCount;
        DispatchPointer(host, RawPointerEventType.Move, startPt, PointerButtons.None, PointerButtons.None);
        DispatchPointer(host, RawPointerEventType.Down, startPt, PointerButtons.Left, PointerButtons.Left);
        DispatchPointer(host, RawPointerEventType.Move, midPt, PointerButtons.None, PointerButtons.Left);
        host.Frame();
        DispatchPointer(host, RawPointerEventType.Move, endPt, PointerButtons.None, PointerButtons.Left);
        host.Frame();
        DispatchPointer(host, RawPointerEventType.Up, endPt, PointerButtons.Left, PointerButtons.None);
        host.Frame();

        var movedEv = screen.Events.First(e => e.Id == "e15");
        Assert.Equal(new DateOnly(2026, 11, 13), movedEv.StartDate);
        Assert.Equal(buildsBefore, screen.BuildCount);
        Assert.True(screen.PaintCount > paintsBeforeDrag);
        Assert.NotNull(screen.ToastMessage);
        Assert.Contains("Press kit review", screen.ToastMessage!, StringComparison.Ordinal);

        // Undo restores e15 back to Nov 10 with zero MonthCalendar rebuilds
        var undoDragBtn = host.FindBySlot("arc-month-toast-undo");
        Assert.NotNull(undoDragBtn);
        host.Click(undoDragBtn!);
        Assert.Equal(new DateOnly(2026, 11, 10), screen.Events.First(e => e.Id == "e15").StartDate);
        Assert.Equal(buildsBefore, screen.BuildCount);

        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);

        // 3. Click event chip without dragging -> opens Event Detail layer (Video CopyButton, Guests, Back, Delete + Undo)
        Assert.True(screen.TryGetEventChipRect("e15", out var restoredChipRect));
        host.ClickPoint(new Point(
            surfRect.X + restoredChipRect.X + restoredChipRect.Width * 0.5f,
            surfRect.Y + restoredChipRect.Y + restoredChipRect.Height * 0.5f));
        Assert.Equal("e15", screen.SelectedEventId);
        Assert.NotNull(host.FindBySlot("arc-month-event-pane"));
        Assert.NotNull(host.FindButtonByText("Copy link"));
        Assert.Equal(buildsBefore, screen.BuildCount);

        // Delete + Undo from Event Detail
        var deleteBtn = host.FindBySlot("arc-month-detail-delete");
        Assert.NotNull(deleteBtn);
        host.Click(deleteBtn!);
        Assert.DoesNotContain(screen.Events, e => e.Id == "e15");
        Assert.Null(screen.SelectedEventId);
        host.Click(host.FindBySlot("arc-month-toast-undo")!);
        Assert.Contains(screen.Events, e => e.Id == "e15");
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 4. Keyboard navigation on DrawingSurface (ArrowRight, ArrowDown, Enter)
        surface.Focus();
        host.Frame();
        var focusStart = screen.FocusedDate;
        DispatchKey(host, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(focusStart.AddDays(1), screen.FocusedDate);
        DispatchKey(host, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(focusStart.AddDays(8), screen.FocusedDate);
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        Assert.Equal(focusStart.AddDays(8), screen.SelectedDate);
        Assert.Equal(buildsBefore, screen.BuildCount);

        // 5. Shortcuts modal toggle & close
        var shortcutsBtn = host.FindBySlot("arc-month-shortcuts-btn");
        Assert.NotNull(shortcutsBtn);
        host.Click(shortcutsBtn!);
        Assert.True(screen.IsShortcutsOpen);
        Assert.NotNull(host.FindBySlot("arc-month-shortcuts-dialog"));
        screen.SetShortcutsOpen(false);
        host.Frame();
        Assert.False(screen.IsShortcutsOpen);

        SettleClock(host, 90);
        Assert.False(screen.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, screen.BuildCount);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void ReducedMotion_DarkTheme_NarrowLayout_And_OptionalSnapshots()
    {
        // Reduced motion + narrow dot-mode viewport (420px)
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            MonthCalendar? screen = null;
            host.Mount(new MonthCalendar
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = s => screen = s,
            });
            Assert.NotNull(screen);
            int builds = screen!.BuildCount;

            screen.NextMonth();
            host.Frame();
            Assert.Equal(new DateOnly(2026, 12, 1), screen.VisibleMonth);
            Assert.False(screen.IsAnimationLoopActive);
            Assert.Equal(0, screen.FrameTickCount);
            Assert.Equal(builds, screen.BuildCount);

            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 3000);
        }

        // Wide Dark theme
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new MonthCalendar { MotionLevel = ArcMotionLevel.Reduced });
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);
        }

        // Optional PNG snapshot export when AWA_SCREEN_SNAPSHOT_DIR is configured
        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light (1280x820, Today selected with busy strip + free gaps)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new MonthCalendar { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "month_wide_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x820, Event Detail layer open on "Design crit" with Zoom CopyButton & guests)
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                MonthCalendar? mc = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new MonthCalendar { MotionLevel = ArcMotionLevel.Reduced, OnReady = s => mc = s }],
                });
                mc!.OpenEvent("e21", new DateOnly(2026, 11, 12));
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "month_wide_dark.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (440x920, dot-mode calendar + day schedule)
            using (var host = new BlocksAndMobileHost(width: 440f, height: 920f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new MonthCalendar { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "month_narrow_light.png"), AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }

    private static void SettleClock(BlocksAndMobileHost host, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static void DispatchPointer(
        BlocksAndMobileHost host,
        RawPointerEventType type,
        Point pos,
        PointerButtons changed,
        PointerButtons buttons)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            type,
            PointerType.Mouse,
            1,
            pos,
            changed,
            buttons,
            KeyModifiers.None,
            host.Clock.Now));
    }

    private static void DispatchKey(BlocksAndMobileHost host, PhysicalKey physical, string logical)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            physical,
            KeyModifiers.None,
            isRepeat: false,
            nativeCode: 0,
            host.Clock.Now,
            logical));
        host.Frame();
    }
}
