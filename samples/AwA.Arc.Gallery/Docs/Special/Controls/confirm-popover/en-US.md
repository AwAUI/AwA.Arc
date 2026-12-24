---
title: "Confirm popover"
summary: "A compact anchored confirmation popover next to the trigger button, with Cancel-first focus, Escape dismissal, async work spinner, and retry shake."
---

<Demo name="ConfirmPopover" />

## When to use

`ConfirmPopover` asks one concise confirmation question directly beside the button that triggered it—such as `"Delete this project?"` anchored to a row's delete button with **Cancel** and **Delete**. It keeps the surrounding workspace in view, requires a deliberate second press, and places initial keyboard focus on **Cancel** (`ConfirmPopoverFocus.Cancel`) so an accidental `Enter` causes no harm. `Escape` or pressing outside cancels cleanly and restores focus to the trigger. When confirmation triggers asynchronous work, `ConfirmHandler` cross-fades the confirm button to a 60 fps spinner while disabling Cancel, and shakes on failure so the user can retry.

- **Deleting a single item in a list or table row**: a comment, saved view, file, or API key.
- **Discarding unsaved changes**: confirming a draft's own Discard action in place.
- **Irreversible or sensitive toggles**: revoking access, ending a session, or publishing to readers (with `IsDestructive="false"` or `Tone="ConfirmPopoverTone.Accent"`).

## When not to use

- **The action can be safely reverted**: apply it immediately and offer [Undo toast](/arc/undo-toast) instead of interrupting every user with a confirmation step.
- **The decision needs more than a short sentence or multi-choice input**: use [Dialog](/arc/dialog).
- **Bulk deletion of many records**: use [Dialog](/arc/dialog) so the count and impact are unmistakable.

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

<ConfirmPopover Title="Delete these notes?"
                Message="All annotations and version history will be removed."
                ConfirmText="Delete"
                CancelText="Cancel"
                Placement="ConfirmPopoverPlacement.Bottom"
                Alignment="ConfirmPopoverAlignment.Center"
                OnConfirm="@HandleDelete">
    <Trigger>
        <Button Variant="ButtonVariant.Ghost">Delete</Button>
    </Trigger>
</ConfirmPopover>
```

### Programmatic C# usage and async handler

```csharp
using AwA.Arc.Special;

var confirm = new ConfirmPopover
{
    TriggerText = "Revoke key",
    Title = "Revoke this API key?",
    Message = "Requests using this key will fail immediately.",
    ConfirmText = "Revoke",
    Tone = ConfirmPopoverTone.Destructive,
    InitialFocus = ConfirmPopoverFocus.Cancel,
    ConfirmHandler = async () =>
    {
        var ok = await apiClient.RevokeKeyAsync(keyId);
        return ok;
    },
    OnCancelled = e => logger.Info($"Dismissed via {e.Reason}"),
};
```

### Tones, typed confirmation, and imperative `ConfirmAsync()`

- **Semantic tones**: `IsDestructive="true"` (default) uses Danger tokens for the mark and confirm button; set `IsDestructive="false"` or specify `Tone` (`Destructive`, `Accent`, `Warning`, `Neutral`) for publish, warning, or neutral confirmations. Pass `Icon="null"` to hide the 32 px circular mark.
- **Typed confirmation phrase**: set `RequireConfirmationText` (and optional `ConfirmationPlaceholder`) to require typing a matching phrase before confirming; attempting to confirm without a match shakes the popover and focuses the input.
- **Awaitable flow**: capture the component via `OnReady` and call `await confirm.ConfirmAsync()` from a command or click handler—it opens the popover and resolves to `true` if confirmed or `false` if cancelled.

## Anatomy and states

1. **Trigger** (`Trigger` or built-in `TriggerText` button): stays anchored in place and exposes `aria-expanded` and `aria-haspopup`.
2. **Surface & directional caret**: unified `DrawingSurface` floating panel (`SurfaceRaised`, 1 px `Border`, `ShadowFloating`) with an integrated caret pointing toward the trigger (`ShowArrow="true"`).
3. **Mark** (`Icon`): 32 px tinted circle with a 16 px glyph (defaults to `ArcIcons.TriangleAlert`), crossfading to a checkmark on confirmation.
4. **Question & consequence** (`Title` and `Message`): medium-weight heading over secondary copy, wrapping cleanly within 272 px.
5. **Action row**: **Cancel** (`CancelText`) and **Confirm** (`ConfirmText`, crossfading to a 60 fps spinner while `IsBusy` is `true`).

### Placement and viewport flipping

`Placement` (`Bottom`, `Top`, `Left`, `Right`) and `Alignment` (`Start`, `Center`, `End`) position the popover `Offset` px (default 6 px) from the trigger. Whenever space is tight near a viewport edge, the surface flips automatically to the opposite side and clamps its caret within bounds (`ActualPlacement`).

### Content guidelines

Ask about the specific object and repeat the verb on the confirm button (`Title="Delete these notes?"`, `ConfirmText="Delete"`, `Message="They are removed for everyone."`) rather than vague `"Are you sure?"` / `"OK"` labels.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-sm`, `--arc-control-sm`, `--arc-danger-disabled`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Popover entrance & exit**: enters from 5 px toward its trigger at 97% scale on a 580 ms spring with 160 ms fade (`transform-origin` aligned to the caret) and exits over 160 ms at half travel and 98% scale, preserving mid-flight reversal.
- **Busy spinner & error shake**: while `ConfirmHandler` runs, the confirm label cross-fades to a 60 fps `DrawingSurface` spinner; returning `false` or throwing triggers a horizontal retry shake (`ShakeX`) and keeps the popover open.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** plays spring travel, scale, spinner, and error shake; **Reduced** fades over 120 ms without spatial travel or scale; **Off** opens and closes immediately. Zero per-frame DOM rebuilds occur.

