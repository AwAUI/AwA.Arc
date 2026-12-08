using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>AI-ranked lead scoring workbench with stage tabs, search, score band badges, Fit/Engagement/Intent breakdown, and single or bulk stage actions.</summary>
public sealed partial class LeadScoring : Component
{
    private sealed class LeadEntry
    {
        public string Id { get; init; } = "";
        public string Company { get; init; } = "";
        public string Contact { get; init; } = "";
        public string Stage { get; set; } = "Qualified";
        public int Score { get; init; }
        public int Fit { get; init; }
        public int Engagement { get; init; }
        public int Intent { get; init; }
        public string Signal { get; init; } = "";
    }

    private readonly List<LeadEntry> _leads =
    [
        new() { Id = "ld-1", Company = "Northwind Bio", Contact = "Marcus Vance · VP Eng", Stage = "Qualified", Score = 94, Fit = 96, Engagement = 91, Intent = 95, Signal = "Visited SOC 2 & pricing pages 6 times; invited 4 engineers to sandbox." },
        new() { Id = "ld-2", Company = "Harbor Logistics", Contact = "Priya Nair · Head of Data", Stage = "Qualified", Score = 87, Fit = 88, Engagement = 84, Intent = 89, Signal = "Completed CLI quickstart and ran 120 API calls in staging." },
        new() { Id = "ld-3", Company = "Redwood Media", Contact = "Liam Brooks · Staff Eng", Stage = "Nurture", Score = 68, Fit = 75, Engagement = 62, Intent = 66, Signal = "Downloaded migration guide; awaiting budget cycle confirmation." },
        new() { Id = "ld-4", Company = "Cobalt Retail", Contact = "Hannah Cho · Product Ops", Stage = "Nurture", Score = 59, Fit = 64, Engagement = 58, Intent = 55, Signal = "Attended AI blocks webinar; opened 2 follow-up emails." },
        new() { Id = "ld-5", Company = "Kestrel Hobbies", Contact = "Dan Meyer · Founder", Stage = "Disqualified", Score = 28, Fit = 22, Engagement = 40, Intent = 24, Signal = "Single-seat hobby project outside enterprise volume criteria." },
    ];

    private readonly State<string> _stage = new("All");
    private readonly State<string> _query = new("");
    private readonly State<string> _selectedId = new("ld-1");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly HashSet<string> _checkedIds = new(StringComparer.Ordinal);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string stage = _stage.Value;
        string query = _query.Value;

