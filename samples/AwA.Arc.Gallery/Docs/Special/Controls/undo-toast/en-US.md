---
title: "Undo toast"
summary: "Actionable countdown undo toast bar with vector ring sweep."
---

<Demo name="UndoToast" />

## When to use

`UndoToast` — Actionable countdown undo toast bar with vector ring sweep.

- Use when you need actionable countdown undo toast bar with vector ring sweep.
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

`UndoToast` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur), swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur), swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance.
- **ARIA attributes**: `aria-description`, `aria-hidden`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur), swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance.
- **Performance**: Rendered via DrawingSurface + imperative SetStyleOverrides with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `UndoToast`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | Whether the countdown ticks automatically while shown (default true). |
| `DefaultOpen` | `bool` | `true` | Initial open state when IsOpen is null (default true for immediate standalone preview; set false when driving via ShowAsync). |
| `Duration` | `TimeSpan` | `TimeSpan` | How long the action can be undone (5 seconds by default); time under the pointer or with focus inside does not count. |
| `IsCountdownVisible` | `bool` | `true` | Whether the 28px countdown ring with centered seconds is shown (default true). |
| `IsOpen` | `bool?` | `null` | Controlled visibility override. Leave null for uncontrolled / imperative Show(string, TimeSpan?) usage. |
| `IsShortcutEnabled` | `bool` | `true` | Whether Ctrl+Z / Cmd+Z undoes the action while the toast is open, unless a text input has focus (default true). |
| `IsSwipeToDismissEnabled` | `bool` | `true` | Whether horizontal/downward swipe-to-dismiss with rubber-band physics is enabled (default true). |
| `Labels` | `UndoToastLabels` | `UndoToastLabels` | Label and localization strings consumed by the component. |
| `MaxToastWidth` | `double` | `416` | Maximum toast width in logical pixels (official token: 416px). |
| `Message` | `string` | `"Conversation archived"` | The message of the action the toast was showing. |
| `MinToastWidth` | `double` | `280` | Minimum toast width in logical pixels (official token: 280px). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to theme ArcThemeManager motion level). |
| `ReopenText` | `string` | `"Trigger toast"` | Label for the optional reopen trigger button when ShowReopenTrigger is true. |
| `ShowProgressBar` | `bool` | `false` | Whether to draw an additional subtle bottom progress hairline synced to the countdown (default false). |
| `ShowReopenTrigger` | `bool` | `false` | Whether to render a compact reopen trigger pill when the toast is closed (default false: collapses cleanly to zero footprint). |
| `ShowUndoConfirmation` | `bool` | `true` | Whether clicking Undo plays a brief checkmark + "Restored" confirmation morph before exiting (default true). |
| `UndoCommand` | `ICommand?` | `null` | Optional command executed when the action is undone. |
| `UndoCommandParameter` | `object?` | `null` | Optional parameter passed to UndoCommand. |
| `UndoText` | `string` | `"Undo"` | The undo button's label. |
| `OnClosed` | `Action<UndoToastCloseReason>?` | `null` | Raised when the toast closes with the close reason. |
| `OnClosedDetailed` | `Action<UndoToastClosedEventArgs>?` | `null` | Raised when the toast closes with full UndoToastClosedEventArgs (reason + message). |
| `OnReady` | `Action<UndoToast>?` | `null` | Invoked when the component mounts so callers can hold a reference for Show(string, TimeSpan?) and ShowAsync. |
| `OnUndo` | `Action?` | `null` | Raised when the action is undone. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer toast container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `DisplaySeconds` | `int` | `not extracted` | Read-only display seconds state exposed by the component. |
| `IsPaused` | `bool` | `not extracted` | Read-only is paused state exposed by the component. |
| `IsShowing` | `bool` | `not extracted` | Read-only is showing state exposed by the component. |
| `Progress` | `double` | `not extracted` | Read-only progress state exposed by the component. |
| `Remaining` | `TimeSpan` | `not extracted` | Read-only remaining state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `UndoToastCloseReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `TimedOut` | `0` | The countdown ran out: the action stands. |
| `Timeout` | `0` | Backwards-compatible alias for TimedOut. |
| `Undone` | `1` | The Undo button, the undo shortcut or Undo: the action is to be reverted. |
| `Dismissed` | `2` | The dismiss button, Escape, swipe-to-dismiss, or Dismiss: the action stands. |
| `Replaced` | `3` | A newer action was shown in the same toast: the earlier one stands. |
| `Programmatic` | `4` | Closed programmatically. |

### `UndoToastClosedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reason` | `UndoToastCloseReason` | `—` | How the toast closed; only Undone asks for the action to be reverted. |
| `Message` | `string?` | `—` | The message of the action the toast was showing. |
| `IsUndone` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ReasonName` | `string` | `—` | Text data supplied by the consuming application. |

### `UndoToastLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dismiss` | `string` | `—` | The dismiss button's accessible name. |
| `UndoName` | `Func<string, string, string>` | `—` | The undo button's accessible name, from its label and the message: "Undo: Conversation archived". |
| `ShortcutHint` | `Func<string, string>` | `—` | The toast's shortcut help text: "Press Ctrl+Z to undo" or "Press ⌘Z to undo". |
| `Restored` | `string` | `—` | Confirmation label shown briefly when the action is undone and confirmation morph is enabled. |

## Related

- [ToC progress](/arc/toc-progress): Scroll-linked reading progress table-of-contents rail.
- [Confirm popover](/arc/confirm-popover): Compact anchored destructive confirmation popover.
- [Window range](/arc/window-range): Sliding time-window range selector with live area chart.

## Source

- `src/AwA.Arc.Special.Surfaces/Messages/UndoToast.cs`
- NuGet package: `AwAUI.Arc.Special`
