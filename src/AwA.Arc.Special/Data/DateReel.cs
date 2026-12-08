using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Column ordering of a <see cref="DateReel"/>.</summary>
public enum DateReelOrder
{
    MonthDayYear,
    DayMonthYear,
    YearMonthDay,
}

/// <summary>
/// Cylindrical three-drum date picker (Month · Day · Year) with perspective-scaled rows,
/// scroll-wheel and click stepping, keyboard navigation, and automatic leap-year day clamping.
/// </summary>
public sealed partial class DateReel : Component
{
    private static readonly string[] s_shortMonths =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static readonly string[] s_fullMonths =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    private readonly State<DateTime> _selected = new(new DateTime(2026, 5, 14));

    /// <summary>Optional controlled selected date.</summary>
    public DateTime? SelectedDate { get; set; }

    /// <summary>Earliest selectable date (default 1950-01-01).</summary>
    public DateTime MinDate { get; set; } = new(1950, 1, 1);

    /// <summary>Latest selectable date (default 2050-12-31).</summary>
    public DateTime MaxDate { get; set; } = new(2050, 12, 31);

    /// <summary>Column order (MonthDayYear, DayMonthYear, or YearMonthDay).</summary>
    public DateReelOrder Order { get; set; } = DateReelOrder.MonthDayYear;

    /// <summary>Whether to display full month names instead of 3-letter abbreviations (default false).</summary>
    public bool UsesFullMonthNames { get; set; }

    /// <summary>Odd number of visible rows per drum (3, 5, or 7; default 5).</summary>
    public int VisibleItemCount { get; set; } = 5;

    /// <summary>Accessible heading for the day wheel.</summary>
    public string DayLabel { get; set; } = "Day";

    /// <summary>Accessible heading for the month wheel.</summary>
    public string MonthLabel { get; set; } = "Month";

    /// <summary>Accessible heading for the year wheel.</summary>
    public string YearLabel { get; set; } = "Year";

    /// <summary>Invoked when the selected date changes (oldDate, newDate).</summary>
    public Action<DateTime, DateTime>? OnSelectedDateChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var min = MinDate.Date;
        var max = MaxDate.Date >= min ? MaxDate.Date : min;
        var current = ClampDate((SelectedDate ?? _selected.Value).Date, min, max);
        int visible = Math.Clamp(VisibleItemCount, 3, 7);
        if (visible % 2 == 0) visible++;
        int half = visible / 2;

        var monthCol = BuildWheel(
            MonthLabel,
            "arc-date-reel-column-month",
            UsesFullMonthNames ? "w-[116px]" : "w-[82px]",
            half,
            offset => FormatMonth(Wrap(current.Month - 1 + offset, 12)),
            delta => SetDate(current, AddMonthsSafe(current, delta), min, max));

        int daysInMonth = DateTime.DaysInMonth(current.Year, current.Month);
        var dayCol = BuildWheel(
            DayLabel,
            "arc-date-reel-column-day",
            "w-[64px]",
            half,
            offset => (Wrap(current.Day - 1 + offset, daysInMonth) + 1).ToString("00", CultureInfo.InvariantCulture),
            delta => SetDate(current, WithDayWrapped(current, delta), min, max));

        var yearCol = BuildWheel(
            YearLabel,
            "arc-date-reel-column-year",
            "w-[82px]",
            half,
            offset =>
            {
                int y = current.Year + offset;
                return y < min.Year || y > max.Year ? "" : y.ToString(CultureInfo.InvariantCulture);
            },
            delta => SetDate(current, AddYearsSafe(current, delta), min, max));

        NodeList columns = Order switch
        {
            DateReelOrder.DayMonthYear => [dayCol, monthCol, yearCol],
            DateReelOrder.YearMonthDay => [yearCol, monthCol, dayCol],
            _ => [monthCol, dayCol, yearCol],
        };

        var todayBtn = new UIButton
        {
            Class = "inline-flex h-6 items-center rounded-pill bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => SetDate(current, DateTime.Today, min, max),
            Children = [new UIText("Today")],
        };
        todayBtn.Attributes["type"] = "button";

