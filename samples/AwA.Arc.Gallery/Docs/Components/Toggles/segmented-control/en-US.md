---
title: "Segmented control"
summary: "Compact pill/rounded mode selector with an elevated active thumb."
---

<Demo name="Preview" />

## When to use

`SegmentedControl` presents two to five mutually exclusive view modes or filters on a recessed track with an elevated sliding thumb (`arc-segmented-thumb`) beneath the active segment. Keep all options visible in a single horizontal row when switching between views of the same data rather than navigating to separate pages.

- **Workspace view switchers**: Switch between `"Overview"`, `"Analytics"`, and `"Settings"` (with optional Lucide `ArcIcons`) in a page or panel header.
- **Chart time-range selectors**: Let dashboard users toggle `"24H"`, `"7D"`, `"30D"`, and `"1Y"` in a compact `ControlSize.Small` bar above a chart.
- **Preview vs. code inspectors**: Stretch segments evenly across a sidebar or inspector panel using `FullWidth="true"` (`"Preview"`, `"Code"`, `"Tokens"`).
- **Environment or status filters**: Toggle between `"All"`, `"Open"`, and `"Resolved"` or `"Production"` and `"Staging"` while keeping the active context visible.

## When not to use

- **Monthly vs. annual billing switches**: Use [Billing toggle](/arc/billing-toggle) when you need an inline savings badge paired with [Billing price](/arc/billing-price).
- **Toolbar formatting or multi-select toggles**: Use [Toggle group](/arc/toggle-group) when options act as flat toolbar buttons or support `Mode="Multiple"` fused selection.
- **Options requiring descriptions or vertical stacking**: Use [Radio group](/arc/radio-group) or [Radio cards](/arc/radio-cards) when each choice needs multi-line explanation or card metadata.
- **Full page navigation with panel content**: Use [Tabs](/arc/tabs) when each tab owns distinct panel content and routing semantics.
- **Single boolean setting**: Use [Switch](/arc/switch) for an immediate on/off setting.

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

<SegmentedControl Options="_views"
                  Value="@_view.Value"
                  ValueChanged="v => _view.Value = v" />

