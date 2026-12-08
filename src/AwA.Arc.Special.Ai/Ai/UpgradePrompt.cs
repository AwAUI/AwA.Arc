using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Billing cadence toggle for <see cref="UpgradePrompt"/>.</summary>
public enum UpgradePromptInterval
{
    Monthly,
    Yearly,
}

/// <summary>Presentation state of <see cref="UpgradePrompt"/>.</summary>
public enum UpgradePromptState
{
    Offer,
    Processing,
    Success,
    Reminder,
}

/// <summary>Plan unlock bullet shown inside <see cref="UpgradePrompt"/>.</summary>
public sealed record UpgradePromptFeature(string Id, string Label);

/// <summary>Target plan details offered by <see cref="UpgradePrompt"/>.</summary>
public sealed record UpgradePromptPlan(
    string Name,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    double NewLimit,
    IReadOnlyList<UpgradePromptFeature> Features,
    string CurrencySymbol = "$");

/// <summary>
/// Quota-limit upgrade card with live usage progress meter, monthly/yearly billing toggle with
/// automatic savings badge, unlock feature list, and Offer → Processing → Success / Reminder flow.
/// </summary>
public sealed partial class UpgradePrompt : Component
{
    private static readonly UpgradePromptPlan s_defaultPlan = new(
        "Pro",
        24m,
        19m,
        2000.0,
        [
            new("f-1", "2,000 AI credits every month"),
            new("f-2", "Priority frontier reasoning models"),
            new("f-3", "Unlimited workspace workflows & webhooks"),
        ]);

    private readonly State<UpgradePromptInterval> _interval = new(UpgradePromptInterval.Yearly);
    private readonly State<UpgradePromptState> _state = new(UpgradePromptState.Offer);
    private IDisposable? _timer;

