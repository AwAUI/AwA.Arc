using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.AdvancedCharts;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// User journey <see cref="SankeyFlow"/> with segment switcher (All Users, Organic, Paid, Enterprise)
/// and an interactive step inspector displaying incoming sources, outgoing next steps, and conversion rates.
/// </summary>
public sealed partial class JourneyFlow : Component
{
    private static readonly SegmentedOption[] SegmentOptions =
    [
        new("all", "All Users"),
        new("organic", "Organic"),
        new("paid", "Paid"),
        new("enterprise", "Enterprise"),
    ];

    private static readonly string[] StageColumns = ["Acquisition", "Activation", "Outcome"];

    private readonly State<string> _segment = new("all");
    private readonly State<string> _selectedNodeId = new("signup");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "User journey flow";
    public string Subtitle { get; set; } = "Trace cohorts from acquisition through activation to revenue. Select any step to inspect incoming and outgoing flows.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        string segment = _segment.Value;
        string selectedId = _selectedNodeId.Value;

        var (nodes, links) = BuildSegmentData(segment, tokens);
        var selectedNode = nodes.FirstOrDefault(n => string.Equals(n.Id, selectedId, StringComparison.Ordinal)) ?? nodes[0];

        var incoming = links.Where(l => string.Equals(l.TargetId, selectedNode.Id, StringComparison.Ordinal)).OrderByDescending(l => l.Value).ToArray();
        var outgoing = links.Where(l => string.Equals(l.SourceId, selectedNode.Id, StringComparison.Ordinal)).OrderByDescending(l => l.Value).ToArray();
        double inTotal = incoming.Sum(l => l.Value);
        double outTotal = outgoing.Sum(l => l.Value);
        double nodeVolume = Math.Max(inTotal, outTotal);
        double paidTotal = links.Where(l => string.Equals(l.TargetId, "paid-plan", StringComparison.Ordinal)).Sum(l => l.Value);
        double rootTotal = links.Where(l => nodes.Any(n => n.Column == 0 && string.Equals(n.Id, l.SourceId, StringComparison.Ordinal))).Sum(l => l.Value);
        double overallConversion = rootTotal > 0 ? (paidTotal / rootTotal) * 100.0 : 0;

