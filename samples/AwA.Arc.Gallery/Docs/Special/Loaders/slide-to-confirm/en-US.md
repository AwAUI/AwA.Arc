---
title: "Slide to confirm"
summary: "A horizontal swipe-to-confirm slider: a liquid fill trails the thumb with elastic necking, early releases spring back, and completing the slide morphs the arrow into a spinner and check."
---

<Demo name="SlideToConfirm" />

## When to use

`SlideToConfirm` requires a deliberate horizontal drag across a rounded track before running an action. As you pull the thumb toward the right end, a liquid fill follows behind on a softer spring—narrowing into a neck during fast pulls and catching up as you slow—while the pressed track swells softly around the thumb. Letting go before `Threshold` (`0.9` by default) springs the thumb cleanly back to the start. Dragging past `Threshold` commits the action: the track draws inward into a circle, a spinner runs alongside `PendingLabel` while `ConfirmAction` executes, and the chevron morphs into a checkmark with `ConfirmedLabel`. On failure, `ErrorLabel` replaces the track instruction in danger ink until the next slide.

- **Payments, transfers, and sign-offs on touch-first views** where a stray tap must never commit money or state.
- **Kiosk or field operations** such as unlocking a door, starting a shift, or dispatching equipment.
- **Important routine confirmations** that need intentional physical travel without requiring a modal dialog.

## When not to use

- **Desktop-first destructive confirmations**: use [Hold to confirm](/arc/hold-to-confirm) or [Arming switch](/arc/arming-switch), where press-and-hold or guarded toggle interactions fit mouse input better.
- **Actions whose consequences require reading terms first**: use a [Dialog](/arc/dialog).
- **Easily reversible routine actions**: use [Button](/arc/button) paired with an undo [Toast](/arc/toast).
- **Inline confirmation adjacent to sibling toolbar actions**: use [Confirm morph](/arc/confirm-morph).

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

