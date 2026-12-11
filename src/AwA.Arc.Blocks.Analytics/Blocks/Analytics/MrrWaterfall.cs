using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Contributing customer account shown in the detail panel of <see cref="MrrWaterfall"/>.</summary>
public sealed record MrrWaterfallAccount(string Account, string Plan, double DeltaUsd, string Note);

/// <summary>Single step in the recurring revenue bridge of <see cref="MrrWaterfall"/>.</summary>
public sealed record MrrWaterfallStep(
    string Id,
    string Label,
    double AmountUsd,
    bool IsTotal,
    IReadOnlyList<MrrWaterfallAccount> Accounts);

/// <summary>
/// Recurring revenue bridge (Starting → New → Expansion → Reactivation → Contraction → Churn → Ending)
/// with period and unit ($ / %) switches, clickable floating bridge bars, and an accounts breakdown panel.
/// </summary>
public sealed partial class MrrWaterfall : Component
{
    private static readonly SegmentedOption[] PeriodOptions =
    [
        new("q2", "Q2 2026"),
        new("q1", "Q1 2026"),
        new("fy", "Trailing 12M"),
    ];

    private static readonly SegmentedOption[] UnitOptions =
    [
        new("usd", "$ USD"),
        new("pct", "% of Start"),
    ];

    private readonly State<string> _period = new("q2");
    private readonly State<string> _unit = new("usd");
    private readonly State<string> _selectedStepId = new("expansion");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "MRR waterfall";
    public string Subtitle { get; set; } = "Bridge from starting MRR to ending MRR. Select any bar to inspect contributing accounts.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string period = _period.Value;
        string unit = _unit.Value;
        var steps = BuildPeriodSteps(period);
        string selId = _selectedStepId.Value;
        var selected = steps.FirstOrDefault(s => string.Equals(s.Id, selId, StringComparison.Ordinal)) ?? steps[1];

        double starting = steps[0].AmountUsd;
        double ending = steps[^1].AmountUsd;
        double netDelta = ending - starting;
        double netPct = starting > 0 ? (netDelta / starting) * 100.0 : 0;

