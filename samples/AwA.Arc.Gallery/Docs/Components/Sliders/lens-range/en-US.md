---
title: "Lens range"
summary: "Dual-thumb dock-magnified tick range slider with fusing bubbles and presets."
---

<Demo name="Annual salary" />

## When to use

`LensRange` — Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.

- Use when you need dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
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

### Fused bubbles

When the two thumbs approach within 8 px of each other's bubble edges, the floating pills grow a smooth center bridge and fuse into one combined range pill with hysteresis.

<Demo name="Fused bubbles" />

### Custom formatting & disabled state

Format values with any lambda (such as hours of the day) alongside magnetic stops, or lock the range with Disabled.

<Demo name="Custom formatting & disabled state" />

## Anatomy and states

Use LensRange when users choose a numeric band where fine local precision matters around both endpoints. Pair magnetic presets with well-known domain landmarks (Entry, Median, Top quarter) so users can snap effortlessly without losing continuous control.

`LensRange` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Dual-thumb range input on a fine tick scale that magnifies like a dock under each thumb, with magnetic preset detents and floating value bubbles that trail on springs and fuse into one pill when they meet.
- All motion and vector rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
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

- **Performance**: All motion and vector rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `LensRange`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional override for in-range ticks and held preset stops (defaults to ControlOn). |
| `DefaultEnd` | `double` | `75` | Initial upper bound in uncontrolled mode (defaults to 75% of span snapped to step). |
| `DefaultStart` | `double` | `25` | Initial lower bound in uncontrolled mode (defaults to 25% of span snapped to step). |
| `Disabled` | `bool` | `false` | Disables pointer dragging, keyboard stepping, and preset activation. |
| `Label` | `string?` | `"Range"` | Visible label above the scale; set null or empty to collapse the header row. |
| `LargeStep` | `double?` | `null` | Shift+Arrow / PageUp / PageDown increment; defaults to 1/10 of span snapped to Step. |
| `MagnetRadius` | `double` | `16` | Horizontal magnetic pull radius in logical px (<= 0 disables pull while keeping clickable labels). |
| `Max` | `double` | `100` | Highest value on the scale (default 100). |
| `MaxThumbLabel` | `string?` | `null` | Accessible name override for the upper thumb; defaults to `"{Label}, maximum"`. |
| `Maximum` | `double` | `100` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | Lowest value on the scale (default 0). |
| `MinStepsBetweenThumbs` | `int` | `0` | Minimum enforced separation between thumbs, expressed in Step increments. |
| `MinThumbLabel` | `string?` | `null` | Accessible name override for the lower thumb; defaults to `"{Label}, minimum"`. |
| `Minimum` | `double` | `0` | Alias for Min matching official Arc's `Minimum` property. |
| `RangeEnd` | `double?` | `null` | Controlled upper bound of the selected range (null = uncontrolled). |
| `RangeStart` | `double?` | `null` | Controlled lower bound of the selected range (null = uncontrolled). |
| `Step` | `double` | `1` | Step increment values snap to, counted from Minimum. |
| `TickCount` | `int` | `41` | Optional explicit tick count. When not explicitly assigned, tick count adapts responsively to track width (~7px spacing, matching official Arc). |
| `Presets` | `IReadOnlyList<LensRangePreset>?` | `null` | Magnetic single-value stops (value, label) or quick-select range presets (label, start, end). |
| `OnValueChanged` | `Action<double, double>?` | `null` | Raised whenever either bound changes during drag, keyboard input, preset activation, or SetRange. |
| `OnValueCommitted` | `Action<double, double>?` | `null` | Invoked when a drag releases, a key updates a thumb, or a preset is activated. |
| `RangeChanged` | `Action<double, double>?` | `null` | Raised whenever either bound changes (backwards-compatible alias for OnValueChanged). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats floating bubble readouts and accessible valuetext. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `LensRangePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Short label displayed beneath the stop or on the preset chip. |
| `Value` | `double` | `—` | Exact numeric value of a single-value magnetic stop (or midpoint for range presets). |
| `Start` | `double` | `—` | Lower bound for range presets (equals Value for single-value stops). |
| `End` | `double` | `—` | Upper bound for range presets (equals Value for single-value stops). |
| `IsRangePreset` | `bool` | `—` | True when created via the legacy `(label, start, end)` range preset constructor. |

## Related

- [Slider](/arc/slider): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Elastic slider](/arc/elastic-slider): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Range histogram slider](/arc/range-histogram-slider): Binned distribution histogram integrated directly above a dual-thumb range slider.
- [Ruler slider](/arc/ruler-slider): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source

- `src/AwA.Arc.Primitives/Sliders/LensRange.cs`
- NuGet package: `AwAUI.Arc`
