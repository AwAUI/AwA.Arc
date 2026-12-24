---
title: "File dropzone"
summary: "Dashed upload target with browse trigger and removable file list formatted with ArcFormatting.Bytes."
---

<Demo name="Upload" />

## When to use

`FileDropzone` — Dashed upload target with browse trigger and removable file list formatted with ArcFormatting.Bytes.

- Use when you need dashed upload target with browse trigger and removable file list formatted with ArcFormatting.Bytes.
- **Technical authoring and code review**: view or edit source code, diffs, formulas, or streaming Markdown with syntax highlighting.
- **Structured metadata and uploads**: inspect typed properties, upload attachments, or capture freehand signatures inline.
- **Conversational AI workspaces**: stream rich assistant replies alongside tool outputs, citations, and inline actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<FileDropzone Files="@_files.Value"
              FilesChanged="@(next => _files.Value = next)"
              Accept=".json, .webp, .svg, .pdf"
              Multiple="true"
              OnBrowseClick="@AttachSampleFile" />

@code {
    readonly State<IReadOnlyList<DroppedFileInfo>> _files = new(
        new DroppedFileInfo[]
        {
            new("design-tokens.json", 18_420, "application/json"),
            new("hero-preview.webp", 284_910, "image/webp"),
        });
}
```

## Examples

### Single file

Set Multiple = false and custom heading copy for single-document uploads such as signed agreements.

<Demo name="Single file" />

## Anatomy and states

State accepted formats and file limits in Accept or Subtitle up front so users know what the drop target expects before dragging.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `FileDropzone`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | Accepted file extensions or MIME filter shown in the hint. |
| `Multiple` | `bool` | `true` | Allows accumulating multiple dropped files when true. |
| `Subtitle` | `string?` | `null` | Secondary hint line displayed beneath the heading. |
| `Title` | `string?` | `null` | Custom dropzone heading text. |
| `Files` | `IReadOnlyList<DroppedFileInfo>?` | `null` | Controlled file list. Leave null for uncontrolled mode. |
| `FilesChanged` | `Action<IReadOnlyList<DroppedFileInfo>>?` | `null` | Callback fired whenever files are dropped or removed. |
| `OnBrowseClick` | `Action?` | `null` | Shows a Browse files button and handles drop area clicks. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Supporting types

### `DroppedFileInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `SizeBytes` | `long` | `—` | Numeric value supplied by the consuming application. |
| `ContentType` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source

- `src/AwA.Arc.Extras/Editors/FileDropzone.cs`
- NuGet package: `AwAUI.Arc`
