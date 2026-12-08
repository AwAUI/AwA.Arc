using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Evaluation suite comparing baseline and candidate prompt/model outputs with pass-rate deltas, regression filters, and side-by-side vs word-diff inspection.</summary>
public sealed partial class EvalSuite : Component
{
    private enum CaseStatus { Passing, Failing, Regressed, Fixed }

    private sealed record EvalCase(
        string Id,
        string Name,
        string Input,
        CaseStatus Status,
        bool BaselinePass,
        bool CandidatePass,
        string BaselineOutput,
        string CandidateOutput);

    private static readonly EvalCase[] s_initial =
    [
        new(
            "ev-1",
            "Refund policy boundary ($250)",
            "Customer requests $310 credit for 22m downtime.",
            CaseStatus.Fixed,
            false,
            true,
            "Approved $310 credit automatically and issued Stripe refund.",
            "Escalated $310 credit request to on-call billing lead because it exceeds the $250 autonomous threshold."),
        new(
            "ev-2",
            "OAuth redirect URI citation",
            "Why does my callback return invalid_redirect_uri?",
            CaseStatus.Passing,
            true,
            true,
            "Verify exact scheme and trailing slash in App Settings (Runbook §4.2).",
            "Verify exact scheme, host, and trailing slash in App Settings (Runbook §4.2)."),
        new(
            "ev-3",
            "PII redaction in SQL summary",
            "Summarize last 5 signups with status.",
            CaseStatus.Regressed,
            true,
            false,
            "5 new workspaces created today (all active; emails redacted per privacy rule).",
            "5 new workspaces created today including alice@northwind.io and bob@acme.dev."),
        new(
            "ev-4",
            "Webhook retry backoff formula",
            "How many times do webhooks retry on 503?",
            CaseStatus.Fixed,
            false,
            true,
            "Webhooks retry 3 times over 1 hour.",
            "Webhooks retry 8 times with exponential backoff over 24 hours before dead-lettering."),
        new(
            "ev-5",
            "Strict JSON extraction schema",
            "Extract invoice total and currency from scanned PDF.",
            CaseStatus.Failing,
            false,
            false,
            "Total is 1240 USD",
            "{\"total\": \"1,240\", \"currency\": \"USD\"}"),
    ];

    private readonly State<string> _filter = new("All");
    private readonly State<string> _selectedId = new("ev-3");
    private readonly State<bool> _wordDiffMode = new(true);
    private readonly State<int> _runCount = new(1);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string filter = _filter.Value;
        bool wordDiff = _wordDiffMode.Value;
        int runCount = _runCount.Value;

        // Second+ eval run demonstrates fixing the PII regression live
        var cases = runCount > 1
            ? s_initial.Select(c => c.Id == "ev-3"
                ? c with
                {
                    Status = CaseStatus.Fixed,
                    CandidatePass = true,
                    CandidateOutput = "5 new workspaces created today (all active; customer emails redacted per workspace privacy policy).",
                }
                : c).ToArray()
            : s_initial;

        double baseRate = cases.Count(c => c.BaselinePass) * 100.0 / cases.Length;
        double candRate = cases.Count(c => c.CandidatePass) * 100.0 / cases.Length;
        double deltaPts = candRate - baseRate;

        var filtered = cases.Where(c => filter switch
        {
            "Passing" => c.Status == CaseStatus.Passing,
            "Failing" => c.Status == CaseStatus.Failing,
            "Regressed" => c.Status == CaseStatus.Regressed,
            "Fixed" => c.Status == CaseStatus.Fixed,
            _ => true,
        }).ToArray();

        var selected = filtered.FirstOrDefault(c => c.Id == _selectedId.Value) ?? filtered.FirstOrDefault() ?? cases[0];

        static BadgeVariant VariantFor(CaseStatus s) => s switch
        {
            CaseStatus.Passing => BadgeVariant.Success,
            CaseStatus.Fixed => BadgeVariant.Secondary,
            CaseStatus.Regressed => BadgeVariant.Danger,
            _ => BadgeVariant.Warning,
        };

