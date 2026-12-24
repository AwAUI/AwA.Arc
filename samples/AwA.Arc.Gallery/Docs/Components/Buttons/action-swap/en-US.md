---
title: "Action swap"
summary: "A multi-state morphing pill (Follow / Following, Send / Sent) that transitions its width, tone, icon, and letters smoothly in place."
---

<Demo name="Follow & Send Cycles" />

## When to use

`ActionSwap` is a single pill button that cycles sequentially through an ordered list of `ActionSwapItem` states—such as Follow and Following, Send invite and Sent, or Add to library and Added—wrapping back to the start after the last state. Pressing the pill keeps it anchored in place while `ArcSpringWidth`, `TextMorph`, `ArcBlurSwap`, and `ArcStrokeDraw` morph its width, tone, icon, and text together, communicating that the same control entered a new state rather than swapping out for another button.

- **Following a user, channel, or topic**: "Follow" morphs into a `Quiet` "Following" state and toggles back on the next press, holding a steady visual footprint while the API call runs.
- **Sending an invitation or test ping**: "Send invite" displays its `PendingLabel` ("Sending...") during `OnActionAsync`, lands on a `Success` "Sent" face with a drawn checkmark, and automatically returns to "Send invite" via `HoldForMs` (e.g., `2000` ms) so you can invite the next teammate.
- **Adding items with compact spinner feedback**: omitting `PendingLabel` on the target state folds the entire pill into a circular `ArcSpinner` for at least `450` ms while the request runs, then expands smoothly into the committed state.
- **Recovering cleanly from failed toggles**: if `OnActionAsync` faults, the pill shakes and shows `FailureLabel` (`"Try again"`) for `1800` ms before returning to the previous state without committing the change.

## When not to use

- **One-shot saves or publishes with a fixed idle/loading/success sequence**: use [Action button](/arc/action-button), which is purpose-built for single async commits that auto-reset.
- **Actions whose label and tone never change**: use [Button](/arc/button).
- **Toggling light and dark application appearance**: use [Theme switcher](/arc/theme-switcher).
- **Destructive actions that must confirm intent before executing**: use [Confirm morph](/arc/confirm-morph), which prompts in place before running the action.
- **Dense tables with one animated control per row**: each `TextMorph` animates individual characters, so prefer a compact [Button](/arc/button) per row when rendering dozens of rows at once.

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

<ActionSwap States="@_followStates"
            DefaultValue="follow"
            Size="ControlSize.Medium"
            OnActionAsync="HandleFollowAsync" />

