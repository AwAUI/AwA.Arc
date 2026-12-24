---
title: "Ridgeline"
summary: "Overlapping Gaussian KDE distribution curves with Silverman bandwidth, median OKLab shading, lifted Q1–Q3 lens, and spring morphing."
---

<Demo name="Distributions by month" />

## When to use

`Ridgeline` compares the shape, spread, skew, and multimodality of four or more distributions stacked on a common numeric domain. Each `RidgelineSeries` computes a Gaussian kernel density estimate (KDE) sampled onto a shared 96-point grid so curves morph smoothly when datasets switch, while hovering or navigating lifts the active ridge into a highlighted lens showing its Q1–Q3 middle half, median marker, and cumulative percentile cursor.

- **Monthly temperature or demand distributions**: compare 12 monthly daily-high curves across cities (`Zurich` vs. `Lisbon`) on a fixed `−5°C` to `35°C` domain so curves morph in place against a steady axis.
- **Regional response-time distributions**: expose bimodal latency clusters (such as a slow second hump near 250 ms in APAC) that a single median or bar chart completely hides.
- **Order value or resolution-time cohorts**: inspect long tails, skew, and concentration differences across teams or customer segments.
- **Multimodal structure exploration**: disable median tinting (`IsTinted = false`) or tune `Overlap` and `Bandwidth` to inspect fine density peaks without implying a rank order.

## When not to use

- **One summary number per group**: use [Bar chart](/arc/bar-chart) when comparing exact averages or totals rather than raw distributions.
- **Fewer than ~20 observations per group**: KDE curves drawn from only a handful of points are noisy; use [Bar chart](/arc/bar-chart) or [Table](/arc/table) for small sample counts.
- **A continuous metric evolving over time**: use [Line chart](/arc/line-chart) when the X-axis represents time rather than value magnitude.
- **Calendar density over days and weeks**: use [Activity heatmap](/arc/activity-heatmap).
- **Parts of a single whole**: use [Donut chart](/arc/donut-chart).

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

<Ridgeline Label="Daily highs in Zurich"
           Unit="°C"
           DomainMinimum="-5"
           DomainMaximum="35"
           Series="@_months"
           ActiveId="@_activeId.Value"
           OnActiveChanged="@((id, _) => _activeId.Value = id)" />

