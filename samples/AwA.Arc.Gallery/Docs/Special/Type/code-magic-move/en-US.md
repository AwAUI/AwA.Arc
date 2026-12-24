---
title: "Code magic move"
summary: "Keynote-style Magic Move token diff animator for code slides."
---

<Demo name="CodeMagicMove" />

## When to use

`CodeMagicMove` — Keynote-style Magic Move token diff animator for code slides.

- Use when you need keynote-style Magic Move token diff animator for code slides.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`CodeMagicMove` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A code block that moves between versions of a snippet: words that stay glide to their new line and column, removed words fade and lift out, and new code types in behind an accent caret while the block grows or shrinks to the new line count.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Performance**: Step dots, arrow keys, and a sideways drag walk through each change, rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `CodeMagicMove`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent override for the caret, changed-line bands, and active dot fill. |
| `AutoPlay` | `bool` | `true` | Whether the walkthrough automatically advances through steps, looping from last back to first. |
| `FileName` | `string?` | `null` | Default file name shown in the header when a step's own FileName is empty. |
| `Interval` | `TimeSpan` | `TimeSpan` | How long autoplay rests on a step before moving on; the active dot fills meanwhile. |
| `IsPaused` | `bool?` | `null` | Optional controlled pause flag. Stepping, dragging, or clicking pause sets local pause. |
| `Label` | `string` | `"Code Magic Move"` | The accessible name of the walkthrough. |
| `Language` | `string` | `"csharp"` | Language used to highlight the code (e.g. `tsx`, `csharp`, `json`). |
| `Speed` | `double` | `1` | Multiplies the pace of every move (must be finite and positive; defaults to 1). |
| `Value` | `int?` | `null` | Optional controlled step index. When null, the component manages its own index. |
| `Steps` | `IReadOnlyList<CodeMagicMoveStep>?` | `null` | The ordered code versions to walk through. |
| `ControllerRef` | `Action<CodeMagicMove>?` | `null` | Optional controller callback invoked with this instance once mounted (for imperative control in demos/tests). |
| `OnPausedChanged` | `Action<bool>?` | `null` | Raised when the pause state changes. |
| `OnValueChanged` | `Action<int, CodeMagicMoveStep>?` | `null` | Raised when a move starts toward a different step or when a drag commits to one. |
| `Class` | `string?` | `null` | Optional custom CSS classes appended to the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AddedLines` | `int` | `not extracted` | Lines added in the current step relative to the previous step (0 on step 0). |
| `CurrentFileName` | `string` | `not extracted` | Read-only current file name state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | The currently active step index. |
| `CurrentStep` | `CodeMagicMoveStep?` | `not extracted` | The step currently shown. |
| `IsMoving` | `bool` | `not extracted` | Read-only is moving state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `RemovedLines` | `int` | `not extracted` | Lines removed in the current step relative to the previous step (0 on step 0). |

## Supporting types

### `CodeMagicMoveStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `FileName` | `string` | `—` | Default file name shown in the header when a step's own FileName is empty. |
| `Code` | `string` | `—` | Text data supplied by the consuming application. |
| `Caption` | `string?` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |

## Related

- [Keycap keyboard](/arc/keycap-keyboard): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Sand text](/arc/sand-text): Particle-dispersing kinetic sand typography canvas.
- [Typewriter terminal](/arc/typewriter-terminal): Scripted streaming typewriter CLI playback block.

## Source

- `src/AwA.Arc.Special.Motion/Type/CodeMagicMove.cs`
- NuGet package: `AwAUI.Arc.Special`
