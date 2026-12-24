---
title: "Charge session"
summary: "A live charging session card: energy packets travel from a brushed-metal charger along the cable into a battery pack that fills toward a draggable limit while power, energy, time, and cost update."
---

<Demo name="ChargeSession" />

## When to use

`ChargeSession` presents one charging session in real time. A brushed-metal charger connects via its S-curve cable to a horizontal battery pack. Small packets of energy leave the charger, flow down the cable through the cells, and land on the fill front, brightening it slightly on arrival. The battery fills toward a draggable charge limit shared by both the pack and the tapering power curve below it, while a live dot rides along the curve and power, energy added, time to limit, and cost update every frame.

- **EV and fleet apps** showing an active session where drivers or dispatchers can adjust the target charge limit.
- **Operator consoles** monitoring live power, energy delivered, remaining time, and accrued cost for a single bay or vehicle.
- **Product and landing pages** demonstrating how a charging network presents taper behavior, ETA, and localized pricing.
- **Any rechargeable hardware session** (laptop docks, micromobility bays, portable power stations) with a start percentage, target limit, and tariff.

## When not to use

- **A static quota or single percentage without a live session**: use [Progress](/arc/progress) or [Usage meter](/arc/usage-meter).
- **One instantaneous metric without session simulation**: use [Gauge](/arc/gauge) or [Metric card](/arc/metric-card).
- **Comparing many bays or vehicles simultaneously**: use [Table](/arc/table); each `ChargeSession` runs its own simulation loop.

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

With default properties, the card simulates a rapid charger (`"Bay 6 rapid point"`, `82` kWh capacity, `180` kW peak) charging from `28%` toward an `80%` limit at `$0.39/kWh`. Customize `Capacity` (or `CapacityKwh`), `MaxPower` (or `MaxPowerKw`), `StartCharge`, `Limit`, `Rate` (or `RatePerKwh`), `Currency`, and `Locale`. `LimitChanged` fires `350 ms` after the last drag or key adjustment settles so you only persist final limits to your backend.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<ChargeSession Title="Bay 12, depot charger"
               Location="North yard, 350 kW"
               Capacity="98"
               MaxPower="350"
               StartCharge="22"
               Limit="85"
               Rate="0.38m"
               Currency="EUR"
               Locale="de-DE" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var sessionCard = new ChargeSession
{
    Title = "Bay 12, depot charger",
    Location = "North yard, 350 kW",
    Capacity = 98,
    MaxPower = 350,
    StartCharge = 22,
    Limit = 85,
    Rate = 0.38m,
    Currency = "EUR",
    Locale = "de-DE",
    LimitChanged = e => api.SetChargeLimit("bay-12", e.Limit),
    StateChanged = e =>
    {
        if (e.State == ChargeSessionState.Stopped)
        {
            api.StopSession("bay-12", e.Detail.EnergyAdded, e.Detail.Cost);
        }
    },
};
```

### Anatomy and states

1. **Header**: `Title` and optional `Location` on the left; large tabular `Charge` percentage over the state icon and status label on the right.
2. **Scene**: charger housing with status LED, glowing S-cable, plug nub, and 10-cell battery pack with fill front, limit tint, and flowing packets.
3. **Limit marker**: pill handle with a `64 × 44` hit target on a thin stem along the pack.
4. **Charge curve**: power vs. state-of-charge plot (`0%..100%`) with full/half power guides, shaded session area, live dot, and dashed limit line.
5. **Stats**: `2 × 2` tabular telemetry grid (`Power`, `Energy added`, `Time to {Limit}%`, `Cost`).
6. **Footer**: interaction hint and fixed-width crossfading action button (`Stop charging`, `Resume charging`, or `Start new session`).

| State | Header | Time stat | Button | Flow |
| --- | --- | --- | --- | --- |
| `Charging` | Accent lightning + `"Charging"` | Minutes at full power (`"23 min"`, `"1 h 05 min"`, `"Under 1 min"`) | Outline, Stop charging | Packets travel; LED and cable core glow |
| `Stopped` | Square + `"Stopped"` | `"Paused"` | Solid, Resume charging | Power drains over ~1 s; in-flight packets land; dot drops to baseline |
| `Complete` | Full battery + `"Limit reached"` | `"Done"` | Solid, Start new session | Same drain behavior; charge holds at `Limit` |

### Dragging the limit and controlling the simulation

Press anywhere on the battery pack or power curve to jump and drag the limit between `MinLimit` (`50%` default) and `100%` with 1:1 pointer tracking. Lowering `Limit` to or below `Charge` while charging completes the session immediately; raising it above `Charge` after `Complete` resumes charging; dragging while `Stopped` moves the marker without resuming.

Because the card runs an internal simulation (`1` screen second = `40` simulated charging seconds at `Speed = 1`), tune `Speed` (`0` holds charge steady while packets continue flowing), `IsPaused` (freezes simulation and flow on the current frame), `TaperAt`, or `PowerCurve` (`Func<double, double>?`), or drive transitions imperatively via `Stop()`, `Resume()`, `StartNewSession()`, and `SetLimit(double)` from `OnReady`.

### Best practices

- Supply accurate `Capacity`, `MaxPower`, and `TaperAt` values because `MinutesToLimit`, `EnergyAdded`, and `Cost` integrate directly from them.
- Persist changes from `LimitChanged` (debounced 350 ms) rather than on every intermediate drag frame.
- Use `AccentColor` sparingly to match an energy brand color without compromising contrast across Light and Dark tokens.

## Motion

- One `UIClock`-driven frame loop advances simulated charge, packet kinematics along the cable, availability ramp/drain (`0.38 s` rise, `0.24 s` drain), pill hold scale (`1.08` spring), and button crossfades (`160 ms`) with zero DOM rebuilds.
- Packets ease out of the charger every ~0.22 s at peak power, cruise along arc-length distance, slow near the fill front, and brighten the front line for ~0.5 s on arrival.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevel`): **Full** runs full simulation and packet flow; **Reduced** pauses time progression, spaces packets evenly along the cable, and pulses opacity every `1.8 s` while charging; **Off** holds static evenly spaced packets without breathing.