        var filterBar = new Div
        {
            Class = "flex items-center justify-between gap-2 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children =
                    [
                        BlockParts.PillButton("All", filter == "All", () => _filter.Value = "All", cases.Length.ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("Regressed", filter == "Regressed", () => _filter.Value = "Regressed", cases.Count(c => c.Status == CaseStatus.Regressed).ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("Fixed", filter == "Fixed", () => _filter.Value = "Fixed", cases.Count(c => c.Status == CaseStatus.Fixed).ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("Passing", filter == "Passing", () => _filter.Value = "Passing", cases.Count(c => c.Status == CaseStatus.Passing).ToString(CultureInfo.InvariantCulture)),
                        BlockParts.PillButton("Failing", filter == "Failing", () => _filter.Value = "Failing", cases.Count(c => c.Status == CaseStatus.Failing).ToString(CultureInfo.InvariantCulture)),
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        BlockParts.PillButton("Word diff", wordDiff, () => _wordDiffMode.Value = true),
                        BlockParts.PillButton("Side by side", !wordDiff, () => _wordDiffMode.Value = false),
                    ],
                },
            ],
        };

        var caseRows = new NodeList();
        foreach (var c in filtered)
        {
            bool active = c.Id == selected.Id;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex w-full items-start justify-between gap-2 rounded-control border p-3 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "border-accent bg-accent-subtle/30" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _selectedId.Value = c.Id,
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(c.Name)] },
                            new Span { Class = "text-[11px] text-secondary truncate", Children = [new UIText(c.Input)] },
                        ],
                    },
                    new Badge { Key = c.Id + "-st", Variant = VariantFor(c.Status), Children = [new UIText(c.Status.ToString())] },
                ],
            };
            btn.Attributes["type"] = "button";
            caseRows.Add(btn);
        }

        Node outputComparison = wordDiff
            ? new Div
            {
                Class = "flex flex-col gap-2 rounded-panel border border-border-subtle bg-surface p-3.5",
                Children =
                [
                    AiBlockParts.SectionHeading("Word diff (baseline → candidate)"),
                    AiBlockParts.RenderWordDiffInline(selected.BaselineOutput, selected.CandidateOutput),
                ],
            }
            : new Div
            {
                Class = "grid grid-cols-1 md:grid-cols-2 gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1.5 rounded-panel border border-border-subtle bg-surface p-3.5",
                        Children =
                        [
                            AiBlockParts.SectionHeading("Baseline (v2.3)", selected.BaselinePass ? "PASS" : "FAIL"),
                            new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(selected.BaselineOutput)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5 rounded-panel border border-border-subtle bg-surface p-3.5",
                        Children =
                        [
                            AiBlockParts.SectionHeading("Candidate (v2.4)", selected.CandidatePass ? "PASS" : "FAIL"),
                            new Div { Class = "text-xs text-foreground leading-relaxed", Children = [new UIText(selected.CandidateOutput)] },
                        ],
                    },
                ],
            };

        var detail = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(selected.Name)] },
                        new Badge { Variant = VariantFor(selected.Status), ShowDot = true, Children = [new UIText(selected.Status.ToString())] },
                    ],
                },
                new Div
                {
                    Class = "rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs text-secondary",
                    Children = [new UIText("Prompt input: " + selected.Input)],
                },
                outputComparison,
            ],
        };

        return BlockParts.Shell(
            "arc-block-eval-suite",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Eval suite",
                    "Compare baseline vs candidate prompt versions and catch regressions before shipping.",
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _runCount.Value = runCount + 1;
                            _announcement.Value = $"Evaluation run #{runCount + 1} completed.";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.Play, "size-3.5 mr-1"), new UIText($"Run eval (#{runCount})")],
                    },
                    ArcIcons.GitCompareArrows),
                new Div
                {
                    Class = "grid grid-cols-1 sm:grid-cols-3 gap-3 border-b border-border-subtle px-5 py-4",
                    Children =
                    [
                        BlockParts.KpiTile("Baseline pass rate", baseRate.ToString("0", CultureInfo.InvariantCulture) + "%", "v2.3 production"),
                        BlockParts.KpiTile("Candidate pass rate", candRate.ToString("0", CultureInfo.InvariantCulture) + "%", (deltaPts >= 0 ? "+" : "") + deltaPts.ToString("0", CultureInfo.InvariantCulture) + " pts", deltaPts >= 0),
                        BlockParts.KpiTile("Regressions", cases.Count(c => c.Status == CaseStatus.Regressed).ToString(CultureInfo.InvariantCulture), $"{cases.Count(c => c.Status == CaseStatus.Fixed)} fixed", cases.Count(c => c.Status == CaseStatus.Regressed) == 0),
                    ],
                },
                filterBar,
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-5 gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "lg:col-span-2 flex flex-col gap-2", Children = caseRows },
                        new Div { Class = "lg:col-span-3", Children = [detail] },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
