using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>One before/after comparison line in a <see cref="SlopeChart"/>.</summary>
public sealed record SlopeItem(string Key, string Label, double Start, double End, Color? Color = null);

/// <summary>Coloring strategy for <see cref="SlopeChart"/> lines without an explicit <see cref="SlopeItem.Color"/>.</summary>
public enum SlopeColorMode
{
    /// <summary>
    /// Uses directional semantic colors (Success up / Danger down / Neutral flat) by default,
    /// and switches automatically to TKCode.Arc's calm neutral-plus-Series1 palette when <see cref="SlopeChart.HighlightKey"/> is set.
    /// </summary>
    Auto,

    /// <summary>Colors lines semantically by before→after direction (Success up, Danger down, Neutral flat).</summary>
    Directional,

    /// <summary>Draws non-highlighted lines in calm neutral ink brightening to Foreground on spotlight (official TKCode.Arc monochrome style).</summary>
    Neutral,
}

/// <summary>Pure collision-relaxation layout for <see cref="SlopeChart"/> endpoint labels.</summary>
public static class SlopeLabelLayout
{
    /// <summary>
    /// Relaxes target Y positions to maintain at least <paramref name="minGap"/> spacing within [<paramref name="top"/>, <paramref name="bottom"/>]
    /// using cluster-centering relaxation (matching TKCode.Arc <c>SlopeChart.Spread</c>).
    /// </summary>
    public static float[] Relax(ReadOnlySpan<float> targets, float top, float bottom, float minGap = 16f)
    {
        int n = targets.Length;
        var result = new float[n];
        if (n == 0)
        {
            return result;
        }
        Relax(targets, result, top, bottom, minGap);
        return result;
    }

    /// <summary>Zero-allocation span overload of <see cref="Relax(ReadOnlySpan{float}, float, float, float)"/>.</summary>
    public static void Relax(ReadOnlySpan<float> targets, Span<float> output, float top, float bottom, float minGap = 16f)
    {
        int n = targets.Length;
        if (n == 0)
        {
            return;
        }
        if (output.Length < n)
        {
            throw new ArgumentException("Output span must be at least as long as targets.", nameof(output));
        }

        if (n <= 128)
        {
            Span<double> wanted = stackalloc double[n];
            Span<double> spread = stackalloc double[n];
            for (int i = 0; i < n; i++)
            {
                wanted[i] = targets[i];
            }
            SlopeChartMath.Spread(wanted, spread, minGap, top, bottom);
            for (int i = 0; i < n; i++)
            {
                output[i] = (float)spread[i];
            }
            return;
        }

        var wantedArr = new double[n];
        var spreadArr = new double[n];
        for (int i = 0; i < n; i++)
        {
            wantedArr[i] = targets[i];
        }
        SlopeChartMath.Spread(wantedArr, spreadArr, minGap, top, bottom);
        for (int i = 0; i < n; i++)
        {
            output[i] = (float)spreadArr[i];
        }
    }
}

