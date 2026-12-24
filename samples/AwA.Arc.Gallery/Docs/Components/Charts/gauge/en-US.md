---
title: "Gauge"
summary: "Configurable radial arc gauge (180°–360°) with rolling numeric readout, OKLab threshold transitions, ticks, target marker, and needle."
---

<Demo name="Thresholds & OKLab live sweep" />

## When to use

`Gauge` answers one immediate question: where does a current reading sit inside a known operational range? It renders a smooth radial arc (`270°` by default, or `220°` / `180°` semi-circle), a centered rolling-digit percentage or custom-unit readout, optional `GaugeThreshold` state labels with perceptually uniform OKLab color transitions, and optional threshold zone bands, scale ticks, benchmark `Target` notch, and precision needle.

- **Disk or memory usage on an admin console**: display `72%` (`360 of 500 GB`) across `Healthy`, `Filling up`, and `Critical` thresholds so operational state communicates through both OKLab color and text.
- **Health or risk scores on a custom domain**: set `Min="300"` and `Max="850"` with threshold bands in domain units (`From="300"`, `520`, `700`) so readers see both the real score and its standing without manual conversion.
- **Error budget or SLA compliance tiles**: fix `Tone = GaugeTone.Danger` or add a `Target` benchmark marker to highlight when monthly error budget consumption passes policy limits.
- **Multi-metric telemetry clusters**: pair three compact gauges side-by-side for CPU load, API latency (`Unit="ms"`), and storage throughput (`Unit="GB"`).

## When not to use

- **Completion progress of a running job or upload**: use [Progress](/arc/progress) for deterministic or indeterminate task progress.
- **Billing quota consumed over a renewal cycle**: use [Usage meter](/arc/usage-meter) when renewal dates, overage allowances, and plan limits matter.
- **Trends evolving over time**: use [Sparkline](/arc/sparkline) or [Line chart](/arc/line-chart); a radial gauge shows a single snapshot rather than history.
- **Parts of a whole adding up to 100%**: use [Donut chart](/arc/donut-chart) or [Split bar](/arc/split-bar).
- **A headline KPI with period-over-period delta**: use [Metric card](/arc/metric-card) when change vs. prior period is the focal message.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and chart controls once during application startup:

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
       Detail="@($"{Math.Round(_value.Value * 5):0} of 500 GB")"
       Thresholds="@GaugeDemo.DiskThresholds" />

