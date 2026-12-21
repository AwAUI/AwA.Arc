using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Multi-page document and image viewer (1:1 port of official <c>TKCode.Arc/Media/PageViewer</c>).
/// <para>
/// Supports Single-page, Continuous-scroll, and Two-page spread layouts; Fit-Width / Fit-Height / Fit-Page /
/// Actual-Size / custom Zoom (25%–400% default, configurable) with wheel-zoom about the pointer; page jump input
/// and Prev/Next buttons; 0°/90°/180°/270° page rotation; crisp white paper sheets with realistic elevation shadows
/// on a neutral canvas backdrop in both Light and Dark OKLCH themes; <see cref="IPageSource"/> / <see cref="ImagePageSource"/>
/// and <see cref="PageLayer"/> overlays; and a retained <see cref="DrawingSurface"/> presenter with O(log n) viewport
/// virtualization and byte-budgeted LRU render cache causing zero per-frame DOM rebuilds during continuous scroll &amp; zoom.
/// </para>
/// </summary>
public sealed partial class PageViewer : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    // ---- Controllable public state ----
    private readonly ControllableState<int> _pageIndex = new();
    private readonly ControllableState<double> _zoom = new();
    private readonly ControllableState<PageLayoutMode> _layoutMode = new();
    private readonly ControllableState<PageFitMode> _fitMode = new();
    private readonly ControllableState<PageInteractionMode> _interactionMode = new();
    private readonly ControllableState<int> _rotation = new();

    // ---- Structural UI state (NEVER mutated during continuous scroll/zoom/pan frames!) ----
    private readonly State<bool> _zoomMenuOpen = new(false);
    private readonly State<string> _pageDraft = new("1");
    private readonly State<bool> _isNarrow = new(false);
    private readonly State<int> _sourceRevision = new(0);

    // ---- Subsystems ----
    private readonly PageLayoutEngine _layout = new();
    private readonly PageRenderScheduler _scheduler;
    private readonly PageViewerPresenter _presenter = new();
    private readonly List<PageLayer> _layers = new();
    private PageViewerPageSource? _pagesAdapter;
    private ImagePageSource? _itemsAdapter;
    private IPageSource? _effectiveSource;
    private IEnumerable? _lastItemsSource;
    private IReadOnlyList<PageViewerPage>? _lastRawPages;
    private int _lastRawPagesCount = -1;

    // ---- DOM Refs for imperative zero-rebuild updates ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _pageTotalRef = new();
    private readonly Ref<Element> _zoomReadoutRef = new();
    private readonly Dictionary<int, Ref<Element>> _overlaySlotRefs = new();

    // ---- High-frequency viewport & motion state (plain fields -> 0 DOM rebuilds!) ----
    private double _offsetX;
    private double _offsetY;
    private double _displayZoom = 1.0;
    private double _targetZoom = 1.0;
    private double _zoomVel;
    private bool _zoomAnimating;
    private PageAnchor? _zoomAnchor;

    private double _targetScrollX;
    private double _targetScrollY;
    private double _scrollVelX;
    private double _scrollVelY;
    private bool _scrollAnimating;

    private Size _viewportSize = new(640f, 380f);
    private float _deviceScale = 1f;
    private bool _isFocused;
    private bool _spaceHeld;
    private bool _isPanning;
    private long _panPointerId = -1;
    private Point _panStart;
    private double _panStartOffsetX;
    private double _panStartOffsetY;
    private bool _layerHasDrag;
    private bool _initialized;
    private bool _readyFired;
    private int _paintVersion;
    private int _cachedCurrentPage;

    // ---- Cached delegates & UIClock loop ----
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<Rect, float>? _boxChangedDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;

    public PageViewer()
    {
        _scheduler = new PageRenderScheduler(_layout);
        _scheduler.Changed += OnSchedulerChanged;
        _scheduler.LoadingChanged += OnSchedulerLoadingChanged;
        _scheduler.FailureChanged += OnSchedulerFailureChanged;
    }

    // ---- Public Properties (100% backward compatible + TKCode.Arc parity) ----

    /// <summary>Ordered collection of document pages.</summary>
    public IReadOnlyList<PageViewerPage> Pages { get; set; } = Array.Empty<PageViewerPage>();

    /// <summary>Optional on-demand page source (wins over <see cref="ItemsSource"/> and <see cref="Pages"/>).</summary>
    public IPageSource? PageSource { get; set; }

    /// <summary>Optional collection of pictures (<see cref="Bitmap"/>, <see cref="PageImage"/>, or <see cref="PageViewerPage"/>).</summary>
    public IEnumerable? ItemsSource { get; set; }

    /// <summary>Controlled zero-based current page index.</summary>
    public int? CurrentPage { get; set; }

    /// <summary>Initial uncontrolled zero-based page index.</summary>
    public int DefaultPage { get; set; }

    /// <summary>Invoked when the current page changes.</summary>
    public Action<int>? CurrentPageChanged { get; set; }

    /// <summary>Optional rich page-change event with old and new page indices.</summary>
    public Action<PageChangedEventArgs>? OnPageChanged { get; set; }

    /// <summary>Controlled zoom factor (1.0 = 100%, clamped to [<see cref="MinZoom"/>, <see cref="MaxZoom"/>]).</summary>
    public double? Zoom { get; set; }

    /// <summary>Initial uncontrolled zoom factor (default 1.0).</summary>
    public double DefaultZoom { get; set; } = 1.0;

    /// <summary>Smallest allowed zoom factor (default 0.25 = 25%).</summary>
    public double MinZoom { get; set; } = PageViewerTokens.DefaultMinZoom;

    /// <summary>Largest allowed zoom factor (default 4.0 = 400%).</summary>
    public double MaxZoom { get; set; } = PageViewerTokens.DefaultMaxZoom;

    /// <summary>Invoked when zoom changes.</summary>
    public Action<double>? ZoomChanged { get; set; }

    /// <summary>Controlled layout mode (Single, Continuous, or TwoPage).</summary>
    public PageLayoutMode? LayoutMode { get; set; }

    /// <summary>Initial uncontrolled layout mode (default <see cref="PageLayoutMode.Single"/>).</summary>
    public PageLayoutMode DefaultLayoutMode { get; set; } = PageLayoutMode.Single;

    /// <summary>Invoked when layout mode changes.</summary>
    public Action<PageLayoutMode>? LayoutModeChanged { get; set; }

    /// <summary>Controlled fit mode (None, Width, Height, or Page).</summary>
    public PageFitMode? FitMode { get; set; }

    /// <summary>Initial uncontrolled fit mode (default <see cref="PageFitMode.None"/>).</summary>
    public PageFitMode DefaultFitMode { get; set; } = PageFitMode.None;

    /// <summary>Invoked when fit mode changes.</summary>
    public Action<PageFitMode>? FitModeChanged { get; set; }

    /// <summary>Controlled pointer interaction mode (Select or Pan).</summary>
    public PageInteractionMode? InteractionMode { get; set; }

    /// <summary>Initial uncontrolled interaction mode (default <see cref="PageInteractionMode.Select"/>).</summary>
    public PageInteractionMode DefaultInteractionMode { get; set; } = PageInteractionMode.Select;

    /// <summary>Invoked when interaction mode changes.</summary>
    public Action<PageInteractionMode>? InteractionModeChanged { get; set; }

    /// <summary>Controlled page rotation in degrees (0, 90, 180, or 270).</summary>
    public int? Rotation { get; set; }

    /// <summary>Initial uncontrolled page rotation in degrees (default 0).</summary>
    public int DefaultRotation { get; set; }

    /// <summary>Invoked when rotation changes.</summary>
    public Action<int>? RotationChanged { get; set; }

    /// <summary>Shows the top viewer toolbar (default true).</summary>
    public bool ShowToolbar { get; set; } = true;

    /// <summary>Shows rotate CCW / CW buttons in the toolbar (default true).</summary>
    public bool ShowRotationControls { get; set; } = true;

    /// <summary>Viewport height in logical pixels (default 380).</summary>
    public float ViewportHeight { get; set; } = 380f;

    /// <summary>Byte budget for the LRU rendered page bitmap cache (default 192 MB).</summary>
    public long RenderCacheBytes { get; set; } = PageViewerTokens.DefaultRenderCacheBytes;

    /// <summary>Optional content at the left end of the toolbar.</summary>
    public Node? ToolbarStart { get; set; }

    /// <summary>Optional content at the right end of the toolbar.</summary>
    public Node? ToolbarEnd { get; set; }

    /// <summary>Optional side panel to the left of the page viewport.</summary>
    public Node? LeadingPane { get; set; }

    /// <summary>Optional floating overlay placed above the viewport.</summary>
    public Node? ContentOverlay { get; set; }

    /// <summary>Optional error message shown as an accessible error state with retry action.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Optional callback invoked when clicking Retry on the error banner.</summary>
    public Action? OnRetry { get; set; }

    /// <summary>Enables progressive downsampled thumbnail caching before full-resolution page renders.</summary>
    public bool EnableProgressiveThumbnails { get; set; }

    /// <summary>Maximum pixel dimension for progressive thumbnails (default 256).</summary>
    public int ThumbnailMaxDimension { get; set; } = 256;

    /// <summary>Optional custom thumbnail loader hook cached inside the scheduler's LRU budget.</summary>
    public Func<int, PixelSize, CancellationToken, ValueTask<PageImage?>>? ThumbnailLoader { get; set; }

    /// <summary>Optional motion preference override (defaults to theme <see cref="ArcMotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked once on mount with this <see cref="PageViewer"/> instance for imperative control.</summary>
    public Action<PageViewer>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Runtime & Diagnostic Properties ----

    /// <summary>Total page count of the active source.</summary>
    public int PageCount => _layout.PageCount;

    /// <summary>Current zero-based page index.</summary>
    public int ActivePage => _cachedCurrentPage;

    /// <summary>Current target zoom factor.</summary>
    public double ActiveZoom => _targetZoom;

    /// <summary>Current on-screen display zoom factor (tracks spring smoothly in Full motion).</summary>
    public double DisplayZoom => _displayZoom;

    /// <summary>Current normalized rotation in degrees (0, 90, 180, or 270).</summary>
    public int ActiveRotation => _layout.RotationDegrees;

    /// <summary>True while any visible page awaits its first rendered bitmap.</summary>
    public bool IsLoading => _scheduler.IsLoading;

    /// <summary>True when a viewer-level <see cref="ErrorMessage"/> is set or one or more pages failed to render.</summary>
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage) || _scheduler.HasError;

    /// <summary>Number of pages whose render calls failed.</summary>
    public int FailedPageCount => _scheduler.FailedPageCount;

    /// <summary>Retries failed page renders and invokes <see cref="OnRetry"/>.</summary>
    public void Retry()
    {
        _scheduler.RetryFailed();
        OnRetry?.Invoke();
        InvalidateSurface();
    }

    /// <summary>True while the user is actively drag-panning the viewport.</summary>
    public bool IsPanning => _isPanning;

    /// <summary>Current virtual scroll offset in content DIPs.</summary>
    public Point ScrollOffset => new((float)_offsetX, (float)_offsetY);

    /// <summary>Inclusive range of pages currently intersecting the viewport.</summary>
    public (int First, int Last) VisibleRange
        => _layout.GetVisibleRange(_offsetY, _offsetY + _viewportSize.Height, _viewportSize.Height);

    /// <summary>Overlay layers drawn in order over each visible page.</summary>
    public IReadOnlyList<PageLayer> Layers => _layers;

    /// <summary>Exposes the underlying O(log n) layout engine for diagnostics and tests.</summary>
    public PageLayoutEngine LayoutEngine => _layout;

    /// <summary>Exposes the underlying LRU render scheduler for diagnostics and tests.</summary>
    public PageRenderScheduler RenderScheduler => _scheduler;

    /// <summary>Number of times <see cref="Build"/> has executed (verifies 0 per-frame DOM rebuilds).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> has painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of pages painted on the last frame (verifies viewport virtualization).</summary>
    public int LastPaintedPageCount => _presenter.LastPaintedPageCount;

    /// <summary>Number of materialized virtualized page overlay slots in the last build.</summary>
    public int MaterializedOverlayCount { get; private set; }

    /// <summary>True while any spring animation loop is active (false when idle).</summary>
    public bool IsAnimating => _zoomAnimating || _scrollAnimating;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ---- Public Imperative API (1:1 TKCode.Arc parity) ----

    /// <summary>Adds an overlay <see cref="PageLayer"/> rendered over every visible page.</summary>
    public void AddLayer(PageLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        if (!_layers.Contains(layer))
        {
            _layers.Add(layer);
            layer.InvalidateRequested += InvalidateSurface;
            InvalidateSurface();
        }
    }

    /// <summary>Removes an overlay <see cref="PageLayer"/>.</summary>
    public bool RemoveLayer(PageLayer layer)
    {
        if (_layers.Remove(layer))
        {
            layer.InvalidateRequested -= InvalidateSurface;
            InvalidateSurface();
            return true;
        }
        return false;
    }

    /// <summary>Navigates to <paramref name="index"/> (clamped to valid range).</summary>
    public void GoToPage(int index, bool animate = true)
    {
        int count = _layout.PageCount;
        if (count <= 0) return;

        int clamped = Math.Clamp(index, 0, count - 1);
        int oldPage = _cachedCurrentPage;
        _cachedCurrentPage = clamped;
        _layout.SingleIndex = clamped;
        _pageDraft.Value = (clamped + 1).ToString(CultureInfo.InvariantCulture);

        if (clamped != oldPage)
        {
            _pageIndex.Set(clamped);
            OnPageChanged?.Invoke(new PageChangedEventArgs(oldPage, clamped));
        }

        if (_layout.Mode == PageLayoutMode.Single)
        {
            ApplyFitIfNeeded(animate: false);
            StopScrollAnimation();
            _offsetY = 0.0;
            ClampOffsets();
            UpdateSchedulerView();
            InvalidateSurface();
        }
        else
        {
            var rect = _layout.GetPageRect(clamped, _viewportSize);
            double targetY = Math.Max(0.0, rect.Y - _layout.Padding);
            ScrollTo(_offsetX, targetY, animate: animate);
        }
    }

    /// <summary>Moves to the next page.</summary>
    public void NextPage() => GoToPage(_cachedCurrentPage + 1);

    /// <summary>Moves to the previous page.</summary>
    public void PreviousPage() => GoToPage(_cachedCurrentPage - 1);

    /// <summary>Steps zoom up to the next preset step about the viewport center.</summary>
    public void ZoomIn()
    {
        double next = PageLayoutEngine.NextZoomStep(_targetZoom);
        ChangeZoom(next, anchor: null, animate: true, clearFit: true);
    }

    /// <summary>Steps zoom down to the previous preset step about the viewport center.</summary>
    public void ZoomOut()
    {
        double prev = PageLayoutEngine.PreviousZoomStep(_targetZoom);
        ChangeZoom(prev, anchor: null, animate: true, clearFit: true);
    }

    /// <summary>Resets zoom to 100% (actual size) about the viewport center.</summary>
    public void ResetZoom() => ChangeZoom(1.0, anchor: null, animate: true, clearFit: true);

    /// <summary>
    /// Multiplies zoom continuously about <paramref name="anchor"/> (wheel/pinch zoom).
    /// Runs imperatively with ZERO DOM rebuilds!
    /// </summary>
    public void ZoomBy(double factor, Point? anchor = null)
    {
        if (factor <= 0.0 || double.IsNaN(factor) || double.IsInfinity(factor))
        {
            return;
        }
        double next = ClampZoom(_displayZoom * factor);
        if (Math.Abs(next - _displayZoom) < 1e-5)
        {
            return;
        }

        // Imperative continuous zoom: zero State<T> writes, zero DOM rebuilds!
        StopZoomAnimation();
        var anchorPt = anchor ?? new Point(_viewportSize.Width * 0.5f, _viewportSize.Height * 0.5f);
        var pageAnchor = CaptureAnchor(anchorPt);

        _targetZoom = next;
        _displayZoom = next;
        _layout.Zoom = next;

        ApplyAnchorOffset(pageAnchor);
        UpdateSchedulerView();
        InvalidateSurface();
        SyncImperativeReadouts();
        ZoomChanged?.Invoke(next);
    }

    /// <summary>Sets the active fit mode (None, Width, Height, or Page).</summary>
    public void SetFitMode(PageFitMode mode)
    {
        _zoomMenuOpen.Value = false;
        _fitMode.Set(mode);
        ApplyFitIfNeeded(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
    }

    /// <summary>Rotates pages clockwise by 90°.</summary>
    public void RotateClockwise() => SetRotation(PageRotationHelper.RotateClockwise(_layout.RotationDegrees));

    /// <summary>Rotates pages counter-clockwise by 90°.</summary>
    public void RotateCounterClockwise() => SetRotation(PageRotationHelper.RotateCounterClockwise(_layout.RotationDegrees));

    /// <summary>Sets discrete page rotation (normalized to 0, 90, 180, or 270).</summary>
    public void SetRotation(int degrees)
    {
        int normalized = PageRotationHelper.Normalize(degrees);
        if (normalized == _layout.RotationDegrees)
        {
            return;
        }
        _layout.RotationDegrees = normalized;
        _rotation.Set(normalized);
        ApplyFitIfNeeded(animate: false);
        ClampOffsets();
        UpdateSchedulerView();
        InvalidateSurface();
    }

    /// <summary>Scrolls the virtual viewport to (<paramref name="x"/>, <paramref name="y"/>) with ZERO DOM rebuilds.</summary>
    public void ScrollTo(double x, double y, bool animate = false)
    {
        var (cx, cy) = ClampOffsetValues(x, y);
        if (!animate || EffectiveMotionLevel != ArcMotionLevel.Full || !IsMounted)
        {
            StopScrollAnimation();
            SetOffsetImperative(cx, cy);
            return;
        }

        _targetScrollX = cx;
        _targetScrollY = cy;
        _scrollAnimating = true;
        EnsureAnimationLoop();
    }

    /// <summary>Scrolls the virtual viewport by (<paramref name="dx"/>, <paramref name="dy"/>) with ZERO DOM rebuilds.</summary>
    public void ScrollBy(double dx, double dy)
    {
        StopScrollAnimation();
        SetOffsetImperative(_offsetX + dx, _offsetY + dy);
    }

    /// <summary>Scrolls by the shortest distance to bring <paramref name="pageRegion"/> into view.</summary>
    public void ScrollIntoView(int pageIndex, Rect pageRegion, bool animate = true)
    {
        if (_layout.PageCount == 0) return;
        int page = Math.Clamp(pageIndex, 0, _layout.PageCount - 1);
        if (_layout.Mode == PageLayoutMode.Single && page != _cachedCurrentPage)
        {
            GoToPage(page, animate: false);
        }
        var topLeft = _layout.ToContent(page, new Point(pageRegion.X, pageRegion.Y), _viewportSize);
        var bottomRight = _layout.ToContent(page, new Point(pageRegion.Right, pageRegion.Bottom), _viewportSize);
        double x = ShiftIntoView(_offsetX, _viewportSize.Width, topLeft.X, bottomRight.X);
        double y = ShiftIntoView(_offsetY, _viewportSize.Height, topLeft.Y, bottomRight.Y);
        if (Math.Abs(x - _offsetX) > 0.5 || Math.Abs(y - _offsetY) > 0.5)
        {
            ScrollTo(x, y, animate);
        }
    }

    /// <summary>Hit-tests a viewport-local point against visible pages in O(log n).</summary>
    public bool PageHitTest(Point pointInViewport, out int pageIndex, out Point pointInPage)
    {
        var contentPt = new Point((float)(pointInViewport.X + _offsetX), (float)(pointInViewport.Y + _offsetY));
        return _layout.HitTest(contentPt, _viewportSize, out pageIndex, out pointInPage);
    }

    // ---- Build ----

    protected override Node Build()
    {
        BuildCount++;
        _ = _sourceRevision.Value;

        SyncEffectiveSource();
        _scheduler.Budget = RenderCacheBytes;
        _scheduler.EnableProgressiveThumbnails = EnableProgressiveThumbnails;
        _scheduler.ThumbnailMaxDimension = ThumbnailMaxDimension;
        _scheduler.ThumbnailLoader = ThumbnailLoader;

        int count = _layout.PageCount;
        int current = count > 0
            ? Math.Clamp(_pageIndex.Sync(CurrentPage, DefaultPage, CurrentPageChanged), 0, count - 1)
            : 0;
        double zoom = ClampZoom(_zoom.Sync(Zoom, DefaultZoom, ZoomChanged));
        var layoutMode = _layoutMode.Sync(LayoutMode, DefaultLayoutMode, LayoutModeChanged);
        var fitMode = _fitMode.Sync(FitMode, DefaultFitMode, FitModeChanged);
        var interaction = _interactionMode.Sync(InteractionMode, DefaultInteractionMode, InteractionModeChanged);
        int rotation = PageRotationHelper.Normalize(_rotation.Sync(Rotation, DefaultRotation, RotationChanged));

        // Sync layout engine with resolved props
        _layout.Mode = layoutMode;
        _layout.SingleIndex = current;
        _layout.RotationDegrees = rotation;
        _cachedCurrentPage = current;

        float targetViewportH = MathF.Max(160f, ViewportHeight);
        if (!_initialized)
        {
            _viewportSize = new Size(MathF.Max(320f, _viewportSize.Width), targetViewportH);
            _displayZoom = zoom;
            _targetZoom = zoom;
            _layout.Zoom = zoom;
            _pageDraft.Value = count > 0 ? (current + 1).ToString(CultureInfo.InvariantCulture) : "";
            _initialized = true;
        }
        else
        {
            if (MathF.Abs(_viewportSize.Height - targetViewportH) > 0.5f && _surfaceRef.Current is null)
            {
                _viewportSize = new Size(_viewportSize.Width, targetViewportH);
            }
            if (!_zoomAnimating && Math.Abs(_targetZoom - zoom) > 1e-4)
            {
                _targetZoom = zoom;
                _displayZoom = zoom;
                _layout.Zoom = zoom;
            }
        }

        // Apply fit zoom if active and viewport has room
        if (fitMode != PageFitMode.None && _layout.GetFitZoom(fitMode, _viewportSize) is { } fitZoom)
        {
            double clampedFit = ClampZoom(fitZoom);
            if (!_zoomAnimating)
            {
                _targetZoom = clampedFit;
                _displayZoom = clampedFit;
                _layout.Zoom = clampedFit;
            }
        }

        ApplyResponsiveMetrics(_viewportSize.Width);
        ClampOffsets();
        UpdateSchedulerView();

        UseEffect(() =>
        {
            WireSchedulerClock();
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            return () =>
            {
                StopAnimationLoop();
                _scheduler.ScheduleOnce = null;
                _scheduler.PostToUi = null;
                _scheduler.Reset();
                UnsubscribeSource();
            };
        });

        var rootChildren = new NodeList(3);
        PageViewerToolbar.State tbState = default;
        PageViewerToolbar.Callbacks tbCallbacks = default;

        if (ShowToolbar)
        {
            tbState = new PageViewerToolbar.State(
                CurrentPage: current,
                PageCount: count,
                Zoom: _targetZoom,
                MinZoom: MinZoom,
                MaxZoom: MaxZoom,
                LayoutMode: layoutMode,
                FitMode: fitMode,
                InteractionMode: interaction,
                RotationDegrees: rotation,
                IsZoomMenuOpen: _zoomMenuOpen.Value,
                IsNarrow: _isNarrow.Value,
                ShowRotationControls: ShowRotationControls,
                PageDraft: _pageDraft.Value,
                ToolbarStart: ToolbarStart,
                ToolbarEnd: ToolbarEnd);

            tbCallbacks = new PageViewerToolbar.Callbacks(
                OnPrevious: PreviousPage,
                OnNext: NextPage,
                OnPageDraftInput: val => _pageDraft.Value = val,
                OnPageDraftCommit: CommitPageDraft,
                OnPageDraftRevert: RevertPageDraft,
                OnZoomOut: ZoomOut,
                OnZoomReset: ResetZoom,
                OnZoomIn: ZoomIn,
                OnToggleZoomMenu: () => _zoomMenuOpen.Value = !_zoomMenuOpen.Value,
                OnSelectZoomStep: step =>
                {
                    _zoomMenuOpen.Value = false;
                    ChangeZoom(step, anchor: null, animate: true, clearFit: true);
                },
                OnSelectFitMode: SetFitMode,
                OnCycleLayout: CycleLayoutMode,
                OnRotateCcw: RotateCounterClockwise,
                OnRotateCw: RotateClockwise,
                OnToggleInteraction: ToggleInteractionMode);

            var tbRefs = new PageViewerToolbar.Refs(_pageTotalRef, _zoomReadoutRef);
            rootChildren.Add(PageViewerToolbar.Build(in tbState, in tbCallbacks, in tbRefs));
        }

        // ---- Retained DrawingSurface + Virtualized Overlay Slots ----
        _paintDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Height = targetViewportH,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = "block w-full select-none",
        };
        surface.Attributes["data-slot"] = "arc-page-viewer-surface";

        var viewportChildren = new NodeList(8) { surface };

        if (count == 0)
        {
            MaterializedOverlayCount = 0;
            viewportChildren.Add(new Div
            {
                Class = "pointer-events-none relative z-10 flex h-full w-full items-center justify-center",
                Children = [new UIText("No pages loaded.") { Class = "text-xs text-muted" }],
            });
        }
        else
        {
            // Materialize ONLY visible pages [first..last] (O(log n))!
            var (first, last) = _layout.GetVisibleRange(_offsetY, _offsetY + _viewportSize.Height, _viewportSize.Height);
            int materialized = 0;
            var rawPages = PageSource is null && ItemsSource is null ? Pages : null;

            for (int page = first; page <= last; page++)
            {
                var slotNode = BuildVirtualizedPageOverlay(page, rawPages, rotation);
                viewportChildren.Add(slotNode);
                materialized++;
            }
            MaterializedOverlayCount = materialized;
        }

        if (ContentOverlay is not null)
        {
            viewportChildren.Add(new Div
            {
                Class = "pointer-events-none absolute inset-0 z-20",
                Children = [ContentOverlay],
            });
        }

        string? effectiveError = !string.IsNullOrWhiteSpace(ErrorMessage)
            ? ErrorMessage
            : (_scheduler.HasError ? (_scheduler.LastErrorMessage ?? "Failed to load one or more pages.") : null);
        if (!string.IsNullOrWhiteSpace(effectiveError))
        {
            var retryBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1.5 rounded-control border border-danger/40 bg-surface px-3 text-xs font-medium text-danger hover:bg-danger-subtle transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    e.StopPropagation();
                    Retry();
                },
                Children =
                [
                    ArcParts.Glyph(ArcIcons.RefreshCw, "size-3.5 pointer-events-none"),
                    new UIText("Retry"),
                ],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-page-viewer-retry";

            var errorBanner = new Div
            {
                Role = Role.Alert,
                Class = "pointer-events-auto absolute inset-x-4 top-4 z-30 flex items-center justify-between gap-3 rounded-control border border-danger/40 bg-surface/95 px-3.5 py-2.5 shadow-floating",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 items-center gap-2",
                        Children =
                        [
                            ArcParts.Glyph(ArcIcons.TriangleAlert, "size-4 shrink-0 text-danger pointer-events-none"),
                            new UIText(effectiveError!) { Class = "truncate text-xs font-medium text-danger" },
                        ],
                    },
                    retryBtn,
                ],
            };
            errorBanner.Attributes["data-slot"] = "arc-page-viewer-error";
            viewportChildren.Add(errorBanner);
        }

        var viewport = new Div
        {
            Ref = _viewportRef,
            TabIndex = 0,
            Class = ArcParts.Cn(
                "relative w-full shrink-0 overflow-hidden outline-none select-none",
                interaction == PageInteractionMode.Pan || _spaceHeld
                    ? (_isPanning ? "cursor-grabbing" : "cursor-grab")
                    : "cursor-default"),
            Style = FormattableString.Invariant($"height: {targetViewportH:0.##}px;"),
            OnFocus = _ => { _isFocused = true; InvalidateSurface(); },
            OnBlur = _ => { _isFocused = false; _spaceHeld = false; EndPan(); InvalidateSurface(); },
            OnKeyDown = OnViewportKeyDown,
            OnKeyUp = OnViewportKeyUp,
            OnWheel = OnViewportWheel,
            OnPointerDown = OnViewportPointerDown,
            OnPointerMove = OnViewportPointerMove,
            OnPointerUp = OnViewportPointerUp,
            Children = viewportChildren,
        };
        viewport.Attributes["data-slot"] = "arc-page-viewer-viewport";

        if (LeadingPane is not null)
        {
            var body = new Div
            {
                Class = "flex w-full min-w-0 flex-1 overflow-hidden",
                Children = [LeadingPane, viewport],
            };
            rootChildren.Add(body);
        }
        else
        {
            rootChildren.Add(viewport);
        }

        if (ShowToolbar && _zoomMenuOpen.Value && count > 0)
        {
            rootChildren.Add(PageViewerToolbar.BuildZoomMenu(in tbState, in tbCallbacks));
        }

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = count > 0
                ? string.Format(CultureInfo.InvariantCulture, "Document page viewer, page {0} of {1}", current + 1, count)
                : "Document page viewer",
            Children = rootChildren,
        };
        root.Attributes["data-page"] = current.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-page-count"] = count.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-zoom"] = _targetZoom.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["data-layout"] = layoutMode.ToString().ToLowerInvariant();
        root.Attributes["data-fit"] = fitMode.ToString().ToLowerInvariant();
        root.Attributes["data-interaction"] = interaction.ToString().ToLowerInvariant();
        root.Attributes["data-rotation"] = rotation.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-loading"] = _scheduler.IsLoading ? "true" : "false";
        root.Attributes["data-error"] = HasError ? "true" : "false";
        root.Attributes["data-panning"] = _isPanning ? "true" : "false";
        root.Attributes["data-empty"] = count == 0 ? "true" : "false";

        return ArcParts.Style(
            root,
            "arc-page-viewer",
            "relative flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    // ---- Virtualized Overlay Slot Builder (ONLY visible pages!) ----

    private Node BuildVirtualizedPageOverlay(int pageIndex, IReadOnlyList<PageViewerPage>? rawPages, int rotationDegrees)
    {
        var rect = _layout.GetPageRect(pageIndex, _viewportSize);
        float left = (float)(rect.X - _offsetX);
        float top = (float)(rect.Y - _offsetY);

        if (!_overlaySlotRefs.TryGetValue(pageIndex, out var slotRef))
        {
            slotRef = new Ref<Element>();
            _overlaySlotRefs[pageIndex] = slotRef;
        }

        var children = new NodeList(1);
        string key = "pv-page-" + pageIndex.ToString(CultureInfo.InvariantCulture);
        bool pointerPassThrough = true;

        if (rawPages is not null && (uint)pageIndex < (uint)rawPages.Count)
        {
            var page = rawPages[pageIndex];
            key = !string.IsNullOrEmpty(page.Id) ? page.Id : key;

            if (page.Content is not null)
            {
                pointerPassThrough = false;
                children.Add(page.Content);
            }
            else if (page.Image is null)
            {
                // Clean typographic paper overlay (keeps TextContent accessible while paper & shadow render on DrawingSurface)
                children.Add(new Div
                {
                    Class = "flex h-full w-full flex-col justify-between p-5 text-[#18181B]",
                    Children =
                    [
                        new UIText(page.Title ?? ("Page " + (pageIndex + 1).ToString(CultureInfo.InvariantCulture)))
                        {
                            Class = "text-sm font-semibold",
                        },
                        new UIText("Page " + (pageIndex + 1).ToString(CultureInfo.InvariantCulture))
                        {
                            Class = "self-end text-[11px] tabular-nums text-[#71717A]",
                        },
                    ],
                });
            }
        }

        string rotCss = rotationDegrees != 0
            ? FormattableString.Invariant($" rotate({rotationDegrees}deg)")
            : string.Empty;

        var overlay = new Div
        {
            Key = key,
            Ref = slotRef,
            Class = ArcParts.Cn(
                "absolute left-0 top-0 z-10 overflow-hidden rounded-[4px]",
                pointerPassThrough ? "pointer-events-none" : "pointer-events-auto"),
            Style = FormattableString.Invariant(
                $"width: {rect.Width:0.##}px; height: {rect.Height:0.##}px; transform: translate({left:0.##}px, {top:0.##}px){rotCss};"),
            Children = children,
        };
        overlay.Attributes["data-slot"] = "arc-page-viewer-page";
        overlay.Attributes["data-page-index"] = pageIndex.ToString(CultureInfo.InvariantCulture);
        return overlay;
    }

    // ---- Retained DrawingSurface Paint (ZERO DOM rebuilds!) ----

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }

        var nextSize = box.Size;
        bool sizeChanged = MathF.Abs(nextSize.Width - _viewportSize.Width) > 0.5f
            || MathF.Abs(nextSize.Height - _viewportSize.Height) > 0.5f;
        bool scaleChanged = MathF.Abs(scale - _deviceScale) > 0.01f;

        if (!sizeChanged && !scaleChanged)
        {
            return;
        }

        PageAnchor? centerAnchor = _layout.PageCount > 0 && _viewportSize.Width > 0f && _viewportSize.Height > 0f
            ? CaptureAnchor(new Point(_viewportSize.Width * 0.5f, _viewportSize.Height * 0.5f)) with
            {
                ViewportPoint = new Point(nextSize.Width * 0.5f, nextSize.Height * 0.5f),
            }
            : null;

        _viewportSize = nextSize;
        _deviceScale = scale > 0.1f ? scale : 1f;

        ApplyResponsiveMetrics(nextSize.Width);
        ApplyFitIfNeeded(animate: false);
        if (centerAnchor is { } a)
        {
            ApplyAnchorOffset(a);
        }
        else
        {
            ClampOffsets();
        }
        UpdateSchedulerView();
        InvalidateSurface();
        SyncVisibleOverlayPositions();
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        if (ctx.ContentBox.Width > 1f && ctx.ContentBox.Height > 1f)
        {
            _viewportSize = ctx.ContentBox.Size;
        }
        _deviceScale = ctx.Scale > 0.1f ? ctx.Scale : 1f;

        var tokens = ArcThemeManager.PeekTokens();
        var palette = PageViewerTokens.ResolvePalette(tokens);
        var rawPages = PageSource is null && ItemsSource is null ? Pages : null;

        _presenter.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            _deviceScale,
            _layout,
            _scheduler,
            rawPages,
            _layers,
            _offsetX,
            _offsetY,
            _layout.RotationDegrees,
            _isFocused,
            in palette,
            ctx.TextEngine);
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- Keyboard, Wheel, and Pointer Interaction (ZERO DOM rebuilds for scroll/zoom/pan!) ----

    private void OnViewportKeyDown(KeyEvent e)
    {
        if (e.Key == " ")
        {
            _spaceHeld = true;
            e.PreventDefault();
            return;
        }

        bool mod = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;

        if (e.Key is "+" or "=" || (mod && e.Key == "+"))
        {
            e.PreventDefault();
            ZoomIn();
            return;
        }
        if (e.Key is "-" or "_" || (mod && e.Key == "-"))
        {
            e.PreventDefault();
            ZoomOut();
            return;
        }
        if (e.Key == "0")
        {
            e.PreventDefault();
            ResetZoom();
            return;
        }
        if (e.Key is "r" or "R" && !mod)
        {
            e.PreventDefault();
            if ((e.Modifiers & KeyModifiers.Shift) != 0) RotateCounterClockwise();
            else RotateClockwise();
            return;
        }
        if (e.Key == "Home")
        {
            e.PreventDefault();
            GoToPage(0);
            return;
        }
        if (e.Key == "End")
        {
            e.PreventDefault();
            GoToPage(Math.Max(0, _layout.PageCount - 1));
            return;
        }
        if (e.Key == "PageDown")
        {
            e.PreventDefault();
            if (_layout.Mode == PageLayoutMode.Single) GoToPage(_cachedCurrentPage + 1, animate: false);
            else ScrollBy(0.0, _viewportSize.Height);
            return;
        }
        if (e.Key == "PageUp")
        {
            e.PreventDefault();
            if (_layout.Mode == PageLayoutMode.Single) GoToPage(_cachedCurrentPage - 1, animate: false);
            else ScrollBy(0.0, -_viewportSize.Height);
            return;
        }
        if (e.Key == "ArrowRight")
        {
            e.PreventDefault();
            if (_layout.Mode == PageLayoutMode.Single) GoToPage(_cachedCurrentPage + 1, animate: false);
            else ScrollBy(PageViewerTokens.ArrowKeyStep, 0.0);
            return;
        }
        if (e.Key == "ArrowLeft")
        {
            e.PreventDefault();
            if (_layout.Mode == PageLayoutMode.Single) GoToPage(_cachedCurrentPage - 1, animate: false);
            else ScrollBy(-PageViewerTokens.ArrowKeyStep, 0.0);
            return;
        }
        if (e.Key == "ArrowDown")
        {
            e.PreventDefault();
            ScrollBy(0.0, PageViewerTokens.ArrowKeyStep);
            return;
        }
        if (e.Key == "ArrowUp")
        {
            e.PreventDefault();
            ScrollBy(0.0, -PageViewerTokens.ArrowKeyStep);
        }
    }

    private void OnViewportKeyUp(KeyEvent e)
    {
        if (e.Key == " ")
        {
            _spaceHeld = false;
        }
    }

    private void OnViewportWheel(WheelEvent e)
    {
        if (_layout.PageCount == 0) return;

        bool zoomMod = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (zoomMod)
        {
            e.PreventDefault();
            double delta = -e.DeltaY;
            double factor = Math.Exp(Math.Clamp(delta * 0.0025, -0.35, 0.35));
            var local = ToViewportLocal(e.Position);
            ZoomBy(factor, local);
            return;
        }

        e.PreventDefault();
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        double dx = shift ? e.DeltaY : e.DeltaX;
        double dy = shift ? 0.0 : e.DeltaY;
        ScrollBy(dx, dy);
    }

    private void OnViewportPointerDown(PointerEvent e)
    {
        if (_layout.PageCount == 0) return;
        var local = ToViewportLocal(e.Position);

        var mode = _interactionMode.Sync(InteractionMode, DefaultInteractionMode, InteractionModeChanged);
        bool middle = e.Button == PointerButtons.Middle;
        bool panDrag = (e.Button == PointerButtons.Left && (mode == PageInteractionMode.Pan || _spaceHeld)) || middle;

        if (panDrag)
        {
            StopScrollAnimation();
            _isPanning = true;
            _panPointerId = e.PointerId;
            _panStart = local;
            _panStartOffsetX = _offsetX;
            _panStartOffsetY = _offsetY;
            _rootRef.Current?.SetAttributeOverride("data-panning", "true");
            e.PreventDefault();
            return;
        }

        if (e.Button == PointerButtons.Left && DispatchLayers(LayerEventKind.Pressed, local, e.Modifiers, 1))
        {
            _layerHasDrag = true;
            e.PreventDefault();
        }
    }

    private void OnViewportPointerMove(PointerEvent e)
    {
        var local = ToViewportLocal(e.Position);
        if (_isPanning && e.PointerId == _panPointerId)
        {
            double nextX = _panStartOffsetX - (local.X - _panStart.X);
            double nextY = _panStartOffsetY - (local.Y - _panStart.Y);
            SetOffsetImperative(nextX, nextY);
            e.PreventDefault();
            return;
        }

        if (_layers.Count > 0)
        {
            if (DispatchLayers(LayerEventKind.Moved, local, e.Modifiers, 0))
            {
                e.PreventDefault();
            }
        }
    }

    private void OnViewportPointerUp(PointerEvent e)
    {
        if (_isPanning && e.PointerId == _panPointerId)
        {
            EndPan();
            e.PreventDefault();
            return;
        }

        if (_layerHasDrag)
        {
            var local = ToViewportLocal(e.Position);
            DispatchLayers(LayerEventKind.Released, local, e.Modifiers, 0);
            _layerHasDrag = false;
            e.PreventDefault();
        }
    }

    private void EndPan()
    {
        if (_isPanning)
        {
            _isPanning = false;
            _panPointerId = -1;
            _rootRef.Current?.SetAttributeOverride("data-panning", "false");
        }
    }

    private enum LayerEventKind { Pressed, Moved, Released }

    private bool DispatchLayers(LayerEventKind kind, Point localPos, KeyModifiers modifiers, int clickCount)
    {
        if (_layers.Count == 0) return false;

        var content = new Point((float)(localPos.X + _offsetX), (float)(localPos.Y + _offsetY));
        int page;
        Point pointInPage;
        if (_layerHasDrag)
        {
            (page, pointInPage) = _layout.Locate(content, _viewportSize);
        }
        else if (!_layout.HitTest(content, _viewportSize, out page, out pointInPage))
        {
            return false;
        }

        var args = new PageLayerPointerArgs(page, pointInPage, modifiers, clickCount);
        for (int i = _layers.Count - 1; i >= 0; i--)
        {
            switch (kind)
            {
                case LayerEventKind.Pressed:
                    _layers[i].OnPointerPressed(args);
                    break;
                case LayerEventKind.Moved:
                    _layers[i].OnPointerMoved(args);
                    break;
                case LayerEventKind.Released:
                    _layers[i].OnPointerReleased(args);
                    break;
            }
            if (args.Handled) return true;
        }
        return false;
    }

    // ---- Source Synchronization ----

    private void SyncEffectiveSource()
    {
        IPageSource? desired;
        if (PageSource is not null)
        {
            desired = PageSource;
        }
        else if (ItemsSource is not null)
        {
            if (!ReferenceEquals(ItemsSource, _lastItemsSource))
            {
                _lastItemsSource = ItemsSource;
                _itemsAdapter = new ImagePageSource(ItemsSource);
            }
            desired = _itemsAdapter;
        }
        else
        {
            var pages = Pages ?? Array.Empty<PageViewerPage>();
            if (_pagesAdapter is null)
            {
                _pagesAdapter = new PageViewerPageSource(pages);
                _lastRawPages = pages;
                _lastRawPagesCount = pages.Count;
            }
            else if (!ReferenceEquals(pages, _lastRawPages) || pages.Count != _lastRawPagesCount)
            {
                _lastRawPages = pages;
                _lastRawPagesCount = pages.Count;
                _pagesAdapter.Update(pages);
            }
            desired = _pagesAdapter;
        }

        if (!ReferenceEquals(desired, _effectiveSource))
        {
            UnsubscribeSource();
            _effectiveSource = desired;
            SubscribeSource();
            _scheduler.SetSource(desired);
            ReloadLayoutFromSource();
        }
        else if (_effectiveSource is not null && _layout.PageCount != _effectiveSource.PageCount)
        {
            ReloadLayoutFromSource();
        }
    }

    private void SubscribeSource()
    {
        if (_effectiveSource is not null)
        {
            _effectiveSource.PagesChanged += OnSourcePagesChanged;
        }
    }

    private void UnsubscribeSource()
    {
        if (_effectiveSource is not null)
        {
            _effectiveSource.PagesChanged -= OnSourcePagesChanged;
        }
    }

    private void OnSourcePagesChanged(object? sender, EventArgs e)
    {
        _scheduler.Reset();
        ReloadLayoutFromSource();
        _sourceRevision.Value = _sourceRevision.Peek() + 1;
    }

    private void ReloadLayoutFromSource()
    {
        var source = _effectiveSource;
        int count = source?.PageCount ?? 0;
        _layout.SetPages(count, i => source!.GetPageSize(i));
        _overlaySlotRefs.Clear();
    }

    // ---- Zoom, Fit, Scroll & Spring Loop (Zero Idle Timers!) ----

    private void ChangeZoom(double target, Point? anchor, bool animate, bool clearFit)
    {
        double coerced = ClampZoom(target);
        if (clearFit && _fitMode.Sync(FitMode, DefaultFitMode, FitModeChanged) != PageFitMode.None)
        {
            _fitMode.Set(PageFitMode.None);
        }

        _targetZoom = coerced;
        _zoom.Set(coerced);

        var anchorPt = anchor ?? new Point(_viewportSize.Width * 0.5f, _viewportSize.Height * 0.5f);
        _zoomAnchor = CaptureAnchor(anchorPt);

        if (animate && EffectiveMotionLevel == ArcMotionLevel.Full && IsMounted && Math.Abs(_displayZoom - coerced) > 1e-4)
        {
            _zoomAnimating = true;
            EnsureAnimationLoop();
            return;
        }

        StopZoomAnimation();
        _displayZoom = coerced;
        _layout.Zoom = coerced;
        if (_zoomAnchor is { } a)
        {
            ApplyAnchorOffset(a);
        }
        UpdateSchedulerView();
        InvalidateSurface();
        SyncVisibleOverlayPositions();
        SyncImperativeReadouts();
    }

    private void ApplyFitIfNeeded(bool animate)
    {
        var fit = _fitMode.Sync(FitMode, DefaultFitMode, FitModeChanged);
        if (fit == PageFitMode.None || _layout.GetFitZoom(fit, _viewportSize) is not { } fitZoom)
        {
            return;
        }
        double coerced = ClampZoom(fitZoom);
        if (Math.Abs(coerced - _targetZoom) < 1e-4)
        {
            return;
        }
        ChangeZoom(coerced, anchor: null, animate: animate, clearFit: false);
    }

    private void SetOffsetImperative(double x, double y)
    {
        var (cx, cy) = ClampOffsetValues(x, y);
        if (Math.Abs(cx - _offsetX) < 0.01 && Math.Abs(cy - _offsetY) < 0.01)
        {
            return;
        }

        _offsetX = cx;
        _offsetY = cy;
        UpdateSchedulerView();
        InvalidateSurface();
        SyncVisibleOverlayPositions();

        // Update current page readout imperatively without triggering Component.Build()!
        if (_layout.Mode != PageLayoutMode.Single && _layout.PageCount > 0)
        {
            int nextPage = _layout.PageIndexAt(_offsetY + _viewportSize.Height * 0.5, _viewportSize.Height);
            if (nextPage != _cachedCurrentPage)
            {
                int old = _cachedCurrentPage;
                _cachedCurrentPage = nextPage;
                _rootRef.Current?.SetAttributeOverride("data-page", nextPage.ToString(CultureInfo.InvariantCulture));
                CurrentPageChanged?.Invoke(nextPage);
                OnPageChanged?.Invoke(new PageChangedEventArgs(old, nextPage));
            }
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _zoomAnimating = false;
        _scrollAnimating = false;
        _zoomVel = 0.0;
        _scrollVelX = 0.0;
        _scrollVelY = 0.0;
    }

    private void StopZoomAnimation()
    {
        _zoomAnimating = false;
        _zoomVel = 0.0;
        if (!_scrollAnimating)
        {
            StopAnimationLoop();
        }
    }

    private void StopScrollAnimation()
    {
        _scrollAnimating = false;
        _scrollVelX = 0.0;
        _scrollVelY = 0.0;
        if (!_zoomAnimating)
        {
            StopAnimationLoop();
        }
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted)
        {
            StopAnimationLoop();
            return;
        }
        const double dt = 0.016;
        bool anyMoving = false;

        if (_zoomAnimating)
        {
            var (disp, vel) = SpringSolver.Evaluate(in ArcMotionPresets.Snappy, _displayZoom - _targetZoom, _zoomVel, dt);
            _displayZoom = _targetZoom + disp;
            _zoomVel = vel;

            if (Math.Abs(disp) < 0.0005 && Math.Abs(vel) < 0.002)
            {
                _displayZoom = _targetZoom;
                _zoomVel = 0.0;
                _zoomAnimating = false;
            }
            else
            {
                anyMoving = true;
            }

            _layout.Zoom = _displayZoom;
            if (_zoomAnchor is { } a)
            {
                ApplyAnchorOffset(a);
            }
        }

        if (_scrollAnimating)
        {
            var (dx, vx) = SpringSolver.Evaluate(in ArcMotionPresets.Smooth, _offsetX - _targetScrollX, _scrollVelX, dt);
            var (dy, vy) = SpringSolver.Evaluate(in ArcMotionPresets.Smooth, _offsetY - _targetScrollY, _scrollVelY, dt);
            _offsetX = _targetScrollX + dx;
            _offsetY = _targetScrollY + dy;
            _scrollVelX = vx;
            _scrollVelY = vy;

            if (Math.Abs(dx) < 0.25 && Math.Abs(dy) < 0.25 && Math.Abs(vx) < 1.0 && Math.Abs(vy) < 1.0)
            {
                _offsetX = _targetScrollX;
                _offsetY = _targetScrollY;
                _scrollVelX = 0.0;
                _scrollVelY = 0.0;
                _scrollAnimating = false;
            }
            else
            {
                anyMoving = true;
            }
            ClampOffsets();
        }

        UpdateSchedulerView();
        InvalidateSurface();
        SyncVisibleOverlayPositions();
        SyncImperativeReadouts();

        if (anyMoving && IsMounted && Root?.Clock is { } clock)
        {
            _tickAction ??= OnAnimationTick;
            _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
        }
        else if (!anyMoving)
        {
            StopAnimationLoop();
        }
    }

    // ---- Toolbar Action Helpers ----

    private void CommitPageDraft()
    {
        if (int.TryParse(_pageDraft.Peek().Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int oneBased))
        {
            GoToPage(oneBased - 1);
        }
        else
        {
            RevertPageDraft();
        }
    }

    private void RevertPageDraft()
    {
        _pageDraft.Value = _layout.PageCount > 0
            ? (_cachedCurrentPage + 1).ToString(CultureInfo.InvariantCulture)
            : "";
    }

    private void CycleLayoutMode()
    {
        var current = _layoutMode.Sync(LayoutMode, DefaultLayoutMode, LayoutModeChanged);
        var next = current switch
        {
            PageLayoutMode.Single => PageLayoutMode.Continuous,
            PageLayoutMode.Continuous => PageLayoutMode.TwoPage,
            _ => PageLayoutMode.Single,
        };
        _layoutMode.Set(next);
        _layout.Mode = next;
        _layout.SingleIndex = _cachedCurrentPage;
        ApplyFitIfNeeded(animate: false);
        ClampOffsets();
        UpdateSchedulerView();
        InvalidateSurface();
    }

    private void ToggleInteractionMode()
    {
        var current = _interactionMode.Sync(InteractionMode, DefaultInteractionMode, InteractionModeChanged);
        _interactionMode.Set(current == PageInteractionMode.Pan ? PageInteractionMode.Select : PageInteractionMode.Pan);
    }

    // ---- Internal Helpers ----

    private void WireSchedulerClock()
    {
        _scheduler.ScheduleOnce = (delay, action) =>
        {
            if (Root?.Clock is { } clock)
            {
                return clock.Schedule(delay, action);
            }
            action();
            return NoopDisposable.Instance;
        };
        _scheduler.PostToUi = action =>
        {
            if (Root?.Clock is { } clock)
            {
                _ = clock.Schedule(TimeSpan.Zero, action);
            }
            else
            {
                action();
            }
        };
    }

    private sealed class NoopDisposable : IDisposable
    {
        public static readonly NoopDisposable Instance = new();
        public void Dispose() { }
    }

    private void OnSchedulerChanged() => InvalidateSurface();

    private void OnSchedulerLoadingChanged()
    {
        _rootRef.Current?.SetAttributeOverride("data-loading", _scheduler.IsLoading ? "true" : "false");
    }

    private void OnSchedulerFailureChanged()
    {
        _rootRef.Current?.SetAttributeOverride("data-error", HasError ? "true" : "false");
        if (IsMounted)
        {
            _sourceRevision.Value = _sourceRevision.Peek() + 1;
        }
    }

    private void ApplyResponsiveMetrics(double viewportWidth)
    {
        double pad = viewportWidth > 0.0 && viewportWidth < PageViewerTokens.NarrowCanvasWidth
            ? PageViewerTokens.CanvasPaddingNarrow
            : PageViewerTokens.CanvasPadding;
        _layout.Padding = pad;
        _layout.Spacing = PageViewerTokens.PageSpacing;

        bool narrow = viewportWidth > 0.0 && viewportWidth < PageViewerTokens.NarrowToolbarWidth;
        if (_isNarrow.Peek() != narrow && IsMounted)
        {
            _isNarrow.Value = narrow;
        }
    }

    private void UpdateSchedulerView()
    {
        if (_viewportSize.Width <= 0f || _viewportSize.Height <= 0f) return;
        var (first, last) = _layout.GetVisibleRange(_offsetY, _offsetY + _viewportSize.Height, _viewportSize.Height);
        _scheduler.Update(new PageViewState(
            first,
            last,
            _layout.Zoom,
            _deviceScale,
            new Rect((float)_offsetX, (float)_offsetY, _viewportSize.Width, _viewportSize.Height)));
    }

    private PageAnchor CaptureAnchor(Point viewportPoint)
    {
        var contentPt = new Point((float)(viewportPoint.X + _offsetX), (float)(viewportPoint.Y + _offsetY));
        var (page, pt) = _layout.Locate(contentPt, _viewportSize);
        return new PageAnchor(viewportPoint, page, pt);
    }

    private void ApplyAnchorOffset(in PageAnchor anchor)
    {
        var contentPt = _layout.ToContent(anchor.PageIndex, anchor.PointInPage, _viewportSize);
        var (cx, cy) = ClampOffsetValues(contentPt.X - anchor.ViewportPoint.X, contentPt.Y - anchor.ViewportPoint.Y);
        _offsetX = cx;
        _offsetY = cy;
    }

    private void ClampOffsets()
    {
        var (cx, cy) = ClampOffsetValues(_offsetX, _offsetY);
        _offsetX = cx;
        _offsetY = cy;
    }

    private (double X, double Y) ClampOffsetValues(double x, double y)
    {
        var content = _layout.ContentSize;
        double maxX = Math.Max(0.0, content.Width - _viewportSize.Width);
        double maxY = Math.Max(0.0, content.Height - _viewportSize.Height);
        return (Math.Clamp(x, 0.0, maxX), Math.Clamp(y, 0.0, maxY));
    }

    private void SyncVisibleOverlayPositions()
    {
        if (_overlaySlotRefs.Count == 0) return;
        int rot = _layout.RotationDegrees;
        string rotCss = rot != 0 ? FormattableString.Invariant($" rotate({rot}deg)") : string.Empty;

        foreach (var kvp in _overlaySlotRefs)
        {
            if (kvp.Value.Current is not { } el) continue;
            int idx = kvp.Key;
            if ((uint)idx >= (uint)_layout.PageCount) continue;

            var rect = _layout.GetPageRect(idx, _viewportSize);
            float left = (float)(rect.X - _offsetX);
            float top = (float)(rect.Y - _offsetY);
            el.SetStyleOverride("width", FormattableString.Invariant($"{rect.Width:0.##}px"));
            el.SetStyleOverride("height", FormattableString.Invariant($"{rect.Height:0.##}px"));
            el.SetStyleOverride("transform", FormattableString.Invariant($"translate({left:0.##}px, {top:0.##}px){rotCss}"));
        }
    }

    private void SyncImperativeReadouts()
    {
        _rootRef.Current?.SetAttributeOverride("data-zoom", _targetZoom.ToString("0.##", CultureInfo.InvariantCulture));
    }

    private double ClampZoom(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return 1.0;
        double min = Math.Max(0.05, MinZoom);
        double max = Math.Max(min, MaxZoom);
        return Math.Clamp(Math.Round(value * 1000.0) / 1000.0, min, max);
    }

    private Point ToViewportLocal(Point clientPos)
    {
        if (_viewportRef.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            return new Point(clientPos.X - box.X, clientPos.Y - box.Y);
        }
        return clientPos;
    }

    private static double ShiftIntoView(double offset, double viewportLength, double start, double end)
    {
        if (start >= offset && end <= offset + viewportLength) return offset;
        return end - start > viewportLength || start < offset ? start : end - viewportLength;
    }
}
