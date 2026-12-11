using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using ArcTextarea = AwA.Arc.Textarea;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Legacy directory member profile record preserved for API backwards compatibility.</summary>
public sealed record TeamDirectoryMember(
    BlockPerson Person,
    string Location,
    string Timezone,
    string ManagerId,
    string Bio,
    string[] Skills);

/// <summary>Department/team definition inside <see cref="TeamDirectory"/>.</summary>
public sealed record TeamDirectoryTeam(string Id, string Tone);

/// <summary>Office location &amp; timezone definition inside <see cref="TeamDirectory"/>.</summary>
public sealed record TeamDirectoryOffice(string Id, int UtcOffset, string Label);

/// <summary>Computed live availability status for a <see cref="TeamDirectoryPerson"/>.</summary>
public sealed record TeamDirectoryStatus(string Kind, string Label, string? ShortLabel = null);

/// <summary>Full team member profile in <see cref="TeamDirectory"/> matching official Saltmarsh dataset.</summary>
public sealed record TeamDirectoryPerson(
    string Id,
    string Name,
    string Role,
    string Team,
    string Office,
    string? City,
    int UtcOffset,
    int HoursStart,
    int HoursEnd,
    string? ManagerId,
    string Email,
    string? Phone,
    string? Pronouns,
    string Started,
    string? About,
    IReadOnlyList<string> Skills,
    string? GitHub = null,
    string? LinkedIn = null,
    string? StatusKind = null,
    string? StatusDetail = null);

/// <summary>Time-off entry displayed in the Time off page and member profile of <see cref="TeamDirectory"/>.</summary>
public sealed record TeamDirectoryTimeOff(
    string Id,
    string PersonId,
    string Kind,
    string From,
    string To,
    int Days,
    string Status,
    string? Note = null);

/// <summary>Pending workspace invite displayed beneath the People view in <see cref="TeamDirectory"/>.</summary>
public sealed record TeamDirectoryInvite(string Id, string Email, string Team);

/// <summary>
/// Full-page Team Directory workspace screen (1:1 port of official <c>uiarc.dev/components/screens/team-directory</c>):
/// <para>
/// Features the Saltmarsh workspace sidebar with office local-time clocks, favorites, and viewer away-mode toggle;
/// top header with live search (<c>/</c> shortcut), Team &amp; Status filters, Grid/List segmented switch, Undo notices,
/// and Invite popover; a single retained 60fps <see cref="DrawingSurface"/> rendering grouped People cards, sortable
/// People table, interactive orthogonal Org Chart tree with pointer drag-and-drop re-parenting, and 4-week Time Off
/// approval queue &amp; calendar timeline; plus an isolated slide-over Member Profile panel with working-hours overlap
/// chart, direct Slack message composer, manager reassignment picker, direct reports navigation, and email copy button.
/// </para>
/// </summary>
public sealed partial class TeamDirectory : Component
{
    public const string DefaultWorkspaceName = "Saltmarsh";
    public const string DefaultViewerId = "diane-foster";
    public const string TodayIso = "2026-11-12";
    public const string CalendarStartIso = "2026-11-09";
    public const int ReferenceUtcMinutes = 13 * 60 + 32; // 2026-11-12T13:32:00Z

