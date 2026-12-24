---
title: "Rich text editor"
summary: "Direct-drawing WYSIWYG block editor with floating selection toolbar, slash commands, Monarch syntax-highlighted code blocks, interactive tables, find and replace, and Markdown/HTML round-tripping."
---

<Demo name="WYSIWYG Canvas Rich Text Editor" />

## When to use

`RichTextEditor` is a structured block-based WYSIWYG writing surface rendered on a single retained `DrawingSurface` (`RichTextEditorSurface`) backed by an immutable `RichTextEditorEngine`. It handles inline formatting, headings, nested lists, task checklists, quotes, Monarch syntax-highlighted code blocks, interactive resizable tables, slash commands (`/`), find and replace, and bidirectional Markdown/HTML conversion out of the box.

- **Release notes and technical changelogs**: engineers type `# `, `- `, `[] `, or fenced ```` ``` ```` blocks and export clean Markdown straight into a release pipeline.
- **Knowledge base and Notion-style docs authoring**: hide the top toolbar (`ShowToolbar="false"`) and let authors work with the left-gutter block handle, selection bubble toolbar, and `/` command palette.
- **Collaborative comments, postmortems, and incident summaries**: combine rich inline marks, callout quotes, and code blocks, then flip `ReadOnly="true"` once published so readers can select and copy without mutating content.
- **Embedded HTML/Markdown round-tripping**: bind `Markdown` or `Html` and handle `OnContentChanged` or `OnMarkdownChanged` for live previews, autosave, and word/character counts.

## When not to use

- **Plain multi-line input without blocks or formatting**: use [Textarea](/arc/textarea) for lightweight wrapped text entry.
- **Inline @mentions or #tags inside a short input**: use [Mention input](/arc/mention-input).
- **Single-line in-place renaming**: use [Inline edit](/arc/inline-edit) on card titles and table cells.
- **Read-only code display**: use [Code block](/arc/code-block) when displaying immutable syntax-highlighted source with a copy button.
- **Static rendered Markdown or rich text without editing**: use [Markdown](/arc/markdown) or [Rich text viewer](/arc/rich-text-viewer).

## Usage

Install `AwAUI.Arc.RichTextEditor` and register Arc theme tokens and rich text editor controls once during application startup:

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

Bind `Markdown` or `Html` and toggle chrome flags such as `ShowToolbar`, `ShowFloatingToolbar`, `ShowBlockHandles`, and `ShowStatusBar`:

```xml
@using AwA.Arc.RichTextEditor

<RichTextEditor Markdown="@_draftMarkdown"
                ShowToolbar="true"
                ShowFloatingToolbar="true"
                ShowBlockHandles="true"
                ShowStatusBar="true"
                Placeholder="Type '/' for commands, or start writing..."
                OnMarkdownChanged="@(md => _draftMarkdown = md)" />
```

### Programmatic C# usage

Instantiate `RichTextEditor` directly or interact with `Engine` (`RichTextEditorEngine`) for headless document commands, undo/redo, find/replace, and converter round-trips:

```csharp
using AwA.Arc.RichTextEditor;

var editor = new RichTextEditor
{
    Markdown = "# Release Notes\n\nBuilt with **AwAUI** and *Arc* tokens.",
    ShowToolbar = true,
    ShowFloatingToolbar = true,
    ShowBlockHandles = true,
    ShowStatusBar = true,
    OnContentChanged = args => SyncPreview(args.Markdown, args.Html),
    OnCodeCopy = code => CopyToClipboard(code),
};
```

## Examples

### Docs-style minimal surface (floating toolbar + slash commands)

Hide the top toolbar (`ShowToolbar="false"`) and status bar (`ShowStatusBar="false"`) for a clean Notion/Arc Docs surface: select text for the floating bubble bar, hover any block for the left-gutter handle, or type `/` and Markdown prefixes (`# `, `- `, `[] `, `> `, ```` ``` ````).

<Demo name="Docs-style minimal surface (floating toolbar + slash commands)" />

### Read-only rendered document

Set `ReadOnly = true` to display rich formatted documents, syntax-highlighted code blocks, and interactive-width tables without editing chrome while keeping text selectable and copyable.

<Demo name="Read-only rendered document" />

## Anatomy and states

