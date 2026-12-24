using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A pending workspace invitation in <see cref="SeatManager"/>.</summary>
public sealed record PendingSeatInvite(string Email, string Role, string SentAgo, bool Resent = false);

/// <summary>
/// Team seats card with avatar stack, <see cref="UsageMeter"/> (members/invites/open),
/// seat quantity stepper with prorated today charge &amp; new monthly total, confirm step,
/// and pending invites with resend/revoke and undo.
/// </summary>
public sealed partial class SeatManager : Component
{
    private static readonly (string Name, string? Src)[] ActiveMembers =
    [
        ("Maya Lin", null),
        ("Devon Brooks", null),
        ("Sora Takahashi", null),
        ("Elena Alvarez", null),
        ("Noah Patel", null),
        ("Hannah Kim", null),
    ];

    private readonly State<int> _committedSeats = new(10);
    private readonly State<int> _pendingSeatDelta = new(0);
    private readonly State<List<PendingSeatInvite>> _invites = new(() =>
    [
        new("oliver@acme.dev", "Engineer", "2 days ago"),
        new("priya@acme.dev", "Designer", "5 hours ago"),
    ]);
    private readonly State<List<PendingSeatInvite>> _revokedStack = new(() => new List<PendingSeatInvite>());
    private readonly State<string> _announcement = new("");

    public double PricePerSeatMonthly { get; set; } = 29.0;
    public double ProrationFraction { get; set; } = 0.45;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int committed = Math.Max(ActiveMembers.Length, _committedSeats.Value);
        int delta = _pendingSeatDelta.Value;
        int targetSeats = Math.Max(ActiveMembers.Length + _invites.Value.Count, committed + delta);
        int effectiveDelta = targetSeats - committed;

        var invites = _invites.Value;
        int usedSeats = ActiveMembers.Length + invites.Count;
        int openSeats = Math.Max(0, targetSeats - usedSeats);
        double proratedToday = Math.Max(0, effectiveDelta * PricePerSeatMonthly * ProrationFraction);
        double newMonthly = targetSeats * PricePerSeatMonthly;

