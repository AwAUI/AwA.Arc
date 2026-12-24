---
title: "Code block"
summary: "Read-only monospace code viewer with a filename and language header, syntax highlighting, line numbers, and copy confirmation."
---

<Demo name="Default" />

## When to use

`CodeBlock` renders a source file or command snippet inside a read-only, selectable frame with an optional filename and language header, a tabular-number line gutter, syntax coloring via `CodeBlockHighlighter`, and a copy button with timed confirmation. Use it in documentation, onboarding checklists, and developer consoles where readers need to inspect and copy code without an editable text input.

- **Install and setup instructions**: Display `dotnet add package`, shell commands, or `.env` configuration snippets with `ShowLineNumbers="false"` and one-click copy feedback.
- **Generated or exported configuration**: Present webhook payloads, CI workflows, or theme setup code in a settings panel where operators copy the complete source intact.
- **Developer portals and API references**: Pair request/response samples or `.awaui` component snippets with a filename and language badge so readers know which file each snippet belongs to.
- **Incident and diagnostics views**: Show failing queries, stack excerpts, or configuration files with line numbers so teammates can reference specific lines during triage.

## When not to use

- **Copying a single short token, secret, or URL**: Use [Copy button](/arc/copy-button) inline instead of wrapping a single value in a code frame.
- **Exploring or searching structured JSON by key**: Use [JSON viewer](/arc/json-viewer) for collapsible tree navigation, key/value search, and per-node JSONPath copying.
- **Editing source code or writing multi-line text**: Use [Code editor](/arc/code-editor) for interactive code editing or [Textarea](/arc/textarea) for plain multi-line input.
- **Browsing a directory hierarchy of files**: Pair [Tree view](/arc/tree-view) beside a `CodeBlock` so selecting a file drives the displayed source.
- **Mixed prose with headings, lists, and fenced snippets**: Use [Markdown](/arc/markdown) when code sits inside a rich formatted document.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<CodeBlock FileName="TelemetryCard.awaui"
           Language="awaui"
           ShowLineNumbers="true"
           ShowCopyButton="true"
           Code="@_source"
           OnCopy="@HandleCopy" />
```

### Programmatic C# usage

```csharp
var block = new CodeBlock
{
    FileName = "ArcSetup.cs",
    Language = "csharp",
    ShowLineNumbers = true,
    ShowCopyButton = true,
    Code = """
           ArcTheme.Register();
           ArcTheme.Apply(t => t.Dark().Accent(ArcAccentPreset.Violet));
           """,
    OnCopy = payload => CopyToClipboard(payload),
};
```

### Anatomy

1. **Header bar** (`data-slot="arc-code-block-header"`): Rendered whenever `FileName`, `Language`, or `ShowCopyButton` is active. Displays a `FileCode` glyph with the truncated `FileName`, a pill badge for `Language`, and the trailing copy button on a muted surface with a bottom border.
2. **Copy action**: Shows a `Copy` icon and `"Copy"` label; clicking it writes `Code` to `Root?.Input.Clipboard` (when available), invokes `OnCopy`, and switches to a `Check` glyph and `"Copied"` in success tokens for 1,800 ms.
3. **Line number gutter** (`ShowLineNumbers`): A fixed-width (`w-10`), right-aligned `tabular-nums` column marked `select-none` so dragging to select code excludes line numbers.
4. **Code body** (`data-slot="arc-code-block-body"`): Horizontal-scrolling monospace rows (`text-[13px] leading-6`) with subtle row hover highlighting. When `CodeBlockHighlighter.Provider` is configured, tokens are colored using Light/Dark OKLCH syntax roles (`CodeBlockSyntaxColors`) with italicized comments.

### Minimal command bar

Disable `ShowLineNumbers` for single-line CLI commands while preserving the header language badge and one-click copy confirmation. If `FileName` is omitted, the header remains clean and compact.

<Demo name="Minimal command bar" />

```xml
@using AwA.Arc

<CodeBlock Language="bash"
           ShowLineNumbers="false"
           Code="dotnet add package AwAUI.Arc" />
```

### Line endings and syntax highlighting

- `CodeBlock` normalizes `\r\n` line endings to `\n` before splitting lines for display and highlighting, while clipboard writes and `OnCopy` always receive the exact `Code` string supplied by your component.
- Syntax highlighting runs through `CodeBlockHighlighter.CreateSession(language)` when `CodeBlockHighlighter.Provider` is registered; without a provider or when `Language` is empty, lines render in crisp foreground monospace text.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The copy action button uses smooth color transitions (`transition-colors`) when switching between its resting `"Copy"` state and the 1,800 ms `"Copied"` confirmation state.
- Line rows apply subtle background color transitions on pointer hover without layout shift.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label` on the copy button dynamically updates from `"Copy code"` to `"Copied code"` while the confirmation state is active.
- **Line number isolation**: Gutter numbers carry `select-none`, keeping clipboard selection focused purely on the source lines.
- **Keyboard focus**: The copy button participates in standard `Tab` navigation with `focus-visible:ring-2 focus-visible:ring-focus-ring` and activates via `Enter` or `Space`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or away from the header copy button. |
| `Enter` / `Space` | Copies `Code` to the clipboard (when available) and invokes `OnCopy` when the copy button is focused. |
| `Ctrl+C` / `Cmd+C` | Copies text manually selected inside the code body. |

## API reference

Public properties and callbacks on `CodeBlock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `""` | Source code string split into monospace lines. |
| `FileName` | `string?` | `null` | Optional filename shown with a FileCode icon in the header. |
| `Language` | `string?` | `null` | Optional language badge and syntax highlighter key displayed in the header bar. |
| `ShowCopyButton` | `bool` | `true` | Renders the Copy button with timed 1,800 ms Copied confirmation. |
| `ShowLineNumbers` | `bool` | `true` | Displays a tabular-nums line number gutter. |
| `OnCopy` | `Action<string>?` | `null` | Optional callback invoked with the `Code` payload when the user clicks Copy (in addition to writing to `Root?.Input.Clipboard`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [JSON viewer](/arc/json-viewer): Interactive collapsible JSON tree with syntax-colored primitives, search, and JSONPath copying.
- [Code editor](/arc/code-editor): Editable syntax-aware code editor surface.
- [Copy button](/arc/copy-button): Lightweight inline button for copying single tokens, keys, or URLs.
- [Tree view](/arc/tree-view): Hierarchical file tree often paired beside a `CodeBlock` preview.
- [Markdown](/arc/markdown): Rich document renderer with inline fenced code blocks.

## Source

- `src/AwA.Arc.Primitives/Tables/CodeBlock.cs`
- NuGet package: `AwAUI.Arc`
