---
title: "Rich text viewer"
summary: "Lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead."
---

<Demo name="Read-only Markdown rendering" />

## When to use

`RichTextViewer` — Lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead.

- Use when you need lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.RichTextEditor` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.RichTextEditor
```

```csharp
ArcTheme.Register();
AwA.Arc.RichTextEditor.ArcRichTextEditorControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`RichTextViewer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `article`, `img`, `link`, `table`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-level`, `aria-readonly`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead.
- **Performance**: Lightweight, read-only renderer for RichTextDocument (or Markdown/HTML/JSON input).

## API reference

Public properties and callbacks on `RichTextViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | Structured document (takes precedence over Markdown, Html, and Json). |
| `Html` | `string?` | `null` | Optional HTML input parsed into a RichTextDocument when Document and Markdown are null. |
| `Json` | `string?` | `null` | Optional JSON input parsed via RichTextJsonConverter when higher-precedence inputs are null. |
| `Markdown` | `string?` | `null` | Optional Markdown input parsed into a RichTextDocument when Document is null. |
| `ShowCodeCopyButton` | `bool` | `true` | Displays a copy button in code block headers. |
| `OnCodeCopy` | `Action<string>?` | `null` | Invoked when a code block copy button is clicked. |
| `OnLinkClick` | `Action<string>?` | `null` | Invoked when a link inside the document is clicked. |
| `Class` | `string?` | `null` | Optional additional Tailwind classes merged onto the viewer root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ResolvedDocument` | `RichTextDocument` | `not extracted` | Read-only resolved document state exposed by the component. |

## Supporting types

### `RichTextAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` |  |
| `Center` | `1` |  |
| `End` | `2` |  |

### `RichTextBlock` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Kind` | `RichTextBlockKind` | `—` | Structured data supplied by the consuming application. |
| `Runs` | `ImmutableArray<RichTextRun>` | `—` | Collection data supplied by the consuming application. |
| `Language` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsChecked` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IndentLevel` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Alignment` | `RichTextAlignment` | `—` | Structured data supplied by the consuming application. |
| `TableRows` | `ImmutableArray<RichTextTableRow>` | `—` | Collection data supplied by the consuming application. |
| `ImageSrc` | `string?` | `—` | Text data supplied by the consuming application. |
| `ImageAlt` | `string?` | `—` | Text data supplied by the consuming application. |
| `PlainText` | `string` | `—` | Plain text content of the block. |
| `Length` | `int` | `—` | UTF-16 length of the block's inline text runs (0 for atomic/table blocks). |
| `IsListItem` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsHeading` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsAtomic` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsTextual` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `RichTextBlockKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Paragraph` | `0` |  |
| `Heading1` | `1` |  |
| `Heading2` | `2` |  |
| `Heading3` | `3` |  |
| `BlockQuote` | `4` |  |
| `BulletListItem` | `5` |  |
| `OrderedListItem` | `6` |  |
| `TaskListItem` | `7` |  |
| `CodeBlock` | `8` |  |
| `HorizontalRule` | `9` |  |
| `Table` | `10` |  |
| `Image` | `11` |  |

### `RichTextDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Blocks` | `ImmutableArray<RichTextBlock>` | `—` | Collection data supplied by the consuming application. |
| `BlockCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `PlainText` | `string` | `—` | Returns all blocks concatenated as plain text separated by newlines. |
| `WordCount` | `int` | `—` | Counts whitespace-delimited words across all blocks. |
| `CharacterCount` | `int` | `—` | Counts total characters across all block text. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source

- `src/AwA.Arc.RichTextEditor/Components/RichTextViewer.cs`
- NuGet package: `AwAUI.Arc.RichTextEditor`
