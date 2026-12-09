using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ActivityRingsDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-data",
            "ActivityRings",
            new SpecialDemoItem(
                "ActivityRings",
                "Concentric spring-animated daily goal rings with OKLCH sweep gradients, multi-lap overlap drop shadows, start-cap arrows, hover highlight telemetry, and rolling legend digits.",
                static () => new ActivityRingsDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ActivityRings"/> recreating all 3 official demos
/// (<c>Preview</c>, <c>Overflow</c>, <c>Week</c>) plus a luminous <c>Fitness &amp; Motion</c> lab.
/// </summary>
public sealed partial class ActivityRingsDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Each button adds to a goal; the ring springs on from where it is, keeps going round past 100%, rolls its legend digits, and announces when a goal closes. Hover any ring or row to inspect."),
        ("Overflow", "Past the goal a ring keeps going round up to four laps: the overlapping lap sweeps over the lower lap with a curved leading-cap drop shadow constrained cleanly inside the ring track."),
        ("Week", "Small 48 px rings (5 px stroke, 1.5 px gap) without a legend make a full week readable at a glance."),
        ("Fitness", "Apple-Watch-grade luminous crimson Move, electric lime Exercise, and cyan Stand rings with interactive boosts, start-cap arrow toggle, and hover center telemetry."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"activity-rings-demo-tab-{Tabs[i].Label.ToLowerInvariant()}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ActivityRingsOverflowView { Key = "ar-tab-overflow" },
            2 => new ActivityRingsWeekView { Key = "ar-tab-week" },
            3 => new ActivityRingsFitnessView { Key = "ar-tab-fitness" },
            _ => new ActivityRingsPreviewView { Key = "ar-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 360px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-3",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> interactive daily goals demo.</summary>
internal sealed partial class ActivityRingsPreviewView : Component
{
    private readonly State<double> _move = new(380);
    private readonly State<double> _exercise = new(22);
    private readonly State<double> _stand = new(9);
    private readonly State<int> _replayToken = new(0);
    private readonly State<string> _readout = new("Keep going.");

    protected override Node Build()
    {
        ActivityRing[] rings =
        [
            new("Move", _move.Value, 520, "kcal"),
            new("Exercise", _exercise.Value, 30, "min"),
            new("Stand", _stand.Value, 12, "hr"),
        ];

        var walkBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Rest = new AttributeDictionary { ["data-slot"] = "activity-rings-demo-walk" },
            OnClick = _ =>
            {
                _move.Update(v => v + 90);
                _exercise.Update(v => v + 6);
            },
            Children = [new UIText("Walk to the shop")],
        };

        var stretchBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Rest = new AttributeDictionary { ["data-slot"] = "activity-rings-demo-stretch" },
            OnClick = _ =>
            {
                _exercise.Update(v => v + 4);
                _stand.Update(v => v + 1);
            },
            Children = [new UIText("Stretch break")],
        };

        var replayBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Rest = new AttributeDictionary { ["data-slot"] = "activity-rings-demo-replay" },
            OnClick = _ => _replayToken.Update(v => v + 1),
            Children = [new UIText("Replay")],
        };

        var readoutText = new UIText(_readout.Value)
        {
            Class = "text-center text-xs text-muted",
        };
        readoutText.Attributes["data-slot"] = "activity-rings-demo-readout";

        return new Div
        {
            Class = "flex w-full max-w-[460px] flex-col items-center gap-5",
            Children =
            [
                new ActivityRings
                {
                    Label = "Today's goals",
                    Rings = rings,
                    ReplayToken = _replayToken.Value,
                    OnGoalReached = ring => _readout.Value = $"{ring.Label} closed.",
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children = [walkBtn, stretchBtn, replayBtn],
                },
                readoutText,
            ],
        };
    }
}

/// <summary>Official <c>Overflow.axaml</c> multi-lap wrap-around demo (Move 152%, Exercise 213%, Stand 58%).</summary>
internal sealed partial class ActivityRingsOverflowView : Component
{
    private static readonly ActivityRing[] s_overflowRings =
    [
        new("Move", 790, 520, "kcal"),
        new("Exercise", 64, 30, "min"),
        new("Stand", 7, 12, "hr"),
    ];

    protected override Node Build() => new Div
    {
        Class = "flex w-full items-center justify-center",
        Children =
        [
            new ActivityRings
            {
                Label = "A big day",
                Rings = s_overflowRings,
            },
        ],
    };
}

