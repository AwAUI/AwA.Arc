---
title: "Ruler slider"
summary: "Precision horizontal ruler-tape slider with fixed center needle, flick inertia coasting, tap-to-glide, and rolling odometer readout."
---

<Demo name="Height" />

## When to use

`RulerSlider` sets a single numeric measurement by sliding a graduated ruler tape horizontally beneath a fixed center accent needle. Because the tape can span far more ticks than fit inside the viewport at once, users gain fine local precision over wide ranges while a rolling odometer readout above the ruler displays the live value and unit.

- **Body measurements in health or onboarding flows**: pick height (`120–220 cm`) or weight (`30–150 kg`) with natural touch/drag precision where a standard form input feels cramped.
- **Budget, loan, or target amount dials**: step smoothly through wide monetary spans (`$0–$5,000` in `$50` increments) with labelled major ticks.
- **Camera, audio, and lens calibration**: adjust focal length, color temperature, or angle (`°`) with clear visual scale divisions.
- **Touch and trackpad scrubbing**: use horizontal wheel scrolling, flick inertia, tap-to-glide, or double-click reset to `DefaultValue`.

## When not to use

- **Settings where relative position across the whole track matters**: use [Slider](/arc/slider) or [Elastic slider](/arc/elastic-slider) so the full `[Min, Max]` span remains visible at once.
- **Selecting a lower and upper bound**: use [Lens range](/arc/lens-range) or [Range histogram slider](/arc/range-histogram-slider).
- **Exact keyboard-entered numbers**: use [Number field](/arc/number-field) when users already know the exact value and prefer typing digits directly.
- **Ultra-compact table cells or dense rows**: use [Scrub input](/arc/scrub-input) or [Slider](/arc/slider) instead of a 72 px ruler viewport with header readout.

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

### Declarative `.awaui`

```xml
@using AwA.Arc

<RulerSlider Label="Height"
             Unit="cm"
             Minimum="120"
             Maximum="220"
             Value="@_height.Value"
             ValueChanged="v => _height.Value = v"
             ValueCommitted="v => SaveHeight(v)" />

@code {
    readonly State<double> _height = new(172);
    void SaveHeight(double v) { }
}
```

### Programmatic C#

```csharp
var weightRuler = new RulerSlider
{
    Label = "Body weight",
    Unit = "kg",
    Minimum = 30,
    Maximum = 150,
    SmallChange = 0.5,
    MajorEvery = 10,
    TickSpacing = 14f,
    DefaultValue = 72.5,
    ShowStepButtons = true,
    ValueChanged = w => PreviewWeight(w),
    ValueCommitted = w => SaveWeight(w),
};
```

### Anatomy

1. **Label & rolling readout**: Centered `13px` `Label` above a `DrawingSurface`-rendered odometer readout (`32px` tall) with optional `Unit` suffix and optional `−` / `+` stepper buttons (`ShowStepButtons`).
2. **Ruler viewport**: A `72px` tall bordered container (`rounded-control`) with `role="slider"` and edge fade masks so the tape reads as continuous beyond the viewport.
3. **Sliding tape & center needle**: Minor, half-height midpoint (when `MajorEvery` is even), and labelled major ticks rendered on `DrawingSurface` sliding 1:1 beneath a fixed center accent needle.

### Steps, ticks and spacing

`SmallChange` (alias `Step`, default `1`) defines the value of one small tick, and the tape always settles onto a tick. `MajorEvery` (default `10`) sets how many small ticks sit between labelled major ticks—even values automatically render a taller midpoint tick halfway between majors. `TickSpacing` (default `10` px) controls the pixel distance between adjacent small ticks; widening it gives finer drag control.

<Demo name="Steps, ticks and spacing" />

### Formatting

`ValueFormatter` formats the rolling readout, major tick labels, and spoken accessibility text (`aria-valuetext`). Digits inside the formatted string still roll smoothly per column while surrounding characters such as `"$"` remain anchored. When `ValueFormatter` is unset, major tick labels show only the decimal precision needed by `Step * MajorEvery`.

<Demo name="Formatting" />

### Disabled

Setting `Disabled = true` renders the ruler at 50% opacity, blocks pointer dragging, horizontal wheel scrubbing, stepper buttons, and keyboard stepping, and removes the viewport from the tab order.

<Demo name="Disabled" />

## Motion

