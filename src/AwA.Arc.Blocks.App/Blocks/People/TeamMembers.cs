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

/// <summary>Workspace members directory: quick invite bar, live seat counter, search & role filter, inline role change, pending invites, and confirm removal.</summary>
public sealed partial class TeamMembers : Component
{
    public sealed record MemberRow(string Id, string Name, string Email, string Role, PresenceStatus Status, bool Pending = false);

    private readonly State<List<MemberRow>> _members = new(DefaultMembers());
    private readonly State<string> _inviteEmail = new("");
    private readonly State<string?> _inviteError = new((string?)null);
    private readonly State<string> _search = new("");
    private readonly State<string> _roleFilter = new("All");
    private readonly State<string?> _confirmRemoveId = new((string?)null);
    private readonly State<string?> _notice = new((string?)null);
    private int _seq = 10;

    public int SeatLimit { get; set; } = 12;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<MemberRow> DefaultMembers() =>
    [
        new("m1", "Maya Lin", "maya@acme.dev", "Owner", PresenceStatus.Online),
        new("m2", "Devon Brooks", "devon@acme.dev", "Admin", PresenceStatus.Online),
        new("m3", "Priya Nair", "priya@acme.dev", "Editor", PresenceStatus.Away),
        new("m4", "Alex Rivera", "alex@acme.dev", "Admin", PresenceStatus.Online),
        new("m5", "Sam Okafor", "sam@acme.dev", "Viewer", PresenceStatus.Busy),
        new("m6", "Elena Vance", "elena@northstar.dev", "Editor", PresenceStatus.Offline, Pending: true),
    ];

