using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Blocks;

/// <summary>Legacy inbox message descriptor kept for backwards compatibility.</summary>
public sealed record InboxTriageMessage(
    string Id,
    string Sender,
    string Role,
    string Subject,
    string Body,
    string TimeAgo,
    string Label,
    string? Assignee = null,
    bool IsUrgent = false);

/// <summary>Legacy undo descriptor kept for backwards compatibility.</summary>
public sealed record InboxTriageUndo(InboxTriageMessage Message, int OriginalIndex, string ActionLabel);

/// <summary>Support agent participating in <see cref="InboxTriage"/>.</summary>
public sealed record InboxAgent(
    string Id,
    string Name,
    string Role,
    string? Away = null);

/// <summary>Conversation tag taxonomy entry for <see cref="InboxTriage"/>.</summary>
public sealed record InboxTag(
    string Id,
    string Label,
    string Tone);

/// <summary>Static historical ticket entry shown on a customer profile in <see cref="InboxTriage"/>.</summary>
public sealed record InboxCustomerHistory(
    string Subject,
    string Date);

/// <summary>Customer account record displayed in the <see cref="InboxTriage"/> context sidebar.</summary>
public sealed record InboxCustomer(
    string Id,
    string Name,
    string Email,
    string Company,
    string Plan,
    int Seats,
    int Mrr,
    string Since,
    string Location,
    string LocalTime,
    string LastInvoice,
    string NextInvoice,
    int? DuplicateCharge = null,
    IReadOnlyList<InboxCustomerHistory>? History = null);

/// <summary>External engineering issue linked to a conversation in <see cref="InboxTriage"/>.</summary>
public sealed record InboxLinkedIssue(
    string Repo,
    int Number,
    string Title,
    string State);

/// <summary>Individual customer message, agent reply, internal note, or system event in an <see cref="InboxConversation"/>.</summary>
public sealed record InboxThreadMessage(
    string Id,
    string Kind,
    string Body,
    string Time,
    string? AuthorId = null);

/// <summary>Support conversation thread managed in <see cref="InboxTriage"/>.</summary>
public sealed record InboxConversation(
    string Id,
    string CustomerId,
    string Subject,
    string Channel,
    string Status,
    string Priority,
    IReadOnlyList<string> Tags,
    string? AssigneeId,
    bool Unread,
    int Age,
    string Time,
    IReadOnlyList<InboxThreadMessage> Messages,
    int? SlaMinutes = null,
    string? SnoozedUntil = null,
    string? ResolvedAt = null,
    InboxLinkedIssue? Issue = null,
    bool Refunded = false);

/// <summary>Saved reply macro template in <see cref="InboxTriage"/>.</summary>
public sealed record InboxSavedReply(
    string Id,
    string Label,
    Func<string, string> BuildBody);

/// <summary>Snooze schedule preset in <see cref="InboxTriage"/>.</summary>
public sealed record InboxSnoozeOption(
    string Id,
    string Label,
    string Detail);

