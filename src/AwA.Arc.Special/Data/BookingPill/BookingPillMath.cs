using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>Computed geometry for one frame of the pill bar row (segments, gliding chip, dividers, search).</summary>
internal readonly record struct BookingPillRowLayout(
    Rect Segment0,
    Rect Segment1,
    Rect Segment2,
    Rect ChipRect,
    double ChipOpacity,
    double Divider0X,
    double Divider0Opacity,
    double Divider1X,
    double Divider1Opacity,
    Rect SearchRect)
{
    public Rect SegmentRect(int index) => index switch
    {
        0 => Segment0,
        1 => Segment1,
        _ => Segment2,
    };
}

/// <summary>Result of picking a day in the calendar range selector.</summary>
internal readonly record struct BookingPillDayPickResult(
    DateOnly? CheckIn,
    DateOnly? CheckOut,
    bool AdvanceToGuests,
    bool Accepted);

/// <summary>
/// Pure algorithmic core for <see cref="BookingPill"/>: row segment partitioning, weighted gliding chip geometry,
/// divider fades, popup horizontal anchoring, calendar grid hit-testing, guest constraint enforcement, and
/// culture-aware formatting — ported 1:1 from <c>TKCode.Arc.Special/Data/BookingPill</c>.
/// </summary>
internal static class BookingPillMath
{
    internal const int MonthRows = 6;
    internal const double EnterOffsetPx = 4.0;
    internal const double EnterScale = 0.97;
    internal const double SwapRisePx = 4.0;
    internal const double SwapBlurPx = 3.0;

    /// <summary>
    /// Computes exact segment boxes, blended gliding chip box/opacity, divider positions/opacities, and search box
    /// matching <c>BookingPillRow.ArrangeOverride</c> 1:1.
    /// </summary>
    public static BookingPillRowLayout ComputeRowLayout(
        double rowWidth,
        double rowHeight,
        double searchWidth,
        double searchHeight,
        double openGrow,
        double open0,
        double open1,
        double open2,
        int openIndex)
    {
        double w = Math.Max(0.0, rowWidth);
        double h = Math.Max(0.0, rowHeight);
        double sw = Math.Clamp(searchWidth, 0.0, w);
        double sh = Math.Clamp(searchHeight, 0.0, h);
        var searchRect = new Rect((float)(w - sw), (float)((h - sh) * 0.5), (float)sw, (float)sh);

        double rest = Math.Max(0.0, w - sw);
        double w0 = 1.0 + openGrow * open0;
        double w1 = 1.0 + openGrow * open1;
        double w2 = 1.0 + openGrow * open2;
        double total = Math.Max(1e-6, w0 + w1 + w2);

        double s0W = rest * w0 / total;
        double s1W = rest * w1 / total;
        double s2W = Math.Max(0.0, rest - s0W - s1W);

        var box0 = new Rect(0f, 0f, (float)s0W, (float)h);
        var box1 = new Rect((float)s0W, 0f, (float)s1W, (float)h);
        var box2 = new Rect((float)(s0W + s1W), 0f, (float)s2W, (float)h);

        // Weighted blend across partly-open segments so the chip glides smoothly from one to the next.
        double sum = open0 + open1 + open2;
        Rect chipRect;
        if (sum > 0.001)
        {
            double left = (box0.Left * open0 + box1.Left * open1 + box2.Left * open2) / sum;
            double right = (box0.Right * open0 + box1.Right * open1 + box2.Right * open2) / sum;
            chipRect = new Rect((float)left, 0f, (float)Math.Max(0.0, right - left), (float)h);
        }
        else
        {
            chipRect = openIndex switch
            {
                1 => box1,
                2 => box2,
                _ => box0,
            };
        }

        double chipOpacity = Math.Clamp(sum, 0.0, 1.0);
        double div0Op = 1.0 - Math.Clamp(Math.Max(open0, open1), 0.0, 1.0);
        double div1Op = 1.0 - Math.Clamp(Math.Max(open1, open2), 0.0, 1.0);

        return new BookingPillRowLayout(
            box0,
            box1,
            box2,
            chipRect,
            chipOpacity,
            box0.Right,
            div0Op,
            box1.Right,
            div1Op,
            searchRect);
    }

