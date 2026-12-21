using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Kanban stage column descriptor for <see cref="KanbanBoard"/>.</summary>
public sealed record KanbanColumn(
    string Id,
    string Name,
    string Kind = "started",
    int? WipLimit = null);

/// <summary>Team member identity for <see cref="KanbanBoard"/>.</summary>
public sealed record KanbanPerson(
    string Id,
    string Name,
    string Role = "");

/// <summary>Project workspace scope shown in the <see cref="KanbanBoard"/> sidebar.</summary>
public sealed record KanbanProject(
    string Id,
    string Name,
    string Key,
    string Tone);

/// <summary>Issue label taxonomy entry in <see cref="KanbanBoard"/>.</summary>
public sealed record KanbanLabel(
    string Id,
    string Name,
    string Tone);

/// <summary>Checklist sub-issue item inside a <see cref="KanbanCardItem"/>.</summary>
public sealed record KanbanSubtask(
    string Id,
    string Text,
    bool Done);

/// <summary>External pull-request or design artifact linked to a <see cref="KanbanCardItem"/>.</summary>
public sealed record KanbanLink(
    string Kind,
    string Title,
    string? Detail = null,
    string? State = null);

/// <summary>Activity event or user comment recorded on a <see cref="KanbanCardItem"/>.</summary>
public sealed record KanbanActivity(
    string Id,
    string PersonId,
    string Kind,
    string Text,
    string At);

/// <summary>Active sprint/cycle summary shown in the <see cref="KanbanBoard"/> sidebar footer.</summary>
public sealed record KanbanCycle(
    string Name,
    string Start,
    string End,
    string Today);

/// <summary>Horizontal swimlane grouping mode for <see cref="KanbanBoard"/>.</summary>
public enum KanbanGroupBy
{
    None,
    Priority,
    Assignee,
    Project,
}

/// <summary>Issue card rendered in <see cref="KanbanBoard"/>.</summary>
public sealed record KanbanCardItem(
    string Id,
    string ColumnId,
    string Title,
    string AssigneeId,
    string Priority,
    IReadOnlyList<string> Labels,
    string ProjectId,
    int Points = 3,
    string? Due = null,
    int CommentCount = 0,
    string? Description = null,
    IReadOnlyList<KanbanSubtask>? Subtasks = null,
    IReadOnlyList<KanbanLink>? Links = null);

