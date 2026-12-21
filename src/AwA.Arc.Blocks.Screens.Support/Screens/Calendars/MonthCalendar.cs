using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcCheckbox = AwA.Arc.Checkbox;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Navigation view mode for <see cref="MonthCalendar"/>.</summary>
public enum MonthCalendarViewFilter
{
    Calendar,
    Upcoming,
    Invitations,
    Teammate,
}

/// <summary>RSVP response state for a calendar invitation or attendee.</summary>
public enum MonthCalendarRsvp
{
    None,
    Yes,
    Maybe,
    No,
    Pending,
}

/// <summary>Calendar source descriptor displayed in the sidebar and used to color events.</summary>
public sealed record MonthCalendarSource(
    string Id,
    string Name,
    double Hue,
    double LightChroma,
    double DarkChroma,
    double LightL = 0.56,
    double DarkL = 0.73);

/// <summary>Person / teammate profile used for organizers, guests, and team calendars.</summary>
public sealed record MonthCalendarPerson(
    string Id,
    string Name,
    string Role,
    string Email);

/// <summary>Event attendee entry with RSVP status.</summary>
public sealed record MonthCalendarAttendee(
    string PersonId,
    MonthCalendarRsvp Status = MonthCalendarRsvp.Yes);

/// <summary>Video conferencing link attached to a calendar event.</summary>
public sealed record MonthCalendarVideo(
    string Provider,
    string Url);

/// <summary>Event entry rendered inside <see cref="MonthCalendar"/> (single-day, timed, or multi-day span).</summary>
public sealed record MonthCalendarEvent(
    string Id,
    string Title,
    string CalendarId,
    DateOnly StartDate,
    DateOnly? EndDate = null,
    int? StartMinute = null,
    int? EndMinute = null,
    string? Location = null,
    string? OrganizerId = null,
    MonthCalendarRsvp Rsvp = MonthCalendarRsvp.None,
    IReadOnlyList<MonthCalendarAttendee>? Attendees = null,
    MonthCalendarVideo? Video = null,
    string? Notes = null)
{
    public DateOnly EffectiveEndDate => EndDate.HasValue && EndDate.Value > StartDate ? EndDate.Value : StartDate;
    public bool IsTimed => StartMinute.HasValue;
    public bool IsMultiDay => EffectiveEndDate > StartDate;
    public int EffectiveEndMinute => EndMinute ?? (StartMinute.HasValue ? Math.Min(StartMinute.Value + 60, 1439) : 0);
    public int DurationMinutes => StartMinute.HasValue ? Math.Max(0, EffectiveEndMinute - StartMinute.Value) : 0;
    public bool OccursOn(DateOnly date) => StartDate <= date && EffectiveEndDate >= date;
}

