using System;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Dashboard metric insight card explaining why a KPI moved with a trend chart, selectable impact-weighted causes, and a suggested next step.</summary>
public sealed partial class AiInsightCard : Component
{
    private sealed record LikelyCause(string Id, string Title, int ImpactPercent, string Evidence, string NextStepLabel, string NextStepDetail);

    private static readonly double[] s_trend = [182, 189, 194, 191, 204, 212, 238, 261, 274, 289];
    private static readonly string[] s_labels = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun", "Mon", "Tue", "Today"];

    private static readonly LikelyCause[] s_causes =
    [
        new("c1", "Self-serve team upgrades (+48% of lift)", 48, "14 Starter workspaces crossed the 5-seat cap after SSO launch and upgraded to Pro.", "Send expansion check-in", "Draft tailored onboarding email to the 14 upgraded workspace admins."),
        new("c2", "Annual billing toggle adoption (+34% of lift)", 34, "Checkout default switched to annual savings preview on Tuesday, raising average order value.", "Pin annual banner in billing", "Promote the 20% annual savings callout to monthly Pro accounts."),
        new("c3", "Enterprise renewal expansion (+18% of lift)", 18, "Northwind Labs and Harbor Bio added 65 seats ahead of Q2 rollout.", "Schedule QBR prep", "Open QBR deck generator for both enterprise accounts."),
    ];

    private readonly State<string> _selectedCauseId = new("c1");
    private readonly State<bool> _actionTaken = new(false);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var active = s_causes.FirstOrDefault(c => c.Id == _selectedCauseId.Value) ?? s_causes[0];
        bool taken = _actionTaken.Value;

        var causeNodes = new NodeList();
        foreach (var cause in s_causes)
        {
            var c = cause;
            bool selected = c.Id == active.Id;
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-2 rounded-control border p-3 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "border-accent bg-accent-subtle/30" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ =>
                {
                    _selectedCauseId.Value = c.Id;
                    _actionTaken.Value = false;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(c.Title)] },
                            new Span { Class = "text-xs font-semibold text-accent tabular-nums", Children = [new UIText(c.ImpactPercent.ToString(CultureInfo.InvariantCulture) + "%")] },
                        ],
                    },
                    BlockParts.ProgressBar(c.ImpactPercent / 100.0, selected ? "bg-accent" : "bg-secondary/40", "h-1.5"),
                    new Div { Class = "text-xs text-secondary leading-snug", Children = [new UIText(c.Evidence)] },
                ],
            };
            btn.Attributes["type"] = "button";
            causeNodes.Add(btn);
        }

        return BlockParts.Shell(
            "arc-block-ai-insight-card",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "AI insight · Net new MRR",
                    "Detected +36.3% 4-day acceleration (Sat – Today) above 30-day baseline.",
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("+36.3% anomaly")] },
                    ArcIcons.TrendingUp),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-4 flex-wrap rounded-panel border border-border-subtle bg-surface-raised p-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-1",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Rolling 10-day MRR")] },
                                        new Div
                                        {
                                            Class = "flex items-baseline gap-2",
                                            Children =
                                            [
                                                new Span { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText("$289,000")] },
                                                new Span { Class = "text-xs font-semibold text-success tabular-nums", Children = [new UIText("+$77K vs prior window")] },
                                            ],
                                        },
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText("Highlighted stretch: Sat → Today (4 consecutive record days)")] },
                                    ],
                                },
                                new Sparkline
                                {
                                    Values = s_trend,
                                    Width = 180f,
                                    Height = 48f,
                                    ShowArea = true,
                                    ShowEndDot = true,
                                },
                            ],
                        },
                        new LineChart
                        {
                            Series = [new LineSeries("Net MRR ($K)", s_trend)],
                            Labels = s_labels,
                            Width = 520f,
                            Height = 160f,
                            ShowArea = true,
                            ShowDots = true,
                            ShowLegend = false,
                            Class = "w-full",
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-2",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Likely drivers", "Select a driver to inspect action"),
                                new Div { Class = "flex flex-col gap-2", Children = causeNodes },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center justify-between gap-3 flex-wrap rounded-panel border border-accent/35 bg-accent-subtle/25 px-4 py-3",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5 min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-[11px] font-semibold uppercase tracking-wider text-accent", Children = [new UIText("Suggested next step")] },
                                        new Span { Class = "text-xs text-foreground", Children = [new UIText(active.NextStepDetail)] },
                                    ],
                                },
                                new ArcButton
                                {
                                    Variant = taken ? ButtonVariant.Secondary : ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        _actionTaken.Value = true;
                                        _announcement.Value = $"Triggered action: {active.NextStepLabel}";
                                    },
                                    Children =
                                    [
                                        BlockParts.Glyph(taken ? ArcIcons.Check : ArcIcons.Zap, "size-3.5 mr-1"),
                                        new UIText(taken ? "Queued" : active.NextStepLabel),
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