/// <summary>
/// Full-page Kanban board screen (1:1 port of official <c>uiarc.dev/components/screens/kanban-board</c>):
/// <para>
/// Features a responsive project &amp; saved-views sidebar with live Cycle Progress card,
/// multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts),
/// a single retained 60fps <see cref="DrawingSurface"/> rendering all columns, WIP limit indicators,
/// crisp vector cards with cached <see cref="TextLayout"/>s, pointer drag-and-drop with floating tilted
/// overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add
/// composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items,
/// and live activity/comment composer.
/// </para>
/// </summary>
public sealed partial class KanbanBoard : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_stroke1 = new(1f);
    private static readonly Stroke s_stroke125 = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke15 = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke175 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dashedPlaceholder = new(1.5f, StrokeCap.Round, StrokeJoin.Round, 4f, [5f, 4f], 0f);
    private static readonly Stroke s_dashedBacklog = new(1.5f, StrokeCap.Round, StrokeJoin.Round, 4f, [2.2f, 2.2f], 0f);
    private static readonly Stroke s_focusStroke = new(2f);

    private static readonly Color s_figmaRed = Color.FromRgb(0xF2, 0x4E, 0x1E);
    private static readonly Color s_figmaCoral = Color.FromRgb(0xFF, 0x72, 0x62);
    private static readonly Color s_figmaPurple = Color.FromRgb(0xA2, 0x59, 0xFF);
    private static readonly Color s_figmaBlue = Color.FromRgb(0x1A, 0xBC, 0xFE);

    private static readonly Color s_toneTealDark = Oklch.ToColor(0.74, 0.13, 185);
    private static readonly Color s_toneTealLight = Oklch.ToColor(0.54, 0.13, 185);
    private static readonly Color s_toneVioletDark = Oklch.ToColor(0.73, 0.16, 290);
    private static readonly Color s_toneVioletLight = Oklch.ToColor(0.53, 0.17, 290);
    private static readonly Color s_toneSkyDark = Oklch.ToColor(0.74, 0.14, 240);
    private static readonly Color s_toneSkyLight = Oklch.ToColor(0.54, 0.14, 240);
    private static readonly Color s_toneAmberDark = Oklch.ToColor(0.78, 0.15, 76);
    private static readonly Color s_toneAmberLight = Oklch.ToColor(0.60, 0.15, 70);
    private static readonly Color s_toneOrchidDark = Oklch.ToColor(0.75, 0.16, 330);
    private static readonly Color s_toneOrchidLight = Oklch.ToColor(0.55, 0.17, 330);
    private static readonly Color s_toneRoseDark = Oklch.ToColor(0.72, 0.18, 18);
    private static readonly Color s_toneRoseLight = Oklch.ToColor(0.56, 0.19, 18);
    private static readonly Color s_toneGreenDark = Oklch.ToColor(0.73, 0.15, 148);
    private static readonly Color s_toneGreenLight = Oklch.ToColor(0.53, 0.15, 148);
    private static readonly Color s_toneDefaultDark = Oklch.ToColor(0.70, 0.04, 240);
    private static readonly Color s_toneDefaultLight = Oklch.ToColor(0.52, 0.04, 240);

    private static readonly string[] s_smallInts = BuildSmallIntStrings(128);

    private static string[] BuildSmallIntStrings(int count)
    {
        var arr = new string[count];
        for (int i = 0; i < count; i++) arr[i] = i.ToString(CultureInfo.InvariantCulture);
        return arr;
    }

    private static string IntStr(int n)
        => (uint)n < (uint)s_smallInts.Length ? s_smallInts[n] : n.ToString(CultureInfo.InvariantCulture);

    private static readonly string[] s_monthNames = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static readonly (string Id, string Label)[] s_priorities =
    [
        ("urgent", "Urgent"),
        ("high", "High"),
        ("medium", "Medium"),
        ("low", "Low"),
        ("none", "No priority"),
    ];
    private static readonly int[] s_pointPresets = [1, 2, 3, 5, 8];
    private static readonly string[] s_duePresets = ["Nov 12", "Nov 13", "Nov 14", "Nov 19", "Nov 22", ""];

    private static readonly SegmentedOption[] s_groupByOptions =
    [
        new("none", "None"),
        new("priority", "Priority"),
        new("assignee", "Assignee"),
        new("project", "Project"),
    ];

    private const float BoardPadX = 16f;
    private const float BoardPadTop = 12f;
    private const float BoardPadBottom = 16f;
    private const float ColGap = 12f;
    private const float ColHeadH = 34f;
    private const float ColHeadGap = 6f;
    private const float LaneHeadH = 28f;
    private const float LaneGap = 14f;
    private const float WellPad = 6f;
    private const float CardGap = 8f;
    private const float MinWellH = 92f;
    private const float DragThresholdPx = 5f;
    private const float CardPadX = 11f;
    private const float CardPadY = 9f;

    /// <summary>Default 4-column board stages matching official Arc UI + WIP limits.</summary>
    public static IReadOnlyList<KanbanColumn> DefaultColumns { get; } =
    [
        new("backlog", "Backlog", "backlog", null),
        new("progress", "In Progress", "started", 4),
        new("review", "Review", "review", 3),
        new("done", "Done", "done", null),
    ];

    /// <summary>Default 8-member product team matching official Arc UI.</summary>
    public static IReadOnlyList<KanbanPerson> DefaultPeople { get; } =
    [
        new("emma", "Emma Collins", "Product designer"),
        new("marcus", "Marcus Johnson", "Frontend engineer"),
        new("chloe", "Chloe Nguyen", "Design engineer"),
        new("daniel", "Daniel Kim", "Backend engineer"),
        new("olivia", "Olivia Bennett", "Platform engineer"),
        new("mateo", "Mateo Alvarez", "Mobile engineer"),
        new("jasmine", "Jasmine Brooks", "Design lead"),
        new("ryan", "Ryan Sullivan", "Staff engineer"),
    ];

    /// <summary>Default 4 workspace projects matching official Arc UI.</summary>
    public static IReadOnlyList<KanbanProject> DefaultProjects { get; } =
    [
        new("checkout", "Checkout v3", "CHK", "teal"),
        new("ios", "iOS 4.2", "IOS", "violet"),
        new("payments", "Payments API", "PAY", "sky"),
        new("design", "Design system", "DS", "amber"),
    ];

    /// <summary>Default 6 issue labels matching official Arc UI.</summary>
    public static IReadOnlyList<KanbanLabel> DefaultLabels { get; } =
    [
        new("frontend", "Frontend", "sky"),
        new("backend", "Backend", "violet"),
        new("design", "Design", "orchid"),
        new("bug", "Bug", "rose"),
        new("performance", "Performance", "amber"),
        new("growth", "Growth", "green"),
    ];

    /// <summary>Default sprint cycle matching official Arc UI.</summary>
    public static KanbanCycle DefaultCycle { get; } = new("Cycle 24", "Nov 9", "Nov 22", "Nov 12");

    // ---- Isolated reactive signals (never read inside KanbanBoard.Build()!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<int> _peekVersion = new(0);
    private readonly State<int> _composerVersion = new(0);
    private readonly State<int> _shortcutsVersion = new(0);
    private State<string> _headerTrail = new("Projects");
    private State<string> _headerTitle = new("Checkout v3");
    private State<string> _headerMeta = new("");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();

    // ---- Cached DrawingSurface delegates (allocated once in ctor) ----
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<WheelEvent> _wheelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // ---- Board domain state ----
    private List<KanbanCardItem> _cards = [];
    private List<KanbanCardItem> _visibleCards = [];
    private readonly Dictionary<string, List<KanbanActivity>> _activityByCard = new(StringComparer.Ordinal);
    private readonly Dictionary<string, KanbanPerson> _personById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, KanbanProject> _projectById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, KanbanLabel> _labelById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, KanbanColumn> _columnById = new(StringComparer.Ordinal);

    private string _activeView = "p-checkout";
    private string _searchQuery = "";
    private readonly HashSet<string> _priorityFilters = new(StringComparer.Ordinal);
    private readonly HashSet<string> _labelFilters = new(StringComparer.Ordinal);
    private KanbanGroupBy _groupBy = KanbanGroupBy.None;
    private string? _selectedCardId;
    private string? _composerColumnId;
    private bool _shortcutsOpen;
    private bool _sidebarOpenNarrow;
    private bool _sidebarCollapsedDesktop;
    private string? _openFilterMenu; // "priority" | "labels" | null
    private int _activitySeq = 100;

    // ---- Surface geometry & interaction state ----
    private readonly List<ColumnAddHit> _columnAddRects = [];
    private readonly List<ColumnWellHit> _columnWellRects = [];
    private readonly List<CellLayout> _cellLayouts = [];
    private readonly List<CardLayout> _cardLayouts = [];
    private Rect _emptyClearBtnRect;
    private bool _hasEmptyClearBtn;

    private string? _hoveredCardId;
    private string? _hoveredAddColId;
    private string? _focusedCardId;
    private bool _surfaceFocused;

    private PendingDrag? _pendingDrag;
    private ActiveDrag? _activeDrag;

    private float _scrollX;
    private float _scrollY;
    private float _maxScrollX;
    private float _maxScrollY;
    private float _lastSurfaceW = 920f;
    private float _lastSurfaceH = 600f;

    // ---- Animation loop state (zero idle timers!) ----
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // ---- Static zero-alloc status icon paths (origin-centered, translated via dc.Translate) ----
    private static readonly VectorPath s_doneCheckPath = new PathBuilder()
        .MoveTo(-2.6f, 0.2f)
        .LineTo(-0.8f, 2.1f)
        .LineTo(2.8f, -2.1f)
        .ToPath();
    private static readonly VectorPath s_backlogCirclePath = new PathBuilder()
        .AddCircle(default, 5.5f)
        .ToPath();
    private static readonly VectorPath s_startedPiePath = new PathBuilder()
        .MoveTo(0f, 0f)
        .AddArc(default, 3.2f, 3.2f, -MathF.PI * 0.5f, MathF.PI, connect: true)
        .Close()
        .ToPath();
    private static readonly VectorPath s_reviewPiePath = new PathBuilder()
        .MoveTo(0f, 0f)
        .AddArc(default, 3.2f, 3.2f, -MathF.PI * 0.5f, MathF.PI * 1.5f, connect: true)
        .Close()
        .ToPath();

    // ---- Retained DisplayList cache for static board during 60fps card drag ----
    private readonly record struct DragBoardCacheKey(
        int WidthTenths,
        int HeightTenths,
        int ScrollXTenths,
        int ScrollYTenths,
        bool IsDark,
        int BoardVersion,
        string ActiveView,
        KanbanGroupBy GroupBy,
        string? SelectedCardId,
        string DraggedCardId,
        string TargetColumnId,
        string? TargetLaneKey,
        int TargetIndex,
        bool IsDropping,
        int DragCardHeightTenths);

    private readonly DrawingContext _dragBoardCacheDc = new(0);
    private int _boardVersion;
    private DragBoardCacheKey _dragBoardKey;
    private DisplayList? _cachedDragBoard;

    // ---- Text layout, avatar & scratch paint caches (zero per-paint allocations) ----
    private readonly PathBuilder _pathBuilder = new();
    private readonly Dictionary<string, int> _colCountsScratch = new(8, StringComparer.Ordinal);
    private readonly List<LaneDescriptor> _lanesScratch = new(8);
    private float[] _laneHeightsScratch = new float[8];
    private float[] _cardHeightsScratch = new float[64];
    private readonly Dictionary<string, string> _prNumCache = new(StringComparer.Ordinal);
    private string? _cachedTodayStr;
    private int? _cachedTodayOrd;
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<string, AvatarPalette> _avatarPalettes = new(StringComparer.Ordinal);
    private bool _avatarPaletteDark;
    private bool _avatarPaletteValid;

    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal string? HoveredCardId => _hoveredCardId;
    internal string? FocusedCardId => _focusedCardId;

    public KanbanBoard()
    {
        _paintDelegate = PaintBoard;
        _measureDelegate = MeasureBoard;
        _pointerDownDelegate = HandlePointerDown;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerUpDelegate = HandlePointerUp;
        _pointerCancelDelegate = HandlePointerCancel;
        _pointerLeaveDelegate = HandlePointerLeave;
        _wheelDelegate = HandleWheel;
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public configuration properties ----

    /// <summary>Workspace title displayed in the sidebar and breadcrumb root.</summary>
    public string Title { get; set; } = "Larkspur";

    /// <summary>Columns rendered left-to-right on the Kanban board.</summary>
    public IReadOnlyList<KanbanColumn> Columns { get; set; } = DefaultColumns;

    /// <summary>Team members available as assignees and comment authors.</summary>
    public IReadOnlyList<KanbanPerson> People { get; set; } = DefaultPeople;

    /// <summary>Projects listed in the left sidebar.</summary>
    public IReadOnlyList<KanbanProject> Projects { get; set; } = DefaultProjects;

    /// <summary>Label taxonomy available on cards and filter menus.</summary>
    public IReadOnlyList<KanbanLabel> Labels { get; set; } = DefaultLabels;

    /// <summary>Optional initial card list; when null, loads the rich official multi-project dataset.</summary>
    public IReadOnlyList<KanbanCardItem>? InitialCards { get; set; }

    /// <summary>Active sprint/cycle descriptor shown in the sidebar Cycle Progress card.</summary>
    public KanbanCycle Cycle { get; set; } = DefaultCycle;

    /// <summary>Initial sidebar view ID (<c>"p-checkout"</c>, <c>"all"</c>, <c>"my"</c>, <c>"high"</c>, <c>"cycle"</c>).</summary>
    public string DefaultView { get; set; } = "p-checkout";

    /// <summary>Current signed-in user ID (used by "My issues" and activity log).</summary>
    public string CurrentUserId { get; set; } = "emma";

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked once on mount for programmatic control or test inspection.</summary>
    public Action<KanbanBoard>? OnReady { get; set; }

    /// <summary>Invoked whenever the card collection changes.</summary>
    public Action<IReadOnlyList<KanbanCardItem>>? OnCardsChange { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer screen container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public read-only state ----

    public string ActiveView => _activeView;
    public KanbanGroupBy GroupBy => _groupBy;
    public string SearchQuery => _searchQuery;
    public string? SelectedCardId => _selectedCardId;
    public bool IsDragging => _activeDrag is not null;
    public bool IsShortcutsOpen => _shortcutsOpen;
    public string? ComposerColumnId => _composerColumnId;
    public IReadOnlyList<KanbanCardItem> Cards => _cards;
    public IReadOnlyList<KanbanCardItem> VisibleCards => _visibleCards;
    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_searchQuery)
        || _priorityFilters.Count > 0
        || _labelFilters.Count > 0;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public commands (zero KanbanBoard rebuilds!)

    public void SetActiveView(string viewId)
    {
        if (string.IsNullOrEmpty(viewId) || string.Equals(_activeView, viewId, StringComparison.Ordinal))
        {
            return;
        }
        _activeView = viewId;
        _selectedCardId = null;
        _composerColumnId = null;
        _openFilterMenu = null;
        _scrollX = 0f;
        _scrollY = 0f;
        _sidebarOpenNarrow = false;
        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _peekVersion.Value = _peekVersion.Peek() + 1;
        _composerVersion.Value = _composerVersion.Peek() + 1;
        InvalidateSurfaceLayout();
        _announcement.Value = "Switched view to " + _headerTitle.Peek();
    }

    public void SetSearchQuery(string query)
    {
        query ??= "";
        if (string.Equals(_searchQuery, query, StringComparison.Ordinal)) return;
        _searchQuery = query;
        _scrollY = 0f;
        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidateSurfaceLayout();
    }

    public void TogglePriorityFilter(string priorityId)
    {
        if (string.IsNullOrEmpty(priorityId)) return;
        if (!_priorityFilters.Add(priorityId))
        {
            _priorityFilters.Remove(priorityId);
        }
        _scrollY = 0f;
        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidateSurfaceLayout();
    }

    public void ToggleLabelFilter(string labelId)
    {
        if (string.IsNullOrEmpty(labelId)) return;
        if (!_labelFilters.Add(labelId))
        {
            _labelFilters.Remove(labelId);
        }
        _scrollY = 0f;
        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidateSurfaceLayout();
    }

    public void ClearFilters()
    {
        if (!HasActiveFilters && _openFilterMenu is null) return;
        _searchQuery = "";
        _priorityFilters.Clear();
        _labelFilters.Clear();
        _openFilterMenu = null;
        _scrollY = 0f;
        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidateSurfaceLayout();
        _announcement.Value = "Cleared all board filters.";
    }

    public void SetGroupBy(KanbanGroupBy groupBy)
    {
        if (_groupBy == groupBy) return;
        _groupBy = groupBy;
        _composerColumnId = null;
        _scrollY = 0f;
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _composerVersion.Value = _composerVersion.Peek() + 1;
        InvalidateSurfaceLayout();
        _announcement.Value = "Grouped board by " + groupBy;
    }

    public void SelectCard(string? cardId)
    {
        if (string.Equals(_selectedCardId, cardId, StringComparison.Ordinal)) return;
        _selectedCardId = cardId;
        if (cardId is not null)
        {
            _focusedCardId = cardId;
            _openFilterMenu = null;
            _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        }
        _peekVersion.Value = _peekVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void StepSelectedCard(int delta)
    {
        if (_selectedCardId is null || _visibleCards.Count == 0) return;
        int idx = FindCardIndex(_visibleCards, _selectedCardId);
        if (idx < 0) return;
        int next = idx + delta;
        if (next >= 0 && next < _visibleCards.Count)
        {
            SelectCard(_visibleCards[next].Id);
        }
    }

    public void OpenComposer(string columnId)
    {
        if (!_columnById.ContainsKey(columnId))
        {
            var cols = Columns ?? DefaultColumns;
            if (cols.Count == 0) return;
            columnId = cols[0].Id;
        }
        _composerColumnId = columnId;
        _openFilterMenu = null;
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _composerVersion.Value = _composerVersion.Peek() + 1;
    }

    public void CloseComposer()
    {
        if (_composerColumnId is null) return;
        _composerColumnId = null;
        _composerVersion.Value = _composerVersion.Peek() + 1;
    }

    public KanbanCardItem? CreateCard(string columnId, string title)
    {
        string trimmed = (title ?? "").Trim();
        if (trimmed.Length == 0) return null;
        if (!_columnById.ContainsKey(columnId))
        {
            var cols = Columns ?? DefaultColumns;
            if (cols.Count == 0) return null;
            columnId = cols[0].Id;
        }

        var proj = ResolveActiveProject();
        string prefix = proj?.Key ?? "ARC";
        int maxNum = 100;
        for (int i = 0; i < _cards.Count; i++)
        {
            string cid = _cards[i].Id;
            if (cid.StartsWith(prefix + "-", StringComparison.Ordinal))
            {
                if (int.TryParse(cid.AsSpan(prefix.Length + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > maxNum)
                {
                    maxNum = n;
                }
            }
        }

        string newId = string.Concat(prefix, "-", (maxNum + 1).ToString(CultureInfo.InvariantCulture));
        var created = new KanbanCardItem(
            Id: newId,
            ColumnId: columnId,
            Title: trimmed,
            AssigneeId: CurrentUserId,
            Priority: "medium",
            Labels: ["frontend"],
            ProjectId: proj?.Id ?? "checkout",
            Points: 3,
            Due: null,
            CommentCount: 0,
            Description: null,
            Subtasks: null,
            Links: null);

        _cards.Add(created);
        AppendActivity(created.Id, "event", "created the issue");
        _composerColumnId = null;

        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _composerVersion.Value = _composerVersion.Peek() + 1;
        InvalidateSurfaceLayout();
        OnCardsChange?.Invoke(_cards);
        _announcement.Value = string.Concat("Created ", newId, ": ", trimmed);
        return created;
    }

    public void MoveCardToColumn(string cardId, string targetColumnId, int targetIndex = int.MaxValue)
    {
        MoveCardInternal(cardId, targetColumnId, targetLaneKey: null, targetIndex);
    }

    public void MoveCardByDelta(string cardId, int columnDelta)
    {
        int cardIdx = FindCardIndex(_cards, cardId);
        if (cardIdx < 0) return;
        var cols = Columns ?? DefaultColumns;
        int curCol = FindColumnIndex(cols, _cards[cardIdx].ColumnId);
        if (curCol < 0) return;
        int nextCol = Math.Clamp(curCol + columnDelta, 0, cols.Count - 1);
        if (nextCol == curCol) return;
        MoveCardInternal(cardId, cols[nextCol].Id, targetLaneKey: null, int.MaxValue);
    }

    public void ToggleSubtask(string cardId, string subtaskId)
    {
        int idx = FindCardIndex(_cards, cardId);
        if (idx < 0) return;
        var card = _cards[idx];
        if (card.Subtasks is null || card.Subtasks.Count == 0) return;

        var nextList = new List<KanbanSubtask>(card.Subtasks.Count);
        string? completedText = null;
        for (int i = 0; i < card.Subtasks.Count; i++)
        {
            var st = card.Subtasks[i];
            if (string.Equals(st.Id, subtaskId, StringComparison.Ordinal))
            {
                bool nowDone = !st.Done;
                nextList.Add(st with { Done = nowDone });
                if (nowDone) completedText = st.Text;
            }
            else
            {
                nextList.Add(st);
            }
        }

        _cards[idx] = card with { Subtasks = nextList };
        if (completedText is not null)
        {
            AppendActivity(cardId, "event", "completed " + completedText);
        }

        RecomputeVisibleCards();
        _peekVersion.Value = _peekVersion.Peek() + 1;
        InvalidateSurfacePaint();
        OnCardsChange?.Invoke(_cards);
    }

    public void AddSubtask(string cardId, string text)
    {
        string trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0) return;
        int idx = FindCardIndex(_cards, cardId);
        if (idx < 0) return;
        var card = _cards[idx];
        var nextList = card.Subtasks is not null ? new List<KanbanSubtask>(card.Subtasks) : new List<KanbanSubtask>();
        string stId = "sub-" + (++_activitySeq).ToString(CultureInfo.InvariantCulture);
        nextList.Add(new KanbanSubtask(stId, trimmed, false));
        _cards[idx] = card with { Subtasks = nextList };
        AppendActivity(cardId, "event", "added sub-issue \"" + trimmed + "\"");

        RecomputeVisibleCards();
        _peekVersion.Value = _peekVersion.Peek() + 1;
        InvalidateSurfacePaint();
        OnCardsChange?.Invoke(_cards);
    }

    public void AddComment(string cardId, string text)
    {
        string trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0) return;
        int idx = FindCardIndex(_cards, cardId);
        if (idx < 0) return;
        var card = _cards[idx];
        _cards[idx] = card with { CommentCount = card.CommentCount + 1 };
        AppendActivity(cardId, "comment", trimmed);

        RecomputeVisibleCards();
        _peekVersion.Value = _peekVersion.Peek() + 1;
        InvalidateSurfacePaint();
        OnCardsChange?.Invoke(_cards);
        _announcement.Value = "Posted comment on " + cardId;
    }

    public void UpdateCard(string cardId, Func<KanbanCardItem, KanbanCardItem> updater, string? activityNote = null)
    {
        int idx = FindCardIndex(_cards, cardId);
        if (idx < 0) return;
        var before = _cards[idx];
        var after = updater(before);
        if (ReferenceEquals(before, after) || before.Equals(after)) return;

        _cards[idx] = after;
        if (!string.IsNullOrEmpty(activityNote))
        {
            AppendActivity(cardId, "event", activityNote);
        }

        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _peekVersion.Value = _peekVersion.Peek() + 1;
        InvalidateSurfaceLayout();
        OnCardsChange?.Invoke(_cards);
    }

    public IReadOnlyList<KanbanActivity> GetCardActivity(string cardId)
    {
        if (_activityByCard.TryGetValue(cardId, out var list))
        {
            return list;
        }
        int idx = FindCardIndex(_cards, cardId);
        if (idx < 0) return Array.Empty<KanbanActivity>();
        var card = _cards[idx];
        var generated = new List<KanbanActivity>(2)
        {
            new("gen-1", card.AssigneeId, "event", "created the issue", "Nov 4"),
        };
        if (!string.Equals(card.ColumnId, "backlog", StringComparison.Ordinal))
        {
            string colName = _columnById.TryGetValue(card.ColumnId, out var col) ? col.Name : card.ColumnId;
            generated.Add(new("gen-2", card.AssigneeId, "event", "moved it to " + colName, "Nov 10"));
        }
        _activityByCard[cardId] = generated;
        return generated;
    }

    public void ToggleShortcutsModal(bool? open = null)
    {
        bool next = open ?? !_shortcutsOpen;
        if (next == _shortcutsOpen) return;
        _shortcutsOpen = next;
        _shortcutsVersion.Value = _shortcutsVersion.Peek() + 1;
    }

    public void ToggleSidebar()
    {
        float containerW = _lastSurfaceW;
        if (_rootRef.Current is { } rootEl)
        {
            var r = rootEl.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f) r = rootEl.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 0f) containerW = r.Width;
        }

        if (containerW < 900f)
        {
            _sidebarOpenNarrow = !_sidebarOpenNarrow;
        }
        else
        {
            _sidebarCollapsedDesktop = !_sidebarCollapsedDesktop;
        }
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    }

    internal bool TryGetCardRect(string cardId, out Rect rect)
    {
        for (int i = 0; i < _cardLayouts.Count; i++)
        {
            if (string.Equals(_cardLayouts[i].CardId, cardId, StringComparison.Ordinal))
            {
                rect = _cardLayouts[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetColumnRect(string columnId, out Rect rect)
    {
        for (int i = 0; i < _columnWellRects.Count; i++)
        {
            if (string.Equals(_columnWellRects[i].ColumnId, columnId, StringComparison.Ordinal))
            {
                rect = _columnWellRects[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetColumnAddRect(string columnId, out Rect rect)
    {
        for (int i = 0; i < _columnAddRects.Count; i++)
        {
            if (string.Equals(_columnAddRects[i].ColumnId, columnId, StringComparison.Ordinal))
            {
                rect = _columnAddRects[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Lifecycle & Build (runs ONCE!)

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

        // Sidebar leaf (reads _sidebarVersion only)
        var sidebar = new SidebarLeaf { Owner = this, Version = _sidebarVersion };

        // Top header bar (lightweight; text bindings avoid parent rebuild)
        var toggleSidebarBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleSidebar(),
            Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
        };
        toggleSidebarBtn.Attributes["type"] = "button";
        toggleSidebarBtn.Attributes["aria-label"] = "Toggle sidebar";
        toggleSidebarBtn.Attributes["data-slot"] = "arc-kanban-sidebar-toggle";

        var shortcutsBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleShortcutsModal(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Keyboard, "size-3.5"),
                new Span { Class = "hidden @[560px]:inline!", Children = [new UIText("?")] },
            ],
        };
        shortcutsBtn.Attributes["type"] = "button";
        shortcutsBtn.Attributes["aria-label"] = "Keyboard shortcuts";
        shortcutsBtn.Attributes["data-slot"] = "arc-kanban-shortcuts-btn";

        var newIssueBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Small,
            OnClick = _ => OpenComposer(Columns.Count > 0 ? Columns[0].Id : "backlog"),
            Rest = new AttributeDictionary { ["data-slot"] = "arc-kanban-new-issue" },
            Children =
            [
                BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                new UIText("New issue"),
            ],
        };

        var workspaceCrumb = new UIButton
        {
            Class = "text-xs text-muted hover:text-foreground cursor-pointer bg-transparent border-0 p-0",
            OnClick = _ => SetActiveView("all"),
            Children = [new UIText(Title)],
        };
        workspaceCrumb.Attributes["type"] = "button";

        var header = new Div
        {
            Class = "flex items-center justify-between gap-3 border-b border-border-subtle px-4 py-2.5 min-w-0 shrink-0 overflow-hidden bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex flex-1 items-center gap-2.5 min-w-0 overflow-hidden",
                    Children =
                    [
                        toggleSidebarBtn,
                        new Div
                        {
                            Class = "flex flex-1 flex-col min-w-0 overflow-hidden",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-1.5 text-xs text-muted min-w-0 overflow-hidden",
                                    Children =
                                    [
                                        workspaceCrumb,
                                        new Span { Class = "opacity-50 shrink-0", Children = [new UIText("/")] },
                                        UIText.Bind(() => _headerTrail.Value).WithClass("truncate"),
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex items-baseline gap-2.5 min-w-0 overflow-hidden",
                                    Children =
                                    [
                                        UIText.Bind(() => _headerTitle.Value).WithClass("text-[15px] font-semibold tracking-tight text-foreground truncate"),
                                        UIText.Bind(() => _headerMeta.Value).WithClass("hidden @[520px]:inline! text-xs text-muted tabular-nums shrink-0"),
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 shrink-0",
                    Children = [shortcutsBtn, newIssueBtn],
                },
            ],
        };
        header.Attributes["data-slot"] = "arc-kanban-header";

        // Filter toolbar leaf (search, priority, labels, clear, Group by)
        var filterBar = new FilterToolbarLeaf { Owner = this, Version = _toolbarVersion };

        // Inline quick-add composer leaf
        var composer = new QuickAddComposerLeaf { Owner = this, Version = _composerVersion };

        // Retained 60fps DrawingSurface rendering the entire board
        var boardSurface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full flex-1 select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Kanban board",
            OnPointerDown = _pointerDownDelegate,
            OnPointerMove = _pointerMoveDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnWheel = _wheelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        boardSurface.Attributes["data-slot"] = "arc-kanban-surface";

        // Isolated right Peek Details Panel leaf
        var peekDrawer = new PeekDrawerLeaf { Owner = this, Version = _peekVersion };

        // Isolated Keyboard Shortcuts modal leaf
        var shortcutsModal = new ShortcutsModalLeaf { Owner = this, Version = _shortcutsVersion };

        var boardRegion = new Div
        {
            Class = "relative flex flex-1 min-w-0 min-h-[560px] overflow-hidden bg-surface",
            Children = [boardSurface, shortcutsModal],
        };
        boardRegion.Attributes["data-slot"] = "arc-kanban-region";

        var mainColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 bg-surface overflow-hidden",
            Children = [header, filterBar, composer, boardRegion],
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

        var compactSidebarOverlay = new CompactSidebarOverlayLeaf { Owner = this, Version = _sidebarVersion };

        var root = new Div
        {
            Ref = _rootRef,
            Children = [sidebar, mainColumn, peekDrawer, compactSidebarOverlay, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-kanban-board",
            "@container relative flex w-full h-[760px] rounded-[16px] border border-border bg-surface text-foreground overflow-hidden shadow-resting",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Initialization & Filtering

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        var cols = Columns ?? DefaultColumns;
        var people = People ?? DefaultPeople;
        var projects = Projects ?? DefaultProjects;
        var labels = Labels ?? DefaultLabels;

        _columnById.Clear();
        for (int i = 0; i < cols.Count; i++) _columnById[cols[i].Id] = cols[i];

        _personById.Clear();
        for (int i = 0; i < people.Count; i++) _personById[people[i].Id] = people[i];

        _projectById.Clear();
        for (int i = 0; i < projects.Count; i++) _projectById[projects[i].Id] = projects[i];

        _labelById.Clear();
        for (int i = 0; i < labels.Count; i++) _labelById[labels[i].Id] = labels[i];

        _cards = InitialCards is not null
            ? new List<KanbanCardItem>(InitialCards)
            : CreateDefaultCards();

        _activityByCard.Clear();
        SeedDefaultActivity();

        _activeView = string.IsNullOrEmpty(DefaultView) ? "p-checkout" : DefaultView;
        RecomputeVisibleCards();
        UpdateHeaderReadout(seed: true);
    }

    private void RecomputeVisibleCards()
    {
        _boardVersion++;
        string q = _searchQuery.Trim();
        bool hasQ = q.Length > 0;
        bool hasPrio = _priorityFilters.Count > 0;
        bool hasLbl = _labelFilters.Count > 0;

        var list = new List<KanbanCardItem>(_cards.Count);
        for (int i = 0; i < _cards.Count; i++)
        {
            var card = _cards[i];
            if (!MatchesActiveView(card, _activeView)) continue;
            if (hasQ && !card.Title.Contains(q, StringComparison.OrdinalIgnoreCase) && !card.Id.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (hasPrio && !_priorityFilters.Contains(card.Priority)) continue;
            if (hasLbl)
            {
                bool anyLabel = false;
                for (int l = 0; l < card.Labels.Count; l++)
                {
                    if (_labelFilters.Contains(card.Labels[l])) { anyLabel = true; break; }
                }
                if (!anyLabel) continue;
            }
            list.Add(card);
        }
        _visibleCards = list;
    }

    private bool MatchesActiveView(KanbanCardItem card, string viewId)
    {
        if (viewId.StartsWith("p-", StringComparison.Ordinal))
        {
            return string.Equals(card.ProjectId, viewId.Substring(2), StringComparison.Ordinal);
        }
        return viewId switch
        {
            "my" => string.Equals(card.AssigneeId, CurrentUserId, StringComparison.Ordinal),
            "high" => string.Equals(card.Priority, "urgent", StringComparison.Ordinal) || string.Equals(card.Priority, "high", StringComparison.Ordinal),
            "cycle" => !string.Equals(card.ColumnId, "backlog", StringComparison.Ordinal),
            _ => true, // "all"
        };
    }

    private void UpdateHeaderReadout(bool seed = false)
    {
        string trail;
        string title;
        if (_activeView.StartsWith("p-", StringComparison.Ordinal))
        {
            string pid = _activeView.Substring(2);
            trail = "Projects";
            title = _projectById.TryGetValue(pid, out var p) ? p.Name : "Project";
        }
        else
        {
            trail = "Views";
            title = _activeView switch
            {
                "my" => "My issues",
                "high" => "High priority",
                "cycle" => Cycle.Name,
                _ => "All issues",
            };
        }

        int points = 0;
        for (int i = 0; i < _visibleCards.Count; i++) points += _visibleCards[i].Points;
        string meta = string.Format(
            CultureInfo.InvariantCulture,
            "{0} {1} \u00b7 {2} pts",
            _visibleCards.Count,
            _visibleCards.Count == 1 ? "issue" : "issues",
            points);

        if (seed)
        {
            _headerTrail = new(trail);
            _headerTitle = new(title);
            _headerMeta = new(meta);
        }
        else
        {
            _headerTrail.Value = trail;
            _headerTitle.Value = title;
            _headerMeta.Value = meta;
        }
    }

    private KanbanProject? ResolveActiveProject()
    {
        if (_activeView.StartsWith("p-", StringComparison.Ordinal))
        {
            string pid = _activeView.Substring(2);
            if (_projectById.TryGetValue(pid, out var proj)) return proj;
        }
        var projects = Projects ?? DefaultProjects;
        return projects.Count > 0 ? projects[0] : null;
    }

    private void AppendActivity(string cardId, string kind, string text)
    {
        var list = (List<KanbanActivity>)GetCardActivity(cardId);
        list.Add(new KanbanActivity(
            Id: "act-" + (++_activitySeq).ToString(CultureInfo.InvariantCulture),
            PersonId: CurrentUserId,
            Kind: kind,
            Text: text,
            At: "Just now"));
    }

    private int CountOpenCards(Func<KanbanCardItem, bool> predicate)
    {
        int count = 0;
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (!string.Equals(c.ColumnId, "done", StringComparison.Ordinal) && predicate(c))
            {
                count++;
            }
        }
        return count;
    }

    private (int DoneCount, int TotalCount, int DonePoints, int TotalPoints, int DaysLeft, int DayIndex, int TotalDays) ComputeCycleStats()
    {
        int doneCount = 0, totalCount = 0, donePts = 0, totalPts = 0;
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (string.Equals(c.ColumnId, "backlog", StringComparison.Ordinal)) continue;
            totalCount++;
            totalPts += c.Points;
            if (string.Equals(c.ColumnId, "done", StringComparison.Ordinal))
            {
                doneCount++;
                donePts += c.Points;
            }
        }

        int? startOrd = ParseMonthDay(Cycle.Start);
        int? endOrd = ParseMonthDay(Cycle.End);
        int? todayOrd = ParseMonthDay(Cycle.Today);
        int totalDays = startOrd.HasValue && endOrd.HasValue ? Math.Max(1, endOrd.Value - startOrd.Value + 1) : 14;
        int dayIdx = startOrd.HasValue && todayOrd.HasValue ? Math.Clamp(todayOrd.Value - startOrd.Value + 1, 1, totalDays) : 4;
        int daysLeft = endOrd.HasValue && todayOrd.HasValue ? Math.Max(0, endOrd.Value - todayOrd.Value) : 10;
        return (doneCount, totalCount, donePts, totalPts, daysLeft, dayIdx, totalDays);
    }

    private void MoveCardInternal(string cardId, string targetColumnId, string? targetLaneKey, int targetIndex)
    {
        int curIdx = FindCardIndex(_cards, cardId);
        if (curIdx < 0) return;
        var card = _cards[curIdx];
        string oldCol = card.ColumnId;
        string oldAssignee = card.AssigneeId;
        string oldPriority = card.Priority;
        string oldProject = card.ProjectId;

        var updated = card with { ColumnId = targetColumnId };
        if (!string.IsNullOrEmpty(targetLaneKey))
        {
            updated = _groupBy switch
            {
                KanbanGroupBy.Assignee => updated with { AssigneeId = targetLaneKey },
                KanbanGroupBy.Priority => updated with { Priority = targetLaneKey },
                KanbanGroupBy.Project => updated with { ProjectId = targetLaneKey },
                _ => updated,
            };
        }

        _cards.RemoveAt(curIdx);

        // Find insertion slot in _cards matching the visible targetIndex inside (targetColumnId, targetLaneKey)
        int seenInCell = 0;
        int insertAt = _cards.Count;
        int lastCellMatch = -1;
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (!MatchesActiveView(c, _activeView)) continue;
            if (!string.Equals(c.ColumnId, targetColumnId, StringComparison.Ordinal)) continue;
            if (targetLaneKey is not null && !string.Equals(GetCardLaneKey(c), targetLaneKey, StringComparison.Ordinal)) continue;

            if (seenInCell == targetIndex)
            {
                insertAt = i;
                break;
            }
            seenInCell++;
            lastCellMatch = i;
        }
        if (insertAt == _cards.Count && lastCellMatch >= 0 && seenInCell <= targetIndex)
        {
            insertAt = lastCellMatch + 1;
        }

        _cards.Insert(insertAt, updated);

        if (!string.Equals(oldCol, updated.ColumnId, StringComparison.Ordinal))
        {
            string fromName = _columnById.TryGetValue(oldCol, out var fc) ? fc.Name : oldCol;
            string toName = _columnById.TryGetValue(updated.ColumnId, out var tc) ? tc.Name : updated.ColumnId;
            AppendActivity(cardId, "event", string.Concat("moved it from ", fromName, " to ", toName));
            _announcement.Value = string.Concat("Moved ", card.Id, " to ", toName);
        }
        if (!string.Equals(oldAssignee, updated.AssigneeId, StringComparison.Ordinal))
        {
            string who = _personById.TryGetValue(updated.AssigneeId, out var p) ? p.Name : updated.AssigneeId;
            AppendActivity(cardId, "event", "assigned it to " + who);
        }
        if (!string.Equals(oldPriority, updated.Priority, StringComparison.Ordinal))
        {
            AppendActivity(cardId, "event", "set priority to " + PriorityLabel(updated.Priority));
        }
        if (!string.Equals(oldProject, updated.ProjectId, StringComparison.Ordinal))
        {
            string pName = _projectById.TryGetValue(updated.ProjectId, out var pr) ? pr.Name : updated.ProjectId;
            AppendActivity(cardId, "event", "moved it to " + pName);
        }

        RecomputeVisibleCards();
        UpdateHeaderReadout();
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        if (string.Equals(_selectedCardId, cardId, StringComparison.Ordinal))
        {
            _peekVersion.Value = _peekVersion.Peek() + 1;
        }
        InvalidateSurfaceLayout();
        OnCardsChange?.Invoke(_cards);
    }

    // ----------------------------------------------------------------- Swimlane Helpers

    private void PopulateActiveLanes(List<LaneDescriptor> result)
    {
        result.Clear();
        if (_groupBy == KanbanGroupBy.None)
        {
            result.Add(new LaneDescriptor(null, "", null, null));
            return;
        }

        if (_groupBy == KanbanGroupBy.Priority)
        {
            for (int i = 0; i < s_priorities.Length; i++)
            {
                string pid = s_priorities[i].Id;
                int count = CountVisibleInLane(pid);
                if (count > 0 || (_activeDrag is not null && string.Equals(_activeDrag.TargetLaneKey, pid, StringComparison.Ordinal)))
                {
                    result.Add(new LaneDescriptor(pid, s_priorities[i].Label, "priority", pid));
                }
            }
        }
        else if (_groupBy == KanbanGroupBy.Assignee)
        {
            var people = People ?? DefaultPeople;
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                int count = CountVisibleInLane(p.Id);
                if (count > 0 || string.Equals(p.Id, CurrentUserId, StringComparison.Ordinal) || (_activeDrag is not null && string.Equals(_activeDrag.TargetLaneKey, p.Id, StringComparison.Ordinal)))
                {
                    result.Add(new LaneDescriptor(p.Id, p.Name, "assignee", p.Id));
                }
            }
        }
        else if (_groupBy == KanbanGroupBy.Project)
        {
            var projects = Projects ?? DefaultProjects;
            for (int i = 0; i < projects.Count; i++)
            {
                var pr = projects[i];
                int count = CountVisibleInLane(pr.Id);
                if (count > 0 || (_activeDrag is not null && string.Equals(_activeDrag.TargetLaneKey, pr.Id, StringComparison.Ordinal)))
                {
                    result.Add(new LaneDescriptor(pr.Id, pr.Name, "project", pr.Tone));
                }
            }
        }

        if (result.Count == 0)
        {
            result.Add(new LaneDescriptor(null, "", null, null));
        }
    }

    private int CountVisibleInLane(string laneKey)
    {
        int count = 0;
        for (int i = 0; i < _visibleCards.Count; i++)
        {
            if (string.Equals(GetCardLaneKey(_visibleCards[i]), laneKey, StringComparison.Ordinal))
            {
                count++;
            }
        }
        return count;
    }

    private string? GetCardLaneKey(KanbanCardItem card) => _groupBy switch
    {
        KanbanGroupBy.Priority => card.Priority,
        KanbanGroupBy.Assignee => card.AssigneeId,
        KanbanGroupBy.Project => card.ProjectId,
        _ => null,
    };

    // ----------------------------------------------------------------- 60Hz Zero-Rebuild Animation Loop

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

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        dt = Math.Clamp(dt, 1.0 / 240.0, 0.05);

        FrameTickCount++;
        bool anyMoving = false;

        if (_activeDrag is { } drag)
        {
            // Decay tilt target toward 0 while pointer rests
            if (!drag.IsDropping)
            {
                drag.TargetTiltDeg *= Math.Exp(-14.0 * dt);
                if (Math.Abs(drag.TargetTiltDeg) < 0.05) drag.TargetTiltDeg = 0.0;
            }

            anyMoving |= StepSpring(ref drag.TiltDeg, ref drag.TiltVel, drag.TargetTiltDeg, dt, ArcMotionPresets.Snappy, 0.04, 0.2);
            anyMoving |= StepSpring(ref drag.Scale, ref drag.ScaleVel, drag.ScaleTarget, dt, ArcMotionPresets.Snappy, 0.001, 0.005);

            if (drag.IsDropping)
            {
                double x = drag.CurrentX;
                double y = drag.CurrentY;
                bool moveX = StepSpring(ref x, ref drag.VelX, drag.DropTargetX, dt, ArcMotionPresets.Responsive, 0.6, 14.0);
                bool moveY = StepSpring(ref y, ref drag.VelY, drag.DropTargetY, dt, ArcMotionPresets.Responsive, 0.6, 14.0);
                drag.CurrentX = (float)x;
                drag.CurrentY = (float)y;
                anyMoving |= moveX || moveY;

                if (!moveX && !moveY && Math.Abs(drag.TiltDeg) < 0.15 && Math.Abs(drag.Scale - 1.0) < 0.01)
                {
                    bool cancel = drag.CancelOnCommit;
                    CommitActiveDrag(cancel);
                    anyMoving = false;
                }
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

    // ----------------------------------------------------------------- Retained DrawingSurface Measure & Paint

    private Size MeasureBoard(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 940f;
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight >= 260f ? ctx.AvailableHeight : 600f;
        _lastSurfaceW = w;
        _lastSurfaceH = h;
        return new Size(w, h);
    }

    private float ComputeColumnWidth(float surfaceWidth, int colCount)
    {
        if (colCount <= 0) return 240f;
        float avail = surfaceWidth - BoardPadX * 2f - ColGap * (colCount - 1);
        float fitAll = avail / colCount;
        if (fitAll >= 224f)
        {
            return fitAll;
        }
        if (surfaceWidth >= 660f)
        {
            // Fit 3 full columns cleanly at 688px-880px with smooth horizontal scroll for additional columns
            int visibleCols = Math.Min(colCount, 3);
            float fit3 = (surfaceWidth - BoardPadX * 2f - ColGap * (visibleCols - 1)) / visibleCols;
            return Math.Clamp(fit3, 210f, 260f);
        }
        if (surfaceWidth >= 500f)
        {
            int visibleCols = Math.Min(colCount, 2);
            float fit2 = (surfaceWidth - BoardPadX * 2f - ColGap * (visibleCols - 1)) / visibleCols;
            return Math.Clamp(fit2, 224f, 280f);
        }
        return Math.Clamp(surfaceWidth - 64f, 236f, 300f);
    }

    private void PaintBoard(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 20f || h <= 20f) return;

        _lastSurfaceW = w;
        _lastSurfaceH = h;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureTextEngine(engine);
        EnsureAvatarPalettes(isDark);

        var cols = Columns ?? DefaultColumns;
        int colCount = cols.Count;
        if (colCount == 0) return;

        float colW = ComputeColumnWidth(w, colCount);
        float totalBoardW = BoardPadX * 2f + colCount * colW + (colCount - 1) * ColGap;
        _maxScrollX = MathF.Max(0f, totalBoardW - w);
        _scrollX = Math.Clamp(_scrollX, 0f, _maxScrollX);

        // Colors matching official CSS color-mix in oklab
        Color colBg = isDark
            ? ArcColor.LerpOklab(tokens.Surface, tokens.Foreground, 0.028)
            : ArcColor.LerpOklab(tokens.Surface, tokens.Foreground, 0.035);
        Color cardBg = isDark
            ? ArcColor.LerpOklab(tokens.Surface, tokens.Foreground, 0.058)
            : tokens.Surface;
        Color cardBorder = isDark
            ? ArcColor.LerpOklab(tokens.Surface, tokens.Foreground, 0.11)
            : tokens.Border;
        Color cardSelectedBg = ArcColor.LerpOklab(cardBg, tokens.Accent, isDark ? 0.10 : 0.05);
        Color cardSelectedBorder = ArcColor.LerpOklab(cardBorder, tokens.Accent, 0.45);
        Color cardHoverBorder = tokens.BorderStrong;
        Color cardFloatingBorder = ArcColor.LerpOklab(cardBorder, tokens.Accent, 0.55);
        Color cardBadgeBg = ArcColor.LerpOklab(cardBg, tokens.Foreground, isDark ? 0.07 : 0.05);
        Color cardSelectedBadgeBg = ArcColor.LerpOklab(cardSelectedBg, tokens.Foreground, isDark ? 0.07 : 0.05);
        Color wellOverBg = ArcColor.LerpOklab(colBg, tokens.Danger, isDark ? 0.10 : 0.055);
        Color wellOverBorder = ArcColor.WithOpacity(tokens.Danger, isDark ? 0.40 : 0.32);
        Color wellTargetBg = ArcColor.LerpOklab(colBg, tokens.Accent, isDark ? 0.10 : 0.05);
        Color wellTargetBorder = ArcColor.WithOpacity(tokens.Accent, 0.45);

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);
        var paintDanger = new Paint(tokens.Danger);
        var paintWarning = new Paint(tokens.Warning);
        var paintSuccess = new Paint(tokens.Success);

        bool showProjectDot = !_activeView.StartsWith("p-", StringComparison.Ordinal);

        // Fast path during 60–120Hz active card drag: replay cached static board DisplayList (1 op!) + floating card only!
        KanbanCardItem? draggedCardModel = null;
        if (_activeDrag is not null)
        {
            int dIdx = FindCardIndex(_cards, _activeDrag.CardId);
            if (dIdx >= 0) draggedCardModel = _cards[dIdx];
        }
        else
        {
            _cachedDragBoard = null;
        }

        if (_activeDrag is { } activeDrag && draggedCardModel is not null)
        {
            var dragKey = new DragBoardCacheKey(
                (int)MathF.Round(w * 10f),
                (int)MathF.Round(h * 10f),
                (int)MathF.Round(_scrollX * 10f),
                (int)MathF.Round(_scrollY * 10f),
                isDark,
                _boardVersion,
                _activeView,
                _groupBy,
                _selectedCardId,
                activeDrag.CardId,
                activeDrag.TargetColumnId,
                activeDrag.TargetLaneKey,
                activeDrag.TargetIndex,
                activeDrag.IsDropping,
                (int)MathF.Round(activeDrag.CardHeight * 10f));

            if (_cachedDragBoard is not null && _dragBoardKey == dragKey)
            {
                dc.Save();
                dc.Translate(bounds.Left, bounds.Top);
                dc.DrawDisplayList(_cachedDragBoard);
                dc.Restore();

                PaintFloatingDraggedCard(
                    dc, engine, tokens, isDark, bounds, activeDrag, draggedCardModel, showProjectDot,
                    cardBg, cardBorder, cardSelectedBg, cardSelectedBorder, cardHoverBorder, cardFloatingBorder, cardBadgeBg,
                    paintFg, paintSec, paintMuted, paintDanger, paintWarning, paintSuccess);
                return;
            }

            _dragBoardCacheDc.Reset(4096);
            RecordStaticBoard(
                _dragBoardCacheDc, engine, tokens, isDark, new Rect(0f, 0f, w, h), cols, colCount, colW, showProjectDot,
                colBg, cardBg, cardBorder, cardSelectedBg, cardSelectedBorder, cardHoverBorder, cardFloatingBorder,
                cardBadgeBg, cardSelectedBadgeBg, wellOverBg, wellOverBorder, wellTargetBg, wellTargetBorder,
                paintFg, paintSec, paintMuted, paintDanger, paintWarning, paintSuccess);
            _cachedDragBoard = _dragBoardCacheDc.Finish();
            _dragBoardKey = dragKey;

            dc.Save();
            dc.Translate(bounds.Left, bounds.Top);
            dc.DrawDisplayList(_cachedDragBoard);
            dc.Restore();

            PaintFloatingDraggedCard(
                dc, engine, tokens, isDark, bounds, activeDrag, draggedCardModel, showProjectDot,
                cardBg, cardBorder, cardSelectedBg, cardSelectedBorder, cardHoverBorder, cardFloatingBorder, cardBadgeBg,
                paintFg, paintSec, paintMuted, paintDanger, paintWarning, paintSuccess);
            return;
        }

        RecordStaticBoard(
            dc, engine, tokens, isDark, bounds, cols, colCount, colW, showProjectDot,
            colBg, cardBg, cardBorder, cardSelectedBg, cardSelectedBorder, cardHoverBorder, cardFloatingBorder,
            cardBadgeBg, cardSelectedBadgeBg, wellOverBg, wellOverBorder, wellTargetBg, wellTargetBorder,
            paintFg, paintSec, paintMuted, paintDanger, paintWarning, paintSuccess);
    }

    private void RecordStaticBoard(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds,
        IReadOnlyList<KanbanColumn> cols,
        int colCount,
        float colW,
        bool showProjectDot,
        Color colBg,
        Color cardBg,
        Color cardBorder,
        Color cardSelectedBg,
        Color cardSelectedBorder,
        Color cardHoverBorder,
        Color cardFloatingBorder,
        Color cardBadgeBg,
        Color cardSelectedBadgeBg,
        Color wellOverBg,
        Color wellOverBorder,
        Color wellTargetBg,
        Color wellTargetBorder,
        Paint paintFg,
        Paint paintSec,
        Paint paintMuted,
        Paint paintDanger,
        Paint paintWarning,
        Paint paintSuccess)
    {
        float w = bounds.Width;
        float h = bounds.Height;

        // Compute live column counts (reusing scratch dictionary — 0 allocations)
        var colCounts = _colCountsScratch;
        colCounts.Clear();
        for (int c = 0; c < colCount; c++) colCounts[cols[c].Id] = 0;
        for (int i = 0; i < _visibleCards.Count; i++)
        {
            var card = _visibleCards[i];
            string effectiveCol = (_activeDrag is not null && string.Equals(card.Id, _activeDrag.CardId, StringComparison.Ordinal))
                ? _activeDrag.TargetColumnId
                : card.ColumnId;
            if (colCounts.TryGetValue(effectiveCol, out int cur))
            {
                colCounts[effectiveCol] = cur + 1;
            }
        }

        // Rebuild layout hit-test caches in surface-local coords
        _columnAddRects.Clear();
        _columnWellRects.Clear();
        _cellLayouts.Clear();
        _cardLayouts.Clear();
        _hasEmptyClearBtn = false;

        PopulateActiveLanes(_lanesScratch);
        var lanes = _lanesScratch;

        // Pre-measure every visible card height ONCE into reusable scratch array
        float cardMeasureW = colW - WellPad * 2f;
        if (_cardHeightsScratch.Length < _visibleCards.Count)
        {
            _cardHeightsScratch = new float[Math.Max(_visibleCards.Count, _cardHeightsScratch.Length * 2)];
        }
        for (int i = 0; i < _visibleCards.Count; i++)
        {
            _cardHeightsScratch[i] = MeasureCardHeight(engine, _visibleCards[i], cardMeasureW);
        }

        // Pre-compute content height & lane heights so vertical scroll works smoothly
        float contentStartY = BoardPadTop + ColHeadH + ColHeadGap;
        if (_laneHeightsScratch.Length < lanes.Count)
        {
            _laneHeightsScratch = new float[Math.Max(lanes.Count, _laneHeightsScratch.Length * 2)];
        }
        float[] laneHeights = _laneHeightsScratch;
        float totalContentH = contentStartY + BoardPadBottom;

        for (int l = 0; l < lanes.Count; l++)
        {
            var lane = lanes[l];
            float maxWellH = MinWellH;
            for (int c = 0; c < colCount; c++)
            {
                float cellH = WellPad * 2f;
                int cardInCell = 0;
                for (int i = 0; i < _visibleCards.Count; i++)
                {
                    var card = _visibleCards[i];
                    if (_activeDrag is not null && string.Equals(card.Id, _activeDrag.CardId, StringComparison.Ordinal)) continue;
                    if (!string.Equals(card.ColumnId, cols[c].Id, StringComparison.Ordinal)) continue;
                    if (lane.Key is not null && !string.Equals(GetCardLaneKey(card), lane.Key, StringComparison.Ordinal)) continue;

                    if (cardInCell > 0) cellH += CardGap;
                    cellH += _cardHeightsScratch[i];
                    cardInCell++;
                }
                if (_activeDrag is not null
                    && string.Equals(_activeDrag.TargetColumnId, cols[c].Id, StringComparison.Ordinal)
                    && string.Equals(_activeDrag.TargetLaneKey, lane.Key, StringComparison.Ordinal))
                {
                    if (cardInCell > 0) cellH += CardGap;
                    cellH += _activeDrag.CardHeight;
                }
                if (cellH > maxWellH) maxWellH = cellH;
            }

            if (_groupBy == KanbanGroupBy.None)
            {
                float availWellH = h - contentStartY - BoardPadBottom;
                if (availWellH > maxWellH) maxWellH = availWellH;
            }

            laneHeights[l] = maxWellH;
            if (l > 0) totalContentH += LaneGap;
            if (lane.Key is not null) totalContentH += LaneHeadH + 4f;
            totalContentH += maxWellH;
        }

        _maxScrollY = MathF.Max(0f, totalContentH - h);
        _scrollY = Math.Clamp(_scrollY, 0f, _maxScrollY);

        // 1. Paint scrollable lanes + column wells + cards (clipped below sticky column headers)
        float bodyClipTop = bounds.Top + BoardPadTop + ColHeadH;
        dc.Save();
        dc.ClipRect(new Rect(bounds.Left, bodyClipTop, w, MathF.Max(0f, h - (BoardPadTop + ColHeadH))), antiAlias: false);

        float curLocalY = contentStartY - _scrollY;

        for (int l = 0; l < lanes.Count; l++)
        {
            var lane = lanes[l];
            if (l > 0) curLocalY += LaneGap;

            // Optional swimlane header row
            if (lane.Key is not null)
            {
                PaintLaneHeader(dc, engine, tokens, isDark, lane, bounds.Left + BoardPadX, bounds.Top + curLocalY, paintFg, paintMuted);
                curLocalY += LaneHeadH + 4f;
            }

            float wellH = laneHeights[l];

            for (int c = 0; c < colCount; c++)
            {
                var col = cols[c];
                float colLocalX = BoardPadX + c * (colW + ColGap) - _scrollX;
                float drawX = bounds.Left + colLocalX;
                float drawY = bounds.Top + curLocalY;

                int countInCol = colCounts[col.Id];
                bool isOverWip = col.WipLimit.HasValue && countInCol > col.WipLimit.Value;
                bool isDropTarget = _activeDrag is not null
                    && !_activeDrag.IsDropping
                    && string.Equals(_activeDrag.TargetColumnId, col.Id, StringComparison.Ordinal)
                    && string.Equals(_activeDrag.TargetLaneKey, lane.Key, StringComparison.Ordinal);

                var wellLocalRect = new Rect(colLocalX, curLocalY, colW, wellH);
                _cellLayouts.Add(new CellLayout(col.Id, lane.Key, wellLocalRect));
                if (l == 0)
                {
                    _columnWellRects.Add(new ColumnWellHit(col.Id, wellLocalRect));
                }

                // Skip off-screen columns horizontally
                if (drawX + colW < bounds.Left - 8f || drawX > bounds.Right + 8f) continue;

                var wellDrawRect = new Rect(drawX, drawY, colW, wellH);
                var wellRr = new RoundRect(wellDrawRect, 12f);
                Color fill = isDropTarget ? wellTargetBg : isOverWip ? wellOverBg : colBg;
                dc.FillRoundRect(wellRr, fill);

                if (isDropTarget)
                {
                    dc.StrokeRoundRect(wellRr, wellTargetBorder, s_stroke15);
                }
                else if (isOverWip)
                {
                    dc.StrokeRoundRect(wellRr, wellOverBorder, s_stroke1);
                }

                // Gather visible non-dragged cards for this cell
                float cardW = colW - WellPad * 2f;
                float cardLocalX = colLocalX + WellPad;
                float cardLocalY = curLocalY + WellPad;

                int placeholderSlot = (_activeDrag is not null
                    && string.Equals(_activeDrag.TargetColumnId, col.Id, StringComparison.Ordinal)
                    && string.Equals(_activeDrag.TargetLaneKey, lane.Key, StringComparison.Ordinal))
                    ? _activeDrag.TargetIndex
                    : -1;

                int cellIdx = 0;
                for (int i = 0; i < _visibleCards.Count; i++)
                {
                    var card = _visibleCards[i];
                    if (_activeDrag is not null && string.Equals(card.Id, _activeDrag.CardId, StringComparison.Ordinal)) continue;
                    if (!string.Equals(card.ColumnId, col.Id, StringComparison.Ordinal)) continue;
                    if (lane.Key is not null && !string.Equals(GetCardLaneKey(card), lane.Key, StringComparison.Ordinal)) continue;

                    if (placeholderSlot == cellIdx && _activeDrag is not null)
                    {
                        var phLocal = new Rect(cardLocalX, cardLocalY, cardW, _activeDrag.CardHeight);
                        _activeDrag.LastPlaceholderRect = phLocal;
                        PaintDropPlaceholder(dc, engine, tokens, new Rect(bounds.Left + phLocal.X, bounds.Top + phLocal.Y, phLocal.Width, phLocal.Height), isOverWip, col.WipLimit, paintWarning);
                        cardLocalY += _activeDrag.CardHeight + CardGap;
                    }

                    float cardH = _cardHeightsScratch[i];
                    var cardLocalRect = new Rect(cardLocalX, cardLocalY, cardW, cardH);
                    _cardLayouts.Add(new CardLayout(card.Id, col.Id, lane.Key, cellIdx, cardLocalRect));

                    // Cull vertically off-screen cards
                    if (bounds.Top + cardLocalY + cardH >= bodyClipTop - 8f && bounds.Top + cardLocalY <= bounds.Bottom + 8f)
                    {
                        bool isSelected = string.Equals(_selectedCardId, card.Id, StringComparison.Ordinal);
                        bool isHovered = _activeDrag is null && string.Equals(_hoveredCardId, card.Id, StringComparison.Ordinal);
                        bool isFocused = _surfaceFocused && string.Equals(_focusedCardId, card.Id, StringComparison.Ordinal)
                            && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard;

                        PaintCard(
                            dc, engine, tokens, isDark, card,
                            new Rect(bounds.Left + cardLocalX, bounds.Top + cardLocalY, cardW, cardH),
                            showProjectDot, isSelected, isHovered, isFocused, isFloating: false,
                            cardBg, cardBorder, cardSelectedBg, cardSelectedBorder, cardHoverBorder, cardFloatingBorder,
                            isSelected ? cardSelectedBadgeBg : cardBadgeBg,
                            paintFg, paintSec, paintMuted, paintDanger, paintWarning, paintSuccess);
                    }

                    cardLocalY += cardH + CardGap;
                    cellIdx++;
                }

                // Trailing placeholder when targetIndex >= cellIdx
                if (placeholderSlot >= cellIdx && _activeDrag is not null)
                {
                    var phLocal = new Rect(cardLocalX, cardLocalY, cardW, _activeDrag.CardHeight);
                    _activeDrag.LastPlaceholderRect = phLocal;
                    PaintDropPlaceholder(dc, engine, tokens, new Rect(bounds.Left + phLocal.X, bounds.Top + phLocal.Y, phLocal.Width, phLocal.Height), isOverWip, col.WipLimit, paintWarning);
                }
            }

            curLocalY += wellH;
        }

        dc.Restore();

        // 2. Paint sticky top Column Headers Row (always crisp on top of scrolled cards!)
        dc.FillRect(new Rect(bounds.Left, bounds.Top, w, BoardPadTop + ColHeadH), tokens.Surface);
        for (int c = 0; c < colCount; c++)
        {
            var col = cols[c];
            float colLocalX = BoardPadX + c * (colW + ColGap) - _scrollX;
            float drawX = bounds.Left + colLocalX;
            float drawY = bounds.Top + BoardPadTop;

            var addLocalRect = new Rect(colLocalX + colW - 26f, BoardPadTop + (ColHeadH - 24f) * 0.5f, 24f, 24f);
            _columnAddRects.Add(new ColumnAddHit(col.Id, addLocalRect));

            if (drawX + colW < bounds.Left - 8f || drawX > bounds.Right + 8f) continue;

            int countInCol = colCounts[col.Id];
            bool isOverWip = col.WipLimit.HasValue && countInCol > col.WipLimit.Value;
            bool isAtWip = col.WipLimit.HasValue && countInCol == col.WipLimit.Value;

            float cy = drawY + ColHeadH * 0.5f;
            float x = drawX + 6f;

            // Status icon
            PaintStatusIcon(dc, tokens, isDark, col.Kind, x + 7f, cy);
            x += 20f;

            // Column title
            var nameLayout = GetCachedText(engine, col.Name, 13f, FontWeight.SemiBold, MathF.Max(60f, colW - 110f), 1, tabular: false);
            nameLayout.Paint(dc, new Point(x, cy - nameLayout.Height * 0.5f), paintFg);
            x += nameLayout.Width + 7f;

            // Count + WIP limit
            string countText = col.WipLimit.HasValue
                ? string.Concat(IntStr(countInCol), "/", IntStr(col.WipLimit.Value))
                : IntStr(countInCol);
            var countLayout = GetCachedText(engine, countText, 12f, isOverWip ? FontWeight.SemiBold : FontWeight.Medium, 48f, 1, tabular: true);
            Paint countPaint = isOverWip ? paintDanger : isAtWip ? paintWarning : paintMuted;
            countLayout.Paint(dc, new Point(x, cy - countLayout.Height * 0.5f), countPaint);
            x += countLayout.Width + 6f;

            // Over-WIP badge pill
            if (isOverWip && x + 62f < drawX + colW - 28f)
            {
                var overLayout = GetCachedText(engine, "Over WIP", 10.5f, FontWeight.SemiBold, 60f, 1, tabular: false);
                float pillW = overLayout.Width + 10f;
                float pillH = 18f;
                var pillRect = new Rect(x, cy - pillH * 0.5f, pillW, pillH);
                dc.FillRoundRect(new RoundRect(pillRect, 9f), tokens.DangerSubtle);
                overLayout.Paint(dc, new Point(pillRect.X + 5f, cy - overLayout.Height * 0.5f), paintDanger);
            }

            // Quick-add '+' button
            var addDrawRect = new Rect(bounds.Left + addLocalRect.X, bounds.Top + addLocalRect.Y, addLocalRect.Width, addLocalRect.Height);
            bool addHovered = string.Equals(_hoveredAddColId, col.Id, StringComparison.Ordinal);
            if (addHovered)
            {
                dc.FillRoundRect(new RoundRect(addDrawRect, 6f), tokens.SurfaceMuted);
            }
            Color plusColor = addHovered ? tokens.Foreground : tokens.TextMuted;
            float px = addDrawRect.Center.X;
            float py = addDrawRect.Center.Y;
            Span<LineSegment> plusLines =
            [
                new LineSegment(new Point(px - 4.5f, py), new Point(px + 4.5f, py)),
                new LineSegment(new Point(px, py - 4.5f), new Point(px, py + 4.5f)),
            ];
            dc.DrawLines(plusLines, plusColor, s_stroke15);
        }

        // 3. Empty filtered state overlay
        if (_visibleCards.Count == 0 && HasActiveFilters)
        {
            PaintEmptyFilteredState(dc, engine, tokens, bounds, paintSec, paintFg);
        }

        // 4. Subtle scroll indicator bars when scrollable
        if (_maxScrollY > 1f)
        {
            float trackTop = bodyClipTop + 4f;
            float trackH = MathF.Max(20f, h - (BoardPadTop + ColHeadH) - 8f);
            float thumbH = MathF.Max(28f, trackH * (h / (h + _maxScrollY)));
            float thumbY = trackTop + (_scrollY / _maxScrollY) * (trackH - thumbH);
            dc.FillRoundRect(new RoundRect(new Rect(bounds.Right - 6f, thumbY, 3.5f, thumbH), 2f), ArcColor.WithOpacity(tokens.Foreground, 0.16));
        }
        if (_maxScrollX > 1f)
        {
            float trackW = MathF.Max(40f, w - 24f);
            float thumbW = MathF.Max(36f, trackW * (w / (w + _maxScrollX)));
            float thumbX = bounds.Left + 12f + (_scrollX / _maxScrollX) * (trackW - thumbW);
            dc.FillRoundRect(new RoundRect(new Rect(thumbX, bounds.Bottom - 6f, thumbW, 3.5f), 2f), ArcColor.WithOpacity(tokens.Foreground, 0.16));
        }
    }

    private void PaintFloatingDraggedCard(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds,
        ActiveDrag drag,
        KanbanCardItem draggedCardModel,
        bool showProjectDot,
        Color cardBg,
        Color cardBorder,
        Color cardSelectedBg,
        Color cardSelectedBorder,
        Color cardHoverBorder,
        Color cardFloatingBorder,
        Color cardBadgeBg,
        Paint paintFg,
        Paint paintSec,
        Paint paintMuted,
        Paint paintDanger,
        Paint paintWarning,
        Paint paintSuccess)
    {
        float ox = bounds.Left + drag.CurrentX;
        float oy = bounds.Top + drag.CurrentY;
        float ow = drag.CardWidth;
        float oh = drag.CardHeight;
        var floatRect = new Rect(ox, oy, ow, oh);
        float cx = floatRect.Center.X;
        float cy = floatRect.Center.Y;
        float rad = (float)(drag.TiltDeg * Math.PI / 180.0);
        float sc = (float)drag.Scale;

        dc.Save();
        if (MathF.Abs(rad) > 0.0005f || MathF.Abs(sc - 1f) > 0.0005f)
        {
            dc.Translate(cx, cy);
            var transform = Matrix3x2.CreateRotation(rad) * Matrix3x2.CreateScale(sc);
            dc.Transform(in transform);
            dc.Translate(-cx, -cy);
        }

        // Multi-pass soft elevation shadow (no FBO/PushLayer needed!)
        if (!drag.IsDropping)
        {
            dc.FillRoundRect(new RoundRect(new Rect(ox - 2f, oy + 10f, ow + 4f, oh + 2f), 12f), ArcColor.WithOpacity(Color.Black, isDark ? 0.34 : 0.10));
            dc.FillRoundRect(new RoundRect(new Rect(ox - 1f, oy + 4f, ow + 2f, oh + 1f), 11f), ArcColor.WithOpacity(Color.Black, isDark ? 0.24 : 0.07));
        }

        PaintCard(
            dc, engine, tokens, isDark, draggedCardModel,
            floatRect, showProjectDot,
            isSelected: false, isHovered: false, isFocused: false, isFloating: !drag.IsDropping,
            cardBg, cardBorder, cardSelectedBg, cardSelectedBorder, cardHoverBorder, cardFloatingBorder,
            cardBadgeBg,
            paintFg, paintSec, paintMuted, paintDanger, paintWarning, paintSuccess);

        dc.Restore();
    }

    private float MeasureCardHeight(TextEngine engine, KanbanCardItem card, float cardW)
    {
        float innerW = MathF.Max(80f, cardW - CardPadX * 2f);
        var titleLayout = GetCachedText(engine, card.Title, 13f, FontWeight.Medium, innerW, maxLines: 2, tabular: false, lineHeight: 1.35f);
        // Top row (20px) + gap (6px) + title height + gap (8px) + meta row (20px) + vertical padding (18px)
        return MathF.Ceiling(CardPadY * 2f + 20f + 6f + titleLayout.Height + 8f + 20f);
    }

    private void PaintCard(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        KanbanCardItem card,
        Rect rect,
        bool showProjectDot,
        bool isSelected,
        bool isHovered,
        bool isFocused,
        bool isFloating,
        Color cardBg,
        Color cardBorder,
        Color cardSelectedBg,
        Color cardSelectedBorder,
        Color cardHoverBorder,
        Color cardFloatingBorder,
        Color badgeBg,
        Paint paintFg,
        Paint paintSec,
        Paint paintMuted,
        Paint paintDanger,
        Paint paintWarning,
        Paint paintSuccess)
    {
        var rr = new RoundRect(rect, 10f);

        // Resting shadow
        if (!isFloating)
        {
            dc.FillRoundRect(
                new RoundRect(new Rect(rect.X, rect.Y + 1f, rect.Width, rect.Height), 10f),
                ArcColor.WithOpacity(Color.Black, isDark ? 0.22 : 0.045));
        }

        Color fill = isSelected ? cardSelectedBg : cardBg;
        Color border = isFloating
            ? cardFloatingBorder
            : isSelected
                ? cardSelectedBorder
                : isHovered
                    ? cardHoverBorder
                    : cardBorder;

        dc.FillRoundRect(rr, fill);
        dc.StrokeRoundRect(rr, border, isFloating ? s_stroke15 : s_stroke1);

        if (isFocused)
        {
            dc.StrokeRoundRect(new RoundRect(rect.Inflate(-1f), 9f), tokens.FocusRing, s_focusStroke);
        }

        float left = rect.X + CardPadX;
        float right = rect.Right - CardPadX;
        float innerW = MathF.Max(60f, right - left);
        float y = rect.Y + CardPadY;

        // ---- 1. Top Row: [Project Dot] [Issue ID] [PR / Figma link] ... [Avatar] ----
        float topCy = y + 10f;
        float x = left;

        if (showProjectDot && _projectById.TryGetValue(card.ProjectId, out var proj))
        {
            dc.FillCircle(new Point(x + 3.5f, topCy), 3.5f, ResolveToneColor(proj.Tone, isDark));
            x += 12f;
        }

        var idLayout = GetCachedText(engine, card.Id, 11.5f, FontWeight.Normal, 80f, 1, tabular: true);
        idLayout.Paint(dc, new Point(x, topCy - idLayout.Height * 0.5f), paintMuted);
        x += idLayout.Width + 8f;

        // Optional GitHub PR badge & Figma dot mark
        if (card.Links is { Count: > 0 })
        {
            KanbanLink? gh = null;
            bool hasFigma = false;
            for (int i = 0; i < card.Links.Count; i++)
            {
                if (gh is null && string.Equals(card.Links[i].Kind, "github", StringComparison.Ordinal)) gh = card.Links[i];
                if (string.Equals(card.Links[i].Kind, "figma", StringComparison.Ordinal)) hasFigma = true;
            }
            if (gh is not null && x + 52f < right - 24f)
            {
                if (!_prNumCache.TryGetValue(gh.Title, out string? prNum))
                {
                    int sp = gh.Title.IndexOf(' ');
                    prNum = sp > 0 ? gh.Title.Substring(0, sp) : gh.Title;
                    _prNumCache[gh.Title] = prNum;
                }
                Color prColor = gh.State switch
                {
                    "open" => ResolveToneColor("green", isDark),
                    "merged" => ResolveToneColor("violet", isDark),
                    _ => tokens.TextMuted,
                };
                dc.FillCircle(new Point(x + 3.5f, topCy), 3f, prColor);
                var prLayout = GetCachedText(engine, prNum, 11f, FontWeight.Normal, 54f, 1, tabular: true);
                prLayout.Paint(dc, new Point(x + 9f, topCy - prLayout.Height * 0.5f), paintSec);
                x += 9f + prLayout.Width + 6f;
            }
            if (hasFigma && x + 12f < right - 24f)
            {
                // Tiny colorful 4-dot Figma emblem
                dc.FillCircle(new Point(x + 2.5f, topCy - 2.5f), 2f, s_figmaRed);
                dc.FillCircle(new Point(x + 6.5f, topCy - 2.5f), 2f, s_figmaCoral);
                dc.FillCircle(new Point(x + 2.5f, topCy + 1.5f), 2f, s_figmaPurple);
                dc.FillCircle(new Point(x + 6.5f, topCy + 1.5f), 2f, s_figmaBlue);
            }
        }

        // Right-aligned 20px deterministic OKLCH assignee avatar
        if (_personById.TryGetValue(card.AssigneeId, out var person))
        {
            PaintMiniAvatar(dc, engine, person.Id, person.Name, right - 10f, topCy, radius: 10f);
        }

        y += 20f + 6f;

        // ---- 2. Title (2-line clamp) ----
        var titleLayout = GetCachedText(engine, card.Title, 13f, FontWeight.Medium, innerW, maxLines: 2, tabular: false, lineHeight: 1.35f);
        titleLayout.Paint(dc, new Point(left, y), paintFg);
        y += titleLayout.Height + 8f;

        // ---- 3. Meta Footer Row: [Priority] [Labels] ... [Subtask Ring] [Comments] [Due] ----
        float metaCy = y + 10f;
        float statRight = right;

        // Right-aligned stats (painted right-to-left)
        if (!string.IsNullOrEmpty(card.Due))
        {
            string? dueState = ResolveDueState(card.Due, card.ColumnId);
            Paint duePaint = dueState == "overdue" ? paintDanger : dueState == "soon" ? paintWarning : paintMuted;
            var dueLayout = GetCachedText(engine, card.Due, 11f, FontWeight.Normal, 64f, 1, tabular: true);
            statRight -= dueLayout.Width;
            dueLayout.Paint(dc, new Point(statRight, metaCy - dueLayout.Height * 0.5f), duePaint);
            statRight -= 8f;
        }

        if (card.CommentCount > 0)
        {
            string cText = IntStr(card.CommentCount);
            var cLayout = GetCachedText(engine, cText, 11f, FontWeight.Normal, 28f, 1, tabular: true);
            statRight -= cLayout.Width;
            cLayout.Paint(dc, new Point(statRight, metaCy - cLayout.Height * 0.5f), paintMuted);
            // Tiny comment bubble icon
            statRight -= 13f;
            var bubbleRr = new RoundRect(new Rect(statRight, metaCy - 4.5f, 10f, 8f), 2.5f);
            dc.StrokeRoundRect(bubbleRr, tokens.TextMuted, s_stroke125);
            statRight -= 7f;
        }

        if (card.Subtasks is { Count: > 0 } subs)
        {
            int done = 0;
            for (int i = 0; i < subs.Count; i++) if (subs[i].Done) done++;
            bool complete = done == subs.Count;
            string subText = string.Concat(IntStr(done), "/", IntStr(subs.Count));
            var subLayout = GetCachedText(engine, subText, 11f, FontWeight.Normal, 36f, 1, tabular: true);
            statRight -= subLayout.Width;
            subLayout.Paint(dc, new Point(statRight, metaCy - subLayout.Height * 0.5f), complete ? paintSuccess : paintMuted);
            statRight -= 15f;
            PaintSubtaskRing(dc, tokens, statRight + 6f, metaCy, done, subs.Count);
            statRight -= 7f;
        }

        // Left: Priority icon + Label badges (fitting before statRight)
        float mx = left;
        PaintPriorityIcon(dc, tokens, isDark, card.Priority, mx + 7f, metaCy);
        mx += 19f;

        int shownLabels = 0;
        for (int i = 0; i < card.Labels.Count && shownLabels < 2; i++)
        {
            string lid = card.Labels[i];
            string lName = _labelById.TryGetValue(lid, out var lbl) ? lbl.Name : lid;
            string lTone = lbl?.Tone ?? "sky";
            var lblLayout = GetCachedText(engine, lName, 10.5f, FontWeight.Medium, 88f, 1, tabular: false);
            float pillW = 14f + lblLayout.Width + 6f;
            if (mx + pillW > statRight - 2f && shownLabels > 0) break;
            if (mx + pillW > statRight - 2f && shownLabels == 0 && statRight - mx < 40f) break;

            var pillRect = new Rect(mx, metaCy - 9f, MathF.Min(pillW, MathF.Max(28f, statRight - mx)), 18f);
            dc.FillRoundRect(new RoundRect(pillRect, 9f), badgeBg);
            dc.FillCircle(new Point(pillRect.X + 7.5f, metaCy), 2.5f, ResolveToneColor(lTone, isDark));
            if (pillRect.Width >= 26f)
            {
                dc.Save();
                dc.ClipRect(new Rect(pillRect.X + 12f, pillRect.Y, pillRect.Width - 15f, pillRect.Height), antiAlias: false);
                lblLayout.Paint(dc, new Point(pillRect.X + 13f, metaCy - lblLayout.Height * 0.5f), paintSec);
                dc.Restore();
            }
            mx += pillRect.Width + 5f;
            shownLabels++;
        }
    }

    private void PaintLaneHeader(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        LaneDescriptor lane,
        float x,
        float y,
        Paint paintFg,
        Paint paintMuted)
    {
        float cy = y + LaneHeadH * 0.5f;
        float curX = x + 4f;

        if (lane.Kind == "assignee" && lane.Key is not null)
        {
            PaintMiniAvatar(dc, engine, lane.Key, lane.Title, curX + 10f, cy, radius: 10f);
            curX += 26f;
        }
        else if (lane.Kind == "priority" && lane.ToneOrId is not null)
        {
            PaintPriorityIcon(dc, tokens, isDark, lane.ToneOrId, curX + 7f, cy);
            curX += 20f;
        }
        else if (lane.Kind == "project" && lane.ToneOrId is not null)
        {
            dc.FillCircle(new Point(curX + 5f, cy), 4.5f, ResolveToneColor(lane.ToneOrId, isDark));
            curX += 16f;
        }

        var titleLayout = GetCachedText(engine, lane.Title, 13f, FontWeight.SemiBold, 220f, 1, tabular: false);
        titleLayout.Paint(dc, new Point(curX, cy - titleLayout.Height * 0.5f), paintFg);
        curX += titleLayout.Width + 8f;

        int count = lane.Key is not null ? CountVisibleInLane(lane.Key) : _visibleCards.Count;
        var countLayout = GetCachedText(engine, IntStr(count), 12f, FontWeight.Normal, 40f, 1, tabular: true);
        countLayout.Paint(dc, new Point(curX, cy - countLayout.Height * 0.5f), paintMuted);
    }

    private void PaintDropPlaceholder(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        Rect rect,
        bool overWip,
        int? wipLimit,
        Paint paintWarning)
    {
        var rr = new RoundRect(rect, 10f);
        Color fill = overWip
            ? ArcColor.WithOpacity(tokens.Warning, 0.09)
            : tokens.AccentSubtle;
        Color stroke = overWip
            ? ArcColor.WithOpacity(tokens.Warning, 0.72)
            : ArcColor.WithOpacity(tokens.Accent, 0.58);

        dc.FillRoundRect(rr, fill);
        dc.StrokePath(VectorPath.FromRoundRect(rr), stroke, s_dashedPlaceholder);

        if (overWip && wipLimit.HasValue)
        {
            string note = "Over WIP limit of " + wipLimit.Value.ToString(CultureInfo.InvariantCulture);
            var noteLayout = GetCachedText(engine, note, 11.5f, FontWeight.Medium, MathF.Max(60f, rect.Width - 16f), 1, tabular: true);
            noteLayout.Paint(dc, new Point(rect.Center.X - noteLayout.Width * 0.5f, rect.Center.Y - noteLayout.Height * 0.5f), paintWarning);
        }
    }

    private void PaintEmptyFilteredState(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        Rect bounds,
        Paint paintSec,
        Paint paintFg)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y + 12f;

        var msg = GetCachedText(engine, "No issues match these filters", 14f, FontWeight.Medium, 280f, 1, tabular: false);
        msg.Paint(dc, new Point(cx - msg.Width * 0.5f, cy - 26f), paintSec);

        var btnTxt = GetCachedText(engine, "Clear filters", 12.5f, FontWeight.Medium, 120f, 1, tabular: false);
        float bw = btnTxt.Width + 24f;
        float bh = 30f;
        var btnDrawRect = new Rect(cx - bw * 0.5f, cy + 4f, bw, bh);
        _emptyClearBtnRect = new Rect(btnDrawRect.X - bounds.Left, btnDrawRect.Y - bounds.Top, bw, bh);
        _hasEmptyClearBtn = true;

        var rr = new RoundRect(btnDrawRect, 8f);
        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.BorderStrong, s_stroke1);
        btnTxt.Paint(dc, new Point(btnDrawRect.Center.X - btnTxt.Width * 0.5f, btnDrawRect.Center.Y - btnTxt.Height * 0.5f), paintFg);
    }

    private void PaintMiniAvatar(DrawingContext dc, TextEngine engine, string personId, string name, float cx, float cy, float radius)
    {
        if (!_avatarPalettes.TryGetValue(personId, out var pal))
        {
            pal = BuildAvatarPalette(name, _avatarPaletteDark);
            _avatarPalettes[personId] = pal;
        }
        dc.FillCircle(new Point(cx, cy), radius, pal.Bg);
        var initialsLayout = GetCachedText(engine, pal.Initials, radius <= 10f ? 8.5f : 10f, FontWeight.SemiBold, radius * 2f, 1, tabular: false);
        initialsLayout.Paint(dc, new Point(cx - initialsLayout.Width * 0.5f, cy - initialsLayout.Height * 0.5f), pal.FgPaint);
    }

    private static void PaintStatusIcon(DrawingContext dc, ArcDesignTokens tokens, bool isDark, string kind, float cx, float cy)
    {
        const float r = 5.5f;
        var circleRr = new RoundRect(new Rect(cx - r, cy - r, r * 2f, r * 2f), r);
        if (string.Equals(kind, "done", StringComparison.Ordinal))
        {
            Color green = ResolveToneColor("green", isDark);
            dc.FillCircle(new Point(cx, cy), r + 0.5f, green);
            dc.Save();
            dc.Translate(cx, cy);
            dc.StrokePath(s_doneCheckPath, tokens.Surface, s_stroke15);
            dc.Restore();
        }
        else if (string.Equals(kind, "backlog", StringComparison.Ordinal))
        {
            dc.Save();
            dc.Translate(cx, cy);
            dc.StrokePath(s_backlogCirclePath, tokens.TextMuted, s_dashedBacklog);
            dc.Restore();
        }
        else if (string.Equals(kind, "started", StringComparison.Ordinal))
        {
            Color amber = ResolveToneColor("amber", isDark);
            dc.StrokeRoundRect(circleRr, amber, s_stroke15);
            dc.Save();
            dc.Translate(cx, cy);
            dc.FillPath(s_startedPiePath, amber);
            dc.Restore();
        }
        else if (string.Equals(kind, "review", StringComparison.Ordinal))
        {
            Color sky = ResolveToneColor("sky", isDark);
            dc.StrokeRoundRect(circleRr, sky, s_stroke15);
            dc.Save();
            dc.Translate(cx, cy);
            dc.FillPath(s_reviewPiePath, sky);
            dc.Restore();
        }
        else
        {
            dc.StrokeRoundRect(circleRr, tokens.TextSecondary, s_stroke15);
        }
    }

    private static void PaintPriorityIcon(DrawingContext dc, ArcDesignTokens tokens, bool isDark, string priority, float cx, float cy)
    {
        if (string.Equals(priority, "urgent", StringComparison.Ordinal))
        {
            Color rose = ResolveToneColor("rose", isDark);
            dc.FillRoundRect(new RoundRect(new Rect(cx - 6f, cy - 6f, 12f, 12f), 3f), rose);
            dc.DrawLine(new Point(cx, cy - 3.3f), new Point(cx, cy + 0.5f), tokens.Surface, s_stroke175);
            dc.FillCircle(new Point(cx, cy + 3.1f), 0.95f, tokens.Surface);
            return;
        }
        if (string.Equals(priority, "none", StringComparison.Ordinal))
        {
            Color muted = tokens.TextMuted;
            dc.DrawLine(new Point(cx - 4.8f, cy), new Point(cx - 3.2f, cy), muted, s_stroke15);
            dc.DrawLine(new Point(cx - 0.8f, cy), new Point(cx + 0.8f, cy), muted, s_stroke15);
            dc.DrawLine(new Point(cx + 3.2f, cy), new Point(cx + 4.8f, cy), muted, s_stroke15);
            return;
        }

        int bars = priority switch
        {
            "high" => 3,
            "medium" => 2,
            _ => 1,
        };
        Color active = tokens.TextSecondary;
        Color dim = ArcColor.WithOpacity(tokens.TextSecondary, 0.25);
        for (int i = 0; i < 3; i++)
        {
            float bh = 3.5f + i * 2.8f;
            float bx = cx - 5.2f + i * 3.9f;
            float by = cy + 5.2f - bh;
            dc.FillRoundRect(new RoundRect(new Rect(bx, by, 2.7f, bh), 1f), i < bars ? active : dim);
        }
    }

    private void PaintSubtaskRing(DrawingContext dc, ArcDesignTokens tokens, float cx, float cy, int done, int total)
    {
        const float r = 4.6f;
        bool complete = done >= total && total > 0;
        Color baseColor = complete ? tokens.Success : tokens.TextSecondary;
        var ringRr = new RoundRect(new Rect(cx - r, cy - r, r * 2f, r * 2f), r);
        dc.StrokeRoundRect(ringRr, ArcColor.WithOpacity(baseColor, 0.24), s_stroke175);

        if (done > 0 && total > 0)
        {
            float frac = Math.Clamp((float)done / total, 0f, 1f);
            if (frac >= 0.999f)
            {
                dc.StrokeRoundRect(ringRr, baseColor, s_stroke175);
            }
            else
            {
                _pathBuilder.Clear().AddArc(new Point(cx, cy), r, r, -MathF.PI * 0.5f, MathF.PI * 2f * frac);
                dc.StrokePath(_pathBuilder.ToPath(), baseColor, s_stroke175);
            }
        }
    }

    // ----------------------------------------------------------------- Pointer, Drag-and-Drop, Wheel & Keyboard

    private bool TryToLocal(Point clientPos, out Point local)
    {
        if (_surfaceRef.Current is not { } el)
        {
            local = default;
            return false;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite) rect = el.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            local = default;
            return false;
        }
        local = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        if (!TryToLocal(e.Position, out var pt)) return;

        // 1. Empty state "Clear filters" button
        if (_hasEmptyClearBtn && _emptyClearBtnRect.Contains(pt))
        {
            ClearFilters();
            return;
        }

        // 2. Column header '+' quick-add trigger
        for (int i = 0; i < _columnAddRects.Count; i++)
        {
            if (_columnAddRects[i].Rect.Contains(pt))
            {
                OpenComposer(_columnAddRects[i].ColumnId);
                return;
            }
        }

        // 3. Card press -> arm pending drag (becomes click on release if < 5px movement)
        for (int i = _cardLayouts.Count - 1; i >= 0; i--)
        {
            var cl = _cardLayouts[i];
            if (cl.Rect.Contains(pt))
            {
                _pendingDrag = new PendingDrag
                {
                    CardId = cl.CardId,
                    ColumnId = cl.ColumnId,
                    LaneKey = cl.LaneKey,
                    IndexInCell = cl.IndexInCell,
                    CardRect = cl.Rect,
                    StartX = pt.X,
                    StartY = pt.Y,
                    GrabOffsetX = pt.X - cl.Rect.X,
                    GrabOffsetY = pt.Y - cl.Rect.Y,
                    PointerId = e.PointerId,
                };
                _focusedCardId = cl.CardId;
                _surfaceRef.Current?.SetPointerCapture(e.PointerId);
                return;
            }
        }

        // 4. Clicked empty canvas space -> close open peek or filter dropdown
        if (_selectedCardId is not null)
        {
            SelectCard(null);
        }
        if (_openFilterMenu is not null)
        {
            _openFilterMenu = null;
            _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocal(e.Position, out var pt)) return;

        // Check drag threshold promotion
        if (_pendingDrag is { } pending && _activeDrag is null && e.PointerId == pending.PointerId)
        {
            float dx0 = pt.X - pending.StartX;
            float dy0 = pt.Y - pending.StartY;
            float dist = MathF.Sqrt(dx0 * dx0 + dy0 * dy0);
            if (dist >= DragThresholdPx)
            {
                bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
                _activeDrag = new ActiveDrag
                {
                    CardId = pending.CardId,
                    OriginColumnId = pending.ColumnId,
                    OriginLaneKey = pending.LaneKey,
                    OriginIndex = pending.IndexInCell,
                    TargetColumnId = pending.ColumnId,
                    TargetLaneKey = pending.LaneKey,
                    TargetIndex = pending.IndexInCell,
                    CardWidth = pending.CardRect.Width,
                    CardHeight = pending.CardRect.Height,
                    GrabOffsetX = pending.GrabOffsetX,
                    GrabOffsetY = pending.GrabOffsetY,
                    CurrentX = pt.X - pending.GrabOffsetX,
                    CurrentY = pt.Y - pending.GrabOffsetY,
                    LastPointerX = pt.X,
                    LastPointerY = pt.Y,
                    LastPlaceholderRect = pending.CardRect,
                    Scale = animate ? 1.0 : 1.025,
                    ScaleTarget = 1.025,
                    PointerId = pending.PointerId,
                };
                _pendingDrag = null;
                _hoveredCardId = null;
                _hoveredAddColId = null;
                _surfaceRef.Current?.SetStyleOverride("cursor", "grabbing");
                UpdateDragTarget(pt);
                if (animate) EnsureLoop();
                else InvalidateSurfacePaint();
            }
            return;
        }

        // Active dragging -> 0 VDOM rebuilds, pure DrawingSurface repaint!
        if (_activeDrag is { IsDropping: false } drag && e.PointerId == drag.PointerId)
        {
            float dx = pt.X - drag.LastPointerX;
            drag.LastPointerX = pt.X;
            drag.LastPointerY = pt.Y;
            drag.CurrentX = pt.X - drag.GrabOffsetX;
            drag.CurrentY = pt.Y - drag.GrabOffsetY;
            drag.TargetTiltDeg = EffectiveMotionLevel == ArcMotionLevel.Full
                ? Math.Clamp(dx * 0.28, -4.5, 4.5)
                : 0.0;

            UpdateDragTarget(pt);
            if (EffectiveMotionLevel == ArcMotionLevel.Full) EnsureLoop();
            InvalidateSurfacePaint();
            return;
        }

        // Hover hit-testing (0 VDOM rebuilds!)
        string? nextAdd = null;
        for (int i = 0; i < _columnAddRects.Count; i++)
        {
            if (_columnAddRects[i].Rect.Contains(pt))
            {
                nextAdd = _columnAddRects[i].ColumnId;
                break;
            }
        }

        string? nextCard = null;
        if (nextAdd is null)
        {
            for (int i = _cardLayouts.Count - 1; i >= 0; i--)
            {
                if (_cardLayouts[i].Rect.Contains(pt))
                {
                    nextCard = _cardLayouts[i].CardId;
                    break;
                }
            }
        }

        if (!string.Equals(nextAdd, _hoveredAddColId, StringComparison.Ordinal)
            || !string.Equals(nextCard, _hoveredCardId, StringComparison.Ordinal))
        {
            _hoveredAddColId = nextAdd;
            _hoveredCardId = nextCard;
            string cursor = nextAdd is not null ? "pointer" : nextCard is not null ? "grab" : "default";
            _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerUp(PointerEvent e) => FinishPointerInteraction(e, cancelled: false);
    private void HandlePointerCancel(PointerEvent e) => FinishPointerInteraction(e, cancelled: true);

    private void FinishPointerInteraction(PointerEvent e, bool cancelled)
    {
        if (_surfaceRef.Current is { } el && el.HasPointerCapture(e.PointerId))
        {
            el.ReleasePointerCapture(e.PointerId);
        }

        // Was a simple click (no drag promoted) -> open right Peek Details Panel!
        if (_pendingDrag is { } pending && _activeDrag is null)
        {
            _pendingDrag = null;
            if (!cancelled)
            {
                SelectCard(pending.CardId);
            }
            return;
        }

        if (_activeDrag is { IsDropping: false } drag)
        {
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            if (cancelled)
            {
                drag.TargetColumnId = drag.OriginColumnId;
                drag.TargetLaneKey = drag.OriginLaneKey;
                drag.TargetIndex = drag.OriginIndex;
            }

            drag.IsDropping = true;
            drag.CancelOnCommit = cancelled;
            drag.TargetTiltDeg = 0.0;
            drag.ScaleTarget = 1.0;

            if (EffectiveMotionLevel != ArcMotionLevel.Full)
            {
                CommitActiveDrag(cancelled);
                return;
            }

            // Spring overlay card cleanly into the target drop placeholder rect!
            drag.DropTargetX = drag.LastPlaceholderRect.X;
            drag.DropTargetY = drag.LastPlaceholderRect.Y;
            EnsureLoop();
            InvalidateSurfacePaint();
        }
    }

    private void CommitActiveDrag(bool cancelled)
    {
        var drag = _activeDrag;
        _activeDrag = null;
        if (drag is null) return;

        if (!cancelled)
        {
            MoveCardInternal(drag.CardId, drag.TargetColumnId, drag.TargetLaneKey, drag.TargetIndex);
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void UpdateDragTarget(Point pt)
    {
        var drag = _activeDrag;
        if (drag is null || _cellLayouts.Count == 0) return;

        // Find best matching cell (vertical span + closest horizontal column)
        CellLayout? best = null;
        float bestDist = float.PositiveInfinity;
        for (int i = 0; i < _cellLayouts.Count; i++)
        {
            var cell = _cellLayouts[i];
            float dx = pt.X < cell.Rect.Left ? cell.Rect.Left - pt.X : pt.X > cell.Rect.Right ? pt.X - cell.Rect.Right : 0f;
            float dy = pt.Y < cell.Rect.Top ? cell.Rect.Top - pt.Y : pt.Y > cell.Rect.Bottom ? pt.Y - cell.Rect.Bottom : 0f;
            float dist = dx + dy * 1.5f;
            if (dist < bestDist)
            {
                bestDist = dist;
                best = cell;
            }
        }

        if (best is null) return;

        // Find insertion index inside that cell by comparing pointer Y against card midpoints
        int targetIdx = 0;
        for (int i = 0; i < _cardLayouts.Count; i++)
        {
            var cl = _cardLayouts[i];
            if (!string.Equals(cl.ColumnId, best.Value.ColumnId, StringComparison.Ordinal)) continue;
            if (!string.Equals(cl.LaneKey, best.Value.LaneKey, StringComparison.Ordinal)) continue;

            if (pt.Y > cl.Rect.Center.Y)
            {
                targetIdx = cl.IndexInCell + 1;
            }
        }

        drag.TargetColumnId = best.Value.ColumnId;
        drag.TargetLaneKey = best.Value.LaneKey;
        drag.TargetIndex = targetIdx;
        drag.LastPlaceholderRect = new Rect(
            best.Value.Rect.X + WellPad,
            best.Value.Rect.Y + WellPad + targetIdx * (drag.CardHeight + CardGap),
            MathF.Max(80f, best.Value.Rect.Width - WellPad * 2f),
            drag.CardHeight);
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_activeDrag is not null) return;
        if (_hoveredCardId is null && _hoveredAddColId is null) return;
        _hoveredCardId = null;
        _hoveredAddColId = null;
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");
        InvalidateSurfacePaint();
    }

    private void HandleWheel(WheelEvent e)
    {
        bool changed = false;
        if (_maxScrollX > 0.5f && MathF.Abs(e.DeltaX) > 0.1f)
        {
            float next = Math.Clamp(_scrollX + e.DeltaX, 0f, _maxScrollX);
            if (MathF.Abs(next - _scrollX) > 0.1f) { _scrollX = next; changed = true; }
        }
        if (_maxScrollY > 0.5f && MathF.Abs(e.DeltaY) > 0.1f)
        {
            float next = Math.Clamp(_scrollY + e.DeltaY, 0f, _maxScrollY);
            if (MathF.Abs(next - _scrollY) > 0.1f) { _scrollY = next; changed = true; }
        }
        if (changed)
        {
            e.PreventDefault();
            InvalidateSurfacePaint();
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        if (_focusedCardId is null && _visibleCards.Count > 0)
        {
            _focusedCardId = _visibleCards[0].Id;
        }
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

        if (e.Key == "Escape")
        {
            if (_activeDrag is not null)
            {
                e.PreventDefault();
                CommitActiveDrag(cancelled: true);
                return;
            }
            if (_shortcutsOpen)
            {
                e.PreventDefault();
                ToggleShortcutsModal(false);
                return;
            }
            if (_composerColumnId is not null)
            {
                e.PreventDefault();
                CloseComposer();
                return;
            }
            if (_selectedCardId is not null)
            {
                e.PreventDefault();
                SelectCard(null);
                return;
            }
            return;
        }

        if (e.Key == "?")
        {
            e.PreventDefault();
            ToggleShortcutsModal();
            return;
        }

        if (e.Key == "c" || e.Key == "C")
        {
            e.PreventDefault();
            OpenComposer(Columns.Count > 0 ? Columns[0].Id : "backlog");
            return;
        }

        if (_visibleCards.Count == 0) return;

        string currentId = _focusedCardId ?? _visibleCards[0].Id;
        int curCardLayoutIdx = -1;
        for (int i = 0; i < _cardLayouts.Count; i++)
        {
            if (string.Equals(_cardLayouts[i].CardId, currentId, StringComparison.Ordinal))
            {
                curCardLayoutIdx = i;
                break;
            }
        }

        if (e.Key == "Enter")
        {
            e.PreventDefault();
            SelectCard(currentId);
            return;
        }

        if (e.Key == "ArrowDown" || e.Key == "ArrowUp" || e.Key == "ArrowLeft" || e.Key == "ArrowRight")
        {
            e.PreventDefault();
            NavigateCardsByKey(currentId, curCardLayoutIdx, e.Key);
        }
    }

    private void NavigateCardsByKey(string currentId, int layoutIdx, string key)
    {
        if (layoutIdx < 0)
        {
            _focusedCardId = _visibleCards[0].Id;
            InvalidateSurfacePaint();
            return;
        }

        var cur = _cardLayouts[layoutIdx];
        var cols = Columns ?? DefaultColumns;
        int colIdx = FindColumnIndex(cols, cur.ColumnId);
        string? nextId = null;

        if (key == "ArrowUp" || key == "ArrowDown")
        {
            int wantIndex = key == "ArrowUp" ? cur.IndexInCell - 1 : cur.IndexInCell + 1;
            for (int i = 0; i < _cardLayouts.Count; i++)
            {
                var cl = _cardLayouts[i];
                if (string.Equals(cl.ColumnId, cur.ColumnId, StringComparison.Ordinal)
                    && string.Equals(cl.LaneKey, cur.LaneKey, StringComparison.Ordinal)
                    && cl.IndexInCell == wantIndex)
                {
                    nextId = cl.CardId;
                    break;
                }
            }
        }
        else if (key == "ArrowLeft" || key == "ArrowRight")
        {
            int dir = key == "ArrowLeft" ? -1 : 1;
            for (int c = colIdx + dir; c >= 0 && c < cols.Count; c += dir)
            {
                string targetColId = cols[c].Id;
                CardLayout? fallback = null;
                for (int i = 0; i < _cardLayouts.Count; i++)
                {
                    var cl = _cardLayouts[i];
                    if (!string.Equals(cl.ColumnId, targetColId, StringComparison.Ordinal)) continue;
                    if (!string.Equals(cl.LaneKey, cur.LaneKey, StringComparison.Ordinal)) continue;
                    fallback = cl;
                    if (cl.IndexInCell == cur.IndexInCell) break;
                }
                if (fallback is not null)
                {
                    nextId = fallback.Value.CardId;
                    break;
                }
            }
        }

        if (nextId is not null && !string.Equals(nextId, _focusedCardId, StringComparison.Ordinal))
        {
            _focusedCardId = nextId;
            InvalidateSurfacePaint();
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _avatarPaletteValid = false;
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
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

    // ----------------------------------------------------------------- Cached TextLayout & Color Helpers

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private void EnsureAvatarPalettes(bool isDark)
    {
        if (_avatarPaletteValid && _avatarPaletteDark == isDark) return;
        _avatarPaletteValid = true;
        _avatarPaletteDark = isDark;
        _avatarPalettes.Clear();
    }

    private TextLayout GetCachedText(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        int maxLines,
        bool tabular,
        float lineHeight = 0f)
    {
        int widthBucket = Math.Max(20, (int)MathF.Floor(maxWidth / 4f) * 4);
        var key = new TextCacheKey(
            text,
            (int)MathF.Round(fontSize * 10f),
            weight,
            widthBucket,
            maxLines,
            tabular,
            (int)MathF.Round(lineHeight * 100f));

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
                LineHeight = lineHeight > 0.1f ? LineHeight.Multiple(lineHeight) : LineHeight.Normal,
            },
            MaxLines = maxLines,
            WhiteSpace = maxLines == 1 ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = "\u2026",
        };
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    private string? ResolveDueState(string? due, string columnId)
    {
        if (string.IsNullOrEmpty(due) || string.Equals(columnId, "done", StringComparison.Ordinal)) return null;
        int? dueOrd = ParseMonthDay(due);
        if (!string.Equals(_cachedTodayStr, Cycle.Today, StringComparison.Ordinal))
        {
            _cachedTodayStr = Cycle.Today;
            _cachedTodayOrd = ParseMonthDay(Cycle.Today);
        }
        int? todayOrd = _cachedTodayOrd;
        if (!dueOrd.HasValue || !todayOrd.HasValue) return null;
        if (dueOrd.Value < todayOrd.Value) return "overdue";
        if (dueOrd.Value <= todayOrd.Value + 1) return "soon";
        return null;
    }

    private static int? ParseMonthDay(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        ReadOnlySpan<char> span = text.AsSpan();
        int sp = span.IndexOf(' ');
        if (sp <= 0 || sp >= span.Length - 1) return null;
        ReadOnlySpan<char> mon = span.Slice(0, sp);
        int mIdx = -1;
        for (int i = 0; i < s_monthNames.Length; i++)
        {
            if (mon.Equals(s_monthNames[i].AsSpan(), StringComparison.Ordinal))
            {
                mIdx = i;
                break;
            }
        }
        if (mIdx < 0) return null;
        if (!int.TryParse(span.Slice(sp + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int day)) return null;
        return mIdx * 31 + day;
    }

    private static Color ResolveToneColor(string? tone, bool isDark) => tone switch
    {
        "teal" => isDark ? s_toneTealDark : s_toneTealLight,
        "violet" => isDark ? s_toneVioletDark : s_toneVioletLight,
        "sky" => isDark ? s_toneSkyDark : s_toneSkyLight,
        "amber" => isDark ? s_toneAmberDark : s_toneAmberLight,
        "orchid" => isDark ? s_toneOrchidDark : s_toneOrchidLight,
        "rose" => isDark ? s_toneRoseDark : s_toneRoseLight,
        "green" => isDark ? s_toneGreenDark : s_toneGreenLight,
        _ => isDark ? s_toneDefaultDark : s_toneDefaultLight,
    };

    private static string ResolveToneDotHex(string? tone, bool isDark)
        => Oklch.ToCssHex(ResolveToneColor(tone, isDark));

    private static AvatarPalette BuildAvatarPalette(string name, bool isDark)
    {
        double hue = ComputeDeterministicHue(name);
        Color bg = isDark ? Oklch.ToColor(0.30, 0.075, hue) : Oklch.ToColor(0.92, 0.055, hue);
        Color fg = isDark ? Oklch.ToColor(0.88, 0.08, hue) : Oklch.ToColor(0.35, 0.12, hue);
        return new AvatarPalette(BlockParts.InitialsOf(name), bg, new Paint(fg));
    }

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

    private static string PriorityLabel(string? priority) => priority switch
    {
        "urgent" => "Urgent",
        "high" => "High",
        "medium" => "Medium",
        "low" => "Low",
        _ => "No priority",
    };

    private static int FindCardIndex(IReadOnlyList<KanbanCardItem> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private static int FindColumnIndex(IReadOnlyList<KanbanColumn> cols, string id)
    {
        for (int i = 0; i < cols.Count; i++)
        {
            if (string.Equals(cols[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    // ----------------------------------------------------------------- Official Multi-Project Default Dataset

    private static KanbanSubtask[] Subs(params (string Text, bool Done)[] items)
    {
        var arr = new KanbanSubtask[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            arr[i] = new KanbanSubtask("s" + i.ToString(CultureInfo.InvariantCulture), items[i].Text, items[i].Done);
        }
        return arr;
    }

    private static List<KanbanCardItem> CreateDefaultCards() =>
    [
        // ---- Checkout v3 (CHK) ----
        new("CHK-221", "backlog", "Retry 3DS challenge when the bank times out", "daniel", "urgent", ["backend", "bug"], "checkout", 3, "Nov 14", 5,
            "About 1.8% of 3DS challenges time out at the issuer. Retry once with a fresh challenge before showing the decline screen."),
        new("CHK-219", "backlog", "Apple Pay sheet on product pages", "marcus", "high", ["frontend"], "checkout", 5, "Nov 18", 0,
            null, Subs(("Merchant validation endpoint", false), ("Shipping contact callbacks", false), ("Fallback for unsupported browsers", false))),
        new("CHK-229", "backlog", "Promo code field collapses on small screens", "jasmine", "high", ["frontend", "bug"], "checkout", 1, null, 3),
        new("CHK-224", "backlog", "Order summary skeleton while totals load", "chloe", "medium", ["design"], "checkout", 2, null, 0,
            null, null, [new("figma", "Checkout flows", "Summary states")]),
        new("CHK-240", "backlog", "One page checkout for returning buyers", "olivia", "medium", ["growth"], "checkout", 8, null, 0,
            "Returning buyers with a saved address and card skip straight to review. Run as a 50/50 experiment in the US and UK."),
        new("CHK-231", "backlog", "Save cards for later with network tokens", "daniel", "low", ["backend"], "checkout", 5),

        new("CHK-208", "progress", "Split shipping and billing into separate steps", "emma", "high", ["frontend"], "checkout", 5, "Nov 13", 6,
            "Billing defaults to the shipping address. A separate step only appears when the buyer unticks it, which keeps the common path to three steps.",
            Subs(("Step routing and back navigation", true), ("Same as shipping toggle", true), ("Validation messages", true), ("Saved address picker", false), ("Analytics events", false)),
            [new("github", "#1842 Separate address steps", "larkspur/storefront", "open"), new("figma", "Checkout flows", "Address step v4")]),
        new("CHK-211", "progress", "Idempotency keys for payment intents", "daniel", "urgent", ["backend"], "checkout", 3, "Nov 12", 1,
            "Guarantee duplicate checkout clicks never double-authorize payment intents.",
            Subs(("Key per cart revision", true), ("Replay test on staging", false)),
            [new("github", "#1839 Idempotent intent creation", "larkspur/storefront", "draft")]),
        new("CHK-214", "progress", "New payment method picker", "chloe", "medium", ["design"], "checkout", 3, null, 4,
            null, null, [new("figma", "Checkout flows", "Payment picker")]),
        new("CHK-216", "progress", "Cart total animates when shipping changes", "mateo", "low", ["frontend", "performance"], "checkout", 2),

        new("CHK-201", "review", "Express checkout with Shop Pay and Link", "marcus", "high", ["frontend"], "checkout", 8, null, 11,
            null,
            Subs(("Button order by region", true), ("Wallet availability check", true), ("Loading states", true), ("Error copy", true)),
            [new("github", "#1831 Express checkout buttons", "larkspur/storefront", "open")]),
        new("CHK-204", "review", "Fraud score webhook from Stripe Radar", "olivia", "high", ["backend"], "checkout", 5, null, 2,
            null, null, [new("github", "#1835 Radar score webhook", "larkspur/storefront", "open")]),
        new("CHK-206", "review", "Empty cart with recently viewed items", "emma", "low", ["design"], "checkout", 2, null, 0,
            null, null, [new("figma", "Checkout flows", "Empty cart")]),

        new("CHK-188", "done", "Guest checkout without an account", "marcus", "high", ["frontend"], "checkout", 5, null, 0,
            null, null, [new("github", "#1810 Guest checkout", "larkspur/storefront", "merged")]),
        new("CHK-191", "done", "Card form uses hosted fields", "daniel", "urgent", ["backend"], "checkout", 8, null, 0,
            null, null, [new("github", "#1804 Hosted card fields", "larkspur/storefront", "merged")]),
        new("CHK-194", "done", "Cache shipping rates for ten minutes", "ryan", "medium", ["performance"], "checkout", 3),
        new("CHK-197", "done", "Checkout funnel analytics events", "olivia", "low", ["growth"], "checkout", 2),

        // ---- iOS 4.2 (IOS) ----
        new("IOS-418", "backlog", "Widget shows today's orders", "marcus", "medium", ["frontend"], "ios", 5, "Nov 21"),
        new("IOS-421", "backlog", "Reduce cold start below 900 ms", "ryan", "medium", ["performance"], "ios", 5),
        new("IOS-412", "progress", "Offline drafts for the composer", "mateo", "urgent", ["frontend"], "ios", 5, "Nov 15", 3,
            null, null, [new("github", "#977 Draft persistence", "larkspur/ios", "open")]),
        new("IOS-406", "review", "Crash on iPad split view rotation", "mateo", "high", ["bug"], "ios", 2, null, 0,
            null, null, [new("github", "#971 Split view layout fix", "larkspur/ios", "open")]),
        new("IOS-399", "done", "Sign in with passkeys", "emma", "high", ["frontend"], "ios", 8, null, 0,
            null, null, [new("github", "#958 Passkey sign in", "larkspur/ios", "merged")]),

        // ---- Payments API (PAY) ----
        new("PAY-91", "backlog", "Rate limit headers on every response", "daniel", "medium", ["backend"], "payments", 2),
        new("PAY-95", "backlog", "Sandbox clock for subscription tests", "olivia", "low", ["backend"], "payments", 5),
        new("PAY-87", "progress", "Webhook signing secrets rotation", "olivia", "high", ["backend"], "payments", 5, "Nov 17", 0,
            null, Subs(("Dual secret window", true), ("Dashboard copy", false), ("Docs update", false))),
        new("PAY-84", "review", "Refunds endpoint returns partial state", "emma", "medium", ["backend", "bug"], "payments", 3, null, 4,
            null, null, [new("github", "#412 Partial refund state", "larkspur/payments", "open")]),
        new("PAY-79", "done", "Payouts report export as CSV", "ryan", "low", ["growth"], "payments", 3),

        // ---- Design system (DS) ----
        new("DS-58", "backlog", "Focus ring tokens for dense tables", "emma", "medium", ["design"], "design", 2, "Nov 19", 0,
            null, null, [new("figma", "Arc tokens", "Focus")]),
        new("DS-63", "backlog", "Date picker range presets", "marcus", "low", ["frontend"], "design", 3),
        new("DS-61", "progress", "Dark mode pass on charts", "jasmine", "medium", ["design"], "design", 3, null, 2,
            null, null, [new("figma", "Arc tokens", "Charts dark")]),
        new("DS-54", "done", "Button press scale audit", "chloe", "low", ["design", "performance"], "design", 1),
    ];

    private void SeedDefaultActivity()
    {
        _activityByCard["CHK-208"] =
        [
            new("a1", "jasmine", "event", "created the issue", "Nov 3"),
            new("a2", "emma", "event", "moved it from Backlog to In Progress", "Nov 10"),
            new("a3", "marcus", "comment", "The saved address picker can reuse the sheet from guest checkout. I left a note on the PR.", "Nov 11"),
            new("a4", "emma", "comment", "Good call. Validation copy is in, picker next, then analytics.", "Yesterday"),
        ];
        _activityByCard["CHK-211"] =
        [
            new("a1", "olivia", "event", "created the issue", "Nov 6"),
            new("a2", "daniel", "event", "linked #1839", "Nov 11"),
            new("a3", "olivia", "comment", "Needs to land before Friday's traffic test. Ping me for the staging replay.", "2 hours ago"),
        ];
        _activityByCard["CHK-201"] =
        [
            new("a1", "marcus", "event", "moved it to Review", "Nov 11"),
            new("a2", "chloe", "comment", "Button order matches the regional spec. Shop Pay is hidden in Canada until the merchant check passes.", "Yesterday"),
        ];
        _activityByCard["CHK-221"] =
        [
            new("a1", "daniel", "event", "set priority to Urgent", "Nov 10"),
            new("a2", "ryan", "comment", "Two enterprise accounts reported this last week, both on the same issuer.", "Nov 11"),
        ];
    }

    // ----------------------------------------------------------------- Internal structs & classes

    private readonly record struct TextCacheKey(
        string Text,
        int SizeTenths,
        FontWeight Weight,
        int MaxWidthPx,
        int MaxLines,
        bool Tabular,
        int LineHeightHundredths);

    private readonly record struct AvatarPalette(string Initials, Color Bg, Paint FgPaint);
    private readonly record struct LaneDescriptor(string? Key, string Title, string? Kind, string? ToneOrId);
    private readonly record struct ColumnAddHit(string ColumnId, Rect Rect);
    private readonly record struct ColumnWellHit(string ColumnId, Rect Rect);
    private readonly record struct CellLayout(string ColumnId, string? LaneKey, Rect Rect);
    private readonly record struct CardLayout(string CardId, string ColumnId, string? LaneKey, int IndexInCell, Rect Rect);

    private sealed class PendingDrag
    {
        public string CardId = "";
        public string ColumnId = "";
        public string? LaneKey;
        public int IndexInCell;
        public Rect CardRect;
        public float StartX, StartY;
        public float GrabOffsetX, GrabOffsetY;
        public long PointerId;
    }

    private sealed class ActiveDrag
    {
        public string CardId = "";
        public string OriginColumnId = "";
        public string? OriginLaneKey;
        public int OriginIndex;
        public string TargetColumnId = "";
        public string? TargetLaneKey;
        public int TargetIndex;
        public float CardWidth, CardHeight;
        public float GrabOffsetX, GrabOffsetY;
        public float CurrentX, CurrentY;
        public float LastPointerX, LastPointerY;
        public Rect LastPlaceholderRect;
        public double DropTargetX, DropTargetY;
        public double VelX, VelY;
        public double TiltDeg, TiltVel, TargetTiltDeg;
        public double Scale = 1.0, ScaleVel, ScaleTarget = 1.025;
        public bool IsDropping;
        public bool CancelOnCommit;
        public long PointerId;
    }

    // ----------------------------------------------------------------- Isolated Leaf Components (Zero KanbanBoard Rebuilds!)

    /// <summary>Responsive left sidebar: Workspace header, Saved Views, Projects, and live Cycle Progress card.</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public KanbanBoard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (o._sidebarCollapsedDesktop)
            {
                return new Div { Class = "hidden" };
            }

            var aside = new Div
            {
                Class = "hidden @[900px]:flex! w-[224px] shrink-0 flex-col border-r border-border-subtle bg-surface-muted/35",
                Children = BuildSidebarSections(o, onClose: null),
            };
            aside.Attributes["data-slot"] = "arc-kanban-sidebar";
            return aside;
        }

        public static NodeList BuildSidebarSections(KanbanBoard o, Action? onClose)
        {
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

            // Saved views
            var savedViews = new (string Id, string Label, SvgDocument Icon, int Count)[]
            {
                ("all", "All issues", ArcIcons.Layers, o.CountOpenCards(_ => true)),
                ("my", "My issues", ArcIcons.User, o.CountOpenCards(c => string.Equals(c.AssigneeId, o.CurrentUserId, StringComparison.Ordinal))),
                ("high", "High priority", ArcIcons.TriangleAlert, o.CountOpenCards(c => string.Equals(c.Priority, "urgent", StringComparison.Ordinal) || string.Equals(c.Priority, "high", StringComparison.Ordinal))),
                ("cycle", "Active cycle", ArcIcons.RefreshCw, o.CountOpenCards(c => !string.Equals(c.ColumnId, "backlog", StringComparison.Ordinal))),
            };

            var viewNodes = new NodeList(savedViews.Length);
            for (int i = 0; i < savedViews.Length; i++)
            {
                var sv = savedViews[i];
                bool active = string.Equals(o._activeView, sv.Id, StringComparison.Ordinal);
                viewNodes.Add(BuildNavRow(sv.Id, sv.Label, BlockParts.Glyph(sv.Icon, "size-3.5 shrink-0"), sv.Count, active, () => o.SetActiveView(sv.Id)));
            }

            // Projects list with colored dots & live open counts
            var projects = o.Projects ?? DefaultProjects;
            var projectNodes = new NodeList(projects.Count);
            for (int i = 0; i < projects.Count; i++)
            {
                var proj = projects[i];
                string viewId = "p-" + proj.Id;
                bool active = string.Equals(o._activeView, viewId, StringComparison.Ordinal);
                int openCount = o.CountOpenCards(c => string.Equals(c.ProjectId, proj.Id, StringComparison.Ordinal));
                var dot = new Span
                {
                    Class = "inline-block size-2.5 shrink-0 rounded-pill",
                    Style = "background-color: " + ResolveToneDotHex(proj.Tone, isDark) + ";",
                };
                projectNodes.Add(BuildNavRow(viewId, proj.Name, dot, openCount, active, () => o.SetActiveView(viewId)));
            }

            // Bottom Cycle Progress card
            var stats = o.ComputeCycleStats();
            bool cycleActive = string.Equals(o._activeView, "cycle", StringComparison.Ordinal);
            string daysLabel = stats.DaysLeft == 0
                ? "Ends today"
                : stats.DaysLeft == 1 ? "1 day left" : stats.DaysLeft.ToString(CultureInfo.InvariantCulture) + " days left";

            var cycleBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full flex-col gap-2 rounded-[10px] border p-2.5 text-left cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    cycleActive
                        ? "border-accent/40 bg-accent-subtle/40"
                        : "border-border-subtle bg-surface hover:bg-surface-muted/70"),
                OnClick = _ => o.SetActiveView("cycle"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 w-full",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 min-w-0",
                                Children =
                                [
                                    BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5 shrink-0 text-secondary"),
                                    new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(o.Cycle.Name)] },
                                ],
                            },
                            new Span { Class = "text-[11px] text-muted tabular-nums shrink-0", Children = [new UIText(daysLabel)] },
                        ],
                    },
                    new Progress
                    {
                        Value = stats.DonePoints,
                        Max = Math.Max(1, stats.TotalPoints),
                        Size = ControlSize.Small,
                        Tone = stats.DonePoints >= stats.TotalPoints && stats.TotalPoints > 0 ? ProgressTone.Success : ProgressTone.Accent,
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 w-full text-[11px] text-muted tabular-nums",
                        Children =
                        [
                            new Span { Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0}/{1} done", stats.DoneCount, stats.TotalCount))] },
                            new Span { Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0}/{1} pts", stats.DonePoints, stats.TotalPoints))] },
                        ],
                    },
                ],
            };
            cycleBtn.Attributes["type"] = "button";
            cycleBtn.Attributes["data-slot"] = "arc-kanban-cycle-card";

            // Workspace header badge
            var wsMark = new Div
            {
                Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] text-xs font-bold text-white",
                Style = "background-color: " + ResolveToneDotHex("sky", isDark) + ";",
                Children = [new UIText(o.Title.Length > 0 ? o.Title.Substring(0, 1).ToUpperInvariant() : "L")],
            };

            var wsHeaderChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        wsMark,
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(o.Title)] },
                                new Span
                                {
                                    Class = "text-[11px] text-muted truncate tabular-nums",
                                    Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "Product team \u00b7 {0} members", (o.People ?? DefaultPeople).Count))],
                                },
                            ],
                        },
                    ],
                },
            };
            if (onClose is not null)
            {
                var closeDrawerBtn = new UIButton
                {
                    Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => onClose(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                };
                closeDrawerBtn.Attributes["type"] = "button";
                closeDrawerBtn.Attributes["aria-label"] = "Close sidebar";
                wsHeaderChildren.Add(closeDrawerBtn);
            }

            var wsHeader = new Div
            {
                Class = "flex items-center justify-between gap-2 px-3 py-3 border-b border-border-subtle",
                Children = wsHeaderChildren,
            };

            var navBody = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-2.5 py-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "px-2 pb-1 text-[11px] font-medium text-muted", Children = [new UIText("Saved views")] },
                            new Div { Class = "flex flex-col gap-0.5", Children = viewNodes },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "px-2 pb-1 text-[11px] font-medium text-muted", Children = [new UIText("Projects")] },
                            new Div { Class = "flex flex-col gap-0.5", Children = projectNodes },
                        ],
                    },
                ],
            };

            var footer = new Div
            {
                Class = "p-2.5 border-t border-border-subtle",
                Children = [cycleBtn],
            };

            return [wsHeader, navBody, footer];
        }

        private static UIButton BuildNavRow(string id, string label, Node leading, int count, bool active, Action onClick)
        {
            var children = new NodeList(3)
            {
                leading,
                new Span { Class = "flex-1 truncate text-left", Children = [new UIText(label)] },
            };
            if (count > 0)
            {
                children.Add(new Span
                {
                    Class = active ? "text-[11px] font-medium text-foreground tabular-nums" : "text-[11px] text-muted tabular-nums",
                    Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                });
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex h-8 w-full items-center gap-2 rounded-[8px] px-2 text-xs cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active
                        ? "bg-surface text-foreground font-medium shadow-resting border border-border-subtle"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground border border-transparent"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-view-id"] = id;
            btn.Attributes["aria-current"] = active ? "page" : null;
            return btn;
        }
    }

    /// <summary>Slide-over sidebar drawer rendered when container width is below 900px and sidebar is toggled open.</summary>
    private sealed partial class CompactSidebarOverlayLeaf : Component
    {
        public KanbanBoard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (!o._sidebarOpenNarrow)
            {
                return new Div { Class = "hidden" };
            }

            var drawerPanel = new Div
            {
                Class = "flex w-[224px] max-w-[85%] h-full shrink-0 flex-col border-r border-border-subtle bg-surface shadow-floating",
                OnClick = e => e.StopPropagation(),
                Children = SidebarLeaf.BuildSidebarSections(o, onClose: () =>
                {
                    o._sidebarOpenNarrow = false;
                    o._sidebarVersion.Value = o._sidebarVersion.Peek() + 1;
                }),
            };

            return new Div
            {
                Class = "absolute inset-0 z-30 flex bg-scrim/40 @[900px]:hidden!",
                OnClick = _ =>
                {
                    o._sidebarOpenNarrow = false;
                    o._sidebarVersion.Value = o._sidebarVersion.Peek() + 1;
                },
                Children = [drawerPanel],
            };
        }
    }

    /// <summary>Isolated filter toolbar: Search input, Priority filter, Label filter, Clear button, Group by SegmentedControl.</summary>
    private sealed partial class FilterToolbarLeaf : Component
    {
        public KanbanBoard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

            var search = new SearchField
            {
                Value = o._searchQuery,
                ValueChanged = o.SetSearchQuery,
                Placeholder = "Filter issues",
                ShortcutHint = "/",
                Size = ControlSize.Small,
                Class = "w-full @[560px]:w-[204px]! shrink-0",
            };

            var prioBtn = BuildFilterTrigger(
                "Priority",
                ArcIcons.Filter,
                o._priorityFilters.Count,
                string.Equals(o._openFilterMenu, "priority", StringComparison.Ordinal),
                () =>
                {
                    o._openFilterMenu = string.Equals(o._openFilterMenu, "priority", StringComparison.Ordinal) ? null : "priority";
                    o._toolbarVersion.Value = o._toolbarVersion.Peek() + 1;
                },
                "arc-kanban-filter-priority");

            var labelBtn = BuildFilterTrigger(
                "Labels",
                ArcIcons.Tag,
                o._labelFilters.Count,
                string.Equals(o._openFilterMenu, "labels", StringComparison.Ordinal),
                () =>
                {
                    o._openFilterMenu = string.Equals(o._openFilterMenu, "labels", StringComparison.Ordinal) ? null : "labels";
                    o._toolbarVersion.Value = o._toolbarVersion.Peek() + 1;
                },
                "arc-kanban-filter-labels");

            var filterControls = new NodeList { search, prioBtn, labelBtn };
            if (o.HasActiveFilters)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center justify-center rounded-[7px] px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => o.ClearFilters(),
                    Children = [new UIText("Clear")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-kanban-filter-clear";
                filterControls.Add(clearBtn);
            }

            string groupVal = o._groupBy switch
            {
                KanbanGroupBy.Priority => "priority",
                KanbanGroupBy.Assignee => "assignee",
                KanbanGroupBy.Project => "project",
                _ => "none",
            };

            var groupBy = new SegmentedControl
            {
                Options = s_groupByOptions,
                Value = groupVal,
                Size = ControlSize.Small,
                OnValueChange = v => o.SetGroupBy(v switch
                {
                    "priority" => KanbanGroupBy.Priority,
                    "assignee" => KanbanGroupBy.Assignee,
                    "project" => KanbanGroupBy.Project,
                    _ => KanbanGroupBy.None,
                }),
                Rest = new AttributeDictionary { ["aria-label"] = "Group by", ["data-slot"] = "arc-kanban-groupby" },
            };

            var topRow = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 px-4 py-2 border-b border-border-subtle bg-surface min-w-0 overflow-hidden",
                Children =
                [
                    new Div { Class = "flex flex-wrap items-center gap-1.5 min-w-0", Children = filterControls },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0 min-w-0 max-w-full overflow-x-auto",
                        Children =
                        [
                            new Span { Class = "hidden @[1120px]:inline! text-xs text-muted", Children = [new UIText("Group by")] },
                            groupBy,
                        ],
                    },
                ],
            };

            // Optional inline filter pill bar when Priority or Labels dropdown is toggled open
            if (o._openFilterMenu is not null)
            {
                var chips = new NodeList();
                if (string.Equals(o._openFilterMenu, "priority", StringComparison.Ordinal))
                {
                    for (int i = 0; i < s_priorities.Length; i++)
                    {
                        string pid = s_priorities[i].Id;
                        string plabel = s_priorities[i].Label;
                        bool active = o._priorityFilters.Contains(pid);
                        chips.Add(BlockParts.PillButton(plabel, active, () => o.TogglePriorityFilter(pid)));
                    }
                }
                else if (string.Equals(o._openFilterMenu, "labels", StringComparison.Ordinal))
                {
                    var labels = o.Labels ?? DefaultLabels;
                    for (int i = 0; i < labels.Count; i++)
                    {
                        var lbl = labels[i];
                        bool active = o._labelFilters.Contains(lbl.Id);
                        string lid = lbl.Id;
                        var btn = new UIButton
                        {
                            Class = BlockParts.Cn(
                                "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium cursor-pointer",
                                active
                                    ? "border-foreground bg-foreground text-background"
                                    : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                            OnClick = _ => o.ToggleLabelFilter(lid),
                            Children =
                            [
                                new Span
                                {
                                    Class = "inline-block size-2 rounded-pill",
                                    Style = "background-color: " + ResolveToneDotHex(lbl.Tone, isDark) + ";",
                                },
                                new UIText(lbl.Name),
                            ],
                        };
                        btn.Attributes["type"] = "button";
                        btn.Attributes["aria-pressed"] = active ? "true" : "false";
                        chips.Add(btn);
                    }
                }

                var tray = new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5 px-4 py-2 border-b border-border-subtle bg-surface-muted/40",
                    Children = chips,
                };
                tray.Attributes["data-slot"] = "arc-kanban-filter-tray";
                return new Div { Class = "flex flex-col shrink-0", Children = [topRow, tray] };
            }

            return topRow;
        }

        private static UIButton BuildFilterTrigger(string label, SvgDocument icon, int activeCount, bool isOpen, Action onClick, string slot)
        {
            var children = new NodeList(3);
            if (activeCount > 0)
            {
                children.Add(new Span
                {
                    Class = "inline-flex size-4 items-center justify-center rounded-pill bg-accent text-[10px] font-semibold text-accent-foreground tabular-nums",
                    Children = [new UIText(activeCount.ToString(CultureInfo.InvariantCulture))],
                });
            }
            else
            {
                children.Add(BlockParts.Glyph(icon, "size-3.5"));
            }
            children.Add(new UIText(label));

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-8 items-center gap-1.5 rounded-[8px] border px-2.5 text-xs font-medium cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    activeCount > 0
                        ? "border-accent/45 bg-accent-subtle/50 text-foreground"
                        : isOpen
                            ? "border-border-strong bg-surface-muted text-foreground"
                            : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            btn.Attributes["aria-expanded"] = isOpen ? "true" : "false";
            return btn;
        }
    }

    /// <summary>Isolated inline composer bar opened when clicking a column '+' button or 'New issue'.</summary>
    private sealed partial class QuickAddComposerLeaf : Component
    {
        private readonly State<string> _draftTitle = new("");

        public KanbanBoard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            string? colId = o._composerColumnId;
            if (string.IsNullOrEmpty(colId))
            {
                return new Div { Class = "hidden" };
            }

            string targetColId = colId;
            string colName = o._columnById.TryGetValue(targetColId, out var col) ? col.Name : targetColId;
            string draft = _draftTitle.Value;

            void Submit()
            {
                string title = _draftTitle.Peek().Trim();
                if (title.Length == 0) return;
                o.CreateCard(targetColId, title);
                _draftTitle.Value = "";
            }

            var bar = new Div
            {
                Class = "flex flex-wrap items-center gap-2 border-b border-border-subtle bg-accent-subtle/20 px-4 py-2 shrink-0 min-w-0 overflow-hidden",
                Children =
                [
                    new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("Adding to " + colName)] },
                    new Input
                    {
                        Value = draft,
                        ValueChanged = v => _draftTitle.Value = v,
                        OnSubmit = _ => Submit(),
                        Placeholder = "Issue title...",
                        Size = ControlSize.Small,
                        Class = "flex-1 min-w-[160px]",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _draftTitle.Value = "";
                            o.CloseComposer();
                        },
                        Children = [new UIText("Cancel")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Disabled = string.IsNullOrWhiteSpace(draft),
                        OnClick = _ => Submit(),
                        Children = [new UIText("Create")],
                    },
                ],
            };
            bar.Attributes["data-slot"] = "arc-kanban-composer";
            return bar;
        }
    }

    /// <summary>Isolated right Peek Details Panel: Breadcrumb, Title/Desc, Properties, Subtasks checklist, Linked items, Activity & Comment composer.</summary>
    private sealed partial class PeekDrawerLeaf : Component
    {
        private readonly State<string> _subtaskDraft = new("");
        private readonly State<string> _commentDraft = new("");

        public KanbanBoard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            string? selId = o._selectedCardId;
            if (string.IsNullOrEmpty(selId))
            {
                return new Div { Class = "hidden" };
            }

            int idx = FindCardIndex(o._cards, selId);
            if (idx < 0)
            {
                return new Div { Class = "hidden" };
            }

            var card = o._cards[idx];
            string cardId = card.Id;
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            var cols = o.Columns ?? DefaultColumns;
            var people = o.People ?? DefaultPeople;
            var labels = o.Labels ?? DefaultLabels;
            int colIdx = FindColumnIndex(cols, card.ColumnId);
            string colName = colIdx >= 0 ? cols[colIdx].Name : card.ColumnId;
            o._projectById.TryGetValue(card.ProjectId, out var project);
            o._personById.TryGetValue(card.AssigneeId, out var assignee);

            int visPos = FindCardIndex(o._visibleCards, cardId);
            int visTotal = o._visibleCards.Count;

            // ---- Top Bar ----
            var prevBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                Disabled = visPos <= 0,
                OnClick = _ => o.StepSelectedCard(-1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronUp, "size-3.5")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["aria-label"] = "Previous issue";

            var nextBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                Disabled = visPos < 0 || visPos >= visTotal - 1,
                OnClick = _ => o.StepSelectedCard(1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["aria-label"] = "Next issue";

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.SelectCard(null),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close details";
            closeBtn.Attributes["data-slot"] = "arc-kanban-peek-close";

            var topBar = new Div
            {
                Class = "flex h-11 shrink-0 items-center justify-between gap-2 border-b border-border-subtle px-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 min-w-0 text-xs",
                        Children =
                        [
                            new Span
                            {
                                Class = "inline-block size-2.5 shrink-0 rounded-pill",
                                Style = "background-color: " + ResolveToneDotHex(project?.Tone ?? "sky", isDark) + ";",
                            },
                            new Span { Class = "text-muted truncate", Children = [new UIText(project?.Name ?? "Project")] },
                            new Span { Class = "text-muted opacity-50", Children = [new UIText("/")] },
                            new Span { Class = "font-medium text-foreground tabular-nums shrink-0", Children = [new UIText(card.Id)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-0.5 shrink-0",
                        Children =
                        [
                            new Span
                            {
                                Class = "mr-1 text-[11px] text-muted tabular-nums",
                                Children = [new UIText(visPos >= 0 ? string.Format(CultureInfo.InvariantCulture, "{0} of {1}", visPos + 1, visTotal) : "")],
                            },
                            prevBtn,
                            nextBtn,
                            closeBtn,
                        ],
                    },
                ],
            };

            // ---- Properties Rows ----
            var statusRow = BuildPropRow("Status", new Div
            {
                Class = "flex items-center gap-1.5 flex-wrap",
                Children =
                [
                    BuildPropCycleButton(colName, () =>
                    {
                        int nextColIdx = (Math.Max(0, colIdx) + 1) % cols.Count;
                        o.MoveCardToColumn(cardId, cols[nextColIdx].Id);
                    }, "arc-kanban-prop-status"),
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Disabled = colIdx <= 0,
                        OnClick = _ => o.MoveCardByDelta(cardId, -1),
                        Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Disabled = colIdx >= cols.Count - 1,
                        OnClick = _ => o.MoveCardByDelta(cardId, 1),
                        Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3")],
                    },
                ],
            });

            var priorityRow = BuildPropRow("Priority", BuildPropCycleButton(PriorityLabel(card.Priority), () =>
            {
                int pIdx = Array.FindIndex(s_priorities, p => string.Equals(p.Id, card.Priority, StringComparison.Ordinal));
                var nextP = s_priorities[(Math.Max(0, pIdx) + 1) % s_priorities.Length];
                o.UpdateCard(cardId, c => c with { Priority = nextP.Id }, "set priority to " + nextP.Label);
            }, "arc-kanban-prop-priority"));

            var assigneeRow = BuildPropRow("Assignee", BuildPropCycleButton(assignee?.Name ?? "Unassigned", () =>
            {
                int aIdx = -1;
                for (int i = 0; i < people.Count; i++) if (string.Equals(people[i].Id, card.AssigneeId, StringComparison.Ordinal)) { aIdx = i; break; }
                var nextPerson = people[(Math.Max(0, aIdx) + 1) % people.Count];
                o.UpdateCard(cardId, c => c with { AssigneeId = nextPerson.Id }, "assigned it to " + nextPerson.Name);
            }, "arc-kanban-prop-assignee"));

            var labelPills = new NodeList(labels.Count);
            for (int i = 0; i < labels.Count; i++)
            {
                var lbl = labels[i];
                bool has = false;
                for (int j = 0; j < card.Labels.Count; j++) if (string.Equals(card.Labels[j], lbl.Id, StringComparison.Ordinal)) { has = true; break; }
                string lid = lbl.Id;
                string lName = lbl.Name;
                var lBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex h-6 items-center gap-1 rounded-pill border px-2 text-[11px] font-medium cursor-pointer",
                        has
                            ? "border-accent/40 bg-accent-subtle/50 text-foreground"
                            : "border-border-subtle bg-transparent text-muted hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => o.UpdateCard(cardId, c =>
                    {
                        var next = new List<string>(c.Labels);
                        if (!next.Remove(lid)) next.Add(lid);
                        return c with { Labels = next };
                    }, has ? "removed label " + lName : "added label " + lName),
                    Children =
                    [
                        new Span { Class = "inline-block size-1.5 rounded-pill", Style = "background-color: " + ResolveToneDotHex(lbl.Tone, isDark) + ";" },
                        new UIText(lbl.Name),
                    ],
                };
                lBtn.Attributes["type"] = "button";
                labelPills.Add(lBtn);
            }
            var labelsRow = BuildPropRow("Labels", new Div { Class = "flex flex-wrap items-center gap-1", Children = labelPills });

            var estimateRow = BuildPropRow("Estimate", BuildPropCycleButton(
                string.Format(CultureInfo.InvariantCulture, "{0} {1}", card.Points, card.Points == 1 ? "point" : "points"),
                () =>
                {
                    int ptIdx = Array.IndexOf(s_pointPresets, card.Points);
                    int nextPts = s_pointPresets[(Math.Max(0, ptIdx) + 1) % s_pointPresets.Length];
                    o.UpdateCard(cardId, c => c with { Points = nextPts }, string.Format(CultureInfo.InvariantCulture, "set estimate to {0} points", nextPts));
                },
                "arc-kanban-prop-estimate"));

            string? dueState = o.ResolveDueState(card.Due, card.ColumnId);
            string dueDisplay = string.IsNullOrEmpty(card.Due)
                ? "No due date"
                : dueState == "overdue" ? card.Due + " \u00b7 overdue" : dueState == "soon" ? card.Due + " \u00b7 due soon" : card.Due;
            var dueRow = BuildPropRow("Due date", BuildPropCycleButton(dueDisplay, () =>
            {
                int dIdx = Array.IndexOf(s_duePresets, card.Due ?? "");
                string nextDue = s_duePresets[(dIdx + 1) % s_duePresets.Length];
                o.UpdateCard(cardId, c => c with { Due = string.IsNullOrEmpty(nextDue) ? null : nextDue },
                    string.IsNullOrEmpty(nextDue) ? "removed the due date" : "set due date to " + nextDue);
            }, "arc-kanban-prop-due"));

            var cycleRow = BuildPropRow("Cycle", new Span
            {
                Class = "text-xs text-secondary",
                Children = [new UIText(string.Equals(card.ColumnId, "backlog", StringComparison.Ordinal)
                    ? "Not in a cycle"
                    : string.Concat(o.Cycle.Name, " \u00b7 ", o.Cycle.Start, " to ", o.Cycle.End))],
            });

            var propsSection = new Div
            {
                Class = "flex flex-col gap-0.5 border-y border-border-subtle py-2",
                Children = [statusRow, priorityRow, assigneeRow, labelsRow, estimateRow, dueRow, cycleRow],
            };

            // ---- Subtasks Checklist Section ----
            var subs = card.Subtasks ?? Array.Empty<KanbanSubtask>();
            int subsDone = 0;
            for (int i = 0; i < subs.Count; i++) if (subs[i].Done) subsDone++;

            var subNodes = new NodeList(subs.Count);
            for (int i = 0; i < subs.Count; i++)
            {
                var st = subs[i];
                string stId = st.Id;
                subNodes.Add(new Div
                {
                    Class = BlockParts.Cn("flex items-center gap-2 py-0.5", st.Done ? "opacity-65" : null),
                    Children =
                    [
                        new Checkbox
                        {
                            Checked = st.Done,
                            OnCheckedChange = _ => o.ToggleSubtask(cardId, stId),
                            Label = st.Text,
                            Class = "w-full",
                        },
                    ],
                });
            }

            string stDraft = _subtaskDraft.Value;
            void AddSub()
            {
                string t = _subtaskDraft.Peek().Trim();
                if (t.Length == 0) return;
                o.AddSubtask(cardId, t);
                _subtaskDraft.Value = "";
            }

            var subtaskSectionChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Sub-issues")] },
                        new Span
                        {
                            Class = "text-xs text-muted tabular-nums",
                            Children = [new UIText(subs.Count > 0 ? string.Format(CultureInfo.InvariantCulture, "{0}/{1}", subsDone, subs.Count) : "0")],
                        },
                    ],
                },
            };
            if (subs.Count > 0)
            {
                subtaskSectionChildren.Add(new Progress
                {
                    Value = subsDone,
                    Max = subs.Count,
                    Size = ControlSize.Small,
                    Tone = subsDone == subs.Count ? ProgressTone.Success : ProgressTone.Accent,
                });
                subtaskSectionChildren.Add(new Div { Class = "flex flex-col gap-1", Children = subNodes });
            }
            subtaskSectionChildren.Add(new Div
            {
                Class = "flex items-center gap-1.5 pt-1",
                Children =
                [
                    new Input
                    {
                        Value = stDraft,
                        ValueChanged = v => _subtaskDraft.Value = v,
                        OnSubmit = _ => AddSub(),
                        Placeholder = "Add a sub-issue...",
                        Size = ControlSize.Small,
                        Class = "flex-1",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Disabled = string.IsNullOrWhiteSpace(stDraft),
                        OnClick = _ => AddSub(),
                        Children = [new UIText("Add")],
                    },
                ],
            });

            var subtasksSection = new Div
            {
                Class = "flex flex-col gap-2",
                Children = subtaskSectionChildren,
            };
            subtasksSection.Attributes["data-slot"] = "arc-kanban-peek-subtasks";

            // ---- Linked Items Section ----
            var bodyChildren = new NodeList
            {
                new Div { Class = "text-base font-semibold tracking-tight text-foreground leading-snug", Children = [new UIText(card.Title)] },
                new Div
                {
                    Class = "text-xs text-secondary leading-relaxed",
                    Children = [new UIText(string.IsNullOrEmpty(card.Description) ? "No description added yet." : card.Description)],
                },
                propsSection,
                subtasksSection,
            };

            if (card.Links is { Count: > 0 } links)
            {
                var linkNodes = new NodeList(links.Count);
                for (int i = 0; i < links.Count; i++)
                {
                    var lnk = links[i];
                    BadgeVariant bv = lnk.State switch
                    {
                        "open" => BadgeVariant.Success,
                        "merged" => BadgeVariant.Secondary,
                        _ => BadgeVariant.Default,
                    };
                    var rowItems = new NodeList
                    {
                        BlockParts.Glyph(string.Equals(lnk.Kind, "github", StringComparison.Ordinal) ? ArcIcons.GitBranch : ArcIcons.Layers, "size-3.5 shrink-0 text-secondary"),
                        new Div
                        {
                            Class = "flex flex-1 flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(lnk.Title)] },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(lnk.Detail ?? "")] },
                            ],
                        },
                    };
                    if (!string.IsNullOrEmpty(lnk.State))
                    {
                        string stLabel = lnk.State switch { "open" => "Open", "merged" => "Merged", "draft" => "Draft", _ => lnk.State };
                        rowItems.Add(new Badge { Variant = bv, Children = [new UIText(stLabel)] });
                    }
                    linkNodes.Add(new Div
                    {
                        Class = "flex items-center gap-2.5 rounded-[9px] border border-border px-2.5 py-2 bg-surface",
                        Children = rowItems,
                    });
                }

                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Links")] },
                        new Div { Class = "flex flex-col gap-1.5", Children = linkNodes },
                    ],
                });
            }

            // ---- Activity & Comments Section ----
            var activities = o.GetCardActivity(cardId);
            var actNodes = new NodeList(activities.Count);
            for (int i = 0; i < activities.Count; i++)
            {
                var act = activities[i];
                string personName = o._personById.TryGetValue(act.PersonId, out var ap) ? ap.Name : act.PersonId;
                if (string.Equals(act.Kind, "comment", StringComparison.Ordinal))
                {
                    actNodes.Add(new Div
                    {
                        Class = "flex items-start gap-2",
                        Children =
                        [
                            new Avatar { Name = personName, Size = ControlSize.Small, Class = "size-6 text-[10px] mt-0.5" },
                            new Div
                            {
                                Class = "flex flex-1 flex-col gap-1 rounded-[10px] border border-border bg-surface p-2.5 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-baseline gap-2",
                                        Children =
                                        [
                                            new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(personName)] },
                                            new Span { Class = "text-[11px] text-muted", Children = [new UIText(act.At)] },
                                        ],
                                    },
                                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(act.Text)] },
                                ],
                            },
                        ],
                    });
                }
                else
                {
                    actNodes.Add(new Div
                    {
                        Class = "flex items-center gap-2 text-[11px] text-muted",
                        Children =
                        [
                            new Avatar { Name = personName, Size = ControlSize.Small, Class = "size-5 text-[9px]" },
                            new Span { Class = "truncate", Children = [new UIText(string.Concat(personName, " ", act.Text, " \u00b7 ", act.At))] },
                        ],
                    });
                }
            }

            string cDraft = _commentDraft.Value;
            void PostComment()
            {
                string txt = _commentDraft.Peek().Trim();
                if (txt.Length == 0) return;
                o.AddComment(cardId, txt);
                _commentDraft.Value = "";
            }

            var commentBox = new Div
            {
                Class = "flex flex-col gap-2 rounded-[10px] border border-border bg-surface p-2.5",
                Children =
                [
                    new Textarea
                    {
                        Value = cDraft,
                        ValueChanged = v => _commentDraft.Value = v,
                        Placeholder = "Leave a comment...",
                        Rows = 2,
                        Class = "border-0 p-0 text-xs bg-transparent",
                    },
                    new Div
                    {
                        Class = "flex items-center justify-end gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                Disabled = string.IsNullOrWhiteSpace(cDraft),
                                OnClick = _ => PostComment(),
                                Children = [new UIText("Comment")],
                            },
                        ],
                    },
                ],
            };

            var activitySection = new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Activity")] },
                    new Div { Class = "flex flex-col gap-2.5", Children = actNodes },
                    commentBox,
                ],
            };
            activitySection.Attributes["data-slot"] = "arc-kanban-peek-activity";
            bodyChildren.Add(activitySection);

            var scrollBody = new Div
            {
                Class = "flex flex-1 flex-col gap-3 overflow-y-auto px-4 py-3 min-h-0",
                Children = bodyChildren,
            };

            var drawer = new Div
            {
                Class = "arc-screen-drawer absolute top-2 right-2 bottom-2 z-20 flex w-[400px] max-w-[calc(100%-16px)] flex-col overflow-hidden rounded-[12px] border border-border bg-surface-raised shadow-floating",
                Role = Role.Region,
                AriaLabel = card.Id + " details",
                Children = [topBar, scrollBody],
            };
            drawer.Attributes["data-slot"] = "arc-kanban-peek";
            return drawer;
        }

        private static Div BuildPropRow(string label, Node control) => new()
        {
            Class = "grid grid-cols-[88px_minmax(0,1fr)] items-center gap-2 min-h-[24px]",
            Children =
            [
                new Span { Class = "text-xs text-muted", Children = [new UIText(label)] },
                new Div { Class = "min-w-0", Children = [control] },
            ],
        };

        private static UIButton BuildPropCycleButton(string text, Action onClick, string slot)
        {
            var btn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] px-2 -ml-2 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer transition-colors",
                OnClick = _ => onClick(),
                Children = [new UIText(text)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            return btn;
        }
    }

    /// <summary>Isolated Keyboard Shortcuts modal toggled by '?'.</summary>
    private sealed partial class ShortcutsModalLeaf : Component
    {
        private static readonly (string Keys, string Label)[] s_items =
        [
            ("Arrows", "Move between cards"),
            ("Enter", "Open focused card details"),
            ("Drag", "Move card across columns or lanes"),
            ("C", "Create new issue"),
            ("?", "Toggle keyboard shortcuts"),
            ("Esc", "Close details or cancel drag"),
        ];

        public KanbanBoard Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (!o._shortcutsOpen)
            {
                return new Div { Class = "hidden" };
            }

            var rows = new NodeList(s_items.Length);
            for (int i = 0; i < s_items.Length; i++)
            {
                rows.Add(new Div
                {
                    Class = "flex items-center justify-between gap-4 border-t border-border-subtle py-2 text-xs",
                    Children =
                    [
                        new Span { Class = "text-secondary", Children = [new UIText(s_items[i].Label)] },
                        new Kbd { Text = s_items[i].Keys },
                    ],
                });
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.ToggleShortcutsModal(false),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close shortcuts";

            var modal = new Div
            {
                Class = "absolute inset-0 z-30 flex items-center justify-center bg-scrim/60 p-4",
                OnClick = _ => o.ToggleShortcutsModal(false),
                Children =
                [
                    new Div
                    {
                        Class = "w-full max-w-[380px] rounded-[14px] border border-border bg-surface-raised p-4 shadow-floating",
                        OnClick = e => e.StopPropagation(),
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2 pb-2",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Keyboard shortcuts")] },
                                    closeBtn,
                                ],
                            },
                            new Div { Class = "flex flex-col", Children = rows },
                        ],
                    },
                ],
            };
            modal.Attributes["data-slot"] = "arc-kanban-shortcuts-modal";
            return modal;
        }
    }
}

file static class KanbanBoardTextExtensions
{
    public static UIText WithClass(this UIText text, string className)
    {
        text.Class = className;
        return text;
    }
}
