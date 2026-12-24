---
title: "Radio group"
summary: "Mutually exclusive option list with crisp accent indicator dots."
---

<Demo name="Preview" />

## When to use

`RadioGroup` renders a visible list of mutually exclusive choices using `RadioGroupItem` children connected via shared context scope. Every option stays on screen at once—optionally paired with a secondary `Description` or custom child content—so users can compare choices before selecting one.

- **Motion, density, or behavior presets**: Let users choose between `"Instant"`, `"Balanced"`, and `"Reduced motion"` where each item benefits from a one-sentence explanation.
- **Checkout shipping or export format selection**: Present CSV, Parquet, and JSON export choices, or Standard vs. Express delivery options, with supporting details beneath each label.
- **Role or permission assignment**: Offer Viewer, Editor, and Admin choices in an invitation form while keeping unavailable tiers visible via `Disabled="true"` on a specific `RadioGroupItem`.
- **Compact inline settings rows**: Switch `Orientation` to `Orientation.Horizontal` for dense option rows such as `"Compact"`, `"Comfortable"`, and `"Spacious"`.

## When not to use

- **Long option lists (>6 items)**: Use [Select](/arc/select) or [Combobox](/arc/combobox) to keep forms compact and searchable.
- **Multiple independent selections**: Use [Checkbox](/arc/checkbox) when more than one choice can be enabled at once.
- **Rich options with badges, icons, and card borders**: Use [Radio cards](/arc/radio-cards) when each choice should read as a standalone selectable card.
- **Immediate view switching above panels**: Use [Segmented control](/arc/segmented-control) for compact pill tabs that swap the visible view immediately.
- **Single boolean setting**: Use [Switch](/arc/switch) when turning one preference on or off immediately.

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

<RadioGroup Value="@_mode.Value" ValueChanged="v => _mode.Value = v">
    <RadioGroupItem Value="instant"
                    Label="Instant"
                    Description="Snappy 120Hz spring response for desktop precision." />
    <RadioGroupItem Value="balanced"
                    Label="Balanced"
                    Description="Arc's default physical damping curve." />
    <RadioGroupItem Value="reduced"
                    Label="Reduced motion"
                    Description="Gentle opacity crossfades without overshoot." />
</RadioGroup>

@code {
    readonly State<string> _mode = new("balanced");
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var mode = new State<string>("balanced");

new RadioGroup
{
    Value = mode.Value,
    ValueChanged = v => mode.Value = v,
    Children =
    [
        new RadioGroupItem { Value = "instant", Label = "Instant", Description = "Snappy 120Hz spring response for desktop precision." },
        new RadioGroupItem { Value = "balanced", Label = "Balanced", Description = "Arc's default physical damping curve." },
        new RadioGroupItem { Value = "reduced", Label = "Reduced motion", Description = "Gentle opacity crossfades without overshoot." },
    ],
};
```

### Content guidelines

- **Keep labels parallel**: Use the same grammatical form for every `RadioGroupItem` in a group (for example, all nouns or all density adjectives).
- **Use descriptions for differentiation**: Add `Description` only when the label alone does not distinguish the choices, and keep each description to a single sentence.

## Examples

### Horizontal layout

Set `Orientation="Orientation.Horizontal"` for compact inline option rows, and disable individual `RadioGroupItem` entries with `Disabled="true"`.

<Demo name="Horizontal layout" />

## Anatomy and states

### Anatomy

1. **Group container (`arc-radio-group`)**: Renders vertically (`flex-col gap-2.5`) by default or wraps horizontally (`flex-row flex-wrap items-center gap-4`) when `Orientation == Orientation.Horizontal`, providing `RadioGroup.Scope` to all child items.
2. **Radio item (`arc-radio-item`)**: Transparent `Role.Radio` button aligning the indicator circle at the top of the text block (`items-start gap-2.5`).
3. **Indicator ring (`arc-radio-indicator`)**: `17×17 px` circle (`border-border-strong bg-surface`) that fills with `border-control-on bg-control-on` when selected.
4. **Active dot**: `7×7 px` circle in `bg-control-glyph` animated with `animate-arc-dot-pop` inside the selected indicator ring.
5. **Label, description, and custom children**: Optional `text-sm font-medium` `Label`, `13px` `text-secondary` `Description`, and any custom `Children` rendered inside the item body.

### Interaction states

- **Selected (`data-state="checked"`)**: Fills the indicator ring with `bg-control-on` and displays the center dot.
- **Unselected (`data-state="unchecked"`)**: Darkens the indicator border on hover (`group-hover:border-foreground`).
- **Disabled (`Disabled`)**: Setting `Disabled` on `RadioGroup` disables all descendant items (`aria-disabled="true"`); setting `Disabled` on a single `RadioGroupItem` locks only that item (`opacity-50 cursor-not-allowed`).
- **Controlled / Uncontrolled**: Pass `Value` + `ValueChanged` (or `OnValueChange`) for external state control, or `DefaultValue` for uncontrolled state.

### Composition and shell properties

Both `RadioGroup` and `RadioGroupItem` support `Class`, `Children`, and `Rest` (forwarding unmatched attributes such as `aria-label` to their respective root elements), and `RadioGroupItem` also accepts `Id`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-border-strong`, `--arc-foreground`, `--arc-secondary`, `--arc-focus-ring`, `--arc-background`

## Motion

- **Dot pop animation**: Selecting a `RadioGroupItem` pops its inner `7px` `control-glyph` dot in via `animate-arc-dot-pop`.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** plays the dot pop animation, **Reduced** minimizes motion, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `RadioGroup` sets `role="radiogroup"` on the container, and each `RadioGroupItem` renders with `Role.Radio`.
- **ARIA attributes**: Sets `aria-orientation="vertical"|"horizontal"` and `aria-disabled="true"` (when disabled) on the group; each item exposes `aria-checked="true"|"false"` and hides its decorative indicator ring via `aria-hidden="true"`. Provide an `aria-label` via `Rest` on `RadioGroup` when no visible heading labels the group.
- **Keyboard interaction**: Move focus between `RadioGroupItem` buttons with `Tab` / `Shift+Tab` (draws `focus-visible:ring-2 focus-visible:ring-focus-ring`) and select the focused item with `Space` or `Enter`.

## API reference

Public properties and callbacks on `RadioGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables all radio items in the group. |
| `Orientation` | `Orientation` | `Vertical` | Layout direction (`Vertical` or `Horizontal`) for `RadioGroupItem` children. |
| `Value` | `string?` | `null` | Controlled selected item value. |
| `OnValueChange` | `Action<string>?` | `null` | Alias callback composed with `ValueChanged` when selection changes. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked with the newly selected item's `Value`. |
| `Children` | `NodeList?` | `null` | Child `RadioGroupItem` elements rendered inside the group. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `RadioGroupItem` (component)

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Option value matched against `RadioGroup.Value`. |
| `Label` | `string?` | `null` | Primary option label text. |
| `Description` | `string?` | `null` | Optional secondary description rendered below `Label`. |
| `Disabled` | `bool` | `false` | Disables this individual item regardless of group state. |
| `Id` | `string?` | `null` | Optional DOM identifier applied to the item button. |
| `Children` | `NodeList?` | `null` | Optional custom child nodes rendered inside the item body. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the item button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the item button. |

## Related

- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Enum selector](/arc/enum-selector): AOT-safe enum radio and `[Flags]` bitmask three-state checkbox selector.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.

## Source

- `src/AwA.Arc.Primitives/Toggles/RadioGroup.cs`
- NuGet package: `AwAUI.Arc`
