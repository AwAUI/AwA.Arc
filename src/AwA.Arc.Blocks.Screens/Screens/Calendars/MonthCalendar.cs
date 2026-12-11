using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Filter view mode for <see cref="MonthCalendar"/>.</summary>
public enum MonthCalendarViewFilter
{
    All,
    Upcoming,
    Invitations,
    Teammates,
}

/// <summary>Event entry rendered inside <see cref="MonthCalendar"/>.</summary>
public sealed record MonthCalendarEvent(
    string Id,
    string Title,
    DateOnly Date,
    int StartMinute,
    int EndMinute,
    string Calendar,
    BlockStatusTone Tone,
    string? Location = null,
    bool IsInvitation = false,
    string? InvitationStatus = null,
    string? Teammate = null);

/// <summary>
/// Full monthly calendar screen with month navigation, 7-column grid with event chips and <c>+N more</c> overflow indicators,
/// view filter pills (All, Upcoming, Invitations, Teammates), and a docked right day panel with busy time, free-gap Quick-Block actions,
/// and event details.
/// </summary>
public sealed partial class MonthCalendar : Component
{
    private static readonly string[] WeekdayHeaders = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
    private static readonly DateOnly DefaultToday = new(2026, 10, 14);

    private readonly State<DateOnly> _visibleMonth = new(new DateOnly(2026, 10, 1));
    private readonly State<DateOnly> _selectedDate = new(DefaultToday);
    private readonly State<MonthCalendarViewFilter> _filter = new(MonthCalendarViewFilter.All);
    private readonly State<string?> _selectedEventId = new("evt-1");
    private readonly State<List<MonthCalendarEvent>> _events = new(CreateDefaultEvents);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Calendar";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var monthStart = _visibleMonth.Value;
        var selectedDate = _selectedDate.Value;
        var filter = _filter.Value;
        var allEvents = _events.Value;

        var filteredEvents = FilterEvents(allEvents, filter);
        var monthEvents = filteredEvents.Where(e => e.Date.Year == monthStart.Year && e.Date.Month == monthStart.Month).ToList();
        int invitationCount = allEvents.Count(e => e.IsInvitation && e.InvitationStatus is null);

