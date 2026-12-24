using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Role & permission matrix (Owner locked, Admin, Editor, Viewer) with grouped checkboxes, Duplicate role, and unsaved-changes Save bar.</summary>
public sealed partial class RolesPermissions : Component
{
    private sealed record PermissionDef(string Id, string Group, string Label);
    private sealed record RoleDef(string Id, string Name, bool Locked, HashSet<string> Grants);

    private static readonly PermissionDef[] Permissions =
    [
        new("ws.read", "Workspace", "View workspace & projects"),
        new("ws.edit", "Workspace", "Create & edit projects"),
        new("ws.delete", "Workspace", "Delete projects & archives"),
        new("team.invite", "Members", "Invite new members"),
        new("team.roles", "Members", "Manage roles & permissions"),
        new("bill.view", "Billing", "View invoices & usage"),
        new("bill.manage", "Billing", "Change plan & payment method"),
    ];

    private readonly State<List<RoleDef>> _roles = new(DefaultRoles());
    private readonly State<List<RoleDef>> _savedRoles = new(DefaultRoles());
    private readonly State<string?> _status = new((string?)null);
    private int _copySeq = 1;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<RoleDef> DefaultRoles()
    {
        string[] allIds = Permissions.Select(p => p.Id).ToArray();
        return
        [
            new("owner", "Owner", true, new HashSet<string>(allIds, StringComparer.Ordinal)),
            new("admin", "Admin", false, new HashSet<string>(["ws.read", "ws.edit", "ws.delete", "team.invite", "team.roles", "bill.view"], StringComparer.Ordinal)),
            new("editor", "Editor", false, new HashSet<string>(["ws.read", "ws.edit", "team.invite"], StringComparer.Ordinal)),
            new("viewer", "Viewer", false, new HashSet<string>(["ws.read"], StringComparer.Ordinal)),
        ];
    }

    protected override Node Build()
    {
        var roles = _roles.Value;
        var savedRoles = _savedRoles.Value;
        int dirty = CountChanges(roles, savedRoles);

        var header = BlockParts.HeaderBar(
            "Roles & permissions",
            "Configure workspace access matrix · Owner permissions remain locked",
            new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => DuplicateEditorRole(),
                Children = [BlockParts.Glyph(ArcIcons.Copy, "size-3.5"), new UIText("Duplicate Editor")],
            },
            ArcIcons.Shield);

        // Role header row
        var colHeaders = new NodeList
        {
            new Div { Class = "flex-1 min-w-[200px] text-xs font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Permission")] },
        };
        foreach (var r in roles)
        {
            colHeaders.Add(new Div
            {
                Class = "w-24 shrink-0 flex items-center justify-center gap-1 text-xs font-semibold text-foreground",
                Children =
                [
                    new UIText(r.Name),
                    r.Locked ? BlockParts.Glyph(ArcIcons.Lock, "size-3 text-muted") : new Span(),
                ],
            });
        }

        var rows = new NodeList
        {
            new Div { Class = "flex items-center gap-2 border-b border-border bg-surface-muted/40 px-5 py-2.5", Children = colHeaders },
        };

        foreach (var grp in Permissions.GroupBy(p => p.Group, StringComparer.Ordinal))
        {
            rows.Add(new Div
            {
                Class = "border-b border-border-subtle bg-surface-muted/20 px-5 py-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted",
                Children = [new UIText(grp.Key)],
            });

            foreach (var perm in grp)
            {
                string pid = perm.Id;
                var cells = new NodeList
                {
                    new Div { Class = "flex-1 min-w-[200px] text-xs text-foreground", Children = [new UIText(perm.Label)] },
                };

                foreach (var role in roles)
                {
                    string rid = role.Id;
                    bool granted = role.Grants.Contains(pid);
                    cells.Add(new Div
                    {
                        Class = "w-24 shrink-0 flex justify-center",
                        Children =
                        [
                            new Checkbox
                            {
                                Key = "m-" + rid + "-" + pid,
                                Checked = granted,
                                Disabled = role.Locked,
                                CheckedChanged = v => ToggleGrant(rid, pid, v),
                                Rest = new AttributeDictionary { ["aria-label"] = role.Name + ": " + perm.Label },
                            },
                        ],
                    });
                }

                rows.Add(new Div
                {
                    Class = "flex items-center gap-2 border-b border-border-subtle px-5 py-2.5 last:border-b-0",
                    Children = cells,
                });
            }
        }

        var body = new NodeList
        {
            header,
            new Div { Class = "overflow-x-auto flex flex-col", Children = rows },
        };

        if (dirty > 0)
        {
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-t border-border bg-accent-subtle/30 px-5 py-3 flex-wrap",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(dirty.ToString(CultureInfo.InvariantCulture) + " unsaved permission change(s)")] },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _roles.Value = CloneRoles(_savedRoles.Peek());
                                    _status.Value = "Discarded permission changes";
                                },
                                Children = [new UIText("Discard")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _savedRoles.Value = CloneRoles(_roles.Peek());
                                    _status.Value = "Saved updated role permissions";
                                },
                                Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Save matrix")],
                            },
                        ],
                    },
                ],
            });
        }
        else if (!string.IsNullOrEmpty(_status.Value))
        {
            body.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-success",
                Children = [new UIText(_status.Value)],
            });
        }

        body.Add(new BlockAnnouncer { Message = _status.Value });

        return BlockParts.Shell("arc-block-roles-permissions", Class, Rest, body);
    }

    private void ToggleGrant(string roleId, string permId, bool value)
    {
        _roles.Value = _roles.Value.Select(r =>
        {
            if (!string.Equals(r.Id, roleId, StringComparison.Ordinal) || r.Locked) return r;
            var next = new HashSet<string>(r.Grants, StringComparer.Ordinal);
            if (value) next.Add(permId);
            else next.Remove(permId);
            return r with { Grants = next };
        }).ToList();
    }

    private void DuplicateEditorRole()
    {
        var editor = _roles.Value.First(r => string.Equals(r.Id, "editor", StringComparison.Ordinal));
        int n = _copySeq++;
        var copy = new RoleDef(
            "custom-" + n.ToString(CultureInfo.InvariantCulture),
            "Custom " + n.ToString(CultureInfo.InvariantCulture),
            false,
            new HashSet<string>(editor.Grants, StringComparer.Ordinal));
        var next = new List<RoleDef>(_roles.Value) { copy };
        _roles.Value = next;
        _status.Value = "Duplicated Editor into " + copy.Name;
    }

    private static List<RoleDef> CloneRoles(List<RoleDef> source)
        => source.Select(r => r with { Grants = new HashSet<string>(r.Grants, StringComparer.Ordinal) }).ToList();

    private static int CountChanges(List<RoleDef> current, List<RoleDef> saved)
    {
        var savedById = saved.ToDictionary(r => r.Id, StringComparer.Ordinal);
        int changes = 0;
        foreach (var role in current)
        {
            if (!savedById.TryGetValue(role.Id, out var baseline))
            {
                changes++;
                continue;
            }
            foreach (string g in role.Grants)
            {
                if (!baseline.Grants.Contains(g)) changes++;
            }
            foreach (string g in baseline.Grants)
            {
                if (!role.Grants.Contains(g)) changes++;
            }
        }
        var currentIds = new HashSet<string>(current.Select(r => r.Id), StringComparer.Ordinal);
        foreach (var role in saved)
        {
            if (!currentIds.Contains(role.Id)) changes++;
        }
        return changes;
    }
}
