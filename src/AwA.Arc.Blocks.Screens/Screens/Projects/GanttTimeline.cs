using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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

/// <summary>Semantic scheduling status of a task or milestone in <see cref="GanttTimeline"/>.</summary>
public enum GanttTaskStatus
{
    Done,
    OnTrack,
    Behind,
    Conflict,
    Upcoming,
}

/// <summary>External reference link attached to a task in <see cref="GanttTimeline"/>.</summary>
public sealed record GanttTaskLink(
    string Kind,
    string Label,
    string? Detail = null,
    string? Url = null);

/// <summary>Project phase descriptor used when grouping rows by phase in <see cref="GanttTimeline"/>.</summary>
public sealed record GanttPhase(string Id, string Name);

/// <summary>Team descriptor with semantic OKLCH tone (<c>orchid</c>, <c>sky</c>, <c>teal</c>, <c>amber</c>).</summary>
public sealed record GanttTeam(string Id, string Name, string Tone);

/// <summary>Activity feed entry recorded for <see cref="GanttTimeline"/>.</summary>
public sealed record GanttActivityUpdate(
    string Id,
    string Person,
    string Text,
    string? TaskId,
    string At);

/// <summary>Scheduled task bar or milestone displayed inside <see cref="GanttTimeline"/>.</summary>
public sealed record GanttTaskItem(
    string Id,
    string PhaseId,
    string Title,
    string Owner,
    int StartDay,
    int DurationDays,
    BlockStatusTone Tone,
    string? DependsOnId = null,
    double Progress = 0.0,
    bool IsMilestone = false,
    string? TeamId = null,
    IReadOnlyList<string>? DependsOn = null,
    IReadOnlyList<GanttTaskLink>? Links = null);

