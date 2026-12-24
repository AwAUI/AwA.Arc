---
title: "Confirm morph"
summary: "An in-place destructive confirmation pill that morphs smoothly through idle, confirming (press, hold, or countdown), pending, done with undo, and error with retry."
---

<Demo name="Press, Hold & Countdown" />

## When to use

`ConfirmMorph` is an inline confirmation pill for destructive or high-consequence actions that can be explained in a single short question. Pressing the resting pill expands it smoothly in place into a prompt with Cancel and Confirm (`Press`, `Hold`, or `Countdown` mode), transitions into an `ArcSpinner` while `ConfirmAction` runs, settles on a self-drawing `ArcStrokeDraw` check with an optional Undo button (`UndoAction` / `OnUndo`), or displays an inline error face with Retry if the task fails.

- **Deleting selected files or rows**: ask `"Delete 3 files?"` directly inside the toolbar or card header without interrupting the user's context with a full modal dialog.
- **Removing a workspace member or revoking an API key**: pair `ConfirmMorphMode.Hold` (`1000` ms default) with `ConfirmMorphTone.Danger` so a stray single click cannot remove access accidentally.
- **Discarding an unsaved draft or closing an incident**: use `ConfirmMorphMode.Countdown` (`3` seconds default) so the user gets a visual draining badge and a clear window to click Cancel or press `Escape`.
- **Reversible archive operations**: set `Tone="ConfirmMorphTone.Neutral"` together with `UndoAction` so archiving a project or ticket shows `"Archived"` and an inline `"Undo"` pill for `ResultTimeoutMs` (`5000` ms default).

## When not to use

- **Consequences requiring multi-line explanations or typed confirmation** (such as deleting an entire account or production database): use [Dialog](/arc/dialog).
- **Safe asynchronous submits that need no confirmation prompt**: use [Action button](/arc/action-button), which moves straight from idle to loading and success.
- **Dedicated hold-only gestures that never open a two-button prompt**: use [Hold to confirm](/arc/hold-to-confirm).
- **A list of row commands where Delete is one of several choices**: use [Dropdown menu](/arc/dropdown-menu).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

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
              Prompt="Delete this project?"
              ConfirmLabel="Delete"
              PendingLabel="Deleting"
              DoneLabel="Deleted"
              UndoLabel="Undo"
              ConfirmMode="ConfirmMorphMode.Press"
              Tone="ConfirmMorphTone.Danger"
              ConfirmAction="() => DeleteProjectAsync()"
              UndoAction="() => RestoreProjectAsync()" />
