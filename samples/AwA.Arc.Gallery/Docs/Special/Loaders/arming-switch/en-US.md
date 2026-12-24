---
title: "Arming switch"
summary: "Guarded two-step safety arming switch for critical actions: lift the translucent cover, throw the chrome toggle until it snaps over centre and the lamp lights, then hold the lamp to run the action."
---

<Demo name="ArmingSwitch" />

## When to use

`ArmingSwitch` turns one dangerous action into a deliberate tactile ritual. A brushed aluminium plate projected in 3D perspective carries a chrome bat toggle under a translucent hinged safety cover, beside an illuminated jewel lamp surrounded by a radial hold ring. Lift or drag the cover on its hinge, snap the bat toggle up until the over-centre spring throws it and the lamp flickers on, then press and hold the lamp until the ring fills. While your async work runs the lamp pulses and the ring spins; on success the lamp turns green, a metallic glint sweeps across the plate, and when `IsAutoSafeEnabled` is enabled the cover drops shut again after 1.15 s, pushing the toggle back to safe on its way down. Closing the cover at any time disarms the switch, just like on a physical panel.

- **Production releases, database migrations, and irreversible cutovers** that should never start from a stray click or accidental Enter press.
- **Settings danger zones** where a single guarded control carries the whole decision and the card has room to present the ritual cleanly.
- **Launch moments and interactive product showcases** demonstrating how seriously a system treats destructive or high-consequence operations.

## When not to use

