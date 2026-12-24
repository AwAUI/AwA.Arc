---
title: "Undo toast"
summary: "An actionable toast for reversible operations featuring a 28 px countdown ring, hover/focus pause, Ctrl/Cmd+Z shortcut, swipe-to-dismiss physics, and a Restored confirmation morph."
---

<Demo name="UndoToast" />

## When to use

`UndoToast` lets an operation take effect immediately while holding the door open to revert it for a few seconds. It displays what just happened in the past tense (`"Conversation archived"`), a 28 px vector ring counting down whole seconds, an **Undo** action, and a dismiss button. The countdown automatically pauses—and dims the ring—whenever the pointer rests on the toast or keyboard focus moves inside it, then resumes right where it stopped. Global `Ctrl+Z` / `Cmd+Z` triggers undo while open (unless a text input holds focus), and horizontal or downward swipes dismiss with rubber-band physics.

- **Archiving, moving, or marking messages**: remove the row immediately and restore it cleanly on Undo.
- **Removing an item from a board, playlist, or cart**: zero friction for the common case, zero anxiety if someone misclicks.
- **Cheap-to-revert bulk updates**: `"12 messages marked as read"` or `"3 files moved to Archive"`.

## When not to use

- **Irreversible or destructive actions** such as permanent deletion or sending an email: ask before acting with [Confirm popover](/arc/confirm-popover) or [Dialog](/arc/dialog).
- **Plain informational confirmations with nothing to revert**: use [Toast](/arc/toast) or [Toast card](/arc/toast-card).
- **Multiple simultaneous notifications**: `UndoToast` represents the latest reversible action (replacing any earlier open toast as `Replaced`); use [Toast](/arc/toast) for stacked notifications.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special

<UndoToast DefaultOpen="false"
           Duration="@TimeSpan.FromSeconds(5)"
           IsCountdownVisible="true"
           IsShortcutEnabled="true"
           ShowUndoConfirmation="true"
           OnReady="@HandleToastReady"
           OnUndo="@RestoreArchivedThread" />
```

### Programmatic C# usage with `ShowAsync`

```csharp
using AwA.Arc.Special;

UndoToast? toast = null;

var view = new UndoToast
{
    DefaultOpen = false,
    Duration = TimeSpan.FromSeconds(5),
    OnReady = instance => toast = instance,
};

async Task ArchiveThreadAsync(ThreadItem thread, int index)
{
    inbox.RemoveAt(index);
    if (toast is not null && await toast.ShowAsync("Conversation archived"))
    {
        inbox.Insert(index, thread);
        return;
    }

    await apiClient.ArchiveAsync(thread.Id);
}
```

### Countdown, replacement, and confirmation morph

- **Duration & pause**: `Duration` defaults to 5 s (`IsCountdownVisible="false"` hides the 28 px ring while keeping the timer active; `ShowProgressBar="true"` adds a subtle bottom hairline synced to remaining time). Time spent hovering, focusing inside, or dragging does not count down.
- **In-place replacement**: calling `Show(...)` or `ShowAsync(...)` while already open keeps the toast surface anchored in place, closes the previous pending operation as `UndoToastCloseReason.Replaced` (letting it stand), and restarts the message and ring.
- **Undo confirmation**: when `ShowUndoConfirmation="true"` (default), clicking Undo or pressing `Ctrl/Cmd+Z` briefly morphs the Undo button into a checkmark + `"Restored"` label before exiting.

## Anatomy and states

1. **Countdown ring** (`IsCountdownVisible`): 28 px vector ring drawn on `DrawingSurface` emptying clockwise around centered tabular whole seconds.
2. **Message** (`Message`): past-tense summary wrapping up to two lines with ellipsis overflow (`280–416 px` width).
3. **Undo button** (`UndoText`): accent ghost button with undo glyph that morphs to `"Restored"` on confirmation.
4. **Dismiss button**: 28 px circular `X` button that closes immediately with `UndoToastCloseReason.Dismissed`.

### Closing reasons (`UndoToastCloseReason`)

| Reason | Trigger | Outcome |
| --- | --- | --- |
| `Undone` | Undo button, `Ctrl+Z` / `Cmd+Z`, or `Undo()` | Revert the action (`ShowAsync` returns `true`) |
| `TimedOut` | Countdown reaches zero | Action stands (`ShowAsync` returns `false`) |
| `Dismissed` | Close button, `Escape`, swipe-to-dismiss, `Dismiss()`, or `IsOpen = false` | Action stands (`ShowAsync` returns `false`) |
| `Replaced` | Calling `Show()` / `ShowAsync()` while already open | Earlier action stands (`ShowAsync` returns `false`) |
| `Programmatic` | Calling `Close()` | Closed programmatically |

### Content guidelines

Write `Message` in past tense with the object first (`"Conversation archived"`, `"3 files moved to Archive"`), and keep `UndoText` concise (`"Undo"`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Entrance & exit**: rises 16 px from 96% scale with subtle deblur on a spring and fades in over 240 ms; exits downward 8 px to 97% scale over 180 ms. Mid-exit `Show()` calls smoothly reverse from the current pose.
- **Pause & swipe**: pausing dims the countdown ring from full to 50% opacity over 160 ms; `IsSwipeToDismissEnabled` adds horizontal/downward drag tracking with rubber-band resistance and velocity throw-out.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevel`): **Full** runs springs, blur, swipe physics, and confirmation morph; **Reduced** crossfades over 120 ms without travel/scale; **Off** snaps immediately while still running the countdown timer. Zero per-frame DOM rebuilds occur.

