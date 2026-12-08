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

/// <summary>Presentation variant of <see cref="TrialBanner"/>.</summary>
public enum TrialBannerVariant
{
    Banner,
    Card,
    Pill,
}

/// <summary>Lifecycle status of a workspace trial in <see cref="TrialBanner"/>.</summary>
public enum TrialStatus
{
    Active,
    Warning,
    Expired,
    Upgraded,
}

/// <summary>Feature highlighted as expiring at the end of the trial.</summary>
public sealed record TrialFeature(string Label, string? Detail = null);

/// <summary>
/// Trial countdown banner, sidebar card, or compact header pill featuring a custom PaintSurface
/// countdown ring, feature loss summary, snooze/dismiss collapse, and one-click upgrade state.
/// </summary>
public sealed partial class TrialBanner : Component
{
    private static readonly TrialFeature[] s_defaultFeatures =
    [
        new("SAML single sign-on", "14 seats"),
        new("Unlimited AI agent runs", "Shared pool"),
        new("90-day audit log retention", "Compliance"),
    ];

    private readonly State<bool> _collapsed = new(false);
    private readonly State<bool> _upgraded = new(false);
    private readonly State<string?> _snoozeNote = new((string?)null);

    public TrialBannerVariant Variant { get; set; } = TrialBannerVariant.Card;
    public string Plan { get; set; } = "Pro";
    public string Workspace { get; set; } = "Arc Studio";
    public int DaysLeft { get; set; } = 4;
    public int TrialDays { get; set; } = 14;
    public int WarnAt { get; set; } = 5;
    public IReadOnlyList<TrialFeature>? Features { get; set; }
    public bool IsDismissible { get; set; } = true;
    public Action? OnAddPayment { get; set; }
    public Action? OnComparePlans { get; set; }
    public Action<int>? OnSnoozeDays { get; set; }
    public Action? OnDismiss { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool upgraded = _upgraded.Value;
        bool collapsed = _collapsed.Value || Variant == TrialBannerVariant.Pill;
        int totalDays = Math.Max(1, TrialDays);
        int daysLeft = Math.Max(0, DaysLeft);
        string? snoozeNote = _snoozeNote.Value;

        var status = upgraded
            ? TrialStatus.Upgraded
            : daysLeft <= 0
                ? TrialStatus.Expired
                : daysLeft <= WarnAt
                    ? TrialStatus.Warning
                    : TrialStatus.Active;

        float ratio = status == TrialStatus.Upgraded
            ? 1f
            : Math.Clamp((float)daysLeft / totalDays, 0f, 1f);

        Color ringColor = status switch
        {
            TrialStatus.Upgraded => tokens.Success,
            TrialStatus.Expired => tokens.Danger,
            TrialStatus.Warning => tokens.Warning,
            _ => tokens.Accent,
        };

        if (collapsed)
        {
            string pillText = status switch
            {
                TrialStatus.Upgraded => Plan + " active",
                TrialStatus.Expired => Plan + " trial ended",
                _ => FormattableString.Invariant($"{daysLeft}d left in {Plan}"),
            };

            var pill = new UIButton
            {
                Class = "inline-flex items-center gap-2 rounded-pill border border-border bg-surface px-3 py-1.5 text-xs font-medium text-foreground shadow-resting hover:border-border-strong cursor-pointer",
                OnClick = _ => _collapsed.Value = false,
                Children =
                [
                    BuildRing(22f, 2.8f, ratio, ringColor, tokens.BorderSubtle, null),
                    new UIText(pillText),
                ],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["data-slot"] = "arc-trial-banner-pill";

            return ArcSpecialAiParts.Style(pill, "arc-trial-banner", null, Class, Rest);
        }

        string heading = status switch
        {
            TrialStatus.Upgraded => FormattableString.Invariant($"{Plan} is active for {Workspace}"),
            TrialStatus.Expired => FormattableString.Invariant($"Your {Plan} trial has ended"),
            TrialStatus.Warning => FormattableString.Invariant($"{daysLeft} days left in your {Plan} trial"),
            _ => FormattableString.Invariant($"{daysLeft} days left on {Plan}"),
        };

        string detail = status switch
        {
            TrialStatus.Upgraded => "Payment method confirmed. All workspace features remain unlocked.",
            TrialStatus.Expired => "Add a payment method to restore paused team capabilities.",
            _ => "Add a payment method before the trial ends to avoid interrupting your team.",
        };

        string ringCenter = status switch
        {
            TrialStatus.Upgraded => "OK",
            TrialStatus.Expired => "0d",
            _ => FormattableString.Invariant($"{daysLeft}d"),
        };

        var primaryBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1.5 rounded-control px-3 py-1.5 text-xs font-medium transition-colors cursor-pointer",
                status == TrialStatus.Upgraded
                    ? "bg-success-subtle text-success"
                    : "bg-accent text-accent-foreground hover:bg-accent-strong"),
            OnClick = _ =>
            {
                _upgraded.Value = true;
                OnAddPayment?.Invoke();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(status == TrialStatus.Upgraded ? ArcIcons.Check : ArcIcons.Zap, "size-3.5 shrink-0"),
                new UIText(status == TrialStatus.Upgraded ? "Manage billing" : "Add payment"),
            ],
        };
        primaryBtn.Attributes["type"] = "button";
        primaryBtn.Attributes["data-slot"] = "arc-trial-banner-primary";

