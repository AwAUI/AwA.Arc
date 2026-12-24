---
title: "Diff editor"
summary: "Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert."
---

<Demo name="Preview" />

## When to use

`DiffEditor` — Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.

- Use when you need monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Editor.Controls` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`DiffEditor` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `DiffEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `FontSize` | `double` | `13.5` | Controls the font size setting. |
| `HideUnchangedRegions` | `bool` | `false` | Collapses long unchanged spans to expandable regions. |
| `IgnoreTrimWhitespace` | `bool` | `true` | Ignores leading/trailing whitespace differences. |
| `InlineStyle` | `string?` | `null` | Text value controlling the component's inline style content. |
| `IsReadOnly` | `bool` | `false` | Controls whether the component is in the read only state. |
| `LanguageId` | `string` | `"plaintext"` | Text value controlling the component's language id content. |
| `ModifiedText` | `string` | `""` | Editable modified text. |
| `OriginalText` | `string` | `""` | Read-only baseline text. |
| `RenderSideBySide` | `bool` | `true` | Toggles aligned side-by-side panes vs. inline removed-line zones. |
| `OnDiffComputed` | `Action<DiffComputedEventArgs>?` | `null` | Invoked when the diff computed event occurs; inspect the delegate signature for its event payload. |
| `OnModifiedTextChanged` | `Action<string>?` | `null` | Invoked after modified text changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<DiffEditor>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |

## Supporting types

### `DiffComputedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ChangeCount` | `int` | `—` | The number of changes (runs of changed lines). |
| `InsertedLineCount` | `int` | `—` | The number of lines of the modified text that are new or changed. |
| `RemovedLineCount` | `int` | `—` | The number of lines of the original text that were removed or changed. |
| `MovedBlockCount` | `int` | `—` | The number of blocks of lines that moved. |
| `IsIdentical` | `bool` | `—` | Whether the two texts are the same, character for character. |
| `HitTimeout` | `bool` | `—` | Whether the computation ran out of time; the diff is then an approximation. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](/arc/attachment-panel): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source

- `src/AwA.Arc.Editor.Controls/DiffEditor/DiffEditor.cs`
- NuGet package: `AwAUI.Arc.Editor.Controls`