        var actions = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => GoToMonth(monthStart.AddMonths(-1)),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3.5")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => JumpToToday(),
                    Children = [new UIText("Today")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => GoToMonth(monthStart.AddMonths(1)),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
                },
                new Span
                {
                    Class = "ml-1 min-w-[132px] text-sm font-semibold text-foreground tabular-nums",
                    Children = [new UIText(monthStart.ToString("MMMM yyyy", CultureInfo.InvariantCulture))],
                },
            ],
        };

        var toolbar = new Div
        {
            Class = "flex w-full items-center justify-between gap-3 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        BlockParts.PillButton("All", filter == MonthCalendarViewFilter.All, () => SetFilter(MonthCalendarViewFilter.All), allEvents.Count.ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("Upcoming", filter == MonthCalendarViewFilter.Upcoming, () => SetFilter(MonthCalendarViewFilter.Upcoming)),
                        BlockParts.PillButton("Invitations", filter == MonthCalendarViewFilter.Invitations, () => SetFilter(MonthCalendarViewFilter.Invitations), invitationCount > 0 ? invitationCount.ToString(CultureInfo.InvariantCulture) : null),
                        BlockParts.PillButton("Teammates", filter == MonthCalendarViewFilter.Teammates, () => SetFilter(MonthCalendarViewFilter.Teammates), icon: ArcIcons.Users),
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 text-xs text-secondary",
                    Children =
                    [
                        new Badge
                        {
                            Variant = BadgeVariant.Default,
                            Children = [new UIText(monthEvents.Count.ToString(CultureInfo.InvariantCulture) + " events in view")],
                        },
                    ],
                },
            ],
        };

        var gridSection = BuildMonthGrid(monthStart, selectedDate, filteredEvents);
        var dayPanel = BuildDayPanel(selectedDate, allEvents, filteredEvents, filter);

        var splitLayout = new Div
        {
            Class = "grid grid-cols-1 2xl:grid-cols-[minmax(0,1fr)_320px] gap-5 items-start",
            Children = [gridSection, dayPanel],
        };

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "Monthly schedule, focus gaps, and team invitations",
            Icon = ArcIcons.CalendarDays,
            Actions = actions,
            Toolbar = toolbar,
            Children = [splitLayout],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-month-calendar", "w-full", Class, Rest);
    }

    private Div BuildMonthGrid(DateOnly monthStart, DateOnly selectedDate, List<MonthCalendarEvent> visibleEvents)
    {
        var headerCells = new NodeList();
        for (int i = 0; i < WeekdayHeaders.Length; i++)
        {
            headerCells.Add(new Div
            {
                Class = "px-2 py-2 text-[11px] font-semibold uppercase tracking-wider text-muted text-center",
                Children = [new UIText(WeekdayHeaders[i])],
            });
        }

        var headerRow = new Div
        {
            Class = "grid grid-cols-7 border-b border-border-subtle bg-surface-muted/30",
            Children = headerCells,
        };

        int offset = ((int)monthStart.DayOfWeek + 6) % 7; // Monday = 0
        var gridStart = monthStart.AddDays(-offset);
        int daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
        int totalCells = offset + daysInMonth > 35 ? 42 : 35;

        var dayLookup = new Dictionary<DateOnly, List<MonthCalendarEvent>>();
        for (int i = 0; i < visibleEvents.Count; i++)
        {
            var ev = visibleEvents[i];
            if (!dayLookup.TryGetValue(ev.Date, out var list))
            {
                list = new List<MonthCalendarEvent>();
                dayLookup[ev.Date] = list;
            }
            list.Add(ev);
        }

        var cells = new NodeList();
        for (int i = 0; i < totalCells; i++)
        {
            var date = gridStart.AddDays(i);
            bool inMonth = date.Month == monthStart.Month;
            bool isToday = date == DefaultToday;
            bool isSelected = date == selectedDate;

            dayLookup.TryGetValue(date, out var dayEvents);
            dayEvents?.Sort((a, b) => a.StartMinute.CompareTo(b.StartMinute));

            var chipNodes = new NodeList();
            if (dayEvents is { Count: > 0 })
            {
                int showCount = Math.Min(2, dayEvents.Count);
                for (int eIdx = 0; eIdx < showCount; eIdx++)
                {
                    var ev = dayEvents[eIdx];
                    string chipTone = ev.Tone switch
                    {
                        BlockStatusTone.Accent => "bg-accent-subtle text-accent border-accent/25",
                        BlockStatusTone.Success => "bg-success-subtle text-success border-success/25",
                        BlockStatusTone.Warning => "bg-warning-subtle text-warning border-warning/25",
                        BlockStatusTone.Danger => "bg-danger-subtle text-danger border-danger/25",
                        _ => "bg-surface-muted text-foreground border-border",
                    };

                    var chip = new Div
                    {
                        Class = BlockParts.Cn("flex items-center gap-1 rounded-[6px] border px-1.5 py-0.5 text-[11px] font-medium truncate", chipTone),
                        Children =
                        [
                            new Span { Class = BlockParts.Cn("size-1.5 shrink-0 rounded-pill", BlockParts.ToneDotClass(ev.Tone)) },
                            new Span { Class = "truncate", Children = [new UIText(ev.Title)] },
                        ],
                    };
                    chipNodes.Add(chip);
                }

                if (dayEvents.Count > 2)
                {
                    int extra = dayEvents.Count - 2;
                    chipNodes.Add(new Div
                    {
                        Class = "px-1 text-[11px] font-semibold text-accent",
                        Children = [new UIText("+" + extra.ToString(CultureInfo.InvariantCulture) + " more")],
                    });
                }
            }

            var capturedDate = date;
            var dayNum = new Span
            {
                Class = BlockParts.Cn(
                    "inline-flex size-6 items-center justify-center rounded-pill text-xs font-semibold tabular-nums",
                    isToday ? "bg-accent text-accent-foreground" : inMonth ? "text-foreground" : "text-muted"),
                Children = [new UIText(date.Day.ToString(CultureInfo.InvariantCulture))],
            };

            var cell = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-screen-tile flex min-h-[96px] flex-col items-stretch justify-start gap-1 border-b border-r border-border-subtle p-1.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected ? "bg-accent-subtle/35 ring-1 ring-inset ring-accent" : inMonth ? "bg-surface hover:bg-surface-muted/40" : "bg-surface-muted/20 hover:bg-surface-muted/40"),
                OnClick = _ => SelectDate(capturedDate),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            dayNum,
                            dayEvents is { Count: > 0 }
                                ? new Span
                                {
                                    Class = "text-[10px] font-medium text-muted tabular-nums",
                                    Children = [new UIText(dayEvents.Count.ToString(CultureInfo.InvariantCulture))],
                                }
                                : new Span(),
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1 min-w-0", Children = chipNodes },
                ],
            };
            cell.Attributes["type"] = "button";
            cells.Add(cell);
        }

        return new Div
        {
            Class = "overflow-hidden rounded-panel border border-border bg-surface",
            Children =
            [
                headerRow,
                new Div { Class = "grid grid-cols-7", Children = cells },
            ],
        };
    }

    private Div BuildDayPanel(
        DateOnly selectedDate,
        List<MonthCalendarEvent> allEvents,
        List<MonthCalendarEvent> filteredEvents,
        MonthCalendarViewFilter filter)
    {
        var dayEvents = allEvents
            .Where(e => e.Date == selectedDate)
            .OrderBy(e => e.StartMinute)
            .ToList();

        int busyMinutes = 0;
        for (int i = 0; i < dayEvents.Count; i++)
        {
            busyMinutes += Math.Max(0, dayEvents[i].EndMinute - dayEvents[i].StartMinute);
        }
        double busyHours = busyMinutes / 60.0;
        var gaps = ComputeFreeGaps(dayEvents);

        var panelChildren = new NodeList
        {
            new Div
            {
                Class = "flex items-start justify-between gap-2 border-b border-border-subtle pb-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "text-sm font-semibold text-foreground",
                                Children = [new UIText(selectedDate.ToString("dddd, MMM d", CultureInfo.InvariantCulture))],
                            },
                            new Div
                            {
                                Class = "text-xs text-secondary tabular-nums",
                                Children = [new UIText(dayEvents.Count.ToString(CultureInfo.InvariantCulture) + " events · " + busyHours.ToString("0.#", CultureInfo.InvariantCulture) + "h busy")],
                            },
                        ],
                    },
                    new Badge
                    {
                        Variant = busyHours >= 5.0 ? BadgeVariant.Warning : BadgeVariant.Success,
                        Children = [new UIText(busyHours >= 5.0 ? "Heavy day" : "Balanced")],
                    },
                ],
            },
        };

        // Busy meter
        panelChildren.Add(new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between text-[11px] text-secondary",
                    Children =
                    [
                        new UIText("Daily capacity (8h)"),
                        new UIText(((int)Math.Clamp(busyHours / 8.0 * 100.0, 0, 100)).ToString(CultureInfo.InvariantCulture) + "%"),
                    ],
                },
                BlockParts.ProgressBar(busyHours / 8.0, busyHours >= 6.0 ? "bg-warning" : "bg-accent", "h-1.5"),
            ],
        });

        // Free gaps with Quick-Block buttons
        var gapRows = new NodeList();
        if (gaps.Count == 0)
        {
            gapRows.Add(new Div
            {
                Class = "text-xs text-muted",
                Children = [new UIText("No open 45m+ gaps between 09:00 and 18:00.")],
            });
        }
        else
        {
            for (int i = 0; i < Math.Min(3, gaps.Count); i++)
            {
                var (start, end) = gaps[i];
                int blockEnd = Math.Min(end, start + 60);
                int capturedStart = start;
                int capturedEnd = blockEnd;
                gapRows.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2 rounded-control border border-dashed border-border bg-surface px-2.5 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 text-xs text-secondary tabular-nums",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Clock, "size-3.5 text-muted"),
                                new UIText(FormatTime(start) + " – " + FormatTime(end)),
                            ],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => QuickBlockGap(selectedDate, capturedStart, capturedEnd),
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Plus, "size-3"),
                                new UIText("Quick-Block"),
                            ],
                        },
                    ],
                });
            }
        }

        panelChildren.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                new Div { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Free gaps")] },
                new Div { Class = "flex flex-col gap-1.5", Children = gapRows },
            ],
        });

        // Event list (selected day or view-filtered list)
        List<MonthCalendarEvent> listToShow = filter == MonthCalendarViewFilter.All
            ? dayEvents
            : filteredEvents
                .Where(e => filter == MonthCalendarViewFilter.Upcoming ? e.Date >= DefaultToday : true)
                .OrderBy(e => e.Date)
                .ThenBy(e => e.StartMinute)
                .Take(6)
                .ToList();

        string sectionHeading = filter switch
        {
            MonthCalendarViewFilter.Upcoming => "Upcoming schedule",
            MonthCalendarViewFilter.Invitations => "Pending invitations",
            MonthCalendarViewFilter.Teammates => "Teammates calendar",
            _ => "Day agenda",
        };

        var eventNodes = new NodeList();
        if (listToShow.Count == 0)
        {
            eventNodes.Add(new Div
            {
                Class = "rounded-control border border-border-subtle bg-surface px-3 py-4 text-center text-xs text-muted",
                Children = [new UIText("Nothing scheduled for this selection.")],
            });
        }
        else
        {
            for (int i = 0; i < listToShow.Count; i++)
            {
                var ev = listToShow[i];
                bool isSelected = string.Equals(_selectedEventId.Value, ev.Id, StringComparison.Ordinal);
                string capturedId = ev.Id;

                var cardChildren = new NodeList
                {
                    new Div
                    {
                        Class = "flex items-start justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Span { Class = BlockParts.Cn("size-2 shrink-0 rounded-pill", BlockParts.ToneDotClass(ev.Tone)) },
                                    new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(ev.Title)] },
                                ],
                            },
                            new Badge
                            {
                                Variant = BlockParts.ToBadgeVariant(ev.Tone),
                                Children = [new UIText(ev.Calendar)],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 text-[11px] text-secondary tabular-nums",
                        Children =
                        [
                            new UIText((filter != MonthCalendarViewFilter.All ? ev.Date.ToString("MMM d", CultureInfo.InvariantCulture) + " · " : "") + FormatTime(ev.StartMinute) + " – " + FormatTime(ev.EndMinute)),
                            !string.IsNullOrEmpty(ev.Location) ? new UIText("· " + ev.Location) : new Span(),
                        ],
                    },
                };

                if (!string.IsNullOrEmpty(ev.Teammate))
                {
                    cardChildren.Add(new Div
                    {
                        Class = "flex items-center gap-1.5 text-[11px] text-muted",
                        Children =
                        [
                            new Avatar { Name = ev.Teammate, Size = ControlSize.Small },
                            new UIText(ev.Teammate),
                        ],
                    });
                }

                if (ev.IsInvitation)
                {
                    if (ev.InvitationStatus is null)
                    {
                        cardChildren.Add(new Div
                        {
                            Class = "mt-1 flex items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => RespondInvitation(capturedId, "Accepted"),
                                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-3"), new UIText("Accept")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ => RespondInvitation(capturedId, "Declined"),
                                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3"), new UIText("Decline")],
                                },
                            ],
                        });
                    }
                    else
                    {
                        cardChildren.Add(new Badge
                        {
                            Variant = string.Equals(ev.InvitationStatus, "Accepted", StringComparison.Ordinal) ? BadgeVariant.Success : BadgeVariant.Danger,
                            Children = [new UIText(ev.InvitationStatus)],
                        });
                    }
                }
                else if (isSelected)
                {
                    cardChildren.Add(new Div
                    {
                        Class = "mt-1 flex items-center gap-1.5",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => MoveEventByDays(capturedId, 1),
                                Children = [new UIText("Move +1d")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => RemoveEvent(capturedId),
                                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3"), new UIText("Remove")],
                            },
                        ],
                    });
                }

                eventNodes.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "arc-screen-tile flex flex-col gap-1.5 rounded-control border p-2.5 cursor-pointer",
                        isSelected ? "border-accent bg-accent-subtle/25" : "border-border bg-surface hover:border-border-strong"),
                    OnClick = _ => _selectedEventId.Value = capturedId,
                    Children = cardChildren,
                });
            }
        }

        panelChildren.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                new Div { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText(sectionHeading)] },
                new Div { Class = "flex flex-col gap-2", Children = eventNodes },
            ],
        });

        return new Div
        {
            Class = "flex flex-col gap-4 rounded-panel border border-border bg-surface-raised p-4",
            Children = panelChildren,
        };
    }

    private void GoToMonth(DateOnly nextMonth)
    {
        _visibleMonth.Value = new DateOnly(nextMonth.Year, nextMonth.Month, 1);
        _selectedDate.Value = _visibleMonth.Value;
        _announcement.Value = "Viewing " + nextMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
    }

    private void JumpToToday()
    {
        _visibleMonth.Value = new DateOnly(DefaultToday.Year, DefaultToday.Month, 1);
        _selectedDate.Value = DefaultToday;
        _announcement.Value = "Jumped to today, " + DefaultToday.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
    }

    private void SelectDate(DateOnly date)
    {
        _selectedDate.Value = date;
        if (date.Month != _visibleMonth.Peek().Month || date.Year != _visibleMonth.Peek().Year)
        {
            _visibleMonth.Value = new DateOnly(date.Year, date.Month, 1);
        }
        _announcement.Value = "Selected " + date.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);
    }

    private void SetFilter(MonthCalendarViewFilter filter)
    {
        _filter.Value = filter;
        _announcement.Value = "Filtered calendar to " + filter.ToString();
    }

    private void QuickBlockGap(DateOnly date, int startMinute, int endMinute)
    {
        var next = new List<MonthCalendarEvent>(_events.Peek());
        string id = BlockParts.NextId("focus");
        next.Add(new MonthCalendarEvent(
            id,
            "Focus block",
            date,
            startMinute,
            endMinute,
            "Focus",
            BlockStatusTone.Success,
            "Do not disturb"));
        _events.Value = next;
        _selectedEventId.Value = id;
        _announcement.Value = "Blocked focus time " + FormatTime(startMinute) + " to " + FormatTime(endMinute);
    }

    private void RespondInvitation(string id, string response)
    {
        var next = _events.Peek()
            .Select(e => string.Equals(e.Id, id, StringComparison.Ordinal) ? e with { InvitationStatus = response } : e)
            .ToList();
        _events.Value = next;
        _announcement.Value = "Invitation marked " + response;
    }

    private void MoveEventByDays(string id, int days)
    {
        DateOnly? movedTo = null;
        var next = _events.Peek()
            .Select(e =>
            {
                if (!string.Equals(e.Id, id, StringComparison.Ordinal)) return e;
                movedTo = e.Date.AddDays(days);
                return e with { Date = movedTo.Value };
            })
            .ToList();
        _events.Value = next;
        if (movedTo.HasValue)
        {
            _selectedDate.Value = movedTo.Value;
            _announcement.Value = "Rescheduled event to " + movedTo.Value.ToString("MMM d", CultureInfo.InvariantCulture);
        }
    }

    private void RemoveEvent(string id)
    {
        _events.Value = _events.Peek().Where(e => !string.Equals(e.Id, id, StringComparison.Ordinal)).ToList();
        _selectedEventId.Value = null;
        _announcement.Value = "Removed event from calendar";
    }

    private static List<MonthCalendarEvent> FilterEvents(List<MonthCalendarEvent> events, MonthCalendarViewFilter filter) => filter switch
    {
        MonthCalendarViewFilter.Upcoming => events.Where(e => e.Date >= DefaultToday).ToList(),
        MonthCalendarViewFilter.Invitations => events.Where(e => e.IsInvitation).ToList(),
        MonthCalendarViewFilter.Teammates => events.Where(e => !string.IsNullOrEmpty(e.Teammate)).ToList(),
        _ => events,
    };

    private static List<(int Start, int End)> ComputeFreeGaps(List<MonthCalendarEvent> dayEvents)
    {
        const int workStart = 9 * 60;
        const int workEnd = 18 * 60;
        var gaps = new List<(int Start, int End)>();
        int cursor = workStart;

        for (int i = 0; i < dayEvents.Count; i++)
        {
            int s = Math.Max(workStart, dayEvents[i].StartMinute);
            int e = Math.Min(workEnd, dayEvents[i].EndMinute);
            if (s - cursor >= 45)
            {
                gaps.Add((cursor, s));
            }
            if (e > cursor)
            {
                cursor = e;
            }
        }

        if (workEnd - cursor >= 45)
        {
            gaps.Add((cursor, workEnd));
        }

        return gaps;
    }

    private static string FormatTime(int minuteOfDay)
    {
        int h = Math.Clamp(minuteOfDay / 60, 0, 23);
        int m = Math.Clamp(minuteOfDay % 60, 0, 59);
        return h.ToString("00", CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture);
    }

    private static List<MonthCalendarEvent> CreateDefaultEvents() =>
    [
        new("evt-1", "Design critique", new DateOnly(2026, 10, 14), 9 * 60 + 30, 10 * 60 + 30, "Product", BlockStatusTone.Accent, "Studio B", Teammate: "Nadia Chen"),
        new("evt-2", "Q4 roadmap sync", new DateOnly(2026, 10, 14), 11 * 60, 12 * 60, "Leadership", BlockStatusTone.Warning, "Room 4A", IsInvitation: true),
        new("evt-3", "Customer call: Harbor", new DateOnly(2026, 10, 14), 14 * 60, 15 * 60, "External", BlockStatusTone.Success, "Meet", Teammate: "Devon Brooks"),
        new("evt-4", "Release readiness", new DateOnly(2026, 10, 14), 16 * 60, 16 * 60 + 45, "Engineering", BlockStatusTone.Danger, "Bridge 2"),
        new("evt-5", "Sprint planning", new DateOnly(2026, 10, 12), 10 * 60, 11 * 60 + 30, "Product", BlockStatusTone.Accent, "Main hall", Teammate: "Sora Takahashi"),
        new("evt-6", "Brand refresh review", new DateOnly(2026, 10, 15), 13 * 60, 14 * 60, "Design", BlockStatusTone.Accent, "Studio A", IsInvitation: true),
        new("evt-7", "Accessibility audit", new DateOnly(2026, 10, 16), 10 * 60, 11 * 60, "Engineering", BlockStatusTone.Success, "Remote", Teammate: "Liam Patel"),
        new("evt-8", "Quarterly all-hands", new DateOnly(2026, 10, 20), 15 * 60, 16 * 60 + 30, "Company", BlockStatusTone.Warning, "Auditorium", IsInvitation: true),
        new("evt-9", "Billing architecture", new DateOnly(2026, 10, 22), 11 * 60, 12 * 60, "Engineering", BlockStatusTone.Accent, "Room 2C", Teammate: "Nadia Chen"),
        new("evt-10", "Offsite logistics", new DateOnly(2026, 10, 26), 14 * 60, 15 * 60, "Operations", BlockStatusTone.Neutral, "Lobby"),
        new("evt-11", "Design systems office hours", new DateOnly(2026, 10, 8), 11 * 60, 12 * 60, "Design", BlockStatusTone.Success, "Studio B"),
        new("evt-12", "Incident postmortem", new DateOnly(2026, 10, 19), 9 * 60, 10 * 60, "Engineering", BlockStatusTone.Danger, "Room 3B", Teammate: "Devon Brooks"),
    ];
}
