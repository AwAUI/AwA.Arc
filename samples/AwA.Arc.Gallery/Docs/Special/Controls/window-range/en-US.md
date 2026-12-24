---
title: "Window range"
summary: "A movable, resizable window over a live monotone area chart that lets you drag edges, fling to pan with momentum coasting, wheel-zoom, and read rolling dates."
---

<Demo name="WindowRange" />

## When to use

`WindowRange` selects a slice of a series—such as days of an analytics report—while keeping the full data silhouette in view. The region inside the window renders in full color while surrounding data fades back, so users see exactly what they are including before they release. You can drag either edge handle to resize, pan inside the frame and flick to coast with momentum, click outside the window to glide it there, scroll the mouse wheel to zoom or pan around the cursor, or step precisely with three keyboard-accessible slider handles.

- **Report date ranges over time series**: daily sessions, sign-ups, or revenue where summary totals update live as the window moves.
- **Comparing fixed-length periods**: slide a 7-day or 30-day window across usage or latency spikes to inspect busy weeks.
- **Overview scrubber above a detailed view**: drive a full chart or table below from the selected window.

## When not to use

- **Exact calendar date picking across months or years**: use [Date range picker](/arc/date-range-picker).
- **Zooming a large multi-series chart with event annotations**: use [Brush chart](/arc/brush-chart).
- **A numeric range with no underlying series**: use [Slider](/arc/slider), or [Range histogram slider](/arc/range-histogram-slider) for bucketed frequency distributions.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Visuals controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Pass the series in `Data` (one value per step) and format domain indices with `ValueFormatter` and `SpanFormatter`. By default `Minimum` is `0` and `Maximum` is `Data.Count - 1`.

```xml
@using AwA.Arc.Special

<WindowRange Label="Report range"
             Data="@dailySessions"
             Start="@windowStart"
             End="@windowEnd"
             MinSpan="6"
             IsLive="true"
             ValueFormatter="@FormatDay"
             SpanFormatter="@(span => $"{span + 1:N0} days")"
             OnValueChanged="@OnRangePreview"
             OnValueCommitted="@OnRangeCommitted" />
```

### Programmatic C# usage

```csharp
using System.Globalization;
using AwA.Arc.Special;

var firstDay = new DateTime(2026, 3, 2);

var range = new WindowRange
{
    Label = "Report range",
    Data = dailySessions,
    Start = 150,
    End = 181,
    MinSpan = 6,
    MaxSpan = 90,
    IsLive = true,
    ValueFormatter = index => firstDay.AddDays(index).ToString("MMM d", CultureInfo.InvariantCulture),
    SpanFormatter = span => $"{span + 1:N0} days",
    Ticks =
    [
        new WindowRangeTick(30, "Apr"),
        new WindowRangeTick(60, "May"),
        new WindowRangeTick(91, "Jun"),
    ],
    OnValueChanged = (start, end) => UpdateLiveTotals(start, end),
    OnValueCommitted = (start, end) => FetchReport(start, end),
};
```

### Quick ranges, snapping, and live data

- **Quick presets**: capture the instance via `OnReady` and call `SetRange(start, end)`—both ends update together, `OnValueChanged` fires once, the frame glides smoothly on `GlideSpring`, and the readouts roll to the new values.
- **Limits & steps**: both ends snap to `Step` (default `1`) from `Minimum`. `MinSpan` and `MaxSpan` constrain window length; `Arrow` keys move by `Step`, while `Shift+Arrow` and `PageUp`/`PageDown` move by `LargeStep` (defaulting to one tenth of the domain).
- **Live data**: pass a new `Data` list (or call `SetData(...)` without rebuilding DOM nodes). When the point count matches, the monotone line and area morph smoothly in place; otherwise the chart updates cleanly. Turn on `IsLive="true"` only while the latest point is actively updating to pulse a ring on it.

## Anatomy and states

1. **Monotone area chart**: full-color plot inside the active window (`ChartHeight`, default 112 px, clamped 64–240 px) and dimmed plot outside, plus optional `Ticks` axis labels underneath.
2. **Window frame & grips**: draggable active frame with start and end edge handles (accepting pointer hits 14 px beyond the visible handle for comfortable touch targets).
3. **Rolling readouts**: start readout on the left, optional centered span length (`ShowSpan="true"`), and end readout on the right.
4. **Disabled state** (`Disabled="true"`): dims contrast and suppresses pointer, wheel, and keyboard changes while keeping layout geometry intact.

### Content guidelines