1. **Top formatting toolbar** (`ShowToolbar`): optional bar hosting block-type switches, inline mark toggles, text/highlight color pickers, alignment controls, link trigger, and undo/redo actions.
2. **Writing canvas** (`data-slot="arc-rte-surface"`): single retained `DrawingSurface` painting blocks, list bullets, task checkboxes, quote bars, code syntax highlighting, table gridlines, caret, and selection without per-frame DOM rebuilds.
3. **Left-gutter block handle** (`ShowBlockHandles`): hover-triggered gutter handle opening block conversion, reordering, and deletion actions.
4. **Floating selection toolbar** (`ShowFloatingToolbar`): selection-anchored formatting bubble appearing above non-empty selections (suppressed when the slash menu, link bar, or block handle menu is active).
5. **Slash menu, link bar, and find/replace bar**: transient overlays triggered by `/`, `Ctrl+K`, `Ctrl+F`, or `Ctrl+H` and dismissed with `Escape`.
6. **Status bar** (`ShowStatusBar`): displays the active block kind (`Paragraph`, `Heading 1`, `Code Block`, etc.) alongside tabular word, character, and block counts.

### Interaction states

- **Read-only (`ReadOnly="true"`)**: hides the top toolbar, block handles, and floating toolbar, sets `aria-readonly="true"`, and blocks mutations while preserving selection, copy, and `Ctrl+F` find.
- **Empty placeholder**: renders `Placeholder` (`"Type '/' for commands, or start writing..."` by default) in muted text inside an empty initial paragraph.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`RichTextEditor` keeps typing latency flat by redrawing dirty regions on `DrawingSurface` and updating the left-gutter block handle imperatively through retained style overrides (`SetStyleOverride`) without rebuilding the component tree. Overlay bars and popovers follow `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, **Off**).

## Accessibility and keyboard

- **Semantic roles & ARIA**: root shell carries `role="region"` and `aria-label="Rich text editor"`; the canvas surface carries `role="textbox"`, `aria-multiline="true"`, and `aria-readonly`.
- Provide a custom `aria-label` via `Rest` when hosting multiple editors on the same screen.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Ctrl+B` / `Ctrl+I` / `Ctrl+U` | Toggles bold, italic, or underline on the active selection or caret marks (use `⌘` on macOS). |
| `Ctrl+Shift+X` / `Ctrl+E` | Toggles strikethrough or inline code marks. |
| `Ctrl+F` | Opens the in-editor find bar. |
| `Ctrl+Z` / `Ctrl+Shift+Z` (or `Ctrl+Y`) | Undoes or redoes the last immutable document transaction. |
| `Ctrl+A` / `Ctrl+C` / `Ctrl+X` / `Ctrl+V` | Selects all, copies, cuts, or pastes rich HTML/plain text fragments. |
| `Enter` / `Shift+Enter` | Splits the block (exiting empty list items/quotes), or inserts a soft line break (`Shift+Enter` outside code blocks). |
| `Tab` / `Shift+Tab` | Indents or outdents list items, or inserts two spaces inside a `CodeBlock`. |
| `/` | Opens the caret-anchored slash command menu to insert or convert blocks. |
| `Escape` | Closes active slash, block, color, code-language, link, or find overlays and returns focus to the canvas. |

## Responsive and performance notes

- **Zero per-frame DOM churn**: `RichTextEditorSurface` measures and paints blocks directly on a single `DrawingSurface` with native IME (`TextInputClient`) integration, keeping scrolling and typing responsive even on large documents.
- **Responsive shell**: `w-full` canvas sizing wraps text lines automatically to the available editor width while code blocks and wide tables manage horizontal content cleanly.

## API reference

Public properties and callbacks on `RichTextEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | Controlled or initial immutable structured document. |
| `Html` | `string?` | `null` | Initial or synced HTML document converted via `RichTextHtmlConverter` (used when `Document` and `Markdown` are `null`). |
| `Markdown` | `string?` | `null` | Initial or synced Markdown document converted via `RichTextMarkdownConverter` (used when `Document` is `null`). |
| `Placeholder` | `string?` | `"Type '/' for commands, or start writing..."` | Placeholder displayed in empty paragraphs. |
| `ReadOnly` | `bool` | `false` | Disables editing interactions and hides editing chrome. |
| `ShowBlockHandles` | `bool` | `true` | Shows the left-gutter hover handle for turning, reordering, or deleting blocks. |
| `ShowFloatingToolbar` | `bool` | `true` | Shows the selection-anchored floating bubble formatting toolbar. |
| `ShowStatusBar` | `bool` | `true` | Displays active block kind and tabular word/character/block counts. |
| `ShowToolbar` | `bool` | `true` | Shows the top formatting, color, alignment, and block-type toolbar. |
| `OnCodeCopy` | `Action<string>?` | `null` | Invoked when a code block's copy button is clicked. |
| `OnContentChanged` | `Action<RichTextContentChangedEventArgs>?` | `null` | Raised on every document mutation with `Document`, `PlainText`, `Markdown`, and `Html`. |
| `OnMarkdownChanged` | `Action<string>?` | `null` | Convenience callback invoked with serialized Markdown whenever content changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root editor shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Engine` | `RichTextEditorEngine` | `Created per instance` | Underlying headless editing engine with undo/redo, find/replace, clipboard, and table mutations. |

