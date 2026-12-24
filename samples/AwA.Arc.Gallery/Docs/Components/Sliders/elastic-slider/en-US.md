---
title: "Elastic slider"
summary: "Signature Arc slider with rubber-band overscroll past ends, velocity-swaying value tag, magnetic detents, and spring return."
---

<Demo name="Rubber band" />

## When to use

`ElasticSlider` sets one value along a tactile track that physically gives under the pointer. It fits a single setting adjusted by feel—a volume bar, a brightness control, or an image editor slider—where pulling past either end stretches the track like rubber and snaps back on release so users feel limits without needing an error message.

- **Media playback and microphone gain**: adjust volume or input levels where relative feel matters and detents (`Off`, `50`, `Max`) mark helpful targets.
- **Creative tool inspectors**: tune exposure, contrast, blur, or layer opacity while watching the live canvas and the velocity-swaying value bubble above the thumb.
- **Device and hardware panels**: adjust display brightness or fan speed where `StartIcon` / `EndIcon` push outward as the track stretches past either bound.
- **Visual effect intensity**: calibrate overlay opacity or glow strength by eye rather than typing exact digits.

## When not to use

- **Quiet forms or repeated rows in a list**: use [Slider](/arc/slider) when many controls stack vertically and elastic stretch would draw too much attention.
- **Dual-thumb lower and upper range selection**: use [Lens range](/arc/lens-range) for landmarked ranges or [Range histogram slider](/arc/range-histogram-slider) when backed by distribution data.
- **Exact numeric entry**: use [Number field](/arc/number-field) when users must type precise figures such as tax rates or quantities.
- **Read-only progress display**: use [Progress](/arc/progress) for system-driven completion indicators.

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

<ElasticSlider Label="Volume"
               Value="@_volume.Value"
               ValueChanged="v => _volume.Value = v"
               ValueCommitted="v => SaveVolume(v)"
               StartIcon="@ArcIcons.Minus"
               EndIcon="@ArcIcons.Volume2"
               ValueFormatter="v => $\"{v:0}%\"" />

