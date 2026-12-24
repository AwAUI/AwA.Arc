---
title: "Segmented control"
summary: "Compact pill/rounded mode selector with an elevated active thumb."
---

<Demo name="Preview" />

## When to use

`SegmentedControl` — Compact pill/rounded mode selector with an elevated active thumb.

- Use when you need compact pill/rounded mode selector with an elevated active thumb.
- **Instant settings switches**: toggle preferences, feature flags, and view modes where the change takes effect immediately.
- **Mutually exclusive choices**: pick one billing cycle, plan tier, or layout mode with clear visual selection state.
- **Compact ratings and filters**: capture quick qualitative feedback or enum bitmask flags with minimal vertical space.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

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

## Examples

### Sizes & Full width

Small, Medium, and Large tracks plus stretched FullWidth mode.

<Demo name="Sizes & Full width" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-sm`, `--arc-foreground`, `--arc-radius-control`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SegmentedControl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value (defaults to first option). |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `FullWidth` | `bool` | `false` | Stretches segments equally across the full container width. |
| `Size` | `ControlSize` | `Medium` | Segment height and text size scale. |
| `Value` | `string?` | `null` | Controlled active segment value. |
| `Options` | `IReadOnlyList<SegmentedOption>?` | `null` | Segment items (Value, Label, Icon, IsEnabled). |
| `OnValueChange` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired when selection changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `SegmentedOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/SegmentedControl.cs`
- NuGet package: `AwAUI.Arc`
