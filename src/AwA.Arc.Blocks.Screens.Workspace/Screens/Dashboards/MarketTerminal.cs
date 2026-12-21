using System;
using System.Collections.Concurrent;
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
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>OHLC candle bar rendered in <see cref="MarketTerminal"/>.</summary>
public sealed record MarketCandle(string Label, double Open, double High, double Low, double Close, double Volume);

/// <summary>Watchlist instrument shown in <see cref="MarketTerminal"/>.</summary>
public sealed record MarketWatchItem(
    string Symbol,
    string Name,
    double Price,
    double ChangePercent,
    double[] SparkPoints);

/// <summary>Open order item submitted in <see cref="MarketTerminal"/>.</summary>
public sealed record MarketOrderEntry(
    string Id,
    string Symbol,
    string Side,
    string OrderType,
    int Quantity,
    double Price,
    string Status);

/// <summary>Official symbol specification for <see cref="MarketTerminal"/>.</summary>
public sealed record MarketSymbol(
    string Ticker,
    string Name,
    string Exchange,
    double Price,
    double PrevClose,
    double Volatility,
    double AvgVolume,
    double MarketCap,
    double PeRatio);

/// <summary>Watchlist collection shown in the <see cref="MarketTerminal"/> sidebar.</summary>
public sealed record MarketWatchlist(
    string Id,
    string Name,
    IReadOnlyList<string> Tickers);

/// <summary>Time range descriptor for <see cref="MarketTerminal"/> historical candle generation.</summary>
public sealed record MarketRangeSpec(
    string Id,
    string Label,
    string Interval,
    int Count,
    int Warm,
    int Minutes);

/// <summary>Position holding inside a <see cref="MarketAccount"/>.</summary>
public sealed record MarketHolding(string Ticker, int Shares, double Cost);

/// <summary>Order entry inside a <see cref="MarketAccount"/>.</summary>
public sealed record MarketAccountOrder(
    string Id,
    string Side,
    string Type,
    string Ticker,
    int Shares,
    double Price,
    string Status,
    string Time);

/// <summary>Activity ledger entry inside a <see cref="MarketAccount"/>.</summary>
public sealed record MarketActivityItem(
    string Id,
    string Kind,
    string Title,
    string Detail,
    double Amount,
    string Date);

/// <summary>Brokerage account container for <see cref="MarketTerminal"/>.</summary>
public sealed record MarketAccount(
    string Id,
    string Name,
    string Detail,
    double BuyingPower,
    IReadOnlyList<MarketHolding> Holdings,
    IReadOnlyList<MarketAccountOrder> Orders,
    IReadOnlyList<MarketActivityItem> Activity);

/// <summary>Computed portfolio position row displayed in Positions view and the Position Details Drawer.</summary>
public sealed record MarketPositionRow(
    MarketSymbol Symbol,
    int Shares,
    double Cost,
    double Price,
    double Value,
    double Day,
    double DayPercent,
    double Gain,
    double GainPercent,
    double Share);

