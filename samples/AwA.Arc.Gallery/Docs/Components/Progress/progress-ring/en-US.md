---
title: "Progress ring"
summary: "Circular DrawingSurface progress and loading indicator supporting spring-swept determinate arcs, completion checkmarks, and comet spinners."
---

<Demo name="Overview" />

## When to use

`ProgressRing` communicates ongoing activity or measurable completion in a compact circular footprint rendered directly onto AwAUI's retained `DrawingSurface`. Choose it when a horizontal bar would consume too much width, when a circular status readout fits naturally beside a list row or inside an empty state, or when you need a smooth comet spinner for an indeterminate background task.

- **Indeterminate loading states**: set `IsIndeterminate="true"` (or `Indeterminate="true"`) while fetching records, refreshing a panel, or awaiting an operation inside a toolbar, card, or dialog.
- **Compact determinate progress**: track file uploads, exports, or sync jobs where the center percentage (automatically shown at `>= 40 px` diameter) and 100% completion checkmark replace separate status labels.
- **Inline activity markers**: use `SizePreset="ControlSize.Small"` (`20 px` comfortable / `16 px` compact) next to a table cell or status chip to indicate live background work.
- **Custom center readouts**: supply `Content` (or `CenterContent`) or `ValueFormatter` to render fractions (`"3/5"`), custom units, or icons centered inside the ring.

## When not to use

- **Full-width linear jobs in a form or list**: use [Progress](/arc/progress) when horizontal space is available and a full-width track with a left-aligned job title reads more clearly.
- **Page or card content placeholders**: use [Skeleton](/arc/skeleton) to reserve avatar and text layout geometry while data loads.
- **Quota utilization against a limit**: use [Usage meter](/arc/usage-meter) for storage, seats, or API allowances with warning and danger thresholds.
- **Dashboard KPI dials with threshold bands**: use [Gauge](/arc/gauge) for 270-degree metric dials with ticks and target ranges.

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

<div class="flex flex-row items-center gap-7">
    <ProgressRing IsIndeterminate="true" Label="Loading" />
    <ProgressRing Value="68" IsValueVisible="true" Label="Uploading" />
    <ProgressRing Value="100" IsValueVisible="true" Label="Complete" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using UIText = AwAUI.UI.Text;

