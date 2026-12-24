---
title: "Animated counter"
summary: "Spring-driven numeric readout powered by MotionValue and ArcFormatting."
---

<Demo name="Directional odometer & spring counter" />

## When to use

`AnimatedCounter` — Spring-driven numeric readout powered by MotionValue and ArcFormatting.

- Use when you need spring-driven numeric readout powered by MotionValue and ArcFormatting.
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
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <AnimatedCounter Label="Monthly recurring revenue"
                     Value="@_value.Value"
                     Prefix="$"
                     UseRollingDigits="true"
                     Class="text-4xl font-bold tracking-tight" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v - 1_000))">-1,000</Button>
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 125))">+125</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _value.Update(v => v + 1_000))">+1,000</Button>
        <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => _value.Value = 48_250)">Reset</Button>
    </div>
</div>

@code {
    readonly State<double> _value = new(48_250);
}
```

## Examples

### Billing headline trio

Roll Revenue, Active users, and Conversion simultaneously with tabular numeral alignment so neighbouring KPI cards never jitter.

<Demo name="Billing headline trio" />

### Falloff curves & shortest-turn wheels

Compare Linear (1 - d), Eased (number-field curve), and None (solid clipped strip) falloffs alongside shortest-turn wheel wrapping and staggered zero-to-value reveal.

<Demo name="Falloff curves & shortest-turn wheels" />

### Compact, locale & custom formatters

Switch between Compact K/M/B notation, locale-aware separators (en-US / de-DE), negative deltas, and arbitrary ValueFormatter lambdas.

<Demo name="Compact, locale & custom formatters" />

## Anatomy and states

Use AnimatedCounter for headline KPIs, live telemetry, and billing prices. Tabular cached glyphs keep column widths rock steady and animate at 60fps with zero per-frame DOM rebuilds.

`AnimatedCounter` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- Odometer rolling-digit and spring-counting numeric display ported 1:1 from official `AwA.Arc/Charts/AnimatedCounter` and `AwA.Arc.Core/Primitives/RollingDigits`.
- Supports both true directional per-digit place-value-keyed rolling drums (UseRollingDigits = true) with smooth column width morphing on Morph and smooth analytical spring-driven continuous numeric counting (UseRollingDigits = false).
- Rendered via a retained DrawingSurface with cached tabular TextLayout glyphs so animation frames perform zero DOM rebuilds and stop the UIClock immediately upon settle or unmount.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Rendered via a retained DrawingSurface with cached tabular TextLayout glyphs so animation frames perform zero DOM rebuilds and stop the UIClock immediately upon settle or unmount.
- **Performance**: Rendered via a retained DrawingSurface with cached tabular TextLayout glyphs so animation frames perform zero DOM rebuilds and stop the UIClock immediately upon settle or unmount.
- **Performance**: Tabular cached glyphs keep column widths rock steady and animate at 60fps with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `AnimatedCounter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateOnView` | `bool` | `false` | Rolls every digit up from zero with staggered reveal spring on first mount under Full motion. |
| `Compact` | `bool` | `false` | Formats large values via ArcFormatting.Compact (K/M/B). |
| `CultureName` | `string` | `"en-US"` | Formatting culture controlling decimal and grouping separators. |
| `Decimals` | `int?` | `null` | Digits after the decimal point (negative counts as 0). Overrides default Format when set. |
| `Falloff` | `RollingDigitsFalloff` | `Linear` | Opacity falloff curve for rolling glyphs (Linear, Eased, or None). |
| `Format` | `string` | `"N0"` | Standard .NET numeric format string used when Decimals is null and Compact is false. |
| `GlyphPitch` | `double` | `1.0` | Vertical spacing between neighbouring glyphs on a wheel in em. |
| `IsArmed` | `bool` | `false` | Holds wheels at zero until cleared to false to play the staggered zero-to-value reveal. |
| `IsInstant` | `bool` | `false` | Jumps immediately on value change without rolling (useful while typing). |
| `IsShortestTurn` | `bool` | `false` | Wraps each digit wheel the short way around (9 → 2 goes +3) instead of following value direction. |
| `Label` | `string?` | `null` | Optional accessible label rendered above the counter with blur-swap crossfade and 8px bottom margin. |
| `Prefix` | `string?` | `null` | Optional text placed before the number (e.g. "$", "€"). |
| `Spring` | `ArcSpring` | `Smooth` | Spring preset driving wheel turns and continuous counting. |
| `Suffix` | `string?` | `null` | Optional text placed after the number (e.g. "%", " USD", " ms"). |
| `UseGrouping` | `bool` | `true` | Enables thousand grouping separators when formatting via Decimals or default Format. |
| `UseRollingDigits` | `bool` | `true` | True = place-value directional odometer wheels; false = continuous spring numeric counting. |
| `Value` | `double` | `0` | Target numeric value that rolls or interpolates smoothly on change. |
| `WheelSpringSpec` | `SpringSpec?` | `null` | Optional custom SpringSpec overriding Spring for post-reveal updates. |
| `WheelTweenDuration` | `TimeSpan?` | `null` | Optional timed tween duration overriding spring physics for post-reveal updates (Reduced/Off motion still jump). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom formatter taking highest precedence over Compact/Decimals/Format. |
| `WheelTweenEasing` | `Func<double, double>?` | `null` | Optional easing function `t ∈ [0,1] → progress` paired with WheelTweenDuration (defaults to cubic ease-out). |
| `Class` | `string?` | `null` | Additional Tailwind CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | Read-only accessible name state exposed by the component. |
| `ActiveColumnCount` | `int` | `not extracted` | Read-only active column count state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays constant across all animation frames). |
| `ColumnPresences` | `IReadOnlyList<double>` | `not extracted` | Read-only column presences state exposed by the component. |
| `CurrentNumericValue` | `double` | `not extracted` | Read-only current numeric value state exposed by the component. |
| `Direction` | `int` | `not extracted` | Read-only direction state exposed by the component. |
| `DisplayText` | `string` | `not extracted` | Read-only display text state exposed by the component. |
| `FormattedValue` | `string` | `not extracted` | Read-only formatted value state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `LeavingColumnCount` | `int` | `not extracted` | Read-only leaving column count state exposed by the component. |
| `LiveFormattedValue` | `string` | `not extracted` | Read-only live formatted value state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |
| `WheelPositions` | `IReadOnlyList<double>` | `not extracted` | Read-only wheel positions state exposed by the component. |
| `WheelTargets` | `IReadOnlyList<double>` | `not extracted` | Read-only wheel targets state exposed by the component. |

## Supporting types

### `ArcSpring` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` |  |
| `Snappy` | `1` |  |
| `Morph` | `2` |  |
| `Responsive` | `3` |  |
| `Gentle` | `4` |  |
| `Quick` | `5` |  |
| `Settle` | `6` |  |

### `RollingDigitsFalloff` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Linear` | `0` | Opacity falls linearly with distance: `1 - d`. |
| `Eased` | `1` | Arc's number-field wheel: stays solid longer, then fades (`max(0, 1 - 1.1 * d^1.5)`). |
| `None` | `2` | No fade: glyphs stay solid and are clipped strictly to the line box, like a CSS digit strip with `overflow: hidden`. |

### `SpringSpec` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Stiffness` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Damping` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Mass` | `double` | `—` | Numeric value supplied by the consuming application. |
| `NaturalFrequency` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DampingRatio` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](/arc/gauge): 220-degree radial arc gauge with smooth track and centered value readout.

## Source

- `src/AwA.Arc.Primitives/Charts/AnimatedCounter.cs`
- NuGet package: `AwAUI.Arc`
