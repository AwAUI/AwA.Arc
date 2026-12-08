using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Browsable gallery of ready-made agents with category filters, highlighted search, sorting, detail inspector, and install/uninstall controls.</summary>
public sealed partial class AgentGallery : Component
{
    private sealed record GalleryAgent(
        string Id,
        string Name,
        string Category,
        string Summary,
        int Installs,
        double Rating,
        string[] Capabilities,
        string[] Permissions,
        string[] SamplePrompts);

    private static readonly GalleryAgent[] s_catalog =
    [
        new(
            "ag-pr-reviewer",
            "PR Architecture Reviewer",
            "Engineering",
            "Audits pull requests for API breaking changes, AOT safety, and missing regression tests.",
            18_400,
            4.9,
            ["Diff-aware static checklist", "Inline patch suggestions", "Test coverage gap detection"],
            ["Read repository contents", "Write PR review comments"],
            ["Audit this PR for trimming hazards", "Summarize risky state mutations in diff"]),
        new(
            "ag-incident-scribe",
            "Incident Scribe",
            "Operations",
            "Synthesizes Slack war rooms, traces, and alerts into live timelines and postmortems.",
            12_900,
            4.8,
            ["Live Slack thread ingestion", "Timeline & root-cause drafting", "Action item assignment"],
            ["Read incident channels", "Read monitoring alerts", "Create postmortem docs"],
            ["Draft executive status update", "Extract all unresolved follow-ups"]),
        new(
            "ag-rev-analyst",
            "Deal Desk Analyst",
            "Revenue",
            "Scores renewal risk, checks contract redlines, and prepares QBR executive decks.",
            9_650,
            4.7,
            ["CRM & call transcript synthesis", "Discount guardrail checks", "QBR narrative generation"],
            ["Read CRM accounts", "Read call transcripts"],
            ["Summarize top 5 renewal risks this quarter", "Compare redlines against standard MSA"]),
        new(
            "ag-docs-librarian",
            "Docs Librarian",
            "Support",
            "Keeps product documentation synced with merged releases and answers customer questions.",
            14_200,
            4.9,
            ["Release diff monitoring", "Stale screenshot & link checks", "Grounded answer drafting"],
            ["Read docs repository", "Open pull requests"],
            ["Find docs impacted by v4.18 release", "Rewrite OAuth setup section for clarity"]),
        new(
            "ag-sec-triager",
            "Dependency Sentinel",
            "Engineering",
            "Triages CVE advisories by checking actual call-graph reachability in your workspace.",
            7_820,
            4.6,
            ["Reachability analysis", "Automated upgrade PRs", "Compliance evidence export"],
            ["Read lockfiles & SBOM", "Open security PRs"],
            ["Check if CVE-2026-1042 is reachable", "Rank critical advisories by exploitability"]),
        new(
            "ag-onboarding-concierge",
            "Onboarding Concierge",
            "Support",
            "Guides new workspace admins through SSO, billing seats, and initial data imports.",
            11_150,
            4.8,
            ["Interactive setup checklists", "Workspace diagnostic checks", "Role recommendation"],
            ["Read workspace config", "Invite link preview"],
            ["Walk me through SAML SSO setup", "Audit current seat allocation"]),
    ];

    private readonly State<string> _category = new("All");
    private readonly State<string> _query = new("");
    private readonly State<string> _sortBy = new("Popular");
    private readonly State<string> _selectedId = new(s_catalog[0].Id);
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly HashSet<string> _installed = new(StringComparer.Ordinal) { "ag-pr-reviewer", "ag-docs-librarian" };

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string category = _category.Value;
        string query = _query.Value;
        string sort = _sortBy.Value;

