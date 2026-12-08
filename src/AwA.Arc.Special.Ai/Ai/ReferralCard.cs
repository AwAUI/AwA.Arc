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

/// <summary>Progress stage of an invited friend in <see cref="ReferralCard"/>.</summary>
public enum ReferralStage
{
    Invited,
    SignedUp,
    Earned,
}

/// <summary>Share destination channel for <see cref="ReferralCard"/>.</summary>
public enum ReferralShareChannel
{
    Post,
    Network,
    Email,
}

/// <summary>A single referral record displayed inside <see cref="ReferralCard"/>.</summary>
public sealed record ReferralEntry(
    string Id,
    string Email,
    ReferralStage Stage,
    string? Name = null,
    string? InvitedLabel = null);

/// <summary>Bonus milestone unlocked after reaching a target count of earned referrals.</summary>
public sealed record ReferralMilestone(int Goal, string Reward, string? Detail = null);

/// <summary>
/// Referral program card with copyable invite link, quick share channels, email invite composer,
/// segmented milestone progress bar, funnel counters, and live friend status list.
/// </summary>
public sealed partial class ReferralCard : Component
{
    private static readonly ReferralEntry[] s_defaultReferrals =
    [
        new("r-1", "elena@northstar.io", ReferralStage.Earned, "Elena Park", "2d ago"),
        new("r-2", "marcus@studio42.dev", ReferralStage.Earned, "Marcus Lin", "5d ago"),
        new("r-3", "priya@kestrel.ai", ReferralStage.SignedUp, "Priya Nair", "1d ago"),
        new("r-4", "devon@fieldwork.co", ReferralStage.Invited, null, "4h ago"),
    ];

    private static readonly ReferralMilestone s_defaultMilestone =
        new(5, "3 months free Pro", "Applied automatically to your next invoice");

    private readonly State<bool> _copied = new(false);
    private readonly State<string> _inviteEmail = new("");
    private readonly State<string?> _statusNote = new((string?)null);
    private readonly State<IReadOnlyList<ReferralEntry>?> _extraReferrals = new((IReadOnlyList<ReferralEntry>?)null);
    private IDisposable? _timer;

