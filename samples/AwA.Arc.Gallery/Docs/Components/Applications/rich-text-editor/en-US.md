---
title: "Rich text editor"
summary: "Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip."
---

<Demo name="WYSIWYG Canvas Rich Text Editor" />

## When to use

`RichTextEditor` — Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.

- Use when you need structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- **IDE and desktop workbenches**: compose dockable panes, command ribbons, node-graph editors, or spreadsheet-grade grids.
- **Agent-driven UI surfaces**: render declarative protocol payloads with two-way data bindings and typed action dispatch.
- **Long-form block authoring**: edit rich documents with code blocks, tables, and live Markdown/HTML round-tripping.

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

## Examples

### Docs-style minimal surface (floating toolbar + slash commands)

Hide the top toolbar for a clean Notion/Arc Docs surface: select text for the floating bubble bar, hover any block for the left-gutter handle, or type '/' and Markdown prefixes (# , - , [] , > , ```).

<Demo name="Docs-style minimal surface (floating toolbar + slash commands)" />

### Read-only rendered document

Set ReadOnly = true to display rich formatted documents, syntax-highlighted code blocks, and tables without editing chrome.

<Demo name="Read-only rendered document" />

## Anatomy and states

`RichTextEditor` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `region`, `textbox`.
- **ARIA attributes**: `aria-label`, `aria-multiline`, `aria-readonly`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `RichTextEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | Controlled or initial immutable structured document. |
| `Html` | `string?` | `null` | Initial or synced HTML document converted via RichTextHtmlConverter. |
| `Markdown` | `string?` | `null` | Initial or synced Markdown document converted via RichTextMarkdownConverter. |
| `Placeholder` | `string?` | `"Type '/' for commands, or start writing..."` | Placeholder displayed in empty paragraphs. |
| `ReadOnly` | `bool` | `false` | Disables editing interactions and hides editing chrome. |
| `ShowBlockHandles` | `bool` | `true` | Shows the left-gutter hover handle for turning, reordering, or deleting blocks. |
| `ShowFloatingToolbar` | `bool` | `true` | Shows the selection-anchored floating bubble formatting toolbar. |
| `ShowStatusBar` | `bool` | `true` | Displays active block kind and tabular word/character/block counts. |
| `ShowToolbar` | `bool` | `true` | Shows the top formatting, color, alignment, and block-type toolbar. |
| `OnCodeCopy` | `Action<string>?` | `null` | Invoked when a code block's copy button is clicked. |
| `OnContentChanged` | `Action<RichTextContentChangedEventArgs>?` | `null` | Raised on every document mutation for live Markdown/HTML preview sync. |
| `OnMarkdownChanged` | `Action<string>?` | `null` | Convenience callback invoked with serialized Markdown whenever content changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root editor shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Engine` | `RichTextEditorEngine` | `—` | Underlying headless editing engine with undo/redo, find/replace, clipboard, and table mutations. |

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

### `RichTextContentChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument` | `—` | Structured data supplied by the consuming application. |
| `PlainText` | `string` | `—` | Text data supplied by the consuming application. |
| `Markdown` | `string` | `—` | Text data supplied by the consuming application. |
| `Html` | `string` | `—` | Text data supplied by the consuming application. |

### `RichTextDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Blocks` | `ImmutableArray<RichTextBlock>` | `—` | Collection data supplied by the consuming application. |
| `BlockCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `PlainText` | `string` | `—` | Returns all blocks concatenated as plain text separated by newlines. |
| `WordCount` | `int` | `—` | Counts whitespace-delimited words across all blocks. |
| `CharacterCount` | `int` | `—` | Counts total characters across all block text. |

## Related

- [Dock layout](/arc/dock-layout): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](/arc/ribbon): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](/arc/workflow-canvas): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [DataGrid (Spreadsheet)](/arc/spreadsheet-grid): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](/arc/a2ui-surface): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source

- `src/AwA.Arc.RichTextEditor/Components/RichTextEditor.cs`
- NuGet package: `AwAUI.Arc.RichTextEditor`
