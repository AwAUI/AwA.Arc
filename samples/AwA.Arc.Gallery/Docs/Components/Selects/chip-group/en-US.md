---
title: "Chip group"
summary: "Single or multi-select Arc pill filter chips with active accent fill, check icons, and press spring feedback."
---

<Demo name="Filter chips" />

## When to use

`ChipGroup` renders a small, flat set of toggleable pill buttons so users can inspect every available option and its active state at a glance without opening a dropdown. It works best in filter toolbars, facet bars, and onboarding preference pickers where options are known, finite, and switched frequently.

- **Support inbox and ticket facets**: filter a queue by topic (`Billing`, `Refunds`, `API`, `Webhooks`) where agents toggle combinations throughout a shift.
- **Dashboard cohort or channel toggles**: filter analytics charts by region (`EMEA`, `NA`, `APAC`) or acquisition channel directly above the cards they control.
- **Single-choice status filters**: set `Multiple="false"` for mutually exclusive states such as `Open`, `In progress`, or `Closed`.
- **Onboarding topic selection**: let new workspaces pick a handful of areas of interest with optional leading icons per option.

## When not to use

- **Compact form slots or long lists**: use [Multi select](/arc/multi-select) when selected values must collapse into a single-line trigger and open a scrollable list.
- **User-created free-text tags**: use [Tag input](/arc/tag-input) when users type and invent their own tags instead of picking predefined options.
- **View or mode switches**: use [Segmented control](/arc/segmented-control) when switching between 2–4 exclusive views such as `Table`, `Board`, and `Calendar`.
- **Independent yes/no form settings**: use [Checkbox](/arc/checkbox) or [Switch](/arc/switch) when each option needs its own field label, validation message, or description.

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

### Declarative `.awaui`

```xml
@using AwA.Arc

<ChipGroup Multiple="true"
           Options="_categories"
           Values="@_selected.Value"
           ValuesChanged="next => _selected.Value = next" />

@code {
    readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["ui", "motion"]);
    readonly ChipOption[] _categories =
    [
        new("ui", "Components", ArcIcons.Layers),
        new("motion", "Motion", ArcIcons.Sparkles),
        new("tokens", "Tokens", ArcIcons.Palette),
        new("charts", "Charts", ArcIcons.ChartBar),
    ];
}
```

### Programmatic C#

```csharp
var statusChips = new ChipGroup
{
    Multiple = false,
    Value = "open",
    Options =
    [
        new("open", "Open", ArcIcons.CircleDot),
        new("progress", "In progress", ArcIcons.Clock),
        new("closed", "Closed", ArcIcons.CheckCircle2, IsEnabled: false),
    ],
    ValueChanged = next => ApplyStatusFilter(next),
};
```

### Anatomy

1. **Group container**: A wrapping `flex-wrap` container with `role="group"` and `8px` (`gap-2`) spacing between pills and wrapped rows.
2. **Chip pill**: Each option renders as a `button` (`min-h-[var(--arc-control-sm)]`, `rounded-pill`, `px-3.5`) with press scaling (`arc-press-97`).
3. **Leading glyph**: Unselected chips display their optional `ChipOption.Icon`; selected chips swap to a popping check icon (`ArcIcons.Check`) alongside `bg-accent-subtle`, `border-accent/45`, and `text-accent-strong` so state never relies on color alone.

### Single choice

Set `Multiple = false` (the default) for mutually exclusive selection bound to `Value` and `ValueChanged`. Clicking a chip selects its `Value` and switches the active check indicator to that pill. Set `Multiple = true` to toggle multiple values independently via `Values` and `ValuesChanged`.

<Demo name="Single choice" />

### Disabled options

Set `IsEnabled: false` on any `ChipOption` to render it at 45% opacity with pointer events disabled while keeping it visible so users know the option exists.

## Motion

- Clicking a chip triggers a tactile press scale (`arc-press-97`) while the selected check icon enters with a pop animation (`animate-arc-icon-pop`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays the press spring and icon pop, **Reduced** falls back to crisp opacity transitions, and **Off** updates immediately.

## Accessibility and keyboard

- The outer container carries `role="group"` with `data-multiple` reflecting single or multi-select mode.
- Each pill is a native `<button type="button">` with `aria-pressed="true"` or `"false"`, `data-state="on"` or `"off"`, and `focus-visible` ring styling.
- Provide a descriptive `aria-label` via `Class`/attributes or pair the group with a visible heading above it.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across enabled chips in the group. |
| `Enter` / `Space` | Selects the focused chip (single mode) or toggles it on/off (multiple mode). |

## API reference

Public properties and callbacks on `ChipGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<ChipOption>` | `[]` | Pill option descriptors (`Value`, `Label`, `Icon`, `IsEnabled`). |
| `Multiple` | `bool` | `false` | Enables multi-selection via `Values` and `ValuesChanged` when true. |
| `Value` | `string?` | `null` | Controlled selected value in single-choice mode (`Multiple = false`). |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled list of selected values in multi-select mode (`Multiple = true`). |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the single selected value changes. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when the selected values list changes in multi-select mode. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the chip group container. |

## Supporting types

### `ChipOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique identifier emitted to `ValueChanged` or `ValuesChanged`. |
| `Label` | `string` | `—` | Visible text label rendered inside the pill. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon shown while the chip is unselected. |
| `IsEnabled` | `bool` | `true` | Enables or disables interaction for this chip. |

## Related

- [Multi select](/arc/multi-select): Single-line multi-select dropdown with removable chips and `+N` overflow folding.
- [Select](/arc/select): Popover single-option picker for compact forms.
- [Segmented control](/arc/segmented-control): Pill bar for switching between 2–4 mutually exclusive views or modes.
- [Tag input](/arc/tag-input): Free-text tag composer for user-defined labels.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.

## Source

- `src/AwA.Arc.Primitives/Selects/ChipGroup.cs`
- NuGet package: `AwAUI.Arc`
