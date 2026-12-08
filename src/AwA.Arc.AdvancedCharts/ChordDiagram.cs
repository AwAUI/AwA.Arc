using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>One group arranged around the outer ring of a <see cref="ChordDiagram"/>.</summary>
public sealed record ChordGroup(string Id, string Label, string? Category = null, Color? Color = null);

/// <summary>Named category grouping multiple <see cref="ChordGroup"/> arcs under one shared hue.</summary>
public sealed record ChordCategory(string Id, string Label, Color? Color = null);

/// <summary>Resolved outer arc group in a <see cref="ChordLayoutModel"/>.</summary>
public sealed class ChordModelGroup
{
    public required int Index { get; init; }
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required ChordGroup Source { get; init; }
    public int CategoryIndex { get; init; } = -1;
    public double Sent { get; init; }
    public double Received { get; init; }
    public double SentShare { get; init; }
    public double ReceivedShare { get; init; }
    public double StartAngle { get; init; }
    public double EndAngle { get; init; }
    public double MidAngle => (StartAngle + EndAngle) * 0.5;
    public double SweepAngle => Math.Max(0.0, EndAngle - StartAngle);
}

/// <summary>One bilateral chord ribbon connecting an unordered pair of groups (<c>GroupA &lt; GroupB</c>).</summary>
public sealed class ChordModelRibbon
{
    public required int Index { get; init; }
    public required int GroupA { get; init; }
    public required int GroupB { get; init; }
    public required double ValueAB { get; init; }
    public required double ValueBA { get; init; }
    public double Total => ValueAB + ValueBA;
    public int DominantGroup => ValueAB >= ValueBA ? GroupA : GroupB;
    public required double SourceStartAngle { get; init; }
    public required double SourceEndAngle { get; init; }
    public required double TargetStartAngle { get; init; }
    public required double TargetEndAngle { get; init; }

    public bool Connects(int groupIndex) => GroupA == groupIndex || GroupB == groupIndex;
}

/// <summary>Pure deterministic bilateral chord matrix layout for <see cref="ChordDiagram"/>.</summary>
public sealed class ChordLayoutModel
{
    public const double Tau = Math.PI * 2.0;

    public IReadOnlyList<ChordModelGroup> Groups { get; }
    public IReadOnlyList<ChordCategory> Categories { get; }
    public IReadOnlyList<ChordModelRibbon> Ribbons { get; }
    public double Total { get; }
    public bool IsEmpty => Ribbons.Count == 0 || Total <= 0;

    private ChordLayoutModel(
        IReadOnlyList<ChordModelGroup> groups,
        IReadOnlyList<ChordCategory> categories,
        IReadOnlyList<ChordModelRibbon> ribbons,
        double total)
    {
        Groups = groups;
        Categories = categories;
        Ribbons = ribbons;
        Total = total;
    }

    public static ChordLayoutModel Build(
        IReadOnlyList<ChordGroup>? groups,
        IReadOnlyList<IReadOnlyList<double>>? matrix,
        IReadOnlyList<ChordCategory>? categories = null,
        double padAngle = 0.04)
    {
        var rawGroups = new List<ChordGroup>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (groups is not null)
        {
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                if (g is null || string.IsNullOrEmpty(g.Id) || !seen.Add(g.Id)) continue;
                rawGroups.Add(g);
            }
        }

        var catList = new List<ChordCategory>();
        var catById = new Dictionary<string, int>(StringComparer.Ordinal);
        if (categories is not null)
        {
            for (int i = 0; i < categories.Count; i++)
            {
                var c = categories[i];
                if (c is null || string.IsNullOrEmpty(c.Id) || catById.ContainsKey(c.Id)) continue;
                catById[c.Id] = catList.Count;
                catList.Add(c);
            }
        }

