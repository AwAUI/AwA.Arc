using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One visual card or photograph placed on an <see cref="InfiniteMoodboard"/>.</summary>
public sealed class MoodboardItem
{
    /// <summary>An optional stable identifier for deterministic procedural art and aspect ratio seeding.</summary>
    public string Id { get; set; } = "";

    /// <summary>The item's title, displayed in the expanded caption bar and exposed for accessibility.</summary>
    public string Title { get; set; } = "";

    /// <summary>An optional secondary caption or description shown in the expanded lightbox view.</summary>
    public string? Caption { get; set; }

    /// <summary>
    /// Optional bitmap image rendered with UniformToFill cropping. When null, the moodboard renders
    /// an OKLCH editorial gradient and geometric motif composition derived from <see cref="AccentColor"/>.
    /// </summary>
    public Bitmap? Image { get; set; }

    /// <summary>Optional custom procedural painter invoked inside the clipped card bounds when <see cref="Image"/> is null.</summary>
    public Action<DrawingContext, Rect>? Painter { get; set; }

    /// <summary>
    /// The item's width divided by its height. 0 (default) uses <see cref="Image"/>'s natural aspect ratio
    /// or a deterministic editorial ratio from <c>TKCode.Arc</c>.
    /// </summary>
    public double AspectRatio { get; set; }

    /// <summary>Optional accent seed color used for the built-in OKLCH procedural artwork.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Whether the item can be focused, invoked and expanded (default true).</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Whether the item is tiled onto the board and included in navigation (default true).</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Accessible name for this item (matching <c>TKCode.Arc.MoodboardItem.AccessibleName</c>).</summary>
    internal string AccessibleName(int fallbackIndex)
    {
        if (!string.IsNullOrWhiteSpace(Title))
        {
            return Title;
        }
        if (!string.IsNullOrWhiteSpace(Caption))
        {
            return Caption!;
        }
        if (!string.IsNullOrWhiteSpace(Id))
        {
            return Id;
        }
        return string.Format(CultureInfo.InvariantCulture, "Photo {0}", fallbackIndex + 1);
    }

    /// <summary>Deterministic FNV-1a / Murmur hash seed for procedural artwork and default aspect ratios.</summary>
    internal int StableSeed(int fallbackIndex)
    {
        string? key = !string.IsNullOrEmpty(Id)
            ? Id
            : !string.IsNullOrEmpty(Title)
                ? Title
                : Caption;
        if (!string.IsNullOrEmpty(key))
        {
            unchecked
            {
                int hash = (int)2166136261;
                foreach (char c in key)
                {
                    hash = (hash ^ c) * 16777619;
                }
                return hash & 0x7fffffff;
            }
        }
        unchecked
        {
            uint x = (uint)(fallbackIndex + 1) * 2654435761u;
            x ^= x >> 16;
            x *= 2246822519u;
            x ^= x >> 13;
            return (int)(x & 0x7fffffff);
        }
    }
}

/// <summary>
/// Endless 2D editorial moodboard canvas (1:1 fidelity port of <c>TKCode.Arc.InfiniteMoodboard</c>):
/// deterministic toroidal tiling with zero overlap and non-repeating neighbors, world-locked spatial dot grid,
/// smooth pointer drag with frame-rate-independent exponential momentum coasting, depth-driven parallax trailing
/// and velocity tilt, cursor-centered wheel zoom + floating zoom/reset HUD, and a shared-element spring morph
/// that expands any tile to fill the frame with pull-down-to-dismiss and reverse return flight.
/// </summary>
public sealed partial class InfiniteMoodboard : Component
{
    private const double MinZoom = 0.50;
    private const double MaxZoom = 2.00;
    private const float BoardDragThresholdPx = 5f;
    private const float DismissDragThresholdPx = 6f;

    private enum ActiveDragMode : byte
    {
        None = 0,
        Board = 1,
        Dismiss = 2,
    }

    private static readonly IReadOnlyList<MoodboardItem> s_defaultItems = InfiniteMoodboardArtwork.CreateEditorialStudies();

    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _boardRef = new();
    private readonly Ref<Element> _hudRef = new();
    private readonly Ref<Element> _chromeRef = new();
    private readonly Ref<Element> _closeBtnRef = new();
    private readonly Ref<Element> _prevBtnRef = new();
    private readonly Ref<Element> _nextBtnRef = new();

    // Discrete UI states ONLY — NEVER mutated inside 60fps animation/physics callbacks!
    private readonly State<int> _chromeVersion = new(0);
    private readonly State<int> _zoomPercent = new(100);

    private readonly List<MoodboardItem> _visibleItems = new();
    private readonly List<MoodboardPaintedTile> _paintedTiles = new();
    private readonly InfiniteMoodboardPhysics.VelocityWindow _velocityWindow = new();

    private int _rowStride;
    private Size _viewportSize = new(640f, 420f);
    private double _canvasZoom = 1.0;

    // Live camera & physics state (60fps zero-DOM-rebuild loop)
    private Point _panOffset;
    private Point _velocity;
    private Point _trailOffset;
    private Point _trailTarget;
    private double _tiltRadians;
    private Point? _glideTarget;

    // Live expansion / shared-element spring morph state
    private MoodboardItem? _selectedItem;
    private MoodboardItem? _lastControlledSelected;
    private MoodboardItem? _shownExpandedItem;
    private MoodboardCellKey? _expandedCell;
    private Rect _expandedTargetRect;
    private Rect _currentExpandedRect;
    private bool _fliesOnExpansion = true;
    private double _expansionValue;
    private double _expansionVelocity;
    private double _expansionTarget;
    private double _reducedFadeElapsed;
    private double _reducedFadeStart;
    private bool _isExpansionAnimating;

    // Pull-down-to-dismiss state
    private double _pullOffsetY;
    private double _pullVelocityY;
    private double _closingPullStart;
    private bool _isPullReturning;

    // Pointer / keyboard interaction state
    private ActiveDragMode _dragMode;
    private long _dragPointerId = -1;
    private Point _dragStartLocal;
    private Point _dragStartPan;
    private bool _dragMoved;
    private bool _isDraggingBoard;
    private bool _isDraggingDismiss;
    private double _dragClockMs;
    private MoodboardCellKey? _hoveredCell;
    private MoodboardCellKey? _focusedCell;
    private bool _keyboardFocusVisible;

    private IDisposable? _frameTimer;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;

    /// <summary>The items tiled infinitely across the canvas; defaults to the 12 official ArcGallery editorial studies.</summary>
    public IReadOnlyList<MoodboardItem>? Items { get; set; }

    /// <summary>Optional controlled/initial expanded item.</summary>
    public MoodboardItem? SelectedItem { get; set; }

    /// <summary>Optional explicit viewport width in pixels; when null, fills container width (<c>w-full</c>).</summary>
    public float? Width { get; set; }

    /// <summary>Viewport height in pixels (default 420, clamped to at least 240).</summary>
    public float Height { get; set; } = 420f;

    /// <summary>Width of one cell slot in the infinite tiling grid, in pixels (default 200, clamped 48..800).</summary>
    public float CellWidth { get; set; } = 200f;

    /// <summary>Height of one cell slot in the infinite tiling grid, in pixels (default 220, clamped 48..800).</summary>
    public float CellHeight { get; set; } = 220f;

    /// <summary>Minimum spacing between adjacent cells in pixels (default 18, clamped 0..160).</summary>
    public float Gap { get; set; } = 18f;

    /// <summary>Per-60Hz-frame momentum retention factor while coasting (default 0.94, clamped 0.5..0.995).</summary>
    public double Friction { get; set; } = 0.94;

    /// <summary>Whether clicking/activating a photo expands it full frame and wheel zoom is enabled (default true).</summary>
    public bool IsZoomEnabled { get; set; } = true;

    /// <summary>Whether the floating caption pill is displayed beneath the expanded photo (default true).</summary>
    public bool ShowCaptions { get; set; } = true;

    /// <summary>Whether the floating top-right zoom and reset HUD pill is displayed on the canvas (default true).</summary>
    public bool ShowZoomControls { get; set; } = true;

    /// <summary>Accessible name of the moodboard region (default "Moodboard").</summary>
    public string Label { get; set; } = "Moodboard";

    /// <summary>Invoked when a tile is clicked/tapped or activated with Enter/Space.</summary>
    public Action<MoodboardItem, int>? OnItemInvoked { get; set; }

    /// <summary>Invoked whenever the expanded photo selection changes (opened, switched, or closed).</summary>
    public Action<MoodboardItem?, MoodboardItem?>? OnSelectionChanged { get; set; }