        var trailing = new SegmentedControl
        {
            Options = SegmentOptions,
            Value = segment,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _segment.Value = v;
                _announcement.Value = "Switched journey segment to " + v;
            },
        };

        // Step selector chips
        var stepChips = new NodeList(nodes.Length);
        for (int i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            bool active = string.Equals(node.Id, selectedNode.Id, StringComparison.Ordinal);
            stepChips.Add(BlockParts.PillButton(node.Label, active, () =>
            {
                _selectedNodeId.Value = node.Id;
                _announcement.Value = "Inspecting step " + node.Label;
            }));
        }

        // Incoming sources breakdown
        var inList = BuildFlowList(incoming, l => FindLabel(nodes, l.SourceId), inTotal, "Entry stage — no upstream sources");
        var outList = BuildFlowList(outgoing, l => FindLabel(nodes, l.TargetId), outTotal, "Terminal stage — no downstream steps");

        var inspector = new Div
        {
            Class = "grid grid-cols-1 md:grid-cols-2 gap-4 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new UIText("Incoming to " + selectedNode.Label) { Class = "text-xs font-semibold text-foreground" },
                                new UIText(BlockParts.FormatCompact(inTotal) + " users") { Class = "text-xs text-muted tabular-nums" },
                            ],
                        },
                        inList,
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new UIText("Outgoing from " + selectedNode.Label) { Class = "text-xs font-semibold text-foreground" },
                                new UIText(BlockParts.FormatCompact(outTotal) + " users") { Class = "text-xs text-muted tabular-nums" },
                            ],
                        },
                        outList,
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-journey-flow",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.GitBranch),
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
                                BlockParts.KpiTile("Cohort volume", BlockParts.FormatCompact(rootTotal), "Entered funnel", true),
                                BlockParts.KpiTile("Converted to paid", BlockParts.FormatCompact(paidTotal), overallConversion.ToString("0.0", CultureInfo.InvariantCulture) + "% end-to-end", overallConversion >= 18),
                                BlockParts.KpiTile("Selected step", selectedNode.Label, BlockParts.FormatCompact(nodeVolume) + " users touched", null),
                            ],
                        },
                        new SankeyFlow
                        {
                            Columns = StageColumns,
                            Nodes = nodes,
                            Links = links,
                            Unit = "users",
                            Height = 270f,
                            Particles = true,
                            ShowParticleToggle = true,
                            OnNodeClick = n =>
                            {
                                _selectedNodeId.Value = n.Id;
                                _announcement.Value = "Selected journey node " + n.Label;
                            },
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 flex-wrap",
                            Children =
                            [
                                new UIText("Inspect step:") { Class = "text-xs font-medium text-secondary mr-1" },
                                .. stepChips,
                            ],
                        },
                        inspector,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static Node BuildFlowList(SankeyLink[] items, Func<SankeyLink, string> labelOf, double total, string emptyText)
    {
        if (items.Length == 0)
        {
            return new Div
            {
                Class = "rounded-control border border-dashed border-border px-3 py-4 text-xs text-muted",
                Children = [new UIText(emptyText)],
            };
        }

        var rows = new NodeList(items.Length);
        for (int i = 0; i < items.Length; i++)
        {
            var l = items[i];
            double share = total > 0 ? l.Value / total : 0;
            rows.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs",
                        Children =
                        [
                            new UIText(labelOf(l)) { Class = "font-medium text-foreground" },
                            new UIText(string.Format(
                                CultureInfo.InvariantCulture,
                                "{0} ({1:0.0}%)",
                                BlockParts.FormatCompact(l.Value),
                                share * 100.0))
                            { Class = "text-secondary tabular-nums" },
                        ],
                    },
                    BlockParts.ProgressBar(share, i == 0 ? "bg-accent" : "bg-series-2", "h-1.5"),
                ],
            });
        }
        return new Div { Class = "flex flex-col gap-2.5", Children = rows };
    }

    private static string FindLabel(SankeyNode[] nodes, string id)
        => nodes.FirstOrDefault(n => string.Equals(n.Id, id, StringComparison.Ordinal))?.Label ?? id;

    private static (SankeyNode[] Nodes, SankeyLink[] Links) BuildSegmentData(string segment, ArcDesignTokens tokens)
    {
        SankeyNode[] nodes =
        [
            new("organic", "Organic Search", 0, tokens.Series1),
            new("paid", "Paid Ads", 0, tokens.Series2),
            new("referral", "Partner Referral", 0, tokens.Series3),
            new("signup", "Workspace Signup", 1, tokens.Accent),
            new("demo", "Guided Demo", 1, tokens.Series4),
            new("paid-plan", "Paid Plan", 2, tokens.Success),
            new("free-tier", "Free Tier", 2, tokens.Series2),
            new("drop", "Dropped Off", 2, tokens.Danger),
        ];

        double sOrg = segment == "organic" ? 1.55 : segment == "paid" ? 0.35 : segment == "enterprise" ? 0.65 : 1.0;
        double sPaid = segment == "paid" ? 1.75 : segment == "organic" ? 0.25 : segment == "enterprise" ? 0.85 : 1.0;
        double sRef = segment == "enterprise" ? 1.95 : 1.0;
        double convBoost = segment == "enterprise" ? 1.45 : segment == "organic" ? 1.15 : 1.0;

        SankeyLink[] links =
        [
            new("organic", "signup", Math.Round(18_400 * sOrg)),
            new("organic", "demo", Math.Round(4_100 * sOrg)),
            new("paid", "signup", Math.Round(11_200 * sPaid)),
            new("paid", "demo", Math.Round(5_600 * sPaid)),
            new("referral", "signup", Math.Round(4_900 * sRef)),
            new("referral", "demo", Math.Round(6_400 * sRef)),

            new("signup", "paid-plan", Math.Round(6_800 * convBoost * (sOrg * 0.5 + sPaid * 0.35 + sRef * 0.15))),
            new("signup", "free-tier", Math.Round(15_200 * (sOrg * 0.5 + sPaid * 0.35 + sRef * 0.15))),
            new("signup", "drop", Math.Round(12_500 * (sOrg * 0.45 + sPaid * 0.45 + sRef * 0.1))),

            new("demo", "paid-plan", Math.Round(8_900 * convBoost * (sRef * 0.5 + sPaid * 0.3 + sOrg * 0.2))),
            new("demo", "free-tier", Math.Round(4_100 * (sRef * 0.4 + sPaid * 0.35 + sOrg * 0.25))),
            new("demo", "drop", Math.Round(3_100 * (sRef * 0.3 + sPaid * 0.45 + sOrg * 0.25))),
        ];

        return (nodes, links);
    }
}
