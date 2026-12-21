using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Segmented circular donut ring chart ported 1:1 from official <c>TKCode.Arc/Charts/DonutChart</c>.
/// Features exact parallel-gapped annular sectors with rounded fillets, staggered spring sweep reveal,
/// radial pop-out (+4px lift &amp; +2px growth) with sibling dimming on hover/focus, rolling-drum centered live
/// metric readout (Total ↔ active slice value, share &amp; label), automatic "Other" grouping of small parts,
/// synchronized retained <see cref="DonutChartLegend"/> with toggle/select modes and last-visible-slice protection,
/// polar annulus hit testing, keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance,
/// and retained <see cref="DrawingSurface"/> rendering with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class DonutChart : Component
{
    private readonly DonutChartEngine _engine = new();
    private readonly DonutChartRenderer _renderer = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _ringSurfaceRef = new();

    private DonutChartLegend? _legend;
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Action<DrawingSurfacePaintContext>? _paintRingDelegate;
    private Action<Rect, float>? _ringBoxChangedDelegate;
    private Rect _ringBox;

    private bool _ringFocused;
    private bool _ringFocusVisible;
    private bool _lastHitCursor;
    private string? _ringPressedKey;
    private int _ringPaintVersion;

    // Prop change snapshots (plain fields — zero State writes inside Build!)
    private bool _initialized;
    private IReadOnlyList<ChartDatum>? _lastDataRef;
    private int _lastDataCount = -1;
    private int _lastDataHash;
    private string? _lastPropActiveKey;
    private bool _hasLastPropActiveKey;
    private IReadOnlyList<string>? _lastPropHiddenRef;
    private int _lastPropHiddenHash;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private float _lastSize;
    private float _lastThickness;

    // ---- Public API (100% backward compatible + full official TKCode.Arc API) -----------------

    /// <summary>Segments rendered around the ring (labels, numeric values, and optional color overrides).</summary>
    public IReadOnlyList<ChartDatum> Data { get; set; } = Array.Empty<ChartDatum>();

    private float _size = (float)DonutChartMath.DefaultDiameter;
    private float _thickness = (float)DonutChartMath.DefaultThickness;

    /// <summary>Outer ring diameter in logical pixels (default 208, matching TKCode.Arc's <see cref="Diameter"/>).</summary>
    public float Size
    {
        get => _size;
        set => _size = value;
    }

    /// <summary>Alias for <see cref="Size"/> matching official TKCode.Arc <c>DonutChart.Diameter</c>.</summary>
    public double Diameter
    {
        get => _size;
        set => _size = (float)value;
    }

    /// <summary>Ring stroke band thickness in logical pixels (default 24).</summary>
    public float Thickness
    {
        get => _thickness;
        set => _thickness = value;
    }

    /// <summary>Alias for <see cref="Thickness"/> matching official TKCode.Arc <c>DonutChart.RingThickness</c>.</summary>
    public double RingThickness
    {
        get => _thickness;
        set => _thickness = (float)value;
    }

    /// <summary>Center label at rest (overrides <see cref="TotalLabel"/> when non-null).</summary>
    public string? CenterLabel { get; set; }

    /// <summary>Optional center value override at rest (when no slice is hovered or selected).</summary>
    public string? CenterValue { get; set; }

    /// <summary>Center label at rest above the total (default "Total").</summary>
    public string TotalLabel { get; set; } = "Total";

    /// <summary>Label of the synthetic segment holding grouped small parts (default "Other").</summary>
    public string OtherLabel { get; set; } = "Other";

    /// <summary>Center label shown when the chart has no positive values (default "No data yet").</summary>
    public string EmptyLabel { get; set; } = "No data yet";

    /// <summary>Accessible chart name used in ARIA labels and <see cref="Summary"/>.</summary>
    public string? Label { get; set; }

    /// <summary>Optional unit word shown in the center meta line at rest and in announcements (e.g. "visits").</summary>
    public string? Unit { get; set; }

    /// <summary>Segments below this share of the total fold into "Other" when at least two qualify (default 0.04).</summary>
    public double GroupBelow { get; set; } = DonutChartMath.DefaultGroupBelow;

    /// <summary>Maximum number of drawn segments, counting "Other" (default 6).</summary>
    public int MaxSegments { get; set; } = DonutChartMath.DefaultMaxSegments;

    /// <summary>Optional controlled/initial pinned segment key (hover and focus preview without changing it).</summary>
    public string? ActiveKey { get; set; }

    /// <summary>Optional controlled/initial keys of hidden segments.</summary>
    public IReadOnlyList<string>? HiddenKeys { get; set; }

    /// <summary>What clicking a legend row does (default <see cref="DonutLegendAction.Toggle"/>).</summary>
    public DonutLegendAction LegendAction { get; set; } = DonutLegendAction.Toggle;

    /// <summary>Shows the synchronized interactive legend beside (≥ 460px) or below the ring (default true).</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Shows the live hover readout tooltip preview in the ring center when hovering slices (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Optional custom value formatter (defaults to en-US grouped formatting <c>#,0.#</c>).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>When true (default), plays the staggered spring sweep reveal on first mount under Full motion.</summary>
    public bool AnimateOnMount { get; set; } = true;

    /// <summary>When true, omits the default card border/background/shadow so the chart embeds seamlessly.</summary>
    public bool Frameless { get; set; }

    /// <summary>Raised when the pinned active segment key changes.</summary>
    public Action<string?>? OnActiveKeyChanged { get; set; }

    /// <summary>Raised when legend toggles show or hide a segment.</summary>
    public Action<IReadOnlyList<string>>? OnHiddenKeysChanged { get; set; }

    /// <summary>Raised when a slice is clicked on the ring.</summary>
    public Action<DonutChartSlice>? OnSliceClick { get; set; }

    /// <summary>Additional Tailwind CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Internal shared accessors for DonutChartLegend ---------------------------------------

    internal DonutChartEngine Engine => _engine;
    internal DonutChartRenderer Renderer => _renderer;
    internal string EffectiveChartLabel => !string.IsNullOrEmpty(Label) ? Label : _engine.EffectiveTotalLabel;

    internal void AttachLegend(DonutChartLegend legend) => _legend = legend;

    internal void DetachLegend(DonutChartLegend legend)
    {
        if (ReferenceEquals(_legend, legend))
        {
            _legend = null;
        }
    }

    // ---- Diagnostic & Programmatic Inspection Surface -----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (constant across reveal, hover, pop-out, and toggle reflow).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the ring <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times <see cref="DonutChartLegend.Build"/> executed.</summary>
    public int LegendBuildCount => _legend?.BuildCount ?? 0;

    /// <summary>Number of times <see cref="DonutChartLegend"/> painted.</summary>
    public int LegendPaintCount => _legend?.PaintCount ?? 0;

    /// <summary>Resolved slices (including synthetic "Other" when 2+ small parts fold together).</summary>
    public IReadOnlyList<DonutChartSlice> Slices => _engine.Slices;

    /// <summary>Sum of all currently visible segments.</summary>
    public double Total => _engine.VisibleTotal;

    /// <summary>Currently active center-readout key (hover/focus preview first, then pinned selection).</summary>
    public string? CurrentKey => _engine.CurrentKey;

    /// <summary>Currently pinned selected segment key, or null.</summary>
    public string? CurrentActiveKey => _engine.ActiveKey;

    /// <summary>Keys of currently hidden segments.</summary>
    public IReadOnlyList<string> CurrentHiddenKeys => _engine.HiddenKeys;

    /// <summary>True while the animation clock is running or any spring/tween is moving.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsMoving;

    /// <summary>Current center readout label line text.</summary>
    public string CenterLabelText => _engine.CenterLabelLine.CurrentText;

    /// <summary>Current center readout value line text.</summary>
    public string CenterValueText => _engine.CenterValueLine.CurrentText;

    /// <summary>Current center readout meta line text.</summary>
    public string CenterMetaText => _engine.CenterMetaLine.CurrentText;

    /// <summary>Accessible full text summary of the chart.</summary>
    public string Summary => _engine.BuildSummary();

    /// <summary>Tab-separated accessible data table (expanding "Other" members).</summary>
    public string DataTableText => _engine.BuildDataTable();

    /// <summary>Most recent screen-reader announcement (toggle or keyboard focus).</summary>
    public string? Announcement => _engine.Announcement;

    /// <summary>Returns true if the slice with <paramref name="key"/> is currently hidden.</summary>
    public bool IsSliceHidden(string key) => _engine.IsSliceHidden(key);

    /// <summary>Resolves the current theme color of <paramref name="slice"/>.</summary>
    public Color SliceColor(DonutChartSlice slice) => _engine.SliceColor(slice, ArcThemeManager.PeekTokens());

    /// <summary>Reads live animated (Start, End, Lift, Dim) spring/tween state for <paramref name="key"/>.</summary>
    public (double Start, double End, double Lift, double Dim) GetSegmentState(string key)
    {
        if (_engine.TryGetSegment(key, out var seg))
        {
            return (seg.Start.Value, seg.End.Value, seg.Lift.Value, seg.Dim.Value);
        }
        return (0.0, 0.0, 0.0, 0.0);
    }

    /// <summary>Reads target angular turn range (Start, End) for <paramref name="key"/>.</summary>
    public (double Start, double End) GetTargetArc(string key)
        => _engine.TryGetTarget(key, out var arc) ? arc : (0.0, 0.0);

    /// <summary>Returns the local ring-surface midpoint of slice <paramref name="key"/>.</summary>
    public Point GetSliceMidpoint(string key, double radialFraction = 0.5)
    {
        var geom = CurrentRingGeometry();
        var (start, end) = GetTargetArc(key);
        return DonutChartMath.SectorMidpoint(in geom, start, end, radialFraction);
    }

    /// <summary>Returns the laid-out bounds of the legend row at <paramref name="index"/> in local legend coordinates.</summary>
    public Rect GetLegendRowBounds(int index)
    {
        var rows = _engine.LegendRows;
        int idx = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].IsLeaving) continue;
            if (idx == index) return rows[i].Bounds;
            idx++;
        }
        return default;
    }

    /// <summary>Performs polar hit testing at a local ring-surface coordinate.</summary>
    public string? HitTestLocal(Point localPoint, out bool insideAnnulus)
    {
        var geom = CurrentRingGeometry();
        return _engine.PolarHitTest(localPoint, in geom, out insideAnnulus);
    }

    /// <summary>Replays the official first-view staggered spring sweep animation.</summary>
    public void PlayReveal()
    {
        _engine.ReplayReveal(EffectiveMotionLevel);
        InvalidateRing();
        InvalidateLegend(layoutChanged: false);
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
    }

    /// <summary>Programmatically pins or clears the selected segment key without rebuilding the DOM.</summary>
    public void Select(string? key) => SelectInternal(key, raiseEvent: true);

    /// <summary>Programmatically sets or clears the hover/focus preview key without rebuilding the DOM.</summary>
    public void SetPreview(string? key) => SetPreviewInternal(key);

    /// <summary>Programmatically toggles a slice's visibility with last-visible-slice protection (zero DOM rebuilds).</summary>
    public bool ToggleHidden(string key)
    {
        bool changed = _engine.ToggleHidden(key, EffectiveMotionLevel, out _);
        if (!changed)
        {
            return false;
        }
        AfterInteractiveChange(legendLayoutChanged: false);
        OnHiddenKeysChanged?.Invoke([.. _engine.HiddenKeys]);
        return true;
    }

    /// <summary>Executes the configured <see cref="LegendAction"/> for <paramref name="key"/>.</summary>
    public void ActivateRow(string key)
    {
        if (LegendAction == DonutLegendAction.Toggle)
        {
            ToggleHidden(key);
        }
        else
        {
            SelectInternal(string.Equals(_engine.ActiveKey, key, StringComparison.Ordinal) ? null : key, raiseEvent: true);
        }
    }

    // ---- Lifecycle ----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
        _ringFocused = false;
        _ringFocusVisible = false;
        _ringPressedKey = null;
        _lastHitCursor = false;
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;
        bool motionChanged = _initialized && motion != _lastMotionLevel;
        _lastMotionLevel = motion;

        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        float size = MathF.Max(80f, float.IsFinite(Size) ? Size : (float)DonutChartMath.DefaultDiameter);
        float thickness = Math.Clamp(float.IsFinite(Thickness) ? Thickness : (float)DonutChartMath.DefaultThickness, 4f, size * 0.42f);
        bool sizeChanged = _initialized && (MathF.Abs(size - _lastSize) > 0.25f || MathF.Abs(thickness - _lastThickness) > 0.25f);
        _lastSize = size;
        _lastThickness = thickness;

        if (_ringBox.Width <= 1f || MathF.Abs(_ringBox.Width - size) > 0.5f)
        {
            _ringBox = new Rect(0f, 0f, size, size);
        }

        // Sync engine configuration properties
        _engine.ChartLabel = !string.IsNullOrEmpty(Label) ? Label : (CenterLabel ?? TotalLabel);
        _engine.TotalLabel = string.IsNullOrEmpty(TotalLabel) ? "Total" : TotalLabel;
        _engine.CenterLabelOverride = CenterLabel;
        _engine.CenterValueOverride = CenterValue;
        _engine.OtherLabel = string.IsNullOrEmpty(OtherLabel) ? "Other" : OtherLabel;
        _engine.EmptyLabel = string.IsNullOrEmpty(EmptyLabel) ? "No data yet" : EmptyLabel;
        _engine.Unit = Unit;
        _engine.GroupBelow = GroupBelow;
        _engine.MaxSegments = MaxSegments;
        _engine.ValueFormatter = ValueFormatter;

        // Sync optional controlled HiddenKeys BEFORE SyncData so initial layout respects hidden slices
        if (HiddenKeys is not null)
        {
            int hiddenHash = ComputeHiddenHash(HiddenKeys);
            if (!ReferenceEquals(_lastPropHiddenRef, HiddenKeys) || _lastPropHiddenHash != hiddenHash)
            {
                _lastPropHiddenRef = HiddenKeys;
                _lastPropHiddenHash = hiddenHash;
                _engine.ApplyHiddenKeys(HiddenKeys, motion);
            }
        }
        else if (_lastPropHiddenRef is not null)
        {
            _lastPropHiddenRef = null;
            _lastPropHiddenHash = 0;
        }

        var data = Data ?? Array.Empty<ChartDatum>();
        int dataHash = ComputeDataHash(data);
        bool dataChanged = !_initialized
            || !ReferenceEquals(_lastDataRef, data)
            || _lastDataCount != data.Count
            || _lastDataHash != dataHash;

        _lastDataRef = data;
        _lastDataCount = data.Count;
        _lastDataHash = dataHash;

        if (dataChanged)
        {
            bool reveal = !_initialized && AnimateOnMount;
            _engine.SyncData(data, motion, animateReveal: reveal);
            _initialized = true;
            _ringPaintVersion++;
        }
        else if (motionChanged && motion != ArcMotionLevel.Full)
        {
            _engine.SettleAll(includeFades: motion == ArcMotionLevel.Off);
            if (!_engine.IsMoving)
            {
                StopLoop();
            }
            _ringPaintVersion++;
        }
        else if (themeChanged || sizeChanged)
        {
            _ringPaintVersion++;
        }

        // Sync optional controlled ActiveKey
        if (ActiveKey is not null || (_hasLastPropActiveKey && !string.Equals(ActiveKey, _lastPropActiveKey, StringComparison.Ordinal)))
        {
            if (!_hasLastPropActiveKey || !string.Equals(ActiveKey, _lastPropActiveKey, StringComparison.Ordinal))
            {
                _lastPropActiveKey = ActiveKey;
                _hasLastPropActiveKey = ActiveKey is not null;
                _engine.Select(ActiveKey, motion);
                _ringPaintVersion++;
            }
        }

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }

        UseEffect(() =>
        {
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
            return null;
        });

        _paintRingDelegate ??= PaintRingSurface;
        _ringBoxChangedDelegate ??= OnRingBoxChanged;

        string boxStyle = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {0:0.##}px;", size);
        var ringSurface = new DrawingSurface(_paintRingDelegate)
        {
            Ref = _ringSurfaceRef,
            Width = size,
            Height = size,
            PaintVersion = _ringPaintVersion,
            ClipToBounds = false,
            TabIndex = _engine.Slices.Count > 0 ? 0 : null,
            OnContentBoxChanged = _ringBoxChangedDelegate,
            Style = boxStyle,
            Class = "block shrink-0 select-none outline-none cursor-default",
            OnPointerMove = OnRingPointerMove,
            OnPointerLeave = OnRingPointerLeave,
            OnPointerDown = OnRingPointerDown,
            OnPointerUp = OnRingPointerUp,
            OnFocus = OnRingFocus,
            OnBlur = OnRingBlur,
            OnKeyDown = OnRingKeyDown,
        };
        ringSurface.Attributes["data-slot"] = "arc-donut-ring";
        ringSurface.Attributes["role"] = "group";
        ringSurface.Attributes["aria-roledescription"] = "donut chart";
        ringSurface.Attributes["aria-label"] = $"{EffectiveChartLabel}. Use the arrow keys to read each segment.";

        var rootChildren = new NodeList(2);
        rootChildren.Add(ringSurface);

        if (ShowLegend && _engine.Slices.Count > 0)
        {
            rootChildren.Add(new DonutChartLegend { Owner = this });
        }

        var rootDiv = new Div
        {
            Ref = _rootRef,
            Children = rootChildren,
        };
        rootDiv.Attributes["data-empty"] = _engine.IsEmpty ? "true" : "false";
        rootDiv.Attributes["data-active-key"] = _engine.CurrentKey ?? string.Empty;

        string defaultClasses = Frameless
            ? "inline-flex flex-wrap items-center justify-center gap-x-8 gap-y-6 text-foreground"
            : "inline-flex flex-wrap items-center justify-center gap-x-8 gap-y-6 rounded-panel border border-border bg-surface p-5 shadow-resting text-foreground";

        return ArcParts.Style(rootDiv, "arc-donut-chart", defaultClasses, Class, Rest);
    }

    // ---- Surface Paint & Geometry -------------------------------------------------------------

    private void OnRingBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && box.Height > 1f)
        {
            _ringBox = box;
        }
    }

    private DonutChartMath.RingGeometry CurrentRingGeometry()
    {
        float size = MathF.Max(80f, float.IsFinite(Size) ? Size : (float)DonutChartMath.DefaultDiameter);
        float thickness = Math.Clamp(float.IsFinite(Thickness) ? Thickness : (float)DonutChartMath.DefaultThickness, 4f, size * 0.42f);
        double w = _ringBox.Width > 1f ? _ringBox.Width : size;
        double h = _ringBox.Height > 1f ? _ringBox.Height : size;
        return DonutChartMath.ComputeRingGeometry(w, h, size, thickness);
    }

    private void PaintRingSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        if (ctx.ContentBox.Width > 1f && ctx.ContentBox.Height > 1f)
        {
            _ringBox = ctx.ContentBox;
        }

        float size = MathF.Max(80f, float.IsFinite(Size) ? Size : (float)DonutChartMath.DefaultDiameter);
        float thickness = Math.Clamp(float.IsFinite(Thickness) ? Thickness : (float)DonutChartMath.DefaultThickness, 4f, size * 0.42f);
        var tokens = ArcThemeManager.PeekTokens();

        _renderer.PaintRing(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            _engine,
            tokens,
            size,
            thickness,
            showFocusRing: _ringFocused && _ringFocusVisible);
    }

    // ---- Ring Pointer & Keyboard Handlers (ZERO DOM Rebuilds!) --------------------------------

    private Point ToRingLocal(PointerEvent e)
    {
        if (_ringSurfaceRef.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 0f)
            {
                return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
            }
        }
        return e.Position;
    }

    private void OnRingPointerMove(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }

        var geom = CurrentRingGeometry();
        string? hitKey = _engine.PolarHitTest(ToRingLocal(e), in geom, out bool insideAnnulus);

        bool wantsPointer = hitKey is not null;
        if (wantsPointer != _lastHitCursor)
        {
            _lastHitCursor = wantsPointer;
            _ringSurfaceRef.Current?.SetStyleOverride("cursor", wantsPointer ? "pointer" : "default");
        }

        // Exact TKCode.Arc rule: crossing a gap inside the annulus never drops hover!
        if (ShowTooltip && (hitKey is not null || !insideAnnulus))
        {
            SetPreviewInternal(hitKey);
        }
    }

    private void OnRingPointerLeave(PointerEvent e)
    {
        if (_lastHitCursor)
        {
            _lastHitCursor = false;
            _ringSurfaceRef.Current?.SetStyleOverride("cursor", "default");
        }
        _ringPressedKey = null;
        SetPreviewInternal(null);
    }

    private void OnRingPointerDown(PointerEvent e)
    {
        var geom = CurrentRingGeometry();
        _ringPressedKey = _engine.PolarHitTest(ToRingLocal(e), in geom, out _);
        _ringFocusVisible = false;
    }

    private void OnRingPointerUp(PointerEvent e)
    {
        var geom = CurrentRingGeometry();
        string? hitKey = _engine.PolarHitTest(ToRingLocal(e), in geom, out _);
        string? pressed = _ringPressedKey;
        _ringPressedKey = null;

        if (hitKey is not null && (pressed is null || string.Equals(pressed, hitKey, StringComparison.Ordinal)))
        {
            SelectInternal(string.Equals(_engine.ActiveKey, hitKey, StringComparison.Ordinal) ? null : hitKey, raiseEvent: true);
            if (_engine.FindSlice(hitKey) is { } slice)
            {
                OnSliceClick?.Invoke(slice);
            }
        }
    }

    private void OnRingFocus(FocusEvent e)
    {
        _ringFocused = true;
        _ringFocusVisible = true;
        InvalidateRing();
    }

    private void OnRingBlur(FocusEvent e)
    {
        _ringFocused = false;
        _ringFocusVisible = false;
        SetPreviewInternal(null);
        InvalidateRing();
    }

    private void OnRingKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented)
        {
            return;
        }

        var slices = _engine.Slices;
        int visibleCount = 0;
        for (int i = 0; i < slices.Count; i++)
        {
            if (!_engine.IsSliceHidden(slices[i].Key))
            {
                visibleCount++;
            }
        }
        if (visibleCount == 0)
        {
            return;
        }

        if (e.Key == "Escape")
        {
            ClearSelectionAndPreview();
            e.PreventDefault();
            return;
        }

        string? current = _engine.CurrentKey;
        if ((e.Key == "Enter" || e.Key == " ") && current is not null)
        {
            SelectInternal(string.Equals(_engine.ActiveKey, current, StringComparison.Ordinal) ? null : current, raiseEvent: true);
            e.PreventDefault();
            return;
        }

        int currentVisIdx = -1;
        int visCursor = 0;
        for (int i = 0; i < slices.Count; i++)
        {
            if (_engine.IsSliceHidden(slices[i].Key)) continue;
            if (string.Equals(slices[i].Key, current, StringComparison.Ordinal))
            {
                currentVisIdx = visCursor;
                break;
            }
            visCursor++;
        }

        int? nextVisIdx = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => currentVisIdx + 1,
            "ArrowLeft" or "ArrowUp" => currentVisIdx < 0 ? visibleCount - 1 : currentVisIdx - 1,
            "Home" => 0,
            "End" => visibleCount - 1,
            _ => null,
        };

        if (nextVisIdx is not { } targetIdx)
        {
            return;
        }

        int wrapped = ((targetIdx % visibleCount) + visibleCount) % visibleCount;
        DonutChartSlice? targetSlice = null;
        visCursor = 0;
        for (int i = 0; i < slices.Count; i++)
        {
            if (_engine.IsSliceHidden(slices[i].Key)) continue;
            if (visCursor == wrapped)
            {
                targetSlice = slices[i];
                break;
            }
            visCursor++;
        }

        if (targetSlice is not null)
        {
            _ringFocusVisible = true;
            SetPreviewInternal(targetSlice.Key);
            _engine.SetAnnouncement(_engine.Describe(targetSlice));
            e.PreventDefault();
        }
    }

    // ---- Legend Synchronization Hooks (ZERO DOM Rebuilds!) ------------------------------------

    internal void HandleLegendHover(string? key)
    {
        var motion = EffectiveMotionLevel;
        _engine.SetLegendHover(key, motion);
        string? preview = key is not null && !_engine.IsSliceHidden(key) ? key : null;
        _engine.SetPreview(preview, motion);
        AfterInteractiveChange(legendLayoutChanged: false);
    }

    internal void HandleLegendLeave()
    {
        var motion = EffectiveMotionLevel;
        _engine.SetLegendHover(null, motion);
        _engine.SetPreview(null, motion);
        AfterInteractiveChange(legendLayoutChanged: false);
    }

    internal void HandleLegendPress(string? key)
    {
        _engine.SetLegendPressed(key, EffectiveMotionLevel);
        InvalidateLegend(layoutChanged: false);
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
    }

    internal void HandleLegendFocusPreview(string? key)
    {
        SetPreviewInternal(key);
    }

    internal void HandleLegendBlur()
    {
        SetPreviewInternal(null);
    }

    internal void ClearSelectionAndPreview()
    {
        var motion = EffectiveMotionLevel;
        bool previewChanged = _engine.SetPreview(null, motion);
        bool activeChanged = _engine.Select(null, motion);
        if (previewChanged || activeChanged)
        {
            AfterInteractiveChange(legendLayoutChanged: false);
            if (activeChanged)
            {
                OnActiveKeyChanged?.Invoke(null);
            }
        }
    }

    private void SelectInternal(string? key, bool raiseEvent)
    {
        bool changed = _engine.Select(key, EffectiveMotionLevel);
        if (!changed)
        {
            return;
        }
        AfterInteractiveChange(legendLayoutChanged: false);
        if (raiseEvent)
        {
            OnActiveKeyChanged?.Invoke(_engine.ActiveKey);
        }
    }

    private void SetPreviewInternal(string? key)
    {
        bool changed = _engine.SetPreview(key, EffectiveMotionLevel);
        if (!changed)
        {
            return;
        }
        AfterInteractiveChange(legendLayoutChanged: false);
    }

    private void AfterInteractiveChange(bool legendLayoutChanged)
    {
        _rootRef.Current?.SetAttributeOverride("data-active-key", _engine.CurrentKey ?? string.Empty);
        _rootRef.Current?.SetAttributeOverride("data-empty", _engine.IsEmpty ? "true" : "false");
        InvalidateRing();
        InvalidateLegend(legendLayoutChanged);
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
    }

    // ---- UIClock Animation Loop (Stops Immediately on Rest & Unmount!) ------------------------

    private ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.Schedule(DonutChartMath.FrameInterval, OnTick);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > DonutChartMath.MaxFrameDt) dt = DonutChartMath.MaxFrameDt;

        bool moving = _engine.Step(dt, out bool legendHeightChanged);
        InvalidateRing();
        InvalidateLegend(legendHeightChanged);

        if (moving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.Schedule(DonutChartMath.FrameInterval, OnTick);
        }
    }

    private void InvalidateRing()
    {
        _ringPaintVersion++;
        if (_ringSurfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void InvalidateLegend(bool layoutChanged)
    {
        _legend?.Invalidate(layoutChanged);
    }

    // ---- Prop Snapshot Hashing ----------------------------------------------------------------

    private int ComputeDataHash(IReadOnlyList<ChartDatum> data)
    {
        var hc = new HashCode();
        hc.Add(data.Count);
        hc.Add(GroupBelow);
        hc.Add(MaxSegments);
        hc.Add(OtherLabel, StringComparer.Ordinal);
        hc.Add(TotalLabel, StringComparer.Ordinal);
        hc.Add(CenterLabel, StringComparer.Ordinal);
        hc.Add(CenterValue, StringComparer.Ordinal);
        hc.Add(EmptyLabel, StringComparer.Ordinal);
        hc.Add(Unit, StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i];
            if (d is null) continue;
            hc.Add(d.Label, StringComparer.Ordinal);
            hc.Add(d.Value);
            hc.Add(d.Color);
        }
        return hc.ToHashCode();
    }

    private static int ComputeHiddenHash(IReadOnlyList<string> keys)
    {
        var hc = new HashCode();
        hc.Add(keys.Count);
        for (int i = 0; i < keys.Count; i++)
        {
            hc.Add(keys[i], StringComparer.Ordinal);
        }
        return hc.ToHashCode();
    }
}
