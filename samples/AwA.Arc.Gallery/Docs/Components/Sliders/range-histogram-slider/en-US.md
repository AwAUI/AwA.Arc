---
title: "Range histogram slider"
summary: "Binned distribution histogram integrated directly above a dual-thumb range slider with sub-pixel bar clipping, bin snapping, and band dragging."
---

<Demo name="Price per night" />

## When to use

`RangeHistogramSlider` pairs a dual-thumb range slider directly beneath a live binned histogram of raw numeric observations (`Data`). Users see immediately where listings, latencies, or observations cluster before narrowing `[LowerValue, UpperValue]`, preventing empty-result dead ends.

- **Booking and marketplace price filters**: show bimodal clusters (for example `$140` city rooms and `$380` homes) so shoppers set budgets with context.
- **Latency, duration, or file-size filters**: explore long-tail distributions where `Bins` and `MinStepsBetweenThumbs` keep the active window meaningful.
- **Sliding fixed-width windows**: enable `AllowBandDrag` (or hold `Shift` while dragging the lit band) alongside `ShowMatchCount` to pan a constant span across the distribution and count matching observations live.

## When not to use

- **Ranges without backing distribution data**: use [Lens range](/arc/lens-range) for landmarked scales with presets, or [Window range](/arc/window-range) for time-series area windows.
- **Single-value adjustments**: use [Slider](/arc/slider), [Elastic slider](/arc/elastic-slider), or [Ruler slider](/arc/ruler-slider).
- **Exact numeric entry**: use [Number field](/arc/number-field).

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

<RangeHistogramSlider Label="Price per night"
                      Data="_prices"
                      Minimum="0"
                      Maximum="600"
                      Step="5"
                      LowerValue="@_low.Value"
                      UpperValue="@_high.Value"
                      RangeChanged="(lo, hi) => { _low.Value = lo; _high.Value = hi; }"
                      ValueCommitted="(lo, hi) => RunSearch(lo, hi)"
                      ValueFormatter="v => $\"${v:N0}\"" />

@code {
    readonly State<double> _low = new(120);
    readonly State<double> _high = new(340);
    readonly double[] _prices = [85, 110, 140, 155, 220, 360, 390, 440];
    void RunSearch(double lo, double hi) { }
}
```

### Programmatic C#

```csharp
var latencyFilter = new RangeHistogramSlider
{
    Label = "Response time",
    Data = responseTimes,
    Bins = 48,
    SnapToBins = false,
    MinStepsBetweenThumbs = 20,
    AllowBandDrag = true,
    ShowMatchCount = true,
    LowerThumbName = "Fastest response",
    UpperThumbName = "Slowest response",
    ValueFormatter = v => $"{v:N0} ms",
    ValueCommitted = (lo, hi) => FilterTraces(lo, hi),
};
```

### Anatomy

1. **Header surface**: `DrawingSurface` row rendering `Label`, the formatted `"{low} – {high}"` range readout, and an optional `"({selected}/{total})"` match count (`ShowMatchCount`).
2. **Histogram bars**: `Bins` equal-width bars separated by `BarGap` (`2` px) inside `HistogramHeight` (`76` px). Bars inside `[LowerValue, UpperValue]` light up with sub-pixel clipping aligned cleanly to both thumbs.
3. **Track & dual thumbs**: A `TrackThickness` (`4` px) track and two `ThumbDiameter` (`22` px) circular thumbs (`role="slider"`). Holding a thumb lifts it to `1.18x` and projects a rising 1 px hairline guide up through the histogram.

### Bar edges and thumb separation

When `SnapToBins` is `true` (default), releasing a thumb within 9 px of a histogram bar edge settles it cleanly onto that bar edge so selections align visually with bin boundaries. Set `SnapToBins = false` when every tick on the `Step` grid should be treated equally, and raise `MinStepsBetweenThumbs` (default `1`) to guarantee a minimum window width across dense or long-tail distributions.

<Demo name="Bar edges and thumb separation" />

### Band dragging & live match count

Set `AllowBandDrag = true` to let users drag anywhere inside the lit bar band to pan both thumbs together while preserving the range width (holding `Shift` while dragging the active band works at any time even when `AllowBandDrag` is `false`). Pair with `ShowMatchCount = true` to display the live matching observation count in the header, or call `SetRange(lower, upper, animate)` to update bounds programmatically.

<Demo name="Band dragging & live match count" />

### Disabled

Setting `Disabled = true` keeps the histogram bars and active range visible at 50% opacity while blocking pointer/keyboard input and removing both thumbs from the tab order.

<Demo name="Disabled" />

## Motion

- Active bars and the filled track share a single sub-pixel clip updated on the same frame as the thumbs, while dragging past either scale boundary rubber-bands up to 10 px and springs back on release.
- Releasing a thumb projects flick velocity up to one bar width before settling smoothly on a `UIClock`-driven spring; held thumbs swell to `1.18x` with a rising hairline guide (`160 ms` fade, `240 ms` height rise).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays springs, rubber-banding, momentum projection, and guide animations; **Reduced** and **Off** snap thumbs and hairline guides immediately.

## Accessibility and keyboard

- The outer container carries `role="group"` named by `Label`, with the visual header surface marked `aria-hidden="true"`.
- Both thumbs are independent focusable `<button role="slider">` controls named `"{Label}, minimum"` and `"{Label}, maximum"` (overridable via `LowerThumbName` and `UpperThumbName`) reporting dynamic `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and formatted `aria-valuetext`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the lower thumb and upper thumb. |
| `ArrowRight` / `ArrowUp` | Increases the focused thumb by `Step` and triggers `ValueCommitted`. |
| `ArrowLeft` / `ArrowDown` | Decreases the focused thumb by `Step` and triggers `ValueCommitted`. |
| `Shift+Arrow` / `PageUp` / `PageDown` | Jumps the focused thumb to the next or previous histogram bar edge. |
| `Home` / `End` | Moves the focused thumb to the lowest or highest value it can reach (bounded by the opposite thumb and `MinStepsBetweenThumbs`). |