- **Compact confirmations inside dense toolbars or table rows**: use [Hold to confirm](/arc/hold-to-confirm) or [Slide to confirm](/arc/slide-to-confirm).
- **Inline destructive buttons next to sibling actions**: use [Confirm morph](/arc/confirm-morph) or [Shatter button](/arc/shatter-button).
- **Actions where users must prove they know the exact target name**: open a [Dialog](/arc/dialog) that requires typing the resource identifier.
- **Ordinary reversible preferences**: use [Switch](/arc/switch).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Name the action with `Title`, describe what it affects in `Description`, and provide `ConfirmAction` (`Func<Task<bool>>?`) or `OnConfirm` (`Func<bool>?`). While `ConfirmAction` runs, the status is `Running`; returning `true` enters `Done`, while returning `false` or throwing enters `Failed` and keeps the switch armed for retry. If both are `null`, completing the hold succeeds immediately.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<ArmingSwitch Title="Purge the archive"
              Description="cold-storage, 1.2 TB in 18 buckets"
              HoldLabel="Hold to purge"
              RunningStatusText="Purging"
              DoneStatusText="Purged"
              ArmedHint="Press and hold the lamp to purge the archive."
              DoneHint="Archive purged. This cannot be undone."
              HoldDuration="@TimeSpan.FromMilliseconds(1800)"
              ConfirmAction="@PurgeArchiveAsync" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var purgeSwitch = new ArmingSwitch
{
    Title = "Purge the archive",
    Description = "cold-storage, 1.2 TB in 18 buckets",
    HoldLabel = "Hold to purge",
    RunningStatusText = "Purging",
    DoneStatusText = "Purged",
    ArmedHint = "Press and hold the lamp to purge the archive.",
    DoneHint = "Archive purged. This cannot be undone.",
    HoldDuration = TimeSpan.FromMilliseconds(1800),
    CoverColor = Color.FromRgb(0xDF, 0x3E, 0x36),
    AccentColor = Color.FromRgb(0xE5, 0x48, 0x4D),
    ConfirmAction = async () =>
    {
        var result = await storage.PurgeAsync(archive.Id);
        return result.Succeeded;
    },
    StatusChanged = e =>
    {
        if (e.NewStatus == ArmingSwitchStatus.Failed && e.Error is not null)
        {
            log.Warn(e.Error);
        }
    },
};
```

### Statuses and imperative control

| Status | What shows |
| --- | --- |
| `Safe` | Cover closed, bat toggle down, jewel lamp dark, ready LED beating |
| `Open` | Safety cover lifted; the bat toggle can now be thrown upward |
| `Armed` | Switch thrown up and lamp lit amber, breathing; holding the lamp fills the radial ring |
| `Running` | Ring spins and lamp pulses while `ConfirmAction` executes |
| `Done` | Lamp turns green; with `IsAutoSafeEnabled` true, cover drops after 1.15 s and throws the switch back to `Safe` |
| `Failed` | Lamp blinks red, plate shakes, and red ring drains; switch stays armed so holding again retries |

The status chip beside the title pairs an icon with the status text, and the hint line beneath the plate explains the next step; customize both per state via `SafeStatusText`…`FailedStatusText` and `SafeHint`…`FailedHint`. `StatusChanged` receives every transition along with `LastError` on failure, `OnCoverOpenChanged` and `OnArmedChanged` track the cover and bat toggle, and `OnConfirmed` fires when the hold completes right before the action runs.

Drive the ritual from code with `OpenCover()`, `CloseCover()`, `Arm()`, and `MakeSafe()`. Setting `IsLocked = true` keeps all three interactive parts focusable while refusing state changes: attempts rattle the cover and announce `"The switch is locked."`.

### Accent, cover, and composition

By default, the hold ring uses `--arc-accent` and the translucent 3D cover is tinted from it within a controlled lightness band so it remains readable in Light and Dark appearances. Set `AccentColor` and `CoverColor` to override them (for instance, safety red for destructive actions). Like all AwA.Arc controls, `ArmingSwitch` accepts `Class` and `Rest` on its root element.

Tokens referenced by this component and its package stylesheet: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

### Content guidelines

- **Title**: name the action, not the product — `"Ship to production"`, `"Purge the archive"`.
- **Description**: state the exact scope in one line — service, version, region, or data volume.
- **HoldLabel**: start with `"Hold to"` plus the verb; it also serves as the lamp's `aria-label`.
- **Status texts and hints**: customize them together when the action is not a release so the chip (`"Purging"`) and hint (`"Purging 18 cold-storage buckets."`) stay aligned.

### Best practices

- Treat the switch as friction, not authorization—enforce server-side permissions inside `ConfirmAction` and return `false` if rejected.
- Return the real async `Task<bool>` so `Running` reflects actual completion.
- Leave `IsAutoSafeEnabled` enabled for one-shot actions; set it to `false` only when operators need to trigger consecutive runs immediately.

## Motion

- One `UIClock`-driven frame loop moves every part on 240 Hz sub-stepped springs with zero DOM rebuilds, sleeping automatically when idle or off screen.
- Hovering leans the plate gently toward the pointer against a room-fixed light source, drifting brushed-metal streaks, lid glare, and projected shadows.
- Dragging the cover keeps its lip under the pointer, rubber-bands past the open stop, and snaps on release speed; hovering or focusing lifts it 5°.
- The bat toggle tracks the pointer 1:1 until past centre, then snaps via an over-centre spring in ~65 ms. Arming flickers the jewel lamp like a filament before breathing; holding depresses the lens and fills the ring; success turns the lamp green with a plate glint, while failure blinks red and shakes the plate.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevel`): **Full** runs full springs, lean, flicker, and bursts; **Reduced** jumps poses and uses simple fades and linear ring fills; **Off** snaps immediately while preserving the timed hold safeguard.

## Accessibility and keyboard

