---
title: "Charge session"
summary: "EV/battery charging progress session readout with pulse."
---

<Demo name="ChargeSession" />

## When to use

`ChargeSession` — EV/battery charging progress session readout with pulse.

- Use when you need EV/battery charging progress session readout with pulse.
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

`ChargeSession` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `slider`.
- **ARIA attributes**: `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Live EV/device charging session card (Arc Charge session, 1:1 fidelity with `AwA.Arc.ChargeSession`): brushed-metal charger whose S-cable carries energy packets into a horizontal battery pack toward a draggable charge limit, paired with a tapering power curve with live dot, 2x2 tabular telemetry grid (Power, Energy added, Time to limit, Cost), responsive container breakpoints (wide / stacked / compact), and a fixed-width crossfading action button.
- **Performance**: All frame updates render imperatively via InvalidatePaint with zero DOM rebuilds.

## API reference

Public properties and callbacks on `ChargeSession`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent color override for the energy, fill, LED, travelled curve, and live point; null uses theme Accent. |
| `AccessibleLabel` | `string?` | `null` | The card's accessible name; null uses Title. |
| `Capacity` | `double?` | `null` | Optional usable battery capacity in kWh (official `AwA.Arc` alias overriding CapacityKwh). |
| `CapacityKwh` | `double` | `82` | Usable battery capacity in kWh (backwards-compatible property name). |
| `Currency` | `string` | `"USD"` | ISO 4217 code of the cost's currency (default `"USD"`). |
| `CurrencySymbol` | `string` | `"$"` | Legacy currency symbol override when set to a non-`"$"` value with default `"USD"`. |
| `IsPaused` | `bool` | `false` | Holds the session and the flow on their current frame. The limit and action button still work. |
| `Labels` | `ChargeSessionLabels` | `ChargeSessionLabels` | Label and localization strings consumed by the component. |
| `Limit` | `double` | `80` | Charge limit in whole percent, between MinLimit and 100. |
| `Locale` | `string` | `"en-US"` | Locale name used to format the cost and numbers (e.g. `"en-US"`, `"de-DE"`). |
| `Location` | `string` | `"Lantern Quay depot, 180 kW"` | The line under the title; empty hides it. |
| `MaxPower` | `double?` | `null` | Optional peak charging power in kW (official `AwA.Arc` alias overriding MaxPowerKw). |
| `MaxPowerKw` | `double` | `180` | Peak charging power in kW (backwards-compatible property name). |
| `MinLimit` | `double` | `50` | Lowest limit the marker can be set to, in percent (default 50). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override; null follows theme MotionLevel. |
| `Rate` | `decimal?` | `null` | Optional price per kWh (official `AwA.Arc` alias overriding RatePerKwh). |
| `RatePerKwh` | `decimal` | `0.39` | Price per kWh in the session currency (backwards-compatible property name). |
| `Speed` | `double` | `1` | Multiplies simulated time: at 1, one second on screen is 40 seconds of charging. 0 holds the session while packets flow. |
| `StartCharge` | `double` | `28` | State of charge in percent when a session starts, and where StartNewSession returns to. |
| `TaperAt` | `double` | `55` | State of charge in percent where power starts to taper toward full (default 55). |
| `Title` | `string` | `"Bay 6 rapid point"` | The charger or device name, shown as the card's heading. |
| `Width` | `double?` | `null` | Optional explicit card width in logical pixels (e.g. 520 stacked or 340 compact). |
| `LimitChanged` | `Action<ChargeSessionLimitChangedEventArgs>?` | `null` | Rich settled limit-changed callback matching official `AwA.Arc.ChargeSession.LimitChanged`. |
| `OnLimitChanged` | `Action<double>?` | `null` | Legacy settled limit-changed callback receiving the new limit in percent. |
| `OnReady` | `Action<ChargeSession>?` | `null` | Optional callback invoked on mount with this live instance for imperative control. |
| `OnStateChanged` | `Action<ChargeSessionState>?` | `null` | Legacy state-changed callback receiving the new ChargeSessionState. |
| `PowerCurve` | `Func<double, double>?` | `null` | Optional custom charge curve mapping state of charge (0..1) to power share (0..1). |
| `StateChanged` | `Action<ChargeSessionStateChangedEventArgs>?` | `null` | Rich state-changed callback matching official `AwA.Arc.ChargeSession.StateChanged`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Charge` | `double` | `not extracted` | Read-only charge state exposed by the component. |
| `Cost` | `decimal` | `not extracted` | Read-only cost state exposed by the component. |
| `CurrentLimit` | `double` | `not extracted` | Read-only current limit state exposed by the component. |
| `EnergyAdded` | `double` | `not extracted` | Read-only energy added state exposed by the component. |
| `MinutesToLimit` | `double?` | `not extracted` | Read-only minutes to limit state exposed by the component. |
| `Power` | `double` | `not extracted` | Read-only power state exposed by the component. |
| `State` | `ChargeSessionState` | `not extracted` | Read-only state state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ChargeSessionDetail` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Charge` | `double` | `—` | Numeric value supplied by the consuming application. |
| `EnergyAdded` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Cost` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `Limit` | `double` | `—` | The settled limit in percent. |

### `ChargeSessionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Charging` | `string` | `—` | The status line while charging. |
| `Stopped` | `string` | `—` | The status line after Stop. |
| `Complete` | `string` | `—` | The status line once the limit is reached. |
| `Stop` | `string` | `—` | The action button while charging. |
| `Resume` | `string` | `—` | The action button after Stop. |
| `NewSession` | `string` | `—` | The action button once the limit is reached. |
| `CurveTitle` | `string` | `—` | The heading over the curve, also its accessible name. |
| `CurveReading` | `Func<string, string, string>` | `—` | The reading beside the curve heading: power and charge, "150 kW at 40%". |
| `Percent` | `Func<string, string>` | `—` | A percentage: the whole number, "80%". |
| `Power` | `Func<string, string>` | `—` | A power: the number, "150 kW". |
| `Energy` | `Func<string, string>` | `—` | An energy: the number with one decimal, "22.8 kWh". |
| `PowerStat` | `string` | `—` | The power stat's name. |
| `EnergyStat` | `string` | `—` | The energy stat's name. |
| `TimeStat` | `Func<string, string>` | `—` | The time stat's name: the limit, "Time to 80%". |
| `CostStat` | `string` | `—` | The cost stat's name. |
| `TimePaused` | `string` | `—` | The time stat while stopped. |
| `TimeDone` | `string` | `—` | The time stat once the limit is reached. |
| `Time` | `Func<double, string>` | `—` | The time stat while charging: minutes at full power, "Under 1 min", "23 min", "1 h 05 min". |
| `Remaining` | `Func<double, string>` | `—` | The time left in words for the limit's value text and announcement. |
| `Hint` | `string` | `—` | The hint under the card, which also describes the limit marker. |

### `ChargeSessionLimitChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Limit` | `double` | `—` | The settled limit in percent. |

### `ChargeSessionState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Charging` | `0` | The status line while charging. |
| `Stopped` | `1` | The status line after Stop. |
| `Complete` | `2` | The status line once the limit is reached. |
| `Tapering` | `3` | Legacy compatibility value (not produced by the live session state machine). |
| `Paused` | `4` | Legacy compatibility value (see Stopped). |

### `ChargeSessionStateChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `State` | `ChargeSessionState` | `—` | The new state. |
| `PreviousState` | `ChargeSessionState` | `—` | The state before the change. |
| `IsNewSession` | `bool` | `—` | Whether a new session started (charge back to the start, energy and cost back to zero). |
| `Detail` | `ChargeSessionDetail` | `—` | Charge, energy, cost and limit at the moment of the change. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Dot matrix loader](/arc/dot-matrix-loader): Animated LED dot-matrix progress pattern loader.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/ChargeSession.cs`
- NuGet package: `AwAUI.Arc.Special`