        var readout = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 text-xs font-medium text-secondary",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Calendar, "size-3.5 text-accent pointer-events-none"),
                        new UIText(current.ToString("ddd, MMM d, yyyy", CultureInfo.InvariantCulture))
                        {
                            Class = "font-semibold text-foreground tabular-nums",
                        },
                    ],
                },
                todayBtn,
            ],
        };
        readout.Attributes["data-slot"] = "arc-date-reel-readout";

        var drumRow = new Div
        {
            Class = "relative flex items-center justify-center gap-1.5 py-1",
            Children =
            [
                // Center highlight lens band
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-1 top-1/2 h-9 -translate-y-1/2 rounded-control border border-border bg-accent-subtle/60",
                },
                .. columns,
            ],
        };

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = "Date reel picker",
            Children = [readout, drumRow],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-date-reel",
            "inline-flex flex-col gap-2 rounded-surface border border-border bg-surface-raised p-4 text-foreground shadow-raised select-none",
            Class,
            Rest);
    }

    private static Node BuildWheel(
        string heading,
        string slot,
        string widthClass,
        int half,
        Func<int, string> labelAt,
        Action<int> stepBy)
    {
        var rows = new NodeList();
        for (int offset = -half; offset <= half; offset++)
        {
            int capturedOffset = offset;
            string text = labelAt(offset);
            int dist = Math.Abs(offset);
            float opacity = dist == 0 ? 1f : dist == 1 ? 0.56f : 0.26f;
            float scale = dist == 0 ? 1.0f : dist == 1 ? 0.90f : 0.80f;

            var itemBtn = new UIButton
            {
                Key = offset.ToString(CultureInfo.InvariantCulture),
                Disabled = string.IsNullOrEmpty(text),
                Class = ArcSpecialParts.Cn(
                    "relative z-10 flex h-8 w-full items-center justify-center rounded-control text-sm tabular-nums transition-all cursor-pointer disabled:pointer-events-none",
                    dist == 0 ? "font-semibold text-foreground" : "font-medium text-secondary hover:text-foreground"),
                Style = FormattableString.Invariant($"opacity:{opacity:0.##};transform:scale({scale:0.##});"),
                OnClick = _ =>
                {
                    if (capturedOffset != 0) stepBy(capturedOffset);
                },
                Children = [new UIText(text)],
            };
            itemBtn.Attributes["type"] = "button";
            rows.Add(itemBtn);
        }

        var wheel = new Div
        {
            TabIndex = 0,
            AriaLabel = heading,
            Class = ArcSpecialParts.Cn(
                "flex flex-col items-center gap-0.5 rounded-control py-1 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                widthClass),
            OnWheel = e =>
            {
                if (MathF.Abs(e.DeltaY) < 0.5f) return;
                e.PreventDefault();
                stepBy(e.DeltaY > 0f ? 1 : -1);
            },
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal)) { e.PreventDefault(); stepBy(1); }
                else if (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)) { e.PreventDefault(); stepBy(-1); }
                else if (string.Equals(e.Key, "PageDown", StringComparison.Ordinal)) { e.PreventDefault(); stepBy(3); }
                else if (string.Equals(e.Key, "PageUp", StringComparison.Ordinal)) { e.PreventDefault(); stepBy(-3); }
            },
            Children = rows,
        };
        wheel.Attributes["data-slot"] = slot;

        return new Div
        {
            Class = "flex flex-col items-center gap-1",
            Children =
            [
                new UIText(heading) { Class = "text-[10px] font-semibold tracking-wider text-muted uppercase" },
                wheel,
            ],
        };
    }

    private string FormatMonth(int zeroBasedMonth)
    {
        int idx = Wrap(zeroBasedMonth, 12);
        return UsesFullMonthNames ? s_fullMonths[idx] : s_shortMonths[idx];
    }

    private void SetDate(DateTime oldDate, DateTime candidate, DateTime min, DateTime max)
    {
        var clamped = ClampDate(candidate.Date, min, max);
        if (clamped == oldDate) return;
        _selected.Value = clamped;
        OnSelectedDateChanged?.Invoke(oldDate, clamped);
    }

    private static DateTime ClampDate(DateTime date, DateTime min, DateTime max)
        => date < min ? min : date > max ? max : date;

    private static DateTime AddMonthsSafe(DateTime date, int deltaMonths)
    {
        int totalMonths = (date.Year * 12 + (date.Month - 1)) + deltaMonths;
        int year = Math.Clamp(totalMonths / 12, 1, 9999);
        int month = Wrap(totalMonths, 12) + 1;
        int day = Math.Min(date.Day, DateTime.DaysInMonth(year, month));
        return new DateTime(year, month, day);
    }

    private static DateTime AddYearsSafe(DateTime date, int deltaYears)
    {
        int year = Math.Clamp(date.Year + deltaYears, 1, 9999);
        int day = Math.Min(date.Day, DateTime.DaysInMonth(year, date.Month));
        return new DateTime(year, date.Month, day);
    }

    private static DateTime WithDayWrapped(DateTime date, int deltaDays)
    {
        int dim = DateTime.DaysInMonth(date.Year, date.Month);
        int nextDay = Wrap(date.Day - 1 + deltaDays, dim) + 1;
        return new DateTime(date.Year, date.Month, nextDay);
    }

    private static int Wrap(int index, int count)
    {
        if (count <= 0) return 0;
        int r = index % count;
        return r < 0 ? r + count : r;
    }
}
