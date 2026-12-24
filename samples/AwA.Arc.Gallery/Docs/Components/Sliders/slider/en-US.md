---
title: "Slider"
summary: "Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow."
---

<Demo name="Playground" />

## When to use

`Slider` — Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.

- Use when you need range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Slider DefaultValue="64" ShowValue="true" />
```

## Examples

### Presets & Readout

Bind Value and ValueChanged to pair a slider with quick preset buttons.

<Demo name="Presets & Readout" />

### Stepped & Disabled

Custom negative-to-positive stepped ranges and disabled state.

<Demo name="Stepped & Disabled" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- Arc range slider with custom track, accent fill, elevated thumb, pointer drag, and keyboard control.
- **ARIA attributes**: `aria-hidden`, `aria-orientation`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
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

- **Responsive**: Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- **Responsive**: Arc range slider with custom track, accent fill, elevated thumb, pointer drag, and keyboard control.

## API reference

Public properties and callbacks on `Slider`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | Initial value when uncontrolled (defaults to Min). |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Max` | `double` | `100` | Maximum value accepted by the control. |
| `Min` | `double` | `0` | Minimum value accepted by the control. |
| `ShowValue` | `bool` | `false` | Displays a tabular-nums value label beside the track. |
| `Step` | `double` | `1` | Snap increment for pointer drag and arrow keys. |
| `Value` | `double?` | `null` | Controlled numeric value clamped to [Min, Max]. |
| `ValueChanged` | `Action<double>?` | `null` | Callback fired as the thumb drags or steps. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Elastic slider](/arc/elastic-slider): Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- [Lens range](/arc/lens-range): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](/arc/range-histogram-slider): Binned distribution histogram integrated directly above a dual-thumb range slider.
- [Ruler slider](/arc/ruler-slider): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source

- `src/AwA.Arc.Primitives/Sliders/Slider.cs`
- NuGet package: `AwAUI.Arc`
