using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AwAUI.UI;
using StreamMark.AwAUI.Extensions;
using StreamMark.Mermaid;
using StreamMark.RaTeX;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterMarkdownAndEditor(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. Markdown (StreamMark + Monarch + Mermaid + RaTeX)
        map["markdown"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Self-drawn streaming Markdown powered by StreamMark with GFM tables, alerts, unified diff blocks, Monarch syntax coloring, native SVG Mermaid diagrams, and KaTeX/RaTeX math rendering.",
                    _ => new Gallery_MarkdownDemo(),
                    """
                    using AwA.Arc;
                    using StreamMark.AwAUI.Extensions;
                    using StreamMark.Mermaid;
                    using StreamMark.RaTeX;

                    new Markdown
                    {
                        Text = markdownSource,
                        Services = new MarkdownServices
                        {
                            Plugins = [new MermaidPlugin(), new RaTeXPlugin()],
                        },
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Text", "string", "\"\"", "Markdown content to render."),
                new("Services", "MarkdownServices?", "null", "Optional plugins (MermaidPlugin, RaTeXPlugin, TextMatePlugin) and link/image policies."),
                new("UseMonarchHighlighting", "bool", "true", "Enables built-in 89-language Monarch syntax coloring for fenced code blocks."),
                new("IsSelectionEnabled", "bool", "true", "Enables cross-block drag selection and Ctrl/Cmd+C plain-text & Markdown copy."),
                new("OpensLinks", "bool", "true", "Opens safe clicked URLs via the host launcher."),
            ]);

        // 2. ChatThread + ChatComposer
        map["chat-thread"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Conversational thread with grouped author messages, live Markdown streaming replies, emoji reactions, delivery badges, and integrated composer.",
                    _ => new Gallery_ChatThreadDemo(),
                    """
                    using AwA.Arc;

                    new ChatThread
                    {
                        Messages = messages,
                        Participants = participants,
                        CurrentUserId = "me",
                        IsComposerVisible = true,
                        OnSendRequested = e => AppendReply(e.Draft.Text),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Messages", "IReadOnlyList<ChatMessage>?", "null", "Observable or list collection of chat messages."),
                new("Participants", "IEnumerable<ChatParticipant>?", "null", "Participant directory supplying author display names and avatars."),
                new("CurrentUserId", "string?", "null", "Participant id aligned to the outgoing right side."),
                new("IsComposerVisible", "bool", "true", "Renders the integrated bottom ChatComposer."),
                new("OnSendRequested", "Action<ChatSendEventArgs>?", "null", "Raised when the user submits a message from the composer."),
            ]);

        // 3. CodeEditor (Monaco)
        map["code-editor"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Full Monaco-architecture code editor with 5-layer self-drawn viewport, ASCII GlyphRun fast path, 89 Monarch languages, folding, minimap, multi-cursor, find/replace (Ctrl/Cmd+F), and snippets.",
                    _ => new Gallery_CodeEditorDemo(),
                    """
                    using AwA.Arc;

                    new CodeEditor
                    {
                        Text = sourceCode,
                        LanguageId = "csharp",
                        ShowLineNumbers = true,
                        ShowMinimap = true,
                        ShowIndentGuides = true,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Text", "string", "\"\"", "Document text synced with the piece-tree TextModel."),
                new("LanguageId", "string", "\"plaintext\"", "Monarch language id or display name (89 built-in languages)."),
                new("ShowMinimap", "bool", "true", "Renders the interactive minimap gutter."),
                new("WordWrap", "bool", "false", "Wraps long lines at the viewport column boundary."),
                new("IsReadOnly", "bool", "false", "Prevents edits while preserving selection, search, and navigation."),
            ]);

        // 4. DiffEditor (Monaco)
        map["diff-editor"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Monaco-architecture diff viewer with synchronized side-by-side panes, inline removed-line view zones, collapsed unchanged regions, F7 navigation, and single-click hunk revert.",
                    _ => new Gallery_DiffEditorDemo(),
                    """
                    using AwA.Arc;

                    new DiffEditor
                    {
                        OriginalText = beforeText,
                        ModifiedText = afterText,
                        LanguageId = "csharp",
                        RenderSideBySide = true,
                        HideUnchangedRegions = false,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("OriginalText", "string", "\"\"", "Read-only baseline text."),
                new("ModifiedText", "string", "\"\"", "Editable modified text."),
                new("RenderSideBySide", "bool", "true", "Toggles aligned side-by-side panes vs. inline removed-line zones."),
                new("HideUnchangedRegions", "bool", "false", "Collapses long unchanged spans to expandable regions."),
                new("IgnoreTrimWhitespace", "bool", "true", "Ignores leading/trailing whitespace differences."),
            ]);
    }
}

