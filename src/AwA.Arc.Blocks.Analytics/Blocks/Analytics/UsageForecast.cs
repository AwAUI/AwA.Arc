using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Billing cycle usage vs forecast range with an adjustable budget line (<see cref="Slider"/> and step buttons)
/// that dynamically recalculates projected overage, status tiles, alert chips, and metric views.
/// </summary>
public sealed partial class UsageForecast : Component
{
    private static readonly SegmentedOption[] MetricOptions =
    [
        new("compute", "Compute hrs"),
        new("tokens", "AI tokens (M)"),
        new("egress", "Egress GB"),
    ];

    private readonly State<string> _metric = new("compute");
    private readonly State<double> _budgetFraction = new(0.76);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Usage & budget forecast";
    public string Subtitle { get; set; } = "Measured cycle usage plus dashed forecast band. Adjust the budget ceiling to test overage alerts.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string metric = _metric.Value;
        var (unit, measured, forecast, bandHalf, defaultMax, costPerUnit) = GetMetricData(metric);

        double budgetMin = defaultMax * 0.45;
        double budgetMax = defaultMax * 1.15;
        double budget = Math.Round(budgetMin + Math.Clamp(_budgetFraction.Value, 0, 1) * (budgetMax - budgetMin));

        int totalDays = measured.Length + forecast.Length;
        double currentUsage = measured[^1];
        double projectedEnd = forecast[^1];
        double overage = Math.Max(0, projectedEnd - budget);
        double overageCost = overage * costPerUnit;
        double utilPct = budget > 0 ? (currentUsage / budget) * 100.0 : 0;

        // Compute day when forecast crosses budget (if any)
        int? crossDay = null;
        for (int i = 0; i < measured.Length; i++)
        {
            if (measured[i] >= budget) { crossDay = i + 1; break; }
        }
        if (crossDay is null)
        {
            for (int i = 0; i < forecast.Length; i++)
            {
                if (forecast[i] >= budget) { crossDay = measured.Length + i + 1; break; }
            }
        }

        double maxY = Math.Max(budgetMax, forecast[^1] + bandHalf[^1]) * 1.08;

