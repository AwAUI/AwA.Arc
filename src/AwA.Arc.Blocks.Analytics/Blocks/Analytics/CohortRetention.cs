using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Monthly cohort retention row inside <see cref="CohortRetention"/>.</summary>
public sealed record CohortRow(string Cohort, int Size, IReadOnlyList<double> Retention);

/// <summary>
/// Retention triangle heatmap with segment filter pills, Heatmap vs Retention Curves (<see cref="LineChart"/>) toggle,
/// newest-vs-oldest delta summary stats, and clickable cell cursor readout.
/// </summary>
public sealed partial class CohortRetention : Component
{
    private static readonly SegmentedOption[] ViewOptions =
    [
        new("heatmap", "Heatmap"),
        new("curves", "Curves"),
    ];

    private static readonly string[] Segments = ["All accounts", "Enterprise", "Self-serve", "Annual"];

    private readonly State<string> _segment = new("All accounts");
    private readonly State<string> _viewMode = new("heatmap");
    private readonly State<(int Row, int Col)> _selectedCell = new((0, 3));
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Cohort retention";
    public string Subtitle { get; set; } = "Percentage of each signup cohort still active by month. Compare segments or switch to retention curves.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string segment = _segment.Value;
        string viewMode = _viewMode.Value;
        var rows = GetSegmentRows(segment);

        var (selRow, selCol) = _selectedCell.Value;
        selRow = Math.Clamp(selRow, 0, Math.Max(0, rows.Count - 1));
        selCol = Math.Clamp(selCol, 0, Math.Max(0, rows[selRow].Retention.Count - 1));

        // Newest vs Oldest M3 retention headline delta
        double oldestM3 = rows.Count > 0 && rows[0].Retention.Count > 3 ? rows[0].Retention[3] : 0;
        var newestWithM3 = rows.LastOrDefault(r => r.Retention.Count > 3);
        double newestM3 = newestWithM3 is not null ? newestWithM3.Retention[3] : oldestM3;
        double m3Delta = newestM3 - oldestM3;
        double avgM1 = rows.Where(r => r.Retention.Count > 1).Average(r => r.Retention[1]);
        double avgM6 = rows.Where(r => r.Retention.Count > 6).Select(r => r.Retention[6]).DefaultIfEmpty(0).Average();