        var inviteRows = new NodeList();
        for (int i = 0; i < invites.Count; i++)
        {
            var inv = invites[i];
            string email = inv.Email;
            inviteRows.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 py-2 border-b border-border-subtle last:border-b-0 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground truncate", Children = [new UIText(inv.Email)] },
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText(inv.Role + " · " + (inv.Resent ? "Resent just now" : inv.SentAgo))] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 shrink-0",
                        Children =
                        [
                            new Button
                            {
                                Key = "resend-" + email,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = inv.Resent,
                                OnClick = _ => ResendInvite(email),
                                Children = [new UIText(inv.Resent ? "Sent ✓" : "Resend")],
                            },
                            new Button
                            {
                                Key = "revoke-" + email,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => RevokeInvite(email),
                                Children = [new UIText("Revoke")],
                            },
                        ],
                    },
                ],
            });
        }

        var revokedStack = _revokedStack.Value;
        Node? undoBar = revokedStack.Count > 0
            ? new Div
            {
                Class = "rounded-control border border-warning/40 bg-warning-subtle px-3 py-2 flex items-center justify-between gap-2 text-xs",
                Children =
                [
                    new Span
                    {
                        Class = "text-foreground",
                        Children =
                        [
                            new UIText(revokedStack.Count == 1
                                ? "Revoked invite for " + revokedStack[^1].Email
                                : "Revoked invite for " + revokedStack[^1].Email + " (" + revokedStack.Count.ToString(CultureInfo.InvariantCulture) + " revoked)"),
                        ],
                    },
                    new Button
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => UndoRevoke(),
                        Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5"), new UIText("Undo")],
                    },
                ],
            }
            : null;

        var seatControls = new Div
        {
            Class = "rounded-panel border border-border bg-surface-raised p-4 flex flex-col gap-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Plan seats")] },
                                new Span { Class = "text-xs text-muted", Children = [new UIText(BlockParts.FormatCurrency(PricePerSeatMonthly) + " / seat / month")] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Button
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Disabled = targetSeats <= usedSeats,
                                    OnClick = _ => _pendingSeatDelta.Value = effectiveDelta - 1,
                                    Rest = new AttributeDictionary { ["aria-label"] = "Decrease seats" },
                                    Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3.5")],
                                },
                                new Span { Class = "w-10 text-center text-base font-semibold text-foreground tabular-nums", Children = [new UIText(targetSeats.ToString(CultureInfo.InvariantCulture))] },
                                new Button
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _pendingSeatDelta.Value = effectiveDelta + 1,
                                    Rest = new AttributeDictionary { ["aria-label"] = "Increase seats" },
                                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-2 gap-3 pt-3 border-t border-border-subtle text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new Span { Class = "text-muted", Children = [new UIText("Prorated charge today")] },
                                new AnimatedCounter { Value = proratedToday, Prefix = "$", Format = "N2", Class = "text-lg font-semibold text-foreground tabular-nums" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 items-end",
                            Children =
                            [
                                new Span { Class = "text-muted", Children = [new UIText("New monthly total")] },
                                new AnimatedCounter { Value = newMonthly, Prefix = "$", Format = "N0", Class = "text-lg font-semibold text-foreground tabular-nums" },
                            ],
                        },
                    ],
                },
                effectiveDelta != 0
                    ? new Div
                    {
                        Class = "flex items-center justify-end gap-2 pt-2 border-t border-border-subtle",
                        Children =
                        [
                            new Button
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _pendingSeatDelta.Value = 0,
                                Children = [new UIText("Cancel")],
                            },
                            new Button
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _committedSeats.Value = targetSeats;
                                    _pendingSeatDelta.Value = 0;
                                    _announcement.Value = "Updated workspace to " + targetSeats.ToString(CultureInfo.InvariantCulture) + " seats.";
                                },
                                Children = [new UIText("Confirm seat update")],
                            },
                        ],
                    }
                    : new Div(),
            ],
        };

        return BlockParts.Shell(
            "arc-block-seat-manager",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Seat manager",
                    ActiveMembers.Length.ToString(CultureInfo.InvariantCulture) + " active members · " + invites.Count.ToString(CultureInfo.InvariantCulture) + " pending · " + openSeats.ToString(CultureInfo.InvariantCulture) + " open",
                    new AvatarGroup { Items = ActiveMembers, Max = 5, Size = ControlSize.Small },
                    ArcIcons.Users),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        new UsageMeter { Label = "Seat allocation", Used = usedSeats, Total = targetSeats, Unit = "seats" },
                        seatControls,
                        new Div
                        {
                            Class = "rounded-panel border border-border-subtle bg-surface-raised p-4 flex flex-col gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Pending invitations")] },
                                        new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(invites.Count.ToString(CultureInfo.InvariantCulture))] },
                                    ],
                                },
                                invites.Count > 0
                                    ? new Div { Class = "flex flex-col", Children = inviteRows }
                                    : new Div { Class = "text-xs text-muted py-2", Children = [new UIText("No pending invitations.")] },
                                undoBar ?? new Span(),
                            ],
                        },
                        new BlockAnnouncer { Message = _announcement.Value },
                    ],
                },
            ]);
    }

    private void ResendInvite(string email)
    {
        var cur = _invites.Peek();
        bool changed = false;
        var next = new List<PendingSeatInvite>(cur.Count);
        for (int i = 0; i < cur.Count; i++)
        {
            if (cur[i].Email == email && !cur[i].Resent)
            {
                next.Add(cur[i] with { Resent = true });
                changed = true;
            }
            else
            {
                next.Add(cur[i]);
            }
        }
        if (!changed) return;
        _invites.Value = next;
        _announcement.Value = "Resent invite to " + email;
    }

    private void RevokeInvite(string email)
    {
        var cur = _invites.Peek();
        var next = new List<PendingSeatInvite>(cur.Count);
        PendingSeatInvite? removed = null;
        for (int i = 0; i < cur.Count; i++)
        {
            if (cur[i].Email == email) removed = cur[i];
            else next.Add(cur[i]);
        }
        if (removed is null) return;
        _invites.Value = next;
        var nextStack = new List<PendingSeatInvite>(_revokedStack.Peek()) { removed };
        _revokedStack.Value = nextStack;
        _announcement.Value = "Revoked invite for " + email;
    }

    private void UndoRevoke()
    {
        var stack = _revokedStack.Peek();
        if (stack.Count == 0) return;
        var item = stack[^1];
        var nextStack = new List<PendingSeatInvite>(stack.Count - 1);
        for (int i = 0; i < stack.Count - 1; i++) nextStack.Add(stack[i]);
        var next = new List<PendingSeatInvite>(_invites.Peek()) { item };
        _invites.Value = next;
        _revokedStack.Value = nextStack;
        _announcement.Value = "Restored invite for " + item.Email;
    }
}