- The root exposes `role="group"` named by `Title` (`aria-label`). Three real focusable hit targets (`_coverHitRef`, `_switchHitRef`, `_lampHitRef`) overlay the `DrawingSurface` canvas in logical tab order (`Cover` → `Switch` → `Lamp`).
- The cover button updates `aria-expanded` and `aria-label` (`"Lift the safety cover"` / `"Close the safety cover"`). The bat toggle exposes `role="switch"`, `aria-label` (`"{ArmLabel} switch"`), and `aria-checked`. The lamp uses `HoldLabel` as its `aria-label`.
- Every part sets `aria-description` to `CurrentHint`. Temporary refusals such as `"Lift the cover first."` or `"The switch is locked."` replace the hint for ~1.9 s and push to `Announcements` / a polite `aria-live` region.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the cover, the switch, and the lamp in sequence. |
| `Enter` / `Space` on cover | Lifts or closes the cover (closing returns an armed switch to `Safe`). |
| `ArrowUp` / `ArrowDown` on cover | Lifts (`ArrowUp`) or closes (`ArrowDown`) the cover. |
| `Enter` / `Space` on switch | Arms or safes the switch; under a closed cover, knocks the lid and refuses. |
| `ArrowUp` / `ArrowDown` on switch | Arms (`ArrowUp`) or safes (`ArrowDown`) the switch. |
| Hold `Enter` or `Space` on lamp | Fills the hold ring over `HoldDuration` then triggers `ConfirmAction`; releasing early drains the ring. |
| `Escape` | Cancels any active hold, closes the cover, and makes the switch safe (ignored while `Running`). |

## Responsive and performance notes

- The plate renders in proportional units up to 560 px wide, keeping the cover, bat toggle, lamp, screws, and engraving crisp at any DPI while clamping engraving size to at least 9 px.
- At 720 px and wider, the title, status chip, and hint sit in a column beside the plate; below 720 px they stack vertically, and below 420 px padding tightens.
- All frame updates call `DrawingSurfaceElement.InvalidatePaint()` with zero per-frame DOM rebuilds.

## API reference

Public properties, callbacks, and read-only state on `ArmingSwitch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Release to production"` | Primary title displayed by the component and used as the group `aria-label`. |
| `Description` | `string` | `""` | Optional one-line description displayed under the title. |
| `ArmLabel` | `string` | `"Arm"` | Engraved label for the armed position and prefix for the switch accessible name. |
| `SafeLabel` | `string` | `"Safe"` | Engraved label for the safe position on the plate. |
| `HoldLabel` | `string` | `"Hold to release"` | Engraved label beside the lamp and accessible name of the hold button. |
| `ReadyLabel` | `string` | `"Ready"` | Engraved label beside the ready indicator LED. |
| `SafeStatusText` | `string` | `"Safe"` | Status chip text when `Status` is `Safe`. |
| `OpenStatusText` | `string` | `"Cover up"` | Status chip text when `Status` is `Open`. |
| `ArmedStatusText` | `string` | `"Armed"` | Status chip text when `Status` is `Armed`. |
| `RunningStatusText` | `string` | `"Running"` | Status chip text when `Status` is `Running`. |
| `DoneStatusText` | `string` | `"Done"` | Status chip text when `Status` is `Done`. |
| `FailedStatusText` | `string` | `"Failed"` | Status chip text when `Status` is `Failed`. |
| `SafeHint` | `string` | `"Lift the cover to start."` | Hint text shown beneath the plate in `Safe`. |
| `OpenHint` | `string` | `"Flip the switch up to arm it."` | Hint text shown beneath the plate in `Open`. |
| `ArmedHint` | `string` | `"Press and hold the lamp to run it."` | Hint text shown beneath the plate in `Armed`. |
| `RunningHint` | `string` | `"Running the action."` | Hint text shown beneath the plate in `Running`. |
| `DoneHint` | `string` | `"Finished. Lift the cover to run it again."` | Hint text shown beneath the plate in `Done`. |
| `FailedHint` | `string` | `"It did not go through. Hold the lamp to try again."` | Hint text shown beneath the plate in `Failed`. |
| `HoldDuration` | `TimeSpan` | `1200 ms` | How long the lamp must be held (clamped to `300 ms..6000 ms`, default `1200 ms`). |
| `HoldDurationMs` | `int` | `1200` | Millisecond alias for `HoldDuration`. |
| `IsAutoSafeEnabled` | `bool` | `true` | After success, drops the cover after `1.15 s`, throwing the switch back to `Safe`. |
| `IsLocked` | `bool` | `false` | Locks cover, switch, and lamp while keeping them focusable; attempts rattle the cover and refuse. |
| `AccentColor` | `Color?` | `null` | Optional color for the hold ring; `null` uses the theme's accent. |
| `CoverColor` | `Color?` | `null` | Optional color for the translucent 3D cover and its shadow; `null` derives from the theme's accent. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override; `null` follows `ArcThemeManager`. |
| `ConfirmAction` | `Func<Task<bool>>?` | `null` | Async action run when the hold completes. `true` = `Done`; `false` or exception = `Failed`; `null` succeeds immediately. |
| `OnConfirm` | `Func<bool>?` | `null` | Synchronous confirmation callback used when `ConfirmAction` is `null`. |
| `OnConfirmed` | `Action?` | `null` | Invoked when the hold completes, right before `ConfirmAction` runs. |
| `OnStatusChanged` | `Action<ArmingSwitchStatus>?` | `null` | Invoked after `Status` changes with the new `ArmingSwitchStatus`. |
| `StatusChanged` | `Action<ArmingSwitchStatusChangedEventArgs>?` | `null` | Invoked after `Status` changes with old status, new status, and any exception. |
| `OnCoverOpenChanged` | `Action<bool>?` | `null` | Invoked when the safety cover opens or closes. |
| `OnArmedChanged` | `Action<bool>?` | `null` | Invoked when the toggle switch arms or returns to safe. |
| `OnReady` | `Action<ArmingSwitch>?` | `null` | Invoked once mounted so callers can invoke `OpenCover()`, `CloseCover()`, `Arm()`, or `MakeSafe()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Status` | `ArmingSwitchStatus` | `Safe` | Read-only current ritual state. |
| `IsCoverOpen` | `bool` | `false` | Read-only state indicating whether the safety cover is open. |
| `IsArmed` | `bool` | `false` | Read-only state indicating whether the bat toggle is armed. |
| `IsRunning` | `bool` | `false` | Read-only state indicating whether `ConfirmAction` is currently executing. |
| `CurrentHint` | `string` | `"Lift the cover to start."` | Read-only active hint or temporary refusal message. |
| `LastError` | `Exception?` | `null` | Read-only exception captured from the latest failed `ConfirmAction`. |
| `Announcements` | `IReadOnlyList<string>` | `[]` | Read-only log of screen-reader announcements emitted by the switch. |

