using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>One category of a <see cref="WaffleChart"/> drawn as countable proportion cells.</summary>
public sealed record WaffleCategory(string Key, string Label, double Value, Color? Color = null);

/// <summary>Largest-remainder (Hamilton) integer cell allocator for <see cref="WaffleChart"/>.</summary>
public static class WaffleAllocator
{
    /// <summary>
    /// Allocates <paramref name="totalCells"/> discrete cells across <paramref name="values"/> so the sum equals
    /// <paramref name="totalCells"/> (when total value &gt; 0) while minimizing rounding error.
    /// </summary>
    public static int[] Allocate(IReadOnlyList<double> values, int totalCells)
    {
        int n = values.Count;
        var counts = new int[n];
        if (n == 0 || totalCells <= 0) return counts;

        double total = 0;
        for (int i = 0; i < n; i++)
        {
            if (double.IsFinite(values[i]) && values[i] > 0) total += values[i];
        }
        if (total <= 0) return counts;

        var remainders = new (int Index, double Rem)[n];
        int assigned = 0;
        for (int i = 0; i < n; i++)
        {
            double v = double.IsFinite(values[i]) && values[i] > 0 ? values[i] : 0;
            double exact = v / total * totalCells;
            int floor = (int)Math.Floor(exact);
            counts[i] = floor;
            assigned += floor;
            remainders[i] = (i, exact - floor);
        }

        Array.Sort(remainders, (a, b) =>
        {
            int cmp = b.Rem.CompareTo(a.Rem);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });

        int leftover = totalCells - assigned;
        for (int i = 0; i < leftover && i < n; i++)
        {
            counts[remainders[i].Index]++;
        }

        return counts;
    }
}

/// <summary>
/// Proportional unit-grid waffle chart (default 10×10 = 100 cells) using largest-remainder allocation,
/// interactive hover highlight, clickable legend isolation, and live percentage readouts.
/// </summary>
public sealed partial class WaffleChart : Component
{
    private readonly State<string?> _hoveredKey = new((string?)null);
    private readonly State<string?> _activeKey = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<WaffleCategory> Categories { get; set; } = Array.Empty<WaffleCategory>();
    public int Columns { get; set; } = 10;
    public int Rows { get; set; } = 10;
    public float CellSize { get; set; } = 18f;
    public float CellGap { get; set; } = 4f;
    public bool ShowLegend { get; set; } = true;
    public Func<double, string>? FormatValue { get; set; }
    public Action<string?, WaffleCategory?>? OnActiveChanged { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var categories = Categories ?? Array.Empty<WaffleCategory>();
        int cols = Math.Clamp(Columns, 2, 30);
        int rows = Math.Clamp(Rows, 2, 30);
        int totalCells = cols * rows;
        float cell = Math.Clamp(CellSize, 8f, 36f);
        float gap = Math.Clamp(CellGap, 1f, 10f);
        float step = cell + gap;

        var rawValues = new double[categories.Count];
        double totalValue = 0;
        for (int i = 0; i < categories.Count; i++)
        {
            double v = double.IsFinite(categories[i].Value) && categories[i].Value > 0 ? categories[i].Value : 0;
            rawValues[i] = v;
            totalValue += v;
        }
        int[] cellCounts = WaffleAllocator.Allocate(rawValues, totalCells);

        // Map each cell index (0..totalCells-1, filling bottom-to-top left-to-right) to category index
        var cellOwner = new int[totalCells];
        Array.Fill(cellOwner, -1);
        int cursor = 0;
        for (int ci = 0; ci < cellCounts.Length; ci++)
        {
            for (int k = 0; k < cellCounts[ci] && cursor < totalCells; k++)
            {
                cellOwner[cursor++] = ci;
            }
        }

        string? hoveredKey = _hoveredKey.Value;
        string? activeKey = _activeKey.Value;
        string? focusKey = hoveredKey ?? activeKey;

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4, tokens.Accent, tokens.Success];
        float gridW = cols * step - gap;
        float gridH = rows * step - gap;

        var surface = new PaintSurface((dc, bounds) => DrawWaffle(
            dc, bounds, categories, cellOwner, cols, rows, cell, gap, palette, tokens, focusKey))
        {
            Ref = _surfaceRef,
            Width = gridW,
            Height = gridH,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", gridW, gridH),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, categories, cellOwner, cols, rows, cell, gap),
            OnPointerLeave = _ => _hoveredKey.Value = null,
            OnPointerDown = e => ToggleAt(e, categories, cellOwner, cols, rows, cell, gap),
        };

        string Fmt(double v) => FormatValue is not null ? FormatValue(v) : v.ToString("N0", CultureInfo.CurrentCulture);

        Node? tipContent = null;
        if (focusKey is not null)
        {
            for (int i = 0; i < categories.Count; i++)
            {
                if (!string.Equals(categories[i].Key, focusKey, StringComparison.Ordinal)) continue;
                var cat = categories[i];
                double pct = totalValue > 0 ? rawValues[i] / totalValue * 100.0 : 0;
                var c = cat.Color ?? palette[i % palette.Length];
                tipContent = new Div
                {
                    Class = "flex items-center gap-2 text-xs whitespace-nowrap",
                    Children =
                    [
                        new Div { Class = "size-2.5 rounded-[3px] shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                        new UIText(cat.Label) { Class = "font-semibold text-foreground" },
                        new UIText($"{pct:0.#}% ({cellCounts[i]}/{totalCells} · {Fmt(rawValues[i])})")
                        {
                            Class = "text-secondary tabular-nums",
                        },
                    ],
                };
                break;
            }
        }

        var children = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-3" };
            if (!string.IsNullOrEmpty(Title)) header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            if (!string.IsNullOrEmpty(Description)) header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            children.Add(header);
        }