    public string Title { get; set; } = "Give 1 month, get 1 month";
    public string Description { get; set; } = "Share your invite link with teammates. When they subscribe, you both earn credits.";
    public string InviteLink { get; set; } = "https://arc.app/r/maya-84k2";
    public IReadOnlyList<ReferralEntry>? Referrals { get; set; }
    public ReferralMilestone? Milestone { get; set; }
    public Action<string>? OnCopyLink { get; set; }
    public Action<ReferralShareChannel, string>? OnShare { get; set; }
    public Action<string>? OnInvite { get; set; }
    public Action<ReferralMilestone>? OnMilestoneReached { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var baseList = Referrals ?? s_defaultReferrals;
        var extras = _extraReferrals.Value;
        var all = Combine(baseList, extras);
        var milestone = Milestone ?? s_defaultMilestone;

        int invited = all.Count;
        int signedUp = 0;
        int earned = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Stage == ReferralStage.SignedUp) signedUp++;
            else if (all[i].Stage == ReferralStage.Earned)
            {
                signedUp++;
                earned++;
            }
        }

        int goal = Math.Max(1, milestone.Goal);
        int segments = Math.Min(goal, 12);
        int filledSegments = (int)Math.Floor(Math.Min(1.0, (double)earned / goal) * segments);
        bool unlocked = earned >= goal;
        bool copied = _copied.Value;
        string emailInput = _inviteEmail.Value;
        string? note = _statusNote.Value;

        var segBar = new Div { Class = "flex items-center gap-1" };
        segBar.Attributes["data-slot"] = "arc-referral-card-progress";
        for (int i = 0; i < segments; i++)
        {
            segBar.Children.Add(new Div
            {
                Class = ArcSpecialAiParts.Cn(
                    "h-2 flex-1 rounded-pill transition-colors",
                    i < filledSegments ? "bg-accent" : "bg-control-track"),
            });
        }

        var milestoneBox = new Div
        {
            Class = "flex flex-col gap-2 rounded-control border border-border-subtle bg-surface-muted/60 p-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 text-xs font-medium text-foreground",
                            Children =
                            [
                                ArcSpecialAiParts.Glyph(ArcIcons.Trophy, "size-3.5 shrink-0 text-accent"),
                                new UIText(milestone.Reward),
                            ],
                        },
                        new UIText(FormattableString.Invariant($"{earned}/{goal} earned"))
                        {
                            Class = ArcSpecialAiParts.Cn(
                                "text-[11px] font-medium tabular-nums",
                                unlocked ? "text-success" : "text-muted"),
                        },
                    ],
                },
                segBar,
            ],
        };
        if (unlocked && !string.IsNullOrEmpty(milestone.Detail))
        {
            milestoneBox.Children.Add(new UIText(milestone.Detail) { Class = "text-[11px] text-success" });
        }

        var copyBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1.5 rounded-control px-2.5 py-1.5 text-xs font-medium transition-colors cursor-pointer shrink-0",
                copied ? "bg-success-subtle text-success" : "bg-accent text-accent-foreground hover:bg-accent-strong"),
            OnClick = _ => HandleCopy(),
            Children =
            [
                ArcSpecialAiParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 shrink-0"),
                new UIText(copied ? "Copied" : "Copy link"),
            ],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-referral-card-copy";

        var linkRow = new Div
        {
            Class = "flex items-center gap-2 rounded-control border border-border bg-surface-muted/40 pl-3 pr-1.5 py-1.5",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Link, "size-3.5 shrink-0 text-muted"),
                new UIText(InviteLink) { Class = "flex-1 truncate text-xs font-mono text-secondary" },
                copyBtn,
            ],
        };

        var shareRow = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                BuildShareButton(ReferralShareChannel.Post, "Post", ArcIcons.Send),
                BuildShareButton(ReferralShareChannel.Network, "Network", ArcIcons.Users),
                BuildShareButton(ReferralShareChannel.Email, "Email", ArcIcons.MessageSquare),
            ],
        };

        var inviteInput = new UIInput
        {
            Value = emailInput,
            Placeholder = "teammate@company.com",
            Class = "flex-1 min-w-0 rounded-control border border-border bg-surface px-2.5 py-1.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e => _inviteEmail.Value = e.Value,
            OnSubmit = _ => HandleInvite(milestone, earned),
        };
        inviteInput.Attributes["data-slot"] = "arc-referral-card-email";

        var sendBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface-raised px-3 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer shrink-0",
            OnClick = _ => HandleInvite(milestone, earned),
            Children = [new UIText("Send invite")],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-referral-card-send";

        var statsRow = new Div
        {
            Class = "grid grid-cols-3 gap-2",
            Children =
            [
                StatTile("Invited", invited, "text-foreground"),
                StatTile("Signed up", signedUp, "text-secondary"),
                StatTile("Earned", earned, "text-success"),
            ],
        };

        var list = new Div { Class = "flex flex-col divide-y divide-border-subtle" };
        list.Attributes["data-slot"] = "arc-referral-card-list";
        int shown = Math.Min(all.Count, 5);
        for (int i = 0; i < shown; i++)
        {
            var entry = all[i];
            string display = !string.IsNullOrEmpty(entry.Name) ? entry.Name : entry.Email;
            string initials = Initials(display);
            (string stageText, string stageClass) = entry.Stage switch
            {
                ReferralStage.Earned => ("Earned", "bg-success-subtle text-success"),
                ReferralStage.SignedUp => ("Signed up", "bg-accent-subtle text-accent"),
                _ => ("Invited", "bg-surface-muted text-muted"),
            };

            list.Children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2.5 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-7 shrink-0 items-center justify-center rounded-pill bg-surface-muted text-[11px] font-semibold text-secondary",
                                Children = [new UIText(initials)],
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(display) { Class = "truncate text-xs font-medium text-foreground" },
                                    new UIText(entry.InvitedLabel ?? entry.Email) { Class = "truncate text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = ArcSpecialAiParts.Cn("rounded-pill px-2 py-0.5 text-[11px] font-medium shrink-0", stageClass),
                        Children = [new UIText(stageText)],
                    },
                ],
            });
        }

        var children = new NodeList(8)
        {
            new Div
            {
                Class = "flex flex-col gap-0.5",
                Children =
                [
                    new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                    new UIText(Description) { Class = "text-xs text-muted leading-relaxed" },
                ],
            },
            milestoneBox,
            linkRow,
            shareRow,
            new Div { Class = "flex items-center gap-2", Children = [inviteInput, sendBtn] },
            !string.IsNullOrEmpty(note) ? new UIText(note) { Class = "text-[11px] text-accent" } : null,
            statsRow,
            list,
        };

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-referral-card",
            "flex w-full max-w-[440px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private UIButton BuildShareButton(ReferralShareChannel channel, string label, AwAUI.Svg.SvgDocument icon)
    {
        var btn = new UIButton
        {
            Class = "inline-flex flex-1 items-center justify-center gap-1.5 rounded-control border border-border-subtle bg-surface-muted/40 px-2.5 py-1.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            OnClick = _ =>
            {
                OnShare?.Invoke(channel, InviteLink);
                SetTransientNote(FormattableString.Invariant($"Ready to share via {label}"));
            },
            Children = [ArcSpecialAiParts.Glyph(icon, "size-3.5 shrink-0"), new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-referral-card-share";
        return btn;
    }

    private void HandleCopy()
    {
        _copied.Value = true;
        OnCopyLink?.Invoke(InviteLink);
        ScheduleReset(() => _copied.Value = false, 1800);
    }

    private void HandleInvite(ReferralMilestone milestone, int currentEarned)
    {
        string email = _inviteEmail.Peek().Trim();
        if (email.Length < 4 || !email.Contains('@', StringComparison.Ordinal))
        {
            SetTransientNote("Enter a valid email address.");
            return;
        }

        var next = new List<ReferralEntry>();
        next.Add(new ReferralEntry(ArcSpecialAiParts.NextId("ref"), email, ReferralStage.Invited, null, "Just now"));
        if (_extraReferrals.Peek() is { } existing)
        {
            next.AddRange(existing);
        }
        _extraReferrals.Value = next;
        _inviteEmail.Value = "";
        OnInvite?.Invoke(email);
        if (currentEarned >= milestone.Goal)
        {
            OnMilestoneReached?.Invoke(milestone);
        }
        SetTransientNote("Invite sent to " + email);
    }

    private void SetTransientNote(string message)
    {
        _statusNote.Value = message;
        ScheduleReset(() => _statusNote.Value = null, 2400);
    }

    private void ScheduleReset(Action action, int ms)
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(ms), action);
    }

    private static Div StatTile(string label, int value, string valueClass) => new()
    {
        Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/30 px-2.5 py-2",
        Children =
        [
            new UIText(value.ToString(CultureInfo.InvariantCulture))
            {
                Class = ArcSpecialAiParts.Cn("text-base font-semibold tabular-nums leading-tight", valueClass),
            },
            new UIText(label) { Class = "text-[11px] text-muted" },
        ],
    };

    private static IReadOnlyList<ReferralEntry> Combine(IReadOnlyList<ReferralEntry> primary, IReadOnlyList<ReferralEntry>? extra)
    {
        if (extra is null || extra.Count == 0) return primary;
        var list = new List<ReferralEntry>(extra.Count + primary.Count);
        for (int i = 0; i < extra.Count; i++) list.Add(extra[i]);
        for (int i = 0; i < primary.Count; i++) list.Add(primary[i]);
        return list;
    }

    private static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        int space = name.IndexOf(' ', StringComparison.Ordinal);
        if (space > 0 && space + 1 < name.Length)
        {
            return string.Concat(char.ToUpperInvariant(name[0]), char.ToUpperInvariant(name[space + 1]));
        }
        return new string(char.ToUpperInvariant(name[0]), 1);
    }
}