Provide the track instruction in `Label`, status labels (`PendingLabel`, `ConfirmedLabel`, `ErrorLabel`), and `ConfirmAction` (`Func<Task>?`) or `OnConfirm` (`Func<bool>?`). While `ConfirmAction` awaits completion, the control enters `Pending`; resolving transitions to `Confirmed`, while throwing an exception (or returning `false` from `OnConfirm`) enters `Error`. Without either callback, completing a slide transitions straight to `Confirmed`.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<SlideToConfirm Label="Slide to pay $86"
                PendingLabel="Paying"
                ConfirmedLabel="Paid to Noor"
                ErrorLabel="Not paid, slide to retry"
                Threshold="0.9"
                ResetAfter="@TimeSpan.FromSeconds(2.6)"
                ConfirmAction="@SendPaymentAsync" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var paySlider = new SlideToConfirm
{
    Label = "Slide to pay $86",
    PendingLabel = "Paying",
    ConfirmedLabel = "Paid to Noor",
    ErrorLabel = "Not paid, slide to retry",
    Threshold = 0.9,
    ResetAfter = TimeSpan.FromSeconds(2.6),
    ConfirmAction = () => payments.SendAsync(order),
    OnStateTransition = (oldState, newState, error) =>
    {
        if (newState == SlideToConfirmState.Error && error is not null)
        {
            log.Warn(error);
        }
    },
};
```

### States, threshold, and accent

| State | What shows |
| --- | --- |
| `Idle` | Thumb at start with chevron, `Label` centered in the track |
| `Dragging` | Thumb held by pointer or gliding under held `Space` / `Enter` |
| `Pending` | Track contracted into a circle at the end; spinner on thumb with `PendingLabel` beside it |
| `Confirmed` | Accent circle with checkmark and `ConfirmedLabel` |
| `Error` | Expanded back to start with `ErrorLabel` in danger ink until the next slide |

`Threshold` (clamped to `0.5..1.0`, default `0.9`) sets how far along the track the thumb must pass before release commits. While `Idle` and untouched under `Full` motion, `IsHintEnabled = true` gently nudges the thumb rightward every few seconds so users immediately recognize the drag affordance. `AccentColor` overrides the liquid fill and success circle color (defaulting to theme `ControlFill`), while `Confirm()` and `Reset()` drive the slider programmatically via `OnReady`.

### Content guidelines

- **Label**: concise verb + object fitting beside the thumb at `200 px` minimum width (`"Slide to pay $86"`, `"Slide to unlock"`).
- **PendingLabel**: single progressive verb (`"Paying"`, `"Unlocking"`).
- **ConfirmedLabel**: brief outcome (`"Paid to Noor"`, `"Unlocked"`).
- **ErrorLabel**: cause plus retry cue (`"Door offline, slide to retry"`).

### Best practices

- Return the real async `Task` from `ConfirmAction` so `Pending` and `Error` match actual completion.
- Keep `Threshold` near `0.9` so accidental short drags spring back cleanly.
- Set `ResetAfter` for repeatable actions (unlocking a door, starting a run) and omit it when `Confirmed` is the final receipt state.

## Motion

- The thumb tracks the pointer on a stiff spring and carries release flick velocity; the liquid tail trails on a softer spring, thinning into a neck (~15% of gap) during fast drags and overtaking the thumb on early release.
- Pressing swells the thumb and pushes the track membrane outward on an underdamped spring while fast drags stretch the thumb up to `1.36 : 1` along the axis of travel.
- On commit, the track contracts leftward into the thumb over ~600 ms, fades into the spinner, turns to the accent color over ~130 ms on success, and morphs the chevron's three vertices into a check over ~250 ms; `Reset()` reverses the sequence.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** runs full springs, liquid necking, membrane swell, and idle nudge; **Reduced** tracks 1:1 without liquid lag, stretch, or nudge while preserving `Space`/`Enter` glide; **Off** snaps all transitions immediately.

## Accessibility and keyboard

- Focusable `<button>` exposing `role="slider"`, `aria-label` (`Label`), `aria-valuemin="0"`, `aria-valuemax="100"`, `aria-valuenow` (`0..100`), `aria-valuetext` (`"N percent"`, `PendingLabel`, or `ConfirmedLabel`), and `aria-disabled="true"` while disabled, `Pending`, or `Confirmed`.
- Outcome never relies on color alone: the chevron morphs into a checkmark with `ConfirmedLabel`, and errors replace the instruction with `ErrorLabel`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the slider. |
| `ArrowRight` / `ArrowUp` | Moves thumb forward by 10% (does not auto-confirm). |
| `ArrowLeft` / `ArrowDown` | Moves thumb backward by 10%. |
| `PageUp` / `PageDown` | Moves thumb forward or backward by 25% (to nearest 10%). |
| `Home` | Returns thumb to the start (`0%`). |
| `End` | Jumps to the end and confirms immediately. |
| Hold `Space` or `Enter` | Glides the thumb smoothly to the end and confirms; releasing early springs back. |

## Responsive and performance notes

- Track height adapts automatically to width: `56 px` tall below `360 px` width (13 px label) and `64 px` tall at `360 px` and above (15 px label), with a `200 px` minimum width.
- On touch devices (`touch-none`), horizontal drags move the thumb while vertical swipes continue scrolling the page.
- All rendering executes on a single `DrawingSurface` driven by `UIClock` with zero per-frame DOM rebuilds.

## API reference

Public properties, callbacks, methods, and read-only state on `SlideToConfirm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `"Slide to confirm"` | Track instruction text and slider `aria-label`. |
| `PendingLabel` | `string` | `"Processing"` | Text shown beside the spinner while `ConfirmAction` runs. |
| `ConfirmedLabel` | `string` | `"Confirmed"` | Text shown beside the checkmark once confirmed. |
| `ErrorLabel` | `string` | `"Didn't go through, slide to retry"` | Danger-toned text shown after failure until the next slide starts. |
| `Threshold` | `double` | `0.9` | Track completion fraction (`0.5..1.0`) required on release to confirm. |
| `ResetAfter` | `TimeSpan?` | `null` | Delay before automatically returning from `Confirmed` to `Idle`; `null` stays confirmed until `Reset()`. |
| `ResetAfterMs` | `int?` | `null` | Millisecond alias for `ResetAfter` (`null` or `<= 0` disables auto-reset). |
| `IsHintEnabled` | `bool` | `true` | Gently nudges the thumb every few seconds while `Idle` and untouched under `Full` motion. |
| `Disabled` | `bool` | `false` | Disables interaction and renders at 52% opacity. |
| `IsEnabled` | `bool` | `true` | Enables or disables interaction (combined with `Disabled`). |
| `AccentColor` | `Color?` | `null` | Liquid fill and confirmed circle color; `null` uses theme `ControlFill`. |
| `Width` | `double?` | `null` | Optional fixed track width in logical pixels (minimum `200 px`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `ConfirmAction` | `Func<Task>?` | `null` | Async work run on slide completion; exceptions enter `Error`. |
| `OnConfirm` | `Func<bool>?` | `null` | Synchronous validation callback (`true` = `Confirmed`, `false` = `Error`) used when `ConfirmAction` is `null`. |
| `OnConfirmed` | `Action?` | `null` | Invoked once when a slide completes (or when `OnConfirm` returns `true`). |
| `OnStateChanged` | `Action<SlideToConfirmState>?` | `null` | Invoked whenever `State` changes. |
| `OnStateTransition` | `Action<SlideToConfirmState, SlideToConfirmState, Exception?>?` | `null` | Invoked on state changes with `(oldState, newState, error)`. |
| `OnReady` | `Action<SlideToConfirm>?` | `null` | Invoked on mount so callers can invoke `Confirm()` or `Reset()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `State` | `SlideToConfirmState` | `Idle` | Read-only current slide/confirm lifecycle state. |
| `Progress` | `double` | `0` | Read-only thumb position along the track (`0..1`). |
| `LastError` | `Exception?` | `null` | Read-only exception thrown by `ConfirmAction` when in `Error`. |

Public methods: `Confirm()` and `Reset()`.

## Supporting types

### `SlideToConfirmState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | At rest awaiting a slide (also active while springing back from an early release). |
| `Dragging` | `1` | Thumb is held by pointer or gliding while `Space` or `Enter` is held. |
| `Pending` | `2` | Slide completed and `ConfirmAction` task is running. |
| `Confirmed` | `3` | Action succeeded: checkmark and `ConfirmedLabel` are displayed. |
| `Error` | `4` | Action failed: `ErrorLabel` replaces track text until the next slide. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring tracking, liquid necking, track membrane swell, idle nudge, and morph transitions. |
| `Reduced` | `1` | Reduced motion: direct 1:1 tracking without liquid lag or stretch, while keeping `Space`/`Enter` glide. |
| `Off` | `2` | Disables motion and snaps thumb, confirmation, and reset states immediately. |

## Related

- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold confirmation button suited to desktop mouse interactions.
- [Confirm morph](/arc/confirm-morph): Inline button that morphs into a confirmation prompt.
- [Arming switch](/arc/arming-switch): Guarded cover, toggle, and hold lamp for critical operations.
- [Elastic slider](/arc/elastic-slider): Value slider that stretches elastically past its track ends.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/SlideToConfirm.cs`
- NuGet package: `AwAUI.Arc.Special`
