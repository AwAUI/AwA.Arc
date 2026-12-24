---
title: "Checkbox"
summary: "Rounded checkbox supporting checked, unchecked and indeterminate mixed states."
---

<Demo name="Preview" />

## When to use

`Checkbox` captures an independent boolean choice or multi-select state inside forms, lists, and toolbars, and supports an `Indeterminate` mixed state for parent rows whose children are only partly selected. Use it when choices are confirmed on submit or combined independently rather than applied immediately like a hardware toggle.

- **Consent and confirmation in forms**: `"Accept terms and conditions"` or `"Send invoice copy to billing contact"` where the value is committed when the user submits the form.
- **Select-all parent rows**: A parent `"Include all Arc modules"` checkbox that switches to `Indeterminate` when only some child checkboxes are checked, and checks or clears all children when clicked.
- **Table and grid row selection**: Header and row checkboxes inside [Table](/arc/table) or [Data grid](/arc/data-grid) for batch actions such as bulk export or deletion.
- **Multi-criteria filter lists**: Let users check multiple independent statuses or tags in an export dialog or sidebar filter.

## When not to use

- **An immediate on/off setting**: Use [Switch](/arc/switch) when toggling a preference takes effect right away without a save step (for example, `"Email notifications"`).
- **Mutually exclusive choices**: Use [Radio group](/arc/radio-group) or [Radio cards](/arc/radio-cards) when only one option may be selected at a time.
- **Compact filter chips toggled frequently**: Use [Chip group](/arc/chip-group) for horizontal rows of tag filters above a list.
- **Mode or view switching**: Use [Segmented control](/arc/segmented-control) or [Toggle group](/arc/toggle-group) for toolbar formatting or view-mode switches.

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

<div class="flex flex-col gap-2.5">
    <Checkbox Label="Include all Arc modules"
              Checked="@AllSelected"
              Indeterminate="@(SomeSelected && !AllSelected)"
              CheckedChanged="SetAll" />
    <div class="ml-6 flex flex-col gap-2 border-l border-border pl-4">
        <Checkbox Label="Design tokens (OKLCH ramps)" Checked="@_tokens.Value" CheckedChanged="v => _tokens.Value = v" />
        <Checkbox Label="Physical spring motion" Checked="@_springs.Value" CheckedChanged="v => _springs.Value = v" />
        <Checkbox Label="Corner shape themes" Checked="@_corners.Value" CheckedChanged="v => _corners.Value = v" />
    </div>
</div>

@code {
    readonly State<bool> _tokens = new(true);
    readonly State<bool> _springs = new(true);
    readonly State<bool> _corners = new(false);
    bool AllSelected => _tokens.Value && _springs.Value && _corners.Value;
    bool SomeSelected => _tokens.Value || _springs.Value || _corners.Value;
    void SetAll(bool next) { _tokens.Value = next; _springs.Value = next; _corners.Value = next; }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var accepted = new State<bool>(false);

new Checkbox
{
    Label = "Accept terms and conditions",
    Checked = accepted.Value,
    CheckedChanged = v => accepted.Value = v,
};
```

### Indeterminate parent behavior

When `Indeterminate` is `true`, clicking the checkbox invokes `CheckedChanged` / `OnCheckedChange` with `true` and invokes `IndeterminateChanged` with `false`. For a parent `"Select all"` checkbox, compute `Indeterminate` from child states and set every child inside `CheckedChanged`.

## Examples

### States

Static overview of unchecked, checked, indeterminate, and disabled checkboxes.

<Demo name="States" />

## Anatomy and states

### Anatomy

1. **Box (`arc-checkbox`)**: `18×18 px` rounded square (`rounded-[5px]`) with a `1px` `border-border-strong` border on `bg-surface` when unchecked, shifting to `bg-control-on` / `border-control-on` when checked or indeterminate.
2. **Indicator (`arc-checkbox-indicator`)**: Centered `12px` checkmark (`ArcIcons.Check`) or mixed dash (`ArcIcons.Minus`) in `text-control-glyph`.
3. **Label**: Optional clickable `text-sm` label placed `10px` (`gap-2.5`) after the box; clicking the label toggles the checkbox when enabled.

### Interaction states

- **Checked / Unchecked / Indeterminate**: Reflected simultaneously in `data-state="checked"|"unchecked"|"indeterminate"` and `aria-checked="true"|"false"|"mixed"`.
- **Disabled** (`Disabled`): Suppresses pointer and keyboard activation (`cursor-not-allowed opacity-50`) and dims the label (`text-muted`).
- **Controlled / Uncontrolled**: Pass `Checked` + `CheckedChanged` (or `OnCheckedChange`) for external state ownership, or `DefaultChecked` for uncontrolled state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root (applied to the outer `arc-checkbox-field` wrapper when `Label` is set, or directly to the button when `Label` is `null`), `Rest` forwards unmatched attributes, and `Ref` exposes the mounted button `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-border-strong`, `--arc-muted`, `--arc-foreground`, `--arc-focus-ring`, `--arc-background`

## Motion

- **Animated stroke draw**: When a user toggles a checkbox on under `ArcThemeManager.MotionLevel == ArcMotionLevel.Full`, `Checkbox` renders `ArcStrokeDraw` to draw the checkmark or dash smoothly.
- **Fast static mount**: Initially checked boxes (such as 100+ rows in a `Table` or `DataGrid`) render a lightweight static SVG glyph (`ArcParts.Glyph`) without mounting per-row motion primitives until interacted with.
- **Press tactile feedback**: Applying `arc-press-95` subtly scales the box down on pointer press and springs back on release.

## Accessibility and keyboard

- **Semantic role**: `Role.CheckBox` on the interactive `<button>` element.
- **ARIA attributes**: Sets `aria-checked="true"`, `"false"`, or `"mixed"` (when `Indeterminate` is `true`); the visual indicator carries `aria-hidden="true"`.
- **Icon-only checkboxes**: When `Label` is `null` (for example in a table row selector), supply a descriptive `aria-label` via `Rest`.
- **Keyboard interaction**: Focus with `Tab` / `Shift+Tab` (draws `focus-visible:ring-2 focus-visible:ring-focus-ring`) and toggle with `Space` or `Enter`.

## API reference

Public properties and callbacks on `Checkbox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controlled checked value; omit for uncontrolled behavior. |
| `DefaultChecked` | `bool` | `false` | Initial checked value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and dims the box and label. |
| `Id` | `string?` | `null` | Stable DOM identifier applied to the button element. |
| `Indeterminate` | `bool` | `false` | Renders the mixed dash indicator and sets `aria-checked="mixed"`. |
| `Label` | `string?` | `null` | Optional clickable label adjacent to the checkbox. |
| `CheckedChanged` | `Action<bool>?` | `null` | Callback invoked when checked state changes. |
| `IndeterminateChanged` | `Action<bool>?` | `null` | Invoked with `false` when an indeterminate box is clicked. |
| `OnCheckedChange` | `Action<bool>?` | `null` | Alias callback composed with `CheckedChanged`. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to access the rendered checkbox button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered button element. |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Enum selector](/arc/enum-selector): AOT-safe enum radio and `[Flags]` bitmask three-state checkbox selector.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/Checkbox.cs`
- NuGet package: `AwAUI.Arc`
