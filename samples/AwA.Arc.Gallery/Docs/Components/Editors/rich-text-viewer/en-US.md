---
title: "Rich text viewer"
summary: "Lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead."
---

<Demo name="Read-only Markdown rendering" />

## When to use

`RichTextViewer` renders structured rich documents cleanly and quickly when users only need to read, select, copy code snippets, and click links. By design, it allocates **zero** editing infrastructure—no `RichTextEditorEngine`, no `RichTextEditorSurface`, no `TextInputClient`, no caret blink timer, and no undo history—making it ideal for dense feeds, previews, and read-only detail panes.

- **Read-only previews of documents authored in `RichTextEditor`**: bind `Document` directly to a `RichTextDocument` snapshot (or `Json` serialized via `RichTextJsonConverter`) to guarantee identical block and inline fidelity with minimal memory overhead.
- **Release notes, help articles, and knowledge bases**: pass `Markdown` or `Html` strings directly and handle `OnLinkClick` and `OnCodeCopy` from your host shell.
- **Multi-card lists or side-by-side diffs**: mount dozens of read-only document cards on one page without incurring cursor or input-client allocations per item.
- **Audit trails and locked approvals**: display finalized rich-text notes with `role="article"` and `aria-readonly="true"` semantics.

## When not to use

- **Interactive rich-text editing with toolbar formatting, caret, and undo/redo**: use [Rich text editor](/arc/rich-text-editor).
- **Token-by-token streaming AI replies, Mermaid SVG diagrams, or RaTeX math formulas**: use [Markdown](/arc/markdown), which wraps StreamMark's incremental streaming parser and diagram/math plugins.
- **Editing source code with line numbers, minimap, and LSP**: use [Code editor](/arc/code-editor).
- **Displaying a single syntax-highlighted code snippet**: use [Code block](/arc/code-block).

## Usage

Install `AwAUI.Arc.RichTextEditor` and register Arc theme tokens and rich-text controls once during application startup:

```bash
dotnet add package AwAUI.Arc.RichTextEditor
```

```csharp
ArcTheme.Register();
AwA.Arc.RichTextEditor.ArcRichTextEditorControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.RichTextEditor

<RichTextViewer Markdown="@_releaseNotes"
                ShowCodeCopyButton="true"
                OnCodeCopy="@CopySnippet"
                OnLinkClick="@OpenUrl" />
```

### Imperative C# usage

```csharp
using AwA.Arc.RichTextEditor;

var viewer = new RichTextViewer
{
    Markdown = """
        # Release Notes — 0.3.0-preview.5

        `RichTextViewer` renders **RichTextDocument**, **Markdown**, **HTML**, or **JSON** with zero editing overhead.
        """,
    ShowCodeCopyButton = true,
    OnCodeCopy = code => CopyToClipboard(code),
    OnLinkClick = url => OpenLink(url),
};
```

### Input precedence and caching

`RichTextViewer` resolves its active `RichTextDocument` (`ResolvedDocument`) in strict priority order:

1. `Document` (`RichTextDocument?`) — rendered directly without conversion.
2. `Markdown` (`string?`) — parsed via `RichTextMarkdownConverter.FromMarkdown`.
3. `Html` (`string?`) — parsed via `RichTextHtmlConverter.FromHtml`.
4. `Json` (`string?`) — parsed via `RichTextJsonConverter.TryFromJson`.

Converted snapshots are cached by source key so re-renders without input changes avoid re-parsing, and decoded inline images are disposed automatically on `OnUnmount()`.

### Supported block and inline elements

- **Headings** (`Heading1`, `Heading2`, `Heading3`) with `role="heading"` and `aria-level` (`1..3`).
- **Paragraphs, block quotes, and horizontal rules** (`Paragraph`, `BlockQuote`, `HorizontalRule`) with alignment (`Start`, `Center`, `End`) and `IndentLevel` support.
- **Lists** (`BulletListItem`, `OrderedListItem`, `TaskListItem`) with nested indentation counters.
- **Code blocks** (`CodeBlock`) with language header and optional copy button (`ShowCodeCopyButton`, `OnCodeCopy`).
- **Tables and images** (`Table`, `Image`) rendered with semantic table and image roles.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- `RichTextViewer` applies no continuous animations or caret blink timers; code-copy buttons and interactive links follow standard theme hover/focus color transitions.

## Accessibility and keyboard