@code {
    readonly State<double> _value = new(72);
}
```

### Programmatic C# usage

```csharp
var gauge = new Gauge
{
    Value = 640,
    Min = 300,
    Max = 850,
    Label = "Ingestion health",
    Detail = "640 of 850",
    SweepAngle = 220,
    ShowThresholdBands = true,
    ShowTicks = true,
    ShowNeedle = true,
    Target = 720,
    Thresholds =
    [
        new GaugeThreshold(300, GaugeTone.Danger, "At risk"),
        new GaugeThreshold(520, GaugeTone.Warning, "Fair"),
        new GaugeThreshold(700, GaugeTone.Success, "Strong"),
    ],
};
```

## Examples

### Sweep geometry, bands, ticks, target & needle

Configure `SweepAngle` for `180°` semi-circles, `220°` radial dials, or `270°` Arc rings, and layer cached `ShowThresholdBands`, `ShowTicks`, `Target` benchmark notches, and a precision `ShowNeedle` indicator.

<Demo name="Sweep geometry, bands, ticks, target & needle" />

### Custom ranges & multi-metric cluster

Map arbitrary domains (such as `300–850` health scores) to whole percentages, or supply custom units like `"ms"` and `"GB"` (`ShowAsPercent = null` automatically displays raw domain values when `Unit` is not `"%"`).

<Demo name="Custom ranges & multi-metric cluster" />

## Anatomy and states

`Gauge` renders onto a retained `DrawingSurface` with zero per-frame DOM rebuilds:

1. **Track & value arc**: rounded-cap background track (`TrackColor`) and active fill arc (`SweepAngle` default `270°`, centered symmetrically unless `StartAngle` is set).
2. **Overlays** (`ShowThresholdBands`, `ShowTicks`, `Target`, `ShowNeedle`): optional tinted zone segments, inner radial ticks (`TickCount` 10), benchmark notch across the track, and precision pointer needle.
3. **Center readout**: rolling-digit percentage (`ShowAsPercent = true` or default when `Unit` is `null` / `"%"`) or formatted raw value (`ValueFormatter` / custom `Unit`), paired with the active `GaugeThreshold.Label` status line underneath.
4. **Captions & legend** (`Label`, `Detail`, `ShowLegend`): primary caption `CaptionGap` (10 px) below the dial, optional muted `Detail` line, and optional compact threshold legend beneath.
5. **Hover inspection** (`AllowHoverInspect`, `ShowTooltip`): moving the pointer along the radial arc previews the corresponding value, percentage, and threshold band (`OnInspectChanged`).

### Threshold resolution

`GaugeThreshold` entries specify `From` in the gauge's `Min..Max` units (not percentages). Bands sort ascending by `From`, and the highest band where the live displayed count `>= From` determines `CurrentThreshold`, ring color, and status text.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: when `AnimateOnMount = true`, the arc sweeps from `Min` to `Value` on a critically damped reveal spring.
- **Value updates**: the arc length sweeps on `ArcMotionPresets.Morph` while the centered digits roll smoothly; ring and status colors transition perceptually in OKLab at the exact moment the live count crosses a `GaugeThreshold.From` boundary, while status text crossfades via BlurSwap.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays arc sweeps, OKLab color blends, and rolling digits; **Reduced** and **Off** snap immediately to the target reading and threshold state. All animation runs on `UIClock`.

## Accessibility and keyboard

- `Gauge` is a read-only display and takes no keyboard focus.
- The root element exposes `role="meter"` with `aria-label` (from `Label`), `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext` combining the reading and active threshold label (e.g. `"72%, Filling up"`).
- Decorative dial geometry marks `aria-hidden="true"` so screen readers announce the clean semantic meter state rather than SVG-like primitives.

## Responsive and performance notes

- **Responsive**: `Size` (`DialMaxWidth`, default 176 px) caps the dial width while shrinking proportionally inside narrower containers; typography and status box minimums keep centered digits stable across state changes.
- **Performance**: threshold bands, tick marks, and tabular digit glyphs are cached on the retained `DrawingSurface` so hover inspection and value sweeps incur zero DOM rebuilds (`BuildCount` stays constant).

## API reference

Public properties and callbacks on `Gauge`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowHoverInspect` | `bool` | `true` | Enables interactive pointer hover inspection along the radial arc. |
| `AnimateOnMount` | `bool` | `true` | Plays the critically damped first-view reveal fill on mount under `Full` motion. |
| `CaptionGap` | `double` | `10` | Vertical space between the bottom of the dial and the caption in logical pixels. |
| `Detail` | `string?` | `null` | Secondary muted caption below `Label` (e.g. `"360 of 500 GB"`). |
| `DialMaxWidth` | `double` | `176` | Alias for `Size`. |
| `FillColor` | `Color?` | `null` | Optional explicit ring color override. |
| `Label` | `string?` | `null` | Primary caption under the dial and accessible meter name. |
| `Max` | `double` | `100` | Upper bound of the scale. |
| `Maximum` | `double` | `100` | Alias for `Max`. |
| `Min` | `double` | `0` | Lower bound of the scale. |
| `Minimum` | `double` | `0` | Alias for `Min`. |
| `RingThickness` | `double` | `9` | Ring stroke width in the 100-wide viewBox when `StrokeWidth` is not explicitly set. |
| `ShowAsPercent` | `bool?` | `null` | Explicitly chooses percentage (`0..100%`) vs. raw value readout. When null, uses percentages when `Unit` is null or `"%"`, and raw values for custom units. |
| `ShowLegend` | `bool` | `false` | Shows a compact threshold band legend beneath the dial when `Thresholds` are configured. |
| `ShowNeedle` | `bool` | `false` | Draws a precision pointer indicator tracking the animated sweep angle. |
| `ShowThresholdBands` | `bool` | `false` | Renders tinted threshold zone segments and boundary notches along the track. |
| `ShowTicks` | `bool` | `false` | Draws radial scale ticks along the inner edge of the arc (including major ticks at threshold boundaries). |
| `ShowTooltip` | `bool` | `true` | Shows the interactive hover inspection tooltip along the radial arc. |
| `Size` | `float` | `176` | Dial width in logical pixels. |
| `StartAngle` | `double?` | `null` | Optional start angle in degrees clockwise from 12 o'clock (null centers the arc symmetrically over the top). |
| `StrokeWidth` | `float` | `15.84` | Ring stroke thickness in logical pixels (scales proportionally from `RingThickness` when unset). |
| `SweepAngle` | `double` | `270` | Radial arc sweep in degrees (`180°` semi-circle, `220°` dial, `270°` default, up to `360°`). |
| `Target` | `double?` | `null` | Optional benchmark value rendered as a crisp notch across the ring. |
| `Thickness` | `float` | `15.84` | Alias for `StrokeWidth`. |
| `TickCount` | `int` | `10` | Number of scale tick divisions drawn when `ShowTicks` is true. |
| `Tone` | `GaugeTone` | `Accent` | Semantic tone (`Accent`, `Success`, `Warning`, `Danger`) when no threshold band applies. |
| `TrackColor` | `Color?` | `null` | Optional background track color override. |
| `Unit` | `string?` | `"%"` | Baseline-aligned unit suffix; custom units automatically display raw domain values. |
| `Value` | `double` | `0` | Current reading clamped between `Min` and `Max`. |
| `Thresholds` | `IList<GaugeThreshold>` | `[]` | Named bands (`From`, `Tone`, `Label`, `Color`) driving live OKLab ring color and status subtitle. |
| `OnInspectChanged` | `Action<GaugeInspectInfo?>?` | `null` | Raised when pointer hover inspection enters, moves along, or leaves the arc. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom formatter for the centered numeric readout. |
| `Class` | `string?` | `null` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `—` | Diagnostic counter of `Build()` executions (constant across animation frames and hover). |
| `CurrentRingColor` | `Color` | `—` | Read-only resolved OKLab color currently rendered on the value arc. |
| `CurrentTextColor` | `Color` | `—` | Read-only resolved color currently rendered on the threshold status line. |
| `CurrentThreshold` | `GaugeThreshold?` | `—` | Read-only active `GaugeThreshold` matching the live displayed value, or null. |
| `DialCenter` | `Point` | `—` | Read-only geometric center point of the dial inside the `DrawingSurface`. |
| `DigitsText` | `string` | `—` | Read-only formatted center number text without unit suffix. |
| `DisplayValue` | `double` | `—` | Read-only live animated value currently rendered on the dial. |
| `DrawnSweep` | `double` | `—` | Read-only live animated arc sweep angle in degrees. |
| `HoveredInfo` | `GaugeInspectInfo?` | `—` | Read-only inspection payload at the current pointer angle, or null. |
| `IsAnimating` | `bool` | `—` | Read-only flag indicating whether arc sweep, color blend, or digit springs are running. |
| `PaintCount` | `int` | `—` | Diagnostic counter of `DrawingSurface` paint passes. |
| `Percent` | `int` | `—` | Read-only rounded whole percentage (`0..100`) across `Min..Max`. |
| `ReadoutInk` | `Rect` | `—` | Read-only bounding rectangle of the centered numeric readout. |
| `StatusText` | `string` | `—` | Read-only resolved threshold status label currently shown under the digits. |
| `ValueText` | `string` | `—` | Read-only full reading text combining `DigitsText` and `Unit`. |

