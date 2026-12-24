---
title: "Confirm popover"
summary: "Compact anchored destructive confirmation popover."
---

<Demo name="ConfirmPopover" />

## When to use

`ConfirmPopover` — Compact anchored destructive confirmation popover.

- Use when you need compact anchored destructive confirmation popover.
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
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`ConfirmPopover` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-sm`, `--arc-control-sm`, `--arc-danger-disabled`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official `OverlayAnchoredMotion.Popover` spring scale (0.97 → 1.0, 5 px directional travel on 580 ms `CssSpring`, 160 ms fade; 160 ms exit at half travel / 0.98) with mid-flight reversal and origin-aligned transform.
- Async ConfirmHandler with 60 fps DrawingSurface spinner cross-fade, disabled Cancel while busy, retry error shake on failure, and confirmed checkmark morph.
- Initial focus on Cancel (or Confirm), Tab focus trapping, Left/Right arrow switching, Escape & outside-click dismiss with focus restoration, and Full/Reduced/Off motion compliance.
- All animations execute via InvalidatePaint and imperative SetStyleOverrides with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Initial focus on Cancel (or Confirm), Tab focus trapping, Left/Right arrow switching, Escape & outside-click dismiss with focus restoration, and Full/Reduced/Off motion compliance.
- **ARIA attributes**: `aria-busy`, `aria-controls`, `aria-describedby`, `aria-disabled`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-labelledby`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Responsive**: Faithfully ports `AwA.Arc.ConfirmPopover` + `OverlayAnchoredPresence` natively to AwAUI: Unified DrawingSurface floating surface (`SurfaceRaised`, 1 px `Border`, `ShadowFloating`) with seamless directional pointer caret.
- **Responsive**: Viewport collision flipping & clamping so the surface and caret always stay in bounds.
- **Performance**: Async ConfirmHandler with 60 fps DrawingSurface spinner cross-fade, disabled Cancel while busy, retry error shake on failure, and confirmed checkmark morph.

## API reference

Public properties and callbacks on `ConfirmPopover`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Alignment` | `ConfirmPopoverAlignment` | `ConfirmPopoverAlignment.Center` | Alignment along the trigger edge (defaults to Center). |
| `CancelText` | `string` | `"Cancel"` | Cancel action label. |
| `Command` | `ICommand?` | `null` | Optional ICommand executed after confirmation succeeds. |
| `CommandParameter` | `object?` | `null` | Optional parameter passed to Command. |
| `ConfirmText` | `string` | `"Delete"` | Confirm action verb label (e.g. "Delete", "Publish", "Revoke key"). |
| `ConfirmationPlaceholder` | `string?` | `null` | Optional placeholder for the typed confirmation input. |
| `Icon` | `SvgDocument?` | `SvgDocument` | Mark glyph beside the question (defaults to TriangleAlert); set to `null` to hide the mark. |
| `InitialFocus` | `ConfirmPopoverFocus` | `ConfirmPopoverFocus.Cancel` | Which button receives keyboard focus when the popover opens (defaults to Cancel). |
| `IsDestructive` | `bool` | `true` | True (default) for a destructive action using Danger color tokens; false uses Accent/Primary unless Tone is specified. |
| `IsOpen` | `bool?` | `null` | Controlled open state; when null, the popover manages its own open state. |
| `Message` | `string?` | `"All environments, deployments, and logs will be permanently removed."` | Optional secondary line explaining the consequence; null or empty hides it. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (Full / Reduced / Off). |
| `Offset` | `double` | `6` | Gap between trigger edge and popover/caret tip in logical pixels (default 6 px). |
| `Placement` | `ConfirmPopoverPlacement` | `ConfirmPopoverPlacement.Bottom` | Preferred side of the trigger (flips automatically when near a viewport edge). |
| `RequireConfirmationText` | `string?` | `null` | Optional confirmation phrase the user must type before Confirm becomes enabled. |
| `ShowArrow` | `bool` | `true` | Whether to render the integrated directional pointer caret facing the trigger (default true). |
| `Title` | `string` | `"Delete this project?"` | Short, specific confirmation question (e.g. "Delete these notes?"). |
| `Tone` | `ConfirmPopoverTone?` | `null` | Optional explicit semantic tone overriding IsDestructive (Destructive, Accent, Warning, Neutral). |
| `TriggerText` | `string` | `"Delete project"` | Label for the built-in trigger button when Trigger is not supplied. |
| `ZOrder` | `int` | `60` | Optional portal Z-order override (default 60). |
| `Trigger` | `Node?` | `null` | Optional custom trigger node (mirrors `ConfirmPopover.Trigger` / `ConfirmPopover.Attach`). |
| `ConfirmHandler` | `Func<Task<bool>>?` | `null` | Optional async work to run on confirm; shows a spinner and disables Cancel until it returns true (closes) or false/throws (stays open with retry shake). |
| `OnCancel` | `Action?` | `null` | Invoked when the popover is cancelled or dismissed. |
| `OnCancelled` | `Action<ConfirmPopoverCancelledEventArgs>?` | `null` | Detailed cancel callback carrying ConfirmPopoverDismissReason. |
| `OnConfirm` | `Action?` | `null` | Invoked when the action is confirmed. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Invoked when open state changes. |
| `OnReady` | `Action<ConfirmPopover>?` | `null` | Optional callback invoked once mounted with this component instance for imperative control (e.g. ConfirmAsync). |
| `Class` | `string?` | `null` | Additional CSS classes on the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualPlacement` | `ConfirmPopoverPlacement` | `not extracted` | Read-only actual placement state exposed by the component. |
| `IsBusy` | `bool` | `not extracted` | Read-only is busy state exposed by the component. |
| `IsOpenState` | `bool` | `not extracted` | Read-only is open state state exposed by the component. |
| `LastResult` | `string?` | `not extracted` | Read-only last result state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ConfirmPopoverAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` |  |
| `Center` | `1` |  |
| `End` | `2` |  |

### `ConfirmPopoverCancelledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reason` | `ConfirmPopoverDismissReason` | `—` | How the question was dismissed: Cancel button (Programmatic), Escape, or a press outside. |

### `ConfirmPopoverDismissReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Dismissed via the Cancel button, trigger toggle, or Close. |
| `Escape` | `1` | Dismissed by pressing Escape. |
| `PressOutside` | `2` | Dismissed by pressing or focusing outside the popover and its trigger. |

### `ConfirmPopoverFocus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Cancel` | `0` | The cancel button (default): a stray Enter keeps the item. |
| `Confirm` | `1` | The confirm button, for actions that are easy to take back. |

### `ConfirmPopoverPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` |  |
| `Top` | `1` |  |
| `Left` | `2` |  |
| `Right` | `3` |  |

### `ConfirmPopoverTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Destructive` | `0` | Destructive action using Arc Danger color tokens. |
| `Accent` | `1` | Non-destructive affirmative action using Arc Accent / Primary tokens. |
| `Warning` | `2` | Cautionary action using Arc Warning tokens. |
| `Neutral` | `3` | Neutral confirmation using muted surface & foreground tokens. |

## Related

- [Undo toast](/arc/undo-toast): Actionable countdown undo toast bar with vector ring sweep.
- [ToC progress](/arc/toc-progress): Scroll-linked reading progress table-of-contents rail.
- [Window range](/arc/window-range): Sliding time-window range selector with live area chart.

## Source

- `src/AwA.Arc.Special.Surfaces/Overlays/ConfirmPopover.cs`
- NuGet package: `AwAUI.Arc.Special`