    protected override Node Build()
    {
        var all = _members.Value;
        string q = _search.Value.Trim();
        string roleFilter = _roleFilter.Value;
        string? confirmId = _confirmRemoveId.Value;

        var active = all.Where(m => !m.Pending).ToList();
        var pending = all.Where(m => m.Pending).ToList();

        var filteredActive = active.Where(m =>
            (string.Equals(roleFilter, "All", StringComparison.Ordinal) || string.Equals(m.Role, roleFilter, StringComparison.Ordinal)) &&
            (string.IsNullOrEmpty(q) || m.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || m.Email.Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();

        var header = BlockParts.HeaderBar(
            "Team members",
            "Manage workspace access, roles, and pending invitations",
            new Div
            {
                Class = "flex items-center gap-2",
                Children =
                [
                    new Badge
                    {
                        Variant = BadgeVariant.Secondary,
                        Children =
                        [
                            new AnimatedCounter { Value = all.Count },
                            new UIText(" / " + SeatLimit.ToString(CultureInfo.InvariantCulture) + " seats"),
                        ],
                    },
                ],
            },
            ArcIcons.Users);

        // Quick invite + search bar
        var inviteNodes = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-2",
                Children =
                [
                    new ArcInput
                    {
                        Value = _inviteEmail.Value,
                        ValueChanged = v => { _inviteEmail.Value = v; _inviteError.Value = null; },
                        OnSubmit = _ => { if (all.Count < SeatLimit) QuickInvite(); },
                        Invalid = !string.IsNullOrEmpty(_inviteError.Value),
                        Placeholder = "Quick invite by email...",
                        InputType = "email",
                        Size = ControlSize.Small,
                        Class = "flex-1",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Disabled = all.Count >= SeatLimit,
                        OnClick = _ => QuickInvite(),
                        Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Invite")],
                    },
                ],
            },
        };
        if (!string.IsNullOrEmpty(_inviteError.Value))
        {
            inviteNodes.Add(new Div { Class = "text-xs text-danger", Children = [new UIText(_inviteError.Value)] });
        }

        var toolbar = new Div
        {
            Class = "flex items-start justify-between gap-3 border-b border-border-subtle bg-surface-muted/30 px-5 py-3.5 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1 flex-1 min-w-[240px]",
                    Children = inviteNodes,
                },
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        new SearchField
                        {
                            Value = _search.Value,
                            ValueChanged = v => _search.Value = v,
                            Placeholder = "Search members...",
                            Size = ControlSize.Small,
                            Class = "w-44",
                        },
                        new ArcSelect
                        {
                            Value = roleFilter,
                            ValueChanged = v => _roleFilter.Value = v,
                            Size = ControlSize.Small,
                            Class = "w-32",
                            Options =
                            [
                                new("All", "All roles"),
                                new("Owner", "Owner"),
                                new("Admin", "Admin"),
                                new("Editor", "Editor"),
                                new("Viewer", "Viewer"),
                            ],
                        },
                    ],
                },
            ],
        };

        // Active member rows
        var memberRows = new NodeList();
        foreach (var m in filteredActive)
        {
            string mid = m.Id;
            bool isOwner = string.Equals(m.Role, "Owner", StringComparison.Ordinal);
            bool confirming = string.Equals(confirmId, mid, StringComparison.Ordinal);

            Node trailingAction = isOwner
                ? new Badge { Key = "own-" + mid, Variant = BadgeVariant.Outline, Children = [new UIText("Owner")] }
                : confirming
                    ? new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            new ArcButton
                            {
                                Key = "yes-" + mid,
                                Variant = ButtonVariant.Danger,
                                Size = ControlSize.Small,
                                OnClick = _ => RemoveMember(mid, m.Name),
                                Children = [new UIText("Confirm remove")],
                            },
                            new ArcButton
                            {
                                Key = "no-" + mid,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _confirmRemoveId.Value = null,
                                Children = [new UIText("Cancel")],
                            },
                        ],
                    }
                    : new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcSelect
                            {
                                Key = "sel-" + mid,
                                Value = m.Role,
                                ValueChanged = v => ChangeRole(mid, v),
                                Size = ControlSize.Small,
                                Class = "w-28",
                                Options = [new("Admin", "Admin"), new("Editor", "Editor"), new("Viewer", "Viewer")],
                            },
                            new ArcButton
                            {
                                Key = "rm-" + mid,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _confirmRemoveId.Value = mid,
                                Rest = new AttributeDictionary { ["aria-label"] = "Remove " + m.Name },
                                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5 text-muted")],
                            },
                        ],
                    };

            memberRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-b border-border-subtle px-5 py-3 last:border-b-0 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0",
                        Children =
                        [
                            new Avatar { Key = "av-" + mid, Name = m.Name, Size = ControlSize.Small, Status = m.Status },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-sm font-medium text-foreground truncate", Children = [new UIText(m.Name)] },
                                    new Span { Class = "text-xs text-muted truncate", Children = [new UIText(m.Email)] },
                                ],
                            },
                        ],
                    },
                    trailingAction,
                ],
            });
        }

        var body = new NodeList
        {
            header,
            toolbar,
            new Div { Class = "flex flex-col", Children = memberRows },
        };

        // Pending invites section
        if (pending.Count > 0)
        {
            var pendNodes = new NodeList
            {
                new Div
                {
                    Class = "px-5 pt-3 pb-1 text-[11px] font-semibold uppercase tracking-wide text-muted",
                    Children = [new UIText("Pending invitations (" + pending.Count.ToString(CultureInfo.InvariantCulture) + ")")],
                },
            };
            foreach (var p in pending)
            {
                string pid = p.Id;
                pendNodes.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 border-b border-border-subtle px-5 py-2.5 last:border-b-0 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5",
                            Children =
                            [
                                new Avatar { Key = "pav-" + pid, Name = p.Name, Size = ControlSize.Small },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(p.Email)] },
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText("Invited as " + p.Role)] },
                                    ],
                                },
                            ],
                        },
                        new ArcButton
                        {
                            Key = "rev-" + pid,
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => RemoveMember(pid, p.Email),
                            Children = [new UIText("Revoke")],
                        },
                    ],
                });
            }
            body.Add(new Div { Class = "border-t border-border bg-surface-muted/20 flex flex-col", Children = pendNodes });
        }

        body.Add(new BlockAnnouncer { Message = _notice.Value });

        return BlockParts.Shell("arc-block-team-members", Class, Rest, body);
    }

    private void QuickInvite()
    {
        string email = _inviteEmail.Value.Trim();
        int at = email.IndexOf('@', StringComparison.Ordinal);
        bool valid = at > 0 && at < email.Length - 1 && !email.Contains(' ', StringComparison.Ordinal) && email.IndexOf('.', at + 1) > at + 1;
        if (!valid)
        {
            const string msg = "Enter a valid email address to invite.";
            _inviteError.Value = msg;
            _notice.Value = msg;
            return;
        }
        if (_members.Value.Any(m => string.Equals(m.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            string msg = email + " is already in this workspace.";
            _inviteError.Value = msg;
            _notice.Value = msg;
            return;
        }
        _inviteError.Value = null;
        int id = ++_seq;
        string name = email.Split('@')[0];
        var next = new List<MemberRow>(_members.Value)
        {
            new("m" + id.ToString(CultureInfo.InvariantCulture), name, email, "Editor", PresenceStatus.Offline, Pending: true),
        };
        _members.Value = next;
        _inviteEmail.Value = "";
        _notice.Value = "Invited " + email;
    }

    private void ChangeRole(string mid, string role)
    {
        _members.Value = _members.Value.Select(m => string.Equals(m.Id, mid, StringComparison.Ordinal) ? m with { Role = role } : m).ToList();
        _notice.Value = "Updated member role to " + role;
    }

    private void RemoveMember(string mid, string label)
    {
        _members.Value = _members.Value.Where(m => !string.Equals(m.Id, mid, StringComparison.Ordinal)).ToList();
        _confirmRemoveId.Value = null;
        _notice.Value = "Removed " + label;
    }
}
