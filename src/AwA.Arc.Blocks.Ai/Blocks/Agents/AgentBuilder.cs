using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Split agent configuration workspace beside a live test chat pane with token counting, tool switches, knowledge indexing, and save/publish controls.</summary>
public sealed partial class AgentBuilder : Component
{
    private sealed record KnowledgeItem(string Id, string Name, string Status, int Chunks);
    private sealed record TestMessage(bool IsUser, string Text, string Meta);

    private const string DefaultName = "Support Triage Specialist";
    private const string DefaultDescription = "Classifies incoming customer issues, searches runbooks, and drafts grounded replies.";
    private const string DefaultInstructions =
        "You are a concise, empathetic support engineer for Arc Cloud. Always cite the matching runbook section before suggesting a fix. Escalate billing disputes over $250 or production outages to an on-call human.";

    private readonly State<string> _name = new(DefaultName);
    private readonly State<string> _description = new(DefaultDescription);
    private readonly State<string> _instructions = new(DefaultInstructions);
    private readonly State<string> _modelId = new(AiModelCatalog.DefaultModels[0].Id);
    private readonly State<bool> _published = new(true);
    private readonly State<bool> _dirty = new(false);
    private readonly State<string> _savedSnapshotName = new(DefaultName);
    private readonly State<string> _savedSnapshotDesc = new(DefaultDescription);
    private readonly State<string> _savedSnapshotInstr = new(DefaultInstructions);
    private readonly State<string> _chatDraft = new("");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Dictionary<string, bool> _tools = new(StringComparer.Ordinal)
    {
        ["Knowledge Search"] = true,
        ["Ticket Lookup"] = true,
        ["Status Page API"] = true,
        ["Refund Trigger"] = false,
    };

    private readonly List<KnowledgeItem> _sources =
    [
        new("kb-1", "Arc Cloud Runbooks v4.pdf", "Indexed", 142),
        new("kb-2", "Billing & SLA Policy.md", "Indexed", 38),
        new("kb-3", "OAuth Migration FAQ.md", "Indexing", 19),
    ];

    private readonly List<TestMessage> _messages =
    [
        new(true, "A customer gets HTTP 403 on webhook delivery after rotating their signing secret.", "Just now"),
        new(false, "Checked Arc Cloud Runbooks v4 (Section 6.2). After rotating a signing secret, dual-signature grace mode stays active for 24h unless immediate revoke was checked. Ask them to verify the X-Arc-Signature-256 header against the new secret.", "Sonnet 4.5 · 312 tok"),
    ];

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string name = _name.Value;
        string desc = _description.Value;
        string instr = _instructions.Value;
        var model = AiModelCatalog.FindOrDefault(null, _modelId.Value);
        bool dirty = _dirty.Value;
        bool published = _published.Value;
        int tokens = AiModelCatalog.EstimateTokens(instr);

        void MarkDirty() => _dirty.Value = true;

        var modelOptions = AiModelCatalog.DefaultModels
            .Select(m => new SelectOption(m.Id, m.Name, m.Provider + " · " + AiModelCatalog.FormatTokens(m.ContextTokens)))
            .ToArray();