```

### Programmatic C# usage

```csharp
var confirm = new ConfirmMorph
{
    Label = "Remove member",
    Prompt = "Remove member?",
    ConfirmLabel = "Remove",
    ConfirmMode = ConfirmMorphMode.Hold,
    HoldDurationMs = 1000,
    Tone = ConfirmMorphTone.Danger,
    ConfirmAction = () => teamService.RemoveMemberAsync(memberId),
    StateChanged = state => log = $"ConfirmMorph state: {state}",
};
```

## Anatomy and states

### Anatomy

1. **Pill shell (`ArcSpringWidth`)**: expands on `ArcSpring.Morph` and contracts on `ArcSpring.Smooth` as the active face changes, keeping surrounding layout fluid.
2. **Idle trigger (`data-slot="arc-confirm-trigger"`)**: pill button displaying `Icon` (defaults to `ArcIcons.Trash2` when `Tone` is `Danger`) and `Label`.
3. **Confirming face**: displays `Prompt` (defaults to `Label + "?"`), `CancelLabel`, and either a `Press` / `Countdown` confirm button or a `Hold` button whose composite-only fill (`_holdFillRef`) sweeps smoothly from left to right.
4. **Countdown face**: replaces the prompt with `"{ConfirmLabel} in"`, a rolling digit badge (`ArcRollingDigits`), and `CancelLabel`.
5. **Pending face**: displays `ArcSpinner` alongside `PendingLabel` (or `UndoingLabel` while `UndoAction` executes).
6. **Done & Error faces**: `Done` renders a self-drawing `ArcStrokeDraw` check, `DoneLabel`, and an optional Undo pill when `UndoAction` or `OnUndo` is set; `Error` displays `ArcIcons.CircleAlert`, `ErrorLabel`, `RetryLabel`, and `CancelLabel` with a horizontal shake.

### Confirmation modes

| Mode | Interaction | Choose it when |
| --- | --- | --- |
| `Press` (default) | Single click on Confirm (guarded by a `280` ms arming delay after opening). | The question is clear and either cheap to repeat or paired with `UndoAction`. |
| `Hold` | Press and hold Confirm for `HoldDurationMs` (`1000` ms default) until the inverted fill reaches `100%`; releasing early springs back to `0`. | An accidental tap is too easy (removing members, revoking tokens). |
| `Countdown` | Click Confirm to start a `CountdownSeconds` (`3` s default) timer; executes when it reaches `0` or immediately on `Enter`, and cancels on `Cancel` or `Escape`. | The user benefits from a brief grace window to change their mind. |

### Arming delay, timeouts, and programmatic control

- **280 ms arming delay**: clicks within the first `280` ms after opening the `Confirming` face are ignored so a fast double-click cannot confirm before the user reads the prompt.
- **Hover-pausable timeouts**: `ConfirmTimeoutMs` (`6000` ms default) returns an unanswered prompt to `Idle`, and `ResultTimeoutMs` (`5000` ms default) clears `Done` back to `Idle`. Hovering over the pill pauses both timers and resumes them on pointer leave (`<= 0` disables auto-timeout).
- **Controlled vs. uncontrolled**: pass `State` + `StateChanged` for external state ownership, or use `DefaultState` together with programmatic `Ask()` and `Cancel()` methods.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Asymmetric width spring**: `ArcSpringWidth` uses `ArcSpring.Morph` when growing into the prompt and `ArcSpring.Smooth` when shrinking back to rest.
- **Staggered blur swap**: elements within `Confirming` stagger by `35` ms (`0` ms prompt, `35` ms cancel, `70` ms confirm) using `animate-arc-blur-swap`.
- **Composite-only hold sweep**: holding in `ConfirmMorphMode.Hold` updates a `MotionValue`-driven clip rect on `_holdFillRef` via `SetVisualOverride` without re-rendering or restyling; releasing early animates back on `ArcSpring.Smooth`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays all springs and stroke draws, **Reduced** uses short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- When `State` is `Confirming`, the outer pill exposes `role="group"` with `aria-label` set to `Prompt` (or `Label + "?"`).
- In `ConfirmMorphMode.Hold`, the confirm button sets `aria-description="Press and hold"`.
- **Keyboard interactions**:
  - `Tab` / `Shift+Tab` moves between the active face's buttons (`Cancel`, `Confirm`, `Undo`, `Retry`).
  - `Enter` / `Space` activates the focused button; pressing `Enter` during an active `Countdown` commits immediately.
  - `Escape` cancels `Confirming` (including an active countdown), `Done`, or `Error` back to `Idle` and invokes `OnCancel`.

## API reference

Public properties, methods, and callbacks on `ConfirmMorph`:

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `CancelLabel` | `string` | `"Cancel"` | Text for the cancel button across confirming, countdown, and error faces. |
| `ConfirmLabel` | `string` | `"Delete"` | Text for the confirm button (and `"<ConfirmLabel> in"` countdown prefix). |
| `ConfirmMode` | `ConfirmMorphMode` | `ConfirmMorphMode.Press` | Confirmation interaction mode (`Press`, `Hold`, or `Countdown`). |
| `ConfirmTimeoutMs` | `int` | `6000` | Hover-pausable milliseconds before an unanswered `Confirming` prompt resets to `Idle` (`<= 0` disables). |
| `CountdownSeconds` | `int` | `3` | Duration in seconds for `ConfirmMorphMode.Countdown`. |
| `DefaultState` | `ConfirmMorphState` | `ConfirmMorphState.Idle` | Initial state when `State` is uncontrolled. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard activation and dims the pill. |
| `DoneLabel` | `string` | `"Deleted"` | Text displayed alongside the completion check in `Done` state. |
| `ErrorLabel` | `string` | `"Couldn't finish"` | Text displayed beside the alert icon when confirmation or undo fails. |
| `HoldDurationMs` | `int` | `1000` | Milliseconds required to fill the confirm pill in `ConfirmMorphMode.Hold` (minimum `150` ms). |
| `Icon` | `SvgDocument?` | `null` | Optional resting icon; defaults to `ArcIcons.Trash2` when `Tone` is `Danger` and `null` for `Neutral`. |
| `Label` | `string` | `"Delete project"` | Resting pill button label. |
| `PendingLabel` | `string` | `"Deleting"` | Text displayed next to `ArcSpinner` while `ConfirmAction` runs. |
| `Prompt` | `string?` | `null` | Inline question shown in `Confirming` state (defaults to `Label + "?"`). |
| `ResultTimeoutMs` | `int` | `5000` | Hover-pausable milliseconds before `Done` resets to `Idle` (`<= 0` disables). |
| `RetryLabel` | `string` | `"Retry"` | Text for the retry button in `Error` state. |
| `State` | `ConfirmMorphState?` | `null` | Controlled state override; pair with `StateChanged`. |
| `Tone` | `ConfirmMorphTone` | `ConfirmMorphTone.Danger` | Semantic palette (`Danger` or `Neutral`) for idle, confirming, and countdown faces. |
| `UndoLabel` | `string` | `"Undo"` | Text for the undo button shown in `Done` state when `UndoAction` or `OnUndo` is set. |
| `UndoingLabel` | `string` | `"Restoring"` | Text displayed next to `ArcSpinner` while `UndoAction` executes. |
| `ConfirmAction` | `Func<Task>?` | `null` | Async confirmation task moving `Confirming` → `Pending` → `Done` / `Error`. |
| `OnCancel` | `Action?` | `null` | Invoked when `Cancel()` is triggered by button click or `Escape`. |
| `OnConfirm` | `Action?` | `null` | Synchronous confirmation callback used when `ConfirmAction` is `null`. |
| `OnUndo` | `Action?` | `null` | Synchronous undo callback used when `UndoAction` is `null`. |
| `StateChanged` | `Action<ConfirmMorphState>?` | `null` | Invoked whenever the pill's state changes. |
| `UndoAction` | `Func<Task>?` | `null` | Optional async undo task displayed on the `Done` face. |
| `Ask()` | `void` | `—` | Programmatically opens the `Confirming` face from `Idle` when enabled. |
| `Cancel()` | `void` | `—` | Programmatically cancels confirming/countdown/result back to `Idle`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the pill root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ConfirmMorphMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Press` | `0` | Single click on Confirm (enforces a `280` ms arming delay after opening). |
| `Hold` | `1` | Press and hold Confirm until its edge-inverted fill sweeps to `100%`. |
| `Countdown` | `2` | Press Confirm to launch a cancellable per-second countdown before execution. |

