---
title: "Diff editor"
summary: "Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation, and hunk revert."
---

<Demo name="Preview" />

## When to use

`DiffEditor` compares `OriginalText` (read-only baseline) against `ModifiedText` (editable unless `IsReadOnly` is true) using the Monaco diff engine: line-level matching, character-level inline highlights, moved-block connector strips, gutter `+` / `−` indicators, diff overview ruler, and single-click hunk revert arrows.

- **Reviewing generated edits, patches, or migrations**: inspect AI code suggestions, merge outputs, or schema migrations with synchronized scrolling across both panes.
- **Before-and-after configuration audits**: highlight exact changed lines and characters across JSON, YAML, C#, or SQL files, collapsing unchanged stretches with `HideUnchangedRegions`.
- **Selective hunk revert**: let users accept most of a change while clicking the revert gutter arrow (or calling `RevertChange()`) to restore individual hunks back to `OriginalText`.
- **Narrow or single-column review panels**: toggle `RenderSideBySide` to `false` to display removed lines as inline view zones inside the modified editor.

## When not to use

- **Editing a single source file with no baseline comparison**: use [Code editor](/arc/code-editor).
- **Read-only unified diff snippets inside prose documentation**: use [Markdown](/arc/markdown) or [Code block](/arc/code-block).
- **Comparing two images visually with a slider**: use [Image compare](/arc/image-compare).

## Usage

Install `AwAUI.Arc.Editor.Controls` and register Arc theme tokens and editor controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="h-[340px] w-full">
    <DiffEditor OriginalText="@_savedSource"
                ModifiedText="@_draftSource.Value"
                LanguageId="csharp"
                RenderSideBySide="true"
                HideUnchangedRegions="false"
                IgnoreTrimWhitespace="true"
                OnModifiedTextChanged="@(next => _draftSource.Value = next)" />
</div>
```

### Imperative C# usage

```csharp
using AwA.Arc;

DiffEditor? diffRef = null;

var diff = new DiffEditor
{
    OriginalText = beforeText,
    ModifiedText = afterText,
    LanguageId = "csharp",
    RenderSideBySide = true,
    HideUnchangedRegions = false,
    OnReady = d => diffRef = d,
    OnDiffComputed = stats =>
    {
        summary = stats.IsIdentical
            ? "No changes"
            : $"{stats.ChangeCount} change(s): +{stats.InsertedLineCount} / -{stats.RemovedLineCount}";
    },
    OnModifiedTextChanged = next => UpdateDraft(next),
};
```

### Programmatic navigation and hunk revert

Capture the mounted instance via `OnReady` to jump between hunks, revert changes at the active line, expand collapsed unchanged blocks, or recompute synchronously:

- `GoToNextDiff()` / `GoToPreviousDiff()`: steps to the next or previous change hunk and centers it in view.
- `RevertChange(int? modifiedLineNumber = null)`: reverts the hunk containing `modifiedLineNumber` (or the current cursor line when omitted).
- `ExpandAllUnchangedRegions()`: expands every collapsed unchanged region when `HideUnchangedRegions` is enabled.
- `ComputeDiffNow()`: synchronously recomputes and applies diff decorations immediately.

### Anatomy and modes

- **Side-by-side mode** (`RenderSideBySide = true`): mounts two synchronized `CodeEditor` panes (`OriginalText` read-only on the left, `ModifiedText` on the right) separated by a moved-blocks connector strip and a diff overview ruler.
- **Inline mode** (`RenderSideBySide = false`): renders a single `ModifiedText` editor with deleted original lines inserted inline as read-only view zones.
- **Collapsed unchanged regions** (`HideUnchangedRegions = true`): folds long unchanged spans into expandable summary bars while keeping `3` lines of context around every change.

### Design tokens

Tokens referenced by `DiffEditor` and its embedded `CodeEditor` panes:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`

## Motion

- Stepping between hunks via `F7` / `Shift+F7` or `GoToNextDiff()` / `GoToPreviousDiff()` reveals and centers both panes smoothly.
- No continuous background animations run while idle.

## Accessibility and keyboard

- **Semantic roles**: inherits `textbox` semantics on each embedded `CodeEditor` pane (`OriginalText` is read-only; `ModifiedText` respects `IsReadOnly`).
- Differences are conveyed using both color tints and `+` / `−` gutter indicators so status never depends on color alone.
- Provide a descriptive `aria-label` via `Rest` or an adjacent heading describing what versions are being compared.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `F7` | Jumps to the next diff hunk and centers it in the viewport. |
| `Shift+F7` | Jumps to the previous diff hunk and centers it in the viewport. |
| `Ctrl+F` (`Cmd+F`) | Opens the Find widget inside the focused pane. |
| `CodeEditor` keys | Standard cursor navigation, selection, undo/redo (`Ctrl+Z`/`Ctrl+Y`), and folding inside the active pane. |

## API reference

Public properties and callbacks on `DiffEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `FontSize` | `double` | `13.5` | Monospace font size applied to both editor panes. |
| `HideUnchangedRegions` | `bool` | `false` | Collapses long unchanged spans into expandable summary bars. |
| `IgnoreTrimWhitespace` | `bool` | `true` | Ignores leading and trailing whitespace differences when computing hunks. |
| `InlineStyle` | `string?` | `null` | Optional inline CSS style applied to the diff editor container. |
| `IsReadOnly` | `bool` | `false` | Makes `ModifiedText` read-only in addition to `OriginalText`. |
| `LanguageId` | `string` | `"plaintext"` | Monarch language ID used for syntax highlighting in both panes. |
| `ModifiedText` | `string` | `""` | Modified document text (editable unless `IsReadOnly` is true). |
| `OriginalText` | `string` | `""` | Read-only baseline text shown on the left (or inline removed zones). |
| `RenderSideBySide` | `bool` | `true` | True for aligned dual panes; false for inline removed-line view zones. |
| `OnDiffComputed` | `Action<DiffComputedEventArgs>?` | `null` | Invoked whenever diff recomputation finishes with summary counts. |
| `OnModifiedTextChanged` | `Action<string>?` | `null` | Invoked after the user edits `ModifiedText` or reverts a hunk. |
| `OnReady` | `Action<DiffEditor>?` | `null` | Invoked when the diff editor finishes mounting with the component instance. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |

## Supporting types

### `DiffComputedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ChangeCount` | `int` | `—` | Number of changed line hunks detected between `OriginalText` and `ModifiedText`. |
| `InsertedLineCount` | `int` | `—` | Number of new or changed lines in `ModifiedText`. |
| `RemovedLineCount` | `int` | `—` | Number of removed or changed lines from `OriginalText`. |
| `MovedBlockCount` | `int` | `—` | Number of relocated code blocks detected between versions. |
| `IsIdentical` | `bool` | `—` | True when both texts are character-for-character identical. |
| `HitTimeout` | `bool` | `—` | True when the diff computation hit its time budget and produced a fast approximation. |

## Related

- [Code editor](/arc/code-editor): Full Monaco-architecture single-document editor with LSP and multi-cursor.
- [Code block](/arc/code-block): Read-only syntax-highlighted snippet with copy action.
- [Markdown](/arc/markdown): Streaming Markdown viewer supporting unified diff blocks.
- [Image compare](/arc/image-compare): Interactive before/after comparison slider for images.

## Source

- `src/AwA.Arc.Editor.Controls/DiffEditor/DiffEditor.cs`
- NuGet package: `AwAUI.Arc.Editor.Controls`