        var filtered = _leads
            .Where(l => stage == "All" || l.Stage == stage)
            .Where(l => string.IsNullOrWhiteSpace(query)
                || l.Company.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                || l.Contact.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(l => l.Score)
            .ToArray();

        var selected = filtered.FirstOrDefault(l => l.Id == _selectedId.Value) ?? filtered.FirstOrDefault() ?? _leads[0];

        static (string Band, BadgeVariant Variant) ScoreBand(int score) => score switch
        {
            >= 80 => ("Hot", BadgeVariant.Success),
            >= 55 => ("Warm", BadgeVariant.Warning),
            _ => ("Cold", BadgeVariant.Default),
        };

        var stageTabs = new NodeList();
        foreach (var st in new[] { "All", "Qualified", "Nurture", "Disqualified" })
        {
            string s = st;
            int cnt = s == "All" ? _leads.Count : _leads.Count(l => l.Stage == s);
            stageTabs.Add(BlockParts.PillButton(s, stage == s, () => _stage.Value = s, cnt.ToString(CultureInfo.InvariantCulture)));
        }

        var rows = new NodeList();
        foreach (var lead in filtered)
        {
            var l = lead;
            bool isSelected = l.Id == selected.Id;
            bool isChecked = _checkedIds.Contains(l.Id);
            var (band, variant) = ScoreBand(l.Score);

            rows.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex items-center justify-between gap-3 rounded-control border px-3.5 py-2.5 cursor-pointer",
                    isSelected ? "border-accent bg-accent-subtle/30" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _selectedId.Value = l.Id,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "flex size-5 items-center justify-center rounded border border-border bg-surface text-accent cursor-pointer shrink-0",
                                OnClick = _ =>
                                {
                                    if (!_checkedIds.Add(l.Id)) _checkedIds.Remove(l.Id);
                                    _revision.Value = _revision.Peek() + 1;
                                },
                                Children = isChecked ? [BlockParts.Glyph(ArcIcons.Check, "size-3.5")] : new NodeList(),
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(l.Company)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(l.Contact)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            new Badge { Key = l.Id + "-stage", Variant = BadgeVariant.Outline, Children = [new UIText(l.Stage)] },
                            new Badge { Key = l.Id + "-band", Variant = variant, ShowDot = true, Children = [new UIText($"{l.Score} · {band}")] },
                        ],
                    },
                ],
            });
        }

        void MoveStage(IEnumerable<LeadEntry> targets, string nextStage)
        {
            int count = 0;
            foreach (var t in targets)
            {
                t.Stage = nextStage;
                count++;
            }
            _checkedIds.Clear();
            _announcement.Value = $"Moved {count} lead(s) to {nextStage}.";
            _revision.Value = _revision.Peek() + 1;
        }

        var (selBand, selVariant) = ScoreBand(selected.Score);
        var breakdown = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-start justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(selected.Company)] },
                                new Span { Class = "text-xs text-muted", Children = [new UIText(selected.Contact)] },
                            ],
                        },
                        new Badge { Variant = selVariant, ShowDot = true, Children = [new UIText($"{selected.Score}/100 · {selBand}")] },
                    ],
                },
                FactorBar("ICP Fit", selected.Fit, "bg-accent"),
                FactorBar("Product Engagement", selected.Engagement, "bg-success"),
                FactorBar("Buying Intent", selected.Intent, "bg-warning"),
                new Div
                {
                    Class = "rounded-control border border-border-subtle bg-surface p-3 text-xs text-secondary leading-relaxed",
                    Children = [new UIText("Key AI signal: " + selected.Signal)],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap pt-1",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => MoveStage([selected], "Qualified"),
                            Children = [new UIText("Qualify")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => MoveStage([selected], "Nurture"),
                            Children = [new UIText("Nurture")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => MoveStage([selected], "Disqualified"),
                            Children = [new UIText("Disqualify")],
                        },
                    ],
                },
            ],
        };

        var bulkBar = _checkedIds.Count > 0
            ? new Node[]
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap rounded-control border border-accent/40 bg-accent-subtle/25 px-3.5 py-2 text-xs",
                    Children =
                    [
                        new Span { Class = "font-medium text-foreground", Children = [new UIText($"{_checkedIds.Count} leads selected")] },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => MoveStage(_leads.Where(l => _checkedIds.Contains(l.Id)), "Qualified"),
                                    Children = [new UIText("Move to Qualified")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => MoveStage(_leads.Where(l => _checkedIds.Contains(l.Id)), "Nurture"),
                                    Children = [new UIText("Move to Nurture")],
                                },
                            ],
                        },
                    ],
                },
            }
            : Array.Empty<Node>();

        return BlockParts.Shell(
            "arc-block-lead-scoring",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Lead scoring",
                    "AI-ranked accounts with transparent fit, engagement, and intent scoring.",
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText($"{_leads.Count(l => l.Stage == "Qualified")} qualified")] },
                    ArcIcons.ChartBar),
                new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = stageTabs },
                        new SearchField
                        {
                            Value = query,
                            ValueChanged = v => _query.Value = v,
                            Placeholder = "Search accounts...",
                            Size = ControlSize.Small,
                            Class = "w-48",
                        },
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-5 gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "lg:col-span-3 flex flex-col gap-2",
                            Children = [.. bulkBar, .. rows],
                        },
                        new Div { Class = "lg:col-span-2", Children = [breakdown] },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static Div FactorBar(string label, int score, string barClass) => new()
    {
        Class = "flex flex-col gap-1",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between text-xs",
                Children =
                [
                    new Span { Class = "text-secondary", Children = [new UIText(label)] },
                    new Span { Class = "font-semibold text-foreground tabular-nums", Children = [new UIText(score.ToString(CultureInfo.InvariantCulture) + "/100")] },
                ],
            },
            BlockParts.ProgressBar(score / 100.0, barClass, "h-1.5"),
        ],
    };
}