### `ConfirmMorphState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Resting trigger pill displaying `Label` and optional `Icon`. |
| `Confirming` | `1` | Expanded prompt face (or active countdown face) awaiting user confirmation or cancellation. |
| `Pending` | `2` | Async `ConfirmAction` or `UndoAction` executing alongside `ArcSpinner`. |
| `Done` | `3` | Completed state with self-drawing `ArcStrokeDraw` check and optional Undo button. |
| `Error` | `4` | Failure state with `ErrorLabel`, `Retry`, and `Cancel` triggers. |

### `ConfirmMorphTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Danger` | `0` | Destructive danger palette with default `Trash2` icon and red confirm/countdown accents. |
| `Neutral` | `1` | Neutral foreground/surface palette suited to reversible actions such as Archiving. |

## Related

- [Dialog](/arc/dialog): Modal confirmation when consequences require multi-line explanation or typed input.
- [Hold to confirm](/arc/hold-to-confirm): Dedicated press-and-hold gesture trigger with no intermediate question face.
- [Action button](/arc/action-button): Safe async submit button that skips confirmation and resets after completion.
- [Action swap](/arc/action-swap): Multi-state morphing pill for persistent toggles.
- [Dropdown menu](/arc/dropdown-menu): Overflow action list when Delete sits alongside multiple peer commands.

## Source

- `src/AwA.Arc.Primitives/Buttons/ConfirmMorph.cs`
- NuGet package: `AwAUI.Arc`
