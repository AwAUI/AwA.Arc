using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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

namespace AwA.Arc.Blocks;

/// <summary>Legacy catalog product entry retained for backwards compatibility.</summary>
public sealed record CatalogListingProduct(
    string Id,
    string Name,
    string Category,
    double Price,
    double? CompareAtPrice,
    double Rating,
    int Reviews,
    string[] Swatches,
    bool InStock,
    string? BadgeText = null);

/// <summary>Color colorway definition for <see cref="ProductListing"/>.</summary>
public sealed record ProductColorOption(string Id, string Name, string Hex);

/// <summary>Timeline activity entry displayed in the <see cref="ProductListing"/> product inspector.</summary>
public sealed record ProductActivityItem(
    string Id,
    string PersonId,
    string PersonName,
    string Text,
    string When);

/// <summary>Full catalog product record rendered and edited in <see cref="ProductListing"/>.</summary>
public sealed record CatalogProduct(
    string Id,
    string Name,
    string Detail,
    int Price,
    int? CompareAt,
    string ArtKind,
    IReadOnlyList<string> Colors,
    IReadOnlyList<string> Sizes,
    string Sku,
    string Category,
    string Status,
    IReadOnlyDictionary<string, int> Stock,
    int Sold30,
    IReadOnlyList<int> Sales14,
    IReadOnlyList<string> Channels,
    string Updated,
    string? Badge,
    int Added,
    int Rank,
    IReadOnlyList<ProductActivityItem> Activity);

