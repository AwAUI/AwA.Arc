using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Usage metric bar shown inside <see cref="AccountHealth"/>.</summary>
public sealed record AccountUsageMetric(
    string Name,
    double Used,
    double Limit,
    string Unit,
    double DeltaPercent);

/// <summary>Risk signal surfaced for an account in <see cref="AccountHealth"/>.</summary>
public sealed record AccountRiskFlag(
    string Id,
    string Title,
    string Detail,
    BlockStatusTone Severity);

/// <summary>Recommended action with projected health score lift in <see cref="AccountHealth"/>.</summary>
public sealed record AccountRecommendedAction(
    string Id,
    string Title,
    string Owner,
    int ProjectedLift,
    string Effort);

/// <summary>
/// Customer account health block: radial score gauge with health band and weekly trend sparkline,
/// renewal countdown, open tickets, usage meters, risk flags, and toggleable recommended actions
/// that dynamically project the recovered health score.
/// </summary>
public sealed partial class AccountHealth : Component
{
    private readonly State<HashSet<string>> _selectedActions = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string> _announcement = new("");

    public string AccountName { get; set; } = "Northwind Logistics";
    public string Tier { get; set; } = "Enterprise · Annual";
    public double Arr { get; set; } = 184_000;
    public int BaseScore { get; set; } = 64;
    public string RenewalDate { get; set; } = "Nov 18, 2026";
    public int DaysToRenewal { get; set; } = 42;
    public int OpenTickets { get; set; } = 4;
    public int UrgentTickets { get; set; } = 1;
    public IReadOnlyList<double> WeeklyScores { get; set; } = [82, 80, 79, 76, 75, 72, 70, 69, 67, 65, 64, 64];

    public IReadOnlyList<AccountUsageMetric> UsageMetrics { get; set; } =
    [
        new("Active Seats", 148, 200, "seats", -6.4),
        new("API Requests", 8.4, 10.0, "M / mo", 14.2),
        new("Workflow Runs", 31_200, 50_000, "runs", -11.8),
        new("Storage", 412, 500, "GB", 3.1),
    ];

    public IReadOnlyList<AccountRiskFlag> Risks { get; set; } =
    [
        new("exec-sponsor", "Champion left last month", "VP of Operations moved to another division; no new executive sponsor assigned.", BlockStatusTone.Danger),
        new("seat-drop", "Seat utilization dipped 6.4%", "28 licensed seats have been inactive for more than 21 days across EMEA ops.", BlockStatusTone.Warning),
        new("p1-ticket", "P1 webhook timeout open 4d", "Retry queue backlog affecting warehouse sync (#SUP-4821).", BlockStatusTone.Warning),
    ];

    public IReadOnlyList<AccountRecommendedAction> Actions { get; set; } =
    [
        new("ebr", "Schedule executive QBR with new ops lead", "CSM · Hannah Park", 11, "1h"),
        new("fix-p1", "Escalate webhook retry fix to Solutions Eng", "SE · Devon Cole", 9, "Today"),
        new("enablement", "Run EMEA seat reactivation workshop", "Onboarding · Mei Lin", 7, "2d"),
        new("workflows", "Enable automated warehouse alert templates", "CSM · Hannah Park", 5, "30m"),
    ];

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var selected = _selectedActions.Value;
        var actions = Actions ?? Array.Empty<AccountRecommendedAction>();
        var risks = Risks ?? Array.Empty<AccountRiskFlag>();
        var usage = UsageMetrics ?? Array.Empty<AccountUsageMetric>();
        var trend = WeeklyScores ?? Array.Empty<double>();

        int projectedLift = 0;
        for (int i = 0; i < actions.Count; i++)
        {
            if (selected.Contains(actions[i].Id))
            {
                projectedLift += actions[i].ProjectedLift;
            }
        }

        int currentScore = Math.Clamp(BaseScore, 0, 100);
        int projectedScore = Math.Clamp(currentScore + projectedLift, 0, 100);
        (string bandLabel, BlockStatusTone bandTone, Color gaugeColor) = ClassifyScore(projectedScore, tokens);

