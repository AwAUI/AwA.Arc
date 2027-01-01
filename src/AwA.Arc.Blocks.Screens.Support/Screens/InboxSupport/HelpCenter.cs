using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Blocks;

// ----------------------------------------------------------------- Legacy Records (Preserved for Backwards Compatibility)

/// <summary>Topic category displayed in <see cref="HelpCenter"/>.</summary>
public sealed record HelpCenterTopic(string Id, string Title, string Description, SvgDocument Icon);

/// <summary>Named section within a <see cref="HelpCenterEntry"/>.</summary>
public sealed record HelpCenterSection(string Id, string Heading, string Body);

/// <summary>Help article entry rendered in <see cref="HelpCenter"/>.</summary>
public sealed record HelpCenterEntry(
    string Id,
    string TopicId,
    string Title,
    string Summary,
    string Updated,
    bool IsPopular,
    HelpCenterSection[] Sections);

// ----------------------------------------------------------------- Official uiarc.dev HelpCenter Data Model

/// <summary>Publication status of a <see cref="HelpCenterArticle"/>.</summary>
public enum HelpCenterArticleStatus
{
    Published,
    Draft,
    Review,
}

/// <summary>Reader visibility scope of a <see cref="HelpCenterArticle"/>.</summary>
public enum HelpCenterVisibility
{
    Public,
    Customers,
}

/// <summary>Author / team member metadata in <see cref="HelpCenter"/>.</summary>
public sealed record HelpCenterAuthor(
    string Name,
    string Initials,
    string Tone,
    string? Email = null);

/// <summary>Help Center collection / category with icon and tone token.</summary>
public sealed record HelpCenterCategory(
    string Id,
    string Name,
    string Description,
    string Icon,
    string Tone);

/// <summary>Structured section with paragraphs and optional numbered steps inside a <see cref="HelpCenterArticle"/>.</summary>
public sealed record HelpCenterArticleSection(
    string Id,
    string Heading,
    IReadOnlyList<string> Paragraphs,
    IReadOnlyList<string>? Steps = null);

/// <summary>Helpfulness vote counts for a <see cref="HelpCenterArticle"/>.</summary>
public sealed record HelpCenterVotes(int Up, int Down);

/// <summary>Full knowledge base article matching official <c>uiarc.dev/components/screens/help-center</c>.</summary>
public sealed record HelpCenterArticle(
    string Id,
    string Title,
    string CategoryId,
    string Summary,
    string Updated,
    int Minutes,
    HelpCenterArticleStatus Status,
    int Views,
    HelpCenterVotes Votes,
    HelpCenterAuthor Author,
    IReadOnlyList<HelpCenterArticleSection> Sections,
    bool Popular = false,
    string? Reviewed = null,
    string? Brand = null,
    HelpCenterVisibility Visibility = HelpCenterVisibility.Public,
    bool Editable = false,
    string? Body = null);

/// <summary>Top search query metrics in Search insights.</summary>
public sealed record HelpCenterSearchQuery(
    string Query,
    int Count,
    double ClickRate,
    string? ArticleId);

/// <summary>Zero-result search query in Search insights.</summary>
public sealed record HelpCenterMissedSearch(
    string Query,
    int Count,
    string Last);

/// <summary>Reader feedback comment item in the Feedback inbox and Article insights panel.</summary>
public sealed record HelpCenterFeedbackItem(
    string Id,
    string ArticleId,
    bool Helpful,
    string Comment,
    string Name,
    string Company,
    string Initials,
    string Tone,
    string Date,
    bool Resolved = false);

