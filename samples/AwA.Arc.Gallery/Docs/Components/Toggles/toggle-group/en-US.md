---
title: "Toggle group"
summary: "Flat toggle row supporting single-selection gliding fill and multi-selection fused pills."
---

<Demo name="Playground" />

## When to use

`ToggleGroup` groups closely related toggle buttons in a flat bordered surface row. In `ToggleGroupMode.Single`, an accent-tinted indicator (`arc-toggle-group-indicator`) glides smoothly behind the active choice; in `ToggleGroupMode.Multiple`, each button toggles independently and adjacent active neighbors fuse their inner corners into a continuous highlight band.

- **Rich text formatting toolbars**: Combine Bold, Italic, Underline, and Strikethrough buttons with `Mode="ToggleGroupMode.Multiple"` so neighboring pressed styles join seamlessly.
- **View or alignment controls**: Switch between List, Grid, and Board layouts—or Start, Center, and End alignment—in `Single` mode with a gliding highlight fill.
- **Compact toolbar sizes**: Use `ControlSize.Small` (`28px` height) inside dense editor headers and `ControlSize.Large` (`40px` height) for primary tool strips.
- **Per-option gating**: Disable individual choices via `ToggleGroupOption.IsEnabled = false` (such as `"Board (Pro)"`) while keeping the rest of the row interactive.

## When not to use

- **Page-level view switchers with an elevated thumb**: Use [Segmented control](/arc/segmented-control) when switching between major views above content rather than formatting or tool toggles.
- **Tabbing between content panels**: Use [Tabs](/arc/tabs) when each option reveals a separate panel of content.
- **A single boolean setting**: Use [Switch](/arc/switch) for an immediate on/off preference or [Checkbox](/arc/checkbox) for form checkboxes.
- **Options needing descriptions**: Use [Radio group](/arc/radio-group) or [Radio cards](/arc/radio-cards) when choices require explanatory copy.
- **Wrapping multi-line filter tags**: Use [Chip group](/arc/chip-group) when many filter pills need to wrap across multiple lines.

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

<ToggleGroup Label="Text formatting"
             Mode="ToggleGroupMode.Multiple"
             SelectedValues="@_styles.Value"
             SelectedValuesChanged="v => _styles.Value = v"
             Options="_formattingOptions" />

