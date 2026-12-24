using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Monthly stacked MRR breakdown datum for <see cref="RevenueExplorer"/>.</summary>
public sealed record RevenueMonth(string Month, double NewMrr, double ExpansionMrr, double ChurnMrr, double PriorNetMrr);

/// <summary>
/// Monthly recurring revenue explorer with stacked New, Expansion, and Churn layers,
/// 3 headline KPIs, range presets (3M / 6M / 12M / All), toggleable series chips,
/// previous-period comparison overlay, and crosshair scrubber readout.
/// </summary>
public sealed partial class RevenueExplorer : Component
{
    private static readonly SegmentedOption[] RangeOptions =
    [
        new("3m", "3M"),
        new("6m", "6M"),
        new("12m", "12M"),
        new("all", "All"),
    ];

    private readonly State<string> _range = new("12m");
    private readonly State<bool> _showNew = new(true);
    private readonly State<bool> _showExpansion = new(true);
    private readonly State<bool> _showChurn = new(true);
    private readonly State<bool> _showPrior = new(true);
    private readonly State<int> _index = new(11);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Revenue explorer";
    public string Subtitle { get; set; } = "Monthly recurring revenue broken into New, Expansion, and Churn layers with prior-period benchmark.";
    public IReadOnlyList<RevenueMonth> Data { get; set; } = DefaultData;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var all = Data ?? Array.Empty<RevenueMonth>();
        string range = _range.Value;
        int take = range switch { "3m" => 3, "6m" => 6, "12m" => 12, _ => all.Count };
        var slice = all.Skip(Math.Max(0, all.Count - take)).ToArray();
        if (slice.Length == 0)
        {
            return BlockParts.Shell("arc-block-revenue-explorer", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        bool showNew = _showNew.Value;
        bool showExp = _showExpansion.Value;
        bool showChurn = _showChurn.Value;
        bool showPrior = _showPrior.Value;

        int maxIdx = slice.Length - 1;
        int idx = Math.Clamp(_index.Value, 0, maxIdx);
        var active = slice[idx];

        double totalNew = slice.Sum(x => x.NewMrr);
        double totalExp = slice.Sum(x => x.ExpansionMrr);
        double totalChurn = slice.Sum(x => x.ChurnMrr);
        double totalNet = totalNew + totalExp - totalChurn;
        double totalPrior = slice.Sum(x => x.PriorNetMrr);
        double netDeltaPct = totalPrior > 0 ? ((totalNet - totalPrior) / totalPrior) * 100.0 : 0;

        var trailing = new SegmentedControl
        {
            Options = RangeOptions,
            Value = range,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _range.Value = v;
                int nextCount = v switch { "3m" => 3, "6m" => 6, "12m" => 12, _ => all.Count };
                _index.Value = Math.Max(0, Math.Min(all.Count, nextCount) - 1);
                _announcement.Value = "Revenue range set to " + v.ToUpperInvariant();
            },
        };

        // Compute scale for stacked area + churn below baseline
        double maxPos = 1;
        double maxNeg = 1;
        for (int i = 0; i < slice.Length; i++)
        {
            double pos = (showNew ? slice[i].NewMrr : 0) + (showExp ? slice[i].ExpansionMrr : 0);
            double priorV = showPrior ? slice[i].PriorNetMrr : 0;
            if (pos > maxPos) maxPos = pos;
            if (priorV > maxPos) maxPos = priorV;
            if (showChurn && slice[i].ChurnMrr > maxNeg) maxNeg = slice[i].ChurnMrr;
        }
        maxPos *= 1.15;
        maxNeg *= 1.25;

        Color colNew = tokens.Series1;
        Color colExp = tokens.Success;
        Color colChurn = tokens.Danger;
        Color colPrior = tokens.TextMuted;
        Color gridCol = tokens.BorderSubtle;
        Color cursorCol = tokens.Foreground;

        var surface = new DrawingSurface(ctx =>
        {
            var dc = ctx.DrawingContext;
            var bounds = ctx.ContentBox;
            if (bounds.Width <= 10f || bounds.Height <= 10f) return;
            float padX = 16f, padT = 16f, padB = 16f;
            float pw = MathF.Max(1f, bounds.Width - padX * 2f);
            float ph = MathF.Max(1f, bounds.Height - padT - padB);
            float left = bounds.Left + padX;
            float top = bounds.Top + padT;
            float zeroY = showChurn ? top + ph * (float)(maxPos / (maxPos + maxNeg)) : top + ph;
            float posH = zeroY - top;
            float negH = (top + ph) - zeroY;

            // Grid lines
            for (int g = 0; g <= 3; g++)
            {
                float gy = top + posH * (g / 3f);
                dc.DrawLine(new Point(left, gy), new Point(left + pw, gy), gridCol, new Stroke(1f));
            }
            dc.DrawLine(new Point(left, zeroY), new Point(left + pw, zeroY), tokens.BorderStrong, new Stroke(1.2f));

            int n = slice.Length;
            float MapX(int i) => n <= 1 ? left + pw * 0.5f : left + pw * (i / (float)(n - 1));
            float MapPosY(double v) => zeroY - (float)(v / maxPos) * posH;
            float MapNegY(double v) => zeroY + (float)(v / maxNeg) * negH;

            if (n >= 2)
            {
                // Layer 1: New MRR
                if (showNew)
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(MapX(0), zeroY);
                    for (int i = 0; i < n; i++) pb.LineTo(MapX(i), MapPosY(slice[i].NewMrr));
                    pb.LineTo(MapX(n - 1), zeroY);
                    pb.Close();
                    dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(colNew, 0.30));

                    var line = new PathBuilder();
                    line.MoveTo(MapX(0), MapPosY(slice[0].NewMrr));
                    for (int i = 1; i < n; i++) line.LineTo(MapX(i), MapPosY(slice[i].NewMrr));
                    dc.StrokePath(line.ToPath(), colNew, new Stroke(2f, StrokeCap.Round, StrokeJoin.Round));
                }

                // Layer 2: Expansion stacked above New
                if (showExp)
                {
                    var pb = new PathBuilder();
                    for (int i = 0; i < n; i++)
                    {
                        double baseV = showNew ? slice[i].NewMrr : 0;
                        float x = MapX(i);
                        float y = MapPosY(baseV + slice[i].ExpansionMrr);
                        if (i == 0) pb.MoveTo(x, y); else pb.LineTo(x, y);
                    }
                    for (int i = n - 1; i >= 0; i--)
                    {
                        double baseV = showNew ? slice[i].NewMrr : 0;
                        pb.LineTo(MapX(i), MapPosY(baseV));
                    }
                    pb.Close();
                    dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(colExp, 0.32));

                    var line = new PathBuilder();
                    for (int i = 0; i < n; i++)
                    {
                        double topV = (showNew ? slice[i].NewMrr : 0) + slice[i].ExpansionMrr;
                        if (i == 0) line.MoveTo(MapX(i), MapPosY(topV)); else line.LineTo(MapX(i), MapPosY(topV));
                    }
                    dc.StrokePath(line.ToPath(), colExp, new Stroke(2f, StrokeCap.Round, StrokeJoin.Round));
                }

                // Layer 3: Churn below baseline
                if (showChurn)
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(MapX(0), zeroY);
                    for (int i = 0; i < n; i++) pb.LineTo(MapX(i), MapNegY(slice[i].ChurnMrr));
                    pb.LineTo(MapX(n - 1), zeroY);
                    pb.Close();
                    dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(colChurn, 0.28));