@code {
    readonly ActionSwapItem[] _followStates =
    [
        new("follow", "Follow", ArcIcons.UserPlus, ActionSwapTone.Neutral, PendingLabel: "Following..."),
        new("following", "Following", ArcIcons.Check, ActionSwapTone.Quiet, PendingLabel: "Unfollowing..."),
    ];

    Task HandleFollowAsync(ActionSwapItem next, ActionSwapItem current) => Task.Delay(500);
}
```

### Programmatic C# usage

```csharp
var sendSwap = new ActionSwap
{
    Size = ControlSize.Medium,
    FailureLabel = "Try again",
    States =
    [
        new ActionSwapItem("idle", "Send invite", ArcIcons.Send, ActionSwapTone.Accent),
        new ActionSwapItem("sent", "Sent", ArcIcons.Check, ActionSwapTone.Success, PendingLabel: "Sending...", HoldForMs: 2000),
    ],
    OnActionAsync = async (next, current) => await inviteService.SendAsync(),
    ValueChanged = (id, item) => statusText = item.Label,
};
```

## Anatomy and states

### Anatomy

1. **Pill shell**: renders an Arc [Button](/arc/button) with `rounded-pill` styling whose fill, border, and ink come from the active `ActionSwapTone`.
2. **Icon slot (`ArcBlurSwap`)**: displays `ArcSpinner` while `Working`, `ArcIcons.CircleAlert` while `Failed`, `ArcStrokeDraw` check on `Success` (when `Icon` is `null` or `ArcIcons.Check`), or the current `ActionSwapItem.Icon`.
3. **Morphing label (`TextMorph`)**: animates changed letters using `TextMorphMatching.PrefixSuffix`; hidden when the pill folds into a circular spinner (`Working` with no `PendingLabel`).
4. **Width spring (`ArcSpringWidth`)**: transitions pill width smoothly on `ArcSpring.Morph` across state changes and spinner folds.

### States, tones, and sizes

- **`ActionSwapItem` fields**: `Id`, `Label`, `Icon` (optional), `Tone` (`ActionSwapTone`), `PendingLabel` (optional; omitting folds the pill into a circular spinner during `OnActionAsync`), and `HoldForMs` (auto-advances to the next state after resting for the configured milliseconds).
- **`ActionSwapTone`**: `Neutral` (foreground fill), `Accent` (accent fill), `Success` (success-tinted surface with drawn check), `Warning` (warning-tinted surface), and `Quiet` (bordered surface for the active/toggled side).
- **`ControlSize`**: `Small`, `Medium` (default), and `Large` — when folding into a spinner without `PendingLabel`, the pill width collapses to a square matching the control height (`--arc-control-sm`, `--arc-control-md`, or `--arc-control-lg`).
- **Controlled vs. uncontrolled**: pass `Value` + `ValueChanged` for external state ownership, or `DefaultValue` for self-managed cycling. When fewer than two items are provided in `States`, clicks are ignored.

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes onto the button root, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Interruptible morphing**: `ArcSpringWidth` (`ArcSpring.Morph`), `TextMorph`, `ArcBlurSwap` (`ArcSwapMode.Pop`), and `ArcStrokeDraw` (`ArcSpring.Snappy`) update together on every phase transition.
- **Minimum working phase**: when `OnActionAsync` returns a non-null `Task`, `ActionSwap` holds the `Working` phase for at least `450` ms so fast responses read as a deliberate step rather than a flicker.
- **Failure feedback**: if `OnActionAsync` throws or faults, the pill applies `animate-arc-limit-shake` and displays `FailureLabel` for `1800` ms before returning to the pre-click state.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** uses short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Built on Arc [Button](/arc/button) (`type="button"`), supporting keyboard focus, `Enter`/`Space` activation, and standard focus-visible ring styling.
- Sets `aria-label` from the active display label (or item `Label`), and applies `aria-busy="true"` and `aria-disabled="true"` during the `Working` phase while keeping focus anchored on the button.
- Exposes `data-action-swap`, `data-state-id`, `data-phase` (`idle`, `working`, `failed`), `data-tone`, and `data-folded` for state inspection and styling.

## API reference

Public properties and callbacks on `ActionSwap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | Initial state `Id` when `Value` is uncontrolled (defaults to the first item in `States`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the pill. |
| `FailureLabel` | `string` | `"Try again"` | Temporary label shown for `1800` ms with danger styling when `OnActionAsync` throws. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height and spacing preset (`Small`, `Medium`, `Large`). |
| `States` | `IReadOnlyList<ActionSwapItem>` | `[]` | Ordered list of state faces cycled through on press (at least 2 items required to cycle). |
| `Value` | `string?` | `null` | Controlled active state `Id`. |
| `OnActionAsync` | `Func<ActionSwapItem, ActionSwapItem, Task?>?` | `null` | Optional async transition handler receiving `(nextItem, currentItem)`; returning a `Task` triggers the `450` ms+ `Working` phase. |
| `ValueChanged` | `Action<string, ActionSwapItem>?` | `null` | Invoked after a transition commits with the new state `Id` and `ActionSwapItem`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the pill root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the rendered root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActionSwapItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier matching `Value` and `DefaultValue`. |
| `Label` | `string` | `—` | Visible text and accessible label for this state face. |
| `Icon` | `SvgDocument?` | `null` | Optional leading glyph rendered at 14–18 px depending on `Size`. |
| `Tone` | `ActionSwapTone` | `ActionSwapTone.Neutral` | Visual surface and ink tone for this state face. |
| `PendingLabel` | `string?` | `null` | Label shown while transitioning into this state; omit to fold into a circular spinner. |
| `HoldForMs` | `int` | `0` | Milliseconds to rest on this state before automatically advancing to the next state (`0` disables auto-advance). |

### `ActionSwapTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Foreground fill with background text (default primary pill). |
| `Accent` | `1` | Accent fill with accent-foreground text. |
| `Success` | `2` | Success-tinted surface with success ink and self-drawing `ArcStrokeDraw` check. |
| `Warning` | `3` | Warning-tinted surface with warning ink. |
| `Quiet` | `4` | Quiet bordered surface, suited to the already-active side of a toggle such as "Following". |

### `ActionSwapPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Resting on the current state; ready for press or `HoldForMs` auto-advance. |
| `Working` | `1` | `OnActionAsync` task is executing (minimum `450` ms); input is ignored and `aria-busy` is set. |
| `Failed` | `2` | `OnActionAsync` faulted; displays `FailureLabel` for `1800` ms before returning to the previous state. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px pill height and 14 px icon box. |
| `Medium` | `1` | Standard 44 px pill height and 16 px icon box. |
| `Large` | `2` | Prominent 50 px pill height and 18 px icon box. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger, and text actions with spring press scale and loading state.
- [Action button](/arc/action-button): Stateful async submit trigger that cycles through idle, loading, success, and error feedback.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold, and countdown modes with undo.
- [Theme switcher](/arc/theme-switcher): Dedicated light/dark appearance toggle with viewport transition styles.
- [Cart fly](/arc/cart-fly): Add-to-cart button that launches a product photo along a parabolic arc into the bag.

## Source

- `src/AwA.Arc.Primitives/Buttons/ActionSwap.cs`
- NuGet package: `AwAUI.Arc`