@code {
    readonly RidgelineSeries[] _months = RidgelineDemo.ZurichHighs;
    readonly State<string?> _activeId = new(null);
}
```

### Programmatic C# usage

```csharp
var ridgeline = new Ridgeline
{
    Label = "Response time by region",
    IsTinted = false,
    RowHeight = 36,
    Overlap = 1.8,
    DomainMinimum = 0,
    DomainMaximum = 400,
    ValueFormatter = v => $"{v:0} ms",
    Series = RidgelineDemo.RegionResponseTimes,
    OnActiveChanged = (id, series) => Console.WriteLine($"{id}: {series?.Values.Count ?? 0} samples"),
};
```

## Examples

### Untinted

Set `IsTinted = false` when every group shares the same weight and the story is the density shape itself — here three regional response-time distributions whose slow tail forms a distinct second hump.

<Demo name="Untinted" />

### Overlap, bandwidth & median guides

Tune vertical `Overlap`, toggle `ShowMedian` reference lines, or override Silverman's rule-of-thumb `Bandwidth` manually to inspect fine multimodal structure.

<Demo name="Overlap, bandwidth & median guides" />

## Anatomy and states

`Ridgeline` renders onto a retained `DrawingSurface` with zero per-frame DOM rebuilds:

1. **Row labels** (`RidgelineSeries.Label`): drawn in the left gutter (52 px wide; narrows to 36 px below 420 px width) and shortened gracefully if tight.
2. **KDE curves** (`Series`, `Overlap`, `RowHeight`, `Bandwidth`): each group is evaluated on a shared 96-point domain using Silverman's bandwidth rule (or explicit `Bandwidth`); the tallest peak rises `Overlap × RowHeight` upward into preceding rows.
3. **Median OKLab tinting & scale** (`IsTinted`, `ShowMedian`): shades each ridge by its median in OKLab with a right-aligned 5-swatch `"Median"` scale below the axis.
4. **Lifted lens ridge & reading cursor** (`Lift` 6 px): hovering or focusing a ridge lifts a copy upward, shades its Q1–Q3 middle half, marks its median, and tracks a vertical reading cursor reporting the cumulative percentile at `CursorValue`.
5. **Tooltip & value axis** (`AxisHeight` 28 px, `TickSpacing` 72 px): adaptive X-axis ticks formatted with `ValueFormatter` / `Unit` plus a spring-gliding tooltip card showing median, middle half, range, and cursor percentile.

### Data shape notes

Pass raw finite observations in `RidgelineSeries.Values` (non-finite values are skipped; avoid pre-binned histograms) and keep `Id` unique within `Series` so dataset updates match and morph existing ridges cleanly. Fix `DomainMinimum` and `DomainMaximum` whenever users toggle between datasets so the value axis holds steady.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: rows roll in sequentially from top to bottom on initial mount.
- **Dataset & domain morphing**: when `Series` or domain bounds change, every curve resamples onto the shared 96-point grid and swells, slides, or splits on a smooth 0.7 s spring.
- **Lifted ridge & tooltip**: hovering or navigating lifts the active ridge by `Lift` px and glides the floating tooltip smoothly inside the surface bounds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays row reveals, 0.7 s curve morphs, and tooltip springs; **Reduced** and **Off** snap immediately to the resolved curves and lifted state. All timing runs on `UIClock`.

## Accessibility and keyboard

- The surface exposes `role="img"`, `aria-label` (from `Label` or `Title`), and `aria-description` bound to `Summary` (enumerating every ridge's median, middle half, range, and sample count).
- Moving through ridges or sliding the cursor updates `Reading` with the lifted group's statistics and cumulative percentile.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus into or out of the chart (skipped when no finite observations exist). |
| `ArrowUp` / `ArrowDown` | Lifts the previous or next ridge (from rest, lifts the first ridge). |
| `ArrowLeft` / `ArrowRight` | Moves the reading cursor backward or forward by one axis tick step along the active ridge. |
| `Home` / `End` | Lifts the first or last ridge in the stack. |
| `Escape` | Lowers the lifted ridge and clears the reading cursor. |

## Responsive and performance notes

- **Responsive**: below 420 px width, the left row-label gutter narrows from 52 px to 36 px with ellipsis trimming; the tooltip enforces a 170 px minimum width while clamping inside the plot bounds.
- **Performance**: Gaussian KDE evaluation runs once per `Series` or domain change on the 96-point grid, so frame updates during morphing and cursor scrubbing perform lightweight curve interpolation inside `DrawingSurface.PaintSurface` with zero DOM rebuilds.

## API reference

Public properties and callbacks on `Ridgeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | Optional controlled `Id` of the lifted ridge. |
| `AxisHeight` | `double` | `28` | Height reserved for X-axis ticks and labels beneath the last row in logical pixels. |
| `Bandwidth` | `double?` | `Auto (Silverman)` | Manual Gaussian kernel bandwidth in value units; null computes Silverman's rule per series. |
| `Description` | `string?` | `null` | Optional subtitle shown beneath `Title`. |
| `DomainMaximum` | `double` | `NaN` | Fixed upper end of the value axis (`NaN`: automatic from data). |
| `DomainMinimum` | `double` | `NaN` | Fixed lower end of the value axis (`NaN`: automatic from data with 2.5× bandwidth margin). |
| `EmptyLabel` | `string` | `"No data yet"` | Centered placeholder shown when no series contain finite observations. |
| `Height` | `float` | `160` | Optional explicit chart height in logical pixels; when unset, auto-sizes from row count, overlap, axis, and median scale. |
| `IsTinted` | `bool` | `true` | Shades each ridge by its median in OKLab and shows the right-aligned 5-swatch median scale. |
| `Label` | `string?` | `null` | Accessible chart label (e.g. `"Daily highs in Zurich"`). Falls back to `Title`. |
| `Lift` | `double` | `6` | Upward elevation offset in pixels for the hovered or keyboard-selected lens ridge. |
| `Overlap` | `double` | `2.4` | How far the tallest density peak rises into rows above, in row-height units. |
| `RowHeight` | `double` | `30` | Vertical spacing per row in logical pixels. |
| `ShowCard` | `bool` | `false` | Wraps the chart in an Arc panel surface even when `Title` and `Description` are empty. |
| `ShowMedian` | `bool` | `true` | Draws the vertical median marker on resting and lifted ridges. |
| `TickSpacing` | `double` | `72` | Approximate horizontal pixels per X-axis tick. |
| `Title` | `string?` | `null` | Optional card header title. |
| `Unit` | `string?` | `null` | Optional unit suffix appended after default formatted values (e.g. `"°C"`). |
| `Width` | `float` | `560` | Optional explicit chart width in logical pixels (fills container width when unconstrained). |
| `Series` | `IReadOnlyList<RidgelineSeries>` | `[]` | Groups of raw observations drawn top-to-bottom as Gaussian kernel density curves. |
| `FormatValue` | `Func<double, string>?` | `null` | Backwards-compatible alias for `ValueFormatter`. |
| `OnActiveChanged` | `Action<string, RidgelineSeries>?` | `null` | Invoked when the active/lifted ridge changes. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats axis, tooltip, and accessible values (takes precedence over `FormatValue`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveId` | `string?` | `—` | Read-only resolved `Id` of the currently lifted ridge, or null. |
| `CursorValue` | `double?` | `—` | Read-only X-axis domain value under the active reading cursor, or null. |
| `Domain` | `ValueTuple<double, double>` | `—` | Read-only resolved `(Min, Max)` value-axis domain bounds. |
| `IsMorphing` | `bool` | `—` | Read-only flag indicating whether dataset or domain morphing springs are active. |
| `Reading` | `string?` | `—` | Read-only live accessible reading for the lifted ridge and cursor percentile. |
| `Summary` | `string` | `—` | Read-only accessible chart summary enumerating every ridge's median, middle half, range, and sample count. |

## Supporting types

### `RidgelineSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to match and morph ridges across dataset updates. |
| `Label` | `string` | `—` | Display name shown in the left row gutter, tooltip, and summary. |
| `Values` | `IReadOnlyList<double>` | `—` | Raw finite numeric observations used to compute the Gaussian KDE curve. |
| `Color` | `Color?` | `—` | Optional explicit fill/stroke color overriding OKLab median tinting. |

## Related

- [Bar chart](/arc/bar-chart): Compare one summary metric per group rather than full distributions.
- [Line chart](/arc/line-chart): Plot continuous measures against a time axis.
- [Streamgraph](/arc/streamgraph): Show how stacked layer totals evolve over time.
- [Activity heatmap](/arc/activity-heatmap): Inspect daily counts across a 7-row calendar grid.

## Source

- `src/AwA.Arc.Charts/Charts/Ridgeline.cs`
- NuGet package: `AwAUI.Arc`
