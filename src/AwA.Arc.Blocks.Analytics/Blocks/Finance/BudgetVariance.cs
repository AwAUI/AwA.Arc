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

/// <summary>Sub-line budget item revealed when expanding a department row in <see cref="BudgetVariance"/>.</summary>
public sealed record BudgetLineItem(string Name, double Budget, double Actual);

/// <summary>Department budget vs actual spend record in <see cref="BudgetVariance"/>.</summary>
public sealed record BudgetDepartment(string Id, string Name, string Owner, double Budget, double Actual, IReadOnlyList<BudgetLineItem> LineItems);

/// <summary>
/// Finance budget vs actual variance block: department bullet charts on one shared scale,
/// signed dollar &amp; percentage variances, period switcher (Q1/Q2/Q3/Q4/FY),
/// expandable budget line items per department, and a grand total row.
/// </summary>
public sealed partial class BudgetVariance : Component
{
    private static readonly SegmentedOption[] PeriodOptions =
    [
        new("q1", "Q1"),
        new("q2", "Q2"),
        new("q3", "Q3"),
        new("q4", "Q4"),
        new("fy", "FY26"),
    ];

    private readonly State<string> _period = new("q2");
    private readonly State<HashSet<string>> _expanded = new(() => new HashSet<string>(["eng"], StringComparer.Ordinal));
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Department budget variance";
    public string Subtitle { get; set; } = "Actual spend against plan on a shared bullet scale. Click any department to inspect line items.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string period = _period.Value;
        var expanded = _expanded.Value;
        var departments = BuildPeriodDepartments(period);

        double maxScale = departments.Max(d => Math.Max(d.Budget, d.Actual)) * 1.12;
        if (maxScale <= 0) maxScale = 1;

        double totalBudget = departments.Sum(d => d.Budget);
        double totalActual = departments.Sum(d => d.Actual);
        double totalVar = totalActual - totalBudget;
        double totalVarPct = totalBudget > 0 ? (totalVar / totalBudget) * 100.0 : 0;

