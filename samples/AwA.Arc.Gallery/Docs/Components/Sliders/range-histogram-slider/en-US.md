---
title: "Range histogram slider"
summary: "Binned distribution histogram integrated directly above a dual-thumb range slider."
---

<Demo name="Price per night" />

## When to use

`RangeHistogramSlider` — Binned distribution histogram integrated directly above a dual-thumb range slider.

- Use when you need binned distribution histogram integrated directly above a dual-thumb range slider.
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

### Bar edges and thumb separation

Turn SnapToBins off when any value on the Step grid is equally valid, and raise MinStepsBetweenThumbs to enforce a minimum window across long-tail distributions.

<Demo name="Bar edges and thumb separation" />

### Band dragging & live match count

Enable AllowBandDrag to pan the entire selected window across the histogram (or hold Shift while dragging the lit band at any time) alongside an inline observation count.

<Demo name="Band dragging & live match count" />

### Disabled

Disabled keeps the bars and active range legible at half opacity while blocking drag/keyboard interaction and removing both thumbs from the tab order.

<Demo name="Disabled" />

## Anatomy and states

Use RangeHistogramSlider when picking a lower and upper filter over real data so users see where observations cluster before narrowing the range (listing prices, response latencies, team sizes). For a range without backing data, use Slider; for a single precision measurement, use RulerSlider.

`RangeHistogramSlider` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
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

- **Responsive**: Dual-thumb range slider integrated directly beneath a binned distribution histogram: bars inside the active range light up with exact sub-pixel clipping at each thumb on the same frame, thumbs track the pointer 1:1, never cross, rubber-band up to 10 px past limits, lift to 1.18x while held with a rising 1 px hairline guide through the chart, project release velocity up to one bar, and settle onto nearby bar edges when SnapToBins is enabled — all rendered via DrawingSurface and InvalidatePaint with zero per-frame DOM rebuilds.
- **Performance**: Dual-thumb range slider integrated directly beneath a binned distribution histogram: bars inside the active range light up with exact sub-pixel clipping at each thumb on the same frame, thumbs track the pointer 1:1, never cross, rubber-band up to 10 px past limits, lift to 1.18x while held with a rising 1 px hairline guide through the chart, project release velocity up to one bar, and settle onto nearby bar edges when SnapToBins is enabled — all rendered via DrawingSurface and InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `RangeHistogramSlider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowBandDrag` | `bool` | `false` | Allows dragging the active lit band to pan both thumbs together (Shift+drag always works). |
| `BarGap` | `double` | `2` | Horizontal gap between adjacent histogram bars in logical pixels (default 2). |
| `Bins` | `int` | `32` | Number of equal-width histogram bars drawn across the scale. |
| `DefaultLowerValue` | `double?` | `null` | Initial uncontrolled lower bound. |
| `DefaultUpperValue` | `double?` | `null` | Initial uncontrolled upper bound. |
| `Disabled` | `bool` | `false` | Renders at 50% opacity, disables input, and removes both thumbs from tab order. |
| `HistogramHeight` | `float` | `76` | Height of the histogram chart area in logical pixels. |
| `Label` | `string?` | `null` | Visible heading label above the histogram; also names the thumbs unless overridden. |
| `LowerThumbName` | `string?` | `null` | Accessible name of the lower thumb (defaults to `"{Label}, minimum"`). |
| `LowerValue` | `double?` | `null` | Lower bound of the selected range (null defaults to the lower end of the scale). |
| `Max` | `double?` | `null` | Explicit upper domain bound. Derived from Data (ceiled) when null. |
| `Maximum` | `double?` | `null` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double?` | `null` | Explicit lower domain bound. Derived from Data (floored, never above 0) when null. |
| `MinStepsBetweenThumbs` | `int` | `1` | Minimum allowed separation between thumbs, counted in Step increments. |
| `Minimum` | `double?` | `null` | Alias for Min matching official Arc's `Minimum` property. |
| `ShowMatchCount` | `bool` | `false` | Shows the live matching observation count next to the header readout. |
| `SnapToBins` | `bool` | `true` | Settles a released thumb within 9 px of a bar edge onto that bar edge. |
| `Step` | `double` | `1` | Step grid values rest on and arrow keys advance by. |
| `ThumbDiameter` | `double` | `22` | Diameter of the circular thumbs in logical pixels (default 22). |
| `TrackThickness` | `double` | `4` | Thickness of the slider track in logical pixels (default 4). |
| `UpperThumbName` | `string?` | `null` | Accessible name of the upper thumb (defaults to `"{Label}, maximum"`). |
| `UpperValue` | `double?` | `null` | Upper bound of the selected range (null defaults to the upper end of the scale). |
| `Data` | `IReadOnlyList<double>` | `[]` | Raw numeric observations counted into histogram bars; assign a new list to redraw. |
| `RangeChanged` | `Action<double, double>?` | `null` | Raised on every change during drag, keyboard input, or programmatic update. |
| `ValueCommitted` | `Action<double, double>?` | `null` | Raised once when a drag releases or a key commits a range change. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats header readouts and spoken accessible value text. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Slider](/arc/slider): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Elastic slider](/arc/elastic-slider): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Lens range](/arc/lens-range): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Ruler slider](/arc/ruler-slider): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source

- `src/AwA.Arc.Primitives/Sliders/RangeHistogramSlider.cs`
- NuGet package: `AwAUI.Arc`
