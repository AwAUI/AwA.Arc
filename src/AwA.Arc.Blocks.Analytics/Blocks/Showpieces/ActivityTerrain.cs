using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// 7×24 hourly activity terrain visualizer with 3D isometric extrusion and flat heatmap modes,
/// orbit angle and elevation controls, selected day/hour readout, and summary statistics
/// (total events, peak hour, busiest day).
/// </summary>
public sealed partial class ActivityTerrain : Component
{
    private static readonly string[] DayNames = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    private static readonly SegmentedOption[] ViewOptions =
    [
        new("iso", "3D Terrain"),
        new("flat", "Flat Heatmap"),
    ];

    private readonly State<string> _viewMode = new("iso");
    private readonly State<double> _orbitDeg = new(36.0);
    private readonly State<double> _elevationDeg = new(34.0);
    private readonly State<int> _selectedDay = new(2);
    private readonly State<int> _selectedHour = new(14);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Hourly activity terrain";
    public string Subtitle { get; set; } = "7×24 workspace event density rendered as an interactive 3D terrain or flattened heatmap.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string mode = _viewMode.Value;
        double orbitDeg = _orbitDeg.Value;
        double elevDeg = _elevationDeg.Value;
        int selDay = Math.Clamp(_selectedDay.Value, 0, 6);
        int selHour = Math.Clamp(_selectedHour.Value, 0, 23);

        var grid = ActivityGrid;
        int totalEvents = 0;
        int maxCell = 1;
        int peakDay = 0, peakHour = 0;
        int[] dayTotals = new int[7];

        for (int d = 0; d < 7; d++)
        {
            for (int h = 0; h < 24; h++)
            {
                int v = grid[d, h];
                totalEvents += v;
                dayTotals[d] += v;
                if (v > maxCell)
                {
                    maxCell = v;
                    peakDay = d;
                    peakHour = h;
                }
            }
        }

        int busiestDay = 0;
        for (int d = 1; d < 7; d++)
        {
            if (dayTotals[d] > dayTotals[busiestDay]) busiestDay = d;
        }