    /// <summary>Optional callback receiving the mounted <see cref="InfiniteMoodboard"/> instance for imperative control (e.g. <see cref="ResetView"/>, <see cref="Close"/>).</summary>
    public Action<InfiniteMoodboard>? OnReady { get; set; }

    /// <summary>Optional extra CSS/Tailwind classes for the outer moodboard frame.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while an item is currently expanded in the lightbox overlay.</summary>
    public bool IsExpanded => _selectedItem is not null;

    // Internal inspection properties for fidelity testing
    internal Point PanOffset => _panOffset;
    internal Point Velocity => _velocity;
    internal Point TrailOffset => _trailOffset;
    internal double TiltRadians => _tiltRadians;
    internal double CanvasZoom => _canvasZoom;
    internal double ExpansionProgress => _expansionValue;
    internal Rect CurrentExpandedRect => _currentExpandedRect;
    internal MoodboardItem? CurrentSelectedItem => _selectedItem;
    internal MoodboardItem? ShownExpandedItem => _shownExpandedItem;
    internal MoodboardCellKey? ExpandedCell => _expandedCell;
    internal int VisibleTileCount => _paintedTiles.Count;
    internal bool IsDraggingBoard => _isDraggingBoard;
    internal bool IsDraggingDismiss => _isDraggingDismiss;
    internal bool IsAnimating => _frameTimer is not null;
    internal (double PeriodW, double PeriodH) ToroidalPeriod
    {
        get
        {
            SyncVisibleItems();
            var (px, py) = InfiniteMoodboardTiling.PeriodCells(_visibleItems.Count);
            return (px * (ClampedCellWidth + ClampedGap), py * (ClampedCellHeight + ClampedGap));
        }
    }

    private float ClampedCellWidth => float.IsFinite(CellWidth) ? Math.Clamp(CellWidth, 48f, 800f) : 200f;
    private float ClampedCellHeight => float.IsFinite(CellHeight) ? Math.Clamp(CellHeight, 48f, 800f) : 220f;
    private float ClampedGap => float.IsFinite(Gap) ? Math.Clamp(Gap, 0f, 160f) : 18f;
    private float ClampedHeight => float.IsFinite(Height) ? Math.Max(240f, Height) : 420f;
    private double ClampedFriction => double.IsFinite(Friction) ? Math.Clamp(Friction, 0.5, 0.995) : 0.94;
    private ArcMotionLevel EffectiveMotion => ArcThemeManager.Peek().MotionLevel;
    private bool IsFullMotion => EffectiveMotion == ArcMotionLevel.Full;

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    // Public imperative API matching TKCode.Arc.InfiniteMoodboard ----------------------------------------------------------

    /// <summary>Expands <paramref name="item"/> to fill the frame when <see cref="IsZoomEnabled"/> is true.</summary>
    public void Open(MoodboardItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        SyncVisibleItems();
        if (!IsZoomEnabled || !CanSelect(item) || ReferenceEquals(_selectedItem, item))
        {
            return;
        }
        SetSelectedItemCore(item, cellOverride: null);
    }

    /// <summary>Closes the expanded photo and smoothly returns it to its live tile slot on the board.</summary>
    public void Close()
    {
        if (_selectedItem is null)
        {
            return;
        }
        SetSelectedItemCore(null, cellOverride: null);
    }

    /// <summary>Returns the board camera to origin <c>(0, 0)</c> and resets zoom to 100%.</summary>
    public void ResetView()
    {
        StopMomentum();
        if (Math.Abs(_canvasZoom - 1.0) > 0.001)
        {
            _canvasZoom = 1.0;
            SyncZoomPercentState();
        }
        if (IsFullMotion && Root?.Clock is not null)
        {
            _glideTarget = Point.Zero;
            EnsureAnimationLoop();
        }
        else
        {
            _glideTarget = null;
            _panOffset = Point.Zero;
            _trailOffset = Point.Zero;
            _trailTarget = Point.Zero;
            _tiltRadians = 0.0;
            InvalidateBoard();
        }
    }

    /// <summary>Pans the infinite board by <paramref name="dx"/>, <paramref name="dy"/> screen pixels immediately.</summary>
    public void PanBy(float dx, float dy)
    {
        if (!float.IsFinite(dx) || !float.IsFinite(dy) || (dx == 0f && dy == 0f))
        {
            return;
        }
        _glideTarget = null;
        _panOffset = new Point(_panOffset.X + dx, _panOffset.Y + dy);
        InvalidateBoard();
    }

    /// <summary>Sets canvas zoom clamped to 50%–200%, keeping <paramref name="viewportPivot"/> locked in world coordinates.</summary>
    public void SetZoom(double nextZoom, Point? viewportPivot = null)
    {
        if (!IsZoomEnabled || !double.IsFinite(nextZoom))
        {
            return;
        }
        double clamped = Math.Clamp(nextZoom, MinZoom, MaxZoom);
        if (Math.Abs(clamped - _canvasZoom) < 0.0005)
        {
            return;
        }

        Point pivot = viewportPivot ?? new Point(_viewportSize.Width * 0.5f, _viewportSize.Height * 0.5f);
        double worldX = (pivot.X - _panOffset.X) / _canvasZoom;
        double worldY = (pivot.Y - _panOffset.Y) / _canvasZoom;
        _canvasZoom = clamped;
        _panOffset = new Point(
            (float)(pivot.X - worldX * _canvasZoom),
            (float)(pivot.Y - worldY * _canvasZoom));
        _glideTarget = null;
        SyncZoomPercentState();
        InvalidateBoard();
    }

    // Component render tree (zero per-frame DOM rebuilds) -----------------------------------------------------------------