## Accessibility and keyboard

- The surface uses `role="status"`, `aria-live="polite"`, `aria-label` set to `Message`, and `aria-description` announcing the platform undo shortcut (`"Press Ctrl+Z to undo"` or `"Press ⌘Z to undo"`).
- The Undo button is labeled with `"Undo: {Message}"` and the dismiss button with `"Dismiss"`; the decorative countdown ring uses `aria-hidden="true"` so seconds are not read aloud every tick.
- Countdown automatically pauses while focus resides inside the toast so keyboard users are never timed out mid-navigation.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the toast surface, Undo button, and Dismiss button |
| `Enter` / `Space` | Activates Undo or Dismiss (when focused on the button) |
| `Escape` (focus inside toast) | Dismisses the toast (`UndoToastCloseReason.Dismissed`) |
| `Ctrl+Z` / `Cmd+Z` (global while open) | Undoes the action unless a text input currently holds focus |

## API reference

Public properties and callbacks on `UndoToast`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | Automatically ticks the countdown while shown. |
| `DefaultOpen` | `bool` | `true` | Initial open state when `IsOpen` is `null`; set `false` when driving via `Show()` / `ShowAsync()`. |
| `Duration` | `TimeSpan` | `5s` | Window during which the action can be undone (pauses while hovered, focused, or dragged). |
| `IsCountdownVisible` | `bool` | `true` | Shows the 28 px vector countdown ring with centered whole seconds. |
| `IsOpen` | `bool?` | `null` | Controlled visibility override; leave `null` for uncontrolled or `ShowAsync()` usage. |
| `IsShortcutEnabled` | `bool` | `true` | Enables global `Ctrl+Z` / `Cmd+Z` undo while open (ignoring focused text inputs). |
| `IsSwipeToDismissEnabled` | `bool` | `true` | Enables horizontal/downward swipe-to-dismiss with rubber-band physics. |
| `Labels` | `UndoToastLabels` | `UndoToastLabels` | Localized accessible names and confirmation text. |
| `MaxToastWidth` | `double` | `416` | Maximum toast width in logical pixels. |
| `Message` | `string` | `"Conversation archived"` | Default past-tense message describing what just happened. |
| `MinToastWidth` | `double` | `280` | Minimum toast width in logical pixels. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `ReopenText` | `string` | `"Trigger toast"` | Label for the optional reopen pill when `ShowReopenTrigger` is `true`. |
| `ShowProgressBar` | `bool` | `false` | Draws a subtle bottom progress hairline synced to the countdown. |
| `ShowReopenTrigger` | `bool` | `false` | Renders a compact reopen pill when closed instead of collapsing to zero footprint. |
| `ShowUndoConfirmation` | `bool` | `true` | Plays a checkmark + `"Restored"` confirmation morph before exiting on Undo. |
| `UndoCommand` | `ICommand?` | `null` | Optional `ICommand` executed when undone. |
| `UndoCommandParameter` | `object?` | `null` | Optional parameter passed to `UndoCommand`. |
| `UndoText` | `string` | `"Undo"` | Label for the undo action button. |
| `OnClosed` | `Action<UndoToastCloseReason>?` | `null` | Invoked when closed with the close reason. |
| `OnClosedDetailed` | `Action<UndoToastClosedEventArgs>?` | `null` | Invoked when closed with full `UndoToastClosedEventArgs` (`Reason` + `Message`). |
| `OnReady` | `Action<UndoToast>?` | `null` | Invoked once mounted so callers can invoke `Show()`, `ShowAsync()`, `Undo()`, `Dismiss()`, or `Close()`. |
| `OnUndo` | `Action?` | `null` | Invoked when the action is undone. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `DisplaySeconds` | `int` | `read-only` | Whole seconds remaining shown inside the countdown ring. |
| `IsPaused` | `bool` | `read-only` | `true` while paused by pointer hover, focus within, or swipe drag. |
| `IsShowing` | `bool` | `read-only` | `true` while actively showing an undoable action. |
| `Progress` | `double` | `read-only` | Elapsed linear countdown progress in `[0, 1]`. |
| `Remaining` | `TimeSpan` | `read-only` | Remaining undo time (`TimeSpan.Zero` when closed). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring entrance/exit, blur transitions, swipe physics, and confirmation morph. |
| `Reduced` | `1` | Short opacity crossfade without spatial slide/scale or swipe throw. |
| `Off` | `2` | Instant show/hide without transitions; countdown timer continues to run. |

