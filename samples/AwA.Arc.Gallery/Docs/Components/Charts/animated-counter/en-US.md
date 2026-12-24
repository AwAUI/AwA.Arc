---
title: "Animated counter"
summary: "Spring-driven odometer rolling-digit and continuous numeric display powered by cached tabular glyphs."
---

<Demo name="Directional odometer & spring counter" />

## When to use

`AnimatedCounter` displays a standalone headline figure large enough to read at a glance and animates changed digits smoothly whenever the value updates. In rolling mode (`UseRollingDigits = true`), only the digit columns that changed rotate like a mechanical odometer while unchanged columns hold steady and column widths morph without layout jitter.

- **Headline totals on a billing overview**: monthly recurring revenue or active subscription counts at the top of a SaaS console. The roll signals that a figure refreshed without flashing the surrounding layout.
- **Live telemetry counters in an operations console**: open incidents, queued jobs, or active sessions updated via `Value` or high-frequency `SetValue(double)` calls without triggering component rebuilds.
- **First-view reveal statistics**: a landing or quarterly summary section where `"128,400 teams"` counts up from zero on mount via `AnimateOnView` or staggered `IsArmed` reveal.
- **Balances and prices in fintech and checkout**: wallet balances or cart totals where fixing `Decimals` keeps horizontal widths rock steady across updates.
- **Rates and percentages beside headline totals**: conversion or retention figures with `Decimals="2"` and `Suffix="%"` aligned next to revenue KPIs.

## When not to use

- **A metric inside a full card with trend delta and sparkline**: use [Metric card](/arc/metric-card), which pairs a headline figure with contextual trend indicators.
- **Animated words or phrases instead of numbers**: use [Text morph](/arc/text-morph) for smooth string and label transitions.
- **The headline of an interactive chart**: [Bar chart](/arc/bar-chart) and [Split bar](/arc/split-bar) render their own synchronized headline readouts; adding a separate counter next to them duplicates the number.
- **Many numbers inside dense table columns**: use [Table](/arc/table) or [Data grid](/arc/data-grid), because animating dozens of rolling columns simultaneously distracts from scanning rows.
- **Values that users type or edit**: use [Number field](/arc/number-field) or [Money input](/arc/money-input); `AnimatedCounter` is strictly read-only.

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
        <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => _value.Value = 48_250)">Reset</Button>
    </div>
</div>

