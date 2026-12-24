---
title: "Radio group"
summary: "Mutually exclusive option list with crisp accent indicator dots."
---

<Demo name="Preview" />

## When to use

`RadioGroup` — Mutually exclusive option list with crisp accent indicator dots.

- Use for one choice among a small number of mutually exclusive options.
- **Instant settings switches**: toggle preferences, feature flags, and view modes where the change takes effect immediately.
- **Mutually exclusive choices**: pick one billing cycle, plan tier, or layout mode with clear visual selection state.
- **Compact ratings and filters**: capture quick qualitative feedback or enum bitmask flags with minimal vertical space.

## When not to use

- Use select when space is scarce or the option list is long; use checkbox or multi-select for multiple selections.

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
    <RadioGroupItem Value="instant" Label="Instant" Description="Snappy 120Hz spring response for desktop precision." />
    <RadioGroupItem Value="balanced" Label="Balanced" Description="Arc's default physical damping curve." />
    <RadioGroupItem Value="reduced" Label="Reduced motion" Description="Gentle opacity crossfades without overshoot." />
</RadioGroup>

@code {
    readonly State<string> _mode = new("balanced");
}
```

## Examples

### Horizontal layout

Set Orientation = Orientation.Horizontal for compact inline option rows.

<Demo name="Horizontal layout" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-disabled`, `aria-hidden`, `aria-orientation`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `RadioGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables all radio items in the group. |
| `Orientation` | `Orientation` | `Vertical` | Layout direction for RadioGroupItem children. |
| `Value` | `string?` | `null` | Controlled selected item value. |
| `OnValueChange` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked with the newly selected item's Value. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/RadioGroup.cs`
- NuGet package: `AwAUI.Arc`
