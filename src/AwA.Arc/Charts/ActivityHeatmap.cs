using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>One calendar day datum for <see cref="ActivityHeatmap"/>.</summary>
public sealed record ActivityDay(DateOnly Date, double Count);

/// <summary>Selection payload emitted by <see cref="ActivityHeatmap.OnDateSelected"/>.</summary>
public sealed record ActivityHeatmapSelection(DateOnly Date, double Count, int Level);

/// <summary>Resolved calendar grid and quantile thresholds for <see cref="ActivityHeatmap"/>.</summary>
public sealed class ActivityHeatmapModel
{
    public DateOnly Start { get; private set; }
    public int Length { get; private set; }
    public int Lead { get; private set; }
    public int Weeks { get; private set; }
    public double Total { get; private set; }
    public double[] Counts { get; private set; } = Array.Empty<double>();
    public int[] Levels { get; private set; } = Array.Empty<int>();
    public double[] Thresholds { get; private set; } = [1, 2, 3];
    public IReadOnlyList<(int Month, int Column, string Label)> Months => _months;
    public int[] PerLevel { get; } = new int[5];

    private readonly List<(int Month, int Column, string Label)> _months = new();

    public static ActivityHeatmapModel Build(
        IReadOnlyList<ActivityDay>? days,
        DayOfWeek firstDay = DayOfWeek.Monday,
        IReadOnlyList<double>? thresholds = null,
        CultureInfo? culture = null)
    {
        var model = new ActivityHeatmapModel();
        var ci = culture ?? CultureInfo.InvariantCulture;

        if (days is null || days.Count == 0)
        {
            model.Start = new DateOnly(2025, 1, 1);
            model.Length = 0;
            model.Counts = Array.Empty<double>();
            model.Levels = Array.Empty<int>();
            model.Weeks = 1;
            return model;
        }

        DateOnly min = days[0].Date;
        DateOnly max = days[0].Date;
        for (int i = 1; i < days.Count; i++)
        {
            var d = days[i].Date;
            if (d < min) min = d;
            if (d > max) max = d;
        }

        model.Start = min;
        model.Length = max.DayNumber - min.DayNumber + 1;
        model.Counts = new double[model.Length];
        for (int i = 0; i < days.Count; i++)
        {
            var day = days[i];
            int idx = day.Date.DayNumber - min.DayNumber;
            if (idx >= 0 && idx < model.Length && double.IsFinite(day.Count) && day.Count > 0)
            {
                model.Counts[idx] += day.Count;
            }
        }

        double busiest = 0;
        double total = 0;
        for (int i = 0; i < model.Length; i++)
        {
            double c = model.Counts[i];
            total += c;
            if (c > busiest) busiest = c;
        }
        model.Total = total;

        model.Thresholds = thresholds is { Count: >= 3 }
            ? [thresholds[0], thresholds[1], thresholds[2]]
            : [
                Math.Max(1, Math.Ceiling(busiest * 0.25)),
                Math.Max(2, Math.Ceiling(busiest * 0.50)),
                Math.Max(3, Math.Ceiling(busiest * 0.75)),
            ];

        model.Levels = new int[model.Length];
        for (int i = 0; i < model.Length; i++)
        {
            double c = model.Counts[i];
            int level = c <= 0 ? 0
                : c <= model.Thresholds[0] ? 1
                : c <= model.Thresholds[1] ? 2
                : c <= model.Thresholds[2] ? 3
                : 4;
            model.Levels[i] = level;
            model.PerLevel[level]++;
        }

        model.Lead = ((int)min.DayOfWeek - (int)firstDay + 7) % 7;
        model.Weeks = Math.Max(1, (int)Math.Ceiling((model.Lead + model.Length) / 7.0));

        for (int i = 0; i < model.Length; i++)
        {
            var date = min.AddDays(i);
            if (i == 0 || date.Day == 1)
            {
                model._months.Add((date.Year * 12 + date.Month - 1, (model.Lead + i) / 7,
                    ci.DateTimeFormat.GetAbbreviatedMonthName(date.Month)));
            }
        }
        if (model._months.Count > 1 && model._months[1].Column - model._months[0].Column < 3)
        {
            model._months.RemoveAt(0);
        }

        return model;
    }