## Supporting types

### `RichTextAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Aligns block text to the reading start edge (left in LTR). |
| `Center` | `1` | Centers block text horizontally within the writing surface. |
| `End` | `2` | Aligns block text to the reading end edge (right in LTR). |

### `RichTextBlock` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the block instance across edits. |
| `Kind` | `RichTextBlockKind` | `—` | Structural block variant (`Paragraph`, `Heading1`, `CodeBlock`, `Table`, etc.). |
| `Runs` | `ImmutableArray<RichTextRun>` | `—` | Styled inline text runs within the block. |
| `Language` | `string?` | `—` | Syntax language identifier for `CodeBlock` blocks (e.g. `"csharp"`, `"bash"`). |
| `IsChecked` | `bool` | `—` | Checkbox completion state for `TaskListItem` blocks. |
| `IndentLevel` | `int` | `—` | Zero-based nesting depth for list items. |
| `Alignment` | `RichTextAlignment` | `—` | Horizontal text alignment for the block. |
| `TableRows` | `ImmutableArray<RichTextTableRow>` | `—` | Row and cell matrix for `Table` blocks. |
| `ImageSrc` | `string?` | `—` | Image source URI or path for `Image` blocks. |
| `ImageAlt` | `string?` | `—` | Alternative text description for `Image` blocks. |
| `PlainText` | `string` | `—` | Plain text content of the block. |
| `Length` | `int` | `—` | UTF-16 length of the block's inline text runs (`0` for atomic/table blocks). |
| `IsListItem` | `bool` | `—` | True for bullet, ordered, or task list item blocks. |
| `IsHeading` | `bool` | `—` | True for `Heading1`, `Heading2`, or `Heading3` blocks. |
| `IsAtomic` | `bool` | `—` | True for non-text atomic blocks (`HorizontalRule`, `Image`). |
| `IsTextual` | `bool` | `—` | True when the block holds editable inline text runs. |
| `IsEmpty` | `bool` | `—` | True when the block contains no text or atomic content. |

### `RichTextBlockKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Paragraph` | `0` | Standard body text paragraph block. |
| `Heading1` | `1` | Top-level heading block (`# `). |
| `Heading2` | `2` | Second-level heading block (`## `). |
| `Heading3` | `3` | Third-level heading block (`### `). |
| `BlockQuote` | `4` | Indented quotation block with a leading accent bar (`> `). |
| `BulletListItem` | `5` | Unordered bulleted list item (`- `). |
| `OrderedListItem` | `6` | Numbered ordered list item (`1. `). |
| `TaskListItem` | `7` | Interactive checklist item with toggleable `IsChecked` state (`[] `). |
| `CodeBlock` | `8` | Syntax-highlighted fenced code block (` ``` `) with optional copy action. |
| `HorizontalRule` | `9` | Full-width divider rule (`---`). |
| `Table` | `10` | Multi-row, multi-column editable table block. |
| `Image` | `11` | Standalone image block carrying `ImageSrc` and `ImageAlt`. |

### `RichTextContentChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument` | `—` | Updated immutable `RichTextDocument` snapshot. |
| `PlainText` | `string` | `—` | Concatenated plain text representation of the document. |
| `Markdown` | `string` | `—` | Serialized Markdown representation produced by `RichTextMarkdownConverter`. |
| `Html` | `string` | `—` | Sanitized HTML representation produced by `RichTextHtmlConverter`. |

### `RichTextDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Blocks` | `ImmutableArray<RichTextBlock>` | `—` | Ordered immutable list of blocks composing the document. |
| `BlockCount` | `int` | `—` | Total number of blocks in `Blocks`. |
| `PlainText` | `string` | `—` | Returns all blocks concatenated as plain text separated by newlines. |
| `WordCount` | `int` | `—` | Counts whitespace-delimited words across all blocks. |
| `CharacterCount` | `int` | `—` | Counts total characters across all block text. |

## Related

- [Textarea](/arc/textarea): Plain multi-line input without formatting chrome or block structure.
- [Code block](/arc/code-block): Read-only syntax-highlighted source listing with built-in copy button.
- [Markdown](/arc/markdown): Static Markdown document renderer for agent responses and help articles.
- [Rich text viewer](/arc/rich-text-viewer): Read-only rich document display component.
- [Mention input](/arc/mention-input): Text field with inline `@mention` and `#tag` autocomplete.

## Source

- `src/AwA.Arc.RichTextEditor/Components/RichTextEditor.cs`
- NuGet package: `AwAUI.Arc.RichTextEditor`
