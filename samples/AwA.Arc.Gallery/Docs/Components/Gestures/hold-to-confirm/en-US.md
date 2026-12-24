---
title: "Hold to confirm"
summary: "Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release."
---

<Demo name="Default" />

## When to use

`HoldToConfirm` is a button that invokes `OnConfirm` only after the user presses and holds continuously for `HoldDurationMs`. An inverted progress fill sweeps smoothly from left to right while held, and letting go early springs the fill back to zero—preventing accidental single taps on high-impact actions whose consequences are already visible on screen.

- **Deleting a project or workspace**: place `"Hold to delete project"` inside a settings danger zone beside the project name and affected resource count.
- **Revoking a production API key or webhook secret**: use a longer duration such as `1800`–`2000 ms` so a stray tap never breaks live pipelines.
- **Cancelling an active subscription**: keep the cancel decision inline on the billing row when the renewal date and amount are already shown beside the trigger.
- **Resetting a sandbox or clearing a queue on shared touch devices**: guard bulk destructive triggers against accidental bumps without interrupting the workflow with a modal.

## When not to use

- **Safe or easily reversible actions** (saving drafts, muting alerts, or toggling preferences): use [Button](/arc/button) or [Action button](/arc/action-button) so users do not wait unnecessarily.
- **Actions requiring itemized consequences or multi-record review** (refunds, plan downgrades, or bulk deletions): use [Dialog](/arc/dialog) to list affected records and offer an explicit Cancel action.
- **Two-step inline confirmation with a Cancel button**: use [Confirm morph](/arc/confirm-morph) when a single click should ask in place before committing.
- **Removing individual rows in a touch list**: use [Swipe actions](/arc/swipe-actions).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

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

<HoldToConfirm Label="Hold to delete project"
               ConfirmingLabel="Keep holding..."
               ConfirmedLabel="Deleted"
               HoldDurationMs="1000"
               Variant="ButtonVariant.Danger"
               Size="ControlSize.Medium"
               OnConfirm="DeleteProject" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc

