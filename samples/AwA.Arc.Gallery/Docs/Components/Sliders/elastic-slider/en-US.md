---
title: "Elastic slider"
summary: "Signature Arc slider with rubber-band overscroll past ends and snappy spring return."
---

<Demo name="Rubber band" />

## When to use

`ElasticSlider` — Signature Arc slider with rubber-band overscroll past ends and snappy spring return.

- Use when you need signature Arc slider with rubber-band overscroll past ends and snappy spring return.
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

### Detents

Marks act as magnetic detents within 7 px while dragging: the thumb clicks onto each mark and its tick pops (1 -> 2.1 -> 1). Labeled marks print under the track and can be clicked directly.

<Demo name="Detents" />

### Steps and format

SmallChange sets the snapping step, ValueFormatter formats the readout, floating tag, and spoken value, and unlabeled marks create silent detent ticks without adding a label row.

<Demo name="Steps and format" />

### Photo editor adjustments

A multi-slider inspector combining labeled neutral detents, an unlabeled zero detent for contrast, and a clean unmarked layer opacity track.

<Demo name="Photo editor adjustments" />

### Disabled

Disabled renders the slider at 50% opacity, shows a not-allowed cursor, removes it from the tab order, and ignores pointer and keyboard input.

<Demo name="Disabled" />

## Anatomy and states

Use ElasticSlider for a single setting people adjust by feel where physical limit feedback helps (volume, brightness, exposure, opacity). Use Slider for quiet forms, ranges with two thumbs, or repeated rows in a list, and NumberField when exact numeric entry is required.

`ElasticSlider` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- The thumb swells to 1.28x under the finger, the track thickens on press (+45%) and stretches like rubber up to 26 px past either end while thinning vertically to conserve volume (-32%), snapping back with release velocity on a lively spring (0.5 s, bounce 0.42).
- End icons push outward with the stretch, a floating value tag hangs off the thumb on a soft follower spring and sways up to 11 degrees with speed, and optional Marks act as magnetic detents within 7 px with a 1 -> 2.1 -> 1 tick pop and clickable labels under the track.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-disabled`, `aria-hidden`, `aria-label`, `aria-orientation`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Performance**: Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `ElasticSlider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | Initial uncontrolled numeric value. |
| `Disabled` | `bool` | `false` | Disables interaction, removes from tab order, and renders at 50% opacity. |
| `EndIcon` | `SvgDocument?` | `null` | Alias for TrailingIcon matching official Arc's `EndIcon` property. |
| `IsBubbleVisible` | `bool` | `true` | Shows the floating velocity-swaying value tag above the thumb while dragging or keying. |
| `IsEnabled` | `bool` | `true` | Inverse alias for Disabled matching official Arc's `IsEnabled`. |
| `IsValueVisible` | `bool` | `true` | Shows the right-aligned readout beside the label; fades out while the floating tag rides the thumb. |
| `Label` | `string?` | `null` | Visible label above the track; also serves as the slider's accessible name. |
| `LargeChange` | `double?` | `null` | Step for Shift+Arrow and PageUp/PageDown (defaults to a tenth of the range on the step grid). |
| `LargeStep` | `double?` | `null` | Alias for LargeChange. |
| `LeadingIcon` | `SvgDocument?` | `null` | Icon before the track; pushed outward when stretched past minimum. |
| `Max` | `double` | `100` | Maximum bound (default 100). |
| `Maximum` | `double` | `100` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | Minimum bound (default 0). |
| `Minimum` | `double` | `0` | Alias for Min matching official Arc's `Minimum` property. |
| `SmallChange` | `double` | `1` | Alias for Step matching official Arc's `SmallChange` property. |
| `StartIcon` | `SvgDocument?` | `null` | Alias for LeadingIcon matching official Arc's `StartIcon` property. |
| `Step` | `double` | `1` | Step the value snaps to (default 1). |
| `ThumbDiameter` | `double` | `24` | Diameter of the thumb disc in device-independent pixels (swells to 1.28x while dragged). |
| `TrackThickness` | `double` | `8` | Thickness of the track pill in device-independent pixels (thickens +45% on press, thins -32% at max stretch). |
| `TrailingIcon` | `SvgDocument?` | `null` | Icon after the track; pushed outward when stretched past maximum. |
| `Value` | `double?` | `null` | Controlled numeric value (omit for uncontrolled mode). |
| `Marks` | `IReadOnlyList<SliderMark>?` | `null` | Magnetic detents (7 px reach) with tick pop; labeled marks render clickable labels below the track. |
| `ValueChanged` | `Action<double>?` | `null` | Fires on every step during dragging, keyboard stepping, or mark clicks. |
| `ValueCommitted` | `Action<double>?` | `null` | Fires once on release, on a key press that changes the value, or on a clicked mark label. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats the readout, floating value tag, and spoken accessibility text. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SliderMark` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | Where the mark sits, in the slider's value units. |
| `Label` | `string?` | `—` | Text printed under the track; when null or empty, the mark renders as a bare tick. |

## Related

- [Slider](/arc/slider): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Lens range](/arc/lens-range): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](/arc/range-histogram-slider): Binned distribution histogram integrated directly above a dual-thumb range slider.
- [Ruler slider](/arc/ruler-slider): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source

- `src/AwA.Arc.Primitives/Sliders/ElasticSlider.cs`
- NuGet package: `AwAUI.Arc`
