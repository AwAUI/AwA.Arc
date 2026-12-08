using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Raw sales/usage fact row aggregated live by <see cref="PivotBuilder"/>.</summary>
public sealed record PivotFactRow(string Region, string Plan, string Channel, string Quarter, double Revenue, int Deals, double MarginPct);

/// <summary>
/// Interactive pivot table builder: assign dimension fields to Rows or Columns,
/// pick a value measure and aggregation function (Sum, Avg, Count, Max), and inspect
/// the live recomputed pivot matrix with row, column, and grand totals.
/// </summary>
public sealed partial class PivotBuilder : Component
{
    private static readonly string[] DimensionFields = ["Region", "Plan", "Channel", "Quarter"];

    private static readonly SegmentedOption[] MeasureOptions =
    [
        new("revenue", "Revenue"),
        new("deals", "Deals"),
        new("margin", "Margin %"),
    ];

    private static readonly SegmentedOption[] AggOptions =
    [
        new("sum", "Sum"),
        new("avg", "Avg"),
        new("count", "Count"),
        new("max", "Max"),
    ];

    private readonly State<string> _rowField = new("Region");
    private readonly State<string> _colField = new("Plan");
    private readonly State<string> _measure = new("revenue");
    private readonly State<string> _agg = new("sum");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Interactive pivot builder";
    public string Subtitle { get; set; } = "Assign dimensions to Rows or Columns and choose an aggregation to recompute the matrix live.";
    public IReadOnlyList<PivotFactRow> Facts { get; set; } = DefaultFacts;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string rowField = _rowField.Value;
        string colField = _colField.Value;
        string measure = _measure.Value;
        string agg = _agg.Value;
        var facts = Facts ?? Array.Empty<PivotFactRow>();

        var rowKeys = facts.Select(f => ReadDim(f, rowField)).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var colKeys = facts.Select(f => ReadDim(f, colField)).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        // Dimension assignment chips
        var rowChips = new NodeList(DimensionFields.Length);
        var colChips = new NodeList(DimensionFields.Length);
        for (int i = 0; i < DimensionFields.Length; i++)
        {
            string dim = DimensionFields[i];
            rowChips.Add(BlockParts.PillButton(dim, string.Equals(rowField, dim, StringComparison.Ordinal), () =>
            {
                if (string.Equals(colField, dim, StringComparison.Ordinal))
                {
                    _colField.Value = rowField;
                }
                _rowField.Value = dim;
                _announcement.Value = "Assigned " + dim + " to Rows.";
            }));

            colChips.Add(BlockParts.PillButton(dim, string.Equals(colField, dim, StringComparison.Ordinal), () =>
            {
                if (string.Equals(rowField, dim, StringComparison.Ordinal))
                {
                    _rowField.Value = colField;
                }
                _colField.Value = dim;
                _announcement.Value = "Assigned " + dim + " to Columns.";
            }));
        }