- The tape tracks pointer drags 1:1, stretches up to 44 px past either end with iOS-style rubber-band resistance, and returns on a spring (`0.5 s`, bounce `0.1`) inheriting release velocity.
- Flicking coasts exponentially (`0.42 s` projection, `260 ms` decay) onto the nearest landing tick while `ValueChanged` fires for every tick passing the center needle and `ValueCommitted` fires once the tape settles.
- Tapping anywhere on the tape glides smoothly to that tick; double-clicking within `DefaultValue` distance resets to `DefaultValue`; horizontal wheel deltas (`|DeltaX| > |DeltaY|`) scrub smoothly and settle onto a tick.
- Each digit in the odometer readout slides vertically (`240 ms`) and digit columns open/close smoothly.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs inertia coasting, overscroll rubber-banding, and digit rolling via `UIClock`; **Reduced** and **Off** snap directly to target values without coasting or overscroll.

## Accessibility and keyboard

- The ruler viewport exposes `role="slider"`, `aria-label` (from `Label` or `"Ruler slider"`), `aria-orientation="horizontal"`, `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext` (combining the formatted value and `Unit`, e.g. `"172 cm"`).
- The visual readout surface is marked `aria-hidden="true"`, and optional `ShowStepButtons` expose `"Decrement"` and `"Increment"` buttons.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowRight` / `ArrowUp` | Increases the value by one small tick (`Step` / `SmallChange`) and glides the tape. |
| `ArrowLeft` / `ArrowDown` | Decreases the value by one small tick (`Step` / `SmallChange`) and glides the tape. |
| `Shift+Arrow` / `PageUp` / `PageDown` | Steps by `LargeChange` / `LargeStep` (defaults to `Step * MajorEvery`, one labelled major interval). |
| `Home` / `End` | Glides directly to `Min` (`Minimum`) or `Max` (`Maximum`). |

## API reference

Public properties and callbacks on `RulerSlider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | Controlled numeric value; omit for uncontrolled mode. |
| `DefaultValue` | `double?` | `null` | Initial uncontrolled value (also used as the double-click reset target). |
| `ValueChanged` | `Action<double>?` | `null` | Fires for every tick passing under the center needle during drag, coast, tap, wheel, or keys. |
| `ValueCommitted` | `Action<double>?` | `null` | Fires once the tape settles after a drag or flick, and immediately on tap, wheel settle, or key press. |
| `Min` | `double` | `0` | Minimum bound on the ruler scale. |
| `Minimum` | `double` | `0` | Alias for `Min`. |
| `Max` | `double` | `100` | Maximum bound on the ruler scale. |
| `Maximum` | `double` | `100` | Alias for `Max`. |
| `Step` | `double` | `1` | Value increment represented by one small tick. |
| `SmallChange` | `double` | `1` | Alias for `Step`. |
| `LargeChange` | `double?` | `null` | Step used by `Shift+Arrow` and `PageUp`/`PageDown` (defaults to `Step * MajorEvery`). |
| `LargeStep` | `double?` | `null` | Alias for `LargeChange`. |
| `MajorEvery` | `int` | `10` | Small ticks between labelled major ticks (even values add a half-height midpoint tick). |
| `TickSpacing` | `float` | `10` | Logical pixels between adjacent small ticks (`1–64`); larger spacing increases precision. |
| `Label` | `string?` | `null` | Centered header label above the readout; also serves as the slider's accessible name. |
| `Unit` | `string?` | `null` | Optional unit suffix shown after the readout and spoken in `aria-valuetext` (e.g. `"cm"`, `"kg"`). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats the rolling readout, major tick labels, and accessible value text while preserving digit roll. |
| `ShowStepButtons` | `bool` | `false` | Displays subtle `−` / `+` stepper buttons flanking the readout when true. |
| `Disabled` | `bool` | `false` | Renders at 50% opacity, blocks pointer/wheel/key input, and removes from tab order. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Slider](/arc/slider): Compact full-range track slider for forms and dense settings rows.
- [Elastic slider](/arc/elastic-slider): Single-value slider with rubber-band overscroll and magnetic detents.
- [Range histogram slider](/arc/range-histogram-slider): Dual-thumb range filter over a live data histogram.
- [Number field](/arc/number-field): Exact numeric input with keyboard entry and steppers.
- [Scrub input](/arc/scrub-input): Compact inline numeric input with label scrubbing.

## Source

- `src/AwA.Arc.Primitives/Sliders/RulerSlider.cs`
- NuGet package: `AwAUI.Arc`
