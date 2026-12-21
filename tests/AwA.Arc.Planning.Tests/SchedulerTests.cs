using AwAUI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class SchedulerTests
{
    private static readonly DateTimeOffset BaseMon = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero); // Monday

    [Fact]
    public void RRule_ParseAndFormatRoundTripsAndExpandsWithExceptions()
    {
        var rule = SchedulerRecurrenceRule.ParseRRule("FREQ=WEEKLY;INTERVAL=1;BYDAY=MO,WE,FR;COUNT=5");
        Assert.NotNull(rule);
        Assert.Equal(SchedulerRecurrenceFrequency.Weekly, rule!.Frequency);
        Assert.Equal(5, rule.Count);
        Assert.Equal("FREQ=WEEKLY;COUNT=5;BYDAY=MO,WE,FR", rule.ToRRuleString());

        var withEx = rule with { Exceptions = [new DateOnly(2026, 11, 4)] }; // skip Wed Nov 4
        var ev = new SchedulerEvent("standup", "Standup", BaseMon, BaseMon.AddMinutes(30), Recurrence: withEx);
        var occs = SchedulerEngine.ExpandOccurrences([ev], BaseMon.AddDays(-1), BaseMon.AddDays(21));

        // 5 generated (Mon 2, Wed 4 [skipped], Fri 6, Mon 9, Wed 11) => 4 visible
        Assert.Equal(4, occs.Count);
        Assert.DoesNotContain(occs, o => DateOnly.FromDateTime(o.Start.Date) == new DateOnly(2026, 11, 4));
    }

    [Fact]
    public void MonthlyRecurrence_ClampsDay31ToEndOfFebruary()
    {
        var jan31 = new DateTimeOffset(2026, 1, 31, 9, 0, 0, TimeSpan.Zero);
        var ev = new SchedulerEvent("bill", "Billing", jan31, jan31.AddHours(1),
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Monthly, Count: 3, ByMonthDay: 31));
        var occs = SchedulerEngine.ExpandOccurrences([ev], jan31.AddDays(-1), jan31.AddMonths(4));

        Assert.Equal(3, occs.Count);
        Assert.Equal(new DateOnly(2026, 1, 31), DateOnly.FromDateTime(occs[0].Start.Date));
        Assert.Equal(new DateOnly(2026, 2, 28), DateOnly.FromDateTime(occs[1].Start.Date));
        Assert.Equal(new DateOnly(2026, 3, 31), DateOnly.FromDateTime(occs[2].Start.Date));
    }

    [Fact]
    public void ConflictDetection_RespectsResourceCapacityAndClustersOverlaps()
    {
        var resources = new List<SchedulerResource>
        {
            new("room-a", "Room A", Capacity: 1),
            new("room-b", "Room B", Capacity: 2),
        };
        var events = new List<SchedulerEvent>
        {
            new("e1", "Sync 1", BaseMon, BaseMon.AddHours(2), ResourceId: "room-a"),
            new("e2", "Sync 2", BaseMon.AddMinutes(30), BaseMon.AddHours(2), ResourceId: "room-a"),
            new("e3", "All day", BaseMon, BaseMon.AddHours(8), IsAllDay: true, ResourceId: "room-a"),
            new("e4", "Pair 1", BaseMon, BaseMon.AddHours(1), ResourceId: "room-b"),
            new("e5", "Pair 2", BaseMon, BaseMon.AddHours(1), ResourceId: "room-b"),
        };

        var occs = SchedulerEngine.ExpandOccurrences(events, BaseMon.AddDays(-1), BaseMon.AddDays(1));
        var (annotated, conflicts) = SchedulerEngine.DetectConflicts(occs, resources);

        Assert.Single(conflicts);
        Assert.Equal("room-a", conflicts[0].ResourceId);
        Assert.True(annotated.First(o => o.SourceEvent.Id == "e1").HasConflict);
        Assert.True(annotated.First(o => o.SourceEvent.Id == "e2").HasConflict);
        Assert.False(annotated.First(o => o.SourceEvent.Id == "e4").HasConflict); // capacity 2!

        var roomACluster = SchedulerEngine.LayoutOverlapClusters(annotated.Where(o => o.SourceEvent.ResourceId == "room-a" && !o.SourceEvent.IsAllDay).ToList());
        Assert.Equal(2, roomACluster[0].ColumnCount);
        Assert.NotEqual(roomACluster[0].ColumnIndex, roomACluster[1].ColumnIndex);
    }

    [Fact]
    public void Scheduler_RendersAllSixViewsAndHandlesRecurringSingleVsSeriesEdit()
    {
        var resources = new List<SchedulerResource>
        {
            new("r1", "Atlas Room"),
            new("r2", "Orion Room"),
        };
        var events = new List<SchedulerEvent>
        {
            new("rec", "Weekly Review", BaseMon, BaseMon.AddHours(1), ResourceId: "r1",
                Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Count: 4)),
            new("ov", "Overlap Call", BaseMon.AddMinutes(30), BaseMon.AddMinutes(90), ResourceId: "r1"),
        };

        SchedulerEventChangeEvent? lastChange = null;
        var scheduler = new Scheduler
        {
            Events = events,
            Resources = resources,
            Date = new DateOnly(2026, 11, 2),
            View = SchedulerView.Week,
            Height = 460,
            OnEventChange = e => lastChange = e,
        };

        using var host = new PlanningHost(1024, 620);
        host.Mount(scheduler);
        Assert.True(scheduler.ConflictCount >= 1);

        foreach (var v in Enum.GetValues<SchedulerView>())
        {
            scheduler.SetView(v);
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(PlanningHost.CountNonColorPixels(bmp, Color.White) > 500, $"View {v} rendered blank.");
        }

        // Cross-resource single occurrence move on recurring event
        scheduler.SetView(SchedulerView.ResourceTimeline);
        host.Frame();
        var recOcc = scheduler.VisibleOccurrences.First(o => o.SourceEvent.Id == "rec");
        scheduler.RequestEventChange(recOcc, recOcc.Start.AddHours(2), recOcc.End.AddHours(2), "r2", scope: null);
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-scheduler-scope-prompt"));

        scheduler.CommitPendingScope(SchedulerEditScope.Single);
        host.Frame();
        Assert.NotNull(lastChange);
        Assert.Equal(SchedulerEditScope.Single, lastChange!.Scope);
        Assert.Equal("r2", lastChange.NewResourceId);
        // Conflict cleared because moved to Room Orion!
        Assert.Equal(0, scheduler.ConflictCount);
    }
}
