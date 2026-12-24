---
title: "Action button"
summary: "A submit button that shows the work on itself: a loading word and spinner while the task runs, a drawn check on success, and an automatic return to idle."
---

<Demo name="Default" />

## When to use

`ActionButton` is the call to action for a single asynchronous commit such as Save, Publish, or Deploy. It renders progress directly on the trigger: the label morphs per character (`TextMorph`) to `LoadingLabel` alongside a spinning indicator while `OnActionAsync` awaits, switches to `SuccessLabel` with a self-drawing checkmark (`ArcStrokeDraw`) or `ErrorLabel` with a danger shake if the task throws, and resets back to `Idle` after `FeedbackDurationMs`. Place it in form footers, document headers, or settings cards whenever the user needs immediate confirmation where they clicked.

- **Publishing a release or post**: a "Deploy release" or "Publish post" trigger in a header morphs to "Deploying..." and then "Deployed" once the backend confirms, keeping the author on the page without a separate toast.
- **Saving workspace settings**: a "Save settings" button at the bottom of a configuration card reports "Saved" inline after persisting changes, then resets after 2.4 seconds for subsequent edits.
- **Sending an invitation or webhook test**: "Send invite" transitions through "Sending..." to "Sent" once the mail or webhook call succeeds, and switches to `Error` styling if delivery fails so the user can retry immediately.
- **One-off inline row commits**: trigger an asynchronous synchronization or verification job from a compact `Small` header or panel action while keeping surrounding layout smooth via `ArcSpringWidth`.

## When not to use

- **An ordinary submit that only needs a spinner without a result word**: use [Button](/arc/button) with `IsLoading="true"`, which preserves its idle label and fixed width while awaiting.
- **A control that cycles between persistent states such as Follow and Following**: use [Action swap](/arc/action-swap), which holds its committed state or uses `HoldForMs` across multi-state cycles.
- **A destructive action requiring inline confirmation or a deliberate hold**: use [Confirm morph](/arc/confirm-morph) to ask in place before running, or [Hold to confirm](/arc/hold-to-confirm) when an accidental click must never trigger the action.
- **One primary action paired with close alternatives**: use [Split button](/arc/split-button) (for example, Merge pull request with Squash and Rebase options in its menu).
- **Copying a value to the clipboard**: use [Copy button](/arc/copy-button), which handles clipboard writes and inline check confirmation out of the box.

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

<ActionButton Label="Deploy release"
              LoadingLabel="Deploying..."
              SuccessLabel="Deployed"
              ErrorLabel="Deploy failed"
              Icon="ArcIcons.Send"
              Variant="ButtonVariant.Primary"
              Size="ControlSize.Medium"
              OnActionAsync="() => DeployAsync()" />
```

### Programmatic C# usage

```csharp
var deployButton = new ActionButton
{
    Label = "Deploy release",
    LoadingLabel = "Deploying...",
    SuccessLabel = "Deployed",
    ErrorLabel = "Deploy failed",
    Icon = ArcIcons.Send,
    Variant = ButtonVariant.Primary,
    Size = ControlSize.Medium,
    FeedbackDurationMs = 2400,
    OnActionAsync = () => releaseService.DeployAsync(),
};
```

## Examples

### Labels & Sizes

Customize `LoadingLabel`, `SuccessLabel`, and `ErrorLabel` across `Small`, `Medium`, and `Large` control heights.

<Demo name="Labels & Sizes" />

### Disabled

Setting `Disabled="true"` suppresses pointer and keyboard activation and dims the control while preserving its geometry.

<Demo name="Disabled" />

## Anatomy and states

### Anatomy

1. **Button shell**: wraps Arc's [Button](/arc/button), inheriting `Variant` (`Primary`, `Secondary`, `Ghost`, `Danger`, `Text`), `Size` (`Small`, `Medium`, `Large`), focus ring, and tactile press scaling (suppressed while `Loading`).
2. **Width spring (`ArcSpringWidth`)**: smoothly animates the button's horizontal extent on `ArcSpring.Morph` as labels switch between idle, loading, success, and error text.
3. **Glyph slot (`ArcBlurSwap`)**: displays `Icon` (or a trailing `ArcIcons.ArrowRight` when `Icon` is `null`) at idle, `ArcSpinner` while `Loading`, a self-drawing `ArcStrokeDraw` check on `Success`, and `ArcIcons.CircleAlert` on `Error`.
4. **Morphing label (`TextMorph`)**: interpolates matching prefixes and suffixes across `Label`, `LoadingLabel`, `SuccessLabel`, and `ErrorLabel`.

### Lifecycle and states

| State | Visual behavior | Behavior on click |
| --- | --- | --- |
| `Idle` | Displays `Label` and `Icon` (or trailing right arrow) with the configured `Variant`. | Invokes `OnActionAsync` (entering `Loading`) or synchronous `OnAction`. |
| `Loading` | Displays `LoadingLabel` (falls back to `Label`) and `ArcSpinner`; sets `aria-busy="true"`, `aria-disabled="true"`, and `cursor-progress`. | Repeated clicks are ignored and press scale is disabled. |
| `Success` | Displays `SuccessLabel` and draws the `ArcStrokeDraw` check mark. | Automatically resets to `Idle` after `FeedbackDurationMs` (when uncontrolled and `> 0`), or starts a fresh run if clicked again. |
| `Error` | Switches `EffectiveVariant` to `ButtonVariant.Danger`, shows `ErrorLabel` and `CircleAlert`, and plays a horizontal shake. | Resets to `Idle` after `FeedbackDurationMs` or allows immediate retry on click. |

### Controlled vs. uncontrolled state

Pass `State` together with `StateChanged` to drive the lifecycle externally from a view model or store, or set `DefaultState` (default `ActionButtonState.Idle`) for automatic self-resetting transitions managed via `OnActionAsync` and `FeedbackDurationMs` (default `2400` ms). Set `FeedbackDurationMs="0"` when you want `Success` or `Error` to remain visible until updated externally.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` provides fallback content when `Label` is omitted.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Label & width morphing**: `TextMorph` uses `TextMorphMatching.PrefixSuffix` so shared characters glide smoothly while changed letters blur-fade in place, wrapped by `ArcSpringWidth` (`ArcSpring.Morph`).
- **Directional glyph swap**: when `Icon` is omitted, the trailing arrow uses `ArcSwapMode.ArrowOut` when leaving `Idle` and `ArcSwapMode.ArrowIn` when returning to `Idle`; custom icons and result states use `ArcSwapMode.Pop`.
- **Completion check & error shake**: `Success` draws the check path with `ArcStrokeDraw` (`ArcSpring.Snappy`), while `Error` triggers `animate-arc-limit-shake`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays all springs and stroke draws, **Reduced** uses short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Renders on top of Arc [Button](/arc/button) (`type="button"`), supporting `Tab` navigation, keyboard focus ring (`focus-visible:ring-2`), and activation via `Enter` or `Space`.
- Exposes `aria-busy="true"`, `aria-disabled="true"`, and `data-action-state` (`idle`, `loading`, `success`, `error`) during asynchronous execution while keeping keyboard focus anchored on the button.
- Provide a descriptive `aria-label` via `Rest` whenever `Label` is omitted in favor of icon-only `Children`.
- On `Error`, pair the transient `ErrorLabel` feedback with inline validation or error copy near the button so screen-reader users know why the action failed.