/// <summary>
/// Full-page Kestrel brokerage market terminal screen (1:1 port of official <c>uiarc.dev/components/screens/market-terminal</c>):
/// <para>
/// Features account switching (<c>Individual</c> / <c>Roth IRA</c>), 4 navigation views (<c>Trade</c>, <c>Positions</c>,
/// <c>Orders</c>, <c>Activity</c>), switchable &amp; reorderable watchlists across 13 official equities with crisp vector
/// brand marks, a single retained 60fps <see cref="DrawingSurface"/> OHLC candlestick + volume + MA 20/MA 50 + limit-line +
/// scrub crosshair chart with zoom/pan/keyboard inspection and zero VDOM rebuilds, a live Market/Limit Buy/Sell order ticket
/// with buying-power &amp; position validation, open orders queue, sortable Positions table with allocation bars and
/// slide-over Position Details Drawer (including tax lots), Orders &amp; Activity filters, and Sign-out overlay.
/// </para>
/// </summary>
public sealed partial class MarketTerminal : Component
{
    private const string BrandName = "Kestrel";
    private const string UserName = "Ava Mitchell";
    private const string UserEmail = "ava.mitchell@fastmail.com";
    private const string TodayLabel = "Nov 12";
    private const float RightAxisWidth = 68f;
    private const float BottomAxisHeight = 28f;
    private const float DragSlopPx = 5f;
    private const double SmoothTauSec = 0.085;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_maStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_liveRuleStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, 4f, [2f, 3f]);
    private static readonly Stroke s_limitRuleStroke = new(1.25f, StrokeCap.Butt, StrokeJoin.Miter, 4f, [5f, 4f]);
    private static readonly Stroke s_crosshairStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, 4f, [3f, 3f]);
    private static readonly Stroke s_focusStroke = new(2f);

    private static readonly string[] s_months =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static readonly int[] s_timeStrides = [1, 2, 3, 4, 6, 12, 24, 48, 96, 192];

    private static readonly HashSet<string> s_marketHolidays = new(StringComparer.Ordinal)
    {
        "2025-09-01", "2025-11-27", "2025-12-25",
        "2026-01-01", "2026-01-19", "2026-02-16",
        "2026-04-03", "2026-05-25", "2026-06-19",
        "2026-07-03", "2026-09-07",
    };

    private static readonly DateOnly s_referenceDate = new(2026, 11, 12);

    private static readonly SegmentedOption[] s_rangeOptions =
    [
        new("1D", "1D"),
        new("5D", "5D"),
        new("1M", "1M"),
        new("6M", "6M"),
        new("1Y", "1Y"),
    ];

    private static readonly SegmentedOption[] s_sideOptions =
    [
        new("buy", "Buy"),
        new("sell", "Sell"),
    ];

    private static readonly SegmentedOption[] s_orderTypeOptions =
    [
        new("market", "Market"),
        new("limit", "Limit"),
    ];

    private static readonly SegmentedOption[] s_orderFilterOptions =
    [
        new("all", "All"),
        new("working", "Working"),
        new("filled", "Filled"),
        new("canceled", "Canceled"),
    ];

    private static readonly SegmentedOption[] s_activityFilterOptions =
    [
        new("all", "All"),
        new("trade", "Trades"),
        new("dividend", "Dividends"),
        new("transfer", "Cash"),
    ];

    /// <summary>Official 13 equities in <see cref="MarketTerminal"/>.</summary>
    public static IReadOnlyList<MarketSymbol> DefaultSymbols { get; } =
    [
        new("NVDA", "NVIDIA", "Nasdaq", 212.48, 208.31, 0.024, 176_000_000, 5_180_000_000_000, 52.4),
        new("AAPL", "Apple", "Nasdaq", 268.12, 270.05, 0.014, 48_000_000, 3_980_000_000_000, 35.1),
        new("MSFT", "Microsoft", "Nasdaq", 538.40, 533.92, 0.012, 20_000_000, 4_000_000_000_000, 38.6),
        new("AMZN", "Amazon", "Nasdaq", 241.77, 243.60, 0.018, 39_000_000, 2_580_000_000_000, 34.2),
        new("GOOGL", "Alphabet", "Nasdaq", 287.35, 283.10, 0.016, 30_000_000, 3_470_000_000_000, 27.8),
        new("META", "Meta Platforms", "Nasdaq", 742.60, 748.90, 0.020, 11_000_000, 1_870_000_000_000, 27.3),
        new("NFLX", "Netflix", "Nasdaq", 118.45, 117.20, 0.019, 36_000_000, 503_000_000_000, 48.9),
        new("PLTR", "Palantir", "Nasdaq", 192.30, 185.75, 0.038, 61_000_000, 455_000_000_000, 410.0),
        new("AMD", "AMD", "Nasdaq", 254.10, 247.80, 0.030, 52_000_000, 412_000_000_000, 118.0),
        new("AVGO", "Broadcom", "Nasdaq", 371.25, 366.40, 0.022, 24_000_000, 1_750_000_000_000, 81.2),
        new("TSLA", "Tesla", "Nasdaq", 438.90, 451.20, 0.035, 92_000_000, 1_460_000_000_000, 248.0),
        new("COIN", "Coinbase", "Nasdaq", 318.60, 326.10, 0.040, 10_000_000, 81_000_000_000, 31.4),
        new("JPM", "JPMorgan Chase", "NYSE", 312.45, 310.80, 0.013, 9_000_000, 860_000_000_000, 15.6),
    ];

    /// <summary>Official 3 watchlists in <see cref="MarketTerminal"/>.</summary>
    public static IReadOnlyList<MarketWatchlist> DefaultWatchlists { get; } =
    [
        new("tech", "Tech leaders", ["NVDA", "AAPL", "MSFT", "AMZN", "GOOGL", "META", "NFLX"]),
        new("momentum", "Momentum", ["PLTR", "AMD", "AVGO", "TSLA", "COIN"]),
        new("income", "Dividend income", ["JPM", "MSFT", "AVGO", "AAPL"]),
    ];

    /// <summary>Official 5 chart time ranges.</summary>
    public static IReadOnlyList<MarketRangeSpec> TimeRanges { get; } =
    [
        new("1D", "1D", "5 minute", 56, 40, 5),
        new("5D", "5D", "30 minute", 62, 39, 30),
        new("1M", "1M", "daily", 21, 50, 0),
        new("6M", "6M", "daily", 126, 50, 0),
        new("1Y", "1Y", "daily", 252, 50, 0),
    ];

    /// <summary>Official 2 brokerage accounts (<c>Individual</c> and <c>Roth IRA</c>).</summary>
    public static IReadOnlyList<MarketAccount> DefaultAccounts { get; } =
    [
        new(
            "individual",
            "Individual",
            "Brokerage \u00B7\u00B7\u00B74821",
            24860.35,
            [
                new("NVDA", 120, 148.20),
                new("AAPL", 45, 201.35),
                new("PLTR", 60, 96.40),
                new("MSFT", 18, 452.10),
                new("AVGO", 22, 288.75),
                new("TSLA", 12, 402.60),
            ],
            [
                new("o-4", "sell", "limit", "MSFT", 4, 545.00, "working", "11:18"),
                new("o-3", "buy", "market", "NVDA", 20, 209.64, "filled", "10:42"),
                new("o-2", "buy", "limit", "PLTR", 15, 185.00, "working", "9:51"),
                new("o-1", "buy", "limit", "AMD", 10, 238.00, "canceled", "Nov 11"),
            ],
            [
                new("a-8", "trade", "Bought 20 NVDA", "Market order at $209.64", -4192.80, "Nov 12"),
                new("a-7", "dividend", "Dividend from AAPL", "45 shares at $0.26", 11.70, "Nov 10"),
                new("a-6", "transfer", "Deposit from checking \u00B7\u00B7\u00B72290", "Recurring, every month on the 7th", 2500.00, "Nov 7"),
                new("a-5", "trade", "Sold 10 TSLA", "Limit order at $452.00", 4520.00, "Nov 5"),
                new("a-4", "interest", "Interest on cash", "3.75% APY for October", 71.42, "Nov 2"),
                new("a-3", "dividend", "Dividend from MSFT", "18 shares at $0.91", 16.38, "Oct 30"),
                new("a-2", "trade", "Bought 15 AVGO", "Market order at $352.10", -5281.50, "Oct 28"),
                new("a-1", "transfer", "Deposit from checking \u00B7\u00B7\u00B72290", "Recurring, every month on the 7th", 2500.00, "Oct 7"),
            ]),
        new(
            "roth",
            "Roth IRA",
            "Retirement \u00B7\u00B7\u00B70937",
            6412.80,
            [
                new("MSFT", 40, 391.20),
                new("AAPL", 30, 172.80),
                new("GOOGL", 20, 168.55),
                new("JPM", 25, 241.10),
                new("AVGO", 12, 210.40),
            ],
            [
                new("r-1", "buy", "limit", "JPM", 5, 305.00, "working", "10:05"),
            ],
            [
                new("r-a3", "dividend", "Dividend from JPM", "25 shares at $1.50", 37.50, "Oct 31"),
                new("r-a2", "dividend", "Dividend from AVGO", "12 shares at $0.59", 7.08, "Sep 30"),
                new("r-a1", "transfer", "Contribution for 2026", "From checking \u00B7\u00B7\u00B72290", 7000.00, "Jan 6"),
            ]),
    ];

    // Isolated leaf version states — NEVER read .Value in MarketTerminal.Build() so BuildCount stays 1!
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _headerVersion = new(0);
    private readonly State<int> _quoteVersion = new(0);
    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<int> _sidePaneVersion = new(0);
    private readonly State<int> _accountPageVersion = new(0);
    private readonly State<int> _drawerVersion = new(0);
    private readonly State<int> _compactOverlayVersion = new(0);
    private readonly State<int> _signedOutVersion = new(0);
    private readonly State<string> _announcementState = new("");

    private readonly Ref<Element> _chartRef = new();

    // Cached delegates (zero per-frame allocations)
    private readonly Action<DrawingSurfacePaintContext> _chartPaintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _chartMeasureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<WheelEvent> _wheelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // Mutable terminal state
    private Dictionary<string, MarketSymbol> _symbolMap = new(StringComparer.Ordinal);
    private List<MarketSymbol> _symbols = new();
    private List<MutableWatchlist> _watchlists = new();
    private List<MutableAccount> _accounts = new();
    private Dictionary<string, double> _prices = new(StringComparer.Ordinal);
    private Dictionary<string, List<ChartBar>> _seriesCache = new(StringComparer.Ordinal);
    private Dictionary<string, double> _limitPrices = new(StringComparer.Ordinal);

    private string _activeAccountId = "individual";
    private string _activeWatchlistId = "tech";
    private string _activePage = "trade"; // trade | positions | orders | activity
    private string _activeTicker = "NVDA";
    private string _activeRangeId = "6M";
    private bool _showMa20 = true;
    private bool _showMa50 = true;
    private bool _isLivePaused;
    private bool _isSignedOut;
    private int _marketMinutes = 14 * 60 + 5; // 14:05 ET
    private int _tickCount;

    // Dropdown / overlay UI flags
    private bool _accountMenuOpen;
    private bool _watchlistMenuOpen;
    private bool _userMenuOpen;
    private bool _compactSidebarOpen;
    private bool _compactTicketOpen;
    private string? _inspectedPositionTicker;

    // Ticket state
    private string _orderSide = "buy";
    private string _orderType = "market";
    private int _orderShares = 10;
    private string _sharesDraft = "10";
    private string _limitPriceDraft = "";
    private string? _ticketConfirmation;
    private int _orderSeq = 100;

    // Table filter & sort state
    private string _orderFilter = "all";
    private string _activityFilter = "all";
    private string _positionSortKey = "value"; // symbol | value | day | gain
    private int _positionSortDir = -1;

    // Chart engine state (mutated imperatively — 0 VDOM rebuilds!)
    private List<ChartBar> _activeBars = new();
    private double[] _ma20 = Array.Empty<double>();
    private double[] _ma50 = Array.Empty<double>();
    private int _rangeCount = 126;
    private double _viewS;
    private double _viewE;
    private double _targetS;
    private double _targetE;
    private double _lo;
    private double _hi = 1.0;
    private double _vMax = 1.0;
    private bool _snapY = true;
    private double _livePrice;
    private double _shownPrice;
    private double _prevClose;
    private double _chartAlpha = 1.0;
    private int _hoveredCandleIdx = -1;
    private float? _crossY;
    private bool _chartFocused;
    private float _lastSurfaceW;
    private float _lastSurfaceH;
    private int _chartPaintVersion;

    // Chart drag pan state
    private bool _isPanning;
    private long _panPointerId = -1;
    private float _panStartX;
    private float _panLastX;
    private bool _panMoved;

    // 60Hz zero-idle animation loop
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // Cached TextLayouts & zero-alloc batched paint scratch buffers
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(256);
    private Rect[] _volUpRects = new Rect[256];
    private Rect[] _volDownRects = new Rect[256];
    private Rect[] _barUpRects = new Rect[512];
    private Rect[] _barDownRects = new Rect[512];
    private Point[] _maPointsBuf = new Point[320];

    // Retained DisplayList caches for static gridlines + candlesticks/volume/MAs (zero candle/grid/MA loops on crosshair scrub!)
    private readonly record struct ChartBaseCacheKey(
        int WidthTenths,
        int HeightTenths,
        bool IsDark,
        int BarsIdentity,
        string Symbol,
        int RangeCount,
        double ViewS,
        double ViewE,
        double Lo,
        double Hi,
        double VMax,
        double ShownPrice,
        double ChartAlpha,
        bool ShowMa20,
        bool ShowMa50);

    private readonly DrawingContext _chartCacheDc = new(0);
    private ChartBaseCacheKey _chartBaseKey;
    private DisplayList? _cachedGridLayer;
    private DisplayList? _cachedPlotLayer;

    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Diagnostics (Backwards-compatible + fidelity tests) ----
    internal int BuildCount { get; private set; }
    internal int ChartPaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal int HoveredCandleIndex => _hoveredCandleIdx;

    // ---- Public Configuration Properties ----
    public string Title { get; set; } = "Market terminal";
    public string DefaultTicker { get; set; } = "NVDA";
    public string DefaultRange { get; set; } = "6M";
    public string DefaultPage { get; set; } = "trade";
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<MarketTerminal>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Inspection Properties ----
    public string ActiveAccountId => _activeAccountId;
    public string ActiveWatchlistId => _activeWatchlistId;
    public string ActivePage => _activePage;
    public string ActiveTicker => _activeTicker;
    public string ActiveRangeId => _activeRangeId;
    public bool ShowMa20 => _showMa20;
    public bool ShowMa50 => _showMa50;
    public bool IsLivePaused => _isLivePaused;
    public bool IsSignedOut => _isSignedOut;
    public string OrderSide => _orderSide;
    public string OrderType => _orderType;
    public int OrderShares => _orderShares;
    public string? InspectedPositionTicker => _inspectedPositionTicker;
    public double ActivePrice => GetPrice(_activeTicker);
    public double ActiveBuyingPower => GetActiveAccount().BuyingPower;
    public int ActiveOrderCount => GetActiveAccount().Orders.Count;
    public int WorkingOrderCount => CountWorkingOrders(GetActiveAccount());
    public int ActiveHoldingCount => GetActiveAccount().Holdings.Count;
    public int ActiveBarCount => _activeBars.Count;
    public double VisibleSpan => _targetE - _targetS;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    public MarketTerminal()
    {
        _chartPaintDelegate = PaintChartSurface;
        _chartMeasureDelegate = MeasureChartSurface;
        _pointerMoveDelegate = HandleChartPointerMove;
        _pointerDownDelegate = HandleChartPointerDown;
        _pointerUpDelegate = HandleChartPointerUp;
        _pointerCancelDelegate = HandleChartPointerCancel;
        _pointerLeaveDelegate = HandleChartPointerLeave;
        _wheelDelegate = HandleChartWheel;
        _keyDownDelegate = HandleChartKeyDown;
        _focusDelegate = HandleChartFocus;
        _blurDelegate = HandleChartBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnAnimationTick;
    }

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

        _symbols = new List<MarketSymbol>(DefaultSymbols);
        _symbolMap = new Dictionary<string, MarketSymbol>(_symbols.Count, StringComparer.Ordinal);
        _prices = new Dictionary<string, double>(_symbols.Count, StringComparer.Ordinal);
        for (int i = 0; i < _symbols.Count; i++)
        {
            var s = _symbols[i];
            _symbolMap[s.Ticker] = s;
            _prices[s.Ticker] = s.Price;
        }

        _watchlists = new List<MutableWatchlist>(DefaultWatchlists.Count);
        for (int i = 0; i < DefaultWatchlists.Count; i++)
        {
            var wl = DefaultWatchlists[i];
            _watchlists.Add(new MutableWatchlist(wl.Id, wl.Name, new List<string>(wl.Tickers)));
        }

        _accounts = new List<MutableAccount>(DefaultAccounts.Count);
        for (int i = 0; i < DefaultAccounts.Count; i++)
        {
            var acc = DefaultAccounts[i];
            var holdings = new Dictionary<string, MutableHolding>(StringComparer.Ordinal);
            for (int h = 0; h < acc.Holdings.Count; h++)
            {
                var item = acc.Holdings[h];
                holdings[item.Ticker] = new MutableHolding(item.Shares, item.Cost);
            }
            _accounts.Add(new MutableAccount(
                acc.Id,
                acc.Name,
                acc.Detail,
                acc.BuyingPower,
                holdings,
                new List<MarketAccountOrder>(acc.Orders),
                new List<MarketActivityItem>(acc.Activity)));
        }

        _activeAccountId = _accounts[0].Id;
        _activeWatchlistId = _watchlists[0].Id;
        _activeTicker = _symbolMap.ContainsKey(DefaultTicker) ? DefaultTicker : _symbols[0].Ticker;
        _activeRangeId = FindRange(DefaultRange).Id;
        _activePage = NormalizePage(DefaultPage);

        _limitPrices[_activeTicker] = DefaultLimitPrice(_activeTicker, _orderSide);
        _limitPriceDraft = FormatNumber(_limitPrices[_activeTicker]);

        LoadActiveSeries(animateFade: false);
    }

    // ----------------------------------------------------------------- Build (runs ONCE!)

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        // Retained 60fps DrawingSurface for the interactive OHLC candlestick + volume + MA + crosshair chart
        var chartSurface = new DrawingSurface(_chartPaintDelegate)
        {
            Ref = _chartRef,
            Measure = _chartMeasureDelegate,
            PaintVersion = _chartPaintVersion,
            ClipToBounds = true,
            Class = "block w-full flex-1 min-h-[260px] select-none outline-none cursor-crosshair",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Image,
            AriaLabel = _activeTicker + " interactive market chart",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnWheel = _wheelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        chartSurface.Attributes["data-slot"] = "arc-market-terminal-chart";

        var tradePane = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden",
            Children =
            [
                new QuoteLeaf { Owner = this, Version = _quoteVersion },
                new ChartToolbarLeaf { Owner = this, Version = _toolbarVersion },
                new Div
                {
                    Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden px-2 @[560px]:px-4! pb-2 pt-1",
                    Children = [chartSurface],
                },
            ],
        };

        var leftStage = new Div
        {
            Class = "relative flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden",
            Children =
            [
                tradePane,
                new AccountPageLeaf { Owner = this, Version = _accountPageVersion },
            ],
        };

        var workspaceBody = new Div
        {
            Class = "relative flex flex-1 flex-row min-w-0 min-h-0 overflow-hidden",
            Children =
            [
                leftStage,
                new SidePaneLeaf { Owner = this, Version = _sidePaneVersion },
                new PositionDrawerLeaf { Owner = this, Version = _drawerVersion },
                new CompactOverlayLeaf { Owner = this, Version = _compactOverlayVersion },
                new SignedOutLeaf { Owner = this, Version = _signedOutVersion },
            ],
        };

        var mainColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden bg-surface",
            Children =
            [
                new HeaderLeaf { Owner = this, Version = _headerVersion },
                workspaceBody,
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
            Children =
            [
                new SidebarLeaf { Owner = this, Version = _sidebarVersion },
                mainColumn,
                announcer,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-screen-market-terminal",
            "@container relative flex w-full h-[760px] flex-row overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Public & Programmatic Actions (0 Root Rebuilds!)

    /// <summary>Navigates between <c>trade</c>, <c>positions</c>, <c>orders</c>, and <c>activity</c>.</summary>
    public void NavigateToPage(string page)
    {
        string normalized = NormalizePage(page);
        _inspectedPositionTicker = null;
        _compactSidebarOpen = false;
        _userMenuOpen = false;
        if (string.Equals(_activePage, normalized, StringComparison.Ordinal))
        {
            Bump(_drawerVersion);
            Bump(_compactOverlayVersion);
            return;
        }
        _activePage = normalized;
        Bump(_sidebarVersion);
        Bump(_headerVersion);
        Bump(_accountPageVersion);
        Bump(_sidePaneVersion);
        Bump(_drawerVersion);
        Bump(_compactOverlayVersion);
        Announce("Switched to " + PageTitle(normalized));
    }

    /// <summary>Selects a brokerage account by ID (<c>individual</c> or <c>roth</c>).</summary>
    public void SelectAccount(string accountId)
    {
        bool found = false;
        for (int i = 0; i < _accounts.Count; i++)
        {
            if (string.Equals(_accounts[i].Id, accountId, StringComparison.Ordinal)) { found = true; break; }
        }
        if (!found) return;
        _activeAccountId = accountId;
        _accountMenuOpen = false;
        _inspectedPositionTicker = null;
        _ticketConfirmation = null;
        Bump(_sidebarVersion);
        Bump(_headerVersion);
        Bump(_sidePaneVersion);
        Bump(_accountPageVersion);
        Bump(_drawerVersion);
        Bump(_compactOverlayVersion);
        Announce("Switched account to " + GetActiveAccount().Name);
    }

    /// <summary>Selects a watchlist by ID (<c>tech</c>, <c>momentum</c>, <c>income</c>, or custom).</summary>
    public void SelectWatchlist(string watchlistId)
    {
        bool found = false;
        for (int i = 0; i < _watchlists.Count; i++)
        {
            if (string.Equals(_watchlists[i].Id, watchlistId, StringComparison.Ordinal)) { found = true; break; }
        }
        if (!found) return;
        _activeWatchlistId = watchlistId;
        _watchlistMenuOpen = false;
        Bump(_sidebarVersion);
        Bump(_headerVersion);
        Bump(_compactOverlayVersion);
    }

    /// <summary>Creates a new empty watchlist and activates it.</summary>
    public void CreateWatchlist()
    {
        int nextNum = _watchlists.Count + 1;
        string id = "list-" + nextNum.ToString(CultureInfo.InvariantCulture);
        _watchlists.Add(new MutableWatchlist(id, "Watchlist " + nextNum.ToString(CultureInfo.InvariantCulture), new List<string>()));
        _activeWatchlistId = id;
        _watchlistMenuOpen = false;
        Bump(_sidebarVersion);
        Bump(_headerVersion);
        Bump(_compactOverlayVersion);
        Announce("Created Watchlist " + nextNum.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Adds or removes the active ticker from the active watchlist.</summary>
    public void ToggleStarActiveTicker()
    {
        var wl = GetActiveWatchlist();
        bool existed = wl.Tickers.Remove(_activeTicker);
        if (!existed)
        {
            wl.Tickers.Add(_activeTicker);
        }
        Bump(_sidebarVersion);
        Bump(_headerVersion);
        Bump(_compactOverlayVersion);
        Announce(existed ? "Removed " + _activeTicker + " from " + wl.Name : "Added " + _activeTicker + " to " + wl.Name);
    }

    /// <summary>Moves a ticker up (-1) or down (+1) in the active watchlist.</summary>
    public void ReorderWatchlistTicker(string ticker, int delta)
    {
        var wl = GetActiveWatchlist();
        int idx = wl.Tickers.IndexOf(ticker);
        if (idx < 0) return;
        int next = Math.Clamp(idx + Math.Sign(delta), 0, wl.Tickers.Count - 1);
        if (next == idx) return;
        wl.Tickers.RemoveAt(idx);
        wl.Tickers.Insert(next, ticker);
        Bump(_sidebarVersion);
        Bump(_compactOverlayVersion);
    }

    /// <summary>Selects a symbol ticker and optionally switches to the Trade view.</summary>
    public void SelectTicker(string ticker, bool navigateToTrade = true)
    {
        if (!_symbolMap.ContainsKey(ticker)) return;
        bool tickerChanged = !string.Equals(_activeTicker, ticker, StringComparison.Ordinal);
        _activeTicker = ticker;
        _ticketConfirmation = null;
        _compactSidebarOpen = false;
        if (!_limitPrices.ContainsKey(ticker))
        {
            _limitPrices[ticker] = DefaultLimitPrice(ticker, _orderSide);
        }
        _limitPriceDraft = FormatNumber(_limitPrices[ticker]);

        if (navigateToTrade && !string.Equals(_activePage, "trade", StringComparison.Ordinal))
        {
            _activePage = "trade";
            _inspectedPositionTicker = null;
            Bump(_accountPageVersion);
            Bump(_drawerVersion);
        }

        if (tickerChanged)
        {
            LoadActiveSeries(animateFade: true);
        }

        Bump(_sidebarVersion);
        Bump(_headerVersion);
        Bump(_quoteVersion);
        Bump(_sidePaneVersion);
        Bump(_compactOverlayVersion);
        Announce("Selected " + ticker + " at " + FormatCurrency(GetPrice(ticker)));
    }

    /// <summary>Switches the active chart time range (<c>1D</c>, <c>5D</c>, <c>1M</c>, <c>6M</c>, <c>1Y</c>).</summary>
    public void SetTimeRange(string rangeId)
    {
        var spec = FindRange(rangeId);
        if (string.Equals(_activeRangeId, spec.Id, StringComparison.Ordinal)) return;
        _activeRangeId = spec.Id;
        LoadActiveSeries(animateFade: true);
        Bump(_toolbarVersion);
        Announce("Switched chart range to " + spec.Label);
    }

    /// <summary>Toggles a moving average overlay (<c>ma20</c> or <c>ma50</c>).</summary>
    public void ToggleMovingAverage(string maId)
    {
        if (string.Equals(maId, "ma20", StringComparison.OrdinalIgnoreCase))
        {
            _showMa20 = !_showMa20;
        }
        else if (string.Equals(maId, "ma50", StringComparison.OrdinalIgnoreCase))
        {
            _showMa50 = !_showMa50;
        }
        else
        {
            return;
        }
        Bump(_toolbarVersion);
        InvalidateChartPaint();
    }

    /// <summary>Zooms the chart by <paramref name="factor"/> (&lt; 1 zooms in, &gt; 1 zooms out) around the crosshair or latest bar.</summary>
    public void ZoomChart(double factor, double? anchorOverride = null)
    {
        if (_activeBars.Count == 0) return;
        double span = _targetE - _targetS;
        double maxEnd = MaxEnd;
        double minSpan = Math.Min(12.0, maxEnd);
        double nextSpan = Math.Clamp(span * factor, minSpan, maxEnd);
        if (Math.Abs(nextSpan - span) < 1e-6) return;

        double anchor = anchorOverride ?? AnchorFor(_hoveredCandleIdx >= 0 ? _hoveredCandleIdx : _activeBars.Count - 1);
        double pivot = _targetS + anchor * span;
        _targetS = pivot - anchor * nextSpan;
        _targetE = _targetS + nextSpan;
        ClampTargets();

        if (EffectiveMotionLevel == ArcMotionLevel.Reduced)
        {
            _viewS = _targetS;
            _viewE = _targetE;
            _snapY = true;
            InvalidateChartPaint();
        }
        else
        {
            EnsureLoop();
            InvalidateChartPaint();
        }
    }

    /// <summary>Pans the chart horizontally by <paramref name="deltaBars"/> bars.</summary>
    public void PanChart(double deltaBars, bool immediate = false)
    {
        if (_activeBars.Count == 0) return;
        _targetS += deltaBars;
        _targetE += deltaBars;
        ClampTargets();
        if (immediate || EffectiveMotionLevel == ArcMotionLevel.Reduced)
        {
            _viewS = _targetS;
            _viewE = _targetE;
            InvalidateChartPaint();
        }
        else
        {
            EnsureLoop();
            InvalidateChartPaint();
        }
    }

    /// <summary>Resets chart zoom and pan back to the default window.</summary>
    public void ResetChartView()
    {
        if (_activeBars.Count == 0) return;
        _targetS = Math.Max(0.0, _activeBars.Count - ComputeViewCount());
        _targetE = MaxEnd;
        ClampTargets();
        if (EffectiveMotionLevel == ArcMotionLevel.Reduced)
        {
            _viewS = _targetS;
            _viewE = _targetE;
            _snapY = true;
            InvalidateChartPaint();
        }
        else
        {
            EnsureLoop();
            InvalidateChartPaint();
        }
    }

    /// <summary>Toggles live/paused status in the top header.</summary>
    public void ToggleLivePaused()
    {
        if (_isSignedOut) return;
        _isLivePaused = !_isLivePaused;
        Bump(_headerVersion);
        Announce(_isLivePaused ? "Paused live prices" : "Resumed live prices");
    }

    /// <summary>
    /// Advances one deterministic market tick across symbols, updates candle highs/lows/closes/volumes,
    /// advances the market clock, and fills any crossing <c>working</c> limit orders.
    /// </summary>
    public void SimulateTick()
    {
        if (_isSignedOut) return;
        _tickCount++;
        _marketMinutes = Math.Min(16 * 60, _marketMinutes + 1);

        bool anyFilled = false;
        for (int i = 0; i < _symbols.Count; i++)
        {
            var sym = _symbols[i];
            double cur = _prices[sym.Ticker];
            // Deterministic pseudo-random mean-reverting step matching official tick volatility
            double angle = (_tickCount * 1.73 + i * 2.41);
            double gaussian = Math.Sin(angle) * 0.72 + Math.Cos(angle * 1.63) * 0.45;
            double deltaLog = 0.055 * sym.Volatility * gaussian - 0.06 * Math.Log(cur / sym.Price);
            double next = Math.Max(0.01, Round2(cur * Math.Exp(deltaLog)));
            if (Math.Abs(next - cur) < 0.005)
            {
                next = Math.Max(0.01, Round2(cur + (i % 2 == 0 ? 0.08 : -0.06)));
            }
            _prices[sym.Ticker] = next;

            double volInc = Math.Round(sym.AvgVolume / 78.0 * 0.04 * (0.7 + 0.3 * Math.Abs(Math.Sin(angle))));
            for (int r = 0; r < TimeRanges.Count; r++)
            {
                string key = SeriesKey(sym.Ticker, TimeRanges[r].Id);
                if (_seriesCache.TryGetValue(key, out var bars) && bars.Count > 0)
                {
                    var last = bars[^1];
                    last.Close = next;
                    if (next > last.High) last.High = next;
                    if (next < last.Low) last.Low = next;
                    last.Volume += volInc;
                }
            }
        }

        string nowStr = FormatClock(_marketMinutes);
        for (int a = 0; a < _accounts.Count; a++)
        {
            var acc = _accounts[a];
            for (int o = 0; o < acc.Orders.Count; o++)
            {
                var ord = acc.Orders[o];
                if (!string.Equals(ord.Status, "working", StringComparison.Ordinal)) continue;
                if (!_prices.TryGetValue(ord.Ticker, out double marketPx)) continue;
                bool crossed = string.Equals(ord.Side, "buy", StringComparison.Ordinal)
                    ? marketPx <= ord.Price
                    : marketPx >= ord.Price;
                if (crossed)
                {
                    var filled = ord with { Status = "filled", Time = nowStr };
                    acc.Orders[o] = filled;
                    ApplyFillToAccount(acc, filled);
                    anyFilled = true;
                }
            }
        }

        _livePrice = GetPrice(_activeTicker);
        RecomputeMovingAverages();
        if (EffectiveMotionLevel == ArcMotionLevel.Reduced)
        {
            _shownPrice = _livePrice;
        }
        else
        {
            EnsureLoop();
        }

        Bump(_sidebarVersion);
        Bump(_headerVersion);
        Bump(_quoteVersion);
        Bump(_sidePaneVersion);
        if (!string.Equals(_activePage, "trade", StringComparison.Ordinal) || anyFilled)
        {
            Bump(_accountPageVersion);
        }
        if (_inspectedPositionTicker is not null)
        {
            Bump(_drawerVersion);
        }
        Bump(_compactOverlayVersion);
        InvalidateChartPaint();
        Announce("Updated market prices");
    }

    /// <summary>Updates the order ticket side (<c>buy</c> or <c>sell</c>).</summary>
    public void SetOrderSide(string side)
    {
        string norm = string.Equals(side, "sell", StringComparison.OrdinalIgnoreCase) ? "sell" : "buy";
        if (string.Equals(_orderSide, norm, StringComparison.Ordinal)) return;
        _orderSide = norm;
        _ticketConfirmation = null;
        _limitPrices[_activeTicker] = DefaultLimitPrice(_activeTicker, _orderSide);
        _limitPriceDraft = FormatNumber(_limitPrices[_activeTicker]);
        Bump(_sidePaneVersion);
        Bump(_compactOverlayVersion);
        if (string.Equals(_orderType, "limit", StringComparison.Ordinal))
        {
            InvalidateChartPaint();
        }
    }

    /// <summary>Updates the order ticket type (<c>market</c> or <c>limit</c>).</summary>
    public void SetOrderType(string type)
    {
        string norm = string.Equals(type, "limit", StringComparison.OrdinalIgnoreCase) ? "limit" : "market";
        if (string.Equals(_orderType, norm, StringComparison.Ordinal)) return;
        _orderType = norm;
        _ticketConfirmation = null;
        if (string.Equals(norm, "limit", StringComparison.Ordinal) && !_limitPrices.ContainsKey(_activeTicker))
        {
            _limitPrices[_activeTicker] = DefaultLimitPrice(_activeTicker, _orderSide);
        }
        _limitPriceDraft = FormatNumber(GetActiveLimitPrice());
        Bump(_sidePaneVersion);
        Bump(_compactOverlayVersion);
        InvalidateChartPaint();
    }

    /// <summary>Sets the order ticket share quantity.</summary>
    public void SetOrderShares(int shares)
    {
        int clamped = Math.Clamp(shares, 0, 100_000);
        _orderShares = clamped;
        _sharesDraft = clamped.ToString(CultureInfo.InvariantCulture);
        _ticketConfirmation = null;
        Bump(_sidePaneVersion);
        Bump(_compactOverlayVersion);
    }

    /// <summary>Sets the limit price for the active ticker.</summary>
    public void SetLimitPrice(double price)
    {
        double clamped = Round2(Math.Clamp(price, 0.01, 100_000.0));
        _limitPrices[_activeTicker] = clamped;
        _limitPriceDraft = FormatNumber(clamped);
        _ticketConfirmation = null;
        Bump(_sidePaneVersion);
        Bump(_compactOverlayVersion);
        InvalidateChartPaint();
    }

    /// <summary>Submits the current order ticket. Returns the confirmation message or null if validation failed.</summary>
    public string? SubmitOrder()
    {
        var acc = GetActiveAccount();
        double marketPx = GetPrice(_activeTicker);
        double execPx = string.Equals(_orderType, "limit", StringComparison.Ordinal) ? GetActiveLimitPrice() : marketPx;
        if (GetTicketProblem(acc, _activeTicker, marketPx, execPx) is not null)
        {
            return null;
        }

        bool isBuy = string.Equals(_orderSide, "buy", StringComparison.Ordinal);
        bool isMarket = string.Equals(_orderType, "market", StringComparison.Ordinal);
        bool fillsNow = isMarket || (isBuy ? marketPx <= execPx : marketPx >= execPx);
        double fillPx = isMarket
            ? marketPx
            : fillsNow
                ? (isBuy ? Math.Min(execPx, marketPx) : Math.Max(execPx, marketPx))
                : execPx;

        var order = new MarketAccountOrder(
            "o-" + (++_orderSeq).ToString(CultureInfo.InvariantCulture),
            _orderSide,
            _orderType,
            _activeTicker,
            _orderShares,
            Round2(fillPx),
            fillsNow ? "filled" : "working",
            FormatClock(_marketMinutes));

        acc.Orders.Insert(0, order);
        if (fillsNow)
        {
            ApplyFillToAccount(acc, order);
        }

        _ticketConfirmation = fillsNow
            ? "Filled at " + FormatCurrency(order.Price)
            : "Order placed";

        Bump(_sidebarVersion);
        Bump(_sidePaneVersion);
        Bump(_accountPageVersion);
        if (_inspectedPositionTicker is not null)
        {
            Bump(_drawerVersion);
        }
        Bump(_compactOverlayVersion);
        Announce(_ticketConfirmation + " for " + order.Shares.ToString(CultureInfo.InvariantCulture) + " " + order.Ticker);
        return _ticketConfirmation;
    }

    /// <summary>Cancels a working order by ID.</summary>
    public void CancelOrder(string orderId)
    {
        var acc = GetActiveAccount();
        for (int i = 0; i < acc.Orders.Count; i++)
        {
            if (string.Equals(acc.Orders[i].Id, orderId, StringComparison.Ordinal)
                && string.Equals(acc.Orders[i].Status, "working", StringComparison.Ordinal))
            {
                var ord = acc.Orders[i];
                acc.Orders[i] = ord with { Status = "canceled" };
                Bump(_sidebarVersion);
                Bump(_sidePaneVersion);
                Bump(_accountPageVersion);
                Bump(_compactOverlayVersion);
                Announce("Canceled " + ord.Side + " " + ord.Shares.ToString(CultureInfo.InvariantCulture) + " " + ord.Ticker);
                return;
            }
        }
    }

    /// <summary>Sets the Orders page status filter (<c>all</c>, <c>working</c>, <c>filled</c>, <c>canceled</c>).</summary>
    public void SetOrderFilter(string filter)
    {
        _orderFilter = filter;
        Bump(_accountPageVersion);
    }

    /// <summary>Sets the Activity page category filter (<c>all</c>, <c>trade</c>, <c>dividend</c>, <c>transfer</c>).</summary>
    public void SetActivityFilter(string filter)
    {
        _activityFilter = filter;
        Bump(_accountPageVersion);
    }

    /// <summary>Sorts the Positions table by <paramref name="key"/> (<c>symbol</c>, <c>value</c>, <c>day</c>, <c>gain</c>).</summary>
    public void TogglePositionSort(string key)
    {
        if (string.Equals(_positionSortKey, key, StringComparison.Ordinal))
        {
            _positionSortDir = -_positionSortDir;
        }
        else
        {
            _positionSortKey = key;
            _positionSortDir = string.Equals(key, "symbol", StringComparison.Ordinal) ? 1 : -1;
        }
        Bump(_accountPageVersion);
    }

    /// <summary>Opens the Position Details Drawer for a held ticker.</summary>
    public void OpenPositionDrawer(string ticker)
    {
        if (!GetActiveAccount().Holdings.ContainsKey(ticker)) return;
        _inspectedPositionTicker = ticker;
        Bump(_accountPageVersion);
        Bump(_drawerVersion);
    }

    /// <summary>Closes the Position Details Drawer.</summary>
    public void ClosePositionDrawer()
    {
        if (_inspectedPositionTicker is null) return;
        _inspectedPositionTicker = null;
        Bump(_accountPageVersion);
        Bump(_drawerVersion);
    }

    /// <summary>Signs out (shows signed-out overlay) or signs back in.</summary>
    public void SetSignedOut(bool signedOut)
    {
        _isSignedOut = signedOut;
        _userMenuOpen = false;
        if (signedOut)
        {
            _inspectedPositionTicker = null;
            _compactSidebarOpen = false;
            _compactTicketOpen = false;
        }
        Bump(_headerVersion);
        Bump(_sidebarVersion);
        Bump(_drawerVersion);
        Bump(_compactOverlayVersion);
        Bump(_signedOutVersion);
    }

    // ----------------------------------------------------------------- Backwards-Compatible Imperative Hover Scrub

    /// <summary>
    /// Imperatively sets the hovered candle index on the retained <see cref="DrawingSurface"/> with zero VDOM rebuilds.
    /// </summary>
    internal void SetHoveredCandleImperative(int next)
    {
        int clamped = next < 0 ? -1 : (_activeBars.Count > 0 ? Math.Clamp(next, 0, _activeBars.Count - 1) : -1);
        if (clamped == _hoveredCandleIdx && _crossY is null) return;
        _hoveredCandleIdx = clamped;
        _crossY = null;
        InvalidateChartPaint();

        if (_activeBars.Count > 0)
        {
            int idx = clamped >= 0 ? clamped : _activeBars.Count - 1;
            var bar = _activeBars[idx];
            double close = idx == _activeBars.Count - 1 ? _livePrice : bar.Close;
            _chartRef.Current?.SetAttributeOverride("data-hovered-candle", idx.ToString(CultureInfo.InvariantCulture));
            _chartRef.Current?.SetAttributeOverride(
                "data-ohlc",
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} O {1:0.00} H {2:0.00} L {3:0.00} C {4:0.00}",
                    bar.Label, bar.Open, Math.Max(bar.High, close), Math.Min(bar.Low, close), close));
        }
    }

    /// <summary>Computes a surface-local point centered on <paramref name="barIndex"/> for pointer tests.</summary>
    internal bool TryGetCandlePoint(int barIndex, out Point surfaceLocalPoint)
    {
        if (barIndex < 0 || barIndex >= _activeBars.Count)
        {
            surfaceLocalPoint = default;
            return false;
        }
        float plotW = MathF.Max(1f, _lastSurfaceW - RightAxisWidth);
        double span = Math.Max(1.0, _viewE - _viewS);
        float slotW = (float)(plotW / span);
        float x = (float)((barIndex - _viewS + 0.5) * slotW);
        float y = _lastSurfaceH * 0.45f;
        surfaceLocalPoint = new Point(Math.Clamp(x, 4f, plotW - 4f), Math.Clamp(y, 44f, _lastSurfaceH - 44f));
        return true;
    }

    /// <summary>Steps the chart crosshair by <paramref name="delta"/> bars (or <c>first</c>/<c>last</c>) and pans if needed.</summary>
    public int StepCrosshair(int delta, bool toFirst = false, bool toLast = false)
    {
        if (_activeBars.Count == 0) return -1;
        int cur = _hoveredCandleIdx >= 0 ? _hoveredCandleIdx : _activeBars.Count - 1;
        int next = toFirst ? 0 : toLast ? _activeBars.Count - 1 : Math.Clamp(cur + delta, 0, _activeBars.Count - 1);
        _hoveredCandleIdx = next;
        _crossY = null;

        if (next < _targetS + 1.0)
        {
            PanChart(next - 1.0 - _targetS);
        }
        else if (next + 1.0 > _targetE - 2.0)
        {
            PanChart(Math.Min(MaxEnd, next + 3.0) - _targetE);
        }
        else
        {
            InvalidateChartPaint();
        }
        return next;
    }

    // ----------------------------------------------------------------- Chart Pointer & Keyboard Input (0 VDOM Rebuilds!)

    private bool TryToChartLocal(Point clientPos, out Point local)
    {
        if (_chartRef.Current is not { } el)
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

    private int BarIndexAtX(float localX)
    {
        if (_activeBars.Count == 0) return -1;
        float plotW = MathF.Max(1f, _lastSurfaceW - RightAxisWidth);
        double span = Math.Max(1.0, _viewE - _viewS);
        int idx = (int)Math.Floor(_viewS + (localX / plotW) * span);
        return Math.Clamp(idx, 0, _activeBars.Count - 1);
    }

    private void HandleChartPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left || !TryToChartLocal(e.Position, out var local)) return;
        BlockFocusModality.MarkPointer();
        _isPanning = true;
        _panPointerId = e.PointerId;
        _panStartX = local.X;
        _panLastX = local.X;
        _panMoved = false;
        e.PreventDefault();
    }

    private void HandleChartPointerMove(PointerEvent e)
    {
        if (!TryToChartLocal(e.Position, out var local) || _activeBars.Count == 0) return;
        float plotW = MathF.Max(1f, _lastSurfaceW - RightAxisWidth);

        bool dirty = false;

        if (_isPanning && e.PointerId == _panPointerId)
        {
            if (!_panMoved && MathF.Abs(local.X - _panStartX) >= DragSlopPx)
            {
                _panMoved = true;
            }
            if (_panMoved)
            {
                float dx = local.X - _panLastX;
                _panLastX = local.X;
                double span = Math.Max(1.0, _targetE - _targetS);
                double deltaBars = -dx / (plotW / span);
                _targetS += deltaBars;
                _targetE += deltaBars;
                ClampTargets();
                _viewS = _targetS;
                _viewE = _targetE;
                dirty = true;
            }
        }

        if (local.X >= 0f && local.X < plotW && local.Y >= 0f && local.Y <= _lastSurfaceH)
        {
            int nextIdx = BarIndexAtX(local.X);
            if (nextIdx != _hoveredCandleIdx || !_crossY.HasValue || MathF.Abs(_crossY.Value - local.Y) > 0.5f)
            {
                _hoveredCandleIdx = nextIdx;
                _crossY = local.Y;
                dirty = true;
            }
        }
        else if (_hoveredCandleIdx >= 0)
        {
            _hoveredCandleIdx = -1;
            _crossY = null;
            dirty = true;
        }

        if (dirty)
        {
            InvalidateChartPaint();
        }
    }

    private void HandleChartPointerUp(PointerEvent e)
    {
        if (!_isPanning || e.PointerId != _panPointerId) return;
        _isPanning = false;
        _panPointerId = -1;
        if (!_panMoved && TryToChartLocal(e.Position, out var local))
        {
            float plotW = MathF.Max(1f, _lastSurfaceW - RightAxisWidth);
            if (local.X >= 0f && local.X < plotW)
            {
                _hoveredCandleIdx = BarIndexAtX(local.X);
                _crossY = local.Y;
                InvalidateChartPaint();
            }
        }
    }

    private void HandleChartPointerCancel(PointerEvent e)
    {
        if (e.PointerId == _panPointerId)
        {
            _isPanning = false;
            _panPointerId = -1;
        }
    }

    private void HandleChartPointerLeave(PointerEvent _)
    {
        if (_isPanning) return;
        if (_hoveredCandleIdx >= 0 || _crossY.HasValue)
        {
            _hoveredCandleIdx = -1;
            _crossY = null;
            InvalidateChartPaint();
        }
    }

    private void HandleChartWheel(WheelEvent e)
    {
        if (_activeBars.Count == 0 || !TryToChartLocal(e.Position, out var local)) return;
        float plotW = MathF.Max(1f, _lastSurfaceW - RightAxisWidth);
        if (MathF.Abs(e.DeltaX) > MathF.Abs(e.DeltaY) && MathF.Abs(e.DeltaX) > 0.5f)
        {
            double span = Math.Max(1.0, _targetE - _targetS);
            PanChart(e.DeltaX / (plotW / span));
            e.PreventDefault();
            return;
        }
        if (MathF.Abs(e.DeltaY) > 0.5f)
        {
            double anchor = Math.Clamp(local.X / plotW, 0.0, 1.0);
            double factor = Math.Exp(e.DeltaY * 0.0022);
            ZoomChart(factor, anchor);
            e.PreventDefault();
        }
    }

    private void HandleChartKeyDown(KeyEvent e)
    {
        if (_activeBars.Count == 0) return;
        BlockFocusModality.MarkKeyboard();
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;

        switch (e.Key)
        {
            case "ArrowLeft":
                e.PreventDefault();
                StepCrosshair(shift ? -10 : -1);
                break;
            case "ArrowRight":
                e.PreventDefault();
                StepCrosshair(shift ? 10 : 1);
                break;
            case "Home":
                e.PreventDefault();
                StepCrosshair(0, toFirst: true);
                break;
            case "End":
                e.PreventDefault();
                StepCrosshair(0, toLast: true);
                break;
            case "+":
            case "=":
                e.PreventDefault();
                ZoomChart(0.8);
                break;
            case "-":
            case "_":
                e.PreventDefault();
                ZoomChart(1.25);
                break;
            case "0":
                e.PreventDefault();
                ResetChartView();
                break;
            case "Escape":
                if (_hoveredCandleIdx >= 0)
                {
                    e.PreventDefault();
                    SetHoveredCandleImperative(-1);
                }
                break;
        }
    }

    private void HandleChartFocus(FocusEvent _)
    {
        _chartFocused = true;
        if (_hoveredCandleIdx < 0 && _activeBars.Count > 0 && !_isPanning)
        {
            StepCrosshair(0, toLast: true);
        }
        else
        {
            InvalidateChartPaint();
        }
    }

    private void HandleChartBlur(FocusEvent _)
    {
        _chartFocused = false;
        if (_hoveredCandleIdx >= 0 || _crossY.HasValue)
        {
            _hoveredCandleIdx = -1;
            _crossY = null;
        }
        InvalidateChartPaint();
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        InvalidateChartPaint();
    }

    // ----------------------------------------------------------------- Zero-Idle 60Hz Chart Animation Loop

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

    private void OnAnimationTick()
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
        bool reduced = EffectiveMotionLevel == ArcMotionLevel.Reduced;
        double Blend(double tau) => reduced ? 1.0 : 1.0 - Math.Exp(-dt / Math.Max(0.001, tau));

        _viewS += (_targetS - _viewS) * Blend(0.6 * SmoothTauSec);
        _viewE += (_targetE - _viewE) * Blend(0.6 * SmoothTauSec);
        _shownPrice += (_livePrice - _shownPrice) * Blend(1.6 * SmoothTauSec);
        _chartAlpha += (1.0 - _chartAlpha) * Blend(0.9 * SmoothTauSec);

        ComputeTargetYBounds(out double targetLo, out double targetHi, out double targetVMax);
        if (_snapY)
        {
            _lo = targetLo;
            _hi = targetHi;
            _vMax = targetVMax;
            _snapY = false;
        }
        else
        {
            double yb = Blend(SmoothTauSec);
            _lo += (targetLo - _lo) * yb;
            _hi += (targetHi - _hi) * yb;
            _vMax += (targetVMax - _vMax) * yb;
        }

        double ySpan = Math.Max(1e-6, _hi - _lo);
        bool moving = !reduced && (
            Math.Abs(_targetS - _viewS) > 0.002
            || Math.Abs(_targetE - _viewE) > 0.002
            || Math.Abs(_livePrice - _shownPrice) > 0.0008
            || (1.0 - _chartAlpha) > 0.004
            || Math.Abs(targetLo - _lo) > 0.0005 * ySpan
            || Math.Abs(targetHi - _hi) > 0.0005 * ySpan
            || Math.Abs(targetVMax - _vMax) > 0.002 * Math.Max(1.0, targetVMax));

        if (!moving)
        {
            _viewS = _targetS;
            _viewE = _targetE;
            _shownPrice = _livePrice;
            _chartAlpha = 1.0;
            _lo = targetLo;
            _hi = targetHi;
            _vMax = targetVMax;
            _hasLastTickTime = false;
        }

        InvalidateChartPaint();

        if (moving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
    }

    // ----------------------------------------------------------------- Single Retained DrawingSurface Renderer

    private void InvalidateChartPaint()
    {
        _chartPaintVersion++;
        (_chartRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private Size MeasureChartSurface(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 640f;
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight >= 220f ? ctx.AvailableHeight : 440f;
        return new Size(w, h);
    }

    private void PaintChartSurface(DrawingSurfacePaintContext ctx)
    {
        ChartPaintCount++;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 40f || h <= 60f || _activeBars.Count == 0) return;

        bool firstSize = _lastSurfaceW <= 0f;
        _lastSurfaceW = w;
        _lastSurfaceH = h;
        if (firstSize)
        {
            _targetS = Math.Max(0.0, _activeBars.Count - ComputeViewCount());
            _targetE = MaxEnd;
            _viewS = _targetS;
            _viewE = _targetE;
        }

        if (_snapY || _frameSchedule is null)
        {
            ComputeTargetYBounds(out double targetLo, out double targetHi, out double targetVMax);
            _lo = targetLo;
            _hi = targetHi;
            _vMax = targetVMax;
            _snapY = false;
        }

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        EnsureTextEngine(engine);

        var tokens = ArcThemeManager.PeekTokens();
        float ox = bounds.Left;
        float oy = bounds.Top;
        float plotW = MathF.Max(1f, w - RightAxisWidth);
        float plotBottom = h - BottomAxisHeight;
        float volH = Math.Clamp((h - BottomAxisHeight) * 0.15f, 36f, 88f);
        float priceBottom = plotBottom - volH - 14f;
        float priceTop = w < 520f ? 42f : 34f;
        if (priceBottom <= priceTop + 24f)
        {
            priceTop = 24f;
            volH = MathF.Max(20f, (plotBottom - priceTop) * 0.18f);
            priceBottom = plotBottom - volH - 8f;
        }

        double span = Math.Max(1.0, _viewE - _viewS);
        float slotW = (float)(plotW / span);
        int n = _activeBars.Count;
        double ySpan = Math.Max(1e-6, _hi - _lo);

        float XFor(double idx) => ox + (float)((idx - _viewS + 0.5) * slotW);
        float YFor(double price) => oy + priceBottom - (float)((price - _lo) / ySpan) * (priceBottom - priceTop);

        int firstIdx = Math.Clamp((int)Math.Floor(_viewS) - 1, 0, n - 1);
        int lastIdx = Math.Clamp((int)Math.Ceiling(_viewE) + 1, 0, n - 1);

        double CloseAt(int idx) => idx == n - 1 ? _shownPrice : _activeBars[idx].Close;
        double HighAt(int idx) => idx == n - 1 ? Math.Max(_activeBars[idx].High, _shownPrice) : _activeBars[idx].High;
        double LowAt(int idx) => idx == n - 1 ? Math.Min(_activeBars[idx].Low, _shownPrice) : _activeBars[idx].Low;

        // 0. Clear background
        dc.FillRect(bounds, tokens.Surface);

        // 1. Live OHLCV + MA Readout Strip at top (0 VDOM rebuilds!)
        int readoutIdx = _hoveredCandleIdx >= 0 && _hoveredCandleIdx < n ? _hoveredCandleIdx : n - 1;
        DrawReadoutBar(dc, engine, tokens, ox, oy + 4f, plotW, readoutIdx, CloseAt(readoutIdx), HighAt(readoutIdx), LowAt(readoutIdx));

        // 2. Price Gridlines & Right Price Axis
        bool isUp = _shownPrice >= _prevClose;
        float liveY = Math.Clamp(YFor(_shownPrice), oy + priceTop - 8f, oy + priceBottom + 8f);
        float? crossTagY = null;
        if (_hoveredCandleIdx >= 0 && _hoveredCandleIdx < n)
        {
            crossTagY = _crossY.HasValue
                ? Math.Clamp(oy + _crossY.Value, oy + priceTop, oy + plotBottom)
                : Math.Clamp(YFor(CloseAt(_hoveredCandleIdx)), oy + priceTop, oy + plotBottom);
        }

        int desiredTicks = Math.Max(3, (int)Math.Floor((priceBottom - priceTop) / 56f));
        double rawStep = ySpan / Math.Max(1, desiredTicks);
        double mag = Math.Pow(10.0, Math.Floor(Math.Log10(Math.Max(1e-9, rawStep))));
        double frac = rawStep / mag;
        double niceStep = (frac < 1.5 ? 1.0 : frac < 3.0 ? 2.0 : frac < 7.0 ? 5.0 : 10.0) * mag;

        var mutedPaint = new Paint(tokens.TextMuted);
        var secPaint = new Paint(tokens.TextSecondary);
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

        // 2+3+5. Retained DisplayList cache for static gridlines/time ticks/borders + clipped volume/MAs/candlesticks.
        // Crosshair hover scrubbing reuses both DisplayLists with O(1) DrawDisplayList calls (zero candle/grid/MA loops!).
        var chartKey = new ChartBaseCacheKey(
            (int)MathF.Round(w * 10f),
            (int)MathF.Round(h * 10f),
            isDark,
            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_activeBars),
            _activeTicker,
            _rangeCount,
            _viewS,
            _viewE,
            _lo,
            _hi,
            _vMax,
            _shownPrice,
            _chartAlpha,
            _showMa20,
            _showMa50);

        double startTick = Math.Ceiling(_lo / niceStep) * niceStep;

        if (_cachedGridLayer is null || _cachedPlotLayer is null || _chartBaseKey != chartKey)
        {
            float LocalXFor(double idx) => (float)((idx - _viewS + 0.5) * slotW);
            float LocalYFor(double price) => priceBottom - (float)((price - _lo) / ySpan) * (priceBottom - priceTop);

            // 2a. Record Gridlines + Time Axis Ticks + Axis Borders into _cachedGridLayer (batched via DrawLines!)
            _chartCacheDc.Reset(1024);
            Span<LineSegment> gridSegs = stackalloc LineSegment[96];
            int gridSegCount = 0;

            for (double p = startTick; p <= _hi + niceStep * 0.001; p += niceStep)
            {
                float y = MathF.Round(LocalYFor(p)) + 0.5f;
                if (y < priceTop - 6f || y > priceBottom + 4f) continue;
                if (gridSegCount < gridSegs.Length)
                {
                    gridSegs[gridSegCount++] = new LineSegment(new Point(0f, y), new Point(plotW, y));
                }
            }

            // Time Axis Vertical Gridlines & Bottom Ticks (rank 2 boundaries first, then rank 1; zero heap alloc!)
            int stride = 384;
            for (int s = 0; s < s_timeStrides.Length; s++)
            {
                if (s_timeStrides[s] * slotW >= 76f)
                {
                    stride = s_timeStrides[s];
                    break;
                }
            }

            Span<float> placedTickXs = stackalloc float[64];
            int placedTickCount = 0;
            for (int pass = 2; pass >= 1; pass--)
            {
                float minGap = pass == 2 ? 60.8f : 76f;
                for (int i = firstIdx; i <= lastIdx; i++)
                {
                    var bar = _activeBars[i];
                    bool match = pass == 2 ? bar.Rank == 2 : (bar.Rank < 2 && i % stride == 0);
                    if (!match) continue;

                    float tx = LocalXFor(i);
                    if (tx < 24f || tx > plotW - 24f) continue;

                    bool tooClose = false;
                    for (int k = 0; k < placedTickCount; k++)
                    {
                        if (MathF.Abs(placedTickXs[k] - tx) < minGap)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    if (placedTickCount < placedTickXs.Length)
                    {
                        placedTickXs[placedTickCount++] = tx;
                    }
                    float lineX = MathF.Round(tx) + 0.5f;
                    if (gridSegCount < gridSegs.Length)
                    {
                        gridSegs[gridSegCount++] = new LineSegment(new Point(lineX, priceTop - 6f), new Point(lineX, plotBottom));
                    }

                    var tickLayout = GetText(engine, bar.Tick, 11.5f, pass == 2 ? FontWeight.Medium : FontWeight.Normal, 72f, tabular: true);
                    tickLayout.Paint(_chartCacheDc, new Point(tx - tickLayout.Width * 0.5f, plotBottom + 7f), pass == 2 ? secPaint : mutedPaint);
                }
            }

            if (gridSegCount > 0)
            {
                _chartCacheDc.DrawLines(gridSegs[..gridSegCount], tokens.BorderSubtle, s_gridStroke);
            }

            // Axis borders (1 batched DrawLines call)
            Span<LineSegment> axisBorders =
            [
                new LineSegment(new Point(0f, plotBottom + 0.5f), new Point(plotW, plotBottom + 0.5f)),
                new LineSegment(new Point(plotW + 0.5f, priceTop - 6f), new Point(plotW + 0.5f, plotBottom)),
            ];
            _chartCacheDc.DrawLines(axisBorders, tokens.Border, s_gridStroke);
            _cachedGridLayer = _chartCacheDc.Finish();

            // 2b. Record Clipped Plot Area (Volume Histogram + MA20/MA50 + Candlesticks) into _cachedPlotLayer
            _chartCacheDc.Reset(2048);
            _chartCacheDc.Save();
            _chartCacheDc.ClipRect(new Rect(0f, priceTop - 8f, plotW, plotBottom - priceTop + 9f), antiAlias: false);

            float alpha = (float)Math.Clamp(_chartAlpha, 0.0, 1.0);
            float bodyW = MathF.Max(1f, MathF.Min(slotW * 0.66f, 16f));
            Color volUp = ArcColor.WithOpacity(tokens.Success, 0.34 * alpha);
            Color volDown = ArcColor.WithOpacity(tokens.Danger, 0.34 * alpha);
            Color barUp = ArcColor.WithOpacity(tokens.Success, alpha);
            Color barDown = ArcColor.WithOpacity(tokens.Danger, alpha);

            int visCount = Math.Max(0, lastIdx - firstIdx + 1);
            if (_volUpRects.Length < visCount) _volUpRects = new Rect[Math.Max(visCount, _volUpRects.Length * 2)];
            if (_volDownRects.Length < visCount) _volDownRects = new Rect[Math.Max(visCount, _volDownRects.Length * 2)];
            int maxCandleRects = visCount * 2;
            if (_barUpRects.Length < maxCandleRects) _barUpRects = new Rect[Math.Max(maxCandleRects, _barUpRects.Length * 2)];
            if (_barDownRects.Length < maxCandleRects) _barDownRects = new Rect[Math.Max(maxCandleRects, _barDownRects.Length * 2)];

            int volUpCount = 0, volDownCount = 0, barUpCount = 0, barDownCount = 0;
            double safeVMax = Math.Max(1.0, _vMax);
            float volScale = (volH - 4f) / (float)safeVMax;
            float bwVol = MathF.Max(1f, MathF.Round(bodyW));
            int roundedBodyW = Math.Max(2, (int)MathF.Round(bodyW));
            float wickOffset = bodyW > 3f ? 0.5f : 0f;
            bool drawBody = bodyW > 1.5f;
            int halfBodyW = roundedBodyW / 2;

            for (int i = firstIdx; i <= lastIdx; i++)
            {
                var bar = _activeBars[i];
                double o = bar.Open;
                double c = CloseAt(i);
                double hi = HighAt(i);
                double lo = LowAt(i);
                bool upBar = c >= o;

                float xCenter = LocalXFor(i);
                float vh = MathF.Max(1f, (float)bar.Volume * volScale);
                float bx = MathF.Round(xCenter - bodyW * 0.5f);
                var volRect = new Rect(bx, plotBottom - vh, bwVol, vh);
                if (upBar) _volUpRects[volUpCount++] = volRect;
                else _volDownRects[volDownCount++] = volRect;

                float cx = MathF.Round(xCenter);
                float yHi = LocalYFor(hi);
                float yLo = LocalYFor(lo);
                var wickRect = new Rect(cx - wickOffset, yHi, 1f, MathF.Max(1f, yLo - yHi));

                if (upBar)
                {
                    _barUpRects[barUpCount++] = wickRect;
                    if (drawBody)
                    {
                        float yo = LocalYFor(o);
                        float yc = LocalYFor(c);
                        _barUpRects[barUpCount++] = new Rect(cx - halfBodyW, MathF.Min(yo, yc), roundedBodyW, MathF.Max(1.5f, MathF.Abs(yc - yo)));
                    }
                }
                else
                {
                    _barDownRects[barDownCount++] = wickRect;
                    if (drawBody)
                    {
                        float yo = LocalYFor(o);
                        float yc = LocalYFor(c);
                        _barDownRects[barDownCount++] = new Rect(cx - halfBodyW, MathF.Min(yo, yc), roundedBodyW, MathF.Max(1.5f, MathF.Abs(yc - yo)));
                    }
                }
            }

            if (volUpCount > 0) _chartCacheDc.FillRects(_volUpRects.AsSpan(0, volUpCount), volUp);
            if (volDownCount > 0) _chartCacheDc.FillRects(_volDownRects.AsSpan(0, volDownCount), volDown);

            if (_showMa20)
            {
                DrawMovingAverage(_chartCacheDc, _ma20, 20, firstIdx, lastIdx, n, 0f, 0f, slotW, priceTop, priceBottom, ySpan, ArcColor.WithOpacity(tokens.Series1, alpha));
            }
            if (_showMa50)
            {
                DrawMovingAverage(_chartCacheDc, _ma50, 50, firstIdx, lastIdx, n, 0f, 0f, slotW, priceTop, priceBottom, ySpan, ArcColor.WithOpacity(tokens.Series3, alpha));
            }

            if (barUpCount > 0) _chartCacheDc.FillRects(_barUpRects.AsSpan(0, barUpCount), barUp);
            if (barDownCount > 0) _chartCacheDc.FillRects(_barDownRects.AsSpan(0, barDownCount), barDown);

            _chartCacheDc.Restore();
            _cachedPlotLayer = _chartCacheDc.Finish();
            _chartBaseKey = chartKey;
        }

        // Replay cached gridlines + time ticks + axis borders (1 DrawDisplayList op!)
        dc.Save();
        dc.Translate(ox, oy);
        dc.DrawDisplayList(_cachedGridLayer);
        dc.Restore();

        // Dynamic right price-axis labels (skip only those colliding with liveY or crosshair pill)
        for (double p = startTick; p <= _hi + niceStep * 0.001; p += niceStep)
        {
            float y = MathF.Round(YFor(p)) + 0.5f;
            if (y < oy + priceTop - 6f || y > oy + priceBottom + 4f) continue;

            bool collides = MathF.Abs(y - liveY) < 16f || (crossTagY.HasValue && MathF.Abs(y - crossTagY.Value) < 16f);
            if (!collides)
            {
                var lbl = GetText(engine, FormatNumber(p), 11.5f, FontWeight.Normal, RightAxisWidth - 10f, tabular: true);
                lbl.Paint(dc, new Point(ox + plotW + 10f, y - lbl.Height * 0.5f), mutedPaint);
            }
        }

        // 4. Crosshair vertical highlight band (behind candles, above gridlines)
        if (_hoveredCandleIdx >= 0 && _hoveredCandleIdx < n)
        {
            float bandX = XFor(_hoveredCandleIdx) - slotW * 0.5f;
            dc.FillRect(
                new Rect(bandX, oy + priceTop - 6f, MathF.Max(2f, slotW), plotBottom - priceTop + 6f),
                ArcColor.WithOpacity(tokens.Foreground, 0.06));
        }

        // 5. Replay cached clipped plot area: volume + MAs + candlesticks (1 DrawDisplayList op!)
        dc.Save();
        dc.Translate(ox, oy);
        dc.DrawDisplayList(_cachedPlotLayer);
        dc.Restore();

        // 6. Live Price Dashed Rule & Right-Axis Pill Tag
        Color liveColor = isUp ? tokens.Success : tokens.Danger;
        float liveRuleY = MathF.Round(liveY) + 0.5f;
        dc.DrawLine(new Point(ox, liveRuleY), new Point(ox + plotW, liveRuleY), ArcColor.WithOpacity(liveColor, 0.7), s_liveRuleStroke);
        DrawAxisTag(dc, engine, FormatNumber(_shownPrice), ox + plotW + 3f, liveY, RightAxisWidth - 5f, liveColor, tokens.Background);

        // 7. Limit Order Dashed Rule & Left Tag (when Limit order type is active)
        if (string.Equals(_orderType, "limit", StringComparison.Ordinal))
        {
            double limitPx = GetActiveLimitPrice();
            float limitY = Math.Clamp(YFor(limitPx), oy + priceTop - 8f, oy + priceBottom + 8f);
            float limRuleY = MathF.Round(limitY) + 0.5f;
            dc.DrawLine(new Point(ox, limRuleY), new Point(ox + plotW, limRuleY), tokens.Accent, s_limitRuleStroke);

            string limText = "Limit " + FormatNumber(limitPx);
            var limLayout = GetText(engine, limText, 11.5f, FontWeight.Medium, 120f, tabular: true);
            float tagW = limLayout.Width + 14f;
            float tagH = 22f;
            var limRect = new Rect(ox + 8f, limitY - tagH * 0.5f, tagW, tagH);
            dc.FillRoundRect(new RoundRect(limRect, 6f), tokens.AccentSubtle);
            limLayout.Paint(dc, new Point(limRect.Left + 7f, limRect.Top + (tagH - limLayout.Height) * 0.5f), new Paint(tokens.AccentStrong));
        }

        // 8. Crosshair Dashed Lines + Price/Volume Axis Pill + Bottom Date Pill
        if (_hoveredCandleIdx >= 0 && _hoveredCandleIdx < n && crossTagY.HasValue)
        {
            float cx = MathF.Round(XFor(_hoveredCandleIdx)) + 0.5f;
            float cy = MathF.Round(crossTagY.Value) + 0.5f;
            Span<LineSegment> crossSegs = stackalloc LineSegment[2];
            int crossSegCount = 0;
            if (cx >= ox && cx <= ox + plotW)
            {
                crossSegs[crossSegCount++] = new LineSegment(new Point(cx, oy + priceTop - 6f), new Point(cx, oy + plotBottom));
            }
            crossSegs[crossSegCount++] = new LineSegment(new Point(ox, cy), new Point(ox + plotW, cy));
            dc.DrawLines(crossSegs[..crossSegCount], tokens.TextMuted, s_crosshairStroke);

            string crossValText;
            if (crossTagY.Value <= oy + priceBottom + 6f)
            {
                double crossPrice = _lo + ((oy + priceBottom - crossTagY.Value) / MathF.Max(1f, priceBottom - priceTop)) * ySpan;
                crossValText = FormatNumber(crossPrice);
            }
            else
            {
                double crossVol = Math.Max(0.0, (oy + plotBottom - crossTagY.Value) / MathF.Max(1f, volH) * _vMax);
                crossValText = FormatCompactVolume(crossVol);
            }
            DrawAxisTag(dc, engine, crossValText, ox + plotW + 3f, crossTagY.Value, RightAxisWidth - 5f, tokens.Foreground, tokens.Background);

            string timeLabel = _activeBars[_hoveredCandleIdx].Label;
            var timeLayout = GetText(engine, timeLabel, 11.5f, FontWeight.Medium, 140f, tabular: true);
            float tW = timeLayout.Width + 16f;
            float tH = 22f;
            float tX = Math.Clamp(cx - tW * 0.5f, ox + 4f, ox + plotW - tW - 4f);
            var tRect = new Rect(tX, oy + plotBottom + 3f, tW, tH);
            dc.FillRoundRect(new RoundRect(tRect, 6f), tokens.Foreground);
            timeLayout.Paint(dc, new Point(tRect.Left + 8f, tRect.Top + (tH - timeLayout.Height) * 0.5f), new Paint(tokens.Background));
        }

        // 9. Keyboard focus ring
        if (_chartFocused && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(ox + 1f, oy + 1f, w - 2f, h - 2f), 8f), tokens.FocusRing, s_focusStroke);
        }
    }

    private void DrawMovingAverage(
        DrawingContext dc,
        double[] values,
        int period,
        int firstIdx,
        int lastIdx,
        int n,
        float ox,
        float oy,
        float slotW,
        float priceTop,
        float priceBottom,
        double ySpan,
        Color color)
    {
        if (values.Length < n) return;
        int maxPts = Math.Max(0, lastIdx - firstIdx + 1);
        if (_maPointsBuf.Length < maxPts)
        {
            _maPointsBuf = new Point[Math.Max(maxPts, _maPointsBuf.Length * 2)];
        }

        float yHeight = priceBottom - priceTop;
        int segPoints = 0;
        for (int i = firstIdx; i <= lastIdx; i++)
        {
            double v = values[i];
            if (double.IsNaN(v))
            {
                if (segPoints >= 2)
                {
                    dc.DrawPolyline(_maPointsBuf.AsSpan(0, segPoints), color, s_maStroke);
                }
                segPoints = 0;
                continue;
            }
            if (i == n - 1)
            {
                v += (_shownPrice - _activeBars[i].Close) / period;
            }
            float px = ox + (float)((i - _viewS + 0.5) * slotW);
            float py = oy + priceBottom - (float)((v - _lo) / ySpan) * yHeight;
            _maPointsBuf[segPoints++] = new Point(px, py);
        }
        if (segPoints >= 2)
        {
            dc.DrawPolyline(_maPointsBuf.AsSpan(0, segPoints), color, s_maStroke);
        }
    }

    private void DrawAxisTag(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float left,
        float centerY,
        float width,
        Color bg,
        Color fg)
    {
        float h = 22f;
        var rect = new Rect(left, centerY - h * 0.5f, width, h);
        dc.FillRoundRect(new RoundRect(rect, 6f), bg);
        var layout = GetText(engine, text, 11.5f, FontWeight.Medium, width - 8f, tabular: true);
        layout.Paint(dc, new Point(rect.Left + 6f, rect.Top + (h - layout.Height) * 0.5f), new Paint(fg));
    }

    private void DrawReadoutBar(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        float left,
        float top,
        float maxW,
        int idx,
        double close,
        double high,
        double low)
    {
        var bar = _activeBars[idx];
        double refClose = idx > 0 ? _activeBars[idx - 1].Close : bar.Open;
        double pct = refClose > 0 ? (close - refClose) / refClose * 100.0 : 0.0;

        float x = left;
        var fgPaint = new Paint(tokens.Foreground);
        var secPaint = new Paint(tokens.TextSecondary);
        var mutedPaint = new Paint(tokens.TextMuted);
        var deltaPaint = new Paint(pct >= 0 ? tokens.Success : tokens.Danger);

        void Emit(string text, Paint paint, FontWeight weight, float gap)
        {
            if (x > left + maxW - 24f) return;
            var layout = GetText(engine, text, 11.5f, weight, 160f, tabular: true);
            if (x + layout.Width > left + maxW) return;
            layout.Paint(dc, new Point(x, top), paint);
            x += layout.Width + gap;
        }

        Emit(bar.Label, fgPaint, FontWeight.Medium, 12f);
        Emit("O", mutedPaint, FontWeight.Normal, 3f);
        Emit(FormatNumber(bar.Open), secPaint, FontWeight.Normal, 9f);
        Emit("H", mutedPaint, FontWeight.Normal, 3f);
        Emit(FormatNumber(high), secPaint, FontWeight.Normal, 9f);
        Emit("L", mutedPaint, FontWeight.Normal, 3f);
        Emit(FormatNumber(low), secPaint, FontWeight.Normal, 9f);
        Emit("C", mutedPaint, FontWeight.Normal, 3f);
        Emit(FormatNumber(close), secPaint, FontWeight.Normal, 8f);
        Emit(FormatSignedPercent(pct), deltaPaint, FontWeight.Medium, 12f);
        Emit("Vol", mutedPaint, FontWeight.Normal, 3f);
        Emit(FormatCompactVolume(bar.Volume), secPaint, FontWeight.Normal, 12f);

        if (_showMa20 && idx < _ma20.Length && !double.IsNaN(_ma20[idx]))
        {
            double v = idx == _activeBars.Count - 1 ? _ma20[idx] + (_shownPrice - bar.Close) / 20.0 : _ma20[idx];
            Emit("MA 20", new Paint(tokens.Series1), FontWeight.Normal, 4f);
            Emit(FormatNumber(v), secPaint, FontWeight.Normal, 10f);
        }
        if (_showMa50 && idx < _ma50.Length && !double.IsNaN(_ma50[idx]))
        {
            double v = idx == _activeBars.Count - 1 ? _ma50[idx] + (_shownPrice - bar.Close) / 50.0 : _ma50[idx];
            Emit("MA 50", new Paint(tokens.Series3), FontWeight.Normal, 4f);
            Emit(FormatNumber(v), secPaint, FontWeight.Normal, 4f);
        }
    }

    // ----------------------------------------------------------------- Chart Data & Math Helpers

    private double MaxEnd => _activeBars.Count + 3.0;

    private int ComputeViewCount()
    {
        float plotW = MathF.Max(120f, _lastSurfaceW - RightAxisWidth);
        return Math.Min(_rangeCount, Math.Max(12, (int)Math.Floor(plotW / 5f)));
    }

    private void ClampTargets()
    {
        double maxEnd = MaxEnd;
        double span = Math.Clamp(_targetE - _targetS, Math.Min(12.0, maxEnd), maxEnd);
        double s = _targetS;
        if (s < 0.0) s = 0.0;
        if (s + span > maxEnd) s = maxEnd - span;
        _targetS = s;
        _targetE = s + span;
    }

    private double AnchorFor(int idx)
        => Math.Clamp((idx + 0.5 - _targetS) / Math.Max(1.0, _targetE - _targetS), 0.0, 1.0);

    private void ComputeTargetYBounds(out double targetLo, out double targetHi, out double targetVMax)
    {
        int n = _activeBars.Count;
        int s = Math.Clamp((int)Math.Floor(_viewS), 0, n - 1);
        int e = Math.Clamp((int)Math.Ceiling(_viewE), 0, n - 1);
        double lo = double.PositiveInfinity;
        double hi = double.NegativeInfinity;
        double vmax = 1.0;

        for (int i = s; i <= e; i++)
        {
            var bar = _activeBars[i];
            bool isLast = i == n - 1;
            double barLo = isLast ? Math.Min(bar.Low, _shownPrice) : bar.Low;
            double barHi = isLast ? Math.Max(bar.High, _shownPrice) : bar.High;
            if (barLo < lo) lo = barLo;
            if (barHi > hi) hi = barHi;
            if (bar.Volume > vmax) vmax = bar.Volume;
        }
        if (!double.IsFinite(lo) || !double.IsFinite(hi))
        {
            lo = 0.0;
            hi = 1.0;
        }
        double pad = Math.Max((hi - lo) * 0.08, hi * 0.002);
        targetLo = lo - pad;
        targetHi = hi + pad;
        targetVMax = vmax;
    }

    private void LoadActiveSeries(bool animateFade)
    {
        var sym = GetActiveSymbol();
        var range = FindRange(_activeRangeId);
        _activeBars = GetOrGenerateSeries(sym, range);
        _rangeCount = range.Count;
        _livePrice = GetPrice(sym.Ticker);
        _shownPrice = _livePrice;
        _prevClose = sym.PrevClose;
        RecomputeMovingAverages();

        _targetS = Math.Max(0.0, _activeBars.Count - ComputeViewCount());
        _targetE = MaxEnd;
        _viewS = _targetS;
        _viewE = _targetE;
        _snapY = true;
        _hoveredCandleIdx = -1;
        _crossY = null;

        if (animateFade && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _chartAlpha = 0.25;
            EnsureLoop();
        }
        else
        {
            _chartAlpha = 1.0;
        }

        InvalidateChartPaint();
    }

    private void RecomputeMovingAverages()
    {
        ComputeSmaInto(_activeBars, 20, ref _ma20);
        ComputeSmaInto(_activeBars, 50, ref _ma50);
    }

    private static void ComputeSmaInto(List<ChartBar> bars, int period, ref double[] arr)
    {
        if (arr.Length != bars.Count)
        {
            arr = new double[bars.Count];
        }
        double sum = 0.0;
        for (int i = 0; i < bars.Count; i++)
        {
            sum += bars[i].Close;
            if (i >= period) sum -= bars[i - period].Close;
            arr[i] = i >= period - 1 ? sum / period : double.NaN;
        }
    }

    /// <summary>
    /// Deterministic seeded OHLC bar generator ported 1:1 from official <c>official_market-terminal_77736.js</c> (<c>e2</c>).
    /// </summary>
    private List<ChartBar> GetOrGenerateSeries(MarketSymbol sym, MarketRangeSpec range)
    {
        string key = SeriesKey(sym.Ticker, range.Id);
        if (_seriesCache.TryGetValue(key, out var cached)) return cached;

        int total = range.Count + range.Warm;
        var slots = new List<(DateOnly Day, int Minute)>(total);
        DateOnly cursorDay = s_referenceDate;

        if (range.Minutes == 0)
        {
            while (slots.Count < total)
            {
                slots.Add((cursorDay, 0));
                cursorDay = PrevTradingDay(cursorDay);
            }
        }
        else
        {
            int minute = 570 + (275 / range.Minutes) * range.Minutes;
            while (slots.Count < total)
            {
                slots.Add((cursorDay, minute));
                minute -= range.Minutes;
                if (minute < 570)
                {
                    cursorDay = PrevTradingDay(cursorDay);
                    minute = 960 - range.Minutes;
                }
            }
        }
        slots.Reverse();

        uint state = Fnv1a(sym.Ticker + ":" + range.Id);
        double NextRand()
        {
            state = unchecked(state + 0x6D2B79F5u);
            uint t = unchecked((state ^ (state >> 15)) * (1u | state));
            uint x = unchecked((t + unchecked((t ^ (t >> 7)) * (61u | t))) ^ t);
            return (x ^ (x >> 14)) / 4294967296.0;
        }

        double NextGaussian()
        {
            double u1 = Math.Max(1e-9, NextRand());
            double u2 = NextRand();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        double barsPerDay = range.Minutes > 0 ? 390.0 / range.Minutes : 1.0;
        double sigma = sym.Volatility / Math.Sqrt(barsPerDay);
        var isToday = new bool[total];
        int todayStart = -1;
        for (int i = 0; i < total; i++)
        {
            bool t = slots[i].Day == s_referenceDate;
            isToday[i] = t;
            if (t && todayStart < 0) todayStart = i;
        }
        if (todayStart < 0) todayStart = total - 1;

        var closes = new double[total];
        int todayLen = total - todayStart;
        var walk = new double[todayLen + 1];
        for (int i = 1; i <= todayLen; i++)
        {
            walk[i] = walk[i - 1] + NextGaussian();
        }
        double logReturn = Math.Log(sym.Price / sym.PrevClose);
        for (int i = 1; i <= todayLen; i++)
        {
            double bridge = walk[i] - (double)i / todayLen * walk[todayLen];
            closes[todayStart + i - 1] = sym.PrevClose * Math.Exp((double)i / todayLen * logReturn + bridge * sigma * 0.9);
        }

        double phase = 10.0 * NextRand();
        double backPrice = sym.PrevClose;
        for (int i = todayStart - 1; i >= 0; i--)
        {
            closes[i] = backPrice;
            double drift = 0.32 * Math.Sin(i / 19.0 + phase) + 0.18 * Math.Sin(i / 7.3 + 2.0 * phase);
            backPrice /= Math.Exp(sigma * (NextGaussian() + 0.6 * drift));
        }

        var bars = new List<ChartBar>(total);
        for (int i = 0; i < total; i++)
        {
            var (day, min) = slots[i];
            double c = closes[i];
            bool dayBoundary = i == 0 || slots[i - 1].Day != day;
            double prevC = i == 0 ? c / Math.Exp(sigma * NextGaussian()) : closes[i - 1];
            double gap = (range.Minutes > 0 && !dayBoundary) ? 0.0 : sigma * (range.Minutes > 0 ? 1.6 : 0.35) * NextGaussian();
            double o = i == todayStart ? sym.PrevClose * Math.Exp(0.5 * gap) : prevC * Math.Exp(gap);
            double wickScale = 0.55 * sigma;
            double hi = Math.Max(o, c) * Math.Exp(Math.Abs(NextGaussian()) * wickScale);
            double lo = Math.Min(o, c) * Math.Exp(-Math.Abs(NextGaussian()) * wickScale);
            double moveRatio = Math.Abs(Math.Log(Math.Max(1e-6, c / Math.Max(1e-6, o)))) / Math.Max(1e-6, sigma);

            double intradayShape = 1.0;
            if (range.Minutes > 0)
            {
                double frac = (min - 570.0) / 390.0;
                intradayShape = 0.62 + 1.5 * Math.Pow(frac - 0.5, 2.0) * 4.0 * (frac < 0.5 ? 1.25 : 0.9);
            }
            double vol = Math.Round(sym.AvgVolume / barsPerDay * intradayShape * Math.Exp(0.28 * NextGaussian()) * (0.75 + 0.25 * moveRatio));

            string dayLabel = s_months[day.Month - 1] + " " + day.Day.ToString(CultureInfo.InvariantCulture);
            bool monthBoundary = i == 0 || slots[i - 1].Day.Month != day.Month;
            string label = range.Minutes > 0
                ? dayLabel + ", " + FormatClock(min)
                : dayLabel + ", " + day.Year.ToString(CultureInfo.InvariantCulture);
            string tick = range.Minutes > 0
                ? (dayBoundary ? dayLabel : FormatClock(min))
                : (monthBoundary ? (day.Month == 1 ? day.Year.ToString(CultureInfo.InvariantCulture) : s_months[day.Month - 1]) : dayLabel);
            int rank = range.Minutes > 0
                ? (dayBoundary ? 2 : (min % 60 == 0 ? 1 : 0))
                : (monthBoundary ? 2 : 1);

            bars.Add(new ChartBar(Round2(o), Round2(hi), Round2(lo), Round2(c), vol, label, tick, rank, isToday[i]));
        }

        // Aggregate 1D today bars into multi-day ranges so Open/High/Low/Volume match across timeframes
        if (!string.Equals(range.Id, "1D", StringComparison.Ordinal))
        {
            var intraday = GetOrGenerateSeries(sym, FindRange("1D"));
            var today1D = new List<ChartBar>();
            for (int i = 0; i < intraday.Count; i++)
                if (intraday[i].IsToday) today1D.Add(intraday[i]);
            if (today1D.Count > 0)
            {
                var todayTarget = new List<ChartBar>();
                for (int i = 0; i < bars.Count; i++)
                    if (bars[i].IsToday) todayTarget.Add(bars[i]);
                int step = range.Minutes > 0 ? range.Minutes / 5 : today1D.Count;
                for (int i = 0; i < todayTarget.Count; i++)
                {
                    int from = i * step;
                    int take = Math.Min(step, today1D.Count - from);
                    if (take <= 0) continue;
                    double o = today1D[from].Open;
                    double c = today1D[from + take - 1].Close;
                    double hi = double.NegativeInfinity;
                    double lo = double.PositiveInfinity;
                    double v = 0;
                    for (int j = from; j < from + take; j++)
                    {
                        if (today1D[j].High > hi) hi = today1D[j].High;
                        if (today1D[j].Low < lo) lo = today1D[j].Low;
                        v += today1D[j].Volume;
                    }
                    todayTarget[i].Open = o;
                    todayTarget[i].Close = c;
                    todayTarget[i].High = hi;
                    todayTarget[i].Low = lo;
                    todayTarget[i].Volume = v;
                }
            }
        }

        _seriesCache[key] = bars;
        return bars;
    }

    private static DateOnly PrevTradingDay(DateOnly d)
    {
        do
        {
            d = d.AddDays(-1);
        }
        while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
            || s_marketHolidays.Contains(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        return d;
    }

    private static uint Fnv1a(string text)
    {
        uint hash = 0x811C9DC5u;
        for (int i = 0; i < text.Length; i++)
        {
            hash ^= text[i];
            hash = unchecked(hash * 0x01000193u);
        }
        return hash;
    }

    // ----------------------------------------------------------------- Account & Portfolio Computation Helpers

    private MarketSymbol GetActiveSymbol()
        => _symbolMap.TryGetValue(_activeTicker, out var s) ? s : _symbols[0];

    private double GetPrice(string ticker)
        => _prices.TryGetValue(ticker, out double p) ? p : (_symbolMap.TryGetValue(ticker, out var s) ? s.Price : 0.0);

    private MutableAccount GetActiveAccount()
    {
        for (int i = 0; i < _accounts.Count; i++)
            if (string.Equals(_accounts[i].Id, _activeAccountId, StringComparison.Ordinal)) return _accounts[i];
        return _accounts[0];
    }

    private MutableWatchlist GetActiveWatchlist()
    {
        for (int i = 0; i < _watchlists.Count; i++)
            if (string.Equals(_watchlists[i].Id, _activeWatchlistId, StringComparison.Ordinal)) return _watchlists[i];
        return _watchlists[0];
    }

    private double DefaultLimitPrice(string ticker, string side)
        => Round2(GetPrice(ticker) * (string.Equals(side, "buy", StringComparison.Ordinal) ? 0.99 : 1.01));

    private double GetActiveLimitPrice()
        => _limitPrices.TryGetValue(_activeTicker, out double p) ? p : DefaultLimitPrice(_activeTicker, _orderSide);

    private static MarketRangeSpec FindRange(string id)
    {
        for (int i = 0; i < TimeRanges.Count; i++)
        {
            if (string.Equals(TimeRanges[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return TimeRanges[i];
            }
        }
        return TimeRanges[3]; // 6M default
    }

    private static string NormalizePage(string? page) => page?.ToLowerInvariant() switch
    {
        "positions" => "positions",
        "orders" => "orders",
        "activity" => "activity",
        _ => "trade",
    };

    private static string PageTitle(string page) => page switch
    {
        "positions" => "Positions",
        "orders" => "Orders",
        "activity" => "Activity",
        _ => "Trade",
    };

    private static int CountWorkingOrders(MutableAccount acc)
    {
        int count = 0;
        for (int i = 0; i < acc.Orders.Count; i++)
        {
            if (string.Equals(acc.Orders[i].Status, "working", StringComparison.Ordinal)) count++;
        }
        return count;
    }

    private static void ApplyFillToAccount(MutableAccount acc, MarketAccountOrder order)
    {
        bool isBuy = string.Equals(order.Side, "buy", StringComparison.Ordinal);
        acc.Holdings.TryGetValue(order.Ticker, out var existing);
        int curShares = existing?.Shares ?? 0;
        double curCost = existing?.Cost ?? order.Price;
        int nextShares = curShares + (isBuy ? order.Shares : -order.Shares);
        double nextCost = isBuy
            ? (curShares * curCost + order.Shares * order.Price) / Math.Max(1, nextShares)
            : curCost;

        if (nextShares > 0)
        {
            acc.Holdings[order.Ticker] = new MutableHolding(nextShares, Round2(nextCost));
        }
        else
        {
            acc.Holdings.Remove(order.Ticker);
        }

        double cashDelta = (isBuy ? -1.0 : 1.0) * order.Shares * order.Price;
        acc.BuyingPower = Round2(acc.BuyingPower + cashDelta);
        acc.Activity.Insert(0, new MarketActivityItem(
            "a-" + order.Id,
            "trade",
            (isBuy ? "Bought " : "Sold ") + order.Shares.ToString(CultureInfo.InvariantCulture) + " " + order.Ticker,
            (string.Equals(order.Type, "limit", StringComparison.Ordinal) ? "Limit" : "Market") + " order at " + FormatCurrency(order.Price),
            Round2(cashDelta),
            TodayLabel));
    }

    private string? GetTicketProblem(MutableAccount acc, string ticker, double marketPx, double execPx)
    {
        int held = acc.Holdings.TryGetValue(ticker, out var h) ? h.Shares : 0;
        double est = _orderShares * execPx;
        if (_orderShares < 1) return "Enter at least one share.";
        if (string.Equals(_orderSide, "buy", StringComparison.Ordinal) && est > acc.BuyingPower)
        {
            return "This needs " + FormatCurrency(est) + ". You have " + FormatCurrency(acc.BuyingPower) + " to spend.";
        }
        if (string.Equals(_orderSide, "sell", StringComparison.Ordinal) && _orderShares > held)
        {
            return held > 0
                ? "You hold " + held.ToString(CultureInfo.InvariantCulture) + " " + ticker + " shares."
                : "You hold no " + ticker + " shares.";
        }
        return null;
    }

    private List<MarketPositionRow> ComputePositions(MutableAccount acc, bool sorted)
    {
        var list = new List<MarketPositionRow>(acc.Holdings.Count);
        double totalHoldingsVal = 0.0;
        foreach (var kv in acc.Holdings)
        {
            if (kv.Value.Shares <= 0 || !_symbolMap.TryGetValue(kv.Key, out var sym)) continue;
            double px = GetPrice(sym.Ticker);
            double val = px * kv.Value.Shares;
            totalHoldingsVal += val;
            double day = (px - sym.PrevClose) * kv.Value.Shares;
            double dayPct = sym.PrevClose > 0 ? (px / sym.PrevClose - 1.0) * 100.0 : 0.0;
            double gain = (px - kv.Value.Cost) * kv.Value.Shares;
            double gainPct = kv.Value.Cost > 0 ? (px / kv.Value.Cost - 1.0) * 100.0 : 0.0;
            list.Add(new MarketPositionRow(sym, kv.Value.Shares, kv.Value.Cost, px, val, day, dayPct, gain, gainPct, 0.0));
        }

        double denom = Math.Max(0.01, totalHoldingsVal + acc.BuyingPower);
        for (int i = 0; i < list.Count; i++)
        {
            list[i] = list[i] with { Share = list[i].Value / denom };
        }

        if (sorted)
        {
            list.Sort((a, b) =>
            {
                int cmp = _positionSortKey switch
                {
                    "symbol" => string.Compare(a.Symbol.Ticker, b.Symbol.Ticker, StringComparison.Ordinal),
                    "day" => a.Day.CompareTo(b.Day),
                    "gain" => a.Gain.CompareTo(b.Gain),
                    _ => a.Value.CompareTo(b.Value),
                };
                return cmp * _positionSortDir;
            });
        }
        return list;
    }

    // ----------------------------------------------------------------- TextLayout Cache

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
        bool tabular)
    {
        int widthBucket = Math.Max(16, (int)MathF.Ceiling(maxWidth / 4f) * 4);
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight, widthBucket, tabular);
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
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    private static void Bump(State<int> state) => state.Value = state.Peek() + 1;
    private void Announce(string msg) => _announcementState.Value = msg;
    private static string SeriesKey(string ticker, string rangeId) => ticker + ":" + rangeId;
    private static double Round2(double value) => Math.Round(value * 100.0) / 100.0;

    // ----------------------------------------------------------------- InvariantCulture Formatters

    public static string FormatNumber(double value)
        => value.ToString("#,##0.00", CultureInfo.InvariantCulture);

    public static string FormatCurrency(double value)
        => "$" + Math.Abs(value).ToString("#,##0.00", CultureInfo.InvariantCulture);

    public static string FormatSignedNumber(double value)
        => (value >= 0 ? "+" : "\u2212") + Math.Abs(value).ToString("#,##0.00", CultureInfo.InvariantCulture);

    public static string FormatSignedCurrency(double value)
        => (value >= 0 ? "+" : "\u2212") + "$" + Math.Abs(value).ToString("#,##0.00", CultureInfo.InvariantCulture);

    public static string FormatSignedPercent(double value)
        => (value >= 0 ? "+" : "\u2212") + Math.Abs(value).ToString("0.00", CultureInfo.InvariantCulture) + "%";

    public static string FormatCompactVolume(double value)
    {
        if (value >= 1e9) return (value / 1e9).ToString("0.00", CultureInfo.InvariantCulture) + "B";
        if (value >= 1e6) return (value / 1e6).ToString(value >= 1e8 ? "0" : "0.0", CultureInfo.InvariantCulture) + "M";
        if (value >= 1e3) return (value / 1e3).ToString("0", CultureInfo.InvariantCulture) + "K";
        return Math.Round(value).ToString("0", CultureInfo.InvariantCulture);
    }

    public static string FormatMarketCap(double value)
    {
        if (value >= 1e12) return (value / 1e12).ToString("0.00", CultureInfo.InvariantCulture) + "T";
        if (value >= 1e9) return (value / 1e9).ToString("0.0", CultureInfo.InvariantCulture) + "B";
        return (value / 1e6).ToString("0", CultureInfo.InvariantCulture) + "M";
    }

    private static string FormatClock(int minutes)
        => string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", minutes / 60, minutes % 60);

    // ----------------------------------------------------------------- Official Vector Brand Marks & Custom Icons

    private static readonly ConcurrentDictionary<string, SvgDocument> s_svgCache = new(StringComparer.Ordinal);

    private static readonly SvgDocument s_iconCandlestick = ParseStrokeIcon(
        "candlestick",
        "<path d=\"M9 5v4\"/><rect width=\"4\" height=\"6\" x=\"7\" y=\"9\" rx=\"1\"/><path d=\"M9 15v2\"/><path d=\"M17 3v2\"/><rect width=\"4\" height=\"8\" x=\"15\" y=\"5\" rx=\"1\"/><path d=\"M17 13v3\"/><path d=\"M3 3v16a2 2 0 0 0 2 2h16\"/>");

    private static readonly SvgDocument s_iconWallet = ParseStrokeIcon(
        "wallet",
        "<path d=\"M19 7V4a1 1 0 0 0-1-1H5a2 2 0 0 0 0 4h15a1 1 0 0 1 1 1v4h-3a2 2 0 0 0 0 4h3a1 1 0 0 0 1-1v-2a1 1 0 0 0-1-1\"/><path d=\"M3 5v14a2 2 0 0 0 2 2h15a1 1 0 0 0 1-1v-4\"/>");

    private static readonly SvgDocument s_iconRadio = ParseStrokeIcon(
        "radio",
        "<path d=\"M16.247 7.761a6 6 0 0 1 0 8.478\"/><path d=\"M19.075 4.933a10 10 0 0 1 0 14.134\"/><path d=\"M4.925 19.067a10 10 0 0 1 0-14.134\"/><path d=\"M7.753 16.239a6 6 0 0 1 0-8.478\"/><circle cx=\"12\" cy=\"12\" r=\"2\"/>");

    private static readonly SvgDocument s_iconArrowDownRight = ParseStrokeIcon(
        "arrow-down-right",
        "<path d=\"m7 7 10 10\"/><path d=\"M17 7v10H7\"/>");

    private static readonly SvgDocument s_iconStarFilled = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"currentColor\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M11.525 2.295a.53.53 0 0 1 .95 0l2.31 4.679a2.123 2.123 0 0 0 1.595 1.16l5.166.756a.53.53 0 0 1 .294.904l-3.736 3.638a2.123 2.123 0 0 0-.611 1.878l.882 5.14a.53.53 0 0 1-.771.56l-4.618-2.428a2.122 2.122 0 0 0-1.973 0L6.396 21.01a.53.53 0 0 1-.77-.56l.881-5.139a2.122 2.122 0 0 0-.611-1.879L2.16 9.795a.53.53 0 0 1 .294-.906l5.165-.755a2.122 2.122 0 0 0 1.597-1.16z\"/></svg>");

    private static SvgDocument ParseStrokeIcon(string key, string inner)
        => s_svgCache.GetOrAdd("icon:" + key, _ => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            inner + "</svg>"));

    private static Node BuildBrandMark(string ticker, int sizePx)
    {
        var doc = s_svgCache.GetOrAdd("brand:" + ticker, static t => CreateBrandSvg(t));
        string sizeStyle = $"width: {sizePx.ToString(CultureInfo.InvariantCulture)}px; height: {sizePx.ToString(CultureInfo.InvariantCulture)}px;";
        var svg = new AwAUI.UI.Svg(doc)
        {
            Class = "block shrink-0 pointer-events-none",
            Style = sizeStyle,
        };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    private static SvgDocument CreateBrandSvg(string ticker)
    {
        if (string.Equals(ticker, "MSFT", StringComparison.Ordinal))
        {
            return SvgDocument.Parse(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\">" +
                "<rect x=\"1\" y=\"1\" width=\"10.5\" height=\"10.5\" fill=\"#F25022\"/>" +
                "<rect x=\"12.5\" y=\"1\" width=\"10.5\" height=\"10.5\" fill=\"#7FBA00\"/>" +
                "<rect x=\"1\" y=\"12.5\" width=\"10.5\" height=\"10.5\" fill=\"#00A4EF\"/>" +
                "<rect x=\"12.5\" y=\"12.5\" width=\"10.5\" height=\"10.5\" fill=\"#FFB900\"/></svg>");
        }
        if (string.Equals(ticker, "COIN", StringComparison.Ordinal))
        {
            return SvgDocument.Parse(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\">" +
                "<path fill=\"#0052FF\" fill-rule=\"evenodd\" d=\"M12 0a12 12 0 1 1 0 24 12 12 0 0 1 0-24Zm0 4.5a7.5 7.5 0 1 0 7.39 8.75h-4.62a3.2 3.2 0 1 1 0-2.5h4.62A7.5 7.5 0 0 0 12 4.5Z\"/></svg>");
        }

        (string d, string fill) = ticker switch
        {
            "NVDA" => ("M8.948 8.798v-1.43a6.7 6.7 0 0 1 .424-.018c3.922-.124 6.493 3.374 6.493 3.374s-2.774 3.851-5.75 3.851c-.398 0-.787-.062-1.158-.185v-4.346c1.528.185 1.837.857 2.747 2.385l2.04-1.714s-1.492-1.952-4-1.952a6.016 6.016 0 0 0-.796.035m0-4.735v2.138l.424-.027c5.45-.185 9.01 4.47 9.01 4.47s-4.08 4.964-8.33 4.964c-.37 0-.733-.035-1.095-.097v1.325c.3.035.61.062.91.062 3.957 0 6.82-2.023 9.593-4.408.459.371 2.34 1.263 2.73 1.652-2.633 2.208-8.772 3.984-12.253 3.984-.335 0-.653-.018-.971-.053v1.864H24V4.063zm0 10.326v1.131c-3.657-.654-4.673-4.46-4.673-4.46s1.758-1.944 4.673-2.262v1.237H8.94c-1.528-.186-2.73 1.245-2.73 1.245s.68 2.412 2.739 3.11M2.456 10.9s2.164-3.197 6.5-3.533V6.201C4.153 6.59 0 10.653 0 10.653s2.35 6.802 8.948 7.42v-1.237c-4.84-.6-6.492-5.936-6.492-5.936z", "#76B900"),
            "AAPL" => ("M12.152 6.896c-.948 0-2.415-1.078-3.96-1.04-2.04.027-3.91 1.183-4.961 3.014-2.117 3.675-.546 9.103 1.519 12.09 1.013 1.454 2.208 3.09 3.792 3.039 1.52-.065 2.09-.987 3.935-.987 1.831 0 2.35.987 3.96.948 1.637-.026 2.676-1.48 3.676-2.948 1.156-1.688 1.636-3.325 1.662-3.415-.039-.013-3.182-1.221-3.22-4.857-.026-3.04 2.48-4.494 2.597-4.559-1.429-2.09-3.623-2.324-4.39-2.376-2-.156-3.675 1.09-4.61 1.09zM15.53 3.83c.843-1.012 1.4-2.427 1.245-3.83-1.207.052-2.662.805-3.532 1.818-.78.896-1.454 2.338-1.273 3.714 1.338.104 2.715-.688 3.559-1.701", "currentColor"),
            "TSLA" => ("M12 5.362l2.475-3.026s4.245.09 8.471 2.054c-1.082 1.636-3.231 2.438-3.231 2.438-.146-1.439-1.154-1.79-4.354-1.79L12 24 8.619 5.034c-3.18 0-4.188.354-4.335 1.792 0 0-2.146-.795-3.229-2.43C5.28 2.431 9.525 2.34 9.525 2.34L12 5.362l-.004.002H12v-.002zm0-3.899c3.415-.03 7.326.528 11.328 2.28.535-.968.672-1.395.672-1.395C19.625.612 15.528.015 12 0 8.472.015 4.375.61 0 2.349c0 0 .195.525.672 1.396C4.674 1.989 8.585 1.435 12 1.46v.003z", "#CC0000"),
            "AMZN" => ("M.045 18.02c.072-.116.187-.124.348-.022 3.636 2.11 7.594 3.166 11.87 3.166 2.852 0 5.668-.533 8.447-1.595l.315-.14c.138-.06.234-.1.293-.13.226-.088.39-.046.525.13.12.174.09.336-.12.48-.256.19-.6.41-1.006.654-1.244.743-2.64 1.316-4.185 1.726a17.617 17.617 0 01-10.951-.577 17.88 17.88 0 01-5.43-3.35c-.1-.074-.151-.15-.151-.22 0-.047.021-.09.051-.13zm6.565-6.218c0-1.005.247-1.863.743-2.577.495-.71 1.17-1.25 2.04-1.615.796-.335 1.756-.575 2.912-.72.39-.046 1.033-.103 1.92-.174v-.37c0-.93-.105-1.558-.3-1.875-.302-.43-.78-.65-1.44-.65h-.182c-.48.046-.896.196-1.246.46-.35.27-.575.63-.675 1.096-.06.3-.206.465-.435.51l-2.52-.315c-.248-.06-.372-.18-.372-.39 0-.046.007-.09.022-.15.247-1.29.855-2.25 1.82-2.88.976-.616 2.1-.975 3.39-1.05h.54c1.65 0 2.957.434 3.888 1.29.135.15.27.3.405.48.12.165.224.314.283.45.075.134.15.33.195.57.06.254.105.42.135.51.03.104.062.3.076.615.01.313.02.493.02.553v5.28c0 .376.06.72.165 1.036.105.313.21.54.315.674l.51.674c.09.136.136.256.136.36 0 .12-.06.226-.18.314-1.2 1.05-1.86 1.62-1.963 1.71-.165.135-.375.15-.63.045a6.062 6.062 0 01-.526-.496l-.31-.347a9.391 9.391 0 01-.317-.42l-.3-.435c-.81.886-1.603 1.44-2.4 1.665-.494.15-1.093.227-1.83.227-1.11 0-2.04-.343-2.76-1.034-.72-.69-1.08-1.665-1.08-2.94l-.05-.076zm3.753-.438c0 .566.14 1.02.425 1.364.285.34.675.512 1.155.512.045 0 .106-.007.195-.02.09-.016.134-.023.166-.023.614-.16 1.08-.553 1.424-1.178.165-.28.285-.58.36-.91.09-.32.12-.59.135-.8.015-.195.015-.54.015-1.005v-.54c-.84 0-1.484.06-1.92.18-1.275.36-1.92 1.17-1.92 2.43l-.035-.02z", "#FF9900"),
            "META" => ("M6.915 4.03c-1.968 0-3.683 1.28-4.871 3.113C.704 9.208 0 11.883 0 14.449c0 .706.07 1.369.21 1.973a6.624 6.624 0 0 0 .265.86 5.297 5.297 0 0 0 .371.761c.696 1.159 1.818 1.927 3.593 1.927 1.497 0 2.633-.671 3.965-2.444.76-1.012 1.144-1.626 2.663-4.32l.756-1.339.186-.325c.061.1.121.196.183.3l2.152 3.595c.724 1.21 1.665 2.556 2.47 3.314 1.046.987 1.992 1.22 3.06 1.22 1.075 0 1.876-.355 2.455-.843a3.743 3.743 0 0 0 .81-.973c.542-.939.861-2.127.861-3.745 0-2.72-.681-5.357-2.084-7.45-1.282-1.912-2.957-2.93-4.716-2.93-1.047 0-2.088.467-3.053 1.308-.652.57-1.257 1.29-1.82 2.05-.69-.875-1.335-1.547-1.958-2.056-1.182-.966-2.315-1.303-3.454-1.303zm10.16 2.053c1.147 0 2.188.758 2.992 1.999 1.132 1.748 1.647 4.195 1.647 6.4 0 1.548-.368 2.9-1.839 2.9-.58 0-1.027-.23-1.664-1.004-.496-.601-1.343-1.878-2.832-4.358l-.617-1.028a44.908 44.908 0 0 0-1.255-1.98c.07-.109.141-.224.211-.327 1.12-1.667 2.118-2.602 3.358-2.602zm-10.201.553c1.265 0 2.058.791 2.675 1.446.307.327.737.871 1.234 1.579l-1.02 1.566c-.757 1.163-1.882 3.017-2.837 4.338-1.191 1.649-1.81 1.817-2.486 1.817-.524 0-1.038-.237-1.383-.794-.263-.426-.464-1.13-.464-2.046 0-2.221.63-4.535 1.66-6.088.454-.687.964-1.226 1.533-1.533a2.264 2.264 0 0 1 1.088-.285z", "#0467DF"),
            "GOOGL" => ("M12.48 10.92v3.28h7.84c-.24 1.84-.853 3.187-1.787 4.133-1.147 1.147-2.933 2.4-6.053 2.4-4.827 0-8.6-3.893-8.6-8.72s3.773-8.72 8.6-8.72c2.6 0 4.507 1.027 5.907 2.347l2.307-2.307C18.747 1.44 16.133 0 12.48 0 5.867 0 .307 5.387.307 12s5.56 12 12.173 12c3.573 0 6.267-1.173 8.373-3.36 2.16-2.16 2.84-5.213 2.84-7.667 0-.76-.053-1.467-.173-2.053H12.48z", "#4285F4"),
            "AMD" => ("M18.324 9.137l1.559 1.56h2.556v2.557L24 14.814V9.137zM2 9.52l-2 4.96h1.309l.37-.982H3.9l.408.982h1.338L3.432 9.52zm4.209 0v4.955h1.238v-3.092l1.338 1.562h.188l1.338-1.556v3.091h1.238V9.52H10.47l-1.592 1.845L7.287 9.52zm6.283 0v4.96h2.057c1.979 0 2.88-1.046 2.88-2.472 0-1.36-.937-2.488-2.747-2.488zm1.237.91h.792c1.17 0 1.63.711 1.63 1.57 0 .728-.372 1.572-1.616 1.572h-.806zm-10.985.273l.791 1.932H2.008zm17.137.307l-1.604 1.603v2.25h2.246l1.604-1.607h-2.246z", "currentColor"),
            "AVGO" => ("M12 0c6.628 0 12 5.372 12 12a12 12 0 0 1-.56 3.63 13.641 13.641 0 0 0-.867-.388c-1.372-.546-2.629-.363-3.888.4 0 0-.459.28-.597.366-.586.37-1.14.717-1.672.717-.508 0-1.007-.135-1.218-1.117-.33-1.533-1.135-5.298-1.486-7.162-.206-1.097-.319-1.688-.436-2.088-.208-.706-.586-1.09-1.124-1.15 0 0-.084-.013-.152-.013-.068 0-.162.014-.162.014-.531.064-.907.447-1.114 1.15-.117.4-.23.99-.436 2.087-.351 1.864-1.156 5.63-1.486 7.162-.21.982-.71 1.117-1.218 1.117-.531 0-1.086-.348-1.672-.717-.138-.086-.597-.366-.597-.366-1.259-.763-2.516-.946-3.888-.4-.301.12-.586.251-.867.387A11.995 11.995 0 0 1 0 12C0 5.372 5.372 0 12 0m8.375 16.976c-.453.152-.855.42-1.256.672-.756.475-1.613 1.014-2.704 1.014-1.614 0-2.749-.964-3.112-2.647C13.023 14.712 12 9.793 12 9.793a496.28 496.28 0 0 1-1.303 6.222c-.362 1.683-1.497 2.647-3.112 2.647-1.09 0-1.946-.539-2.703-1.014-.401-.252-.804-.52-1.256-.672a2.319 2.319 0 0 0-1.414-.01c-.33.097-.644.234-.951.386C3.227 21.292 7.207 24 11.91 24s8.863-2.708 10.83-6.648a5.958 5.958 0 0 0-.95-.386 2.322 2.322 0 0 0-1.415.01", "#E31837"),
            "PLTR" => ("M20.147 18L12 21.178 3.853 18 2.5 20.343 12 24l9.5-3.657L20.147 18zM12 0a9.5 9.5 0 1 0 0 19 9.5 9.5 0 0 0 0-19zm0 16.078a6.568 6.568 0 1 1 0-13.136 6.568 6.568 0 0 1 0 13.136z", "currentColor"),
            "NFLX" => ("M5.398 0v.006c3.028 8.556 5.37 15.175 8.348 23.596 2.344.058 4.85.398 4.854.398-2.8-7.924-5.923-16.747-8.487-24zm8.489 0v9.63L18.6 22.951c-.043-7.86-.004-15.913.002-22.95zM5.398 1.05V24c1.873-.225 2.81-.312 4.715-.398v-9.22z", "#E50914"),
            "JPM" => ("M0 15.415c0 .468.38.85.848.85h5.937V.575L0 7.72v7.695m15.416 8.582c.467 0 .846-.38.846-.849v-5.937H.573l7.146 6.785h7.697M24 8.587a.844.844 0 0 0-.847-.846h-5.938V23.43l6.782-7.148L24 8.586M8.585.003a.847.847 0 0 0-.847.847v5.94h15.688L16.282.003H8.585Z", "#117ACA"),
            _ => ("M12 2a10 10 0 1 0 0 20 10 10 0 1 0 0-20z", "currentColor"),
        };

        return SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\"><path fill=\"" + fill + "\" d=\"" + d + "\"/></svg>");
    }

    private static Node BuildTerraceMark(int accountIndex)
    {
        string bg = (accountIndex % 4) switch
        {
            1 => "bg-accent",
            2 => "bg-warning",
            3 => "bg-danger",
            _ => "bg-success",
        };
        return new Div
        {
            Class = BlockParts.Cn("flex size-6 shrink-0 items-center justify-center rounded-[7px] text-[11px] font-semibold text-white", bg),
            Children = [new UIText("K")],
        };
    }

    private static Node BuildDeltaNode(double value, double? percent, bool isMoney, string? extraClass = null)
    {
        bool up = value >= 0;
        var children = new NodeList
        {
            new Span { Children = [new UIText(isMoney ? FormatSignedCurrency(value) : FormatSignedNumber(value))] },
        };
        if (percent.HasValue)
        {
            children.Add(new Span
            {
                Class = "text-[12px] opacity-85",
                Children = [new UIText(FormatSignedPercent(percent.Value))],
            });
        }
        return new Span
        {
            Class = BlockParts.Cn(
                "inline-flex items-baseline gap-1.5 tabular-nums whitespace-nowrap",
                up ? "text-success" : "text-danger",
                extraClass),
            Children = children,
        };
    }

    // ----------------------------------------------------------------- Isolated Leaf Components

    private sealed partial class SidebarLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            return new Div
            {
                Class = "hidden @[840px]:flex! w-[248px] shrink-0 flex-col border-r border-border-subtle bg-surface-muted/35 min-h-0",
                Children = [BuildSidebarContents(Owner)],
            };
        }

        public static Div BuildSidebarContents(MarketTerminal owner)
        {
            var acc = owner.GetActiveAccount();
            int accIdx = Math.Max(0, owner._accounts.FindIndex(a => string.Equals(a.Id, acc.Id, StringComparison.Ordinal)));
            var positions = owner.ComputePositions(acc, sorted: false);
            double holdingsVal = 0.0;
            double todayDelta = 0.0;
            for (int i = 0; i < positions.Count; i++)
            {
                holdingsVal += positions[i].Value;
                todayDelta += positions[i].Day;
            }
            double accountTotal = holdingsVal + acc.BuyingPower;
            double todayBase = holdingsVal - todayDelta;
            double todayPct = todayBase > 0 ? todayDelta / todayBase * 100.0 : 0.0;
            int workingCount = CountWorkingOrders(acc);

            // 1. Account Switcher
            var accTrigger = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2 rounded-[10px] px-2.5 py-2 text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    owner._accountMenuOpen = !owner._accountMenuOpen;
                    owner._watchlistMenuOpen = false;
                    owner._userMenuOpen = false;
                    Bump(owner._sidebarVersion);
                    Bump(owner._compactOverlayVersion);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            BuildTerraceMark(accIdx),
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[13px] font-semibold text-foreground truncate", Children = [new UIText(acc.Name)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(BrandName + " " + char.ToLowerInvariant(acc.Detail[0]) + acc.Detail.Substring(1))] },
                                ],
                            },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 shrink-0 text-muted"),
                ],
            };
            accTrigger.Attributes["type"] = "button";
            accTrigger.Attributes["data-slot"] = "arc-market-account-switcher";

            var headerNodes = new NodeList { accTrigger };
            if (owner._accountMenuOpen)
            {
                var menuRows = new NodeList();
                for (int i = 0; i < owner._accounts.Count; i++)
                {
                    var item = owner._accounts[i];
                    int itemIdx = i;
                    string itemId = item.Id;
                    bool isCurrent = string.Equals(itemId, acc.Id, StringComparison.Ordinal);
                    var optBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "flex w-full items-center justify-between gap-2 rounded-[8px] px-2.5 py-2 text-left text-xs transition-colors cursor-pointer",
                            isCurrent ? "bg-surface-muted text-foreground font-medium" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                        OnClick = _ => owner.SelectAccount(itemId),
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    BuildTerraceMark(itemIdx),
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0",
                                        Children =
                                        [
                                            new Span { Class = "text-[12.5px] font-medium text-foreground truncate", Children = [new UIText(item.Name)] },
                                            new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(item.Detail)] },
                                        ],
                                    },
                                ],
                            },
                            isCurrent ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-foreground shrink-0") : new Span { Class = "size-3.5 shrink-0" },
                        ],
                    };
                    optBtn.Attributes["type"] = "button";
                    optBtn.Attributes["data-account-option"] = itemId;
                    menuRows.Add(optBtn);
                }
                headerNodes.Add(new Div
                {
                    Class = "mt-1 flex flex-col gap-0.5 rounded-[12px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children = menuRows,
                });
            }

            // 2. Primary Navigation (Trade, Positions, Orders, Activity)
            var navNodes = new NodeList
            {
                BuildNavItem(owner, "trade", "Trade", s_iconCandlestick, null),
                BuildNavItem(owner, "positions", "Positions", s_iconWallet, positions.Count > 0 ? positions.Count.ToString(CultureInfo.InvariantCulture) : null),
                BuildNavItem(owner, "orders", "Orders", ArcIcons.ListOrdered, workingCount > 0 ? workingCount.ToString(CultureInfo.InvariantCulture) : null),
                BuildNavItem(owner, "activity", "Activity", ArcIcons.Clock, null),
            };

            // 3. Watchlist Section
            var wl = owner.GetActiveWatchlist();
            var wlTrigger = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-[8px] px-2 py-1 text-[12.5px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer min-w-0",
                OnClick = _ =>
                {
                    owner._watchlistMenuOpen = !owner._watchlistMenuOpen;
                    owner._accountMenuOpen = false;
                    owner._userMenuOpen = false;
                    Bump(owner._sidebarVersion);
                    Bump(owner._compactOverlayVersion);
                },
                Children =
                [
                    new Span { Class = "truncate", Children = [new UIText(wl.Name)] },
                    BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5 shrink-0 text-muted"),
                ],
            };
            wlTrigger.Attributes["type"] = "button";
            wlTrigger.Attributes["data-slot"] = "arc-market-watchlist-switcher";

            var wlSectionChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2 px-1 pb-1",
                    Children =
                    [
                        wlTrigger,
                        new Span
                        {
                            Class = "text-[11px] text-muted tabular-nums shrink-0",
                            Children = [new UIText(wl.Tickers.Count.ToString(CultureInfo.InvariantCulture) + (wl.Tickers.Count == 1 ? " symbol" : " symbols"))],
                        },
                    ],
                },
            };

            if (owner._watchlistMenuOpen)
            {
                var wlOpts = new NodeList();
                for (int i = 0; i < owner._watchlists.Count; i++)
                {
                    var item = owner._watchlists[i];
                    string itemId = item.Id;
                    bool active = string.Equals(itemId, wl.Id, StringComparison.Ordinal);
                    var b = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "flex w-full items-center gap-2 rounded-[7px] px-2 py-1.5 text-left text-xs transition-colors cursor-pointer",
                            active ? "bg-surface-muted text-foreground font-medium" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                        OnClick = _ => owner.SelectWatchlist(itemId),
                        Children =
                        [
                            active ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0") : new Span { Class = "size-3.5 shrink-0" },
                            new Span { Class = "truncate", Children = [new UIText(item.Name)] },
                        ],
                    };
                    b.Attributes["type"] = "button";
                    b.Attributes["data-watchlist-option"] = itemId;
                    wlOpts.Add(b);
                }
                var newWlBtn = new UIButton
                {
                    Class = "mt-1 flex w-full items-center gap-2 border-t border-border-subtle pt-1.5 rounded-[7px] px-2 py-1.5 text-left text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.CreateWatchlist(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Plus, "size-3.5 shrink-0"),
                        new UIText("New watchlist"),
                    ],
                };
                newWlBtn.Attributes["type"] = "button";
                wlOpts.Add(newWlBtn);

                wlSectionChildren.Add(new Div
                {
                    Class = "mb-1.5 flex flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children = wlOpts,
                });
            }

            if (wl.Tickers.Count == 0)
            {
                wlSectionChildren.Add(new Div
                {
                    Class = "flex flex-col items-start gap-2 px-2 py-2 text-xs text-muted",
                    Children =
                    [
                        new Span { Children = [new UIText("No symbols in this list yet.")] },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => owner.ToggleStarActiveTicker(),
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                                new UIText("Add " + owner._activeTicker),
                            ],
                        },
                    ],
                });
            }
            else
            {
                var rows = new NodeList();
                for (int i = 0; i < wl.Tickers.Count; i++)
                {
                    string ticker = wl.Tickers[i];
                    if (!owner._symbolMap.TryGetValue(ticker, out var sym)) continue;
                    double px = owner.GetPrice(ticker);
                    double pct = sym.PrevClose > 0 ? (px - sym.PrevClose) / sym.PrevClose * 100.0 : 0.0;
                    bool up = pct >= 0;
                    bool selected = string.Equals(owner._activePage, "trade", StringComparison.Ordinal)
                        && string.Equals(owner._activeTicker, ticker, StringComparison.Ordinal);

                    var rowBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "flex w-full items-center gap-2 rounded-[8px] px-2 h-[32px] text-left text-[13px] transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            selected ? "bg-surface-raised text-foreground font-medium shadow-resting" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                        OnClick = _ => owner.SelectTicker(ticker, navigateToTrade: true),
                        OnKeyDown = e =>
                        {
                            if ((e.Modifiers & KeyModifiers.Alt) != 0 && (e.Key == "ArrowUp" || e.Key == "ArrowDown"))
                            {
                                e.PreventDefault();
                                owner.ReorderWatchlistTicker(ticker, e.Key == "ArrowDown" ? 1 : -1);
                            }
                        },
                        Children =
                        [
                            BuildBrandMark(ticker, 16),
                            new Span { Class = "flex-1 min-w-0 font-medium text-foreground truncate", Children = [new UIText(ticker)] },
                            new Span { Class = "tabular-nums text-[12.5px] text-foreground shrink-0", Children = [new UIText(FormatNumber(px))] },
                            new Span
                            {
                                Class = BlockParts.Cn("w-[52px] text-right tabular-nums text-[11.5px] shrink-0", up ? "text-success" : "text-danger"),
                                Children = [new UIText(FormatSignedPercent(pct))],
                            },
                        ],
                    };
                    rowBtn.Attributes["type"] = "button";
                    rowBtn.Attributes["data-ticker"] = ticker;
                    if (selected) rowBtn.Attributes["aria-current"] = "true";
                    rows.Add(rowBtn);
                }
                wlSectionChildren.Add(new Div { Class = "flex flex-col gap-0.5", Children = rows });
            }

            // 4. Footer: Account value summary + User account menu
            var valueBtn = new UIButton
            {
                Class = "flex w-full flex-col gap-0.5 rounded-[8px] px-2.5 py-2 text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => owner.NavigateToPage("positions"),
                Children =
                [
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText("Account value")] },
                    new Div
                    {
                        Class = "flex items-baseline justify-between gap-2 min-w-0",
                        Children =
                        [
                            new Span { Class = "text-[14px] font-semibold text-foreground tabular-nums truncate", Children = [new UIText(FormatCurrency(accountTotal))] },
                            new Span
                            {
                                Class = BlockParts.Cn("text-[11px] tabular-nums whitespace-nowrap", todayDelta >= 0 ? "text-success" : "text-danger"),
                                Children = [new UIText(FormatSignedPercent(todayPct) + " today")],
                            },
                        ],
                    },
                ],
            };
            valueBtn.Attributes["type"] = "button";
            valueBtn.Attributes["data-slot"] = "arc-market-account-value";

            var userBtn = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2 rounded-[8px] px-2.5 py-2 text-left hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ =>
                {
                    owner._userMenuOpen = !owner._userMenuOpen;
                    owner._accountMenuOpen = false;
                    owner._watchlistMenuOpen = false;
                    Bump(owner._sidebarVersion);
                    Bump(owner._compactOverlayVersion);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-7 shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-[11px] font-semibold text-accent-strong",
                                Children = [new UIText("AM")],
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[12.5px] font-medium text-foreground truncate", Children = [new UIText(UserName)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(UserEmail)] },
                                ],
                            },
                        ],
                    },
                    BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 shrink-0 text-muted"),
                ],
            };
            userBtn.Attributes["type"] = "button";
            userBtn.Attributes["data-slot"] = "arc-market-user-menu";

            var footerChildren = new NodeList { valueBtn };
            if (owner._userMenuOpen)
            {
                var stmtBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-2 rounded-[7px] px-2.5 py-1.5 text-left text-xs text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.NavigateToPage("activity"),
                    Children = [BlockParts.Glyph(ArcIcons.FileText, "size-3.5"), new UIText("Statements and activity")],
                };
                stmtBtn.Attributes["type"] = "button";

                var signOutBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-2 rounded-[7px] px-2.5 py-1.5 text-left text-xs text-danger hover:bg-danger-subtle cursor-pointer",
                    OnClick = _ => owner.SetSignedOut(true),
                    Children = [BlockParts.Glyph(ArcIcons.LogOut, "size-3.5"), new UIText("Sign out")],
                };
                signOutBtn.Attributes["type"] = "button";

                footerChildren.Add(new Div
                {
                    Class = "flex flex-col gap-0.5 rounded-[10px] border border-border bg-surface-raised p-1 shadow-floating",
                    Children = [stmtBtn, signOutBtn],
                });
            }
            footerChildren.Add(userBtn);

            return new Div
            {
                Class = "flex flex-1 flex-col min-h-0",
                Children =
                [
                    new Div { Class = "p-2.5 border-b border-border-subtle", Children = headerNodes },
                    new Div
                    {
                        Class = "flex flex-1 flex-col gap-4 overflow-y-auto p-2.5 min-h-0",
                        Children =
                        [
                            new Div { Class = "flex flex-col gap-0.5", Children = navNodes },
                            new Div { Class = "flex flex-col gap-1 border-t border-border-subtle pt-3", Children = wlSectionChildren },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1 border-t border-border-subtle p-2", Children = footerChildren },
                ],
            };
        }

        private static UIButton BuildNavItem(MarketTerminal owner, string pageId, string label, SvgDocument icon, string? count)
        {
            bool active = string.Equals(owner._activePage, pageId, StringComparison.Ordinal);
            var children = new NodeList
            {
                BlockParts.Glyph(icon, "size-4 shrink-0"),
                new Span { Class = "flex-1 truncate", Children = [new UIText(label)] },
            };
            if (!string.IsNullOrEmpty(count))
            {
                children.Add(new Span
                {
                    Class = "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[11px] font-medium text-secondary tabular-nums",
                    Children = [new UIText(count)],
                });
            }
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full items-center gap-2.5 rounded-[8px] px-2.5 h-[32px] text-[13px] transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "bg-surface-raised text-foreground font-medium shadow-resting" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => owner.NavigateToPage(pageId),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-nav-page"] = pageId;
            if (active) btn.Attributes["aria-current"] = "page";
            return btn;
        }
    }

    private sealed partial class HeaderLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var acc = Owner.GetActiveAccount();
            var wl = Owner.GetActiveWatchlist();
            bool isTrade = string.Equals(Owner._activePage, "trade", StringComparison.Ordinal);
            bool starred = wl.Tickers.Contains(Owner._activeTicker);
            bool liveActive = !Owner._isLivePaused && !Owner._isSignedOut;

            var menuBtn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    Owner._compactSidebarOpen = !Owner._compactSidebarOpen;
                    Owner._compactTicketOpen = false;
                    Bump(Owner._compactOverlayVersion);
                },
                Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
            };
            menuBtn.Attributes["type"] = "button";
            menuBtn.Attributes["aria-label"] = "Toggle navigation";
            menuBtn.Attributes["data-slot"] = "arc-market-sidebar-toggle";

            var left = new Div
            {
                Class = "flex items-center gap-2 min-w-0 overflow-hidden",
                Children =
                [
                    new Div { Class = "@[840px]:hidden! shrink-0", Children = [menuBtn] },
                    new Span { Class = "text-[13px] text-muted truncate", Children = [new UIText(acc.Name)] },
                    new Span { Class = "text-[13px] text-muted shrink-0", Children = [new UIText("/")] },
                    new Span { Class = "text-[13.5px] font-semibold text-foreground truncate", Children = [new UIText(PageTitle(Owner._activePage))] },
                ],
            };

            var rightChildren = new NodeList
            {
                new Span
                {
                    Class = "hidden @[600px]:inline! text-[12px] text-muted tabular-nums whitespace-nowrap",
                    Children = [new UIText("Market open, " + FormatClock(Owner._marketMinutes) + " ET")],
                },
            };

            if (isTrade)
            {
                var starBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "inline-flex size-8 items-center justify-center rounded-[8px] transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        starred ? "text-foreground hover:bg-surface-muted" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => Owner.ToggleStarActiveTicker(),
                    Children = [BlockParts.Glyph(starred ? s_iconStarFilled : ArcIcons.Star, "size-4")],
                };
                starBtn.Attributes["type"] = "button";
                starBtn.Attributes["data-slot"] = "arc-market-star";
                starBtn.Attributes["aria-pressed"] = starred ? "true" : "false";
                starBtn.Attributes["aria-label"] = starred
                    ? "Remove " + Owner._activeTicker + " from " + wl.Name
                    : "Add " + Owner._activeTicker + " to " + wl.Name;
                rightChildren.Add(starBtn);
            }

            var liveBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface-raised px-2.5 text-xs font-medium text-foreground hover:border-border-strong transition-colors cursor-pointer tabular-nums",
                OnClick = _ => Owner.ToggleLivePaused(),
                Children =
                [
                    BlockParts.Glyph(liveActive ? s_iconRadio : ArcIcons.Pause, BlockParts.Cn("size-3.5", liveActive ? "text-success" : "text-muted")),
                    new Span { Class = "min-w-[42px] text-left", Children = [new UIText(liveActive ? "Live" : "Paused")] },
                ],
            };
            liveBtn.Attributes["type"] = "button";
            liveBtn.Attributes["data-slot"] = "arc-market-live-toggle";
            liveBtn.Attributes["aria-pressed"] = liveActive ? "false" : "true";
            liveBtn.Attributes["aria-label"] = liveActive ? "Pause live prices" : "Resume live prices";
            rightChildren.Add(liveBtn);

            // Compact ticket button visible only below lg (narrow viewports)
            var compactTicketBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1 rounded-control bg-accent px-2.5 text-xs font-medium text-accent-foreground cursor-pointer",
                OnClick = _ =>
                {
                    Owner._compactTicketOpen = !Owner._compactTicketOpen;
                    Owner._compactSidebarOpen = false;
                    Bump(Owner._compactOverlayVersion);
                },
                Children = [new UIText("Trade")],
            };
            compactTicketBtn.Attributes["type"] = "button";
            compactTicketBtn.Attributes["data-slot"] = "arc-market-compact-ticket";
            rightChildren.Add(new Div { Class = "@[1080px]:hidden! shrink-0", Children = [compactTicketBtn] });

            return new Div
            {
                Class = "flex h-[52px] shrink-0 items-center justify-between gap-2 border-b border-border-subtle px-3 @[560px]:px-4! min-w-0 overflow-hidden",
                Children =
                [
                    left,
                    new Div { Class = "flex items-center gap-2 shrink-0", Children = rightChildren },
                ],
            };
        }
    }

    private sealed partial class QuoteLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var sym = Owner.GetActiveSymbol();
            double price = Owner.GetPrice(sym.Ticker);
            double diff = price - sym.PrevClose;
            double pct = sym.PrevClose > 0 ? diff / sym.PrevClose * 100.0 : 0.0;
            bool up = diff >= 0;

            // Today's 1D session stats
            var intraday = Owner.GetOrGenerateSeries(sym, FindRange("1D"));
            double open = sym.PrevClose;
            double high = price;
            double low = price;
            double volume = 0.0;
            bool foundFirst = false;
            for (int i = 0; i < intraday.Count; i++)
            {
                if (!intraday[i].IsToday) continue;
                if (!foundFirst)
                {
                    open = intraday[i].Open;
                    foundFirst = true;
                }
                if (intraday[i].High > high) high = intraday[i].High;
                if (intraday[i].Low < low) low = intraday[i].Low;
                volume += intraday[i].Volume;
            }

            var statsChildren = new NodeList
            {
                BuildStat("Open", FormatNumber(open), hideNarrow: false),
                BuildStat("High", FormatNumber(high), hideNarrow: false),
                BuildStat("Low", FormatNumber(low), hideNarrow: false),
                BuildStat("Volume", FormatCompactVolume(volume), hideNarrow: false),
                BuildStat("Mkt cap", FormatMarketCap(sym.MarketCap), hideNarrow: true),
                BuildStat("P/E", sym.PeRatio.ToString("0.0", CultureInfo.InvariantCulture), hideNarrow: true),
            };

            return new Div
            {
                Class = "flex flex-wrap items-end justify-between gap-x-5 gap-y-2 px-3 @[560px]:px-5! pt-3 @[560px]:pt-4! pb-1 shrink-0 min-w-0 overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    BuildBrandMark(sym.Ticker, 22),
                                    new Span { Class = "text-[15px] font-semibold tracking-tight text-foreground truncate", Children = [new UIText(sym.Name)] },
                                    new Span { Class = "text-[12.5px] text-muted whitespace-nowrap", Children = [new UIText(sym.Ticker + ", " + sym.Exchange)] },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-wrap items-baseline gap-x-3 gap-y-1",
                                Children =
                                [
                                    new Span
                                    {
                                        Class = "text-[28px] font-semibold tracking-tight leading-none text-foreground tabular-nums whitespace-nowrap",
                                        Children = [new UIText(FormatCurrency(price))],
                                    },
                                    new Span
                                    {
                                        Class = BlockParts.Cn("inline-flex items-center gap-1 text-[13px] font-medium tabular-nums whitespace-nowrap", up ? "text-success" : "text-danger"),
                                        Children =
                                        [
                                            BlockParts.Glyph(up ? ArcIcons.ArrowUpRight : s_iconArrowDownRight, "size-4 shrink-0"),
                                            new UIText(FormatSignedNumber(diff) + " (" + FormatSignedPercent(pct) + ")"),
                                            new Span { Class = "text-muted font-normal ml-0.5", Children = [new UIText("today")] },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-x-4 @[560px]:gap-x-5! gap-y-1.5 flex-wrap min-w-0 pb-0.5",
                        Children = statsChildren,
                    },
                ],
            };
        }

        private static Div BuildStat(string label, string value, bool hideNarrow)
            => new()
            {
                Class = hideNarrow ? "hidden @[600px]:flex! flex-col gap-0.5 min-w-0" : "flex flex-col gap-0.5 min-w-0",
                Children =
                [
                    new Span { Class = "text-[11.5px] text-muted whitespace-nowrap", Children = [new UIText(label)] },
                    new Span { Class = "text-[13px] font-medium text-foreground tabular-nums whitespace-nowrap", Children = [new UIText(value)] },
                ],
            };
    }

    private sealed partial class ChartToolbarLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var tokens = ArcThemeManager.PeekTokens();
            string s1Hex = Oklch.ToCssHex(tokens.Series1);
            string s3Hex = Oklch.ToCssHex(tokens.Series3);

            var ma20Btn = BuildMaToggle("ma20", "MA 20", Owner._showMa20, s1Hex, () => Owner.ToggleMovingAverage("ma20"));
            var ma50Btn = BuildMaToggle("ma50", "MA 50", Owner._showMa50, s3Hex, () => Owner.ToggleMovingAverage("ma50"));

            var zoomInBtn = BuildIconBtn("Zoom in", ArcIcons.ZoomIn, () => Owner.ZoomChart(0.7));
            var zoomOutBtn = BuildIconBtn("Zoom out", ArcIcons.ZoomOut, () => Owner.ZoomChart(1.45));
            var resetBtn = BuildIconBtn("Reset view", ArcIcons.RotateCcw, () => Owner.ResetChartView());

            return new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 px-3 @[560px]:px-5! pt-2 pb-1 shrink-0 min-w-0 overflow-hidden",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_rangeOptions,
                        Value = Owner._activeRangeId,
                        ValueChanged = id => Owner.SetTimeRange(id),
                        Size = ControlSize.Small,
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap",
                        Children =
                        [
                            new Div { Class = "flex items-center gap-0.5", Children = [ma20Btn, ma50Btn] },
                            new Div { Class = "flex items-center gap-0.5", Children = [zoomInBtn, zoomOutBtn, resetBtn] },
                        ],
                    },
                ],
            };
        }

        private static UIButton BuildMaToggle(string id, string label, bool pressed, string colorHex, Action onClick)
        {
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex h-[30px] items-center gap-2 rounded-[8px] px-2.5 text-[12.5px] tabular-nums whitespace-nowrap hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    pressed ? "text-foreground font-medium" : "text-muted"),
                OnClick = _ => onClick(),
                Children =
                [
                    new Span
                    {
                        Class = "block h-[2px] w-3 rounded-[1px]",
                        Style = $"background-color: {colorHex}; opacity: {(pressed ? "1" : "0.35")};",
                    },
                    new UIText(label),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-average"] = id;
            btn.Attributes["aria-pressed"] = pressed ? "true" : "false";
            return btn;
        }

        private static UIButton BuildIconBtn(string label, SvgDocument icon, Action onClick)
        {
            var btn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => onClick(),
                Children = [BlockParts.Glyph(icon, "size-4")],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = label;
            return btn;
        }
    }

    private sealed partial class SidePaneLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            return new Div
            {
                Class = "hidden @[1080px]:flex! w-[320px] shrink-0 flex-col border-l border-border-subtle bg-surface min-h-0 overflow-y-auto",
                Children = BuildSidePaneContents(Owner),
            };
        }

        public static NodeList BuildSidePaneContents(MarketTerminal owner)
        {
            var acc = owner.GetActiveAccount();
            var sym = owner.GetActiveSymbol();
            double marketPx = owner.GetPrice(sym.Ticker);
            int held = acc.Holdings.TryGetValue(sym.Ticker, out var h) ? h.Shares : 0;
            bool isBuy = string.Equals(owner._orderSide, "buy", StringComparison.Ordinal);
            bool isLimit = string.Equals(owner._orderType, "limit", StringComparison.Ordinal);
            double limitPx = owner.GetActiveLimitPrice();
            double execPx = isLimit ? limitPx : marketPx;
            double estTotal = owner._orderShares * execPx;
            string? problem = owner.GetTicketProblem(acc, sym.Ticker, marketPx, execPx);

            // Shares field
            var sharesField = BuildStepperField(
                label: "Shares",
                prefix: null,
                valueText: owner._sharesDraft,
                canDec: owner._orderShares > 0,
                onDec: () => owner.SetOrderShares(owner._orderShares - 1),
                onInc: () => owner.SetOrderShares(owner._orderShares + 1),
                onInput: text =>
                {
                    owner._sharesDraft = text;
                    if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                    {
                        owner._orderShares = Math.Clamp(parsed, 0, 100_000);
                        owner._ticketConfirmation = null;
                        Bump(owner._sidePaneVersion);
                        Bump(owner._compactOverlayVersion);
                    }
                },
                slotName: "arc-market-shares-input");

            var fields = new NodeList { sharesField };
            if (isLimit)
            {
                fields.Add(BuildStepperField(
                    label: "Limit price",
                    prefix: "$",
                    valueText: owner._limitPriceDraft,
                    canDec: limitPx > 0.01,
                    onDec: () => owner.SetLimitPrice(limitPx - 1.0),
                    onInc: () => owner.SetLimitPrice(limitPx + 1.0),
                    onInput: text =>
                    {
                        owner._limitPriceDraft = text;
                        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && parsed > 0)
                        {
                            owner._limitPrices[sym.Ticker] = Round2(Math.Clamp(parsed, 0.01, 100_000.0));
                            owner._ticketConfirmation = null;
                            Bump(owner._sidePaneVersion);
                            Bump(owner._compactOverlayVersion);
                            owner.InvalidateChartPaint();
                        }
                    },
                    slotName: "arc-market-limit-input"));
            }

            string submitText = !string.IsNullOrEmpty(owner._ticketConfirmation)
                ? owner._ticketConfirmation!
                : (isBuy ? "Buy " : "Sell ") + owner._orderShares.ToString(CultureInfo.InvariantCulture) + " " + sym.Ticker;

            var submitBtn = new UIButton
            {
                Disabled = problem is not null,
                Class = BlockParts.Cn(
                    "inline-flex h-10 w-full items-center justify-center gap-2 rounded-control px-4 text-[13.5px] font-medium tabular-nums transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
                    "bg-accent text-accent-foreground hover:opacity-90"),
                OnClick = _ => owner.SubmitOrder(),
                Children = !string.IsNullOrEmpty(owner._ticketConfirmation)
                    ? [BlockParts.Glyph(ArcIcons.Check, "size-4"), new UIText(submitText)]
                    : [new UIText(submitText)],
            };
            submitBtn.Attributes["type"] = "button";
            submitBtn.Attributes["data-slot"] = "arc-market-submit-order";

            var ticketSection = new Div
            {
                Class = "flex flex-col shrink-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-baseline justify-between gap-3 px-4 pt-3.5 pb-1.5",
                        Children =
                        [
                            new Span { Class = "text-[13px] font-semibold text-foreground", Children = [new UIText("Trade " + sym.Ticker)] },
                            new Span { Class = "text-[12px] text-muted tabular-nums", Children = [new UIText(held > 0 ? held.ToString(CultureInfo.InvariantCulture) + " shares held" : "No position")] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-3 px-4 pt-1 pb-3.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-between gap-2",
                                Children =
                                [
                                    new SegmentedControl
                                    {
                                        Options = s_sideOptions,
                                        Value = owner._orderSide,
                                        ValueChanged = v => owner.SetOrderSide(v),
                                        Size = ControlSize.Small,
                                    },
                                    new SegmentedControl
                                    {
                                        Options = s_orderTypeOptions,
                                        Value = owner._orderType,
                                        ValueChanged = v => owner.SetOrderType(v),
                                        Size = ControlSize.Small,
                                    },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-2.5", Children = fields },
                            new Div
                            {
                                Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-2.5 text-[13px]",
                                Children =
                                [
                                    BuildSummaryRow("Market price", FormatCurrency(marketPx)),
                                    BuildSummaryRow(isBuy ? "Estimated cost" : "Estimated credit", FormatCurrency(estTotal)),
                                    BuildSummaryRow("Buying power", FormatCurrency(acc.BuyingPower)),
                                ],
                            },
                            new Span
                            {
                                Class = BlockParts.Cn("min-h-[16px] text-[12px] text-danger", problem is null ? "opacity-0" : "opacity-100"),
                                Children = [new UIText(problem ?? " ")],
                            },
                            submitBtn,
                            new Span
                            {
                                Class = "text-center text-[11.5px] text-muted",
                                Children = [new UIText(BrandName + " paper trading. Orders are simulated.")],
                            },
                        ],
                    },
                ],
            };
            ticketSection.Attributes["data-slot"] = "arc-market-order-ticket";

            var result = new NodeList { ticketSection };

            // Open orders panel (hidden when already on Orders page, matching official)
            if (!string.Equals(owner._activePage, "orders", StringComparison.Ordinal))
            {
                var working = new List<MarketAccountOrder>();
                for (int i = 0; i < acc.Orders.Count; i++)
                    if (string.Equals(acc.Orders[i].Status, "working", StringComparison.Ordinal)) working.Add(acc.Orders[i]);
                var openBody = new NodeList();
                if (working.Count == 0)
                {
                    openBody.Add(new Span
                    {
                        Class = "px-4 pt-1 pb-4 text-[13px] text-muted",
                        Children = [new UIText("Limit orders that have not filled wait here.")],
                    });
                }
                else
                {
                    var items = new NodeList();
                    for (int i = 0; i < working.Count; i++)
                    {
                        var o = working[i];
                        string orderId = o.Id;
                        string orderTicker = o.Ticker;
                        bool ordBuy = string.Equals(o.Side, "buy", StringComparison.Ordinal);

                        var rowBtn = new UIButton
                        {
                            Class = "flex flex-1 items-center gap-2.5 min-w-0 min-h-[46px] px-2 py-1 text-left rounded-[8px] cursor-pointer",
                            OnClick = _ => owner.SelectTicker(orderTicker, navigateToTrade: true),
                            Children =
                            [
                                BuildBrandMark(orderTicker, 18),
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-1 text-[13px] font-medium tabular-nums truncate",
                                            Children =
                                            [
                                                new Span { Class = ordBuy ? "text-success" : "text-danger", Children = [new UIText(ordBuy ? "Buy" : "Sell")] },
                                                new Span { Class = "text-foreground", Children = [new UIText(o.Shares.ToString(CultureInfo.InvariantCulture) + " " + orderTicker)] },
                                            ],
                                        },
                                        new Span
                                        {
                                            Class = "text-[12px] text-muted truncate tabular-nums",
                                            Children = [new UIText((string.Equals(o.Type, "limit", StringComparison.Ordinal) ? "Limit" : "Market") + " at " + FormatCurrency(o.Price) + ", placed " + o.Time)],
                                        },
                                    ],
                                },
                            ],
                        };
                        rowBtn.Attributes["type"] = "button";

                        var cancelBtn = new UIButton
                        {
                            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                            OnClick = _ => owner.CancelOrder(orderId),
                            Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                        };
                        cancelBtn.Attributes["type"] = "button";
                        cancelBtn.Attributes["data-cancel-order"] = orderId;
                        cancelBtn.Attributes["aria-label"] = "Cancel " + o.Side + " " + o.Shares.ToString(CultureInfo.InvariantCulture) + " " + orderTicker;

                        items.Add(new Div
                        {
                            Class = "flex items-center gap-1 rounded-[8px] px-1 hover:bg-surface-muted/60 transition-colors",
                            Children = [rowBtn, cancelBtn],
                        });
                    }
                    openBody.Add(new Div { Class = "flex flex-col gap-0.5 px-2 pb-3", Children = items });
                }

                result.Add(new Div
                {
                    Class = "flex flex-1 flex-col border-t border-border-subtle min-h-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-baseline justify-between gap-3 px-4 pt-3.5 pb-1.5",
                            Children =
                            [
                                new Span { Class = "text-[13px] font-semibold text-foreground", Children = [new UIText("Open orders")] },
                                new Span { Class = "text-[12px] text-muted tabular-nums", Children = [new UIText(working.Count > 0 ? working.Count.ToString(CultureInfo.InvariantCulture) : "None")] },
                            ],
                        },
                        new Div { Class = "flex flex-col", Children = openBody },
                    ],
                });
            }

            return result;
        }

        private static Div BuildStepperField(
            string label,
            string? prefix,
            string valueText,
            bool canDec,
            Action onDec,
            Action onInc,
            Action<string> onInput,
            string slotName)
        {
            var decBtn = new UIButton
            {
                Disabled = !canDec,
                Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 cursor-pointer",
                OnClick = _ => onDec(),
                Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3.5")],
            };
            decBtn.Attributes["type"] = "button";
            decBtn.Attributes["aria-label"] = "Decrease " + label;

            var incBtn = new UIButton
            {
                Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => onInc(),
                Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
            };
            incBtn.Attributes["type"] = "button";
            incBtn.Attributes["aria-label"] = "Increase " + label;

            var input = new UIInput
            {
                Value = valueText,
                InputMode = "decimal",
                Class = "h-full min-w-0 flex-1 border-0 bg-transparent px-1.5 text-center text-[13px] font-medium tabular-nums text-foreground outline-none",
                OnInput = e => onInput(e.Value),
            };
            input.Attributes["data-slot"] = slotName;

            var rowChildren = new NodeList { decBtn };
            if (!string.IsNullOrEmpty(prefix))
            {
                rowChildren.Add(new Span { Class = "pl-1 text-xs text-muted select-none", Children = [new UIText(prefix)] });
            }
            rowChildren.Add(input);
            rowChildren.Add(incBtn);

            return new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Span { Class = "text-[12px] font-medium text-secondary", Children = [new UIText(label)] },
                    new Div
                    {
                        Class = "inline-flex h-9 w-full items-center rounded-control border border-border bg-surface px-1 shadow-resting focus-within:border-border-strong focus-within:ring-2 focus-within:ring-focus-ring",
                        Children = rowChildren,
                    },
                ],
            };
        }

        private static Div BuildSummaryRow(string label, string value)
            => new()
            {
                Class = "flex items-center justify-between gap-3",
                Children =
                [
                    new Span { Class = "text-secondary", Children = [new UIText(label)] },
                    new Span { Class = "font-medium text-foreground tabular-nums whitespace-nowrap", Children = [new UIText(value)] },
                ],
            };
    }

    private sealed partial class AccountPageLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            if (string.Equals(Owner._activePage, "trade", StringComparison.Ordinal))
            {
                return new Div { Class = "hidden" };
            }

            var acc = Owner.GetActiveAccount();
            var positions = Owner.ComputePositions(acc, sorted: true);

            double totalVal = 0.0;
            double totalDay = 0.0;
            double totalGain = 0.0;
            double totalCost = 0.0;
            for (int i = 0; i < positions.Count; i++)
            {
                totalVal += positions[i].Value;
                totalDay += positions[i].Day;
                totalGain += positions[i].Gain;
                totalCost += positions[i].Cost * positions[i].Shares;
            }
            double dayBase = totalVal - totalDay;
            double dayPct = dayBase > 0 ? totalDay / dayBase * 100.0 : 0.0;
            double gainPct = totalCost > 0 ? totalGain / totalCost * 100.0 : 0.0;

            // 4-KPI Summary Strip
            var kpiBlock = new Div
            {
                Class = "flex flex-wrap items-start justify-between gap-x-6 gap-y-4 border-b border-border-subtle px-6 py-5 shrink-0",
                Children =
                [
                    BuildKpi("Account value", new Span { Class = "text-[26px] font-semibold tracking-tight leading-none text-foreground tabular-nums", Children = [new UIText(FormatCurrency(totalVal + acc.BuyingPower))] }),
                    BuildKpi("Today", BuildDeltaNode(totalDay, dayPct, isMoney: true, extraClass: "text-[14.5px] font-medium")),
                    BuildKpi("Total return", BuildDeltaNode(totalGain, gainPct, isMoney: true, extraClass: "text-[14.5px] font-medium")),
                    BuildKpi("Buying power", new Span { Class = "text-[15px] font-medium text-foreground tabular-nums", Children = [new UIText(FormatCurrency(acc.BuyingPower))] }),
                ],
            };

            // Section Header & Body
            string sectionTitle;
            Node sectionControl;
            Node sectionBody;

            if (string.Equals(Owner._activePage, "positions", StringComparison.Ordinal))
            {
                sectionTitle = positions.Count.ToString(CultureInfo.InvariantCulture) + " positions";
                sectionControl = new Span { Class = "text-[12px] text-muted", Children = [new UIText("Select a position for details")] };
                sectionBody = BuildPositionsTable(Owner, positions);
            }
            else if (string.Equals(Owner._activePage, "orders", StringComparison.Ordinal))
            {
                sectionTitle = acc.Orders.Count.ToString(CultureInfo.InvariantCulture) + " orders";
                sectionControl = new SegmentedControl
                {
                    Options = s_orderFilterOptions,
                    Value = Owner._orderFilter,
                    ValueChanged = f => Owner.SetOrderFilter(f),
                    Size = ControlSize.Small,
                };
                List<MarketAccountOrder> filtered;
                if (string.Equals(Owner._orderFilter, "all", StringComparison.Ordinal))
                {
                    filtered = acc.Orders;
                }
                else
                {
                    filtered = new List<MarketAccountOrder>(acc.Orders.Count);
                    for (int i = 0; i < acc.Orders.Count; i++)
                        if (string.Equals(acc.Orders[i].Status, Owner._orderFilter, StringComparison.Ordinal)) filtered.Add(acc.Orders[i]);
                }
                sectionBody = BuildOrdersTable(Owner, filtered);
            }
            else
            {
                sectionTitle = "Recent activity";
                sectionControl = new SegmentedControl
                {
                    Options = s_activityFilterOptions,
                    Value = Owner._activityFilter,
                    ValueChanged = f => Owner.SetActivityFilter(f),
                    Size = ControlSize.Small,
                };
                List<MarketActivityItem> filtered;
                if (string.Equals(Owner._activityFilter, "all", StringComparison.Ordinal))
                {
                    filtered = acc.Activity;
                }
                else
                {
                    filtered = new List<MarketActivityItem>(acc.Activity.Count);
                    bool isTransfer = string.Equals(Owner._activityFilter, "transfer", StringComparison.Ordinal);
                    for (int i = 0; i < acc.Activity.Count; i++)
                    {
                        var a = acc.Activity[i];
                        bool match = isTransfer
                            ? string.Equals(a.Kind, "transfer", StringComparison.Ordinal) || string.Equals(a.Kind, "interest", StringComparison.Ordinal)
                            : string.Equals(a.Kind, Owner._activityFilter, StringComparison.Ordinal);
                        if (match) filtered.Add(a);
                    }
                }
                sectionBody = BuildActivityList(filtered);
            }

            var page = new Div
            {
                Class = "absolute inset-0 z-10 flex flex-col min-h-0 bg-surface overflow-y-auto",
                Children =
                [
                    kpiBlock,
                    new Div
                    {
                        Class = "flex flex-col px-5 pt-3 pb-6",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-between gap-2 min-h-[36px] px-1 pb-2",
                                Children =
                                [
                                    new Span { Class = "text-[13px] font-semibold text-foreground", Children = [new UIText(sectionTitle)] },
                                    sectionControl,
                                ],
                            },
                            sectionBody,
                        ],
                    },
                ],
            };
            page.Attributes["data-slot"] = "arc-market-account-page";
            page.Attributes["data-page"] = Owner._activePage;
            return page;
        }

        private static Div BuildKpi(string label, Node value)
            => new()
            {
                Class = "flex flex-1 min-w-[140px] flex-col gap-1.5",
                Children =
                [
                    new Span { Class = "text-[12px] text-muted", Children = [new UIText(label)] },
                    value,
                ],
            };

        private static Node BuildPositionsTable(MarketTerminal owner, List<MarketPositionRow> rows)
        {
            if (rows.Count == 0)
            {
                return new Span
                {
                    Class = "py-5 px-2 text-[13px] text-muted",
                    Children = [new UIText("No positions in this account yet. Place a buy from the ticket to open one.")],
                };
            }

            var header = new Div
            {
                Class = "flex items-center gap-2 border-b border-border-subtle px-2 h-[32px] text-[12px] text-muted",
                Children =
                [
                    new Div { Class = "flex-[2.2] min-w-[120px]", Children = [BuildSortButton(owner, "symbol", "Symbol")] },
                    new Div { Class = "w-[56px] text-right", Children = [new UIText("Shares")] },
                    new Div { Class = "hidden @[1120px]:block! w-[74px] text-right", Children = [new UIText("Avg cost")] },
                    new Div { Class = "w-[74px] text-right", Children = [new UIText("Price")] },
                    new Div { Class = "w-[96px] text-right", Children = [BuildSortButton(owner, "value", "Market value")] },
                    new Div { Class = "hidden @[560px]:block! w-[124px] text-right", Children = [BuildSortButton(owner, "day", "Today")] },
                    new Div { Class = "hidden @[720px]:block! w-[134px] text-right", Children = [BuildSortButton(owner, "gain", "Total return")] },
                    new Div { Class = "hidden @[1120px]:block! w-[114px] text-right", Children = [new UIText("Allocation")] },
                ],
            };

            var bodyRows = new NodeList { header };
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                string ticker = r.Symbol.Ticker;
                bool selected = string.Equals(owner._inspectedPositionTicker, ticker, StringComparison.Ordinal);
                double allocPct = Math.Clamp(r.Share * 100.0, 0.0, 100.0);

                var rowBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex w-full items-center gap-2 border-b border-border-subtle px-2 h-[50px] text-left text-[13px] transition-colors cursor-pointer",
                        selected ? "bg-surface-muted" : "hover:bg-surface-muted/60"),
                    OnClick = _ => owner.OpenPositionDrawer(ticker),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-[2.2] min-w-[120px] items-center gap-2.5 min-w-0",
                            Children =
                            [
                                BuildBrandMark(ticker, 18),
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "font-medium text-foreground truncate", Children = [new UIText(ticker)] },
                                        new Span { Class = "text-[12px] text-muted truncate", Children = [new UIText(r.Symbol.Name)] },
                                    ],
                                },
                            ],
                        },
                        new Span { Class = "w-[56px] text-right tabular-nums text-foreground", Children = [new UIText(r.Shares.ToString(CultureInfo.InvariantCulture))] },
                        new Span { Class = "hidden @[1120px]:inline! w-[74px] text-right tabular-nums text-muted", Children = [new UIText(FormatNumber(r.Cost))] },
                        new Span { Class = "w-[74px] text-right tabular-nums text-foreground", Children = [new UIText(FormatNumber(r.Price))] },
                        new Span { Class = "w-[96px] text-right tabular-nums font-medium text-foreground", Children = [new UIText(FormatCurrency(r.Value))] },
                        new Div { Class = "hidden @[560px]:flex! w-[124px] justify-end", Children = [BuildDeltaNode(r.Day, r.DayPercent, isMoney: true)] },
                        new Div { Class = "hidden @[720px]:flex! w-[134px] justify-end", Children = [BuildDeltaNode(r.Gain, r.GainPercent, isMoney: true)] },
                        new Div
                        {
                            Class = "hidden @[1120px]:flex! w-[114px] items-center justify-end gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "h-1 w-14 overflow-hidden rounded-pill bg-surface-muted",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "h-full rounded-pill bg-secondary",
                                            Style = $"width: {allocPct.ToString("0.0", CultureInfo.InvariantCulture)}%;",
                                        },
                                    ],
                                },
                                new Span { Class = "w-10 text-right text-[12px] tabular-nums text-foreground", Children = [new UIText(allocPct.ToString("0.0", CultureInfo.InvariantCulture) + "%")] },
                            ],
                        },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-position-row"] = ticker;
                bodyRows.Add(rowBtn);
            }

            return new Div { Class = "flex flex-col", Children = bodyRows };
        }

        private static UIButton BuildSortButton(MarketTerminal owner, string key, string label)
        {
            bool active = string.Equals(owner._positionSortKey, key, StringComparison.Ordinal);
            var icon = active && owner._positionSortDir == 1 ? ArcIcons.ChevronUp : ArcIcons.ChevronDown;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-1 rounded-[5px] py-0.5 text-[12px] transition-colors cursor-pointer",
                    active ? "text-foreground font-medium" : "text-muted hover:text-foreground"),
                OnClick = _ => owner.TogglePositionSort(key),
                Children =
                [
                    new UIText(label),
                    BlockParts.Glyph(icon, BlockParts.Cn("size-3", active ? "opacity-100" : "opacity-40")),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-sort-key"] = key;
            return btn;
        }

        private static Node BuildOrdersTable(MarketTerminal owner, List<MarketAccountOrder> orders)
        {
            if (orders.Count == 0)
            {
                return new Span
                {
                    Class = "py-5 px-2 text-[13px] text-muted",
                    Children = [new UIText("No orders match this filter.")],
                };
            }

            var header = new Div
            {
                Class = "flex items-center gap-2 border-b border-border-subtle px-2 h-[32px] text-[12px] text-muted",
                Children =
                [
                    new Div { Class = "flex-[2] min-w-[130px]", Children = [new UIText("Order")] },
                    new Div { Class = "hidden @[560px]:block! w-[72px]", Children = [new UIText("Type")] },
                    new Div { Class = "w-[76px] text-right", Children = [new UIText("Price")] },
                    new Div { Class = "hidden @[560px]:block! w-[92px] text-right", Children = [new UIText("Total")] },
                    new Div { Class = "hidden @[900px]:block! w-[68px] text-right", Children = [new UIText("Time")] },
                    new Div { Class = "w-[96px] text-right", Children = [new UIText("Status")] },
                    new Div { Class = "w-[32px]" },
                ],
            };

            var list = new NodeList { header };
            for (int i = 0; i < orders.Count; i++)
            {
                var o = orders[i];
                string orderId = o.Id;
                string ticker = o.Ticker;
                bool isBuy = string.Equals(o.Side, "buy", StringComparison.Ordinal);
                bool isWorking = string.Equals(o.Status, "working", StringComparison.Ordinal);
                bool isCanceled = string.Equals(o.Status, "canceled", StringComparison.Ordinal);

                BadgeVariant statusVariant = o.Status switch
                {
                    "filled" => BadgeVariant.Success,
                    "working" => BadgeVariant.Secondary,
                    _ => BadgeVariant.Default,
                };
                string statusText = o.Status switch
                {
                    "filled" => "Filled",
                    "working" => "Working",
                    _ => "Canceled",
                };

                var rowBtn = new UIButton
                {
                    Class = "flex flex-1 items-center gap-2 min-w-0 h-[44px] text-left text-[13px] cursor-pointer",
                    OnClick = _ => owner.SelectTicker(ticker, navigateToTrade: true),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-[2] min-w-[130px] items-center gap-2.5 min-w-0",
                            Children =
                            [
                                BuildBrandMark(ticker, 18),
                                new Div
                                {
                                    Class = "flex items-center gap-1 font-medium tabular-nums truncate",
                                    Children =
                                    [
                                        new Span { Class = isBuy ? "text-success" : "text-danger", Children = [new UIText(isBuy ? "Buy" : "Sell")] },
                                        new Span { Class = isCanceled ? "text-muted" : "text-foreground", Children = [new UIText(o.Shares.ToString(CultureInfo.InvariantCulture) + " " + ticker)] },
                                    ],
                                },
                            ],
                        },
                        new Span { Class = "hidden @[560px]:inline! w-[72px] text-muted", Children = [new UIText(string.Equals(o.Type, "limit", StringComparison.Ordinal) ? "Limit" : "Market")] },
                        new Span { Class = "w-[76px] text-right tabular-nums text-foreground", Children = [new UIText(FormatNumber(o.Price))] },
                        new Span { Class = "hidden @[560px]:inline! w-[92px] text-right tabular-nums text-foreground", Children = [new UIText(FormatCurrency(o.Price * o.Shares))] },
                        new Span { Class = "hidden @[900px]:inline! w-[68px] text-right tabular-nums text-muted", Children = [new UIText(o.Time)] },
                        new Div { Class = "w-[96px] flex justify-end", Children = [new Badge { Variant = statusVariant, Children = [new UIText(statusText)] }] },
                    ],
                };
                rowBtn.Attributes["type"] = "button";

                Node actionSlot;
                if (isWorking)
                {
                    var cancelBtn = new UIButton
                    {
                        Class = "inline-flex size-7 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => owner.CancelOrder(orderId),
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                    };
                    cancelBtn.Attributes["type"] = "button";
                    cancelBtn.Attributes["data-cancel-order"] = orderId;
                    cancelBtn.Attributes["aria-label"] = "Cancel " + o.Side + " " + o.Shares.ToString(CultureInfo.InvariantCulture) + " " + ticker;
                    actionSlot = new Div { Class = "w-[32px] flex justify-end", Children = [cancelBtn] };
                }
                else
                {
                    actionSlot = new Div { Class = "w-[32px]" };
                }

                list.Add(new Div
                {
                    Class = "flex items-center gap-2 border-b border-border-subtle px-2 hover:bg-surface-muted/60 transition-colors",
                    Children = [rowBtn, actionSlot],
                });
            }

            return new Div { Class = "flex flex-col", Children = list };
        }

        private static Node BuildActivityList(List<MarketActivityItem> items)
        {
            if (items.Count == 0)
            {
                return new Span
                {
                    Class = "py-5 px-2 text-[13px] text-muted",
                    Children = [new UIText("Nothing here yet.")],
                };
            }

            var groups = new List<(string Date, List<MarketActivityItem> Items)>();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (groups.Count > 0 && string.Equals(groups[^1].Date, item.Date, StringComparison.Ordinal))
                {
                    groups[^1].Items.Add(item);
                }
                else
                {
                    groups.Add((item.Date, [item]));
                }
            }

            var groupNodes = new NodeList();
            for (int g = 0; g < groups.Count; g++)
            {
                var (date, gItems) = groups[g];
                var itemNodes = new NodeList();
                for (int i = 0; i < gItems.Count; i++)
                {
                    var item = gItems[i];
                    string kindLabel = item.Kind switch
                    {
                        "trade" => "Trade",
                        "dividend" => "Dividend",
                        "interest" => "Interest",
                        _ => "Transfer",
                    };
                    bool isYield = item.Kind is "dividend" or "interest";

                    itemNodes.Add(new Div
                    {
                        Class = "flex items-center gap-3 rounded-[8px] px-2 py-2 min-h-[44px]",
                        Children =
                        [
                            new Span { Class = BlockParts.Cn("w-[72px] shrink-0 text-[12px]", isYield ? "text-success" : "text-secondary"), Children = [new UIText(kindLabel)] },
                            new Div
                            {
                                Class = "flex flex-1 flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText(item.Title)] },
                                    new Span { Class = "text-[12px] text-muted truncate", Children = [new UIText(item.Detail)] },
                                ],
                            },
                            new Span
                            {
                                Class = BlockParts.Cn("text-[13px] font-medium tabular-nums whitespace-nowrap", item.Amount >= 0 ? "text-success" : "text-foreground"),
                                Children = [new UIText(FormatSignedCurrency(item.Amount))],
                            },
                        ],
                    });
                }

                groupNodes.Add(new Div
                {
                    Class = "flex flex-col",
                    Children =
                    [
                        new Span { Class = "px-2 py-1.5 text-[12px] text-muted", Children = [new UIText(string.Equals(date, TodayLabel, StringComparison.Ordinal) ? "Today" : date)] },
                        new Div { Class = "flex flex-col", Children = itemNodes },
                    ],
                });
            }

            return new Div { Class = "flex flex-col gap-1", Children = groupNodes };
        }
    }

    private sealed partial class PositionDrawerLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            if (Owner._inspectedPositionTicker is null || !string.Equals(Owner._activePage, "positions", StringComparison.Ordinal))
            {
                return new Div { Class = "hidden" };
            }

            var acc = Owner.GetActiveAccount();
            var allPositions = Owner.ComputePositions(acc, sorted: false);
            MarketPositionRow? pos = null;
            for (int i = 0; i < allPositions.Count; i++)
            {
                if (string.Equals(allPositions[i].Symbol.Ticker, Owner._inspectedPositionTicker, StringComparison.Ordinal))
                {
                    pos = allPositions[i];
                    break;
                }
            }
            if (pos is null)
            {
                return new Div { Class = "hidden" };
            }

            // Compute official 62% / 38% tax lots
            int lot1Shares = Math.Max(1, (int)Math.Round(0.62 * pos.Shares));
            int lot2Shares = pos.Shares - lot1Shares;
            var lots = new List<(string Date, int Shares, double Cost)>();
            if (lot2Shares > 0)
            {
                double lot1Cost = Round2(0.94 * pos.Cost);
                double lot2Cost = Round2((pos.Cost * pos.Shares - 0.94 * pos.Cost * lot1Shares) / lot2Shares);
                lots.Add(("Mar 4, 2025", lot1Shares, lot1Cost));
                lots.Add(("Aug 19, 2025", lot2Shares, lot2Cost));
            }
            else
            {
                lots.Add(("Mar 4, 2025", lot1Shares, pos.Cost));
            }

            var lotNodes = new NodeList();
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                double lotGain = (pos.Price - lot.Cost) * lot.Shares;
                lotNodes.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 border-b border-border-subtle py-2.5 text-[13px]",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(lot.Shares.ToString(CultureInfo.InvariantCulture) + " shares")] },
                                new Span { Class = "text-[12px] text-muted", Children = [new UIText("Bought " + lot.Date + ", long term")] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-end text-[12.5px] tabular-nums",
                            Children =
                            [
                                new Span { Class = "text-foreground", Children = [new UIText(FormatCurrency(lot.Cost))] },
                                BuildDeltaNode(lotGain, null, isMoney: true),
                            ],
                        },
                    ],
                });
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => Owner.ClosePositionDrawer(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close position details";

            var drawer = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 z-20 flex w-[340px] max-w-full flex-col border-l border-border-subtle bg-surface shadow-floating",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 border-b border-border-subtle px-4 py-3 shrink-0",
                        Children =
                        [
                            BuildBrandMark(pos.Symbol.Ticker, 22),
                            new Div
                            {
                                Class = "flex flex-1 flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[14px] font-semibold text-foreground truncate", Children = [new UIText(pos.Symbol.Name)] },
                                    new Span { Class = "text-[12px] text-muted truncate", Children = [new UIText(pos.Shares.ToString(CultureInfo.InvariantCulture) + " shares of " + pos.Symbol.Ticker)] },
                                ],
                            },
                            closeBtn,
                        ],
                    },
                    new Div
                    {
                        Class = "flex-1 min-h-0 overflow-y-auto p-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-1.5 mb-4",
                                Children =
                                [
                                    new Span { Class = "text-[28px] font-semibold tracking-tight leading-none text-foreground tabular-nums", Children = [new UIText(FormatCurrency(pos.Value))] },
                                    BuildDeltaNode(pos.Gain, pos.GainPercent, isMoney: true, extraClass: "text-[14px] font-medium"),
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col",
                                Children =
                                [
                                    BuildFactRow("Today", BuildDeltaNode(pos.Day, pos.DayPercent, isMoney: true)),
                                    BuildFactRow("Average cost", new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(FormatCurrency(pos.Cost))] }),
                                    BuildFactRow("Cost basis", new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(FormatCurrency(pos.Cost * pos.Shares))] }),
                                    BuildFactRow("Last price", new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(FormatCurrency(pos.Price))] }),
                                    BuildFactRow("Share of portfolio", new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText((pos.Share * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%")] }),
                                ],
                            },
                            new Span { Class = "mt-5 mb-1 block text-[13px] font-semibold text-foreground", Children = [new UIText("Tax lots")] },
                            new Div { Class = "flex flex-col", Children = lotNodes },
                        ],
                    },
                    new Div
                    {
                        Class = "grid grid-cols-3 gap-2 border-t border-border-subtle p-3 shrink-0",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => Owner.SelectTicker(pos.Symbol.Ticker, navigateToTrade: true),
                                Children = [new UIText("View chart")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    Owner.SelectTicker(pos.Symbol.Ticker, navigateToTrade: false);
                                    Owner.SetOrderSide("sell");
                                    Owner.SetOrderShares(pos.Shares);
                                    Owner.ClosePositionDrawer();
                                },
                                Children = [new UIText("Sell")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    Owner.SelectTicker(pos.Symbol.Ticker, navigateToTrade: false);
                                    Owner.SetOrderSide("buy");
                                    Owner.SetOrderShares(10);
                                    Owner.ClosePositionDrawer();
                                },
                                Children = [new UIText("Buy more")],
                            },
                        ],
                    },
                ],
            };
            drawer.Attributes["data-slot"] = "arc-market-position-drawer";
            return drawer;
        }

        private static Div BuildFactRow(string label, Node value)
            => new()
            {
                Class = "flex items-center justify-between gap-3 border-b border-border-subtle min-h-[36px] text-[13px]",
                Children =
                [
                    new Span { Class = "text-secondary", Children = [new UIText(label)] },
                    value,
                ],
            };
    }

    private sealed partial class CompactOverlayLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            if (!Owner._compactSidebarOpen && !Owner._compactTicketOpen)
            {
                return new Div { Class = "hidden" };
            }

            if (Owner._compactSidebarOpen)
            {
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        Owner._compactSidebarOpen = false;
                        Bump(Owner._compactOverlayVersion);
                    },
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["aria-label"] = "Close navigation";

                var drawer = new Div
                {
                    Class = "flex w-[264px] max-w-[85%] h-full flex-col border-r border-border-subtle bg-surface shadow-floating",
                    OnClick = e => e.StopPropagation(),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between px-3 py-2 border-b border-border-subtle",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(BrandName)] },
                                closeBtn,
                            ],
                        },
                        SidebarLeaf.BuildSidebarContents(Owner),
                    ],
                };
                return new Div
                {
                    Class = "absolute inset-0 z-20 flex bg-scrim/40 @[840px]:hidden!",
                    OnClick = _ =>
                    {
                        Owner._compactSidebarOpen = false;
                        Bump(Owner._compactOverlayVersion);
                    },
                    Children = [drawer],
                };
            }

            var closeTicketBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    Owner._compactTicketOpen = false;
                    Bump(Owner._compactOverlayVersion);
                },
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeTicketBtn.Attributes["type"] = "button";
            closeTicketBtn.Attributes["aria-label"] = "Close order ticket";

            var ticketNodes = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between px-4 py-2 border-b border-border-subtle shrink-0",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Order ticket")] },
                        closeTicketBtn,
                    ],
                },
            };
            ticketNodes.AddRange(SidePaneLeaf.BuildSidePaneContents(Owner));

            var ticketDrawer = new Div
            {
                Class = "flex w-[320px] max-w-[85%] h-full flex-col border-l border-border-subtle bg-surface shadow-floating overflow-y-auto",
                OnClick = e => e.StopPropagation(),
                Children = ticketNodes,
            };
            return new Div
            {
                Class = "absolute inset-0 z-20 flex justify-end bg-scrim/40 @[1080px]:hidden!",
                OnClick = _ =>
                {
                    Owner._compactTicketOpen = false;
                    Bump(Owner._compactOverlayVersion);
                },
                Children = [ticketDrawer],
            };
        }
    }

    private sealed partial class SignedOutLeaf : Component
    {
        public MarketTerminal Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            if (!Owner._isSignedOut)
            {
                return new Div { Class = "hidden" };
            }

            var overlay = new Div
            {
                Class = "absolute inset-0 z-30 flex flex-col items-center justify-center gap-2 bg-surface p-6 text-center",
                Children =
                [
                    new Span { Class = "text-[16px] font-semibold text-foreground", Children = [new UIText("You are signed out")] },
                    new Span { Class = "mb-2 text-[13px] text-muted", Children = [new UIText("Prices are paused. Your orders stay as they were.")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Medium,
                        OnClick = _ => Owner.SetSignedOut(false),
                        Children = [new UIText("Sign in as " + UserName)],
                    },
                ],
            };
            overlay.Attributes["data-slot"] = "arc-market-signed-out";
            return overlay;
        }
    }

    // ----------------------------------------------------------------- Internal Mutable Storage & Keys

    private sealed class ChartBar(
        double open,
        double high,
        double low,
        double close,
        double volume,
        string label,
        string tick,
        int rank,
        bool isToday)
    {
        public double Open { get; set; } = open;
        public double High { get; set; } = high;
        public double Low { get; set; } = low;
        public double Close { get; set; } = close;
        public double Volume { get; set; } = volume;
        public string Label { get; } = label;
        public string Tick { get; } = tick;
        public int Rank { get; } = rank;
        public bool IsToday { get; } = isToday;
    }

    private sealed class MutableWatchlist(string id, string name, List<string> tickers)
    {
        public string Id { get; } = id;
        public string Name { get; } = name;
        public List<string> Tickers { get; } = tickers;
    }

    private sealed class MutableHolding(int shares, double cost)
    {
        public int Shares { get; set; } = shares;
        public double Cost { get; set; } = cost;
    }

    private sealed class MutableAccount(
        string id,
        string name,
        string detail,
        double buyingPower,
        Dictionary<string, MutableHolding> holdings,
        List<MarketAccountOrder> orders,
        List<MarketActivityItem> activity)
    {
        public string Id { get; } = id;
        public string Name { get; } = name;
        public string Detail { get; } = detail;
        public double BuyingPower { get; set; } = buyingPower;
        public Dictionary<string, MutableHolding> Holdings { get; } = holdings;
        public List<MarketAccountOrder> Orders { get; } = orders;
        public List<MarketActivityItem> Activity { get; } = activity;
    }

    private readonly record struct TextCacheKey(
        string Text,
        int FontSizeTenths,
        FontWeight Weight,
        int MaxWidthBucket,
        bool Tabular);
}