        var trailing = new SegmentedControl
        {
            Options = PeriodOptions,
            Value = period,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _period.Value = v;
                _announcement.Value = "Switched budget variance period to " + v.ToUpperInvariant();
            },
        };

        var rows = new NodeList(departments.Length + 1);
        for (int i = 0; i < departments.Length; i++)
        {
            var dept = departments[i];
            bool isOpen = expanded.Contains(dept.Id);
            double variance = dept.Actual - dept.Budget;
            double variancePct = dept.Budget > 0 ? (variance / dept.Budget) * 100.0 : 0;
            bool overBudget = variance > 0;

            Color barColor = overBudget ? tokens.Danger : tokens.Series1;
            Color trackColor = tokens.SurfaceMuted;
            Color targetColor = tokens.Foreground;

            var bullet = new DrawingSurface(ctx =>
            {
                var dc = ctx.DrawingContext;
                var bounds = ctx.ContentBox;
                if (bounds.Width <= 4f || bounds.Height <= 4f) return;
                float h = bounds.Height;
                float barY = bounds.Top + (h - 12f) * 0.5f;
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, barY, bounds.Width, 12f), 6f), trackColor);

                float actualW = MathF.Max(2f, (float)(dept.Actual / maxScale) * bounds.Width);
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, barY + 2f, actualW, 8f), 4f), barColor);

                float targetX = bounds.Left + (float)(dept.Budget / maxScale) * bounds.Width;
                dc.DrawLine(new Point(targetX, bounds.Top + 2f), new Point(targetX, bounds.Bottom - 2f), targetColor, new Stroke(2.2f, StrokeCap.Round));
            })
            {
                Width = 260f,
                Height = 28f,
                ClipToBounds = true,
                Style = "width: 100%; height: 28px;",
                Class = "block select-none",
            };

            string deptIdCap = dept.Id;
            string deptNameCap = dept.Name;
            var headerBtn = new UIButton
            {
                Class = "grid grid-cols-1 md:grid-cols-[180px_1fr_110px_110px_130px] items-center gap-3 w-full px-4 py-3 text-left bg-transparent border-0 cursor-pointer hover:bg-surface-muted/60 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => ToggleDept(deptIdCap, deptNameCap),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            BlockParts.Glyph(isOpen ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3.5 text-muted shrink-0"),
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(dept.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(dept.Owner) { Class = "text-[11px] text-muted truncate" },
                                ],
                            },
                        ],
                    },
                    bullet,
                    new Div
                    {
                        Class = "text-right text-xs text-secondary tabular-nums",
                        Children = [new UIText(BlockParts.FormatCurrency(dept.Budget))],
                    },
                    new Div
                    {
                        Class = "text-right text-xs font-semibold text-foreground tabular-nums",
                        Children = [new UIText(BlockParts.FormatCurrency(dept.Actual))],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-end gap-1.5 tabular-nums",
                        Children =
                        [
                            new UIText((variance >= 0 ? "+" : "") + BlockParts.FormatCurrency(variance))
                            {
                                Class = overBudget ? "text-xs font-semibold text-danger" : "text-xs font-semibold text-success",
                            },
                            new Badge
                            {
                                Variant = overBudget ? BadgeVariant.Danger : BadgeVariant.Success,
                                Children = [new UIText(BlockParts.FormatSignedPercent(variancePct))],
                            },
                        ],
                    },
                ],
            };
            headerBtn.Attributes["type"] = "button";
            headerBtn.Attributes["aria-expanded"] = isOpen ? "true" : "false";

            var deptChildren = new NodeList { headerBtn };
            if (isOpen)
            {
                var lineRows = new NodeList(dept.LineItems.Count);
                for (int j = 0; j < dept.LineItems.Count; j++)
                {
                    var item = dept.LineItems[j];
                    double lv = item.Actual - item.Budget;
                    double lpct = item.Budget > 0 ? (lv / item.Budget) * 100.0 : 0;
                    lineRows.Add(new Div
                    {
                        Class = "grid grid-cols-1 md:grid-cols-[180px_1fr_110px_110px_130px] items-center gap-3 px-4 py-2 text-xs border-t border-border-subtle/60",
                        Children =
                        [
                            new Div { Class = "pl-6 text-secondary truncate", Children = [new UIText(item.Name)] },
                            BlockParts.ProgressBar(item.Budget > 0 ? Math.Min(1.0, item.Actual / item.Budget) : 0, lv > 0 ? "bg-danger" : "bg-accent", "h-1.5"),
                            new Div { Class = "text-right text-muted tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(item.Budget))] },
                            new Div { Class = "text-right text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(item.Actual))] },
                            new Div
                            {
                                Class = BlockParts.Cn("text-right font-medium tabular-nums", lv > 0 ? "text-danger" : "text-success"),
                                Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0}{1} ({2})", lv >= 0 ? "+" : "", BlockParts.FormatCurrency(lv), BlockParts.FormatSignedPercent(lpct)))],
                            },
                        ],
                    });
                }

                deptChildren.Add(new Div
                {
                    Class = "bg-surface-muted/35 pb-1",
                    Children = lineRows,
                });
            }

            rows.Add(new Div
            {
                Class = "border-b border-border-subtle",
                Children = deptChildren,
            });
        }

        // Grand total footer row
        rows.Add(new Div
        {
            Class = "grid grid-cols-1 md:grid-cols-[180px_1fr_110px_110px_130px] items-center gap-3 px-4 py-3.5 bg-surface-muted/60",
            Children =
            [
                new UIText("Grand Total") { Class = "text-xs font-bold text-foreground" },
                new UIText("Vertical tick = planned budget · Bar = actual spend") { Class = "text-[11px] text-muted" },
                new Div { Class = "text-right text-xs font-semibold text-secondary tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(totalBudget))] },
                new Div { Class = "text-right text-xs font-bold text-foreground tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(totalActual))] },
                new Div
                {
                    Class = "flex items-center justify-end gap-1.5 tabular-nums",
                    Children =
                    [
                        new UIText((totalVar >= 0 ? "+" : "") + BlockParts.FormatCurrency(totalVar))
                        {
                            Class = totalVar > 0 ? "text-xs font-bold text-danger" : "text-xs font-bold text-success",
                        },
                        new Badge
                        {
                            Variant = totalVar > 0 ? BadgeVariant.Danger : BadgeVariant.Success,
                            Children = [new UIText(BlockParts.FormatSignedPercent(totalVarPct))],
                        },
                    ],
                },
            ],
        });

        var tableHeader = new Div
        {
            Class = "hidden md:grid md:grid-cols-[180px_1fr_110px_110px_130px] items-center gap-3 px-4 py-2.5 border-b border-border bg-surface-muted/40 text-[11px] font-semibold uppercase tracking-wide text-secondary",
            Children =
            [
                new UIText("Department"),
                new UIText("Actual vs Budget (shared scale)"),
                new Div { Class = "text-right", Children = [new UIText("Budget")] },
                new Div { Class = "text-right", Children = [new UIText("Actual")] },
                new Div { Class = "text-right", Children = [new UIText("Variance")] },
            ],
        };

        return BlockParts.Shell(
            "arc-block-budget-variance",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.DollarSign),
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
                                BlockParts.KpiTile("Total plan (" + period.ToUpperInvariant() + ")", BlockParts.FormatCurrency(totalBudget), "Approved operating budget", null),
                                BlockParts.KpiTile("Actual spend", BlockParts.FormatCurrency(totalActual), ((totalActual / Math.Max(1, totalBudget)) * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "% utilized", totalActual <= totalBudget),
                                BlockParts.KpiTile("Net variance", (totalVar >= 0 ? "+" : "") + BlockParts.FormatCurrency(totalVar), BlockParts.FormatSignedPercent(totalVarPct) + (totalVar > 0 ? " over plan" : " under plan"), totalVar <= 0),
                            ],
                        },
                        new Div
                        {
                            Class = "rounded-panel border border-border bg-surface overflow-hidden",
                            Children = [tableHeader, .. rows],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void ToggleDept(string id, string name)
    {
        var next = new HashSet<string>(_expanded.Peek(), StringComparer.Ordinal);
        bool opened = next.Add(id);
        if (!opened) next.Remove(id);
        _expanded.Value = next;
        _announcement.Value = (opened ? "Expanded " : "Collapsed ") + name + " line items.";
    }

    private static BudgetDepartment[] BuildPeriodDepartments(string period)
    {
        double m = period switch { "q1" => 0.94, "q3" => 1.04, "q4" => 1.10, "fy" => 4.0, _ => 1.0 };
        double drift = period switch { "q1" => 0.98, "q3" => 1.03, "q4" => 1.05, "fy" => 1.01, _ => 1.0 };

        return
        [
            new("eng", "Engineering & Cloud", "VP Engineering", Math.Round(420_000 * m), Math.Round(448_000 * m * drift),
            [
                new("GPU & Compute Clusters", Math.Round(180_000 * m), Math.Round(204_000 * m * drift)),
                new("Core Payroll & Contractors", Math.Round(190_000 * m), Math.Round(192_000 * m)),
                new("Observability & CI Tooling", Math.Round(50_000 * m), Math.Round(52_000 * m)),
            ]),
            new("mkt", "Growth & Marketing", "CMO", Math.Round(260_000 * m), Math.Round(238_000 * m * drift),
            [
                new("Paid Acquisition", Math.Round(140_000 * m), Math.Round(126_000 * m * drift)),
                new("Field Events & Sponsorships", Math.Round(75_000 * m), Math.Round(70_000 * m)),
                new("Brand & Content Studio", Math.Round(45_000 * m), Math.Round(42_000 * m)),
            ]),
            new("sales", "Sales & Partnerships", "CRO", Math.Round(310_000 * m), Math.Round(324_000 * m * drift),
            [
                new("AE & SE Commissions", Math.Round(175_000 * m), Math.Round(191_000 * m * drift)),
                new("Travel & Customer Dinners", Math.Round(65_000 * m), Math.Round(63_000 * m)),
                new("Enablement & CRM", Math.Round(70_000 * m), Math.Round(70_000 * m)),
            ]),
            new("ops", "G&A and Security", "CFO", Math.Round(185_000 * m), Math.Round(171_000 * m),
            [
                new("SOC2 & Pen-Testing", Math.Round(55_000 * m), Math.Round(51_000 * m)),
                new("Legal & Compliance", Math.Round(75_000 * m), Math.Round(68_000 * m)),
                new("Workplace & IT", Math.Round(55_000 * m), Math.Round(52_000 * m)),
            ]),
        ];
    }
}