## API reference

Public properties, methods, and callbacks on `RangeHistogramSlider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Data` | `IReadOnlyList<double>` | `[]` | Raw numeric observations binned into histogram bars (assign a new list to redraw). |
| `Label` | `string?` | `null` | Visible heading above the histogram; also names the thumbs unless overridden. |
| `Min` | `double?` | `null` | Explicit lower domain bound; derived from `Data` (floored, never above `0`) when null. |
| `Minimum` | `double?` | `null` | Alias for `Min`. |
| `Max` | `double?` | `null` | Explicit upper domain bound; derived from `Data` (ceiled) when null. |
| `Maximum` | `double?` | `null` | Alias for `Max`. |
| `Step` | `double` | `1` | Step grid values snap to and arrow keys advance by. |
| `Bins` | `int` | `32` | Number of equal-width histogram bars drawn across `[Min, Max]`. |
| `SnapToBins` | `bool` | `true` | Settles a released thumb within 9 px of a bar edge onto that bar edge. |
| `MinStepsBetweenThumbs` | `int` | `1` | Minimum allowed separation between thumbs in `Step` increments. |
| `LowerValue` | `double?` | `null` | Controlled lower bound of the selected range (`null` defaults to scale start). |
| `UpperValue` | `double?` | `null` | Controlled upper bound of the selected range (`null` defaults to scale end). |
| `DefaultLowerValue` | `double?` | `null` | Initial lower bound when uncontrolled. |
| `DefaultUpperValue` | `double?` | `null` | Initial upper bound when uncontrolled. |
| `RangeChanged` | `Action<double, double>?` | `null` | Invoked on every range change during drag, band pan, keyboard input, or `SetRange`. |
| `ValueCommitted` | `Action<double, double>?` | `null` | Invoked once when a drag releases or a key press commits a range change. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats header range readouts and accessible `aria-valuetext`. |
| `LowerThumbName` | `string?` | `null` | Accessible name override for the lower thumb (`"{Label}, minimum"` by default). |
| `UpperThumbName` | `string?` | `null` | Accessible name override for the upper thumb (`"{Label}, maximum"` by default). |
| `HistogramHeight` | `float` | `76` | Height of the histogram bar chart area in logical pixels. |
| `ThumbDiameter` | `double` | `22` | Diameter of the circular slider thumbs in logical pixels. |
| `TrackThickness` | `double` | `4` | Thickness of the horizontal slider track in logical pixels. |
| `BarGap` | `double` | `2` | Horizontal gap between adjacent histogram bars in logical pixels. |
| `AllowBandDrag` | `bool` | `false` | Allows dragging inside the lit band to pan both thumbs together (`Shift+drag` always works). |
| `ShowMatchCount` | `bool` | `false` | Displays the live matching observation count `"(selected/total)"` in the header. |
| `Disabled` | `bool` | `false` | Renders at 50% opacity, blocks interaction, and removes thumbs from tab order. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

**Public method**: `SetRange(double lower, double upper, bool animate = true)` updates both bounds programmatically while respecting `MinStepsBetweenThumbs`.

## Related

- [Lens range](/arc/lens-range): Dual-thumb dock-magnified tick range slider with magnetic presets and fusing bubbles.
- [Window range](/arc/window-range): Time-series area window slider for panning and resizing contiguous time ranges.
- [Slider](/arc/slider): Lightweight single-value slider without histogram visualization.
- [Elastic slider](/arc/elastic-slider): Single-value slider with rubber-band overscroll and detents.
- [Number field](/arc/number-field): Exact numeric input control for typing precise bounds.

## Source

- `src/AwA.Arc.Primitives/Sliders/RangeHistogramSlider.cs`
- NuGet package: `AwAUI.Arc`