/// <summary>
/// Full-page interactive Gantt timeline screen (1:1 port of official <c>uiarc.dev/components/screens/gantt-timeline</c>):
/// <para>
/// Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping,
/// Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset,
/// a single retained 60fps <see cref="DrawingSurface"/> with pinned task-name tree, two-tier time header,
/// weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows,
/// diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip,
/// plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds
/// and zero idle timers.
/// </para>
/// </summary>
public sealed partial class GanttTimeline : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_chevronStroke = new(1.65f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_arrowStrokeNormal = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_arrowStrokeActive = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_barBorderStroke = new(1f);
    private static readonly Stroke s_barSelectedStroke = new(1.6f);
    private static readonly Stroke s_snapStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round, dashes: [4f, 3f]);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_warnStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private static readonly SegmentedOption[] s_viewOptions =
    [
        new("timeline", "Timeline", ArcIcons.CalendarRange),
        new("list", "List", ArcIcons.List),
        new("activity", "Activity", ArcIcons.Activity),
    ];

    private static readonly SegmentedOption[] s_groupOptions =
    [
        new("phase", "Phase"),
        new("team", "Team"),
        new("owner", "Owner"),
    ];

    private static readonly SegmentedOption[] s_zoomOptions =
    [
        new("day", "Day"),
        new("week", "Week"),
        new("month", "Month"),
    ];

    private static readonly DateTime s_defaultOriginUtc = new(2026, 9, 21, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime s_defaultTodayUtc = new(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc);
    private const int DefaultTodayDay = 52;
    private const int DefaultTotalDays = 119;

    private const float HeaderH = 52f;
    private const float RowH = 36f;
    private const float BarH = 22f;
    private const float BarTopOffset = (RowH - BarH) * 0.5f; // 7px
    private const float WideLeftW = 252f;
    private const float NarrowLeftW = 136f;
    private const float NarrowSurfaceBreakpoint = 560f;
    private const float WidePanelBreakpoint = 980f;
    private const double ScaleDay = 34.0;
    private const double ScaleWeek = 15.0;
    private const double ScaleMonth = 5.0;
    private const double HoverRatePerSec = 14.0;
    private const float DragThresholdPx = 3f;

    /// <summary>Default 4 project phases matching official Arc UI.</summary>
    public static IReadOnlyList<GanttPhase> DefaultPhases { get; } =
    [
        new("discovery", "Discovery"),
        new("design", "Design"),
        new("build", "Build"),
        new("launch", "Launch"),
    ];

    /// <summary>Default 4 teams with OKLCH tones matching official Arc UI.</summary>
    public static IReadOnlyList<GanttTeam> DefaultTeams { get; } =
    [
        new("design", "Design", "orchid"),
        new("mobile", "Mobile", "sky"),
        new("platform", "Platform", "teal"),
        new("growth", "Growth", "amber"),
    ];

    /// <summary>Default collapsed lane IDs matching official Arc UI.</summary>
    public static IReadOnlyList<string> DefaultCollapsedLanes { get; } = ["discovery"];

    /// <summary>Default 18-item Atlas 4.0 roadmap matching official Arc UI.</summary>
    public static IReadOnlyList<GanttTaskItem> DefaultTasks { get; } = CreateDefaultTasks();

    /// <summary>Default 8-item activity feed matching official Arc UI.</summary>
    public static IReadOnlyList<GanttActivityUpdate> DefaultUpdates { get; } = CreateDefaultUpdates();

    // Isolated leaf reactive states (mutations NEVER trigger GanttTimeline.Build()!)
    private readonly State<string> _viewState = new("timeline");
    private readonly State<string> _zoomState = new("week");
    private readonly State<string> _groupState = new("phase");
    private readonly State<string> _searchState = new("");
    private readonly State<int> _headerVersionState = new(0);
    private readonly State<int> _panelVersionState = new(0);
    private readonly State<int> _secondaryViewVersionState = new(0);
    private readonly State<bool> _panelOpenState = new(true);
    private readonly State<bool> _wideShellState = new(true);
    private readonly State<(string Text, bool IsDanger)> _statusState = new(("Drag a bar to move it, or its edges to change dates", false));
    private readonly State<int> _undoCountState = new(0);
    private readonly State<bool> _canResetState = new(false);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();

    // Cached delegates (zero allocations per build/frame)
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<WheelEvent> _wheelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<Rect, float> _contentBoxChangedDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // Synced inputs & live mutable plan state
    private IReadOnlyList<GanttTaskItem>? _syncedTasks;
    private IReadOnlyList<GanttPhase>? _syncedPhases;
    private IReadOnlyList<GanttTeam>? _syncedTeams;
    private IReadOnlyList<GanttActivityUpdate>? _syncedUpdates;
    private DateTime _originUtc = s_defaultOriginUtc;
    private int _todayDay = DefaultTodayDay;
    private int _totalDays = DefaultTotalDays;

    private List<GanttTaskItem> _initialTasks = new();
    private List<GanttTaskItem> _tasks = new();
    private readonly List<List<GanttTaskItem>> _undoStack = new();
    private List<GanttActivityUpdate> _updates = new();
    private readonly HashSet<string> _collapsedLanes = new(StringComparer.Ordinal);
    private int _newTaskCounter = 1;

    private string _activeView = "timeline";
    private string _activeZoom = "week";
    private string _activeGrouping = "phase";
    private string _searchQuery = "";
    private string? _selectedTaskId;
    private string _listSortKey = "start";
    private int _listSortDir = 1;
    private bool _panelUserToggled;
    private bool _panelOpen = true;
    private bool _isWideShell = true;

    // Derived plan & lane structures (recomputed in place on data/filter/group changes)
    private readonly List<TaskPlan> _plans = new();
    private readonly Dictionary<string, TaskPlan> _planById = new(StringComparer.Ordinal);
    private readonly List<LaneModel> _lanes = new();
    private readonly HashSet<string> _visibleTaskIds = new(StringComparer.Ordinal);
    private readonly List<DependencyEdge> _edges = new();
    private int _visibleTaskCount;
    private int _conflictCount;
    private double _overallCompletion;

    // 60Hz spring animation state (pure fields, zero VDOM rebuilds)
    private readonly Dictionary<string, TaskAnim> _taskAnims = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RowAnim> _rowAnims = new(StringComparer.Ordinal);
    private double _scale = ScaleWeek;
    private double _scaleVel;
    private double _scaleTarget = ScaleWeek;
    private double? _zoomAnchorDay;
    private double _scrollX;
    private double _scrollXVel;
    private double _scrollXTarget;
    private bool _scrollXSpringActive;
    private bool _scrollXInitialized;
    private bool _userScrolled;
    private double _scrollY;
    private double _bodyHeight = 684.0;
    private double _bodyHeightVel;
    private double _bodyHeightTarget = 684.0;

    // Hit-test geometry recorded during Paint
    private readonly List<HitRectEntry> _laneHitRects = new();
    private readonly List<HitRectEntry> _taskRowHitRects = new();
    private readonly List<BarHitEntry> _barHitRects = new();
    private readonly Dictionary<string, Rect> _barRectById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Rect> _laneRectById = new(StringComparer.Ordinal);

    // Interactive hover, focus, drag state
    private string? _hoveredRowId;
    private string? _hoveredBarId;
    private DragMode _hoveredEdge = DragMode.None;
    private string? _focusedTaskId;
    private bool _surfaceFocused;
    private DragSession? _drag;
    private float _lastSurfaceW = 920f;
    private float _lastSurfaceH = 680f;
    private float _lastMeasuredH = -1f;
    private float _lastLeftWidth = WideLeftW;

    // Theme-aware cached palettes & TextLayout cache (Color.Black in TextStyle -> zero re-shape on theme switch!)
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private bool _paletteInitialized;
    private bool _paletteDark;
    private readonly Dictionary<string, Color> _toneColors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Color Bg, Paint Fg)> _avatarPalettes = new(StringComparer.Ordinal);
    private readonly PathBuilder _pathBuilder = new();

    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal double CurrentScale => _scale;
    internal double CurrentScrollX => _scrollX;
    internal bool IsDragging => _drag is { Moved: true };

    public GanttTimeline()
    {
        _paintDelegate = PaintGantt;
        _measureDelegate = MeasureGantt;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerDownDelegate = HandlePointerDown;
        _pointerUpDelegate = HandlePointerUp;
        _pointerCancelDelegate = HandlePointerCancel;
        _pointerLeaveDelegate = _ => ClearHover();
        _wheelDelegate = HandleWheel;
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _contentBoxChangedDelegate = HandleContentBoxChanged;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Properties ----

    /// <summary>Project title shown in header and summary panel.</summary>
    public string Title { get; set; } = "Atlas 4.0";

    /// <summary>Workspace label shown in the top breadcrumb.</summary>
    public string Workspace { get; set; } = "Waypoint";

    /// <summary>Reference "today" date in UTC (defaults to 2026-11-12 matching official dataset).</summary>
    public DateTime Today { get; set; } = s_defaultTodayUtc;

    /// <summary>Phases used when grouping rows by phase.</summary>
    public IReadOnlyList<GanttPhase> Phases { get; set; } = DefaultPhases;

    /// <summary>Teams with OKLCH color tones.</summary>
    public IReadOnlyList<GanttTeam> Teams { get; set; } = DefaultTeams;

    /// <summary>Initial task and milestone items.</summary>
    public IReadOnlyList<GanttTaskItem> Tasks { get; set; } = DefaultTasks;

    /// <summary>Initial activity updates.</summary>
    public IReadOnlyList<GanttActivityUpdate> Updates { get; set; } = DefaultUpdates;

    /// <summary>Initial zoom level (<c>"day"</c>, <c>"week"</c>, or <c>"month"</c>).</summary>
    public string DefaultZoom { get; set; } = "week";

    /// <summary>Initial row grouping (<c>"phase"</c>, <c>"team"</c>, or <c>"owner"</c>).</summary>
    public string DefaultGrouping { get; set; } = "phase";

    /// <summary>Initial collapsed lane IDs (defaults to <c>["discovery"]</c>).</summary>
    public IReadOnlyList<string> DefaultCollapsed { get; set; } = DefaultCollapsedLanes;

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked once when mounted for programmatic control or test inspection.</summary>
    public Action<GanttTimeline>? OnReady { get; set; }

    /// <summary>Invoked whenever the schedule is mutated.</summary>
    public Action<IReadOnlyList<GanttTaskItem>>? OnTasksChange { get; set; }

    /// <summary>Invoked whenever the zoom level changes.</summary>
    public Action<string>? OnZoomChange { get; set; }

    /// <summary>Additional CSS classes merged onto the outer screen root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Read-Only State ----

    public string ActiveView => _activeView;
    public string ActiveZoom => _activeZoom;
    public string ActiveGrouping => _activeGrouping;
    public string? SelectedTaskId => _selectedTaskId;
    public string SearchQuery => _searchQuery;
    public int ConflictCount => _conflictCount;
    public int UndoCount => _undoStack.Count;
    public bool IsDetailsPanelOpen => _panelOpen;
    public IReadOnlyList<GanttTaskItem> CurrentTasks => _tasks;
    public IReadOnlySet<string> CollapsedLanes => _collapsedLanes;
    public double OverallCompletion => _overallCompletion;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ---- Public Programmatic Commands (zero GanttTimeline VDOM rebuilds!) ----

    /// <summary>Switches between <c>"timeline"</c>, <c>"list"</c>, and <c>"activity"</c> views.</summary>
    public void SetView(string view)
    {
        string normalized = NormalizeView(view);
        if (string.Equals(_activeView, normalized, StringComparison.Ordinal)) return;
        _activeView = normalized;
        _viewState.Value = normalized;
        _headerVersionState.Value = _headerVersionState.Peek() + 1;
        if (!string.Equals(normalized, "timeline", StringComparison.Ordinal))
        {
            _secondaryViewVersionState.Value = _secondaryViewVersionState.Peek() + 1;
        }
        else
        {
            InvalidateSurfacePaint();
        }
        _announcement.Value = "Switched to " + normalized + " view";
    }

    /// <summary>Switches zoom between <c>"day"</c>, <c>"week"</c>, and <c>"month"</c> with smooth spring scale interpolation.</summary>
    public void SetZoom(string zoom)
    {
        string normalized = NormalizeZoom(zoom);
        if (string.Equals(_activeZoom, normalized, StringComparison.Ordinal)) return;

        float chartW = MathF.Max(120f, _lastSurfaceW - _lastLeftWidth);
        _zoomAnchorDay = (_scrollX + chartW * 0.5) / Math.Max(1.0, _scale);
        _scrollXSpringActive = false;

        _activeZoom = normalized;
        _zoomState.Value = normalized;
        _scaleTarget = ScaleForZoom(normalized);
        OnZoomChange?.Invoke(normalized);
        _announcement.Value = "Zoomed timeline to " + normalized + " scale";

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureLoop();
        }
        else
        {
            _scale = _scaleTarget;
            _scaleVel = 0;
            if (_zoomAnchorDay.HasValue)
            {
                _scrollX = ClampScrollX(_zoomAnchorDay.Value * _scale - chartW * 0.5);
                _zoomAnchorDay = null;
            }
            InvalidateSurfacePaint();
        }
    }

    /// <summary>Changes row grouping between <c>"phase"</c>, <c>"team"</c>, and <c>"owner"</c>.</summary>
    public void SetGrouping(string grouping)
    {
        string normalized = NormalizeGrouping(grouping);
        if (string.Equals(_activeGrouping, normalized, StringComparison.Ordinal)) return;
        _activeGrouping = normalized;
        _groupState.Value = normalized;
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: true);
        SetStatus("Grouped by " + normalized, isDanger: false);
        _secondaryViewVersionState.Value = _secondaryViewVersionState.Peek() + 1;
        _announcement.Value = "Grouped timeline by " + normalized;
    }

    /// <summary>Updates the task name search filter.</summary>
    public void SetSearchQuery(string query)
    {
        string next = query ?? "";
        if (string.Equals(_searchQuery, next, StringComparison.Ordinal)) return;
        _searchQuery = next;
        _searchState.Value = next;
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        _headerVersionState.Value = _headerVersionState.Peek() + 1;
        _secondaryViewVersionState.Value = _secondaryViewVersionState.Peek() + 1;
    }

    /// <summary>Expands or collapses a group lane smoothly on the retained canvas.</summary>
    public void ToggleLane(string laneId)
    {
        if (string.IsNullOrEmpty(laneId)) return;
        bool collapsedNow = _collapsedLanes.Add(laneId);
        if (!collapsedNow)
        {
            _collapsedLanes.Remove(laneId);
        }
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        _announcement.Value = (collapsedNow ? "Collapsed " : "Expanded ") + laneId;
    }

    /// <summary>Selects or clears the active task and updates the isolated details panel leaf.</summary>
    public void SelectTask(string? taskId, bool openPanel = false)
    {
        if (taskId is not null && !_planById.ContainsKey(taskId))
        {
            taskId = null;
        }
        bool changed = !string.Equals(_selectedTaskId, taskId, StringComparison.Ordinal);
        _selectedTaskId = taskId;
        if (taskId is not null)
        {
            _focusedTaskId = taskId;
            if (openPanel && !_panelOpen)
            {
                _panelOpen = true;
                _panelUserToggled = true;
                _panelOpenState.Value = true;
            }
        }
        if (changed || openPanel)
        {
            _panelVersionState.Value = _panelVersionState.Peek() + 1;
            _secondaryViewVersionState.Value = _secondaryViewVersionState.Peek() + 1;
            InvalidateSurfacePaint();
        }
    }

    /// <summary>Toggles the right-hand details / project health panel.</summary>
    public void ToggleDetailsPanel()
    {
        _panelOpen = !_panelOpen;
        _panelUserToggled = true;
        _panelOpenState.Value = _panelOpen;
        _headerVersionState.Value = _headerVersionState.Peek() + 1;
    }

    /// <summary>Scrolls the timeline smoothly to frame Today at 30% from the left edge of the chart viewport.</summary>
    public void ScrollToToday()
    {
        float chartW = MathF.Max(120f, _lastSurfaceW - _lastLeftWidth);
        double target = ClampScrollX((_todayDay + 0.5) * _scaleTarget - chartW * 0.30);
        _zoomAnchorDay = null;
        _userScrolled = true;
        SetStatus("Today is " + FormatShortDate(_todayDay), isDanger: false);

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _scrollXTarget = target;
            _scrollXSpringActive = true;
            EnsureLoop();
        }
        else
        {
            _scrollX = target;
            _scrollXVel = 0;
            _scrollXSpringActive = false;
            InvalidateSurfacePaint();
        }
    }

    /// <summary>Reveals a task (expanding its lane and clearing blocking filters if needed) and scrolls it into view.</summary>
    public void RevealTask(string taskId, bool openPanel = true)
    {
        if (!_planById.TryGetValue(taskId, out var plan)) return;
        if (!_visibleTaskIds.Contains(taskId) && _searchQuery.Length > 0)
        {
            _searchQuery = "";
            _searchState.Value = "";
        }
        string laneId = LaneIdForTask(plan.Task, _activeGrouping);
        if (_collapsedLanes.Remove(laneId))
        {
            RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        }
        else if (!_visibleTaskIds.Contains(taskId))
        {
            RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        }

        if (!string.Equals(_activeView, "timeline", StringComparison.Ordinal))
        {
            SetView("timeline");
        }

        SelectTask(taskId, openPanel);
        ScrollTaskIntoView(plan);
    }

    /// <summary>Undoes the last schedule mutation and springs bars back smoothly.</summary>
    public void Undo()
    {
        if (_undoStack.Count == 0) return;
        var prev = _undoStack[_undoStack.Count - 1];
        _undoStack.RemoveAt(_undoStack.Count - 1);

        GanttTaskItem? diffTask = FindFirstChangedTask(_tasks, prev);
        _tasks = prev;
        if (_selectedTaskId is not null && !_tasks.Any(t => string.Equals(t.Id, _selectedTaskId, StringComparison.Ordinal)))
        {
            _selectedTaskId = null;
        }

        OnTasksChange?.Invoke(_tasks);
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        SyncHeaderAndPanelLeaves();
        SetStatus(diffTask is not null ? "Undid the change to " + diffTask.Title : "Undid last schedule change", isDanger: false);
        _announcement.Value = "Undid last timeline schedule change";
    }

    /// <summary>Resets the roadmap to its initial snapshot.</summary>
    public void ResetPlan()
    {
        if (_undoStack.Count == 0 && TasksEqual(_tasks, _initialTasks)) return;
        _undoStack.Clear();
        _tasks = new List<GanttTaskItem>(_initialTasks);
        _selectedTaskId = null;
        OnTasksChange?.Invoke(_tasks);
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        SyncHeaderAndPanelLeaves();
        SetStatus("Plan reset to its first version", isDanger: false);
        _announcement.Value = "Plan reset to its first version";
    }

    /// <summary>Inserts a new task starting today and selects it for inspection.</summary>
    public void AddNewTask()
    {
        string id = "new-" + (_newTaskCounter++).ToString(CultureInfo.InvariantCulture);
        GanttTaskItem? anchor = _selectedTaskId is not null && _planById.TryGetValue(_selectedTaskId, out var ap) ? ap.Task : null;
        int start = Math.Clamp(_todayDay, 0, Math.Max(0, _totalDays - 6));
        var created = new GanttTaskItem(
            Id: id,
            PhaseId: anchor?.PhaseId ?? "build",
            Title: "Untitled task",
            Owner: "Emma Collins",
            StartDay: start,
            DurationDays: 5,
            Tone: BlockStatusTone.Accent,
            Progress: 0.0,
            IsMilestone: false,
            TeamId: anchor?.TeamId ?? "mobile");

        PushUndoSnapshot();
        int insertAt = anchor is not null ? _tasks.FindIndex(t => string.Equals(t.Id, anchor.Id, StringComparison.Ordinal)) + 1 : _tasks.Count;
        if (insertAt < 0 || insertAt > _tasks.Count) insertAt = _tasks.Count;
        _tasks.Insert(insertAt, created);

        if (_searchQuery.Length > 0)
        {
            _searchQuery = "";
            _searchState.Value = "";
        }
        _collapsedLanes.Remove(LaneIdForTask(created, _activeGrouping));
        AddActivity("You", "added " + created.Title + " to " + PhaseNameOf(created.PhaseId), id);
        OnTasksChange?.Invoke(_tasks);

        if (!string.Equals(_activeView, "timeline", StringComparison.Ordinal))
        {
            SetView("timeline");
        }
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        SelectTask(id, openPanel: true);
        SyncHeaderAndPanelLeaves();
        SetStatus("Added Untitled task. Adjust dates or progress in Details", isDanger: false);
        if (_planById.TryGetValue(id, out var newPlan))
        {
            ScrollTaskIntoView(newPlan);
        }
    }

    // ---- Internal Hit-Test & Inspection Helpers (for tests) ----

    internal bool TryGetTaskBarRect(string taskId, out Rect rect)
        => _barRectById.TryGetValue(taskId, out rect);

    internal bool TryGetLaneToggleRect(string laneId, out Rect rect)
        => _laneRectById.TryGetValue(laneId, out rect);

    internal bool TryGetTask(string taskId, out GanttTaskItem task)
    {
        if (_planById.TryGetValue(taskId, out var plan))
        {
            task = plan.Task;
            return true;
        }
        task = null!;
        return false;
    }

    internal GanttTaskStatus GetTaskStatus(string taskId)
        => _planById.TryGetValue(taskId, out var plan) ? plan.Status : GanttTaskStatus.Upcoming;

    // ---- Lifecycle & Build ----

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
        SyncInputs();

        var headerLeaf = new GanttHeaderLeaf
        {
            Owner = this,
            ViewState = _viewState,
            GroupState = _groupState,
            ZoomState = _zoomState,
            SearchState = _searchState,
            HeaderVersionState = _headerVersionState,
            UndoCountState = _undoCountState,
            PanelOpenState = _panelOpenState,
        };

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = Title + " Gantt chart",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnWheel = _wheelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
            OnContentBoxChanged = _contentBoxChangedDelegate,
        };
        surface.Attributes["data-slot"] = "arc-gantt-canvas";

        var timelineHost = new Div
        {
            Class = "relative flex-1 min-w-0 min-h-0 flex flex-col",
            BindStyle = () => string.Equals(_viewState.Value, "timeline", StringComparison.Ordinal)
                ? "display: flex;"
                : "display: none;",
            Children = [surface],
        };

        var secondaryHost = new GanttSecondaryViewLeaf
        {
            Owner = this,
            ViewState = _viewState,
            VersionState = _secondaryViewVersionState,
        };

        var mainColumn = new Div
        {
            Class = "relative flex flex-1 min-w-0 min-h-0 flex-col bg-surface",
            Children =
            [
                timelineHost,
                secondaryHost,
                new GanttFooterLeaf
                {
                    Owner = this,
                    ViewState = _viewState,
                    StatusState = _statusState,
                    UndoCountState = _undoCountState,
                    CanResetState = _canResetState,
                },
            ],
        };

        var sidePanel = new GanttSidePanelLeaf
        {
            Owner = this,
            PanelVersionState = _panelVersionState,
            PanelOpenState = _panelOpenState,
            WideShellState = _wideShellState,
        };

        var workspaceBody = new Div
        {
            Class = "relative flex w-full flex-1 min-w-0 min-h-0 items-stretch",
            Children = [mainColumn, sidePanel],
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
            Children = [headerLeaf, workspaceBody, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-gantt-timeline",
            "flex w-full h-[760px] min-w-0 flex-col overflow-hidden rounded-surface border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Input Sync & Model Derivation

    private void SyncInputs()
    {
        var tasks = Tasks ?? DefaultTasks;
        var phases = Phases ?? DefaultPhases;
        var teams = Teams ?? DefaultTeams;
        var updates = Updates ?? DefaultUpdates;

        bool changed = !ReferenceEquals(_syncedTasks, tasks)
            || !ReferenceEquals(_syncedPhases, phases)
            || !ReferenceEquals(_syncedTeams, teams)
            || !ReferenceEquals(_syncedUpdates, updates);

        if (_initialized && !changed) return;

        _syncedTasks = tasks;
        _syncedPhases = phases;
        _syncedTeams = teams;
        _syncedUpdates = updates;

        _initialTasks = new List<GanttTaskItem>(tasks);
        _tasks = new List<GanttTaskItem>(tasks);
        _updates = new List<GanttActivityUpdate>(updates);
        _undoStack.Clear();

        _originUtc = s_defaultOriginUtc;
        _todayDay = Math.Max(0, (int)Math.Round((Today.ToUniversalTime().Date - _originUtc).TotalDays));
        int maxEnd = _todayDay + 28;
        for (int i = 0; i < _tasks.Count; i++)
        {
            int end = _tasks[i].StartDay + Math.Max(1, _tasks[i].DurationDays) + 28;
            if (end > maxEnd) maxEnd = end;
        }
        _totalDays = Math.Max(DefaultTotalDays, ((maxEnd + 6) / 7) * 7);

        if (!_initialized)
        {
            _activeZoom = NormalizeZoom(DefaultZoom);
            _zoomState.Value = _activeZoom;
            _scale = ScaleForZoom(_activeZoom);
            _scaleTarget = _scale;

            _activeGrouping = NormalizeGrouping(DefaultGrouping);
            _groupState.Value = _activeGrouping;

            _collapsedLanes.Clear();
            if (DefaultCollapsed is not null)
            {
                for (int i = 0; i < DefaultCollapsed.Count; i++)
                {
                    _collapsedLanes.Add(DefaultCollapsed[i]);
                }
            }
        }

        _initialized = true;
        RebuildDerivedModel(animateRows: false, resetLanes: true);
        _undoCountState.Value = 0;
        _canResetState.Value = false;
    }

    private void RebuildDerivedModel(bool animateRows, bool resetLanes)
    {
        // 1. Build plan lookup
        _plans.Clear();
        _planById.Clear();

        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            int len = t.IsMilestone ? 0 : Math.Max(1, t.DurationDays);
            var plan = new TaskPlan(t, t.StartDay, len, ResolveTeamTone(t));
            _plans.Add(plan);
            _planById[t.Id] = plan;
        }

        // 2. Compute dependency conflicts, edges, status, and weighted overall completion
        _edges.Clear();
        int conflicts = 0;
        double weightedDone = 0;
        double totalWeight = 0;

        for (int i = 0; i < _plans.Count; i++)
        {
            var p = _plans[i];
            bool late = false;

            foreach (string depId in EnumerateDependencies(p.Task))
            {
                if (_planById.TryGetValue(depId, out var dep))
                {
                    bool edgeLate = p.StartDay < dep.StartDay + dep.LengthDays;
                    if (edgeLate) late = true;
                    _edges.Add(new DependencyEdge(dep, p));
                }
            }

            p.IsLate = late;
            p.Status = ComputeStatus(p.Task, p.StartDay, p.LengthDays, late, _todayDay);
            if (late) conflicts++;

            if (!p.Task.IsMilestone)
            {
                totalWeight += p.LengthDays;
                weightedDone += p.LengthDays * Math.Clamp(p.Task.Progress, 0.0, 1.0);
            }
        }

        _conflictCount = conflicts;
        _overallCompletion = totalWeight > 0 ? weightedDone / totalWeight : 0.0;

        // 3. Filter visible tasks
        _visibleTaskIds.Clear();
        string q = _searchQuery.Trim();
        for (int i = 0; i < _plans.Count; i++)
        {
            var p = _plans[i];
            if (q.Length == 0
                || p.Task.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                || p.Task.Owner.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                _visibleTaskIds.Add(p.Task.Id);
            }
        }

        // 4. Build lanes according to active grouping
        _lanes.Clear();
        if (string.Equals(_activeGrouping, "team", StringComparison.Ordinal))
        {
            var teams = _syncedTeams ?? DefaultTeams;
            for (int i = 0; i < teams.Count; i++)
            {
                var team = teams[i];
                var members = new List<TaskPlan>();
                for (int j = 0; j < _plans.Count; j++)
                {
                    if (string.Equals(_plans[j].Task.TeamId, team.Id, StringComparison.Ordinal))
                    {
                        members.Add(_plans[j]);
                    }
                }
                if (members.Count > 0)
                {
                    _lanes.Add(new LaneModel("team:" + team.Id, team.Name, team.Tone, null, members));
                }
            }
            var unassignedTeam = _plans.Where(p => string.IsNullOrEmpty(p.Task.TeamId)).ToList();
            if (unassignedTeam.Count > 0)
            {
                _lanes.Add(new LaneModel("team:none", "General", "sky", null, unassignedTeam));
            }
        }
        else if (string.Equals(_activeGrouping, "owner", StringComparison.Ordinal))
        {
            var seenOwners = new List<string>();
            for (int i = 0; i < _plans.Count; i++)
            {
                string owner = _plans[i].Task.Owner;
                if (!seenOwners.Contains(owner, StringComparer.Ordinal))
                {
                    seenOwners.Add(owner);
                }
            }
            for (int i = 0; i < seenOwners.Count; i++)
            {
                string owner = seenOwners[i];
                var members = _plans.Where(p => string.Equals(p.Task.Owner, owner, StringComparison.Ordinal)).ToList();
                _lanes.Add(new LaneModel("owner:" + owner, owner, null, owner, members));
            }
        }
        else
        {
            var phases = _syncedPhases ?? DefaultPhases;
            for (int i = 0; i < phases.Count; i++)
            {
                var phase = phases[i];
                var members = new List<TaskPlan>();
                for (int j = 0; j < _plans.Count; j++)
                {
                    if (string.Equals(_plans[j].Task.PhaseId, phase.Id, StringComparison.Ordinal))
                    {
                        members.Add(_plans[j]);
                    }
                }
                _lanes.Add(new LaneModel(phase.Id, phase.Name, null, null, members));
            }
        }

        // 5. Assign vertical row Y & visibility targets
        int rowIndex = 0;
        int visibleTasks = 0;

        for (int i = 0; i < _lanes.Count; i++)
        {
            var lane = _lanes[i];
            int matchingCount = 0;
            for (int m = 0; m < lane.Members.Count; m++)
            {
                if (_visibleTaskIds.Contains(lane.Members[m].Task.Id)) matchingCount++;
            }

            lane.VisibleMemberCount = matchingCount;
            double laneY = rowIndex * RowH;
            double laneVis = matchingCount > 0 ? 1.0 : 0.0;
            if (matchingCount > 0) rowIndex++;

            bool isCollapsed = _collapsedLanes.Contains(lane.Id);
            lane.IsCollapsed = isCollapsed;

            var laneRowAnim = GetOrCreateRowAnim(lane.Id, laneY, laneVis, resetLanes && animateRows);
            laneRowAnim.TargetY = laneY;
            laneRowAnim.TargetVis = laneVis;
            laneRowAnim.TargetChevron = isCollapsed ? 0.0 : 1.0;
            if (!animateRows)
            {
                laneRowAnim.Y = laneY;
                laneRowAnim.YVel = 0;
                laneRowAnim.Vis = laneVis;
                laneRowAnim.Chevron = laneRowAnim.TargetChevron;
            }
            else if (resetLanes)
            {
                laneRowAnim.Y = laneY;
                laneRowAnim.YVel = 0;
                laneRowAnim.Vis = 0.0;
            }

            for (int m = 0; m < lane.Members.Count; m++)
            {
                var plan = lane.Members[m];
                bool taskVisible = !isCollapsed && _visibleTaskIds.Contains(plan.Task.Id);
                double taskY = taskVisible ? rowIndex * RowH : laneY;
                double taskVis = taskVisible ? 1.0 : 0.0;
                if (taskVisible)
                {
                    rowIndex++;
                    visibleTasks++;
                }

                var rowAnim = GetOrCreateRowAnim(plan.Task.Id, taskY, taskVis, false);
                rowAnim.TargetY = taskY;
                rowAnim.TargetVis = taskVis;
                if (!animateRows)
                {
                    rowAnim.Y = taskY;
                    rowAnim.YVel = 0;
                    rowAnim.Vis = taskVis;
                }

                var taskAnim = GetOrCreateTaskAnim(plan.Task.Id, plan.StartDay, plan.LengthDays);
                taskAnim.TargetStart = plan.StartDay;
                taskAnim.TargetLen = plan.LengthDays;
                if (!animateRows && (_drag is null || !string.Equals(_drag.TaskId, plan.Task.Id, StringComparison.Ordinal)))
                {
                    taskAnim.Start = plan.StartDay;
                    taskAnim.StartVel = 0;
                    taskAnim.Len = plan.LengthDays;
                    taskAnim.LenVel = 0;
                }
            }
        }

        _visibleTaskCount = visibleTasks;
        _bodyHeightTarget = Math.Max(RowH * 4, rowIndex * RowH);
        if (!animateRows)
        {
            _bodyHeight = _bodyHeightTarget;
            _bodyHeightVel = 0;
            InvalidateSurfaceLayout();
        }
        else
        {
            EnsureLoop();
        }
    }

    private RowAnim GetOrCreateRowAnim(string key, double initialY, double initialVis, bool fadeIn)
    {
        if (!_rowAnims.TryGetValue(key, out var anim))
        {
            anim = new RowAnim
            {
                Y = initialY,
                TargetY = initialY,
                Vis = fadeIn ? 0.0 : initialVis,
                TargetVis = initialVis,
                Chevron = 1.0,
                TargetChevron = 1.0,
            };
            _rowAnims[key] = anim;
        }
        return anim;
    }

    private TaskAnim GetOrCreateTaskAnim(string taskId, double start, double len)
    {
        if (!_taskAnims.TryGetValue(taskId, out var anim))
        {
            anim = new TaskAnim
            {
                Start = start,
                TargetStart = start,
                Len = len,
                TargetLen = len,
            };
            _taskAnims[taskId] = anim;
        }
        return anim;
    }

    // ----------------------------------------------------------------- Mutations (Details panel & Drag commit)

    private void CommitTaskDates(string taskId, int newStart, int newLen, bool isResize)
    {
        if (!_planById.TryGetValue(taskId, out var plan)) return;
        var task = plan.Task;
        int clampedStart = Math.Clamp(newStart, 0, Math.Max(0, _totalDays - Math.Max(1, newLen)));
        int clampedLen = task.IsMilestone ? 0 : Math.Clamp(newLen, 1, Math.Max(1, _totalDays - clampedStart));

        if (clampedStart == plan.StartDay && clampedLen == plan.LengthDays)
        {
            // Snap spring cleanly back to original day if dragged < 0.5 day
            if (_taskAnims.TryGetValue(taskId, out var a))
            {
                a.TargetStart = plan.StartDay;
                a.TargetLen = plan.LengthDays;
                if (EffectiveMotionLevel == ArcMotionLevel.Full) EnsureLoop();
                else
                {
                    a.Start = a.TargetStart;
                    a.Len = a.TargetLen;
                    InvalidateSurfacePaint();
                }
            }
            return;
        }

        PushUndoSnapshot();
        var updated = task with { StartDay = clampedStart, DurationDays = clampedLen };
        ReplaceTask(taskId, updated);

        string rangeText = FormatDateRange(clampedStart, clampedLen, task.IsMilestone);
        AddActivity("You", (isResize ? "resized " : "moved ") + task.Title + " to " + rangeText, taskId);
        OnTasksChange?.Invoke(_tasks);
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);

        // Build informative status message (highlight conflicts in danger tone, matching official!)
        var newPlan = _planById[taskId];
        TaskPlan? conflictingPrereq = null;
        foreach (string depId in EnumerateDependencies(updated))
        {
            if (_planById.TryGetValue(depId, out var dep) && newPlan.StartDay < dep.StartDay + dep.LengthDays)
            {
                conflictingPrereq = dep;
                break;
            }
        }
        TaskPlan? conflictingDependent = null;
        if (conflictingPrereq is null)
        {
            for (int i = 0; i < _plans.Count; i++)
            {
                var other = _plans[i];
                if (other.IsLate && EnumerateDependencies(other.Task).Contains(taskId, StringComparer.Ordinal))
                {
                    conflictingDependent = other;
                    break;
                }
            }
        }

        if (conflictingPrereq is not null)
        {
            SetStatus(
                updated.Title + " now starts before " + conflictingPrereq.Task.Title + (conflictingPrereq.Task.IsMilestone ? "" : " ends"),
                isDanger: true);
        }
        else if (conflictingDependent is not null)
        {
            SetStatus(
                conflictingDependent.Task.Title + " now starts before " + updated.Title + (updated.IsMilestone ? "" : " ends"),
                isDanger: true);
        }
        else
        {
            SetStatus(updated.Title + ": " + rangeText, isDanger: false);
        }

        SyncHeaderAndPanelLeaves();
    }

    private void EditTask(string taskId, Func<GanttTaskItem, GanttTaskItem> transform, string activityText, string statusText)
    {
        if (!_planById.TryGetValue(taskId, out var plan)) return;
        var next = transform(plan.Task);
        if (next == plan.Task) return;

        PushUndoSnapshot();
        ReplaceTask(taskId, next);
        AddActivity("You", activityText, taskId);
        OnTasksChange?.Invoke(_tasks);
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        SyncHeaderAndPanelLeaves();
        SetStatus(statusText, isDanger: false);
    }

    private void DeleteTask(string taskId)
    {
        if (!_planById.TryGetValue(taskId, out var plan)) return;
        string name = plan.Task.Title;
        PushUndoSnapshot();

        var next = new List<GanttTaskItem>(_tasks.Count);
        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            if (string.Equals(t.Id, taskId, StringComparison.Ordinal)) continue;
            string? depId = string.Equals(t.DependsOnId, taskId, StringComparison.Ordinal) ? null : t.DependsOnId;
            IReadOnlyList<string>? deps = t.DependsOn;
            if (deps is not null && deps.Contains(taskId, StringComparer.Ordinal))
            {
                deps = deps.Where(d => !string.Equals(d, taskId, StringComparison.Ordinal)).ToArray();
            }
            next.Add(t with { DependsOnId = depId, DependsOn = deps });
        }
        _tasks = next;
        _selectedTaskId = null;

        AddActivity("You", "deleted " + name, null);
        OnTasksChange?.Invoke(_tasks);
        RebuildDerivedModel(animateRows: EffectiveMotionLevel == ArcMotionLevel.Full, resetLanes: false);
        SyncHeaderAndPanelLeaves();
        SetStatus("Deleted " + name + ". Undo brings it back", isDanger: false);
    }

    private void PushUndoSnapshot()
    {
        if (_undoStack.Count >= 30) _undoStack.RemoveAt(0);
        _undoStack.Add(new List<GanttTaskItem>(_tasks));
    }

    private void ReplaceTask(string taskId, GanttTaskItem updated)
    {
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (string.Equals(_tasks[i].Id, taskId, StringComparison.Ordinal))
            {
                _tasks[i] = updated;
                return;
            }
        }
    }

    private void AddActivity(string person, string text, string? taskId)
    {
        _updates.Insert(0, new GanttActivityUpdate(
            "u-" + (_updates.Count + 1).ToString(CultureInfo.InvariantCulture),
            person,
            text,
            taskId,
            "Just now"));
    }

    private void SetStatus(string text, bool isDanger)
    {
        _statusState.Value = (text, isDanger);
    }

    private void SyncHeaderAndPanelLeaves()
    {
        _undoCountState.Value = _undoStack.Count;
        _canResetState.Value = _undoStack.Count > 0 || !TasksEqual(_tasks, _initialTasks);
        _headerVersionState.Value = _headerVersionState.Peek() + 1;
        _panelVersionState.Value = _panelVersionState.Peek() + 1;
        _secondaryViewVersionState.Value = _secondaryViewVersionState.Peek() + 1;
    }

    // ----------------------------------------------------------------- 60Hz Zero-Rebuild Animation Loop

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

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.05) dt = 0.016;

        FrameTickCount++;
        bool anyMoving = false;
        bool heightChanged = false;

        // 1. Zoom scale spring (with viewport center day anchor!)
        if (StepSpring(ref _scale, ref _scaleVel, _scaleTarget, dt, ArcMotionPresets.Smooth, 0.01, 0.05))
        {
            anyMoving = true;
            if (_zoomAnchorDay.HasValue)
            {
                float chartW = MathF.Max(120f, _lastSurfaceW - _lastLeftWidth);
                _scrollX = ClampScrollX(_zoomAnchorDay.Value * _scale - chartW * 0.5);
            }
        }
        else if (_zoomAnchorDay.HasValue)
        {
            float chartW = MathF.Max(120f, _lastSurfaceW - _lastLeftWidth);
            _scrollX = ClampScrollX(_zoomAnchorDay.Value * _scale - chartW * 0.5);
            _zoomAnchorDay = null;
        }

        // 2. Smooth horizontal scroll spring (Today jump / Reveal)
        if (_scrollXSpringActive)
        {
            if (StepSpring(ref _scrollX, ref _scrollXVel, _scrollXTarget, dt, ArcMotionPresets.Smooth, 0.4, 2.0))
            {
                anyMoving = true;
            }
            else
            {
                _scrollX = _scrollXTarget;
                _scrollXVel = 0;
                _scrollXSpringActive = false;
            }
        }

        // 3. Body height spring
        double prevBodyH = _bodyHeight;
        if (StepSpring(ref _bodyHeight, ref _bodyHeightVel, _bodyHeightTarget, dt, ArcMotionPresets.Smooth, 0.3, 1.5))
        {
            anyMoving = true;
        }
        if (Math.Abs(_bodyHeight - prevBodyH) >= 0.5)
        {
            heightChanged = true;
        }

        // 4. Row Y, visibility, chevron, and hover springs
        double visBlend = 1.0 - Math.Exp(-12.0 * dt);
        double hoverBlend = 1.0 - Math.Exp(-HoverRatePerSec * dt);
        foreach (var kv in _rowAnims)
        {
            var r = kv.Value;
            anyMoving |= StepSpring(ref r.Y, ref r.YVel, r.TargetY, dt, ArcMotionPresets.Smooth, 0.25, 1.0);

            if (Math.Abs(r.Vis - r.TargetVis) > 0.005)
            {
                r.Vis += (r.TargetVis - r.Vis) * visBlend;
                if (Math.Abs(r.Vis - r.TargetVis) <= 0.005) r.Vis = r.TargetVis;
                else anyMoving = true;
            }

            if (Math.Abs(r.Chevron - r.TargetChevron) > 0.005)
            {
                r.Chevron += (r.TargetChevron - r.Chevron) * hoverBlend;
                if (Math.Abs(r.Chevron - r.TargetChevron) <= 0.005) r.Chevron = r.TargetChevron;
                else anyMoving = true;
            }

            double hoverTarget = string.Equals(kv.Key, _hoveredRowId, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (Math.Abs(r.Hover - hoverTarget) > 0.005)
            {
                r.Hover += (hoverTarget - r.Hover) * hoverBlend;
                if (Math.Abs(r.Hover - hoverTarget) <= 0.005) r.Hover = hoverTarget;
                else anyMoving = true;
            }
        }

        // 5. Task bar start & length springs (skip actively dragged task!)
        string? draggedId = _drag is { Moved: true } ? _drag.TaskId : null;
        foreach (var kv in _taskAnims)
        {
            var a = kv.Value;
            if (string.Equals(kv.Key, draggedId, StringComparison.Ordinal)) continue;
            anyMoving |= StepSpring(ref a.Start, ref a.StartVel, a.TargetStart, dt, ArcMotionPresets.Snappy, 0.005, 0.02);
            anyMoving |= StepSpring(ref a.Len, ref a.LenVel, a.TargetLen, dt, ArcMotionPresets.Snappy, 0.005, 0.02);
        }

        if (heightChanged && MathF.Abs((float)(HeaderH + _bodyHeight) - _lastMeasuredH) >= 0.5f)
        {
            InvalidateSurfaceLayout();
        }
        else
        {
            InvalidateSurfacePaint();
        }

        if (anyMoving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double posEps, double velEps)
    {
        double disp = value - target;
        if (Math.Abs(disp) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDisp, nextVel) = SpringSolver.Evaluate(spec, disp, velocity, dt);
        if (Math.Abs(nextDisp) <= posEps && Math.Abs(nextVel) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        value = target + nextDisp;
        velocity = nextVel;
        return true;
    }

    // ----------------------------------------------------------------- Measure & Retained Painting

    private Size MeasureGantt(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 80f ? ctx.AvailableWidth : 920f;
        float h = MathF.Ceiling(HeaderH + MathF.Max(RowH * 5f, (float)_bodyHeight));
        _lastSurfaceW = w;
        _lastMeasuredH = h;
        return new Size(w, h);
    }

    private void HandleContentBoxChanged(Rect box, float _)
    {
        float prevW = _lastSurfaceW;
        if (box.Width > 40f)
        {
            _lastSurfaceW = box.Width;
            _lastSurfaceH = box.Height;
        }

        float rootW = box.Width;
        if (_rootRef.Current is { } rootEl)
        {
            var rr = rootEl.BoundingRect;
            if (!rr.IsFinite) rr = rootEl.GetBoundingClientRect();
            if (rr.IsFinite && rr.Width > 40f) rootW = rr.Width;
        }

        bool wideNow = rootW >= WidePanelBreakpoint;
        if (wideNow != _isWideShell)
        {
            _isWideShell = wideNow;
            _wideShellState.Value = wideNow;
            if (!_panelUserToggled)
            {
                _panelOpen = wideNow;
                _panelOpenState.Value = wideNow;
            }
        }

        if ((!_scrollXInitialized || (!_userScrolled && MathF.Abs(_lastSurfaceW - prevW) > 20f)) && _lastSurfaceW > 80f)
        {
            _scrollXInitialized = true;
            float leftW = _lastSurfaceW < NarrowSurfaceBreakpoint ? NarrowLeftW : WideLeftW;
            float chartW = MathF.Max(120f, _lastSurfaceW - leftW);
            _scrollX = ClampScrollX((_todayDay + 0.5) * _scale - chartW * 0.30);
            InvalidateSurfacePaint();
        }
    }

    private void PaintGantt(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 40f || h <= HeaderH) return;

        _lastSurfaceW = w;
        _lastSurfaceH = h;

        bool narrow = w < NarrowSurfaceBreakpoint;
        float leftW = narrow ? NarrowLeftW : WideLeftW;
        _lastLeftWidth = leftW;
        float chartX0 = bounds.Left + leftW;
        float chartW = MathF.Max(40f, w - leftW);
        float bodyTop = bounds.Top + HeaderH;
        float bodyH = MathF.Max(0f, h - HeaderH);

        if (!_scrollXInitialized)
        {
            _scrollXInitialized = true;
            _scrollX = ClampScrollX((_todayDay + 0.5) * _scale - chartW * 0.30);
        }
        else
        {
            _scrollX = ClampScrollX(_scrollX);
        }

        float maxScrollY = MathF.Max(0f, (float)_bodyHeight - bodyH);
        _scrollY = Math.Clamp(_scrollY, 0.0, maxScrollY);

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureTextEngine(engine);
        EnsurePalettes(isDark);

        double scale = _scale;
        float scrollX = (float)_scrollX;
        float scrollY = (float)_scrollY;

        var paintFg = new Paint(tokens.Foreground);
        var paintSecondary = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);
        var paintAccentFg = new Paint(tokens.AccentForeground);
        Color selectRowBg = ArcColor.WithOpacity(isDark ? tokens.Foreground : tokens.Accent, 0.075);

        // Reset hit-test caches
        _laneHitRects.Clear();
        _taskRowHitRects.Clear();
        _barHitRects.Clear();
        _barRectById.Clear();
        _laneRectById.Clear();

        // Fill base canvas background
        dc.FillRect(bounds, tokens.Surface);

        // ============================================================
        // 1. RIGHT CHART BODY (clipped to [chartX0..bounds.Right, bodyTop..bounds.Bottom])
        // ============================================================
        dc.Save();
        dc.ClipRect(new Rect(chartX0, bodyTop, chartW, bodyH), antiAlias: false);

        // 1a. Weekend shading & vertical grid lines
        PaintGridColumns(dc, tokens, isDark, chartX0, bodyTop, chartW, bodyH, scale, scrollX);

        // 1b. Horizontal row dividers
        int firstRowLine = Math.Max(0, (int)MathF.Floor(scrollY / RowH));
        int lastRowLine = (int)MathF.Ceiling((scrollY + bodyH) / RowH);
        for (int r = firstRowLine; r <= lastRowLine; r++)
        {
            float ly = bodyTop + (r + 1) * RowH - scrollY - 1f;
            if (ly >= bodyTop && ly <= bounds.Bottom)
            {
                dc.FillRect(new Rect(chartX0, ly, chartW, 1f), tokens.BorderSubtle);
            }
        }

        // 1c. Selected row band across chart
        if (_selectedTaskId is not null && _rowAnims.TryGetValue(_selectedTaskId, out var selRow) && selRow.Vis > 0.01)
        {
            float sy = bodyTop + (float)selRow.Y - scrollY;
            dc.FillRect(new Rect(chartX0, sy, chartW, RowH), ArcColor.WithOpacity(selectRowBg, selRow.Vis));
        }

        // 1d. Lane group summary bars
        for (int i = 0; i < _lanes.Count; i++)
        {
            var lane = _lanes[i];
            if (lane.VisibleMemberCount == 0 || !_rowAnims.TryGetValue(lane.Id, out var lRow) || lRow.Vis <= 0.01)
                continue;

            double minS = double.MaxValue;
            double maxE = double.MinValue;
            double weightSum = 0;
            double doneSum = 0;
            for (int m = 0; m < lane.Members.Count; m++)
            {
                var mp = lane.Members[m];
                if (!_visibleTaskIds.Contains(mp.Task.Id)) continue;
                var ta = GetAnimSnapshot(mp.Task.Id, mp);
                if (ta.Start < minS) minS = ta.Start;
                double end = ta.Start + Math.Max(1.0, ta.Len);
                if (end > maxE) maxE = end;
                if (!mp.Task.IsMilestone)
                {
                    weightSum += mp.LengthDays;
                    doneSum += mp.LengthDays * Math.Clamp(mp.Task.Progress, 0.0, 1.0);
                }
            }

            if (minS < maxE)
            {
                float sx = chartX0 + (float)(minS * scale) - scrollX;
                float sw = MathF.Max(6f, (float)((maxE - minS) * scale));
                float sy = bodyTop + (float)lRow.Y - scrollY + (RowH - 5f) * 0.5f;
                float vis = (float)lRow.Vis;

                if (sy + 6f >= bodyTop && sy <= bounds.Bottom && sx + sw >= chartX0 && sx <= bounds.Right)
                {
                    var trackRect = new Rect(sx, sy, sw, 5f);
                    dc.FillRoundRect(new RoundRect(trackRect, 2.5f), ArcColor.WithOpacity(tokens.Foreground, 0.11 * vis));
                    double pct = weightSum > 0 ? doneSum / weightSum : 0.0;
                    if (pct > 0.005)
                    {
                        float fillW = MathF.Max(4f, sw * (float)pct);
                        dc.FillRoundRect(new RoundRect(new Rect(sx, sy, fillW, 5f), 2.5f), ArcColor.WithOpacity(tokens.Foreground, 0.42 * vis));
                    }
                }
            }
        }

        // 1e. Vector dependency arrows (orthogonal with rounded 6px elbows & crisp arrowheads)
        PaintDependencyArrows(dc, tokens, chartX0, bodyTop, scale, scrollX, scrollY);

        // 1f. Today vertical hairline
        float todayX = chartX0 + (float)((_todayDay + 0.5) * scale) - scrollX;
        if (todayX >= chartX0 - 2f && todayX <= bounds.Right + 2f)
        {
            dc.FillRect(new Rect(MathF.Round(todayX), bodyTop, 1.25f, bodyH), tokens.Accent);
        }

        // 1g. Snap ghost + vertical snap guide when dragging
        if (_drag is { Moved: true, TaskId: { } activeTaskId } activeDrag && _planById.TryGetValue(activeTaskId, out var dragPlan) && _rowAnims.TryGetValue(activeTaskId, out var dragRow))
        {
            float snapY = bodyTop + (float)dragRow.Y - scrollY + BarTopOffset;
            float snapX = dragPlan.Task.IsMilestone
                ? chartX0 + (float)((activeDrag.SnappedStart + 0.5) * scale) - scrollX
                : chartX0 + (float)(activeDrag.SnappedStart * scale) - scrollX;

            // Vertical snap guide line spanning chart body
            float guideX = activeDrag.Mode == DragMode.ResizeEnd
                ? chartX0 + (float)((activeDrag.SnappedStart + activeDrag.SnappedLen) * scale) - scrollX
                : snapX;
            dc.FillRect(new Rect(MathF.Round(guideX), bodyTop, 1f, bodyH), ArcColor.WithOpacity(tokens.Accent, 0.38));

            if (dragPlan.Task.IsMilestone)
            {
                PaintDiamondOutline(dc, snapX, snapY + BarH * 0.5f, 8.5f, ArcColor.WithOpacity(tokens.Foreground, 0.5));
            }
            else
            {
                float snapW = MathF.Max(6f, (float)(activeDrag.SnappedLen * scale));
                var snapRr = new RoundRect(new Rect(snapX, snapY, snapW, BarH), 6f);
                dc.StrokeRoundRect(snapRr, ArcColor.WithOpacity(tokens.Foreground, 0.45), s_snapStroke);
            }
        }

        // 1h. Task bars & milestone diamonds (paint non-dragged first, dragged bar on top)
        TaskPlan? deferredDragged = null;
        for (int i = 0; i < _plans.Count; i++)
        {
            var plan = _plans[i];
            if (_drag is { Moved: true } d && string.Equals(d.TaskId, plan.Task.Id, StringComparison.Ordinal))
            {
                deferredDragged = plan;
                continue;
            }
            PaintTaskBarOrMilestone(dc, engine, tokens, isDark, plan, bounds, chartX0, bodyTop, scale, scrollX, scrollY, isDragged: false, paintFg, paintMuted);
        }
        if (deferredDragged is not null)
        {
            PaintTaskBarOrMilestone(dc, engine, tokens, isDark, deferredDragged, bounds, chartX0, bodyTop, scale, scrollX, scrollY, isDragged: true, paintFg, paintMuted);
        }

        // 1i. Floating live date/duration tooltip while dragging
        if (_drag is { Moved: true, TaskId: { } tipTaskId } tipDrag && _planById.TryGetValue(tipTaskId, out var tipPlan) && _rowAnims.TryGetValue(tipTaskId, out var tipRow))
        {
            var anim = GetAnimSnapshot(tipPlan.Task.Id, tipPlan);
            float barY = bodyTop + (float)tipRow.Y - scrollY + BarTopOffset;
            float centerX = tipPlan.Task.IsMilestone
                ? chartX0 + (float)((anim.Start + 0.5) * scale) - scrollX
                : chartX0 + (float)((anim.Start + Math.Max(0.5, anim.Len) * 0.5) * scale) - scrollX;

            string tipText = FormatDateRange(tipDrag.SnappedStart, tipDrag.SnappedLen, tipPlan.Task.IsMilestone);
            var tipLayout = GetCachedText(engine, tipText, 11.5f, FontWeight.Medium, tabular: true, maxWidth: 240f);
            float padX = 8f, padY = 4f;
            float tipW = tipLayout.Width + padX * 2f;
            float tipH = tipLayout.Height + padY * 2f;
            float tipX = Math.Clamp(centerX - tipW * 0.5f, chartX0 + 6f, bounds.Right - tipW - 6f);
            bool placeBelow = barY - tipH - 6f < bodyTop + 2f;
            float tipY = placeBelow ? barY + BarH + 6f : barY - tipH - 6f;

            dc.FillRoundRect(new RoundRect(new Rect(tipX, tipY, tipW, tipH), 7f), tokens.Foreground);
            tipLayout.Paint(dc, new Point(tipX + padX, tipY + padY), new Paint(tokens.Background));
        }

        // Empty search state overlay inside chart
        if (_visibleTaskCount == 0)
        {
            var emptyText = GetCachedText(engine, "No tasks match your filter", 13f, FontWeight.Medium, tabular: false, maxWidth: chartW - 32f);
            float ex = chartX0 + (chartW - emptyText.Width) * 0.5f;
            float ey = bodyTop + MathF.Min(bodyH * 0.4f, 120f);
            emptyText.Paint(dc, new Point(ex, ey), paintMuted);
        }

        dc.Restore();

        // ============================================================
        // 2. LEFT PINNED TASK-NAME TREE COLUMN
        // ============================================================
        dc.Save();
        dc.ClipRect(new Rect(bounds.Left, bodyTop, leftW, bodyH), antiAlias: false);
        dc.FillRect(new Rect(bounds.Left, bodyTop, leftW, bodyH), tokens.Surface);

        // Horizontal dividers matching right side
        for (int r = firstRowLine; r <= lastRowLine; r++)
        {
            float ly = bodyTop + (r + 1) * RowH - scrollY - 1f;
            if (ly >= bodyTop && ly <= bounds.Bottom)
            {
                dc.FillRect(new Rect(bounds.Left, ly, leftW, 1f), tokens.BorderSubtle);
            }
        }

        // Selected row highlight
        if (_selectedTaskId is not null && _rowAnims.TryGetValue(_selectedTaskId, out var selLeftRow) && selLeftRow.Vis > 0.01)
        {
            float sy = bodyTop + (float)selLeftRow.Y - scrollY;
            dc.FillRect(new Rect(bounds.Left, sy, leftW, RowH), ArcColor.WithOpacity(selectRowBg, selLeftRow.Vis));
        }

        // Paint lane headers in left column
        for (int i = 0; i < _lanes.Count; i++)
        {
            var lane = _lanes[i];
            if (lane.VisibleMemberCount == 0 || !_rowAnims.TryGetValue(lane.Id, out var row) || row.Vis <= 0.01)
                continue;

            float ry = bodyTop + (float)row.Y - scrollY;
            if (ry + RowH < bodyTop || ry > bounds.Bottom) continue;

            var localRect = new Rect(0f, ry - bounds.Top, leftW, RowH);
            _laneHitRects.Add(new HitRectEntry(lane.Id, localRect));
            _laneRectById[lane.Id] = localRect;

            float vis = (float)row.Vis;
            if (row.Hover > 0.01)
            {
                dc.FillRect(new Rect(bounds.Left, ry, leftW, RowH), ArcColor.WithOpacity(tokens.SurfaceMuted, row.Hover * vis));
            }

            float cy = ry + RowH * 0.5f;
            float x = bounds.Left + (narrow ? 8f : 12f);

            // Rotating chevron (0 = right, 1 = down)
            PaintLaneChevron(dc, x + 7f, cy, (float)(row.Chevron * Math.PI * 0.5), ArcColor.WithOpacity(tokens.TextMuted, vis));
            x += 20f;

            // Optional team dot or owner avatar
            if (!narrow && lane.PersonOwner is not null)
            {
                PaintMiniAvatar(dc, engine, lane.PersonOwner, x + 9f, cy, 9f, vis);
                x += 24f;
            }
            else if (lane.Tone is not null)
            {
                Color tc = GetToneColor(lane.Tone);
                dc.FillCircle(new Point(x + 5f, cy), 4f, ArcColor.WithOpacity(tc, vis));
                x += 15f;
            }

            // Right count
            string countStr = lane.VisibleMemberCount.ToString(CultureInfo.InvariantCulture);
            var countLayout = GetCachedText(engine, countStr, 12f, FontWeight.Normal, tabular: true, maxWidth: 32f);
            float rightPad = narrow ? 10f : 14f;
            float countX = bounds.Left + leftW - rightPad - countLayout.Width;

            float nameAvail = MathF.Max(30f, countX - x - 8f);
            var laneNameLayout = GetCachedText(engine, lane.Name, 12.5f, FontWeight.SemiBold, tabular: false, maxWidth: nameAvail, ellipsis: true);

            var fgP = vis >= 0.99f ? paintFg : new Paint(ArcColor.WithOpacity(tokens.Foreground, vis));
            var mutedP = vis >= 0.99f ? paintMuted : new Paint(ArcColor.WithOpacity(tokens.TextMuted, vis));
            laneNameLayout.Paint(dc, new Point(x, cy - laneNameLayout.Height * 0.5f), fgP);
            countLayout.Paint(dc, new Point(countX, cy - countLayout.Height * 0.5f), mutedP);
        }

        // Paint task rows in left column
        for (int i = 0; i < _plans.Count; i++)
        {
            var plan = _plans[i];
            if (!_rowAnims.TryGetValue(plan.Task.Id, out var row) || row.Vis <= 0.01) continue;

            float ry = bodyTop + (float)row.Y - scrollY;
            if (ry + RowH < bodyTop || ry > bounds.Bottom) continue;

            var localRect = new Rect(0f, ry - bounds.Top, leftW, RowH);
            _taskRowHitRects.Add(new HitRectEntry(plan.Task.Id, localRect));

            float vis = (float)row.Vis;
            bool isSelected = string.Equals(_selectedTaskId, plan.Task.Id, StringComparison.Ordinal);
            if (!isSelected && row.Hover > 0.01)
            {
                dc.FillRect(new Rect(bounds.Left, ry, leftW, RowH), ArcColor.WithOpacity(tokens.SurfaceMuted, row.Hover * vis));
            }
            if (_surfaceFocused && string.Equals(_focusedTaskId, plan.Task.Id, StringComparison.Ordinal) && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard)
            {
                dc.StrokeRect(new Rect(bounds.Left + 1.5f, ry + 1.5f, leftW - 3f, RowH - 3f), tokens.FocusRing, s_focusStroke);
            }

            float cy = ry + RowH * 0.5f;
            float x = bounds.Left + (narrow ? 14f : 32f);

            if (!narrow)
            {
                PaintMiniAvatar(dc, engine, plan.Task.Owner, x + 9f, cy, 9f, vis);
                x += 25f;
            }

            float rightCursor = bounds.Left + leftW - (narrow ? 8f : 14f);

            // Due date on right (wide mode)
            if (!narrow)
            {
                int dueDay = plan.StartDay + Math.Max(0, plan.LengthDays - 1);
                string dateStr = FormatShortDate(dueDay);
                var dateLayout = GetCachedText(engine, dateStr, 11.5f, FontWeight.Normal, tabular: true, maxWidth: 52f);
                rightCursor -= dateLayout.Width;
                var dPaint = vis >= 0.99f ? paintMuted : new Paint(ArcColor.WithOpacity(tokens.TextMuted, vis));
                dateLayout.Paint(dc, new Point(rightCursor, cy - dateLayout.Height * 0.5f), dPaint);
                rightCursor -= 6f;
            }

            // Live conflict warning glyph
            bool liveLate = IsTaskLateLive(plan);
            if (liveLate)
            {
                rightCursor -= 13f;
                PaintConflictBadgeIcon(dc, rightCursor + 6.5f, cy, 6f, ArcColor.WithOpacity(tokens.Danger, vis), tokens.Surface);
                rightCursor -= 5f;
            }

            float nameAvail = MathF.Max(28f, rightCursor - x);
            var titleLayout = GetCachedText(engine, plan.Task.Title, 12.5f, isSelected ? FontWeight.Medium : FontWeight.Normal, tabular: false, maxWidth: nameAvail, ellipsis: true);
            Color textColor = isSelected ? tokens.Foreground : tokens.TextSecondary;
            var tPaint = vis >= 0.99f ? (isSelected ? paintFg : paintSecondary) : new Paint(ArcColor.WithOpacity(textColor, vis));
            titleLayout.Paint(dc, new Point(x, cy - titleLayout.Height * 0.5f), tPaint);
        }

        dc.Restore();

        // Subtle separator border between pinned left column and chart
        dc.FillRect(new Rect(chartX0 - 1f, bounds.Top, 1f, h), tokens.BorderSubtle);
        if (scrollX > 2f)
        {
            dc.FillRect(new Rect(chartX0, bodyTop, 4f, bodyH), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.14 : 0.04));
        }

        // ============================================================
        // 3. TOP PINNED TWO-TIER TIME HEADER
        // ============================================================
        PaintTimeHeader(dc, engine, tokens, bounds, leftW, chartX0, chartW, scale, scrollX, narrow, paintFg, paintMuted, paintAccentFg);
    }

    private void PaintTimeHeader(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        Rect bounds,
        float leftW,
        float chartX0,
        float chartW,
        double scale,
        float scrollX,
        bool narrow,
        Paint paintFg,
        Paint paintMuted,
        Paint paintAccentFg)
    {
        // Header backdrop & bottom border
        dc.FillRect(new Rect(bounds.Left, bounds.Top, bounds.Width, HeaderH), tokens.Surface);
        dc.FillRect(new Rect(bounds.Left, bounds.Top + HeaderH - 1f, bounds.Width, 1f), tokens.BorderSubtle);
        dc.FillRect(new Rect(chartX0 - 1f, bounds.Top, 1f, HeaderH), tokens.BorderSubtle);

        // Corner count ("15 tasks")
        string cornerText = _visibleTaskCount == 1
            ? "1 task"
            : _visibleTaskCount.ToString(CultureInfo.InvariantCulture) + " tasks";
        var cornerLayout = GetCachedText(engine, cornerText, 12f, FontWeight.Normal, tabular: true, maxWidth: leftW - 24f);
        cornerLayout.Paint(dc, new Point(bounds.Left + (narrow ? 14f : 20f), bounds.Top + HeaderH - cornerLayout.Height - 9f), paintMuted);

        // Clip right scale header
        dc.Save();
        dc.ClipRect(new Rect(chartX0, bounds.Top, chartW, HeaderH - 1f), antiAlias: false);

        int startDay = Math.Max(0, (int)Math.Floor(scrollX / scale) - 2);
        int endDay = Math.Min(_totalDays - 1, (int)Math.Ceiling((scrollX + chartW) / scale) + 2);
        bool isDay = string.Equals(_activeZoom, "day", StringComparison.Ordinal);
        bool isMonth = string.Equals(_activeZoom, "month", StringComparison.Ordinal);

        // Coarse tier (months in day/week zoom, quarters in month zoom)
        float lastCoarseRight = float.NegativeInfinity;
        for (int d = Math.Max(0, startDay - 32); d <= endDay; d++)
        {
            var dt = _originUtc.AddDays(d);
            bool boundary = isMonth
                ? (d == 0 || (dt.Day == 1 && (dt.Month - 1) % 3 == 0))
                : (d == 0 || dt.Day == 1);
            if (!boundary) continue;

            float x = chartX0 + (float)(d * scale) - scrollX + 8f;
            if (x < chartX0 - 110f || x > bounds.Right + 20f) continue;

            string label = isMonth
                ? "Q" + (((dt.Month - 1) / 3) + 1).ToString(CultureInfo.InvariantCulture) + " " + dt.Year.ToString(CultureInfo.InvariantCulture)
                : (dt.Month == 1 || d == 0
                    ? dt.ToString("MMMM yyyy", CultureInfo.InvariantCulture)
                    : dt.ToString("MMMM", CultureInfo.InvariantCulture));

            var lbl = GetCachedText(engine, label, 12f, FontWeight.Medium, tabular: false, maxWidth: 160f);
            if (x >= lastCoarseRight + 10f)
            {
                lbl.Paint(dc, new Point(x, bounds.Top + 8f), paintFg);
                lastCoarseRight = x + lbl.Width;
            }
        }

        // Fine tier (days / Monday dates / short months)
        float fineY = bounds.Top + 29f;
        for (int d = startDay; d <= endDay; d++)
        {
            var dt = _originUtc.AddDays(d);
            if (isDay)
            {
                bool weekend = dt.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
                var lbl = GetCachedText(engine, dt.Day.ToString(CultureInfo.InvariantCulture), 11.5f, FontWeight.Normal, tabular: true, maxWidth: 32f);
                float cx = chartX0 + (float)((d + 0.5) * scale) - scrollX;
                var p = weekend ? new Paint(ArcColor.WithOpacity(tokens.TextMuted, 0.55)) : paintMuted;
                lbl.Paint(dc, new Point(cx - lbl.Width * 0.5f, fineY), p);
            }
            else if (!isMonth)
            {
                if (dt.DayOfWeek == DayOfWeek.Monday)
                {
                    var lbl = GetCachedText(engine, dt.Day.ToString(CultureInfo.InvariantCulture), 11.5f, FontWeight.Normal, tabular: true, maxWidth: 36f);
                    float x = chartX0 + (float)(d * scale) - scrollX + 6f;
                    lbl.Paint(dc, new Point(x, fineY), paintMuted);
                }
            }
            else
            {
                if (dt.Day == 1)
                {
                    var lbl = GetCachedText(engine, dt.ToString("MMM", CultureInfo.InvariantCulture), 11.5f, FontWeight.Normal, tabular: false, maxWidth: 48f);
                    float x = chartX0 + (float)(d * scale) - scrollX + 6f;
                    lbl.Paint(dc, new Point(x, fineY), paintMuted);
                }
            }
        }

        // "Today" pill badge centered over Today hairline
        float todayX = chartX0 + (float)((_todayDay + 0.5) * scale) - scrollX;
        var todayLayout = GetCachedText(engine, "Today", 11.5f, FontWeight.Medium, tabular: false, maxWidth: 64f);
        float pillW = todayLayout.Width + 14f;
        float pillH = 19f;
        float pillX = todayX - pillW * 0.5f;
        float pillY = bounds.Top + HeaderH - pillH - 6f;
        if (pillX + pillW >= chartX0 && pillX <= bounds.Right)
        {
            dc.FillRoundRect(new RoundRect(new Rect(pillX, pillY, pillW, pillH), pillH * 0.5f), tokens.Accent);
            todayLayout.Paint(dc, new Point(pillX + 7f, pillY + (pillH - todayLayout.Height) * 0.5f), paintAccentFg);
        }

        dc.Restore();
    }

    private void PaintGridColumns(
        DrawingContext dc,
        ArcDesignTokens tokens,
        bool isDark,
        float chartX0,
        float bodyTop,
        float chartW,
        float bodyH,
        double scale,
        float scrollX)
    {
        int startDay = Math.Max(0, (int)Math.Floor(scrollX / scale) - 2);
        int endDay = Math.Min(_totalDays - 1, (int)Math.Ceiling((scrollX + chartW) / scale) + 2);
        bool isDay = string.Equals(_activeZoom, "day", StringComparison.Ordinal);
        bool isMonth = string.Equals(_activeZoom, "month", StringComparison.Ordinal);
        Color weekendFill = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.036 : 0.025);

        for (int d = startDay; d <= endDay; d++)
        {
            var dt = _originUtc.AddDays(d);
            float x = chartX0 + (float)(d * scale) - scrollX;

            // Weekend shading (Sat + Sun band, hidden at Month zoom)
            if (!isMonth && dt.DayOfWeek == DayOfWeek.Saturday)
            {
                dc.FillRect(new Rect(x, bodyTop, (float)(scale * 2.0), bodyH), weekendFill);
            }

            // Grid lines
            bool drawLine = false;
            bool strong = false;
            if (isDay)
            {
                drawLine = true;
                strong = dt.DayOfWeek == DayOfWeek.Monday;
            }
            else if (!isMonth)
            {
                if (dt.DayOfWeek == DayOfWeek.Monday)
                {
                    drawLine = true;
                    strong = dt.Day <= 7;
                }
            }
            else
            {
                if (dt.DayOfWeek == DayOfWeek.Monday || dt.Day == 1)
                {
                    drawLine = true;
                    strong = dt.Day == 1;
                }
            }

            if (drawLine)
            {
                dc.FillRect(new Rect(MathF.Round(x), bodyTop, 1f, bodyH), strong ? tokens.Border : tokens.BorderSubtle);
            }
        }
    }

    private void PaintDependencyArrows(
        DrawingContext dc,
        ArcDesignTokens tokens,
        float chartX0,
        float bodyTop,
        double scale,
        float scrollX,
        float scrollY)
    {
        Color baseArrowColor = ArcColor.WithOpacity(tokens.TextMuted, 0.78);
        bool hasSelection = _selectedTaskId is not null;

        for (int i = 0; i < _edges.Count; i++)
        {
            var edge = _edges[i];
            if (!_rowAnims.TryGetValue(edge.From.Task.Id, out var fromRow) || !_rowAnims.TryGetValue(edge.To.Task.Id, out var toRow))
                continue;

            double vis = Math.Min(fromRow.Vis, toRow.Vis);
            if (vis <= 0.02) continue;

            var fromAnim = GetAnimSnapshot(edge.From.Task.Id, edge.From);
            var toAnim = GetAnimSnapshot(edge.To.Task.Id, edge.To);

            float x1 = edge.From.Task.IsMilestone
                ? chartX0 + (float)((fromAnim.Start + 0.5) * scale) - scrollX + 8f
                : chartX0 + (float)((fromAnim.Start + fromAnim.Len) * scale) - scrollX + 1f;
            float y1 = bodyTop + (float)fromRow.Y - scrollY + RowH * 0.5f;

            float x2 = edge.To.Task.IsMilestone
                ? chartX0 + (float)((toAnim.Start + 0.5) * scale) - scrollX - 9f
                : chartX0 + (float)(toAnim.Start * scale) - scrollX - 2f;
            float y2 = bodyTop + (float)toRow.Y - scrollY + RowH * 0.5f;

            bool isConflict = toAnim.Start < fromAnim.Start + fromAnim.Len - 0.02;
            bool isActive = hasSelection && (string.Equals(_selectedTaskId, edge.From.Task.Id, StringComparison.Ordinal)
                || string.Equals(_selectedTaskId, edge.To.Task.Id, StringComparison.Ordinal));
            double opacity = vis * (hasSelection ? (isActive ? 1.0 : 0.25) : 1.0);
            Color strokeColor = ArcColor.WithOpacity(isConflict ? tokens.Danger : baseArrowColor, opacity);
            Stroke stroke = isActive ? s_arrowStrokeActive : s_arrowStrokeNormal;

            // Exact official 6-point rounded elbow connector + crisp arrowhead
            float nx = x1 + 10f;
            float ix = MathF.Min(nx, x2 - 10f);
            float midY = y1 + (y2 >= y1 ? RowH * 0.5f : -RowH * 0.5f);

            Span<Point> pts =
            [
                new Point(x1, y1),
                new Point(nx, y1),
                new Point(nx, midY),
                new Point(ix, midY),
                new Point(ix, y2),
                new Point(x2, y2),
            ];

            _pathBuilder.Clear();
            _pathBuilder.MoveTo(pts[0]);
            for (int k = 1; k < pts.Length - 1; k++)
            {
                Point prev = pts[k - 1];
                Point cur = pts[k];
                Point next = pts[k + 1];
                float dx1 = cur.X - prev.X;
                float dy1 = cur.Y - prev.Y;
                float dx2 = next.X - cur.X;
                float dy2 = next.Y - cur.Y;
                float d1 = MathF.Sqrt(dx1 * dx1 + dy1 * dy1);
                float d2 = MathF.Sqrt(dx2 * dx2 + dy2 * dy2);
                float r = MathF.Min(6f, MathF.Min(d1 * 0.5f, d2 * 0.5f));
                if (r < 0.5f)
                {
                    _pathBuilder.LineTo(cur);
                    continue;
                }
                var pIn = new Point(cur.X - dx1 / d1 * r, cur.Y - dy1 / d1 * r);
                var pOut = new Point(cur.X + dx2 / d2 * r, cur.Y + dy2 / d2 * r);
                _pathBuilder.LineTo(pIn);
                _pathBuilder.QuadTo(cur, pOut);
            }
            _pathBuilder.LineTo(pts[pts.Length - 1]);

            // Arrowhead chevron at tip (x2, y2)
            _pathBuilder.MoveTo(x2 - 5f, y2 - 3.8f);
            _pathBuilder.LineTo(x2, y2);
            _pathBuilder.LineTo(x2 - 5f, y2 + 3.8f);

            dc.StrokePath(_pathBuilder.ToPath(), strokeColor, stroke);
        }
    }

    private void PaintTaskBarOrMilestone(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        TaskPlan plan,
        Rect bounds,
        float chartX0,
        float bodyTop,
        double scale,
        float scrollX,
        float scrollY,
        bool isDragged,
        Paint paintFg,
        Paint paintMuted)
    {
        if (!_rowAnims.TryGetValue(plan.Task.Id, out var row) || row.Vis <= 0.01) return;

        float vis = (float)row.Vis;
        float barY = bodyTop + (float)row.Y - scrollY + BarTopOffset;
        if (barY + BarH < bodyTop - 4f || barY > bounds.Bottom + 4f) return;

        var anim = GetAnimSnapshot(plan.Task.Id, plan);
        bool isSelected = string.Equals(_selectedTaskId, plan.Task.Id, StringComparison.Ordinal);
        bool isHovered = string.Equals(_hoveredBarId, plan.Task.Id, StringComparison.Ordinal);
        bool isLate = IsTaskLateLive(plan);
        Color toneColor = GetToneColor(plan.ToneName);

        if (plan.Task.IsMilestone)
        {
            float cx = chartX0 + (float)((anim.Start + 0.5) * scale) - scrollX;
            float cy = barY + BarH * 0.5f;

            var localHit = new Rect(cx - 10f - bounds.Left, barY - bounds.Top, 20f, BarH);
            _barHitRects.Add(new BarHitEntry(plan.Task.Id, localHit, true));
            _barRectById[plan.Task.Id] = localHit;

            if (cx + 180f < chartX0 || cx - 20f > bounds.Right) return;

            Color diamondColor = isLate
                ? tokens.Danger
                : plan.Status == GanttTaskStatus.Done
                    ? tokens.TextMuted
                    : toneColor;

            // Halo + diamond
            PaintDiamond(dc, cx, cy, 8.5f, ArcColor.WithOpacity(tokens.Surface, vis));
            if (isSelected)
            {
                PaintDiamondOutline(dc, cx, cy, 10.5f, ArcColor.WithOpacity(isLate ? tokens.Danger : toneColor, vis));
            }
            PaintDiamond(dc, cx, cy, 6.2f, ArcColor.WithOpacity(diamondColor, vis));

            // Milestone label + date to the right
            int displayDay = isDragged && _drag is not null ? _drag.SnappedStart : plan.StartDay;
            var nameLbl = GetCachedText(engine, plan.Task.Title, 12f, FontWeight.Medium, tabular: false, maxWidth: 160f);
            var dateLbl = GetCachedText(engine, FormatShortDate(displayDay), 11.5f, FontWeight.Normal, tabular: true, maxWidth: 64f);
            float labelX = cx + 13f;
            var fgP = vis >= 0.99f ? paintFg : new Paint(ArcColor.WithOpacity(tokens.Foreground, vis));
            var muP = vis >= 0.99f ? paintMuted : new Paint(ArcColor.WithOpacity(tokens.TextMuted, vis));
            nameLbl.Paint(dc, new Point(labelX, cy - nameLbl.Height * 0.5f), fgP);
            dateLbl.Paint(dc, new Point(labelX + nameLbl.Width + 6f, cy - dateLbl.Height * 0.5f), muP);
            return;
        }

        // Standard Task Bar
        float bx = chartX0 + (float)(anim.Start * scale) - scrollX;
        float bw = MathF.Max(8f, (float)(anim.Len * scale));
        var barRect = new Rect(bx, barY, bw, BarH);
        var localBarRect = new Rect(bx - bounds.Left, barY - bounds.Top, bw, BarH);
        _barHitRects.Add(new BarHitEntry(plan.Task.Id, localBarRect, false));
        _barRectById[plan.Task.Id] = localBarRect;

        if (bx + bw < chartX0 - 4f || bx > bounds.Right + 4f) return;

        double tintMix = (isDark ? 0.16 : 0.13) + (isHovered && !isDragged ? 0.06 : 0.0);
        double fillMix = isDark ? 0.34 : 0.30;
        Color trackBg = ArcColor.WithOpacity(ArcColor.LerpOklab(tokens.Surface, toneColor, tintMix), vis);
        Color progressBg = ArcColor.WithOpacity(ArcColor.LerpOklab(tokens.Surface, toneColor, fillMix), vis);
        Color borderColor = isLate
            ? ArcColor.WithOpacity(tokens.Danger, vis)
            : isSelected || isDragged
                ? ArcColor.WithOpacity(toneColor, vis)
                : ArcColor.WithOpacity(toneColor, (isDark ? 0.38 : 0.34) * vis);

        var rr = new RoundRect(barRect, 6f);

        // Subtle shadow when dragging
        if (isDragged)
        {
            dc.FillRoundRect(new RoundRect(new Rect(bx, barY + 2f, bw, BarH), 6f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.25 : 0.10));
        }

        // Clipped rounded track + progress fill + bar label
        dc.Save();
        dc.ClipRoundRect(rr);
        dc.FillRect(barRect, trackBg);

        double progress = Math.Clamp(plan.Task.Progress, 0.0, 1.0);
        if (progress > 0.005)
        {
            dc.FillRect(new Rect(bx, barY, bw * (float)progress, BarH), progressBg);
        }

        // Responsive inside-bar text (matching official @container 92px and 34px rules!)
        int pctInt = (int)Math.Round(progress * 100.0);
        if (bw >= 38f)
        {
            string pctText = pctInt.ToString(CultureInfo.InvariantCulture) + "%";
            var pctLbl = GetCachedText(engine, pctText, 11.5f, FontWeight.Normal, tabular: true, maxWidth: 40f);
            float cy = barY + BarH * 0.5f;
            var pctPaint = new Paint(ArcColor.WithOpacity(tokens.Foreground, 0.62 * vis));

            if (bw >= 92f)
            {
                float maxTitleW = MathF.Max(20f, bw - 16f - pctLbl.Width - 6f);
                var nameLbl = GetCachedText(engine, plan.Task.Title, 11.5f, FontWeight.Medium, tabular: false, maxWidth: maxTitleW, ellipsis: true);
                var fgP = vis >= 0.99f ? paintFg : new Paint(ArcColor.WithOpacity(tokens.Foreground, vis));
                nameLbl.Paint(dc, new Point(bx + 8f, cy - nameLbl.Height * 0.5f), fgP);
                pctLbl.Paint(dc, new Point(bx + bw - 8f - pctLbl.Width, cy - pctLbl.Height * 0.5f), pctPaint);
            }
            else
            {
                pctLbl.Paint(dc, new Point(bx + (bw - pctLbl.Width) * 0.5f, cy - pctLbl.Height * 0.5f), pctPaint);
            }
        }
        dc.Restore();

        // Crisp inset border
        var stroke = (isLate || isSelected) ? s_barSelectedStroke : s_barBorderStroke;
        dc.StrokeRoundRect(new RoundRect(new Rect(bx + 0.5f, barY + 0.5f, bw - 1f, BarH - 1f), 5.5f), borderColor, stroke);

        // Edge resize grip handles when hovered or resizing
        bool showLeftHandle = (isHovered && bw >= 24f) || (isDragged && _drag?.Mode == DragMode.ResizeStart);
        bool showRightHandle = (isHovered && bw >= 24f) || (isDragged && _drag?.Mode == DragMode.ResizeEnd);
        if (showLeftHandle)
        {
            double alpha = (isDragged && _drag?.Mode == DragMode.ResizeStart) || (isHovered && _hoveredEdge == DragMode.ResizeStart) ? 1.0 : 0.65;
            dc.FillRoundRect(new RoundRect(new Rect(bx + 2f, barY + 5f, 3f, BarH - 10f), 1.5f), ArcColor.WithOpacity(toneColor, alpha * vis));
        }
        if (showRightHandle)
        {
            double alpha = (isDragged && _drag?.Mode == DragMode.ResizeEnd) || (isHovered && _hoveredEdge == DragMode.ResizeEnd) ? 1.0 : 0.65;
            dc.FillRoundRect(new RoundRect(new Rect(bx + bw - 5f, barY + 5f, 3f, BarH - 10f), 1.5f), ArcColor.WithOpacity(toneColor, alpha * vis));
        }
    }

    private void PaintDiamond(DrawingContext dc, float cx, float cy, float r, Color fill)
    {
        _pathBuilder.Clear();
        _pathBuilder.MoveTo(cx, cy - r);
        _pathBuilder.LineTo(cx + r, cy);
        _pathBuilder.LineTo(cx, cy + r);
        _pathBuilder.LineTo(cx - r, cy);
        _pathBuilder.Close();
        dc.FillPath(_pathBuilder.ToPath(), fill);
    }

    private void PaintDiamondOutline(DrawingContext dc, float cx, float cy, float r, Color strokeColor)
    {
        _pathBuilder.Clear();
        _pathBuilder.MoveTo(cx, cy - r);
        _pathBuilder.LineTo(cx + r, cy);
        _pathBuilder.LineTo(cx, cy + r);
        _pathBuilder.LineTo(cx - r, cy);
        _pathBuilder.Close();
        dc.StrokePath(_pathBuilder.ToPath(), strokeColor, s_snapStroke);
    }

    private static void PaintLaneChevron(DrawingContext dc, float cx, float cy, float angleRad, Color color)
    {
        float cos = MathF.Cos(angleRad);
        float sin = MathF.Sin(angleRad);
        // Right-pointing chevron rotated by angleRad (0 = right, pi/2 = down)
        const float x0 = -2f, y0 = -3.8f;
        const float x1 = 2f, y1 = 0f;
        const float x2 = -2f, y2 = 3.8f;

        var p0 = new Point(cx + x0 * cos - y0 * sin, cy + x0 * sin + y0 * cos);
        var p1 = new Point(cx + x1 * cos - y1 * sin, cy + x1 * sin + y1 * cos);
        var p2 = new Point(cx + x2 * cos - y2 * sin, cy + x2 * sin + y2 * cos);
        dc.DrawLine(p0, p1, color, s_chevronStroke);
        dc.DrawLine(p1, p2, color, s_chevronStroke);
    }

    private void PaintMiniAvatar(DrawingContext dc, TextEngine engine, string ownerName, float cx, float cy, float radius, float opacity)
    {
        var (bg, fgPaint) = GetAvatarPalette(ownerName);
        dc.FillCircle(new Point(cx, cy), radius, opacity >= 0.99f ? bg : ArcColor.WithOpacity(bg, opacity));
        string initials = BlockParts.InitialsOf(ownerName);
        var lbl = GetCachedText(engine, initials, 9f, FontWeight.SemiBold, tabular: false, maxWidth: 20f);
        lbl.Paint(dc, new Point(cx - lbl.Width * 0.5f, cy - lbl.Height * 0.5f), fgPaint);
    }

    private static void PaintConflictBadgeIcon(DrawingContext dc, float cx, float cy, float radius, Color danger, Color glyph)
    {
        dc.FillCircle(new Point(cx, cy), radius, danger);
        dc.DrawLine(new Point(cx, cy - 2.6f), new Point(cx, cy + 0.6f), glyph, s_warnStroke);
        dc.FillCircle(new Point(cx, cy + 2.7f), 0.9f, glyph);
    }

    // ----------------------------------------------------------------- Pointer, Wheel & Keyboard Input

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocal(e.Position, out Point local)) return;

        // 1. Active drag session (Move / ResizeStart / ResizeEnd / Pan)
        if (_drag is not null && _drag.PointerId == e.PointerId)
        {
            float dx = e.Position.X - _drag.StartClientX;
            if (!_drag.Moved)
            {
                if (MathF.Abs(dx) < DragThresholdPx) return;
                _drag.Moved = true;
                _zoomAnchorDay = null;
                _scrollXSpringActive = false;

                if (_drag.Mode != DragMode.Pan && _drag.TaskId is not null)
                {
                    if (_taskAnims.TryGetValue(_drag.TaskId, out var a))
                    {
                        a.StartVel = 0;
                        a.LenVel = 0;
                    }
                    SelectTask(_drag.TaskId, openPanel: false);
                }
            }

            if (_drag.Mode == DragMode.Pan)
            {
                _userScrolled = true;
                _scrollX = ClampScrollX(_drag.OrigScrollX - dx);
                _surfaceRef.Current?.SetStyleOverride("cursor", "grabbing");
                InvalidateSurfacePaint();
                return;
            }

            if (_drag.TaskId is not null && _planById.TryGetValue(_drag.TaskId, out var plan) && _taskAnims.TryGetValue(_drag.TaskId, out var anim))
            {
                double deltaDays = dx / Math.Max(1.0, _scale);
                static double RubberMinOne(double v) => v >= 1.0 ? v : 1.0 - (1.0 - v) * 0.18;

                if (_drag.Mode == DragMode.Move)
                {
                    double maxStart = Math.Max(0.0, _totalDays - Math.Max(1.0, _drag.OrigLen));
                    anim.Start = Math.Clamp(_drag.OrigStart + deltaDays, 0.0, maxStart);
                    _drag.SnappedStart = Math.Clamp((int)Math.Round(anim.Start), 0, (int)maxStart);
                    _drag.SnappedLen = plan.Task.IsMilestone ? 0 : Math.Max(1, (int)Math.Round(_drag.OrigLen));
                    _surfaceRef.Current?.SetStyleOverride("cursor", "grabbing");
                }
                else if (_drag.Mode == DragMode.ResizeEnd)
                {
                    double rawLen = Math.Min(_drag.OrigLen + deltaDays, _totalDays - _drag.OrigStart);
                    anim.Len = RubberMinOne(rawLen);
                    _drag.SnappedStart = (int)Math.Round(_drag.OrigStart);
                    _drag.SnappedLen = Math.Clamp((int)Math.Round(anim.Len), 1, Math.Max(1, _totalDays - _drag.SnappedStart));
                    _surfaceRef.Current?.SetStyleOverride("cursor", "ew-resize");
                }
                else if (_drag.Mode == DragMode.ResizeStart)
                {
                    double origEnd = _drag.OrigStart + _drag.OrigLen;
                    double rawStart = Math.Max(0.0, _drag.OrigStart + deltaDays);
                    double newLen = RubberMinOne(origEnd - rawStart);
                    anim.Start = origEnd - newLen;
                    anim.Len = newLen;
                    int snappedLen = Math.Clamp((int)Math.Round(newLen), 1, Math.Max(1, (int)Math.Round(origEnd)));
                    _drag.SnappedStart = Math.Clamp((int)Math.Round(origEnd) - snappedLen, 0, _totalDays - 1);
                    _drag.SnappedLen = snappedLen;
                    _surfaceRef.Current?.SetStyleOverride("cursor", "ew-resize");
                }

                // Pure canvas repaint -> 0 VDOM rebuilds!
                InvalidateSurfacePaint();
            }
            return;
        }

        // 2. Hover hit-testing (zero rebuilds)
        string? prevRow = _hoveredRowId;
        string? prevBar = _hoveredBarId;
        DragMode prevEdge = _hoveredEdge;

        _hoveredRowId = null;
        _hoveredBarId = null;
        _hoveredEdge = DragMode.None;
        string cursor = "default";

        if (local.Y >= HeaderH)
        {
            if (local.X < _lastLeftWidth)
            {
                if (HitTestEntry(_laneHitRects, local) is { } laneId)
                {
                    _hoveredRowId = laneId;
                    cursor = "pointer";
                }
                else if (HitTestEntry(_taskRowHitRects, local) is { } rowId)
                {
                    _hoveredRowId = rowId;
                    cursor = "pointer";
                }
            }
            else if (HitTestBar(local, out string barId, out DragMode edgeMode))
            {
                _hoveredBarId = barId;
                _hoveredEdge = edgeMode;
                cursor = edgeMode is DragMode.ResizeStart or DragMode.ResizeEnd ? "ew-resize" : "grab";
            }
        }

        _surfaceRef.Current?.SetStyleOverride("cursor", cursor);

        if (!string.Equals(prevRow, _hoveredRowId, StringComparison.Ordinal)
            || !string.Equals(prevBar, _hoveredBarId, StringComparison.Ordinal)
            || prevEdge != _hoveredEdge)
        {
            if (EffectiveMotionLevel == ArcMotionLevel.Full)
            {
                EnsureLoop();
            }
            else
            {
                SnapRowHoverImmediate();
                InvalidateSurfacePaint();
            }
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        _zoomAnchorDay = null;
        _scrollXSpringActive = false;

        if (!TryToLocal(e.Position, out Point local)) return;
        if (local.Y < HeaderH) return;

        // Left pinned column clicks (lane toggle or task row select)
        if (local.X < _lastLeftWidth)
        {
            if (HitTestEntry(_laneHitRects, local) is { } laneId)
            {
                ToggleLane(laneId);
                return;
            }
            if (HitTestEntry(_taskRowHitRects, local) is { } taskId)
            {
                SelectTask(taskId, openPanel: true);
                if (_planById.TryGetValue(taskId, out var plan))
                {
                    ScrollTaskIntoView(plan);
                }
                return;
            }
            return;
        }

        // Right chart area: hit-test bar/edge or start pan
        if (HitTestBar(local, out string hitTaskId, out DragMode mode))
        {
            if (_planById.TryGetValue(hitTaskId, out var plan))
            {
                var anim = GetAnimSnapshot(hitTaskId, plan);
                _drag = new DragSession
                {
                    PointerId = e.PointerId,
                    TaskId = hitTaskId,
                    Mode = mode,
                    StartClientX = e.Position.X,
                    OrigStart = anim.Start,
                    OrigLen = anim.Len,
                    OrigScrollX = _scrollX,
                    SnappedStart = plan.StartDay,
                    SnappedLen = plan.LengthDays,
                };
                _surfaceRef.Current?.SetPointerCapture(e.PointerId);
            }
            return;
        }

        // Empty chart background -> pan or click-to-deselect
        _drag = new DragSession
        {
            PointerId = e.PointerId,
            TaskId = null,
            Mode = DragMode.Pan,
            StartClientX = e.Position.X,
            OrigScrollX = _scrollX,
        };
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_drag is null || _drag.PointerId != e.PointerId) return;
        var session = _drag;
        _drag = null;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");

        if (session.Mode == DragMode.Pan)
        {
            if (!session.Moved && _selectedTaskId is not null)
            {
                SelectTask(null);
            }
            return;
        }

        if (session.TaskId is null) return;

        if (!session.Moved)
        {
            SelectTask(session.TaskId, openPanel: true);
            return;
        }

        CommitTaskDates(session.TaskId, session.SnappedStart, session.SnappedLen, isResize: session.Mode != DragMode.Move);
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_drag is null || _drag.PointerId != e.PointerId) return;
        string? taskId = _drag.TaskId;
        _drag = null;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");

        if (taskId is not null && _planById.TryGetValue(taskId, out var plan) && _taskAnims.TryGetValue(taskId, out var anim))
        {
            anim.TargetStart = plan.StartDay;
            anim.TargetLen = plan.LengthDays;
            if (EffectiveMotionLevel == ArcMotionLevel.Full) EnsureLoop();
            else
            {
                anim.Start = plan.StartDay;
                anim.Len = plan.LengthDays;
                InvalidateSurfacePaint();
            }
        }
    }

    private void HandleWheel(WheelEvent e)
    {
        _zoomAnchorDay = null;
        _scrollXSpringActive = false;

        float dx = MathF.Abs(e.DeltaX) > 0.01f ? e.DeltaX : ((e.Modifiers & KeyModifiers.Shift) != 0 ? e.DeltaY : 0f);
        float dy = MathF.Abs(e.DeltaX) > 0.01f || (e.Modifiers & KeyModifiers.Shift) != 0 ? 0f : e.DeltaY;

        bool moved = false;
        if (MathF.Abs(dx) > 0.01f)
        {
            double next = ClampScrollX(_scrollX + dx);
            if (Math.Abs(next - _scrollX) > 0.1)
            {
                _userScrolled = true;
                _scrollX = next;
                moved = true;
            }
        }
        if (MathF.Abs(dy) > 0.01f)
        {
            float maxScrollY = MathF.Max(0f, (float)_bodyHeight - MathF.Max(0f, _lastSurfaceH - HeaderH));
            if (maxScrollY > 0.5f)
            {
                double nextY = Math.Clamp(_scrollY + dy, 0.0, maxScrollY);
                if (Math.Abs(nextY - _scrollY) > 0.1)
                {
                    _scrollY = nextY;
                    moved = true;
                }
            }
            else
            {
                // Scroll horizontally on chart when vertical doesn't overflow
                double nextX = ClampScrollX(_scrollX + dy);
                if (Math.Abs(nextX - _scrollX) > 0.1)
                {
                    _scrollX = nextX;
                    moved = true;
                }
            }
        }

        if (moved)
        {
            e.PreventDefault();
            InvalidateSurfacePaint();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        var visibleList = GetVisibleOrderedPlans();
        if (visibleList.Count == 0) return;

        BlockFocusModality.MarkKeyboard();
        string curId = _focusedTaskId ?? _selectedTaskId ?? visibleList[0].Task.Id;
        int curIdx = visibleList.FindIndex(p => string.Equals(p.Task.Id, curId, StringComparison.Ordinal));
        if (curIdx < 0) curIdx = 0;
        var curPlan = visibleList[curIdx];

        if ((e.Key == "ArrowRight" || e.Key == "ArrowLeft") && (e.Modifiers & KeyModifiers.Alt) != 0)
        {
            e.PreventDefault();
            int dir = e.Key == "ArrowRight" ? 1 : -1;
            bool resize = (e.Modifiers & KeyModifiers.Shift) != 0 && !curPlan.Task.IsMilestone;
            if (resize)
            {
                CommitTaskDates(curPlan.Task.Id, curPlan.StartDay, Math.Max(1, curPlan.LengthDays + dir), isResize: true);
            }
            else
            {
                CommitTaskDates(curPlan.Task.Id, curPlan.StartDay + dir, curPlan.LengthDays, isResize: false);
            }
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                _focusedTaskId = visibleList[Math.Min(visibleList.Count - 1, curIdx + 1)].Task.Id;
                InvalidateSurfacePaint();
                break;
            case "ArrowUp":
                e.PreventDefault();
                _focusedTaskId = visibleList[Math.Max(0, curIdx - 1)].Task.Id;
                InvalidateSurfacePaint();
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                SelectTask(curPlan.Task.Id, openPanel: true);
                break;
            case "Escape":
                if (_selectedTaskId is not null)
                {
                    e.PreventDefault();
                    SelectTask(null);
                }
                break;
        }
    }

    private void HandleFocus(FocusEvent _)
    {
        _surfaceFocused = true;
        if (_focusedTaskId is null)
        {
            var visible = GetVisibleOrderedPlans();
            if (visible.Count > 0) _focusedTaskId = visible[0].Task.Id;
        }
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent _)
    {
        _surfaceFocused = false;
        InvalidateSurfacePaint();
    }

    private void ClearHover()
    {
        if (_hoveredRowId is null && _hoveredBarId is null) return;
        _hoveredRowId = null;
        _hoveredBarId = null;
        _hoveredEdge = DragMode.None;
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");
        if (EffectiveMotionLevel == ArcMotionLevel.Full) EnsureLoop();
        else
        {
            SnapRowHoverImmediate();
            InvalidateSurfacePaint();
        }
    }

    private void SnapRowHoverImmediate()
    {
        foreach (var kv in _rowAnims)
        {
            kv.Value.Hover = string.Equals(kv.Key, _hoveredRowId, StringComparison.Ordinal) ? 1.0 : 0.0;
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _paletteInitialized = false;
        InvalidateSurfacePaint();
    }

    private bool TryToLocal(Point clientPos, out Point local)
    {
        if (_surfaceRef.Current is not { } surfEl)
        {
            local = default;
            return false;
        }
        var rect = surfEl.BoundingRect;
        if (!rect.IsFinite) rect = surfEl.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            local = default;
            return false;
        }
        local = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private static string? HitTestEntry(List<HitRectEntry> entries, Point pt)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (entries[i].Rect.Contains(pt)) return entries[i].Id;
        }
        return null;
    }

    private bool HitTestBar(Point local, out string taskId, out DragMode mode)
    {
        for (int i = _barHitRects.Count - 1; i >= 0; i--)
        {
            var entry = _barHitRects[i];
            var r = entry.Rect;
            if (entry.IsMilestone)
            {
                if (r.Contains(local))
                {
                    taskId = entry.Id;
                    mode = DragMode.Move;
                    return true;
                }
                continue;
            }

            if (local.Y < r.Top - 2f || local.Y > r.Bottom + 2f) continue;

            float edgePadIn = MathF.Min(8f, r.Width * 0.28f);
            const float edgePadOut = 5f;

            if (local.X >= r.Left - edgePadOut && local.X <= r.Left + edgePadIn)
            {
                taskId = entry.Id;
                mode = DragMode.ResizeStart;
                return true;
            }
            if (local.X >= r.Right - edgePadIn && local.X <= r.Right + edgePadOut)
            {
                taskId = entry.Id;
                mode = DragMode.ResizeEnd;
                return true;
            }
            if (local.X > r.Left + edgePadIn && local.X < r.Right - edgePadIn)
            {
                taskId = entry.Id;
                mode = DragMode.Move;
                return true;
            }
        }

        taskId = "";
        mode = DragMode.None;
        return false;
    }

    private void ScrollTaskIntoView(TaskPlan plan)
    {
        float chartW = MathF.Max(120f, _lastSurfaceW - _lastLeftWidth);
        double barStartPx = plan.StartDay * _scaleTarget;
        double barEndPx = (plan.StartDay + Math.Max(1, plan.LengthDays)) * _scaleTarget;
        double next = _scrollX;

        if (barStartPx < _scrollX + 20.0)
        {
            next = barStartPx - 28.0;
        }
        else if (barEndPx > _scrollX + chartW - 20.0)
        {
            next = Math.Min(barStartPx - 28.0, barEndPx - chartW + 28.0);
        }

        next = ClampScrollX(next);
        if (Math.Abs(next - _scrollX) > 1.0)
        {
            if (EffectiveMotionLevel == ArcMotionLevel.Full)
            {
                _scrollXTarget = next;
                _scrollXSpringActive = true;
                EnsureLoop();
            }
            else
            {
                _scrollX = next;
                InvalidateSurfacePaint();
            }
        }
    }

    private double ClampScrollX(double value)
    {
        float chartW = MathF.Max(120f, _lastSurfaceW - _lastLeftWidth);
        double maxScroll = Math.Max(0.0, _totalDays * _scale - chartW);
        return Math.Clamp(value, 0.0, maxScroll);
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

    // ----------------------------------------------------------------- Palettes, Text Cache & Formatting

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetCachedText(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis = false)
    {
        int widthBucket = (int)MathF.Round(MathF.Max(20f, maxWidth) * 0.25f) * 4;
        var key = new TextCacheKey(text, (int)(fontSize * 10f), weight, tabular, widthBucket, ellipsis);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_textCache.Count > 1200)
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
        var layout = engine.CreateLayout(text, para, MathF.Max(20f, widthBucket));
        _textCache[key] = layout;
        return layout;
    }

    private void EnsurePalettes(bool isDark)
    {
        if (_paletteInitialized && _paletteDark == isDark) return;
        _paletteInitialized = true;
        _paletteDark = isDark;
        _avatarPalettes.Clear();

        _toneColors["orchid"] = isDark ? Oklch.ToColor(0.72, 0.16, 315) : Oklch.ToColor(0.58, 0.19, 315);
        _toneColors["sky"] = isDark ? Oklch.ToColor(0.72, 0.14, 238) : Oklch.ToColor(0.57, 0.16, 238);
        _toneColors["teal"] = isDark ? Oklch.ToColor(0.71, 0.12, 182) : Oklch.ToColor(0.55, 0.13, 182);
        _toneColors["amber"] = isDark ? Oklch.ToColor(0.76, 0.14, 72) : Oklch.ToColor(0.64, 0.16, 68);
    }

    private Color GetToneColor(string toneName)
    {
        EnsurePalettes(ArcThemeManager.Appearance == ArcAppearance.Dark);
        return _toneColors.TryGetValue(toneName, out var c) ? c : _toneColors["sky"];
    }

    private (Color Bg, Paint Fg) GetAvatarPalette(string name)
    {
        if (_avatarPalettes.TryGetValue(name, out var cached)) return cached;
        double hue = ComputeDeterministicHue(name);
        Color bg = _paletteDark ? Oklch.ToColor(0.30, 0.075, hue) : Oklch.ToColor(0.92, 0.055, hue);
        Color fg = _paletteDark ? Oklch.ToColor(0.88, 0.08, hue) : Oklch.ToColor(0.35, 0.12, hue);
        var pair = (bg, new Paint(fg));
        _avatarPalettes[name] = pair;
        return pair;
    }

    private (double Start, double Len) GetAnimSnapshot(string taskId, TaskPlan fallback)
    {
        if (_taskAnims.TryGetValue(taskId, out var a)) return (a.Start, a.Len);
        return (fallback.StartDay, fallback.LengthDays);
    }

    private bool IsTaskLateLive(TaskPlan plan)
    {
        var cur = GetAnimSnapshot(plan.Task.Id, plan);
        foreach (string depId in EnumerateDependencies(plan.Task))
        {
            if (_planById.TryGetValue(depId, out var dep))
            {
                var dAnim = GetAnimSnapshot(depId, dep);
                if (cur.Start < dAnim.Start + dAnim.Len - 0.02) return true;
            }
        }
        return false;
    }

    private List<TaskPlan> GetVisibleOrderedPlans()
    {
        var list = new List<TaskPlan>(_visibleTaskCount);
        for (int i = 0; i < _lanes.Count; i++)
        {
            var lane = _lanes[i];
            if (lane.IsCollapsed) continue;
            for (int m = 0; m < lane.Members.Count; m++)
            {
                if (_visibleTaskIds.Contains(lane.Members[m].Task.Id))
                {
                    list.Add(lane.Members[m]);
                }
            }
        }
        return list;
    }

    private string FormatShortDate(int dayOffset)
        => _originUtc.AddDays(dayOffset).ToString("MMM d", CultureInfo.InvariantCulture);

    private string FormatDateRange(int startDay, int lengthDays, bool isMilestone)
    {
        if (isMilestone || lengthDays <= 1) return FormatShortDate(startDay);
        return string.Concat(
            FormatShortDate(startDay),
            " to ",
            FormatShortDate(startDay + lengthDays - 1),
            ", ",
            lengthDays.ToString(CultureInfo.InvariantCulture),
            " days");
    }

    private int CountWorkdays(int startDay, int lengthDays)
    {
        int count = 0;
        for (int d = startDay; d < startDay + lengthDays; d++)
        {
            var dow = _originUtc.AddDays(d).DayOfWeek;
            if (dow != DayOfWeek.Saturday && dow != DayOfWeek.Sunday) count++;
        }
        return count;
    }

    private string ResolveTeamTone(GanttTaskItem task)
    {
        var teams = _syncedTeams ?? DefaultTeams;
        if (!string.IsNullOrEmpty(task.TeamId))
        {
            for (int i = 0; i < teams.Count; i++)
            {
                if (string.Equals(teams[i].Id, task.TeamId, StringComparison.Ordinal))
                {
                    return teams[i].Tone;
                }
            }
        }
        return task.Tone switch
        {
            BlockStatusTone.Success => "teal",
            BlockStatusTone.Warning => "amber",
            BlockStatusTone.Danger => "orchid",
            _ => "sky",
        };
    }

    private string TeamNameOf(string? teamId)
    {
        var teams = _syncedTeams ?? DefaultTeams;
        for (int i = 0; i < teams.Count; i++)
        {
            if (string.Equals(teams[i].Id, teamId, StringComparison.Ordinal)) return teams[i].Name;
        }
        return "General";
    }

    private string PhaseNameOf(string phaseId)
    {
        var phases = _syncedPhases ?? DefaultPhases;
        for (int i = 0; i < phases.Count; i++)
        {
            if (string.Equals(phases[i].Id, phaseId, StringComparison.Ordinal)) return phases[i].Name;
        }
        return phaseId;
    }

    private static string LaneIdForTask(GanttTaskItem task, string grouping) => grouping switch
    {
        "team" => "team:" + (string.IsNullOrEmpty(task.TeamId) ? "none" : task.TeamId),
        "owner" => "owner:" + task.Owner,
        _ => task.PhaseId,
    };

    private static IEnumerable<string> EnumerateDependencies(GanttTaskItem task)
    {
        if (task.DependsOn is { Count: > 0 })
        {
            for (int i = 0; i < task.DependsOn.Count; i++)
            {
                if (!string.IsNullOrEmpty(task.DependsOn[i])) yield return task.DependsOn[i];
            }
        }
        else if (!string.IsNullOrEmpty(task.DependsOnId))
        {
            yield return task.DependsOnId;
        }
    }

    private static GanttTaskStatus ComputeStatus(GanttTaskItem task, int startDay, int lengthDays, bool isLate, int todayDay)
    {
        if (task.IsMilestone)
        {
            return startDay < todayDay ? GanttTaskStatus.Done : isLate ? GanttTaskStatus.Conflict : GanttTaskStatus.Upcoming;
        }
        if (task.Progress >= 1.0) return GanttTaskStatus.Done;
        if (isLate) return GanttTaskStatus.Conflict;
        if (startDay > todayDay) return task.Progress > 0 ? GanttTaskStatus.OnTrack : GanttTaskStatus.Upcoming;
        double expected = Math.Clamp((todayDay - startDay + 1.0) / Math.Max(1, lengthDays), 0.0, 1.0);
        return todayDay - startDay >= 2 && task.Progress < expected - 0.15 ? GanttTaskStatus.Behind : GanttTaskStatus.OnTrack;
    }

    private static string StatusLabel(GanttTaskStatus status, bool isMilestone) => status switch
    {
        GanttTaskStatus.Done => isMilestone ? "Reached" : "Done",
        GanttTaskStatus.OnTrack => "On track",
        GanttTaskStatus.Behind => "Behind",
        GanttTaskStatus.Conflict => "Conflict",
        _ => isMilestone ? "Milestone" : "Not started",
    };

    private static BadgeVariant StatusBadgeVariant(GanttTaskStatus status) => status switch
    {
        GanttTaskStatus.OnTrack => BadgeVariant.Success,
        GanttTaskStatus.Behind => BadgeVariant.Warning,
        GanttTaskStatus.Conflict => BadgeVariant.Danger,
        _ => BadgeVariant.Default,
    };

    private static string NormalizeView(string? view) => (view ?? "").Trim().ToLowerInvariant() switch
    {
        "list" => "list",
        "activity" or "updates" => "activity",
        _ => "timeline",
    };

    private static string NormalizeZoom(string? zoom) => (zoom ?? "").Trim().ToLowerInvariant() switch
    {
        "day" => "day",
        "month" => "month",
        _ => "week",
    };

    private static string NormalizeGrouping(string? grouping) => (grouping ?? "").Trim().ToLowerInvariant() switch
    {
        "team" => "team",
        "owner" => "owner",
        _ => "phase",
    };

    private static double ScaleForZoom(string zoom) => zoom switch
    {
        "day" => ScaleDay,
        "month" => ScaleMonth,
        _ => ScaleWeek,
    };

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

    private static GanttTaskItem? FindFirstChangedTask(List<GanttTaskItem> current, List<GanttTaskItem> prev)
    {
        for (int i = 0; i < prev.Count; i++)
        {
            var pt = prev[i];
            var ct = current.FirstOrDefault(t => string.Equals(t.Id, pt.Id, StringComparison.Ordinal));
            if (ct is null || ct != pt) return pt;
        }
        for (int i = 0; i < current.Count; i++)
        {
            if (!prev.Any(t => string.Equals(t.Id, current[i].Id, StringComparison.Ordinal)))
            {
                return current[i];
            }
        }
        return null;
    }

    private static bool TasksEqual(List<GanttTaskItem> a, List<GanttTaskItem> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    // ----------------------------------------------------------------- Official Default Dataset

    private static GanttTaskItem[] CreateDefaultTasks() =>
    [
        // Discovery (collapsed by default)
        new("interviews", "discovery", "Customer interviews", "Jasmine Brooks", 7, 12, BlockStatusTone.Accent, Progress: 1.0, TeamId: "design"),
        new("audit", "discovery", "Analytics audit", "Chloe Nguyen", 10, 9, BlockStatusTone.Warning, Progress: 1.0, TeamId: "growth"),
        new("readout", "discovery", "Research readout", "Jasmine Brooks", 21, 0, BlockStatusTone.Accent, IsMilestone: true, TeamId: "design", DependsOn: ["interviews", "audit"]),

        // Design
        new("navigation", "design", "Navigation model", "Emma Collins", 22, 16, BlockStatusTone.Accent, Progress: 1.0, TeamId: "design", DependsOn: ["readout"],
            Links: [new("figma", "Atlas navigation", "Edited Oct 28 · 34 frames")]),
        new("visual", "design", "Visual refresh", "Jasmine Brooks", 28, 26, BlockStatusTone.Accent, Progress: 0.85, TeamId: "design",
            Links: [new("figma", "Atlas visual system", "Edited 2h ago · 112 frames")]),
        new("prototype", "design", "Prototype testing", "Emma Collins", 42, 12, BlockStatusTone.Accent, Progress: 0.60, TeamId: "design", DependsOn: ["navigation"],
            Links: [new("figma", "Checkout prototype", "8 of 12 sessions run")]),
        new("handoff", "design", "Design handoff", "Emma Collins", 56, 0, BlockStatusTone.Accent, IsMilestone: true, TeamId: "design", DependsOn: ["visual", "prototype"]),

        // Build
        new("contracts", "build", "API contracts", "Daniel Kim", 28, 19, BlockStatusTone.Success, Progress: 1.0, TeamId: "platform",
            Links: [new("github", "#2141 Atlas v4 OpenAPI schema", "Merged Nov 6 · 38 files")]),
        new("sync", "build", "Offline sync", "Olivia Bennett", 49, 19, BlockStatusTone.Success, Progress: 0.20, TeamId: "platform", DependsOn: ["contracts"],
            Links: [new("github", "#2184 Sync queue with retries", "Open · 14 files changed")]),
        new("payments", "build", "Payments with Stripe", "Daniel Kim", 49, 19, BlockStatusTone.Success, Progress: 0.35, TeamId: "platform", DependsOn: ["contracts"],
            Links: [new("stripe", "Payment Element test mode", "Webhook endpoint live"), new("github", "#2190 Apple Pay and Link", "Draft · 6 files changed")]),
        new("onboarding", "build", "Onboarding flow", "Marcus Johnson", 52, 13, BlockStatusTone.Accent, Progress: 0.05, TeamId: "mobile", DependsOn: ["handoff"]),
        new("ios", "build", "iOS app", "Mateo Alvarez", 49, 26, BlockStatusTone.Accent, Progress: 0.25, TeamId: "mobile", DependsOn: ["contracts"],
            Links: [new("apple", "TestFlight build 4.0 (212)", "48 testers")]),
        new("android", "build", "Android app", "Marcus Johnson", 57, 22, BlockStatusTone.Accent, Progress: 0.0, TeamId: "mobile", DependsOn: ["contracts", "handoff"],
            Links: [new("google", "Play Console internal track", "Build 4.0.0-rc1")]),

        // Launch
        new("freeze", "launch", "Beta freeze", "Nathan Cole", 79, 0, BlockStatusTone.Accent, IsMilestone: true, TeamId: "mobile", DependsOn: ["ios", "android", "payments", "sync"]),
        new("press", "launch", "Press kit", "Hannah Walsh", 56, 12, BlockStatusTone.Warning, Progress: 0.0, TeamId: "growth"),
        new("review", "launch", "App store review", "Sofia Ramirez", 80, 7, BlockStatusTone.Accent, Progress: 0.0, TeamId: "mobile", DependsOn: ["freeze"],
            Links: [new("apple", "App Store Connect listing", "Screenshots due Dec 9")]),
        new("campaign", "launch", "Launch campaign", "Ava Mitchell", 70, 18, BlockStatusTone.Warning, Progress: 0.0, TeamId: "growth", DependsOn: ["press"]),
        new("public", "launch", "Public launch", "Ava Mitchell", 88, 0, BlockStatusTone.Warning, IsMilestone: true, TeamId: "growth", DependsOn: ["review", "campaign"]),
    ];

    private static GanttActivityUpdate[] CreateDefaultUpdates() =>
    [
        new("u1", "Jasmine Brooks", "set Visual refresh to 85% done", "visual", "2h ago"),
        new("u2", "Marcus Johnson", "started Onboarding flow before Design handoff", "onboarding", "3h ago"),
        new("u3", "Olivia Bennett", "opened #2184 Sync queue with retries", "sync", "Yesterday"),
        new("u4", "Mateo Alvarez", "shipped TestFlight build 4.0 (212) to 48 testers", "ios", "Yesterday"),
        new("u5", "Daniel Kim", "merged #2141 and closed API contracts", "contracts", "Nov 6"),
        new("u6", "Nathan Cole", "moved Beta freeze to Dec 9", "freeze", "Nov 5"),
        new("u7", "Ava Mitchell", "added Press kit to Launch", "press", "Nov 4"),
        new("u8", "Emma Collins", "finished Navigation model", "navigation", "Oct 28"),
    ];

    // ----------------------------------------------------------------- Internal Models

    private enum DragMode : byte { None, Move, ResizeStart, ResizeEnd, Pan }

    private sealed class TaskPlan
    {
        public TaskPlan(GanttTaskItem task, int startDay, int lengthDays, string toneName)
        {
            Task = task;
            StartDay = startDay;
            LengthDays = lengthDays;
            ToneName = toneName;
        }

        public GanttTaskItem Task { get; }
        public int StartDay { get; }
        public int LengthDays { get; }
        public string ToneName { get; }
        public bool IsLate { get; set; }
        public GanttTaskStatus Status { get; set; }
    }

    private sealed class LaneModel
    {
        public LaneModel(string id, string name, string? tone, string? personOwner, List<TaskPlan> members)
        {
            Id = id;
            Name = name;
            Tone = tone;
            PersonOwner = personOwner;
            Members = members;
        }

        public string Id { get; }
        public string Name { get; }
        public string? Tone { get; }
        public string? PersonOwner { get; }
        public List<TaskPlan> Members { get; }
        public int VisibleMemberCount { get; set; }
        public bool IsCollapsed { get; set; }
    }

    private readonly record struct DependencyEdge(TaskPlan From, TaskPlan To);
    private readonly record struct HitRectEntry(string Id, Rect Rect);
    private readonly record struct BarHitEntry(string Id, Rect Rect, bool IsMilestone);

    private readonly record struct TextCacheKey(
        string Text,
        int FontSizeTenths,
        FontWeight Weight,
        bool Tabular,
        int WidthBucket,
        bool Ellipsis);

    private sealed class RowAnim
    {
        public double Y, YVel, TargetY;
        public double Vis, TargetVis;
        public double Chevron, TargetChevron;
        public double Hover;
    }

    private sealed class TaskAnim
    {
        public double Start, StartVel, TargetStart;
        public double Len, LenVel, TargetLen;
    }

    private sealed class DragSession
    {
        public long PointerId;
        public string? TaskId;
        public DragMode Mode;
        public float StartClientX;
        public double OrigStart;
        public double OrigLen;
        public double OrigScrollX;
        public int SnappedStart;
        public int SnappedLen;
        public bool Moved;
    }

    // ----------------------------------------------------------------- Isolated Leaf Components (Zero Main-Canvas Rebuilds!)

    /// <summary>Top header + toolbar leaf. Updates independently of the retained Gantt <see cref="DrawingSurface"/>.</summary>
    private sealed partial class GanttHeaderLeaf : Component
    {
        public GanttTimeline Owner { get; set; } = null!;
        public State<string> ViewState { get; set; } = null!;
        public State<string> GroupState { get; set; } = null!;
        public State<string> ZoomState { get; set; } = null!;
        public State<string> SearchState { get; set; } = null!;
        public State<int> HeaderVersionState { get; set; } = null!;
        public State<int> UndoCountState { get; set; } = null!;
        public State<bool> PanelOpenState { get; set; } = null!;

        protected override Node Build()
        {
            _ = HeaderVersionState.Value;
            string view = ViewState.Value;
            string group = GroupState.Value;
            string zoom = ZoomState.Value;
            string search = SearchState.Value;
            int undoCount = UndoCountState.Value;
            bool panelOpen = PanelOpenState.Value;

            int pctDone = (int)Math.Round(Owner._overallCompletion * 100.0);
            string metaText = string.Equals(view, "activity", StringComparison.Ordinal)
                ? Owner._updates.Count.ToString(CultureInfo.InvariantCulture) + " updates"
                : string.Concat(
                    Owner._plans.Count.ToString(CultureInfo.InvariantCulture),
                    " tasks · ",
                    pctDone.ToString(CultureInfo.InvariantCulture),
                    "% done");

            // Conflict pill button (jumps to first conflict when clicked)
            int conflicts = Owner._conflictCount;
            Node conflictPill;
            if (conflicts > 0)
            {
                var firstConflict = Owner._plans.FirstOrDefault(p => p.IsLate);
                var btn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-pill border border-danger/30 bg-danger-subtle px-2.5 text-xs font-medium text-danger cursor-pointer hover:opacity-90 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ =>
                    {
                        if (firstConflict is not null) Owner.RevealTask(firstConflict.Task.Id, openPanel: true);
                    },
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.CircleAlert, "size-3.5"),
                        new UIText(conflicts.ToString(CultureInfo.InvariantCulture) + (conflicts == 1 ? " conflict" : " conflicts")),
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-gantt-conflict-badge";
                conflictPill = btn;
            }
            else
            {
                conflictPill = new Badge
                {
                    Variant = BadgeVariant.Success,
                    ShowDot = true,
                    Children = [new UIText("No conflicts")],
                };
            }

            // Row 1: Breadcrumb + Title + View switcher + Primary Actions
            var headerTop = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-3 border-b border-border-subtle bg-surface px-4 py-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-8 shrink-0 items-center justify-center rounded-control border border-border bg-surface-muted text-foreground",
                                Children = [BlockParts.Glyph(ArcIcons.CalendarRange, "size-4")],
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-1.5 text-sm font-semibold tracking-tight text-foreground truncate",
                                        Children =
                                        [
                                            new Span { Class = "text-muted font-normal", Children = [new UIText(Owner.Workspace + " /")] },
                                            new Span { Children = [new UIText(Owner.Title)] },
                                        ],
                                    },
                                    new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(metaText)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Options = s_viewOptions,
                                Value = view,
                                Size = ControlSize.Small,
                                OnValueChange = Owner.SetView,
                                Rest = new AttributeDictionary { ["aria-label"] = "View" },
                            },
                            conflictPill,
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                Disabled = undoCount == 0,
                                OnClick = _ => Owner.Undo(),
                                Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5"), new UIText("Undo")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => Owner.AddNewTask(),
                                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("New task")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => Owner.ToggleDetailsPanel(),
                                Rest = new AttributeDictionary { ["aria-label"] = panelOpen ? "Hide details panel" : "Show details panel" },
                                Children = [BlockParts.Glyph(panelOpen ? ArcIcons.PanelRightClose : ArcIcons.PanelRight, "size-3.5")],
                            },
                        ],
                    },
                ],
            };

            if (string.Equals(view, "activity", StringComparison.Ordinal))
            {
                return new Div { Class = "flex flex-col", Children = [headerTop] };
            }

            // Row 2: Filter + Group By + Zoom + Today
            var toolbarRight = new NodeList();
            if (string.Equals(view, "timeline", StringComparison.Ordinal))
            {
                toolbarRight.Add(new SegmentedControl
                {
                    Options = s_zoomOptions,
                    Value = zoom,
                    Size = ControlSize.Small,
                    OnValueChange = Owner.SetZoom,
                    Rest = new AttributeDictionary { ["aria-label"] = "Zoom" },
                });
                toolbarRight.Add(new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => Owner.ScrollToToday(),
                    Children = [BlockParts.Glyph(ArcIcons.CalendarDays, "size-3.5"), new UIText("Today")],
                });
            }

            var toolbar = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle bg-surface-muted/35 px-4 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap min-w-0",
                        Children =
                        [
                            new SearchField
                            {
                                Value = search,
                                ValueChanged = Owner.SetSearchQuery,
                                Placeholder = "Filter tasks",
                                Size = ControlSize.Small,
                                ShortcutHint = "/",
                                Class = "w-48",
                            },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new Span { Class = "text-xs text-muted", Children = [new UIText("Group")] },
                                    new SegmentedControl
                                    {
                                        Options = s_groupOptions,
                                        Value = group,
                                        Size = ControlSize.Small,
                                        OnValueChange = Owner.SetGrouping,
                                        Rest = new AttributeDictionary { ["aria-label"] = "Group rows" },
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap",
                        Children = toolbarRight,
                    },
                ],
            };

            return new Div { Class = "flex flex-col", Children = [headerTop, toolbar] };
        }
    }

    /// <summary>Bottom timeline status + Undo/Reset bar leaf.</summary>
    private sealed partial class GanttFooterLeaf : Component
    {
        public GanttTimeline Owner { get; set; } = null!;
        public State<string> ViewState { get; set; } = null!;
        public State<(string Text, bool IsDanger)> StatusState { get; set; } = null!;
        public State<int> UndoCountState { get; set; } = null!;
        public State<bool> CanResetState { get; set; } = null!;

        protected override Node Build()
        {
            if (!string.Equals(ViewState.Value, "timeline", StringComparison.Ordinal))
            {
                return new Div { Style = "display: none;" };
            }

            var (text, isDanger) = StatusState.Value;
            int undoCount = UndoCountState.Value;
            bool canReset = CanResetState.Value;

            var statusChildren = new NodeList();
            if (isDanger)
            {
                statusChildren.Add(BlockParts.Glyph(ArcIcons.CircleAlert, "size-3.5 text-danger shrink-0"));
            }
            statusChildren.Add(new Span
            {
                Class = isDanger ? "text-xs font-medium text-danger truncate" : "text-xs text-secondary truncate",
                Children = [new UIText(text)],
            });

            return new Div
            {
                Class = "flex h-11 shrink-0 items-center justify-between gap-3 border-t border-border-subtle bg-surface px-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0 flex-1",
                        Children = statusChildren,
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 shrink-0",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = undoCount == 0,
                                OnClick = _ => Owner.Undo(),
                                Children =
                                [
                                    BlockParts.Glyph(ArcIcons.Undo2, "size-3.5"),
                                    new UIText(undoCount > 0 ? "Undo (" + undoCount.ToString(CultureInfo.InvariantCulture) + ")" : "Undo"),
                                ],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = !canReset,
                                OnClick = _ => Owner.ResetPlan(),
                                Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Reset")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    /// <summary>Isolated List (sortable table) and Activity feed view leaf.</summary>
    private sealed partial class GanttSecondaryViewLeaf : Component
    {
        public GanttTimeline Owner { get; set; } = null!;
        public State<string> ViewState { get; set; } = null!;
        public State<int> VersionState { get; set; } = null!;

        protected override Node Build()
        {
            _ = VersionState.Value;
            string view = ViewState.Value;
            if (string.Equals(view, "timeline", StringComparison.Ordinal))
            {
                return new Div { Style = "display: none;" };
            }

            if (string.Equals(view, "list", StringComparison.Ordinal))
            {
                return BuildListView();
            }

            return BuildActivityView();
        }

        private Node BuildListView()
        {
            string sortKey = Owner._listSortKey;
            int sortDir = Owner._listSortDir;

            var headerRow = new Div
            {
                Class = "grid grid-cols-[minmax(180px,2.2fr)_80px_80px_110px_120px_96px] items-center gap-2 border-b border-border-subtle bg-surface-muted/40 px-4 py-2 text-xs text-muted",
                Children =
                [
                    BuildSortHeader("name", "Task", sortKey, sortDir),
                    BuildSortHeader("start", "Start", sortKey, sortDir),
                    BuildSortHeader("due", "Due", sortKey, sortDir),
                    BuildSortHeader("progress", "Progress", sortKey, sortDir),
                    new Span { Children = [new UIText("Owner")] },
                    new Span { Children = [new UIText("Status")] },
                ],
            };

            var rows = new NodeList { headerRow };
            int shownCount = 0;

            for (int i = 0; i < Owner._lanes.Count; i++)
            {
                var lane = Owner._lanes[i];
                var members = lane.Members.Where(m => Owner._visibleTaskIds.Contains(m.Task.Id)).ToList();
                if (members.Count == 0) continue;

                members.Sort((a, b) =>
                {
                    int cmp = sortKey switch
                    {
                        "name" => string.Compare(a.Task.Title, b.Task.Title, StringComparison.OrdinalIgnoreCase),
                        "due" => (a.StartDay + Math.Max(1, a.LengthDays)).CompareTo(b.StartDay + Math.Max(1, b.LengthDays)),
                        "progress" => (a.Task.IsMilestone ? -1.0 : a.Task.Progress).CompareTo(b.Task.IsMilestone ? -1.0 : b.Task.Progress),
                        _ => a.StartDay.CompareTo(b.StartDay),
                    };
                    return cmp != 0 ? cmp * sortDir : a.StartDay.CompareTo(b.StartDay);
                });

                rows.Add(new Div
                {
                    Class = "flex items-center gap-2 border-b border-border-subtle bg-surface-muted/30 px-4 py-2 text-xs font-semibold text-foreground",
                    Children =
                    [
                        new Span { Children = [new UIText(lane.Name)] },
                        new Span { Class = "text-muted font-normal tabular-nums", Children = [new UIText(members.Count.ToString(CultureInfo.InvariantCulture))] },
                    ],
                });

                for (int m = 0; m < members.Count; m++)
                {
                    shownCount++;
                    var plan = members[m];
                    string capturedId = plan.Task.Id;
                    bool selected = string.Equals(Owner._selectedTaskId, capturedId, StringComparison.Ordinal);
                    int pct = (int)Math.Round(plan.Task.Progress * 100.0);
                    string dueStr = plan.Task.IsMilestone ? "Milestone" : Owner.FormatShortDate(plan.StartDay + Math.Max(0, plan.LengthDays - 1));

                    var rowBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "grid w-full grid-cols-[minmax(180px,2.2fr)_80px_80px_110px_120px_96px] items-center gap-2 border-b border-border-subtle px-4 py-2.5 text-left text-xs cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            selected ? "bg-accent-subtle/35 text-foreground" : "bg-surface text-secondary hover:bg-surface-muted/40"),
                        OnClick = _ => Owner.SelectTask(capturedId, openPanel: true),
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground truncate", Children = [new UIText(plan.Task.Title)] },
                            new Span { Class = "tabular-nums text-muted", Children = [new UIText(Owner.FormatShortDate(plan.StartDay))] },
                            new Span { Class = "tabular-nums text-muted", Children = [new UIText(dueStr)] },
                            plan.Task.IsMilestone
                                ? new Span { Class = "text-muted", Children = [new UIText("—")] }
                                : new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        BlockParts.ProgressBar(plan.Task.Progress, "bg-accent", "h-1.5"),
                                        new Span { Class = "w-8 text-right tabular-nums text-muted shrink-0", Children = [new UIText(pct.ToString(CultureInfo.InvariantCulture) + "%")] },
                                    ],
                                },
                            new Span { Class = "truncate text-secondary", Children = [new UIText(plan.Task.Owner)] },
                            new Badge
                            {
                                Variant = StatusBadgeVariant(plan.Status),
                                ShowDot = true,
                                Children = [new UIText(StatusLabel(plan.Status, plan.Task.IsMilestone))],
                            },
                        ],
                    };
                    rowBtn.Attributes["type"] = "button";
                    rows.Add(rowBtn);
                }
            }

            if (shownCount == 0)
            {
                rows.Add(new Div
                {
                    Class = "py-12 text-center text-sm text-muted",
                    Children = [new UIText("No tasks match these filters")],
                });
            }

            var container = new Div
            {
                Class = "flex-1 min-h-[420px] overflow-auto bg-surface",
                Children = rows,
            };
            container.Attributes["data-slot"] = "arc-gantt-list-view";
            return container;
        }

        private UIButton BuildSortHeader(string key, string label, string activeKey, int dir)
        {
            bool active = string.Equals(key, activeKey, StringComparison.Ordinal);
            var children = new NodeList { new UIText(label) };
            if (active)
            {
                children.Add(BlockParts.Glyph(dir > 0 ? ArcIcons.ArrowUp : ArcIcons.ArrowDown, "size-3"));
            }
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-1 text-left text-xs font-medium cursor-pointer bg-transparent border-0 p-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "text-foreground" : "text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    if (string.Equals(Owner._listSortKey, key, StringComparison.Ordinal))
                    {
                        Owner._listSortDir = -Owner._listSortDir;
                    }
                    else
                    {
                        Owner._listSortKey = key;
                        Owner._listSortDir = 1;
                    }
                    Owner._secondaryViewVersionState.Value = Owner._secondaryViewVersionState.Peek() + 1;
                },
                Children = children,
            };
            btn.Attributes["type"] = "button";
            return btn;
        }

        private Node BuildActivityView()
        {
            var items = new NodeList();
            for (int i = 0; i < Owner._updates.Count; i++)
            {
                var u = Owner._updates[i];
                string? taskId = u.TaskId;
                TaskPlan? plan = taskId is not null && Owner._planById.TryGetValue(taskId, out var p) ? p : null;

                var rowBody = new NodeList
                {
                    new Div
                    {
                        Class = "flex size-7 shrink-0 items-center justify-center rounded-pill bg-surface-muted text-[11px] font-semibold text-foreground",
                        Children = [new UIText(BlockParts.InitialsOf(u.Person))],
                    },
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "text-xs text-secondary leading-relaxed",
                                Children =
                                [
                                    new Span { Class = "font-semibold text-foreground", Children = [new UIText(u.Person + " ")] },
                                    new UIText(u.Text),
                                ],
                            },
                            plan is not null
                                ? new Span { Class = "text-[11px] text-muted", Children = [new UIText(plan.Task.Title)] }
                                : new Span(),
                        ],
                    },
                    new Span { Class = "text-[11px] text-muted shrink-0 tabular-nums", Children = [new UIText(u.At)] },
                };

                if (plan is not null)
                {
                    string capturedId = plan.Task.Id;
                    var btn = new UIButton
                    {
                        Class = "flex w-full items-start gap-3 border-b border-border-subtle px-4 py-3 text-left cursor-pointer hover:bg-surface-muted/40 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnClick = _ => Owner.RevealTask(capturedId, openPanel: true),
                        Children = rowBody,
                    };
                    btn.Attributes["type"] = "button";
                    items.Add(btn);
                }
                else
                {
                    items.Add(new Div
                    {
                        Class = "flex w-full items-start gap-3 border-b border-border-subtle px-4 py-3",
                        Children = rowBody,
                    });
                }
            }

            var container = new Div
            {
                Class = "flex-1 min-h-[420px] overflow-auto bg-surface",
                Children = [new Div { Class = "max-w-[760px]", Children = items }],
            };
            container.Attributes["data-slot"] = "arc-gantt-activity-view";
            return container;
        }
    }

    /// <summary>Isolated right-hand Task Details / Project Health panel leaf.</summary>
    private sealed partial class GanttSidePanelLeaf : Component
    {
        public GanttTimeline Owner { get; set; } = null!;
        public State<int> PanelVersionState { get; set; } = null!;
        public State<bool> PanelOpenState { get; set; } = null!;
        public State<bool> WideShellState { get; set; } = null!;

        protected override Node Build()
        {
            _ = PanelVersionState.Value;
            bool open = PanelOpenState.Value;
            bool wide = WideShellState.Value;

            if (!open)
            {
                return new Div { Style = "display: none;" };
            }

            string? selId = Owner._selectedTaskId;
            Node content = selId is not null && Owner._planById.TryGetValue(selId, out var plan)
                ? BuildTaskDetails(plan)
                : BuildProjectHealthSummary();

            var panel = new Div
            {
                Class = wide
                    ? "flex w-[312px] shrink-0 flex-col border-l border-border-subtle bg-surface overflow-y-auto"
                    : "absolute inset-y-0 right-0 z-20 flex w-[300px] max-w-full flex-col border-l border-border bg-surface shadow-floating overflow-y-auto",
                Children = [content],
            };
            panel.Attributes["data-slot"] = "arc-gantt-side-panel";
            return panel;
        }

        private Node BuildTaskDetails(TaskPlan plan)
        {
            var task = plan.Task;
            string id = task.Id;
            var ordered = Owner.GetVisibleOrderedPlans();
            int idx = ordered.FindIndex(p => string.Equals(p.Task.Id, id, StringComparison.Ordinal));
            int pct = (int)Math.Round(task.Progress * 100.0);
            int dueDay = plan.StartDay + Math.Max(1, plan.LengthDays) - 1;

            var dependsOn = new List<TaskPlan>();
            foreach (string depId in EnumerateDependencies(task))
            {
                if (Owner._planById.TryGetValue(depId, out var dp)) dependsOn.Add(dp);
            }

            var blocks = new List<TaskPlan>();
            for (int i = 0; i < Owner._plans.Count; i++)
            {
                var other = Owner._plans[i];
                if (EnumerateDependencies(other.Task).Contains(id, StringComparer.Ordinal))
                {
                    blocks.Add(other);
                }
            }

            var taskUpdates = Owner._updates.Where(u => string.Equals(u.TaskId, id, StringComparison.Ordinal)).Take(4).ToList();

            // Top bar: Overview + prev/next stepper + Close
            var topBar = new Div
            {
                Class = "flex items-center justify-between gap-2 pb-3",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => Owner.SelectTask(null),
                        Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3.5"), new UIText("Overview")],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1",
                        Children =
                        [
                            idx >= 0
                                ? new Span
                                {
                                    Class = "text-[11px] text-muted tabular-nums mr-1",
                                    Children = [new UIText((idx + 1).ToString(CultureInfo.InvariantCulture) + " of " + ordered.Count.ToString(CultureInfo.InvariantCulture))],
                                }
                                : new Span(),
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = idx <= 0,
                                OnClick = _ => { if (idx > 0) Owner.RevealTask(ordered[idx - 1].Task.Id, openPanel: true); },
                                Rest = new AttributeDictionary { ["aria-label"] = "Previous task" },
                                Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3.5")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = idx < 0 || idx >= ordered.Count - 1,
                                OnClick = _ => { if (idx >= 0 && idx < ordered.Count - 1) Owner.RevealTask(ordered[idx + 1].Task.Id, openPanel: true); },
                                Rest = new AttributeDictionary { ["aria-label"] = "Next task" },
                                Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => Owner.ToggleDetailsPanel(),
                                Rest = new AttributeDictionary { ["aria-label"] = "Close panel" },
                                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                            },
                        ],
                    },
                ],
            };

            // Fields grid
            var fields = new NodeList
            {
                BuildDetailFieldRow("Owner", new UIText(task.Owner)),
                BuildDetailFieldRow("Team", new UIText(Owner.TeamNameOf(task.TeamId))),
                BuildDetailFieldRow("Phase", new UIText(Owner.PhaseNameOf(task.PhaseId))),
                BuildDetailFieldRow(
                    task.IsMilestone ? "Date" : "Start",
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground tabular-nums", Children = [new UIText(Owner.FormatShortDate(plan.StartDay))] },
                            BuildStepper(
                                canDec: plan.StartDay > 0,
                                canInc: task.IsMilestone ? plan.StartDay < Owner._totalDays - 1 : plan.LengthDays > 1,
                                onDec: () => Owner.CommitTaskDates(id, plan.StartDay - 1, task.IsMilestone ? 0 : plan.LengthDays + 1, isResize: !task.IsMilestone),
                                onInc: () => Owner.CommitTaskDates(id, plan.StartDay + 1, task.IsMilestone ? 0 : plan.LengthDays - 1, isResize: !task.IsMilestone),
                                decLabel: "Earlier start",
                                incLabel: "Later start"),
                        ],
                    }),
            };

            if (!task.IsMilestone)
            {
                fields.Add(BuildDetailFieldRow(
                    "Due",
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground tabular-nums", Children = [new UIText(Owner.FormatShortDate(dueDay))] },
                            BuildStepper(
                                canDec: plan.LengthDays > 1,
                                canInc: dueDay < Owner._totalDays - 1,
                                onDec: () => Owner.CommitTaskDates(id, plan.StartDay, plan.LengthDays - 1, isResize: true),
                                onInc: () => Owner.CommitTaskDates(id, plan.StartDay, plan.LengthDays + 1, isResize: true),
                                decLabel: "Shorten duration",
                                incLabel: "Extend duration"),
                        ],
                    }));

                int workdays = Owner.CountWorkdays(plan.StartDay, plan.LengthDays);
                fields.Add(BuildDetailFieldRow(
                    "Length",
                    new Div
                    {
                        Class = "flex items-center gap-2 text-xs tabular-nums",
                        Children =
                        [
                            new Span { Class = "text-foreground", Children = [new UIText(plan.LengthDays.ToString(CultureInfo.InvariantCulture) + " days")] },
                            new Span { Class = "text-muted", Children = [new UIText(workdays.ToString(CultureInfo.InvariantCulture) + " workdays")] },
                        ],
                    }));

                fields.Add(BuildDetailFieldRow(
                    "Progress",
                    new Div
                    {
                        Class = "flex w-full items-center gap-2",
                        Children =
                        [
                            new Div { Class = "flex-1 min-w-0", Children = [BlockParts.ProgressBar(task.Progress, "bg-accent", "h-1.5")] },
                            new Span { Class = "w-8 text-right text-xs font-medium text-foreground tabular-nums", Children = [new UIText(pct.ToString(CultureInfo.InvariantCulture) + "%")] },
                            BuildStepper(
                                canDec: task.Progress > 0.001,
                                canInc: task.Progress < 0.999,
                                onDec: () =>
                                {
                                    double nextP = Math.Max(0.0, Math.Round((task.Progress - 0.10) * 20.0) / 20.0);
                                    int nextPct = (int)Math.Round(nextP * 100.0);
                                    Owner.EditTask(id, t => t with { Progress = nextP }, "set " + task.Title + " to " + nextPct.ToString(CultureInfo.InvariantCulture) + "% done", "Set " + task.Title + " to " + nextPct.ToString(CultureInfo.InvariantCulture) + "%");
                                },
                                onInc: () =>
                                {
                                    double nextP = Math.Min(1.0, Math.Round((task.Progress + 0.10) * 20.0) / 20.0);
                                    int nextPct = (int)Math.Round(nextP * 100.0);
                                    Owner.EditTask(id, t => t with { Progress = nextP }, "set " + task.Title + " to " + nextPct.ToString(CultureInfo.InvariantCulture) + "% done", "Set " + task.Title + " to " + nextPct.ToString(CultureInfo.InvariantCulture) + "%");
                                },
                                decLabel: "Decrease progress",
                                incLabel: "Increase progress"),
                        ],
                    }));
            }

            // Depends on section
            var dependsNodes = new NodeList();
            if (dependsOn.Count == 0)
            {
                dependsNodes.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("Nothing has to finish first")] });
            }
            else
            {
                for (int i = 0; i < dependsOn.Count; i++)
                {
                    var dep = dependsOn[i];
                    int lateDays = dep.StartDay + dep.LengthDays - plan.StartDay;
                    string meta = lateDays > 0
                        ? lateDays.ToString(CultureInfo.InvariantCulture) + (lateDays == 1 ? " day late" : " days late")
                        : "ends " + Owner.FormatShortDate(dep.StartDay + Math.Max(1, dep.LengthDays) - 1);
                    dependsNodes.Add(BuildRelationRow(dep, meta, isDanger: lateDays > 0));
                }
            }

            // Blocks section
            var blocksNodes = new NodeList();
            if (blocks.Count == 0)
            {
                blocksNodes.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("No task waits on this one")] });
            }
            else
            {
                for (int i = 0; i < blocks.Count; i++)
                {
                    var blk = blocks[i];
                    string meta = blk.Task.IsMilestone
                        ? Owner.FormatShortDate(blk.StartDay)
                        : "starts " + Owner.FormatShortDate(blk.StartDay);
                    blocksNodes.Add(BuildRelationRow(blk, meta, isDanger: blk.IsLate));
                }
            }

            var sections = new NodeList
            {
                topBar,
                new Div
                {
                    Class = "flex flex-col items-start gap-2 pb-4 border-b border-border-subtle",
                    Children =
                    [
                        new Badge
                        {
                            Variant = StatusBadgeVariant(plan.Status),
                            ShowDot = true,
                            Children = [new UIText(StatusLabel(plan.Status, task.IsMilestone))],
                        },
                        new Div { Class = "text-base font-semibold tracking-tight text-foreground", Children = [new UIText(task.Title)] },
                    ],
                },
                new Div { Class = "flex flex-col gap-1 py-3 border-b border-border-subtle", Children = fields },
                BuildSection("Depends on", dependsOn.Count, dependsNodes),
                BuildSection("Blocks", blocks.Count, blocksNodes),
            };

            // Links section
            if (task.Links is { Count: > 0 })
            {
                var linkNodes = new NodeList();
                for (int i = 0; i < task.Links.Count; i++)
                {
                    var link = task.Links[i];
                    linkNodes.Add(new Div
                    {
                        Class = "flex items-center gap-2 rounded-control px-2 py-1.5 hover:bg-surface-muted/50",
                        Children =
                        [
                            BlockParts.Glyph(string.Equals(link.Kind, "github", StringComparison.Ordinal) ? ArcIcons.GitBranch : ArcIcons.Link2, "size-3.5 text-muted shrink-0"),
                            new Div
                            {
                                Class = "flex flex-col min-w-0 flex-1",
                                Children =
                                [
                                    new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(link.Label)] },
                                    !string.IsNullOrEmpty(link.Detail)
                                        ? new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(link.Detail)] }
                                        : new Span(),
                                ],
                            },
                        ],
                    });
                }
                sections.Add(BuildSection("Links", task.Links.Count, linkNodes));
            }

            // Activity section
            var actNodes = new NodeList();
            if (taskUpdates.Count == 0)
            {
                actNodes.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("No changes yet")] });
            }
            else
            {
                for (int i = 0; i < taskUpdates.Count; i++)
                {
                    var u = taskUpdates[i];
                    actNodes.Add(new Div
                    {
                        Class = "flex items-start gap-2 text-xs text-secondary",
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground shrink-0", Children = [new UIText(u.Person.Split(' ')[0])] },
                            new Span { Class = "flex-1 min-w-0", Children = [new UIText(u.Text)] },
                            new Span { Class = "text-[11px] text-muted shrink-0", Children = [new UIText(u.At)] },
                        ],
                    });
                }
            }
            sections.Add(BuildSection("Activity", taskUpdates.Count, actNodes));

            // Footer: Delete + Today
            sections.Add(new Div
            {
                Class = "mt-4 flex items-center justify-between gap-2 border-t border-border-subtle pt-3",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Class = "text-danger",
                        OnClick = _ => Owner.DeleteTask(id),
                        Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5"), new UIText(task.IsMilestone ? "Delete milestone" : "Delete task")],
                    },
                    new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText("Today is " + Owner.FormatShortDate(Owner._todayDay))] },
                ],
            });

            return new Div { Class = "flex flex-col p-4", Children = sections };
        }

        private Node BuildProjectHealthSummary()
        {
            int pct = (int)Math.Round(Owner._overallCompletion * 100.0);
            var nonMilestones = Owner._plans.Where(p => !p.Task.IsMilestone).ToList();
            int doneCount = nonMilestones.Count(p => p.Status == GanttTaskStatus.Done);
            var atRisk = Owner._plans
                .Where(p => p.Status is GanttTaskStatus.Conflict or GanttTaskStatus.Behind)
                .OrderBy(p => p.Status == GanttTaskStatus.Conflict ? 0 : 1)
                .ThenBy(p => p.StartDay)
                .ToList();
            var milestones = Owner._plans.Where(p => p.Task.IsMilestone).OrderBy(p => p.StartDay).ToList();
            var lastMilestone = milestones.LastOrDefault();
            int daysLeft = lastMilestone is not null ? Math.Max(0, lastMilestone.StartDay - Owner._todayDay) : 0;

            // Team workload bars
            var teams = Owner._syncedTeams ?? DefaultTeams;
            var teamLoads = new List<(GanttTeam Team, int RemainingDays)>(teams.Count);
            int maxLoad = 1;
            for (int i = 0; i < teams.Count; i++)
            {
                var team = teams[i];
                double rem = nonMilestones
                    .Where(p => string.Equals(p.Task.TeamId, team.Id, StringComparison.Ordinal))
                    .Sum(p => p.LengthDays * (1.0 - Math.Clamp(p.Task.Progress, 0.0, 1.0)));
                int remInt = (int)Math.Round(rem);
                if (remInt > maxLoad) maxLoad = remInt;
                teamLoads.Add((team, remInt));
            }

            // Attention items
            var attentionNodes = new NodeList();
            if (atRisk.Count == 0)
            {
                attentionNodes.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("Everything is on track")] });
            }
            else
            {
                for (int i = 0; i < atRisk.Count; i++)
                {
                    var p = atRisk[i];
                    string sub;
                    if (p.Status == GanttTaskStatus.Conflict)
                    {
                        TaskPlan? prereq = null;
                        foreach (string depId in EnumerateDependencies(p.Task))
                        {
                            if (Owner._planById.TryGetValue(depId, out var dp) && p.StartDay < dp.StartDay + dp.LengthDays)
                            {
                                prereq = dp;
                                break;
                            }
                        }
                        int delta = prereq is not null ? prereq.StartDay + prereq.LengthDays - p.StartDay : 0;
                        sub = prereq is not null
                            ? "Starts " + delta.ToString(CultureInfo.InvariantCulture) + (delta == 1 ? " day" : " days") + " before " + prereq.Task.Title
                            : "Starts before prerequisite ends";
                    }
                    else
                    {
                        double expected = Math.Clamp((Owner._todayDay - p.StartDay + 1.0) / Math.Max(1, p.LengthDays), 0.0, 1.0);
                        int behindPct = (int)Math.Round((expected - p.Task.Progress) * 100.0);
                        sub = behindPct.ToString(CultureInfo.InvariantCulture) + "% behind plan";
                    }
                    attentionNodes.Add(BuildRelationRow(p, sub, isDanger: p.Status == GanttTaskStatus.Conflict));
                }
            }

            // Team load rows
            var loadNodes = new NodeList();
            for (int i = 0; i < teamLoads.Count; i++)
            {
                var (team, remDays) = teamLoads[i];
                double frac = Math.Clamp(remDays / (double)maxLoad, 0.0, 1.0);
                string barColor = team.Tone switch
                {
                    "orchid" => "bg-series-4",
                    "teal" => "bg-success",
                    "amber" => "bg-warning",
                    _ => "bg-accent",
                };
                loadNodes.Add(new Div
                {
                    Class = "grid grid-cols-[68px_minmax(0,1fr)_32px] items-center gap-2 text-xs",
                    Children =
                    [
                        new Span { Class = "text-secondary truncate", Children = [new UIText(team.Name)] },
                        BlockParts.ProgressBar(frac, barColor, "h-1.5"),
                        new Span { Class = "text-right text-muted tabular-nums", Children = [new UIText(remDays.ToString(CultureInfo.InvariantCulture) + "d")] },
                    ],
                });
            }

            // Milestones quick jump
            var milestoneNodes = new NodeList();
            for (int i = 0; i < milestones.Count; i++)
            {
                var ms = milestones[i];
                milestoneNodes.Add(BuildRelationRow(ms, Owner.FormatShortDate(ms.StartDay), isDanger: ms.Status == GanttTaskStatus.Conflict));
            }

            return new Div
            {
                Class = "flex flex-col p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(Owner.Title)] },
                                    lastMilestone is not null
                                        ? new Span
                                        {
                                            Class = "text-xs text-muted tabular-nums",
                                            Children = [new UIText(lastMilestone.Task.Title + " " + Owner.FormatShortDate(lastMilestone.StartDay) + ", in " + daysLeft.ToString(CultureInfo.InvariantCulture) + " days")],
                                        }
                                        : new Span(),
                                ],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => Owner.ToggleDetailsPanel(),
                                Rest = new AttributeDictionary { ["aria-label"] = "Close summary panel" },
                                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "mt-4 rounded-panel border border-border-subtle bg-surface-muted/35 p-3.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-baseline gap-1.5",
                                Children =
                                [
                                    new Span { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(pct.ToString(CultureInfo.InvariantCulture) + "%")] },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText("done")] },
                                ],
                            },
                            new Div { Class = "mt-2.5", Children = [BlockParts.ProgressBar(Owner._overallCompletion, "bg-accent", "h-2")] },
                            new Div
                            {
                                Class = "mt-3.5 grid grid-cols-3 gap-2",
                                Children =
                                [
                                    BuildStatCell("Done", doneCount.ToString(CultureInfo.InvariantCulture) + "/" + nonMilestones.Count.ToString(CultureInfo.InvariantCulture), isDanger: false),
                                    BuildStatCell("At risk", atRisk.Count.ToString(CultureInfo.InvariantCulture), isDanger: atRisk.Count > 0),
                                    BuildStatCell("Days left", daysLeft.ToString(CultureInfo.InvariantCulture), isDanger: false),
                                ],
                            },
                        ],
                    },
                    BuildSection("Needs attention", atRisk.Count, attentionNodes),
                    BuildSection("Work left by team", null, loadNodes),
                    BuildSection("Milestones", milestones.Count, milestoneNodes),
                ],
            };
        }

        private UIButton BuildRelationRow(TaskPlan plan, string meta, bool isDanger)
        {
            string capturedId = plan.Task.Id;
            string dotClass = plan.Status switch
            {
                GanttTaskStatus.OnTrack => "bg-success",
                GanttTaskStatus.Behind => "bg-warning",
                GanttTaskStatus.Conflict => "bg-danger",
                _ => "bg-muted",
            };

            var btn = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2 rounded-control px-2 py-1.5 text-left text-xs cursor-pointer hover:bg-surface-muted/60 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => Owner.RevealTask(capturedId, openPanel: true),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0 flex-1",
                        Children =
                        [
                            new Span { Class = BlockParts.Cn("size-2 shrink-0 rounded-pill", dotClass) },
                            new Span { Class = "font-medium text-foreground truncate", Children = [new UIText(plan.Task.Title)] },
                        ],
                    },
                    new Span
                    {
                        Class = BlockParts.Cn("text-[11px] tabular-nums shrink-0", isDanger ? "text-danger font-medium" : "text-muted"),
                        Children = [new UIText(meta)],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            return btn;
        }

        private static Div BuildDetailFieldRow(string label, Node valueNode) => new()
        {
            Class = "grid grid-cols-[68px_minmax(0,1fr)] items-center gap-2 min-h-[30px] text-xs",
            Children =
            [
                new Span { Class = "text-muted", Children = [new UIText(label)] },
                new Div { Class = "min-w-0 text-foreground", Children = [valueNode] },
            ],
        };

        private static Div BuildStepper(bool canDec, bool canInc, Action onDec, Action onInc, string decLabel, string incLabel)
        {
            var decBtn = new UIButton
            {
                Class = "flex size-6 items-center justify-center bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer outline-none",
                Disabled = !canDec,
                OnClick = _ => onDec(),
                Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3")],
            };
            decBtn.Attributes["type"] = "button";
            decBtn.Attributes["aria-label"] = decLabel;

            var incBtn = new UIButton
            {
                Class = "flex size-6 items-center justify-center border-l border-border-subtle bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer outline-none",
                Disabled = !canInc,
                OnClick = _ => onInc(),
                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3")],
            };
            incBtn.Attributes["type"] = "button";
            incBtn.Attributes["aria-label"] = incLabel;

            return new Div
            {
                Class = "inline-flex overflow-hidden rounded-control border border-border-subtle shrink-0",
                Children = [decBtn, incBtn],
            };
        }

        private static Div BuildStatCell(string label, string value, bool isDanger) => new()
        {
            Class = "flex flex-col gap-0.5",
            Children =
            [
                new Span { Class = BlockParts.Cn("text-sm font-semibold tabular-nums", isDanger ? "text-danger" : "text-foreground"), Children = [new UIText(value)] },
                new Span { Class = "text-[11px] text-muted", Children = [new UIText(label)] },
            ],
        };

        private static Div BuildSection(string title, int? count, NodeList body) => new()
        {
            Class = "mt-4 flex flex-col gap-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 text-xs font-medium text-secondary",
                    Children = count.HasValue
                        ? [new UIText(title), new Span { Class = "text-muted font-normal tabular-nums", Children = [new UIText(count.Value.ToString(CultureInfo.InvariantCulture))] }]
                        : [new UIText(title)],
                },
                new Div { Class = "flex flex-col gap-1", Children = body },
            ],
        };
    }
}