        var mainRow = new Div { Class = "flex flex-wrap items-start gap-5" };
        mainRow.Children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", gridW, gridH),
            Children =
            [
                surface,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = gridW * 0.5,
                    TargetY = 6.0,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        if (ShowLegend && categories.Count > 0)
        {
            var legend = new Div { Class = "flex flex-col gap-1.5 min-w-[148px]" };
            for (int i = 0; i < categories.Count; i++)
            {
                var cat = categories[i];
                string key = cat.Key;
                bool isFocused = string.Equals(key, focusKey, StringComparison.Ordinal);
                bool dimmed = focusKey is not null && !isFocused;
                double pct = totalValue > 0 ? rawValues[i] / totalValue * 100.0 : 0;
                var c = cat.Color ?? palette[i % palette.Length];

                var rowBtn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "flex items-center justify-between gap-3 rounded-control border px-2.5 py-1.5 text-xs transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isFocused
                            ? "border-border-strong bg-surface-muted text-foreground"
                            : "border-transparent hover:bg-surface-muted/60 text-secondary",
                        dimmed ? "opacity-45" : "opacity-100"),
                    OnClick = _ => ToggleCategory(key, cat),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                new Div { Class = "size-2.5 rounded-[3px] shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                                new UIText(cat.Label) { Class = "truncate font-medium" },
                            ],
                        },
                        new UIText($"{pct:0.#}%") { Class = "font-semibold tabular-nums text-foreground" },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["aria-pressed"] = string.Equals(key, activeKey, StringComparison.Ordinal) ? "true" : "false";
                legend.Children.Add(rowBtn);
            }
            mainRow.Children.Add(legend);
        }

        children.Add(mainRow);

        return ArcParts.Style(
            new Div { Children = children },
            "arc-waffle-chart",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void ToggleCategory(string key, WaffleCategory cat)
    {
        bool same = string.Equals(_activeKey.Peek(), key, StringComparison.Ordinal);
        _activeKey.Value = same ? null : key;
        OnActiveChanged?.Invoke(same ? null : key, same ? null : cat);
    }

    private int HitCategory(PointerEvent e, int[] cellOwner, int cols, int rows, float cell, float gap)
    {
        if (_surfaceRef.Current is not { } el) return -1;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float lx = e.Position.X - rect.Left;
        float ly = e.Position.Y - rect.Top;
        if (lx < 0 || ly < 0) return -1;
        float step = cell + gap;
        int col = (int)(lx / step);
        int visualRow = (int)(ly / step);
        if (col < 0 || col >= cols || visualRow < 0 || visualRow >= rows) return -1;
        if (lx - col * step > cell || ly - visualRow * step > cell) return -1;
        int logicalRow = (rows - 1) - visualRow;
        int idx = logicalRow * cols + col;
        return idx >= 0 && idx < cellOwner.Length ? cellOwner[idx] : -1;
    }

    private void UpdateHover(PointerEvent e, IReadOnlyList<WaffleCategory> categories, int[] cellOwner, int cols, int rows, float cell, float gap)
    {
        int ci = HitCategory(e, cellOwner, cols, rows, cell, gap);
        _hoveredKey.Value = ci >= 0 && ci < categories.Count ? categories[ci].Key : null;
    }

    private void ToggleAt(PointerEvent e, IReadOnlyList<WaffleCategory> categories, int[] cellOwner, int cols, int rows, float cell, float gap)
    {
        int ci = HitCategory(e, cellOwner, cols, rows, cell, gap);
        if (ci < 0 || ci >= categories.Count)
        {
            _activeKey.Value = null;
            OnActiveChanged?.Invoke(null, null);
            return;
        }
        ToggleCategory(categories[ci].Key, categories[ci]);
    }

    private static void DrawWaffle(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<WaffleCategory> categories,
        int[] cellOwner,
        int cols,
        int rows,
        float cell,
        float gap,
        Color[] palette,
        ArcDesignTokens tokens,
        string? focusKey)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float step = cell + gap;
        float radius = MathF.Min(4.5f, cell * 0.25f);

        for (int logicalRow = 0; logicalRow < rows; logicalRow++)
        {
            int visualRow = (rows - 1) - logicalRow;
            for (int col = 0; col < cols; col++)
            {
                int idx = logicalRow * cols + col;
                int owner = cellOwner[idx];
                float x = bounds.Left + col * step;
                float y = bounds.Top + visualRow * step;

                Color fill;
                if (owner < 0 || owner >= categories.Count)
                {
                    fill = tokens.SurfaceMuted;
                }
                else
                {
                    var cat = categories[owner];
                    Color baseC = cat.Color ?? palette[owner % palette.Length];
                    bool isFocused = focusKey is not null && string.Equals(cat.Key, focusKey, StringComparison.Ordinal);
                    bool dimmed = focusKey is not null && !isFocused;
                    fill = dimmed ? ArcColor.WithOpacity(baseC, 0.22) : baseC;
                }

                dc.FillRoundRect(new RoundRect(new Rect(x, y, cell, cell), radius), fill);
            }
        }
    }
}
