---
title: "Split bar"
summary: "44px proportional split bar with OKLab-tinted segments, 3px solid trailing caps, damped hover widening, outside S-curve label lane, and rolling readout."
---

<Demo name="Traffic by source" />

## When to use

`SplitBar` displays how one total breaks down into two to eight proportional parts inside a single 44 px horizontal track. Hovering or navigating to any segment triggers damped-harmonic hover widening (`+4.5%` minimum boost or enough width to reveal its inline label) while sibling segments give way proportionally and the rolling odometer readout displays that segment's exact value and share.

- **Traffic or signup attribution**: compare Organic search, Direct, Paid search, Social, Referral, and Other inside a compact top-of-dashboard card with live `7d` / `30d` / `90d` spring reflow.
- **Storage or cluster capacity quotas**: set `Total` larger than the sum of `Segments` to leave the unused portion hollow on the track with a custom `RemainderLabel` (`"Free space"`), and toggle `ShowsPercent = false` to read raw units (`GB`).
- **Long-tail response status codes or skew**: let tiny slivers (`404`, `429`, `502`) glide smoothly into the collision-avoided outside label lane beneath the bar with cubic Bezier S-curve leader lines.
- **Interactive composition filtering**: let readers click legend entries to hide or restore segments while preserving the last remaining visible segment with a gentle refusal shake.

## When not to use

- **Comparing absolute values across many categories**: use [Bar chart](/arc/bar-chart) when exact bar length comparisons across more than ~8 categories matter.
- **Centered headline total inside a ring**: use [Donut chart](/arc/donut-chart) when a circular ring layout fits the card better than a compact horizontal bar.
- **Countable 100-unit grid shares**: use [Waffle chart](/arc/waffle-chart) when discrete unit cells make proportions intuitive.
- **Composition shifts across multiple dates**: use [Streamgraph](/arc/streamgraph) when tracking how shares change over time.
- **Single-goal completion progress**: use [Progress](/arc/progress) for deterministic task completion.

## Usage

Install `AwAUI.Arc.Pro` and register Arc theme tokens and Pro controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pro

<SplitBar Title="Traffic by source"
          Description="Sessions on northwind.shop"
          Unit="sessions"
          Segments="@_segments"
          HighlightedIndex="@_highlighted.Value"
          OnHighlightedIndexChanged="@(idx => _highlighted.Value = idx)" />

