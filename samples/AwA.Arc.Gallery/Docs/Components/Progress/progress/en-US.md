---
title: "Progress"
summary: "Determinate and indeterminate linear progress track with semantic tone colors and optional percentage header."
---

<Demo name="Preview" />

## When to use

`Progress` communicates how far a bounded task has progressed—such as a file upload, data import, batch export, or background sync—or signals ongoing activity with an indeterminate bar when total duration is unknown. It sits inline above or beside the content it describes and pairs a rounded pill track with an optional header row (`Label` and `ShowLabel`).

- **File uploads and batch exports**: display `Label="Uploading 4 files"` and `ShowLabel="true"` so users can track exact completion percentage as chunks finish.
- **Record imports with custom totals**: set `Max` to the total row count (for example `2400`) and `Value` to the rows processed so the bar computes `Math.Clamp(Value, 0, Max) / Max * 100` in the natural domain unit.
- **Background syncs with unknown duration**: set `Indeterminate="true"` when awaiting an index rebuild or remote job whose step count is unavailable.
- **Multi-job dashboards and migration panels**: stack separate `Progress` tracks using `ProgressTone.Success`, `ProgressTone.Warning`, and `ProgressTone.Danger` to distinguish completed, slow, or near-limit tasks.

## When not to use

- **Content layout placeholders while data loads**: use [Skeleton](/arc/skeleton) to reserve avatar, title, and paragraph geometry before records arrive.
- **Consumption against a quota or allowance**: use [Usage meter](/arc/usage-meter) for storage, seat, or API request budgets that shift tone automatically across warning and danger thresholds.
- **Compact circular status indicators**: use [Progress ring](/arc/progress-ring) inside tight toolbars, table cells, or empty states where a horizontal track would take too much width.
- **Single headline KPI metrics**: use [Gauge](/arc/gauge) or [Metric card](/arc/metric-card) for dashboard availability or delivery scores.
- **Sequential multi-step workflows**: use [Stepper](/arc/stepper) or [Wizard](/arc/wizard) when the task consists of named steps rather than continuous completion.
- **Deadlines counting down to zero**: use [Countdown](/arc/countdown) when remaining time is the message.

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

