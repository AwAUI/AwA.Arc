using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Natural-language database analytics card (1:1 fidelity rebuild of official <c>TKCode.Arc.AskYourData</c>)
/// engineered on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop
/// with strictly 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Question bar with source badge, natural-language input, and Ask / Stop circular action.</item>
///   <item>Collapsible Generated SQL panel with spinning/success/error/stopped status glyph, crossfading dialect/rows/duration meta, Copy → Check 1.9 s morph button, spring-rotated chevron, and syntax-highlighted streaming SQL reveal (140 ms per-chunk fades, Light/Dark OKLCH palette).</item>
///   <item>Running state with rolling tabular rows-scanned odometer over a 12-bar breathing skeleton (1.6 s sine).</item>
///   <item>Switchable Bar (stacked or grouped), Line, and Table result views in a fixed 200 px plot area with hover/keyboard column spotlight, dashed crosshair, ringed dots, and auto-flipping floating tooltip card.</item>
///   <item>Streaming AI narrative insight below the chart with 2-line reserved height and 140 ms per-chunk fades.</item>
///   <item>Full <see cref="GenerateSql"/>, <see cref="StreamSql"/>, <see cref="RunQuery"/>, <see cref="QueryHandler"/>, and <see cref="Simulation"/> support, Light/Dark OKLCH parity, <c>Full / Reduced / Off</c> motion compliance, and 100% backward compatibility.</item>
/// </list>
/// </summary>
public sealed partial class AskYourData : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly AskYourDataSource s_unnamedSource = new();

    private enum SimPhase : byte
    {
        None,
        Think,
        RevealSql,
        RunQuery,
        InsightDelay,
        RevealInsight,
    }

    // ---- Element Refs (zero-DOM-rebuild imperative updates) ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _probeRef = new();
    private readonly Ref<Element> _sourceNameRef = new();
    private readonly Ref<Element> _inputRef = new();
    private readonly Ref<Element> _askBtnRef = new();
    private readonly Ref<Element> _askArrowRef = new();
    private readonly Ref<Element> _askStopRef = new();
    private readonly Ref<Element> _sqlBlockRef = new();
    private readonly Ref<Element> _sqlToggleRef = new();
    private readonly Ref<Element> _sqlStatusSurfaceRef = new();
    private readonly Ref<Element> _sqlMetaSurfaceRef = new();
    private readonly Ref<Element> _copySqlBtnRef = new();
    private readonly Ref<Element> _copySqlSurfaceRef = new();
    private readonly Ref<Element> _sqlChevronSurfaceRef = new();
    private readonly Ref<Element> _sqlFoldRef = new();
    private readonly Ref<Element> _sqlSurfaceRef = new();
    private readonly Ref<Element> _stageStatusSurfaceRef = new();
    private readonly Ref<Element> _titleSurfaceRef = new();
    private readonly Ref<Element> _subtitleSurfaceRef = new();
    private readonly Ref<Element> _switchRef = new();
    private readonly Ref<Element> _barBtnRef = new();
    private readonly Ref<Element> _lineBtnRef = new();
    private readonly Ref<Element> _tableBtnRef = new();
    private readonly Ref<Element> _compactSwitchRef = new();
    private readonly Ref<Element> _compactBarBtnRef = new();
    private readonly Ref<Element> _compactLineBtnRef = new();
    private readonly Ref<Element> _compactTableBtnRef = new();
    private readonly Ref<Element> _suggestionsViewRef = new();
    private readonly Ref<Element> _suggestionsTitleRef = new();
    private readonly Ref<Element> _runningViewRef = new();
    private readonly Ref<Element> _rowsRowRef = new();
    private readonly Ref<Element> _rowsSurfaceRef = new();
    private readonly Ref<Element> _skeletonSurfaceRef = new();
    private readonly Ref<Element> _resultViewRef = new();
    private readonly Ref<Element> _legendSurfaceRef = new();
    private readonly Ref<Element> _chartSurfaceRef = new();
    private readonly Ref<Element> _tableSurfaceRef = new();
    private readonly Ref<Element> _insightSurfaceRef = new();
    private readonly Ref<Element> _errorViewRef = new();
    private readonly Ref<Element> _errorWellRef = new();
    private readonly Ref<Element> _errorSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // ---- Retained Rendering Engines ----
    private readonly AskYourDataChartEngine _chartEngine = new();
    private readonly AskYourDataTableEngine _tableEngine = new();
    private readonly AskYourDataLegendEngine _legendEngine = new();
    private readonly AskYourDataRevealEngine _sqlEngine = new(isSql: true);
    private readonly AskYourDataRevealEngine _insightEngine = new(isSql: false);
    private readonly AskYourDataSkeletonEngine _skeletonEngine = new();
    private readonly AskYourDataRowsEngine _rowsEngine = new();
    private readonly AskYourDataStatusGlyphEngine _sqlStatusEngine = new();
    private readonly AskYourDataStatusGlyphEngine _stageStatusEngine = new();
    private readonly AskYourDataCopyGlyphEngine _copyEngine = new();
    private readonly AskYourDataChevronEngine _chevronEngine = new();
    private readonly AskYourDataLabelSwapEngine _sqlMetaEngine = new(12f, FontWeight.Normal, isMuted: true);
    private readonly AskYourDataLabelSwapEngine _titleEngine = new(AskYourDataToken.TitleFontSize, FontWeight.Medium, isMuted: false);
    private readonly AskYourDataLabelSwapEngine _subtitleEngine = new(AskYourDataToken.SubtitleFontSize, FontWeight.Normal, isMuted: true);
    private readonly AskYourDataRevealEngine _errorEngine = new(isSql: false);

    // ---- Cached Delegates (zero per-frame delegate allocation) ----
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintProbe;
    private readonly Action<DrawingSurfacePaintContext> _paintSqlStatus;
    private readonly Action<DrawingSurfacePaintContext> _paintStageStatus;
    private readonly Action<DrawingSurfacePaintContext> _paintSqlMeta;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureSqlMeta;
    private readonly Action<DrawingSurfacePaintContext> _paintCopy;
    private readonly Action<DrawingSurfacePaintContext> _paintChevron;
    private readonly Action<DrawingSurfacePaintContext> _paintSql;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureSql;
    private readonly Action<DrawingSurfacePaintContext> _paintTitle;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureTitle;
    private readonly Action<DrawingSurfacePaintContext> _paintSubtitle;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureSubtitle;
    private readonly Action<DrawingSurfacePaintContext> _paintRows;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureRows;
    private readonly Action<DrawingSurfacePaintContext> _paintSkeleton;
    private readonly Action<DrawingSurfacePaintContext> _paintLegend;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureLegend;
    private readonly Action<DrawingSurfacePaintContext> _paintChart;
    private readonly Action<DrawingSurfacePaintContext> _paintTable;
    private readonly Action<DrawingSurfacePaintContext> _paintInsight;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureInsight;
    private readonly Action<DrawingSurfacePaintContext> _paintError;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureError;

    // ---- Run & Simulation State ----
    private AskYourDataSimulation? _defaultSimulation;
    private AskYourDataStage _stage = AskYourDataStage.Done;
    private AskYourDataResult? _result;
    private AskYourDataChartKind _view = AskYourDataChartKind.Bar;
    private string _questionText = string.Empty;
    private string _asked = string.Empty;
    private string _sql = string.Empty;
    private bool _sqlOpen;
    private bool? _sqlChoice;
    private bool _sqlWritten;
    private double _sqlFoldProgress;
    private string? _errorMessage;
    private AskYourDataErrorStage _errorStage;
    private long _rowsShown;
    private bool _compact;
    private string _lastAnnouncement = string.Empty;
    private bool _initialized;
    private int _runId;
    private CancellationTokenSource? _runCts;

    // Clock-driven simulation & reveal pacing (0 wall-clock timers, 100% deterministic in tests!)
    private SimPhase _simPhase = SimPhase.None;
    private double _simTimer;
    private int _simStep;
    private long _simTotalRows;
    private string _simPendingSql = string.Empty;
    private AskYourDataResult? _simPendingResult;
    private List<int>? _revealEnds;
    private int _revealCursor;
    private bool _revealIsSql;
    private bool _isSimulatedRun;

    // Single UIClock loop
    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    // Property backing fields
    private string _sourceName = "analytics";
    private bool _sourceNameExplicit;
    private string _dialect = "PostgreSQL";
    private bool _dialectExplicit;
    private string? _questionProp;
    private AskYourDataSource? _sourceProp;
    private AskYourDataSimulation? _simulationProp;
    private bool _simulationExplicit;
    private IReadOnlyList<string>? _suggestionsProp;
    private AskYourDataResult? _initialResultProp;
    private AskYourDataStage? _initialStageProp;
    private AskYourDataChartKind? _chartProp;
    private AskYourDataChartKind _defaultChart = AskYourDataChartKind.Bar;
    private bool? _autoRunProp;
    private bool _keepSqlOpen;
    private AskYourDataLabels? _customLabels;
    private AskYourDataLabels? _engineLabels;
    private ArcMotionLevel? _motionLevelOverride;

    private int _buildCount;

    public AskYourData()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _paintProbe = static _ => { };
        _paintSqlStatus = ctx => _sqlStatusEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens());
        _paintStageStatus = ctx => _stageStatusEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens());
        _paintSqlMeta = ctx => _sqlMetaEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureSqlMeta = ctx => _sqlMetaEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), AvailWidth(ctx));
        _paintCopy = ctx => _copyEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens());
        _paintChevron = ctx => _chevronEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens());
        _paintSql = ctx => _sqlEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureSql = ctx => _sqlEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), AvailWidth(ctx));
        _paintTitle = ctx => _titleEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureTitle = ctx => _titleEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), AvailWidth(ctx));
        _paintSubtitle = ctx => _subtitleEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureSubtitle = ctx => _subtitleEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), AvailWidth(ctx));
        _paintRows = ctx => _rowsEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureRows = ctx => _rowsEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens());
        _paintSkeleton = ctx => _skeletonEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        _paintLegend = ctx => _legendEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureLegend = ctx => _legendEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), AvailWidth(ctx));
        _paintChart = ctx => _chartEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _paintTable = ctx => _tableEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _paintInsight = ctx => _insightEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureInsight = ctx => _insightEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), AvailWidth(ctx));
        _paintError = ctx => _errorEngine.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens());
        _measureError = ctx => _errorEngine.Measure(ctx.TextEngine, ArcThemeManager.PeekTokens(), AvailWidth(ctx));
    }

    private static float AvailWidth(in DrawingSurfaceMeasureContext ctx)
        => ctx.Constraints.Width.IsDefinite ? ctx.Constraints.Width.Value : float.PositiveInfinity;

    // ------------------------------------------------------------------ Public Properties (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Legacy/convenience database name shown in the field (default <c>"analytics"</c>).</summary>
    public string SourceName
    {
        get => _sourceNameExplicit ? _sourceName : (EffectiveSource.Name.Length > 0 ? EffectiveSource.Name : _sourceName);
        set
        {
            _sourceNameExplicit = true;
            _sourceName = value ?? string.Empty;
            if (IsMounted) SyncAllImperative(animate: false);
        }
    }

    /// <summary>Legacy/convenience SQL dialect shown in the SQL metadata (default <c>"PostgreSQL"</c>).</summary>
    public string Dialect
    {
        get => _dialectExplicit ? _dialect : (EffectiveSource.Dialect ?? _dialect);
        set
        {
            _dialectExplicit = true;
            _dialect = value ?? string.Empty;
            if (IsMounted) SyncAllImperative(animate: false);
        }
    }

    /// <summary>The question in the field. Null uses the simulation's question.</summary>
    public string? Question
    {
        get => _questionProp ?? _questionText;
        set
        {
            _questionProp = value;
            _questionText = value ?? string.Empty;
            if (IsMounted) SyncInputAndAskButton();
        }
    }

    /// <summary>Placeholder of the empty question field.</summary>
    public string Placeholder { get; set; } = "Ask a question about your data";

    /// <summary>Database metadata (name, dialect, optional mark). Null uses simulation's source or <see cref="SourceName"/>/<see cref="Dialect"/>.</summary>
    public AskYourDataSource? Source
    {
        get => _sourceProp;
        set
        {
            _sourceProp = value;
            if (IsMounted) SyncAllImperative(animate: false);
        }
    }

    /// <summary>Starter prompt suggestions. Null uses simulation's suggestions; empty list hides them.</summary>
    public IReadOnlyList<string>? Suggestions
    {
        get => _suggestionsProp;
        set
        {
            _suggestionsProp = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Optional pre-populated analytics result shown immediately on mount.</summary>
    public AskYourDataResult? InitialResult
    {
        get => _initialResultProp;
        set
        {
            _initialResultProp = value;
            if (IsMounted && value is not null)
            {
                ShowResultImmediate(value);
            }
        }
    }

    /// <summary>Optional initial stage override (e.g. <see cref="AskYourDataStage.Idle"/> to start on the empty prompt state).</summary>
    public AskYourDataStage? InitialStage
    {
        get => _initialStageProp;
        set => _initialStageProp = value;
    }

    /// <summary>Built-in/custom simulation played when no SQL/query delegates are wired.</summary>
    public AskYourDataSimulation? Simulation
    {
        get => _simulationProp;
        set
        {
            _simulationExplicit = true;
            _simulationProp = value;
            if (IsMounted && GenerateSql is null && StreamSql is null && RunQuery is null)
            {
                ResetToIdle();
                if (EffectiveAutoRun) Ask();
            }
        }
    }

    /// <summary>Legacy synchronous query handler (100% preserved).</summary>
    public Func<string, AskYourDataResult>? QueryHandler { get; set; }

    /// <summary>Async SQL generator returning the complete SQL string (revealed 4 tokens / 34 ms).</summary>
    public Func<AskYourDataSqlRequest, Task<string>>? GenerateSql { get; set; }

    /// <summary>Async streaming SQL generator yielding incremental chunks (takes precedence over <see cref="GenerateSql"/>).</summary>
    public Func<AskYourDataSqlRequest, IAsyncEnumerable<string>>? StreamSql { get; set; }

    /// <summary>Async read-only query executor reporting row scan progress and returning the chartable result.</summary>
    public Func<AskYourDataQueryRequest, Task<AskYourDataResult>>? RunQuery { get; set; }

    /// <summary>Controlled chart view override; null lets each result pick its own chart or <see cref="DefaultChart"/>.</summary>
    public AskYourDataChartKind? Chart
    {
        get => _chartProp;
        set
        {
            _chartProp = value;
            if (value is { } kind && kind != _view)
            {
                SetChart(kind);
            }
        }
    }

    /// <summary>Default visualization when a result does not specify one.</summary>
    public AskYourDataChartKind DefaultChart
    {
        get => _defaultChart;
        set => _defaultChart = value;
    }

    /// <summary>Whether to auto-run on mount when using a <see cref="Simulation"/>. Null defaults to true for explicit simulations without wired delegates.</summary>
    public bool? AutoRun
    {
        get => _autoRunProp;
        set => _autoRunProp = value;
    }

    /// <summary>Keeps the SQL panel open after the query starts instead of auto-folding.</summary>
    public bool KeepSqlOpen
    {
        get => _keepSqlOpen;
        set => _keepSqlOpen = value;
    }

    /// <summary>Localizable labels and formatters.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AskYourDataLabels Labels
    {
        get => _customLabels ?? AskYourDataLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _customLabels = value;
            if (IsMounted)
            {
                _ = _customLabels is null ? AskYourDataLabels.FromLocalization(ArcLocalization.ResolveManager(this)) : null;
                SyncEngineLabels(EffectiveLabels);
                SyncAllImperative(animate: false);
            }
        }
    }

    /// <summary>Optional motion level override for testing or demo playgrounds.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    SettleAllAnimations();
                }
                UpdateClock();
            }
        }
    }

    /// <summary>Called once mounted so callers/tests can invoke imperative APIs directly.</summary>
    public Action<AskYourData>? OnReady { get; set; }

    /// <summary>Called when a query result is ready (legacy signature preserved).</summary>
    public Action<AskYourDataResult>? OnResultReady { get; set; }

    /// <summary>Detailed result-ready callback receiving <c>(result, question, sql)</c>.</summary>
    public Action<AskYourDataResult, string, string>? OnResultReadyDetail { get; set; }

    /// <summary>Called when SQL generation or query execution fails (not on user Stop).</summary>
    public Action<Exception, string, AskYourDataErrorStage>? OnFailed { get; set; }

    /// <summary>Called when the user switches between Bar, Line, and Table views.</summary>
    public Action<AskYourDataChartKind>? OnChartChanged { get; set; }

    /// <summary>Called when the question text changes.</summary>
    public Action<string>? OnQuestionChanged { get; set; }

    /// <summary>Called when <see cref="Stage"/> transitions.</summary>
    public Action<AskYourDataStage>? OnStageChanged { get; set; }

    /// <summary>Called when the user clicks Copy SQL.</summary>
    public Action<string>? OnCopySql { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only Live State ----
    public AskYourDataStage Stage => _stage;
    public AskYourDataResult? Result => _result;
    public string Sql => _sql;
    public AskYourDataChartKind DisplayedChart => _view;
    public bool IsSqlOpen => _sqlOpen;
    public bool IsCompact => _compact;
    public long RowsScanned => _rowsShown;
    public string Announcement => _lastAnnouncement;

    // ---- Internal Testability & Performance Metrics ----
    internal int BuildCount => _buildCount;
    internal int ChartPaintCount => _chartEngine.PaintCount;
    internal int TablePaintCount => _tableEngine.PaintCount;
    internal int SqlPaintCount => _sqlEngine.PaintCount;
    internal int InsightPaintCount => _insightEngine.PaintCount;
    internal int SkeletonPaintCount => _skeletonEngine.PaintCount;
    internal bool HasActiveTimer => _frameTimer is not null;
    internal bool IsAnimating => NeedsClock();
    internal double ChartBuildProgress => _chartEngine.BuildProgress;
    internal int? ChartActiveIndex => _chartEngine.ActiveIndex;
    internal bool ChartTooltipOnRight => _chartEngine.TooltipOnRight;
    internal int ChartLabelStride => _chartEngine.LabelStride;
    internal double ChartAxisTop => _chartEngine.AxisTop;
    internal int SqlRevealedLength => _sqlEngine.RevealedLength;
    internal int InsightRevealedLength => _insightEngine.RevealedLength;
    internal int SqlFadingCount => _sqlEngine.FadingCount;
    internal int InsightFadingCount => _insightEngine.FadingCount;
    internal double SqlFoldProgress => _sqlFoldProgress;
    internal bool IsCopyConfirmed => _copyEngine.IsConfirmed;

    internal bool Working => _stage is AskYourDataStage.Writing or AskYourDataStage.Running;

    internal AskYourDataSimulation? EffectiveSimulation
    {
        get
        {
            if (_simulationExplicit) return _simulationProp;
            if (GenerateSql is not null || StreamSql is not null || RunQuery is not null) return null;
            if (_initialStageProp == AskYourDataStage.Idle && QueryHandler is null) return null;
            return _defaultSimulation ??= AskYourDataSimulation.CreateDefault();
        }
    }

    internal bool IsSimulated =>
        EffectiveSimulation is not null && GenerateSql is null && StreamSql is null && RunQuery is null && QueryHandler is null;

    internal bool CanAsk =>
        QueryHandler is not null
        || ((GenerateSql is not null || StreamSql is not null || EffectiveSimulation is not null)
            && (RunQuery is not null || EffectiveSimulation is not null));

    internal string EffectiveQuestion =>
        !string.IsNullOrEmpty(_questionText) ? _questionText : (_questionProp ?? EffectiveSimulation?.Question ?? string.Empty);

    internal AskYourDataSource EffectiveSource
    {
        get
        {
            if (_sourceProp is not null) return _sourceProp;
            if (_sourceNameExplicit || _dialectExplicit)
            {
                return new AskYourDataSource { Name = _sourceName, Dialect = _dialect };
            }
            if (EffectiveSimulation?.Source is { } simSrc) return simSrc;
            if (_initialStageProp == AskYourDataStage.Idle && _simulationExplicit && _simulationProp is null)
            {
                return s_unnamedSource;
            }
            return new AskYourDataSource { Name = _sourceName, Dialect = _dialect };
        }
    }

    internal IReadOnlyList<string> EffectiveSuggestions =>
        _suggestionsProp ?? EffectiveSimulation?.Suggestions ?? Array.Empty<string>();

    internal bool EffectiveAutoRun =>
        CanAsk && (_autoRunProp ?? (_simulationExplicit && _simulationProp is not null && GenerateSql is null && StreamSql is null && RunQuery is null));

    internal ArcMotionLevel EffectiveMotionLevel =>
        _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private AskYourDataLabels EffectiveLabels =>
        _customLabels ?? AskYourDataLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private void SyncEngineLabels(AskYourDataLabels labels)
    {
        if (ReferenceEquals(_engineLabels, labels)) return;
        _engineLabels = labels;
        if (!_initialized) return;
        _chartEngine.Configure(_result, _view == AskYourDataChartKind.Line ? AskYourDataChartKind.Line : AskYourDataChartKind.Bar, labels);
        _tableEngine.Configure(_result, labels);
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        ArcThemeManager.Changed += _onThemeChanged;
        InitializeInitialState();
        SyncAllImperative(animate: false);
        OnReady?.Invoke(this);
        if (_stage == AskYourDataStage.Idle && EffectiveAutoRun && !string.IsNullOrWhiteSpace(EffectiveQuestion))
        {
            Ask();
        }
        else
        {
            UpdateClock();
        }
    }

    protected override void OnUnmount()
    {
        ArcThemeManager.Changed -= _onThemeChanged;
        CancelActiveRun();
        StopClock();
    }

    private void InitializeInitialState()
    {
        if (_initialized) return;
        _initialized = true;
        _engineLabels = EffectiveLabels;

        bool hasCustomPipeline = _simulationExplicit || GenerateSql is not null || StreamSql is not null || RunQuery is not null;

        if (_initialResultProp is { } initRes)
        {
            _questionText = _questionProp ?? initRes.Title;
            _asked = _questionText;
            _result = initRes;
            _sql = initRes.Sql ?? string.Empty;
            _sqlWritten = _sql.Length > 0;
            _stage = initRes.HasData ? AskYourDataStage.Done : AskYourDataStage.Empty;
            _view = _chartProp ?? initRes.Chart ?? _defaultChart;
            _sqlOpen = _keepSqlOpen;
            _sqlFoldProgress = _sqlOpen ? 1.0 : 0.0;
            _sqlEngine.SetText(_sql, _sql.Length);
            _insightEngine.SetText(initRes.Insight ?? string.Empty, (initRes.Insight ?? string.Empty).Length);
            _chartEngine.Configure(initRes, _view == AskYourDataChartKind.Line ? AskYourDataChartKind.Line : AskYourDataChartKind.Bar, EffectiveLabels);
            _chartEngine.SnapBuildComplete();
            _tableEngine.Configure(initRes, EffectiveLabels);
            _legendEngine.SetResult(initRes);
            _chevronEngine.SetOpen(_sqlOpen, ArcMotionLevel.Off);
            return;
        }

        if (_initialStageProp == AskYourDataStage.Idle || hasCustomPipeline)
        {
            _questionText = _questionProp ?? EffectiveSimulation?.Question ?? string.Empty;
            _stage = AskYourDataStage.Idle;
            _view = _chartProp ?? _defaultChart;
            _sqlOpen = false;
            _sqlFoldProgress = 0.0;
            _chevronEngine.SetOpen(false, ArcMotionLevel.Off);
            return;
        }

        // Default bare `new AskYourData()` opens on the default charted result for 100% backward compatibility
        var defSim = EffectiveSimulation ?? AskYourDataSimulation.CreateDefault();
        var defAns = defSim.Answers![0];
        var defRes = defAns.Result!;
        _questionText = _questionProp ?? defSim.Question ?? defRes.Title;
        _asked = _questionText;
        _result = defRes;
        _sql = defRes.Sql;
        _sqlWritten = true;
        _stage = AskYourDataStage.Done;
        _view = _chartProp ?? defRes.Chart ?? _defaultChart;
        _sqlOpen = _keepSqlOpen;
        _sqlFoldProgress = _sqlOpen ? 1.0 : 0.0;
        _sqlEngine.SetText(_sql, _sql.Length);
        _insightEngine.SetText(defRes.Insight ?? string.Empty, (defRes.Insight ?? string.Empty).Length);
        _chartEngine.Configure(defRes, _view == AskYourDataChartKind.Line ? AskYourDataChartKind.Line : AskYourDataChartKind.Bar, EffectiveLabels);
        _chartEngine.SnapBuildComplete();
        _tableEngine.Configure(defRes, EffectiveLabels);
        _legendEngine.SetResult(defRes);
        _chevronEngine.SetOpen(_sqlOpen, ArcMotionLevel.Off);
    }

    // ------------------------------------------------------------------ Public Imperative API

    /// <summary>Asks the current question. Cancels any run in progress first.</summary>
    public void Ask()
    {
        if (!CanAsk) return;
        string q = EffectiveQuestion.Trim();
        if (q.Length == 0) return;
        StartRun(q);
    }

    /// <summary>Sets the question and asks it immediately.</summary>
    public void Ask(string question)
    {
        _questionText = question ?? string.Empty;
        _questionProp = _questionText;
        OnQuestionChanged?.Invoke(_questionText);
        if (IsMounted) SyncInputAndAskButton();
        Ask();
    }

    /// <summary>Stops an active run; cancels SQL generation/query and transitions to <see cref="AskYourDataStage.Stopped"/>.</summary>
    public void Stop()
    {
        if (!Working) return;
        CancelActiveRun();
        if (_stage == AskYourDataStage.Writing && _sqlEngine.RevealedLength < _sqlEngine.FullText.Length)
        {
            string shown = _sqlEngine.FullText[.._sqlEngine.RevealedLength];
            _sql = shown;
            _sqlEngine.SetText(shown, shown.Length);
        }
        SetStage(AskYourDataStage.Stopped);
        _skeletonEngine.SetActive(false);
        SyncAllImperative(animate: true);
        Announce(EffectiveLabels.Stopped);
        UpdateClock();
    }

    /// <summary>Cancels any active run and returns to <see cref="AskYourDataStage.Idle"/>.</summary>
    public void ResetToIdle()
    {
        CancelActiveRun();
        _asked = string.Empty;
        _sqlChoice = null;
        _sqlWritten = false;
        _errorMessage = null;
        _rowsShown = 0;
        _result = null;
        _sql = string.Empty;
        _sqlEngine.SetText(string.Empty, 0);
        _insightEngine.SetText(string.Empty, 0);
        _rowsEngine.Reset();
        _skeletonEngine.SetActive(false);
        _chartEngine.Configure(null, AskYourDataChartKind.Bar, EffectiveLabels);
        _tableEngine.Configure(null, EffectiveLabels);
        _legendEngine.SetResult(null);
        SetStage(AskYourDataStage.Idle);
        SetSqlOpenCore(false, userChoice: false);
        SyncAllImperative(animate: false);
        UpdateClock();
    }

    /// <summary>Switches the active visualization view (Bar / Line / Table).</summary>
    public void SetChart(AskYourDataChartKind kind)
    {
        if (_view == kind) return;
        _view = kind;
        if (kind != AskYourDataChartKind.Table)
        {
            _chartEngine.Configure(_result, kind, EffectiveLabels);
            _chartEngine.Replay(EffectiveMotionLevel);
        }
        OnChartChanged?.Invoke(kind);
        SyncChartViewImperative();
        UpdateClock();
    }

    /// <summary>Opens or closes the Generated SQL disclosure drawer.</summary>
    public void SetSqlOpen(bool open)
    {
        SetSqlOpenCore(open, userChoice: true);
    }

    /// <summary>Toggles the Generated SQL disclosure drawer.</summary>
    public void ToggleSql()
    {
        SetSqlOpenCore(!_sqlOpen, userChoice: true);
    }

    /// <summary>Copies the current SQL and triggers the 1.9 s Copy → Check morph.</summary>
    public void CopySql()
    {
        if (string.IsNullOrEmpty(_sql)) return;
        OnCopySql?.Invoke(_sql);
        _copyEngine.Trigger(EffectiveMotionLevel);
        InvalidateSurface(_copySqlSurfaceRef);
        UpdateClock();
    }

    /// <summary>Moves the chart spotlight &amp; tooltip to a category index (or clears when null).</summary>
    public void SetActiveCategory(int? index)
    {
        if (!_chartEngine.SetActive(index)) return;
        InvalidateSurface(_chartSurfaceRef);
        if (_result is { HasData: true } res && _chartEngine.ActiveIndex is { } active)
        {
            Announce(AskYourDataFormat.Readout(res, active, _chartEngine.Format, EffectiveLabels));
        }
    }

    // ------------------------------------------------------------------ Run Orchestration

    private void CancelActiveRun()
    {
        _runId++;
        _runCts?.Cancel();
        _runCts?.Dispose();
        _runCts = null;
        _simPhase = SimPhase.None;
        _revealEnds = null;
    }

    private void StartRun(string question)
    {
        CancelActiveRun();
        int run = _runId;
        _asked = question;
        _sqlChoice = null;
        _sqlWritten = false;
        _errorMessage = null;
        _rowsShown = 0;
        _result = null;
        _sql = string.Empty;
        _sqlEngine.SetText(string.Empty, 0);
        _insightEngine.SetText(string.Empty, 0);
        _rowsEngine.Reset();
        _copyEngine.Reset();
        _chartEngine.Configure(null, AskYourDataChartKind.Bar, EffectiveLabels);
        _tableEngine.Configure(null, EffectiveLabels);
        _legendEngine.SetResult(null);

        SetStage(AskYourDataStage.Writing);
        _skeletonEngine.SetActive(true);
        SetSqlOpenCore(true, userChoice: false);
        SyncAllImperative(animate: true);
        Announce(EffectiveLabels.WritingSql);

        // Synchronous legacy QueryHandler path
        if (QueryHandler is { } handler && GenerateSql is null && StreamSql is null && RunQuery is null)
        {
            _isSimulatedRun = false;
            try
            {
                var res = handler(question);
                _simPendingSql = res.Sql ?? string.Empty;
                _simPendingResult = res;
                _simTotalRows = Math.Max(res.RowCount ?? 240, 240);
                if (Root?.Clock is null || EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    _sql = _simPendingSql;
                    _sqlWritten = true;
                    _sqlEngine.SetText(_sql, _sql.Length);
                    CompleteRunWithResult(res, question, _sql, simulated: false);
                }
                else
                {
                    _simPhase = SimPhase.Think;
                    _simTimer = 0.0;
                    UpdateClock();
                }
            }
            catch (Exception ex)
            {
                FailRun(ex, AskYourDataErrorStage.Query, question, run);
            }
            return;
        }

        // Pure built-in / custom Simulation path (100% clock-driven, zero Task.Delay!)
        if (GenerateSql is null && StreamSql is null && RunQuery is null && EffectiveSimulation is { } sim)
        {
            _isSimulatedRun = true;
            _simPendingSql = sim.SqlFor(question);
            _simPendingResult = sim.ResultFor(question);
            _simTotalRows = sim.ScannedFor(question);
            _simStep = 0;
            _simTimer = 0.0;

            if (Root?.Clock is null)
            {
                _sql = _simPendingSql;
                _sqlWritten = true;
                _sqlEngine.SetText(_sql, _sql.Length);
                CompleteRunWithResult(_simPendingResult, question, _sql, simulated: true);
                return;
            }

            _simPhase = SimPhase.Think;
            UpdateClock();
            return;
        }

        // Real async delegates path
        _isSimulatedRun = false;
        var cts = new CancellationTokenSource();
        _runCts = cts;
        _ = RunAsyncPipeline(question, run, cts.Token);
        UpdateClock();
    }

    private async Task RunAsyncPipeline(string question, int run, CancellationToken token)
    {
        string sql = string.Empty;
        try
        {
            var sqlReq = new AskYourDataSqlRequest(question, EffectiveSource, token);
            if (StreamSql is { } stream)
            {
                await foreach (string chunk in stream(sqlReq).WithCancellation(token))
                {
                    if (run != _runId || token.IsCancellationRequested) return;
                    if (string.IsNullOrEmpty(chunk)) continue;
                    _sql += chunk;
                    _sqlEngine.Append(chunk);
                    _sqlEngine.RevealTo(_sqlEngine.FullText.Length, fade: EffectiveMotionLevel == ArcMotionLevel.Full);
                    InvalidateSurface(_sqlSurfaceRef, relayout: true);
                    SyncSqlCopyButton();
                    UpdateClock();
                }
                sql = _sql;
            }
            else if (GenerateSql is { } generate)
            {
                sql = await generate(sqlReq) ?? string.Empty;
                if (run != _runId || token.IsCancellationRequested) return;
                _sql = sql;
                _sqlEngine.SetText(sql, sql.Length);
                InvalidateSurface(_sqlSurfaceRef, relayout: true);
            }
            else if (EffectiveSimulation is { } sim)
            {
                sql = sim.SqlFor(question);
                _sql = sql;
                _sqlEngine.SetText(sql, sql.Length);
                InvalidateSurface(_sqlSurfaceRef, relayout: true);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || run != _runId)
        {
            return;
        }
        catch (Exception ex)
        {
            FailRun(ex, AskYourDataErrorStage.Sql, question, run);
            return;
        }

        if (run != _runId || token.IsCancellationRequested) return;

        _sqlWritten = true;
        _sqlEngine.RevealAll();
        SetStage(AskYourDataStage.Running);
        if (!_keepSqlOpen && _sqlChoice is null)
        {
            SetSqlOpenCore(false, userChoice: false);
        }
        SyncAllImperative(animate: true);
        Announce(EffectiveLabels.RunningQuery);
        UpdateClock();

        AskYourDataResult result;
        try
        {
            if (RunQuery is { } runQuery)
            {
                var qReq = new AskYourDataQueryRequest(sql, question, token, (rows, total) => ReportProgressCore(run, rows, total));
                result = await runQuery(qReq);
            }
            else
            {
                result = EffectiveSimulation!.ResultFor(question);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || run != _runId)
        {
            return;
        }
        catch (Exception ex)
        {
            FailRun(ex, AskYourDataErrorStage.Query, question, run);
            return;
        }

        if (run != _runId || token.IsCancellationRequested) return;
        CompleteRunWithResult(result, question, sql, simulated: false);
    }

    private void ReportProgressCore(int run, long rows, long? total)
    {
        if (run != _runId || _stage != AskYourDataStage.Running) return;
        _rowsShown = Math.Max(0, rows);
        _rowsEngine.SetTarget(_rowsShown, total, EffectiveMotionLevel);
        InvalidateSurface(_rowsSurfaceRef, relayout: true);
        UpdateClock();
    }

    private void FailRun(Exception ex, AskYourDataErrorStage errorStage, string question, int run)
    {
        if (run != _runId) return;
        _simPhase = SimPhase.None;
        _errorStage = errorStage;
        _errorMessage = ex.Message;
        _sqlEngine.RevealAll();
        _errorEngine.SetText(_errorMessage ?? string.Empty, (_errorMessage ?? string.Empty).Length);
        _skeletonEngine.SetActive(false);
        SetStage(AskYourDataStage.Error);
        SyncAllImperative(animate: true);
        var (title, _) = ComputeHeader();
        Announce(title + ". " + ex.Message);
        OnFailed?.Invoke(ex, question, errorStage);
        UpdateClock();
    }

    private void ShowResultImmediate(AskYourDataResult result)
    {
        CancelActiveRun();
        _asked = result.Title;
        _sql = result.Sql ?? string.Empty;
        _sqlWritten = _sql.Length > 0;
        _sqlEngine.SetText(_sql, _sql.Length);
        CompleteRunWithResult(result, _asked, _sql, simulated: false);
    }

    private void CompleteRunWithResult(AskYourDataResult result, string question, string sql, bool simulated)
    {
        _result = result;
        _skeletonEngine.SetActive(false);

        if (!result.HasData)
        {
            _simPhase = SimPhase.None;
            SetStage(AskYourDataStage.Empty);
            _chartEngine.Configure(null, AskYourDataChartKind.Bar, EffectiveLabels);
            _tableEngine.Configure(null, EffectiveLabels);
            _legendEngine.SetResult(null);
            SyncAllImperative(animate: true);
            Announce(EffectiveLabels.NoData + (simulated ? ". " + EffectiveLabels.Simulated : string.Empty));
            UpdateClock();
            return;
        }

        _view = _chartProp ?? result.Chart ?? _defaultChart;
        string insight = result.Insight ?? string.Empty;
        bool streamInsight = EffectiveMotionLevel == ArcMotionLevel.Full && insight.Length > 0 && Root?.Clock is not null;
        _insightEngine.SetText(insight, streamInsight ? 0 : insight.Length);

        _chartEngine.Configure(result, _view == AskYourDataChartKind.Line ? AskYourDataChartKind.Line : AskYourDataChartKind.Bar, EffectiveLabels);
        _chartEngine.Replay(EffectiveMotionLevel);
        _tableEngine.Configure(result, EffectiveLabels);
        _legendEngine.SetResult(result);

        SetStage(AskYourDataStage.Done);
        SyncAllImperative(animate: true);

        if (streamInsight)
        {
            _simPhase = SimPhase.InsightDelay;
            _simTimer = 0.0;
        }
        else
        {
            _simPhase = SimPhase.None;
        }

        // Accessibility announcement
        var sb = new StringBuilder(result.Title.TrimEnd('.'));
        if (result.RowCount is { } rows) sb.Append(". ").Append(EffectiveLabels.Rows(rows).TrimEnd('.'));
        if (insight.Length > 0) sb.Append(". ").Append(insight.TrimEnd('.'));
        if (simulated) sb.Append(". ").Append(EffectiveLabels.Simulated.TrimEnd('.'));
        sb.Append('.');
        Announce(sb.ToString());

        OnResultReady?.Invoke(result);
        OnResultReadyDetail?.Invoke(result, question, sql);
        UpdateClock();
    }

    private void SetStage(AskYourDataStage next)
    {
        if (_stage == next) return;
        _stage = next;
        OnStageChanged?.Invoke(next);
    }

    private void SetSqlOpenCore(bool open, bool userChoice)
    {
        if (userChoice) _sqlChoice = open;
        _sqlOpen = open;
        var motion = EffectiveMotionLevel;
        _chevronEngine.SetOpen(open, motion);
        if (motion != ArcMotionLevel.Full)
        {
            _sqlFoldProgress = open ? 1.0 : 0.0;
        }
        if (IsMounted)
        {
            SyncSqlFoldImperative();
            InvalidateSurface(_sqlChevronSurfaceRef);
            UpdateClock();
        }
    }

    // ------------------------------------------------------------------ Single UIClock Loop (0 idle timers!)

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        var motion = EffectiveMotionLevel;
        if (_simPhase != SimPhase.None) return true;
        if (_sqlStatusEngine.IsAnimating(motion) || _stageStatusEngine.IsAnimating(motion)) return true;
        if (_skeletonEngine.IsAnimating(motion)) return true;
        if (_rowsEngine.IsAnimating(motion)) return true;
        if (_chartEngine.IsAnimating(motion)) return true;
        if (_sqlEngine.IsAnimating(motion) || _insightEngine.IsAnimating(motion)) return true;
        if (_copyEngine.IsAnimating(motion)) return true;
        if (_chevronEngine.IsAnimating(motion)) return true;
        if (_sqlMetaEngine.IsAnimating(motion) || _titleEngine.IsAnimating(motion) || _subtitleEngine.IsAnimating(motion)) return true;
        double foldTarget = _sqlOpen ? 1.0 : 0.0;
        if (motion == ArcMotionLevel.Full && Math.Abs(_sqlFoldProgress - foldTarget) > 0.002) return true;
        return false;
    }

    private void UpdateClock()
    {
        if (!IsMounted)
        {
            StopClock();
            return;
        }
        if (NeedsClock())
        {
            if (_frameTimer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StopClock()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void SettleAllAnimations()
    {
        _sqlEngine.RevealAll();
        _insightEngine.RevealAll();
        _chartEngine.SnapBuildComplete();
        _sqlFoldProgress = _sqlOpen ? 1.0 : 0.0;
        _chevronEngine.SetOpen(_sqlOpen, ArcMotionLevel.Off);
        if (_simPhase is SimPhase.InsightDelay or SimPhase.RevealInsight)
        {
            _simPhase = SimPhase.None;
            _revealEnds = null;
        }
        SyncSqlFoldImperative();
        InvalidateAllSurfaces();
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            _hasClock = false;
            return;
        }

        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                double raw = (now - _lastClock).TotalSeconds;
                dt = raw > 0.0 ? Math.Min(raw, 0.1) : 0.016;
            }
            _lastClock = now;
            _hasClock = true;
        }

        var motion = EffectiveMotionLevel;

        // 1. Advance clock-driven simulation / reveal pacing
        StepSimulation(dt, motion);

        // 2. Advance retained engines & invalidate only dirty surfaces
        if (_sqlStatusEngine.Step(dt, motion)) InvalidateSurface(_sqlStatusSurfaceRef);
        if (_stageStatusEngine.Step(dt, motion)) InvalidateSurface(_stageStatusSurfaceRef);
        if (_skeletonEngine.Step(dt, motion)) InvalidateSurface(_skeletonSurfaceRef);
        if (_rowsEngine.Step(dt, motion)) InvalidateSurface(_rowsSurfaceRef);
        if (_chartEngine.Step(dt, motion)) InvalidateSurface(_chartSurfaceRef);
        if (_sqlEngine.Step(dt, motion)) InvalidateSurface(_sqlSurfaceRef);
        if (_insightEngine.Step(dt, motion)) InvalidateSurface(_insightSurfaceRef);
        if (_copyEngine.Step(dt, motion)) InvalidateSurface(_copySqlSurfaceRef);
        if (_chevronEngine.Step(dt, motion)) InvalidateSurface(_sqlChevronSurfaceRef);
        if (_sqlMetaEngine.Step(dt, motion)) InvalidateSurface(_sqlMetaSurfaceRef);
        if (_titleEngine.Step(dt, motion)) InvalidateSurface(_titleSurfaceRef);
        if (_subtitleEngine.Step(dt, motion)) InvalidateSurface(_subtitleSurfaceRef);

        // 3. SQL fold spring
        double foldTarget = _sqlOpen ? 1.0 : 0.0;
        if (Math.Abs(_sqlFoldProgress - foldTarget) > 0.002)
        {
            if (motion != ArcMotionLevel.Full)
            {
                _sqlFoldProgress = foldTarget;
            }
            else
            {
                double step = dt / AskYourDataToken.SqlFoldDurationSeconds;
                _sqlFoldProgress = foldTarget > _sqlFoldProgress
                    ? Math.Min(1.0, _sqlFoldProgress + step)
                    : Math.Max(0.0, _sqlFoldProgress - step);
            }
            SyncSqlFoldImperative();
        }

        // 4. Re-schedule or auto-stop clock as soon as everything settles -> 0 idle timers!
        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void StepSimulation(double dt, ArcMotionLevel motion)
    {
        if (_simPhase == SimPhase.None) return;

        _simTimer += dt;

        switch (_simPhase)
        {
            case SimPhase.Think:
                if (_simTimer >= AskYourDataToken.SampleThinkSeconds || motion != ArcMotionLevel.Full)
                {
                    _simTimer = 0.0;
                    _sql = _simPendingSql;
                    if (motion != ArcMotionLevel.Full || _sql.Length == 0)
                    {
                        _sqlEngine.SetText(_sql, _sql.Length);
                        InvalidateSurface(_sqlSurfaceRef, relayout: true);
                        BeginSimulatedQuery(motion);
                    }
                    else
                    {
                        _sqlEngine.SetText(_sql, 0);
                        _revealEnds = AskYourDataFormat.TokenEnds(_sql);
                        _revealCursor = AskYourDataToken.TokensPerTick - 1;
                        _revealIsSql = true;
                        _simPhase = SimPhase.RevealSql;
                        SyncSqlCopyButton();
                        InvalidateSurface(_sqlSurfaceRef, relayout: true);
                        StepRevealTick();
                    }
                }
                break;

            case SimPhase.RevealSql:
                while (_simTimer >= AskYourDataToken.RevealTickSeconds && _simPhase == SimPhase.RevealSql)
                {
                    _simTimer -= AskYourDataToken.RevealTickSeconds;
                    if (!StepRevealTick())
                    {
                        BeginSimulatedQuery(motion);
                    }
                }
                break;

            case SimPhase.RunQuery:
                while (_simTimer >= AskYourDataToken.SampleStepSeconds && _simPhase == SimPhase.RunQuery)
                {
                    _simTimer -= AskYourDataToken.SampleStepSeconds;
                    _simStep++;
                    double t = Math.Clamp(_simStep / (double)AskYourDataToken.SampleSteps, 0.0, 1.0);
                    long rows = (long)Math.Round(_simTotalRows * (1.0 - Math.Pow(1.0 - t, 2.0)));
                    _rowsShown = rows;
                    _rowsEngine.SetTarget(rows, _simTotalRows, motion);
                    InvalidateSurface(_rowsSurfaceRef, relayout: true);

                    if (_simStep >= AskYourDataToken.SampleSteps)
                    {
                        _simPhase = SimPhase.None;
                        CompleteRunWithResult(_simPendingResult!, _asked, _sql, _isSimulatedRun);
                        break;
                    }
                }
                break;

            case SimPhase.InsightDelay:
                if (motion != ArcMotionLevel.Full)
                {
                    _insightEngine.RevealAll();
                    InvalidateSurface(_insightSurfaceRef);
                    _simPhase = SimPhase.None;
                }
                else if (_simTimer >= AskYourDataToken.InsightDelaySeconds)
                {
                    _simTimer = 0.0;
                    _revealEnds = AskYourDataFormat.WordEnds(_insightEngine.FullText);
                    _revealCursor = AskYourDataToken.TokensPerTick - 1;
                    _revealIsSql = false;
                    _simPhase = SimPhase.RevealInsight;
                    StepRevealTick();
                }
                break;

            case SimPhase.RevealInsight:
                while (_simTimer >= AskYourDataToken.RevealTickSeconds && _simPhase == SimPhase.RevealInsight)
                {
                    _simTimer -= AskYourDataToken.RevealTickSeconds;
                    if (!StepRevealTick())
                    {
                        _simPhase = SimPhase.None;
                        _revealEnds = null;
                    }
                }
                break;
        }
    }

    private bool StepRevealTick()
    {
        if (_revealEnds is null || _revealEnds.Count == 0) return false;
        int end = _revealEnds[Math.Min(_revealCursor, _revealEnds.Count - 1)];
        var engine = _revealIsSql ? _sqlEngine : _insightEngine;
        engine.RevealTo(end, fade: EffectiveMotionLevel == ArcMotionLevel.Full);
        InvalidateSurface(_revealIsSql ? _sqlSurfaceRef : _insightSurfaceRef);
        _revealCursor += AskYourDataToken.TokensPerTick;
        return end < engine.FullText.Length;
    }

    private void BeginSimulatedQuery(ArcMotionLevel motion)
    {
        _sqlWritten = true;
        _sqlEngine.RevealAll();
        InvalidateSurface(_sqlSurfaceRef);
        SetStage(AskYourDataStage.Running);
        if (!_keepSqlOpen && _sqlChoice is null)
        {
            SetSqlOpenCore(false, userChoice: false);
        }
        _simStep = 0;
        _simTimer = 0.0;
        _rowsShown = 0;
        _rowsEngine.SetTarget(0, _simTotalRows, motion);
        SyncAllImperative(animate: true);
        Announce(EffectiveLabels.RunningQuery);
        _simPhase = SimPhase.RunQuery;
    }

    // ------------------------------------------------------------------ Imperative Visual Sync (0 DOM rebuilds!)

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        SyncAllImperative(animate: false);
        InvalidateAllSurfaces();
    }

    private void UpdateBreakpoints(float width)
    {
        if (width <= 1f) return;
        bool compact = width < AskYourDataToken.CompactWidth;
        if (compact == _compact) return;
        _compact = compact;
        SyncBreakpointsImperative();
    }

    private void SyncAllImperative(bool animate)
    {
        var motion = EffectiveMotionLevel;
        var source = EffectiveSource;
        bool working = Working;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-stage", _stage.ToString().ToLowerInvariant());
            root.SetAttributeOverride("data-working", working ? "true" : "false");
            root.SetAttributeOverride("data-sql-open", _sqlOpen ? "true" : "false");
            root.SetAttributeOverride("data-compact", _compact ? "true" : "false");
        }

        // Source name
        if (_sourceNameRef.Current is { } sn)
        {
            sn.SetStyleOverride("display", !_compact && !string.IsNullOrEmpty(source.Name) ? "inline" : "none");
        }

        SyncInputAndAskButton();

        // SQL block
        if (_sqlBlockRef.Current is { } sqlBlock)
        {
            sqlBlock.SetStyleOverride("display", _stage == AskYourDataStage.Idle ? "none" : "flex");
        }
        _sqlStatusEngine.SetState(ComputeSqlStatus());
        InvalidateSurface(_sqlStatusSurfaceRef);

        string meta = AskYourDataFormat.Meta(
            source.Dialect,
            _stage == AskYourDataStage.Writing ? EffectiveLabels.WritingMeta : _stage == AskYourDataStage.Running ? EffectiveLabels.RunningMeta : null,
            _stage is AskYourDataStage.Done or AskYourDataStage.Empty ? _result : null,
            EffectiveLabels);
        _sqlMetaEngine.SetText(meta, motion, animate);
        InvalidateSurface(_sqlMetaSurfaceRef, relayout: true);

        if (_sqlToggleRef.Current is { } toggle)
        {
            toggle.SetAttributeOverride("aria-expanded", _sqlOpen ? "true" : "false");
            toggle.SetAttributeOverride("aria-label", meta.Length > 0 ? EffectiveLabels.GeneratedSql + ", " + meta : EffectiveLabels.GeneratedSql);
        }

        SyncSqlCopyButton();
        SyncSqlFoldImperative();

        // Stage header
        var stGlyph = ComputeStageStatus();
        _stageStatusEngine.SetState(stGlyph);
        if (_stageStatusSurfaceRef.Current is { } stEl)
        {
            stEl.SetStyleOverride("display", stGlyph == AskYourDataGlyphState.None ? "none" : "block");
            (stEl as DrawingSurfaceElement)?.InvalidatePaint();
        }

        var (title, subtitle) = ComputeHeader();
        _titleEngine.SetText(title, motion, animate);
        _subtitleEngine.SetText(subtitle, motion, animate);
        InvalidateSurface(_titleSurfaceRef, relayout: true);
        InvalidateSurface(_subtitleSurfaceRef, relayout: true);

        // Body views
        bool hasSuggestions = EffectiveSuggestions.Count > 0;
        bool showSug = (_stage is AskYourDataStage.Idle or AskYourDataStage.Empty) && hasSuggestions;
        bool showRun = _stage is AskYourDataStage.Writing or AskYourDataStage.Running;
        bool showRes = _stage == AskYourDataStage.Done;
        bool showErr = _stage is AskYourDataStage.Error or AskYourDataStage.Stopped;

        SetDisplay(_suggestionsViewRef, showSug ? "flex" : "none");
        SetDisplay(_suggestionsTitleRef, _stage == AskYourDataStage.Idle ? "block" : "none");
        SetDisplay(_runningViewRef, showRun ? "flex" : "none");
        SetDisplay(_rowsRowRef, _stage == AskYourDataStage.Running ? "flex" : "none");
        SetDisplay(_resultViewRef, showRes ? "flex" : "none");
        SetDisplay(_errorViewRef, showErr ? "flex" : "none");
        SetDisplay(_errorWellRef, _stage == AskYourDataStage.Error && !string.IsNullOrEmpty(_errorMessage) ? "block" : "none");

        SyncBreakpointsImperative();
        SyncChartViewImperative();
        InvalidateSurface(_legendSurfaceRef, relayout: true);
        InvalidateSurface(_insightSurfaceRef, relayout: true);
        InvalidateSurface(_skeletonSurfaceRef);
        InvalidateSurface(_errorSurfaceRef, relayout: true);
    }

    private void SyncInputAndAskButton()
    {
        bool working = Working;
        bool enabled = working || (CanAsk && !string.IsNullOrWhiteSpace(EffectiveQuestion));

        if (_askBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-label", working ? EffectiveLabels.Stop : EffectiveLabels.Ask);
            btn.SetAttributeOverride("aria-disabled", enabled ? "false" : "true");
            btn.SetStyleOverride("opacity", enabled ? "1" : "0.45");
            btn.SetStyleOverride("pointer-events", enabled ? "auto" : "none");
        }
        SetDisplay(_askArrowRef, working ? "none" : "block");
        SetDisplay(_askStopRef, working ? "block" : "none");
    }

    private void SyncSqlCopyButton()
    {
        SetDisplay(_copySqlBtnRef, _sql.Length > 0 ? "inline-flex" : "none");
    }

    private void SyncSqlFoldImperative()
    {
        if (_sqlFoldRef.Current is not { } fold) return;
        double eased = AskYourDataToken.EaseSqlFold(_sqlFoldProgress);
        if (eased <= 0.002)
        {
            fold.SetStyleOverride("display", "none");
            fold.SetStyleOverride("opacity", "0");
            fold.SetStyleOverride("max-height", "0px");
        }
        else
        {
            fold.SetStyleOverride("display", "block");
            fold.SetStyleOverride("opacity", FormattableString.Invariant($"{eased:0.###}"));
            float maxH = MathF.Max(44f, (_sqlEngine.ContentHeight + AskYourDataToken.SqlPaddingY * 2f + 16f));
            float curH = eased >= 0.998 ? 420f : MathF.Ceiling(maxH * (float)eased);
            fold.SetStyleOverride("max-height", FormattableString.Invariant($"{curH:0}px"));
        }
    }

    private void SyncBreakpointsImperative()
    {
        bool done = _stage == AskYourDataStage.Done;
        SetDisplay(_switchRef, done && !_compact ? "flex" : "none");
        SetDisplay(_compactSwitchRef, done && _compact ? "flex" : "none");
        if (_sourceNameRef.Current is { } sn)
        {
            sn.SetStyleOverride("display", !_compact && !string.IsNullOrEmpty(EffectiveSource.Name) ? "inline" : "none");
        }
    }

    private void SyncChartViewImperative()
    {
        var tokens = ArcThemeManager.PeekTokens();
        bool isTable = _view == AskYourDataChartKind.Table;

        SetDisplay(_chartSurfaceRef, isTable ? "none" : "block");
        SetDisplay(_tableSurfaceRef, isTable ? "block" : "none");

        StyleViewTab(_barBtnRef, _view == AskYourDataChartKind.Bar, tokens);
        StyleViewTab(_lineBtnRef, _view == AskYourDataChartKind.Line, tokens);
        StyleViewTab(_tableBtnRef, _view == AskYourDataChartKind.Table, tokens);
        StyleViewTab(_compactBarBtnRef, _view == AskYourDataChartKind.Bar, tokens);
        StyleViewTab(_compactLineBtnRef, _view == AskYourDataChartKind.Line, tokens);
        StyleViewTab(_compactTableBtnRef, _view == AskYourDataChartKind.Table, tokens);

        InvalidateSurface(_chartSurfaceRef);
        InvalidateSurface(_tableSurfaceRef);
    }

    private static void StyleViewTab(Ref<Element> tabRef, bool active, ArcDesignTokens tokens)
    {
        if (tabRef.Current is not { } el) return;
        el.SetAttributeOverride("aria-selected", active ? "true" : "false");
        el.SetStyleOverride("background-color", active ? ArcSpecialAiParts.CssColor(tokens.Surface) : "transparent");
        el.SetStyleOverride("color", active ? ArcSpecialAiParts.CssColor(tokens.Foreground) : ArcSpecialAiParts.CssColor(tokens.TextMuted));
    }

    private static void SetDisplay(Ref<Element> elementRef, string display)
    {
        elementRef.Current?.SetStyleOverride("display", display);
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef, bool relayout = false)
    {
        if (surfaceRef.Current is not DrawingSurfaceElement el) return;
        if (relayout) el.InvalidateLayout();
        el.InvalidatePaint();
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_sqlStatusSurfaceRef);
        InvalidateSurface(_stageStatusSurfaceRef);
        InvalidateSurface(_sqlMetaSurfaceRef, relayout: true);
        InvalidateSurface(_copySqlSurfaceRef);
        InvalidateSurface(_sqlChevronSurfaceRef);
        InvalidateSurface(_sqlSurfaceRef, relayout: true);
        InvalidateSurface(_titleSurfaceRef, relayout: true);
        InvalidateSurface(_subtitleSurfaceRef, relayout: true);
        InvalidateSurface(_rowsSurfaceRef, relayout: true);
        InvalidateSurface(_skeletonSurfaceRef);
        InvalidateSurface(_legendSurfaceRef, relayout: true);
        InvalidateSurface(_chartSurfaceRef);
        InvalidateSurface(_tableSurfaceRef);
        InvalidateSurface(_insightSurfaceRef, relayout: true);
        InvalidateSurface(_errorSurfaceRef, relayout: true);
    }

    private void Announce(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private AskYourDataGlyphState ComputeSqlStatus() => _stage switch
    {
        AskYourDataStage.Writing => AskYourDataGlyphState.Running,
        AskYourDataStage.Error when _errorStage == AskYourDataErrorStage.Sql => AskYourDataGlyphState.Error,
        AskYourDataStage.Stopped when !_sqlWritten => AskYourDataGlyphState.Stopped,
        _ => AskYourDataGlyphState.Success,
    };

    private AskYourDataGlyphState ComputeStageStatus() => _stage switch
    {
        AskYourDataStage.Writing or AskYourDataStage.Running => AskYourDataGlyphState.Running,
        AskYourDataStage.Done => AskYourDataGlyphState.Success,
        AskYourDataStage.Error => AskYourDataGlyphState.Error,
        AskYourDataStage.Stopped => AskYourDataGlyphState.Stopped,
        _ => AskYourDataGlyphState.None,
    };

    internal (string Title, string Subtitle) ComputeHeader() => _stage switch
    {
        AskYourDataStage.Writing => (EffectiveLabels.WritingSql, _asked),
        AskYourDataStage.Running => (EffectiveLabels.RunningQuery, _asked),
        AskYourDataStage.Done => (_result?.Title ?? string.Empty, _result?.Subtitle ?? string.Empty),
        AskYourDataStage.Empty => (EffectiveLabels.NoData, EffectiveSuggestions.Count > 0 ? EffectiveLabels.NoDataHint : _asked),
        AskYourDataStage.Error => (_errorStage == AskYourDataErrorStage.Sql ? EffectiveLabels.SqlFailed : EffectiveLabels.QueryFailed, _asked),
        AskYourDataStage.Stopped => (EffectiveLabels.Stopped, EffectiveLabels.StoppedHint),
        _ => (EffectiveLabels.EmptyTitle(EffectiveSource.Name), EffectiveLabels.EmptyHint),
    };

    // ------------------------------------------------------------------ Chart Pointer & Keyboard Handlers

    private void HandleChartPointerMove(PointerEvent e)
    {
        if (_result is not { HasData: true } || _chartSurfaceRef.Current is not { } el || !el.BoundingRect.IsFinite) return;
        int idx = _chartEngine.IndexAt(e.Position.X - el.BoundingRect.X);
        if (idx >= 0) SetActiveCategory(idx);
    }

    private void HandleChartPointerDown(PointerEvent e)
    {
        if (_result is not { HasData: true } || _chartSurfaceRef.Current is not { } el || !el.BoundingRect.IsFinite) return;
        int idx = _chartEngine.IndexAt(e.Position.X - el.BoundingRect.X);
        if (idx >= 0) SetActiveCategory(idx);
    }

    private void HandleChartPointerLeave(PointerEvent _)
    {
        if (!_chartEngine.IsFocused)
        {
            SetActiveCategory(null);
        }
    }

    private void HandleChartKeyDown(KeyEvent e)
    {
        if (_result is not { HasData: true } res) return;
        int n = res.Categories.Count;
        if (e.PhysicalKey == PhysicalKey.ArrowRight || string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
        {
            SetActiveCategory(_chartEngine.ActiveIndex is { } r ? Math.Min(n - 1, r + 1) : 0);
            e.PreventDefault();
        }
        else if (e.PhysicalKey == PhysicalKey.ArrowLeft || string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
        {
            SetActiveCategory(_chartEngine.ActiveIndex is { } l ? Math.Max(0, l - 1) : n - 1);
            e.PreventDefault();
        }
        else if (e.PhysicalKey == PhysicalKey.Home || string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            SetActiveCategory(0);
            e.PreventDefault();
        }
        else if (e.PhysicalKey == PhysicalKey.End || string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            SetActiveCategory(n - 1);
            e.PreventDefault();
        }
        else if ((e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal)) && _chartEngine.ActiveIndex is not null)
        {
            SetActiveCategory(null);
            e.PreventDefault();
        }
    }

    // ------------------------------------------------------------------ Build (Static Structural Shell — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _customLabels is null ? AskYourDataLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        InitializeInitialState();
        SyncEngineLabels(EffectiveLabels);
        if (IsMounted) SyncAllImperative(animate: false);

        var tokens = ArcThemeManager.PeekTokens();
        var source = EffectiveSource;
        var suggestions = EffectiveSuggestions;
        bool working = Working;
        bool done = _stage == AskYourDataStage.Done;

        // Width probe for compact breakpoint (< 520px)
        var widthProbe = new DrawingSurface(_paintProbe)
        {
            Ref = _probeRef,
            Class = "pointer-events-none absolute inset-0 block",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f) UpdateBreakpoints(box.Width);
            },
        };
        widthProbe.Attributes["aria-hidden"] = "true";

        // ---- 1. Question Field ----
        var sourceIcon = ArcSpecialAiParts.Glyph(source.Mark ?? ArcIcons.Database, "size-[15px] shrink-0 text-secondary pointer-events-none");
        var sourceNameNode = new UIText(source.Name)
        {
            Ref = _sourceNameRef,
            Class = "text-xs font-medium text-secondary shrink-0",
            Style = !_compact && !string.IsNullOrEmpty(source.Name) ? "display:inline;" : "display:none;",
        };

        var input = new UIInput
        {
            Ref = _inputRef,
            Value = EffectiveQuestion,
            Placeholder = Placeholder,
            AriaLabel = EffectiveLabels.Question,
            Class = "h-9 min-w-0 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                _questionText = e.Value ?? string.Empty;
                _questionProp = _questionText;
                OnQuestionChanged?.Invoke(_questionText);
                SyncInputAndAskButton();
            },
            OnSubmit = _ => Ask(),
            OnKeyDown = e =>
            {
                if ((e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal)) && Working)
                {
                    e.PreventDefault();
                    Stop();
                }
            },
        };
        input.Attributes["data-slot"] = "arc-ask-your-data-input";

        var askArrow = new Span
        {
            Ref = _askArrowRef,
            Class = "inline-flex items-center justify-center",
            Style = working ? "display:none;" : "display:block;",
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.ArrowUp, "size-4 text-accent-foreground pointer-events-none")],
        };
        var askStop = new Span
        {
            Ref = _askStopRef,
            Class = "inline-flex items-center justify-center",
            Style = working ? "display:block;" : "display:none;",
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Square, "size-3 text-accent-foreground pointer-events-none")],
        };

        var askBtn = new UIButton
        {
            Ref = _askBtnRef,
            AriaLabel = working ? EffectiveLabels.Stop : EffectiveLabels.Ask,
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-pill border-0 bg-accent text-accent-foreground hover:bg-accent-strong cursor-pointer transition-colors",
            OnClick = _ =>
            {
                if (Working) Stop();
                else Ask();
            },
            Children = [askArrow, askStop],
        };
        askBtn.Attributes["type"] = "button";
        askBtn.Attributes["data-slot"] = "arc-ask-your-data-run";

        var queryBar = new Div
        {
            Class = "flex items-center gap-2 rounded-panel border border-border bg-surface px-3 py-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 shrink-0",
                    Children =
                    [
                        sourceIcon,
                        sourceNameNode,
                        new Div { Class = "h-4 w-px bg-border mx-1 shrink-0" },
                    ],
                },
                input,
                askBtn,
            ],
        };

        // ---- 2. Collapsible Generated SQL Panel ----
        var sqlStatusSurface = new DrawingSurface(_paintSqlStatus)
        {
            Ref = _sqlStatusSurfaceRef,
            Role = Role.Image,
            Class = "block size-4 shrink-0 pointer-events-none",
        };
        sqlStatusSurface.Attributes["aria-hidden"] = "true";

        var sqlMetaSurface = new DrawingSurface(_paintSqlMeta)
        {
            Ref = _sqlMetaSurfaceRef,
            Measure = _measureSqlMeta,
            Class = "block min-w-0 flex-1 h-[18px] pointer-events-none",
        };

        var copySqlSurface = new DrawingSurface(_paintCopy)
        {
            Ref = _copySqlSurfaceRef,
            Role = Role.Image,
            Class = "block size-4 pointer-events-none",
        };
        var copySqlBtn = new UIButton
        {
            Ref = _copySqlBtnRef,
            AriaLabel = EffectiveLabels.CopySql,
            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[8px] border-0 bg-transparent hover:bg-surface cursor-pointer",
            Style = _sql.Length > 0 ? "display:inline-flex;" : "display:none;",
            OnClick = e =>
            {
                e.StopPropagation();
                CopySql();
            },
            Children = [copySqlSurface],
        };
        copySqlBtn.Attributes["type"] = "button";
        copySqlBtn.Attributes["data-slot"] = "arc-ask-your-data-sql-copy";

        var chevronSurface = new DrawingSurface(_paintChevron)
        {
            Ref = _sqlChevronSurfaceRef,
            Role = Role.Image,
            Class = "block size-4 shrink-0 pointer-events-none",
        };
        chevronSurface.Attributes["aria-hidden"] = "true";

        var sqlToggleBtn = new UIButton
        {
            Ref = _sqlToggleRef,
            Class = "flex h-10 w-full items-center gap-2 border-0 bg-transparent px-3 text-left hover:bg-surface/60 cursor-pointer transition-colors",
            OnClick = _ => ToggleSql(),
            Children =
            [
                sqlStatusSurface,
                new UIText(EffectiveLabels.GeneratedSql) { Class = "text-[13px] font-medium text-foreground shrink-0" },
                sqlMetaSurface,
                copySqlBtn,
                chevronSurface,
            ],
        };
        sqlToggleBtn.Attributes["type"] = "button";
        sqlToggleBtn.Attributes["aria-expanded"] = _sqlOpen ? "true" : "false";
        sqlToggleBtn.Attributes["data-slot"] = "arc-ask-your-data-sql-toggle";

        var sqlSurface = new DrawingSurface(_paintSql)
        {
            Ref = _sqlSurfaceRef,
            Measure = _measureSql,
            Role = Role.Image,
            AriaLabel = EffectiveLabels.SqlCode,
            Class = "block w-full",
        };
        sqlSurface.Attributes["data-slot"] = "arc-ask-your-data-sql-view";

        var sqlFold = new Div
        {
            Ref = _sqlFoldRef,
            Class = "overflow-hidden px-1.5 pb-1.5",
            Style = _sqlOpen ? "display:block;opacity:1;max-height:420px;" : "display:none;opacity:0;max-height:0px;",
            Children =
            [
                new Div
                {
                    Class = "overflow-x-auto rounded-[10px] border border-border-subtle bg-surface",
                    Children = [sqlSurface],
                },
            ],
        };

        var sqlBlock = new Div
        {
            Ref = _sqlBlockRef,
            Class = "flex-col overflow-hidden rounded-[14px] border border-border-subtle bg-surface-muted",
            Style = _stage == AskYourDataStage.Idle ? "display:none;" : "display:flex;",
            Children = [sqlToggleBtn, sqlFold],
        };
        sqlBlock.Attributes["data-slot"] = "arc-ask-your-data-sql-block";

        // ---- 3. Stage Header ----
        var stageStatusSurface = new DrawingSurface(_paintStageStatus)
        {
            Ref = _stageStatusSurfaceRef,
            Role = Role.Image,
            Class = "block size-4 shrink-0 mt-[3px] pointer-events-none",
            Style = ComputeStageStatus() == AskYourDataGlyphState.None ? "display:none;" : "display:block;",
        };
        stageStatusSurface.Attributes["aria-hidden"] = "true";

        var titleSurface = new DrawingSurface(_paintTitle)
        {
            Ref = _titleSurfaceRef,
            Measure = _measureTitle,
            Class = "block w-full h-[22px]",
        };
        var subtitleSurface = new DrawingSurface(_paintSubtitle)
        {
            Ref = _subtitleSurfaceRef,
            Measure = _measureSubtitle,
            Class = "block w-full h-[18px]",
        };

        var desktopSwitch = new Div
        {
            Ref = _switchRef,
            AriaLabel = EffectiveLabels.ChartView,
            Class = "flex items-center gap-0.5 rounded-pill bg-surface-muted p-0.5 shrink-0",
            Style = done && !_compact ? "display:flex;" : "display:none;",
            Children =
            [
                MakeViewButton(EffectiveLabels.Bars, _view == AskYourDataChartKind.Bar, "arc-ask-your-data-bar", _barBtnRef, tokens, () => SetChart(AskYourDataChartKind.Bar)),
                MakeViewButton(EffectiveLabels.Lines, _view == AskYourDataChartKind.Line, "arc-ask-your-data-line", _lineBtnRef, tokens, () => SetChart(AskYourDataChartKind.Line)),
                MakeViewButton(EffectiveLabels.Table, _view == AskYourDataChartKind.Table, "arc-ask-your-data-table", _tableBtnRef, tokens, () => SetChart(AskYourDataChartKind.Table)),
            ],
        };

        var stageHeader = new Div
        {
            Class = "flex items-start gap-2.5 min-h-[40px]",
            Children =
            [
                stageStatusSurface,
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                    Children = [titleSurface, subtitleSurface],
                },
                desktopSwitch,
            ],
        };

        // ---- 4. Stage Body Views ----

        // 4a. Suggestions View (Idle / Empty)
        var sugPills = new NodeList(suggestions.Count);
        for (int i = 0; i < suggestions.Count; i++)
        {
            string sg = suggestions[i];
            var pill = new UIButton(sg)
            {
                Key = "ayd-sug-" + i.ToString(CultureInfo.InvariantCulture),
                Class = "inline-flex h-[30px] items-center rounded-pill border border-border-subtle bg-surface-muted/60 px-3 text-xs font-normal text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                OnClick = _ => Ask(sg),
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["data-slot"] = "arc-ask-your-data-suggestion";
            sugPills.Add(pill);
        }

        var suggestionsView = new Div
        {
            Ref = _suggestionsViewRef,
            Class = "flex-col gap-2.5",
            Style = (_stage is AskYourDataStage.Idle or AskYourDataStage.Empty) && suggestions.Count > 0 ? "display:flex;" : "display:none;",
            Children =
            [
                new UIText(EffectiveLabels.Suggestions)
                {
                    Ref = _suggestionsTitleRef,
                    Class = "text-xs font-medium text-muted",
                    Style = _stage == AskYourDataStage.Idle ? "display:block;" : "display:none;",
                },
                new Div { Class = "flex flex-wrap items-center gap-2", Children = sugPills },
            ],
        };
        suggestionsView.Attributes["data-slot"] = "arc-ask-your-data-suggestions";

        // 4b. Running View (Writing / Running)
        var rowsSurface = new DrawingSurface(_paintRows)
        {
            Ref = _rowsSurfaceRef,
            Measure = _measureRows,
            Role = Role.Image,
            Class = "block h-5",
        };
        rowsSurface.Attributes["data-slot"] = "arc-ask-your-data-rows";

        var skeletonSurface = new DrawingSurface(_paintSkeleton)
        {
            Ref = _skeletonSurfaceRef,
            Role = Role.Image,
            Class = "block w-full h-[200px]",
        };
        skeletonSurface.Attributes["data-slot"] = "arc-ask-your-data-skeleton";

        var runningView = new Div
        {
            Ref = _runningViewRef,
            Class = "flex-col gap-3",
            Style = _stage is AskYourDataStage.Writing or AskYourDataStage.Running ? "display:flex;" : "display:none;",
            Children =
            [
                new Div
                {
                    Ref = _rowsRowRef,
                    Class = "items-center gap-1.5 h-5",
                    Style = _stage == AskYourDataStage.Running ? "display:flex;" : "display:none;",
                    Children =
                    [
                        rowsSurface,
                        new UIText(EffectiveLabels.RowsScanned) { Class = "text-[13px] text-muted" },
                    ],
                },
                skeletonSurface,
            ],
        };

        // 4c. Result View (Done)
        var compactSwitch = new Div
        {
            Ref = _compactSwitchRef,
            AriaLabel = EffectiveLabels.ChartView,
            Class = "items-center gap-0.5 rounded-pill bg-surface-muted p-0.5 w-full",
            Style = done && _compact ? "display:flex;" : "display:none;",
            Children =
            [
                MakeViewButton(EffectiveLabels.Bars, _view == AskYourDataChartKind.Bar, "arc-ask-your-data-bar-compact", _compactBarBtnRef, tokens, () => SetChart(AskYourDataChartKind.Bar), flex: true),
                MakeViewButton(EffectiveLabels.Lines, _view == AskYourDataChartKind.Line, "arc-ask-your-data-line-compact", _compactLineBtnRef, tokens, () => SetChart(AskYourDataChartKind.Line), flex: true),
                MakeViewButton(EffectiveLabels.Table, _view == AskYourDataChartKind.Table, "arc-ask-your-data-table-compact", _compactTableBtnRef, tokens, () => SetChart(AskYourDataChartKind.Table), flex: true),
            ],
        };

        var legendSurface = new DrawingSurface(_paintLegend)
        {
            Ref = _legendSurfaceRef,
            Measure = _measureLegend,
            Role = Role.Image,
            Class = "block w-full min-h-[20px]",
        };

        var chartSurface = new DrawingSurface(_paintChart)
        {
            Ref = _chartSurfaceRef,
            Role = Role.Image,
            TabIndex = 0,
            AriaLabel = _result is not null ? EffectiveLabels.ChartName(_result.Title) : EffectiveLabels.ChartView,
            Class = "block w-full h-[200px] outline-none cursor-crosshair",
            Style = _view == AskYourDataChartKind.Table ? "display:none;" : "display:block;",
            OnPointerMove = HandleChartPointerMove,
            OnPointerDown = HandleChartPointerDown,
            OnPointerLeave = HandleChartPointerLeave,
            OnKeyDown = HandleChartKeyDown,
            OnFocus = _ =>
            {
                _chartEngine.IsFocused = true;
                InvalidateSurface(_chartSurfaceRef);
            },
            OnBlur = _ =>
            {
                _chartEngine.IsFocused = false;
                InvalidateSurface(_chartSurfaceRef);
            },
        };
        chartSurface.Attributes["data-slot"] = "arc-ask-your-data-chart";

        var tableSurface = new DrawingSurface(_paintTable)
        {
            Ref = _tableSurfaceRef,
            Role = Role.Image,
            Class = "block w-full h-[200px]",
            Style = _view == AskYourDataChartKind.Table ? "display:block;" : "display:none;",
            OnWheel = e =>
            {
                if (_tableEngine.ScrollBy(e.DeltaY, AskYourDataToken.ChartHeight))
                {
                    InvalidateSurface(_tableSurfaceRef);
                    e.PreventDefault();
                }
            },
        };
        tableSurface.Attributes["data-slot"] = "arc-ask-your-data-table-view";

        var insightSurface = new DrawingSurface(_paintInsight)
        {
            Ref = _insightSurfaceRef,
            Measure = _measureInsight,
            Role = Role.Image,
            Class = "block w-full min-h-[40px]",
        };
        insightSurface.Attributes["data-slot"] = "arc-ask-your-data-insight";

        var resultView = new Div
        {
            Ref = _resultViewRef,
            Class = "flex-col gap-3",
            Style = done ? "display:flex;" : "display:none;",
            Children =
            [
                compactSwitch,
                legendSurface,
                new Div
                {
                    Class = "relative h-[200px] w-full",
                    Children = [chartSurface, tableSurface],
                },
                insightSurface,
            ],
        };

        // 4d. Error / Stopped View
        var errorSurface = new DrawingSurface(_paintError)
        {
            Ref = _errorSurfaceRef,
            Measure = _measureError,
            Class = "block w-full",
        };
        var errorWell = new Div
        {
            Ref = _errorWellRef,
            Class = "rounded-[12px] bg-danger-subtle px-3 py-2.5",
            Style = _stage == AskYourDataStage.Error && !string.IsNullOrEmpty(_errorMessage) ? "display:block;" : "display:none;",
            Children = [errorSurface],
        };
        var retryBtn = new UIButton(EffectiveLabels.TryAgain)
        {
            Class = "inline-flex h-8 items-center self-start rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => Ask(!string.IsNullOrEmpty(_asked) ? _asked : EffectiveQuestion),
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-ask-your-data-retry";

        var errorView = new Div
        {
            Ref = _errorViewRef,
            Class = "flex-col gap-3",
            Style = _stage is AskYourDataStage.Error or AskYourDataStage.Stopped ? "display:flex;" : "display:none;",
            Children = [errorWell, retryBtn],
        };
        errorView.Attributes["data-slot"] = "arc-ask-your-data-error";

        // Polite live region
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
            Style = "height:0px;overflow:hidden;",
        };
        announcer.Attributes["aria-live"] = "polite";

        var stage = new Div
        {
            Class = "flex flex-col gap-3 min-h-[340px]",
            Children =
            [
                stageHeader,
                suggestionsView,
                runningView,
                resultView,
                errorView,
            ],
        };

        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                widthProbe,
                queryBar,
                sqlBlock,
                stage,
                announcer,
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-ask-your-data",
            "relative flex w-full flex-col gap-3 rounded-[20px] border border-border bg-surface p-4 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static UIButton MakeViewButton(
        string label,
        bool active,
        string slot,
        Ref<Element> btnRef,
        ArcDesignTokens tokens,
        Action onClick,
        bool flex = false)
    {
        var btn = new UIButton(label)
        {
            Ref = btnRef,
            Class = ArcSpecialAiParts.Cn(
                "rounded-pill border-0 px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                flex ? "flex-1 text-center" : null),
            Style = active
                ? $"background-color:{ArcSpecialAiParts.CssColor(tokens.Surface)};color:{ArcSpecialAiParts.CssColor(tokens.Foreground)};"
                : $"background-color:transparent;color:{ArcSpecialAiParts.CssColor(tokens.TextMuted)};",
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-selected"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
