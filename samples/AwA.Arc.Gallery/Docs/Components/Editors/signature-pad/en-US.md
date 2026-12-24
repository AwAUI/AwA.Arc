---
title: "Signature pad"
summary: "Freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear."
---

<Demo name="Sign" />

## When to use

`SignaturePad` — Freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear.

- Use when you need freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear.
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

<SignaturePad Width="420"
              Height="160"
              StrokeWidth="2.5"
              OnChanged="@OnSignatureChanged" />
```

## Examples

### Ink and compact approval pad

Adjust Width, Height, and StrokeWidth to embed a fine-nib signature field inside approval cards.

<Demo name="Ink and compact approval pad" />

## Anatomy and states

Keep the signature pad at least 320px wide so mouse, trackpad, and stylus strokes feel natural above the dashed signing baseline.

`SignaturePad` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-disabled`, `aria-readonly`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear.
- **Performance**: Freehand vector signature pad rendered on a retained DrawingSurface with smooth quadratic curves, pen pressure-sensitive stroke width, Undo/Redo stacks, Disabled & ReadOnly replay/echo modes, stroke data import/export, and pure-C# SVG & PNG export.

## API reference

Public properties and callbacks on `SignaturePad`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Data` | `SignatureData?` | `null` | Optional signature data bound for declarative import / read-only replay. |
| `Disabled` | `bool` | `false` | Disables drawing and editing controls. |
| `Height` | `float` | `160` | Canvas height in logical pixels. |
| `PressureSensitive` | `bool` | `true` | Enables pen pressure-sensitive stroke width modulation (default true). |
| `ReadOnly` | `bool` | `false` | Read-only replay/echo mode that renders imported signature data without editing controls. |
| `ShowReplayButton` | `bool` | `true` | Shows a Replay button in read-only mode when strokes are present (default true). |
| `StrokeWidth` | `float` | `2.5` | Freehand ink stroke width in logical pixels. |
| `Width` | `float` | `420` | Canvas width in logical pixels. |
| `OnChanged` | `Action?` | `null` | Invoked when strokes are drawn, undone, or cleared. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `CanRedo` | `bool` | `not extracted` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `IsEmpty` | `bool` | `true` | Read-only flag indicating whether the canvas has ink. |
| `IsReplaying` | `bool` | `not extracted` | Read-only is replaying state exposed by the component. |
| `StrokeCount` | `int` | `0` | Read-only count of committed strokes. |

## Supporting types

### `SignatureData` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Width` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Height` | `float` | `—` | Numeric value supplied by the consuming application. |
| `StrokeWidth` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Strokes` | `IReadOnlyList<SignatureStroke>` | `—` | Collection data supplied by the consuming application. |

### `SignatureStroke` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Points` | `IReadOnlyList<SignaturePoint>` | `—` | Collection data supplied by the consuming application. |
| `BaseWidth` | `float` | `—` | Numeric value supplied by the consuming application. |
| `HasPressure` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Markdown](/arc/markdown): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](/arc/chat-thread): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](/arc/code-editor): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](/arc/diff-editor): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](/arc/token-text-editor): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source

- `src/AwA.Arc.Extras/Editors/SignaturePad.cs`
- NuGet package: `AwAUI.Arc`
