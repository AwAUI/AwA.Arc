using System;
using System.Diagnostics;
using System.Globalization;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// A cylindrical three-wheel date picker (Day · Month · Year) ported 1:1 from official <c>TKCode.Arc</c>'s
/// <c>DateReel</c>: drag or flick a wheel and it coasts with exponential momentum before settling onto a row
/// on a velocity-preserving <c>ArcSpring.Smooth</c> spring; mouse wheel, trackpad, tapping rows above or below
/// center, and arrow / PageUp / PageDown / Home / End keys turn it too. Day and Month wheels loop seamlessly;
/// the Year wheel stops at <see cref="MinDate"/> / <see cref="MaxDate"/> with iOS rubber-band resistance.
/// All three drum columns render directly on <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/>
/// with cylindrical <c>cos(angle)</c> foreshortening and zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class DateReel : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly DateReelColumnState _day;
    private readonly DateReelColumnState _month;
    private readonly DateReelColumnState _year;
    private readonly string[] _monthNames = new string[12];
    private readonly Stopwatch _fallbackClock = Stopwatch.StartNew();

    private CultureInfo _culture = global::AwA.Arc.ArcCulture.Get("en-US");
    private DateTime _currentDate;
    private bool _initialized;
    private bool _syncing;

    // Property change tracking (plain fields -> zero extra rebuilds)
    private DateTime? _lastSelectedDateProp;
    private DateTime _lastMinDate;
    private DateTime _lastMaxDate;
    private string? _lastCultureName;
    private bool _lastUsesFullMonthNames;
    private int _lastVisibleItemCount;
    private double _lastItemHeight;
    private double _lastEdgeFade;
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;
    private int _buildCount;

    // Animation loop on UIClock
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action? _tickDelegate;

    public DateReel()
    {
        _day = new DateReelColumnState(this, DateReelPart.Day);
        _month = new DateReelColumnState(this, DateReelPart.Month);
        _year = new DateReelColumnState(this, DateReelPart.Year);
        UpdateMonthNames("en-US", true);
        _currentDate = DateTime.Today;
    }

    /// <summary>Selected date (time of day is dropped; kept between <see cref="MinDate"/> and <see cref="MaxDate"/>). Defaults to today when omitted.</summary>
    public DateTime? SelectedDate { get; set; }

    /// <summary>Optional initial selected date when <see cref="SelectedDate"/> is omitted.</summary>
    public DateTime? DefaultSelectedDate { get; set; }

    /// <summary>Earliest selectable date (default 1900-01-01). Its year is the first row of the year wheel.</summary>
    public DateTime MinDate { get; set; } = new(1900, 1, 1);

    /// <summary>Latest selectable date (default 2100-12-31). Its year is the last row of the year wheel.</summary>
    public DateTime MaxDate { get; set; } = new(2100, 12, 31);

    /// <summary>Order of the wheels from left to right (MonthDayYear, DayMonthYear, or YearMonthDay).</summary>
    public DateReelOrder Order { get; set; } = DateReelOrder.MonthDayYear;

    /// <summary>Culture used to format month names and day digits (default <c>en-US</c>).</summary>
    public string CultureName { get; set; } = "en-US";

    /// <summary>Whether the month wheel shows full names (March) instead of abbreviated ones (Mar). Default true.</summary>
    public bool UsesFullMonthNames { get; set; } = true;

    /// <summary>Odd number of visible rows per wheel (3, 5, 7, or 9; default 5).</summary>
    public int VisibleItemCount { get; set; } = 5;

    /// <summary>Accessible name of the day wheel (default "Day").</summary>
    public string DayLabel { get; set; } = "Day";

    /// <summary>Accessible name of the month wheel (default "Month").</summary>
    public string MonthLabel { get; set; } = "Month";

    /// <summary>Accessible name of the year wheel (default "Year").</summary>
    public string YearLabel { get; set; } = "Year";

    /// <summary>Height of one row and the center selection band in logical pixels (default 36).</summary>
    public double ItemHeight { get; set; } = DateReelMath.DefaultItemHeight;

    /// <summary>Horizontal padding inside each column in logical pixels (default 10).</summary>
    public double ColumnPadding { get; set; } = DateReelMath.DefaultColumnPadding;

    /// <summary>Horizontal spacing between columns in logical pixels (default 4).</summary>
    public double ColumnSpacing { get; set; } = DateReelMath.DefaultColumnSpacing;

    /// <summary>Strength of cylindrical edge opacity falloff (0 = none, 1 = full; default 0.85).</summary>
    public double EdgeFade { get; set; } = DateReelMath.DefaultEdgeFade;

    /// <summary>Per-millisecond exponential flick decay (default 0.995).</summary>
    public double FlickDecay { get; set; } = DateReelMath.DefaultFlickDecay;

    /// <summary>Rows stepped by PageUp and PageDown (default 5).</summary>
    public int PageRows { get; set; } = DateReelMath.DefaultPageRows;

    /// <summary>Optional explicit width in logical pixels (e.g. 300 or 260).</summary>
    public float? Width { get; set; }

    /// <summary>Optional motion level override (defaults to <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when the selected date changes (<c>oldDate</c>, <c>newDate</c>).</summary>
    public Action<DateTime, DateTime>? OnSelectedDateChanged { get; set; }

    /// <summary>Optional callback invoked on mount with this component instance for imperative control or testing.</summary>
    public Action<DateReel>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Currently selected date, clamped to [<see cref="MinDate"/>, <see cref="MaxDate"/>].</summary>
    public DateTime CurrentDate => _initialized ? _currentDate : Clamp(SelectedDate ?? DefaultSelectedDate ?? DateTime.Today);

    /// <summary>True while any wheel is currently dragged or settling on a spring.</summary>
    public bool IsTurning => _day.IsTurning || _month.IsTurning || _year.IsTurning;

    /// <summary>Current fractional row position of the day wheel (0-based).</summary>
    public double DayPosition => _day.Position;

    /// <summary>Current fractional row position of the month wheel (0-based).</summary>
    public double MonthPosition => _month.Position;

    /// <summary>Current fractional row position of the year wheel (0-based from <see cref="MinDate"/>.Year).</summary>
    public double YearPosition => _year.Position;

    /// <summary>Current number of days on the day wheel (28, 29, 30, or 31).</summary>
    public int DayCount => _day.Count;

    /// <summary>Number of times <see cref="Build"/> has executed on this instance.</summary>
    internal int BuildCount => _buildCount;

    internal int EffectiveVisibleItemCount => DateReelMath.CoerceVisibleItemCount(VisibleItemCount);

    internal double EffectiveItemHeight => Math.Clamp(ItemHeight, 20.0, 96.0);

    internal double EffectiveColumnSpacing => Math.Max(0.0, ColumnSpacing);

    internal double EffectiveEdgeFade => Math.Clamp(EdgeFade, 0.0, 1.0);

    internal double EffectiveFlickDecay => Math.Clamp(FlickDecay, 0.5, 0.999);

    internal int EffectivePageRows => Math.Max(1, PageRows);

    internal float EffectiveBandCornerRadius
    {
        get
        {
            double factor = ArcThemeManager.Peek().CornerFactor ?? 1.0;
            return (float)Math.Round(DateReelMath.DefaultBandCornerRadius * factor, 2);
        }
    }

    internal bool CanAnimate
    {
        get
        {
            if (!IsMounted)
            {
                return false;
            }
            var level = MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
            return level == ArcMotionLevel.Full;
        }
    }

    internal TimeSpan CurrentClockTime => Root?.Clock?.Now ?? _fallbackClock.Elapsed;

    private int FirstYear => EffectiveMinDate.Year;

    private int LastYear => Math.Max(EffectiveMinDate.Year, EffectiveMaxDate.Year);

    private DateTime EffectiveMinDate => MinDate.Date;

    private DateTime EffectiveMaxDate
    {
        get
        {
            var min = EffectiveMinDate;
            var max = MaxDate.Date;
            return max < min ? min : max;
        }
    }

    /// <summary>Moves the selected date to <paramref name="date"/> (clamped to range) and turns the wheels to it.</summary>
    public void SetDate(DateTime date, bool animate = true)
    {
        var oldDate = _currentDate;
        var next = Clamp(date);
        _currentDate = next;
        Sync(animate: animate);
        if (next != oldDate)
        {
            OnSelectedDateChanged?.Invoke(oldDate, next);
        }
    }

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
        _day.SyncAria();
        _month.SyncAria();
        _year.SyncAria();
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        SyncFromProperties(tokens);

        float itemHeight = (float)EffectiveItemHeight;
        float totalHeight = EffectiveVisibleItemCount * itemHeight;
        float spacing = (float)EffectiveColumnSpacing;
        float bandRadius = EffectiveBandCornerRadius;

        var selectionBand = new Div
        {
            Class = "pointer-events-none absolute inset-x-0 bg-surface-muted",
            Style = FormattableString.Invariant(
                $"top:{(totalHeight - itemHeight) * 0.5f:0.##}px;height:{itemHeight:0.##}px;border-radius:{bandRadius:0.##}px;"),
        };
        selectionBand.Attributes["data-slot"] = "arc-date-reel-band";
        selectionBand.Attributes["aria-hidden"] = "true";

        var daySurface = _day.BuildSurface(totalHeight, _paintVersion);
        var monthSurface = _month.BuildSurface(totalHeight, _paintVersion);
        var yearSurface = _year.BuildSurface(totalHeight, _paintVersion);

        NodeList children = Order switch
        {
            DateReelOrder.DayMonthYear => [selectionBand, daySurface, monthSurface, yearSurface],
            DateReelOrder.YearMonthDay => [selectionBand, yearSurface, monthSurface, daySurface],
            _ => [selectionBand, monthSurface, daySurface, yearSurface],
        };

        string rootStyle = Width.HasValue
            ? FormattableString.Invariant($"width:{Width.Value:0.##}px;height:{totalHeight:0.##}px;gap:{spacing:0.##}px;")
            : FormattableString.Invariant($"height:{totalHeight:0.##}px;gap:{spacing:0.##}px;");

        var root = new Div
        {
            Role = Role.Group,
            AriaLabel = "Date reel picker",
            Style = rootStyle,
            Children = children,
        };

        string defaultWidthClass = Width.HasValue
            ? ""
            : UsesFullMonthNames ? "w-[300px]" : "w-[260px]";

        return ArcSpecialParts.Style(
            root,
            "arc-date-reel",
            ArcSpecialParts.Cn(
                "relative inline-flex flex-row items-stretch overflow-visible select-none text-foreground",
                defaultWidthClass),
            Class,
            Rest);
    }

    // --- Synchronization & Prop Tracking ----------------------------------------------------------

    private void SyncFromProperties(ArcDesignTokens tokens)
    {
        var min = EffectiveMinDate;
        var max = EffectiveMaxDate;
        string culture = string.IsNullOrWhiteSpace(CultureName) ? "en-US" : CultureName;
        int visible = EffectiveVisibleItemCount;
        double itemHeight = EffectiveItemHeight;
        double edgeFade = EffectiveEdgeFade;

        bool textDirty = false;
        bool visualDirty = false;

        if (!_initialized)
        {
            UpdateMonthNames(culture, UsesFullMonthNames);
            _currentDate = Clamp(SelectedDate ?? DefaultSelectedDate ?? DateTime.Today);
            _initialized = true;
            Sync(animate: false);
            visualDirty = true;
        }
        else
        {
            if (!string.Equals(_lastCultureName, culture, StringComparison.Ordinal) ||
                _lastUsesFullMonthNames != UsesFullMonthNames)
            {
                UpdateMonthNames(culture, UsesFullMonthNames);
                _month.ClearText();
                _day.ClearText();
                textDirty = true;
            }

            if (_lastMinDate != min || _lastMaxDate != max)
            {
                _currentDate = Clamp(_currentDate);
                _year.ClearText();
                Sync(animate: false);
                textDirty = true;
            }

            if (SelectedDate.HasValue && SelectedDate != _lastSelectedDateProp)
            {
                var next = Clamp(SelectedDate.Value);
                if (next != _currentDate)
                {
                    _currentDate = next;
                    Sync(animate: true);
                }
            }

            if (!ReferenceEquals(_lastTokens, tokens) ||
                _lastVisibleItemCount != visible ||
                Math.Abs(_lastItemHeight - itemHeight) > 0.01 ||
                Math.Abs(_lastEdgeFade - edgeFade) > 0.001)
            {
                visualDirty = true;
            }
        }

        if (textDirty || visualDirty)
        {
            _paintVersion++;
            InvalidateAllColumns();
        }

        _lastSelectedDateProp = SelectedDate;
        _lastMinDate = min;
        _lastMaxDate = max;
        _lastCultureName = culture;
        _lastUsesFullMonthNames = UsesFullMonthNames;
        _lastVisibleItemCount = visible;
        _lastItemHeight = itemHeight;
        _lastEdgeFade = edgeFade;
        _lastTokens = tokens;
    }

    private void UpdateMonthNames(string cultureName, bool fullNames)
    {
        try
        {
            _culture = global::AwA.Arc.ArcCulture.Get(string.IsNullOrWhiteSpace(cultureName) ? "en-US" : cultureName);
        }
        catch (CultureNotFoundException)
        {
            _culture = CultureInfo.InvariantCulture;
        }

        var format = _culture.DateTimeFormat;
        for (int i = 0; i < 12; i++)
        {
            _monthNames[i] = fullNames ? format.GetMonthName(i + 1) : format.GetAbbreviatedMonthName(i + 1);
        }
    }

    private DateTime Clamp(DateTime value)
    {
        var date = value.Date;
        var min = EffectiveMinDate;
        var max = EffectiveMaxDate;
        return date < min ? min : date > max ? max : date;
    }

    private void Sync(bool animate)
    {
        if (_syncing)
        {
            return;
        }
        _syncing = true;
        try
        {
            var date = _currentDate;
            _year.Configure(LastYear - FirstYear + 1, loops: false, date.Year - FirstYear);
            _month.Configure(12, loops: true, date.Month - 1);
            _day.Configure(DateTime.DaysInMonth(date.Year, date.Month), loops: true, date.Day - 1);

            _year.ShowIndex(date.Year - FirstYear, animate);
            _month.ShowIndex(date.Month - 1, animate);
            _day.ShowIndex(date.Day - 1, animate);

            _year.SyncAria();
            _month.SyncAria();
            _day.SyncAria();
            InvalidateAllColumns();
        }
        finally
        {
            _syncing = false;
        }
    }

    internal void OnColumnPicked(DateReelColumnState column, int index)
    {
        if (_syncing)
        {
            return;
        }

        var oldDate = _currentDate;
        int year = column.Part == DateReelPart.Year ? FirstYear + index : oldDate.Year;
        int month = column.Part == DateReelPart.Month ? index + 1 : oldDate.Month;
        int day = column.Part == DateReelPart.Day ? index + 1 : oldDate.Day;
        year = Math.Clamp(year, 1, 9999);
        month = Math.Clamp(month, 1, 12);
        day = Math.Clamp(day, 1, DateTime.DaysInMonth(year, month));

        var picked = Clamp(new DateTime(year, month, day));
        if (picked != oldDate)
        {
            _currentDate = picked;
            Sync(animate: true);
            OnSelectedDateChanged?.Invoke(oldDate, picked);
        }
        else
        {
            // Out-of-range pick clamped back to the same date: still spring the wheel back into range
            Sync(animate: true);
        }
    }

    internal void FocusNext(DateReelColumnState column, int direction)
    {
        DateReelColumnState[] ordered = Order switch
        {
            DateReelOrder.DayMonthYear => [_day, _month, _year],
            DateReelOrder.YearMonthDay => [_year, _month, _day],
            _ => [_month, _day, _year],
        };
        for (int i = 0; i < ordered.Length; i++)
        {
            if (!ReferenceEquals(ordered[i], column))
            {
                continue;
            }
            int next = i + direction;
            if (next >= 0 && next < ordered.Length)
            {
                ordered[next].FocusFromKeyboard();
            }
            return;
        }
    }

    internal string LabelOf(DateReelPart part) => part switch
    {
        DateReelPart.Day => DayLabel,
        DateReelPart.Month => MonthLabel,
        _ => YearLabel,
    };

    internal string TextOf(DateReelPart part, int index) => part switch
    {
        DateReelPart.Day => (index + 1).ToString(_culture),
        DateReelPart.Month => _monthNames[Math.Clamp(index, 0, 11)],
        _ => (FirstYear + index).ToString(CultureInfo.InvariantCulture),
    };

    /// <summary>Whether a row can be picked with the other wheels where they are now: false when it leads out of range.</summary>
    internal bool IsAllowed(DateReelPart part, int index)
    {
        var date = _currentDate;
        var min = EffectiveMinDate;
        var max = EffectiveMaxDate;
        switch (part)
        {
            case DateReelPart.Year:
                return true;
            case DateReelPart.Month:
            {
                int month = Math.Clamp(index + 1, 1, 12);
                var first = new DateTime(date.Year, month, 1);
                var last = first.AddMonths(1).AddDays(-1);
                return last >= min && first <= max;
            }
            default:
            {
                int dayNum = index + 1;
                if (dayNum < 1 || dayNum > DateTime.DaysInMonth(date.Year, date.Month))
                {
                    return false;
                }
                var day = new DateTime(date.Year, date.Month, dayNum);
                return day >= min && day <= max;
            }
        }
    }

    // --- Animation Clock Loop (Zero DOM Rebuilds) -------------------------------------------------

    internal void EnsureLoopRunning()
    {
        if (!IsTurning)
        {
            StopLoop();
            return;
        }
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _tickDelegate ??= OnAnimationTick;
        _loopTimer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnAnimationTick()
    {
        _loopTimer = null;
        if (!IsMounted)
        {
            return;
        }

        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 1e-6)
                {
                    dt = elapsed;
                }
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        bool active = false;
        active |= _day.StepSpring(dt);
        active |= _month.StepSpring(dt);
        active |= _year.StepSpring(dt);

        if (active && Root?.Clock is { } nextClock)
        {
            _tickDelegate ??= OnAnimationTick;
            _loopTimer = nextClock.Schedule(s_frameInterval, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void InvalidateAllColumns()
    {
        _day.InvalidatePaint();
        _month.InvalidatePaint();
        _year.InvalidatePaint();
    }
}
