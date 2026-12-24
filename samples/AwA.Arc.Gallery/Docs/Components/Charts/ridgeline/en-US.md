---
title: "Ridgeline"
summary: "Overlapping Gaussian KDE distribution curves with Silverman bandwidth, median markers and ridge lifting."
---

<Demo name="Distributions by month" />

## When to use

`Ridgeline` — Overlapping Gaussian KDE distribution curves with Silverman bandwidth, median markers and ridge lifting.

- Use when you need overlapping Gaussian KDE distribution curves with Silverman bandwidth, median markers and ridge lifting.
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

## Examples

### Untinted

Disable median tinting when every group shares the same weight and the story is the shape itself — here three regional response-time distributions whose slow tail forms a distinct second hump.

<Demo name="Untinted" />

### Overlap, bandwidth & median guides

Tune vertical overlap, toggle median reference lines, or override Silverman's rule-of-thumb bandwidth manually to inspect fine multimodal structure.

<Demo name="Overlap, bandwidth & median guides" />

## Anatomy and states

Use Ridgeline when comparing the shape, skew, and multimodality of four or more distributions on a common numeric scale. Keep DomainMinimum and DomainMaximum fixed whenever users switch datasets so curves morph in place against a steady axis.

`Ridgeline` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from AwA.Arc: per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing, median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight, vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding canvas tooltip — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep DomainMinimum and DomainMaximum fixed whenever users switch datasets so curves morph in place against a steady axis.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from AwA.Arc: per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing, median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight, vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding canvas tooltip — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- **Semantic roles**: `img`.
- **ARIA attributes**: `aria-description`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from AwA.Arc: per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing, median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight, vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding canvas tooltip — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `Ridgeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | Optional controlled id of the lifted ridge. |
| `AxisHeight` | `double` | `28` | Height reserved for the X-axis ticks and labels beneath the last row (default 28). |
| `Bandwidth` | `double?` | `Auto (Silverman)` | Manual Gaussian kernel bandwidth in value units; null computes Silverman's rule per series. |
| `Description` | `string?` | `null` | Optional subtitle shown beneath Title. |
| `DomainMaximum` | `double` | `NaN` | Fixed upper end of the value axis (NaN: automatic). |
| `DomainMinimum` | `double` | `NaN` | Fixed lower end of the value axis (NaN: auto from data with 2.5× bandwidth room + nice rounding). |
| `EmptyLabel` | `string` | `"No data yet"` | Centered placeholder shown when no series contain finite observations. |
| `Height` | `float` | `160` | Optional explicit chart height in logical pixels. When unset, auto-sizes from row count, overlap, axis, and median scale. |
| `IsTinted` | `bool` | `true` | Shades each ridge by its median in OKLab and shows the right-aligned 5-swatch median scale. |
| `Label` | `string?` | `null` | Accessible chart label (e.g. "Daily highs in Zurich"). Falls back to Title. |
| `Lift` | `double` | `6` | Upward elevation offset in pixels for the hovered or keyboard-selected lens ridge. |
| `Overlap` | `double` | `2.4` | How far the tallest density peak rises into rows above, in row-height units. |
| `RowHeight` | `double` | `30` | Vertical spacing per row in logical pixels. |
| `ShowCard` | `bool` | `false` | Wraps the chart in an Arc panel surface even when Title and Description are empty. |
| `ShowMedian` | `bool` | `true` | Draws the vertical median marker on resting and lifted ridges. |
| `TickSpacing` | `double` | `72` | Approximate pixels per axis tick (default 72). |
| `Title` | `string?` | `null` | Optional card header title. When null/empty along with Description, renders frameless unless ShowCard is true. |
| `Unit` | `string?` | `null` | Optional unit suffix appended after default formatted values (e.g. "°C"). |
| `Width` | `float` | `560` | Optional explicit chart width in logical pixels. When unset, fills container width (560 px fallback when unconstrained). |
| `Series` | `IReadOnlyList<RidgelineSeries>` | `[]` | Groups of raw observations drawn top-to-bottom as Gaussian kernel density curves. |
| `FormatValue` | `Func<double, string>?` | `null` | Legacy alias for ValueFormatter. |
| `OnActiveChanged` | `Action<string, RidgelineSeries>?` | `null` | Invoked when the active/lifted ridge changes. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats axis, tooltip, and accessible values (official Arc property name; takes precedence over FormatValue). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveId` | `string?` | `not extracted` | Read-only current active id state exposed by the component. |
| `CursorValue` | `double?` | `not extracted` | Read-only cursor value state exposed by the component. |
| `Domain` | `ValueTuple<double, double>` | `not extracted` | Read-only domain state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | Read-only is morphing state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Live accessible reading for the lifted ridge and optional cursor percentile. |
| `Summary` | `string` | `not extracted` | Accessible chart summary enumerating every ridge's median, middle half, range, and observation count. |

## Supporting types

### `RidgelineSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible name describing what is measured (e.g. "Daily highs in Zurich"). Falls back to Title. |
| `Values` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/Ridgeline.cs`
- NuGet package: `AwAUI.Arc`