## Accessibility and keyboard

- Root exposes `role="group"` named by `AccessibleLabel ?? Title`.
- The limit handle exposes `role="slider"` with `aria-valuemin` (`MinLimit`), `aria-valuemax` (`100`), `aria-valuenow`, and `aria-valuetext` (e.g., `"Charge limit 80%, about 23 minutes to go"`).
- State transitions and settled limit edits append polite live announcements (`Announcements`), while the scene and curve surfaces carry `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the charge limit slider and the footer action button. |
| `ArrowLeft` / `ArrowDown` on slider | Lowers `Limit` by `1%`. |
| `ArrowRight` / `ArrowUp` on slider | Raises `Limit` by `1%`. |
| `PageDown` / `PageUp` (or `Shift` + arrow) | Lowers or raises `Limit` by `10%`. |
| `Home` / `End` | Jumps `Limit` to `MinLimit` or `100%`. |
| `Enter` / `Space` on action button | Stops, resumes, or starts a new session. |

## Responsive and performance notes

- Container-aware breakpoints adapt automatically to the card's own width (`Width` or measured host): side-by-side curve and stats at `>= 640 px`, stacked below `640 px`, and compact (`16 px` padding, full-width button) at `<= 420 px`.
- All graphics render on `DrawingSurface` elements via `InvalidatePaint()` with zero per-frame DOM rebuilds.

## API reference

Public properties, callbacks, methods, and read-only state on `ChargeSession`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Bay 6 rapid point"` | Charger or device name shown as the card heading. |
| `Location` | `string` | `"Lantern Quay depot, 180 kW"` | Subtitle line below the title; empty hides it. |
| `AccessibleLabel` | `string?` | `null` | Card accessible name; `null` uses `Title`. |
| `Capacity` | `double?` | `null` | Usable battery capacity in kWh (overrides `CapacityKwh` when set). |
| `CapacityKwh` | `double` | `82` | Usable battery capacity in kWh when `Capacity` is `null`. |
| `MaxPower` | `double?` | `null` | Peak charging power in kW (overrides `MaxPowerKw` when set). |
| `MaxPowerKw` | `double` | `180` | Peak charging power in kW when `MaxPower` is `null`. |
| `StartCharge` | `double` | `28` | Initial state of charge (%) and reset target for `StartNewSession()`. |
| `Limit` | `double` | `80` | Target charge limit in whole percent (`MinLimit..100`). |
| `MinLimit` | `double` | `50` | Minimum allowed charge limit in percent. |
| `TaperAt` | `double` | `55` | State of charge (%) where power begins tapering toward `100%`. |
| `Rate` | `decimal?` | `null` | Price per kWh in `Currency` (overrides `RatePerKwh` when set). |
| `RatePerKwh` | `decimal` | `0.39` | Price per kWh when `Rate` is `null`. |
| `Currency` | `string` | `"USD"` | ISO 4217 currency code for formatting cost. |
| `CurrencySymbol` | `string` | `"$"` | Legacy symbol override when non-`"$"` and `Currency` is `"USD"`. |
| `Locale` | `string` | `"en-US"` | Locale identifier used to format numbers and currency (e.g. `"de-DE"`). |
| `Speed` | `double` | `1` | Simulated time multiplier (`1` = 40 s/s; `0` holds charge while packets flow). |
| `IsPaused` | `bool` | `false` | Freezes simulation and packet flow on the current frame; limit and button stay active. |
| `AccentColor` | `Color?` | `null` | Optional accent color override for fill, packets, LED, cable, and curve; `null` uses theme accent. |
| `PowerCurve` | `Func<double, double>?` | `null` | Custom charge curve mapping state of charge (`0..1`) to power share (`0..1`). |
| `Labels` | `ChargeSessionLabels` | `ChargeSessionLabels` | Localized labels and number-formatting callbacks. |
| `Width` | `double?` | `null` | Optional explicit card width in logical pixels (e.g. `520` stacked or `340` compact). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override; `null` follows `ArcThemeManager`. |
| `StateChanged` | `Action<ChargeSessionStateChangedEventArgs>?` | `null` | Invoked on stop, resume, completion, or new session with `Detail`. |
| `OnStateChanged` | `Action<ChargeSessionState>?` | `null` | Shorthand callback receiving the new `ChargeSessionState`. |
| `LimitChanged` | `Action<ChargeSessionLimitChangedEventArgs>?` | `null` | Invoked 350 ms after the last limit change settles. |
| `OnLimitChanged` | `Action<double>?` | `null` | Shorthand callback receiving the settled limit in percent. |
| `OnReady` | `Action<ChargeSession>?` | `null` | Invoked on mount so callers can call `Stop()`, `Resume()`, `StartNewSession()`, or `SetLimit()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `State` | `ChargeSessionState` | `Charging` | Read-only current session state. |
| `Charge` | `double` | `28` | Read-only current state of charge in percent (rounded to 0.1). |
| `Power` | `double` | `0` | Read-only current charging power in whole kW. |
| `EnergyAdded` | `double` | `0` | Read-only energy delivered in kWh (rounded to 0.1). |
| `Cost` | `decimal` | `0` | Read-only accrued cost rounded to currency precision. |
| `MinutesToLimit` | `double?` | `—` | Read-only estimated minutes to reach `Limit`; `null` while stopped or complete. |
| `CurrentLimit` | `double` | `80` | Read-only coerced limit currently applied by the simulation model. |

## Supporting types

### `ChargeSessionState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Charging` | `0` | Active charging state; packets flow and power ramps toward the curve value. |
| `Stopped` | `1` | Paused/stopped by user or `Stop()`; power drains and awaits `Resume()`. |
| `Complete` | `2` | Charge reached `Limit`; holds steady until `Limit` rises or `StartNewSession()` runs. |
| `Tapering` | `3` | Legacy compatibility enum member (not emitted by the live state machine). |
| `Paused` | `4` | Legacy compatibility enum member (see `Stopped`). |

### `ChargeSessionDetail` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Charge` | `double` | `—` | State of charge (%) at the moment of the state change. |
| `EnergyAdded` | `double` | `—` | Total energy added (kWh) at the moment of the state change. |
| `Cost` | `decimal` | `—` | Total session cost at the moment of the state change. |
| `Limit` | `double` | `—` | Active charge limit (%) at the moment of the state change. |

