using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A compact booking bar ported 1:1 from official <c>TKCode.Arc</c>'s <c>BookingPill</c>:
/// Where, When, and Who in one 64px pill with a round search button at the end.
/// Opening a segment widens it by <see cref="OpenGrow"/> (30%) on coupled <see cref="ArcSpring.Morph"/> springs,
/// glides a raised chip beneath it, fades adjacent dividers, springs the search button wide to reveal its label,
/// and opens a 340px floating picker below (filterable places, custom-rendered <see cref="DrawingSurface"/>
/// calendar with live stay preview band, or guest steppers with rolling odometer counters).
/// All spring, hover, glide, crossfade, and odometer animations run on <see cref="DrawingSurface"/> +
/// imperative <see cref="Element.SetStyleOverride"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class BookingPill : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private const double FastDuration = 0.16;
    private const double ReducedFadeDuration = 0.12;

    private static readonly BookingPlace[] s_defaultPlaces =
    [
        new("Lisbon", "Old town by the river"),
        new("Kyoto", "Temples and quiet lanes"),
        new("Reykjavik", "Hot springs and long light"),
        new("Oaxaca", "Markets in the valley"),
        new("Hobart", "Harbour and hills"),
        new("Tbilisi", "Balconies and baths"),
    ];

    // DOM refs for zero-rebuild imperative layout/animation updates
    private readonly Ref<Element> _shellRef = new();
    private readonly Ref<Element> _barSurfaceRef = new();
    private readonly Ref<Element>[] _segRefs = [new(), new(), new()];
    private readonly Ref<Element> _searchBtnRef = new();
    private readonly Ref<Element> _searchLabelRef = new();
    private readonly Ref<Element> _panelRef = new();
    private readonly Ref<Element> _swapBodyRef = new();
    private readonly Ref<Element> _placeSearchRef = new();
    private readonly Ref<Element> _monthSurfaceRef = new();
    private readonly Ref<Element>[] _guestPlusRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _guestCountSurfaceRefs = [new(), new(), new()];
    private readonly List<Ref<Element>> _placeOptionRefs = new();

    // Discrete UI revision trigger (only bumped on user commits / discrete state transitions — NEVER in animation frames)
    private readonly State<int> _revision = new(0);

    // Painters & rolling digit counters
    private readonly BookingPillBarPainter _barPainter = new();
    private readonly BookingPillMonthRenderer _monthRenderer = new();
    private readonly BookingPillRollingCounter[] _guestCounters =
    [
        new BookingPillRollingCounter(),
        new BookingPillRollingCounter(),
        new BookingPillRollingCounter(),
    ];

    // Live internal state (supports both controlled updates and interactive prefilled usage)
    private bool _initialized;
    private BookingPillPart _currentOpenPart = BookingPillPart.None;
    private BookingPillPart _lastOpenPartProp = BookingPillPart.None;
    private bool _hasLastOpenPartProp;
    private BookingPillPart _lastNonNonePart = BookingPillPart.Place;

    private string? _currentPlace;
    private string? _lastPlaceProp;
    private bool _hasLastPlaceProp;

    private string _placeQuery = "";

    private DateOnly? _currentCheckIn;
    private DateOnly? _lastCheckInProp;
    private bool _hasLastCheckInProp;

    private DateOnly? _currentCheckOut;
    private DateOnly? _lastCheckOutProp;
    private bool _hasLastCheckOutProp;

    private DateOnly _viewMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateOnly _cursorDay = DateOnly.FromDateTime(DateTime.Today);
    private DateOnly? _hoverDay;
    private bool _monthFocused;
    private bool _monthFocusVisible;

    private int _currentAdults;
    private int? _lastAdultsProp;
    private int _currentChildren;
    private int? _lastChildrenProp;
    private int _currentInfants;
    private int? _lastInfantsProp;

    private CultureInfo _culture = CultureInfo.GetCultureInfo("en-US");
    private string _lastCultureName = "en-US";
    private string? _announcement;

    // Input mode tracking (keyboard vs pointer for focus-visible & auto-focusing opened pickers)
    private bool _pointerInput;
    private bool _pendingFocusPicker;
    private BookingPillPart _pendingFocusReturnPart = BookingPillPart.None;
    private int _focusedSlot = -1; // 0..2 segments, 3 search
    private bool _slotFocusVisible;
    private int _hoveredSegment = -1;

    // Spring & tween state (pure fields — stepped on UIClock, NEVER trigger Component.Build!)
    private readonly double[] _open = new double[3];
    private readonly double[] _openVel = new double[3];
    private readonly double[] _hoverAlpha = new double[3];

    private double _shellOpenT;
    private double _searchWidth = BookingPillMetrics.SearchSize;
    private double _searchWidthVel;
    private double _searchExpandedWidth = BookingPillMetrics.SearchSize;

    // Popup enter, horizontal anchor glide, and blur-crossfade swap state
    private double _measuredPillWidth;
    private double _panelLeft;
    private double _panelLeftVel;
    private double _panelLeftTarget;
    private bool _panelLeftInitialized;

    private double _popupEnterY;
    private double _popupEnterYVel;
    private double _popupEnterScale = 1.0;
    private double _popupEnterScaleVel;
    private double _popupEnterOpacity = 1.0;
    private double _popupEnterElapsed;
    private bool _popupEnterActive;

    private double _swapProgress = 1.0;
    private double _swapElapsed;
    private bool _swapActive;

    // Animation loop state
    private IDisposable? _animTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action? _tickDelegate;
    private Action<DrawingSurfacePaintContext>? _barPaintDelegate;
    private Action<DrawingSurfacePaintContext>? _monthPaintDelegate;
    private readonly Action<DrawingSurfacePaintContext>?[] _guestCountPaintDelegates = new Action<DrawingSurfacePaintContext>?[3];
    private int _buildCount;

    // --- Public Properties (100% backwards-compatible + full official TKCode.Arc API) -------------

    /// <summary>Destinations offered in the Where picker; defaults to six official cities.</summary>
    public IReadOnlyList<BookingPlace>? Places { get; set; }

    /// <summary>Optional controlled or initial open segment.</summary>
    public BookingPillPart? OpenPart { get; set; }

    /// <summary>Optional controlled or initial destination name.</summary>
    public string? Place { get; set; }

    /// <summary>Optional controlled or initial check-in date.</summary>
    public DateOnly? CheckIn { get; set; }

    /// <summary>Optional controlled or initial check-out date.</summary>
    public DateOnly? CheckOut { get; set; }

    /// <summary>Optional controlled or initial adults count (default 0).</summary>
    public int? Adults { get; set; }

    /// <summary>Optional controlled or initial children count (default 0).</summary>
    public int? Children { get; set; }

    /// <summary>Optional controlled or initial infants count (default 0).</summary>
    public int? Infants { get; set; }

    /// <summary>Maximum combined adults and children (default 16).</summary>
    public int MaxGuests { get; set; } = 16;

    /// <summary>Maximum infants (default 5; infants do not count toward <see cref="MaxGuests"/>).</summary>
    public int MaxInfants { get; set; } = 5;

    /// <summary>Earliest selectable date; defaults to today unless <see cref="AllowPastDates"/> is true.</summary>
    public DateOnly? MinDate { get; set; }

    /// <summary>When true and <see cref="MinDate"/> is null, allows picking dates before today (default false).</summary>
    public bool AllowPastDates { get; set; }

    /// <summary>Culture name for month names, weekday initials, and date summaries (default <c>en-US</c>).</summary>
    public string CultureName { get; set; } = "en-US";

    /// <summary>Label for the place segment (default "Where").</summary>
    public string PlaceLabel { get; set; } = "Where";

    /// <summary>Label for the dates segment (default "When").</summary>
    public string DatesLabel { get; set; } = "When";

    /// <summary>Label for the guests segment (default "Who").</summary>
    public string GuestsLabel { get; set; } = "Who";

    /// <summary>Value of the place segment when no place is picked (default "Anywhere").</summary>
    public string AnyPlaceText { get; set; } = "Anywhere";

    /// <summary>Value of the dates segment when no dates are picked (default "Add dates").</summary>
    public string AnyDatesText { get; set; } = "Add dates";

    /// <summary>Value of the guests segment when there are no guests (default "Add guests").</summary>
    public string AnyGuestsText { get; set; } = "Add guests";

    /// <summary>Placeholder of the search box in the place picker (default "Search places").</summary>
    public string PlaceSearchPlaceholder { get; set; } = "Search places";

    /// <summary>Shown when no place matches the search query (default "No places match").</summary>
    public string NoPlacesText { get; set; } = "No places match";

    /// <summary>Label for the expanded search action button (default "Search").</summary>
    public string SearchText { get; set; } = "Search";

    /// <summary>Singular guest format (default "{0} guest").</summary>
    public string GuestFormat { get; set; } = "{0} guest";

    /// <summary>Plural guest format (default "{0} guests").</summary>
    public string GuestsFormat { get; set; } = "{0} guests";

    /// <summary>Singular infant format (default "{0} infant").</summary>
    public string InfantFormat { get; set; } = "{0} infant";

    /// <summary>Plural infant format (default "{0} infants").</summary>
    public string InfantsFormat { get; set; } = "{0} infants";

    /// <summary>Singular night format (default "{0} night").</summary>
    public string NightFormat { get; set; } = "{0} night";

    /// <summary>Plural night format (default "{0} nights").</summary>
    public string NightsFormat { get; set; } = "{0} nights";

    /// <summary>Stay guidance line while picking check-in (default "Pick the first night").</summary>
    public string PickCheckInText { get; set; } = "Pick the first night";

    /// <summary>Stay guidance line while picking check-out (default "Pick the day you leave").</summary>
    public string PickCheckOutText { get; set; } = "Pick the day you leave";

    /// <summary>Accessible suffix for check-in day (default "check-in").</summary>
    public string CheckInText { get; set; } = "check-in";

    /// <summary>Accessible suffix for check-out day (default "check-out").</summary>
    public string CheckOutText { get; set; } = "check-out";

    /// <summary>Text of the clear dates button (default "Clear").</summary>
    public string ClearDatesText { get; set; } = "Clear";

    /// <summary>Accessible name of the previous month button (default "Previous month").</summary>
    public string PreviousMonthText { get; set; } = "Previous month";

    /// <summary>Accessible name of the next month button (default "Next month").</summary>
    public string NextMonthText { get; set; } = "Next month";

    /// <summary>Title of the adults stepper row (default "Adults").</summary>
    public string AdultsText { get; set; } = "Adults";

    /// <summary>Title of the children stepper row (default "Children").</summary>
    public string ChildrenText { get; set; } = "Children";

    /// <summary>Title of the infants stepper row (default "Infants").</summary>
    public string InfantsText { get; set; } = "Infants";

    /// <summary>Subtitle of the adults stepper row (default "Ages 13 or above").</summary>
    public string AdultsDetail { get; set; } = "Ages 13 or above";

    /// <summary>Subtitle of the children stepper row (default "Ages 2 to 12").</summary>
    public string ChildrenDetail { get; set; } = "Ages 2 to 12";

    /// <summary>Subtitle of the infants stepper row (default "Under 2").</summary>
    public string InfantsDetail { get; set; } = "Under 2";

    /// <summary>Accessible prefix for minus buttons (default "Decrease").</summary>
    public string DecreaseText { get; set; } = "Decrease";

    /// <summary>Accessible prefix for plus buttons (default "Increase").</summary>
    public string IncreaseText { get; set; } = "Increase";

    /// <summary>How much wider the open segment grows as a share of an even split (default 0.3).</summary>
    public double OpenGrow { get; set; } = BookingPillMetrics.DefaultOpenGrow;

    /// <summary>Height of one day row in the calendar grid in logical pixels (default 40).</summary>
    public double DayCellSize { get; set; } = BookingPillMetrics.DefaultDayCellSize;

    /// <summary>Width of the floating picker panel in logical pixels (default 340).</summary>
    public double PanelWidth { get; set; } = BookingPillMetrics.DefaultPanelWidth;

    /// <summary>Optional motion level override (defaults to <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when the user triggers Search.</summary>
    public Action<BookingPillQuery>? OnSearchRequested { get; set; }

    /// <summary>Invoked when the active segment opens or closes.</summary>
    public Action<BookingPillPart>? OnOpenPartChanged { get; set; }

    /// <summary>Invoked when the selected place changes.</summary>
    public Action<string?>? OnPlaceChanged { get; set; }

    /// <summary>Invoked when check-in or check-out dates change.</summary>
    public Action<DateOnly?, DateOnly?>? OnDatesChanged { get; set; }

    /// <summary>Invoked when guest counts change (<c>adults</c>, <c>children</c>, <c>infants</c>).</summary>
    public Action<int, int, int>? OnGuestsChanged { get; set; }

    /// <summary>Optional callback invoked on mount with this component instance for imperative control or testing.</summary>
    public Action<BookingPill>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Live Read-Only State & Imperative API ----------------------------------------------------

    /// <summary>Currently open segment picker.</summary>
    public BookingPillPart CurrentOpenPart => _currentOpenPart;

    /// <summary>Currently selected place, or null for anywhere.</summary>
    public string? CurrentPlace => _currentPlace;

    /// <summary>Current check-in date, or null.</summary>
    public DateOnly? CurrentCheckIn => _currentCheckIn;

    /// <summary>Current check-out date, or null.</summary>
    public DateOnly? CurrentCheckOut => _currentCheckOut;

    /// <summary>Current adults count.</summary>
    public int CurrentAdults => _currentAdults;

    /// <summary>Current children count.</summary>
    public int CurrentChildren => _currentChildren;

    /// <summary>Current infants count.</summary>
    public int CurrentInfants => _currentInfants;

    /// <summary>Formatted place summary currently shown in the Where segment.</summary>
    public string PlaceSummary => BookingPillMath.FormatPlaceSummary(_currentPlace, AnyPlaceText);

    /// <summary>Formatted dates summary currently shown in the When segment.</summary>
    public string DatesSummary => BookingPillMath.FormatDatesSummary(_currentCheckIn, _currentCheckOut, AnyDatesText, _culture);

    /// <summary>Formatted guests summary currently shown in the Who segment.</summary>
    public string GuestsSummary => BookingPillMath.FormatGuestsSummary(
        _currentAdults, _currentChildren, _currentInfants,
        AnyGuestsText, GuestFormat, GuestsFormat, InfantFormat, InfantsFormat, _culture);

    /// <summary>Guidance or night-count line shown beneath the calendar.</summary>
    public string StayLine => BookingPillMath.FormatStayLine(
        _currentCheckIn, _currentCheckOut, PickCheckInText, PickCheckOutText, NightFormat, NightsFormat, _culture);

    /// <summary>Latest screen-reader live announcement string.</summary>
    public string? Announcement => _announcement;

    /// <summary>Currently displayed month in the date picker (1st of month).</summary>
    public DateOnly DisplayedMonth => _viewMonth;

    /// <summary>Current keyboard cursor day in the date picker.</summary>
    public DateOnly CursorDay => _cursorDay;

    // Diagnostics / fidelity testing accessors
    internal int BuildCount => _buildCount;
    internal double Openness(int index) => index is >= 0 and <= 2 ? _open[index] : 0.0;
    internal double CurrentSearchWidth => _searchWidth;
    internal double CurrentPanelLeft => _panelLeft;
    internal double GuestWheelPosition(int kind) => kind is >= 0 and <= 2 ? _guestCounters[kind].OnesWheelPosition : 0.0;
    internal bool IsAnimating => _animTimer is not null;

    /// <summary>Opens a segment's picker (or closes it with <see cref="BookingPillPart.None"/>).</summary>
    public void Open(BookingPillPart part) => SetOpenPart(part, animate: true);

    /// <summary>Closes the open picker.</summary>
    public void Close() => SetOpenPart(BookingPillPart.None, animate: true);

    /// <summary>Closes the picker and raises <see cref="OnSearchRequested"/> with all current values.</summary>
    public void Search()
    {
        var query = new BookingPillQuery(
            _currentPlace,
            _currentCheckIn,
            _currentCheckOut,
            _currentAdults,
            _currentChildren,
            _currentInfants);
        SetOpenPart(BookingPillPart.None, animate: true);
        OnSearchRequested?.Invoke(query);
    }

    /// <summary>Selects a destination and advances to the Dates picker.</summary>
    public void PickPlace(string name)
    {
        _currentPlace = name;
        OnPlaceChanged?.Invoke(name);
        Announce(name);
        _pendingFocusPicker = !_pointerInput;
        SetOpenPart(BookingPillPart.Dates, animate: true);
    }

    /// <summary>Selects a check-in or check-out day; completing a range advances to the Guests picker.</summary>
    public void PickDay(DateOnly day)
    {
        var minDate = EffectiveMinDate();
        var result = BookingPillMath.PickDay(day, _currentCheckIn, _currentCheckOut, minDate);
        if (!result.Accepted)
        {
            return;
        }
        _currentCheckIn = result.CheckIn;
        _currentCheckOut = result.CheckOut;
        _cursorDay = day;
        OnDatesChanged?.Invoke(_currentCheckIn, _currentCheckOut);

        if (result.AdvanceToGuests)
        {
            Announce($"{day.ToString("D", _culture)}, {CheckOutText}. {StayLine}");
            _pendingFocusPicker = !_pointerInput;
            SetOpenPart(BookingPillPart.Guests, animate: true);
        }
        else
        {
            Announce($"{day.ToString("D", _culture)}, {CheckInText}. {PickCheckOutText}");
            InvalidateMonth();
            BumpRevision();
        }
    }

    /// <summary>Clears both check-in and check-out dates.</summary>
    public void ClearDates()
    {
        if (!_currentCheckIn.HasValue && !_currentCheckOut.HasValue)
        {
            return;
        }
        _currentCheckIn = null;
        _currentCheckOut = null;
        OnDatesChanged?.Invoke(null, null);
        InvalidateMonth();
        BumpRevision();
    }

    /// <summary>Increments or decrements a guest category (0 = Adults, 1 = Children, 2 = Infants).</summary>
    public void ChangeGuests(int kind, int delta)
    {
        if (kind is < 0 or > 2)
        {
            return;
        }
        var (nextAdults, nextChildren, nextInfants, changed) = BookingPillMath.ApplyGuestChange(
            _currentAdults, _currentChildren, _currentInfants,
            MaxGuests, MaxInfants, kind, delta);
        if (!changed)
        {
            return;
        }

        bool animateRoll = EffectiveMotionLevel() == ArcMotionLevel.Full;
        _currentAdults = nextAdults;
        _currentChildren = nextChildren;
        _currentInfants = nextInfants;

        bool needLoop = false;
        needLoop |= _guestCounters[0].SetValue(_currentAdults, animateRoll);
        needLoop |= _guestCounters[1].SetValue(_currentChildren, animateRoll);
        needLoop |= _guestCounters[2].SetValue(_currentInfants, animateRoll);

        Announce($"{GuestTitle(kind)} {GuestCount(kind).ToString(_culture)}");
        OnGuestsChanged?.Invoke(_currentAdults, _currentChildren, _currentInfants);

        if (needLoop)
        {
            EnsureAnim();
        }
        InvalidateGuestCounters();
        BumpRevision();
    }

    // --- Lifecycle --------------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopAnim();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _revision.Value;

        var tokens = ArcThemeManager.Tokens;
        SyncFromProperties();

        var motion = EffectiveMotionLevel();
        var openPart = _currentOpenPart;
        bool isOpen = openPart != BookingPillPart.None;
        int openIdx = isOpen ? (int)openPart - 1 : -1;

        _tickDelegate ??= OnAnimationTick;
        _barPaintDelegate ??= PaintBarSurface;
        _monthPaintDelegate ??= PaintMonthSurface;
        for (int k = 0; k < 3; k++)
        {
            int capturedKind = k;
            _guestCountPaintDelegates[k] ??= ctx => PaintGuestCounterSurface(capturedKind, ctx);
        }

        // Sync layout measurement, focus restoration, and motion-level snap on commit
        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            MeasureAndSyncBarStyles();

            if (motion != ArcMotionLevel.Full)
            {
                SnapNonFullMotion(motion);
            }

            if (_pendingFocusPicker && _currentOpenPart != BookingPillPart.None)
            {
                _pendingFocusPicker = false;
                FocusPickerFirstControl(_currentOpenPart);
            }
            else if (_pendingFocusReturnPart != BookingPillPart.None && _currentOpenPart == BookingPillPart.None)
            {
                var target = _pendingFocusReturnPart;
                _pendingFocusReturnPart = BookingPillPart.None;
                int segIdx = (int)target - 1;
                if (segIdx is >= 0 and <= 2)
                {
                    _focusedSlot = segIdx;
                    _slotFocusVisible = !_pointerInput;
                    _segRefs[segIdx].Current?.Focus();
                    InvalidateBar();
                }
            }

            if (HasActiveAnimations())
            {
                EnsureAnim();
            }
            else
            {
                InvalidateBar();
                InvalidateGuestCounters();
                InvalidateMonth();
            }

            return null;
        }, openPart, tokens.IsDark, motion, _currentPlace, _currentCheckIn, _currentCheckOut, _currentAdults, _currentChildren, _currentInfants, _viewMonth, SearchText, CultureName, OpenGrow, PanelWidth, DayCellSize);

        // Build pill bar
        var barSurface = new DrawingSurface(_barPaintDelegate)
        {
            Key = "bp-bar-canvas",
            Ref = _barSurfaceRef,
            ClipToBounds = false,
            AlwaysRepaint = false,
            Class = "pointer-events-none absolute block",
            Style = "left: 0px; top: 0px; right: 0px; bottom: 0px;",
        };
        barSurface.Attributes["data-slot"] = "arc-booking-pill-bar-canvas";

        var seg0 = BuildSegmentButton(
            0, BookingPillPart.Place, PlaceLabel, PlaceSummary,
            isEmpty: string.IsNullOrWhiteSpace(_currentPlace),
            isOpen: openPart == BookingPillPart.Place,
            slot: "arc-booking-pill-place");

        var seg1 = BuildSegmentButton(
            1, BookingPillPart.Dates, DatesLabel, DatesSummary,
            isEmpty: !_currentCheckIn.HasValue,
            isOpen: openPart == BookingPillPart.Dates,
            slot: "arc-booking-pill-dates");

        var seg2 = BuildSegmentButton(
            2, BookingPillPart.Guests, GuestsLabel, GuestsSummary,
            isEmpty: _currentAdults + _currentChildren + _currentInfants == 0,
            isOpen: openPart == BookingPillPart.Guests,
            slot: "arc-booking-pill-guests");

        var searchBtn = BuildSearchButton();

        double innerPad = BookingPillMetrics.PillPadding + 1.0; // 6px PillPadding + 1px border
        var row = new Div
        {
            Class = "relative z-10 flex h-full w-full items-center",
            Style = FormattableString.Invariant($"padding: {innerPad:0.##}px;"),
            Children = [seg0, seg1, seg2, searchBtn],
        };
        row.Attributes["data-slot"] = "arc-booking-pill-row";

        var shell = new Div
        {
            Key = "bp-shell",
            Ref = _shellRef,
            Class = "relative z-50 w-full select-none",
            Style = FormattableString.Invariant($"height: {BookingPillMetrics.PillHeight:0.##}px;"),
            OnPointerDown = _ => _pointerInput = true,
            OnKeyDown = OnPillKeyDown,
            Children = [barSurface, row],
        };
        shell.Attributes["data-slot"] = "arc-booking-pill-shell";
        shell.Attributes["data-open"] = isOpen ? "true" : "false";

        var rootChildren = new NodeList(3) { shell };

        if (isOpen)
        {
            // Light-dismiss catch layer behind pill (z-50) and floating picker (z-50)
            var dismiss = new Div
            {
                Key = "bp-dismiss",
                Class = "fixed inset-0 z-40",
                Style = "background: transparent;",
                OnPointerDown = _ =>
                {
                    _pointerInput = true;
                    Close();
                },
            };
            dismiss.Attributes["aria-hidden"] = "true";
            dismiss.Attributes["data-slot"] = "arc-booking-pill-dismiss";
            rootChildren.Add(dismiss);
            rootChildren.Add(BuildFloatingPanel(openPart));
        }

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = "Trip booking search",
            OnKeyDown = OnRootKeyDown,
            Children = rootChildren,
        };
        root.Attributes["data-open"] = isOpen ? "true" : "false";
        root.Attributes["data-open-part"] = openPart.ToString().ToLowerInvariant();
        if (!string.IsNullOrEmpty(_announcement))
        {
            root.Attributes["data-announcement"] = _announcement;
        }

        return ArcSpecialParts.Style(
            root,
            "arc-booking-pill",
            "relative flex w-full max-w-[720px] flex-col text-foreground",
            Class,
            Rest);
    }

    private UIButton BuildSegmentButton(
        int index,
        BookingPillPart part,
        string label,
        string value,
        bool isEmpty,
        bool isOpen,
        string slot)
    {
        double weight = 1.0 + OpenGrow * _open[index];
        var btn = new UIButton
        {
            Ref = _segRefs[index],
            AriaLabel = $"{label}, {value}",
            Class = "relative flex h-full min-w-0 flex-col items-start justify-center rounded-pill bg-transparent text-left cursor-pointer outline-none select-none",
            Style = FormattableString.Invariant(
                $"flex-grow: {weight:0.####}; flex-shrink: 1; flex-basis: 0px; padding: {BookingPillMetrics.SegmentPaddingVertical:0.##}px {BookingPillMetrics.SegmentPaddingRight:0.##}px {BookingPillMetrics.SegmentPaddingVertical:0.##}px {BookingPillMetrics.SegmentPaddingLeft:0.##}px; gap: 1px;"),
            OnPointerEnter = _ => OnSegmentPointerEnter(index),
            OnPointerLeave = _ => OnSegmentPointerLeave(index),
            OnFocus = _ => OnSlotFocus(index),
            OnBlur = _ => OnSlotBlur(index),
            OnClick = _ => OnSegmentClick(part),
            OnKeyDown = e => OnSegmentKeyDown(index, e),
            Children =
            [
                new UIText(label)
                {
                    Class = "max-w-full truncate text-xs font-semibold text-foreground pointer-events-none",
                    Style = "line-height: 16px;",
                },
                new UIText(value)
                {
                    Class = ArcSpecialParts.Cn(
                        "max-w-full truncate text-sm pointer-events-none",
                        isEmpty ? "text-muted" : "text-foreground"),
                    Style = "line-height: 18px;",
                },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["data-open"] = isOpen ? "true" : "false";
        btn.Attributes["data-empty"] = isEmpty ? "true" : "false";
        btn.Attributes["aria-expanded"] = isOpen ? "true" : "false";
        return btn;
    }

    private UIButton BuildSearchButton()
    {
        double collapsed = BookingPillMetrics.SearchSize;
        double expanded = _searchExpandedWidth;
        double span = Math.Max(1.0, expanded - collapsed);
        double expandT = Math.Clamp((_searchWidth - collapsed) / span, 0.0, 1.0);
        double maxTextW = Math.Max(0.0, expanded - collapsed);

        var labelSpan = new Span(SearchText)
        {
            Ref = _searchLabelRef,
            Class = "overflow-hidden whitespace-nowrap text-sm font-semibold text-accent-foreground pointer-events-none",
            Style = FormattableString.Invariant(
                $"display: inline-block; margin-left: {(expandT * 8.0):0.##}px; max-width: {(expandT * maxTextW):0.##}px; opacity: {expandT:0.###};"),
        };

        double renderedSearchW = Math.Max(BookingPillMetrics.SearchSize, _searchWidth);
        var btn = new UIButton
        {
            Ref = _searchBtnRef,
            AriaLabel = SearchText,
            Class = "inline-flex shrink-0 items-center justify-center overflow-hidden rounded-pill bg-accent text-accent-foreground hover:bg-accent-strong cursor-pointer outline-none select-none transition-colors",
            Style = FormattableString.Invariant($"height: {BookingPillMetrics.SearchSize:0.##}px; width: {renderedSearchW:0.##}px;"),
            OnFocus = _ => OnSlotFocus(3),
            OnBlur = _ => OnSlotBlur(3),
            OnClick = _ => Search(),
            OnKeyDown = e => OnSegmentKeyDown(3, e),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Search, "size-[18px] shrink-0 pointer-events-none"),
                labelSpan,
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-booking-pill-search";
        btn.Attributes["data-expanded"] = _currentOpenPart != BookingPillPart.None ? "true" : "false";
        return btn;
    }

    private Node BuildFloatingPanel(BookingPillPart openPart)
    {
        Node pickerBody = openPart switch
        {
            BookingPillPart.Place => BuildPlacePicker(),
            BookingPillPart.Dates => BuildDatesPicker(),
            _ => BuildGuestsPicker(),
        };

        double swapEased = BookingPillMath.EaseEnter(_swapProgress);
        double swapRise = _swapActive ? (1.0 - swapEased) * BookingPillMath.SwapRisePx : 0.0;
        double swapOp = _swapActive ? swapEased : 1.0;

        var swapWrap = new Div
        {
            Ref = _swapBodyRef,
            Class = "w-full",
            Style = _swapActive
                ? FormattableString.Invariant($"opacity: {swapOp:0.###}; transform: translateY({swapRise:0.##}px);")
                : null,
            Children = [pickerBody],
        };
        swapWrap.Attributes["data-slot"] = "arc-booking-pill-swap";

        double top = BookingPillMetrics.PillHeight + BookingPillMetrics.PopupGap;
        double panelW = PanelWidth;
        double originX = BookingPillMath.ComputePopupOriginX(openPart) * 100.0;

        string posStyle;
        if (_panelLeftInitialized && _measuredPillWidth > 1.0)
        {
            posStyle = FormattableString.Invariant($"left: {_panelLeft:0.##}px;");
        }
        else
        {
            posStyle = openPart switch
            {
                BookingPillPart.Place => "left: 0px;",
                BookingPillPart.Guests => "right: 0px;",
                _ => FormattableString.Invariant($"left: 50%; margin-left: {(-panelW * 0.5):0.##}px;"),
            };
        }

        string enterStyle = _popupEnterActive
            ? FormattableString.Invariant(
                $"opacity: {_popupEnterOpacity:0.###}; transform: translateY({_popupEnterY:0.##}px) scale({_popupEnterScale:0.####}); transform-origin: {originX:0.#}% 0%;")
            : FormattableString.Invariant($"transform-origin: {originX:0.#}% 0%;");

        var panel = new Div
        {
            Key = "bp-panel",
            Ref = _panelRef,
            Class = "absolute z-50 rounded-panel border border-border-subtle bg-surface-raised shadow-floating text-foreground",
            Style = FormattableString.Invariant(
                $"top: {top:0.##}px; width: {panelW:0.##}px; padding: {BookingPillMetrics.PanelPadding:0.##}px; {posStyle} {enterStyle}"),
            OnPointerDown = _ => _pointerInput = true,
            OnKeyDown = OnRootKeyDown,
            Children = [swapWrap],
        };
        panel.Attributes["data-slot"] = "arc-booking-pill-panel";
        panel.Attributes["data-part"] = openPart.ToString().ToLowerInvariant();
        return panel;
    }

    // --- Place Picker -----------------------------------------------------------------------------

    private Node BuildPlacePicker()
    {
        var places = ResolvePlaces();
        string query = _placeQuery.Trim();

        var searchInput = new UIInput
        {
            Ref = _placeSearchRef,
            Value = _placeQuery,
            Placeholder = PlaceSearchPlaceholder,
            AriaLabel = PlaceLabel,
            Class = "w-full h-10 rounded-control border border-border bg-surface px-3 text-sm text-foreground outline-none focus:border-accent focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnInput = e =>
            {
                _placeQuery = e.Value ?? "";
                BumpRevision();
            },
            OnKeyDown = OnPlaceSearchKeyDown,
        };
        searchInput.Attributes["data-slot"] = "arc-booking-pill-place-search";

        var visiblePlaces = new List<BookingPlace>(places.Count);
        for (int i = 0; i < places.Count; i++)
        {
            var p = places[i];
            if (query.Length > 0 &&
                !p.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
                !(p.Detail?.Contains(query, StringComparison.CurrentCultureIgnoreCase) ?? false))
            {
                continue;
            }
            visiblePlaces.Add(p);
        }

        EnsurePlaceOptionRefs(visiblePlaces.Count);

        var listChildren = new NodeList(visiblePlaces.Count + 1);
        for (int i = 0; i < visiblePlaces.Count; i++)
        {
            var place = visiblePlaces[i];
            int idx = i;
            string capturedName = place.Name;
            bool isCurrent = string.Equals(_currentPlace, place.Name, StringComparison.Ordinal);

            var rowChildren = new NodeList(2)
            {
                new UIText(place.Name)
                {
                    Class = "max-w-full truncate text-sm font-medium text-foreground pointer-events-none",
                    Style = "line-height: 19px;",
                },
            };
            if (!string.IsNullOrEmpty(place.Detail))
            {
                rowChildren.Add(new UIText(place.Detail)
                {
                    Class = "max-w-full truncate text-xs text-muted pointer-events-none",
                    Style = "line-height: 16px;",
                });
            }

            var opt = new UIButton
            {
                Key = place.Name,
                Ref = _placeOptionRefs[idx],
                AriaLabel = string.IsNullOrEmpty(place.Detail) ? place.Name : $"{place.Name}, {place.Detail}",
                Class = ArcSpecialParts.Cn(
                    "flex w-full flex-col items-start rounded-[12px] px-3 py-2 text-left transition-colors cursor-pointer outline-none focus-visible:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isCurrent ? "bg-surface-muted" : "bg-transparent hover:bg-surface-muted"),
                Style = "gap: 1px;",
                OnClick = _ => PickPlace(capturedName),
                OnKeyDown = e => OnPlaceOptionKeyDown(idx, visiblePlaces.Count, e),
                Children = rowChildren,
            };
            opt.Attributes["type"] = "button";
            opt.Attributes["data-slot"] = "arc-booking-pill-place-option";
            opt.Attributes["data-place"] = place.Name;
            opt.Attributes["data-current"] = isCurrent ? "true" : "false";
            listChildren.Add(opt);
        }

        if (visiblePlaces.Count == 0)
        {
            var noMatch = new UIText(NoPlacesText)
            {
                Class = "text-sm text-muted",
                Style = "margin: 8px 12px;",
            };
            noMatch.Attributes["data-slot"] = "arc-booking-pill-no-places";
            listChildren.Add(noMatch);
        }

        var list = new Div
        {
            Class = "flex flex-col",
            Style = "gap: 2px;",
            Children = listChildren,
        };

        return new Div
        {
            Class = "flex flex-col",
            Style = "gap: 8px;",
            Children = [searchInput, list],
        };
    }

    // --- Dates Picker (Custom DrawingSurface Calendar) --------------------------------------------

    private Node BuildDatesPicker()
    {
        var prevBtn = new UIButton
        {
            AriaLabel = PreviousMonthText,
            Class = "inline-flex h-9 min-w-[36px] items-center justify-center rounded-control bg-transparent text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ShowMonth(_viewMonth.AddMonths(-1)),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-4 pointer-events-none")],
        };
        prevBtn.Attributes["type"] = "button";
        prevBtn.Attributes["data-slot"] = "arc-booking-pill-month-prev";

        var nextBtn = new UIButton
        {
            AriaLabel = NextMonthText,
            Class = "inline-flex h-9 min-w-[36px] items-center justify-center rounded-control bg-transparent text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ShowMonth(_viewMonth.AddMonths(1)),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-4 pointer-events-none")],
        };
        nextBtn.Attributes["type"] = "button";
        nextBtn.Attributes["data-slot"] = "arc-booking-pill-month-next";

        string monthTitle = _viewMonth.ToString("MMMM yyyy", _culture);
        var titleText = new UIText(monthTitle)
        {
            Class = "flex-1 text-center text-sm font-semibold text-foreground select-none",
        };
        titleText.Attributes["data-slot"] = "arc-booking-pill-month-title";

        var header = new Div
        {
            Class = "flex items-center justify-between",
            Children = [prevBtn, titleText, nextBtn],
        };

        float monthW = (float)Math.Max(140.0, PanelWidth - BookingPillMetrics.PanelPadding * 2.0);
        float monthH = (float)BookingPillMath.MonthTotalHeight(DayCellSize);

        var monthSurface = new DrawingSurface(_monthPaintDelegate!)
        {
            Ref = _monthSurfaceRef,
            Width = monthW,
            Height = monthH,
            ClipToBounds = false,
            TabIndex = 0,
            Role = Role.Grid,
            AriaLabel = monthTitle,
            Class = "block w-full select-none outline-none cursor-pointer",
            Style = FormattableString.Invariant($"width: 100%; height: {monthH:0.##}px;"),
            OnPointerMove = OnMonthPointerMove,
            OnPointerLeave = OnMonthPointerLeave,
            OnPointerDown = OnMonthPointerDown,
            OnKeyDown = OnMonthKeyDown,
            OnFocus = _ =>
            {
                _monthFocused = true;
                _monthFocusVisible = !_pointerInput;
                InvalidateMonth();
            },
            OnBlur = _ =>
            {
                _monthFocused = false;
                _monthFocusVisible = false;
                InvalidateMonth();
            },
        };
        monthSurface.Attributes["data-slot"] = "arc-booking-pill-month";
        monthSurface.Attributes["data-month"] = _viewMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        bool canClear = _currentCheckIn.HasValue;
        var clearBtn = new UIButton
        {
            Disabled = !canClear,
            Class = "inline-flex h-8 items-center justify-center rounded-control px-2.5 text-sm font-medium text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-40 disabled:pointer-events-none transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ClearDates(),
            Children = [new UIText(ClearDatesText)],
        };
        clearBtn.Attributes["type"] = "button";
        clearBtn.Attributes["data-slot"] = "arc-booking-pill-dates-clear";

        var stayText = new UIText(StayLine)
        {
            Class = "text-sm text-secondary",
        };
        stayText.Attributes["data-slot"] = "arc-booking-pill-stay-line";

        var footer = new Div
        {
            Class = "flex items-center justify-between",
            Children = [stayText, clearBtn],
        };

        return new Div
        {
            Class = "flex flex-col",
            Style = "gap: 8px;",
            Children = [header, monthSurface, footer],
        };
    }

    // --- Guests Picker (with DrawingSurface Rolling Odometer Counters) ----------------------------

    private Node BuildGuestsPicker()
    {
        var rows = new NodeList(5);
        for (int kind = 0; kind < 3; kind++)
        {
            if (kind > 0)
            {
                rows.Add(new Div
                {
                    Class = "w-full bg-border-subtle",
                    Style = "height: 1px; margin: 4px 0px;",
                });
            }
            rows.Add(BuildGuestRow(kind));
        }

        return new Div
        {
            Class = "flex flex-col",
            Children = rows,
        };
    }

    private Node BuildGuestRow(int kind)
    {
        int capturedKind = kind;
        int count = GuestCount(kind);
        string title = GuestTitle(kind);
        string detail = GuestDetail(kind);
        bool canDec = BookingPillMath.CanChangeGuests(_currentAdults, _currentChildren, _currentInfants, MaxGuests, MaxInfants, kind, -1);
        bool canInc = BookingPillMath.CanChangeGuests(_currentAdults, _currentChildren, _currentInfants, MaxGuests, MaxInfants, kind, 1);

        var minusBtn = new UIButton
        {
            AriaLabel = $"{DecreaseText} {title}",
            Disabled = !canDec,
            Class = "inline-flex h-9 min-w-[36px] items-center justify-center rounded-control border border-border bg-surface text-foreground hover:bg-surface-muted disabled:opacity-40 disabled:pointer-events-none transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ChangeGuests(capturedKind, -1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Minus, "size-4 pointer-events-none")],
        };
        minusBtn.Attributes["type"] = "button";
        minusBtn.Attributes["data-slot"] = $"arc-booking-pill-guest-minus-{kind}";

        var plusBtn = new UIButton
        {
            Ref = _guestPlusRefs[kind],
            AriaLabel = $"{IncreaseText} {title}",
            Disabled = !canInc,
            Class = "inline-flex h-9 min-w-[36px] items-center justify-center rounded-control border border-border bg-surface text-foreground hover:bg-surface-muted disabled:opacity-40 disabled:pointer-events-none transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ChangeGuests(capturedKind, 1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Plus, "size-4 pointer-events-none")],
        };
        plusBtn.Attributes["type"] = "button";
        plusBtn.Attributes["data-slot"] = $"arc-booking-pill-guest-plus-{kind}";

        float boxW = (float)BookingPillMetrics.GuestCountBoxWidth;
        float boxH = (float)BookingPillMetrics.GuestCountBoxHeight;

        var counterSurface = new DrawingSurface(_guestCountPaintDelegates[kind]!)
        {
            Ref = _guestCountSurfaceRefs[kind],
            Width = boxW,
            Height = boxH,
            ClipToBounds = true,
            Class = "block select-none pointer-events-none",
            Style = FormattableString.Invariant($"width: {boxW:0.##}px; height: {boxH:0.##}px;"),
        };
        counterSurface.Attributes["data-slot"] = $"arc-booking-pill-guest-count-{kind}";
        counterSurface.Attributes["data-value"] = count.ToString(CultureInfo.InvariantCulture);

        var stepper = new Div
        {
            Class = "flex items-center",
            Style = "gap: 4px;",
            Children = [minusBtn, counterSurface, plusBtn],
        };

        var words = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col",
            Style = "gap: 2px;",
            Children =
            [
                new UIText(title) { Class = "text-sm font-semibold text-foreground truncate" },
                new UIText(detail) { Class = "text-xs text-muted truncate" },
            ],
        };

        return new Div
        {
            Class = "flex items-center justify-between",
            Style = "margin: 8px 4px; gap: 12px;",
            Children = [words, stepper],
        };
    }

    // --- Paint Callbacks --------------------------------------------------------------------------

    private void PaintBarSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var bounds = ctx.ContentBox;
        double pad = BookingPillMetrics.PillPadding + 1.0;
        double rowW = Math.Max(0.0, bounds.Width - pad * 2.0);
        double rowH = Math.Max(0.0, bounds.Height - pad * 2.0);

        if (bounds.Width > 1f)
        {
            _measuredPillWidth = bounds.Width;
        }

        int openIdx = _currentOpenPart == BookingPillPart.None ? -1 : (int)_currentOpenPart - 1;
        var rowLayout = BookingPillMath.ComputeRowLayout(
            rowW, rowH, Math.Max(BookingPillMetrics.SearchSize, _searchWidth), BookingPillMetrics.SearchSize,
            OpenGrow, _open[0], _open[1], _open[2], openIdx);

        var paintState = new BookingPillBarPainter.PaintState
        {
            Tokens = tokens,
            RowLayout = rowLayout,
            ShellOpenT = _shellOpenT,
            Hover0 = _hoverAlpha[0],
            Hover1 = _hoverAlpha[1],
            Hover2 = _hoverAlpha[2],
            FocusedSlot = _focusedSlot,
            FocusVisible = _slotFocusVisible,
            PillPadding = BookingPillMetrics.PillPadding,
        };

        _barPainter.Render(ctx.DrawingContext, bounds, in paintState);
    }

    private void PaintMonthSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var paintState = new BookingPillMonthRenderer.PaintState
        {
            Tokens = tokens,
            Culture = _culture,
            Month = _viewMonth,
            CheckIn = _currentCheckIn,
            CheckOut = _currentCheckOut,
            MinDate = EffectiveMinDate(),
            HoverDay = _hoverDay,
            CursorDay = _cursorDay,
            Today = DateOnly.FromDateTime(DateTime.Today),
            DayCellSize = DayCellSize,
            IsFocused = _monthFocused,
            FocusVisible = _monthFocusVisible,
        };

        _monthRenderer.Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, in paintState);
    }

    private void PaintGuestCounterSurface(int kind, DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        _guestCounters[kind].Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, tokens);
    }

    // --- Event Handlers ---------------------------------------------------------------------------

    private void OnSegmentClick(BookingPillPart part)
    {
        _pendingFocusPicker = !_pointerInput;
        SetOpenPart(_currentOpenPart == part ? BookingPillPart.None : part, animate: true);
    }

    private void OnSegmentPointerEnter(int index)
    {
        _hoveredSegment = index;
        if (EffectiveMotionLevel() != ArcMotionLevel.Full)
        {
            bool isOpenSeg = (int)_currentOpenPart == index + 1;
            _hoverAlpha[index] = isOpenSeg ? 0.0 : 1.0;
            InvalidateBar();
        }
        else
        {
            EnsureAnim();
        }
    }

    private void OnSegmentPointerLeave(int index)
    {
        if (_hoveredSegment == index)
        {
            _hoveredSegment = -1;
        }
        if (EffectiveMotionLevel() != ArcMotionLevel.Full)
        {
            _hoverAlpha[index] = 0.0;
            InvalidateBar();
        }
        else
        {
            EnsureAnim();
        }
    }

    private void OnSlotFocus(int slot)
    {
        _focusedSlot = slot;
        _slotFocusVisible = !_pointerInput;
        InvalidateBar();
    }

    private void OnSlotBlur(int slot)
    {
        if (_focusedSlot == slot)
        {
            _focusedSlot = -1;
            _slotFocusVisible = false;
            InvalidateBar();
        }
    }

    private void OnPillKeyDown(KeyEvent e)
    {
        _pointerInput = false;
        OnRootKeyDown(e);
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        _pointerInput = false;
        if (e.Key == "Escape" && _currentOpenPart != BookingPillPart.None)
        {
            _pendingFocusReturnPart = _currentOpenPart;
            e.PreventDefault();
            Close();
        }
    }

    private void OnSegmentKeyDown(int slotIndex, KeyEvent e)
    {
        _pointerInput = false;
        if (e.Key == "ArrowRight")
        {
            int next = (slotIndex + 1) % 4;
            FocusBarSlot(next);
            e.PreventDefault();
        }
        else if (e.Key == "ArrowLeft")
        {
            int prev = (slotIndex + 3) % 4;
            FocusBarSlot(prev);
            e.PreventDefault();
        }
    }

    private void FocusBarSlot(int slotIndex)
    {
        _focusedSlot = slotIndex;
        _slotFocusVisible = true;
        if (slotIndex == 3)
        {
            _searchBtnRef.Current?.Focus();
        }
        else if (slotIndex is >= 0 and <= 2)
        {
            _segRefs[slotIndex].Current?.Focus();
        }
        InvalidateBar();
    }

    private void OnPlaceSearchKeyDown(KeyEvent e)
    {
        _pointerInput = false;
        if (e.Key == "ArrowDown" && _placeOptionRefs.Count > 0)
        {
            _placeOptionRefs[0].Current?.Focus();
            e.PreventDefault();
        }
        else if (e.Key == "Enter")
        {
            var places = ResolvePlaces();
            string q = _placeQuery.Trim();
            for (int i = 0; i < places.Count; i++)
            {
                var p = places[i];
                if (q.Length == 0 ||
                    p.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
                    (p.Detail?.Contains(q, StringComparison.CurrentCultureIgnoreCase) ?? false))
                {
                    PickPlace(p.Name);
                    e.PreventDefault();
                    return;
                }
            }
        }
    }

    private void OnPlaceOptionKeyDown(int index, int visibleCount, KeyEvent e)
    {
        _pointerInput = false;
        if (e.Key == "ArrowDown")
        {
            if (index + 1 < visibleCount && index + 1 < _placeOptionRefs.Count)
            {
                _placeOptionRefs[index + 1].Current?.Focus();
            }
            e.PreventDefault();
        }
        else if (e.Key == "ArrowUp")
        {
            if (index > 0)
            {
                _placeOptionRefs[index - 1].Current?.Focus();
            }
            else
            {
                _placeSearchRef.Current?.Focus();
            }
            e.PreventDefault();
        }
    }

    private void OnMonthPointerMove(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }
        var day = HitTestMonthDay(e);
        if (day != _hoverDay)
        {
            _hoverDay = day;
            InvalidateMonth();
        }
    }

    private void OnMonthPointerLeave(PointerEvent e)
    {
        if (_hoverDay.HasValue)
        {
            _hoverDay = null;
            InvalidateMonth();
        }
    }

    private void OnMonthPointerDown(PointerEvent e)
    {
        _pointerInput = true;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        var day = HitTestMonthDay(e);
        if (!day.HasValue || !BookingPillMath.CanPickDay(day.Value, EffectiveMinDate()))
        {
            return;
        }
        _cursorDay = day.Value;
        _monthFocusVisible = false;
        _monthSurfaceRef.Current?.Focus();
        PickDay(day.Value);
        e.PreventDefault();
    }

    private void OnMonthKeyDown(KeyEvent e)
    {
        _pointerInput = false;
        _monthFocusVisible = true;
        int start = (int)_culture.DateTimeFormat.FirstDayOfWeek;
        switch (e.Key)
        {
            case "ArrowLeft":
                MoveMonthCursor(_cursorDay.AddDays(-1));
                break;
            case "ArrowRight":
                MoveMonthCursor(_cursorDay.AddDays(1));
                break;
            case "ArrowUp":
                MoveMonthCursor(_cursorDay.AddDays(-7));
                break;
            case "ArrowDown":
                MoveMonthCursor(_cursorDay.AddDays(7));
                break;
            case "PageUp":
                MoveMonthCursor(_cursorDay.AddMonths(-1));
                break;
            case "PageDown":
                MoveMonthCursor(_cursorDay.AddMonths(1));
                break;
            case "Home":
                MoveMonthCursor(_cursorDay.AddDays(-(((int)_cursorDay.DayOfWeek - start + 7) % 7)));
                break;
            case "End":
                MoveMonthCursor(_cursorDay.AddDays(6 - ((int)_cursorDay.DayOfWeek - start + 7) % 7));
                break;
            case "Enter":
            case " ":
                if (BookingPillMath.CanPickDay(_cursorDay, EffectiveMinDate()))
                {
                    PickDay(_cursorDay);
                }
                break;
            case "Escape":
                _pendingFocusReturnPart = _currentOpenPart;
                Close();
                break;
            default:
                return;
        }
        e.PreventDefault();
    }

    private DateOnly? HitTestMonthDay(PointerEvent e)
    {
        var el = _monthSurfaceRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return null;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        double lx = e.Position.X - rect.Left;
        double ly = e.Position.Y - rect.Top;
        return BookingPillMath.DayAt(lx, ly, rect.Width, DayCellSize, _viewMonth, _culture.DateTimeFormat.FirstDayOfWeek);
    }

    private void ShowMonth(DateOnly any)
    {
        var month = new DateOnly(any.Year, any.Month, 1);
        if (month == _viewMonth)
        {
            return;
        }
        _viewMonth = month;
        if (_cursorDay.Year != month.Year || _cursorDay.Month != month.Month)
        {
            _cursorDay = ClampCursor(month);
        }
        _hoverDay = null;
        InvalidateMonth();
        BumpRevision();
    }

    private void MoveMonthCursor(DateOnly day)
    {
        _cursorDay = ClampCursor(day);
        var month = new DateOnly(_cursorDay.Year, _cursorDay.Month, 1);
        if (month != _viewMonth)
        {
            _viewMonth = month;
            _hoverDay = null;
            BumpRevision();
        }
        InvalidateMonth();
    }

    private DateOnly ClampCursor(DateOnly day)
    {
        var min = EffectiveMinDate();
        return min.HasValue && day < min.Value ? min.Value : day;
    }

    // --- State Sync & Open/Close Transitions ------------------------------------------------------

    private void SyncFromProperties()
    {
        if (!string.Equals(_lastCultureName, CultureName, StringComparison.Ordinal))
        {
            _lastCultureName = CultureName;
            _culture = BookingPillMath.ResolveCulture(CultureName);
        }

        _searchExpandedWidth = BookingPillMath.EstimateExpandedSearchWidth(SearchText);

        if (!_initialized)
        {
            _initialized = true;
            _currentOpenPart = OpenPart ?? BookingPillPart.None;
            _hasLastOpenPartProp = OpenPart.HasValue;
            _lastOpenPartProp = _currentOpenPart;

            _currentPlace = Place;
            _hasLastPlaceProp = Place is not null;
            _lastPlaceProp = Place;

            _currentCheckIn = CheckIn;
            _hasLastCheckInProp = CheckIn.HasValue;
            _lastCheckInProp = CheckIn;

            _currentCheckOut = CheckOut;
            _hasLastCheckOutProp = CheckOut.HasValue;
            _lastCheckOutProp = CheckOut;

            _currentAdults = Math.Max(0, Adults ?? 0);
            _lastAdultsProp = Adults;
            _currentChildren = Math.Max(0, Children ?? 0);
            _lastChildrenProp = Children;
            _currentInfants = Math.Max(0, Infants ?? 0);
            _lastInfantsProp = Infants;

            var initialDay = _currentCheckIn ?? EffectiveMinDate() ?? DateOnly.FromDateTime(DateTime.Today);
            _viewMonth = new DateOnly(initialDay.Year, initialDay.Month, 1);
            _cursorDay = ClampCursor(initialDay);

            // Initialize springs at rest for initial state (no opening jump on initial mount)
            bool isOpen = _currentOpenPart != BookingPillPart.None;
            for (int i = 0; i < 3; i++)
            {
                _open[i] = isOpen && (int)_currentOpenPart == i + 1 ? 1.0 : 0.0;
                _openVel[i] = 0.0;
            }
            _shellOpenT = isOpen ? 1.0 : 0.0;
            _searchWidth = isOpen ? _searchExpandedWidth : BookingPillMetrics.SearchSize;
            _searchWidthVel = 0.0;
            if (isOpen)
            {
                _lastNonNonePart = _currentOpenPart;
            }

            _guestCounters[0].SetValue(_currentAdults, animate: false);
            _guestCounters[1].SetValue(_currentChildren, animate: false);
            _guestCounters[2].SetValue(_currentInfants, animate: false);
            return;
        }

        // Sync controlled prop updates when the caller explicitly changes a property
        if (OpenPart.HasValue && (!_hasLastOpenPartProp || OpenPart.Value != _lastOpenPartProp))
        {
            _hasLastOpenPartProp = true;
            _lastOpenPartProp = OpenPart.Value;
            if (OpenPart.Value != _currentOpenPart)
            {
                ApplyOpenTransition(OpenPart.Value, animate: true, notify: false);
            }
        }
        if (Place is not null && (!_hasLastPlaceProp || !string.Equals(Place, _lastPlaceProp, StringComparison.Ordinal)))
        {
            _hasLastPlaceProp = true;
            _lastPlaceProp = Place;
            _currentPlace = Place;
        }
        if (CheckIn.HasValue && (!_hasLastCheckInProp || CheckIn.Value != _lastCheckInProp))
        {
            _hasLastCheckInProp = true;
            _lastCheckInProp = CheckIn.Value;
            _currentCheckIn = CheckIn.Value;
            _viewMonth = new DateOnly(CheckIn.Value.Year, CheckIn.Value.Month, 1);
            _cursorDay = ClampCursor(CheckIn.Value);
        }
        if (CheckOut.HasValue && (!_hasLastCheckOutProp || CheckOut.Value != _lastCheckOutProp))
        {
            _hasLastCheckOutProp = true;
            _lastCheckOutProp = CheckOut.Value;
            _currentCheckOut = CheckOut.Value;
        }
        bool animateRoll = EffectiveMotionLevel() == ArcMotionLevel.Full;
        if (Adults.HasValue && Adults != _lastAdultsProp)
        {
            _lastAdultsProp = Adults;
            _currentAdults = Math.Max(0, Adults.Value);
            _guestCounters[0].SetValue(_currentAdults, animateRoll);
        }
        if (Children.HasValue && Children != _lastChildrenProp)
        {
            _lastChildrenProp = Children;
            _currentChildren = Math.Max(0, Children.Value);
            _guestCounters[1].SetValue(_currentChildren, animateRoll);
        }
        if (Infants.HasValue && Infants != _lastInfantsProp)
        {
            _lastInfantsProp = Infants;
            _currentInfants = Math.Max(0, Infants.Value);
            _guestCounters[2].SetValue(_currentInfants, animateRoll);
        }
    }

    private void SetOpenPart(BookingPillPart next, bool animate)
    {
        if (next == _currentOpenPart)
        {
            return;
        }
        ApplyOpenTransition(next, animate, notify: true);
        BumpRevision();
    }

    private void ApplyOpenTransition(BookingPillPart next, bool animate, bool notify)
    {
        var previous = _currentOpenPart;
        bool wasOpen = previous != BookingPillPart.None;
        bool isOpen = next != BookingPillPart.None;
        var motion = EffectiveMotionLevel();

        _currentOpenPart = next;
        if (isOpen)
        {
            _lastNonNonePart = next;
            if (next == BookingPillPart.Dates)
            {
                var anchor = _currentCheckIn ?? EffectiveMinDate() ?? DateOnly.FromDateTime(DateTime.Today);
                _viewMonth = new DateOnly(anchor.Year, anchor.Month, 1);
                _cursorDay = ClampCursor(anchor);
                _hoverDay = null;
            }
            Announce(SegmentLabel(next));
        }

        // Update popup horizontal anchor target
        if (isOpen && _measuredPillWidth > 1.0)
        {
            _panelLeftTarget = BookingPillMath.ComputePanelLeft(_measuredPillWidth, PanelWidth, next);
            if (!wasOpen || !animate || motion != ArcMotionLevel.Full || !_panelLeftInitialized)
            {
                _panelLeft = _panelLeftTarget;
                _panelLeftVel = 0.0;
                _panelLeftInitialized = true;
            }
        }

        if (!animate || motion == ArcMotionLevel.Off)
        {
            SnapToTarget(isOpen, next);
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            // Reduced motion: snap spatial dimensions immediately, play quick opacity fade on popup/shell tint
            for (int i = 0; i < 3; i++)
            {
                _open[i] = isOpen && (int)next == i + 1 ? 1.0 : 0.0;
                _openVel[i] = 0.0;
            }
            _searchWidth = isOpen ? _searchExpandedWidth : BookingPillMetrics.SearchSize;
            _searchWidthVel = 0.0;
            _panelLeft = _panelLeftTarget;
            _panelLeftVel = 0.0;
            _popupEnterY = 0.0;
            _popupEnterYVel = 0.0;
            _popupEnterScale = 1.0;
            _popupEnterScaleVel = 0.0;

            if (isOpen && !wasOpen)
            {
                _popupEnterOpacity = 0.0;
                _popupEnterElapsed = 0.0;
                _popupEnterActive = true;
                _swapActive = false;
                _swapProgress = 1.0;
            }
            else if (isOpen && wasOpen)
            {
                _popupEnterActive = false;
                _popupEnterOpacity = 1.0;
                _swapActive = true;
                _swapElapsed = 0.0;
                _swapProgress = 0.0;
            }
            else
            {
                _popupEnterActive = false;
                _swapActive = false;
            }
            EnsureAnim();
        }
        else
        {
            // Full motion: coupled ArcSpring.Morph pill reshape + chip glide + search expansion + popup enter/swap
            if (isOpen && !wasOpen)
            {
                _popupEnterY = -BookingPillMath.EnterOffsetPx;
                _popupEnterYVel = 0.0;
                _popupEnterScale = BookingPillMath.EnterScale;
                _popupEnterScaleVel = 0.0;
                _popupEnterOpacity = 0.0;
                _popupEnterElapsed = 0.0;
                _popupEnterActive = true;
                _swapActive = false;
                _swapProgress = 1.0;
            }
            else if (isOpen && wasOpen)
            {
                _popupEnterActive = false;
                _popupEnterOpacity = 1.0;
                _popupEnterY = 0.0;
                _popupEnterScale = 1.0;
                _swapActive = true;
                _swapElapsed = 0.0;
                _swapProgress = 0.0;
            }
            else
            {
                _popupEnterActive = false;
                _swapActive = false;
            }
            EnsureAnim();
        }

        if (notify)
        {
            OnOpenPartChanged?.Invoke(next);
        }
    }

    // --- Imperative Animation Loop (Zero DOM Rebuilds) --------------------------------------------

    private void EnsureAnim()
    {
        if (_animTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _hasLastTickTime = true;
        _lastTickTime = clock.Now;
        _tickDelegate ??= OnAnimationTick;
        _animTimer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopAnim()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastTickTime = false;
    }

    private void OnAnimationTick()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime
            ? Math.Clamp((clock.Now - _lastTickTime).TotalSeconds, 0.001, 0.05)
            : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;

        var motion = EffectiveMotionLevel();
        bool isOpen = _currentOpenPart != BookingPillPart.None;
        int openIdx = isOpen ? (int)_currentOpenPart - 1 : -1;

        if (motion == ArcMotionLevel.Off)
        {
            SnapToTarget(isOpen, _currentOpenPart);
            ApplyImperativeStyles();
            InvalidateBar();
            InvalidateGuestCounters();
            return;
        }

        bool moving = false;
        bool barDirty = false;
        bool guestsDirty = false;

        if (motion == ArcMotionLevel.Full)
        {
            // 1. Coupled segment openness springs (ArcSpring.Morph)
            for (int i = 0; i < 3; i++)
            {
                double target = i == openIdx ? 1.0 : 0.0;
                bool segMoved = ArcSpecialParts.StepSpring(ref _open[i], ref _openVel[i], target, dt, ArcMotionPresets.Morph);
                moving |= segMoved;
                barDirty |= segMoved;
            }

            // 2. Search button width spring (ArcSpring.Morph)
            double searchTarget = isOpen ? _searchExpandedWidth : BookingPillMetrics.SearchSize;
            bool searchMoved = ArcSpecialParts.StepSpring(ref _searchWidth, ref _searchWidthVel, searchTarget, dt, ArcMotionPresets.Morph);
            moving |= searchMoved;
            barDirty |= searchMoved;

            // 3. Segment hover fill fades (Fast 160ms)
            for (int i = 0; i < 3; i++)
            {
                double hoverTarget = (_hoveredSegment == i && i != openIdx) ? 1.0 : 0.0;
                if (StepLinear(ref _hoverAlpha[i], hoverTarget, dt / FastDuration))
                {
                    moving = true;
                    barDirty = true;
                }
            }

            // 4. Popup horizontal glide spring (ArcSpring.Morph)
            if (isOpen && _panelLeftInitialized)
            {
                moving |= ArcSpecialParts.StepSpring(ref _panelLeft, ref _panelLeftVel, _panelLeftTarget, dt, ArcMotionPresets.Morph);
            }

            // 5. Popup enter motion (ArcSpring.Snappy transform + Fast 160ms opacity)
            if (_popupEnterActive && isOpen)
            {
                bool yMoved = ArcSpecialParts.StepSpring(ref _popupEnterY, ref _popupEnterYVel, 0.0, dt, ArcMotionPresets.Snappy);
                bool sMoved = ArcSpecialParts.StepSpring(ref _popupEnterScale, ref _popupEnterScaleVel, 1.0, dt, ArcMotionPresets.Snappy);
                _popupEnterElapsed += dt;
                double opT = Math.Clamp(_popupEnterElapsed / FastDuration, 0.0, 1.0);
                _popupEnterOpacity = BookingPillMath.EaseEnter(opT);
                if (yMoved || sMoved || opT < 1.0)
                {
                    moving = true;
                }
                else
                {
                    _popupEnterActive = false;
                    _popupEnterOpacity = 1.0;
                    _popupEnterY = 0.0;
                    _popupEnterScale = 1.0;
                }
            }

            // 6. Content swap blur-crossfade (Fast 160ms)
            if (_swapActive && isOpen)
            {
                _swapElapsed += dt;
                double t = Math.Clamp(_swapElapsed / FastDuration, 0.0, 1.0);
                _swapProgress = t;
                if (t < 1.0)
                {
                    moving = true;
                }
                else
                {
                    _swapActive = false;
                    _swapProgress = 1.0;
                }
            }

            // 7. Rolling guest odometer counters (ArcSpring.Smooth)
            for (int k = 0; k < 3; k++)
            {
                if (_guestCounters[k].Step(dt))
                {
                    moving = true;
                    guestsDirty = true;
                }
            }
        }
        else
        {
            // Reduced motion: opacity-only fades over 120ms (Instant)
            if (_popupEnterActive && isOpen)
            {
                _popupEnterElapsed += dt;
                double t = Math.Clamp(_popupEnterElapsed / ReducedFadeDuration, 0.0, 1.0);
                _popupEnterOpacity = t;
                if (t < 1.0) moving = true;
                else _popupEnterActive = false;
            }
            if (_swapActive && isOpen)
            {
                _swapElapsed += dt;
                double t = Math.Clamp(_swapElapsed / ReducedFadeDuration, 0.0, 1.0);
                _swapProgress = t;
                if (t < 1.0) moving = true;
                else _swapActive = false;
            }
        }

        // Shell background tint transition (Fast 160ms in Full, Instant 120ms in Reduced)
        double shellDur = motion == ArcMotionLevel.Full ? FastDuration : ReducedFadeDuration;
        if (StepLinear(ref _shellOpenT, isOpen ? 1.0 : 0.0, dt / shellDur))
        {
            moving = true;
            barDirty = true;
        }

        ApplyImperativeStyles();

        if (barDirty)
        {
            InvalidateBar();
        }
        if (guestsDirty)
        {
            InvalidateGuestCounters();
        }

        if (moving)
        {
            _animTimer = clock.Schedule(s_frameInterval, _tickDelegate!);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void ApplyImperativeStyles()
    {
        var motion = EffectiveMotionLevel();
        bool isOpen = _currentOpenPart != BookingPillPart.None;

        // Update 3 segment flex-grow weights imperatively (zero DOM rebuilds)
        for (int i = 0; i < 3; i++)
        {
            if (_segRefs[i].Current is { } segEl)
            {
                double weight = 1.0 + OpenGrow * _open[i];
                segEl.SetStyleOverride("flex-grow", weight.ToString("0.####", CultureInfo.InvariantCulture));
            }
        }

        // Update Search button width + label expansion imperatively
        double collapsed = BookingPillMetrics.SearchSize;
        double expanded = _searchExpandedWidth;
        double span = Math.Max(1.0, expanded - collapsed);
        double expandT = Math.Clamp((_searchWidth - collapsed) / span, 0.0, 1.0);
        double maxTextW = Math.Max(0.0, expanded - collapsed);

        if (_searchBtnRef.Current is { } searchEl)
        {
            double renderedW = Math.Max(BookingPillMetrics.SearchSize, _searchWidth);
            searchEl.SetStyleOverride("width", FormattableString.Invariant($"{renderedW:0.##}px"));
        }
        if (_searchLabelRef.Current is { } labelEl)
        {
            labelEl.SetStyleOverride("margin-left", FormattableString.Invariant($"{(expandT * 8.0):0.##}px"));
            labelEl.SetStyleOverride("max-width", FormattableString.Invariant($"{(expandT * maxTextW):0.##}px"));
            labelEl.SetStyleOverride("opacity", expandT.ToString("0.###", CultureInfo.InvariantCulture));
        }

        // Update floating panel anchor & enter animation imperatively
        if (isOpen && _panelRef.Current is { } panelEl)
        {
            if (_panelLeftInitialized && _measuredPillWidth > 1.0)
            {
                panelEl.SetStyleOverride("left", FormattableString.Invariant($"{_panelLeft:0.##}px"));
                panelEl.SetStyleOverride("right", "auto");
                panelEl.SetStyleOverride("margin-left", "0px");
            }

            if (_popupEnterActive)
            {
                panelEl.SetStyleOverride("opacity", _popupEnterOpacity.ToString("0.###", CultureInfo.InvariantCulture));
                if (motion == ArcMotionLevel.Full)
                {
                    panelEl.SetStyleOverride("transform", FormattableString.Invariant(
                        $"translateY({_popupEnterY:0.##}px) scale({_popupEnterScale:0.####})"));
                }
                else
                {
                    panelEl.SetStyleOverride("transform", null);
                }
            }
            else
            {
                panelEl.SetStyleOverride("opacity", null);
                panelEl.SetStyleOverride("transform", null);
            }
        }

        // Update picker content swap blur-crossfade imperatively
        if (isOpen && _swapBodyRef.Current is { } swapEl)
        {
            if (_swapActive)
            {
                double eased = BookingPillMath.EaseEnter(_swapProgress);
                swapEl.SetStyleOverride("opacity", eased.ToString("0.###", CultureInfo.InvariantCulture));
                if (motion == ArcMotionLevel.Full)
                {
                    double rise = (1.0 - eased) * BookingPillMath.SwapRisePx;
                    double blur = (1.0 - eased) * BookingPillMath.SwapBlurPx;
                    swapEl.SetStyleOverride("transform", rise > 0.05 ? FormattableString.Invariant($"translateY({rise:0.##}px)") : null);
                    swapEl.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
                }
                else
                {
                    swapEl.SetStyleOverride("transform", null);
                    swapEl.SetStyleOverride("filter", null);
                }
            }
            else
            {
                swapEl.SetStyleOverride("opacity", null);
                swapEl.SetStyleOverride("transform", null);
                swapEl.SetStyleOverride("filter", null);
            }
        }
    }

    private void MeasureAndSyncBarStyles()
    {
        if (_shellRef.Current is { } shellEl)
        {
            var r = shellEl.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f)
            {
                r = shellEl.GetBoundingClientRect();
            }
            if (r.IsFinite && r.Width > 1f)
            {
                _measuredPillWidth = r.Width;
                if (_currentOpenPart != BookingPillPart.None)
                {
                    _panelLeftTarget = BookingPillMath.ComputePanelLeft(_measuredPillWidth, PanelWidth, _currentOpenPart);
                    if (!_panelLeftInitialized)
                    {
                        _panelLeft = _panelLeftTarget;
                        _panelLeftVel = 0.0;
                        _panelLeftInitialized = true;
                    }
                }
            }
        }
        ApplyImperativeStyles();
    }

    private void SnapNonFullMotion(ArcMotionLevel motion)
    {
        bool isOpen = _currentOpenPart != BookingPillPart.None;
        if (motion == ArcMotionLevel.Off)
        {
            SnapToTarget(isOpen, _currentOpenPart);
            StopAnim();
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                _open[i] = isOpen && (int)_currentOpenPart == i + 1 ? 1.0 : 0.0;
                _openVel[i] = 0.0;
            }
            _searchWidth = isOpen ? _searchExpandedWidth : BookingPillMetrics.SearchSize;
            _searchWidthVel = 0.0;
            _panelLeft = _panelLeftTarget;
            _panelLeftVel = 0.0;
            for (int k = 0; k < 3; k++) _guestCounters[k].Snap();
        }
        ApplyImperativeStyles();
    }

    private void SnapToTarget(bool isOpen, BookingPillPart part)
    {
        for (int i = 0; i < 3; i++)
        {
            _open[i] = isOpen && (int)part == i + 1 ? 1.0 : 0.0;
            _openVel[i] = 0.0;
            _hoverAlpha[i] = (_hoveredSegment == i && !(isOpen && (int)part == i + 1)) ? 1.0 : 0.0;
        }
        _shellOpenT = isOpen ? 1.0 : 0.0;
        _searchWidth = isOpen ? _searchExpandedWidth : BookingPillMetrics.SearchSize;
        _searchWidthVel = 0.0;
        _panelLeft = _panelLeftTarget;
        _panelLeftVel = 0.0;
        _popupEnterActive = false;
        _popupEnterOpacity = 1.0;
        _popupEnterY = 0.0;
        _popupEnterScale = 1.0;
        _swapActive = false;
        _swapProgress = 1.0;
        for (int k = 0; k < 3; k++) _guestCounters[k].Snap();
    }

    private bool HasActiveAnimations()
    {
        if (EffectiveMotionLevel() == ArcMotionLevel.Off)
        {
            return false;
        }
        bool isOpen = _currentOpenPart != BookingPillPart.None;
        int openIdx = isOpen ? (int)_currentOpenPart - 1 : -1;
        if (_popupEnterActive || _swapActive)
        {
            return true;
        }
        if (Math.Abs(_shellOpenT - (isOpen ? 1.0 : 0.0)) > 0.002)
        {
            return true;
        }
        if (EffectiveMotionLevel() == ArcMotionLevel.Full)
        {
            for (int i = 0; i < 3; i++)
            {
                double target = i == openIdx ? 1.0 : 0.0;
                if (Math.Abs(_open[i] - target) > 0.002 || Math.Abs(_openVel[i]) > 0.01)
                {
                    return true;
                }
                double hoverTarget = (_hoveredSegment == i && i != openIdx) ? 1.0 : 0.0;
                if (Math.Abs(_hoverAlpha[i] - hoverTarget) > 0.002)
                {
                    return true;
                }
            }
            double searchTarget = isOpen ? _searchExpandedWidth : BookingPillMetrics.SearchSize;
            if (Math.Abs(_searchWidth - searchTarget) > 0.05 || Math.Abs(_searchWidthVel) > 0.1)
            {
                return true;
            }
            if (isOpen && _panelLeftInitialized && (Math.Abs(_panelLeft - _panelLeftTarget) > 0.05 || Math.Abs(_panelLeftVel) > 0.1))
            {
                return true;
            }
            for (int k = 0; k < 3; k++)
            {
                if (_guestCounters[k].IsAnimating)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void FocusPickerFirstControl(BookingPillPart part)
    {
        switch (part)
        {
            case BookingPillPart.Place:
                _placeSearchRef.Current?.Focus();
                break;
            case BookingPillPart.Dates:
                _monthFocused = true;
                _monthFocusVisible = true;
                _monthSurfaceRef.Current?.Focus();
                InvalidateMonth();
                break;
            case BookingPillPart.Guests:
                _guestPlusRefs[0].Current?.Focus();
                break;
        }
    }

    // --- Helpers ----------------------------------------------------------------------------------

    private ArcMotionLevel EffectiveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private DateOnly? EffectiveMinDate() => MinDate ?? (AllowPastDates ? null : DateOnly.FromDateTime(DateTime.Today));

    private IReadOnlyList<BookingPlace> ResolvePlaces() => Places is { Count: > 0 } custom ? custom : s_defaultPlaces;

    private string SegmentLabel(BookingPillPart part) => part switch
    {
        BookingPillPart.Place => PlaceLabel,
        BookingPillPart.Dates => DatesLabel,
        BookingPillPart.Guests => GuestsLabel,
        _ => "",
    };

    private int GuestCount(int kind) => kind switch
    {
        0 => _currentAdults,
        1 => _currentChildren,
        _ => _currentInfants,
    };

    private string GuestTitle(int kind) => kind switch
    {
        0 => AdultsText,
        1 => ChildrenText,
        _ => InfantsText,
    };

    private string GuestDetail(int kind) => kind switch
    {
        0 => AdultsDetail,
        1 => ChildrenDetail,
        _ => InfantsDetail,
    };

    private void Announce(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            _announcement = text;
        }
    }

    private void BumpRevision() => _revision.Value = _revision.Peek() + 1;

    private void InvalidateBar()
    {
        if (_barSurfaceRef.Current is DrawingSurfaceElement ds)
        {
            ds.InvalidatePaint();
        }
    }

    private void InvalidateMonth()
    {
        if (_monthSurfaceRef.Current is DrawingSurfaceElement ds)
        {
            ds.InvalidatePaint();
        }
    }

    private void InvalidateGuestCounters()
    {
        for (int k = 0; k < 3; k++)
        {
            if (_guestCountSurfaceRefs[k].Current is DrawingSurfaceElement ds)
            {
                ds.InvalidatePaint();
            }
        }
    }

    private void EnsurePlaceOptionRefs(int count)
    {
        while (_placeOptionRefs.Count < count)
        {
            _placeOptionRefs.Add(new Ref<Element>());
        }
    }

    private static bool StepLinear(ref double value, double target, double maxDelta)
    {
        double diff = target - value;
        if (Math.Abs(diff) <= maxDelta || Math.Abs(diff) < 0.001)
        {
            bool changed = Math.Abs(diff) > 1e-6;
            value = target;
            return changed;
        }
        value += Math.Sign(diff) * maxDelta;
        return true;
    }
}
