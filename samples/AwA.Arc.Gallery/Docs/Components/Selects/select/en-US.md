---
title: "Select"
summary: "Popover option picker with outline or ghost trigger chrome, optional icons and descriptions, and full keyboard navigation."
---

<Demo name="Playground" />

## When to use

`Select` is the default single-value dropdown control for a short, fixed list of choices such as a billing cycle, a currency, a sort order, or a deployment region. Its trigger keeps the chosen label visible alongside an optional icon and rotating chevron, opening a popover menu anchored directly below the field.

- **Billing cycle and currency settings** where finance admins pick from a compact, fixed set of currencies or payment intervals.
- **Sort order in a table or list toolbar** using `Variant="FieldVariant.Ghost"` so the trigger blends cleanly into header chrome.
- **Subscription plans and workspace regions** where each `SelectOption` can include a short `Description` and leading `Icon`.
- **Priority or severity pickers** in ticket editors where 3–8 stable options need fast keyboard selection without a search box.

## When not to use

- **Long catalogs where typing is faster than scrolling**: use [Combobox](/arc/combobox) for live filtering across labels and descriptions.
- **Choosing multiple values**: use [Multi select](/arc/multi-select) to display selected items as chips.
- **2–4 always-visible mutually exclusive choices**: use [Segmented control](/arc/segmented-control) or [Radio group](/arc/radio-group).
- **Rich comparison cards with multi-line pricing or details**: use [Radio cards](/arc/radio-cards).
- **Menu commands that run actions instead of storing a value**: use [Dropdown menu](/arc/dropdown-menu).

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

<FormItem Label="Region" Description="Where your workspace data is stored.">
    <Select Options="_regions"
            Value="@_region.Value"
            ValueChanged="v => _region.Value = v"
            Placeholder="Select a region..." />
</FormItem>

@code {
    readonly State<string> _region = new("na");
    readonly SelectOption[] _regions =
    [
        new("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
        new("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
        new("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
    ];
}
```

### Programmatic C#

```csharp
var sortSelect = new Select
{
    Options =
    [
        new("newest", "Newest first"),
        new("oldest", "Oldest first"),
        new("az", "Name, A to Z"),
        new("custom", "Custom rank (Pro only)", IsEnabled: false),
    ],
    DefaultValue = "newest",
    Size = ControlSize.Small,
    Variant = FieldVariant.Ghost,
    ValueChanged = sort => ApplySortOrder(sort),
};
```

### Anatomy

1. **Trigger button**: A `role="combobox"` button styled by `FieldVariant` and `ControlSize`, rendering the selected option's optional `Icon` and `Label` (or muted `Placeholder`) plus a rotating `ChevronDown` icon.
2. **Popover menu**: A `rounded-[20px]` raised surface (`p-[5px]`, `min-w-[max(12rem,var(--aw-popper-anchor-width,0px))]`) anchored 4 px beneath the trigger.
3. **Scrollable option rows**: Up to `max-h-64` listbox (`role="listbox"`) with an `ArcListHighlight` glider and `min-h-[36px]` option buttons showing `Icon`, `Label`, optional `Description`, and a trailing check icon on the selected value.

### Variant

`Variant` defaults to `FieldVariant.Outline` (bordered `bg-surface` trigger for forms and inspectors). Set `Variant = FieldVariant.Ghost` to hide the resting border and background fill—ideal for table headers, inline sentences, and compact toolbars—while preserving hover/open background highlights and keyboard focus rings.

<Demo name="Variant" />

### Sizes & Disabled

`Size` accepts `ControlSize.Small` (`--arc-control-sm`), `ControlSize.Medium` (`--arc-control-md`, default), and `ControlSize.Large` (`--arc-control-lg`). Setting `Disabled = true` dims the trigger to 50% opacity, blocks pointer/keyboard activation, and closes any open menu. Individual `SelectOption` records can also set `IsEnabled: false` to stay visible at 45% opacity while being skipped by keyboard navigation.

<Demo name="Sizes & Disabled" />

## Motion

- The popover opens and closes with `animate-arc-menu-in` and `animate-arc-menu-out`, while the trigger chevron rotates (`arc-chevron`) to indicate open state.
- Moving across option rows glides the `ArcListHighlight` indicator smoothly from item to item.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays menu transitions, chevron rotation, and glider movement, **Reduced** falls back to short fades, and **Off** updates immediately.

## Accessibility and keyboard

- The trigger exposes `role="combobox"`, `aria-haspopup="listbox"`, `aria-expanded`, and `data-state`.
- The dropdown list exposes `role="listbox"`, and each option exposes `role="option"`, `aria-selected`, and `data-highlighted`.
- When using `FieldVariant.Ghost` without an external `<FormItem>` label, pass a descriptive `aria-label` via `Rest`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` (trigger) | Opens the dropdown menu with the current selection (or first enabled option) highlighted. |
| `ArrowDown` / `ArrowUp` (open) | Moves the highlight to the next or previous enabled option, wrapping around ends. |
| `Home` / `End` (open) | Jumps to the first or last enabled option in the list. |
| `Enter` / `Space` (open) | Commits the highlighted enabled option, closes the menu, and returns focus to the trigger. |
| `Escape` (open) | Closes the menu without changing the selected value. |

## API reference

Public properties and callbacks on `Select`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | Option descriptors with `Value`, `Label`, `Description`, `Icon`, and `IsEnabled`. |
| `Value` | `string?` | `null` | Controlled selected option value. |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the user picks an option. |
| `Placeholder` | `string?` | `"Select an option..."` | Muted hint shown in the trigger when no value is selected. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height and typography preset (`Small`, `Medium`, `Large`). |
| `Variant` | `FieldVariant` | `FieldVariant.Outline` | Trigger chrome style (`Outline` or `Ghost`). |
| `Disabled` | `bool` | `false` | Disables opening the dropdown and dims the trigger. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact trigger height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Standard form trigger height (`--arc-control-md`). |
| `Large` | `2` | Prominent trigger height (`--arc-control-lg`). |

### `FieldVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Outline` | `0` | Standard bordered surface trigger for forms and settings panels. |
| `Ghost` | `1` | Borderless transparent trigger at rest for toolbars and table headers. |

### `SelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique identifier committed to `Value` when selected. |
| `Label` | `string` | `—` | Primary display label shown in the trigger and dropdown list. |
| `Description` | `string?` | `null` | Optional secondary description rendered beneath `Label` in the dropdown. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon displayed in the trigger and option row. |
| `IsEnabled` | `bool` | `true` | Enables or disables selecting this option. |

## Related

- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering for longer lists.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips and `+N` overflow folding.
- [Morph select](/arc/morph-select): Compact grouped option picker with trailing metadata and automatic search.
- [Segmented control](/arc/segmented-control): Inline pill switcher for 2–4 always-visible options.
- [Dropdown menu](/arc/dropdown-menu): Contextual action menu for commands rather than form values.

## Source

- `src/AwA.Arc.Primitives/Selects/Select.cs`
- NuGet package: `AwAUI.Arc`