        var trailing = new SegmentedControl
        {
            Options = MetricOptions,
            Value = metric,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _metric.Value = v;
                _announcement.Value = "Switched usage forecast metric to " + v;
            },
        };

        Color lineCol = tokens.Series1;
        Color bandCol = tokens.Series2;
        Color dangerCol = tokens.Danger;
        Color okCol = tokens.Success;
        Color budgetCol = overage > 0 ? dangerCol : okCol;
        Color gridCol = tokens.BorderSubtle;

        var surface = new DrawingSurface(ctx =>
        {
            var dc = ctx.DrawingContext;
            var bounds = ctx.ContentBox;
            if (bounds.Width <= 10f || bounds.Height <= 10f) return;
            float padL = 18f, padR = 18f, padT = 18f, padB = 14f;
            float pw = MathF.Max(1f, bounds.Width - padL - padR);
            float ph = MathF.Max(1f, bounds.Height - padT - padB);
            float left = bounds.Left + padL;
            float top = bounds.Top + padT;
            float bottom = top + ph;

            float MapX(int dayIdx) => left + pw * (dayIdx / (float)Math.Max(1, totalDays - 1));
            float MapY(double val) => bottom - (float)(val / maxY) * ph;

            // Grid
            for (int g = 0; g <= 4; g++)
            {
                float gy = top + ph * (g / 4f);
                dc.DrawLine(new Point(left, gy), new Point(left + pw, gy), gridCol, new Stroke(1f));
            }

            float budgetY = MapY(budget);

            // Red overage zone above budget line
            if (overage > 0 && budgetY > top)
            {
                dc.FillRect(new Rect(left, top, pw, budgetY - top), ArcColor.WithOpacity(dangerCol, 0.09));
            }

            // Forecast confidence band
            int splitIdx = measured.Length - 1;
            var bandPath = new PathBuilder();
            bandPath.MoveTo(MapX(splitIdx), MapY(measured[^1]));
            for (int i = 0; i < forecast.Length; i++)
            {
                bandPath.LineTo(MapX(splitIdx + 1 + i), MapY(forecast[i] + bandHalf[i]));
            }
            for (int i = forecast.Length - 1; i >= 0; i--)
            {
                bandPath.LineTo(MapX(splitIdx + 1 + i), MapY(Math.Max(0, forecast[i] - bandHalf[i])));
            }
            bandPath.LineTo(MapX(splitIdx), MapY(measured[^1]));
            bandPath.Close();
            dc.FillPath(bandPath.ToPath(), ArcColor.WithOpacity(bandCol, 0.18));

            // Measured area + solid line
            var measArea = new PathBuilder();
            measArea.MoveTo(MapX(0), bottom);
            for (int i = 0; i < measured.Length; i++) measArea.LineTo(MapX(i), MapY(measured[i]));
            measArea.LineTo(MapX(splitIdx), bottom);
            measArea.Close();
            dc.FillPath(measArea.ToPath(), ArcColor.WithOpacity(lineCol, 0.16));

            var measLine = new PathBuilder();
            measLine.MoveTo(MapX(0), MapY(measured[0]));
            for (int i = 1; i < measured.Length; i++) measLine.LineTo(MapX(i), MapY(measured[i]));
            dc.StrokePath(measLine.ToPath(), lineCol, new Stroke(2.4f, StrokeCap.Round, StrokeJoin.Round));

            // Forecast dashed line
            var fcLine = new PathBuilder();
            fcLine.MoveTo(MapX(splitIdx), MapY(measured[^1]));
            for (int i = 0; i < forecast.Length; i++) fcLine.LineTo(MapX(splitIdx + 1 + i), MapY(forecast[i]));
            dc.StrokePath(
                fcLine.ToPath(),
                overage > 0 ? dangerCol : lineCol,
                new Stroke(2.2f, StrokeCap.Round, StrokeJoin.Round, dashes: [6f, 4f], dashOffset: 0f));

            // Today vertical divider
            float splitX = MapX(splitIdx);
            dc.DrawLine(new Point(splitX, top), new Point(splitX, bottom), tokens.BorderStrong, new Stroke(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [3f, 3f], dashOffset: 0f));
            dc.FillCircle(new Point(splitX, MapY(measured[^1])), 4.5f, lineCol);

            // Budget threshold line
            dc.DrawLine(
                new Point(left, budgetY),
                new Point(left + pw, budgetY),
                budgetCol,
                new Stroke(2f, StrokeCap.Round, StrokeJoin.Round, dashes: [8f, 4f], dashOffset: 0f));
        })
        {
            Width = 640f,
            Height = 240f,
            PaintVersion = HashCode.Combine(budget, overage > 0, totalDays, maxY),
            ClipToBounds = true,
            Style = "width: 100%; height: 240px;",
            Class = "block",
        };

        // Alert chips reacting dynamically to budget line
        double[] alertThresholds = [0.75, 0.90, 1.00];
        var alertChips = new NodeList(alertThresholds.Length);
        for (int i = 0; i < alertThresholds.Length; i++)
        {
            double pct = alertThresholds[i];
            double limitAt = budget * pct;
            bool trippedNow = currentUsage >= limitAt;
            bool projectedTrip = projectedEnd >= limitAt;
            BadgeVariant variant = trippedNow ? BadgeVariant.Danger : (projectedTrip ? BadgeVariant.Warning : BadgeVariant.Success);
            string label = string.Format(
                CultureInfo.InvariantCulture,
                "{0:0}% ({1:N0}) · {2}",
                pct * 100,
                limitAt,
                trippedNow ? "Triggered" : (projectedTrip ? "Will trigger" : "Safe"));

            alertChips.Add(new Badge
            {
                Variant = variant,
                ShowDot = true,
                Children = [new UIText(label)],
            });
        }

        // Budget slider bar
        var budgetBar = new Div
        {
            Class = "flex items-center gap-3 flex-wrap rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                new UIText("Cycle budget:") { Class = "text-xs font-semibold text-foreground shrink-0" },
                BlockParts.PillButton("−5%", false, () =>
                {
                    _budgetFraction.Value = Math.Clamp(_budgetFraction.Peek() - 0.05, 0, 1);
                    _announcement.Value = "Lowered budget threshold.";
                }),
                new Div
                {
                    Class = "flex-1 min-w-[160px]",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = 100,
                            Step = 1,
                            Value = Math.Round(_budgetFraction.Value * 100.0),
                            ValueChanged = v => _budgetFraction.Value = Math.Clamp(v / 100.0, 0, 1),
                        },
                    ],
                },
                BlockParts.PillButton("+5%", false, () =>
                {
                    _budgetFraction.Value = Math.Clamp(_budgetFraction.Peek() + 0.05, 0, 1);
                    _announcement.Value = "Raised budget threshold.";
                }),
                new Badge
                {
                    Variant = overage > 0 ? BadgeVariant.Danger : BadgeVariant.Success,
                    Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0:N0} {1}", budget, unit))],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-usage-forecast",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Zap),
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
                                BlockParts.KpiTile(
                                    "Measured (Day " + measured.Length.ToString(CultureInfo.InvariantCulture) + "/" + totalDays.ToString(CultureInfo.InvariantCulture) + ")",
                                    string.Format(CultureInfo.InvariantCulture, "{0:N0} {1}", currentUsage, unit),
                                    utilPct.ToString("0.0", CultureInfo.InvariantCulture) + "% of budget used",
                                    utilPct < 85),
                                BlockParts.KpiTile(
                                    "Projected cycle end",
                                    string.Format(CultureInfo.InvariantCulture, "{0:N0} {1}", projectedEnd, unit),
                                    crossDay.HasValue
                                        ? string.Format(CultureInfo.InvariantCulture, "Crosses budget on Day {0}", crossDay.Value)
                                        : "Stays within budget",
                                    !crossDay.HasValue),
                                BlockParts.KpiTile(
                                    "Projected overage",
                                    overage > 0 ? "+" + BlockParts.FormatCurrency(overageCost) : "$0",
                                    overage > 0
                                        ? string.Format(CultureInfo.InvariantCulture, "+{0:N0} {1} above cap", overage, unit)
                                        : string.Format(CultureInfo.InvariantCulture, "{0:N0} {1} headroom", budget - projectedEnd, unit),
                                    overage <= 0),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                            Children =
                            [
                                new Div { Class = "flex items-center gap-2 flex-wrap", Children = alertChips },
                                surface,
                            ],
                        },
                        budgetBar,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static (string Unit, double[] Measured, double[] Forecast, double[] BandHalf, double MaxVal, double CostPerUnit)
        GetMetricData(string metric) => metric switch
    {
        "tokens" => (
            "M",
            [18, 39, 64, 92, 121, 148, 179, 214, 246, 282, 319, 358, 394, 432, 471, 512, 554, 598],
            [642, 688, 735, 784, 834, 886, 940, 996, 1052, 1110, 1170, 1232],
            [14, 22, 31, 40, 50, 62, 74, 86, 99, 112, 126, 140],
            1450,
            2.40),
        "egress" => (
            "GB",
            [120, 250, 390, 540, 700, 840, 990, 1160, 1340, 1510, 1690, 1880, 2060, 2250, 2440, 2650, 2860, 3080],
            [3300, 3530, 3760, 4010, 4260, 4520, 4790, 5070, 5350, 5640, 5940, 6250],
            [70, 120, 170, 220, 275, 330, 390, 450, 515, 580, 650, 720],
            7400,
            0.09),
        _ => (
            "hrs",
            [420, 860, 1320, 1790, 2280, 2740, 3240, 3780, 4310, 4890, 5460, 6080, 6690, 7320, 7960, 8620, 9280, 9960],
            [10650, 11360, 12090, 12840, 13610, 14390, 15190, 16010, 16850, 17710, 18580, 19480],
            [240, 380, 520, 680, 840, 1010, 1190, 1380, 1570, 1770, 1980, 2200],
            22800,
            0.35),
    };
}