        int n = rawGroups.Count;
        if (n == 0 || matrix is null || matrix.Count == 0)
        {
            return new ChordLayoutModel(Array.Empty<ChordModelGroup>(), catList, Array.Empty<ChordModelRibbon>(), 0);
        }

        var flows = new double[n, n];
        var sent = new double[n];
        var received = new double[n];
        var volume = new double[n];
        double totalDirected = 0;

        for (int i = 0; i < n; i++)
        {
            var row = i < matrix.Count ? matrix[i] : null;
            if (row is null) continue;
            for (int j = 0; j < n; j++)
            {
                if (i == j || j >= row.Count) continue;
                double v = double.IsFinite(row[j]) && row[j] > 0 ? row[j] : 0;
                flows[i, j] = v;
                sent[i] += v;
                received[j] += v;
                totalDirected += v;
            }
        }

        // Bilateral volume per group (total flow touching group i: outbound + inbound, or outbound if symmetric)
        double sumVol = 0;
        for (int i = 0; i < n; i++)
        {
            volume[i] = sent[i] + received[i];
            sumVol += volume[i];
        }
        if (sumVol <= 0 || totalDirected <= 0)
        {
            return new ChordLayoutModel(Array.Empty<ChordModelGroup>(), catList, Array.Empty<ChordModelRibbon>(), 0);
        }

        int activeGroups = 0;
        for (int i = 0; i < n; i++) if (volume[i] > 0) activeGroups++;
        double clampedPad = Math.Clamp(padAngle, 0.0, Math.Min(0.18, Tau / Math.Max(1, activeGroups * 3)));
        double availableAngle = Math.Max(0.1, Tau - clampedPad * activeGroups);

        var startAngles = new double[n];
        var endAngles = new double[n];
        double cursor = 0.0;
        for (int i = 0; i < n; i++)
        {
            startAngles[i] = cursor;
            if (volume[i] > 0)
            {
                double sweep = availableAngle * (volume[i] / sumVol);
                endAngles[i] = cursor + sweep;
                cursor = endAngles[i] + clampedPad;
            }
            else
            {
                endAngles[i] = cursor;
            }
        }

        var modelGroups = new ChordModelGroup[n];
        for (int i = 0; i < n; i++)
        {
            var src = rawGroups[i];
            int cIdx = !string.IsNullOrEmpty(src.Category) && catById.TryGetValue(src.Category, out int found) ? found : -1;
            modelGroups[i] = new ChordModelGroup
            {
                Index = i,
                Id = src.Id,
                Label = src.Label,
                Source = src,
                CategoryIndex = cIdx,
                Sent = sent[i],
                Received = received[i],
                SentShare = sent[i] / totalDirected,
                ReceivedShare = received[i] / totalDirected,
                StartAngle = startAngles[i],
                EndAngle = endAngles[i],
            };
        }

        // Sub-arc cursors per group in clockwise partner order to minimize ribbon crossings
        var subCursor = new double[n];
        Array.Copy(startAngles, subCursor, n);
        var subSpans = new (double Start, double End)[n, n];
        for (int i = 0; i < n; i++)
        {
            if (volume[i] <= 0) continue;
            double sweep = endAngles[i] - startAngles[i];
            for (int step = 1; step < n; step++)
            {
                int partner = (i + step) % n;
                double pairFlow = flows[i, partner] + flows[partner, i];
                if (pairFlow <= 0) continue;
                double sub = sweep * (pairFlow / volume[i]);
                subSpans[i, partner] = (subCursor[i], subCursor[i] + sub);
                subCursor[i] += sub;
            }
        }

        var ribbons = new List<ChordModelRibbon>();
        for (int a = 0; a < n; a++)
        {
            for (int b = a + 1; b < n; b++)
            {
                double ab = flows[a, b];
                double ba = flows[b, a];
                if (ab + ba <= 0) continue;
                var spanA = subSpans[a, b];
                var spanB = subSpans[b, a];
                ribbons.Add(new ChordModelRibbon
                {
                    Index = ribbons.Count,
                    GroupA = a,
                    GroupB = b,
                    ValueAB = ab,
                    ValueBA = ba,
                    SourceStartAngle = spanA.Start,
                    SourceEndAngle = spanA.End,
                    TargetStartAngle = spanB.Start,
                    TargetEndAngle = spanB.End,
                });
            }
        }

