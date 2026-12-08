using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Keyboard-driven command palette with live search, grouped actions, shortcut badges, recents, and execution feedback.</summary>
public sealed partial class CommandPalette : Component
{
    public sealed record CommandEntry(
        string Id,
        string Label,
        string Group,
        string? Description = null,
        string? Shortcut = null,
        SvgDocument? Icon = null);

    private readonly State<string> _query = new("");
    private readonly State<int> _activeIndex = new(0);
    private readonly State<string?> _lastExecuted = new((string?)null);
    private readonly State<List<string>> _recentIds = new(["new-doc", "invite-member"]);

    public IReadOnlyList<CommandEntry> Commands { get; set; } = DefaultCommands();
    public string Placeholder { get; set; } = "Type a command or search...";
    public Action<CommandEntry>? OnExecute { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<CommandEntry> DefaultCommands() =>
    [
        new("new-doc", "Create new document", "Quick actions", "Start a blank doc in the current space", "N", ArcIcons.FilePlus),
        new("invite-member", "Invite teammate", "Quick actions", "Send a workspace invite link by email", "I", ArcIcons.Users),
        new("new-issue", "Create issue", "Quick actions", "Open a tracked task in Sprint 24", "C", ArcIcons.SquarePen),
        new("switch-theme", "Toggle dark theme", "Preferences", "Switch between light and dark appearance", "T", ArcIcons.SunMoon),
        new("open-settings", "Open workspace settings", "Navigation", "Billing, security, and team controls", ",", ArcIcons.Settings),
        new("api-keys", "Manage API keys", "Developer", "Create, inspect, or revoke access tokens", "K", ArcIcons.Key),
        new("webhooks", "Inspect webhook logs", "Developer", "View recent payloads and retry failures", "W", ArcIcons.Zap),
        new("docs-search", "Search documentation", "Help", "Jump to guides and API references", "?", ArcIcons.BookOpen),
    ];

    protected override Node Build()
    {
        var all = Commands ?? Array.Empty<CommandEntry>();
        string q = _query.Value.Trim();
        var filtered = string.IsNullOrEmpty(q)
            ? all.ToList()
            : all.Where(c =>
                c.Label.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                c.Group.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (c.Description?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

        int activeIdx = filtered.Count == 0 ? -1 : Math.Clamp(_activeIndex.Value, 0, filtered.Count - 1);

        var body = new NodeList();

        // Search bar row
        var searchRow = new Div
        {
            Class = "flex items-center gap-2.5 border-b border-border-subtle px-4 py-3",
            Children =
            [
                BlockParts.Glyph(ArcIcons.Search, "size-4 text-muted shrink-0"),
                new SearchField
                {
                    Value = _query.Value,
                    ValueChanged = v =>
                    {
                        _query.Value = v;
                        _activeIndex.Value = 0;
                    },
                    OnSubmit = _ =>
                    {
                        if (activeIdx >= 0 && activeIdx < filtered.Count)
                        {
                            Execute(filtered[activeIdx]);
                        }
                    },
                    Placeholder = Placeholder,
                    Size = ControlSize.Small,
                    ShortcutHint = "⌘K",
                    Class = "flex-1",
                },
            ],
        };
        body.Add(searchRow);

        // Recent quick pills when query is empty
        var recents = _recentIds.Value;
        if (string.IsNullOrEmpty(q) && recents.Count > 0)
        {
            var recentPills = new NodeList
            {
                new Span { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted mr-1", Children = [new UIText("Recent")] },
            };
            foreach (string rid in recents)
            {
                var found = all.FirstOrDefault(c => string.Equals(c.Id, rid, StringComparison.Ordinal));
                if (found is null) continue;
                var cmd = found;
                recentPills.Add(BlockParts.PillButton(cmd.Label, false, () => Execute(cmd), icon: cmd.Icon));
            }
            body.Add(new Div
            {
                Class = "flex items-center gap-1.5 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-4 py-2.5",
                Children = recentPills,
            });
        }

        // Grouped command list
        if (filtered.Count == 0)
        {
            body.Add(new Div
            {
                Class = "flex flex-col items-center justify-center gap-2 px-6 py-10 text-center",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Search, "size-5 text-muted"),
                    new Div { Class = "text-sm font-medium text-foreground", Children = [new UIText("No commands match \"" + q + "\"")] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("Try searching for \"issue\", \"theme\", or \"API\".")] },
                ],
            });
        }
        else
        {
            var listNodes = new NodeList();
            var groups = filtered.GroupBy(c => c.Group, StringComparer.Ordinal);
            int flatIndex = 0;
            foreach (var grp in groups)
            {
                listNodes.Add(new Div
                {
                    Class = "px-3 pt-2.5 pb-1 text-[11px] font-semibold uppercase tracking-wide text-muted",
                    Children = [new UIText(grp.Key)],
                });

                foreach (var cmd in grp)
                {
                    int idx = flatIndex++;
                    bool isActive = idx == activeIdx;
                    var captured = cmd;

                    var left = new NodeList();
                    if (cmd.Icon is not null)
                    {
                        left.Add(new Div
                        {
                            Class = BlockParts.Cn(
                                "flex size-7 shrink-0 items-center justify-center rounded-control border",
                                isActive ? "border-accent/30 bg-accent-subtle text-accent" : "border-border-subtle bg-surface-muted text-secondary"),
                            Children = [BlockParts.Glyph(cmd.Icon, "size-3.5")],
                        });
                    }
                    var labelCol = new NodeList
                    {
                        new Div { Class = "text-sm font-medium text-foreground truncate", Children = [AppBlockHelpers.HighlightText(cmd.Label, q)] },
                    };
                    if (!string.IsNullOrEmpty(cmd.Description))
                    {
                        labelCol.Add(new Div { Class = "text-xs text-secondary truncate", Children = [new UIText(cmd.Description)] });
                    }
                    left.Add(new Div { Class = "flex flex-col min-w-0", Children = labelCol });

                    var rowChildren = new NodeList
                    {
                        new Div { Class = "flex items-center gap-2.5 min-w-0 flex-1", Children = left },
                    };
                    if (!string.IsNullOrEmpty(cmd.Shortcut))
                    {
                        rowChildren.Add(new Div
                        {
                            Class = "flex items-center gap-1 shrink-0",
                            Children = [AppBlockHelpers.Kbd("⌘"), AppBlockHelpers.Kbd(cmd.Shortcut)],
                        });
                    }

                    var rowBtn = new UIButton
                    {
                        Class = BlockParts.Cn(
                            "arc-app-row flex w-full items-center justify-between gap-3 rounded-control px-3 py-2 text-left cursor-pointer outline-none",
                            isActive ? "bg-surface-muted text-foreground" : "bg-transparent hover:bg-surface-muted/70"),
                        OnClick = _ => Execute(captured),
                        OnPointerEnter = _ => _activeIndex.Value = idx,
                        Children = rowChildren,
                    };
                    rowBtn.Attributes["type"] = "button";
                    listNodes.Add(rowBtn);
                }
            }

            body.Add(new Div { Class = "flex flex-col gap-0.5 p-2 max-h-[340px] overflow-y-auto", Children = listNodes });
        }

        // Footer bar with status feedback & keyboard legend
        string? executed = _lastExecuted.Value;
        var footerChildren = new NodeList();
        if (!string.IsNullOrEmpty(executed))
        {
            footerChildren.Add(new Div
            {
                Class = "flex items-center gap-1.5 text-xs font-medium text-success",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.CircleCheck, "size-3.5"),
                    new UIText("Ran: " + executed),
                ],
            });
        }
        else
        {
            footerChildren.Add(new Div
            {
                Class = "flex items-center gap-3 text-xs text-muted",
                Children =
                [
                    new Span { Class = "inline-flex items-center gap-1", Children = [AppBlockHelpers.Kbd("↑"), AppBlockHelpers.Kbd("↓"), new UIText("Navigate")] },
                    new Span { Class = "inline-flex items-center gap-1", Children = [AppBlockHelpers.Kbd("↵"), new UIText("Run")] },
                ],
            });
        }

