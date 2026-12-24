---
title: "Confirm morph"
summary: "In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts."
---

<Demo name="Press, Hold & Countdown" />

## When to use

`ConfirmMorph` — In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.

- Use when you need in-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- **Form and dialog commits**: pair a primary action with a secondary cancel action at a consistent height so the footer reads cleanly.
- **Toolbar and row commands**: trigger quick operations inside tables, cards, and headers with compact `Small` sizing and clear labels.
- **Short asynchronous work**: keep user focus anchored while feedback transitions in place without shifting surrounding layout.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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

<ConfirmMorph Label="Delete project"
              Prompt="Delete project?"
              ConfirmMode="ConfirmMorphMode.Press" />
```

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Stateful lifecycle** (`State` / `DefaultState`): transitions cleanly through its typed state enum.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc in-place confirmation pill: morphs smoothly in width (Morph growing, Smooth shrinking) through Idle → Confirming (Press / Hold / Countdown) → Pending → Done (with optional Undo) or Error (with Retry), featuring a 280ms arming delay, hover-pausable timeouts, staggered blur-swap faces, and P15 ArcStrokeDraw completion check.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-description`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- **Responsive**: Arc in-place confirmation pill: morphs smoothly in width (Morph growing, Smooth shrinking) through Idle → Confirming (Press / Hold / Countdown) → Pending → Done (with optional Undo) or Error (with Retry), featuring a 280ms arming delay, hover-pausable timeouts, staggered blur-swap faces, and P15 ArcStrokeDraw completion check.

## API reference

Public properties and callbacks on `ConfirmMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CancelLabel` | `string` | `"Cancel"` | Text used for the cancel label. |
| `ConfirmLabel` | `string` | `"Delete"` | Text used for the confirm label. |
| `ConfirmMode` | `ConfirmMorphMode` | `Press` | Confirmation mode: Press, Hold, or Countdown. |
| `ConfirmTimeoutMs` | `int` | `6000` | Controls the confirm timeout ms setting. |
| `CountdownSeconds` | `int` | `3` | Controls the countdown seconds setting. |
| `DefaultState` | `ConfirmMorphState` | `ConfirmMorphState.Idle` | Selects the default state mode or option. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `DoneLabel` | `string` | `"Deleted"` | Text used for the done label. |
| `ErrorLabel` | `string` | `"Couldn't finish"` | Text used for the error label. |
| `HoldDurationMs` | `int` | `1000` | Controls the hold duration ms setting. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `Label` | `string` | `"Delete project"` | Resting trigger label. |
| `PendingLabel` | `string` | `"Deleting"` | Text used for the pending label. |
| `Prompt` | `string?` | `null` | Inline question shown in Confirming state; defaults to Label + '?'. |
| `ResultTimeoutMs` | `int` | `5000` | Controls the result timeout ms setting. |
| `RetryLabel` | `string` | `"Retry"` | Text used for the retry label. |
| `State` | `ConfirmMorphState?` | `null` | Controls the state setting. |
| `Tone` | `ConfirmMorphTone` | `Danger` | Danger or Neutral tone for the confirmation button. |
| `UndoLabel` | `string` | `"Undo"` | Text used for the undo label. |
| `UndoingLabel` | `string` | `"Restoring"` | Text used for the undoing label. |
| `ConfirmAction` | `Func<Task>?` | `null` | Async action showing Pending spinner before Done/Error. |
| `OnCancel` | `Action?` | `null` | Invoked when the cancel event occurs; inspect the delegate signature for its event payload. |
| `OnConfirm` | `Action?` | `null` | Invoked when the confirm event occurs; inspect the delegate signature for its event payload. |
| `OnUndo` | `Action?` | `null` | Invoked when the undo event occurs; inspect the delegate signature for its event payload. |
| `StateChanged` | `Action<ConfirmMorphState>?` | `null` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `UndoAction` | `Func<Task>?` | `null` | Optional async Undo action displayed on Done face. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ConfirmMorphMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Press` | `0` | Single click on Confirm (after 280ms arming delay). |
| `Hold` | `1` | Press and hold Confirm until its edge-inverted fill sweeps to 100%. |
| `Countdown` | `2` | Press Confirm to start a short cancellable countdown. |

### `ConfirmMorphState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `Confirming` | `1` |  |
| `Pending` | `2` |  |
| `Done` | `3` |  |
| `Error` | `4` |  |

### `ConfirmMorphTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Danger` | `0` |  |
| `Neutral` | `1` |  |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](/arc/button-group): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source

- `src/AwA.Arc.Primitives/Buttons/ConfirmMorph.cs`
- NuGet package: `AwAUI.Arc`
