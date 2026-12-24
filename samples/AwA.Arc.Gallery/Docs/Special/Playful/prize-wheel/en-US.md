---
title: "Prize wheel"
summary: "Spinnable reward wheel with hand-velocity flicks, hub wind-up, peg-deflected spring pointer, and a lifting reward card with copyable code."
---

<Demo name="PrizeWheel" />

## When to use

`PrizeWheel` turns handing out a reward or raffle draw into a physical moment. Visitors can flick the wheel directly around its center, press and hold the metallic hub (or `Enter`/`Space`) to wind it back while an accent charge ring fills clockwise, or trigger a programmatic draw via `Spin()` / `SpinTo(int)`. As the wheel decelerates cubically, a tapered-capsule pointer collides with every rim peg and wobbles on a stiff damped spring; when the winner lands, the winning slice fills with accent and lifts into a reward card with a copyable voucher code alongside a tabular odds breakdown.

- **Launch and referral campaigns**: reward new signups or milestones with discount codes or bonus credits.
- **In-product milestone celebrations**: grant one of several weighted perks after completing onboarding or a streak.
- **Event booths and giveaways**: pair `WinnerPicker` and `IsSingleSpin` with a server-side draw for auditable single-spin redemptions.

## When not to use

- **Every visitor receives the same code**: show a coupon card or [Copy button](/arc/copy-button) directly instead of implying chance.
- **High-stakes checkout or billing steps**: random reward mechanics add friction to serious payment flows.
- **More than roughly ten slices**: short radial labels crowd on small wheels; merge minor tiers or use a list.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<PrizeWheel Label="Launch reward wheel"
            SizesByWeight="false"
            Segments="@_segments"
            OnSpinCompleted="@HandleWon" />
```

### C#

```csharp
using AwA.Arc.Special;

