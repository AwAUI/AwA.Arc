using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class SchedulerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("scheduler", BuildSpec);

    private static readonly DateTimeOffset s_mon = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);

    private static readonly SchedulerResource[] s_resources =
    [
        new("atlas", "Atlas Room", Capacity: 1),
        new("orion", "Orion Room", Capacity: 2),
    ];

    private static readonly SchedulerEvent[] s_events =
    [
        new("standup", "Weekly Review", s_mon, s_mon.AddHours(1), ResourceId: "atlas",
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Count: 4)),
        new("overlap", "Design Crit", s_mon.AddMinutes(30), s_mon.AddMinutes(90), ResourceId: "atlas"),
        new("sync", "Platform Sync", s_mon.AddDays(1).AddHours(4), s_mon.AddDays(1).AddHours(5), ResourceId: "orion"),
    ];

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Six-view resource scheduler",
                    "Switch across Day, WorkWeek, Week, Month, Agenda, and ResourceTimeline with RRULE recurrence expansion, overlap clustering, and conflict badges.",
                    _ => new Scheduler
                    {
                        Class = "w-full",
                        Events = s_events,
                        Resources = s_resources,
                        Date = new DateOnly(2026, 11, 2),
                        View = SchedulerView.Week,
                        Height = 420f,
                    },
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    new Scheduler
                    {
                        Events = events,
                        Resources = resources,
                        Date = new DateOnly(2026, 11, 2),
                        View = SchedulerView.Week,
                        Height = 420f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Events", "IReadOnlyList<SchedulerEvent>", "[]", "Calendar events with optional RFC 5545 RRULE recurrence."),
                new("Resources", "IReadOnlyList<SchedulerResource>", "[]", "Rooms or people with capacity for conflict detection."),
                new("Date", "DateOnly", "Today", "Anchor date for the active schedule view."),
                new("View", "SchedulerView", "Week", "Day, WorkWeek, Week, Month, Agenda, or ResourceTimeline."),
                new("OnEventChange", "Action<SchedulerEventChangeEvent>?", "null", "Raised on drag move, resize, or series/single recurring edits."),
            ]);
    }
}
