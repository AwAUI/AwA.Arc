using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Assistant memory manager with group filters, search, inline editing, forget-with-undo banner, filing just-noted items, and manual add form.</summary>
public sealed partial class AgentMemory : Component
{
    private sealed record MemoryEntry(string Id, string Group, string Text, string LearnedAt);

    private readonly List<MemoryEntry> _memories =
    [
        new("mem-1", "Preferences", "Prefers concise bullet summaries before deep technical explanations.", "3d ago"),
        new("mem-2", "Projects", "Leading the AwA.Arc v1.0 block library migration targeting .NET 10 and .NET 11 AOT.", "1d ago"),
        new("mem-3", "People", "Maya Lin owns design token parity; Devon Park leads build & trimming CI.", "5d ago"),
        new("mem-4", "Style", "Uses explicit using directives, nullable reference types, and avoids unnecessary comments.", "2d ago"),
        new("mem-5", "Preferences", "Keep currency figures formatted in USD with tabular numerals.", "1w ago"),
    ];

    private readonly State<string> _group = new("All");
    private readonly State<string> _query = new("");
    private readonly State<string?> _editingId = new((string?)null);
    private readonly State<string> _editDraft = new("");
    private readonly State<string?> _justNoted = new("Just noted from chat: Prefer zero-downtime webhook secret rotation guides with 24h overlap.");
    private readonly State<MemoryEntry?> _deletedUndo = new((MemoryEntry?)null);
    private readonly State<string> _newGroup = new("Preferences");
    private readonly State<string> _newText = new("");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string group = _group.Value;
        string query = _query.Value;
        string? editingId = _editingId.Value;
        string? justNoted = _justNoted.Value;
        var deleted = _deletedUndo.Value;

        var groups = new[] { "All", "Preferences", "Projects", "People", "Style" };
        var filterPills = new NodeList();
        foreach (var g in groups)
        {
            string grp = g;
            int cnt = grp == "All" ? _memories.Count : _memories.Count(m => m.Group == grp);
            filterPills.Add(BlockParts.PillButton(grp, group == grp, () => _group.Value = grp, cnt.ToString(CultureInfo.InvariantCulture)));
        }