    /// <summary>
    /// Computes horizontal anchor offset of the picker panel beneath the pill:
    /// Place -> left aligned, Dates -> centered, Guests -> right aligned.
    /// </summary>
    public static double ComputePanelLeft(double pillWidth, double panelWidth, BookingPillPart part)
    {
        double maxLeft = Math.Max(0.0, pillWidth - panelWidth);
        return part switch
        {
            BookingPillPart.Place => 0.0,
            BookingPillPart.Dates => maxLeft * 0.5,
            BookingPillPart.Guests => maxLeft,
            _ => maxLeft * 0.5,
        };
    }

    /// <summary>
    /// Computes the horizontal transform-origin fraction (0..1) of the picker popup for origin-aware scale motion.
    /// </summary>
    public static double ComputePopupOriginX(BookingPillPart part) => part switch
    {
        BookingPillPart.Place => 0.2,
        BookingPillPart.Guests => 0.8,
        _ => 0.5,
    };

    /// <summary>
    /// Estimates expanded search button width from <paramref name="searchText"/>:
    /// 15px left + 18px icon + 8px gap + text width + 15px right, at least <see cref="BookingPillMetrics.SearchSize"/>.
    /// </summary>
    public static double EstimateExpandedSearchWidth(string? searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return BookingPillMetrics.SearchSize;
        }
        // Approximate 14px SemiBold glyph width (~8.1px average) with generous breathing room so text never clips.
        double textW = Math.Ceiling(searchText.Trim().Length * 8.1) + 4.0;
        double expanded = 15.0 + BookingPillMetrics.GlyphSize + 8.0 + textW + 15.0;
        return Math.Max(BookingPillMetrics.SearchSize, Math.Round(expanded));
    }

    /// <summary>First day of the 6x7 calendar grid holding the 1st of <paramref name="month"/>.</summary>
    public static DateOnly GridStart(DateOnly month, DayOfWeek firstDay)
    {
        var firstOfMonth = new DateOnly(month.Year, month.Month, 1);
        int offset = ((int)firstOfMonth.DayOfWeek - (int)firstDay + 7) % 7;
        return firstOfMonth.AddDays(-offset);
    }

    /// <summary>Header height above the 6 day rows in <see cref="BookingPillMonthSurface"/>.</summary>
    public static double MonthHeaderHeight(double cellSize) => Math.Round(cellSize * 0.7);

    /// <summary>Total height of the calendar surface (weekday header + 6 day rows).</summary>
    public static double MonthTotalHeight(double cellSize) => MonthHeaderHeight(cellSize) + cellSize * MonthRows;

    /// <summary>Hit-tests a point within the month surface to a day in <paramref name="month"/>, or null.</summary>
    public static DateOnly? DayAt(double x, double y, double width, double cellSize, DateOnly month, DayOfWeek firstDay)
    {
        double headerH = MonthHeaderHeight(cellSize);
        if (y < headerH || x < 0.0 || x >= width || width <= 0.0 || cellSize <= 0.0)
        {
            return null;
        }
        int col = Math.Clamp((int)(x / (width / 7.0)), 0, 6);
        int row = (int)((y - headerH) / cellSize);
        if (row < 0 || row >= MonthRows)
        {
            return null;
        }
        var day = GridStart(month, firstDay).AddDays(row * 7 + col);
        return day.Month == month.Month ? day : null;
    }

    /// <summary>Returns true if <paramref name="day"/> is pickable under <paramref name="minDate"/>.</summary>
    public static bool CanPickDay(DateOnly day, DateOnly? minDate)
        => !minDate.HasValue || day >= minDate.Value;

    /// <summary>
    /// Applies the official two-step stay selection state machine:
    /// first pick sets check-in; next pick after check-in sets check-out and advances to Guests;
    /// a pick on/before check-in or when both are already set starts a new stay.
    /// </summary>
    public static BookingPillDayPickResult PickDay(DateOnly day, DateOnly? checkIn, DateOnly? checkOut, DateOnly? minDate)
    {
        if (!CanPickDay(day, minDate))
        {
            return new BookingPillDayPickResult(checkIn, checkOut, AdvanceToGuests: false, Accepted: false);
        }
        if (checkIn is { } from && checkOut is null && day > from)
        {
            return new BookingPillDayPickResult(from, day, AdvanceToGuests: true, Accepted: true);
        }
        return new BookingPillDayPickResult(day, null, AdvanceToGuests: false, Accepted: true);
    }

    /// <summary>
    /// Enforces official guest constraints: non-negative counts, Adults + Children &lt;= MaxGuests,
    /// Infants &lt;= MaxInfants, and the last adult stays while children or infants travel along.
    /// </summary>
    public static bool CanChangeGuests(
        int adults,
        int children,
        int infants,
        int maxGuests,
        int maxInfants,
        int kind,
        int delta)
    {
        int current = kind switch
        {
            0 => adults,
            1 => children,
            _ => infants,
        };
        int next = current + delta;
        if (next < 0)
        {
            return false;
        }
        if (delta > 0)
        {
            return kind == 2 ? next <= maxInfants : adults + children + delta <= maxGuests;
        }
        // Last adult cannot be removed while children or infants are present.
        return kind != 0 || next > 0 || (children == 0 && infants == 0);
    }

    /// <summary>
    /// Applies a guest count increment/decrement, auto-adding 1 adult if a child or infant is added when Adults == 0.
    /// </summary>
    public static (int Adults, int Children, int Infants, bool Changed) ApplyGuestChange(
        int adults,
        int children,
        int infants,
        int maxGuests,
        int maxInfants,
        int kind,
        int delta)
    {
        if (!CanChangeGuests(adults, children, infants, maxGuests, maxInfants, kind, delta))
        {
            return (adults, children, infants, false);
        }
        switch (kind)
        {
            case 0:
                adults += delta;
                break;
            case 1:
                children += delta;
                break;
            default:
                infants += delta;
                break;
        }
        // Children and infants travel with an adult (also clamp to MaxGuests if needed).
        if (kind != 0 && delta > 0 && adults == 0)
        {
            adults = 1;
        }
        return (adults, children, infants, true);
    }

    public static string Plural(string one, string many, int count, CultureInfo culture)
        => string.Format(culture, count == 1 ? one : many, count);

    public static string FormatPlaceSummary(string? place, string anyPlaceText)
        => string.IsNullOrWhiteSpace(place) ? anyPlaceText : place;

    /// <summary>Formats "Mar 14 – 18", "Mar 30 – Apr 2", "Mar 14 –", or <paramref name="anyDatesText"/>.</summary>
    public static string FormatDatesSummary(DateOnly? checkIn, DateOnly? checkOut, string anyDatesText, CultureInfo culture)
    {
        if (checkIn is not { } from)
        {
            return anyDatesText;
        }
        string start = from.ToString("MMM d", culture);
        if (checkOut is not { } to)
        {
            return start + " –";
        }
        string end = to.Month == from.Month && to.Year == from.Year
            ? to.ToString("%d", culture)
            : to.ToString("MMM d", culture);
        return $"{start} – {end}";
    }

    /// <summary>Formats "3 guests, 1 infant" or <paramref name="anyGuestsText"/>.</summary>
    public static string FormatGuestsSummary(
        int adults,
        int children,
        int infants,
        string anyGuestsText,
        string guestFormat,
        string guestsFormat,
        string infantFormat,
        string infantsFormat,
        CultureInfo culture)
    {
        int guests = adults + children;
        if (guests == 0 && infants == 0)
        {
            return anyGuestsText;
        }
        string text = Plural(guestFormat, guestsFormat, guests, culture);
        return infants > 0
            ? $"{text}, {Plural(infantFormat, infantsFormat, infants, culture)}"
            : text;
    }

    /// <summary>Formats the stay guidance line under the calendar ("Pick the first night" / "Pick the day you leave" / "4 nights").</summary>
    public static string FormatStayLine(
        DateOnly? checkIn,
        DateOnly? checkOut,
        string pickCheckInText,
        string pickCheckOutText,
        string nightFormat,
        string nightsFormat,
        CultureInfo culture)
    {
        if (checkIn is null)
        {
            return pickCheckInText;
        }
        if (checkOut is not { } to)
        {
            return pickCheckOutText;
        }
        int nights = Math.Max(0, to.DayNumber - checkIn.Value.DayNumber);
        return Plural(nightFormat, nightsFormat, nights, culture);
    }

    /// <summary>Arc enter ease curve (smooth decelerating cubic-out).</summary>
    public static double EaseEnter(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - u;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Resolves a culture name safely with en-US / invariant fallback.</summary>
    public static CultureInfo ResolveCulture(string? cultureName)
    {
        try
        {
            return global::AwA.Arc.ArcCulture.Get(string.IsNullOrWhiteSpace(cultureName) ? "en-US" : cultureName);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
