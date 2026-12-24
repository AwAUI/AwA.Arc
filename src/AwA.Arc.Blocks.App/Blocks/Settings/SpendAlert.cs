using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Budget & spend alerts card: current spend vs budget & pace, progress bar with threshold ticks, threshold editor, and over-threshold warning.</summary>
public sealed partial class SpendAlert : Component
{
    public sealed record AlertRule(string Id, int Percent, string Channel, bool Enabled);

    private readonly State<double> _budget = new(1000);
    private readonly State<double> _currentSpend = new(820);
    private readonly State<List<AlertRule>> _rules = new(
    [
        new("a1", 50, "Email", true),
        new("a2", 80, "Email + Slack", true),
        new("a3", 100, "Email + Slack + Webhook", true),
    ]);
    private readonly State<string> _newPct = new("90");
    private readonly State<string?> _ruleError = new((string?)null);
    private int _seq = 4;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        double budget = Math.Max(100, _budget.Value);
        double spend = _currentSpend.Value;
        double ratio = Math.Clamp(spend / budget, 0, 1);
        int spendPct = (int)Math.Round(ratio * 100.0, MidpointRounding.AwayFromZero);
        var rules = _rules.Value;

        var crossed = rules.Where(r => r.Enabled && spendPct >= r.Percent).OrderByDescending(r => r.Percent).FirstOrDefault();

        var header = BlockParts.HeaderBar(
            "Monthly spend alert",
            "Track metered usage against your monthly budget and trigger alerts",
            new Badge
            {
                Variant = crossed is not null ? BadgeVariant.Warning : BadgeVariant.Success,
                ShowDot = true,
                Children = [new UIText(spendPct.ToString(CultureInfo.InvariantCulture) + "% of budget")],
            },
            ArcIcons.Bell);

        // Progress bar with threshold ticks
        var barChildren = new NodeList();
        var fill = new Div
        {
            Class = BlockParts.Cn("arc-block-bar h-full rounded-pill", spendPct >= 95 ? "bg-danger" : crossed is not null ? "bg-warning" : "bg-accent"),
        };
        fill.Style = "width: " + (ratio * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        barChildren.Add(fill);

        foreach (var r in rules)
        {
            if (!r.Enabled) continue;
            var tick = new Div { Class = "absolute top-0 bottom-0 w-0.5 bg-foreground/60" };
            tick.Style = "left: " + Math.Clamp(r.Percent, 1, 99).ToString(CultureInfo.InvariantCulture) + "%";
            barChildren.Add(tick);
        }

        var meter = new Div
        {
            Class = "relative h-3 w-full overflow-hidden rounded-pill bg-surface-muted",
            Children = barChildren,
        };

        var ruleRows = new NodeList();
        foreach (var rule in rules.OrderBy(r => r.Percent))
        {
            string rid = rule.Id;
            bool triggered = rule.Enabled && spendPct >= rule.Percent;
            ruleRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-b border-border-subtle py-2.5 last:border-b-0 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5",
                        Children =
                        [
                            new Switch
                            {
                                Key = "en-" + rid,
                                Checked = rule.Enabled,
                                CheckedChanged = v => _rules.Value = rules.Select(x => string.Equals(x.Id, rid, StringComparison.Ordinal) ? x with { Enabled = v } : x).ToList(),
                                Rest = new AttributeDictionary { ["aria-label"] = "Toggle " + rule.Percent.ToString(CultureInfo.InvariantCulture) + "% alert" },
                            },
                            new Span { Class = "text-xs font-semibold text-foreground tabular-nums", Children = [new UIText(rule.Percent.ToString(CultureInfo.InvariantCulture) + "% (" + BlockParts.FormatCurrency(budget * rule.Percent / 100.0) + ")")] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText(rule.Channel)] },
                            triggered ? new Badge { Key = "tr-" + rid, Variant = BadgeVariant.Warning, Children = [new UIText("Triggered")] } : new Span(),
                        ],
                    },
                    new ArcButton
                    {
                        Key = "del-" + rid,
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _rules.Value = rules.Where(x => !string.Equals(x.Id, rid, StringComparison.Ordinal)).ToList(),
                        Rest = new AttributeDictionary { ["aria-label"] = "Remove " + rule.Percent.ToString(CultureInfo.InvariantCulture) + "% alert" },
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5 text-muted")],
                    },
                ],
            });
        }

        var content = new NodeList
        {
            new Div
            {
                Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                Children =
                [
                    BlockParts.KpiTile("Current spend", BlockParts.FormatCurrency(spend)),
                    BlockParts.KpiTile("Monthly budget", BlockParts.FormatCurrency(budget)),
                    BlockParts.KpiTile("Projected cycle", BlockParts.FormatCurrency(spend * 1.18), "+18% pace", positive: spend * 1.18 <= budget),
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-2",
                Children =
                [
                    meter,
                    new Slider
                    {
                        Value = budget,
                        Min = 500,
                        Max = 3000,
                        Step = 100,
                        ShowValue = true,
                        ValueChanged = v => _budget.Value = v,
                    },
                ],
            },
        };

        if (crossed is not null)
        {
            content.Add(new Alert
            {
                Tone = AlertTone.Warning,
                Title = "Spend crossed your " + crossed.Percent.ToString(CultureInfo.InvariantCulture) + "% threshold",
                Description = "Current spend (" + BlockParts.FormatCurrency(spend) + ") triggered " + crossed.Channel + " notifications.",
            });
        }

        content.Add(new Div
        {
            Class = "flex flex-col rounded-panel border border-border bg-surface-raised px-4 py-2",
            Children =
            [
                new Div { Class = "py-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Alert thresholds")] },
                new Div { Class = "flex flex-col", Children = ruleRows },
            ],
        });

        var addSection = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-2 flex-wrap",
                Children =
                [
                    new ArcInput
                    {
                        Value = _newPct.Value,
                        ValueChanged = v => { _newPct.Value = v; _ruleError.Value = null; },
                        OnSubmit = _ => AddRule(),
                        Invalid = !string.IsNullOrEmpty(_ruleError.Value),
                        Placeholder = "Threshold % (5–100)",
                        Size = ControlSize.Small,
                        Class = "w-40",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => AddRule(),
                        Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Add threshold")],
                    },
                ],
            },
        };
        if (!string.IsNullOrEmpty(_ruleError.Value))
        {
            addSection.Add(new Div { Class = "text-xs text-danger", Children = [new UIText(_ruleError.Value)] });
        }
        content.Add(new Div { Class = "flex flex-col gap-1.5", Children = addSection });

        return BlockParts.Shell(
            "arc-block-spend-alert",
            Class,
            Rest,
            [
                header,
                new Div { Class = "flex flex-col gap-4 p-5", Children = content },
                new BlockAnnouncer { Message = !string.IsNullOrEmpty(_ruleError.Value) ? _ruleError.Value : (crossed is not null ? "Budget alert threshold crossed" : null) },
            ]);
    }

    private void AddRule()
    {
        if (!int.TryParse(_newPct.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int pct) || pct < 5 || pct > 100)
        {
            _ruleError.Value = "Enter a whole percentage between 5 and 100.";
            return;
        }
        if (_rules.Value.Any(r => r.Percent == pct))
        {
            _ruleError.Value = "An alert at " + pct.ToString(CultureInfo.InvariantCulture) + "% already exists.";
            return;
        }
        _ruleError.Value = null;
        int id = ++_seq;
        var next = new List<AlertRule>(_rules.Value)
        {
            new("a" + id.ToString(CultureInfo.InvariantCulture), pct, "Email + Slack", true),
        };
        _rules.Value = next;
    }
}
