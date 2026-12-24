using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcProgress = AwA.Arc.Progress;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Release gate checklist: automated & manual checks with owners, readiness progress bar, notify switch, and gated Ship Release action.</summary>
public sealed partial class ReleaseReadiness : Component
{
    public sealed record GateCheck(string Id, string Title, string Owner, bool Automated, bool Required, bool Passed);

    private readonly State<List<GateCheck>> _checks = new(DefaultChecks());
    private readonly State<bool> _notifyTeam = new(true);
    private readonly State<bool> _shipped = new(false);

    public string ReleaseVersion { get; set; } = "v2.4.0";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<GateCheck> DefaultChecks() =>
    [
        new("g1", "CI unit & integration test suite (412 passed)", "GitHub Actions", true, true, true),
        new("g2", "AOT & trimming verification (linux-x64)", "Build Bot", true, true, true),
        new("g3", "Security & dependency vulnerability scan", "Alex Rivera", true, true, true),
        new("g4", "Staging canary smoke check (0 errors / 15m)", "Maya Lin", false, true, false),
        new("g5", "Release notes & changelog sign-off", "Priya Nair", false, true, false),
        new("g6", "Customer advisory preview banner", "Devon Brooks", false, false, false),
    ];

    protected override Node Build()
    {
        var checks = _checks.Value;
        bool shipped = _shipped.Value;
        int requiredTotal = checks.Count(c => c.Required);
        int requiredPassed = checks.Count(c => c.Required && c.Passed);
        bool allReady = requiredTotal > 0 && requiredPassed == requiredTotal;

        var header = BlockParts.HeaderBar(
            "Release readiness · " + ReleaseVersion,
            allReady ? "All required release gates passed" : (requiredTotal - requiredPassed).ToString(CultureInfo.InvariantCulture) + " required check(s) remaining",
            new Badge
            {
                Variant = shipped ? BadgeVariant.Success : allReady ? BadgeVariant.Secondary : BadgeVariant.Warning,
                ShowDot = true,
                Children = [new UIText(shipped ? "Shipped" : allReady ? "Ready to ship" : "Gated")],
            },
            ArcIcons.ShieldCheck);

        var progressSection = new Div
        {
            Class = "border-b border-border-subtle bg-surface-muted/30 px-5 py-3.5",
            Children =
            [
                new ArcProgress
                {
                    Value = requiredPassed,
                    Max = Math.Max(1, requiredTotal),
                    Tone = allReady ? ProgressTone.Success : ProgressTone.Accent,
                    ShowLabel = true,
                    Label = requiredPassed.ToString(CultureInfo.InvariantCulture) + " of " + requiredTotal.ToString(CultureInfo.InvariantCulture) + " required gates verified",
                },
            ],
        };

        var checkRows = new NodeList();
        foreach (var chk in checks)
        {
            string cid = chk.Id;
            bool canToggle = !(shipped || chk.Automated);
            bool nextPassed = !chk.Passed;
            void ToggleCheck(bool v)
            {
                _checks.Value = checks.Select(x => string.Equals(x.Id, cid, StringComparison.Ordinal) ? x with { Passed = v } : x).ToList();
            }

            checkRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-b border-border-subtle px-5 py-3 last:border-b-0 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0 flex-1",
                        Children =
                        [
                            new Checkbox
                            {
                                Key = "chk-" + cid,
                                Checked = chk.Passed,
                                Disabled = !canToggle,
                                CheckedChanged = ToggleCheck,
                                Rest = new AttributeDictionary { ["aria-label"] = chk.Title },
                            },
                            new Div
                            {
                                Class = BlockParts.Cn("flex flex-col min-w-0", canToggle ? "cursor-pointer select-none" : null),
                                OnClick = canToggle ? _ => ToggleCheck(nextPassed) : null,
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2 flex-wrap",
                                        Children =
                                        [
                                            new Span { Class = BlockParts.Cn("text-sm", chk.Passed ? "text-foreground font-medium" : "text-foreground"), Children = [new UIText(chk.Title)] },
                                            chk.Automated
                                                ? new Badge { Key = "auto-" + cid, Variant = BadgeVariant.Default, Children = [new UIText("Auto")] }
                                                : new Badge { Key = "man-" + cid, Variant = BadgeVariant.Outline, Children = [new UIText(chk.Required ? "Manual · Required" : "Optional")] },
                                        ],
                                    },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText("Owner: " + chk.Owner)] },
                                ],
                            },
                        ],
                    },
                    new Badge
                    {
                        Key = "st-" + cid,
                        Variant = chk.Passed ? BadgeVariant.Success : BadgeVariant.Warning,
                        Children = [new UIText(chk.Passed ? "Passed" : "Pending")],
                    },
                ],
            });
        }

        var body = new NodeList
        {
            header,
            progressSection,
            new Div { Class = "flex flex-col", Children = checkRows },
        };

        if (shipped)
        {
            body.Add(new Div
            {
                Class = "p-5",
                Children =
                [
                    new Alert
                    {
                        Tone = AlertTone.Success,
                        Title = ReleaseVersion + " shipped to production",
                        Description = _notifyTeam.Value ? "Release announcement posted to #releases and changelog updated." : "Deployed silently without team broadcast.",
                    },
                ],
            });
        }

        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-3 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5 flex-wrap",
            Children =
            [
                new Switch
                {
                    Checked = _notifyTeam.Value,
                    CheckedChanged = v => _notifyTeam.Value = v,
                    Disabled = shipped,
                    Label = "Notify #releases on ship",
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        shipped
                            ? new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => { _shipped.Value = false; _checks.Value = DefaultChecks(); },
                                Children = [new UIText("Reset gate")],
                            }
                            : new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                Disabled = !allReady,
                                OnClick = _ => _shipped.Value = true,
                                Children = [BlockParts.Glyph(ArcIcons.Zap, "size-3.5"), new UIText("Ship " + ReleaseVersion)],
                            },
                    ],
                },
            ],
        });

        body.Add(new BlockAnnouncer { Message = shipped ? ReleaseVersion + " shipped to production" : null });

        return BlockParts.Shell("arc-block-release-readiness", Class, Rest, body);
    }
}