        var builderZones = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-3 gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new UIText("Rows field") { Class = "text-[11px] font-semibold uppercase tracking-wide text-secondary" },
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = rowChips },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new UIText("Columns field") { Class = "text-[11px] font-semibold uppercase tracking-wide text-secondary" },
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = colChips },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new UIText("Values & aggregation") { Class = "text-[11px] font-semibold uppercase tracking-wide text-secondary" },
                        new Div
                        {
                            Class = "flex items-center gap-2 flex-wrap",
                            Children =
                            [
                                new SegmentedControl
                                {
                                    Options = MeasureOptions,
                                    Value = measure,
                                    Size = ControlSize.Small,
                                    OnValueChange = v =>
                                    {
                                        _measure.Value = v;
                                        _announcement.Value = "Switched pivot value to " + v;
                                    },
                                },
                                new SegmentedControl
                                {
                                    Options = AggOptions,
                                    Value = agg,
                                    Size = ControlSize.Small,
                                    OnValueChange = v =>
                                    {
                                        _agg.Value = v;
                                        _announcement.Value = "Changed aggregation to " + v;
                                    },
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        // Compute pivot matrix
        var headerCells = new NodeList(colKeys.Length + 2)
        {
            new Div
            {
                Class = "w-36 shrink-0 px-3 py-2.5 text-xs font-semibold text-secondary",
                Children = [new UIText(rowField + " \\ " + colField)],
            },
        };
        for (int c = 0; c < colKeys.Length; c++)
        {
            headerCells.Add(new Div
            {
                Class = "flex-1 min-w-[96px] px-3 py-2.5 text-right text-xs font-semibold text-secondary",
                Children = [new UIText(colKeys[c])],
            });
        }
        headerCells.Add(new Div
        {
            Class = "w-28 shrink-0 px-3 py-2.5 text-right text-xs font-semibold text-foreground bg-surface-muted/50",
            Children = [new UIText("Row Total")],
        });

        var matrixRows = new NodeList(rowKeys.Length + 2)
        {
            new Div { Class = "flex items-center border-b border-border bg-surface-muted/40", Children = headerCells },
        };

        for (int r = 0; r < rowKeys.Length; r++)
        {
            string rk = rowKeys[r];
            var rowSubset = facts.Where(f => string.Equals(ReadDim(f, rowField), rk, StringComparison.Ordinal)).ToArray();

            var cells = new NodeList(colKeys.Length + 2)
            {
                new Div { Class = "w-36 shrink-0 px-3 py-2.5 text-xs font-semibold text-foreground", Children = [new UIText(rk)] },
            };

            for (int c = 0; c < colKeys.Length; c++)
            {
                string ck = colKeys[c];
                var cellRows = rowSubset.Where(f => string.Equals(ReadDim(f, colField), ck, StringComparison.Ordinal)).ToArray();
                string formatted = cellRows.Length == 0 ? "—" : FormatAgg(Aggregate(cellRows, measure, agg), measure, agg);
                cells.Add(new Div
                {
                    Class = "flex-1 min-w-[96px] px-3 py-2.5 text-right text-xs text-foreground tabular-nums",
                    Children = [new UIText(formatted)],
                });
            }

            string rowTotal = FormatAgg(Aggregate(rowSubset, measure, agg), measure, agg);
            cells.Add(new Div
            {
                Class = "w-28 shrink-0 px-3 py-2.5 text-right text-xs font-semibold text-foreground bg-surface-muted/40 tabular-nums",
                Children = [new UIText(rowTotal)],
            });

            matrixRows.Add(new Div { Class = "flex items-center border-b border-border-subtle", Children = cells });
        }

        // Column totals + grand total footer
        var footerCells = new NodeList(colKeys.Length + 2)
        {
            new Div { Class = "w-36 shrink-0 px-3 py-2.5 text-xs font-semibold text-foreground", Children = [new UIText("Column Total")] },
        };
        for (int c = 0; c < colKeys.Length; c++)
        {
            string ck = colKeys[c];
            var colSubset = facts.Where(f => string.Equals(ReadDim(f, colField), ck, StringComparison.Ordinal)).ToArray();
            footerCells.Add(new Div
            {
                Class = "flex-1 min-w-[96px] px-3 py-2.5 text-right text-xs font-semibold text-foreground tabular-nums",
                Children = [new UIText(FormatAgg(Aggregate(colSubset, measure, agg), measure, agg))],
            });
        }
        footerCells.Add(new Div
        {
            Class = "w-28 shrink-0 px-3 py-2.5 text-right text-xs font-bold text-accent tabular-nums bg-accent-subtle/40",
            Children = [new UIText(FormatAgg(Aggregate(facts, measure, agg), measure, agg))],
        });
        matrixRows.Add(new Div { Class = "flex items-center bg-surface-muted/50", Children = footerCells });

        var swapBtn = BlockParts.PillButton("Swap axes", false, () =>
        {
            string r0 = _rowField.Peek();
            string c0 = _colField.Peek();
            _rowField.Value = c0;
            _colField.Value = r0;
            _announcement.Value = "Swapped Rows and Columns.";
        }, icon: ArcIcons.ArrowUpDown);

        return BlockParts.Shell(
            "arc-block-pivot-builder",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, swapBtn, ArcIcons.Table),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        builderZones,
                        new Div
                        {
                            Class = "rounded-panel border border-border bg-surface overflow-x-auto",
                            Children = [new Div { Class = "min-w-[560px]", Children = matrixRows }],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static string ReadDim(PivotFactRow row, string field) => field switch
    {
        "Plan" => row.Plan,
        "Channel" => row.Channel,
        "Quarter" => row.Quarter,
        _ => row.Region,
    };

    private static double ReadMeasure(PivotFactRow row, string measure) => measure switch
    {
        "deals" => row.Deals,
        "margin" => row.MarginPct,
        _ => row.Revenue,
    };

    private static double Aggregate(IReadOnlyList<PivotFactRow> rows, string measure, string agg)
    {
        if (rows.Count == 0) return 0;
        if (agg == "count") return rows.Count;
        double sum = 0;
        double max = double.NegativeInfinity;
        for (int i = 0; i < rows.Count; i++)
        {
            double v = ReadMeasure(rows[i], measure);
            sum += v;
            if (v > max) max = v;
        }
        return agg switch
        {
            "avg" => sum / rows.Count,
            "max" => max,
            _ => sum,
        };
    }

    private static string FormatAgg(double val, string measure, string agg)
    {
        if (agg == "count") return val.ToString("N0", CultureInfo.InvariantCulture) + " rows";
        return measure switch
        {
            "deals" => val.ToString("N1", CultureInfo.InvariantCulture).Replace(".0", "", StringComparison.Ordinal),
            "margin" => val.ToString("0.0", CultureInfo.InvariantCulture) + "%",
            _ => BlockParts.FormatCurrency(val),
        };
    }

    private static readonly PivotFactRow[] DefaultFacts =
    [
        new("Americas", "Enterprise", "Direct", "Q1", 184_000, 12, 81.2),
        new("Americas", "Enterprise", "Partner", "Q2", 212_000, 14, 79.6),
        new("Americas", "Business", "Self-Serve", "Q1", 96_000, 38, 84.5),
        new("Americas", "Business", "Direct", "Q2", 118_000, 44, 83.1),
        new("Americas", "Starter", "Self-Serve", "Q2", 42_000, 94, 88.0),
        new("EMEA", "Enterprise", "Direct", "Q1", 142_000, 9, 80.4),
        new("EMEA", "Enterprise", "Partner", "Q2", 168_000, 11, 78.2),
        new("EMEA", "Business", "Self-Serve", "Q1", 74_000, 31, 83.8),
        new("EMEA", "Business", "Partner", "Q2", 89_000, 36, 81.9),
        new("EMEA", "Starter", "Self-Serve", "Q1", 31_000, 72, 87.4),
        new("APAC", "Enterprise", "Partner", "Q1", 92_000, 6, 77.5),
        new("APAC", "Enterprise", "Direct", "Q2", 114_000, 8, 79.1),
        new("APAC", "Business", "Self-Serve", "Q1", 58_000, 24, 82.6),
        new("APAC", "Business", "Self-Serve", "Q2", 69_000, 29, 83.4),
        new("APAC", "Starter", "Self-Serve", "Q2", 24_000, 58, 86.2),
    ];
}
