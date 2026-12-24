---
title: "Progress ring"
summary: "Circular progress indicator with spring sweep and indeterminate spinner mode."
---

<Demo name="Overview" />

## When to use

`ProgressRing` — Circular progress indicator with spring sweep and indeterminate spinner mode.

- Use when you need circular progress indicator with spring sweep and indeterminate spinner mode.
- **Short and long-running jobs**: communicate upload, import, build, or sync status with deterministic or indeterminate progress.
- **Multi-step workflows**: guide users through onboarding, checkout, or setup sequences with clear completion checkpoints.
- **Quotas and loading placeholders**: show plan usage thresholds or preserve layout geometry with skeletons while data loads.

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

### Sizes

Choose ControlSize.Small (20 px / 2 px stroke), ControlSize.Medium (40 px / 3 px stroke, default), or ControlSize.Large (64 px / 4 px stroke), scaling automatically in Compact density.

<Demo name="Sizes" />

### Determinate progress

One smooth spring (ArcSpring.Smooth) drives both the clockwise rounded arc and the tabular center percentage. Reaching 100% transitions to Success after 200 ms and reveals the completion checkmark.

<Demo name="Determinate progress" />

### Custom content

Set Content (or CenterContent) to place custom counts, metrics, or icons inside the ring. Custom content takes precedence over the built-in percentage readout.

<Demo name="Custom content" />

### Semantic tones

Pair Accent, Success, Warning, Danger, and Neutral tones with determinate or indeterminate rings to convey operational status at a glance.

<Demo name="Semantic tones" />

## Anatomy and states

Use ProgressRing when a compact circular footprint communicates ongoing activity or measurable completion better than a full-width Progress bar. Keep rings read-only (non-focusable) and pair with a short Label so assistive technology announces both name and current status.

`ProgressRing` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Checked / Indeterminate**: tracks toggled or mixed states with crisp visual transitions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Circular progress indicator with spring sweep and indeterminate spinner mode.
- In determinate mode (Indeterminate / IsIndeterminate is false), one smooth Smooth spring drives both the clockwise rounded arc and the cached tabular center percentage readout, crossfading to `Success` with a snappy completion checkmark after a 200 ms delay at 100%.
- In indeterminate mode, a smooth variable-sweep comet arc orbits continuously under full motion, breathes in opacity (`ArcBusyPulse`) under reduced motion, and rests cleanly when motion is off.
- All animation frames execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- In indeterminate mode, a smooth variable-sweep comet arc orbits continuously under full motion, breathes in opacity (`ArcBusyPulse`) under reduced motion, and rests cleanly when motion is off.
- Keep rings read-only (non-focusable) and pair with a short Label so assistive technology announces both name and current status.
- **ARIA attributes**: `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: In determinate mode (Indeterminate / IsIndeterminate is false), one smooth Smooth spring drives both the clockwise rounded arc and the cached tabular center percentage readout, crossfading to `Success` with a snappy completion checkmark after a 200 ms delay at 100%.

## API reference

Public properties and callbacks on `ProgressRing`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Indeterminate` | `bool` | `false` | When true, displays a continuous spinning comet loading ring instead of determinate progress. |
| `IsIndeterminate` | `bool` | `false` | Alias for Indeterminate matching official Arc's `IsIndeterminate` property. |
| `IsValueVisible` | `bool` | `false` | Alias for ShowValue matching official Arc's `IsValueVisible` property. |
| `Label` | `string?` | `null` | Optional visible label centered below the ring; also supplies the accessible name. |
| `Max` | `double` | `100` | Maximum bound (default 100). |
| `Maximum` | `double` | `100` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | Minimum bound (default 0). |
| `Minimum` | `double` | `0` | Alias for Min matching official Arc's `Minimum` property. |
| `ShowCompleteCheck` | `bool?` | `auto` | Overrides the 200 ms delayed Success crossfade and Lucide completion checkmark at 100%. |
| `ShowValue` | `bool?` | `null` | Displays the counted percentage (and completion check at 100%) centered inside the ring in determinate mode. Defaults to true when the resolved diameter is at least 40 px and not indeterminate. |
| `Size` | `float` | `40 (from preset)` | Optional explicit outer diameter in logical pixels overriding SizePreset. |
| `SizePreset` | `ControlSize` | `Medium` | Preset ring size: Small (20 px), Medium (40 px), or Large (64 px); adapts to Compact density. |
| `StrokeWidth` | `float` | `3` | Stroke thickness of the ring track and indicator arc in logical pixels. When unset, resolves from SizePreset and active density (2 / 3 / 4 px comfortable). |
| `Thickness` | `double` | `3` | Alias for StrokeWidth matching official Arc's `Thickness` property. |
| `Tone` | `ProgressRingTone` | `Accent` | Semantic indicator tone: Accent, Success, Warning, Danger, or Neutral. |
| `Value` | `double` | `0` | Current progress value clamped to [Minimum, Maximum]. |
| `CenterContent` | `Node?` | `null` | Optional custom node rendered centered inside the ring; takes precedence over the built-in readout. |
| `Content` | `Node?` | `null` | Alias for CenterContent matching official Arc's `Content` property. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom text formatter for the built-in center readout. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsComplete` | `bool` | `false` | True when determinate Percentage reaches 100. |
| `Percentage` | `int` | `0..100` | Computed whole percentage clamped to 0–100. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `ProgressRingTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` |  |
| `Success` | `1` |  |
| `Warning` | `2` |  |
| `Danger` | `3` |  |
| `Neutral` | `4` |  |

## Related

- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](/arc/wizard): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source

- `src/AwA.Arc.Primitives/Progress/ProgressRing.cs`
- NuGet package: `AwAUI.Arc`