internal sealed partial class Gallery_MarkdownDemo : Component
{
    private static readonly MarkdownServices s_services = new()
    {
        Plugins = [new MermaidPlugin(), new RaTeXPlugin()],
    };

    private const string SampleMarkdown = """
        # AwA.Arc Markdown (StreamMark)

        Full-fidelity **GFM**, native SVG **Mermaid** diagrams, native **RaTeX** math, and **Monarch** syntax highlighting:

        > [!TIP]
        > Zero SkiaSharp dependency — rendered directly on AwAUI's native `DrawingContext`, `TextEngine`, and `AwAUI.Svg`!

        $$
        \int_{-\infty}^{\infty} e^{-x^2}\,dx = \sqrt{\pi}
        $$

        ```csharp
        public record Pipeline(string Name, bool ZeroSkia = true);
        ```

        ```mermaid
        flowchart LR
            A[Markdown Stream] --> B[StreamMark Parser]
            B --> C[Self-Drawn Blocks]
            B --> D[Mermaid SVG + RaTeX]
        ```

        | Feature | Package | Status |
        | --- | --- | --- |
        | Streaming Incremental Parser | `AwA.Arc.StreamMark` | Ready |
        | Mermaid Diagrams | `AwA.Arc.StreamMark.Mermaid` | Ready |
        | KaTeX / RaTeX Math | `AwA.Arc.StreamMark.RaTeX` | Ready |
        """;

    protected override Node Build() =>
        new Div
        {
            Class = "w-full rounded-panel border border-border bg-surface p-4",
            Children = [new Markdown { Text = SampleMarkdown, Services = s_services }],
        };
}

internal sealed partial class Gallery_ChatThreadDemo : Component
{
    private readonly IReadOnlyList<ChatParticipant> _participants =
    [
        new("ai", "AwA Assistant"),
        new("me", "You"),
    ];

    private readonly ObservableCollection<ChatMessage> _messages =
    [
        new ChatMessage
        {
            Id = "m1",
            AuthorId = "ai",
            CreatedAt = DateTimeOffset.Now.AddMinutes(-3),
            Text = "Hello! Ask me anything about **AwA.Arc.Markdown** or **AwA.Arc.Editor.Controls**.\n\n```csharp\nvar editor = new CodeEditor { LanguageId = \"csharp\" };\n```",
            Reactions = [new ChatReaction("🚀", 2, Mine: true)],
        },
        new ChatMessage
        {
            Id = "m2",
            AuthorId = "me",
            CreatedAt = DateTimeOffset.Now.AddMinutes(-1),
            Text = "Does it support streaming replies and syntax highlighting?",
            Status = ChatMessageStatus.Read,
        },
    ];

    protected override Node Build() =>
        new Div
        {
            Style = "height:380px;",
            Class = "w-full rounded-panel border border-border overflow-hidden",
            Children =
            [
                new ChatThread
                {
                    Messages = _messages,
                    Participants = _participants,
                    CurrentUserId = "me",
                    IsComposerVisible = true,
                    OnSendRequested = e =>
                    {
                        _messages.Add(new ChatMessage
                        {
                            Id = Guid.NewGuid().ToString("N"),
                            AuthorId = "me",
                            CreatedAt = DateTimeOffset.Now,
                            Text = e.Draft.Text,
                            Status = ChatMessageStatus.Sent,
                        });
                    },
                },
            ],
        };
}

internal sealed partial class Gallery_CodeEditorDemo : Component
{
    private readonly State<string> _language = new("csharp");
    private readonly State<bool> _minimap = new(true);
    private readonly State<bool> _wordWrap = new(false);
    private CodeEditor? _editor;

    private static string SampleFor(string lang) => lang switch
    {
        "typescript" => """
            interface DiffStats {
              readonly changes: number;
              readonly identical: boolean;
            }

            export function summarize(stats: DiffStats): string {
              return stats.identical ? "No changes" : `${stats.changes} hunks`;
            }
            """,
        "json" => """
            {
              "name": "AwA.Arc.Editor.Controls",
              "engine": "Monaco",
              "languages": 89,
              "features": ["PieceTree", "Monarch", "IME", "LSP", "DiffEditor"]
            }
            """,
        _ => """
            namespace AwA.Arc.Demo;

            public sealed class GreetingService
            {
                public string Format(string name, int count = 1)
                {
                    // Press Ctrl/Cmd+F to search, Alt+Up/Down to move lines
                    return $"Hello, {name}! ({count}x)";
                }
            }
            """,
    };

