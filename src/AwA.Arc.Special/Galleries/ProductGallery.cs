using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>Thumbnail strip placement for <see cref="ProductGallery"/>.</summary>
public enum ProductGalleryThumbnailPlacement
{
    /// <summary>A horizontal row under the stage picture (default).</summary>
    Bottom = 0,

    /// <summary>A vertical column down the left side of the stage picture.</summary>
    Left = 1,

    /// <summary>Backwards-compatible alias for <see cref="Left"/>.</summary>
    Start = Left,

    /// <summary>A vertical column down the right side of the stage picture.</summary>
    End = 2,
}

/// <summary>How a product picture fits inside the <see cref="ProductGallery"/> stage.</summary>
public enum ProductGalleryStretch
{
    /// <summary>Preserves aspect ratio and fits the entire picture inside the stage on its muted ground (default).</summary>
    Uniform = 0,

    /// <summary>Preserves aspect ratio while filling the stage, cropping overflow evenly.</summary>
    UniformToFill = 1,

    /// <summary>Stretches the picture to fill the stage bounds exactly.</summary>
    Fill = 2,

    /// <summary>Displays the picture at its native pixel dimensions centered inside the stage.</summary>
    None = 3,
}

/// <summary>One product angle or detail image in <see cref="ProductGallery"/>.</summary>
public sealed class ProductGalleryImage
{
    /// <summary>Optional stable identifier for this angle.</summary>
    public string Id { get; set; } = "";

    /// <summary>Optional short title for this product angle.</summary>
    public string Title { get; set; } = "";

    /// <summary>Accessible description read by assistive technology (e.g. "Oat glaze. Front, handle on the right").</summary>
    public string? Description { get; set; }

    /// <summary>Optional accent color tint for procedural studio renders when <see cref="Source"/> is null.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional full-resolution bitmap shown on the stage.</summary>
    public Bitmap? Source { get; set; }

    /// <summary>Optional smaller thumbnail bitmap; null falls back to <see cref="Source"/>.</summary>
    public Bitmap? Thumbnail { get; set; }

    /// <summary>Optional custom vector painter for the stage view.</summary>
    public Action<DrawingContext, Rect>? Painter { get; set; }

    /// <summary>Optional custom vector painter for the thumbnail view.</summary>
    public Action<DrawingContext, Rect>? ThumbnailPainter { get; set; }

    /// <summary>Optional procedural stoneware mug view index (0..4) when using built-in studio art.</summary>
    public int? ViewIndex { get; set; }

    /// <summary>Optional procedural stoneware mug glaze index (0 = Oat, 1 = Tide, 2 = Terracotta).</summary>
    public int? GlazeIndex { get; set; }
}