    public DateOnly DateAt(int index) => Start.AddDays(index);

    public int IndexAt(int column, int row)
    {
        if (column < 0 || column >= Weeks || row < 0 || row >= 7) return -1;
        int idx = column * 7 + row - Lead;
        return idx >= 0 && idx < Length ? idx : -1;
    }

    public (int Column, int Row) PositionOf(int index) => ((index + Lead) / 7, (index + Lead) % 7);
}

/// <summary>
/// Calendar activity heatmap (GitHub-style 7-row contribution matrix) with 5 theme-derived intensity levels,
/// month &amp; weekday headers, interactive level filtering in the legend, hover tooltip, and day selection.
/// </summary>
public sealed partial class ActivityHeatmap : Component
{
    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<DateOnly?> _selectedDate = new((DateOnly?)null);
    private readonly State<int?> _activeLevel = new((int?)null);
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<ActivityDay> Days { get; set; } = Array.Empty<ActivityDay>();
    public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Monday;
    public IReadOnlyList<double>? Thresholds { get; set; }
    public float CellSize { get; set; } = 12f;
    public float CellGap { get; set; } = 3f;
    public bool ShowMonths { get; set; } = true;
    public bool ShowWeekdays { get; set; } = true;
    public bool ShowLegend { get; set; } = true;
    public Color? AccentColor { get; set; }
    public Func<DateOnly, double, string>? FormatTooltip { get; set; }
    public Action<ActivityHeatmapSelection>? OnDateSelected { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var model = ActivityHeatmapModel.Build(Days, FirstDayOfWeek, Thresholds, CultureInfo.CurrentCulture);
        float cell = Math.Clamp(CellSize, 6f, 28f);
        float gap = Math.Clamp(CellGap, 1f, 8f);
        float step = cell + gap;

        int hovered = _hoveredIndex.Value;
        if (hovered >= model.Length) hovered = -1;
        int? filterLevel = _activeLevel.Value;
        DateOnly? selectedDate = _selectedDate.Value;
        int selectedIndex = selectedDate.HasValue && model.Length > 0
            ? selectedDate.Value.DayNumber - model.Start.DayNumber
            : -1;
        if (selectedIndex < 0 || selectedIndex >= model.Length) selectedIndex = -1;

        Color baseAccent = AccentColor ?? tokens.Series1;
        Color[] levelColors = BuildLevelColors(tokens, baseAccent);

        float gridW = MathF.Max(cell, model.Weeks * step - gap);
        float gridH = MathF.Max(cell, 7 * step - gap);

        var surface = new PaintSurface((dc, bounds) => DrawGrid(
            dc, bounds, model, levelColors, tokens.BorderStrong, tokens.Accent,
            cell, gap, hovered, selectedIndex, filterLevel))
        {
            Ref = _surfaceRef,
            Width = gridW,
            Height = gridH,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", gridW, gridH),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, model, cell, gap),
            OnPointerLeave = _ => _hoveredIndex.Value = -1,
            OnPointerDown = e => SelectAt(e, model, cell, gap),
        };

        double tipX = gridW * 0.5;
        double tipY = 0;
        Node? tipContent = null;
        if (hovered >= 0 && hovered < model.Length)
        {
            var (col, row) = model.PositionOf(hovered);
            var date = model.DateAt(hovered);
            double count = model.Counts[hovered];
            int level = model.Levels[hovered];
            tipX = Math.Clamp(col * step + cell * 0.5f, 64.0, Math.Max(64.0, gridW - 64.0));
            tipY = Math.Max(0.0, row * step - 34.0);

            string summary = FormatTooltip is not null
                ? FormatTooltip(date, count)
                : string.Format(CultureInfo.CurrentCulture, "{0:N0} activities on {1:MMM d, yyyy}", count, date);

            tipContent = new Div
            {
                Class = "flex items-center gap-2 text-xs whitespace-nowrap",
                Children =
                [
                    new Div
                    {
                        Class = "size-2.5 rounded-[3px] shrink-0",
                        Style = "background-color: " + Oklch.ToCssHex(levelColors[level]) + ";",
                    },
                    new UIText(summary) { Class = "text-foreground font-medium tabular-nums" },
                ],
            };
        }

        var children = new NodeList(4);

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex items-baseline justify-between gap-4 mb-3" };
            var titleBlock = new Div { Class = "flex flex-col gap-0.5" };
            if (!string.IsNullOrEmpty(Title))
            {
                titleBlock.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                titleBlock.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            }
            header.Children.Add(titleBlock);
            header.Children.Add(new UIText(string.Format(CultureInfo.CurrentCulture, "{0:N0} total", model.Total))
            {
                Class = "text-xs font-medium text-secondary tabular-nums",
            });
            children.Add(header);
        }