### `ChargeSessionStateChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `State` | `ChargeSessionState` | `—` | The new session state. |
| `PreviousState` | `ChargeSessionState` | `—` | The state prior to the transition. |
| `IsNewSession` | `bool` | `—` | `true` when `StartNewSession()` reset charge to `StartCharge`, energy and cost to zero. |
| `Detail` | `ChargeSessionDetail` | `—` | Telemetry snapshot at the moment of the transition. |

### `ChargeSessionLimitChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Limit` | `double` | `—` | The settled charge limit in whole percent. |

### `ChargeSessionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Charging` | `string` | `"Charging"` | Header status text while charging. |
| `Stopped` | `string` | `"Stopped"` | Header status text after stopping. |
| `Complete` | `string` | `"Limit reached"` | Header status text once `Limit` is reached. |
| `Stop` | `string` | `"Stop charging"` | Action button label while charging. |
| `Resume` | `string` | `"Resume charging"` | Action button label while stopped. |
| `NewSession` | `string` | `"Start new session"` | Action button label once complete. |
| `CurveTitle` | `string` | `"Charge curve"` | Heading above the tapering power chart. |
| `CurveReading` | `Func<string, string, string>` | `"{0} at {1}"` | Formats power and charge beside the curve heading (e.g. `"150 kW at 40%"`). |
| `Percent` | `Func<string, string>` | `"{0}%"` | Formats a percentage readout. |
| `Power` | `Func<string, string>` | `"{0} kW"` | Formats a power readout. |
| `Energy` | `Func<string, string>` | `"{0} kWh"` | Formats an energy readout. |
| `PowerStat` | `string` | `"Power"` | Label for the power stat cell. |
| `EnergyStat` | `string` | `"Energy added"` | Label for the energy stat cell. |
| `TimeStat` | `Func<string, string>` | `"Time to {0}"` | Label for the time stat cell (e.g. `"Time to 80%"`). |
| `CostStat` | `string` | `"Cost"` | Label for the cost stat cell. |
| `TimePaused` | `string` | `"Paused"` | Time stat value while stopped. |
| `TimeDone` | `string` | `"Done"` | Time stat value once complete. |
| `Time` | `Func<double, string>` | `—` | Formats remaining minutes while charging (e.g. `"Under 1 min"`, `"23 min"`, `"1 h 05 min"`). |
| `Remaining` | `Func<double, string>` | `—` | Formats remaining time words for `aria-valuetext` and announcements. |
| `Hint` | `string` | `—` | Footer hint describing how to adjust the charge limit. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full simulated charging progression, flowing packets, and spring interactions. |
| `Reduced` | `1` | Reduced motion: holds values steady and pulses static packet opacity while charging. |
| `Off` | `2` | Disables motion and displays static packets without pulsing. |

## Related

- [Progress](/arc/progress): Linear progress bar for static percentages or known completion ratios.
- [Gauge](/arc/gauge): Single radial readout for instantaneous power or utilization.
- [Usage meter](/arc/usage-meter): Quota and resource consumption bar without a live simulation.
- [Dot matrix loader](/arc/dot-matrix-loader): Animated dot-grid progress indicator for indeterminate and determinate tasks.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/ChargeSession.cs`
- NuGet package: `AwAUI.Arc.Special`
