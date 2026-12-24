---
title: "Stats band"
summary: "Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid."
---

<Demo name="Stats band" />

## When to use

`StatsBand` presents three or four headline proof metrics side by side, pairing each `AnimatedCounter` figure with a `Badge` delta, a mini `Sparkline` trajectory (`ShowArea = true`, `ShowEndDot = true`), and an interactive methodology bar below. Visitors can switch between a `Hairline Grid` layout (ruled with subtle dividers) and a `Plain` card layout, and click or hover any stat tile to inspect its `ContextLine` verification note.

- **Marketing proof sections**: back up reliability, performance, or adoption claims (`99.99%` uptime, `38 ms` cold start, `18,400+` workspaces) directly beneath a hero banner.
- **Investor and about pages**: combine headline KPIs with concise methodology notes explaining how each figure was measured.
- **Product benchmark strips**: visualize directional improvement (`Trend`) alongside signed delta badges.

## When not to use

- **Live telemetry dashboards with filtering and drilldowns**: use [Metrics dashboard](/arc/metrics-dashboard) or [Metric card](/arc/metric-card) for operational product telemetry.
- **Many metrics beyond four tiles**: split across separate sections or use [Data grid](/arc/data-grid) / [Table](/arc/table) when presenting a full scorecard.
- **Single standalone counter**: use [Animated counter](/arc/animated-counter) directly when only one number needs to count up.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<StatsBand Heading="Proven at production scale"
           Subheading="Click any stat to inspect its methodology and sparkline trajectory." />
```

### C#

```csharp
using AwA.Arc.Blocks;

var statsBand = new StatsBand
{
    Heading = "Verified platform benchmarks",
    Subheading = "Click or hover any metric to read how the numbers were measured.",
    Stats =
    [
        new("s1", "Median response", 38, "N0", null, " ms", "-52% YoY", "Measured at the edge across 34 regions.", [82, 74, 65, 58, 49, 43, 38]),
        new("s2", "Production uptime", 99.99, "N2", null, "%", "0 Sev-1 incidents", "Audited trailing 12-month SLA.", [99.95, 99.97, 99.98, 99.98, 99.99, 99.99, 99.99]),
        new("s3", "Active teams", 18400, "N0", null, "+", "+24% YoY", "Verified across 42 countries with SSO enabled.", [112, 125, 138, 149, 162, 171, 184]),
    ],
};
```

### Anatomy and states

1. **Header bar**: Renders `ArcIcons.ChartBar`, `Heading`, `Subheading`, and a right-aligned layout switcher (`Hairline Grid` vs `Plain` pill buttons).
2. **Metric grid (`grid-cols-1 sm:grid-cols-2 lg:grid-cols-4`)**:
   - **Hairline Grid mode (`_hairlineGrid = true`)**: Renders `gap-px bg-border-subtle border-b border-border-subtle` so `1px` row and column hairlines align cleanly across 1-column, 2×2, and 4-column layouts; the active tile highlights with `bg-surface-muted` while resting tiles use `bg-surface hover:bg-surface-muted`.
   - **Plain mode (`_hairlineGrid = false`)**: Tiles render with `gap-4` whitespace; the active tile highlights with `rounded-panel border border-accent bg-accent-subtle/20`.
3. **Stat tile (`<button type="button">`)**: Contains the metric `Label`, `BadgeVariant.Success` delta pill, `AnimatedCounter` (`AnimateOnView = true`, `tabular-nums`), and decorative `Sparkline` (`140 × 30` with filled area, end dot, `AnimateOnMount = true`, `IsInteractive = false`, and `aria-hidden="true"`). Clicking, hovering, or focusing a tile updates the active stat.
4. **Methodology context bar**: Docked beneath the grid (`bg-surface-muted/35`), displaying `ArcIcons.Info` and `"{Label}: {ContextLine}"` for the active stat.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Each headline value uses `AnimatedCounter` (`AnimateOnView = true`, `tabular-nums`) so digits roll smoothly into place without horizontal layout shift, paired with a `Sparkline` (`AnimateOnMount = true`).
- Tile hover/selection highlights transition background and border colors smoothly (`transition-colors`), honoring `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).

## Accessibility and keyboard

- Each stat tile is a native `<button type="button">` with `aria-pressed="true" | "false"`, a `focus-visible:ring-2` inset focus ring, and `OnFocus` / `OnClick` / `OnPointerEnter` handlers that keep the bottom methodology bar synced during keyboard navigation (`Tab` / `Shift+Tab`, `Enter` / `Space`). Decorative sparklines inside the tiles set `IsInteractive = false` and `aria-hidden="true"`.
- Every metric pairs its `AnimatedCounter` value (`Prefix` + formatted `Value` + `Suffix`) with an explicit `Label`, `Delta` badge, and full `ContextLine` description in the bottom bar so information is never conveyed by color or sparkline shape alone.
- The `Hairline Grid` and `Plain` toggle pills are standard focusable buttons reachable via `Tab` and activated with `Enter` or `Space`.
- Provide an `aria-label` via `Rest` when placing `StatsBand` inside a standalone page landmark.

## Responsive behavior

- Adapts cleanly across breakpoints: 1 column on narrow phones (`grid-cols-1`), 2 columns on `sm` screens (`sm:grid-cols-2`), and 4 columns on `lg` viewports (`lg:grid-cols-4`).
- In `Hairline Grid` mode, `gap-px` over `bg-border-subtle` keeps `1px` horizontal and vertical hairlines crisp across single-column, `2×2` (`sm`), and `4`-column (`lg`) grids.

## API reference

Public properties on `StatsBand` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Proven at production scale"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Click any stat to inspect its methodology and sparkline trajectory."` | Descriptive subheading displayed beneath `Heading`. |
| `Stats` | `IReadOnlyList<StatBandItem>?` | `null` | Stat tiles rendered in the band; defaults to 4 built-in production benchmark tiles when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `StatBandItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier tracking which stat tile is currently active in the methodology context bar. |
| `Label` | `string` | `—` | Metric title shown at the top-left of the tile and prefixed in the context bar. |
| `Value` | `double` | `—` | Numeric target animated by `AnimatedCounter`. |
| `Format` | `string` | `—` | Standard .NET numeric format string passed to `AnimatedCounter` (for example `"N0"`, `"N1"`, `"N2"`). |
| `Prefix` | `string?` | `—` | Optional prefix rendered before `Value` (for example `"$"`). |
| `Suffix` | `string?` | `—` | Optional suffix rendered after `Value` (for example `"+"`, `"%"`, `" ms"`, `"M"`). |
| `Delta` | `string` | `—` | Short comparison string rendered inside the `BadgeVariant.Success` pill (for example `"+24% YoY"`). |
| `ContextLine` | `string` | `—` | Verification or methodology sentence shown in the bottom bar when the stat is focused or hovered. |
| `Trend` | `double[]` | `—` | Ordered series of numeric samples rendered inside the tile's `Sparkline`. |

## Related

- [Logo marquee](/arc/logo-marquee): Continuously scrolling horizontal row of customer wordmarks.
- [Logo field](/arc/logo-field): Interactive customer logo grid opening case study cards.
- [Studio perspectives](/arc/studio-perspectives): Rotating editorial testimonial stage with star ratings.
- [Metric card](/arc/metric-card): Single operational KPI card for dashboards.
- [Animated counter](/arc/animated-counter): Standalone rolling numeric counter primitive.
- [Metrics dashboard](/arc/metrics-dashboard): Multi-chart analytics workspace for live telemetry.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/StatsBand.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