        float weekdayWidth = ShowWeekdays ? 28f : 0f;

        if (ShowMonths && model.Months.Count > 0)
        {
            var monthRow = new Div
            {
                Class = "relative h-4 mb-1 select-none",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; margin-left: {1:0.##}px;", gridW, weekdayWidth),
            };
            for (int i = 0; i < model.Months.Count; i++)
            {
                var (_, col, label) = model.Months[i];
                monthRow.Children.Add(new UIText(label)
                {
                    Class = "absolute top-0 text-[11px] text-muted leading-none",
                    Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px;", col * step),
                });
            }
            children.Add(monthRow);
        }

        var bodyRow = new Div { Class = "flex items-start" };
        if (ShowWeekdays)
        {
            var weekdayCol = new Div
            {
                Class = "relative shrink-0 select-none",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", weekdayWidth, gridH),
            };
            var ci = CultureInfo.CurrentCulture;
            for (int r = 0; r < 7; r++)
            {
                if (r is not (0 or 2 or 4)) continue;
                var dow = (DayOfWeek)(((int)FirstDayOfWeek + r) % 7);
                string abbr = ci.DateTimeFormat.GetAbbreviatedDayName(dow);
                if (abbr.Length > 3) abbr = abbr[..3];
                weekdayCol.Children.Add(new UIText(abbr)
                {
                    Class = "absolute left-0 text-[10px] text-muted leading-none",
                    Style = string.Format(CultureInfo.InvariantCulture, "top: {0:0.##}px;", r * step + MathF.Max(0f, (cell - 10f) * 0.5f)),
                });
            }
            bodyRow.Children.Add(weekdayCol);
        }

        var plotWrapper = new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", gridW, gridH),
            Children =
            [
                surface,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                    Class = "px-2.5 py-1.5",
                },
            ],
        };
        bodyRow.Children.Add(plotWrapper);
        children.Add(bodyRow);

        if (ShowLegend)
        {
            var legend = new Div { Class = "flex items-center justify-between gap-4 mt-3 pt-2 border-t border-border-subtle" };
            string rangeText = selectedIndex >= 0
                ? string.Format(CultureInfo.CurrentCulture, "Selected: {0:MMM d, yyyy} ({1:N0})", model.DateAt(selectedIndex), model.Counts[selectedIndex])
                : filterLevel.HasValue
                    ? string.Format(CultureInfo.CurrentCulture, "Level {0}: {1:N0} days", filterLevel.Value, model.PerLevel[filterLevel.Value])
                    : string.Format(CultureInfo.CurrentCulture, "{0:N0} days", model.Length);
            legend.Children.Add(new UIText(rangeText) { Class = "text-xs text-muted tabular-nums" });

            var swatches = new Div { Class = "flex items-center gap-1.5" };
            swatches.Children.Add(new UIText("Less") { Class = "text-[11px] text-muted mr-0.5" });
            for (int lvl = 0; lvl < 5; lvl++)
            {
                int captured = lvl;
                bool active = filterLevel == lvl;
                var btn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "rounded-[3px] border transition-transform cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        active ? "border-foreground scale-115" : "border-border-subtle hover:scale-110"),
                    Style = string.Format(
                        CultureInfo.InvariantCulture,
                        "width: {0:0.##}px; height: {0:0.##}px; background-color: {1};",
                        MathF.Max(10f, cell),
                        Oklch.ToCssHex(levelColors[lvl])),
                    OnClick = _ => _activeLevel.Value = _activeLevel.Peek() == captured ? null : captured,
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-label"] = $"Level {lvl}";
                btn.Attributes["aria-pressed"] = active ? "true" : "false";
                swatches.Children.Add(btn);
            }
            swatches.Children.Add(new UIText("More") { Class = "text-[11px] text-muted ml-0.5" });
            legend.Children.Add(swatches);
            children.Add(legend);
        }

        return ArcParts.Style(
            new Div { Children = children },
            "arc-activity-heatmap",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static Color[] BuildLevelColors(ArcDesignTokens tokens, Color accent)
    {
        var empty = tokens.SurfaceMuted;
        return
        [
            empty,
            ArcColor.LerpOklab(empty, accent, 0.28),
            ArcColor.LerpOklab(empty, accent, 0.52),
            ArcColor.LerpOklab(empty, accent, 0.76),
            accent,
        ];
    }

    private int HitTest(PointerEvent e, ActivityHeatmapModel model, float cell, float gap)
    {
        if (model.Length <= 0 || _surfaceRef.Current is not { } el) return -1;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float lx = e.Position.X - rect.Left;
        float ly = e.Position.Y - rect.Top;
        if (lx < 0 || ly < 0) return -1;
        float step = cell + gap;
        int col = (int)(lx / step);
        int row = (int)(ly / step);
        if (lx - col * step > cell || ly - row * step > cell) return -1;
        return model.IndexAt(col, row);
    }

    private void UpdateHover(PointerEvent e, ActivityHeatmapModel model, float cell, float gap)
    {
        _hoveredIndex.Value = HitTest(e, model, cell, gap);
    }

    private void SelectAt(PointerEvent e, ActivityHeatmapModel model, float cell, float gap)
    {
        int idx = HitTest(e, model, cell, gap);
        if (idx < 0 || idx >= model.Length) return;
        var date = model.DateAt(idx);
        _selectedDate.Value = date;
        OnDateSelected?.Invoke(new ActivityHeatmapSelection(date, model.Counts[idx], model.Levels[idx]));
    }

    private static void DrawGrid(
        DrawingContext dc,
        Rect bounds,
        ActivityHeatmapModel model,
        Color[] levelColors,
        Color hoverStroke,
        Color selectedStroke,
        float cell,
        float gap,
        int hovered,
        int selected,
        int? filterLevel)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || model.Length <= 0) return;

        float step = cell + gap;
        float radius = MathF.Min(3f, cell * 0.25f);
        var hoverPen = new Stroke(1.5f);
        var selectPen = new Stroke(2f);

        for (int i = 0; i < model.Length; i++)
        {
            var (col, row) = model.PositionOf(i);
            float x = bounds.Left + col * step;
            float y = bounds.Top + row * step;
            int lvl = model.Levels[i];
            Color fill = levelColors[lvl];
            if (filterLevel.HasValue && lvl != filterLevel.Value)
            {
                fill = ArcColor.WithOpacity(fill, 0.22);
            }

            var rr = new RoundRect(new Rect(x, y, cell, cell), radius);
            dc.FillRoundRect(rr, fill);

            if (i == selected)
            {
                dc.StrokeRoundRect(rr, selectedStroke, selectPen);
            }
            else if (i == hovered)
            {
                dc.StrokeRoundRect(rr, hoverStroke, hoverPen);
            }
        }
    }
}
