---
title: "Enum selector"
summary: "AOT-safe enum radio and [Flags] bitmask three-state checkbox selector."
---

<Demo name="Plain enum & [Flags] bitmask" />

## When to use

`EnumSelector` turns a .NET enum into an interactive group of choices without reflection. Use `EnumSelector<TEnum>` when binding directly to a strongly typed C# enum—plain enums automatically render as single-choice radio buttons, while `[Flags]` enums render as bitmask-aware three-state checkboxes (where composite members display an indeterminate dash when partially set, and zero members clear all bits). Use the non-generic `EnumSelector` when driving options dynamically via `EnumSelectorOption` bitmasks.

- **Settings and preferences backed by enums**: Bind a `ThemeMode`, `Density`, or `Priority` enum directly to `EnumSelector<TEnum>` with humanized labels or a custom `LabelFormatter`.
- **Permissions and token scopes (`[Flags]`)**: Present `Read`, `Write`, `Execute`, and composite `ReadWrite` or `None` flags so toggling a composite member updates all underlying bits consistently.
- **Triage and filter toolbars**: Arrange short status or severity enums across two or three columns using `Columns`.
- **Policy and locked configuration views**: Display fixed or enterprise-managed permissions in a disabled grid (`Disabled="true"`) or disable individual `EnumSelectorOption` items.

## When not to use

- **Long enum lists (>8 members)**: Use [Select](/arc/select) or [Combobox](/arc/combobox) so the list stays compact inside a searchable or scrollable menu.
- **String-keyed choices that are not enums**: Use [Radio group](/arc/radio-group) for vertical text options, [Radio cards](/arc/radio-cards) for rich cards with badges and icons, or [Checkbox](/arc/checkbox) for independent boolean flags.
- **Single boolean on/off toggle**: Use [Switch](/arc/switch) or [Checkbox](/arc/checkbox) instead of a two-member enum selector.
- **Multi-property object editing**: Use [Property grid](/arc/property-grid) when editing enum fields alongside numbers, text, and toggles for an entire object.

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

<div class="flex flex-col gap-6">
    <EnumSelector TEnum="Priority"
                  Header="Issue priority"
                  Value="@_priority.Value"
                  ValueChanged="v => _priority.Value = v" />

    <EnumSelector TEnum="TokenScopes"
                  Header="Token scopes ([Flags])"
                  Columns="2"
                  Value="@_scopes.Value"
                  ValueChanged="v => _scopes.Value = v" />
</div>

