using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Which segment picker is open in a <see cref="BookingPill"/>.</summary>
public enum BookingPillPart
{
    None,
    Place,
    Dates,
    Guests,
}

/// <summary>One destination entry offered inside <see cref="BookingPill"/>.</summary>
public sealed record BookingPlace(string Name, string? Detail = null);

/// <summary>Submitted search criteria emitted by <see cref="BookingPill"/>.</summary>
public sealed record BookingPillQuery(
    string? Place,
    DateOnly? CheckIn,
    DateOnly? CheckOut,
    int Adults,
    int Children,
    int Infants);

/// <summary>
/// Compact multi-segment booking search pill (Where · When · Who · Search) whose active segment
/// opens an inline destination picker, interactive date-range calendar, or guest counter panel.
/// </summary>
public sealed partial class BookingPill : Component
{
    private static readonly BookingPlace[] s_defaultPlaces =
    [
        new("Kyoto", "Kansai, Japan"),
        new("Lisbon", "Coastal Portugal"),
        new("Reykjavik", "Southwest Iceland"),
        new("Oaxaca", "Southern Mexico"),
        new("Bergen", "Western Fjords, Norway"),
        new("Queenstown", "South Island, New Zealand"),
    ];

    private static readonly string[] s_weekdays = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"];

    private readonly State<BookingPillPart> _openPart = new(BookingPillPart.None);
    private readonly State<string?> _place = new((string?)null);
    private readonly State<string> _placeQuery = new("");
    private readonly State<DateOnly?> _checkIn = new((DateOnly?)null);
    private readonly State<DateOnly?> _checkOut = new((DateOnly?)null);
    private readonly State<DateOnly> _viewMonth = new(new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1));
    private readonly State<int> _adults = new(2);
    private readonly State<int> _children = new(0);
    private readonly State<int> _infants = new(0);
    private readonly State<string?> _lastSearchSummary = new((string?)null);

    /// <summary>Destinations offered in the Where picker; defaults to six curated cities.</summary>
    public IReadOnlyList<BookingPlace>? Places { get; set; }

    /// <summary>Optional controlled open segment.</summary>
    public BookingPillPart? OpenPart { get; set; }

    /// <summary>Optional controlled destination name.</summary>
    public string? Place { get; set; }

    /// <summary>Optional controlled check-in date.</summary>
    public DateOnly? CheckIn { get; set; }

    /// <summary>Optional controlled check-out date.</summary>
    public DateOnly? CheckOut { get; set; }

    /// <summary>Optional controlled adults count.</summary>
    public int? Adults { get; set; }

    /// <summary>Optional controlled children count.</summary>
    public int? Children { get; set; }

    /// <summary>Optional controlled infants count.</summary>
    public int? Infants { get; set; }

    /// <summary>Maximum combined adults and children (default 16).</summary>
    public int MaxGuests { get; set; } = 16;

    /// <summary>Maximum infants (default 5).</summary>
    public int MaxInfants { get; set; } = 5;

    /// <summary>Earliest selectable date; defaults to today.</summary>
    public DateOnly? MinDate { get; set; }

    /// <summary>Label for the place segment (default "Where").</summary>
    public string PlaceLabel { get; set; } = "Where";

    /// <summary>Label for the dates segment (default "When").</summary>
    public string DatesLabel { get; set; } = "When";

    /// <summary>Label for the guests segment (default "Who").</summary>
    public string GuestsLabel { get; set; } = "Who";

    /// <summary>Label for the search action button (default "Search").</summary>
    public string SearchText { get; set; } = "Search";

    /// <summary>Invoked when the user triggers Search.</summary>
    public Action<BookingPillQuery>? OnSearchRequested { get; set; }

    /// <summary>Invoked when the active segment opens or closes.</summary>
    public Action<BookingPillPart>? OnOpenPartChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var openPart = OpenPart ?? _openPart.Value;
        string? place = Place ?? _place.Value;
        DateOnly? checkIn = CheckIn ?? _checkIn.Value;
        DateOnly? checkOut = CheckOut ?? _checkOut.Value;
        int adults = Math.Max(0, Adults ?? _adults.Value);
        int children = Math.Max(0, Children ?? _children.Value);
        int infants = Math.Max(0, Infants ?? _infants.Value);
        bool isOpen = openPart != BookingPillPart.None;

        string placeDisplay = string.IsNullOrWhiteSpace(place) ? "Anywhere" : place;
        string datesDisplay = FormatDates(checkIn, checkOut);
        string guestsDisplay = FormatGuests(adults, children, infants);

        var placeSeg = BuildSegment(
            PlaceLabel,
            placeDisplay,
            !string.IsNullOrWhiteSpace(place),
            openPart == BookingPillPart.Place,
            "arc-booking-pill-place",
            () => TogglePart(openPart, BookingPillPart.Place));

        var datesSeg = BuildSegment(
            DatesLabel,
            datesDisplay,
            checkIn.HasValue,
            openPart == BookingPillPart.Dates,
            "arc-booking-pill-dates",
            () => TogglePart(openPart, BookingPillPart.Dates));

        var guestsSeg = BuildSegment(
            GuestsLabel,
            guestsDisplay,
            adults + children + infants > 0,
            openPart == BookingPillPart.Guests,
            "arc-booking-pill-guests",
            () => TogglePart(openPart, BookingPillPart.Guests));

        var searchBtn = new UIButton
        {
            AriaLabel = SearchText,
            Class = ArcSpecialParts.Cn(
                "inline-flex h-10 shrink-0 items-center justify-center gap-1.5 rounded-pill bg-accent text-accent-foreground font-semibold text-xs shadow-resting hover:bg-accent-strong transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                isOpen ? "px-4" : "w-10"),
            OnClick = _ => SubmitSearch(place, checkIn, checkOut, adults, children, infants),
            Children = isOpen
                ? [ArcSpecialParts.Glyph(ArcIcons.Search, "size-4 pointer-events-none"), new UIText(SearchText)]
                : [ArcSpecialParts.Glyph(ArcIcons.Search, "size-4 pointer-events-none")],
        };
        searchBtn.Attributes["type"] = "button";
        searchBtn.Attributes["data-slot"] = "arc-booking-pill-search";

        var pillBar = new Div
        {
            Class = ArcSpecialParts.Cn(
                "flex items-center gap-1 rounded-pill border border-border p-1.5 shadow-raised transition-colors",
                isOpen ? "bg-surface-muted" : "bg-surface-raised"),
            Children =
            [
                placeSeg,
                new Div { Class = "h-6 w-px bg-border-subtle shrink-0" },
                datesSeg,
                new Div { Class = "h-6 w-px bg-border-subtle shrink-0" },
                guestsSeg,
                searchBtn,
            ],
        };

        var rootChildren = new NodeList { pillBar };

        if (isOpen)
        {
            Node body = openPart switch
            {
                BookingPillPart.Place => BuildPlacePicker(place),
                BookingPillPart.Dates => BuildDatesPicker(checkIn, checkOut),
                _ => BuildGuestsPicker(adults, children, infants),
            };
            var panel = new Div
            {
                Class = "w-full rounded-surface border border-border bg-surface-raised p-4 shadow-floating",
                Children = [body],
            };
            panel.Attributes["data-slot"] = "arc-booking-pill-panel";
            rootChildren.Add(panel);
        }
        else if (!string.IsNullOrEmpty(_lastSearchSummary.Value))
        {
            var dismissBtn = new UIButton
            {
                AriaLabel = "Dismiss search summary",
                Class = "text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _lastSearchSummary.Value = null,
                Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
            };
            dismissBtn.Attributes["type"] = "button";

            rootChildren.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-1.5 text-xs text-secondary",
                Children =
                [
                    new UIText(_lastSearchSummary.Value),
                    dismissBtn,
                ],
            });
        }

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = "Trip booking search",
            Children = rootChildren,
        };

        return ArcSpecialParts.Style(
            root,
            "arc-booking-pill",
            "flex w-full max-w-[480px] flex-col gap-2.5 text-foreground",
            Class,
            Rest);
    }

    private static UIButton BuildSegment(string heading, string value, bool hasValue, bool active, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "flex min-w-0 flex-1 flex-col items-start rounded-pill px-3.5 py-1.5 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                active ? "bg-surface-raised shadow-resting" : "hover:bg-surface-muted/70"),
            OnClick = _ => onClick(),
            Children =
            [
                new UIText(heading) { Class = "text-[10px] font-semibold tracking-wide text-muted uppercase" },
                new UIText(value)
                {
                    Class = ArcSpecialParts.Cn(
                        "truncate max-w-full text-xs",
                        hasValue ? "font-semibold text-foreground" : "text-secondary"),
                },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private Node BuildPlacePicker(string? selectedPlace)
    {
        var places = Places is { Count: > 0 } custom ? custom : s_defaultPlaces;
        string query = _placeQuery.Value;

        var searchInput = new UIInput
        {
            Value = query,
            Placeholder = "Search destinations...",
            Class = "w-full h-9 rounded-control border border-border bg-surface px-3 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => _placeQuery.Value = e.Value,
        };

        var list = new Div { Class = "flex flex-col gap-1 max-h-[200px] overflow-y-auto" };
        int shown = 0;
        for (int i = 0; i < places.Count; i++)
        {
            var p = places[i];
            if (!string.IsNullOrWhiteSpace(query) &&
                !p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                (p.Detail is null || !p.Detail.Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            shown++;
            bool active = string.Equals(selectedPlace, p.Name, StringComparison.OrdinalIgnoreCase);
            var captured = p.Name;
            var btn = new UIButton
            {
                Key = p.Name,
                Class = ArcSpecialParts.Cn(
                    "flex w-full items-center gap-2.5 rounded-control px-2.5 py-2 text-left transition-colors cursor-pointer",
                    active ? "bg-accent-subtle text-accent" : "hover:bg-surface-muted text-foreground"),
                OnClick = _ =>
                {
                    _place.Value = captured;
                    SetOpenPart(BookingPillPart.Dates);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex size-8 shrink-0 items-center justify-center rounded-control bg-surface-muted text-secondary",
                        Children = [ArcSpecialParts.Glyph(ArcIcons.Globe, "size-4 pointer-events-none")],
                    },
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children = string.IsNullOrEmpty(p.Detail)
                            ? [new UIText(p.Name) { Class = "text-xs font-semibold truncate" }]
                            : [
                                new UIText(p.Name) { Class = "text-xs font-semibold truncate" },
                                new UIText(p.Detail) { Class = "text-[11px] text-muted truncate" },
                            ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            list.Children.Add(btn);
        }

        if (shown == 0)
        {
            list.Children.Add(new UIText("No matching destinations") { Class = "py-4 text-center text-xs text-muted" });
        }

        return new Div { Class = "flex flex-col gap-2.5", Children = [searchInput, list] };
    }

    private Node BuildDatesPicker(DateOnly? checkIn, DateOnly? checkOut)
    {
        var month = _viewMonth.Value;
        var minDate = MinDate ?? DateOnly.FromDateTime(DateTime.Today);
        int daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
        int startDow = (int)month.DayOfWeek;

        var prevMonth = new UIButton
        {
            AriaLabel = "Previous month",
            Class = "inline-flex size-7 items-center justify-center rounded-pill border border-border bg-surface hover:bg-surface-muted cursor-pointer",
            OnClick = _ => _viewMonth.Value = month.AddMonths(-1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-3.5 pointer-events-none")],
        };
        prevMonth.Attributes["type"] = "button";

        var nextMonth = new UIButton
        {
            AriaLabel = "Next month",
            Class = "inline-flex size-7 items-center justify-center rounded-pill border border-border bg-surface hover:bg-surface-muted cursor-pointer",
            OnClick = _ => _viewMonth.Value = month.AddMonths(1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5 pointer-events-none")],
        };
        nextMonth.Attributes["type"] = "button";

        var weekdayCells = new NodeList();
        for (int i = 0; i < s_weekdays.Length; i++)
        {
            weekdayCells.Add(new UIText(s_weekdays[i]) { Class = "text-center text-[10px] font-semibold text-muted" });
        }

        var gridCells = new NodeList();
        for (int pad = 0; pad < startDow; pad++)
        {
            gridCells.Add(new Div { Class = "h-8" });
        }

        for (int d = 1; d <= daysInMonth; d++)
        {
            var day = new DateOnly(month.Year, month.Month, d);
            bool disabled = day < minDate;
            bool isStart = checkIn.HasValue && day == checkIn.Value;
            bool isEnd = checkOut.HasValue && day == checkOut.Value;
            bool inRange = checkIn.HasValue && checkOut.HasValue && day > checkIn.Value && day < checkOut.Value;

            var captured = day;
            var cell = new UIButton
            {
                Key = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Disabled = disabled,
                Class = ArcSpecialParts.Cn(
                    "inline-flex h-8 w-full items-center justify-center rounded-pill text-xs tabular-nums transition-colors cursor-pointer disabled:opacity-30 disabled:pointer-events-none",
                    isStart || isEnd
                        ? "bg-accent text-accent-foreground font-semibold"
                        : inRange
                            ? "bg-accent-subtle text-accent font-medium"
                            : "text-foreground hover:bg-surface-muted"),
                OnClick = _ => PickDate(captured, checkIn, checkOut),
                Children = [new UIText(d.ToString(CultureInfo.InvariantCulture))],
            };
            cell.Attributes["type"] = "button";
            gridCells.Add(cell);
        }

        var clearBtn = new UIButton
        {
            Class = "text-xs font-medium text-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                _checkIn.Value = null;
                _checkOut.Value = null;
            },
            Children = [new UIText("Clear dates")],
        };
        clearBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex flex-col gap-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        prevMonth,
                        new UIText(month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)) { Class = "text-xs font-semibold text-foreground" },
                        nextMonth,
                    ],
                },
                new Div { Class = "grid grid-cols-7 gap-1", Children = weekdayCells },
                new Div { Class = "grid grid-cols-7 gap-1", Children = gridCells },
                new Div
                {
                    Class = "flex items-center justify-between border-t border-border-subtle pt-2",
                    Children =
                    [
                        new UIText(checkIn.HasValue && !checkOut.HasValue ? "Select check-out date" : "Select stay dates")
                        {
                            Class = "text-[11px] text-muted",
                        },
                        clearBtn,
                    ],
                },
            ],
        };
    }

    private Node BuildGuestsPicker(int adults, int children, int infants)
    {
        int totalGuests = adults + children;
        return new Div
        {
            Class = "flex flex-col divide-y divide-border-subtle",
            Children =
            [
                BuildStepperRow("Adults", "Ages 13 or above", adults, adults > 0, totalGuests < MaxGuests,
                    () => _adults.Value = Math.Max(0, adults - 1),
                    () => _adults.Value = adults + 1),
                BuildStepperRow("Children", "Ages 2–12", children, children > 0, totalGuests < MaxGuests,
                    () => _children.Value = Math.Max(0, children - 1),
                    () => _children.Value = children + 1),
                BuildStepperRow("Infants", "Under 2", infants, infants > 0, infants < MaxInfants,
                    () => _infants.Value = Math.Max(0, infants - 1),
                    () => _infants.Value = infants + 1),
            ],
        };
    }

    private static Node BuildStepperRow(string title, string detail, int count, bool canDec, bool canInc, Action onDec, Action onInc)
    {
        var dec = new UIButton
        {
            AriaLabel = "Decrease " + title,
            Disabled = !canDec,
            Class = "inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-surface-muted disabled:opacity-35 disabled:pointer-events-none cursor-pointer",
            OnClick = _ => onDec(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Minus, "size-3.5 pointer-events-none")],
        };
        dec.Attributes["type"] = "button";

        var inc = new UIButton
        {
            AriaLabel = "Increase " + title,
            Disabled = !canInc,
            Class = "inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-surface-muted disabled:opacity-35 disabled:pointer-events-none cursor-pointer",
            OnClick = _ => onInc(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none")],
        };
        inc.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex items-center justify-between py-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Children =
                    [
                        new UIText(title) { Class = "text-xs font-semibold text-foreground" },
                        new UIText(detail) { Class = "text-[11px] text-muted" },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-3",
                    Children =
                    [
                        dec,
                        new UIText(count.ToString(CultureInfo.InvariantCulture)) { Class = "min-w-[20px] text-center text-xs font-semibold tabular-nums" },
                        inc,
                    ],
                },
            ],
        };
    }

    private void TogglePart(BookingPillPart current, BookingPillPart target)
    {
        SetOpenPart(current == target ? BookingPillPart.None : target);
    }

    private void SetOpenPart(BookingPillPart next)
    {
        _openPart.Value = next;
        OnOpenPartChanged?.Invoke(next);
    }

    private void PickDate(DateOnly day, DateOnly? checkIn, DateOnly? checkOut)
    {
        if (!checkIn.HasValue || checkOut.HasValue || day <= checkIn.Value)
        {
            _checkIn.Value = day;
            _checkOut.Value = null;
        }
        else
        {
            _checkOut.Value = day;
            SetOpenPart(BookingPillPart.Guests);
        }
    }

    private void SubmitSearch(string? place, DateOnly? checkIn, DateOnly? checkOut, int adults, int children, int infants)
    {
        var query = new BookingPillQuery(place, checkIn, checkOut, adults, children, infants);
        _lastSearchSummary.Value = FormattableString.Invariant(
            $"{(string.IsNullOrWhiteSpace(place) ? "Anywhere" : place)} · {FormatDates(checkIn, checkOut)} · {FormatGuests(adults, children, infants)}");
        SetOpenPart(BookingPillPart.None);
        OnSearchRequested?.Invoke(query);
    }

    private static string FormatDates(DateOnly? checkIn, DateOnly? checkOut)
    {
        if (!checkIn.HasValue) return "Add dates";
        if (!checkOut.HasValue) return checkIn.Value.ToString("MMM d", CultureInfo.InvariantCulture);
        return checkIn.Value.Month == checkOut.Value.Month
            ? FormattableString.Invariant($"{checkIn.Value.ToString("MMM d", CultureInfo.InvariantCulture)}–{checkOut.Value.Day}")
            : FormattableString.Invariant($"{checkIn.Value.ToString("MMM d", CultureInfo.InvariantCulture)} – {checkOut.Value.ToString("MMM d", CultureInfo.InvariantCulture)}");
    }

    private static string FormatGuests(int adults, int children, int infants)
    {
        int guests = adults + children;
        if (guests == 0 && infants == 0) return "Add guests";
        string g = guests == 1 ? "1 guest" : FormattableString.Invariant($"{guests} guests");
        if (infants <= 0) return g;
        string inf = infants == 1 ? "1 infant" : FormattableString.Invariant($"{infants} infants");
        return g + ", " + inf;
    }
}