        var filtered = _memories
            .Where(m => group == "All" || m.Group == group)
            .Where(m => string.IsNullOrWhiteSpace(query)
                || m.Text.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                || m.Group.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var body = new NodeList();

        if (!string.IsNullOrEmpty(justNoted))
        {
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 flex-wrap rounded-panel border border-accent/35 bg-accent-subtle/30 px-4 py-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Sparkles, "size-4 text-accent shrink-0"),
                            new Span { Class = "text-xs text-foreground", Children = [new UIText(justNoted)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 shrink-0",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _memories.Insert(0, new(BlockParts.NextId("mem"), "Projects", justNoted.Replace("Just noted from chat: ", "", StringComparison.Ordinal), "Just now"));
                                    _justNoted.Value = null;
                                    _announcement.Value = "Filed new memory under Projects.";
                                    _revision.Value = _revision.Peek() + 1;
                                },
                                Children = [new UIText("File to Projects")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ => _justNoted.Value = null,
                                Children = [new UIText("Dismiss")],
                            },
                        ],
                    },
                ],
            });
        }

        if (deleted is not null)
        {
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 rounded-control border border-warning/35 bg-warning-subtle px-3.5 py-2.5 text-xs",
                Children =
                [
                    new Span { Class = "text-foreground", Children = [new UIText($"Forgot memory: “{deleted.Text}”")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _memories.Insert(0, deleted);
                            _deletedUndo.Value = null;
                            _announcement.Value = "Restored forgotten memory.";
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5 mr-1"), new UIText("Undo")],
                    },
                ],
            });
        }

        var rows = new NodeList();
        foreach (var item in filtered)
        {
            bool isEditing = editingId == item.Id;
            if (isEditing)
            {
                rows.Add(new Div
                {
                    Class = "flex flex-col gap-2 rounded-control border border-accent bg-surface-raised p-3",
                    Children =
                    [
                        new Input
                        {
                            Key = item.Id + "-edit-input",
                            Value = _editDraft.Value,
                            ValueChanged = v => _editDraft.Value = v,
                            Size = ControlSize.Small,
                        },
                        new Div
                        {
                            Class = "flex items-center justify-end gap-2",
                            Children =
                            [
                                new ArcButton
                                {
                                    Key = item.Id + "-cancel",
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _editingId.Value = null,
                                    Children = [new UIText("Cancel")],
                                },
                                new ArcButton
                                {
                                    Key = item.Id + "-save",
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        int idx = _memories.FindIndex(m => m.Id == item.Id);
                                        if (idx >= 0 && !string.IsNullOrWhiteSpace(_editDraft.Peek()))
                                        {
                                            _memories[idx] = item with { Text = _editDraft.Peek().Trim(), LearnedAt = "Edited just now" };
                                        }
                                        _editingId.Value = null;
                                        _announcement.Value = "Updated memory.";
                                        _revision.Value = _revision.Peek() + 1;
                                    },
                                    Children = [new UIText("Save")],
                                },
                            ],
                        },
                    ],
                });
            }
            else
            {
                rows.Add(new Div
                {
                    Class = "flex items-start justify-between gap-3 rounded-control border border-border bg-surface-raised px-3.5 py-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-1 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new Badge { Key = item.Id + "-grp", Variant = BadgeVariant.Default, Children = [new UIText(item.Group)] },
                                        new Span { Class = "text-[11px] text-muted", Children = [new UIText(item.LearnedAt)] },
                                    ],
                                },
                                new Div { Class = "text-xs text-foreground leading-relaxed", Children = AiBlockParts.HighlightMatches(item.Text, query) },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1 shrink-0",
                            Children =
                            [
                                new ArcButton
                                {
                                    Key = item.Id + "-edit",
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        _editingId.Value = item.Id;
                                        _editDraft.Value = item.Text;
                                    },
                                    Children = [BlockParts.Glyph(ArcIcons.Pencil, "size-3.5")],
                                },
                                new ArcButton
                                {
                                    Key = item.Id + "-del",
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        _memories.RemoveAll(m => m.Id == item.Id);
                                        _deletedUndo.Value = item;
                                        _announcement.Value = "Memory forgotten. Undo available.";
                                        _revision.Value = _revision.Peek() + 1;
                                    },
                                    Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5 text-danger")],
                                },
                            ],
                        },
                    ],
                });
            }
        }

        body.Add(new Div { Class = "flex flex-col gap-2", Children = rows });

        var addGroupOptions = new SelectOption[]
        {
            new("Preferences", "Preferences"),
            new("Projects", "Projects"),
            new("People", "People"),
            new("Style", "Style"),
        };

        void AddMemory()
        {
            string txt = _newText.Peek().Trim();
            if (string.IsNullOrEmpty(txt)) return;
            _memories.Insert(0, new(BlockParts.NextId("mem"), _newGroup.Peek(), txt, "Added just now"));
            _newText.Value = "";
            _announcement.Value = "Added new memory.";
            _revision.Value = _revision.Peek() + 1;
        }

        body.Add(new Div
        {
            Class = "flex items-center gap-2 flex-wrap border-t border-border-subtle pt-3",
            Children =
            [
                new Select
                {
                    Options = addGroupOptions,
                    Value = _newGroup.Value,
                    ValueChanged = v => _newGroup.Value = v,
                    Size = ControlSize.Small,
                    Class = "w-36",
                },
                new Input
                {
                    Value = _newText.Value,
                    ValueChanged = v => _newText.Value = v,
                    Placeholder = "Add something the assistant should remember...",
                    Size = ControlSize.Small,
                    Class = "flex-1 min-w-[200px]",
                    OnSubmit = _ => AddMemory(),
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => AddMemory(),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5 mr-1"), new UIText("Remember")],
                },
            ],
        });

        return BlockParts.Shell(
            "arc-block-agent-memory",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Agent memory",
                    "Inspect, edit, or forget facts your assistant carries across sessions.",
                    new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"{_memories.Count} memories")] },
                    ArcIcons.Brain),
                new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = filterPills },
                        new SearchField
                        {
                            Value = query,
                            ValueChanged = v => _query.Value = v,
                            Placeholder = "Search memories...",
                            Size = ControlSize.Small,
                            Class = "w-48",
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-3 p-5", Children = body },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