        var filtered = s_catalog
            .Where(a => category == "All" || a.Category == category)
            .Where(a => string.IsNullOrWhiteSpace(query)
                || a.Name.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                || a.Summary.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                || a.Category.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(a => sort == "Rating" ? a.Rating : a.Installs)
            .ToArray();

        var selected = filtered.FirstOrDefault(a => a.Id == _selectedId.Value) ?? filtered.FirstOrDefault() ?? s_catalog[0];
        bool isInstalled = _installed.Contains(selected.Id);

        var categories = new[] { "All", "Engineering", "Operations", "Revenue", "Support" };
        var catPills = new NodeList();
        foreach (var cat in categories)
        {
            string c = cat;
            catPills.Add(BlockParts.PillButton(c, category == c, () => _category.Value = c));
        }

        var cards = new NodeList();
        foreach (var agent in filtered)
        {
            bool active = agent.Id == selected.Id;
            bool installed = _installed.Contains(agent.Id);
            var card = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-2.5 rounded-panel border p-4 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/30" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _selectedId.Value = agent.Id,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Badge { Key = agent.Id + "-cat", Variant = BadgeVariant.Default, Children = [new UIText(agent.Category)] },
                            installed
                                ? new Badge { Key = agent.Id + "-inst", Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Installed")] }
                                : new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(BlockParts.FormatCompact(agent.Installs) + " installs")] },
                        ],
                    },
                    new Div { Class = "text-sm font-semibold text-foreground", Children = AiBlockParts.HighlightMatches(agent.Name, query) },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = AiBlockParts.HighlightMatches(agent.Summary, query) },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 pt-1 text-[11px] text-muted",
                        Children =
                        [
                            new Span { Children = [new UIText($"★ {agent.Rating.ToString("0.0", CultureInfo.InvariantCulture)}")] },
                            new Span { Children = [new UIText($"{agent.Capabilities.Length} capabilities")] },
                        ],
                    },
                ],
            };
            card.Attributes["type"] = "button";
            cards.Add(card);
        }

        var inspector = new Div
        {
            Class = "flex flex-col gap-4 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-start justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-1",
                            Children =
                            [
                                new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(selected.Category)] },
                                new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText(selected.Name)] },
                                new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(selected.Summary)] },
                            ],
                        },
                    ],
                },
                new ArcButton
                {
                    Variant = isInstalled ? ButtonVariant.Secondary : ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    Class = "w-full",
                    OnClick = _ =>
                    {
                        if (isInstalled)
                        {
                            _installed.Remove(selected.Id);
                            _announcement.Value = $"Uninstalled {selected.Name}.";
                        }
                        else
                        {
                            _installed.Add(selected.Id);
                            _announcement.Value = $"Installed {selected.Name}.";
                        }
                        _revision.Value = _revision.Peek() + 1;
                    },
                    Children =
                    [
                        BlockParts.Glyph(isInstalled ? ArcIcons.Trash2 : ArcIcons.Download, "size-3.5 mr-1.5"),
                        new UIText(isInstalled ? "Uninstall agent" : "Install agent"),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-3",
                    Children =
                    [
                        AiBlockParts.SectionHeading("Capabilities"),
                        .. selected.Capabilities.Select(c => new Div
                        {
                            Class = "flex items-center gap-2 text-xs text-foreground",
                            Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-success shrink-0"), new UIText(c)],
                        }),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-3",
                    Children =
                    [
                        AiBlockParts.SectionHeading("Required permissions"),
                        .. selected.Permissions.Select(p => new Div
                        {
                            Class = "flex items-center gap-2 text-xs text-secondary",
                            Children = [BlockParts.Glyph(ArcIcons.Lock, "size-3.5 text-muted shrink-0"), new UIText(p)],
                        }),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-3",
                    Children =
                    [
                        AiBlockParts.SectionHeading("Sample prompts"),
                        .. selected.SamplePrompts.Select(pr => new Div
                        {
                            Class = "rounded-control border border-border-subtle bg-surface px-2.5 py-1.5 text-xs text-secondary",
                            Children = [new UIText("“" + pr + "”")],
                        }),
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-agent-gallery",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Agent gallery",
                    "Discover ready-made agents, inspect permissions, and install to your workspace.",
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText($"{_installed.Count} installed")] },
                    ArcIcons.LayoutGrid),
                new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = catPills },
                        new Div
                        {
                            Class = "flex items-center gap-2 flex-wrap",
                            Children =
                            [
                                new SearchField
                                {
                                    Value = query,
                                    ValueChanged = v => _query.Value = v,
                                    Placeholder = "Filter agents...",
                                    Size = ControlSize.Small,
                                    Class = "w-48",
                                },
                                BlockParts.PillButton("Popular", sort == "Popular", () => _sortBy.Value = "Popular"),
                                BlockParts.PillButton("Top rated", sort == "Rating", () => _sortBy.Value = "Rating"),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-3 gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "lg:col-span-2 grid grid-cols-1 sm:grid-cols-2 gap-3 content-start", Children = cards },
                        inspector,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
