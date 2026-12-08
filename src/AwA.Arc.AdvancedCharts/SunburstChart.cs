using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Hierarchical node in an Arc Pro <see cref="SunburstChart"/>.</summary>
public sealed record SunburstNode(
    string Id,
    string Label,
    double Value,
    Color? Color = null,
    IReadOnlyList<SunburstNode>? Children = null);

/// <summary>
/// Arc Pro 3-ring hierarchical sunburst chart: clicking any segment swings every arc smoothly around it
/// as the new centre on a single spring, rings re-share radius dynamically as depth changes, the centre value
/// rolls digit by digit, and the breadcrumb and synced legend follow along.
/// </summary>
public sealed partial class SunburstChart : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_guideStroke = new(1f);

    private readonly record struct PartitionArc(
        SunburstNode Node,
        int Depth,           // 1-based relative to root (1 = top group, 2 = sub, 3 = leaf)
        double X0,           // normalized angle 0..1 around full root
        double X1,
        Color Fill,
        double TotalValue);

    private readonly record struct RenderSlice(
        SunburstNode Node,
        double StartAngle,
        double EndAngle,
        float InnerR,
        float OuterR,
        Color Fill,
        double TotalValue,
        float Opacity);

    private readonly State<string?> _focusedId = new((string?)null);
    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly State<int> _animTick = new(0);
    private readonly Ref<Element> _canvasRef = new();

    private IDisposable? _rafTimer;
    private TimeSpan _lastTime;
    private bool _hasLastTime;

    // Continuous radial zoom viewport spring: (ViewX0, ViewX1, ViewDepthStart, ViewDepthSpan)
    private double _curX0 = 0.0, _velX0 = 0.0;
    private double _curX1 = 1.0, _velX1 = 0.0;
    private double _curD0 = 0.0, _velD0 = 0.0;
    private double _curDSpan = 3.0, _velDSpan = 0.0;
    private double _reveal = 0.0, _velReveal = 0.0;

    // Per-node smooth angle morphing when switching datasets (Aug <-> Sep)
    private readonly Dictionary<string, (double X0, double X1, double V0, double V1)> _nodeAngles = new(StringComparer.Ordinal);
    private List<RenderSlice> _hitSlices = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Unit { get; set; }
    public string RootLabel { get; set; } = "All teams";
    public int Depth { get; set; } = 3;
    public Func<double, string>? FormatValue { get; set; }
    public IReadOnlyList<SunburstNode> Items { get; set; } = Array.Empty<SunburstNode>();
    public float Size { get; set; } = 310f;
    public Action<SunburstNode>? OnNodeClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            _reveal = 0.05;
            EnsureLoop();
        }
        else
        {
            _reveal = 1.0;
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _nodeAngles.Clear();
        _hitSlices.Clear();
    }

    private void StopLoop()
    {
        _rafTimer?.Dispose();
        _rafTimer = null;
        _hasLastTime = false;
    }

    private void EnsureLoop()
    {
        if (_rafTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastTime = clock.Now;
        _hasLastTime = true;

        void ScheduleNext() => _rafTimer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _rafTimer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasLastTime ? (clk.Now - _lastTime).TotalSeconds : FrameDtSec;
            _lastTime = clk.Now;
            _hasLastTime = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            bool keep = StepSprings(dt);
            _animTick.Value = _animTick.Peek() + 1;
            if (keep) ScheduleNext();
        }

        ScheduleNext();
    }

    private bool StepSprings(double dt)
    {
        var tokens = ArcThemeManager.Tokens;
        var roots = Items ?? Array.Empty<SunburstNode>();
        var flat = BuildPartition(roots, tokens);
        ResolveTargetViewport(flat, roots, _focusedId.Peek(), out double tx0, out double tx1, out double td0, out double tdSpan);

        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!fullMotion)
        {
            _curX0 = tx0; _velX0 = 0;
            _curX1 = tx1; _velX1 = 0;
            _curD0 = td0; _velD0 = 0;
            _curDSpan = tdSpan; _velDSpan = 0;
            _reveal = 1.0; _velReveal = 0;
            for (int i = 0; i < flat.Count; i++)
            {
                _nodeAngles[flat[i].Node.Id] = (flat[i].X0, flat[i].X1, 0, 0);
            }
            return false;
        }

        const double k = 165.0;
        const double c = 25.0; // smooth critically-damped radial swing
        bool moving = false;
        moving |= StepSpring(ref _reveal, ref _velReveal, 1.0, 150.0, 24.0, dt);
        moving |= StepSpring(ref _curX0, ref _velX0, tx0, k, c, dt);
        moving |= StepSpring(ref _curX1, ref _velX1, tx1, k, c, dt);
        moving |= StepSpring(ref _curD0, ref _velD0, td0, k, c, dt);
        moving |= StepSpring(ref _curDSpan, ref _velDSpan, tdSpan, k, c, dt);

        for (int i = 0; i < flat.Count; i++)
        {
            var a = flat[i];
            if (!_nodeAngles.TryGetValue(a.Node.Id, out var st))
            {
                _nodeAngles[a.Node.Id] = (a.X0, a.X1, 0, 0);
                continue;
            }
            double x0 = st.X0, v0 = st.V0;
            double x1 = st.X1, v1 = st.V1;
            moving |= StepSpring(ref x0, ref v0, a.X0, 180.0, 26.0, dt);
            moving |= StepSpring(ref x1, ref v1, a.X1, 180.0, 26.0, dt);
            _nodeAngles[a.Node.Id] = (x0, x1, v0, v1);
        }

        return moving;
    }

    private static bool StepSpring(ref double x, ref double v, double target, double k, double c, double dt)
    {
        double d = x - target;
        double a = -k * d - c * v;
        v += a * dt;
        x += v * dt;
        if (Math.Abs(x - target) < 0.0005 && Math.Abs(v) < 0.003)
        {
            x = target;
            v = 0;
            return false;
        }
        return true;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var roots = Items ?? Array.Empty<SunburstNode>();
        string? focusedId = _focusedId.Value;
        string? hoveredId = _hoveredId.Value;
        _ = _animTick.Value;

        var flat = BuildPartition(roots, tokens);
        ResolveTargetViewport(flat, roots, focusedId, out double tx0, out double tx1, out double td0, out double tdSpan);

        // Initialize node angles on first render
        for (int i = 0; i < flat.Count; i++)
        {
            if (!_nodeAngles.ContainsKey(flat[i].Node.Id))
            {
                _nodeAngles[flat[i].Node.Id] = (flat[i].X0, flat[i].X1, 0, 0);
            }
        }

        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                EnsureLoop();
            }
            else
            {
                _curX0 = tx0; _curX1 = tx1; _curD0 = td0; _curDSpan = tdSpan; _reveal = 1.0;
                for (int i = 0; i < flat.Count; i++)
                {
                    _nodeAngles[flat[i].Node.Id] = (flat[i].X0, flat[i].X1, 0, 0);
                }
            }
            return null;
        }, focusedId, Items);

        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        double vx0 = fullMotion ? _curX0 : tx0;
        double vx1 = fullMotion ? _curX1 : tx1;
        double vd0 = fullMotion ? _curD0 : td0;
        double vdSpan = Math.Max(1.0, fullMotion ? _curDSpan : tdSpan);
        double reveal = fullMotion ? Math.Clamp(_reveal, 0.05, 1.0) : 1.0;
        double vWidth = Math.Max(1e-5, vx1 - vx0);

        float dim = Math.Max(220f, Size);
        float cx = dim * 0.5f;
        float cy = dim * 0.5f;
        float holeR = dim * 0.24f;
        float maxR = dim * 0.485f;
        float ringSpace = maxR - holeR;
        float ringGap = 2.2f;

        // Map every node in the hierarchy through the animated radial viewport so zooming swings all arcs smoothly!
        var slices = new List<RenderSlice>(flat.Count);
        for (int i = 0; i < flat.Count; i++)
        {
            var p = flat[i];
            double ax0 = fullMotion && _nodeAngles.TryGetValue(p.Node.Id, out var na) ? na.X0 : p.X0;
            double ax1 = fullMotion && _nodeAngles.TryGetValue(p.Node.Id, out var nb) ? nb.X1 : p.X1;

            // Project normalized angle [ax0, ax1] into current zoomed viewport [vx0, vx1]
            double nx0 = Math.Clamp((ax0 - vx0) / vWidth, 0.0, 1.0);
            double nx1 = Math.Clamp((ax1 - vx0) / vWidth, 0.0, 1.0);
            if (nx1 - nx0 <= 0.0015) continue;

            // Project depth [Depth-1, Depth] into [vd0, vd0 + vdSpan]
            double nd0 = (p.Depth - 1 - vd0) / vdSpan;
            double nd1 = (p.Depth - vd0) / vdSpan;
            if (nd1 <= 0.02 || nd0 >= 0.99) continue;

            float rIn = holeR + (float)(Math.Clamp(nd0, 0.0, 1.0) * ringSpace) + (nd0 > 0.01 ? ringGap * 0.5f : 0f);
            float rOut = holeR + (float)(Math.Clamp(nd1, 0.0, 1.0) * ringSpace) - ringGap * 0.5f;
            if (rOut - rIn < 2f) continue;

            double fullSweep = Math.PI * 2.0 * reveal;
            double gapAng = (nx1 - nx0) < 0.995 ? 0.012 : 0.0;
            double sa = -Math.PI * 0.5 + nx0 * fullSweep + gapAng * 0.5;
            double ea = -Math.PI * 0.5 + nx1 * fullSweep - gapAng * 0.5;
            if (ea <= sa + 0.006) continue;

            // Smoothly fade arcs sliding in/out at viewport radial edges
            float radialAlpha = 1f;
            if (nd0 < 0.0) radialAlpha *= (float)Math.Clamp(1.0 + nd0 * 2.5, 0.0, 1.0);
            if (nd1 > 1.0) radialAlpha *= (float)Math.Clamp(1.0 - (nd1 - 1.0) * 2.5, 0.0, 1.0);

            slices.Add(new RenderSlice(p.Node, sa, ea, rIn, rOut, p.Fill, p.TotalValue, radialAlpha));
        }
        _hitSlices = slices;

        // Locate drill-down path and legend items
        var path = new List<SunburstNode>();
        IReadOnlyList<SunburstNode> legendRoots = roots;
        if (!string.IsNullOrEmpty(focusedId) && TryFindPath(roots, focusedId, path))
        {
            var focusedNode = path[^1];
            legendRoots = focusedNode.Children is { Count: > 0 } ? focusedNode.Children : [focusedNode];
        }

        double focusedTotal = 0;
        for (int i = 0; i < legendRoots.Count; i++) focusedTotal += SumNode(legendRoots[i]);
        if (focusedTotal <= 0) focusedTotal = 1;

        SunburstNode? hoveredNode = null;
        double hoveredVal = 0;
        for (int i = 0; i < slices.Count; i++)
        {
            if (string.Equals(slices[i].Node.Id, hoveredId, StringComparison.Ordinal))
            {
                hoveredNode = slices[i].Node;
                hoveredVal = slices[i].TotalValue;
                break;
            }
        }

        var slicesSnap = slices.ToArray();
        var canvas = new PaintSurface((dc, rect) =>
        {
            float ccx = rect.Width * 0.5f;
            float ccy = rect.Height * 0.5f;

            dc.StrokeRoundRect(
                new RoundRect(new Rect(ccx - holeR + 2f, ccy - holeR + 2f, (holeR - 2f) * 2f, (holeR - 2f) * 2f), holeR - 2f),
                tokens.BorderSubtle,
                s_guideStroke);

            for (int i = 0; i < slicesSnap.Length; i++)
            {
                var sl = slicesSnap[i];
                bool isHover = string.Equals(sl.Node.Id, hoveredId, StringComparison.Ordinal);
                bool anyHover = hoveredNode is not null;
                float alpha = sl.Fill.A * sl.Opacity * (anyHover && !isHover ? 0.34f : 1f);
                var fill = AdvChartParts.WithAlpha(sl.Fill, alpha);
                float rOut = isHover ? sl.OuterR + 3.5f : sl.OuterR;
                var vp = BuildAnnularSector(ccx, ccy, sl.InnerR, rOut, sl.StartAngle, sl.EndAngle);
                dc.FillPath(vp, fill);
            }
        })
        {
            Width = dim,
            Height = dim,
        };

        string centerTitle = hoveredNode is not null
            ? hoveredNode.Label
            : (path.Count > 0 ? path[^1].Label : RootLabel);
        double centerVal = hoveredNode is not null ? hoveredVal : focusedTotal;
        string centerFormatted = FormatAmount(centerVal);
        string centerSub = hoveredNode is not null
            ? ((hoveredVal / focusedTotal) * 100.0).ToString("0.1", CultureInfo.InvariantCulture) + "%"
            : string.Format(CultureInfo.InvariantCulture, "{0} groups", legendRoots.Count);

        var centerReadout = new Div
        {
            Class = "pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center px-6",
            Children =
            [
                new UIText(centerTitle)
                {
                    Class = "max-w-[116px] truncate text-[11px] font-medium text-secondary",
                },
                new ArcRollingDigits
                {
                    Text = centerFormatted,
                    Class = "text-xl font-semibold tabular-nums tracking-tight text-foreground",
                },
                new UIText(centerSub)
                {
                    Class = "text-[11px] tabular-nums text-muted",
                },
            ],
        };

        double sbTipX = cx;
        double sbTipY = 12.0;
        Node? sbTipContent = null;
        if (hoveredNode is not null)
        {
            for (int i = 0; i < slices.Count; i++)
            {
                if (string.Equals(slices[i].Node.Id, hoveredId, StringComparison.Ordinal))
                {
                    var sl = slices[i];
                    double midA = (sl.StartAngle + sl.EndAngle) * 0.5;
                    double midR = (sl.InnerR + sl.OuterR) * 0.5;
                    sbTipX = Math.Clamp(cx + Math.Cos(midA) * midR, 68.0, Math.Max(68.0, dim - 68.0));
                    sbTipY = Math.Clamp(cy + Math.Sin(midA) * midR - 24.0, 16.0, Math.Max(16.0, dim - 52.0));
                    sbTipContent = new Div
                    {
                        Class = "flex items-center gap-2 text-[11px] tabular-nums whitespace-nowrap",
                        Children =
                        [
                            new Span { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + AdvChartParts.CssColor(sl.Fill) + ";" },
                            new UIText(sl.Node.Label) { Class = "font-semibold text-foreground" },
                            new UIText(FormatAmount(sl.TotalValue)) { Class = "font-medium text-secondary" },
                        ],
                    };
                    break;
                }
            }
        }

        var stage = new Div
        {
            Ref = _canvasRef,
            Class = "relative inline-flex shrink-0 items-center justify-center cursor-pointer select-none",
            Style = FormattableString.Invariant($"width: {dim:0}px; height: {dim:0}px;"),
            OnPointerMove = e => UpdateHit(e, cx, cy),
            OnPointerLeave = _ => _hoveredId.Value = null,
            OnClick = e =>
            {
                var hit = HitTest(e, cx, cy);
                if (hit.HasValue)
                {
                    OnNodeClick?.Invoke(hit.Value.Node);
                    if (hit.Value.Node.Children is { Count: > 0 })
                    {
                        _focusedId.Value = hit.Value.Node.Id;
                        _hoveredId.Value = null;
                    }
                }
                else if (path.Count > 0)
                {
                    _focusedId.Value = path.Count > 1 ? path[^2].Id : null;
                }
            },
            Children =
            [
                canvas,
                centerReadout,
                new ArcChartTooltip
                {
                    Open = sbTipContent is not null,
                    TargetX = sbTipX,
                    TargetY = sbTipY,
                    CenterX = true,
                    CenterY = false,
                    Class = "px-2.5 py-1.5",
                    Content = sbTipContent,
                },
            ],
        };
        stage.Attributes["data-slot"] = "arc-sunburst-stage";

        // Synced legend list for children of current centre
        var colorLookup = new Dictionary<string, Color>(flat.Count, StringComparer.Ordinal);
        for (int i = 0; i < flat.Count; i++) colorLookup[flat[i].Node.Id] = flat[i].Fill;

        var legendItems = new NodeList(legendRoots.Count);
        for (int i = 0; i < legendRoots.Count; i++)
        {
            var node = legendRoots[i];
            double val = SumNode(node);
            double pct = (val / focusedTotal) * 100.0;
            Color color = colorLookup.TryGetValue(node.Id, out var fc) ? fc : AdvChartParts.SeriesColor(tokens, i, node.Color);
            bool isHover = string.Equals(node.Id, hoveredId, StringComparison.Ordinal);
            bool hasKids = node.Children is { Count: > 0 };

            var itemBtn = new UIButton
            {
                Key = node.Id,
                Class = AdvChartParts.Cn(
                    "flex w-full items-center justify-between gap-2 rounded-control border-0 bg-transparent px-2.5 py-1.5 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHover ? "bg-surface-muted" : "hover:bg-surface-muted/70"),
                OnPointerEnter = _ => _hoveredId.Value = node.Id,
                OnPointerLeave = _ => _hoveredId.Value = null,
                OnClick = _ =>
                {
                    OnNodeClick?.Invoke(node);
                    if (hasKids)
                    {
                        _focusedId.Value = node.Id;
                        _hoveredId.Value = null;
                    }
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2",
                        Children =
                        [
                            new Span
                            {
                                Class = "size-2.5 rounded-pill shrink-0",
                                Style = "background-color: " + AdvChartParts.CssColor(color) + ";",
                            },
                            new UIText(node.Label) { Class = "truncate text-xs font-medium text-foreground" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 items-center gap-2 tabular-nums",
                        Children =
                        [
                            new UIText(FormatAmount(val)) { Class = "text-xs font-medium text-foreground" },
                            new UIText(pct.ToString("0.1", CultureInfo.InvariantCulture) + "%") { Class = "w-10 text-right text-[11px] text-muted" },
                        ],
                    },
                ],
            };
            itemBtn.Attributes["type"] = "button";
            itemBtn.Attributes["data-slot"] = "arc-sunburst-legend-item";
            legendItems.Add(itemBtn);
        }

        // Breadcrumb bar (always clickable back to any ancestor!)
        var crumbNodes = new NodeList();
        var rootCrumbBtn = new UIButton(RootLabel)
        {
            Class = AdvChartParts.Cn(
                "rounded-pill border-0 bg-transparent px-2 py-0.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                path.Count == 0 ? "bg-surface-muted text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => _focusedId.Value = null,
        };
        rootCrumbBtn.Attributes["type"] = "button";
        if (path.Count > 0) rootCrumbBtn.Attributes["data-slot"] = "arc-sunburst-reset";
        crumbNodes.Add(rootCrumbBtn);

        for (int i = 0; i < path.Count; i++)
        {
            var pNode = path[i];
            bool isCurrent = i == path.Count - 1;
            crumbNodes.Add(new Span("/") { Class = "text-xs text-muted" });
            var cBtn = new UIButton(pNode.Label)
            {
                Key = "crumb-" + pNode.Id,
                Class = AdvChartParts.Cn(
                    "rounded-pill border-0 bg-transparent px-2 py-0.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isCurrent ? "bg-surface-muted text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _focusedId.Value = pNode.Id,
            };
            cBtn.Attributes["type"] = "button";
            crumbNodes.Add(cBtn);
        }

        var topChildren = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            topChildren.Add(new Div
            {
                Class = "flex flex-col gap-0.5",
                Children =
                [
                    new UIText(Title ?? "Cloud spend") { Class = "text-sm font-semibold text-foreground" },
                    new UIText(Description ?? "Click any segment to zoom; click the centre or breadcrumb to zoom out.")
                    {
                        Class = "text-xs text-secondary",
                    },
                ],
            });
        }

        topChildren.Add(new Div { Class = "flex flex-wrap items-center gap-1", Children = crumbNodes });
        topChildren.Add(new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-6",
            Children =
            [
                stage,
                new Div
                {
                    Class = "flex min-w-[210px] flex-1 flex-col gap-0.5",
                    Children = legendItems,
                },
            ],
        });

        return AdvChartParts.Style(
            new Div { Children = topChildren },
            "arc-sunburst-chart",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private string FormatAmount(double value)
    {
        if (FormatValue is { } fmt) return fmt(value);
        return ArcFormatting.Compact(value);
    }

    private List<PartitionArc> BuildPartition(IReadOnlyList<SunburstNode> roots, ArcDesignTokens tokens)
    {
        var result = new List<PartitionArc>();
        double rootTotal = 0;
        for (int i = 0; i < roots.Count; i++) rootTotal += SumNode(roots[i]);
        if (rootTotal <= 0) return result;

        double cursor = 0.0;
        for (int i = 0; i < roots.Count; i++)
        {
            var node = roots[i];
            double val = SumNode(node);
            if (val <= 0) continue;
            double span = val / rootTotal;
            Color branchColor = i < 4
                ? AdvChartParts.SeriesColor(tokens, i, node.Color)
                : (node.Color ?? AdvChartParts.WithAlpha(tokens.Foreground, 0.55f));
            AddSubtree(result, node, 1, cursor, cursor + span, branchColor);
            cursor += span;
        }
        return result;
    }

    private static void AddSubtree(List<PartitionArc> list, SunburstNode node, int depth, double x0, double x1, Color baseColor)
    {
        double val = SumNode(node);
        float alpha = depth switch
        {
            1 => 0.92f,
            2 => 0.68f,
            _ => 0.44f,
        };
        Color fill = node.Color ?? AdvChartParts.WithAlpha(baseColor, alpha);
        list.Add(new PartitionArc(node, depth, x0, x1, fill, val));

        if (node.Children is not { Count: > 0 } kids) return;
        double kidSum = 0;
        for (int i = 0; i < kids.Count; i++) kidSum += SumNode(kids[i]);
        if (kidSum <= 0) return;

        double cur = x0;
        double span = x1 - x0;
        for (int i = 0; i < kids.Count; i++)
        {
            double kv = SumNode(kids[i]);
            if (kv <= 0) continue;
            double ks = (kv / kidSum) * span;
            AddSubtree(list, kids[i], depth + 1, cur, cur + ks, baseColor);
            cur += ks;
        }
    }

    private void ResolveTargetViewport(
        List<PartitionArc> flat,
        IReadOnlyList<SunburstNode> roots,
        string? focusedId,
        out double x0,
        out double x1,
        out double d0,
        out double dSpan)
    {
        int maxAllowed = Math.Max(1, Depth);
        if (!string.IsNullOrEmpty(focusedId))
        {
            for (int i = 0; i < flat.Count; i++)
            {
                if (string.Equals(flat[i].Node.Id, focusedId, StringComparison.Ordinal))
                {
                    var p = flat[i];
                    x0 = p.X0;
                    x1 = p.X1;
                    d0 = p.Depth;
                    int belowDepth = Math.Max(1, MaxSubtreeDepth(p.Node) - 1);
                    dSpan = Math.Min(maxAllowed, belowDepth);
                    return;
                }
            }
        }

        x0 = 0.0;
        x1 = 1.0;
        d0 = 0.0;
        int rootDepth = 1;
        for (int i = 0; i < roots.Count; i++) rootDepth = Math.Max(rootDepth, MaxSubtreeDepth(roots[i]));
        dSpan = Math.Min(maxAllowed, rootDepth);
    }

    private static int MaxSubtreeDepth(SunburstNode node)
    {
        if (node.Children is not { Count: > 0 } kids) return 1;
        int best = 0;
        for (int i = 0; i < kids.Count; i++) best = Math.Max(best, MaxSubtreeDepth(kids[i]));
        return 1 + best;
    }

    private void UpdateHit(PointerEvent e, float cx, float cy)
    {
        var hit = HitTest(e, cx, cy);
        string? nextId = hit?.Node.Id;
        if (!string.Equals(_hoveredId.Peek(), nextId, StringComparison.Ordinal))
        {
            _hoveredId.Value = nextId;
        }
    }

    private RenderSlice? HitTest(PointerEvent e, float cx, float cy)
    {
        if (_canvasRef.Current is not { IsAttached: true } el) return null;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float lx = (float)e.Position.X - rect.Left;
        float ly = (float)e.Position.Y - rect.Top;
        float dx = lx - cx;
        float dy = ly - cy;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        double angle = Math.Atan2(dy, dx);
        if (angle < -Math.PI * 0.5) angle += Math.PI * 2.0;

        for (int i = 0; i < _hitSlices.Count; i++)
        {
            var sl = _hitSlices[i];
            if (dist >= sl.InnerR && dist <= sl.OuterR + 4f && angle >= sl.StartAngle && angle <= sl.EndAngle)
            {
                return sl;
            }
        }
        return null;
    }

    private static VectorPath BuildAnnularSector(float cx, float cy, float rInner, float rOuter, double startAngle, double endAngle)
    {
        int steps = Math.Max(8, (int)Math.Ceiling(Math.Abs(endAngle - startAngle) / 0.12));
        int count = steps + 1;
        Span<float> cosBuf = count <= 64 ? stackalloc float[count] : new float[count];
        Span<float> sinBuf = count <= 64 ? stackalloc float[count] : new float[count];
        double span = endAngle - startAngle;
        var pb = new PathBuilder();
        for (int i = 0; i <= steps; i++)
        {
            var (s, c) = Math.SinCos(startAngle + span * i / steps);
            float fc = (float)c;
            float fs = (float)s;
            cosBuf[i] = fc;
            sinBuf[i] = fs;
            float x = cx + fc * rOuter;
            float y = cy + fs * rOuter;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        for (int i = steps; i >= 0; i--)
        {
            pb.LineTo(cx + cosBuf[i] * rInner, cy + sinBuf[i] * rInner);
        }
        return pb.Close().ToPath();
    }

    private static double SumNode(SunburstNode node)
    {
        if (node.Children is not { Count: > 0 }) return Math.Max(0, node.Value);
        double sum = 0;
        for (int i = 0; i < node.Children.Count; i++) sum += SumNode(node.Children[i]);
        return sum > 0 ? sum : Math.Max(0, node.Value);
    }

    private static bool TryFindPath(IReadOnlyList<SunburstNode> nodes, string id, List<SunburstNode> path)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            path.Add(n);
            if (string.Equals(n.Id, id, StringComparison.Ordinal)) return true;
            if (n.Children is { Count: > 0 } && TryFindPath(n.Children, id, path)) return true;
            path.RemoveAt(path.Count - 1);
        }
        return false;
    }
}
