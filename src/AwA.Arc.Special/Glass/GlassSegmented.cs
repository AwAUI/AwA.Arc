using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One selectable option inside <see cref="GlassSegmented"/>.</summary>
public sealed class GlassSegment
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Icon { get; set; }
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// A segmented control on frosted glass: a row of options on a translucent pill track that blurs what lies behind it
/// (<see cref="DrawingContext.DrawBackdrop"/>) with a 1px directional specular rim and pointer sheen.
/// The selection is a brighter glass lens whose leading and trailing edges spring independently
/// (<see cref="GlassLensMotion.LeadSpring"/> and <see cref="GlassLensMotion.TrailSpring"/>) so it stretches toward its
/// new segment and draws together as it lands. Pressing the selected segment swells the lens; dragging scrubs smoothly
/// across variable-width segments and selects the nearest option on release. Supports Arrows/Home/End (wrapping, skipping
/// disabled segments, roving TabIndex), <see cref="NoBackdrop"/>, <see cref="ReduceTransparency"/>, and Reduced/Off motion
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class GlassSegmented : Component
{
    /// <summary>Pointer travel threshold (px) before a press on the selected segment becomes a lens drag.</summary>
    public const double DragSlop = 4.0;

    private static readonly IReadOnlyList<GlassSegment> s_defaultSegments =
    [
        new GlassSegment { Value = "day", Label = "Day" },
        new GlassSegment { Value = "week", Label = "Week" },
        new GlassSegment { Value = "month", Label = "Month" },
        new GlassSegment { Value = "year", Label = "Year" },
    ];

    private readonly Ref<Element> _trackRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly List<Ref<Element>> _segRefs = new();
    private readonly State<int> _selectedState = new(0);
    private readonly GlassLensMotion _motion = new();

    private IReadOnlyList<GlassSegment> _currentSegments = s_defaultSegments;
    private IReadOnlyList<string>? _cachedItemsSource;
    private IReadOnlyList<GlassSegment>? _cachedItemsSegments;

    private bool _initialized;
    private int _internalSelected;
    private int? _lastPropSelected;
    private int _currentSelected;
    private int _lastSyncedSelected = -1;
    private int _underLens = -1;

    private bool _isPointerOver;
    private long _activePointerId = -1;
    private int _pressIndex = -1;
    private double _pressLocalX;
    private bool _dragging;

    private IDisposable? _animTimer;

    /// <summary>Explicit segment definitions (label, optional icon, enabled state).</summary>
    public IReadOnlyList<GlassSegment>? Segments { get; set; }

    /// <summary>Convenience string items list (mirrors <c>ItemsSource</c>); used when <see cref="Segments"/> is not provided.</summary>
    public IReadOnlyList<string>? Items { get; set; }

    /// <summary>Controlled or initial selected segment index. Animates smoothly when updated externally.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Initial selected segment index when uncontrolled and <see cref="SelectedIndex"/> is null (default 0).</summary>
    public int DefaultSelectedIndex { get; set; }

    /// <summary>Accessible label for the segmented tab list.</summary>
    public string Label { get; set; } = "Glass segmented control";

    /// <summary>Invoked when a usable segment is selected by click, drag release, or keyboard navigation.</summary>
    public Action<int, GlassSegment>? OnSelect { get; set; }

    /// <summary>Disables the entire segmented control (renders at 0.5 opacity and blocks interaction).</summary>
    public bool Disabled { get; set; }

    /// <summary>Backdrop blur radius in px (default 22, matching <c>GlassPaneToken.BlurRadius</c>).</summary>
    public double BlurRadius { get; set; } = GlassSegmentedMaterial.DefaultBlurRadius;

    /// <summary>Pointer sheen and localized rim glow intensity (0..1; default 1).</summary>
    public double SheenIntensity { get; set; } = 1.0;

    /// <summary>How far the selection lens swells on every side while pressed or dragged, in px (default 2).</summary>
    public double LensSwell { get; set; } = GlassSegmentedMaterial.DefaultLensSwell;

    /// <summary>
    /// When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so
    /// whatever lies behind the track shows through sharp.
    /// </summary>
    public bool NoBackdrop { get; set; }

    /// <summary>
    /// When true, renders an opaque track (<c>SurfaceRaised</c> + <c>Border</c>) and opaque lens
    /// (<c>Surface</c> + <c>BorderStrong</c>) with no blur and no sheen.
    /// </summary>
    public bool ReduceTransparency { get; set; }

    /// <summary>Additional CSS classes merged onto the root track element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while the blurred backdrop shows through the glass track.</summary>
    public bool IsFrosted => !NoBackdrop && !ReduceTransparency;

    /// <summary>True under <see cref="ReduceTransparency"/>: opaque track and lens.</summary>
    public bool IsSolid => ReduceTransparency;

    /// <summary>True while a pointer is actively dragging the selection lens.</summary>
    public bool IsDragging => _dragging;

    /// <summary>The segment currently under the lens (either the selected segment or the nearest segment while dragging).</summary>
    public int UnderLensIndex => _underLens;

    /// <summary>The active selected segment index.</summary>
    public int ActiveSelectedIndex => _currentSelected;

    internal Rect CurrentLensRect => _motion.CurrentRect;
    internal double CurrentLensOpacity => _motion.CurrentOpacity;
    internal double CurrentLensLift => _motion.CurrentLift;
    internal double CurrentSheenAlpha => _motion.SheenAlpha;

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _activePointerId = -1;
        _pressIndex = -1;
        _dragging = false;
        _isPointerOver = false;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var segments = ResolveSegments();
        _currentSegments = segments;
        EnsureSegmentRefs(segments.Count);

        // Read state so uncontrolled selection updates trigger a clean single rebuild of selection attributes.
        int stateSelected = _selectedState.Value;

        if (!_initialized)
        {
            _initialized = true;
            _lastPropSelected = SelectedIndex;
            _internalSelected = ResolveUsableIndex(SelectedIndex ?? DefaultSelectedIndex, segments);
            _underLens = _internalSelected;
        }
        else if (SelectedIndex != _lastPropSelected)
        {
            _lastPropSelected = SelectedIndex;
            if (SelectedIndex is { } nextProp)
            {
                _internalSelected = ResolveUsableIndex(nextProp, segments);
            }
        }
        else if (SelectedIndex is null)
        {
            _internalSelected = ResolveUsableIndex(stateSelected, segments);
        }

        int selected = (SelectedIndex is { } controlled && OnSelect is not null)
            ? ResolveUsableIndex(controlled, segments)
            : ResolveUsableIndex(_internalSelected, segments);

        _currentSelected = selected;
        if (!_dragging)
        {
            _underLens = selected;
        }

        UseEffect(() =>
        {
            if (!_dragging)
            {
                SyncLensToSelected(animate: _lastSyncedSelected >= 0 && _lastSyncedSelected != selected);
            }
            if (ReduceTransparency || tokens.MotionLevel != ArcMotionLevel.Full)
            {
                _motion.PointSheenAt(null, allowSheen: false, tokens.MotionLevel);
                _motion.SetLifted(false, tokens.MotionLevel);
            }
            InvalidateSurface();
            return null;
        }, selected, segments.Count, Disabled, NoBackdrop, ReduceTransparency, BlurRadius, SheenIntensity, LensSwell, tokens.IsDark, tokens.MotionLevel);

        float bleed = GlassSegmentedMaterial.SurfaceBleed;
        var surface = new DrawingSurface(PaintTrackAndLens)
        {
            Ref = _surfaceRef,
            ClipToBounds = false,
            AlwaysRepaint = true,
            Class = "pointer-events-none absolute block",
            Style = FormattableString.Invariant($"left: -{bleed:0}px; top: -{bleed:0}px; right: -{bleed:0}px; bottom: -{bleed:0}px;"),
        };
        surface.Attributes["data-slot"] = "arc-glass-segmented-pane";

        int tabStopIndex = IsUsable(selected) ? selected : StepUsable(-1, 1, segments);
        var row = new Div
        {
            Class = "relative z-10 flex items-center",
            Style = FormattableString.Invariant($"gap: {GlassSegmentedMaterial.SegmentGap:0}px;"),
        };

        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            bool segEnabled = !Disabled && seg.IsEnabled;
            bool isSelected = i == selected;
            bool isUnderLens = i == _underLens;

            var inner = new NodeList(seg.Icon is not null ? 2 : 1);
            if (seg.Icon is not null)
            {
                inner.Add(ArcSpecialParts.Glyph(seg.Icon, "size-4 shrink-0 pointer-events-none"));
            }
            if (!string.IsNullOrEmpty(seg.Label))
            {
                inner.Add(new UIText(seg.Label) { Class = "whitespace-nowrap pointer-events-none" });
            }

            string fgClass = !segEnabled
                ? "text-muted cursor-not-allowed"
                : (isSelected || isUnderLens)
                    ? "text-foreground cursor-pointer"
                    : "text-secondary hover:text-foreground cursor-pointer";

            var btn = new UIButton
            {
                Ref = _segRefs[i],
                Disabled = !segEnabled,
                TabIndex = segEnabled && i == tabStopIndex ? 0 : -1,
                Style = FormattableString.Invariant(
                    $"min-height: {GlassSegmentedMaterial.SegmentHeight:0}px; padding: 0 {GlassSegmentedMaterial.SegmentHorizontalPadding:0}px; gap: {GlassSegmentedMaterial.IconGap:0}px; font-size: var(--arc-type-sm); border-radius: var(--arc-radius-pill);"),
                Class = ArcSpecialParts.Cn(
                    "relative inline-flex items-center justify-center font-medium select-none outline-none transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring",
                    fgClass),
                Children = inner,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "tab";
            btn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            btn.Attributes["data-selected"] = isSelected ? "true" : "false";
            btn.Attributes["data-under-lens"] = isUnderLens ? "true" : "false";
            btn.Attributes["data-disabled"] = segEnabled ? "false" : "true";
            btn.Attributes["data-slot"] = "arc-glass-segmented-segment";
            row.Children.Add(btn);
        }

        string trackStyle = FormattableString.Invariant(
            $"padding: {GlassSegmentedMaterial.TrackInset:0}px; border-radius: var(--arc-radius-pill);{(Disabled ? $" opacity: {GlassSegmentedMaterial.DisabledOpacity:0.##};" : "")}");

        var track = new Div
        {
            Ref = _trackRef,
            Role = Role.TabList,
            TabIndex = -1,
            Style = trackStyle,
            OnPointerEnter = HandlePointerEnter,
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnPointerLeave = HandlePointerLeave,
            OnKeyDown = HandleKeyDown,
            Children = [surface, row],
        };
        track.Attributes["aria-label"] = Label;
        track.Attributes["aria-disabled"] = Disabled ? "true" : "false";

        var styled = ArcSpecialParts.Style(
            track,
            "arc-glass-segmented",
            ArcSpecialParts.Cn(
                "relative inline-flex items-center select-none outline-none",
                Disabled ? "cursor-default" : "cursor-pointer"),
            Class,
            Rest);
        styled.Attributes["data-frosted"] = IsFrosted ? "true" : "false";
        styled.Attributes["data-solid"] = IsSolid ? "true" : "false";
        styled.Attributes["data-dragging"] = _dragging ? "true" : "false";
        return styled;
    }

    private void PaintTrackAndLens(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        float bleed = GlassSegmentedMaterial.SurfaceBleed;
        Rect trackRect = ctx.ContentBox.Inflate(-bleed);
        if (trackRect.Width <= 1f || trackRect.Height <= 1f)
        {
            trackRect = ctx.ContentBox;
        }

        // First paint or post-layout resize sync (runs after layout so exact variable-width segment bounds exist on Frame 1).
        if (!_dragging && TryGetSegmentLocalRect(_currentSelected, out var selectedRect))
        {
            if (!_motion.HasTarget)
            {
                _motion.MoveTo(selectedRect, animate: false, ArcMotionLevel.Off);
                _lastSyncedSelected = _currentSelected;
            }
            else if (!_motion.IsLensMoving)
            {
                if (_lastSyncedSelected != _currentSelected)
                {
                    _lastSyncedSelected = _currentSelected;
                    _motion.MoveTo(selectedRect, animate: true, tokens.MotionLevel);
                    EnsureAnim();
                }
                else
                {
                    var target = _motion.TargetRect;
                    if (MathF.Abs(selectedRect.Left - target.Left) > 0.25f
                        || MathF.Abs(selectedRect.Right - target.Right) > 0.25f
                        || MathF.Abs(selectedRect.Top - target.Top) > 0.25f
                        || MathF.Abs(selectedRect.Height - target.Height) > 0.25f)
                    {
                        _motion.MoveTo(selectedRect, animate: false, ArcMotionLevel.Off);
                    }
                }
            }
        }

        GlassSegmentedOptics.PaintTrackAndLens(
            ctx.DrawingContext,
            trackRect,
            (float)SanitizeBlurRadius(BlurRadius),
            isFrosted: IsFrosted,
            isSolid: IsSolid,
            sheenTrackLocal: _motion.SheenPosition,
            sheenAlpha: (float)_motion.SheenAlpha,
            sheenIntensity: (float)SanitizeSheenIntensity(SheenIntensity),
            hasLens: _motion.HasTarget,
            lensTrackLocal: _motion.CurrentRect,
            lensOpacity: (float)_motion.CurrentOpacity,
            lensLift: (float)_motion.CurrentLift,
            lensSwell: (float)SanitizeLensSwell(LensSwell),
            tokens: tokens);
    }

    private IReadOnlyList<GlassSegment> ResolveSegments()
    {
        if (Segments is { Count: > 0 } custom)
        {
            return custom;
        }
        if (Items is { Count: > 0 } items)
        {
            if (!ReferenceEquals(_cachedItemsSource, items) || _cachedItemsSegments is null)
            {
                var list = new GlassSegment[items.Count];
                for (int i = 0; i < items.Count; i++)
                {
                    string text = items[i] ?? "";
                    list[i] = new GlassSegment { Value = text, Label = text };
                }
                _cachedItemsSource = items;
                _cachedItemsSegments = list;
            }
            return _cachedItemsSegments;
        }
        return s_defaultSegments;
    }

    private void EnsureSegmentRefs(int count)
    {
        while (_segRefs.Count < count)
        {
            _segRefs.Add(new Ref<Element>());
        }
    }

    private bool IsUsable(int index)
        => !Disabled && index >= 0 && index < _currentSegments.Count && _currentSegments[index].IsEnabled;

    private static int ResolveUsableIndex(int desired, IReadOnlyList<GlassSegment> segments)
    {
        if (segments.Count == 0) return 0;
        int clamped = Math.Clamp(desired, 0, segments.Count - 1);
        if (segments[clamped].IsEnabled) return clamped;
        for (int i = 0; i < segments.Count; i++)
        {
            if (segments[i].IsEnabled) return i;
        }
        return clamped;
    }

    private int StepUsable(int from, int direction, IReadOnlyList<GlassSegment> segments)
    {
        int count = segments.Count;
        if (Disabled || count == 0) return -1;
        bool wraps = from >= 0 && from < count;
        int idx = from;
        for (int n = 0; n < count; n++)
        {
            idx += direction;
            if (idx < 0 || idx >= count)
            {
                if (!wraps) return -1;
                idx = idx < 0 ? count - 1 : 0;
            }
            if (segments[idx].IsEnabled)
            {
                return idx;
            }
        }
        return -1;
    }

    private bool TryGetTrackLocalPoint(Point viewportPoint, out Point localPoint)
    {
        localPoint = default;
        if (_trackRef.Current is not { } trackEl) return false;
        var rect = GetElementRect(trackEl);
        if (rect.Width <= 0f || rect.Height <= 0f) return false;
        localPoint = new Point(viewportPoint.X - rect.Left, viewportPoint.Y - rect.Top);
        return true;
    }

    private bool TryGetSegmentLocalRect(int index, out Rect localRect)
    {
        localRect = default;
        if (index < 0 || index >= _currentSegments.Count || index >= _segRefs.Count) return false;
        if (_trackRef.Current is not { } trackEl || _segRefs[index].Current is not { } segEl) return false;
        var trackRect = GetElementRect(trackEl);
        var segRect = GetElementRect(segEl);
        if (trackRect.Width <= 0f || segRect.Width <= 0f || segRect.Height <= 0f) return false;
        localRect = new Rect(
            segRect.Left - trackRect.Left,
            segRect.Top - trackRect.Top,
            segRect.Width,
            segRect.Height);
        return true;
    }

    private static Rect GetElementRect(Element el)
    {
        var r = el.BoundingRect;
        if (!r.IsFinite || r.Width <= 0f || r.Height <= 0f)
        {
            r = el.GetBoundingClientRect();
        }
        return r;
    }

    private int HitIndex(double localX)
    {
        for (int i = 0; i < _currentSegments.Count; i++)
        {
            if (TryGetSegmentLocalRect(i, out var rect) && localX >= rect.Left && localX < rect.Right)
            {
                return IsUsable(i) ? i : -1;
            }
        }
        return -1;
    }

    private int NearestIndex(double localX)
    {
        int best = -1;
        double bestDist = double.MaxValue;
        for (int i = 0; i < _currentSegments.Count; i++)
        {
            if (IsUsable(i) && TryGetSegmentLocalRect(i, out var rect))
            {
                double d = Math.Abs(rect.Center.X - localX);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
        }
        return best;
    }

    /// <summary>
    /// Exact port of <c>GlassLensTrack.DragRect(x)</c>: centers the lens on the pointer clamped between the first
    /// and last usable segments, smoothly blending width between neighboring variable-width segments.
    /// </summary>
    private bool TryComputeDragRect(double localX, out Rect dragRect)
    {
        dragRect = default;
        Rect? first = null;
        Rect? last = null;
        Rect? before = null;
        Rect? after = null;

        for (int i = 0; i < _currentSegments.Count; i++)
        {
            if (!IsUsable(i) || !TryGetSegmentLocalRect(i, out var rect))
            {
                continue;
            }
            first ??= rect;
            last = rect;
            if (rect.Center.X <= localX)
            {
                before = rect;
            }
            else
            {
                after ??= rect;
            }
        }

        if (first is not { } start || last is not { } end)
        {
            return false;
        }

        double center = Math.Clamp(localX, start.Center.X, end.Center.X);
        var from = before ?? start;
        var to = after ?? end;
        double span = to.Center.X - from.Center.X;
        double t = span > 0.5 ? Math.Clamp((center - from.Center.X) / span, 0.0, 1.0) : 0.0;
        double width = from.Width + (to.Width - from.Width) * t;
        var near = t < 0.5 ? from : to;
        dragRect = new Rect((float)(center - width * 0.5), near.Top, (float)width, near.Height);
        return true;
    }

    private void SetUnderLensDirect(int index)
    {
        bool changed = _underLens != index;
        _underLens = index;
        var tokens = ArcThemeManager.PeekTokens();
        string fgCss = ArcSpecialParts.CssColor(tokens.Foreground);
        for (int i = 0; i < _currentSegments.Count && i < _segRefs.Count; i++)
        {
            if (_segRefs[i].Current is not { } segEl) continue;
            bool under = i == index && IsUsable(i);
            if (changed)
            {
                segEl.SetAttributeOverride("data-under-lens", under ? "true" : "false");
            }
            // Only apply inline color override during active drag-scrubbing; at rest Tailwind classes track Light/Dark themes.
            segEl.SetStyleOverride("color", _dragging && under ? fgCss : null);
        }
    }

    private void HandlePointerEnter(PointerEvent e)
    {
        if (Disabled || e.PointerType == PointerType.Touch) return;
        _isPointerOver = true;
        UpdateSheen(e.Position);
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (Disabled || _activePointerId >= 0) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        if (!TryGetTrackLocalPoint(e.Position, out var local)) return;

        int index = HitIndex(local.X);
        if (index < 0) return;

        _activePointerId = e.PointerId;
        _pressIndex = index;
        _pressLocalX = local.X;
        _dragging = false;
        _trackRef.Current?.SetPointerCapture(e.PointerId);

        if (index == _currentSelected)
        {
            _motion.SetLifted(true, ArcThemeManager.Peek().MotionLevel);
            EnsureAnim();
        }

        if (index < _segRefs.Count)
        {
            _segRefs[index].Current?.Focus();
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (Disabled) return;
        if (_isPointerOver || e.PointerId == _activePointerId)
        {
            UpdateSheen(e.Position);
        }

        if (e.PointerId != _activePointerId) return;
        if (!TryGetTrackLocalPoint(e.Position, out var local)) return;

        var motionLevel = ArcThemeManager.Peek().MotionLevel;
        if (!_dragging)
        {
            // Only the selected segment carries the lens; pressing another segment is a tap that selects on release.
            if (_pressIndex != _currentSelected || Math.Abs(local.X - _pressLocalX) < DragSlop)
            {
                return;
            }
            _dragging = true;
            _trackRef.Current?.SetAttributeOverride("data-dragging", "true");
            _motion.SetLifted(true, motionLevel);
        }

        if (TryComputeDragRect(local.X, out var dragRect))
        {
            _motion.DragTo(dragRect, motionLevel);
            SetUnderLensDirect(NearestIndex(dragRect.Center.X));
            EnsureAnim();
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (e.PointerId != _activePointerId) return;
        bool wasDragging = _dragging;
        int pressIndex = _pressIndex;
        int target = -1;

        if (wasDragging)
        {
            target = NearestIndex(_motion.CurrentCenterX);
        }
        else if (TryGetTrackLocalPoint(e.Position, out var local))
        {
            target = HitIndex(local.X) == pressIndex ? pressIndex : -1;
        }

        FinishPointerGesture(e.PointerId);

        if (target >= 0 && target != _currentSelected)
        {
            SelectSegment(target, moveFocus: false);
        }
        else
        {
            SetUnderLensDirect(_currentSelected);
            SyncLensToSelected(animate: true);
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (e.PointerId != _activePointerId) return;
        FinishPointerGesture(e.PointerId);
        SetUnderLensDirect(_currentSelected);
        SyncLensToSelected(animate: true);
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return;
        _isPointerOver = false;
        _motion.PointSheenAt(null, allowSheen: !ReduceTransparency && SanitizeSheenIntensity(SheenIntensity) > 0.0, ArcThemeManager.Peek().MotionLevel);
        EnsureAnim();
    }

    private void FinishPointerGesture(long pointerId)
    {
        _activePointerId = -1;
        _pressIndex = -1;
        _dragging = false;
        _trackRef.Current?.SetAttributeOverride("data-dragging", "false");
        _trackRef.Current?.ReleasePointerCapture(pointerId);
        _motion.SetLifted(false, ArcThemeManager.Peek().MotionLevel);
        EnsureAnim();
    }

    private void UpdateSheen(Point viewportPos)
    {
        if (!TryGetTrackLocalPoint(viewportPos, out var local)) return;
        bool allow = !ReduceTransparency && SanitizeSheenIntensity(SheenIntensity) > 0.0;
        _motion.PointSheenAt(local, allow, ArcThemeManager.Peek().MotionLevel);
        EnsureAnim();
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (Disabled || e.Modifiers != KeyModifiers.None || _currentSegments.Count == 0)
        {
            return;
        }

        int next = e.Key switch
        {
            "ArrowRight" => StepUsable(_currentSelected, 1, _currentSegments),
            "ArrowLeft" => StepUsable(_currentSelected, -1, _currentSegments),
            "ArrowDown" => StepUsable(_currentSelected, 1, _currentSegments),
            "ArrowUp" => StepUsable(_currentSelected, -1, _currentSegments),
            "Home" => StepUsable(-1, 1, _currentSegments),
            "End" => StepUsable(_currentSegments.Count, -1, _currentSegments),
            _ => -2,
        };
        if (next == -2) return;

        e.PreventDefault();
        if (next < 0) return;

        SelectSegment(next, moveFocus: true);
    }

    private void SelectSegment(int index, bool moveFocus)
    {
        if (!IsUsable(index)) return;

        _internalSelected = index;
        _currentSelected = index;
        SetUnderLensDirect(index);
        SyncLensToSelected(animate: true);

        bool strictlyControlled = SelectedIndex.HasValue && OnSelect is not null;
        if (!strictlyControlled)
        {
            _selectedState.Value = index;
        }

        if (moveFocus && index < _segRefs.Count)
        {
            _segRefs[index].Current?.Focus();
        }

        OnSelect?.Invoke(index, _currentSegments[index]);
    }

    private void SyncLensToSelected(bool animate)
    {
        if (_dragging) return;
        if (!TryGetSegmentLocalRect(_currentSelected, out var target))
        {
            return;
        }

        _lastSyncedSelected = _currentSelected;
        if (_motion.HasTarget && RectEquals(_motion.TargetRect, target))
        {
            EnsureAnim();
            return;
        }

        _motion.MoveTo(target, animate, ArcThemeManager.Peek().MotionLevel);
        EnsureAnim();
    }

    private static bool RectEquals(Rect a, Rect b)
        => MathF.Abs(a.Left - b.Left) < 0.25f
        && MathF.Abs(a.Top - b.Top) < 0.25f
        && MathF.Abs(a.Width - b.Width) < 0.25f
        && MathF.Abs(a.Height - b.Height) < 0.25f;

    private void EnsureAnim()
    {
        var motionLevel = ArcThemeManager.Peek().MotionLevel;
        if (motionLevel == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _motion.SnapAll();
            InvalidateSurface();
            return;
        }

        if (!_motion.NeedsTick)
        {
            InvalidateSurface();
            return;
        }

        InvalidateSurface();
        if (_animTimer is not null) return;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;

            const double dt = 1.0 / 60.0;
            bool active = _motion.Step(dt);
            InvalidateSurface();

            if (active)
            {
                ScheduleTick();
            }
        });
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private static double SanitizeBlurRadius(double v)
        => double.IsFinite(v) ? Math.Max(0.0, v) : GlassSegmentedMaterial.DefaultBlurRadius;

    private static double SanitizeSheenIntensity(double v)
        => double.IsFinite(v) ? Math.Clamp(v, 0.0, 1.0) : 1.0;

    private static double SanitizeLensSwell(double v)
        => double.IsFinite(v) ? Math.Clamp(v, 0.0, 12.0) : GlassSegmentedMaterial.DefaultLensSwell;
}
