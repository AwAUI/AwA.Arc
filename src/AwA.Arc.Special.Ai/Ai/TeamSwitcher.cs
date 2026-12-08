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

/// <summary>Workspace entry shown in <see cref="TeamSwitcher"/>.</summary>
public sealed record TeamSwitcherWorkspace(
    string Id,
    string Name,
    string? Plan = null,
    int? Members = null,
    string? Role = null);

/// <summary>
/// Workspace and team switcher with brand-tinted monogram tiles, plan &amp; member metadata,
/// searchable workspace dropdown panel, and inline workspace creation.
/// </summary>
public sealed partial class TeamSwitcher : Component
{
    private static readonly TeamSwitcherWorkspace[] s_defaultWorkspaces =
    [
        new("ws-arc", "Arc Studio", "Enterprise", 24, "Owner"),
        new("ws-northwind", "Northwind Core", "Pro", 11, "Admin"),
        new("ws-kestrel", "Kestrel Research", "Team", 6, "Member"),
        new("ws-personal", "Personal Sandbox", "Free", 1, "Owner"),
    ];

    private readonly State<string> _selectedId = new("ws-arc");
    private readonly State<bool> _isOpen = new(false);
    private readonly State<string> _search = new("");
    private readonly State<bool> _creating = new(false);
    private readonly State<string> _newName = new("");
    private readonly State<IReadOnlyList<TeamSwitcherWorkspace>?> _added = new((IReadOnlyList<TeamSwitcherWorkspace>?)null);

