using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Event item scheduled inside <see cref="WeekCalendar"/>.</summary>
public sealed record WeekCalendarItem(
    string Id,
    string Title,
    int DayOffset,
    int StartHour,
    int DurationHours,
    string Calendar,
    BlockStatusTone Tone,
    bool IsAllDay = false,
    string? Location = null);

/// <summary>
/// Weekly planner screen with mini-month navigation and calendar visibility toggles (Work, Personal, Team),
/// an all-day event strip, 7-day / 3-day / Agenda view switcher, clickable events with shift/reschedule controls,
/// quick-add event form, and Undo last change.
/// </summary>
public sealed partial class WeekCalendar : Component
{
    private static readonly SegmentedOption[] ViewOptions =
    [
        new("7day", "7-day"),
        new("3day", "3-day"),
        new("agenda", "Agenda"),
    ];

    private static readonly SelectOption[] CalendarOptions =
    [
        new("Work", "Work"),
        new("Personal", "Personal"),
        new("Team", "Team"),
    ];

    private static readonly string[] MiniWeekdays = ["M", "T", "W", "T", "F", "S", "S"];

    private readonly State<DateOnly> _weekStart = new(new DateOnly(2026, 10, 12));
    private readonly State<string> _viewMode = new("7day");
    private readonly State<bool> _showWork = new(true);
    private readonly State<bool> _showPersonal = new(true);
    private readonly State<bool> _showTeam = new(true);
    private readonly State<List<WeekCalendarItem>> _events = new(CreateDefaultEvents);
    private readonly State<List<WeekCalendarItem>?> _undoSnapshot = new((List<WeekCalendarItem>?)null);
    private readonly State<string?> _selectedEventId = new("wk-2");
    private readonly State<string> _quickTitle = new("");
    private readonly State<string> _quickCalendar = new("Work");
    private readonly State<int> _quickDay = new(2);
    private readonly State<int> _quickHour = new(14);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Week planner";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var weekStart = _weekStart.Value;
        string view = _viewMode.Value;
        var events = _events.Value;
        var visibleEvents = events.Where(IsCalendarVisible).ToList();
        var selected = visibleEvents.FirstOrDefault(e => string.Equals(e.Id, _selectedEventId.Value, StringComparison.Ordinal));

        int visibleDays = string.Equals(view, "3day", StringComparison.Ordinal) ? 3 : 7;
        var weekEnd = weekStart.AddDays(visibleDays - 1);

