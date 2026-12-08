using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>How a <see cref="Streamgraph"/> stacks its layers.</summary>
public enum StreamOffset
{
    /// <summary>Minimizes layer slopes for a flowing stream (Byron &amp; Wattenberg), leveled so it never tilts.</summary>
    Wiggle,

    /// <summary>Centers the stack symmetrically around the horizontal midpoint.</summary>
    Silhouette,

    /// <summary>Stacks upwards from a flat zero baseline.</summary>
    Zero,
}

/// <summary>One named numeric layer in a <see cref="Streamgraph"/>.</summary>
public sealed record StreamSeries(string Key, string Name, IReadOnlyList<double> Values, Color? Color = null);

/// <summary>Pure Byron-Wattenberg wiggle / silhouette / zero stacking solver for <see cref="Streamgraph"/>.</summary>
public sealed class StreamgraphStack
{
    public double[][] Lower { get; }
    public double[][] Upper { get; }
    public double MinY { get; }
    public double MaxY { get; }
    public int LayerCount { get; }
    public int PointCount { get; }

    private StreamgraphStack(double[][] lower, double[][] upper, double minY, double maxY, int layers, int points)
    {
        Lower = lower;
        Upper = upper;
        MinY = minY;
        MaxY = maxY;
        LayerCount = layers;
        PointCount = points;
    }

    public static StreamgraphStack Compute(IReadOnlyList<double[]> layers, StreamOffset offset)
    {
        int m = layers.Count;
        int n = 0;
        for (int i = 0; i < m; i++)
        {
            if (layers[i].Length > n) n = layers[i].Length;
        }
        var lower = new double[m][];
        var upper = new double[m][];
        for (int i = 0; i < m; i++)
        {
            lower[i] = new double[n];
            upper[i] = new double[n];
        }
        if (m == 0 || n == 0)
        {
            return new StreamgraphStack(lower, upper, 0, 1, m, n);
        }

        double Val(int layer, int x)
        {
            var arr = layers[layer];
            if (x >= arr.Length) return 0;
            double v = arr[x];
            return double.IsFinite(v) && v > 0 ? v : 0;
        }

        var baseline = new double[n];
        if (offset == StreamOffset.Silhouette)
        {
            for (int x = 0; x < n; x++)
            {
                double sum = 0;
                for (int i = 0; i < m; i++) sum += Val(i, x);
                baseline[x] = -0.5 * sum;
            }
        }
        else if (offset == StreamOffset.Wiggle)
        {
            // Byron & Wattenberg streamgraph baseline minimizing weighted slope variance
            baseline[0] = 0;
            for (int x = 1; x < n; x++)
            {
                double total = 0;
                double weighted = 0;
                for (int i = 0; i < m; i++)
                {
                    double curr = Val(i, x);
                    double prev = Val(i, x - 1);
                    double df = curr - prev;
                    double inner = 0.5 * df;
                    for (int j = 0; j < i; j++)
                    {
                        inner += Val(j, x) - Val(j, x - 1);
                    }
                    weighted += curr * inner;
                    total += curr;
                }
                baseline[x] = baseline[x - 1] - (total > 1e-9 ? weighted / total : 0);
            }
            // Level the baseline so start and end share the same vertical center
            double startMid = baseline[0];
            double endMid = baseline[n - 1];
            for (int x = 0; x < n; x++)
            {
                double t = n <= 1 ? 0 : (double)x / (n - 1);
                baseline[x] -= startMid + (endMid - startMid) * t;
            }
        }

        double minY = double.PositiveInfinity;
        double maxY = double.NegativeInfinity;
        for (int x = 0; x < n; x++)
        {
            double acc = baseline[x];
            for (int i = 0; i < m; i++)
            {
                double v = Val(i, x);
                lower[i][x] = acc;
                acc += v;
                upper[i][x] = acc;
                if (lower[i][x] < minY) minY = lower[i][x];
                if (upper[i][x] > maxY) maxY = upper[i][x];
            }
        }

        if (!double.IsFinite(minY) || !double.IsFinite(maxY) || Math.Abs(maxY - minY) < 1e-9)
        {
            minY = 0;
            maxY = 1;
        }
        return new StreamgraphStack(lower, upper, minY, maxY, m, n);
    }
}