    public IReadOnlyList<TeamSwitcherWorkspace>? Workspaces { get; set; }
    public string? SelectedId { get; set; }
    public bool AllowCreate { get; set; } = true;
    public Action<TeamSwitcherWorkspace>? OnSwitch { get; set; }
    public Action<TeamSwitcherWorkspace>? OnWorkspaceCreated { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var all = Combine(Workspaces ?? s_defaultWorkspaces, _added.Value);
        string activeId = SelectedId ?? _selectedId.Value;
        var active = FindById(all, activeId) ?? (all.Count > 0 ? all[0] : new TeamSwitcherWorkspace("ws-0", "Workspace", "Free", 1, "Owner"));
        int activeIdx = IndexOf(all, active.Id);
        bool open = _isOpen.Value;
        string query = _search.Value;
        bool creating = _creating.Value;

        var trigger = new UIButton
        {
            Class = "flex w-full items-center justify-between gap-3 rounded-panel border border-border bg-surface px-3 py-2.5 text-left hover:border-border-strong transition-colors cursor-pointer shadow-resting",
            OnClick = _ => _isOpen.Value = !_isOpen.Peek(),
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        WorkspaceTile(active.Name, ArcSpecialAiParts.SeriesColor(tokens, Math.Max(0, activeIdx)), "size-8 text-xs"),
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(active.Name) { Class = "truncate text-xs font-semibold text-foreground" },
                                new UIText(FormatMeta(active)) { Class = "truncate text-[11px] text-muted" },
                            ],
                        },
                    ],
                },
                ArcSpecialAiParts.Glyph(open ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-4 shrink-0 text-muted"),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-slot"] = "arc-team-switcher-trigger";

        var children = new NodeList(2) { trigger };

        if (open)
        {
            var menuChildren = new NodeList(4);

            var searchInput = new UIInput
            {
                Value = query,
                Placeholder = "Filter workspaces...",
                Class = "w-full rounded-control border border-border-subtle bg-surface-muted/50 px-2.5 py-1.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
                OnInput = e => _search.Value = e.Value,
            };
            searchInput.Attributes["data-slot"] = "arc-team-switcher-search";
            menuChildren.Add(searchInput);

            var list = new Div { Class = "flex flex-col gap-0.5" };
            list.Attributes["data-slot"] = "arc-team-switcher-list";
            string trimmed = query.Trim();

            for (int i = 0; i < all.Count; i++)
            {
                var ws = all[i];
                if (trimmed.Length > 0 && !ws.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase)) continue;
                bool isCurrent = string.Equals(ws.Id, active.Id, StringComparison.Ordinal);

                var row = new UIButton
                {
                    Class = ArcSpecialAiParts.Cn(
                        "flex w-full items-center justify-between gap-2 rounded-control px-2 py-1.5 text-left transition-colors cursor-pointer",
                        isCurrent ? "bg-accent-subtle/60 text-foreground" : "hover:bg-surface-muted text-secondary hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _selectedId.Value = ws.Id;
                        _isOpen.Value = false;
                        OnSwitch?.Invoke(ws);
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                WorkspaceTile(ws.Name, ArcSpecialAiParts.SeriesColor(tokens, i), "size-6 text-[10px]"),
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new UIText(ws.Name) { Class = "truncate text-xs font-medium text-foreground" },
                                        new UIText(FormatMeta(ws)) { Class = "truncate text-[10px] text-muted" },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5 shrink-0",
                            Children =
                            [
                                new UIText(ws.Role ?? "") { Class = "text-[10px] text-muted" },
                                isCurrent ? ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5 text-accent") : null,
                            ],
                        },
                    ],
                };
                row.Attributes["type"] = "button";
                row.Attributes["data-slot"] = "arc-team-switcher-item";
                list.Children.Add(row);
            }
            menuChildren.Add(list);

            if (AllowCreate)
            {
                if (creating)
                {
                    var nameInput = new UIInput
                    {
                        Value = _newName.Value,
                        Placeholder = "New workspace name",
                        Class = "flex-1 min-w-0 rounded-control border border-border bg-surface px-2 py-1 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
                        OnInput = e => _newName.Value = e.Value,
                        OnSubmit = _ => CreateWorkspace(),
                    };
                    nameInput.Attributes["data-slot"] = "arc-team-switcher-create-input";

                    var saveBtn = new UIButton
                    {
                        Class = "rounded-control bg-accent px-2.5 py-1 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer shrink-0",
                        OnClick = _ => CreateWorkspace(),
                        Children = [new UIText("Add")],
                    };
                    saveBtn.Attributes["type"] = "button";

                    menuChildren.Add(new Div
                    {
                        Class = "flex items-center gap-1.5 border-t border-border-subtle pt-2",
                        Children = [nameInput, saveBtn],
                    });
                }
                else
                {
                    var createBtn = new UIButton
                    {
                        Class = "flex w-full items-center gap-2 rounded-control border-t border-border-subtle px-2 pt-2 pb-1 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
                        OnClick = _ => _creating.Value = true,
                        Children = [ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3.5 text-accent"), new UIText("Create workspace")],
                    };
                    createBtn.Attributes["type"] = "button";
                    createBtn.Attributes["data-slot"] = "arc-team-switcher-create";
                    menuChildren.Add(createBtn);
                }
            }

            var menu = new Div
            {
                Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface p-2.5 shadow-raised",
                Children = menuChildren,
            };
            menu.Attributes["data-slot"] = "arc-team-switcher-menu";
            children.Add(menu);
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-team-switcher",
            "flex w-full max-w-[300px] flex-col gap-1.5",
            Class,
            Rest);
    }

    private void CreateWorkspace()
    {
        string name = _newName.Peek().Trim();
        if (name.Length == 0) return;

        var ws = new TeamSwitcherWorkspace(ArcSpecialAiParts.NextId("ws"), name, "Free", 1, "Owner");
        var list = new List<TeamSwitcherWorkspace>();
        if (_added.Peek() is { } existing) list.AddRange(existing);
        list.Add(ws);
        _added.Value = list;
        _selectedId.Value = ws.Id;
        _newName.Value = "";
        _creating.Value = false;
        _isOpen.Value = false;
        OnWorkspaceCreated?.Invoke(ws);
        OnSwitch?.Invoke(ws);
    }

    private static Div WorkspaceTile(string name, Color color, string sizeClass)
    {
        string letter = string.IsNullOrWhiteSpace(name) ? "W" : new string(char.ToUpperInvariant(name[0]), 1);
        return new Div
        {
            Class = ArcSpecialAiParts.Cn("flex shrink-0 items-center justify-center rounded-control font-semibold text-surface", sizeClass),
            Style = "background-color: " + ArcSpecialAiParts.CssColor(color) + ";",
            Children = [new UIText(letter)],
        };
    }

    private static string FormatMeta(TeamSwitcherWorkspace ws)
    {
        string plan = ws.Plan ?? "Workspace";
        if (ws.Members.HasValue)
        {
            return FormattableString.Invariant($"{plan} · {ws.Members.Value} {(ws.Members.Value == 1 ? "member" : "members")}");
        }
        return plan;
    }

    private static IReadOnlyList<TeamSwitcherWorkspace> Combine(
        IReadOnlyList<TeamSwitcherWorkspace> primary,
        IReadOnlyList<TeamSwitcherWorkspace>? added)
    {
        if (added is null || added.Count == 0) return primary;
        var list = new List<TeamSwitcherWorkspace>(primary.Count + added.Count);
        for (int i = 0; i < primary.Count; i++) list.Add(primary[i]);
        for (int i = 0; i < added.Count; i++) list.Add(added[i]);
        return list;
    }

    private static TeamSwitcherWorkspace? FindById(IReadOnlyList<TeamSwitcherWorkspace> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return list[i];
        }
        return null;
    }

    private static int IndexOf(IReadOnlyList<TeamSwitcherWorkspace> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return 0;
    }
}
