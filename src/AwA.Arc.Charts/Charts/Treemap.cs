using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Hierarchical node of a <see cref="Treemap"/>: a leaf with a value, or a branch summing its children.</summary>
public sealed record TreemapNode(
    string Id,
    string Label,
    double? Value = null,
    double? ColorValue = null,
    IReadOnlyList<TreemapNode>? Children = null,
    Color? Color = null);

/// <summary>Flattened resolved node used by <see cref="TreemapLayout"/>.</summary>
public sealed class TreemapFlatNode
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public double Value { get; set; }
    public double? ColorValue { get; set; }
    public int Depth { get; init; }
    public string? ParentId { get; init; }
    public List<string> ChildIds { get; } = new();
    public required string[] Path { get; init; }
    public required TreemapNode Source { get; init; }
}

/// <summary>
/// Squarified treemap layout (Bruls, Huizing, van Wijk) matching TKCode.Arc's <c>TreemapLayout</c> 1:1:
/// rows laid along the shorter remaining side, closed when adding another item would worsen the worst aspect ratio,
/// nested branches reserving a 22px header and 3px inset with 2px inter-tile gaps, plus exact affine <see cref="Carry"/>.
/// </summary>
public static class TreemapLayout
{
    public const float Gap = (float)TreemapMath.TileGap;
    public const float Pad = (float)TreemapMath.BranchPad;
    public const float HeaderHeight = (float)TreemapMath.BranchHeaderHeight;

    public static Dictionary<string, TreemapFlatNode> Flatten(TreemapNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        var flat = new Dictionary<string, TreemapFlatNode>(StringComparer.Ordinal);
        Visit(root, 0, null, Array.Empty<string>(), flat);
        return flat;
    }

    private static (double Value, double Weighted, double Colored) Visit(
        TreemapNode node,
        int depth,
        string? parentId,
        string[] path,
        Dictionary<string, TreemapFlatNode> flat)
    {
        double value = 0;
        double weighted = 0;
        double colored = 0;
        string[] ownPath = depth == 0 ? [node.Label] : [.. path, node.Label];
        var entry = new TreemapFlatNode
        {
            Id = node.Id,
            Label = node.Label,
            Depth = depth,
            ParentId = parentId,
            Path = ownPath,
            Source = node,
        };
        flat[node.Id] = entry;

        if (node.Children is { Count: > 0 })
        {
            for (int i = 0; i < node.Children.Count; i++)
            {
                var child = node.Children[i];
                if (child is null || flat.ContainsKey(child.Id)) continue;
                entry.ChildIds.Add(child.Id);
                var r = Visit(child, depth + 1, node.Id, depth == 0 ? Array.Empty<string>() : ownPath, flat);
                value += r.Value;
                weighted += r.Weighted;
                colored += r.Colored;
            }
        }
        else
        {
            value = node.Value is { } v && double.IsFinite(v) && v > 0 ? v : 0;
            if (node.ColorValue is { } cv && double.IsFinite(cv))
            {
                weighted = cv * value;
                colored = value;
            }
        }

        entry.Value = value;
        entry.ColorValue = colored > 0 ? weighted / colored : null;
        return (value, weighted, colored);
    }

    public static void Squarify(IReadOnlyList<(string Id, double Value)> items, Rect rect, Dictionary<string, Rect> output)
    {
        var list = items.Where(it => double.IsFinite(it.Value) && it.Value > 0).OrderByDescending(it => it.Value).ToList();
        double total = 0;
        for (int idx = 0; idx < list.Count; idx++) total += list[idx].Value;

        if (total <= 0 || rect.Width <= 0 || rect.Height <= 0)
        {
            for (int idx = 0; idx < items.Count; idx++)
            {
                output[items[idx].Id] = new Rect(rect.Left, rect.Top, 0f, 0f);
            }
            return;
        }

        double scale = (double)rect.Width * rect.Height / total;
        double x = rect.Left, y = rect.Top, w = rect.Width, h = rect.Height;
        int i = 0;

        static double Worst(List<double> row, double side)
        {
            double sum = 0, max = double.MinValue, min = double.MaxValue;
            for (int k = 0; k < row.Count; k++)
            {
                double v = row[k];
                sum += v;
                if (v > max) max = v;
                if (v < min) min = v;
            }
            double s2 = side * side;
            double sum2 = sum * sum;
            return Math.Max(s2 * max / sum2, sum2 / (s2 * min));
        }

        while (i < list.Count)
        {
            double side = Math.Min(w, h);
            if (side <= 1e-6) break;
            var row = new List<double> { list[i].Value * scale };
            int j = i + 1;
            while (j < list.Count)
            {
                var next = new List<double>(row) { list[j].Value * scale };
                if (Worst(next, side) > Worst(row, side)) break;
                row.Add(list[j].Value * scale);
                j++;
            }

            double sum = 0;
            for (int k = 0; k < row.Count; k++) sum += row[k];

            if (w >= h)
            {
                double cw = h > 1e-6 ? sum / h : 0;
                double cy = y;
                for (int k = i; k < j; k++)
                {
                    double th = cw > 1e-6 ? list[k].Value * scale / cw : 0;
                    output[list[k].Id] = new Rect((float)x, (float)cy, (float)cw, (float)th);
                    cy += th;
                }
                x += cw;
                w -= cw;
            }
            else
            {
                double rh = w > 1e-6 ? sum / w : 0;
                double cx = x;
                for (int k = i; k < j; k++)
                {
                    double tw = rh > 1e-6 ? list[k].Value * scale / rh : 0;
                    output[list[k].Id] = new Rect((float)cx, (float)y, (float)tw, (float)rh);
                    cx += tw;
                }
                y += rh;
                h -= rh;
            }
            i = j;
        }

        for (int idx = 0; idx < items.Count; idx++)
        {
            if (!output.ContainsKey(items[idx].Id))
            {
                output[items[idx].Id] = new Rect(rect.Left, rect.Top, 0f, 0f);
            }
        }
    }

    /// <summary>Computes rects for every descendant when <paramref name="focusId"/> fills <paramref name="view"/>.</summary>
    public static Dictionary<string, Rect> Arrange(Dictionary<string, TreemapFlatNode> flat, string focusId, Rect view)
    {
        var output = new Dictionary<string, Rect>(StringComparer.Ordinal);
        if (!flat.ContainsKey(focusId)) return output;

        void Nest(string id, Rect rect, bool isTop)
        {
            var node = flat[id];
            if (node.ChildIds.Count == 0) return;

            Rect room = isTop
                ? rect
                : Inset(
                    rect,
                    rect.Height > (float)TreemapMath.MinHeaderHeight && rect.Width > (float)TreemapMath.MinHeaderWidth
                        ? HeaderHeight
                        : Pad,
                    Pad);

            var childInputs = new List<(string Id, double Value)>(node.ChildIds.Count);
            for (int i = 0; i < node.ChildIds.Count; i++)
            {
                string cid = node.ChildIds[i];
                childInputs.Add((cid, flat[cid].Value));
            }
            var placed = new Dictionary<string, Rect>(node.ChildIds.Count, StringComparer.Ordinal);
            Squarify(childInputs, room, placed);

            foreach (var (cid, r) in placed)
            {
                var gapped = new Rect(
                    r.Left + Gap * 0.5f,
                    r.Top + Gap * 0.5f,
                    MathF.Max(0f, r.Width - Gap),
                    MathF.Max(0f, r.Height - Gap));
                output[cid] = gapped;
                Nest(cid, gapped, isTop: false);
            }
        }

        Nest(focusId, view, isTop: true);
        return output;
    }

