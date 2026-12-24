using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Workspace invite composer: add by email or suggestion chips, per-invite role selector, seat UsageMeter, and pending invites with revoke.</summary>
public sealed partial class InvitePeople : Component
{
    public sealed record PendingInvite(string Id, string Name, string Email, string Role, string SentAt);

    private readonly State<string> _emailDraft = new("");
    private readonly State<string?> _emailError = new((string?)null);
    private readonly State<string> _roleDraft = new("Editor");
    private readonly State<List<PendingInvite>> _pending = new(
    [
        new("inv1", "Elena Vance", "elena@northstar.dev", "Admin", "Sent 2h ago"),
        new("inv2", "Marcus Chen", "marcus@northstar.dev", "Editor", "Sent yesterday"),
    ]);
    private readonly State<string?> _notice = new((string?)null);
    private int _seq = 3;

    public int ActiveSeats { get; set; } = 9;
    public int SeatLimit { get; set; } = 15;
    public IReadOnlyList<BlockPerson> Suggestions { get; set; } =
    [
        new("sug1", "Nadia Patel", "Staff Designer", "nadia@acme.dev", "Design"),
        new("sug2", "Liam O'Connor", "Backend Engineer", "liam@acme.dev", "Platform"),
        new("sug3", "Hana Sato", "QA Lead", "hana@acme.dev", "Quality"),
    ];
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var pending = _pending.Value;
        int totalUsed = ActiveSeats + pending.Count;

        var header = BlockParts.HeaderBar(
            "Invite teammates",
            "Add collaborators by email or quick suggestions",
            new Badge { Variant = totalUsed >= SeatLimit ? BadgeVariant.Warning : BadgeVariant.Secondary, Children = [new UIText(totalUsed.ToString(CultureInfo.InvariantCulture) + " / " + SeatLimit.ToString(CultureInfo.InvariantCulture) + " seats")] },
            ArcIcons.Users);

        var composeRow = new Div
        {
            Class = "flex items-end gap-2.5 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex-1 min-w-[210px]",
                    Children =
                    [
                        AppBlockHelpers.FieldLabel("Email address", new ArcInput
                        {
                            Value = _emailDraft.Value,
                            ValueChanged = v => { _emailDraft.Value = v; _emailError.Value = null; },
                            OnSubmit = _ => { if (totalUsed < SeatLimit) SendInvite(_emailDraft.Value, null, _roleDraft.Value); },
                            Invalid = !string.IsNullOrEmpty(_emailError.Value),
                            Placeholder = "teammate@company.com",
                            InputType = "email",
                            Size = ControlSize.Small,
                        }, error: _emailError.Value),
                    ],
                },
                AppBlockHelpers.FieldLabel("Role", new ArcSelect
                {
                    Value = _roleDraft.Value,
                    ValueChanged = v => _roleDraft.Value = v,
                    Size = ControlSize.Small,
                    Class = "w-32",
                    Options = [new("Admin", "Admin"), new("Editor", "Editor"), new("Viewer", "Viewer")],
                }),
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    Disabled = totalUsed >= SeatLimit,
                    OnClick = _ => SendInvite(_emailDraft.Value, null, _roleDraft.Value),
                    Children = [BlockParts.Glyph(ArcIcons.Send, "size-3.5"), new UIText("Send invite")],
                },
            ],
        };

        // Suggestion chips
        var sugChips = new NodeList
        {
            new Span { Class = "text-[11px] font-medium text-muted mr-1", Children = [new UIText("Suggested:")] },
        };
        foreach (var person in Suggestions ?? Array.Empty<BlockPerson>())
        {
            bool already = pending.Any(p => string.Equals(p.Email, person.Email, StringComparison.OrdinalIgnoreCase));
            var captured = person;
            sugChips.Add(BlockParts.PillButton(
                person.Name,
                already,
                () =>
                {
                    if (!already && totalUsed < SeatLimit)
                    {
                        SendInvite(captured.Email, captured.Name, _roleDraft.Value);
                    }
                },
                already ? "Invited" : "+"));
        }

        // Pending list
        var pendingNodes = new NodeList();
        if (pending.Count == 0)
        {
            pendingNodes.Add(new Div { Class = "py-4 text-center text-xs text-muted", Children = [new UIText("No pending invitations.")] });
        }
        else
        {
            foreach (var inv in pending)
            {
                string iid = inv.Id;
                pendingNodes.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 border-b border-border-subtle py-2.5 last:border-b-0 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0",
                            Children =
                            [
                                new Avatar { Key = "av-" + iid, Name = inv.Name, Size = ControlSize.Small },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(inv.Name)] },
                                        new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(inv.Email + " · " + inv.SentAt)] },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                new ArcSelect
                                {
                                    Key = "role-" + iid,
                                    Value = inv.Role,
                                    ValueChanged = v => _pending.Value = pending.Select(p => string.Equals(p.Id, iid, StringComparison.Ordinal) ? p with { Role = v } : p).ToList(),
                                    Size = ControlSize.Small,
                                    Class = "w-28",
                                    Options = [new("Admin", "Admin"), new("Editor", "Editor"), new("Viewer", "Viewer")],
                                },
                                new ArcButton
                                {
                                    Key = "rev-" + iid,
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        _pending.Value = pending.Where(p => !string.Equals(p.Id, iid, StringComparison.Ordinal)).ToList();
                                        _notice.Value = "Revoked invite for " + inv.Email;
                                    },
                                    Children = [new UIText("Revoke")],
                                },
                            ],
                        },
                    ],
                });
            }
        }

        return BlockParts.Shell(
            "arc-block-invite-people",
            Class,
            Rest,
            [
                header,
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        composeRow,
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = sugChips },
                        new UsageMeter
                        {
                            Label = "Workspace seats (active + pending)",
                            Used = totalUsed,
                            Total = SeatLimit,
                            Unit = "seats",
                        },
                        new Div
                        {
                            Class = "flex flex-col rounded-panel border border-border bg-surface-raised px-4 py-2",
                            Children =
                            [
                                new Div { Class = "py-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Pending invitations (" + pending.Count.ToString(CultureInfo.InvariantCulture) + ")")] },
                                new Div { Class = "flex flex-col", Children = pendingNodes },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _notice.Value },
            ],
            "max-w-xl w-full");
    }

    private void SendInvite(string rawEmail, string? name, string role)
    {
        string email = rawEmail.Trim();
        int at = email.IndexOf('@', StringComparison.Ordinal);
        bool valid = at > 0 && at < email.Length - 1 && !email.Contains(' ', StringComparison.Ordinal) && email.IndexOf('.', at + 1) > at + 1;
        if (!valid)
        {
            const string msg = "Enter a valid email address to invite.";
            _emailError.Value = msg;
            _notice.Value = msg;
            return;
        }
        if (_pending.Value.Any(p => string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            string msg = email + " already has a pending invite.";
            _emailError.Value = msg;
            _notice.Value = msg;
            return;
        }
        _emailError.Value = null;
        int id = ++_seq;
        string displayName = string.IsNullOrWhiteSpace(name) ? email.Split('@')[0] : name;
        var next = new List<PendingInvite>(_pending.Value.Count + 1)
        {
            new("inv" + id.ToString(CultureInfo.InvariantCulture), displayName, email, role, "Just now"),
        };
        next.AddRange(_pending.Value);
        _pending.Value = next;
        _emailDraft.Value = "";
        _notice.Value = "Invited " + email + " as " + role;
    }
}