### `UndoToastCloseReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `TimedOut` | `0` | The countdown ran out; the action stands (`Timeout` is an alias for `0`). |
| `Timeout` | `0` | Backwards-compatible alias for `TimedOut`. |
| `Undone` | `1` | Triggered by Undo button, `Ctrl/Cmd+Z` shortcut, or `Undo()`; revert the action. |
| `Dismissed` | `2` | Closed via dismiss button, `Escape`, swipe-to-dismiss, `Dismiss()`, or `IsOpen = false`; action stands. |
| `Replaced` | `3` | Replaced in place by a newer `Show()` / `ShowAsync()` call; earlier action stands. |
| `Programmatic` | `4` | Closed programmatically via `Close()`. |

### `UndoToastClosedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reason` | `UndoToastCloseReason` | `—` | Why the toast closed; only `Undone` indicates the action should be reverted. |
| `Message` | `string?` | `null` | Message of the action the toast was displaying. |
| `IsUndone` | `bool` | `computed` | `true` when `Reason == UndoToastCloseReason.Undone`. |
| `ReasonName` | `string` | `computed` | Canonical reason name (`"TimedOut"`, `"Undone"`, `"Dismissed"`, `"Replaced"`, `"Programmatic"`). |

### `UndoToastLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dismiss` | `string` | `"Dismiss"` | Accessible name of the dismiss button. |
| `UndoName` | `Func<string, string, string>` | `"Undo: {1}"` | Accessible name formatter for the undo button combining button label and message. |
| `ShortcutHint` | `Func<string, string>` | `"Press {0} to undo"` | Accessible shortcut description announced on the toast surface. |
| `Restored` | `string` | `"Restored"` | Confirmation label shown briefly during the undo confirmation morph. |

## Related

- [Confirm popover](/arc/confirm-popover): Compact anchored confirmation for irreversible destructive actions.
- [Toast](/arc/toast): Lightweight notification without an undo countdown.
- [Toast card](/arc/toast-card): Rich structured notification card.

## Source

- `src/AwA.Arc.Special.Surfaces/Messages/UndoToast.cs`
- NuGet package: `AwAUI.Arc.Special`