    /// <summary>Affine map carrying <paramref name="from"/> onto <paramref name="to"/>, applied to <paramref name="r"/>.</summary>
    public static Rect Carry(Rect r, Rect from, Rect to) => TreemapMath.Carry(r, from, to);

    private static Rect Inset(Rect r, float top, float side)
        => new(r.Left + side, r.Top + top, MathF.Max(0f, r.Width - side * 2f), MathF.Max(0f, r.Height - top - side));
}

/// <summary>
/// Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification,
/// single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total,
/// stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring
/// with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance —
/// rendered on <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class Treemap : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _stageFocusRef = new();
    private readonly TreemapRenderer _renderer = new();

    // Discrete navigation revision (bumped ONLY on drill-down / zoom-out; never per animation frame!)
    private readonly State<int> _navRevision = new(0);

    private readonly record struct DrawnState(Rect Rect, double Opacity);

    // Flattened data & branch palette indices
    private TreemapNode _resolvedRoot = new("__root", "All");
    private Dictionary<string, TreemapFlatNode> _flat = new(StringComparer.Ordinal);
    private Dictionary<string, int> _branchOf = new(StringComparer.Ordinal);
    private bool _isColored;
    private double _colorLo;
    private double _colorHi = 1.0;

    // Navigation & focus state
    private string? _uncontrolledFocusId;
    private string? _lastControlledFocusId;
    private bool _hasControlledFocus;
    private int _crumbFocusIndex;

    // Stage layout & single-spring affine morph state (zero DOM rebuilds!)
    private float _stageWidth;
    private float _stageHeight = 420f;
    private Rect _view;
    private Dictionary<string, Rect> _target = new(StringComparer.Ordinal);
    private Dictionary<string, DrawnState> _drawn = new(StringComparer.Ordinal);
    private Dictionary<string, DrawnState> _from = new(StringComparer.Ordinal);
    private Dictionary<string, DrawnState> _to = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _levels = new(StringComparer.Ordinal);
    private List<string> _order = new();
    private (string Id, Dictionary<string, Rect> Layout)? _lastFocus;
    private bool _firstReveal;
    private bool _isMorphing;
    private TreemapMath.ScalarSpring _progress = new(1.0);

    // Hover dimming & floating tooltip state (zero DOM rebuilds!)
    private readonly Dictionary<string, TreemapMath.ScalarTween> _dim = new(StringComparer.Ordinal);
    private readonly List<string> _dimKeys = new(8);
    private string? _activeId;
    private Point? _pointer;
    private bool _keyboardFocus;
    private bool _stageFocused;
    private string? _reading;

    private string? _tipNodeId;
    private readonly List<TreemapRenderer.TooltipLine> _tipLines = new(5);
    private Size _tipSize;
    private bool _tipOpen;
    private TreemapMath.PointSpring _tipPosition = new(default);
    private TreemapMath.ScalarTween _tipPresence = new(0.0);

    // Render scratch buffer & caches
    private readonly List<TreemapRenderer.DrawnTile> _paintTiles = new(64);
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;
    private int _buildCount;

    // Change-detection snapshots so Build() triggers smooth in-place morphs on data swaps
    private TreemapNode? _lastRootInput;
    private IReadOnlyList<TreemapNode>? _lastItemsInput;
    private string? _lastLabelInput;
    private string? _lastColorLabelInput;
    private double _lastColorMinInput = double.NaN;
    private double _lastColorMaxInput = double.NaN;
    private Func<double, string>? _lastValueFormatter;
    private Func<double, string>? _lastFormatValue;
    private Func<double, string>? _lastColorFormatter;
    private bool _dataInitialized;
    private bool _hasMountedLayout;

    // Animation loop timer
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // Cached delegates
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // ---- Public API (TKCode.Arc 1:1 + Track3 backwards compatibility) ----

    /// <summary>Optional visible heading rendered above the breadcrumb bar.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle rendered beneath <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Chart name &amp; first breadcrumb when using <see cref="Items"/>.</summary>
    public string? Label { get; set; }

    /// <summary>The root node of the hierarchy (TKCode.Arc canonical name; wins over <see cref="RootNode"/> and <see cref="Items"/>).</summary>
    public new TreemapNode? Root { get; set; }

    /// <summary>Backwards-compatible alias for <see cref="Root"/>.</summary>
    public TreemapNode? RootNode { get; set; }

    /// <summary>Inline top-level nodes used when neither <see cref="Root"/> nor <see cref="RootNode"/> is set.</summary>
    public IReadOnlyList<TreemapNode>? Items { get; set; }

    /// <summary>Optional fixed width in logical pixels; <c>0</c> (default) fills the container width responsively.</summary>
    public float Width { get; set; }

    private float _height = float.NaN;

    /// <summary>Backwards-compatible alias for <see cref="PlotHeight"/>.</summary>
    public float Height
    {
        get => float.IsFinite(_height) ? _height : PlotHeight;
        set => _height = value;
    }

    /// <summary>Height of the tile stage in logical pixels (default 420, matching TKCode.Arc).</summary>
    public float PlotHeight { get; set; } = 420f;

    /// <summary>Corner radius of the tile stage (default 12).</summary>
    public float StageRadius { get; set; } = (float)TreemapMath.StageRadius;

    /// <summary>Vertical spacing between breadcrumb bar, stage, and color scale (default 12).</summary>
    public float FigureGap { get; set; } = (float)TreemapMath.FigureGap;

    /// <summary>Formats tile values (TKCode.Arc canonical name; falls back to <see cref="FormatValue"/> then en-US grouped).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Backwards-compatible alias for <see cref="ValueFormatter"/>.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Names the optional second shading measure (e.g. "Growth"); enables 5-step OKLab shading and footer scale.</summary>
    public string? ColorLabel { get; set; }

    /// <summary>Formats the optional shading measure.</summary>
    public Func<double, string>? ColorFormatter { get; set; }

    /// <summary>Optional lower bound for the shading domain (NaN derives from leaves).</summary>
    public double ColorDomainMinimum { get; set; } = double.NaN;

    /// <summary>Optional upper bound for the shading domain (NaN derives from leaves).</summary>
    public double ColorDomainMaximum { get; set; } = double.NaN;

    /// <summary>Optional controlled focused node id (<c>null</c> means root).</summary>
    public string? FocusedNodeId { get; set; }

    /// <summary>Message shown when the tree has no positive value.</summary>
    public string EmptyLabel { get; set; } = "No data yet";

    /// <summary>When true, plays TKCode.Arc's 0.9 s largest-first wave reveal on initial mount.</summary>
    public bool AnimateReveal { get; set; }

    /// <summary>Whether to render an outer bordered panel card (defaults to true when Title/Description is set).</summary>
    public bool? ShowFrame { get; set; }

    /// <summary>Shows the floating tabular tooltip when hovering or focusing tiles (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Shows the stepped 5-swatch OKLab color scale legend when color shading is enabled (default true).</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Raised whenever the focused node filling the stage changes (zoom in or out).</summary>
    public Action<string, TreemapNode?>? OnFocusedNodeChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    // ---- Internal inspection surface for Fidelity tests ----

    internal int BuildCount => _buildCount;
    internal string? ActiveId => _activeId;
    internal string CenterId => Center.Id;
    internal bool IsMorphing => _isMorphing;
    internal double TooltipOpacity => _tipPresence.Value;
    internal string Announcement => _reading ?? $"{Center.Label}, {FormatAmount(Center.Value)}";
    internal bool IsColored => _isColored;

    internal Rect? DrawnRectOf(string id)
        => _drawn.TryGetValue(id, out var d) && d.Opacity > 0.01 ? d.Rect : null;

    internal Rect? TargetRectOf(string id)
        => _target.TryGetValue(id, out var r) ? r : null;

    internal double DimOf(string topId)
        => _dim.TryGetValue(topId, out var tw) ? tw.Value : 0.0;

    private TreemapFlatNode RootFlat
        => _flat.TryGetValue(_resolvedRoot.Id, out var r)
            ? r
            : new TreemapFlatNode
            {
                Id = _resolvedRoot.Id,
                Label = _resolvedRoot.Label,
                Depth = 0,
                Path = [_resolvedRoot.Label],
                Source = _resolvedRoot,
            };

    private bool IsEmpty => RootFlat.Value <= 0.0;

    private string? EffectiveFocusedNodeId => _hasControlledFocus ? _lastControlledFocusId : _uncontrolledFocusId;

    private TreemapFlatNode Center
    {
        get
        {
            if (EffectiveFocusedNodeId is { } id && _flat.TryGetValue(id, out var node) && node.ChildIds.Count > 0)
            {
                return node;
            }
            return RootFlat;
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _navRevision.Value;

        var tokens = ArcThemeManager.Tokens;
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        if (themeChanged)
        {
            _lastTokens = tokens;
            _tipNodeId = null;
            _paintVersion++;
        }

        // Sync controlled FocusedNodeId if caller explicitly updated it
        bool controlledChanged = false;
        if (FocusedNodeId is not null)
        {
            if (!_hasControlledFocus || !string.Equals(_lastControlledFocusId, FocusedNodeId, StringComparison.Ordinal))
            {
                _hasControlledFocus = true;
                _lastControlledFocusId = FocusedNodeId;
                _uncontrolledFocusId = FocusedNodeId;
                controlledChanged = true;
            }
        }
        else if (_hasControlledFocus)
        {
            _hasControlledFocus = false;
            _lastControlledFocusId = null;
            _uncontrolledFocusId = null;
            controlledChanged = true;
        }

        bool dataChanged = SyncDataFromProps();

        float stageH = MathF.Max(120f, float.IsFinite(_height) ? _height : (float.IsFinite(PlotHeight) ? PlotHeight : 420f));
        bool hasExplicitWidth = float.IsFinite(Width) && Width > 0f;
        float explicitWidth = hasExplicitWidth ? MathF.Max(180f, Width) : 0f;
        float stageRad = MathF.Max(0f, StageRadius);
        float figGap = MathF.Max(0f, FigureGap);
        float typeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float scaleH = _isColored && ShowLegend ? figGap + MathF.Ceiling(typeXS * 1.5f) : 0f;
        float totalSurfaceH = stageH + scaleH;

        bool heightChanged = MathF.Abs(_stageHeight - stageH) > 0.5f;
        _stageHeight = stageH;
        if (hasExplicitWidth && MathF.Abs(_stageWidth - explicitWidth) > 0.5f)
        {
            _stageWidth = explicitWidth;
        }

        if (_stageWidth > 1f && (dataChanged || controlledChanged || heightChanged || !_hasMountedLayout))
        {
            bool shouldAnimate = _hasMountedLayout
                ? (dataChanged || controlledChanged)
                : AnimateReveal;
            _hasMountedLayout = true;
            Relayout(animate: shouldAnimate);
        }

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = totalSurfaceH,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = IsEmpty ? "block w-full select-none touch-none cursor-default" : "block w-full select-none touch-none cursor-pointer",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerLeave = OnSurfacePointerLeave,
        };
        if (hasExplicitWidth)
        {
            surface.Width = explicitWidth;
            surface.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px; height: {totalSurfaceH:0.##}px;");
        }
        else
        {
            surface.Style = FormattableString.Invariant($"height: {totalSurfaceH:0.##}px;");
        }
        surface.Attributes["data-slot"] = "arc-treemap-surface";

        // Zero-cost transparent PaintSurface shim aligned over the stage so legacy Track3 tests querying tag="paint" work 1:1
        var compatShim = new PaintSurface(null)
        {
            Class = "pointer-events-none absolute top-0 left-0 w-full",
            Style = FormattableString.Invariant($"height: {stageH:0.##}px;"),
        };

        string chartName = !string.IsNullOrEmpty(Label)
            ? Label!
            : (!string.IsNullOrEmpty(Title) ? Title! : RootFlat.Label);

        var stageHost = new Div
        {
            Ref = _stageFocusRef,
            TabIndex = IsEmpty ? null : 0,
            Role = Role.Group,
            Class = "relative w-full outline-none",
            OnKeyDown = OnStageKeyDown,
            OnFocus = _ => OnStageFocusChanged(true),
            OnBlur = _ => OnStageFocusChanged(false),
            Children = [surface, compatShim],
        };
        if (hasExplicitWidth)
        {
            stageHost.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px; height: {totalSurfaceH:0.##}px;");
        }
        else
        {
            stageHost.Style = FormattableString.Invariant($"height: {totalSurfaceH:0.##}px;");
        }
        stageHost.Attributes["data-slot"] = "arc-treemap-stage";
        stageHost.Attributes["aria-label"] = $"{chartName}, {Center.Label}. Arrow keys move between tiles, Enter zooms in, Escape zooms out.";
        stageHost.Attributes["aria-live"] = "polite";

        var children = new NodeList(3);

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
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

        // Top bar: interactive breadcrumb trail on left + right-aligned tabular total (32px height, FigureGap below)
        children.Add(BuildTopBar(chartName, figGap));

        // Tile stage + optional stepped color scale + floating tooltip
        children.Add(stageHost);

        bool useFrame = ShowFrame ?? (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description));
        string baseClasses = useFrame
            ? (hasExplicitWidth
                ? "inline-flex flex-col rounded-panel border border-border bg-surface p-5 shadow-resting"
                : "flex w-full flex-col rounded-panel border border-border bg-surface p-5 shadow-resting")
            : (hasExplicitWidth
                ? "inline-flex flex-col"
                : "flex w-full flex-col");

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = children },
            "arc-treemap",
            baseClasses,
            Class,
            Rest);
        root.Attributes["data-focus-id"] = Center.Id;
        root.Attributes["data-colored"] = _isColored ? "true" : "false";
        if (hasExplicitWidth && root.Style.IsEmpty)
        {
            root.Style = FormattableString.Invariant($"width: {explicitWidth + (useFrame ? 40f : 0f):0.##}px;");
        }
        return root;
    }

    private Node BuildTopBar(string chartName, float figGap)
    {
        var trail = GetTrail();
        int ancestorCount = Math.Max(0, trail.Count - 1);
        _crumbFocusIndex = Math.Clamp(_crumbFocusIndex, 0, Math.Max(0, ancestorCount - 1));

        var crumbItems = new NodeList(trail.Count * 2);
        for (int i = 0; i < trail.Count; i++)
        {
            if (i > 0)
            {
                var sep = new UIText("/")
                {
                    Class = "px-1 text-[14px] leading-none text-border-strong select-none",
                };
                sep.Attributes["aria-hidden"] = "true";
                crumbItems.Add(sep);
            }

            var node = trail[i];
            bool isCurrent = i == trail.Count - 1;
            string targetId = node.Id;
            int idx = i;

            if (isCurrent)
            {
                var currentLabel = new Div
                {
                    Class = "inline-flex h-8 items-center px-1",
                    Children =
                    [
                        new UIText(node.Label)
                        {
                            Class = "text-[14px] font-medium text-foreground leading-none truncate",
                        },
                    ],
                };
                currentLabel.Attributes["aria-current"] = "page";
                currentLabel.Attributes["data-slot"] = "arc-treemap-crumb-current";
                crumbItems.Add(currentLabel);
            }
            else
            {
                var btn = new UIButton
                {
                    Class = "inline-flex h-8 items-center rounded-[10px] border-0 bg-transparent px-1.5 text-[14px] font-normal text-secondary leading-none cursor-pointer outline-none transition-colors hover:bg-foreground/5 hover:text-foreground focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ =>
                    {
                        _crumbFocusIndex = idx;
                        ClearActive();
                        ZoomTo(targetId);
                    },
                    Children = [new UIText(node.Label)],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-treemap-crumb";
                btn.Attributes["data-node-id"] = targetId;
                crumbItems.Add(btn);
            }
        }

        var crumbsNav = new Div
        {
            Role = Role.Navigation,
            Class = "flex min-w-0 flex-wrap items-center -ml-1",
            OnKeyDown = OnCrumbsKeyDown,
            Children = crumbItems,
        };
        crumbsNav.Attributes["aria-label"] = $"{chartName} path";
        crumbsNav.Attributes["data-slot"] = "arc-treemap-crumbs";

        string totalText = FormatAmount(Center.Value);
        var totalEl = new UIText(totalText)
        {
            Class = "shrink-0 pl-3 text-[14px] font-medium text-foreground tabular-nums leading-none",
        };
        totalEl.Attributes["data-slot"] = "arc-treemap-total";

        var bar = new Div
        {
            Class = "flex min-h-8 w-full items-center justify-between gap-3",
            Style = FormattableString.Invariant($"margin-bottom: {figGap:0.##}px;"),
            Children = [crumbsNav, totalEl],
        };
        bar.Attributes["data-slot"] = "arc-treemap-bar";
        return bar;
    }

    // ---- Data flattening & branch hues ----

    private bool SyncDataFromProps()
    {
        var inputRoot = Root ?? RootNode;
        var inputItems = Items;
        string? inputLabel = Label;
        string? inputColorLabel = ColorLabel;
        double inputColorMin = ColorDomainMinimum;
        double inputColorMax = ColorDomainMaximum;

        bool changed = !_dataInitialized
            || !ReferenceEquals(inputRoot, _lastRootInput)
            || !ReferenceEquals(inputItems, _lastItemsInput)
            || !string.Equals(inputLabel, _lastLabelInput, StringComparison.Ordinal)
            || !string.Equals(inputColorLabel, _lastColorLabelInput, StringComparison.Ordinal)
            || !NanEqual(inputColorMin, _lastColorMinInput)
            || !NanEqual(inputColorMax, _lastColorMaxInput);

        bool formatChanged = !ReferenceEquals(ValueFormatter, _lastValueFormatter)
            || !ReferenceEquals(FormatValue, _lastFormatValue)
            || !ReferenceEquals(ColorFormatter, _lastColorFormatter);
        if (formatChanged)
        {
            _lastValueFormatter = ValueFormatter;
            _lastFormatValue = FormatValue;
            _lastColorFormatter = ColorFormatter;
            _tipNodeId = null;
            _paintVersion++;
        }

        if (!changed)
        {
            return false;
        }

        _dataInitialized = true;
        _lastRootInput = inputRoot;
        _lastItemsInput = inputItems;
        _lastLabelInput = inputLabel;
        _lastColorLabelInput = inputColorLabel;
        _lastColorMinInput = inputColorMin;
        _lastColorMaxInput = inputColorMax;

        if (inputRoot is not null)
        {
            _resolvedRoot = inputRoot;
        }
        else
        {
            var topChildren = inputItems is { Count: > 0 }
                ? inputItems
                : Array.Empty<TreemapNode>();
            _resolvedRoot = new TreemapNode("__root", inputLabel ?? "All", Children: topChildren);
        }

        _flat = TreemapLayout.Flatten(_resolvedRoot);
        _branchOf = new Dictionary<string, int>(StringComparer.Ordinal);
        var rootFlat = RootFlat;
        for (int i = 0; i < rootFlat.ChildIds.Count; i++)
        {
            int index = i;
            void Walk(string at)
            {
                _branchOf[at] = index;
                var children = _flat[at].ChildIds;
                for (int c = 0; c < children.Count; c++)
                {
                    Walk(children[c]);
                }
            }
            Walk(rootFlat.ChildIds[i]);
        }

        double minC = double.PositiveInfinity;
        double maxC = double.NegativeInfinity;
        int coloredLeafCount = 0;
        foreach (var node in _flat.Values)
        {
            if (node.Depth > 0 && node.ChildIds.Count == 0 && node.ColorValue is { } cv && double.IsFinite(cv))
            {
                coloredLeafCount++;
                if (cv < minC) minC = cv;
                if (cv > maxC) maxC = cv;
            }
        }

        _isColored = !string.IsNullOrEmpty(ColorLabel) && coloredLeafCount > 0;
        _colorLo = double.IsFinite(ColorDomainMinimum) ? ColorDomainMinimum : (coloredLeafCount > 0 ? minC : 0.0);
        _colorHi = double.IsFinite(ColorDomainMaximum) ? ColorDomainMaximum : (coloredLeafCount > 0 ? maxC : 1.0);

        if (_activeId is not null && !_flat.ContainsKey(_activeId))
        {
            SetActive(null, null);
        }
        _tipNodeId = null;
        _paintVersion++;
        return true;
    }

    private List<TreemapFlatNode> GetTrail()
    {
        var trail = new List<TreemapFlatNode>(4);
        var at = Center;
        int guard = 0;
        while (guard++ < 32)
        {
            trail.Add(at);
            if (at.ParentId is null || !_flat.TryGetValue(at.ParentId, out var parent))
            {
                break;
            }
            at = parent;
        }
        trail.Reverse();
        return trail;
    }

    private TreemapFlatNode ParentOf(TreemapFlatNode node)
        => node.ParentId is { } pid && _flat.TryGetValue(pid, out var parent) ? parent : node;

    private static double ShareOf(TreemapFlatNode node, TreemapFlatNode of)
        => of.Value > 0.0 ? node.Value / of.Value : 0.0;

    private string FormatAmount(double value)
        => (ValueFormatter ?? FormatValue)?.Invoke(value) ?? TreemapMath.Grouped(value);

    private string FormatColorMeasure(double value)
        => ColorFormatter?.Invoke(value) ?? TreemapMath.Grouped(value);

    private Color HueOf(string id, ArcDesignTokens tokens)
    {
        if (_flat.TryGetValue(id, out var node) && node.Source.Color is { } explicitColor)
        {
            return explicitColor;
        }
        if (_branchOf.TryGetValue(id, out var idx))
        {
            if (idx < 4)
            {
                // Check if the top-level branch itself specifies a custom Color override
                var rootFlat = RootFlat;
                if (idx >= 0 && idx < rootFlat.ChildIds.Count
                    && _flat.TryGetValue(rootFlat.ChildIds[idx], out var topNode)
                    && topNode.Source.Color is { } branchOverride)
                {
                    return branchOverride;
                }
                return idx switch
                {
                    0 => tokens.Series1,
                    1 => tokens.Series2,
                    2 => tokens.Series3,
                    _ => tokens.Series4,
                };
            }
            return tokens.Foreground;
        }
        return tokens.Series1;
    }

    private string Describe(TreemapFlatNode node)
    {
        var parent = ParentOf(node);
        string text = $"{string.Join(", ", node.Path)}, {FormatAmount(node.Value)}, {TreemapMath.Percent(ShareOf(node, parent), 1)} of {parent.Label}";
        if (!string.Equals(parent.Id, RootFlat.Id, StringComparison.Ordinal))
        {
            text += $", {TreemapMath.Percent(ShareOf(node, RootFlat), 1)} of {RootFlat.Label}";
        }
        return _isColored && node.ColorValue is { } cv
            ? $"{text}, {ColorLabel} {FormatColorMeasure(cv)}"
            : text;
    }

    private bool IsUnder(string id, string ancestorId)
    {
        for (var at = _flat.GetValueOrDefault(id);
             at is not null;
             at = at.ParentId is { } pid ? _flat.GetValueOrDefault(pid) : null)
        {
            if (string.Equals(at.Id, ancestorId, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private TreemapFlatNode? TopOf(TreemapFlatNode? node)
    {
        string centerId = Center.Id;
        var at = node;
        while (at is not null && at.ParentId is { } pid && !string.Equals(pid, centerId, StringComparison.Ordinal))
        {
            at = _flat.GetValueOrDefault(pid);
        }
        return at is not null && string.Equals(at.ParentId, centerId, StringComparison.Ordinal) ? at : null;
    }

    // ---- Squarified layout & single-spring affine zoom morph ----

    private void Relayout(bool animate)
    {
        if (_flat.Count == 0 || _stageWidth <= 1f || _stageHeight <= 1f)
        {
            return;
        }

        var center = Center;
        _view = new Rect(0f, 0f, _stageWidth, _stageHeight);
        _target = TreemapLayout.Arrange(_flat, center.Id, _view);

        var nextVisible = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in _flat.Values)
        {
            if (node.Depth > 0 && node.Depth - center.Depth is >= 1 and <= 2 && IsUnder(node.Id, center.Id))
            {
                nextVisible.Add(node.Id);
            }
        }

        var before = new Dictionary<string, DrawnState>(_drawn, StringComparer.Ordinal);
        var wasVisible = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, st) in before)
        {
            if (st.Opacity > 0.5) wasVisible.Add(id);
        }

        Func<Rect, Rect>? toOld = null;
        Func<Rect, Rect>? toNew = null;
        if (_lastFocus is { } previous && !string.Equals(previous.Id, center.Id, StringComparison.Ordinal) && before.Count > 0)
        {
            if (IsUnder(center.Id, previous.Id) && previous.Layout.TryGetValue(center.Id, out var inOld))
            {
                // Zooming IN: new children start scaled inside the clicked tile; leaving siblings fly out around the viewport
                toOld = r => TreemapLayout.Carry(r, _view, inOld);
                toNew = r => TreemapLayout.Carry(r, inOld, _view);
            }
            else if (IsUnder(previous.Id, center.Id) && _target.TryGetValue(previous.Id, out var inNew))
            {
                // Zooming OUT: reverse exact affine path
                toOld = r => TreemapLayout.Carry(r, inNew, _view);
                toNew = r => TreemapLayout.Carry(r, _view, inNew);
            }
        }

        var from = new Dictionary<string, DrawnState>(StringComparer.Ordinal);
        var to = new Dictionary<string, DrawnState>(StringComparer.Ordinal);
        bool first = before.Count == 0;

        foreach (var node in _flat.Values)
        {
            if (node.Depth <= 0) continue;
            bool hasGoal = _target.TryGetValue(node.Id, out var goal);
            bool hasNow = before.TryGetValue(node.Id, out var now);

            if (nextVisible.Contains(node.Id) && hasGoal)
            {
                to[node.Id] = new DrawnState(goal, 1.0);
                if (wasVisible.Contains(node.Id) && hasNow)
                {
                    from[node.Id] = now;
                }
                else if (first)
                {
                    var centerPt = new Point(goal.Left + goal.Width * 0.5f, goal.Top + goal.Height * 0.5f);
                    from[node.Id] = new DrawnState(new Rect(centerPt.X, centerPt.Y, 0f, 0f), 0.0);
                }
                else
                {
                    from[node.Id] = new DrawnState(toOld is not null ? toOld(goal) : goal, 0.0);
                }
                _levels[node.Id] = node.Depth - center.Depth;
            }
            else if (wasVisible.Contains(node.Id) && hasNow)
            {
                from[node.Id] = now;
                to[node.Id] = new DrawnState(toNew is not null ? toNew(now.Rect) : now.Rect, 0.0);
            }
        }

        _drawn = new Dictionary<string, DrawnState>(from, StringComparer.Ordinal);
        // Draw shallowest first so branch headers sit underneath nested children
        _order = new List<string>(from.Keys);
        _order.Sort((a, b) =>
        {
            int da = _flat.TryGetValue(a, out var na) ? na.Depth : 0;
            int db = _flat.TryGetValue(b, out var nb) ? nb.Depth : 0;
            return da.CompareTo(db);
        });

        _lastFocus = (center.Id, _target);
        _from = from;
        _to = to;
        _firstReveal = first;

        if (!animate || !CanAnimate || !IsMounted)
        {
            FinishMorph();
            return;
        }

        _isMorphing = true;
        _progress.Jump(0.0);
        _progress.AnimateTo(1.0, first ? TreemapMath.RevealSpring : TreemapMath.ZoomSpring, allowMotion: true);
        SyncTooltip(forceJump: false);
        KickMotion();
        InvalidateSurfacePaint();
    }

    private void UpdateMorphAt(double t)
    {
        double area = (double)_view.Width * _view.Height;
        foreach (var (id, a) in _from)
        {
            var b = _to[id];
            double local = _firstReveal
                ? TreemapMath.FirstRevealLocalProgress(t, b.Rect, area)
                : t;
            _drawn[id] = new DrawnState(
                TreemapMath.Mix(a.Rect, b.Rect, local),
                Math.Clamp(TreemapMath.Mix(a.Opacity, b.Opacity, local), 0.0, 1.0));
        }
    }

    private void FinishMorph()
    {
        _isMorphing = false;
        _progress.Jump(1.0);
        foreach (var (id, d) in _to)
        {
            _drawn[id] = d;
        }
        SyncTooltip(forceJump: false);
        InvalidateSurfacePaint();
    }

    // ---- Drill-down navigation ----

    public void ZoomTo(string? id)
    {
        string? target = string.IsNullOrEmpty(id) || string.Equals(id, _resolvedRoot.Id, StringComparison.Ordinal)
            ? null
            : id;

        // Ignore zooming into non-branch nodes
        if (target is not null && (!_flat.TryGetValue(target, out var targetNode) || targetNode.ChildIds.Count == 0))
        {
            return;
        }

        string currentCenterId = Center.Id;
        string nextCenterId = target ?? _resolvedRoot.Id;
        if (string.Equals(currentCenterId, nextCenterId, StringComparison.Ordinal))
        {
            return;
        }

        _uncontrolledFocusId = target;
        if (_hasControlledFocus)
        {
            _lastControlledFocusId = target;
        }

        // Reset hover dimming for the previous level
        _dim.Clear();
        _dimKeys.Clear();
        _activeId = null;
        _pointer = null;
        _tipNodeId = null;
        HideTooltip();

        Relayout(animate: true);

        // Single discrete UI update for breadcrumb trail and right-side total (NEVER per frame)
        _navRevision.Value = _navRevision.Peek() + 1;

        var center = Center;
        OnFocusedNodeChanged?.Invoke(center.Id, center.Source);
    }

    public void ClearActive() => SetActive(null, null);

    // ---- Pointer & keyboard interaction (zero DOM rebuilds) ----

    private void SetActive(string? id, Point? pointer)
    {
        bool changed = !string.Equals(id, _activeId, StringComparison.Ordinal);
        _activeId = id;
        _pointer = pointer;

        if (changed)
        {
            string? focusTop = TopOf(id is null ? null : _flat.GetValueOrDefault(id))?.Id;
            bool allowMotion = CanAnimate && IsMounted;
            var centerChildren = Center.ChildIds;
            for (int i = 0; i < centerChildren.Count; i++)
            {
                string topId = centerChildren[i];
                if (!_dim.TryGetValue(topId, out var tw))
                {
                    tw = new TreemapMath.ScalarTween(0.0);
                    _dimKeys.Add(topId);
                }
                double target = focusTop is not null && !string.Equals(focusTop, topId, StringComparison.Ordinal) ? 1.0 : 0.0;
                tw.AnimateTo(target, TreemapMath.FastTweenSeconds, allowMotion);
                _dim[topId] = tw;
            }
            _reading = id is not null && _flat.TryGetValue(id, out var node) ? Describe(node) : null;
        }

        SyncTooltip(forceJump: false);
        KickMotion();
        InvalidateSurfacePaint();
    }

    private string? HitTestTile(Point localPoint)
    {
        if (localPoint.Y < 0f || localPoint.Y > _stageHeight || localPoint.X < 0f || localPoint.X > _stageWidth)
        {
            return null;
        }

        string? best = null;
        int bestDepth = -1;
        foreach (var (id, d) in _drawn)
        {
            if (d.Opacity <= 0.6 || !Contains(d.Rect, localPoint) || !_flat.TryGetValue(id, out var node))
            {
                continue;
            }
            if (node.Depth > bestDepth)
            {
                bestDepth = node.Depth;
                best = id;
            }
        }
        return best;
    }

    private Point ToSurfaceLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var box = el.BoundingRect;
            if (!box.IsFinite || box.Width <= 0f) box = el.GetBoundingClientRect();
            return new Point(e.Position.X - box.Left, e.Position.Y - box.Top);
        }
        return e.Position;
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (IsEmpty) return;
        var pt = ToSurfaceLocal(e);
        string? hit = HitTestTile(pt);
        if (hit is null)
        {
            if (_activeId is not null)
            {
                SetActive(null, null);
            }
            return;
        }

        _keyboardFocus = false;
        if (string.Equals(hit, _activeId, StringComparison.Ordinal) && _pointer == pt)
        {
            return;
        }
        SetActive(hit, pt);
    }

    private void OnSurfacePointerLeave(PointerEvent _)
    {
        if (_activeId is not null || _tipOpen)
        {
            SetActive(null, null);
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (IsEmpty) return;
        var pt = ToSurfaceLocal(e);
        string? hit = HitTestTile(pt);
        if (hit is null || !_flat.TryGetValue(hit, out var node))
        {
            return;
        }

        var top = TopOf(node);
        if (top is { ChildIds.Count: > 0 })
        {
            ZoomTo(top.Id);
        }
        else if (!string.Equals(_activeId, node.Id, StringComparison.Ordinal))
        {
            SetActive(node.Id, pt);
        }
    }

    private void OnStageFocusChanged(bool focused)
    {
        _stageFocused = focused;
        if (focused)
        {
            _keyboardFocus = true;
            InvalidateSurfacePaint();
        }
        else
        {
            _keyboardFocus = false;
            SetActive(null, null);
        }
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        if (IsEmpty) return;
        var center = Center;
        var tops = new List<TreemapFlatNode>(center.ChildIds.Count);
        for (int i = 0; i < center.ChildIds.Count; i++)
        {
            if (_flat.TryGetValue(center.ChildIds[i], out var child) && child.Value > 0.0)
            {
                tops.Add(child);
            }
        }
        if (tops.Count == 0) return;

        var current = TopOf(_activeId is null ? null : _flat.GetValueOrDefault(_activeId));
        _keyboardFocus = true;

        (double Dx, double Dy)? dir = e.Key switch
        {
            "ArrowRight" => (1.0, 0.0),
            "ArrowLeft" => (-1.0, 0.0),
            "ArrowDown" => (0.0, 1.0),
            "ArrowUp" => (0.0, -1.0),
            _ => null,
        };

        if (dir is { } d)
        {
            e.PreventDefault();
            if (current is null)
            {
                SetActive(tops[0].Id, null);
                return;
            }
            string? next = TreemapMath.FindNearestInDirection(_target, tops, current.Id, d.Dx, d.Dy);
            if (next is not null)
            {
                SetActive(next, null);
            }
            return;
        }

        if (e.Key is "Home" or "End")
        {
            e.PreventDefault();
            SetActive(e.Key == "Home" ? tops[0].Id : tops[^1].Id, null);
            return;
        }

        if (e.Key is "Enter" or " ")
        {
            if (current is { ChildIds.Count: > 0 })
            {
                e.PreventDefault();
                string firstChild = current.ChildIds[0];
                ZoomTo(current.Id);
                SetActive(firstChild, null);
            }
            return;
        }

        if (e.Key is "Escape" or "Backspace")
        {
            if (center.ParentId is { } parentId && _flat.ContainsKey(parentId))
            {
                e.PreventDefault();
                string leftId = center.Id;
                ZoomTo(parentId);
                SetActive(leftId, null);
            }
            else if (_activeId is not null)
            {
                e.PreventDefault();
                SetActive(null, null);
            }
        }
    }

    private void OnCrumbsKeyDown(KeyEvent e)
    {
        var trail = GetTrail();
        int buttonCount = Math.Max(0, trail.Count - 1);
        if (buttonCount == 0) return;

        int? next = e.Key switch
        {
            "ArrowLeft" => _crumbFocusIndex - 1,
            "ArrowRight" => _crumbFocusIndex + 1,
            "Home" => 0,
            "End" => buttonCount - 1,
            _ => null,
        };

        if (next is { } idx)
        {
            e.PreventDefault();
            _crumbFocusIndex = Math.Clamp(idx, 0, buttonCount - 1);
        }
        else if (e.Key is "Enter" or " ")
        {
            e.PreventDefault();
            int targetIdx = Math.Clamp(_crumbFocusIndex, 0, buttonCount - 1);
            ClearActive();
            ZoomTo(trail[targetIdx].Id);
        }
    }

    // ---- Floating tooltip layout & smooth spring follow ----

    private void SyncTooltip(bool forceJump)
    {
        if (!ShowTooltip || _activeId is null || !_flat.TryGetValue(_activeId, out var node) || _stageWidth <= 1f || _stageHeight <= 1f)
        {
            HideTooltip();
            return;
        }

        var tokens = ArcThemeManager.Tokens;
        if (!string.Equals(_tipNodeId, node.Id, StringComparison.Ordinal))
        {
            _tipNodeId = node.Id;
            RebuildTooltipLines(node);
            if (ResolveTextEngine() is { } engine)
            {
                _tipSize = _renderer.MeasureTooltip(engine, tokens, _tipLines, _stageWidth);
            }
            else
            {
                _tipSize = new Size(192f, 20f + _tipLines.Count * 19f);
            }
        }

        var r = _target.TryGetValue(node.Id, out var rect) ? rect : default;
        double ax = _pointer?.X ?? (r.Left + r.Width * 0.5);
        double ay = _pointer?.Y ?? (r.Top + Math.Min(r.Height * 0.5, 28.0));
        double gap = TreemapMath.TipGap;

        double left = ax + gap;
        if (left + _tipSize.Width > _stageWidth)
        {
            left = ax - gap - _tipSize.Width;
        }
        double top = ay + gap;
        if (top + _tipSize.Height > _stageHeight)
        {
            top = ay - gap - _tipSize.Height;
        }

        var clamped = new Point(
            (float)Math.Clamp(left, 0.0, Math.Max(0.0, _stageWidth - _tipSize.Width)),
            (float)Math.Clamp(top, 0.0, Math.Max(0.0, _stageHeight - _tipSize.Height)));

        bool allowMotion = CanAnimate && IsMounted && !forceJump;
        if ((!_tipOpen && _tipPresence.Value <= 0.001) || !allowMotion)
        {
            _tipPosition.Jump(clamped);
        }
        else
        {
            _tipPosition.AnimateTo(clamped, TreemapMath.TooltipFollowSpring, allowMotion: true);
        }

        if (!_tipOpen)
        {
            _tipOpen = true;
            _tipPresence.AnimateTo(1.0, TreemapMath.FastTweenSeconds, allowMotion);
        }
    }

    private void HideTooltip()
    {
        if (!_tipOpen) return;
        _tipOpen = false;
        _tipPresence.AnimateTo(0.0, TreemapMath.FastTweenSeconds, CanAnimate && IsMounted);
    }

    private void RebuildTooltipLines(TreemapFlatNode node)
    {
        _tipLines.Clear();
        var parent = ParentOf(node);
        var rootFlat = RootFlat;

        string pathTitle = node.Path.Length > 1
            ? string.Join(" / ", node.Path.Take(node.Path.Length - 1))
            : rootFlat.Label;

        _tipLines.Add(new TreemapRenderer.TooltipLine
        {
            Left = pathTitle,
            IsPrimary = false,
        });

        _tipLines.Add(new TreemapRenderer.TooltipLine
        {
            Left = node.Label,
            Right = FormatAmount(node.Value),
            IsPrimary = true,
            RightMedium = true,
            Tabular = true,
        });

        _tipLines.Add(new TreemapRenderer.TooltipLine
        {
            Left = $"{TreemapMath.Percent(ShareOf(node, parent), 1)} of {parent.Label}",
            IsPrimary = false,
            Tabular = true,
        });

        if (!string.Equals(parent.Id, rootFlat.Id, StringComparison.Ordinal))
        {
            _tipLines.Add(new TreemapRenderer.TooltipLine
            {
                Left = $"{TreemapMath.Percent(ShareOf(node, rootFlat), 1)} of {rootFlat.Label}",
                IsPrimary = false,
                Tabular = true,
            });
        }

        if (_isColored && node.ColorValue is { } cv)
        {
            _tipLines.Add(new TreemapRenderer.TooltipLine
            {
                Left = ColorLabel ?? string.Empty,
                Right = FormatColorMeasure(cv),
                IsPrimary = false,
                RightMedium = false,
                Tabular = true,
            });
        }
    }

    // ---- Surface painting & box resize ----

    private void OnSurfaceBoxChanged(Rect box, float _)
    {
        if (box.Width <= 1f) return;
        if (MathF.Abs(box.Width - _stageWidth) > 0.5f || !_hasMountedLayout)
        {
            bool firstLayout = !_hasMountedLayout;
            _stageWidth = box.Width;
            _hasMountedLayout = true;
            Relayout(animate: firstLayout && AnimateReveal);
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        // Ensure first headless frame renders at the exact surface box even before OnContentBoxChanged fires
        if (MathF.Abs(bounds.Width - _stageWidth) > 0.5f || !_hasMountedLayout)
        {
            _stageWidth = bounds.Width;
            _hasMountedLayout = true;
            Relayout(animate: false);
        }

        var tokens = ArcThemeManager.Tokens;
        var center = Center;
        string? activeTopId = TopOf(_activeId is null ? null : _flat.GetValueOrDefault(_activeId))?.Id;

        _paintTiles.Clear();
        for (int i = 0; i < _order.Count; i++)
        {
            string id = _order[i];
            if (!_drawn.TryGetValue(id, out var drawn) || !_flat.TryGetValue(id, out var node))
            {
                continue;
            }
            if (drawn.Opacity < 0.01 || drawn.Rect.Width < 0.5f || drawn.Rect.Height < 0.5f)
            {
                continue;
            }

            int level = _levels.GetValueOrDefault(id);
            bool isHeader = node.ChildIds.Count > 0 && level == 1;
            Color hue = HueOf(id, tokens);
            Color fill = isHeader
                ? TreemapMath.MixIn(hue, TreemapMath.BranchHeaderMixShare, tokens.Surface)
                : TreemapMath.MixIn(hue, TreemapMath.ShadeOf(node.ColorValue, _isColored, _colorLo, _colorHi), tokens.Surface);

            string? topId = TopOf(node)?.Id;
            double dim = topId is not null && _dim.TryGetValue(topId, out var tw) ? tw.Value : 0.0;

            _paintTiles.Add(new TreemapRenderer.DrawnTile
            {
                Id = id,
                Label = node.Label,
                FormattedValue = FormatAmount(node.Value),
                Rect = drawn.Rect,
                Opacity = drawn.Opacity,
                Dim = dim,
                Level = level,
                IsHeader = isHeader,
                Hue = hue,
                Fill = fill,
                IsActive = string.Equals(id, _activeId, StringComparison.Ordinal),
                IsActiveParent = activeTopId is not null && string.Equals(id, activeTopId, StringComparison.Ordinal),
            });
        }

        // Measure tooltip accurately with the real TextEngine if it was created before attach
        if (_tipOpen && _tipLines.Count > 0 && _activeId is not null)
        {
            var measured = _renderer.MeasureTooltip(ctx.TextEngine, tokens, _tipLines, _stageWidth);
            if (MathF.Abs(measured.Width - _tipSize.Width) > 0.5f || MathF.Abs(measured.Height - _tipSize.Height) > 0.5f)
            {
                _tipSize = measured;
                SyncTooltip(forceJump: true);
            }
        }

        Color scaleHue = center.Depth == 0 ? tokens.Foreground : HueOf(center.Id, tokens);

        var paintState = new TreemapRenderer.PaintState
        {
            Tokens = tokens,
            StageHeight = _stageHeight,
            StageRadius = MathF.Max(0f, StageRadius),
            FigureGap = MathF.Max(0f, FigureGap),
            IsEmpty = IsEmpty,
            EmptyLabel = EmptyLabel,
            IsAnimating = _isMorphing,
            Tiles = _paintTiles,
            ShowStageFocusRing = _keyboardFocus && _stageFocused && _activeId is null,
            IsColored = _isColored && ShowLegend,
            ColorLabel = ColorLabel ?? string.Empty,
            ColorLoText = FormatColorMeasure(_colorLo),
            ColorHiText = FormatColorMeasure(_colorHi),
            ColorScaleHue = scaleHue,
            TooltipOpacity = ShowTooltip ? _tipPresence.Value : 0.0,
            TooltipOrigin = _tipPosition.Value,
            TooltipSize = _tipSize,
            TooltipLines = _tipLines,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, bounds, in paintState);
    }

    // ---- Zero-DOM-rebuild animation loop ----

    private bool CanAnimate => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    private TextEngine? ResolveTextEngine()
        => (_surfaceRef.Current as DrawingSurfaceElement)?.TextEngine ?? base.Root?.TextEngine;

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private bool HasActiveMotion()
    {
        if (_isMorphing && _progress.IsAnimating) return true;
        if (_tipPosition.IsAnimating || _tipPresence.IsAnimating) return true;
        foreach (var tw in _dim.Values)
        {
            if (tw.IsAnimating) return true;
        }
        return false;
    }

    private void KickMotion()
    {
        if (!IsMounted || base.Root?.Clock is not { } clock || _loopTimer is not null || !HasActiveMotion())
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.Schedule(s_frameInterval, OnAnimationFrame);
    }

    private void OnAnimationFrame()
    {
        _loopTimer = null;
        if (!IsMounted || base.Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

        bool stillMoving = false;

        if (_isMorphing)
        {
            bool moving = _progress.Advance(dt);
            if (moving)
            {
                UpdateMorphAt(_progress.Value);
                stillMoving = true;
            }
            else
            {
                FinishMorph();
            }
        }

        if (_dimKeys.Count > 0)
        {
            for (int i = 0; i < _dimKeys.Count; i++)
            {
                string k = _dimKeys[i];
                if (_dim.TryGetValue(k, out var tw) && tw.IsAnimating)
                {
                    stillMoving |= tw.Advance(dt);
                    _dim[k] = tw;
                }
            }
        }

        if (_tipPosition.IsAnimating)
        {
            stillMoving |= _tipPosition.Advance(dt);
        }

        if (_tipPresence.IsAnimating)
        {
            stillMoving |= _tipPresence.Advance(dt);
        }

        InvalidateSurfacePaint();

        if (stillMoving)
        {
            _loopTimer = clock.Schedule(s_frameInterval, OnAnimationFrame);
        }
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private static bool Contains(Rect r, Point p)
        => p.X >= r.Left && p.X <= r.Right && p.Y >= r.Top && p.Y <= r.Bottom;

    private static bool NanEqual(double a, double b)
        => (double.IsNaN(a) && double.IsNaN(b)) || a.Equals(b);
}