<div class="flex w-full max-w-lg flex-col gap-3">
    <Progress Label="Uploading 4 files"
              Value="64"
              Max="100"
              ShowLabel="true"
              Tone="@ProgressTone.Accent" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var uploadBar = new Progress
{
    Label = "Importing contacts",
    Value = 1392,
    Max = 2400,
    ShowLabel = true,
    Tone = ProgressTone.Accent,
    Size = ControlSize.Medium,
};
```

### Counted Value

Bind `Value` to reactive `State<double>` or update it when each batch completes. `Progress` clamps `Value` between `0` and `Max` (defaulting `Max` to `100` if non-positive) and formats whole percentages with `tabular-nums` so digits never jitter horizontally.

<Demo name="Counted Value" />

### Tones, Sizes & Indeterminate

Choose `ControlSize.Small` (`h-1.5`), `ControlSize.Medium` (`h-[7px]`, default), or `ControlSize.Large` (`h-3`), pair with `ProgressTone` (`Accent`, `Success`, `Warning`, `Danger`), or enable `Indeterminate="true"` for a breathing 40%-width bar when total work is unknown.

<Demo name="Tones, Sizes & Indeterminate" />

### Anatomy and states

1. **Header row** (rendered when `ShowLabel` is `true` or `Label` is non-empty): places `Label` on the left (`text-xs font-medium text-foreground`) and the right-aligned `tabular-nums` percentage readout (`{0:0}%`) when `ShowLabel` is `true` and `Indeterminate` is `false`.
2. **Track (`arc-progress-track`)**: a full-width pill container (`rounded-pill border border-border bg-surface-muted overflow-hidden`) carrying `role="progressbar"` and ARIA range attributes.
3. **Fill (`arc-progress-fill`)**: a pill-rounded inner bar whose width interpolates smoothly in determinate mode, or renders at `w-2/5` (`40%`) with ambient `ArcAmbientEffect.Breathe` motion in indeterminate mode.
4. **Root attributes**: exposes `data-slot="arc-progress"`, `data-tone="<tone>"`, and `data-indeterminate="true"` when indeterminate.

### Composition and design tokens

`Progress` accepts `Class` and `Rest` (`[CaptureUnmatchedAttributes]`) on its root wrapper and uses `--arc-accent`, `--arc-success`, `--arc-warning`, `--arc-danger`, `--arc-border`, `--arc-surface-muted`, `--arc-foreground`, and `--arc-secondary`.

### Best practices

- **Update `Value` per completed batch or file**: avoid dispatching updates on every single byte so smooth width transitions stay legible rather than constantly restarting.
- **Name the task in `Label`**: use concrete action-object phrasing (`"Uploading 4 files"`, `"Importing contacts"`) rather than generic `"Progress"` or duplicating the percentage inside the label string.
- **Keep `Value` and `Max` in matching units**: when tracking 2,400 rows, set `Max="2400"` and pass processed row counts directly rather than pre-computing percentages by hand.

## Motion

- **Determinate fill**: animates `width` and `background-color` over `717 ms` using `--ease-arc-smooth` when `Value` or `Tone` changes.
- **Indeterminate mode**: attaches `ArcAmbientMotion` with `ArcAmbientEffect.Breathe` to the 40% fill bar on mount and disposes the loop automatically when `Indeterminate` turns `false` or on unmount.
- **Theme integration**: motion respects `ArcThemeManager.MotionLevel`, toning down or disabling transitions in `Reduced` and `Off` modes.

## Accessibility and keyboard

- **Progressbar semantics**: the track element renders with `role="progressbar"`, `aria-valuemin="0"`, `aria-valuemax` set to resolved `Max`, and `aria-valuenow` set to the clamped value in determinate mode (omitted when `Indeterminate="true"`).
- **Accessible name**: `Label` sets `aria-label` on the progress track automatically. When omitting `Label` (for example inside a table row), pass `aria-label` through `Rest` so assistive technology announces what the bar measures.
- **Non-interactive**: `Progress` is read-only and does not take keyboard focus. Place any `Pause` or `Cancel` controls beside the bar in the normal `Tab` order.

## API reference

Public properties on `Progress`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | Current progress value clamped to `[0, Max]`. |
| `Max` | `double` | `100` | Maximum progress bound; falls back to `100` when zero or negative. |
| `Indeterminate` | `bool` | `false` | Displays a breathing 40% bar instead of a percentage fill when total work is unknown. |
| `Tone` | `ProgressTone` | `ProgressTone.Accent` | Semantic fill color: `Accent`, `Success`, `Warning`, or `Danger`. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Track height preset: `Small` (`6 px`), `Medium` (`7 px`), or `Large` (`12 px`). |
| `ShowLabel` | `bool` | `false` | Shows a right-aligned percentage readout in the header row when determinate. |
| `Label` | `string?` | `null` | Optional descriptive label displayed above the track and applied as `aria-label`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `6 px` (`h-1.5`) track height for dense rows and inline slots. |
| `Medium` | `1` | Default `7 px` (`h-[7px]`) track height for cards and forms. |
| `Large` | `2` | Prominent `12 px` (`h-3`) track height for hero summaries and migration panels. |

### `ProgressTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Default primary brand accent fill (`bg-accent`). |
| `Success` | `1` | Semantic green fill (`bg-success`) indicating healthy or completed progress. |
| `Warning` | `2` | Semantic amber fill (`bg-warning`) indicating caution or approaching limits. |
| `Danger` | `3` | Semantic red fill (`bg-danger`) indicating critical thresholds or failing jobs. |

## Related

- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Usage meter](/arc/usage-meter): Quota bar built atop `Progress` with automatic warning and danger threshold coloring.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle, and multi-line text shapes.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active, and error states.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible onboarding progress card with `ProgressRing` and interactive steps.
- [Countdown](/arc/countdown): Live clock-driven countdown timer with tabular digit tiles.

## Source

- `src/AwA.Arc.Primitives/Progress/Progress.cs`
- NuGet package: `AwAUI.Arc`