/// <summary>
/// E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling,
/// pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum,
/// previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip
/// with animated accent selection ring, and Full/Reduced/Off motion compliance.
/// All per-frame motion renders directly on <see cref="DrawingSurface"/> + imperative style overrides with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class ProductGallery : Component
{
    private const float DragSlopPx = 5f;
    private const int VelocitySampleCapacity = 6;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly record struct CounterLayoutKey(string Text, uint ColorArgb);
    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<CounterLayoutKey, TextLayout>> s_counterLayoutCache = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageHostRef = new();
    private readonly Ref<Element> _stageFrameRef = new();
    private readonly Ref<Element> _stageSurfaceRef = new();
    private readonly Ref<Element> _prevWrapRef = new();
    private readonly Ref<Element> _nextWrapRef = new();
    private readonly Ref<Element> _prevBtnRef = new();
    private readonly Ref<Element> _nextBtnRef = new();
    private readonly Ref<Element> _counterWrapRef = new();
    private readonly Ref<Element> _counterSurfaceRef = new();

    private readonly List<Ref<Element>> _thumbBtnRefs = new();
    private readonly List<Ref<Element>> _thumbSurfaceRefs = new();
    private readonly List<double> _thumbFaceOpacities = new();
    private readonly List<double> _thumbRingAlphas = new();

    private IReadOnlyList<ProductGalleryImage> _items = ProductGallerySamples.OatMug;
    private IReadOnlyList<ProductGalleryImage>? _lastPassedImages;
    private bool _initialized;
    private int? _lastControlledSelected;
    private int _selectedIndex;
    private int _behindIndex = -1;
    private int _slideDirection;
    private int _settleGeneration;

    // Stage slide physics (px)
    private double _offset;
    private double _offsetVel;
    private bool _offsetAnimating;

    // Reduced-motion crossfade
    private double _fade = 1.0;
    private double _fadeElapsed;
    private bool _fadeAnimating;

    // Hover zoom tween & focus spring
    private bool _zoomWanted;
    private bool _isZoomed;
    private double _zoom = 1.0;
    private double _zoomStart = 1.0;
    private double _zoomTarget = 1.0;
    private double _zoomElapsed;
    private double _zoomDuration;
    private bool _zoomAnimating;

    private double _focusX = 0.5;
    private double _focusY = 0.5;
    private double _focusVelX;
    private double _focusVelY;
    private double _focusTargetX = 0.5;
    private double _focusTargetY = 0.5;
    private bool _focusAnimating;

    // Overlay visibility & hover state
    private bool _isGalleryHovered;
    private bool _isFocusWithin;
    private int _hoveredThumbIndex = -1;
    private double _arrowsOpacity;
    private double _counterOpacity = 1.0;

    // Horizontal touch/drag swipe tracker
    private bool _pointerDown;
    private bool _dragging;
    private long _dragPointerId = -1;
    private float _dragStartX;
    private float _dragStartY;
    private double _dragStartOffset;
    private readonly (double TimeMs, float X)[] _velSamples = new (double, float)[VelocitySampleCapacity];
    private int _velSampleCount;
    private int _velSampleHead;
    private double _lastSampleMs;

    private float _renderedStageW = ProductGalleryStageMath.DefaultMaxWidth;
    private float _renderedStageH = ProductGalleryStageMath.DefaultMaxWidth;
    private IDisposable? _animTimer;
    private TimeSpan _lastTickTime;
    private bool _readyNotified;

    /// <summary>Product angles to display; defaults to the official 5-view Oat speckled stoneware mug.</summary>
    public IReadOnlyList<ProductGalleryImage>? Images { get; set; }

    /// <summary>Controlled selected index; null lets the gallery manage selection internally.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Initial selected index when uncontrolled (default 0).</summary>
    public int DefaultSelectedIndex { get; set; }

    /// <summary>Hover magnification factor (default 2.0, clamped to 1..6; 1 disables hover zoom).</summary>
    public double ZoomScale { get; set; } = 2.0;

    /// <summary>Whether moving a mouse or pen over the stage zooms into the product (default true).</summary>
    public bool IsHoverZoomEnabled { get; set; } = true;

    /// <summary>Where the thumbnail strip sits relative to the stage: Bottom (default), Left/Start, or End.</summary>
    public ProductGalleryThumbnailPlacement ThumbnailPlacement { get; set; } = ProductGalleryThumbnailPlacement.Bottom;

    /// <summary>How pictures fit the stage frame (default Uniform).</summary>
    public ProductGalleryStretch Stretch { get; set; } = ProductGalleryStretch.Uniform;

    /// <summary>Stage width divided by height (default 1.0 square).</summary>
    public double AspectRatio { get; set; } = 1.0;

    /// <summary>Optional maximum gallery width in px (defaults to 440 px when Bottom, 560 px when vertical strip).</summary>
    public float? MaxWidth { get; set; }

    /// <summary>Optional explicit stage width in px; overrides width derived from <see cref="MaxWidth"/>.</summary>
    public float? StageWidth { get; set; }

    /// <summary>Accessible name for the gallery, such as the product name (default "Product images").</summary>
    public string Label { get; set; } = "Product images";

    /// <summary>Accessible announcement format; {0} is 1-based position and {1} is total count.</summary>
    public string ImageNameFormat { get; set; } = "Image {0} of {1}";

    /// <summary>Accessible name of the previous button (default "Previous image").</summary>
    public string PreviousLabel { get; set; } = "Previous image";

    /// <summary>Accessible name of the next button (default "Next image").</summary>
    public string NextLabel { get; set; } = "Next image";

    /// <summary>Optional motion level override; null follows <see cref="ArcThemeManager"/>.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Raised whenever the active image index changes.</summary>
    public Action<int, ProductGalleryImage>? OnSelectionChanged { get; set; }

    /// <summary>Raised when hover zoom enters or exits.</summary>
    public Action<bool>? OnZoomChanged { get; set; }

    /// <summary>Optional callback invoked with this component instance on mount.</summary>
    public Action<ProductGallery>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Number of pictures currently loaded.</summary>
    public int Count => _items.Count;

    /// <summary>The picture currently shown on the stage, or null when empty.</summary>
    public ProductGalleryImage? SelectedImage
        => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    /// <summary>True while the stage picture is zoomed in under the pointer.</summary>
    public bool IsZoomed => _isZoomed;

    internal int CurrentSelectedIndex => _selectedIndex;
    internal double CurrentOffset => _offset;
    internal double CurrentZoom => _zoom;
    internal double CurrentFade => _fade;
    internal Point CurrentFocus => new((float)_focusX, (float)_focusY);
    internal bool IsSwiping => _dragging;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private double EffectiveZoomScale => ProductGalleryStageMath.CoerceZoomScale(ZoomScale);
    private double EffectiveAspectRatio => ProductGalleryStageMath.CoerceAspectRatio(AspectRatio);
    private double CurrentPitch => ProductGalleryStageMath.Pitch(_renderedStageW);

    /// <summary>Slides to the next picture; returns false at the last picture.</summary>
    public bool SelectNext() => Select(_selectedIndex + 1);

    /// <summary>Slides to the previous picture; returns false at the first picture.</summary>
    public bool SelectPrevious() => Select(_selectedIndex - 1);

    /// <summary>Selects picture <paramref name="index"/>; returns false when out of range or already selected.</summary>
    public bool Select(int index)
    {
        if (index < 0 || index >= _items.Count || index == _selectedIndex)
        {
            return false;
        }
        ApplySelection(index, startOffset: 0.0, velocity: 0.0, animate: true);
        return true;
    }

    /// <summary>Formats the accessible image label: e.g. "Image 2 of 5: Oat glaze. Handle side, with the maker's mark".</summary>
    internal string NameOf(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return "";
        }
        string name;
        try
        {
            name = string.Format(CultureInfo.CurrentCulture, ImageNameFormat, index + 1, _items.Count);
        }
        catch (FormatException)
        {
            name = string.Format(CultureInfo.CurrentCulture, "Image {0} of {1}", index + 1, _items.Count);
        }
        return _items[index].Description is { Length: > 0 } description
            ? name + ": " + description
            : _items[index].Title is { Length: > 0 } title
                ? name + ": " + title
                : name;
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _zoomWanted = false;
        _isZoomed = false;
        _dragging = false;
        _pointerDown = false;
    }

    private void StopTimer()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        var resolvedImages = Images is { Count: > 0 } custom ? custom : ProductGallerySamples.OatMug;
        bool imagesSwapped = _initialized && !ReferenceEquals(_lastPassedImages, Images);
        _lastPassedImages = Images;
        _items = resolvedImages;
        int count = resolvedImages.Count;

        if (!_initialized)
        {
            _initialized = true;
            _lastControlledSelected = SelectedIndex;
            _selectedIndex = Math.Clamp(SelectedIndex ?? DefaultSelectedIndex, 0, count - 1);
            _offset = 0.0;
            _offsetVel = 0.0;
            _offsetAnimating = false;
            _fade = 1.0;
            _fadeAnimating = false;
            _behindIndex = -1;
            _slideDirection = 0;
            _counterOpacity = 1.0;
            _arrowsOpacity = 0.0;
        }
        else if (imagesSwapped)
        {
            int target = SelectedIndex.HasValue
                ? Math.Clamp(SelectedIndex.Value, 0, count - 1)
                : Math.Clamp(_selectedIndex, 0, count - 1);
            _lastControlledSelected = SelectedIndex;
            _selectedIndex = target;
            ShowAtRest();
        }
        else if (SelectedIndex.HasValue)
        {
            int clampedControlled = Math.Clamp(SelectedIndex.Value, 0, count - 1);
            if (_lastControlledSelected != SelectedIndex)
            {
                _lastControlledSelected = SelectedIndex;
                if (clampedControlled != _selectedIndex)
                {
                    int prev = _selectedIndex;
                    _selectedIndex = clampedControlled;
                    StartSlideOrFadeTransition(clampedControlled, prev, startOffset: 0.0, velocity: 0.0);
                }
            }
        }
        else
        {
            _lastControlledSelected = null;
            if (_selectedIndex >= count)
            {
                _selectedIndex = Math.Max(0, count - 1);
                ShowAtRest();
            }
        }

        if (!IsHoverZoomEnabled && _zoomWanted)
        {
            ZoomOut(notify: false);
        }

        EnsureThumbStateArrays(count);

        bool verticalThumbs = ThumbnailPlacement is ProductGalleryThumbnailPlacement.Left or ProductGalleryThumbnailPlacement.End;
        bool single = count <= 1;
        double ratio = EffectiveAspectRatio;

        float thumbStripWidth = ProductGalleryStageMath.ThumbSize + 6f; // 64px thumb + 3px margin each side for focus ring
        float defaultTotalMax = verticalThumbs ? 560f : ProductGalleryStageMath.DefaultMaxWidth;
        float totalMax = MaxWidth is > 0f and var mw && float.IsFinite(mw) ? mw : defaultTotalMax;

        float stageW;
        if (StageWidth is > 0f and var sw && float.IsFinite(sw))
        {
            stageW = sw;
        }
        else if (verticalThumbs && !single)
        {
            stageW = MathF.Max(160f, totalMax - thumbStripWidth - ProductGalleryStageMath.StripGap);
        }
        else
        {
            stageW = MathF.Max(160f, totalMax);
        }

        float stageH = MathF.Max(120f, (float)(stageW / ratio));
        _renderedStageW = stageW;
        _renderedStageH = stageH;

        // Notify OnReady once mounted/built
        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }

        var tokens = ArcThemeManager.Tokens;
        double stageRadius = tokens.RadiusPanel;

        // 1. Stage DrawingSurface (paints all 3 pooled slots, slide spring, reduced crossfade, and hover zoom)
        var stageSurface = new DrawingSurface(ctx => PaintStage(ctx))
        {
            Ref = _stageSurfaceRef,
            Width = stageW,
            Height = stageH,
            Class = "block",
        };
        stageSurface.Attributes["aria-hidden"] = "true";

        var stageFrame = new Div
        {
            Ref = _stageFrameRef,
            Class = "relative overflow-hidden bg-surface-muted select-none",
            Style = FormattableString.Invariant(
                $"width: {stageW:0.##}px; height: {stageH:0.##}px; border-radius: {stageRadius:0.##}px; cursor: {ResolveStageCursor()};"),
            OnPointerEnter = HandleStagePointerEnter,
            OnPointerMove = HandleStagePointerMove,
            OnPointerLeave = HandleStagePointerLeave,
            OnPointerDown = HandleStagePointerDown,
            OnPointerUp = HandleStagePointerUp,
            OnPointerCancel = HandleStagePointerCancel,
            Children = [stageSurface],
        };
        stageFrame.Attributes["data-slot"] = "arc-product-gallery-stage-frame";

        // 2. Previous / Next overlay buttons (PhotosIconButton 1:1)
        var prevBtn = BuildArrowButton(
            ArcIcons.ChevronLeft,
            PreviousLabel,
            "arc-product-gallery-prev",
            _prevBtnRef,
            enabled: !single && _selectedIndex > 0,
            onClick: () => SelectPrevious());

        var nextBtn = BuildArrowButton(
            ArcIcons.ChevronRight,
            NextLabel,
            "arc-product-gallery-next",
            _nextBtnRef,
            enabled: !single && _selectedIndex < count - 1,
            onClick: () => SelectNext());

        float prevAlpha = single ? 0f : ComputeArrowOpacity(_selectedIndex > 0);
        float nextAlpha = single ? 0f : ComputeArrowOpacity(_selectedIndex < count - 1);

        var prevWrap = new Div
        {
            Ref = _prevWrapRef,
            Class = "absolute top-1/2 -translate-y-1/2",
            Style = FormattableString.Invariant(
                $"left: {ProductGalleryStageMath.OverlayMargin:0}px; opacity: {prevAlpha:0.###}; {(single ? "display: none;" : "")}"),
            OnPointerEnter = HandleOverlayControlEnter,
            Children = [prevBtn],
        };

        var nextWrap = new Div
        {
            Ref = _nextWrapRef,
            Class = "absolute top-1/2 -translate-y-1/2",
            Style = FormattableString.Invariant(
                $"right: {ProductGalleryStageMath.OverlayMargin:0}px; opacity: {nextAlpha:0.###}; {(single ? "display: none;" : "")}"),
            OnPointerEnter = HandleOverlayControlEnter,
            Children = [nextBtn],
        };

        // 3. Counter pill overlay ("1 / 5", SurfaceRaised + ShadowResting + tabular-nums)
        var counterSurface = new DrawingSurface(ctx => PaintCounterPill(ctx))
        {
            Ref = _counterSurfaceRef,
            Width = 84f,
            Height = 28f,
            ClipToBounds = false,
            Class = "block pointer-events-none",
        };
        counterSurface.Attributes["aria-hidden"] = "true";

        var counterWrap = new Div
        {
            Ref = _counterWrapRef,
            Class = "absolute pointer-events-none",
            Style = FormattableString.Invariant(
                $"right: {ProductGalleryStageMath.OverlayMargin:0}px; bottom: {ProductGalleryStageMath.OverlayMargin:0}px; width: 84px; height: 28px; opacity: {(single ? 0.0 : _counterOpacity):0.###}; {(single ? "display: none;" : "")}"),
            Children = [counterSurface],
        };
        counterWrap.Attributes["data-slot"] = "arc-product-gallery-counter";
        counterWrap.Attributes["data-text"] = FormatCounterText();
        counterWrap.Attributes["aria-hidden"] = "true";

        // 4. Stage host (focusable container with keyboard focus ring around stage frame)
        var stageHost = new Div
        {
            Ref = _stageHostRef,
            TabIndex = 0,
            Class = "relative shrink-0 select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"width: {stageW:0.##}px; height: {stageH:0.##}px; border-radius: {stageRadius:0.##}px;"),
            OnKeyDown = e => HandleKeyDown(e, inStrip: false),
            OnFocus = _ => HandleFocusWithinChanged(true),
            OnBlur = _ => HandleFocusWithinChanged(false),
            Children = [stageFrame, prevWrap, nextWrap, counterWrap],
        };
        stageHost.Attributes["data-slot"] = "arc-product-gallery-stage";
        stageHost.Attributes["role"] = "region";
        stageHost.Attributes["aria-roledescription"] = "carousel";
        stageHost.Attributes["aria-label"] = Label;
        stageHost.Attributes["data-status"] = NameOf(_selectedIndex);

        // 5. Thumbnail strip (Bottom row or Left/End vertical column)
        var thumbNodes = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            int idx = i;
            bool selected = idx == _selectedIndex;
            var thumbSurface = new DrawingSurface(ctx => PaintThumbnail(ctx, idx))
            {
                Ref = _thumbSurfaceRefs[idx],
                Width = ProductGalleryStageMath.ThumbSize,
                Height = ProductGalleryStageMath.ThumbSize,
                Class = "block pointer-events-none",
            };
            thumbSurface.Attributes["aria-hidden"] = "true";

            var thumbBtn = new UIButton
            {
                Ref = _thumbBtnRefs[idx],
                TabIndex = selected ? 0 : -1,
                Class = "relative shrink-0 p-0 bg-transparent border-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
                Style = FormattableString.Invariant(
                    $"width: {ProductGalleryStageMath.ThumbSize:0}px; height: {ProductGalleryStageMath.ThumbSize:0}px; border-radius: {ProductGalleryStageMath.ThumbCornerRadius:0}px;"),
                OnClick = _ => Select(idx),
                OnPointerEnter = _ => HandleThumbPointerEnter(idx),
                OnPointerLeave = _ => HandleThumbPointerLeave(idx),
                OnKeyDown = e => HandleKeyDown(e, inStrip: true),
                OnFocus = _ => HandleFocusWithinChanged(true),
                OnBlur = _ => HandleFocusWithinChanged(false),
                Children = [thumbSurface],
            };
            thumbBtn.Attributes["type"] = "button";
            thumbBtn.Attributes["data-slot"] = "arc-product-gallery-thumb";
            thumbBtn.Attributes["data-thumb-index"] = idx.ToString(CultureInfo.InvariantCulture);
            thumbBtn.Attributes["data-selected"] = selected ? "true" : "false";
            thumbBtn.Attributes["aria-current"] = selected ? "true" : "false";
            thumbBtn.Attributes["aria-label"] = NameOf(idx);
            thumbNodes.Add(thumbBtn);
        }

        string stripStyle;
        if (verticalThumbs)
        {
            string marginSide = ThumbnailPlacement == ProductGalleryThumbnailPlacement.End
                ? FormattableString.Invariant($"margin-left: {ProductGalleryStageMath.StripGap:0}px;")
                : FormattableString.Invariant($"margin-right: {ProductGalleryStageMath.StripGap:0}px;");
            stripStyle = FormattableString.Invariant(
                $"gap: {ProductGalleryStageMath.ThumbSpacing:0}px; padding: 3px; max-height: {stageH:0.##}px; {marginSide}");
        }
        else
        {
            stripStyle = FormattableString.Invariant(
                $"gap: {ProductGalleryStageMath.ThumbSpacing:0}px; padding: 3px; margin-top: {ProductGalleryStageMath.StripGap:0}px; max-width: {stageW:0.##}px;");
        }

        var thumbStrip = new Div
        {
            Class = verticalThumbs
                ? "flex flex-col shrink-0 overflow-y-auto"
                : "flex flex-row items-center overflow-x-auto",
            Style = single ? "display: none;" : stripStyle,
            Children = thumbNodes,
        };
        thumbStrip.Attributes["data-slot"] = "arc-product-gallery-thumbs";
        thumbStrip.Attributes["role"] = "group";
        thumbStrip.Attributes["aria-label"] = "Thumbnails";

        var layoutChildren = new NodeList(2);
        if (ThumbnailPlacement == ProductGalleryThumbnailPlacement.Left)
        {
            layoutChildren.Add(thumbStrip);
            layoutChildren.Add(stageHost);
        }
        else
        {
            layoutChildren.Add(stageHost);
            layoutChildren.Add(thumbStrip);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Class = verticalThumbs ? "inline-flex flex-row items-start" : "inline-flex flex-col items-start",
            OnPointerEnter = _ => HandleGalleryPointerEnter(),
            OnPointerLeave = _ => HandleGalleryPointerLeave(),
            Children = layoutChildren,
        };

        root.Attributes["data-selected-index"] = _selectedIndex.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-zoomed"] = _isZoomed ? "true" : "false";
        root.Attributes["data-placement"] = ThumbnailPlacement switch
        {
            ProductGalleryThumbnailPlacement.Left => "left",
            ProductGalleryThumbnailPlacement.End => "end",
            _ => "bottom",
        };
        root.Attributes["data-single"] = single ? "true" : "false";
        root.Attributes["data-count"] = count.ToString(CultureInfo.InvariantCulture);

        if (imagesSwapped)
        {
            InvalidateAllSurfaces();
        }

        return ArcSpecialParts.Style(
            root,
            "arc-product-gallery",
            "relative select-none",
            Class,
            Rest);
    }

    private UIButton BuildArrowButton(
        AwAUI.Svg.SvgDocument icon,
        string ariaLabel,
        string slot,
        Ref<Element> btnRef,
        bool enabled,
        Action onClick)
    {
        var btn = new UIButton
        {
            Ref = btnRef,
            TabIndex = -1,
            Class = "flex items-center justify-center rounded-full bg-surface-raised text-secondary hover:text-foreground shadow-resting active:scale-[0.94] transition-transform outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"width: {ProductGalleryStageMath.ArrowButtonSize:0}px; height: {ProductGalleryStageMath.ArrowButtonSize:0}px; border: 1px solid var(--arc-border-subtle); cursor: {(enabled ? "pointer" : "default")};"),
            OnClick = e =>
            {
                e.StopPropagation();
                onClick();
            },
            Children = [ArcSpecialParts.Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["aria-disabled"] = enabled ? "false" : "true";
        btn.Attributes["data-disabled"] = enabled ? "false" : "true";
        return btn;
    }

    private void EnsureThumbStateArrays(int count)
    {
        while (_thumbBtnRefs.Count > count)
        {
            int last = _thumbBtnRefs.Count - 1;
            _thumbBtnRefs.RemoveAt(last);
            _thumbSurfaceRefs.RemoveAt(last);
            _thumbFaceOpacities.RemoveAt(last);
            _thumbRingAlphas.RemoveAt(last);
        }

        while (_thumbBtnRefs.Count < count)
        {
            int idx = _thumbBtnRefs.Count;
            bool selected = idx == _selectedIndex;
            _thumbBtnRefs.Add(new Ref<Element>());
            _thumbSurfaceRefs.Add(new Ref<Element>());
            _thumbFaceOpacities.Add(selected ? 1.0 : ProductGalleryStageMath.IdleThumbOpacity);
            _thumbRingAlphas.Add(selected ? 1.0 : 0.0);
        }

        // Keep selected/idle targets synced on mount/rebuild when not mid-animation
        if (_animTimer is null)
        {
            for (int i = 0; i < count; i++)
            {
                bool active = i == _selectedIndex;
                bool hovered = i == _hoveredThumbIndex;
                _thumbFaceOpacities[i] = active || hovered ? 1.0 : ProductGalleryStageMath.IdleThumbOpacity;
                _thumbRingAlphas[i] = active ? 1.0 : 0.0;
            }
        }
    }

    // Selection & transitions --------------------------------------------------------------------------------------------

    private void ShowAtRest()
    {
        _settleGeneration++;
        _offset = 0.0;
        _offsetVel = 0.0;
        _offsetAnimating = false;
        _fade = 1.0;
        _fadeAnimating = false;
        _behindIndex = -1;
        _slideDirection = 0;
    }

    private void ApplySelection(int newIndex, double startOffset, double velocity, bool animate)
    {
        int count = _items.Count;
        if (count == 0)
        {
            return;
        }

        int clamped = Math.Clamp(newIndex, 0, count - 1);
        int previous = _selectedIndex;
        if (clamped == previous)
        {
            return;
        }

        _selectedIndex = clamped;
        ZoomOut(notify: true);

        if (animate)
        {
            StartSlideOrFadeTransition(clamped, previous, startOffset, velocity);
        }
        else
        {
            ShowAtRest();
        }

        SyncImperativeDomState();
        InvalidateAllSurfaces();
        EnsureAnimationLoopIfNeeded();
        OnSelectionChanged?.Invoke(clamped, _items[clamped]);
    }

    private void StartSlideOrFadeTransition(int index, int previous, double startOffset, double velocity)
    {
        int direction = Math.Sign(index - previous);
        if (direction == 0 || previous < 0)
        {
            ShowAtRest();
            return;
        }

        _settleGeneration++;
        _behindIndex = previous;
        _slideDirection = direction;

        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Full && _renderedStageW > 0f)
        {
            // Keep old picture in neighbouring slot on the side it exits toward, then spring home!
            _offset = startOffset + direction * CurrentPitch;
            _offsetVel = velocity;
            _offsetAnimating = true;
            _fade = 1.0;
            _fadeAnimating = false;
            EnsureAnimationLoopIfNeeded();
            return;
        }

        _offset = 0.0;
        _offsetVel = 0.0;
        _offsetAnimating = false;

        if (motion == ArcMotionLevel.Reduced)
        {
            _fade = 0.0;
            _fadeElapsed = 0.0;
            _fadeAnimating = true;
            EnsureAnimationLoopIfNeeded();
        }
        else
        {
            _fade = 1.0;
            _fadeAnimating = false;
            _behindIndex = -1;
            _slideDirection = 0;
        }
    }

    // Hover zoom & focus tracking ----------------------------------------------------------------------------------------

    private bool CanHoverZoom(PointerEvent e)
        => e.PointerType != PointerType.Touch
           && IsHoverZoomEnabled
           && EffectiveZoomScale > 1.001
           && _items.Count > 0
           && !_dragging
           && Math.Abs(_offset) < 0.5;

    private void HandleGalleryPointerEnter()
    {
        _isGalleryHovered = true;
        EnsureOverlayAndThumbTargets();
    }

    private void HandleGalleryPointerLeave()
    {
        _isGalleryHovered = false;
        _hoveredThumbIndex = -1;
        ZoomOut(notify: true);
        EnsureOverlayAndThumbTargets();
    }

    private void HandleOverlayControlEnter(PointerEvent _)
    {
        _isGalleryHovered = true;
        ZoomOut(notify: true);
        EnsureOverlayAndThumbTargets();
    }

    private void HandleFocusWithinChanged(bool focused)
    {
        _isFocusWithin = focused;
        EnsureOverlayAndThumbTargets();
    }

    private void HandleThumbPointerEnter(int idx)
    {
        _hoveredThumbIndex = idx;
        _isGalleryHovered = true;
        ZoomOut(notify: true);
        EnsureOverlayAndThumbTargets();
    }

    private void HandleThumbPointerLeave(int idx)
    {
        if (_hoveredThumbIndex == idx)
        {
            _hoveredThumbIndex = -1;
        }
        EnsureOverlayAndThumbTargets();
    }

    private void HandleStagePointerEnter(PointerEvent e)
    {
        _isGalleryHovered = true;
        TrackZoom(e);
        EnsureOverlayAndThumbTargets();
    }

    private void HandleStagePointerMove(PointerEvent e)
    {
        if (_pointerDown)
        {
            HandleStageDragMove(e);
            if (_dragging)
            {
                return;
            }
        }
        TrackZoom(e);
    }

    private void HandleStagePointerLeave(PointerEvent _)
    {
        ZoomOut(notify: true);
        EnsureOverlayAndThumbTargets();
    }

    private void TrackZoom(PointerEvent e)
    {
        if (!CanHoverZoom(e))
        {
            ZoomOut(notify: true);
            return;
        }

        if (!TryGetStageNormalizedPoint(e, out double nx, out double ny))
        {
            return;
        }

        bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
        double targetScale = EffectiveZoomScale;

        if (!_zoomWanted)
        {
            _zoomWanted = true;
            _focusX = nx;
            _focusY = ny;
            _focusTargetX = nx;
            _focusTargetY = ny;
            _focusVelX = 0.0;
            _focusVelY = 0.0;
            _focusAnimating = false;

            if (full)
            {
                _zoomStart = _zoom;
                _zoomTarget = targetScale;
                _zoomElapsed = 0.0;
                _zoomDuration = ProductGalleryStageMath.ZoomInDuration;
                _zoomAnimating = true;
            }
            else
            {
                _zoom = targetScale;
                _zoomTarget = targetScale;
                _zoomAnimating = false;
            }

            SetZoomedState(true, notify: true);
            InvalidateStage();
            EnsureAnimationLoopIfNeeded();
            return;
        }

        _focusTargetX = nx;
        _focusTargetY = ny;

        if (Math.Abs(_zoomTarget - targetScale) > 1e-4)
        {
            _zoom = targetScale;
            _zoomTarget = targetScale;
            _zoomAnimating = false;
        }

        if (full)
        {
            _focusAnimating = true;
            EnsureAnimationLoopIfNeeded();
        }
        else
        {
            _focusX = nx;
            _focusY = ny;
            _focusVelX = 0.0;
            _focusVelY = 0.0;
            _focusAnimating = false;
            InvalidateStage();
        }
    }

    internal void ZoomOut(bool notify = true)
    {
        if (!_zoomWanted && !_isZoomed && Math.Abs(_zoom - 1.0) <= 1e-4)
        {
            return;
        }

        _zoomWanted = false;
        _focusAnimating = false;
        _focusVelX = 0.0;
        _focusVelY = 0.0;

        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _zoomStart = _zoom;
            _zoomTarget = 1.0;
            _zoomElapsed = 0.0;
            _zoomDuration = ProductGalleryStageMath.FastDuration;
            _zoomAnimating = Math.Abs(_zoom - 1.0) > 1e-4;
        }
        else
        {
            _zoom = 1.0;
            _zoomTarget = 1.0;
            _zoomAnimating = false;
        }

        SetZoomedState(false, notify);
        InvalidateStage();
        EnsureAnimationLoopIfNeeded();
    }

    private void SetZoomedState(bool zoomed, bool notify)
    {
        bool changed = _isZoomed != zoomed;
        _isZoomed = zoomed;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-zoomed", zoomed ? "true" : "false");
        }
        if (_stageFrameRef.Current is { } frameEl)
        {
            frameEl.SetStyleOverride("cursor", ResolveStageCursor());
        }

        EnsureOverlayAndThumbTargets();

        if (changed && notify)
        {
            OnZoomChanged?.Invoke(zoomed);
        }
    }

    private bool TryGetStageNormalizedPoint(PointerEvent e, out double nx, out double ny)
    {
        nx = 0.5;
        ny = 0.5;
        if (_stageFrameRef.Current is not { } el)
        {
            return false;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return false;
        }
        nx = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        ny = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0.0, 1.0);
        return true;
    }

    // Horizontal touch/drag swipe ----------------------------------------------------------------------------------------

    private bool CanBeginSwipe(PointerEvent e)
    {
        if (_items.Count <= 1)
        {
            return false;
        }
        if (e.PointerType == PointerType.Touch)
        {
            return true;
        }
        // Allow mouse swipe when hover zoom is disabled
        return e.PointerType == PointerType.Mouse
               && e.Button == PointerButtons.Left
               && (!IsHoverZoomEnabled || EffectiveZoomScale <= 1.001);
    }

    private void HandleStagePointerDown(PointerEvent e)
    {
        if (!CanBeginSwipe(e))
        {
            return;
        }
        _pointerDown = true;
        _dragging = false;
        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragStartY = e.Position.Y;
        _dragStartOffset = _offset;
        _velSampleCount = 0;
        _velSampleHead = 0;
        _lastSampleMs = 0.0;
        RecordVelocitySample(e.Position.X);
    }

    private void HandleStageDragMove(PointerEvent e)
    {
        if (!_pointerDown || e.PointerId != _dragPointerId)
        {
            return;
        }

        float dx = e.Position.X - _dragStartX;
        float dy = e.Position.Y - _dragStartY;

        if (!_dragging)
        {
            if (MathF.Abs(dx) < DragSlopPx && MathF.Abs(dy) < DragSlopPx)
            {
                return;
            }
            // Horizontal axis lock (matching DragAxis.Horizontal)
            if (MathF.Abs(dy) > MathF.Abs(dx))
            {
                _pointerDown = false;
                return;
            }
            _dragging = true;
            ZoomOut(notify: true);
            _settleGeneration++;
            _offsetAnimating = false;
            _fade = 1.0;
            _fadeAnimating = false;
            _behindIndex = -1;
            _slideDirection = 0;
            _dragStartOffset = _offset;
        }

        RecordVelocitySample(e.Position.X);
        double raw = _dragStartOffset + dx;
        _offset = ProductGalleryStageMath.ClampSwipeOffset(raw, _selectedIndex, _items.Count, CurrentPitch, _renderedStageW);
        InvalidateStage();
    }

    private void HandleStagePointerUp(PointerEvent e)
    {
        if (!_pointerDown || e.PointerId != _dragPointerId)
        {
            return;
        }
        bool wasDragging = _dragging;
        _pointerDown = false;
        _dragging = false;
        _dragPointerId = -1;

        if (!wasDragging)
        {
            return;
        }

        RecordVelocitySample(e.Position.X);
        double velocity = ComputeSwipeVelocityPxPerSec();
        CompleteSwipe(velocity);
    }

    private void HandleStagePointerCancel(PointerEvent e)
    {
        if (!_pointerDown || e.PointerId != _dragPointerId)
        {
            return;
        }
        bool wasDragging = _dragging;
        _pointerDown = false;
        _dragging = false;
        _dragPointerId = -1;

        if (wasDragging)
        {
            CompleteSwipe(velocity: 0.0);
        }
    }

    private void CompleteSwipe(double velocity)
    {
        double pitch = CurrentPitch;
        int target = ProductGalleryStageMath.ResolveSwipeTarget(_offset, velocity, _selectedIndex, _items.Count, pitch);
        if (target == _selectedIndex)
        {
            if (EffectiveMotionLevel == ArcMotionLevel.Full)
            {
                _offsetVel = velocity;
                _offsetAnimating = true;
                EnsureAnimationLoopIfNeeded();
            }
            else
            {
                _offset = 0.0;
                _offsetVel = 0.0;
                _offsetAnimating = false;
                InvalidateStage();
            }
            return;
        }

        ApplySelection(target, startOffset: _offset, velocity: velocity, animate: true);
    }

    private void RecordVelocitySample(float x)
    {
        double nowMs = Root?.Clock is { } clock ? clock.Now.TotalMilliseconds : _lastSampleMs + 16.0;
        if (_velSampleCount > 0 && nowMs <= _lastSampleMs)
        {
            nowMs = _lastSampleMs + 16.0;
        }
        _lastSampleMs = nowMs;
        _velSamples[_velSampleHead] = (nowMs, x);
        _velSampleHead = (_velSampleHead + 1) % VelocitySampleCapacity;
        if (_velSampleCount < VelocitySampleCapacity)
        {
            _velSampleCount++;
        }
    }

    private double ComputeSwipeVelocityPxPerSec()
    {
        if (_velSampleCount < 2)
        {
            return 0.0;
        }
        int newestIdx = (_velSampleHead - 1 + VelocitySampleCapacity) % VelocitySampleCapacity;
        var newest = _velSamples[newestIdx];
        int oldestIdx = (_velSampleHead - _velSampleCount + VelocitySampleCapacity) % VelocitySampleCapacity;
        var oldest = _velSamples[oldestIdx];

        for (int k = 1; k < _velSampleCount; k++)
        {
            int idx = (_velSampleHead - 1 - k + VelocitySampleCapacity) % VelocitySampleCapacity;
            var candidate = _velSamples[idx];
            if (newest.TimeMs - candidate.TimeMs <= 120.0)
            {
                oldest = candidate;
            }
            else
            {
                break;
            }
        }

        double dtSec = (newest.TimeMs - oldest.TimeMs) / 1000.0;
        if (dtSec < 0.001)
        {
            return 0.0;
        }
        return (newest.X - oldest.X) / dtSec;
    }

    // Keyboard navigation (1:1 from ProductGallery.OnKeyDown) ------------------------------------------------------------

    private void HandleKeyDown(KeyEvent e, bool inStrip)
    {
        if (_items.Count == 0)
        {
            return;
        }

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (_isZoomed)
            {
                e.PreventDefault();
                ZoomOut(notify: true);
            }
            return;
        }

        bool vertical = ThumbnailPlacement is ProductGalleryThumbnailPlacement.Left or ProductGalleryThumbnailPlacement.End;
        string backKey = inStrip && vertical ? "ArrowUp" : "ArrowLeft";
        string forwardKey = inStrip && vertical ? "ArrowDown" : "ArrowRight";

        int target;
        if (string.Equals(e.Key, backKey, StringComparison.Ordinal))
        {
            target = _selectedIndex - 1;
        }
        else if (string.Equals(e.Key, forwardKey, StringComparison.Ordinal))
        {
            target = _selectedIndex + 1;
        }
        else if (string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            target = 0;
        }
        else if (string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            target = _items.Count - 1;
        }
        else
        {
            return;
        }

        e.PreventDefault();
        target = Math.Clamp(target, 0, _items.Count - 1);
        Select(target);
        if (inStrip && target >= 0 && target < _thumbBtnRefs.Count && _thumbBtnRefs[target].Current is { } thumbEl)
        {
            thumbEl.Focus();
        }
    }

    // Animation loop (zero DOM rebuilds) ---------------------------------------------------------------------------------

    private double TargetArrowsOpacity
        => _items.Count <= 1 || _isZoomed ? 0.0 : (_isGalleryHovered || _isFocusWithin ? 1.0 : 0.0);

    private double TargetCounterOpacity
        => _items.Count <= 1 || _isZoomed ? 0.0 : 1.0;

    private float ComputeArrowOpacity(bool buttonEnabled)
        => (float)(_arrowsOpacity * (buttonEnabled ? 1.0 : 0.4));

    private string ResolveStageCursor()
    {
        if (_isZoomed) return "crosshair";
        if (IsHoverZoomEnabled && EffectiveZoomScale > 1.001) return "zoom-in";
        return "default";
    }

    private void EnsureOverlayAndThumbTargets()
    {
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _arrowsOpacity = TargetArrowsOpacity;
            _counterOpacity = TargetCounterOpacity;
            for (int i = 0; i < _thumbFaceOpacities.Count; i++)
            {
                bool active = i == _selectedIndex;
                bool hovered = i == _hoveredThumbIndex;
                _thumbFaceOpacities[i] = active || hovered ? 1.0 : ProductGalleryStageMath.IdleThumbOpacity;
                _thumbRingAlphas[i] = active ? 1.0 : 0.0;
            }
            SyncOverlayOpacities();
            InvalidateAllThumbs();
            return;
        }

        EnsureAnimationLoopIfNeeded();
    }

    private void EnsureAnimationLoopIfNeeded()
    {
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }

        if (!HasPendingMotion())
        {
            StopTimer();
            return;
        }

        if (_animTimer is not null)
        {
            return;
        }

        _lastTickTime = Root.Clock.Now;
        _animTimer = Root.Clock.Schedule(s_frameStep, StepAnimation);
    }

    private bool HasPendingMotion()
    {
        if (_offsetAnimating || _zoomAnimating || _focusAnimating || _fadeAnimating)
        {
            return true;
        }
        if (Math.Abs(_arrowsOpacity - TargetArrowsOpacity) > 0.002)
        {
            return true;
        }
        if (Math.Abs(_counterOpacity - TargetCounterOpacity) > 0.002)
        {
            return true;
        }
        for (int i = 0; i < _thumbFaceOpacities.Count; i++)
        {
            bool active = i == _selectedIndex;
            bool hovered = i == _hoveredThumbIndex;
            double faceTarget = active || hovered ? 1.0 : ProductGalleryStageMath.IdleThumbOpacity;
            double ringTarget = active ? 1.0 : 0.0;
            if (Math.Abs(_thumbFaceOpacities[i] - faceTarget) > 0.002 || Math.Abs(_thumbRingAlphas[i] - ringTarget) > 0.002)
            {
                return true;
            }
        }
        return false;
    }

    private void StepAnimation()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = (clock.Now - _lastTickTime).TotalSeconds;
        _lastTickTime = clock.Now;
        if (dt <= 0.0 || dt > 0.1)
        {
            dt = 0.016;
        }

        bool stageDirty = false;
        bool overlaysDirty = false;
        var motion = EffectiveMotionLevel;

        // 1. Slide spring
        if (_offsetAnimating)
        {
            var (dx, v) = SpringSolver.Evaluate(ProductGalleryStageMath.SlideSpring, _offset, _offsetVel, dt);
            _offset = dx;
            _offsetVel = v;
            stageDirty = true;

            if (Math.Abs(_offset) < 0.15 && Math.Abs(_offsetVel) < 0.5)
            {
                _offset = 0.0;
                _offsetVel = 0.0;
                _offsetAnimating = false;
                _behindIndex = -1;
                _slideDirection = 0;
            }
        }

        // 2. Reduced-motion crossfade
        if (_fadeAnimating)
        {
            _fadeElapsed += dt;
            double p = Math.Clamp(_fadeElapsed / ProductGalleryStageMath.FastDuration, 0.0, 1.0);
            _fade = ProductGalleryStageMath.EvaluateStandardEasing(p);
            stageDirty = true;
            if (p >= 1.0)
            {
                _fade = 1.0;
                _fadeAnimating = false;
                _behindIndex = -1;
                _slideDirection = 0;
            }
        }

        // 3. Hover zoom tween
        if (_zoomAnimating)
        {
            _zoomElapsed += dt;
            double p = _zoomDuration > 0.0 ? Math.Clamp(_zoomElapsed / _zoomDuration, 0.0, 1.0) : 1.0;
            double eased = ProductGalleryStageMath.EvaluateStandardEasing(p);
            _zoom = _zoomStart + (_zoomTarget - _zoomStart) * eased;
            stageDirty = true;
            if (p >= 1.0)
            {
                _zoom = _zoomTarget;
                _zoomAnimating = false;
            }
        }

        // 4. Focus follow spring
        if (_focusAnimating)
        {
            var (dx, vx) = SpringSolver.Evaluate(ProductGalleryStageMath.FocusSpring, _focusX - _focusTargetX, _focusVelX, dt);
            var (dy, vy) = SpringSolver.Evaluate(ProductGalleryStageMath.FocusSpring, _focusY - _focusTargetY, _focusVelY, dt);
            _focusX = Math.Clamp(_focusTargetX + dx, 0.0, 1.0);
            _focusY = Math.Clamp(_focusTargetY + dy, 0.0, 1.0);
            _focusVelX = vx;
            _focusVelY = vy;
            stageDirty = true;

            if (Math.Abs(dx) < 0.0005 && Math.Abs(dy) < 0.0005 && Math.Abs(vx) < 0.002 && Math.Abs(vy) < 0.002)
            {
                _focusX = _focusTargetX;
                _focusY = _focusTargetY;
                _focusVelX = 0.0;
                _focusVelY = 0.0;
                _focusAnimating = false;
            }
        }

        // 5. Overlay arrow & counter opacity ramps
        double arrowDur = motion == ArcMotionLevel.Full
            ? ProductGalleryStageMath.FastDuration
            : motion == ArcMotionLevel.Reduced
                ? ProductGalleryStageMath.InstantDuration
                : 0.0;

        if (StepLinearRamp(ref _arrowsOpacity, TargetArrowsOpacity, dt, arrowDur))
        {
            overlaysDirty = true;
        }

        double counterDur = motion == ArcMotionLevel.Full ? ProductGalleryStageMath.FastDuration : 0.0;
        if (StepLinearRamp(ref _counterOpacity, TargetCounterOpacity, dt, counterDur))
        {
            overlaysDirty = true;
        }

        // 6. Thumbnail face opacity & accent ring ramps
        double thumbDur = motion == ArcMotionLevel.Full ? ProductGalleryStageMath.FastDuration : 0.0;
        for (int i = 0; i < _thumbFaceOpacities.Count; i++)
        {
            bool active = i == _selectedIndex;
            bool hovered = i == _hoveredThumbIndex;
            double faceTarget = active || hovered ? 1.0 : ProductGalleryStageMath.IdleThumbOpacity;
            double ringTarget = active ? 1.0 : 0.0;

            double faceVal = _thumbFaceOpacities[i];
            double ringVal = _thumbRingAlphas[i];
            bool changedFace = StepLinearRamp(ref faceVal, faceTarget, dt, thumbDur);
            bool changedRing = StepLinearRamp(ref ringVal, ringTarget, dt, thumbDur);
            if (changedFace || changedRing)
            {
                _thumbFaceOpacities[i] = faceVal;
                _thumbRingAlphas[i] = ringVal;
                InvalidateThumb(i);
            }
        }

        if (stageDirty)
        {
            InvalidateStage();
        }
        if (overlaysDirty)
        {
            SyncOverlayOpacities();
        }

        if (HasPendingMotion())
        {
            _animTimer = clock.Schedule(s_frameStep, StepAnimation);
        }
    }

    private static bool StepLinearRamp(ref double current, double target, double dt, double duration)
    {
        if (Math.Abs(current - target) <= 0.002)
        {
            if (current != target)
            {
                current = target;
                return true;
            }
            return false;
        }

        if (duration <= 0.0)
        {
            current = target;
            return true;
        }

        double step = dt / duration;
        current = current < target
            ? Math.Min(target, current + step)
            : Math.Max(target, current - step);
        return true;
    }

    // Imperative DOM syncing (zero component rebuilds) -------------------------------------------------------------------

    private void SyncImperativeDomState()
    {
        int count = _items.Count;
        bool single = count <= 1;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-selected-index", _selectedIndex.ToString(CultureInfo.InvariantCulture));
            rootEl.SetAttributeOverride("data-zoomed", _isZoomed ? "true" : "false");
            rootEl.SetAttributeOverride("data-single", single ? "true" : "false");
        }

        if (_stageHostRef.Current is { } stageEl)
        {
            stageEl.SetAttributeOverride("data-status", NameOf(_selectedIndex));
        }

        if (_stageFrameRef.Current is { } frameEl)
        {
            frameEl.SetStyleOverride("cursor", ResolveStageCursor());
        }

        bool prevEnabled = !single && _selectedIndex > 0;
        bool nextEnabled = !single && _selectedIndex < count - 1;
        SyncArrowButton(_prevBtnRef.Current, prevEnabled);
        SyncArrowButton(_nextBtnRef.Current, nextEnabled);
        SyncOverlayOpacities();

        if (_counterWrapRef.Current is { } counterWrap)
        {
            counterWrap.SetAttributeOverride("data-text", FormatCounterText());
        }

        for (int i = 0; i < _thumbBtnRefs.Count; i++)
        {
            if (_thumbBtnRefs[i].Current is { } btn)
            {
                bool active = i == _selectedIndex;
                btn.SetAttributeOverride("data-selected", active ? "true" : "false");
                btn.SetAttributeOverride("aria-current", active ? "true" : "false");
                btn.SetAttributeOverride("tabindex", active ? "0" : "-1");
            }
        }
    }

    private static void SyncArrowButton(Element? el, bool enabled)
    {
        if (el is null) return;
        el.SetAttributeOverride("aria-disabled", enabled ? "false" : "true");
        el.SetAttributeOverride("data-disabled", enabled ? "false" : "true");
        el.SetStyleOverride("cursor", enabled ? "pointer" : "default");
    }

    private void SyncOverlayOpacities()
    {
        bool single = _items.Count <= 1;
        if (_prevWrapRef.Current is { } prevWrap)
        {
            float a = single ? 0f : ComputeArrowOpacity(_selectedIndex > 0);
            prevWrap.SetStyleOverride("opacity", FormattableString.Invariant($"{a:0.###}"));
        }
        if (_nextWrapRef.Current is { } nextWrap)
        {
            float a = single ? 0f : ComputeArrowOpacity(_selectedIndex < _items.Count - 1);
            nextWrap.SetStyleOverride("opacity", FormattableString.Invariant($"{a:0.###}"));
        }
        if (_counterWrapRef.Current is { } counterWrap)
        {
            double a = single ? 0.0 : _counterOpacity;
            counterWrap.SetStyleOverride("opacity", FormattableString.Invariant($"{a:0.###}"));
        }
    }

    private void InvalidateStage()
    {
        if (_stageSurfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }

    private void InvalidateCounter()
    {
        if (_counterSurfaceRef.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }

    private void InvalidateThumb(int index)
    {
        if (index >= 0 && index < _thumbSurfaceRefs.Count && _thumbSurfaceRefs[index].Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }

    private void InvalidateAllThumbs()
    {
        for (int i = 0; i < _thumbSurfaceRefs.Count; i++)
        {
            InvalidateThumb(i);
        }
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateStage();
        InvalidateCounter();
        InvalidateAllThumbs();
    }

    // DrawingSurface painters --------------------------------------------------------------------------------------------

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        dc.FillRect(rect, tokens.SurfaceMuted);

        int count = _items.Count;
        if (count == 0)
        {
            return;
        }

        int currentIndex = Math.Clamp(_selectedIndex, 0, count - 1);
        float pitch = (float)ProductGalleryStageMath.Pitch(rect.Width);
        float offset = (float)_offset;

        int prevSlotIndex = _slideDirection > 0 && _behindIndex >= 0 ? _behindIndex : currentIndex - 1;
        int nextSlotIndex = _slideDirection < 0 && _behindIndex >= 0 ? _behindIndex : currentIndex + 1;

        dc.Save();
        dc.ClipRect(rect);

        // Previous slot (left neighbour) when visible during slide/swipe
        if (prevSlotIndex >= 0 && prevSlotIndex < count && offset > 0.5f)
        {
            var prevRect = new Rect(rect.X - pitch + offset, rect.Y, rect.Width, rect.Height);
            if (prevRect.Right > rect.Left && prevRect.Left < rect.Right)
            {
                ProductGalleryArt.PaintImage(dc, prevRect, _items[prevSlotIndex], prevSlotIndex, Stretch, isThumbnail: false);
            }
        }

        // Next slot (right neighbour) when visible during slide/swipe
        if (nextSlotIndex >= 0 && nextSlotIndex < count && offset < -0.5f)
        {
            var nextRect = new Rect(rect.X + pitch + offset, rect.Y, rect.Width, rect.Height);
            if (nextRect.Right > rect.Left && nextRect.Left < rect.Right)
            {
                ProductGalleryArt.PaintImage(dc, nextRect, _items[nextSlotIndex], nextSlotIndex, Stretch, isThumbnail: false);
            }
        }

        // Reduced-motion crossfade: draw departing image underneath
        bool crossfading = _fade < 0.999 && _behindIndex >= 0 && _behindIndex < count && _behindIndex != currentIndex;
        if (crossfading)
        {
            ProductGalleryArt.PaintImage(dc, rect, _items[_behindIndex], _behindIndex, Stretch, isThumbnail: false);
        }

        // Current slot (with slide translation + pointer-tracked hover zoom matrix)
        var matrix = ProductGalleryStageMath.ComputeZoomMatrix(offset, _zoom, _focusX, _focusY, rect.Width, rect.Height);
        dc.Save();
        dc.Transform(matrix);
        if (crossfading)
        {
            dc.PushLayer(new LayerOptions((float)Math.Clamp(_fade, 0.0, 1.0)));
            ProductGalleryArt.PaintImage(dc, rect, _items[currentIndex], currentIndex, Stretch, isThumbnail: false);
            dc.PopLayer();
        }
        else
        {
            ProductGalleryArt.PaintImage(dc, rect, _items[currentIndex], currentIndex, Stretch, isThumbnail: false);
        }
        dc.Restore();

        dc.Restore();
    }

    private void PaintThumbnail(DrawingSurfacePaintContext ctx, int index)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f || index < 0 || index >= _items.Count)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        var rr = new RoundRect(rect, ProductGalleryStageMath.ThumbCornerRadius);

        float faceOpacity = index < _thumbFaceOpacities.Count
            ? (float)Math.Clamp(_thumbFaceOpacities[index], 0.0, 1.0)
            : (index == _selectedIndex ? 1f : (float)ProductGalleryStageMath.IdleThumbOpacity);

        float ringAlpha = index < _thumbRingAlphas.Count
            ? (float)Math.Clamp(_thumbRingAlphas[index], 0.0, 1.0)
            : (index == _selectedIndex ? 1f : 0f);

        // Rounded clipped thumbnail face with animated idle/hover/selected opacity (0.72 -> 1.0)
        dc.Save();
        dc.ClipRoundRect(rr);
        if (faceOpacity < 0.999f)
        {
            dc.PushLayer(new LayerOptions(faceOpacity));
            dc.FillRect(rect, tokens.SurfaceMuted);
            ProductGalleryArt.PaintImage(dc, rect, _items[index], index, ProductGalleryStretch.UniformToFill, isThumbnail: true);
            dc.PopLayer();
        }
        else
        {
            dc.FillRect(rect, tokens.SurfaceMuted);
            ProductGalleryArt.PaintImage(dc, rect, _items[index], index, ProductGalleryStretch.UniformToFill, isThumbnail: true);
        }
        dc.Restore();

        // Subtle neutral edge border when unselected so bright thumbnails read clearly on light surfaces
        if (ringAlpha < 0.999f)
        {
            var subtleEdge = ArcSpecialParts.WithAlpha(tokens.BorderSubtle, (1f - ringAlpha) * 0.75f);
            dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), ProductGalleryStageMath.ThumbCornerRadius - 0.5f), subtleEdge, new Stroke(1f));
        }

        // Animated 2px accent selection ring (ProductGalleryToken.ThumbRingThickness = 2)
        if (ringAlpha > 0.005f)
        {
            float halfRing = ProductGalleryStageMath.ThumbRingThickness * 0.5f;
            var ringRect = new RoundRect(rect.Inflate(-halfRing), MathF.Max(1f, ProductGalleryStageMath.ThumbCornerRadius - halfRing));
            dc.StrokeRoundRect(
                ringRect,
                ArcSpecialParts.WithAlpha(tokens.Accent, ringAlpha),
                new Stroke(ProductGalleryStageMath.ThumbRingThickness));
        }
    }

    private void PaintCounterPill(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f || _items.Count <= 1)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        string text = FormatCounterText();
        var layout = GetOrCreateCounterLayout(ctx.TextEngine, text, tokens.TextSecondary);

        float textW = MathF.Max(18f, layout.Width);
        float textH = MathF.Max(12f, layout.Height);
        float pillW = MathF.Min(rect.Width, MathF.Ceiling(textW + ProductGalleryStageMath.CounterPadX * 2f));
        float pillH = MathF.Min(rect.Height, MathF.Ceiling(textH + ProductGalleryStageMath.CounterPadY * 2f));
        float pillX = rect.Right - pillW;
        float pillY = rect.Bottom - pillH;
        var pillRect = new Rect(pillX, pillY, pillW, pillH);
        var pillShape = new RoundRect(pillRect, pillH * 0.5f);

        // Resting shadow matching ShadowResting
        var shadow = tokens.IsDark
            ? new BoxShadow(0f, 2f, 8f, 0f, new Color(0f, 0f, 0f, 0.42f))
            : new BoxShadow(0f, 1f, 4f, 0f, new Color(0f, 0f, 0f, 0.12f));
        dc.DrawBoxShadow(pillShape, shadow);

        // SurfaceRaised pill fill + crisp hairline border
        dc.FillRoundRect(pillShape, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(pillRect.Inflate(-0.5f), MathF.Max(1f, pillH * 0.5f - 0.5f)), ArcSpecialParts.WithAlpha(tokens.BorderSubtle, 0.85f), new Stroke(1f));

        float tx = pillX + (pillW - textW) * 0.5f;
        float ty = pillY + (pillH - textH) * 0.5f;
        layout.Paint(dc, new Point(tx, ty));
    }

    private string FormatCounterText()
        => _items.Count > 0
            ? string.Format(CultureInfo.CurrentCulture, "{0} / {1}", _selectedIndex + 1, _items.Count)
            : "";

    private static TextLayout GetOrCreateCounterLayout(TextEngine engine, string text, Color color)
    {
        var cache = s_counterLayoutCache.GetOrCreateValue(engine);
        uint packed = PackColor(color);
        var key = new CounterLayoutKey(text, packed);
        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }
        if (cache.Count > 64)
        {
            cache.Clear();
        }
        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            TextStyle = new TextStyle
            {
                FontSize = 12f,
                FontWeight = FontWeight.Medium,
                Color = color,
            },
        };
        var layout = engine.CreateLayout(text, style, maxWidth: 160f);
        cache[key] = layout;
        return layout;
    }

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }
}
