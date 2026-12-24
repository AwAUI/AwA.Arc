---
title: "Lens range"
summary: "Dual-thumb dock-magnified tick range slider with magnetic reference stops, trailing springs, and fusing value bubbles."
---

<Demo name="Annual salary" />

## When to use

`LensRange` selects a lower and upper numeric bound along a fine tick scale where domain landmarks matter. As each thumb moves, nearby ticks swell and part smoothly like a dock fisheye lens, optional `Presets` exert gentle magnetic pull into exact benchmark values, and floating value bubbles trail each thumb on springs—fusing cleanly into one combined pill whenever the two bounds draw close.

- **Salary and compensation band filters**: pair `Presets` such as `"Entry"`, `"Median"`, and `"Top quarter"` so recruiters can snap to benchmarks or adjust continuously between them.
- **Budget, loan, and pricing tiers**: keep exact endpoints readable above the thumbs at all times without label collisions.
- **Quiet hours, temperature, or tolerance windows**: handle narrow ranges effortlessly thanks to automatic bubble fusion when thumb pills meet.
- **Threshold and capacity bands**: highlight in-range ticks with `AccentColor` (or `ControlOn`) to separate active intervals from the surrounding scale.

## When not to use

- **Ranges backed by a real dataset distribution**: use [Range histogram slider](/arc/range-histogram-slider) so users see where records cluster behind the track.
- **Single-value selection**: use [Slider](/arc/slider), [Elastic slider](/arc/elastic-slider), or [Ruler slider](/arc/ruler-slider).
- **Exact keyboard-entered numeric bounds**: use [Number field](/arc/number-field).
- **Panning a fixed-width window over a time-series chart**: use [Window range](/arc/window-range).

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

<LensRange Label="Annual salary"
           Minimum="30000"
           Maximum="180000"
           Step="2500"
           RangeStart="@_minSalary.Value"
           RangeEnd="@_maxSalary.Value"
           MinStepsBetweenThumbs="2"
           Presets="_presets"
           ValueFormatter="v => $\"€{v / 1000.0:0.#}k\""
           OnValueChanged="(lo, hi) => { _minSalary.Value = lo; _maxSalary.Value = hi; }" />

@code {
    readonly State<double> _minSalary = new(55_000);
    readonly State<double> _maxSalary = new(125_000);
    readonly LensRangePreset[] _presets =
    [
        new(45_000, "Entry"),
        new(85_000, "Median"),
        new(135_000, "Top quarter"),
    ];
}
```

### Programmatic C#

```csharp
var quietHours = new LensRange
{
    Label = "Quiet hours",
    Minimum = 0,
    Maximum = 24,
    Step = 1,
    DefaultStart = 9,
    DefaultEnd = 18,
    MagnetRadius = 16,
    ValueFormatter = h => $"{h:00}:00",
    Presets =
    [
        new LensRangePreset(6, "Dawn"),
        new LensRangePreset(12, "Noon"),
        new LensRangePreset(18, "Dusk"),
    ],
    OnValueCommitted = (start, end) => SaveQuietHours(start, end),
};
```

### Anatomy

1. **Label** (`Label`): Visible heading above the scale (`text-sm font-medium`); setting it to `null` or `""` collapses the header row (`data-headerless="true"`).
2. **Floating value bubbles**: High-contrast pills trailing each thumb on damped springs with pointer tails and tabular numbers.
3. **Dock-magnified tick scale**: Evenly spaced minor and major ticks rendered on `DrawingSurface` (~7 px spacing when `TickCount` is not explicitly set). Ticks inside `[RangeStart, RangeEnd]` adopt `AccentColor` (or `ControlOn`) and swell smoothly under each thumb.
4. **Capsule thumbs**: Two focusable slider handles (`role="slider"`) with generous touch/pointer hit targets.
5. **Magnetic preset stops** (`Presets`): Reference dots beneath the baseline paired with anti-overlap clickable buttons (`LensRangePreset(value, label)`) or quick-select range chips (`LensRangePreset(label, start, end)`).

### Fused bubbles

When the horizontal gap between the lower and upper bubble edges drops below 8 px, the two pills grow a center bridge and fuse smoothly into a single combined range pill (`"{start} – {end}"`, `data-fused="true"`). Pulling them past 12 px splits them back apart with hysteresis to prevent threshold flicker.

<Demo name="Fused bubbles" />

### Custom formatting & disabled state

Pass any `Func<double, string>` to `ValueFormatter` to customize both the floating bubbles and accessible `aria-valuetext` (for instance, `h => $"{h:00}:00"` for hours of the day). Set `MagnetRadius <= 0` to keep clickable preset stops without magnetic pull, `MinStepsBetweenThumbs` to enforce a minimum gap in `Step` increments, or `Disabled = true` to lock thumbs and presets at 50% opacity. Call `SetRange(start, end)` to update both bounds atomically.

<Demo name="Custom formatting & disabled state" />

## Motion

- Coupled 240 Hz springs driven through `UIClock` directly on `DrawingSurface` (zero per-frame DOM rebuilds) animate thumb glides, lens magnification (`0.28` at rest, `0.68` on hover/focus, `1.0` while dragged), trailing bubble positions, pill widths, bubble fusion, and preset dot pulses.
- Dragging within `MagnetRadius` (default `16` px) applies nonlinear breakaway resistance before releasing from a magnetic preset stop.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays all springs, lens swelling, and limit bumps; **Reduced** and **Off** jump thumbs, lens heights, and fused pills immediately.

## Accessibility and keyboard

- Each thumb renders as a focusable `<button role="slider">` named `"{Label}, minimum"` and `"{Label}, maximum"` (customizable via `MinThumbLabel` and `MaxThumbLabel`) with dynamic `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and formatted `aria-valuetext`.
- Each magnetic preset renders as a focusable button labeled `"{Preset.Label}, {FormattedValue}"`.
- Focus rings appear on keyboard navigation without remaining after pointer clicks.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the lower thumb, upper thumb, and preset buttons. |
| `ArrowRight` / `ArrowUp` | Increases the focused thumb by `Step` and triggers `OnValueCommitted`. |
| `ArrowLeft` / `ArrowDown` | Decreases the focused thumb by `Step` and triggers `OnValueCommitted`. |
| `Shift+Arrow` / `PageUp` / `PageDown` | Moves the focused thumb by `LargeStep` (defaults to 1/10 of span snapped to `Step`). |
| `Home` / `End` | Moves the focused thumb to its lowest or highest reachable bound (respecting the opposite thumb and `MinStepsBetweenThumbs`). |
| `Enter` / `Space` (preset button) | Moves the nearest thumb directly to that preset stop and commits the range. |