Keep `Ticks` sparse enough that adjacent labels never collide on narrow columns (e.g., month boundaries rather than every week). Remember `SpanFormatter` receives `end - start`—add `1` when presenting an inclusive day count (`$"{span + 1:N0} days"`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Direct drag & rubber-band limits**: edges and window pan follow the pointer 1:1; pushing past domain bounds gives up to 18 px on the window or 10 px on an edge before springing back.
- **Momentum coasting**: releasing a pan carries velocity forward ~0.2 s to the snapped landing spot and decelerates on a spring; grabbing mid-coast stops immediately.
- **Readout rolling & live pulse**: programmatic changes and key presses roll individual changed digits (and month names as whole tokens) in the direction of change, while `IsLive` emits a 2.4 s expanding pulse ring on the latest point.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** runs coasting, rubber-band stretch, rolling readouts, chart morphing, and live pulse; **Reduced** and **Off** snap frame and readouts immediately without coasting, stretch, or pulse. Zero per-frame DOM rebuilds occur.

## Accessibility and keyboard

- Renders a `role="group"` named by `Label` containing three `role="slider"` elements (`"{Label}, start"`, `"{Label}, window"`, `"{Label}, end"`), each exposing `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext` formatted via `ValueFormatter`.
- Decorative chart graphics and readout labels are hidden from assistive technology; keyboard focus renders a crisp focus ring around the active edge or full window frame.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the start edge, window, and end edge sliders |
| `ArrowRight` / `ArrowUp` | Moves the focused edge or entire window forward by `Step` |
| `ArrowLeft` / `ArrowDown` | Moves the focused edge or entire window backward by `Step` |
| `Shift+Arrow`, `PageUp` / `PageDown` | Moves by `LargeStep` |
| `Home` / `End` | Moves window to domain bounds, or edge as far as `MinSpan` / `MaxSpan` permit |

## API reference

Public properties and callbacks on `WindowRange`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Optional single override color for both frame and chart series line. |
| `ChartHeight` | `float` | `112` | Height of the chart plot in pixels, clamped to `[64, 240]`. |
| `Disabled` | `bool` | `false` | Disables pointer, wheel, and keyboard interaction and dims contrast. |
| `End` | `double?` | `null` | End of the window in domain units; `null` defaults to `Maximum`. |
| `IsLive` | `bool` | `false` | Pulses an expanding ring on the latest data point to indicate live updates. |
| `Label` | `string` | `"Date range"` | Group accessible name and prefix for the start, window, and end sliders. |
| `LargeStep` | `double?` | `null` | Distance moved by `PageUp`/`PageDown` and `Shift+Arrow`; `null` defaults to one tenth of the domain. |
| `MaxSpan` | `double?` | `null` | Widest allowed window (`end - start`); `null` defaults to the whole domain. |
| `Maximum` | `double?` | `null` | End of the domain; `null` defaults to `Minimum + Math.Max(count - 1, 0)`. |
| `MinSpan` | `double?` | `null` | Narrowest allowed window (`end - start`); `null` defaults to one `Step`. |
| `Minimum` | `double` | `0` | Start of the domain. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `ShowSpan` | `bool` | `true` | Shows the middle span readout between start and end. |
| `Start` | `double?` | `null` | Start of the window in domain units; `null` defaults to the start of the last quarter. |
| `Step` | `double` | `1` | Both ends snap to multiples of `Step` counted from `Minimum`. |
| `Data` | `IReadOnlyList<double>?` | `null` | Series values spread evenly from `Minimum` to `Maximum`. |
| `Ticks` | `IEnumerable<WindowRangeTick>?` | `null` | Axis tick labels rendered under the chart. |
| `OnReady` | `Action<WindowRange>?` | `null` | Invoked once mounted so hosts can call `SetRange(start, end)` or `SetData(data)`. |
| `OnValueChanged` | `Action<double, double>?` | `null` | Invoked on every window change (during drag, coast, keys, wheel, or `SetRange`). |
| `OnValueCommitted` | `Action<double, double>?` | `null` | Invoked once the window settles after a drag, flick coast, wheel zoom, or key press. |
| `SpanFormatter` | `Func<double, string>?` | `null` | Formats the centered span readout from `end - start`. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats start/end readouts and assistive slider descriptions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `WindowEnd` | `double` | `read-only` | Committed end of the window after defaults, snapping, and span limits. |
| `WindowStart` | `double` | `read-only` | Committed start of the window after defaults, snapping, and span limits. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, flick coasting, rubber-band limits, rolling readouts, chart morph, and live pulse. |
| `Reduced` | `1` | Instant snaps for frame, readouts, and chart updates without coasting, stretch, or pulse. |
| `Off` | `2` | All motion disabled; values and visuals update immediately. |

### `WindowRangeTick` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | Domain position along the horizontal axis where the tick label sits. |
| `Label` | `string` | `—` | Short axis label rendered beneath the chart at `Value`. |

## Related

- [Date range picker](/arc/date-range-picker): Calendar popover for picking exact dates across months or years.
- [Brush chart](/arc/brush-chart): Full-featured chart zooming with event markers.
- [Range histogram slider](/arc/range-histogram-slider): Numeric range selector over a binned frequency distribution.
- [Slider](/arc/slider): Plain range slider without chart series context.

## Source

- `src/AwA.Arc.Special.Visuals/Sliders/WindowRange.cs`
- NuGet package: `AwAUI.Arc.Special`