        var toolRows = new NodeList();
        foreach (var kv in _tools.ToArray())
        {
            string toolName = kv.Key;
            bool enabled = kv.Value;
            toolRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Wrench, "size-3.5 text-muted"),
                            new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(toolName)] },
                        ],
                    },
                    new Switch
                    {
                        Key = "tool-" + toolName,
                        Checked = enabled,
                        CheckedChanged = val =>
                        {
                            _tools[toolName] = val;
                            MarkDirty();
                            _revision.Value = _revision.Peek() + 1;
                        },
                    },
                ],
            });
        }

        var kbRows = new NodeList();
        for (int i = 0; i < _sources.Count; i++)
        {
            int idx = i;
            var src = _sources[i];
            bool indexed = src.Status == "Indexed";
            kbRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.FileText, "size-3.5 text-muted shrink-0"),
                            new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(src.Name)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText($"{src.Chunks} chunks")] },
                            new Badge
                            {
                                Variant = indexed ? BadgeVariant.Success : BadgeVariant.Warning,
                                ShowDot = true,
                                Children = [new UIText(src.Status)],
                            },
                            .. (!indexed
                                ? new Node[]
                                {
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Ghost,
                                        Size = ControlSize.Small,
                                        OnClick = _ =>
                                        {
                                            _sources[idx] = src with { Status = "Indexed", Chunks = src.Chunks + 14 };
                                            _announcement.Value = $"Finished indexing {src.Name}";
                                            _revision.Value = _revision.Peek() + 1;
                                        },
                                        Children = [new UIText("Finish")],
                                    },
                                }
                                : Array.Empty<Node>()),
                        ],
                    },
                ],
            });
        }

        var configPane = new Div
        {
            Class = "flex flex-col gap-4 border-b lg:border-b-0 lg:border-r border-border-subtle p-5",
            Children =
            [
                new Div
                {
                    Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-1.5",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Agent name")] },
                                new Input
                                {
                                    Value = name,
                                    ValueChanged = v => { _name.Value = v; MarkDirty(); },
                                    Size = ControlSize.Small,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-1.5",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Model")] },
                                new Select
                                {
                                    Options = modelOptions,
                                    Value = model.Id,
                                    ValueChanged = v => { _modelId.Value = v; MarkDirty(); },
                                    Size = ControlSize.Small,
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Description")] },
                        new Input
                        {
                            Value = desc,
                            ValueChanged = v => { _description.Value = v; MarkDirty(); },
                            Size = ControlSize.Small,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("System instructions")] },
                                new Span
                                {
                                    Class = "text-[11px] text-muted tabular-nums",
                                    Children = [new UIText($"{tokens.ToString(CultureInfo.InvariantCulture)} est. tokens")],
                                },
                            ],
                        },
                        new Textarea
                        {
                            Value = instr,
                            ValueChanged = v => { _instructions.Value = v; MarkDirty(); },
                            Rows = 4,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        AiBlockParts.SectionHeading("Tools", $"{_tools.Values.Count(v => v)}/{_tools.Count} enabled"),
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-2 gap-2", Children = toolRows },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Knowledge sources", $"{_sources.Count} files"),
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        int n = _sources.Count + 1;
                                        _sources.Add(new($"kb-{n}", $"Release-Notes-Q{n}.md", "Indexing", 12));
                                        MarkDirty();
                                        _revision.Value = _revision.Peek() + 1;
                                    },
                                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5 mr-1"), new UIText("Add source")],
                                },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5", Children = kbRows },
                    ],
                },
            ],
        };

        var msgNodes = new NodeList();
        foreach (var msg in _messages)
        {
            msgNodes.Add(new Div
            {
                Class = BlockParts.Cn(
                    "flex flex-col gap-1 rounded-panel border px-3.5 py-2.5 text-xs leading-relaxed",
                    msg.IsUser
                        ? "ml-8 border-accent/25 bg-accent-subtle/40 text-foreground"
                        : "mr-4 border-border bg-surface-raised text-foreground"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-[10px] font-medium text-muted",
                        Children =
                        [
                            new UIText(msg.IsUser ? "You (test)" : name),
                            new UIText(msg.Meta),
                        ],
                    },
                    new Div { Children = [new UIText(msg.Text)] },
                ],
            });
        }

        void SendTestPrompt()
        {
            string prompt = _chatDraft.Peek().Trim();
            if (string.IsNullOrEmpty(prompt)) return;
            int enabledTools = _tools.Values.Count(v => v);
            _messages.Add(new(true, prompt, "Now"));
            _messages.Add(new(
                false,
                $"[{model.ShortName}] Using {enabledTools} enabled tools and {_sources.Count} knowledge files: Based on your current instructions for {name}, I recommend verifying workspace permissions and citing the latest runbook policy.",
                $"{model.ShortName} · {AiModelCatalog.EstimateTokens(prompt) + 94} tok"));
            _chatDraft.Value = "";
            _announcement.Value = "Test reply generated.";
            _revision.Value = _revision.Peek() + 1;
        }

        var testPane = new Div
        {
            Class = "flex flex-col justify-between gap-4 bg-surface-muted/20 p-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Live test sandbox", model.ShortName),
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ =>
                                    {
                                        _messages.Clear();
                                        _revision.Value = _revision.Peek() + 1;
                                    },
                                    Children = [new UIText("Reset chat")],
                                },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-2.5 min-h-[260px]", Children = msgNodes },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 pt-2 border-t border-border-subtle",
                    Children =
                    [
                        new Input
                        {
                            Value = _chatDraft.Value,
                            ValueChanged = v => _chatDraft.Value = v,
                            Placeholder = "Test your agent with a prompt...",
                            Size = ControlSize.Small,
                            Class = "flex-1",
                            OnSubmit = _ => SendTestPrompt(),
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => SendTestPrompt(),
                            Children = [BlockParts.Glyph(ArcIcons.SendHorizontal, "size-3.5 mr-1"), new UIText("Test")],
                        },
                    ],
                },
            ],
        };

        var headerTrailing = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Badge
                {
                    Variant = published && !dirty ? BadgeVariant.Success : BadgeVariant.Warning,
                    ShowDot = true,
                    Children = [new UIText(dirty ? "Draft changes" : (published ? "Published" : "Unpublished"))],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        _published.Value = true;
                        _dirty.Value = false;
                        _savedSnapshotName.Value = name;
                        _savedSnapshotDesc.Value = desc;
                        _savedSnapshotInstr.Value = instr;
                        _announcement.Value = $"Published {name}.";
                    },
                    Children = [new UIText("Publish")],
                },
            ],
        };

        var children = new NodeList
        {
            BlockParts.HeaderBar("Agent builder", "Configure instructions, tools, and knowledge beside a live sandbox.", headerTrailing, ArcIcons.SlidersHorizontal),
            new Div { Class = "grid grid-cols-1 lg:grid-cols-2", Children = [configPane, testPane] },
        };

        if (dirty)
        {
            children.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-t border-border bg-surface-raised px-5 py-3 flex-wrap",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("You have unsaved configuration changes.")] },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _name.Value = _savedSnapshotName.Peek();
                                    _description.Value = _savedSnapshotDesc.Peek();
                                    _instructions.Value = _savedSnapshotInstr.Peek();
                                    _dirty.Value = false;
                                    _announcement.Value = "Discarded unsaved changes.";
                                },
                                Children = [new UIText("Discard")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _savedSnapshotName.Value = name;
                                    _savedSnapshotDesc.Value = desc;
                                    _savedSnapshotInstr.Value = instr;
                                    _dirty.Value = false;
                                    _announcement.Value = "Saved agent draft.";
                                },
                                Children = [new UIText("Save draft")],
                            },
                        ],
                    },
                ],
            });
        }

        children.Add(new BlockAnnouncer { Message = _announcement.Value });

        return BlockParts.Shell("arc-block-agent-builder", Class, Rest, children);
    }
}
