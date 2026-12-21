using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Legacy compact event item descriptor kept for API compatibility.</summary>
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

/// <summary>Calendar source / layer definition in <see cref="WeekCalendar"/> (e.g. Northwind, Personal, Marcus Johnson).</summary>
public sealed record WeekCalendarSource(
    string Id,
    string Name,
    string ColorTone,
    string Account,
    bool DefaultHidden = false,
    bool ReadOnly = false);

/// <summary>Attendee entry on a <see cref="WeekCalendarEvent"/>.</summary>
public sealed record WeekCalendarAttendee(
    string Name,
    string Email,
    string Status = "yes",
    bool IsOrganizer = false);

/// <summary>Video conference metadata attached to a <see cref="WeekCalendarEvent"/>.</summary>
public sealed record WeekCalendarConference(
    string Provider,
    string Url);

/// <summary>Full-fidelity scheduled event inside <see cref="WeekCalendar"/> matching official Arc UI.</summary>
public sealed record WeekCalendarEvent(
    string Id,
    string Title,
    string CalendarId,
    DateOnly Date,
    int StartMinute,
    int EndMinute,
    bool IsAllDay = false,
    int SpanDays = 1,
    string? Location = null,
    string? Description = null,
    string? Rsvp = null,
    WeekCalendarConference? Conference = null,
    IReadOnlyList<WeekCalendarAttendee>? Attendees = null);

