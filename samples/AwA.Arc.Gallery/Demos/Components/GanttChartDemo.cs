using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class GanttChartDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("gantt-chart", BuildSpec);

    private static readonly DateTimeOffset s_base = new(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);

    private static readonly GanttTask[] s_tasks =
    [
        new("phase-1", "Release 0.4", s_base, s_base.AddDays(1), IsSummary: true),
        new("t1", "Spec & Design", s_base, s_base.AddDays(3), Progress: 1.0, ParentId: "phase-1"),
        new("t2", "Core Implementation", s_base.AddDays(3), s_base.AddDays(10), Progress: 0.6, ParentId: "phase-1"),
        new("t3", "Docs & Gallery", s_base.AddDays(4), s_base.AddDays(8), Progress: 0.4, ParentId: "phase-1"),
        new("t4", "GA Launch", s_base.AddDays(10), s_base.AddDays(11), Progress: 0.0, ParentId: "phase-1"),
    ];

    private static readonly GanttDependency[] s_deps =
    [
        new("d1", "t1", "t2"),
        new("d2", "t1", "t3"),
        new("d3", "t2", "t4"),
        new("d4", "t3", "t4"),
    ];

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Virtualized WBS Gantt chart",
                    "Multi-level WBS summary rollups, Hour/Day/Week/Month/Quarter zoom scales, drag move/resize/progress, dependency links, and critical path highlighting.",
                    _ => new GanttChart
                    {
                        Class = "w-full",
                        Tasks = s_tasks,
                        Dependencies = s_deps,
                        Height = 360f,
                    },
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    new GanttChart
                    {
                        Tasks = tasks,
                        Dependencies = dependencies,
                        Height = 360f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Tasks", "IReadOnlyList<GanttTask>", "[]", "WBS tasks with summary rollups, progress, and baseline dates."),
                new("Dependencies", "IReadOnlyList<GanttDependency>", "[]", "Task-to-task links used for critical path calculation."),
                new("Calendar", "GanttWorkingCalendar?", "Default", "Working days and holiday calendar."),
                new("ZoomLevel", "GanttZoomLevel", "Day", "Hour, Day, Week, Month, or Quarter timeline scale."),
                new("Height", "float", "—", "Viewport height in logical pixels."),
            ]);
    }
}