- **Semantic roles**: `article` (root container with `aria-readonly="true"`), `heading` (`aria-level`), `separator`, `img`, `link`, `table`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-level`, `aria-readonly`.
- Text selection (`select-text`) is enabled across the document so keyboard and pointer users can select and copy prose freely.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across interactive links and code-block copy buttons. |
| `Enter` / `Space` | Activates the focused link (`OnLinkClick`) or copies the focused code block (`OnCodeCopy`). |

## API reference

Public properties and callbacks on `RichTextViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | Structured document to render (takes precedence over `Markdown`, `Html`, and `Json`). |
| `Html` | `string?` | `null` | HTML string parsed into a `RichTextDocument` when `Document` and `Markdown` are null. |
| `Json` | `string?` | `null` | JSON string parsed via `RichTextJsonConverter` when higher-precedence inputs are null. |
| `Markdown` | `string?` | `null` | Markdown string parsed into a `RichTextDocument` when `Document` is null. |
| `ShowCodeCopyButton` | `bool` | `true` | Displays a copy button in code block headers. |
| `OnCodeCopy` | `Action<string>?` | `null` | Invoked with the block's code text when a code block copy button is clicked. |
| `OnLinkClick` | `Action<string>?` | `null` | Invoked with the target URL when a link inside the document is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the viewer root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ResolvedDocument` | `RichTextDocument` | `read-only` | Currently resolved read-only `RichTextDocument` snapshot. |

## Supporting types

### `RichTextAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Aligns block content to the leading edge (left in LTR layouts). |
| `Center` | `1` | Centers block content horizontally. |
| `End` | `2` | Aligns block content to the trailing edge (right in LTR layouts). |

### `RichTextBlock` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable block identifier used as the reconciliation key. |
| `Kind` | `RichTextBlockKind` | `—` | Structural block type (paragraph, heading, quote, list item, code block, rule, table, or image). |
| `Runs` | `ImmutableArray<RichTextRun>` | `—` | Formatted inline text runs contained within the block. |
| `Language` | `string?` | `null` | Optional code language identifier when `Kind` is `CodeBlock`. |
| `IsChecked` | `bool` | `false` | Completion state when `Kind` is `TaskListItem`. |
| `IndentLevel` | `int` | `0` | Zero-based indentation level (rendered as `24 px` per level). |
| `Alignment` | `RichTextAlignment` | `Start` | Horizontal alignment applied to the block. |
| `TableRows` | `ImmutableArray<RichTextTableRow>` | `—` | Row and cell matrix when `Kind` is `Table`. |
| `ImageSrc` | `string?` | `null` | Image source URI or data URI when `Kind` is `Image`. |
| `ImageAlt` | `string?` | `null` | Alternative text description when `Kind` is `Image`. |
| `PlainText` | `string` | `—` | Unformatted plain-text concatenation of the block's runs. |
| `Length` | `int` | `—` | UTF-16 length of the block's inline text runs (`0` for atomic/table blocks). |
| `IsListItem` | `bool` | `—` | True for bullet, ordered, and task list item blocks. |
| `IsHeading` | `bool` | `—` | True for `Heading1`, `Heading2`, and `Heading3` blocks. |
| `IsAtomic` | `bool` | `—` | True for non-textual atomic blocks such as `HorizontalRule`, `Table`, and `Image`. |
| `IsTextual` | `bool` | `—` | True for blocks that contain editable/selectable inline `Runs`. |
| `IsEmpty` | `bool` | `—` | True when the block contains no text or atomic payload. |

### `RichTextBlockKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Paragraph` | `0` | Standard body text paragraph. |
| `Heading1` | `1` | Top-level document heading (`aria-level="1"`). |
| `Heading2` | `2` | Section heading (`aria-level="2"`). |
| `Heading3` | `3` | Subsection heading (`aria-level="3"`). |
| `BlockQuote` | `4` | Indented quotation block with accent left border. |
| `BulletListItem` | `5` | Unordered bulleted list item. |
| `OrderedListItem` | `6` | Automatically numbered ordered list item. |
| `TaskListItem` | `7` | Checklist item displaying checked or unchecked state (`IsChecked`). |
| `CodeBlock` | `8` | Monospace fenced code block with optional `Language` header and copy button. |
| `HorizontalRule` | `9` | Full-width horizontal thematic separator (`role="separator"`). |
| `Table` | `10` | Structured multi-column table rendered from `TableRows`. |
| `Image` | `11` | Embedded image block rendered from `ImageSrc` and `ImageAlt`. |

### `RichTextDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Blocks` | `ImmutableArray<RichTextBlock>` | `—` | Ordered array of document blocks. |
| `BlockCount` | `int` | `—` | Total number of blocks in `Blocks`. |
| `PlainText` | `string` | `—` | All blocks concatenated as newline-separated plain text. |
| `WordCount` | `int` | `—` | Count of whitespace-delimited words across all blocks. |
| `CharacterCount` | `int` | `—` | Total UTF-16 character count across all block text. |

## Related

- [Rich text editor](/arc/rich-text-editor): Full WYSIWYG editor producing and editing `RichTextDocument` models.
- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with Mermaid diagrams and RaTeX math.
- [Code block](/arc/code-block): Standalone syntax-highlighted code block with copy button.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with inline document previews.

## Source

- `src/AwA.Arc.RichTextEditor/Components/RichTextViewer.cs`
- NuGet package: `AwAUI.Arc.RichTextEditor`