@code {
    readonly SplitBarSegment[] _segments =
    [
        new("organic", "Organic search", 41600),
        new("direct", "Direct", 24800),
        new("paid", "Paid search", 19100),
        new("social", "Social", 9900),
        new("referral", "Referral", 3100),
        new("other", "Other", 1500),
    ];
    readonly State<int> _highlighted = new(-1);
}
```

### Programmatic C# usage

```csharp
var splitBar = new SplitBar
{
    Title = "Cluster NVMe storage",
    Description = "512 GB provisioned volume",
    Total = 512,
    RemainderLabel = "Free space",
    ValueSuffix = " GB",
    ValueDecimals = 1,
    ShowsPercent = false,
    Segments =
    [
        new("db", "Database", 218.4),
        new("logs", "WAL & Logs", 86.2),
        new("snapshots", "Snapshots", 64.0),
        new("cache", "Index cache", 28.5),
    ],
};
```

## Examples

### Capacity quota & remainder

Set `Total` larger than the sum of visible parts to leave the unused portion of the track open as a hollow remainder entry (`RemainderLabel`), and set `ShowsPercent = false` to display formatted values (`ValuePrefix` / `ValueDecimals` / `ValueSuffix`) directly in the legend.

<Demo name="Capacity quota & remainder" />

### Outside label lane & S-curve leaders

Shares too narrow to hold an inside label glide into the collision-avoided lane below the bar connected by cubic Bezier S-curve leader lines. Hovering any narrow sliver widens it just enough to reveal its label cleanly inside the track.

<Demo name="Outside label lane & S-curve leaders" />

## Anatomy and states

`SplitBar` renders its proportional track, outside label lane, and rolling odometer readout on retained `DrawingSurface` canvases with zero per-frame DOM rebuilds:

1. **Header & rolling readout** (`Title`, `Description`, `ShowReadout`, `TotalLabel`): displays heading/subtitle on the left and a 3-line blur-crossfading odometer readout on the right (showing `TotalLabel` + total at rest, or the highlighted segment's swatch, name, share, and value).
2. **Proportional track** (`Segments`, `Total`): 44 px bar with 2 px inner gaps, rounded outer track ends, 42% resting / 62% highlighted OKLab translucent fills, and 3 px solid trailing caps. The first four segments receive `Series1–4` colors while the fifth and sixth use neutral shades.
3. **Inside labels & outside S-curve lane**: segments render `"Name · Share"` or `"Share"` inside whenever width permits; narrower slivers drop gracefully into a 3-pass collision-avoided lane beneath the track via cubic Bezier S-curve leaders.
4. **Interactive legend** (`ShowLegend`, `ShowsPercent`, `RemainderLabel`): toggleable swatches below the lane; hidden segments collapse smoothly to zero (`IsHidden = true`) and display hollow swatches with strikethrough labels. Attempting to hide the last visible segment triggers a refusal shake.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Share reflow & hide/restore**: matching segments by `SplitBarSegment.Id` springs every edge smoothly (~0.4 s critically damped, preserving velocity on interruption) when values change or segments toggle.
- **Damped hover widening**: highlighting a segment widens it on a smooth spring (+4.5% minimum boost or exact label fit) while sibling segments yield proportionally and dim to half opacity over 0.2 s.
- **Lane & readout**: outside lane labels glide smoothly when space opens or closes, odometer digits roll in the direction of change, and refusing to hide the last visible segment shakes its legend item.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays springs, widening, and rolling digits; **Reduced** and **Off** snap edges, labels, and numbers immediately without shaking. All animation runs on `UIClock`.

## Accessibility and keyboard

- The root and track expose `role="group"` with `aria-label` (`TrackAccessibleName`) enumerating every visible share and hidden segment.
- Legend toggle buttons expose `aria-pressed` and accessible labels; status changes announce politely via `aria-live="polite"`; internal rolling digits and remainder swatches mark `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the proportional track and each toggleable legend entry. |
| `ArrowRight` / `ArrowDown` | On track: highlights and widens the next visible segment (wrapping around). |
| `ArrowLeft` / `ArrowUp` | On track: highlights and widens the previous visible segment. |
| `Home` / `End` | On track: highlights the first or last visible segment. |
| `Enter` / `Space` | On track: invokes `OnSegmentInvoked` and toggles the highlighted segment off (unless `Handled = true`). On legend: toggles visibility. |
| `Escape` | Clears the active segment highlight. |

## Responsive and performance notes

- **Responsive**: leave `Width = 0` to fill container width; inside-vs-outside label fitting recomputes dynamically whenever width changes, moving tighter shares cleanly into the outside lane on narrow viewports while wrapping the readout and legend.
- **Performance**: track geometry, 3-pass lane collision relaxation, and rolling digit glyphs paint directly inside retained `DrawingSurface` canvases with zero per-frame DOM rebuilds (`BuildCount` stays constant across hover and animation ticks).

## API reference

