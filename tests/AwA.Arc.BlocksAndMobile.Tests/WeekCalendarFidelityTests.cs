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
public sealed class WeekCalendarFidelityTests
{
    private static Element FindExactButton(BlocksAndMobileHost host, string label)
    {
        var btn = host.FindAll(e =>
            string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase)
            && string.Equals(e.TextContent.Trim(), label, StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(btn);
        return btn!;
    }

    [Fact]
    public void OfficialDataset_And_Formatting_MatchReferenceSpec()
    {
        Assert.Equal(8, WeekCalendar.DefaultCalendars.Count);
        Assert.Equal("work", WeekCalendar.DefaultCalendars[0].Id);
        Assert.Equal("Northwind", WeekCalendar.DefaultCalendars[0].Name);
        Assert.True(WeekCalendar.DefaultCalendars.Single(c => c.Id == "marcus").DefaultHidden);
        Assert.True(WeekCalendar.DefaultCalendars.Single(c => c.Id == "marcus").ReadOnly);
        Assert.True(WeekCalendar.DefaultCalendars.Single(c => c.Id == "sofia").DefaultHidden);
        Assert.True(WeekCalendar.DefaultCalendars.Single(c => c.Id == "sofia").ReadOnly);

        var events = WeekCalendar.CreateDefaultEvents();
        Assert.True(events.Count >= 40);
        Assert.Contains(events, e => e.Id == "all-wythe" && e.IsAllDay && e.SpanDays == 3);
        Assert.Contains(events, e => e.Id == "wk-tue-mateo" && e.Rsvp == "pending" && e.Conference is not null);
        Assert.Contains(events, e => e.Id == "tm-marcus-1" && e.CalendarId == "marcus");

        Assert.Equal("10 \u2013 11:30 AM", WeekCalendar.FormatTimeRange(10 * 60, 11 * 60 + 30));
        Assert.Equal("11:30 AM \u2013 1 PM", WeekCalendar.FormatTimeRange(11 * 60 + 30, 13 * 60));
        Assert.Equal("1 hr 30 min", WeekCalendar.FormatDuration(90));
        Assert.Equal("45 min", WeekCalendar.FormatDuration(45));
    }

    [Fact]
    public void ViewModes_Navigation_Calendars_Teammates_And_OverlapLayout_WorkWithZeroRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1240f, height: 860f);
        WeekCalendar? cal = null;