@code {
    readonly State<Priority> _priority = new(Priority.Medium);
    readonly State<TokenScopes> _scopes = new(TokenScopes.Read | TokenScopes.Export);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var priority = new State<Priority>(Priority.Medium);
var scopes = new State<TokenScopes>(TokenScopes.Read | TokenScopes.Export);

new EnumSelector<Priority>
{
    Header = "Issue priority",
    Value = priority.Value,
    ValueChanged = v => priority.Value = v,
};

new EnumSelector<TokenScopes>
{
    Header = "Token scopes ([Flags])",
    Columns = 2,
    Value = scopes.Value,
    ValueChanged = v => scopes.Value = v,
};
```

## Examples

### Display modes & custom labels

Override `DisplayMode` between `Auto`, `Radio`, and `Check`, or supply a `LabelFormatter` to customize member labels without modifying the enum definition.

<Demo name="Display modes & custom labels" />

### Multi-column grid & disabled state

Arrange dense options across `Columns = 2` or `3`, or lock selections cleanly with `Disabled`.

<Demo name="Multi-column grid & disabled state" />

## Anatomy and states

### Anatomy

1. **Header (`arc-enum-selector-header`)**: Optional `13px` medium-weight heading rendered above the option grid; also populates `aria-label` on the root group.
2. **Option grid (`arc-enum-selector-grid`)**: CSS Grid (`gap-x-4 gap-y-2`) dividing space evenly across `Columns` (`minmax(0, 1fr)`).
3. **Options (`arc-enum-selector-option` or `Checkbox`)**:
   - In **Radio** mode, each option renders a `17px` circular indicator (`arc-radio-indicator`), label, and optional description inside a `Role.Radio` button.
   - In **Check** mode, each option renders an Arc [Checkbox](/arc/checkbox) supporting checked, unchecked, and `[Flags]` indeterminate composite states.

### `[Flags]` bitmask semantics

When the enum carries `[Flags]` (or `IsFlags="true"` on the non-generic `EnumSelector`):

- **Zero members (`BitValue == 0`, e.g., `None`)**: Checked only when `current == 0`; clicking a zero member clears every bit (`0UL`), and enabling any other flag unchecks it.
- **Composite members**: Checked when all member bits are set, `Indeterminate` (`aria-checked="mixed"`) when only a subset of its bits are set, and clicking a composite member sets or clears all of its bits together.
- **Signed and 64-bit backing types**: `EnumSelector<TEnum>` handles `sbyte`, `short`, `int`, `long`, and all unsigned counterparts (`byte`, `ushort`, `uint`, `ulong`) cleanly via `Type.GetTypeCode`.

### Interaction states

- **Disabled** (`Disabled`): Disables all options across the grid (`disabled:opacity-50`) while preserving layout alignment; individual `EnumSelectorOption` entries can also set `IsEnabled = false`.
- **Controlled / Uncontrolled**: Use `Value` + `ValueChanged` (or `SelectedBits` + `SelectedBitsChanged`) for external state ownership, or `DefaultValue` / `DefaultBits` for uncontrolled state.

### Composition and shell properties

Both `EnumSelector<TEnum>` and `EnumSelector` accept `Class` (merged onto the `flex flex-col gap-2` root container) and `Rest` (forwarded to the root element).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-border-strong`, `--arc-foreground`, `--arc-secondary`, `--arc-focus-ring`

## Motion

- **Option micro-motion**: Radio options transition indicator borders and fills smoothly on selection, while checkbox-mode `[Flags]` options inherit `Checkbox`'s `ArcStrokeDraw` animation and `arc-press-95` press feedback.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** animates stroke draws and transitions, **Reduced** minimizes motion, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: Sets `role="radiogroup"` on the root when in `Radio` mode and `role="group"` when in `Check` mode.
- **ARIA attributes**: Populates `aria-label` from `Header` when provided; radio options expose `Role.Radio` with `aria-checked="true"|"false"`, and checkbox options expose `Role.CheckBox` with `aria-checked="true"|"false"|"mixed"`.
- **Keyboard interaction**: Move focus across options with `Tab` / `Shift+Tab` (draws `focus-visible:ring-2 focus-visible:ring-focus-ring`) and activate or toggle the focused option with `Space` or `Enter`.

## Responsive and performance notes

- **AOT-safe enumeration**: `EnumSelector<TEnum>` caches `Enum.GetValues<TEnum>()` and `[Flags]` metadata in static fields per closed generic type, avoiding runtime reflection over properties and staying compatible with Native AOT and trimming.
- **Grid responsiveness**: `Columns` controls the CSS grid column count directly (`repeat(cols, minmax(0, 1fr))`); keep `Columns` between `1` and `3` on narrow panels so labels do not wrap awkwardly.

## API reference

Public properties and callbacks on `EnumSelector` (non-generic):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `1` | Number of columns in the option grid. |
| `DefaultBits` | `ulong` | `0` | Initial bitmask / ordinal value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables all enum options. |
| `DisplayMode` | `EnumSelectorDisplayMode` | `Auto` | `Auto` (Radio for plain, Check for Flags), `Radio`, or `Check`. |
| `IsFlags` | `bool` | `false` | Whether the represented enum has `[Flags]` bitmask semantics. |
| `SelectedBits` | `ulong?` | `null` | Controlled selected bitmask / ordinal value. |
| `Options` | `IReadOnlyList<EnumSelectorOption>` | `[]` | Options representing enum members. |
| `Header` | `string?` | `null` | Optional heading displayed above the options. |
| `SelectedBitsChanged` | `Action<ulong>?` | `null` | Callback invoked when the selected bitmask / ordinal value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Public properties and callbacks on `EnumSelector<TEnum>` (generic):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `TEnum?` | `null` | Controlled selected enum value. |
| `DefaultValue` | `TEnum` | `default` | Initial selected enum value when uncontrolled. |
| `ValueChanged` | `Action<TEnum>?` | `null` | Callback invoked when the selected enum value changes. |
| `LabelFormatter` | `Func<TEnum, string>?` | `null` | Optional formatter mapping enum members to display labels (defaults to humanized PascalCase). |
| `Header` | `string?` | `null` | Optional heading rendered above the options. |
| `DisplayMode` | `EnumSelectorDisplayMode` | `Auto` | Presentation mode (`Auto`, `Radio`, or `Check`). |
| `Columns` | `int` | `1` | Number of grid columns. |
| `Disabled` | `bool` | `false` | Disables all options. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `EnumSelectorDisplayMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Radio buttons for a plain enum; checkboxes for a `[Flags]` enum. |
| `Radio` | `1` | Radio buttons (single choice, including composite members of a `[Flags]` enum). |
| `Check` | `2` | Checkboxes (bitmask combination for `[Flags]` enums; mutually exclusive check for plain enums). |

### `EnumSelectorOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `BitValue` | `ulong` | `—` | Bitmask or ordinal numeric value for the option. |
| `Label` | `string` | `—` | Display label shown beside the radio dot or checkbox. |
| `Description` | `string?` | `null` | Optional secondary description rendered below the label in Radio mode. |
| `IsEnabled` | `bool` | `true` | Whether this individual option can be toggled. |

## Related

- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Select](/arc/select): Searchable dropdown menu for long option lists.
- [Property grid](/arc/property-grid): Inspector grid for editing all properties of an object, including enums.

## Source

- `src/AwA.Arc.Primitives/Toggles/EnumSelector.cs`
- NuGet package: `AwAUI.Arc`