/// <summary>
/// Full-page monthly calendar screen (1:1 port of official <c>uiarc.dev/components/screens/month-calendar</c>):
/// <para>
/// Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation,
/// My Calendars toggle + <c>Only</c> solo filter, Teammates calendars, live search, keyboard shortcuts modal,
/// Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block,
/// video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps
/// <see cref="DrawingSurface"/> month grid supporting multi-day spanning event lanes, <c>+N more</c> overflow,
/// real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.
/// </para>
/// </summary>
public sealed partial class MonthCalendar : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_pendingDashStroke = new(1f, StrokeCap.Butt, StrokeJoin.Round, 4f, [3f, 2.5f]);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_dropBorderStroke = new(1.5f);
    private static readonly Stroke s_ghostBorderStroke = new(1f);
    private static readonly Stroke s_strikeStroke = new(1f);
    private static readonly string[] s_weekdayShort = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private static readonly string[] s_weekdayNarrow = ["S", "M", "T", "W", "T", "F", "S"];
    private static readonly string?[] s_shortTimeCache = new string?[1440];

    private static readonly SegmentedOption[] s_rsvpOptions =
    [
        new("yes", "Going"),
        new("maybe", "Maybe"),
        new("no", "Decline"),
    ];

    private static readonly (string Keys, string Description)[] s_shortcuts =
    [
        ("Arrow keys", "Move between days"),
        ("Enter", "Open the focused day"),
        ("Page up / Page down", "Previous or next month"),
        ("T", "Jump to today"),
        ("N", "New event on the selected day"),
        ("Alt + Arrows", "Move the open event"),
        ("Delete", "Delete the open event"),
        ("Escape", "Back to day overview"),
        ("?", "Toggle keyboard shortcuts"),
    ];

    private const float WeekdayHeaderH = 32f;
    private const float DotModeBreakpoint = 500f;
    private const float LaneTopOffset = 30f;
    private const float LaneStride = 21f;
    private const float ChipHeight = 19f;
    private const float DragActivationDistance = 4f;
    private const string WorkspaceName = "Copperline";
    private const string DefaultUserId = "emma-collins";

    /// <summary>Official default "today" date matching uiarc.dev (<c>2026-11-12</c>).</summary>
    public static DateOnly DefaultToday { get; } = new(2026, 11, 12);

    /// <summary>Official 5 calendar sources (Work, Launch, Personal, Travel, Holidays).</summary>
    public static IReadOnlyList<MonthCalendarSource> DefaultCalendars { get; } =
    [
        new("work", "Work", 185, 0.12, 0.13, 0.54, 0.72),
        new("launch", "Launch", 290, 0.17, 0.16, 0.54, 0.73),
        new("personal", "Personal", 72, 0.15, 0.14, 0.62, 0.77),
        new("travel", "Travel", 232, 0.14, 0.13, 0.55, 0.74),
        new("holidays", "Holidays", 12, 0.18, 0.16, 0.57, 0.73),
    ];

    /// <summary>Official 12 Copperline teammates.</summary>
    public static IReadOnlyList<MonthCalendarPerson> DefaultPeople { get; } =
    [
        new("emma-collins", "Emma Collins", "Product designer", "emma@copperline.studio"),
        new("marcus-johnson", "Marcus Johnson", "Frontend engineer", "marcus@copperline.studio"),
        new("jasmine-brooks", "Jasmine Brooks", "Design lead", "jasmine@copperline.studio"),
        new("olivia-bennett", "Olivia Bennett", "Platform engineer", "olivia@copperline.studio"),
        new("chloe-nguyen", "Chloe Nguyen", "Data analyst", "chloe@copperline.studio"),
        new("daniel-kim", "Daniel Kim", "Backend engineer", "daniel@copperline.studio"),
        new("mateo-alvarez", "Mateo Alvarez", "Mobile engineer", "mateo@copperline.studio"),
        new("sofia-ramirez", "Sofia Ramirez", "Operations lead", "sofia@copperline.studio"),
        new("ava-mitchell", "Ava Mitchell", "Marketing manager", "ava@copperline.studio"),
        new("nathan-cole", "Nathan Cole", "Engineering manager", "nathan@copperline.studio"),
        new("diane-foster", "Diane Foster", "Chief operating officer", "diane@copperline.studio"),
        new("andre-williams", "Andre Williams", "Finance partner", "andre@copperline.studio"),
    ];

    /// <summary>Official 48-event schedule spanning October 27 through December 6, 2026.</summary>
    public static IReadOnlyList<MonthCalendarEvent> DefaultEvents { get; } = CreateDefaultEvents();

    // ---- Isolated leaf states (NONE are read inside MonthCalendar.Build()!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _listOverlayVersion = new(0);
    private readonly State<int> _panelVersion = new(0);
    private readonly State<int> _toastVersion = new(0);
    private readonly State<int> _shortcutsVersion = new(0);
    private readonly State<bool> _sidebarDrawerOpen = new(false);
    private readonly State<bool> _rightDrawerOpen = new(false);
    private readonly State<string> _searchQueryState = new("");
    private State<string> _headerTitle = new("November 2026");
    private State<string> _headerMeta = new("");
    private State<string> _headerBreadcrumb = new("Calendar");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();

    // ---- Cached delegates (zero per-build allocations) ----
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<KeyEvent> _surfaceKeyDownDelegate;
    private readonly Action<KeyEvent> _rootKeyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // ---- Mutable screen model (never triggers MonthCalendar.Build) ----
    private readonly List<MonthCalendarEvent> _events = new(DefaultEvents);
    private readonly List<MonthCalendarSource> _calendars = new(DefaultCalendars);
    private readonly Dictionary<string, MonthCalendarSource> _calendarMap = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Color Light, Color Dark)> _calendarColorCache = new(StringComparer.Ordinal);
    private readonly List<MonthCalendarPerson> _people = new(DefaultPeople);
    private readonly Dictionary<string, MonthCalendarPerson> _personMap = new(StringComparer.Ordinal);
    private readonly HashSet<string> _hiddenCalendars = new(StringComparer.Ordinal);
    private readonly List<string> _sidebarTeammates = ["marcus-johnson", "jasmine-brooks", "olivia-bennett", "chloe-nguyen", "daniel-kim"];

    private DateOnly _today = DefaultToday;
    private DateOnly _visibleMonth = new(2026, 11, 1);
    private DateOnly _selectedDate = DefaultToday;
    private DateOnly _focusedDate = DefaultToday;
    private string _activeView = "calendar"; // "calendar", "upcoming", "invites", or "person:<id>"
    private string _searchQuery = "";
    private string _trimmedSearchQuery = "";
    private bool _mondayStart = true;
    private bool _showWeekends = true;
    private bool _shortcutsOpen;

    private RightPaneMode _rightPaneMode = RightPaneMode.Day;
    private string? _activeEventId;
    private DateOnly _createStart = DefaultToday;
    private DateOnly _createEnd = DefaultToday;
    private ToastData? _toast;
    private int _nextIdSeq = 1;

    // ---- Precomputed week layout, scratch buffers & hit-test cache ----
    private readonly List<WeekRowData> _weeks = new(6);
    private readonly List<MonthCalendarEvent> _scratchVisibleEvents = new(64);
    private readonly List<(MonthCalendarEvent Ev, int From, int To)> _scratchRawSegs = new(32);
    private readonly List<bool[]> _scratchLaneOccupancy = new(8);
    private readonly List<CellHit> _cellHits = new(42);
    private readonly List<ChipHit> _chipHits = new(96);
    private readonly List<MoreHit> _moreHits = new(16);
    private bool _weeksDirty = true;
    private int _weeksVersion;
    private readonly List<CircleInstance> _scratchChipDots = new(48);

    // Retained DisplayList cache for static month grid during active drag-to-reschedule
    private readonly record struct DragGridCacheKey(
        int WidthTenths,
        int HeightTenths,
        bool IsDark,
        int WeeksVersion,
        int VisibleMonthDay,
        int SelectedDay,
        int FocusedDay,
        bool SurfaceFocused,
        string? ActiveEventId,
        RightPaneMode RightPaneMode,
        string SearchQuery,
        string? DraggedEventId,
        int DropStartDay,
        int DropEndDay);

    private readonly DrawingContext _gridCacheDc = new(0);
    private DragGridCacheKey _dragGridKey;
    private DisplayList? _cachedDragGrid;
    private float _lastGridColW;
    private float _lastGridRowH;
    private int _lastGridColCount;
    private int _lastGridWeekCount;
    private string _lastCursor = "default";

    // ---- Pointer hover, drag, focus & 60Hz spring animation state ----
    private DragState _drag;
    private DateOnly? _hoveredCellDate;
    private string? _hoveredChipEventId;
    private DateOnly? _hoveredMoreDate;
    private bool _surfaceFocused;

    private double _monthSlideX;
    private double _monthSlideVel;
    private string? _flashEventId;
    private double _flashProgress;

    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Cached TextLayouts (theme-independent: shaped with Color.Black, painted with runtime Paint) ----
    private TextEngine? _lastTextEngine;
    private readonly TextLayout?[] _weekdayShortLayouts = new TextLayout?[7];
    private readonly TextLayout?[] _weekdayNarrowLayouts = new TextLayout?[7];
    private readonly TextLayout?[] _dayNumRegularLayouts = new TextLayout?[32];
    private readonly TextLayout?[] _dayNumMediumLayouts = new TextLayout?[32];
    private readonly TextLayout?[] _moreLayouts = new TextLayout?[24];
    private readonly Dictionary<TextCacheKey, TextLayout> _dynamicTextCache = new(128);

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public MonthCalendar()
    {
        for (int i = 0; i < _calendars.Count; i++)
        {
            var cal = _calendars[i];
            _calendarMap[cal.Id] = cal;
            _calendarColorCache[cal.Id] = (
                Oklch.ToColor(cal.LightL, cal.LightChroma, cal.Hue),
                Oklch.ToColor(cal.DarkL, cal.DarkChroma, cal.Hue));
        }
        for (int i = 0; i < _people.Count; i++) _personMap[_people[i].Id] = _people[i];

        _paintDelegate = PaintGrid;
        _measureDelegate = MeasureGrid;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerLeaveDelegate = HandlePointerLeave;
        _pointerDownDelegate = HandlePointerDown;
        _pointerUpDelegate = HandlePointerUp;
        _pointerCancelDelegate = HandlePointerCancel;
        _surfaceKeyDownDelegate = HandleSurfaceKeyDown;
        _rootKeyDownDelegate = HandleRootKeyDown;
        _focusDelegate = HandleSurfaceFocus;
        _blurDelegate = HandleSurfaceBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    /// <summary>Optional heading override.</summary>
    public string Title { get; set; } = "Calendar";

    /// <summary>Optional initial today date override.</summary>
    public DateOnly? Today { get; set; }

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked once when mounted for programmatic control or test inspection.</summary>
    public Action<MonthCalendar>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the screen root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public inspection properties ----
    public DateOnly VisibleMonth => _visibleMonth;
    public DateOnly SelectedDate => _selectedDate;
    public DateOnly FocusedDate => _focusedDate;
    public string ActiveView => _activeView;
    public string SearchQuery => _searchQuery;
    public string? SelectedEventId => _rightPaneMode == RightPaneMode.Event ? _activeEventId : null;
    public string? SoloCalendarId => GetSoloCalendarId();
    public int PendingInvitationCount => CountPendingInvitations();
    public IReadOnlyList<MonthCalendarEvent> Events => _events;
    public string? ToastMessage => _toast?.Message;
    public bool IsShortcutsOpen => _shortcutsOpen;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public interactive actions (zero MonthCalendar rebuilds!)

    /// <summary>Navigates to the specified month (snapping or springing cleanly with zero VDOM rebuilds).</summary>
    public void GoToMonth(DateOnly month, int direction = 0)
    {
        var normalized = new DateOnly(month.Year, month.Month, 1);
        if (normalized == _visibleMonth) return;

        int dir = direction != 0 ? Math.Sign(direction) : (normalized > _visibleMonth ? 1 : -1);
        _visibleMonth = normalized;
        _weeksDirty = true;

        if (_selectedDate.Year != normalized.Year || _selectedDate.Month != normalized.Month)
        {
            _focusedDate = normalized;
        }

        UpdateHeaderBindings();
        BumpSidebar();
        _announcement.Value = "Viewing " + normalized.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _monthSlideX = dir * 18.0;
            _monthSlideVel = 0.0;
            InvalidateSurfaceLayout();
            EnsureLoop();
        }
        else
        {
            _monthSlideX = 0.0;
            _monthSlideVel = 0.0;
            InvalidateSurfaceLayout();
        }
    }

    /// <summary>Navigates to the previous month.</summary>
    public void PreviousMonth() => GoToMonth(_visibleMonth.AddMonths(-1), -1);

    /// <summary>Navigates to the next month.</summary>
    public void NextMonth() => GoToMonth(_visibleMonth.AddMonths(1), 1);

    /// <summary>Jumps to today's month and selects today in the right Day Panel.</summary>
    public void JumpToToday()
    {
        var todayMonth = new DateOnly(_today.Year, _today.Month, 1);
        int dir = todayMonth > _visibleMonth ? 1 : todayMonth < _visibleMonth ? -1 : 0;
        _selectedDate = _today;
        _focusedDate = _today;
        _rightPaneMode = RightPaneMode.Day;
        _activeEventId = null;

        if (_activeView != "calendar" && !_activeView.StartsWith("person:", StringComparison.Ordinal))
        {
            _activeView = "calendar";
            BumpListOverlay();
        }

        if (todayMonth != _visibleMonth)
        {
            GoToMonth(todayMonth, dir);
        }
        else
        {
            UpdateHeaderBindings();
            InvalidateSurfacePaint();
        }

        BumpSidebar();
        BumpPanel();
        _announcement.Value = "Jumped to today, " + _today.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>Selects a day and displays its Day Overview in the docked right panel.</summary>
    public void SelectDate(DateOnly date)
    {
        _selectedDate = date;
        _focusedDate = date;
        _rightPaneMode = RightPaneMode.Day;
        _activeEventId = null;

        var targetMonth = new DateOnly(date.Year, date.Month, 1);
        if (targetMonth != _visibleMonth)
        {
            GoToMonth(targetMonth, date > _visibleMonth ? 1 : -1);
        }
        else
        {
            InvalidateSurfacePaint();
        }

        BumpPanel();
        _announcement.Value = "Selected " + date.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);
    }

    /// <summary>Opens the Event Detail layer in the right panel.</summary>
    public void OpenEvent(string eventId, DateOnly? anchorDate = null)
    {
        var ev = FindEventById(eventId);
        if (ev is null) return;

        var day = anchorDate ?? (ev.OccursOn(_selectedDate) ? _selectedDate : ev.StartDate);
        _selectedDate = day;
        _focusedDate = day;
        _activeEventId = ev.Id;
        _rightPaneMode = RightPaneMode.Event;

        if (_activeView == "calendar" || _activeView.StartsWith("person:", StringComparison.Ordinal))
        {
            var m = new DateOnly(day.Year, day.Month, 1);
            if (m != _visibleMonth)
            {
                GoToMonth(m, day > _visibleMonth ? 1 : -1);
            }
            else
            {
                InvalidateSurfacePaint();
            }
        }

        BumpPanel();
        OpenRightDrawerIfCompact();
        _announcement.Value = "Opened event " + ev.Title;
    }

    /// <summary>Opens the Create Event form in the right panel for the specified date or multi-day range.</summary>
    public void OpenCreateForm(DateOnly start, DateOnly? end = null)
    {
        var actualEnd = end.HasValue && end.Value >= start ? end.Value : start;
        _selectedDate = start;
        _focusedDate = start;
        _createStart = start;
        _createEnd = actualEnd;
        _activeEventId = null;
        _rightPaneMode = RightPaneMode.Create;
        BumpPanel();
        OpenRightDrawerIfCompact();
        InvalidateSurfacePaint();
        _announcement.Value = "Creating new event on " + start.ToString("MMMM d", CultureInfo.InvariantCulture);
    }

    /// <summary>Opens the Edit Event form in the right panel for an existing event.</summary>
    public void OpenEditForm(string eventId)
    {
        var ev = FindEventById(eventId);
        if (ev is null) return;
        _activeEventId = ev.Id;
        _createStart = ev.StartDate;
        _createEnd = ev.EffectiveEndDate;
        _rightPaneMode = RightPaneMode.Edit;
        BumpPanel();
        OpenRightDrawerIfCompact();
        _announcement.Value = "Editing " + ev.Title;
    }

    /// <summary>Returns the right panel back to Day Overview.</summary>
    public void BackToDayPanel()
    {
        if (_rightPaneMode == RightPaneMode.Day) return;
        _rightPaneMode = RightPaneMode.Day;
        _activeEventId = null;
        BumpPanel();
        InvalidateSurfacePaint();
    }

    /// <summary>Switches active navigation view (<c>"calendar"</c>, <c>"upcoming"</c>, <c>"invites"</c>, or <c>"person:&lt;id&gt;"</c>).</summary>
    public void SetView(string viewId)
    {
        if (string.Equals(_activeView, viewId, StringComparison.Ordinal))
        {
            if (viewId.StartsWith("person:", StringComparison.Ordinal))
            {
                viewId = "calendar";
            }
            else
            {
                return;
            }
        }

        _activeView = viewId;
        if (_rightPaneMode == RightPaneMode.Create && viewId is "upcoming" or "invites")
        {
            _rightPaneMode = RightPaneMode.Day;
        }

        _weeksDirty = true;
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();
        _announcement.Value = "Switched to " + viewId;
    }

    /// <summary>Toggles visibility of a calendar source.</summary>
    public void ToggleCalendar(string calendarId)
    {
        if (!_calendarMap.ContainsKey(calendarId)) return;
        if (!_hiddenCalendars.Remove(calendarId))
        {
            _hiddenCalendars.Add(calendarId);
        }

        _weeksDirty = true;
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();
    }

    /// <summary>Applies or clears the "Only" solo filter for a single calendar source.</summary>
    public void SoloCalendar(string calendarId)
    {
        if (!_calendarMap.ContainsKey(calendarId)) return;
        string? currentSolo = GetSoloCalendarId();
        _hiddenCalendars.Clear();

        if (!string.Equals(currentSolo, calendarId, StringComparison.Ordinal))
        {
            for (int i = 0; i < _calendars.Count; i++)
            {
                if (!string.Equals(_calendars[i].Id, calendarId, StringComparison.Ordinal))
                {
                    _hiddenCalendars.Add(_calendars[i].Id);
                }
            }
        }

        _weeksDirty = true;
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();
    }

    /// <summary>Clears all calendar visibility filters and search query.</summary>
    public void ClearFilters()
    {
        _hiddenCalendars.Clear();
        _searchQuery = "";
        _trimmedSearchQuery = "";
        _searchQueryState.Value = "";
        _weeksDirty = true;
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();
    }

    /// <summary>Updates the live search query without rebuilding the month grid.</summary>
    public void SetSearchQuery(string query)
    {
        string normalized = query ?? "";
        if (string.Equals(_searchQuery, normalized, StringComparison.Ordinal)) return;
        _searchQuery = normalized;
        _trimmedSearchQuery = normalized.Trim();
        _searchQueryState.Value = normalized;
        UpdateHeaderBindings();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();
    }

    /// <summary>Adds the next available teammate to the sidebar Team calendars list.</summary>
    public void AddNextTeammate()
    {
        for (int i = 0; i < _people.Count; i++)
        {
            var p = _people[i];
            if (string.Equals(p.Id, DefaultUserId, StringComparison.Ordinal)) continue;
            if (!_sidebarTeammates.Contains(p.Id))
            {
                _sidebarTeammates.Add(p.Id);
                BumpSidebar();
                ShowToast(new ToastData(
                    "Added " + p.Name + "'s calendar",
                    ActionLabel: "Open",
                    OnAction: () => SetView("person:" + p.Id)));
                return;
            }
        }
        ShowToast(new ToastData("Everyone on the team is already here"));
    }

    /// <summary>Blocks focus time in a free gap on <paramref name="date"/> and shows an Undo toast.</summary>
    public void QuickBlockFocusTime(DateOnly date, int startMinute, int endMinute)
    {
        int clampedEnd = Math.Min(endMinute, startMinute + 120);
        string id = "focus-" + (_nextIdSeq++).ToString(CultureInfo.InvariantCulture);
        var focusEvent = new MonthCalendarEvent(
            id,
            "Focus time",
            _calendars.Count > 0 ? _calendars[0].Id : "work",
            date,
            null,
            startMinute,
            clampedEnd,
            Notes: "Blocked from a free gap. Notifications stay quiet until it ends.");

        _events.Add(focusEvent);
        _hiddenCalendars.Remove(focusEvent.CalendarId);
        _weeksDirty = true;
        TriggerEventFlash(id);
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();

        ShowToast(new ToastData(
            "Blocked " + FormatTime12(startMinute) + " to " + FormatTime12(clampedEnd) + " for focus",
            UndoAction: () =>
            {
                _events.RemoveAll(e => string.Equals(e.Id, id, StringComparison.Ordinal));
                if (string.Equals(_activeEventId, id, StringComparison.Ordinal))
                {
                    _rightPaneMode = RightPaneMode.Day;
                    _activeEventId = null;
                }
                RefreshAllAfterEventMutation();
            }));
    }

    /// <summary>Moves an event by <paramref name="deltaDays"/> days and shows an Undo toast (0 VDOM rebuilds on MonthCalendar).</summary>
    public void MoveEventByDays(string eventId, int deltaDays)
    {
        if (deltaDays == 0) return;
        int idx = FindEventIndex(eventId);
        if (idx < 0) return;

        var original = _events[idx];
        var nextStart = original.StartDate.AddDays(deltaDays);
        DateOnly? nextEnd = original.EndDate.HasValue ? original.EndDate.Value.AddDays(deltaDays) : null;
        var updated = original with { StartDate = nextStart, EndDate = nextEnd };
        _events[idx] = updated;

        if (_rightPaneMode == RightPaneMode.Event && string.Equals(_activeEventId, eventId, StringComparison.Ordinal))
        {
            _selectedDate = nextStart;
        }

        _weeksDirty = true;
        TriggerEventFlash(eventId);
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();

        ShowToast(new ToastData(
            "Moved " + original.Title + " to " + FormatShortDate(nextStart),
            UndoAction: () =>
            {
                int restoreIdx = FindEventIndex(eventId);
                if (restoreIdx >= 0)
                {
                    _events[restoreIdx] = original;
                    if (_rightPaneMode == RightPaneMode.Event && string.Equals(_activeEventId, eventId, StringComparison.Ordinal))
                    {
                        _selectedDate = original.StartDate;
                    }
                    RefreshAllAfterEventMutation();
                }
            }));
    }

    /// <summary>Updates the current user's RSVP status for an invitation event.</summary>
    public void RespondRsvp(string eventId, MonthCalendarRsvp rsvp)
    {
        int idx = FindEventIndex(eventId);
        if (idx < 0) return;

        var original = _events[idx];
        List<MonthCalendarAttendee>? updatedAttendees = null;
        if (original.Attendees is not null)
        {
            updatedAttendees = new List<MonthCalendarAttendee>(original.Attendees.Count);
            for (int i = 0; i < original.Attendees.Count; i++)
            {
                var att = original.Attendees[i];
                updatedAttendees.Add(string.Equals(att.PersonId, DefaultUserId, StringComparison.Ordinal)
                    ? att with { Status = rsvp }
                    : att);
            }
        }

        var updated = original with { Rsvp = rsvp, Attendees = updatedAttendees ?? original.Attendees };
        _events[idx] = updated;
        _weeksDirty = true;

        string verb = rsvp switch
        {
            MonthCalendarRsvp.Yes => "Accepted",
            MonthCalendarRsvp.Maybe => "Replied maybe to",
            MonthCalendarRsvp.No => "Declined",
            _ => "Updated",
        };

        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();

        ShowToast(new ToastData(
            verb + " " + original.Title,
            UndoAction: () =>
            {
                int ri = FindEventIndex(eventId);
                if (ri >= 0)
                {
                    _events[ri] = original;
                    RefreshAllAfterEventMutation();
                }
            }));
    }

    /// <summary>Changes an event's assigned calendar source.</summary>
    public void ChangeEventCalendar(string eventId, string calendarId)
    {
        if (!_calendarMap.ContainsKey(calendarId)) return;
        int idx = FindEventIndex(eventId);
        if (idx < 0 || string.Equals(_events[idx].CalendarId, calendarId, StringComparison.Ordinal)) return;

        _events[idx] = _events[idx] with { CalendarId = calendarId };
        _hiddenCalendars.Remove(calendarId);
        RefreshAllAfterEventMutation();
    }

    /// <summary>Deletes an event and provides an Undo toast to restore it.</summary>
    public void DeleteEvent(string eventId)
    {
        int idx = FindEventIndex(eventId);
        if (idx < 0) return;

        var removed = _events[idx];
        _events.RemoveAt(idx);
        if (_rightPaneMode == RightPaneMode.Event && string.Equals(_activeEventId, eventId, StringComparison.Ordinal))
        {
            _rightPaneMode = RightPaneMode.Day;
            _activeEventId = null;
        }

        RefreshAllAfterEventMutation();

        ShowToast(new ToastData(
            "Deleted " + removed.Title,
            UndoAction: () =>
            {
                if (FindEventIndex(removed.Id) < 0)
                {
                    _events.Insert(Math.Min(idx, _events.Count), removed);
                    RefreshAllAfterEventMutation();
                }
            }));
    }

    /// <summary>Saves a newly created or edited event.</summary>
    public void SaveEvent(MonthCalendarEvent ev, bool isEdit)
    {
        if (isEdit)
        {
            int idx = FindEventIndex(ev.Id);
            if (idx >= 0) _events[idx] = ev;
            else _events.Add(ev);
        }
        else
        {
            _events.Add(ev);
        }

        _hiddenCalendars.Remove(ev.CalendarId);
        _selectedDate = ev.StartDate;
        _focusedDate = ev.StartDate;
        _activeEventId = ev.Id;
        _rightPaneMode = RightPaneMode.Event;
        _weeksDirty = true;
        TriggerEventFlash(ev.Id);
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();

        ShowToast(new ToastData(
            (isEdit ? "Updated " : "Added ") + ev.Title + " on " + FormatShortDate(ev.StartDate)));
    }

    /// <summary>Executes the active toast's Undo callback if present and clears the toast.</summary>
    public void UndoLastAction()
    {
        if (_toast?.UndoAction is { } undo)
        {
            _toast = null;
            BumpToast();
            undo();
            _announcement.Value = "Undone";
        }
    }

    /// <summary>Dismisses the active toast.</summary>
    public void DismissToast()
    {
        if (_toast is null) return;
        _toast = null;
        BumpToast();
    }

    /// <summary>Toggles the Keyboard Shortcuts dialog.</summary>
    public void SetShortcutsOpen(bool open)
    {
        if (_shortcutsOpen == open) return;
        _shortcutsOpen = open;
        BumpShortcuts();
    }

    /// <summary>Toggles Monday vs Sunday week start.</summary>
    public void ToggleMondayStart()
    {
        _mondayStart = !_mondayStart;
        _weeksDirty = true;
        BumpSidebar();
        InvalidateSurfaceLayout();
    }

    /// <summary>Toggles weekend column visibility (7-col vs 5-col).</summary>
    public void ToggleWeekends()
    {
        _showWeekends = !_showWeekends;
        _weeksDirty = true;
        BumpSidebar();
        InvalidateSurfaceLayout();
    }

    // ---- Internal hit-test & inspection helpers for fidelity tests ----

    internal bool TryGetDayCellRect(DateOnly date, out Rect rect)
    {
        for (int i = 0; i < _cellHits.Count; i++)
        {
            if (_cellHits[i].Date == date)
            {
                rect = _cellHits[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetEventChipRect(string eventId, out Rect rect)
    {
        for (int i = 0; i < _chipHits.Count; i++)
        {
            if (string.Equals(_chipHits[i].EventId, eventId, StringComparison.Ordinal))
            {
                rect = _chipHits[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetMoreButtonRect(DateOnly date, out Rect rect)
    {
        for (int i = 0; i < _moreHits.Count; i++)
        {
            if (_moreHits[i].Date == date)
            {
                rect = _moreHits[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Lifecycle & One-Time Shell Build

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _themeChangedDelegate;
        }
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _themeChangedDelegate;
        }
    }

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        // 1. Lightweight isolated sidebar leaf
        var sidebarLeaf = new SidebarLeaf
        {
            Owner = this,
            Version = _sidebarVersion,
        };

        // 2. Top bar with live UIText.Bind title/meta + isolated search leaf + nav/action buttons
        var topBar = BuildTopBar();

        // 3. Single retained DrawingSurface month grid (mounted ONCE, never rebuilt!)
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full flex-1 select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Grid,
            AriaLabel = "Monthly calendar grid",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnKeyDown = _surfaceKeyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        surface.Attributes["data-slot"] = "arc-month-calendar-grid";

        var listOverlayLeaf = new MainListOverlayLeaf
        {
            Owner = this,
            Version = _listOverlayVersion,
        };

        var mainBody = new Div
        {
            Class = "relative flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden bg-surface",
            Children = [surface, listOverlayLeaf],
        };

        var mainColumn = new Div
        {
            Class = "flex flex-col min-w-0 min-h-0 flex-1 overflow-hidden bg-surface",
            Children = [topBar, mainBody],
        };

        // 4. Docked Right Panel Stack (isolated leaf: Day Overview / Event Detail / Create-Edit Form)
        var rightPanelLeaf = new RightPanelLeaf
        {
            Owner = this,
            Version = _panelVersion,
        };

        // 5. Responsive 3-column desktop / compact container-query drawer layout
        var shellGrid = new Div
        {
            Class = "flex flex-row w-full flex-1 min-h-0 min-w-0",
            Children = [sidebarLeaf, mainColumn, rightPanelLeaf],
        };

        // 5b. Compact slide-over drawers (only mounted when open, hidden via container queries at wide sizes)
        var sidebarDrawerLeaf = new SidebarDrawerLeaf
        {
            Owner = this,
            OpenState = _sidebarDrawerOpen,
            Version = _sidebarVersion,
        };

        var rightDrawerLeaf = new RightDrawerLeaf
        {
            Owner = this,
            OpenState = _rightDrawerOpen,
            Version = _panelVersion,
        };

        // 6. Floating Undo Toast leaf + Shortcuts Dialog leaf + Live Announcer
        var toastLeaf = new ToastLeaf
        {
            Owner = this,
            Version = _toastVersion,
        };

        var shortcutsLeaf = new ShortcutsDialogLeaf
        {
            Owner = this,
            Version = _shortcutsVersion,
        };

        var announcer = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(() => _announcement.Value)],
        };
        announcer.Attributes["data-slot"] = "arc-block-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = _rootKeyDownDelegate,
            Children = [shellGrid, sidebarDrawerLeaf, rightDrawerLeaf, toastLeaf, shortcutsLeaf, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-month-calendar",
            "@container relative flex flex-col w-full h-[740px] min-w-0 overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    private Div BuildTopBar()
    {
        var sidebarToggleBtn = new UIButton
        {
            Class = "inline-flex @[820px]:hidden! size-8 shrink-0 items-center justify-center rounded-control border border-border-subtle text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleSidebarDrawer(),
            Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
        };
        sidebarToggleBtn.Attributes["type"] = "button";
        sidebarToggleBtn.Attributes["aria-label"] = "Toggle calendars sidebar";
        sidebarToggleBtn.Attributes["data-slot"] = "arc-month-sidebar-toggle";

        var titleBlock = new Div
        {
            Class = "flex items-baseline gap-2 min-w-0",
            Children =
            [
                new Span
                {
                    Class = "text-base font-semibold tracking-tight text-foreground whitespace-nowrap truncate",
                    Children = [UIText.Bind(() => _headerTitle.Value)],
                },
                new Span
                {
                    Class = "text-xs text-muted tabular-nums whitespace-nowrap shrink-0",
                    Children = [UIText.Bind(() => _headerMeta.Value)],
                },
            ],
        };

        var crumb = new Div
        {
            Class = "text-[11px] font-medium text-muted leading-none truncate",
            Children = [UIText.Bind(() => _headerBreadcrumb.Value)],
        };

        var leftGroup = new Div
        {
            Class = "flex items-center gap-2 min-w-0 shrink-0",
            Children =
            [
                sidebarToggleBtn,
                new Div
                {
                    Class = "flex flex-col gap-0.5 min-w-0",
                    Children = [crumb, titleBlock],
                },
            ],
        };

        var searchLeaf = new SearchInputLeaf
        {
            QueryState = _searchQueryState,
            OnQueryChange = SetSearchQuery,
        };

        var todayBtn = new UIButton
        {
            Class = "inline-flex h-8 shrink-0 items-center justify-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer whitespace-nowrap outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => JumpToToday(),
            Children = [new UIText("Today")],
        };
        todayBtn.Attributes["type"] = "button";
        todayBtn.Attributes["data-slot"] = "arc-month-today";

        var prevBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => PreviousMonth(),
            Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-4")],
        };
        prevBtn.Attributes["type"] = "button";
        prevBtn.Attributes["aria-label"] = "Previous month";
        prevBtn.Attributes["data-slot"] = "arc-month-prev";

        var nextBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => NextMonth(),
            Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-4")],
        };
        nextBtn.Attributes["type"] = "button";
        nextBtn.Attributes["aria-label"] = "Next month";
        nextBtn.Attributes["data-slot"] = "arc-month-next";

        var newEventBtn = new UIButton
        {
            Class = "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer whitespace-nowrap transition-opacity",
            OnClick = _ => OpenCreateForm(_selectedDate),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                new UIText("New event"),
            ],
        };
        newEventBtn.Attributes["type"] = "button";
        newEventBtn.Attributes["data-slot"] = "arc-month-new";

        var scheduleToggleBtn = new UIButton
        {
            Class = "inline-flex @[1060px]:hidden! h-8 shrink-0 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer whitespace-nowrap outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleRightDrawer(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.PanelRight, "size-3.5"),
                new Span { Class = "hidden @[480px]:inline!", Children = [new UIText("Schedule")] },
            ],
        };
        scheduleToggleBtn.Attributes["type"] = "button";
        scheduleToggleBtn.Attributes["aria-label"] = "Toggle day schedule";
        scheduleToggleBtn.Attributes["data-slot"] = "arc-month-schedule-toggle";

        var shortcutsBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] border border-border-subtle text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            OnClick = _ => SetShortcutsOpen(!_shortcutsOpen),
            Children = [new UIText("?")],
        };
        shortcutsBtn.Attributes["type"] = "button";
        shortcutsBtn.Attributes["aria-label"] = "Keyboard shortcuts";
        shortcutsBtn.Attributes["data-slot"] = "arc-month-shortcuts-btn";

        var rightControls = new Div
        {
            Class = "flex items-center gap-1.5 flex-wrap min-w-0 max-w-full",
            Children =
            [
                searchLeaf,
                todayBtn,
                new Div { Class = "inline-flex shrink-0 items-center", Children = [prevBtn, nextBtn] },
                newEventBtn,
                scheduleToggleBtn,
                shortcutsBtn,
            ],
        };

        var bar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-x-2.5 gap-y-2 border-b border-border-subtle bg-surface px-3 @[560px]:px-4! py-2.5 shrink-0 min-w-0 overflow-hidden",
            Children = [leftGroup, rightControls],
        };
        bar.Attributes["data-slot"] = "arc-month-topbar";
        return bar;
    }

    private void ToggleSidebarDrawer()
    {
        bool next = !_sidebarDrawerOpen.Peek();
        if (next && _rightDrawerOpen.Peek()) _rightDrawerOpen.Value = false;
        _sidebarDrawerOpen.Value = next;
    }

    private void ToggleRightDrawer()
    {
        bool next = !_rightDrawerOpen.Peek();
        if (next && _sidebarDrawerOpen.Peek()) _sidebarDrawerOpen.Value = false;
        _rightDrawerOpen.Value = next;
    }

    private void OpenRightDrawerIfCompact()
    {
        if (_rootRef.Current is not { } rootEl) return;
        var rect = rootEl.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = rootEl.GetBoundingClientRect();
        if (rect.IsFinite && rect.Width > 0f && rect.Width < 1060f)
        {
            if (_sidebarDrawerOpen.Peek()) _sidebarDrawerOpen.Value = false;
            if (!_rightDrawerOpen.Peek()) _rightDrawerOpen.Value = true;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        if (Today.HasValue)
        {
            _today = Today.Value;
            _visibleMonth = new DateOnly(_today.Year, _today.Month, 1);
            _selectedDate = _today;
            _focusedDate = _today;
        }
        UpdateHeaderBindings(seed: true);
        RebuildWeeksIfDirty();
    }

    private void UpdateHeaderBindings(bool seed = false)
    {
        string? teammateId = GetActiveTeammateFilter();
        string breadcrumb = _activeView switch
        {
            "upcoming" => "Schedule",
            "invites" => "Inbox",
            _ when teammateId is not null => "Team calendars / " + GetPerson(teammateId).Name,
            _ => Title,
        };
        string title = _activeView switch
        {
            "upcoming" => "Upcoming",
            "invites" => "Invitations",
            _ => _visibleMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
        };

        string meta;
        if (_activeView == "upcoming")
        {
            meta = "Next four weeks";
        }
        else if (_activeView == "invites")
        {
            int pending = CountPendingInvitations();
            meta = pending > 0
                ? pending.ToString(CultureInfo.InvariantCulture) + " waiting for a reply"
                : "All caught up";
        }
        else
        {
            var monthStart = _visibleMonth;
            var monthEnd = new DateOnly(monthStart.Year, monthStart.Month, DateTime.DaysInMonth(monthStart.Year, monthStart.Month));
            int total = 0;
            int matched = 0;
            bool hasSearch = !string.IsNullOrWhiteSpace(_searchQuery);
            for (int i = 0; i < _events.Count; i++)
            {
                var ev = _events[i];
                if (!PassesCalendarAndTeammateFilter(ev)) continue;
                if (ev.StartDate > monthEnd || ev.EffectiveEndDate < monthStart) continue;
                total++;
                if (!hasSearch || MatchesSearch(ev)) matched++;
            }
            meta = hasSearch
                ? matched.ToString(CultureInfo.InvariantCulture) + " of " + total.ToString(CultureInfo.InvariantCulture) + " match"
                : total.ToString(CultureInfo.InvariantCulture) + (total == 1 ? " event" : " events");
        }

        if (seed)
        {
            _headerBreadcrumb = new(breadcrumb);
            _headerTitle = new(title);
            _headerMeta = new(meta);
        }
        else
        {
            _headerBreadcrumb.Value = breadcrumb;
            _headerTitle.Value = title;
            _headerMeta.Value = meta;
        }
    }

    // ----------------------------------------------------------------- 60Hz Animation Loop (Zero Idle Timers)

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || Root?.Clock is not { } clock) return;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private void StopLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _frameSchedule = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasLastTickTime = false;
            return;
        }

        double dt = _hasLastTickTime
            ? Math.Clamp((clock.Now - _lastTickTime).TotalSeconds, 1.0 / 240.0, 0.05)
            : (1.0 / 60.0);
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;

        FrameTickCount++;
        bool anyMoving = false;

        // Month transition slide spring
        if (Math.Abs(_monthSlideX) > 0.15 || Math.Abs(_monthSlideVel) > 0.5)
        {
            var (nextDisp, nextVel) = SpringSolver.Evaluate(ArcMotionPresets.Snappy, _monthSlideX, _monthSlideVel, dt);
            if (Math.Abs(nextDisp) <= 0.15 && Math.Abs(nextVel) <= 0.5)
            {
                _monthSlideX = 0.0;
                _monthSlideVel = 0.0;
            }
            else
            {
                _monthSlideX = nextDisp;
                _monthSlideVel = nextVel;
                anyMoving = true;
            }
        }
        else
        {
            _monthSlideX = 0.0;
            _monthSlideVel = 0.0;
        }

        // Flash pulse on moved/created event
        if (_flashProgress > 0.005)
        {
            _flashProgress = Math.Max(0.0, _flashProgress - dt * 2.4);
            if (_flashProgress <= 0.005)
            {
                _flashProgress = 0.0;
                _flashEventId = null;
            }
            else
            {
                anyMoving = true;
            }
        }

        InvalidateSurfacePaint();

        if (anyMoving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void TriggerEventFlash(string eventId)
    {
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _flashEventId = eventId;
            _flashProgress = 1.0;
            EnsureLoop();
        }
        else
        {
            _flashEventId = null;
            _flashProgress = 0.0;
        }
    }

    // ----------------------------------------------------------------- Retained DrawingSurface Measure & Paint

    private Size MeasureGrid(DrawingSurfaceMeasureContext ctx)
    {
        RebuildWeeksIfDirty();
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 680f;
        bool dotMode = w < DotModeBreakpoint;
        int weekCount = Math.Max(4, _weeks.Count);
        float minRowH = dotMode ? 52f : 94f;
        float naturalRowH = dotMode ? 52f : 108f;
        float minH = WeekdayHeaderH + weekCount * minRowH;
        float naturalH = WeekdayHeaderH + weekCount * naturalRowH;

        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight >= minH
            ? ctx.AvailableHeight
            : naturalH;

        return new Size(w, MathF.Ceiling(h));
    }

    private void PaintGrid(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        RebuildWeeksIfDirty();

        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 20f || h <= 40f || _weeks.Count == 0) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureStaticLayouts(engine);

        bool dotMode = w < DotModeBreakpoint;
        int colCount = _weeks[0].Days.Length;
        int weekCount = _weeks.Count;
        float colW = w / colCount;
        float gridTop = bounds.Top + WeekdayHeaderH;
        float gridH = MathF.Max(1f, h - WeekdayHeaderH);
        float rowH = gridH / weekCount;

        _lastGridColW = colW;
        _lastGridRowH = rowH;
        _lastGridColCount = colCount;
        _lastGridWeekCount = weekCount;

        var paintForeground = new Paint(tokens.Foreground);
        var paintSecondary = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);
        var paintWeekendMuted = new Paint(ArcColor.WithOpacity(tokens.TextMuted, 0.78));
        var paintAccentFg = new Paint(tokens.AccentForeground);

        // 1. Weekday header bar
        dc.FillRect(new Rect(bounds.Left, bounds.Top, w, WeekdayHeaderH), tokens.Surface);
        for (int c = 0; c < colCount; c++)
        {
            int dow = (int)_weeks[0].Days[c].DayOfWeek;
            bool isWeekend = dow is 0 or 6;
            var lbl = dotMode ? _weekdayNarrowLayouts[dow]! : _weekdayShortLayouts[dow]!;
            float lx = dotMode
                ? bounds.Left + c * colW + (colW - lbl.Width) * 0.5f
                : bounds.Left + c * colW + 10f;
            float ly = bounds.Top + (WeekdayHeaderH - lbl.Height) * 0.5f;
            lbl.Paint(dc, new Point(lx, ly), isWeekend ? paintWeekendMuted : paintMuted);
        }
        dc.FillRect(new Rect(bounds.Left, gridTop - 1f, w, 1f), tokens.BorderSubtle);

        // Prepare drag/range preview spans (resolve dragged event once per paint)
        MonthCalendarEvent? draggedEv = _drag.Kind == DragKind.Move && _drag.IsActive
            ? FindEventById(_drag.EventId)
            : null;
        (DateOnly Start, DateOnly End)? dropRange = ComputeDragDropRange(draggedEv);
        (DateOnly Start, DateOnly End)? selectRange = ComputeSelectRange();
        bool hasSearch = _trimmedSearchQuery.Length > 0;

        // Fast path during active drag-to-reschedule: replay cached static grid DisplayList + floating ghost only!
        if (draggedEv is not null && Math.Abs(_monthSlideX) < 0.1)
        {
            var dragKey = new DragGridCacheKey(
                (int)MathF.Round(w * 10f),
                (int)MathF.Round(h * 10f),
                isDark,
                _weeksVersion,
                _visibleMonth.DayNumber,
                _selectedDate.DayNumber,
                _focusedDate.DayNumber,
                _surfaceFocused,
                _activeEventId,
                _rightPaneMode,
                _trimmedSearchQuery,
                draggedEv.Id,
                dropRange?.Start.DayNumber ?? -1,
                dropRange?.End.DayNumber ?? -1);
            if (_cachedDragGrid is null || _dragGridKey != dragKey)
            {
                _gridCacheDc.Reset(2048);
                RecordMonthGridBody(
                    _gridCacheDc, engine, tokens, isDark,
                    new Rect(0f, 0f, w, h),
                    dotMode, colCount, weekCount, colW, WeekdayHeaderH, gridH, rowH,
                    dropRange, selectRange, hasSearch,
                    paintForeground, paintSecondary, paintMuted, paintAccentFg,
                    recordHits: false);
                _cachedDragGrid = _gridCacheDc.Finish();
                _dragGridKey = dragKey;
            }

            dc.Save();
            dc.ClipRect(new Rect(bounds.Left, gridTop, w, gridH), antiAlias: false);
            dc.Save();
            dc.Translate(bounds.Left, bounds.Top);
            dc.DrawDisplayList(_cachedDragGrid);
            dc.Restore();
            PaintDragGhost(dc, engine, tokens, isDark, bounds, draggedEv);
            dc.Restore();
            return;
        }

        _cellHits.Clear();
        _chipHits.Clear();
        _moreHits.Clear();

        dc.Save();
        dc.ClipRect(new Rect(bounds.Left, gridTop, w, gridH), antiAlias: false);
        if (Math.Abs(_monthSlideX) > 0.1)
        {
            dc.Translate((float)_monthSlideX, 0f);
        }

        RecordMonthGridBody(
            dc, engine, tokens, isDark,
            bounds,
            dotMode, colCount, weekCount, colW, gridTop, gridH, rowH,
            dropRange, selectRange, hasSearch,
            paintForeground, paintSecondary, paintMuted, paintAccentFg,
            recordHits: true);

        // 5. Floating Drag Ghost Chip (rendered directly on DrawingSurface -> 60fps, 0 DOM rebuilds!)
        if (draggedEv is not null)
        {
            PaintDragGhost(dc, engine, tokens, isDark, bounds, draggedEv);
        }

        dc.Restore();
    }

    private void RecordMonthGridBody(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds,
        bool dotMode,
        int colCount,
        int weekCount,
        float colW,
        float gridTop,
        float gridH,
        float rowH,
        (DateOnly Start, DateOnly End)? dropRange,
        (DateOnly Start, DateOnly End)? selectRange,
        bool hasSearch,
        Paint paintForeground,
        Paint paintSecondary,
        Paint paintMuted,
        Paint paintAccentFg,
        bool recordHits)
    {
        float w = bounds.Width;
        // Compute max visible lanes per week row
        int maxLanes = dotMode ? 0 : Math.Max(1, (int)MathF.Floor((rowH - LaneTopOffset - 4f) / LaneStride));

        Color outsideBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.025 : 0.018);
        Color hoverCellBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.045 : 0.028);
        Color selectedCellBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.075 : 0.048);
        Color rangeCellBg = ArcColor.WithOpacity(tokens.Accent, isDark ? 0.16 : 0.11);
        Color chipHoverBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.08 : 0.05);
        Color chipOpenBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.12 : 0.08);

        Span<bool> colOverflows = stackalloc bool[7];
        Span<int> visiblePerDay = stackalloc int[7];
        _scratchChipDots.Clear();

        for (int r = 0; r < weekCount; r++)
        {
            var week = _weeks[r];
            float y = gridTop + r * rowH;

            // 2. Day Cells
            for (int c = 0; c < colCount; c++)
            {
                var date = week.Days[c];
                float x = bounds.Left + c * colW;
                var cellRect = new Rect(x, y, colW, rowH);
                if (recordHits)
                {
                    _cellHits.Add(new CellHit(date, new Rect(x - bounds.Left, y - bounds.Top, colW, rowH)));
                }

                bool isOutside = date.Month != _visibleMonth.Month || date.Year != _visibleMonth.Year;
                bool isToday = date == _today;
                bool isSelected = date == _selectedDate;
                bool isHovered = _hoveredCellDate == date && !_drag.IsActive;
                bool inDrop = dropRange.HasValue && date >= dropRange.Value.Start && date <= dropRange.Value.End;
                bool inRange = selectRange.HasValue && date >= selectRange.Value.Start && date <= selectRange.Value.End;

                // Background tint
                if (inDrop || inRange)
                {
                    dc.FillRect(cellRect, rangeCellBg);
                }
                else if (isSelected && !dotMode)
                {
                    dc.FillRect(cellRect, selectedCellBg);
                }
                else if (isHovered && !dotMode)
                {
                    dc.FillRect(cellRect, hoverCellBg);
                }
                else if (isOutside && !dotMode)
                {
                    dc.FillRect(cellRect, outsideBg);
                }

                // Drop target accent outline
                if (inDrop)
                {
                    dc.StrokeRoundRect(new RoundRect(new Rect(x + 1.5f, y + 1.5f, colW - 3f, rowH - 3f), 5f), tokens.Accent, s_dropBorderStroke);
                }

                // Keyboard focus ring
                if (_surfaceFocused && date == _focusedDate && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard)
                {
                    dc.StrokeRoundRect(new RoundRect(new Rect(x + 2f, y + 2f, colW - 4f, rowH - 4f), 6f), tokens.FocusRing, s_focusStroke);
                }

                var dayEvents = week.PerDay[c];
                int dayCount = dayEvents.Count;
                var dayNumLayout = (isToday || isSelected)
                    ? _dayNumMediumLayouts[date.Day]!
                    : _dayNumRegularLayouts[date.Day]!;

                if (dotMode)
                {
                    // Compact dot-mode cell: centered 30px circle + event load dots
                    float cx = x + colW * 0.5f;
                    float cy = y + 20f;
                    if (isToday)
                    {
                        dc.FillCircle(new Point(cx, cy), 14f, tokens.Accent);
                    }
                    else if (isSelected)
                    {
                        dc.FillCircle(new Point(cx, cy), 14f, chipOpenBg);
                    }

                    Paint numPaint = isToday ? paintAccentFg : isOutside ? paintMuted : paintForeground;
                    dayNumLayout.Paint(dc, new Point(cx - dayNumLayout.Width * 0.5f, cy - dayNumLayout.Height * 0.5f), numPaint);

                    if (dayCount > 0)
                    {
                        int dotCount = Math.Min(dayCount, 4);
                        float totalDotsW = dotCount * 5f + (dotCount - 1) * 2.5f;
                        float dotStartX = cx - totalDotsW * 0.5f;
                        float dotY = y + 38f;
                        for (int d = 0; d < dotCount; d++)
                        {
                            Color dotCol = ResolveCalendarColor(dayEvents[d].CalendarId, isDark, tokens);
                            dc.FillRoundRect(new RoundRect(new Rect(dotStartX + d * 7.5f, dotY, 5f, 3f), 1.5f), dotCol);
                        }
                    }
                }
                else
                {
                    // Desktop cell: top-left 24x24 day pill + top-right subtle load indicator
                    float pillX = x + 6f;
                    float pillY = y + 4f;
                    if (isToday)
                    {
                        dc.FillCircle(new Point(pillX + 12f, pillY + 12f), 12f, tokens.Accent);
                    }

                    Paint numPaint = isToday ? paintAccentFg : isOutside ? paintMuted : paintForeground;
                    dayNumLayout.Paint(
                        dc,
                        new Point(pillX + (24f - dayNumLayout.Width) * 0.5f, pillY + (24f - dayNumLayout.Height) * 0.5f),
                        numPaint);

                    // Subtle day-load bars in top-right corner when day has events
                    if (dayCount > 0 && colW >= 68f)
                    {
                        int pips = Math.Min(dayCount, 4);
                        float pipW = 4f;
                        float pipGap = 2f;
                        float totalW = pips * pipW + (pips - 1) * pipGap;
                        float px = x + colW - 8f - totalW;
                        float py = y + 14f;
                        for (int p = 0; p < pips; p++)
                        {
                            Color pipCol = ArcColor.WithOpacity(
                                ResolveCalendarColor(dayEvents[p].CalendarId, isDark, tokens),
                                isOutside ? 0.35 : 0.72);
                            dc.FillRoundRect(new RoundRect(new Rect(px + p * (pipW + pipGap), py, pipW, 3f), 1.5f), pipCol);
                        }
                    }
                }
            }

            if (dotMode) continue;

            // 3. Multi-day spanning bars & single-day timed chips (`lanes`)
            colOverflows.Clear();
            visiblePerDay.Clear();
            for (int c = 0; c < colCount; c++)
            {
                colOverflows[c] = week.PerDay[c].Count > maxLanes;
            }

            for (int s = 0; s < week.Segments.Count; s++)
            {
                var seg = week.Segments[s];
                bool anyOverflow = false;
                for (int c = seg.FromCol; c <= seg.ToCol; c++)
                {
                    if (colOverflows[c])
                    {
                        anyOverflow = true;
                        break;
                    }
                }

                int laneLimit = anyOverflow ? maxLanes - 1 : maxLanes;
                if (seg.Lane >= laneLimit) continue;

                for (int c = seg.FromCol; c <= seg.ToCol; c++) visiblePerDay[c]++;

                var ev = seg.Event;
                bool isBar = !ev.IsTimed || seg.FromCol != seg.ToCol || seg.ClipStart || seg.ClipEnd;
                bool isOpen = _rightPaneMode == RightPaneMode.Event && string.Equals(_activeEventId, ev.Id, StringComparison.Ordinal);
                bool isHovered = string.Equals(_hoveredChipEventId, ev.Id, StringComparison.Ordinal) && !_drag.IsActive;
                bool isDraggedSource = _drag.Kind == DragKind.Move && _drag.IsActive && string.Equals(_drag.EventId, ev.Id, StringComparison.Ordinal);
                bool isDimmed = hasSearch && !MatchesSearch(ev);
                bool isPending = ev.Rsvp == MonthCalendarRsvp.Pending;
                bool isDeclined = ev.Rsvp == MonthCalendarRsvp.No;
                bool isFlashing = _flashProgress > 0.01 && string.Equals(_flashEventId, ev.Id, StringComparison.Ordinal);

                float alpha = isDraggedSource ? 0.30f : isDimmed ? 0.25f : 1f;

                float marginL = seg.ClipStart ? 0f : 4f;
                float marginR = seg.ClipEnd ? 0f : 4f;
                float chipX = bounds.Left + seg.FromCol * colW + marginL;
                float chipW = MathF.Max(14f, (seg.ToCol - seg.FromCol + 1) * colW - marginL - marginR);
                float chipY = y + LaneTopOffset + seg.Lane * LaneStride;
                var chipRect = new Rect(chipX, chipY, chipW, ChipHeight);

                if (recordHits)
                {
                    _chipHits.Add(new ChipHit(
                        ev.Id,
                        week.Days[seg.FromCol],
                        new Rect(chipX - bounds.Left, chipY - bounds.Top, chipW, ChipHeight),
                        isBar));
                }

                float rL = seg.ClipStart ? 0f : 5f;
                float rR = seg.ClipEnd ? 0f : 5f;
                var chipRr = new RoundRect(chipRect, rL, rR, rR, rL);

                Color calColor = ResolveCalendarColor(ev.CalendarId, isDark, tokens);

                if (isPending)
                {
                    if (isHovered || isOpen)
                    {
                        dc.FillRoundRect(chipRr, ArcColor.WithOpacity(isOpen ? chipOpenBg : chipHoverBg, alpha));
                    }
                    dc.StrokeRoundRect(
                        new RoundRect(new Rect(chipX + 0.5f, chipY + 0.5f, chipW - 1f, ChipHeight - 1f), rL, rR, rR, rL),
                        ArcColor.WithOpacity(calColor, 0.60 * alpha),
                        s_pendingDashStroke);
                }
                else if (isBar)
                {
                    double tint = isOpen
                        ? (isDark ? 0.32 : 0.24)
                        : isHovered
                            ? (isDark ? 0.26 : 0.19)
                            : (isDark ? 0.20 : 0.13);
                    if (isFlashing) tint = Math.Min(0.42, tint + 0.15 * _flashProgress);
                    Color barBg = ArcColor.LerpOklab(tokens.Surface, calColor, tint);
                    dc.FillRoundRect(chipRr, ArcColor.WithOpacity(barBg, alpha));

                    if (!seg.ClipStart)
                    {
                        dc.FillRoundRect(
                            new RoundRect(new Rect(chipX, chipY + 2f, 2.5f, ChipHeight - 4f), 1.25f),
                            ArcColor.WithOpacity(calColor, alpha));
                    }
                }
                else if (isOpen || isHovered || isFlashing)
                {
                    Color bg = isFlashing
                        ? ArcColor.LerpOklab(tokens.Surface, calColor, 0.22 * _flashProgress)
                        : isOpen
                            ? chipOpenBg
                            : chipHoverBg;
                    dc.FillRoundRect(chipRr, ArcColor.WithOpacity(bg, alpha));
                }

                // Chip content: dot/time + truncated title
                float textX = chipX + (isBar ? 7f : 5f);
                float textRight = chipX + chipW - 5f;

                if (!isBar)
                {
                    // Collect color dot for single batched FillCircles call across entire month
                    _scratchChipDots.Add(new CircleInstance(
                        new Point(textX + 2.5f, chipY + ChipHeight * 0.5f),
                        2.5f,
                        ArcColor.WithOpacity(calColor, isPending ? 0.55 * alpha : alpha)));
                    textX += 9f;

                    if (ev.StartMinute.HasValue && textRight - textX > 48f)
                    {
                        string shortT = FormatShortTime(ev.StartMinute.Value);
                        var timeLayout = GetCachedText(engine, shortT, 11f, FontWeight.Medium, tabular: true, maxWidth: 44f, ellipsis: false);
                        Color timeColor = ArcColor.WithOpacity(calColor, alpha);
                        timeLayout.Paint(dc, new Point(textX, chipY + (ChipHeight - timeLayout.Height) * 0.5f), new Paint(timeColor));
                        textX += timeLayout.Width + 4f;
                    }
                }

                float titleAvail = textRight - textX;
                if (titleAvail > 8f)
                {
                    var titleLayout = GetCachedText(engine, ev.Title, 11.5f, isBar ? FontWeight.Medium : FontWeight.Normal, tabular: false, maxWidth: titleAvail, ellipsis: true);
                    Color titleColor = isDeclined
                        ? tokens.TextMuted
                        : isPending
                            ? tokens.TextSecondary
                            : isBar
                                ? ArcColor.LerpOklab(tokens.Foreground, calColor, isDark ? 0.35 : 0.48)
                                : tokens.Foreground;
                    titleColor = ArcColor.WithOpacity(titleColor, alpha);

                    float ty = chipY + (ChipHeight - titleLayout.Height) * 0.5f;
                    titleLayout.Paint(dc, new Point(textX, ty), new Paint(titleColor));

                    if (isDeclined)
                    {
                        float strikeY = chipY + ChipHeight * 0.5f;
                        dc.DrawLine(new Point(textX, strikeY), new Point(MathF.Min(textRight, textX + titleLayout.Width), strikeY), titleColor, s_strikeStroke);
                    }
                }
            }

            // 4. "+N more" overflow buttons
            for (int c = 0; c < colCount; c++)
            {
                int hidden = week.PerDay[c].Count - visiblePerDay[c];
                if (hidden <= 0) continue;

                var date = week.Days[c];
                float mx = bounds.Left + c * colW + 4f;
                float mw = MathF.Max(24f, colW - 8f);
                float my = y + LaneTopOffset + (maxLanes - 1) * LaneStride;
                var moreRect = new Rect(mx, my, mw, ChipHeight);

                if (recordHits)
                {
                    _moreHits.Add(new MoreHit(date, new Rect(mx - bounds.Left, my - bounds.Top, mw, ChipHeight)));
                }

                bool moreHovered = _hoveredMoreDate == date && !_drag.IsActive;
                if (moreHovered)
                {
                    dc.FillRoundRect(new RoundRect(moreRect, 5f), chipHoverBg);
                }

                var moreLayout = GetMoreLayout(engine, hidden);
                moreLayout.Paint(
                    dc,
                    new Point(mx + 6f, my + (ChipHeight - moreLayout.Height) * 0.5f),
                    moreHovered ? paintForeground : paintSecondary);
            }
        }

        // Batched single-day event indicator dots (1 command for entire month!)
        if (_scratchChipDots.Count > 0)
        {
            dc.FillCircles(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_scratchChipDots));
        }

        // Batched horizontal week dividers + vertical column separators (1 FillRects command for entire grid!)
        if (!dotMode)
        {
            int dividerCap = Math.Max(0, weekCount - 1) + Math.Max(0, colCount - 1);
            if (dividerCap > 0)
            {
                Span<Rect> dividers = stackalloc Rect[dividerCap];
                int di = 0;
                for (int r = 1; r < weekCount; r++)
                {
                    dividers[di++] = new Rect(bounds.Left, gridTop + r * rowH, w, 1f);
                }
                for (int c = 1; c < colCount; c++)
                {
                    dividers[di++] = new Rect(bounds.Left + c * colW, gridTop, 1f, gridH);
                }
                dc.FillRects(dividers[..di], tokens.BorderSubtle);
            }
        }
    }

    private void PaintDragGhost(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds,
        MonthCalendarEvent ev)
    {
        float gw = Math.Clamp(_drag.ChipWidth, 96f, 220f);
        float gh = 24f;
        float gx = bounds.Left + _drag.PointerPos.X - _drag.OffsetX;
        float gy = bounds.Top + _drag.PointerPos.Y - _drag.OffsetY;
        gx = Math.Clamp(gx, bounds.Left + 2f, bounds.Right - gw - 2f);
        gy = Math.Clamp(gy, bounds.Top + WeekdayHeaderH + 2f, bounds.Bottom - gh - 2f);

        var ghostRect = new Rect(gx, gy, gw, gh);
        bool isBar = !ev.IsTimed || ev.IsMultiDay;
        Color calColor = ResolveCalendarColor(ev.CalendarId, isDark, tokens);

        // Soft floating elevation shadow (no PushLayer/FBO)
        dc.FillRoundRect(new RoundRect(new Rect(gx - 1f, gy + 3f, gw + 2f, gh + 2f), 8f), ArcColor.WithOpacity(Color.Black, isDark ? 0.34 : 0.12));
        dc.FillRoundRect(new RoundRect(new Rect(gx, gy + 1.5f, gw, gh + 1f), 7f), ArcColor.WithOpacity(Color.Black, isDark ? 0.22 : 0.08));

        Color bg = isBar
            ? ArcColor.LerpOklab(tokens.SurfaceRaised, calColor, isDark ? 0.32 : 0.24)
            : tokens.SurfaceRaised;
        var rr = new RoundRect(ghostRect, 6f);
        dc.FillRoundRect(rr, bg);
        dc.StrokeRoundRect(rr, isBar ? ArcColor.WithOpacity(calColor, 0.5) : tokens.BorderStrong, s_ghostBorderStroke);

        float tx = gx + 8f;
        float tr = gx + gw - 7f;
        if (!isBar)
        {
            dc.FillCircle(new Point(tx + 2.5f, gy + gh * 0.5f), 2.5f, calColor);
            tx += 9f;
            if (ev.StartMinute.HasValue && tr - tx > 48f)
            {
                var tLayout = GetCachedText(engine, FormatShortTime(ev.StartMinute.Value), 11.5f, FontWeight.Medium, tabular: true, maxWidth: 44f, ellipsis: false);
                tLayout.Paint(dc, new Point(tx, gy + (gh - tLayout.Height) * 0.5f), new Paint(calColor));
                tx += tLayout.Width + 4f;
            }
        }

        if (tr - tx > 10f)
        {
            var titleLayout = GetCachedText(engine, ev.Title, 12f, FontWeight.Medium, tabular: false, maxWidth: tr - tx, ellipsis: true);
            Color fg = isBar ? ArcColor.LerpOklab(tokens.Foreground, calColor, isDark ? 0.32 : 0.45) : tokens.Foreground;
            titleLayout.Paint(dc, new Point(tx, gy + (gh - titleLayout.Height) * 0.5f), new Paint(fg));
        }
    }

    // ----------------------------------------------------------------- Pointer & Keyboard Input on DrawingSurface

    private bool TryToSurfaceLocal(Point clientPos, out Point localPos)
    {
        if (_surfaceRef.Current is not { } el)
        {
            localPos = default;
            return false;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite) rect = el.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            localPos = default;
            return false;
        }
        localPos = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        if (!TryToSurfaceLocal(e.Position, out var pt)) return;

        // 1. "+N more" button hit
        for (int i = 0; i < _moreHits.Count; i++)
        {
            if (_moreHits[i].Rect.Contains(pt))
            {
                SelectDate(_moreHits[i].Date);
                return;
            }
        }

        DateOnly? cellDate = HitTestCell(pt);
        if (!cellDate.HasValue) return;

        // 2. Event chip hit -> start potential drag-to-reschedule
        for (int i = _chipHits.Count - 1; i >= 0; i--)
        {
            if (_chipHits[i].Rect.Contains(pt))
            {
                var chip = _chipHits[i];
                _drag = new DragState
                {
                    Kind = DragKind.Move,
                    EventId = chip.EventId,
                    OriginDate = cellDate.Value,
                    OverDate = cellDate.Value,
                    StartPos = pt,
                    PointerPos = pt,
                    OffsetX = pt.X - chip.Rect.X,
                    OffsetY = pt.Y - chip.Rect.Y,
                    ChipWidth = chip.Rect.Width,
                    IsActive = false,
                    PointerId = e.PointerId,
                };
                _surfaceRef.Current?.SetPointerCapture(e.PointerId);
                return;
            }
        }

        // 3. Empty day cell hit -> start single-day click or multi-day range drag
        _drag = new DragState
        {
            Kind = DragKind.Range,
            AnchorDate = cellDate.Value,
            CurrentDate = cellDate.Value,
            StartPos = pt,
            PointerPos = pt,
            IsActive = false,
            PointerId = e.PointerId,
        };
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToSurfaceLocal(e.Position, out var pt)) return;

        if (_drag.Kind == DragKind.Move)
        {
            float dx = pt.X - _drag.StartPos.X;
            float dy = pt.Y - _drag.StartPos.Y;
            if (!_drag.IsActive && MathF.Sqrt(dx * dx + dy * dy) > DragActivationDistance)
            {
                _drag.IsActive = true;
                SetSurfaceCursor("grabbing");
            }

            _drag.PointerPos = pt;
            if (_drag.IsActive)
            {
                var over = HitTestCell(pt);
                if (over.HasValue) _drag.OverDate = over.Value;
                InvalidateSurfacePaint();
            }
            return;
        }

        if (_drag.Kind == DragKind.Range)
        {
            var over = HitTestCell(pt);
            if (over.HasValue && over.Value != _drag.CurrentDate)
            {
                _drag.CurrentDate = over.Value;
                _drag.IsActive = _drag.CurrentDate != _drag.AnchorDate;
                InvalidateSurfacePaint();
            }
            return;
        }

        // Idle hover hit-testing (zero VDOM rebuilds!)
        DateOnly? prevCell = _hoveredCellDate;
        string? prevChip = _hoveredChipEventId;
        DateOnly? prevMore = _hoveredMoreDate;

        _hoveredMoreDate = null;
        _hoveredChipEventId = null;
        _hoveredCellDate = HitTestCell(pt);

        for (int i = 0; i < _moreHits.Count; i++)
        {
            if (_moreHits[i].Rect.Contains(pt))
            {
                _hoveredMoreDate = _moreHits[i].Date;
                break;
            }
        }

        if (!_hoveredMoreDate.HasValue)
        {
            for (int i = _chipHits.Count - 1; i >= 0; i--)
            {
                if (_chipHits[i].Rect.Contains(pt))
                {
                    _hoveredChipEventId = _chipHits[i].EventId;
                    break;
                }
            }
        }

        bool pointerCursor = _hoveredMoreDate.HasValue || _hoveredChipEventId is not null;
        SetSurfaceCursor(pointerCursor ? "pointer" : "default");

        if (prevCell != _hoveredCellDate || !string.Equals(prevChip, _hoveredChipEventId, StringComparison.Ordinal) || prevMore != _hoveredMoreDate)
        {
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_drag.Kind == DragKind.None) return;

        var finished = _drag;
        _drag = default;
        _surfaceRef.Current?.ReleasePointerCapture(finished.PointerId);
        SetSurfaceCursor("default");

        if (finished.Kind == DragKind.Move)
        {
            if (finished.IsActive)
            {
                int delta = finished.OverDate.DayNumber - finished.OriginDate.DayNumber;
                if (delta != 0 && !string.IsNullOrEmpty(finished.EventId))
                {
                    MoveEventByDays(finished.EventId, delta);
                }
                else
                {
                    InvalidateSurfacePaint();
                }
            }
            else if (!string.IsNullOrEmpty(finished.EventId))
            {
                OpenEvent(finished.EventId, finished.OriginDate);
            }
            return;
        }

        if (finished.Kind == DragKind.Range)
        {
            var a = finished.AnchorDate;
            var b = finished.CurrentDate;
            if (a == b)
            {
                SelectDate(a);
            }
            else
            {
                OpenCreateForm(a < b ? a : b, a < b ? b : a);
            }
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_drag.Kind == DragKind.None) return;
        long pid = _drag.PointerId;
        _drag = default;
        _surfaceRef.Current?.ReleasePointerCapture(pid);
        SetSurfaceCursor("default");
        InvalidateSurfacePaint();
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_drag.Kind != DragKind.None) return;
        if (_hoveredCellDate is null && _hoveredChipEventId is null && _hoveredMoreDate is null) return;
        _hoveredCellDate = null;
        _hoveredChipEventId = null;
        _hoveredMoreDate = null;
        SetSurfaceCursor("default");
        InvalidateSurfacePaint();
    }

    private void SetSurfaceCursor(string cursor)
    {
        if (string.Equals(_lastCursor, cursor, StringComparison.Ordinal)) return;
        _lastCursor = cursor;
        _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
    }

    private void HandleSurfaceFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        InvalidateSurfacePaint();
    }

    private void HandleSurfaceBlur(FocusEvent e)
    {
        _surfaceFocused = false;
        InvalidateSurfacePaint();
    }

    private void HandleSurfaceKeyDown(KeyEvent e)
    {
        BlockFocusModality.MarkKeyboard();
        bool alt = (e.Modifiers & KeyModifiers.Alt) != 0;

        if (alt && _rightPaneMode == RightPaneMode.Event && _activeEventId is not null)
        {
            int delta = e.Key switch
            {
                "ArrowLeft" => -1,
                "ArrowRight" => 1,
                "ArrowUp" => -7,
                "ArrowDown" => 7,
                _ => 0,
            };
            if (delta != 0)
            {
                e.PreventDefault();
                MoveEventByDays(_activeEventId, delta);
                var ev = FindEventById(_activeEventId);
                if (ev is not null && (ev.StartDate.Month != _visibleMonth.Month || ev.StartDate.Year != _visibleMonth.Year))
                {
                    GoToMonth(new DateOnly(ev.StartDate.Year, ev.StartDate.Month, 1), delta > 0 ? 1 : -1);
                }
                return;
            }
        }

        if ((e.Key is "Delete" or "Backspace") && _rightPaneMode == RightPaneMode.Event && _activeEventId is not null)
        {
            e.PreventDefault();
            DeleteEvent(_activeEventId);
            return;
        }

        int move = e.Key switch
        {
            "ArrowLeft" => -1,
            "ArrowRight" => 1,
            "ArrowUp" => -7,
            "ArrowDown" => 7,
            _ => 0,
        };

        if (move != 0)
        {
            e.PreventDefault();
            var next = _focusedDate.AddDays(move);
            if (!_showWeekends)
            {
                int step = move > 0 ? 1 : -1;
                while (next.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                {
                    next = next.AddDays(step);
                }
            }
            _focusedDate = next;
            _surfaceFocused = true;

            var m = new DateOnly(next.Year, next.Month, 1);
            if (m != _visibleMonth)
            {
                GoToMonth(m, move > 0 ? 1 : -1);
            }
            else
            {
                InvalidateSurfacePaint();
            }
            return;
        }

        if (e.Key is "Enter" or " ")
        {
            e.PreventDefault();
            SelectDate(_focusedDate);
            return;
        }

        if (e.Key is "PageUp" or "PageDown")
        {
            e.PreventDefault();
            int dir = e.Key == "PageDown" ? 1 : -1;
            var nextMonth = _visibleMonth.AddMonths(dir);
            int maxDay = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
            _focusedDate = new DateOnly(nextMonth.Year, nextMonth.Month, Math.Min(_focusedDate.Day, maxDay));
            GoToMonth(nextMonth, dir);
        }
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) != 0) return;
        if (e.Target is { } target && (string.Equals(target.Tag, "input", StringComparison.OrdinalIgnoreCase) || string.Equals(target.Tag, "textarea", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (e.Key == "Escape")
        {
            if (_shortcutsOpen)
            {
                e.PreventDefault();
                SetShortcutsOpen(false);
            }
            else if (_sidebarDrawerOpen.Peek())
            {
                e.PreventDefault();
                _sidebarDrawerOpen.Value = false;
            }
            else if (_rightPaneMode != RightPaneMode.Day)
            {
                e.PreventDefault();
                BackToDayPanel();
            }
            else if (_rightDrawerOpen.Peek())
            {
                e.PreventDefault();
                _rightDrawerOpen.Value = false;
            }
            return;
        }

        if (e.Key is "t" or "T")
        {
            e.PreventDefault();
            JumpToToday();
        }
        else if (e.Key is "n" or "N")
        {
            e.PreventDefault();
            OpenCreateForm(_selectedDate);
        }
        else if (e.Key == "?")
        {
            e.PreventDefault();
            SetShortcutsOpen(!_shortcutsOpen);
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        InvalidateSurfacePaint();
        BumpSidebar();
        BumpPanel();
        BumpListOverlay();
    }

    // ----------------------------------------------------------------- Week Grid & Lane Packing Math

    private void RebuildWeeksIfDirty()
    {
        if (!_weeksDirty) return;
        _weeksDirty = false;
        _weeksVersion++;
        _weeks.Clear();

        var firstOfMonth = _visibleMonth;
        int startDow = _mondayStart ? 1 : 0;
        int offset = ((int)firstOfMonth.DayOfWeek - startDow + 7) % 7;
        var gridStart = firstOfMonth.AddDays(-offset);
        int daysInMonth = DateTime.DaysInMonth(firstOfMonth.Year, firstOfMonth.Month);
        int weekCount = (int)Math.Ceiling((offset + daysInMonth) / 7.0);

        var visibleEvents = _scratchVisibleEvents;
        visibleEvents.Clear();
        for (int i = 0; i < _events.Count; i++)
        {
            if (PassesCalendarAndTeammateFilter(_events[i]))
            {
                visibleEvents.Add(_events[i]);
            }
        }

        var rawSegs = _scratchRawSegs;
        var laneOccupancy = _scratchLaneOccupancy;

        for (int w = 0; w < weekCount; w++)
        {
            DateOnly[] days;
            if (_showWeekends)
            {
                days = new DateOnly[7];
                for (int d = 0; d < 7; d++) days[d] = gridStart.AddDays(w * 7 + d);
            }
            else
            {
                days = new DateOnly[5];
                int idx = 0;
                for (int d = 0; d < 7 && idx < 5; d++)
                {
                    var cur = gridStart.AddDays(w * 7 + d);
                    if (cur.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
                    {
                        days[idx++] = cur;
                    }
                }
            }

            var weekStart = days[0];
            var weekEnd = days[^1];

            rawSegs.Clear();
            for (int i = 0; i < visibleEvents.Count; i++)
            {
                var ev = visibleEvents[i];
                if (ev.StartDate > weekEnd || ev.EffectiveEndDate < weekStart) continue;

                int from = -1;
                int to = -1;
                for (int c = 0; c < days.Length; c++)
                {
                    if (days[c] >= ev.StartDate && from < 0) from = c;
                    if (days[c] <= ev.EffectiveEndDate) to = c;
                }
                if (from >= 0 && to >= from)
                {
                    rawSegs.Add((ev, from, to));
                }
            }

            rawSegs.Sort((a, b) =>
            {
                int cmp = a.From.CompareTo(b.From);
                if (cmp != 0) return cmp;
                cmp = (b.To - b.From).CompareTo(a.To - a.From);
                if (cmp != 0) return cmp;
                return CompareEvents(a.Ev, b.Ev);
            });

            for (int l = 0; l < laneOccupancy.Count; l++)
            {
                if (laneOccupancy[l].Length < days.Length)
                {
                    laneOccupancy[l] = new bool[days.Length];
                }
                else
                {
                    Array.Clear(laneOccupancy[l], 0, days.Length);
                }
            }

            var segments = new List<WeekSegment>(rawSegs.Count);
            for (int i = 0; i < rawSegs.Count; i++)
            {
                var (ev, from, to) = rawSegs[i];
                int lane = 0;
                while (true)
                {
                    while (lane >= laneOccupancy.Count) laneOccupancy.Add(new bool[days.Length]);
                    bool occupied = false;
                    var occRow = laneOccupancy[lane];
                    for (int c = from; c <= to; c++)
                    {
                        if (occRow[c]) { occupied = true; break; }
                    }
                    if (!occupied) break;
                    lane++;
                }

                var targetRow = laneOccupancy[lane];
                for (int c = from; c <= to; c++) targetRow[c] = true;

                segments.Add(new WeekSegment(
                    ev,
                    lane,
                    from,
                    to,
                    ClipStart: ev.StartDate < days[from],
                    ClipEnd: ev.EffectiveEndDate > days[to]));
            }

            var perDay = new List<MonthCalendarEvent>[days.Length];
            for (int c = 0; c < days.Length; c++)
            {
                var list = new List<MonthCalendarEvent>();
                for (int s = 0; s < segments.Count; s++)
                {
                    if (segments[s].FromCol <= c && segments[s].ToCol >= c)
                    {
                        list.Add(segments[s].Event);
                    }
                }
                list.Sort(CompareEvents);
                perDay[c] = list;
            }

            _weeks.Add(new WeekRowData(days, segments, perDay));
        }
    }

    private DateOnly? HitTestCell(Point localPt)
    {
        if (_lastGridColW > 0f && _lastGridRowH > 0f && _lastGridColCount > 0 && _lastGridWeekCount > 0)
        {
            if (localPt.Y < WeekdayHeaderH || localPt.X < 0f) return null;
            int col = (int)MathF.Floor(localPt.X / _lastGridColW);
            int row = (int)MathF.Floor((localPt.Y - WeekdayHeaderH) / _lastGridRowH);
            if (col >= 0 && col < _lastGridColCount && row >= 0 && row < _lastGridWeekCount && row < _weeks.Count)
            {
                var days = _weeks[row].Days;
                if (col < days.Length) return days[col];
            }
            return null;
        }

        for (int i = 0; i < _cellHits.Count; i++)
        {
            if (_cellHits[i].Rect.Contains(localPt))
            {
                return _cellHits[i].Date;
            }
        }
        return null;
    }

    private (DateOnly Start, DateOnly End)? ComputeDragDropRange(MonthCalendarEvent? ev)
    {
        if (_drag.Kind != DragKind.Move || !_drag.IsActive || ev is null) return null;
        int delta = _drag.OverDate.DayNumber - _drag.OriginDate.DayNumber;
        var start = ev.StartDate.AddDays(delta);
        int span = ev.EffectiveEndDate.DayNumber - ev.StartDate.DayNumber;
        return (start, start.AddDays(span));
    }

    private (DateOnly Start, DateOnly End)? ComputeSelectRange()
    {
        if (_drag.Kind == DragKind.Range && _drag.IsActive)
        {
            return _drag.AnchorDate <= _drag.CurrentDate
                ? (_drag.AnchorDate, _drag.CurrentDate)
                : (_drag.CurrentDate, _drag.AnchorDate);
        }
        if (_rightPaneMode == RightPaneMode.Create)
        {
            return (_createStart, _createEnd);
        }
        return null;
    }

    // ----------------------------------------------------------------- Filtering, Formatting & Color Helpers

    private bool PassesCalendarAndTeammateFilter(MonthCalendarEvent ev)
    {
        if (_hiddenCalendars.Contains(ev.CalendarId)) return false;
        string? teammate = GetActiveTeammateFilter();
        if (teammate is not null)
        {
            if (ev.Attendees is null) return false;
            bool found = false;
            for (int i = 0; i < ev.Attendees.Count; i++)
            {
                if (string.Equals(ev.Attendees[i].PersonId, teammate, StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }
            if (!found) return false;
        }
        return true;
    }

    private bool MatchesSearch(MonthCalendarEvent ev)
    {
        string q = _trimmedSearchQuery;
        if (q.Length == 0) return true;
        if (ev.Title.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (ev.Location is not null && ev.Location.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (ev.Notes is not null && ev.Notes.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (_calendarMap.TryGetValue(ev.CalendarId, out var cal) && cal.Name.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private string? GetActiveTeammateFilter()
        => _activeView.StartsWith("person:", StringComparison.Ordinal) ? _activeView.Substring(7) : null;

    private string? GetSoloCalendarId()
    {
        if (_calendars.Count <= 1 || _hiddenCalendars.Count != _calendars.Count - 1) return null;
        for (int i = 0; i < _calendars.Count; i++)
        {
            if (!_hiddenCalendars.Contains(_calendars[i].Id)) return _calendars[i].Id;
        }
        return null;
    }

    private int CountPendingInvitations()
    {
        int count = 0;
        for (int i = 0; i < _events.Count; i++)
        {
            if (_events[i].Rsvp == MonthCalendarRsvp.Pending) count++;
        }
        return count;
    }

    private int CountEventsInVisibleMonthForCalendar(string calendarId)
    {
        var monthStart = _visibleMonth;
        var monthEnd = new DateOnly(monthStart.Year, monthStart.Month, DateTime.DaysInMonth(monthStart.Year, monthStart.Month));
        string? teammate = GetActiveTeammateFilter();
        int count = 0;
        for (int i = 0; i < _events.Count; i++)
        {
            var ev = _events[i];
            if (!string.Equals(ev.CalendarId, calendarId, StringComparison.Ordinal)) continue;
            if (ev.StartDate > monthEnd || ev.EffectiveEndDate < monthStart) continue;
            if (teammate is not null)
            {
                var attendees = ev.Attendees;
                if (attendees is null) continue;
                bool hasTeammate = false;
                for (int a = 0; a < attendees.Count; a++)
                {
                    if (string.Equals(attendees[a].PersonId, teammate, StringComparison.Ordinal))
                    {
                        hasTeammate = true;
                        break;
                    }
                }
                if (!hasTeammate) continue;
            }
            count++;
        }
        return count;
    }

    private List<MonthCalendarEvent> GetVisibleDayEvents(DateOnly day)
    {
        var list = new List<MonthCalendarEvent>();
        for (int i = 0; i < _events.Count; i++)
        {
            var ev = _events[i];
            if (ev.OccursOn(day) && PassesCalendarAndTeammateFilter(ev))
            {
                list.Add(ev);
            }
        }
        list.Sort(CompareEvents);
        return list;
    }

    private MonthCalendarEvent? FindEventById(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        int idx = FindEventIndex(id);
        return idx >= 0 ? _events[idx] : null;
    }

    private int FindEventIndex(string id)
    {
        for (int i = 0; i < _events.Count; i++)
        {
            if (string.Equals(_events[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private MonthCalendarPerson GetPerson(string id)
    {
        if (_personMap.TryGetValue(id, out var p)) return p;
        return new MonthCalendarPerson(id, id, "Teammate", id + "@copperline.studio");
    }

    private Color ResolveCalendarColor(string calendarId, bool isDark, ArcDesignTokens tokens)
    {
        if (_calendarColorCache.TryGetValue(calendarId, out var pair))
        {
            return isDark ? pair.Dark : pair.Light;
        }
        if (_calendarMap.TryGetValue(calendarId, out var cal))
        {
            var light = Oklch.ToColor(cal.LightL, cal.LightChroma, cal.Hue);
            var dark = Oklch.ToColor(cal.DarkL, cal.DarkChroma, cal.Hue);
            _calendarColorCache[calendarId] = (light, dark);
            return isDark ? dark : light;
        }
        return tokens.TextMuted;
    }

    private string ResolveCalendarHex(string calendarId)
    {
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        return Oklch.ToCssHex(ResolveCalendarColor(calendarId, isDark, ArcThemeManager.PeekTokens()));
    }

    private static int CompareEvents(MonthCalendarEvent a, MonthCalendarEvent b)
    {
        int cmp = a.StartDate.CompareTo(b.StartDate);
        if (cmp != 0) return cmp;
        int spanA = a.EffectiveEndDate.DayNumber - a.StartDate.DayNumber;
        int spanB = b.EffectiveEndDate.DayNumber - b.StartDate.DayNumber;
        cmp = spanB.CompareTo(spanA);
        if (cmp != 0) return cmp;
        cmp = a.IsTimed.CompareTo(b.IsTimed);
        if (cmp != 0) return cmp;
        cmp = (a.StartMinute ?? -1).CompareTo(b.StartMinute ?? -1);
        if (cmp != 0) return cmp;
        return string.Compare(a.Title, b.Title, StringComparison.Ordinal);
    }

    private void RefreshAllAfterEventMutation()
    {
        _weeksDirty = true;
        UpdateHeaderBindings();
        BumpSidebar();
        BumpListOverlay();
        BumpPanel();
        InvalidateSurfacePaint();
    }

    private void ShowToast(ToastData data)
    {
        _toast = data;
        _announcement.Value = data.Message;
        BumpToast();
    }

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpListOverlay() => _listOverlayVersion.Value = _listOverlayVersion.Peek() + 1;
    private void BumpPanel() => _panelVersion.Value = _panelVersion.Peek() + 1;
    private void BumpToast() => _toastVersion.Value = _toastVersion.Peek() + 1;
    private void BumpShortcuts() => _shortcutsVersion.Value = _shortcutsVersion.Peek() + 1;

    private void InvalidateSurfacePaint()
        => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
            dse.InvalidatePaint();
        }
    }

    // ----------------------------------------------------------------- Cached TextLayout Helpers

    private void EnsureStaticLayouts(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            Array.Clear(_weekdayShortLayouts);
            Array.Clear(_weekdayNarrowLayouts);
            Array.Clear(_dayNumRegularLayouts);
            Array.Clear(_dayNumMediumLayouts);
            Array.Clear(_moreLayouts);
            _dynamicTextCache.Clear();
        }

        if (_weekdayShortLayouts[0] is null)
        {
            for (int i = 0; i < 7; i++)
            {
                _weekdayShortLayouts[i] = CreateLayout(engine, s_weekdayShort[i], 12f, FontWeight.Medium, tabular: false, maxWidth: 48f);
                _weekdayNarrowLayouts[i] = CreateLayout(engine, s_weekdayNarrow[i], 12f, FontWeight.Medium, tabular: false, maxWidth: 24f);
            }
            for (int d = 1; d <= 31; d++)
            {
                string ds = d.ToString(CultureInfo.InvariantCulture);
                _dayNumRegularLayouts[d] = CreateLayout(engine, ds, 12f, FontWeight.Normal, tabular: true, maxWidth: 28f);
                _dayNumMediumLayouts[d] = CreateLayout(engine, ds, 12f, FontWeight.SemiBold, tabular: true, maxWidth: 28f);
            }
        }
    }

    private TextLayout GetMoreLayout(TextEngine engine, int hiddenCount)
    {
        if (hiddenCount > 0 && hiddenCount < _moreLayouts.Length)
        {
            return _moreLayouts[hiddenCount] ??= CreateLayout(
                engine,
                "+" + hiddenCount.ToString(CultureInfo.InvariantCulture) + " more",
                11.5f,
                FontWeight.Medium,
                tabular: true,
                maxWidth: 80f);
        }
        return GetCachedText(engine, "+" + hiddenCount.ToString(CultureInfo.InvariantCulture) + " more", 11.5f, FontWeight.Medium, tabular: true, maxWidth: 80f, ellipsis: false);
    }

    private TextLayout GetCachedText(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis)
    {
        int widthBucket = (int)MathF.Floor(maxWidth / 4f) * 4;
        var key = new TextCacheKey(text, widthBucket, (int)(fontSize * 10f), weight, tabular, ellipsis);
        if (_dynamicTextCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_dynamicTextCache.Count > 320)
        {
            _dynamicTextCache.Clear();
        }
        var layout = CreateLayout(engine, text, fontSize, weight, tabular, MathF.Max(12f, maxWidth), ellipsis);
        _dynamicTextCache[key] = layout;
        return layout;
    }

    private static TextLayout CreateLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis = false)
    {
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
            },
            MaxLines = 1,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        return engine.CreateLayout(text, para, MathF.Max(16f, maxWidth));
    }

    // ----------------------------------------------------------------- InvariantCulture Formatting Helpers

    /// <summary>Formats minute-of-day as compact grid time (e.g. <c>9:30a</c>, <c>2p</c>, <c>12p</c>).</summary>
    public static string FormatShortTime(int minuteOfDay)
    {
        int clamped = Math.Clamp(minuteOfDay, 0, 1439);
        if (s_shortTimeCache[clamped] is { } cached) return cached;

        int h24 = clamped / 60;
        int m = clamped % 60;
        string suffix = h24 >= 12 ? "p" : "a";
        int h12 = h24 % 12;
        if (h12 == 0) h12 = 12;
        string formatted = m == 0
            ? h12.ToString(CultureInfo.InvariantCulture) + suffix
            : h12.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + suffix;
        s_shortTimeCache[clamped] = formatted;
        return formatted;
    }

    /// <summary>Formats minute-of-day in 12-hour format (e.g. <c>9:30 AM</c>, <c>2:00 PM</c>).</summary>
    public static string FormatTime12(int minuteOfDay)
    {
        int clamped = Math.Clamp(minuteOfDay, 0, 1439);
        int h24 = clamped / 60;
        int m = clamped % 60;
        string suffix = h24 >= 12 ? " PM" : " AM";
        int h12 = h24 % 12;
        if (h12 == 0) h12 = 12;
        return h12.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + suffix;
    }

    /// <summary>Formats minute-of-day as 24-hour <c>HH:mm</c>.</summary>
    public static string FormatTime24(int minuteOfDay)
    {
        int clamped = Math.Clamp(minuteOfDay, 0, 1439);
        return (clamped / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (clamped % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>Parses a <c>HH:mm</c> string to minute-of-day.</summary>
    public static bool TryParseTime24(string? text, out int minutes)
    {
        minutes = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Trim().Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int h)) return false;
        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int m)) return false;
        if (h < 0 || h > 23 || m < 0 || m > 59) return false;
        minutes = h * 60 + m;
        return true;
    }

    /// <summary>Formats duration in minutes (e.g. <c>1h 30m</c>, <c>2h</c>, <c>45m</c>).</summary>
    public static string FormatDuration(int minutes)
    {
        if (minutes <= 0) return "0m";
        int h = minutes / 60;
        int m = minutes % 60;
        if (h > 0 && m > 0) return h.ToString(CultureInfo.InvariantCulture) + "h " + m.ToString(CultureInfo.InvariantCulture) + "m";
        if (h > 0) return h.ToString(CultureInfo.InvariantCulture) + "h";
        return m.ToString(CultureInfo.InvariantCulture) + "m";
    }

    private static string FormatLongDate(DateOnly d) => d.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);
    private static string FormatShortDate(DateOnly d) => d.ToString("ddd, MMM d", CultureInfo.InvariantCulture);
    private static string FormatDayMonth(DateOnly d) => d.ToString("MMM d", CultureInfo.InvariantCulture);

    private static string FormatEventSpan(MonthCalendarEvent ev)
    {
        string datePart = ev.IsMultiDay
            ? FormatDayMonth(ev.StartDate) + " to " + FormatDayMonth(ev.EffectiveEndDate)
            : FormatShortDate(ev.StartDate);
        return ev.StartMinute.HasValue
            ? datePart + ", " + FormatTime12(ev.StartMinute.Value) + " to " + FormatTime12(ev.EffectiveEndMinute)
            : datePart + ", all day";
    }

    private static string FormatRsvpLabel(MonthCalendarRsvp rsvp) => rsvp switch
    {
        MonthCalendarRsvp.Yes => "Going",
        MonthCalendarRsvp.Maybe => "Maybe",
        MonthCalendarRsvp.No => "Declined",
        MonthCalendarRsvp.Pending => "Awaiting reply",
        _ => "",
    };

    private static string ProviderLabel(string provider)
        => string.Equals(provider, "zoom", StringComparison.OrdinalIgnoreCase) ? "Zoom" : "Google Meet";

    // ----------------------------------------------------------------- Free Gaps Computation (Matches Official 09:00..18:00, >= 60m)

    private static List<(int From, int To)> ComputeFreeGaps(List<MonthCalendarEvent> timedEvents)
    {
        const int dayStart = 9 * 60;  // 540
        const int dayEnd = 18 * 60;   // 1080
        var gaps = new List<(int From, int To)>();
        int cursor = dayStart;

        for (int i = 0; i < timedEvents.Count; i++)
        {
            var ev = timedEvents[i];
            if (!ev.StartMinute.HasValue || ev.Rsvp == MonthCalendarRsvp.No) continue;
            int s = ev.StartMinute.Value;
            int e = ev.EffectiveEndMinute;
            if (s - cursor >= 60 && s <= dayEnd)
            {
                gaps.Add((cursor, Math.Min(s, dayEnd)));
            }
            if (e > cursor) cursor = e;
        }

        if (dayEnd - cursor >= 60)
        {
            gaps.Add((cursor, dayEnd));
        }

        return gaps;
    }

    // ----------------------------------------------------------------- Official 48-Event Dataset

    private static List<MonthCalendarEvent> CreateDefaultEvents()
    {
        static MonthCalendarVideo Zoom(string id) => new("zoom", "https://zoom.us/j/" + id);
        static MonthCalendarVideo Meet(string id) => new("meet", "https://meet.google.com/" + id);

        static MonthCalendarAttendee[] Guests(string[] ids, Dictionary<string, MonthCalendarRsvp>? overrides = null)
        {
            var arr = new MonthCalendarAttendee[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                var status = overrides is not null && overrides.TryGetValue(ids[i], out var ov) ? ov : MonthCalendarRsvp.Yes;
                arr[i] = new MonthCalendarAttendee(ids[i], status);
            }
            return arr;
        }

        static int T(int h, int m) => h * 60 + m;

        string[] coreTeam = ["emma-collins", "marcus-johnson", "olivia-bennett", "daniel-kim", "chloe-nguyen"];

        return
        [
            new("e01", "Q4 roadmap review", "work", new(2026, 10, 27), null, T(10, 0), T(11, 30), OrganizerId: "nathan-cole", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["nathan-cole", "emma-collins", "jasmine-brooks", "marcus-johnson"]), Video: Zoom("84213397561")),
            new("e02", "Retro", "work", new(2026, 10, 30), null, T(16, 0), T(16, 45), OrganizerId: "emma-collins", Attendees: Guests(coreTeam), Video: Meet("kfz-qwrt-mbx")),
            new("e03", "Halloween", "holidays", new(2026, 10, 31)),
            new("e04", "Clocks go back", "holidays", new(2026, 11, 1), Notes: "Daylight saving time ends in the US. Zurich changed on October 25."),
            new("e05", "Sprint planning", "work", new(2026, 11, 2), null, T(9, 30), T(10, 15), OrganizerId: "emma-collins", Attendees: Guests(coreTeam), Video: Meet("kfz-qwrt-mbx")),
            new("e06", "Design review: billing", "work", new(2026, 11, 3), null, T(11, 0), T(12, 0), OrganizerId: "jasmine-brooks", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["jasmine-brooks", "emma-collins", "marcus-johnson"]), Video: Zoom("85509124470")),
            new("e07", "Run club", "personal", new(2026, 11, 4), null, T(7, 0), T(8, 0), Location: "Lake promenade, Tiefenbrunnen"),
            new("e08", "Customer call: Lumen Health", "work", new(2026, 11, 4), null, T(14, 0), T(14, 45), OrganizerId: "olivia-bennett", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["olivia-bennett", "emma-collins", "sofia-ramirez"]), Video: Zoom("86120934412")),
            new("e09", "Pricing page freeze", "launch", new(2026, 11, 5), Notes: "No copy or price changes after today without Ava's sign off."),
            new("e10", "Dinner with Ana", "personal", new(2026, 11, 5), null, T(19, 30), T(21, 30), Location: "Taberna Sal, Langstrasse 84"),
            new("e11", "Retro", "work", new(2026, 11, 6), null, T(16, 0), T(16, 45), OrganizerId: "emma-collins", Attendees: Guests(coreTeam), Video: Meet("kfz-qwrt-mbx")),
            new("e12", "Weekend in Lucerne", "travel", new(2026, 11, 7), new(2026, 11, 8), Location: "Hotel Des Balances"),
            new("e13", "Sprint planning", "work", new(2026, 11, 9), null, T(9, 30), T(10, 15), OrganizerId: "emma-collins", Attendees: Guests(coreTeam), Video: Meet("kfz-qwrt-mbx")),
            new("e14", "1:1 with Marcus", "work", new(2026, 11, 9), null, T(15, 0), T(15, 30), OrganizerId: "emma-collins", Attendees: Guests(["emma-collins", "marcus-johnson"]), Video: Meet("pqa-trnv-zye")),
            new("e15", "Press kit review", "launch", new(2026, 11, 10), null, T(11, 0), T(12, 0), OrganizerId: "ava-mitchell", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["ava-mitchell", "emma-collins", "jasmine-brooks"]), Video: Zoom("87734410276")),
            new("e16", "Dentist", "personal", new(2026, 11, 10), null, T(17, 15), T(18, 0), Location: "Seefeld Dental, Seefeldstrasse 41"),
            new("e17", "Launch content freeze", "launch", new(2026, 11, 11)),
            new("e18", "Board prep", "work", new(2026, 11, 11), null, T(10, 0), T(11, 30), OrganizerId: "diane-foster", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["diane-foster", "emma-collins", "nathan-cole"])),
            new("e19", "Quarterly planning", "work", new(2026, 11, 12), new(2026, 11, 13), Location: "Studio, 4th floor", Notes: "Two days to agree on Q1 bets. Bring one page per team."),
            new("e20", "Standup", "work", new(2026, 11, 12), null, T(9, 15), T(9, 30), OrganizerId: "emma-collins", Attendees: Guests(coreTeam), Video: Meet("kfz-qwrt-mbx")),
            new("e21", "Design crit", "work", new(2026, 11, 12), null, T(10, 0), T(10, 45), OrganizerId: "jasmine-brooks", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["jasmine-brooks", "emma-collins", "chloe-nguyen", "mateo-alvarez"], new() { ["mateo-alvarez"] = MonthCalendarRsvp.Maybe }), Video: Zoom("88123094451"), Notes: "Onboarding checklist and the new empty states. Jasmine shares the Figma file before."),
            new("e22", "Lunch with Sofia", "personal", new(2026, 11, 12), null, T(12, 30), T(13, 30), Location: "Caf\u00e9 Henrici"),
            new("e23", "Customer interviews", "work", new(2026, 11, 12), null, T(14, 0), T(15, 30), OrganizerId: "chloe-nguyen", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["chloe-nguyen", "emma-collins", "olivia-bennett"]), Video: Zoom("89011237745"), Notes: "Three admins from mid size teams. Focus on how they set up approvals."),
            new("e24", "Launch go or no-go", "launch", new(2026, 11, 12), null, T(16, 30), T(17, 0), OrganizerId: "ava-mitchell", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["ava-mitchell", "emma-collins", "nathan-cole", "marcus-johnson", "jasmine-brooks"]), Video: Meet("hwd-mjsa-qpe")),
            new("e25", "Investor update", "work", new(2026, 11, 13), null, T(11, 0), T(11, 45), OrganizerId: "diane-foster", Rsvp: MonthCalendarRsvp.Maybe, Attendees: Guests(["diane-foster", "emma-collins", "andre-williams"]), Video: Zoom("81240098813")),
            new("e26", "Farmers market", "personal", new(2026, 11, 14), null, T(10, 0), T(11, 30), Location: "Helvetiaplatz"),
            new("e27", "Launch week", "launch", new(2026, 11, 16), new(2026, 11, 20)),
            new("e28", "Launch standup", "launch", new(2026, 11, 16), null, T(9, 0), T(9, 20), OrganizerId: "ava-mitchell", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["ava-mitchell", "emma-collins", "marcus-johnson", "daniel-kim"]), Video: Meet("hwd-mjsa-qpe")),
            new("e29", "Partner sync: Lumen Health", "work", new(2026, 11, 16), null, T(13, 0), T(13, 45), OrganizerId: "olivia-bennett", Rsvp: MonthCalendarRsvp.Pending, Attendees: Guests(["olivia-bennett", "emma-collins", "sofia-ramirez"], new() { ["emma-collins"] = MonthCalendarRsvp.Pending, ["sofia-ramirez"] = MonthCalendarRsvp.Maybe }), Video: Zoom("86120934412"), Notes: "Walk through the approvals beta before it opens to all of their teams."),
            new("e30", "Copperline 3.0 goes live", "launch", new(2026, 11, 17), null, T(8, 0), T(8, 30), OrganizerId: "ava-mitchell", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["ava-mitchell", "emma-collins", "marcus-johnson", "daniel-kim", "olivia-bennett"]), Video: Meet("hwd-mjsa-qpe")),
            new("e31", "Press briefing", "launch", new(2026, 11, 17), null, T(11, 0), T(12, 0), OrganizerId: "ava-mitchell", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["ava-mitchell", "emma-collins", "diane-foster"]), Video: Zoom("83300217784")),
            new("e32", "Hiring panel: senior designer", "work", new(2026, 11, 18), null, T(10, 0), T(11, 0), OrganizerId: "nathan-cole", Rsvp: MonthCalendarRsvp.Pending, Attendees: Guests(["nathan-cole", "emma-collins", "jasmine-brooks"], new() { ["emma-collins"] = MonthCalendarRsvp.Pending }), Video: Meet("vbn-kpra-wsd"), Notes: "Portfolio review with the second round candidate. Scorecards are in the hiring folder."),
            new("e33", "Webinar: what's new in 3.0", "launch", new(2026, 11, 18), null, T(15, 0), T(16, 0), OrganizerId: "ava-mitchell", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["ava-mitchell", "emma-collins", "jasmine-brooks"]), Video: Zoom("84477120956")),
            new("e34", "Launch party", "launch", new(2026, 11, 19), null, T(19, 0), T(23, 0), Location: "Frau Gerolds Garten", OrganizerId: "ava-mitchell", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["ava-mitchell", "emma-collins", "marcus-johnson", "jasmine-brooks", "olivia-bennett", "chloe-nguyen", "daniel-kim"])),
            new("e35", "Launch retro", "work", new(2026, 11, 20), null, T(16, 0), T(17, 0), OrganizerId: "emma-collins", Attendees: Guests([.. coreTeam, "ava-mitchell"]), Video: Meet("kfz-qwrt-mbx")),
            new("e36", "Ava's birthday", "personal", new(2026, 11, 21)),
            new("e37", "Sprint planning", "work", new(2026, 11, 23), null, T(9, 30), T(10, 15), OrganizerId: "emma-collins", Attendees: Guests(coreTeam), Video: Meet("kfz-qwrt-mbx")),
            new("e38", "Flight LX 962 to Berlin", "travel", new(2026, 11, 24), null, T(7, 5), T(8, 35), Location: "Zurich Airport, Terminal 2"),
            new("e39", "Config Europe", "travel", new(2026, 11, 24), new(2026, 11, 26), Location: "Station Berlin"),
            new("e40", "Talk: design systems at scale", "travel", new(2026, 11, 25), null, T(14, 0), T(14, 40), Location: "Main stage, Station Berlin"),
            new("e41", "Thanksgiving, US office closed", "holidays", new(2026, 11, 26)),
            new("e42", "Flight LX 975 home", "travel", new(2026, 11, 27), null, T(17, 40), T(19, 5), Location: "Berlin Brandenburg, Terminal 1"),
            new("e43", "Brunch with Jasmine", "personal", new(2026, 11, 28), null, T(10, 30), T(12, 0), Location: "Kafi Schoffel"),
            new("e44", "Sprint planning", "work", new(2026, 11, 30), null, T(9, 30), T(10, 15), OrganizerId: "emma-collins", Attendees: Guests(coreTeam), Video: Meet("kfz-qwrt-mbx")),
            new("e45", "Invoice run", "work", new(2026, 12, 1), null, T(12, 0), T(12, 30), OrganizerId: "andre-williams", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["andre-williams", "emma-collins"])),
            new("e46", "Offsite planning", "work", new(2026, 12, 3), null, T(15, 0), T(16, 0), OrganizerId: "diane-foster", Rsvp: MonthCalendarRsvp.Pending, Attendees: Guests(["diane-foster", "emma-collins", "nathan-cole", "ava-mitchell"], new() { ["emma-collins"] = MonthCalendarRsvp.Pending }), Video: Zoom("82219904417"), Notes: "Pick the venue and dates for the January offsite."),
            new("e47", "Team holiday dinner", "work", new(2026, 12, 4), null, T(18, 30), T(22, 0), Location: "Kronenhalle", OrganizerId: "nathan-cole", Rsvp: MonthCalendarRsvp.Yes, Attendees: Guests(["nathan-cole", "emma-collins", "marcus-johnson", "jasmine-brooks", "olivia-bennett", "chloe-nguyen"])),
            new("e48", "Saint Nicholas Day", "holidays", new(2026, 12, 6)),
        ];
    }

    // ----------------------------------------------------------------- Internal Data Structures

    private enum RightPaneMode
    {
        Day,
        Event,
        Create,
        Edit,
    }

    private enum DragKind
    {
        None,
        Move,
        Range,
    }

    private struct DragState
    {
        public DragKind Kind;
        public string? EventId;
        public DateOnly OriginDate;
        public DateOnly OverDate;
        public DateOnly AnchorDate;
        public DateOnly CurrentDate;
        public Point StartPos;
        public Point PointerPos;
        public float OffsetX;
        public float OffsetY;
        public float ChipWidth;
        public bool IsActive;
        public long PointerId;
    }

    private sealed record WeekSegment(
        MonthCalendarEvent Event,
        int Lane,
        int FromCol,
        int ToCol,
        bool ClipStart,
        bool ClipEnd);

    private sealed record WeekRowData(
        DateOnly[] Days,
        List<WeekSegment> Segments,
        List<MonthCalendarEvent>[] PerDay);

    private readonly record struct CellHit(DateOnly Date, Rect Rect);
    private readonly record struct ChipHit(string EventId, DateOnly SegmentDate, Rect Rect, bool IsBar);
    private readonly record struct MoreHit(DateOnly Date, Rect Rect);

    private readonly record struct TextCacheKey(
        string Text,
        int WidthBucket,
        int FontSizeTenths,
        FontWeight Weight,
        bool Tabular,
        bool Ellipsis);

    private sealed record ToastData(
        string Message,
        Action? UndoAction = null,
        string? ActionLabel = null,
        Action? OnAction = null);

    // ----------------------------------------------------------------- Isolated Leaf Components

    /// <summary>Isolated search input leaf so typing never rebuilds the calendar shell or month grid.</summary>
    private sealed partial class SearchInputLeaf : Component
    {
        public State<string> QueryState { get; set; } = null!;
        public Action<string>? OnQueryChange { get; set; }

        protected override Node Build()
        {
            string val = QueryState.Value;
            Node? trailing = null;
            if (val.Length > 0)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex size-5 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => OnQueryChange?.Invoke(""),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["aria-label"] = "Clear search";
                trailing = clearBtn;
            }

            return new Div
            {
                Class = "min-w-0 max-w-full overflow-hidden shrink",
                Children =
                [
                    new ArcInput
                    {
                        Value = val,
                        ValueChanged = v => OnQueryChange?.Invoke(v),
                        Placeholder = "Filter events",
                        InputType = "search",
                        Size = ControlSize.Small,
                        Class = "w-[136px] @[520px]:w-[164px]! @[760px]:w-[188px]! max-w-full",
                        Leading = BlockParts.Glyph(ArcIcons.Search, "size-3.5 text-muted pointer-events-none"),
                        Trailing = trailing,
                        Rest = new AttributeDictionary
                        {
                            ["aria-label"] = "Filter events",
                            ["data-slot"] = "arc-month-search",
                        },
                    },
                ],
            };
        }
    }

    /// <summary>Isolated left sidebar leaf (navigation, My calendars with Only solo filter, Teammates).</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public MonthCalendar Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var aside = new Div
            {
                Class = "hidden @[820px]:flex! w-[212px] shrink-0 flex-col overflow-y-auto border-r border-border-subtle bg-surface-raised/60 min-w-0",
                Children = BuildSidebarContent(Owner, onCloseDrawer: null),
            };
            aside.Attributes["data-slot"] = "arc-month-sidebar";
            return aside;
        }

        internal static NodeList BuildSidebarContent(MonthCalendar owner, Action? onCloseDrawer)
        {
            int pendingInvites = owner.CountPendingInvitations();
            string? soloId = owner.GetSoloCalendarId();

            var workspaceHeaderChildren = new NodeList
            {
                new Div
                {
                    Class = "flex size-6 shrink-0 items-center justify-center rounded-[7px] bg-accent text-[11px] font-semibold text-accent-foreground",
                    Children = [new UIText("C")],
                },
                new Div
                {
                    Class = "flex flex-1 flex-col min-w-0",
                    Children =
                    [
                        new Span { Class = "text-[13px] font-semibold text-foreground leading-tight truncate", Children = [new UIText(WorkspaceName)] },
                        new Span { Class = "text-[11px] text-muted leading-tight truncate", Children = [new UIText("Team plan \u00b7 18 members")] },
                    ],
                },
            };

            if (onCloseDrawer is not null)
            {
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => onCloseDrawer(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close sidebar";
                workspaceHeaderChildren.Add(closeBtn);
            }

            // Workspace header
            var workspaceRow = new Div
            {
                Class = "flex items-center gap-2.5 px-3 py-3 border-b border-border-subtle",
                Children = workspaceHeaderChildren,
            };

            // Primary Navigation
            var navList = new Div
            {
                Class = "flex flex-col gap-0.5 px-2 pt-2.5",
                Children =
                [
                    NavButton("Calendar", ArcIcons.CalendarDays, owner._activeView == "calendar", null, () => { owner.SetView("calendar"); onCloseDrawer?.Invoke(); }, "arc-month-nav-calendar"),
                    NavButton("Upcoming", ArcIcons.Clock, owner._activeView == "upcoming", null, () => { owner.SetView("upcoming"); onCloseDrawer?.Invoke(); }, "arc-month-nav-upcoming"),
                    NavButton("Invitations", ArcIcons.Inbox, owner._activeView == "invites", pendingInvites > 0 ? pendingInvites.ToString(CultureInfo.InvariantCulture) : null, () => { owner.SetView("invites"); onCloseDrawer?.Invoke(); }, "arc-month-nav-invites"),
                ],
            };

            // My Calendars section with toggle + "Only" solo filter
            var calItems = new NodeList();
            for (int i = 0; i < owner._calendars.Count; i++)
            {
                var cal = owner._calendars[i];
                bool enabled = !owner._hiddenCalendars.Contains(cal.Id);
                bool isSolo = string.Equals(soloId, cal.Id, StringComparison.Ordinal);
                int monthCount = owner.CountEventsInVisibleMonthForCalendar(cal.Id);
                string colorHex = owner.ResolveCalendarHex(cal.Id);
                string calId = cal.Id;

                var dot = new Span
                {
                    Class = "size-2.5 shrink-0 rounded-pill border",
                    Style = enabled
                        ? "background-color: " + colorHex + "; border-color: " + colorHex + ";"
                        : "background-color: transparent; border-color: " + colorHex + "; opacity: 0.55;",
                };

                var toggleBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex flex-1 min-w-0 items-center gap-2 rounded-[8px] px-2 py-1.5 text-left text-[13px] cursor-pointer hover:bg-surface-muted transition-colors",
                        enabled ? "text-foreground font-medium" : "text-muted"),
                    OnClick = _ => owner.ToggleCalendar(calId),
                    Children =
                    [
                        dot,
                        new Span { Class = "flex-1 truncate", Children = [new UIText(cal.Name)] },
                        enabled
                            ? new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(monthCount.ToString(CultureInfo.InvariantCulture))] }
                            : BlockParts.Glyph(ArcIcons.EyeOff, "size-3 text-muted"),
                    ],
                };
                toggleBtn.Attributes["type"] = "button";
                toggleBtn.Attributes["aria-pressed"] = enabled ? "true" : "false";
                toggleBtn.Attributes["data-slot"] = "arc-month-cal-toggle-" + cal.Id;

                var onlyBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "shrink-0 rounded-[6px] border px-1.5 py-0.5 text-[11px] font-medium cursor-pointer transition-colors",
                        isSolo
                            ? "border-accent bg-accent-subtle text-accent"
                            : "border-border-subtle bg-surface text-muted hover:border-border hover:text-foreground"),
                    OnClick = _ => owner.SoloCalendar(calId),
                    Children = [new UIText(isSolo ? "All" : "Only")],
                };
                onlyBtn.Attributes["type"] = "button";
                onlyBtn.Attributes["aria-label"] = isSolo ? "Show all calendars" : "Show only " + cal.Name;
                onlyBtn.Attributes["data-slot"] = "arc-month-cal-only-" + cal.Id;

                calItems.Add(new Div
                {
                    Class = "flex items-center gap-1",
                    Children = [toggleBtn, onlyBtn],
                });
            }

            var calSection = new Div
            {
                Class = "flex flex-col gap-1 px-2 pt-4",
                Children =
                [
                    new Div { Class = "px-2 pb-0.5 text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("My calendars")] },
                    new Div { Class = "flex flex-col gap-0.5", Children = calItems },
                ],
            };

            // Team Calendars section
            var teamItems = new NodeList();
            for (int i = 0; i < owner._sidebarTeammates.Count; i++)
            {
                var person = owner.GetPerson(owner._sidebarTeammates[i]);
                string viewKey = "person:" + person.Id;
                bool active = string.Equals(owner._activeView, viewKey, StringComparison.Ordinal);

                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex w-full items-center gap-2 rounded-[8px] px-2 py-1.5 text-left text-[13px] cursor-pointer transition-colors",
                        active ? "bg-surface-muted font-medium text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => { owner.SetView(viewKey); onCloseDrawer?.Invoke(); },
                    Children =
                    [
                        new Avatar { Name = person.Name, Size = ControlSize.Small, Class = "size-5 text-[9px]" },
                        new Span { Class = "flex-1 truncate", Children = [new UIText(person.Name)] },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-pressed"] = active ? "true" : "false";
                btn.Attributes["data-slot"] = "arc-month-team-" + person.Id;
                teamItems.Add(btn);
            }

            var addTeamBtn = new UIButton
            {
                Class = "inline-flex size-5 items-center justify-center rounded-[5px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.AddNextTeammate(),
                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
            };
            addTeamBtn.Attributes["type"] = "button";
            addTeamBtn.Attributes["aria-label"] = "Add a teammate";

            var teamSection = new Div
            {
                Class = "flex flex-col gap-1 px-2 pt-4 pb-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between px-2 pb-0.5",
                        Children =
                        [
                            new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Team calendars")] },
                            addTeamBtn,
                        ],
                    },
                    new Div { Class = "flex flex-col gap-0.5", Children = teamItems },
                ],
            };

            // Compact footer toggles (Monday start & Weekends)
            var weekStartBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex-1 rounded-[7px] border px-2 py-1 text-[11px] font-medium cursor-pointer transition-colors",
                    owner._mondayStart ? "border-border bg-surface text-foreground" : "border-border-subtle bg-transparent text-muted hover:text-foreground"),
                OnClick = _ => owner.ToggleMondayStart(),
                Children = [new UIText(owner._mondayStart ? "Mon start" : "Sun start")],
            };
            weekStartBtn.Attributes["type"] = "button";

            var weekendsBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex-1 rounded-[7px] border px-2 py-1 text-[11px] font-medium cursor-pointer transition-colors",
                    owner._showWeekends ? "border-border bg-surface text-foreground" : "border-border-subtle bg-transparent text-muted hover:text-foreground"),
                OnClick = _ => owner.ToggleWeekends(),
                Children = [new UIText(owner._showWeekends ? "7 days" : "5 days")],
            };
            weekendsBtn.Attributes["type"] = "button";

            var footer = new Div
            {
                Class = "mt-auto flex items-center gap-1.5 border-t border-border-subtle p-2.5",
                Children = [weekStartBtn, weekendsBtn],
            };

            return [workspaceRow, navList, calSection, teamSection, footer];
        }

        private static UIButton NavButton(string label, SvgDocument icon, bool active, string? count, Action onClick, string slot)
        {
            var children = new NodeList
            {
                BlockParts.Glyph(icon, active ? "size-4 text-foreground" : "size-4 text-muted"),
                new Span { Class = "flex-1 truncate", Children = [new UIText(label)] },
            };
            if (!string.IsNullOrEmpty(count))
            {
                children.Add(new Span
                {
                    Class = "rounded-pill bg-accent-subtle px-1.5 py-0.5 text-[11px] font-semibold text-accent tabular-nums leading-none",
                    Children = [new UIText(count)],
                });
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full items-center gap-2.5 rounded-[8px] px-2.5 py-1.5 text-left text-[13px] cursor-pointer transition-colors",
                    active ? "bg-surface-muted font-semibold text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-current"] = active ? "page" : null;
            btn.Attributes["data-slot"] = slot;
            return btn;
        }
    }

    /// <summary>Compact slide-over drawer for the left calendars sidebar below 820px container width.</summary>
    private sealed partial class SidebarDrawerLeaf : Component
    {
        public MonthCalendar Owner { get; set; } = null!;
        public State<bool> OpenState { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            if (!OpenState.Value) return new Fragment();
            _ = Version.Value;

            var drawer = new Div
            {
                Class = "flex h-full w-[252px] max-w-[85%] flex-col overflow-y-auto border-r border-border bg-surface shadow-floating min-w-0",
                OnPointerDown = e => e.StopPropagation(),
                Children = SidebarLeaf.BuildSidebarContent(Owner, () => OpenState.Value = false),
            };
            drawer.Attributes["role"] = "dialog";
            drawer.Attributes["aria-label"] = "Calendars";
            drawer.Attributes["data-slot"] = "arc-month-sidebar-drawer";

            return new Div
            {
                Class = "@[820px]:hidden! absolute inset-0 z-30 flex bg-scrim",
                OnPointerDown = _ => OpenState.Value = false,
                Children = [drawer],
            };
        }
    }

    /// <summary>Isolated main overlay leaf for Upcoming and Invitations list views (keeps DrawingSurface mounted underneath).</summary>
    private sealed partial class MainListOverlayLeaf : Component
    {
        public MonthCalendar Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (owner._activeView != "upcoming" && owner._activeView != "invites")
            {
                return new Fragment();
            }

            return owner._activeView == "upcoming"
                ? BuildUpcomingView(owner)
                : BuildInvitationsView(owner);
        }

        private static Div BuildUpcomingView(MonthCalendar owner)
        {
            var groups = new NodeList();
            bool hasFilter = owner._hiddenCalendars.Count > 0 || !string.IsNullOrWhiteSpace(owner._searchQuery);

            for (int offset = 0; offset < 28; offset++)
            {
                var day = owner._today.AddDays(offset);
                var visibleDayEvents = owner.GetVisibleDayEvents(day);
                var rows = new NodeList();
                for (int i = 0; i < visibleDayEvents.Count; i++)
                {
                    var ev = visibleDayEvents[i];
                    if (owner.MatchesSearch(ev))
                    {
                        rows.Add(BuildEventListRow(owner, ev, day, dimmed: false));
                    }
                }
                if (rows.Count == 0) continue;

                string dayTitle = offset == 0 ? "Today" : offset == 1 ? "Tomorrow" : FormatShortDate(day);

                groups.Add(new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-baseline gap-2 border-b border-border-subtle pb-1.5 text-[13px] font-semibold text-foreground",
                            Children =
                            [
                                new UIText(dayTitle),
                                offset <= 1 ? new Span { Class = "text-xs font-normal text-muted", Children = [new UIText(FormatDayMonth(day))] } : new Span(),
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1", Children = rows },
                    ],
                });
            }

            Node innerContent = groups.Count > 0
                ? new Div { Class = "mx-auto flex max-w-[680px] flex-col gap-5 p-5", Children = groups }
                : new Div
                {
                    Class = "mx-auto flex max-w-[340px] flex-col items-center gap-2 py-12 text-center",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.CalendarDays, "size-5 text-muted"),
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Nothing in the next four weeks")] },
                        new Span { Class = "text-xs text-muted", Children = [new UIText(hasFilter ? "Your filters hide every event. Clear them to see the full schedule." : "Events you add show up here, soonest first.")] },
                        hasFilter
                            ? new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, OnClick = _ => owner.ClearFilters(), Children = [new UIText("Clear filters")] }
                            : new Span(),
                    ],
                };

            var overlay = new Div
            {
                Class = "absolute inset-0 z-20 overflow-y-auto bg-surface",
                Children = [innerContent],
            };
            overlay.Attributes["data-slot"] = "arc-month-upcoming-view";
            return overlay;
        }

        private static Div BuildInvitationsView(MonthCalendar owner)
        {
            var invites = new List<MonthCalendarEvent>(8);
            for (int i = 0; i < owner._events.Count; i++)
            {
                var ev = owner._events[i];
                if (ev.Rsvp == MonthCalendarRsvp.Pending) invites.Add(ev);
            }
            invites.Sort((a, b) =>
            {
                int cmp = a.StartDate.CompareTo(b.StartDate);
                return cmp != 0 ? cmp : (a.StartMinute ?? -1).CompareTo(b.StartMinute ?? -1);
            });

            var cards = new NodeList();
            for (int i = 0; i < invites.Count; i++)
            {
                var ev = invites[i];
                var org = ev.OrganizerId is not null ? owner.GetPerson(ev.OrganizerId) : null;
                string calName = owner._calendarMap.TryGetValue(ev.CalendarId, out var c) ? c.Name : ev.CalendarId;
                string calHex = owner.ResolveCalendarHex(ev.CalendarId);
                string evId = ev.Id;

                var metaItems = new NodeList();
                if (ev.Video is not null)
                {
                    metaItems.Add(new Span { Class = "inline-flex items-center gap-1 text-xs text-muted", Children = [new UIText(ProviderLabel(ev.Video.Provider))] });
                }
                if (!string.IsNullOrEmpty(ev.Location))
                {
                    metaItems.Add(new Span { Class = "text-xs text-muted", Children = [new UIText(ev.Location)] });
                }
                if (ev.Attendees is { Count: > 0 })
                {
                    metaItems.Add(new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(ev.Attendees.Count.ToString(CultureInfo.InvariantCulture) + " guests")] });
                }

                var cardChildren = new NodeList
                {
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    org is not null ? new Avatar { Name = org.Name, Size = ControlSize.Small, Class = "size-6 text-[10px]" } : new Span(),
                                    new Span { Class = "text-xs text-secondary truncate", Children = [new UIText((org?.Name ?? "Someone") + " invited you")] },
                                ],
                            },
                            new Span
                            {
                                Class = "inline-flex items-center gap-1.5 text-xs text-muted shrink-0",
                                Children =
                                [
                                    new Span { Class = "size-2 rounded-pill", Style = "background-color: " + calHex + ";" },
                                    new UIText(calName),
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "mt-2.5 flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-[15px] font-semibold text-foreground", Children = [new UIText(ev.Title)] },
                            new Span { Class = "text-xs text-secondary tabular-nums", Children = [new UIText(FormatEventSpan(ev))] },
                            metaItems.Count > 0 ? new Div { Class = "mt-1 flex flex-wrap items-center gap-3", Children = metaItems } : new Span(),
                        ],
                    },
                };

                if (!string.IsNullOrEmpty(ev.Notes))
                {
                    cardChildren.Add(new Div { Class = "mt-2 text-xs text-secondary leading-relaxed", Children = [new UIText(ev.Notes)] });
                }

                cardChildren.Add(new Div
                {
                    Class = "mt-3 flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton { Variant = ButtonVariant.Primary, Size = ControlSize.Small, OnClick = _ => owner.RespondRsvp(evId, MonthCalendarRsvp.Yes), Children = [new UIText("Accept")] },
                        new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, OnClick = _ => owner.RespondRsvp(evId, MonthCalendarRsvp.Maybe), Children = [new UIText("Maybe")] },
                        new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, OnClick = _ => owner.RespondRsvp(evId, MonthCalendarRsvp.No), Children = [new UIText("Decline")] },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            Class = "ml-auto",
                            OnClick = _ =>
                            {
                                owner.SetView("calendar");
                                owner.OpenEvent(evId, ev.StartDate);
                            },
                            Children = [new UIText("View in calendar")],
                        },
                    ],
                });

                cards.Add(new Div
                {
                    Class = "rounded-[14px] border border-border bg-surface p-4",
                    Children = cardChildren,
                });
            }

            Node inner = cards.Count > 0
                ? new Div { Class = "mx-auto flex max-w-[680px] flex-col gap-3 p-5", Children = cards }
                : new Div
                {
                    Class = "mx-auto flex max-w-[340px] flex-col items-center gap-2 py-12 text-center",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Inbox, "size-5 text-muted"),
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("You are all caught up")] },
                        new Span { Class = "text-xs text-muted", Children = [new UIText("New invitations land here until you reply.")] },
                        new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, OnClick = _ => owner.SetView("calendar"), Children = [new UIText("Back to calendar")] },
                    ],
                };

            var overlay = new Div
            {
                Class = "absolute inset-0 z-20 overflow-y-auto bg-surface",
                Children = [inner],
            };
            overlay.Attributes["data-slot"] = "arc-month-invites-view";
            return overlay;
        }
    }

    /// <summary>Isolated Docked Right Panel Stack (Day Overview / Event Details / Create-Edit Event Form).</summary>
    private sealed partial class RightPanelLeaf : Component
    {
        public MonthCalendar Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var aside = new Div
            {
                Class = "hidden @[1060px]:flex! w-[304px] shrink-0 flex-col min-w-0 min-h-0 overflow-y-auto border-l border-border-subtle bg-surface-raised/35",
                Children = [BuildActiveLayer(Owner)],
            };
            aside.Attributes["data-slot"] = "arc-month-right-panel";
            return aside;
        }

        internal static Node BuildActiveLayer(MonthCalendar owner)
        {
            return owner._rightPaneMode switch
            {
                RightPaneMode.Event when owner.FindEventById(owner._activeEventId) is { } ev => BuildEventDetailLayer(owner, ev),
                RightPaneMode.Create => new EventFormLeaf
                {
                    Key = "create-" + owner._createStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "-" + owner._createEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Owner = owner,
                    InitialStart = owner._createStart,
                    InitialEnd = owner._createEnd,
                    EditingEvent = null,
                },
                RightPaneMode.Edit when owner.FindEventById(owner._activeEventId) is { } editEv => new EventFormLeaf
                {
                    Key = "edit-" + editEv.Id,
                    Owner = owner,
                    InitialStart = editEv.StartDate,
                    InitialEnd = editEv.EffectiveEndDate,
                    EditingEvent = editEv,
                },
                _ => BuildDayOverviewLayer(owner),
            };
        }

        private static Div BuildDayOverviewLayer(MonthCalendar owner)
        {
            var day = owner._selectedDate;
            var dayEvents = owner.GetVisibleDayEvents(day);
            var allDay = new List<MonthCalendarEvent>(4);
            var timed = new List<MonthCalendarEvent>(dayEvents.Count);
            int bookedMinutes = 0;
            for (int i = 0; i < dayEvents.Count; i++)
            {
                var ev = dayEvents[i];
                if (!ev.IsTimed)
                {
                    allDay.Add(ev);
                }
                else
                {
                    timed.Add(ev);
                    if (ev.Rsvp != MonthCalendarRsvp.No && ev.Rsvp != MonthCalendarRsvp.Pending)
                    {
                        bookedMinutes += ev.DurationMinutes;
                    }
                }
            }
            timed.Sort((a, b) => (a.StartMinute ?? 0).CompareTo(b.StartMinute ?? 0));

            var gaps = ComputeFreeGaps(timed);
            int freeMinutes = 0;
            for (int i = 0; i < gaps.Count; i++)
            {
                freeMinutes += gaps[i].To - gaps[i].From;
            }
            bool isToday = day == owner._today;

            // Header with Date + Today badge + summary meta + 24h visual busy strip
            var titleRow = new NodeList
            {
                new Span { Class = "text-[15px] font-semibold text-foreground leading-snug", Children = [new UIText(FormatLongDate(day))] },
            };
            if (isToday)
            {
                titleRow.Add(new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("Today")] });
            }

            string metaText = dayEvents.Count > 0
                ? dayEvents.Count.ToString(CultureInfo.InvariantCulture) + (dayEvents.Count == 1 ? " event" : " events") + " \u00b7 " + FormatDuration(bookedMinutes) + " booked"
                : "Nothing scheduled";
            if (freeMinutes > 0) metaText += " \u00b7 " + FormatDuration(freeMinutes) + " free";

            var header = new Div
            {
                Class = "flex flex-col gap-1 border-b border-border-subtle px-4 py-3.5 shrink-0",
                Children =
                [
                    new Div { Class = "flex items-center gap-2 flex-wrap", Children = titleRow },
                    new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(metaText)] },
                    BuildBusyStrip(owner, timed, isToday ? 620 : (int?)null),
                ],
            };

            // Scrollable body: All-day events + interleaved Schedule & Free-gap Quick-Block rows
            var bodyChildren = new NodeList();

            if (allDay.Count > 0)
            {
                var allDayNodes = new NodeList();
                for (int i = 0; i < allDay.Count; i++)
                {
                    var ev = allDay[i];
                    string calHex = owner.ResolveCalendarHex(ev.CalendarId);
                    bool dimmed = !owner.MatchesSearch(ev);
                    string spanMeta = ev.IsMultiDay ? FormatDayMonth(ev.StartDate) + " to " + FormatDayMonth(ev.EffectiveEndDate) : "All day";
                    string evId = ev.Id;

                    var rowBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "flex w-full items-center gap-2 rounded-[8px] border border-border-subtle bg-surface px-2.5 py-2 text-left text-xs cursor-pointer hover:border-border transition-colors",
                            dimmed ? "opacity-35" : null),
                        OnClick = _ => owner.OpenEvent(evId, day),
                        Children =
                        [
                            new Span { Class = "size-2 shrink-0 rounded-pill", Style = "background-color: " + calHex + ";" },
                            new Span { Class = "flex-1 font-medium text-foreground truncate", Children = [new UIText(ev.Title)] },
                            new Span { Class = "text-[11px] text-muted shrink-0", Children = [new UIText(spanMeta)] },
                        ],
                    };
                    rowBtn.Attributes["type"] = "button";
                    allDayNodes.Add(rowBtn);
                }

                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("All day")] },
                        new Div { Class = "flex flex-col gap-1", Children = allDayNodes },
                    ],
                });
            }

            // Interleave timed events and free gaps
            var scheduleNodes = new NodeList();
            int cursor = 9 * 60;
            for (int i = 0; i < timed.Count; i++)
            {
                var ev = timed[i];
                int start = ev.StartMinute ?? 0;
                if (ev.Rsvp != MonthCalendarRsvp.No && start - cursor >= 60 && start <= 18 * 60)
                {
                    scheduleNodes.Add(BuildFreeGapRow(owner, day, cursor, Math.Min(start, 18 * 60)));
                }
                scheduleNodes.Add(BuildEventListRow(owner, ev, day, dimmed: !owner.MatchesSearch(ev)));
                if (ev.Rsvp != MonthCalendarRsvp.No)
                {
                    cursor = Math.Max(cursor, ev.EffectiveEndMinute);
                }
            }
            if (18 * 60 - cursor >= 60)
            {
                scheduleNodes.Add(BuildFreeGapRow(owner, day, cursor, 18 * 60));
            }

            if (scheduleNodes.Count > 0)
            {
                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Schedule")] },
                        new Div { Class = "flex flex-col gap-1", Children = scheduleNodes },
                    ],
                });
            }

            if (dayEvents.Count == 0)
            {
                bodyChildren.Add(new Div
                {
                    Class = "py-4 text-center",
                    Children =
                    [
                        new Div { Class = "text-xs font-medium text-foreground", Children = [new UIText("A clear day")] },
                        new Div { Class = "mt-0.5 text-xs text-muted", Children = [new UIText("Drag across days in the month to plan something longer.")] },
                    ],
                });
            }

            var body = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-4 py-3.5 min-h-0",
                Children = bodyChildren,
            };

            var footer = new Div
            {
                Class = "border-t border-border-subtle px-4 py-2.5 shrink-0",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Class = "w-full",
                        OnClick = _ => owner.OpenCreateForm(day),
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                            new UIText("New event on " + FormatDayMonth(day)),
                        ],
                    },
                ],
            };

            var pane = new Div
            {
                Class = "flex flex-1 flex-col min-h-0",
                Children = [header, body, footer],
            };
            pane.Attributes["data-slot"] = "arc-month-day-pane";
            return pane;
        }

        private static Div BuildBusyStrip(MonthCalendar owner, List<MonthCalendarEvent> timedEvents, int? nowMinute)
        {
            static string Pct(int minute)
            {
                double clamped = Math.Clamp(minute, 420, 1320); // 7am .. 10pm (900 min)
                return ((clamped - 420.0) / 900.0 * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
            }

            var trackChildren = new NodeList();
            for (int i = 0; i < timedEvents.Count; i++)
            {
                var ev = timedEvents[i];
                if (!ev.StartMinute.HasValue || ev.Rsvp == MonthCalendarRsvp.No) continue;
                int s = Math.Clamp(ev.StartMinute.Value, 420, 1320);
                int e = Math.Clamp(ev.EffectiveEndMinute, s + 10, 1320);
                double leftPct = (s - 420.0) / 900.0 * 100.0;
                double widthPct = Math.Max(1.5, (e - s) / 900.0 * 100.0);
                string hex = owner.ResolveCalendarHex(ev.CalendarId);

                var block = new Span
                {
                    Class = BlockParts.Cn("absolute top-0 bottom-0 rounded-[3px]", ev.Rsvp == MonthCalendarRsvp.Pending ? "opacity-40" : null),
                    Style = string.Concat(
                        "left: ", leftPct.ToString("0.##", CultureInfo.InvariantCulture), "%; ",
                        "width: ", widthPct.ToString("0.##", CultureInfo.InvariantCulture), "%; ",
                        "background-color: ", hex, ";"),
                };
                trackChildren.Add(block);
            }

            if (nowMinute.HasValue)
            {
                var nowTick = new Span
                {
                    Class = "absolute -top-1 h-4 w-[2px] rounded-pill bg-foreground",
                    Style = "left: " + Pct(nowMinute.Value) + ";",
                };
                trackChildren.Add(nowTick);
            }

            var hourLabels = new NodeList();
            int[] marks = [8, 12, 16, 20];
            for (int i = 0; i < marks.Length; i++)
            {
                int hr = marks[i];
                var lbl = new Span
                {
                    Class = "absolute text-[10px] text-muted tabular-nums -translate-x-1/2",
                    Style = "left: " + Pct(hr * 60) + ";",
                    Children = [new UIText(FormatShortTime(hr * 60))],
                };
                hourLabels.Add(lbl);
            }

            var strip = new Div
            {
                Class = "mt-2.5 flex flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "relative h-2 w-full rounded-pill bg-surface-muted overflow-visible",
                        Children = trackChildren,
                    },
                    new Div
                    {
                        Class = "relative h-3.5 w-full",
                        Children = hourLabels,
                    },
                ],
            };
            strip.Attributes["data-slot"] = "arc-month-busy-strip";
            return strip;
        }

        private static Div BuildFreeGapRow(MonthCalendar owner, DateOnly day, int fromMin, int toMin)
        {
            var blockBtn = new UIButton
            {
                Class = "inline-flex h-7 shrink-0 items-center justify-center rounded-control border border-border-subtle bg-surface px-2 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer whitespace-nowrap outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => owner.QuickBlockFocusTime(day, fromMin, toMin),
                Children = [new UIText("Block focus time")],
            };
            blockBtn.Attributes["type"] = "button";
            blockBtn.Attributes["data-slot"] = "arc-month-quick-block";

            return new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-x-2 gap-y-1.5 rounded-[10px] border border-dashed border-border px-2.5 py-2 text-xs text-muted",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span
                            {
                                Class = "text-[11px] font-medium text-secondary leading-tight",
                                Children = [new UIText("Free \u00b7 " + FormatDuration(toMin - fromMin))],
                            },
                            new Span
                            {
                                Class = "text-[11px] text-muted tabular-nums whitespace-nowrap leading-tight",
                                Children = [new UIText(FormatTime12(fromMin) + " \u2013 " + FormatTime12(toMin))],
                            },
                        ],
                    },
                    blockBtn,
                ],
            };
        }

        private static Div BuildEventDetailLayer(MonthCalendar owner, MonthCalendarEvent ev)
        {
            string calHex = owner.ResolveCalendarHex(ev.CalendarId);
            string evId = ev.Id;
            bool isInvited = ev.OrganizerId is not null && !string.Equals(ev.OrganizerId, DefaultUserId, StringComparison.Ordinal);
            var organizer = ev.OrganizerId is not null ? owner.GetPerson(ev.OrganizerId) : null;

            var backBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] px-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => owner.BackToDayPanel(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"),
                    new UIText(FormatShortDate(owner._selectedDate)),
                ],
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["data-slot"] = "arc-month-detail-back";

            var editBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => owner.OpenEditForm(evId),
                Children = [BlockParts.Glyph(ArcIcons.Pencil, "size-3.5")],
            };
            editBtn.Attributes["type"] = "button";
            editBtn.Attributes["aria-label"] = "Edit " + ev.Title;
            editBtn.Attributes["data-slot"] = "arc-month-detail-edit";

            var deleteBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-danger hover:bg-danger-subtle cursor-pointer transition-colors",
                OnClick = _ => owner.DeleteEvent(evId),
                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5")],
            };
            deleteBtn.Attributes["type"] = "button";
            deleteBtn.Attributes["aria-label"] = "Delete " + ev.Title;
            deleteBtn.Attributes["data-slot"] = "arc-month-detail-delete";

            var topBar = new Div
            {
                Class = "flex items-center justify-between gap-1 border-b border-border-subtle px-3 py-2.5 shrink-0",
                Children =
                [
                    backBtn,
                    new Div
                    {
                        Class = "flex items-center gap-1",
                        Children = [editBtn, deleteBtn],
                    },
                ],
            };

            var bodyChildren = new NodeList
            {
                // Title & Span
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-start gap-2.5",
                            Children =
                            [
                                new Span { Class = "mt-1.5 size-2.5 shrink-0 rounded-pill", Style = "background-color: " + calHex + ";" },
                                new Span { Class = "text-[16px] font-semibold tracking-tight text-foreground leading-snug", Children = [new UIText(ev.Title)] },
                            ],
                        },
                        new Span { Class = "pl-5 text-xs text-secondary tabular-nums", Children = [new UIText(FormatEventSpan(ev))] },
                    ],
                },
            };

            // Facts: Duration, Location, Video Link + CopyButton
            var facts = new NodeList();
            if (ev.StartMinute.HasValue)
            {
                facts.Add(new Div
                {
                    Class = "flex items-center gap-2.5 text-xs text-foreground",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Clock, "size-3.5 text-muted"),
                        new Span { Class = "tabular-nums", Children = [new UIText(FormatDuration(ev.DurationMinutes) + " \u00b7 ends " + FormatTime12(ev.EffectiveEndMinute))] },
                    ],
                });
            }
            if (!string.IsNullOrEmpty(ev.Location))
            {
                facts.Add(new Div
                {
                    Class = "flex items-center gap-2.5 text-xs text-foreground",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Globe, "size-3.5 text-muted"),
                        new Span { Class = "truncate", Children = [new UIText(ev.Location)] },
                    ],
                });
            }
            if (ev.Video is not null)
            {
                facts.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2 rounded-[10px] border border-border-subtle bg-surface px-2.5 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(ProviderLabel(ev.Video.Provider))] },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(ev.Video.Url.Replace("https://", "", StringComparison.Ordinal))] },
                            ],
                        },
                        new CopyButton
                        {
                            Text = ev.Video.Url,
                            Label = "Copy link",
                            CopiedLabel = "Copied",
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                        },
                    ],
                });
            }
            if (facts.Count > 0)
            {
                bodyChildren.Add(new Div { Class = "flex flex-col gap-2", Children = facts });
            }

            // RSVP Control for invited events
            if (isInvited)
            {
                string currentRsvp = ev.Rsvp switch
                {
                    MonthCalendarRsvp.Yes => "yes",
                    MonthCalendarRsvp.Maybe => "maybe",
                    MonthCalendarRsvp.No => "no",
                    _ => "",
                };
                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span
                        {
                            Class = "text-xs text-muted",
                            Children = [new UIText(ev.Rsvp == MonthCalendarRsvp.Pending ? (organizer?.Name ?? "Someone") + " invited you" : "Your reply")],
                        },
                        new SegmentedControl
                        {
                            Options = s_rsvpOptions,
                            Value = currentRsvp,
                            FullWidth = true,
                            Size = ControlSize.Small,
                            OnValueChange = v =>
                            {
                                var next = v switch
                                {
                                    "yes" => MonthCalendarRsvp.Yes,
                                    "maybe" => MonthCalendarRsvp.Maybe,
                                    "no" => MonthCalendarRsvp.No,
                                    _ => MonthCalendarRsvp.Pending,
                                };
                                owner.RespondRsvp(evId, next);
                            },
                        },
                    ],
                });
            }

            // Guests List
            if (ev.Attendees is { Count: > 0 })
            {
                int goingCount = 0;
                var guestRows = new NodeList();
                for (int i = 0; i < ev.Attendees.Count; i++)
                {
                    var att = ev.Attendees[i];
                    var person = owner.GetPerson(att.PersonId);
                    var status = string.Equals(att.PersonId, DefaultUserId, StringComparison.Ordinal) && isInvited
                        ? ev.Rsvp
                        : att.Status;
                    if (status == MonthCalendarRsvp.Yes) goingCount++;

                    string statusClass = status switch
                    {
                        MonthCalendarRsvp.Yes => "text-success",
                        MonthCalendarRsvp.Maybe => "text-warning",
                        MonthCalendarRsvp.No => "text-danger",
                        _ => "text-muted",
                    };
                    bool isMe = string.Equals(person.Id, DefaultUserId, StringComparison.Ordinal);
                    bool isOrg = string.Equals(person.Id, ev.OrganizerId, StringComparison.Ordinal);

                    guestRows.Add(new Div
                    {
                        Class = "flex items-center gap-2.5",
                        Children =
                        [
                            new Avatar { Name = person.Name, Size = ControlSize.Small, Class = "size-6 text-[10px]" },
                            new Div
                            {
                                Class = "flex flex-1 flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(person.Name + (isMe ? " (you)" : ""))] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(isOrg ? "Organizer \u00b7 " + person.Role : person.Role)] },
                                ],
                            },
                            new Span { Class = BlockParts.Cn("text-[11px] font-medium shrink-0", statusClass), Children = [new UIText(FormatRsvpLabel(status))] },
                        ],
                    });
                }

                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 text-xs text-muted",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Users, "size-3.5"),
                                new UIText(ev.Attendees.Count.ToString(CultureInfo.InvariantCulture) + " guests \u00b7 " + goingCount.ToString(CultureInfo.InvariantCulture) + " going"),
                            ],
                        },
                        new Div { Class = "flex flex-col gap-2", Children = guestRows },
                    ],
                });
            }

            // Notes
            if (!string.IsNullOrEmpty(ev.Notes))
            {
                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Notes")] },
                        new Span { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(ev.Notes)] },
                    ],
                });
            }

            // Calendar switcher pills
            var calPills = new NodeList();
            for (int i = 0; i < owner._calendars.Count; i++)
            {
                var cal = owner._calendars[i];
                bool selected = string.Equals(cal.Id, ev.CalendarId, StringComparison.Ordinal);
                string hex = owner.ResolveCalendarHex(cal.Id);
                string cid = cal.Id;

                var pill = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 text-[11px] font-medium cursor-pointer transition-colors",
                        selected ? "border-foreground bg-surface-muted text-foreground" : "border-border-subtle bg-surface text-muted hover:text-foreground"),
                    OnClick = _ => owner.ChangeEventCalendar(evId, cid),
                    Children =
                    [
                        new Span { Class = "size-2 rounded-pill", Style = "background-color: " + hex + ";" },
                        new UIText(cal.Name),
                    ],
                };
                pill.Attributes["type"] = "button";
                calPills.Add(pill);
            }

            bodyChildren.Add(new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Calendar")] },
                    new Div { Class = "flex flex-wrap gap-1.5", Children = calPills },
                ],
            });

            var body = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-4 py-3.5 min-h-0",
                Children = bodyChildren,
            };

            var pane = new Div
            {
                Class = "flex flex-1 flex-col min-h-0",
                Children = [topBar, body],
            };
            pane.Attributes["data-slot"] = "arc-month-event-pane";
            return pane;
        }
    }

    /// <summary>Compact slide-over drawer for the right Day Schedule / Event / Form panel below 1060px container width.</summary>
    private sealed partial class RightDrawerLeaf : Component
    {
        public MonthCalendar Owner { get; set; } = null!;
        public State<bool> OpenState { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            if (!OpenState.Value) return new Fragment();
            _ = Version.Value;

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => OpenState.Value = false,
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close day schedule";

            var drawerHeader = new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-surface-raised/60 px-4 py-2 shrink-0",
                Children =
                [
                    new Span { Class = "text-xs font-semibold text-secondary", Children = [new UIText("Day schedule")] },
                    closeBtn,
                ],
            };

            var drawer = new Div
            {
                Class = "flex h-full w-[320px] max-w-[92%] flex-col min-w-0 min-h-0 border-l border-border bg-surface shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children =
                [
                    drawerHeader,
                    new Div
                    {
                        Class = "flex flex-1 flex-col min-h-0 overflow-y-auto",
                        Children = [RightPanelLeaf.BuildActiveLayer(Owner)],
                    },
                ],
            };
            drawer.Attributes["role"] = "dialog";
            drawer.Attributes["aria-label"] = "Day schedule";
            drawer.Attributes["data-slot"] = "arc-month-right-drawer";

            return new Div
            {
                Class = "@[1060px]:hidden! absolute inset-0 z-30 flex justify-end bg-scrim",
                OnPointerDown = _ => OpenState.Value = false,
                Children = [drawer],
            };
        }
    }

    private static UIButton BuildEventListRow(MonthCalendar owner, MonthCalendarEvent ev, DateOnly anchorDay, bool dimmed)
    {
        string calHex = owner.ResolveCalendarHex(ev.CalendarId);
        string evId = ev.Id;
        bool isDeclined = ev.Rsvp == MonthCalendarRsvp.No;
        bool isPending = ev.Rsvp == MonthCalendarRsvp.Pending;

        var metaParts = new List<string>(3);
        if (ev.Video is not null) metaParts.Add(ProviderLabel(ev.Video.Provider));
        else if (!string.IsNullOrEmpty(ev.Location)) metaParts.Add(ev.Location);
        if (isPending) metaParts.Add("Awaiting reply");
        if (isDeclined) metaParts.Add("Declined");

        var btn = new UIButton
        {
            Class = BlockParts.Cn(
                "flex w-full items-start gap-2.5 rounded-[10px] px-2 py-2 text-left cursor-pointer hover:bg-surface-muted transition-colors",
                dimmed ? "opacity-35" : null),
            OnClick = _ => owner.OpenEvent(evId, anchorDay),
            Children =
            [
                new Div
                {
                    Class = "flex w-[58px] shrink-0 flex-col text-[11.5px] tabular-nums",
                    Children =
                    [
                        new Span { Class = "font-medium text-foreground", Children = [new UIText(ev.StartMinute.HasValue ? FormatTime12(ev.StartMinute.Value) : "All day")] },
                        ev.StartMinute.HasValue
                            ? new Span { Class = "text-[10.5px] text-muted", Children = [new UIText(FormatDuration(ev.DurationMinutes))] }
                            : new Span(),
                    ],
                },
                new Span
                {
                    Class = BlockParts.Cn("mt-1.5 size-2 shrink-0 rounded-pill", isPending ? "opacity-50" : null),
                    Style = "background-color: " + calHex + ";",
                },
                new Div
                {
                    Class = "flex flex-1 flex-col min-w-0",
                    Children =
                    [
                        new Span
                        {
                            Class = BlockParts.Cn("text-xs font-medium truncate", isDeclined ? "text-muted line-through" : "text-foreground"),
                            Children = [new UIText(ev.Title)],
                        },
                        metaParts.Count > 0
                            ? new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(string.Join(" \u00b7 ", metaParts))] }
                            : new Span(),
                    ],
                },
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    /// <summary>Isolated Create / Edit event form leaf so form typing never rebuilds the calendar shell.</summary>
    private sealed partial class EventFormLeaf : Component
    {
        private readonly State<int> _rev = new(0);
        private string _title = "";
        private bool _allDay;
        private DateOnly _startDate;
        private DateOnly _endDate;
        private string _startTime = "10:00";
        private string _endTime = "11:00";
        private string _location = "";
        private bool _addZoom;
        private string _calendarId = "work";
        private string _notes = "";
        private string? _error;
        private bool _seeded;

        public MonthCalendar Owner { get; set; } = null!;
        public DateOnly InitialStart { get; set; }
        public DateOnly InitialEnd { get; set; }
        public MonthCalendarEvent? EditingEvent { get; set; }

        private void Touch() => _rev.Value = _rev.Peek() + 1;

        protected override Node Build()
        {
            _ = _rev.Value;
            if (!_seeded)
            {
                _seeded = true;
                if (EditingEvent is { } ev)
                {
                    _title = ev.Title;
                    _allDay = !ev.IsTimed;
                    _startDate = ev.StartDate;
                    _endDate = ev.EffectiveEndDate;
                    _startTime = ev.StartMinute.HasValue ? FormatTime24(ev.StartMinute.Value) : "10:00";
                    _endTime = ev.StartMinute.HasValue ? FormatTime24(ev.EffectiveEndMinute) : "11:00";
                    _location = ev.Location ?? "";
                    _addZoom = ev.Video is not null;
                    _calendarId = ev.CalendarId;
                    _notes = ev.Notes ?? "";
                }
                else
                {
                    _startDate = InitialStart;
                    _endDate = InitialEnd >= InitialStart ? InitialEnd : InitialStart;
                    _allDay = _endDate > _startDate;
                    _calendarId = Owner._calendars.Count > 0 ? Owner._calendars[0].Id : "work";
                }
            }

            bool isEdit = EditingEvent is not null;
            bool allDay = _allDay;
            string? err = _error;
            string dateLabel = _endDate > _startDate
                ? FormatShortDate(_startDate) + " to " + FormatShortDate(_endDate)
                : FormatLongDate(_startDate);

            var calPills = new NodeList();
            for (int i = 0; i < Owner._calendars.Count; i++)
            {
                var cal = Owner._calendars[i];
                bool selected = string.Equals(cal.Id, _calendarId, StringComparison.Ordinal);
                string hex = Owner.ResolveCalendarHex(cal.Id);
                string cid = cal.Id;

                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 text-[11px] font-medium cursor-pointer",
                        selected ? "border-foreground bg-surface-muted text-foreground" : "border-border-subtle bg-surface text-muted"),
                    OnClick = _ => { _calendarId = cid; Touch(); },
                    Children =
                    [
                        new Span { Class = "size-2 rounded-pill", Style = "background-color: " + hex + ";" },
                        new UIText(cal.Name),
                    ],
                };
                btn.Attributes["type"] = "button";
                calPills.Add(btn);
            }

            var header = new Div
            {
                Class = "flex items-center justify-between border-b border-border-subtle px-4 py-3 shrink-0",
                Children =
                [
                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(isEdit ? "Edit event" : "New event")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Class = "w-7 px-0",
                        OnClick = _ => Owner.BackToDayPanel(),
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                        Rest = new AttributeDictionary { ["aria-label"] = "Cancel" },
                    },
                ],
            };

            var prevDayBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-[6px] border border-border-subtle text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => { _startDate = _startDate.AddDays(-1); _endDate = _endDate.AddDays(-1); Touch(); },
                Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3")],
            };
            prevDayBtn.Attributes["type"] = "button";
            prevDayBtn.Attributes["aria-label"] = "Previous day";

            var nextDayBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-[6px] border border-border-subtle text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => { _startDate = _startDate.AddDays(1); _endDate = _endDate.AddDays(1); Touch(); },
                Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3")],
            };
            nextDayBtn.Attributes["type"] = "button";
            nextDayBtn.Attributes["aria-label"] = "Next day";

            var body = new Div
            {
                Class = "flex flex-1 flex-col gap-3 overflow-y-auto px-4 py-3.5 min-h-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Title")] },
                            new ArcInput
                            {
                                Value = _title,
                                ValueChanged = v => { _title = v; _error = null; Touch(); },
                                Placeholder = "Add a title",
                                Size = ControlSize.Small,
                                Invalid = !string.IsNullOrEmpty(err),
                                Rest = new AttributeDictionary { ["data-slot"] = "arc-month-form-title" },
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-xs text-foreground",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    BlockParts.Glyph(ArcIcons.Clock, "size-3.5 text-muted"),
                                    new Span { Class = "truncate", Children = [new UIText(dateLabel)] },
                                ],
                            },
                            new Div { Class = "flex items-center gap-1 shrink-0", Children = [prevDayBtn, nextDayBtn] },
                        ],
                    },
                    new ArcCheckbox
                    {
                        Label = "All day",
                        Checked = allDay,
                        OnCheckedChange = v => { _allDay = v; _error = null; Touch(); },
                    },
                    !allDay
                        ? new Div
                        {
                            Class = "grid grid-cols-2 gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-1",
                                    Children =
                                    [
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText("Starts (HH:mm)")] },
                                        new ArcInput { Value = _startTime, ValueChanged = v => { _startTime = v; _error = null; Touch(); }, Size = ControlSize.Small },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-1",
                                    Children =
                                    [
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText("Ends (HH:mm)")] },
                                        new ArcInput { Value = _endTime, ValueChanged = v => { _endTime = v; _error = null; Touch(); }, Size = ControlSize.Small },
                                    ],
                                },
                            ],
                        }
                        : new Span(),
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Location")] },
                            new ArcInput
                            {
                                Value = _location,
                                ValueChanged = v => { _location = v; Touch(); },
                                Placeholder = "Room, address or link",
                                Size = ControlSize.Small,
                            },
                        ],
                    },
                    new ArcCheckbox
                    {
                        Label = "Add a Zoom link",
                        Checked = _addZoom,
                        OnCheckedChange = v => { _addZoom = v; Touch(); },
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Calendar")] },
                            new Div { Class = "flex flex-wrap gap-1.5", Children = calPills },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Notes")] },
                            new ArcInput
                            {
                                Value = _notes,
                                ValueChanged = v => { _notes = v; Touch(); },
                                Placeholder = "Optional notes",
                                Size = ControlSize.Small,
                            },
                        ],
                    },
                    !string.IsNullOrEmpty(err)
                        ? new Span { Class = "text-xs font-medium text-danger", Children = [new UIText(err)] }
                        : new Span(),
                ],
            };

            var footer = new Div
            {
                Class = "flex items-center justify-end gap-2 border-t border-border-subtle px-4 py-2.5 shrink-0",
                Children =
                [
                    new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, OnClick = _ => Owner.BackToDayPanel(), Children = [new UIText("Cancel")] },
                    new ArcButton { Variant = ButtonVariant.Primary, Size = ControlSize.Small, OnClick = _ => HandleSave(), Children = [new UIText("Save event")], Rest = new AttributeDictionary { ["data-slot"] = "arc-month-form-save" } },
                ],
            };

            var form = new Div
            {
                Class = "flex flex-1 flex-col min-h-0",
                Children = [header, body, footer],
            };
            form.Attributes["data-slot"] = "arc-month-form-pane";
            return form;
        }

        private void HandleSave()
        {
            string title = _title.Trim();
            if (title.Length == 0)
            {
                _error = "Add a title";
                Touch();
                return;
            }

            int? startMin = null;
            int? endMin = null;
            if (!_allDay)
            {
                if (!TryParseTime24(_startTime, out int sm) || !TryParseTime24(_endTime, out int em) || em <= sm)
                {
                    _error = "End after it starts";
                    Touch();
                    return;
                }
                startMin = sm;
                endMin = em;
            }

            bool isEdit = EditingEvent is not null;
            string id = EditingEvent?.Id ?? ("evt-" + (Owner._nextIdSeq++).ToString(CultureInfo.InvariantCulture));
            MonthCalendarVideo? video = _addZoom
                ? (EditingEvent?.Video ?? new MonthCalendarVideo("zoom", "https://zoom.us/j/8904412" + Owner._nextIdSeq.ToString("0000", CultureInfo.InvariantCulture)))
                : null;

            var saved = new MonthCalendarEvent(
                id,
                title,
                _calendarId,
                _startDate,
                _endDate > _startDate ? _endDate : null,
                startMin,
                endMin,
                string.IsNullOrWhiteSpace(_location) ? null : _location.Trim(),
                EditingEvent?.OrganizerId,
                EditingEvent?.Rsvp ?? MonthCalendarRsvp.None,
                EditingEvent?.Attendees,
                video,
                string.IsNullOrWhiteSpace(_notes) ? null : _notes.Trim());

            Owner.SaveEvent(saved, isEdit);
        }
    }

    /// <summary>Isolated floating Undo / status toast leaf.</summary>
    private sealed partial class ToastLeaf : Component
    {
        public MonthCalendar Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var toast = Owner._toast;
            if (toast is null) return new Fragment();

            var children = new NodeList
            {
                new Span { Class = "truncate pr-1.5 text-xs font-medium", Children = [new UIText(toast.Message)] },
            };

            if (toast.UndoAction is not null)
            {
                var undoBtn = new UIButton
                {
                    Class = "shrink-0 rounded-[7px] px-2 py-1 text-xs font-semibold text-background hover:bg-background/15 cursor-pointer",
                    OnClick = _ => Owner.UndoLastAction(),
                    Children = [new UIText("Undo")],
                };
                undoBtn.Attributes["type"] = "button";
                undoBtn.Attributes["data-slot"] = "arc-month-toast-undo";
                children.Add(undoBtn);
            }

            if (!string.IsNullOrEmpty(toast.ActionLabel) && toast.OnAction is not null)
            {
                var action = toast.OnAction;
                var actionBtn = new UIButton
                {
                    Class = "shrink-0 rounded-[7px] px-2 py-1 text-xs font-semibold text-background hover:bg-background/15 cursor-pointer",
                    OnClick = _ => { Owner.DismissToast(); action(); },
                    Children = [new UIText(toast.ActionLabel)],
                };
                actionBtn.Attributes["type"] = "button";
                children.Add(actionBtn);
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-[7px] text-background/75 hover:bg-background/15 hover:text-background cursor-pointer",
                OnClick = _ => Owner.DismissToast(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Dismiss";
            children.Add(closeBtn);

            var pill = new Div
            {
                Class = "pointer-events-auto flex max-w-[calc(100%-32px)] items-center gap-1 rounded-[12px] bg-foreground pl-3.5 pr-1.5 py-1.5 text-background shadow-floating",
                Children = children,
            };
            pill.Attributes["role"] = "status";
            pill.Attributes["data-slot"] = "arc-month-toast";

            return new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-4 z-40 flex justify-center",
                Children = [pill],
            };
        }
    }

    /// <summary>Isolated Keyboard Shortcuts modal overlay leaf.</summary>
    private sealed partial class ShortcutsDialogLeaf : Component
    {
        private static int s_nextId;
        private readonly string _idBase = "arc-month-shortcuts-dialog-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);

        public MonthCalendar Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            if (!Owner._shortcutsOpen) return new Fragment();

            var rows = new NodeList();
            for (int i = 0; i < s_shortcuts.Length; i++)
            {
                var (keys, desc) = s_shortcuts[i];
                rows.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 border-t border-border-subtle py-2 text-xs",
                    Children =
                    [
                        new Span { Class = "text-secondary", Children = [new UIText(desc)] },
                        new Kbd { Text = keys },
                    ],
                });
            }

            string titleId = _idBase + "-title";
            var titleNode = new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Keyboard shortcuts")] };
            titleNode.Attributes["id"] = titleId;

            var dialog = new Div
            {
                Class = "w-full max-w-[400px] rounded-[16px] border border-border bg-surface-raised px-4 py-3.5 shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children =
                [
                    new Div
                    {
                        Class = "mb-2 flex items-center justify-between",
                        Children =
                        [
                            titleNode,
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Class = "w-7 px-0",
                                OnClick = _ => Owner.SetShortcutsOpen(false),
                                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                                Rest = new AttributeDictionary { ["aria-label"] = "Close" },
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col", Children = rows },
                ],
            };
            dialog.Attributes["role"] = "dialog";
            dialog.Attributes["aria-modal"] = "true";
            dialog.Attributes["aria-labelledby"] = titleId;
            dialog.Attributes["data-slot"] = "arc-month-shortcuts-dialog";

            var backdrop = new Div
            {
                Class = "absolute inset-0 z-50 flex items-center justify-center bg-scrim p-4",
                OnPointerDown = _ => Owner.SetShortcutsOpen(false),
                OnKeyDown = e =>
                {
                    if (e.Key == "Escape")
                    {
                        e.PreventDefault();
                        Owner.SetShortcutsOpen(false);
                    }
                },
                Children = [dialog],
            };

            return new FocusScope
            {
                Active = true,
                Loop = true,
                Trapped = true,
                Children = [backdrop],
            };
        }
    }
}