Public properties and callbacks on `SplitBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Subtitle line under `Title`; null omits it. |
| `Frameless` | `bool` | `false` | When true, omits the default card border, background, and padding container for seamless embedding. |
| `HighlightedIndex` | `int?` | `null` | Optional controlled highlighted segment index (`-1` for none). |
| `RemainderLabel` | `string?` | `"Remaining"` | Legend label for the empty remainder when `Total` exceeds the visible sum; null omits it. |
| `ShowLegend` | `bool` | `true` | Shows the interactive toggleable legend below the bar. |
| `ShowReadout` | `bool` | `true` | Shows the rolling odometer readout beside the heading. |
| `ShowsPercent` | `bool` | `true` | Displays share percentages in the legend; `false` shows formatted values instead. |
| `Title` | `string?` | `null` | Heading above the bar (also the accessible name); null omits the heading. |
| `Total` | `double` | `NaN` | Optional capacity larger than the sum of visible parts; leaves the remainder empty on the track. |
| `TotalLabel` | `string` | `"Total"` | Readout label shown when no segment is highlighted. |
| `Unit` | `string?` | `null` | Unit word appended after values in the readout and screen-reader announcements. |
| `ValueDecimals` | `int` | `0` | Decimal digits for formatted values (`0..6`). Shares always show 1 decimal. |
| `ValuePrefix` | `string?` | `null` | Optional prefix before every formatted value (e.g. `"$"`). |
| `ValueSuffix` | `string?` | `null` | Optional suffix after every formatted value (e.g. `" GB"`). |
| `Width` | `float` | `0` | Optional fixed track width in logical pixels; `0` fills the container responsively. |
| `Segments` | `IReadOnlyList<SplitBarSegment>` | `[]` | Proportional shares matched by stable `Id` for smooth spring reflow across updates. |
| `FormatValueFunc` | `Func<double, string>?` | `null` | Custom formatter overriding built-in prefix/decimals/suffix formatting. |
| `OnHiddenChanged` | `Action<SplitBarSegment, bool>?` | `null` | Raised when a segment is hidden or restored. |
| `OnHighlightedIndexChanged` | `Action<int>?` | `null` | Raised when the highlighted segment index changes (`-1` when cleared). |
| `OnSegmentClick` | `Action<SplitBarSegment>?` | `null` | Raised when a segment or legend entry is clicked. |
| `OnSegmentInvoked` | `Action<SplitBarSegmentInvokeEventArgs>?` | `null` | Raised on bar click or `Enter`/`Space`; set `Handled = true` to prevent keyboard toggle. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSlotCount` | `int` | `—` | Read-only count of active (non-leaving) segment slots currently laid out. |
| `BuildCount` | `int` | `—` | Diagnostic counter of `Build()` executions (remains constant across hover/animation ticks). |
| `CurrentHighlightedIndex` | `int` | `—` | Read-only index of the currently highlighted segment (`-1` when none). |
| `CurrentShares` | `IReadOnlyList<double>` | `—` | Read-only animated proportional shares (`0..1`) currently painted on the track. |
| `IsAnimating` | `bool` | `—` | Read-only flag indicating whether edge, widening, lane, or readout springs are running. |
| `LaneHeight` | `double` | `—` | Read-only resolved vertical height of the outside label lane in logical pixels. |
| `LastAnnouncement` | `string?` | `—` | Read-only most recent accessible live announcement sentence. |
| `PaintCount` | `int` | `—` | Diagnostic counter of track `DrawingSurface` paint passes. |
| `ReadoutLine` | `int` | `—` | Read-only index or state line currently displayed in the rolling readout. |
| `ReadoutText` | `string` | `—` | Read-only formatted text currently shown in the rolling readout. |
| `RemainderShare` | `double` | `—` | Read-only proportional share (`0..1`) occupied by the hollow remainder when `Total` is set. |
| `Shares` | `IReadOnlyList<double>` | `—` | Read-only target proportional shares (`0..1`) computed from visible segments. |
| `TrackAccessibleName` | `string` | `—` | Read-only full ARIA description naming the bar and every segment share. |
| `VisibleSum` | `double` | `—` | Read-only sum of values across currently visible (`!IsHidden`) segments. |

## Supporting types

### `SplitBarSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier preserving edge identity across dataset updates. |
| `Label` | `string` | `—` | Display label shown inside the track, in the outside lane, and in the legend. |
| `Value` | `double` | `—` | Non-negative numeric value determining the segment's share. |
| `Color` | `Color?` | `—` | Optional explicit segment color overriding the default `Series1–4` / neutral palette. |
| `IsHidden` | `bool` | `—` | When `true`, starts switched off (occupies no room in the bar and renders as `"Off"` in the legend). |

### `SplitBarSegmentInvokeEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Segment` | `SplitBarSegment` | `—` | The segment that was clicked or chosen with `Enter`/`Space`. |
| `Index` | `int` | `—` | Zero-based index among non-leaving segments. |
| `Share` | `double` | `—` | Base proportional share of the bar (`0..1`). |
| `Handled` | `bool` | `—` | Set to `true` to prevent `Enter`/`Space` on the track from toggling the segment off. |

## Related

- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary.
- [Waffle chart](/arc/waffle-chart): 100-cell countable grid for proportional breakdowns.
- [Bar chart](/arc/bar-chart): Compare absolute magnitudes across discrete categories on a shared baseline.
- [Progress](/arc/progress): Single-task completion bar for ongoing operations.

## Source

- `src/AwA.Arc.Pro/Charts/SplitBar.cs`
- NuGet package: `AwAUI.Arc.Pro`
