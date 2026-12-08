using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>One before/after comparison line in a <see cref="SlopeChart"/>.</summary>
public sealed record SlopeItem(string Key, string Label, double Start, double End, Color? Color = null);

/// <summary>Pure collision-relaxation layout for <see cref="SlopeChart"/> endpoint labels.</summary>
public static class SlopeLabelLayout
{
    /// <summary>Relaxes target Y positions to maintain at least <paramref name="minGap"/> spacing within [<paramref name="top"/>, <paramref name="bottom"/>].</summary>
    public static float[] Relax(ReadOnlySpan<float> targets, float top, float bottom, float minGap = 16f)
    {
        int n = targets.Length;
        var result = new float[n];
        if (n == 0) return result;

        var order = new int[n];
        var keys = new float[n];
        for (int i = 0; i < n; i++)
        {
            order[i] = i;
            keys[i] = targets[i];
            result[i] = Math.Clamp(targets[i], top, bottom);
        }
        Array.Sort(keys, order);

        // Forward push down
        for (int k = 1; k < n; k++)
        {
            int prev = order[k - 1];
            int curr = order[k];
            if (result[curr] - result[prev] < minGap)
            {
                result[curr] = result[prev] + minGap;
            }
        }

        // Pull back inside bottom bound
        if (result[order[n - 1]] > bottom)
        {
            result[order[n - 1]] = bottom;
            for (int k = n - 2; k >= 0; k--)
            {
                int next = order[k + 1];
                int curr = order[k];
                if (result[next] - result[curr] < minGap)
                {
                    result[curr] = MathF.Max(top, result[next] - minGap);
                }
            }
        }

        return result;
    }
}

/// <summary>
/// Two-period slopegraph comparing start and end values across items with collision-relaxed labels,
/// directional delta tinting, hover isolation, and click pinning.
/// </summary>
public sealed partial class SlopeChart : Component
{
    private const float SideColW = 122f;
    private const float PadTop = 28f;
    private const float PadBottom = 18f;

    private readonly State<string?> _hoveredKey = new((string?)null);
    private readonly State<string?> _activeKey = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public string StartLabel { get; set; } = "Before";
    public string EndLabel { get; set; } = "After";
    public IReadOnlyList<SlopeItem> Items { get; set; } = Array.Empty<SlopeItem>();
    public float Width { get; set; } = 460f;
    public float Height { get; set; } = 260f;
    public Func<double, string>? FormatValue { get; set; }
    public Action<string?, SlopeItem?>? OnActiveChanged { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var items = Items ?? Array.Empty<SlopeItem>();
        float width = MathF.Max(300f, Width);
        float height = MathF.Max(140f, Height);
        string? activeKey = _activeKey.Value;
        string? hoveredKey = _hoveredKey.Value;
        string? focusKey = hoveredKey ?? activeKey;

        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;
        for (int i = 0; i < items.Count; i++)
        {
            if (double.IsFinite(items[i].Start))
            {
                if (items[i].Start < minVal) minVal = items[i].Start;
                if (items[i].Start > maxVal) maxVal = items[i].Start;
            }
            if (double.IsFinite(items[i].End))
            {
                if (items[i].End < minVal) minVal = items[i].End;
                if (items[i].End > maxVal) maxVal = items[i].End;
            }
        }
        if (!double.IsFinite(minVal) || !double.IsFinite(maxVal)) { minVal = 0; maxVal = 100; }
        if (Math.Abs(maxVal - minVal) < 1e-9) { minVal -= 1; maxVal += 1; }

        float leftX = SideColW;
        float rightX = width - SideColW;
        float topY = PadTop;
        float bottomY = height - PadBottom;
        float plotH = MathF.Max(1f, bottomY - topY);

        var startYs = new float[items.Count];
        var endYs = new float[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            startYs[i] = bottomY - (float)((items[i].Start - minVal) / (maxVal - minVal)) * plotH;
            endYs[i] = bottomY - (float)((items[i].End - minVal) / (maxVal - minVal)) * plotH;
        }
        var leftLabelYs = SlopeLabelLayout.Relax(startYs, topY, bottomY, 17f);
        var rightLabelYs = SlopeLabelLayout.Relax(endYs, topY, bottomY, 17f);

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];