@code {
    readonly State<double> _volume = new(40);
    void SaveVolume(double v) { }
}
```

### Programmatic C#

```csharp
var brightness = new ElasticSlider
{
    Label = "Brightness",
    Minimum = 0,
    Maximum = 100,
    SmallChange = 1,
    DefaultValue = 50,
    StartIcon = ArcIcons.Moon,
    EndIcon = ArcIcons.Sparkles,
    Marks =
    [
        new SliderMark(0, "Off"),
        new SliderMark(50, "50"),
        new SliderMark(100, "Max"),
    ],
    ValueChanged = v => PreviewBrightness(v),
    ValueCommitted = v => SaveBrightness(v),
};
```

### Anatomy

1. **Header row** (`Label`, `IsValueVisible`): Displays the truncated medium-weight `Label` on the left and a `DrawingSurface`-rendered tabular readout on the right that fades out while the floating value tag rides the thumb.
2. **Leading & trailing icons** (`LeadingIcon`/`StartIcon`, `TrailingIcon`/`EndIcon`): Optional 16 px glyphs flanking the track that translate and scale subtly outward when the track stretches past `Min` or `Max`.
3. **Elastic rail & thumb**: A `TrackThickness` (default `8` px) pill track and `ThumbDiameter` (default `24` px) elevated thumb rendered directly on `DrawingSurface` with zero per-frame DOM rebuilds.
4. **Floating value tag** (`IsBubbleVisible`): High-contrast bubble above the thumb following on a soft spring and tilting up to 11 degrees with drag velocity.
5. **Detent ticks & mark labels** (`Marks`): 4 px dots along the track with optional clickable labels printed below.

### Detents

Add `SliderMark` entries to `Marks` to create magnetic detents within 7 px while dragging: the thumb clicks smoothly onto each mark and its tick pops (`1 -> 2.1 -> 1`). Labeled marks render clickable labels beneath the track (`SliderMark(50, "50")`) that jump the thumb directly to that value and trigger `ValueCommitted`.

<Demo name="Detents" />

### Steps and format

`SmallChange` (alias `Step`, default `1`) sets the grid step that drags and arrow keys snap to, while `LargeChange` (alias `LargeStep`) configures `Shift+Arrow` and `PageUp`/`PageDown` jumps (defaulting to a tenth of the range). `ValueFormatter` formats the header readout, floating tag, and spoken `aria-valuetext`. Unlabeled marks (`new SliderMark(1)`) place silent detent ticks along the track without adding a label row.

<Demo name="Steps and format" />

### Photo editor adjustments

Combine labeled neutral detents (`-100`, `0`, `100`), a single unlabeled `0` detent for contrast, and a clean unmarked opacity track to build a responsive creative inspector. Save network or expensive commits from `ValueCommitted` (which fires once on pointer release, key press, or mark click) while using `ValueChanged` for live previews.

<Demo name="Photo editor adjustments" />

### Disabled

Set `Disabled = true` (or `IsEnabled = false`) to render the slider at 50% opacity, show a `not-allowed` cursor, remove it from the tab order, and ignore pointer and keyboard input while preserving the current value.

<Demo name="Disabled" />

## Motion

- Dragging past either end stretches the track up to 26 px while thinning vertically (`-32%`) to conserve visual volume, then snaps back on release with inherited velocity (`0.5 s`, bounce `0.42`).
- On press, the thumb swells to `1.28x` and the track thickens (`+45%`); the floating value tag enters with a soft scale/lift/blur and sways up to 11 degrees with horizontal speed.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs coupled springs via `UIClock` directly on `DrawingSurface`, **Reduced** disables stretch/sway/detent pops and uses quick opacity fades, and **Off** snaps immediately.

## Accessibility and keyboard

- The track host exposes `role="slider"`, `aria-orientation="horizontal"`, `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, `aria-valuetext` (formatted via `ValueFormatter`), `aria-label`, and `aria-disabled` when disabled.
- The header readout and mark labels row are marked `aria-hidden="true"` so screen readers announce a single clean slider control without duplicate numeric readouts.
- Keyboard focus reveals the focus ring around the thumb without leaving a ring after mouse clicks.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowRight` / `ArrowUp` | Increases the value by `Step` (`SmallChange`) and triggers `ValueCommitted`. |
| `ArrowLeft` / `ArrowDown` | Decreases the value by `Step` (`SmallChange`) and triggers `ValueCommitted`. |
| `Shift+Arrow` / `PageUp` / `PageDown` | Steps up or down by `LargeChange` (defaults to 1/10 of the range). |
| `Home` / `End` | Jumps to `Min` (`Minimum`) or `Max` (`Maximum`); pressing past a limit bumps the track elastically without changing the value. |

## API reference

Public properties and callbacks on `ElasticSlider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | Controlled numeric value; omit for uncontrolled mode. |
| `DefaultValue` | `double?` | `null` | Initial numeric value when uncontrolled (defaults to `Min`). |
| `ValueChanged` | `Action<double>?` | `null` | Fires on every value change during dragging, keyboard stepping, or mark clicks. |
| `ValueCommitted` | `Action<double>?` | `null` | Fires once on pointer release, value-changing key press, or clicked mark label. |
| `Min` | `double` | `0` | Minimum bound on the track. |
| `Minimum` | `double` | `0` | Alias for `Min`. |
| `Max` | `double` | `100` | Maximum bound on the track. |
| `Maximum` | `double` | `100` | Alias for `Max`. |
| `Step` | `double` | `1` | Step increment the value snaps to on drag and arrow keys. |
| `SmallChange` | `double` | `1` | Alias for `Step`. |
| `LargeChange` | `double?` | `null` | Step for `Shift+Arrow` and `PageUp`/`PageDown` (defaults to 1/10 of the range on the step grid). |
| `LargeStep` | `double?` | `null` | Alias for `LargeChange`. |
| `Label` | `string?` | `null` | Visible label above the track; also serves as the slider's accessible name. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats the header readout, floating value tag, and spoken accessibility text. |
| `IsValueVisible` | `bool` | `true` | Shows the right-aligned header readout (fades out while the floating tag rides the thumb). |
| `IsBubbleVisible` | `bool` | `true` | Shows the floating velocity-swaying value tag above the thumb while dragging or keying. |
| `ThumbDiameter` | `double` | `24` | Diameter of the thumb disc in logical pixels (swells to `1.28x` while held). |
| `TrackThickness` | `double` | `8` | Thickness of the track pill in logical pixels (`+45%` on press, `-32%` at max stretch). |
| `LeadingIcon` | `SvgDocument?` | `null` | Optional icon before the track that pushes outward during left overscroll. |
| `StartIcon` | `SvgDocument?` | `null` | Alias for `LeadingIcon`. |
| `TrailingIcon` | `SvgDocument?` | `null` | Optional icon after the track that pushes outward during right overscroll. |
| `EndIcon` | `SvgDocument?` | `null` | Alias for `TrailingIcon`. |
| `Marks` | `IReadOnlyList<SliderMark>?` | `null` | Magnetic detents (7 px reach) with tick pop and optional clickable labels beneath the track. |
| `Disabled` | `bool` | `false` | Disables pointer/keyboard interaction, removes from tab order, and renders at 50% opacity. |
| `IsEnabled` | `bool` | `true` | Inverse alias for `Disabled`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SliderMark` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | Numeric position of the detent tick along the `[Min, Max]` scale. |
| `Label` | `string?` | `null` | Optional label printed beneath the track; when null or empty, renders as an unlabeled detent tick. |

## Related

- [Slider](/arc/slider): Lightweight single-value slider without rubber-band overscroll for dense forms.
- [Lens range](/arc/lens-range): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](/arc/range-histogram-slider): Dual-thumb range slider layered beneath a live distribution histogram.
- [Ruler slider](/arc/ruler-slider): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.
- [Number field](/arc/number-field): Exact numeric input with increment/decrement steppers and validation.

## Source

- `src/AwA.Arc.Primitives/Sliders/ElasticSlider.cs`
- `src/AwA.Arc.Primitives/Sliders/ElasticSlider/SliderMark.cs`
- NuGet package: `AwAUI.Arc`