/// <summary>
/// Full-page Knowledge Base &amp; Help Center screen (1:1 port of official <c>uiarc.dev/components/screens/help-center</c>):
/// <para>
/// Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview,
/// Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured
/// sections and numbered steps, Quarterly review tracker, a single retained 60fps <see cref="DrawingSurface"/> rendering
/// interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions,
/// inline article authoring &amp; publish/unpublish with Undo toast, collection/visibility/review metadata editing,
/// keyboard shortcuts (<c>/</c>, <c>N</c>, <c>ArrowUp/Down</c>, <c>Alt+ArrowUp/Down</c> reorder, <c>Escape</c>),
/// and isolated leaf components achieving zero root <see cref="Component.Build"/> rebuilds across all interactions.
/// </para>
/// </summary>
public sealed partial class HelpCenter : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly string[] s_paraSeparators = ["\r\n\r\n", "\n\n"];
    private static readonly char[] s_wordSeparators = [' ', '\t', '\r', '\n'];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_thinBorderStroke = new(1f);

    private const float CanvasHeight = 64f;
    private const int SparklineDays = 14;

    /// <summary>Official default date string matching uiarc.dev (<c>Nov 12, 2026</c>).</summary>
    public static string DefaultTodayLabel => "Nov 12, 2026";

    private static readonly DateOnly s_quarterCutoff = new(2026, 10, 1);

    // Official authors
    private static readonly HelpCenterAuthor s_hannah = new("Hannah Walsh", "HW", "teal");
    private static readonly HelpCenterAuthor s_sofia = new("Sofia Ramirez", "SR", "amber");
    private static readonly HelpCenterAuthor s_daniel = new("Daniel Kim", "DK", "sky");
    private static readonly HelpCenterAuthor s_jordan = new("Jordan Reyes", "JR", "violet", "jordan@fernway.app");

    // Extra Lucide stroke icons from official chunk 61912
    private static readonly SvgDocument s_iconRocket = ParseStrokeIcon(
        "M12 15v5s3.03-.55 4-2c1.08-1.62 0-5 0-5 M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 0 0-2.91-.09 M9 12a22 22 0 0 1 2-3.95A12.88 12.88 0 0 1 22 2c0 2.72-.78 7.5-6 11a22.4 22.4 0 0 1-4 2z M9 12H4s.55-3.03 2-4c1.62-1.08 5 .05 5 .05");
    private static readonly SvgDocument s_iconPlug = ParseStrokeIcon(
        "M12 22v-5 M15 8V2 M17 8a1 1 0 0 1 1 1v4a4 4 0 0 1-4 4h-4a4 4 0 0 1-4-4V9a1 1 0 0 1 1-1z M9 8V2");
    private static readonly SvgDocument s_iconLibrary = ParseStrokeIcon(
        "m16 6 4 14 M12 6v14 M8 8v12 M4 4v16");

    // Official multi-color integration brand marks from chunk 73505
    private static readonly SvgDocument s_brandSlack = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">" +
        "<path fill=\"#E01E5A\" d=\"M5.042 15.165a2.528 2.528 0 0 1-2.52 2.523A2.528 2.528 0 0 1 0 15.165a2.527 2.527 0 0 1 2.522-2.52h2.52v2.52zM6.313 15.165a2.527 2.527 0 0 1 2.521-2.52 2.527 2.527 0 0 1 2.521 2.52v6.313A2.528 2.528 0 0 1 8.834 24a2.528 2.528 0 0 1-2.521-2.522v-6.313z\"/>" +
        "<path fill=\"#36C5F0\" d=\"M8.834 5.042a2.528 2.528 0 0 1-2.521-2.52A2.528 2.528 0 0 1 8.834 0a2.528 2.528 0 0 1 2.521 2.522v2.52H8.834zM8.834 6.313a2.528 2.528 0 0 1 2.521 2.521 2.528 2.528 0 0 1-2.521 2.521H2.522A2.528 2.528 0 0 1 0 8.834a2.528 2.528 0 0 1 2.522-2.521h6.312z\"/>" +
        "<path fill=\"#2EB67D\" d=\"M18.956 8.834a2.528 2.528 0 0 1 2.522-2.521A2.528 2.528 0 0 1 24 8.834a2.528 2.528 0 0 1-2.522 2.521h-2.522V8.834zM17.688 8.834a2.528 2.528 0 0 1-2.523 2.521 2.527 2.527 0 0 1-2.52-2.521V2.522A2.527 2.527 0 0 1 15.165 0a2.528 2.528 0 0 1 2.523 2.522v6.312z\"/>" +
        "<path fill=\"#ECB22E\" d=\"M15.165 18.956a2.528 2.528 0 0 1 2.523 2.522A2.528 2.528 0 0 1 15.165 24a2.527 2.527 0 0 1-2.52-2.522v-2.522h2.52zM15.165 17.688a2.527 2.527 0 0 1-2.52-2.523 2.526 2.526 0 0 1 2.52-2.52h6.313A2.527 2.527 0 0 1 24 15.165a2.528 2.528 0 0 1-2.522 2.523h-6.313z\"/></svg>");
    private static readonly SvgDocument s_brandGitHub = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">" +
        "<path fill=\"currentColor\" d=\"M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12\"/></svg>");
    private static readonly SvgDocument s_brandGoogle = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">" +
        "<path fill=\"#4285F4\" d=\"M12.48 10.92v3.28h7.84c-.24 1.84-.853 3.187-1.787 4.133-1.147 1.147-2.933 2.4-6.053 2.4-4.827 0-8.6-3.893-8.6-8.72s3.773-8.72 8.6-8.72c2.6 0 4.507 1.027 5.907 2.347l2.307-2.307C18.747 1.44 16.133 0 12.48 0 5.867 0 .307 5.387.307 12s5.56 12 12.173 12c3.573 0 6.267-1.173 8.373-3.36 2.16-2.16 2.84-5.213 2.84-7.667 0-.76-.053-1.467-.173-2.053H12.48z\"/></svg>");
    private static readonly SvgDocument s_brandMicrosoft = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">" +
        "<path fill=\"#F25022\" d=\"M1 1h10.5v10.5H1z\"/>" +
        "<path fill=\"#7FBA00\" d=\"M12.5 1H23v10.5H12.5z\"/>" +
        "<path fill=\"#00A4EF\" d=\"M1 12.5h10.5V23H1z\"/>" +
        "<path fill=\"#FFB900\" d=\"M12.5 12.5H23V23H12.5z\"/></svg>");

    private static readonly (string Value, string Label)[] s_sortOptions =
    [
        ("order", "Site order"),
        ("updated", "Last updated"),
        ("views", "Most viewed"),
        ("rating", "Least helpful"),
    ];

    /// <summary>Official 6 Fernway Help Center collections.</summary>
    public static IReadOnlyList<HelpCenterCategory> DefaultCategories { get; } =
    [
        new("start", "Getting started", "Set up your workspace and invite your team.", "start", "teal"),
        new("billing", "Account and billing", "Plans, invoices, payment methods, and receipts.", "billing", "amber"),
        new("team", "Workspaces and teams", "Roles, permissions, and guest access.", "team", "violet"),
        new("integrations", "Integrations", "Connect Slack, GitHub, Google Drive, and more.", "integrations", "sky"),
        new("security", "Security and privacy", "Single sign-on, two-factor, and data exports.", "security", "green"),
        new("troubleshooting", "Troubleshooting", "Fix sync issues, sign-in problems, and errors.", "troubleshooting", "rose"),
    ];

    /// <summary>Official 21 Fernway Help Center articles.</summary>
    public static IReadOnlyList<HelpCenterArticle> DefaultArticles { get; } = CreateDefaultArticles();

    /// <summary>Official 8 top search queries for Search insights.</summary>
    public static IReadOnlyList<HelpCenterSearchQuery> DefaultSearches { get; } =
    [
        new("reset password", 1284, 0.86, "reset-password"),
        new("invoice", 962, 0.81, "download-invoices"),
        new("slack", 744, 0.78, "connect-slack"),
        new("sso", 618, 0.74, "sso"),
        new("cancel subscription", 540, 0.52, "change-plan"),
        new("offline", 402, 0.63, "sync-issues"),
        new("guest", 361, 0.70, "guest-access"),
        new("github", 298, 0.83, "github"),
    ];

    /// <summary>Official 5 zero-result missed searches.</summary>
    public static IReadOnlyList<HelpCenterMissedSearch> DefaultMissedSearches { get; } =
    [
        new("dark mode", 86, "2 hours ago"),
        new("zapier", 64, "5 hours ago"),
        new("audit log", 41, "Yesterday"),
        new("custom domain", 37, "Yesterday"),
        new("api rate limit", 22, "Nov 10"),
    ];

    /// <summary>Official 8 reader feedback comments (6 open, 2 resolved).</summary>
    public static IReadOnlyList<HelpCenterFeedbackItem> DefaultFeedback { get; } =
    [
        new("f1", "change-plan", false, "I couldn't find where to pause instead of cancel. Is that possible on annual plans?", "Ava Mitchell", "Lumen Labs", "AM", "amber", "Today, 9:41"),
        new("f2", "sync-issues", false, "Our office firewall blocks the sync connection. Which domains do we need to allow?", "Chloe Nguyen", "Parcel & Co", "CN", "rose", "Today, 8:12"),
        new("f3", "connect-slack", true, "Creating tasks from messages saved us a lot of copy and paste.", "Tyler Hayes", "Brightside", "TH", "sky", "Yesterday, 16:20"),
        new("f4", "download-invoices", false, "Invoices don't show our PO number. Finance needs it on every PDF.", "Andre Williams", "Halden Freight", "AW", "teal", "Yesterday, 11:05"),
        new("f5", "sso", false, "Steps for Entra ID would help, the screenshots only show Okta.", "Ryan Sullivan", "Copperline", "RS", "violet", "Nov 10, 14:48"),
        new("f6", "invite-teammates", true, "Clear and short. Found the invite link setting right away.", "Emma Collins", "Ashgrove", "EC", "green", "Nov 10, 10:02"),
        new("f7", "reset-password", false, "The reset link expired before I got to it. 30 minutes is short.", "Mateo Alvarez", "Orbit Health", "MA", "orchid", "Nov 9, 19:33", Resolved: true),
        new("f8", "github", true, "The branch naming tip was exactly what I needed.", "Olivia Bennett", "Quarry", "OB", "sky", "Nov 8, 15:17", Resolved: true),
    ];

    /// <summary>Official search suggestion chips shown on the Help site hero.</summary>
    public static IReadOnlyList<string> DefaultSuggestions { get; } = ["invoice", "single sign-on", "slack"];

    // ---- Isolated leaf states (NONE are read inside HelpCenter.Build()!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _headerVersion = new(0);
    private readonly State<int> _workspaceVersion = new(0);
    private readonly State<int> _insightsVersion = new(0);
    private readonly State<int> _overlayVersion = new(0);
    private readonly State<int> _toastVersion = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _searchInputRef = new();

    // ---- Cached delegates (zero per-build allocations) ----
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<KeyEvent> _rootKeyDownDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // ---- Mutable screen model (never triggers HelpCenter.Build) ----
    private readonly List<HelpCenterCategory> _categories = new(DefaultCategories);
    private readonly Dictionary<string, HelpCenterCategory> _categoryMap = new(StringComparer.Ordinal);
    private readonly List<HelpCenterArticle> _articles = new(DefaultArticles);
    private readonly List<HelpCenterSearchQuery> _searches = new(DefaultSearches);
    private readonly List<HelpCenterMissedSearch> _missedSearches = new(DefaultMissedSearches);
    private readonly List<HelpCenterFeedbackItem> _feedback = new(DefaultFeedback);
    private readonly Dictionary<string, string> _siteFeedbackStage = new(StringComparer.Ordinal); // "ask", "comment", "thanks"
    private readonly Dictionary<string, string> _siteFeedbackDraft = new(StringComparer.Ordinal);

    private string _navId = "articles"; // "articles", "site", "insights", "feedback", or "col:<id>"
    private string _selectedArticleId = "sso";
    private string _statusFilter = "all"; // "all", "published", "draft", "review"
    private string _searchQuery = "";
    private string _sortBy = "order"; // "order", "updated", "views", "rating"
    private bool _onlyUnreviewed;
    private bool _onlyMine;
    private bool _insightsOpen = true;
    private bool _narrowListOpen;
    private bool _narrowInsightsOpen;
    private bool _workspaceMenuOpen;
    private string _activeWorkspace = "help";
    private string? _activeSectionId;
    private string _siteViewKind = "home"; // "home", "category", "article"
    private string? _siteViewTargetId;
    private string _siteSearchQuery = "";
    private string _insightsRange = "30d"; // "7d", "30d", "90d"
    private string _feedbackFilter = "open"; // "open", "resolved", "all"
    private bool _linkCopied;
    private bool _supportSent;
    private ToastData? _toast;
    private int _nextSeq = 100;

    // ---- Retained DrawingSurface hit-test & 60Hz spring state ----
    private readonly List<SegmentHit> _segmentHits = new(12);
    private readonly List<SparkHit> _sparkHits = new(SparklineDays);
    private string? _hoveredSegmentKey;
    private int _hoveredSparkIndex = -1;

    private readonly double[] _animFractions = new double[4]; // 0=published, 1=review, 2=draft, 3=unreviewed
    private readonly double[] _velFractions = new double[4];
    private readonly double[] _targetFractions = new double[4];

    private readonly double[] _animSpark = new double[SparklineDays];
    private readonly double[] _velSpark = new double[SparklineDays];
    private readonly double[] _targetSpark = new double[SparklineDays];
    private int[] _sparkRawValues = new int[SparklineDays];
    private bool _canvasInitialized;

    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Cached TextLayouts & theme/stats caches (zero per-paint allocations or LINQ/date parsing) ----
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(128);
    private bool _canvasColorsInitialized;
    private bool _canvasColorsDark;
    private Color _cachedReviewColor;
    private Color _cachedDraftColor;

    private int _publishedCount;
    private int _draftCount;
    private int _inReviewCount;
    private int _reviewedThisQuarterCount;
    private int _openFeedbackCount;
    private string _pubCountStr = "0";
    private string _dueCountStr = "0";
    private string _revCountStr = "0";
    private string _draftCountStr = "0";
    private string _sparkDefaultLabel = "14d views \u00b7 0";
    private string _sparkHoverLabel = "";
    private string _sparkRightBadge = "No votes";
    private int? _sparkHelpfulPct;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public HelpCenter()
    {
        for (int i = 0; i < _categories.Count; i++) _categoryMap[_categories[i].Id] = _categories[i];
        RecomputeCachedStats();

        _paintDelegate = PaintAnalyticsCanvas;
        _measureDelegate = MeasureAnalyticsCanvas;
        _pointerMoveDelegate = HandleCanvasPointerMove;
        _pointerLeaveDelegate = HandleCanvasPointerLeave;
        _pointerDownDelegate = HandleCanvasPointerDown;
        _rootKeyDownDelegate = HandleRootKeyDown;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Props (preserving backwards compatibility + official options) ----
    public string Title { get; set; } = "Help center";
    public string Brand { get; set; } = "Fernway";
    public string Heading { get; set; } = "How can we help?";
    public string SiteUrl { get; set; } = "https://help.fernway.app/articles";
    public string? DefaultArticleId { get; set; }
    public string DefaultPage { get; set; } = "articles";
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<HelpCenter>? OnReady { get; set; }
    public Action<HelpCenterArticle>? OnArticleOpen { get; set; }
    public Action<HelpCenterArticle>? OnArticleChange { get; set; }
    public Action<string, IReadOnlyList<string>>? OnReorder { get; set; }
    public Action<string, bool, string?>? OnFeedback { get; set; }
    public Action? OnContact { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Read-Only Inspection Properties ----
    public string ActivePage => _navId.StartsWith("col:", StringComparison.Ordinal) ? "articles" : _navId;
    public string? ActiveCollectionId => _navId.StartsWith("col:", StringComparison.Ordinal) ? _navId[4..] : null;
    public string SelectedArticleId => _selectedArticleId;
    public HelpCenterArticle SelectedArticle => FindArticle(_selectedArticleId) ?? _articles[0];
    public string StatusFilter => _statusFilter;
    public string SortBy => _sortBy;
    public string SearchQuery => _searchQuery;
    public bool OnlyUnreviewed => _onlyUnreviewed;
    public bool OnlyMine => _onlyMine;
    public bool IsInsightsPanelOpen => _insightsOpen;
    public bool IsNarrowListOpen => _narrowListOpen;
    public bool IsNarrowInsightsOpen => _narrowInsightsOpen;
    public string SiteViewKind => _siteViewKind;
    public string? SiteViewTargetId => _siteViewTargetId;
    public string SiteSearchQuery => _siteSearchQuery;
    public string InsightsRange => _insightsRange;
    public string FeedbackFilter => _feedbackFilter;
    public string? ActiveSectionId => _activeSectionId;
    public string? ToastMessage => _toast?.Message;
    public bool HasUndoToast => _toast?.UndoAction is not null;
    public bool IsLinkCopied => _linkCopied;
    public bool IsSupportRequestSent => _supportSent;
    public IReadOnlyList<HelpCenterArticle> Articles => _articles;
    public IReadOnlyList<HelpCenterCategory> Categories => _categories;
    public IReadOnlyList<HelpCenterSearchQuery> Searches => _searches;
    public IReadOnlyList<HelpCenterMissedSearch> MissedSearches => _missedSearches;
    public IReadOnlyList<HelpCenterFeedbackItem> FeedbackItems => _feedback;

    public int PublishedCount => _publishedCount;
    public int DraftCount => _draftCount;
    public int InReviewCount => _inReviewCount;
    public int ReviewedThisQuarterCount => _reviewedThisQuarterCount;
    public int UnreviewedLiveCount => _publishedCount - _reviewedThisQuarterCount;
    public int OpenFeedbackCount => _openFeedbackCount;

    private void RecomputeCachedStats()
    {
        int pub = 0, draft = 0, rev = 0, reviewedQ = 0;
        for (int i = 0; i < _articles.Count; i++)
        {
            var a = _articles[i];
            switch (a.Status)
            {
                case HelpCenterArticleStatus.Published:
                    pub++;
                    if (IsReviewedThisQuarter(a)) reviewedQ++;
                    break;
                case HelpCenterArticleStatus.Draft:
                    draft++;
                    break;
                case HelpCenterArticleStatus.Review:
                    rev++;
                    break;
            }
        }
        int openFb = 0;
        for (int i = 0; i < _feedback.Count; i++)
        {
            if (!_feedback[i].Resolved) openFb++;
        }

        _publishedCount = pub;
        _draftCount = draft;
        _inReviewCount = rev;
        _reviewedThisQuarterCount = reviewedQ;
        _openFeedbackCount = openFb;

        int due = pub - reviewedQ;
        _pubCountStr = pub.ToString(CultureInfo.InvariantCulture);
        _dueCountStr = due.ToString(CultureInfo.InvariantCulture);
        _revCountStr = rev.ToString(CultureInfo.InvariantCulture);
        _draftCountStr = draft.ToString(CultureInfo.InvariantCulture);
    }

    private void RefreshSelectedArticleSparkLabels()
    {
        var sel = SelectedArticle;
        _sparkDefaultLabel = "14d views \u00b7 " + FormatCompactViews(sel.Views);
        _sparkHelpfulPct = ComputeHelpfulnessPercent(sel);
        _sparkRightBadge = _sparkHelpfulPct.HasValue
            ? _sparkHelpfulPct.Value.ToString(CultureInfo.InvariantCulture) + "% helpful"
            : "No votes";
        UpdateSparkHoverLabel();
    }

    private void UpdateSparkHoverLabel()
    {
        _sparkHoverLabel = _hoveredSparkIndex >= 0 && _hoveredSparkIndex < SparklineDays
            ? "Day " + (_hoveredSparkIndex + 1).ToString(CultureInfo.InvariantCulture) + ": " + _sparkRawValues[_hoveredSparkIndex].ToString("N0", CultureInfo.InvariantCulture) + " views"
            : "";
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public Static Official Algorithms & Formatters

    /// <summary>Official weighted keyword search across title, summary, sections, and steps.</summary>
    public static IReadOnlyList<HelpCenterArticle> SearchArticles(string query, IReadOnlyList<HelpCenterArticle> articles)
    {
        if (string.IsNullOrWhiteSpace(query) || articles.Count == 0) return Array.Empty<HelpCenterArticle>();
        string[] terms = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0) return Array.Empty<HelpCenterArticle>();

        var scored = new List<(HelpCenterArticle Article, double Score)>(articles.Count);
        for (int i = 0; i < articles.Count; i++)
        {
            var a = articles[i];
            string title = a.Title.ToLowerInvariant();
            string summary = a.Summary.ToLowerInvariant();
            string body = BuildSearchableBody(a);
            double score = 0;
            bool matchedAll = true;
            for (int t = 0; t < terms.Length; t++)
            {
                string term = terms[t];
                if (title.Contains(term, StringComparison.Ordinal))
                {
                    score += title.StartsWith(term, StringComparison.Ordinal) ? 6.0 : 4.0;
                }
                else if (summary.Contains(term, StringComparison.Ordinal))
                {
                    score += 2.0;
                }
                else if (body.Contains(term, StringComparison.Ordinal))
                {
                    score += 1.0;
                }
                else
                {
                    matchedAll = false;
                    break;
                }
            }
            if (matchedAll && score > 0)
            {
                if (a.Popular) score += 0.5;
                scored.Add((a, score));
            }
        }

        scored.Sort(static (x, y) => y.Score.CompareTo(x.Score));
        var result = new HelpCenterArticle[scored.Count];
        for (int i = 0; i < scored.Count; i++) result[i] = scored[i].Article;
        return result;
    }

    /// <summary>Computes helpfulness percentage (<c>null</c> when zero votes).</summary>
    public static int? ComputeHelpfulnessPercent(HelpCenterArticle article)
    {
        int total = article.Votes.Up + article.Votes.Down;
        if (total == 0) return null;
        return (int)Math.Round(article.Votes.Up * 100.0 / total, MidpointRounding.AwayFromZero);
    }

    /// <summary>Returns <c>true</c> if the article's <c>Reviewed</c> date is on or after <c>Oct 1, 2026</c>.</summary>
    public static bool IsReviewedThisQuarter(HelpCenterArticle article)
        => TryParseArticleDate(article.Reviewed, out var d) && d >= s_quarterCutoff;

    /// <summary>Formats compact view count matching official <c>eU</c> (<c>5.1k</c>, <c>10k</c>, <c>640</c>, <c>0</c>).</summary>
    public static string FormatCompactViews(int views)
    {
        if (views <= 0) return "0";
        if (views >= 10_000)
        {
            return ((int)Math.Round(views / 1000.0, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture) + "k";
        }
        if (views >= 1_000)
        {
            string s = (views / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);
            if (s.EndsWith(".0", StringComparison.Ordinal)) s = s[..^2];
            return s + "k";
        }
        return views.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Exact deterministic 14-day daily view series matching official <c>eK</c> LCG sparkline.</summary>
    public static int[] ComputeDailyViewSparkline(string articleId, int monthlyViews)
    {
        int targetSum = (int)Math.Round(14.0 * Math.Max(0, monthlyViews) / 30.0, MidpointRounding.AwayFromZero);
        uint seed = 0;
        for (int i = 0; i < articleId.Length; i++)
        {
            seed = unchecked(31u * seed + articleId[i]);
        }

        var weights = new double[SparklineDays];
        double totalWeight = 0;
        for (int i = 0; i < SparklineDays; i++)
        {
            seed = unchecked(0x41c64e6du * seed + 12345u);
            double rand = (seed % 1000u) / 1000.0;
            double weekendFactor = (i + 3) % 7 >= 5 ? 0.62 : 1.0;
            double trendFactor = 1.0 + (i / 14.0) * 0.25;
            double w = (0.7 + rand * 0.6) * weekendFactor * trendFactor;
            weights[i] = w;
            totalWeight += w;
        }
        if (totalWeight <= 0) totalWeight = 1.0;

        var values = new int[SparklineDays];
        for (int i = 0; i < SparklineDays; i++)
        {
            values[i] = (int)Math.Round(weights[i] / totalWeight * targetSum, MidpointRounding.AwayFromZero);
        }
        return values;
    }

    // ----------------------------------------------------------------- Public Interactive Actions (0 Root Rebuilds!)

    /// <summary>Navigates to <c>articles</c>, <c>site</c>, <c>insights</c>, <c>feedback</c>, or <c>col:&lt;categoryId&gt;</c>.</summary>
    public void Navigate(string target)
    {
        if (string.IsNullOrWhiteSpace(target)) target = "articles";
        if (target == "site" && ActivePage == "site")
        {
            _siteViewKind = "home";
            _siteViewTargetId = null;
        }
        if (target == "articles" || target.StartsWith("col:", StringComparison.Ordinal))
        {
            _narrowListOpen = false;
        }
        _navId = target;
        _narrowInsightsOpen = false;
        _workspaceMenuOpen = false;

        RefreshAllViews(animateCanvas: false);
        _announcement.Value = "Opened " + GetCurrentPageTitle();
    }

    /// <summary>Selects an article in the studio reader and insights panel.</summary>
    public void SelectArticle(string articleId, bool closeNarrowList = true)
    {
        var article = FindArticle(articleId);
        if (article is null) return;

        bool changed = !string.Equals(_selectedArticleId, article.Id, StringComparison.Ordinal);
        _selectedArticleId = article.Id;
        _activeSectionId = article.Sections.Count > 0 ? article.Sections[0].Id : null;
        _linkCopied = false;
        if (closeNarrowList) _narrowListOpen = false;

        if (changed) OnArticleOpen?.Invoke(article);

        BumpWorkspace();
        BumpInsights();
        BumpOverlay();
        UpdateCanvasTargets(snapImmediately: false);
        _announcement.Value = "Selected article " + (string.IsNullOrWhiteSpace(article.Title) ? "Untitled article" : article.Title);
    }

    /// <summary>Filters Articles by publication status (<c>all</c>, <c>published</c>, <c>draft</c>, <c>review</c>).</summary>
    public void SetStatusFilter(string status)
    {
        if (status is not ("all" or "published" or "draft" or "review")) status = "all";
        if (string.Equals(_statusFilter, status, StringComparison.Ordinal) && ActivePage == "articles") return;

        if (ActivePage != "articles") _navId = "articles";
        _statusFilter = status;
        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        InvalidateSurfacePaint();
    }

    /// <summary>Sets article list sorting (<c>order</c>, <c>updated</c>, <c>views</c>, <c>rating</c>).</summary>
    public void SetSortBy(string sort)
    {
        if (sort is not ("order" or "updated" or "views" or "rating")) sort = "order";
        if (string.Equals(_sortBy, sort, StringComparison.Ordinal)) return;

        _sortBy = sort;
        BumpHeader();
        BumpWorkspace();
        _announcement.Value = "Sorted articles by " + GetSortLabel(sort);
    }

    /// <summary>Cycles through the 4 official sort orders (Site order -> Last updated -> Most viewed -> Least helpful).</summary>
    public void CycleSort()
    {
        int idx = 0;
        for (int i = 0; i < s_sortOptions.Length; i++)
        {
            if (string.Equals(s_sortOptions[i].Value, _sortBy, StringComparison.Ordinal))
            {
                idx = i;
                break;
            }
        }
        SetSortBy(s_sortOptions[(idx + 1) % s_sortOptions.Length].Value);
    }

    /// <summary>Updates the live article studio search query.</summary>
    public void SetSearchQuery(string query)
    {
        query ??= "";
        if (string.Equals(_searchQuery, query, StringComparison.Ordinal)) return;

        _searchQuery = query;
        BumpHeader();
        BumpWorkspace();
    }

    /// <summary>Toggles filtering to published articles not reviewed this quarter.</summary>
    public void SetOnlyUnreviewed(bool value)
    {
        if (_onlyUnreviewed == value && ActivePage == "articles") return;
        if (ActivePage != "articles") _navId = "articles";
        _onlyUnreviewed = value;
        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        InvalidateSurfacePaint();
    }

    /// <summary>Toggles filtering to articles authored by Jordan Reyes ("Only my articles").</summary>
    public void SetOnlyMine(bool value)
    {
        if (_onlyMine == value) return;
        _onlyMine = value;
        if (ActivePage != "articles") _navId = "articles";
        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
    }

    /// <summary>Clears all active search, status, unreviewed, and mine filters on Articles.</summary>
    public void ClearArticleFilters()
    {
        _searchQuery = "";
        _statusFilter = "all";
        _onlyUnreviewed = false;
        _onlyMine = false;
        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        InvalidateSurfacePaint();
        _announcement.Value = "Cleared article filters";
    }

    /// <summary>Triggers the sidebar Quarterly review flow: filters to unreviewed published articles and opens the first one.</summary>
    public void StartQuarterlyReview()
    {
        HelpCenterArticle? firstDue = null;
        for (int c = 0; c < _categories.Count && firstDue is null; c++)
        {
            string catId = _categories[c].Id;
            for (int a = 0; a < _articles.Count; a++)
            {
                var art = _articles[a];
                if (art.CategoryId == catId && art.Status == HelpCenterArticleStatus.Published && !IsReviewedThisQuarter(art))
                {
                    firstDue = art;
                    break;
                }
            }
        }

        _navId = "articles";
        _statusFilter = "published";
        _onlyUnreviewed = true;
        _onlyMine = false;
        _searchQuery = "";
        _narrowListOpen = false;
        _insightsOpen = true;
        if (firstDue is not null)
        {
            _selectedArticleId = firstDue.Id;
            _activeSectionId = firstDue.Sections.Count > 0 ? firstDue.Sections[0].Id : null;
        }

        RefreshAllViews(animateCanvas: true);
        _announcement.Value = "Opened quarterly review queue";
    }

    /// <summary>Creates a new editable draft article and selects it in the editor.</summary>
    public HelpCenterArticle CreateNewArticle(string title = "", string? categoryId = null)
    {
        string catId = !string.IsNullOrEmpty(categoryId) && _categoryMap.ContainsKey(categoryId)
            ? categoryId
            : ActiveCollectionId ?? _categories[0].Id;

        string id = "draft-" + (++_nextSeq).ToString(CultureInfo.InvariantCulture);
        var created = new HelpCenterArticle(
            Id: id,
            Title: title ?? "",
            CategoryId: catId,
            Summary: "",
            Updated: DefaultTodayLabel,
            Minutes: 1,
            Status: HelpCenterArticleStatus.Draft,
            Views: 0,
            Votes: new HelpCenterVotes(0, 0),
            Author: s_jordan,
            Sections: Array.Empty<HelpCenterArticleSection>(),
            Editable: true,
            Body: "");

        int insertAt = _articles.FindIndex(a => string.Equals(a.CategoryId, catId, StringComparison.Ordinal));
        if (insertAt < 0) insertAt = _articles.Count;
        _articles.Insert(insertAt, created);

        if (ActivePage != "articles") _navId = "articles";
        _selectedArticleId = created.Id;
        _activeSectionId = null;
        _searchQuery = "";
        _onlyUnreviewed = false;
        if (_statusFilter is "published" or "review") _statusFilter = "all";
        _narrowListOpen = false;

        RefreshAllViews(animateCanvas: true);
        _announcement.Value = string.IsNullOrWhiteSpace(title) ? "Created new draft article" : "Created draft " + title;
        return created;
    }

    /// <summary>Edits an article's title, summary, body, collection, or visibility.</summary>
    public void UpdateArticle(
        string articleId,
        string? title = null,
        string? summary = null,
        string? body = null,
        string? categoryId = null,
        HelpCenterVisibility? visibility = null)
    {
        int idx = FindArticleIndex(articleId);
        if (idx < 0) return;

        var current = _articles[idx];
        var updated = current with
        {
            Title = title is not null ? title.Replace("\n", "", StringComparison.Ordinal) : current.Title,
            Summary = summary is not null ? summary.Replace("\n", "", StringComparison.Ordinal) : current.Summary,
            Body = body ?? current.Body,
            CategoryId = categoryId is not null && _categoryMap.ContainsKey(categoryId) ? categoryId : current.CategoryId,
            Visibility = visibility ?? current.Visibility,
            Updated = DefaultTodayLabel,
        };
        if (updated.Equals(current)) return;

        _articles[idx] = updated;
        OnArticleChange?.Invoke(updated);

        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        BumpInsights();
        BumpOverlay();
    }

    /// <summary>Publishes or unpublishes an article (converts editable body paragraphs to structured sections) with Undo toast.</summary>
    public void PublishArticle(string articleId, bool publish)
    {
        int idx = FindArticleIndex(articleId);
        if (idx < 0) return;

        var snapshot = _articles[idx];
        HelpCenterArticle updated;
        if (publish)
        {
            if (snapshot.Editable)
            {
                string rawBody = snapshot.Body ?? "";
                string[] paras = rawBody.Split(s_paraSeparators, StringSplitOptions.RemoveEmptyEntries)
                    .Select(static p => p.Trim())
                    .Where(static p => p.Length > 0)
                    .ToArray();
                int words = rawBody.Split(s_wordSeparators, StringSplitOptions.RemoveEmptyEntries).Length;
                int mins = Math.Max(1, (int)Math.Round(words / 200.0, MidpointRounding.AwayFromZero));
                IReadOnlyList<HelpCenterArticleSection> sections = paras.Length > 0
                    ? [new HelpCenterArticleSection("body", "", paras)]
                    : Array.Empty<HelpCenterArticleSection>();
                updated = snapshot with
                {
                    Status = HelpCenterArticleStatus.Published,
                    Editable = false,
                    Sections = sections,
                    Minutes = mins,
                    Updated = DefaultTodayLabel,
                };
            }
            else
            {
                updated = snapshot with
                {
                    Status = HelpCenterArticleStatus.Published,
                    Updated = DefaultTodayLabel,
                };
            }
        }
        else
        {
            updated = snapshot with
            {
                Status = HelpCenterArticleStatus.Draft,
                Updated = DefaultTodayLabel,
            };
        }

        _articles[idx] = updated;
        OnArticleChange?.Invoke(updated);
        RefreshAllViews(animateCanvas: true);

        string displayTitle = string.IsNullOrWhiteSpace(snapshot.Title) ? "Untitled article" : snapshot.Title;
        ShowToast(new ToastData(
            publish ? "Published \u201c" + displayTitle + "\u201d" : "Moved \u201c" + displayTitle + "\u201d to drafts",
            UndoAction: () =>
            {
                ReplaceArticleById(snapshot.Id, snapshot);
                RefreshAllViews(animateCanvas: true);
            }));
    }

    /// <summary>Marks an article as reviewed today (<c>Nov 12, 2026</c>) with Undo support.</summary>
    public void MarkReviewed(string articleId)
    {
        int idx = FindArticleIndex(articleId);
        if (idx < 0) return;

        var snapshot = _articles[idx];
        if (IsReviewedThisQuarter(snapshot)) return;

        var updated = snapshot with { Reviewed = DefaultTodayLabel };
        _articles[idx] = updated;
        OnArticleChange?.Invoke(updated);
        RefreshAllViews(animateCanvas: true);

        ShowToast(new ToastData(
            "Marked \u201c" + snapshot.Title + "\u201d as reviewed",
            UndoAction: () =>
            {
                ReplaceArticleById(snapshot.Id, snapshot);
                RefreshAllViews(animateCanvas: true);
            }));
    }

    /// <summary>Moves an article up (<c>-1</c>) or down (<c>+1</c>) within its collection order.</summary>
    public bool MoveArticle(string articleId, int delta)
    {
        var article = FindArticle(articleId);
        if (article is null || delta == 0) return false;

        var catIds = _articles.Where(a => a.CategoryId == article.CategoryId).Select(a => a.Id).ToList();
        int idx = catIds.IndexOf(articleId);
        int target = idx + delta;
        if (idx < 0 || target < 0 || target >= catIds.Count) return false;

        (catIds[idx], catIds[target]) = (catIds[target], catIds[idx]);
        ReorderCategory(article.CategoryId, catIds);
        _announcement.Value = delta > 0 ? "Moved down" : "Moved up";
        return true;
    }

    /// <summary>Reorders articles inside <paramref name="categoryId"/> according to <paramref name="orderedIds"/>.</summary>
    public void ReorderCategory(string categoryId, IReadOnlyList<string> orderedIds)
    {
        var map = new Dictionary<string, HelpCenterArticle>(StringComparer.Ordinal);
        int catCount = 0;
        for (int i = 0; i < _articles.Count; i++)
        {
            map[_articles[i].Id] = _articles[i];
            if (_articles[i].CategoryId == categoryId) catCount++;
        }

        var valid = new List<HelpCenterArticle>(catCount);
        for (int i = 0; i < orderedIds.Count; i++)
        {
            if (map.TryGetValue(orderedIds[i], out var art) && art.CategoryId == categoryId)
            {
                valid.Add(art);
            }
        }
        if (valid.Count != catCount) return;

        int cursor = 0;
        for (int i = 0; i < _articles.Count; i++)
        {
            if (_articles[i].CategoryId == categoryId)
            {
                _articles[i] = valid[cursor++];
            }
        }

        OnReorder?.Invoke(categoryId, orderedIds);
        BumpWorkspace();
    }

    /// <summary>Copies the article or Help site link and triggers confirmation feedback.</summary>
    public void CopyArticleLink(string? articleId = null)
    {
        _linkCopied = true;
        string url = !string.IsNullOrEmpty(articleId)
            ? SiteUrl.TrimEnd('/') + "/" + articleId
            : SiteUrl.Replace("/articles", "", StringComparison.Ordinal);

        BumpHeader();
        BumpWorkspace();
        BumpOverlay();
        ShowToast(new ToastData("Copied " + url.Replace("https://", "", StringComparison.Ordinal)));
    }

    /// <summary>Opens the given article in the customer-facing Help site preview.</summary>
    public void PreviewArticle(string articleId)
    {
        _siteViewKind = "article";
        _siteViewTargetId = articleId;
        _navId = "site";
        _narrowListOpen = false;
        _narrowInsightsOpen = false;
        RefreshAllViews(animateCanvas: false);
    }

    /// <summary>Opens the given article in the Articles studio editor, resetting filters.</summary>
    public void OpenArticleInEditor(string articleId)
    {
        var article = FindArticle(articleId);
        if (article is null) return;

        _navId = ActiveCollectionId is not null && article.CategoryId == ActiveCollectionId ? _navId : "articles";
        _statusFilter = "all";
        _searchQuery = "";
        _onlyUnreviewed = false;
        _onlyMine = false;
        _selectedArticleId = article.Id;
        _activeSectionId = article.Sections.Count > 0 ? article.Sections[0].Id : null;
        _narrowListOpen = false;
        _narrowInsightsOpen = false;

        OnArticleOpen?.Invoke(article);
        RefreshAllViews(animateCanvas: true);
    }

    /// <summary>Toggles the desktop docked Article insights panel.</summary>
    public void SetInsightsPanelOpen(bool open)
    {
        if (_insightsOpen == open) return;
        _insightsOpen = open;
        BumpHeader();
        BumpWorkspace();
        BumpInsights();
    }

    /// <summary>Toggles the narrow-viewport article list overlay.</summary>
    public void SetNarrowListOpen(bool open)
    {
        if (_narrowListOpen == open) return;
        _narrowListOpen = open;
        if (open) _narrowInsightsOpen = false;
        BumpWorkspace();
        BumpOverlay();
    }

    /// <summary>Toggles the narrow-viewport Article insights drawer overlay.</summary>
    public void SetNarrowInsightsOpen(bool open)
    {
        if (_narrowInsightsOpen == open) return;
        _narrowInsightsOpen = open;
        if (open) _narrowListOpen = false;
        BumpInsights();
        BumpOverlay();
    }

    /// <summary>Highlights / jumps to a section heading in the active article or Help site preview.</summary>
    public void JumpToSection(string sectionId)
    {
        _activeSectionId = sectionId;
        BumpWorkspace();
        BumpInsights();
        BumpOverlay();
        _announcement.Value = "Jumped to section " + sectionId;
    }

    /// <summary>Navigates within the customer-facing Help site (<c>home</c>, <c>category</c>, or <c>article</c>).</summary>
    public void SetSiteView(string kind, string? targetId = null)
    {
        _siteViewKind = kind is "category" or "article" ? kind : "home";
        _siteViewTargetId = targetId;
        if (_siteViewKind == "article" && targetId is not null)
        {
            var art = FindArticle(targetId);
            if (art is not null)
            {
                _activeSectionId = art.Sections.Count > 0 ? art.Sections[0].Id : null;
                OnArticleOpen?.Invoke(art);
            }
        }
        BumpHeader();
        BumpWorkspace();
    }

    /// <summary>Updates the instant search query on the Help site hero.</summary>
    public void SetSiteSearchQuery(string query)
    {
        query ??= "";
        if (string.Equals(_siteSearchQuery, query, StringComparison.Ordinal)) return;
        _siteSearchQuery = query;
        BumpWorkspace();
    }

    /// <summary>Submits helpfulness feedback from the Help site article view, updating article votes and feedback inbox.</summary>
    public void SubmitSiteFeedback(string articleId, bool helpful, string? comment = null)
    {
        int idx = FindArticleIndex(articleId);
        if (idx >= 0)
        {
            var art = _articles[idx];
            var nextVotes = helpful
                ? new HelpCenterVotes(art.Votes.Up + 1, art.Votes.Down)
                : new HelpCenterVotes(art.Votes.Up, art.Votes.Down + 1);
            _articles[idx] = art with { Votes = nextVotes };
        }

        string trimmed = (comment ?? "").Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            _feedback.Insert(0, new HelpCenterFeedbackItem(
                Id: "f" + (++_nextSeq).ToString(CultureInfo.InvariantCulture),
                ArticleId: articleId,
                Helpful: helpful,
                Comment: trimmed,
                Name: s_jordan.Name,
                Company: Brand,
                Initials: s_jordan.Initials,
                Tone: s_jordan.Tone,
                Date: "Just now",
                Resolved: false));
        }

        _siteFeedbackStage[articleId] = "thanks";
        _siteFeedbackDraft.Remove(articleId);
        RecomputeCachedStats();
        RefreshSelectedArticleSparkLabels();
        OnFeedback?.Invoke(articleId, helpful, string.IsNullOrEmpty(trimmed) ? null : trimmed);

        BumpSidebar();
        BumpWorkspace();
        BumpInsights();
        InvalidateSurfacePaint();
        _announcement.Value = "Thanks, your feedback reached the docs team.";
    }

    /// <summary>Triggers the Help site "Contact support" action.</summary>
    public void SendContactSupport()
    {
        if (_supportSent) return;
        _supportSent = true;
        OnContact?.Invoke();
        BumpWorkspace();
        _announcement.Value = "Request sent. We reply by email within one business day.";
    }

    /// <summary>Switches Search insights date range (<c>7d</c>, <c>30d</c>, <c>90d</c>).</summary>
    public void SetInsightsRange(string range)
    {
        if (range is not ("7d" or "30d" or "90d")) range = "30d";
        if (string.Equals(_insightsRange, range, StringComparison.Ordinal)) return;
        _insightsRange = range;
        BumpHeader();
        BumpWorkspace();
    }

    /// <summary>Removes a missed search query and creates a new draft article titled from that query, with Undo toast.</summary>
    public HelpCenterArticle DraftFromMissedSearch(string query)
    {
        var missedSnapshot = new List<HelpCenterMissedSearch>(_missedSearches);
        _missedSearches.RemoveAll(m => string.Equals(m.Query, query, StringComparison.OrdinalIgnoreCase));

        string capitalized = query.Length > 0
            ? char.ToUpperInvariant(query[0]) + query[1..]
            : "Untitled article";

        _navId = "articles";
        var created = CreateNewArticle(capitalized);

        ShowToast(new ToastData(
            "Drafted \u201c" + capitalized + "\u201d from a missed search",
            UndoAction: () =>
            {
                _missedSearches.Clear();
                _missedSearches.AddRange(missedSnapshot);
                _articles.RemoveAll(a => a.Id == created.Id);
                if (_selectedArticleId == created.Id && _articles.Count > 0) _selectedArticleId = _articles[0].Id;
                RefreshAllViews(animateCanvas: true);
            }));

        return created;
    }

    /// <summary>Sets the Feedback inbox filter (<c>open</c>, <c>resolved</c>, <c>all</c>).</summary>
    public void SetFeedbackFilter(string filter)
    {
        if (filter is not ("open" or "resolved" or "all")) filter = "open";
        if (string.Equals(_feedbackFilter, filter, StringComparison.Ordinal)) return;
        _feedbackFilter = filter;
        BumpHeader();
        BumpWorkspace();
    }

    /// <summary>Toggles resolved/open state on a reader feedback item with Undo support.</summary>
    public void ToggleFeedbackResolved(string feedbackId)
    {
        int idx = _feedback.FindIndex(f => string.Equals(f.Id, feedbackId, StringComparison.Ordinal));
        if (idx < 0) return;

        var snapshot = _feedback[idx];
        var updated = snapshot with { Resolved = !snapshot.Resolved };
        _feedback[idx] = updated;
        RecomputeCachedStats();

        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        BumpInsights();
        BumpOverlay();

        string firstName = snapshot.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        ShowToast(new ToastData(
            snapshot.Resolved ? "Reopened " + firstName + "'s comment" : "Resolved " + firstName + "'s comment",
            UndoAction: () =>
            {
                int i = _feedback.FindIndex(f => string.Equals(f.Id, snapshot.Id, StringComparison.Ordinal));
                if (i >= 0) _feedback[i] = snapshot;
                RecomputeCachedStats();
                BumpSidebar();
                BumpHeader();
                BumpWorkspace();
                BumpInsights();
                BumpOverlay();
            }));
    }

    /// <summary>Executes the active toast's Undo callback if present and dismisses the toast.</summary>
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

    /// <summary>Dismisses the active floating toast.</summary>
    public void DismissToast()
    {
        if (_toast is null) return;
        _toast = null;
        BumpToast();
    }

    // ---- Internal Hit-Test Helpers for Fidelity Tests ----

    internal bool TryGetSegmentRect(string key, out Rect rect)
    {
        for (int i = 0; i < _segmentHits.Count; i++)
        {
            if (string.Equals(_segmentHits[i].Key, key, StringComparison.Ordinal))
            {
                rect = _segmentHits[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetSparkBarRect(int dayIndex, out Rect rect)
    {
        for (int i = 0; i < _sparkHits.Count; i++)
        {
            if (_sparkHits[i].DayIndex == dayIndex)
            {
                rect = _sparkHits[i].Rect;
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

        // 1. Isolated Left Sidebar Leaf (Workspace switcher + Primary Nav + Collections + Quarterly review + Account)
        var sidebarLeaf = new SidebarLeaf
        {
            Owner = this,
            Version = _sidebarVersion,
        };

        // 2. Isolated Top Header & Sub-Toolbar Filters Leaf
        var headerLeaf = new HeaderLeaf
        {
            Owner = this,
            Version = _headerVersion,
        };

        // 3. Single Retained 60fps DrawingSurface: KB Status Breakdown & 14-Day Article Views Sparkline
        var analyticsSurface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full shrink-0 border-b border-border-subtle bg-surface select-none outline-none cursor-pointer",
            Style = "width: 100%; height: 64px;",
            Role = Role.Image,
            AriaLabel = "Knowledge base status breakdown and 14-day article views",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
        };
        analyticsSurface.Attributes["data-slot"] = "arc-hc-analytics-canvas";

        // 4. Isolated Workspace & Docked Right Insights Panel + Narrow Overlay Drawer (AFTER main panes in DOM order!)
        var workspaceLeaf = new WorkspaceLeaf
        {
            Owner = this,
            Version = _workspaceVersion,
        };

        var insightsLeaf = new InsightsPanelLeaf
        {
            Owner = this,
            Version = _insightsVersion,
        };

        var narrowOverlayLeaf = new NarrowOverlayLeaf
        {
            Owner = this,
            Version = _overlayVersion,
        };

        var contentRow = new Div
        {
            Class = "relative flex flex-1 flex-row min-w-0 min-h-0 overflow-hidden",
            Children = [workspaceLeaf, insightsLeaf, narrowOverlayLeaf],
        };

        var mainColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 bg-surface",
            Children = [headerLeaf, analyticsSurface, contentRow],
        };

        var shellRow = new Div
        {
            Class = "flex flex-row w-full flex-1 min-w-0 min-h-0",
            Children = [sidebarLeaf, mainColumn],
        };

        // 5. Floating Undo Toast & Screen-Reader Announcer
        var toastLeaf = new ToastLeaf
        {
            Owner = this,
            Version = _toastVersion,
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
            TabIndex = 0,
            OnKeyDown = _rootKeyDownDelegate,
            Children = [shellRow, toastLeaf, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-help-center",
            "@container relative flex flex-col w-full h-[760px] min-w-0 overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting outline-none",
            Class,
            Rest);
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        if (!string.IsNullOrEmpty(DefaultArticleId) && FindArticle(DefaultArticleId) is not null)
        {
            _selectedArticleId = DefaultArticleId;
            _navId = "articles";
        }
        else if (!string.IsNullOrEmpty(DefaultPage))
        {
            _navId = DefaultPage;
        }

        var sel = SelectedArticle;
        _activeSectionId = sel.Sections.Count > 0 ? sel.Sections[0].Id : null;
        UpdateCanvasTargets(snapImmediately: true);
    }

    // ----------------------------------------------------------------- 60Hz Animation Loop (Zero Idle Timers)

    private void UpdateCanvasTargets(bool snapImmediately)
    {
        RecomputeCachedStats();
        int total = Math.Max(1, _articles.Count);
        int pub = _publishedCount;
        int rev = _inReviewCount;
        int draft = _draftCount;
        int unrev = UnreviewedLiveCount;
        int pubReviewed = Math.Max(0, pub - unrev);

        _targetFractions[0] = (double)pubReviewed / total;
        _targetFractions[1] = (double)unrev / total;
        _targetFractions[2] = (double)rev / total;
        _targetFractions[3] = (double)draft / total;

        var sel = SelectedArticle;
        _sparkRawValues = ComputeDailyViewSparkline(sel.Id, sel.Views);
        RefreshSelectedArticleSparkLabels();
        int maxVal = 1;
        for (int i = 0; i < SparklineDays; i++)
        {
            if (_sparkRawValues[i] > maxVal) maxVal = _sparkRawValues[i];
        }
        for (int i = 0; i < SparklineDays; i++)
        {
            _targetSpark[i] = sel.Views > 0 ? Math.Clamp((double)_sparkRawValues[i] / maxVal, 0.08, 1.0) : 0.08;
        }

        if (!_canvasInitialized || snapImmediately || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _canvasInitialized = true;
            for (int i = 0; i < 4; i++)
            {
                _animFractions[i] = _targetFractions[i];
                _velFractions[i] = 0;
            }
            for (int i = 0; i < SparklineDays; i++)
            {
                _animSpark[i] = _targetSpark[i];
                _velSpark[i] = 0;
            }
            StopLoop();
            InvalidateSurfacePaint();
            return;
        }

        bool differs = false;
        for (int i = 0; i < 4; i++)
        {
            if (Math.Abs(_animFractions[i] - _targetFractions[i]) > 0.001) { differs = true; break; }
        }
        if (!differs)
        {
            for (int i = 0; i < SparklineDays; i++)
            {
                if (Math.Abs(_animSpark[i] - _targetSpark[i]) > 0.002) { differs = true; break; }
            }
        }

        if (differs)
        {
            EnsureLoop();
        }
        else
        {
            InvalidateSurfacePaint();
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

        for (int i = 0; i < 4; i++)
        {
            if (StepSpring(ref _animFractions[i], ref _velFractions[i], _targetFractions[i], dt)) anyMoving = true;
        }
        for (int i = 0; i < SparklineDays; i++)
        {
            if (StepSpring(ref _animSpark[i], ref _velSpark[i], _targetSpark[i], dt)) anyMoving = true;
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

    private static bool StepSpring(ref double current, ref double velocity, double target, double dt)
    {
        double disp = current - target;
        if (Math.Abs(disp) <= 0.001 && Math.Abs(velocity) <= 0.005)
        {
            current = target;
            velocity = 0;
            return false;
        }

        var (nextDisp, nextVel) = SpringSolver.Evaluate(ArcMotionPresets.Snappy, disp, velocity, dt);
        if (Math.Abs(nextDisp) <= 0.001 && Math.Abs(nextVel) <= 0.005)
        {
            current = target;
            velocity = 0;
            return false;
        }

        current = Math.Clamp(target + nextDisp, 0.0, 1.0);
        velocity = nextVel;
        return true;
    }

    // ----------------------------------------------------------------- Retained DrawingSurface Rendering (Zero PushLayer)

    private static Size MeasureAnalyticsCanvas(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0
            ? ctx.AvailableWidth
            : 640f;
        return new Size(w, CanvasHeight);
    }

    private void PaintAnalyticsCanvas(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

        EnsureTextEngine(engine);
        if (!_canvasColorsInitialized || _canvasColorsDark != isDark)
        {
            _canvasColorsInitialized = true;
            _canvasColorsDark = isDark;
            _cachedReviewColor = ResolveToneColor("sky", isDark);
            _cachedDraftColor = isDark ? Oklch.ToColor(0.62, 0.015, 250) : Oklch.ToColor(0.56, 0.015, 250);
        }
        _segmentHits.Clear();
        _sparkHits.Clear();

        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 4f || h <= 4f) return;

        dc.Save();
        dc.FillRect(bounds, tokens.Surface);

        bool showSpark = w >= 660f;
        float padX = w >= 520f ? 16f : 12f;
        float sparkWidth = showSpark ? (w >= 860f ? 216f : 176f) : 0f;
        float leftWidth = MathF.Max(120f, w - padX * 2f - (showSpark ? sparkWidth + 16f : 0f));

        Color cPub = tokens.Success;
        Color cDue = tokens.Warning;
        Color cReview = _cachedReviewColor;
        Color cDraft = _cachedDraftColor;

        int dueCount = UnreviewedLiveCount;
        bool isArticlesPage = ActivePage == "articles";

        ReadOnlySpan<(string Key, string Label, string CountStr, int Count, Color Col, double Frac, bool Active)> segs =
        [
            ("published", "Published", _pubCountStr, _publishedCount, cPub, _animFractions[0], isArticlesPage && _statusFilter == "published" && !_onlyUnreviewed),
            ("unreviewed", "Due review", _dueCountStr, dueCount, cDue, _animFractions[1], isArticlesPage && _onlyUnreviewed),
            ("review", "In review", _revCountStr, _inReviewCount, cReview, _animFractions[2], isArticlesPage && _statusFilter == "review"),
            ("draft", "Drafts", _draftCountStr, _draftCount, cDraft, _animFractions[3], isArticlesPage && _statusFilter == "draft"),
        ];

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);

        // 1. Top row: 4 clickable health chips
        float chipY = bounds.Top + 8f;
        float chipH = 26f;
        float chipGap = w >= 520f ? 6f : 4f;
        float chipW = MathF.Max(48f, (leftWidth - chipGap * 3f) / 4f);

        Span<CircleInstance> chipDots = stackalloc CircleInstance[4];
        for (int i = 0; i < 4; i++)
        {
            var seg = segs[i];
            float cx = bounds.Left + padX + i * (chipW + chipGap);
            var chipRect = new Rect(cx, chipY, chipW, chipH);
            bool hovered = string.Equals(_hoveredSegmentKey, seg.Key, StringComparison.Ordinal);

            if (seg.Active || hovered)
            {
                Color bg = seg.Active
                    ? ArcColor.LerpOklab(tokens.Surface, seg.Col, isDark ? 0.22 : 0.13)
                    : ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045);
                dc.FillRoundRect(new RoundRect(chipRect, 7f), bg);
                if (seg.Active)
                {
                    dc.StrokeRoundRect(
                        new RoundRect(new Rect(cx + 0.5f, chipY + 0.5f, chipW - 1f, chipH - 1f), 7f),
                        ArcColor.WithOpacity(seg.Col, isDark ? 0.55 : 0.42),
                        s_thinBorderStroke);
                }
            }

            chipDots[i] = new CircleInstance(new Point(cx + 8f, chipY + chipH * 0.5f), 3f, seg.Col);

            float tx = cx + 15f;
            float rightPad = 6f;
            float avail = chipW - (15f + rightPad);
            var valLayout = GetCachedText(engine, seg.CountStr, 11.5f, FontWeight.SemiBold, tabular: true, maxWidth: MathF.Max(14f, avail), ellipsis: false);
            float vx = cx + chipW - rightPad - valLayout.Width;
            float lblAvail = vx - tx - 4f;

            if (lblAvail >= 24f)
            {
                var lblLayout = GetCachedText(engine, seg.Label, 11.5f, seg.Active ? FontWeight.SemiBold : FontWeight.Medium, tabular: false, maxWidth: lblAvail, ellipsis: true);
                lblLayout.Paint(dc, new Point(tx, chipY + (chipH - lblLayout.Height) * 0.5f), seg.Active ? paintFg : paintSec);
                valLayout.Paint(dc, new Point(vx, chipY + (chipH - valLayout.Height) * 0.5f),
                    seg.Active || (seg.Key == "unreviewed" && seg.Count > 0) ? new Paint(seg.Col) : paintFg);
            }
            else if (avail > 14f)
            {
                valLayout.Paint(dc, new Point(tx, chipY + (chipH - valLayout.Height) * 0.5f), paintFg);
            }

            _segmentHits.Add(new SegmentHit(seg.Key, new Rect(cx - bounds.Left, chipY - bounds.Top, chipW, chipH)));
        }
        dc.FillCircles(chipDots);

        // 2. Bottom row: Proportional spring-animated status distribution bar
        float barY = bounds.Top + 42f;
        float barH = 10f;
        float barX = bounds.Left + padX;
        float barGap = 3f;
        dc.FillRoundRect(new RoundRect(new Rect(barX, barY, leftWidth, barH), 5f), tokens.SurfaceMuted);

        double fracTotal = 0;
        int nonZero = 0;
        for (int i = 0; i < 4; i++)
        {
            if (segs[i].Frac > 0.004)
            {
                fracTotal += segs[i].Frac;
                nonZero++;
            }
        }

        bool anyFilterActive = ActivePage == "articles" && (_statusFilter != "all" || _onlyUnreviewed);
        if (fracTotal > 0.001)
        {
            float usableW = MathF.Max(16f, leftWidth - Math.Max(0, nonZero - 1) * barGap);
            float cursorX = barX;
            for (int i = 0; i < 4; i++)
            {
                var seg = segs[i];
                if (seg.Frac <= 0.004) continue;

                float segW = MathF.Max(8f, (float)(seg.Frac / fracTotal) * usableW);
                if (cursorX + segW > barX + leftWidth) segW = MathF.Max(4f, barX + leftWidth - cursorX);

                bool hovered = string.Equals(_hoveredSegmentKey, seg.Key, StringComparison.Ordinal);
                bool dimmed = anyFilterActive && !seg.Active;
                float alpha = dimmed ? 0.28f : (seg.Active || hovered) ? 1f : 0.86f;

                dc.FillRoundRect(new RoundRect(new Rect(cursorX, barY, segW, barH), 5f), ArcColor.WithOpacity(seg.Col, alpha));
                if (hovered && !seg.Active)
                {
                    dc.StrokeRoundRect(new RoundRect(new Rect(cursorX - 0.5f, barY - 0.5f, segW + 1f, barH + 1f), 5.5f), tokens.Foreground, s_thinBorderStroke);
                }

                _segmentHits.Add(new SegmentHit(seg.Key, new Rect(cursorX - bounds.Left, barY - bounds.Top - 3f, segW, barH + 6f)));
                cursorX += segW + barGap;
            }
        }

        // 3. Right Side (wide): Selected Article 14-Day Daily Views Sparkline + Helpfulness
        if (showSpark)
        {
            float divX = bounds.Left + padX + leftWidth + 8f;
            dc.FillRect(new Rect(divX, bounds.Top + 10f, 1f, h - 20f), tokens.BorderSubtle);

            float sx = divX + 10f;
            float sw = sparkWidth - 10f;

            string leftLabel = _hoveredSparkIndex >= 0 && _hoveredSparkIndex < SparklineDays
                ? _sparkHoverLabel
                : _sparkDefaultLabel;
            var pctLbl = GetCachedText(engine, _sparkRightBadge, 10.5f, FontWeight.SemiBold, tabular: true, maxWidth: 72f, ellipsis: false);
            float hdrMaxW = MathF.Max(36f, sw - pctLbl.Width - 6f);
            var hdr = GetCachedText(engine, leftLabel, 10.5f, FontWeight.Medium, tabular: true, maxWidth: hdrMaxW, ellipsis: true);
            hdr.Paint(dc, new Point(sx, bounds.Top + 8f), _hoveredSparkIndex >= 0 ? paintFg : paintMuted);

            Color badgeColor = _sparkHelpfulPct.HasValue
                ? (_sparkHelpfulPct.Value < 85 ? tokens.Warning : tokens.Success)
                : tokens.TextMuted;
            pctLbl.Paint(dc, new Point(sx + sw - pctLbl.Width, bounds.Top + 8f), new Paint(badgeColor));

            // 14 vertical bars — batched base bars in 1 FillRoundRects command + accent/hovered bar
            float plotTop = bounds.Top + 26f;
            float plotH = 26f;
            float barGapX = 3f;
            float bw = MathF.Max(4f, (sw - barGapX * (SparklineDays - 1)) / SparklineDays);
            Color baseBar = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.22 : 0.16);
            Color hoverBar = tokens.Foreground;

            Span<Rect> baseBars = stackalloc Rect[SparklineDays];
            int baseCount = 0;
            Rect lastBarRect = default;
            Rect hoveredBarRect = default;
            bool hasHoveredNonLast = false;

            for (int i = 0; i < SparklineDays; i++)
            {
                float bx = sx + i * (bw + barGapX);
                float bh = MathF.Max(3f, (float)_animSpark[i] * plotH);
                float by = plotTop + (plotH - bh);
                var rect = new Rect(bx, by, bw, bh);

                if (i == SparklineDays - 1)
                {
                    lastBarRect = rect;
                }
                else if (i == _hoveredSparkIndex)
                {
                    hoveredBarRect = rect;
                    hasHoveredNonLast = true;
                }
                else
                {
                    baseBars[baseCount++] = rect;
                }

                _sparkHits.Add(new SparkHit(i, new Rect(bx - bounds.Left - 1f, plotTop - bounds.Top - 2f, bw + 2f, plotH + 4f)));
            }

            if (baseCount > 0) dc.FillRoundRects(baseBars[..baseCount], 2f, baseBar);
            if (hasHoveredNonLast) dc.FillRoundRect(new RoundRect(hoveredBarRect, 2f), hoverBar);
            dc.FillRoundRect(new RoundRect(lastBarRect, 2f), tokens.Accent);
        }

        dc.Restore();
    }

    // ----------------------------------------------------------------- Pointer & Keyboard Input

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

    private string? HitTestSegment(Point localPt)
    {
        for (int i = 0; i < _segmentHits.Count; i++)
        {
            if (_segmentHits[i].Rect.Contains(localPt)) return _segmentHits[i].Key;
        }
        return null;
    }

    private int HitTestSparkBar(Point localPt)
    {
        for (int i = 0; i < _sparkHits.Count; i++)
        {
            if (_sparkHits[i].Rect.Contains(localPt)) return _sparkHits[i].DayIndex;
        }
        return -1;
    }

    private void HandleCanvasPointerMove(PointerEvent e)
    {
        if (!TryToSurfaceLocal(e.Position, out var pt)) return;
        string? segHit = HitTestSegment(pt);
        int sparkHit = HitTestSparkBar(pt);

        if (!string.Equals(segHit, _hoveredSegmentKey, StringComparison.Ordinal) || sparkHit != _hoveredSparkIndex)
        {
            _hoveredSegmentKey = segHit;
            _hoveredSparkIndex = sparkHit;
            UpdateSparkHoverLabel();
            InvalidateSurfacePaint();
        }
    }

    private void HandleCanvasPointerLeave(PointerEvent _)
    {
        if (_hoveredSegmentKey is not null || _hoveredSparkIndex >= 0)
        {
            _hoveredSegmentKey = null;
            _hoveredSparkIndex = -1;
            _sparkHoverLabel = "";
            InvalidateSurfacePaint();
        }
    }

    private void HandleCanvasPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        if (!TryToSurfaceLocal(e.Position, out var pt)) return;

        string? hit = HitTestSegment(pt);
        if (hit is null) return;

        if (hit == "unreviewed")
        {
            if (ActivePage == "articles" && _onlyUnreviewed)
            {
                _onlyUnreviewed = false;
                _statusFilter = "all";
            }
            else
            {
                _navId = "articles";
                _statusFilter = "published";
                _onlyUnreviewed = true;
            }
            BumpSidebar();
            BumpHeader();
            BumpWorkspace();
            InvalidateSurfacePaint();
            return;
        }

        if (ActivePage == "articles" && _statusFilter == hit && !_onlyUnreviewed)
        {
            _statusFilter = "all";
        }
        else
        {
            _navId = "articles";
            _onlyUnreviewed = false;
            _statusFilter = hit;
        }
        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        InvalidateSurfacePaint();
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_workspaceMenuOpen)
            {
                e.PreventDefault();
                _workspaceMenuOpen = false;
                BumpSidebar();
                return;
            }
            if (_narrowInsightsOpen)
            {
                e.PreventDefault();
                SetNarrowInsightsOpen(false);
                return;
            }
            if (_narrowListOpen)
            {
                e.PreventDefault();
                SetNarrowListOpen(false);
                return;
            }
            if (_toast is not null)
            {
                e.PreventDefault();
                DismissToast();
                return;
            }
            if (!string.IsNullOrEmpty(_searchQuery))
            {
                e.PreventDefault();
                SetSearchQuery("");
                return;
            }
        }

        if (e.Target is Element el && (string.Equals(el.Tag, "input", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "textarea", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        // Alt+ArrowUp / Alt+ArrowDown reorders selected article when in site-order draggable mode
        if ((e.Key is "ArrowDown" or "ArrowUp") && e.Modifiers == KeyModifiers.Alt && ActivePage == "articles" && IsListDraggable())
        {
            e.PreventDefault();
            MoveArticle(_selectedArticleId, e.Key == "ArrowDown" ? 1 : -1);
            return;
        }

        if (e.Modifiers != KeyModifiers.None) return;

        if (e.Key == "/")
        {
            e.PreventDefault();
            if (ActivePage != "articles") Navigate("articles");
            _searchInputRef.Current?.Focus();
        }
        else if (e.Key is "n" or "N")
        {
            e.PreventDefault();
            CreateNewArticle();
        }
        else if ((e.Key is "ArrowDown" or "ArrowUp") && ActivePage == "articles")
        {
            var flat = GetVisibleArticles();
            if (flat.Count == 0) return;
            e.PreventDefault();
            int cur = flat.FindIndex(a => a.Id == _selectedArticleId);
            int next = cur < 0 ? 0 : Math.Clamp(cur + (e.Key == "ArrowDown" ? 1 : -1), 0, flat.Count - 1);
            SelectArticle(flat[next].Id);
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        InvalidateSurfacePaint();
        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        BumpInsights();
        BumpOverlay();
    }

    // ----------------------------------------------------------------- Query, Filter & Model Helpers

    private List<HelpCenterArticle> GetScopedArticles()
    {
        string? colId = ActiveCollectionId;
        var list = new List<HelpCenterArticle>(_articles.Count);
        for (int i = 0; i < _articles.Count; i++)
        {
            var a = _articles[i];
            if (colId is not null && !string.Equals(a.CategoryId, colId, StringComparison.Ordinal)) continue;
            if (_onlyMine && !string.Equals(a.Author.Name, s_jordan.Name, StringComparison.Ordinal)) continue;
            list.Add(a);
        }
        return list;
    }

    private (int All, int Published, int Draft, int Review) GetScopedCounts()
    {
        var scoped = GetScopedArticles();
        int pub = 0, draft = 0, rev = 0;
        for (int i = 0; i < scoped.Count; i++)
        {
            switch (scoped[i].Status)
            {
                case HelpCenterArticleStatus.Published: pub++; break;
                case HelpCenterArticleStatus.Draft: draft++; break;
                case HelpCenterArticleStatus.Review: rev++; break;
            }
        }
        return (scoped.Count, pub, draft, rev);
    }

    private bool IsGroupedMode() => _sortBy == "order" && string.IsNullOrWhiteSpace(_searchQuery);

    private bool IsListDraggable() => IsGroupedMode() && _statusFilter == "all" && !_onlyUnreviewed && !_onlyMine;

    private List<HelpCenterArticle> GetVisibleArticles()
    {
        var scoped = GetScopedArticles();
        var filtered = new List<HelpCenterArticle>(scoped.Count);
        for (int i = 0; i < scoped.Count; i++)
        {
            var a = scoped[i];
            if (_statusFilter != "all" && !StatusMatches(a.Status, _statusFilter)) continue;
            if (_onlyUnreviewed && (a.Status != HelpCenterArticleStatus.Published || IsReviewedThisQuarter(a))) continue;
            filtered.Add(a);
        }

        string q = _searchQuery.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            return new List<HelpCenterArticle>(SearchArticles(q, filtered));
        }

        if (_sortBy == "updated")
        {
            filtered.Sort(static (a, b) => ParseArticleDateOrd(b.Updated).CompareTo(ParseArticleDateOrd(a.Updated)));
        }
        else if (_sortBy == "views")
        {
            filtered.Sort(static (a, b) => b.Views.CompareTo(a.Views));
        }
        else if (_sortBy == "rating")
        {
            filtered.Sort(static (a, b) => (ComputeHelpfulnessPercent(a) ?? 101).CompareTo(ComputeHelpfulnessPercent(b) ?? 101));
        }
        else
        {
            // Site order: grouped by category sequence preserving intra-category order
            var ordered = new List<HelpCenterArticle>(filtered.Count);
            for (int c = 0; c < _categories.Count; c++)
            {
                string cid = _categories[c].Id;
                for (int i = 0; i < filtered.Count; i++)
                {
                    if (filtered[i].CategoryId == cid) ordered.Add(filtered[i]);
                }
            }
            return ordered;
        }

        return filtered;
    }

    private List<ArticleGroup> GetVisibleGroups()
    {
        var flat = GetVisibleArticles();
        var groups = new List<ArticleGroup>(_categories.Count);
        for (int c = 0; c < _categories.Count; c++)
        {
            var cat = _categories[c];
            var items = new List<HelpCenterArticle>();
            for (int i = 0; i < flat.Count; i++)
            {
                if (flat[i].CategoryId == cat.Id) items.Add(flat[i]);
            }
            if (items.Count > 0) groups.Add(new ArticleGroup(cat, items));
        }
        return groups;
    }

    private HelpCenterArticle? FindArticle(string id)
    {
        for (int i = 0; i < _articles.Count; i++)
        {
            if (string.Equals(_articles[i].Id, id, StringComparison.Ordinal)) return _articles[i];
        }
        return null;
    }

    private int FindArticleIndex(string id)
    {
        for (int i = 0; i < _articles.Count; i++)
        {
            if (string.Equals(_articles[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private void ReplaceArticleById(string id, HelpCenterArticle value)
    {
        int idx = FindArticleIndex(id);
        if (idx >= 0) _articles[idx] = value;
    }

    private HelpCenterCategory GetCategory(string id)
        => _categoryMap.TryGetValue(id, out var c) ? c : _categories[0];

    private string GetCurrentPageTitle()
    {
        if (ActivePage == "articles")
        {
            return ActiveCollectionId is { } cid ? GetCategory(cid).Name : "Articles";
        }
        if (ActivePage == "site")
        {
            if (_siteViewKind == "article" && _siteViewTargetId is not null)
            {
                var art = FindArticle(_siteViewTargetId);
                return art is not null && !string.IsNullOrWhiteSpace(art.Title) ? art.Title : "Untitled article";
            }
            if (_siteViewKind == "category" && _siteViewTargetId is not null)
            {
                return GetCategory(_siteViewTargetId).Name;
            }
            return "Help site";
        }
        return ActivePage == "insights" ? "Search insights" : "Feedback";
    }

    private void RefreshAllViews(bool animateCanvas)
    {
        RecomputeCachedStats();
        BumpSidebar();
        BumpHeader();
        BumpWorkspace();
        BumpInsights();
        BumpOverlay();
        UpdateCanvasTargets(snapImmediately: !animateCanvas);
    }

    private void ShowToast(ToastData toast)
    {
        _toast = toast;
        _announcement.Value = toast.Message;
        BumpToast();
    }

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpHeader() => _headerVersion.Value = _headerVersion.Peek() + 1;
    private void BumpWorkspace() => _workspaceVersion.Value = _workspaceVersion.Peek() + 1;
    private void BumpInsights() => _insightsVersion.Value = _insightsVersion.Peek() + 1;
    private void BumpOverlay() => _overlayVersion.Value = _overlayVersion.Peek() + 1;
    private void BumpToast() => _toastVersion.Value = _toastVersion.Peek() + 1;
    private void InvalidateSurfacePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ----------------------------------------------------------------- Cached TextLayout Helpers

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
        bool ellipsis)
    {
        int widthBucket = Math.Max(14, (int)MathF.Floor(maxWidth / 4f) * 4);
        var key = new TextCacheKey(text, widthBucket, (int)MathF.Round(fontSize * 10f), weight, tabular, ellipsis);
        if (_textCache.TryGetValue(key, out var cached)) return cached;
        if (_textCache.Count > 512) _textCache.Clear();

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

    // ----------------------------------------------------------------- Static Visual & Date Helpers

    private static string BuildSearchableBody(HelpCenterArticle a)
    {
        if (a.Editable && !string.IsNullOrEmpty(a.Body)) return a.Body.ToLowerInvariant();
        if (a.Sections.Count == 0) return "";
        var parts = new List<string>(a.Sections.Count * 3);
        for (int i = 0; i < a.Sections.Count; i++)
        {
            var sec = a.Sections[i];
            if (!string.IsNullOrEmpty(sec.Heading)) parts.Add(sec.Heading);
            for (int p = 0; p < sec.Paragraphs.Count; p++) parts.Add(sec.Paragraphs[p]);
            if (sec.Steps is not null)
            {
                for (int s = 0; s < sec.Steps.Count; s++) parts.Add(sec.Steps[s]);
            }
        }
        return string.Join(' ', parts).ToLowerInvariant();
    }

    private static bool TryParseArticleDate(string? text, out DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            date = default;
            return false;
        }
        return DateOnly.TryParseExact(text.Trim(), "MMM d, yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
            || DateOnly.TryParse(text.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static int ParseArticleDateOrd(string? text)
        => TryParseArticleDate(text, out var d) ? d.DayNumber : 0;

    private static string StripYear(string date)
    {
        int comma = date.IndexOf(',', StringComparison.Ordinal);
        return comma > 0 ? date[..comma] : date;
    }

    private static bool StatusMatches(HelpCenterArticleStatus status, string filter) => filter switch
    {
        "published" => status == HelpCenterArticleStatus.Published,
        "draft" => status == HelpCenterArticleStatus.Draft,
        "review" => status == HelpCenterArticleStatus.Review,
        _ => true,
    };

    private static string StatusLabel(HelpCenterArticleStatus status) => status switch
    {
        HelpCenterArticleStatus.Published => "Published",
        HelpCenterArticleStatus.Draft => "Draft",
        HelpCenterArticleStatus.Review => "In review",
        _ => "Published",
    };

    private static SvgDocument StatusIcon(HelpCenterArticleStatus status) => status switch
    {
        HelpCenterArticleStatus.Published => ArcIcons.Globe,
        HelpCenterArticleStatus.Draft => ArcIcons.PenLine,
        HelpCenterArticleStatus.Review => ArcIcons.Clock,
        _ => ArcIcons.Globe,
    };

    private static string StatusToneClass(HelpCenterArticleStatus status) => status switch
    {
        HelpCenterArticleStatus.Published => "text-success",
        HelpCenterArticleStatus.Review => "text-warning",
        _ => "text-muted",
    };

    private static string GetSortLabel(string sort) => sort switch
    {
        "updated" => "Last updated",
        "views" => "Most viewed",
        "rating" => "Least helpful",
        _ => "Site order",
    };

    private static SvgDocument CategoryIconDoc(string iconKey) => iconKey switch
    {
        "start" => s_iconRocket,
        "billing" => ArcIcons.CreditCard,
        "team" => ArcIcons.Users,
        "integrations" => s_iconPlug,
        "security" => ArcIcons.Shield,
        "troubleshooting" => ArcIcons.Wrench,
        _ => s_iconRocket,
    };

    private static SvgDocument? BrandIconDoc(string? brand) => brand switch
    {
        "slack" => s_brandSlack,
        "github" => s_brandGitHub,
        "google" => s_brandGoogle,
        "microsoft" => s_brandMicrosoft,
        _ => null,
    };

    private static Color ResolveToneColor(string tone, bool isDark) => tone switch
    {
        "teal" => isDark ? Oklch.ToColor(0.73, 0.13, 185) : Oklch.ToColor(0.50, 0.13, 185),
        "amber" => isDark ? Oklch.ToColor(0.77, 0.15, 72) : Oklch.ToColor(0.58, 0.16, 72),
        "violet" => isDark ? Oklch.ToColor(0.73, 0.16, 290) : Oklch.ToColor(0.52, 0.17, 290),
        "sky" => isDark ? Oklch.ToColor(0.74, 0.14, 232) : Oklch.ToColor(0.54, 0.15, 232),
        "green" => isDark ? Oklch.ToColor(0.73, 0.15, 152) : Oklch.ToColor(0.50, 0.15, 152),
        "rose" => isDark ? Oklch.ToColor(0.73, 0.16, 12) : Oklch.ToColor(0.54, 0.17, 12),
        "orchid" => isDark ? Oklch.ToColor(0.74, 0.16, 326) : Oklch.ToColor(0.54, 0.17, 326),
        _ => ArcThemeManager.PeekTokens().Accent,
    };

    private static Span CategoryIconSpan(HelpCenterCategory cat, string sizeClass = "size-4")
    {
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        string hex = Oklch.ToCssHex(ResolveToneColor(cat.Tone, isDark));
        return new Span
        {
            Class = "inline-flex shrink-0 items-center justify-center",
            Style = "color: " + hex + ";",
            Children = [BlockParts.Glyph(CategoryIconDoc(cat.Icon), sizeClass)],
        };
    }

    private static Div AvatarChip(string initials, string tone, int sizePx = 20)
    {
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        Color fg = ResolveToneColor(tone, isDark);
        Color bg = ArcColor.LerpOklab(ArcThemeManager.PeekTokens().Surface, fg, isDark ? 0.25 : 0.14);
        int fontSize = sizePx <= 20 ? 9 : 11;
        return new Div
        {
            Class = "inline-flex shrink-0 items-center justify-center rounded-full font-semibold select-none",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "width: {0}px; height: {0}px; background-color: {1}; color: {2}; font-size: {3}px;",
                sizePx,
                Oklch.ToCssHex(bg),
                Oklch.ToCssHex(fg),
                fontSize),
            Children = [new UIText(initials)],
        };
    }

    private static Div WorkspaceBadge(string brand, string tone, int sizePx = 24)
    {
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        Color fg = ResolveToneColor(tone, isDark);
        Color bg = ArcColor.LerpOklab(ArcThemeManager.PeekTokens().Surface, fg, isDark ? 0.26 : 0.16);
        return new Div
        {
            Class = "inline-flex shrink-0 items-center justify-center rounded-[7px] font-semibold select-none",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "width: {0}px; height: {0}px; background-color: {1}; color: {2}; font-size: 11px;",
                sizePx,
                Oklch.ToCssHex(bg),
                Oklch.ToCssHex(fg)),
            Children = [new UIText(brand.Length > 0 ? brand[..1].ToUpperInvariant() : "F")],
        };
    }

    private static Span StatusPill(HelpCenterArticleStatus status)
    {
        return new Span
        {
            Class = "inline-flex shrink-0 items-center gap-1.5 text-xs text-secondary whitespace-nowrap",
            Children =
            [
                BlockParts.Glyph(StatusIcon(status), BlockParts.Cn("size-3.5 shrink-0", StatusToneClass(status))),
                new UIText(StatusLabel(status)),
            ],
        };
    }

    private static SvgDocument ParseStrokeIcon(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");

    private static string ExtractSearchSnippet(HelpCenterArticle article, string query)
    {
        string[] terms = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(static t => t.Length > 1).ToArray();
        if (terms.Length > 0)
        {
            for (int i = 0; i < article.Sections.Count; i++)
            {
                var sec = article.Sections[i];
                for (int p = 0; p < sec.Paragraphs.Count; p++)
                {
                    string para = sec.Paragraphs[p];
                    string lower = para.ToLowerInvariant();
                    for (int t = 0; t < terms.Length; t++)
                    {
                        if (lower.Contains(terms[t], StringComparison.Ordinal)) return para;
                    }
                }
            }
        }
        return article.Summary;
    }

    // ----------------------------------------------------------------- Official 21-Article Dataset

    private static List<HelpCenterArticle> CreateDefaultArticles() =>
    [
        new(
            "create-workspace", "Create your first workspace", "start",
            "Name your workspace, pick a URL, and set up your first project.",
            "Oct 28, 2026", 2, HelpCenterArticleStatus.Published, 3120, new(212, 14), s_hannah,
            [
                new("create", "Create the workspace",
                [
                    "After you sign up, choose a name and a URL for your workspace. You can change both later in Settings, then General.",
                    "Your URL is where your team signs in, such as fernway.app/acme. Pick something short that your team will recognise.",
                ]),
                new("project", "Start a project",
                [
                    "Select New project, pick a template or start blank, and invite the people you work with.",
                ],
                [
                    "Select New project in the sidebar.",
                    "Choose Product launch, Client work, or Blank.",
                    "Name the project and choose who can see it.",
                    "Select Create project.",
                ]),
                new("next", "What to do next",
                [
                    "Invite your team, connect Slack so updates reach the right channel, and import any work you are moving from another tool.",
                ]),
            ],
            Reviewed: "Oct 28, 2026"),
        new(
            "invite-teammates", "Invite teammates to your workspace", "start",
            "Send invites by email or share a link, and choose what each person can do.",
            "Nov 9, 2026", 3, HelpCenterArticleStatus.Published, 4870, new(386, 22), s_hannah,
            [
                new("before", "Before you start",
                [
                    "Only workspace owners and admins can invite people. Members can request an invite, and an admin approves it from Settings, then Members.",
                    "Each invite uses a seat on paid plans. Guests do not use a seat and can only see the projects you share with them.",
                ]),
                new("email", "Invite by email",
                [
                    "Invites expire after 7 days. You can resend or revoke a pending invite at any time.",
                ],
                [
                    "Open Settings, then Members.",
                    "Select Invite people and enter one or more email addresses.",
                    "Choose a role for everyone on the list.",
                    "Select Send invites.",
                ]),
                new("link", "Share an invite link",
                [
                    "An invite link lets anyone with an allowed email domain join as a member. Turn on the link under Settings, then Members, then Invite link, and add your company domain.",
                    "Reset the link if it was shared somewhere it should not be. The old link stops working right away.",
                ]),
                new("roles", "Choose the right role",
                [
                    "Owners manage billing and can delete the workspace. Admins manage members and settings. Members create and edit projects. Guests only see what is shared with them.",
                    "You can change someone's role later from the Members list.",
                ]),
            ],
            Popular: true, Reviewed: "Nov 9, 2026"),
        new(
            "import-csv", "Import projects from a CSV file", "start",
            "Bring tasks, owners, and due dates over from a spreadsheet or another tool.",
            "Nov 11, 2026", 4, HelpCenterArticleStatus.Review, 640, new(31, 9), s_daniel,
            [
                new("prepare", "Prepare your file",
                [
                    "Use one row per task. Fernway reads the columns Title, Status, Assignee, Due date, and Project. Other columns become custom fields.",
                    "Dates work as 2026-11-30 or Nov 30, 2026. Assignees are matched by email.",
                ]),
                new("upload", "Upload and map columns",
                [
                    "Open Settings, then Import, and drop your file. Check how each column is mapped, then select Import tasks.",
                ],
                [
                    "Drop a CSV file up to 20 MB.",
                    "Match each column to a Fernway field.",
                    "Preview the first 10 rows.",
                    "Select Import tasks.",
                ]),
            ]),
        new(
            "keyboard-shortcuts", "Keyboard shortcuts", "start",
            "Move around Fernway and create work without leaving the keyboard.",
            "Sep 30, 2026", 2, HelpCenterArticleStatus.Published, 1980, new(140, 4), s_jordan,
            [
                new("navigate", "Navigate",
                [
                    "Press Command K to search everything. Press G then I to open your inbox, and G then P for projects.",
                ]),
                new("create", "Create and edit",
                [
                    "Press C to create a task anywhere. Press E to edit the selected task and Command Enter to save.",
                ]),
            ],
            Reviewed: "Sep 30, 2026"),
        new(
            "update-payment", "Update your payment method", "billing",
            "Change the card on file or switch to invoice billing for annual plans.",
            "Oct 21, 2026", 2, HelpCenterArticleStatus.Published, 2410, new(170, 18), s_sofia,
            [
                new("card", "Change the card on file",
                [
                    "Your new card is charged from the next billing date. We never store full card numbers.",
                ],
                [
                    "Open Settings, then Billing.",
                    "Select Update next to your current card.",
                    "Enter the new card details and select Save.",
                ]),
                new("invoice", "Pay by invoice",
                [
                    "Annual plans with 20 seats or more can pay by bank transfer. Contact us from this page and we will switch your workspace to invoice billing within one business day.",
                ]),
                new("failed", "If a payment fails",
                [
                    "We retry a failed payment three times over 10 days and email the billing contact each time. Your workspace stays fully available while we retry.",
                ]),
            ],
            Reviewed: "Oct 21, 2026"),
        new(
            "download-invoices", "Download invoices and receipts", "billing",
            "Find every invoice in one place and add your company details.",
            "Nov 3, 2026", 2, HelpCenterArticleStatus.Published, 3360, new(251, 12), s_sofia,
            [
                new("find", "Find your invoices",
                [
                    "Every invoice is listed under Settings, then Billing, then Invoices. Select Download to save a PDF, or Download all for a zip of the year.",
                ]),
                new("details", "Add company details",
                [
                    "Add your legal company name, address, and VAT number under Billing details. They appear on every invoice from then on.",
                    "Need a purchase order number on your invoices? Add it under Billing details, then Reference.",
                ]),
            ],
            Popular: true, Reviewed: "Nov 3, 2026"),
        new(
            "change-plan", "Change or cancel your plan", "billing",
            "Move between Starter, Business, and Enterprise, or cancel at the end of a term.",
            "Sep 12, 2026", 3, HelpCenterArticleStatus.Published, 2790, new(168, 41), s_sofia,
            [
                new("upgrade", "Upgrade",
                [
                    "Upgrades apply right away. We charge the difference for the rest of your billing period.",
                ]),
                new("downgrade", "Downgrade",
                [
                    "Downgrades apply at the end of your billing period. Features from the higher plan stay on until then.",
                ]),
                new("cancel", "Cancel",
                [
                    "Open Settings, then Billing, and select Cancel plan. Your workspace becomes read only at the end of the term and is kept for 90 days.",
                ]),
            ],
            Reviewed: "Sep 12, 2026"),
        new(
            "tax-id", "Add a VAT or tax ID", "billing",
            "Show your tax ID on invoices and apply reverse charge where it applies.",
            "Nov 12, 2026", 2, HelpCenterArticleStatus.Draft, 0, new(0, 0), s_jordan,
            [
                new("add", "Add your tax ID",
                [
                    "Open Settings, then Billing details, and enter your VAT or tax ID. We check EU VAT numbers against VIES before saving.",
                ]),
            ]),
        new(
            "roles", "Roles and permissions", "team",
            "What owners, admins, members, and guests can do.",
            "Oct 14, 2026", 4, HelpCenterArticleStatus.Published, 2205, new(160, 20), s_hannah,
            [
                new("overview", "Overview",
                [
                    "Every person in a workspace has one role. Roles decide who can manage billing, invite people, and change settings.",
                ]),
                new("admins", "Owners and admins",
                [
                    "Owners can do everything, including billing and deleting the workspace. Admins manage members, integrations, and security settings.",
                ]),
                new("guests", "Guests",
                [
                    "Guests are ideal for clients and contractors. They only see the projects you share with them and cannot browse the rest of the workspace.",
                ]),
            ],
            Reviewed: "Oct 14, 2026"),
        new(
            "guest-access", "Share a project with guests", "team",
            "Give clients and contractors access to one project without a paid seat.",
            "Oct 30, 2026", 2, HelpCenterArticleStatus.Published, 1460, new(98, 6), s_hannah,
            [
                new("share", "Invite a guest",
                [
                    "Open the project, select Share, and enter the guest's email. They can comment and edit tasks in that project only.",
                ]),
                new("remove", "Remove access",
                [
                    "Select Share again and choose Remove next to the guest. They lose access right away.",
                ]),
            ],
            Reviewed: "Oct 30, 2026"),
        new(
            "transfer-ownership", "Transfer workspace ownership", "team",
            "Hand the workspace to someone else before you leave the company.",
            "Nov 10, 2026", 2, HelpCenterArticleStatus.Review, 380, new(20, 5), s_jordan,
            [
                new("transfer", "Make someone else the owner",
                [
                    "Only the current owner can transfer ownership. Open Settings, then Members, choose an admin, and select Make owner. You become an admin.",
                ]),
            ]),
        new(
            "connect-slack", "Connect Slack", "integrations",
            "Get project updates in a channel and create tasks from messages.",
            "Nov 6, 2026", 4, HelpCenterArticleStatus.Published, 3940, new(290, 26), s_daniel,
            [
                new("install", "Install the app",
                [
                    "Open Settings, then Integrations, and select Connect next to Slack. Sign in to Slack and choose the workspace to connect.",
                ]),
                new("channels", "Send updates to a channel",
                [
                    "In any project, open the menu and select Notifications. Pick a channel and the events you want to post, such as new tasks, comments, and status changes.",
                ]),
                new("tasks", "Create tasks from messages",
                [
                    "Hover a Slack message, open More actions, and select Create task. The message and a link back to it are added to the task.",
                ]),
            ],
            Popular: true, Reviewed: "Nov 6, 2026", Brand: "slack"),
        new(
            "github", "Link GitHub pull requests", "integrations",
            "Show pull request status on tasks and close them when code merges.",
            "Oct 25, 2026", 3, HelpCenterArticleStatus.Published, 2650, new(201, 9), s_daniel,
            [
                new("connect", "Connect a repository",
                [
                    "Select Connect next to GitHub, install the Fernway app on your organization, and pick the repositories to share.",
                ]),
                new("link", "Link a pull request",
                [
                    "Add the task key, like WEB-214, to a branch name or pull request title. The task shows the pull request and its checks, and moves to Done when it merges.",
                ]),
            ],
            Reviewed: "Oct 25, 2026", Brand: "github"),
        new(
            "google-drive", "Attach files from Google Drive", "integrations",
            "Pick Drive files on any task and preview them without downloading.",
            "Sep 18, 2026", 2, HelpCenterArticleStatus.Published, 1720, new(104, 15), s_daniel,
            [
                new("connect", "Connect Drive",
                [
                    "Select Attach on a task, choose Google Drive, and sign in with your Google account. Fernway only sees the files you pick.",
                ]),
                new("access", "File access",
                [
                    "Teammates need access to the file in Drive to open it. Fernway shows a request access link when they do not.",
                ]),
            ],
            Reviewed: "Sep 18, 2026", Brand: "google"),
        new(
            "microsoft-teams", "Get updates in Microsoft Teams", "integrations",
            "Post project updates to a Teams channel and get a daily digest.",
            "Nov 11, 2026", 3, HelpCenterArticleStatus.Draft, 0, new(0, 0), s_jordan,
            [
                new("install", "Add the app",
                [
                    "Find Fernway in the Teams app store and select Add. Sign in with your Fernway account to connect.",
                ]),
            ],
            Brand: "microsoft"),
        new(
            "sso", "Set up single sign-on with SAML", "security",
            "Let your team sign in with Okta, Microsoft Entra ID, or Google Workspace.",
            "Nov 4, 2026", 6, HelpCenterArticleStatus.Published, 2980, new(230, 21), s_sofia,
            [
                new("requirements", "Requirements",
                [
                    "Single sign-on is available on the Business and Enterprise plans. You need to be a workspace owner and an admin in your identity provider.",
                    "Verify your email domain first, under Settings, then Security, then Domains.",
                ]),
                new("configure", "Configure your identity provider",
                [
                    "Create a new SAML application in your identity provider and paste the values from Settings, then Security, then Single sign-on.",
                ],
                [
                    "Copy the ACS URL and Entity ID from Fernway.",
                    "Paste them into a new SAML app in your provider.",
                    "Map the email attribute to the user's primary email.",
                    "Download the metadata XML from your provider.",
                ]),
                new("connect", "Connect Fernway",
                [
                    "Upload the metadata XML in Fernway and select Test connection. You will be asked to sign in through your provider once.",
                    "When the test passes, choose whether single sign-on is optional or required for everyone on your domain.",
                ]),
                new("enforce", "Enforce sign-in",
                [
                    "When single sign-on is required, people with a verified domain email can only sign in through your provider. Owners keep a backup password so you never lock yourself out.",
                ]),
            ],
            Popular: true, Reviewed: "Nov 4, 2026", Visibility: HelpCenterVisibility.Customers),
        new(
            "two-factor", "Turn on two-factor authentication", "security",
            "Protect your account with an authenticator app or a security key.",
            "Oct 8, 2026", 3, HelpCenterArticleStatus.Published, 2140, new(176, 7), s_jordan,
            [
                new("app", "Use an authenticator app",
                [
                    "Open Account, then Security, and select Turn on two-factor. Scan the code with your authenticator app and enter the six digit code it shows.",
                ]),
                new("key", "Add a security key",
                [
                    "Select Add security key and touch your key when your browser asks. You can register up to five keys.",
                ]),
                new("backup", "Save your backup codes",
                [
                    "Store your backup codes somewhere safe. Each code works once if you lose access to your phone.",
                ]),
            ],
            Reviewed: "Oct 8, 2026"),
        new(
            "export-data", "Export your workspace data", "security",
            "Download every project, task, and comment as JSON or CSV.",
            "Sep 22, 2026", 2, HelpCenterArticleStatus.Published, 1310, new(88, 11), s_sofia,
            [
                new("export", "Start an export",
                [
                    "Owners can export from Settings, then Security, then Export. We email a download link when the export is ready, usually within 15 minutes.",
                ]),
            ],
            Reviewed: "Sep 22, 2026"),
        new(
            "sync-issues", "Changes are not syncing", "troubleshooting",
            "What to check when edits do not appear for your teammates.",
            "Nov 8, 2026", 3, HelpCenterArticleStatus.Published, 3580, new(240, 52), s_jordan,
            [
                new("status", "Check the connection",
                [
                    "A small cloud icon in the sidebar shows your sync status. If it shows a slash, you are offline and changes are saved locally until you reconnect.",
                ]),
                new("refresh", "Refresh and sign in again",
                [
                    "Reload the page. If changes still do not appear, sign out and sign back in to refresh your session.",
                ]),
                new("network", "Firewalls and extensions",
                [
                    "Ad blockers, privacy extensions, and some office firewalls block the sync connection. Allow fernway.app and sync.fernway.app, or try a private window to confirm.",
                ]),
            ],
            Popular: true, Reviewed: "Nov 8, 2026"),
        new(
            "reset-password", "Reset your password", "troubleshooting",
            "Get back into your account when you cannot sign in.",
            "Aug 30, 2026", 1, HelpCenterArticleStatus.Published, 5120, new(410, 31), s_jordan,
            [
                new("reset", "Send a reset link",
                [
                    "On the sign-in page select Forgot password and enter your email. The link is valid for 30 minutes.",
                ]),
                new("sso", "Signing in with single sign-on",
                [
                    "If your company uses single sign-on, reset your password with your identity provider instead.",
                ]),
            ],
            Popular: true, Reviewed: "Aug 30, 2026"),
        new(
            "notifications-missing", "Notifications are not arriving", "troubleshooting",
            "Check your notification settings, email filters, and quiet hours.",
            "Nov 12, 2026", 2, HelpCenterArticleStatus.Review, 220, new(9, 6), s_jordan,
            [
                new("settings", "Check your settings",
                [
                    "Open Account, then Notifications, and make sure the events you care about are on for email or desktop.",
                ]),
                new("quiet", "Quiet hours",
                [
                    "Quiet hours hold notifications until the morning. Turn them off or change the hours under Account, then Notifications.",
                ]),
            ]),
    ];

    // ----------------------------------------------------------------- Internal Records

    private readonly record struct ArticleGroup(HelpCenterCategory Category, List<HelpCenterArticle> Items);
    private readonly record struct SegmentHit(string Key, Rect Rect);
    private readonly record struct SparkHit(int DayIndex, Rect Rect);
    private readonly record struct TextCacheKey(string Text, int WidthBucket, int SizeTenths, FontWeight Weight, bool Tabular, bool Ellipsis);
    private sealed record ToastData(string Message, Action? UndoAction = null);

    // ----------------------------------------------------------------- Isolated Leaf 1: Left Sidebar

    private sealed partial class SidebarLeaf : Component
    {
        public HelpCenter Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            int pubCount = owner.PublishedCount;
            int reviewedCount = owner.ReviewedThisQuarterCount;
            int dueCount = owner.UnreviewedLiveCount;
            int openFb = owner.OpenFeedbackCount;
            int reviewPct = pubCount > 0 ? (int)Math.Round(reviewedCount * 100.0 / pubCount, MidpointRounding.AwayFromZero) : 100;

            // 1. Workspace Switcher Header
            var wsBtn = new UIButton
            {
                Class = "flex w-full items-center gap-2.5 rounded-[9px] px-2 py-1.5 text-left hover:bg-surface-muted cursor-pointer transition-colors",
                OnClick = _ => { owner._workspaceMenuOpen = !owner._workspaceMenuOpen; owner.BumpSidebar(); },
                Children =
                [
                    WorkspaceBadge(owner.Brand, owner._activeWorkspace == "help" ? "amber" : "violet", 24),
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-semibold text-foreground truncate leading-tight", Children = [new UIText(owner._activeWorkspace == "help" ? owner.Brand + " Help" : owner.Brand + " Developers")] },
                            new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText(owner._activeWorkspace == "help" ? pubCount.ToString(CultureInfo.InvariantCulture) + " live articles" : "API docs, 48 articles")] },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 text-muted shrink-0"),
                ],
            };
            wsBtn.Attributes["type"] = "button";
            wsBtn.Attributes["data-slot"] = "arc-hc-workspace-trigger";

            var wsChildren = new NodeList { wsBtn };
            if (owner._workspaceMenuOpen)
            {
                wsChildren.Add(new Div
                {
                    Class = "mt-1 flex flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children =
                    [
                        WorkspaceOption(owner, "help", owner.Brand + " Help", "Help center, " + pubCount.ToString(CultureInfo.InvariantCulture) + " live articles", "amber"),
                        WorkspaceOption(owner, "dev", owner.Brand + " Developers", "API docs, 48 articles", "violet"),
                    ],
                });
            }

            var wsWrap = new Div
            {
                Class = "flex flex-col border-b border-border-subtle px-2.5 py-2 shrink-0",
                Children = wsChildren,
            };

            // 2. Primary Navigation
            var navList = new Div
            {
                Class = "flex flex-col gap-0.5 px-2 pt-2.5",
                Children =
                [
                    NavButton(owner, "articles", "Articles", ArcIcons.FileText, owner._articles.Count, owner._navId == "articles"),
                    NavButton(owner, "site", "Help site", ArcIcons.Globe, null, owner.ActivePage == "site"),
                    NavButton(owner, "insights", "Search insights", ArcIcons.ChartBar, owner._missedSearches.Count > 0 ? owner._missedSearches.Count : null, owner.ActivePage == "insights", warnBadge: owner._missedSearches.Count > 0),
                    NavButton(owner, "feedback", "Feedback", ArcIcons.MessageSquare, openFb > 0 ? openFb : null, owner.ActivePage == "feedback"),
                ],
            };

            // 3. Collections Section
            var colButtons = new NodeList();
            for (int i = 0; i < owner._categories.Count; i++)
            {
                var cat = owner._categories[i];
                string catId = cat.Id;
                int count = 0;
                for (int a = 0; a < owner._articles.Count; a++)
                {
                    if (owner._articles[a].CategoryId == catId) count++;
                }
                bool active = string.Equals(owner.ActiveCollectionId, catId, StringComparison.Ordinal);

                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex w-full h-8 items-center gap-2 rounded-[8px] px-2.5 text-left text-[13px] cursor-pointer transition-colors",
                        active ? "bg-surface-muted font-semibold text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => owner.Navigate("col:" + catId),
                    Children =
                    [
                        CategoryIconSpan(cat, "size-3.5"),
                        new Span { Class = "flex-1 truncate", Children = [new UIText(cat.Name)] },
                        new Span { Class = BlockParts.Cn("text-[11px] tabular-nums", active ? "text-secondary font-medium" : "text-muted"), Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))] },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-current"] = active ? "page" : null;
                btn.Attributes["data-slot"] = "arc-hc-col-" + catId;
                colButtons.Add(btn);
            }

            var collectionsSection = new Div
            {
                Class = "flex flex-col gap-0.5 px-2 pt-4 pb-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 px-2.5 pb-1 text-[11px] font-medium text-muted",
                        Children =
                        [
                            BlockParts.Glyph(s_iconLibrary, "size-3.5"),
                            new UIText("Collections"),
                        ],
                    },
                    new Div { Class = "flex flex-col gap-0.5", Children = colButtons },
                ],
            };

            var scrollBody = new Div
            {
                Class = "flex flex-1 flex-col min-h-0 overflow-y-auto",
                Children = [navList, collectionsSection],
            };

            // 4. Quarterly Review Footer Widget + Account
            var reviewFootChildren = new NodeList
            {
                new Span
                {
                    Class = "inline-flex min-w-0 items-center gap-1.5 text-[11.5px] text-muted truncate",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.CalendarCheck, "size-3.5 shrink-0"),
                        new Span
                        {
                            Class = "truncate",
                            Children = [new UIText(dueCount > 0 ? dueCount.ToString(CultureInfo.InvariantCulture) + (dueCount == 1 ? " article to check" : " articles to check") : "Every live article is checked")],
                        },
                    ],
                },
            };

            if (dueCount > 0)
            {
                var reviewBtn = new UIButton
                {
                    Class = "shrink-0 rounded-[6px] px-2 py-0.5 text-[11.5px] font-semibold text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.StartQuarterlyReview(),
                    Children = [new UIText("Review")],
                };
                reviewBtn.Attributes["type"] = "button";
                reviewBtn.Attributes["data-slot"] = "arc-hc-review-start";
                reviewFootChildren.Add(reviewBtn);
            }

            var reviewBox = new Div
            {
                Class = "flex flex-col gap-1.5 px-1 pb-2.5 border-b border-border-subtle",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-[12px]",
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground", Children = [new UIText("Quarterly review")] },
                            new Span { Class = "tabular-nums text-muted", Children = [new UIText(reviewPct.ToString(CultureInfo.InvariantCulture) + "%")] },
                        ],
                    },
                    new Div
                    {
                        Class = "h-[5px] w-full overflow-hidden rounded-full bg-surface-muted",
                        Children =
                        [
                            new Div
                            {
                                Class = BlockParts.Cn("h-full rounded-full", reviewPct >= 100 ? "bg-success" : "bg-accent"),
                                Style = "width: " + reviewPct.ToString(CultureInfo.InvariantCulture) + "%;",
                            },
                        ],
                    },
                    new Div { Class = "flex items-center justify-between gap-1 pt-0.5", Children = reviewFootChildren },
                ],
            };

            var mineBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "shrink-0 rounded-[6px] border px-1.5 py-0.5 text-[10.5px] font-medium cursor-pointer transition-colors",
                    owner._onlyMine ? "border-accent bg-accent-subtle text-accent" : "border-border text-muted hover:text-foreground"),
                OnClick = _ => owner.SetOnlyMine(!owner._onlyMine),
                Children = [new UIText("Mine")],
            };
            mineBtn.Attributes["type"] = "button";
            mineBtn.Attributes["aria-pressed"] = owner._onlyMine ? "true" : "false";
            mineBtn.Attributes["data-slot"] = "arc-hc-filter-mine";

            var accountRow = new Div
            {
                Class = "flex items-center gap-2 px-1 pt-2.5",
                Children =
                [
                    AvatarChip(s_jordan.Initials, s_jordan.Tone, 24),
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText(s_jordan.Name)] },
                            new Span { Class = "text-[10.5px] text-muted truncate leading-tight", Children = [new UIText(s_jordan.Email ?? "")] },
                        ],
                    },
                    mineBtn,
                ],
            };

            var footer = new Div
            {
                Class = "mt-auto flex flex-col border-t border-border-subtle p-2.5 shrink-0",
                Children = [reviewBox, accountRow],
            };

            var aside = new Div
            {
                Class = "hidden @[820px]:flex! w-[216px] shrink-0 flex-col border-r border-border-subtle bg-surface-raised/50 min-w-0 min-h-0 overflow-hidden",
                Children = [wsWrap, scrollBody, footer],
            };
            aside.Attributes["data-slot"] = "arc-hc-sidebar";
            return aside;
        }

        private static UIButton WorkspaceOption(HelpCenter owner, string id, string name, string detail, string tone)
        {
            bool active = owner._activeWorkspace == id;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full items-center gap-2 rounded-[7px] px-2 py-1.5 text-left cursor-pointer",
                    active ? "bg-surface-muted" : "hover:bg-surface-muted/70"),
                OnClick = _ => { owner._activeWorkspace = id; owner._workspaceMenuOpen = false; owner.BumpSidebar(); },
                Children =
                [
                    WorkspaceBadge(owner.Brand, tone, 20),
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(name)] },
                            new Span { Class = "text-[10.5px] text-muted truncate", Children = [new UIText(detail)] },
                        ],
                    },
                    active ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground shrink-0") : new Span(),
                ],
            };
            btn.Attributes["type"] = "button";
            return btn;
        }

        private static UIButton NavButton(HelpCenter owner, string id, string label, SvgDocument icon, int? count, bool active, bool warnBadge = false)
        {
            var children = new NodeList
            {
                BlockParts.Glyph(icon, active ? "size-3.5 text-foreground shrink-0" : "size-3.5 text-muted shrink-0"),
                new Span { Class = "flex-1 truncate", Children = [new UIText(label)] },
            };
            if (count.HasValue)
            {
                children.Add(new Span
                {
                    Class = BlockParts.Cn(
                        "text-[11px] tabular-nums",
                        warnBadge ? "font-semibold text-warning" : active ? "font-semibold text-foreground" : "text-muted"),
                    Children = [new UIText(count.Value.ToString(CultureInfo.InvariantCulture))],
                });
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full h-8 items-center gap-2 rounded-[8px] px-2.5 text-left text-[13px] cursor-pointer transition-colors",
                    active ? "bg-surface-muted font-semibold text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => owner.Navigate(id),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-current"] = active ? "page" : null;
            btn.Attributes["data-slot"] = "arc-hc-nav-" + id;
            return btn;
        }
    }

    // ----------------------------------------------------------------- Isolated Leaf 2: Top Header & Filter Toolbar

    private sealed partial class HeaderLeaf : Component
    {
        public HelpCenter Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            string page = owner.ActivePage;

            // Narrow container quick page switcher (@[820px]:hidden on block wrapper with no competing flex class)
            var narrowNav = new Div
            {
                Class = "@[820px]:hidden! border-b border-border-subtle shrink-0 overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1 px-3 py-1.5 overflow-x-auto",
                        Children =
                        [
                            NarrowTab(owner, "articles", "Articles"),
                            NarrowTab(owner, "site", "Help site"),
                            NarrowTab(owner, "insights", "Insights"),
                            NarrowTab(owner, "feedback", "Feedback"),
                        ],
                    },
                ],
            };

            // Breadcrumb & Title & Meta
            string crumbLabel;
            Action? crumbAction = null;
            string metaText;

            if (page == "articles")
            {
                var scoped = owner.GetScopedArticles();
                var visible = owner.GetVisibleArticles();
                if (owner.ActiveCollectionId is not null)
                {
                    crumbLabel = "Articles";
                    crumbAction = () => owner.Navigate("articles");
                }
                else
                {
                    crumbLabel = owner.Title;
                }
                metaText = visible.Count == scoped.Count
                    ? scoped.Count.ToString(CultureInfo.InvariantCulture) + " articles"
                    : visible.Count.ToString(CultureInfo.InvariantCulture) + " of " + scoped.Count.ToString(CultureInfo.InvariantCulture) + " articles";
            }
            else if (page == "site")
            {
                if (owner._siteViewKind == "home")
                {
                    crumbLabel = owner.Title;
                    metaText = owner.SiteUrl.Replace("https://", "", StringComparison.Ordinal).Replace("/articles", "", StringComparison.Ordinal);
                }
                else
                {
                    crumbLabel = "Help site";
                    crumbAction = () => owner.SetSiteView("home");
                    metaText = "";
                }
            }
            else if (page == "insights")
            {
                crumbLabel = owner.Title;
                metaText = "Updated 4 minutes ago";
            }
            else
            {
                crumbLabel = owner.Title;
                int openFb = owner.OpenFeedbackCount;
                metaText = openFb > 0 ? openFb.ToString(CultureInfo.InvariantCulture) + " open" : "All handled";
            }

            Node crumbNode;
            if (crumbAction is not null)
            {
                var cBtn = new UIButton
                {
                    Class = "inline-flex items-center text-[11px] font-medium text-muted hover:text-foreground cursor-pointer leading-none w-fit",
                    OnClick = _ => crumbAction(),
                    Children = [new UIText(crumbLabel)],
                };
                cBtn.Attributes["type"] = "button";
                cBtn.Attributes["data-slot"] = "arc-hc-breadcrumb";
                crumbNode = cBtn;
            }
            else
            {
                crumbNode = new Span
                {
                    Class = "text-[11px] font-medium text-muted leading-none",
                    Children = [new UIText(crumbLabel)],
                };
            }

            var titleChildren = new NodeList
            {
                new Span { Class = "text-[15px] font-semibold tracking-tight text-foreground truncate", Children = [new UIText(owner.GetCurrentPageTitle())] },
            };
            if (!string.IsNullOrEmpty(metaText))
            {
                titleChildren.Add(new Span { Class = "text-xs text-muted tabular-nums whitespace-nowrap", Children = [new UIText(metaText)] });
            }

            var leftGroup = new Div
            {
                Class = "flex flex-col gap-0.5 min-w-0",
                Children = [crumbNode, new Div { Class = "flex items-baseline gap-2.5 min-w-0", Children = titleChildren }],
            };

            // Header Right Actions
            var rightActions = new NodeList();
            if (page == "articles")
            {
                var insightsBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex h-8 items-center gap-1.5 rounded-[8px] border px-2.5 text-xs font-medium cursor-pointer transition-colors",
                        owner._insightsOpen ? "border-border bg-surface-muted text-foreground" : "border-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => owner.SetInsightsPanelOpen(!owner._insightsOpen),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.PanelRight, "size-3.5"),
                        new Span { Children = [new UIText("Insights")] },
                    ],
                };
                insightsBtn.Attributes["type"] = "button";
                insightsBtn.Attributes["data-slot"] = "arc-hc-insights-toggle";
                rightActions.Add(new Div { Class = "hidden @[1060px]:flex! shrink-0", Children = [insightsBtn] });

                var newBtn = new UIButton
                {
                    Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer transition-opacity shrink-0",
                    OnClick = _ => owner.CreateNewArticle(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                        new UIText("New article"),
                    ],
                };
                newBtn.Attributes["type"] = "button";
                newBtn.Attributes["data-slot"] = "arc-hc-new-article";
                rightActions.Add(newBtn);
            }
            else if (page == "site")
            {
                var copyBtn = new UIButton
                {
                    Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-transparent px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.CopyArticleLink(owner._siteViewKind == "article" ? owner._siteViewTargetId : null),
                    Children =
                    [
                        BlockParts.Glyph(owner._linkCopied ? ArcIcons.Check : ArcIcons.Link, "size-3.5"),
                        new UIText(owner._linkCopied ? "Copied" : "Copy link"),
                    ],
                };
                copyBtn.Attributes["type"] = "button";
                copyBtn.Attributes["data-slot"] = "arc-hc-site-copy-link";
                rightActions.Add(copyBtn);

                if (owner._siteViewKind == "article" && owner._siteViewTargetId is { } artId)
                {
                    var editBtn = new UIButton
                    {
                        Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer",
                        OnClick = _ => owner.OpenArticleInEditor(artId),
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.FileText, "size-3.5"),
                            new UIText("Edit"),
                        ],
                    };
                    editBtn.Attributes["type"] = "button";
                    editBtn.Attributes["data-slot"] = "arc-hc-site-edit";
                    rightActions.Add(editBtn);
                }
            }

            var topRow = new Div
            {
                Class = "flex items-center justify-between gap-3 px-4 py-2.5 shrink-0",
                Children = [leftGroup, new Div { Class = "flex items-center gap-1.5 shrink-0", Children = rightActions }],
            };

            // Sub-toolbar filter row
            Node? filterBar = page switch
            {
                "articles" => BuildArticlesFilterBar(owner),
                "insights" => BuildInsightsFilterBar(owner),
                "feedback" => BuildFeedbackFilterBar(owner),
                _ => null,
            };

            var headerChildren = new NodeList { narrowNav, topRow };
            if (filterBar is not null) headerChildren.Add(filterBar);

            var wrap = new Div
            {
                Class = "flex flex-col border-b border-border-subtle bg-surface shrink-0",
                Children = headerChildren,
            };
            wrap.Attributes["data-slot"] = "arc-hc-header";
            return wrap;
        }

        private static UIButton NarrowTab(HelpCenter owner, string pageId, string label)
        {
            bool active = owner.ActivePage == pageId;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "shrink-0 rounded-[7px] px-2.5 py-1 text-xs font-medium cursor-pointer",
                    active ? "bg-surface-muted text-foreground font-semibold" : "text-secondary hover:bg-surface-muted/60"),
                OnClick = _ => owner.Navigate(pageId),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-hc-narrow-nav-" + pageId;
            return btn;
        }

        private static Div BuildArticlesFilterBar(HelpCenter owner)
        {
            var counts = owner.GetScopedCounts();
            var segChildren = new NodeList
            {
                StatusTab(owner, "all", "All", counts.All),
                StatusTab(owner, "published", "Published", counts.Published),
                StatusTab(owner, "draft", "Drafts", counts.Draft),
                StatusTab(owner, "review", "In review", counts.Review),
            };
            var segmented = new Div
            {
                Class = "inline-flex max-w-full flex-wrap items-center gap-0.5 rounded-[9px] border border-border bg-surface-muted/60 p-0.5 shrink-0",
                Children = segChildren,
            };

            var rowChildren = new NodeList { segmented };

            if (owner._onlyUnreviewed)
            {
                var chip = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-[8px] bg-surface-muted px-2.5 text-xs text-foreground hover:bg-surface-muted/80 cursor-pointer shrink-0",
                    OnClick = _ => owner.SetOnlyUnreviewed(false),
                    Children = [new UIText("Not reviewed"), BlockParts.Glyph(ArcIcons.X, "size-3 text-muted")],
                };
                chip.Attributes["type"] = "button";
                chip.Attributes["data-slot"] = "arc-hc-chip-unreviewed";
                rowChildren.Add(chip);
            }

            if (owner._onlyMine)
            {
                var chip = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-[8px] bg-surface-muted px-2.5 text-xs text-foreground hover:bg-surface-muted/80 cursor-pointer shrink-0",
                    OnClick = _ => owner.SetOnlyMine(false),
                    Children = [new UIText("Mine"), BlockParts.Glyph(ArcIcons.X, "size-3 text-muted")],
                };
                chip.Attributes["type"] = "button";
                chip.Attributes["data-slot"] = "arc-hc-chip-mine";
                rowChildren.Add(chip);
            }

            // Search input
            bool hasQuery = !string.IsNullOrEmpty(owner._searchQuery);
            var searchInput = new UIInput
            {
                Ref = owner._searchInputRef,
                Value = owner._searchQuery,
                Placeholder = "Search articles",
                Class = "h-full w-full min-w-0 flex-1 border-0 bg-transparent p-0 text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e => owner.SetSearchQuery(e.Value),
            };
            searchInput.Attributes["data-slot"] = "arc-hc-search";
            searchInput.Attributes["aria-label"] = "Search articles";

            var searchBoxChildren = new NodeList
            {
                BlockParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0"),
                searchInput,
            };
            if (hasQuery)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-[5px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetSearchQuery(""),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["aria-label"] = "Clear search";
                clearBtn.Attributes["data-slot"] = "arc-hc-search-clear";
                searchBoxChildren.Add(clearBtn);
            }
            else
            {
                searchBoxChildren.Add(new Span
                {
                    Class = "inline-flex h-4 min-w-4 items-center justify-center rounded-[4px] border border-border bg-surface-muted px-1 text-[10px] font-medium text-muted select-none",
                    Children = [new UIText("/")],
                });
            }

            var searchWrap = new Div
            {
                Class = "flex flex-1 min-w-[140px] max-w-[240px] @[760px]:ml-auto! h-8 items-center gap-1.5 rounded-[8px] border border-border bg-background px-2.5 overflow-hidden focus-within:border-border-strong",
                Children = searchBoxChildren,
            };
            rowChildren.Add(searchWrap);

            // Sort cycle button
            var sortBtn = new UIButton
            {
                Class = "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => owner.CycleSort(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ArrowUpDown, "size-3.5 text-muted"),
                    new Span { Class = "hidden @[560px]:inline!", Children = [new UIText(GetSortLabel(owner._sortBy))] },
                ],
            };
            sortBtn.Attributes["type"] = "button";
            sortBtn.Attributes["aria-label"] = "Sort: " + GetSortLabel(owner._sortBy);
            sortBtn.Attributes["data-slot"] = "arc-hc-sort";
            rowChildren.Add(sortBtn);

            return new Div
            {
                Class = "flex flex-wrap items-center gap-2 px-4 pb-2.5 min-w-0 overflow-hidden",
                Children = rowChildren,
            };
        }

        private static UIButton StatusTab(HelpCenter owner, string value, string label, int count)
        {
            bool active = string.Equals(owner._statusFilter, value, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-6 items-center gap-1 rounded-[7px] px-2 text-xs cursor-pointer transition-colors",
                    active ? "bg-surface font-medium text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
                OnClick = _ => owner.SetStatusFilter(value),
                Children =
                [
                    new UIText(label),
                    new Span { Class = "text-[11px] tabular-nums text-muted", Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))] },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-hc-status-" + value;
            return btn;
        }

        private static Div BuildInsightsFilterBar(HelpCenter owner)
        {
            return new Div
            {
                Class = "flex items-center gap-2 px-4 pb-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-0.5 rounded-[9px] border border-border bg-surface-muted/60 p-0.5",
                        Children =
                        [
                            RangeTab(owner, "7d", "7 days"),
                            RangeTab(owner, "30d", "30 days"),
                            RangeTab(owner, "90d", "90 days"),
                        ],
                    },
                ],
            };
        }

        private static UIButton RangeTab(HelpCenter owner, string value, string label)
        {
            bool active = owner._insightsRange == value;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-6 items-center rounded-[7px] px-2.5 text-xs cursor-pointer",
                    active ? "bg-surface font-medium text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
                OnClick = _ => owner.SetInsightsRange(value),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-hc-range-" + value;
            return btn;
        }

        private static Div BuildFeedbackFilterBar(HelpCenter owner)
        {
            int open = owner.OpenFeedbackCount;
            int total = owner._feedback.Count;
            int resolved = total - open;

            return new Div
            {
                Class = "flex items-center gap-2 px-4 pb-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-0.5 rounded-[9px] border border-border bg-surface-muted/60 p-0.5",
                        Children =
                        [
                            FeedbackTab(owner, "open", "Open", open),
                            FeedbackTab(owner, "resolved", "Resolved", resolved),
                            FeedbackTab(owner, "all", "All", total),
                        ],
                    },
                ],
            };
        }

        private static UIButton FeedbackTab(HelpCenter owner, string value, string label, int count)
        {
            bool active = owner._feedbackFilter == value;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-6 items-center gap-1 rounded-[7px] px-2.5 text-xs cursor-pointer",
                    active ? "bg-surface font-medium text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
                OnClick = _ => owner.SetFeedbackFilter(value),
                Children =
                [
                    new UIText(label),
                    new Span { Class = "text-[11px] tabular-nums text-muted", Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))] },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-hc-fb-filter-" + value;
            return btn;
        }
    }

    // ----------------------------------------------------------------- Isolated Leaf 3: Main Workspace (4 Views)

    private sealed partial class WorkspaceLeaf : Component
    {
        public HelpCenter Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            return owner.ActivePage switch
            {
                "site" => BuildHelpSitePage(owner),
                "insights" => BuildSearchInsightsPage(owner),
                "feedback" => BuildFeedbackPage(owner),
                _ => BuildArticlesStudioPage(owner),
            };
        }

        // ---- Page 1: Articles Split (Desktop List Pane + Reader/Editor Pane) ----

        private static Div BuildArticlesStudioPage(HelpCenter owner)
        {
            var selected = owner.FindArticle(owner._selectedArticleId);

            // 1. Desktop Article List Pane (hidden when narrow list overlay is open to prevent duplicate slots)
            Node listPane = owner._narrowListOpen
                ? new Div { Class = "hidden" }
                : BuildArticleListPane(owner, isOverlay: false);

            // 2. Center Reader/Editor Pane (visible on both desktop & narrow)
            var readerPane = new Div
            {
                Class = "flex flex-1 flex-col min-w-0 min-h-0 bg-surface",
                Children = [selected is not null ? BuildReaderContent(owner, selected) : BuildReaderEmpty()],
            };
            readerPane.Attributes["data-slot"] = "arc-hc-reader";

            return new Div
            {
                Class = "flex flex-1 flex-row min-w-0 min-h-0 overflow-hidden",
                Children = [listPane, readerPane],
            };
        }

        internal static Div BuildArticleListPane(HelpCenter owner, bool isOverlay)
        {
            var flat = owner.GetVisibleArticles();
            bool grouped = owner.IsGroupedMode();
            bool draggable = owner.IsListDraggable();

            var listBodyChildren = new NodeList();
            if (isOverlay)
            {
                var doneBtn = new UIButton
                {
                    Class = "inline-flex h-7 shrink-0 items-center justify-center rounded-[7px] border border-border px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.SetNarrowListOpen(false),
                    Children = [new UIText("Done")],
                };
                doneBtn.Attributes["type"] = "button";
                doneBtn.Attributes["data-slot"] = "arc-hc-narrow-list-close";

                listBodyChildren.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2 border-b border-border-subtle px-2 pb-2 mb-2 shrink-0",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Articles (" + flat.Count.ToString(CultureInfo.InvariantCulture) + ")")] },
                        doneBtn,
                    ],
                });
            }

            if (flat.Count == 0)
            {
                listBodyChildren.Add(BuildEmptyArticlesState(owner));
            }
            else if (grouped)
            {
                var groups = owner.GetVisibleGroups();
                for (int g = 0; g < groups.Count; g++)
                {
                    var grp = groups[g];
                    var rowNodes = new NodeList();
                    for (int i = 0; i < grp.Items.Count; i++)
                    {
                        rowNodes.Add(BuildArticleRow(owner, grp.Items[i], showCategory: false, draggable, i, grp.Items.Count));
                    }

                    listBodyChildren.Add(new Div
                    {
                        Class = "flex flex-col gap-0.5 mb-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 px-2.5 py-1.5 text-xs font-medium text-secondary",
                                Children =
                                [
                                    CategoryIconSpan(grp.Category, "size-3.5"),
                                    new Span { Class = "truncate", Children = [new UIText(grp.Category.Name)] },
                                    new Span { Class = "text-[11px] tabular-nums text-muted font-normal", Children = [new UIText(grp.Items.Count.ToString(CultureInfo.InvariantCulture))] },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-0.5", Children = rowNodes },
                        ],
                    });
                }
            }
            else
            {
                for (int i = 0; i < flat.Count; i++)
                {
                    listBodyChildren.Add(BuildArticleRow(owner, flat[i], showCategory: true, draggable: false, i, flat.Count));
                }
            }

            if (draggable && flat.Count > 0)
            {
                listBodyChildren.Add(new Span
                {
                    Class = "px-2.5 pt-2 text-[11px] text-muted leading-snug",
                    Children = [new UIText("Use the reorder buttons, or press Alt with arrow keys, to set site order.")],
                });
            }

            var listPane = new Div
            {
                Class = isOverlay
                    ? "absolute inset-0 z-20 flex flex-col min-w-0 min-h-0 bg-surface overflow-y-auto px-2.5 py-2.5"
                    : "hidden @[640px]:flex! w-[244px] @[1160px]:w-[276px]! shrink-0 flex-col min-w-0 min-h-0 border-r border-border-subtle bg-surface overflow-y-auto px-2 py-2",
                Children = listBodyChildren,
            };
            listPane.Attributes["data-slot"] = isOverlay ? "arc-hc-narrow-list" : "arc-hc-article-list";
            return listPane;
        }

        private static Div BuildEmptyArticlesState(HelpCenter owner)
        {
            string q = owner._searchQuery.Trim();
            var actions = new NodeList();
            if (!string.IsNullOrEmpty(q) || owner._statusFilter != "all" || owner._onlyUnreviewed || owner._onlyMine)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-[7px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.ClearArticleFilters(),
                    Children = [new UIText("Clear filters")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-hc-clear-filters";
                actions.Add(clearBtn);
            }
            if (!string.IsNullOrEmpty(q))
            {
                string title = char.ToUpperInvariant(q[0]) + q[1..];
                var draftBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-[7px] bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer",
                    OnClick = _ => owner.CreateNewArticle(title),
                    Children = [new UIText("Draft \u201c" + q + "\u201d")],
                };
                draftBtn.Attributes["type"] = "button";
                draftBtn.Attributes["data-slot"] = "arc-hc-draft-from-search";
                actions.Add(draftBtn);
            }

            return new Div
            {
                Class = "flex flex-col items-center justify-center gap-1.5 px-4 py-12 text-center",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Search, "size-5 text-muted"),
                    new Span { Class = "text-xs font-medium text-foreground mt-1", Children = [new UIText(!string.IsNullOrEmpty(q) ? "No articles match \"" + q + "\"" : "No articles here")] },
                    new Span { Class = "text-[11.5px] text-muted", Children = [new UIText(!string.IsNullOrEmpty(q) ? "Try fewer words, or write the article people are looking for." : "Try another status or collection.")] },
                    new Div { Class = "flex flex-wrap items-center justify-center gap-2 mt-2", Children = actions },
                ],
            };
        }

        private static Div BuildArticleRow(HelpCenter owner, HelpCenterArticle article, bool showCategory, bool draggable, int indexInGroup, int groupCount)
        {
            bool selected = string.Equals(owner._selectedArticleId, article.Id, StringComparison.Ordinal);
            var cat = owner.GetCategory(article.CategoryId);
            int? helpful = ComputeHelpfulnessPercent(article);
            var brandDoc = BrandIconDoc(article.Brand);

            var metaItems = new NodeList();
            if (article.Status != HelpCenterArticleStatus.Published)
            {
                metaItems.Add(new Span
                {
                    Class = "inline-flex items-center gap-1 text-[11px] text-secondary",
                    Children =
                    [
                        BlockParts.Glyph(StatusIcon(article.Status), BlockParts.Cn("size-3", StatusToneClass(article.Status))),
                        new UIText(StatusLabel(article.Status)),
                    ],
                });
                metaItems.Add(new Span { Class = "text-muted/70", Children = [new UIText("\u00b7")] });
            }

            if (showCategory)
            {
                metaItems.Add(new Span { Class = "truncate", Children = [new UIText(cat.Name)] });
            }
            else
            {
                string firstName = article.Author.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
                metaItems.Add(new Span { Children = [new UIText(firstName)] });
            }
            metaItems.Add(new Span { Class = "text-muted/70", Children = [new UIText("\u00b7")] });
            metaItems.Add(new Span { Children = [new UIText(StripYear(article.Updated))] });

            var mainBtn = new UIButton
            {
                Class = "flex flex-1 min-w-0 items-center gap-2 text-left cursor-pointer outline-none",
                OnClick = _ => owner.SelectArticle(article.Id, closeNarrowList: true),
                Children =
                [
                    brandDoc is not null
                        ? BlockParts.Glyph(brandDoc, "size-4 shrink-0")
                        : BlockParts.Glyph(ArcIcons.FileText, "size-4 text-muted shrink-0"),
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-[12.5px] font-medium text-foreground truncate leading-snug", Children = [new UIText(string.IsNullOrWhiteSpace(article.Title) ? "Untitled article" : article.Title)] },
                            new Div { Class = "flex items-center gap-1 text-[11px] text-muted truncate", Children = metaItems },
                        ],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 flex-col items-end gap-0.5 tabular-nums",
                        Children =
                        [
                            new Span { Class = "text-[11.5px] text-secondary", Children = [new UIText(FormatCompactViews(article.Views))] },
                            new Span
                            {
                                Class = BlockParts.Cn("text-[11px]", helpful.HasValue && helpful.Value < 85 ? "text-warning font-medium" : "text-muted"),
                                Children = [new UIText(helpful.HasValue ? helpful.Value.ToString(CultureInfo.InvariantCulture) + "%" : "No votes")],
                            },
                        ],
                    },
                ],
            };
            mainBtn.Attributes["type"] = "button";
            mainBtn.Attributes["data-slot"] = "arc-hc-row-" + article.Id;

            var rowChildren = new NodeList { mainBtn };
            if (draggable && selected && groupCount > 1)
            {
                var moveBtns = new NodeList();
                if (indexInGroup > 0)
                {
                    var upBtn = new UIButton
                    {
                        Class = "inline-flex size-5 items-center justify-center rounded-[5px] text-muted hover:bg-surface hover:text-foreground cursor-pointer",
                        OnClick = _ => owner.MoveArticle(article.Id, -1),
                        Children = [BlockParts.Glyph(ArcIcons.ArrowUp, "size-3")],
                    };
                    upBtn.Attributes["type"] = "button";
                    upBtn.Attributes["aria-label"] = "Move article up";
                    upBtn.Attributes["data-slot"] = "arc-hc-move-up-" + article.Id;
                    moveBtns.Add(upBtn);
                }
                if (indexInGroup < groupCount - 1)
                {
                    var dnBtn = new UIButton
                    {
                        Class = "inline-flex size-5 items-center justify-center rounded-[5px] text-muted hover:bg-surface hover:text-foreground cursor-pointer",
                        OnClick = _ => owner.MoveArticle(article.Id, 1),
                        Children = [BlockParts.Glyph(ArcIcons.ArrowDown, "size-3")],
                    };
                    dnBtn.Attributes["type"] = "button";
                    dnBtn.Attributes["aria-label"] = "Move article down";
                    dnBtn.Attributes["data-slot"] = "arc-hc-move-down-" + article.Id;
                    moveBtns.Add(dnBtn);
                }
                rowChildren.Add(new Div { Class = "flex shrink-0 flex-col gap-0.5 pl-1", Children = moveBtns });
            }

            var row = new Div
            {
                Class = BlockParts.Cn(
                    "flex items-center gap-1 rounded-[9px] px-2 py-2 transition-colors",
                    selected ? "bg-surface-muted" : "hover:bg-surface-muted/50"),
                Children = rowChildren,
            };
            row.Attributes["data-selected"] = selected ? "true" : "false";
            return row;
        }

        internal static Div BuildReaderContent(HelpCenter owner, HelpCenterArticle article)
        {
            var cat = owner.GetCategory(article.CategoryId);

            // Reader Top Action Bar
            var barChildren = new NodeList();

            // Narrow-only list drawer toggle (wrapped in @[640px]:hidden block to avoid competing flex specificity)
            var listToggleBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetNarrowListOpen(true),
                Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-4")],
            };
            listToggleBtn.Attributes["type"] = "button";
            listToggleBtn.Attributes["aria-label"] = "Browse articles";
            listToggleBtn.Attributes["data-slot"] = "arc-hc-narrow-list-toggle";
            barChildren.Add(new Div { Class = "@[640px]:hidden! shrink-0", Children = [listToggleBtn] });

            var crumbBtn = new UIButton
            {
                Class = "inline-flex h-6 min-w-0 shrink items-center gap-1.5 rounded-[7px] px-1.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer overflow-hidden",
                OnClick = _ => owner.Navigate("col:" + cat.Id),
                Children = [CategoryIconSpan(cat, "size-3.5"), new Span { Class = "truncate", Children = [new UIText(cat.Name)] }],
            };
            crumbBtn.Attributes["type"] = "button";
            crumbBtn.Attributes["data-slot"] = "arc-hc-reader-category";
            barChildren.Add(crumbBtn);
            barChildren.Add(new Div { Class = "hidden @[520px]:block! shrink-0", Children = [StatusPill(article.Status)] });
            barChildren.Add(new Div { Class = "flex-1 min-w-1" });

            var copyBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer shrink-0",
                OnClick = _ => owner.CopyArticleLink(article.Id),
                Children = [BlockParts.Glyph(owner._linkCopied ? ArcIcons.Check : ArcIcons.Link, "size-3.5")],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["aria-label"] = "Copy article link";
            copyBtn.Attributes["data-slot"] = "arc-hc-copy-link";
            barChildren.Add(copyBtn);

            // Narrow/tablet insights drawer toggle (wrapped in @[1060px]:hidden block)
            var narrowInsightsBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetNarrowInsightsOpen(!owner._narrowInsightsOpen),
                Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-3.5")],
            };
            narrowInsightsBtn.Attributes["type"] = "button";
            narrowInsightsBtn.Attributes["aria-label"] = "Article insights";
            narrowInsightsBtn.Attributes["data-slot"] = "arc-hc-narrow-insights-toggle";
            barChildren.Add(new Div { Class = "@[1060px]:hidden! shrink-0", Children = [narrowInsightsBtn] });

            var previewBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer shrink-0",
                OnClick = _ => owner.PreviewArticle(article.Id),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Eye, "size-3.5 shrink-0"),
                    new Span { Class = "hidden @[560px]:inline!", Children = [new UIText("Preview")] },
                ],
            };
            previewBtn.Attributes["type"] = "button";
            previewBtn.Attributes["aria-label"] = "Preview";
            previewBtn.Attributes["data-slot"] = "arc-hc-preview";
            barChildren.Add(previewBtn);

            bool isPublished = article.Status == HelpCenterArticleStatus.Published;
            var pubBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-7 min-w-[68px] items-center justify-center rounded-[7px] px-2 text-xs font-medium cursor-pointer shrink-0",
                    isPublished ? "border border-border bg-surface text-foreground hover:bg-surface-muted" : "bg-accent text-accent-foreground hover:opacity-95"),
                OnClick = _ => owner.PublishArticle(article.Id, !isPublished),
                Children = [new UIText(isPublished ? "Unpublish" : "Publish")],
            };
            pubBtn.Attributes["type"] = "button";
            pubBtn.Attributes["data-slot"] = "arc-hc-publish-toggle";
            barChildren.Add(pubBtn);

            var readerBar = new Div
            {
                Class = "flex h-11 shrink-0 items-center gap-1.5 border-b border-border-subtle px-3 min-w-0 overflow-hidden",
                Children = barChildren,
            };

            // Article Body Content
            var titleInput = new UIInput
            {
                Value = article.Title,
                Placeholder = "Untitled article",
                Class = "w-full border-0 bg-transparent text-[20px] font-semibold tracking-tight text-foreground placeholder:text-muted outline-none rounded-[6px] px-1 -mx-1 hover:bg-surface-muted/50 focus:bg-surface-muted/40",
                OnInput = e => owner.UpdateArticle(article.Id, title: e.Value),
            };
            titleInput.Attributes["aria-label"] = "Article title";
            titleInput.Attributes["data-slot"] = "arc-hc-title-input";

            var byline = new Div
            {
                Class = "flex flex-wrap items-center gap-2 text-xs text-muted",
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex items-center gap-1.5 text-secondary",
                        Children = [AvatarChip(article.Author.Initials, article.Author.Tone, 20), new UIText(article.Author.Name)],
                    },
                    new Span { Children = [new UIText("\u00b7")] },
                    new Span { Children = [new UIText("Updated " + StripYear(article.Updated))] },
                    new Span { Children = [new UIText("\u00b7")] },
                    new Span
                    {
                        Class = "inline-flex items-center gap-1",
                        Children = [BlockParts.Glyph(ArcIcons.Clock, "size-3.5"), new UIText(article.Minutes.ToString(CultureInfo.InvariantCulture) + " min read")],
                    },
                ],
            };

            var bodyNodes = new NodeList { titleInput, byline };

            if (article.Editable)
            {
                var summaryInput = new UIInput
                {
                    Value = article.Summary,
                    Placeholder = "One line summary for search results",
                    Class = "w-full border-0 bg-transparent text-[14px] text-secondary placeholder:text-muted outline-none rounded-[6px] px-1 -mx-1 hover:bg-surface-muted/50",
                    OnInput = e => owner.UpdateArticle(article.Id, summary: e.Value),
                };
                summaryInput.Attributes["aria-label"] = "Summary";
                summaryInput.Attributes["data-slot"] = "arc-hc-summary-input";

                var bodyArea = new UITextArea
                {
                    Value = article.Body ?? "",
                    Placeholder = "Write the article. A blank line starts a new paragraph.",
                    Class = "w-full min-h-[220px] rounded-[8px] border border-border-subtle bg-background p-3 text-[13.5px] leading-relaxed text-foreground placeholder:text-muted outline-none focus:border-border-strong",
                    OnInput = e => owner.UpdateArticle(article.Id, body: e.Value),
                };
                bodyArea.Attributes["aria-label"] = "Article body";
                bodyArea.Attributes["data-slot"] = "arc-hc-body-input";

                bodyNodes.Add(summaryInput);
                bodyNodes.Add(bodyArea);
            }
            else
            {
                bodyNodes.Add(new Span { Class = "text-[14px] text-secondary leading-relaxed", Children = [new UIText(article.Summary)] });
                bodyNodes.Add(BuildArticleProse(article, owner._activeSectionId));
            }

            var scroll = new Div
            {
                Class = "flex-1 min-h-0 overflow-y-auto px-6 py-5",
                Children = [new Div { Class = "flex max-w-[600px] flex-col gap-3.5", Children = bodyNodes }],
            };

            return new Div
            {
                Class = "flex flex-1 flex-col min-w-0 min-h-0 bg-surface",
                Children = [readerBar, scroll],
            };
        }

        private static Div BuildArticleProse(HelpCenterArticle article, string? activeSectionId)
        {
            var secNodes = new NodeList();
            for (int i = 0; i < article.Sections.Count; i++)
            {
                var sec = article.Sections[i];
                bool highlighted = !string.IsNullOrEmpty(activeSectionId) && string.Equals(activeSectionId, sec.Id, StringComparison.Ordinal);
                var items = new NodeList();
                if (!string.IsNullOrEmpty(sec.Heading))
                {
                    items.Add(new Span
                    {
                        Class = BlockParts.Cn("text-[15px] font-semibold tracking-tight", highlighted ? "text-accent" : "text-foreground"),
                        Children = [new UIText(sec.Heading)],
                    });
                }
                for (int p = 0; p < sec.Paragraphs.Count; p++)
                {
                    items.Add(new Span
                    {
                        Class = "text-[13.5px] text-foreground/85 leading-relaxed",
                        Children = [new UIText(sec.Paragraphs[p])],
                    });
                }
                if (sec.Steps is { Count: > 0 })
                {
                    var stepRows = new NodeList();
                    for (int s = 0; s < sec.Steps.Count; s++)
                    {
                        stepRows.Add(new Div
                        {
                            Class = "flex items-baseline gap-2.5 text-[13.5px] text-foreground/85 leading-relaxed",
                            Children =
                            [
                                new Span { Class = "w-4 shrink-0 text-right text-xs font-medium tabular-nums text-muted", Children = [new UIText((s + 1).ToString(CultureInfo.InvariantCulture))] },
                                new Span { Class = "flex-1", Children = [new UIText(sec.Steps[s])] },
                            ],
                        });
                    }
                    items.Add(new Div { Class = "flex flex-col gap-1.5 pt-1", Children = stepRows });
                }

                secNodes.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "flex flex-col gap-2 rounded-[10px] transition-colors",
                        highlighted ? "bg-accent-subtle/20 px-3 py-2.5 -mx-3" : ""),
                    Children = items,
                });
            }
            return new Div { Class = "flex flex-col gap-5 pt-1.5", Children = secNodes };
        }

        private static Div BuildReaderEmpty() => new()
        {
            Class = "flex flex-1 flex-col items-center justify-center gap-2 text-muted",
            Children =
            [
                BlockParts.Glyph(ArcIcons.FileText, "size-5"),
                new Span { Class = "text-xs", Children = [new UIText("Pick an article to read it here.")] },
            ],
        };

        // ---- Page 2: Customer-Facing Help Site Preview ----

        private static Div BuildHelpSitePage(HelpCenter owner)
        {
            var published = owner._articles.Where(static a => a.Status == HelpCenterArticleStatus.Published).ToList();
            Node content = owner._siteViewKind switch
            {
                "category" => BuildSiteCategoryView(owner, published),
                "article" => BuildSiteArticleView(owner, published),
                _ => BuildSiteHomeView(owner, published),
            };

            var wrap = new Div
            {
                Class = "flex-1 min-h-0 overflow-y-auto px-5 py-6 bg-surface",
                Children = [new Div { Class = "mx-auto flex w-full max-w-[900px] flex-col gap-7 pb-6", Children = [content] }],
            };
            wrap.Attributes["data-slot"] = "arc-hc-site-view";
            return wrap;
        }

        private static Div BuildSiteHomeView(HelpCenter owner, List<HelpCenterArticle> published)
        {
            string sq = owner._siteSearchQuery;
            bool hasQuery = !string.IsNullOrWhiteSpace(sq);
            var matches = hasQuery ? SearchArticles(sq, published).Take(6).ToList() : new List<HelpCenterArticle>();

            var searchInput = new UIInput
            {
                Value = sq,
                Placeholder = "Search articles, like invite or SSO",
                Class = "h-full w-full min-w-0 flex-1 border-0 bg-transparent text-[14px] text-foreground placeholder:text-muted outline-none",
                OnInput = e => owner.SetSiteSearchQuery(e.Value),
            };
            searchInput.Attributes["aria-label"] = "Search help articles";
            searchInput.Attributes["data-slot"] = "arc-hc-site-search";

            var searchBoxChildren = new NodeList
            {
                BlockParts.Glyph(ArcIcons.Search, "size-4 text-muted shrink-0"),
                searchInput,
            };
            if (hasQuery)
            {
                var clr = new UIButton
                {
                    Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-[6px] text-muted hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.SetSiteSearchQuery(""),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                };
                clr.Attributes["type"] = "button";
                clr.Attributes["aria-label"] = "Clear search";
                searchBoxChildren.Add(clr);
            }

            var suggestionBtns = new NodeList { new Span { Class = "text-xs text-muted", Children = [new UIText("Try")] } };
            for (int i = 0; i < DefaultSuggestions.Count; i++)
            {
                string term = DefaultSuggestions[i];
                var sBtn = new UIButton
                {
                    Class = "inline-flex h-6 items-center rounded-full border border-border bg-surface px-2.5 text-xs text-secondary hover:border-border-strong hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetSiteSearchQuery(term),
                    Children = [new UIText(term)],
                };
                sBtn.Attributes["type"] = "button";
                sBtn.Attributes["data-slot"] = "arc-hc-site-suggest-" + i.ToString(CultureInfo.InvariantCulture);
                suggestionBtns.Add(sBtn);
            }

            var searchColChildren = new NodeList
            {
                new Div
                {
                    Class = "flex h-11 w-full items-center gap-2.5 rounded-[12px] border border-border bg-background px-3.5 shadow-resting focus-within:border-border-strong",
                    Children = searchBoxChildren,
                },
                new Div { Class = "flex flex-wrap items-center justify-center gap-1.5 pt-2", Children = suggestionBtns },
            };

            if (hasQuery)
            {
                var resNodes = new NodeList();
                if (matches.Count == 0)
                {
                    resNodes.Add(new Span { Class = "px-3 py-3 text-xs text-secondary", Children = [new UIText("No articles match \u201c" + sq.Trim() + "\u201d. Try fewer words.")] });
                }
                else
                {
                    for (int i = 0; i < matches.Count; i++)
                    {
                        var m = matches[i];
                        var cat = owner.GetCategory(m.CategoryId);
                        var brandDoc = BrandIconDoc(m.Brand);
                        var rBtn = new UIButton
                        {
                            Class = "flex w-full items-start gap-2.5 rounded-[9px] px-3 py-2 text-left hover:bg-surface-muted cursor-pointer",
                            OnClick = _ => { owner._siteSearchQuery = ""; owner.SetSiteView("article", m.Id); },
                            Children =
                            [
                                brandDoc is not null ? BlockParts.Glyph(brandDoc, "size-4 shrink-0 mt-0.5") : CategoryIconSpan(cat, "size-4"),
                                new Div
                                {
                                    Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                                    Children =
                                    [
                                        new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText(m.Title)] },
                                        new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(ExtractSearchSnippet(m, sq))] },
                                    ],
                                },
                                new Span { Class = "shrink-0 text-[11px] text-muted", Children = [new UIText(cat.Name)] },
                            ],
                        };
                        rBtn.Attributes["type"] = "button";
                        rBtn.Attributes["data-slot"] = "arc-hc-site-result-" + m.Id;
                        resNodes.Add(rBtn);
                    }
                }
                searchColChildren.Add(new Div
                {
                    Class = "mt-2 flex flex-col gap-0.5 rounded-[12px] border border-border bg-surface-raised p-1 shadow-floating text-left",
                    Children = resNodes,
                });
            }

            var hero = new Div
            {
                Class = "flex flex-col items-center gap-3.5 pt-3 text-center",
                Children =
                [
                    new Span { Class = "text-[26px] font-normal tracking-tight text-foreground leading-tight", Children = [new UIText(owner.Heading)] },
                    new Div { Class = "w-full max-w-[540px]", Children = searchColChildren },
                ],
            };

            // Browse by topic cards
            var topicCards = new NodeList();
            for (int i = 0; i < owner._categories.Count; i++)
            {
                var cat = owner._categories[i];
                string catId = cat.Id;
                int pubInCat = published.Count(a => a.CategoryId == catId);
                var card = new UIButton
                {
                    Class = "flex flex-col items-start gap-1.5 rounded-[12px] border border-border bg-surface-raised p-3.5 text-left hover:border-border-strong cursor-pointer transition-colors min-w-[200px] flex-1 basis-[240px]",
                    OnClick = _ => owner.SetSiteView("category", catId),
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center gap-2 text-[13px] font-medium text-foreground",
                            Children = [CategoryIconSpan(cat, "size-4"), new UIText(cat.Name)],
                        },
                        new Span { Class = "text-xs text-secondary leading-snug", Children = [new UIText(cat.Description)] },
                        new Span { Class = "mt-1 text-[11px] tabular-nums text-muted", Children = [new UIText(pubInCat.ToString(CultureInfo.InvariantCulture) + (pubInCat == 1 ? " article" : " articles"))] },
                    ],
                };
                card.Attributes["type"] = "button";
                card.Attributes["data-slot"] = "arc-hc-site-topic-" + catId;
                topicCards.Add(card);
            }

            var topicsSection = new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    new Span { Class = "text-[13px] font-medium text-secondary", Children = [new UIText("Browse by topic")] },
                    new Div { Class = "flex flex-row flex-wrap gap-2.5", Children = topicCards },
                ],
            };

            // Popular articles (top 6 by views)
            var popular = published.OrderByDescending(static a => a.Views).Take(6).ToList();
            var popRows = new NodeList();
            for (int i = 0; i < popular.Count; i++)
            {
                var a = popular[i];
                var cat = owner.GetCategory(a.CategoryId);
                popRows.Add(BuildSiteArticleRow(owner, a, cat.Name));
            }

            var popularSection = new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    new Span { Class = "text-[13px] font-medium text-secondary", Children = [new UIText("Popular articles")] },
                    new Div { Class = "flex flex-row flex-wrap gap-x-6 border-t border-border-subtle", Children = popRows },
                ],
            };

            // Still need help? Contact support banner
            var contactBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-8 items-center gap-1.5 rounded-[8px] px-3 text-xs font-medium cursor-pointer shrink-0",
                    owner._supportSent ? "border border-border bg-surface text-foreground" : "bg-accent text-accent-foreground hover:opacity-95"),
                OnClick = _ => owner.SendContactSupport(),
                Children = owner._supportSent
                    ? [BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-success"), new UIText("Request sent")]
                    : [new UIText("Contact support")],
            };
            contactBtn.Attributes["type"] = "button";
            contactBtn.Attributes["data-slot"] = "arc-hc-site-contact";

            var contactBanner = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-4 rounded-[12px] bg-surface-muted/70 px-5 py-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-[13.5px] font-medium text-foreground", Children = [new UIText("Still need help?")] },
                            new Span
                            {
                                Class = "text-xs text-muted",
                                Children = [new UIText(owner._supportSent ? "Request sent. We reply by email within one business day." : "The " + owner.Brand + " support team replies within one business day.")],
                            },
                        ],
                    },
                    contactBtn,
                ],
            };

            return new Div
            {
                Class = "flex flex-col gap-7",
                Children = [hero, topicsSection, popularSection, contactBanner],
            };
        }

        private static Div BuildSiteArticleRow(HelpCenter owner, HelpCenterArticle article, string subtext, bool gridItem = true)
        {
            var cat = owner.GetCategory(article.CategoryId);
            var brandDoc = BrandIconDoc(article.Brand);
            var btn = new UIButton
            {
                Class = "flex w-full items-center gap-3 rounded-[8px] px-2 py-2.5 text-left hover:bg-surface-muted/70 cursor-pointer",
                OnClick = _ => owner.SetSiteView("article", article.Id),
                Children =
                [
                    brandDoc is not null ? BlockParts.Glyph(brandDoc, "size-4 shrink-0") : CategoryIconSpan(cat, "size-4"),
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText(article.Title)] },
                            new Span { Class = "text-xs text-muted truncate", Children = [new UIText(subtext)] },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronRight, "size-4 text-muted shrink-0"),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-hc-site-article-" + article.Id;

            return new Div
            {
                Class = gridItem
                    ? "w-full min-w-[260px] flex-1 basis-[340px] border-b border-border-subtle"
                    : "w-full border-b border-border-subtle",
                Children = [btn],
            };
        }

        private static Div BuildSiteCategoryView(HelpCenter owner, List<HelpCenterArticle> published)
        {
            var cat = owner.GetCategory(owner._siteViewTargetId ?? "start");
            var items = published.Where(a => a.CategoryId == cat.Id).ToList();

            var backBtn = new UIButton
            {
                Class = "inline-flex w-fit items-center gap-1 rounded-[6px] px-1.5 py-1 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetSiteView("home"),
                Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("All topics")],
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["data-slot"] = "arc-hc-site-back-home";

            var rows = new NodeList();
            for (int i = 0; i < items.Count; i++) rows.Add(BuildSiteArticleRow(owner, items[i], items[i].Summary, gridItem: false));

            return new Div
            {
                Class = "flex max-w-[680px] flex-col gap-3",
                Children =
                [
                    backBtn,
                    new Span { Class = "text-[24px] font-normal tracking-tight text-foreground", Children = [new UIText(cat.Name)] },
                    new Span { Class = "text-[13.5px] text-secondary mb-2", Children = [new UIText(cat.Description)] },
                    items.Count > 0
                        ? new Div { Class = "flex flex-col border-t border-border-subtle", Children = rows }
                        : new Span { Class = "text-xs text-muted", Children = [new UIText("No published articles in this topic yet.")] },
                ],
            };
        }

        private static Div BuildSiteArticleView(HelpCenter owner, List<HelpCenterArticle> published)
        {
            var article = owner.FindArticle(owner._siteViewTargetId ?? "");
            if (article is null)
            {
                var backBtn = new UIButton
                {
                    Class = "inline-flex w-fit h-8 items-center rounded-[8px] border border-border px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.SetSiteView("home"),
                    Children = [new UIText("Back to help center")],
                };
                backBtn.Attributes["type"] = "button";
                return new Div
                {
                    Class = "flex flex-col gap-3",
                    Children = [new Span { Class = "text-sm text-secondary", Children = [new UIText("This article was moved or deleted.")] }, backBtn],
                };
            }

            var cat = owner.GetCategory(article.CategoryId);
            var helpCrumb = new UIButton
            {
                Class = "rounded-[6px] px-1.5 py-0.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetSiteView("home"),
                Children = [new UIText("Help")],
            };
            helpCrumb.Attributes["type"] = "button";

            var catCrumb = new UIButton
            {
                Class = "rounded-[6px] px-1.5 py-0.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetSiteView("category", cat.Id),
                Children = [new UIText(cat.Name)],
            };
            catCrumb.Attributes["type"] = "button";

            var mainChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center gap-1 text-muted",
                    Children = [helpCrumb, BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5"), catCrumb],
                },
            };

            if (article.Status != HelpCenterArticleStatus.Published)
            {
                mainChildren.Add(new Div
                {
                    Class = "w-fit rounded-[8px] bg-warning/15 px-3 py-1.5 text-xs text-warning font-medium",
                    Children = [new UIText("Preview of a " + StatusLabel(article.Status).ToLowerInvariant() + " article. Readers cannot see it yet.")],
                });
            }

            mainChildren.Add(new Span { Class = "text-[24px] font-normal tracking-tight text-foreground leading-tight", Children = [new UIText(string.IsNullOrWhiteSpace(article.Title) ? "Untitled article" : article.Title)] });
            mainChildren.Add(new Div
            {
                Class = "flex items-center gap-2 text-xs text-muted",
                Children =
                [
                    new Span { Children = [new UIText("Updated " + article.Updated)] },
                    new Span { Children = [new UIText("\u00b7")] },
                    new Span { Class = "inline-flex items-center gap-1", Children = [BlockParts.Glyph(ArcIcons.Clock, "size-3.5"), new UIText(article.Minutes.ToString(CultureInfo.InvariantCulture) + " min read")] },
                ],
            });
            mainChildren.Add(new Span { Class = "text-[14px] text-secondary leading-relaxed", Children = [new UIText(article.Summary)] });

            if (article.Editable)
            {
                var paras = (article.Body ?? "").Split(s_paraSeparators, StringSplitOptions.RemoveEmptyEntries);
                var pNodes = new NodeList();
                for (int i = 0; i < paras.Length; i++)
                {
                    pNodes.Add(new Span { Class = "text-[13.5px] text-foreground/85 leading-relaxed", Children = [new UIText(paras[i])] });
                }
                mainChildren.Add(new Div { Class = "flex flex-col gap-3", Children = pNodes });
            }
            else
            {
                mainChildren.Add(BuildArticleProse(article, owner._activeSectionId));
            }

            // Interactive "Was this article helpful?" widget
            mainChildren.Add(BuildSiteFeedbackWidget(owner, article.Id));

            // Related articles
            var related = published.Where(a => a.CategoryId == article.CategoryId && a.Id != article.Id).Take(3).ToList();
            if (related.Count > 0)
            {
                var relNodes = new NodeList();
                for (int i = 0; i < related.Count; i++)
                {
                    var r = related[i];
                    var rBtn = new UIButton
                    {
                        Class = "inline-flex items-center gap-1.5 rounded-[6px] px-2 py-1 -ml-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer w-fit",
                        OnClick = _ => owner.SetSiteView("article", r.Id),
                        Children = [new UIText(r.Title), BlockParts.Glyph(ArcIcons.ArrowUpRight, "size-3.5")],
                    };
                    rBtn.Attributes["type"] = "button";
                    relNodes.Add(rBtn);
                }
                mainChildren.Add(new Div
                {
                    Class = "flex flex-col gap-1.5 pt-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Related articles")] },
                        new Div { Class = "flex flex-col gap-0.5", Children = relNodes },
                    ],
                });
            }

            var layoutChildren = new NodeList
            {
                new Div { Class = "flex flex-1 min-w-0 max-w-[620px] flex-col gap-3.5", Children = mainChildren },
            };

            var headings = article.Sections.Where(static s => !string.IsNullOrEmpty(s.Heading)).ToList();
            if (headings.Count > 1)
            {
                var tocBtns = new NodeList();
                for (int i = 0; i < headings.Count; i++)
                {
                    var h = headings[i];
                    bool cur = owner._activeSectionId == h.Id;
                    var tBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "w-full rounded-[7px] px-2 py-1.5 text-left text-xs truncate cursor-pointer",
                            cur ? "bg-surface-muted font-medium text-foreground" : "text-secondary hover:bg-surface-muted/60 hover:text-foreground"),
                        OnClick = _ => owner.JumpToSection(h.Id),
                        Children = [new UIText(h.Heading)],
                    };
                    tBtn.Attributes["type"] = "button";
                    tocBtns.Add(tBtn);
                }
                layoutChildren.Add(new Div
                {
                    Class = "hidden @[920px]:flex! w-[196px] shrink-0 flex-col gap-2 pt-8",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("On this page")] },
                        new Div { Class = "flex flex-col gap-0.5 -mx-2", Children = tocBtns },
                    ],
                });
            }

            return new Div
            {
                Class = "flex flex-row items-start gap-10",
                Children = layoutChildren,
            };
        }

        private static Div BuildSiteFeedbackWidget(HelpCenter owner, string articleId)
        {
            string stage = owner._siteFeedbackStage.TryGetValue(articleId, out var st) ? st : "ask";

            Node inner;
            if (stage == "thanks")
            {
                inner = new Div
                {
                    Class = "inline-flex items-center gap-2 text-xs text-secondary",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Check, "size-4 text-success"),
                        new UIText("Thanks, your feedback reached the docs team."),
                    ],
                };
            }
            else if (stage == "comment")
            {
                string draft = owner._siteFeedbackDraft.TryGetValue(articleId, out var d) ? d : "";
                var area = new UITextArea
                {
                    Value = draft,
                    Placeholder = "Tell us what you were looking for",
                    Class = "w-full min-h-[72px] rounded-[9px] border border-border bg-background p-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-border-strong",
                    OnInput = e => { owner._siteFeedbackDraft[articleId] = e.Value; owner.BumpWorkspace(); },
                };
                area.Attributes["data-slot"] = "arc-hc-site-fb-comment";

                var backBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-[7px] px-2.5 text-xs text-secondary hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => { owner._siteFeedbackStage[articleId] = "ask"; owner.BumpWorkspace(); },
                    Children = [new UIText("Back")],
                };
                backBtn.Attributes["type"] = "button";

                var sendBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-[7px] bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer",
                    OnClick = _ => owner.SubmitSiteFeedback(articleId, false, draft),
                    Children = [new UIText("Send feedback")],
                };
                sendBtn.Attributes["type"] = "button";
                sendBtn.Attributes["data-slot"] = "arc-hc-site-fb-submit";

                inner = new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText("What was missing?")] },
                        area,
                        new Div { Class = "flex items-center justify-end gap-2", Children = [backBtn, sendBtn] },
                    ],
                };
            }
            else
            {
                var yesBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => owner.SubmitSiteFeedback(articleId, true),
                    Children = [BlockParts.Glyph(ArcIcons.ThumbsUp, "size-3.5"), new UIText("Yes")],
                };
                yesBtn.Attributes["type"] = "button";
                yesBtn.Attributes["data-slot"] = "arc-hc-site-fb-yes";

                var noBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => { owner._siteFeedbackStage[articleId] = "comment"; owner.BumpWorkspace(); },
                    Children = [BlockParts.Glyph(ArcIcons.ThumbsDown, "size-3.5"), new UIText("No")],
                };
                noBtn.Attributes["type"] = "button";
                noBtn.Attributes["data-slot"] = "arc-hc-site-fb-no";

                inner = new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3",
                    Children =
                    [
                        new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Was this article helpful?")] },
                        new Div { Class = "flex items-center gap-2", Children = [yesBtn, noBtn] },
                    ],
                };
            }

            return new Div
            {
                Class = "mt-2 rounded-[12px] border border-border bg-surface-raised px-4 py-3.5",
                Children = [inner],
            };
        }

        // ---- Page 3: Search Insights Analytics ----

        private static Div BuildSearchInsightsPage(HelpCenter owner)
        {
            double mult = owner._insightsRange switch
            {
                "7d" => 0.24,
                "90d" => 2.85,
                _ => 1.0,
            };
            int searchesTotal = (int)Math.Round(18420 * mult, MidpointRounding.AwayFromZero);
            int openedPct = owner._insightsRange == "7d" ? 73 : owner._insightsRange == "90d" ? 68 : 71;
            double noResPct = owner._insightsRange == "7d" ? 3.6 : owner._insightsRange == "90d" ? 4.9 : 4.2;
            int ticketsAvoided = (int)Math.Round(1312 * mult, MidpointRounding.AwayFromZero);
            int missedCount = owner._missedSearches.Count;

            var kpis = new Div
            {
                Class = "flex flex-row flex-wrap overflow-hidden rounded-[12px] border border-border bg-surface-raised",
                Children =
                [
                    KpiCell("Searches", searchesTotal.ToString("N0", CultureInfo.InvariantCulture), "+12% on last period", first: true),
                    KpiCell("Opened a result", openedPct.ToString(CultureInfo.InvariantCulture) + "%", "+3 points"),
                    KpiCell(
                        "No results",
                        noResPct.ToString("0.0", CultureInfo.InvariantCulture) + "%",
                        missedCount > 0 ? missedCount.ToString(CultureInfo.InvariantCulture) + (missedCount == 1 ? " query to cover" : " queries to cover") : "Every common search is covered",
                        warn: missedCount > 0),
                    KpiCell("Tickets avoided", ticketsAvoided.ToString("N0", CultureInfo.InvariantCulture), "Did not contact support"),
                ],
            };

            // No results card
            var missedRows = new NodeList();
            if (missedCount == 0)
            {
                missedRows.Add(new Div
                {
                    Class = "inline-flex items-center gap-2 text-xs text-secondary py-2",
                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-4 text-success"), new UIText("Every common search has an article.")],
                });
            }
            else
            {
                for (int i = 0; i < owner._missedSearches.Count; i++)
                {
                    var m = owner._missedSearches[i];
                    string q = m.Query;
                    int scaled = Math.Max(1, (int)Math.Round(m.Count * mult, MidpointRounding.AwayFromZero));
                    string lastStr = m.Last.StartsWith("Nov", StringComparison.OrdinalIgnoreCase) ? m.Last : m.Last.ToLowerInvariant();

                    var draftBtn = new UIButton
                    {
                        Class = "inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => owner.DraftFromMissedSearch(q),
                        Children = [BlockParts.Glyph(ArcIcons.PenLine, "size-3.5"), new UIText("Draft article")],
                    };
                    draftBtn.Attributes["type"] = "button";
                    draftBtn.Attributes["data-slot"] = "arc-hc-draft-missed-" + q.Replace(" ", "-", StringComparison.Ordinal);

                    missedRows.Add(new Div
                    {
                        Class = "flex items-center justify-between gap-3 rounded-[8px] px-2 py-2 hover:bg-surface-muted/50",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                                Children =
                                [
                                    new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText("\u201c" + m.Query + "\u201d")] },
                                    new Span { Class = "text-xs text-muted tabular-nums truncate", Children = [new UIText(scaled.ToString(CultureInfo.InvariantCulture) + " searches, last " + lastStr)] },
                                ],
                            },
                            draftBtn,
                        ],
                    });
                }
            }

            var missedCard = new Div
            {
                Class = "flex flex-1 min-w-[260px] basis-[320px] flex-col gap-2.5 rounded-[12px] border border-border bg-surface-raised p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-baseline justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("No results")] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText("Readers found nothing")] },
                        ],
                    },
                    new Div { Class = "flex flex-col -mx-2", Children = missedRows },
                ],
            };

            // Top searches card
            int maxSearch = owner._searches.Count > 0 ? owner._searches.Max(static s => s.Count) : 1;
            var topRows = new NodeList();
            for (int i = 0; i < owner._searches.Count; i++)
            {
                var sq = owner._searches[i];
                var linked = sq.ArticleId is not null ? owner.FindArticle(sq.ArticleId) : null;
                int scaled = (int)Math.Round(sq.Count * mult, MidpointRounding.AwayFromZero);
                int barPct = (int)Math.Round(sq.Count * 100.0 / Math.Max(1, maxSearch), MidpointRounding.AwayFromZero);
                int clickPct = (int)Math.Round(sq.ClickRate * 100.0, MidpointRounding.AwayFromZero);

                var rowBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-3 rounded-[8px] px-2 py-2 text-left hover:bg-surface-muted/70 cursor-pointer",
                    OnClick = _ => { if (sq.ArticleId is not null) owner.OpenArticleInEditor(sq.ArticleId); },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                            Children =
                            [
                                new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText("\u201c" + sq.Query + "\u201d")] },
                                new Span { Class = "text-xs text-muted truncate", Children = [new UIText(linked?.Title ?? "No top result")] },
                            ],
                        },
                        new Span { Class = "w-12 shrink-0 text-right text-xs tabular-nums text-secondary", Children = [new UIText(scaled.ToString("N0", CultureInfo.InvariantCulture))] },
                        new Div
                        {
                            Class = "hidden @[520px]:block! h-1 w-16 shrink-0 overflow-hidden rounded-full bg-surface-muted",
                            Children = [new Div { Class = "h-full rounded-full bg-accent/75", Style = "width: " + barPct.ToString(CultureInfo.InvariantCulture) + "%;" }],
                        },
                        new Span
                        {
                            Class = BlockParts.Cn("w-9 shrink-0 text-right text-xs tabular-nums", sq.ClickRate < 0.6 ? "text-warning font-medium" : "text-secondary"),
                            Children = [new UIText(clickPct.ToString(CultureInfo.InvariantCulture) + "%")],
                        },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-hc-top-search-" + sq.Query.Replace(" ", "-", StringComparison.Ordinal);
                topRows.Add(rowBtn);
            }

            var topCard = new Div
            {
                Class = "flex flex-[1.35] min-w-[280px] basis-[380px] flex-col gap-2.5 rounded-[12px] border border-border bg-surface-raised p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-baseline justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Top searches")] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText("Opened a result")] },
                        ],
                    },
                    new Div { Class = "flex flex-col -mx-2", Children = topRows },
                ],
            };

            var wrap = new Div
            {
                Class = "flex-1 min-h-0 overflow-y-auto px-5 py-5 bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-4 pb-6",
                        Children =
                        [
                            kpis,
                            new Div { Class = "flex flex-row flex-wrap items-start gap-4", Children = [missedCard, topCard] },
                        ],
                    },
                ],
            };
            wrap.Attributes["data-slot"] = "arc-hc-insights-view";
            return wrap;
        }

        private static Div KpiCell(string label, string value, string delta, bool first = false, bool warn = false)
        {
            return new Div
            {
                Class = BlockParts.Cn(
                    "flex flex-1 min-w-[140px] basis-[160px] flex-col gap-1 px-4 py-3.5",
                    first ? "" : "border-l border-border-subtle"),
                Children =
                [
                    new Span { Class = "text-xs text-muted", Children = [new UIText(label)] },
                    new Span { Class = "text-[22px] font-semibold tracking-tight text-foreground tabular-nums leading-tight", Children = [new UIText(value)] },
                    new Span { Class = BlockParts.Cn("text-xs truncate", warn ? "text-warning font-medium" : "text-muted"), Children = [new UIText(delta)] },
                ],
            };
        }

        // ---- Page 4: Reader Feedback Inbox ----

        private static Div BuildFeedbackPage(HelpCenter owner)
        {
            var visible = owner._feedback.Where(f => owner._feedbackFilter switch
            {
                "open" => !f.Resolved,
                "resolved" => f.Resolved,
                _ => true,
            }).ToList();

            // Open by article summary aside
            var byArticleMap = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < owner._feedback.Count; i++)
            {
                var f = owner._feedback[i];
                if (!f.Resolved)
                {
                    byArticleMap[f.ArticleId] = byArticleMap.TryGetValue(f.ArticleId, out int c) ? c + 1 : 1;
                }
            }
            var byArticle = byArticleMap
                .Select(kv => (Article: owner.FindArticle(kv.Key), Count: kv.Value))
                .Where(static x => x.Article is not null)
                .OrderByDescending(static x => x.Count)
                .ToList();

            var asideRows = new NodeList();
            if (byArticle.Count == 0)
            {
                asideRows.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("Nothing open.")] });
            }
            else
            {
                for (int i = 0; i < byArticle.Count; i++)
                {
                    var art = byArticle[i].Article!;
                    int cnt = byArticle[i].Count;
                    int pct = ComputeHelpfulnessPercent(art) ?? 0;
                    var btn = new UIButton
                    {
                        Class = "flex w-full items-center justify-between gap-2 rounded-[8px] px-2 py-1.5 text-left hover:bg-surface-muted/70 cursor-pointer",
                        OnClick = _ => owner.OpenArticleInEditor(art.Id),
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                                Children =
                                [
                                    new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(art.Title)] },
                                    new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(pct.ToString(CultureInfo.InvariantCulture) + "% helpful")] },
                                ],
                            },
                            new Span { Class = "text-xs font-medium tabular-nums text-secondary", Children = [new UIText(cnt.ToString(CultureInfo.InvariantCulture))] },
                        ],
                    };
                    btn.Attributes["type"] = "button";
                    asideRows.Add(btn);
                }
            }

            var asideCard = new Div
            {
                Class = "w-full @[920px]:w-[276px]! @[920px]:shrink-0! flex flex-col gap-2.5 rounded-[12px] border border-border bg-surface-raised p-4",
                Children =
                [
                    new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText("Open by article")] },
                    new Div { Class = "flex flex-col -mx-2", Children = asideRows },
                ],
            };

            Node mainList;
            if (visible.Count == 0)
            {
                mainList = new Div
                {
                    Class = "flex flex-1 flex-col items-center justify-center gap-1.5 py-14 text-center",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Check, "size-5 text-muted"),
                        new Span { Class = "text-sm font-medium text-foreground mt-1", Children = [new UIText(owner._feedbackFilter == "open" ? "Inbox zero" : "Nothing here yet")] },
                        new Span { Class = "text-xs text-muted", Children = [new UIText(owner._feedbackFilter == "open" ? "Every reader comment has been handled." : "Resolved comments show up here.")] },
                    ],
                };
            }
            else
            {
                var itemNodes = new NodeList();
                for (int i = 0; i < visible.Count; i++)
                {
                    var item = visible[i];
                    var art = owner.FindArticle(item.ArticleId);

                    var footChildren = new NodeList
                    {
                        new Span
                        {
                            Class = BlockParts.Cn("inline-flex items-center gap-1 text-xs", item.Helpful ? "text-success" : "text-danger"),
                            Children =
                            [
                                BlockParts.Glyph(item.Helpful ? ArcIcons.ThumbsUp : ArcIcons.ThumbsDown, "size-3.5"),
                                new UIText(item.Helpful ? "Helpful" : "Not helpful"),
                            ],
                        },
                    };
                    if (art is not null)
                    {
                        var linkBtn = new UIButton
                        {
                            Class = "inline-flex min-w-0 items-center gap-1 rounded-[6px] px-1.5 py-0.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                            OnClick = _ => owner.OpenArticleInEditor(art.Id),
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.MessageSquare, "size-3 text-muted shrink-0"),
                                new Span { Class = "truncate", Children = [new UIText(art.Title)] },
                            ],
                        };
                        linkBtn.Attributes["type"] = "button";
                        linkBtn.Attributes["data-slot"] = "arc-hc-fb-article-" + item.Id;
                        footChildren.Add(linkBtn);
                    }

                    var toggleBtn = new UIButton
                    {
                        Class = "inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => owner.ToggleFeedbackResolved(item.Id),
                        Children = item.Resolved
                            ? [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Reopen")]
                            : [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Resolve")],
                    };
                    toggleBtn.Attributes["type"] = "button";
                    toggleBtn.Attributes["data-slot"] = "arc-hc-fb-toggle-" + item.Id;

                    itemNodes.Add(new Div
                    {
                        Class = "flex items-start gap-3 border-b border-border-subtle py-3.5 px-1",
                        Children =
                        [
                            AvatarChip(item.Initials, item.Tone, 28),
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col gap-1",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-wrap items-center gap-1.5 text-xs",
                                        Children =
                                        [
                                            new Span { Class = "font-medium text-foreground", Children = [new UIText(item.Name)] },
                                            new Span { Class = "text-muted", Children = [new UIText(item.Company)] },
                                            new Span { Class = "text-muted/70", Children = [new UIText("\u00b7")] },
                                            new Span { Class = "text-muted", Children = [new UIText(item.Date)] },
                                        ],
                                    },
                                    new Span { Class = "text-[13px] text-foreground leading-relaxed", Children = [new UIText(item.Comment)] },
                                    new Div { Class = "flex flex-wrap items-center gap-2.5 pt-0.5", Children = footChildren },
                                ],
                            },
                            toggleBtn,
                        ],
                    });
                }

                mainList = new Div
                {
                    Class = "flex flex-1 min-w-[280px] flex-col border-t border-border-subtle",
                    Children = itemNodes,
                };
            }

            var wrap = new Div
            {
                Class = "flex-1 min-h-0 overflow-y-auto px-5 py-5 bg-surface",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-row flex-wrap items-start gap-6 pb-6",
                        Children = [mainList, asideCard],
                    },
                ],
            };
            wrap.Attributes["data-slot"] = "arc-hc-feedback-view";
            return wrap;
        }
    }

    // ----------------------------------------------------------------- Isolated Leaf 4: Desktop Docked Article Insights Panel

    private sealed partial class InsightsPanelLeaf : Component
    {
        public HelpCenter Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (owner.ActivePage != "articles" || !owner._insightsOpen || owner._narrowInsightsOpen)
            {
                return new Div { Class = "hidden" };
            }

            var panel = new Div
            {
                Class = "hidden @[1060px]:flex! w-[276px] shrink-0 flex-col border-l border-border-subtle bg-surface-raised/40 min-w-0 min-h-0 overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-1 min-h-0 flex-col overflow-y-auto min-w-0",
                        Children = [BuildInsightsBody(owner, isOverlay: false)],
                    },
                ],
            };
            panel.Attributes["data-slot"] = "arc-hc-insights-panel";
            return panel;
        }

        internal static Div BuildInsightsBody(HelpCenter owner, bool isOverlay)
        {
            var article = owner.FindArticle(owner._selectedArticleId);
            if (article is null)
            {
                return new Div
                {
                    Class = "p-5 text-xs text-muted",
                    Children = [new UIText("Pick an article to see how readers use it.")],
                };
            }

            var sections = new NodeList();

            if (isOverlay)
            {
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetNarrowInsightsOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close insights";
                closeBtn.Attributes["data-slot"] = "arc-hc-narrow-insights-close";

                sections.Add(new Div
                {
                    Class = "flex items-center justify-between border-b border-border-subtle px-4 py-2.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Article insights")] },
                        closeBtn,
                    ],
                });
            }

            // 1. On this page TOC
            var headings = article.Editable
                ? new List<HelpCenterArticleSection>()
                : article.Sections.Where(static s => !string.IsNullOrEmpty(s.Heading)).ToList();
            if (headings.Count > 1)
            {
                var tocRows = new NodeList();
                for (int i = 0; i < headings.Count; i++)
                {
                    var h = headings[i];
                    bool cur = owner._activeSectionId == h.Id;
                    var btn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "w-full rounded-[7px] px-2 py-1 text-left text-xs truncate cursor-pointer",
                            cur ? "bg-surface-muted font-medium text-foreground" : "text-secondary hover:bg-surface-muted/60 hover:text-foreground"),
                        OnClick = _ => owner.JumpToSection(h.Id),
                        Children = [new UIText(h.Heading)],
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["data-slot"] = "arc-hc-toc-" + h.Id;
                    tocRows.Add(btn);
                }
                sections.Add(PanelSection("On this page", new Div { Class = "flex flex-col gap-0.5 -mx-2", Children = tocRows }));
            }

            // 2. Last 30 days KPIs
            int? pct = ComputeHelpfulnessPercent(article);
            var statsBody = new Div
            {
                Class = "flex flex-row gap-4 min-w-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-[11px] leading-normal text-muted", Children = [new UIText("Views")] },
                            new Span { Class = "text-[18px] font-semibold tracking-tight leading-tight text-foreground tabular-nums", Children = [new UIText(article.Views.ToString("N0", CultureInfo.InvariantCulture))] },
                            new Span { Class = "text-[11px] leading-normal text-muted", Children = [new UIText(article.Views > 0 ? "Last 30 days" : "Not on the help site yet")] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-1 min-w-0 flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-[11px] leading-normal text-muted", Children = [new UIText("Helpful")] },
                            new Span { Class = "text-[18px] font-semibold tracking-tight leading-tight text-foreground tabular-nums", Children = [new UIText(pct.HasValue ? pct.Value.ToString(CultureInfo.InvariantCulture) + "%" : "No votes")] },
                            new Div
                            {
                                Class = BlockParts.Cn("h-1 w-full overflow-hidden rounded-full my-0.5", pct.HasValue ? "bg-danger/30" : "bg-surface-muted"),
                                Children = [new Div { Class = "h-full rounded-full bg-success", Style = "width: " + (pct ?? 0).ToString(CultureInfo.InvariantCulture) + "%;" }],
                            },
                            new Div
                            {
                                Class = "inline-flex items-center gap-1.5 text-[11px] tabular-nums text-muted",
                                Children =
                                [
                                    BlockParts.Glyph(ArcIcons.ThumbsUp, "size-3"),
                                    new UIText(article.Votes.Up.ToString(CultureInfo.InvariantCulture)),
                                    BlockParts.Glyph(ArcIcons.ThumbsDown, "size-3 ml-1"),
                                    new UIText(article.Votes.Down.ToString(CultureInfo.InvariantCulture)),
                                ],
                            },
                        ],
                    },
                ],
            };
            sections.Add(PanelSection("Last 30 days", statsBody));

            // 3. Searches that land here
            var landing = owner._searches.Where(s => s.ArticleId == article.Id).ToList();
            if (landing.Count > 0)
            {
                var leadRows = new NodeList();
                for (int i = 0; i < landing.Count; i++)
                {
                    leadRows.Add(new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-xs",
                        Children =
                        [
                            new Span { Class = "text-secondary truncate", Children = [new UIText("\u201c" + landing[i].Query + "\u201d")] },
                            new Span { Class = "text-muted tabular-nums shrink-0", Children = [new UIText(landing[i].Count.ToString("N0", CultureInfo.InvariantCulture))] },
                        ],
                    });
                }
                sections.Add(PanelSection("Searches that land here", new Div { Class = "flex flex-col gap-1.5", Children = leadRows }));
            }

            // 4. Details (Collection cycle, Visibility toggle, Owner, Reviewed)
            var cat = owner.GetCategory(article.CategoryId);
            int nextCatIdx = (owner._categories.FindIndex(c => c.Id == cat.Id) + 1) % owner._categories.Count;
            string nextCatId = owner._categories[nextCatIdx].Id;

            var catBtn = new UIButton
            {
                Class = "flex flex-1 min-w-0 h-7 items-center gap-1.5 rounded-[7px] px-2 -mx-2 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => owner.UpdateArticle(article.Id, categoryId: nextCatId),
                Children =
                [
                    CategoryIconSpan(cat, "size-3.5"),
                    new Span { Class = "flex-1 truncate text-left", Children = [new UIText(cat.Name)] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted shrink-0"),
                ],
            };
            catBtn.Attributes["type"] = "button";
            catBtn.Attributes["data-slot"] = "arc-hc-detail-collection";

            var visEveryone = VisibilityBtn(owner, article, HelpCenterVisibility.Public, "Everyone");
            var visCustomers = VisibilityBtn(owner, article, HelpCenterVisibility.Customers, "Customers");
            var visSeg = new Div
            {
                Class = "flex flex-1 min-w-0 items-center gap-0.5 rounded-[8px] border border-border bg-surface-muted/60 p-0.5 overflow-hidden",
                Children = [visEveryone, visCustomers],
            };

            bool reviewed = IsReviewedThisQuarter(article);
            var reviewAction = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-6 items-center gap-1 rounded-[6px] px-2 text-[11.5px] font-medium shrink-0",
                    reviewed ? "text-muted" : "text-foreground hover:bg-surface-muted cursor-pointer"),
                OnClick = _ => owner.MarkReviewed(article.Id),
                Children = reviewed
                    ? [BlockParts.Glyph(ArcIcons.Check, "size-3 text-success"), new UIText("This quarter")]
                    : [new UIText("Mark reviewed")],
            };
            reviewAction.Attributes["type"] = "button";
            reviewAction.Attributes["aria-disabled"] = reviewed ? "true" : null;
            reviewAction.Attributes["data-slot"] = "arc-hc-mark-reviewed";

            var detailsBody = new Div
            {
                Class = "flex flex-col gap-2.5 text-xs",
                Children =
                [
                    DetailRow("Collection", catBtn),
                    DetailRow("Visible to", visSeg),
                    DetailRow("Owner", new Span { Class = "inline-flex items-center gap-1.5 text-foreground truncate", Children = [AvatarChip(article.Author.Initials, article.Author.Tone, 18), new UIText(article.Author.Name)] }),
                    DetailRow("Reviewed", new Div
                    {
                        Class = "flex flex-1 min-w-0 items-center justify-between gap-1",
                        Children =
                        [
                            new Span { Class = BlockParts.Cn("truncate", reviewed ? "text-foreground" : "text-warning font-medium"), Children = [new UIText(article.Reviewed is not null ? StripYear(article.Reviewed) : "Never")] },
                            reviewAction,
                        ],
                    }),
                ],
            };
            sections.Add(PanelSection("Details", detailsBody));

            // 5. Reader comments (open for this article)
            var openComments = owner._feedback.Where(f => f.ArticleId == article.Id && !f.Resolved).ToList();
            var fbNodes = new NodeList();
            if (openComments.Count == 0)
            {
                fbNodes.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("No open comments on this article.")] });
            }
            else
            {
                for (int i = 0; i < openComments.Count; i++)
                {
                    var c = openComments[i];
                    var resBtn = new UIButton
                    {
                        Class = "inline-flex w-fit items-center gap-1 rounded-[6px] px-1.5 py-0.5 -ml-1.5 text-[11.5px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => owner.ToggleFeedbackResolved(c.Id),
                        Children = [BlockParts.Glyph(ArcIcons.Check, "size-3"), new UIText("Resolve")],
                    };
                    resBtn.Attributes["type"] = "button";
                    resBtn.Attributes["data-slot"] = "arc-hc-panel-resolve-" + c.Id;

                    fbNodes.Add(new Div
                    {
                        Class = "flex flex-col gap-1 pb-2.5 border-b border-border-subtle last:border-b-0 last:pb-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 text-xs",
                                Children =
                                [
                                    AvatarChip(c.Initials, c.Tone, 18),
                                    new Span { Class = "font-medium text-foreground truncate", Children = [new UIText(c.Name)] },
                                    new Span { Class = "ml-auto text-[11px] text-muted shrink-0", Children = [new UIText(c.Date)] },
                                ],
                            },
                            new Span { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(c.Comment)] },
                            resBtn,
                        ],
                    });
                }
            }

            var allFbBtn = new UIButton
            {
                Class = "inline-flex w-fit items-center gap-1 rounded-[6px] px-1.5 py-1 -ml-1.5 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer mt-1",
                OnClick = _ => { owner._feedbackFilter = "open"; owner.Navigate("feedback"); },
                Children = [new UIText("All feedback"), BlockParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
            };
            allFbBtn.Attributes["type"] = "button";
            allFbBtn.Attributes["data-slot"] = "arc-hc-panel-all-feedback";
            fbNodes.Add(allFbBtn);

            sections.Add(PanelSection("Reader comments (" + openComments.Count.ToString(CultureInfo.InvariantCulture) + ")", new Div { Class = "flex flex-col gap-2", Children = fbNodes }, isLast: true));

            return new Div { Class = "flex flex-col shrink-0 min-w-0 pb-4", Children = sections };
        }

        private static UIButton VisibilityBtn(HelpCenter owner, HelpCenterArticle article, HelpCenterVisibility vis, string label)
        {
            bool active = article.Visibility == vis;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex-1 min-w-0 h-6 rounded-[6px] px-1.5 text-[11px] cursor-pointer text-center truncate",
                    active ? "bg-surface font-medium text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
                OnClick = _ => owner.UpdateArticle(article.Id, visibility: vis),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-hc-vis-" + (vis == HelpCenterVisibility.Public ? "public" : "customers");
            return btn;
        }

        private static Div DetailRow(string label, Node control) => new()
        {
            Class = "flex items-center gap-2 min-h-[26px] min-w-0",
            Children =
            [
                new Span { Class = "w-[58px] shrink-0 text-muted", Children = [new UIText(label)] },
                new Div { Class = "flex flex-1 min-w-0 items-center overflow-hidden", Children = [control] },
            ],
        };

        private static Div PanelSection(string title, Node body, bool isLast = false) => new()
        {
            Class = BlockParts.Cn("flex flex-col shrink-0 gap-2.5 px-4 py-3.5 min-w-0", isLast ? "" : "border-b border-border-subtle"),
            Children =
            [
                new Span { Class = "text-xs font-medium leading-normal text-secondary", Children = [new UIText(title)] },
                body,
            ],
        };
    }

    // ----------------------------------------------------------------- Isolated Leaf 5: Narrow Viewport Overlays (Mounted AFTER Main Panes)

    private sealed partial class NarrowOverlayLeaf : Component
    {
        public HelpCenter Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (owner.ActivePage != "articles") return new Div { Class = "hidden" };

            var overlays = new NodeList();

            if (owner._narrowListOpen)
            {
                overlays.Add(WorkspaceLeaf.BuildArticleListPane(owner, isOverlay: true));
            }

            if (owner._narrowInsightsOpen)
            {
                overlays.Add(new Div
                {
                    Class = "absolute inset-0 z-20 bg-scrim/25",
                    OnClick = _ => owner.SetNarrowInsightsOpen(false),
                });

                var drawer = new Div
                {
                    Class = "absolute top-0 right-0 bottom-0 z-30 flex w-[320px] max-w-full flex-col border-l border-border bg-surface shadow-floating min-w-0 overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-1 min-h-0 flex-col overflow-y-auto min-w-0",
                            Children = [InsightsPanelLeaf.BuildInsightsBody(owner, isOverlay: true)],
                        },
                    ],
                };
                drawer.Attributes["data-slot"] = "arc-hc-narrow-insights";
                overlays.Add(drawer);
            }

            return overlays.Count == 0 ? new Div { Class = "hidden" } : new Fragment { Children = overlays };
        }
    }

    // ----------------------------------------------------------------- Isolated Leaf 6: Floating Undo / Status Toast

    private sealed partial class ToastLeaf : Component
    {
        public HelpCenter Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var toast = Owner._toast;
            if (toast is null) return new Fragment();

            var children = new NodeList
            {
                BlockParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-success"),
                new Span { Class = "truncate pr-1.5 text-xs font-medium", Children = [new UIText(toast.Message)] },
            };

            if (toast.UndoAction is not null)
            {
                var undoBtn = new UIButton
                {
                    Class = "inline-flex shrink-0 items-center gap-1 rounded-[7px] bg-background/15 px-2 py-1 text-xs font-semibold text-background hover:bg-background/25 cursor-pointer",
                    OnClick = _ => Owner.UndoLastAction(),
                    Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3"), new UIText("Undo")],
                };
                undoBtn.Attributes["type"] = "button";
                undoBtn.Attributes["data-slot"] = "arc-hc-toast-undo";
                children.Add(undoBtn);
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-[7px] text-background/75 hover:bg-background/15 hover:text-background cursor-pointer",
                OnClick = _ => Owner.DismissToast(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Dismiss";
            closeBtn.Attributes["data-slot"] = "arc-hc-toast-close";
            children.Add(closeBtn);

            var pill = new Div
            {
                Class = "pointer-events-auto flex max-w-[calc(100%-32px)] items-center gap-1.5 rounded-[10px] bg-foreground pl-3 pr-1.5 py-1.5 text-background shadow-floating",
                Children = children,
            };
            pill.Attributes["role"] = "status";
            pill.Attributes["data-slot"] = "arc-hc-toast";

            return new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-4 z-40 flex justify-center",
                Children = [pill],
            };
        }
    }
}