## API reference

Public properties and callbacks on `ActionButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultState` | `ActionButtonState` | `ActionButtonState.Idle` | Initial state used when `State` is uncontrolled. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard activation and dims the button. |
| `ErrorLabel` | `string?` | `null` | Label displayed alongside an alert glyph when `OnAction` or `OnActionAsync` throws. |
| `FeedbackDurationMs` | `int` | `2400` | Milliseconds to hold `Success` or `Error` feedback before returning to `Idle` (`<= 0` disables auto-reset). |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon; when `null`, a trailing `ArcIcons.ArrowRight` is shown in `Idle`. |
| `Label` | `string?` | `null` | Idle label displayed before activation and fallback text when state-specific labels are omitted. |
| `LoadingLabel` | `string?` | `null` | Label displayed alongside `ArcSpinner` while `OnActionAsync` is running. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height and spacing preset (`Small`, `Medium`, `Large`). |
| `State` | `ActionButtonState?` | `null` | Controlled state override; pair with `StateChanged`. |
| `SuccessLabel` | `string?` | `null` | Label displayed alongside the self-drawing check glyph on completion. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | Visual hierarchy of the button (`Error` automatically switches to `Danger`). |
| `OnAction` | `Action?` | `null` | Synchronous callback invoked on click when `OnActionAsync` is `null`; transitions immediately to `Success` or `Error`. |
| `OnActionAsync` | `Func<Task>?` | `null` | Asynchronous task factory driving `Idle` → `Loading` → `Success` / `Error` transitions. |
| `StateChanged` | `Action<ActionButtonState>?` | `null` | Invoked whenever the button's state changes. |
| `Children` | `NodeList?` | `null` | Fallback child content rendered when `Label` and state labels are empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the underlying rendered root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActionButtonState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Resting state displaying `Label` and ready for activation. |
| `Loading` | `1` | Async work in progress; displays `LoadingLabel` and `ArcSpinner` while blocking duplicate triggers. |
| `Success` | `2` | Action completed; displays `SuccessLabel` and the `ArcStrokeDraw` check before resetting. |
| `Error` | `3` | Action threw an exception; switches to `Danger` styling with `ErrorLabel` and `CircleAlert`. |

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | High-contrast filled foreground surface for the main call to action. |
| `Secondary` | `1` | Bordered surface for supporting actions alongside a primary button. |
| `Ghost` | `2` | Transparent surface with muted hover fill for low-emphasis toolbar actions. |
| `Danger` | `3` | Bordered surface with danger ink for destructive or error states. |
| `Text` | `4` | Unpadded inline text trigger without frame or minimum height. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px control height suited to toolbars and dense tables. |
| `Medium` | `1` | Standard 44 px control height for forms, dialogs, and cards. |
| `Large` | `2` | Prominent 50 px control height for hero and onboarding CTAs. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger, and text actions with spring press scale and width-preserving `IsLoading`.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold, and countdown modes with undo.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold gesture control for irreversible destructive operations.
- [Copy button](/arc/copy-button): Copies text to the clipboard and morphs its glyph into an inline check confirmation.
- [Split button](/arc/split-button): Primary action paired with a secondary chevron menu for alternate commands.

## Source

- `src/AwA.Arc.Primitives/Buttons/ActionButton.cs`
- NuGet package: `AwAUI.Arc`