    protected override Node Build()
    {
        OnReady?.Invoke(this);
        _ = _chromeVersion.Value;
        int zoomPct = _zoomPercent.Value;

        SyncVisibleItems();
        SyncControlledSelectedItem();
        if (!IsZoomEnabled && _selectedItem is not null)
        {
            _selectedItem = null;
            _shownExpandedItem = null;
            _expansionValue = 0.0;
            _expansionTarget = 0.0;
            _isExpansionAnimating = false;
        }

        float viewH = ClampedHeight;
        string viewportSizeStyle = Width is { } w && float.IsFinite(w) && w > 0f
            ? FormattableString.Invariant($"width: {w:0.##}px; height: {viewH:0.##}px;")
            : FormattableString.Invariant($"height: {viewH:0.##}px; min-height: 240px;");

        var surface = new DrawingSurface(PaintBoardSurface)
        {
            Key = "surface",
            Ref = _boardRef,
            Measure = MeasureSurface,
            OnContentBoxChanged = HandleContentBoxChanged,
            Class = "block h-full w-full",
        };

        var overlayChildren = new NodeList(3);
        overlayChildren.Add(surface);

        // 1. Top-right floating zoom/reset HUD pill (fades out cleanly while expanded)
        bool isOpen = _selectedItem is not null;
        double clampedP = Math.Clamp(_expansionValue, 0.0, 1.0);
        float hudOpacity = ShowZoomControls ? (float)Math.Clamp(1.0 - clampedP * 2.2, 0.0, 1.0) : 0f;

        var hudChildren = new NodeList(5);
        if (IsZoomEnabled)
        {
            hudChildren.Add(BuildHudButton("arc-infinite-moodboard-zoom-out", ArcIcons.ZoomOut, "Zoom out", () => SetZoom(_canvasZoom - 0.15)));
            hudChildren.Add(new UIText(FormattableString.Invariant($"{zoomPct}%"))
            {
                Class = "min-w-[36px] text-center text-[11px] font-medium tabular-nums text-foreground px-0.5 select-none",
            });
            hudChildren.Add(BuildHudButton("arc-infinite-moodboard-zoom-in", ArcIcons.ZoomIn, "Zoom in", () => SetZoom(_canvasZoom + 0.15)));
            hudChildren.Add(new Div { Class = "mx-0.5 h-3.5 w-[1px] bg-border-subtle" });
        }
        hudChildren.Add(BuildHudButton("arc-infinite-moodboard-reset", ArcIcons.RotateCcw, "Reset view", ResetView));

        var hud = new Div
        {
            Key = "hud",
            Ref = _hudRef,
            Class = "absolute top-3 right-3 z-20 flex items-center gap-0.5 rounded-full border border-border bg-surface-raised/90 px-1.5 py-1 shadow-resting",
            Style = FormattableString.Invariant($"opacity: {hudOpacity:0.###}; pointer-events: {(ShowZoomControls && !isOpen ? "auto" : "none")};"),
            Children = hudChildren,
        };
        hud.Attributes["data-slot"] = "arc-infinite-moodboard-controls";
        overlayChildren.Add(hud);

        // 2. Expanded lightbox floating chrome (Close, Prev, Next, Caption Pill) — driven imperatively during morph
        var shownItem = _shownExpandedItem;
        (int enabledCount, bool hasPrev, bool hasNext) = ComputeNavigationAvailability(shownItem);
        double pullProgress = Math.Clamp(Math.Max(0.0, GetActivePullOffsetY()) / 180.0, 0.0, 1.0);
        double chromeFade = _fliesOnExpansion ? Math.Clamp((clampedP - 0.35) / 0.65, 0.0, 1.0) : clampedP;
        float chromeOpacity = shownItem is not null ? (float)(chromeFade * (1.0 - pullProgress)) : 0f;
        bool chromeInteractive = isOpen && clampedP > 0.5;
        string btnPtr = chromeInteractive ? "auto" : "none";

        var closeBtn = BuildChromeDiscButton(
            _closeBtnRef,
            "arc-infinite-moodboard-close",
            ArcIcons.X,
            "Close",
            enabled: true,
            visible: true,
            styleExtra: FormattableString.Invariant($"top: 14px; right: 14px; pointer-events: {btnPtr};"),
            onClick: Close);

        var prevBtn = BuildChromeDiscButton(
            _prevBtnRef,
            "arc-infinite-moodboard-prev",
            ArcIcons.ChevronLeft,
            "Previous photo",
            enabled: hasPrev,
            visible: enabledCount > 1,
            styleExtra: FormattableString.Invariant($"left: 14px; top: 50%; transform: translateY(-50%); pointer-events: {(chromeInteractive && hasPrev ? "auto" : "none")};"),
            onClick: () => NavigateExpanded(-1));

        var nextBtn = BuildChromeDiscButton(
            _nextBtnRef,
            "arc-infinite-moodboard-next",
            ArcIcons.ChevronRight,
            "Next photo",
            enabled: hasNext,
            visible: enabledCount > 1,
            styleExtra: FormattableString.Invariant($"right: 14px; top: 50%; transform: translateY(-50%); pointer-events: {(chromeInteractive && hasNext ? "auto" : "none")};"),
            onClick: () => NavigateExpanded(1));

        var chromeChildren = new NodeList(4);
        chromeChildren.Add(closeBtn);
        chromeChildren.Add(prevBtn);
        chromeChildren.Add(nextBtn);

        bool hasTitle = !string.IsNullOrWhiteSpace(shownItem?.Title);
        bool hasCaption = !string.IsNullOrWhiteSpace(shownItem?.Caption);
        bool showCaptionPill = ShowCaptions && shownItem is not null && (hasTitle || hasCaption);
        if (showCaptionPill)
        {
            var captionLines = new NodeList(2);
            if (hasTitle)
            {
                captionLines.Add(new UIText(shownItem!.Title)
                {
                    Class = "text-center text-[13px] font-medium leading-snug truncate",
                    Style = "color: rgba(255, 255, 255, 0.96);",
                });
            }
            if (hasCaption)
            {
                captionLines.Add(new UIText(shownItem!.Caption!)
                {
                    Class = "text-center text-[11.5px] leading-snug",
                    Style = "color: rgba(255, 255, 255, 0.72);",
                });
            }

            var captionPill = new Div
            {
                Class = "flex flex-col items-center gap-0.5 rounded-[14px] px-4 py-2.5",
                Style = "max-width: 520px; background: rgba(18, 18, 22, 0.83); border: 1px solid rgba(255, 255, 255, 0.18);",
                Children = captionLines,
            };
            captionPill.Attributes["data-slot"] = "arc-infinite-moodboard-detail";

            var captionHost = new Div
            {
                Class = "pointer-events-none absolute inset-x-5 bottom-[14px] flex justify-center",
                Children = [captionPill],
            };
            chromeChildren.Add(captionHost);
        }

        var chrome = new Div
        {
            Key = "chrome",
            Ref = _chromeRef,
            Class = "pointer-events-none absolute inset-0 z-30",
            Style = FormattableString.Invariant($"opacity: {chromeOpacity:0.###};"),
            Children = chromeChildren,
        };
        chrome.Attributes["data-slot"] = "arc-infinite-moodboard-chrome";
        overlayChildren.Add(chrome);

        var viewport = new Div
        {
            Ref = _viewportRef,
            TabIndex = 0,
            Style = viewportSizeStyle,
            Class = "relative w-full overflow-hidden rounded-[16px] border border-border bg-surface-muted select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnPointerLeave = HandlePointerLeave,
            OnWheel = HandleWheel,
            OnKeyDown = HandleKeyDown,
            OnBlur = HandleBlur,
            Children = overlayChildren,
        };
        viewport.Attributes["aria-label"] = Label;
        viewport.Attributes["role"] = "region";
        viewport.Attributes["data-open"] = isOpen ? "true" : "false";
        viewport.Attributes["data-dragging"] = _isDraggingBoard ? "true" : "false";
        viewport.Attributes["data-slot"] = "arc-infinite-moodboard-viewport";

        return ArcSpecialParts.Style(
            viewport,
            "arc-infinite-moodboard",
            "relative block shadow-resting",
            Class,
            Rest);
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
            ? ctx.AvailableWidth
            : (Width is { } explicitW && explicitW > 0f ? explicitW : 640f);
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight > 0f
            ? ctx.AvailableHeight
            : ClampedHeight;
        return new Size(w, h);
    }

    private void HandleContentBoxChanged(Rect box, float _)
    {
        if (box.Width > 0f && box.Height > 0f)
        {
            _viewportSize = box.Size;
            if (_shownExpandedItem is not null)
            {
                _expandedTargetRect = ComputeExpandedTargetRect(_viewportSize);
            }
            InvalidateBoard();
        }
    }