var wheel = new PrizeWheel
{
    Label = "Conference giveaway",
    SizesByWeight = false,
    IsSingleSpin = true,
    Segments =
    [
        new("early", "Early entry", "CONF-EARLY", 40.0, "Skip the queue at the keynote"),
        new("tote", "Tote bag", "CONF-TOTE", 25.0, "Pick one up at the merch stand"),
        new("coffee", "Free coffee", "CONF-COFFEE", 20.0, "Any drink at the lounge bar"),
        new("vip", "VIP pass", "CONF-VIP", 1.0, "Speaker dinner and backstage tour", IsFeatured: true),
    ],
    WinnerPicker = _ => serverDrawnIndex,
    OnSpinCompleted = (index, segment) => announcedPrize.Value = segment.Label,
};
```

### Segments, weights, and server draws

- **Slice geometry**: `Segments` are laid out clockwise from 12 o'clock. `SizesByWeight` (`true` by default) scales each slice angle proportionally to `Weight`; set `SizesByWeight = false` for equal slices while still drawing by `Weight` and disclosing percentages in the odds panel. Set `IsFeatured = true` on a rare top prize to tint it with `AccentColor`.
- **Server-determined winners**: provide `WinnerPicker` (`Func<IReadOnlyList<PrizeWheelSegment>, int>`) so user flicks and hub spins land on your backend's audited draw. Combine with `IsSingleSpin = true` to lock the hub to `ClaimedText` and hide `"Spin again"` until `ClearResult()` is called.
- **Wheel-only & programmatic modes**: set `IsPanelVisible = false` to render just the wheel (optionally fixed with `WheelSize`), and set `IsInteractive = false` to drive draws exclusively from code via `Spin()` or `SpinTo(int)` (which honor `Duration` and `Turns`).

### Responsive layout

- When the component width is `736px` or wider, the reward and odds panel sits beside the wheel (`480px` max diameter unless `WheelSize` is set); below `736px` the panel stacks underneath and the odds list folds into two columns when space permits.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Hand physics & hub wind-up**: flicking captures angular velocity over the last 100 ms; throws slower than `260 deg/s` coast gently back to idle drift and show `WeakHintText`. Holding the hub fills the charge ring over 1.1 s while winding the wheel back by 14°, launching faster the longer it is held.
- **Peg-deflected pointer & reward flight**: substepped SDF collisions bend the pointer up to ~30° against every rim peg and fire `OnTicked` as each peg crosses 12 o'clock. After landing on a cubic ease-out, the winning slice cross-fades to accent over 360 ms and the reward card flies out on a physical spring (`SpringSpec.FromPhysical(74, 15)`).
- **Motion levels**: honors `MotionLevel` or `ArcThemeManager.MotionLevel`. Under **Reduced** and **Off**, idle drift and peg wobble are disabled, spins land immediately on the winning slice, and the reward card appears in place.

## Accessibility and keyboard

- The wheel exposes `role="button"` named by `Label` and a described `img` layer listing prizes and odds; a polite `aria-live` status region announces `SpinningText`, `WonAnnouncement`, `CodeAnnouncement` (spelled out character by character), and clipboard copy status.
- Winner identity never relies on color alone: the reward card states the prize, the matching odds row highlights, and live announcements repeat it.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Focuses the wheel hub, then the reward card's Copy and Spin again buttons. |
| `Enter` / `Space` (hold & release) | Winds the charge ring while held and launches the spin when released. |

## API reference

Public properties and callbacks on `PrizeWheel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent color override for pointer, featured slice, charge ring, and winning highlight. |
| `ClaimedText` | `string` | `"Claimed"` | Hub label shown once a single-spin wheel has been claimed. |
| `CodeAnnouncement` | `string` | `"Your code is {0}."` | Live announcement format appended when the winning slice has a code (`{0}` = spelled code). |
| `CopiedText` | `string` | `"Copied"` | Copy button label after copying the reward code. |
| `CopyFailedText` | `string` | `"Copy failed"` | Copy button label if clipboard access fails. |
| `CopyText` | `string` | `"Copy code"` | Copy button idle label. |
| `Description` | `string` | `"Every slice is a reward you can use right away."` | Supporting copy shown under `Title` before the first spin. |
| `DriftSpeed` | `double` | `1` | Multiplier for idle drift before the first spin (`0` holds still). |
| `Duration` | `TimeSpan` | `4.8 s` | Duration of a programmatic `Spin()` or `SpinTo()` animation. |
| `HintText` | `string` | `"Drag the wheel and let go, or press and hold the hub."` | Gesture hint shown beneath `Description`. |
| `IsDriftPaused` | `bool` | `false` | Pauses idle drift while keeping interactive and programmatic spins active. |
| `IsInteractive` | `bool` | `true` | Enables flicking, holding the hub, keyboard activation, and `"Spin again"`. |
| `IsOddsVisible` | `bool` | `true` | Shows the tabular odds breakdown inside the reward panel. |
| `IsPanelVisible` | `bool` | `true` | Shows the side/bottom reward and odds panel alongside the wheel. |
| `IsSingleSpin` | `bool` | `false` | Locks the wheel after one spin until `ClearResult()` is called. |
| `Label` | `string` | `"Prize wheel"` | Accessible name of the wheel. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `OddsTitle` | `string` | `"Odds"` | Heading above the odds breakdown list. |
| `PointerLength` | `double` | `29` | Pointer length inside the 400-unit wheel drawing coordinate box. |
| `RimWidth` | `double` | `16` | Metallic rim width inside the 400-unit drawing coordinate box. |
| `SizesByWeight` | `bool` | `true` | Scales slice angles by `Weight` (`true`) or renders equal-width slices (`false`). |
| `SpinAgainText` | `string` | `"Spin again"` | Label on the reward card's replay button. |
| `SpinText` | `string` | `"Spin"` | Idle label shown on the center hub. |
| `SpinningText` | `string` | `"Spinning"` | Polite live announcement when a spin begins. |
| `Title` | `string` | `"Try your luck"` | Heading shown beside the wheel before the first win. |
| `Turns` | `int` | `5` | Minimum full rotations for programmatic `Spin()` and `SpinTo()` calls. |
| `WeakHintText` | `string` | `"Too gentle. Give it a quicker flick."` | Hint shown after a flick slower than `260 deg/s`. |
| `WheelSize` | `double?` | `null` | Optional explicit wheel diameter in logical pixels (`null` scales responsively up to `480px`). |
| `WonAnnouncement` | `string` | `"You won {0}."` | Live announcement format when a spin lands (`{0}` = prize label). |
| `Segments` | `IReadOnlyList<PrizeWheelSegment>?` | `null` | Slices ordered clockwise from 12 o'clock (6–10 slices read best). |
| `OnCodeCopied` | `Action<PrizeWheelSegment>?` | `null` | Raised when the reward card's Copy button copies the winning code. |
| `OnReady` | `Action<PrizeWheel>?` | `null` | Invoked on mount with the component instance for calling `Spin`, `SpinTo`, or `ClearResult`. |
| `OnSelectionChanged` | `Action<int, PrizeWheelSegment?>?` | `null` | Raised when `Result` changes (winning `(index, segment)`, or `(-1, null)` when cleared). |
| `OnSpinCompleted` | `Action<int, PrizeWheelSegment>?` | `null` | Raised when the wheel settles on a winning slice. |
| `OnTicked` | `Action?` | `null` | Raised each time a rim peg crosses the top pointer. |
| `RandomSource` | `Func<double>?` | `null` | Optional deterministic random source returning values in `[0, 1)`. |
| `WinnerPicker` | `Func<IReadOnlyList<PrizeWheelSegment>, int>?` | `null` | Optional callback choosing the winning index on user gestures (e.g. server draw). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the component root. |
| `Charge` | `double` | `0` | Read-only hub charge progress (`0..1`) while holding to wind up. |
| `DisplayHint` | `string` | `"Drag the wheel..."` | Read-only active hint string (`HintText` or `WeakHintText`). |
| `Flap` | `double` | `0` | Read-only pointer deflection angle in degrees. |
| `Highlight` | `double` | `0` | Read-only winning slice highlight progress (`0..1`). |
| `IsCharging` | `bool` | `false` | Read-only indicator that the hub is being held to charge. |
| `IsClaimed` | `bool` | `false` | Read-only indicator that a single-spin wheel has been claimed. |
| `IsSpinning` | `bool` | `false` | Read-only indicator that a spin animation is currently running. |
| `Result` | `PrizeWheelSegment?` | `null` | Read-only winning `PrizeWheelSegment`, or `null` when idle/cleared. |
| `ResultIndex` | `int` | `-1` | Read-only winning slice index, or `-1`. |
| `Rotation` | `double` | `0` | Read-only wheel rotation angle in degrees. |
| `Ticks` | `int` | `0` | Read-only count of peg ticks crossed during spins. |