    private static readonly DateTime s_referenceUtc = new(2026, 11, 12, 13, 32, 0, DateTimeKind.Utc);
    private static readonly int s_todayDayNum = IsoToDayNumber(TodayIso);
    private static readonly int s_calStartDayNum = IsoToDayNumber(CalendarStartIso);
    private const int CalendarDaysCount = 28;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly string[] s_months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static readonly Regex s_emailRegex = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.CultureInvariant);

    private static readonly Stroke s_borderStroke = new(1.0f);
    private static readonly Stroke s_strongStroke = new(1.5f);
    private static readonly Stroke s_focusStroke = new(2.0f);
    private static readonly Stroke s_iconStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_treeStroke = new(1.0f, StrokeCap.Square, StrokeJoin.Miter);

    // Custom Lucide & brand icons matching official team-directory_76600.js
    private static readonly SvgDocument s_iconNetwork = ParseLucideSvg(
        "<rect x=\"16\" y=\"16\" width=\"6\" height=\"6\" rx=\"1\"/><rect x=\"2\" y=\"16\" width=\"6\" height=\"6\" rx=\"1\"/>" +
        "<rect x=\"9\" y=\"2\" width=\"6\" height=\"6\" rx=\"1\"/><path d=\"M5 16v-3a1 1 0 0 1 1-1h12a1 1 0 0 1 1 1v3\"/><path d=\"M12 12V8\"/>");
    private static readonly SvgDocument s_iconUserPlus = ParseLucideSvg(
        "<path d=\"M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2\"/><circle cx=\"9\" cy=\"7\" r=\"4\"/>" +
        "<line x1=\"19\" x2=\"19\" y1=\"8\" y2=\"14\"/><line x1=\"22\" x2=\"16\" y1=\"11\" y2=\"11\"/>");
    private static readonly SvgDocument s_iconPenTool = ParseLucideSvg(
        "<path d=\"M15.707 21.293a1 1 0 0 1-1.414 0l-1.586-1.586a1 1 0 0 1 0-1.414l5.586-5.586a1 1 0 0 1 1.414 0l1.586 1.586a1 1 0 0 1 0 1.414z\"/>" +
        "<path d=\"m18 13-1.375-6.874a1 1 0 0 0-.746-.776L3.235 2.028a1 1 0 0 0-1.207 1.207L5.35 15.879a1 1 0 0 0 .776.746L13 18\"/>" +
        "<path d=\"m2.3 2.3 7.286 7.286\"/><circle cx=\"11\" cy=\"11\" r=\"2\"/>");
    private static readonly SvgDocument s_iconMegaphone = ParseLucideSvg(
        "<path d=\"M11 6a13 13 0 0 0 8.4-2.8A1 1 0 0 1 21 4v12a1 1 0 0 1-1.6.8A13 13 0 0 0 11 14H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2z\"/>" +
        "<path d=\"M6 14a12 12 0 0 0 2.4 7.2 2 2 0 0 0 3.2-2.4A8 8 0 0 1 10 14\"/><path d=\"M8 6v8\"/>");
    private static readonly SvgDocument s_iconBriefcase = ParseLucideSvg(
        "<path d=\"M16 20V4a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16\"/><rect width=\"20\" height=\"14\" x=\"2\" y=\"6\" rx=\"2\"/>");
    private static readonly SvgDocument s_iconSunrise = ParseLucideSvg(
        "<path d=\"M12 2v8\"/><path d=\"m4.93 10.93 1.41 1.41\"/><path d=\"M2 18h2\"/><path d=\"M20 18h2\"/>" +
        "<path d=\"m19.07 10.93-1.41 1.41\"/><path d=\"M22 22H2\"/><path d=\"m8 6 4-4 4 4\"/><path d=\"M16 18a4 4 0 0 0-8 0\"/>");
    private static readonly SvgDocument s_iconSunset = ParseLucideSvg(
        "<path d=\"M12 10V2\"/><path d=\"m4.93 10.93 1.41 1.41\"/><path d=\"M2 18h2\"/><path d=\"M20 18h2\"/>" +
        "<path d=\"m19.07 10.93-1.41 1.41\"/><path d=\"M22 22H2\"/><path d=\"m16 6-4 4-4-4\"/><path d=\"M16 18a4 4 0 0 0-8 0\"/>");
    private static readonly SvgDocument s_iconPlane = ParseLucideSvg(
        "<path d=\"M17.8 19.2 16 11l3.5-3.5C21 6 21.5 4 21 3c-1-.5-3 0-4.5 1.5L13 8 4.8 6.2c-.5-.1-.9.1-1.1.5l-.3.5c-.2.5-.1 1 .3 1.3L9 12l-2 3H4l-1 1 3 2 2 3 1-1v-3l3-2 3.5 5.3c.3.4.8.5 1.3.3l.5-.2c.4-.3.6-.7.5-1.2z\"/>");
    private static readonly SvgDocument s_iconCalendarClock = ParseLucideSvg(
        "<path d=\"M16 14v2.2l1.6 1\"/><path d=\"M16 2v3\"/><path d=\"M21 7.338V5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h2.338\"/>" +
        "<path d=\"M3 9h5.859\"/><path d=\"M8 2v3\"/><circle cx=\"16\" cy=\"16\" r=\"6\"/>");
    private static readonly SvgDocument s_iconCircleDashed = ParseLucideSvg(
        "<path d=\"M10.1 2.182a10 10 0 0 1 3.8 0\"/><path d=\"M13.9 21.818a10 10 0 0 1-3.8 0\"/>" +
        "<path d=\"M17.609 3.721a10 10 0 0 1 2.69 2.7\"/><path d=\"M2.182 13.9a10 10 0 0 1 0-3.8\"/>" +
        "<path d=\"M20.279 17.609a10 10 0 0 1-2.7 2.69\"/><path d=\"M21.818 10.1a10 10 0 0 1 0 3.8\"/>" +
        "<path d=\"M3.721 6.391a10 10 0 0 1 2.7-2.69\"/><path d=\"M6.391 20.279a10 10 0 0 1-2.69-2.7\"/>");
    private static readonly SvgDocument s_iconGitHub = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"currentColor\">" +
        "<path d=\"M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12\"/></svg>");
    private static readonly SvgDocument s_iconLinkedIn = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"#0A66C2\">" +
        "<path d=\"M20.447 20.452h-3.554v-5.569c0-1.328-.027-3.037-1.852-3.037-1.853 0-2.136 1.445-2.136 2.939v5.667H9.351V9h3.414v1.561h.046c.477-.9 1.637-1.85 3.37-1.85 3.601 0 4.267 2.37 4.267 5.455v6.286zM5.337 7.433c-1.144 0-2.063-.926-2.063-2.065 0-1.138.92-2.063 2.063-2.063 1.14 0 2.064.925 2.064 2.063 0 1.139-.925 2.065-2.064 2.065zm1.782 13.019H3.555V9h3.564v11.452zM22.225 0H1.771C.792 0 0 .774 0 1.729v20.542C0 23.227.792 24 1.771 24h20.451C23.2 24 24 23.227 24 22.271V1.729C24 .774 23.2 0 22.222 0h.003z\"/></svg>");
    private static readonly SvgDocument s_iconSlack = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">" +
        "<path fill=\"#E01E5A\" d=\"M5.04 15.17a2.53 2.53 0 1 1-2.52-2.53h2.52v2.53zm1.27 0a2.53 2.53 0 0 1 5.05 0v6.31a2.53 2.53 0 1 1-5.05 0v-6.31z\"/>" +
        "<path fill=\"#36C5F0\" d=\"M8.83 5.04a2.53 2.53 0 1 1 2.53-2.52v2.52H8.83zm0 1.27a2.53 2.53 0 0 1 0 5.05H2.52a2.53 2.53 0 0 1 0-5.05h6.31z\"/>" +
        "<path fill=\"#2EB67D\" d=\"M18.96 8.83a2.53 2.53 0 1 1 2.52 2.53h-2.52V8.83zm-1.27 0a2.53 2.53 0 0 1-5.05 0V2.52a2.53 2.53 0 1 1 5.05 0v6.31z\"/>" +
        "<path fill=\"#ECB22E\" d=\"M15.17 18.96a2.53 2.53 0 1 1-2.53 2.52v-2.52h2.53zm0-1.27a2.53 2.53 0 0 1 0-5.05h6.31a2.53 2.53 0 1 1 0 5.05h-6.31z\"/></svg>");

    /// <summary>Official Saltmarsh departments/teams.</summary>
    public static IReadOnlyList<TeamDirectoryTeam> AllTeams { get; } =
    [
        new("Engineering", "sky"),
        new("Design", "orchid"),
        new("Go-to-market", "teal"),
        new("Operations", "amber"),
    ];

    /// <summary>Official Saltmarsh offices with UTC offsets.</summary>
    public static IReadOnlyList<TeamDirectoryOffice> AllOffices { get; } =
    [
        new("Zürich", 1, "Zürich"),
        new("London", 0, "London"),
        new("New York", -5, "New York"),
        new("Remote", 0, "Remote"),
    ];

    /// <summary>Status filter choices matching official team-directory.</summary>
    public static IReadOnlyList<(string Value, string Label)> StatusFilters { get; } =
    [
        ("any", "Anyone"),
        ("available", "Available"),
        ("meeting", "In a meeting"),
        ("offline", "Offline"),
        ("out", "Out of office"),
        ("joining", "Starting soon"),
    ];

    /// <summary>Official 16-member Saltmarsh directory dataset.</summary>
    public static IReadOnlyList<TeamDirectoryPerson> DefaultPeople { get; } = CreateDefaultPeople();

    /// <summary>Official 7-item time-off dataset.</summary>
    public static IReadOnlyList<TeamDirectoryTimeOff> DefaultTimeOff { get; } = CreateDefaultTimeOff();

    // Isolated reactive states (NEVER read inside TeamDirectory.Build() -> 0 root rebuilds!)
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _headerVersion = new(0);
    private readonly State<int> _profileVersion = new(0);
    private readonly State<int> _inviteVersion = new(0);
    private readonly State<string> _peopleCountText = new("16");
    private readonly State<string> _pendingCountText = new("2");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _searchInputRef = new();

    // Cached delegates (zero per-frame / per-build allocations)
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<KeyEvent> _rootKeyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // Mutable workspace state
    private readonly List<TeamDirectoryPerson> _people = new();
    private readonly List<TeamDirectoryTimeOff> _timeOff = new();
    private readonly List<TeamDirectoryInvite> _invites = new();
    private readonly HashSet<string> _favorites = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _selAnimCur = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _selAnimVel = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _barPulseCur = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _barPulseVel = new(StringComparer.Ordinal);

    private string _activePage = "people"; // "people", "org", "timeoff"
    private string _activeView = "grid"; // "grid", "list"
    private string _selectedId = "marcus-johnson";
    private bool _profileOpen;
    private bool _inviteOpen;
    private string _searchQuery = "";
    private string _teamFilter = "all";
    private string _officeFilter = "all";
    private string _statusFilter = "any";
    private string _sortKey = "name"; // "name", "team", "office", "started"
    private int _sortDir = 1;
    private bool _viewerAway;
    private string? _openHeaderMenu; // null, "team", "status"
    private bool _managerPickerOpen;
    private bool _composeOpen;
    private string _composeDraft = "";
    private string? _composeSentMessage;
    private string? _noticeText;
    private Action? _noticeUndo;
    private int _inviteSeq;

    // Pointer hover, focus, and Org Chart drag-to-reparent state
    private string? _hoveredHitKey;
    private string? _focusedPersonId;
    private bool _surfaceFocused;

    private string? _pendingDragPersonId;
    private string? _dragPersonId;
    private long _dragPointerId = -1;
    private Point _dragStartLocal;
    private Point _dragCurrentLocal;
    private bool _dragActive;
    private string? _dragOverTargetId;
    private readonly HashSet<string> _dragDisallowedIds = new(StringComparer.Ordinal);

    // Hit-test geometry recorded during Paint (surface-local coordinates)
    private readonly List<PersonHit> _personHits = new();
    private readonly List<SortHeaderHit> _sortHeaderHits = new();
    private readonly List<TimeOffActionHit> _timeOffActionHits = new();
    private readonly List<TimeOffRowHit> _timeOffRowHits = new();
    private readonly List<InviteRevokeHit> _inviteRevokeHits = new();
    private Rect _clearFiltersRect;
    private bool _hasClearFiltersRect;

    // Animation loop & layout bookkeeping
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private float _lastMeasuredHeight = -1f;

    // Cached TextLayout, path builder & avatar color caches
    private readonly PathBuilder _pathBuilder = new();
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<string, AvatarColors> _avatarColorCache = new(StringComparer.Ordinal);
    private bool _avatarCacheDark;
    private bool _avatarCacheInitialized;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public TeamDirectory()
    {
        _paintDelegate = PaintWorkspace;
        _measureDelegate = MeasureWorkspace;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerLeaveDelegate = _ => HandlePointerLeave();
        _pointerDownDelegate = HandlePointerDown;
        _pointerUpDelegate = HandlePointerUp;
        _pointerCancelDelegate = _ => CancelDrag();
        _keyDownDelegate = HandleSurfaceKeyDown;
        _rootKeyDownDelegate = HandleRootKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Props ----

    /// <summary>Accessible title preserved for backwards compatibility.</summary>
    public string Title { get; set; } = "Team directory";

    /// <summary>Workspace name displayed in sidebar and header breadcrumb (defaults to <c>"Saltmarsh"</c>).</summary>
    public string WorkspaceName { get; set; } = DefaultWorkspaceName;

    /// <summary>Current signed-in viewer ID (defaults to <c>"diane-foster"</c>).</summary>
    public string ViewerId { get; set; } = DefaultViewerId;

    /// <summary>Initial active page (<c>"people"</c>, <c>"org"</c>, or <c>"timeoff"</c>).</summary>
    public string DefaultPage { get; set; } = "people";

    /// <summary>Initial people layout (<c>"grid"</c> or <c>"list"</c>).</summary>
    public string DefaultView { get; set; } = "grid";

    /// <summary>Initial selected person ID (defaults to <c>"marcus-johnson"</c>).</summary>
    public string DefaultSelectedId { get; set; } = "marcus-johnson";

    /// <summary>Whether the right member profile drawer starts open (defaults to <c>false</c>).</summary>
    public bool DefaultProfileOpen { get; set; }

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked when a person is selected (<c>(id, name, team)</c>).</summary>
    public Action<string, string, string>? OnPersonSelect { get; set; }

    /// <summary>Invoked when a new workspace invite is sent (<c>(email, team)</c>).</summary>
    public Action<string, string>? OnInvite { get; set; }

    /// <summary>Invoked when a person's manager changes (<c>(personId, newManagerId)</c>).</summary>
    public Action<string, string>? OnManagerChange { get; set; }

    /// <summary>Invoked when a time-off request is approved or declined (<c>(requestId, decision)</c>).</summary>
    public Action<string, string>? OnTimeOffDecision { get; set; }

    /// <summary>Invoked once when mounted for programmatic control or test inspection.</summary>
    public Action<TeamDirectory>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the outer screen root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Inspection Properties ----

    public string ActivePage => _activePage;
    public string ActiveView => _activeView;
    public string SelectedPersonId => _selectedId;
    public bool ProfileOpen => _profileOpen;
    public bool InviteOpen => _inviteOpen;
    public string SearchQuery => _searchQuery;
    public string TeamFilter => _teamFilter;
    public string OfficeFilter => _officeFilter;
    public string StatusFilter => _statusFilter;
    public string SortKey => _sortKey;
    public int SortDir => _sortDir;
    public bool ViewerAway => _viewerAway;
    public string? NoticeText => _noticeText;
    public bool HasNoticeUndo => _noticeUndo is not null;
    public IReadOnlyList<TeamDirectoryPerson> People => _people;
    public IReadOnlyList<TeamDirectoryTimeOff> TimeOffRequests => _timeOff;
    public IReadOnlyList<TeamDirectoryInvite> PendingInvites => _invites;
    public IReadOnlyCollection<string> Favorites => _favorites;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public Interactive Commands (0 Root Rebuilds)

    /// <summary>Switches the active page (<c>"people"</c>, <c>"org"</c>, or <c>"timeoff"</c>) with 0 root rebuilds.</summary>
    public void SetPage(string page)
    {
        EnsureInitialized();
        string normalized = page switch
        {
            "org" or "timeoff" or "people" => page,
            _ => "people",
        };
        if (string.Equals(_activePage, normalized, StringComparison.Ordinal)) return;

        _activePage = normalized;
        _openHeaderMenu = null;
        CancelDrag();
        BumpSidebar();
        BumpHeader();
        _announcement.Value = "Showing " + (normalized == "org" ? "Org chart" : normalized == "timeoff" ? "Time off" : "People");
        InvalidateSurfaceLayout();
    }

    /// <summary>Switches the People view layout between <c>"grid"</c> and <c>"list"</c> with 0 root rebuilds.</summary>
    public void SetView(string view)
    {
        EnsureInitialized();
        string normalized = string.Equals(view, "list", StringComparison.Ordinal) ? "list" : "grid";
        if (string.Equals(_activeView, normalized, StringComparison.Ordinal)) return;

        _activeView = normalized;
        _openHeaderMenu = null;
        BumpHeader();
        _announcement.Value = "Switched people layout to " + normalized;
        InvalidateSurfaceLayout();
    }

    /// <summary>Updates the live search query with 0 root rebuilds.</summary>
    public void SetSearchQuery(string query)
    {
        EnsureInitialized();
        string next = query ?? "";
        if (string.Equals(_searchQuery, next, StringComparison.Ordinal)) return;

        _searchQuery = next;
        BumpHeader();
        InvalidateSurfaceLayout();
    }

    /// <summary>Filters the People view by team (<c>"all"</c> or team name) with 0 root rebuilds.</summary>
    public void SetTeamFilter(string team)
    {
        EnsureInitialized();
        string next = string.IsNullOrEmpty(team) ? "all" : team;
        _teamFilter = next;
        _openHeaderMenu = null;
        BumpHeader();
        _announcement.Value = next == "all" ? "Showing all teams" : "Filtered directory to " + next;
        InvalidateSurfaceLayout();
    }

    /// <summary>Filters the People view by office (toggling off if already active when <paramref name="toggle"/> is true).</summary>
    public void SetOfficeFilter(string office, bool toggle = true)
    {
        EnsureInitialized();
        string next = toggle && string.Equals(_officeFilter, office, StringComparison.Ordinal) ? "all" : office;
        _officeFilter = string.IsNullOrEmpty(next) ? "all" : next;
        if (_activePage != "people")
        {
            _activePage = "people";
        }
        _openHeaderMenu = null;
        BumpSidebar();
        BumpHeader();
        _announcement.Value = _officeFilter == "all" ? "Cleared office filter" : "Filtered directory to " + _officeFilter;
        InvalidateSurfaceLayout();
    }

    /// <summary>Filters the People view by availability status (<c>"any"</c>, <c>"available"</c>, <c>"meeting"</c>, <c>"offline"</c>, <c>"out"</c>, <c>"joining"</c>).</summary>
    public void SetStatusFilter(string status)
    {
        EnsureInitialized();
        string next = string.IsNullOrEmpty(status) ? "any" : status;
        _statusFilter = next;
        _openHeaderMenu = null;
        BumpHeader();
        _announcement.Value = next == "any" ? "Showing anyone" : "Filtered status to " + next;
        InvalidateSurfaceLayout();
    }

    /// <summary>Resets search, team, office, and status filters with 0 root rebuilds.</summary>
    public void ClearFilters()
    {
        EnsureInitialized();
        _searchQuery = "";
        _teamFilter = "all";
        _officeFilter = "all";
        _statusFilter = "any";
        _openHeaderMenu = null;
        BumpSidebar();
        BumpHeader();
        _announcement.Value = "Cleared all directory filters";
        InvalidateSurfaceLayout();
    }

    /// <summary>Toggles or switches table sorting in the People List view.</summary>
    public void ToggleSort(string key)
    {
        EnsureInitialized();
        if (string.Equals(_sortKey, key, StringComparison.Ordinal))
        {
            _sortDir = -_sortDir;
        }
        else
        {
            _sortKey = key;
            _sortDir = 1;
        }
        _announcement.Value = "Sorted by " + key + (_sortDir == 1 ? " ascending" : " descending");
        InvalidateSurfaceLayout();
    }

    /// <summary>Selects a person and optionally opens the slide-over profile drawer with 0 root rebuilds.</summary>
    public void SelectPerson(string personId, bool openProfile = true)
    {
        EnsureInitialized();
        var person = FindPerson(personId);
        if (person is null) return;

        bool changed = !string.Equals(_selectedId, person.Id, StringComparison.Ordinal);
        _selectedId = person.Id;
        _focusedPersonId = person.Id;
        if (changed)
        {
            _composeOpen = false;
            _composeDraft = "";
            _composeSentMessage = null;
            _managerPickerOpen = false;
        }
        if (openProfile)
        {
            _profileOpen = true;
            _inviteOpen = false;
            _openHeaderMenu = null;
        }

        OnPersonSelect?.Invoke(person.Id, person.Name, person.Team);

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        if (!animate)
        {
            SnapSelectionAnimations();
        }
        BumpSidebar();
        BumpProfile();
        if (_inviteOpen) BumpInvite();
        _announcement.Value = "Viewing profile of " + person.Name;
        TriggerRender(animate, layoutChanged: false);
    }

    /// <summary>Opens the right profile drawer for the specified or currently selected person.</summary>
    public void OpenProfile(string? personId = null)
    {
        EnsureInitialized();
        if (!string.IsNullOrEmpty(personId))
        {
            SelectPerson(personId, openProfile: true);
            return;
        }
        _profileOpen = true;
        _inviteOpen = false;
        _openHeaderMenu = null;
        BumpProfile();
        InvalidateSurfacePaint();
    }

    /// <summary>Closes the right profile drawer with 0 root rebuilds.</summary>
    public void CloseProfile()
    {
        if (!_profileOpen) return;
        _profileOpen = false;
        _composeOpen = false;
        _managerPickerOpen = false;
        BumpProfile();
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        if (!animate) SnapSelectionAnimations();
        TriggerRender(animate, layoutChanged: false);
    }

    /// <summary>Toggles whether a person is starred in Favorites.</summary>
    public void ToggleFavorite(string personId)
    {
        EnsureInitialized();
        var person = FindPerson(personId);
        if (person is null) return;

        bool added;
        if (!_favorites.Add(person.Id))
        {
            _favorites.Remove(person.Id);
            added = false;
        }
        else
        {
            added = true;
        }

        BumpSidebar();
        BumpProfile();
        InvalidateSurfacePaint();
        _announcement.Value = added
            ? "Added " + person.Name + " to favorites"
            : "Removed " + person.Name + " from favorites";
    }

    /// <summary>Toggles the current viewer's "Appear away" mode, updating status &amp; office working counts live.</summary>
    public void ToggleViewerAway()
    {
        EnsureInitialized();
        _viewerAway = !_viewerAway;
        BumpSidebar();
        BumpHeader();
        BumpProfile();
        InvalidateSurfacePaint();
        _announcement.Value = _viewerAway ? "You now appear away" : "You are back online";
    }

    /// <summary>Reassigns a person's manager (inheriting the new manager's team if non-root) and registers an Undo notice.</summary>
    public void ChangeManager(string personId, string newManagerId)
    {
        EnsureInitialized();
        int pIdx = FindPersonIndex(personId);
        var target = FindPerson(newManagerId);
        if (pIdx < 0 || target is null) return;

        var person = _people[pIdx];
        if (string.Equals(person.Id, target.Id, StringComparison.Ordinal)) return;
        if (string.Equals(person.ManagerId, target.Id, StringComparison.Ordinal)) return;
        if (IsDescendantOf(target.Id, person.Id)) return;

        var snapshot = new List<TeamDirectoryPerson>(_people);
        string nextTeam = target.ManagerId is not null ? target.Team : person.Team;
        _people[pIdx] = person with { ManagerId = target.Id, Team = nextTeam };
        _managerPickerOpen = false;

        OnManagerChange?.Invoke(person.Id, target.Id);
        ShowNotice(
            string.Concat(FirstName(person.Name), " now reports to ", FirstName(target.Name)),
            () =>
            {
                _people.Clear();
                _people.AddRange(snapshot);
                BumpSidebar();
                BumpHeader();
                BumpProfile();
                InvalidateSurfaceLayout();
            });

        BumpSidebar();
        BumpHeader();
        BumpProfile();
        InvalidateSurfaceLayout();
    }

    /// <summary>Approves or declines a pending time-off request with Undo support and 0 root rebuilds.</summary>
    public void DecideTimeOff(string requestId, string decision)
    {
        EnsureInitialized();
        int idx = FindTimeOffIndex(requestId);
        if (idx < 0) return;
        var req = _timeOff[idx];
        var person = FindPerson(req.PersonId);
        if (person is null) return;

        bool approve = string.Equals(decision, "approve", StringComparison.OrdinalIgnoreCase);
        var snapshot = new List<TeamDirectoryTimeOff>(_timeOff);

        if (approve)
        {
            _timeOff[idx] = req with { Status = "approved" };
        }
        else
        {
            _timeOff.RemoveAt(idx);
        }

        OnTimeOffDecision?.Invoke(req.Id, approve ? "approve" : "decline");
        SyncCounts();
        ShowNotice(
            string.Concat(approve ? "Approved " : "Declined ", FirstName(person.Name), "'s ", req.Kind.ToLowerInvariant()),
            () =>
            {
                _timeOff.Clear();
                _timeOff.AddRange(snapshot);
                SyncCounts();
                BumpHeader();
                BumpProfile();
                InvalidateSurfaceLayout();
            });

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        if (animate && approve)
        {
            _barPulseCur[req.Id] = 1.0;
            _barPulseVel[req.Id] = 0.0;
        }
        BumpHeader();
        BumpProfile();
        TriggerRender(animate && approve, layoutChanged: true);
    }

    /// <summary>Opens the Invite someone popover with 0 root rebuilds.</summary>
    public void OpenInvite()
    {
        EnsureInitialized();
        _inviteOpen = true;
        _openHeaderMenu = null;
        BumpInvite();
    }

    /// <summary>Closes the Invite someone popover with 0 root rebuilds.</summary>
    public void CloseInvite()
    {
        if (!_inviteOpen) return;
        _inviteOpen = false;
        BumpInvite();
    }

    /// <summary>Validates and sends a workspace invite, appending it to Pending invites with Undo support.</summary>
    public bool SendInvite(string email, string team) => SendInvite(email, team, out _);

    /// <summary>Validates and sends a workspace invite, appending it to Pending invites with Undo support.</summary>
    public bool SendInvite(string email, string team, out string? error)
    {
        EnsureInitialized();
        string trimmed = (email ?? "").Trim();
        if (!s_emailRegex.IsMatch(trimmed))
        {
            error = "Enter a work email, like name@company.com";
            return false;
        }

        string normalizedTeam = IsKnownTeam(team) ? team : "Engineering";
        var inv = new TeamDirectoryInvite("inv-" + (++_inviteSeq).ToString(CultureInfo.InvariantCulture), trimmed, normalizedTeam);
        _invites.Add(inv);
        _inviteOpen = false;

        OnInvite?.Invoke(inv.Email, inv.Team);
        ShowNotice("Invite sent to " + inv.Email, () =>
        {
            _invites.RemoveAll(x => string.Equals(x.Id, inv.Id, StringComparison.Ordinal));
            InvalidateSurfaceLayout();
        });

        BumpInvite();
        BumpHeader();
        InvalidateSurfaceLayout();
        error = null;
        return true;
    }

    /// <summary>Revokes a pending workspace invite.</summary>
    public void RevokeInvite(string inviteId)
    {
        EnsureInitialized();
        int idx = _invites.FindIndex(x => string.Equals(x.Id, inviteId, StringComparison.Ordinal));
        if (idx < 0) return;
        var removed = _invites[idx];
        _invites.RemoveAt(idx);
        ShowNotice("Revoked the invite to " + removed.Email, null);
        BumpHeader();
        InvalidateSurfaceLayout();
    }

    /// <summary>Runs the Undo action for the current header notice (if any) and clears it.</summary>
    public void UndoNotice()
    {
        var undo = _noticeUndo;
        _noticeText = null;
        _noticeUndo = null;
        undo?.Invoke();
        BumpHeader();
        _announcement.Value = "Undid last action";
    }

    /// <summary>Dismisses the active header notice.</summary>
    public void DismissNotice()
    {
        if (_noticeText is null) return;
        _noticeText = null;
        _noticeUndo = null;
        BumpHeader();
    }

    /// <summary>Sends a demo direct Slack message from the member profile composer.</summary>
    public void SendDirectMessage(string personId, string body)
    {
        EnsureInitialized();
        var person = FindPerson(personId);
        string trimmed = (body ?? "").Trim();
        if (person is null || trimmed.Length == 0) return;

        string first = FirstName(person.Name);
        _composeDraft = "";
        _composeOpen = false;
        _composeSentMessage = "Sent to " + first + " in Slack. This demo does not deliver messages.";
        BumpProfile();
        _announcement.Value = _composeSentMessage;
    }

    /// <summary>Switches to the People page and focuses the search input.</summary>
    public void FocusSearch()
    {
        EnsureInitialized();
        if (_activePage != "people")
        {
            SetPage("people");
        }
        _searchInputRef.Current?.Focus();
    }

    // ---- Internal Test Geometry Accessors ----

    internal bool TryGetPersonCardRect(string personId, out Rect rect)
    {
        for (int i = 0; i < _personHits.Count; i++)
        {
            if (string.Equals(_personHits[i].PersonId, personId, StringComparison.Ordinal))
            {
                rect = _personHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetOrgNodeRect(string personId, out Rect rect)
        => TryGetPersonCardRect(personId, out rect);

    internal bool TryGetSortHeaderRect(string key, out Rect rect)
    {
        for (int i = 0; i < _sortHeaderHits.Count; i++)
        {
            if (string.Equals(_sortHeaderHits[i].Key, key, StringComparison.Ordinal))
            {
                rect = _sortHeaderHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetTimeOffActionRect(string requestId, string action, out Rect rect)
    {
        for (int i = 0; i < _timeOffActionHits.Count; i++)
        {
            if (string.Equals(_timeOffActionHits[i].RequestId, requestId, StringComparison.Ordinal)
                && string.Equals(_timeOffActionHits[i].Action, action, StringComparison.OrdinalIgnoreCase))
            {
                rect = _timeOffActionHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetTimeOffRowRect(string requestId, out Rect rect)
    {
        for (int i = 0; i < _timeOffRowHits.Count; i++)
        {
            if (string.Equals(_timeOffRowHits[i].RequestId, requestId, StringComparison.Ordinal))
            {
                rect = _timeOffRowHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetClearFiltersRect(out Rect rect)
    {
        rect = _clearFiltersRect;
        return _hasClearFiltersRect;
    }

    internal bool TryGetRevokeInviteRect(string inviteId, out Rect rect)
    {
        for (int i = 0; i < _inviteRevokeHits.Count; i++)
        {
            if (string.Equals(_inviteRevokeHits[i].InviteId, inviteId, StringComparison.Ordinal))
            {
                rect = _inviteRevokeHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Lifecycle & Root Build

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

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = false,
            Class = "block w-full select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Team directory workspace",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        surface.Attributes["data-slot"] = "arc-team-canvas";

        var mainScroll = new Div
        {
            Class = "flex-1 min-w-0 min-h-0 overflow-y-auto bg-background",
            Children = [surface],
        };

        var centerCol = new Div
        {
            Class = "flex flex-1 min-w-0 flex-col bg-background",
            Children =
            [
                new HeaderLeaf { Owner = this, HeaderVersion = _headerVersion },
                mainScroll,
            ],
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

        // Right slide-over profile drawer & Invite popover placed AFTER centerCol in DOM order for reliable hit-testing
        var root = new Div
        {
            OnKeyDown = _rootKeyDownDelegate,
            Children =
            [
                new SidebarLeaf
                {
                    Owner = this,
                    SidebarVersion = _sidebarVersion,
                    PeopleCountText = _peopleCountText,
                    PendingCountText = _pendingCountText,
                },
                centerCol,
                new ProfilePanelLeaf { Owner = this, ProfileVersion = _profileVersion },
                new InvitePopoverLeaf { Owner = this, InviteVersion = _inviteVersion },
                announcer,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-screen-team-directory",
            "relative flex w-full h-[760px] flex-row overflow-hidden rounded-[16px] border border-border bg-background text-foreground",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Initialization & State Helpers

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _people.Clear();
        _people.AddRange(DefaultPeople);

        _timeOff.Clear();
        _timeOff.AddRange(DefaultTimeOff);

        _favorites.Clear();
        if (FindPerson("nathan-cole") is not null) _favorites.Add("nathan-cole");
        if (FindPerson("jasmine-brooks") is not null) _favorites.Add("jasmine-brooks");

        _activePage = DefaultPage is "org" or "timeoff" ? DefaultPage : "people";
        _activeView = string.Equals(DefaultView, "list", StringComparison.Ordinal) ? "list" : "grid";
        _selectedId = FindPerson(DefaultSelectedId) is not null ? DefaultSelectedId : _people[0].Id;
        _focusedPersonId = _selectedId;
        _profileOpen = DefaultProfileOpen;

        SnapSelectionAnimations();
        SyncCounts();
    }

    private void SyncCounts()
    {
        _peopleCountText.Value = _people.Count.ToString(CultureInfo.InvariantCulture);
        int pending = CountPendingTimeOff();
        _pendingCountText.Value = pending > 0 ? pending.ToString(CultureInfo.InvariantCulture) : "";
    }

    private void ShowNotice(string text, Action? undo)
    {
        _noticeText = text;
        _noticeUndo = undo;
        _announcement.Value = text;
    }

    private void SnapSelectionAnimations()
    {
        for (int i = 0; i < _people.Count; i++)
        {
            string id = _people[i].Id;
            _selAnimCur[id] = _profileOpen && string.Equals(id, _selectedId, StringComparison.Ordinal) ? 1.0 : 0.0;
            _selAnimVel[id] = 0.0;
        }
    }

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpHeader() => _headerVersion.Value = _headerVersion.Peek() + 1;
    private void BumpProfile() => _profileVersion.Value = _profileVersion.Peek() + 1;
    private void BumpInvite() => _inviteVersion.Value = _inviteVersion.Peek() + 1;

    private void TriggerRender(bool animate, bool layoutChanged)
    {
        if (layoutChanged) InvalidateSurfaceLayout();
        else InvalidateSurfacePaint();
        if (animate) EnsureLoop();
    }

    // ----------------------------------------------------------------- 60Hz Zero-Idle Animation Loop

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
        if (dt <= 0.0005 || dt > 0.05) dt = 0.016;

        FrameTickCount++;
        bool anyMoving = false;
        var snappy = ArcMotionPresets.Snappy;
        var smooth = ArcMotionPresets.Smooth;

        for (int i = 0; i < _people.Count; i++)
        {
            string id = _people[i].Id;
            double cur = _selAnimCur.GetValueOrDefault(id);
            double vel = _selAnimVel.GetValueOrDefault(id);
            double tgt = _profileOpen && string.Equals(id, _selectedId, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (StepSpring(ref cur, ref vel, tgt, dt, snappy, 0.003, 0.01))
            {
                anyMoving = true;
            }
            _selAnimCur[id] = cur;
            _selAnimVel[id] = vel;
        }

        if (_barPulseCur.Count > 0)
        {
            var keys = new List<string>(_barPulseCur.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string id = keys[i];
                double cur = _barPulseCur[id];
                double vel = _barPulseVel.GetValueOrDefault(id);
                if (StepSpring(ref cur, ref vel, 0.0, dt, smooth, 0.003, 0.01))
                {
                    anyMoving = true;
                    _barPulseCur[id] = cur;
                    _barPulseVel[id] = vel;
                }
                else
                {
                    _barPulseCur.Remove(id);
                    _barPulseVel.Remove(id);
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
        double acc = (-spec.Stiffness * disp - spec.Damping * velocity) / spec.Mass;
        velocity += acc * dt;
        value += velocity * dt;
        if (Math.Abs(value - target) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    // ----------------------------------------------------------------- Measure & Paint (Single DrawingSurface)

    private Size MeasureWorkspace(DrawingSurfaceMeasureContext ctx)
    {
        EnsureInitialized();
        float availW = ctx.AvailableWidth > 0f && float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 760f;
        float h = EstimateContentHeight(availW);
        _lastMeasuredHeight = h;
        return new Size(availW, h);
    }

    private float EstimateContentHeight(float availW)
    {
        bool compact = availW < 540f;
        float padX = compact ? 16f : 24f;
        float contentW = MathF.Max(220f, availW - padX * 2f);
        float y = compact ? 14f : 20f;

        if (_activePage == "org")
        {
            y += EstimateOrgHeight(contentW);
        }
        else if (_activePage == "timeoff")
        {
            y += EstimateTimeOffHeight(contentW);
        }
        else
        {
            var filtered = GetFilteredPeople();
            if (filtered.Count == 0)
            {
                y += 126f;
            }
            else if (_activeView == "list")
            {
                y += 38f + filtered.Count * 52f + 16f;
            }
            else
            {
                var groups = GetGroupedPeople(filtered);
                int cols = ComputeGridColumns(contentW);
                const float cardH = 102f;
                const float gap = 8f;
                for (int g = 0; g < groups.Count; g++)
                {
                    int rows = (groups[g].People.Count + cols - 1) / cols;
                    y += 28f + rows * cardH + Math.Max(0, rows - 1) * gap + 24f;
                }
            }

            if (_invites.Count > 0)
            {
                y += 28f + _invites.Count * 62f + 12f;
            }
        }

        return MathF.Max(520f, y + 28f);
    }

    private float EstimateOrgHeight(float contentW)
    {
        var root = FindOrgRoot();
        if (root is null) return 200f;
        var leads = GetDirectReports(root.Id);
        int colCount = contentW >= 740f ? Math.Max(1, leads.Count) : contentW >= 460f ? 2 : 1;

        float h = 56f + 20f; // root node + stem
        if (colCount >= leads.Count)
        {
            float maxColH = 0f;
            for (int i = 0; i < leads.Count; i++)
            {
                float colH = 26f + CountSubtreeNodes(leads[i].Id) * 52f;
                if (colH > maxColH) maxColH = colH;
            }
            h += 20f + maxColH;
        }
        else
        {
            int rows = (leads.Count + colCount - 1) / colCount;
            for (int r = 0; r < rows; r++)
            {
                float rowMax = 0f;
                for (int c = 0; c < colCount; c++)
                {
                    int idx = r * colCount + c;
                    if (idx >= leads.Count) break;
                    float colH = 26f + CountSubtreeNodes(leads[idx].Id) * 52f;
                    if (colH > rowMax) rowMax = colH;
                }
                h += rowMax + 24f;
            }
        }
        return h + 56f;
    }

    private float EstimateTimeOffHeight(float contentW)
    {
        bool narrow = contentW < 540f;
        int pendingCount = CountPendingTimeOff();
        int calRows = GetCalendarTimeOff().Count;
        int approvedCount = GetUpcomingApprovedTimeOff().Count;

        float h = 28f; // Waiting for you header
        if (pendingCount == 0)
        {
            h += 34f;
        }
        else
        {
            for (int i = 0; i < _timeOff.Count; i++)
            {
                if (_timeOff[i].Status != "pending") continue;
                bool hasNote = !string.IsNullOrEmpty(_timeOff[i].Note);
                h += (narrow ? (hasNote ? 114f : 92f) : (hasNote ? 82f : 64f)) + 8f;
            }
        }
        h += 24f; // section gap
        h += 28f + 32f + Math.Max(1, calRows) * 38f + 16f; // calendar
        h += 24f; // section gap
        h += 28f + Math.Max(1, approvedCount) * 52f + 16f; // approved list
        return h;
    }

    private void PaintWorkspace(DrawingSurfacePaintContext ctx)
    {
        EnsureInitialized();
        PaintCount++;

        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.Tokens;
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureTextEngine(engine, isDark);

        _personHits.Clear();
        _sortHeaderHits.Clear();
        _timeOffActionHits.Clear();
        _timeOffRowHits.Clear();
        _inviteRevokeHits.Clear();
        _hasClearFiltersRect = false;

        dc.FillRect(bounds, tokens.Background);

        bool compact = bounds.Width < 540f;
        float padX = compact ? 16f : 24f;
        float x = bounds.Left + padX;
        float y = bounds.Top + (compact ? 14f : 20f);
        float w = MathF.Max(200f, bounds.Width - padX * 2f);

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);

        if (_activePage == "org")
        {
            y = PaintOrgView(dc, engine, tokens, isDark, bounds, x, y, w, paintFg, paintSec, paintMuted);
        }
        else if (_activePage == "timeoff")
        {
            y = PaintTimeOffView(dc, engine, tokens, isDark, bounds, x, y, w, paintFg, paintSec, paintMuted);
        }
        else
        {
            y = PaintPeopleView(dc, engine, tokens, isDark, bounds, x, y, w, paintFg, paintSec, paintMuted);
        }

        float usedHeight = MathF.Max(520f, (y - bounds.Top) + 28f);
        if (_lastMeasuredHeight > 0f && MathF.Abs(usedHeight - _lastMeasuredHeight) > 8f)
        {
            _lastMeasuredHeight = usedHeight;
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
    }

    // ----------------------------------------------------------------- People View (Grid & List)

    private float PaintPeopleView(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        var filtered = GetFilteredPeople();
        if (filtered.Count == 0)
        {
            y = PaintEmptyState(dc, engine, tokens, isDark, bounds, x, y, w, paintFg, paintMuted);
        }
        else if (_activeView == "list")
        {
            y = PaintPeopleTable(dc, engine, tokens, isDark, bounds, x, y, w, filtered, paintFg, paintSec, paintMuted);
        }
        else
        {
            y = PaintPeopleGrid(dc, engine, tokens, isDark, bounds, x, y, w, filtered, paintFg, paintSec, paintMuted);
        }

        if (_invites.Count > 0)
        {
            y += 12f;
            y = PaintPendingInvites(dc, engine, tokens, isDark, bounds, x, y, w, paintFg, paintSec, paintMuted);
        }

        return y;
    }

    private float PaintPeopleGrid(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w, List<TeamDirectoryPerson> filtered,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        var groups = GetGroupedPeople(filtered);
        int cols = ComputeGridColumns(w);
        const float gap = 8f;
        const float cardH = 102f;
        float cardW = (w - gap * (cols - 1)) / cols;

        for (int g = 0; g < groups.Count; g++)
        {
            var grp = groups[g];
            Color toneCol = ResolveToneColor(TeamTone(grp.Team), isDark);

            // Team section heading: colored icon + name + count
            float headCy = y + 10f;
            PaintTeamGlyph(dc, grp.Team, x + 8f, headCy, toneCol);
            var teamLbl = GetText(engine, grp.Team, 13f, FontWeight.Medium, false, w - 60f, 1, true);
            teamLbl.Paint(dc, new Point(x + 22f, headCy - teamLbl.Height * 0.5f), paintFg);

            var countLbl = GetText(engine, grp.People.Count.ToString(CultureInfo.InvariantCulture), 12.5f, FontWeight.Normal, true, 40f, 1, false);
            countLbl.Paint(dc, new Point(x + 28f + teamLbl.Width, headCy - countLbl.Height * 0.5f), paintMuted);

            y += 28f;

            for (int i = 0; i < grp.People.Count; i++)
            {
                var p = grp.People[i];
                int col = i % cols;
                int row = i / cols;
                float cx = x + col * (cardW + gap);
                float cy = y + row * (cardH + gap);

                PaintPersonCard(dc, engine, tokens, isDark, bounds, p, new Rect(cx, cy, cardW, cardH), paintFg, paintSec, paintMuted);
            }

            int totalRows = (grp.People.Count + cols - 1) / cols;
            y += totalRows * cardH + Math.Max(0, totalRows - 1) * gap + 22f;
        }

        return y;
    }

    private void PaintPersonCard(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, TeamDirectoryPerson p, Rect rect,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        bool hovered = string.Equals(_hoveredHitKey, "person:" + p.Id, StringComparison.Ordinal);
        bool selected = _profileOpen && string.Equals(_selectedId, p.Id, StringComparison.Ordinal);
        bool focused = _surfaceFocused && string.Equals(_focusedPersonId, p.Id, StringComparison.Ordinal);
        double selAnim = _selAnimCur.GetValueOrDefault(p.Id, selected ? 1.0 : 0.0);

        Color fill = selAnim > 0.01
            ? BlendColor(tokens.SurfaceRaised, ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.11 : 0.075), selAnim)
            : tokens.SurfaceRaised;
        Color border = selected
            ? ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.22 : 0.16)
            : hovered ? tokens.BorderStrong : tokens.Border;

        var rr = new RoundRect(rect, 12f);
        dc.FillRoundRect(rr, fill);
        dc.StrokeRoundRect(rr, border, s_borderStroke);
        if (focused)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(rect.X + 1f, rect.Y + 1f, rect.Width - 2f, rect.Height - 2f), 11f), tokens.Accent, s_focusStroke);
        }

        // Top section: 36px avatar + Name (and star) + Role
        float avCx = rect.X + 12f + 18f;
        float avCy = rect.Y + 12f + 18f;
        var status = ResolveStatus(p, _viewerAway, ViewerId);
        PaintAvatarCircle(dc, engine, avCx, avCy, 18f, p.Name, isDark);

        // Subtle status dot on avatar corner
        Color statusCol = ResolveStatusColor(status.Kind, tokens, isDark);
        dc.FillCircle(new Point(avCx + 13f, avCy + 13f), 5f, fill);
        dc.FillCircle(new Point(avCx + 13f, avCy + 13f), 3.4f, statusCol);

        bool starred = _favorites.Contains(p.Id);
        float textX = rect.X + 59f;
        float textW = MathF.Max(40f, rect.Right - textX - 12f - (starred ? 16f : 0f));

        var nameLbl = GetText(engine, p.Name, 13f, FontWeight.Medium, false, textW, 1, true);
        nameLbl.Paint(dc, new Point(textX, rect.Y + 14f), paintFg);

        if (starred)
        {
            float starX = MathF.Min(rect.Right - 16f, textX + nameLbl.Width + 10f);
            PaintStarGlyph(dc, starX, rect.Y + 14f + nameLbl.Height * 0.5f, 5.2f, tokens.Warning, filled: true);
        }

        var roleLbl = GetText(engine, p.Role, 12.2f, FontWeight.Normal, false, MathF.Max(40f, rect.Right - textX - 12f), 1, true);
        roleLbl.Paint(dc, new Point(textX, rect.Y + 32f), paintSec);

        // Subtle divider
        float divY = rect.Y + 62f;
        dc.FillRect(new Rect(rect.X + 12f, divY, rect.Width - 24f, 1f),
            selected ? ArcColor.WithOpacity(tokens.Foreground, 0.08) : tokens.BorderSubtle);

        // Footer: City/Office + local time on left, Status glyph + short text on right
        float footCy = rect.Y + 82f;
        string place = p.City ?? p.Office;
        string timeText = FormatClockTime(LocalMinutesForOffset(p.UtcOffset));
        var placeLbl = GetText(engine, place, 11.8f, FontWeight.Normal, false, 88f, 1, true);
        var timeLbl = GetText(engine, timeText, 11.8f, FontWeight.Normal, true, 40f, 1, false);

        placeLbl.Paint(dc, new Point(rect.X + 12f, footCy - placeLbl.Height * 0.5f), paintSec);
        float timeX = rect.X + 12f + placeLbl.Width + 5f;
        timeLbl.Paint(dc, new Point(timeX, footCy - timeLbl.Height * 0.5f), paintMuted);

        string statusText = status.ShortLabel ?? status.Label;
        float statusAvailW = MathF.Max(36f, rect.Right - (timeX + timeLbl.Width + 24f));
        var statusLbl = GetText(engine, statusText, 11.8f, FontWeight.Normal, false, statusAvailW, 1, true);
        float statusTextX = rect.Right - 12f - statusLbl.Width;
        PaintStatusGlyph(dc, status.Kind, statusTextX - 10f, footCy, statusCol);
        statusLbl.Paint(dc, new Point(statusTextX, footCy - statusLbl.Height * 0.5f), paintSec);

        _personHits.Add(new PersonHit(
            new Rect(rect.X - bounds.Left, rect.Y - bounds.Top, rect.Width, rect.Height),
            p.Id));
    }

    private float PaintPeopleTable(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w, List<TeamDirectoryPerson> filtered,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        var sorted = GetSortedPeople(filtered);
        bool showFullCols = w >= 660f;
        bool showMidCols = w >= 460f;
        const float headH = 36f;
        const float rowH = 52f;
        float tableH = headH + sorted.Count * rowH;

        var tableRect = new Rect(x, y, w, tableH);
        dc.FillRoundRect(new RoundRect(tableRect, 12f), tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(tableRect, 12f), tokens.Border, s_borderStroke);

        // Column X positions
        float colNameX = x + 14f;
        float colTeamX = showFullCols ? x + w * 0.30f : x + w * 0.42f;
        float colOfficeX = showFullCols ? x + w * 0.46f : x + w * 0.62f;
        float colStatusX = showFullCols ? x + w * 0.60f : showMidCols ? x + w * 0.78f : x + w * 0.60f;
        float colMgrX = x + w * 0.75f;
        float colStartedX = x + w * 0.89f;

        // Header cells
        float headCy = y + headH * 0.5f;
        PaintSortHeader(dc, engine, tokens, bounds, colNameX, y, 88f, headH, "name", "Name", paintFg, paintMuted);
        if (showMidCols)
        {
            PaintSortHeader(dc, engine, tokens, bounds, colTeamX, y, 88f, headH, "team", "Team", paintFg, paintMuted);
            PaintSortHeader(dc, engine, tokens, bounds, colOfficeX, y, 88f, headH, "office", "Office", paintFg, paintMuted);
        }
        var statusH = GetText(engine, "Status", 12f, FontWeight.Normal, false, 80f, 1, false);
        statusH.Paint(dc, new Point(colStatusX, headCy - statusH.Height * 0.5f), paintMuted);

        if (showFullCols)
        {
            var mgrH = GetText(engine, "Reports to", 12f, FontWeight.Normal, false, 96f, 1, false);
            mgrH.Paint(dc, new Point(colMgrX, headCy - mgrH.Height * 0.5f), paintMuted);
            PaintSortHeader(dc, engine, tokens, bounds, colStartedX, y, 76f, headH, "started", "Started", paintFg, paintMuted);
        }

        dc.FillRect(new Rect(x, y + headH - 1f, w, 1f), tokens.Border);

        float ry = y + headH;
        for (int i = 0; i < sorted.Count; i++)
        {
            var p = sorted[i];
            var rowRect = new Rect(x + 1f, ry, w - 2f, rowH);
            bool hovered = string.Equals(_hoveredHitKey, "person:" + p.Id, StringComparison.Ordinal);
            bool selected = _profileOpen && string.Equals(_selectedId, p.Id, StringComparison.Ordinal);
            bool focused = _surfaceFocused && string.Equals(_focusedPersonId, p.Id, StringComparison.Ordinal);

            if (selected)
            {
                dc.FillRect(rowRect, ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.10 : 0.065));
            }
            else if (hovered)
            {
                dc.FillRect(rowRect, ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.055 : 0.038));
            }
            if (focused)
            {
                dc.StrokeRect(new Rect(rowRect.X + 1f, rowRect.Y + 1f, rowRect.Width - 2f, rowRect.Height - 2f), tokens.Accent, s_focusStroke);
            }
            if (i < sorted.Count - 1)
            {
                dc.FillRect(new Rect(x + 1f, ry + rowH - 1f, w - 2f, 1f), tokens.BorderSubtle);
            }

            float rowCy = ry + rowH * 0.5f;

            // Name & role
            PaintAvatarCircle(dc, engine, colNameX + 14f, rowCy, 14f, p.Name, isDark);
            bool starred = _favorites.Contains(p.Id);
            float nameMaxW = MathF.Max(60f, (showMidCols ? colTeamX : colStatusX) - (colNameX + 38f) - 10f - (starred ? 14f : 0f));
            var nameLbl = GetText(engine, p.Name, 13f, FontWeight.Medium, false, nameMaxW, 1, true);
            nameLbl.Paint(dc, new Point(colNameX + 38f, ry + 10f), paintFg);
            if (starred)
            {
                PaintStarGlyph(dc, colNameX + 38f + nameLbl.Width + 8f, ry + 10f + nameLbl.Height * 0.5f, 4.8f, tokens.Warning, filled: true);
            }
            var roleLbl = GetText(engine, p.Role, 11.8f, FontWeight.Normal, false, nameMaxW + 10f, 1, true);
            roleLbl.Paint(dc, new Point(colNameX + 38f, ry + 27f), paintSec);

            if (showMidCols)
            {
                Color tone = ResolveToneColor(TeamTone(p.Team), isDark);
                PaintTeamGlyph(dc, p.Team, colTeamX + 6f, rowCy, tone);
                var teamLbl = GetText(engine, p.Team, 12.5f, FontWeight.Normal, false, MathF.Max(48f, colOfficeX - colTeamX - 24f), 1, true);
                teamLbl.Paint(dc, new Point(colTeamX + 18f, rowCy - teamLbl.Height * 0.5f), paintFg);

                string place = p.City ?? p.Office;
                string clock = FormatClockTime(LocalMinutesForOffset(p.UtcOffset));
                var offLbl = GetText(engine, place, 12.5f, FontWeight.Normal, false, 72f, 1, true);
                offLbl.Paint(dc, new Point(colOfficeX, rowCy - offLbl.Height * 0.5f), paintFg);
                var clkLbl = GetText(engine, clock, 11.8f, FontWeight.Normal, true, 40f, 1, false);
                clkLbl.Paint(dc, new Point(colOfficeX + offLbl.Width + 6f, rowCy - clkLbl.Height * 0.5f), paintMuted);
            }

            var status = ResolveStatus(p, _viewerAway, ViewerId);
            Color sCol = ResolveStatusColor(status.Kind, tokens, isDark);
            float statusW = MathF.Max(48f, (showFullCols ? colMgrX : x + w - 12f) - colStatusX - 18f);
            PaintStatusGlyph(dc, status.Kind, colStatusX + 6f, rowCy, sCol);
            var stLbl = GetText(engine, status.ShortLabel ?? status.Label, 12f, FontWeight.Normal, false, statusW, 1, true);
            stLbl.Paint(dc, new Point(colStatusX + 16f, rowCy - stLbl.Height * 0.5f), paintSec);

            if (showFullCols)
            {
                string mgrName = p.ManagerId is not null ? (FindPerson(p.ManagerId)?.Name ?? "No one") : "No one";
                var mgrLbl = GetText(engine, mgrName, 12.5f, FontWeight.Normal, false, MathF.Max(48f, colStartedX - colMgrX - 10f), 1, true);
                mgrLbl.Paint(dc, new Point(colMgrX, rowCy - mgrLbl.Height * 0.5f), paintMuted);

                string startTxt = FormatShortDate(p.Started) + " " + p.Started.AsSpan(0, 4).ToString();
                var stDateLbl = GetText(engine, startTxt, 12f, FontWeight.Normal, true, MathF.Max(48f, x + w - colStartedX - 10f), 1, true);
                stDateLbl.Paint(dc, new Point(colStartedX, rowCy - stDateLbl.Height * 0.5f), paintMuted);
            }

            _personHits.Add(new PersonHit(
                new Rect(rowRect.X - bounds.Left, rowRect.Y - bounds.Top, rowRect.Width, rowRect.Height),
                p.Id));
            ry += rowH;
        }

        return y + tableH + 12f;
    }

    private void PaintSortHeader(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, Rect bounds,
        float x, float y, float w, float h, string key, string label,
        Paint paintFg, Paint paintMuted)
    {
        bool active = string.Equals(_sortKey, key, StringComparison.Ordinal);
        bool hovered = string.Equals(_hoveredHitKey, "sort:" + key, StringComparison.Ordinal);
        var btnRect = new Rect(x - 6f, y + 5f, w, h - 10f);
        if (hovered)
        {
            dc.FillRoundRect(new RoundRect(btnRect, 6f), ArcColor.WithOpacity(tokens.Foreground, 0.05));
        }

        var lbl = GetText(engine, label, 12f, active ? FontWeight.Medium : FontWeight.Normal, false, w - 18f, 1, true);
        float cy = y + h * 0.5f;
        lbl.Paint(dc, new Point(x, cy - lbl.Height * 0.5f), active || hovered ? paintFg : paintMuted);

        if (active)
        {
            string arrow = _sortDir == 1 ? "\u2191" : "\u2193";
            var arrLbl = GetText(engine, arrow, 11.5f, FontWeight.Medium, false, 14f, 1, false);
            arrLbl.Paint(dc, new Point(x + lbl.Width + 4f, cy - arrLbl.Height * 0.5f), paintFg);
        }

        _sortHeaderHits.Add(new SortHeaderHit(
            new Rect(btnRect.X - bounds.Left, btnRect.Y - bounds.Top, btnRect.Width, btnRect.Height),
            key));
    }

    private float PaintEmptyState(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w, Paint paintFg, Paint paintMuted)
    {
        var box = new Rect(x, y, w, 116f);
        PaintDashedRoundRect(dc, box, 12f, tokens.BorderStrong);

        string title = string.IsNullOrWhiteSpace(_searchQuery)
            ? "No one matches these filters"
            : "No one matches \"" + _searchQuery.Trim() + "\"";
        var tLbl = GetText(engine, title, 13.5f, FontWeight.Medium, false, w - 48f, 1, true);
        tLbl.Paint(dc, new Point(x + 24f, y + 22f), paintFg);

        var subLbl = GetText(engine, "Try another team, office or status, or search by skill.", 12.5f, FontWeight.Normal, false, w - 48f, 1, true);
        subLbl.Paint(dc, new Point(x + 24f, y + 44f), paintMuted);

        var btnRect = new Rect(x + 24f, y + 70f, 102f, 30f);
        bool hovered = string.Equals(_hoveredHitKey, "clear-filters", StringComparison.Ordinal);
        dc.FillRoundRect(new RoundRect(btnRect, 8f), hovered ? ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.12 : 0.08) : tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(btnRect, 8f), tokens.Border, s_borderStroke);
        var btnLbl = GetText(engine, "Clear filters", 12.5f, FontWeight.Medium, false, 90f, 1, false);
        btnLbl.Paint(dc, new Point(btnRect.X + (btnRect.Width - btnLbl.Width) * 0.5f, btnRect.Y + (btnRect.Height - btnLbl.Height) * 0.5f), paintFg);

        _clearFiltersRect = new Rect(btnRect.X - bounds.Left, btnRect.Y - bounds.Top, btnRect.Width, btnRect.Height);
        _hasClearFiltersRect = true;
        return y + 126f;
    }

    private float PaintPendingInvites(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        var headLbl = GetText(engine, "Pending invites", 13f, FontWeight.Medium, false, 160f, 1, false);
        headLbl.Paint(dc, new Point(x, y), paintFg);
        var cntLbl = GetText(engine, _invites.Count.ToString(CultureInfo.InvariantCulture), 12.5f, FontWeight.Normal, true, 32f, 1, false);
        cntLbl.Paint(dc, new Point(x + headLbl.Width + 6f, y + 0.5f), paintMuted);
        y += 26f;

        for (int i = 0; i < _invites.Count; i++)
        {
            var inv = _invites[i];
            var cardRect = new Rect(x, y, w, 54f);
            PaintDashedRoundRect(dc, cardRect, 12f, tokens.Border);

            float cy = y + 27f;
            dc.StrokePath(CirclePath(new Point(x + 30f, cy), 17f), tokens.BorderStrong, s_borderStroke);
            // Simple mail envelope glyph inside circle
            var envR = new Rect(x + 23f, cy - 5f, 14f, 10f);
            dc.StrokeRoundRect(new RoundRect(envR, 2f), tokens.TextMuted, s_iconStroke);
            dc.DrawLine(new Point(envR.X + 1f, envR.Y + 1.5f), new Point(x + 30f, cy + 1f), tokens.TextMuted, s_iconStroke);
            dc.DrawLine(new Point(x + 30f, cy + 1f), new Point(envR.Right - 1f, envR.Y + 1.5f), tokens.TextMuted, s_iconStroke);

            var emailLbl = GetText(engine, inv.Email, 13f, FontWeight.Medium, false, w - 150f, 1, true);
            emailLbl.Paint(dc, new Point(x + 58f, y + 11f), paintFg);
            var subLbl = GetText(engine, inv.Team + ", sent just now", 12f, FontWeight.Normal, false, w - 150f, 1, true);
            subLbl.Paint(dc, new Point(x + 58f, y + 29f), paintSec);

            var revRect = new Rect(x + w - 76f, cy - 14f, 64f, 28f);
            bool hov = string.Equals(_hoveredHitKey, "revoke:" + inv.Id, StringComparison.Ordinal);
            if (hov)
            {
                dc.FillRoundRect(new RoundRect(revRect, 7f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.08 : 0.05));
            }
            var revLbl = GetText(engine, "Revoke", 12.5f, FontWeight.Medium, false, 56f, 1, false);
            revLbl.Paint(dc, new Point(revRect.X + (revRect.Width - revLbl.Width) * 0.5f, cy - revLbl.Height * 0.5f), hov ? paintFg : paintSec);

            _inviteRevokeHits.Add(new InviteRevokeHit(
                new Rect(revRect.X - bounds.Left, revRect.Y - bounds.Top, revRect.Width, revRect.Height),
                inv.Id));

            y += 62f;
        }
        return y;
    }

    // ----------------------------------------------------------------- Org Chart View (Orthogonal Tree + Drag-and-Drop)

    private float PaintOrgView(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        var root = FindOrgRoot();
        if (root is null) return y;

        var leads = GetDirectReports(root.Id);
        bool singleRowColumns = w >= 720f && leads.Count > 0;
        int colCount = singleRowColumns ? leads.Count : (w >= 460f ? 2 : 1);
        const float colGap = 12f;

        // 1. Root Node (Diane Foster)
        float rootW = w >= 460f ? MathF.Min(268f, w) : w;
        float rootH = 54f;
        float rootX = w >= 460f ? x + (w - rootW) * 0.5f : x;
        var rootRect = new Rect(rootX, y, rootW, rootH);
        PaintOrgNode(dc, engine, tokens, isDark, bounds, root, rootRect, depth: 0, paintFg, paintSec, paintMuted);

        float afterRootY = y + rootH;

        if (leads.Count > 0)
        {
            if (singleRowColumns)
            {
                // Crisp orthogonal stem + horizontal bus + column drops
                float busY = afterRootY + 20f;
                float rootCenterX = rootRect.X + rootRect.Width * 0.5f;
                dc.DrawLine(new Point(rootCenterX, afterRootY), new Point(rootCenterX, busY), tokens.Border, s_treeStroke);

                float colW = (w - colGap * (colCount - 1)) / colCount;
                float firstColCenter = x + colW * 0.5f;
                float lastColCenter = x + (colCount - 1) * (colW + colGap) + colW * 0.5f;
                if (colCount > 1)
                {
                    dc.DrawLine(new Point(firstColCenter, busY), new Point(lastColCenter, busY), tokens.Border, s_treeStroke);
                }

                float maxBottomY = busY + 20f;
                for (int c = 0; c < leads.Count; c++)
                {
                    var lead = leads[c];
                    float cx = x + c * (colW + colGap);
                    float colCenter = cx + colW * 0.5f;
                    dc.DrawLine(new Point(colCenter, busY), new Point(colCenter, busY + 20f), tokens.Border, s_treeStroke);

                    float colY = PaintOrgColumn(dc, engine, tokens, isDark, bounds, lead, cx, busY + 22f, colW, paintFg, paintSec, paintMuted);
                    if (colY > maxBottomY) maxBottomY = colY;
                }
                y = maxBottomY;
            }
            else
            {
                // Responsive 2-column or 1-column stacked branches
                float colW = (w - colGap * (colCount - 1)) / colCount;
                float curY = afterRootY + 18f;
                for (int r = 0; r < leads.Count; r += colCount)
                {
                    float rowBottom = curY;
                    for (int c = 0; c < colCount && r + c < leads.Count; c++)
                    {
                        float cx = x + c * (colW + colGap);
                        float colEnd = PaintOrgColumn(dc, engine, tokens, isDark, bounds, leads[r + c], cx, curY, colW, paintFg, paintSec, paintMuted);
                        if (colEnd > rowBottom) rowBottom = colEnd;
                    }
                    curY = rowBottom + 20f;
                }
                y = curY;
            }
        }
        else
        {
            y = afterRootY + 20f;
        }

        // Bottom hint text
        y += 18f;
        var hintLbl = GetText(
            engine,
            "Drag someone onto a new manager to change who they report to. On the keyboard, use Reports to in their profile.",
            12f, FontWeight.Normal, false, w, 2, false);
        float hintX = w >= 460f ? x + MathF.Max(0f, (w - hintLbl.Width) * 0.5f) : x;
        hintLbl.Paint(dc, new Point(hintX, y), paintMuted);
        y += hintLbl.Height + 10f;

        // Floating dragged ghost node
        if (_dragActive && _dragPersonId is not null)
        {
            PaintOrgDragGhost(dc, engine, tokens, isDark, bounds, paintFg);
        }

        return y;
    }

    private float PaintOrgColumn(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, TeamDirectoryPerson lead, float x, float y, float w,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        Color tone = ResolveToneColor(TeamTone(lead.Team), isDark);
        var teamLbl = GetText(engine, lead.Team, 12f, FontWeight.Normal, false, w - 24f, 1, true);
        float headerTotalW = 18f + teamLbl.Width;
        float headerX = x + MathF.Max(0f, (w - headerTotalW) * 0.5f);
        float headCy = y + 9f;
        PaintTeamGlyph(dc, lead.Team, headerX + 6f, headCy, tone);
        teamLbl.Paint(dc, new Point(headerX + 18f, headCy - teamLbl.Height * 0.5f), paintSec);

        return PaintOrgBranch(dc, engine, tokens, isDark, bounds, lead, x, y + 26f, w, depth: 1, paintFg, paintSec, paintMuted);
    }

    private float PaintOrgBranch(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, TeamDirectoryPerson person, float x, float y, float w, int depth,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        const float nodeH = 46f;
        const float vGap = 6f;
        var nodeRect = new Rect(x, y, w, nodeH);
        PaintOrgNode(dc, engine, tokens, isDark, bounds, person, nodeRect, depth, paintFg, paintSec, paintMuted);

        float curY = y + nodeH;
        var reports = GetDirectReports(person.Id);
        if (reports.Count == 0) return curY;

        float indent = 18f;
        float railX = x + 8f;
        float railTop = curY;
        float lastChildCy = curY;

        curY += vGap;
        for (int i = 0; i < reports.Count; i++)
        {
            float childY = curY;
            float childCy = childY + nodeH * 0.5f;
            lastChildCy = childCy;

            // Horizontal elbow connector into child node
            dc.DrawLine(new Point(railX, childCy), new Point(x + indent, childCy), tokens.Border, s_treeStroke);

            curY = PaintOrgBranch(dc, engine, tokens, isDark, bounds, reports[i], x + indent, childY, MathF.Max(110f, w - indent), depth + 1, paintFg, paintSec, paintMuted);
            if (i < reports.Count - 1)
            {
                curY += vGap;
            }
        }

        // Continuous crisp vertical rail down to last direct report's midpoint
        dc.DrawLine(new Point(railX, railTop), new Point(railX, lastChildCy), tokens.Border, s_treeStroke);
        return curY;
    }

    private void PaintOrgNode(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, TeamDirectoryPerson p, Rect rect, int depth,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        bool hovered = string.Equals(_hoveredHitKey, "person:" + p.Id, StringComparison.Ordinal);
        bool selected = _profileOpen && string.Equals(_selectedId, p.Id, StringComparison.Ordinal);
        bool focused = _surfaceFocused && string.Equals(_focusedPersonId, p.Id, StringComparison.Ordinal);
        bool draggingSelf = _dragActive && string.Equals(_dragPersonId, p.Id, StringComparison.Ordinal);
        bool canDrop = _dragActive && !_dragDisallowedIds.Contains(p.Id);
        bool isDropOver = canDrop && string.Equals(_dragOverTargetId, p.Id, StringComparison.Ordinal);

        float opacity = draggingSelf ? 0.42f : 1f;
        Color fill = isDropOver || selected
            ? ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.12 : 0.075)
            : tokens.SurfaceRaised;

        var rr = new RoundRect(rect, 11f);
        dc.FillRoundRect(rr, ArcColor.WithOpacity(fill, opacity));

        if (isDropOver)
        {
            dc.StrokeRoundRect(rr, tokens.Foreground, s_strongStroke);
        }
        else if (canDrop)
        {
            PaintDashedRoundRect(dc, rect, 11f, tokens.BorderStrong);
        }
        else
        {
            Color bCol = selected ? ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.22 : 0.16) : hovered ? tokens.BorderStrong : tokens.Border;
            dc.StrokeRoundRect(rr, ArcColor.WithOpacity(bCol, opacity), s_borderStroke);
        }

        if (focused && !_dragActive)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(rect.X + 1f, rect.Y + 1f, rect.Width - 2f, rect.Height - 2f), 10f), tokens.Accent, s_focusStroke);
        }

        float avR = depth == 0 ? 17f : 13.5f;
        float avCx = rect.X + (depth == 0 ? 10f : 8f) + avR;
        float cy = rect.Y + rect.Height * 0.5f;
        PaintAvatarCircle(dc, engine, avCx, cy, avR, p.Name, isDark, opacity);

        int directCount = CountDirectReports(p.Id);
        float countReserve = (depth > 0 && directCount > 0) ? 26f : 0f;
        float textX = avCx + avR + 9f;
        float textW = MathF.Max(36f, rect.Right - textX - 8f - countReserve);

        var nameLbl = GetText(engine, p.Name, 12.8f, FontWeight.Medium, false, textW, 1, true);
        var roleLbl = GetText(engine, p.Role, 11.5f, FontWeight.Normal, false, textW, 1, true);
        float totalTextH = nameLbl.Height + roleLbl.Height + 1f;
        float topTextY = cy - totalTextH * 0.5f;
        nameLbl.Paint(dc, new Point(textX, topTextY), new Paint(ArcColor.WithOpacity(tokens.Foreground, opacity)));
        roleLbl.Paint(dc, new Point(textX, topTextY + nameLbl.Height + 1f), new Paint(ArcColor.WithOpacity(tokens.TextSecondary, opacity)));

        if (depth > 0 && directCount > 0)
        {
            string cntTxt = directCount.ToString(CultureInfo.InvariantCulture);
            var cntLbl = GetText(engine, cntTxt, 11.5f, FontWeight.Normal, true, 22f, 1, false);
            cntLbl.Paint(dc, new Point(rect.Right - 10f - cntLbl.Width, cy - cntLbl.Height * 0.5f),
                new Paint(ArcColor.WithOpacity(tokens.TextMuted, opacity)));
        }

        _personHits.Add(new PersonHit(
            new Rect(rect.X - bounds.Left, rect.Y - bounds.Top, rect.Width, rect.Height),
            p.Id));
    }

    private void PaintOrgDragGhost(DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark, Rect bounds, Paint paintFg)
    {
        var dragged = FindPerson(_dragPersonId!);
        if (dragged is null) return;

        float gw = 216f;
        float gh = 44f;
        float gx = bounds.Left + _dragCurrentLocal.X - gw * 0.5f;
        float gy = bounds.Top + _dragCurrentLocal.Y - gh * 0.5f;
        var gr = new Rect(gx, gy, gw, gh);
        dc.FillRoundRect(new RoundRect(gr, 11f), tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(gr, 11f), tokens.Accent, s_strongStroke);

        float cy = gy + gh * 0.5f;
        PaintAvatarCircle(dc, engine, gx + 21f, cy, 13f, dragged.Name, isDark);
        var nameLbl = GetText(engine, dragged.Name, 12.5f, FontWeight.Medium, false, 112f, 1, true);
        nameLbl.Paint(dc, new Point(gx + 40f, cy - nameLbl.Height * 0.5f), paintFg);

        if (_dragOverTargetId is not null)
        {
            var tgt = FindPerson(_dragOverTargetId);
            if (tgt is not null)
            {
                var tagLbl = GetText(engine, "\u2192 " + FirstName(tgt.Name), 11f, FontWeight.Medium, false, 68f, 1, true);
                tagLbl.Paint(dc, new Point(gr.Right - 8f - tagLbl.Width, cy - tagLbl.Height * 0.5f), new Paint(tokens.Accent));
            }
        }
    }

    // ----------------------------------------------------------------- Time Off View (Pending + 4-Week Calendar + Approved)

    private float PaintTimeOffView(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        bool narrow = w < 540f;

        // 1. Waiting for you (Pending requests)
        var pending = GetPendingTimeOff();
        var waitHead = GetText(engine, "Waiting for you", 13.5f, FontWeight.Medium, false, 180f, 1, false);
        waitHead.Paint(dc, new Point(x, y), paintFg);
        var waitCnt = GetText(engine, pending.Count.ToString(CultureInfo.InvariantCulture), 12.5f, FontWeight.Normal, true, 32f, 1, false);
        waitCnt.Paint(dc, new Point(x + waitHead.Width + 6f, y + 0.5f), paintMuted);
        y += 28f;

        if (pending.Count == 0)
        {
            var emptyLbl = GetText(engine, "You are all caught up. New requests land here.", 13f, FontWeight.Normal, false, w, 1, true);
            emptyLbl.Paint(dc, new Point(x, y), paintSec);
            y += 32f;
        }
        else
        {
            for (int i = 0; i < pending.Count; i++)
            {
                var req = pending[i];
                var person = FindPerson(req.PersonId);
                if (person is null) continue;

                bool hasNote = !string.IsNullOrEmpty(req.Note);
                float cardH = narrow ? (hasNote ? 112f : 88f) : (hasNote ? 80f : 60f);
                var cardR = new Rect(x, y, w, cardH);
                dc.FillRoundRect(new RoundRect(cardR, 12f), tokens.SurfaceRaised);
                dc.StrokeRoundRect(new RoundRect(cardR, 12f), tokens.Border, s_borderStroke);

                // Person header clickable area
                float avCx = x + 12f + 18f;
                float avCy = y + 12f + 18f;
                PaintAvatarCircle(dc, engine, avCx, avCy, 18f, person.Name, isDark);

                float whoTextX = x + 59f;
                float actionsW = narrow ? 0f : 186f;
                float whoMaxW = MathF.Max(80f, w - 70f - actionsW);
                var nameLbl = GetText(engine, person.Name, 13f, FontWeight.Medium, false, whoMaxW, 1, true);
                nameLbl.Paint(dc, new Point(whoTextX, y + 12f), paintFg);

                string detail = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}, {1}, {2} {3}",
                    req.Kind, FormatDateRange(req.From, req.To), req.Days, req.Days == 1 ? "day" : "days");
                var detLbl = GetText(engine, detail, 12f, FontWeight.Normal, false, whoMaxW, 1, true);
                detLbl.Paint(dc, new Point(whoTextX, y + 30f), paintSec);

                if (hasNote)
                {
                    float noteX = narrow ? x + 12f : whoTextX;
                    float noteW = narrow ? w - 24f : whoMaxW;
                    var noteLbl = GetText(engine, req.Note!, 12.2f, FontWeight.Normal, false, noteW, 1, true);
                    noteLbl.Paint(dc, new Point(noteX, y + 52f), paintSec);
                }

                // Decline & Approve buttons
                float btnH = 30f;
                float approveW = 84f;
                float declineW = 78f;
                float btnY = narrow ? (y + cardH - btnH - 10f) : (y + (cardH - btnH) * 0.5f);
                float approveX = x + w - 12f - approveW;
                float declineX = approveX - 6f - declineW;

                var decR = new Rect(declineX, btnY, declineW, btnH);
                bool decHov = string.Equals(_hoveredHitKey, "toact:" + req.Id + ":decline", StringComparison.Ordinal);
                dc.FillRoundRect(new RoundRect(decR, 8f), decHov ? ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.12 : 0.08) : tokens.Background);
                dc.StrokeRoundRect(new RoundRect(decR, 8f), tokens.Border, s_borderStroke);
                var decLbl = GetText(engine, "\u00D7 Decline", 12.2f, FontWeight.Medium, false, declineW - 8f, 1, false);
                decLbl.Paint(dc, new Point(decR.X + (decR.Width - decLbl.Width) * 0.5f, decR.Y + (decR.Height - decLbl.Height) * 0.5f), paintFg);

                var appR = new Rect(approveX, btnY, approveW, btnH);
                bool appHov = string.Equals(_hoveredHitKey, "toact:" + req.Id + ":approve", StringComparison.Ordinal);
                dc.FillRoundRect(new RoundRect(appR, 8f), appHov ? ArcColor.WithOpacity(tokens.Accent, 0.88) : tokens.Accent);
                var appLbl = GetText(engine, "\u2713 Approve", 12.2f, FontWeight.Medium, false, approveW - 8f, 1, false);
                appLbl.Paint(dc, new Point(appR.X + (appR.Width - appLbl.Width) * 0.5f, appR.Y + (appR.Height - appLbl.Height) * 0.5f), new Paint(tokens.AccentForeground));

                _timeOffActionHits.Add(new TimeOffActionHit(
                    new Rect(decR.X - bounds.Left, decR.Y - bounds.Top, decR.Width, decR.Height), req.Id, "decline"));
                _timeOffActionHits.Add(new TimeOffActionHit(
                    new Rect(appR.X - bounds.Left, appR.Y - bounds.Top, appR.Width, appR.Height), req.Id, "approve"));
                _timeOffRowHits.Add(new TimeOffRowHit(
                    new Rect(x - bounds.Left, y - bounds.Top, narrow ? w : (declineX - x - 6f), narrow ? 52f : cardH), req.Id, person.Id));

                y += cardH + 8f;
            }
        }

        // 2. Next four weeks 28-day timeline calendar
        y += 20f;
        var calHeadLbl = GetText(engine, "Next four weeks", 13.5f, FontWeight.Medium, false, 180f, 1, false);
        calHeadLbl.Paint(dc, new Point(x, y), paintFg);
        y += 28f;

        var calItems = GetCalendarTimeOff();
        const float calHeadH = 30f;
        const float calRowH = 38f;
        float calH = calHeadH + Math.Max(1, calItems.Count) * calRowH + 8f;
        var calRect = new Rect(x, y, w, calH);
        dc.FillRoundRect(new RoundRect(calRect, 12f), tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(calRect, 12f), tokens.Border, s_borderStroke);

        float nameColW = narrow ? 112f : 158f;
        float daysX = x + nameColW;
        float daysW = MathF.Max(140f, w - nameColW - 6f);
        float dayW = daysW / CalendarDaysCount;

        // Weekend shading, Today vertical line, Monday labels
        for (int d = 0; d < CalendarDaysCount; d++)
        {
            int dayNum = s_calStartDayNum + d;
            var dt = DayNumberToDateTime(dayNum);
            bool weekend = dt.DayOfWeek == DayOfWeek.Saturday || dt.DayOfWeek == DayOfWeek.Sunday;
            bool today = dayNum == s_todayDayNum;
            float dx = daysX + d * dayW;

            if (weekend)
            {
                dc.FillRect(new Rect(dx, y + 1f, dayW, calH - 2f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.045 : 0.03));
            }
            if (today)
            {
                dc.FillRect(new Rect(dx, y + 1f, 1.5f, calH - 2f), ArcColor.WithOpacity(tokens.Foreground, 0.42));
            }
            if (dt.DayOfWeek == DayOfWeek.Monday)
            {
                string wkLabel = s_months[dt.Month - 1] + " " + dt.Day.ToString(CultureInfo.InvariantCulture);
                var wkLbl = GetText(engine, wkLabel, 11.2f, FontWeight.Normal, true, 52f, 1, false);
                wkLbl.Paint(dc, new Point(dx + 4f, y + 8f), today ? paintFg : paintMuted);
            }
        }

        // Calendar rows
        float rowY = y + calHeadH;
        for (int i = 0; i < calItems.Count; i++)
        {
            var req = calItems[i];
            var person = FindPerson(req.PersonId);
            if (person is null) continue;

            float rowCy = rowY + calRowH * 0.5f;
            var whoR = new Rect(x + 6f, rowY + 4f, nameColW - 12f, calRowH - 8f);
            bool whoHov = string.Equals(_hoveredHitKey, "torow:" + req.Id, StringComparison.Ordinal);
            if (whoHov)
            {
                dc.FillRoundRect(new RoundRect(whoR, 7f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.07 : 0.045));
            }

            PaintAvatarCircle(dc, engine, whoR.X + 14f, rowCy, 10f, person.Name, isDark);
            var nLbl = GetText(engine, person.Name, 12.2f, FontWeight.Normal, false, MathF.Max(40f, whoR.Width - 32f), 1, true);
            nLbl.Paint(dc, new Point(whoR.X + 28f, rowCy - nLbl.Height * 0.5f), paintFg);

            _timeOffRowHits.Add(new TimeOffRowHit(
                new Rect(whoR.X - bounds.Left, whoR.Y - bounds.Top, whoR.Width, whoR.Height), req.Id, person.Id));

            int startDay = Math.Max(0, IsoToDayNumber(req.From) - s_calStartDayNum);
            int endDay = Math.Min(CalendarDaysCount - 1, IsoToDayNumber(req.To) - s_calStartDayNum);
            float barX = daysX + startDay * dayW + 2f;
            float barW = MathF.Max(dayW - 4f, (endDay - startDay + 1) * dayW - 4f);
            var barR = new Rect(barX, rowCy - 12f, barW, 24f);

            Color tone = ResolveToneColor(TeamTone(person.Team), isDark);
            double pulse = _barPulseCur.GetValueOrDefault(req.Id);
            bool isPending = req.Status == "pending";

            if (isPending)
            {
                PaintDashedRoundRect(dc, barR, 6f, ArcColor.WithOpacity(tone, 0.65));
            }
            else
            {
                double fillAlpha = (isDark ? 0.22 : 0.14) + pulse * 0.14;
                dc.FillRoundRect(new RoundRect(barR, 6f), ArcColor.WithOpacity(tone, fillAlpha));
            }

            string barText = isPending ? req.Kind + ", pending" : req.Kind;
            if (barW >= 32f)
            {
                var bLbl = GetText(engine, barText, 11.2f, FontWeight.Medium, false, barW - 10f, 1, true);
                Color textCol = BlendColor(tone, tokens.Foreground, isDark ? 0.25 : 0.20);
                bLbl.Paint(dc, new Point(barR.X + 6f, rowCy - bLbl.Height * 0.5f), new Paint(textCol));
            }

            rowY += calRowH;
        }

        y += calH + 26f;

        // 3. Approved list
        var approved = GetUpcomingApprovedTimeOff();
        var appHead = GetText(engine, "Approved", 13.5f, FontWeight.Medium, false, 120f, 1, false);
        appHead.Paint(dc, new Point(x, y), paintFg);
        var appCnt = GetText(engine, approved.Count.ToString(CultureInfo.InvariantCulture), 12.5f, FontWeight.Normal, true, 32f, 1, false);
        appCnt.Paint(dc, new Point(x + appHead.Width + 6f, y + 0.5f), paintMuted);
        y += 28f;

        if (approved.Count > 0)
        {
            const float upRowH = 52f;
            float listH = approved.Count * upRowH;
            var listR = new Rect(x, y, w, listH);
            dc.FillRoundRect(new RoundRect(listR, 12f), tokens.SurfaceRaised);
            dc.StrokeRoundRect(new RoundRect(listR, 12f), tokens.Border, s_borderStroke);

            float uy = y;
            for (int i = 0; i < approved.Count; i++)
            {
                var req = approved[i];
                var person = FindPerson(req.PersonId);
                if (person is null) continue;

                var rr = new Rect(x + 1f, uy, w - 2f, upRowH);
                bool hov = string.Equals(_hoveredHitKey, "torow:up:" + req.Id, StringComparison.Ordinal);
                if (hov)
                {
                    dc.FillRect(rr, ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.04));
                }
                if (i < approved.Count - 1)
                {
                    dc.FillRect(new Rect(x + 1f, uy + upRowH - 1f, w - 2f, 1f), tokens.BorderSubtle);
                }

                float cy = uy + upRowH * 0.5f;
                PaintAvatarCircle(dc, engine, x + 26f, cy, 14f, person.Name, isDark);

                bool outNow = IsoToDayNumber(req.From) <= s_todayDayNum && IsoToDayNumber(req.To) >= s_todayDayNum;
                string rangeTxt = FormatDateRange(req.From, req.To);
                string daysTxt = req.Days.ToString(CultureInfo.InvariantCulture) + (req.Days == 1 ? " day" : " days");

                float rightCursor = x + w - 14f;
                if (!narrow)
                {
                    var dLbl = GetText(engine, daysTxt, 12f, FontWeight.Normal, true, 64f, 1, false);
                    rightCursor -= dLbl.Width;
                    dLbl.Paint(dc, new Point(rightCursor, cy - dLbl.Height * 0.5f), paintMuted);
                    rightCursor -= 12f;
                }

                var rLbl = GetText(engine, rangeTxt, 12.2f, FontWeight.Normal, true, 128f, 1, true);
                rightCursor -= rLbl.Width;
                rLbl.Paint(dc, new Point(rightCursor, cy - rLbl.Height * 0.5f), paintFg);

                if (outNow)
                {
                    var pillLbl = GetText(engine, "Out now", 11f, FontWeight.Medium, false, 64f, 1, false);
                    float pillW = pillLbl.Width + 16f;
                    rightCursor -= pillW + 10f;
                    var pillR = new Rect(rightCursor, cy - 10f, pillW, 20f);
                    dc.FillRoundRect(new RoundRect(pillR, 999f), ArcColor.WithOpacity(tokens.Accent, isDark ? 0.22 : 0.14));
                    pillLbl.Paint(dc, new Point(pillR.X + 8f, cy - pillLbl.Height * 0.5f), new Paint(tokens.Accent));
                }

                float leftMaxW = MathF.Max(60f, rightCursor - (x + 52f) - 10f);
                var nLbl = GetText(engine, person.Name, 13f, FontWeight.Medium, false, leftMaxW, 1, true);
                nLbl.Paint(dc, new Point(x + 52f, uy + 10f), paintFg);
                var kLbl = GetText(engine, req.Kind, 11.8f, FontWeight.Normal, false, leftMaxW, 1, true);
                kLbl.Paint(dc, new Point(x + 52f, uy + 27f), paintSec);

                _timeOffRowHits.Add(new TimeOffRowHit(
                    new Rect(rr.X - bounds.Left, rr.Y - bounds.Top, rr.Width, rr.Height), "up:" + req.Id, person.Id));

                uy += upRowH;
            }
            y += listH;
        }

        return y + 12f;
    }

    // ----------------------------------------------------------------- Small Canvas Drawing Primitives

    private void PaintAvatarCircle(DrawingContext dc, TextEngine engine, float cx, float cy, float radius, string name, bool isDark, float opacity = 1f)
    {
        var colors = GetAvatarColors(name, isDark);
        dc.FillCircle(new Point(cx, cy), radius, ArcColor.WithOpacity(colors.Bg, opacity));
        float fontSize = radius >= 16f ? 11.5f : radius >= 12f ? 9.8f : 8.5f;
        var init = GetText(engine, colors.Initials, fontSize, FontWeight.SemiBold, false, radius * 2f, 1, false);
        init.Paint(dc, new Point(cx - init.Width * 0.5f, cy - init.Height * 0.5f), new Paint(ArcColor.WithOpacity(colors.Fg, opacity)));
    }

    private static void PaintTeamGlyph(DrawingContext dc, string team, float cx, float cy, Color color)
    {
        switch (team)
        {
            case "Engineering":
                // < > code brackets
                dc.DrawLine(new Point(cx - 2f, cy - 3.5f), new Point(cx - 5.5f, cy), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 5.5f, cy), new Point(cx - 2f, cy + 3.5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx + 2f, cy - 3.5f), new Point(cx + 5.5f, cy), color, s_iconStroke);
                dc.DrawLine(new Point(cx + 5.5f, cy), new Point(cx + 2f, cy + 3.5f), color, s_iconStroke);
                break;
            case "Design":
                // Diamond nib + dot
                dc.DrawLine(new Point(cx, cy - 5f), new Point(cx + 4.5f, cy), color, s_iconStroke);
                dc.DrawLine(new Point(cx + 4.5f, cy), new Point(cx, cy + 5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx, cy + 5f), new Point(cx - 4.5f, cy), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 4.5f, cy), new Point(cx, cy - 5f), color, s_iconStroke);
                dc.FillCircle(new Point(cx, cy), 1.4f, color);
                break;
            case "Go-to-market":
                // Megaphone cone
                dc.DrawLine(new Point(cx - 5f, cy - 1.5f), new Point(cx + 4.5f, cy - 4.5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx + 4.5f, cy - 4.5f), new Point(cx + 4.5f, cy + 4.5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx + 4.5f, cy + 4.5f), new Point(cx - 5f, cy + 1.5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 5f, cy - 1.5f), new Point(cx - 5f, cy + 1.5f), color, s_iconStroke);
                break;
            default:
                // Operations briefcase
                dc.StrokeRoundRect(new RoundRect(new Rect(cx - 5f, cy - 2.8f, 10f, 6.8f), 1.8f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 2f, cy - 2.8f), new Point(cx - 2f, cy - 4.6f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 2f, cy - 4.6f), new Point(cx + 2f, cy - 4.6f), color, s_iconStroke);
                dc.DrawLine(new Point(cx + 2f, cy - 4.6f), new Point(cx + 2f, cy - 2.8f), color, s_iconStroke);
                break;
        }
    }

    private void PaintStatusGlyph(DrawingContext dc, string kind, float cx, float cy, Color color)
    {
        switch (kind)
        {
            case "available":
                dc.StrokePath(CirclePath(new Point(cx, cy), 4.5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 2.1f, cy + 0.1f), new Point(cx - 0.5f, cy + 1.8f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 0.5f, cy + 1.8f), new Point(cx + 2.3f, cy - 1.6f), color, s_iconStroke);
                break;
            case "meeting":
                dc.StrokePath(CirclePath(new Point(cx, cy), 4.5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx, cy - 2.2f), new Point(cx, cy + 0.2f), color, s_iconStroke);
                dc.DrawLine(new Point(cx, cy + 0.2f), new Point(cx + 2.0f, cy + 1.1f), color, s_iconStroke);
                break;
            case "out":
                dc.DrawLine(new Point(cx - 4f, cy + 3f), new Point(cx + 4f, cy - 3f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 2.5f, cy - 2.5f), new Point(cx + 2.5f, cy + 2.5f), color, s_iconStroke);
                break;
            case "joining":
                dc.DrawLine(new Point(cx - 3.2f, cy - 4f), new Point(cx + 3.2f, cy - 4f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 3.2f, cy + 4f), new Point(cx + 3.2f, cy + 4f), color, s_iconStroke);
                dc.DrawLine(new Point(cx - 2.5f, cy - 3.5f), new Point(cx + 2.5f, cy + 3.5f), color, s_iconStroke);
                dc.DrawLine(new Point(cx + 2.5f, cy - 3.5f), new Point(cx - 2.5f, cy + 3.5f), color, s_iconStroke);
                break;
            default:
                // Offline crescent / ring
                dc.StrokePath(CirclePath(new Point(cx, cy), 4.2f), color, s_iconStroke);
                break;
        }
    }

    private VectorPath CirclePath(Point center, float radius)
    {
        _pathBuilder.Clear().AddCircle(center, radius);
        return _pathBuilder.ToPath();
    }

    private static void PaintStarGlyph(DrawingContext dc, float cx, float cy, float r, Color color, bool filled)
    {
        if (filled)
        {
            dc.FillCircle(new Point(cx, cy), r * 0.55f, color);
        }
        // Crisp 4-point sparkle star outline
        dc.DrawLine(new Point(cx, cy - r), new Point(cx, cy + r), color, s_iconStroke);
        dc.DrawLine(new Point(cx - r, cy), new Point(cx + r, cy), color, s_iconStroke);
        float d = r * 0.65f;
        dc.DrawLine(new Point(cx - d, cy - d), new Point(cx + d, cy + d), color, s_iconStroke);
        dc.DrawLine(new Point(cx + d, cy - d), new Point(cx - d, cy + d), color, s_iconStroke);
    }

    private static void PaintDashedRoundRect(DrawingContext dc, Rect rect, float radius, Color color)
    {
        // Draw crisp dashed top/bottom/left/right segments cleanly without requiring dash-array stroke support
        float inset = MathF.Min(radius, MathF.Min(rect.Width, rect.Height) * 0.35f);
        const float dash = 5f;
        const float step = 9f;

        for (float px = rect.X + inset; px < rect.Right - inset; px += step)
        {
            float ex = MathF.Min(px + dash, rect.Right - inset);
            dc.DrawLine(new Point(px, rect.Y + 0.5f), new Point(ex, rect.Y + 0.5f), color, s_borderStroke);
            dc.DrawLine(new Point(px, rect.Bottom - 0.5f), new Point(ex, rect.Bottom - 0.5f), color, s_borderStroke);
        }
        for (float py = rect.Y + inset; py < rect.Bottom - inset; py += step)
        {
            float ey = MathF.Min(py + dash, rect.Bottom - inset);
            dc.DrawLine(new Point(rect.X + 0.5f, py), new Point(rect.X + 0.5f, ey), color, s_borderStroke);
            dc.DrawLine(new Point(rect.Right - 0.5f, py), new Point(rect.Right - 0.5f, ey), color, s_borderStroke);
        }
        // Subtle corner ticks
        dc.DrawLine(new Point(rect.X + 1.5f, rect.Y + inset), new Point(rect.X + inset, rect.Y + 1.5f), color, s_borderStroke);
        dc.DrawLine(new Point(rect.Right - inset, rect.Y + 1.5f), new Point(rect.Right - 1.5f, rect.Y + inset), color, s_borderStroke);
        dc.DrawLine(new Point(rect.X + 1.5f, rect.Bottom - inset), new Point(rect.X + inset, rect.Bottom - 1.5f), color, s_borderStroke);
        dc.DrawLine(new Point(rect.Right - inset, rect.Bottom - 1.5f), new Point(rect.Right - 1.5f, rect.Bottom - inset), color, s_borderStroke);
    }

    // ----------------------------------------------------------------- Pointer & Keyboard Input

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        if (_pendingDragPersonId is not null && !_dragActive && e.PointerId == _dragPointerId)
        {
            float dx = pt.X - _dragStartLocal.X;
            float dy = pt.Y - _dragStartLocal.Y;
            if (dx * dx + dy * dy >= 36f)
            {
                _dragActive = true;
                _dragPersonId = _pendingDragPersonId;
                _dragCurrentLocal = pt;
                ComputeDisallowedTargets(_dragPersonId);
                _dragOverTargetId = HitTestOrgDropTarget(pt);
                _surfaceRef.Current?.SetStyleOverride("cursor", "grabbing");
                InvalidateSurfacePaint();
                return;
            }
        }

        if (_dragActive && e.PointerId == _dragPointerId)
        {
            _dragCurrentLocal = pt;
            _dragOverTargetId = HitTestOrgDropTarget(pt);
            InvalidateSurfacePaint();
            return;
        }

        string? hitKey = HitTestKey(pt, out string cursor);
        if (!string.Equals(hitKey, _hoveredHitKey, StringComparison.Ordinal))
        {
            _hoveredHitKey = hitKey;
            _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerLeave()
    {
        if (_dragActive) return;
        if (_hoveredHitKey is not null)
        {
            _hoveredHitKey = null;
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        // Close any open header dropdown menu when clicking into canvas
        if (_openHeaderMenu is not null)
        {
            _openHeaderMenu = null;
            BumpHeader();
        }

        // Check Time-Off action buttons first
        for (int i = 0; i < _timeOffActionHits.Count; i++)
        {
            if (_timeOffActionHits[i].Bounds.Contains(pt))
            {
                DecideTimeOff(_timeOffActionHits[i].RequestId, _timeOffActionHits[i].Action);
                return;
            }
        }

        // Check Clear filters button
        if (_hasClearFiltersRect && _clearFiltersRect.Contains(pt))
        {
            ClearFilters();
            return;
        }

        // Check Revoke invite button
        for (int i = 0; i < _inviteRevokeHits.Count; i++)
        {
            if (_inviteRevokeHits[i].Bounds.Contains(pt))
            {
                RevokeInvite(_inviteRevokeHits[i].InviteId);
                return;
            }
        }

        // Check Sort header buttons
        for (int i = 0; i < _sortHeaderHits.Count; i++)
        {
            if (_sortHeaderHits[i].Bounds.Contains(pt))
            {
                ToggleSort(_sortHeaderHits[i].Key);
                return;
            }
        }

        // Check Time-Off person row hits
        for (int i = 0; i < _timeOffRowHits.Count; i++)
        {
            if (_timeOffRowHits[i].Bounds.Contains(pt))
            {
                SelectPerson(_timeOffRowHits[i].PersonId, openProfile: true);
                return;
            }
        }

        // Check Person cards / rows / org nodes
        for (int i = 0; i < _personHits.Count; i++)
        {
            if (_personHits[i].Bounds.Contains(pt))
            {
                string pid = _personHits[i].PersonId;
                if (_activePage == "org")
                {
                    var root = FindOrgRoot();
                    if (root is null || !string.Equals(pid, root.Id, StringComparison.Ordinal))
                    {
                        _pendingDragPersonId = pid;
                        _dragPointerId = e.PointerId;
                        _dragStartLocal = pt;
                        _dragCurrentLocal = pt;
                        return;
                    }
                }
                SelectPerson(pid, openProfile: true);
                return;
            }
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_dragActive && e.PointerId == _dragPointerId)
        {
            string? draggedId = _dragPersonId;
            string? targetId = _dragOverTargetId;
            CancelDrag();
            if (draggedId is not null && targetId is not null)
            {
                ChangeManager(draggedId, targetId);
            }
            return;
        }

        if (_pendingDragPersonId is not null && e.PointerId == _dragPointerId)
        {
            string pid = _pendingDragPersonId;
            CancelDrag();
            SelectPerson(pid, openProfile: true);
        }
    }

    private void CancelDrag()
    {
        bool hadDrag = _dragActive || _pendingDragPersonId is not null;
        _pendingDragPersonId = null;
        _dragPersonId = null;
        _dragPointerId = -1;
        _dragActive = false;
        _dragOverTargetId = null;
        _dragDisallowedIds.Clear();
        if (hadDrag)
        {
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            InvalidateSurfacePaint();
        }
    }

    private void ComputeDisallowedTargets(string personId)
    {
        _dragDisallowedIds.Clear();
        _dragDisallowedIds.Add(personId);
        var p = FindPerson(personId);
        if (p?.ManagerId is not null) _dragDisallowedIds.Add(p.ManagerId);
        CollectDescendants(personId, _dragDisallowedIds);
    }

    private string? HitTestOrgDropTarget(Point pt)
    {
        for (int i = 0; i < _personHits.Count; i++)
        {
            if (_personHits[i].Bounds.Contains(pt))
            {
                string cid = _personHits[i].PersonId;
                return _dragDisallowedIds.Contains(cid) ? null : cid;
            }
        }
        return null;
    }

    private string? HitTestKey(Point pt, out string cursor)
    {
        for (int i = 0; i < _timeOffActionHits.Count; i++)
            if (_timeOffActionHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "toact:" + _timeOffActionHits[i].RequestId + ":" + _timeOffActionHits[i].Action; }
        if (_hasClearFiltersRect && _clearFiltersRect.Contains(pt)) { cursor = "pointer"; return "clear-filters"; }
        for (int i = 0; i < _inviteRevokeHits.Count; i++)
            if (_inviteRevokeHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "revoke:" + _inviteRevokeHits[i].InviteId; }
        for (int i = 0; i < _sortHeaderHits.Count; i++)
            if (_sortHeaderHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "sort:" + _sortHeaderHits[i].Key; }
        for (int i = 0; i < _timeOffRowHits.Count; i++)
            if (_timeOffRowHits[i].Bounds.Contains(pt)) { cursor = "pointer"; return "torow:" + _timeOffRowHits[i].RequestId; }
        for (int i = 0; i < _personHits.Count; i++)
        {
            if (_personHits[i].Bounds.Contains(pt))
            {
                bool isDraggableOrg = _activePage == "org" && !string.Equals(_personHits[i].PersonId, FindOrgRoot()?.Id, StringComparison.Ordinal);
                cursor = isDraggableOrg ? "grab" : "pointer";
                return "person:" + _personHits[i].PersonId;
            }
        }
        cursor = "default";
        return null;
    }

    private void HandleSurfaceKeyDown(KeyEvent e)
    {
        if (e.Key == "/" && e.Modifiers == KeyModifiers.None)
        {
            e.PreventDefault();
            FocusSearch();
            return;
        }
        if (e.Key == "Escape")
        {
            if (_inviteOpen) { e.PreventDefault(); CloseInvite(); return; }
            if (_profileOpen) { e.PreventDefault(); CloseProfile(); return; }
            return;
        }

        if (_personHits.Count == 0) return;

        int cur = -1;
        for (int i = 0; i < _personHits.Count; i++)
        {
            if (string.Equals(_personHits[i].PersonId, _focusedPersonId, StringComparison.Ordinal))
            {
                cur = i;
                break;
            }
        }
        if (cur < 0) cur = 0;

        switch (e.Key)
        {
            case "ArrowDown":
            case "ArrowRight":
                e.PreventDefault();
                {
                    int next = Math.Min(_personHits.Count - 1, cur + 1);
                    SelectPerson(_personHits[next].PersonId, openProfile: _profileOpen);
                }
                break;
            case "ArrowUp":
            case "ArrowLeft":
                e.PreventDefault();
                {
                    int prev = Math.Max(0, cur - 1);
                    SelectPerson(_personHits[prev].PersonId, openProfile: _profileOpen);
                }
                break;
            case "Home":
                e.PreventDefault();
                SelectPerson(_personHits[0].PersonId, openProfile: _profileOpen);
                break;
            case "End":
                e.PreventDefault();
                SelectPerson(_personHits[^1].PersonId, openProfile: _profileOpen);
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                SelectPerson(_personHits[cur].PersonId, openProfile: true);
                break;
        }
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_openHeaderMenu is not null)
            {
                e.PreventDefault();
                _openHeaderMenu = null;
                BumpHeader();
                return;
            }
            if (_inviteOpen)
            {
                e.PreventDefault();
                CloseInvite();
                return;
            }
            if (_profileOpen)
            {
                e.PreventDefault();
                CloseProfile();
            }
            return;
        }

        if (e.Key == "/" && e.Modifiers == KeyModifiers.None)
        {
            if (e.Target is Element targetEl
                && (string.Equals(targetEl.Tag, "input", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(targetEl.Tag, "textarea", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }
            e.PreventDefault();
            FocusSearch();
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        if (_focusedPersonId is null && _personHits.Count > 0)
        {
            _focusedPersonId = _personHits[0].PersonId;
        }
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent e)
    {
        _surfaceFocused = false;
        InvalidateSurfacePaint();
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _avatarCacheInitialized = false;
        InvalidateSurfacePaint();
        BumpSidebar();
        BumpHeader();
        BumpProfile();
        BumpInvite();
    }

    private bool TryToLocalPoint(Point clientPos, out Point localPos)
    {
        if (_surfaceRef.Current is not { } surfEl)
        {
            localPos = default;
            return false;
        }
        var rect = surfEl.BoundingRect;
        if (!rect.IsFinite) rect = surfEl.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            localPos = default;
            return false;
        }
        localPos = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private void InvalidateSurfacePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
            dse.InvalidatePaint();
        }
    }

    // ----------------------------------------------------------------- Cached TextLayout & Colors

    private void EnsureTextEngine(TextEngine engine, bool isDark)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (!_avatarCacheInitialized || _avatarCacheDark != isDark)
        {
            _avatarCacheInitialized = true;
            _avatarCacheDark = isDark;
            _avatarColorCache.Clear();
        }
    }

    private TextLayout GetText(TextEngine engine, string text, float fontSize, FontWeight weight, bool tabular, float maxWidth, int maxLines, bool ellipsis)
    {
        int widthBucket = Math.Max(20, ((int)MathF.Ceiling(maxWidth) + 7) & ~7);
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight.GetHashCode(), tabular, widthBucket, maxLines, ellipsis);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 1024)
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
            MaxLines = maxLines,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    private AvatarColors GetAvatarColors(string name, bool isDark)
    {
        if (_avatarColorCache.TryGetValue(name, out var c)) return c;
        double hue = ComputeDeterministicHue(name);
        var bg = isDark ? Oklch.ToColor(0.30, 0.075, hue) : Oklch.ToColor(0.92, 0.055, hue);
        var fg = isDark ? Oklch.ToColor(0.88, 0.08, hue) : Oklch.ToColor(0.35, 0.12, hue);
        c = new AvatarColors(bg, fg, BlockParts.InitialsOf(name));
        _avatarColorCache[name] = c;
        return c;
    }

    // ----------------------------------------------------------------- Query, Time & Formatting Helpers

    public static int LocalMinutesForOffset(int utcOffset)
        => ((ReferenceUtcMinutes + 60 * utcOffset) % 1440 + 1440) % 1440;

    public static string FormatClockTime(int minutes)
    {
        int h = (minutes / 60) % 24;
        int m = minutes % 60;
        return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", h, m);
    }

    public static TeamDirectoryStatus ResolveStatus(TeamDirectoryPerson person, bool viewerAway = false, string? viewerId = null)
    {
        if (viewerAway && viewerId is not null && string.Equals(person.Id, viewerId, StringComparison.Ordinal))
        {
            return new TeamDirectoryStatus("offline", "Away");
        }
        if (string.Equals(person.StatusKind, "joining", StringComparison.Ordinal))
        {
            return new TeamDirectoryStatus("joining", "Starts " + (person.StatusDetail ?? ""));
        }
        if (string.Equals(person.StatusKind, "out", StringComparison.Ordinal))
        {
            return new TeamDirectoryStatus("out", "Out until " + (person.StatusDetail ?? ""));
        }

        int localMin = LocalMinutesForOffset(person.UtcOffset);
        if (localMin < person.HoursStart * 60)
        {
            return new TeamDirectoryStatus("offline", "Online at " + FormatClockTime(person.HoursStart * 60));
        }
        if (localMin >= person.HoursEnd * 60)
        {
            return new TeamDirectoryStatus("offline", "Offline");
        }
        if (string.Equals(person.StatusKind, "meeting", StringComparison.Ordinal))
        {
            return new TeamDirectoryStatus(
                "meeting",
                "In a meeting until " + (person.StatusDetail ?? ""),
                "Busy until " + (person.StatusDetail ?? ""));
        }
        return new TeamDirectoryStatus("available", "Available");
    }

    public static int ComputeOverlapHours(TeamDirectoryPerson person, TeamDirectoryPerson viewer)
    {
        int startUtc = Math.Max(person.HoursStart - person.UtcOffset, viewer.HoursStart - viewer.UtcOffset);
        int endUtc = Math.Min(person.HoursEnd - person.UtcOffset, viewer.HoursEnd - viewer.UtcOffset);
        return Math.Max(0, endUtc - startUtc);
    }

    public static string FormatShortDate(string iso)
    {
        var (y, m, d) = ParseIsoParts(iso);
        return s_months[m - 1] + " " + d.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatFullDate(string iso)
    {
        var (y, m, d) = ParseIsoParts(iso);
        return string.Format(CultureInfo.InvariantCulture, "{0} {1}, {2}", s_months[m - 1], d, y);
    }

    public static string FormatDateRange(string fromIso, string toIso)
    {
        if (string.Equals(fromIso, toIso, StringComparison.Ordinal))
        {
            return FormatShortDate(fromIso);
        }
        var (fy, fm, fd) = ParseIsoParts(fromIso);
        var (ty, tm, td) = ParseIsoParts(toIso);
        if (fm == tm && fy == ty)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} {1} to {2}", s_months[fm - 1], fd, td);
        }
        return string.Format(CultureInfo.InvariantCulture, "{0} to {1}", FormatShortDate(fromIso), FormatShortDate(toIso));
    }

    public static string FormatTenure(string startedIso)
    {
        var (y, m, d) = ParseIsoParts(startedIso);
        int months = (s_referenceUtc.Year - y) * 12 + (s_referenceUtc.Month - m) - (s_referenceUtc.Day < d ? 1 : 0);
        if (months < 0) return "Not started yet";
        if (months < 1) return "New this month";
        int years = months / 12;
        int rem = months % 12;
        string yrPart = years > 0 ? string.Format(CultureInfo.InvariantCulture, "{0} {1}", years, years == 1 ? "year" : "years") : "";
        string moPart = rem > 0 ? string.Format(CultureInfo.InvariantCulture, "{0} {1}", rem, rem == 1 ? "month" : "months") : "";
        if (yrPart.Length > 0 && moPart.Length > 0) return yrPart + ", " + moPart;
        return yrPart.Length > 0 ? yrPart : moPart;
    }

    private TeamDirectoryPerson GetViewer()
        => FindPerson(ViewerId) ?? _people[0];

    private TeamDirectoryPerson GetSelectedPerson()
        => FindPerson(_selectedId) ?? _people[0];

    private TeamDirectoryPerson? FindPerson(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < _people.Count; i++)
            if (string.Equals(_people[i].Id, id, StringComparison.Ordinal)) return _people[i];
        return null;
    }

    private int FindPersonIndex(string id)
    {
        for (int i = 0; i < _people.Count; i++)
            if (string.Equals(_people[i].Id, id, StringComparison.Ordinal)) return i;
        return -1;
    }

    private int FindTimeOffIndex(string id)
    {
        for (int i = 0; i < _timeOff.Count; i++)
            if (string.Equals(_timeOff[i].Id, id, StringComparison.Ordinal)) return i;
        return -1;
    }

    private TeamDirectoryPerson? FindOrgRoot()
    {
        for (int i = 0; i < _people.Count; i++)
            if (string.IsNullOrEmpty(_people[i].ManagerId)) return _people[i];
        return _people.Count > 0 ? _people[0] : null;
    }

    private List<TeamDirectoryPerson> GetDirectReports(string managerId)
    {
        var list = new List<TeamDirectoryPerson>();
        for (int i = 0; i < _people.Count; i++)
            if (string.Equals(_people[i].ManagerId, managerId, StringComparison.Ordinal)) list.Add(_people[i]);
        return list;
    }

    private int CountDirectReports(string managerId)
    {
        int n = 0;
        for (int i = 0; i < _people.Count; i++)
            if (string.Equals(_people[i].ManagerId, managerId, StringComparison.Ordinal)) n++;
        return n;
    }

    private int CountSubtreeNodes(string personId)
    {
        int n = 1;
        for (int i = 0; i < _people.Count; i++)
            if (string.Equals(_people[i].ManagerId, personId, StringComparison.Ordinal)) n += CountSubtreeNodes(_people[i].Id);
        return n;
    }

    private void CollectDescendants(string personId, HashSet<string> sink)
    {
        for (int i = 0; i < _people.Count; i++)
        {
            if (string.Equals(_people[i].ManagerId, personId, StringComparison.Ordinal) && sink.Add(_people[i].Id))
            {
                CollectDescendants(_people[i].Id, sink);
            }
        }
    }

    private bool IsDescendantOf(string candidateId, string ancestorId)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        CollectDescendants(ancestorId, set);
        return set.Contains(candidateId);
    }

    private bool HasActiveFilters()
        => !string.IsNullOrWhiteSpace(_searchQuery)
            || !string.Equals(_teamFilter, "all", StringComparison.Ordinal)
            || !string.Equals(_officeFilter, "all", StringComparison.Ordinal)
            || !string.Equals(_statusFilter, "any", StringComparison.Ordinal);

    private List<TeamDirectoryPerson> GetFilteredPeople()
    {
        string q = _searchQuery.Trim();
        var list = new List<TeamDirectoryPerson>(_people.Count);
        for (int i = 0; i < _people.Count; i++)
        {
            var p = _people[i];
            if (_teamFilter != "all" && !string.Equals(p.Team, _teamFilter, StringComparison.Ordinal)) continue;
            if (_officeFilter != "all" && !string.Equals(p.Office, _officeFilter, StringComparison.Ordinal)) continue;
            if (_statusFilter != "any" && !string.Equals(ResolveStatus(p, _viewerAway, ViewerId).Kind, _statusFilter, StringComparison.Ordinal)) continue;
            if (q.Length > 0 && !MatchesQuery(p, q)) continue;
            list.Add(p);
        }
        return list;
    }

    private static bool MatchesQuery(TeamDirectoryPerson p, string q)
    {
        if (p.Name.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (p.Role.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (p.Team.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (p.Office.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (p.City is not null && p.City.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        if (p.Email.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        for (int i = 0; i < p.Skills.Count; i++)
            if (p.Skills[i].Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private List<(string Team, List<TeamDirectoryPerson> People)> GetGroupedPeople(List<TeamDirectoryPerson> filtered)
    {
        var groups = new List<(string, List<TeamDirectoryPerson>)>();
        for (int t = 0; t < AllTeams.Count; t++)
        {
            string teamId = AllTeams[t].Id;
            var members = new List<TeamDirectoryPerson>();
            for (int i = 0; i < filtered.Count; i++)
                if (string.Equals(filtered[i].Team, teamId, StringComparison.Ordinal)) members.Add(filtered[i]);
            if (members.Count == 0) continue;

            members.Sort((a, b) =>
            {
                bool aLead = IsTeamLead(a);
                bool bLead = IsTeamLead(b);
                if (aLead != bLead) return aLead ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            groups.Add((teamId, members));
        }
        return groups;
    }

    private bool IsTeamLead(TeamDirectoryPerson p)
    {
        if (string.IsNullOrEmpty(p.ManagerId)) return true;
        var mgr = FindPerson(p.ManagerId);
        return mgr is null || !string.Equals(mgr.Team, p.Team, StringComparison.Ordinal);
    }

    private List<TeamDirectoryPerson> GetSortedPeople(List<TeamDirectoryPerson> filtered)
    {
        var list = new List<TeamDirectoryPerson>(filtered);
        list.Sort((a, b) =>
        {
            string ka = _sortKey switch { "team" => a.Team, "office" => a.Office, "started" => a.Started, _ => a.Name };
            string kb = _sortKey switch { "team" => b.Team, "office" => b.Office, "started" => b.Started, _ => b.Name };
            int cmp = string.Compare(ka, kb, StringComparison.OrdinalIgnoreCase) * _sortDir;
            return cmp != 0 ? cmp : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
        return list;
    }

    private List<TeamDirectoryTimeOff> GetPendingTimeOff()
    {
        var list = new List<TeamDirectoryTimeOff>();
        for (int i = 0; i < _timeOff.Count; i++)
            if (_timeOff[i].Status == "pending") list.Add(_timeOff[i]);
        return list;
    }

    private int CountPendingTimeOff()
    {
        int n = 0;
        for (int i = 0; i < _timeOff.Count; i++)
            if (_timeOff[i].Status == "pending") n++;
        return n;
    }

    private List<TeamDirectoryTimeOff> GetCalendarTimeOff()
    {
        var list = new List<TeamDirectoryTimeOff>();
        for (int i = 0; i < _timeOff.Count; i++)
        {
            var r = _timeOff[i];
            if (IsoToDayNumber(r.To) >= s_calStartDayNum && IsoToDayNumber(r.From) < s_calStartDayNum + CalendarDaysCount)
            {
                list.Add(r);
            }
        }
        list.Sort((a, b) => IsoToDayNumber(a.From).CompareTo(IsoToDayNumber(b.From)));
        return list;
    }

    private List<TeamDirectoryTimeOff> GetUpcomingApprovedTimeOff()
    {
        var list = new List<TeamDirectoryTimeOff>();
        for (int i = 0; i < _timeOff.Count; i++)
        {
            var r = _timeOff[i];
            if (r.Status == "approved" && IsoToDayNumber(r.To) >= s_todayDayNum) list.Add(r);
        }
        list.Sort((a, b) => IsoToDayNumber(a.From).CompareTo(IsoToDayNumber(b.From)));
        return list;
    }

    private List<TeamDirectoryTimeOff> GetUpcomingTimeOffForPerson(string personId)
    {
        var list = new List<TeamDirectoryTimeOff>();
        for (int i = 0; i < _timeOff.Count; i++)
        {
            var r = _timeOff[i];
            if (string.Equals(r.PersonId, personId, StringComparison.Ordinal) && r.Status == "approved" && IsoToDayNumber(r.To) >= s_todayDayNum)
                list.Add(r);
        }
        return list;
    }

    private string ComputeHeaderMeta()
    {
        if (_activePage == "org")
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} teams, {1} people", AllTeams.Count, _people.Count);
        }
        if (_activePage == "timeoff")
        {
            int pending = CountPendingTimeOff();
            return pending > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0} waiting for you", pending)
                : "All caught up";
        }
        int filteredCount = GetFilteredPeople().Count;
        return HasActiveFilters()
            ? string.Format(CultureInfo.InvariantCulture, "{0} of {1}", filteredCount, _people.Count)
            : string.Format(CultureInfo.InvariantCulture, "{0} people in {1} offices", _people.Count, AllOffices.Count);
    }

    private static int ComputeGridColumns(float w)
    {
        if (w < 460f) return 1;
        return Math.Max(1, Math.Min(4, (int)MathF.Floor((w + 8f) / 236f)));
    }

    private static string FirstName(string fullName)
    {
        int sp = fullName.IndexOf(' ');
        return sp > 0 ? fullName[..sp] : fullName;
    }

    private static bool IsKnownTeam(string team)
    {
        for (int i = 0; i < AllTeams.Count; i++)
            if (string.Equals(AllTeams[i].Id, team, StringComparison.Ordinal)) return true;
        return false;
    }

    private static string TeamTone(string team)
    {
        for (int i = 0; i < AllTeams.Count; i++)
            if (string.Equals(AllTeams[i].Id, team, StringComparison.Ordinal)) return AllTeams[i].Tone;
        return "sky";
    }

    private static SvgDocument TeamIcon(string team) => team switch
    {
        "Engineering" => ArcIcons.Code,
        "Design" => s_iconPenTool,
        "Go-to-market" => s_iconMegaphone,
        _ => s_iconBriefcase,
    };

    private static SvgDocument StatusIcon(string kind) => kind switch
    {
        "available" => ArcIcons.CircleCheck,
        "meeting" => s_iconCalendarClock,
        "out" => s_iconPlane,
        "joining" => ArcIcons.Hourglass,
        "offline" => ArcIcons.Moon,
        _ => s_iconCircleDashed,
    };

    private static SvgDocument DayPhaseIcon(int minutes, out bool isDay)
    {
        double hours = minutes / 60.0;
        if (hours >= 6.0 && hours < 9.0) { isDay = false; return s_iconSunrise; }
        if (hours >= 9.0 && hours < 17.0) { isDay = true; return ArcIcons.Sun; }
        if (hours >= 17.0 && hours < 21.0) { isDay = false; return s_iconSunset; }
        isDay = false;
        return ArcIcons.Moon;
    }

    private static Color ResolveToneColor(string tone, bool isDark)
    {
        double l = isDark ? 0.72 : 0.54;
        double c = isDark ? 0.14 : 0.15;
        double h = tone switch
        {
            "sky" => 232.0,
            "orchid" => 318.0,
            "teal" => 178.0,
            "amber" => 72.0,
            "violet" => 285.0,
            _ => 232.0,
        };
        return Oklch.ToColor(l, c, h);
    }

    private static Color ResolveStatusColor(string kind, ArcDesignTokens tokens, bool isDark) => kind switch
    {
        "available" => tokens.Success,
        "meeting" => tokens.Warning,
        "out" => tokens.Accent,
        "joining" => ResolveToneColor("violet", isDark),
        _ => tokens.TextMuted,
    };

    private static string StatusColorClass(string kind) => kind switch
    {
        "available" => "text-success",
        "meeting" => "text-warning",
        "out" => "text-accent",
        "joining" => "text-accent",
        _ => "text-muted",
    };

    private static Color BlendColor(Color a, Color b, double t)
    {
        float f = (float)Math.Clamp(t, 0.0, 1.0);
        return new Color(
            a.R + (b.R - a.R) * f,
            a.G + (b.G - a.G) * f,
            a.B + (b.B - a.B) * f,
            a.A + (b.A - a.A) * f);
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

    private static (int Y, int M, int D) ParseIsoParts(string iso)
    {
        if (DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dt))
            return (dt.Year, dt.Month, dt.Day);
        return (2026, 11, 12);
    }

    private static int IsoToDayNumber(string iso)
    {
        var (y, m, d) = ParseIsoParts(iso);
        var dt = new DateTime(y, m, d, 0, 0, 0, DateTimeKind.Utc);
        return (int)Math.Round((dt - DateTime.UnixEpoch).TotalDays);
    }

    private static DateTime DayNumberToDateTime(int dayNumber)
        => DateTime.UnixEpoch.AddDays(dayNumber);

    private static SvgDocument ParseLucideSvg(string innerElements)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            innerElements + "</svg>");

    private static List<(double Start, double End)> WrapHourSegments(double startH, double endH)
    {
        double s = ((startH % 24.0) + 24.0) % 24.0;
        double span = endH - startH;
        double e = s + span;
        if (e <= 24.0) return [(s, e)];
        return [(s, 24.0), (0.0, e - 24.0)];
    }

    // ----------------------------------------------------------------- Isolated Leaf Components (0 Root Rebuilds)

    /// <summary>Left Saltmarsh workspace sidebar: nav, office clocks, favorites, and viewer away toggle.</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public TeamDirectory Owner { get; set; } = null!;
        public State<int> SidebarVersion { get; set; } = null!;
        public State<string> PeopleCountText { get; set; } = null!;
        public State<string> PendingCountText { get; set; } = null!;

        protected override Node Build()
        {
            _ = SidebarVersion.Value;
            var o = Owner;
            var viewer = o.GetViewer();
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            string wsName = string.IsNullOrWhiteSpace(o.WorkspaceName) ? DefaultWorkspaceName : o.WorkspaceName;

            // Workspace header
            var wsMark = new Span
            {
                Class = "flex size-6 shrink-0 items-center justify-center rounded-[7px] text-[11px] font-semibold text-white",
                Style = "background: " + Oklch.ToCssHex(ResolveToneColor("teal", isDark)),
                Children = [new UIText(wsName[..1].ToUpperInvariant())],
            };

            var quickInviteBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = "Invite people",
                OnClick = _ => o.OpenInvite(),
                Children = [BlockParts.Glyph(s_iconUserPlus, "size-3.5")],
            };
            quickInviteBtn.Attributes["type"] = "button";
            quickInviteBtn.Attributes["data-slot"] = "arc-team-sidebar-invite";

            var brandHead = new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border-subtle px-3 py-3",
                Children =
                [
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
                                    new Span { Class = "text-sm font-semibold text-foreground truncate leading-tight", Children = [new UIText(wsName)] },
                                    new Span { Class = "text-[11px] text-muted truncate leading-tight tabular-nums", Children = [new UIText(o._people.Count.ToString(CultureInfo.InvariantCulture) + " people")] },
                                ],
                            },
                        ],
                    },
                    quickInviteBtn,
                ],
            };

            // Quick search trigger
            var findBtn = new UIButton
            {
                Class = "mx-2.5 mt-2.5 flex items-center justify-between gap-2 rounded-[8px] border border-border bg-background/70 px-2.5 py-1.5 text-xs text-muted hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => o.FocusSearch(),
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex items-center gap-2 min-w-0",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0"),
                            new Span { Class = "truncate", Children = [new UIText("Find a person")] },
                        ],
                    },
                    new Span
                    {
                        Class = "inline-flex h-4 min-w-4 items-center justify-center rounded-[4px] border border-border px-1 text-[10px] text-muted",
                        Children = [new UIText("/")],
                    },
                ],
            };
            findBtn.Attributes["type"] = "button";
            findBtn.Attributes["data-slot"] = "arc-team-sidebar-search";

            // Primary nav
            var navList = new Div
            {
                Class = "flex flex-col gap-0.5 px-2 py-2.5",
                Children =
                [
                    BuildNavItem("people", "People", ArcIcons.Users, o._activePage == "people", () => o.SetPage("people"), UIText.Bind(() => PeopleCountText.Value)),
                    BuildNavItem("org", "Org chart", s_iconNetwork, o._activePage == "org", () => o.SetPage("org"), null),
                    BuildNavItem("timeoff", "Time off", ArcIcons.CalendarDays, o._activePage == "timeoff", () => o.SetPage("timeoff"), UIText.Bind(() => PendingCountText.Value)),
                ],
            };

            // Offices clocks section
            var officeNodes = new NodeList();
            for (int i = 0; i < AllOffices.Count; i++)
            {
                var off = AllOffices[i];
                string officeId = off.Id;
                int total = 0, working = 0;
                for (int p = 0; p < o._people.Count; p++)
                {
                    if (!string.Equals(o._people[p].Office, officeId, StringComparison.Ordinal)) continue;
                    total++;
                    string sk = ResolveStatus(o._people[p], o._viewerAway, o.ViewerId).Kind;
                    if (sk is "available" or "meeting") working++;
                }

                int mins = LocalMinutesForOffset(off.UtcOffset);
                var phaseIcon = DayPhaseIcon(mins, out bool isDay);
                bool active = o._activePage == "people" && string.Equals(o._officeFilter, officeId, StringComparison.Ordinal);

                var clockBtn = new UIButton
                {
                    Class = active
                        ? "flex w-full items-center gap-2.5 rounded-[8px] bg-surface-muted px-2.5 py-1.5 text-left text-foreground cursor-pointer outline-none"
                        : "flex w-full items-center gap-2.5 rounded-[8px] px-2.5 py-1.5 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                    OnClick = _ => o.SetOfficeFilter(officeId, toggle: true),
                    Children =
                    [
                        BlockParts.Glyph(phaseIcon, BlockParts.Cn("size-3.5 shrink-0", isDay ? "text-warning" : "text-muted")),
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col",
                            Children =
                            [
                                new Span { Class = "text-[12.5px] font-medium text-foreground truncate leading-tight", Children = [new UIText(off.Label)] },
                                new Span
                                {
                                    Class = "text-[11px] text-muted truncate leading-tight tabular-nums",
                                    Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0} of {1} working now", working, total))],
                                },
                            ],
                        },
                        new Span
                        {
                            Class = BlockParts.Cn("shrink-0 self-start pt-0.5 text-[12px] tabular-nums", active ? "text-foreground font-medium" : "text-secondary"),
                            Children = [new UIText(FormatClockTime(mins))],
                        },
                    ],
                };
                clockBtn.Attributes["type"] = "button";
                clockBtn.Attributes["data-slot"] = "arc-team-office-clock";
                clockBtn.Attributes["data-office"] = officeId;
                clockBtn.Attributes["aria-pressed"] = active ? "true" : "false";
                officeNodes.Add(clockBtn);
            }

            var scrollBody = new NodeList
            {
                new Div
                {
                    Class = "flex flex-col gap-1 px-2 pb-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 px-2.5 py-1 text-[11px] font-medium uppercase tracking-wider text-muted",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Clock3, "size-3 shrink-0"),
                                new UIText("Offices"),
                            ],
                        },
                        new Div { Class = "flex flex-col gap-0.5", Children = officeNodes },
                    ],
                },
            };

            // Favorites section
            var favNodes = new NodeList();
            for (int i = 0; i < o._people.Count; i++)
            {
                var p = o._people[i];
                if (!o._favorites.Contains(p.Id)) continue;
                string pid = p.Id;
                bool sel = o._profileOpen && string.Equals(o._selectedId, pid, StringComparison.Ordinal);
                var favBtn = new UIButton
                {
                    Class = sel
                        ? "flex w-full items-center gap-2 rounded-[8px] bg-surface-muted px-2.5 py-1.5 text-left text-foreground cursor-pointer outline-none"
                        : "flex w-full items-center gap-2 rounded-[8px] px-2.5 py-1.5 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                    OnClick = _ => o.SelectPerson(pid, openProfile: true),
                    Children =
                    [
                        new Avatar { Name = p.Name, Size = ControlSize.Small, Class = "size-5 text-[9px] shrink-0" },
                        new Span { Class = "flex-1 truncate text-[12.5px]", Children = [new UIText(p.Name)] },
                    ],
                };
                favBtn.Attributes["type"] = "button";
                favBtn.Attributes["data-slot"] = "arc-team-favorite-item";
                favBtn.Attributes["data-person"] = pid;
                favNodes.Add(favBtn);
            }

            if (favNodes.Count > 0)
            {
                scrollBody.Add(new Div
                {
                    Class = "flex flex-col gap-1 px-2 pt-2 pb-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "px-2.5 py-1 text-[11px] font-medium uppercase tracking-wider text-muted",
                            Children = [new UIText("Favorites")],
                        },
                        new Div { Class = "flex flex-col gap-0.5", Children = favNodes },
                    ],
                });
            }

            // Account footer with Your profile & Appear away toggle
            var profileBtn = new UIButton
            {
                Class = "flex flex-1 min-w-0 items-center gap-2 rounded-[8px] p-1 text-left hover:bg-surface-muted cursor-pointer outline-none",
                OnClick = _ => o.SelectPerson(viewer.Id, openProfile: true),
                Children =
                [
                    new Avatar { Name = viewer.Name, Size = ControlSize.Small, Class = "size-7 text-[11px] shrink-0" },
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText(viewer.Name)] },
                            new Span
                            {
                                Class = "text-[11px] text-muted truncate leading-tight",
                                Children = [new UIText(o._viewerAway ? "Appearing away" : viewer.Email)],
                            },
                        ],
                    },
                ],
            };
            profileBtn.Attributes["type"] = "button";
            profileBtn.Attributes["data-slot"] = "arc-team-viewer-profile";

            var awayBtn = new UIButton
            {
                Class = o._viewerAway
                    ? "inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] bg-warning/15 text-warning cursor-pointer"
                    : "inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = "Appear away",
                OnClick = _ => o.ToggleViewerAway(),
                Children = [BlockParts.Glyph(ArcIcons.Moon, "size-3.5")],
            };
            awayBtn.Attributes["type"] = "button";
            awayBtn.Attributes["data-slot"] = "arc-team-away-toggle";
            awayBtn.Attributes["aria-pressed"] = o._viewerAway ? "true" : "false";

            var footer = new Div
            {
                Class = "flex items-center gap-1.5 border-t border-border-subtle px-2.5 py-2",
                Children = [profileBtn, awayBtn],
            };

            var aside = new Div
            {
                Class = "hidden md:flex w-[232px] shrink-0 flex-col border-r border-border bg-surface",
                Children =
                [
                    brandHead,
                    findBtn,
                    navList,
                    new Div { Class = "flex flex-1 min-h-0 flex-col overflow-y-auto", Children = scrollBody },
                    footer,
                ],
            };
            aside.Attributes["data-slot"] = "arc-team-sidebar";
            return aside;
        }

        private static UIButton BuildNavItem(string navId, string label, SvgDocument icon, bool active, Action onClick, Node? countNode)
        {
            var children = new NodeList
            {
                BlockParts.Glyph(icon, "size-3.5 shrink-0"),
                new Span { Class = "flex-1 truncate text-[13px]", Children = [new UIText(label)] },
            };
            if (countNode is not null)
            {
                children.Add(new Span { Class = "text-[11px] text-muted tabular-nums", Children = [countNode] });
            }
            var btn = new UIButton
            {
                Class = active
                    ? "flex w-full items-center gap-2.5 rounded-[8px] bg-surface-muted px-2.5 py-1.5 text-left font-medium text-foreground cursor-pointer outline-none"
                    : "flex w-full items-center gap-2.5 rounded-[8px] px-2.5 py-1.5 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-nav"] = navId;
            if (active) btn.Attributes["aria-current"] = "page";
            return btn;
        }
    }

    /// <summary>Top header bar leaf with page title, compact mobile switcher, Undo notice, Invite trigger, and People filter bar.</summary>
    private sealed partial class HeaderLeaf : Component
    {
        public TeamDirectory Owner { get; set; } = null!;
        public State<int> HeaderVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = HeaderVersion.Value;
            var o = Owner;
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            string wsName = string.IsNullOrWhiteSpace(o.WorkspaceName) ? DefaultWorkspaceName : o.WorkspaceName;
            string pageTitle = o._activePage == "org" ? "Org chart" : o._activePage == "timeoff" ? "Time off" : "People";
            string meta = o.ComputeHeaderMeta();

            // Right actions: optional Undo notice + primary Invite button
            var rightActions = new NodeList();
            if (!string.IsNullOrEmpty(o._noticeText))
            {
                var noticeChildren = new NodeList
                {
                    new Span { Class = "truncate text-xs text-secondary", Children = [new UIText(o._noticeText)] },
                };
                if (o._noticeUndo is not null)
                {
                    var undoBtn = new UIButton
                    {
                        Class = "inline-flex h-6 shrink-0 items-center gap-1 rounded-[6px] px-1.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => o.UndoNotice(),
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Undo2, "size-3"),
                            new UIText("Undo"),
                        ],
                    };
                    undoBtn.Attributes["type"] = "button";
                    undoBtn.Attributes["data-slot"] = "arc-team-notice-undo";
                    noticeChildren.Add(undoBtn);
                }

                var noticeEl = new Div
                {
                    Class = "inline-flex h-8 max-w-[260px] items-center gap-1.5 rounded-[8px] bg-surface-muted/80 pl-2.5 pr-1",
                    Children = noticeChildren,
                };
                noticeEl.Attributes["data-slot"] = "arc-team-notice";
                rightActions.Add(noticeEl);
            }

            var inviteBtn = new UIButton
            {
                Class = "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] bg-accent px-3 text-[13px] font-medium text-accent-foreground hover:opacity-90 cursor-pointer outline-none",
                OnClick = _ =>
                {
                    if (o._inviteOpen) o.CloseInvite();
                    else o.OpenInvite();
                },
                Children =
                [
                    BlockParts.Glyph(s_iconUserPlus, "size-3.5 shrink-0"),
                    new UIText("Invite"),
                ],
            };
            inviteBtn.Attributes["type"] = "button";
            inviteBtn.Attributes["data-slot"] = "arc-team-invite-trigger";
            rightActions.Add(inviteBtn);

            // Compact mobile page switcher (hidden on md+ where sidebar is visible)
            var mobileNav = new Div
            {
                Class = "flex md:hidden items-center gap-1 mt-2",
                Children =
                [
                    BuildMobilePagePill("people", "People", o._activePage == "people", () => o.SetPage("people")),
                    BuildMobilePagePill("org", "Org chart", o._activePage == "org", () => o.SetPage("org")),
                    BuildMobilePagePill("timeoff", "Time off", o._activePage == "timeoff", () => o.SetPage("timeoff")),
                ],
            };

            var topRow = new Div
            {
                Class = "flex items-center justify-between gap-3 px-4 md:px-6 pt-3.5 pb-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(wsName)] },
                            new Div
                            {
                                Class = "flex items-baseline gap-2.5 min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[16px] font-semibold tracking-tight text-foreground truncate", Children = [new UIText(pageTitle)] },
                                    new Span { Class = "text-xs text-muted truncate tabular-nums", Children = [new UIText(meta)] },
                                ],
                            },
                            mobileNav,
                        ],
                    },
                    new Div { Class = "flex items-center gap-2 shrink-0", Children = rightActions },
                ],
            };

            var headerChildren = new NodeList { topRow };

            // Below row: Filters bar (only on People page)
            if (o._activePage == "people")
            {
                headerChildren.Add(BuildFiltersBar(o, isDark));
            }

            var header = new Div
            {
                Class = "relative z-10 flex flex-col border-b border-border bg-background",
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-team-header";
            return header;
        }

        private Div BuildFiltersBar(TeamDirectory o, bool isDark)
        {
            bool hasQuery = !string.IsNullOrEmpty(o._searchQuery);

            var searchInput = new UIInput
            {
                Ref = o._searchInputRef,
                Value = o._searchQuery,
                Placeholder = "Search people, roles, skills",
                Class = "h-full w-full min-w-0 flex-1 border-0 bg-transparent text-[13px] text-foreground placeholder:text-muted outline-none",
                OnInput = e => o.SetSearchQuery(e.Value),
                OnKeyDown = e =>
                {
                    if (e.Key == "Escape")
                    {
                        e.PreventDefault();
                        if (!string.IsNullOrEmpty(o._searchQuery)) o.SetSearchQuery("");
                    }
                },
            };
            searchInput.Attributes["data-slot"] = "arc-team-search";
            searchInput.Attributes["aria-label"] = "Search people";

            var searchChildren = new NodeList
            {
                BlockParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0"),
                searchInput,
            };
            if (hasQuery)
            {
                var clr = new UIButton
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-[5px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    AriaLabel = "Clear search",
                    OnClick = _ => o.SetSearchQuery(""),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
                };
                clr.Attributes["type"] = "button";
                clr.Attributes["data-slot"] = "arc-team-search-clear";
                searchChildren.Add(clr);
            }
            else
            {
                searchChildren.Add(new Span
                {
                    Class = "hidden sm:inline-flex h-4 min-w-4 shrink-0 items-center justify-center rounded-[4px] border border-border px-1 text-[10px] text-muted",
                    Children = [new UIText("/")],
                });
            }

            var searchBox = new Div
            {
                Class = "flex h-8 w-[248px] max-w-full min-w-[160px] flex-1 sm:flex-none items-center gap-2 rounded-[8px] border border-border bg-surface px-2.5",
                Children = searchChildren,
            };

            // Team filter dropdown
            bool teamActive = o._teamFilter != "all";
            var teamTrigger = new UIButton
            {
                Class = teamActive
                    ? "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-accent/40 bg-accent/10 px-2.5 text-[13px] text-foreground cursor-pointer"
                    : "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-transparent px-2.5 text-[13px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    o._openHeaderMenu = o._openHeaderMenu == "team" ? null : "team";
                    o.BumpHeader();
                },
                Children =
                [
                    teamActive
                        ? new Span
                        {
                            Class = "inline-flex shrink-0",
                            Style = "color: " + Oklch.ToCssHex(ResolveToneColor(TeamTone(o._teamFilter), isDark)),
                            Children = [BlockParts.Glyph(TeamIcon(o._teamFilter), "size-3.5")],
                        }
                        : BlockParts.Glyph(ArcIcons.Users, "size-3.5 text-muted shrink-0"),
                    new Span { Children = [new UIText(teamActive ? o._teamFilter : "Team")] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted shrink-0"),
                ],
            };
            teamTrigger.Attributes["type"] = "button";
            teamTrigger.Attributes["data-slot"] = "arc-team-filter-team";

            var teamWrapChildren = new NodeList { teamTrigger };
            if (o._openHeaderMenu == "team")
            {
                var menuOpts = new NodeList
                {
                    BuildMenuOption("all", "All teams", o._people.Count.ToString(CultureInfo.InvariantCulture), o._teamFilter == "all", () => o.SetTeamFilter("all"), "team"),
                };
                for (int i = 0; i < AllTeams.Count; i++)
                {
                    string tid = AllTeams[i].Id;
                    int cnt = 0;
                    for (int p = 0; p < o._people.Count; p++)
                        if (string.Equals(o._people[p].Team, tid, StringComparison.Ordinal)) cnt++;
                    menuOpts.Add(BuildMenuOption(tid, tid, cnt.ToString(CultureInfo.InvariantCulture), o._teamFilter == tid, () => o.SetTeamFilter(tid), "team"));
                }
                var menu = new Div
                {
                    Class = "absolute top-9 left-0 z-30 flex w-[212px] flex-col rounded-[12px] border border-border bg-surface p-1 shadow-floating",
                    Children = menuOpts,
                };
                menu.Attributes["data-slot"] = "arc-team-menu-team";
                teamWrapChildren.Add(menu);
            }
            var teamWrap = new Div { Class = "relative", Children = teamWrapChildren };

            // Status filter dropdown
            bool statusActive = o._statusFilter != "any";
            string statusLabel = "Status";
            for (int i = 0; i < StatusFilters.Count; i++)
                if (StatusFilters[i].Value == o._statusFilter && statusActive) { statusLabel = StatusFilters[i].Label; break; }

            var statusTrigger = new UIButton
            {
                Class = statusActive
                    ? "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-accent/40 bg-accent/10 px-2.5 text-[13px] text-foreground cursor-pointer"
                    : "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-transparent px-2.5 text-[13px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    o._openHeaderMenu = o._openHeaderMenu == "status" ? null : "status";
                    o.BumpHeader();
                },
                Children =
                [
                    BlockParts.Glyph(statusActive ? StatusIcon(o._statusFilter) : s_iconCircleDashed,
                        BlockParts.Cn("size-3.5 shrink-0", statusActive ? StatusColorClass(o._statusFilter) : "text-muted")),
                    new Span { Children = [new UIText(statusLabel)] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted shrink-0"),
                ],
            };
            statusTrigger.Attributes["type"] = "button";
            statusTrigger.Attributes["data-slot"] = "arc-team-filter-status";

            var statusWrapChildren = new NodeList { statusTrigger };
            if (o._openHeaderMenu == "status")
            {
                var menuOpts = new NodeList();
                for (int i = 0; i < StatusFilters.Count; i++)
                {
                    var (val, lbl) = StatusFilters[i];
                    string? hint = null;
                    if (val != "any")
                    {
                        int cnt = 0;
                        for (int p = 0; p < o._people.Count; p++)
                            if (ResolveStatus(o._people[p], o._viewerAway, o.ViewerId).Kind == val) cnt++;
                        hint = cnt.ToString(CultureInfo.InvariantCulture);
                    }
                    menuOpts.Add(BuildMenuOption(val, lbl, hint, o._statusFilter == val, () => o.SetStatusFilter(val), "status"));
                }
                var menu = new Div
                {
                    Class = "absolute top-9 left-0 z-30 flex w-[212px] flex-col rounded-[12px] border border-border bg-surface p-1 shadow-floating",
                    Children = menuOpts,
                };
                menu.Attributes["data-slot"] = "arc-team-menu-status";
                statusWrapChildren.Add(menu);
            }
            var statusWrap = new Div { Class = "relative", Children = statusWrapChildren };

            var barChildren = new NodeList { searchBox, teamWrap, statusWrap };

            // Active office filter removable chip
            if (o._officeFilter != "all")
            {
                var offChip = new UIButton
                {
                    Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-[13px] text-foreground hover:bg-surface-muted cursor-pointer",
                    AriaLabel = "Remove office filter " + o._officeFilter,
                    OnClick = _ => o.SetOfficeFilter("all", toggle: false),
                    Children =
                    [
                        new UIText(o._officeFilter),
                        BlockParts.Glyph(ArcIcons.X, "size-3.5 text-muted"),
                    ],
                };
                offChip.Attributes["type"] = "button";
                offChip.Attributes["data-slot"] = "arc-team-office-chip";
                barChildren.Add(offChip);
            }

            if (o.HasActiveFilters())
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex h-8 items-center rounded-[8px] px-2.5 text-[13px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ClearFilters(),
                    Children = [new UIText("Clear")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-team-clear-filters";
                barChildren.Add(clearBtn);
            }

            // Grid / List segmented toggle
            var gridBtn = BuildSegmentedBtn("Grid", o._activeView == "grid", "arc-team-view-grid", () => o.SetView("grid"));
            var listBtn = BuildSegmentedBtn("List", o._activeView == "list", "arc-team-view-list", () => o.SetView("list"));
            var segmented = new Div
            {
                Class = "ml-auto inline-flex items-center rounded-[9px] border border-border bg-surface-muted/60 p-0.5",
                Children = [gridBtn, listBtn],
            };
            barChildren.Add(segmented);

            return new Div
            {
                Class = "flex flex-wrap items-center gap-1.5 px-4 md:px-6 pb-3",
                Children = barChildren,
            };
        }

        private static UIButton BuildMobilePagePill(string navId, string label, bool active, Action onClick)
        {
            var btn = new UIButton
            {
                Class = active
                    ? "inline-flex h-7 items-center rounded-[7px] bg-surface-muted px-2.5 text-xs font-medium text-foreground cursor-pointer"
                    : "inline-flex h-7 items-center rounded-[7px] px-2.5 text-xs text-secondary hover:bg-surface-muted/60 cursor-pointer",
                OnClick = _ => onClick(),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-mobile-nav"] = navId;
            return btn;
        }

        private static UIButton BuildSegmentedBtn(string label, bool active, string slot, Action onClick)
        {
            var btn = new UIButton
            {
                Class = active
                    ? "inline-flex h-[26px] items-center rounded-[7px] bg-surface px-3 text-[12.5px] font-medium text-foreground shadow-resting cursor-pointer"
                    : "inline-flex h-[26px] items-center rounded-[7px] px-3 text-[12.5px] text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => onClick(),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            return btn;
        }

        private static UIButton BuildMenuOption(string val, string label, string? hint, bool selected, Action onClick, string group)
        {
            var children = new NodeList
            {
                new Span { Class = "flex-1 truncate text-left", Children = [new UIText(label)] },
            };
            if (!string.IsNullOrEmpty(hint))
            {
                children.Add(new Span { Class = "text-[11.5px] text-muted tabular-nums", Children = [new UIText(hint)] });
            }
            if (selected)
            {
                children.Add(BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground shrink-0"));
            }
            var btn = new UIButton
            {
                Class = selected
                    ? "flex h-8 w-full items-center gap-2 rounded-[8px] bg-surface-muted px-2.5 text-[13px] font-medium text-foreground cursor-pointer"
                    : "flex h-8 w-full items-center gap-2 rounded-[8px] px-2.5 text-[13px] text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer",
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-option"] = group + ":" + val;
            return btn;
        }
    }

    /// <summary>Isolated slide-over Member Profile panel leaf (0 root rebuilds).</summary>
    private sealed partial class ProfilePanelLeaf : Component
    {
        public TeamDirectory Owner { get; set; } = null!;
        public State<int> ProfileVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = ProfileVersion.Value;
            var o = Owner;
            if (!o._profileOpen)
            {
                return new Div { Class = "hidden" };
            }

            var person = o.GetSelectedPerson();
            var viewer = o.GetViewer();
            var status = ResolveStatus(person, o._viewerAway, o.ViewerId);
            var manager = o.FindPerson(person.ManagerId);
            var reports = o.GetDirectReports(person.Id);
            var awayItems = o.GetUpcomingTimeOffForPerson(person.Id);
            bool isSelf = string.Equals(person.Id, viewer.Id, StringComparison.Ordinal);
            bool starred = o._favorites.Contains(person.Id);
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            string first = FirstName(person.Name);

            // Close button
            var closeBtn = new UIButton
            {
                Class = "absolute top-3.5 right-3.5 inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = "Close profile",
                OnClick = _ => o.CloseProfile(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["data-slot"] = "arc-team-profile-close";

            // Profile header
            var roleChildren = new NodeList { new UIText(person.Role) };
            if (!string.IsNullOrEmpty(person.Pronouns))
            {
                roleChildren.Add(new Span { Class = "text-muted", Children = [new UIText(", " + person.Pronouns)] });
            }

            var head = new Div
            {
                Class = "flex items-center gap-3 pr-8",
                Children =
                [
                    new Avatar { Name = person.Name, Size = ControlSize.Medium, Class = "size-10 text-xs shrink-0" },
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-[15.5px] font-semibold tracking-tight text-foreground truncate leading-snug", Children = [new UIText(person.Name)] },
                            new Span { Class = "text-[12.5px] text-secondary truncate", Children = roleChildren },
                        ],
                    },
                ],
            };

            // Status row
            var statusRow = new Div
            {
                Class = "inline-flex items-center gap-1.5 text-[13px] text-secondary",
                Children =
                [
                    BlockParts.Glyph(StatusIcon(status.Kind), BlockParts.Cn("size-3.5 shrink-0", StatusColorClass(status.Kind))),
                    new Span { Children = [new UIText(status.Label)] },
                ],
            };

            // Actions row: Message + Copy email + Star
            var msgBtn = new UIButton
            {
                Class = isSelf
                    ? "inline-flex h-8 flex-1 min-w-0 items-center justify-center gap-1 rounded-[8px] bg-accent/45 px-2 text-[12px] font-medium text-accent-foreground cursor-default"
                    : "inline-flex h-8 flex-1 min-w-0 items-center justify-center gap-1 rounded-[8px] bg-accent px-2 text-[12px] font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
                Disabled = isSelf,
                OnClick = _ =>
                {
                    o._composeOpen = !o._composeOpen;
                    o._composeSentMessage = null;
                    o.BumpProfile();
                },
                Children =
                [
                    BlockParts.Glyph(ArcIcons.MessageSquare, "size-3.5 shrink-0"),
                    new Span { Class = "truncate", Children = [new UIText("Message")] },
                ],
            };
            msgBtn.Attributes["type"] = "button";
            msgBtn.Attributes["data-slot"] = "arc-team-profile-message";
            msgBtn.Attributes["aria-expanded"] = o._composeOpen ? "true" : "false";

            var starBtn = new UIButton
            {
                Class = starred
                    ? "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface-raised text-warning hover:bg-surface-muted cursor-pointer"
                    : "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface-raised text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = starred ? "Remove from favorites" : "Add to favorites",
                OnClick = _ => o.ToggleFavorite(person.Id),
                Children = [BlockParts.Glyph(ArcIcons.Star, "size-4")],
            };
            starBtn.Attributes["type"] = "button";
            starBtn.Attributes["data-slot"] = "arc-team-profile-star";
            starBtn.Attributes["aria-pressed"] = starred ? "true" : "false";

            var actionsRow = new Div
            {
                Class = "flex items-center gap-1.5 min-w-0",
                Children =
                [
                    msgBtn,
                    new CopyButton
                    {
                        Text = person.Email,
                        Label = "Copy",
                        CopiedLabel = "Copied",
                        Size = ControlSize.Small,
                        Class = "shrink-0",
                        OnCopy = _ => o._announcement.Value = "Copied email " + person.Email,
                    },
                    starBtn,
                ],
            };

            var bodyNodes = new NodeList { head, statusRow, actionsRow };

            // Inline Slack Direct Message composer
            if (o._composeOpen && !isSelf)
            {
                var sendBtn = new UIButton
                {
                    Class = string.IsNullOrWhiteSpace(o._composeDraft)
                        ? "inline-flex h-7 items-center gap-1.5 rounded-[7px] bg-accent/45 px-2.5 text-xs font-medium text-accent-foreground cursor-default"
                        : "inline-flex h-7 items-center gap-1.5 rounded-[7px] bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
                    Disabled = string.IsNullOrWhiteSpace(o._composeDraft),
                    OnClick = _ => o.SendDirectMessage(person.Id, o._composeDraft),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Send, "size-3"),
                        new UIText("Send"),
                    ],
                };
                sendBtn.Attributes["type"] = "button";
                sendBtn.Attributes["data-slot"] = "arc-team-compose-send";

                var composeBox = new Div
                {
                    Class = "flex flex-col gap-2 rounded-[11px] border border-border bg-background p-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center gap-1.5 text-xs text-secondary",
                            Children =
                            [
                                BlockParts.Glyph(s_iconSlack, "size-3.5 shrink-0"),
                                new UIText("Direct message to " + first),
                            ],
                        },
                        new ArcTextarea
                        {
                            Value = o._composeDraft,
                            Placeholder = "Write to " + first,
                            Rows = 3,
                            Class = "text-xs",
                            ValueChanged = v =>
                            {
                                o._composeDraft = v;
                                o.BumpProfile();
                            },
                        },
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-[11px] text-muted", Children = [new UIText("Direct in Slack")] },
                                sendBtn,
                            ],
                        },
                    ],
                };
                composeBox.Attributes["data-slot"] = "arc-team-compose";
                bodyNodes.Add(composeBox);
            }

            if (!string.IsNullOrEmpty(o._composeSentMessage))
            {
                var sentLine = new Div
                {
                    Class = "flex items-start gap-1.5 text-xs text-success",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 mt-0.5"),
                        new Span { Children = [new UIText(o._composeSentMessage)] },
                    ],
                };
                sentLine.Attributes["data-slot"] = "arc-team-compose-sent";
                bodyNodes.Add(sentLine);
            }

            // Bio
            bodyNodes.Add(new Div
            {
                Class = person.About is not null ? "text-[12.5px] text-secondary leading-snug" : "text-[12.5px] text-muted leading-snug",
                Children = [new UIText(person.About ?? (first + " has not written a bio yet."))],
            });

            // Working Hours Overlap Card
            bodyNodes.Add(BuildWorkingHoursCard(person, viewer, isSelf));

            // Facts definition list
            bodyNodes.Add(BuildFactsSection(o, person, manager, isDark));

            // Direct Reports (placed right after Facts so managers' reports are immediately visible)
            if (reports.Count > 0)
            {
                var repRows = new NodeList();
                for (int i = 0; i < reports.Count; i++)
                {
                    var r = reports[i];
                    string rid = r.Id;
                    var repBtn = new UIButton
                    {
                        Class = "flex h-[30px] w-full items-center gap-2 rounded-[8px] px-1.5 text-left hover:bg-surface-muted cursor-pointer outline-none",
                        OnClick = _ => o.SelectPerson(rid, openProfile: true),
                        Children =
                        [
                            new Avatar { Name = r.Name, Size = ControlSize.Small, Class = "size-5 text-[9.5px] shrink-0" },
                            new Span { Class = "text-[12.5px] font-medium text-foreground truncate", Children = [new UIText(r.Name)] },
                            new Span { Class = "text-[11.5px] text-muted truncate flex-1", Children = [new UIText(r.Role)] },
                        ],
                    };
                    repBtn.Attributes["type"] = "button";
                    repBtn.Attributes["data-slot"] = "arc-team-direct-report";
                    repBtn.Attributes["data-person"] = rid;
                    repRows.Add(repBtn);
                }

                bodyNodes.Add(new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 text-[12px] font-medium text-foreground",
                            Children =
                            [
                                new UIText("Direct reports"),
                                new Span { Class = "text-muted font-normal tabular-nums", Children = [new UIText(reports.Count.ToString(CultureInfo.InvariantCulture))] },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-0.5 -mx-1.5", Children = repRows },
                    ],
                });
            }

            // Upcoming Time Off
            if (awayItems.Count > 0)
            {
                var rows = new NodeList();
                for (int i = 0; i < awayItems.Count; i++)
                {
                    var item = awayItems[i];
                    rows.Add(new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-[12px] tabular-nums",
                        Children =
                        [
                            new Span { Class = "text-foreground", Children = [new UIText(item.Kind)] },
                            new Span { Class = "text-muted", Children = [new UIText(FormatDateRange(item.From, item.To))] },
                        ],
                    });
                }
                bodyNodes.Add(new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span { Class = "text-[12px] font-medium text-foreground", Children = [new UIText("Time off")] },
                        new Div { Class = "flex flex-col gap-1", Children = rows },
                    ],
                });
            }

            // Ask about (Skills)
            if (person.Skills.Count > 0)
            {
                var skillNodes = new NodeList();
                for (int i = 0; i < person.Skills.Count; i++)
                {
                    skillNodes.Add(new Badge { Variant = BadgeVariant.Default, Children = [new UIText(person.Skills[i])] });
                }
                bodyNodes.Add(new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Span { Class = "text-[12.5px] font-medium text-foreground", Children = [new UIText("Ask about")] },
                        new Div { Class = "flex flex-wrap gap-1.5", Children = skillNodes },
                    ],
                });
            }

            // External Profiles (GitHub / LinkedIn)
            if (person.GitHub is not null || person.LinkedIn is not null)
            {
                var links = new NodeList();
                if (person.GitHub is not null)
                {
                    links.Add(new Div
                    {
                        Class = "flex items-center gap-2 text-[12.5px] text-secondary",
                        Children =
                        [
                            BlockParts.Glyph(s_iconGitHub, "size-4 shrink-0 text-foreground"),
                            new Span { Class = "truncate", Children = [new UIText("github.com/" + person.GitHub)] },
                        ],
                    });
                }
                if (person.LinkedIn is not null)
                {
                    links.Add(new Div
                    {
                        Class = "flex items-center gap-2 text-[12.5px] text-secondary",
                        Children =
                        [
                            BlockParts.Glyph(s_iconLinkedIn, "size-4 shrink-0"),
                            new Span { Class = "truncate", Children = [new UIText("linkedin.com/in/" + person.LinkedIn)] },
                        ],
                    });
                }
                bodyNodes.Add(new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span { Class = "text-[12.5px] font-medium text-foreground", Children = [new UIText("Profiles")] },
                        new Div { Class = "flex flex-col gap-1.5", Children = links },
                    ],
                });
            }

            var drawer = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 z-20 flex w-[344px] max-w-full flex-col overflow-y-auto border-l border-border bg-surface p-3.5 shadow-floating",
                Children =
                [
                    closeBtn,
                    new Div { Class = "flex flex-col gap-2", Children = bodyNodes },
                ],
            };
            drawer.Attributes["data-slot"] = "arc-team-profile-drawer";
            return drawer;
        }

        private static Div BuildWorkingHoursCard(TeamDirectoryPerson person, TeamDirectoryPerson viewer, bool isSelf)
        {
            int shift = viewer.UtcOffset - person.UtcOffset;
            var theirSegs = WrapHourSegments(person.HoursStart + shift, person.HoursEnd + shift);
            var viewerSegs = WrapHourSegments(viewer.HoursStart, viewer.HoursEnd);
            double nowHour = LocalMinutesForOffset(viewer.UtcOffset) / 60.0;
            int overlap = ComputeOverlapHours(person, viewer);

            string overlapNote = isSelf
                ? "Your day"
                : overlap > 0
                    ? string.Format(CultureInfo.InvariantCulture, "{0}h overlap with you", overlap)
                    : "No overlap with you";

            string hoursLine = string.Format(
                CultureInfo.InvariantCulture,
                "{0} to {1} in {2}",
                FormatClockTime(person.HoursStart * 60),
                FormatClockTime(person.HoursEnd * 60),
                person.City ?? person.Office);

            var chartRows = new NodeList
            {
                BuildHoursBarRow(isSelf ? "You" : FirstName(person.Name), theirSegs, nowHour, "bg-accent"),
            };
            if (!isSelf)
            {
                chartRows.Add(BuildHoursBarRow("You", viewerSegs, nowHour, "bg-foreground/30"));
            }

            chartRows.Add(new Div
            {
                Class = "flex items-center gap-2.5",
                Children =
                [
                    new Span { Class = "w-12 shrink-0" },
                    new Div
                    {
                        Class = "flex flex-1 justify-between text-[10.5px] text-muted tabular-nums",
                        Children =
                        [
                            new Span { Children = [new UIText("00")] },
                            new Span { Children = [new UIText("06")] },
                            new Span { Children = [new UIText("12")] },
                            new Span { Children = [new UIText("18")] },
                            new Span { Children = [new UIText("24")] },
                        ],
                    },
                ],
            });

            var card = new Div
            {
                Class = "flex flex-col gap-1 rounded-[10px] border border-border bg-surface-raised p-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-baseline justify-between gap-2 min-w-0",
                        Children =
                        [
                            new Span { Class = "text-[12px] font-medium text-foreground shrink-0", Children = [new UIText("Working hours")] },
                            new Span { Class = "text-[11px] text-secondary tabular-nums truncate", Children = [new UIText(overlapNote)] },
                        ],
                    },
                    new Div
                    {
                        Class = "text-[11.5px] text-foreground tabular-nums truncate",
                        Children =
                        [
                            new UIText(hoursLine),
                            new Span
                            {
                                Class = "text-muted",
                                Children = [new UIText(", " + FormatClockTime(LocalMinutesForOffset(person.UtcOffset)) + " now")],
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1 pt-0.5", Children = chartRows },
                ],
            };
            card.Attributes["data-slot"] = "arc-team-hours";
            return card;
        }

        private static Div BuildHoursBarRow(string label, List<(double Start, double End)> segs, double nowHour, string segClass)
        {
            var trackChildren = new NodeList();
            for (int i = 0; i < segs.Count; i++)
            {
                string leftPct = (segs[i].Start / 24.0 * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
                string widthPct = ((segs[i].End - segs[i].Start) / 24.0 * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
                trackChildren.Add(new Span
                {
                    Class = BlockParts.Cn("absolute top-0 bottom-0 rounded-pill", segClass),
                    Style = string.Concat("left: ", leftPct, "; width: ", widthPct, ";"),
                });
            }
            string nowPct = (nowHour / 24.0 * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
            trackChildren.Add(new Span
            {
                Class = "absolute -top-0.5 -bottom-0.5 w-0.5 rounded-[1px] bg-foreground",
                Style = string.Concat("left: ", nowPct, ";"),
            });

            return new Div
            {
                Class = "flex items-center gap-2.5",
                Children =
                [
                    new Span { Class = "w-12 shrink-0 text-[11.5px] text-muted truncate", Children = [new UIText(label)] },
                    new Div { Class = "relative h-2.5 flex-1 rounded-pill bg-foreground/10", Children = trackChildren },
                ],
            };
        }

        private static Div BuildFactsSection(TeamDirectory o, TeamDirectoryPerson person, TeamDirectoryPerson? manager, bool isDark)
        {
            Node managerNode;
            if (manager is null)
            {
                managerNode = new Span { Class = "text-[12.5px] text-muted", Children = [new UIText("No one, top of the chart")] };
            }
            else
            {
                string mgrId = manager.Id;
                var mgrJump = new UIButton
                {
                    Class = "inline-flex items-center gap-1.5 rounded-[7px] px-1.5 py-1 -ml-1.5 text-[13px] text-foreground hover:bg-surface-muted cursor-pointer truncate",
                    OnClick = _ => o.SelectPerson(mgrId, openProfile: true),
                    Children =
                    [
                        new Avatar { Name = manager.Name, Size = ControlSize.Small, Class = "size-5 text-[9px] shrink-0" },
                        new Span { Class = "truncate", Children = [new UIText(manager.Name)] },
                    ],
                };
                mgrJump.Attributes["type"] = "button";
                mgrJump.Attributes["data-slot"] = "arc-team-manager-link";

                var changeBtn = new UIButton
                {
                    Class = "inline-flex h-6 shrink-0 items-center rounded-[6px] px-1.5 text-[11px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        o._managerPickerOpen = !o._managerPickerOpen;
                        o.BumpProfile();
                    },
                    Children = [new UIText(o._managerPickerOpen ? "Done" : "Change")],
                };
                changeBtn.Attributes["type"] = "button";
                changeBtn.Attributes["data-slot"] = "arc-team-manager-change";

                var mgrWrapChildren = new NodeList
                {
                    new Div { Class = "flex w-full items-center justify-between gap-1 min-w-0", Children = [mgrJump, changeBtn] },
                };

                if (o._managerPickerOpen)
                {
                    var blocked = new HashSet<string>(StringComparer.Ordinal) { person.Id };
                    o.CollectDescendants(person.Id, blocked);
                    var optNodes = new NodeList();
                    for (int i = 0; i < o._people.Count; i++)
                    {
                        var cand = o._people[i];
                        if (blocked.Contains(cand.Id)) continue;
                        string cid = cand.Id;
                        bool current = string.Equals(cid, person.ManagerId, StringComparison.Ordinal);
                        var optBtn = new UIButton
                        {
                            Class = current
                                ? "flex h-7 w-full items-center justify-between gap-1.5 rounded-[6px] bg-surface-muted px-2 text-xs font-medium text-foreground cursor-pointer"
                                : "flex h-7 w-full items-center justify-between gap-1.5 rounded-[6px] px-2 text-xs text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer",
                            OnClick = _ => o.ChangeManager(person.Id, cid),
                            Children =
                            [
                                new Span { Class = "truncate", Children = [new UIText(cand.Name)] },
                                new Span { Class = "text-[10.5px] text-muted truncate", Children = [new UIText(cand.Team)] },
                            ],
                        };
                        optBtn.Attributes["type"] = "button";
                        optBtn.Attributes["data-manager-option"] = cid;
                        optNodes.Add(optBtn);
                    }
                    mgrWrapChildren.Add(new Div
                    {
                        Class = "mt-1 flex max-h-[156px] w-full flex-col gap-0.5 overflow-y-auto rounded-[8px] border border-border bg-background p-1",
                        Children = optNodes,
                    });
                }

                managerNode = new Div { Class = "flex flex-col w-full min-w-0", Children = mgrWrapChildren };
            }

            return new Div
            {
                Class = "flex flex-col border-t border-border-subtle text-[13px]",
                Children =
                [
                    FactRow("Team", new Div
                    {
                        Class = "inline-flex items-center gap-1.5 min-w-0",
                        Children =
                        [
                            new Span
                            {
                                Class = "inline-flex shrink-0",
                                Style = "color: " + Oklch.ToCssHex(ResolveToneColor(TeamTone(person.Team), isDark)),
                                Children = [BlockParts.Glyph(TeamIcon(person.Team), "size-3.5")],
                            },
                            new Span { Class = "truncate", Children = [new UIText(person.Team)] },
                        ],
                    }),
                    FactRow("Reports to", managerNode),
                    FactRow("Office", new Span { Class = "truncate", Children = [new UIText(person.City is not null ? person.City + ", remote" : person.Office)] }),
                    FactRow("Email", new Span { Class = "truncate", Children = [new UIText(person.Email)] }),
                    FactRow("Phone", new Span
                    {
                        Class = person.Phone is not null ? "tabular-nums" : "text-muted",
                        Children = [new UIText(person.Phone ?? "Not added")],
                    }),
                    FactRow("Started", new Div
                    {
                        Class = "flex items-baseline gap-1.5 min-w-0 tabular-nums",
                        Children =
                        [
                            new Span { Class = "truncate", Children = [new UIText(FormatFullDate(person.Started))] },
                            new Span { Class = "text-[11.5px] text-muted shrink-0", Children = [new UIText(FormatTenure(person.Started))] },
                        ],
                    }),
                ],
            };
        }

        private static Div FactRow(string label, Node value) => new()
        {
            Class = "flex min-h-[26px] items-center gap-2.5 border-b border-border-subtle py-1",
            Children =
            [
                new Span { Class = "w-[76px] shrink-0 text-[12px] text-muted", Children = [new UIText(label)] },
                new Div { Class = "flex flex-1 min-w-0 items-center text-[12.5px]", Children = [value] },
            ],
        };
    }

    /// <summary>Isolated Invite someone popover leaf placed after main content &amp; profile drawer.</summary>
    private sealed partial class InvitePopoverLeaf : Component
    {
        public TeamDirectory Owner { get; set; } = null!;
        public State<int> InviteVersion { get; set; } = null!;

        private readonly State<string> _email = new("");
        private readonly State<string> _team = new("Engineering");
        private readonly State<string?> _error = new((string?)null);
        private bool _wasOpen;

        protected override Node Build()
        {
            _ = InviteVersion.Value;
            var o = Owner;
            if (!o._inviteOpen)
            {
                _wasOpen = false;
                return new Div { Class = "hidden" };
            }

            if (!_wasOpen)
            {
                _wasOpen = true;
                _email.Value = "";
                _error.Value = null;
                _team.Value = o._teamFilter != "all" ? o._teamFilter : o.GetSelectedPerson().Team;
            }

            string emailVal = _email.Value;
            string teamVal = _team.Value;
            string? errVal = _error.Value;
            string wsName = string.IsNullOrWhiteSpace(o.WorkspaceName) ? DefaultWorkspaceName : o.WorkspaceName;

            Action submit = () =>
            {
                if (!o.SendInvite(_email.Peek(), _team.Peek(), out string? err))
                {
                    _error.Value = err;
                }
            };

            var emailInput = new UIInput
            {
                Value = emailVal,
                Placeholder = "name@saltmarsh.co",
                Class = "h-9 w-full rounded-[8px] border border-border-strong bg-background px-2.5 text-[13px] text-foreground placeholder:text-muted outline-none",
                OnInput = e =>
                {
                    _email.Value = e.Value;
                    if (_error.Peek() is not null) _error.Value = null;
                },
                OnKeyDown = e =>
                {
                    if (e.Key == "Enter") { e.PreventDefault(); submit(); }
                    else if (e.Key == "Escape") { e.PreventDefault(); o.CloseInvite(); }
                },
            };
            emailInput.Attributes["data-slot"] = "arc-team-invite-email";
            emailInput.Attributes["aria-label"] = "Work email";

            var teamPills = new NodeList();
            for (int i = 0; i < AllTeams.Count; i++)
            {
                string tid = AllTeams[i].Id;
                bool active = string.Equals(tid, teamVal, StringComparison.Ordinal);
                var pill = new UIButton
                {
                    Class = active
                        ? "inline-flex h-7 items-center rounded-[7px] border border-foreground bg-foreground px-2.5 text-xs font-medium text-background cursor-pointer"
                        : "inline-flex h-7 items-center rounded-[7px] border border-border bg-background px-2.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => _team.Value = tid,
                    Children = [new UIText(tid)],
                };
                pill.Attributes["type"] = "button";
                pill.Attributes["data-invite-team"] = tid;
                teamPills.Add(pill);
            }

            var cancelBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center rounded-[8px] px-3 text-[13px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.CloseInvite(),
                Children = [new UIText("Cancel")],
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-team-invite-cancel";

            var sendBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center rounded-[8px] bg-accent px-3 text-[13px] font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
                OnClick = _ => submit(),
                Children = [new UIText("Send invite")],
            };
            sendBtn.Attributes["type"] = "button";
            sendBtn.Attributes["data-slot"] = "arc-team-invite-submit";

            var formChildren = new NodeList
            {
                new Span { Class = "text-[13.5px] font-semibold text-foreground", Children = [new UIText("Invite someone to " + wsName)] },
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("Work email")] },
                        emailInput,
                    ],
                },
            };

            if (!string.IsNullOrEmpty(errVal))
            {
                var errNode = new Span { Class = "text-xs text-danger", Children = [new UIText(errVal)] };
                errNode.Attributes["data-slot"] = "arc-team-invite-error";
                formChildren.Add(errNode);
            }

            formChildren.Add(new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("Team")] },
                    new Div { Class = "flex flex-wrap gap-1.5", Children = teamPills },
                ],
            });

            formChildren.Add(new Div
            {
                Class = "flex items-center justify-end gap-1.5 pt-1",
                Children = [cancelBtn, sendBtn],
            });

            var pop = new Div
            {
                Class = "absolute top-14 right-4 z-30 flex w-[304px] max-w-[calc(100%-32px)] flex-col gap-3 rounded-[14px] border border-border bg-surface p-3.5 shadow-floating",
                Children = formChildren,
            };
            pop.Attributes["data-slot"] = "arc-team-invite-popover";
            return pop;
        }
    }

    // ----------------------------------------------------------------- Internal Value Types

    private readonly record struct PersonHit(Rect Bounds, string PersonId);
    private readonly record struct SortHeaderHit(Rect Bounds, string Key);
    private readonly record struct TimeOffActionHit(Rect Bounds, string RequestId, string Action);
    private readonly record struct TimeOffRowHit(Rect Bounds, string RequestId, string PersonId);
    private readonly record struct InviteRevokeHit(Rect Bounds, string InviteId);
    private readonly record struct AvatarColors(Color Bg, Color Fg, string Initials);
    private readonly record struct TextCacheKey(string Text, int SizeTenths, int WeightHash, bool Tabular, int WidthBucket, int MaxLines, bool Ellipsis);

    // ----------------------------------------------------------------- Official Saltmarsh Dataset (16 People + 7 Time Off)

    private static TeamDirectoryPerson[] CreateDefaultPeople() =>
    [
        new("diane-foster", "Diane Foster", "Chief operating officer", "Operations", "Zürich", null, 1, 8, 17, null,
            "diane@saltmarsh.co", "+41 44 508 21 90", "she/her", "2021-02-01",
            "Runs the studio day to day: hiring, finance and how the teams work together. Book time with Diane for budget questions or anything that crosses teams.",
            ["Operations", "Hiring", "Finance"], null, "dianefoster"),
        new("nathan-cole", "Nathan Cole", "Engineering manager", "Engineering", "Zürich", null, 1, 9, 18, "diane-foster",
            "nathan@saltmarsh.co", "+41 44 508 21 14", "he/him", "2021-06-14",
            "Leads the engineering team and owns the delivery plan. Talk to Nathan about scope, release dates and who can pick up new work.",
            ["Planning", "Go", "Postgres", "Hiring"], "ncole", "nathancole", "meeting", "15:00"),
        new("olivia-bennett", "Olivia Bennett", "Platform engineer", "Engineering", "London", null, 0, 9, 18, "nathan-cole",
            "olivia@saltmarsh.co", "+44 20 3808 4471", "she/her", "2022-03-07",
            "Keeps the platform fast and dependable: infrastructure, deploys and on call. Olivia is the person to ask about Kubernetes and the build pipeline.",
            ["Kubernetes", "Terraform", "Observability"], "obennett", null, "out", "Nov 16"),
        new("daniel-kim", "Daniel Kim", "Backend engineer", "Engineering", "Zürich", null, 1, 9, 18, "nathan-cole",
            "daniel@saltmarsh.co", "+41 44 508 21 37", "he/him", "2022-09-19",
            "Builds the APIs and data models behind the product. Reach out to Daniel for integrations, billing logic and performance work.",
            ["Go", "Postgres", "Stripe API"], "dkim", "danielkim"),
        new("marcus-johnson", "Marcus Johnson", "Frontend engineer", "Engineering", "London", null, 0, 9, 18, "nathan-cole",
            "marcus@saltmarsh.co", "+44 20 3808 4402", "he/him", "2023-01-09",
            "Turns designs into components that feel as good in code as they do on screen. Marcus maintains the design system package.",
            ["React", "TypeScript", "Accessibility"], "mjohnson", "marcusjohnson"),
        new("mateo-alvarez", "Mateo Alvarez", "Mobile engineer", "Engineering", "Remote", "Lisbon", 0, 10, 19, "nathan-cole",
            "mateo@saltmarsh.co", "+351 21 340 5512", "he/him", "2024-04-02",
            "Ships the iOS and Android apps. Mateo works late mornings to evenings, so London and Zürich overlap is best after lunch.",
            ["Swift", "Kotlin", "React Native"], "malvarez", null),
        new("jasmine-brooks", "Jasmine Brooks", "Design lead", "Design", "London", null, 0, 9, 17, "diane-foster",
            "jasmine@saltmarsh.co", "+44 20 3808 4419", "she/her", "2021-09-06",
            "Sets the direction for product and brand design. Jasmine runs the Tuesday critique and reviews every flow before it ships.",
            ["Product design", "Research", "Critique"], null, "jasminebrooks"),
        new("emma-collins", "Emma Collins", "Product designer", "Design", "Zürich", null, 1, 9, 18, "jasmine-brooks",
            "emma@saltmarsh.co", "+41 44 508 21 52", "she/her", "2023-05-15",
            "Designs onboarding and the editor. Ask Emma about prototypes, interaction details or a second pair of eyes on a flow.",
            ["Figma", "Prototyping", "Motion"], null, "emmacollins"),
        new("tyler-hayes", "Tyler Hayes", "Head of sales", "Go-to-market", "New York", null, -5, 8, 17, "diane-foster",
            "tyler@saltmarsh.co", "+1 212 555 0147", "he/him", "2022-01-10",
            "Leads sales, marketing and customer success. Tyler owns the revenue plan and the enterprise pipeline.",
            ["Enterprise sales", "Forecasting"], null, "tylerhayes"),
        new("ryan-sullivan", "Ryan Sullivan", "Account executive", "Go-to-market", "New York", null, -5, 9, 18, "tyler-hayes",
            "ryan@saltmarsh.co", "+1 212 555 0163", "he/him", "2023-08-21",
            "Works with mid market teams from first call to signed contract. Loop in Ryan before any pricing conversation.",
            ["Sales", "Negotiation", "HubSpot"], null, "ryansullivan"),
        new("ava-mitchell", "Ava Mitchell", "Marketing manager", "Go-to-market", "London", null, 0, 9, 18, "tyler-hayes",
            "ava@saltmarsh.co", "+44 20 3808 4436", "she/her", "2023-03-13",
            "Runs launches, the newsletter and the website. Send Ava anything that needs to go out to customers.",
            ["Launches", "Content", "Webflow"], null, "avamitchell", "meeting", "14:00"),
        new("hannah-walsh", "Hannah Walsh", "Customer success", "Go-to-market", "Remote", "Dublin", 0, 8, 17, "tyler-hayes",
            "hannah@saltmarsh.co", null, "she/her", "2024-02-05",
            "Onboards new enterprise accounts and knows which ones are blocked and why.",
            ["Onboarding", "Zendesk"]),
        new("sofia-ramirez", "Sofia Ramirez", "Operations lead", "Operations", "New York", null, -5, 9, 18, "diane-foster",
            "sofia@saltmarsh.co", "+1 212 555 0118", "she/her", "2022-05-02",
            "Keeps the business running across offices: vendors, payroll, travel and the tools everyone uses.",
            ["People ops", "Payroll", "Vendors"], null, "sofiaramirez"),
        new("andre-williams", "Andre Williams", "Finance partner", "Operations", "Zürich", null, 1, 8, 17, "sofia-ramirez",
            "andre@saltmarsh.co", "+41 44 508 21 71", "he/him", "2023-10-02",
            "Owns budgets, forecasts and the monthly close. Andre approves purchases over CHF 2,000.",
            ["FP&A", "Budgeting"]),
        new("chloe-nguyen", "Chloe Nguyen", "Data analyst", "Operations", "Zürich", null, 1, 9, 18, "sofia-ramirez",
            "chloe@saltmarsh.co", "+41 44 508 21 88", "she/her", "2024-06-17",
            "Builds the dashboards the studio runs on. Ask Chloe for numbers before you ask anyone else.",
            ["SQL", "dbt", "Metabase"], "cnguyen"),
        new("jordan-reyes", "Jordan Reyes", "Support specialist", "Operations", "Remote", "Lisbon", 0, 9, 18, "sofia-ramirez",
            "jordan@saltmarsh.co", null, "they/them", "2026-11-17", null, [], null, null, "joining", "Nov 17"),
    ];

    private static TeamDirectoryTimeOff[] CreateDefaultTimeOff() =>
    [
        new("t1", "daniel-kim", "Vacation", "2026-11-30", "2026-12-04", 5, "pending", "Skiing in Laax. The billing migration ships the week before."),
        new("t2", "ryan-sullivan", "Personal day", "2026-11-13", "2026-11-13", 1, "pending"),
        new("t3", "olivia-bennett", "Vacation", "2026-11-10", "2026-11-16", 5, "approved"),
        new("t4", "emma-collins", "Vacation", "2026-11-23", "2026-11-27", 5, "approved"),
        new("t5", "chloe-nguyen", "Sick leave", "2026-11-05", "2026-11-06", 2, "approved"),
        new("t6", "marcus-johnson", "Vacation", "2026-12-21", "2027-01-01", 8, "approved"),
        new("t7", "ava-mitchell", "Parental leave", "2027-02-01", "2027-04-30", 64, "approved"),
    ];
}