    private static UIButton BuildHudButton(string slot, AwAUI.Svg.SvgDocument glyph, string ariaLabel, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "flex size-6 items-center justify-center rounded-full text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnPointerDown = e => e.StopPropagation(),
            OnClick = e =>
            {
                e.StopPropagation();
                onClick();
            },
            Children = [ArcSpecialParts.Glyph(glyph, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static UIButton BuildChromeDiscButton(
        Ref<Element> buttonRef,
        string slot,
        AwAUI.Svg.SvgDocument glyph,
        string ariaLabel,
        bool enabled,
        bool visible,
        string styleExtra,
        Action onClick)
    {
        var btn = new UIButton
        {
            Ref = buttonRef,
            Disabled = !enabled,
            Class = enabled
                ? "absolute flex size-7 items-center justify-center rounded-full border border-border-subtle/70 bg-surface-raised text-secondary hover:text-foreground shadow-resting transition-transform active:scale-95 cursor-pointer outline-none"
                : "absolute flex size-7 items-center justify-center rounded-full border border-border-subtle/70 bg-surface-raised text-secondary opacity-40 shadow-resting cursor-default outline-none",
            Style = visible ? styleExtra : "display: none; " + styleExtra,
            OnPointerDown = e => e.StopPropagation(),
            OnClick = e =>
            {
                e.StopPropagation();
                if (enabled)
                {
                    onClick();
                }
            },
            Children = [ArcSpecialParts.Glyph(glyph, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    // Visible items & selection management --------------------------------------------------------------------------------

    private IReadOnlyList<MoodboardItem> ActiveSourceItems
        => Items is { Count: > 0 } custom ? custom : s_defaultItems;

    private void SyncVisibleItems()
    {
        _visibleItems.Clear();
        var src = ActiveSourceItems;
        for (int i = 0; i < src.Count; i++)
        {
            var item = src[i];
            if (item is not null && item.IsVisible)
            {
                _visibleItems.Add(item);
            }
        }
        _rowStride = InfiniteMoodboardTiling.ChooseRowStride(_visibleItems.Count);
    }

    private void SyncControlledSelectedItem()
    {
        if (ReferenceEquals(SelectedItem, _lastControlledSelected))
        {
            return;
        }
        _lastControlledSelected = SelectedItem;
        if (SelectedItem is { } next && IsZoomEnabled && CanSelect(next))
        {
            _selectedItem = next;
            _shownExpandedItem = next;
            _expandedCell = FindBestCellForItem(next);
            _expandedTargetRect = ComputeExpandedTargetRect(_viewportSize);
            _expansionValue = 1.0;
            _expansionTarget = 1.0;
            _expansionVelocity = 0.0;
            _isExpansionAnimating = false;
            _fliesOnExpansion = IsFullMotion;
        }
        else if (SelectedItem is null && _selectedItem is not null)
        {
            _selectedItem = null;
            _shownExpandedItem = null;
            _expandedCell = null;
            _expansionValue = 0.0;
            _expansionTarget = 0.0;
            _isExpansionAnimating = false;
        }
    }

    private bool CanSelect(MoodboardItem? item)
        => item is not null && item.IsEnabled && item.IsVisible && _visibleItems.IndexOf(item) >= 0;

    private int IndexInSourceItems(MoodboardItem item)
    {
        var src = ActiveSourceItems;
        for (int i = 0; i < src.Count; i++)
        {
            if (ReferenceEquals(src[i], item))
            {
                return i;
            }
        }
        return -1;
    }

    private double ResolveItemAspectRatio(MoodboardItem item, int visibleIndex)
    {
        if (item.AspectRatio > 0.0 && double.IsFinite(item.AspectRatio))
        {
            return Math.Clamp(item.AspectRatio, 0.45, 2.25);
        }
        if (item.Image is { Width: > 0, Height: > 0 } bmp)
        {
            return Math.Clamp(bmp.Width / (double)bmp.Height, 0.45, 2.25);
        }
        return InfiniteMoodboardTiling.DefaultAspectRatio(item.StableSeed(visibleIndex));
    }

    private (int EnabledCount, bool HasPrev, bool HasNext) ComputeNavigationAvailability(MoodboardItem? current)
    {
        int currentIdx = current is null ? -1 : _visibleItems.IndexOf(current);
        int enabledCount = 0;
        bool hasPrev = false;
        bool hasNext = false;
        for (int i = 0; i < _visibleItems.Count; i++)
        {
            if (!_visibleItems[i].IsEnabled)
            {
                continue;
            }
            enabledCount++;
            if (currentIdx >= 0)
            {
                if (i < currentIdx) hasPrev = true;
                else if (i > currentIdx) hasNext = true;
            }
        }
        return (enabledCount, hasPrev, hasNext);
    }

    private void SetSelectedItemCore(MoodboardItem? newItem, MoodboardCellKey? cellOverride)
    {
        var oldItem = _selectedItem;
        if (ReferenceEquals(oldItem, newItem))
        {
            return;
        }
        if (newItem is not null && (!IsZoomEnabled || !CanSelect(newItem)))
        {
            return;
        }

        _selectedItem = newItem;

        if (newItem is null)
        {
            BeginExpansionClose();
        }
        else if (oldItem is null || _shownExpandedItem is null)
        {
            var cell = cellOverride ?? FindBestCellForItem(newItem);
            BeginExpansionOpen(newItem, cell);
        }
        else
        {
            SwitchExpandedItem(newItem);
        }

        UpdateImperativeViewportAttributes();
        OnSelectionChanged?.Invoke(oldItem, newItem);
    }

    private void BeginExpansionOpen(MoodboardItem item, MoodboardCellKey cell)
    {
        StopMomentum();
        _isPullReturning = false;
        _pullOffsetY = 0.0;
        _pullVelocityY = 0.0;
        _closingPullStart = 0.0;

        _shownExpandedItem = item;
        _expandedCell = cell;
        _fliesOnExpansion = IsFullMotion;
        _expandedTargetRect = ComputeExpandedTargetRect(_viewportSize);

        var level = EffectiveMotion;
        if (level == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _expansionValue = 1.0;
            _expansionTarget = 1.0;
            _expansionVelocity = 0.0;
            _isExpansionAnimating = false;
        }
        else
        {
            _expansionTarget = 1.0;
            _reducedFadeElapsed = 0.0;
            _reducedFadeStart = _expansionValue;
            _isExpansionAnimating = true;
            EnsureAnimationLoop();
        }

        _chromeVersion.Value = _chromeVersion.Peek() + 1;
        SyncChromeImperative();
        InvalidateBoard();
    }

    private void SwitchExpandedItem(MoodboardItem item)
    {
        _isPullReturning = false;
        _pullOffsetY = 0.0;
        _pullVelocityY = 0.0;
        _closingPullStart = 0.0;

        _shownExpandedItem = item;
        _expandedCell = FindBestCellForItem(item);
        _expandedTargetRect = ComputeExpandedTargetRect(_viewportSize);

        _chromeVersion.Value = _chromeVersion.Peek() + 1;
        SyncChromeImperative();
        InvalidateBoard();
    }

    private void BeginExpansionClose()
    {
        _isPullReturning = false;
        _closingPullStart = _pullOffsetY;
        _pullOffsetY = 0.0;
        _pullVelocityY = 0.0;

        var level = EffectiveMotion;
        if (level == ArcMotionLevel.Off || Root?.Clock is null)
        {
            FinishExpansionClose();
            return;
        }

        _expansionTarget = 0.0;
        _reducedFadeElapsed = 0.0;
        _reducedFadeStart = _expansionValue;
        _isExpansionAnimating = true;
        SyncChromeImperative();
        EnsureAnimationLoop();
        InvalidateBoard();
    }

    private void FinishExpansionClose()
    {
        _shownExpandedItem = null;
        _expandedCell = null;
        _closingPullStart = 0.0;
        _pullOffsetY = 0.0;
        _pullVelocityY = 0.0;
        _isPullReturning = false;
        _expansionValue = 0.0;
        _expansionVelocity = 0.0;
        _expansionTarget = 0.0;
        _isExpansionAnimating = false;
        _currentExpandedRect = default;

        SyncChromeImperative();
        InvalidateBoard();
    }

    private bool NavigateExpanded(int direction)
    {
        SyncVisibleItems();
        if (_selectedItem is not { } current || _visibleItems.Count == 0)
        {
            return false;
        }
        int currentIdx = _visibleItems.IndexOf(current);
        if (currentIdx < 0)
        {
            return false;
        }
        for (int i = currentIdx + direction; i >= 0 && i < _visibleItems.Count; i += direction)
        {
            if (_visibleItems[i].IsEnabled)
            {
                SetSelectedItemCore(_visibleItems[i], cellOverride: null);
                return true;
            }
        }
        return false;
    }

    private bool NavigateExpandedEdge(bool toFirst)
    {
        SyncVisibleItems();
        if (_selectedItem is null || _visibleItems.Count == 0)
        {
            return false;
        }
        if (toFirst)
        {
            for (int i = 0; i < _visibleItems.Count; i++)
            {
                if (_visibleItems[i].IsEnabled)
                {
                    if (!ReferenceEquals(_selectedItem, _visibleItems[i]))
                    {
                        SetSelectedItemCore(_visibleItems[i], cellOverride: null);
                        return true;
                    }
                    return false;
                }
            }
        }
        else
        {
            for (int i = _visibleItems.Count - 1; i >= 0; i--)
            {
                if (_visibleItems[i].IsEnabled)
                {
                    if (!ReferenceEquals(_selectedItem, _visibleItems[i]))
                    {
                        SetSelectedItemCore(_visibleItems[i], cellOverride: null);
                        return true;
                    }
                    return false;
                }
            }
        }
        return false;
    }

    // Geometry queries ----------------------------------------------------------------------------------------------------

    private MoodboardCellKey FindBestCellForItem(MoodboardItem item)
    {
        int visibleIndex = _visibleItems.IndexOf(item);
        if (visibleIndex < 0)
        {
            return new MoodboardCellKey(0, 0);
        }

        Point center = new(_viewportSize.Width * 0.5f, _viewportSize.Height * 0.5f);
        MoodboardCellKey? bestPainted = null;
        double bestDistSq = double.PositiveInfinity;
        for (int i = 0; i < _paintedTiles.Count; i++)
        {
            var pt = _paintedTiles[i];
            if (!ReferenceEquals(pt.Item, item))
            {
                continue;
            }
            float dx = (pt.ScreenRect.X + pt.ScreenRect.Width * 0.5f) - center.X;
            float dy = (pt.ScreenRect.Y + pt.ScreenRect.Height * 0.5f) - center.Y;
            double d2 = dx * dx + dy * dy;
            if (d2 < bestDistSq)
            {
                bestDistSq = d2;
                bestPainted = pt.Geometry.Cell;
            }
        }
        if (bestPainted.HasValue)
        {
            return bestPainted.Value;
        }

        return InfiniteMoodboardTiling.FindNearestCell(
            visibleIndex,
            _visibleItems.Count,
            _rowStride,
            _panOffset,
            _canvasZoom,
            _viewportSize,
            ClampedCellWidth,
            ClampedCellHeight,
            ClampedGap);
    }

    private Rect GetLiveHomeRect()
    {
        if (_shownExpandedItem is null || _visibleItems.Count == 0)
        {
            return new Rect(_viewportSize.Width * 0.5f, _viewportSize.Height * 0.5f, 1f, 1f);
        }

        var cell = _expandedCell ?? FindBestCellForItem(_shownExpandedItem);
        int visibleIndex = Math.Max(0, _visibleItems.IndexOf(_shownExpandedItem));
        double ratio = ResolveItemAspectRatio(_shownExpandedItem, visibleIndex);
        var geom = InfiniteMoodboardTiling.ComputeCell(
            cell.X,
            cell.Y,
            _visibleItems.Count,
            _rowStride,
            ClampedCellWidth,
            ClampedCellHeight,
            ClampedGap,
            ratio);

        double zoom = _canvasZoom;
        return new Rect(
            (float)(geom.WorldRect.X * zoom + _panOffset.X),
            (float)(geom.WorldRect.Y * zoom + _panOffset.Y),
            (float)(geom.WorldRect.Width * zoom),
            (float)(geom.WorldRect.Height * zoom));
    }

    private Rect ComputeExpandedTargetRect(Size frameSize)
    {
        if (frameSize.Width <= 0f || frameSize.Height <= 0f)
        {
            return default;
        }
        bool compact = frameSize.Width < 520f;
        float left = compact ? 16f : 56f;
        float top = compact ? 44f : 40f;
        float right = compact ? 16f : 56f;
        float bottom = compact ? 78f : 84f;

        bool hasCaption = ShowCaptions
                          && _shownExpandedItem is not null
                          && (!string.IsNullOrWhiteSpace(_shownExpandedItem.Title) || !string.IsNullOrWhiteSpace(_shownExpandedItem.Caption));
        float effectiveBottom = hasCaption ? bottom : MathF.Min(top, bottom);

        var available = new Rect(
            left,
            top,
            MathF.Max(32f, frameSize.Width - left - right),
            MathF.Max(32f, frameSize.Height - top - effectiveBottom));

        double ratio = 1.0;
        if (_shownExpandedItem is { } item)
        {
            int idx = Math.Max(0, _visibleItems.IndexOf(item));
            ratio = ResolveItemAspectRatio(item, idx);
        }
        return InfiniteMoodboardTiling.FitInside(available, ratio);
    }

    private MoodboardPaintedTile? HitTestPaintedTile(Point localPt)
    {
        SyncVisibleItems();
        int count = _visibleItems.Count;
        if (count == 0)
        {
            return null;
        }

        double zoom = Math.Clamp(_canvasZoom, 0.4, 2.5);
        double cellW = ClampedCellWidth;
        double cellH = ClampedCellHeight;
        double gap = ClampedGap;
        double pitchX = cellW + gap;
        double pitchY = cellH + gap;

        double overscanX = pitchX * 1.1;
        double overscanY = pitchY * 1.35;
        double worldMinX = (-_panOffset.X) / zoom - overscanX;
        double worldMaxX = (_viewportSize.Width - _panOffset.X) / zoom + overscanX;
        double worldMinY = (-_panOffset.Y) / zoom - overscanY;
        double worldMaxY = (_viewportSize.Height - _panOffset.Y) / zoom + overscanY;

        int minCx = (int)Math.Floor(worldMinX / pitchX);
        int maxCx = (int)Math.Ceiling(worldMaxX / pitchX);
        int minCy = (int)Math.Floor(worldMinY / pitchY);
        int maxCy = (int)Math.Ceiling(worldMaxY / pitchY);

        Point trail = IsFullMotion ? _trailOffset : Point.Zero;
        MoodboardPaintedTile? hit = null;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                int visibleIndex = InfiniteMoodboardTiling.ItemIndexForCell(cx, cy, count, _rowStride);
                var item = _visibleItems[visibleIndex];
                double ratio = ResolveItemAspectRatio(item, visibleIndex);
                var geom = InfiniteMoodboardTiling.ComputeCell(cx, cy, count, _rowStride, cellW, cellH, gap, ratio);

                double parallaxX = (geom.Depth - 1.0) * trail.X;
                double parallaxY = (geom.Depth - 1.0) * trail.Y;
                var screenRect = new Rect(
                    (float)(geom.WorldRect.X * zoom + _panOffset.X + parallaxX),
                    (float)(geom.WorldRect.Y * zoom + _panOffset.Y + parallaxY),
                    (float)(geom.WorldRect.Width * zoom),
                    (float)(geom.WorldRect.Height * zoom));

                if (screenRect.Contains(localPt))
                {
                    hit = new MoodboardPaintedTile(geom, item, screenRect);
                }
            }
        }
        return hit;
    }

    private MoodboardPaintedTile? FindNearestCenterTile()
    {
        SyncVisibleItems();
        int count = _visibleItems.Count;
        if (count == 0)
        {
            return null;
        }

        double zoom = Math.Clamp(_canvasZoom, 0.4, 2.5);
        double cellW = ClampedCellWidth;
        double cellH = ClampedCellHeight;
        double gap = ClampedGap;
        double pitchX = cellW + gap;
        double pitchY = cellH + gap;

        double worldMinX = (-_panOffset.X) / zoom - pitchX;
        double worldMaxX = (_viewportSize.Width - _panOffset.X) / zoom + pitchX;
        double worldMinY = (-_panOffset.Y) / zoom - pitchY;
        double worldMaxY = (_viewportSize.Height - _panOffset.Y) / zoom + pitchY;

        int minCx = (int)Math.Floor(worldMinX / pitchX);
        int maxCx = (int)Math.Ceiling(worldMaxX / pitchX);
        int minCy = (int)Math.Floor(worldMinY / pitchY);
        int maxCy = (int)Math.Ceiling(worldMaxY / pitchY);

        Point center = new(_viewportSize.Width * 0.5f, _viewportSize.Height * 0.5f);
        Point trail = IsFullMotion ? _trailOffset : Point.Zero;
        MoodboardPaintedTile? best = null;
        double bestDistSq = double.PositiveInfinity;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                int visibleIndex = InfiniteMoodboardTiling.ItemIndexForCell(cx, cy, count, _rowStride);
                var item = _visibleItems[visibleIndex];
                if (!item.IsEnabled)
                {
                    continue;
                }
                double ratio = ResolveItemAspectRatio(item, visibleIndex);
                var geom = InfiniteMoodboardTiling.ComputeCell(cx, cy, count, _rowStride, cellW, cellH, gap, ratio);
                double parallaxX = (geom.Depth - 1.0) * trail.X;
                double parallaxY = (geom.Depth - 1.0) * trail.Y;
                var screenRect = new Rect(
                    (float)(geom.WorldRect.X * zoom + _panOffset.X + parallaxX),
                    (float)(geom.WorldRect.Y * zoom + _panOffset.Y + parallaxY),
                    (float)(geom.WorldRect.Width * zoom),
                    (float)(geom.WorldRect.Height * zoom));

                float dx = (screenRect.X + screenRect.Width * 0.5f) - center.X;
                float dy = (screenRect.Y + screenRect.Height * 0.5f) - center.Y;
                double d2 = dx * dx + dy * dy;
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = new MoodboardPaintedTile(geom, item, screenRect);
                }
            }
        }
        return best;
    }

    private Point ToViewportLocal(Point clientPos)
    {
        if (_viewportRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f)
            {
                rect = el.GetBoundingClientRect();
            }
            if (rect.IsFinite && rect.Width > 0f && rect.Height > 0f)
            {
                _viewportSize = rect.Size;
                return new Point(clientPos.X - rect.Left, clientPos.Y - rect.Top);
            }
        }
        return clientPos;
    }

    // Pointer, wheel & keyboard interaction -------------------------------------------------------------------------------

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }

        Point localPt = ToViewportLocal(e.Position);
        _dragPointerId = e.PointerId;
        _dragStartLocal = localPt;
        _dragMoved = false;
        _keyboardFocusVisible = false;

        _dragClockMs = CurrentClockMs();
        _velocityWindow.Reset();
        _velocityWindow.AddSample(localPt, _dragClockMs);

        if (_selectedItem is not null)
        {
            Rect cardRect = _currentExpandedRect.Width > 1f ? _currentExpandedRect : _expandedTargetRect;
            if (cardRect.Contains(localPt))
            {
                _isPullReturning = false;
                _dragMode = ActiveDragMode.Dismiss;
                _viewportRef.Current?.SetPointerCapture(e.PointerId);
            }
            else
            {
                _dragMode = ActiveDragMode.None;
                _dragPointerId = -1;
                Close();
            }
            return;
        }

        StopMomentum();
        _dragStartPan = _panOffset;
        _dragMode = ActiveDragMode.Board;
        _viewportRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void HandlePointerMove(PointerEvent e)
    {
        Point localPt = ToViewportLocal(e.Position);

        if (_dragMode == ActiveDragMode.None)
        {
            if (_selectedItem is null)
            {
                var hit = HitTestPaintedTile(localPt);
                MoodboardCellKey? nextHover = hit is { Item.IsEnabled: true } t ? t.Geometry.Cell : null;
                if (nextHover != _hoveredCell)
                {
                    _hoveredCell = nextHover;
                    UpdateViewportCursor();
                    InvalidateBoard();
                }
            }
            return;
        }

        if (e.PointerId != _dragPointerId)
        {
            return;
        }

        double nowMs = CurrentClockMs();
        if (nowMs <= _dragClockMs)
        {
            nowMs = _dragClockMs + 16.0;
        }
        _dragClockMs = nowMs;

        if (_dragMode == ActiveDragMode.Board)
        {
            float dx = localPt.X - _dragStartLocal.X;
            float dy = localPt.Y - _dragStartLocal.Y;
            if (!_dragMoved && (dx * dx + dy * dy) >= BoardDragThresholdPx * BoardDragThresholdPx)
            {
                _dragMoved = true;
                _isDraggingBoard = true;
                UpdateImperativeViewportAttributes();
            }

            if (_dragMoved)
            {
                _panOffset = new Point(_dragStartPan.X + dx, _dragStartPan.Y + dy);
                _velocityWindow.AddSample(localPt, nowMs);
                Point liveVel = _velocityWindow.GetVelocity(nowMs);
                SetDragTrailFromVelocity(liveVel);
                InvalidateBoard();
            }
        }
        else if (_dragMode == ActiveDragMode.Dismiss)
        {
            float dy = localPt.Y - _dragStartLocal.Y;
            if (!_dragMoved && MathF.Abs(dy) >= DismissDragThresholdPx)
            {
                _dragMoved = true;
                _isDraggingDismiss = true;
            }

            if (_dragMoved)
            {
                _velocityWindow.AddSample(localPt, nowMs);
                _pullOffsetY = dy >= 0f ? dy : InfiniteMoodboardPhysics.RubberBand(dy, 48.0);
                SyncChromeImperative();
                InvalidateBoard();
            }
        }
    }

