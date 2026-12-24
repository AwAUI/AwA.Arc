---
title: "Slider"
summary: "Lightweight single-value range slider with pointer drag capture, optional tabular readout, and keyboard stepping."
---

<Demo name="Playground" />

## When to use

`Slider` picks a single numeric value along a horizontal track where relative position matters more than typing exact digits. Built with a minimal DOM footprint and an imperative pointer-drag fast path, it fits cleanly inside forms, filter panels, settings rows, and lists containing many stacked sliders.

- **Threshold and percentage settings** in forms or alert panels (CPU thresholds, concurrency limits, compression quality) where the filled track conveys scale immediately.
- **Repeated controls in dense inspectors or mixers** where many sliders sit together without heavy rubber-band overscroll.
- **Interactive controls paired with quick presets**: bind `Value` and `ValueChanged` alongside preset buttons to jump cleanly to common levels.
- **Display-only adjustments with optional readout**: set `ShowValue="true"` to render a `tabular-nums` value label right next to the track.

## When not to use

- **Dual-thumb lower and upper ranges**: use [Lens range](/arc/lens-range) for landmarked scales with presets, or [Range histogram slider](/arc/range-histogram-slider) when backed by distribution data.
- **Physical feel with rubber-band overscroll and magnetic detents**: use [Elastic slider](/arc/elastic-slider).
- **Wide-range precision measurements with real units**: use [Ruler slider](/arc/ruler-slider).
- **Exact numeric entry**: use [Number field](/arc/number-field) or [Money input](/arc/money-input).
- **System-driven non-interactive progress**: use [Progress](/arc/progress).
- **Binary on/off settings**: use [Switch](/arc/switch).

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

<Slider Min="0"
        Max="100"
        Step="1"
        Value="@_volume.Value"
        ValueChanged="v => _volume.Value = v"
        ShowValue="true" />

@code {
    readonly State<double> _volume = new(64);
}
```

### Programmatic C#

```csharp
var balanceSlider = new Slider
{
    Min = -50,
    Max = 50,
    Step = 5,
    DefaultValue = 0,
    ShowValue = true,
    ValueChanged = next => UpdateStereoBalance(next),
};
```

### Anatomy

1. **Interactive slider host**: A full-width `role="slider"` button (`h-7`, `touch-none`) capturing pointer drags across the entire track width.
2. **Track & fill**: A `6px` (`h-1.5`) rounded track (`bg-control-track`) with an accent fill (`bg-control-fill`) spanning from `Min` to the current thumb position.
3. **Thumb**: A `22px` (`size-[22px]`) circular elevated handle (`bg-control-thumb`, `shadow-thumb`) centered on the current fraction.
4. **Optional value readout** (`ShowValue`): An isolated `tabular-nums` text leaf (`min-w-[2.5rem]`, `text-right`) rendered beside the slider so live drag updates never rebuild the outer component tree.

### Presets & Readout

Pass `Value` and `ValueChanged` for controlled mode and enable `ShowValue="true"` to keep the numeric readout aligned beside the track while preset buttons or external state update the slider. When uncontrolled without `ValueChanged`, `Slider` updates fill width, thumb position, and `aria-valuenow` imperatively during pointer drags for zero-rebuild 60 fps responsiveness before committing on release.

<Demo name="Presets & Readout" />

### Stepped & Disabled

Configure `Min`, `Max`, and `Step` (including negative-to-positive intervals such as `-50` to `50` with `Step="10"`) to snap pointer drags and arrow keys cleanly to the step grid. Setting `Disabled="true"` dims the control to 50% opacity, releases any active pointer capture, and blocks pointer and keyboard input.

<Demo name="Stepped & Disabled" />

## Motion

- Track hover state transitions smoothly via CSS (`transition-colors`), while pointer drag updates track fill and thumb offset synchronously frame-by-frame.
- Honors `ArcThemeManager.MotionLevel`: **Full** and **Reduced** preserve crisp hover and focus transitions without heavy spatial overscroll, and **Off** updates immediately.

## Accessibility and keyboard

- The interactive track host renders with `role="slider"`, `aria-orientation="horizontal"`, `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `data-state` (`"idle"`, `"dragging"`, or `"disabled"`).
- The visual track and thumb layers inside the button are marked `aria-hidden="true"`.
- Provide a descriptive `aria-label` via `Rest` when `Slider` is used without an external `<FormItem>` label.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowRight` / `ArrowUp` | Increases the value by `Step` and invokes `ValueChanged`. |
| `ArrowLeft` / `ArrowDown` | Decreases the value by `Step` and invokes `ValueChanged`. |
| `PageUp` / `PageDown` | Steps up or down by 10% of `(Max - Min)` snapped to `Step`. |
| `Home` / `End` | Jumps directly to `Min` or `Max`. |

## API reference

Public properties and callbacks on `Slider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | Controlled numeric value clamped to `[Min, Max]`. |
| `DefaultValue` | `double?` | `null` | Initial numeric value when uncontrolled (defaults to `Min`). |
| `ValueChanged` | `Action<double>?` | `null` | Callback invoked as the thumb drags or steps via keyboard. |
| `Min` | `double` | `0` | Minimum value accepted by the slider. |
| `Max` | `double` | `100` | Maximum value accepted by the slider. |
| `Step` | `double` | `1` | Snap increment for pointer dragging and keyboard stepping. |
| `ShowValue` | `bool` | `false` | Displays an aligned `tabular-nums` value readout beside the track. |
| `Disabled` | `bool` | `false` | Disables pointer/keyboard interaction and dims the slider to 50% opacity. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Elastic slider](/arc/elastic-slider): Signature Arc slider with rubber-band overscroll past ends and magnetic detents.
- [Lens range](/arc/lens-range): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](/arc/range-histogram-slider): Dual-thumb range slider integrated beneath a live distribution histogram.
- [Ruler slider](/arc/ruler-slider): Precision horizontal ruler-tape slider beneath a fixed center needle.
- [Number field](/arc/number-field): Exact numeric input with increment/decrement steppers.

## Source

- `src/AwA.Arc.Primitives/Sliders/Slider.cs`
- NuGet package: `AwAUI.Arc`
