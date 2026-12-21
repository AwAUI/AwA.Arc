using AwAUI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class GanttChartTests
{
    private static readonly DateTimeOffset BaseMon = new(2026, 11, 2, 9, 0, 0, TimeSpan.Zero); // Monday

    [Fact]
    public void WorkingCalendar_SkipsWeekendsAndHolidays()
    {
        var holiday = new DateOnly(2026, 11, 4); // Wednesday
        var cal = new GanttWorkingCalendar
        {
            Holidays = new HashSet<DateOnly> { holiday },
            SkipNonWorkingDays = true,
        };

        Assert.False(cal.IsWorkingDay(holiday));
        Assert.False(cal.IsWorkingDay(new DateOnly(2026, 11, 7))); // Saturday
        Assert.False(cal.IsWorkingDay(new DateOnly(2026, 11, 8))); // Sunday
        Assert.Equal(new DateOnly(2026, 11, 5), cal.NextWorkingDay(holiday));

        // Mon Nov 2 + 3 working days => Tue(1), skip Wed holiday, Thu(2), Fri(3) => Fri Nov 6
        var end = cal.AddWorkingDays(new DateOnly(2026, 11, 2), 3);
        Assert.Equal(new DateOnly(2026, 11, 6), end);

        // Count working days Mon Nov 2..Mon Nov 9 exclusive: Mon, Tue, Thu, Fri = 4
        Assert.Equal(4, cal.CountWorkingDays(new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 9)));
    }

    [Fact]
    public void CriticalPath_ComputesZeroFloatChainAndDetectsCycles()
    {
        var tasks = new List<GanttTask>
        {
            new("a", "Spec", BaseMon, BaseMon.AddDays(2)),
            new("b", "Backend", BaseMon.AddDays(2), BaseMon.AddDays(7)), // 5d critical
            new("c", "Copy", BaseMon.AddDays(2), BaseMon.AddDays(3)),    // 1d slack
            new("d", "Launch", BaseMon.AddDays(7), BaseMon.AddDays(8)),
        };
        var deps = new List<GanttDependency>
        {
            new("d1", "a", "b"),
            new("d2", "a", "c"),
            new("d3", "b", "d"),
            new("d4", "c", "d"),
        };

        var cal = new GanttWorkingCalendar { SkipNonWorkingDays = false };
        var cpm = GanttEngine.ComputeCriticalPath(tasks, deps, cal);

        Assert.False(cpm.HasCycle);
        Assert.Contains("a", cpm.CriticalTaskIds);
        Assert.Contains("b", cpm.CriticalTaskIds);
        Assert.Contains("d", cpm.CriticalTaskIds);
        Assert.DoesNotContain("c", cpm.CriticalTaskIds);
        Assert.True(cpm.TotalFloat["c"] >= TimeSpan.FromDays(3.9));
        Assert.Contains("d1", cpm.CriticalDependencyIds);
        Assert.Contains("d3", cpm.CriticalDependencyIds);
        Assert.DoesNotContain("d2", cpm.CriticalDependencyIds);

        Assert.True(GanttEngine.WouldCreateCycle(deps, "d", "a"));
        Assert.False(GanttEngine.WouldCreateCycle(deps, "c", "b"));

        var cyclic = new List<GanttDependency>(deps) { new("cyc", "d", "a") };
        var cycResult = GanttEngine.ComputeCriticalPath(tasks, cyclic, cal);
        Assert.True(cycResult.HasCycle);
        Assert.NotEmpty(cycResult.CycleTaskIds);
    }

    [Fact]
    public void BuildRows_FlattensMultiLevelWbsWithSummaryRollupsAndCollapse()
    {
        var tasks = new List<GanttTask>
        {
            new("p", "Program", BaseMon, BaseMon.AddDays(1), IsSummary: true),
            new("p1", "Phase 1", BaseMon, BaseMon.AddDays(1), ParentId: "p", IsSummary: true),
            new("t1", "Design", BaseMon, BaseMon.AddDays(2), Progress: 1.0, ParentId: "p1"),
            new("t2", "Build", BaseMon.AddDays(2), BaseMon.AddDays(6), Progress: 0.5, ParentId: "p1"),
        };

        var rows = GanttEngine.BuildRows(tasks, new HashSet<string>(StringComparer.Ordinal));
        Assert.Equal(4, rows.Count);
        Assert.Equal("1", rows[0].WbsCode);
        Assert.Equal("1.1", rows[1].WbsCode);
        Assert.Equal("1.1.1", rows[2].WbsCode);
        Assert.Equal("1.1.2", rows[3].WbsCode);
        Assert.Equal(BaseMon.AddDays(6), rows[0].EffectiveEnd);
        // Weighted progress: (2*1.0 + 4*0.5)/6 = 4/6 = 0.6667
        Assert.InRange(rows[0].EffectiveProgress, 0.65, 0.68);

        var collapsed = GanttEngine.BuildRows(tasks, new HashSet<string>(StringComparer.Ordinal) { "p1" });
        Assert.Equal(2, collapsed.Count);
    }

    [Fact]
    public void GanttChart_VirtualizesLargeDatasetAndHandlesMutations()
    {
        var bigTasks = new List<GanttTask>(2000);
        for (int i = 0; i < 2000; i++)
        {
            var s = BaseMon.AddDays(i % 180);
            bigTasks.Add(new GanttTask($"t-{i}", $"Task {i}", s, s.AddDays(4), Progress: 0.4, BaselineStart: s, BaselineEnd: s.AddDays(5)));
        }

        GanttChart? chart = null;
        GanttDependencyCreateEvent? depCreated = null;
        GanttTaskChangeEvent? taskChanged = null;

        chart = new GanttChart
        {
            Tasks = bigTasks,
            Dependencies = [new GanttDependency("d1", "t-0", "t-1")],
            Today = BaseMon.AddDays(5),
            Zoom = GanttZoomLevel.Day,
            Height = 420,
            OnDependencyCreate = e => depCreated = e,
            OnTaskChange = e => taskChanged = e,
        };

        using var host = new PlanningHost(1024, 520);
        host.Mount(chart);
        using var bmp = host.RenderBitmap(Color.White);

        Assert.True(PlanningHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.Equal(2000, chart.TotalRowCount);
        Assert.InRange(chart.LastPaintedRowCount, 1, 30);
        Assert.InRange(chart.LastPaintedColumnCount, 1, 60);

        chart.SetZoom(GanttZoomLevel.Quarter);
        Assert.Equal(GanttZoomLevel.Quarter, chart.ActiveZoom);
        chart.SetZoom(GanttZoomLevel.Hour);
        Assert.Equal(GanttZoomLevel.Hour, chart.ActiveZoom);

        Assert.True(chart.TryCreateDependency("t-1", "t-2"));
        Assert.NotNull(depCreated);
        Assert.False(chart.TryCreateDependency("t-2", "t-0")); // cycle rejected!

        chart.UpdateTaskProgress("t-0", 0.75);
        Assert.NotNull(taskChanged);
        Assert.Equal(0.75, taskChanged!.Task.Progress);
    }
}