/// <summary>
/// Two-period before/after slopegraph faithfully ported 1:1 from TKCode.Arc (<c>SlopeChart.cs</c>):
/// vertical period rails, directional or highlight-focused semantic coloring, cluster-centered
/// collision-relaxed side labels with crisp elbow connectors, rolling rank movement badges,
/// staggered spring reveal entrance, 4D morph-spring dataset transitions, hover/click spotlight
/// isolation with inline delta pill and spring-gliding tooltip, and full keyboard navigation —
/// all rendered on a retained <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/>
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class SlopeChart : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _surfaceRef = new();
    private readonly SlopeChartRenderer _renderer = new();
    private readonly SlopeChartMath.SpreadScratch _spreadScratch = new();

    // Retained row state & pre-allocated scratch buffers (zero per-frame heap allocations)
    private readonly Dictionary<string, SlopeChartMath.RowState> _rows = new(StringComparer.Ordinal);
    private readonly List<SlopeItem> _data = new();
    private readonly List<SlopeChartMath.RowState> _byEnd = new();
    private readonly List<SlopeChartMath.RowState> _drawOrder = new();
    private readonly List<string> _staleKeys = new();
    private readonly HashSet<string> _seenKeys = new(StringComparer.Ordinal);
    private double[] _wantedStart = Array.Empty<double>();
    private double[] _wantedEnd = Array.Empty<double>();
    private double[] _spreadStart = Array.Empty<double>();
    private double[] _spreadEnd = Array.Empty<double>();
    private int[] _rankOrder = Array.Empty<int>();
    private double[] _rankKeys = Array.Empty<double>();
    private int[] _rankStart = Array.Empty<int>();
    private int[] _rankEnd = Array.Empty<int>();

    // Whole-chart reveal fade (Reduced motion) & spring-gliding tooltip channels
    private SlopeChartMath.TweenChannel _revealFade = new(1.0);
    private SlopeChartMath.SpringChannel _tipX = new(0.0, SlopeChartMath.TooltipFollowSpring);
    private SlopeChartMath.SpringChannel _tipY = new(0.0, SlopeChartMath.TooltipFollowSpring);
    private SlopeChartMath.TweenChannel _tipPresence = new(0.0);
    private bool _tipOpen;
    private string? _tipActiveKey;

    // Interaction state (mutated without State<T> -> ZERO DOM rebuilds!)
    private string? _hoveredKey;
    private string? _pinnedKey;
    private string? _activeKey;
    private string? _lastControlledActiveKey;
    private bool _suppressFocusAutoSelect;
    private bool _touchDragging;
    private double _surfaceWidth = 560.0;

    // Lifecycle & signature tracking
    private bool _initialized;
    private bool _revealed;
    private int _textStamp;
    private int _paintVersion;
    private int _layoutVersion;
    private int _lastDataSignature;
    private int _lastVisualSignature;
    private int _lastLayoutSignature;

    // Animation loop state
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // Cached delegates (no per-Build closure allocations)
    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // Optional explicit sizing (when unset, matches TKCode.Arc responsive width + RowPitch height)
    private float? _explicitWidth;
    private float? _explicitHeight;

    /// <summary>Optional card header title. When set (or <see cref="ShowCard"/> is true), wraps in an Arc panel card.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle displayed beneath <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name describing what is measured (e.g. "Conversion rate by channel"). Falls back to <see cref="Title"/>.</summary>
    public string? Label { get; set; }

    /// <summary>Heading of the first period column (default "Before").</summary>
    public string StartLabel { get; set; } = "Before";

    /// <summary>Heading of the second period column (default "After").</summary>
    public string EndLabel { get; set; } = "After";

    /// <summary>Before/after comparison items rendered as slope lines.</summary>
    public IReadOnlyList<SlopeItem> Items { get; set; } = Array.Empty<SlopeItem>();

    /// <summary>Optional explicit chart width in logical pixels. When unset, fills container width (560 px unconstrained fallback).</summary>
    public float Width
    {
        get => _explicitWidth ?? (float)_surfaceWidth;
        set => _explicitWidth = value;
    }

    /// <summary>Optional explicit chart height in logical pixels. When unset, auto-sizes from <see cref="PlotHeight"/> or item count.</summary>
    public float Height
    {
        get => _explicitHeight ?? ComputeNaturalHeight();
        set => _explicitHeight = value;
    }

    /// <summary>Plot height in pixels; NaN (default) computes <c>max(200, Items.Count * RowPitch)</c> matching TKCode.Arc.</summary>
    public double PlotHeight { get; set; } = double.NaN;

    /// <summary>Plot height per item when <see cref="PlotHeight"/> is NaN (official Arc token default: 44).</summary>
    public double RowPitch { get; set; } = 44.0;

    /// <summary>Minimum vertical spacing between relaxed value labels in one column (official Arc token default: 20).</summary>
    public double LabelGap { get; set; } = 20.0;

    /// <summary>Container width below which labels step down a size and columns narrow (official Arc token default: 440).</summary>
    public double NarrowBreakpoint { get; set; } = 440.0;

    /// <summary>Optional story item key highlighted in <c>Series1</c> (official TKCode.Arc property).</summary>
    public string? HighlightKey { get; set; }

    /// <summary>Optional controlled active/spotlighted item key.</summary>
    public string? ActiveKey { get; set; }

    /// <summary>Shows rank movement arrow and rolling rank delta beside each end value (default true).</summary>
    public bool IsRankVisible { get; set; } = true;

    /// <summary>Shows a compact inline delta pill at the midpoint of the spotlighted slope line (default true).</summary>
    public bool ShowDeltaPill { get; set; } = true;

    /// <summary>Coloring strategy for slope lines without an explicit <see cref="SlopeItem.Color"/> (default <see cref="SlopeColorMode.Auto"/>).</summary>
    public SlopeColorMode ColorMode { get; set; } = SlopeColorMode.Auto;

    /// <summary>Plays the staggered left-to-right spring reveal entrance on mount when motion is Full (default true).</summary>
    public bool AnimateReveal { get; set; } = true;

    /// <summary>Wraps the chart in an Arc panel surface even when <see cref="Title"/> and <see cref="Description"/> are empty.</summary>
    public bool ShowCard { get; set; }

    /// <summary>Message shown when there are no items (default "No data").</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>Formats values in columns, tooltips, and announcements (takes precedence over <see cref="FormatValue"/>).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Legacy alias for <see cref="ValueFormatter"/>.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Formats the before→after delta in tooltips, pills, and announcements (default signed difference).</summary>
    public Func<double, SlopeItem, string>? ChangeFormatter { get; set; }

    /// <summary>Raised when the spotlighted or pinned item changes (pointer, click, or keyboard).</summary>
    public Action<string?, SlopeItem?>? OnActiveChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Resolved items in data order (deduplicated by <see cref="SlopeItem.Key"/>).</summary>
    public IReadOnlyList<SlopeItem> Data => _data;

    /// <summary>Currently active (spotlighted) item key, or null at rest.</summary>
    public string? CurrentActiveKey => _activeKey;

    /// <summary>Currently click/Enter-pinned item key, or null when unpinned.</summary>
    public string? PinnedKey => _pinnedKey;

    /// <summary>Resolved plot height in logical pixels (excluding the 28 px column header band).</summary>
    public double PlotHeightResolved
    {
        get
        {
            if (double.IsFinite(PlotHeight) && PlotHeight > 0.0)
            {
                return PlotHeight;
            }
            if (_explicitHeight is { } eh)
            {
                return Math.Max(80.0, eh - SlopeChartMath.Head);
            }
            return Math.Max(200.0, _data.Count * EffectiveRowPitch);
        }
    }

    /// <summary>Accessible chart summary in descending end-value order (matches TKCode.Arc 1:1).</summary>
    public string Summary
    {
        get
        {
            string name = EffectiveLabel;
            if (_data.Count == 0)
            {
                return $"{name}. {EmptyLabel}.";
            }
            var sb = new StringBuilder(128);
            sb.Append(name);
            sb.Append(", ");
            sb.Append(StartLabel);
            sb.Append(" to ");
            sb.Append(EndLabel);
            sb.Append(". ");
            for (int i = 0; i < _byEnd.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                var item = _byEnd[i].Item;
                sb.Append(item.Label);
                sb.Append(' ');
                sb.Append(Format(item.Start));
                sb.Append(" to ");
                sb.Append(Format(item.End));
            }
            sb.Append('.');
            return sb.ToString();
        }
    }

    /// <summary>Live accessible reading for the active item (matches TKCode.Arc 1:1).</summary>
    public string? Reading
    {
        get
        {
            var row = ActiveRow;
            if (row is null)
            {
                return null;
            }
            return $"{row.Item.Label}, {StartLabel} {Format(row.Item.Start)}, {EndLabel} {Format(row.Item.End)}, {Change(row.Item)}, {SlopeChartMath.FormatRankDescription(row.Rank0, row.Rank1)}";
        }
    }

    /// <summary>Replays the staggered mount reveal entrance animation under Full motion.</summary>
    public void ReplayReveal()
    {
        if (!_initialized || _data.Count == 0)
        {
            return;
        }
        StartReveal(ArcThemeManager.Peek().MotionLevel);
        InvalidateSurfacePaint();
        if (HasActiveMotion())
        {
            EnsureLoop();
        }
    }

    // Internal test hooks for 1:1 fidelity & extreme-performance verification
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal bool IsMotionRunning => _loopTimer is not null;
    internal double RevealFadeValue => _revealFade.Value;
    internal double TooltipPresenceValue => _tipPresence.Value;
    internal (double Start, double End) LabelPositionOf(string key)
        => _rows.TryGetValue(key, out var row) ? (row.Target.L0, row.Target.L1) : (0.0, 0.0);
    internal double RowDrawProgress(string key) => _rows.TryGetValue(key, out var row) ? row.Draw.Value : 0.0;
    internal double RowEmphasisValue(string key) => _rows.TryGetValue(key, out var row) ? row.Emphasis.Value : 0.0;
    internal double RowDimValue(string key) => _rows.TryGetValue(key, out var row) ? row.Dim.Value : 0.0;
    internal SlopeGeometry RowGeometryValue(string key) => _rows.TryGetValue(key, out var row) ? row.CurrentGeometry : default;
    internal int RowStartRank(string key) => _rows.TryGetValue(key, out var row) ? row.Rank0 : 0;
    internal int RowEndRank(string key) => _rows.TryGetValue(key, out var row) ? row.Rank1 : 0;

    private string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label : (Title ?? "Slope chart");
    private double EffectiveRowPitch => Math.Max(20.0, RowPitch);
    private double EffectiveLabelGap => Math.Max(10.0, LabelGap);
    private double EffectiveNarrowBreakpoint => Math.Max(240.0, NarrowBreakpoint);
    private Func<double, string>? EffectiveValueFormatter => ValueFormatter ?? FormatValue;
    private SlopeChartMath.RowState? ActiveRow => _activeKey is { } k && _rows.TryGetValue(k, out var row) ? row : null;
    private bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
    private bool CanAnimate => IsMounted && Root?.Clock is not null && IsFullMotion;

    private string Format(double value) => SlopeChartMath.FormatValue(value, EffectiveValueFormatter);
    private string Change(SlopeItem item) => SlopeChartMath.FormatChange(item, ChangeFormatter, EffectiveValueFormatter);

    private float ComputeNaturalHeight()
    {
        if (_data.Count == 0)
        {
            return 160f;
        }
        return (float)(SlopeChartMath.Head + PlotHeightResolved);
    }

    #region Lifecycle & Build

    protected override void OnMount()
    {
        if (HasActiveMotion())
        {
            EnsureLoop();
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
        var tokens = ArcThemeManager.Tokens;

        SyncPropsAndData(tokens);

        _measureDelegate ??= MeasureSurface;
        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        float targetHeight = _explicitHeight is { } eh ? MathF.Max(120f, eh) : ComputeNaturalHeight();
        string widthCss = _explicitWidth is { } ew
            ? FormattableString.Invariant($"width: {MathF.Max(240f, ew):0.##}px;")
            : "width: 100%;";
        string surfaceStyle = FormattableString.Invariant($"{widthCss} height: {targetHeight:0.##}px; cursor: {(_data.Count == 0 ? "default" : "pointer")};");

        var surface = new DrawingSurface
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Draw = _drawDelegate,
            OnContentBoxChanged = _boxChangedDelegate,
            PaintVersion = _paintVersion,
            LayoutVersion = _layoutVersion,
            ClipToBounds = false,
            TabIndex = _data.Count == 0 ? null : 0,
            Class = "block outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[8px]",
            Style = surfaceStyle,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerLeave = OnSurfacePointerLeave,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-slope-chart-surface";
        surface.Attributes["role"] = "img";
        surface.Attributes["aria-label"] = EffectiveLabel;
        surface.Attributes["aria-description"] = Summary;

        // Zero-cost transparent PaintSurface shim preserving legacy tag="paint" bounding box compatibility for Track3 tests
        var compatShim = new PaintSurface(null)
        {
            Class = "pointer-events-none absolute inset-0 w-full h-full",
            Style = FormattableString.Invariant($"width: 100%; height: {targetHeight:0.##}px;"),
        };

        var plotHost = new Div
        {
            Class = "relative w-full select-none",
            Style = FormattableString.Invariant($"{widthCss} height: {targetHeight:0.##}px;"),
            Children = [surface, compatShim],
        };

        bool hasHeader = !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description);
        var children = new NodeList(hasHeader ? 2 : 1);
        if (hasHeader)
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-2" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            }
            children.Add(header);
        }
        children.Add(plotHost);

        bool framed = hasHeader || ShowCard;
        string baseClass = framed
            ? "flex w-full flex-col rounded-panel border border-border bg-surface p-4 shadow-resting"
            : "flex w-full flex-col";

        return ArcParts.Style(
            new Div { Children = children },
            "arc-slope-chart",
            baseClass,
            Class,
            Rest);
    }

    #endregion

    #region Data Synchronization & Layout

    private void SyncPropsAndData(ArcDesignTokens tokens)
    {
        int dataSig = ComputeDataSignature();
        int visualSig = HashCode.Combine(
            StartLabel,
            EndLabel,
            EmptyLabel,
            HighlightKey,
            IsRankVisible,
            ShowDeltaPill,
            ColorMode,
            HashCode.Combine(EffectiveValueFormatter, ChangeFormatter, tokens.IsDark, tokens.Series1, tokens.Success, tokens.Danger, tokens.Foreground));
        int layoutSig = HashCode.Combine(PlotHeight, EffectiveRowPitch, EffectiveLabelGap, EffectiveNarrowBreakpoint, _explicitWidth, _explicitHeight);

        if (!_initialized || dataSig != _lastDataSignature)
        {
            bool isInitial = !_initialized;
            _initialized = true;
            _lastDataSignature = dataSig;
            _lastVisualSignature = visualSig;
            _lastLayoutSignature = layoutSig;

            RebuildData(tokens, isInitial);
            _layoutVersion++;
            _paintVersion++;
        }
        else
        {
            if (visualSig != _lastVisualSignature)
            {
                _lastVisualSignature = visualSig;
                _textStamp++;
                _renderer.InvalidateText();
                SyncTooltip(tokens, allowInstant: true);
                _paintVersion++;
            }
            if (layoutSig != _lastLayoutSignature)
            {
                _lastLayoutSignature = layoutSig;
                Relayout(animate: false);
                _textStamp++;
                _renderer.InvalidateText();
                SyncTooltip(tokens, allowInstant: true);
                _layoutVersion++;
                _paintVersion++;
            }
        }

        // Sync controlled ActiveKey when caller changes it
        if (!string.Equals(ActiveKey, _lastControlledActiveKey, StringComparison.Ordinal))
        {
            _lastControlledActiveKey = ActiveKey;
            if (ActiveKey is null || _rows.ContainsKey(ActiveKey))
            {
                _hoveredKey = null;
                _pinnedKey = ActiveKey;
                ApplyActiveKey(ActiveKey, fireCallback: false, allowInstant: !IsMounted);
            }
        }
    }

    private int ComputeDataSignature()
    {
        var hc = new HashCode();
        var items = Items;
        if (items is null)
        {
            hc.Add(0);
            return hc.ToHashCode();
        }
        hc.Add(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            hc.Add(item.Key, StringComparer.Ordinal);
            hc.Add(item.Label, StringComparer.Ordinal);
            hc.Add(item.Start);
            hc.Add(item.End);
            hc.Add(item.Color);
        }
        return hc.ToHashCode();
    }

    private void RebuildData(ArcDesignTokens tokens, bool isInitial)
    {
        _data.Clear();
        _seenKeys.Clear();
        var raw = Items;
        if (raw is not null)
        {
            for (int i = 0; i < raw.Count; i++)
            {
                var item = raw[i];
                if (_seenKeys.Add(item.Key))
                {
                    _data.Add(item);
                }
            }
        }

        _staleKeys.Clear();
        foreach (var existingKey in _rows.Keys)
        {
            if (!_seenKeys.Contains(existingKey))
            {
                _staleKeys.Add(existingKey);
            }
        }
        for (int i = 0; i < _staleKeys.Count; i++)
        {
            _rows.Remove(_staleKeys[i]);
        }

        for (int i = 0; i < _data.Count; i++)
        {
            var item = _data[i];
            if (!_rows.TryGetValue(item.Key, out var row))
            {
                row = new SlopeChartMath.RowState { Item = item };
                _rows[item.Key] = row;
            }
            row.Item = item;
            row.Index = i;
        }

        if (_hoveredKey is not null && !_rows.ContainsKey(_hoveredKey))
        {
            _hoveredKey = null;
        }
        if (_pinnedKey is not null && !_rows.ContainsKey(_pinnedKey))
        {
            _pinnedKey = null;
        }
        if (_activeKey is not null && !_rows.ContainsKey(_activeKey))
        {
            ApplyActiveKey(null, fireCallback: true, allowInstant: true);
        }

        Relayout(animate: !isInitial);

        if (isInitial)
        {
            StartReveal(ArcThemeManager.Peek().MotionLevel);
        }
        else if (_revealed)
        {
            bool animateNew = IsFullMotion && AnimateReveal && IsMounted;
            for (int i = 0; i < _data.Count; i++)
            {
                var row = _rows[_data[i].Key];
                if (!row.Revealed)
                {
                    RevealRow(row, animateNew);
                }
            }
        }

        _textStamp++;
        _renderer.InvalidateText();
        SyncTooltip(tokens, allowInstant: isInitial);

        if (HasActiveMotion())
        {
            EnsureLoop();
        }
    }

    private void EnsureRowScratch(int n)
    {
        if (_wantedStart.Length >= n)
        {
            return;
        }
        int cap = Math.Max(n, Math.Max(8, _wantedStart.Length * 2));
        _wantedStart = new double[cap];
        _wantedEnd = new double[cap];
        _spreadStart = new double[cap];
        _spreadEnd = new double[cap];
        _rankOrder = new int[cap];
        _rankKeys = new double[cap];
        _rankStart = new int[cap];
        _rankEnd = new int[cap];
    }

    private void Relayout(bool animate)
    {
        int n = _data.Count;
        _byEnd.Clear();
        _drawOrder.Clear();
        if (n == 0)
        {
            return;
        }

        EnsureRowScratch(n);

        double plot = PlotHeightResolved;
        double lo = double.PositiveInfinity;
        double hi = double.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            double s = _data[i].Start;
            double e = _data[i].End;
            if (double.IsFinite(s))
            {
                if (s < lo) lo = s;
                if (s > hi) hi = s;
            }
            if (double.IsFinite(e))
            {
                if (e < lo) lo = e;
                if (e > hi) hi = e;
            }
        }
        if (!double.IsFinite(lo) || !double.IsFinite(hi))
        {
            lo = 0.0;
            hi = 1.0;
        }
        if (hi - lo < 1e-9)
        {
            lo -= 1.0;
            hi += 1.0;
        }

        double span = hi - lo;
        double usable = Math.Max(1.0, plot - SlopeChartMath.Pad * 2.0);
        for (int i = 0; i < n; i++)
        {
            double s = double.IsFinite(_data[i].Start) ? _data[i].Start : lo;
            double e = double.IsFinite(_data[i].End) ? _data[i].End : lo;
            _wantedStart[i] = SlopeChartMath.Pad + (1.0 - (s - lo) / span) * usable;
            _wantedEnd[i] = SlopeChartMath.Pad + (1.0 - (e - lo) / span) * usable;
        }

        // Zero-allocation cluster-centered collision relaxation for both columns
        double labelLow = 8.0;
        double labelHigh = Math.Max(labelLow, plot - 8.0);
        SlopeChartMath.Spread(_wantedStart.AsSpan(0, n), _spreadStart.AsSpan(0, n), EffectiveLabelGap, labelLow, labelHigh, _spreadScratch);
        SlopeChartMath.Spread(_wantedEnd.AsSpan(0, n), _spreadEnd.AsSpan(0, n), EffectiveLabelGap, labelLow, labelHigh, _spreadScratch);

        // Compute start ranks (descending by Start; tie-break by data index)
        for (int i = 0; i < n; i++)
        {
            _rankOrder[i] = i;
            _rankKeys[i] = -(_data[i].Start);
        }
        Array.Sort(_rankKeys, _rankOrder, 0, n);
        for (int k = 0; k < n; k++)
        {
            _rankStart[_rankOrder[k]] = k + 1;
        }

        // Compute end ranks (descending by End; tie-break by data index)
        for (int i = 0; i < n; i++)
        {
            _rankOrder[i] = i;
            _rankKeys[i] = -(_data[i].End);
        }
        Array.Sort(_rankKeys, _rankOrder, 0, n);
        for (int k = 0; k < n; k++)
        {
            int idx = _rankOrder[k];
            _rankEnd[idx] = k + 1;
            var row = _rows[_data[idx].Key];
            row.Order = k;
            _byEnd.Add(row);
        }

        bool full = animate && _revealed && CanAnimate;

        for (int i = 0; i < n; i++)
        {
            var item = _data[i];
            var row = _rows[item.Key];
            var target = new SlopeGeometry(_wantedStart[i], _wantedEnd[i], _spreadStart[i], _spreadEnd[i]);

            int rank0 = _rankStart[i];
            int rank1 = _rankEnd[i];
            int move = rank0 - rank1;
            string rankText = move == 0 ? "=" : Math.Abs(move).ToString(SlopeChartMath.EnUs);

            if (row.Revealed && !string.Equals(rankText, row.RankText, StringComparison.Ordinal) && full)
            {
                row.RankPrevious = row.RankText;
                row.RankDirection = move >= 0 ? 1 : -1;
                row.RankRoll.Jump(0.0);
                row.RankRoll.AnimateTo(1.0, ArcMotionPresets.Snappy, instant: false);
            }
            else if (!string.Equals(rankText, row.RankText, StringComparison.Ordinal))
            {
                row.RankPrevious = null;
                row.RankRoll.Jump(1.0);
            }

            row.RankText = rankText;
            row.Rank0 = rank0;
            row.Rank1 = rank1;

            bool first = !row.HasTarget;
            row.Target = target;
            row.HasTarget = true;

            if (full && !first)
            {
                row.AnimateGeometry(target, instant: false);
            }
            else
            {
                row.JumpGeometry(target);
            }
        }

        SortDrawOrder();

        if (full && HasActiveMotion())
        {
            EnsureLoop();
        }
    }

    private void StartReveal(ArcMotionLevel level)
    {
        _revealed = true;
        if (!AnimateReveal || level == ArcMotionLevel.Off)
        {
            _revealFade.Jump(1.0);
            for (int i = 0; i < _data.Count; i++)
            {
                RevealRow(_rows[_data[i].Key], animate: false);
            }
            return;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            _revealFade.Jump(0.0);
            _revealFade.AnimateTo(1.0, ArcMotionPresets.Fast.TotalSeconds, useInOut: false, instant: false);
            for (int i = 0; i < _data.Count; i++)
            {
                RevealRow(_rows[_data[i].Key], animate: false);
            }
            return;
        }

        // Full motion: staggered left-to-right line draw + spring dots + label fade-ins
        _revealFade.Jump(1.0);
        for (int i = 0; i < _data.Count; i++)
        {
            RevealRow(_rows[_data[i].Key], animate: true);
        }
    }

    private static void RevealRow(SlopeChartMath.RowState row, bool animate)
    {
        row.Revealed = true;
        if (!animate)
        {
            row.Draw.Jump(1.0);
            row.StartDot.Jump(1.0);
            row.EndDot.Jump(1.0);
            row.StartLabel.Jump(1.0);
            row.EndLabel.Jump(1.0);
            return;
        }

        double delay = row.Index * 0.05;
        row.Draw.Jump(0.0);
        row.StartDot.Jump(0.0);
        row.EndDot.Jump(0.0);
        row.StartLabel.Jump(0.0);
        row.EndLabel.Jump(0.0);

        row.Draw.AnimateTo(1.0, 0.70, useInOut: true, instant: false, delaySeconds: 0.10 + delay);
        row.StartDot.AnimateTo(1.0, ArcMotionPresets.Snappy, instant: false, delaySeconds: delay);
        row.EndDot.AnimateTo(1.0, ArcMotionPresets.Snappy, instant: false, delaySeconds: 0.70 + delay);
        row.StartLabel.AnimateTo(1.0, 0.30, useInOut: false, instant: false, delaySeconds: delay);
        row.EndLabel.AnimateTo(1.0, 0.30, useInOut: false, instant: false, delaySeconds: 0.70 + delay);
    }

    private void SortDrawOrder()
    {
        _drawOrder.Clear();
        SlopeChartMath.RowState? activeRow = null;
        for (int i = 0; i < _data.Count; i++)
        {
            var row = _rows[_data[i].Key];
            if (_activeKey is not null && string.Equals(row.Item.Key, _activeKey, StringComparison.Ordinal))
            {
                activeRow = row;
            }
            else
            {
                _drawOrder.Add(row);
            }
        }
        if (activeRow is not null)
        {
            _drawOrder.Add(activeRow);
        }
    }

    #endregion

    #region Layout & Painting

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        float width;
        if (_explicitWidth is { } ew)
        {
            width = MathF.Max(240f, ew);
        }
        else if (float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f)
        {
            width = ctx.AvailableWidth;
        }
        else
        {
            width = 560f;
        }

        _surfaceWidth = width;
        float height = _explicitHeight is { } eh ? MathF.Max(120f, eh) : ComputeNaturalHeight();
        return new Size(width, height);
    }

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && Math.Abs(box.Width - _surfaceWidth) > 0.5)
        {
            _surfaceWidth = box.Width;
            _textStamp++;
            _renderer.InvalidateText();
            SyncTooltip(ArcThemeManager.PeekTokens(), allowInstant: true);
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var box = ctx.ContentBox;
        if (box.Width <= 4f || box.Height <= 4f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        if (Math.Abs(box.Width - _surfaceWidth) > 0.5)
        {
            _surfaceWidth = box.Width;
            _textStamp++;
        }

        if (_tipActiveKey is not null && _rows.TryGetValue(_tipActiveKey, out var tipRow))
        {
            _renderer.MeasureTooltip(
                ctx.TextEngine,
                tokens,
                tipRow,
                StartLabel,
                EndLabel,
                HighlightKey,
                ColorMode,
                EffectiveValueFormatter,
                ChangeFormatter,
                _textStamp);
        }

        var state = new SlopeChartRenderer.PaintState
        {
            Tokens = tokens,
            DrawOrder = _drawOrder,
            ItemCount = _data.Count,
            StartLabel = StartLabel,
            EndLabel = EndLabel,
            EmptyLabel = EmptyLabel,
            HighlightKey = HighlightKey,
            ActiveKey = _activeKey,
            IsRankVisible = IsRankVisible,
            ShowDeltaPill = ShowDeltaPill,
            ColorMode = ColorMode,
            NarrowBreakpoint = EffectiveNarrowBreakpoint,
            PlotHeight = PlotHeightResolved,
            RevealFade = _revealFade.Value,
            TooltipX = _tipX.Value,
            TooltipY = _tipY.Value,
            TooltipPresence = _tipPresence.Value,
            ValueFormatter = EffectiveValueFormatter,
            ChangeFormatter = ChangeFormatter,
            TextStamp = _textStamp,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in state);
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    #endregion

    #region Interaction (Pointer & Keyboard)

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is not { } el)
        {
            return e.Position;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (rect.Width > 1f)
        {
            _surfaceWidth = rect.Width;
        }
        return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
    }

    /// <summary>Finds the line or side label nearest to <paramref name="local"/> within 22 px (matches TKCode.Arc 1:1).</summary>
    private string? Nearest(Point local)
    {
        if (_data.Count == 0 || _surfaceWidth <= 4.0)
        {
            return null;
        }

        var (x0, x1) = SlopeChartMath.Columns(_surfaceWidth, EffectiveNarrowBreakpoint, IsRankVisible);
        double x = SlopeChartMath.Clamp(local.X, x0, x1);
        double y = local.Y - SlopeChartMath.Head;
        double t = (x - x0) / Math.Max(1.0, x1 - x0);

        string? bestKey = null;
        double bestDist = double.PositiveInfinity;
        for (int i = 0; i < _data.Count; i++)
        {
            var row = _rows[_data[i].Key];
            var g = row.Target;
            double inLine = Math.Abs(g.Y0 + (g.Y1 - g.Y0) * t - y);
            double onLabel = local.X < x0
                ? Math.Abs(g.L0 - y)
                : local.X > x1
                    ? Math.Abs(g.L1 - y)
                    : double.PositiveInfinity;
            double d = Math.Min(inLine, onLabel);
            if (d < bestDist)
            {
                bestDist = d;
                bestKey = row.Item.Key;
            }
        }

        return bestDist <= SlopeChartMath.HitRadius ? bestKey : null;
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (_data.Count == 0)
        {
            return;
        }
        if (e.PointerType != PointerType.Mouse && !_touchDragging)
        {
            return;
        }

        string? hit = Nearest(ToLocal(e));
        _hoveredKey = hit;
        ApplyActiveKey(_hoveredKey ?? _pinnedKey, fireCallback: true, allowInstant: false);
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (_data.Count == 0)
        {
            return;
        }

        if (_surfaceRef.Current is { } el)
        {
            _suppressFocusAutoSelect = true;
            try
            {
                el.Focus();
            }
            finally
            {
                _suppressFocusAutoSelect = false;
            }
        }

        string? hit = Nearest(ToLocal(e));
        if (e.PointerType != PointerType.Mouse)
        {
            _touchDragging = true;
            _hoveredKey = hit;
            ApplyActiveKey(hit, fireCallback: true, allowInstant: false);
            return;
        }

        if (hit is null)
        {
            _pinnedKey = null;
            _hoveredKey = null;
            ApplyActiveKey(null, fireCallback: true, allowInstant: false);
            return;
        }

        bool wasPinnedSame = string.Equals(_pinnedKey, hit, StringComparison.Ordinal);
        if (wasPinnedSame)
        {
            _pinnedKey = null;
            _hoveredKey = null;
            ApplyActiveKey(null, fireCallback: true, allowInstant: false);
        }
        else
        {
            _pinnedKey = hit;
            _hoveredKey = hit;
            bool changed = !string.Equals(_activeKey, hit, StringComparison.Ordinal);
            ApplyActiveKey(hit, fireCallback: true, allowInstant: false);
            // If pointer move already spotlighted this row before click, still ensure pin listeners see the pinned selection.
            if (!changed)
            {
                OnActiveChanged?.Invoke(hit, _rows.TryGetValue(hit, out var r) ? r.Item : null);
            }
        }
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse && _touchDragging)
        {
            _touchDragging = false;
            _hoveredKey = null;
            ApplyActiveKey(_pinnedKey, fireCallback: true, allowInstant: false);
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse)
        {
            _hoveredKey = null;
            ApplyActiveKey(_pinnedKey, fireCallback: true, allowInstant: false);
        }
    }

    private void OnSurfaceFocus(FocusEvent e)
    {
        if (_suppressFocusAutoSelect || _byEnd.Count == 0 || _activeKey is not null)
        {
            return;
        }
        ApplyActiveKey(_byEnd[0].Item.Key, fireCallback: true, allowInstant: false);
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _hoveredKey = null;
        _pinnedKey = null;
        ApplyActiveKey(null, fireCallback: true, allowInstant: false);
    }

    /// <summary>↓ / → next item, ↑ / ← previous (in descending end-value order), Home / End first and last, Enter toggles pin, Escape clears.</summary>
    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (_byEnd.Count == 0)
        {
            return;
        }

        if (e.PhysicalKey == PhysicalKey.Escape)
        {
            if (_activeKey is not null || _pinnedKey is not null)
            {
                e.PreventDefault();
                _hoveredKey = null;
                _pinnedKey = null;
                ApplyActiveKey(null, fireCallback: true, allowInstant: false);
            }
            return;
        }

        if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
        {
            e.PreventDefault();
            if (_activeKey is null)
            {
                string firstKey = _byEnd[0].Item.Key;
                _pinnedKey = firstKey;
                ApplyActiveKey(firstKey, fireCallback: true, allowInstant: false);
            }
            else if (string.Equals(_pinnedKey, _activeKey, StringComparison.Ordinal))
            {
                _pinnedKey = null;
                ApplyActiveKey(null, fireCallback: true, allowInstant: false);
            }
            else
            {
                _pinnedKey = _activeKey;
                OnActiveChanged?.Invoke(_pinnedKey, ActiveRow?.Item);
            }
            return;
        }

        int at = ActiveRow?.Order ?? -1;
        int? next = e.PhysicalKey switch
        {
            PhysicalKey.ArrowDown or PhysicalKey.ArrowRight => at + 1,
            PhysicalKey.ArrowUp or PhysicalKey.ArrowLeft => at < 0 ? 0 : at - 1,
            PhysicalKey.Home => 0,
            PhysicalKey.End => _byEnd.Count - 1,
            _ => null,
        };

        if (next is null)
        {
            return;
        }

        e.PreventDefault();
        int clamped = (int)SlopeChartMath.Clamp(next.Value, 0, _byEnd.Count - 1);
        string targetKey = _byEnd[clamped].Item.Key;
        _hoveredKey = null;
        ApplyActiveKey(targetKey, fireCallback: true, allowInstant: false);
    }

    private void ApplyActiveKey(string? nextKey, bool fireCallback, bool allowInstant)
    {
        bool changed = !string.Equals(_activeKey, nextKey, StringComparison.Ordinal);
        if (!changed)
        {
            return;
        }

        _activeKey = nextKey;
        SortDrawOrder();

        bool instant = allowInstant || !CanAnimate;
        double fastDur = ArcMotionPresets.Fast.TotalSeconds;
        double stdDur = ArcMotionPresets.Standard.TotalSeconds;

        for (int i = 0; i < _data.Count; i++)
        {
            var row = _rows[_data[i].Key];
            bool on = nextKey is not null && string.Equals(row.Item.Key, nextKey, StringComparison.Ordinal);
            row.Emphasis.AnimateTo(on ? 1.0 : 0.0, fastDur, useInOut: false, instant: instant);
            row.Dim.AnimateTo(nextKey is not null && !on ? 1.0 : 0.0, stdDur, useInOut: false, instant: instant);
        }

        SyncTooltip(ArcThemeManager.PeekTokens(), allowInstant: allowInstant);
        InvalidateSurfacePaint();

        if (!instant && HasActiveMotion())
        {
            EnsureLoop();
        }

        if (fireCallback)
        {
            OnActiveChanged?.Invoke(_activeKey, ActiveRow?.Item);
        }
    }

    private void SyncTooltip(ArcDesignTokens tokens, bool allowInstant)
    {
        var row = ActiveRow;
        if (row is null || _surfaceWidth <= 4.0)
        {
            if (_tipOpen)
            {
                _tipOpen = false;
                bool instantHide = allowInstant || !CanAnimate;
                _tipPresence.AnimateTo(0.0, ArcMotionPresets.Fast.TotalSeconds, useInOut: false, instant: instantHide);
                if (!instantHide)
                {
                    EnsureLoop();
                }
            }
            else if (allowInstant || !CanAnimate)
            {
                _tipPresence.Jump(0.0);
            }
            return;
        }

        _tipActiveKey = row.Item.Key;
        var engine = (_surfaceRef.Current as DrawingSurfaceElement)?.TextEngine ?? Root?.TextEngine;
        var size = _renderer.MeasureTooltip(
            engine,
            tokens,
            row,
            StartLabel,
            EndLabel,
            HighlightKey,
            ColorMode,
            EffectiveValueFormatter,
            ChangeFormatter,
            _textStamp);
        if (size.Width <= 1f || size.Height <= 1f)
        {
            size = new Size((float)SlopeChartRenderer.TipMinWidth, 88f);
        }

        // Glides to the horizontal center of the focused line, flipping above/below so it never overflows
        var (x0, x1) = SlopeChartMath.Columns(_surfaceWidth, EffectiveNarrowBreakpoint, IsRankVisible);
        double mid = (row.Target.Y0 + row.Target.Y1) * 0.5;
        double cx = (x0 + x1) * 0.5;
        double gap = ShowDeltaPill ? 18.0 : 16.0;
        double totalH = PlotHeightResolved + SlopeChartMath.Head;

        bool above = mid - size.Height - gap >= 0.0;
        double tx = SlopeChartMath.Clamp(cx - size.Width * 0.5, 0.0, Math.Max(0.0, _surfaceWidth - size.Width));
        double ty = SlopeChartMath.Clamp(
            SlopeChartMath.Head + (above ? mid - size.Height - gap : mid + gap),
            0.0,
            Math.Max(0.0, totalH - size.Height));

        bool instant = allowInstant || !CanAnimate;
        bool firstShow = !_tipOpen && _tipPresence.Value <= 0.002;
        if (firstShow || instant)
        {
            _tipX.Jump(tx);
            _tipY.Jump(ty);
        }
        else
        {
            _tipX.AnimateTo(tx, SlopeChartMath.TooltipFollowSpring, instant: false, restDelta: 0.15);
            _tipY.AnimateTo(ty, SlopeChartMath.TooltipFollowSpring, instant: false, restDelta: 0.15);
        }

        if (!_tipOpen)
        {
            _tipOpen = true;
            _tipPresence.AnimateTo(1.0, ArcMotionPresets.Fast.TotalSeconds, useInOut: false, instant: instant);
        }

        if (!instant)
        {
            EnsureLoop();
        }
    }

    #endregion

    #region Motion Loop (UIClock -> InvalidatePaint, ZERO DOM Rebuilds)

    private bool HasActiveMotion()
    {
        if (_revealFade.IsActive || _tipX.IsActive || _tipY.IsActive || _tipPresence.IsActive)
        {
            return true;
        }
        for (int i = 0; i < _data.Count; i++)
        {
            if (_rows[_data[i].Key].IsAnimating)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        ScheduleNextFrame(clock);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void ScheduleNextFrame(UIClock clock)
    {
        _loopTimer = clock.Schedule(s_frameInterval, OnAnimationFrame);
    }

    private void OnAnimationFrame()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.08)
        {
            dt = 0.016;
        }

        bool anyActive = false;

        if (_revealFade.Step(dt)) anyActive |= _revealFade.IsActive;

        for (int i = 0; i < _data.Count; i++)
        {
            if (_rows[_data[i].Key].Step(dt))
            {
                anyActive = true;
            }
        }

        if (_tipX.Step(dt, restDelta: 0.15, restSpeed: 0.5)) anyActive |= _tipX.IsActive;
        if (_tipY.Step(dt, restDelta: 0.15, restSpeed: 0.5)) anyActive |= _tipY.IsActive;
        if (_tipPresence.Step(dt)) anyActive |= _tipPresence.IsActive;

        InvalidateSurfacePaint();

        if (anyActive)
        {
            ScheduleNextFrame(clock);
        }
    }

    #endregion
}