        footerChildren.Add(new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(filtered.Count.ToString(CultureInfo.InvariantCulture) + " commands")] },
                new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        if (activeIdx >= 0 && activeIdx < filtered.Count)
                        {
                            Execute(filtered[activeIdx]);
                        }
                    },
                    Children = [new UIText("Run selected")],
                },
            ],
        });

        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-3 border-t border-border-subtle bg-surface-muted/40 px-4 py-2.5 flex-wrap",
            Children = footerChildren,
        });

        body.Add(new BlockAnnouncer { Message = string.IsNullOrEmpty(executed) ? null : "Executed " + executed });

        var root = BlockParts.Shell("arc-block-command-palette", Class, Rest, body, "max-w-xl w-full");
        root.OnKeyDown = e =>
        {
            if (filtered.Count == 0) return;
            if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
            {
                _activeIndex.Value = (activeIdx + 1) % filtered.Count;
            }
            else if (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
            {
                _activeIndex.Value = (activeIdx - 1 + filtered.Count) % filtered.Count;
            }
            else if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) && activeIdx >= 0)
            {
                Execute(filtered[activeIdx]);
            }
        };
        return root;
    }

    private void Execute(CommandEntry cmd)
    {
        _lastExecuted.Value = cmd.Label;
        var next = new List<string> { cmd.Id };
        foreach (string id in _recentIds.Value)
        {
            if (!string.Equals(id, cmd.Id, StringComparison.Ordinal) && next.Count < 4)
            {
                next.Add(id);
            }
        }
        _recentIds.Value = next;
        OnExecute?.Invoke(cmd);
    }
}