/// <summary>
/// Full-page Week Calendar screen (1:1 port of official <c>uiarc.dev/components/screens/week-calendar</c>):
/// <para>
/// Features a responsive top toolbar (Today / Prev / Next stepper, live date range title, 5 view modes
/// <c>Week</c> / <c>Work week</c> / <c>3 days</c> / <c>Day</c> / <c>Agenda</c>, <c>+ New event</c>),
/// responsive left sidebar with interactive mini-month navigator, grouped My Calendars toggles, and
/// Teammates read-only overlay toggles (hatched busy blocks), plus a single retained 60fps
/// <see cref="DrawingSurface"/> rendering the sticky day header, collapsible multi-day all-day strip,
/// hourly grid with current-time <c>now</c> indicator, automatic overlap column packing, direct pointer
/// drag-to-create / drag-to-move / drag-to-resize with zero VDOM rebuilds, floating Event Popover with
/// inline RSVP &amp; conference copy, Agenda view, and Undo toast.
/// </para>
/// </summary>
public sealed partial class WeekCalendar : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_dashedPendingStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round, 4f, [4f, 3f]);
    private static readonly Stroke s_dashedOriginStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round, 4f, [4f, 3f]);
    private static readonly Stroke s_agendaDashedBarStroke = new(3f, StrokeCap.Round, StrokeJoin.Round, 4f, [5f, 4f]);
    private static readonly Stroke s_thinIconStroke = new(1.35f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_hatchStroke = new(1f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_strikeStroke = new(1.1f);
    private static readonly Stroke s_ringStroke = new(1.5f);
    private static readonly Stroke s_selectedThinStroke = new(1.25f);
    private static readonly Stroke s_cardSepStroke = new(1f);

    private static readonly SegmentedOption[] s_viewOptions =
    [
        new("week", "Week"),
        new("workweek", "Work week"),
        new("3day", "3 days"),
        new("day", "Day"),
        new("agenda", "Agenda"),
    ];

    private static readonly DateOnly s_defaultAnchorWeek = new(2026, 11, 9); // Monday, Nov 9, 2026
    private static readonly DateOnly s_defaultToday = new(2026, 11, 12);     // Thursday, Nov 12, 2026
    private const int DefaultNowMinutes = 12 * 60 + 15;                       // 12:15 PM

    private static readonly string[] s_weekdayShort = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private static readonly string[] s_weekdayNarrow = ["S", "M", "T", "W", "T", "F", "S"];
    private static readonly string[] s_weekdayLong = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
    private static readonly string[] s_monthShort = ["", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static readonly string[] s_dayNumbers =
    [
        "", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10",
        "11", "12", "13", "14", "15", "16", "17", "18", "19", "20",
        "21", "22", "23", "24", "25", "26", "27", "28", "29", "30", "31",
    ];
    private static readonly string[] s_hourShortLabels =
    [
        "12 AM", "1 AM", "2 AM", "3 AM", "4 AM", "5 AM", "6 AM", "7 AM", "8 AM", "9 AM", "10 AM", "11 AM",
        "12 PM", "1 PM", "2 PM", "3 PM", "4 PM", "5 PM", "6 PM", "7 PM", "8 PM", "9 PM", "10 PM", "11 PM", "12 AM",
    ];

    // Precomputed OKLCH tone colors (zero trig math per paint!)
    private static readonly Color s_toneSkyLight = Oklch.ToColor(0.60, 0.16, 232);
    private static readonly Color s_toneSkyDark = Oklch.ToColor(0.72, 0.14, 232);
    private static readonly Color s_toneVioletLight = Oklch.ToColor(0.56, 0.18, 285);
    private static readonly Color s_toneVioletDark = Oklch.ToColor(0.70, 0.16, 285);
    private static readonly Color s_toneTealLight = Oklch.ToColor(0.55, 0.13, 185);
    private static readonly Color s_toneTealDark = Oklch.ToColor(0.70, 0.12, 185);
    private static readonly Color s_toneRoseLight = Oklch.ToColor(0.58, 0.18, 12);
    private static readonly Color s_toneRoseDark = Oklch.ToColor(0.70, 0.16, 12);
    private static readonly Color s_toneGreenLight = Oklch.ToColor(0.55, 0.15, 150);
    private static readonly Color s_toneGreenDark = Oklch.ToColor(0.70, 0.14, 150);
    private static readonly Color s_toneAmberLight = Oklch.ToColor(0.64, 0.16, 72);
    private static readonly Color s_toneAmberDark = Oklch.ToColor(0.75, 0.14, 72);
    private static readonly Color s_toneOrchidLight = Oklch.ToColor(0.58, 0.16, 326);
    private static readonly Color s_toneOrchidDark = Oklch.ToColor(0.70, 0.15, 326);
    private static readonly Color s_nowLight = Oklch.ToColor(0.58, 0.22, 25);
    private static readonly Color s_nowDark = Oklch.ToColor(0.68, 0.21, 25);

    private const float HeaderRowHeight = 54f;
    private const float AllDayLaneHeight = 23f;
    private const float AllDayPadV = 6f;
    private const float HourRowHeight = 48f;
    private const float PxPerMinute = HourRowHeight / 60f;
    private const float WideGutterWidth = 64f;
    private const float NarrowGutterWidth = 56f;
    private const float MinMultiDayColWidth = 72f;
    private const float ResizeHandleZone = 10f;
    private const float DragSlopPx = 4f;
    private const int MaxCollapsedAllDayLanes = 2;
    private const double HoverRatePerSec = 16.0;

    /// <summary>Default calendar sources matching official Arc UI (Northwind, iCloud, and Teammates).</summary>
    public static IReadOnlyList<WeekCalendarSource> DefaultCalendars { get; } = CreateDefaultCalendars();

    /// <summary>Creates the official default week dataset (Nov 9–15, 2026 plus adjacent weeks).</summary>
    public static List<WeekCalendarEvent> CreateDefaultEvents() => BuildDefaultEvents();

    // Isolated leaf signals — NEVER read .Value inside WeekCalendar.Build() so the main shell builds once!
    private State<string> _headerTitleState = new("");
    private State<string> _headerWeekState = new("");
    private State<string> _viewModeState = new("week");
    private State<bool> _canTodayState = new(false);
    private readonly State<int> _sidebarVersionState = new(0);
    private readonly State<InspectorSnapshot?> _inspectorState = new((InspectorSnapshot?)null);
    private readonly State<ToastSnapshot?> _toastState = new((ToastSnapshot?)null);
    private readonly State<bool> _compactCalendarsOpenState = new(false);
    private readonly State<string> _announcementState = new("");

    private readonly Ref<Element> _surfaceRef = new();

    // Cached delegates (zero per-frame delegate allocation)
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // Core mutable calendar state (mutated directly without rebuilding WeekCalendar)
    private List<WeekCalendarSource> _calendars = new(DefaultCalendars);
    private Dictionary<string, WeekCalendarSource> _calendarMap = new(StringComparer.Ordinal);
    private List<WeekCalendarEvent> _events = CreateDefaultEvents();
    private HashSet<string> _hiddenCalendars = new(StringComparer.Ordinal);
    private List<WeekCalendarEvent>? _undoSnapshot;
    private string? _undoSelectedId;

    private string _viewMode = "week";
    private DateOnly _today = s_defaultToday;
    private DateOnly _anchorDate = s_defaultToday;
    private DateOnly _cursorDate = s_defaultToday;
    private DateOnly _miniMonth = new(2026, 11, 1);
    private DateOnly[] _visibleDays = Array.Empty<DateOnly>();
    private bool _allDayExpanded;
    private string? _selectedEventId;
    private string? _hoveredEventId;
    private int _hoveredDayHeader = -1;
    private int _hoverSlotDay = -1;
    private int _hoverSlotMinute = -1;
    private bool _surfaceFocused;

    // Direct pointer manipulation state (0 VDOM rebuilds during drag!)
    private PointerDragSession<DragOrigin> _dragSession;
    private ActiveDragPreview _activeDrag;
    private float _lastSurfaceWidth = 900f;
    private float _lastSurfaceHeight = 720f;
    private float _lastAllDayHeight = 52f;
    private float _lastGutterWidth = WideGutterWidth;

    // Hit-test caches populated during Paint (surface-local coordinates)
    private readonly Dictionary<string, Rect> _eventRects = new(StringComparer.Ordinal);
    private readonly List<EventHitBox> _eventHitBoxes = new(64);
    private readonly List<AllDayHitBox> _allDayHitBoxes = new(16);
    private readonly List<AgendaHitBox> _agendaHitBoxes = new(64);
    private Rect[] _dayHeaderRects = Array.Empty<Rect>();
    private Rect _allDayToggleRect;
    private bool _hasAllDayToggle;
    private Rect _allDayMoreRect;
    private bool _hasAllDayMore;

    // 60Hz zero-rebuild animation state (zero idle timers when settled!)
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private double _paneSlideX;
    private double _paneSlideVel;
    private double _hoverSlotAlpha;
    private readonly Dictionary<string, double> _eventHoverAlpha = new(StringComparer.Ordinal);
    private readonly List<string> _hoverKeysScratch = new(8);
    private readonly List<string> _hoverRemoveScratch = new(4);
    private string _lastCursor = "default";

    // Cached layout results & reusable scratch buffers (zero per-paint allocations!)
    private bool _layoutDirty = true;
    private int _layoutVersion;
    private int _cachedStartHour = -1;
    private int _cachedEndHour = -1;

    // Retained DisplayList caches for static time-grid chrome & drag-time static events
    private readonly record struct TimeGridChromeKey(
        int GridWidthTenths,
        int GridHeightTenths,
        int ColCount,
        bool IsDark,
        int FirstDayNumber,
        int StartHour,
        int EndHour,
        int SlideXTenths);

    private readonly record struct DragEventsCacheKey(
        int WidthTenths,
        int HeightTenths,
        int ColCount,
        bool IsDark,
        int LayoutVersion,
        int StartHour,
        int EndHour,
        int TodayDayNumber,
        int NowMinutes,
        string? DraggedEventId,
        string? SelectedEventId);

    private readonly DrawingContext _cacheDc = new(0);
    private TimeGridChromeKey _timeGridChromeKey;
    private DisplayList? _cachedTimeGridChrome;
    private DragEventsCacheKey _dragEventsKey;
    private DisplayList? _cachedDragEvents;
    private AllDayLayout _cachedAllDayLayout = new(new List<AllDayBar>(0), 0);
    private List<PlacedTimedEvent>[] _cachedDayPlacements = Array.Empty<List<PlacedTimedEvent>>();
    private List<WeekCalendarEvent>[] _cachedAgendaDayEvents = Array.Empty<List<WeekCalendarEvent>>();
    private readonly Dictionary<DateOnly, int> _scratchDayIndexMap = new(8);
    private readonly List<int> _scratchLaneEnds = new(4);
    private readonly List<WeekCalendarEvent> _scratchDayItems = new(16);
    private readonly Dictionary<string, (int Col, int Span, int Cols)> _scratchPlacements = new(16, StringComparer.Ordinal);
    private readonly List<WeekCalendarEvent> _scratchCluster = new(8);
    private readonly List<List<WeekCalendarEvent>> _scratchColumns = new(4);

    // Cached TextLayouts & formatting caches (zero re-shaping on theme switch, zero per-paint string allocs)
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(256);
    private readonly Dictionary<int, string> _timeFullCache = new(64);
    private readonly Dictionary<long, string> _timeRangeCache = new(64);
    private readonly Dictionary<string, AvatarVisualCache> _avatarVisualCache = new(32, StringComparer.Ordinal);

    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private int _nextCreatedCounter;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public WeekCalendar()
    {
        _paintDelegate = PaintSurface;
        _measureDelegate = MeasureSurface;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerDownDelegate = HandlePointerDown;
        _pointerUpDelegate = HandlePointerUp;
        _pointerCancelDelegate = HandlePointerCancel;
        _pointerLeaveDelegate = _ => ClearHover();
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Configuration Properties ----
    public string Title { get; set; } = "Week calendar";
    public string DefaultView { get; set; } = "week";
    public DateOnly? DefaultDate { get; set; }
    public DateOnly? TodayDate { get; set; }
    public int NowMinutes { get; set; } = DefaultNowMinutes;
    public int StartHour { get; set; } = 8;
    public int EndHour { get; set; } = 21;
    public string TimeZoneLabel { get; set; } = "PST";
    public IReadOnlyList<WeekCalendarSource>? Calendars { get; set; }
    public IReadOnlyList<WeekCalendarEvent>? InitialEvents { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<WeekCalendar>? OnReady { get; set; }
    public Action<string>? OnViewChange { get; set; }
    public Action<WeekCalendarEvent>? OnEventCreate { get; set; }
    public Action<WeekCalendarEvent>? OnEventUpdate { get; set; }
    public Action<WeekCalendarEvent>? OnEventDelete { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Inspection Properties ----
    public string ActiveView => _viewMode;
    public DateOnly AnchorDate => _anchorDate;
    public DateOnly MiniMonth => _miniMonth;
    public IReadOnlyList<DateOnly> VisibleDays => _visibleDays;
    public string? SelectedEventId => _selectedEventId;
    public bool HasUndoToast => _toastState.Peek() is not null;
    public bool IsInspectorOpen => _inspectorState.Peek() is not null;
    public bool IsDragActive => _activeDrag.Kind != DragKind.None;
    public string? ActiveDragLabel => _activeDrag.Kind != DragKind.None ? _activeDrag.Label : null;
    public IReadOnlyList<WeekCalendarEvent> Events => _events;
    public IReadOnlyCollection<string> HiddenCalendarIds => _hiddenCalendars;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private int EffectiveStartHour => Math.Clamp(StartHour, 0, 22);
    private int EffectiveEndHour => Math.Clamp(EndHour, EffectiveStartHour + 2, 24);
    private int DayStartMinute => EffectiveStartHour * 60;
    private int DayEndMinute => EffectiveEndHour * 60;

    // ----------------------------------------------------------------- Lifecycle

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
        if (_dragSession.IsActive)
        {
            _dragSession.End();
        }
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _themeChangedDelegate;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _calendars = Calendars is { Count: > 0 } ? new List<WeekCalendarSource>(Calendars) : new List<WeekCalendarSource>(DefaultCalendars);
        _calendarMap = new Dictionary<string, WeekCalendarSource>(_calendars.Count, StringComparer.Ordinal);
        _hiddenCalendars = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _calendars.Count; i++)
        {
            var c = _calendars[i];
            _calendarMap[c.Id] = c;
            if (c.DefaultHidden)
            {
                _hiddenCalendars.Add(c.Id);
            }
        }

        _events = InitialEvents is not null ? new List<WeekCalendarEvent>(InitialEvents) : CreateDefaultEvents();
        _today = TodayDate ?? s_defaultToday;
        _anchorDate = DefaultDate ?? _today;
        _cursorDate = _anchorDate;
        _miniMonth = new DateOnly(_anchorDate.Year, _anchorDate.Month, 1);
        _viewMode = NormalizeView(DefaultView);
        _viewModeState = new(_viewMode);

        RecomputeVisibleDays();
        SyncHeaderSignals(seed: true);
    }

    // ----------------------------------------------------------------- Build (runs once!)

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        // Top Toolbar (lightweight DOM with isolated leaf states — zero WeekCalendar rebuilds!)
        var toolbarLeft = new Div
        {
            Class = "flex items-center gap-2 min-w-0 shrink-0 flex-wrap",
            Children =
            [
                new TodayButtonLeaf
                {
                    CanTodayState = _canTodayState,
                    OnClick = GoToday,
                },
                BuildStepper(),
                new Div
                {
                    Class = "flex items-baseline gap-2 min-w-0 ml-0.5",
                    Children =
                    [
                        UIText.Bind(() => _headerTitleState.Value)
                            .WithClass("text-[15px] font-semibold tracking-tight text-foreground whitespace-nowrap tabular-nums"),
                        UIText.Bind(() => _headerWeekState.Value)
                            .WithClass("hidden @[460px]:inline! text-xs font-medium text-muted tabular-nums whitespace-nowrap shrink-0"),
                    ],
                },
            ],
        };

        var compactCalBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Class = "@[900px]:hidden! shrink-0",
            OnClick = _ => _compactCalendarsOpenState.Value = !_compactCalendarsOpenState.Peek(),
            Rest = new AttributeDictionary { ["data-slot"] = "arc-week-calendar-sidebar-toggle" },
            Children =
            [
                BlockParts.Glyph(ArcIcons.SlidersHorizontal, "size-3.5"),
                new UIText("Calendars"),
            ],
        };

        var newEventBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Small,
            Class = "shrink-0",
            OnClick = _ => CreateQuickEventAtNextFreeSlot(),
            Rest = new AttributeDictionary { ["aria-keyshortcuts"] = "N" },
            Children =
            [
                BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                new UIText("New event"),
            ],
        };

        var toolbarRight = new Div
        {
            Class = "flex items-center gap-2 flex-wrap min-w-0 max-w-full",
            Children =
            [
                new ViewSwitchLeaf
                {
                    Options = s_viewOptions,
                    ViewState = _viewModeState,
                    OnSelect = SetView,
                },
                compactCalBtn,
                newEventBtn,
            ],
        };

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-x-3 gap-y-2 flex-wrap min-w-0",
            Children = [toolbarLeft, toolbarRight],
        };
        toolbar.Attributes["data-slot"] = "arc-week-calendar-toolbar";

        // Retained 60fps DrawingSurface (handles Time Grid + All-day strip + Agenda view!)
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = Title,
            OnPointerMove = _pointerMoveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        surface.Attributes["data-slot"] = "arc-week-calendar-surface";

        var surfaceScroller = new Div
        {
            Class = "h-full w-full overflow-auto",
            Children = [surface],
        };

        var mainStage = new Div
        {
            Class = "relative flex-1 min-w-0 min-h-0 bg-surface overflow-hidden",
            Children =
            [
                surfaceScroller,
                new CompactCalendarsPopoverLeaf
                {
                    Owner = this,
                    OpenState = _compactCalendarsOpenState,
                    VersionState = _sidebarVersionState,
                },
                new InspectorLeaf
                {
                    Owner = this,
                    InspectorState = _inspectorState,
                },
                new ToastLeaf
                {
                    ToastState = _toastState,
                    OnUndo = UndoLastChange,
                    OnDismiss = DismissToast,
                },
            ],
        };

        var frame = new Div
        {
            Class = "flex w-full h-[740px] min-w-0 overflow-hidden rounded-panel border border-border bg-surface",
            Children =
            [
                new SidebarLeaf
                {
                    Owner = this,
                    VersionState = _sidebarVersionState,
                },
                mainStage,
            ],
        };

        var announcer = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(() => _announcementState.Value)],
        };
        announcer.Attributes["data-slot"] = "arc-block-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = new Div
        {
            Children = [toolbar, frame, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-week-calendar",
            "@container flex flex-col gap-3 w-full min-w-0 text-foreground",
            Class,
            Rest);
    }

    private Div BuildStepper()
    {
        var prevBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "px-1.5",
            OnClick = _ => Navigate(-1),
            Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-4")],
            Rest = new AttributeDictionary { ["aria-label"] = "Previous" },
        };
        var nextBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "px-1.5",
            OnClick = _ => Navigate(1),
            Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-4")],
            Rest = new AttributeDictionary { ["aria-label"] = "Next" },
        };
        return new Div
        {
            Class = "flex items-center gap-0.5",
            Children = [prevBtn, nextBtn],
        };
    }

    // ----------------------------------------------------------------- Public & Programmatic Actions (0 WeekCalendar rebuilds!)

    /// <summary>Switches between <c>week</c>, <c>workweek</c>, <c>3day</c>, <c>day</c>, and <c>agenda</c> views.</summary>
    public void SetView(string viewMode)
    {
        string normalized = NormalizeView(viewMode);
        if (string.Equals(normalized, _viewMode, StringComparison.Ordinal))
        {
            return;
        }

        _viewMode = normalized;
        _viewModeState.Value = normalized;
        if (normalized is "day" or "3day")
        {
            _anchorDate = _cursorDate;
        }

        _hoveredEventId = null;
        _hoverSlotDay = -1;
        _hoverSlotMinute = -1;
        RecomputeVisibleDays();
        SyncHeaderSignals();
        BumpSidebar();
        OnViewChange?.Invoke(normalized);
        _announcementState.Value = "Switched calendar view to " + ViewDisplayName(normalized);
        InvalidateSurfaceLayout();
    }

    /// <summary>Steps backward (<paramref name="direction"/> &lt; 0) or forward (&gt; 0) by one visible span.</summary>
    public void Navigate(int direction)
    {
        if (direction == 0) return;
        int sign = Math.Sign(direction);
        int step = _viewMode switch
        {
            "day" => 1,
            "3day" => 3,
            _ => 7,
        };

        _anchorDate = _anchorDate.AddDays(sign * step);
        _cursorDate = _cursorDate.AddDays(sign * step);
        _miniMonth = new DateOnly(_anchorDate.Year, _anchorDate.Month, 1);

        CloseInspector();
        RecomputeVisibleDays();
        SyncHeaderSignals();
        BumpSidebar();
        _announcementState.Value = _headerTitleState.Peek();

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _paneSlideX = sign * 52.0;
            _paneSlideVel = 0.0;
            EnsureLoop();
        }
        InvalidateSurfaceLayout();
    }

    /// <summary>Jumps back to Today.</summary>
    public void GoToday()
    {
        int dir = _today.CompareTo(_visibleDays.Length > 0 ? _visibleDays[0] : _anchorDate);
        _anchorDate = _today;
        _cursorDate = _today;
        _miniMonth = new DateOnly(_today.Year, _today.Month, 1);

        CloseInspector();
        RecomputeVisibleDays();
        SyncHeaderSignals();
        BumpSidebar();
        _announcementState.Value = "Jumped to today, " + FormatLongDate(_today);

        if (dir != 0 && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _paneSlideX = Math.Sign(dir) * 44.0;
            _paneSlideVel = 0.0;
            EnsureLoop();
        }
        InvalidateSurfaceLayout();
    }

    /// <summary>Jumps the calendar view to include <paramref name="date"/>.</summary>
    public void JumpToDate(DateOnly date)
    {
        int dir = date.CompareTo(_visibleDays.Length > 0 ? _visibleDays[0] : _anchorDate);
        _anchorDate = date;
        _cursorDate = date;
        _miniMonth = new DateOnly(date.Year, date.Month, 1);

        CloseInspector();
        RecomputeVisibleDays();
        SyncHeaderSignals();
        BumpSidebar();
        _announcementState.Value = "Showing " + FormatLongDate(date);

        if (dir != 0 && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _paneSlideX = Math.Sign(dir) * 36.0;
            _paneSlideVel = 0.0;
            EnsureLoop();
        }
        InvalidateSurfaceLayout();
    }

    /// <summary>Navigates the sidebar mini-month backward or forward by <paramref name="deltaMonths"/>.</summary>
    public void ShiftMiniMonth(int deltaMonths)
    {
        _miniMonth = _miniMonth.AddMonths(deltaMonths);
        BumpSidebar();
    }

    /// <summary>Toggles visibility of a calendar or teammate overlay by ID.</summary>
    public void ToggleCalendar(string calendarId)
    {
        if (string.IsNullOrEmpty(calendarId)) return;

        bool nowVisible;
        if (_hiddenCalendars.Contains(calendarId))
        {
            _hiddenCalendars.Remove(calendarId);
            nowVisible = true;
        }
        else
        {
            _hiddenCalendars.Add(calendarId);
            nowVisible = false;
            if (_selectedEventId is not null)
            {
                var sel = FindEvent(_selectedEventId);
                if (sel is not null && string.Equals(sel.CalendarId, calendarId, StringComparison.Ordinal))
                {
                    CloseInspector();
                }
            }
        }

        string name = _calendarMap.TryGetValue(calendarId, out var cal) ? cal.Name : calendarId;
        _announcementState.Value = name + (nowVisible ? " shown" : " hidden");
        _layoutDirty = true;
        BumpSidebar();
        InvalidateSurfaceLayout();
    }

    /// <summary>Selects an event and opens the floating Event Popover / Inspector.</summary>
    public void OpenEvent(string eventId)
    {
        var ev = FindEvent(eventId);
        if (ev is null) return;
        _selectedEventId = ev.Id;
        _compactCalendarsOpenState.Value = false;
        PublishInspector(ev, isNew: false);
        InvalidateSurfacePaint();
    }

    /// <summary>Closes the floating Event Popover / Inspector.</summary>
    public void CloseInspector()
    {
        if (_inspectorState.Peek() is not null)
        {
            _inspectorState.Value = null;
        }
    }

    /// <summary>Updates an event's RSVP response (<c>yes</c>, <c>maybe</c>, <c>no</c>).</summary>
    public void SetEventRsvp(string eventId, string rsvp)
    {
        var existing = FindEvent(eventId);
        if (existing is null) return;

        string normalized = rsvp.ToLowerInvariant() switch
        {
            "yes" => "yes",
            "maybe" => "maybe",
            "no" => "no",
            _ => "pending",
        };
        if (string.Equals(existing.Rsvp, normalized, StringComparison.Ordinal)) return;

        var updated = existing with { Rsvp = normalized };
        ReplaceEvent(existing, updated, recordUndo: true, toastMessage: normalized switch
        {
            "yes" => "Accepted " + existing.Title,
            "maybe" => "Marked Maybe for " + existing.Title,
            "no" => "Declined " + existing.Title,
            _ => "Reset RSVP for " + existing.Title,
        });
    }

    /// <summary>Renames an existing event.</summary>
    public void UpdateEventTitle(string eventId, string newTitle)
    {
        var existing = FindEvent(eventId);
        if (existing is null || IsReadOnlyEvent(existing)) return;

        string cleaned = string.IsNullOrWhiteSpace(newTitle) ? "Untitled event" : newTitle.Trim();
        if (string.Equals(existing.Title, cleaned, StringComparison.Ordinal)) return;

        var updated = existing with { Title = cleaned };
        ReplaceEvent(existing, updated, recordUndo: false, toastMessage: null);
        _announcementState.Value = "Renamed to " + cleaned;
    }

    /// <summary>Reassigns an existing event to a different writable calendar.</summary>
    public void UpdateEventCalendar(string eventId, string calendarId)
    {
        var existing = FindEvent(eventId);
        if (existing is null || IsReadOnlyEvent(existing)) return;
        if (!_calendarMap.TryGetValue(calendarId, out var cal) || cal.ReadOnly) return;
        if (string.Equals(existing.CalendarId, calendarId, StringComparison.Ordinal)) return;

        var updated = existing with { CalendarId = calendarId };
        ReplaceEvent(existing, updated, recordUndo: true, toastMessage: "Moved " + existing.Title + " to " + cal.Name);
    }

    /// <summary>Shifts an event's day/time/duration and records an Undo snapshot.</summary>
    public void ShiftEventSchedule(string eventId, int deltaDays, int deltaStartMinutes, int deltaDurationMinutes)
    {
        var existing = FindEvent(eventId);
        if (existing is null || IsReadOnlyEvent(existing)) return;

        DateOnly nextDate = existing.Date.AddDays(deltaDays);
        int nextStart = existing.StartMinute;
        int nextEnd = existing.EndMinute;

        if (!existing.IsAllDay)
        {
            int dur = Math.Max(15, existing.EndMinute - existing.StartMinute);
            if (deltaDurationMinutes != 0)
            {
                int maxDur = Math.Max(15, DayEndMinute - existing.StartMinute);
                dur = Math.Clamp(dur + deltaDurationMinutes, 15, maxDur);
                nextEnd = Math.Clamp(existing.StartMinute + dur, Math.Min(existing.StartMinute + 15, DayEndMinute), DayEndMinute);
            }
            if (deltaStartMinutes != 0)
            {
                int maxStart = Math.Max(DayStartMinute, DayEndMinute - dur);
                nextStart = Math.Clamp(existing.StartMinute + deltaStartMinutes, DayStartMinute, maxStart);
                nextEnd = Math.Min(DayEndMinute, nextStart + dur);
            }
        }

        if (nextDate == existing.Date && nextStart == existing.StartMinute && nextEnd == existing.EndMinute)
        {
            return;
        }

        var updated = existing with { Date = nextDate, StartMinute = nextStart, EndMinute = nextEnd };
        string msg = existing.IsAllDay
            ? "Moved " + existing.Title + " to " + FormatShortDate(nextDate)
            : "Moved " + existing.Title + " to " + FormatShortDate(nextDate) + ", " + FormatTimeRange(nextStart, nextEnd);
        ReplaceEvent(existing, updated, recordUndo: true, toastMessage: msg);
    }

    /// <summary>Deletes an event and surfaces the Undo toast.</summary>
    public void DeleteEvent(string eventId)
    {
        int idx = FindEventIndex(eventId);
        if (idx < 0) return;

        var ev = _events[idx];
        if (IsReadOnlyEvent(ev)) return;

        SaveUndoSnapshot();
        _events.RemoveAt(idx);
        _selectedEventId = null;
        _layoutDirty = true;
        CloseInspector();
        OnEventDelete?.Invoke(ev);

        string msg = "Deleted " + ev.Title;
        ShowToast(msg);
        if (ev.IsAllDay || string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            InvalidateSurfaceLayout();
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    /// <summary>Restores the last event snapshot before a move, resize, create, RSVP, or delete.</summary>
    public void UndoLastChange()
    {
        if (_undoSnapshot is null) return;

        _events = _undoSnapshot;
        _selectedEventId = _undoSelectedId;
        _undoSnapshot = null;
        _undoSelectedId = null;
        _layoutDirty = true;
        _toastState.Value = null;

        if (_selectedEventId is not null && FindEvent(_selectedEventId) is { } restored)
        {
            if (_inspectorState.Peek() is not null)
            {
                PublishInspector(restored, isNew: false);
            }
        }
        else
        {
            CloseInspector();
        }

        _announcementState.Value = "Undid last schedule change";
        InvalidateSurfaceLayout();
    }

    /// <summary>Creates a new 1-hour event at the next free slot on the active day and opens the Event Popover.</summary>
    public void CreateQuickEventAtNextFreeSlot()
    {
        if (string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            SetView("week");
        }

        DateOnly day = Array.IndexOf(_visibleDays, _cursorDate) >= 0
            ? _cursorDate
            : (_visibleDays.Length > 0 ? _visibleDays[0] : _today);

        int startMin = Math.Clamp(day == _today ? ((NowMinutes + 29) / 30) * 30 : 10 * 60, DayStartMinute, DayEndMinute - 60);
        for (int tries = 0; tries < 16 && startMin + 60 <= DayEndMinute; tries++)
        {
            bool busy = false;
            for (int i = 0; i < _events.Count; i++)
            {
                var e = _events[i];
                if (!e.IsAllDay && e.Date == day && !_hiddenCalendars.Contains(e.CalendarId)
                    && e.StartMinute < startMin + 60 && e.EndMinute > startMin)
                {
                    busy = true;
                    break;
                }
            }
            if (!busy) break;
            startMin += 30;
        }
        if (startMin + 60 > DayEndMinute)
        {
            startMin = Math.Clamp(10 * 60, DayStartMinute, DayEndMinute - 60);
        }

        CommitNewEvent(day, startMin, startMin + 60);
    }

    /// <summary>Toggles expanded/collapsed state of the All-day event strip.</summary>
    public void ToggleAllDayExpanded()
    {
        _allDayExpanded = !_allDayExpanded;
        _announcementState.Value = _allDayExpanded ? "Expanded all-day events" : "Collapsed all-day events";
        InvalidateSurfaceLayout();
    }

    // ---- Internal Test Hit-Test Helpers ----

    internal bool TryGetEventRect(string eventId, out Rect rect)
        => _eventRects.TryGetValue(eventId, out rect);

    internal bool TryGetSlotPoint(int dayIndex, int minuteOfDay, out Point surfaceLocalPoint)
    {
        int colCount = Math.Max(1, _visibleDays.Length);
        if (dayIndex < 0 || dayIndex >= colCount)
        {
            surfaceLocalPoint = default;
            return false;
        }
        float gutterW = _lastGutterWidth;
        float gridW = MathF.Max(60f, _lastSurfaceWidth - gutterW);
        float colW = gridW / colCount;
        float gridTop = HeaderRowHeight + _lastAllDayHeight;
        int clampedMin = Math.Clamp(minuteOfDay, DayStartMinute, DayEndMinute);
        float x = gutterW + (dayIndex + 0.5f) * colW;
        float y = gridTop + (clampedMin - DayStartMinute) * PxPerMinute;
        surfaceLocalPoint = new Point(x, y);
        return true;
    }

    internal bool TryGetAllDayToggleRect(out Rect rect)
    {
        if (_hasAllDayToggle)
        {
            rect = _allDayToggleRect;
            return true;
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Internal Mutation Helpers

    private void CommitNewEvent(DateOnly day, int startMinute, int endMinute)
    {
        SaveUndoSnapshot();
        string calId = ResolveDefaultWritableCalendarId();
        string id = "ev-new-" + (++_nextCreatedCounter).ToString(CultureInfo.InvariantCulture);
        var created = new WeekCalendarEvent(
            id,
            "New event",
            calId,
            day,
            startMinute,
            Math.Max(startMinute + 15, endMinute));

        _events.Add(created);
        _selectedEventId = created.Id;
        _layoutDirty = true;
        OnEventCreate?.Invoke(created);
        PublishInspector(created, isNew: true);
        ShowToast("Created New event · " + FormatShortDate(day) + ", " + FormatTimeRange(created.StartMinute, created.EndMinute));
        if (string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            InvalidateSurfaceLayout();
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void ReplaceEvent(WeekCalendarEvent existing, WeekCalendarEvent updated, bool recordUndo, string? toastMessage)
    {
        int idx = FindEventIndex(existing.Id);
        if (idx < 0) return;

        if (recordUndo)
        {
            SaveUndoSnapshot();
        }
        _events[idx] = updated;
        _layoutDirty = true;
        OnEventUpdate?.Invoke(updated);

        if (_inspectorState.Peek() is { } cur && string.Equals(cur.Event.Id, updated.Id, StringComparison.Ordinal))
        {
            PublishInspector(updated, cur.IsNew);
        }

        if (!string.IsNullOrEmpty(toastMessage))
        {
            ShowToast(toastMessage);
        }

        if (existing.IsAllDay || updated.IsAllDay || string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            InvalidateSurfaceLayout();
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void SaveUndoSnapshot()
    {
        _undoSnapshot = new List<WeekCalendarEvent>(_events);
        _undoSelectedId = _selectedEventId;
    }

    private void ShowToast(string message)
    {
        _toastState.Value = new ToastSnapshot(message, _undoSnapshot is not null);
        _announcementState.Value = message;
    }

    private void DismissToast()
    {
        _toastState.Value = null;
    }

    private void PublishInspector(WeekCalendarEvent ev, bool isNew)
    {
        bool ro = IsReadOnlyEvent(ev);
        string calName = _calendarMap.TryGetValue(ev.CalendarId, out var c) ? c.Name : "Calendar";
        string calTone = c?.ColorTone ?? "sky";
        _inspectorState.Value = new InspectorSnapshot(ev, calName, calTone, ro, isNew);
    }

    private string ResolveDefaultWritableCalendarId()
    {
        for (int i = 0; i < _calendars.Count; i++)
        {
            var c = _calendars[i];
            if (!c.ReadOnly && !_hiddenCalendars.Contains(c.Id))
            {
                return c.Id;
            }
        }
        for (int i = 0; i < _calendars.Count; i++)
        {
            if (!_calendars[i].ReadOnly) return _calendars[i].Id;
        }
        return _calendars.Count > 0 ? _calendars[0].Id : "work";
    }

    private bool IsReadOnlyEvent(WeekCalendarEvent ev)
        => _calendarMap.TryGetValue(ev.CalendarId, out var cal) && cal.ReadOnly;

    private WeekCalendarEvent? FindEvent(string id)
    {
        for (int i = 0; i < _events.Count; i++)
        {
            if (string.Equals(_events[i].Id, id, StringComparison.Ordinal))
            {
                return _events[i];
            }
        }
        return null;
    }

    private int FindEventIndex(string id)
    {
        for (int i = 0; i < _events.Count; i++)
        {
            if (string.Equals(_events[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void RecomputeVisibleDays()
    {
        DateOnly mon = StartOfIsoWeek(_anchorDate);
        _visibleDays = _viewMode switch
        {
            "day" => [_anchorDate],
            "3day" => [_anchorDate, _anchorDate.AddDays(1), _anchorDate.AddDays(2)],
            "workweek" => [mon, mon.AddDays(1), mon.AddDays(2), mon.AddDays(3), mon.AddDays(4)],
            _ => [mon, mon.AddDays(1), mon.AddDays(2), mon.AddDays(3), mon.AddDays(4), mon.AddDays(5), mon.AddDays(6)],
        };

        if (Array.IndexOf(_visibleDays, _cursorDate) < 0)
        {
            _cursorDate = Array.IndexOf(_visibleDays, _today) >= 0 ? _today : _visibleDays[0];
        }
        _layoutDirty = true;
    }

    private void SyncHeaderSignals(bool seed = false)
    {
        if (_visibleDays.Length == 0) return;
        var first = _visibleDays[0];
        var last = _visibleDays[^1];

        string title;
        if (_visibleDays.Length == 1)
        {
            title = first.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
        }
        else if (first.Year == last.Year && first.Month == last.Month)
        {
            title = first.ToString("MMM d", CultureInfo.InvariantCulture) + " \u2013 " + last.ToString("d, yyyy", CultureInfo.InvariantCulture);
        }
        else if (first.Year == last.Year)
        {
            title = first.ToString("MMM d", CultureInfo.InvariantCulture) + " \u2013 " + last.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        }
        else
        {
            title = first.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) + " \u2013 " + last.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        }

        int isoWeek = ISOWeek.GetWeekOfYear(first.ToDateTime(TimeOnly.MinValue));
        string weekText = "Week " + isoWeek.ToString(CultureInfo.InvariantCulture);
        bool canToday = Array.IndexOf(_visibleDays, _today) < 0;
        if (seed)
        {
            _headerTitleState = new(title);
            _headerWeekState = new(weekText);
            _canTodayState = new(canToday);
        }
        else
        {
            _headerTitleState.Value = title;
            _headerWeekState.Value = weekText;
            _canTodayState.Value = canToday;
        }
    }

    private void BumpSidebar()
    {
        _sidebarVersionState.Value = _sidebarVersionState.Peek() + 1;
    }

    // ----------------------------------------------------------------- 60Hz Zero-Idle Animation Loop

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || Root?.Clock is not { } clock)
        {
            return;
        }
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

        // 1. Horizontal pane slide spring
        if (Math.Abs(_paneSlideX) > 0.25 || Math.Abs(_paneSlideVel) > 1.0)
        {
            var (nextX, nextV) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, _paneSlideX, _paneSlideVel, dt);
            if (Math.Abs(nextX) <= 0.25 && Math.Abs(nextV) <= 1.0)
            {
                _paneSlideX = 0.0;
                _paneSlideVel = 0.0;
            }
            else
            {
                _paneSlideX = nextX;
                _paneSlideVel = nextV;
                anyMoving = true;
            }
        }
        else
        {
            _paneSlideX = 0.0;
            _paneSlideVel = 0.0;
        }

        // 2. Slot hover indicator alpha
        double slotTarget = (_hoverSlotDay >= 0 && _activeDrag.Kind == DragKind.None) ? 1.0 : 0.0;
        double blend = 1.0 - Math.Exp(-HoverRatePerSec * dt);
        if (Math.Abs(_hoverSlotAlpha - slotTarget) > 0.01)
        {
            _hoverSlotAlpha += (slotTarget - _hoverSlotAlpha) * blend;
            if (Math.Abs(_hoverSlotAlpha - slotTarget) <= 0.01)
            {
                _hoverSlotAlpha = slotTarget;
            }
            else
            {
                anyMoving = true;
            }
        }
        else
        {
            _hoverSlotAlpha = slotTarget;
        }

        // 3. Per-event hover alpha (prune settled zeroes without per-frame list allocations)
        if (_eventHoverAlpha.Count > 0 || _hoveredEventId is not null)
        {
            if (_hoveredEventId is not null && !_eventHoverAlpha.ContainsKey(_hoveredEventId))
            {
                _eventHoverAlpha[_hoveredEventId] = 0.0;
            }

            _hoverKeysScratch.Clear();
            foreach (var k in _eventHoverAlpha.Keys)
            {
                _hoverKeysScratch.Add(k);
            }
            _hoverRemoveScratch.Clear();

            for (int i = 0; i < _hoverKeysScratch.Count; i++)
            {
                string key = _hoverKeysScratch[i];
                double cur = _eventHoverAlpha[key];
                double target = string.Equals(key, _hoveredEventId, StringComparison.Ordinal) ? 1.0 : 0.0;
                if (Math.Abs(cur - target) > 0.01)
                {
                    double next = cur + (target - cur) * blend;
                    if (Math.Abs(next - target) <= 0.01)
                    {
                        next = target;
                    }
                    else
                    {
                        anyMoving = true;
                    }
                    _eventHoverAlpha[key] = next;
                }
                else
                {
                    _eventHoverAlpha[key] = target;
                }

                if (_eventHoverAlpha[key] <= 0.001 && target == 0.0)
                {
                    _hoverRemoveScratch.Add(key);
                }
            }
            for (int i = 0; i < _hoverRemoveScratch.Count; i++)
            {
                _eventHoverAlpha.Remove(_hoverRemoveScratch[i]);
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

    // ----------------------------------------------------------------- Measure & Paint (Retained DrawingSurface)

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        EnsureLayoutCache();
        float availW = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 100f ? ctx.AvailableWidth : 900f;
        float w = availW;

        float h;
        if (string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            h = MeasureAgendaHeight();
        }
        else
        {
            int colCount = Math.Max(1, _visibleDays.Length);
            if (colCount >= 5)
            {
                float minGutter = availW < 540f ? NarrowGutterWidth : WideGutterWidth;
                float minGridW = minGutter + colCount * MinMultiDayColWidth;
                if (w < minGridW) w = minGridW;
            }

            float allDayH = ComputeAllDayStripHeight(_cachedAllDayLayout.LaneCount);
            _lastAllDayHeight = allDayH;
            float bodyH = (EffectiveEndHour - EffectiveStartHour) * HourRowHeight;
            h = HeaderRowHeight + allDayH + bodyH + 12f;
        }

        _lastSurfaceWidth = w;
        _lastSurfaceHeight = h;
        return new Size(w, h);
    }

    private float MeasureAgendaHeight()
    {
        float y = 12f;
        for (int d = 0; d < _visibleDays.Length; d++)
        {
            y += 40f; // Day heading row
            int count = d < _cachedAgendaDayEvents.Length ? _cachedAgendaDayEvents[d].Count : 0;
            if (count == 0)
            {
                y += 30f; // "Nothing planned"
            }
            else
            {
                y += count * 54f + 8f;
            }
            y += 6f;
        }
        return MathF.Max(520f, MathF.Ceiling(y + 12f));
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        EnsureLayoutCache();
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 20f || h <= 20f) return;

        _lastSurfaceWidth = w;
        _lastSurfaceHeight = h;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        EnsureTextEngine(engine);

        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

        _eventRects.Clear();
        _eventHitBoxes.Clear();
        _allDayHitBoxes.Clear();
        _agendaHitBoxes.Clear();
        _hasAllDayToggle = false;
        _hasAllDayMore = false;

        dc.FillRect(bounds, tokens.Surface);

        if (string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            PaintAgendaSurface(dc, engine, tokens, isDark, bounds);
        }
        else
        {
            PaintTimeGridSurface(dc, engine, tokens, isDark, bounds);
        }
    }

    // ----------------------------------------------------------------- Time Grid Rendering

    private void PaintTimeGridSurface(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds)
    {
        float w = bounds.Width;
        float gutterW = w < 540f ? NarrowGutterWidth : WideGutterWidth;
        _lastGutterWidth = gutterW;

        int colCount = Math.Max(1, _visibleDays.Length);
        float gridX = bounds.Left + gutterW;
        float gridW = MathF.Max(40f, w - gutterW);
        float colW = gridW / colCount;
        float slideX = (float)_paneSlideX;

        var allDayLayout = _cachedAllDayLayout;
        float allDayH = ComputeAllDayStripHeight(allDayLayout.LaneCount);
        _lastAllDayHeight = allDayH;

        float headTop = bounds.Top;
        float allDayTop = headTop + HeaderRowHeight;
        float gridTop = allDayTop + allDayH;
        float gridH = (EffectiveEndHour - EffectiveStartHour) * HourRowHeight;

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);
        var paintAccentFg = new Paint(tokens.AccentForeground);
        Color weekendBg = ArcColor.WithOpacity(tokens.SurfaceMuted, isDark ? 0.35 : 0.48);
        Color halfLineColor = ArcColor.WithOpacity(tokens.BorderSubtle, isDark ? 0.55 : 0.45);
        Color nowColor = isDark ? s_nowDark : s_nowLight;

        // ---- 1. Sticky Day Header Row ----
        dc.FillRect(new Rect(bounds.Left, headTop, w, HeaderRowHeight), tokens.Surface);

        // Timezone corner label
        if (w >= 460f && !string.IsNullOrEmpty(TimeZoneLabel))
        {
            var tzLayout = GetText(engine, TimeZoneLabel, 10.5f, FontWeight.Normal, gutterW - 10f, tabular: true);
            tzLayout.Paint(dc, new Point(gridX - 8f - tzLayout.Width, headTop + HeaderRowHeight - tzLayout.Height - 8f), paintMuted);
        }

        if (_dayHeaderRects.Length != colCount)
        {
            _dayHeaderRects = new Rect[colCount];
        }

        dc.Save();
        dc.ClipRect(new Rect(gridX, headTop, gridW, HeaderRowHeight), antiAlias: false);

        for (int i = 0; i < colCount; i++)
        {
            var day = _visibleDays[i];
            float cx = gridX + i * colW + slideX;
            bool isToday = day == _today;
            bool isWeekend = IsWeekend(day);
            bool isCursor = day == _cursorDate;
            bool isHovered = i == _hoveredDayHeader;

            _dayHeaderRects[i] = new Rect(gutterW + i * colW, 0f, colW, HeaderRowHeight);

            float centerX = cx + colW * 0.5f;

            string wkText = colW < 44f ? s_weekdayNarrow[(int)day.DayOfWeek] : s_weekdayShort[(int)day.DayOfWeek];
            var wkLayout = GetText(engine, wkText, 11.5f, FontWeight.Medium, colW - 4f, tabular: false);
            var wkPaint = isToday ? paintFg : isWeekend ? paintMuted : paintSec;
            wkLayout.Paint(dc, new Point(centerX - wkLayout.Width * 0.5f, headTop + 6f), wkPaint);

            string dayNum = s_dayNumbers[day.Day];
            var numLayout = GetText(engine, dayNum, 15f, isToday ? FontWeight.SemiBold : FontWeight.Medium, 34f, tabular: true);
            float pillCy = headTop + 36f;
            if (isToday)
            {
                dc.FillCircle(new Point(centerX, pillCy), 14f, tokens.Accent);
                numLayout.Paint(dc, new Point(centerX - numLayout.Width * 0.5f, pillCy - numLayout.Height * 0.5f), paintAccentFg);
            }
            else
            {
                if (isHovered || (_surfaceFocused && isCursor))
                {
                    dc.FillCircle(new Point(centerX, pillCy), 14f, tokens.SurfaceMuted);
                }
                if (_surfaceFocused && isCursor && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard)
                {
                    dc.StrokeRoundRect(new RoundRect(new Rect(centerX - 15f, pillCy - 15f, 30f, 30f), 15f), tokens.FocusRing, s_focusStroke);
                }
                numLayout.Paint(dc, new Point(centerX - numLayout.Width * 0.5f, pillCy - numLayout.Height * 0.5f), isWeekend ? paintSec : paintFg);
            }
        }
        dc.Restore();

        // Divider under Day Header
        dc.FillRect(new Rect(bounds.Left, allDayTop, w, 1f), tokens.BorderSubtle);

        // ---- 2. Collapsible All-Day Event Strip ----
        dc.FillRect(new Rect(bounds.Left, allDayTop + 1f, w, allDayH - 1f), tokens.Surface);

        bool canCollapseAllDay = allDayLayout.LaneCount > MaxCollapsedAllDayLanes;
        bool stackedAllDayToggle = canCollapseAllDay && gutterW < 62f;
        float allDayMaxTextW = canCollapseAllDay && !stackedAllDayToggle ? MathF.Max(28f, gutterW - 22f) : MathF.Max(32f, gutterW - 10f);
        var allDayLbl = GetText(engine, "All day", 10f, FontWeight.Normal, allDayMaxTextW, tabular: false);
        float lblRight = canCollapseAllDay && !stackedAllDayToggle ? gridX - 18f : gridX - 8f;
        float lblX = MathF.Max(bounds.Left + 4f, lblRight - allDayLbl.Width);
        float lblY = stackedAllDayToggle ? allDayTop + 5f : allDayTop + 7f;
        allDayLbl.Paint(dc, new Point(lblX, lblY), paintMuted);

        if (canCollapseAllDay)
        {
            _hasAllDayToggle = true;
            _allDayToggleRect = new Rect(0f, HeaderRowHeight, gutterW, allDayH);
            float chevX = stackedAllDayToggle ? gridX - 16f : gridX - 9f;
            float chevY = stackedAllDayToggle ? lblY + allDayLbl.Height + 7f : lblY + allDayLbl.Height * 0.5f;
            PaintMiniChevron(dc, chevX, chevY, _allDayExpanded ? MathF.PI : 0f, tokens.TextMuted);
        }

        dc.Save();
        dc.ClipRect(new Rect(gridX, allDayTop + 1f, gridW, allDayH - 1f), antiAlias: false);

        // Column dividers + weekend background in all-day strip
        for (int i = 0; i < colCount; i++)
        {
            float colX = gridX + i * colW + slideX;
            if (IsWeekend(_visibleDays[i]))
            {
                dc.FillRect(new Rect(colX, allDayTop + 1f, colW, allDayH - 1f), weekendBg);
            }
            dc.FillRect(new Rect(colX, allDayTop + 1f, 1f, allDayH - 1f), tokens.BorderSubtle);
        }

        int visibleLanes = canCollapseAllDay && !_allDayExpanded ? MaxCollapsedAllDayLanes : allDayLayout.LaneCount;
        for (int i = 0; i < allDayLayout.Bars.Count; i++)
        {
            var bar = allDayLayout.Bars[i];
            if (bar.Lane >= visibleLanes) continue;

            float bx = gridX + bar.FromCol * colW + slideX + (bar.CutStart ? 0f : 3f);
            float bw = (bar.ToCol - bar.FromCol + 1) * colW - (bar.CutStart ? 0f : 3f) - (bar.CutEnd ? 0f : 3f);
            float by = allDayTop + AllDayPadV + bar.Lane * AllDayLaneHeight;
            float bh = AllDayLaneHeight - 3f;
            if (bw < 6f) continue;

            var ev = bar.Event;
            Color calColor = ResolveCalendarColor(ev.CalendarId, isDark);
            bool isSelected = string.Equals(ev.Id, _selectedEventId, StringComparison.Ordinal);
            bool isPending = string.Equals(ev.Rsvp, "pending", StringComparison.Ordinal);
            double hover = GetEventHoverAlpha(ev.Id);

            double fillMix = isPending
                ? (isSelected ? 0.12 : 0.05)
                : isSelected
                    ? (isDark ? 0.30 : 0.25)
                    : (isDark ? 0.17 + 0.06 * hover : 0.13 + 0.06 * hover);

            Color fill = ArcColor.LerpOklab(tokens.Surface, calColor, fillMix);
            Color ink = ArcColor.LerpOklab(tokens.Foreground, calColor, isDark ? 0.50 : 0.45);

            float rLeft = bar.CutStart ? 0f : 5.5f;
            float rRight = bar.CutEnd ? 0f : 5.5f;
            var barRect = new Rect(bx, by, bw, bh);
            var barRr = new RoundRect(barRect, rLeft, rRight, rRight, rLeft);

            dc.FillRoundRect(barRr, fill);

            if (!bar.CutStart)
            {
                dc.FillRoundRect(new RoundRect(new Rect(bx, by, 3f, bh), rLeft, 0f, 0f, rLeft), calColor);
            }

            if (isPending)
            {
                dc.StrokeRoundRect(barRr, ArcColor.WithOpacity(calColor, 0.72), s_dashedPendingStroke);
            }
            else if (isSelected)
            {
                dc.StrokeRoundRect(barRr, ArcColor.WithOpacity(calColor, 0.85), s_selectedThinStroke);
            }

            var titleLayout = GetText(engine, ev.Title, 11.5f, FontWeight.Medium, MathF.Max(16f, bw - 12f), tabular: false, ellipsis: true);
            titleLayout.Paint(dc, new Point(bx + 7f, by + (bh - titleLayout.Height) * 0.5f), new Paint(ink));

            var localRect = new Rect(bx - bounds.Left, by - bounds.Top, bw, bh);
            _eventRects[ev.Id] = localRect;
            _allDayHitBoxes.Add(new AllDayHitBox(ev.Id, localRect));
        }

        // "+N more" chips when collapsed
        if (canCollapseAllDay && !_allDayExpanded)
        {
            for (int c = 0; c < colCount; c++)
            {
                int hiddenCount = 0;
                for (int i = 0; i < allDayLayout.Bars.Count; i++)
                {
                    var b = allDayLayout.Bars[i];
                    if (b.Lane >= visibleLanes && b.FromCol <= c && b.ToCol >= c)
                    {
                        hiddenCount++;
                    }
                }
                if (hiddenCount > 0)
                {
                    float mx = gridX + c * colW + slideX + 6f;
                    float my = allDayTop + AllDayPadV + visibleLanes * AllDayLaneHeight;
                    string moreStr = "+" + hiddenCount.ToString(CultureInfo.InvariantCulture) + " more";
                    var moreLayout = GetText(engine, moreStr, 11f, FontWeight.Medium, colW - 10f, tabular: true, ellipsis: true);
                    moreLayout.Paint(dc, new Point(mx, my + 2f), paintSec);
                    _hasAllDayMore = true;
                    _allDayMoreRect = new Rect(mx - bounds.Left - 3f, my - bounds.Top, colW - 6f, AllDayLaneHeight);
                }
            }
        }
        dc.Restore();

        // Divider under All-day strip
        dc.FillRect(new Rect(bounds.Left, gridTop, w, 1f), tokens.Border);

        // ---- 3. Time Grid Body (Gutter + Columns + Hairlines + Now Indicator + Events) ----
        int todayColIdx = Array.IndexOf(_visibleDays, _today);
        bool showNow = todayColIdx >= 0 && NowMinutes >= DayStartMinute && NowMinutes <= DayEndMinute;
        float nowY = gridTop + (NowMinutes - DayStartMinute) * PxPerMinute;

        // Left Time Gutter (hour labels, hiding labels colliding with Now pill)
        for (int hour = EffectiveStartHour; hour <= EffectiveEndHour; hour++)
        {
            if (hour == EffectiveStartHour) continue;
            float hy = gridTop + (hour - EffectiveStartHour) * HourRowHeight;
            if (showNow && MathF.Abs(hy - nowY) < 14f) continue;

            string hText = s_hourShortLabels[Math.Clamp(hour, 0, 24)];
            var hLayout = GetText(engine, hText, 10.5f, FontWeight.Normal, gutterW - 10f, tabular: true);
            hLayout.Paint(dc, new Point(gridX - 9f - hLayout.Width, hy - hLayout.Height * 0.5f), paintMuted);
        }

        // Now time pill in the gutter!
        if (showNow)
        {
            string nowText = FormatNowPill(NowMinutes);
            var nowLbl = GetText(engine, nowText, 10f, FontWeight.SemiBold, gutterW - 8f, tabular: true);
            float pillW = MathF.Min(gutterW - 6f, nowLbl.Width + 10f);
            float pillH = 18f;
            float pillX = gridX - pillW - 4f;
            float pillY = nowY - pillH * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(pillX, pillY, pillW, pillH), 9f), nowColor);
            nowLbl.Paint(dc, new Point(pillX + (pillW - nowLbl.Width) * 0.5f, pillY + (pillH - nowLbl.Height) * 0.5f), new Paint(Color.White));
        }

        // Clip main time-grid pane
        dc.Save();
        dc.ClipRect(new Rect(gridX, gridTop + 1f, gridW, gridH + 10f), antiAlias: false);

        // Cached static time-grid chrome (batched weekend shading, vertical dividers, hour & half-hour hairlines)
        var chromeKey = new TimeGridChromeKey(
            (int)MathF.Round(gridW * 10f),
            (int)MathF.Round(gridH * 10f),
            colCount,
            isDark,
            _visibleDays[0].DayNumber,
            EffectiveStartHour,
            EffectiveEndHour,
            (int)MathF.Round(slideX * 10f));
        if (_cachedTimeGridChrome is null || _timeGridChromeKey != chromeKey)
        {
            _cacheDc.Reset(1024);
            int hourSpan = Math.Max(0, EffectiveEndHour - EffectiveStartHour);
            Span<Rect> weekendRects = stackalloc Rect[colCount];
            int weekendCount = 0;
            int maxMajorLines = colCount + hourSpan;
            Span<Rect> majorLines = maxMajorLines <= 64 ? stackalloc Rect[maxMajorLines] : new Rect[maxMajorLines];
            int majorCount = 0;
            Span<Rect> halfLines = hourSpan <= 32 ? stackalloc Rect[hourSpan] : new Rect[hourSpan];
            int halfCount = 0;

            for (int i = 0; i < colCount; i++)
            {
                float colX = i * colW + slideX;
                if (IsWeekend(_visibleDays[i]))
                {
                    weekendRects[weekendCount++] = new Rect(colX, 1f, colW, gridH);
                }
                majorLines[majorCount++] = new Rect(colX, 1f, 1f, gridH);
            }
            for (int hour = EffectiveStartHour; hour <= EffectiveEndHour; hour++)
            {
                float hy = (hour - EffectiveStartHour) * HourRowHeight;
                if (hour > EffectiveStartHour)
                {
                    majorLines[majorCount++] = new Rect(0f, hy, gridW, 1f);
                }
                if (hour < EffectiveEndHour)
                {
                    halfLines[halfCount++] = new Rect(0f, hy + HourRowHeight * 0.5f, gridW, 1f);
                }
            }

            if (weekendCount > 0) _cacheDc.FillRects(weekendRects[..weekendCount], weekendBg);
            if (majorCount > 0) _cacheDc.FillRects(majorLines[..majorCount], tokens.BorderSubtle);
            if (halfCount > 0) _cacheDc.FillRects(halfLines[..halfCount], halfLineColor);

            _cachedTimeGridChrome = _cacheDc.Finish();
            _timeGridChromeKey = chromeKey;
        }
        dc.Save();
        dc.Translate(gridX, gridTop);
        dc.DrawDisplayList(_cachedTimeGridChrome);
        dc.Restore();

        // Subtle hover time-slot indicator pill
        if (_hoverSlotAlpha > 0.01 && _hoverSlotDay >= 0 && _hoverSlotDay < colCount && _activeDrag.Kind == DragKind.None)
        {
            float hx = gridX + _hoverSlotDay * colW + slideX + 3f;
            float hy = gridTop + (_hoverSlotMinute - DayStartMinute) * PxPerMinute + 1f;
            float hw = MathF.Max(12f, colW - 6f);
            float hh = HourRowHeight * 0.5f - 2f;
            Color hoverBg = ArcColor.WithOpacity(tokens.SurfaceMuted, 0.78 * _hoverSlotAlpha);
            dc.FillRoundRect(new RoundRect(new Rect(hx, hy, hw, hh), 6f), hoverBg);

            var slotLbl = GetText(engine, GetCachedTimeFull(_hoverSlotMinute), 10.5f, FontWeight.Medium, hw - 10f, tabular: true);
            slotLbl.Paint(dc, new Point(hx + 7f, hy + 4f), new Paint(ArcColor.WithOpacity(tokens.TextMuted, _hoverSlotAlpha)));
        }

        // ---- 4. Timed Events with Automatic Overlap Column Layout (cached!) ----
        bool hasEventDrag = _activeDrag.Kind is DragKind.Move or DragKind.Resize && _activeDrag.EventId is not null;
        WeekCalendarEvent? draggedEvent = hasEventDrag ? FindEvent(_activeDrag.EventId!) : null;
        bool useDragEventCache = (hasEventDrag || _activeDrag.Kind == DragKind.Create) && MathF.Abs(slideX) < 0.05f;

        if (useDragEventCache)
        {
            var dragKey = new DragEventsCacheKey(
                (int)MathF.Round(gridW * 10f),
                (int)MathF.Round(gridH * 10f),
                colCount,
                isDark,
                _layoutVersion,
                EffectiveStartHour,
                EffectiveEndHour,
                _today.DayNumber,
                NowMinutes,
                hasEventDrag ? _activeDrag.EventId : null,
                _selectedEventId);
            if (_cachedDragEvents is null || _dragEventsKey != dragKey)
            {
                _cacheDc.Reset(2048);
                for (int d = 0; d < colCount; d++)
                {
                    var day = _visibleDays[d];
                    var placed = d < _cachedDayPlacements.Length ? _cachedDayPlacements[d] : null;
                    if (placed is null || placed.Count == 0) continue;
                    float colX = d * colW;

                    for (int p = 0; p < placed.Count; p++)
                    {
                        var slot = placed[p];
                        var ev = slot.Event;
                        bool isBeingDragged = hasEventDrag && string.Equals(ev.Id, _activeDrag.EventId, StringComparison.Ordinal);

                        float evX = colX + (slot.Column / (float)slot.TotalColumns) * colW + 2f;
                        float evW = (slot.Span / (float)slot.TotalColumns) * colW - 4f;
                        int visStart = Math.Clamp(ev.StartMinute, DayStartMinute, DayEndMinute - 15);
                        int visEnd = Math.Clamp(ev.EndMinute, visStart + 15, DayEndMinute);
                        float evY = (visStart - DayStartMinute) * PxPerMinute + 1f;
                        float evH = MathF.Max(18f, (visEnd - visStart) * PxPerMinute - 2f);

                        if (isBeingDragged)
                        {
                            Color calColor = ResolveCalendarColor(ev.CalendarId, isDark);
                            var originRr = new RoundRect(new Rect(evX, evY, evW, evH), 7f);
                            _cacheDc.FillRoundRect(originRr, ArcColor.WithOpacity(calColor, 0.07));
                            _cacheDc.StrokeRoundRect(originRr, ArcColor.WithOpacity(calColor, 0.58), s_dashedOriginStroke);
                            continue;
                        }

                        bool isPast = day < _today || (day == _today && ev.EndMinute <= NowMinutes);
                        PaintTimedEventCard(
                            _cacheDc, engine, tokens, isDark,
                            ev, evX, evY, evW, evH,
                            ev.StartMinute, ev.EndMinute,
                            isPast: isPast,
                            isSelected: string.Equals(ev.Id, _selectedEventId, StringComparison.Ordinal),
                            isDragging: false,
                            hoverAlpha: 0.0);
                    }
                }
                _cachedDragEvents = _cacheDc.Finish();
                _dragEventsKey = dragKey;
            }
            dc.Save();
            dc.Translate(gridX, gridTop);
            dc.DrawDisplayList(_cachedDragEvents);
            dc.Restore();
        }
        else
        {
            for (int d = 0; d < colCount; d++)
            {
                var day = _visibleDays[d];
                var placed = d < _cachedDayPlacements.Length ? _cachedDayPlacements[d] : null;
                if (placed is null || placed.Count == 0) continue;
                float colX = gridX + d * colW + slideX;

                for (int p = 0; p < placed.Count; p++)
                {
                    var slot = placed[p];
                    var ev = slot.Event;
                    bool isBeingDragged = hasEventDrag && string.Equals(ev.Id, _activeDrag.EventId, StringComparison.Ordinal);

                    float evX = colX + (slot.Column / (float)slot.TotalColumns) * colW + 2f;
                    float evW = (slot.Span / (float)slot.TotalColumns) * colW - 4f;
                    int visStart = Math.Clamp(ev.StartMinute, DayStartMinute, DayEndMinute - 15);
                    int visEnd = Math.Clamp(ev.EndMinute, visStart + 15, DayEndMinute);
                    float evY = gridTop + (visStart - DayStartMinute) * PxPerMinute + 1f;
                    float evH = MathF.Max(18f, (visEnd - visStart) * PxPerMinute - 2f);

                    if (isBeingDragged)
                    {
                        // Draw dashed origin placeholder at original location
                        Color calColor = ResolveCalendarColor(ev.CalendarId, isDark);
                        var originRr = new RoundRect(new Rect(evX, evY, evW, evH), 7f);
                        dc.FillRoundRect(originRr, ArcColor.WithOpacity(calColor, 0.07));
                        dc.StrokeRoundRect(originRr, ArcColor.WithOpacity(calColor, 0.58), s_dashedOriginStroke);
                        continue;
                    }

                    bool isPast = day < _today || (day == _today && ev.EndMinute <= NowMinutes);
                    PaintTimedEventCard(
                        dc, engine, tokens, isDark,
                        ev, evX, evY, evW, evH,
                        ev.StartMinute, ev.EndMinute,
                        isPast: isPast,
                        isSelected: string.Equals(ev.Id, _selectedEventId, StringComparison.Ordinal),
                        isDragging: false,
                        hoverAlpha: GetEventHoverAlpha(ev.Id));

                    var localRect = new Rect(evX - bounds.Left, evY - bounds.Top, evW, evH);
                    _eventRects[ev.Id] = localRect;
                    _eventHitBoxes.Add(new EventHitBox(ev.Id, localRect, IsReadOnlyEvent(ev)));
                }
            }
        }

        // ---- 5. Current-Time Red/Accent "Now" Indicator Line & Dot ----
        if (showNow)
        {
            // Full-width subtle line
            dc.FillRect(new Rect(gridX, nowY - 0.5f, gridW, 1f), ArcColor.WithOpacity(nowColor, 0.32));

            // Bold 2px line + ringed dot on Today's column
            float todayX = gridX + todayColIdx * colW + slideX;
            dc.FillRect(new Rect(todayX, nowY - 1f, colW, 2f), nowColor);
            dc.FillCircle(new Point(todayX, nowY), 5.5f, tokens.Surface);
            dc.FillCircle(new Point(todayX, nowY), 4f, nowColor);
        }

        // ---- 6. Active Direct-Manipulation Drag Visuals (Moving / Resizing / Create Ghost + Floating Pill) ----
        if (hasEventDrag && draggedEvent is not null)
        {
            int dragDayIdx = Array.IndexOf(_visibleDays, _activeDrag.Date);
            if (dragDayIdx >= 0)
            {
                float dx = gridX + dragDayIdx * colW + slideX + 2f;
                float dw = colW - 4f;
                int sMin = Math.Clamp(_activeDrag.StartMinute, DayStartMinute, DayEndMinute - 15);
                int eMin = Math.Clamp(_activeDrag.EndMinute, sMin + 15, DayEndMinute);
                float dy = gridTop + (sMin - DayStartMinute) * PxPerMinute + 1f;
                float dh = MathF.Max(18f, (eMin - sMin) * PxPerMinute - 2f);

                PaintTimedEventCard(
                    dc, engine, tokens, isDark,
                    draggedEvent, dx, dy, dw, dh,
                    sMin, eMin,
                    isPast: false,
                    isSelected: true,
                    isDragging: true,
                    hoverAlpha: 1.0);

                PaintDragTimePill(dc, engine, tokens, dx + dw * 0.5f, dy, _activeDrag.Label, gridX + 4f, gridX + gridW - 4f);
            }
        }
        else if (_activeDrag.Kind == DragKind.Create)
        {
            int dragDayIdx = Array.IndexOf(_visibleDays, _activeDrag.Date);
            if (dragDayIdx >= 0)
            {
                float gx = gridX + dragDayIdx * colW + slideX + 2f;
                float gw = colW - 4f;
                int sMin = Math.Clamp(_activeDrag.StartMinute, DayStartMinute, DayEndMinute - 15);
                int eMin = Math.Clamp(_activeDrag.EndMinute, sMin + 15, DayEndMinute);
                float gy = gridTop + (sMin - DayStartMinute) * PxPerMinute + 1f;
                float gh = MathF.Max(20f, (eMin - sMin) * PxPerMinute - 2f);

                Color calColor = ResolveCalendarColor(ResolveDefaultWritableCalendarId(), isDark);
                Color ghostFill = ArcColor.LerpOklab(tokens.Surface, calColor, isDark ? 0.24 : 0.18);
                Color ghostInk = ArcColor.LerpOklab(tokens.Foreground, calColor, isDark ? 0.50 : 0.45);
                var ghostRr = new RoundRect(new Rect(gx, gy, gw, gh), 7f);

                dc.FillRoundRect(ghostRr, ghostFill);
                dc.FillRoundRect(new RoundRect(new Rect(gx, gy, 3f, gh), 7f, 0f, 0f, 7f), calColor);
                dc.StrokeRoundRect(ghostRr, ArcColor.WithOpacity(calColor, 0.72), s_selectedThinStroke);

                var gt = GetText(engine, "New event", 11.5f, FontWeight.SemiBold, MathF.Max(16f, gw - 14f), tabular: false, ellipsis: true);
                gt.Paint(dc, new Point(gx + 8f, gy + 4f), new Paint(ghostInk));
                if (gh >= 34f)
                {
                    var gTime = GetText(engine, _activeDrag.Label, 10.5f, FontWeight.Normal, MathF.Max(16f, gw - 14f), tabular: true, ellipsis: true);
                    gTime.Paint(dc, new Point(gx + 8f, gy + 4f + gt.Height + 1f), new Paint(ArcColor.WithOpacity(ghostInk, 0.82)));
                }

                PaintDragTimePill(dc, engine, tokens, gx + gw * 0.5f, gy, _activeDrag.Label, gridX + 4f, gridX + gridW - 4f);
            }
        }

        dc.Restore();
    }

    private void PaintTimedEventCard(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        WeekCalendarEvent ev,
        float x,
        float y,
        float w,
        float h,
        int displayStartMin,
        int displayEndMin,
        bool isPast,
        bool isSelected,
        bool isDragging,
        double hoverAlpha)
    {
        if (w < 8f || h < 8f) return;

        Color calColor = ResolveCalendarColor(ev.CalendarId, isDark);
        bool readOnly = IsReadOnlyEvent(ev);
        bool isPending = string.Equals(ev.Rsvp, "pending", StringComparison.Ordinal);
        bool isDeclined = string.Equals(ev.Rsvp, "no", StringComparison.Ordinal);

        double baseFill = isDark ? 0.17 : 0.13;
        if (isPast) baseFill *= 0.72;
        if (readOnly) baseFill *= 0.70;

        double fillMix = isPending
            ? (isSelected ? 0.12 : 0.05)
            : isDeclined
                ? 0.05
                : isSelected || isDragging
                    ? (isDark ? 0.30 : 0.25)
                    : baseFill + (isDark ? 0.07 : 0.06) * hoverAlpha;

        Color fillColor = ArcColor.LerpOklab(tokens.Surface, calColor, fillMix);
        Color inkColor = isDeclined
            ? tokens.TextMuted
            : isPast
                ? ArcColor.LerpOklab(tokens.TextSecondary, calColor, 0.35)
                : ArcColor.LerpOklab(tokens.Foreground, calColor, isDark ? 0.55 : 0.45);
        Color subInk = ArcColor.WithOpacity(inkColor, 0.78);

        var cardRect = new Rect(x, y, w, h);
        var cardRr = new RoundRect(cardRect, 7f);

        // Subtle elevation halo when dragging or selected
        if (isDragging)
        {
            var shadowRr = new RoundRect(new Rect(x, y + 3f, w, h), 7f);
            dc.FillRoundRect(shadowRr, ArcColor.WithOpacity(Color.Black, isDark ? 0.38 : 0.14));
        }

        // Card fill + left accent bar (only clip rounded rect when hatching read-only overlays!)
        dc.FillRoundRect(cardRr, fillColor);

        if (readOnly)
        {
            dc.Save();
            dc.ClipRoundRect(cardRr);
            Color stripeColor = ArcColor.WithOpacity(calColor, isDark ? 0.20 : 0.15);
            const float step = 9f;
            for (float sx = x - h; sx < x + w + h; sx += step)
            {
                dc.DrawLine(new Point(sx, y + h), new Point(sx + h, y), stripeColor, s_hatchStroke);
            }
            dc.Restore();
        }

        // Crisp 3px left accent bar (rounded left corners — zero ClipRoundRect overhead!)
        Color barColor = isDeclined ? ArcColor.WithOpacity(calColor, 0.45) : (readOnly ? ArcColor.WithOpacity(calColor, 0.72) : calColor);
        dc.FillRoundRect(new RoundRect(new Rect(x, y, 3f, h), 7f, 0f, 0f, 7f), barColor);

        // Card text content
        float padL = w < 64f ? 5.5f : 7f;
        float padR = w < 64f ? 3.5f : 5f;
        float contentW = MathF.Max(12f, w - padL - padR);
        bool isCompact = h < 28f;
        bool isMedium = h >= 28f && h < 58f;
        bool isTall = h >= 58f;

        if (isCompact)
        {
            // Single-line compact row (e.g. 15-min standup)
            bool showInlineTime = contentW >= 92f;
            float titleAvail = showInlineTime ? MathF.Max(20f, contentW - 44f) : contentW;

            var titleLayout = GetText(engine, ev.Title, 11f, FontWeight.Medium, titleAvail, tabular: false, ellipsis: true);
            float ty = y + (h - titleLayout.Height) * 0.5f;
            titleLayout.Paint(dc, new Point(x + padL, ty), new Paint(inkColor));

            if (isDeclined)
            {
                float sy = ty + titleLayout.Height * 0.55f;
                dc.DrawLine(new Point(x + padL, sy), new Point(x + padL + MathF.Min(titleLayout.Width, titleAvail), sy), inkColor, s_strikeStroke);
            }

            if (showInlineTime)
            {
                var timeLayout = GetText(engine, GetCachedTimeFull(displayStartMin), 10f, FontWeight.Normal, 44f, tabular: true);
                timeLayout.Paint(dc, new Point(x + w - padR - timeLayout.Width, y + (h - timeLayout.Height) * 0.5f), new Paint(subInk));
            }
        }
        else
        {
            float cy = y + 4f;
            float badgeReserve = isPending && contentW > 70f ? 36f : 0f;

            var titleLayout = GetText(engine, ev.Title, 11.5f, FontWeight.Medium, MathF.Max(16f, contentW - badgeReserve), tabular: false, ellipsis: true);
            titleLayout.Paint(dc, new Point(x + padL, cy), new Paint(inkColor));

            if (isDeclined)
            {
                float sy = cy + titleLayout.Height * 0.55f;
                dc.DrawLine(new Point(x + padL, sy), new Point(x + padL + MathF.Min(titleLayout.Width, contentW), sy), inkColor, s_strikeStroke);
            }

            // Pending RSVP pill badge in top-right
            if (isPending && contentW > 70f)
            {
                var rsvpLbl = GetText(engine, "RSVP", 9f, FontWeight.SemiBold, 34f, tabular: false);
                float bw = rsvpLbl.Width + 8f;
                float bh = 14f;
                float bx = x + w - padR - bw;
                dc.FillRoundRect(new RoundRect(new Rect(bx, cy, bw, bh), 4f), ArcColor.WithOpacity(calColor, isDark ? 0.28 : 0.18));
                rsvpLbl.Paint(dc, new Point(bx + 4f, cy + (bh - rsvpLbl.Height) * 0.5f), new Paint(inkColor));
            }

            cy += titleLayout.Height + 1f;

            // Formatted time range
            if (contentW >= 54f && cy + 12f <= y + h - 3f)
            {
                string timeText = isMedium && contentW < 92f
                    ? GetCachedTimeFull(displayStartMin)
                    : GetCachedTimeRange(displayStartMin, displayEndMin);
                var timeLayout = GetText(engine, timeText, 10.5f, FontWeight.Normal, contentW, tabular: true, ellipsis: true);
                timeLayout.Paint(dc, new Point(x + padL, cy), new Paint(subInk));
                cy += timeLayout.Height + 2f;
            }

            // Location / Video conference icon + label (tall cards)
            if (isTall && contentW >= 68f && (!string.IsNullOrEmpty(ev.Location) || ev.Conference is not null) && cy + 14f <= y + h - 4f)
            {
                string meta = ev.Location ?? (ev.Conference!.Provider == "zoom" ? "Zoom" : "Google Meet");
                float iconW = 13f;
                if (ev.Conference is not null)
                {
                    PaintMiniVideoIcon(dc, x + padL, cy + 2f, subInk);
                }
                else
                {
                    PaintMiniPinIcon(dc, x + padL + 4f, cy + 6f, subInk);
                }
                var metaLayout = GetText(engine, meta, 10f, FontWeight.Normal, MathF.Max(14f, contentW - iconW), tabular: false, ellipsis: true);
                metaLayout.Paint(dc, new Point(x + padL + iconW, cy), new Paint(subInk));
                cy += metaLayout.Height + 3f;
            }

            // Attendee OKLCH avatar dots at bottom of tall cards
            if (ev.Attendees is { Count: > 1 } attendees && h >= 88f && contentW >= 78f && y + h - 22f >= cy)
            {
                PaintAvatarStrip(dc, engine, tokens, attendees, x + padL, y + h - 22f, 17f, maxCount: 4, fillColor, isDark);
            }
        }

        // Bottom resize grip indicator on hover / selected / dragging (non-readOnly)
        if (!readOnly && h >= 22f && (hoverAlpha > 0.1 || isSelected || isDragging))
        {
            float gripAlpha = isDragging || isSelected ? 0.45f : (float)(0.38 * hoverAlpha);
            float gripW = MathF.Min(22f, w * 0.4f);
            dc.FillRoundRect(
                new RoundRect(new Rect(x + (w - gripW) * 0.5f, y + h - 5f, gripW, 2.5f), 1.25f),
                ArcColor.WithOpacity(inkColor, gripAlpha));
        }

        // Outer border: crisp white/surface separation hairline, dashed for pending, or accent ring for selected/dragging
        if (isPending)
        {
            dc.StrokeRoundRect(cardRr, ArcColor.WithOpacity(calColor, 0.72), s_dashedPendingStroke);
        }
        else if (isSelected || isDragging)
        {
            dc.StrokeRoundRect(cardRr, ArcColor.WithOpacity(calColor, 0.90), s_ringStroke);
        }
        else
        {
            dc.StrokeRoundRect(cardRr, tokens.Surface, s_cardSepStroke);
        }
    }

    private void PaintDragTimePill(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        float centerX,
        float anchorTopY,
        string label,
        float minX,
        float maxX)
    {
        if (string.IsNullOrEmpty(label)) return;
        var textLayout = GetText(engine, label, 11f, FontWeight.SemiBold, 180f, tabular: true);
        float pw = textLayout.Width + 16f;
        float ph = 22f;
        float px = Math.Clamp(centerX - pw * 0.5f, minX, MathF.Max(minX, maxX - pw));
        float py = anchorTopY - ph - 5f;
        if (py < HeaderRowHeight + _lastAllDayHeight + 4f)
        {
            py = anchorTopY + 4f;
        }

        dc.FillRoundRect(new RoundRect(new Rect(px, py, pw, ph), 11f), tokens.Foreground);
        textLayout.Paint(dc, new Point(px + 8f, py + (ph - textLayout.Height) * 0.5f), new Paint(tokens.Background));
    }

    // ----------------------------------------------------------------- Agenda View Rendering (in same DrawingSurface!)

    private void PaintAgendaSurface(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds)
    {
        float padX = bounds.Width < 540f ? 12f : 20f;
        float contentX = bounds.Left + padX;
        float contentW = MathF.Max(140f, bounds.Width - padX * 2f);
        float y = bounds.Top + 12f;

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);
        var paintAccentFg = new Paint(tokens.AccentForeground);

        for (int d = 0; d < _visibleDays.Length; d++)
        {
            var day = _visibleDays[d];
            bool isToday = day == _today;

            // Day header row
            float headCy = y + 18f;
            float dateCircleX = contentX + 16f;
            string dayNum = s_dayNumbers[day.Day];
            var numLayout = GetText(engine, dayNum, 14f, FontWeight.SemiBold, 32f, tabular: true);
            if (isToday)
            {
                dc.FillCircle(new Point(dateCircleX, headCy), 14f, tokens.Accent);
                numLayout.Paint(dc, new Point(dateCircleX - numLayout.Width * 0.5f, headCy - numLayout.Height * 0.5f), paintAccentFg);
            }
            else
            {
                numLayout.Paint(dc, new Point(dateCircleX - numLayout.Width * 0.5f, headCy - numLayout.Height * 0.5f), paintFg);
            }

            string weekday = s_weekdayLong[(int)day.DayOfWeek];
            string monthDay = s_monthShort[day.Month] + " " + s_dayNumbers[day.Day];
            var wkLayout = GetText(engine, weekday, 13.5f, FontWeight.SemiBold, 160f, tabular: false);
            var mdLayout = GetText(engine, monthDay, 13f, FontWeight.Normal, 100f, tabular: true);
            float tx = contentX + 40f;
            wkLayout.Paint(dc, new Point(tx, headCy - wkLayout.Height * 0.5f), paintFg);
            mdLayout.Paint(dc, new Point(tx + wkLayout.Width + 8f, headCy - mdLayout.Height * 0.5f), paintSec);

            if (isToday)
            {
                var todayTag = GetText(engine, "Today", 11.5f, FontWeight.Medium, 64f, tabular: false);
                todayTag.Paint(dc, new Point(contentX + contentW - todayTag.Width, headCy - todayTag.Height * 0.5f), new Paint(tokens.Accent));
            }

            y += 38f;
            dc.FillRect(new Rect(contentX, y, contentW, 1f), tokens.BorderSubtle);
            y += 4f;

            var dayEvents = d < _cachedAgendaDayEvents.Length ? _cachedAgendaDayEvents[d] : null;
            if (dayEvents is null || dayEvents.Count == 0)
            {
                var emptyLbl = GetText(engine, "Nothing planned", 12f, FontWeight.Normal, 200f, tabular: false);
                emptyLbl.Paint(dc, new Point(contentX + 42f, y + 6f), paintMuted);
                y += 30f;
            }
            else
            {
                for (int i = 0; i < dayEvents.Count; i++)
                {
                    var ev = dayEvents[i];
                    float rowH = 50f;
                    var rowRect = new Rect(contentX, y, contentW, rowH);
                    var rowRr = new RoundRect(rowRect, 12f);

                    bool isSelected = string.Equals(ev.Id, _selectedEventId, StringComparison.Ordinal);
                    double hover = GetEventHoverAlpha(ev.Id);
                    if (isSelected || hover > 0.01)
                    {
                        double alpha = isSelected ? 0.95 : 0.70 * hover;
                        dc.FillRoundRect(rowRr, ArcColor.WithOpacity(tokens.SurfaceMuted, alpha));
                    }

                    Color calColor = ResolveCalendarColor(ev.CalendarId, isDark);
                    bool isPending = string.Equals(ev.Rsvp, "pending", StringComparison.Ordinal);
                    bool isDeclined = string.Equals(ev.Rsvp, "no", StringComparison.Ordinal);

                    // Left time column (74px wide, right-aligned)
                    float timeColW = 72f;
                    if (ev.IsAllDay)
                    {
                        var allLbl = GetText(engine, "All day", 11.5f, FontWeight.Medium, timeColW, tabular: false);
                        allLbl.Paint(dc, new Point(contentX + timeColW - allLbl.Width, y + (rowH - allLbl.Height) * 0.5f), paintSec);
                    }
                    else
                    {
                        var sLbl = GetText(engine, GetCachedTimeFull(ev.StartMinute), 11.5f, FontWeight.Medium, timeColW, tabular: true);
                        var eLbl = GetText(engine, GetCachedTimeFull(ev.EndMinute), 11f, FontWeight.Normal, timeColW, tabular: true);
                        float stackH = sLbl.Height + 2f + eLbl.Height;
                        float sy = y + (rowH - stackH) * 0.5f;
                        sLbl.Paint(dc, new Point(contentX + timeColW - sLbl.Width, sy), paintFg);
                        eLbl.Paint(dc, new Point(contentX + timeColW - eLbl.Width, sy + sLbl.Height + 2f), paintMuted);
                    }

                    // Colored vertical accent bar (dashed if pending RSVP)
                    float barX = contentX + timeColW + 12f;
                    if (isPending)
                    {
                        dc.DrawLine(new Point(barX + 1.5f, y + 10f), new Point(barX + 1.5f, y + rowH - 10f), calColor, s_agendaDashedBarStroke);
                    }
                    else
                    {
                        dc.FillRoundRect(new RoundRect(new Rect(barX, y + 9f, 3.5f, rowH - 18f), 2f), isDeclined ? ArcColor.WithOpacity(calColor, 0.45) : calColor);
                    }

                    // Title + location/calendar subtitle
                    float bodyX = barX + 14f;
                    float rightReserve = ev.Attendees is { Count: > 1 } && contentW > 380f ? 92f : 12f;
                    float bodyW = MathF.Max(60f, contentX + contentW - bodyX - rightReserve);

                    var titleLayout = GetText(engine, ev.Title, 13.5f, FontWeight.Medium, bodyW, tabular: false, ellipsis: true);
                    string calName = _calendarMap.TryGetValue(ev.CalendarId, out var c) ? c.Name : "Calendar";
                    string meta = string.IsNullOrEmpty(ev.Location) ? calName : ev.Location + " \u00B7 " + calName;
                    var metaLayout = GetText(engine, meta, 11.5f, FontWeight.Normal, bodyW, tabular: false, ellipsis: true);

                    float textH = titleLayout.Height + 2f + metaLayout.Height;
                    float textY = y + (rowH - textH) * 0.5f;
                    titleLayout.Paint(dc, new Point(bodyX, textY), isDeclined ? paintMuted : paintFg);
                    if (isDeclined)
                    {
                        float strikeY = textY + titleLayout.Height * 0.55f;
                        dc.DrawLine(new Point(bodyX, strikeY), new Point(bodyX + MathF.Min(titleLayout.Width, bodyW), strikeY), tokens.TextMuted, s_strikeStroke);
                    }
                    metaLayout.Paint(dc, new Point(bodyX, textY + titleLayout.Height + 2f), paintSec);

                    if (ev.Attendees is { Count: > 1 } attendees && contentW > 380f)
                    {
                        PaintAvatarStrip(dc, engine, tokens, attendees, contentX + contentW - 84f, y + (rowH - 20f) * 0.5f, 20f, maxCount: 3, tokens.Surface, isDark);
                    }

                    var localRect = new Rect(rowRect.Left - bounds.Left, rowRect.Top - bounds.Top, rowRect.Width, rowRect.Height);
                    _eventRects[ev.Id] = localRect;
                    _agendaHitBoxes.Add(new AgendaHitBox(ev.Id, localRect));

                    y += 54f;
                }
                y += 4f;
            }
            y += 6f;
        }
    }

    // ----------------------------------------------------------------- Vector Glyphs & OKLCH Avatars

    private void PaintAvatarStrip(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        IReadOnlyList<WeekCalendarAttendee> attendees,
        float startX,
        float topY,
        float diameter,
        int maxCount,
        Color ringBg,
        bool isDark)
    {
        int shown = Math.Min(maxCount, attendees.Count);
        int overflow = attendees.Count - shown;
        float radius = diameter * 0.5f;
        float step = diameter - 4f;

        for (int i = 0; i < shown; i++)
        {
            var person = attendees[i];
            float cx = startX + i * step + radius;
            float cy = topY + radius;
            var vis = GetAvatarVisual(person.Name);
            Color bg = isDark ? vis.DarkBg : vis.LightBg;
            Color fg = isDark ? vis.DarkFg : vis.LightFg;

            dc.FillCircle(new Point(cx, cy), radius + 1.2f, ringBg);
            dc.FillCircle(new Point(cx, cy), radius, bg);

            var initLayout = GetText(engine, vis.Initials, diameter * 0.44f, FontWeight.SemiBold, diameter, tabular: false);
            initLayout.Paint(dc, new Point(cx - initLayout.Width * 0.5f, cy - initLayout.Height * 0.5f), new Paint(fg));
        }

        if (overflow > 0)
        {
            float cx = startX + shown * step + radius;
            float cy = topY + radius;
            dc.FillCircle(new Point(cx, cy), radius + 1.2f, ringBg);
            dc.FillCircle(new Point(cx, cy), radius, tokens.SurfaceMuted);

            string ovText = overflow < 10 ? "+" + s_dayNumbers[overflow] : "+" + overflow.ToString(CultureInfo.InvariantCulture);
            var ovLayout = GetText(engine, ovText, diameter * 0.42f, FontWeight.SemiBold, diameter + 4f, tabular: true);
            ovLayout.Paint(dc, new Point(cx - ovLayout.Width * 0.5f, cy - ovLayout.Height * 0.5f), new Paint(tokens.TextSecondary));
        }
    }

    private AvatarVisualCache GetAvatarVisual(string name)
    {
        if (_avatarVisualCache.TryGetValue(name, out var cached)) return cached;
        double hue = ComputeDeterministicHue(name);
        var created = new AvatarVisualCache(
            BlockParts.InitialsOf(name),
            Oklch.ToColor(0.90, 0.06, hue),
            Oklch.ToColor(0.34, 0.12, hue),
            Oklch.ToColor(0.34, 0.08, hue),
            Oklch.ToColor(0.90, 0.08, hue));
        _avatarVisualCache[name] = created;
        return created;
    }

    private static void PaintMiniVideoIcon(DrawingContext dc, float x, float y, Color color)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(x, y + 1f, 7f, 6f), 1.5f), color, s_thinIconStroke);
        dc.DrawLine(new Point(x + 7.5f, y + 3.5f), new Point(x + 10.5f, y + 1.8f), color, s_thinIconStroke);
        dc.DrawLine(new Point(x + 10.5f, y + 1.8f), new Point(x + 10.5f, y + 6.2f), color, s_thinIconStroke);
        dc.DrawLine(new Point(x + 10.5f, y + 6.2f), new Point(x + 7.5f, y + 4.5f), color, s_thinIconStroke);
    }

    private static void PaintMiniPinIcon(DrawingContext dc, float cx, float cy, Color color)
    {
        dc.FillCircle(new Point(cx, cy - 1f), 2.3f, color);
        dc.DrawLine(new Point(cx, cy + 1f), new Point(cx, cy + 3.5f), color, s_thinIconStroke);
    }

    private static void PaintMiniChevron(DrawingContext dc, float cx, float cy, float angleRad, Color color)
    {
        float cos = MathF.Cos(angleRad);
        float sin = MathF.Sin(angleRad);
        var p0 = new Point(cx + (-3f * cos - -1.5f * sin), cy + (-3f * sin + -1.5f * cos));
        var p1 = new Point(cx + (0f * cos - 1.5f * sin), cy + (0f * sin + 1.5f * cos));
        var p2 = new Point(cx + (3f * cos - -1.5f * sin), cy + (3f * sin + -1.5f * cos));
        dc.DrawLine(p0, p1, color, s_thinIconStroke);
        dc.DrawLine(p1, p2, color, s_thinIconStroke);
    }

    // ----------------------------------------------------------------- Cached Layout Algorithms (1:1 from official_week.js)

    private void EnsureLayoutCache()
    {
        int startH = EffectiveStartHour;
        int endH = EffectiveEndHour;
        if (!_layoutDirty && _cachedStartHour == startH && _cachedEndHour == endH)
        {
            return;
        }
        _layoutDirty = false;
        _layoutVersion++;
        _cachedStartHour = startH;
        _cachedEndHour = endH;

        _cachedAllDayLayout = ComputeAllDayLayout();

        int colCount = _visibleDays.Length;
        if (_cachedDayPlacements.Length != colCount)
        {
            _cachedDayPlacements = new List<PlacedTimedEvent>[colCount];
            for (int d = 0; d < colCount; d++) _cachedDayPlacements[d] = new List<PlacedTimedEvent>(8);
        }
        if (_cachedAgendaDayEvents.Length != colCount)
        {
            _cachedAgendaDayEvents = new List<WeekCalendarEvent>[colCount];
            for (int d = 0; d < colCount; d++) _cachedAgendaDayEvents[d] = new List<WeekCalendarEvent>(8);
        }

        for (int d = 0; d < colCount; d++)
        {
            var day = _visibleDays[d];
            LayoutDayTimedEventsInto(day, _cachedDayPlacements[d]);
            PopulateVisibleEventsOnDaySorted(day, _cachedAgendaDayEvents[d]);
        }
    }

    private AllDayLayout ComputeAllDayLayout()
    {
        int colCount = _visibleDays.Length;
        var bars = _cachedAllDayLayout.Bars;
        bars.Clear();
        if (colCount == 0) return new AllDayLayout(bars, 0);

        var dayIndexMap = _scratchDayIndexMap;
        dayIndexMap.Clear();
        for (int i = 0; i < colCount; i++)
        {
            dayIndexMap[_visibleDays[i]] = i;
        }

        for (int i = 0; i < _events.Count; i++)
        {
            var ev = _events[i];
            if (!ev.IsAllDay || _hiddenCalendars.Contains(ev.CalendarId)) continue;

            int span = Math.Max(1, ev.SpanDays);
            DateOnly evEndDate = ev.Date.AddDays(span - 1);
            int from = -1;
            int to = -1;
            for (int d = 0; d < span; d++)
            {
                var cur = ev.Date.AddDays(d);
                if (dayIndexMap.TryGetValue(cur, out int colIdx))
                {
                    if (from < 0) from = colIdx;
                    to = colIdx;
                }
            }
            if (from >= 0)
            {
                bool cutStart = ev.Date < _visibleDays[from];
                bool cutEnd = evEndDate > _visibleDays[to];
                bars.Add(new AllDayBar(ev, from, to, 0, cutStart, cutEnd));
            }
        }

        bars.Sort((a, b) =>
        {
            int cmp = a.FromCol.CompareTo(b.FromCol);
            if (cmp != 0) return cmp;
            cmp = (b.ToCol - b.FromCol).CompareTo(a.ToCol - a.FromCol);
            if (cmp != 0) return cmp;
            return string.Compare(a.Event.Id, b.Event.Id, StringComparison.Ordinal);
        });

        var laneEnds = _scratchLaneEnds;
        laneEnds.Clear();
        for (int i = 0; i < bars.Count; i++)
        {
            var bar = bars[i];
            int lane = -1;
            for (int l = 0; l < laneEnds.Count; l++)
            {
                if (laneEnds[l] < bar.FromCol)
                {
                    lane = l;
                    laneEnds[l] = bar.ToCol;
                    break;
                }
            }
            if (lane < 0)
            {
                lane = laneEnds.Count;
                laneEnds.Add(bar.ToCol);
            }
            bars[i] = bar with { Lane = lane };
        }

        return new AllDayLayout(bars, laneEnds.Count);
    }

    private float ComputeAllDayStripHeight(int laneCount)
    {
        if (laneCount == 0) return AllDayLaneHeight + AllDayPadV * 2f;
        int visibleRows = laneCount > MaxCollapsedAllDayLanes && !_allDayExpanded
            ? MaxCollapsedAllDayLanes + 1 // +1 row for "+N more"
            : laneCount;
        return visibleRows * AllDayLaneHeight + AllDayPadV * 2f;
    }

    /// <summary>
    /// Exact connected-cluster + greedy column + span-expansion overlap layout ported from official <c>official_week.js</c>.
    /// </summary>
    private void LayoutDayTimedEventsInto(DateOnly day, List<PlacedTimedEvent> result)
    {
        result.Clear();
        var dayItems = _scratchDayItems;
        dayItems.Clear();

        for (int i = 0; i < _events.Count; i++)
        {
            var ev = _events[i];
            if (ev.IsAllDay || ev.Date != day || _hiddenCalendars.Contains(ev.CalendarId)) continue;
            if (ev.EndMinute <= DayStartMinute || ev.StartMinute >= DayEndMinute) continue;
            dayItems.Add(ev);
        }

        if (dayItems.Count == 0) return;

        dayItems.Sort((a, b) =>
        {
            int cmp = a.StartMinute.CompareTo(b.StartMinute);
            if (cmp != 0) return cmp;
            cmp = b.EndMinute.CompareTo(a.EndMinute);
            if (cmp != 0) return cmp;
            return string.Compare(a.Id, b.Id, StringComparison.Ordinal);
        });

        const int minLayoutMinutes = 22;
        static int EffectiveEnd(WeekCalendarEvent e) => Math.Max(e.EndMinute, e.StartMinute + minLayoutMinutes);

        var placements = _scratchPlacements;
        placements.Clear();
        var cluster = _scratchCluster;
        cluster.Clear();
        var columns = _scratchColumns;
        for (int c = 0; c < columns.Count; c++) columns[c].Clear();
        int activeColumns = 0;
        int clusterEnd = int.MinValue;

        void FlushCluster()
        {
            if (cluster.Count == 0) return;
            int totalCols = activeColumns;
            for (int i = 0; i < cluster.Count; i++)
            {
                var item = cluster[i];
                var cur = placements[item.Id];
                int span = 1;
                int itemEnd = EffectiveEnd(item);
                for (int c = cur.Col + 1; c < totalCols; c++)
                {
                    bool blocked = false;
                    var colList = columns[c];
                    for (int k = 0; k < colList.Count; k++)
                    {
                        var other = colList[k];
                        if (other.StartMinute < itemEnd && EffectiveEnd(other) > item.StartMinute)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked) break;
                    span++;
                }
                placements[item.Id] = (cur.Col, span, totalCols);
            }
            cluster.Clear();
            for (int c = 0; c < activeColumns; c++) columns[c].Clear();
            activeColumns = 0;
        }

        for (int i = 0; i < dayItems.Count; i++)
        {
            var ev = dayItems[i];
            if (ev.StartMinute >= clusterEnd)
            {
                FlushCluster();
                clusterEnd = int.MinValue;
            }

            int placedCol = -1;
            for (int c = 0; c < activeColumns; c++)
            {
                var colList = columns[c];
                var lastInCol = colList[^1];
                if (EffectiveEnd(lastInCol) <= ev.StartMinute)
                {
                    placedCol = c;
                    colList.Add(ev);
                    break;
                }
            }
            if (placedCol < 0)
            {
                placedCol = activeColumns++;
                if (placedCol >= columns.Count)
                {
                    columns.Add(new List<WeekCalendarEvent>(4));
                }
                columns[placedCol].Add(ev);
            }

            placements[ev.Id] = (placedCol, 1, 1);
            cluster.Add(ev);
            clusterEnd = Math.Max(clusterEnd, EffectiveEnd(ev));
        }
        FlushCluster();

        for (int i = 0; i < dayItems.Count; i++)
        {
            var ev = dayItems[i];
            var p = placements[ev.Id];
            result.Add(new PlacedTimedEvent(ev, p.Col, p.Span, p.Cols));
        }
    }

    private void PopulateVisibleEventsOnDaySorted(DateOnly day, List<WeekCalendarEvent> list)
    {
        list.Clear();
        for (int i = 0; i < _events.Count; i++)
        {
            var ev = _events[i];
            if (_hiddenCalendars.Contains(ev.CalendarId)) continue;
            if (IsEventOnDay(ev, day)) list.Add(ev);
        }
        list.Sort((a, b) =>
        {
            int cmp = b.IsAllDay.CompareTo(a.IsAllDay);
            if (cmp != 0) return cmp;
            cmp = a.StartMinute.CompareTo(b.StartMinute);
            if (cmp != 0) return cmp;
            return a.EndMinute.CompareTo(b.EndMinute);
        });
    }

    private static bool IsEventOnDay(WeekCalendarEvent ev, DateOnly day)
    {
        if (ev.IsAllDay)
        {
            int span = Math.Max(1, ev.SpanDays);
            return day >= ev.Date && day < ev.Date.AddDays(span);
        }
        return ev.Date == day;
    }

    // ----------------------------------------------------------------- Direct Pointer Manipulation (0 VDOM rebuilds!)

    private bool TryToSurfaceLocal(Point clientPos, out Point local)
    {
        if (_surfaceRef.Current is not { } el)
        {
            local = default;
            return false;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            local = default;
            return false;
        }
        local = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private (int DayIndex, DateOnly Date, int Minute) PointToGridCoord(Point local)
    {
        int colCount = Math.Max(1, _visibleDays.Length);
        float gridW = MathF.Max(40f, _lastSurfaceWidth - _lastGutterWidth);
        float colW = gridW / colCount;
        int dayIdx = Math.Clamp((int)MathF.Floor((local.X - _lastGutterWidth) / colW), 0, colCount - 1);
        float gridTop = HeaderRowHeight + _lastAllDayHeight;
        int minute = DayStartMinute + (int)MathF.Round((local.Y - gridTop) / PxPerMinute);
        return (dayIdx, _visibleDays[dayIdx], Math.Clamp(minute, DayStartMinute, DayEndMinute));
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        if (!TryToSurfaceLocal(e.Position, out var local)) return;

        // Close compact calendars popup if open
        if (_compactCalendarsOpenState.Peek())
        {
            _compactCalendarsOpenState.Value = false;
        }

        // Agenda mode: click event to open inspector
        if (string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            for (int i = _agendaHitBoxes.Count - 1; i >= 0; i--)
            {
                if (_agendaHitBoxes[i].Rect.Contains(local))
                {
                    OpenEvent(_agendaHitBoxes[i].EventId);
                    return;
                }
            }
            CloseInspector();
            return;
        }

        // 1. All-day toggle or "+N more"
        if ((_hasAllDayToggle && _allDayToggleRect.Contains(local)) || (_hasAllDayMore && _allDayMoreRect.Contains(local)))
        {
            ToggleAllDayExpanded();
            return;
        }

        // 2. Day header click -> jump/focus that day
        for (int i = 0; i < _dayHeaderRects.Length; i++)
        {
            if (_dayHeaderRects[i].Contains(local))
            {
                _cursorDate = _visibleDays[i];
                CloseInspector();
                InvalidateSurfacePaint();
                return;
            }
        }

        // 3. All-day event click -> open inspector
        for (int i = _allDayHitBoxes.Count - 1; i >= 0; i--)
        {
            if (_allDayHitBoxes[i].Rect.Contains(local))
            {
                OpenEvent(_allDayHitBoxes[i].EventId);
                return;
            }
        }

        // 4. Time Grid area: hit-test timed events (body vs bottom resize handle) OR empty slot drag-to-create!
        float gridTop = HeaderRowHeight + _lastAllDayHeight;
        if (local.X < _lastGutterWidth || local.Y < gridTop)
        {
            CloseInspector();
            return;
        }

        if (_surfaceRef.Current is not { } surfEl) return;

        // Check topmost timed event hit
        EventHitBox? hit = null;
        for (int i = _eventHitBoxes.Count - 1; i >= 0; i--)
        {
            if (_eventHitBoxes[i].Rect.Contains(local))
            {
                hit = _eventHitBoxes[i];
                break;
            }
        }

        var (_, day, minute) = PointToGridCoord(local);
        _cursorDate = day;

        if (hit is { } evHit && FindEvent(evHit.EventId) is { } ev)
        {
            bool onResizeEdge = !evHit.ReadOnly
                && evHit.Rect.Height >= 18f
                && local.Y >= evHit.Rect.Bottom - ResizeHandleZone;

            DragKind intent = evHit.ReadOnly
                ? DragKind.ClickOnly
                : (onResizeEdge ? DragKind.Resize : DragKind.Move);

            var origin = new DragOrigin(
                intent,
                ev.Id,
                ev.Date,
                ev.StartMinute,
                ev.EndMinute,
                Snap15(minute),
                minute - ev.StartMinute,
                local);

            _dragSession.Begin(surfEl, e, origin);
            _activeDrag = default;
            e.PreventDefault();
            return;
        }

        // Empty slot -> drag-to-create!
        int snappedStart = Math.Clamp(Snap15Floor(minute), DayStartMinute, DayEndMinute - 15);
        var createOrigin = new DragOrigin(
            DragKind.Create,
            null,
            day,
            snappedStart,
            snappedStart + 30,
            snappedStart,
            0,
            local);

        _dragSession.Begin(surfEl, e, createOrigin);
        _activeDrag = default;
        e.PreventDefault();
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToSurfaceLocal(e.Position, out var local)) return;

        // Active pointer drag (0 VDOM rebuilds — pure retained canvas repaint!)
        if (_dragSession.IsActiveFor(e))
        {
            var origin = _dragSession.State;
            if (origin.Intent == DragKind.ClickOnly) return;

            float dx = local.X - origin.StartLocal.X;
            float dy = local.Y - origin.StartLocal.Y;
            if (_activeDrag.Kind == DragKind.None)
            {
                if (MathF.Sqrt(dx * dx + dy * dy) < DragSlopPx)
                {
                    return;
                }
                CloseInspector();
                _hoverSlotDay = -1;
                _hoverSlotMinute = -1;
            }

            var (_, day, rawMinute) = PointToGridCoord(local);
            int snapped = Math.Clamp(Snap15(rawMinute), DayStartMinute, DayEndMinute);

            if (origin.Intent == DragKind.Create)
            {
                int anchor = origin.AnchorMinute;
                int sMin = snapped >= anchor ? anchor : snapped;
                int eMin = snapped >= anchor ? Math.Max(anchor + 15, snapped) : anchor + 15;
                sMin = Math.Clamp(sMin, DayStartMinute, DayEndMinute - 15);
                eMin = Math.Clamp(eMin, sMin + 15, DayEndMinute);

                _activeDrag = new ActiveDragPreview(
                    DragKind.Create,
                    null,
                    origin.OriginDate,
                    sMin,
                    eMin,
                    FormatTimeRange(sMin, eMin));
                SetSurfaceCursor("crosshair");
            }
            else if (origin.Intent == DragKind.Move)
            {
                int duration = Math.Max(15, origin.OriginEndMinute - origin.OriginStartMinute);
                int sMin = Math.Clamp(Snap15(rawMinute - origin.GrabOffsetMinutes), DayStartMinute, DayEndMinute - duration);
                int eMin = sMin + duration;

                _activeDrag = new ActiveDragPreview(
                    DragKind.Move,
                    origin.EventId,
                    day,
                    sMin,
                    eMin,
                    FormatTimeRange(sMin, eMin));
                SetSurfaceCursor("grabbing");
            }
            else if (origin.Intent == DragKind.Resize)
            {
                int eMin = Math.Clamp(snapped, origin.OriginStartMinute + 15, DayEndMinute);
                _activeDrag = new ActiveDragPreview(
                    DragKind.Resize,
                    origin.EventId,
                    origin.OriginDate,
                    origin.OriginStartMinute,
                    eMin,
                    FormatTimeRange(origin.OriginStartMinute, eMin));
                SetSurfaceCursor("ns-resize");
            }

            InvalidateSurfacePaint();
            return;
        }

        // Hover tracking (zero VDOM rebuilds!)
        UpdateHoverState(local);
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (!_dragSession.EndIfMatches(e, out var origin)) return;

        var preview = _activeDrag;
        _activeDrag = default;
        SetSurfaceCursor("default");

        // Click without dragging
        if (preview.Kind == DragKind.None)
        {
            if (origin.EventId is not null)
            {
                OpenEvent(origin.EventId);
            }
            else
            {
                // Click on empty slot -> close inspector (and keep focus on clicked day)
                CloseInspector();
                InvalidateSurfacePaint();
            }
            return;
        }

        // Commit Drag-to-Create!
        if (preview.Kind == DragKind.Create)
        {
            CommitNewEvent(preview.Date, preview.StartMinute, preview.EndMinute);
            return;
        }

        // Commit Drag-to-Move or Drag-to-Resize!
        if (preview.EventId is not null && FindEvent(preview.EventId) is { } existing)
        {
            if (existing.Date == preview.Date
                && existing.StartMinute == preview.StartMinute
                && existing.EndMinute == preview.EndMinute)
            {
                InvalidateSurfacePaint();
                return;
            }

            var updated = existing with
            {
                Date = preview.Date,
                StartMinute = preview.StartMinute,
                EndMinute = preview.EndMinute,
            };

            string msg = preview.Kind == DragKind.Move
                ? "Moved " + existing.Title + " to " + FormatShortDate(preview.Date) + ", " + FormatTimeFull(preview.StartMinute)
                : existing.Title + " now " + FormatTimeRange(preview.StartMinute, preview.EndMinute);

            _selectedEventId = updated.Id;
            ReplaceEvent(existing, updated, recordUndo: true, toastMessage: msg);
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_dragSession.EndIfMatches(e))
        {
            _activeDrag = default;
            SetSurfaceCursor("default");
            InvalidateSurfacePaint();
        }
    }

    private void UpdateHoverState(Point local)
    {
        string? nextEventHover = null;
        int nextDayHeader = -1;
        int nextSlotDay = -1;
        int nextSlotMin = -1;
        string cursor = "default";

        if (string.Equals(_viewMode, "agenda", StringComparison.Ordinal))
        {
            for (int i = _agendaHitBoxes.Count - 1; i >= 0; i--)
            {
                if (_agendaHitBoxes[i].Rect.Contains(local))
                {
                    nextEventHover = _agendaHitBoxes[i].EventId;
                    cursor = "pointer";
                    break;
                }
            }
        }
        else
        {
            if ((_hasAllDayToggle && _allDayToggleRect.Contains(local)) || (_hasAllDayMore && _allDayMoreRect.Contains(local)))
            {
                cursor = "pointer";
            }
            else
            {
                for (int i = 0; i < _dayHeaderRects.Length; i++)
                {
                    if (_dayHeaderRects[i].Contains(local))
                    {
                        nextDayHeader = i;
                        cursor = "pointer";
                        break;
                    }
                }

                if (nextDayHeader < 0)
                {
                    for (int i = _allDayHitBoxes.Count - 1; i >= 0; i--)
                    {
                        if (_allDayHitBoxes[i].Rect.Contains(local))
                        {
                            nextEventHover = _allDayHitBoxes[i].EventId;
                            cursor = "pointer";
                            break;
                        }
                    }
                }

                if (nextDayHeader < 0 && nextEventHover is null)
                {
                    for (int i = _eventHitBoxes.Count - 1; i >= 0; i--)
                    {
                        var hb = _eventHitBoxes[i];
                        if (hb.Rect.Contains(local))
                        {
                            nextEventHover = hb.EventId;
                            bool onResize = !hb.ReadOnly && hb.Rect.Height >= 18f && local.Y >= hb.Rect.Bottom - ResizeHandleZone;
                            cursor = onResize ? "ns-resize" : "pointer";
                            break;
                        }
                    }
                }

                float gridTop = HeaderRowHeight + _lastAllDayHeight;
                if (nextDayHeader < 0 && nextEventHover is null && local.X >= _lastGutterWidth && local.Y >= gridTop)
                {
                    var (dIdx, _, min) = PointToGridCoord(local);
                    nextSlotDay = dIdx;
                    nextSlotMin = Math.Clamp((min / 30) * 30, DayStartMinute, DayEndMinute - 30);
                }
            }
        }

        SetSurfaceCursor(cursor);

        bool changed = !string.Equals(nextEventHover, _hoveredEventId, StringComparison.Ordinal)
            || nextDayHeader != _hoveredDayHeader
            || nextSlotDay != _hoverSlotDay
            || nextSlotMin != _hoverSlotMinute;

        if (!changed) return;

        _hoveredEventId = nextEventHover;
        _hoveredDayHeader = nextDayHeader;
        _hoverSlotDay = nextSlotDay;
        _hoverSlotMinute = nextSlotMin;

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureLoop();
        }
        else
        {
            _hoverSlotAlpha = _hoverSlotDay >= 0 ? 1.0 : 0.0;
            _eventHoverAlpha.Clear();
            if (_hoveredEventId is not null) _eventHoverAlpha[_hoveredEventId] = 1.0;
            InvalidateSurfacePaint();
        }
    }

    private void ClearHover()
    {
        if (_hoveredEventId is null && _hoveredDayHeader < 0 && _hoverSlotDay < 0) return;
        _hoveredEventId = null;
        _hoveredDayHeader = -1;
        _hoverSlotDay = -1;
        _hoverSlotMinute = -1;
        SetSurfaceCursor("default");

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureLoop();
        }
        else
        {
            _hoverSlotAlpha = 0.0;
            _eventHoverAlpha.Clear();
            InvalidateSurfacePaint();
        }
    }

    private void SetSurfaceCursor(string cursor)
    {
        if (string.Equals(_lastCursor, cursor, StringComparison.Ordinal)) return;
        _lastCursor = cursor;
        _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent e)
    {
        _surfaceFocused = false;
        InvalidateSurfacePaint();
    }

    private void HandleKeyDown(KeyEvent e)
    {
        BlockFocusModality.MarkKeyboard();

        if (e.HasPrimaryModifier && string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase))
        {
            if (_undoSnapshot is not null)
            {
                e.PreventDefault();
                UndoLastChange();
            }
            return;
        }

        switch (e.Key)
        {
            case "Escape":
                e.PreventDefault();
                if (_dragSession.IsActive)
                {
                    _dragSession.End();
                    _activeDrag = default;
                    InvalidateSurfacePaint();
                }
                else if (_compactCalendarsOpenState.Peek())
                {
                    _compactCalendarsOpenState.Value = false;
                }
                else if (_inspectorState.Peek() is not null)
                {
                    CloseInspector();
                }
                else if (_selectedEventId is not null)
                {
                    _selectedEventId = null;
                    InvalidateSurfacePaint();
                }
                break;

            case "t":
            case "T":
                e.PreventDefault();
                GoToday();
                break;

            case "n":
            case "N":
                e.PreventDefault();
                CreateQuickEventAtNextFreeSlot();
                break;

            case "w":
            case "W":
                e.PreventDefault();
                SetView("week");
                break;

            case "d":
            case "D":
                e.PreventDefault();
                SetView("day");
                break;

            case "Delete":
            case "Backspace":
                if (_selectedEventId is not null)
                {
                    e.PreventDefault();
                    DeleteEvent(_selectedEventId);
                }
                break;

            case "ArrowLeft":
                e.PreventDefault();
                Navigate(-1);
                break;

            case "ArrowRight":
                e.PreventDefault();
                Navigate(1);
                break;
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        BumpSidebar();
        if (_inspectorState.Peek() is { } cur)
        {
            PublishInspector(cur.Event, cur.IsNew);
        }
        InvalidateSurfacePaint();
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
            dse.InvalidatePaint();
        }
    }

    private double GetEventHoverAlpha(string eventId)
        => _eventHoverAlpha.TryGetValue(eventId, out double a) ? a : 0.0;

    // ----------------------------------------------------------------- Cached TextLayout Engine

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetText(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        bool tabular,
        bool ellipsis = false)
    {
        int widthBucket = Math.Max(16, (int)MathF.Ceiling(maxWidth / 4f) * 4);
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight, widthBucket, tabular, ellipsis);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_textCache.Count > 512)
        {
            _textCache.Clear();
        }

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
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    // ----------------------------------------------------------------- Formatting & Color Helpers (InvariantCulture!)

    private string GetCachedTimeFull(int minuteOfDay)
    {
        if (_timeFullCache.TryGetValue(minuteOfDay, out var cached)) return cached;
        if (_timeFullCache.Count > 256) _timeFullCache.Clear();
        string formatted = FormatTimeFull(minuteOfDay);
        _timeFullCache[minuteOfDay] = formatted;
        return formatted;
    }

    private string GetCachedTimeRange(int startMin, int endMin)
    {
        long key = ((long)startMin << 16) | (uint)(endMin & 0xFFFF);
        if (_timeRangeCache.TryGetValue(key, out var cached)) return cached;
        if (_timeRangeCache.Count > 256) _timeRangeCache.Clear();
        string formatted = FormatTimeRange(startMin, endMin);
        _timeRangeCache[key] = formatted;
        return formatted;
    }

    private Color ResolveCalendarColor(string calendarId, bool isDark)
    {
        string tone = _calendarMap.TryGetValue(calendarId, out var cal) ? cal.ColorTone : "sky";
        return ResolveToneColor(tone, isDark);
    }

    private static Color ResolveToneColor(string tone, bool isDark) => tone switch
    {
        "sky" => isDark ? s_toneSkyDark : s_toneSkyLight,
        "violet" => isDark ? s_toneVioletDark : s_toneVioletLight,
        "teal" => isDark ? s_toneTealDark : s_toneTealLight,
        "rose" => isDark ? s_toneRoseDark : s_toneRoseLight,
        "green" => isDark ? s_toneGreenDark : s_toneGreenLight,
        "amber" => isDark ? s_toneAmberDark : s_toneAmberLight,
        "orchid" => isDark ? s_toneOrchidDark : s_toneOrchidLight,
        _ => isDark ? s_toneSkyDark : s_toneSkyLight,
    };

    private static string NormalizeView(string? view) => view?.ToLowerInvariant() switch
    {
        "workweek" or "work-week" => "workweek",
        "3day" or "3days" => "3day",
        "day" => "day",
        "agenda" => "agenda",
        _ => "week",
    };

    private static string ViewDisplayName(string view) => view switch
    {
        "workweek" => "Work week",
        "3day" => "3 days",
        "day" => "Day",
        "agenda" => "Agenda",
        _ => "Week",
    };

    private static DateOnly StartOfIsoWeek(DateOnly d)
    {
        int offset = ((int)d.DayOfWeek + 6) % 7;
        return d.AddDays(-offset);
    }

    private static bool IsWeekend(DateOnly d)
        => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    private static int Snap15(int minute) => (int)Math.Round(minute / 15.0) * 15;
    private static int Snap15Floor(int minute) => (minute / 15) * 15;

    private static string FormatNowPill(int minuteOfDay)
    {
        int clamped = Math.Clamp(minuteOfDay, 0, 24 * 60);
        int h = (clamped / 60) % 24;
        int m = clamped % 60;
        int h12 = h % 12;
        if (h12 == 0) h12 = 12;
        return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", h12, m);
    }

    private static string FormatTimeFull(int minuteOfDay)
    {
        int clamped = Math.Clamp(minuteOfDay, 0, 24 * 60);
        int h = (clamped / 60) % 24;
        int m = clamped % 60;
        string suffix = (clamped / 60) < 12 || clamped == 24 * 60 ? "AM" : "PM";
        int h12 = h % 12;
        if (h12 == 0) h12 = 12;
        return m == 0
            ? h12.ToString(CultureInfo.InvariantCulture) + " " + suffix
            : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00} {2}", h12, m, suffix);
    }

    public static string FormatTimeRange(int startMin, int endMin)
    {
        int sH = (Math.Clamp(startMin, 0, 24 * 60) / 60) % 24;
        int eH = (Math.Clamp(endMin, 0, 24 * 60) / 60) % 24;
        bool samePeriod = (sH < 12) == (eH < 12) && endMin < 24 * 60;
        if (samePeriod)
        {
            int sM = startMin % 60;
            int sh12 = sH % 12;
            if (sh12 == 0) sh12 = 12;
            string left = sM == 0
                ? sh12.ToString(CultureInfo.InvariantCulture)
                : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", sh12, sM);
            return left + " \u2013 " + FormatTimeFull(endMin);
        }
        return FormatTimeFull(startMin) + " \u2013 " + FormatTimeFull(endMin);
    }

    public static string FormatDuration(int minutes)
    {
        int m = Math.Max(0, minutes);
        int hrs = m / 60;
        int rem = m % 60;
        if (hrs > 0 && rem > 0) return string.Format(CultureInfo.InvariantCulture, "{0} hr {1} min", hrs, rem);
        if (hrs > 0) return string.Format(CultureInfo.InvariantCulture, "{0} hr", hrs);
        return string.Format(CultureInfo.InvariantCulture, "{0} min", rem);
    }

    private static string FormatShortDate(DateOnly d)
        => d.ToString("ddd, MMM d", CultureInfo.InvariantCulture);

    private static string FormatLongDate(DateOnly d)
        => d.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);

    private static double ComputeDeterministicHue(string input)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < input.Length; i++)
        {
            hash ^= char.ToLowerInvariant(input[i]);
            hash *= 16777619u;
        }
        return hash % 360u;
    }

    // ----------------------------------------------------------------- Official Default Dataset (1:1 from official_week.js)

    private static WeekCalendarSource[] CreateDefaultCalendars() =>
    [
        new("work", "Northwind", "sky", "emma@northwind.studio"),
        new("meetings", "Team meetings", "violet", "emma@northwind.studio"),
        new("focus", "Focus time", "teal", "emma@northwind.studio"),
        new("holidays", "US holidays", "rose", "emma@northwind.studio"),
        new("personal", "Personal", "green", "iCloud"),
        new("travel", "Travel", "amber", "iCloud"),
        new("marcus", "Marcus Johnson", "orchid", "People", DefaultHidden: true, ReadOnly: true),
        new("sofia", "Sofia Ramirez", "orchid", "People", DefaultHidden: true, ReadOnly: true),
    ];

    private static List<WeekCalendarEvent> BuildDefaultEvents()
    {
        static WeekCalendarAttendee[] People(params string[] names)
        {
            string[] statuses = ["yes", "yes", "yes", "maybe", "yes", "pending", "yes", "no"];
            var list = new WeekCalendarAttendee[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                string first = n.Split(' ')[0].ToLowerInvariant();
                string st = i == 0 ? "yes" : statuses[(n.Length * 3 + i) % statuses.Length];
                list[i] = new WeekCalendarAttendee(n, first + "@northwind.studio", st, IsOrganizer: i == 0);
            }
            return list;
        }

        static WeekCalendarConference Meet(string code) => new("meet", "meet.google.com/" + code);
        static WeekCalendarConference Zoom(string code) => new("zoom", "zoom.us/j/" + code);
        static int T(int h, int m = 0) => h * 60 + m;

        var standupTeam = People("Marcus Johnson", "Sofia Ramirez", "Chloe Nguyen", "Daniel Kim", "Jasmine Brooks");
        var standupConf = Meet("kfp-zwqa-hrm");
        const string standupDesc = "Yesterday, today, blockers. Keep it to fifteen minutes; longer threads move to Slack.";

        DateOnly mon = s_defaultAnchorWeek; // Mon Nov 9, 2026
        var list = new List<WeekCalendarEvent>(56)
        {
            // All-day multi-day events
            new("all-wythe", "Hotel: The Wythe", "travel", mon.AddDays(2), 0, 0, IsAllDay: true, SpanDays: 3, Location: "80 Wythe Ave, Brooklyn"),
            new("all-offsite", "Leadership offsite", "work", mon.AddDays(3), 0, 0, IsAllDay: true, SpanDays: 2, Location: "Brooklyn Navy Yard"),
            new("all-veterans", "Veterans Day", "holidays", mon.AddDays(2), 0, 0, IsAllDay: true, SpanDays: 1),
            new("all-mom", "Mom's birthday", "personal", mon.AddDays(3), 0, 0, IsAllDay: true, SpanDays: 1),

            // Monday (Nov 9)
            new("wk-mon-standup", "Team standup", "meetings", mon, T(9, 0), T(9, 15), Location: "Google Meet", Description: standupDesc, Conference: standupConf, Attendees: standupTeam),
            new("wk-mon-focus", "Focus: Q1 planning doc", "focus", mon, T(9, 30), T(11, 30)),
            new("wk-mon-lunch", "Lunch with Sofia", "personal", mon, T(12, 0), T(13, 0), Location: "Tartine Manufactory", Attendees: People("Sofia Ramirez")),
            new("wk-mon-1on1", "1:1 with Marcus", "meetings", mon, T(13, 30), T(14, 0), Location: "Marcus's desk", Attendees: People("Marcus Johnson")),
            new("wk-mon-pricing", "Pricing sync", "work", mon, T(14, 0), T(15, 0), Location: "Juniper room", Description: "Decide on the annual discount for the Team plan before the December launch.", Attendees: People("Ava Mitchell", "Tyler Hayes", "Andre Williams")),
            new("wk-mon-daniel", "Quick sync with Daniel", "meetings", mon, T(14, 0), T(14, 30), Location: "Zoom", Conference: Zoom("84213369021"), Attendees: People("Daniel Kim")),
            new("wk-mon-hiring", "Hiring debrief", "meetings", mon, T(15, 30), T(16, 15), Location: "Atlas room", Attendees: People("Nathan Cole", "Olivia Bennett")),
            new("wk-mon-climb", "Climbing gym", "personal", mon, T(18, 0), T(19, 0), Location: "Mission Cliffs"),

            // Tuesday (Nov 10)
            new("wk-tue-standup", "Team standup", "meetings", mon.AddDays(1), T(9, 0), T(9, 15), Location: "Google Meet", Description: standupDesc, Conference: standupConf, Attendees: standupTeam),
            new("wk-tue-design", "Design review: onboarding", "work", mon.AddDays(1), T(10, 0), T(11, 30), Location: "Atlas room, 4th floor", Description: "Walk through the new first run flow, then agree on what ships in 4.2.", Attendees: People("Jasmine Brooks", "Chloe Nguyen", "Marcus Johnson", "Olivia Bennett")),
            new("wk-tue-mateo", "Portfolio chat with Mateo", "meetings", mon.AddDays(1), T(11, 0), T(11, 30), Location: "Zoom", Description: "Mateo wants feedback on his case studies before applying for the senior role.", Rsvp: "pending", Conference: Zoom("71930055412"), Attendees: People("Mateo Alvarez")),
            new("wk-tue-focus", "Focus: prototype the new editor", "focus", mon.AddDays(1), T(13, 0), T(15, 0)),
            new("wk-tue-stripe", "Customer call: Stripe", "work", mon.AddDays(1), T(15, 0), T(15, 45), Location: "Zoom", Description: "Quarterly check in with the Stripe design systems team. Agenda in the shared doc.", Conference: Zoom("90155238814"), Attendees: People("Hannah Walsh", "Ryan Sullivan")),
            new("wk-tue-dentist", "Dentist", "personal", mon.AddDays(1), T(17, 0), T(17, 45), Location: "Valencia Dental"),

            // Wednesday (Nov 11)
            new("wk-wed-pack", "Pack for New York", "personal", mon.AddDays(2), T(8, 0), T(8, 30)),
            new("wk-wed-standup", "Team standup", "meetings", mon.AddDays(2), T(9, 0), T(9, 15), Location: "Google Meet", Description: standupDesc, Conference: standupConf, Attendees: standupTeam),
            new("wk-wed-sprint", "Sprint planning", "meetings", mon.AddDays(2), T(9, 30), T(10, 30), Location: "Juniper room", Attendees: People("Daniel Kim", "Olivia Bennett", "Marcus Johnson")),
            new("wk-wed-roadmap", "Roadmap review", "work", mon.AddDays(2), T(10, 30), T(11, 30), Location: "Atlas room", Conference: Meet("rvd-hhjt-pqe"), Attendees: People("Diane Foster", "Nathan Cole")),
            new("wk-wed-interview", "Interview: staff engineer", "meetings", mon.AddDays(2), T(11, 0), T(12, 0), Location: "Juniper room", Attendees: People("Olivia Bennett")),
            new("wk-wed-flight", "Flight UA 1542 to New York", "travel", mon.AddDays(2), T(12, 30), T(18, 5), Location: "SFO Terminal 3, gate F12", Description: "Confirmation K7Q2LM. Seat 14C."),

            // Thursday (Nov 12 — Today!)
            new("wk-thu-standup", "Team standup", "meetings", mon.AddDays(3), T(9, 0), T(9, 15), Location: "Google Meet", Description: standupDesc, Conference: standupConf, Attendees: standupTeam),
            new("wk-thu-strategy", "Offsite: strategy session", "work", mon.AddDays(3), T(9, 30), T(12, 0), Location: "Brooklyn Navy Yard", Description: "2027 bets, pricing and the platform roadmap. Laptops closed for the first hour.", Attendees: People("Diane Foster", "Nathan Cole", "Jasmine Brooks", "Tyler Hayes")),
            new("wk-thu-lunch", "Lunch with the leadership team", "personal", mon.AddDays(3), T(12, 0), T(13, 0), Location: "Olmsted"),
            new("wk-thu-workshops", "Offsite: team workshops", "work", mon.AddDays(3), T(13, 0), T(16, 30), Location: "Brooklyn Navy Yard", Attendees: People("Diane Foster", "Sofia Ramirez", "Andre Williams")),
            new("wk-thu-nathan", "1:1 with Nathan", "meetings", mon.AddDays(3), T(16, 30), T(17, 0), Location: "Walk along the pier", Attendees: People("Nathan Cole")),
            new("wk-thu-dinner", "Dinner at Lilia", "personal", mon.AddDays(3), T(19, 0), T(20, 45), Location: "567 Union Ave", Attendees: People("Jasmine Brooks", "Tyler Hayes")),

            // Friday (Nov 13)
            new("wk-fri-standup", "Team standup", "meetings", mon.AddDays(4), T(9, 0), T(9, 15), Location: "Google Meet", Description: standupDesc, Conference: standupConf, Attendees: standupTeam),
            new("wk-fri-wrap", "Offsite: wrap up and next steps", "work", mon.AddDays(4), T(10, 0), T(12, 0), Location: "Brooklyn Navy Yard", Attendees: People("Diane Foster", "Nathan Cole")),
            new("wk-fri-metrics", "Metrics review", "work", mon.AddDays(4), T(13, 0), T(13, 30), Location: "Google Meet", Conference: Meet("zte-vqmf-ddo"), Attendees: People("Chloe Nguyen")),
            new("wk-fri-github", "Partner sync: GitHub", "work", mon.AddDays(4), T(13, 30), T(14, 15), Location: "Zoom", Description: "Co-marketing for the Universe recap and the Actions integration launch.", Rsvp: "pending", Conference: Zoom("66318402277"), Attendees: People("Jordan Reyes", "Ryan Sullivan")),
            new("wk-fri-flight", "Flight UA 2210 to San Francisco", "travel", mon.AddDays(4), T(15, 0), T(20, 45), Location: "JFK Terminal 7", Description: "Confirmation K7Q2LM. Seat 9A."),

            // Saturday & Sunday (Nov 14–15)
            new("wk-sat-run", "Long run, Golden Gate Park", "personal", mon.AddDays(5), T(8, 0), T(9, 0)),
            new("wk-sat-market", "Farmers market", "personal", mon.AddDays(5), T(9, 30), T(11, 0), Location: "Ferry Building"),
            new("wk-sun-brunch", "Brunch with Jasmine", "personal", mon.AddDays(6), T(11, 0), T(12, 30), Location: "Zazie, Cole Valley", Attendees: People("Jasmine Brooks")),
            new("wk-sun-plan", "Plan the week", "focus", mon.AddDays(6), T(17, 0), T(17, 30)),

            // Teammates Overlay Events (Marcus Johnson & Sofia Ramirez — hidden by default, readOnly!)
            new("tm-marcus-1", "API migration pairing", "marcus", mon, T(10, 0), T(12, 0)),
            new("tm-marcus-2", "Deploy window", "marcus", mon.AddDays(1), T(14, 0), T(15, 0)),
            new("tm-marcus-3", "Platform sync", "marcus", mon.AddDays(2), T(13, 0), T(14, 30)),
            new("tm-marcus-4", "Code review block", "marcus", mon.AddDays(3), T(10, 0), T(11, 0)),
            new("tm-marcus-5", "Incident review", "marcus", mon.AddDays(4), T(9, 30), T(11, 0)),
            new("tm-sofia-1", "Vendor check in", "sofia", mon, T(8, 30), T(9, 0)),
            new("tm-sofia-2", "Office move planning", "sofia", mon.AddDays(1), T(12, 0), T(13, 30)),
            new("tm-sofia-3", "Budget review", "sofia", mon.AddDays(3), T(14, 0), T(15, 30)),
            new("tm-sofia-4", "Payroll sign off", "sofia", mon.AddDays(4), T(11, 30), T(12, 30)),
        };

        // Add lightweight adjacent weeks (-1 and +1) so Prev / Next navigation shows live events
        DateOnly nextMon = mon.AddDays(7);
        list.Add(new("nxt-qbr", "Quarterly business review", "work", nextMon, T(10, 0), T(11, 0), Location: "Google Meet", Description: "Q4 numbers, churn and the 2027 hiring plan. Slides due Friday.", Rsvp: "pending", Conference: Meet("qbr-nwd-qfr"), Attendees: People("Diane Foster", "Andre Williams", "Tyler Hayes")));
        list.Add(new("nxt-prod", "Product review", "work", nextMon.AddDays(1), T(10, 0), T(11, 0), Location: "Atlas room", Attendees: People("Sofia Ramirez", "Daniel Kim")));
        list.Add(new("nxt-deep", "Focus: deep work", "focus", nextMon.AddDays(2), T(13, 0), T(15, 0)));
        list.Add(new("nxt-readout", "Research readout", "work", nextMon.AddDays(3), T(15, 30), T(16, 30), Location: "Juniper room", Attendees: People("Olivia Bennett", "Jasmine Brooks")));

        DateOnly prevMon = mon.AddDays(-7);
        list.Add(new("prv-groom", "Roadmap grooming", "meetings", prevMon.AddDays(1), T(9, 30), T(10, 30), Location: "Juniper room", Attendees: People("Marcus Johnson", "Sofia Ramirez")));
        list.Add(new("prv-spec", "Spec writing", "focus", prevMon.AddDays(2), T(10, 30), T(12, 0)));
        list.Add(new("prv-lunch", "Lunch with Daniel", "personal", prevMon.AddDays(3), T(12, 0), T(13, 0), Location: "Souvla, Hayes Valley", Attendees: People("Daniel Kim")));

        return list;
    }

    // ----------------------------------------------------------------- Internal Data Structures

    private enum DragKind : byte { None, ClickOnly, Create, Move, Resize }

    private readonly record struct DragOrigin(
        DragKind Intent,
        string? EventId,
        DateOnly OriginDate,
        int OriginStartMinute,
        int OriginEndMinute,
        int AnchorMinute,
        int GrabOffsetMinutes,
        Point StartLocal);

    private readonly record struct ActiveDragPreview(
        DragKind Kind,
        string? EventId,
        DateOnly Date,
        int StartMinute,
        int EndMinute,
        string Label);

    private readonly record struct AllDayBar(
        WeekCalendarEvent Event,
        int FromCol,
        int ToCol,
        int Lane,
        bool CutStart,
        bool CutEnd);

    private readonly record struct AllDayLayout(List<AllDayBar> Bars, int LaneCount);

    private readonly record struct PlacedTimedEvent(
        WeekCalendarEvent Event,
        int Column,
        int Span,
        int TotalColumns);

    private readonly record struct EventHitBox(string EventId, Rect Rect, bool ReadOnly);
    private readonly record struct AllDayHitBox(string EventId, Rect Rect);
    private readonly record struct AgendaHitBox(string EventId, Rect Rect);

    private readonly record struct TextCacheKey(
        string Text,
        int FontSizeTenths,
        FontWeight Weight,
        int WidthBucket,
        bool Tabular,
        bool Ellipsis);

    private readonly record struct AvatarVisualCache(
        string Initials,
        Color LightBg,
        Color LightFg,
        Color DarkBg,
        Color DarkFg);

    private sealed record InspectorSnapshot(
        WeekCalendarEvent Event,
        string CalendarName,
        string ColorTone,
        bool ReadOnly,
        bool IsNew);

    private sealed record ToastSnapshot(string Message, bool CanUndo);

    // ----------------------------------------------------------------- Isolated Leaf Components (0 WeekCalendar rebuilds!)

    private sealed partial class TodayButtonLeaf : Component
    {
        public State<bool> CanTodayState { get; set; } = null!;
        public Action? OnClick { get; set; }

        protected override Node Build()
        {
            bool canToday = CanTodayState.Value;
            return new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                Disabled = !canToday,
                OnClick = _ => OnClick?.Invoke(),
                Rest = new AttributeDictionary { ["aria-keyshortcuts"] = "T" },
                Children = [new UIText("Today")],
            };
        }
    }

    private sealed partial class ViewSwitchLeaf : Component
    {
        public IReadOnlyList<SegmentedOption> Options { get; set; } = Array.Empty<SegmentedOption>();
        public State<string> ViewState { get; set; } = null!;
        public Action<string>? OnSelect { get; set; }

        protected override Node Build()
        {
            return new SegmentedControl
            {
                Options = Options,
                Value = ViewState.Value,
                Size = ControlSize.Small,
                OnValueChange = v => OnSelect?.Invoke(v),
                Rest = new AttributeDictionary { ["aria-label"] = "Calendar view" },
            };
        }
    }

    private sealed partial class SidebarLeaf : Component
    {
        private static readonly string[] s_weekdays = ["M", "T", "W", "T", "F", "S", "S"];

        public WeekCalendar Owner { get; set; } = null!;
        public State<int> VersionState { get; set; } = null!;

        protected override Node Build()
        {
            _ = VersionState.Value;
            return new Div
            {
                Class = "hidden @[900px]:flex! flex-col gap-5 w-[238px] shrink-0 border-r border-border bg-surface p-3.5 overflow-y-auto min-h-0",
                Children =
                [
                    BuildMiniMonth(Owner),
                    BuildCalendarsSection(Owner),
                ],
            };
        }

        internal static Div BuildMiniMonth(WeekCalendar owner)
        {
            var monthStart = owner._miniMonth;
            var gridStart = StartOfIsoWeek(monthStart);
            var nextMonth = monthStart.AddMonths(1);
            int daysToNext = nextMonth.DayNumber - gridStart.DayNumber;
            int rows = Math.Clamp((daysToNext + 6) / 7, 5, 6);
            int totalCells = rows * 7;

            var visibleSet = new HashSet<DateOnly>(owner._visibleDays);

            var prevMonthBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => owner.ShiftMiniMonth(-1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3.5")],
            };
            prevMonthBtn.Attributes["type"] = "button";
            prevMonthBtn.Attributes["aria-label"] = "Previous month";

            var nextMonthBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => owner.ShiftMiniMonth(1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
            };
            nextMonthBtn.Attributes["type"] = "button";
            nextMonthBtn.Attributes["aria-label"] = "Next month";

            var weekdayRow = new NodeList(7);
            for (int i = 0; i < s_weekdays.Length; i++)
            {
                weekdayRow.Add(new Span
                {
                    Class = "flex h-6 items-center justify-center text-[11px] font-medium text-muted",
                    Children = [new UIText(s_weekdays[i])],
                });
            }

            var cellNodes = new NodeList(totalCells);
            for (int i = 0; i < totalCells; i++)
            {
                var day = gridStart.AddDays(i);
                bool inMonth = day.Month == monthStart.Month;
                bool isToday = day == owner._today;
                bool inRange = visibleSet.Contains(day);
                bool isRangeStart = inRange && !visibleSet.Contains(day.AddDays(-1));
                bool isRangeEnd = inRange && !visibleSet.Contains(day.AddDays(1));
                var captured = day;

                string rangeClass = inRange
                    ? BlockParts.Cn(
                        "bg-surface-muted",
                        isRangeStart && isRangeEnd ? "rounded-[14px]"
                        : isRangeStart ? "rounded-l-[14px]"
                        : isRangeEnd ? "rounded-r-[14px]"
                        : null)
                    : "";

                var innerPill = new Span
                {
                    Class = BlockParts.Cn(
                        "inline-flex size-6 items-center justify-center rounded-pill text-[11px] tabular-nums",
                        isToday
                            ? "bg-accent text-accent-foreground font-semibold"
                            : inMonth ? "text-foreground" : "text-muted"),
                    Children = [new UIText(day.Day.ToString(CultureInfo.InvariantCulture))],
                };

                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex h-7 w-full items-center justify-center cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        rangeClass),
                    OnClick = _ => owner.JumpToDate(captured),
                    Children = [innerPill],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-label"] = FormatLongDate(day);
                cellNodes.Add(btn);
            }

            return new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between pl-1.5",
                        Children =
                        [
                            new Span
                            {
                                Class = "text-[13px] font-semibold text-foreground",
                                Children = [new UIText(monthStart.ToString("MMMM yyyy", CultureInfo.InvariantCulture))],
                            },
                            new Div { Class = "flex items-center gap-0.5", Children = [prevMonthBtn, nextMonthBtn] },
                        ],
                    },
                    new Div { Class = "grid grid-cols-7", Children = weekdayRow },
                    new Div { Class = "grid grid-cols-7 gap-y-0.5", Children = cellNodes },
                ],
            };
        }

        internal static Div BuildCalendarsSection(WeekCalendar owner)
        {
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            var groups = new List<(string Account, List<WeekCalendarSource> Sources)>(4);
            var lookup = new Dictionary<string, List<WeekCalendarSource>>(StringComparer.Ordinal);
            for (int i = 0; i < owner._calendars.Count; i++)
            {
                var cal = owner._calendars[i];
                if (!lookup.TryGetValue(cal.Account, out var list))
                {
                    list = new List<WeekCalendarSource>(4);
                    lookup[cal.Account] = list;
                    groups.Add((cal.Account, list));
                }
                list.Add(cal);
            }

            var sectionNodes = new NodeList(groups.Count);
            for (int g = 0; g < groups.Count; g++)
            {
                var (account, sources) = groups[g];
                string heading = string.Equals(account, "People", StringComparison.Ordinal)
                    ? "Teammates overlay"
                    : account;

                var rows = new NodeList(sources.Count);
                for (int i = 0; i < sources.Count; i++)
                {
                    var cal = sources[i];
                    bool visible = !owner._hiddenCalendars.Contains(cal.Id);
                    Color swatchColor = ResolveToneColor(cal.ColorTone, isDark);
                    string hex = Oklch.ToCssHex(swatchColor);
                    string capturedId = cal.Id;

                    var checkBox = new Span
                    {
                        Class = "inline-flex size-4 shrink-0 items-center justify-center rounded-[5px]",
                        Style = visible
                            ? $"background-color: {hex}; border: 1.5px solid {hex}; color: #ffffff;"
                            : $"background-color: transparent; border: 1.5px solid {hex};",
                        Children = visible ? [BlockParts.Glyph(ArcIcons.Check, "size-2.5")] : new NodeList(),
                    };

                    var rowChildren = new NodeList { checkBox };

                    if (cal.ReadOnly)
                    {
                        double hue = ComputeDeterministicHue(cal.Name);
                        string avBg = Oklch.ToCssHex(isDark ? Oklch.ToColor(0.34, 0.08, hue) : Oklch.ToColor(0.90, 0.06, hue));
                        string avFg = Oklch.ToCssHex(isDark ? Oklch.ToColor(0.90, 0.08, hue) : Oklch.ToColor(0.34, 0.12, hue));
                        rowChildren.Add(new Span
                        {
                            Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-pill text-[9px] font-semibold",
                            Style = $"background-color: {avBg}; color: {avFg};",
                            Children = [new UIText(BlockParts.InitialsOf(cal.Name))],
                        });
                    }

                    rowChildren.Add(new Span
                    {
                        Class = BlockParts.Cn("text-[13px] truncate", visible ? "text-foreground font-medium" : "text-secondary"),
                        Children = [new UIText(cal.Name)],
                    });

                    var rowBtn = new UIButton
                    {
                        Class = "flex w-full items-center gap-2.5 rounded-[10px] px-2 py-1.5 text-left hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnClick = _ => owner.ToggleCalendar(capturedId),
                        Children = rowChildren,
                    };
                    rowBtn.Attributes["type"] = "button";
                    rowBtn.Attributes["role"] = "checkbox";
                    rowBtn.Attributes["aria-checked"] = visible ? "true" : "false";
                    rowBtn.Attributes["data-calendar-id"] = cal.Id;
                    rows.Add(rowBtn);
                }

                sectionNodes.Add(new Div
                {
                    Class = g > 0 ? "flex flex-col gap-1 border-t border-border-subtle pt-3" : "flex flex-col gap-1",
                    Children =
                    [
                        new Div
                        {
                            Class = "px-2 text-[11px] font-semibold text-muted truncate",
                            Children = [new UIText(heading)],
                        },
                        new Div { Class = "flex flex-col gap-0.5", Children = rows },
                    ],
                });
            }

            return new Div
            {
                Class = "flex flex-col gap-3 border-t border-border-subtle pt-3.5",
                Children = sectionNodes,
            };
        }
    }

    private sealed partial class CompactCalendarsPopoverLeaf : Component
    {
        public WeekCalendar Owner { get; set; } = null!;
        public State<bool> OpenState { get; set; } = null!;
        public State<int> VersionState { get; set; } = null!;

        protected override Node Build()
        {
            bool open = OpenState.Value;
            if (!open) return new Div { Class = "hidden" };
            _ = VersionState.Value;

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => OpenState.Value = false,
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close calendars";

            var drawer = new Div
            {
                Class = "flex h-full w-[268px] max-w-[88%] flex-col gap-4 overflow-y-auto border-r border-border bg-surface-raised p-3.5 shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Calendars")] },
                            closeBtn,
                        ],
                    },
                    SidebarLeaf.BuildMiniMonth(Owner),
                    SidebarLeaf.BuildCalendarsSection(Owner),
                ],
            };
            drawer.Attributes["role"] = "dialog";
            drawer.Attributes["aria-label"] = "Calendars";
            drawer.Attributes["data-slot"] = "arc-week-calendar-drawer";

            return new Div
            {
                Class = "@[900px]:hidden! absolute inset-0 z-30 flex bg-scrim",
                OnPointerDown = _ => OpenState.Value = false,
                Children = [drawer],
            };
        }
    }

    private sealed partial class InspectorLeaf : Component
    {
        private State<bool> _copied = new(false);
        private string? _copiedForEventId;

        public WeekCalendar Owner { get; set; } = null!;
        public State<InspectorSnapshot?> InspectorState { get; set; } = null!;

        protected override Node Build()
        {
            var snap = InspectorState.Value;
            if (snap is null) return new Div { Class = "hidden" };

            var ev = snap.Event;
            if (!string.Equals(_copiedForEventId, ev.Id, StringComparison.Ordinal))
            {
                _copiedForEventId = ev.Id;
                if (_copied.Peek()) _copied = new(false);
            }
            bool copied = _copied.Value;

            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            Color calColor = ResolveToneColor(snap.ColorTone, isDark);
            string calHex = Oklch.ToCssHex(calColor);

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => Owner.CloseInspector(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close details";

            var titleNode = snap.ReadOnly
                ? (Node)new Span
                {
                    Class = "flex-1 min-w-0 text-[15px] font-semibold text-foreground truncate",
                    Children = [new UIText(ev.Title)],
                }
                : new Input
                {
                    Value = ev.Title,
                    ValueChanged = v => Owner.UpdateEventTitle(ev.Id, v),
                    Placeholder = "Add title",
                    Variant = FieldVariant.Ghost,
                    Size = ControlSize.Small,
                    Class = "flex-1 min-w-0 font-semibold",
                };

            var headRow = new Div
            {
                Class = "flex items-center gap-2",
                Children =
                [
                    new Span
                    {
                        Class = "size-3 shrink-0 rounded-pill",
                        Style = $"background-color: {calHex};",
                    },
                    titleNode,
                    closeBtn,
                ],
            };

            // Schedule row + quick steppers
            string scheduleText = ev.IsAllDay
                ? (ev.SpanDays > 1
                    ? FormatShortDate(ev.Date) + " \u2013 " + FormatShortDate(ev.Date.AddDays(ev.SpanDays - 1)) + " \u00B7 All day"
                    : FormatLongDate(ev.Date) + " \u00B7 All day")
                : FormatShortDate(ev.Date) + " \u00B7 " + FormatTimeRange(ev.StartMinute, ev.EndMinute) + " (" + FormatDuration(ev.EndMinute - ev.StartMinute) + ")";

            var timeCol = new NodeList
            {
                new Span { Class = "text-xs font-medium text-foreground tabular-nums", Children = [new UIText(scheduleText)] },
            };

            if (!snap.ReadOnly)
            {
                var steppers = new NodeList
                {
                    SmallActionChip("Day -1", () => Owner.ShiftEventSchedule(ev.Id, -1, 0, 0)),
                    SmallActionChip("Day +1", () => Owner.ShiftEventSchedule(ev.Id, 1, 0, 0)),
                };
                if (!ev.IsAllDay)
                {
                    steppers.Add(SmallActionChip("-30m", () => Owner.ShiftEventSchedule(ev.Id, 0, -30, 0)));
                    steppers.Add(SmallActionChip("+30m", () => Owner.ShiftEventSchedule(ev.Id, 0, 30, 0)));
                    steppers.Add(SmallActionChip("+15m dur", () => Owner.ShiftEventSchedule(ev.Id, 0, 0, 15)));
                }
                timeCol.Add(new Div { Class = "flex items-center gap-1 flex-wrap mt-1.5", Children = steppers });
            }

            var bodyNodes = new NodeList
            {
                headRow,
                new Div
                {
                    Class = "flex items-start gap-2.5",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Clock, "size-4 shrink-0 text-secondary mt-0.5"),
                        new Div { Class = "flex flex-col min-w-0 flex-1", Children = timeCol },
                    ],
                },
            };

            // Inline RSVP section (Yes / Maybe / No)
            if (!string.IsNullOrEmpty(ev.Rsvp) && !snap.ReadOnly)
            {
                string rsvpPrompt = string.Equals(ev.Rsvp, "pending", StringComparison.Ordinal) ? "Going?" : "Your answer";
                bodyNodes.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2 rounded-[12px] bg-surface-muted px-3 py-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(rsvpPrompt)] },
                        new Div
                        {
                            Class = "flex items-center gap-1",
                            Children =
                            [
                                RsvpChoiceButton("Yes", "yes", ev.Rsvp, v => Owner.SetEventRsvp(ev.Id, v)),
                                RsvpChoiceButton("Maybe", "maybe", ev.Rsvp, v => Owner.SetEventRsvp(ev.Id, v)),
                                RsvpChoiceButton("No", "no", ev.Rsvp, v => Owner.SetEventRsvp(ev.Id, v)),
                            ],
                        },
                    ],
                });
            }

            // Video conference row + Copy button
            if (ev.Conference is { } conf)
            {
                string provider = string.Equals(conf.Provider, "zoom", StringComparison.OrdinalIgnoreCase) ? "Zoom" : "Google Meet";
                var copyBtn = new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    Class = copied ? "text-success" : null,
                    OnClick = _ => _copied.Value = true,
                    Children =
                    [
                        BlockParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, "size-3"),
                        new UIText(copied ? "Copied" : "Copy link"),
                    ],
                };

                bodyNodes.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0 flex-1",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Camera, "size-4 shrink-0 text-accent"),
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(provider)] },
                                        new Span { Class = "text-[11px] text-secondary truncate", Children = [new UIText(conf.Url)] },
                                    ],
                                },
                            ],
                        },
                        copyBtn,
                    ],
                });
            }
            else if (!string.IsNullOrEmpty(ev.Location))
            {
                bodyNodes.Add(new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Pin, "size-4 shrink-0 text-secondary"),
                        new Span { Class = "text-xs text-foreground truncate", Children = [new UIText(ev.Location)] },
                    ],
                });
            }

            // Attendees list with statuses
            if (ev.Attendees is { Count: > 0 } attendees)
            {
                int goingCount = 0;
                for (int i = 0; i < attendees.Count; i++)
                {
                    if (string.Equals(attendees[i].Status, "yes", StringComparison.Ordinal)) goingCount++;
                }
                if (string.IsNullOrEmpty(ev.Rsvp) || string.Equals(ev.Rsvp, "yes", StringComparison.Ordinal))
                {
                    goingCount++;
                }

                var attRows = new NodeList();
                int shown = Math.Min(4, attendees.Count);
                for (int i = 0; i < shown; i++)
                {
                    var att = attendees[i];
                    double hue = ComputeDeterministicHue(att.Name);
                    string avBg = Oklch.ToCssHex(isDark ? Oklch.ToColor(0.34, 0.08, hue) : Oklch.ToColor(0.90, 0.06, hue));
                    string avFg = Oklch.ToCssHex(isDark ? Oklch.ToColor(0.90, 0.08, hue) : Oklch.ToColor(0.34, 0.12, hue));
                    string statusText = att.IsOrganizer
                        ? "Organizer"
                        : att.Status switch
                        {
                            "yes" => "Going",
                            "maybe" => "Maybe",
                            "no" => "Declined",
                            _ => "Awaiting",
                        };

                    attRows.Add(new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Span
                                    {
                                        Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-pill text-[9px] font-semibold",
                                        Style = $"background-color: {avBg}; color: {avFg};",
                                        Children = [new UIText(BlockParts.InitialsOf(att.Name))],
                                    },
                                    new Span { Class = "text-xs text-foreground truncate", Children = [new UIText(att.Name)] },
                                ],
                            },
                            new Span
                            {
                                Class = BlockParts.Cn("text-[11px] shrink-0", string.Equals(att.Status, "no", StringComparison.Ordinal) ? "text-danger" : "text-muted"),
                                Children = [new UIText(statusText)],
                            },
                        ],
                    });
                }
                if (attendees.Count > shown)
                {
                    attRows.Add(new Span
                    {
                        Class = "text-[11px] text-muted pl-7",
                        Children = [new UIText("and " + (attendees.Count - shown).ToString(CultureInfo.InvariantCulture) + " more")],
                    });
                }

                bodyNodes.Add(new Div
                {
                    Class = "flex items-start gap-2.5",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Users, "size-4 shrink-0 text-secondary mt-0.5"),
                        new Div
                        {
                            Class = "flex flex-col gap-1.5 flex-1 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 text-xs",
                                    Children =
                                    [
                                        new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText((attendees.Count + 1).ToString(CultureInfo.InvariantCulture) + " people")] },
                                        new Span { Class = "text-secondary tabular-nums", Children = [new UIText(goingCount.ToString(CultureInfo.InvariantCulture) + " going")] },
                                    ],
                                },
                                new Div { Class = "flex flex-col gap-1", Children = attRows },
                            ],
                        },
                    ],
                });
            }

            // Description
            if (!string.IsNullOrEmpty(ev.Description))
            {
                bodyNodes.Add(new Div
                {
                    Class = "flex items-start gap-2.5",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.FileText, "size-4 shrink-0 text-secondary mt-0.5"),
                        new Span { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(ev.Description)] },
                    ],
                });
            }

            // Calendar color swatch picker (or read-only note)
            if (snap.ReadOnly)
            {
                bodyNodes.Add(new Span
                {
                    Class = "text-xs text-muted",
                    Children = [new UIText("On " + snap.CalendarName + "'s calendar \u00B7 view only")],
                });
            }
            else
            {
                var chips = new NodeList();
                for (int i = 0; i < Owner._calendars.Count; i++)
                {
                    var cal = Owner._calendars[i];
                    if (cal.ReadOnly) continue;
                    bool active = string.Equals(cal.Id, ev.CalendarId, StringComparison.Ordinal);
                    string hex = Oklch.ToCssHex(ResolveToneColor(cal.ColorTone, isDark));
                    string capturedCalId = cal.Id;

                    var chip = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-[11px] font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            active ? "border-foreground bg-surface-muted text-foreground" : "border-border bg-transparent text-secondary hover:bg-surface-muted"),
                        OnClick = _ => Owner.UpdateEventCalendar(ev.Id, capturedCalId),
                        Children =
                        [
                            new Span { Class = "size-2 rounded-pill shrink-0", Style = $"background-color: {hex};" },
                            new UIText(cal.Name),
                        ],
                    };
                    chip.Attributes["type"] = "button";
                    chip.Attributes["aria-pressed"] = active ? "true" : "false";
                    chips.Add(chip);
                }

                bodyNodes.Add(new Div { Class = "flex flex-wrap gap-1.5", Children = chips });
            }

            // Footer: Delete + Done
            var footerLeft = snap.ReadOnly
                ? (Node)new Span()
                : new ArcButton
                {
                    Variant = ButtonVariant.Danger,
                    Size = ControlSize.Small,
                    OnClick = _ => Owner.DeleteEvent(ev.Id),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Trash2, "size-3.5"),
                        new UIText("Delete"),
                    ],
                };

            var doneBtn = new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => Owner.CloseInspector(),
                Children = [new UIText("Done")],
            };

            bodyNodes.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle pt-3",
                Children = [footerLeft, doneBtn],
            });

            var card = new Div
            {
                Class = "absolute right-3 top-3 z-30 w-[336px] max-w-[calc(100%-24px)] rounded-[18px] border border-border bg-surface-raised p-4 shadow-floating flex flex-col gap-3",
                Children = bodyNodes,
            };
            card.Attributes["data-slot"] = "arc-week-calendar-inspector";
            card.Attributes["role"] = "dialog";
            card.Attributes["aria-label"] = "Event details";
            return card;
        }

        private static UIButton SmallActionChip(string label, Action onClick)
        {
            var btn = new UIButton
            {
                Class = "inline-flex h-6 items-center justify-center rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer tabular-nums outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => onClick(),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            return btn;
        }

        private static UIButton RsvpChoiceButton(string label, string value, string? current, Action<string> onPick)
        {
            bool active = string.Equals(current, value, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-7 items-center justify-center rounded-pill px-2.5 text-xs font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "bg-foreground text-background" : "bg-surface text-secondary border border-border hover:text-foreground"),
                OnClick = _ => onPick(value),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            return btn;
        }
    }

    private sealed partial class ToastLeaf : Component
    {
        public State<ToastSnapshot?> ToastState { get; set; } = null!;
        public Action? OnUndo { get; set; }
        public Action? OnDismiss { get; set; }

        protected override Node Build()
        {
            var snap = ToastState.Value;
            if (snap is null) return new Div { Class = "hidden" };

            var children = new NodeList
            {
                new Span { Class = "text-xs font-medium truncate pr-1", Children = [new UIText(snap.Message)] },
            };

            if (snap.CanUndo)
            {
                var undoBtn = new UIButton
                {
                    Class = "inline-flex h-7 shrink-0 items-center gap-1 rounded-pill bg-background/20 px-3 text-xs font-semibold text-background hover:bg-background/30 cursor-pointer outline-none",
                    OnClick = _ => OnUndo?.Invoke(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Undo2, "size-3"),
                        new UIText("Undo"),
                    ],
                };
                undoBtn.Attributes["type"] = "button";
                children.Add(undoBtn);
            }

            var dismissBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-pill text-background/75 hover:bg-background/20 hover:text-background cursor-pointer outline-none",
                OnClick = _ => OnDismiss?.Invoke(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            dismissBtn.Attributes["type"] = "button";
            dismissBtn.Attributes["aria-label"] = "Dismiss";
            children.Add(dismissBtn);

            var toast = new Div
            {
                Class = "pointer-events-auto flex items-center gap-2 max-w-[calc(100%-24px)] rounded-pill bg-foreground text-background px-4 py-1.5 shadow-floating",
                Children = children,
            };
            toast.Attributes["data-slot"] = "arc-week-calendar-toast";
            toast.Attributes["role"] = "status";
            return new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-4 z-40 flex justify-center",
                Children = [toast],
            };
        }
    }
}

file static class WeekCalendarNodeExtensions
{
    public static UIText WithClass(this UIText text, string className)
    {
        text.Class = className;
        return text;
    }
}