        return new ChordLayoutModel(modelGroups, catList, ribbons, totalDirected);
    }
}

/// <summary>
/// Arc Pro circular Chord Diagram: visualizes bilateral matrix flows around a segmented ring with quadratic-Bézier
/// ribbons curving through the center, arc/ribbon hover spotlighting, click group isolation, and synchronized legend.
/// </summary>
public sealed partial class ChordDiagram : Component
{
    private readonly State<string?> _hoveredGroupId = new((string?)null);
    private readonly State<int> _hoveredRibbonIndex = new(-1);
    private readonly State<string?> _activeGroupId = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<ChordGroup> Groups { get; set; } = Array.Empty<ChordGroup>();
    public IReadOnlyList<IReadOnlyList<double>> Matrix { get; set; } = Array.Empty<IReadOnlyList<double>>();
    public IReadOnlyList<ChordCategory>? Categories { get; set; }
    public double PadAngle { get; set; } = 0.045;
    public float Size { get; set; } = 320f;
    public bool ShowLegend { get; set; } = true;
    public Func<double, string>? FormatValue { get; set; }
    public Action<string?, ChordGroup?>? OnActiveGroupChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        float size = Math.Clamp(Size, 200f, 640f);
        var model = ChordLayoutModel.Build(Groups, Matrix, Categories, PadAngle);

        string? activeId = _activeGroupId.Value;
        string? hoveredGroupId = _hoveredGroupId.Value;
        int hoveredRibbon = _hoveredRibbonIndex.Value;
        if (hoveredRibbon >= model.Ribbons.Count) hoveredRibbon = -1;

        string? focusGroupId = hoveredGroupId ?? activeId;
        int focusGroupIdx = -1;
        if (focusGroupId is not null)
        {
            for (int i = 0; i < model.Groups.Count; i++)
            {
                if (string.Equals(model.Groups[i].Id, focusGroupId, StringComparison.Ordinal))
                {
                    focusGroupIdx = i;
                    break;
                }
            }
        }

        Color GroupColor(int groupIndex)
        {
            var g = model.Groups[groupIndex];
            if (g.Source.Color.HasValue) return g.Source.Color.Value;
            if (g.CategoryIndex >= 0 && g.CategoryIndex < model.Categories.Count)
            {
                return AdvChartParts.SeriesColor(tokens, g.CategoryIndex, model.Categories[g.CategoryIndex].Color);
            }
            return AdvChartParts.SeriesColor(tokens, groupIndex);
        }

        float outerR = size * 0.41f;
        float innerR = outerR - 14f;