/// <summary>Official <c>Week.axaml</c> compact 5-day strip (48 px diameter, 5 px stroke, 1.5 px gap, no legend).</summary>
internal sealed partial class ActivityRingsWeekView : Component
{
    private static readonly (string ShortName, string FullName, double Move, double Exercise)[] s_days =
    [
        ("Mon", "Monday", 510, 35),
        ("Tue", "Tuesday", 260, 12),
        ("Wed", "Wednesday", 640, 48),
        ("Thu", "Thursday", 410, 30),
        ("Fri", "Friday", 120, 5),
    ];

    protected override Node Build()
    {
        var dayTiles = new NodeList(s_days.Length);
        for (int i = 0; i < s_days.Length; i++)
        {
            var day = s_days[i];
            dayTiles.Add(new Div
            {
                Key = day.ShortName,
                Class = "flex flex-col items-center gap-1.5 px-2",
                Children =
                [
                    new ActivityRings
                    {
                        Label = day.FullName,
                        Diameter = 48f,
                        RingThickness = 5f,
                        RingGap = 1.5f,
                        IsLegendVisible = false,
                        Rings =
                        [
                            new ActivityRing("Move", day.Move, 520),
                            new ActivityRing("Exercise", day.Exercise, 30),
                        ],
                    },
                    new UIText(day.ShortName)
                    {
                        Class = "text-xs text-muted text-center",
                    },
                ],
            });
        }

        return new Div
        {
            Class = "flex w-full max-w-[460px] flex-wrap items-center justify-center gap-3",
            Children = dayTiles,
        };
    }
}

/// <summary>Luminous Apple-Watch-palette fitness showcase with interactive start-cap arrows &amp; lap boosts.</summary>
internal sealed partial class ActivityRingsFitnessView : Component
{
    private static readonly Color MoveStart = Color.Parse("#FA114F");
    private static readonly Color MoveEnd = Color.Parse("#FF5286");
    private static readonly Color ExerciseStart = Color.Parse("#92E82A");
    private static readonly Color ExerciseEnd = Color.Parse("#D7FF45");
    private static readonly Color StandStart = Color.Parse("#00D8FF");
    private static readonly Color StandEnd = Color.Parse("#44F5FF");

    private readonly State<double> _move = new(690);
    private readonly State<double> _exercise = new(44);
    private readonly State<double> _stand = new(11);
    private readonly State<bool> _showArrows = new(true);
    private readonly State<int> _replayToken = new(0);
    private readonly State<int?> _hovered = new((int?)null);

    protected override Node Build()
    {
        ActivityRing[] rings =
        [
            new("Move", _move.Value, 520, "kcal", MoveStart) { EndColor = MoveEnd },
            new("Exercise", _exercise.Value, 30, "min", ExerciseStart) { EndColor = ExerciseEnd },
            new("Stand", _stand.Value, 12, "hr", StandStart) { EndColor = StandEnd },
        ];

        string hoverNote = _hovered.Value is int idx && idx >= 0 && idx < rings.Length
            ? string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1:0}% ({2:0} / {3:0} {4})",
                rings[idx].Label,
                Math.Round(rings[idx].Progress * 100.0),
                rings[idx].Value,
                rings[idx].Goal,
                rings[idx].Unit ?? string.Empty)
            : "Hover any ring or legend row to isolate & inspect its live progress.";

        return new Div
        {
            Class = "flex w-full max-w-[500px] flex-col items-center gap-5",
            Children =
            [
                new ActivityRings
                {
                    Label = "Fitness rings",
                    Diameter = 184f,
                    RingThickness = 17f,
                    RingGap = 3.5f,
                    ShowStartArrows = _showArrows.Value,
                    ReplayToken = _replayToken.Value,
                    OnHoveredIndexChanged = idx => _hovered.Value = idx,
                    Rings = rings,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _move.Update(v => v + 140);
                                _exercise.Update(v => v + 12);
                                _stand.Update(v => v + 1);
                            },
                            Children = [new UIText("Log run")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _showArrows.Update(v => !v),
                            Children = [new UIText(_showArrows.Value ? "Hide arrows" : "Show arrows")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _replayToken.Update(v => v + 1),
                            Children = [new UIText("Replay")],
                        },
                    ],
                },
                new UIText(hoverNote)
                {
                    Class = "text-center text-xs text-muted tabular-nums",
                },
            ],
        };
    }
}