    private void HandlePointerUp(PointerEvent e) => CompletePointer(e, cancelled: false);

    private void HandlePointerCancel(PointerEvent e) => CompletePointer(e, cancelled: true);

    private void CompletePointer(PointerEvent e, bool cancelled)
    {
        if (_dragMode == ActiveDragMode.None || e.PointerId != _dragPointerId)
        {
            return;
        }

        var mode = _dragMode;
        bool moved = _dragMoved;
        _dragMode = ActiveDragMode.None;
        _dragPointerId = -1;
        _dragMoved = false;
        _viewportRef.Current?.ReleasePointerCapture(e.PointerId);

        Point localPt = ToViewportLocal(e.Position);
        double nowMs = Math.Max(_dragClockMs, CurrentClockMs());

        if (mode == ActiveDragMode.Board)
        {
            _isDraggingBoard = false;
            UpdateImperativeViewportAttributes();

            if (!moved && !cancelled)
            {
                SyncVisibleItems();
                var hit = HitTestPaintedTile(localPt);
                if (hit is { Item.IsEnabled: true } tile)
                {
                    _focusedCell = tile.Geometry.Cell;
                    int srcIndex = IndexInSourceItems(tile.Item);
                    OnItemInvoked?.Invoke(tile.Item, srcIndex >= 0 ? srcIndex : tile.Geometry.VisibleIndex);
                    if (IsZoomEnabled)
                    {
                        SetSelectedItemCore(tile.Item, tile.Geometry.Cell);
                    }
                }
                return;
            }

            if (cancelled)
            {
                SettleTrailToRest();
            }
            else
            {
                Point releaseVel = _velocityWindow.GetVelocity(nowMs);
                StartMomentum(releaseVel);
            }
        }
        else if (mode == ActiveDragMode.Dismiss)
        {
            _isDraggingDismiss = false;
            if (!moved && !cancelled)
            {
                Close();
                return;
            }

            Point releaseVel = cancelled ? Point.Zero : _velocityWindow.GetVelocity(nowMs);
            ReleasePullOffset(releaseVel.Y);
        }
    }

    private void HandlePointerLeave(PointerEvent _)
    {
        if (_hoveredCell.HasValue)
        {
            _hoveredCell = null;
            UpdateViewportCursor();
            InvalidateBoard();
        }
    }

    private void HandleWheel(WheelEvent e)
    {
        e.PreventDefault();
        if (_selectedItem is not null)
        {
            return;
        }
        if (_isDraggingBoard)
        {
            return;
        }

        Point localPt = ToViewportLocal(e.Position);
        if (IsZoomEnabled && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            double factor = Math.Exp(-e.DeltaY * 0.0022);
            SetZoom(_canvasZoom * factor, localPt);
            return;
        }

        // Standard wheel/trackpad pan (DOM positive DeltaY scrolls downward -> canvas shifts upward).
        float panDx = -e.DeltaX;
        float panDy = -e.DeltaY;
        if (MathF.Abs(panDx) < 0.01f && MathF.Abs(panDy) < 0.01f)
        {
            return;
        }

        StopMomentum();
        _panOffset = new Point(_panOffset.X + panDx, _panOffset.Y + panDy);
        SetDragTrailFromVelocity(new Point(panDx * 14f, panDy * 14f));
        SettleTrailToRest();
        InvalidateBoard();
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (_selectedItem is not null)
        {
            HandleExpandedKeyDown(e);
            return;
        }

        switch (e.Key)
        {
            case "ArrowLeft":
                e.PreventDefault();
                StepBoardKey(-1, 0);
                break;
            case "ArrowRight":
                e.PreventDefault();
                StepBoardKey(1, 0);
                break;
            case "ArrowUp":
                e.PreventDefault();
                StepBoardKey(0, -1);
                break;
            case "ArrowDown":
                e.PreventDefault();
                StepBoardKey(0, 1);
                break;
            case "Home":
                e.PreventDefault();
                ResetView();
                break;
            case "End":
                e.PreventDefault();
                GlideToLastEnabledItem();
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                InvokeFocusedOrCenterTile();
                break;
            case "+":
            case "=":
                if (IsZoomEnabled)
                {
                    e.PreventDefault();
                    SetZoom(_canvasZoom + 0.15);
                }
                break;
            case "-":
                if (IsZoomEnabled)
                {
                    e.PreventDefault();
                    SetZoom(_canvasZoom - 0.15);
                }
                break;
            case "0":
                e.PreventDefault();
                ResetView();
                break;
        }
    }