## Supporting types

### `GaugeInspectInfo` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | Domain value corresponding to the hovered angle along the arc. |
| `Fraction` | `double` | `—` | Normalized fraction (`0..1`) along the active sweep range. |
| `Percent` | `int` | `—` | Rounded percentage (`0..100`) at the hovered angle. |
| `Threshold` | `GaugeThreshold?` | `—` | Threshold band active at the hovered value, if any. |
| `RingPoint` | `Point` | `—` | Surface coordinates of the hovered point on the ring centerline. |

### `GaugeThreshold` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `From` | `double` | `—` | Lower threshold bound in the gauge's `Min..Max` units. |
| `Tone` | `GaugeTone` | `—` | Ring and status label tone applied while the live reading is in this band. |
| `Label` | `string` | `—` | State name shown under the digits (e.g. `"Healthy"`, `"Filling up"`, `"Critical"`). |
| `Color` | `Color?` | `—` | Optional explicit color override for this threshold band. |

### `GaugeTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Uses theme `Accent` for the ring and `AccentStrong` for the status text. |
| `Success` | `1` | Semantic success tone for healthy readings. |
| `Warning` | `2` | Semantic warning tone for elevated or approaching-limit readings. |
| `Danger` | `3` | Semantic danger tone for critical or over-limit readings. |

## Related

- [Progress](/arc/progress): Linear indicator for task completion and ongoing operations.
- [Usage meter](/arc/usage-meter): Plan quota and billing consumption bar with renewal context.
- [Donut chart](/arc/donut-chart): Segmented circular ring showing how multiple parts compose a whole.
- [Animated counter](/arc/animated-counter): Standalone rolling-digit KPI readout without a radial arc.
- [Metric card](/arc/metric-card): Card pairing a headline value with period-over-period change and trendline.

## Source

- `src/AwA.Arc.Charts/Charts/Gauge.cs`
- NuGet package: `AwAUI.Arc`