## Supporting types

### `ArmingSwitchStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Safe` | `0` | The safety cover is down and the switch is safe. |
| `Open` | `1` | The cover is lifted; the switch is still safe. |
| `Armed` | `2` | The switch is thrown up and the lamp is lit: holding the lamp runs the action. |
| `Running` | `3` | The hold completed and `ConfirmAction` is running. |
| `Done` | `4` | The action succeeded. The lamp stays green until the cover drops or is lifted again. |
| `Failed` | `5` | The action failed. The switch stays armed, so holding the lamp again retries. |

### `ArmingSwitchStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `ArmingSwitchStatus` | `—` | The status before the transition. |
| `NewStatus` | `ArmingSwitchStatus` | `—` | The status after the transition. |
| `Error` | `Exception?` | `—` | The exception thrown by `ConfirmAction` when transitioning to `Failed`, or `null`. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, 3D tilt, filament flicker, and burst transitions. |
| `Reduced` | `1` | Reduced motion: snaps poses and uses simple fades without springs or shake. |
| `Off` | `2` | Disables motion and snaps visual changes immediately while keeping the hold duration. |

## Related

- [Hold to confirm](/arc/hold-to-confirm): Compact press-and-hold confirmation button for destructive actions.
- [Slide to confirm](/arc/slide-to-confirm): Deliberate horizontal swipe rail for routine confirmations.
- [Padlock toggle](/arc/padlock-toggle): Brushed-steel padlock switch for reversible privacy and security states.
- [Confirm morph](/arc/confirm-morph): Destructive button that morphs inline into a confirmation prompt.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/ArmingSwitch.cs`
- NuGet package: `AwAUI.Arc.Special`