        var surface = new PaintSurface((dc, bounds) => DrawChord(
            dc, bounds, model, outerR, innerR, GroupColor, tokens, focusGroupIdx, hoveredRibbon))
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, model, size, outerR, innerR),
            OnPointerLeave = _ => { _hoveredGroupId.Value = null; _hoveredRibbonIndex.Value = -1; },
            OnPointerDown = e => SelectAt(e, model, size, outerR, innerR),
        };

        string Fmt(double v) => FormatValue is not null ? FormatValue(v) : v.ToString("0.#", CultureInfo.CurrentCulture);

        // Tooltip
        Node? tipContent = null;
        if (hoveredRibbon >= 0 && hoveredRibbon < model.Ribbons.Count)
        {
            var r = model.Ribbons[hoveredRibbon];
            var ga = model.Groups[r.GroupA];
            var gb = model.Groups[r.GroupB];
            var ca = GroupColor(r.GroupA);
            tipContent = new Div
            {
                Class = "flex flex-col gap-0.5 text-xs whitespace-nowrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + AdvChartParts.CssColor(ca) + ";" },
                            new UIText($"{ga.Label} ↔ {gb.Label}") { Class = "font-semibold text-foreground" },
                        ],
                    },
                    new UIText($"{ga.Label} → {gb.Label}: {Fmt(r.ValueAB)} · {gb.Label} → {ga.Label}: {Fmt(r.ValueBA)}")
                    {
                        Class = "text-[11px] text-secondary tabular-nums",
                    },
                ],
            };
        }
        else if (focusGroupIdx >= 0)
        {
            var g = model.Groups[focusGroupIdx];
            var c = GroupColor(focusGroupIdx);
            tipContent = new Div
            {
                Class = "flex flex-col gap-0.5 text-xs whitespace-nowrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + AdvChartParts.CssColor(c) + ";" },
                            new UIText(g.Label) { Class = "font-semibold text-foreground" },
                        ],
                    },
                    new UIText($"Out {Fmt(g.Sent)} ({g.SentShare * 100:0.#}%) · In {Fmt(g.Received)} ({g.ReceivedShare * 100:0.#}%)")
                    {
                        Class = "text-[11px] text-secondary tabular-nums",
                    },
                ],
            };
        }

        var children = new NodeList(2);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-2" };
            if (!string.IsNullOrEmpty(Title)) header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            if (!string.IsNullOrEmpty(Description)) header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            children.Add(header);
        }

        var bodyRow = new Div { Class = "flex flex-wrap items-center gap-5" };
        bodyRow.Children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Children =
            [
                surface,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = size * 0.5,
                    TargetY = 8.0,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        if (ShowLegend && model.Groups.Count > 0)
        {
            var legend = new Div { Class = "flex flex-col gap-1.5 min-w-[152px]" };
            for (int i = 0; i < model.Groups.Count; i++)
            {
                var g = model.Groups[i];
                string gid = g.Id;
                bool isFocused = focusGroupIdx == i;
                bool dimmed = focusGroupIdx >= 0 && !isFocused;
                var c = GroupColor(i);
                var btn = new UIButton
                {
                    Class = AdvChartParts.Cn(
                        "flex items-center justify-between gap-3 rounded-control border px-2.5 py-1.5 text-xs transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isFocused
                            ? "border-border-strong bg-surface-muted text-foreground"
                            : "border-transparent hover:bg-surface-muted/60 text-secondary",
                        dimmed ? "opacity-45" : "opacity-100"),
                    OnClick = _ => ToggleGroup(gid, g.Source),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                new Div { Class = "size-2.5 rounded-pill shrink-0", Style = "background-color: " + AdvChartParts.CssColor(c) + ";" },
                                new UIText(g.Label) { Class = "truncate font-medium" },
                            ],
                        },
                        new UIText(Fmt(g.Sent)) { Class = "font-semibold tabular-nums text-foreground" },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-pressed"] = string.Equals(gid, activeId, StringComparison.Ordinal) ? "true" : "false";
                legend.Children.Add(btn);
            }
            bodyRow.Children.Add(legend);
        }

        children.Add(bodyRow);

        return AdvChartParts.Style(
            new Div { Children = children },
            "arc-chord-diagram",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void ToggleGroup(string id, ChordGroup src)
    {
        bool same = string.Equals(_activeGroupId.Peek(), id, StringComparison.Ordinal);
        _activeGroupId.Value = same ? null : id;
        OnActiveGroupChanged?.Invoke(same ? null : id, same ? null : src);
    }

    private (int GroupIdx, int RibbonIdx) HitTest(PointerEvent e, ChordLayoutModel model, float size, float outerR, float innerR)
    {
        if (model.IsEmpty || _surfaceRef.Current is not { } el) return (-1, -1);
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float cx = size * 0.5f;
        float cy = size * 0.5f;
        float dx = (e.Position.X - rect.Left) - cx;
        float dy = (e.Position.Y - rect.Top) - cy;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        double angle = Math.Atan2(dy, dx) + Math.PI * 0.5;
        if (angle < 0) angle += ChordLayoutModel.Tau;

        if (dist >= innerR - 4f && dist <= outerR + 10f)
        {
            for (int i = 0; i < model.Groups.Count; i++)
            {
                var g = model.Groups[i];
                if (angle >= g.StartAngle && angle <= g.EndAngle)
                {
                    return (i, -1);
                }
            }
        }
        else if (dist < innerR - 4f)
        {
            // Nearest ribbon chord to pointer
            int best = -1;
            float bestD = 16f;
            for (int i = 0; i < model.Ribbons.Count; i++)
            {
                var r = model.Ribbons[i];
                double midA = (r.SourceStartAngle + r.SourceEndAngle) * 0.5;
                double midB = (r.TargetStartAngle + r.TargetEndAngle) * 0.5;
                var pA = Polar(cx, cy, innerR - 2f, midA);
                var pB = Polar(cx, cy, innerR - 2f, midB);
                var ctrl = new Point(cx, cy);
                float d = DistToQuadBezier(new Point(cx + dx, cy + dy), pA, ctrl, pB);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            return (-1, best);
        }
        return (-1, -1);
    }

    private void UpdateHover(PointerEvent e, ChordLayoutModel model, float size, float outerR, float innerR)
    {
        var (gIdx, rIdx) = HitTest(e, model, size, outerR, innerR);
        _hoveredGroupId.Value = gIdx >= 0 ? model.Groups[gIdx].Id : null;
        _hoveredRibbonIndex.Value = rIdx;
    }

    private void SelectAt(PointerEvent e, ChordLayoutModel model, float size, float outerR, float innerR)
    {
        var (gIdx, rIdx) = HitTest(e, model, size, outerR, innerR);
        if (gIdx >= 0)
        {
            ToggleGroup(model.Groups[gIdx].Id, model.Groups[gIdx].Source);
        }
        else if (rIdx >= 0)
        {
            int dom = model.Ribbons[rIdx].DominantGroup;
            ToggleGroup(model.Groups[dom].Id, model.Groups[dom].Source);
        }
        else
        {
            _activeGroupId.Value = null;
            OnActiveGroupChanged?.Invoke(null, null);
        }
    }

    private static Point Polar(float cx, float cy, float radius, double clockwiseFromNorth)
    {
        double rad = clockwiseFromNorth - Math.PI * 0.5;
        return new Point(cx + radius * (float)Math.Cos(rad), cy + radius * (float)Math.Sin(rad));
    }

    private static float DistToQuadBezier(Point p, Point a, Point c, Point b)
    {
        float minD = float.PositiveInfinity;
        const int steps = 12;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float mt = 1f - t;
            float qx = mt * mt * a.X + 2f * mt * t * c.X + t * t * b.X;
            float qy = mt * mt * a.Y + 2f * mt * t * c.Y + t * t * b.Y;
            float dx = p.X - qx;
            float dy = p.Y - qy;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < minD) minD = d;
        }
        return minD;
    }

    private static void DrawChord(
        DrawingContext dc,
        Rect bounds,
        ChordLayoutModel model,
        float outerR,
        float innerR,
        Func<int, Color> groupColor,
        ArcDesignTokens tokens,
        int focusGroupIdx,
        int hoveredRibbon)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || model.IsEmpty) return;

        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.5f;
        float ribbonR = innerR - 3f;
        var center = new Point(cx, cy);

        // 1. Draw ribbons first (non-highlighted behind highlighted)
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < model.Ribbons.Count; i++)
            {
                var r = model.Ribbons[i];
                bool isHighlighted = (hoveredRibbon == i)
                    || (hoveredRibbon < 0 && focusGroupIdx >= 0 && r.Connects(focusGroupIdx));
                bool anyFilter = hoveredRibbon >= 0 || focusGroupIdx >= 0;

                if (pass == 0 && isHighlighted) continue;
                if (pass == 1 && !isHighlighted) continue;

                Color baseC = groupColor(r.DominantGroup);
                float alpha = !anyFilter ? 0.42f : (isHighlighted ? 0.72f : 0.08f);
                Color fill = AdvChartParts.WithAlpha(baseC, alpha);

                var pb = BuildRibbonPath(cx, cy, ribbonR, r);
                dc.FillPath(pb, fill);
                if (isHighlighted)
                {
                    dc.StrokePath(pb, AdvChartParts.WithAlpha(baseC, 0.85f), new Stroke(1f));
                }
            }
        }

        // 2. Draw outer group arcs
        for (int i = 0; i < model.Groups.Count; i++)
        {
            var g = model.Groups[i];
            if (g.SweepAngle <= 1e-4) continue;

            Color c = groupColor(i);
            bool dimmed = (focusGroupIdx >= 0 && focusGroupIdx != i)
                || (hoveredRibbon >= 0 && !model.Ribbons[hoveredRibbon].Connects(i));
            Color fill = dimmed ? AdvChartParts.WithAlpha(c, 0.30f) : c;

            var arcPath = BuildAnnularArc(center, innerR, outerR, g.StartAngle, g.EndAngle);
            dc.FillPath(arcPath, fill);
            dc.StrokePath(arcPath, tokens.Surface, new Stroke(1f));
        }
    }

    private static VectorPath BuildAnnularArc(Point center, float innerR, float outerR, double startCW, double endCW)
    {
        double a0 = startCW - Math.PI * 0.5;
        double a1 = endCW - Math.PI * 0.5;
        int segs = Math.Max(4, (int)Math.Ceiling(Math.Abs(a1 - a0) / (Math.PI / 24.0)));
        var pb = new PathBuilder();
        for (int i = 0; i <= segs; i++)
        {
            double a = a0 + (a1 - a0) * i / segs;
            float x = center.X + outerR * (float)Math.Cos(a);
            float y = center.Y + outerR * (float)Math.Sin(a);
            if (i == 0) pb.MoveTo(x, y); else pb.LineTo(x, y);
        }
        for (int i = segs; i >= 0; i--)
        {
            double a = a0 + (a1 - a0) * i / segs;
            float x = center.X + innerR * (float)Math.Cos(a);
            float y = center.Y + innerR * (float)Math.Sin(a);
            pb.LineTo(x, y);
        }
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildRibbonPath(float cx, float cy, float r, ChordModelRibbon ribbon)
    {
        var center = new Point(cx, cy);
        var pb = new PathBuilder();
        AppendArc(pb, cx, cy, r, ribbon.SourceStartAngle, ribbon.SourceEndAngle, moveToFirst: true);
        var tStart = Polar(cx, cy, r, ribbon.TargetStartAngle);
        pb.QuadTo(center, tStart);
        AppendArc(pb, cx, cy, r, ribbon.TargetStartAngle, ribbon.TargetEndAngle, moveToFirst: false);
        var sStart = Polar(cx, cy, r, ribbon.SourceStartAngle);
        pb.QuadTo(center, sStart);
        pb.Close();
        return pb.ToPath();
    }

    private static void AppendArc(PathBuilder pb, float cx, float cy, float r, double startCW, double endCW, bool moveToFirst)
    {
        int segs = Math.Max(3, (int)Math.Ceiling(Math.Abs(endCW - startCW) / (Math.PI / 24.0)));
        for (int i = 0; i <= segs; i++)
        {
            double a = startCW + (endCW - startCW) * i / segs;
            var pt = Polar(cx, cy, r, a);
            if (i == 0 && moveToFirst) pb.MoveTo(pt);
            else pb.LineTo(pt);
        }
    }
}