        var actions = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => ShiftWeek(-7),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3.5")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => ResetWeek(),
                    Children = [new UIText("This week")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => ShiftWeek(7),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    Disabled = _undoSnapshot.Value is null,
                    OnClick = _ => UndoLastChange(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Undo2, "size-3.5"),
                        new UIText("Undo"),
                    ],
                },
                new SegmentedControl
                {
                    Options = ViewOptions,
                    Value = view,
                    ValueChanged = v =>
                    {
                        _viewMode.Value = v;
                        _announcement.Value = "Switched calendar view to " + v;
                    },
                    Size = ControlSize.Small,
                },
            ],
        };

        var toolbar = BuildQuickAddBar(weekStart, visibleDays);
        var sidebar = BuildSidebar(weekStart);

        var mainChildren = new NodeList();
        if (selected is not null)
        {
            mainChildren.Add(BuildSelectedEventBar(selected, weekStart));
        }

        mainChildren.Add(string.Equals(view, "agenda", StringComparison.Ordinal)
            ? BuildAgendaView(weekStart, visibleEvents)
            : BuildTimeGrid(weekStart, visibleDays, visibleEvents));

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = weekStart.ToString("MMM d", CultureInfo.InvariantCulture) + " – " + weekEnd.ToString("MMM d, yyyy", CultureInfo.InvariantCulture),
            Icon = ArcIcons.CalendarRange,
            Actions = actions,
            Toolbar = toolbar,
            Sidebar = sidebar,
            Children = [new Div { Class = "flex flex-col gap-4", Children = mainChildren }],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-week-calendar", "w-full", Class, Rest);
    }

    private Div BuildSidebar(DateOnly weekStart)
    {
        var monthStart = new DateOnly(weekStart.Year, weekStart.Month, 1);
        int offset = ((int)monthStart.DayOfWeek + 6) % 7;
        var gridStart = monthStart.AddDays(-offset);

        var miniHeaders = new NodeList();
        for (int i = 0; i < MiniWeekdays.Length; i++)
        {
            miniHeaders.Add(new Span
            {
                Class = "text-center text-[10px] font-semibold text-muted",
                Children = [new UIText(MiniWeekdays[i])],
            });
        }

        var miniCells = new NodeList();
        for (int i = 0; i < 35; i++)
        {
            var day = gridStart.AddDays(i);
            bool inMonth = day.Month == monthStart.Month;
            bool inActiveWeek = day >= weekStart && day < weekStart.AddDays(7);
            var captured = day;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex size-6 items-center justify-center rounded-pill text-[11px] tabular-nums cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    inActiveWeek ? "bg-accent text-accent-foreground font-semibold" : inMonth ? "text-foreground hover:bg-surface-muted" : "text-muted"),
                OnClick = _ => JumpToDay(captured),
                Children = [new UIText(day.Day.ToString(CultureInfo.InvariantCulture))],
            };
            btn.Attributes["type"] = "button";
            miniCells.Add(btn);
        }

        return new Div
        {
            Class = "flex flex-col gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between text-xs font-semibold text-foreground",
                            Children = [new UIText(monthStart.ToString("MMMM yyyy", CultureInfo.InvariantCulture))],
                        },
                        new Div { Class = "grid grid-cols-7 gap-1", Children = miniHeaders },
                        new Div { Class = "grid grid-cols-7 gap-1", Children = miniCells },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2.5 border-t border-border-subtle pt-4",
                    Children =
                    [
                        new Div { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Calendars")] },
                        CalendarToggleRow("Work", BlockStatusTone.Accent, _showWork.Value, v => _showWork.Value = v),
                        CalendarToggleRow("Personal", BlockStatusTone.Success, _showPersonal.Value, v => _showPersonal.Value = v),
                        CalendarToggleRow("Team", BlockStatusTone.Warning, _showTeam.Value, v => _showTeam.Value = v),
                    ],
                },
            ],
        };
    }

    private static Div CalendarToggleRow(string name, BlockStatusTone tone, bool isChecked, Action<bool> onChange) => new()
    {
        Class = "flex items-center justify-between gap-2",
        Children =
        [
            new Checkbox
            {
                Checked = isChecked,
                CheckedChanged = onChange,
                Label = name,
            },
            new Span { Class = BlockParts.Cn("size-2.5 rounded-pill shrink-0", BlockParts.ToneDotClass(tone)) },
        ],
    };

    private Div BuildQuickAddBar(DateOnly weekStart, int visibleDays)
    {
        var dayOptions = new List<SelectOption>(visibleDays);
        for (int d = 0; d < visibleDays; d++)
        {
            var date = weekStart.AddDays(d);
            dayOptions.Add(new SelectOption(d.ToString(CultureInfo.InvariantCulture), date.ToString("ddd d", CultureInfo.InvariantCulture)));
        }

        int clampedDay = Math.Clamp(_quickDay.Value, 0, visibleDays - 1);

        return new Div
        {
            Class = "flex w-full items-center gap-2 flex-wrap",
            Children =
            [
                new Input
                {
                    Value = _quickTitle.Value,
                    ValueChanged = v => _quickTitle.Value = v,
                    Placeholder = "Quick-add event title...",
                    Size = ControlSize.Small,
                    Class = "w-52",
                },
                new Select
                {
                    Options = CalendarOptions,
                    Value = _quickCalendar.Value,
                    ValueChanged = v => _quickCalendar.Value = v,
                    Size = ControlSize.Small,
                    Class = "w-28",
                },
                new Select
                {
                    Options = dayOptions,
                    Value = clampedDay.ToString(CultureInfo.InvariantCulture),
                    ValueChanged = v =>
                    {
                        if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                        {
                            _quickDay.Value = parsed;
                        }
                    },
                    Size = ControlSize.Small,
                    Class = "w-28",
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => AddQuickEvent(clampedDay),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                        new UIText("Add event"),
                    ],
                },
            ],
        };
    }

    private Div BuildSelectedEventBar(WeekCalendarItem selected, DateOnly weekStart)
    {
        var date = weekStart.AddDays(selected.DayOffset);
        return new Div
        {
            Class = "flex items-center justify-between gap-3 rounded-panel border border-accent/30 bg-accent-subtle/25 px-4 py-2.5 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        new Span { Class = BlockParts.Cn("size-2.5 rounded-pill shrink-0", BlockParts.ToneDotClass(selected.Tone)) },
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(selected.Title)] },
                        new Span
                        {
                            Class = "text-xs text-secondary tabular-nums",
                            Children = [new UIText(selected.IsAllDay
                                ? date.ToString("ddd MMM d", CultureInfo.InvariantCulture) + " · All day"
                                : date.ToString("ddd MMM d", CultureInfo.InvariantCulture) + " · " + FormatHour(selected.StartHour) + " – " + FormatHour(selected.StartHour + selected.DurationHours))],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => MutateEvent(selected.Id, e => e with { DayOffset = Math.Max(0, e.DayOffset - 1) }, "Moved event to previous day"),
                            Children = [new UIText("Day -1")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => MutateEvent(selected.Id, e => e with { DayOffset = Math.Min(6, e.DayOffset + 1) }, "Moved event to next day"),
                            Children = [new UIText("Day +1")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = selected.IsAllDay,
                            OnClick = _ => MutateEvent(selected.Id, e => e with { StartHour = Math.Max(8, e.StartHour - 1) }, "Shifted event earlier by 1 hour"),
                            Children = [new UIText("-1h")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = selected.IsAllDay,
                            OnClick = _ => MutateEvent(selected.Id, e => e with { StartHour = Math.Min(17, e.StartHour + 1) }, "Shifted event later by 1 hour"),
                            Children = [new UIText("+1h")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = selected.IsAllDay,
                            OnClick = _ => MutateEvent(selected.Id, e => e with { DurationHours = Math.Clamp(e.DurationHours + 1, 1, 4) }, "Extended event duration"),
                            Children = [new UIText("+Dur")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Danger,
                            Size = ControlSize.Small,
                            OnClick = _ => DeleteEvent(selected.Id),
                            Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3")],
                        },
                    ],
                },
            ],
        };
    }

    private Div BuildTimeGrid(DateOnly weekStart, int visibleDays, List<WeekCalendarItem> visibleEvents)
    {
        string gridCols = visibleDays == 3
            ? "grid-cols-[56px_repeat(3,minmax(0,1fr))]"
            : "grid-cols-[56px_repeat(7,minmax(0,1fr))]";

        // Day headers
        var headerNodes = new NodeList { new Div { Class = "border-r border-border-subtle p-2 text-[10px] font-semibold uppercase text-muted", Children = [new UIText("Time")] } };
        for (int d = 0; d < visibleDays; d++)
        {
            var date = weekStart.AddDays(d);
            headerNodes.Add(new Div
            {
                Class = "border-r border-border-subtle last:border-r-0 px-2 py-2 text-center",
                Children =
                [
                    new Div { Class = "text-[11px] font-medium text-muted", Children = [new UIText(date.ToString("ddd", CultureInfo.InvariantCulture))] },
                    new Div { Class = "text-sm font-semibold text-foreground tabular-nums", Children = [new UIText(date.Day.ToString(CultureInfo.InvariantCulture))] },
                ],
            });
        }

        // All-day row
        var allDayNodes = new NodeList
        {
            new Div { Class = "border-r border-border-subtle px-2 py-2 text-[10px] font-semibold uppercase text-muted", Children = [new UIText("All day")] },
        };
        for (int d = 0; d < visibleDays; d++)
        {
            var dayAllDay = visibleEvents.Where(e => e.IsAllDay && e.DayOffset == d).ToList();
            var pills = new NodeList();
            for (int i = 0; i < dayAllDay.Count; i++)
            {
                var ev = dayAllDay[i];
                string id = ev.Id;
                pills.Add(BuildEventChip(ev, string.Equals(_selectedEventId.Value, id, StringComparison.Ordinal), () => _selectedEventId.Value = id));
            }
            allDayNodes.Add(new Div
            {
                Class = "flex flex-col gap-1 border-r border-border-subtle last:border-r-0 p-1.5 min-h-[38px]",
                Children = pills,
            });
        }

        // Hourly rows (09:00 .. 17:00)
        var hourRows = new NodeList();
        for (int hour = 9; hour <= 17; hour++)
        {
            var rowCells = new NodeList
            {
                new Div
                {
                    Class = "border-r border-border-subtle px-2 py-2 text-[11px] text-muted tabular-nums text-right",
                    Children = [new UIText(FormatHour(hour))],
                },
            };

            for (int d = 0; d < visibleDays; d++)
            {
                var slotEvents = visibleEvents
                    .Where(e => !e.IsAllDay && e.DayOffset == d && e.StartHour == hour)
                    .ToList();

                var cellChildren = new NodeList();
                for (int i = 0; i < slotEvents.Count; i++)
                {
                    var ev = slotEvents[i];
                    string id = ev.Id;
                    cellChildren.Add(BuildEventChip(ev, string.Equals(_selectedEventId.Value, id, StringComparison.Ordinal), () => _selectedEventId.Value = id));
                }

                rowCells.Add(new Div
                {
                    Class = "flex flex-col gap-1 border-r border-border-subtle last:border-r-0 p-1 min-h-[48px]",
                    Children = cellChildren,
                });
            }

            hourRows.Add(new Div
            {
                Class = BlockParts.Cn("grid border-t border-border-subtle", gridCols),
                Children = rowCells,
            });
        }

        return new Div
        {
            Class = "overflow-hidden rounded-panel border border-border bg-surface",
            Children =
            [
                new Div { Class = BlockParts.Cn("grid bg-surface-muted/35", gridCols), Children = headerNodes },
                new Div { Class = BlockParts.Cn("grid border-t border-border-subtle bg-surface-muted/15", gridCols), Children = allDayNodes },
                new Div { Class = "flex flex-col", Children = hourRows },
            ],
        };
    }

    private Div BuildAgendaView(DateOnly weekStart, List<WeekCalendarItem> visibleEvents)
    {
        var sorted = visibleEvents
            .OrderBy(e => e.DayOffset)
            .ThenByDescending(e => e.IsAllDay)
            .ThenBy(e => e.StartHour)
            .ToList();

        var items = new NodeList();
        for (int i = 0; i < sorted.Count; i++)
        {
            var ev = sorted[i];
            string id = ev.Id;
            bool selected = string.Equals(_selectedEventId.Value, id, StringComparison.Ordinal);
            var date = weekStart.AddDays(ev.DayOffset);
            items.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-screen-tile flex items-center justify-between gap-3 rounded-panel border px-4 py-3 cursor-pointer",
                    selected ? "border-accent bg-accent-subtle/25" : "border-border bg-surface hover:border-border-strong"),
                OnClick = _ => _selectedEventId.Value = id,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            new Span { Class = BlockParts.Cn("size-2.5 shrink-0 rounded-pill", BlockParts.ToneDotClass(ev.Tone)) },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new Div { Class = "text-sm font-semibold text-foreground truncate", Children = [new UIText(ev.Title)] },
                                    new Div
                                    {
                                        Class = "text-xs text-secondary tabular-nums",
                                        Children = [new UIText(date.ToString("ddd, MMM d", CultureInfo.InvariantCulture) + " · " + (ev.IsAllDay ? "All day" : FormatHour(ev.StartHour) + " – " + FormatHour(ev.StartHour + ev.DurationHours)))],
                                    },
                                ],
                            },
                        ],
                    },
                    new Badge { Variant = BlockParts.ToBadgeVariant(ev.Tone), Children = [new UIText(ev.Calendar)] },
                ],
            });
        }

        return new Div { Class = "flex flex-col gap-2", Children = items };
    }

    private static UIButton BuildEventChip(WeekCalendarItem ev, bool selected, Action onSelect)
    {
        string toneClass = ev.Tone switch
        {
            BlockStatusTone.Accent => "border-accent/35 bg-accent-subtle text-accent",
            BlockStatusTone.Success => "border-success/35 bg-success-subtle text-success",
            BlockStatusTone.Warning => "border-warning/35 bg-warning-subtle text-warning",
            BlockStatusTone.Danger => "border-danger/35 bg-danger-subtle text-danger",
            _ => "border-border bg-surface-muted text-foreground",
        };

        var btn = new UIButton
        {
            Class = BlockParts.Cn(
                "flex flex-col items-start gap-0.5 rounded-[7px] border px-2 py-1 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                toneClass,
                selected ? "ring-2 ring-accent" : null),
            OnClick = _ => onSelect(),
            Children =
            [
                new Span { Class = "text-[11px] font-semibold leading-tight truncate w-full", Children = [new UIText(ev.Title)] },
                !ev.IsAllDay
                    ? new Span { Class = "text-[10px] opacity-80 tabular-nums", Children = [new UIText(FormatHour(ev.StartHour) + " (" + ev.DurationHours.ToString(CultureInfo.InvariantCulture) + "h)")] }
                    : new Span(),
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private bool IsCalendarVisible(WeekCalendarItem item) => item.Calendar switch
    {
        "Work" => _showWork.Value,
        "Personal" => _showPersonal.Value,
        "Team" => _showTeam.Value,
        _ => true,
    };

    private void ShiftWeek(int deltaDays)
    {
        _weekStart.Value = _weekStart.Peek().AddDays(deltaDays);
        _announcement.Value = "Moved to week of " + _weekStart.Peek().ToString("MMM d", CultureInfo.InvariantCulture);
    }

    private void ResetWeek()
    {
        _weekStart.Value = new DateOnly(2026, 10, 12);
        _announcement.Value = "Returned to current week";
    }

    private void JumpToDay(DateOnly day)
    {
        int offset = ((int)day.DayOfWeek + 6) % 7;
        _weekStart.Value = day.AddDays(-offset);
        _announcement.Value = "Jumped to week of " + _weekStart.Peek().ToString("MMM d", CultureInfo.InvariantCulture);
    }

    private void AddQuickEvent(int dayOffset)
    {
        string title = _quickTitle.Peek().Trim();
        if (string.IsNullOrEmpty(title))
        {
            title = "Focus session";
        }
        string calendar = _quickCalendar.Peek();
        var tone = calendar switch
        {
            "Personal" => BlockStatusTone.Success,
            "Team" => BlockStatusTone.Warning,
            _ => BlockStatusTone.Accent,
        };

        var current = _events.Peek();
        _undoSnapshot.Value = new List<WeekCalendarItem>(current);

        string id = BlockParts.NextId("wk");
        var next = new List<WeekCalendarItem>(current)
        {
            new(id, title, dayOffset, _quickHour.Peek(), 1, calendar, tone),
        };
        _events.Value = next;
        _selectedEventId.Value = id;
        _quickTitle.Value = "";
        _quickHour.Value = _quickHour.Peek() >= 16 ? 10 : _quickHour.Peek() + 1;
        _announcement.Value = "Added event " + title;
    }

    private void MutateEvent(string id, Func<WeekCalendarItem, WeekCalendarItem> transform, string message)
    {
        var current = _events.Peek();
        _undoSnapshot.Value = new List<WeekCalendarItem>(current);
        _events.Value = current.Select(e => string.Equals(e.Id, id, StringComparison.Ordinal) ? transform(e) : e).ToList();
        _announcement.Value = message;
    }

    private void DeleteEvent(string id)
    {
        var current = _events.Peek();
        _undoSnapshot.Value = new List<WeekCalendarItem>(current);
        _events.Value = current.Where(e => !string.Equals(e.Id, id, StringComparison.Ordinal)).ToList();
        _selectedEventId.Value = null;
        _announcement.Value = "Deleted event (undo available)";
    }

    private void UndoLastChange()
    {
        var snapshot = _undoSnapshot.Peek();
        if (snapshot is null) return;
        _events.Value = snapshot;
        _undoSnapshot.Value = null;
        _announcement.Value = "Undid last schedule change";
    }

    private static string FormatHour(int hour)
        => hour.ToString("00", CultureInfo.InvariantCulture) + ":00";

    private static List<WeekCalendarItem> CreateDefaultEvents() =>
    [
        new("wk-all-1", "Q4 Launch Freeze", 0, 0, 0, "Team", BlockStatusTone.Warning, IsAllDay: true),
        new("wk-all-2", "Design Offsite", 3, 0, 0, "Work", BlockStatusTone.Accent, IsAllDay: true),
        new("wk-1", "Sprint kickoff", 0, 10, 1, "Work", BlockStatusTone.Accent, Location: "Studio B"),
        new("wk-2", "Architecture review", 1, 11, 2, "Team", BlockStatusTone.Warning, Location: "Room 4A"),
        new("wk-3", "Dentist checkup", 1, 15, 1, "Personal", BlockStatusTone.Success),
        new("wk-4", "Product demo dry-run", 2, 10, 1, "Work", BlockStatusTone.Accent),
        new("wk-5", "1:1 with Nadia", 2, 14, 1, "Team", BlockStatusTone.Warning),
        new("wk-6", "Deep work: Charting", 3, 9, 2, "Work", BlockStatusTone.Accent),
        new("wk-7", "Evening run club", 4, 17, 1, "Personal", BlockStatusTone.Success),
        new("wk-8", "Ship review & retro", 4, 13, 1, "Team", BlockStatusTone.Warning),
    ];
}
