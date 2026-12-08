using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Full assistant chat surface with thread switcher, model selector pill, collapsible reasoning, tool chips, citations, message actions, and composer.</summary>
public sealed partial class AiChat : Component
{
    private sealed record ChatEntry(
        string Id,
        bool IsUser,
        string Text,
        string? Reasoning = null,
        string[]? Tools = null,
        string[]? Citations = null,
        int Vote = 0);

    private sealed class ChatSession
    {
        public string Id { get; init; } = "";
        public string Title { get; set; } = "";
        public List<ChatEntry> Messages { get; init; } = [];
    }

    private readonly List<ChatSession> _sessions =
    [
        new()
        {
            Id = "thr-1",
            Title = "AOT trim audit",
            Messages =
            [
                new("m1", true, "Check why our serializer emits IL2026 on ApiResponse<T>."),
                new(
                    "m2",
                    false,
                    "Minimal APIs fall back to reflection when a closed generic response type isn't registered on AwAUIJsonContext. Add `[JsonSerializable(typeof(ApiResponse<DocsPageDto>))]` for every endpoint return type and configure `JsonOptions.SerializerOptions.TypeInfoResolverChain`.",
                    Reasoning: "Inspected Contracts/AwAUIJsonContext.cs and verified closed envelope registrations against Minimal API endpoints.",
                    Tools: ["search_code", "inspect_csproj"],
                    Citations: ["AwAUIJsonContext.cs:42", "MinimalApiFilters.cs:18"]),
            ],
        },
        new()
        {
            Id = "thr-2",
            Title = "Release notes v4.18",
            Messages =
            [
                new("m3", true, "Draft 3 crisp release bullets for our new AI blocks package."),
                new(
                    "m4",
                    false,
                    "• Added 31 interactive AI & Agent blocks with realistic defaults.\n• Unified model picker with reasoning effort tiers and token cost summary.\n• Word-level inline diffing for EvalSuite, AiInlineEdit, and AiSidePanel.",
                    Reasoning: "Summarized block inventory across Agents (10) and AI (21) groups.",
                    Tools: ["read_catalog"],
                    Citations: ["BlockCatalog.cs"]),
            ],
        },
    ];

    private readonly State<string> _activeSessionId = new("thr-1");
    private readonly State<string> _modelId = new(AiModelCatalog.DefaultModels[0].Id);
    private readonly State<AiModelEffort> _effort = new(AiModelEffort.Medium);
    private readonly State<bool> _modelMenuOpen = new(false);
    private readonly State<string> _draft = new("");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly HashSet<string> _openReasoning = new(StringComparer.Ordinal);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        var session = _sessions.FirstOrDefault(s => s.Id == _activeSessionId.Value) ?? _sessions[0];
        var model = AiModelCatalog.FindOrDefault(null, _modelId.Value);
        var effort = _effort.Value;
        bool menuOpen = _modelMenuOpen.Value;

        var threadPills = new NodeList();
        foreach (var s in _sessions)
        {
            var ses = s;
            threadPills.Add(BlockParts.PillButton(ses.Title, ses.Id == session.Id, () => _activeSessionId.Value = ses.Id));
        }

