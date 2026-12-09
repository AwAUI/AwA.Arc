using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class TimeDialDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-data",
            "TimeDial",
            new SpecialDemoItem(
                "TimeDial",
                "A round dial for a time of day or a length of time: drag the handle around the face, and it snaps to steps and answers the arrow keys.",
                static () => new TimeDialDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="TimeDial"/> recreating all 3 official demos:
/// Preview, 24-hour clock, and Duration.
/// </summary>
public sealed partial class TimeDialDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Drag the handle round, or focus the dial and use the arrow keys. Carry it past 12 to switch AM and PM, or click the readout."),
        ("24-hour clock", "A 24-hour readout snapping to quarter hours, and a smaller dial: it takes the size it is given."),
        ("Duration", "A length of time: one turn is TurnLength, the track fills from 12 o'clock, and the handle can go round twice to Maximum."),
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
            btn.Attributes["data-slot"] = $"time-dial-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new TimeDialClock24DemoView { Key = "td-tab-clock24" },
            2 => new TimeDialDurationDemoView { Key = "td-tab-duration" },
            _ => new TimeDialPreviewDemoView { Key = "td-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 400px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full flex-1 items-center justify-center py-3",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[520px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> demo.</summary>
internal sealed partial class TimeDialPreviewDemoView : Component
{
    private readonly State<string> _status = new("Alarm set for 7:30 AM.");
    private TimeDial? _dial;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new TimeDial
                {
                    Label = "Wake-up time",
                    DefaultValue = new TimeSpan(7, 30, 0),
                    OnReady = d => _dial = d,
                    OnValueCommitted = _ =>
                    {
                        if (_dial is not null)
                        {
                            _status.Value = $"Alarm set for {_dial.ValueText}.";
                        }
                    },
                },
                new UIText(_status.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}

/// <summary>Official <c>Clock24.axaml</c> demo: 24-hour quarter-hour dials at 200 px and 160 px.</summary>
internal sealed partial class TimeDialClock24DemoView : Component
{
    private readonly State<string> _departure = new("18:45");
    private readonly State<string> _returnTime = new("22:00");
    private TimeDial? _depDial;
    private TimeDial? _retDial;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-6",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center gap-2",
                            Children =
                            [
                                new TimeDial
                                {
                                    Label = "Departure",
                                    DefaultValue = new TimeSpan(18, 45, 0),
                                    Is24Hour = true,
                                    Step = TimeSpan.FromMinutes(15),
                                    Size = 200f,
                                    OnReady = d => _depDial = d,
                                    OnValueCommitted = _ =>
                                    {
                                        if (_depDial is not null)
                                        {
                                            _departure.Value = _depDial.ValueText;
                                        }
                                    },
                                },
                                new UIText($"Departure · {_departure.Value}") { Class = "text-xs text-muted" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-center gap-2",
                            Children =
                            [
                                new TimeDial
                                {
                                    Label = "Return",
                                    DefaultValue = new TimeSpan(22, 0, 0),
                                    Is24Hour = true,
                                    Step = TimeSpan.FromMinutes(15),
                                    Size = 160f,
                                    OnReady = d => _retDial = d,
                                    OnValueCommitted = _ =>
                                    {
                                        if (_retDial is not null)
                                        {
                                            _returnTime.Value = _retDial.ValueText;
                                        }
                                    },
                                },
                                new UIText($"Return · {_returnTime.Value}") { Class = "text-xs text-muted" },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Duration.axaml</c> demo: two-turn 0–2 hr focus length dial filling clockwise from 12 o'clock.</summary>
internal sealed partial class TimeDialDurationDemoView : Component
{
    private readonly State<string> _summary = new("Focus length: 25 min.");
    private TimeDial? _dial;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new TimeDial
                {
                    Mode = TimeDialMode.Duration,
                    Label = "Focus length",
                    DefaultValue = TimeSpan.FromMinutes(25),
                    Step = TimeSpan.FromMinutes(5),
                    TurnLength = TimeSpan.FromHours(1),
                    Maximum = TimeSpan.FromHours(2),
                    OnReady = d => _dial = d,
                    OnValueCommitted = _ =>
                    {
                        if (_dial is not null)
                        {
                            _summary.Value = $"Focus length: {_dial.ValueText}.";
                        }
                    },
                },
                new UIText(_summary.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}