        var compareBtn = new UIButton
        {
            Class = "inline-flex items-center rounded-control border border-border-subtle bg-surface px-2.5 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => OnComparePlans?.Invoke(),
            Children = [new UIText("Compare plans")],
        };
        compareBtn.Attributes["type"] = "button";
        compareBtn.Attributes["data-slot"] = "arc-trial-banner-compare";

        var headerRow = new Div
        {
            Class = "flex items-start justify-between gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3 min-w-0",
                    Children =
                    [
                        BuildRing(38f, 3.5f, ratio, ringColor, tokens.BorderSubtle, ringCenter),
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 min-w-0",
                            Children =
                            [
                                new UIText(heading) { Class = "text-xs font-semibold text-foreground" },
                                new UIText(detail) { Class = "text-[11px] text-muted leading-snug" },
                            ],
                        },
                    ],
                },
            ],
        };

        if (IsDismissible)
        {
            var dismissBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _collapsed.Value = true;
                    OnDismiss?.Invoke();
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            dismissBtn.Attributes["type"] = "button";
            dismissBtn.Attributes["aria-label"] = "Collapse trial banner";
            dismissBtn.Attributes["data-slot"] = "arc-trial-banner-dismiss";
            headerRow.Children.Add(dismissBtn);
        }

        var children = new NodeList(4) { headerRow };

        if (Variant == TrialBannerVariant.Card && status != TrialStatus.Upgraded)
        {
            var features = Features ?? s_defaultFeatures;
            var featureBox = new Div
            {
                Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface-muted/40 p-2.5",
            };
            for (int i = 0; i < features.Count; i++)
            {
                var feat = features[i];
                featureBox.Children.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2 text-[11px]",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 text-foreground",
                            Children = [ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3 shrink-0 text-accent"), new UIText(feat.Label)],
                        },
                        new UIText(feat.Detail ?? "") { Class = "text-muted shrink-0" },
                    ],
                });
            }
            children.Add(featureBox);
        }

        var actionsRow = new Div { Class = "flex flex-wrap items-center justify-between gap-2" };
        actionsRow.Children.Add(new Div { Class = "flex items-center gap-1.5", Children = [primaryBtn, compareBtn] });

        if (status != TrialStatus.Upgraded)
        {
            var snoozeBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control px-2 py-1 text-[11px] font-medium text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _snoozeNote.Value = "Snoozed until tomorrow";
                    OnSnoozeDays?.Invoke(1);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Clock, "size-3"), new UIText(snoozeNote ?? "Remind tomorrow")],
            };
            snoozeBtn.Attributes["type"] = "button";
            snoozeBtn.Attributes["data-slot"] = "arc-trial-banner-snooze";
            actionsRow.Children.Add(snoozeBtn);
        }
        children.Add(actionsRow);

        string rootClass = Variant == TrialBannerVariant.Banner
            ? "flex w-full max-w-[680px] flex-col gap-2.5 rounded-panel border border-border bg-surface px-4 py-3 shadow-resting"
            : "flex w-full max-w-[360px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting";

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-trial-banner",
            rootClass,
            Class,
            Rest);
    }

    private static Div BuildRing(float size, float thickness, float ratio, Color strokeColor, Color trackColor, string? label)
    {
        string style = FormattableString.Invariant($"width: {size:0.##}px; height: {size:0.##}px;");
        var surface = new PaintSurface((dc, rect) =>
        {
            float r = MathF.Max(2f, (MathF.Min(rect.Width, rect.Height) - thickness) * 0.5f - 1f);
            var center = rect.Center;
            ArcSpecialAiParts.StrokeCircle(dc, center.X, center.Y, r, trackColor, new Stroke(thickness));

            if (ratio > 0.01f)
            {
                var arc = new PathBuilder();
                arc.AddArc(center, r, r, -MathF.PI * 0.5f, MathF.PI * 2f * Math.Clamp(ratio, 0f, 1f));
                dc.StrokePath(arc.ToPath(), strokeColor, new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round));
            }
        })
        {
            Width = size,
            Height = size,
            Style = style,
            Class = "block",
        };

        var host = new Div
        {
            Class = "relative inline-flex shrink-0 items-center justify-center",
            Style = style,
            Children = [surface],
        };
        if (!string.IsNullOrEmpty(label))
        {
            host.Children.Add(new Div
            {
                Class = "absolute inset-0 flex items-center justify-center pointer-events-none",
                Children = [new UIText(label) { Class = "text-[10px] font-semibold tabular-nums text-foreground" }],
            });
        }
        return host;
    }
}