/// <summary>
/// Full-page support inbox triage screen (1:1 port of official <c>uiarc.dev/components/screens/inbox-triage</c>):
/// <para>
/// Features a responsive workspace &amp; queue sidebar with live team load bars and availability switch,
/// a single retained 60fps <see cref="DrawingSurface"/> rendering the scrollable triage thread list with
/// cached <see cref="TextLayout"/>s, priority/channel/SLA badges, bulk selection checkboxes, hover/active states,
/// and keyboard navigation (<c>J</c>/<c>K</c>/Arrows/<c>E</c>/<c>H</c>/<c>A</c>/<c>X</c>/<c>R</c>/<c>N</c>/<c>?</c>),
/// undoable triage toast, full thread timeline with inline reply &amp; internal note composer and saved replies,
/// and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.
/// </para>
/// </summary>
public sealed partial class InboxTriage : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_stroke1 = new(1f);
    private static readonly Stroke s_stroke125 = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke15 = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke175 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dashedNobody = new(1.35f, StrokeCap.Round, StrokeJoin.Round, 4f, [2.4f, 2.2f], 0f);
    private static readonly Stroke s_focusStroke = new(2f);

    // Pre-built origin-centered vector paths (zero per-paint PathBuilder allocations)
    private static readonly VectorPath s_checkPath = new PathBuilder()
        .MoveTo(-4.2f, 0.3f)
        .LineTo(-1.2f, 3.3f)
        .LineTo(4.4f, -3.2f)
        .ToPath();
    private static readonly VectorPath s_nobodyCirclePath = new PathBuilder().AddCircle(Point.Zero, 6.5f).ToPath();
    private static readonly VectorPath s_emailFlapPath = new PathBuilder()
        .MoveTo(-5f, -3.2f)
        .LineTo(0f, 0.6f)
        .LineTo(5f, -3.2f)
        .ToPath();
    private static readonly VectorPath s_chatBubblePath = new PathBuilder().AddCircle(new Point(0f, -0.3f), 5f).ToPath();
    private static readonly VectorPath s_githubCirclePath = new PathBuilder().AddCircle(Point.Zero, 5.2f).ToPath();
    private static readonly VectorPath s_clockCirclePath = new PathBuilder().AddCircle(Point.Zero, 4.6f).ToPath();
    private static readonly VectorPath s_checkCircleTickPath = new PathBuilder()
        .MoveTo(-2.2f, 0.1f)
        .LineTo(-0.5f, 1.8f)
        .LineTo(2.5f, -1.7f)
        .ToPath();
    private static readonly VectorPath s_emptyCirclePath = new PathBuilder().AddCircle(Point.Zero, 11f).ToPath();
    private static readonly VectorPath s_emptyCheckPath = new PathBuilder()
        .MoveTo(-4.5f, 0f)
        .LineTo(-1.2f, 3.2f)
        .LineTo(5f, -3.2f)
        .ToPath();

    // Custom vector SVGs matching official Lucide / brand icons not in ArcIcons.g.cs
    private static readonly SvgDocument s_iconStickyNote = ParseStrokeSvg(
        "M21 9a2.4 2.4 0 0 0-.706-1.706l-3.588-3.588A2.4 2.4 0 0 0 15 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2z M15 3v5a1 1 0 0 0 1 1h5");
    private static readonly SvgDocument s_iconGraduationCap = ParseStrokeSvg(
        "M21.42 10.922a1 1 0 0 0-.019-1.838L12.83 5.18a2 2 0 0 0-1.66 0L2.6 9.08a1 1 0 0 0 0 1.832l8.57 3.908a2 2 0 0 0 1.66 0z M22 10v6 M6 12.5V16a6 3 0 0 0 12 0v-3.5");
    private static readonly SvgDocument s_iconCircleDashed = ParseStrokeSvg(
        "M10.1 2.182a10 10 0 0 1 3.8 0 M13.9 21.818a10 10 0 0 1-3.8 0 M17.609 3.721a10 10 0 0 1 2.69 2.7 M2.182 13.9a10 10 0 0 1 0-3.8 M20.279 17.609a10 10 0 0 1-2.7 2.69 M21.818 10.1a10 10 0 0 1 0 3.8 M3.721 6.391a10 10 0 0 1 2.7-2.69 M6.391 20.279a10 10 0 0 1-2.69-2.7");
    private static readonly SvgDocument s_iconUserCheck = ParseStrokeSvg(
        "M2 21a8 8 0 0 1 13.292-6 M5 8a5 5 0 1 0 10 0a5 5 0 1 0-10 0 M16 19l2 2 4-4");
    private static readonly SvgDocument s_iconGithub = ParseFillSvg(
        "M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12",
        "-1.5 -1.5 27 27");
    private static readonly SvgDocument s_iconXBrand = ParseFillSvg(
        "M18.901 1.153h3.68l-8.04 9.19L24 22.846h-7.406l-5.8-7.584-6.638 7.584H.474l8.6-9.83L0 1.154h7.594l5.243 6.932ZM17.61 20.644h2.039L6.486 3.24H4.298Z",
        "-2.5 -2.5 29 29");
    private static readonly SvgDocument s_iconStripe = ParseFillSvg(
        "M13.976 9.15c-2.172-.806-3.356-1.426-3.356-2.409 0-.831.683-1.305 1.901-1.305 2.227 0 4.515.858 6.09 1.631l.89-5.494C18.252.975 15.697 0 12.165 0 9.667 0 7.589.654 6.104 1.872 4.56 3.147 3.757 4.992 3.757 7.218c0 4.039 2.467 5.76 6.476 7.219 2.585.92 3.445 1.574 3.445 2.583 0 .98-.84 1.545-2.354 1.545-1.875 0-4.965-.921-6.99-2.109l-.9 5.555C5.175 22.99 8.385 24 11.714 24c2.641 0 4.843-.624 6.328-1.813 1.664-1.305 2.525-3.236 2.525-5.732 0-4.128-2.524-5.851-6.594-7.305h.003z",
        "0 0 24 24");

    private static readonly (string Id, string Label)[] s_sortOptions =
    [
        ("newest", "Newest"),
        ("oldest", "Waiting longest"),
        ("sla", "Reply due first"),
    ];

    private static readonly (string Id, string Label)[] s_priorityOptions =
    [
        ("urgent", "Urgent"),
        ("high", "High"),
        ("normal", "Normal"),
        ("low", "Low"),
    ];

    private const float RowPadX = 8f;
    private const float RowPadTop = 4f;
    private const float RowPadBottom = 64f;
    private const float RowHeight = 104f;
    private const float RowGap = 2f;

    /// <summary>Default 4-member support team matching official uiarc.dev InboxTriage.</summary>
    public static IReadOnlyList<InboxAgent> DefaultAgents { get; } =
    [
        new("hannah", "Hannah Walsh", "Support lead"),
        new("jordan", "Jordan Reyes", "Support specialist"),
        new("mateo", "Mateo Alvarez", "Support engineer"),
        new("sofia", "Sofia Ramirez", "Billing operations", Away: "Back at 2 PM"),
    ];

    /// <summary>Default 5 support tags matching official uiarc.dev InboxTriage.</summary>
    public static IReadOnlyList<InboxTag> DefaultTags { get; } =
    [
        new("bug", "Bug", "rose"),
        new("billing", "Billing", "amber"),
        new("feature", "Feature request", "violet"),
        new("onboarding", "Onboarding", "teal"),
        new("account", "Account", "sky"),
    ];

    /// <summary>Default 12 customers matching official uiarc.dev InboxTriage.</summary>
    public static IReadOnlyList<InboxCustomer> DefaultCustomers { get; } =
    [
        new("emma", "Emma Collins", "emma@brightwave.studio", "Brightwave Studio", "Team, annual", 34, 1240, "Mar 2024", "Lisbon", "4:42 PM", "$14,880.00 paid Mar 1", "Mar 1, 2027",
            History: [new("Bulk move notes between projects", "Sep 18"), new("Invoice with VAT number", "Mar 4")]),
        new("marcus", "Marcus Johnson", "marcus.j@kestrelhealth.com", "Kestrel Health", "Business, monthly", 40, 480, "Jan 2025", "Chicago", "10:42 AM", "$480.00 paid Nov 1 (twice)", "Dec 1",
            DuplicateCharge: 480, History: [new("HIPAA agreement for the Business plan", "Jan 9")]),
        new("olivia", "Olivia Bennett", "olivia@arclight.io", "Arclight", "Enterprise", 220, 6600, "Jun 2023", "Toronto", "11:42 AM", "$19,800.00 paid Oct 1", "Jan 1, 2027",
            History: [new("Okta app catalog listing", "Aug 2"), new("Audit log export to S3", "May 27")]),
        new("ryan", "Ryan Sullivan", "ryan@northpeak.co", "Northpeak", "Team, monthly", 18, 270, "Aug 2025", "Denver", "9:42 AM", "$270.00 paid Nov 3", "Dec 3"),
        new("chloe", "Chloe Nguyen", "chloe@tessellate.design", "Tessellate", "Solo, annual", 1, 12, "Feb 2026", "Melbourne", "3:42 AM", "$144.00 paid Feb 14", "Feb 14, 2027"),
        new("ava", "Ava Mitchell", "ava@marlowco.com", "Marlow & Co", "Team, annual", 26, 390, "Nov 2024", "London", "4:42 PM", "$4,680.00 paid Nov 2", "Nov 2, 2027"),
        new("daniel", "Daniel Kim", "daniel@quantalabs.dev", "Quanta Labs", "Business, annual", 64, 1520, "Apr 2024", "Seoul", "1:42 AM", "$18,240.00 paid Apr 1", "Apr 1, 2027"),
        new("tyler", "Tyler Hayes", "tyler@halcyon.org", "Halcyon Research", "Business trial", 12, 0, "Nov 2026", "Boston", "11:42 AM", "Trial ends Nov 26", "Nov 26"),
        new("andre", "Andre Williams", "andre.w@ledgerline.com", "Ledgerline", "Team, monthly", 22, 330, "Jul 2025", "Atlanta", "11:42 AM", "$330.00 paid Nov 7", "Dec 7"),
        new("nathan", "Nathan Cole", "nathan@brightpath.edu", "Brightpath University", "Education", 140, 700, "Sep 2025", "Edinburgh", "4:42 PM", "$8,400.00 paid Sep 1", "Sep 1, 2027"),
        new("diane", "Diane Foster", "diane@orbitalfreight.com", "Orbital Freight", "Business, annual", 40, 950, "Oct 2026", "Rotterdam", "5:42 PM", "$11,400.00 paid Oct 28", "Oct 28, 2027"),
        new("jasmine", "Jasmine Brooks", "jasmine@pinecrest.fm", "Pinecrest Audio", "Team, monthly", 8, 120, "May 2025", "Austin", "10:42 AM", "$120.00 paid Nov 5", "Dec 5"),
    ];

    /// <summary>Default 4 saved reply templates matching official uiarc.dev InboxTriage.</summary>
    public static IReadOnlyList<InboxSavedReply> DefaultSavedReplies { get; } =
    [
        new("looking", "Looking into it", first => $"Hi {first}, thanks for the detail. I'm looking into this now and will update you within the hour."),
        new("escalated", "Escalated to engineering", first => $"Hi {first}, I've reproduced this and passed it to our engineering team with your example. I'll update you as soon as a fix is scheduled."),
        new("refund", "Refund issued", first => $"Hi {first}, I've refunded the duplicate charge. It should appear on your statement within 5 to 10 business days."),
        new("seats", "Seats updated", first => $"Hi {first}, the new seats are live. You'll see the prorated amount on your next invoice."),
    ];

    /// <summary>Default 4 snooze schedule presets matching official uiarc.dev InboxTriage.</summary>
    public static IReadOnlyList<InboxSnoozeOption> DefaultSnoozeOptions { get; } =
    [
        new("later", "Later today", "5:00 PM"),
        new("tomorrow", "Tomorrow", "Fri 9:00 AM"),
        new("monday", "Next week", "Mon, Nov 16"),
        new("reply", "Until they reply", "Any time"),
    ];

    // ---- Isolated reactive leaf signals (NEVER read in InboxTriage.Build()!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _listHeaderVersion = new(0);
    private readonly State<int> _threadVersion = new(0);
    private readonly State<int> _contextVersion = new(0);
    private readonly State<int> _toastVersion = new(0);
    private readonly State<int> _shortcutsVersion = new(0);
    private readonly State<int> _noticeVersion = new(0);

    private State<string> _headerWorkspace = new("Fieldnote support");
    private State<string> _headerTitle = new("Inbox");
    private State<string> _headerMeta = new("12 open");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _splitRef = new();

    // ---- Cached DrawingSurface delegates ----
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<WheelEvent> _wheelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // ---- Domain state ----
    private List<InboxConversation> _conversations = [];
    private List<InboxConversation> _queueConversations = [];
    private List<InboxConversation> _visibleConversations = [];
    private readonly List<string> _visiblePreviews = [];
    private readonly List<string> _visibleStatusMeta = [];
    private readonly Dictionary<int, string> _slaTextCache = new();
    private readonly Dictionary<string, InboxCustomer> _customerById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, InboxAgent> _agentById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, InboxTag> _tagById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _draftByConv = new(StringComparer.Ordinal);
    private readonly HashSet<string> _selectedIds = new(StringComparer.Ordinal);

    private string _workspaceId = "support";
    private bool _workspaceMenuOpen;
    private bool _signedOut;
    private bool _available = true;
    private string _activeQueue = "inbox"; // inbox | mine | unassigned | snoozed | resolved | agent-{id}
    private string _activeFilter = "all"; // all | unread | risk
    private string _sortBy = "newest"; // newest | oldest | sla
    private string _searchQuery = "";
    private string? _activeConversationId;
    private string _composerMode = "reply"; // reply | note
    private bool _copiedEmail;
    private bool _shortcutsOpen;
    private bool _sidebarOpenNarrow;
    private bool _sidebarCollapsedDesktop;
    private bool _contextOpenOverlay;
    private bool _narrowThreadOpen;
    private string? _openMenu; // "sort" | "assign" | "snooze" | "saved" | "addtag" | null
    private ToastState? _toast;
    private int _seqCounter = 100;
    private int _toastSeq;

    // ---- DrawingSurface geometry & hover/scroll/animation state ----
    private readonly List<RowHit> _rowHits = [];
    private Rect _emptyResetBtnRect;
    private bool _hasEmptyResetBtn;
    private string? _hoveredRowId;
    private bool _hoveredResetBtn;
    private bool _surfaceFocused;

    private float _scrollY;
    private float _targetScrollY;
    private float _maxScrollY;
    private float _lastSurfaceW = 320f;
    private float _lastSurfaceH = 560f;

    // Smooth active-row highlight Y spring (zero idle timers!)
    private double _activeBandY;
    private double _activeBandVel;
    private double _activeBandTargetY;
    private bool _hasActiveBand;
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // ---- TextLayout & avatar caches ----
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly record struct RowsCacheKey(
        int WidthTenths,
        int HeightTenths,
        int ScrollYTenths,
        bool IsDark,
        int RowsVersion,
        string? ActiveId,
        string? HoveredId,
        int SelectedCount,
        bool SurfaceFocused,
        bool KeyboardModality);
    private readonly DrawingContext _rowsCacheDc = new(0);
    private int _rowsVersion;
    private RowsCacheKey _rowsCacheKey;
    private DisplayList? _cachedRowsList;
    private readonly Dictionary<string, AvatarPalette> _customerAvatarPalettes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AvatarPalette> _agentAvatarPalettes = new(StringComparer.Ordinal);
    private Color _urgentRoseColor;
    private bool _avatarPaletteDark;
    private bool _avatarPaletteValid;

    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Diagnostics for fidelity & perf tests ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal string? HoveredConversationId => _hoveredRowId;

    public InboxTriage()
    {
        _paintDelegate = PaintListSurface;
        _measureDelegate = MeasureListSurface;
        _pointerDownDelegate = HandlePointerDown;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerLeaveDelegate = HandlePointerLeave;
        _wheelDelegate = HandleWheel;
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Configuration Properties ----

    private string _title = "Fieldnote";

    /// <summary>Workspace display name (defaults to <c>"Fieldnote"</c>).</summary>
    public string Title
    {
        get => _title;
        set => _title = value;
    }

    /// <summary>Alias for <see cref="Title"/> matching official <c>workspace</c> prop.</summary>
    public string Workspace
    {
        get => _title;
        set => _title = value;
    }

    /// <summary>Optional initial conversations; when null, loads the official 16-thread Fieldnote dataset.</summary>
    public IReadOnlyList<InboxConversation>? DefaultConversations { get; set; }

    /// <summary>Customer directory displayed in the right context panel.</summary>
    public IReadOnlyList<InboxCustomer> Customers { get; set; } = DefaultCustomers;

    /// <summary>Support agents available for assignment and team load bars.</summary>
    public IReadOnlyList<InboxAgent> Agents { get; set; } = DefaultAgents;

    /// <summary>Tag taxonomy available on conversations.</summary>
    public IReadOnlyList<InboxTag> Tags { get; set; } = DefaultTags;

    /// <summary>Signed-in agent ID (defaults to <c>"hannah"</c>).</summary>
    public string CurrentAgentId { get; set; } = "hannah";

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked once on mount for programmatic control or test inspection.</summary>
    public Action<InboxTriage>? OnReady { get; set; }

    /// <summary>Invoked whenever the conversation collection mutates.</summary>
    public Action<IReadOnlyList<InboxConversation>>? OnConversationsChange { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer screen container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Read-Only State ----

    public string WorkspaceId => _workspaceId;
    public bool IsSignedOut => _signedOut;
    public bool IsAvailable => _available;
    public string ActiveQueue => _activeQueue;
    public string ActiveFilter => _activeFilter;
    public string SortBy => _sortBy;
    public string SearchQuery => _searchQuery;
    public string? ActiveConversationId => _activeConversationId;
    public string ComposerMode => _composerMode;
    public bool IsShortcutsOpen => _shortcutsOpen;
    public bool HasToast => _toast is not null;
    public string? ToastText => _toast?.Text;
    public bool IsEmailCopied => _copiedEmail;
    public IReadOnlyList<InboxConversation> Conversations => _conversations;
    public IReadOnlyList<InboxConversation> VisibleConversations => _visibleConversations;
    public IReadOnlyCollection<string> SelectedConversationIds => _selectedIds;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private string EffectiveAgentId
    {
        get
        {
            if (!string.IsNullOrEmpty(CurrentAgentId) && _agentById.ContainsKey(CurrentAgentId)) return CurrentAgentId;
            var agents = Agents ?? DefaultAgents;
            return agents.Count > 0 ? agents[0].Id : "hannah";
        }
    }

    // ----------------------------------------------------------------- Public Commands (Zero Root Rebuilds!)

    public void SelectQueue(string queueId)
    {
        if (string.IsNullOrEmpty(queueId)) return;
        _activeQueue = queueId;
        _selectedIds.Clear();
        _openMenu = null;
        _narrowThreadOpen = false;
        _sidebarOpenNarrow = false;
        _scrollY = 0f;
        _targetScrollY = 0f;
        RecomputeVisible();
        _activeConversationId = _visibleConversations.Count > 0 ? _visibleConversations[0].Id : null;
        _copiedEmail = false;
        SnapActiveBand();
        UpdateHeaderReadout();
        BumpSidebar();
        BumpListHeader();
        BumpThread();
        BumpContext();
        InvalidateSurfaceLayout();
        _announcement.Value = "Opened " + _headerTitle.Peek();
    }

    public void SetFilter(string filterId)
    {
        if (string.IsNullOrEmpty(filterId) || string.Equals(_activeFilter, filterId, StringComparison.Ordinal)) return;
        _activeFilter = filterId;
        _openMenu = null;
        _scrollY = 0f;
        _targetScrollY = 0f;
        RecomputeVisible();
        EnsureValidActiveSelection();
        SnapActiveBand();
        BumpListHeader();
        BumpThread();
        BumpContext();
        InvalidateSurfaceLayout();
    }

    public void SetSort(string sortId)
    {
        if (string.IsNullOrEmpty(sortId) || string.Equals(_sortBy, sortId, StringComparison.Ordinal))
        {
            CloseMenus();
            return;
        }
        _sortBy = sortId;
        _openMenu = null;
        _scrollY = 0f;
        _targetScrollY = 0f;
        RecomputeVisible();
        SnapActiveBand();
        BumpListHeader();
        InvalidateSurfaceLayout();
    }

    public void SetSearchQuery(string query)
    {
        query ??= "";
        if (string.Equals(_searchQuery, query, StringComparison.Ordinal)) return;
        _searchQuery = query;
        _scrollY = 0f;
        _targetScrollY = 0f;
        RecomputeVisible();
        EnsureValidActiveSelection();
        SnapActiveBand();
        BumpListHeader();
        BumpThread();
        BumpContext();
        InvalidateSurfaceLayout();
    }

    public void SelectConversation(string? conversationId, bool openNarrowThread = true)
    {
        _openMenu = null;
        _copiedEmail = false;
        if (conversationId is null)
        {
            _activeConversationId = null;
            _narrowThreadOpen = false;
            BumpThread();
            BumpContext();
            InvalidateSurfacePaint();
            return;
        }

        bool changed = !string.Equals(_activeConversationId, conversationId, StringComparison.Ordinal);
        _activeConversationId = conversationId;
        if (openNarrowThread && IsNarrowSplitViewport())
        {
            _narrowThreadOpen = true;
        }

        // Mark as read on open (matches official behavior)
        int idx = FindConversationIndex(_conversations, conversationId);
        bool markedRead = false;
        if (idx >= 0 && _conversations[idx].Unread)
        {
            _conversations[idx] = _conversations[idx] with { Unread = false };
            markedRead = true;
            RecomputeVisible();
            OnConversationsChange?.Invoke(_conversations);
        }

        ScrollActiveIntoView();
        UpdateActiveBandTarget(animate: changed && EffectiveMotionLevel == ArcMotionLevel.Full);
        if (markedRead)
        {
            BumpListHeader();
            BumpSidebar();
        }
        BumpThread();
        BumpContext();
        InvalidateSurfacePaint();
    }

    public void StepConversation(int delta)
    {
        if (_visibleConversations.Count == 0) return;
        int idx = _activeConversationId is not null ? FindConversationIndex(_visibleConversations, _activeConversationId) : -1;
        int next = Math.Clamp(idx + delta, 0, _visibleConversations.Count - 1);
        var target = _visibleConversations[next];
        if (!string.Equals(target.Id, _activeConversationId, StringComparison.Ordinal))
        {
            SelectConversation(target.Id, openNarrowThread: false);
        }
    }

    public void ToggleSelection(string conversationId)
    {
        if (string.IsNullOrEmpty(conversationId)) return;
        if (!_selectedIds.Add(conversationId))
        {
            _selectedIds.Remove(conversationId);
        }
        BumpListHeader();
        InvalidateSurfacePaint();
    }

    public void SelectAllVisible()
    {
        bool allSelected = CountVisibleSelected() == _visibleConversations.Count && _visibleConversations.Count > 0;
        _selectedIds.Clear();
        if (!allSelected)
        {
            for (int i = 0; i < _visibleConversations.Count; i++)
            {
                _selectedIds.Add(_visibleConversations[i].Id);
            }
        }
        BumpListHeader();
        InvalidateSurfacePaint();
    }

    public void ClearSelection()
    {
        if (_selectedIds.Count == 0) return;
        _selectedIds.Clear();
        BumpListHeader();
        InvalidateSurfacePaint();
    }

    public void ResolveConversations(IReadOnlyList<string> ids)
    {
        if (ids.Count == 0) return;
        CommitMutation(
            "Resolved " + DescribeTarget(ids),
            ids,
            c => c with { Status = "resolved", ResolvedAt = "Just now", Unread = false, SlaMinutes = null });
    }

    public void ReopenConversations(IReadOnlyList<string> ids)
    {
        if (ids.Count == 0) return;
        CommitMutation(
            "Reopened " + DescribeTarget(ids),
            ids,
            c => c with { Status = "open", SnoozedUntil = null, ResolvedAt = null });
    }

    public void SnoozeConversations(IReadOnlyList<string> ids, string presetId = "tomorrow")
    {
        if (ids.Count == 0) return;
        InboxSnoozeOption opt = DefaultSnoozeOptions[1];
        for (int i = 0; i < DefaultSnoozeOptions.Count; i++)
        {
            if (string.Equals(DefaultSnoozeOptions[i].Id, presetId, StringComparison.Ordinal))
            {
                opt = DefaultSnoozeOptions[i];
                break;
            }
        }
        string toastUntil = opt.Id switch
        {
            "reply" => "they reply",
            "later" => "5:00 PM today",
            _ => opt.Detail,
        };
        string storedUntil = string.Equals(opt.Id, "reply", StringComparison.Ordinal) ? "Reply" : opt.Detail;
        CommitMutation(
            "Snoozed " + DescribeTarget(ids) + " until " + toastUntil,
            ids,
            c => c with { Status = "snoozed", SnoozedUntil = storedUntil, Unread = false });
    }

    public void AssignConversations(IReadOnlyList<string> ids, string? agentId)
    {
        if (ids.Count == 0) return;
        string who = string.IsNullOrEmpty(agentId)
            ? "nobody"
            : string.Equals(agentId, EffectiveAgentId, StringComparison.Ordinal)
                ? "you"
                : _agentById.TryGetValue(agentId, out var ag) ? ag.Name : agentId;
        string agentName = !string.IsNullOrEmpty(agentId) && _agentById.TryGetValue(agentId, out var a2) ? a2.Name : "";

        string label = string.IsNullOrEmpty(agentId)
            ? "Unassigned " + DescribeTarget(ids)
            : "Assigned " + DescribeTarget(ids) + " to " + who;

        CommitMutation(label, ids, c =>
        {
            if (string.Equals(c.AssigneeId, agentId, StringComparison.Ordinal)) return c;
            var msgs = new List<InboxThreadMessage>(c.Messages.Count + 1);
            msgs.AddRange(c.Messages);
            msgs.Add(new InboxThreadMessage(
                NextSeqId("e-" + c.Id),
                "event",
                string.IsNullOrEmpty(agentId) ? "Unassigned" : "Assigned to " + agentName,
                "Just now"));
            return c with { AssigneeId = agentId, Messages = msgs };
        });
    }

    public void SetPriority(string conversationId, string priority)
    {
        int idx = FindConversationIndex(_conversations, conversationId);
        if (idx < 0 || string.Equals(_conversations[idx].Priority, priority, StringComparison.Ordinal)) return;
        string pLabel = PriorityLabel(priority).ToLowerInvariant();
        CommitMutation(
            "Priority set to " + pLabel,
            [conversationId],
            c => c with { Priority = priority });
    }

    public void AddTag(string conversationId, string tagId)
    {
        int idx = FindConversationIndex(_conversations, conversationId);
        if (idx < 0) return;
        for (int i = 0; i < _conversations[idx].Tags.Count; i++)
        {
            if (string.Equals(_conversations[idx].Tags[i], tagId, StringComparison.Ordinal)) return;
        }
        string tLabel = _tagById.TryGetValue(tagId, out var t) ? t.Label : tagId;
        CommitMutation("Tagged " + tLabel, [conversationId], c =>
        {
            var next = new List<string>(c.Tags.Count + 1);
            next.AddRange(c.Tags);
            next.Add(tagId);
            return c with { Tags = next };
        });
    }

    public void RemoveTag(string conversationId, string tagId)
    {
        int idx = FindConversationIndex(_conversations, conversationId);
        if (idx < 0) return;
        string tLabel = _tagById.TryGetValue(tagId, out var t) ? t.Label : tagId;
        CommitMutation("Removed " + tLabel, [conversationId], c =>
        {
            var next = new List<string>(c.Tags.Count);
            for (int i = 0; i < c.Tags.Count; i++)
            {
                if (!string.Equals(c.Tags[i], tagId, StringComparison.Ordinal)) next.Add(c.Tags[i]);
            }
            return c with { Tags = next };
        });
    }

    public void CreateLinkedIssue(string conversationId)
    {
        int idx = FindConversationIndex(_conversations, conversationId);
        if (idx < 0) return;
        var conv = _conversations[idx];
        int idNum = int.TryParse(conv.Id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : 10;
        int issueNum = 2340 + (idNum % 60);
        string issueRef = "fieldnote/app#" + issueNum.ToString(CultureInfo.InvariantCulture);

        CommitMutation("Created " + issueRef, [conversationId], c =>
        {
            var msgs = new List<InboxThreadMessage>(c.Messages.Count + 1);
            msgs.AddRange(c.Messages);
            msgs.Add(new InboxThreadMessage(NextSeqId("e"), "event", "Linked " + issueRef, "Just now"));
            return c with
            {
                Issue = new InboxLinkedIssue("fieldnote/app", issueNum, c.Subject, "open"),
                Messages = msgs,
            };
        });
    }

    public void UnlinkIssue(string conversationId)
    {
        int idx = FindConversationIndex(_conversations, conversationId);
        if (idx < 0 || _conversations[idx].Issue is null) return;
        CommitMutation("Issue unlinked", [conversationId], c => c with { Issue = null });
    }

    public void IssueSimulatedRefund(string conversationId)
    {
        int idx = FindConversationIndex(_conversations, conversationId);
        if (idx < 0 || _conversations[idx].Refunded) return;
        if (!_customerById.TryGetValue(_conversations[idx].CustomerId, out var cust) || cust.DuplicateCharge is null) return;

        string amountText = cust.DuplicateCharge.Value.ToString("0.00", CultureInfo.InvariantCulture);
        CommitMutation("Refund issued (simulated)", [conversationId], c =>
        {
            var msgs = new List<InboxThreadMessage>(c.Messages.Count + 1);
            msgs.AddRange(c.Messages);
            msgs.Add(new InboxThreadMessage(NextSeqId("e"), "event", "Refunded $" + amountText + " in Stripe", "Just now"));
            return c with { Refunded = true, Messages = msgs };
        });
    }

    public void SetComposerMode(string mode)
    {
        string normalized = string.Equals(mode, "note", StringComparison.Ordinal) ? "note" : "reply";
        if (string.Equals(_composerMode, normalized, StringComparison.Ordinal)) return;
        _composerMode = normalized;
        BumpThread();
    }

    public void SetDraft(string conversationId, string text)
    {
        _draftByConv[conversationId] = text ?? "";
        BumpThread();
    }

    public void InsertSavedReply(string savedReplyId)
    {
        var active = GetActiveConversation();
        if (active is null) return;
        InboxSavedReply? found = null;
        for (int i = 0; i < DefaultSavedReplies.Count; i++)
        {
            if (string.Equals(DefaultSavedReplies[i].Id, savedReplyId, StringComparison.Ordinal))
            {
                found = DefaultSavedReplies[i];
                break;
            }
        }
        if (found is null) return;
        string firstName = _customerById.TryGetValue(active.CustomerId, out var cust)
            ? FirstNameOf(cust.Name)
            : "there";
        _composerMode = "reply";
        _openMenu = null;
        _draftByConv[active.Id] = found.BuildBody(firstName);
        BumpThread();
    }

    public bool SendComposerMessage(string? overrideText = null)
    {
        var active = GetActiveConversation();
        if (active is null) return false;
        string raw = overrideText ?? (_draftByConv.TryGetValue(active.Id, out var d) ? d : "");
        string trimmed = raw.Trim();
        if (trimmed.Length == 0) return false;

        bool isNote = string.Equals(_composerMode, "note", StringComparison.Ordinal);
        string agentId = EffectiveAgentId;
        var msg = new InboxThreadMessage(NextSeqId("m"), isNote ? "note" : "agent", trimmed, "Just now", agentId);
        string custFirst = _customerById.TryGetValue(active.CustomerId, out var cust) ? FirstNameOf(cust.Name) : "the customer";

        _draftByConv[active.Id] = "";
        CommitMutation(
            isNote ? "Note added" : "Reply sent to " + custFirst,
            [active.Id],
            c =>
            {
                var msgs = new List<InboxThreadMessage>(c.Messages.Count + 1);
                msgs.AddRange(c.Messages);
                msgs.Add(msg);
                return isNote
                    ? c with { Messages = msgs }
                    : c with
                    {
                        Messages = msgs,
                        SlaMinutes = null,
                        Unread = false,
                        AssigneeId = c.AssigneeId ?? agentId,
                        Age = 0,
                        Time = "Now",
                    };
            });
        return true;
    }

    public void PerformUndo()
    {
        var toast = _toast;
        if (toast is null || toast.Snapshot.Count == 0) return;

        _conversations = new List<InboxConversation>(toast.Snapshot);
        _toast = null;
        _openMenu = null;
        RecomputeVisible();
        if (!string.IsNullOrEmpty(toast.PreviousActiveId))
        {
            _activeConversationId = toast.PreviousActiveId;
        }
        EnsureValidActiveSelection();
        SnapActiveBand();
        UpdateHeaderReadout();
        BumpSidebar();
        BumpListHeader();
        BumpThread();
        BumpContext();
        BumpToast();
        InvalidateSurfaceLayout();
        OnConversationsChange?.Invoke(_conversations);
        _announcement.Value = "Undid action";
    }

    public void DismissToast()
    {
        if (_toast is null) return;
        _toast = null;
        BumpToast();
    }

    public void SetAvailable(bool available)
    {
        if (_available == available) return;
        _available = available;
        BumpSidebar();
        _announcement.Value = available ? "Status set to available" : "Status set to away";
    }

    public void SetWorkspace(string workspaceId)
    {
        _workspaceMenuOpen = false;
        if (string.Equals(_workspaceId, workspaceId, StringComparison.Ordinal))
        {
            BumpSidebar();
            return;
        }
        _workspaceId = string.Equals(workspaceId, "sales", StringComparison.Ordinal) ? "sales" : "support";
        UpdateHeaderReadout();
        BumpSidebar();
        BumpNotice();
    }

    public void SetSignedOut(bool signedOut)
    {
        if (_signedOut == signedOut) return;
        _signedOut = signedOut;
        _workspaceMenuOpen = false;
        UpdateHeaderReadout();
        BumpSidebar();
        BumpNotice();
    }

    public void ToggleShortcutsModal(bool? open = null)
    {
        bool next = open ?? !_shortcutsOpen;
        if (next == _shortcutsOpen) return;
        _shortcutsOpen = next;
        _openMenu = null;
        BumpShortcuts();
    }

    public void ToggleSidebar()
    {
        if (IsNarrowSidebarViewport())
        {
            _sidebarOpenNarrow = !_sidebarOpenNarrow;
            if (_sidebarOpenNarrow && _contextOpenOverlay)
            {
                _contextOpenOverlay = false;
                BumpContext();
            }
        }
        else
        {
            _sidebarCollapsedDesktop = !_sidebarCollapsedDesktop;
        }
        BumpSidebar();
    }

    private float GetContainerWidth()
    {
        if (_rootRef.Current is { } rootEl)
        {
            var r = rootEl.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f) r = rootEl.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 0f) return r.Width;
        }
        if (_splitRef.Current is { } el)
        {
            var r = el.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f) r = el.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 0f) return r.Width;
        }
        return 1280f;
    }

    private bool IsNarrowSplitViewport() => GetContainerWidth() < 700f;
    private bool IsNarrowSidebarViewport() => GetContainerWidth() < 920f;

    public void ToggleContextOverlay(bool? open = null)
    {
        bool next = open ?? !_contextOpenOverlay;
        if (next == _contextOpenOverlay) return;
        _contextOpenOverlay = next;
        if (next && _sidebarOpenNarrow)
        {
            _sidebarOpenNarrow = false;
            BumpSidebar();
        }
        BumpContext();
    }

    public void CopyCustomerEmail()
    {
        _copiedEmail = true;
        BumpContext();
        _announcement.Value = "Email copied";
    }

    public void JumpToConversation(string conversationId)
    {
        int idx = FindConversationIndex(_conversations, conversationId);
        if (idx < 0) return;
        var conv = _conversations[idx];
        _activeQueue = string.Equals(conv.Status, "open", StringComparison.Ordinal) ? "inbox" : conv.Status;
        _activeFilter = "all";
        _searchQuery = "";
        _selectedIds.Clear();
        _openMenu = null;
        _scrollY = 0f;
        _targetScrollY = 0f;
        RecomputeVisible();
        SelectConversation(conv.Id, openNarrowThread: true);
        UpdateHeaderReadout();
        BumpSidebar();
        BumpListHeader();
        InvalidateSurfaceLayout();
    }

    internal bool TryGetRowRect(string conversationId, out Rect rect)
    {
        for (int i = 0; i < _rowHits.Count; i++)
        {
            if (string.Equals(_rowHits[i].ConversationId, conversationId, StringComparison.Ordinal))
            {
                rect = _rowHits[i].RowRect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetRowCheckboxRect(string conversationId, out Rect rect)
    {
        for (int i = 0; i < _rowHits.Count; i++)
        {
            if (string.Equals(_rowHits[i].ConversationId, conversationId, StringComparison.Ordinal))
            {
                rect = _rowHits[i].CheckRect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Lifecycle & Build (Runs ONCE!)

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

        var sidebar = new SidebarLeaf { Owner = this, Version = _sidebarVersion };

        // Top Header Bar (lightweight; live text via UIText.Bind so 0 root rebuilds)
        var sidebarToggleBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleSidebar(),
            Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
        };
        sidebarToggleBtn.Attributes["type"] = "button";
        sidebarToggleBtn.Attributes["aria-label"] = "Toggle sidebar";
        sidebarToggleBtn.Attributes["data-slot"] = "arc-inbox-sidebar-toggle";

        var wsCrumbBtn = new UIButton
        {
            Class = "text-xs text-muted hover:text-foreground cursor-pointer bg-transparent border-0 p-0 truncate",
            OnClick = _ => SelectQueue("inbox"),
            Children = [UIText.Bind(() => _headerWorkspace.Value)],
        };
        wsCrumbBtn.Attributes["type"] = "button";

        var contextToggleBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleContextOverlay(),
            Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-4")],
        };
        contextToggleBtn.Attributes["type"] = "button";
        contextToggleBtn.Attributes["aria-label"] = "Toggle customer panel";
        contextToggleBtn.Attributes["data-slot"] = "arc-inbox-context-toggle";

        var shortcutsBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleShortcutsModal(),
            Children = [BlockParts.Glyph(ArcIcons.Keyboard, "size-4")],
        };
        shortcutsBtn.Attributes["type"] = "button";
        shortcutsBtn.Attributes["aria-label"] = "Keyboard shortcuts";
        shortcutsBtn.Attributes["data-slot"] = "arc-inbox-shortcuts-btn";

        var header = new Div
        {
            Class = "flex h-12 shrink-0 items-center justify-between gap-3 border-b border-border-subtle px-3.5 bg-surface min-w-0",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        sidebarToggleBtn,
                        new Div
                        {
                            Class = "flex items-center gap-1.5 min-w-0",
                            Children =
                            [
                                wsCrumbBtn,
                                new Span { Class = "text-xs text-muted opacity-50 shrink-0", Children = [new UIText("/")] },
                                UIText.Bind(() => _headerTitle.Value).WithClass("text-[13.5px] font-semibold tracking-tight text-foreground truncate"),
                                UIText.Bind(() => _headerMeta.Value).WithClass("text-xs text-muted tabular-nums shrink-0 ml-1"),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1 shrink-0",
                    Children =
                    [
                        shortcutsBtn,
                        new Div { Class = "@[1160px]:hidden! shrink-0", Children = [contextToggleBtn] },
                    ],
                },
            ],
        };
        header.Attributes["data-slot"] = "arc-inbox-header";

        // Retained 60fps DrawingSurface rendering the triage queue list
        var listSurface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full flex-1 min-h-0 select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.ListBox,
            AriaLabel = "Conversations",
            OnPointerDown = _pointerDownDelegate,
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnWheel = _wheelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        listSurface.Attributes["data-slot"] = "arc-inbox-list-surface";

        var listToolbar = new ListToolbarLeaf { Owner = this, Version = _listHeaderVersion };
        var listFilter = new ListFilterLeaf { Owner = this, Version = _listHeaderVersion };
        var toastLeaf = new ToastLeaf { Owner = this, Version = _toastVersion };

        var queuePane = new Div
        {
            Class = "relative flex flex-1 @[700px]:flex-none! @[700px]:w-[272px]! @[1280px]:w-[296px]! min-w-0 min-h-0 flex-col @[700px]:border-r! border-border-subtle bg-surface overflow-hidden",
            Children = [listToolbar, listFilter, listSurface, toastLeaf],
        };
        queuePane.Attributes["data-slot"] = "arc-inbox-queue-pane";

        var threadDetail = new ThreadDetailLeaf { Owner = this, Version = _threadVersion };
        var contextPanel = new ContextLeaf { Owner = this, Version = _contextVersion };
        var noticeOverlay = new WorkspaceNoticeLeaf { Owner = this, Version = _noticeVersion };
        var shortcutsModal = new ShortcutsModalLeaf { Owner = this, Version = _shortcutsVersion };

        var workspaceSplit = new Div
        {
            Ref = _splitRef,
            Class = "relative flex flex-1 flex-row min-w-0 min-h-0 overflow-hidden bg-surface",
            Children = [queuePane, threadDetail, contextPanel, noticeOverlay, shortcutsModal],
        };
        workspaceSplit.Attributes["data-slot"] = "arc-inbox-split";

        var mainColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden bg-surface",
            Children = [header, workspaceSplit],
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
            Children = [sidebar, mainColumn, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-inbox-triage",
            "@container relative flex w-full h-[760px] min-w-0 flex-row overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Initialization & State Helpers

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        var agents = Agents ?? DefaultAgents;
        var customers = Customers ?? DefaultCustomers;
        var tags = Tags ?? DefaultTags;

        _agentById.Clear();
        for (int i = 0; i < agents.Count; i++) _agentById[agents[i].Id] = agents[i];

        _customerById.Clear();
        for (int i = 0; i < customers.Count; i++) _customerById[customers[i].Id] = customers[i];

        _tagById.Clear();
        for (int i = 0; i < tags.Count; i++) _tagById[tags[i].Id] = tags[i];

        _conversations = DefaultConversations is not null
            ? new List<InboxConversation>(DefaultConversations)
            : CreateDefaultConversations();

        RecomputeVisible();
        _activeConversationId = _visibleConversations.Count > 0 ? _visibleConversations[0].Id : null;
        SnapActiveBand();
        UpdateHeaderReadout(seed: true);
    }

    private bool MatchesQueue(InboxConversation c, string queueId)
    {
        if (string.Equals(queueId, "snoozed", StringComparison.Ordinal)) return string.Equals(c.Status, "snoozed", StringComparison.Ordinal);
        if (string.Equals(queueId, "resolved", StringComparison.Ordinal)) return string.Equals(c.Status, "resolved", StringComparison.Ordinal);
        if (!string.Equals(c.Status, "open", StringComparison.Ordinal)) return false;
        if (string.Equals(queueId, "mine", StringComparison.Ordinal)) return string.Equals(c.AssigneeId, EffectiveAgentId, StringComparison.Ordinal);
        if (string.Equals(queueId, "unassigned", StringComparison.Ordinal)) return string.IsNullOrEmpty(c.AssigneeId);
        if (queueId.StartsWith("agent-", StringComparison.Ordinal))
        {
            return string.Equals(c.AssigneeId, queueId.Substring(6), StringComparison.Ordinal);
        }
        return true; // "inbox"
    }

    private void RecomputeVisible()
    {
        _rowsVersion++;
        string q = _searchQuery.Trim();
        bool hasQ = q.Length > 0;

        var inQueue = new List<InboxConversation>(_conversations.Count);
        var visible = new List<InboxConversation>(_conversations.Count);

        for (int i = 0; i < _conversations.Count; i++)
        {
            var c = _conversations[i];
            if (!MatchesQueue(c, _activeQueue)) continue;
            inQueue.Add(c);

            if (string.Equals(_activeFilter, "unread", StringComparison.Ordinal) && !c.Unread) continue;
            if (string.Equals(_activeFilter, "risk", StringComparison.Ordinal) && !(c.SlaMinutes.HasValue && c.SlaMinutes.Value < 30)) continue;

            if (hasQ && !MatchesSearch(c, q)) continue;
            visible.Add(c);
        }

        visible.Sort((a, b) => _sortBy switch
        {
            "oldest" => b.Age.CompareTo(a.Age),
            "sla" => (a.SlaMinutes ?? 1_000_000).CompareTo(b.SlaMinutes ?? 1_000_000),
            _ => a.Age.CompareTo(b.Age),
        });

        _queueConversations = inQueue;
        _visibleConversations = visible;

        _visiblePreviews.Clear();
        _visibleStatusMeta.Clear();
        for (int i = 0; i < visible.Count; i++)
        {
            var c = visible[i];
            _visiblePreviews.Add(BuildPreviewLine(c));
            _visibleStatusMeta.Add(BuildStatusMetaText(c));
        }
    }

    private string BuildStatusMetaText(InboxConversation conv)
    {
        if (string.Equals(conv.Status, "snoozed", StringComparison.Ordinal))
        {
            return string.Equals(conv.SnoozedUntil, "Reply", StringComparison.Ordinal)
                ? "Until they reply"
                : "Until " + (conv.SnoozedUntil ?? "tomorrow");
        }
        if (string.Equals(conv.Status, "resolved", StringComparison.Ordinal))
        {
            return "Resolved " + (string.Equals(conv.ResolvedAt, "Just now", StringComparison.OrdinalIgnoreCase) ? "just now" : (conv.ResolvedAt ?? ""));
        }
        if (conv.SlaMinutes is { } sla)
        {
            return GetCachedSlaText(sla);
        }
        return "";
    }

    private string GetCachedSlaText(int minutes)
    {
        if (!_slaTextCache.TryGetValue(minutes, out var label))
        {
            label = FormatSlaText(minutes);
            _slaTextCache[minutes] = label;
        }
        return label;
    }

    private bool MatchesSearch(InboxConversation c, string query)
    {
        if (c.Subject.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (c.Id.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (_customerById.TryGetValue(c.CustomerId, out var cust))
        {
            if (cust.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
            if (cust.Company.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        }
        for (int i = 0; i < c.Messages.Count; i++)
        {
            if (c.Messages[i].Body.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private void EnsureValidActiveSelection()
    {
        if (_activeConversationId is not null && FindConversationIndex(_visibleConversations, _activeConversationId) >= 0)
        {
            return;
        }
        _activeConversationId = _visibleConversations.Count > 0 ? _visibleConversations[0].Id : null;
    }

    private InboxConversation? GetActiveConversation()
    {
        if (_visibleConversations.Count == 0) return null;
        if (_activeConversationId is not null)
        {
            int idx = FindConversationIndex(_visibleConversations, _activeConversationId);
            if (idx >= 0) return _visibleConversations[idx];
        }
        return _visibleConversations[0];
    }

    private void CommitMutation(string toastText, IReadOnlyList<string> targetIds, Func<InboxConversation, InboxConversation> transform)
    {
        var snapshot = new List<InboxConversation>(_conversations);
        string? prevActive = _activeConversationId;
        var prevVisible = new List<InboxConversation>(_visibleConversations);

        var idSet = new HashSet<string>(targetIds, StringComparer.Ordinal);
        var next = new List<InboxConversation>(_conversations.Count);
        for (int i = 0; i < _conversations.Count; i++)
        {
            var c = _conversations[i];
            next.Add(idSet.Contains(c.Id) ? transform(c) : c);
        }

        _conversations = next;
        _openMenu = null;
        RecomputeVisible();

        // Advance selection gracefully when active thread left the current filtered list
        if (prevActive is not null && FindConversationIndex(_visibleConversations, prevActive) < 0)
        {
            int prevIdx = FindConversationIndex(prevVisible, prevActive);
            string? fallback = null;
            if (prevIdx >= 0)
            {
                for (int i = prevIdx + 1; i < prevVisible.Count; i++)
                {
                    if (FindConversationIndex(_visibleConversations, prevVisible[i].Id) >= 0)
                    {
                        fallback = prevVisible[i].Id;
                        break;
                    }
                }
                if (fallback is null)
                {
                    for (int i = prevIdx - 1; i >= 0; i--)
                    {
                        if (FindConversationIndex(_visibleConversations, prevVisible[i].Id) >= 0)
                        {
                            fallback = prevVisible[i].Id;
                            break;
                        }
                    }
                }
            }
            _activeConversationId = fallback ?? (_visibleConversations.Count > 0 ? _visibleConversations[0].Id : null);
        }

        // Prune selected IDs that are no longer visible
        if (_selectedIds.Count > 0)
        {
            var remaining = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _visibleConversations.Count; i++)
            {
                if (_selectedIds.Contains(_visibleConversations[i].Id)) remaining.Add(_visibleConversations[i].Id);
            }
            _selectedIds.Clear();
            foreach (var r in remaining) _selectedIds.Add(r);
        }

        _toast = new ToastState(++_toastSeq, toastText, snapshot, prevActive);
        UpdateActiveBandTarget(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
        UpdateHeaderReadout();
        BumpSidebar();
        BumpListHeader();
        BumpThread();
        BumpContext();
        BumpToast();
        InvalidateSurfaceLayout();
        OnConversationsChange?.Invoke(_conversations);
        _announcement.Value = toastText;
    }

    private string DescribeTarget(IReadOnlyList<string> ids)
    {
        if (ids.Count == 1)
        {
            int idx = FindConversationIndex(_conversations, ids[0]);
            if (idx >= 0) return "\u201C" + _conversations[idx].Subject + "\u201D";
        }
        return ids.Count.ToString(CultureInfo.InvariantCulture) + " conversations";
    }

    private int CountOpen(Func<InboxConversation, bool> predicate)
    {
        int count = 0;
        for (int i = 0; i < _conversations.Count; i++)
        {
            var c = _conversations[i];
            if (string.Equals(c.Status, "open", StringComparison.Ordinal) && predicate(c)) count++;
        }
        return count;
    }

    private int CountStatus(string status)
    {
        int count = 0;
        for (int i = 0; i < _conversations.Count; i++)
        {
            if (string.Equals(_conversations[i].Status, status, StringComparison.Ordinal)) count++;
        }
        return count;
    }

    private int CountVisibleSelected()
    {
        if (_selectedIds.Count == 0) return 0;
        int n = 0;
        for (int i = 0; i < _visibleConversations.Count; i++)
        {
            if (_selectedIds.Contains(_visibleConversations[i].Id)) n++;
        }
        return n;
    }

    private List<string> GetVisibleSelectedIds()
    {
        var list = new List<string>();
        for (int i = 0; i < _visibleConversations.Count; i++)
        {
            string id = _visibleConversations[i].Id;
            if (_selectedIds.Contains(id)) list.Add(id);
        }
        return list;
    }

    private void UpdateHeaderReadout(bool seed = false)
    {
        string wsName = string.Equals(_workspaceId, "sales", StringComparison.Ordinal)
            ? Title + " sales"
            : Title + " support";

        bool isNotice = _signedOut || !string.Equals(_workspaceId, "support", StringComparison.Ordinal);
        string title;
        string meta;
        if (isNotice)
        {
            title = "Inbox";
            meta = "";
        }
        else
        {
            if (_activeQueue.StartsWith("agent-", StringComparison.Ordinal))
            {
                string aid = _activeQueue.Substring(6);
                title = _agentById.TryGetValue(aid, out var ag) ? ag.Name : aid;
            }
            else
            {
                title = _activeQueue switch
                {
                    "mine" => "Assigned to me",
                    "unassigned" => "Unassigned",
                    "snoozed" => "Snoozed",
                    "resolved" => "Resolved",
                    _ => "Inbox",
                };
            }

            string suffix = _activeQueue switch
            {
                "snoozed" => "snoozed",
                "resolved" => "resolved",
                _ => "open",
            };
            meta = string.Concat(_queueConversations.Count.ToString(CultureInfo.InvariantCulture), " ", suffix);
        }

        if (seed)
        {
            _headerWorkspace = new(wsName);
            _headerTitle = new(title);
            _headerMeta = new(meta);
        }
        else
        {
            _headerWorkspace.Value = wsName;
            _headerTitle.Value = title;
            _headerMeta.Value = meta;
        }
    }

    private void ToggleMenu(string menuId)
    {
        _openMenu = string.Equals(_openMenu, menuId, StringComparison.Ordinal) ? null : menuId;
        BumpListHeader();
        BumpThread();
        BumpContext();
    }

    private void CloseMenus()
    {
        if (_openMenu is null && !_workspaceMenuOpen) return;
        _openMenu = null;
        _workspaceMenuOpen = false;
        BumpSidebar();
        BumpListHeader();
        BumpThread();
        BumpContext();
    }

    private string NextSeqId(string prefix)
        => string.Concat(prefix, "-", (++_seqCounter).ToString(CultureInfo.InvariantCulture));

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpListHeader() => _listHeaderVersion.Value = _listHeaderVersion.Peek() + 1;
    private void BumpThread() => _threadVersion.Value = _threadVersion.Peek() + 1;
    private void BumpContext() => _contextVersion.Value = _contextVersion.Peek() + 1;
    private void BumpToast() => _toastVersion.Value = _toastVersion.Peek() + 1;
    private void BumpShortcuts() => _shortcutsVersion.Value = _shortcutsVersion.Peek() + 1;
    private void BumpNotice() => _noticeVersion.Value = _noticeVersion.Peek() + 1;

    // ----------------------------------------------------------------- 60Hz Zero-Idle-Timer Animation Loop

    private void SnapActiveBand()
    {
        int idx = _activeConversationId is not null ? FindConversationIndex(_visibleConversations, _activeConversationId) : -1;
        if (idx < 0)
        {
            _hasActiveBand = false;
            return;
        }
        double y = RowPadTop + idx * (RowHeight + RowGap);
        _activeBandY = y;
        _activeBandTargetY = y;
        _activeBandVel = 0.0;
        _hasActiveBand = true;
    }

    private void UpdateActiveBandTarget(bool animate)
    {
        int idx = _activeConversationId is not null ? FindConversationIndex(_visibleConversations, _activeConversationId) : -1;
        if (idx < 0)
        {
            _hasActiveBand = false;
            return;
        }
        double target = RowPadTop + idx * (RowHeight + RowGap);
        if (!animate || !_hasActiveBand)
        {
            _activeBandY = target;
            _activeBandTargetY = target;
            _activeBandVel = 0.0;
            _hasActiveBand = true;
            return;
        }
        _activeBandTargetY = target;
        if (Math.Abs(_activeBandY - _activeBandTargetY) > 0.5)
        {
            EnsureLoop();
        }
    }

    private void ScrollActiveIntoView()
    {
        int idx = _activeConversationId is not null ? FindConversationIndex(_visibleConversations, _activeConversationId) : -1;
        if (idx < 0) return;
        float top = RowPadTop + idx * (RowHeight + RowGap);
        float bottom = top + RowHeight;
        float viewH = MathF.Max(120f, _lastSurfaceH);

        float nextScroll = _scrollY;
        if (top - 6f < nextScroll) nextScroll = MathF.Max(0f, top - 6f);
        else if (bottom + 12f > nextScroll + viewH) nextScroll = Math.Clamp(bottom + 12f - viewH, 0f, _maxScrollY);

        if (MathF.Abs(nextScroll - _scrollY) > 0.5f)
        {
            _scrollY = nextScroll;
            _targetScrollY = nextScroll;
        }
    }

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

        if (_hasActiveBand)
        {
            anyMoving |= StepSpring(ref _activeBandY, ref _activeBandVel, _activeBandTargetY, dt, ArcMotionPresets.Snappy, 0.35, 6.0);
        }

        if (MathF.Abs(_targetScrollY - _scrollY) > 0.4f)
        {
            float alpha = 1f - MathF.Exp((float)(-18.0 * dt));
            _scrollY += (_targetScrollY - _scrollY) * alpha;
            if (MathF.Abs(_targetScrollY - _scrollY) <= 0.4f) _scrollY = _targetScrollY;
            else anyMoving = true;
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

    private Size MeasureListSurface(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 320f;
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight >= 160f ? ctx.AvailableHeight : 560f;
        _lastSurfaceW = w;
        _lastSurfaceH = h;
        return new Size(w, h);
    }

    private void PaintListSurface(DrawingSurfacePaintContext ctx)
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

        _rowHits.Clear();
        _hasEmptyResetBtn = false;

        int count = _visibleConversations.Count;
        float contentH = RowPadTop + RowPadBottom + count * (RowHeight + RowGap);
        _maxScrollY = MathF.Max(0f, contentH - h);
        _scrollY = Math.Clamp(_scrollY, 0f, _maxScrollY);
        _targetScrollY = Math.Clamp(_targetScrollY, 0f, _maxScrollY);

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);
        var paintAccent = new Paint(tokens.Accent);
        var paintDanger = new Paint(tokens.Danger);
        var paintWarning = new Paint(tokens.Warning);

        if (count == 0)
        {
            PaintEmptyList(dc, engine, tokens, bounds, paintFg, paintMuted);
            return;
        }

        Color hoverBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color activeBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.095 : 0.065);
        Color checkedBg = ArcColor.WithOpacity(tokens.Accent, isDark ? 0.14 : 0.085);

        bool selectingMode = CountVisibleSelected() > 0;
        float rowW = MathF.Max(1f, w - RowPadX * 2f);

        dc.Save();
        dc.ClipRect(bounds, antiAlias: false);

        // Smooth animated active row pill behind the active row
        if (_hasActiveBand && _activeConversationId is not null)
        {
            float bandDrawY = bounds.Top + (float)_activeBandY - _scrollY;
            if (bandDrawY + RowHeight >= bounds.Top - 8f && bandDrawY <= bounds.Bottom + 8f)
            {
                bool activeIsChecked = _selectedIds.Contains(_activeConversationId);
                if (!activeIsChecked)
                {
                    dc.FillRoundRect(new RoundRect(new Rect(bounds.Left + RowPadX, bandDrawY, rowW, RowHeight), 12f), activeBg);
                }
            }
        }

        // Fast path during 60Hz active-band spring animation: replay cached rows DisplayList in 1 command!
        bool canReplayRowsCache = _hasActiveBand
            && _selectedIds.Count == 0
            && Math.Abs(_activeBandY - _activeBandTargetY) > 0.01
            && MathF.Abs(_targetScrollY - _scrollY) < 0.5f;
        var rowsKey = new RowsCacheKey(
            (int)MathF.Round(w * 10f),
            (int)MathF.Round(h * 10f),
            (int)MathF.Round(_scrollY * 10f),
            isDark,
            _rowsVersion,
            _activeConversationId,
            _hoveredRowId,
            _selectedIds.Count,
            _surfaceFocused,
            BlockFocusModality.Current == BlockFocusModalityKind.Keyboard);

        if (canReplayRowsCache && _cachedRowsList is not null && _rowsCacheKey == rowsKey)
        {
            // Keep hit boxes in sync for pointer tests while skipping all row vector/text recording
            for (int i = 0; i < count; i++)
            {
                var conv = _visibleConversations[i];
                float localY = RowPadTop + i * (RowHeight + RowGap) - _scrollY;
                _rowHits.Add(new RowHit(conv.Id, new Rect(RowPadX, localY, rowW, RowHeight), new Rect(RowPadX + 6f, localY + 6f, 34f, 34f)));
            }
            dc.Save();
            dc.Translate(bounds.Left, bounds.Top);
            dc.DrawDisplayList(_cachedRowsList);
            dc.Restore();
        }
        else
        {
            DrawingContext rowDc = canReplayRowsCache ? _rowsCacheDc : dc;
            float baseLeft = canReplayRowsCache ? 0f : bounds.Left;
            float baseTop = canReplayRowsCache ? 0f : bounds.Top;
            if (canReplayRowsCache) rowDc.Reset(2048);

            for (int i = 0; i < count; i++)
            {
                var conv = _visibleConversations[i];
                float localY = RowPadTop + i * (RowHeight + RowGap) - _scrollY;
                var rowLocal = new Rect(RowPadX, localY, rowW, RowHeight);
                var checkLocal = new Rect(RowPadX + 6f, localY + 6f, 34f, 34f);
                _rowHits.Add(new RowHit(conv.Id, rowLocal, checkLocal));

                // Vertical viewport culling
                if (localY + RowHeight < -8f || localY > h + 8f) continue;

                var rowDraw = new Rect(baseLeft + RowPadX, baseTop + localY, rowW, RowHeight);
                bool isActive = string.Equals(conv.Id, _activeConversationId, StringComparison.Ordinal);
                bool isHovered = string.Equals(conv.Id, _hoveredRowId, StringComparison.Ordinal);
                bool isChecked = _selectedIds.Contains(conv.Id);
                bool isFocused = _surfaceFocused && isActive && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard;

                if (isChecked)
                {
                    rowDc.FillRoundRect(new RoundRect(rowDraw, 12f), checkedBg);
                }
                else if (isHovered && !isActive)
                {
                    rowDc.FillRoundRect(new RoundRect(rowDraw, 12f), hoverBg);
                }
                else if (isActive && !_hasActiveBand)
                {
                    rowDc.FillRoundRect(new RoundRect(rowDraw, 12f), activeBg);
                }

                if (isFocused)
                {
                    rowDc.StrokeRoundRect(new RoundRect(rowDraw.Inflate(-1f), 11f), tokens.FocusRing, s_focusStroke);
                }

                PaintConversationRow(
                    rowDc, engine, tokens, isDark, conv, i, rowDraw,
                    isActive, isHovered, isChecked, selectingMode,
                    paintFg, paintSec, paintMuted, paintAccent, paintDanger, paintWarning);
            }

            if (canReplayRowsCache)
            {
                _cachedRowsList = _rowsCacheDc.Finish();
                _rowsCacheKey = rowsKey;
                dc.Save();
                dc.Translate(bounds.Left, bounds.Top);
                dc.DrawDisplayList(_cachedRowsList);
                dc.Restore();
            }
        }

        // Subtle scrollbar thumb when scrollable
        if (_maxScrollY > 1f)
        {
            float trackH = MathF.Max(24f, h - 12f);
            float thumbH = MathF.Max(28f, trackH * (h / (h + _maxScrollY)));
            float thumbY = bounds.Top + 6f + (_scrollY / _maxScrollY) * (trackH - thumbH);
            dc.FillRoundRect(new RoundRect(new Rect(bounds.Right - 5f, thumbY, 3f, thumbH), 1.5f), ArcColor.WithOpacity(tokens.Foreground, 0.16));
        }

        dc.Restore();
    }

    private void PaintConversationRow(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        InboxConversation conv,
        int visibleIndex,
        Rect rect,
        bool isActive,
        bool isHovered,
        bool isChecked,
        bool selectingMode,
        Paint paintFg,
        Paint paintSec,
        Paint paintMuted,
        Paint paintAccent,
        Paint paintDanger,
        Paint paintWarning)
    {
        _customerById.TryGetValue(conv.CustomerId, out var cust);
        InboxAgent? owner = !string.IsNullOrEmpty(conv.AssigneeId) && _agentById.TryGetValue(conv.AssigneeId, out var ag) ? ag : null;

        float padX = 12f;
        float padY = 11f;
        float faceCx = rect.X + padX + 14f;
        float faceCy = rect.Y + padY + 14f;

        // Left 28px slot: Checkbox on hover/checked/selecting, otherwise deterministic OKLCH customer avatar
        if (isHovered || isChecked || selectingMode)
        {
            var cbRect = new Rect(faceCx - 9f, faceCy - 9f, 18f, 18f);
            var cbRr = new RoundRect(cbRect, 5f);
            if (isChecked)
            {
                dc.FillRoundRect(cbRr, tokens.ControlOn);
                dc.Save();
                dc.Translate(faceCx, faceCy);
                dc.StrokePath(s_checkPath, tokens.ControlGlyph, s_stroke175);
                dc.Restore();
            }
            else
            {
                dc.FillRoundRect(cbRr, tokens.Surface);
                dc.StrokeRoundRect(cbRr, tokens.BorderStrong, s_stroke1);
            }
        }
        else if (cust is not null)
        {
            PaintMiniAvatar(dc, engine, _customerAvatarPalettes, cust.Id, cust.Name, faceCx, faceCy, radius: 14f);
        }

        float mainX = rect.X + padX + 28f + 12f;
        float mainRight = rect.Right - padX;
        float mainW = MathF.Max(1f, mainRight - mainX);
        float y = rect.Y + padY;

        // 1. Top row: Name + Company + right-aligned Time
        var timeLayout = GetCachedText(engine, conv.Time, 11.5f, conv.Unread ? FontWeight.Medium : FontWeight.Normal, 72f, 1, tabular: true);
        float timeX = mainRight - timeLayout.Width;
        timeLayout.Paint(dc, new Point(timeX, y + 1f), conv.Unread ? paintAccent : paintMuted);

        string custName = cust?.Name ?? conv.CustomerId;
        float nameMaxW = MathF.Max(24f, (timeX - mainX - 6f) * 0.62f);
        var nameLayout = GetCachedText(engine, custName, 13f, conv.Unread ? FontWeight.SemiBold : FontWeight.Medium, nameMaxW, 1, tabular: false);
        nameLayout.Paint(dc, new Point(mainX, y), paintFg);

        float compX = mainX + nameLayout.Width + 6f;
        float compAvailW = timeX - compX - 8f;
        if (cust is not null && compAvailW > 36f)
        {
            var compLayout = GetCachedText(engine, cust.Company, 11.5f, FontWeight.Normal, compAvailW, 1, tabular: false);
            compLayout.Paint(dc, new Point(compX, y + 1f), paintMuted);
        }

        y += 19f;

        // 2. Subject line
        var subjLayout = GetCachedText(engine, conv.Subject, 13f, (conv.Unread || isActive) ? FontWeight.Medium : FontWeight.Normal, mainW, 1, tabular: false);
        subjLayout.Paint(dc, new Point(mainX, y), (conv.Unread || isActive) ? paintFg : paintSec);

        y += 18f;

        // 3. Message preview line (precomputed in RecomputeVisible — zero per-paint string allocation)
        string preview = visibleIndex < _visiblePreviews.Count ? _visiblePreviews[visibleIndex] : "";
        var prevLayout = GetCachedText(engine, preview, 12f, FontWeight.Normal, mainW, 1, tabular: false);
        prevLayout.Paint(dc, new Point(mainX, y), paintMuted);

        y += 22f;

        // 4. Meta footer row: Priority glyph + Channel glyph + SLA/Status pill + right-aligned Owner mini avatar
        float metaCy = y + 10f;
        float mx = mainX;

        PaintPriorityGlyph(dc, tokens, _urgentRoseColor, conv.Priority, mx + 7f, metaCy);
        mx += 20f;

        PaintChannelGlyph(dc, tokens.TextMuted, conv.Channel, mx + 7f, metaCy);
        mx += 20f;

        float ownerReserve = mainRight - 24f;
        string statusMeta = visibleIndex < _visibleStatusMeta.Count ? _visibleStatusMeta[visibleIndex] : "";
        if (string.Equals(conv.Status, "snoozed", StringComparison.Ordinal))
        {
            PaintClockMini(dc, tokens.TextMuted, mx + 5.5f, metaCy);
            var stLayout = GetCachedText(engine, statusMeta, 11.5f, FontWeight.Normal, MathF.Max(20f, ownerReserve - mx - 16f), 1, tabular: false);
            stLayout.Paint(dc, new Point(mx + 14f, metaCy - stLayout.Height * 0.5f), paintMuted);
        }
        else if (string.Equals(conv.Status, "resolved", StringComparison.Ordinal))
        {
            PaintCheckCircleMini(dc, tokens.TextMuted, mx + 5.5f, metaCy);
            var rsLayout = GetCachedText(engine, statusMeta, 11.5f, FontWeight.Normal, MathF.Max(20f, ownerReserve - mx - 16f), 1, tabular: false);
            rsLayout.Paint(dc, new Point(mx + 14f, metaCy - rsLayout.Height * 0.5f), paintMuted);
        }
        else if (conv.SlaMinutes is { } sla)
        {
            PaintSlaPill(dc, engine, tokens, isDark, sla, statusMeta, mx, metaCy, MathF.Max(24f, ownerReserve - mx), paintMuted, paintWarning, paintDanger);
        }

        // Right-aligned owner 18px avatar or dashed circle
        float ownerCx = mainRight - 9f;
        if (owner is not null)
        {
            PaintMiniAvatar(dc, engine, _agentAvatarPalettes, owner.Id, owner.Name, ownerCx, metaCy, radius: 9f);
        }
        else
        {
            dc.Save();
            dc.Translate(ownerCx, metaCy);
            dc.StrokePath(s_nobodyCirclePath, tokens.TextMuted, s_dashedNobody);
            dc.Restore();
        }
    }

    private void PaintSlaPill(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        int minutes,
        string label,
        float x,
        float cy,
        float maxW,
        Paint paintMuted,
        Paint paintWarning,
        Paint paintDanger)
    {
        Color bg;
        Color fgColor;
        Paint fgPaint;
        if (minutes < 0)
        {
            bg = tokens.DangerSubtle;
            fgColor = tokens.Danger;
            fgPaint = paintDanger;
        }
        else if (minutes < 30)
        {
            bg = tokens.WarningSubtle;
            fgColor = tokens.Warning;
            fgPaint = paintWarning;
        }
        else
        {
            bg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.08 : 0.055);
            fgColor = tokens.TextSecondary;
            fgPaint = paintMuted;
        }

        var txtLayout = GetCachedText(engine, label, 11f, FontWeight.Medium, MathF.Max(20f, maxW - 22f), 1, tabular: true);
        float pillW = MathF.Min(maxW, 18f + txtLayout.Width + 7f);
        float pillH = 20f;
        var pillRect = new Rect(x, cy - pillH * 0.5f, pillW, pillH);
        dc.FillRoundRect(new RoundRect(pillRect, 10f), bg);
        PaintClockMini(dc, fgColor, pillRect.X + 10f, cy);
        txtLayout.Paint(dc, new Point(pillRect.X + 17f, cy - txtLayout.Height * 0.5f), fgPaint);
    }

    private void PaintEmptyList(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        Rect bounds,
        Paint paintFg,
        Paint paintMuted)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y - 12f;

        // Circle-check emblem (cached static paths)
        dc.Save();
        dc.Translate(cx, cy - 34f);
        dc.StrokePath(s_emptyCirclePath, tokens.TextMuted, s_stroke15);
        dc.StrokePath(s_emptyCheckPath, tokens.TextMuted, s_stroke15);
        dc.Restore();

        bool hasSearch = !string.IsNullOrWhiteSpace(_searchQuery);
        bool hasFilter = !string.Equals(_activeFilter, "all", StringComparison.Ordinal);

        string title = hasSearch
            ? "No matches for \u201C" + _searchQuery.Trim() + "\u201D"
            : string.Equals(_activeQueue, "snoozed", StringComparison.Ordinal)
                ? "Nothing snoozed"
                : string.Equals(_activeQueue, "resolved", StringComparison.Ordinal)
                    ? "Nothing resolved yet"
                    : hasFilter
                        ? "Nothing here right now"
                        : "You're all caught up";

        string subtitle = hasSearch
            ? "Try a name, company or ticket number."
            : hasFilter
                ? "Switch back to all conversations."
                : "New conversations land here as they come in.";

        float maxW = MathF.Max(160f, bounds.Width - 40f);
        var titleLayout = GetCachedText(engine, title, 14f, FontWeight.Medium, maxW, 2, tabular: false);
        titleLayout.Paint(dc, new Point(cx - titleLayout.Width * 0.5f, cy - 12f), paintFg);

        var subLayout = GetCachedText(engine, subtitle, 12.5f, FontWeight.Normal, maxW, 2, tabular: false);
        subLayout.Paint(dc, new Point(cx - subLayout.Width * 0.5f, cy + titleLayout.Height - 6f), paintMuted);

        if (hasSearch || hasFilter)
        {
            var btnTxt = GetCachedText(engine, "Show all", 12.5f, FontWeight.Medium, 120f, 1, tabular: false);
            float bw = btnTxt.Width + 24f;
            float bh = 30f;
            var btnDraw = new Rect(cx - bw * 0.5f, cy + titleLayout.Height + subLayout.Height + 10f, bw, bh);
            _emptyResetBtnRect = new Rect(btnDraw.X - bounds.Left, btnDraw.Y - bounds.Top, bw, bh);
            _hasEmptyResetBtn = true;

            var rr = new RoundRect(btnDraw, 8f);
            dc.FillRoundRect(rr, _hoveredResetBtn ? tokens.SurfaceMuted : tokens.SurfaceRaised);
            dc.StrokeRoundRect(rr, tokens.BorderStrong, s_stroke1);
            btnTxt.Paint(dc, new Point(btnDraw.Center.X - btnTxt.Width * 0.5f, btnDraw.Center.Y - btnTxt.Height * 0.5f), paintFg);
        }
    }

    private void PaintMiniAvatar(
        DrawingContext dc,
        TextEngine engine,
        Dictionary<string, AvatarPalette> cache,
        string cacheKey,
        string name,
        float cx,
        float cy,
        float radius)
    {
        if (!cache.TryGetValue(cacheKey, out var pal))
        {
            pal = BuildAvatarPalette(name, _avatarPaletteDark);
            cache[cacheKey] = pal;
        }
        dc.FillCircle(new Point(cx, cy), radius, pal.Bg);
        float fontSize = radius >= 13f ? 10.5f : 8f;
        var initialsLayout = GetCachedText(engine, pal.Initials, fontSize, FontWeight.SemiBold, radius * 2f, 1, tabular: false);
        initialsLayout.Paint(dc, new Point(cx - initialsLayout.Width * 0.5f, cy - initialsLayout.Height * 0.5f), pal.FgPaint);
    }

    private static void PaintPriorityGlyph(DrawingContext dc, ArcDesignTokens tokens, Color urgentRose, string priority, float cx, float cy)
    {
        if (string.Equals(priority, "urgent", StringComparison.Ordinal))
        {
            dc.FillRoundRect(new RoundRect(new Rect(cx - 6f, cy - 6f, 12f, 12f), 3f), urgentRose);
            dc.DrawLine(new Point(cx, cy - 3.2f), new Point(cx, cy + 0.6f), tokens.Surface, s_stroke175);
            dc.FillCircle(new Point(cx, cy + 3.1f), 0.95f, tokens.Surface);
            return;
        }
        int bars = priority switch
        {
            "high" => 3,
            "normal" => 2,
            _ => 1,
        };
        Color active = tokens.TextSecondary;
        Color dim = ArcColor.WithOpacity(tokens.TextSecondary, 0.28);
        for (int i = 0; i < 3; i++)
        {
            float bh = 3.5f + i * 2.8f;
            float bx = cx - 5.2f + i * 3.9f;
            float by = cy + 5.2f - bh;
            dc.FillRoundRect(new RoundRect(new Rect(bx, by, 2.6f, bh), 1f), i < bars ? active : dim);
        }
    }

    private static void PaintChannelGlyph(DrawingContext dc, Color color, string channel, float cx, float cy)
    {
        switch (channel)
        {
            case "email":
            {
                var box = new RoundRect(new Rect(cx - 5.5f, cy - 4f, 11f, 8f), 1.5f);
                dc.StrokeRoundRect(box, color, s_stroke125);
                dc.Save();
                dc.Translate(cx, cy);
                dc.StrokePath(s_emailFlapPath, color, s_stroke125);
                dc.Restore();
                break;
            }
            case "chat":
            {
                dc.Save();
                dc.Translate(cx, cy);
                dc.StrokePath(s_chatBubblePath, color, s_stroke125);
                dc.Restore();
                dc.DrawLine(new Point(cx - 2.8f, cy + 3.8f), new Point(cx - 5.2f, cy + 5.2f), color, s_stroke125);
                break;
            }
            case "x":
            {
                dc.DrawLine(new Point(cx - 4f, cy - 4.2f), new Point(cx + 4f, cy + 4.2f), color, s_stroke15);
                dc.DrawLine(new Point(cx + 4f, cy - 4.2f), new Point(cx - 4f, cy + 4.2f), color, s_stroke125);
                break;
            }
            default: // github
            {
                dc.Save();
                dc.Translate(cx, cy);
                dc.StrokePath(s_githubCirclePath, color, s_stroke125);
                dc.Restore();
                dc.FillCircle(new Point(cx, cy + 0.8f), 2.1f, color);
                break;
            }
        }
    }

    private static void PaintClockMini(DrawingContext dc, Color color, float cx, float cy)
    {
        dc.Save();
        dc.Translate(cx, cy);
        dc.StrokePath(s_clockCirclePath, color, s_stroke125);
        dc.Restore();
        dc.DrawLine(new Point(cx, cy - 2.3f), new Point(cx, cy), color, s_stroke125);
        dc.DrawLine(new Point(cx, cy), new Point(cx + 2.2f, cy), color, s_stroke125);
    }

    private static void PaintCheckCircleMini(DrawingContext dc, Color color, float cx, float cy)
    {
        dc.Save();
        dc.Translate(cx, cy);
        dc.StrokePath(s_clockCirclePath, color, s_stroke125);
        dc.StrokePath(s_checkCircleTickPath, color, s_stroke125);
        dc.Restore();
    }

    // ----------------------------------------------------------------- Pointer, Wheel & Keyboard Handlers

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

        if (_hasEmptyResetBtn && _emptyResetBtnRect.Contains(pt))
        {
            _searchQuery = "";
            _activeFilter = "all";
            RecomputeVisible();
            EnsureValidActiveSelection();
            SnapActiveBand();
            BumpListHeader();
            BumpThread();
            BumpContext();
            InvalidateSurfaceLayout();
            return;
        }

        for (int i = 0; i < _rowHits.Count; i++)
        {
            var hit = _rowHits[i];
            if (!hit.RowRect.Contains(pt)) continue;

            // Clicking the left 34x34 checkbox/avatar hitbox toggles bulk selection
            if (hit.CheckRect.Contains(pt))
            {
                ToggleSelection(hit.ConversationId);
                return;
            }

            SelectConversation(hit.ConversationId, openNarrowThread: true);
            return;
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocal(e.Position, out var pt)) return;

        bool nextResetHover = _hasEmptyResetBtn && _emptyResetBtnRect.Contains(pt);
        string? nextRow = null;
        if (!nextResetHover)
        {
            for (int i = 0; i < _rowHits.Count; i++)
            {
                if (_rowHits[i].RowRect.Contains(pt))
                {
                    nextRow = _rowHits[i].ConversationId;
                    break;
                }
            }
        }

        if (!string.Equals(nextRow, _hoveredRowId, StringComparison.Ordinal) || nextResetHover != _hoveredResetBtn)
        {
            _hoveredRowId = nextRow;
            _hoveredResetBtn = nextResetHover;
            _surfaceRef.Current?.SetStyleOverride("cursor", (nextRow is not null || nextResetHover) ? "pointer" : "default");
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_hoveredRowId is null && !_hoveredResetBtn) return;
        _hoveredRowId = null;
        _hoveredResetBtn = false;
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");
        InvalidateSurfacePaint();
    }

    private void HandleWheel(WheelEvent e)
    {
        if (_maxScrollY <= 0.5f || MathF.Abs(e.DeltaY) < 0.1f) return;
        float next = Math.Clamp(_targetScrollY + e.DeltaY, 0f, _maxScrollY);
        if (MathF.Abs(next - _targetScrollY) > 0.1f)
        {
            _targetScrollY = next;
            if (EffectiveMotionLevel == ArcMotionLevel.Full)
            {
                EnsureLoop();
            }
            else
            {
                _scrollY = next;
                InvalidateSurfacePaint();
            }
            e.PreventDefault();
        }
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

        if (_shortcutsOpen)
        {
            if (e.Key == "Escape" || e.Key == "?")
            {
                e.PreventDefault();
                ToggleShortcutsModal(false);
            }
            return;
        }

        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) != 0)
        {
            return;
        }

        if (e.Key == "ArrowDown" || e.Key == "j" || e.Key == "J")
        {
            e.PreventDefault();
            StepConversation(1);
            return;
        }
        if (e.Key == "ArrowUp" || e.Key == "k" || e.Key == "K")
        {
            e.PreventDefault();
            StepConversation(-1);
            return;
        }
        if (e.Key == "?")
        {
            e.PreventDefault();
            ToggleShortcutsModal(true);
            return;
        }
        if (e.Key == "Escape")
        {
            if (_openMenu is not null || _workspaceMenuOpen)
            {
                e.PreventDefault();
                CloseMenus();
                return;
            }
            if (_selectedIds.Count > 0)
            {
                e.PreventDefault();
                ClearSelection();
                return;
            }
            if (_narrowThreadOpen)
            {
                e.PreventDefault();
                _narrowThreadOpen = false;
                BumpThread();
                return;
            }
            return;
        }

        var active = GetActiveConversation();
        if (active is null) return;

        var selectedVisible = GetVisibleSelectedIds();
        IReadOnlyList<string> targets = selectedVisible.Count > 0 ? selectedVisible : [active.Id];

        if (e.Key == "e" || e.Key == "E")
        {
            e.PreventDefault();
            if (string.Equals(active.Status, "open", StringComparison.Ordinal) || selectedVisible.Count > 0)
            {
                ResolveConversations(targets);
            }
            else
            {
                ReopenConversations(targets);
            }
        }
        else if ((e.Key == "h" || e.Key == "H") && string.Equals(active.Status, "open", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SnoozeConversations(targets, "tomorrow");
        }
        else if (e.Key == "a" || e.Key == "A")
        {
            e.PreventDefault();
            AssignConversations(targets, EffectiveAgentId);
        }
        else if (e.Key == "x" || e.Key == "X")
        {
            e.PreventDefault();
            ToggleSelection(active.Id);
        }
        else if (e.Key == "r" || e.Key == "R")
        {
            e.PreventDefault();
            if (IsNarrowSplitViewport()) _narrowThreadOpen = true;
            SetComposerMode("reply");
        }
        else if (e.Key == "n" || e.Key == "N")
        {
            e.PreventDefault();
            if (IsNarrowSplitViewport()) _narrowThreadOpen = true;
            SetComposerMode("note");
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _avatarPaletteValid = false;
        BumpSidebar();
        BumpThread();
        BumpContext();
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
        _customerAvatarPalettes.Clear();
        _agentAvatarPalettes.Clear();
        _urgentRoseColor = ResolveToneColor("rose", isDark);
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

    private static Color ResolveToneColor(string? tone, bool isDark) => tone switch
    {
        "teal" => isDark ? Oklch.ToColor(0.74, 0.13, 185) : Oklch.ToColor(0.54, 0.13, 185),
        "violet" => isDark ? Oklch.ToColor(0.73, 0.16, 290) : Oklch.ToColor(0.53, 0.17, 290),
        "sky" => isDark ? Oklch.ToColor(0.74, 0.14, 240) : Oklch.ToColor(0.54, 0.14, 240),
        "amber" => isDark ? Oklch.ToColor(0.78, 0.15, 76) : Oklch.ToColor(0.60, 0.15, 70),
        "rose" => isDark ? Oklch.ToColor(0.72, 0.18, 18) : Oklch.ToColor(0.56, 0.19, 18),
        "green" => isDark ? Oklch.ToColor(0.73, 0.15, 148) : Oklch.ToColor(0.53, 0.15, 148),
        _ => isDark ? Oklch.ToColor(0.70, 0.04, 240) : Oklch.ToColor(0.52, 0.04, 240),
    };

    private static string ResolveToneHex(string? tone, bool isDark)
        => Oklch.ToCssHex(ResolveToneColor(tone, isDark));

    private static string ResolveToneBgHex(string? tone, bool isDark)
    {
        var baseCol = ResolveToneColor(tone, isDark);
        var surface = ArcThemeManager.PeekTokens().Surface;
        return Oklch.ToCssHex(ArcColor.LerpOklab(surface, baseCol, isDark ? 0.18 : 0.12));
    }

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

    private static string BuildPreviewLine(InboxConversation c)
    {
        for (int i = c.Messages.Count - 1; i >= 0; i--)
        {
            var m = c.Messages[i];
            if (string.Equals(m.Kind, "event", StringComparison.Ordinal)) continue;
            string body = m.Body.Replace("\n", " ");
            return m.Kind switch
            {
                "agent" => "You: " + body,
                "note" => "Note: " + body,
                _ => body,
            };
        }
        return "";
    }

    private static string FormatSlaText(int minutes)
    {
        int abs = Math.Abs(minutes);
        string unit = abs < 60
            ? abs.ToString(CultureInfo.InvariantCulture) + "m"
            : ((int)Math.Round(abs / 60.0)).ToString(CultureInfo.InvariantCulture) + "h";
        return minutes < 0 ? "Overdue " + unit : "Reply in " + unit;
    }

    private static string PriorityLabel(string priority) => priority switch
    {
        "urgent" => "Urgent",
        "high" => "High",
        "normal" => "Normal",
        _ => "Low",
    };

    private static string ChannelLabel(string channel) => channel switch
    {
        "chat" => "Live chat",
        "x" => "X",
        "github" => "GitHub",
        _ => "Email",
    };

    private static SvgDocument ChannelIcon(string channel) => channel switch
    {
        "chat" => ArcIcons.MessageCircle,
        "x" => s_iconXBrand,
        "github" => s_iconGithub,
        _ => ArcIcons.Mail,
    };

    private static SvgDocument TagIcon(string tagId) => tagId switch
    {
        "bug" => ArcIcons.Bug,
        "billing" => ArcIcons.CreditCard,
        "feature" => ArcIcons.Lightbulb,
        "onboarding" => s_iconGraduationCap,
        "account" => ArcIcons.Key,
        _ => ArcIcons.Tag,
    };

    private static string SortLabel(string sortId) => sortId switch
    {
        "oldest" => "Waiting longest",
        "sla" => "Reply due first",
        _ => "Newest",
    };

    private static string FirstNameOf(string fullName)
    {
        int sp = fullName.IndexOf(' ');
        return sp > 0 ? fullName.Substring(0, sp) : fullName;
    }

    private static int FindConversationIndex(IReadOnlyList<InboxConversation> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private static SvgDocument ParseStrokeSvg(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");

    private static SvgDocument ParseFillSvg(string pathData, string viewBox)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"" + viewBox + "\" " +
            "fill=\"currentColor\"><path d=\"" + pathData + "\"/></svg>");

    // ----------------------------------------------------------------- Official 16-Conversation Fieldnote Dataset

    public static List<InboxConversation> CreateDefaultConversations() =>
    [
        new("4821", "emma", "CSV export times out on large projects", "email", "open", "urgent", ["bug"], "hannah", Unread: true, Age: 4, Time: "4m",
            Messages:
            [
                new("m1", "customer", "Hi team, exporting our interview repository to CSV has failed three times this morning. The progress bar reaches about 80% and then the page shows \"Something went wrong\". The project has roughly 62,000 highlights.\n\nWe present findings to our client at 3 PM today, so anything that gets us a file before then would be a huge help.", "9:14 AM"),
                new("m2", "event", "Assigned to Hannah Walsh", "9:16 AM"),
                new("m3", "note", "Reproduced on a 60k row copy. The export worker hits the 30 second limit. Linked fieldnote/app#2318, Mateo says a fix ships Monday.", "9:31 AM", "jordan"),
                new("m4", "customer", "Quick follow up: is there a way to split the export by tag in the meantime? Even two smaller files would work.", "11:38 AM"),
            ],
            SlaMinutes: 14,
            Issue: new("fieldnote/app", 2318, "Export job exceeds 30s on projects over 50k rows", "open")),

        new("4819", "marcus", "Charged twice for November", "email", "open", "high", ["billing"], null, Unread: true, Age: 12, Time: "12m",
            Messages:
            [
                new("m1", "customer", "Hello, our card statement shows two charges of $480.00 from Fieldnote on November 1. We only have one workspace. Could you refund the duplicate? Our finance team closes the month on Friday.", "11:30 AM"),
            ],
            SlaMinutes: 42),

        new("4818", "olivia", "SAML login loops back to the sign in page", "chat", "open", "high", ["bug", "account"], "jordan", Unread: false, Age: 26, Time: "26m",
            Messages:
            [
                new("m1", "customer", "Since this morning, people who sign in through Okta land back on the sign in page. Password sign in still works for admins.", "11:16 AM"),
                new("m2", "agent", "Thanks Olivia, I'm checking your SSO configuration now. Did anyone rotate the Okta signing certificate recently?", "11:19 AM", "jordan"),
                new("m3", "customer", "Possibly, our IT team did maintenance last night. I'll ask them.", "11:21 AM"),
            ],
            SlaMinutes: -6),

        new("4816", "ryan", "Adding 12 seats mid-cycle", "email", "open", "normal", ["billing"], "hannah", Unread: false, Age: 48, Time: "48m",
            Messages:
            [
                new("m1", "customer", "We're bringing on a new research pod next week. If we add 12 seats now, do we pay for the full month or only the remaining days?", "10:54 AM"),
                new("m2", "agent", "Hi Ryan, new seats are prorated to the day, so you'd pay for 21 days on the December 3 invoice. Want me to add them for you?", "11:02 AM", "hannah"),
                new("m3", "customer", "Perfect, yes please. Add them from Monday the 16th if that's possible.", "11:20 AM"),
            ]),

        new("4815", "chloe", "iOS app keeps signing me out", "x", "open", "normal", ["bug"], null, Unread: true, Age: 64, Time: "1h",
            Messages:
            [
                new("m1", "customer", "@fieldnote the iOS app signs me out every time I switch apps. On 4.12, iPhone 16. Lost a half written note twice today.", "10:38 AM"),
            ],
            SlaMinutes: 26),

        new("4812", "ava", "Shared tag libraries across projects", "chat", "open", "low", ["feature"], "mateo", Unread: false, Age: 95, Time: "2h",
            Messages:
            [
                new("m1", "customer", "Is there a way to reuse one tag set across all our projects? We recreate the same 40 tags for every new study.", "10:07 AM"),
                new("m2", "agent", "Not yet, but tag libraries are on the roadmap for early next year. I've added Marlow & Co to the request so you hear first.", "10:15 AM", "mateo"),
            ]),

        new("4810", "daniel", "Webhook signature mismatch after key rotation", "github", "open", "high", ["bug"], "hannah", Unread: false, Age: 130, Time: "2h",
            Messages:
            [
                new("m1", "customer", "After rotating our signing secret, every webhook fails verification with the new key. The old key still validates. Opened from fieldnote/sdk discussions.", "9:32 AM"),
                new("m2", "note", "Likely the 24 hour overlap window. Asked Mateo to confirm both keys sign during rotation.", "9:50 AM", "hannah"),
            ],
            SlaMinutes: 58),

        new("4809", "tyler", "Onboarding call for our research team", "email", "open", "normal", ["onboarding"], null, Unread: false, Age: 190, Time: "3h",
            Messages:
            [
                new("m1", "customer", "We started a Business trial on Monday with 12 researchers. Could someone walk us through tagging and synthesis boards next week? Tuesday or Wednesday afternoon works.", "8:32 AM"),
            ],
            SlaMinutes: 110),

        new("4807", "andre", "W-9 and updated invoice address", "email", "open", "low", ["billing"], "sofia", Unread: false, Age: 260, Time: "4h",
            Messages:
            [
                new("m1", "customer", "Our accounts payable team needs a current W-9, and invoices should go to 1200 Peachtree St NE, Suite 400 from December.", "7:22 AM"),
                new("m2", "agent", "Hi Andre, the W-9 is attached and the billing address is updated for the December 7 invoice.", "8:05 AM", "sofia"),
            ]),

        new("4806", "nathan", "Search misses text inside PDFs", "chat", "open", "normal", ["bug"], "jordan", Unread: true, Age: 330, Time: "5h",
            Messages:
            [
                new("m1", "customer", "Searching for a phrase I can see in an uploaded PDF returns nothing. Scanned and exported PDFs both seem affected.", "6:12 AM"),
            ],
            SlaMinutes: 85),

        new("4803", "diane", "Moving 40 people over from Notion", "email", "open", "normal", ["onboarding"], "hannah", Unread: false, Age: 1260, Time: "Yesterday",
            Messages:
            [
                new("m1", "customer", "We're consolidating on Fieldnote. What's the best way to import about 1,800 pages from Notion and keep the links between them?", "Yesterday, 2:40 PM"),
                new("m2", "agent", "Great to have you, Diane. The Notion importer keeps page links and databases. Start with one teamspace so you can check the result before moving everything.", "Yesterday, 3:12 PM", "hannah"),
            ]),

        new("4801", "jasmine", "Love the new highlights view", "x", "open", "low", ["feature"], null, Unread: false, Age: 1500, Time: "Yesterday",
            Messages:
            [
                new("m1", "customer", "@fieldnote the new highlights view is so good. Any chance of a keyboard shortcut to jump between speakers?", "Yesterday, 10:42 AM"),
            ]),

        new("4795", "ryan", "Quote for the annual plan", "email", "snoozed", "normal", ["billing"], "sofia", Unread: false, Age: 2900, Time: "Nov 10",
            Messages:
            [
                new("m1", "customer", "Could you send a quote for moving to annual billing with 30 seats? We'll review it with finance next week.", "Nov 10, 3:12 PM"),
                new("m2", "agent", "Here's the quote for 30 seats on annual billing, valid until November 30. I'll check back on Monday.", "Nov 10, 4:01 PM", "sofia"),
            ],
            SnoozedUntil: "Mon, Nov 16"),

        new("4790", "olivia", "SCIM provisioning beta", "email", "snoozed", "normal", ["account"], "mateo", Unread: false, Age: 4300, Time: "Nov 9",
            Messages:
            [
                new("m1", "customer", "We'd like to join the SCIM beta so Okta can deprovision leavers automatically.", "Nov 9, 1:20 PM"),
                new("m2", "agent", "You're on the list for the next beta cohort starting November 18. I'll follow up then.", "Nov 9, 2:02 PM", "mateo"),
            ],
            SnoozedUntil: "Wed, Nov 18"),

        new("4785", "ava", "Reset two-factor for a teammate", "chat", "resolved", "normal", ["account"], "jordan", Unread: false, Age: 1700, Time: "Yesterday",
            Messages:
            [
                new("m1", "customer", "One of our researchers lost her phone. Can you reset two-factor on her account?", "Yesterday, 9:02 AM"),
                new("m2", "agent", "Done. She'll be asked to set up two-factor again on her next sign in.", "Yesterday, 9:10 AM", "jordan"),
            ],
            ResolvedAt: "Yesterday"),

        new("4780", "daniel", "API rate limits for bulk import", "github", "resolved", "low", ["feature"], "mateo", Unread: false, Age: 3400, Time: "Nov 10",
            Messages:
            [
                new("m1", "customer", "We hit 429s importing 20k notes through the API. Is there a bulk endpoint?", "Nov 10, 8:40 AM"),
                new("m2", "agent", "Use POST /v2/notes/batch with up to 500 notes per request. It has its own limit of 60 requests a minute.", "Nov 10, 9:22 AM", "mateo"),
            ],
            ResolvedAt: "Nov 10"),
    ];

    // ----------------------------------------------------------------- Internal Types

    private readonly record struct TextCacheKey(
        string Text,
        int SizeTenths,
        FontWeight Weight,
        int MaxWidthPx,
        int MaxLines,
        bool Tabular,
        int LineHeightHundredths);

    private readonly record struct AvatarPalette(string Initials, Color Bg, Paint FgPaint);
    private readonly record struct RowHit(string ConversationId, Rect RowRect, Rect CheckRect);

    private sealed class ToastState(int id, string text, List<InboxConversation> snapshot, string? previousActiveId)
    {
        public int Id { get; } = id;
        public string Text { get; } = text;
        public List<InboxConversation> Snapshot { get; } = snapshot;
        public string? PreviousActiveId { get; } = previousActiveId;
    }

    // ----------------------------------------------------------------- Isolated Leaf Components (0 Root Rebuilds!)

    /// <summary>Left navigation sidebar: Workspace switcher, Queues, Team load bars, Availability switch, Account footer.</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public InboxTriage Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

            if (o._sidebarCollapsedDesktop && !o._sidebarOpenNarrow)
            {
                return new Div { Class = "hidden" };
            }

            bool isSales = string.Equals(o._workspaceId, "sales", StringComparison.Ordinal);
            bool hideSections = o._signedOut || isSales;
            string agentId = o.EffectiveAgentId;
            var agents = o.Agents ?? DefaultAgents;
            o._agentById.TryGetValue(agentId, out var currentAgent);

            // Workspace header + switcher
            string markBg = ResolveToneHex(isSales ? "amber" : "rose", isDark);
            var wsTrigger = new UIButton
            {
                Class = "flex w-full items-center gap-2.5 rounded-[10px] px-2 py-1.5 text-left hover:bg-surface-muted/80 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    o._workspaceMenuOpen = !o._workspaceMenuOpen;
                    o.BumpSidebar();
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] text-[12px] font-semibold text-white",
                        Style = "background-color: " + markBg + ";",
                        Children = [new UIText(o.Title.Length > 0 ? o.Title.Substring(0, 1).ToUpperInvariant() : "F")],
                    },
                    new Div
                    {
                        Class = "flex flex-1 flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-semibold text-foreground truncate", Children = [new UIText(isSales ? o.Title + " sales" : o.Title + " support")] },
                            new Span { Class = "text-[11px] text-muted truncate tabular-nums", Children = [new UIText(isSales ? "Starter plan, 2 agents" : "Business plan, " + agents.Count.ToString(CultureInfo.InvariantCulture) + " agents")] },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 text-muted shrink-0"),
                ],
            };
            wsTrigger.Attributes["type"] = "button";
            wsTrigger.Attributes["data-slot"] = "arc-inbox-workspace-switcher";

            var wsHeaderChildren = new NodeList { wsTrigger };
            if (o._workspaceMenuOpen)
            {
                var supportOpt = BuildWorkspaceOption(o.Title + " support", "Business plan, " + agents.Count.ToString(CultureInfo.InvariantCulture) + " agents", !isSales, ResolveToneHex("rose", isDark), () => o.SetWorkspace("support"));
                var salesOpt = BuildWorkspaceOption(o.Title + " sales", "Starter plan, 2 agents", isSales, ResolveToneHex("amber", isDark), () => o.SetWorkspace("sales"));
                var wsMenu = new Div
                {
                    Class = "mt-1 flex flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children = [supportOpt, salesOpt],
                };
                wsMenu.Attributes["data-slot"] = "arc-inbox-workspace-menu";
                wsHeaderChildren.Add(wsMenu);
            }

            var wsHeader = new Div
            {
                Class = "shrink-0 border-b border-border-subtle px-2.5 py-2",
                Children = wsHeaderChildren,
            };

            // Primary Queues
            int openAll = o.CountOpen(_ => true);
            int openMine = o.CountOpen(c => string.Equals(c.AssigneeId, agentId, StringComparison.Ordinal));
            int openUnassigned = o.CountOpen(c => string.IsNullOrEmpty(c.AssigneeId));
            int snoozedCount = o.CountStatus("snoozed");

            var queues = new (string Id, string Label, SvgDocument Icon, int? Count)[]
            {
                ("inbox", "Inbox", ArcIcons.Inbox, openAll > 0 ? openAll : null),
                ("mine", "Assigned to me", ArcIcons.User, openMine > 0 ? openMine : null),
                ("unassigned", "Unassigned", s_iconCircleDashed, openUnassigned > 0 ? openUnassigned : null),
                ("snoozed", "Snoozed", ArcIcons.Clock3, snoozedCount > 0 ? snoozedCount : null),
                ("resolved", "Resolved", ArcIcons.CircleCheck, null),
            };

            var navNodes = new NodeList(queues.Length);
            for (int i = 0; i < queues.Length; i++)
            {
                var q = queues[i];
                bool active = !hideSections && string.Equals(o._activeQueue, q.Id, StringComparison.Ordinal);
                string qid = q.Id;
                navNodes.Add(BuildQueueRow(qid, q.Label, q.Icon, q.Count, active, () => o.SelectQueue(qid)));
            }

            var bodyChildren = new NodeList
            {
                new Div { Class = "flex flex-col gap-0.5", Children = navNodes },
            };

            // Team Section with live load bars (Jordan, Mateo, Sofia)
            if (!hideSections)
            {
                var teamNodes = new NodeList();
                for (int i = 0; i < agents.Count; i++)
                {
                    var ag = agents[i];
                    if (string.Equals(ag.Id, agentId, StringComparison.Ordinal)) continue;
                    string aid = ag.Id;
                    int openForAgent = o.CountOpen(c => string.Equals(c.AssigneeId, aid, StringComparison.Ordinal));
                    bool active = string.Equals(o._activeQueue, "agent-" + aid, StringComparison.Ordinal);
                    bool away = !string.IsNullOrEmpty(ag.Away);
                    double loadFrac = Math.Clamp(openForAgent / 6.0, 0.0, 1.0);
                    int loadPct = (int)Math.Round(loadFrac * 100.0);

                    Node middle;
                    if (away)
                    {
                        middle = new Span { Class = "text-[11px] text-muted whitespace-nowrap shrink-0", Children = [new UIText(ag.Away!)] };
                    }
                    else
                    {
                        middle = new Div
                        {
                            Class = "relative h-1 w-9 shrink-0 overflow-hidden rounded-pill bg-foreground/10",
                            Children =
                            [
                                new Div
                                {
                                    Class = openForAgent >= 6 ? "h-full rounded-pill bg-warning" : "h-full rounded-pill bg-secondary",
                                    Style = "width: " + loadPct.ToString(CultureInfo.InvariantCulture) + "%;",
                                },
                            ],
                        };
                    }

                    var row = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "flex h-8 w-full min-w-0 items-center gap-2 rounded-[8px] px-2 text-xs text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            active ? "bg-surface-muted text-foreground font-medium" : "text-secondary hover:bg-surface-muted/70 hover:text-foreground"),
                        OnClick = _ => o.SelectQueue("agent-" + aid),
                        Children =
                        [
                            new Avatar
                            {
                                Name = ag.Name,
                                Size = ControlSize.Small,
                                Class = away ? "size-5 text-[9px] opacity-55" : "size-5 text-[9px]",
                            },
                            new Span { Class = "flex-1 truncate min-w-0", Children = [new UIText(FirstNameOf(ag.Name))] },
                            middle,
                            new Span
                            {
                                Class = active ? "w-4 shrink-0 text-right text-[11px] text-secondary tabular-nums" : "w-4 shrink-0 text-right text-[11px] text-muted tabular-nums",
                                Children = [new UIText(openForAgent.ToString(CultureInfo.InvariantCulture))],
                            },
                        ],
                    };
                    row.Attributes["type"] = "button";
                    row.Attributes["data-slot"] = "arc-inbox-team-" + aid;
                    if (active) row.Attributes["aria-current"] = "true";
                    teamNodes.Add(row);
                }

                if (teamNodes.Count > 0)
                {
                    bodyChildren.Add(new Div
                    {
                        Class = "flex flex-col gap-1 pt-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 px-2 pb-0.5 text-[11px] font-medium text-muted",
                                Children = [BlockParts.Glyph(ArcIcons.Users, "size-3"), new UIText("Team")],
                            },
                            new Div { Class = "flex flex-col gap-0.5", Children = teamNodes },
                        ],
                    });
                }
            }

            var navScroll = new Div
            {
                Class = "flex flex-1 flex-col gap-2 overflow-y-auto px-2 py-2.5 min-h-0",
                Children = bodyChildren,
            };

            // Availability + Account Footer
            var footerChildren = new NodeList();
            if (!hideSections)
            {
                var availRow = new Div
                {
                    Class = "flex items-center justify-between gap-2 border-t border-border-subtle px-2.5 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(o._available ? "Available" : "Away")] },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(o._available ? "New conversations reach you" : "Nothing new is assigned")] },
                            ],
                        },
                        new Switch
                        {
                            Checked = o._available,
                            OnCheckedChange = v => o.SetAvailable(v),
                            Rest = new AttributeDictionary { ["aria-label"] = "Available for new conversations" },
                        },
                    ],
                };
                availRow.Attributes["data-slot"] = "arc-inbox-availability";
                footerChildren.Add(availRow);
            }

            if (currentAgent is not null)
            {
                var signOutBtn = new UIButton
                {
                    Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-danger cursor-pointer",
                    OnClick = _ => o.SetSignedOut(!o._signedOut),
                    Children = [BlockParts.Glyph(ArcIcons.LogOut, "size-3.5")],
                };
                signOutBtn.Attributes["type"] = "button";
                signOutBtn.Attributes["aria-label"] = o._signedOut ? "Sign back in" : "Sign out";
                signOutBtn.Attributes["data-slot"] = "arc-inbox-signout-btn";

                footerChildren.Add(new Div
                {
                    Class = "flex items-center gap-2 border-t border-border-subtle px-2.5 py-2",
                    Children =
                    [
                        new Avatar { Name = currentAgent.Name, Size = ControlSize.Small, Class = "size-7 text-[10px]" },
                        new Div
                        {
                            Class = "flex flex-1 flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(currentAgent.Name)] },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(currentAgent.Role)] },
                            ],
                        },
                        signOutBtn,
                    ],
                });
            }

            var footer = new Div { Class = "shrink-0", Children = footerChildren };

            string asideClass = o._sidebarOpenNarrow
                ? "absolute top-0 left-0 bottom-0 z-30 flex w-[216px] max-w-[85%] shrink-0 flex-col border-r border-border bg-surface shadow-floating min-w-0 overflow-hidden"
                : "hidden @[920px]:flex! w-[216px] shrink-0 flex-col border-r border-border-subtle bg-surface-muted/35 min-w-0 overflow-hidden";

            var aside = new Div
            {
                Class = asideClass,
                Children = [wsHeader, navScroll, footer],
            };
            aside.Attributes["data-slot"] = "arc-inbox-sidebar";
            if (o._sidebarOpenNarrow)
            {
                var scrim = new Div
                {
                    Class = "absolute inset-0 z-20 bg-scrim/25 @[920px]:hidden!",
                    OnClick = _ =>
                    {
                        o._sidebarOpenNarrow = false;
                        o.BumpSidebar();
                    },
                };
                return new Fragment { Children = [scrim, aside] };
            }
            return aside;
        }

        private static UIButton BuildWorkspaceOption(string name, string detail, bool selected, string dotHex, Action onClick)
        {
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full items-center gap-2 rounded-[8px] px-2 py-1.5 text-left cursor-pointer",
                    selected ? "bg-surface-muted text-foreground" : "text-secondary hover:bg-surface-muted/60 hover:text-foreground"),
                OnClick = _ => onClick(),
                Children =
                [
                    new Span { Class = "inline-block size-2.5 shrink-0 rounded-pill", Style = "background-color: " + dotHex + ";" },
                    new Div
                    {
                        Class = "flex flex-1 flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(name)] },
                            new Span { Class = "text-[10.5px] text-muted truncate", Children = [new UIText(detail)] },
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            return btn;
        }

        private static UIButton BuildQueueRow(string id, string label, SvgDocument icon, int? count, bool active, Action onClick)
        {
            var children = new NodeList(3)
            {
                BlockParts.Glyph(icon, "size-3.5 shrink-0"),
                new Span { Class = "flex-1 truncate text-left", Children = [new UIText(label)] },
            };
            if (count.HasValue)
            {
                children.Add(new Span
                {
                    Class = active ? "text-[11px] font-medium text-foreground tabular-nums" : "text-[11px] text-muted tabular-nums",
                    Children = [new UIText(count.Value.ToString(CultureInfo.InvariantCulture))],
                });
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex h-8 w-full items-center gap-2.5 rounded-[8px] px-2 text-[13px] cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "bg-surface-muted text-foreground font-medium" : "text-secondary hover:bg-surface-muted/70 hover:text-foreground"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-inbox-queue-" + id;
            if (active) btn.Attributes["aria-current"] = "true";
            return btn;
        }
    }

    /// <summary>Queue pane top toolbar: Search + Sort menu, OR Bulk Selection toolbar when rows are checked.</summary>
    private sealed partial class ListToolbarLeaf : Component
    {
        public InboxTriage Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            var selected = o.GetVisibleSelectedIds();

            if (selected.Count > 0)
            {
                bool allSelected = selected.Count == o._visibleConversations.Count && o._visibleConversations.Count > 0;
                var bulkActions = new NodeList();

                var assignBtn = BuildIconBtn(s_iconUserCheck, "Assign to me", "arc-inbox-bulk-assign", () =>
                {
                    o.AssignConversations(selected, o.EffectiveAgentId);
                    o.ClearSelection();
                });
                bulkActions.Add(assignBtn);

                if (!string.Equals(o._activeQueue, "snoozed", StringComparison.Ordinal)
                    && !string.Equals(o._activeQueue, "resolved", StringComparison.Ordinal))
                {
                    bulkActions.Add(BuildIconBtn(ArcIcons.Clock3, "Snooze until tomorrow", "arc-inbox-bulk-snooze", () =>
                    {
                        o.SnoozeConversations(selected, "tomorrow");
                        o.ClearSelection();
                    }));
                }

                if (string.Equals(o._activeQueue, "resolved", StringComparison.Ordinal))
                {
                    bulkActions.Add(BuildIconBtn(ArcIcons.Inbox, "Reopen", "arc-inbox-bulk-reopen", () =>
                    {
                        o.ReopenConversations(selected);
                        o.ClearSelection();
                    }));
                }
                else
                {
                    bulkActions.Add(BuildIconBtn(ArcIcons.Check, "Resolve", "arc-inbox-bulk-resolve", () =>
                    {
                        o.ResolveConversations(selected);
                        o.ClearSelection();
                    }));
                }

                bulkActions.Add(BuildIconBtn(ArcIcons.X, "Clear selection", "arc-inbox-bulk-clear", () => o.ClearSelection()));

                var bulkBar = new Div
                {
                    Class = "flex h-[52px] shrink-0 items-center gap-2 border-b border-border-subtle px-3 bg-accent-subtle/20",
                    Children =
                    [
                        new Checkbox
                        {
                            Checked = allSelected,
                            Indeterminate = !allSelected,
                            OnCheckedChange = _ => o.SelectAllVisible(),
                            Rest = new AttributeDictionary { ["aria-label"] = allSelected ? "Clear selection" : "Select all" },
                        },
                        new Span
                        {
                            Class = "text-xs font-medium text-foreground tabular-nums whitespace-nowrap",
                            Children = [new UIText(selected.Count.ToString(CultureInfo.InvariantCulture) + " selected")],
                        },
                        new Div { Class = "ml-auto flex items-center gap-0.5", Children = bulkActions },
                    ],
                };
                bulkBar.Attributes["data-slot"] = "arc-inbox-bulk-bar";
                return bulkBar;
            }

            // Normal Search + Sort bar
            Node? clearSearchBtn = !string.IsNullOrEmpty(o._searchQuery)
                ? BuildMiniClear(() => o.SetSearchQuery(""))
                : null;

            var searchInput = new Input
            {
                Value = o._searchQuery,
                ValueChanged = v => o.SetSearchQuery(v),
                Placeholder = "Search",
                Size = ControlSize.Small,
                Leading = BlockParts.Glyph(ArcIcons.Search, "size-3.5 text-muted"),
                Trailing = clearSearchBtn,
                Class = "flex-1 min-w-0",
            };

            bool sortOpen = string.Equals(o._openMenu, "sort", StringComparison.Ordinal);
            var sortTrigger = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] border px-2.5 text-xs font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    sortOpen ? "border-border-strong bg-surface-muted text-foreground" : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => o.ToggleMenu("sort"),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ArrowUpDown, "size-3.5"),
                    new Span { Class = "truncate max-w-[92px]", Children = [new UIText(SortLabel(o._sortBy))] },
                ],
            };
            sortTrigger.Attributes["type"] = "button";
            sortTrigger.Attributes["data-slot"] = "arc-inbox-sort-trigger";

            var barChildren = new NodeList
            {
                new Div
                {
                    Class = "flex h-[52px] items-center gap-2 px-3 min-w-0 overflow-hidden",
                    Children = [searchInput, sortTrigger],
                },
            };

            if (sortOpen)
            {
                var optNodes = new NodeList(s_sortOptions.Length);
                for (int i = 0; i < s_sortOptions.Length; i++)
                {
                    string sid = s_sortOptions[i].Id;
                    string sLabel = s_sortOptions[i].Label;
                    bool active = string.Equals(o._sortBy, sid, StringComparison.Ordinal);
                    var opt = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium cursor-pointer",
                            active ? "border-foreground bg-foreground text-background" : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                        OnClick = _ => o.SetSort(sid),
                        Children = [new UIText(sLabel)],
                    };
                    opt.Attributes["type"] = "button";
                    opt.Attributes["data-slot"] = "arc-inbox-sort-" + sid;
                    optNodes.Add(opt);
                }

                var tray = new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle bg-surface-muted/40 px-3 py-2",
                    Children = optNodes,
                };
                tray.Attributes["data-slot"] = "arc-inbox-sort-menu";
                barChildren.Add(tray);
            }

            var wrapper = new Div
            {
                Class = "shrink-0 border-b border-border-subtle bg-surface",
                Children = barChildren,
            };
            wrapper.Attributes["data-slot"] = "arc-inbox-list-toolbar";
            return wrapper;
        }

        private static UIButton BuildMiniClear(Action onClear)
        {
            var btn = new UIButton
            {
                Class = "inline-flex size-5 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => onClear(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = "Clear search";
            btn.Attributes["data-slot"] = "arc-inbox-search-clear";
            return btn;
        }

        private static UIButton BuildIconBtn(SvgDocument icon, string label, string slot, Action onClick)
        {
            var btn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => onClick(),
                Children = [BlockParts.Glyph(icon, "size-4")],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = label;
            btn.Attributes["data-slot"] = slot;
            return btn;
        }
    }

    /// <summary>Queue pane 3-way filter bar: All / Unread / Due soon with live tabular counts.</summary>
    private sealed partial class ListFilterLeaf : Component
    {
        public InboxTriage Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            var queueList = o._queueConversations;
            int allCount = queueList.Count;
            int unreadCount = 0;
            int riskCount = 0;
            for (int i = 0; i < queueList.Count; i++)
            {
                if (queueList[i].Unread) unreadCount++;
                if (queueList[i].SlaMinutes is { } sla && sla < 30) riskCount++;
            }

            var tabs = new (string Id, string Label, int Count)[]
            {
                ("all", "All", allCount),
                ("unread", "Unread", unreadCount),
                ("risk", "Due soon", riskCount),
            };

            var items = new NodeList(3);
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                string tid = tab.Id;
                bool active = string.Equals(o._activeFilter, tid, StringComparison.Ordinal);
                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex flex-1 min-w-0 h-7 items-center justify-center gap-1 rounded-[8px] px-1.5 text-xs font-medium cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring overflow-hidden",
                        active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                    OnClick = _ => o.SetFilter(tid),
                    Children =
                    [
                        new Span { Class = "truncate", Children = [new UIText(tab.Label)] },
                        new Span { Class = "text-[11px] text-muted tabular-nums shrink-0", Children = [new UIText(tab.Count.ToString(CultureInfo.InvariantCulture))] },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-inbox-filter-" + tid;
                btn.Attributes["aria-pressed"] = active ? "true" : "false";
                items.Add(btn);
            }

            var strip = new Div
            {
                Class = "shrink-0 px-3 pt-2.5 pb-1.5 bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center gap-1 rounded-[10px] bg-surface-muted p-0.5",
                        Children = items,
                    },
                ],
            };
            strip.Attributes["data-slot"] = "arc-inbox-filters";
            return strip;
        }
    }

    /// <summary>Center thread detail pane: toolbar, subject header, messages timeline, and reply/note composer.</summary>
    private sealed partial class ThreadDetailLeaf : Component
    {
        public InboxTriage Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            var conv = o.GetActiveConversation();
            InboxCustomer? cust = conv is not null && o._customerById.TryGetValue(conv.CustomerId, out var cFound) ? cFound : null;

            string paneClass = o._narrowThreadOpen
                ? "absolute inset-0 z-10 flex min-w-0 min-h-0 flex-col bg-surface overflow-hidden"
                : "hidden @[700px]:flex! flex-1 min-w-0 min-h-0 flex-col bg-surface overflow-hidden";

            if (conv is null || cust is null)
            {
                var empty = new Div
                {
                    Class = paneClass + " items-center justify-center p-8 text-center gap-1.5",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Inbox, "size-5 text-muted"),
                        new Span { Class = "text-sm font-medium text-foreground mt-1", Children = [new UIText("No conversation open")] },
                        new Span { Class = "text-xs text-muted", Children = [new UIText("Pick one from the list to read and reply.")] },
                    ],
                };
                empty.Attributes["data-slot"] = "arc-inbox-thread";
                return empty;
            }

            string convId = conv.Id;
            int visIdx = FindConversationIndex(o._visibleConversations, convId);
            int visTotal = o._visibleConversations.Count;
            string agentId = o.EffectiveAgentId;
            var agents = o.Agents ?? DefaultAgents;
            InboxAgent? assignee = !string.IsNullOrEmpty(conv.AssigneeId) && o._agentById.TryGetValue(conv.AssigneeId, out var ag) ? ag : null;

            // ---- Top Thread Toolbar ----
            var backBtn = new UIButton
            {
                Class = o._narrowThreadOpen
                    ? "inline-flex size-8 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer"
                    : "hidden",
                OnClick = _ =>
                {
                    o._narrowThreadOpen = false;
                    o.BumpThread();
                },
                Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-4")],
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["aria-label"] = "Back to conversations";
            backBtn.Attributes["data-slot"] = "arc-inbox-back-btn";

            var prevBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                Disabled = visIdx <= 0,
                OnClick = _ => o.StepConversation(-1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronUp, "size-4")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["aria-label"] = "Previous conversation";
            prevBtn.Attributes["data-slot"] = "arc-inbox-prev-btn";

            var nextBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                Disabled = visIdx < 0 || visIdx >= visTotal - 1,
                OnClick = _ => o.StepConversation(1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronDown, "size-4")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["aria-label"] = "Next conversation";
            nextBtn.Attributes["data-slot"] = "arc-inbox-next-btn";

            bool assignOpen = string.Equals(o._openMenu, "assign", StringComparison.Ordinal);
            string assignLabel = assignee is null
                ? "Assign"
                : string.Equals(assignee.Id, agentId, StringComparison.Ordinal) ? "You" : FirstNameOf(assignee.Name);
            var assignTrigger = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] border px-2 text-xs font-medium cursor-pointer",
                    assignOpen ? "border-border-strong bg-surface-muted text-foreground" : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => o.ToggleMenu("assign"),
                Children =
                [
                    assignee is not null
                        ? new Avatar { Name = assignee.Name, Size = ControlSize.Small, Class = "size-[18px] text-[8px] shrink-0" }
                        : BlockParts.Glyph(s_iconCircleDashed, "size-3.5 shrink-0"),
                    new Span { Class = "whitespace-nowrap", Children = [new UIText(assignLabel)] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3 text-muted shrink-0"),
                ],
            };
            assignTrigger.Attributes["type"] = "button";
            assignTrigger.Attributes["data-slot"] = "arc-inbox-assign-btn";

            var actionNodes = new NodeList { assignTrigger };

            bool snoozeOpen = string.Equals(o._openMenu, "snooze", StringComparison.Ordinal);
            if (string.Equals(conv.Status, "open", StringComparison.Ordinal))
            {
                var snoozeTrigger = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] border px-2 text-xs font-medium cursor-pointer",
                        snoozeOpen ? "border-border-strong bg-surface-muted text-foreground" : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => o.ToggleMenu("snooze"),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Clock3, "size-3.5 shrink-0"),
                        new Span { Class = "whitespace-nowrap", Children = [new UIText("Snooze")] },
                    ],
                };
                snoozeTrigger.Attributes["type"] = "button";
                snoozeTrigger.Attributes["data-slot"] = "arc-inbox-snooze-btn";
                actionNodes.Add(snoozeTrigger);

                var resolveBtn = new UIButton
                {
                    Class = "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] bg-foreground px-2.5 text-xs font-medium text-background hover:opacity-90 cursor-pointer",
                    OnClick = _ => o.ResolveConversations([convId]),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0"),
                        new Span { Class = "whitespace-nowrap", Children = [new UIText("Resolve")] },
                    ],
                };
                resolveBtn.Attributes["type"] = "button";
                resolveBtn.Attributes["data-slot"] = "arc-inbox-resolve-btn";
                actionNodes.Add(resolveBtn);
            }
            else
            {
                var reopenBtn = new UIButton
                {
                    Class = "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => o.ReopenConversations([convId]),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Inbox, "size-3.5 shrink-0"),
                        new Span { Class = "whitespace-nowrap", Children = [new UIText("Reopen")] },
                    ],
                };
                reopenBtn.Attributes["type"] = "button";
                reopenBtn.Attributes["data-slot"] = "arc-inbox-reopen-btn";
                actionNodes.Add(reopenBtn);
            }

            var toolbarRows = new NodeList
            {
                new Div
                {
                    Class = "flex h-[52px] items-center justify-between gap-2 px-3 min-w-0 overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1 min-w-0 shrink-0",
                            Children =
                            [
                                backBtn,
                                prevBtn,
                                nextBtn,
                                new Span
                                {
                                    Class = "hidden @[1320px]:inline! ml-1 text-xs text-muted tabular-nums whitespace-nowrap",
                                    Children = [new UIText(string.Concat((visIdx + 1).ToString(CultureInfo.InvariantCulture), " of ", visTotal.ToString(CultureInfo.InvariantCulture)))],
                                },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5 min-w-0 shrink-0", Children = actionNodes },
                    ],
                },
            };

            if (assignOpen)
            {
                var pills = new NodeList();
                for (int i = 0; i < agents.Count; i++)
                {
                    var agOpt = agents[i];
                    string aid = agOpt.Id;
                    bool isCur = string.Equals(conv.AssigneeId, aid, StringComparison.Ordinal);
                    string lbl = string.Equals(aid, agentId, StringComparison.Ordinal) ? agOpt.Name + " (you)" : agOpt.Name;
                    var btn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium cursor-pointer",
                            isCur ? "border-foreground bg-foreground text-background" : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                        OnClick = _ => o.AssignConversations([convId], aid),
                        Children = [new UIText(lbl)],
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["data-slot"] = "arc-inbox-assign-opt-" + aid;
                    pills.Add(btn);
                }
                if (!string.IsNullOrEmpty(conv.AssigneeId))
                {
                    var unassign = new UIButton
                    {
                        Class = "inline-flex h-7 items-center gap-1.5 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => o.AssignConversations([convId], null),
                        Children = [new UIText("Unassign")],
                    };
                    unassign.Attributes["type"] = "button";
                    unassign.Attributes["data-slot"] = "arc-inbox-assign-opt-none";
                    pills.Add(unassign);
                }
                var tray = new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle bg-surface-muted/40 px-4 py-2",
                    Children = pills,
                };
                tray.Attributes["data-slot"] = "arc-inbox-assign-menu";
                toolbarRows.Add(tray);
            }
            else if (snoozeOpen)
            {
                var pills = new NodeList(DefaultSnoozeOptions.Count);
                for (int i = 0; i < DefaultSnoozeOptions.Count; i++)
                {
                    var opt = DefaultSnoozeOptions[i];
                    string oid = opt.Id;
                    string txt = string.Equals(oid, "reply", StringComparison.Ordinal) ? opt.Label : opt.Label + ", " + opt.Detail;
                    var btn = new UIButton
                    {
                        Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => o.SnoozeConversations([convId], oid),
                        Children = [new UIText(txt)],
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["data-slot"] = "arc-inbox-snooze-opt-" + oid;
                    pills.Add(btn);
                }
                var tray = new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle bg-surface-muted/40 px-4 py-2",
                    Children = pills,
                };
                tray.Attributes["data-slot"] = "arc-inbox-snooze-menu";
                toolbarRows.Add(tray);
            }

            var toolbar = new Div
            {
                Class = "shrink-0 border-b border-border-subtle bg-surface",
                Children = toolbarRows,
            };

            // ---- Subject & Metadata Header ----
            var metaItems = new NodeList
            {
                new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText("#" + conv.Id)] },
                new Span
                {
                    Class = "inline-flex items-center gap-1.5 text-xs text-muted",
                    Children = [BlockParts.Glyph(ChannelIcon(conv.Channel), "size-3.5"), new UIText(ChannelLabel(conv.Channel))],
                },
                new Span
                {
                    Class = string.Equals(conv.Priority, "urgent", StringComparison.Ordinal)
                        ? "inline-flex items-center gap-1.5 text-xs font-medium text-danger"
                        : "inline-flex items-center gap-1.5 text-xs text-muted",
                    Children = [new UIText(PriorityLabel(conv.Priority))],
                },
            };

            if (string.Equals(conv.Status, "open", StringComparison.Ordinal) && conv.SlaMinutes is { } sla)
            {
                BadgeVariant bv = sla < 0 ? BadgeVariant.Danger : sla < 30 ? BadgeVariant.Warning : BadgeVariant.Default;
                metaItems.Add(new Badge
                {
                    Variant = bv,
                    Children = [BlockParts.Glyph(ArcIcons.Clock3, "size-3"), new UIText(FormatSlaText(sla))],
                });
            }
            else if (string.Equals(conv.Status, "snoozed", StringComparison.Ordinal))
            {
                string until = string.Equals(conv.SnoozedUntil, "Reply", StringComparison.Ordinal) ? "they reply" : (conv.SnoozedUntil ?? "tomorrow");
                metaItems.Add(new Badge
                {
                    Variant = BadgeVariant.Default,
                    Children = [BlockParts.Glyph(ArcIcons.Clock3, "size-3"), new UIText("Snoozed until " + until)],
                });
            }
            else if (string.Equals(conv.Status, "resolved", StringComparison.Ordinal))
            {
                metaItems.Add(new Badge
                {
                    Variant = BadgeVariant.Success,
                    Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-3"), new UIText("Resolved")],
                });
            }

            var subjectHeader = new Div
            {
                Class = "flex flex-col gap-2 px-6 pt-5 pb-2",
                Children =
                [
                    new Div { Class = "text-[17px] font-semibold tracking-tight text-foreground leading-snug", Children = [new UIText(conv.Subject)] },
                    new Div { Class = "flex flex-wrap items-center gap-x-3.5 gap-y-1.5", Children = metaItems },
                ],
            };

            // ---- Messages Timeline ----
            var msgNodes = new NodeList(conv.Messages.Count);
            for (int i = 0; i < conv.Messages.Count; i++)
            {
                var m = conv.Messages[i];
                if (string.Equals(m.Kind, "event", StringComparison.Ordinal))
                {
                    msgNodes.Add(new Div
                    {
                        Class = "flex items-center gap-2.5 px-2 py-2 text-xs text-muted",
                        Children =
                        [
                            new Div { Class = "h-px flex-1 bg-border-subtle" },
                            new Span { Children = [new UIText(m.Body)] },
                            new Span { Class = "tabular-nums opacity-75", Children = [new UIText(m.Time)] },
                            new Div { Class = "h-px flex-1 bg-border-subtle" },
                        ],
                    });
                    continue;
                }

                bool isCustomer = string.Equals(m.Kind, "customer", StringComparison.Ordinal);
                bool isNote = string.Equals(m.Kind, "note", StringComparison.Ordinal);
                InboxAgent? author = !string.IsNullOrEmpty(m.AuthorId) && o._agentById.TryGetValue(m.AuthorId, out var au) ? au : null;
                string senderName = isCustomer ? cust.Name : (author?.Name ?? "Agent");

                Node subline = isNote
                    ? new Span
                    {
                        Class = "inline-flex items-center gap-1 text-xs font-medium text-warning",
                        Children = [BlockParts.Glyph(s_iconStickyNote, "size-3"), new UIText("Internal note")],
                    }
                    : new Span
                    {
                        Class = "text-xs text-muted truncate",
                        Children = [new UIText(isCustomer ? cust.Company : (author is not null && string.Equals(author.Id, agentId, StringComparison.Ordinal) ? "You" : (author?.Role ?? "")))],
                    };

                var bodyParas = new NodeList();
                var parts = m.Body.Split("\n\n");
                for (int p = 0; p < parts.Length; p++)
                {
                    bodyParas.Add(new Div
                    {
                        Class = string.Equals(m.Kind, "agent", StringComparison.Ordinal)
                            ? "text-[13.5px] leading-relaxed text-secondary"
                            : "text-[13.5px] leading-relaxed text-foreground",
                        Children = [new UIText(parts[p])],
                    });
                }

                var msgRow = new Div
                {
                    Class = isNote
                        ? "flex items-start gap-3 rounded-[12px] border border-warning/25 bg-warning-subtle/50 p-3"
                        : "flex items-start gap-3 rounded-[12px] px-2 py-2.5",
                    Children =
                    [
                        new Avatar { Name = senderName, Size = ControlSize.Small, Class = "size-7 text-[10px] mt-0.5" },
                        new Div
                        {
                            Class = "flex flex-1 flex-col gap-1.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-baseline gap-2 min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-[13px] font-medium text-foreground shrink-0", Children = [new UIText(senderName)] },
                                        subline,
                                        new Span { Class = "ml-auto text-xs text-muted tabular-nums shrink-0", Children = [new UIText(m.Time)] },
                                    ],
                                },
                                new Div { Class = "flex flex-col gap-2", Children = bodyParas },
                            ],
                        },
                    ],
                };
                msgRow.Attributes["data-kind"] = m.Kind;
                msgNodes.Add(msgRow);
            }

            var threadScroll = new Div
            {
                Class = "flex flex-1 flex-col overflow-y-auto min-h-0",
                Children =
                [
                    subjectHeader,
                    new Div { Class = "flex flex-col gap-1.5 px-4 pt-2 pb-5", Children = msgNodes },
                ],
            };

            // ---- Inline Composer ----
            bool noteMode = string.Equals(o._composerMode, "note", StringComparison.Ordinal);
            string draft = o._draftByConv.TryGetValue(convId, out var dVal) ? dVal : "";
            string recipientText = noteMode
                ? "Only your team sees notes"
                : conv.Channel switch
                {
                    "email" => "To " + cust.Email,
                    "x" => "Reply on X as @fieldnote",
                    "github" => "Reply in fieldnote/sdk discussions",
                    _ => "Reply in live chat",
                };

            var replyTabBtn = BuildModeTab("Reply", !noteMode, "arc-inbox-mode-reply", () => o.SetComposerMode("reply"));
            var noteTabBtn = BuildModeTab("Internal note", noteMode, "arc-inbox-mode-note", () => o.SetComposerMode("note"));

            var textArea = new UITextArea
            {
                Value = draft,
                Placeholder = noteMode ? "Add a note for your team" : "Write a reply to " + FirstNameOf(cust.Name),
                Role = Role.TextBox,
                Class = "block w-full min-h-[68px] resize-none border-0 bg-transparent px-3.5 py-2 text-[13.5px] leading-relaxed text-foreground placeholder:text-muted outline-none",
                OnInput = e => o.SetDraft(convId, e.Value),
                OnKeyDown = e =>
                {
                    if (e.Key == "Enter" && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
                    {
                        e.PreventDefault();
                        o.SendComposerMessage();
                    }
                },
            };
            textArea.Attributes["rows"] = "3";
            textArea.Attributes["data-slot"] = "arc-inbox-composer-input";
            textArea.Attributes["aria-label"] = noteMode ? "Internal note" : "Reply to " + cust.Name;

            bool savedOpen = string.Equals(o._openMenu, "saved", StringComparison.Ordinal);
            var savedTrigger = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-[8px] border px-2.5 text-xs font-medium cursor-pointer",
                    savedOpen ? "border-border-strong bg-surface-muted text-foreground" : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => o.ToggleMenu("saved"),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                    new UIText("Saved reply"),
                ],
            };
            savedTrigger.Attributes["type"] = "button";
            savedTrigger.Attributes["data-slot"] = "arc-inbox-saved-reply-btn";

            bool canSend = !string.IsNullOrWhiteSpace(draft);
            var sendBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-8 items-center gap-1.5 rounded-[8px] px-3 text-xs font-medium cursor-pointer",
                    canSend ? "bg-foreground text-background hover:opacity-90" : "bg-surface-muted text-muted cursor-not-allowed opacity-60"),
                Disabled = !canSend,
                OnClick = _ => o.SendComposerMessage(),
                Children =
                [
                    BlockParts.Glyph(noteMode ? s_iconStickyNote : ArcIcons.Send, "size-3.5"),
                    new UIText(noteMode ? "Add note" : "Send"),
                ],
            };
            sendBtn.Attributes["type"] = "button";
            sendBtn.Attributes["data-slot"] = "arc-inbox-send-btn";

            var composerChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center gap-2 px-2 pt-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center gap-0.5 rounded-[9px] bg-surface-muted p-0.5",
                            Children = [replyTabBtn, noteTabBtn],
                        },
                        new Span { Class = "ml-auto text-xs text-muted truncate", Children = [new UIText(recipientText)] },
                    ],
                },
                textArea,
            };

            if (savedOpen)
            {
                var macroNodes = new NodeList(DefaultSavedReplies.Count);
                for (int i = 0; i < DefaultSavedReplies.Count; i++)
                {
                    var sr = DefaultSavedReplies[i];
                    string srid = sr.Id;
                    var btn = new UIButton
                    {
                        Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => o.InsertSavedReply(srid),
                        Children = [new UIText(sr.Label)],
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["data-slot"] = "arc-inbox-saved-opt-" + srid;
                    macroNodes.Add(btn);
                }
                var macroTray = new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle px-3 py-2",
                    Children = macroNodes,
                };
                macroTray.Attributes["data-slot"] = "arc-inbox-saved-menu";
                composerChildren.Add(macroTray);
            }

            composerChildren.Add(new Div
            {
                Class = "flex items-center gap-2 px-2 pb-2 min-w-0",
                Children =
                [
                    savedTrigger,
                    new Div { Class = "ml-auto hidden @[560px]:block! shrink-0", Children = [new Kbd { Text = "\u2318\u21B5" }] },
                    sendBtn,
                ],
            });

            var composer = new Div
            {
                Class = noteMode
                    ? "shrink-0 mx-4 mb-3 rounded-[16px] border border-warning/40 bg-warning-subtle/30 shadow-resting min-w-0 overflow-hidden"
                    : "shrink-0 mx-4 mb-3 rounded-[16px] border border-border bg-surface shadow-resting min-w-0 overflow-hidden",
                Children = composerChildren,
            };
            composer.Attributes["data-slot"] = "arc-inbox-composer";
            composer.Attributes["data-mode"] = o._composerMode;

            var thread = new Div
            {
                Class = paneClass,
                Children = [toolbar, threadScroll, composer],
            };
            thread.Attributes["data-slot"] = "arc-inbox-thread";
            return thread;
        }

        private static UIButton BuildModeTab(string label, bool active, string slot, Action onClick)
        {
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-6 items-center rounded-[7px] px-2.5 text-xs font-medium cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                OnClick = _ => onClick(),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            return btn;
        }
    }

    /// <summary>Right customer &amp; billing context sidebar (inline on lg+, overlay drawer on toggle).</summary>
    private sealed partial class ContextLeaf : Component
    {
        public InboxTriage Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            var conv = o.GetActiveConversation();
            InboxCustomer? cust = conv is not null && o._customerById.TryGetValue(conv.CustomerId, out var cFound) ? cFound : null;

            string panelClass = o._contextOpenOverlay
                ? "absolute top-0 right-0 bottom-0 z-20 flex w-[304px] max-w-full flex-col border-l border-border bg-surface shadow-floating min-w-0 overflow-hidden"
                : "hidden @[1160px]:flex! w-[272px] shrink-0 flex-col border-l border-border-subtle bg-surface min-w-0 overflow-hidden";

            if (conv is null || cust is null)
            {
                var empty = new Div
                {
                    Class = panelClass + " p-5",
                    Children = [new Span { Class = "text-xs text-muted", Children = [new UIText("Open a conversation to see the customer.")] }],
                };
                empty.Attributes["data-slot"] = "arc-inbox-context";
                return empty;
            }

            string convId = conv.Id;
            var tags = o.Tags ?? DefaultTags;

            // ---- Profile Header ----
            var copyBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-[6px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.CopyCustomerEmail(),
                Children = [BlockParts.Glyph(o._copiedEmail ? ArcIcons.Check : ArcIcons.Copy, "size-3.5")],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["aria-label"] = o._copiedEmail ? "Email copied" : "Copy email";
            copyBtn.Attributes["data-slot"] = "arc-inbox-copy-email";

            var profileHeader = new Div
            {
                Class = "flex items-center gap-3",
                Children =
                [
                    new Avatar { Name = cust.Name, Size = ControlSize.Medium, Class = "size-10 text-xs" },
                    new Div
                    {
                        Class = "flex flex-1 flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground truncate", Children = [new UIText(cust.Name)] },
                            new Div
                            {
                                Class = "flex items-center gap-1 min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-xs text-muted truncate", Children = [new UIText(cust.Email)] },
                                    copyBtn,
                                ],
                            },
                        ],
                    },
                ],
            };

            // ---- Customer Facts ----
            string seatsLabel = cust.Seats == 1 ? "1 seat" : cust.Seats.ToString(CultureInfo.InvariantCulture) + " seats";
            var facts = new Div
            {
                Class = "flex flex-col gap-1.5 pt-1",
                Children =
                [
                    BuildFactRow("Company", cust.Company),
                    BuildFactRow("Plan", cust.Plan + ", " + seatsLabel),
                    BuildFactRow("Local time", cust.LocalTime + " in " + cust.Location),
                    BuildFactRow("Customer since", cust.Since),
                ],
            };

            // ---- Billing Section (Stripe) ----
            string mrrText = cust.Mrr > 0
                ? "$" + cust.Mrr.ToString("N0", CultureInfo.InvariantCulture)
                : "Trial";
            var billingChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center gap-2 text-xs font-semibold text-foreground",
                    Children =
                    [
                        new Span
                        {
                            Class = "inline-flex items-center",
                            Style = "color: " + (isDark ? "#8a84ff" : "#635bff") + ";",
                            Children = [BlockParts.Glyph(s_iconStripe, "size-3.5")],
                        },
                        new UIText("Billing"),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        BuildFactRow("MRR", mrrText, tabular: true),
                        BuildFactRow("Last invoice", cust.LastInvoice),
                        BuildFactRow("Next invoice", cust.NextInvoice),
                    ],
                },
            };

            if (cust.DuplicateCharge is { } dupAmt)
            {
                string amtStr = dupAmt.ToString("0.00", CultureInfo.InvariantCulture);
                var calloutChildren = new NodeList
                {
                    new Div
                    {
                        Class = "flex items-start gap-2 text-xs leading-relaxed text-foreground",
                        Children =
                        [
                            BlockParts.Glyph(conv.Refunded ? ArcIcons.CircleCheck : ArcIcons.TriangleAlert, conv.Refunded ? "size-4 shrink-0 text-success mt-0.5" : "size-4 shrink-0 text-warning mt-0.5"),
                            new Span
                            {
                                Children =
                                [
                                    new UIText(conv.Refunded
                                        ? "Refunded $" + amtStr + " to the card ending 4242. This preview does not reach Stripe."
                                        : "Duplicate charge of $" + amtStr + " on Nov 1."),
                                ],
                            },
                        ],
                    },
                };

                if (!conv.Refunded)
                {
                    var refundBtn = new UIButton
                    {
                        Class = "ml-6 inline-flex h-7 items-center rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => o.IssueSimulatedRefund(convId),
                        Children = [new UIText("Refund $" + amtStr)],
                    };
                    refundBtn.Attributes["type"] = "button";
                    refundBtn.Attributes["data-slot"] = "arc-inbox-refund-btn";
                    calloutChildren.Add(refundBtn);
                }

                var callout = new Div
                {
                    Class = conv.Refunded
                        ? "flex flex-col items-start gap-2 rounded-[10px] bg-success-subtle/60 p-2.5"
                        : "flex flex-col items-start gap-2 rounded-[10px] bg-warning-subtle/60 p-2.5",
                    Children = calloutChildren,
                };
                callout.Attributes["data-slot"] = "arc-inbox-duplicate-callout";
                billingChildren.Add(callout);
            }

            var billingSection = new Div
            {
                Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-2.5",
                Children = billingChildren,
            };

            // ---- Priority Section ----
            var prioNodes = new NodeList(s_priorityOptions.Length);
            for (int i = 0; i < s_priorityOptions.Length; i++)
            {
                string pid = s_priorityOptions[i].Id;
                string pLabel = s_priorityOptions[i].Label;
                bool active = string.Equals(conv.Priority, pid, StringComparison.Ordinal);
                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex flex-1 min-w-0 h-6 items-center justify-center rounded-[7px] px-1 text-[11px] font-medium cursor-pointer truncate",
                        active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                    OnClick = _ => o.SetPriority(convId, pid),
                    Children = [new UIText(pLabel)],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-inbox-priority-" + pid;
                prioNodes.Add(btn);
            }

            var prioritySection = new Div
            {
                Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-2.5",
                Children =
                [
                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Priority")] },
                    new Div { Class = "flex w-full items-center gap-0.5 rounded-[9px] bg-surface-muted p-0.5", Children = prioNodes },
                ],
            };

            // ---- Tags Section ----
            var tagChips = new NodeList();
            for (int i = 0; i < conv.Tags.Count; i++)
            {
                if (!o._tagById.TryGetValue(conv.Tags[i], out var tag)) continue;
                string tid = tag.Id;
                var rmBtn = new UIButton
                {
                    Class = "inline-flex size-4 items-center justify-center rounded-pill text-current opacity-65 hover:opacity-100 cursor-pointer",
                    OnClick = _ => o.RemoveTag(convId, tid),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-2.5")],
                };
                rmBtn.Attributes["type"] = "button";
                rmBtn.Attributes["aria-label"] = "Remove " + tag.Label;
                rmBtn.Attributes["data-slot"] = "arc-inbox-tag-remove-" + tid;

                var chip = new Div
                {
                    Class = "inline-flex h-6 items-center gap-1 rounded-pill px-2 text-[11.5px] font-medium",
                    Style = "background-color: " + ResolveToneBgHex(tag.Tone, isDark) + "; color: " + ResolveToneHex(tag.Tone, isDark) + ";",
                    Children =
                    [
                        BlockParts.Glyph(TagIcon(tag.Id), "size-3"),
                        new UIText(tag.Label),
                        rmBtn,
                    ],
                };
                tagChips.Add(chip);
            }

            bool hasMoreTags = false;
            for (int i = 0; i < tags.Count; i++)
            {
                bool present = false;
                for (int j = 0; j < conv.Tags.Count; j++)
                {
                    if (string.Equals(conv.Tags[j], tags[i].Id, StringComparison.Ordinal)) { present = true; break; }
                }
                if (!present) { hasMoreTags = true; break; }
            }

            bool addTagOpen = string.Equals(o._openMenu, "addtag", StringComparison.Ordinal);
            if (hasMoreTags)
            {
                var addBtn = new UIButton
                {
                    Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-border bg-surface px-2 text-[11.5px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ToggleMenu("addtag"),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3"), new UIText("Add tag")],
                };
                addBtn.Attributes["type"] = "button";
                addBtn.Attributes["data-slot"] = "arc-inbox-add-tag-btn";
                tagChips.Add(addBtn);
            }

            var tagSectionChildren = new NodeList
            {
                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Tags")] },
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = tagChips },
            };

            if (addTagOpen && hasMoreTags)
            {
                var addOpts = new NodeList();
                for (int i = 0; i < tags.Count; i++)
                {
                    var tg = tags[i];
                    bool present = false;
                    for (int j = 0; j < conv.Tags.Count; j++)
                    {
                        if (string.Equals(conv.Tags[j], tg.Id, StringComparison.Ordinal)) { present = true; break; }
                    }
                    if (present) continue;
                    string tid = tg.Id;
                    var optBtn = new UIButton
                    {
                        Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-border bg-surface px-2 text-[11.5px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => o.AddTag(convId, tid),
                        Children =
                        [
                            new Span { Style = "color: " + ResolveToneHex(tg.Tone, isDark) + ";", Children = [BlockParts.Glyph(TagIcon(tid), "size-3")] },
                            new UIText(tg.Label),
                        ],
                    };
                    optBtn.Attributes["type"] = "button";
                    optBtn.Attributes["data-slot"] = "arc-inbox-add-tag-" + tid;
                    addOpts.Add(optBtn);
                }
                tagSectionChildren.Add(new Div { Class = "flex flex-wrap gap-1.5 pt-1", Children = addOpts });
            }

            var tagsSection = new Div
            {
                Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-2.5",
                Children = tagSectionChildren,
            };

            // ---- Linked Issue Section ----
            Node issueContent;
            if (conv.Issue is { } issue)
            {
                var unlinkBtn = new UIButton
                {
                    Class = "text-[11.5px] text-muted hover:text-foreground cursor-pointer bg-transparent border-0 p-0 mt-0.5",
                    OnClick = _ => o.UnlinkIssue(convId),
                    Children = [new UIText("Unlink")],
                };
                unlinkBtn.Attributes["type"] = "button";
                unlinkBtn.Attributes["data-slot"] = "arc-inbox-unlink-issue";

                issueContent = new Div
                {
                    Class = "flex flex-col items-start gap-1.5 rounded-[10px] border border-border p-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex w-full items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-[11.5px] text-secondary tabular-nums truncate", Children = [new UIText(issue.Repo + "#" + issue.Number.ToString(CultureInfo.InvariantCulture))] },
                                new Badge { Variant = string.Equals(issue.State, "open", StringComparison.Ordinal) ? BadgeVariant.Success : BadgeVariant.Default, Children = [new UIText(string.Equals(issue.State, "open", StringComparison.Ordinal) ? "Open" : "Closed")] },
                            ],
                        },
                        new Span { Class = "text-xs text-foreground leading-snug", Children = [new UIText(issue.Title)] },
                        unlinkBtn,
                    ],
                };
            }
            else
            {
                var createBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => o.CreateLinkedIssue(convId),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Create issue")],
                };
                createBtn.Attributes["type"] = "button";
                createBtn.Attributes["data-slot"] = "arc-inbox-create-issue";

                issueContent = new Div
                {
                    Class = "flex flex-col items-start gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs text-muted", Children = [new UIText("Track this with engineering.")] },
                        createBtn,
                    ],
                };
            }

            var issueSection = new Div
            {
                Class = "flex flex-col gap-2 border-t border-border-subtle pt-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 text-xs font-semibold text-foreground",
                        Children = [BlockParts.Glyph(s_iconGithub, "size-3.5"), new UIText("Linked issue")],
                    },
                    issueContent,
                ],
            };

            // ---- Other Conversations Section ----
            var historyNodes = new NodeList();
            for (int i = 0; i < o._conversations.Count; i++)
            {
                var other = o._conversations[i];
                if (!string.Equals(other.CustomerId, cust.Id, StringComparison.Ordinal)) continue;
                if (string.Equals(other.Id, convId, StringComparison.Ordinal)) continue;
                string otherId = other.Id;
                string stWord = other.Status switch { "open" => "Open", "snoozed" => "Snoozed", _ => "Resolved" };
                var row = new UIButton
                {
                    Class = "flex w-full flex-col gap-0.5 rounded-[8px] px-2 py-1.5 text-left hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => o.JumpToConversation(otherId),
                    Children =
                    [
                        new Span { Class = "text-xs text-foreground truncate", Children = [new UIText(other.Subject)] },
                        new Span { Class = "text-[11px] text-muted", Children = [new UIText(stWord + ", " + other.Time)] },
                    ],
                };
                row.Attributes["type"] = "button";
                row.Attributes["data-slot"] = "arc-inbox-history-" + otherId;
                historyNodes.Add(row);
            }

            if (cust.History is { Count: > 0 } hist)
            {
                for (int i = 0; i < hist.Count; i++)
                {
                    historyNodes.Add(new Div
                    {
                        Class = "flex flex-col gap-0.5 px-2 py-1.5",
                        Children =
                        [
                            new Span { Class = "text-xs text-foreground truncate", Children = [new UIText(hist[i].Subject)] },
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("Resolved, " + hist[i].Date)] },
                        ],
                    });
                }
            }

            if (historyNodes.Count == 0)
            {
                historyNodes.Add(new Div
                {
                    Class = "px-2 py-1 text-xs text-muted",
                    Children = [new UIText("First conversation with " + FirstNameOf(cust.Name))],
                });
            }

            var historySection = new Div
            {
                Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-3.5",
                Children =
                [
                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Other conversations")] },
                    new Div { Class = "flex flex-col -mx-2", Children = historyNodes },
                ],
            };

            var scrollChildren = new NodeList { profileHeader, facts, billingSection, prioritySection, tagsSection, issueSection, historySection };

            var panelChildren = new NodeList();
            if (o._contextOpenOverlay)
            {
                var closeOverlay = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ToggleContextOverlay(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                };
                closeOverlay.Attributes["type"] = "button";
                closeOverlay.Attributes["aria-label"] = "Close customer panel";
                panelChildren.Add(new Div
                {
                    Class = "flex h-11 shrink-0 items-center justify-between border-b border-border-subtle px-4",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Customer")] },
                        closeOverlay,
                    ],
                });
            }

            panelChildren.Add(new Div
            {
                Class = "flex flex-1 flex-col overflow-y-auto px-3.5 py-3 min-h-0 min-w-0",
                Children = [new Div { Class = "flex flex-col shrink-0 gap-2.5 min-w-0", Children = scrollChildren }],
            });

            var aside = new Div
            {
                Class = panelClass,
                Children = panelChildren,
            };
            aside.Attributes["data-slot"] = "arc-inbox-context";
            if (o._contextOpenOverlay)
            {
                var scrim = new Div
                {
                    Class = "absolute inset-0 z-10 bg-scrim/25",
                    OnClick = _ => o.ToggleContextOverlay(false),
                };
                return new Fragment { Children = [scrim, aside] };
            }
            return aside;
        }

        private static Div BuildFactRow(string label, string value, bool tabular = false) => new()
        {
            Class = "grid grid-cols-[96px_minmax(0,1fr)] items-baseline gap-2 text-xs",
            Children =
            [
                new Span { Class = "text-muted", Children = [new UIText(label)] },
                new Span { Class = tabular ? "text-foreground tabular-nums truncate" : "text-foreground", Children = [new UIText(value)] },
            ],
        };
    }

    /// <summary>Floating bottom undo toast inside the queue pane (uses flex justify-center, never -translate-x-1/2).</summary>
    private sealed partial class ToastLeaf : Component
    {
        public InboxTriage Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            var toast = o._toast;
            if (toast is null)
            {
                return new Div { Class = "hidden" };
            }

            var pillChildren = new NodeList
            {
                new Span { Class = "text-xs truncate min-w-0", Children = [new UIText(toast.Text)] },
            };

            if (toast.Snapshot.Count > 0)
            {
                var undoBtn = new UIButton
                {
                    Class = "inline-flex h-7 shrink-0 items-center rounded-[7px] px-2.5 text-xs font-semibold text-background hover:bg-background/15 cursor-pointer",
                    OnClick = _ => o.PerformUndo(),
                    Children = [new UIText("Undo")],
                };
                undoBtn.Attributes["type"] = "button";
                undoBtn.Attributes["data-slot"] = "arc-inbox-toast-undo";
                pillChildren.Add(undoBtn);
            }

            var slot = new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-3 z-30 flex justify-center px-3",
                Role = Role.Status,
                Children =
                [
                    new Div
                    {
                        Class = "pointer-events-auto flex max-w-full min-h-[38px] items-center gap-2 rounded-[12px] bg-foreground pl-3.5 pr-1.5 py-1 text-background shadow-floating",
                        Children = pillChildren,
                    },
                ],
            };
            slot.Attributes["data-slot"] = "arc-inbox-toast";
            return slot;
        }
    }

    /// <summary>Empty notice overlay when switched to Fieldnote sales or signed out.</summary>
    private sealed partial class WorkspaceNoticeLeaf : Component
    {
        public InboxTriage Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            bool isSales = !string.Equals(o._workspaceId, "support", StringComparison.Ordinal);
            if (!o._signedOut && !isSales)
            {
                return new Div { Class = "hidden" };
            }

            string title = o._signedOut ? "You signed out of " + o.Title : "No sales conversations yet";
            string body = o._signedOut
                ? "This is a local preview, so nothing left this page."
                : "Connect a sales inbox and new leads show up here.";
            string btnLabel = o._signedOut ? "Sign back in" : "Back to support";

            var actionBtn = new UIButton
            {
                Class = "mt-2 inline-flex h-8 items-center rounded-[8px] border border-border bg-surface-raised px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    if (o._signedOut) o.SetSignedOut(false);
                    else o.SetWorkspace("support");
                },
                Children = [new UIText(btnLabel)],
            };
            actionBtn.Attributes["type"] = "button";
            actionBtn.Attributes["data-slot"] = "arc-inbox-notice-action";

            var overlay = new Div
            {
                Class = "absolute inset-0 z-20 flex flex-col items-center justify-center gap-1.5 bg-surface p-8 text-center",
                Children =
                [
                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(title)] },
                    new Span { Class = "text-xs text-muted", Children = [new UIText(body)] },
                    actionBtn,
                ],
            };
            overlay.Attributes["data-slot"] = "arc-inbox-notice";
            return overlay;
        }
    }

    /// <summary>Keyboard shortcuts dialog toggled by '?'.</summary>
    private sealed partial class ShortcutsModalLeaf : Component
    {
        private static readonly (string Keys, string Label)[] s_items =
        [
            ("J", "Next conversation"),
            ("K", "Previous conversation"),
            ("E", "Resolve or reopen"),
            ("H", "Snooze until tomorrow"),
            ("A", "Assign to me"),
            ("X", "Select for bulk actions"),
            ("R", "Reply"),
            ("N", "Internal note"),
            ("\u2318\u21B5", "Send"),
            ("/", "Search"),
            ("Esc", "Clear or go back"),
        ];

        public InboxTriage Owner { get; set; } = null!;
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
                    Class = BlockParts.Cn(
                        "flex h-8 items-center justify-between rounded-[8px] px-2.5 text-xs",
                        i % 2 == 0 ? "bg-surface-muted/45" : null),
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
            closeBtn.Attributes["aria-label"] = "Close";
            closeBtn.Attributes["data-slot"] = "arc-inbox-shortcuts-close";

            var modal = new Div
            {
                Class = "absolute inset-0 z-40 flex items-center justify-center bg-scrim/60 p-4",
                OnClick = _ => o.ToggleShortcutsModal(false),
                Children =
                [
                    new Div
                    {
                        Class = "w-[380px] max-w-[calc(100%-16px)] rounded-[14px] border border-border bg-surface-raised p-3.5 shadow-floating",
                        OnClick = e => e.StopPropagation(),
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2 pb-2 px-1",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Keyboard shortcuts")] },
                                    closeBtn,
                                ],
                            },
                            new Div { Class = "flex flex-col gap-0.5", Children = rows },
                        ],
                    },
                ],
            };
            modal.Attributes["data-slot"] = "arc-inbox-shortcuts-modal";
            return modal;
        }
    }
}

file static class InboxTriageTextExtensions
{
    public static UIText WithClass(this UIText text, string className)
    {
        text.Class = className;
        return text;
    }
}