        var trailing = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Badge
                {
                    Variant = BlockParts.ToBadgeVariant(bandTone),
                    ShowDot = true,
                    Children = [new UIText(bandLabel)],
                },
                new Badge
                {
                    Variant = BadgeVariant.Outline,
                    Children = [new UIText(BlockParts.FormatCurrency(Arr) + " ARR")],
                },
            ],
        };

        // Top summary row: Score Gauge + Sparkline + Renewal & Tickets tiles
        var scoreTrendDelta = trend.Count >= 2 ? trend[^1] - trend[0] : 0;
        var scoreCard = new Div
        {
            Class = "flex flex-col sm:flex-row items-center gap-5 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Gauge
                {
                    Value = projectedScore,
                    Min = 0,
                    Max = 100,
                    Size = 148f,
                    StrokeWidth = 12f,
                    FillColor = gaugeColor,
                    Label = projectedLift > 0
                        ? string.Format(CultureInfo.InvariantCulture, "+{0} projected", projectedLift)
                        : "Health score",
                },
                new Div
                {
                    Class = "flex flex-1 flex-col gap-3 min-w-0 w-full",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 flex-wrap",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children =
                                    [
                                        new UIText("12-week health trajectory") { Class = "text-xs font-medium text-secondary" },
                                        new Div
                                        {
                                            Class = "flex items-baseline gap-2",
                                            Children =
                                            [
                                                new UIText(projectedScore.ToString(CultureInfo.InvariantCulture) + " / 100") { Class = "text-lg font-semibold text-foreground tabular-nums" },
                                                projectedLift > 0
                                                    ? new UIText(string.Format(CultureInfo.InvariantCulture, "from {0} (+{1} pts)", currentScore, projectedLift)) { Class = "text-xs font-medium text-success tabular-nums" }
                                                    : new UIText(string.Format(CultureInfo.InvariantCulture, "{0:+0;-0;0} pts vs 12w ago", scoreTrendDelta)) { Class = scoreTrendDelta >= 0 ? "text-xs font-medium text-success tabular-nums" : "text-xs font-medium text-danger tabular-nums" },
                                            ],
                                        },
                                    ],
                                },
                                new Sparkline
                                {
                                    Values = trend,
                                    Width = 136f,
                                    Height = 40f,
                                    StrokeColor = gaugeColor,
                                    ShowArea = true,
                                    ShowEndDot = true,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-2.5",
                            Children =
                            [
                                BlockParts.KpiTile(
                                    "Renewal",
                                    DaysToRenewal.ToString(CultureInfo.InvariantCulture) + "d left",
                                    RenewalDate,
                                    DaysToRenewal > 60 ? true : (DaysToRenewal < 30 ? false : (bool?)null)),
                                BlockParts.KpiTile(
                                    "Open tickets",
                                    OpenTickets.ToString(CultureInfo.InvariantCulture),
                                    UrgentTickets > 0
                                        ? string.Format(CultureInfo.InvariantCulture, "{0} P1 urgent", UrgentTickets)
                                        : "No urgent issues",
                                    UrgentTickets == 0),
                                BlockParts.KpiTile(
                                    "Recovery plan",
                                    string.Format(CultureInfo.InvariantCulture, "{0}/{1} active", selected.Count, actions.Count),
                                    projectedLift > 0
                                        ? string.Format(CultureInfo.InvariantCulture, "+{0} pts win-back", projectedLift)
                                        : "Toggle actions below",
                                    projectedLift > 0 ? true : (bool?)null),
                            ],
                        },
                    ],
                },
            ],
        };

        // Usage meters column
        var usageRows = new NodeList(usage.Count);
        for (int i = 0; i < usage.Count; i++)
        {
            var m = usage[i];
            double frac = m.Limit > 0 ? Math.Clamp(m.Used / m.Limit, 0, 1) : 0;
            string barTone = frac >= 0.85 ? "bg-warning" : (m.DeltaPercent < -5 ? "bg-danger" : "bg-accent");
            string usedFmt = m.Used >= 1000 ? BlockParts.FormatCompact(m.Used) : m.Used.ToString("0.#", CultureInfo.InvariantCulture);
            string limFmt = m.Limit >= 1000 ? BlockParts.FormatCompact(m.Limit) : m.Limit.ToString("0.#", CultureInfo.InvariantCulture);

            usageRows.Add(new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-xs",
                        Children =
                        [
                            new UIText(m.Name) { Class = "font-medium text-foreground" },
                            new Div
                            {
                                Class = "flex items-center gap-2 tabular-nums",
                                Children =
                                [
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} / {1} {2}", usedFmt, limFmt, m.Unit)) { Class = "text-secondary" },
                                    new UIText(BlockParts.FormatSignedPercent(m.DeltaPercent))
                                    {
                                        Class = m.DeltaPercent >= 0 ? "font-medium text-success" : "font-medium text-danger",
                                    },
                                ],
                            },
                        ],
                    },
                    BlockParts.ProgressBar(frac, barTone, "h-2"),
                ],
            });
        }

        // Risk flags column
        var riskRows = new NodeList(risks.Count);
        for (int i = 0; i < risks.Count; i++)
        {
            var r = risks[i];
            riskRows.Add(new Div
            {
                Class = "flex items-start gap-2.5 rounded-control border border-border bg-surface p-3",
                Children =
                [
                    new Div { Class = BlockParts.Cn("mt-1.5 size-2 shrink-0 rounded-pill", BlockParts.ToneDotClass(r.Severity)) },
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0 flex-1",
                        Children =
                        [
                            new UIText(r.Title) { Class = "text-xs font-semibold text-foreground" },
                            new UIText(r.Detail) { Class = "text-xs text-secondary leading-relaxed" },
                        ],
                    },
                ],
            });
        }

        var middleGrid = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-2 gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new UIText("Usage by metric") { Class = "text-xs font-semibold uppercase tracking-wide text-secondary" },
                                new UIText("30d change") { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-3", Children = usageRows },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new UIText("Active risk flags") { Class = "text-xs font-semibold uppercase tracking-wide text-secondary" },
                                new Badge
                                {
                                    Variant = risks.Count > 0 ? BadgeVariant.Warning : BadgeVariant.Success,
                                    Children = [new UIText(risks.Count.ToString(CultureInfo.InvariantCulture) + " flagged")],
                                },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-2", Children = riskRows },
                    ],
                },
            ],
        };

        // Recommended actions with score recovery projection
        var actionCards = new NodeList(actions.Count);
        for (int i = 0; i < actions.Count; i++)
        {
            var act = actions[i];
            bool isChecked = selected.Contains(act.Id);
            var toggleBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex items-center justify-between gap-3 rounded-control border px-3.5 py-2.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isChecked
                        ? "border-accent bg-accent-subtle/40 text-foreground"
                        : "border-border bg-surface hover:bg-surface-muted text-foreground"),
                OnClick = _ => ToggleAction(act),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = BlockParts.Cn(
                                    "flex size-5 shrink-0 items-center justify-center rounded-control border",
                                    isChecked ? "border-accent bg-accent text-accent-foreground" : "border-border-strong bg-surface"),
                                Children = isChecked ? [BlockParts.Glyph(ArcIcons.Check, "size-3")] : new NodeList(),
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new UIText(act.Title) { Class = "text-xs font-medium text-foreground truncate" },
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · Est. {1}", act.Owner, act.Effort)) { Class = "text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    new Badge
                    {
                        Variant = isChecked ? BadgeVariant.Success : BadgeVariant.Default,
                        Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "+{0} pts", act.ProjectedLift))],
                    },
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-pressed"] = isChecked ? "true" : "false";
            actionCards.Add(toggleBtn);
        }

        var actionsSection = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText("Recommended recovery actions") { Class = "text-xs font-semibold uppercase tracking-wide text-secondary" },
                                new UIText("Toggle playbooks to simulate projected health score recovery.") { Class = "text-xs text-muted" },
                            ],
                        },
                        selected.Count > 0
                            ? BlockParts.PillButton("Clear plan", false, ClearActions)
                            : BlockParts.PillButton("Select all", false, SelectAllActions),
                    ],
                },
                new Div { Class = "grid grid-cols-1 md:grid-cols-2 gap-2.5", Children = actionCards },
            ],
        };

        return BlockParts.Shell(
            "arc-block-account-health",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(AccountName, Tier, trailing, ArcIcons.Heart),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children = [scoreCard, middleGrid, actionsSection],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void ToggleAction(AccountRecommendedAction action)
    {
        var next = new HashSet<string>(_selectedActions.Peek(), StringComparer.Ordinal);
        bool added = next.Add(action.Id);
        if (!added)
        {
            next.Remove(action.Id);
        }
        _selectedActions.Value = next;
        _announcement.Value = added
            ? string.Format(CultureInfo.InvariantCulture, "Added {0} (+{1} points projected).", action.Title, action.ProjectedLift)
            : string.Format(CultureInfo.InvariantCulture, "Removed {0} from recovery plan.", action.Title);
    }

    private void SelectAllActions()
    {
        var next = new HashSet<string>(StringComparer.Ordinal);
        var actions = Actions ?? Array.Empty<AccountRecommendedAction>();
        for (int i = 0; i < actions.Count; i++) next.Add(actions[i].Id);
        _selectedActions.Value = next;
        _announcement.Value = "Selected all recommended recovery actions.";
    }

    private void ClearActions()
    {
        _selectedActions.Value = new HashSet<string>(StringComparer.Ordinal);
        _announcement.Value = "Cleared recovery action selection.";
    }

    private static (string Label, BlockStatusTone Tone, Color Color) ClassifyScore(int score, ArcDesignTokens tokens)
    {
        if (score >= 80) return ("Healthy", BlockStatusTone.Success, tokens.Success);
        if (score >= 60) return ("Watch", BlockStatusTone.Warning, tokens.Warning);
        return ("At risk", BlockStatusTone.Danger, tokens.Danger);
    }
}
