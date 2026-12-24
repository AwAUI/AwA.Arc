using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Single panel series rendered inside <see cref="SmallMultiples"/>.</summary>
public sealed record SmallMultipleGroup(string Name, string Subtitle, IReadOnlyList<double> Values, string UnitPrefix = "$", string UnitSuffix = "K");

/// <summary>
/// Grid of small synchronized line chart panels with a shared crosshair index scrubber,
/// Y-axis mode switch (Independent vs Shared scale), sort control (Value / Growth / Name),
/// and a Fade flat groups toggle.
/// </summary>
public sealed partial class SmallMultiples : Component
{
    private static readonly SegmentedOption[] ScaleOptions =
    [
        new("shared", "Shared Y"),
        new("independent", "Independent Y"),
    ];

    private static readonly SegmentedOption[] SortOptions =
    [
        new("value", "Value"),
        new("growth", "Growth"),
        new("name", "Name"),
    ];

    private static readonly string[] MonthLabels = ["Aug", "Sep", "Oct", "Nov", "Dec", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"];

    private readonly State<string> _scaleMode = new("shared");
    private readonly State<string> _sortBy = new("value");
    private readonly State<bool> _fadeFlat = new(false);
    private readonly State<int> _cursor = new(11);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Regional MRR small multiples";
    public string Subtitle { get; set; } = "Compare growth trajectories side-by-side with a single synchronized crosshair across every panel.";
    public IReadOnlyList<SmallMultipleGroup> Groups { get; set; } = DefaultGroups;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var groups = Groups ?? Array.Empty<SmallMultipleGroup>();
        if (groups.Count == 0)
        {
            return BlockParts.Shell("arc-block-small-multiples", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        string scaleMode = _scaleMode.Value;
        string sortBy = _sortBy.Value;
        bool fadeFlat = _fadeFlat.Value;
        int maxPoints = groups.Max(g => g.Values.Count);
        int cursor = Math.Clamp(_cursor.Value, 0, Math.Max(0, maxPoints - 1));

        double globalMin = groups.SelectMany(g => g.Values).Min();
        double globalMax = groups.SelectMany(g => g.Values).Max();
        if (Math.Abs(globalMax - globalMin) < 1e-6) globalMax = globalMin + 1;

        var sorted = sortBy switch
        {
            "name" => groups.OrderBy(g => g.Name, StringComparer.Ordinal).ToArray(),
            "growth" => groups.OrderByDescending(ComputeGrowthPct).ToArray(),
            _ => groups.OrderByDescending(g => g.Values.Count > 0 ? g.Values[^1] : 0).ToArray(),
        };

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Options = ScaleOptions,
                    Value = scaleMode,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _scaleMode.Value = v;
                        _announcement.Value = "Switched Y-axis scale to " + v;
                    },
                },
                new SegmentedControl
                {
                    Options = SortOptions,
                    Value = sortBy,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _sortBy.Value = v;
                        _announcement.Value = "Sorted panels by " + v;
                    },
                },
            ],
        };

        var panels = new NodeList(sorted.Length);
        for (int i = 0; i < sorted.Length; i++)
        {
            var g = sorted[i];
            double growth = ComputeGrowthPct(g);
            bool isFlat = Math.Abs(growth) < 8.0;
            bool faded = fadeFlat && isFlat;
            double curVal = cursor < g.Values.Count ? g.Values[cursor] : (g.Values.Count > 0 ? g.Values[^1] : 0);

            double yMin = scaleMode == "shared" ? globalMin * 0.85 : g.Values.Min() * 0.9;
            double yMax = scaleMode == "shared" ? globalMax * 1.06 : g.Values.Max() * 1.06;
            if (Math.Abs(yMax - yMin) < 1e-6) yMax = yMin + 1;

            Color stroke = growth >= 15 ? tokens.Success : (growth < 0 ? tokens.Danger : tokens.Series1);
            Color gridCol = tokens.BorderSubtle;
            Color cursorCol = tokens.Foreground;
            Color surfaceCol = tokens.Surface;
            var valsSnap = g.Values;

            var miniPlot = new DrawingSurface(ctx =>
            {
                var dc = ctx.DrawingContext;
                var bounds = ctx.ContentBox;
                if (valsSnap.Count < 2 || bounds.Width <= 4f || bounds.Height <= 4f) return;
                float padX = 8f, padY = 8f;
                float pw = MathF.Max(1f, bounds.Width - padX * 2f);
                float ph = MathF.Max(1f, bounds.Height - padY * 2f);
                float left = bounds.Left + padX;
                float top = bounds.Top + padY;
                float bottom = top + ph;

                float MapX(int k) => left + pw * (k / (float)Math.Max(1, valsSnap.Count - 1));
                float MapY(double v) => bottom - (float)((v - yMin) / (yMax - yMin)) * ph;

                dc.DrawLine(new Point(left, top + ph * 0.5f), new Point(left + pw, top + ph * 0.5f), gridCol, new Stroke(1f));

                var pb = new PathBuilder();
                pb.MoveTo(MapX(0), bottom);
                for (int k = 0; k < valsSnap.Count; k++) pb.LineTo(MapX(k), MapY(valsSnap[k]));
                pb.LineTo(MapX(valsSnap.Count - 1), bottom);
                pb.Close();
                dc.FillPath(pb.ToPathShared(), ArcColor.WithOpacity(stroke, 0.14));

                pb.Clear();
                pb.MoveTo(MapX(0), MapY(valsSnap[0]));
                for (int k = 1; k < valsSnap.Count; k++) pb.LineTo(MapX(k), MapY(valsSnap[k]));
                dc.StrokePath(pb.ToPathShared(), stroke, new Stroke(2f, StrokeCap.Round, StrokeJoin.Round));

                int ci = Math.Clamp(cursor, 0, valsSnap.Count - 1);
                float cx = MapX(ci);
                float cy = MapY(valsSnap[ci]);
                dc.DrawLine(new Point(cx, top), new Point(cx, bottom), ArcColor.WithOpacity(cursorCol, 0.55), new Stroke(1.2f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [3f, 2f], dashOffset: 0f));
                dc.FillCircle(new Point(cx, cy), 4f, stroke);
                dc.FillCircle(new Point(cx, cy), 1.6f, surfaceCol);
            })
            {
                Key = "plot-" + g.Name,
                Width = 220f,
                Height = 92f,
                PaintVersion = HashCode.Combine(g.Name, sortBy, cursor, scaleMode, g.Values.Count, yMin, yMax),
                ClipToBounds = true,
                Style = "width: 100%; height: 92px;",
                Class = "block select-none",
            };

            panels.Add(new Div
            {
                Key = g.Name,
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                    faded ? "opacity-40" : "opacity-100"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(g.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(g.Subtitle) { Class = "text-[11px] text-muted truncate" },
                                ],
                            },
                            new Badge
                            {
                                Key = "badge-" + g.Name,
                                Variant = growth >= 15 ? BadgeVariant.Success : (growth < 0 ? BadgeVariant.Danger : BadgeVariant.Default),
                                Children = [new UIText(BlockParts.FormatSignedPercent(growth))],
                            },
                        ],
                    },
                    miniPlot,
                    new Div
                    {
                        Class = "flex items-center justify-between text-[11px] tabular-nums",
                        Children =
                        [
                            new UIText(cursor < MonthLabels.Length ? MonthLabels[cursor] : ("M" + (cursor + 1).ToString(CultureInfo.InvariantCulture))) { Class = "text-muted" },
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0}{1:0.#}{2}", g.UnitPrefix, curVal, g.UnitSuffix)) { Class = "font-semibold text-foreground" },
                        ],
                    },
                ],
            });
        }

        string activeLabel = cursor < MonthLabels.Length ? MonthLabels[cursor] : ("M" + (cursor + 1).ToString(CultureInfo.InvariantCulture));
        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-3 flex-wrap rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3 flex-1 min-w-[200px]",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("Crosshair: " + activeLabel)] },
                        new Div
                        {
                            Class = "flex-1",
                            Children =
                            [
                                new Slider
                                {
                                    Min = 0,
                                    Max = Math.Max(0, maxPoints - 1),
                                    Step = 1,
                                    Value = cursor,
                                    ValueChanged = v => _cursor.Value = Math.Clamp((int)Math.Round(v), 0, Math.Max(0, maxPoints - 1)),
                                },
                            ],
                        },
                    ],
                },
                new Switch
                {
                    Checked = fadeFlat,
                    Label = "Fade flat groups (< 8%)",
                    OnCheckedChange = v => _fadeFlat.Value = v,
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-small-multiples",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, controls, ArcIcons.LayoutGrid),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        toolbar,
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3", Children = panels },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static double ComputeGrowthPct(SmallMultipleGroup g)
    {
        if (g.Values.Count < 2 || Math.Abs(g.Values[0]) < 1e-6) return 0;
        return ((g.Values[^1] - g.Values[0]) / g.Values[0]) * 100.0;
    }

    private static readonly SmallMultipleGroup[] DefaultGroups =
    [
        new("North America", "Enterprise & Mid-market", [122, 128, 134, 141, 149, 154, 161, 168, 174, 181, 189, 198]),
        new("DACH & Nordics", "Fastest expansion", [46, 51, 56, 62, 68, 74, 81, 88, 95, 102, 111, 121]),
        new("United Kingdom", "Steady renewals", [84, 85, 86, 86, 87, 88, 88, 89, 89, 90, 90, 91]),
        new("Asia-Pacific", "Partner-led growth", [34, 37, 41, 44, 49, 53, 58, 63, 69, 74, 81, 88]),
        new("France & Benelux", "Flat enterprise base", [61, 62, 61, 63, 62, 63, 64, 63, 64, 64, 65, 64]),
        new("Latin America", "Contraction recovery", [29, 28, 27, 26, 26, 25, 25, 26, 26, 27, 27, 28]),
    ];
}
