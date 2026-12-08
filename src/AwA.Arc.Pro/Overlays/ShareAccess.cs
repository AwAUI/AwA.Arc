using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Access role assigned to a collaborator in <see cref="ShareAccess"/>.</summary>
public enum ShareRole
{
    Viewer,
    Commenter,
    Editor,
    Admin,
}

/// <summary>General link visibility scope in <see cref="ShareAccess"/>.</summary>
public enum ShareLinkScope
{
    Restricted,
    Workspace,
    AnyoneWithLink,
}

/// <summary>Directory contact suggested while typing in <see cref="ShareAccess"/>.</summary>
public sealed record ShareContact(
    string Name,
    string Email);

/// <summary>Collaborator entry rendered inside <see cref="ShareAccess"/>.</summary>
public sealed record ShareMember(
    string Id,
    string Name,
    string Email,
    ShareRole Role,
    bool IsOwner = false,
    bool Pending = false);

/// <summary>
/// Arc Pro share access panel: validated email chips with directory suggestions, rolling collaborator
/// count, morphing role switcher, newly-invited row accent highlight, remove-with-undo bar,
/// animated Lock↔Globe general access switcher, and fixed-width Copy link button.
/// </summary>
public sealed partial class ShareAccess : Component
{
    private readonly State<List<ShareMember>> _members = new(() => new List<ShareMember>());
    private readonly State<string> _inviteEmail = new("");
    private readonly State<List<string>> _chips = new(() => new List<string>());
    private readonly State<string?> _validationError = new((string?)null);
    private readonly State<ShareRole> _inviteRole = new(ShareRole.Editor);
    private readonly State<ShareLinkScope> _scope = new(ShareLinkScope.Restricted);
    private readonly State<ShareRole> _linkRole = new(ShareRole.Viewer);
    private readonly State<string?> _status = new((string?)null);
    private readonly State<string?> _recentAddedId = new((string?)null);
    private readonly State<(ShareMember Member, int Index)?> _removedUndo = new(((ShareMember, int)?)null);

    private IDisposable? _highlightTimer;
    private bool _initialized;

    public string Title { get; set; } = "Share “Q3 launch plan”";
    public string? Description { get; set; }
    public string ShareUrl { get; set; } = "https://uiarc.dev/files/q3-launch-plan";
    public string? SelfId { get; set; }
    public IReadOnlyList<ShareMember>? DefaultMembers { get; set; }
    public IReadOnlyList<ShareContact>? Directory { get; set; }
    public ShareLinkScope DefaultScope { get; set; } = ShareLinkScope.Restricted;
    public Action<ShareMember>? OnInvite { get; set; }
    public Action<ShareMember, ShareRole>? OnRoleChange { get; set; }
    public Action<ShareMember>? OnRemoveMember { get; set; }
    public Action<ShareLinkScope, ShareRole>? OnScopeChange { get; set; }
    public Action? OnDone { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _highlightTimer?.Dispose();
        _highlightTimer = null;
    }

