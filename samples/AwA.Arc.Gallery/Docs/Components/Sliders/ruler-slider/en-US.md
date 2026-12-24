---
title: "Ruler slider"
summary: "Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle."
---

<Demo name="Height" />

## When to use

`RulerSlider` — Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

- Use when you need precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.
- **Continuous numeric ranges**: tune opacity, zoom, audio volume, or animation parameters with immediate visual feedback.
- **Filtering by bounds**: narrow dashboards, prices, or metric distributions using dual-thumb range handles.
- **Precision scrubbing**: inspect dense timelines or scale ticks with tactile spring response.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Steps, ticks and spacing

SmallChange sets the value of one small tick, MajorEvery controls labelled intervals (even values add a half-height midpoint tick), and wider TickSpacing gives finer drag precision.

<Demo name="Steps, ticks and spacing" />

### Formatting

ValueFormatter formats the rolling readout, major tick labels, and accessible value text. Digits inside the formatted string still roll smoothly while surrounding symbols like '$' stay put.

<Demo name="Formatting" />

### Disabled

Disabled renders the ruler at half opacity, blocks drag/wheel/keyboard input, and removes it from the tab order.

<Demo name="Disabled" />

## Anatomy and states

Use RulerSlider when users adjust a single measurement across a wide scale where fine local precision and real-world units matter (height, weight, budget, focal length). Use Slider or ElasticSlider when seeing the entire range at once is important, or NumberField when users want to type an exact number.

`RulerSlider` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-orientation`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- **Performance**: Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping, and a rolling-digit odometer readout — all rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `RulerSlider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | Initial uncontrolled numeric value (also used as the double-click reset target). |
| `Disabled` | `bool` | `false` | Renders at 50% opacity, disables interaction, and removes the control from tab order. |
| `Label` | `string?` | `null` | Centered header label above the readout; also serves as the slider's accessible name. |
| `LargeChange` | `double?` | `null` | Step used by Shift+Arrow and PageUp/PageDown (defaults to `Step * MajorEvery`, one labelled interval). |
| `LargeStep` | `double?` | `null` | Alias for LargeChange. |
| `MajorEvery` | `int` | `10` | Small ticks between labelled major ticks; even values add a taller midpoint tick. |
| `Max` | `double` | `100` | Maximum bound (default 100). |
| `Maximum` | `double` | `100` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | Minimum bound (default 0). |
| `Minimum` | `double` | `0` | Alias for Min matching official Arc's `Minimum` property. |
| `ShowStepButtons` | `bool` | `false` | Optionally reveals subtle −/+ stepper buttons flanking the readout. |
| `SmallChange` | `double` | `1` | Alias for Step matching official Arc's `SmallChange` property. |
| `Step` | `double` | `1` | Value increment of one small tick (default 1). |
| `TickSpacing` | `float` | `10` | Logical pixels between adjacent small ticks; wider spacing offers finer control. |
| `Unit` | `string?` | `null` | Unit shown after the rolling readout (e.g. "cm", "kg") and spoken with the value. |
| `Value` | `double?` | `null` | Controlled numeric value (omit for uncontrolled mode). |
| `ValueChanged` | `Action<double>?` | `null` | Fires for every tick that passes under the center needle during drag, coast, tap, wheel, or keys. |
| `ValueCommitted` | `Action<double>?` | `null` | Fires once the tape settles after a drag or flick, and immediately for a tap, wheel settle, or key. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats the readout, major tick labels, and accessible value text while preserving digit roll. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Slider](/arc/slider): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Elastic slider](/arc/elastic-slider): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Lens range](/arc/lens-range): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](/arc/range-histogram-slider): Binned distribution histogram integrated directly above a dual-thumb range slider.

## Source

- `src/AwA.Arc.Primitives/Sliders/RulerSlider.cs`
- NuGet package: `AwAUI.Arc`