        var trailing = new SegmentedControl
        {
            Options = ViewOptions,
            Value = mode,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _viewMode.Value = v;
                _announcement.Value = v == "iso" ? "Switched to 3D isometric terrain." : "Flattened terrain into 2D heatmap.";
            },
        };

        Node stage;
        if (mode == "flat")
        {
            // Interactive clickable 7×24 flat heatmap
            var rows = new NodeList(7);
            for (int d = 0; d < 7; d++)
            {
                var cells = new NodeList(25)
                {
                    new Div { Class = "w-9 shrink-0 text-[11px] font-semibold text-secondary", Children = [new UIText(DayNames[d])] },
                };
                for (int h = 0; h < 24; h++)
                {
                    int val = grid[d, h];
                    double t = (double)val / maxCell;
                    Color cellCol = ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Series1, 0.12 + t * 0.86);
                    bool active = d == selDay && h == selHour;
                    int dd = d, hh = h;

                    var btn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "arc-analytics-cell flex-1 h-7 rounded-[3px] cursor-pointer outline-none",
                            active ? "ring-2 ring-foreground" : null),
                        Style = "background-color: " + Oklch.ToCssHex(cellCol) + ";",
                        OnClick = _ =>
                        {
                            _selectedDay.Value = dd;
                            _selectedHour.Value = hh;
                            _announcement.Value = string.Format(CultureInfo.InvariantCulture, "{0} {1:00}:00 — {2:N0} events.", DayNames[dd], hh, val);
                        },
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["aria-label"] = string.Format(CultureInfo.InvariantCulture, "{0} {1:00}:00 {2} events", DayNames[dd], hh, val);
                    cells.Add(btn);
                }
                rows.Add(new Div { Class = "flex items-center gap-1", Children = cells });
            }

            stage = new Div
            {
                Class = "flex flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-4 overflow-x-auto",
                Children =
                [
                    new Div { Class = "flex flex-col gap-1 min-w-[540px]", Children = rows },
                    new Div
                    {
                        Class = "flex items-center justify-between pl-10 pt-1 text-[10px] text-muted tabular-nums min-w-[540px]",
                        Children = [new UIText("00:00"), new UIText("06:00"), new UIText("12:00"), new UIText("18:00"), new UIText("23:00")],
                    },
                ],
            };
        }
        else
        {
            // 3D isometric bar terrain projection on PaintSurface
            Color baseCol = tokens.SurfaceMuted;
            Color highCol = tokens.Series1;
            Color accentCol = tokens.Accent;
            Color borderCol = tokens.Surface;
            Color focusCol = tokens.Foreground;

            var surface = new PaintSurface((dc, bounds) =>
            {
                dc.FillRoundRect(new RoundRect(bounds, 12f), ArcColor.WithOpacity(baseCol, 0.45));
                DrawIsometricTerrain(dc, bounds, grid, maxCell, orbitDeg, elevDeg, selDay, selHour, baseCol, highCol, accentCol, borderCol, focusCol);
            })
            {
                Width = 640f,
                Height = 290f,
                Style = "width: 100%; height: 290px;",
                Class = "block",
            };

            stage = new Div
            {
                Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                Children =
                [
                    surface,
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2.5",
                                Children =
                                [
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "Orbit {0:0}°", orbitDeg)) { Class = "text-xs font-medium text-secondary w-20 shrink-0 tabular-nums" },
                                    new Div
                                    {
                                        Class = "flex-1",
                                        Children = [new Slider { Min = -60, Max = 60, Step = 2, Value = orbitDeg, ValueChanged = v => _orbitDeg.Value = v }],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2.5",
                                Children =
                                [
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "Tilt {0:0}°", elevDeg)) { Class = "text-xs font-medium text-secondary w-20 shrink-0 tabular-nums" },
                                    new Div
                                    {
                                        Class = "flex-1",
                                        Children = [new Slider { Min = 18, Max = 64, Step = 2, Value = elevDeg, ValueChanged = v => _elevationDeg.Value = v }],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };
        }

        // Selected hour readout + day/hour selectors
        int selVal = grid[selDay, selHour];
        var dayPills = new NodeList(7);
        for (int d = 0; d < 7; d++)
        {
            int dd = d;
            dayPills.Add(BlockParts.PillButton(DayNames[d], d == selDay, () => _selectedDay.Value = dd));
        }

        var selectorBar = new Div
        {
            Class = "flex flex-col md:flex-row md:items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = dayPills },
                new Div
                {
                    Class = "flex items-center gap-3 flex-1 max-w-[300px]",
                    Children =
                    [
                        new UIText(string.Format(CultureInfo.InvariantCulture, "{0:00}:00", selHour)) { Class = "text-xs font-semibold text-foreground tabular-nums w-11 shrink-0" },
                        new Div
                        {
                            Class = "flex-1",
                            Children = [new Slider { Min = 0, Max = 23, Step = 1, Value = selHour, ValueChanged = v => _selectedHour.Value = Math.Clamp((int)Math.Round(v), 0, 23) }],
                        },
                        new Badge
                        {
                            Variant = BadgeVariant.Secondary,
                            Children = [new UIText(selVal.ToString("N0", CultureInfo.InvariantCulture) + " evt")],
                        },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-activity-terrain",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Layers3),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                            Children =
                            [
                                BlockParts.KpiTile("Weekly total", BlockParts.FormatCompact(totalEvents), "Across 168 hourly buckets", true),
                                BlockParts.KpiTile("Peak hour", string.Format(CultureInfo.InvariantCulture, "{0} {1:00}:00", DayNames[peakDay], peakHour), maxCell.ToString("N0", CultureInfo.InvariantCulture) + " events", true),
                                BlockParts.KpiTile("Busiest day", DayNames[busiestDay], dayTotals[busiestDay].ToString("N0", CultureInfo.InvariantCulture) + " total events", null),
                            ],
                        },
                        stage,
                        selectorBar,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static void DrawIsometricTerrain(
        DrawingContext dc,
        Rect bounds,
        int[,] grid,
        int maxCell,
        double orbitDeg,
        double elevDeg,
        int selDay,
        int selHour,
        Color baseCol,
        Color highCol,
        Color accentCol,
        Color borderCol,
        Color focusCol)
    {
        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.62f;
        double yaw = orbitDeg * (Math.PI / 180.0);
        double pitch = elevDeg * (Math.PI / 180.0);
        double cosY = Math.Cos(yaw), sinY = Math.Sin(yaw);
        double sinP = Math.Sin(pitch);
        float scaleX = bounds.Width * 0.029f;
        float scaleY = bounds.Height * 0.044f;
        float maxBarH = bounds.Height * 0.42f;

        Point Project(double gx, double gz, double gy)
        {
            double rx = gx * cosY - gz * sinY;
            double rz = gx * sinY + gz * cosY;
            float sx = cx + (float)(rx * scaleX);
            float sy = cy + (float)(rz * sinP * scaleY - gy);
            return new Point(sx, sy);
        }

        // Draw back-to-front by sorting depth
        var order = new (int D, int H, double Depth)[7 * 24];
        int k = 0;
        for (int d = 0; d < 7; d++)
        {
            for (int h = 0; h < 24; h++)
            {
                double gx = h - 11.5;
                double gz = d - 3.0;
                double depth = gx * sinY + gz * cosY;
                order[k++] = (d, h, depth);
            }
        }
        Array.Sort(order, (a, b) => a.Depth.CompareTo(b.Depth));

        float halfW = 0.42f;
        for (int i = 0; i < order.Length; i++)
        {
            var (d, h, _) = order[i];
            double norm = (double)grid[d, h] / maxCell;
            double barH = Math.Max(3.0, norm * maxBarH);
            double gx = h - 11.5;
            double gz = d - 3.0;
            bool isSel = d == selDay && h == selHour;

            Color topCol = isSel ? accentCol : ArcColor.LerpOklab(baseCol, highCol, 0.16 + norm * 0.84);
            Color sideCol = ArcColor.WithOpacity(topCol, 0.72);
            Color sideCol2 = ArcColor.WithOpacity(topCol, 0.52);

            Point b0 = Project(gx - halfW, gz - halfW, 0);
            Point b1 = Project(gx + halfW, gz - halfW, 0);
            Point b2 = Project(gx + halfW, gz + halfW, 0);
            Point b3 = Project(gx - halfW, gz + halfW, 0);

            Point t0 = Project(gx - halfW, gz - halfW, barH);
            Point t1 = Project(gx + halfW, gz - halfW, barH);
            Point t2 = Project(gx + halfW, gz + halfW, barH);
            Point t3 = Project(gx - halfW, gz + halfW, barH);

            // Front-left & front-right faces
            FillQuad(dc, t3, t2, b2, b3, sideCol);
            FillQuad(dc, t2, t1, b1, b2, sideCol2);
            // Top cap
            var topPath = BuildQuad(t0, t1, t2, t3);
            dc.FillPath(topPath, topCol);
            dc.StrokePath(topPath, isSel ? focusCol : ArcColor.WithOpacity(borderCol, 0.45), new Stroke(isSel ? 1.8f : 0.7f));
        }
    }

    private static VectorPath BuildQuad(Point p0, Point p1, Point p2, Point p3)
    {
        var pb = new PathBuilder();
        pb.MoveTo(p0);
        pb.LineTo(p1);
        pb.LineTo(p2);
        pb.LineTo(p3);
        pb.Close();
        return pb.ToPath();
    }

    private static void FillQuad(DrawingContext dc, Point p0, Point p1, Point p2, Point p3, Color color)
        => dc.FillPath(BuildQuad(p0, p1, p2, p3), color);

    private static readonly int[,] ActivityGrid = BuildSampleGrid();

    private static int[,] BuildSampleGrid()
    {
        var g = new int[7, 24];
        for (int d = 0; d < 7; d++)
        {
            double dayFactor = d switch { 0 => 0.92, 1 => 1.04, 2 => 1.12, 3 => 1.06, 4 => 0.88, 5 => 0.42, _ => 0.36 };
            for (int h = 0; h < 24; h++)
            {
                double morning = Math.Exp(-Math.Pow((h - 10.5) / 3.2, 2));
                double afternoon = Math.Exp(-Math.Pow((h - 15.0) / 3.6, 2)) * 1.18;
                double baseline = 0.08 + 0.04 * Math.Sin((d + 1) * (h + 2) * 0.7);
                g[d, h] = (int)Math.Round((baseline + (morning + afternoon) * 0.85) * dayFactor * 420);
            }
        }
        return g;
    }
}
