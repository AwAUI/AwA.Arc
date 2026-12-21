using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.RichTextEditor;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class RichTextViewerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("rich-text-viewer", BuildSpec);

    private const string SampleMarkdown = """
        # Release Notes — 0.3.0-preview.5

        `RichTextViewer` renders structured **RichTextDocument**, **Markdown**, **HTML**, or **JSON** with **zero editing overhead** (no caret timer, undo history, or text input client).

        - Lightweight read-only layout
        - Syntax-aware code block headers with copy action
        - Clickable link callback (`OnLinkClick`)

        ```csharp
        new RichTextViewer
        {
            Markdown = "# Hello AwA.Arc",
            ShowCodeCopyButton = true,
        };
        ```
        """;

    public static ComponentPageSpec BuildSpec()
    {
        ArcRichTextEditorControls.Register();
        return new(
            [
                new(
                    "Read-only Markdown rendering",
                    "Renders rich document blocks without allocating RichTextEditorEngine or undo/caret infrastructure.",
                    toasts => new Div
                    {
                        Class = "w-full max-w-2xl rounded-[14px] border border-border-subtle bg-surface p-5",
                        Children =
                        [
                            new RichTextViewer
                            {
                                Markdown = SampleMarkdown,
                                OnCodeCopy = _ => toasts.Show(new ToastOptions { Title = "Code copied", Tone = ToastTone.Success, DurationMs = 1800 }),
                                OnLinkClick = url => toasts.Show(new ToastOptions { Title = "Link clicked", Description = url, DurationMs = 1800 }),
                            },
                        ],
                    },
                    """
                    using AwA.Arc.RichTextEditor;

                    ArcRichTextEditorControls.Register();
                    new RichTextViewer
                    {
                        Markdown = "# Release Notes\n\nRead-only **rich text**.",
                        ShowCodeCopyButton = true,
                        OnCodeCopy = code => CopyToClipboard(code),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Document", "RichTextDocument?", "null", "Structured document (takes precedence over Markdown, Html, and Json)."),
                new("Markdown / Html / Json", "string?", "null", "Alternate serialized input formats parsed automatically."),
                new("ShowCodeCopyButton", "bool", "true", "Displays a copy button in code block headers."),
                new("OnLinkClick / OnCodeCopy", "Action<string>?", "null", "Callbacks for links and code block copy buttons."),
            ]);
    }
}
