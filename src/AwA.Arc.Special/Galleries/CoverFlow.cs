using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One cover entry inside <see cref="CoverFlow"/>.</summary>
public sealed class CoverFlowItem
{
    /// <summary>The first line under the centred cover, such as an album or book title.</summary>
    public string Title { get; set; } = "";

    /// <summary>The second line under the centred cover, such as the artist or author.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Optional cover bitmap rendered with UniformToFill cropping and mirrored floor reflection.</summary>
    public Bitmap? Image { get; set; }

    /// <summary>Optional custom vector/typography painter for procedural cover artwork.</summary>
    public Action<DrawingContext, Rect, TextEngine>? Painter { get; set; }

    /// <summary>Optional editorial palette/motif index when neither <see cref="Image"/> nor <see cref="Painter"/> is supplied.</summary>
    public int? PaletteIndex { get; set; }

    /// <summary>Optional accent color override for procedural cover artwork.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Arbitrary caller payload associated with this cover.</summary>
    public object? Tag { get; set; }
}

/// <summary>
/// A row of covers in true 3D perspective: the centred cover faces forward with its title underneath,
/// and covers on either side turn toward it, stacked into the distance with mirrored gradient-faded
/// reflections on the floor. Dragging follows the pointer with rubber-band resistance past the ends;
/// flicking coasts with exponential momentum decay and settles via a critically damped spring.
/// All per-frame motion paints directly on a <see cref="DrawingSurface"/> using
/// <see cref="DrawingContext.PushPerspectiveLayer"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class CoverFlow : Component
{
    /// <summary>Critically damped 0.5s settle spring matching <c>TKCode.Arc.CoverFlowStage.SettleSpring</c>.</summary>
    internal static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(0.5, 0.0);

    private const float TopBreathingPad = 14f;
    private const float BottomNoReflectionPad = 14f;
    private const float CornerRadius = 8f; // ArcDesignTokenKind.RadiusStep8
    private const float DragSlopPx = 5f;
    private const int VelocitySampleCapacity = 6;
    private static readonly Stroke s_rimStroke = new(1f);
    private static readonly GradientStop[] s_reflectionFadeStops =
    [
        new GradientStop(0f, Color.White),
        new GradientStop(1f, Color.Transparent),
    ];

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int?> _selectedIndex = new((int?)null);
    private readonly List<(int Index, double Delta, double AbsD, float Opacity)> _orderScratch = new(16);
    private int _paintVersion;
    private float _cachedFadeTop = float.NaN;
    private float _cachedFadeBottom = float.NaN;
    private Paint _cachedFadePaint;

    private bool _initialized;
    private int? _lastControlledSelected;
    private double _posVal;
    private double _posVel;
    private double _posTarget;

    private bool _dragging;
    private long _dragPointerId = -1;
    private float _dragStartX;
    private double _dragStartPos;
    private bool _dragMoved;
    private readonly (double TimeMs, float X)[] _velSamples = new (double, float)[VelocitySampleCapacity];
    private int _velSampleCount;
    private int _velSampleHead;
    private double _lastSampleMs;

    private IDisposable? _animTimer;
    private IDisposable? _wheelRestTimer;

    // Geometry snapshot from latest paint/layout for exact 3D unprojection hit-testing.
    private IReadOnlyList<CoverFlowItem> _renderedItems = CoverFlowArt.DefaultAlbums;
    private Rect _renderedStageRect;
    private float _renderedCoverW = 180f;
    private float _renderedCoverH = 180f;
    private float _renderedTopPad = TopBreathingPad;

    /// <summary>The covers to show; defaults to the twelve official ArcGallery albums when null or empty.</summary>
    public IReadOnlyList<CoverFlowItem>? Items { get; set; }

    /// <summary>Controlled index of the centred cover; when null, the control manages selection internally.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Initial centred cover index when uncontrolled (default 4, matching official Preview demo).</summary>
    public int DefaultSelectedIndex { get; set; } = 4;

    /// <summary>The width of a cover in px (default 180, clamped to 40..800).</summary>
    public float CoverWidth { get; set; } = 180f;

    /// <summary>A cover's width divided by its height (default 1 for square albums; 0.6667 for 2:3 books).</summary>
    public float CoverAspectRatio { get; set; } = 1f;

    /// <summary>How far the side covers turn in degrees (default 55, clamped to 0..80; 0 lays them flat).</summary>
    public float TiltAngle { get; set; } = 55f;

    /// <summary>Whether the covers stand on a glossy floor with mirrored reflections under them (default true).</summary>
    public bool ShowsReflection { get; set; } = true;

    /// <summary>Distance from the eye to the covers in px (default 650, matching <c>CoverFlowToken.Perspective</c>).</summary>
    public float Perspective { get; set; } = 650f;

    /// <summary>Horizontal spacing between consecutive side covers in px (default 52).</summary>
    public float SideSpacing { get; set; } = 52f;

    /// <summary>Distance from the centred cover to its first neighbour as a share of cover width (default 0.62).</summary>
    public float CenterGap { get; set; } = 0.62f;

    /// <summary>Scale of a turned side cover relative to the centred cover (default 0.86).</summary>
    public float SideScale { get; set; } = 0.86f;

    /// <summary>Height of the floor reflection as a share of the cover's height (default 0.32).</summary>
    public float ReflectionHeight { get; set; } = 0.32f;

    /// <summary>Vertical gap in px between a cover and its reflection (default 3).</summary>
    public float ReflectionGap { get; set; } = 3f;

    /// <summary>Accessible name for the cover stage (default "Covers").</summary>
    public string Label { get; set; } = "Covers";

    /// <summary>Position announcement format; {0} is 1-based position and {1} is cover count.</summary>
    public string ItemNameFormat { get; set; } = "{0} of {1}";

    /// <summary>Whether subtle previous/next chevron buttons flank the caption (default true).</summary>
    public bool ShowNavigationControls { get; set; } = true;

    /// <summary>Raised whenever the centred cover index changes.</summary>
    public Action<int, CoverFlowItem>? OnSelectionChanged { get; set; }

    /// <summary>Raised when the centred cover is clicked/tapped or Enter/Space is pressed.</summary>
    public Action<int, CoverFlowItem>? OnItemInvoked { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The current continuous fractional position of the cover row (for tests and inspection).</summary>
    internal double CurrentPosition => _posVal;

    /// <summary>The current spring target index.</summary>
    internal double TargetPosition => _posTarget;

    protected override void OnUnmount()
    {
        StopTimers();
    }

    private void StopTimers()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _wheelRestTimer?.Dispose();
        _wheelRestTimer = null;
    }

    private float EffectiveCoverWidth => float.IsFinite(CoverWidth) ? Math.Clamp(CoverWidth, 40f, 800f) : 180f;

    private float EffectiveAspectRatio => float.IsFinite(CoverAspectRatio) && CoverAspectRatio > 0f ? CoverAspectRatio : 1f;

    private float EffectiveTiltAngle => float.IsFinite(TiltAngle) ? Math.Clamp(TiltAngle, 0f, 80f) : 55f;

    private float EffectivePerspective => float.IsFinite(Perspective) && Perspective > 1f ? Perspective : 650f;

    private float EffectiveSideSpacing => float.IsFinite(SideSpacing) && SideSpacing >= 1f ? SideSpacing : 52f;

    private float EffectiveCenterGap => float.IsFinite(CenterGap) && CenterGap >= 0f ? CenterGap : 0.62f;

    private float EffectiveSideScale => float.IsFinite(SideScale) ? Math.Clamp(SideScale, 0.2f, 1.5f) : 0.86f;

    private float EffectiveReflectionHeight => float.IsFinite(ReflectionHeight) && ReflectionHeight >= 0f ? ReflectionHeight : 0.32f;

    private float EffectiveReflectionGap => float.IsFinite(ReflectionGap) && ReflectionGap >= 0f ? ReflectionGap : 3f;

    /// <summary>Pixels the pointer travels horizontally to move one cover (<c>CoverFlowStage.Step</c>).</summary>
    private double DragStepPx => Math.Max(16.0, EffectiveSideSpacing * 1.4);

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } custom ? custom : CoverFlowArt.DefaultAlbums;
        int count = items.Count;

        int selected = Math.Clamp(SelectedIndex ?? _selectedIndex.Value ?? DefaultSelectedIndex, 0, count - 1);

        if (!_initialized)
        {
            _initialized = true;
            _lastControlledSelected = SelectedIndex;
            _posVal = selected;
            _posTarget = selected;
            _posVel = 0;
        }
        else if (SelectedIndex.HasValue)
        {
            if (_lastControlledSelected != SelectedIndex)
            {
                _lastControlledSelected = SelectedIndex;
                if (!_dragging)
                {
                    StartSpring(selected, initialVelocity: 0);
                }
            }
        }
        else
        {
            _lastControlledSelected = null;
        }

        float coverW = EffectiveCoverWidth;
        float coverH = coverW / EffectiveAspectRatio;
        float reflH = EffectiveReflectionHeight;
        float reflGap = EffectiveReflectionGap;
        bool showsRefl = ShowsReflection;
        float topPad = TopBreathingPad;
        float stageH = showsRefl
            ? topPad + coverH * (1f + reflH) + reflGap + 6f
            : topPad + coverH + BottomNoReflectionPad;

        _renderedItems = items;
        _renderedCoverW = coverW;
        _renderedCoverH = coverH;
        _renderedTopPad = topPad;

        var surface = new DrawingSurface(ctx => PaintStage(ctx, items, coverW, coverH, topPad, showsRefl))
        {
            Ref = _surfaceRef,
            PaintVersion = ++_paintVersion,
            Measure = mc =>
            {
                float avail = mc.AvailableWidth;
                float naturalW = MathF.Max(560f, coverW * 3.4f);
                float measuredW = float.IsPositiveInfinity(avail)
                    ? naturalW
                    : avail > 0f
                        ? avail
                        : MathF.Max(320f, coverW * 2.1f);
                return new Size(measuredW, stageH);
            },
            Class = "block w-full",
        };

        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Style = FormattableString.Invariant($"height: {stageH:0.##}px;"),
            Class = "relative w-full overflow-hidden rounded-panel cursor-grab select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = e => HandlePointerDown(e),
            OnPointerMove = e => HandlePointerMove(e, count),
            OnPointerUp = e => HandlePointerUp(e, items),
            OnPointerCancel = e => HandlePointerCancel(e, items),
            OnWheel = e => HandleWheel(e, selected, items),
            OnKeyDown = e => HandleKeyDown(e, selected, items),
            Children = [surface],
        };
        stage.Attributes["aria-label"] = Label;
        stage.Attributes["aria-roledescription"] = "cover flow";
        stage.Attributes["aria-valuetext"] = FormatItemAnnouncement(items, selected);
        stage.Attributes["data-slot"] = "arc-cover-flow-stage";

        var current = items[selected];
        var captionChildren = new NodeList(2)
        {
            new UIText(current.Title)
            {
                Class = "text-base font-medium text-foreground truncate",
                Style = "line-height: 1.35;",
            },
        };
        if (!string.IsNullOrEmpty(current.Subtitle))
        {
            captionChildren.Add(new UIText(current.Subtitle)
            {
                Class = "text-sm text-secondary truncate",
                Style = "line-height: 1.35;",
            });
        }

        var caption = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col items-center text-center",
            Style = "gap: 2px;",
            Children = captionChildren,
        };
        caption.Attributes["data-slot"] = "arc-cover-flow-caption";

        Node footer;
        if (ShowNavigationControls)
        {
            var prevBtn = BuildNavButton(
                ArcIcons.ChevronLeft,
                "Previous cover",
                "arc-cover-flow-prev",
                selected > 0,
                () => SelectIndex(selected - 1, items));

            var nextBtn = BuildNavButton(
                ArcIcons.ChevronRight,
                "Next cover",
                "arc-cover-flow-next",
                selected < count - 1,
                () => SelectIndex(selected + 1, items));

            footer = new Div
            {
                Class = "flex w-full items-center justify-center gap-4 px-2",
                Style = "max-width: 440px;",
                Children = [prevBtn, caption, nextBtn],
            };
        }
        else
        {
            footer = caption;
        }

        return ArcSpecialParts.Style(
            new Div
            {
                Class = "flex w-full flex-col items-center",
                Style = "padding: 14px 0 12px 0; gap: 6px;",
                Children = [stage, footer],
            },
            "arc-cover-flow",
            "flex w-full flex-col items-center",
            Class,
            Rest);
    }

    private static UIButton BuildNavButton(
        AwAUI.Svg.SvgDocument icon,
        string ariaLabel,
        string slot,
        bool enabled,
        Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = !enabled,
            Class = "flex size-8 shrink-0 items-center justify-center rounded-full border border-border-subtle bg-surface/80 text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-35 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private string FormatItemAnnouncement(IReadOnlyList<CoverFlowItem> items, int index)
    {
        if (index < 0 || index >= items.Count)
        {
            return string.Empty;
        }

        string position;
        try
        {
            position = string.Format(CultureInfo.CurrentCulture, ItemNameFormat, index + 1, items.Count);
        }
        catch (FormatException)
        {
            position = string.Format(CultureInfo.CurrentCulture, "{0} of {1}", index + 1, items.Count);
        }

        var item = items[index];
        var parts = new List<string>(3);
        if (!string.IsNullOrEmpty(item.Title)) parts.Add(item.Title);
        if (!string.IsNullOrEmpty(item.Subtitle)) parts.Add(item.Subtitle);
        parts.Add(position);
        return string.Join(", ", parts);
    }

    // Selection & physics -----------------------------------------------------------------------------------------

    private void SelectIndex(int index, IReadOnlyList<CoverFlowItem> items, double initialVelocity = 0)
    {
        if (items.Count == 0) return;
        int clamped = Math.Clamp(index, 0, items.Count - 1);
        int previous = Math.Clamp(SelectedIndex ?? _selectedIndex.Peek() ?? DefaultSelectedIndex, 0, items.Count - 1);
        bool changed = clamped != previous;

        if (!SelectedIndex.HasValue)
        {
            _selectedIndex.Value = clamped;
        }

        StartSpring(clamped, initialVelocity);

        if (changed)
        {
            OnSelectionChanged?.Invoke(clamped, items[clamped]);
        }
    }

    private void StartSpring(double target, double initialVelocity)
    {
        _posTarget = target;
        _posVel = initialVelocity;
        _animTimer?.Dispose();
        _animTimer = null;

        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _posVal = target;
            _posVel = 0;
            InvalidateStagePaint();
            return;
        }

        if (Math.Abs(_posVal - _posTarget) < 0.0015 && Math.Abs(_posVel) < 0.005)
        {
            _posVal = _posTarget;
            _posVel = 0;
            InvalidateStagePaint();
            return;
        }

        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted || _dragging) return;

            const double dt = 1.0 / 60.0;
            double x0 = _posVal - _posTarget;
            var (dx, v) = SpringSolver.Evaluate(SettleSpring, x0, _posVel, dt);
            _posVal = _posTarget + dx;
            _posVel = v;

            bool settled = Math.Abs(dx) < 0.0015 && Math.Abs(v) < 0.005;
            if (settled)
            {
                _posVal = _posTarget;
                _posVel = 0;
            }

            InvalidateStagePaint();
            if (!settled)
            {
                ScheduleTick();
            }
        });
    }

    private void InvalidateStagePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // Pointer, wheel & keyboard input -----------------------------------------------------------------------------

    private void HandlePointerDown(PointerEvent e)
    {
        StopTimers();
        _dragging = true;
        _dragMoved = false;
        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragStartPos = _posVal;
        _posVel = 0;
        _velSampleCount = 0;
        _velSampleHead = 0;
        double nowMs = GetEventTimeMs(e);
        _lastSampleMs = nowMs;
        RecordVelocitySample(nowMs, e.Position.X);

        _stageRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void HandlePointerMove(PointerEvent e, int count)
    {
        if (!_dragging || e.PointerId != _dragPointerId || count <= 0) return;

        float dx = e.Position.X - _dragStartX;
        if (MathF.Abs(dx) > DragSlopPx)
        {
            _dragMoved = true;
        }

        double nowMs = GetEventTimeMs(e);
        if (nowMs <= _lastSampleMs)
        {
            nowMs = _lastSampleMs + 16.0;
        }
        _lastSampleMs = nowMs;
        RecordVelocitySample(nowMs, e.Position.X);

        double raw = _dragStartPos - dx / DragStepPx;
        _posVal = CoverFlowProjection.RubberBandClamp(raw, 0.0, Math.Max(0, count - 1), dimension: 3.0);
        InvalidateStagePaint();
    }

    private void HandlePointerUp(PointerEvent e, IReadOnlyList<CoverFlowItem> items)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        FinishDrag(e, items, cancelled: false);
    }

    private void HandlePointerCancel(PointerEvent e, IReadOnlyList<CoverFlowItem> items)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        FinishDrag(e, items, cancelled: true);
    }

    private void FinishDrag(PointerEvent e, IReadOnlyList<CoverFlowItem> items, bool cancelled)
    {
        _dragging = false;
        long pid = _dragPointerId;
        _dragPointerId = -1;
        _stageRef.Current?.ReleasePointerCapture(pid);

        if (items.Count == 0) return;

        if (!cancelled && !_dragMoved && _stageRef.Current is { } stageEl)
        {
            var rect = stageEl.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = stageEl.GetBoundingClientRect();
            var localPoint = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
            int hit = HitTestCover(localPoint);
            if (hit < 0)
            {
                return;
            }

            int current = Math.Clamp(SelectedIndex ?? _selectedIndex.Peek() ?? DefaultSelectedIndex, 0, items.Count - 1);
            if (hit == current && Math.Abs(_posVal - hit) < 0.25)
            {
                OnItemInvoked?.Invoke(hit, items[hit]);
                StartSpring(hit, 0);
            }
            else
            {
                SelectIndex(hit, items);
            }
            return;
        }

        double velocityX = cancelled ? 0.0 : ComputePointerVelocityPxPerSec();
        double velocityCovers = -velocityX / DragStepPx;
        int fromIndex = Math.Clamp((int)Math.Round(_dragStartPos), 0, items.Count - 1);
        int target = CoverFlowProjection.SelectSnapIndex(items.Count, _posVal, velocityCovers, fromIndex);
        SelectIndex(target, items, initialVelocity: velocityCovers);
    }

    private double GetEventTimeMs(PointerEvent e)
    {
        double ts = e.Timestamp.TotalMilliseconds;
        if (ts > 0.0 && double.IsFinite(ts))
        {
            return ts;
        }
        return Root?.Clock?.Now.TotalMilliseconds ?? 0.0;
    }

    private void RecordVelocitySample(double timeMs, float x)
    {
        _velSamples[_velSampleHead] = (timeMs, x);
        _velSampleHead = (_velSampleHead + 1) % VelocitySampleCapacity;
        if (_velSampleCount < VelocitySampleCapacity)
        {
            _velSampleCount++;
        }
    }

    private double ComputePointerVelocityPxPerSec()
    {
        if (_velSampleCount < 2)
        {
            return 0.0;
        }

        int latestIdx = (_velSampleHead - 1 + VelocitySampleCapacity) % VelocitySampleCapacity;
        var latest = _velSamples[latestIdx];
        var oldest = latest;

        for (int i = 1; i < _velSampleCount; i++)
        {
            int idx = (_velSampleHead - 1 - i + VelocitySampleCapacity) % VelocitySampleCapacity;
            var s = _velSamples[idx];
            if (latest.TimeMs - s.TimeMs > 120.0 && i > 1)
            {
                break;
            }
            oldest = s;
        }

        double dtSec = (latest.TimeMs - oldest.TimeMs) / 1000.0;
        if (dtSec < 1e-4)
        {
            return 0.0;
        }
        return (latest.X - oldest.X) / dtSec;
    }

    private void HandleWheel(WheelEvent e, int selected, IReadOnlyList<CoverFlowItem> items)
    {
        if (items.Count == 0 || _dragging) return;

        // Horizontal trackpad pan: smoothly scrub position and snap when wheel rests (140ms).
        if (MathF.Abs(e.DeltaX) > MathF.Abs(e.DeltaY) && MathF.Abs(e.DeltaX) >= 0.5f)
        {
            e.PreventDefault();
            _animTimer?.Dispose();
            _animTimer = null;

            double moved = _posVal + e.DeltaX / DragStepPx;
            _posVal = CoverFlowProjection.RubberBandClamp(moved, 0.0, items.Count - 1, dimension: 1.0);
            InvalidateStagePaint();

            _wheelRestTimer?.Dispose();
            _wheelRestTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(140), () =>
            {
                _wheelRestTimer = null;
                if (!IsMounted || _dragging) return;
                int snapped = Math.Clamp((int)Math.Round(_posVal), 0, items.Count - 1);
                SelectIndex(snapped, items);
            });
            return;
        }

        // Notched vertical wheel: step one cover per notch.
        float notch = MathF.Abs(e.DeltaY) >= 1f ? e.DeltaY : e.DeltaX;
        if (MathF.Abs(notch) < 1f) return;
        e.PreventDefault();
        SelectIndex(selected + Math.Sign(notch), items);
    }

    private void HandleKeyDown(KeyEvent e, int selected, IReadOnlyList<CoverFlowItem> items)
    {
        if (items.Count == 0) return;

        switch (e.Key)
        {
            case "ArrowLeft":
                e.PreventDefault();
                SelectIndex(selected - 1, items);
                break;
            case "ArrowRight":
                e.PreventDefault();
                SelectIndex(selected + 1, items);
                break;
            case "PageUp":
                e.PreventDefault();
                SelectIndex(Math.Max(0, selected - 5), items);
                break;
            case "PageDown":
                e.PreventDefault();
                SelectIndex(Math.Min(items.Count - 1, selected + 5), items);
                break;
            case "Home":
                e.PreventDefault();
                SelectIndex(0, items);
                break;
            case "End":
                e.PreventDefault();
                SelectIndex(items.Count - 1, items);
                break;
            case "Enter" or " ":
                e.PreventDefault();
                OnItemInvoked?.Invoke(selected, items[selected]);
                break;
        }
    }

    // Exact 3D homography hit-testing -----------------------------------------------------------------------------

    /// <summary>
    /// Returns the index of the front-most visible cover drawn at <paramref name="stageLocalPoint"/>,
    /// using the inverse 3×3 planar homography of each cover's perspective matrix; returns -1 if none.
    /// </summary>
    internal int HitTestCover(Point stageLocalPoint)
    {
        var items = _renderedItems;
        if (items.Count == 0 || _renderedStageRect.Width <= 0f || _renderedCoverW <= 0f)
        {
            return -1;
        }

        double pos = _posVal;
        double coverW = _renderedCoverW;
        double coverH = _renderedCoverH;
        double centerGap = EffectiveCenterGap;
        double spacing = EffectiveSideSpacing;
        double tilt = EffectiveTiltAngle;
        double sideScale = EffectiveSideScale;
        double perspective = EffectivePerspective;

        double stageCenterX = _renderedStageRect.X + _renderedStageRect.Width * 0.5;
        double destCenterY = _renderedStageRect.Y + _renderedTopPad + coverH * 0.5;
        double reach = ComputeVisibilityReach(_renderedStageRect.Width, coverW, centerGap, spacing, tilt, sideScale);

        int best = -1;
        double bestDistance = double.PositiveInfinity;

        for (int i = 0; i < items.Count; i++)
        {
            double d = i - pos;
            double a = Math.Abs(d);
            if (a >= bestDistance) continue;

            double opacity = a > reach + 1.0 ? 0.0 : Math.Clamp(reach + 1.0 - a, 0.0, 1.0);
            if (opacity <= 0.01) continue;

            var (offsetX, yaw, scale) = CoverFlowProjection.Pose(d, coverW, centerGap, spacing, tilt, sideScale);
            var matrix = CoverFlowProjection.CoverMatrix4x4(
                coverW,
                coverH,
                stageCenterX + offsetX,
                destCenterY,
                scale,
                yaw,
                perspective);

            if (CoverFlowProjection.TryUnproject(in matrix, stageLocalPoint, out var local)
                && local.X >= 0f && local.X <= coverW
                && local.Y >= 0f && local.Y <= coverH)
            {
                best = i;
                bestDistance = a;
            }
        }

        return best;
    }

    /// <summary>
    /// Computes how many side covers fit inside the stage width so outermost covers fade smoothly to zero
    /// before touching the horizontal clip boundary.
    /// </summary>
    private static double ComputeVisibilityReach(
        double stageWidth,
        double coverW,
        double centerGap,
        double spacing,
        double tiltDegrees,
        double sideScale)
    {
        double half = stageWidth * 0.5;
        double sideHalfProjectedW = coverW * sideScale * Math.Cos(tiltDegrees * Math.PI / 180.0) * 0.5;
        return Math.Max(1.0, (half - sideHalfProjectedW - centerGap * coverW) / spacing);
    }

    // 3D Perspective Painting -------------------------------------------------------------------------------------

    private void PaintStage(
        DrawingSurfacePaintContext ctx,
        IReadOnlyList<CoverFlowItem> items,
        float coverW,
        float coverH,
        float topPad,
        bool showsReflection)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f || items.Count == 0)
        {
            return;
        }

        _renderedStageRect = rect;
        _renderedItems = items;
        _renderedCoverW = coverW;
        _renderedCoverH = coverH;
        _renderedTopPad = topPad;

        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = tokens.IsDark;

        double pos = _posVal;
        double centerGap = EffectiveCenterGap;
        double spacing = EffectiveSideSpacing;
        double tilt = EffectiveTiltAngle;
        double sideScale = EffectiveSideScale;
        double perspective = EffectivePerspective;
        float reflRatio = EffectiveReflectionHeight;
        float reflGap = EffectiveReflectionGap;
        float reflOpacity = showsReflection ? (isDark ? 0.32f : 0.26f) : 0f;
        float maxShade = isDark ? 0.45f : 0.30f;
        bool isBook = coverW / coverH < 0.85f;

        double reach = ComputeVisibilityReach(rect.Width, coverW, centerGap, spacing, tilt, sideScale);

        // Collect visible covers and sort back-to-front by distance from centre (painter's algorithm).
        var order = _orderScratch;
        order.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            double d = i - pos;
            double a = Math.Abs(d);
            double op = a > reach + 1.0 ? 0.0 : Math.Clamp(reach + 1.0 - a, 0.0, 1.0);
            if (op > 0.002)
            {
                order.Add((i, d, a, (float)op));
            }
        }
        order.Sort(static (x, y) => y.AbsD.CompareTo(x.AbsD));

        double stageCenterX = rect.X + rect.Width * 0.5;
        double destCenterY = rect.Y + topPad + coverH * 0.5;
        float reflH = showsReflection && reflRatio > 0f ? coverH * reflRatio : 0f;
        float totalLocalH = reflH > 0f ? coverH + reflGap + reflH : coverH;
        var faceRect = new Rect(0f, 0f, coverW, coverH);
        var faceRR = new RoundRect(faceRect, CornerRadius);
        var layerBounds = new Rect(-1f, -1f, coverW + 2f, totalLocalH + 2f);
        var rimRR = new RoundRect(faceRect.Inflate(-0.5f), CornerRadius);

        Color rimColor = isDark
            ? new Color(1f, 1f, 1f, 0.14f)
            : new Color(0f, 0f, 0f, 0.09f);

        Rect reflRect = default;
        RoundRect reflRR = default;
        if (reflOpacity > 0f && reflH > 0f)
        {
            reflRect = new Rect(0f, coverH + reflGap, coverW, reflH);
            reflRR = new RoundRect(reflRect, CornerRadius);
            if (_cachedFadeTop != reflRect.Top || _cachedFadeBottom != reflRect.Bottom)
            {
                _cachedFadeTop = reflRect.Top;
                _cachedFadeBottom = reflRect.Bottom;
                _cachedFadePaint = new Paint(
                    new LinearGradientBrush(
                        new Point(0f, reflRect.Top),
                        new Point(0f, reflRect.Bottom),
                        s_reflectionFadeStops),
                    BlendMode.DstIn);
            }
        }

        for (int k = 0; k < order.Count; k++)
        {
            var entry = order[k];
            var (offsetX, yaw, scale) = CoverFlowProjection.Pose(entry.Delta, coverW, centerGap, spacing, tilt, sideScale);
            var matrix = CoverFlowProjection.CoverMatrix4x4(
                coverW,
                coverH,
                stageCenterX + offsetX,
                destCenterY,
                scale,
                yaw,
                perspective);

            float shade = (float)(Math.Min(1.0, entry.AbsD) * maxShade);
            var item = items[entry.Index];

            dc.PushPerspectiveLayer(
                in matrix,
                new LayerOptions(entry.Opacity, BlendMode.SrcOver, layerBounds),
                backfaceHidden: false);

            // 1. Cover face (clipped to 8px rounded rectangle) + angle-dependent darkening shade.
            dc.Save();
            dc.ClipRoundRect(in faceRR);
            CoverFlowArt.PaintCoverFace(dc, faceRect, item, entry.Index, isBook, ctx.TextEngine);
            if (shade > 0.002f)
            {
                dc.FillRect(faceRect, new Color(0f, 0f, 0f, shade));
            }
            dc.Restore();

            // Subtle 1px hairline border so dark covers stay legible on dark surfaces and pale covers on light.
            dc.StrokeRoundRect(in rimRR, rimColor, s_rimStroke);

            // 2. Mirrored floor reflection (upside-down bottom strip faded smoothly to transparent).
            if (reflOpacity > 0f && reflH > 0f)
            {
                dc.PushLayer(new LayerOptions(reflOpacity, BlendMode.SrcOver, reflRect));

                dc.Save();
                dc.ClipRoundRect(in reflRR);
                dc.Transform(new Matrix3x2(1f, 0f, 0f, -1f, 0f, 2f * coverH + reflGap));
                CoverFlowArt.PaintCoverFace(dc, faceRect, item, entry.Index, isBook, ctx.TextEngine);
                if (shade > 0.002f)
                {
                    dc.FillRect(faceRect, new Color(0f, 0f, 0f, shade));
                }
                dc.Restore();

                dc.FillRect(reflRect, _cachedFadePaint);

                dc.PopLayer();
            }

            dc.PopLayer();
        }
    }
}
