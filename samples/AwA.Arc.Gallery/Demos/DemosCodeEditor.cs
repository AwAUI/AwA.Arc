using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos;

internal static class DemosCodeEditor
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("code-editor", BuildCodeEditorSpec);
        ComponentDemoRegistry.RegisterComponent("diff-editor", BuildDiffEditorSpec);
    }

    private static ComponentPageSpec BuildCodeEditorSpec() => new(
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

    private static ComponentPageSpec BuildDiffEditorSpec() => new(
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