        var topControls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new ModelPill
                {
                    Model = model,
                    Effort = effort,
                    IsOpen = menuOpen,
                    OnClick = () => _modelMenuOpen.Value = !menuOpen,
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        var next = new ChatSession
                        {
                            Id = BlockParts.NextId("thr"),
                            Title = $"New chat {_sessions.Count + 1}",
                            Messages = [new(BlockParts.NextId("msg"), false, $"Started a fresh session with {model.Name}. What would you like to work on?")],
                        };
                        _sessions.Insert(0, next);
                        _activeSessionId.Value = next.Id;
                        _announcement.Value = "Created new chat thread.";
                        _revision.Value = _revision.Peek() + 1;
                    },
                    Children = [BlockParts.Glyph(ArcIcons.SquarePen, "size-3.5 mr-1"), new UIText("New chat")],
                },
            ],
        };

        var messagesList = new NodeList();
        for (int i = 0; i < session.Messages.Count; i++)
        {
            int idx = i;
            var msg = session.Messages[i];
            if (msg.IsUser)
            {
                messagesList.Add(new Div
                {
                    Class = "ml-auto max-w-[85%] rounded-panel border border-accent/25 bg-accent-subtle/40 px-4 py-2.5 text-sm text-foreground",
                    Children = [new UIText(msg.Text)],
                });
            }
            else
            {
                bool showReason = _openReasoning.Contains(msg.Id);
                var assistantParts = new NodeList();

                if (!string.IsNullOrEmpty(msg.Reasoning))
                {
                    var rBtn = new UIButton
                    {
                        Class = "inline-flex items-center gap-1.5 text-[11px] font-medium text-muted hover:text-foreground cursor-pointer",
                        OnClick = _ =>
                        {
                            if (!_openReasoning.Add(msg.Id)) _openReasoning.Remove(msg.Id);
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Sparkles, "size-3 text-accent"),
                            new UIText(showReason ? "Hide reasoning" : "Thought for 1.8s"),
                            BlockParts.Glyph(showReason ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3"),
                        ],
                    };
                    rBtn.Attributes["type"] = "button";
                    assistantParts.Add(rBtn);

                    if (showReason)
                    {
                        assistantParts.Add(new Div
                        {
                            Class = "rounded-control border border-border-subtle bg-surface px-3 py-2 text-xs text-secondary",
                            Children = [new UIText(msg.Reasoning)],
                        });
                    }
                }

                if (msg.Tools is { Length: > 0 })
                {
                    var toolChips = new NodeList();
                    foreach (var tool in msg.Tools)
                    {
                        toolChips.Add(new Badge
                        {
                            Key = msg.Id + "-tool-" + tool,
                            Variant = BadgeVariant.Default,
                            Children = [BlockParts.Glyph(ArcIcons.Terminal, "size-3"), new UIText(tool)],
                        });
                    }
                    assistantParts.Add(new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = toolChips });
                }

                assistantParts.Add(new Div
                {
                    Class = "text-sm text-foreground leading-relaxed whitespace-pre-wrap",
                    Children = [new UIText(msg.Text)],
                });

                if (msg.Citations is { Length: > 0 })
                {
                    var citeNodes = new NodeList();
                    for (int c = 0; c < msg.Citations.Length; c++)
                    {
                        citeNodes.Add(new Badge
                        {
                            Variant = BadgeVariant.Outline,
                            Children = [new UIText($"[{c + 1}] {msg.Citations[c]}")],
                        });
                    }
                    assistantParts.Add(new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = citeNodes });
                }

                assistantParts.Add(new Div
                {
                    Class = "flex items-center gap-1.5 pt-1",
                    Children =
                    [
                        new CopyButton { Text = msg.Text, Label = "Copy", CopiedLabel = "Copied", Size = ControlSize.Small, Variant = ButtonVariant.Ghost },
                        new ArcButton
                        {
                            Variant = msg.Vote == 1 ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                session.Messages[idx] = msg with { Vote = msg.Vote == 1 ? 0 : 1 };
                                _revision.Value = _revision.Peek() + 1;
                            },
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsUp, "size-3.5")],
                        },
                        new ArcButton
                        {
                            Variant = msg.Vote == -1 ? ButtonVariant.Danger : ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                session.Messages[idx] = msg with { Vote = msg.Vote == -1 ? 0 : -1 };
                                _revision.Value = _revision.Peek() + 1;
                            },
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsDown, "size-3.5")],
                        },
                    ],
                });

                messagesList.Add(new Div
                {
                    Class = "flex flex-col gap-2 max-w-[92%] rounded-panel border border-border bg-surface-raised p-4",
                    Children = assistantParts,
                });
            }
        }

        void SendMessage()
        {
            string txt = _draft.Peek().Trim();
            if (string.IsNullOrEmpty(txt)) return;
            session.Messages.Add(new(BlockParts.NextId("msg"), true, txt));
            session.Messages.Add(new(
                BlockParts.NextId("msg"),
                false,
                $"({model.ShortName} · {AiModelCatalog.EffortLabel(effort)}) Reviewed “{txt}”. Here is a grounded next step: verify the contract schema, add an integration test, and run the build check.",
                Reasoning: $"Evaluated prompt with {model.Name} at {AiModelCatalog.EffortLabel(effort)} reasoning effort.",
                Tools: ["search_workspace"],
                Citations: ["AGENTS.md"]));
            _draft.Value = "";
            _announcement.Value = "Assistant replied.";
            _revision.Value = _revision.Peek() + 1;
        }

        var bodyChildren = new NodeList();
        if (menuOpen)
        {
            bodyChildren.Add(new Div
            {
                Class = "border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
                Children =
                [
                    new ModelMenu
                    {
                        SelectedModelId = model.Id,
                        Effort = effort,
                        Class = "max-w-md",
                        OnSelectModel = m =>
                        {
                            _modelId.Value = m.Id;
                            _modelMenuOpen.Value = false;
                            _announcement.Value = $"Switched chat model to {m.Name}.";
                        },
                        OnEffortChanged = e => _effort.Value = e,
                    },
                ],
            });
        }

        bodyChildren.Add(new Div
        {
            Class = "flex items-center gap-2 flex-wrap border-b border-border-subtle bg-surface-muted/20 px-5 py-2.5",
            Children = threadPills,
        });

        bodyChildren.Add(new Div
        {
            Class = "flex flex-col gap-3 p-5 min-h-[280px]",
            Children = messagesList,
        });

        bodyChildren.Add(new Div
        {
            Class = "flex items-center gap-2 border-t border-border-subtle bg-surface-raised px-5 py-3",
            Children =
            [
                new Input
                {
                    Value = _draft.Value,
                    ValueChanged = v => _draft.Value = v,
                    Placeholder = $"Message {model.ShortName}...",
                    Size = ControlSize.Small,
                    Class = "flex-1",
                    OnSubmit = _ => SendMessage(),
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => SendMessage(),
                    Children = [BlockParts.Glyph(ArcIcons.SendHorizontal, "size-3.5 mr-1"), new UIText("Send")],
                },
            ],
        });

        return BlockParts.Shell(
            "arc-block-ai-chat",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("AI chat", $"{session.Title} · {session.Messages.Count.ToString(CultureInfo.InvariantCulture)} messages", topControls, ArcIcons.MessageSquare),
                .. bodyChildren,
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