new HoldToConfirm
{
    Label = "Hold to revoke key",
    ConfirmingLabel = "Revoking...",
    ConfirmedLabel = "Revoked",
    HoldDurationMs = 1200,
    Variant = ButtonVariant.Danger,
    Size = ControlSize.Medium,
    Icon = ArcIcons.Trash2,
    OnConfirm = () => RevokeApiKey(),
};
```

## Examples

### Variants & Disabled

Compare `Danger`, `Secondary`, and `Primary` hold variants, longer `HoldDurationMs` thresholds, `ConfirmingLabel` / `ConfirmedLabel` copy, and the `Disabled` state.

<Demo name="Variants & Disabled" />

## Anatomy and states

### Anatomy

1. **Base button face**: renders a `<button type="button">` styled via `Cva<ButtonVariant, ControlSize>` (`Small`, `Medium`, `Large`) with optional leading `Icon` and `Label` (switching to `ConfirmingLabel` when active if provided).
2. **Inverted sweep overlay** (`data-slot="arc-hold-fill"`, `aria-hidden="true"`): sits above the base face using `bg-danger text-white` for `ButtonVariant.Danger` or `bg-accent text-accent-foreground` for other variants, clipped horizontally from `0` to `100%` width via `ClipRect`.
3. **Confirmed state** (`data-state="confirmed"`): replaces the fill with `bg-success-subtle` and `border-success text-success`, animates an `ArcStrokeDraw` check mark (`M20 6 9 17l-5-5`), swaps in `ConfirmedLabel ?? "Confirmed"` with `animate-arc-blur-swap`, invokes `OnConfirm`, and resets back to idle after `1400 ms`.

### Variants, sizes, and states

- **`ButtonVariant`**: `Danger` (default—red ink and border with danger fill), `Primary`, `Secondary`, `Ghost`, and `Text` (non-danger variants sweep with the theme accent fill).
- **`ControlSize`**: `Small` (`--arc-control-sm`), `Medium` (`--arc-control-md`, default), and `Large` (`--arc-control-lg`).
- **Cancellation triggers**: releasing the pointer, moving the pointer off the button (`OnPointerLeave`), blurring focus (`OnBlur`), or releasing `Space` / `Enter` before `HoldDurationMs` (clamped minimum `100 ms`) cancels the hold immediately.
- **`Disabled`**: sets `Disabled` on the native button, dims opacity to `50%`, suppresses new holds, and cancels any in-progress hold.

### Best practices

- Write `Label` as an explicit instruction + object (`"Hold to delete project"` rather than `"Delete"`) so users know a press-and-hold is required.
- Place consequence details in visible text beside the button rather than inside a tooltip that touch users cannot hover.
- Reserve `ButtonVariant.Danger` for irreversible actions and use `Secondary` or `Primary` when confirming deliberate non-destructive tasks.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Frame-by-frame progress advances along AwAUI's `UIClock` (`ScheduleFrame`) and reveals the inverted overlay using composite-only `VisualProps.ClipRect` overrides—never rebuilding DOM nodes during the hold.
- Early release rewinds `_progress` back to `0` on `ArcSpring.Smooth`, while completion draws the check path with `ArcStrokeDraw` and swaps the label via `animate-arc-blur-swap`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays the spring rewind, press-scale (`arc-press-97`), and stroke/blur completion; **Reduced** and **Off** preserve the progress sweep (since progress feedback is functional) while minimizing decorative scale and spring motion.

## Accessibility and keyboard

- Renders a native `<button type="button">` exposing `data-state` (`"idle"`, `"holding"`, `"confirmed"`), live `aria-valuenow` (`0..100`), and `data-disabled` when disabled; decorative fill layers carry `aria-hidden="true"`.
- Keyboard auto-repeat events (`e.IsRepeat`) are ignored during `KeyDown` so holding `Space` or `Enter` fills smoothly once instead of restarting.
- Provide a descriptive `aria-label` or `aria-describedby` (via `Rest`) linking the button to its surrounding consequence explanation.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or away from the button (blurring cancels an active hold) |
| `Space` / `Enter` (hold) | Advances the progress sweep over `HoldDurationMs` and invokes `OnConfirm` at `100%` |
| `Space` / `Enter` (early release) | Cancels the hold and rewinds progress back to `0` |

## API reference

Public properties and callbacks on `HoldToConfirm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ConfirmedLabel` | `string?` | `null` | Label paired with the check icon upon completion (falls back to `"Confirmed"`). |
| `ConfirmingLabel` | `string?` | `null` | Optional label displayed while actively holding (falls back to `Label`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard holds and dims button contrast to `50%`. |
| `HoldDurationMs` | `int` | `900` | Required continuous press duration in milliseconds (minimum `100`). |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered beside the label. |
| `Label` | `string` | `"Hold to confirm"` | Idle button label shown before pressing. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height, padding, and typography scale (`Small`, `Medium`, `Large`). |
| `Variant` | `ButtonVariant` | `ButtonVariant.Danger` | Visual variant controlling base styling and progress fill tone. |
| `OnConfirm` | `Action?` | `null` | Invoked once when the continuous hold reaches `100%`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered `<button>` element. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | High-emphasis dark foreground button that sweeps with the theme accent fill. |
| `Secondary` | `1` | Bordered surface button that sweeps with the theme accent fill. |
| `Ghost` | `2` | Transparent button with border that reveals a muted hover surface and accent fill. |
| `Danger` | `3` | Destructive styling (`text-danger`, `border-danger/60`) sweeping with solid `bg-danger` fill (default). |
| `Text` | `4` | Minimal borderless-feel text treatment sweeping with the theme accent fill. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact control height (`--arc-control-sm`) with `13 px` label and `14 px` icon. |
| `Medium` | `1` | Standard control height (`--arc-control-md`) with `14 px` label and `16 px` icon. |
| `Large` | `2` | Spacious control height (`--arc-control-lg`) with `15 px` label and `20 px` icon. |

## Related

- [Button](/arc/button): Standard single-click action trigger for safe or reversible operations.
- [Confirm morph](/arc/confirm-morph): Inline two-step confirmation button with a Cancel path.
- [Reactions](/arc/reactions): Pill reaction counters that toggle active accent state and update counts interactively.
- [Swipe actions](/arc/swipe-actions): Coordinated swipeable rows revealing leading and trailing contextual action trays.
- [Card stack](/arc/card-stack): Layered swipeable card deck with Pass/Keep stamps, Undo history, and Reset.

## Source

- `src/AwA.Arc.Primitives/Gestures/HoldToConfirm.cs`
- NuGet package: `AwAUI.Arc`
