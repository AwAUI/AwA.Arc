using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Node in an Arc Pro <see cref="SankeyFlow"/> diagram placed in a column (0 = left, 1 = middle, 2 = right).</summary>
public sealed record SankeyNode(
    string Id,
    string Label,
    int Column,
    Color? Color = null);

/// <summary>Directed weighted ribbon connecting two <see cref="SankeyNode"/>s.</summary>
public sealed record SankeyLink(
    string SourceId,
    string TargetId,
    double Value);

/// <summary>
/// Arc Pro Sankey flow diagram with smooth cubic Bézier ribbons, continuous 60fps drifting particles,
/// spring-driven end-to-end flow pouring on hover, spring data morphing across datasets,
/// column stage headers, in-diagram node value labels, and Flow particle toggle.
/// </summary>
public sealed partial class SankeyFlow : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly record struct RibbonGeom(
        SankeyLink Link,
        float X0,
        float Y0,
        float SH,
        float X1,
        float Y1,
        float TH,
        Color SourceColor,
        double ShareOfTotal);

    private readonly State<string?> _hoveredNodeId = new((string?)null);
    private readonly State<int> _hoveredLinkIndex = new(-1);
    private readonly State<bool> _particlesOn = new(true);
    private readonly State<int> _animTick = new(0);
    private readonly Ref<Element> _stageRef = new();

    private IDisposable? _rafTimer;
    private TimeSpan _lastTime;
    private bool _hasLastTime;
    private bool _initialized;

    // Spring-animated node rects for smooth dataset morphing + entrance
    private readonly Dictionary<string, (float Top, float Height, float VelTop, float VelHeight)> _nodeSprings = new(StringComparer.Ordinal);
    private double _reveal = 0.0;
    private double _revealVel = 0.0;
    private double _pour = 0.0;
    private double _pourVel = 0.0;
    private float _particlePhase;

    // Last computed layout for pointer hit-testing
    private readonly Dictionary<string, Rect> _lastRects = new(StringComparer.Ordinal);
    private RibbonGeom[] _lastRibbons = Array.Empty<RibbonGeom>();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<string>? Columns { get; set; }
    public string? Unit { get; set; }
    public string TotalLabel { get; set; } = "the total";
    public IReadOnlyList<SankeyNode> Nodes { get; set; } = Array.Empty<SankeyNode>();
    public IReadOnlyList<SankeyLink> Links { get; set; } = Array.Empty<SankeyLink>();
    public float Height { get; set; } = 280f;
    public bool Particles { get; set; } = true;
    public bool ShowParticleToggle { get; set; } = true;
    public Action<SankeyNode>? OnNodeClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopLoop();
        _nodeSprings.Clear();
        _lastRects.Clear();
        _lastRibbons = Array.Empty<RibbonGeom>();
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

            bool keep = StepAnimation(dt);
            _animTick.Value = _animTick.Peek() + 1;
            if (keep) ScheduleNext();
        }

        ScheduleNext();
    }

    private bool StepAnimation(double dt)
    {
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        bool particlesActive = fullMotion && (_initialized ? _particlesOn.Peek() : Particles);
        bool hasHover = !string.IsNullOrEmpty(_hoveredNodeId.Peek()) || _hoveredLinkIndex.Peek() >= 0;
        double targetPour = hasHover ? 1.0 : 0.0;

        if (!fullMotion)
        {
            _reveal = 1.0;
            _revealVel = 0;
            _pour = targetPour;
            _pourVel = 0;
            return false;
        }

        bool moving = false;
        moving |= StepSpring(ref _reveal, ref _revealVel, 1.0, 170.0, 24.0, dt);
        moving |= StepSpring(ref _pour, ref _pourVel, targetPour, 260.0, 28.0, dt);

        // Morph node positions/heights toward latest layout targets
        const double kNode = 190.0;
        const double cNode = 25.0;
        foreach (var kv in _lastRects)
        {
            if (!_nodeSprings.TryGetValue(kv.Key, out var st))
            {
                _nodeSprings[kv.Key] = (kv.Value.Top, kv.Value.Height, 0f, 0f);
                continue;
            }
            double top = st.Top, vTop = st.VelTop;
            double h = st.Height, vH = st.VelHeight;
            moving |= StepSpring(ref top, ref vTop, kv.Value.Top, kNode, cNode, dt);
            moving |= StepSpring(ref h, ref vH, kv.Value.Height, kNode, cNode, dt);
            _nodeSprings[kv.Key] = ((float)top, (float)h, (float)vTop, (float)vH);
        }

        if (particlesActive)
        {
            _particlePhase = (_particlePhase + (float)(dt * 0.24)) % 1.0f;
            moving = true;
        }

        return moving;
    }

    private static bool StepSpring(ref double x, ref double v, double target, double k, double c, double dt)
    {
        double d = x - target;
        double a = -k * d - c * v;
        v += a * dt;
        x += v * dt;
        if (Math.Abs(x - target) < 0.01 && Math.Abs(v) < 0.02)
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
        var nodes = Nodes ?? Array.Empty<SankeyNode>();
        var links = Links ?? Array.Empty<SankeyLink>();
        string? hoveredNodeId = _hoveredNodeId.Value;
        int hoveredLinkIdx = _hoveredLinkIndex.Value;
        bool storedParticles = _particlesOn.Value;
        bool particlesOn = _initialized ? storedParticles : Particles;
        _ = _animTick.Value;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _particlesOn.Value = Particles;
                bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
                _reveal = full ? 0.05 : 1.0;
                if (full) EnsureLoop();
            }
            return null;
        });

        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                EnsureLoop();
            }
            return null;
        }, particlesOn, hoveredNodeId, hoveredLinkIdx, nodes, links);

        // Compute target layout
        float canvasW = 580f;
        float canvasH = Math.Max(200f, Height);
        float padLeft = 10f;
        float padRight = 104f; // right gutter for last-column labels
        float padY = 14f;
        float nodeW = 10f;
        float nodeGap = 14f;

        int maxCol = 0;
        var nodeMap = new Dictionary<string, SankeyNode>(nodes.Count, StringComparer.Ordinal);
        var inSum = new Dictionary<string, double>(nodes.Count, StringComparer.Ordinal);
        var outSum = new Dictionary<string, double>(nodes.Count, StringComparer.Ordinal);
        var colIndexMap = new Dictionary<string, int>(nodes.Count, StringComparer.Ordinal);

        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            nodeMap[n.Id] = n;
            if (n.Column > maxCol) maxCol = n.Column;
        }

        double totalFlow = 0;
        for (int i = 0; i < links.Count; i++)
        {
            var l = links[i];
            double v = Math.Max(0, l.Value);
            outSum[l.SourceId] = outSum.GetValueOrDefault(l.SourceId) + v;
            inSum[l.TargetId] = inSum.GetValueOrDefault(l.TargetId) + v;
            if (nodeMap.TryGetValue(l.SourceId, out var src) && src.Column == 0)
            {
                totalFlow += v;
            }
        }
        if (totalFlow <= 0) totalFlow = 1;

        var columns = new List<SankeyNode>[maxCol + 1];
        for (int c = 0; c <= maxCol; c++) columns[c] = new List<SankeyNode>();
        for (int i = 0; i < nodes.Count; i++)
        {
            int c = Math.Clamp(nodes[i].Column, 0, maxCol);
            colIndexMap[nodes[i].Id] = columns[c].Count;
            columns[c].Add(nodes[i]);
        }

        var colors = new Dictionary<string, Color>(nodes.Count, StringComparer.Ordinal);
        var targetRects = new Dictionary<string, Rect>(nodes.Count, StringComparer.Ordinal);
        float usableH = canvasH - padY * 2f;

        for (int c = 0; c <= maxCol; c++)
        {
            var colNodes = columns[c];
            if (colNodes.Count == 0) continue;

            double colTotal = 0;
            for (int i = 0; i < colNodes.Count; i++)
            {
                double v = Math.Max(inSum.GetValueOrDefault(colNodes[i].Id), outSum.GetValueOrDefault(colNodes[i].Id));
                colTotal += Math.Max(1.0, v);
            }

            float x = maxCol == 0
                ? padLeft
                : padLeft + (canvasW - padLeft - padRight - nodeW) * c / maxCol;
            float avail = Math.Max(40f, usableH - nodeGap * Math.Max(0, colNodes.Count - 1));
            float y = padY;

            for (int i = 0; i < colNodes.Count; i++)
            {
                var n = colNodes[i];
                double v = Math.Max(1.0, Math.Max(inSum.GetValueOrDefault(n.Id), outSum.GetValueOrDefault(n.Id)));
                float h = Math.Max(14f, (float)(v / colTotal) * avail);
                targetRects[n.Id] = new Rect(x, y, nodeW, h);
                // Sources wear series-1..4 hues; downstream nodes get subtle neutral/tinted ink unless overridden
                colors[n.Id] = c == 0
                    ? AdvChartParts.SeriesColor(tokens, i, n.Color)
                    : (n.Color ?? AdvChartParts.WithAlpha(tokens.TextMuted, 0.55f));
                y += h + nodeGap;
            }
        }

        _lastRects.Clear();
        foreach (var kv in targetRects)
        {
            _lastRects[kv.Key] = kv.Value;
            if (!_nodeSprings.ContainsKey(kv.Key))
            {
                _nodeSprings[kv.Key] = (kv.Value.Top, kv.Value.Height, 0f, 0f);
            }
        }

        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        float revealF = fullMotion ? (float)Math.Clamp(_reveal, 0.05, 1.0) : 1f;

        // Animated node rects (grown from center on reveal, spring-morphed on data switch)
        var animRects = new Dictionary<string, Rect>(targetRects.Count, StringComparer.Ordinal);
        foreach (var kv in targetRects)
        {
            var tr = kv.Value;
            float top = tr.Top;
            float h = tr.Height;
            if (fullMotion && _nodeSprings.TryGetValue(kv.Key, out var sp))
            {
                top = sp.Top;
                h = sp.Height;
            }
            float center = top + h * 0.5f;
            float rh = h * revealF;
            animRects[kv.Key] = new Rect(tr.Left, center - rh * 0.5f, tr.Width, MathF.Max(2f, rh));
        }

        // Build ribbon geometry
        var srcCursor = new Dictionary<string, float>(animRects.Count, StringComparer.Ordinal);
        var dstCursor = new Dictionary<string, float>(animRects.Count, StringComparer.Ordinal);
        foreach (var kv in animRects)
        {
            srcCursor[kv.Key] = kv.Value.Top;
            dstCursor[kv.Key] = kv.Value.Top;
        }

        var ribbons = new List<RibbonGeom>(links.Count);
        for (int i = 0; i < links.Count; i++)
        {
            var link = links[i];
            if (!animRects.TryGetValue(link.SourceId, out var sr) || !animRects.TryGetValue(link.TargetId, out var tr))
            {
                continue;
            }
            double sTot = Math.Max(1.0, outSum.GetValueOrDefault(link.SourceId));
            double tTot = Math.Max(1.0, inSum.GetValueOrDefault(link.TargetId));
            float sh = MathF.Max(1.5f, (float)(link.Value / sTot) * sr.Height);
            float th = MathF.Max(1.5f, (float)(link.Value / tTot) * tr.Height);

            float y0 = srcCursor[link.SourceId];
            float y1 = dstCursor[link.TargetId];
            srcCursor[link.SourceId] = y0 + sh;
            dstCursor[link.TargetId] = y1 + th;

            Color srcCol = colors.GetValueOrDefault(link.SourceId, tokens.Series1);
            ribbons.Add(new RibbonGeom(link, sr.Right, y0, sh, tr.Left, y1, th, srcCol, link.Value / totalFlow));
        }
        _lastRibbons = ribbons.ToArray();

        // Full end-to-end trace (upstream + downstream across all columns!)
        HashSet<string>? tracedNodes = null;
        Dictionary<int, double>? tracedLinkShare = null;
        Color traceHue = tokens.Series1;

        if (!string.IsNullOrEmpty(hoveredNodeId) && nodeMap.ContainsKey(hoveredNodeId))
        {
            TraceFromNode(hoveredNodeId, links, inSum, outSum, out tracedNodes, out tracedLinkShare);
            if (colors.TryGetValue(hoveredNodeId, out var nc) && nodeMap[hoveredNodeId].Column == 0)
            {
                traceHue = nc;
            }
        }
        else if (hoveredLinkIdx >= 0 && hoveredLinkIdx < ribbons.Count)
        {
            var rl = ribbons[hoveredLinkIdx];
            TraceFromNode(rl.Link.SourceId, links, inSum, outSum, out tracedNodes, out tracedLinkShare);
            traceHue = rl.SourceColor;
        }

        bool hasFocus = tracedNodes is not null;
        float pourSnap = fullMotion ? (float)Math.Clamp(_pour, 0.0, 1.0) : (hasFocus ? 1f : 0f);
        bool drawParticles = fullMotion && particlesOn && revealF > 0.7f;
        float phaseSnap = _particlePhase;
        var ribbonsSnap = _lastRibbons;
        var nodeShapesSnap = new (string Id, RoundRect Shape, Color Color)[animRects.Count];
        int nsi = 0;
        foreach (var kv in animRects)
        {
            nodeShapesSnap[nsi++] = (kv.Key, new RoundRect(kv.Value, 3f), colors.GetValueOrDefault(kv.Key, tokens.Series1));
        }

        var canvas = new PaintSurface((dc, rect) =>
        {
            float sx = rect.Width / canvasW;
            float sy = rect.Height / canvasH;
            bool needScale = MathF.Abs(sx - 1f) > 0.005f || MathF.Abs(sy - 1f) > 0.005f;
            if (needScale)
            {
                dc.Save();
                dc.Transform(Matrix3x2.CreateScale(sx, sy));
            }

            // 1. Base ribbons
            for (int i = 0; i < ribbonsSnap.Length; i++)
            {
                var r = ribbonsSnap[i];
                bool inTrace = tracedLinkShare is not null && tracedLinkShare.TryGetValue(i, out double share) && share > 0.001;
                float baseAlpha = !hasFocus ? 0.22f : (inTrace ? 0.16f : 0.055f);
                var basePath = BuildRibbonPath(r.X0, r.Y0, r.SH, r.X1, r.Y1, r.TH);
                dc.FillPath(basePath, AdvChartParts.WithAlpha(r.SourceColor, baseAlpha));

                // 2. Poured trace highlight (grows across the ribbon on spring!)
                if (inTrace && pourSnap > 0.01f)
                {
                    float frac = (float)Math.Clamp(tracedLinkShare![i], 0.12, 1.0);
                    float pSh = r.SH * frac;
                    float pTh = r.TH * frac;
                    var pourPath = BuildRibbonPath(r.X0, r.Y0, pSh, r.X1, r.Y1, pTh);
                    dc.Save();
                    float clipW = (r.X1 - r.X0) * pourSnap;
                    dc.ClipRect(new Rect(r.X0, 0f, clipW, canvasH));
                    Color col = traceHue;
                    dc.FillPath(pourPath, AdvChartParts.WithAlpha(col, 0.44f * pourSnap));
                    dc.Restore();
                }
            }

            // 3. Drifting particles along each ribbon at constant speed
            if (drawParticles)
            {
                for (int i = 0; i < ribbonsSnap.Length; i++)
                {
                    var r = ribbonsSnap[i];
                    bool inTrace = tracedLinkShare is null || (tracedLinkShare.TryGetValue(i, out double sh) && sh > 0.001);
                    if (hasFocus && !inTrace) continue;

                    int pCount = Math.Clamp((int)Math.Ceiling(r.ShareOfTotal * 34.0), 3, 24);
                    float midX = (r.X0 + r.X1) * 0.5f;
                    Color pCol = AdvChartParts.WithAlpha(hasFocus ? traceHue : r.SourceColor, hasFocus ? 0.85f : 0.55f);

                    for (int p = 0; p < pCount; p++)
                    {
                        float t = (phaseSnap + (float)p / pCount + (i * 0.137f)) % 1.0f;
                        float lane = (((p * 37 + i * 17) % 100) / 100f) * 0.76f + 0.12f;
                        float yStart = r.Y0 + r.SH * lane;
                        float yEnd = r.Y1 + r.TH * lane;
                        var pt = EvalCubic(r.X0, yStart, midX, yStart, midX, yEnd, r.X1, yEnd, t);
                        float fade = MathF.Min(1f, MathF.Min(t * 7f, (1f - t) * 7f));
                        dc.FillCircle(pt, 1.65f, AdvChartParts.WithAlpha(pCol, pCol.A * fade));
                    }
                }
            }

            // 4. Node bars
            for (int i = 0; i < nodeShapesSnap.Length; i++)
            {
                var (id, shape, c) = nodeShapesSnap[i];
                bool dim = hasFocus && !tracedNodes!.Contains(id);
                dc.FillRoundRect(shape, dim ? AdvChartParts.WithAlpha(c, 0.25f) : c);
            }

            if (needScale) dc.Restore();
        })
        {
            Width = canvasW,
            Height = canvasH,
            Class = "w-full",
        };

        // In-diagram positioned node label buttons (interactive + accessible + crisp text!)
        var stageChildren = new NodeList(nodes.Count + 2) { canvas };
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (!animRects.TryGetValue(n.Id, out var r)) continue;
            double val = Math.Max(inSum.GetValueOrDefault(n.Id), outSum.GetValueOrDefault(n.Id));
            bool active = string.Equals(hoveredNodeId, n.Id, StringComparison.Ordinal);
            bool dimmed = hasFocus && !tracedNodes!.Contains(n.Id);

            bool isLastCol = n.Column == maxCol;
            double leftPct = ((r.Right + 6f) / canvasW) * 100.0;
            double topPct = ((r.Top + r.Height * 0.5f) / canvasH) * 100.0;

            var lblBtn = new UIButton
            {
                Key = n.Id,
                Class = AdvChartParts.Cn(
                    "absolute -translate-y-1/2 inline-flex items-baseline gap-1.5 rounded-control border-0 bg-transparent px-1 py-0.5 text-left transition-opacity cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isLastCol ? "" : "bg-surface/75",
                    dimmed ? "opacity-35" : "opacity-100"),
                Style = FormattableString.Invariant($"left: {leftPct:0.##}%; top: {topPct:0.##}%;"),
                OnPointerEnter = _ =>
                {
                    _hoveredLinkIndex.Value = -1;
                    _hoveredNodeId.Value = n.Id;
                },
                OnPointerLeave = _ =>
                {
                    if (string.Equals(_hoveredNodeId.Peek(), n.Id, StringComparison.Ordinal))
                    {
                        _hoveredNodeId.Value = null;
                    }
                },
                OnFocusIn = _ => _hoveredNodeId.Value = n.Id,
                OnFocusOut = _ =>
                {
                    if (string.Equals(_hoveredNodeId.Peek(), n.Id, StringComparison.Ordinal))
                    {
                        _hoveredNodeId.Value = null;
                    }
                },
                OnClick = _ => OnNodeClick?.Invoke(n),
                Children =
                [
                    new UIText(n.Label)
                    {
                        Class = AdvChartParts.Cn(
                            "text-[11px] whitespace-nowrap",
                            active ? "font-semibold text-foreground" : "font-medium text-foreground"),
                    },
                    new UIText(ArcFormatting.Compact(val))
                    {
                        Class = "text-[10px] font-medium tabular-nums text-muted whitespace-nowrap",
                    },
                ],
            };
            lblBtn.Attributes["type"] = "button";
            lblBtn.Attributes["data-slot"] = "arc-sankey-node";
            stageChildren.Add(lblBtn);
        }

        // Column stage names above plot
        Node? colHeaderRow = null;
        if (Columns is { Count: > 0 } colNames)
        {
            var colHdrNodes = new NodeList(colNames.Count);
            for (int c = 0; c < colNames.Count; c++)
            {
                float cx = maxCol == 0
                    ? padLeft
                    : padLeft + (canvasW - padLeft - padRight - nodeW) * c / Math.Max(1, maxCol);
                double pct = (cx / canvasW) * 100.0;
                colHdrNodes.Add(new Span(colNames[c])
                {
                    Class = "absolute top-0 text-[11px] font-medium text-muted",
                    Style = FormattableString.Invariant($"left: {pct:0.##}%;"),
                });
            }
            colHeaderRow = new Div { Class = "relative h-4 w-full", Children = colHdrNodes };
        }

        // Live trace readout
        string readout = string.Format(
            CultureInfo.InvariantCulture,
            "{0:N0}{1}",
            totalFlow,
            string.IsNullOrWhiteSpace(Unit) ? "" : " " + Unit);
        if (!string.IsNullOrEmpty(hoveredNodeId) && nodeMap.TryGetValue(hoveredNodeId, out var hNode))
        {
            double hv = Math.Max(inSum.GetValueOrDefault(hoveredNodeId), outSum.GetValueOrDefault(hoveredNodeId));
            double pct = (hv / totalFlow) * 100.0;
            readout = string.Format(
                CultureInfo.InvariantCulture,
                "{0} · {1:N0}{2} ({3:0.0}% of {4})",
                hNode.Label,
                hv,
                string.IsNullOrWhiteSpace(Unit) ? "" : " " + Unit,
                pct,
                TotalLabel);
        }
        else if (hoveredLinkIdx >= 0 && hoveredLinkIdx < ribbons.Count)
        {
            var hl = ribbons[hoveredLinkIdx].Link;
            string sLbl = nodeMap.TryGetValue(hl.SourceId, out var sn) ? sn.Label : hl.SourceId;
            string tLbl = nodeMap.TryGetValue(hl.TargetId, out var tn) ? tn.Label : hl.TargetId;
            readout = string.Format(
                CultureInfo.InvariantCulture,
                "{0} → {1} · {2:N0}{3} ({4:0.0}%)",
                sLbl,
                tLbl,
                hl.Value,
                string.IsNullOrWhiteSpace(Unit) ? "" : " " + Unit,
                (hl.Value / totalFlow) * 100.0);
        }

        // Floating spring-gliding tooltip card for hovered node or ribbon
        double sTipX = 50.0;
        double sTipY = 12.0;
        Node? sTipContent = null;
        if (hoveredNodeId is { Length: > 0 } tipNodeId && nodeMap.TryGetValue(tipNodeId, out var tipNode) && animRects.TryGetValue(tipNodeId, out var tipRect))
        {
            double hv = Math.Max(inSum.GetValueOrDefault(tipNodeId), outSum.GetValueOrDefault(tipNodeId));
            double pct = (hv / totalFlow) * 100.0;
            sTipX = Math.Clamp(((tipRect.X + tipRect.Width * 0.5) / canvasW) * 100.0, 18.0, 82.0);
            sTipY = Math.Clamp(((tipRect.Y - 10.0) / canvasH) * 100.0, 8.0, 74.0);
            sTipContent = new Div
            {
                Class = "flex flex-col gap-0.5 text-[11px] tabular-nums",
                Children =
                [
                    new UIText(tipNode.Label) { Class = "font-semibold text-foreground" },
                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0:N0}{1} · {2:0.1}%", hv, string.IsNullOrWhiteSpace(Unit) ? "" : " " + Unit, pct))
                    {
                        Class = "text-secondary",
                    },
                ],
            };
        }
        else if (hoveredLinkIdx >= 0 && hoveredLinkIdx < ribbons.Count)
        {
            var hr = ribbons[hoveredLinkIdx];
            string sLbl = nodeMap.TryGetValue(hr.Link.SourceId, out var sn) ? sn.Label : hr.Link.SourceId;
            string tLbl = nodeMap.TryGetValue(hr.Link.TargetId, out var tn) ? tn.Label : hr.Link.TargetId;
            sTipX = Math.Clamp((((hr.X0 + hr.X1) * 0.5) / canvasW) * 100.0, 20.0, 80.0);
            sTipY = Math.Clamp((((hr.Y0 + hr.Y1) * 0.5) / canvasH) * 100.0, 10.0, 74.0);
            sTipContent = new Div
            {
                Class = "flex flex-col gap-0.5 text-[11px] tabular-nums",
                Children =
                [
                    new UIText($"{sLbl} → {tLbl}") { Class = "font-semibold text-foreground whitespace-nowrap" },
                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0:N0}{1} · {2:0.1}%", hr.Link.Value, string.IsNullOrWhiteSpace(Unit) ? "" : " " + Unit, (hr.Link.Value / totalFlow) * 100.0))
                    {
                        Class = "text-secondary",
                    },
                ],
            };
        }
        stageChildren.Add(new ArcChartTooltip
        {
            Open = sTipContent is not null,
            TargetX = sTipX,
            TargetY = sTipY,
            UsePercentX = true,
            UsePercentY = true,
            CenterX = true,
            CenterY = false,
            Class = "px-2.5 py-1.5",
            Content = sTipContent,
        });

        var plotStage = new Div
        {
            Ref = _stageRef,
            Class = "relative w-full overflow-hidden rounded-panel border border-border-subtle bg-surface-muted/20 select-none",
            OnPointerMove = e => UpdateHoverFromCanvas(e, canvasW, canvasH),
            OnPointerLeave = _ =>
            {
                _hoveredNodeId.Value = null;
                _hoveredLinkIndex.Value = -1;
            },
            Children = stageChildren,
        };

        var rootChildren = new NodeList(4)
        {
            new Div
            {
                Class = "flex flex-wrap items-baseline justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new UIText(Title ?? "Signup journey") { Class = "text-sm font-semibold text-foreground" },
                            new UIText(Description ?? "Hover any node or ribbon to pour its share through the whole journey.")
                            {
                                Class = "text-xs text-secondary",
                            },
                        ],
                    },
                    new UIText(readout) { Class = "text-xs font-medium tabular-nums text-foreground" },
                ],
            },
        };

        if (colHeaderRow is not null) rootChildren.Add(colHeaderRow);
        rootChildren.Add(plotStage);

        if (ShowParticleToggle)
        {
            var flowToggle = new UIButton
            {
                Class = AdvChartParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    particlesOn
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border bg-surface text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _initialized = true;
                    _particlesOn.Value = !particlesOn;
                },
                Children =
                [
                    new Span
                    {
                        Class = AdvChartParts.Cn("size-1.5 rounded-pill", particlesOn ? "bg-accent" : "bg-muted"),
                    },
                    new UIText("Flow"),
                ],
            };
            flowToggle.Attributes["type"] = "button";
            flowToggle.Attributes["aria-pressed"] = particlesOn ? "true" : "false";
            flowToggle.Attributes["data-slot"] = "arc-sankey-flow-toggle";

            rootChildren.Add(new Div
            {
                Class = "flex items-center justify-between pt-0.5",
                Children =
                [
                    new UIText("Hover a node or ribbon to trace flow") { Class = "text-[11px] text-muted" },
                    flowToggle,
                ],
            });
        }

        return AdvChartParts.Style(
            new Div { Children = rootChildren },
            "arc-sankey-flow",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private void UpdateHoverFromCanvas(PointerEvent e, float canvasW, float canvasH)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        float x = (float)((e.Position.X - rect.Left) / rect.Width) * canvasW;
        float y = (float)((e.Position.Y - rect.Top) / rect.Height) * canvasH;

        foreach (var kv in _lastRects)
        {
            var r = kv.Value;
            if (x >= r.Left - 4f && x <= r.Right + 6f && y >= r.Top - 2f && y <= r.Bottom + 2f)
            {
                _hoveredLinkIndex.Value = -1;
                if (!string.Equals(_hoveredNodeId.Peek(), kv.Key, StringComparison.Ordinal))
                {
                    _hoveredNodeId.Value = kv.Key;
                }
                return;
            }
        }

        for (int i = 0; i < _lastRibbons.Length; i++)
        {
            var r = _lastRibbons[i];
            if (x >= r.X0 && x <= r.X1)
            {
                float t = (x - r.X0) / MathF.Max(1f, r.X1 - r.X0);
                float smooth = t * t * (3f - 2f * t);
                float yTop = r.Y0 + (r.Y1 - r.Y0) * smooth;
                float bandH = r.SH + (r.TH - r.SH) * smooth;
                if (y >= yTop - 2f && y <= yTop + bandH + 2f)
                {
                    _hoveredNodeId.Value = null;
                    if (_hoveredLinkIndex.Peek() != i) _hoveredLinkIndex.Value = i;
                    return;
                }
            }
        }
    }

    private static void TraceFromNode(
        string startId,
        IReadOnlyList<SankeyLink> links,
        Dictionary<string, double> inSum,
        Dictionary<string, double> outSum,
        out HashSet<string> tracedNodes,
        out Dictionary<int, double> linkShare)
    {
        tracedNodes = new HashSet<string>(StringComparer.Ordinal) { startId };
        linkShare = new Dictionary<int, double>();

        // Forward propagation
        var fwdRatio = new Dictionary<string, double>(StringComparer.Ordinal) { [startId] = 1.0 };
        bool changed = true;
        for (int pass = 0; pass < 6 && changed; pass++)
        {
            changed = false;
            for (int i = 0; i < links.Count; i++)
            {
                var l = links[i];
                if (!fwdRatio.TryGetValue(l.SourceId, out double sr) || sr <= 0.001) continue;
                double share = sr;
                if (!linkShare.TryGetValue(i, out double cur) || share > cur + 0.001)
                {
                    linkShare[i] = share;
                }
                double targetTot = Math.Max(1.0, inSum.GetValueOrDefault(l.TargetId));
                double contrib = (l.Value * sr) / targetTot;
                double next = Math.Min(1.0, fwdRatio.GetValueOrDefault(l.TargetId) + contrib);
                if (next > fwdRatio.GetValueOrDefault(l.TargetId) + 0.001)
                {
                    fwdRatio[l.TargetId] = next;
                    tracedNodes.Add(l.TargetId);
                    changed = true;
                }
            }
        }

        // Backward propagation
        var bwdRatio = new Dictionary<string, double>(StringComparer.Ordinal) { [startId] = 1.0 };
        changed = true;
        for (int pass = 0; pass < 6 && changed; pass++)
        {
            changed = false;
            for (int i = 0; i < links.Count; i++)
            {
                var l = links[i];
                if (!bwdRatio.TryGetValue(l.TargetId, out double tr) || tr <= 0.001) continue;
                double share = tr;
                if (!linkShare.TryGetValue(i, out double cur) || share > cur + 0.001)
                {
                    linkShare[i] = share;
                }
                double srcTot = Math.Max(1.0, outSum.GetValueOrDefault(l.SourceId));
                double contrib = (l.Value * tr) / srcTot;
                double next = Math.Min(1.0, bwdRatio.GetValueOrDefault(l.SourceId) + contrib);
                if (next > bwdRatio.GetValueOrDefault(l.SourceId) + 0.001)
                {
                    bwdRatio[l.SourceId] = next;
                    tracedNodes.Add(l.SourceId);
                    changed = true;
                }
            }
        }
    }

    private static VectorPath BuildRibbonPath(float x0, float y0, float sh, float x1, float y1, float th)
    {
        float midX = (x0 + x1) * 0.5f;
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0);
        pb.CubicTo(new Point(midX, y0), new Point(midX, y1), new Point(x1, y1));
        pb.LineTo(x1, y1 + th);
        pb.CubicTo(new Point(midX, y1 + th), new Point(midX, y0 + sh), new Point(x0, y0 + sh));
        pb.Close();
        return pb.ToPath();
    }

    private static Point EvalCubic(float x0, float y0, float cx0, float cy0, float cx1, float cy1, float x1, float y1, float t)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;
        float x = uuu * x0 + 3f * uu * t * cx0 + 3f * u * tt * cx1 + ttt * x1;
        float y = uuu * y0 + 3f * uu * t * cy0 + 3f * u * tt * cy1 + ttt * y1;
        return new Point(x, y);
    }
}