@code {
    readonly State<IReadOnlyList<string>> _styles = new(["bold", "italic"]);
    readonly ToggleGroupOption[] _formattingOptions =
    [
        new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
        new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
        new("underline", Icon: ArcIcons.Underline, AriaLabel: "Underline"),
    ];
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var alignment = new State<string>("list");

new ToggleGroup
{
    Label = "Layout",
    Mode = ToggleGroupMode.Single,
    Value = alignment.Value,
    ValueChanged = v => alignment.Value = v,
    Options =
    [
        new ToggleGroupOption("list", "List", ArcIcons.List),
        new ToggleGroupOption("grid", "Grid", ArcIcons.LayoutGrid),
        new ToggleGroupOption("board", "Board (Pro)", ArcIcons.Columns2, IsEnabled: false),
    ],
};
```

### Icon-only accessibility

When a `ToggleGroupOption` omits `Label` and renders only an `Icon`, always supply `AriaLabel` (for example, `new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold")`) so screen readers announce the button meaningfully instead of falling back to the raw `Value`.

## Examples

### Text formatting & live preview

`ToggleGroupMode.Multiple` joins adjacent active toggles into a continuous `bg-accent-subtle` highlight band—ideal for rich text formatting toolbars.

<Demo name="Text formatting & live preview" />

### Sizes & disabled options

Compare `Small`, `Medium`, and `Large` button heights, or disable individual options (`IsEnabled: false`) without locking the entire group.

<Demo name="Sizes & disabled options" />

## Anatomy and states

### Anatomy

1. **Row container (`arc-toggle-group`)**: Inline flex bar (`rounded-control border border-border bg-surface p-0.5 shadow-resting`) using `gap-0.5` in `Single` mode and `gap-0` in `Multiple` mode so adjacent pressed pills touch cleanly.
2. **Gliding highlight (`arc-toggle-group-indicator`)**: Rendered in `Single` mode (`bg-accent-subtle`) and positioned behind the active button via `ArcLayoutWatch` measurements.
3. **Toggle buttons (`arc-toggle-group-item`)**: Interactive buttons rendering an optional leading `SvgDocument` icon (`ArcParts.Glyph`) and optional `Label`.

### Variants and sizes

- **`ControlSize.Small`**: `h-7 px-2.5 text-xs gap-1.5` (`28px` tall) with `14px` (`size-3.5`) icons.
- **`ControlSize.Medium`** (default): `h-9 px-3 text-sm gap-1.5` (`36px` tall) with `16px` (`size-4`) icons.
- **`ControlSize.Large`**: `h-10 px-3.5 text-sm gap-2` (`40px` tall) with `16px` (`size-4`) icons.

### Interaction states

- **Single vs. Multiple**: In `Single` mode, clicking an already pressed option keeps it selected; use `Value` / `DefaultValue` / `ValueChanged` (or `SelectedValues`). In `Multiple` mode, each option toggles independently and adjacent active buttons square off their inner corners (`rounded-none`, `rounded-l-none`, or `rounded-r-none`).
- **Disabled (`Disabled` or `option.IsEnabled == false`)**: Dims disabled options (`disabled:opacity-40 disabled:pointer-events-none`) and skips them during keyboard arrow navigation.

### Composition and shell properties

`ToggleGroup` accepts `Class` (merged onto the `arc-toggle-group` root container) and `Rest` (forwarding unmatched attributes to the root element).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-foreground`, `--arc-secondary`, `--arc-radius-control`, `--arc-focus-ring`

## Motion

- **Single-mode gliding fill**: `arc-toggle-group-indicator` animates `transform` and `width` over `220ms` using `ease-arc-morph` whenever the active single selection changes, updating via `SetStyleOverrides` without unnecessary rebuilds.
- **Multiple-mode fused pills**: Adjacent active options immediately fuse their shared corners into a continuous highlight band while text and icon colors transition cleanly.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** plays the `220ms` morph glide, **Reduced** minimizes spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic role**: Root exposes `role="group"` with `aria-label` populated from `Label` when set.
- **ARIA attributes**: Each toggle button maintains `aria-pressed="true"|"false"` and `data-state="on"|"off"`, using `opt.AriaLabel ?? opt.Label ?? opt.Value` for its accessible name; the gliding indicator is marked `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowRight` | Moves focus to the next enabled option (wraps to the first enabled option). |
| `ArrowLeft` | Moves focus to the previous enabled option (wraps to the last enabled option). |
| `Home` | Moves focus to the first enabled option in the row. |
| `End` | Moves focus to the last enabled option in the row. |
| `Space` / `Enter` | Toggles or selects the currently focused option. |

## API reference

Public properties and callbacks on `ToggleGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | Default selected value when uncontrolled in `Single` mode. |
| `Disabled` | `bool` | `false` | Disables interaction across all options in the group. |
| `Label` | `string?` | `null` | Accessible name of the group (e.g., `"Alignment"` or `"Text formatting"`). |
| `Mode` | `ToggleGroupMode` | `Single` | `Single` (gliding highlight) or `Multiple` (fused active pills). |
| `Size` | `ControlSize` | `Medium` | Button height preset (`Small`, `Medium`, or `Large`). |
| `Value` | `string?` | `null` | Controlled selected value (convenience for `Single` mode). |
| `DefaultSelectedValues` | `IReadOnlyList<string>?` | `null` | Initial selected values when uncontrolled. |
| `Options` | `IReadOnlyList<ToggleGroupOption>` | `[]` | Toggle buttons rendered in the row. |
| `SelectedValues` | `IReadOnlyList<string>?` | `null` | Controlled list of selected values (for `Multiple` or `Single` mode). |
| `SelectedValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when the set of selected values changes. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the single selected value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `28px` (`h-7`) buttons with `14px` icons. |
| `Medium` | `1` | Default `36px` (`h-9`) buttons with `16px` icons. |
| `Large` | `2` | Tall `40px` (`h-10`) buttons with `16px` icons. |

### `ToggleGroupMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | At most one option is pressed; selecting another moves the gliding active fill. |
| `Multiple` | `1` | Each option toggles independently; adjacent active options join into a unified highlight band. |

### `ToggleGroupOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique identifier value for the toggle option. |
| `Label` | `string?` | `null` | Optional visible text label rendered inside the button. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered via `ArcParts.Glyph`. |
| `AriaLabel` | `string?` | `null` | Accessible label used for icon-only options or custom screen-reader phrasing. |
| `IsEnabled` | `bool` | `true` | Whether this individual option can be focused and toggled. |

## Related

- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Chip group](/arc/chip-group): Wrapping multi-line filter chip bar for larger tag sets.

## Source

- `src/AwA.Arc.Primitives/Toggles/ToggleGroup.cs`
- NuGet package: `AwAUI.Arc`