@code {
    readonly State<string> _view = new("overview");
    readonly SegmentedOption[] _views =
    [
        new("overview", "Overview", ArcIcons.LayoutGrid),
        new("analytics", "Analytics", ArcIcons.ChartLine),
        new("settings", "Settings", ArcIcons.Settings),
    ];
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var view = new State<string>("overview");

new SegmentedControl
{
    Value = view.Value,
    ValueChanged = v => view.Value = v,
    Options =
    [
        new SegmentedOption("overview", "Overview", ArcIcons.LayoutGrid),
        new SegmentedOption("analytics", "Analytics", ArcIcons.ChartLine),
        new SegmentedOption("settings", "Settings", ArcIcons.Settings),
    ],
};
```

### Content guidelines

- **Keep labels short**: Use one or two words (`"24H"`, `"Overview"`, `"Code"`) with `whitespace-nowrap` so segments stay compact and balanced.
- **Reserve `FullWidth` for equal-weight peers**: Enable `FullWidth="true"` inside fixed-width sidebars or cards where equal `flex-1` columns look cleaner than content-sized pills.

## Examples

### Sizes & Full width

Compare `ControlSize.Small` and `ControlSize.Medium` tracks, as well as `FullWidth="true"` stretching segments evenly across the container.

<Demo name="Sizes & Full width" />

## Anatomy and states

### Anatomy

1. **Track (`arc-segmented-control`)**: Recessed `rounded-control` container (`border-border bg-surface-muted p-[3px]`) sized to its content (`w-fit`) or stretched (`w-full`) when `FullWidth="true"`.
2. **Sliding thumb (`arc-segmented-thumb`)**: Elevated surface (`bg-surface border-border shadow-resting`) positioned behind the active segment via `ArcLayoutWatch` measurements.
3. **Segments (`arc-segmented-item`)**: `Role.Radio` buttons containing an optional `SvgDocument` icon (`ArcParts.Glyph`) and `Label`.

### Variants and sizes

- **`ControlSize.Small`**: `min-h-[30px] px-2.5 text-xs` segments with `14px` (`size-3.5`) icons.
- **`ControlSize.Medium`** (default): `min-h-[var(--arc-control-sm)] px-3 text-sm` segments with `16px` (`size-4`) icons.
- **`ControlSize.Large`**: `min-h-[42px] px-4 text-sm` segments with `18px` (`size-[18px]`) icons.

### Interaction states

- **Active (`data-state="active"`)**: Renders foreground text (`text-foreground`) above the elevated `arc-segmented-thumb` (falling back to inline `bg-surface` styling before initial layout measurement completes).
- **Inactive (`data-state="inactive"`)**: Muted text (`text-muted`) brightening to `text-foreground` on hover.
- **Disabled (`Disabled` or `option.IsEnabled == false`)**: Dims the option (`disabled:opacity-45`) and ignores clicks; reserves a `1px` transparent border on every segment so geometry never shifts during mount.
- **Controlled / Uncontrolled**: Pass `Value` + `ValueChanged` (or `OnValueChange`) for external state ownership, or `DefaultValue` (falling back to the first option's `Value`) for uncontrolled state.

### Composition and shell properties

`SegmentedControl` accepts `Class` (merged onto the track root) and `Rest` (forwarding unmatched attributes such as `aria-label` to the `radiogroup` track).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-surface-muted`, `--arc-surface`, `--arc-border`, `--arc-foreground`, `--arc-muted`, `--arc-radius-control`, `--arc-control-sm`, `--arc-focus-ring`

## Motion

- **Measured thumb slide**: `SegmentedControl` measures the active segment relative to the track via `ArcLayoutWatch` and updates `arc-segmented-thumb` transform and width directly via `SetStyleOverrides` without triggering extra rebuilds.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** slides the elevated thumb smoothly between segments, **Reduced** minimizes spatial motion, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: Track exposes `role="radiogroup"` and `data-orientation="horizontal"`, while each segment renders as a `Role.Radio` `<button>`.
- **ARIA attributes**: Each segment maintains `aria-checked="true"|"false"` and `data-state="active"|"inactive"`; the sliding thumb carries `aria-hidden="true"`. Pass `aria-label` via `Rest` when the group has no visible heading, and include a `Label` or `aria-label` for icon-only segments.
- **Keyboard interaction**: Move focus across enabled segments with `Tab` / `Shift+Tab` (draws `focus-visible:ring-2 focus-visible:ring-focus-ring`) and activate the focused segment with `Space` or `Enter`.

## API reference

Public properties and callbacks on `SegmentedControl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value (defaults to the first option's `Value` when empty). |
| `Disabled` | `bool` | `false` | Disables all segments in the control. |
| `FullWidth` | `bool` | `false` | Stretches segments equally (`flex-1`) across the full container width. |
| `Size` | `ControlSize` | `Medium` | Segment height and text/icon scale (`Small`, `Medium`, `Large`). |
| `Value` | `string?` | `null` | Controlled active segment value. |
| `Options` | `IReadOnlyList<SegmentedOption>?` | `null` | Segment items (`Value`, `Label`, `Icon`, `IsEnabled`). |
| `OnValueChange` | `Action<string>?` | `null` | Alias callback composed with `ValueChanged` when selection changes. |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired when selection changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `30px` minimum height with `text-xs` labels and `14px` icons. |
| `Medium` | `1` | Default `--arc-control-sm` minimum height with `text-sm` labels and `16px` icons. |
| `Large` | `2` | Tall `42px` minimum height with `text-sm` labels and `18px` icons. |

### `SegmentedOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique identifier returned when this segment is selected. |
| `Label` | `string` | `—` | Visible text label displayed inside the segment. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered before `Label`. |
| `IsEnabled` | `bool` | `true` | Whether this individual segment can be selected. |

## Related

- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.
- [Billing toggle](/arc/billing-toggle): Monthly vs. annual pricing switcher with an inline savings badge.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Tabs](/arc/tabs): Tabbed navigation paired with switchable content panels.

## Source

- `src/AwA.Arc.Primitives/Toggles/SegmentedControl.cs`
- NuGet package: `AwAUI.Arc`