/// <summary>
/// Multi-layer flowing streamgraph supporting <see cref="StreamOffset.Wiggle"/>, <see cref="StreamOffset.Silhouette"/>,
/// and <see cref="StreamOffset.Zero"/> baselines, smooth Catmull-Rom cubic curves, interactive hover crosshair and
/// layer isolation, and toggleable legend pills.
/// </summary>
public sealed partial class Streamgraph : Component
{
    private const float PadLeft = 12f;
    private const float PadRight = 12f;
    private const float PadTop = 14f;
    private const float PadBottom = 10f;

    private readonly State<int> _hoveredX = new(-1);
    private readonly State<string?> _hoveredKey = new((string?)null);
    private readonly State<HashSet<string>> _hiddenKeys = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<StreamSeries> Series { get; set; } = Array.Empty<StreamSeries>();
    public IReadOnlyList<string>? Labels { get; set; }
    public StreamOffset Offset { get; set; } = StreamOffset.Wiggle;
    public bool ShowLegend { get; set; } = true;
    public float Width { get; set; } = 500f;
    public float Height { get; set; } = 240f;
    public Func<double, string>? FormatValue { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var allSeries = Series ?? Array.Empty<StreamSeries>();
        var labels = Labels;
        var hidden = _hiddenKeys.Value;
        float width = MathF.Max(180f, Width);
        float height = MathF.Max(110f, Height);

        var visibleSeries = new List<(int OriginalIndex, StreamSeries Series)>(allSeries.Count);
        var layerArrays = new List<double[]>(allSeries.Count);
        int maxPoints = labels?.Count ?? 0;

        for (int i = 0; i < allSeries.Count; i++)
        {
            var s = allSeries[i];
            if (s.Values is { Count: > 0 } vals && vals.Count > maxPoints)
            {
                maxPoints = vals.Count;
            }
            if (hidden.Contains(s.Key)) continue;
            visibleSeries.Add((i, s));
            var arr = new double[s.Values?.Count ?? 0];
            for (int k = 0; k < arr.Length; k++) arr[k] = s.Values![k];
            layerArrays.Add(arr);
        }

        var stack = StreamgraphStack.Compute(layerArrays, Offset);
        int hoveredX = _hoveredX.Value;
        if (hoveredX >= stack.PointCount) hoveredX = -1;
        string? hoveredKey = _hoveredKey.Value;

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4, tokens.Accent, tokens.Success];