        host.Mount(new WeekCalendar
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = c => cal = c,
        });

        Assert.NotNull(cal);
        Assert.NotNull(host.FindBySlot("arc-screen-week-calendar"));
        Assert.Single(host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Equal("week", cal!.ActiveView);
        Assert.Equal(7, cal.VisibleDays.Count);
        Assert.Equal(new DateOnly(2026, 11, 9), cal.VisibleDays[0]);
        Assert.False(cal.IsAnimationLoopActive);

        // Idle check: zero animation ticks while at rest
        int idleTicks = cal.FrameTickCount;
        for (int i = 0; i < 12; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, cal.FrameTickCount);

        int buildsBefore = cal.BuildCount;

        // Overlap column layout check: Monday 14:00 Pricing sync & Quick sync with Daniel must split width side-by-side!
        Assert.True(cal.TryGetEventRect("wk-mon-pricing", out var pricingRect));
        Assert.True(cal.TryGetEventRect("wk-mon-daniel", out var danielRect));
        Assert.True(pricingRect.Right <= danielRect.Left + 2f || danielRect.Right <= pricingRect.Left + 2f,
            $"Overlapping Monday events should sit side-by-side: pricing={pricingRect}, daniel={danielRect}");

        // Switch through all 5 view modes via toolbar SegmentedControl buttons
        host.Click(FindExactButton(host, "Work week"));
        Assert.Equal("workweek", cal.ActiveView);
        Assert.Equal(5, cal.VisibleDays.Count);
        Assert.Equal(buildsBefore, cal.BuildCount);

        host.Click(FindExactButton(host, "3 days"));
        Assert.Equal("3day", cal.ActiveView);
        Assert.Equal(3, cal.VisibleDays.Count);
        Assert.Equal(buildsBefore, cal.BuildCount);

        host.Click(FindExactButton(host, "Day"));
        Assert.Equal("day", cal.ActiveView);
        Assert.Single(cal.VisibleDays);
        Assert.Equal(buildsBefore, cal.BuildCount);

        host.Click(FindExactButton(host, "Agenda"));
        Assert.Equal("agenda", cal.ActiveView);
        Assert.Equal(7, cal.VisibleDays.Count);
        Assert.True(cal.TryGetEventRect("wk-mon-pricing", out _));
        Assert.Equal(buildsBefore, cal.BuildCount);

        host.Click(FindExactButton(host, "Week"));
        Assert.Equal("week", cal.ActiveView);
        Assert.Equal(7, cal.VisibleDays.Count);
        Assert.Equal(buildsBefore, cal.BuildCount);

        // Prev / Next / Today stepper navigation + spring animation settles to zero idle timers
        var nextBtn = host.FindAll(static e => string.Equals(e.GetAttribute("aria-label"), "Next", StringComparison.Ordinal)).First();
        var prevBtn = host.FindAll(static e => string.Equals(e.GetAttribute("aria-label"), "Previous", StringComparison.Ordinal)).First();

        host.Click(nextBtn);
        Assert.Equal(new DateOnly(2026, 11, 16), cal.VisibleDays[0]);
        Assert.Equal(buildsBefore, cal.BuildCount);
        Assert.True(cal.IsAnimationLoopActive);

        for (int i = 0; i < 90; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(cal.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, cal.BuildCount);

        host.Click(FindExactButton(host, "Today"));
        Assert.Equal(new DateOnly(2026, 11, 9), cal.VisibleDays[0]);
        Assert.Equal(buildsBefore, cal.BuildCount);

        host.Click(prevBtn);
        Assert.Equal(new DateOnly(2026, 11, 2), cal.VisibleDays[0]);
        host.Click(FindExactButton(host, "Today"));
        Assert.Equal(new DateOnly(2026, 11, 9), cal.VisibleDays[0]);

        for (int i = 0; i < 90; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(cal.IsAnimationLoopActive);
        Assert.Equal(buildsBefore, cal.BuildCount);

        // Toggle My Calendar ("work" = Northwind) off and back on
        var workToggle = host.FindAll(static e => string.Equals(e.GetAttribute("data-calendar-id"), "work", StringComparison.Ordinal)).First();
        host.Click(workToggle);
        Assert.Contains("work", cal.HiddenCalendarIds);
        Assert.False(cal.TryGetEventRect("wk-mon-pricing", out _));
        Assert.Equal(buildsBefore, cal.BuildCount);

        workToggle = host.FindAll(static e => string.Equals(e.GetAttribute("data-calendar-id"), "work", StringComparison.Ordinal)).First();
        host.Click(workToggle);
        Assert.DoesNotContain("work", cal.HiddenCalendarIds);
        Assert.True(cal.TryGetEventRect("wk-mon-pricing", out _));

        // Toggle Teammate overlay ("marcus" = Marcus Johnson) on -> read-only hatched events appear
        Assert.False(cal.TryGetEventRect("tm-marcus-1", out _));
        var marcusToggle = host.FindAll(static e => string.Equals(e.GetAttribute("data-calendar-id"), "marcus", StringComparison.Ordinal)).First();
        host.Click(marcusToggle);
        Assert.DoesNotContain("marcus", cal.HiddenCalendarIds);
        Assert.True(cal.TryGetEventRect("tm-marcus-1", out _));
        Assert.Equal(buildsBefore, cal.BuildCount);

        // Collapsible all-day strip toggle expands & collapses cleanly
        Assert.True(cal.TryGetAllDayToggleRect(out var allDayToggleRect));
        var surf = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surf.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surf.GetBoundingClientRect();
        Assert.False(cal.TryGetEventRect("all-mom", out _)); // lane 2 collapsed initially
        host.ClickPoint(new Point(surfRect.X + allDayToggleRect.X + 12f, surfRect.Y + allDayToggleRect.Y + 12f));
        Assert.True(cal.TryGetEventRect("all-mom", out _));  // lane 2 revealed after expand
        Assert.Equal(buildsBefore, cal.BuildCount);
    }

    [Fact]
    public void DirectPointerDrag_CreateMoveResize_Rsvp_And_Undo_HaveZeroBuildRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1240f, height: 860f);
        WeekCalendar? cal = null;
        TimeSpan inputTime = TimeSpan.FromSeconds(1);

        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;
        host.Mount(new WeekCalendar
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = c => cal = c,
        });

        Assert.NotNull(cal);
        var surf = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var surfRect = surf.BoundingRect;
        if (!surfRect.IsFinite) surfRect = surf.GetBoundingClientRect();

        void Dispatch(RawPointerEventType type, Point clientPt, PointerButtons changed, PointerButtons buttons)
        {
            inputTime += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, clientPt, changed, buttons, KeyModifiers.None, inputTime));
            host.Frame();
        }

        Point ToClient(Point local) => new(surfRect.X + local.X, surfRect.Y + local.Y);

        int buildsBefore = cal!.BuildCount;
        int initialEventCount = cal.Events.Count;

        // 1. Drag-to-Create on empty Saturday afternoon slot (dayIndex=5, 13:00 -> 14:30)
        Assert.True(cal.TryGetSlotPoint(5, 13 * 60, out var createStartLocal));
        Assert.True(cal.TryGetSlotPoint(5, 14 * 60 + 30, out var createEndLocal));

        int paintsBeforeDrag = cal.PaintCount;
        Dispatch(RawPointerEventType.Move, ToClient(createStartLocal), PointerButtons.None, PointerButtons.None);
        Dispatch(RawPointerEventType.Down, ToClient(createStartLocal), PointerButtons.Left, PointerButtons.Left);
        Dispatch(RawPointerEventType.Move, ToClient(createEndLocal), PointerButtons.None, PointerButtons.Left);

        Assert.True(cal.IsDragActive);
        Assert.Equal("1 \u2013 2:30 PM", cal.ActiveDragLabel);
        Assert.Equal(buildsBefore, cal.BuildCount);
        Assert.True(cal.PaintCount > paintsBeforeDrag);

        Dispatch(RawPointerEventType.Up, ToClient(createEndLocal), PointerButtons.Left, PointerButtons.None);

        Assert.False(cal.IsDragActive);
        Assert.Equal(initialEventCount + 1, cal.Events.Count);
        Assert.True(cal.IsInspectorOpen);
        Assert.True(cal.HasUndoToast);
        Assert.Equal(buildsBefore, cal.BuildCount);

        var created = cal.Events[^1];
        Assert.Equal(new DateOnly(2026, 11, 14), created.Date);
        Assert.Equal(13 * 60, created.StartMinute);
        Assert.Equal(14 * 60 + 30, created.EndMinute);

        cal.CloseInspector();
        host.Frame();

        // 2. Drag-to-Move existing event ("wk-mon-pricing": Mon 14:00-15:00 -> Tue 15:00-16:00)
        Assert.True(cal.TryGetEventRect("wk-mon-pricing", out var pricingRect));
        var moveFromLocal = new Point(pricingRect.X + pricingRect.Width * 0.5f, pricingRect.Y + 12f);
        Assert.True(cal.TryGetSlotPoint(1, 15 * 60 + 15, out var moveToLocal));

        Dispatch(RawPointerEventType.Move, ToClient(moveFromLocal), PointerButtons.None, PointerButtons.None);
        Dispatch(RawPointerEventType.Down, ToClient(moveFromLocal), PointerButtons.Left, PointerButtons.Left);
        Dispatch(RawPointerEventType.Move, ToClient(moveToLocal), PointerButtons.None, PointerButtons.Left);

        Assert.True(cal.IsDragActive);
        Assert.Equal(buildsBefore, cal.BuildCount);

        Dispatch(RawPointerEventType.Up, ToClient(moveToLocal), PointerButtons.Left, PointerButtons.None);

        var movedPricing = cal.Events.Single(e => e.Id == "wk-mon-pricing");
        Assert.Equal(new DateOnly(2026, 11, 10), movedPricing.Date);
        Assert.Equal(15 * 60, movedPricing.StartMinute);
        Assert.Equal(16 * 60, movedPricing.EndMinute);
        Assert.True(cal.HasUndoToast);
        Assert.Equal(buildsBefore, cal.BuildCount);

        // 3. Drag-to-Resize bottom handle of "wk-mon-pricing" (+1 hour -> 15:00-17:00)
        Assert.True(cal.TryGetEventRect("wk-mon-pricing", out var movedRect));
        var resizeStartLocal = new Point(movedRect.X + movedRect.Width * 0.5f, movedRect.Bottom - 3f);
        var resizeEndLocal = new Point(resizeStartLocal.X, resizeStartLocal.Y + 48f);

        Dispatch(RawPointerEventType.Move, ToClient(resizeStartLocal), PointerButtons.None, PointerButtons.None);
        Dispatch(RawPointerEventType.Down, ToClient(resizeStartLocal), PointerButtons.Left, PointerButtons.Left);
        Dispatch(RawPointerEventType.Move, ToClient(resizeEndLocal), PointerButtons.None, PointerButtons.Left);

        Assert.True(cal.IsDragActive);
        Assert.Equal("3 \u2013 5 PM", cal.ActiveDragLabel);
        Assert.Equal(buildsBefore, cal.BuildCount);

        Dispatch(RawPointerEventType.Up, ToClient(resizeEndLocal), PointerButtons.Left, PointerButtons.None);

        var resizedPricing = cal.Events.Single(e => e.Id == "wk-mon-pricing");
        Assert.Equal(15 * 60, resizedPricing.StartMinute);
        Assert.Equal(17 * 60, resizedPricing.EndMinute);
        Assert.Equal(buildsBefore, cal.BuildCount);

        // 4. Click pending RSVP event ("wk-tue-mateo") -> open Inspector -> Copy link -> RSVP Yes -> Undo!
        Assert.True(cal.TryGetEventRect("wk-tue-mateo", out var mateoRect));
        host.ClickPoint(ToClient(new Point(mateoRect.X + mateoRect.Width * 0.5f, mateoRect.Y + mateoRect.Height * 0.4f)));

        Assert.True(cal.IsInspectorOpen);
        Assert.NotNull(host.FindBySlot("arc-week-calendar-inspector"));
        Assert.Equal("wk-tue-mateo", cal.SelectedEventId);
        Assert.Equal(buildsBefore, cal.BuildCount);

        host.Click(FindExactButton(host, "Copy link"));
        Assert.NotNull(FindExactButton(host, "Copied"));

        host.Click(FindExactButton(host, "Yes"));
        Assert.Equal("yes", cal.Events.Single(e => e.Id == "wk-tue-mateo").Rsvp);
        Assert.True(cal.HasUndoToast);
        Assert.Equal(buildsBefore, cal.BuildCount);

        // Undo restores RSVP back to "pending"
        host.Click(FindExactButton(host, "Undo"));
        Assert.Equal("pending", cal.Events.Single(e => e.Id == "wk-tue-mateo").Rsvp);
        Assert.False(cal.HasUndoToast);
        Assert.Equal(buildsBefore, cal.BuildCount);

        // The copied state belongs to the previous meeting.
        cal.OpenEvent("wk-tue-stripe");
        host.Frame();
        Assert.NotNull(FindExactButton(host, "Copy link"));
        Assert.Empty(diagnostics);

        // Delete + Undo restores deleted event
        cal.OpenEvent("wk-tue-dentist");
        host.Frame();
        host.Click(FindExactButton(host, "Delete"));
        Assert.DoesNotContain(cal.Events, e => e.Id == "wk-tue-dentist");
        Assert.True(cal.HasUndoToast);

        host.Click(FindExactButton(host, "Undo"));
        Assert.Contains(cal.Events, e => e.Id == "wk-tue-dentist");
        Assert.Equal(buildsBefore, cal.BuildCount);
        Assert.False(cal.IsAnimationLoopActive);
        Assert.Equal(0, cal.FrameTickCount);
    }

    [Fact]
    public void LightDarkNarrow_RenderCleanly_And_OptionalSnapshotExport()
    {
        // Narrow Light
        using (var host = new BlocksAndMobileHost(width: 440f, height: 860f))
        {
            host.Mount(new WeekCalendar { DefaultView = "3day", MotionLevel = ArcMotionLevel.Reduced });
            Assert.NotNull(host.FindBySlot("arc-screen-week-calendar"));
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 3000);
        }

        // Wide Dark
        using (var host = new BlocksAndMobileHost(width: 1240f, height: 860f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new WeekCalendar { MotionLevel = ArcMotionLevel.Reduced });
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.Black) > 5000);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light
            using (var host = new BlocksAndMobileHost(width: 1240f, height: 860f))
            {
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new WeekCalendar { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "week_wide_light.png"), PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (with Marcus teammate overlay ON & Inspector open)
            using (var host = new BlocksAndMobileHost(width: 1240f, height: 860f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                WeekCalendar? wc = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new WeekCalendar { MotionLevel = ArcMotionLevel.Reduced, OnReady = c => wc = c }],
                });
                wc!.ToggleCalendar("marcus");
                wc.OpenEvent("wk-tue-mateo");
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "week_wide_dark.png"), PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (440px, 3-day view)
            using (var host = new BlocksAndMobileHost(width: 440f, height: 860f))
            {
                host.Mount(new Div
                {
                    Class = "p-2.5 bg-background",
                    Children = [new WeekCalendar { DefaultView = "3day", MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(Path.Combine(snapDir, "week_narrow_light.png"), PngCodec.Encode(bmp));
            }
        }
    }
}