    private void HandleExpandedKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case "Escape":
            case "Enter":
            case " ":
                e.PreventDefault();
                Close();
                break;
            case "ArrowLeft":
                e.PreventDefault();
                NavigateExpanded(-1);
                break;
            case "ArrowRight":
                e.PreventDefault();
                NavigateExpanded(1);
                break;
            case "Home":
                e.PreventDefault();
                NavigateExpandedEdge(toFirst: true);
                break;
            case "End":
                e.PreventDefault();
                NavigateExpandedEdge(toFirst: false);
                break;
        }
    }

    private void HandleBlur(FocusEvent _)
    {
        if (_keyboardFocusVisible)
        {
            _keyboardFocusVisible = false;
            InvalidateBoard();
        }
    }

    private void StepBoardKey(int dxCells, int dyCells)
    {
        SyncVisibleItems();
        if (_visibleItems.Count == 0)
        {
            return;
        }
        _keyboardFocusVisible = true;
        double pitchX = (ClampedCellWidth + ClampedGap) * _canvasZoom;
        double pitchY = (ClampedCellHeight + ClampedGap) * _canvasZoom;
        Point origin = _glideTarget ?? _panOffset;
        Point target = new((float)(origin.X - dxCells * pitchX), (float)(origin.Y - dyCells * pitchY));

        if (_focusedCell is { } current)
        {
            _focusedCell = new MoodboardCellKey(current.X + dxCells, current.Y + dyCells);
        }
        else if (FindNearestCenterTile() is { } centerTile)
        {
            _focusedCell = new MoodboardCellKey(centerTile.Geometry.Cell.X + dxCells, centerTile.Geometry.Cell.Y + dyCells);
        }

        StartGlideTo(target);
    }

    private void GlideToLastEnabledItem()
    {
        SyncVisibleItems();
        int lastIdx = -1;
        for (int i = _visibleItems.Count - 1; i >= 0; i--)
        {
            if (_visibleItems[i].IsEnabled)
            {
                lastIdx = i;
                break;
            }
        }
        if (lastIdx < 0)
        {
            return;
        }
        var item = _visibleItems[lastIdx];
        var cell = FindBestCellForItem(item);
        double ratio = ResolveItemAspectRatio(item, lastIdx);
        var geom = InfiniteMoodboardTiling.ComputeCell(
            cell.X, cell.Y, _visibleItems.Count, _rowStride, ClampedCellWidth, ClampedCellHeight, ClampedGap, ratio);
        float targetX = _viewportSize.Width * 0.5f - (float)((geom.WorldRect.X + geom.WorldRect.Width * 0.5f) * _canvasZoom);
        float targetY = _viewportSize.Height * 0.5f - (float)((geom.WorldRect.Y + geom.WorldRect.Height * 0.5f) * _canvasZoom);
        _focusedCell = cell;
        _keyboardFocusVisible = true;
        StartGlideTo(new Point(targetX, targetY));
    }

    private void InvokeFocusedOrCenterTile()
    {
        SyncVisibleItems();
        if (_visibleItems.Count == 0)
        {
            return;
        }
        MoodboardPaintedTile? target = null;
        if (_focusedCell is { } fc)
        {
            for (int i = 0; i < _paintedTiles.Count; i++)
            {
                if (_paintedTiles[i].Geometry.Cell == fc && _paintedTiles[i].Item.IsEnabled)
                {
                    target = _paintedTiles[i];
                    break;
                }
            }
        }
        target ??= FindNearestCenterTile();
        if (target is { } tile)
        {
            int srcIndex = IndexInSourceItems(tile.Item);
            OnItemInvoked?.Invoke(tile.Item, srcIndex >= 0 ? srcIndex : tile.Geometry.VisibleIndex);
            if (IsZoomEnabled)
            {
                SetSelectedItemCore(tile.Item, tile.Geometry.Cell);
            }
        }
    }

    // Momentum, glide, depth-trail & spring animation loop (ZERO DOM rebuilds!) -------------------------------------------

    private void StopMomentum()
    {
        _velocity = Point.Zero;
        _glideTarget = null;
    }

    internal void StartMomentum(Point releaseVelocity)
    {
        _glideTarget = null;
        if (!IsFullMotion || Root?.Clock is null)
        {
            _velocity = Point.Zero;
            _trailOffset = Point.Zero;
            _trailTarget = Point.Zero;
            _tiltRadians = 0.0;
            InvalidateBoard();
            return;
        }

        double speed = InfiniteMoodboardPhysics.Hypot(releaseVelocity.X, releaseVelocity.Y);
        if (speed <= InfiniteMoodboardPhysics.StopSpeedThreshold)
        {
            _velocity = Point.Zero;
            SettleTrailToRest();
            return;
        }

        if (speed > InfiniteMoodboardPhysics.MaxFlingSpeed)
        {
            double s = InfiniteMoodboardPhysics.MaxFlingSpeed / speed;
            releaseVelocity = new Point((float)(releaseVelocity.X * s), (float)(releaseVelocity.Y * s));
        }

        _velocity = releaseVelocity;
        _trailTarget = InfiniteMoodboardPhysics.ComputeTrailTarget(_velocity);
        EnsureAnimationLoop();
    }

    private void StartGlideTo(Point targetPan)
    {
        _velocity = Point.Zero;
        if (!IsFullMotion || Root?.Clock is null)
        {
            _glideTarget = null;
            _panOffset = targetPan;
            _trailOffset = Point.Zero;
            _trailTarget = Point.Zero;
            _tiltRadians = 0.0;
            InvalidateBoard();
            return;
        }
        _glideTarget = targetPan;
        EnsureAnimationLoop();
    }

    private void SetDragTrailFromVelocity(Point velocity)
    {
        if (!IsFullMotion)
        {
            _trailOffset = Point.Zero;
            _trailTarget = Point.Zero;
            _tiltRadians = 0.0;
            return;
        }
        _trailTarget = InfiniteMoodboardPhysics.ComputeTrailTarget(velocity);
        EnsureAnimationLoop();
    }

    private void SettleTrailToRest()
    {
        _trailTarget = Point.Zero;
        if (!IsFullMotion)
        {
            _trailOffset = Point.Zero;
            _tiltRadians = 0.0;
            InvalidateBoard();
            return;
        }
        if (InfiniteMoodboardPhysics.Hypot(_trailOffset.X, _trailOffset.Y) > 0.12 || Math.Abs(_tiltRadians) > 0.0004)
        {
            EnsureAnimationLoop();
        }
    }

    private void ReleasePullOffset(double velocityY)
    {
        if (_selectedItem is null)
        {
            return;
        }
        if (_pullOffsetY >= InfiniteMoodboardPhysics.DismissDragThreshold || velocityY >= InfiniteMoodboardPhysics.DismissFlickVelocity)
        {
            Close();
            return;
        }
        if (Math.Abs(_pullOffsetY) < 0.5)
        {
            _pullOffsetY = 0.0;
            _pullVelocityY = 0.0;
            _isPullReturning = false;
            SyncChromeImperative();
            InvalidateBoard();
            return;
        }
        if (IsFullMotion && Root?.Clock is not null)
        {
            _pullVelocityY = velocityY;
            _isPullReturning = true;
            EnsureAnimationLoop();
        }
        else
        {
            _pullOffsetY = 0.0;
            _pullVelocityY = 0.0;
            _isPullReturning = false;
            SyncChromeImperative();
            InvalidateBoard();
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameTimer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        ScheduleNextFrame();
    }

    private void StopAnimationLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastFrameTime = false;
    }

    private void ScheduleNextFrame()
    {
        if (Root?.Clock is not { } clock)
        {
            _frameTimer = null;
            return;
        }
        _frameTimer = clock.Schedule(TimeSpan.FromMilliseconds(16), OnAnimationTick);
    }

    private void OnAnimationTick()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        TimeSpan now = clock.Now;
        double dt = _hasLastFrameTime ? (now - _lastFrameTime).TotalSeconds : (1.0 / 60.0);
        _lastFrameTime = now;
        _hasLastFrameTime = true;
        dt = Math.Clamp(dt > 0.0 ? dt : (1.0 / 60.0), 1e-4, 0.1);

        bool stillRunning = StepFrame(dt);
        SyncChromeImperative();
        InvalidateBoard();

        if (stillRunning)
        {
            ScheduleNextFrame();
        }
    }

    /// <summary>Advances momentum, glide, depth trail, velocity tilt, pull-back spring, and expansion morph by <paramref name="dt"/> seconds.</summary>
    internal bool StepFrame(double dt)
    {
        bool active = false;

        // 1. Glide / momentum coasting / trail / velocity tilt
        if (IsFullMotion)
        {
            if (_glideTarget is { } target)
            {
                double dx = target.X - _panOffset.X;
                double dy = target.Y - _panOffset.Y;
                if (InfiniteMoodboardPhysics.Hypot(dx, dy) < 0.35)
                {
                    _panOffset = target;
                    _glideTarget = null;
                    _trailTarget = Point.Zero;
                }
                else
                {
                    double alpha = 1.0 - Math.Exp(-12.5 * dt);
                    double stepX = dx * alpha;
                    double stepY = dy * alpha;
                    _panOffset = new Point((float)(_panOffset.X + stepX), (float)(_panOffset.Y + stepY));
                    _trailTarget = InfiniteMoodboardPhysics.ComputeTrailTarget(new Point((float)(stepX / dt), (float)(stepY / dt)));
                    active = true;
                }
            }
            else if (InfiniteMoodboardPhysics.Hypot(_velocity.X, _velocity.Y) > InfiniteMoodboardPhysics.StopSpeedThreshold)
            {
                double friction = ClampedFriction;
                double lambda = -60.0 * Math.Log(friction);
                double decay = Math.Exp(-lambda * dt);
                double dispFactor = (1.0 - decay) / lambda;
                _panOffset = new Point(
                    (float)(_panOffset.X + _velocity.X * dispFactor),
                    (float)(_panOffset.Y + _velocity.Y * dispFactor));
                _velocity = new Point((float)(_velocity.X * decay), (float)(_velocity.Y * decay));
                _trailTarget = InfiniteMoodboardPhysics.ComputeTrailTarget(_velocity);

                if (InfiniteMoodboardPhysics.Hypot(_velocity.X, _velocity.Y) <= InfiniteMoodboardPhysics.StopSpeedThreshold)
                {
                    _velocity = Point.Zero;
                    _trailTarget = Point.Zero;
                }
                else
                {
                    active = true;
                }
            }
            else if (!_isDraggingBoard)
            {
                _velocity = Point.Zero;
                _trailTarget = Point.Zero;
            }

            double trailAlpha = 1.0 - Math.Exp(-14.0 * dt);
            _trailOffset = new Point(
                (float)(_trailOffset.X + (_trailTarget.X - _trailOffset.X) * trailAlpha),
                (float)(_trailOffset.Y + (_trailTarget.Y - _trailOffset.Y) * trailAlpha));
            double targetTilt = Math.Clamp(_trailTarget.X * 0.0014, -InfiniteMoodboardPhysics.MaxTiltRadians, InfiniteMoodboardPhysics.MaxTiltRadians);
            _tiltRadians += (targetTilt - _tiltRadians) * trailAlpha;

            bool boardSettled = !_isDraggingBoard
                                && !_glideTarget.HasValue
                                && _velocity == Point.Zero
                                && InfiniteMoodboardPhysics.Hypot(_trailOffset.X, _trailOffset.Y) < 0.12
                                && Math.Abs(_tiltRadians) < 0.0004;
            if (boardSettled)
            {
                _trailOffset = Point.Zero;
                _trailTarget = Point.Zero;
                _tiltRadians = 0.0;
            }
            else
            {
                active = true;
            }
        }
        else
        {
            _velocity = Point.Zero;
            _trailOffset = Point.Zero;
            _trailTarget = Point.Zero;
            _tiltRadians = 0.0;
            if (_glideTarget is { } snapTarget)
            {
                _panOffset = snapTarget;
                _glideTarget = null;
            }
        }

        // 2. Pull-down return spring
        if (_isPullReturning)
        {
            bool pullRunning = ArcSpecialParts.StepSpring(
                ref _pullOffsetY,
                ref _pullVelocityY,
                target: 0.0,
                dt,
                in InfiniteMoodboardPhysics.PullBackSpring);
            if (!pullRunning)
            {
                _pullOffsetY = 0.0;
                _pullVelocityY = 0.0;
                _isPullReturning = false;
            }
            else
            {
                active = true;
            }
        }

        // 3. Shared-element expansion open/close spring or reduced-motion crossfade
        if (_isExpansionAnimating)
        {
            if (_fliesOnExpansion)
            {
                var spec = _expansionTarget > 0.5 ? InfiniteMoodboardPhysics.OpenSpring : InfiniteMoodboardPhysics.CloseSpring;
                bool moving = ArcSpecialParts.StepSpring(ref _expansionValue, ref _expansionVelocity, _expansionTarget, dt, in spec);
                if (_selectedItem is null && _shownExpandedItem is not null && (_expansionValue <= 0.002 || !moving))
                {
                    FinishExpansionClose();
                }
                else if (!moving)
                {
                    _expansionValue = _expansionTarget;
                    _expansionVelocity = 0.0;
                    _isExpansionAnimating = false;
                }
                else
                {
                    active = true;
                }
            }
            else
            {
                _reducedFadeElapsed += dt;
                double t = Math.Clamp(_reducedFadeElapsed / InfiniteMoodboardPhysics.ReducedFadeSeconds, 0.0, 1.0);
                double eased = InfiniteMoodboardPhysics.EaseStandard(t);
                _expansionValue = _reducedFadeStart + (_expansionTarget - _reducedFadeStart) * eased;
                if (t >= 1.0)
                {
                    _expansionValue = _expansionTarget;
                    _isExpansionAnimating = false;
                    if (_selectedItem is null && _shownExpandedItem is not null)
                    {
                        FinishExpansionClose();
                    }
                }
                else
                {
                    active = true;
                }
            }
        }

        return active;
    }

    // Imperative DOM / Paint helpers (zero DOM rebuilds) ------------------------------------------------------------------

    private void InvalidateBoard() => (_boardRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private double GetActivePullOffsetY()
        => _selectedItem is not null ? _pullOffsetY : _closingPullStart * Math.Clamp(_expansionValue, 0.0, 1.0);

    private double CurrentClockMs() => Root?.Clock?.Now.TotalMilliseconds ?? 0.0;

    private void SyncZoomPercentState()
    {
        int nextPct = (int)Math.Round(_canvasZoom * 100.0);
        if (_zoomPercent.Peek() != nextPct)
        {
            _zoomPercent.Value = nextPct;
        }
    }

    private void UpdateImperativeViewportAttributes()
    {
        if (_viewportRef.Current is { } vp)
        {
            vp.SetAttributeOverride("data-open", _selectedItem is not null ? "true" : "false");
            vp.SetAttributeOverride("data-dragging", _isDraggingBoard ? "true" : "false");
        }
        UpdateViewportCursor();
    }

    private void UpdateViewportCursor()
    {
        if (_viewportRef.Current is not { } vp)
        {
            return;
        }
        string cursor = _selectedItem is not null
            ? "default"
            : _isDraggingBoard
                ? "grabbing"
                : _hoveredCell.HasValue
                    ? "pointer"
                    : "grab";
        vp.SetStyleOverride("cursor", cursor);
    }

    private void SyncChromeImperative()
    {
        double clampedP = Math.Clamp(_expansionValue, 0.0, 1.0);
        double pullProgress = Math.Clamp(Math.Max(0.0, GetActivePullOffsetY()) / 180.0, 0.0, 1.0);
        bool hasShown = _shownExpandedItem is not null;
        bool isOpen = _selectedItem is not null;

        if (_hudRef.Current is { } hudEl)
        {
            float hudOpacity = ShowZoomControls ? (float)Math.Clamp(1.0 - clampedP * 2.2, 0.0, 1.0) : 0f;
            hudEl.SetStyleOverride("opacity", FormattableString.Invariant($"{hudOpacity:0.###}"));
            hudEl.SetStyleOverride("pointer-events", ShowZoomControls && !isOpen && clampedP < 0.2 ? "auto" : "none");
        }

        if (_chromeRef.Current is { } chromeEl)
        {
            double chromeFade = _fliesOnExpansion ? Math.Clamp((clampedP - 0.35) / 0.65, 0.0, 1.0) : clampedP;
            float chromeOpacity = hasShown ? (float)(chromeFade * (1.0 - pullProgress)) : 0f;
            chromeEl.SetStyleOverride("opacity", FormattableString.Invariant($"{chromeOpacity:0.###}"));
        }

        bool interactive = isOpen && clampedP > 0.5;
        (_, bool hasPrev, bool hasNext) = ComputeNavigationAvailability(_shownExpandedItem);
        _closeBtnRef.Current?.SetStyleOverride("pointer-events", interactive ? "auto" : "none");
        _prevBtnRef.Current?.SetStyleOverride("pointer-events", interactive && hasPrev ? "auto" : "none");
        _nextBtnRef.Current?.SetStyleOverride("pointer-events", interactive && hasNext ? "auto" : "none");
    }

    private void PaintBoardSurface(DrawingSurfacePaintContext ctx)
    {
        SyncVisibleItems();
        if (ctx.ContentBox.Width > 0f && ctx.ContentBox.Height > 0f)
        {
            _viewportSize = ctx.ContentBox.Size;
        }
        if (_shownExpandedItem is not null)
        {
            _expandedTargetRect = ComputeExpandedTargetRect(_viewportSize);
        }

        int shownIdx = _shownExpandedItem is not null ? Math.Max(0, _visibleItems.IndexOf(_shownExpandedItem)) : -1;
        var snap = new MoodboardRenderSnapshot
        {
            VisibleItems = _visibleItems,
            RowStride = _rowStride,
            CellWidth = ClampedCellWidth,
            CellHeight = ClampedCellHeight,
            Gap = ClampedGap,
            PanOffset = _panOffset,
            Zoom = _canvasZoom,
            Velocity = _velocity,
            TrailOffset = _trailOffset,
            TiltRadians = _tiltRadians,
            FullMotion = IsFullMotion,
            IsDraggingBoard = _isDraggingBoard,
            HoveredCell = _hoveredCell,
            FocusedCell = _focusedCell,
            ShowFocusRing = _keyboardFocusVisible,
            ShownExpandedItem = _shownExpandedItem,
            ShownExpandedVisibleIndex = shownIdx,
            ExpandedCell = _expandedCell,
            IsSelectedOpen = _selectedItem is not null,
            FliesOnExpansion = _fliesOnExpansion,
            ExpansionProgress = _expansionValue,
            ActivePullOffsetY = GetActivePullOffsetY(),
            LiveHomeRect = GetLiveHomeRect(),
            ExpandedTargetRect = _expandedTargetRect,
            ResolveAspectRatio = ResolveItemAspectRatio,
            Tokens = ArcThemeManager.PeekTokens(),
        };

        _currentExpandedRect = InfiniteMoodboardPainter.Paint(ctx.DrawingContext, ctx.ContentBox, in snap, _paintedTiles);
    }
}