var syncRing = new ProgressRing
{
    Value = 3,
    Maximum = 5,
    SizePreset = ControlSize.Large,
    Label = "Files synced",
    Content = new UIText("3/5") { Class = "text-[13px] font-medium text-foreground tabular-nums" },
};
```

### Sizes

Choose `ControlSize.Small` (`20 px` / `2 px` stroke), `ControlSize.Medium` (`40 px` / `3 px` stroke, default), or `ControlSize.Large` (`64 px` / `4 px` stroke)—scaling down automatically to `16 / 32 / 52 px` under `ArcDensity.Compact`—or override dimensions explicitly via `Size` and `Thickness` (`StrokeWidth`).

<Demo name="Sizes" />

### Determinate progress

One smooth `ArcSpring.Smooth` track drives both the clockwise rounded arc and the cached tabular center percentage readout. When `Value` reaches `Maximum` (default `100`), and `ShowCompleteCheck` is enabled (automatic for `Accent`, `Success`, and `Neutral` without a custom `ValueFormatter`), the ring crossfades to `Success` after `200 ms` and reveals a snappy completion checkmark.

<Demo name="Determinate progress" />

### Custom content

Set `Content` (or `CenterContent`) to place custom counts, icons, or badges inside the ring; custom content takes precedence over the built-in percentage readout. Alternatively, pass `ValueFormatter` to customize the built-in center text while retaining `DrawingSurface` caching.

<Demo name="Custom content" />

### Semantic tones

Pair `ProgressRingTone` (`Accent`, `Success`, `Warning`, `Danger`, `Neutral`) with determinate or indeterminate rings to convey operational state at a glance.

<Demo name="Semantic tones" />

### Anatomy and shell properties

1. **Retained drawing surface (`arc-progress-ring-surface`)**: renders the circular background track, indicator arc, center percentage, and completion checkmark directly onto `DrawingSurface` with zero per-frame DOM rebuilds.
2. **Custom content host (`arc-progress-ring-content`)**: optional centered overlay (`pointer-events-none`) mounted only when `Content`/`CenterContent` is provided.
3. **Optional label (`arc-progress-ring-label`)**: centered secondary caption below the ring; also supplies the accessible name.
4. **Root metadata**: exposes `data-slot="arc-progress-ring"`, `data-indeterminate`, `data-complete`, `data-size` (`small` / `medium` / `large`), and `data-tone`, plus `Class` and `Rest`.

## Motion

- **Determinate mode**: `ArcSpring.Smooth` animates the arc sweep and displayed percentage together; at 100%, a `200 ms` delay precedes the `240 ms` `Success` color crossfade and `ArcSpring.Snappy` checkmark reveal (`0.6 -> 1.0`).
- **Indeterminate mode**: under `ArcMotionLevel.Full`, a variable-sweep comet arc (`22%` to `72%` sweep over a `1.65 s` breathing period) orbits continuously (`1.1 s` per turn). Under `Reduced`, it rests at `75%` sweep and breathes softly in opacity (`1.8 s` cycle down to `0.45`). Under `Off`, it rests statically.
- **Zero DOM churn**: every animation frame invalidates the retained `DrawingSurface` directly via `UIClock` without rebuilding component nodes.

## Accessibility and keyboard

- **Progressbar semantics**: the root carries `role="progressbar"`, `aria-label` (defaulting to `"Loading"` when indeterminate or `"Progress"` when determinate if `Label` is omitted), and `aria-valuetext` (`"Loading"` or `"{Percentage}%"`).
- **Range values**: in determinate mode, `aria-valuemin`, `aria-valuemax`, and `aria-valuenow` report exact numeric bounds; they are omitted when indeterminate.
- **Non-focusable indicator**: `ProgressRing` is read-only and never enters the keyboard tab order. Keep triggering or cancellation buttons adjacent in the tab sequence.

## API reference

Public properties and read-only state on `ProgressRing`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | Current progress value clamped to `[Minimum, Maximum]`. |
| `Min` / `Minimum` | `double` | `0` | Lower bound of the determinate range. |
| `Max` / `Maximum` | `double` | `100` | Upper bound of the determinate range (falls back to `Min + 100` when `<= Min`). |
| `Indeterminate` / `IsIndeterminate` | `bool` | `false` | Displays a continuous comet spinner instead of a determinate progress arc. |
| `SizePreset` | `ControlSize` | `ControlSize.Medium` | Preset ring diameter (`Small` `20 px`, `Medium` `40 px`, `Large` `64 px`; adapts to `Compact` density). |
| `Size` | `float` | `40` (from preset) | Explicit outer diameter in logical pixels overriding `SizePreset`. |
| `StrokeWidth` / `Thickness` | `float` / `double` | `3` (from preset) | Ring track and indicator stroke thickness in logical pixels (`2 / 3 / 4 px` by preset). |
| `Tone` | `ProgressRingTone` | `ProgressRingTone.Accent` | Semantic color tone: `Accent`, `Success`, `Warning`, `Danger`, or `Neutral`. |
| `ShowValue` / `IsValueVisible` | `bool?` / `bool` | `true` when diameter `>= 40 px` | Shows the centered percentage readout (and completion check at 100%) in determinate mode. |
| `ShowCompleteCheck` | `bool?` | `auto` | Controls whether 100% crossfades to `Success` and reveals the completion checkmark. |
| `Label` | `string?` | `null` | Visible caption centered below the ring; also supplies the accessible name. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional custom formatter for the built-in center text readout. |
| `CenterContent` / `Content` | `Node?` | `null` | Custom node centered inside the ring; overrides the built-in percentage readout. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the root element. |
| `Percentage` | `int` | `0..100` | Read-only whole percentage computed from `Value`, `Minimum`, and `Maximum`. |
| `IsComplete` | `bool` | `false` | Read-only flag indicating `Percentage >= 100` in determinate mode. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `20 px` diameter (`16 px` in Compact density) with `2 px` stroke for inline status indicators. |
| `Medium` | `1` | Default `40 px` diameter (`32 px` in Compact density) with `3 px` stroke and built-in center readout. |
| `Large` | `2` | Prominent `64 px` diameter (`52 px` in Compact density) with `4 px` stroke for cards and empty states. |

### `ProgressRingTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Primary brand accent arc; auto-crossfades to `Success` at 100% when completion check is enabled. |
| `Success` | `1` | Semantic green arc indicating healthy or finished operations. |
| `Warning` | `2` | Semantic amber arc indicating cautionary thresholds or slow progress. |
| `Danger` | `3` | Semantic red arc indicating critical utilization or error states. |
| `Neutral` | `4` | Muted neutral foreground arc for subtle, low-emphasis progress tracking. |

## Related

- [Progress](/arc/progress): Full-width horizontal progress bar with label row and semantic tones.
- [Onboarding checklist](/arc/onboarding-checklist): Setup card pairing a retained `ProgressRing` with interactive steps.
- [Skeleton](/arc/skeleton): Shimmering content placeholders while data loads.
- [Gauge](/arc/gauge): Dashboard metric dial with threshold bands and target markers.
- [Usage meter](/arc/usage-meter): Quota utilization bar with automatic warning and danger thresholds.

## Source

- `src/AwA.Arc.Primitives/Progress/ProgressRing.cs`
- NuGet package: `AwAUI.Arc`
