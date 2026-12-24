---
title: "Gauge"
summary: "220-degree radial arc gauge with smooth track and centered value readout."
---

<Demo name="Thresholds & OKLab live sweep" />

## When to use

`Gauge` — 220-degree radial arc gauge with smooth track and centered value readout.

- Use when you need 220-degree radial arc gauge with smooth track and centered value readout.
- **Executive and product dashboards**: track trends, category comparisons, and composition cleanly with theme-reactive series palettes.
- **Compact inline telemetry**: embed sparklines, animated counters, or gauges directly inside KPI cards and table cells.
- **Distribution and cohort exploration**: inspect densities, period-over-period shifts, and calendar activity interactively.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Gauge Value="@_value.Value"
       Label="Disk usage"
       Detail="360 of 500 GB"
       Thresholds="@GaugeDemo.DiskThresholds" />
```

## Examples

### Sweep geometry, bands, ticks, target & needle

Configure SweepAngle for 180° semi-circles, 220° radial dials, or 270° Arc rings, and layer cached threshold zone bands, scale ticks, target benchmark notches, and a precision needle indicator.

<Demo name="Sweep geometry, bands, ticks, target & needle" />

### Custom ranges & multi-metric cluster

Map arbitrary domains (such as 300–850 health scores) to whole percentages or display custom units like ms and GB directly beside the rolling readout.

<Demo name="Custom ranges & multi-metric cluster" />

## Anatomy and states

Pair Gauge with named GaugeThreshold bands whenever a bounded reading has operational limits (disk, CPU, quota, health score) so state communicates through both OKLab color and text.

`Gauge` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Supports configurable radial sweep angles (270° Arc default, 220° classic, 180° semi-circle), rounded-cap track & leading-cap fade-in, named GaugeThreshold bands with optional color bands and radial scale ticks, target benchmark marker, needle indicator, spring-animated value sweep & rolling-digit counter, perceptually uniform OKLab color transitions triggered exactly when the moving count crosses a threshold boundary, BlurSwap status/caption lines, interactive pointer hover inspection, Light/Dark OKLCH tokens, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `meter`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Supports configurable radial sweep angles (270° Arc default, 220° classic, 180° semi-circle), rounded-cap track & leading-cap fade-in, named GaugeThreshold bands with optional color bands and radial scale ticks, target benchmark marker, needle indicator, spring-animated value sweep & rolling-digit counter, perceptually uniform OKLab color transitions triggered exactly when the moving count crosses a threshold boundary, BlurSwap status/caption lines, interactive pointer hover inspection, Light/Dark OKLCH tokens, and Full/Reduced/Off motion compliance.
- **Performance**: High-performance 1:1 port of official `AwA.Arc/Charts/Gauge` built on a retained DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `Gauge`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowHoverInspect` | `bool` | `true` | Enables interactive pointer hover inspection along the radial arc (default true, zero DOM rebuilds). |
| `AnimateOnMount` | `bool` | `true` | Plays the critically-damped first-view reveal fill on mount under Full motion. |
| `CaptionGap` | `double` | `10` | Vertical space between the bottom of the dial and the caption (default 10 px). |
| `Detail` | `string?` | `null` | Secondary muted caption below Label (e.g. "360 of 500 GB"). |
| `DialMaxWidth` | `double` | `176` | Alias for Size matching official `AwA.Arc` `DialMaxWidth`. |
| `FillColor` | `Color?` | `null` | Optional explicit ring color override. |
| `Label` | `string?` | `null` | Primary caption under the dial and accessible meter name. |
| `Max` | `double` | `100` | Upper bound of the scale (default 100). |
| `Maximum` | `double` | `100` | Alias for Max matching official `AwA.Arc.Gauge.Maximum`. |
| `Min` | `double` | `0` | Lower bound of the scale (default 0). |
| `Minimum` | `double` | `0` | Alias for Min matching official `AwA.Arc.Gauge.Minimum`. |
| `RingThickness` | `double` | `9` | Ring stroke width in the 100-wide viewBox when StrokeWidth is not explicitly set (default 9). |
| `ShowAsPercent` | `bool?` | `null` | Explicitly chooses percentage readout (0..100%) vs raw value readout. When null (default), shows percentages when Unit is null or "%", and raw values for custom units. |
| `ShowLegend` | `bool` | `false` | Shows a compact threshold band legend beneath the dial when thresholds are configured (default false). |
| `ShowNeedle` | `bool` | `false` | Draws a precision pointer indicator tracking the animated sweep angle. |
| `ShowThresholdBands` | `bool` | `false` | Renders tinted threshold zone segments and boundary notches along the track. |
| `ShowTicks` | `bool` | `false` | Draws delicate radial scale ticks along the inner edge of the arc (including major ticks at threshold boundaries). |
| `ShowTooltip` | `bool` | `true` | Shows the interactive hover inspection tooltip along the radial arc (default true). |
| `Size` | `float` | `176` | Dial width in logical pixels (default 176, matching AwA.Arc `DialMaxWidth`). |
| `StartAngle` | `double?` | `null` | Optional start angle in degrees clockwise from 12 o'clock (null centers the arc symmetrically over the top). |
| `StrokeWidth` | `float` | `15.84` | Ring stroke thickness in logical pixels. When unset, scales proportionally from RingThickness (default 9 in the 100-wide viewBox => 15.84 px at 176 px). |
| `SweepAngle` | `double` | `270` | Radial arc sweep in degrees (180° semi-circle, 220° dial, 270° Arc default, up to 360°). |
| `Target` | `double?` | `null` | Optional benchmark value rendered as a crisp notch across the ring. |
| `Thickness` | `float` | `15.84` | Alias for StrokeWidth. |
| `TickCount` | `int` | `10` | Number of scale tick divisions drawn when ShowTicks is true (default 10). |
| `Tone` | `GaugeTone` | `Accent` | Semantic tone (Accent, Success, Warning, Danger) when no threshold band applies. |
| `TrackColor` | `Color?` | `null` | Optional background track color override (defaults to AwA.Arc's 13% opacity ring color). |
| `Unit` | `string?` | `"%"` | Baseline-aligned unit suffix; custom units automatically display raw values. |
| `Value` | `double` | `0` | Current reading clamped between Min and Max; animates with Morph sweep and Smooth counting. |
| `Thresholds` | `IList<GaugeThreshold>` | `Empty` | Named bands (From, Tone, Label, Color) driving live OKLab ring color and status subtitle. |
| `OnInspectChanged` | `Action<GaugeInspectInfo?>?` | `null` | Raised when pointer hover inspection enters, moves along, or leaves the arc. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom formatter for the centered numeric readout. |
| `Class` | `string?` | `null` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (strictly constant across animation frames and hover). |
| `CurrentRingColor` | `Color` | `not extracted` | Read-only current ring color state exposed by the component. |
| `CurrentTextColor` | `Color` | `not extracted` | Read-only current text color state exposed by the component. |
| `CurrentThreshold` | `GaugeThreshold?` | `not extracted` | Read-only current threshold state exposed by the component. |
| `DialCenter` | `Point` | `not extracted` | Read-only dial center state exposed by the component. |
| `DigitsText` | `string` | `not extracted` | Read-only digits text state exposed by the component. |
| `DisplayValue` | `double` | `not extracted` | Read-only display value state exposed by the component. |
| `DrawnSweep` | `double` | `not extracted` | Read-only drawn sweep state exposed by the component. |
| `HoveredInfo` | `GaugeInspectInfo?` | `not extracted` | Read-only hovered info state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |
| `Percent` | `int` | `not extracted` | Read-only percent state exposed by the component. |
| `ReadoutInk` | `Rect` | `not extracted` | Read-only readout ink state exposed by the component. |
| `StatusText` | `string` | `not extracted` | Read-only status text state exposed by the component. |
| `ValueText` | `string` | `not extracted` | Read-only value text state exposed by the component. |

## Supporting types

### `GaugeInspectInfo` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Fraction` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Percent` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Threshold` | `GaugeThreshold?` | `—` | Structured data supplied by the consuming application. |
| `RingPoint` | `Point` | `—` | Structured data supplied by the consuming application. |

### `GaugeThreshold` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `From` | `double` | `—` | Lowest value of the band, in the gauge's value units. |
| `Tone` | `GaugeTone` | `—` | Ring and status label tone while the value is in this band. |
| `Label` | `string` | `—` | State name shown under the number, such as "Healthy", "Filling up", or "Critical". |
| `Color` | `Color?` | `—` | Optional explicit color override for this threshold band. |

### `GaugeTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | The theme accent (ring `Accent`, status label `AccentStrong`). |
| `Success` | `1` | Semantic success color. |
| `Warning` | `2` | Semantic warning color. |
| `Danger` | `3` | Semantic danger color. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/Gauge.cs`
- NuGet package: `AwAUI.Arc`