        var surface = new PaintSurface((dc, bounds) => DrawSlopes(
            dc, bounds, items, startYs, endYs, leftX, rightX, topY, bottomY, palette, tokens, focusKey))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, items, startYs, endYs, leftX, rightX),
            OnPointerLeave = _ => _hoveredKey.Value = null,
            OnPointerDown = e => ToggleActive(e, items, startYs, endYs, leftX, rightX),
        };

        string Fmt(double v) => FormatValue is not null ? FormatValue(v) : v.ToString("0.#", CultureInfo.CurrentCulture);

        var overlay = new Div { Class = "pointer-events-none absolute inset-0" };
        // Period headers
        overlay.Children.Add(new UIText(StartLabel)
        {
            Class = "absolute text-[11px] font-semibold uppercase tracking-wide text-muted text-right",
            Style = string.Format(CultureInfo.InvariantCulture, "left: 0px; top: 4px; width: {0:0.##}px;", leftX - 8f),
        });
        overlay.Children.Add(new UIText(EndLabel)
        {
            Class = "absolute text-[11px] font-semibold uppercase tracking-wide text-muted",
            Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: 4px; width: {1:0.##}px;", rightX + 8f, SideColW - 8f),
        });

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool focused = string.Equals(item.Key, focusKey, StringComparison.Ordinal);
            bool dimmed = focusKey is not null && !focused;
            string cls = ArcParts.Cn(
                "absolute text-xs truncate transition-opacity",
                focused ? "text-foreground font-semibold" : "text-secondary",
                dimmed ? "opacity-35" : "opacity-100");

            overlay.Children.Add(new UIText($"{item.Label}  {Fmt(item.Start)}")
            {
                Class = cls + " text-right tabular-nums",
                Style = string.Format(CultureInfo.InvariantCulture, "left: 0px; top: {0:0.##}px; width: {1:0.##}px;", leftLabelYs[i] - 8f, leftX - 10f),
            });

            double delta = item.End - item.Start;
            string sign = delta > 0 ? "+" : "";
            overlay.Children.Add(new UIText($"{Fmt(item.End)} ({sign}{Fmt(delta)})")
            {
                Class = cls + " tabular-nums",
                Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: {1:0.##}px; width: {2:0.##}px;", rightX + 10f, rightLabelYs[i] - 8f, SideColW - 10f),
            });
        }

        // Tooltip
        Node? tipContent = null;
        double tipX = width * 0.5;
        double tipY = 8.0;
        if (focusKey is not null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (!string.Equals(items[i].Key, focusKey, StringComparison.Ordinal)) continue;
                var item = items[i];
                double delta = item.End - item.Start;
                var c = ResolveItemColor(item, i, palette, tokens);
                tipY = Math.Clamp((startYs[i] + endYs[i]) * 0.5 - 38.0, 4.0, Math.Max(4.0, height - 44.0));
                tipContent = new Div
                {
                    Class = "flex items-center gap-2 text-xs whitespace-nowrap",
                    Children =
                    [
                        new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                        new UIText(item.Label) { Class = "font-semibold text-foreground" },
                        new UIText($"{Fmt(item.Start)} → {Fmt(item.End)} ({(delta >= 0 ? "+" : "")}{Fmt(delta)})")
                        {
                            Class = "text-secondary tabular-nums",
                        },
                    ],
                };
                break;
            }
        }

        var children = new NodeList(2);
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
                overlay,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        return ArcParts.Style(
            new Div { Children = children },
            "arc-slope-chart",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static Color ResolveItemColor(SlopeItem item, int index, Color[] palette, ArcDesignTokens tokens)
    {
        if (item.Color.HasValue) return item.Color.Value;
        if (item.End > item.Start) return tokens.Success;
        if (item.End < item.Start) return tokens.Danger;
        return palette[index % palette.Length];
    }

    private int HitSlope(PointerEvent e, IReadOnlyList<SlopeItem> items, float[] startYs, float[] endYs, float leftX, float rightX)
    {
        if (items.Count == 0 || _surfaceRef.Current is not { } el) return -1;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float mx = e.Position.X - rect.Left;
        float my = e.Position.Y - rect.Top;

        float t = Math.Clamp((mx - leftX) / MathF.Max(1f, rightX - leftX), 0f, 1f);
        int best = -1;
        float bestDist = 18f;
        for (int i = 0; i < items.Count; i++)
        {
            float ly = startYs[i] + (endYs[i] - startYs[i]) * t;
            float d = MathF.Abs(my - ly);
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }

    private void UpdateHover(PointerEvent e, IReadOnlyList<SlopeItem> items, float[] startYs, float[] endYs, float leftX, float rightX)
    {
        int idx = HitSlope(e, items, startYs, endYs, leftX, rightX);
        _hoveredKey.Value = idx >= 0 ? items[idx].Key : null;
    }

    private void ToggleActive(PointerEvent e, IReadOnlyList<SlopeItem> items, float[] startYs, float[] endYs, float leftX, float rightX)
    {
        int idx = HitSlope(e, items, startYs, endYs, leftX, rightX);
        if (idx < 0)
        {
            _activeKey.Value = null;
            OnActiveChanged?.Invoke(null, null);
            return;
        }
        var target = items[idx];
        bool same = string.Equals(_activeKey.Peek(), target.Key, StringComparison.Ordinal);
        _activeKey.Value = same ? null : target.Key;
        OnActiveChanged?.Invoke(same ? null : target.Key, same ? null : target);
    }

    private static void DrawSlopes(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<SlopeItem> items,
        float[] startYs,
        float[] endYs,
        float leftX,
        float rightX,
        float topY,
        float bottomY,
        Color[] palette,
        ArcDesignTokens tokens,
        string? focusKey)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float lx = bounds.Left + leftX;
        float rx = bounds.Left + rightX;
        var axisStroke = new Stroke(1f);
        dc.DrawLine(new Point(lx, bounds.Top + topY), new Point(lx, bounds.Top + bottomY), tokens.Border, axisStroke);
        dc.DrawLine(new Point(rx, bounds.Top + topY), new Point(rx, bounds.Top + bottomY), tokens.Border, axisStroke);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool focused = focusKey is not null && string.Equals(item.Key, focusKey, StringComparison.Ordinal);
            bool dimmed = focusKey is not null && !focused;
            Color c = ResolveItemColor(item, i, palette, tokens);
            Color drawColor = dimmed ? ArcColor.WithOpacity(c, 0.25) : c;
            float strokeW = focused ? 3f : 2f;

            var p0 = new Point(lx, bounds.Top + startYs[i]);
            var p1 = new Point(rx, bounds.Top + endYs[i]);
            dc.DrawLine(p0, p1, drawColor, new Stroke(strokeW, StrokeCap.Round, StrokeJoin.Round));

            float r = focused ? 5f : 3.5f;
            dc.FillCircle(p0, r + 1.5f, tokens.Surface);
            dc.FillCircle(p0, r, drawColor);
            dc.FillCircle(p1, r + 1.5f, tokens.Surface);
            dc.FillCircle(p1, r, drawColor);
        }
    }
}