                    var line = new PathBuilder();
                    line.MoveTo(MapX(0), MapNegY(slice[0].ChurnMrr));
                    for (int i = 1; i < n; i++) line.LineTo(MapX(i), MapNegY(slice[i].ChurnMrr));
                    dc.StrokePath(line.ToPath(), colChurn, new Stroke(1.8f, StrokeCap.Round, StrokeJoin.Round));
                }

                // Prior period comparison dashed line
                if (showPrior)
                {
                    var priorLine = new PathBuilder();
                    priorLine.MoveTo(MapX(0), MapPosY(slice[0].PriorNetMrr));
                    for (int i = 1; i < n; i++) priorLine.LineTo(MapX(i), MapPosY(slice[i].PriorNetMrr));
                    dc.StrokePath(priorLine.ToPath(), colPrior, new Stroke(1.6f, StrokeCap.Round, StrokeJoin.Round, dashes: [5f, 4f], dashOffset: 0f));
                }
            }

            // Active index crosshair
            float cx = MapX(idx);
            dc.DrawLine(new Point(cx, top), new Point(cx, top + ph), cursorCol, new Stroke(1.3f, StrokeCap.Round, StrokeJoin.Round, dashes: [3f, 3f], dashOffset: 0f));
            double topActive = (showNew ? active.NewMrr : 0) + (showExp ? active.ExpansionMrr : 0);
            dc.FillCircle(new Point(cx, MapPosY(topActive)), 4.5f, colExp);
        })
        {
            Width = 640f,
            Height = 250f,
            PaintVersion = HashCode.Combine(idx, showNew, showExp, showChurn, showPrior, slice.Length, range),
            ClipToBounds = true,
            Style = "width: 100%; height: 250px;",
            Class = "block select-none",
        };

        var seriesBar = new Div
        {
            Class = "flex items-center justify-between gap-3 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        BlockParts.PillButton("New MRR", showNew, () => _showNew.Value = !showNew),
                        BlockParts.PillButton("Expansion", showExp, () => _showExpansion.Value = !showExp),
                        BlockParts.PillButton("Churn", showChurn, () => _showChurn.Value = !showChurn),
                    ],
                },
                new Switch
                {
                    Checked = showPrior,
                    Label = "Previous period",
                    OnCheckedChange = v => _showPrior.Value = v,
                },
            ],
        };

        double activeNet = active.NewMrr + active.ExpansionMrr - active.ChurnMrr;
        var scrubber = new Div
        {
            Class = "flex items-center justify-between gap-3 flex-wrap rounded-control border border-border bg-surface px-3.5 py-2.5 text-xs",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3 flex-wrap tabular-nums",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(active.Month)] },
                        new UIText("Net " + BlockParts.FormatCurrency(activeNet)) { Class = "font-semibold text-foreground" },
                        new UIText("New +" + BlockParts.FormatCurrency(active.NewMrr)) { Class = "text-accent" },
                        new UIText("Exp +" + BlockParts.FormatCurrency(active.ExpansionMrr)) { Class = "text-success" },
                        new UIText("Churn -" + BlockParts.FormatCurrency(active.ChurnMrr)) { Class = "text-danger" },
                    ],
                },
                new Div
                {
                    Class = "flex-1 min-w-[160px] max-w-[260px]",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = maxIdx,
                            Step = 1,
                            Value = idx,
                            ValueChanged = v => _index.Value = Math.Clamp((int)Math.Round(v), 0, maxIdx),
                        },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-revenue-explorer",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.TrendingUp),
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
                                BlockParts.KpiTile("Net MRR added (" + range.ToUpperInvariant() + ")", BlockParts.FormatCurrency(totalNet), BlockParts.FormatSignedPercent(netDeltaPct) + " vs prior", netDeltaPct >= 0),
                                BlockParts.KpiTile("Expansion share", ((totalExp / Math.Max(1, totalNew + totalExp)) * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%", BlockParts.FormatCurrency(totalExp) + " expansion", true),
                                BlockParts.KpiTile("Gross churn", "-" + BlockParts.FormatCurrency(totalChurn), "Across " + slice.Length.ToString(CultureInfo.InvariantCulture) + " months", false),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                            Children = [seriesBar, surface, scrubber],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static readonly RevenueMonth[] DefaultData =
    [
        new("Feb 25", 32_000, 14_200, 11_400, 31_000),
        new("Mar 25", 35_400, 15_800, 10_900, 34_200),
        new("Apr 25", 37_200, 17_100, 11_800, 36_400),
        new("May 25", 40_800, 18_600, 10_200, 39_100),
        new("Jun 25", 43_500, 20_400, 11_100, 42_000),
        new("Jul 25", 45_000, 22_100, 12_400, 44_600),
        new("Aug 25", 47_600, 23_800, 10_800, 46_200),
        new("Sep 25", 51_200, 25_400, 11_500, 49_800),
        new("Oct 25", 53_800, 27_900, 12_100, 52_400),
        new("Nov 25", 56_400, 29_600, 11_200, 55_100),
        new("Dec 25", 60_200, 32_100, 13_400, 58_600),
        new("Jan 26", 58_900, 34_400, 10_900, 61_200),
        new("Feb 26", 62_400, 36_800, 11_600, 64_000),
        new("Mar 26", 66_100, 39_200, 10_800, 67_400),
        new("Apr 26", 69_800, 41_600, 11_900, 71_000),
        new("May 26", 73_200, 44_100, 10_600, 74_500),
        new("Jun 26", 76_400, 46_800, 11_200, 78_200),
        new("Jul 26", 81_000, 49_500, 10_400, 82_100),
    ];
}