## API reference

Public properties, methods, and callbacks on `LensRange`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `"Range"` | Visible label above the scale; set `null` or `""` to collapse the header row. |
| `Min` | `double` | `0` | Lowest numeric value on the scale. |
| `Minimum` | `double` | `0` | Alias for `Min`. |
| `Max` | `double` | `100` | Highest numeric value on the scale. |
| `Maximum` | `double` | `100` | Alias for `Max`. |
| `Step` | `double` | `1` | Step increment values snap to, counted from `Min`. |
| `LargeStep` | `double?` | `null` | Distance moved by `Shift+Arrow`, `PageUp`, and `PageDown` (defaults to 1/10 of span). |
| `MinStepsBetweenThumbs` | `int` | `0` | Minimum enforced separation between thumbs in `Step` increments. |
| `RangeStart` | `double?` | `null` | Controlled lower bound of the selected range (`null` for uncontrolled). |
| `RangeEnd` | `double?` | `null` | Controlled upper bound of the selected range (`null` for uncontrolled). |
| `DefaultStart` | `double` | `25` | Initial lower bound in uncontrolled mode (defaults to 25% of span snapped to `Step`). |
| `DefaultEnd` | `double` | `75` | Initial upper bound in uncontrolled mode (defaults to 75% of span snapped to `Step`). |
| `Presets` | `IReadOnlyList<LensRangePreset>?` | `null` | Single-value magnetic stops `(value, label)` or quick-select range presets `(label, start, end)`. |
| `MagnetRadius` | `double` | `16` | Horizontal magnetic pull radius in logical px (`<= 0` disables magnetic pull). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats floating bubble readouts and accessible `aria-valuetext`. |
| `MinThumbLabel` | `string?` | `null` | Accessible name override for the lower thumb (defaults to `"{Label}, minimum"`). |
| `MaxThumbLabel` | `string?` | `null` | Accessible name override for the upper thumb (defaults to `"{Label}, maximum"`). |
| `AccentColor` | `Color?` | `null` | Optional override for in-range ticks and held preset dots (defaults to `ControlOn`). |
| `TickCount` | `int` | `41` | Optional explicit tick count; when unset, adapts responsively to track width (~7 px spacing). |
| `Disabled` | `bool` | `false` | Disables pointer dragging, keyboard stepping, and preset activation. |
| `OnValueChanged` | `Action<double, double>?` | `null` | Invoked whenever either bound changes during drag, keyboard input, preset activation, or `SetRange`. |
| `OnValueCommitted` | `Action<double, double>?` | `null` | Invoked once on drag release, value-changing key press, or preset activation. |
| `RangeChanged` | `Action<double, double>?` | `null` | Backwards-compatible alias for `OnValueChanged`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

**Public method**: `SetRange(double start, double end)` atomically normalizes, clamps, and applies both bounds with spring animation.

## Supporting types

### `LensRangePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Short label displayed beneath the magnetic stop dot or on the range preset chip. |
| `Value` | `double` | `—` | Exact numeric value for single-value magnetic stops (or midpoint for range presets). |
| `Start` | `double` | `—` | Lower bound for range presets (equals `Value` for single-value stops). |
| `End` | `double` | `—` | Upper bound for range presets (equals `Value` for single-value stops). |
| `IsRangePreset` | `bool` | `false` | `true` when constructed via `(label, start, end)` instead of `(value, label)`. |

## Related

- [Range histogram slider](/arc/range-histogram-slider): Dual-thumb range slider integrated beneath a live distribution histogram.
- [Slider](/arc/slider): Compact single-value slider for quiet forms and repeated table rows.
- [Elastic slider](/arc/elastic-slider): Single-value slider with rubber-band overscroll and swaying tag.
- [Ruler slider](/arc/ruler-slider): Precision horizontal ruler-tape slider beneath a fixed center needle.
- [Window range](/arc/window-range): Pan-and-resize time-window selector over time-series charts.

## Source

- `src/AwA.Arc.Primitives/Sliders/LensRange.cs`
- NuGet package: `AwAUI.Arc`