Public methods: `Spin()`, `SpinTo(int winnerIndex)`, `ClearResult()`, `SpinMedium()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full inertial spin physics, peg-deflected pointer wobble, and flying reward card. |
| `Reduced` | `1` | Reduced motion: disables idle drift and peg wobble, landing spins immediately and fading the reward card in place. |
| `Off` | `2` | Disables all motion and snaps winners into place immediately. |

### `PrizeWheelSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the segment. |
| `Label` | `string` | `—` | Short prize label drawn radially on the slice and listed in the odds table. |
| `Code` | `string?` | `null` | Optional copyable voucher or redemption code shown in the reward card. |
| `Weight` | `double` | `1` | Relative selection weight (`0` never wins). |
| `Description` | `string?` | `null` | Optional supporting description shown inside the winning reward card. |
| `Color` | `Color?` | `null` | Optional custom background fill for the slice. |
| `IsFeatured` | `bool` | `false` | Highlights the slice with `AccentColor` and marks it in the odds breakdown. |
| `Foreground` | `Color?` | `null` | Optional custom text color for the slice label. |
| `Detail` | `string?` | `null` | Alias for `Description`. |
| `Fill` | `Color?` | `null` | Alias for `Color`. |

## Related

- [Slot text](/arc/slot-text): Rolling reel text and numbers for reveal moments.
- [Copy button](/arc/copy-button): One-click copy action when everyone receives the same code.
- [Ticket tear](/arc/ticket-tear): Physical perforated tear-off voucher for single-use redemption.
- [Orbit logos](/arc/orbit-logos): Concentric rotating brand emblem rings with interactive detail card.
- [Spoiler dust](/arc/spoiler-dust): Particle-masked spoiler reveal clearing on click.

## Source

- `src/AwA.Arc.Special.Motion/Playful/PrizeWheel.cs`
- NuGet package: `AwAUI.Arc.Special`