    protected override Node Build()
    {
        var lang = _language.Value;
        var minimap = _minimap.Value;
        var wrap = _wordWrap.Value;

        var pill = (bool active) => active
            ? "px-2.5 py-1 rounded-control text-xs font-medium cursor-pointer border border-accent bg-accent-subtle text-accent-strong"
            : "px-2.5 py-1 rounded-control text-xs font-medium cursor-pointer border border-border bg-surface text-secondary hover:bg-surface-muted";

        return new Div
        {
            Class = "w-full flex flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children =
                    [
                        new UIButton { Class = pill(lang == "csharp"), OnClick = _ => _language.Value = "csharp", Children = [new UIText("C#")] },
                        new UIButton { Class = pill(lang == "typescript"), OnClick = _ => _language.Value = "typescript", Children = [new UIText("TypeScript")] },
                        new UIButton { Class = pill(lang == "json"), OnClick = _ => _language.Value = "json", Children = [new UIText("JSON")] },
                        new UIButton { Class = pill(minimap), OnClick = _ => _minimap.Value = !minimap, Children = [new UIText("Minimap")] },
                        new UIButton { Class = pill(wrap), OnClick = _ => _wordWrap.Value = !wrap, Children = [new UIText("Word Wrap")] },
                        new UIButton { Class = pill(false), OnClick = e => { _ = _editor?.ExecuteCommand("actions.find"); }, Children = [new UIText("Find")] },
                    ],
                },
                new Div
                {
                    Style = "height:320px;",
                    Class = "w-full",
                    Children =
                    [
                        new CodeEditor
                        {
                            Text = SampleFor(lang),
                            LanguageId = lang,
                            ShowMinimap = minimap,
                            WordWrap = wrap,
                            OnReady = e => _editor = e,
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class Gallery_DiffEditorDemo : Component
{
    private const string OriginalCode = """
        public sealed class CacheOptions
        {
            public int MaxEntries { get; init; } = 128;
            public bool EnableMetrics { get; init; } = false;
            public TimeSpan Ttl { get; init; } = TimeSpan.FromMinutes(5);
        }
        """;

    private const string ModifiedCode = """
        public sealed class CacheOptions
        {
            public int MaxEntries { get; init; } = 512;
            public bool EnableMetrics { get; init; } = true;
            public bool CompactOnEvict { get; init; } = true;
            public TimeSpan Ttl { get; init; } = TimeSpan.FromMinutes(15);
        }
        """;

    private readonly State<bool> _sideBySide = new(true);
    private readonly State<string> _summary = new("Ready");
    private DiffEditor? _diff;

    protected override Node Build()
    {
        var sbs = _sideBySide.Value;
        var pill = (bool active) => active
            ? "px-2.5 py-1 rounded-control text-xs font-medium cursor-pointer border border-accent bg-accent-subtle text-accent-strong"
            : "px-2.5 py-1 rounded-control text-xs font-medium cursor-pointer border border-border bg-surface text-secondary hover:bg-surface-muted";

        return new Div
        {
            Class = "w-full flex flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children =
                    [
                        new UIButton { Class = pill(sbs), OnClick = _ => _sideBySide.Value = true, Children = [new UIText("Side by Side")] },
                        new UIButton { Class = pill(!sbs), OnClick = _ => _sideBySide.Value = false, Children = [new UIText("Inline")] },
                        new UIButton { Class = pill(false), OnClick = _ => _diff?.GoToNextDiff(), Children = [new UIText("Next Diff (F7)")] },
                        new UIText(_summary.Value) { Class = "ml-auto text-xs text-muted font-mono" },
                    ],
                },
                new Div
                {
                    Style = "height:300px;",
                    Class = "w-full",
                    Children =
                    [
                        new DiffEditor
                        {
                            OriginalText = OriginalCode,
                            ModifiedText = ModifiedCode,
                            LanguageId = "csharp",
                            RenderSideBySide = sbs,
                            OnReady = d => _diff = d,
                            OnDiffComputed = a => _summary.Value = $"{a.ChangeCount} change(s) · +{a.InsertedLineCount} / -{a.RemovedLineCount}",
                        },
                    ],
                },
            ],
        };
    }
}