    public double Used { get; set; } = 480.0;
    public double Limit { get; set; } = 500.0;
    public string Unit { get; set; } = "AI credits";
    public string ResetsOn { get; set; } = "Nov 1";
    public UpgradePromptPlan? Plan { get; set; }
    public Action<UpgradePromptInterval>? OnIntervalChanged { get; set; }
    public Action<UpgradePromptPlan, UpgradePromptInterval>? OnUpgrade { get; set; }
    public Action? OnDismiss { get; set; }
    public Action? OnContinue { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var plan = Plan ?? s_defaultPlan;
        var interval = _interval.Value;
        var state = _state.Value;

        double activeLimit = state == UpgradePromptState.Success ? Math.Max(Limit, plan.NewLimit) : Math.Max(1.0, Limit);
        int usedPct = (int)Math.Clamp(Math.Round((Used / activeLimit) * 100.0), 0.0, 100.0);
        bool nearLimit = usedPct >= 85 && state != UpgradePromptState.Success;

        var meter = new Div
        {
            Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface-muted/40 p-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 text-xs",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{Used:0} / {activeLimit:0} {Unit}"))
                        {
                            Class = "font-semibold tabular-nums text-foreground",
                        },
                        new UIText(state == UpgradePromptState.Success ? "Limit expanded" : FormattableString.Invariant($"Resets {ResetsOn}"))
                        {
                            Class = ArcSpecialAiParts.Cn("text-[11px]", state == UpgradePromptState.Success ? "text-success font-medium" : "text-muted"),
                        },
                    ],
                },
                new Div
                {
                    Class = "h-2 w-full overflow-hidden rounded-pill bg-control-track",
                    Children =
                    [
                        new Div
                        {
                            Class = ArcSpecialAiParts.Cn(
                                "h-full rounded-pill transition-[width] duration-300",
                                state == UpgradePromptState.Success ? "bg-success" : nearLimit ? "bg-warning" : "bg-accent"),
                            Style = FormattableString.Invariant($"width: {usedPct}%;"),
                        },
                    ],
                },
            ],
        };
        meter.Attributes["data-slot"] = "arc-upgrade-prompt-meter";

        if (state == UpgradePromptState.Reminder)
        {
            var reopenBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => _state.Value = UpgradePromptState.Offer,
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent"), new UIText("See " + plan.Name + " again")],
            };
            reopenBtn.Attributes["type"] = "button";
            reopenBtn.Attributes["data-slot"] = "arc-upgrade-prompt-reopen";

            return ArcSpecialAiParts.Style(
                new Div
                {
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"Your {Unit} reset on {ResetsOn}."))
                        {
                            Class = "text-xs font-medium text-foreground",
                        },
                        meter,
                        reopenBtn,
                    ],
                },
                "arc-upgrade-prompt",
                "flex w-full max-w-[400px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
                Class,
                Rest);
        }

        if (state == UpgradePromptState.Success)
        {
            var contBtn = new UIButton
            {
                Class = "inline-flex items-center justify-center gap-1.5 rounded-control bg-accent px-3.5 py-2 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
                OnClick = _ =>
                {
                    _state.Value = UpgradePromptState.Offer;
                    OnContinue?.Invoke();
                },
                Children = [new UIText("Continue"), ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
            };
            contBtn.Attributes["type"] = "button";
            contBtn.Attributes["data-slot"] = "arc-upgrade-prompt-continue";

            return ArcSpecialAiParts.Style(
                new Div
                {
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 text-sm font-semibold text-success",
                            Children =
                            [
                                ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0"),
                                new UIText("Welcome to " + plan.Name),
                            ],
                        },
                        new UIText(FormattableString.Invariant($"Your workspace now has {plan.NewLimit:0} {Unit} per month."))
                        {
                            Class = "text-xs text-muted",
                        },
                        meter,
                        contBtn,
                    ],
                },
                "arc-upgrade-prompt",
                "flex w-full max-w-[400px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
                Class,
                Rest);
        }

        decimal unitPrice = interval == UpgradePromptInterval.Yearly ? plan.YearlyPrice : plan.MonthlyPrice;
        int savePct = plan.MonthlyPrice > 0m
            ? (int)Math.Round((double)((plan.MonthlyPrice - plan.YearlyPrice) / plan.MonthlyPrice) * 100.0)
            : 0;

        var billingToggle = new Div
        {
            Class = "inline-flex items-center rounded-control border border-border-subtle bg-surface-muted/60 p-0.5",
            Children =
            [
                IntervalButton(UpgradePromptInterval.Monthly, "Monthly", interval),
                IntervalButton(UpgradePromptInterval.Yearly, savePct > 0 ? FormattableString.Invariant($"Yearly (-{savePct}%)") : "Yearly", interval),
            ],
        };
        billingToggle.Attributes["data-slot"] = "arc-upgrade-prompt-interval";

        var priceRow = new Div
        {
            Class = "flex items-baseline justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-baseline gap-1",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{plan.CurrencySymbol}{unitPrice:0}"))
                        {
                            Class = "text-2xl font-bold tabular-nums text-foreground",
                        },
                        new UIText("/ month") { Class = "text-xs text-muted" },
                    ],
                },
                billingToggle,
            ],
        };

        var featureList = new Div { Class = "flex flex-col gap-1.5" };
        for (int i = 0; i < plan.Features.Count; i++)
        {
            featureList.Children.Add(new Div
            {
                Class = "flex items-center gap-2 text-xs text-secondary",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent"),
                    new UIText(plan.Features[i].Label),
                ],
            });
        }

        bool busy = state == UpgradePromptState.Processing;

        var laterBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "flex-1 rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors",
                busy ? "opacity-50 pointer-events-none" : "cursor-pointer"),
            OnClick = _ =>
            {
                _state.Value = UpgradePromptState.Reminder;
                OnDismiss?.Invoke();
            },
            Children = [new UIText("Maybe later")],
        };
        laterBtn.Attributes["type"] = "button";
        laterBtn.Attributes["data-slot"] = "arc-upgrade-prompt-dismiss";

        var upgradeBtn = new UIButton
        {
            Class = "flex-1 inline-flex items-center justify-center gap-1.5 rounded-control bg-accent px-3 py-2 text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
            OnClick = _ => TriggerUpgrade(plan, interval),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-3.5 shrink-0", busy ? "arc-ai-pulse" : null)),
                new UIText(busy ? "Upgrading..." : "Upgrade to " + plan.Name),
            ],
        };
        upgradeBtn.Attributes["type"] = "button";
        upgradeBtn.Attributes["data-slot"] = "arc-upgrade-prompt-upgrade";

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new UIText("Approaching your " + Unit + " limit") { Class = "text-sm font-semibold text-foreground" },
                            new UIText("Upgrade to " + plan.Name + " to keep running without interruption.") { Class = "text-xs text-muted" },
                        ],
                    },
                    meter,
                    priceRow,
                    featureList,
                    new Div { Class = "flex items-center gap-2 pt-1", Children = [laterBtn, upgradeBtn] },
                ],
            },
            "arc-upgrade-prompt",
            "flex w-full max-w-[400px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private UIButton IntervalButton(UpgradePromptInterval target, string label, UpgradePromptInterval current)
    {
        bool active = target == current;
        var btn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "rounded-control px-2 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
            OnClick = _ =>
            {
                _interval.Value = target;
                OnIntervalChanged?.Invoke(target);
            },
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        return btn;
    }

    private void TriggerUpgrade(UpgradePromptPlan plan, UpgradePromptInterval interval)
    {
        if (_state.Peek() == UpgradePromptState.Processing) return;
        OnUpgrade?.Invoke(plan, interval);
        _state.Value = UpgradePromptState.Processing;
        _timer?.Dispose();

        var clock = Root?.Clock;
        if (clock is null)
        {
            _state.Value = UpgradePromptState.Success;
            return;
        }
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(700), () =>
        {
            _state.Value = UpgradePromptState.Success;
            _timer = null;
        });
    }
}