        var headerTrailing = new SegmentedControl
        {
            Options = ViewOptions,
            Value = viewMode,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _viewMode.Value = v;
                _announcement.Value = "Switched view to " + v;
            },
        };

        // Segment pills
        var segmentPills = new NodeList(Segments.Length);
        for (int i = 0; i < Segments.Length; i++)
        {
            string seg = Segments[i];
            segmentPills.Add(BlockParts.PillButton(seg, string.Equals(segment, seg, StringComparison.Ordinal), () =>
            {
                _segment.Value = seg;
                _announcement.Value = "Filtered cohorts to " + seg;
            }));
        }

        // Headline stats
        var statsRow = new Div
        {
            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
            Children =
            [
                BlockParts.KpiTile(
                    "Month 1 avg retention",
                    avgM1.ToString("0.0", CultureInfo.InvariantCulture) + "%",
                    "Across " + rows.Count.ToString(CultureInfo.InvariantCulture) + " cohorts",
                    true),
                BlockParts.KpiTile(
                    "Newest vs oldest (M3)",
                    newestM3.ToString("0.0", CultureInfo.InvariantCulture) + "%",
                    string.Format(CultureInfo.InvariantCulture, "{0:+0.0;-0.0;0.0} pts vs {1}", m3Delta, rows[0].Cohort),
                    m3Delta >= 0),
                BlockParts.KpiTile(
                    "Month 6 baseline",
                    avgM6.ToString("0.0", CultureInfo.InvariantCulture) + "%",
                    segment + " segment",
                    avgM6 >= 62),
            ],
        };

        // Selected cell readout
        var activeRow = rows[selRow];
        double activePct = activeRow.Retention[selCol];
        int activeUsers = (int)Math.Round(activeRow.Size * (activePct / 100.0));
        var cursorBanner = new Div
        {
            Class = "flex items-center justify-between gap-3 flex-wrap rounded-control border border-border bg-surface-raised px-3.5 py-2.5 text-xs",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        new Badge
                        {
                            Variant = BadgeVariant.Secondary,
                            Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · M{1}", activeRow.Cohort, selCol))],
                        },
                        new UIText(string.Format(
                            CultureInfo.InvariantCulture,
                            "{0:0.0}% retained ({1:N0} of {2:N0} accounts)",
                            activePct,
                            activeUsers,
                            activeRow.Size))
                        { Class = "font-medium text-foreground tabular-nums" },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        BlockParts.PillButton("←", false, () =>
                        {
                            if (selCol > 0) _selectedCell.Value = (selRow, selCol - 1);
                        }),
                        BlockParts.PillButton("→", false, () =>
                        {
                            if (selCol + 1 < activeRow.Retention.Count) _selectedCell.Value = (selRow, selCol + 1);
                        }),
                    ],
                },
            ],
        };

        Node bodyView;
        if (viewMode == "curves")
        {
            int maxMonths = rows.Max(r => r.Retention.Count);
            var labels = Enumerable.Range(0, maxMonths).Select(m => "M" + m.ToString(CultureInfo.InvariantCulture)).ToArray();
            var lineSeries = new List<LineSeries>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                lineSeries.Add(new LineSeries(rows[i].Cohort, rows[i].Retention, BlockParts.SeriesColor(i)));
            }

            bodyView = new Div
            {
                Class = "rounded-panel border border-border bg-surface-raised p-4 overflow-x-auto",
                Children =
                [
                    new LineChart
                    {
                        Series = lineSeries,
                        Labels = labels,
                        Width = 640f,
                        Height = 250f,
                        ShowArea = false,
                        ShowDots = true,
                        ShowLegend = true,
                        OnActiveIndexChanged = idx =>
                        {
                            if (idx.HasValue)
                            {
                                int maxC = Math.Max(0, rows[selRow].Retention.Count - 1);
                                int clamped = Math.Clamp(idx.Value, 0, maxC);
                                var cur = _selectedCell.Peek();
                                if (cur.Col != clamped) _selectedCell.Value = (selRow, clamped);
                            }
                        },
                    },
                ],
            };
        }
        else
        {
            int maxCols = rows.Max(r => r.Retention.Count);
            var headerCells = new NodeList(maxCols + 2)
            {
                new Div { Class = "px-2.5 py-2 text-[11px] font-semibold text-secondary w-24 shrink-0", Children = [new UIText("Cohort")] },
                new Div { Class = "px-2 py-2 text-[11px] font-semibold text-secondary w-16 text-right shrink-0", Children = [new UIText("Size")] },
            };
            for (int c = 0; c < maxCols; c++)
            {
                headerCells.Add(new Div
                {
                    Class = "flex-1 min-w-[54px] px-1.5 py-2 text-center text-[11px] font-semibold text-secondary",
                    Children = [new UIText("M" + c.ToString(CultureInfo.InvariantCulture))],
                });
            }

            var tableRows = new NodeList(rows.Count + 1)
            {
                new Div { Class = "flex items-center border-b border-border-subtle", Children = headerCells },
            };

            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                var cells = new NodeList(maxCols + 2)
                {
                    new Div { Class = "px-2.5 py-2 text-xs font-medium text-foreground w-24 shrink-0", Children = [new UIText(row.Cohort)] },
                    new Div { Class = "px-2 py-2 text-xs text-muted w-16 text-right tabular-nums shrink-0", Children = [new UIText(row.Size.ToString("N0", CultureInfo.InvariantCulture))] },
                };

                for (int c = 0; c < maxCols; c++)
                {
                    if (c < row.Retention.Count)
                    {
                        double pct = row.Retention[c];
                        double norm = Math.Clamp((pct - 40.0) / 60.0, 0.05, 1.0);
                        Color bg = ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Series1, norm * 0.78);
                        bool isSel = r == selRow && c == selCol;
                        int rr = r;
                        int cc = c;

                        var cellBtn = new UIButton
                        {
                            Class = BlockParts.Cn(
                                "arc-analytics-cell flex-1 min-w-[54px] h-9 m-0.5 flex items-center justify-center rounded-sm text-xs font-semibold tabular-nums cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                                norm > 0.55 ? "text-background" : "text-foreground",
                                isSel ? "ring-2 ring-foreground" : null),
                            Style = "background-color: " + Oklch.ToCssHex(bg) + ";",
                            OnClick = _ =>
                            {
                                _selectedCell.Value = (rr, cc);
                                _announcement.Value = string.Format(CultureInfo.InvariantCulture, "{0} Month {1}: {2:0.0}% retained.", row.Cohort, cc, pct);
                            },
                            Children = [new UIText(pct.ToString("0", CultureInfo.InvariantCulture) + "%")],
                        };
                        cellBtn.Attributes["type"] = "button";
                        cells.Add(cellBtn);
                    }
                    else
                    {
                        cells.Add(new Div { Class = "flex-1 min-w-[54px] h-9 m-0.5 rounded-sm bg-surface-muted/30" });
                    }
                }

                tableRows.Add(new Div { Class = "flex items-center border-b border-border-subtle/50 last:border-b-0", Children = cells });
            }

            bodyView = new Div
            {
                Class = "rounded-panel border border-border bg-surface-raised p-3 overflow-x-auto",
                Children = [new Div { Class = "min-w-[560px]", Children = tableRows }],
            };
        }

        return BlockParts.Shell(
            "arc-block-cohort-retention",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, headerTrailing, ArcIcons.Table),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = segmentPills },
                        statsRow,
                        bodyView,
                        cursorBanner,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static IReadOnlyList<CohortRow> GetSegmentRows(string segment) => segment switch
    {
        "Enterprise" =>
        [
            new("Jan 2026", 84, [100, 96.4, 94.0, 91.7, 90.5, 89.3, 88.1, 86.9]),
            new("Feb 2026", 92, [100, 96.7, 94.6, 92.4, 91.3, 90.2, 89.1]),
            new("Mar 2026", 108, [100, 97.2, 95.4, 93.5, 92.6, 91.7]),
            new("Apr 2026", 116, [100, 97.4, 95.7, 94.8, 93.1]),
            new("May 2026", 124, [100, 98.4, 96.8, 95.2]),
            new("Jun 2026", 131, [100, 98.5, 96.9]),
            new("Jul 2026", 140, [100, 98.6]),
        ],
        "Self-serve" =>
        [
            new("Jan 2026", 420, [100, 74.2, 65.5, 59.8, 56.1, 53.8, 52.0, 50.4]),
            new("Feb 2026", 465, [100, 76.0, 67.2, 61.4, 58.0, 55.4, 53.9]),
            new("Mar 2026", 512, [100, 77.5, 69.1, 63.6, 60.2, 57.8]),
            new("Apr 2026", 548, [100, 79.1, 71.0, 65.8, 62.4]),
            new("May 2026", 590, [100, 80.4, 72.8, 67.9]),
            new("Jun 2026", 618, [100, 81.2, 74.0]),
            new("Jul 2026", 654, [100, 82.6]),
        ],
        "Annual" =>
        [
            new("Jan 2026", 156, [100, 95.5, 92.9, 90.4, 88.5, 87.2, 85.9, 84.6]),
            new("Feb 2026", 168, [100, 95.8, 93.5, 91.1, 89.3, 88.1, 86.9]),
            new("Mar 2026", 182, [100, 96.2, 94.0, 92.3, 90.7, 89.6]),
            new("Apr 2026", 195, [100, 96.9, 94.9, 93.3, 91.8]),
            new("May 2026", 210, [100, 97.1, 95.2, 93.8]),
            new("Jun 2026", 224, [100, 97.3, 95.5]),
            new("Jul 2026", 238, [100, 97.9]),
        ],
        _ =>
        [
            new("Jan 2026", 504, [100, 81.8, 74.2, 69.4, 66.3, 64.1, 62.5, 61.1]),
            new("Feb 2026", 557, [100, 83.2, 76.1, 71.5, 68.4, 66.2, 64.8]),
            new("Mar 2026", 620, [100, 84.6, 77.9, 73.6, 70.8, 68.9]),
            new("Apr 2026", 664, [100, 86.1, 79.4, 75.8, 72.9]),
            new("May 2026", 714, [100, 87.3, 81.2, 77.6]),
            new("Jun 2026", 749, [100, 88.4, 82.5]),
            new("Jul 2026", 794, [100, 89.2]),
        ],
    };
}