## Accessibility and keyboard

- Opens with focus trapped inside the popover on `InitialFocus` (`Cancel` by default, or `Confirm`); the panel sets `aria-labelledby` to `Title`, `aria-describedby` to `Message`, and `aria-busy` on the confirm button while `ConfirmHandler` executes.
- Closing via `Escape` or action restores focus to the trigger with a visible focus ring when keyboard-initiated; outside-click dismissal leaves focus cleanly without a ring.

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on trigger) | Opens the confirmation popover |
| `Tab` / `Shift+Tab` | Cycles focus inside the popover (confirmation input, Cancel, Confirm) |
| `ArrowLeft` / `ArrowRight` | Switches focus between Cancel and Confirm buttons |
| `Enter` / `Space` | Activates the focused button |
| `Escape` | Cancels (`ConfirmPopoverDismissReason.Escape`) and restores trigger focus |

## API reference

Public properties and callbacks on `ConfirmPopover`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Alignment` | `ConfirmPopoverAlignment` | `ConfirmPopoverAlignment.Center` | Alignment along the trigger edge (`Start`, `Center`, `End`). |
| `CancelText` | `string` | `"Cancel"` | Cancel button label. |
| `Command` | `ICommand?` | `null` | Optional `ICommand` executed after confirmation succeeds. |
| `CommandParameter` | `object?` | `null` | Optional parameter passed to `Command`. |
| `ConfirmText` | `string` | `"Delete"` | Confirm action verb label (e.g., `"Delete"`, `"Publish"`, `"Revoke"`). |
| `ConfirmationPlaceholder` | `string?` | `null` | Optional placeholder for the typed confirmation input. |
| `Icon` | `SvgDocument?` | `ArcIcons.TriangleAlert` | Mark glyph beside the question; set `null` to hide the mark. |
| `InitialFocus` | `ConfirmPopoverFocus` | `ConfirmPopoverFocus.Cancel` | Button focused when the popover opens. |
| `IsDestructive` | `bool` | `true` | Uses Danger tokens when `true`, or Accent tokens when `false` (unless `Tone` is set). |
| `IsOpen` | `bool?` | `null` | Controlled open state; `null` lets the popover manage its own open state. |
| `Message` | `string?` | `"All environments, deployments, and logs will be permanently removed."` | Optional consequence detail; `null` or empty hides it. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `Offset` | `double` | `6` | Gap between trigger edge and popover/caret tip in logical pixels. |
| `Placement` | `ConfirmPopoverPlacement` | `ConfirmPopoverPlacement.Bottom` | Preferred trigger side (flips automatically near viewport edges). |
| `RequireConfirmationText` | `string?` | `null` | Optional confirmation phrase users must type before Confirm succeeds. |
| `ShowArrow` | `bool` | `true` | Whether to draw the directional pointer caret facing the trigger. |
| `Title` | `string` | `"Delete this project?"` | Short, specific confirmation question. |
| `Tone` | `ConfirmPopoverTone?` | `null` | Explicit semantic tone overriding `IsDestructive`. |
| `TriggerText` | `string` | `"Delete project"` | Label for the built-in trigger button when `Trigger` is not supplied. |
| `ZOrder` | `int` | `60` | Portal Z-order override. |
| `Trigger` | `Node?` | `null` | Custom trigger element anchored to the popover. |
| `ConfirmHandler` | `Func<Task<bool>>?` | `null` | Optional async work run on confirm; `true` closes as confirmed, `false` or exception shakes and keeps open. |
| `OnCancel` | `Action?` | `null` | Invoked when cancelled or dismissed. |
| `OnCancelled` | `Action<ConfirmPopoverCancelledEventArgs>?` | `null` | Detailed cancel callback carrying `ConfirmPopoverDismissReason`. |
| `OnConfirm` | `Action?` | `null` | Invoked when confirmation succeeds. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Invoked when open state changes. |
| `OnReady` | `Action<ConfirmPopover>?` | `null` | Invoked once mounted for calling `Open()`, `Close()`, `Cancel()`, `Confirm()`, or `ConfirmAsync()`. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualPlacement` | `ConfirmPopoverPlacement` | `read-only` | Resolved placement side after viewport collision flipping. |
| `IsBusy` | `bool` | `read-only` | `true` while `ConfirmHandler` is running. |
| `IsOpenState` | `bool` | `read-only` | Current logical open state. |
| `LastResult` | `string?` | `read-only` | Last outcome (`"Confirmed"`, `"Cancelled"`, or `null`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 580 ms popover spring travel/scale, spinner crossfade, and error shake. |
| `Reduced` | `1` | Short fade-only open/close without spatial travel or scale. |
| `Off` | `2` | All motion disabled; opens and closes immediately. |

### `ConfirmPopoverAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Aligns the popover edge with the start (left or top) of the trigger. |
| `Center` | `1` | Centers the popover along the trigger edge. |
| `End` | `2` | Aligns the popover edge with the end (right or bottom) of the trigger. |

### `ConfirmPopoverCancelledEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reason` | `ConfirmPopoverDismissReason` | `—` | How the popover closed without confirming (`Programmatic`, `Escape`, or `PressOutside`). |

### `ConfirmPopoverDismissReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Dismissed via Cancel button, trigger toggle, or `Close()` / `Cancel()`. |
| `Escape` | `1` | Dismissed by pressing `Escape`. |
| `PressOutside` | `2` | Dismissed by pressing or focusing outside the popover and trigger. |

### `ConfirmPopoverFocus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Cancel` | `0` | Focuses Cancel on open (default) so an accidental `Enter` preserves the item. |
| `Confirm` | `1` | Focuses Confirm on open for low-risk or easily reversible confirmations. |

### `ConfirmPopoverPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` | Places the popover below the trigger (flips to `Top` if clipped). |
| `Top` | `1` | Places the popover above the trigger (flips to `Bottom` if clipped). |
| `Left` | `2` | Places the popover to the left of the trigger (flips to `Right` if clipped). |
| `Right` | `3` | Places the popover to the right of the trigger (flips to `Left` if clipped). |

### `ConfirmPopoverTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Destructive` | `0` | Destructive action using Arc Danger color tokens. |
| `Accent` | `1` | Non-destructive affirmative action using Arc Accent tokens. |
| `Warning` | `2` | Cautionary action using Arc Warning tokens. |
| `Neutral` | `3` | Neutral confirmation using muted surface and foreground tokens. |

## Related

- [Undo toast](/arc/undo-toast): Actionable countdown undo toast bar with vector ring sweep.
- [Dialog](/arc/dialog): Modal dialog for multi-choice or high-impact confirmations.
- [Popover](/arc/popover): General-purpose anchored overlay panel.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive button without a separate popover.

## Source

- `src/AwA.Arc.Special.Surfaces/Overlays/ConfirmPopover.cs`
- NuGet package: `AwAUI.Arc.Special`