/// <summary>
/// Full-page commerce product listing screen (1:1 port of official <c>uiarc.dev/components/screens/product-listing</c>):
/// <para>
/// Oakmere merchant workspace with sidebar navigation (Home, Orders, Products, Inventory with live low-stock badge,
/// Customers, Discounts, Analytics) and Sales Channels section (Online store, Instagram, TikTok Shop, Amazon with
/// sync status and live active counts), header with breadcrumbs, CSV Export, Add Product draft creation with undo,
/// status tabs (All, Active, Drafts, Low stock, Archived), search and multi-facet filters (Collection, Price range,
/// Color swatches, Size), sort selector, Grid/List layout toggle, a single retained 60fps <see cref="DrawingSurface"/>
/// rendering crisp procedural vector studio thumbnails, selection checkboxes, stock meters, channel marks, and
/// drag-to-reorder rows with spring settle and zero VDOM rebuilds, a floating bulk-action / undo toast bar, and
/// a slide-over Product Inspector drawer with studio/room gallery toggle, inline name &amp; price editing, status
/// switcher, interactive 14-day Daily Sales bar chart, per-size inventory steppers, channel switches, and activity feed.
/// </para>
/// </summary>
public sealed partial class ProductListing : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_stroke1 = new(1f);
    private static readonly Stroke s_stroke125 = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke15 = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke175 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_dashedStroke = new(1.4f, StrokeCap.Round, StrokeJoin.Round, 4f, [2.4f, 2.4f], 0f);

    private static readonly Color s_instagramColor = Color.FromRgb(0xE4, 0x40, 0x5F);
    private static readonly Color s_amazonColor = Color.FromRgb(0xFF, 0x99, 0x00);
    private static readonly Color s_infoLight = Color.FromRgb(0x25, 0x63, 0xEB);
    private static readonly Color s_infoDark = Color.FromRgb(0x60, 0xA5, 0xFA);

    private static readonly string[] s_salesDayLabels =
    [
        "Oct 30", "Oct 31", "Nov 1", "Nov 2", "Nov 3", "Nov 4", "Nov 5",
        "Nov 6", "Nov 7", "Nov 8", "Nov 9", "Nov 10", "Nov 11", "Nov 12",
    ];

    private static readonly string[] s_channelIds = ["online", "instagram", "tiktok", "amazon"];

    private static readonly (string Id, string Label)[] s_statusTabs =
    [
        ("all", "All"),
        ("active", "Active"),
        ("draft", "Drafts"),
        ("low", "Low stock"),
        ("archived", "Archived"),
    ];

    private static readonly SelectOption[] s_sortOptions =
    [
        new("featured", "Featured"),
        new("best-selling", "Best selling"),
        new("newest", "Newest"),
        new("stock-asc", "Lowest stock"),
        new("price-asc", "Price, low to high"),
        new("price-desc", "Price, high to low"),
    ];

    private static readonly SegmentedOption[] s_viewOptions =
    [
        new("grid", "Grid"),
        new("list", "List"),
    ];

    private static readonly SegmentedOption[] s_inspectorStatusOptions =
    [
        new("active", "Active"),
        new("draft", "Draft"),
        new("archived", "Archived"),
    ];

    private static readonly string[] s_categoryOrder = ["Seating", "Lighting", "Textiles", "Tableware", "Furniture"];
    private static readonly string[] s_sizes = ["S", "M", "L"];

    /// <summary>Official Oakmere colorway palette.</summary>
    public static IReadOnlyList<ProductColorOption> DefaultColors { get; } =
    [
        new("oat", "Oat", "#D8CBB3"),
        new("clay", "Clay", "#B56A4C"),
        new("sage", "Sage", "#98A58A"),
        new("charcoal", "Charcoal", "#3B3A38"),
        new("chalk", "Chalk", "#F1EEE7"),
    ];

    private static readonly (string Id, string Label, string SyncText, bool HasIssue)[] s_channels =
    [
        ("online", "Online store", "Live at oakmere.co", false),
        ("instagram", "Instagram", "Synced 4 min ago", false),
        ("tiktok", "TikTok Shop", "Synced 12 min ago", false),
        ("amazon", "Amazon", "1 listing needs review", true),
    ];

    private static readonly (string Id, string Label, string Copy)[] s_otherSections =
    [
        ("home", "Home", "Today there are 14 orders to fulfil and a few products running low."),
        ("orders", "Orders", "14 orders are waiting to ship."),
        ("customers", "Customers", "2,318 customers, 41 new this week."),
        ("discounts", "Discounts", "The linen sale runs until November 30."),
        ("analytics", "Analytics", "Sessions are up 18% on October."),
    ];

    private static readonly (string Label, int? Min, int? Max)[] s_pricePresets =
    [
        ("Any price", null, null),
        ("Under $100", 40, 100),
        ("$100 - $400", 100, 400),
        ("$400+", 400, 1900),
    ];

    private const float SurfacePadX = 20f;
    private const float SurfacePadTop = 10f;
    private const float SurfacePadBottom = 84f;
    private const float GridGap = 8f;
    private const float CardPad = 8f;
    private const float ListHeaderH = 36f;
    private const float ListRowH = 54f;
    private const float DragThresholdPx = 5f;

    // ---- Isolated reactive signals (NEVER read inside ProductListing.Build()!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _tabsVersion = new(0);
    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<int> _inspectorVersion = new(0);
    private readonly State<int> _floatVersion = new(0);
    private readonly State<int> _otherVersion = new(0);
    private State<string> _headerCrumbSub = new("");
    private State<string> _headerTitle = new("Products");
    private State<string> _headerMeta = new("14 products");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();

    // ---- Cached delegates (allocated once in ctor) ----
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

    // ---- Domain & UI state ----
    private List<CatalogProduct> _products = [];
    private List<string> _order = [];
    private List<CatalogProduct> _visibleProducts = [];
    private readonly Dictionary<string, int> _orderRank = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _activeColorOverride = new(StringComparer.Ordinal);
    private readonly HashSet<string> _selectedIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _categoryFilters = new(StringComparer.Ordinal);
    private readonly HashSet<string> _colorFilters = new(StringComparer.Ordinal);
    private readonly HashSet<string> _sizeFilters = new(StringComparer.Ordinal);

    private string _activeNav = "products";
    private string _statusTab = "all";
    private string _searchQuery = "";
    private int? _priceMin;
    private int? _priceMax;
    private string _sortBy = "featured";
    private string _viewMode = "grid";
    private bool _showSales = true;
    private string? _openFilterPanel;
    private string? _inspectedId;
    private bool _inspectorOpen;
    private string? _lastSelectedAnchorId;
    private bool _sidebarOpenNarrow;
    private bool _sidebarCollapsedDesktop;
    private bool _workspaceMenuOpen;
    private bool _accountMenuOpen;
    private int _inspectorPhotoIndex;
    private int? _inspectorHoveredBar;
    private string? _noticeText;
    private Action? _noticeUndo;
    private string _lastExportCsv = "";
    private int _createdSeq;

    // ---- DrawingSurface layout, hit-testing, scroll, hover, drag & animation ----
    private readonly List<ItemHitBox> _itemHits = new(32);
    private readonly List<HeaderSortHit> _headerHits = new(8);
    private Rect _selectAllRect;
    private bool _hasSelectAllRect;
    private Rect _emptyActionRect;
    private bool _hasEmptyActionRect;
    private float _scrollY;
    private float _maxScrollY;
    private float _lastSurfaceW = 960f;
    private float _lastSurfaceH = 560f;
    private int _lastGridCols = 4;

    private string? _hoveredItemId;
    private string? _hoveredCheckId;
    private string? _hoveredHandleId;
    private bool _hoveredSelectAll;
    private bool _hoveredEmptyAction;
    private string? _focusedItemId;
    private bool _surfaceFocused;

    private PendingRowDrag? _pendingDrag;
    private ActiveRowDrag? _activeDrag;
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _themeSubscribed;
    private bool _initialized;
    private bool _readyFired;

    // ---- Cached TextLayouts & Retained DisplayList Artwork Cache (zero per-frame PathBuilder/Stroke/vector recording) ----
    private readonly record struct ArtworkCacheKey(
        string ArtKind,
        int WidthTenths,
        int HeightTenths,
        int RadiusTenths,
        Color Swatch,
        bool IsDark,
        bool RoomMood);

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(128);
    private readonly DrawingContext _artCacheDc = new(0);
    private readonly Dictionary<ArtworkCacheKey, DisplayList> _artworkCache = new(64);
    private readonly PathBuilder _pathBuilder = new();
    private float _cachedArtW = -1f;
    private Stroke _cachedArtFrameStroke = s_stroke15;
    private Stroke _cachedArtThinStroke = s_stroke1;

    public ProductListing()
    {
        _paintDelegate = PaintCatalog;
        _measureDelegate = MeasureCatalog;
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

    // ---- Public Props ----
    public string Title { get; set; } = "Products";
    public string StoreName { get; set; } = "Oakmere";
    public string DefaultSort { get; set; } = "featured";
    public string DefaultView { get; set; } = "grid";
    public ArcMotionLevel? MotionLevel { get; set; }
    public IReadOnlyList<CatalogProduct>? InitialProducts { get; set; }
    public Action<ProductListing>? OnReady { get; set; }
    public Action<CatalogProduct>? OnProductChange { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Read-Only Telemetry & State ----
    public int BuildCount { get; private set; }
    public int PaintCount { get; private set; }
    public int FrameTickCount { get; private set; }
    public bool IsAnimationLoopActive => _frameSchedule is not null;
    public bool IsDraggingRow => _activeDrag is not null;

    public string ActiveNav => _activeNav;
    public string ActiveStatusTab => _statusTab;
    public string ActiveViewMode => _viewMode;
    public string SortBy => _sortBy;
    public string SearchQuery => _searchQuery;
    public bool ShowSales => _showSales;
    public bool IsInspectorOpen => _inspectorOpen;
    public string? InspectedProductId => _inspectorOpen ? _inspectedId : null;
    public IReadOnlyCollection<string> SelectedProductIds => _selectedIds;
    public string? NoticeText => _noticeText;
    public string LastExportCsv => _lastExportCsv;
    public IReadOnlyList<CatalogProduct> Products => _products;
    public IReadOnlyList<CatalogProduct> VisibleProducts => _visibleProducts;

    public bool HasActiveFilters =>
        _categoryFilters.Count > 0
        || _colorFilters.Count > 0
        || _sizeFilters.Count > 0
        || _priceMin.HasValue
        || _priceMax.HasValue
        || !string.IsNullOrWhiteSpace(_searchQuery);

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.MotionLevel;

    // ----------------------------------------------------------------- Default Official Oakmere Dataset

    public static List<CatalogProduct> CreateDefaultProducts() =>
    [
        new(
            "p-lounge", "Woven lounge chair", "Oak and paper cord", 340, null, "lounge-chair",
            ["oat", "charcoal"], ["M"], "OM-SEA-014", "Seating", "active",
            new Dictionary<string, int> { ["M"] = 7 }, 18,
            [1, 0, 2, 1, 0, 1, 2, 0, 1, 1, 0, 2, 1, 1],
            ["online", "instagram"], "Nov 11", null, 9, 1,
            [
                new("a1", "sofia-ramirez", "Sofia Ramirez", "Restocked 4 units", "Nov 11"),
                new("a2", "hannah-walsh", "Hannah Walsh", "Answered a question about seat height", "Nov 8"),
            ]),
        new(
            "p-lamp", "Dome table lamp", "Opal glass", 128, null, "table-lamp",
            ["chalk", "oat"], ["S", "M"], "OM-LIG-003", "Lighting", "active",
            new Dictionary<string, int> { ["S"] = 22, ["M"] = 31 }, 64,
            [3, 4, 2, 5, 3, 6, 4, 2, 3, 5, 4, 6, 7, 5],
            ["online", "instagram", "tiktok", "amazon"], "Nov 10", null, 6, 2,
            [
                new("a1", "ava-mitchell", "Ava Mitchell", "Added to the gift guide", "Nov 10"),
                new("a2", "sofia-ramirez", "Sofia Ramirez", "Listed on Amazon", "Nov 4"),
            ]),
        new(
            "p-throw", "Fringed linen throw", "Stonewashed linen", 89, 110, "linen-throw",
            ["oat", "sage", "clay"], ["S", "M", "L"], "OM-TEX-021", "Textiles", "active",
            new Dictionary<string, int> { ["S"] = 40, ["M"] = 26, ["L"] = 12 }, 121,
            [6, 8, 5, 7, 9, 11, 6, 5, 7, 8, 10, 12, 9, 8],
            ["online", "instagram", "tiktok"], "Nov 12", null, 4, 3,
            [
                new("a1", "ava-mitchell", "Ava Mitchell", "Started the 20% off sale", "Nov 12"),
                new("a2", "sofia-ramirez", "Sofia Ramirez", "Received 60 units from Lisbon Linen Co", "Nov 6"),
            ]),
        new(
            "p-carafe", "Ribbed carafe set", "Mouth blown glass", 64, null, "glass-carafe",
            ["chalk"], ["M"], "OM-TAB-008", "Tableware", "active",
            new Dictionary<string, int> { ["M"] = 48 }, 87,
            [4, 3, 6, 5, 4, 7, 5, 3, 4, 6, 5, 8, 6, 4],
            ["online", "amazon"], "Nov 9", null, 8, 4,
            [
                new("a1", "jordan-reyes", "Jordan Reyes", "Logged a chipped glass return", "Nov 9"),
            ]),
        new(
            "p-cups", "Speckled cups, pair", "Glazed stoneware", 42, null, "stoneware-cups",
            ["chalk", "clay"], ["S", "M"], "OM-TAB-011", "Tableware", "active",
            new Dictionary<string, int> { ["S"] = 0, ["M"] = 0 }, 143,
            [9, 11, 8, 12, 10, 14, 9, 7, 6, 4, 2, 0, 0, 0],
            ["online", "instagram", "tiktok"], "Nov 9", null, 7, 5,
            [
                new("a1", "sofia-ramirez", "Sofia Ramirez", "Reordered 120 pairs, arriving Nov 24", "Nov 10"),
                new("a2", "hannah-walsh", "Hannah Walsh", "Sold out after the TikTok feature", "Nov 9"),
            ]),
        new(
            "p-bowls", "Stacking bowls", "Glazed stoneware", 56, null, "stacked-bowls",
            ["charcoal", "chalk"], ["S", "M", "L"], "OM-TAB-012", "Tableware", "active",
            new Dictionary<string, int> { ["S"] = 18, ["M"] = 9, ["L"] = 4 }, 52,
            [2, 3, 4, 2, 5, 3, 4, 3, 2, 4, 5, 3, 4, 4],
            ["online", "tiktok"], "Nov 7", null, 3, 6,
            [
                new("a1", "daniel-kim", "Daniel Kim", "Synced stock with the warehouse", "Nov 7"),
            ]),
        new(
            "p-ceramic", "Arch ceramic lamp", "Linen shade", 210, null, "ceramic-lamp",
            ["clay", "oat"], ["M", "L"], "OM-LIG-009", "Lighting", "active",
            new Dictionary<string, int> { ["M"] = 6, ["L"] = 3 }, 29,
            [0, 1, 2, 1, 3, 2, 1, 2, 3, 2, 4, 3, 2, 3],
            ["online", "instagram"], "Nov 11", "New", 10, 7,
            [
                new("a1", "ava-mitchell", "Ava Mitchell", "Shot new photos in the studio", "Nov 11"),
                new("a2", "sofia-ramirez", "Sofia Ramirez", "Published", "Nov 2"),
            ]),
        new(
            "p-reader", "Reading armchair", "Boucle and ash", 390, 460, "reading-chair",
            ["charcoal", "sage"], ["M", "L"], "OM-SEA-006", "Seating", "active",
            new Dictionary<string, int> { ["M"] = 11, ["L"] = 5 }, 23,
            [1, 2, 1, 0, 2, 3, 1, 1, 2, 1, 2, 3, 2, 1],
            ["online", "amazon"], "Nov 5", null, 2, 8,
            [
                new("a1", "ryan-sullivan", "Ryan Sullivan", "Quoted 12 chairs for Harbor Hotel", "Nov 5"),
            ]),
        new(
            "p-pillow", "Striped linen pillowcases", "Washed linen, set of two", 58, null, "pillowcases",
            ["oat", "sage"], ["S", "M", "L"], "OM-TEX-017", "Textiles", "active",
            new Dictionary<string, int> { ["S"] = 34, ["M"] = 28, ["L"] = 0 }, 76,
            [5, 4, 6, 5, 3, 6, 7, 5, 4, 6, 5, 7, 6, 5],
            ["online", "instagram", "amazon"], "Nov 8", null, 5, 9,
            [
                new("a1", "jordan-reyes", "Jordan Reyes", "King size sold out", "Nov 8"),
            ]),
        new(
            "p-pendant", "Woven pendant light", "Rattan, hand woven", 175, null, "pendant-light",
            ["oat"], ["M", "L"], "OM-LIG-014", "Lighting", "active",
            new Dictionary<string, int> { ["M"] = 19, ["L"] = 12 }, 31,
            [0, 0, 1, 2, 1, 3, 2, 4, 3, 2, 3, 5, 4, 3],
            ["online", "instagram", "tiktok"], "Nov 12", "New", 11, 10,
            [
                new("a1", "ava-mitchell", "Ava Mitchell", "Featured in the November newsletter", "Nov 12"),
            ]),
        new(
            "p-desk", "Walnut writing desk", "Solid walnut, oiled", 940, null, "writing-desk",
            ["charcoal"], ["L"], "OM-FUR-002", "Furniture", "active",
            new Dictionary<string, int> { ["L"] = 8 }, 6,
            [0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1, 0],
            ["online"], "Oct 30", null, 1, 11,
            [
                new("a1", "daniel-kim", "Daniel Kim", "Set white glove delivery", "Oct 30"),
            ]),
        new(
            "p-table", "Round oak dining table", "White oak, seats six", 1240, null, "dining-table",
            ["oat"], ["L"], "OM-FUR-005", "Furniture", "active",
            new Dictionary<string, int> { ["L"] = 3 }, 4,
            [0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1],
            ["online"], "Nov 3", null, 12, 12,
            [
                new("a1", "sofia-ramirez", "Sofia Ramirez", "Lead time set to 6 weeks", "Nov 3"),
            ]),
        new(
            "p-sofa", "Cream boucle sofa", "Three seat, oak legs", 1890, null, "boucle-sofa",
            ["chalk", "oat"], ["L"], "OM-FUR-009", "Furniture", "draft",
            new Dictionary<string, int> { ["L"] = 4 }, 0,
            [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
            [], "Nov 12", null, 13, 13,
            [
                new("a1", "ava-mitchell", "Ava Mitchell", "Drafted the description", "Nov 12"),
                new("a2", "sofia-ramirez", "Sofia Ramirez", "Created from the spring sample", "Nov 10"),
            ]),
        new(
            "p-wine", "Wine carafe", "Recycled glass", 48, null, "wine-carafe",
            ["chalk"], ["M"], "OM-TAB-004", "Tableware", "archived",
            new Dictionary<string, int> { ["M"] = 0 }, 2,
            [1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
            [], "Oct 28", null, 0, 14,
            [
                new("a1", "sofia-ramirez", "Sofia Ramirez", "Archived for the season", "Oct 28"),
            ]),
    ];

    // ----------------------------------------------------------------- Public Command API (0 root rebuilds!)

    public void Navigate(string navId)
    {
        if (string.IsNullOrEmpty(navId)) return;
        _activeNav = navId;
        _selectedIds.Clear();
        _sidebarOpenNarrow = false;
        _openFilterPanel = null;
        if (string.Equals(navId, "inventory", StringComparison.Ordinal))
        {
            _viewMode = "list";
            _sortBy = "stock-asc";
            _statusTab = "all";
        }
        if (IsOtherSection(navId))
        {
            _inspectorOpen = false;
        }
        _scrollY = 0f;
        RecomputeVisible();
        RefreshAllLeaves();
    }

    public void SetStatusTab(string tab)
    {
        if (string.Equals(_statusTab, tab, StringComparison.Ordinal)) return;
        _statusTab = tab;
        _selectedIds.Clear();
        _scrollY = 0f;
        RecomputeVisible();
        _tabsVersion.Value = _tabsVersion.Peek() + 1;
        _floatVersion.Value = _floatVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void SetSearchQuery(string query)
    {
        string next = query ?? "";
        if (string.Equals(_searchQuery, next, StringComparison.Ordinal)) return;
        _searchQuery = next;
        _scrollY = 0f;
        RecomputeVisible();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ToggleCategoryFilter(string category)
    {
        if (!_categoryFilters.Remove(category)) _categoryFilters.Add(category);
        _scrollY = 0f;
        RecomputeVisible();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ToggleColorFilter(string colorId)
    {
        if (!_colorFilters.Remove(colorId)) _colorFilters.Add(colorId);
        _scrollY = 0f;
        RecomputeVisible();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ToggleSizeFilter(string size)
    {
        if (!_sizeFilters.Remove(size)) _sizeFilters.Add(size);
        _scrollY = 0f;
        RecomputeVisible();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void SetPriceRange(int? min, int? max)
    {
        if (_priceMin == min && _priceMax == max) return;
        _priceMin = min;
        _priceMax = max;
        _scrollY = 0f;
        RecomputeVisible();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ClearFilters()
    {
        _categoryFilters.Clear();
        _colorFilters.Clear();
        _sizeFilters.Clear();
        _priceMin = null;
        _priceMax = null;
        _searchQuery = "";
        _openFilterPanel = null;
        _scrollY = 0f;
        RecomputeVisible();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void SetSort(string sortId)
    {
        if (string.Equals(_sortBy, sortId, StringComparison.Ordinal)) return;
        _sortBy = sortId;
        RecomputeVisible();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void SetViewMode(string view)
    {
        if (string.Equals(_viewMode, view, StringComparison.Ordinal)) return;
        _viewMode = view;
        _scrollY = 0f;
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void OpenProduct(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            if (!_inspectorOpen) return;
            _inspectorOpen = false;
            _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
            InvalidateSurfacePaint();
            return;
        }
        if (FindProductIndex(id) < 0) return;
        bool changedProduct = !string.Equals(_inspectedId, id, StringComparison.Ordinal);
        _inspectedId = id;
        _focusedItemId = id;
        _inspectorOpen = true;
        if (changedProduct)
        {
            _inspectorPhotoIndex = 0;
            _inspectorHoveredBar = null;
        }
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ToggleInspector()
    {
        if (_inspectorOpen)
        {
            OpenProduct(null);
        }
        else
        {
            string? target = _inspectedId;
            if (target is null || FindProductIndex(target) < 0)
            {
                target = _visibleProducts.Count > 0 ? _visibleProducts[0].Id : (_products.Count > 0 ? _products[0].Id : null);
            }
            if (target is not null) OpenProduct(target);
        }
    }

    public void StepInspectedProduct(int delta)
    {
        if (_visibleProducts.Count == 0) return;
        int idx = FindVisibleIndex(_inspectedId);
        int nextIdx = idx < 0
            ? 0
            : Math.Clamp(idx + delta, 0, _visibleProducts.Count - 1);
        OpenProduct(_visibleProducts[nextIdx].Id);
    }

    public void SelectColorSwatch(string productId, string colorId)
    {
        _activeColorOverride[productId] = colorId;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ToggleSelectProduct(string id, bool? forceSelected = null, bool rangeSelect = false)
    {
        if (rangeSelect && !string.IsNullOrEmpty(_lastSelectedAnchorId))
        {
            int a = FindVisibleIndex(_lastSelectedAnchorId);
            int b = FindVisibleIndex(id);
            if (a >= 0 && b >= 0)
            {
                int lo = Math.Min(a, b);
                int hi = Math.Max(a, b);
                for (int i = lo; i <= hi; i++) _selectedIds.Add(_visibleProducts[i].Id);
                _lastSelectedAnchorId = id;
                _floatVersion.Value = _floatVersion.Peek() + 1;
                InvalidateSurfacePaint();
                return;
            }
        }

        bool want = forceSelected ?? !_selectedIds.Contains(id);
        if (want) _selectedIds.Add(id);
        else _selectedIds.Remove(id);
        _lastSelectedAnchorId = id;
        _floatVersion.Value = _floatVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void SelectAllVisible(bool selectAll)
    {
        if (selectAll)
        {
            for (int i = 0; i < _visibleProducts.Count; i++) _selectedIds.Add(_visibleProducts[i].Id);
        }
        else
        {
            _selectedIds.Clear();
        }
        _floatVersion.Value = _floatVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ClearSelection()
    {
        if (_selectedIds.Count == 0) return;
        _selectedIds.Clear();
        _floatVersion.Value = _floatVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ApplyBulkStatus(string status)
    {
        if (_selectedIds.Count == 0) return;
        var prevStatus = new Dictionary<string, string>(StringComparer.Ordinal);
        int affected = 0;
        for (int i = 0; i < _products.Count; i++)
        {
            var p = _products[i];
            if (!_selectedIds.Contains(p.Id)) continue;
            prevStatus[p.Id] = p.Status;
            var updated = p with { Status = status, Updated = "Nov 12" };
            _products[i] = updated;
            OnProductChange?.Invoke(updated);
            affected++;
        }

        _selectedIds.Clear();
        RecomputeVisible();

        string verb = status switch
        {
            "archived" => "archived",
            "draft" => "moved to drafts",
            _ => "set active",
        };
        string msg = string.Format(
            CultureInfo.InvariantCulture,
            "{0} {1} {2}",
            affected,
            affected == 1 ? "product" : "products",
            verb);

        ShowNotice(msg, () =>
        {
            for (int i = 0; i < _products.Count; i++)
            {
                if (prevStatus.TryGetValue(_products[i].Id, out string? oldStatus))
                {
                    _products[i] = _products[i] with { Status = oldStatus };
                }
            }
            RecomputeVisible();
            RefreshAllLeaves();
        });
        RefreshAllLeaves();
    }

    public void PatchProduct(string id, string? name = null, int? price = null, string? status = null)
    {
        int idx = FindProductIndex(id);
        if (idx < 0) return;
        var p = _products[idx];
        string nextName = name is not null && name.Trim().Length > 0 ? name.Trim() : p.Name;
        int nextPrice = price is > 0 ? price.Value : p.Price;
        string nextStatus = !string.IsNullOrEmpty(status) ? status : p.Status;

        if (string.Equals(nextName, p.Name, StringComparison.Ordinal)
            && nextPrice == p.Price
            && string.Equals(nextStatus, p.Status, StringComparison.Ordinal))
        {
            return;
        }

        var updated = p with { Name = nextName, Price = nextPrice, Status = nextStatus, Updated = "Nov 12" };
        _products[idx] = updated;
        RecomputeVisible();
        OnProductChange?.Invoke(updated);
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _tabsVersion.Value = _tabsVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void SetProductStock(string id, string size, int qty)
    {
        int idx = FindProductIndex(id);
        if (idx < 0) return;
        int clamped = Math.Max(0, qty);
        var p = _products[idx];
        if (p.Stock.TryGetValue(size, out int cur) && cur == clamped) return;

        var nextStock = new Dictionary<string, int>(p.Stock, StringComparer.Ordinal) { [size] = clamped };
        var updated = p with { Stock = nextStock, Updated = "Nov 12" };
        _products[idx] = updated;
        RecomputeVisible();
        OnProductChange?.Invoke(updated);
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _tabsVersion.Value = _tabsVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void SetProductChannel(string id, string channelId, bool enabled)
    {
        int idx = FindProductIndex(id);
        if (idx < 0) return;
        var p = _products[idx];
        var next = new List<string>(s_channelIds.Length);
        for (int i = 0; i < s_channelIds.Length; i++)
        {
            string ch = s_channelIds[i];
            bool has = ContainsOrdinal(p.Channels, ch);
            if (string.Equals(ch, channelId, StringComparison.Ordinal))
            {
                if (enabled) next.Add(ch);
            }
            else if (has)
            {
                next.Add(ch);
            }
        }

        var updated = p with { Channels = next, Updated = "Nov 12" };
        _products[idx] = updated;
        RecomputeVisible();
        OnProductChange?.Invoke(updated);
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _tabsVersion.Value = _tabsVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public CatalogProduct AddProduct()
    {
        _createdSeq++;
        string id = "p-new-" + _createdSeq.ToString(CultureInfo.InvariantCulture);
        int maxAdded = 0;
        for (int i = 0; i < _products.Count; i++)
        {
            if (_products[i].Added > maxAdded) maxAdded = _products[i].Added;
        }

        string category = _categoryFilters.Count == 1 ? FirstItem(_categoryFilters) : "Uncategorized";
        string sku = "OM-NEW-" + (_products.Count + 1).ToString("D3", CultureInfo.InvariantCulture);
        var created = new CatalogProduct(
            id,
            "Untitled product",
            "No description yet",
            50,
            null,
            "empty",
            [],
            ["M"],
            sku,
            category,
            "draft",
            new Dictionary<string, int> { ["M"] = 0 },
            0,
            [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
            [],
            "Nov 12",
            null,
            maxAdded + 1,
            _products.Count + 1,
            [new("a0", "sofia-ramirez", "Sofia Ramirez", "Created", "Nov 12")]);

        _products.Add(created);
        _order.Add(id);
        RebuildOrderRank();

        if (!string.Equals(_statusTab, "all", StringComparison.Ordinal) && !string.Equals(_statusTab, "draft", StringComparison.Ordinal))
        {
            _statusTab = "all";
        }
        _searchQuery = "";
        _inspectedId = id;
        _inspectorOpen = true;
        _inspectorPhotoIndex = 0;
        _inspectorHoveredBar = null;

        RecomputeVisible();
        ShowNotice("Draft product created", () =>
        {
            int removeIdx = FindProductIndex(id);
            if (removeIdx >= 0) _products.RemoveAt(removeIdx);
            _order.Remove(id);
            RebuildOrderRank();
            if (string.Equals(_inspectedId, id, StringComparison.Ordinal))
            {
                _inspectorOpen = false;
                _inspectedId = _products.Count > 0 ? _products[0].Id : null;
            }
            RecomputeVisible();
            RefreshAllLeaves();
        });
        RefreshAllLeaves();
        return created;
    }

    public string ExportCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("\"Name\",\"SKU\",\"Status\",\"Category\",\"Price\",\"Inventory\",\"Sold 30 days\"");
        for (int i = 0; i < _visibleProducts.Count; i++)
        {
            var p = _visibleProducts[i];
            sb.Append('"').Append(p.Name.Replace("\"", "\"\"")).Append("\",");
            sb.Append('"').Append(p.Sku).Append("\",");
            sb.Append('"').Append(StatusLabel(p.Status)).Append("\",");
            sb.Append('"').Append(p.Category).Append("\",");
            sb.Append('"').Append(p.Price.ToString(CultureInfo.InvariantCulture)).Append("\",");
            sb.Append('"').Append(TotalStock(p).ToString(CultureInfo.InvariantCulture)).Append("\",");
            sb.Append('"').Append(p.Sold30.ToString(CultureInfo.InvariantCulture)).AppendLine("\"");
        }
        _lastExportCsv = sb.ToString();
        string msg = string.Format(
            CultureInfo.InvariantCulture,
            "Exported {0} {1} as CSV",
            _visibleProducts.Count,
            _visibleProducts.Count == 1 ? "product" : "products");
        ShowNotice(msg, null);
        return _lastExportCsv;
    }

    public void UndoLastAction()
    {
        var undo = _noticeUndo;
        _noticeText = null;
        _noticeUndo = null;
        undo?.Invoke();
        _announcement.Value = "Undone";
        _floatVersion.Value = _floatVersion.Peek() + 1;
    }

    public void DismissNotice()
    {
        if (_noticeText is null) return;
        _noticeText = null;
        _noticeUndo = null;
        _floatVersion.Value = _floatVersion.Peek() + 1;
    }

    public void ResetDemoData()
    {
        _products = InitialProducts is not null ? new List<CatalogProduct>(InitialProducts) : CreateDefaultProducts();
        _order = new List<string>(_products.Count);
        var sortedByRank = new List<CatalogProduct>(_products);
        sortedByRank.Sort(static (a, b) => a.Rank.CompareTo(b.Rank));
        for (int i = 0; i < sortedByRank.Count; i++) _order.Add(sortedByRank[i].Id);
        RebuildOrderRank();

        _activeColorOverride.Clear();
        _selectedIds.Clear();
        _categoryFilters.Clear();
        _colorFilters.Clear();
        _sizeFilters.Clear();
        _priceMin = null;
        _priceMax = null;
        _searchQuery = "";
        _openFilterPanel = null;
        _statusTab = "all";
        _sortBy = string.IsNullOrEmpty(DefaultSort) ? "featured" : DefaultSort;
        _viewMode = string.IsNullOrEmpty(DefaultView) ? "grid" : DefaultView;
        _activeNav = "products";
        _inspectedId = _order.Count > 0 ? _order[0] : null;
        _inspectorOpen = false;
        _workspaceMenuOpen = false;
        _accountMenuOpen = false;
        _scrollY = 0f;

        RecomputeVisible();
        ShowNotice("Demo data reset", null);
        RefreshAllLeaves();
    }

    public void ToggleShowSales()
    {
        _showSales = !_showSales;
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    public void ToggleSidebar()
    {
        float containerW = _lastSurfaceW;
        if (_rootRef.Current is { } rootEl)
        {
            var r = rootEl.BoundingRect;
            if (!r.IsFinite) r = rootEl.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 0f) containerW = r.Width;
        }
        if (containerW < 840f)
        {
            _sidebarOpenNarrow = !_sidebarOpenNarrow;
        }
        else
        {
            _sidebarCollapsedDesktop = !_sidebarCollapsedDesktop;
        }
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    }

    public void ReorderVisibleProduct(string productId, int targetVisibleIndex)
    {
        if (!string.Equals(_sortBy, "featured", StringComparison.Ordinal)) return;
        int curVis = FindVisibleIndex(productId);
        if (curVis < 0) return;
        int clamped = Math.Clamp(targetVisibleIndex, 0, _visibleProducts.Count - 1);
        if (curVis == clamped) return;

        var visIds = new List<string>(_visibleProducts.Count);
        for (int i = 0; i < _visibleProducts.Count; i++) visIds.Add(_visibleProducts[i].Id);
        string moving = visIds[curVis];
        visIds.RemoveAt(curVis);
        visIds.Insert(clamped, moving);

        var visSet = new HashSet<string>(visIds, StringComparer.Ordinal);
        int cursor = 0;
        for (int i = 0; i < _order.Count; i++)
        {
            if (visSet.Contains(_order[i]))
            {
                _order[i] = visIds[cursor++];
            }
        }
        RebuildOrderRank();
        RecomputeVisible();
        int idx = FindProductIndex(productId);
        string name = idx >= 0 ? _products[idx].Name : productId;
        _announcement.Value = string.Format(
            CultureInfo.InvariantCulture,
            "{0} moved to position {1} of {2}",
            name,
            clamped + 1,
            _visibleProducts.Count);
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    // ---- Internal Hit-Testing Helpers for Fidelity Tests ----

    internal bool TryGetItemRect(string productId, out Rect rect)
    {
        for (int i = 0; i < _itemHits.Count; i++)
        {
            if (string.Equals(_itemHits[i].ProductId, productId, StringComparison.Ordinal))
            {
                rect = _itemHits[i].CardRect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetCheckboxRect(string productId, out Rect rect)
    {
        for (int i = 0; i < _itemHits.Count; i++)
        {
            if (string.Equals(_itemHits[i].ProductId, productId, StringComparison.Ordinal))
            {
                rect = _itemHits[i].CheckRect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetDragHandleRect(string productId, out Rect rect)
    {
        for (int i = 0; i < _itemHits.Count; i++)
        {
            if (string.Equals(_itemHits[i].ProductId, productId, StringComparison.Ordinal) && _itemHits[i].HasHandle)
            {
                rect = _itemHits[i].HandleRect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetEmptyActionRect(out Rect rect)
    {
        rect = _emptyActionRect;
        return _hasEmptyActionRect;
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

        var sidebar = new SidebarLeaf { Owner = this, Version = _sidebarVersion, OverlayOnly = false };
        var narrowSidebarOverlay = new SidebarLeaf { Owner = this, Version = _sidebarVersion, OverlayOnly = true };

        var toggleSidebarBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleSidebar(),
            Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
        };
        toggleSidebarBtn.Attributes["type"] = "button";
        toggleSidebarBtn.Attributes["aria-label"] = "Toggle sidebar";
        toggleSidebarBtn.Attributes["data-slot"] = "arc-plp-sidebar-toggle";

        var storeCrumb = new UIButton
        {
            Class = "text-xs text-muted hover:text-foreground cursor-pointer bg-transparent border-0 p-0",
            OnClick = _ => Navigate("products"),
            Children = [new UIText(StoreName)],
        };
        storeCrumb.Attributes["type"] = "button";

        var exportBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            OnClick = _ => ExportCsv(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Download, "size-3.5 shrink-0"),
                new Span { Class = "hidden @[540px]:inline! whitespace-nowrap", Children = [new UIText("Export")] },
            ],
        };
        exportBtn.Attributes["type"] = "button";
        exportBtn.Attributes["aria-label"] = "Export products as CSV";
        exportBtn.Attributes["data-slot"] = "arc-plp-export";

        var addBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-foreground bg-foreground px-2.5 @[460px]:px-3! text-xs font-medium text-background hover:opacity-90 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            OnClick = _ => AddProduct(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Plus, "size-3.5 shrink-0"),
                new Span { Class = "hidden @[460px]:inline! whitespace-nowrap", Children = [new UIText("Add product")] },
            ],
        };
        addBtn.Attributes["type"] = "button";
        addBtn.Attributes["aria-label"] = "Add product";
        addBtn.Attributes["data-slot"] = "arc-plp-add";

        var inspectorToggleBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleInspector(),
            Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-4")],
        };
        inspectorToggleBtn.Attributes["type"] = "button";
        inspectorToggleBtn.Attributes["aria-label"] = "Toggle product inspector";
        inspectorToggleBtn.Attributes["data-slot"] = "arc-plp-inspector-toggle";

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-x-3 gap-y-2 border-b border-border-subtle px-3.5 py-2.5 min-w-0 shrink-0 overflow-hidden bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        toggleSidebarBtn,
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-1.5 text-xs text-muted min-w-0",
                                    Children =
                                    [
                                        storeCrumb,
                                        new Span { Class = "truncate", Children = [UIText.Bind(() => _headerCrumbSub.Value)] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex items-baseline gap-2 min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-[15px] font-semibold tracking-tight text-foreground shrink-0 whitespace-nowrap", Children = [UIText.Bind(() => _headerTitle.Value)] },
                                        new Span { Class = "hidden @[400px]:inline! text-xs text-muted tabular-nums shrink-0 whitespace-nowrap", Children = [UIText.Bind(() => _headerMeta.Value)] },
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 shrink-0",
                    Children = [exportBtn, addBtn, inspectorToggleBtn],
                },
            ],
        };
        header.Attributes["data-slot"] = "arc-plp-header";

        var statusTabs = new StatusTabsLeaf { Owner = this, Version = _tabsVersion };
        var toolbar = new ToolbarLeaf { Owner = this, Version = _toolbarVersion };

        var catalogSurface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full flex-1 select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Product catalog",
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
        catalogSurface.Attributes["data-slot"] = "arc-plp-surface";

        var otherOverlay = new OtherSectionLeaf { Owner = this, Version = _otherVersion };
        var floatBar = new FloatBarLeaf { Owner = this, Version = _floatVersion };

        var catalogRegion = new Div
        {
            Class = "relative flex flex-1 min-w-0 min-h-0 overflow-hidden bg-surface",
            Children = [catalogSurface, otherOverlay, floatBar],
        };
        catalogRegion.Attributes["data-slot"] = "arc-plp-region";

        var mainColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 bg-surface overflow-hidden",
            Children = [header, statusTabs, toolbar, catalogRegion],
        };

        // Slide-over Product Inspector MUST be placed AFTER mainColumn so overlay hit-testing always lands on it!
        var inspectorDrawer = new InspectorDrawerLeaf { Owner = this, Version = _inspectorVersion };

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
            Children = [sidebar, mainColumn, narrowSidebarOverlay, inspectorDrawer, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-product-listing",
            "@container relative flex w-full h-[760px] min-w-0 flex-row overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Initialization & Filtering

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _products = InitialProducts is not null
            ? new List<CatalogProduct>(InitialProducts)
            : CreateDefaultProducts();

        var ranked = new List<CatalogProduct>(_products);
        ranked.Sort(static (a, b) => a.Rank.CompareTo(b.Rank));
        _order = new List<string>(ranked.Count);
        for (int i = 0; i < ranked.Count; i++) _order.Add(ranked[i].Id);
        RebuildOrderRank();

        _sortBy = string.IsNullOrEmpty(DefaultSort) ? "featured" : DefaultSort;
        _viewMode = string.IsNullOrEmpty(DefaultView) ? "grid" : DefaultView;
        _inspectedId = _order.Count > 0 ? _order[0] : null;

        RecomputeVisible(seedHeader: true);
    }

    private void RebuildOrderRank()
    {
        _orderRank.Clear();
        for (int i = 0; i < _order.Count; i++) _orderRank[_order[i]] = i;
    }

    private string? ActiveChannelFilter =>
        _activeNav.StartsWith("ch:", StringComparison.Ordinal) ? _activeNav.Substring(3) : null;

    private static bool IsOtherSection(string navId)
    {
        for (int i = 0; i < s_otherSections.Length; i++)
        {
            if (string.Equals(s_otherSections[i].Id, navId, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private List<CatalogProduct> GetChannelScopedProducts()
    {
        string? ch = ActiveChannelFilter;
        if (ch is null) return _products;
        var list = new List<CatalogProduct>(_products.Count);
        for (int i = 0; i < _products.Count; i++)
        {
            if (ContainsOrdinal(_products[i].Channels, ch)) list.Add(_products[i]);
        }
        return list;
    }

    private static bool MatchesStatusTab(CatalogProduct p, string tab) => tab switch
    {
        "all" => true,
        "low" => !string.Equals(p.Status, "archived", StringComparison.Ordinal) && StockState(p) != "ok",
        _ => string.Equals(p.Status, tab, StringComparison.Ordinal),
    };

    private int CountForStatusTab(string tab)
    {
        var scoped = GetChannelScopedProducts();
        int count = 0;
        for (int i = 0; i < scoped.Count; i++)
        {
            if (MatchesStatusTab(scoped[i], tab)) count++;
        }
        return count;
    }

    private int CountLowStockAll()
    {
        int count = 0;
        for (int i = 0; i < _products.Count; i++)
        {
            var p = _products[i];
            if (!string.Equals(p.Status, "archived", StringComparison.Ordinal) && StockState(p) != "ok") count++;
        }
        return count;
    }

    private int CountActiveInChannel(string channelId)
    {
        int count = 0;
        for (int i = 0; i < _products.Count; i++)
        {
            var p = _products[i];
            if (string.Equals(p.Status, "active", StringComparison.Ordinal) && ContainsOrdinal(p.Channels, channelId))
            {
                count++;
            }
        }
        return count;
    }

    private void RecomputeVisible(bool seedHeader = false)
    {
        var scoped = GetChannelScopedProducts();
        string q = _searchQuery.Trim();
        bool hasQ = q.Length > 0;
        bool hasCats = _categoryFilters.Count > 0;
        bool hasColors = _colorFilters.Count > 0;
        bool hasSizes = _sizeFilters.Count > 0;

        var list = new List<CatalogProduct>(scoped.Count);
        for (int i = 0; i < scoped.Count; i++)
        {
            var p = scoped[i];
            if (!MatchesStatusTab(p, _statusTab)) continue;
            if (hasQ
                && !p.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !p.Sku.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !p.Detail.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !p.Category.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (_priceMin.HasValue && p.Price < _priceMin.Value) continue;
            if (_priceMax.HasValue && p.Price > _priceMax.Value) continue;
            if (hasCats && !_categoryFilters.Contains(p.Category)) continue;
            if (hasColors && !AnyInSet(p.Colors, _colorFilters)) continue;
            if (hasSizes && !AnyInSet(p.Sizes, _sizeFilters)) continue;
            list.Add(p);
        }

        list.Sort((a, b) =>
        {
            int cmp = _sortBy switch
            {
                "best-selling" => b.Sold30.CompareTo(a.Sold30),
                "newest" => b.Added.CompareTo(a.Added),
                "stock-asc" => TotalStock(a).CompareTo(TotalStock(b)),
                "price-asc" => a.Price.CompareTo(b.Price),
                "price-desc" => b.Price.CompareTo(a.Price),
                _ => GetOrderRank(a.Id).CompareTo(GetOrderRank(b.Id)),
            };
            return cmp != 0 ? cmp : GetOrderRank(a.Id).CompareTo(GetOrderRank(b.Id));
        });

        _visibleProducts = list;
        UpdateHeaderReadout(scoped.Count, seedHeader);
    }

    private void UpdateHeaderReadout(int scopedTotal, bool seed = false)
    {
        string crumbSub;
        string title;
        string? ch = ActiveChannelFilter;
        if (ch is not null)
        {
            crumbSub = " / Products";
            title = ChannelLabel(ch);
        }
        else
        {
            crumbSub = "";
            if (string.Equals(_activeNav, "inventory", StringComparison.Ordinal))
            {
                title = "Inventory";
            }
            else if (IsOtherSection(_activeNav))
            {
                title = OtherSectionLabel(_activeNav);
            }
            else
            {
                title = Title;
            }
        }

        string meta;
        if (IsOtherSection(_activeNav))
        {
            meta = "";
        }
        else if (HasActiveFilters)
        {
            int tabTotal = CountForStatusTab(_statusTab);
            meta = string.Format(CultureInfo.InvariantCulture, "{0} of {1}", _visibleProducts.Count, tabTotal);
        }
        else
        {
            meta = string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1}",
                scopedTotal,
                scopedTotal == 1 ? "product" : "products");
        }

        if (seed)
        {
            _headerCrumbSub = new(crumbSub);
            _headerTitle = new(title);
            _headerMeta = new(meta);
        }
        else
        {
            _headerCrumbSub.Value = crumbSub;
            _headerTitle.Value = title;
            _headerMeta.Value = meta;
        }
    }

    private void RefreshAllLeaves()
    {
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _tabsVersion.Value = _tabsVersion.Peek() + 1;
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        _floatVersion.Value = _floatVersion.Peek() + 1;
        _otherVersion.Value = _otherVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    private void ShowNotice(string text, Action? undo)
    {
        _noticeText = text;
        _noticeUndo = undo;
        _announcement.Value = text;
        _floatVersion.Value = _floatVersion.Peek() + 1;
    }

    // ----------------------------------------------------------------- Animation Loop (Zero Idle Timers!)

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || !IsMounted || Root?.Clock is not { } clock) return;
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

        double rawDt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        double dt = rawDt <= 0.0 ? 0.016 : Math.Clamp(rawDt, 1.0 / 240.0, 0.05);

        FrameTickCount++;
        bool anyMoving = false;

        if (_activeDrag is { } drag)
        {
            anyMoving |= StepSpring(ref drag.Scale, ref drag.ScaleVel, drag.ScaleTarget, dt, ArcMotionPresets.Snappy, 0.001, 0.005);
            if (drag.IsDropping)
            {
                double y = drag.CurrentY;
                bool moveY = StepSpring(ref y, ref drag.VelY, drag.DropTargetY, dt, ArcMotionPresets.Responsive, 0.6, 14.0);
                drag.CurrentY = (float)y;
                anyMoving |= moveY;

                if (!moveY && Math.Abs(drag.Scale - 1.0) < 0.01)
                {
                    CommitRowDrag(drag.CancelOnCommit);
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

    // ----------------------------------------------------------------- Retained 60fps DrawingSurface Measure & Paint

    private Size MeasureCatalog(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 940f;
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight >= 220f ? ctx.AvailableHeight : 560f;
        _lastSurfaceW = w;
        _lastSurfaceH = h;
        return new Size(w, h);
    }

    private void PaintCatalog(DrawingSurfacePaintContext ctx)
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

        _itemHits.Clear();
        _headerHits.Clear();
        _hasSelectAllRect = false;
        _hasEmptyActionRect = false;

        dc.FillRect(bounds, tokens.Surface);

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);
        var paintDanger = new Paint(tokens.Danger);

        if (_visibleProducts.Count == 0)
        {
            _maxScrollY = 0f;
            _scrollY = 0f;
            PaintEmptyState(dc, engine, tokens, isDark, bounds, paintFg, paintMuted);
            return;
        }

        if (string.Equals(_viewMode, "list", StringComparison.Ordinal))
        {
            PaintListView(dc, engine, tokens, isDark, bounds, paintFg, paintSec, paintMuted, paintDanger);
        }
        else
        {
            PaintGridView(dc, engine, tokens, isDark, bounds, paintFg, paintSec, paintMuted, paintDanger);
        }

        // Subtle vertical scrollbar thumb
        if (_maxScrollY > 2f)
        {
            float contentH = h + _maxScrollY;
            float thumbH = MathF.Max(32f, h * (h / contentH));
            float trackH = MathF.Max(1f, h - 16f - thumbH);
            float thumbY = bounds.Top + 8f + (_scrollY / _maxScrollY) * trackH;
            dc.FillRoundRect(
                new RoundRect(new Rect(bounds.Right - 6f, thumbY, 3.5f, thumbH), 2f),
                ArcColor.WithOpacity(tokens.Foreground, 0.16));
        }
    }

    private void PaintEmptyState(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds,
        Paint paintFg,
        Paint paintMuted)
    {
        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + MathF.Min(bounds.Height * 0.42f, 220f);

        string title = !string.IsNullOrWhiteSpace(_searchQuery)
            ? "No products match \u201c" + _searchQuery.Trim() + "\u201d"
            : _statusTab switch
            {
                "low" => "Nothing is running low",
                "archived" => "Nothing archived",
                "draft" => "No drafts",
                _ => "No products match these filters",
            };
        string sub = HasActiveFilters
            ? "Try a wider price range or fewer filters."
            : "Products you add show up here.";
        string cta = HasActiveFilters ? "Clear filters" : "Add product";

        var tLayout = GetCachedText(engine, title, 14f, FontWeight.Medium, MathF.Min(360f, bounds.Width - 40f), 1, false);
        var sLayout = GetCachedText(engine, sub, 13f, FontWeight.Normal, MathF.Min(360f, bounds.Width - 40f), 2, false);
        var bLayout = GetCachedText(engine, cta, 12.5f, FontWeight.Medium, 160f, 1, false);

        DrawText(dc, tLayout, new Point(cx - tLayout.Width * 0.5f, cy - 28f), paintFg);
        DrawText(dc, sLayout, new Point(cx - sLayout.Width * 0.5f, cy - 4f), paintMuted);

        float bw = MathF.Max(108f, bLayout.Width + 28f);
        float bh = 32f;
        var localBtn = new Rect((bounds.Width - bw) * 0.5f, (cy - bounds.Top) + 28f, bw, bh);
        var drawBtn = new Rect(bounds.Left + localBtn.X, bounds.Top + localBtn.Y, bw, bh);
        _emptyActionRect = localBtn;
        _hasEmptyActionRect = true;

        Color btnBg = _hoveredEmptyAction
            ? ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Foreground, isDark ? 0.12 : 0.06)
            : tokens.SurfaceMuted;
        dc.FillRoundRect(new RoundRect(drawBtn, 8f), btnBg);
        dc.StrokeRoundRect(new RoundRect(drawBtn, 8f), tokens.Border, s_stroke1);
        DrawText(dc, bLayout, new Point(drawBtn.Center.X - bLayout.Width * 0.5f, drawBtn.Center.Y - bLayout.Height * 0.5f), paintFg);
    }

    // ----------------------------------------------------------------- Grid View Painting

    private void PaintGridView(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds,
        Paint paintFg,
        Paint paintSec,
        Paint paintMuted,
        Paint paintDanger)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float padX = w < 520f ? 12f : SurfacePadX - 4f;
        float innerW = MathF.Max(120f, w - padX * 2f);

        int cols = w < 540f ? 2 : Math.Max(2, (int)MathF.Floor((innerW + GridGap) / 210f));
        cols = Math.Min(cols, 5);
        _lastGridCols = cols;

        float cardW = (innerW - GridGap * (cols - 1)) / cols;
        float mediaSize = MathF.Max(80f, cardW - CardPad * 2f);
        float infoH = 66f;
        float cardH = CardPad + mediaSize + infoH + CardPad;

        int rows = (_visibleProducts.Count + cols - 1) / cols;
        float totalH = SurfacePadTop + rows * cardH + Math.Max(0, rows - 1) * GridGap + SurfacePadBottom;
        _maxScrollY = MathF.Max(0f, totalH - h);
        _scrollY = Math.Clamp(_scrollY, 0f, _maxScrollY);

        Color hoverBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color openBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.09 : 0.07);
        Color selectedBg = ArcColor.WithOpacity(tokens.Accent, isDark ? 0.14 : 0.085);
        Color badgeBg = isDark ? tokens.SurfaceRaised : tokens.Surface;
        bool anySelected = _selectedIds.Count > 0;

        dc.Save();
        dc.ClipRect(bounds, antiAlias: false);

        for (int i = 0; i < _visibleProducts.Count; i++)
        {
            var p = _visibleProducts[i];
            int r = i / cols;
            int c = i % cols;

            float localX = padX + c * (cardW + GridGap);
            float localY = SurfacePadTop + r * (cardH + GridGap) - _scrollY;
            var cardLocal = new Rect(localX, localY, cardW, cardH);
            var checkLocal = new Rect(localX + CardPad + 6f, localY + CardPad + 6f, 22f, 22f);
            _itemHits.Add(new ItemHitBox(p.Id, cardLocal, checkLocal, default, false, i));

            float drawX = bounds.Left + localX;
            float drawY = bounds.Top + localY;
            if (drawY + cardH < bounds.Top - 8f || drawY > bounds.Bottom + 8f) continue;

            var cardDraw = new Rect(drawX, drawY, cardW, cardH);
            bool isSelected = _selectedIds.Contains(p.Id);
            bool isOpen = _inspectorOpen && string.Equals(_inspectedId, p.Id, StringComparison.Ordinal);
            bool isHovered = string.Equals(_hoveredItemId, p.Id, StringComparison.Ordinal);
            bool isFocused = _surfaceFocused && string.Equals(_focusedItemId, p.Id, StringComparison.Ordinal)
                && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard;

            if (isSelected)
            {
                dc.FillRoundRect(new RoundRect(cardDraw, 14f), selectedBg);
            }
            else if (isOpen)
            {
                dc.FillRoundRect(new RoundRect(cardDraw, 14f), openBg);
            }
            else if (isHovered)
            {
                dc.FillRoundRect(new RoundRect(cardDraw, 14f), hoverBg);
            }

            if (isFocused)
            {
                dc.StrokeRoundRect(new RoundRect(cardDraw.Inflate(-1f), 13f), tokens.FocusRing, s_focusStroke);
            }

            // 1:1 Studio Artwork Tile
            var mediaDraw = new Rect(drawX + CardPad, drawY + CardPad, mediaSize, mediaSize);
            Color? tintOverride = ResolveActiveTint(p);
            PaintProductArtwork(dc, tokens, isDark, p.ArtKind, mediaDraw, 10f, tintOverride, roomMood: isHovered);

            // Top-right badge ("New", "Draft", "Archived")
            string? tagText = !string.Equals(p.Status, "active", StringComparison.Ordinal) ? StatusLabel(p.Status) : p.Badge;
            if (!string.IsNullOrEmpty(tagText))
            {
                var tagLayout = GetCachedText(engine, tagText, 11f, FontWeight.Medium, 80f, 1, false);
                float tw = tagLayout.Width + 14f;
                float th = 20f;
                var tagRect = new Rect(mediaDraw.Right - tw - 7f, mediaDraw.Top + 7f, tw, th);
                dc.FillRoundRect(new RoundRect(tagRect, 10f), badgeBg);
                dc.StrokeRoundRect(new RoundRect(tagRect, 10f), ArcColor.WithOpacity(tokens.Foreground, 0.08), s_stroke1);
                DrawText(dc, tagLayout, new Point(tagRect.X + 7f, tagRect.Center.Y - tagLayout.Height * 0.5f), paintSec);
            }

            // Top-left Checkbox (shown on hover, selected, or when any item selected)
            if (isHovered || isSelected || anySelected)
            {
                var checkDraw = new Rect(bounds.Left + checkLocal.X, bounds.Top + checkLocal.Y, 18f, 18f);
                PaintCheckbox(dc, tokens, isDark, checkDraw, isSelected, false, string.Equals(_hoveredCheckId, p.Id, StringComparison.Ordinal));
            }

            // Product Info Block
            float infoX = drawX + CardPad + 2f;
            float infoW = mediaSize - 4f;
            float y = mediaDraw.Bottom + 9f;

            // Name
            var nameLayout = GetCachedText(engine, p.Name, 13f, FontWeight.Medium, infoW, 1, false);
            DrawText(dc, nameLayout, new Point(infoX, y), paintFg);
            y += 20f;

            // Price (with optional CompareAt strikethrough) + Stock indicator on right
            string priceStr = FormatMoney(p.Price);
            float px = infoX;
            if (p.CompareAt.HasValue)
            {
                string cmpStr = FormatMoney(p.CompareAt.Value);
                var cmpLayout = GetCachedText(engine, cmpStr, 12f, FontWeight.Normal, 64f, 1, true);
                DrawText(dc, cmpLayout, new Point(px, y + 1f), paintMuted);
                float strikeY = y + 1f + cmpLayout.Height * 0.52f;
                dc.DrawLine(new Point(px, strikeY), new Point(px + cmpLayout.Width, strikeY), tokens.TextMuted, s_stroke1);
                px += cmpLayout.Width + 5f;
            }
            var priceLayout = GetCachedText(engine, priceStr, 13f, FontWeight.Medium, 72f, 1, true);
            DrawText(dc, priceLayout, new Point(px, y), p.CompareAt.HasValue ? paintDanger : paintFg);

            // Stock status right-aligned
            PaintStockIndicator(dc, engine, tokens, p, infoX + infoW, y + 1f, rightAligned: true, longLow: false, paintSec, paintDanger);
            y += 20f;

            // Bottom row: Sold / SKU on left, Channel marks on right
            string metaStr = _showSales
                ? string.Format(CultureInfo.InvariantCulture, "{0} sold", p.Sold30)
                : p.Sku;
            var metaLayout = GetCachedText(engine, metaStr, 12f, FontWeight.Normal, MathF.Max(48f, infoW - 72f), 1, true);
            DrawText(dc, metaLayout, new Point(infoX, y), paintMuted);

            PaintChannelMarks(dc, engine, tokens, p.Channels, infoX + infoW, y + 6.5f, rightAligned: true, paintMuted);
        }

        dc.Restore();
    }

    // ----------------------------------------------------------------- List View Painting

    private void PaintListView(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        Rect bounds,
        Paint paintFg,
        Paint paintSec,
        Paint paintMuted,
        Paint paintDanger)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        bool manualSort = string.Equals(_sortBy, "featured", StringComparison.Ordinal);
        bool narrow = w < 600f;
        bool medium = w < 780f;

        float padX = narrow ? 12f : SurfacePadX - 4f;
        float innerW = MathF.Max(200f, w - padX * 2f);

        // Compute responsive column X offsets
        float colCheckW = manualSort ? 50f : 28f;
        float colStatusW = narrow ? 0f : 86f;
        float colStockW = narrow ? 104f : 152f;
        float colPriceW = narrow ? 0f : 74f;
        float colSoldW = (!medium && _showSales) ? 52f : 0f;
        float colChanW = medium ? 0f : 82f;
        float colGap = 10f;
        int activeCols = 2 + (colStatusW > 0 ? 1 : 0) + (colStockW > 0 ? 1 : 0) + (colPriceW > 0 ? 1 : 0) + (colSoldW > 0 ? 1 : 0) + (colChanW > 0 ? 1 : 0);
        float colProdW = MathF.Max(120f, innerW - colCheckW - colStatusW - colStockW - colPriceW - colSoldW - colChanW - colGap * (activeCols - 1));

        float xCheck = padX;
        float xProd = xCheck + colCheckW + colGap;
        float xStatus = xProd + colProdW + colGap;
        float xStock = colStatusW > 0 ? xStatus + colStatusW + colGap : xStatus;
        float xPrice = xStock + colStockW + colGap;
        float xSold = colPriceW > 0 ? xPrice + colPriceW + colGap : xPrice;
        float xChan = colSoldW > 0 ? xSold + colSoldW + colGap : xSold;

        float bodyStartY = SurfacePadTop + ListHeaderH + 4f;
        float totalH = bodyStartY + _visibleProducts.Count * ListRowH + SurfacePadBottom;
        _maxScrollY = MathF.Max(0f, totalH - h);
        _scrollY = Math.Clamp(_scrollY, 0f, _maxScrollY);

        // 1. Paint scrollable rows clipped below sticky table header
        float clipTop = bounds.Top + SurfacePadTop + ListHeaderH;
        dc.Save();
        dc.ClipRect(new Rect(bounds.Left, clipTop, w, MathF.Max(0f, h - (SurfacePadTop + ListHeaderH))), antiAlias: false);

        Color hoverBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.05 : 0.04);
        Color openBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.08 : 0.065);
        Color selectedBg = ArcColor.WithOpacity(tokens.Accent, isDark ? 0.14 : 0.08);

        int dragOriginIdx = _activeDrag is not null ? FindVisibleIndex(_activeDrag.ProductId) : -1;
        int dragTargetIdx = _activeDrag?.TargetIndex ?? -1;

        for (int i = 0; i < _visibleProducts.Count; i++)
        {
            var p = _visibleProducts[i];
            int visualSlot = i;
            if (_activeDrag is not null && dragOriginIdx >= 0)
            {
                if (i == dragOriginIdx) continue;
                if (dragOriginIdx < dragTargetIdx && i > dragOriginIdx && i <= dragTargetIdx) visualSlot = i - 1;
                else if (dragOriginIdx > dragTargetIdx && i >= dragTargetIdx && i < dragOriginIdx) visualSlot = i + 1;
            }

            float localY = bodyStartY + visualSlot * ListRowH - _scrollY;
            var rowLocal = new Rect(padX, localY, innerW, ListRowH - 2f);
            float checkX = manualSort ? xCheck + 24f : xCheck + 2f;
            var checkLocal = new Rect(checkX, localY + (ListRowH - 22f) * 0.5f, 22f, 22f);
            var handleLocal = new Rect(xCheck, localY + (ListRowH - 28f) * 0.5f, 22f, 28f);
            _itemHits.Add(new ItemHitBox(p.Id, rowLocal, checkLocal, handleLocal, manualSort, i));

            float drawY = bounds.Top + localY;
            if (drawY + ListRowH < clipTop - 8f || drawY > bounds.Bottom + 8f) continue;

            PaintListRow(
                dc, engine, tokens, isDark, bounds.Left, drawY, padX, innerW,
                p, manualSort, narrow, xCheck, checkX, xProd, colProdW, xStatus, colStatusW,
                xStock, colStockW, xPrice, colPriceW, xSold, colSoldW, xChan, colChanW,
                hoverBg, openBg, selectedBg, isFloating: false,
                paintFg, paintSec, paintMuted, paintDanger);
        }

        // Draw drop insertion indicator + floating dragged row on top!
        if (_activeDrag is { } drag)
        {
            float slotLocalY = bodyStartY + drag.TargetIndex * ListRowH - _scrollY;
            drag.DropTargetY = slotLocalY;
            var slotDraw = new Rect(bounds.Left + padX, bounds.Top + slotLocalY, innerW, ListRowH - 2f);
            dc.FillRoundRect(new RoundRect(slotDraw, 10f), ArcColor.WithOpacity(tokens.Accent, isDark ? 0.12 : 0.07));
            dc.StrokeRoundRect(new RoundRect(slotDraw, 10f), ArcColor.WithOpacity(tokens.Accent, 0.45), s_dashedStroke);

            int pIdx = FindProductIndex(drag.ProductId);
            if (pIdx >= 0)
            {
                float fy = bounds.Top + drag.CurrentY;
                dc.FillRoundRect(
                    new RoundRect(new Rect(bounds.Left + padX - 1f, fy + 4f, innerW + 2f, ListRowH - 2f), 10f),
                    ArcColor.WithOpacity(Color.Black, isDark ? 0.35 : 0.10));
                PaintListRow(
                    dc, engine, tokens, isDark, bounds.Left, fy, padX, innerW,
                    _products[pIdx], manualSort, narrow, xCheck, manualSort ? xCheck + 24f : xCheck + 2f,
                    xProd, colProdW, xStatus, colStatusW, xStock, colStockW,
                    xPrice, colPriceW, xSold, colSoldW, xChan, colChanW,
                    hoverBg, openBg, selectedBg, isFloating: true,
                    paintFg, paintSec, paintMuted, paintDanger);
            }
        }

        dc.Restore();

        // 2. Paint Sticky Table Header
        var headBgRect = new Rect(bounds.Left, bounds.Top, w, SurfacePadTop + ListHeaderH);
        dc.FillRect(headBgRect, tokens.Surface);
        float headLineY = bounds.Top + SurfacePadTop + ListHeaderH - 0.5f;
        dc.DrawLine(new Point(bounds.Left + padX, headLineY), new Point(bounds.Left + padX + innerW, headLineY), tokens.Border, s_stroke1);

        float hy = bounds.Top + SurfacePadTop + ListHeaderH * 0.5f;
        float hCheckX = manualSort ? xCheck + 24f : xCheck + 2f;
        _selectAllRect = new Rect(hCheckX, SurfacePadTop + (ListHeaderH - 20f) * 0.5f, 20f, 20f);
        _hasSelectAllRect = true;

        bool allSel = _visibleProducts.Count > 0 && _selectedIds.Count >= _visibleProducts.Count && AllVisibleSelected();
        bool someSel = !allSel && AnyVisibleSelected();
        PaintCheckbox(dc, tokens, isDark, new Rect(bounds.Left + _selectAllRect.X, bounds.Top + _selectAllRect.Y, 18f, 18f), allSel, someSel, _hoveredSelectAll);

        // Product column header
        string prodHeadText = manualSort ? "Product, drag to reorder" : "Product";
        var phLayout = GetCachedText(engine, prodHeadText, 12f, FontWeight.Medium, colProdW, 1, false);
        DrawText(dc, phLayout, new Point(bounds.Left + xProd, hy - phLayout.Height * 0.5f), paintMuted);
        if (!manualSort)
        {
            _headerHits.Add(new HeaderSortHit("featured", new Rect(xProd, SurfacePadTop, MathF.Min(100f, colProdW), ListHeaderH)));
        }

        if (colStatusW > 0)
        {
            var stLayout = GetCachedText(engine, "Status", 12f, FontWeight.Medium, colStatusW, 1, false);
            DrawText(dc, stLayout, new Point(bounds.Left + xStatus, hy - stLayout.Height * 0.5f), paintMuted);
        }

        PaintSortableHeader(dc, engine, tokens, bounds, xStock, colStockW, hy, "Inventory", "stock-asc", null, false, paintFg, paintMuted);

        if (colPriceW > 0)
        {
            PaintSortableHeader(dc, engine, tokens, bounds, xPrice, colPriceW, hy, "Price", "price-desc", "price-asc", true, paintFg, paintMuted);
        }
        if (colSoldW > 0)
        {
            PaintSortableHeader(dc, engine, tokens, bounds, xSold, colSoldW, hy, "Sold", "best-selling", null, true, paintFg, paintMuted);
        }
        if (colChanW > 0)
        {
            var chLayout = GetCachedText(engine, "Channels", 12f, FontWeight.Medium, colChanW, 1, false);
            DrawText(dc, chLayout, new Point(bounds.Left + xChan, hy - chLayout.Height * 0.5f), paintMuted);
        }
    }

    private void PaintSortableHeader(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        Rect bounds,
        float localX,
        float colW,
        float centerY,
        string label,
        string primarySort,
        string? toggleSort,
        bool rightAligned,
        Paint paintFg,
        Paint paintMuted)
    {
        bool active = string.Equals(_sortBy, primarySort, StringComparison.Ordinal)
            || (toggleSort is not null && string.Equals(_sortBy, toggleSort, StringComparison.Ordinal));
        bool ascending = string.Equals(_sortBy, "price-asc", StringComparison.Ordinal)
            || string.Equals(_sortBy, "stock-asc", StringComparison.Ordinal);

        var tl = GetCachedText(engine, label, 12f, FontWeight.Medium, colW, 1, false);
        float textX = rightAligned
            ? bounds.Left + localX + colW - tl.Width - (active ? 14f : 0f)
            : bounds.Left + localX;
        DrawText(dc, tl, new Point(textX, centerY - tl.Height * 0.5f), active ? paintFg : paintMuted);

        if (active)
        {
            float cx = textX + tl.Width + 7f;
            var pb = _pathBuilder.Clear();
            if (ascending)
            {
                pb.MoveTo(cx - 3f, centerY + 1.5f).LineTo(cx, centerY - 2f).LineTo(cx + 3f, centerY + 1.5f);
            }
            else
            {
                pb.MoveTo(cx - 3f, centerY - 1.5f).LineTo(cx, centerY + 2f).LineTo(cx + 3f, centerY - 1.5f);
            }
            dc.StrokePath(pb.ToPath(), tokens.Foreground, s_stroke15);
        }

        string nextSort = toggleSort is not null && string.Equals(_sortBy, primarySort, StringComparison.Ordinal)
            ? toggleSort
            : primarySort;
        _headerHits.Add(new HeaderSortHit(nextSort, new Rect(localX, SurfacePadTop, colW, ListHeaderH)));
    }

    private void PaintListRow(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        float boundsLeft,
        float drawY,
        float padX,
        float innerW,
        CatalogProduct p,
        bool manualSort,
        bool narrow,
        float xCheck,
        float checkLocalX,
        float xProd,
        float colProdW,
        float xStatus,
        float colStatusW,
        float xStock,
        float colStockW,
        float xPrice,
        float colPriceW,
        float xSold,
        float colSoldW,
        float xChan,
        float colChanW,
        Color hoverBg,
        Color openBg,
        Color selectedBg,
        bool isFloating,
        Paint paintFg,
        Paint paintSec,
        Paint paintMuted,
        Paint paintDanger)
    {
        var rowDraw = new Rect(boundsLeft + padX, drawY, innerW, ListRowH - 2f);
        bool isSelected = _selectedIds.Contains(p.Id);
        bool isOpen = _inspectorOpen && string.Equals(_inspectedId, p.Id, StringComparison.Ordinal);
        bool isHovered = !isFloating && string.Equals(_hoveredItemId, p.Id, StringComparison.Ordinal);
        bool isFocused = !isFloating && _surfaceFocused && string.Equals(_focusedItemId, p.Id, StringComparison.Ordinal)
            && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard;

        Color fill = isFloating ? tokens.SurfaceRaised
            : isSelected ? selectedBg
            : isOpen ? openBg
            : isHovered ? hoverBg
            : tokens.Surface;

        dc.FillRoundRect(new RoundRect(rowDraw, 10f), fill);
        if (isFloating)
        {
            dc.StrokeRoundRect(new RoundRect(rowDraw, 10f), tokens.BorderStrong, s_stroke1);
        }
        else if (isFocused)
        {
            dc.StrokeRoundRect(new RoundRect(rowDraw.Inflate(-1f), 9f), tokens.FocusRing, s_focusStroke);
        }

        float rowCy = rowDraw.Center.Y;

        // Drag handle (6 dots) when featured sort
        if (manualSort)
        {
            bool hHover = string.Equals(_hoveredHandleId, p.Id, StringComparison.Ordinal) || isFloating;
            Color dotCol = hHover ? tokens.Foreground : tokens.TextMuted;
            float gx = boundsLeft + xCheck + 8f;
            for (int r = -1; r <= 1; r++)
            {
                dc.FillCircle(new Point(gx, rowCy + r * 4.5f), 1.25f, dotCol);
                dc.FillCircle(new Point(gx + 5f, rowCy + r * 4.5f), 1.25f, dotCol);
            }
        }

        // Checkbox
        var checkDraw = new Rect(boundsLeft + checkLocalX, rowCy - 9f, 18f, 18f);
        PaintCheckbox(dc, tokens, isDark, checkDraw, isSelected, false, string.Equals(_hoveredCheckId, p.Id, StringComparison.Ordinal));

        // Product Thumbnail (36x36) + Name + SKU
        var thumbDraw = new Rect(boundsLeft + xProd, rowCy - 18f, 36f, 36f);
        PaintProductArtwork(dc, tokens, isDark, p.ArtKind, thumbDraw, 8f, ResolveActiveTint(p), roomMood: false);

        float textX = boundsLeft + xProd + 46f;
        float textW = MathF.Max(60f, colProdW - 48f);
        var nameLayout = GetCachedText(engine, p.Name, 13f, FontWeight.Medium, textW, 1, false);
        string sub = narrow ? p.Sku + " \u00b7 " + FormatMoney(p.Price) : p.Sku;
        var skuLayout = GetCachedText(engine, sub, 11.5f, FontWeight.Normal, textW, 1, true);
        DrawText(dc, nameLayout, new Point(textX, rowCy - 15f), paintFg);
        DrawText(dc, skuLayout, new Point(textX, rowCy + 2f), paintMuted);

        // Status column
        if (colStatusW > 0)
        {
            PaintStatusIndicator(dc, engine, tokens, isDark, p.Status, boundsLeft + xStatus, rowCy, paintSec);
        }

        // Stock meter + label
        float stockLabelX = boundsLeft + xStock;
        if (!narrow)
        {
            int qty = TotalStock(p);
            string st = StockState(p);
            float frac = Math.Clamp(qty / 80f, 0f, 1f);
            var track = new Rect(stockLabelX, rowCy - 2f, 42f, 4f);
            dc.FillRoundRect(new RoundRect(track, 2f), ArcColor.WithOpacity(tokens.Foreground, 0.10));
            if (frac > 0.01f)
            {
                Color barCol = st == "out" ? tokens.Danger : st == "low" ? tokens.Warning : tokens.Success;
                dc.FillRoundRect(new RoundRect(new Rect(track.X, track.Y, MathF.Max(3f, track.Width * frac), 4f), 2f), barCol);
            }
            stockLabelX += 50f;
        }
        PaintStockIndicator(dc, engine, tokens, p, stockLabelX, rowCy - 7.5f, rightAligned: false, longLow: false, paintSec, paintDanger);

        // Price
        if (colPriceW > 0)
        {
            var prLayout = GetCachedText(engine, FormatMoney(p.Price), 13f, FontWeight.Medium, colPriceW, 1, true);
            DrawText(dc, prLayout, new Point(boundsLeft + xPrice + colPriceW - prLayout.Width, rowCy - prLayout.Height * 0.5f), p.CompareAt.HasValue ? paintDanger : paintFg);
        }

        // Sold 30d
        if (colSoldW > 0)
        {
            var sdLayout = GetCachedText(engine, p.Sold30.ToString(CultureInfo.InvariantCulture), 13f, FontWeight.Normal, colSoldW, 1, true);
            DrawText(dc, sdLayout, new Point(boundsLeft + xSold + colSoldW - sdLayout.Width, rowCy - sdLayout.Height * 0.5f), paintSec);
        }

        // Channels
        if (colChanW > 0)
        {
            PaintChannelMarks(dc, engine, tokens, p.Channels, boundsLeft + xChan, rowCy, rightAligned: false, paintMuted);
        }
    }

    // ----------------------------------------------------------------- Vector Glyphs & Studio Product Artwork

    private void PaintCheckbox(DrawingContext dc, ArcDesignTokens tokens, bool isDark, Rect rect, bool isChecked, bool isMixed, bool isHover)
    {
        var rr = new RoundRect(rect, 5f);
        if (isChecked || isMixed)
        {
            dc.FillRoundRect(rr, tokens.Foreground);
            if (isMixed)
            {
                dc.DrawLine(new Point(rect.X + 4.5f, rect.Center.Y), new Point(rect.Right - 4.5f, rect.Center.Y), tokens.Surface, s_stroke175);
            }
            else
            {
                var check = _pathBuilder.Clear()
                    .MoveTo(rect.X + 4.2f, rect.Center.Y + 0.3f)
                    .LineTo(rect.X + 7.4f, rect.Bottom - 4.8f)
                    .LineTo(rect.Right - 4.2f, rect.Y + 4.8f)
                    .ToPath();
                dc.StrokePath(check, tokens.Surface, s_stroke175);
            }
        }
        else
        {
            dc.FillRoundRect(rr, isDark ? ArcColor.WithOpacity(tokens.SurfaceRaised, 0.92) : ArcColor.WithOpacity(tokens.Surface, 0.94));
            dc.StrokeRoundRect(rr, isHover ? tokens.Foreground : tokens.BorderStrong, s_stroke125);
        }
    }

    private void PaintStockIndicator(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        CatalogProduct p,
        float anchorX,
        float topY,
        bool rightAligned,
        bool longLow,
        Paint paintSec,
        Paint paintDanger)
    {
        int qty = TotalStock(p);
        string st = StockState(p);
        string text = st == "out"
            ? "Out of stock"
            : st == "low"
                ? string.Format(CultureInfo.InvariantCulture, "{0}{1} left", longLow ? "Low, " : "", qty)
                : string.Format(CultureInfo.InvariantCulture, "{0} in stock", qty);

        var tl = GetCachedText(engine, text, 12f, FontWeight.Normal, 100f, 1, true);
        float iconW = 13f;
        float gap = 4f;
        float startX = rightAligned ? anchorX - tl.Width - iconW - gap : anchorX;
        float cy = topY + tl.Height * 0.5f;

        Color iconCol = st == "out" ? tokens.Danger : st == "low" ? tokens.Warning : tokens.TextMuted;
        // Compact isometric box glyph
        var hex = _pathBuilder.Clear()
            .MoveTo(startX + 6.5f, cy - 5.2f)
            .LineTo(startX + 11.5f, cy - 2.6f)
            .LineTo(startX + 11.5f, cy + 2.8f)
            .LineTo(startX + 6.5f, cy + 5.2f)
            .LineTo(startX + 1.5f, cy + 2.8f)
            .LineTo(startX + 1.5f, cy - 2.6f)
            .Close()
            .ToPath();
        dc.StrokePath(hex, iconCol, s_stroke125);
        dc.DrawLine(new Point(startX + 1.8f, cy - 2.4f), new Point(startX + 6.5f, cy + 0.1f), iconCol, s_stroke1);
        dc.DrawLine(new Point(startX + 11.2f, cy - 2.4f), new Point(startX + 6.5f, cy + 0.1f), iconCol, s_stroke1);
        dc.DrawLine(new Point(startX + 6.5f, cy + 0.1f), new Point(startX + 6.5f, cy + 5f), iconCol, s_stroke1);

        DrawText(dc, tl, new Point(startX + iconW + gap, topY), st == "out" ? paintDanger : paintSec);
    }

    private void PaintStatusIndicator(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        string status,
        float x,
        float cy,
        Paint paintSec)
    {
        float cx = x + 6f;
        if (string.Equals(status, "active", StringComparison.Ordinal))
        {
            var c = _pathBuilder.Clear().AddCircle(new Point(cx, cy), 5.2f).ToPath();
            dc.StrokePath(c, tokens.Success, s_stroke125);
            var chk = _pathBuilder.Clear().MoveTo(cx - 2.4f, cy + 0.2f).LineTo(cx - 0.5f, cy + 2.1f).LineTo(cx + 2.6f, cy - 1.8f).ToPath();
            dc.StrokePath(chk, tokens.Success, s_stroke125);
        }
        else if (string.Equals(status, "draft", StringComparison.Ordinal))
        {
            Color info = isDark ? s_infoDark : s_infoLight;
            var c = _pathBuilder.Clear().AddCircle(new Point(cx, cy), 5.2f).ToPath();
            dc.StrokePath(c, info, s_dashedStroke);
        }
        else
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 5f, cy - 4.5f, 10f, 3f), 1f), tokens.TextMuted, s_stroke125);
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 4.2f, cy - 1.5f, 8.4f, 6f), 1f), tokens.TextMuted, s_stroke125);
        }

        var tl = GetCachedText(engine, StatusLabel(status), 12f, FontWeight.Normal, 64f, 1, false);
        DrawText(dc, tl, new Point(x + 17f, cy - tl.Height * 0.5f), paintSec);
    }

    private void PaintChannelMarks(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        IReadOnlyList<string> channels,
        float anchorX,
        float cy,
        bool rightAligned,
        Paint paintMuted)
    {
        if (channels.Count == 0)
        {
            var tl = GetCachedText(engine, "Not listed", 11.5f, FontWeight.Normal, 72f, 1, false);
            float tx = rightAligned ? anchorX - tl.Width : anchorX;
            DrawText(dc, tl, new Point(tx, cy - tl.Height * 0.5f), paintMuted);
            return;
        }

        float step = 16f;
        float totalW = (channels.Count - 1) * step + 12f;
        float startX = rightAligned ? anchorX - totalW + 6f : anchorX + 6f;

        for (int i = 0; i < channels.Count; i++)
        {
            float cx = startX + i * step;
            string ch = channels[i];
            if (string.Equals(ch, "online", StringComparison.Ordinal))
            {
                var c = _pathBuilder.Clear().AddCircle(new Point(cx, cy), 5f).ToPath();
                dc.StrokePath(c, tokens.TextSecondary, s_stroke125);
                var mer = _pathBuilder.Clear().AddEllipse(new Rect(cx - 2.2f, cy - 5f, 4.4f, 10f)).ToPath();
                dc.StrokePath(mer, tokens.TextSecondary, s_stroke1);
                dc.DrawLine(new Point(cx - 4.8f, cy), new Point(cx + 4.8f, cy), tokens.TextSecondary, s_stroke1);
            }
            else if (string.Equals(ch, "instagram", StringComparison.Ordinal))
            {
                dc.StrokeRoundRect(new RoundRect(new Rect(cx - 5f, cy - 5f, 10f, 10f), 2.8f), s_instagramColor, s_stroke125);
                var lens = _pathBuilder.Clear().AddCircle(new Point(cx, cy), 2.3f).ToPath();
                dc.StrokePath(lens, s_instagramColor, s_stroke125);
                dc.FillCircle(new Point(cx + 2.8f, cy - 2.8f), 0.8f, s_instagramColor);
            }
            else if (string.Equals(ch, "tiktok", StringComparison.Ordinal))
            {
                var note = _pathBuilder.Clear()
                    .MoveTo(cx + 1.2f, cy - 4.5f)
                    .LineTo(cx + 1.2f, cy + 2.4f)
                    .AddArc(new Point(cx - 1.3f, cy + 2.4f), 2.5f, 2.5f, 0f, MathF.PI * 1.45f, connect: true)
                    .ToPath();
                dc.StrokePath(note, tokens.Foreground, s_stroke15);
                var flag = _pathBuilder.Clear()
                    .MoveTo(cx + 1.2f, cy - 4.2f)
                    .QuadTo(new Point(cx + 2.4f, cy - 1.5f), new Point(cx + 4.6f, cy - 1.5f))
                    .ToPath();
                dc.StrokePath(flag, tokens.Foreground, s_stroke15);
            }
            else if (string.Equals(ch, "amazon", StringComparison.Ordinal))
            {
                var smile = _pathBuilder.Clear()
                    .MoveTo(cx - 4.6f, cy + 1.5f)
                    .QuadTo(new Point(cx, cy + 5.2f), new Point(cx + 4.6f, cy + 1.2f))
                    .ToPath();
                dc.StrokePath(smile, s_amazonColor, s_stroke15);
                dc.DrawLine(new Point(cx + 2.8f, cy + 0.6f), new Point(cx + 5f, cy + 1.2f), s_amazonColor, s_stroke125);
                dc.DrawLine(new Point(cx + 4.2f, cy + 3.4f), new Point(cx + 5f, cy + 1.2f), s_amazonColor, s_stroke125);
                var aArch = _pathBuilder.Clear()
                    .MoveTo(cx - 2.2f, cy - 0.8f)
                    .QuadTo(new Point(cx, cy - 4.8f), new Point(cx + 2.2f, cy - 0.8f))
                    .ToPath();
                dc.StrokePath(aArch, s_amazonColor, s_stroke125);
            }
        }
    }

    private Color? ResolveActiveTint(CatalogProduct p)
    {
        if (_activeColorOverride.TryGetValue(p.Id, out string? colorId))
        {
            return ResolveSwatchColor(colorId);
        }
        return p.Colors.Count > 0 ? ResolveSwatchColor(p.Colors[0]) : null;
    }

    private static Color ResolveSwatchColor(string colorId) => colorId switch
    {
        "oat" => Color.FromRgb(0xD8, 0xCB, 0xB3),
        "clay" => Color.FromRgb(0xB5, 0x6A, 0x4C),
        "sage" => Color.FromRgb(0x98, 0xA5, 0x8A),
        "charcoal" => Color.FromRgb(0x3B, 0x3A, 0x38),
        "chalk" => Color.FromRgb(0xF1, 0xEE, 0xE7),
        _ => Color.FromRgb(0xD8, 0xCB, 0xB3),
    };

    /// <summary>
    /// Renders bespoke Scandinavian studio vector product photography directly onto the <see cref="DrawingContext"/>
    /// for each of the 14 Oakmere SKUs (crisp at both 180px grid cards and 36px list thumbnails).
    /// </summary>
    private void PaintProductArtwork(
        DrawingContext dc,
        ArcDesignTokens tokens,
        bool isDark,
        string artKind,
        Rect rect,
        float radius,
        Color? primarySwatch,
        bool roomMood)
    {
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        Color swatch = primarySwatch ?? Color.FromRgb(0xD8, 0xCB, 0xB3);
        var key = new ArtworkCacheKey(
            artKind,
            (int)MathF.Round(rect.Width * 10f),
            (int)MathF.Round(rect.Height * 10f),
            (int)MathF.Round(radius * 10f),
            swatch,
            isDark,
            roomMood);

        if (!_artworkCache.TryGetValue(key, out var cached))
        {
            if (_artworkCache.Count >= 64) _artworkCache.Clear();
            _artCacheDc.Reset(1024);
            RecordProductArtwork(_artCacheDc, tokens, isDark, artKind, new Rect(0f, 0f, rect.Width, rect.Height), radius, swatch, roomMood);
            cached = _artCacheDc.Finish();
            _artworkCache[key] = cached;
        }

        dc.Save();
        dc.Translate(rect.Left, rect.Top);
        dc.DrawDisplayList(cached);
        dc.Restore();
    }

    private void RecordProductArtwork(
        DrawingContext dc,
        ArcDesignTokens tokens,
        bool isDark,
        string artKind,
        Rect rect,
        float radius,
        Color swatch,
        bool roomMood)
    {
        var rr = new RoundRect(rect, radius);

        if (string.Equals(artKind, "empty", StringComparison.Ordinal))
        {
            dc.FillRoundRect(rr, tokens.SurfaceMuted);
            float cx = rect.Center.X;
            float cy = rect.Center.Y;
            float r = MathF.Min(rect.Width, rect.Height) * 0.16f;
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - r, cy - r, r * 2f, r * 2f), 3f), tokens.TextMuted, s_stroke125);
            dc.DrawLine(new Point(cx - r * 1.15f, cy - r * 1.15f), new Point(cx + r * 1.15f, cy + r * 1.15f), tokens.TextMuted, s_stroke125);
            return;
        }

        // Warm studio backdrop subtly harmonized with product palette
        Color studioBase = isDark
            ? ArcColor.LerpOklab(Color.FromRgb(0x26, 0x25, 0x23), swatch, roomMood ? 0.18 : 0.10)
            : ArcColor.LerpOklab(Color.FromRgb(0xF3, 0xF0, 0xEA), swatch, roomMood ? 0.22 : 0.12);
        Color studioWall = isDark
            ? ArcColor.LerpOklab(studioBase, Color.FromRgb(0x3A, 0x38, 0x34), 0.35)
            : ArcColor.LerpOklab(studioBase, Color.White, 0.45);
        Color studioFloor = isDark
            ? ArcColor.LerpOklab(studioBase, Color.Black, 0.22)
            : ArcColor.LerpOklab(studioBase, Color.FromRgb(0xC8, 0xBE, 0xAE), 0.28);

        dc.Save();
        dc.ClipRect(rect, antiAlias: false);
        dc.FillRoundRect(rr, studioBase);

        // Soft studio window light arch + horizon floor plane
        float w = rect.Width;
        float h = rect.Height;
        float x = rect.X;
        float y = rect.Y;

        dc.FillRect(new Rect(x, y + h * 0.68f, w, h * 0.32f), studioFloor);
        if (w >= 64f)
        {
            dc.FillEllipse(new Rect(x + w * 0.12f, y - h * 0.08f, w * 0.76f, h * 0.62f), ArcColor.WithOpacity(studioWall, isDark ? 0.45 : 0.65));
        }

        // Ground contact shadow ellipse
        dc.FillEllipse(new Rect(x + w * 0.20f, y + h * 0.72f, w * 0.60f, h * 0.12f), ArcColor.WithOpacity(Color.Black, isDark ? 0.32 : 0.11));

        Color oak = Color.FromRgb(0xB8, 0x93, 0x67);
        Color oakDark = Color.FromRgb(0x88, 0x67, 0x42);
        Color walnut = Color.FromRgb(0x5B, 0x3E, 0x2B);
        Color walnutLight = Color.FromRgb(0x7D, 0x58, 0x3F);
        Color linen = ArcColor.LerpOklab(Color.FromRgb(0xEC, 0xE5, 0xD8), swatch, 0.55);
        Color linenShade = ArcColor.LerpOklab(linen, Color.FromRgb(0x52, 0x48, 0x3C), 0.26);
        Color clay = ArcColor.LerpOklab(Color.FromRgb(0xB5, 0x6A, 0x4C), swatch, 0.45);
        Color stone = ArcColor.LerpOklab(Color.FromRgb(0xE8, 0xE2, 0xD6), swatch, 0.42);
        Color glass = isDark ? Color.FromRgb(0xC6, 0xD4, 0xDC) : Color.FromRgb(0x9C, 0xB4, 0xC2);
        float quantW = MathF.Round(w);
        if (quantW != _cachedArtW)
        {
            _cachedArtW = quantW;
            _cachedArtFrameStroke = new Stroke(MathF.Max(1.2f, w * 0.022f), StrokeCap.Round, StrokeJoin.Round);
            _cachedArtThinStroke = new Stroke(MathF.Max(0.8f, w * 0.012f), StrokeCap.Round, StrokeJoin.Round);
        }
        var frameStroke = _cachedArtFrameStroke;
        var thinStroke = _cachedArtThinStroke;

        switch (artKind)
        {
            case "lounge-chair":
            {
                // Oak legs & armrests
                dc.DrawLine(new Point(x + w * 0.26f, y + h * 0.78f), new Point(x + w * 0.34f, y + h * 0.34f), oakDark, frameStroke);
                dc.DrawLine(new Point(x + w * 0.74f, y + h * 0.78f), new Point(x + w * 0.66f, y + h * 0.34f), oakDark, frameStroke);
                dc.DrawLine(new Point(x + w * 0.24f, y + h * 0.52f), new Point(x + w * 0.76f, y + h * 0.52f), oak, frameStroke);
                // Woven paper-cord backrest & seat
                var back = new RoundRect(new Rect(x + w * 0.31f, y + h * 0.27f, w * 0.38f, h * 0.24f), w * 0.04f);
                dc.FillRoundRect(back, linen);
                dc.StrokeRoundRect(back, oakDark, thinStroke);
                var seat = new RoundRect(new Rect(x + w * 0.25f, y + h * 0.50f, w * 0.50f, h * 0.14f), w * 0.035f);
                dc.FillRoundRect(seat, ArcColor.LerpOklab(linen, oak, 0.25));
                dc.StrokeRoundRect(seat, oakDark, thinStroke);
                if (w >= 64f)
                {
                    for (int k = 1; k <= 4; k++)
                    {
                        float lx = x + w * (0.31f + k * 0.075f);
                        dc.DrawLine(new Point(lx, y + h * 0.29f), new Point(lx, y + h * 0.49f), ArcColor.WithOpacity(oakDark, 0.35), thinStroke);
                    }
                }
                break;
            }
            case "table-lamp":
            {
                // Warm glow halo
                var halo = _pathBuilder.Clear().AddEllipse(new Rect(x + w * 0.22f, y + h * 0.44f, w * 0.56f, h * 0.18f)).ToPath();
                dc.FillPath(halo, ArcColor.WithOpacity(Color.FromRgb(0xF6, 0xD2, 0x8B), isDark ? 0.34 : 0.42));
                // Base stem
                var stem = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.44f, y + h * 0.50f)
                    .LineTo(x + w * 0.56f, y + h * 0.50f)
                    .LineTo(x + w * 0.61f, y + h * 0.76f)
                    .LineTo(x + w * 0.39f, y + h * 0.76f)
                    .Close()
                    .ToPath();
                dc.FillPath(stem, ArcColor.LerpOklab(stone, Color.FromRgb(0xD5, 0xCE, 0xC2), 0.35));
                // Opal mushroom dome
                var dome = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.23f, y + h * 0.51f)
                    .AddArc(new Point(x + w * 0.50f, y + h * 0.51f), w * 0.27f, h * 0.26f, MathF.PI, MathF.PI, connect: true)
                    .Close()
                    .ToPath();
                dc.FillPath(dome, Color.FromRgb(0xFA, 0xF8, 0xF3));
                dc.StrokePath(dome, ArcColor.WithOpacity(Color.Black, 0.10), thinStroke);
                break;
            }
            case "linen-throw":
            {
                // Layered folded linen stack
                for (int layer = 2; layer >= 0; layer--)
                {
                    float ly = y + h * (0.34f + layer * 0.12f);
                    Color layerCol = layer == 0 ? linen : layer == 1 ? ArcColor.LerpOklab(linen, Color.FromRgb(0x98, 0xA5, 0x8A), 0.35) : linenShade;
                    var fold = new RoundRect(new Rect(x + w * 0.20f, ly, w * 0.60f, h * 0.15f), w * 0.05f);
                    dc.FillRoundRect(fold, layerCol);
                    dc.StrokeRoundRect(fold, ArcColor.WithOpacity(Color.Black, 0.10), thinStroke);
                }
                // Fringed edge tassels
                if (w >= 52f)
                {
                    for (int t = 0; t < 7; t++)
                    {
                        float tx = x + w * (0.24f + t * 0.085f);
                        dc.DrawLine(new Point(tx, y + h * 0.73f), new Point(tx, y + h * 0.80f), linenShade, thinStroke);
                    }
                }
                break;
            }
            case "glass-carafe":
            {
                // Ribbed carafe silhouette
                var body = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.40f, y + h * 0.22f)
                    .LineTo(x + w * 0.54f, y + h * 0.22f)
                    .CubicTo(new Point(x + w * 0.54f, y + h * 0.38f), new Point(x + w * 0.62f, y + h * 0.44f), new Point(x + w * 0.62f, y + h * 0.74f))
                    .LineTo(x + w * 0.32f, y + h * 0.74f)
                    .CubicTo(new Point(x + w * 0.32f, y + h * 0.44f), new Point(x + w * 0.40f, y + h * 0.38f), new Point(x + w * 0.40f, y + h * 0.22f))
                    .Close()
                    .ToPath();
                dc.FillPath(body, ArcColor.WithOpacity(glass, 0.36));
                dc.StrokePath(body, ArcColor.WithOpacity(glass, 0.85), thinStroke);
                // Vertical ribs
                for (int r = -1; r <= 1; r++)
                {
                    float rx = x + w * (0.47f + r * 0.06f);
                    dc.DrawLine(new Point(rx, y + h * 0.46f), new Point(rx, y + h * 0.72f), ArcColor.WithOpacity(Color.White, 0.55), thinStroke);
                }
                // Matching tumbler
                var cup = new RoundRect(new Rect(x + w * 0.64f, y + h * 0.56f, w * 0.16f, h * 0.18f), w * 0.025f);
                dc.FillRoundRect(cup, ArcColor.WithOpacity(glass, 0.42));
                dc.StrokeRoundRect(cup, ArcColor.WithOpacity(glass, 0.85), thinStroke);
                break;
            }
            case "stoneware-cups":
            {
                // Pair of speckled stoneware cups
                var leftCup = new RoundRect(new Rect(x + w * 0.22f, y + h * 0.44f, w * 0.25f, h * 0.30f), w * 0.06f);
                var rightCup = new RoundRect(new Rect(x + w * 0.52f, y + h * 0.40f, w * 0.25f, h * 0.34f), w * 0.06f);
                dc.FillRoundRect(leftCup, stone);
                dc.FillRoundRect(rightCup, ArcColor.LerpOklab(stone, clay, 0.28));
                dc.StrokeRoundRect(leftCup, ArcColor.WithOpacity(oakDark, 0.28), thinStroke);
                dc.StrokeRoundRect(rightCup, ArcColor.WithOpacity(oakDark, 0.28), thinStroke);
                // Rim bands & kiln speckles
                dc.DrawLine(new Point(x + w * 0.24f, y + h * 0.46f), new Point(x + w * 0.45f, y + h * 0.46f), clay, thinStroke);
                dc.DrawLine(new Point(x + w * 0.54f, y + h * 0.42f), new Point(x + w * 0.75f, y + h * 0.42f), oakDark, thinStroke);
                if (w >= 64f)
                {
                    dc.FillCircle(new Point(x + w * 0.31f, y + h * 0.56f), 1.3f, oakDark);
                    dc.FillCircle(new Point(x + w * 0.39f, y + h * 0.63f), 1.1f, oakDark);
                    dc.FillCircle(new Point(x + w * 0.62f, y + h * 0.54f), 1.3f, oakDark);
                    dc.FillCircle(new Point(x + w * 0.69f, y + h * 0.62f), 1.1f, oakDark);
                }
                break;
            }
            case "stacked-bowls":
            {
                Color darkBowl = Color.FromRgb(0x3B, 0x3A, 0x38);
                Color lightBowl = Color.FromRgb(0xEC, 0xE7, 0xDE);
                // Bottom bowl
                var b1 = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.20f, y + h * 0.56f)
                    .LineTo(x + w * 0.80f, y + h * 0.56f)
                    .CubicTo(new Point(x + w * 0.78f, y + h * 0.77f), new Point(x + w * 0.22f, y + h * 0.77f), new Point(x + w * 0.20f, y + h * 0.56f))
                    .Close()
                    .ToPath();
                dc.FillPath(b1, darkBowl);
                // Top nested bowl
                var b2 = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.24f, y + h * 0.40f)
                    .LineTo(x + w * 0.76f, y + h * 0.40f)
                    .CubicTo(new Point(x + w * 0.74f, y + h * 0.59f), new Point(x + w * 0.26f, y + h * 0.59f), new Point(x + w * 0.24f, y + h * 0.40f))
                    .Close()
                    .ToPath();
                dc.FillPath(b2, lightBowl);
                dc.StrokePath(b2, ArcColor.WithOpacity(Color.Black, 0.14), thinStroke);
                break;
            }
            case "ceramic-lamp":
            {
                // Sculptural arch ceramic base
                var arch = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.34f, y + h * 0.76f)
                    .LineTo(x + w * 0.34f, y + h * 0.57f)
                    .AddArc(new Point(x + w * 0.50f, y + h * 0.57f), w * 0.16f, h * 0.14f, MathF.PI, MathF.PI, connect: true)
                    .LineTo(x + w * 0.66f, y + h * 0.76f)
                    .Close()
                    .ToPath();
                dc.FillPath(arch, clay);
                // Inner arch cutout
                var cut = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.44f, y + h * 0.76f)
                    .LineTo(x + w * 0.44f, y + h * 0.63f)
                    .AddArc(new Point(x + w * 0.50f, y + h * 0.63f), w * 0.06f, h * 0.06f, MathF.PI, MathF.PI, connect: true)
                    .LineTo(x + w * 0.56f, y + h * 0.76f)
                    .Close()
                    .ToPath();
                dc.FillPath(cut, studioFloor);
                // Tapered linen drum shade
                var shade = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.30f, y + h * 0.23f)
                    .LineTo(x + w * 0.70f, y + h * 0.23f)
                    .LineTo(x + w * 0.75f, y + h * 0.48f)
                    .LineTo(x + w * 0.25f, y + h * 0.48f)
                    .Close()
                    .ToPath();
                dc.FillPath(shade, Color.FromRgb(0xF5, 0xEE, 0xE2));
                dc.StrokePath(shade, ArcColor.WithOpacity(oakDark, 0.22), thinStroke);
                break;
            }
            case "reading-chair":
            {
                Color boucle = ArcColor.LerpOklab(Color.FromRgb(0x4A, 0x4B, 0x48), swatch, 0.55);
                Color boucleLight = ArcColor.LerpOklab(boucle, Color.White, 0.18);
                // Ash tapered legs
                dc.DrawLine(new Point(x + w * 0.29f, y + h * 0.66f), new Point(x + w * 0.25f, y + h * 0.78f), oakDark, frameStroke);
                dc.DrawLine(new Point(x + w * 0.71f, y + h * 0.66f), new Point(x + w * 0.75f, y + h * 0.78f), oakDark, frameStroke);
                // Rounded plush back + arms + cushion
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.25f, y + h * 0.26f, w * 0.50f, h * 0.36f), w * 0.12f), boucle);
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.20f, y + h * 0.48f, w * 0.60f, h * 0.20f), w * 0.08f), boucleLight);
                dc.StrokeRoundRect(new RoundRect(new Rect(x + w * 0.20f, y + h * 0.48f, w * 0.60f, h * 0.20f), w * 0.08f), ArcColor.WithOpacity(Color.Black, 0.12), thinStroke);
                break;
            }
            case "pillowcases":
            {
                // Oak headboard strip
                dc.FillRect(new Rect(x + w * 0.12f, y + h * 0.24f, w * 0.76f, h * 0.24f), ArcColor.WithOpacity(oak, 0.45));
                // Back pillow & front striped pillow
                var p1 = new RoundRect(new Rect(x + w * 0.18f, y + h * 0.34f, w * 0.42f, h * 0.34f), w * 0.07f);
                var p2 = new RoundRect(new Rect(x + w * 0.40f, y + h * 0.38f, w * 0.42f, h * 0.34f), w * 0.07f);
                dc.FillRoundRect(p1, linenShade);
                dc.FillRoundRect(p2, linen);
                dc.StrokeRoundRect(p2, ArcColor.WithOpacity(Color.Black, 0.10), thinStroke);
                if (w >= 56f)
                {
                    for (int s = 1; s <= 4; s++)
                    {
                        float sx = x + w * (0.40f + s * 0.085f);
                        dc.DrawLine(new Point(sx, y + h * 0.40f), new Point(sx, y + h * 0.70f), ArcColor.WithOpacity(Color.FromRgb(0x6E, 0x7A, 0x62), 0.42), thinStroke);
                    }
                }
                break;
            }
            case "pendant-light":
            {
                // Ceiling cord
                dc.DrawLine(new Point(x + w * 0.50f, y), new Point(x + w * 0.50f, y + h * 0.28f), oakDark, thinStroke);
                // Warm inner bulb glow
                dc.FillCircle(new Point(x + w * 0.50f, y + h * 0.54f), w * 0.09f, Color.FromRgb(0xFB, 0xDF, 0x9C));
                // Woven rattan bell dome
                var dome = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.22f, y + h * 0.56f)
                    .AddArc(new Point(x + w * 0.50f, y + h * 0.56f), w * 0.28f, h * 0.29f, MathF.PI, MathF.PI, connect: true)
                    .Close()
                    .ToPath();
                dc.FillPath(dome, oak);
                dc.StrokePath(dome, oakDark, thinStroke);
                if (w >= 64f)
                {
                    for (int k = 1; k <= 3; k++)
                    {
                        float ly = y + h * (0.34f + k * 0.065f);
                        float inset = (4 - k) * w * 0.045f;
                        dc.DrawLine(new Point(x + w * 0.22f + inset, ly), new Point(x + w * 0.78f - inset, ly), ArcColor.WithOpacity(oakDark, 0.45), thinStroke);
                    }
                }
                break;
            }
            case "writing-desk":
            {
                // Angled walnut legs
                dc.DrawLine(new Point(x + w * 0.22f, y + h * 0.46f), new Point(x + w * 0.18f, y + h * 0.77f), walnut, frameStroke);
                dc.DrawLine(new Point(x + w * 0.78f, y + h * 0.46f), new Point(x + w * 0.82f, y + h * 0.77f), walnut, frameStroke);
                // Tabletop + slim drawer box
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.16f, y + h * 0.40f, w * 0.68f, h * 0.09f), w * 0.02f), walnutLight);
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.22f, y + h * 0.49f, w * 0.26f, h * 0.08f), w * 0.015f), walnut);
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.52f, y + h * 0.49f, w * 0.26f, h * 0.08f), w * 0.015f), walnut);
                // Small notebook on desk
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.58f, y + h * 0.35f, w * 0.16f, h * 0.05f), w * 0.01f), stone);
                break;
            }
            case "dining-table":
            {
                // Pedestal base
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.43f, y + h * 0.48f, w * 0.14f, h * 0.26f), w * 0.03f), oakDark);
                var foot = _pathBuilder.Clear().AddEllipse(new Rect(x + w * 0.34f, y + h * 0.70f, w * 0.32f, h * 0.08f)).ToPath();
                dc.FillPath(foot, oakDark);
                // Round white oak tabletop perspective ellipse
                var top = _pathBuilder.Clear().AddEllipse(new Rect(x + w * 0.15f, y + h * 0.34f, w * 0.70f, h * 0.20f)).ToPath();
                dc.FillPath(top, oak);
                dc.StrokePath(top, oakDark, thinStroke);
                break;
            }
            case "boucle-sofa":
            {
                Color cream = Color.FromRgb(0xF1, 0xEC, 0xE2);
                Color creamShade = Color.FromRgb(0xDF, 0xD7, 0xC8);
                // Oak legs
                dc.DrawLine(new Point(x + w * 0.18f, y + h * 0.67f), new Point(x + w * 0.18f, y + h * 0.76f), oakDark, frameStroke);
                dc.DrawLine(new Point(x + w * 0.82f, y + h * 0.67f), new Point(x + w * 0.82f, y + h * 0.76f), oakDark, frameStroke);
                // Three-seat sofa back + arms + base
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.14f, y + h * 0.36f, w * 0.72f, h * 0.24f), w * 0.08f), creamShade);
                dc.FillRoundRect(new RoundRect(new Rect(x + w * 0.12f, y + h * 0.50f, w * 0.76f, h * 0.19f), w * 0.06f), cream);
                dc.StrokeRoundRect(new RoundRect(new Rect(x + w * 0.12f, y + h * 0.50f, w * 0.76f, h * 0.19f), w * 0.06f), ArcColor.WithOpacity(oakDark, 0.20), thinStroke);
                // Seat seams
                dc.DrawLine(new Point(x + w * 0.38f, y + h * 0.51f), new Point(x + w * 0.38f, y + h * 0.67f), ArcColor.WithOpacity(oakDark, 0.18), thinStroke);
                dc.DrawLine(new Point(x + w * 0.62f, y + h * 0.51f), new Point(x + w * 0.62f, y + h * 0.67f), ArcColor.WithOpacity(oakDark, 0.18), thinStroke);
                break;
            }
            default: // "wine-carafe"
            {
                var decanter = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.44f, y + h * 0.22f)
                    .LineTo(x + w * 0.56f, y + h * 0.22f)
                    .CubicTo(new Point(x + w * 0.56f, y + h * 0.40f), new Point(x + w * 0.68f, y + h * 0.52f), new Point(x + w * 0.65f, y + h * 0.75f))
                    .LineTo(x + w * 0.35f, y + h * 0.75f)
                    .CubicTo(new Point(x + w * 0.32f, y + h * 0.52f), new Point(x + w * 0.44f, y + h * 0.40f), new Point(x + w * 0.44f, y + h * 0.22f))
                    .Close()
                    .ToPath();
                dc.FillPath(decanter, ArcColor.WithOpacity(glass, 0.34));
                var wine = _pathBuilder.Clear()
                    .MoveTo(x + w * 0.36f, y + h * 0.58f)
                    .LineTo(x + w * 0.64f, y + h * 0.58f)
                    .LineTo(x + w * 0.65f, y + h * 0.74f)
                    .LineTo(x + w * 0.35f, y + h * 0.74f)
                    .Close()
                    .ToPath();
                dc.FillPath(wine, Color.FromRgb(0x7E, 0x22, 0x35));
                dc.StrokePath(decanter, ArcColor.WithOpacity(glass, 0.85), thinStroke);
                break;
            }
        }

        dc.Restore();
        dc.StrokeRoundRect(rr, ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.10 : 0.06), s_stroke1);
    }

    // ----------------------------------------------------------------- Pointer, Drag-Reorder, Wheel & Keyboard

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

        // 1. Empty state CTA
        if (_hasEmptyActionRect && _emptyActionRect.Contains(pt))
        {
            if (HasActiveFilters) ClearFilters();
            else AddProduct();
            return;
        }

        // 2. List header Select All & Sortable headers
        if (string.Equals(_viewMode, "list", StringComparison.Ordinal))
        {
            if (_hasSelectAllRect && _selectAllRect.Contains(pt))
            {
                bool allSel = _visibleProducts.Count > 0 && AllVisibleSelected();
                SelectAllVisible(!allSel);
                return;
            }
            for (int i = 0; i < _headerHits.Count; i++)
            {
                if (_headerHits[i].Rect.Contains(pt))
                {
                    SetSort(_headerHits[i].SortId);
                    return;
                }
            }
        }

        // 3. Item interactions (checkbox, drag handle, card/row hit)
        for (int i = _itemHits.Count - 1; i >= 0; i--)
        {
            var hit = _itemHits[i];
            if (hit.CheckRect.Contains(pt))
            {
                bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
                ToggleSelectProduct(hit.ProductId, null, shift);
                return;
            }
            if (hit.HasHandle && hit.HandleRect.Contains(pt))
            {
                _pendingDrag = new PendingRowDrag
                {
                    ProductId = hit.ProductId,
                    OriginIndex = hit.VisibleIndex,
                    RowY = hit.CardRect.Y,
                    StartY = pt.Y,
                    GrabOffsetY = pt.Y - hit.CardRect.Y,
                    PointerId = e.PointerId,
                };
                _surfaceRef.Current?.SetPointerCapture(e.PointerId);
                return;
            }
            if (hit.CardRect.Contains(pt))
            {
                bool mod = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Shift)) != 0;
                if (mod)
                {
                    ToggleSelectProduct(hit.ProductId, null, (e.Modifiers & KeyModifiers.Shift) != 0);
                }
                else
                {
                    OpenProduct(hit.ProductId);
                }
                return;
            }
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocal(e.Position, out var pt)) return;

        // Promote pending row drag once past threshold
        if (_pendingDrag is { } pending && _activeDrag is null)
        {
            if (MathF.Abs(pt.Y - pending.StartY) >= DragThresholdPx)
            {
                _activeDrag = new ActiveRowDrag
                {
                    ProductId = pending.ProductId,
                    OriginIndex = pending.OriginIndex,
                    TargetIndex = pending.OriginIndex,
                    CurrentY = pending.RowY,
                    DropTargetY = pending.RowY,
                    GrabOffsetY = pending.GrabOffsetY,
                    Scale = 1.0,
                    ScaleTarget = 1.015,
                };
                _pendingDrag = null;
                _surfaceRef.Current?.SetStyleOverride("cursor", "grabbing");
                if (EffectiveMotionLevel == ArcMotionLevel.Full) EnsureLoop();
                InvalidateSurfacePaint();
            }
            return;
        }

        if (_activeDrag is { IsDropping: false } drag)
        {
            float nextY = pt.Y - drag.GrabOffsetY;
            float bodyStartY = SurfacePadTop + ListHeaderH + 4f;
            float relY = nextY + _scrollY - bodyStartY + ListRowH * 0.5f;
            int targetIdx = Math.Clamp((int)MathF.Floor(relY / ListRowH), 0, Math.Max(0, _visibleProducts.Count - 1));
            if (MathF.Abs(nextY - drag.CurrentY) < 0.25f && targetIdx == drag.TargetIndex) return;
            drag.CurrentY = nextY;
            drag.TargetIndex = targetIdx;
            InvalidateSurfacePaint();
            return;
        }

        // Hover hit-testing
        bool nextEmpty = _hasEmptyActionRect && _emptyActionRect.Contains(pt);
        bool nextSelAll = _hasSelectAllRect && _selectAllRect.Contains(pt);
        string? nextItem = null;
        string? nextCheck = null;
        string? nextHandle = null;

        if (!nextEmpty && !nextSelAll)
        {
            for (int i = _itemHits.Count - 1; i >= 0; i--)
            {
                var hit = _itemHits[i];
                if (hit.CheckRect.Contains(pt))
                {
                    nextItem = hit.ProductId;
                    nextCheck = hit.ProductId;
                    break;
                }
                if (hit.HasHandle && hit.HandleRect.Contains(pt))
                {
                    nextItem = hit.ProductId;
                    nextHandle = hit.ProductId;
                    break;
                }
                if (hit.CardRect.Contains(pt))
                {
                    nextItem = hit.ProductId;
                    break;
                }
            }
        }

        if (nextEmpty != _hoveredEmptyAction
            || nextSelAll != _hoveredSelectAll
            || !string.Equals(nextItem, _hoveredItemId, StringComparison.Ordinal)
            || !string.Equals(nextCheck, _hoveredCheckId, StringComparison.Ordinal)
            || !string.Equals(nextHandle, _hoveredHandleId, StringComparison.Ordinal))
        {
            _hoveredEmptyAction = nextEmpty;
            _hoveredSelectAll = nextSelAll;
            _hoveredItemId = nextItem;
            _hoveredCheckId = nextCheck;
            _hoveredHandleId = nextHandle;

            string cursor = nextHandle is not null ? "grab" : (nextItem is not null || nextEmpty || nextSelAll) ? "pointer" : "default";
            _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerUp(PointerEvent e) => FinishPointer(e, cancelled: false);
    private void HandlePointerCancel(PointerEvent e) => FinishPointer(e, cancelled: true);

    private void FinishPointer(PointerEvent e, bool cancelled)
    {
        if (_surfaceRef.Current is { } el && el.HasPointerCapture(e.PointerId))
        {
            el.ReleasePointerCapture(e.PointerId);
        }

        _pendingDrag = null;

        if (_activeDrag is { IsDropping: false } drag)
        {
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            drag.IsDropping = true;
            drag.CancelOnCommit = cancelled;
            drag.ScaleTarget = 1.0;

            if (cancelled)
            {
                drag.TargetIndex = drag.OriginIndex;
            }

            if (EffectiveMotionLevel != ArcMotionLevel.Full)
            {
                CommitRowDrag(cancelled);
                return;
            }

            EnsureLoop();
            InvalidateSurfacePaint();
        }
    }

    private void CommitRowDrag(bool cancelled)
    {
        var drag = _activeDrag;
        _activeDrag = null;
        if (drag is null) return;
        if (!cancelled && drag.TargetIndex != drag.OriginIndex)
        {
            ReorderVisibleProduct(drag.ProductId, drag.TargetIndex);
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_activeDrag is not null) return;
        if (_hoveredItemId is null && _hoveredCheckId is null && _hoveredHandleId is null && !_hoveredSelectAll && !_hoveredEmptyAction) return;
        _hoveredItemId = null;
        _hoveredCheckId = null;
        _hoveredHandleId = null;
        _hoveredSelectAll = false;
        _hoveredEmptyAction = false;
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");
        InvalidateSurfacePaint();
    }

    private void HandleWheel(WheelEvent e)
    {
        if (_maxScrollY <= 0.5f || MathF.Abs(e.DeltaY) <= 0.1f) return;
        float next = Math.Clamp(_scrollY + e.DeltaY, 0f, _maxScrollY);
        if (MathF.Abs(next - _scrollY) > 0.1f)
        {
            _scrollY = next;
            e.PreventDefault();
            InvalidateSurfacePaint();
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        if (_focusedItemId is null && _visibleProducts.Count > 0)
        {
            _focusedItemId = _visibleProducts[0].Id;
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
                CommitRowDrag(cancelled: true);
                return;
            }
            if (_selectedIds.Count > 0)
            {
                e.PreventDefault();
                ClearSelection();
                return;
            }
            if (_sidebarOpenNarrow)
            {
                e.PreventDefault();
                _sidebarOpenNarrow = false;
                _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
                return;
            }
            if (_inspectorOpen)
            {
                e.PreventDefault();
                OpenProduct(null);
                return;
            }
        }

        if (_visibleProducts.Count == 0) return;

        if (e.Key == "j" || e.Key == "J")
        {
            e.PreventDefault();
            StepInspectedProduct(1);
            return;
        }
        if (e.Key == "k" || e.Key == "K")
        {
            e.PreventDefault();
            StepInspectedProduct(-1);
            return;
        }

        string curId = _focusedItemId ?? _visibleProducts[0].Id;
        int curIdx = FindVisibleIndex(curId);
        if (curIdx < 0) curIdx = 0;

        if (e.Key == "x" || e.Key == "X")
        {
            e.PreventDefault();
            ToggleSelectProduct(_visibleProducts[curIdx].Id);
            return;
        }
        if (e.Key == "Enter")
        {
            e.PreventDefault();
            OpenProduct(_visibleProducts[curIdx].Id);
            return;
        }

        int stride = string.Equals(_viewMode, "list", StringComparison.Ordinal) ? 1 : Math.Max(1, _lastGridCols);
        int? nextIdx = e.Key switch
        {
            "ArrowRight" => curIdx + 1,
            "ArrowLeft" => curIdx - 1,
            "ArrowDown" => curIdx + stride,
            "ArrowUp" => curIdx - stride,
            "Home" => 0,
            "End" => _visibleProducts.Count - 1,
            _ => null,
        };
        if (nextIdx.HasValue)
        {
            e.PreventDefault();
            int clamped = Math.Clamp(nextIdx.Value, 0, _visibleProducts.Count - 1);
            _focusedItemId = _visibleProducts[clamped].Id;
            InvalidateSurfacePaint();
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
        _inspectorVersion.Value = _inspectorVersion.Peek() + 1;
        InvalidateSurfacePaint();
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ----------------------------------------------------------------- Cached TextLayout & Domain Helpers

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private static void DrawText(DrawingContext dc, TextLayout layout, Point pos, Paint paint)
        => layout.Paint(dc, pos, paint);

    private TextLayout GetCachedText(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        int maxLines,
        bool tabular)
    {
        int widthBucket = Math.Max(20, (int)MathF.Floor(maxWidth / 4f) * 4);
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight.GetHashCode(), widthBucket, maxLines, tabular);
        if (_textCache.TryGetValue(key, out var cached)) return cached;
        if (_textCache.Count > 1024) _textCache.Clear();

        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
                LineHeight = LineHeight.Normal,
            },
            MaxLines = maxLines,
            WhiteSpace = maxLines == 1 ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = "\u2026",
        };
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    private int GetOrderRank(string id) => _orderRank.TryGetValue(id, out int r) ? r : int.MaxValue;

    private int FindProductIndex(string? id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < _products.Count; i++)
        {
            if (string.Equals(_products[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private int FindVisibleIndex(string? id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < _visibleProducts.Count; i++)
        {
            if (string.Equals(_visibleProducts[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private bool AllVisibleSelected()
    {
        for (int i = 0; i < _visibleProducts.Count; i++)
        {
            if (!_selectedIds.Contains(_visibleProducts[i].Id)) return false;
        }
        return true;
    }

    private bool AnyVisibleSelected()
    {
        for (int i = 0; i < _visibleProducts.Count; i++)
        {
            if (_selectedIds.Contains(_visibleProducts[i].Id)) return true;
        }
        return false;
    }

    public static int TotalStock(CatalogProduct p)
    {
        int sum = 0;
        for (int i = 0; i < p.Sizes.Count; i++)
        {
            if (p.Stock.TryGetValue(p.Sizes[i], out int qty)) sum += qty;
        }
        return sum;
    }

    public static string StockState(CatalogProduct p)
    {
        int total = TotalStock(p);
        return total == 0 ? "out" : total <= 10 ? "low" : "ok";
    }

    private static string StatusLabel(string status) => status switch
    {
        "draft" => "Draft",
        "archived" => "Archived",
        _ => "Active",
    };

    private static string ChannelLabel(string ch) => ch switch
    {
        "online" => "Online store",
        "instagram" => "Instagram",
        "tiktok" => "TikTok Shop",
        "amazon" => "Amazon",
        _ => ch,
    };

    private static string OtherSectionLabel(string id)
    {
        for (int i = 0; i < s_otherSections.Length; i++)
        {
            if (string.Equals(s_otherSections[i].Id, id, StringComparison.Ordinal)) return s_otherSections[i].Label;
        }
        return id;
    }

    private static string FormatMoney(int amount) =>
        "$" + amount.ToString("#,0", CultureInfo.InvariantCulture);

    private static bool ContainsOrdinal(IReadOnlyList<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], value, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private static bool AnyInSet(IReadOnlyList<string> list, HashSet<string> set)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (set.Contains(list[i])) return true;
        }
        return false;
    }

    private static string FirstItem(HashSet<string> set)
    {
        foreach (string s in set) return s;
        return "";
    }

    private List<string> GetSortedCategories()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _products.Count; i++) seen.Add(_products[i].Category);
        var list = new List<string>(seen);
        list.Sort((a, b) =>
        {
            int ia = Array.IndexOf(s_categoryOrder, a);
            int ib = Array.IndexOf(s_categoryOrder, b);
            int ra = ia >= 0 ? ia : 99;
            int rb = ib >= 0 ? ib : 99;
            return ra != rb ? ra.CompareTo(rb) : string.CompareOrdinal(a, b);
        });
        return list;
    }

    private static SvgDocument ChannelIconDoc(string ch) => ch switch
    {
        "online" => ArcIcons.Globe,
        "instagram" => ArcIcons.Camera,
        "tiktok" => ArcIcons.Music,
        _ => ArcIcons.Package,
    };

    private static string ChannelColorStyle(string ch) => ch switch
    {
        "instagram" => "color: #E4405F;",
        "amazon" => "color: #FF9900;",
        _ => "",
    };

    private static SvgDocument CategoryIconDoc(string category) => category switch
    {
        "Seating" => ArcIcons.Layers,
        "Lighting" => ArcIcons.Lightbulb,
        "Textiles" => ArcIcons.Tag,
        "Tableware" => ArcIcons.Box,
        _ => ArcIcons.Package,
    };

    // ----------------------------------------------------------------- Internal Geometry & Drag Records

    private readonly record struct ItemHitBox(
        string ProductId,
        Rect CardRect,
        Rect CheckRect,
        Rect HandleRect,
        bool HasHandle,
        int VisibleIndex);

    private readonly record struct HeaderSortHit(string SortId, Rect Rect);

    private readonly record struct TextCacheKey(
        string Text,
        int SizeTenths,
        int WeightHash,
        int WidthBucket,
        int MaxLines,
        bool Tabular);

    private sealed class PendingRowDrag
    {
        public string ProductId = "";
        public int OriginIndex;
        public float RowY;
        public float StartY;
        public float GrabOffsetY;
        public long PointerId;
    }

    private sealed class ActiveRowDrag
    {
        public string ProductId = "";
        public int OriginIndex;
        public int TargetIndex;
        public float CurrentY;
        public float DropTargetY;
        public float GrabOffsetY;
        public double VelY;
        public double Scale = 1.0;
        public double ScaleVel;
        public double ScaleTarget = 1.0;
        public bool IsDropping;
        public bool CancelOnCommit;
    }

    // ----------------------------------------------------------------- Isolated Leaf Components (Zero Root Rebuilds!)

    /// <summary>Oakmere sidebar: workspace header, main store nav, Sales channels with live sync/counts, and Sofia Ramirez account footer.</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public ProductListing Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;
        public bool OverlayOnly { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;

            if (OverlayOnly && !o._sidebarOpenNarrow)
            {
                return new Fragment();
            }
            if (!OverlayOnly && o._sidebarCollapsedDesktop)
            {
                return new Div { Class = "hidden" };
            }

            // Workspace header (Oakmere / Online store)
            var wsBtn = new UIButton
            {
                Class = "flex w-full items-center gap-2.5 rounded-[8px] px-2 py-1.5 text-left hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    o._workspaceMenuOpen = !o._workspaceMenuOpen;
                    o._sidebarVersion.Value = o._sidebarVersion.Peek() + 1;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] text-[12px] font-semibold text-white",
                        Style = "background-color: #D97706;",
                        Children = [new UIText(o.StoreName.Length > 0 ? o.StoreName.Substring(0, 1).ToUpperInvariant() : "O")],
                    },
                    new Div
                    {
                        Class = "flex flex-1 flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(o.StoreName)] },
                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("Online store")] },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 text-muted shrink-0"),
                ],
            };
            wsBtn.Attributes["type"] = "button";
            wsBtn.Attributes["data-slot"] = "arc-plp-workspace-btn";

            var wsHeaderChildren = new NodeList { wsBtn };
            if (o._workspaceMenuOpen)
            {
                var copyBtn = new UIButton
                {
                    Class = "flex h-7 w-full items-center gap-2 rounded-[6px] px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        o._workspaceMenuOpen = false;
                        o.ShowNotice("Store link copied", null);
                        o._sidebarVersion.Value = o._sidebarVersion.Peek() + 1;
                    },
                    Children = [BlockParts.Glyph(ArcIcons.Link, "size-3.5"), new UIText("Copy store link")],
                };
                copyBtn.Attributes["type"] = "button";

                var resetBtn = new UIButton
                {
                    Class = "flex h-7 w-full items-center gap-2 rounded-[6px] px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ResetDemoData(),
                    Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Reset demo data")],
                };
                resetBtn.Attributes["type"] = "button";
                resetBtn.Attributes["data-slot"] = "arc-plp-reset-demo";

                wsHeaderChildren.Add(new Div
                {
                    Class = "mt-1 flex flex-col gap-0.5 rounded-[8px] border border-border bg-surface p-1 shadow-resting",
                    Children = [copyBtn, resetBtn],
                });
            }

            var wsHeader = new Div
            {
                Class = "flex flex-col border-b border-border-subtle px-2.5 py-2.5 shrink-0",
                Children = wsHeaderChildren,
            };

            // Primary Navigation
            int lowCount = o.CountLowStockAll();
            var navNodes = new NodeList
            {
                BuildNavRow("home", "Home", ArcIcons.House, 0, o._activeNav == "home", () => o.Navigate("home")),
                BuildNavRow("orders", "Orders", ArcIcons.FileText, 14, o._activeNav == "orders", () => o.Navigate("orders")),
                BuildNavRow("products", "Products", ArcIcons.Package, 0, o._activeNav == "products", () => o.Navigate("products")),
                BuildNavRow("inventory", "Inventory", ArcIcons.Box, lowCount, o._activeNav == "inventory", () => o.Navigate("inventory")),
                BuildNavRow("customers", "Customers", ArcIcons.Users, 0, o._activeNav == "customers", () => o.Navigate("customers")),
                BuildNavRow("discounts", "Discounts", ArcIcons.Percent, 0, o._activeNav == "discounts", () => o.Navigate("discounts")),
                BuildNavRow("analytics", "Analytics", ArcIcons.ChartBar, 0, o._activeNav == "analytics", () => o.Navigate("analytics")),
            };

            // Sales Channels section
            string? activeCh = o.ActiveChannelFilter;
            var channelNodes = new NodeList(s_channels.Length);
            for (int i = 0; i < s_channels.Length; i++)
            {
                var ch = s_channels[i];
                bool isCurrent = string.Equals(activeCh, ch.Id, StringComparison.Ordinal);
                int count = o.CountActiveInChannel(ch.Id);

                var syncChildren = new NodeList();
                if (ch.HasIssue)
                {
                    syncChildren.Add(BlockParts.Glyph(ArcIcons.TriangleAlert, "size-3 shrink-0 text-warning"));
                }
                syncChildren.Add(new Span { Class = "truncate", Children = [new UIText(ch.SyncText)] });

                var iconWrap = new Span
                {
                    Class = "mt-0.5 inline-flex size-4 shrink-0 items-center justify-center text-secondary",
                    Style = ChannelColorStyle(ch.Id),
                    Children = [BlockParts.Glyph(ChannelIconDoc(ch.Id), "size-3.5")],
                };

                var chBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex w-full min-h-[42px] items-start gap-2.5 rounded-[8px] px-2.5 py-1.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isCurrent
                            ? "bg-surface text-foreground shadow-resting border border-border-subtle"
                            : "text-secondary hover:bg-surface-muted hover:text-foreground border border-transparent"),
                    OnClick = _ => o.Navigate(isCurrent ? "products" : "ch:" + ch.Id),
                    Children =
                    [
                        iconWrap,
                        new Div
                        {
                            Class = "flex flex-1 flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium truncate text-foreground", Children = [new UIText(ch.Label)] },
                                new Span
                                {
                                    Class = ch.HasIssue
                                        ? "inline-flex items-center gap-1 text-[11px] text-warning truncate"
                                        : "inline-flex items-center gap-1 text-[11px] text-muted truncate",
                                    Children = syncChildren,
                                },
                            ],
                        },
                        new Span
                        {
                            Class = isCurrent ? "text-[11px] font-medium text-foreground tabular-nums" : "text-[11px] text-muted tabular-nums",
                            Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                        },
                    ],
                };
                chBtn.Attributes["type"] = "button";
                chBtn.Attributes["data-channel-id"] = ch.Id;
                chBtn.Attributes["aria-current"] = isCurrent ? "page" : null;
                channelNodes.Add(chBtn);
            }

            var navBody = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-2.5 py-3 min-h-0",
                Children =
                [
                    new Div { Class = "flex flex-col gap-0.5", Children = navNodes },
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "px-2 pb-0.5 text-[11px] font-medium text-muted", Children = [new UIText("Sales channels")] },
                            new Div { Class = "flex flex-col gap-0.5", Children = channelNodes },
                        ],
                    },
                ],
            };

            // Account footer (Sofia Ramirez / sofia@oakmere.co)
            var accountBtn = new UIButton
            {
                Class = "flex w-full items-center gap-2.5 rounded-[8px] px-2 py-1.5 text-left hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    o._accountMenuOpen = !o._accountMenuOpen;
                    o._sidebarVersion.Value = o._sidebarVersion.Peek() + 1;
                },
                Children =
                [
                    new Avatar { Name = "Sofia Ramirez", Size = ControlSize.Small, Class = "size-7 text-[11px]" },
                    new Div
                    {
                        Class = "flex flex-1 flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText("Sofia Ramirez")] },
                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("sofia@oakmere.co")] },
                        ],
                    },
                ],
            };
            accountBtn.Attributes["type"] = "button";
            accountBtn.Attributes["data-slot"] = "arc-plp-account-btn";

            var footerChildren = new NodeList();
            if (o._accountMenuOpen)
            {
                var salesToggleBtn = new UIButton
                {
                    Class = "flex h-7 w-full items-center justify-between gap-2 rounded-[6px] px-2 text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ToggleShowSales(),
                    Children =
                    [
                        new Span { Class = "inline-flex items-center gap-2", Children = [BlockParts.Glyph(ArcIcons.ChartBar, "size-3.5"), new UIText("Show sales numbers")] },
                        o._showSales ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground") : new Span(),
                    ],
                };
                salesToggleBtn.Attributes["type"] = "button";
                salesToggleBtn.Attributes["data-slot"] = "arc-plp-toggle-sales";

                footerChildren.Add(new Div
                {
                    Class = "mb-1.5 flex flex-col gap-0.5 rounded-[8px] border border-border bg-surface p-1 shadow-resting",
                    Children = [salesToggleBtn],
                });
            }
            footerChildren.Add(accountBtn);

            var footer = new Div
            {
                Class = "border-t border-border-subtle p-2.5 shrink-0",
                Children = footerChildren,
            };

            if (!OverlayOnly)
            {
                var aside = new Div
                {
                    Class = "hidden @[840px]:flex! w-[224px] shrink-0 flex-col border-r border-border-subtle bg-surface-muted/35 min-h-0 overflow-hidden",
                    Children = [wsHeader, navBody, footer],
                };
                aside.Attributes["data-slot"] = "arc-plp-sidebar";
                return aside;
            }

            var drawer = new Div
            {
                Class = "absolute top-0 left-0 bottom-0 flex w-[240px] max-w-[calc(100%-48px)] shrink-0 flex-col border-r border-border bg-surface-raised shadow-floating overflow-hidden",
                OnPointerDown = e => e.StopPropagation(),
                Children = [wsHeader, navBody, footer],
            };
            drawer.Attributes["data-slot"] = "arc-plp-sidebar-overlay";

            return new Div
            {
                Class = "@[840px]:hidden! absolute inset-0 z-30 bg-scrim",
                OnPointerDown = _ =>
                {
                    o._sidebarOpenNarrow = false;
                    o._sidebarVersion.Value = o._sidebarVersion.Peek() + 1;
                },
                Children = [drawer],
            };
        }

        private static UIButton BuildNavRow(string id, string label, SvgDocument icon, int count, bool active, Action onClick)
        {
            var children = new NodeList
            {
                BlockParts.Glyph(icon, "size-3.5 shrink-0"),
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
                    "flex h-8 w-full items-center gap-2 rounded-[8px] px-2.5 text-xs cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active
                        ? "bg-surface text-foreground font-medium shadow-resting border border-border-subtle"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground border border-transparent"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-nav-id"] = id;
            btn.Attributes["aria-current"] = active ? "page" : null;
            return btn;
        }
    }

    /// <summary>Status tab strip: All, Active, Drafts, Low stock, Archived with live tabular counts.</summary>
    private sealed partial class StatusTabsLeaf : Component
    {
        public ProductListing Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (IsOtherSection(o._activeNav)) return new Div { Class = "hidden" };

            var tabButtons = new NodeList(s_statusTabs.Length);
            for (int i = 0; i < s_statusTabs.Length; i++)
            {
                var tab = s_statusTabs[i];
                bool active = string.Equals(o._statusTab, tab.Id, StringComparison.Ordinal);
                int count = o.CountForStatusTab(tab.Id);

                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex h-7 items-center gap-1.5 rounded-[7px] px-2.5 text-xs cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        active
                            ? "bg-surface text-foreground font-medium shadow-resting border border-border-subtle"
                            : "text-secondary hover:text-foreground border border-transparent"),
                    OnClick = _ => o.SetStatusTab(tab.Id),
                    Children =
                    [
                        new UIText(tab.Label),
                        new Span
                        {
                            Class = active ? "text-[11px] text-secondary tabular-nums" : "text-[11px] text-muted tabular-nums",
                            Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                        },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-pressed"] = active ? "true" : "false";
                btn.Attributes["data-status-tab"] = tab.Id;
                tabButtons.Add(btn);
            }

            var bar = new Div
            {
                Class = "flex items-center border-b border-border-subtle px-4 py-2 bg-surface shrink-0 overflow-x-auto",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-0.5 rounded-[9px] bg-surface-muted p-0.5",
                        Role = Role.Group,
                        AriaLabel = "Product status",
                        Children = tabButtons,
                    },
                ],
            };
            bar.Attributes["data-slot"] = "arc-plp-status-tabs";
            return bar;
        }
    }

    /// <summary>Toolbar: Search, Collection / Price / Color / Size filter chips + expandable filter panel, Clear, Sort, Grid/List view toggle.</summary>
    private sealed partial class ToolbarLeaf : Component
    {
        public ProductListing Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (IsOtherSection(o._activeNav)) return new Div { Class = "hidden" };

            var search = new SearchField
            {
                Value = o._searchQuery,
                ValueChanged = o.SetSearchQuery,
                Placeholder = "Search name or SKU",
                ShortcutHint = "/",
                Size = ControlSize.Small,
                Class = "w-[216px] max-w-full shrink-0",
            };

            string? catSummary = o._categoryFilters.Count switch
            {
                0 => null,
                1 => FirstItem(o._categoryFilters),
                _ => o._categoryFilters.Count.ToString(CultureInfo.InvariantCulture) + " collections",
            };
            string? priceSummary = (o._priceMin.HasValue || o._priceMax.HasValue)
                ? FormatMoney(o._priceMin ?? 40) + " to " + FormatMoney(o._priceMax ?? 1900)
                : null;
            string? colorSummary = o._colorFilters.Count == 0
                ? null
                : o._colorFilters.Count > 2
                    ? o._colorFilters.Count.ToString(CultureInfo.InvariantCulture) + " colors"
                    : FormatSelectedColors(o._colorFilters);
            string? sizeSummary = o._sizeFilters.Count == 0 ? null : string.Join(", ", o._sizeFilters);

            var filterChips = new NodeList
            {
                BuildChip("Collection", catSummary, o._openFilterPanel == "collection", () => ToggleFilterPanel(o, "collection"), "arc-plp-filter-collection"),
                BuildChip("Price", priceSummary, o._openFilterPanel == "price", () => ToggleFilterPanel(o, "price"), "arc-plp-filter-price"),
                BuildChip("Color", colorSummary, o._openFilterPanel == "color", () => ToggleFilterPanel(o, "color"), "arc-plp-filter-color"),
                BuildChip("Size", sizeSummary, o._openFilterPanel == "size", () => ToggleFilterPanel(o, "size"), "arc-plp-filter-size"),
            };

            if (o.HasActiveFilters)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex h-8 items-center justify-center rounded-[8px] px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ClearFilters(),
                    Children = [new UIText("Clear")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["data-slot"] = "arc-plp-filter-clear";
                filterChips.Add(clearBtn);
            }

            var sortSelect = new Select
            {
                Options = s_sortOptions,
                Value = o._sortBy,
                ValueChanged = o.SetSort,
                Size = ControlSize.Small,
                Class = "w-[152px] shrink-0",
            };

            var viewSeg = new SegmentedControl
            {
                Options = s_viewOptions,
                Value = o._viewMode,
                Size = ControlSize.Small,
                OnValueChange = o.SetViewMode,
                Rest = new AttributeDictionary { ["aria-label"] = "Layout", ["data-slot"] = "arc-plp-view-toggle" },
            };

            var mainRow = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 px-4 py-2.5 bg-surface min-w-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5 min-w-0",
                        Children = [search, new Div { Class = "flex flex-wrap items-center gap-1.5", Children = filterChips }],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children = [sortSelect, viewSeg],
                    },
                ],
            };

            var wrapperChildren = new NodeList { mainRow };

            // Inline expandable filter facet bar (never clipped by overflow-hidden!)
            if (o._openFilterPanel is not null)
            {
                var facetNodes = new NodeList();
                var scoped = o.GetChannelScopedProducts();

                if (o._openFilterPanel == "collection")
                {
                    var cats = o.GetSortedCategories();
                    for (int i = 0; i < cats.Count; i++)
                    {
                        string cat = cats[i];
                        bool active = o._categoryFilters.Contains(cat);
                        int cnt = 0;
                        for (int k = 0; k < scoped.Count; k++) if (string.Equals(scoped[k].Category, cat, StringComparison.Ordinal)) cnt++;
                        facetNodes.Add(BuildFacetPill(cat, cnt, active, BlockParts.Glyph(CategoryIconDoc(cat), "size-3.5"), () => o.ToggleCategoryFilter(cat), "cat-" + cat));
                    }
                }
                else if (o._openFilterPanel == "color")
                {
                    for (int i = 0; i < DefaultColors.Count; i++)
                    {
                        var col = DefaultColors[i];
                        bool active = o._colorFilters.Contains(col.Id);
                        int cnt = 0;
                        for (int k = 0; k < scoped.Count; k++) if (ContainsOrdinal(scoped[k].Colors, col.Id)) cnt++;
                        var dot = new Span
                        {
                            Class = "inline-block size-3 rounded-[3px] border border-border-strong shrink-0",
                            Style = "background-color: " + col.Hex + ";",
                        };
                        facetNodes.Add(BuildFacetPill(col.Name, cnt, active, dot, () => o.ToggleColorFilter(col.Id), "color-" + col.Id));
                    }
                }
                else if (o._openFilterPanel == "size")
                {
                    for (int i = 0; i < s_sizes.Length; i++)
                    {
                        string sz = s_sizes[i];
                        bool active = o._sizeFilters.Contains(sz);
                        int cnt = 0;
                        for (int k = 0; k < scoped.Count; k++) if (ContainsOrdinal(scoped[k].Sizes, sz)) cnt++;
                        facetNodes.Add(BuildFacetPill("Size " + sz, cnt, active, null, () => o.ToggleSizeFilter(sz), "size-" + sz));
                    }
                }
                else if (o._openFilterPanel == "price")
                {
                    for (int i = 0; i < s_pricePresets.Length; i++)
                    {
                        var pr = s_pricePresets[i];
                        bool active = o._priceMin == pr.Min && o._priceMax == pr.Max;
                        facetNodes.Add(BuildFacetPill(pr.Label, -1, active, null, () => o.SetPriceRange(pr.Min, pr.Max), "price-" + i.ToString(CultureInfo.InvariantCulture)));
                    }
                }

                var panel = new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle bg-surface-muted/35 px-4 py-2",
                    Children = facetNodes,
                };
                panel.Attributes["data-slot"] = "arc-plp-filter-panel";
                wrapperChildren.Add(panel);
            }

            var bar = new Div
            {
                Class = "flex flex-col border-b border-border-subtle shrink-0",
                Children = wrapperChildren,
            };
            bar.Attributes["data-slot"] = "arc-plp-toolbar";
            return bar;
        }

        private static void ToggleFilterPanel(ProductListing o, string panel)
        {
            o._openFilterPanel = string.Equals(o._openFilterPanel, panel, StringComparison.Ordinal) ? null : panel;
            o._toolbarVersion.Value = o._toolbarVersion.Peek() + 1;
        }

        private static string FormatSelectedColors(HashSet<string> ids)
        {
            var names = new List<string>(ids.Count);
            for (int i = 0; i < DefaultColors.Count; i++)
            {
                if (ids.Contains(DefaultColors[i].Id)) names.Add(DefaultColors[i].Name);
            }
            return string.Join(", ", names);
        }

        private static UIButton BuildChip(string label, string? summary, bool open, Action onClick, string slot)
        {
            var children = new NodeList
            {
                new Span { Class = summary is not null ? "text-muted" : "", Children = [new UIText(label)] },
            };
            if (summary is not null)
            {
                children.Add(new Span { Class = "max-w-[140px] truncate font-medium text-foreground", Children = [new UIText(summary)] });
            }
            children.Add(BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted"));

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-8 items-center gap-1.5 rounded-[8px] border px-2.5 text-xs cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    summary is not null
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : open
                            ? "border-border-strong bg-surface-muted/60 text-foreground"
                            : "border-border bg-surface text-secondary hover:border-border-strong hover:text-foreground"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = slot;
            btn.Attributes["aria-expanded"] = open ? "true" : "false";
            return btn;
        }

        private static UIButton BuildFacetPill(string label, int count, bool active, Node? leading, Action onClick, string key)
        {
            var children = new NodeList();
            if (leading is not null) children.Add(leading);
            children.Add(new UIText(label));
            if (count >= 0)
            {
                children.Add(new Span
                {
                    Class = active ? "text-[11px] opacity-80 tabular-nums" : "text-[11px] text-muted tabular-nums",
                    Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                });
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-[7px] border px-2.5 text-xs cursor-pointer",
                    active
                        ? "border-foreground bg-foreground text-background font-medium"
                        : "border-border bg-surface text-secondary hover:border-border-strong hover:text-foreground"),
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-facet"] = key;
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            return btn;
        }
    }

    /// <summary>Secondary store sections placeholder (Home, Orders, Customers, Discounts, Analytics) with "Go to products" CTA.</summary>
    private sealed partial class OtherSectionLeaf : Component
    {
        public ProductListing Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (!IsOtherSection(o._activeNav)) return new Div { Class = "hidden" };

            string title = o._activeNav;
            string copy = "";
            for (int i = 0; i < s_otherSections.Length; i++)
            {
                if (string.Equals(s_otherSections[i].Id, o._activeNav, StringComparison.Ordinal))
                {
                    title = s_otherSections[i].Label;
                    copy = s_otherSections[i].Copy + " This sample fills in products, inventory and sales channels.";
                    break;
                }
            }

            var backBtn = new UIButton
            {
                Class = "mt-2 inline-flex h-8 items-center justify-center rounded-[8px] border border-border bg-surface-muted px-3 text-xs font-medium text-foreground hover:bg-surface cursor-pointer",
                OnClick = _ => o.Navigate("products"),
                Children = [new UIText("Go to products")],
            };
            backBtn.Attributes["type"] = "button";
            backBtn.Attributes["data-slot"] = "arc-plp-go-products";

            var panel = new Div
            {
                Class = "absolute inset-0 z-10 flex flex-col items-center justify-center gap-1.5 bg-surface p-6 text-center",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Package, "size-5 text-muted"),
                    new Div { Class = "mt-1 text-[15px] font-medium text-foreground", Children = [new UIText(title)] },
                    new Div { Class = "max-w-[360px] text-[13px] text-muted leading-relaxed", Children = [new UIText(copy)] },
                    backBtn,
                ],
            };
            panel.Attributes["data-slot"] = "arc-plp-other-section";
            return panel;
        }
    }

    /// <summary>Floating bottom Bulk Actions bar OR Undo/Notice Toast (centered with flexbox, NO -translate-x-1/2!).</summary>
    private sealed partial class FloatBarLeaf : Component
    {
        public ProductListing Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            int selCount = o._selectedIds.Count;
            string? notice = o._noticeText;
            if (selCount == 0 && string.IsNullOrEmpty(notice))
            {
                return new Div { Class = "hidden" };
            }

            Node pill;
            if (selCount > 0)
            {
                var setActive = BuildFloatBtn("Set active", ArcIcons.CircleCheck, () => o.ApplyBulkStatus("active"), "arc-plp-bulk-active");
                var moveDraft = BuildFloatBtn("Move to drafts", ArcIcons.SquarePen, () => o.ApplyBulkStatus("draft"), "arc-plp-bulk-draft");
                var archive = BuildFloatBtn("Archive", ArcIcons.Archive, () => o.ApplyBulkStatus("archived"), "arc-plp-bulk-archive");
                var clearBtn = new UIButton
                {
                    Class = "inline-flex size-8 items-center justify-center rounded-[8px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.ClearSelection(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["aria-label"] = "Clear selection";
                clearBtn.Attributes["data-slot"] = "arc-plp-bulk-clear";

                var bar = new Div
                {
                    Class = "pointer-events-auto flex h-11 max-w-full items-center gap-1 rounded-[12px] border border-border bg-surface-raised pl-3.5 pr-1.5 shadow-floating",
                    Role = Role.Toolbar,
                    AriaLabel = "Bulk actions",
                    Children =
                    [
                        new Span
                        {
                            Class = "mr-1.5 text-xs font-medium text-foreground tabular-nums whitespace-nowrap",
                            Children = [new UIText(selCount.ToString(CultureInfo.InvariantCulture) + " selected")],
                        },
                        new Span { Class = "mx-1 h-4 w-px bg-border" },
                        setActive,
                        moveDraft,
                        archive,
                        clearBtn,
                    ],
                };
                bar.Attributes["data-slot"] = "arc-plp-bulk-bar";
                pill = bar;
            }
            else
            {
                var items = new NodeList
                {
                    new Span { Class = "mr-1.5 text-xs font-medium text-foreground truncate", Children = [new UIText(notice!)] },
                };
                if (o._noticeUndo is not null)
                {
                    var undoBtn = new UIButton
                    {
                        Class = "inline-flex h-8 items-center justify-center rounded-[8px] px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => o.UndoLastAction(),
                        Children = [new UIText("Undo")],
                    };
                    undoBtn.Attributes["type"] = "button";
                    undoBtn.Attributes["data-slot"] = "arc-plp-toast-undo";
                    items.Add(undoBtn);
                }
                var dismissBtn = new UIButton
                {
                    Class = "inline-flex size-8 items-center justify-center rounded-[8px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.DismissNotice(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                dismissBtn.Attributes["type"] = "button";
                dismissBtn.Attributes["aria-label"] = "Dismiss";
                dismissBtn.Attributes["data-slot"] = "arc-plp-toast-dismiss";
                items.Add(dismissBtn);

                var toast = new Div
                {
                    Class = "pointer-events-auto flex h-11 max-w-full items-center gap-1 rounded-[12px] border border-border bg-surface-raised pl-3.5 pr-1.5 shadow-floating",
                    Role = Role.Status,
                    Children = items,
                };
                toast.Attributes["data-slot"] = "arc-plp-toast";
                pill = toast;
            }

            return new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-4 z-30 flex justify-center px-4",
                Children = [pill],
            };
        }

        private static UIButton BuildFloatBtn(string label, SvgDocument icon, Action onClick, string slot)
        {
            var btn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => onClick(),
                Children =
                [
                    BlockParts.Glyph(icon, "size-3.5 text-secondary"),
                    new Span { Class = "hidden @[520px]:inline! whitespace-nowrap", Children = [new UIText(label)] },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = label;
            btn.Attributes["data-slot"] = slot;
            return btn;
        }
    }

    /// <summary>
    /// Slide-over right Product Inspector panel (placed AFTER mainColumn in DOM order):
    /// prev/next nav, studio/room gallery toggle, inline name &amp; price editors, status segmented control,
    /// 3-column facts strip, interactive 14-day Daily Sales bar chart, per-size inventory steppers,
    /// clickable colorway swatches, 4 sales channel switches, and activity log.
    /// </summary>
    private sealed partial class InspectorDrawerLeaf : Component
    {
        public ProductListing Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (!o._inspectorOpen || string.IsNullOrEmpty(o._inspectedId))
            {
                return new Div { Class = "hidden" };
            }

            int idx = o.FindProductIndex(o._inspectedId);
            if (idx < 0) return new Div { Class = "hidden" };

            var p = o._products[idx];
            string pid = p.Id;
            int visPos = o.FindVisibleIndex(pid);
            int visTotal = o._visibleProducts.Count;

            // ---- Top Bar ----
            var prevBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                Disabled = visPos <= 0,
                OnClick = _ => o.StepInspectedProduct(-1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronUp, "size-4")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["aria-label"] = "Previous product";
            prevBtn.Attributes["data-slot"] = "arc-plp-inspector-prev";

            var nextBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                Disabled = visPos < 0 || visPos >= visTotal - 1,
                OnClick = _ => o.StepInspectedProduct(1),
                Children = [BlockParts.Glyph(ArcIcons.ChevronDown, "size-4")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["aria-label"] = "Next product";
            nextBtn.Attributes["data-slot"] = "arc-plp-inspector-next";

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.OpenProduct(null),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close product inspector";
            closeBtn.Attributes["data-slot"] = "arc-plp-inspector-close";

            string posText = visPos >= 0
                ? string.Format(CultureInfo.InvariantCulture, "{0} of {1}", visPos + 1, visTotal)
                : "Not in this view";

            var topBar = new Div
            {
                Class = "flex h-12 shrink-0 items-center justify-between gap-2 border-b border-border-subtle px-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new Div { Class = "flex items-center gap-0.5", Children = [prevBtn, nextBtn] },
                            new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(posText)] },
                        ],
                    },
                    closeBtn,
                ],
            };

            // ---- Gallery Hero + Studio/Room photo thumbs ----
            string activeColorId = o._activeColorOverride.TryGetValue(pid, out string? ov)
                ? ov
                : (p.Colors.Count > 0 ? p.Colors[0] : "oat");
            string swatchHex = ResolveSwatchHex(activeColorId);
            bool isRoom = o._inspectorPhotoIndex == 1;

            var thumb0 = BuildGalleryThumb("Product photo", 0, o._inspectorPhotoIndex == 0, swatchHex, () =>
            {
                o._inspectorPhotoIndex = 0;
                o._inspectorVersion.Value = o._inspectorVersion.Peek() + 1;
            });
            var thumb1 = BuildGalleryThumb("Room photo", 1, o._inspectorPhotoIndex == 1, "#8D8475", () =>
            {
                o._inspectorPhotoIndex = 1;
                o._inspectorVersion.Value = o._inspectorVersion.Peek() + 1;
            });

            var gallery = new Div
            {
                Class = "relative flex h-[176px] w-full flex-col items-center justify-center overflow-hidden rounded-[12px] border border-border-subtle",
                Style = isRoom
                    ? "background: linear-gradient(155deg, #2D322E 0%, " + swatchHex + "55 100%);"
                    : "background: linear-gradient(160deg, " + swatchHex + "33 0%, " + swatchHex + "14 100%);",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-1.5 text-center px-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-12 items-center justify-center rounded-[12px] border border-border bg-surface/85 shadow-resting",
                                Children = [BlockParts.Glyph(CategoryIconDoc(p.Category), "size-6 text-foreground")],
                            },
                            new Span
                            {
                                Class = isRoom ? "text-[11px] font-medium text-white/90" : "text-[11px] font-medium text-secondary",
                                Children = [new UIText(isRoom ? p.Name + " \u00b7 Room view" : p.Detail)],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "absolute bottom-2.5 left-2.5 flex items-center gap-1.5",
                        Children = [thumb0, thumb1],
                    },
                ],
            };

            // ---- Inline Product Name + SKU/Category/Updated ----
            var nameInput = new Input
            {
                Value = p.Name,
                ValueChanged = val => o.PatchProduct(pid, name: val),
                Variant = FieldVariant.Ghost,
                Size = ControlSize.Medium,
                Class = "px-1.5 -mx-1.5 text-[16px] font-semibold tracking-tight",
                Rest = new AttributeDictionary { ["aria-label"] = "Product name", ["data-slot"] = "arc-plp-inspector-name" },
            };

            var headSection = new Div
            {
                Class = "flex flex-col gap-0.5",
                Children =
                [
                    nameInput,
                    new Span
                    {
                        Class = "text-xs text-muted tabular-nums",
                        Children = [new UIText(p.Sku + " \u00b7 " + p.Category + " \u00b7 Updated " + p.Updated)],
                    },
                ],
            };

            // ---- Status SegmentedControl ----
            var statusChildren = new NodeList
            {
                new SegmentedControl
                {
                    Options = s_inspectorStatusOptions,
                    Value = p.Status,
                    Size = ControlSize.Small,
                    OnValueChange = st => o.PatchProduct(pid, status: st),
                    Class = "w-full",
                    Rest = new AttributeDictionary { ["aria-label"] = "Status", ["data-slot"] = "arc-plp-inspector-status" },
                },
            };
            if (!string.Equals(p.Status, "active", StringComparison.Ordinal))
            {
                statusChildren.Add(new Span
                {
                    Class = "text-xs text-muted leading-relaxed",
                    Children = [new UIText(string.Equals(p.Status, "draft", StringComparison.Ordinal)
                        ? "Drafts stay off every channel until you set them active."
                        : "Archived products are hidden and keep their sales history.")],
                });
            }
            var statusSection = new Div { Class = "flex flex-col gap-1.5", Children = statusChildren };

            // ---- Facts Strip (Price | Sold, 30 days | Revenue) ----
            var priceInput = new Input
            {
                Value = p.Price.ToString(CultureInfo.InvariantCulture),
                ValueChanged = val =>
                {
                    string digits = ExtractDigits(val);
                    if (int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) && parsed > 0)
                    {
                        o.PatchProduct(pid, price: parsed);
                    }
                },
                Variant = FieldVariant.Ghost,
                Size = ControlSize.Small,
                Class = "w-[64px] h-6 px-1 text-[14px] font-semibold tabular-nums",
                Rest = new AttributeDictionary { ["aria-label"] = "Price", ["data-slot"] = "arc-plp-inspector-price" },
            };

            var priceValRow = new NodeList
            {
                new Span { Class = "text-[14px] font-semibold text-foreground", Children = [new UIText("$")] },
                priceInput,
            };
            if (p.CompareAt.HasValue)
            {
                priceValRow.Add(new Span
                {
                    Class = "text-xs text-muted line-through tabular-nums",
                    Children = [new UIText(FormatMoney(p.CompareAt.Value))],
                });
            }

            var factCells = new NodeList
            {
                new Div
                {
                    Class = "flex flex-1 flex-col gap-0.5 px-2.5 py-2 min-w-0",
                    Children =
                    [
                        new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("Price")] },
                        new Div { Class = "flex items-center gap-0.5 min-w-0", Children = priceValRow },
                    ],
                },
            };

            if (o._showSales)
            {
                int revenue = p.Sold30 * p.Price;
                factCells.Add(new Div
                {
                    Class = "flex flex-1 flex-col gap-0.5 border-l border-border px-2.5 py-2 min-w-0",
                    Children =
                    [
                        new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("Sold, 30 days")] },
                        new Span { Class = "text-[14px] font-semibold text-foreground tabular-nums", Children = [new UIText(p.Sold30.ToString(CultureInfo.InvariantCulture))] },
                    ],
                });
                factCells.Add(new Div
                {
                    Class = "flex flex-1 flex-col gap-0.5 border-l border-border px-2.5 py-2 min-w-0",
                    Children =
                    [
                        new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("Revenue")] },
                        new Span { Class = "text-[14px] font-semibold text-foreground tabular-nums", Children = [new UIText(FormatMoney(revenue))] },
                    ],
                });
            }

            var factsStrip = new Div
            {
                Class = "flex items-stretch overflow-hidden rounded-[10px] border border-border bg-surface",
                Children = factCells,
            };

            var bodyChildren = new NodeList { gallery, headSection, statusSection, factsStrip };

            // ---- Daily sales (14-day interactive bar chart) ----
            if (o._showSales)
            {
                int maxDay = 1;
                bool anySales = false;
                for (int i = 0; i < p.Sales14.Count; i++)
                {
                    if (p.Sales14[i] > 0) anySales = true;
                    if (p.Sales14[i] > maxDay) maxDay = p.Sales14[i];
                }

                string metaLabel = o._inspectorHoveredBar is { } bi && bi >= 0 && bi < p.Sales14.Count
                    ? string.Format(CultureInfo.InvariantCulture, "{0}, {1} sold", s_salesDayLabels[bi], p.Sales14[bi])
                    : "Last 14 days";

                Node chartBody;
                if (!anySales)
                {
                    chartBody = new Span { Class = "text-xs text-muted", Children = [new UIText("No sales in the last 14 days")] };
                }
                else
                {
                    var bars = new NodeList(p.Sales14.Count);
                    for (int i = 0; i < p.Sales14.Count; i++)
                    {
                        int dayIdx = i;
                        int val = p.Sales14[i];
                        int heightPx = Math.Max(3, (int)MathF.Round((val / (float)maxDay) * 52f));
                        bool activeBar = o._inspectorHoveredBar == dayIdx;
                        var barBtn = new UIButton
                        {
                            Class = "flex flex-1 h-[54px] items-end bg-transparent border-0 p-0 cursor-pointer",
                            OnClick = _ =>
                            {
                                o._inspectorHoveredBar = o._inspectorHoveredBar == dayIdx ? null : dayIdx;
                                o._inspectorVersion.Value = o._inspectorVersion.Peek() + 1;
                            },
                            Children =
                            [
                                new Span
                                {
                                    Class = activeBar
                                        ? "block w-full rounded-[3px] bg-foreground"
                                        : "block w-full rounded-[3px] bg-foreground/20 hover:bg-foreground/55",
                                    Style = "height: " + heightPx.ToString(CultureInfo.InvariantCulture) + "px;",
                                },
                            ],
                        };
                        barBtn.Attributes["type"] = "button";
                        barBtn.Attributes["aria-label"] = string.Format(CultureInfo.InvariantCulture, "{0}, {1} sold", s_salesDayLabels[dayIdx], val);
                        barBtn.Attributes["data-sales-day"] = dayIdx.ToString(CultureInfo.InvariantCulture);
                        bars.Add(barBtn);
                    }
                    chartBody = new Div { Class = "flex items-end gap-1 h-[56px]", Children = bars };
                }

                var salesSection = new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Daily sales")] },
                                new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(metaLabel)] },
                            ],
                        },
                        chartBody,
                    ],
                };
                salesSection.Attributes["data-slot"] = "arc-plp-daily-sales";
                bodyChildren.Add(salesSection);
            }

            // ---- Inventory (per-size meters + steppers + clickable color swatches) ----
            int totalQty = TotalStock(p);
            string stState = StockState(p);
            string stockSummary = stState == "out"
                ? "Out of stock"
                : stState == "low"
                    ? "Low, " + totalQty.ToString(CultureInfo.InvariantCulture) + " left"
                    : totalQty.ToString(CultureInfo.InvariantCulture) + " in stock";

            var sizeRows = new NodeList(p.Sizes.Count);
            for (int i = 0; i < p.Sizes.Count; i++)
            {
                string sz = p.Sizes[i];
                int qty = p.Stock.TryGetValue(sz, out int q) ? q : 0;
                int pct = Math.Clamp((int)MathF.Round((qty / 40f) * 100f), 0, 100);
                string fillColor = qty == 0 ? "bg-danger" : qty <= 5 ? "bg-warning" : "bg-success";

                var decBtn = new UIButton
                {
                    Class = "inline-flex size-6 items-center justify-center rounded-[6px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                    Disabled = qty <= 0,
                    OnClick = _ => o.SetProductStock(pid, sz, Math.Max(0, qty - 1)),
                    Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3")],
                };
                decBtn.Attributes["type"] = "button";
                decBtn.Attributes["aria-label"] = "Remove one from size " + sz + " stock";
                decBtn.Attributes["data-slot"] = "arc-plp-stock-dec-" + sz;

                var incBtn = new UIButton
                {
                    Class = "inline-flex size-6 items-center justify-center rounded-[6px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => o.SetProductStock(pid, sz, qty + 1),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3")],
                };
                incBtn.Attributes["type"] = "button";
                incBtn.Attributes["aria-label"] = "Add one to size " + sz + " stock";
                incBtn.Attributes["data-slot"] = "arc-plp-stock-inc-" + sz;

                sizeRows.Add(new Div
                {
                    Class = "grid grid-cols-[64px_minmax(0,1fr)_auto] items-center gap-3 min-h-[30px]",
                    Children =
                    [
                        new Span { Class = "text-xs text-secondary whitespace-nowrap", Children = [new UIText(p.Sizes.Count == 1 ? "One size" : "Size " + sz)] },
                        new Div
                        {
                            Class = "h-1 w-full overflow-hidden rounded-pill bg-foreground/10",
                            Children =
                            [
                                new Div { Class = "h-full rounded-pill " + fillColor, Style = "width: " + pct.ToString(CultureInfo.InvariantCulture) + "%;" },
                            ],
                        },
                        new Div
                        {
                            Class = "inline-flex h-7 items-center rounded-[8px] border border-border bg-surface px-0.5",
                            Children =
                            [
                                decBtn,
                                new Span { Class = "min-w-[26px] text-center text-xs font-medium text-foreground tabular-nums", Children = [new UIText(qty.ToString(CultureInfo.InvariantCulture))] },
                                incBtn,
                            ],
                        },
                    ],
                });
            }

            var invChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Inventory")] },
                        new Span
                        {
                            Class = stState == "out" ? "text-xs text-danger tabular-nums" : stState == "low" ? "text-xs text-warning tabular-nums" : "text-xs text-secondary tabular-nums",
                            Children = [new UIText(stockSummary)],
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-1", Children = sizeRows },
            };

            if (p.Colors.Count > 0)
            {
                var colorButtons = new NodeList(p.Colors.Count);
                for (int i = 0; i < p.Colors.Count; i++)
                {
                    string cid = p.Colors[i];
                    var opt = FindColorOption(cid);
                    bool selectedColor = string.Equals(activeColorId, cid, StringComparison.Ordinal);
                    var swBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "inline-flex items-center gap-1.5 rounded-[7px] border px-2 py-1 text-xs cursor-pointer",
                            selectedColor ? "border-border-strong bg-surface-muted text-foreground font-medium" : "border-transparent text-secondary hover:bg-surface-muted/60"),
                        OnClick = _ => o.SelectColorSwatch(pid, cid),
                        Children =
                        [
                            new Span
                            {
                                Class = "inline-block size-3 rounded-[3px] border border-border-strong shrink-0",
                                Style = "background-color: " + (opt?.Hex ?? "#D8CBB3") + ";",
                            },
                            new UIText(opt?.Name ?? cid),
                        ],
                    };
                    swBtn.Attributes["type"] = "button";
                    swBtn.Attributes["data-swatch-id"] = cid;
                    colorButtons.Add(swBtn);
                }
                invChildren.Add(new Div { Class = "flex flex-wrap items-center gap-1.5 pt-1", Children = colorButtons });
            }

            bodyChildren.Add(new Div { Class = "flex flex-col gap-2", Children = invChildren });

            // ---- Sales Channels (4 switches) ----
            var chRows = new NodeList(s_channels.Length);
            for (int i = 0; i < s_channels.Length; i++)
            {
                var ch = s_channels[i];
                bool listed = ContainsOrdinal(p.Channels, ch.Id);
                chRows.Add(new Div
                {
                    Class = "flex min-h-[32px] items-center justify-between gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0",
                            Children =
                            [
                                new Span
                                {
                                    Class = "inline-flex size-4 shrink-0 items-center justify-center text-secondary",
                                    Style = ChannelColorStyle(ch.Id),
                                    Children = [BlockParts.Glyph(ChannelIconDoc(ch.Id), "size-3.5")],
                                },
                                new Span { Class = "text-xs text-foreground truncate", Children = [new UIText(ch.Label)] },
                            ],
                        },
                        new Switch
                        {
                            Checked = listed,
                            CheckedChanged = v => o.SetProductChannel(pid, ch.Id, v),
                            Rest = new AttributeDictionary { ["aria-label"] = "List on " + ch.Label, ["data-channel-switch"] = ch.Id },
                        },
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
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Sales channels")] },
                            new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(p.Channels.Count.ToString(CultureInfo.InvariantCulture) + " of " + s_channels.Length.ToString(CultureInfo.InvariantCulture))] },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-0.5", Children = chRows },
                ],
            });

            // ---- Activity ----
            if (p.Activity.Count > 0)
            {
                var actNodes = new NodeList(p.Activity.Count);
                for (int i = 0; i < p.Activity.Count; i++)
                {
                    var act = p.Activity[i];
                    actNodes.Add(new Div
                    {
                        Class = "grid grid-cols-[20px_minmax(0,1fr)_auto] items-start gap-2.5",
                        Children =
                        [
                            new Avatar { Name = act.PersonName, Size = ControlSize.Small, Class = "size-5 text-[9px] mt-0.5" },
                            new Span { Class = "text-xs text-secondary leading-snug", Children = [new UIText(act.Text)] },
                            new Span { Class = "text-[11px] text-muted whitespace-nowrap", Children = [new UIText(act.When)] },
                        ],
                    });
                }

                bodyChildren.Add(new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Activity")] },
                        new Div { Class = "flex flex-col gap-2", Children = actNodes },
                    ],
                });
            }

            var scrollBody = new Div
            {
                Class = "flex flex-1 flex-col gap-4 overflow-y-auto px-4 py-3.5 min-h-0",
                Children = bodyChildren,
            };

            var drawer = new Div
            {
                Class = "arc-screen-drawer absolute top-0 right-0 bottom-0 z-20 flex w-[348px] max-w-[calc(100%-16px)] flex-col overflow-hidden border-l border-border bg-surface-raised shadow-floating",
                Role = Role.Region,
                AriaLabel = p.Name + " details",
                Children = [topBar, scrollBody],
            };
            drawer.Attributes["data-slot"] = "arc-plp-inspector";
            return drawer;
        }

        private static UIButton BuildGalleryThumb(string label, int index, bool active, string hex, Action onClick)
        {
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "size-9 rounded-[7px] border cursor-pointer transition-opacity",
                    active ? "border-foreground opacity-100 shadow-resting" : "border-border opacity-75 hover:opacity-100"),
                Style = "background-color: " + hex + ";",
                OnClick = _ => onClick(),
                Children = [new Span { Class = "sr-only", Children = [new UIText(label)] }],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = label;
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            btn.Attributes["data-gallery-thumb"] = index.ToString(CultureInfo.InvariantCulture);
            return btn;
        }

        private static ProductColorOption? FindColorOption(string id)
        {
            for (int i = 0; i < DefaultColors.Count; i++)
            {
                if (string.Equals(DefaultColors[i].Id, id, StringComparison.Ordinal)) return DefaultColors[i];
            }
            return null;
        }

        private static string ResolveSwatchHex(string id) => FindColorOption(id)?.Hex ?? "#D8CBB3";

        private static string ExtractDigits(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsDigit(text[i])) sb.Append(text[i]);
            }
            return sb.ToString();
        }
    }
}