        // Compute running cumulative intervals for floating waterfall bars
        var intervals = new (double Low, double High)[steps.Length];
        double running = 0;
        double maxCeiling = 0;
        for (int i = 0; i < steps.Length; i++)
        {
            var st = steps[i];
            if (st.IsTotal)
            {
                intervals[i] = (0, st.AmountUsd);
                running = st.AmountUsd;
            }
            else
            {
                double next = running + st.AmountUsd;
                intervals[i] = (Math.Min(running, next), Math.Max(running, next));
                running = next;
            }
            if (intervals[i].High > maxCeiling) maxCeiling = intervals[i].High;
        }
        maxCeiling *= 1.12;
        if (maxCeiling <= 0) maxCeiling = 1;

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Options = PeriodOptions,
                    Value = period,
                    Size = ControlSize.Small,
                    OnValueChange = v =>
                    {
                        _period.Value = v;
                        _announcement.Value = "Switched MRR bridge period to " + v.ToUpperInvariant();
                    },
                },
                new SegmentedControl
                {
                    Options = UnitOptions,
                    Value = unit,
                    Size = ControlSize.Small,
                    OnValueChange = v => _unit.Value = v,
                },
            ],
        };

        // Waterfall chart surface
        Color totalCol = tokens.Series1;
        Color posCol = tokens.Success;
        Color negCol = tokens.Danger;
        Color gridCol = tokens.BorderSubtle;
        Color connCol = tokens.BorderStrong;
        Color focusCol = tokens.Foreground;

        var surface = new DrawingSurface(ctx =>
        {
            var dc = ctx.DrawingContext;
            var bounds = ctx.ContentBox;
            if (bounds.Width <= 10f || bounds.Height <= 10f) return;
            float padX = 16f, padT = 16f, padB = 12f;
            float pw = MathF.Max(1f, bounds.Width - padX * 2f);
            float ph = MathF.Max(1f, bounds.Height - padT - padB);
            float left = bounds.Left + padX;
            float top = bounds.Top + padT;
            float bottom = top + ph;

            // Horizontal guide lines
            for (int g = 0; g <= 4; g++)
            {
                float gy = top + ph * (g / 4f);
                dc.DrawLine(new Point(left, gy), new Point(left + pw, gy), gridCol, new Stroke(1f));
            }

            float slotW = pw / steps.Length;
            float barW = MathF.Max(18f, slotW * 0.56f);

            float MapY(double v) => bottom - (float)(v / maxCeiling) * ph;

            float prevEndY = MapY(intervals[0].High);
            for (int i = 0; i < steps.Length; i++)
            {
                var st = steps[i];
                var (lo, hi) = intervals[i];
                float x = left + i * slotW + (slotW - barW) * 0.5f;
                float yTop = MapY(hi);
                float yBot = MapY(lo);
                float h = MathF.Max(4f, yBot - yTop);

                if (i > 0)
                {
                    float prevRight = left + (i - 1) * slotW + (slotW + barW) * 0.5f;
                    dc.DrawLine(
                        new Point(prevRight, prevEndY),
                        new Point(x, prevEndY),
                        connCol,
                        new Stroke(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [3f, 3f], dashOffset: 0f));
                }

                Color fill = st.IsTotal ? totalCol : (st.AmountUsd >= 0 ? posCol : negCol);
                bool isSel = string.Equals(st.Id, selected.Id, StringComparison.Ordinal);
                var rr = new RoundRect(new Rect(x, yTop, barW, h), 5f);
                dc.FillRoundRect(rr, isSel ? fill : ArcColor.WithOpacity(fill, 0.72));
                if (isSel)
                {
                    dc.StrokeRoundRect(rr, focusCol, new Stroke(2f));
                }

                prevEndY = st.IsTotal ? yTop : (st.AmountUsd >= 0 ? yTop : yBot);
            }
        })
        {
            Width = 540f,
            Height = 230f,
            PaintVersion = HashCode.Combine(selected.Id, unit, steps.Length),
            ClipToBounds = true,
            Style = "width: 100%; height: 230px;",
            Class = "block select-none",
        };

        // Clickable step selector row directly under the bars
        var barButtons = new NodeList(steps.Length);
        for (int i = 0; i < steps.Length; i++)
        {
            var st = steps[i];
            bool active = string.Equals(st.Id, selected.Id, StringComparison.Ordinal);
            string formatted = FormatStepValue(st, starting, unit);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex flex-col items-center gap-0.5 rounded-control border px-2 py-2 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/40" : "border-border bg-surface hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    _selectedStepId.Value = st.Id;
                    _announcement.Value = st.Label + ": " + formatted;
                },
                Children =
                [
                    new UIText(st.Label) { Class = "text-[11px] font-medium text-secondary truncate max-w-full" },
                    new UIText(formatted)
                    {
                        Class = BlockParts.Cn(
                            "text-xs font-semibold tabular-nums",
                            st.IsTotal ? "text-foreground" : (st.AmountUsd >= 0 ? "text-success" : "text-danger")),
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            barButtons.Add(btn);
        }

        // Side panel listing accounts for the selected bar
        var acctRows = new NodeList(selected.Accounts.Count);
        for (int i = 0; i < selected.Accounts.Count; i++)
        {
            var acc = selected.Accounts[i];
            acctRows.Add(new Div
            {
                Class = "flex items-start justify-between gap-2 rounded-control border border-border bg-surface p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new UIText(acc.Account) { Class = "text-xs font-semibold text-foreground truncate" },
                            new UIText(acc.Plan + " · " + acc.Note) { Class = "text-[11px] text-secondary leading-snug" },
                        ],
                    },
                    new Badge
                    {
                        Variant = acc.DeltaUsd >= 0 ? BadgeVariant.Success : BadgeVariant.Danger,
                        Children = [new UIText((acc.DeltaUsd >= 0 ? "+" : "") + BlockParts.FormatCurrency(acc.DeltaUsd))],
                    },
                ],
            });
        }

        var sidePanel = new Div
        {
            Class = "flex flex-col gap-3 w-full lg:w-[290px] shrink-0 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(selected.Label) { Class = "text-sm font-semibold text-foreground" },
                                new UIText(selected.Accounts.Count.ToString(CultureInfo.InvariantCulture) + " contributing accounts") { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new UIText(FormatStepValue(selected, starting, unit))
                        {
                            Class = BlockParts.Cn(
                                "text-sm font-semibold tabular-nums",
                                selected.IsTotal ? "text-foreground" : (selected.AmountUsd >= 0 ? "text-success" : "text-danger")),
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-2", Children = acctRows },
            ],
        };

        return BlockParts.Shell(
            "arc-block-mrr-waterfall",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, controls, ArcIcons.DollarSign),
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
                                BlockParts.KpiTile("Starting MRR", BlockParts.FormatCurrency(starting), "Period open", null),
                                BlockParts.KpiTile("Net movement", (netDelta >= 0 ? "+" : "") + BlockParts.FormatCurrency(netDelta), BlockParts.FormatSignedPercent(netPct), netDelta >= 0),
                                BlockParts.KpiTile("Ending MRR", BlockParts.FormatCurrency(ending), "Period close", true),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-1 flex-col gap-3 min-w-0 rounded-panel border border-border bg-surface-raised p-4",
                                    Children =
                                    [
                                        surface,
                                        new Div { Class = "grid grid-cols-2 sm:grid-cols-4 xl:grid-cols-7 gap-2", Children = barButtons },
                                    ],
                                },
                                sidePanel,
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static string FormatStepValue(MrrWaterfallStep step, double starting, string unit)
    {
        if (unit == "pct")
        {
            double pct = starting > 0 ? (step.AmountUsd / starting) * 100.0 : 0;
            return step.IsTotal
                ? pct.ToString("0.0", CultureInfo.InvariantCulture) + "%"
                : BlockParts.FormatSignedPercent(pct);
        }

        string abs = BlockParts.FormatCurrency(Math.Abs(step.AmountUsd));
        if (step.IsTotal) return abs;
        return step.AmountUsd >= 0 ? "+" + abs : "-" + abs;
    }

    private static MrrWaterfallStep[] BuildPeriodSteps(string period)
    {
        double m = period switch { "q1" => 0.88, "fy" => 3.4, _ => 1.0 };
        double start = Math.Round(340_000 * m);
        double newBiz = Math.Round(64_000 * m);
        double expand = Math.Round(42_500 * m);
        double react = Math.Round(11_200 * m);
        double contract = -Math.Round(14_800 * m);
        double churn = -Math.Round(24_700 * m);
        double end = start + newBiz + expand + react + contract + churn;

        return
        [
            new("start", "Starting", start, true,
            [
                new("Active customer base", "418 accounts", start, "Opening recurring run-rate"),
            ]),
            new("new", "New", newBiz, false,
            [
                new("Helios Robotics", "Enterprise", Math.Round(24_000 * m), "Annual 240 seats"),
                new("Meridian Health", "Enterprise", Math.Round(19_500 * m), "Multi-region rollout"),
                new("Cinder Studio", "Business", Math.Round(12_000 * m), "Self-serve upgrade"),
                new("6 SMB logos", "Pro", Math.Round(8_500 * m), "Inbound pipeline"),
            ]),
            new("expansion", "Expansion", expand, false,
            [
                new("Apex Cloud", "Enterprise", Math.Round(18_400 * m), "+110 seats & SSO add-on"),
                new("Vanguard Retail", "Enterprise", Math.Round(14_100 * m), "Analytics tier upgrade"),
                new("Kestrel Bio", "Business", Math.Round(10_000 * m), "API throughput pack"),
            ]),
            new("reactivation", "Reactivation", react, false,
            [
                new("Solstice Media", "Business", Math.Round(6_400 * m), "Returned after M&A"),
                new("Bluebird Labs", "Pro", Math.Round(4_800 * m), "Re-activated workspace"),
            ]),
            new("contraction", "Contraction", contract, false,
            [
                new("Harbor Freight Co", "Business", -Math.Round(8_600 * m), "Seasonal seat reduction"),
                new("Quarry AI", "Pro", -Math.Round(6_200 * m), "Moved to annual starter"),
            ]),
            new("churn", "Churn", churn, false,
            [
                new("Cobalt Systems", "Business", -Math.Round(13_500 * m), "Consolidated internal tool"),
                new("Driftwood Digital", "Pro", -Math.Round(6_800 * m), "Budget freeze"),
                new("3 Starter teams", "Starter", -Math.Round(4_400 * m), "Completed project"),
            ]),
            new("end", "Ending", end, true,
            [
                new("Closing active base", "432 accounts", end, "Net +14 logos this period"),
            ]),
        ];
    }
}
