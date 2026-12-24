---
title: "Shatter button"
summary: "Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo."
---

<Demo name="Delete a draft" />

## When to use

`ShatterButton` — Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.

- Use when you need delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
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

## Examples

### Confirmation only

Outside a Shatter wrapper the button just asks for confirmation. Press Escape to cancel.

<Demo name="Confirmation only" />

## Anatomy and states

`ShatterButton` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- A destructive button that asks once, then breaks the surrounding Shatter from the exact point where it was pressed (touch and pointer presses from the press point, keyboard presses from the middle of the button).
- Unmatched attributes (for example `aria-label`) are passed to the native button.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Delete` | Removes the selected item or deletes the following character. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: A destructive button that asks once, then breaks the surrounding Shatter from the exact point where it was pressed (touch and pointer presses from the press point, keyboard presses from the middle of the button).

## API reference

Public properties and callbacks on `ShatterButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible name of the button (e.g. `"Remove Ada Lovelace"`). |
| `Confirm` | `bool` | `true` | Require a second press to commit. |
| `Disabled` | `bool` | `false` | Disables the button. |
| `TimeoutMs` | `int` | `3000` | Time before the confirmation resets. |
| `Child` | `Node?` | `null` | The content that breaks (single node). Shards are clipped copies of it, so text, images, and controls all break as they look. |
| `ConfirmLabel` | `Node?` | `null` | Label while waiting for the second press (default `"Confirm"`). Both labels share one grid cell, so the width never jumps. |
| `OnConfirm` | `Action?` | `null` | Run after the final press. |
| `Class` | `string?` | `null` | Extra Tailwind classes on the root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.
- [Dot matrix loader](/arc/dot-matrix-loader): Animated LED dot-matrix progress pattern loader.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/ShatterButton.cs`
- NuGet package: `AwAUI.Arc.Special`
