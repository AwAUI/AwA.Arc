---
title: "Prize wheel"
summary: "Spinnable segmented reward wheel with pointer deceleration."
---

<Demo name="PrizeWheel" />

## When to use

`PrizeWheel` — Spinnable segmented reward wheel with pointer deceleration.

- Use when you need spinnable segmented reward wheel with pointer deceleration.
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
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`PrizeWheel` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A flexible tapered-capsule pointer bends against every rim peg via substepped SDF collision and snaps back with a damped spring wobble; the wheel decelerates cubically onto a weighted or server-picked winner; the won slice cross-fades to accent and lifts into a reward card with a dashed copyable code box beside a tabular odds breakdown.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `button`, `img`, `status`.
- **ARIA attributes**: `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Responsive**: Spinnable segmented reward wheel with pointer deceleration.
- **Responsive**: A flexible tapered-capsule pointer bends against every rim peg via substepped SDF collision and snaps back with a damped spring wobble; the wheel decelerates cubically onto a weighted or server-picked winner; the won slice cross-fades to accent and lifts into a reward card with a dashed copyable code box beside a tabular odds breakdown.

## API reference

Public properties and callbacks on `PrizeWheel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent color override for pointer, featured slice, charge ring, and winning highlight. |
| `ClaimedText` | `string` | `"Claimed"` | Label on the center hub once a single-spin wheel has been claimed. |
| `CodeAnnouncement` | `string` | `"Your code is {0}."` | Live announcement format appended when the winning slice has a code (`{0}` = spelled code). |
| `CopiedText` | `string` | `"Copied"` | Copy button copied label. |
| `CopyFailedText` | `string` | `"Copy failed"` | Copy button failure label. |
| `CopyText` | `string` | `"Copy code"` | Copy button idle label. |
| `Description` | `string` | `"Every slice is a reward you can use right away."` | Supporting copy under the heading. |
| `DriftSpeed` | `double` | `1` | Multiplier for idle drift before the first spin (default 1; 0 holds still). |
| `Duration` | `TimeSpan` | `TimeSpan` | Duration of a programmatic spin (Spin / SpinTo). Default 4.8s. |
| `HintText` | `string` | `"Drag the wheel and let go, or press and hold the hub."` | Gesture hint under the description. |
| `IsDriftPaused` | `bool` | `false` | Pauses the idle drift while keeping interactive/programmatic spins working. |
| `IsInteractive` | `bool` | `true` | Whether flicking, holding the hub, pressing Enter/Space, and "Spin again" are enabled. Default true. |
| `IsOddsVisible` | `bool` | `true` | Whether the odds table is shown inside the reward panel. Default true. |
| `IsPanelVisible` | `bool` | `true` | Whether the reward panel (idle copy, flying reward card, odds list) is shown beside/below the wheel. Default true. |
| `IsSingleSpin` | `bool` | `false` | Locks the wheel after one spin: hub reads ClaimedText and hides "Spin again" until ClearResult. |
| `Label` | `string` | `"Prize wheel"` | Accessible name of the wheel. Default "Prize wheel". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `OddsTitle` | `string` | `"Odds"` | Heading above the odds list. |
| `PointerLength` | `double` | `29` | Length of the pointer in the 400-unit drawing box. Default 29. |
| `RimWidth` | `double` | `16` | Width of the metallic rim in the 400-unit drawing box. Default 16. |
| `SizesByWeight` | `bool` | `true` | Whether slice angles are proportional to weights (true) or equal (false). Default true. |
| `SpinAgainText` | `string` | `"Spin again"` | Label on the reward card's replay button. |
| `SpinText` | `string` | `"Spin"` | Label shown on the center hub. Default "Spin". |
| `SpinningText` | `string` | `"Spinning"` | Live announcement when a spin begins. |
| `Title` | `string` | `"Try your luck"` | Heading beside the wheel before the first win. |
| `Turns` | `int` | `5` | Minimum full rotations for a programmatic spin (Spin / SpinTo). Default 5. |
| `WeakHintText` | `string` | `"Too gentle. Give it a quicker flick."` | Hint shown after a flick slower than 260 deg/s. |
| `WheelSize` | `double?` | `null` | Optional explicit wheel diameter in CSS pixels (e.g., 300 for compact wheel-only raffles). Null uses responsive sizing up to 480px. |
| `WonAnnouncement` | `string` | `"You won {0}."` | Live announcement format when a spin lands (`{0}` = prize label). |
| `Segments` | `IReadOnlyList<PrizeWheelSegment>?` | `null` | The slices clockwise from 12 o'clock (six to ten read best). |
| `OnCodeCopied` | `Action<PrizeWheelSegment>?` | `null` | Raised when the reward card's Copy button copies the won code. |
| `OnReady` | `Action<PrizeWheel>?` | `null` | Optional callback receiving the mounted PrizeWheel instance for imperative Spin, SpinTo, or ClearResult calls. |
| `OnSelectionChanged` | `Action<int, PrizeWheelSegment>?` | `null` | Raised when Result changes (to the winner on landing, or (-1, null) when cleared/restarted). |
| `OnSpinCompleted` | `Action<int, PrizeWheelSegment>?` | `null` | Raised when the wheel comes to rest on a winning slice. |
| `OnTicked` | `Action?` | `null` | Raised each time a rim peg crosses the top pointer. |
| `RandomSource` | `Func<double>?` | `null` | Optional deterministic random generator in [0, 1) (defaults to Shared). |
| `WinnerPicker` | `Func<IReadOnlyList<PrizeWheelSegment>, int>?` | `null` | Optional callback choosing the winning index on user gestures (e.g., server-determined draw). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the component root. |
| `Charge` | `double` | `not extracted` | Read-only charge state exposed by the component. |
| `DisplayHint` | `string` | `not extracted` | Read-only display hint state exposed by the component. |
| `Flap` | `double` | `not extracted` | Read-only flap state exposed by the component. |
| `Highlight` | `double` | `not extracted` | Read-only highlight state exposed by the component. |
| `IsCharging` | `bool` | `not extracted` | Read-only is charging state exposed by the component. |
| `IsClaimed` | `bool` | `not extracted` | Read-only is claimed state exposed by the component. |
| `IsSpinning` | `bool` | `not extracted` | Read-only is spinning state exposed by the component. |
| `Result` | `PrizeWheelSegment?` | `not extracted` | Read-only result state exposed by the component. |
| `ResultIndex` | `int` | `not extracted` | Read-only result index state exposed by the component. |
| `Rotation` | `double` | `not extracted` | Read-only rotation state exposed by the component. |
| `Ticks` | `int` | `not extracted` | Read-only ticks state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `PrizeWheelSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible name of the wheel. Default "Prize wheel". |
| `Code` | `string?` | `—` | Text data supplied by the consuming application. |
| `Weight` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Description` | `string?` | `—` | Supporting copy under the heading. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `IsFeatured` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Foreground` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `—` | Alias for Description matching official Arc's `Detail` property. |
| `Fill` | `Color?` | `—` | Alias for Color matching official Arc's `Fill` property. |

## Related

- [Orbit logos](/arc/orbit-logos): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](/arc/page-curl): Interactive corner-peeling page curl preview card.
- [Spoiler dust](/arc/spoiler-dust): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.

## Source

- `src/AwA.Arc.Special.Motion/Playful/PrizeWheel.cs`
- NuGet package: `AwAUI.Arc.Special`