@code {
    readonly State<double> _value = new(48_250);
}
```

### Programmatic C# usage

```csharp
var counter = new AnimatedCounter
{
    Label = "Conversion rate",
    Value = 3.42,
    Decimals = 2,
    Suffix = "%",
    Spring = ArcSpring.Smooth,
    Falloff = RollingDigitsFalloff.Linear,
    Class = "text-3xl font-semibold",
};
```

## Examples

### Billing headline trio

Roll Revenue, Active users, and Conversion simultaneously with tabular numeral alignment so neighbouring KPI cards never jitter.

<Demo name="Billing headline trio" />

### Falloff curves & shortest-turn wheels

Compare `Linear` (`1 - d`), `Eased`, and `None` (solid clipped strip) wheel opacity falloffs alongside `IsShortestTurn` wheel wrapping and staggered zero-to-value reveals (`AnimateOnView` / `PlayReveal()`).

<Demo name="Falloff curves & shortest-turn wheels" />

### Compact, locale & custom formatters

Switch between `Compact` K/M/B notation, locale-aware separators (`en-US` / `de-DE`), negative deltas, and arbitrary `ValueFormatter` lambdas.

<Demo name="Compact, locale & custom formatters" />

## Anatomy and states

`AnimatedCounter` renders its digit wheels and continuous counting text on a retained `DrawingSurface` with cached tabular `TextLayout` glyphs, keeping `BuildCount` constant across every animation frame:

1. **Label** (`Label`): optional caption rendered above the counter with a blur-swap transition and 8 px bottom margin.
2. **Digits** (`Value`): the formatted number rendered with tabular advance widths so columns align cleanly; supports directional rolling drums (`UseRollingDigits = true`) or smooth analytical spring counting (`UseRollingDigits = false`).
3. **Affixes** (`Prefix`, `Suffix`): optional static text placed directly before or after the number (such as `"$"`, `"€"`, `"%"`, or `" ms"`) that slides smoothly as digit count changes.

### Formatting precedence and precision

`AnimatedCounter` resolves formatting in strict precedence order:
1. `ValueFormatter` (if non-null)
2. `Compact` (`ArcFormatting.Compact` K/M/B notation)
3. `Decimals` (respects `UseGrouping` and `CultureName`)
4. `Format` (defaults to `"N0"` in `CultureName`, which defaults to `"en-US"`)

Fix `Decimals` whenever displaying rates or currency values so column counts and horizontal widths stay predictable across updates.

### High-frequency updates and reveal

- Call `SetValue(double)` to update high-frequency telemetry directly without triggering a parent `Build()` pass.
- Set `IsInstant = true` while a user is actively scrubbing or typing elsewhere so values snap without trailing behind input.
- Use `AnimateOnView = true` or toggle `IsArmed` / call `PlayReveal()` to roll digits up from zero with a staggered reveal under `Full` motion.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Digit wheels**: place-value-keyed rolling columns turn in the direction of numeric change (`Direction`), or take the shortest modular wrap when `IsShortestTurn = true`.
- **Width morphing**: entering and leaving digit columns or grouping separators morph smoothly on `ArcSpring.Morph` so boundaries like `999 ↔ 1,000` never snap abruptly.
- **Custom physics or tweens**: select an `ArcSpring` preset via `Spring`, pass a custom `WheelSpringSpec`, or supply `WheelTweenDuration` + `WheelTweenEasing`.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates wheels and column widths; **Reduced** and **Off** update immediately to the final reading. The `UIClock` frame loop stops automatically as soon as all tracks settle or the component unmounts.

## Accessibility and keyboard

- `AnimatedCounter` is a non-interactive read-only display and takes no keyboard focus.
- The root exposes `aria-label` via `AccessibleName` (`"{Label}: {DisplayText}"` when `Label` is set, otherwise `DisplayText`).
- The internal rolling drum canvas marks `aria-hidden="true"` so screen readers read the clean formatted figure instead of intermediate wheel glyphs. Add `aria-live="polite"` via `Rest` when live background updates should be announced automatically.

## Responsive and performance notes

- **Responsive**: `AnimatedCounter` adapts to its font styling via `Class` and wraps cleanly inside flex/grid KPI rows without fixed breakpoints.
- **Performance**: tabular glyph atlases are cached in `TextLayout` on the retained `DrawingSurface`; animation frames perform zero DOM rebuilds (`BuildCount` remains constant) and zero per-frame allocations.

## API reference

Public properties and methods on `AnimatedCounter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateOnView` | `bool` | `false` | Rolls every digit up from zero with a staggered reveal spring on first mount under `Full` motion. |
| `Compact` | `bool` | `false` | Formats large values via `ArcFormatting.Compact` (`K`/`M`/`B`). |
| `CultureName` | `string` | `"en-US"` | Formatting culture controlling decimal and grouping separators. |
| `Decimals` | `int?` | `null` | Digits after the decimal point (negative counts as 0). Overrides default `Format` when set. |
| `Falloff` | `RollingDigitsFalloff` | `Linear` | Opacity falloff curve for rolling glyphs (`Linear`, `Eased`, or `None`). |
| `Format` | `string` | `"N0"` | Standard .NET numeric format string used when `Decimals` is null and `Compact` is false. |
| `GlyphPitch` | `double` | `1.0` | Vertical spacing between neighbouring glyphs on a wheel in `em`. |
| `IsArmed` | `bool` | `false` | Holds wheels at zero until cleared to `false` to play the staggered zero-to-value reveal. |
| `IsInstant` | `bool` | `false` | Jumps immediately on value change without rolling (useful while typing). |
| `IsShortestTurn` | `bool` | `false` | Wraps each digit wheel the short way around (`9 → 2` rolls `+3`) instead of following value direction. |
| `Label` | `string?` | `null` | Optional accessible label rendered above the counter with blur-swap crossfade and 8 px bottom margin. |
| `Prefix` | `string?` | `null` | Optional text placed before the number (e.g. `"$"`, `"€"`). |
| `Spring` | `ArcSpring` | `Smooth` | Spring preset driving wheel turns and continuous counting. |
| `Suffix` | `string?` | `null` | Optional text placed after the number (e.g. `"%"`, `" USD"`, `" ms"`). |
| `UseGrouping` | `bool` | `true` | Enables thousand grouping separators when formatting via `Decimals` or default `Format`. |
| `UseRollingDigits` | `bool` | `true` | `true` = place-value directional odometer wheels; `false` = continuous spring numeric counting. |
| `Value` | `double` | `0` | Target numeric value that rolls or interpolates smoothly on change. |
| `WheelSpringSpec` | `SpringSpec?` | `null` | Optional custom `SpringSpec` overriding `Spring` for post-reveal updates. |
| `WheelTweenDuration` | `TimeSpan?` | `null` | Optional timed tween duration overriding spring physics for post-reveal updates (`Reduced`/`Off` motion still jump). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom formatter taking highest precedence over `Compact`/`Decimals`/`Format`. |
| `WheelTweenEasing` | `Func<double, double>?` | `null` | Optional easing function `t ∈ [0,1] → progress` paired with `WheelTweenDuration` (defaults to cubic ease-out). |
| `Class` | `string?` | `null` | Additional Tailwind CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `—` | Read-only accessible name (`"{Label}: {DisplayText}"` or `DisplayText`). |
| `ActiveColumnCount` | `int` | `—` | Read-only count of active (non-leaving) formatted columns. |
| `BuildCount` | `int` | `—` | Diagnostic counter of `Build()` executions (stays constant across all animation frames). |
| `ColumnPresences` | `IReadOnlyList<double>` | `—` | Read-only live width presence (`0..1`) of active columns. |
| `CurrentNumericValue` | `double` | `—` | Read-only live interpolated value in counting mode, or target value in rolling mode. |
| `Direction` | `int` | `—` | Read-only direction of the last numeric change (`+1` increasing, `-1` decreasing). |
| `DisplayText` | `string` | `—` | Read-only full formatted display text including `Prefix` and `Suffix`. |
| `FormattedValue` | `string` | `—` | Read-only formatted numeric text without `Prefix` or `Suffix`. |
| `IsAnimating` | `bool` | `—` | Read-only flag indicating whether the clock or any spring track is moving. |
| `LeavingColumnCount` | `int` | `—` | Read-only count of shrinking leaving columns animating out on `ArcSpring.Morph`. |
| `LiveFormattedValue` | `string` | `—` | Read-only live formatted numeric text currently painted during continuous counting. |
| `MeasureCount` | `int` | `—` | Diagnostic counter of `DrawingSurface` intrinsic size measurements. |
| `PaintCount` | `int` | `—` | Diagnostic counter of `DrawingSurface` paint passes. |
| `WheelPositions` | `IReadOnlyList<double>` | `—` | Read-only live wheel positions of active digit columns, most significant first. |
| `WheelTargets` | `IReadOnlyList<double>` | `—` | Read-only target wheel positions of active digit columns, most significant first. |

## Supporting types

### `ArcSpring` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Critically damped smooth spring (`0.4s`, zero bounce) — default for digit rolls. |
| `Snappy` | `1` | Fast spring (`0.26s`, subtle `0.12` bounce) for responsive hover and cursor tracking. |
| `Morph` | `2` | Shape-morphing spring (`0.42s`, `0.16` bounce) used for column width transitions. |
| `Responsive` | `3` | High-stiffness physical spring (`stiffness: 520, damping: 38`) for immediate tracking. |
| `Gentle` | `4` | Relaxed physical spring (`stiffness: 340, damping: 34`) for soft transitions. |
| `Quick` | `5` | Rapid critically damped spring (`0.25s`, zero bounce). |
| `Settle` | `6` | Balanced critically damped settle spring (`0.33s`, zero bounce). |

### `RollingDigitsFalloff` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Linear` | `0` | Opacity falls linearly with wheel distance: `1 - d`. |
| `Eased` | `1` | Number-field wheel curve: stays solid longer, then fades (`max(0, 1 - 1.1 * d^1.5)`). |
| `None` | `2` | No fade: glyphs stay solid and clip strictly to the line box. |

### `SpringSpec` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Stiffness` | `double` | `—` | Spring stiffness constant controlling acceleration toward the target. |
| `Damping` | `double` | `—` | Viscous damping coefficient resisting oscillation. |
| `Mass` | `double` | `—` | Effective mass of the animated system. |
| `NaturalFrequency` | `double` | `—` | Undamped angular frequency derived from stiffness and mass. |
| `DampingRatio` | `double` | `—` | Dimensionless damping ratio (`1.0` = critically damped, `< 1.0` = underdamped bounce). |

## Related

- [Metric card](/arc/metric-card): KPI card pairing a headline figure with trend badge and sparkline.
- [Text morph](/arc/text-morph): Smoothly transitions changing words and phrases rather than numeric digits.
- [Sparkline](/arc/sparkline): Compact inline trend curve with translucent area wash and end dot.
- [Number field](/arc/number-field): Editable numeric stepper and text input for user entry.
- [Money input](/arc/money-input): Currency-aware editable input with locale formatting.

## Source

- `src/AwA.Arc.Primitives/Charts/AnimatedCounter.cs`
- NuGet package: `AwAUI.Arc`