    protected override Node Build()
    {
        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _scope.Value = DefaultScope;
                if (DefaultMembers is { Count: > 0 })
                {
                    _members.Value = new List<ShareMember>(DefaultMembers);
                }
            }
            return null;
        });

        var storedMembers = _members.Value;
        IReadOnlyList<ShareMember> members = _initialized
            ? storedMembers
            : (DefaultMembers ?? Array.Empty<ShareMember>());
        string email = _inviteEmail.Value;
        var chips = _chips.Value;
        string? valErr = _validationError.Value;
        var inviteRole = _inviteRole.Value;
        var storedScope = _scope.Value;
        var scope = _initialized ? storedScope : DefaultScope;
        var linkRole = _linkRole.Value;
        string? status = _status.Value;
        string? recentId = _recentAddedId.Value;
        var undoState = _removedUndo.Value;

        // 1. Header
        var headerChildren = new NodeList
        {
            new UIText(Title) { Class = "text-base font-semibold tracking-tight text-foreground" },
        };
        if (!string.IsNullOrEmpty(Description))
        {
            headerChildren.Add(new UIText(Description) { Class = "text-xs text-secondary" });
        }

        // 2. Email chips + input + directory suggestions + invite role & button
        var fieldInner = new NodeList();
        for (int i = 0; i < chips.Count; i++)
        {
            string chipText = chips[i];
            bool valid = IsValidEmail(chipText);
            var chipNode = new Span
            {
                Key = "chip-" + chipText,
                Class = ArcProParts.Cn(
                    "inline-flex items-center gap-1 rounded-pill border px-2 py-0.5 text-xs font-medium animate-arc-menu-item-in",
                    valid
                        ? "border-border bg-surface-muted text-foreground"
                        : "border-danger/40 bg-danger-subtle text-danger"),
                Children =
                [
                    new UIText(chipText),
                    new UIButton
                    {
                        Class = "inline-flex size-4 items-center justify-center rounded-pill border-0 bg-transparent p-0 text-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => RemoveChip(chipText),
                        Children = [ArcProParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
                    },
                ],
            };
            fieldInner.Add(chipNode);
        }

        var emailInput = new UIInput
        {
            Value = email,
            Placeholder = chips.Count > 0 ? "Add another..." : "Add people by name or email...",
            Class = "h-8 min-w-[140px] flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                string next = e.Value;
                if (next.EndsWith(',') || next.EndsWith(';'))
                {
                    AddChip(next.TrimEnd(',', ';'));
                }
                else
                {
                    _inviteEmail.Value = next;
                    _validationError.Value = null;
                }
            },
            OnSubmit = _ => InviteCurrent(),
        };
        emailInput.Attributes["aria-label"] = "Email address";
        fieldInner.Add(emailInput);

        var chipField = new Div
        {
            Class = ArcProParts.Cn(
                "flex min-h-10 flex-1 min-w-0 flex-wrap items-center gap-1.5 rounded-control border bg-surface px-2.5 py-1 transition-colors focus-within:border-border-strong",
                valErr is not null ? "border-danger" : "border-border"),
            Children = fieldInner,
        };

        var roleToggle = BuildRoleCycleButton(inviteRole, next => _inviteRole.Value = next, "min-w-[106px]");

        var inviteBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Small,
            Disabled = string.IsNullOrWhiteSpace(email) && chips.Count == 0,
            OnClick = _ => InviteCurrent(),
            Children = [new UIText("Invite")],
        };

        var inviteSectionChildren = new NodeList
        {
            new Div { Class = "flex items-center gap-2", Children = [chipField, roleToggle, inviteBtn] },
        };

        if (!string.IsNullOrEmpty(valErr))
        {
            inviteSectionChildren.Add(new Div
            {
                Class = "flex items-center gap-1.5 text-xs text-danger animate-arc-menu-item-in",
                Children =
                [
                    ArcProParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0"),
                    new UIText(valErr),
                ],
            });
        }

        // Directory suggestions dropdown when typing
        string trimmedQuery = email.Trim();
        if (trimmedQuery.Length > 0 && Directory is { Count: > 0 } dir)
        {
            var existingEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < members.Count; i++) existingEmails.Add(members[i].Email);
            for (int i = 0; i < chips.Count; i++) existingEmails.Add(chips[i]);

            var matches = new List<ShareContact>();
            for (int i = 0; i < dir.Count && matches.Count < 4; i++)
            {
                var c = dir[i];
                if (existingEmails.Contains(c.Email)) continue;
                if (c.Name.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase)
                    || c.Email.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(c);
                }
            }

            if (matches.Count > 0)
            {
                var sugNodes = new NodeList(matches.Count);
                for (int i = 0; i < matches.Count; i++)
                {
                    var contact = matches[i];
                    var sugBtn = new UIButton
                    {
                        Key = contact.Email,
                        Class = "flex w-full items-center gap-2.5 rounded-control border-0 bg-transparent px-2.5 py-1.5 text-left hover:bg-surface-muted transition-colors cursor-pointer",
                        OnClick = _ => AddChip(contact.Email),
                        Children =
                        [
                            new Avatar { Name = contact.Name, Size = ControlSize.Small },
                            new Div
                            {
                                Class = "flex min-w-0 flex-1 flex-col",
                                Children =
                                [
                                    new UIText(contact.Name) { Class = "truncate text-xs font-medium text-foreground" },
                                    new UIText(contact.Email) { Class = "truncate text-[11px] text-muted" },
                                ],
                            },
                        ],
                    };
                    sugBtn.Attributes["type"] = "button";
                    sugNodes.Add(sugBtn);
                }

                inviteSectionChildren.Add(new Div
                {
                    Class = "flex flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-raised animate-arc-menu-in",
                    Children = sugNodes,
                });
            }
        }

        // 3. People with access + rolling count
        var memberRows = new NodeList(members.Count);
        for (int i = 0; i < members.Count; i++)
        {
            var m = members[i];
            bool isSelf = !string.IsNullOrEmpty(SelfId) && string.Equals(m.Id, SelfId, StringComparison.Ordinal);
            bool isRecent = string.Equals(recentId, m.Id, StringComparison.Ordinal);
            var rightControls = new NodeList();
            if (m.IsOwner)
            {
                rightControls.Add(new Span("Owner") { Class = "px-2.5 text-xs font-medium text-muted" });
            }
            else
            {
                rightControls.Add(BuildRoleCycleButton(m.Role, next => UpdateRole(m, next), "min-w-[104px]"));
                var removeBtn = new UIButton
                {
                    Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-control border-0 bg-transparent p-0 text-muted hover:bg-danger-subtle hover:text-danger arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => RemoveMember(m),
                    Children = [ArcProParts.Glyph(ArcIcons.X, "size-3.5 pointer-events-none")],
                };
                removeBtn.Attributes["type"] = "button";
                removeBtn.Attributes["aria-label"] = "Remove " + m.Name;
                removeBtn.Attributes["data-slot"] = "arc-share-remove";
                rightControls.Add(removeBtn);
            }

            var nameLineChildren = new NodeList
            {
                new UIText(m.Name) { Class = "truncate text-sm font-medium text-foreground" },
            };
            if (isSelf)
            {
                nameLineChildren.Add(new Span("(you)") { Class = "text-xs text-muted shrink-0" });
            }
            if (m.Pending)
            {
                nameLineChildren.Add(new Span("Pending") { Class = "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-muted shrink-0" });
            }

            var row = new Div
            {
                Key = m.Id,
                Class = ArcProParts.Cn(
                    "flex h-[52px] items-center justify-between gap-3 rounded-control px-1.5 -mx-1.5 transition-colors",
                    isRecent ? "bg-accent-subtle/60" : null),
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 items-center gap-3",
                        Children =
                        [
                            new Avatar { Name = m.Name, Size = ControlSize.Small },
                            new Div
                            {
                                Class = "flex min-w-0 flex-1 flex-col",
                                Children =
                                [
                                    new Div { Class = "flex items-center gap-1.5", Children = nameLineChildren },
                                    new UIText(m.Email) { Class = "truncate text-xs text-muted" },
                                ],
                            },
                        ],
                    },
                    new Div { Class = "flex shrink-0 items-center gap-1.5", Children = rightControls },
                ],
            };
            row.Attributes["data-slot"] = "arc-share-member";
            memberRows.Add(row);
        }

        var peopleChildren = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-1.5 text-xs font-medium text-secondary",
                Children =
                [
                    new UIText("People with access"),
                    new ArcRollingDigits
                    {
                        Text = members.Count.ToString(CultureInfo.InvariantCulture),
                        Class = "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[11px] font-semibold tabular-nums text-foreground",
                    },
                ],
            },
            new Div
            {
                Class = "max-h-[260px] overflow-y-auto divide-y divide-border-subtle",
                Children = memberRows,
            },
        };

        // Undo removal bar
        if (undoState.HasValue)
        {
            var removed = undoState.Value.Member;
            var undoBtn = new UIButton("Undo")
            {
                Class = "h-6 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted cursor-pointer",
                OnClick = _ => UndoRemove(),
            };
            undoBtn.Attributes["type"] = "button";
            undoBtn.Attributes["data-slot"] = "arc-share-undo";

            peopleChildren.Add(new Div
            {
                Class = "mt-1 flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted/70 px-3 py-1.5 text-xs text-secondary animate-arc-menu-item-in",
                Children =
                [
                    new UIText($"Removed {removed.Name}"),
                    undoBtn,
                ],
            });
        }

        var peopleSection = new Div { Class = "flex flex-col gap-1.5", Children = peopleChildren };

        // 4. General access link scope (Lock <-> Globe icon swap + sliding link role)
        var (scopeIcon, scopeTitle, scopeSubtitle) = scope switch
        {
            ShareLinkScope.Restricted => (ArcIcons.Lock, "Restricted", "Only people with access can open"),
            ShareLinkScope.AnyoneWithLink => (ArcIcons.Globe, "Anyone with the link", "Anyone on the internet with the link"),
            _ => (ArcIcons.Users, "Workspace members", "Anyone in your workspace can open"),
        };

        var scopeBtn = new UIButton
        {
            Class = "flex min-w-0 flex-1 items-center gap-3 rounded-control border-0 bg-transparent p-1.5 -ml-1.5 text-left whitespace-normal hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => CycleScope(scope),
            Children =
            [
                new Div
                {
                    Class = "flex size-9 shrink-0 items-center justify-center rounded-pill border border-border bg-surface-muted text-foreground",
                    Children =
                    [
                        new ArcBlurSwap
                        {
                            ContentKey = scope.ToString(),
                            Mode = ArcSwapMode.Pop,
                            Content = ArcProParts.Glyph(scopeIcon, "size-[18px] pointer-events-none"),
                        },
                    ],
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1",
                            Children =
                            [
                                new UIText(scopeTitle) { Class = "text-sm font-medium text-foreground" },
                                ArcProParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted pointer-events-none"),
                            ],
                        },
                        new ArcBlurSwap
                        {
                            ContentKey = scopeSubtitle,
                            Mode = ArcSwapMode.BlurSwap,
                            Class = "justify-start",
                            Content = new UIText(scopeSubtitle) { Class = "text-xs text-secondary" },
                        },
                    ],
                },
            ],
        };
        scopeBtn.Attributes["type"] = "button";
        scopeBtn.Attributes["data-slot"] = "arc-share-scope";

        var generalRowChildren = new NodeList { scopeBtn };
        if (scope != ShareLinkScope.Restricted)
        {
            generalRowChildren.Add(new Div
            {
                Class = "animate-arc-menu-item-in",
                Children =
                [
                    BuildRoleCycleButton(linkRole, next =>
                    {
                        _linkRole.Value = next;
                        OnScopeChange?.Invoke(_scope.Peek(), next);
                    }, "min-w-[100px]"),
                ],
            });
        }

        var generalSection = new Div
        {
            Class = "flex flex-col gap-2 border-t border-border-subtle pt-4",
            Children =
            [
                new UIText("General access") { Class = "text-xs font-medium text-secondary" },
                new Div { Class = "flex items-center justify-between gap-2", Children = generalRowChildren },
            ],
        };

        // 5. Footer with Copy link + optional Done button / status
        var footerRight = new NodeList();
        if (OnDone is not null)
        {
            footerRight.Add(new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => OnDone.Invoke(),
                Children = [new UIText("Done")],
            });
        }
        else
        {
            footerRight.Add(new UIText(status ?? "Changes save automatically")
            {
                Class = "truncate text-xs text-muted",
            });
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-3 border-t border-border-subtle pt-4",
            Children =
            [
                new CopyButton
                {
                    Text = ShareUrl,
                    Label = "Copy link",
                    CopiedLabel = "Link copied",
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                },
                new Div { Class = "flex items-center gap-2", Children = footerRight },
            ],
        };

        return ArcProParts.Style(
            new Div
            {
                Children =
                [
                    new Div { Class = "flex flex-col gap-1", Children = headerChildren },
                    new Div { Class = "flex flex-col gap-1.5", Children = inviteSectionChildren },
                    peopleSection,
                    generalSection,
                    footer,
                ],
            },
            "arc-share-access",
            "flex w-full max-w-[460px] flex-col gap-5 rounded-surface border border-border bg-surface-raised p-6 shadow-floating text-foreground",
            Class,
            Rest);
    }

    private static string RoleLabel(ShareRole role) => role switch
    {
        ShareRole.Editor => "Can edit",
        ShareRole.Commenter => "Can comment",
        ShareRole.Admin => "Admin",
        _ => "Can view",
    };

    private static Node BuildRoleCycleButton(ShareRole current, Action<ShareRole> onChange, string widthClass)
    {
        var next = current switch
        {
            ShareRole.Viewer => ShareRole.Commenter,
            ShareRole.Commenter => ShareRole.Editor,
            ShareRole.Editor => ShareRole.Viewer,
            _ => ShareRole.Editor,
        };

        string label = RoleLabel(current);
        var btn = new UIButton
        {
            Class = ArcProParts.Cn(
                "inline-flex h-8 shrink-0 items-center justify-between gap-1.5 rounded-control border border-border bg-surface px-2.5 py-0 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                widthClass),
            OnClick = _ => onChange(next),
            Children =
            [
                new ArcBlurSwap
                {
                    ContentKey = label,
                    Mode = ArcSwapMode.BlurSwap,
                    Content = new UIText(label) { Class = "whitespace-nowrap" },
                },
                ArcProParts.Glyph(ArcIcons.ChevronDown, "size-3 text-muted pointer-events-none"),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-share-role";
        return btn;
    }

    private void AddChip(string raw)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            _inviteEmail.Value = "";
            return;
        }
        var next = new List<string>(_chips.Peek());
        bool exists = false;
        for (int i = 0; i < next.Count; i++)
        {
            if (string.Equals(next[i], trimmed, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
        }
        if (!exists)
        {
            next.Add(trimmed);
        }
        _chips.Value = next;
        _inviteEmail.Value = "";
        _validationError.Value = IsValidEmail(trimmed) ? null : $"“{trimmed}” doesn't look like a valid email address.";
    }

    private void RemoveChip(string chip)
    {
        var next = new List<string>(_chips.Peek());
        next.Remove(chip);
        _chips.Value = next;
        _validationError.Value = null;
    }

    private void InviteCurrent()
    {
        var toInvite = new List<string>(_chips.Peek());
        string raw = _inviteEmail.Peek().Trim();
        if (raw.Length > 0) toInvite.Add(raw);
        if (toInvite.Count == 0) return;

        var list = new List<ShareMember>(_initialized ? _members.Peek() : (DefaultMembers ?? Array.Empty<ShareMember>()));
        ShareMember? lastAdded = null;

        for (int i = 0; i < toInvite.Count; i++)
        {
            string entry = toInvite[i];
            string email = entry.Contains('@', StringComparison.Ordinal)
                ? entry
                : entry.ToLowerInvariant().Replace(' ', '.') + "@fieldwork.example";
            string name = ResolveDirectoryName(email) ?? FormatEmailName(email);
            var added = new ShareMember(ArcProParts.NextId("member"), name, email, _inviteRole.Peek(), Pending: true);
            list.Add(added);
            lastAdded = added;
            OnInvite?.Invoke(added);
        }

        _initialized = true;
        _members.Value = list;
        _chips.Value = new List<string>();
        _inviteEmail.Value = "";
        _validationError.Value = null;
        _removedUndo.Value = null;
        if (lastAdded is not null)
        {
            _status.Value = "Invited " + lastAdded.Name;
            HighlightAdded(lastAdded.Id);
        }
    }

    private string? ResolveDirectoryName(string email)
    {
        if (Directory is null) return null;
        for (int i = 0; i < Directory.Count; i++)
        {
            if (string.Equals(Directory[i].Email, email, StringComparison.OrdinalIgnoreCase))
            {
                return Directory[i].Name;
            }
        }
        return null;
    }

    private void HighlightAdded(string id)
    {
        _highlightTimer?.Dispose();
        _recentAddedId.Value = id;
        if (Root?.Clock is { } clock)
        {
            _highlightTimer = clock.Schedule(TimeSpan.FromMilliseconds(1000), () =>
            {
                _highlightTimer = null;
                if (IsMounted) _recentAddedId.Value = null;
            });
        }
    }

    private void UpdateRole(ShareMember member, ShareRole nextRole)
    {
        var src = _initialized ? _members.Peek() : (DefaultMembers ?? Array.Empty<ShareMember>());
        var list = new List<ShareMember>(src.Count);
        for (int i = 0; i < src.Count; i++)
        {
            list.Add(string.Equals(src[i].Id, member.Id, StringComparison.Ordinal)
                ? src[i] with { Role = nextRole }
                : src[i]);
        }
        _initialized = true;
        _members.Value = list;
        _status.Value = member.Name + " · " + RoleLabel(nextRole);
        OnRoleChange?.Invoke(member, nextRole);
    }

    private void RemoveMember(ShareMember member)
    {
        var src = _initialized ? _members.Peek() : (DefaultMembers ?? Array.Empty<ShareMember>());
        var list = new List<ShareMember>(src.Count);
        int idx = 0;
        for (int i = 0; i < src.Count; i++)
        {
            if (string.Equals(src[i].Id, member.Id, StringComparison.Ordinal))
            {
                idx = i;
            }
            else
            {
                list.Add(src[i]);
            }
        }
        _initialized = true;
        _members.Value = list;
        _removedUndo.Value = (member, idx);
        _status.Value = "Removed " + member.Name;
        OnRemoveMember?.Invoke(member);
    }

    private void UndoRemove()
    {
        var undo = _removedUndo.Peek();
        if (!undo.HasValue) return;
        var list = new List<ShareMember>(_members.Peek());
        int idx = Math.Clamp(undo.Value.Index, 0, list.Count);
        list.Insert(idx, undo.Value.Member);
        _members.Value = list;
        _removedUndo.Value = null;
        _status.Value = "Restored " + undo.Value.Member.Name;
        HighlightAdded(undo.Value.Member.Id);
    }

    private void CycleScope(ShareLinkScope current)
    {
        var next = current switch
        {
            ShareLinkScope.Restricted => ShareLinkScope.AnyoneWithLink,
            ShareLinkScope.AnyoneWithLink => ShareLinkScope.Workspace,
            _ => ShareLinkScope.Restricted,
        };
        _initialized = true;
        _scope.Value = next;
        _status.Value = "Link access updated";
        OnScopeChange?.Invoke(next, _linkRole.Peek());
    }

    private static bool IsValidEmail(string text)
    {
        int at = text.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && at < text.Length - 2 && text.IndexOf('.', at) > at + 1;
    }

    private static string FormatEmailName(string email)
    {
        int at = email.IndexOf('@', StringComparison.Ordinal);
        string local = at > 0 ? email[..at] : email;
        string[] parts = local.Split(['.', '_', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return email;
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i] = char.ToUpperInvariant(parts[i][0]) + (parts[i].Length > 1 ? parts[i][1..] : "");
        }
        return string.Join(' ', parts);
    }
}