        var surface = new PaintSurface((dc, bounds) => DrawStream(
            dc, bounds, visibleSeries, stack, palette, tokens, hoveredX, hoveredKey))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-crosshair",
            OnPointerMove = e => UpdateHover(e, visibleSeries, stack, height),
            OnPointerLeave = _ => { _hoveredX.Value = -1; _hoveredKey.Value = null; },
        };

        // Tooltip
        double tipX = width * 0.5;
        double tipY = 10.0;
        Node? tipContent = null;
        if (hoveredX >= 0 && stack.PointCount > 0 && visibleSeries.Count > 0)
        {
            double plotW = Math.Max(1.0, width - PadLeft - PadRight);
            double px = stack.PointCount <= 1
                ? PadLeft + plotW * 0.5
                : PadLeft + plotW * ((double)hoveredX / (stack.PointCount - 1));
            tipX = px + 172.0 <= width - 8.0 ? px + 12.0 : Math.Max(8.0, px - 160.0);

            string xLabel = labels is not null && hoveredX < labels.Count
                ? labels[hoveredX]
                : (hoveredX + 1).ToString(CultureInfo.InvariantCulture);

            string Fmt(double v) => FormatValue is not null ? FormatValue(v) : v.ToString("0.##", CultureInfo.CurrentCulture);
            var lines = new NodeList
            {
                new UIText(xLabel) { Class = "text-[11px] font-medium text-secondary mb-0.5" },
            };
            for (int li = visibleSeries.Count - 1; li >= 0; li--)
            {
                var (origIdx, s) = visibleSeries[li];
                double val = s.Values is not null && hoveredX < s.Values.Count ? s.Values[hoveredX] : 0;
                var c = s.Color ?? palette[origIdx % palette.Length];
                bool isLayer = string.Equals(s.Key, hoveredKey, StringComparison.Ordinal);
                lines.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new Div { Class = "size-2 rounded-[2px] shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                                new UIText(s.Name) { Class = isLayer ? "text-foreground font-semibold" : "text-muted" },
                            ],
                        },
                        new UIText(Fmt(val)) { Class = "font-semibold tabular-nums text-foreground" },
                    ],
                });
            }
            tipContent = new Div { Class = "flex flex-col gap-0.5 min-w-[136px]", Children = lines };
        }

        var children = new NodeList(4);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-2" };
            if (!string.IsNullOrEmpty(Title)) header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            if (!string.IsNullOrEmpty(Description)) header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            children.Add(header);
        }

        children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children =
            [
                surface,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = false,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        if (labels is { Count: > 0 })
        {
            var xRow = new Div
            {
                Class = "flex items-center justify-between mt-1.5",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; padding-left: {1:0.##}px; padding-right: {2:0.##}px;", width, PadLeft, PadRight),
            };
            int step = Math.Max(1, labels.Count / 6);
            for (int i = 0; i < labels.Count; i += step)
            {
                xRow.Children.Add(new UIText(labels[i])
                {
                    Class = ArcParts.Cn("text-xs truncate", i == hoveredX ? "text-foreground font-medium" : "text-muted"),
                });
            }
            children.Add(xRow);
        }

        if (ShowLegend && allSeries.Count > 0)
        {
            var legend = new Div { Class = "flex flex-wrap items-center gap-2 mt-3 pt-2.5 border-t border-border-subtle" };
            for (int i = 0; i < allSeries.Count; i++)
            {
                var s = allSeries[i];
                string key = s.Key;
                bool isHidden = hidden.Contains(key);
                var c = s.Color ?? palette[i % palette.Length];
                var pill = new UIButton
                {
                    Class = ArcParts.Cn(
                        "inline-flex items-center gap-1.5 rounded-pill border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isHidden
                            ? "border-border-subtle bg-transparent text-muted opacity-55"
                            : "border-border bg-surface-muted/70 text-foreground hover:bg-surface-muted"),
                    OnClick = _ => ToggleSeries(key),
                    Children =
                    [
                        new Div { Class = "size-2 rounded-[2px] shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                        new UIText(s.Name) { Class = "truncate" },
                    ],
                };
                pill.Attributes["type"] = "button";
                pill.Attributes["aria-pressed"] = isHidden ? "false" : "true";
                legend.Children.Add(pill);
            }
            children.Add(legend);
        }

        return ArcParts.Style(
            new Div { Children = children },
            "arc-streamgraph",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void ToggleSeries(string key)
    {
        var next = new HashSet<string>(_hiddenKeys.Peek(), StringComparer.Ordinal);
        if (!next.Add(key)) next.Remove(key);
        _hiddenKeys.Value = next;
    }

    private void UpdateHover(PointerEvent e, List<(int OriginalIndex, StreamSeries Series)> visible, StreamgraphStack stack, float height)
    {
        if (stack.PointCount <= 0 || visible.Count == 0 || _surfaceRef.Current is not { } el)
        {
            _hoveredX.Value = -1;
            _hoveredKey.Value = null;
            return;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float plotW = MathF.Max(1f, rect.Width - PadLeft - PadRight);
        float plotH = MathF.Max(1f, height - PadTop - PadBottom);
        float lx = e.Position.X - rect.Left - PadLeft;
        float ly = e.Position.Y - rect.Top - PadTop;
        if (lx < -6f || lx > plotW + 6f)
        {
            _hoveredX.Value = -1;
            _hoveredKey.Value = null;
            return;
        }

        int xi = stack.PointCount == 1
            ? 0
            : Math.Clamp((int)MathF.Round(Math.Clamp(lx / plotW, 0f, 1f) * (stack.PointCount - 1)), 0, stack.PointCount - 1);
        _hoveredX.Value = xi;

        double span = Math.Max(1e-9, stack.MaxY - stack.MinY);
        double dataY = stack.MinY + (1.0 - Math.Clamp(ly / plotH, 0.0, 1.0)) * span;
        string? hitKey = null;
        for (int li = 0; li < visible.Count; li++)
        {
            if (dataY >= stack.Lower[li][xi] && dataY <= stack.Upper[li][xi])
            {
                hitKey = visible[li].Series.Key;
                break;
            }
        }
        _hoveredKey.Value = hitKey;
    }

    private static void DrawStream(
        DrawingContext dc,
        Rect bounds,
        List<(int OriginalIndex, StreamSeries Series)> visible,
        StreamgraphStack stack,
        Color[] palette,
        ArcDesignTokens tokens,
        int hoveredX,
        string? hoveredKey)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || visible.Count == 0 || stack.PointCount < 2) return;

        float left = bounds.Left + PadLeft;
        float right = bounds.Right - PadRight;
        float top = bounds.Top + PadTop;
        float bottom = bounds.Bottom - PadBottom;
        float plotW = MathF.Max(1f, right - left);
        float plotH = MathF.Max(1f, bottom - top);
        double span = Math.Max(1e-9, stack.MaxY - stack.MinY);
        int n = stack.PointCount;

        Point Map(int xi, double yVal)
        {
            float px = left + plotW * ((float)xi / (n - 1));
            float py = bottom - (float)((yVal - stack.MinY) / span) * plotH;
            return new Point(px, py);
        }

        for (int li = 0; li < visible.Count; li++)
        {
            var (origIdx, s) = visible[li];
            Color baseColor = s.Color ?? palette[origIdx % palette.Length];
            bool isFocused = hoveredKey is not null && string.Equals(s.Key, hoveredKey, StringComparison.Ordinal);
            bool dimmed = hoveredKey is not null && !isFocused;
            Color fill = dimmed ? ArcColor.WithOpacity(baseColor, 0.28) : ArcColor.WithOpacity(baseColor, isFocused ? 0.94 : 0.82);

            var topPts = new Point[n];
            var botPts = new Point[n];
            for (int x = 0; x < n; x++)
            {
                topPts[x] = Map(x, stack.Upper[li][x]);
                botPts[x] = Map(x, stack.Lower[li][x]);
            }

            var pb = new PathBuilder();
            pb.MoveTo(topPts[0]);
            AppendSmoothSpline(pb, topPts, forward: true);
            pb.LineTo(botPts[n - 1]);
            AppendSmoothSpline(pb, botPts, forward: false);
            pb.Close();

            dc.FillPath(pb.ToPath(), fill);
            if (isFocused)
            {
                dc.StrokePath(pb.ToPath(), tokens.Surface, new Stroke(1.25f));
            }
        }

        if (hoveredX >= 0 && hoveredX < n)
        {
            float hx = left + plotW * ((float)hoveredX / (n - 1));
            dc.DrawLine(new Point(hx, top), new Point(hx, bottom), ArcColor.WithOpacity(tokens.Foreground, 0.5), new Stroke(1f));
        }
    }

    private static void AppendSmoothSpline(PathBuilder pb, Point[] pts, bool forward)
    {
        int n = pts.Length;
        if (forward)
        {
            for (int i = 0; i < n - 1; i++)
            {
                var p0 = pts[Math.Max(0, i - 1)];
                var p1 = pts[i];
                var p2 = pts[i + 1];
                var p3 = pts[Math.Min(n - 1, i + 2)];
                var c1 = new Point(p1.X + (p2.X - p0.X) / 6f, p1.Y + (p2.Y - p0.Y) / 6f);
                var c2 = new Point(p2.X - (p3.X - p1.X) / 6f, p2.Y - (p3.Y - p1.Y) / 6f);
                pb.CubicTo(c1, c2, p2);
            }
        }
        else
        {
            for (int i = n - 1; i > 0; i--)
            {
                var p0 = pts[Math.Min(n - 1, i + 1)];
                var p1 = pts[i];
                var p2 = pts[i - 1];
                var p3 = pts[Math.Max(0, i - 2)];
                var c1 = new Point(p1.X + (p2.X - p0.X) / 6f, p1.Y + (p2.Y - p0.Y) / 6f);
                var c2 = new Point(p2.X - (p3.X - p1.X) / 6f, p2.Y - (p3.Y - p1.Y) / 6f);
                pb.CubicTo(c1, c2, p2);
            }
        }
    }
}
