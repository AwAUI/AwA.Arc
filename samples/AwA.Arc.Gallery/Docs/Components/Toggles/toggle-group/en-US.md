---
title: "Toggle group"
summary: "Flat toggle row supporting single-selection gliding fill and multi-selection fused pills."
---

<Demo name="Playground" />

## When to use

`ToggleGroup` — Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

- Use when you need flat toggle row supporting single-selection gliding fill and multi-selection fused pills.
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

## Examples

### Text formatting & live preview

Multiple mode joins adjacent active toggles into a continuous highlight band — ideal for rich text formatting bars.

<Demo name="Text formatting & live preview" />

### Sizes & disabled options

Compare Small, Medium, and Large heights, or disable individual options without locking the whole group.

<Demo name="Sizes & disabled options" />

## Anatomy and states

Use ToggleGroup in toolbars for view switching or text formatting. For tabbing between separate panels, use SegmentedControl or Tabs.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-radius-control`, `--arc-scrim`, `--arc-surface`

## Motion

- Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.
- In Single mode, one active fill glides smoothly between options; in Multiple mode, each option toggles independently and adjacent pressed neighbors fuse their corners cleanly.

## Accessibility and keyboard

- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `ToggleGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | Default selected value when uncontrolled in Single mode. |
| `Disabled` | `bool` | `false` | Disables interaction across all options. |
| `Label` | `string?` | `null` | Accessible name of the group (e.g. "Alignment" or "Text formatting"). |
| `Mode` | `ToggleGroupMode` | `Single` | Single (gliding highlight) or Multiple (fused active pills). |
| `Size` | `ControlSize` | `Medium` | Small, Medium, or Large height. |
| `Value` | `string?` | `null` | Controlled selected value (convenience for Single mode). |
| `DefaultSelectedValues` | `IReadOnlyList<string>?` | `null` | Initial selected values when uncontrolled. |
| `Options` | `IReadOnlyList<ToggleGroupOption>` | `[]` | Toggle buttons rendered in the row. |
| `SelectedValues` | `IReadOnlyList<string>?` | `null` | Controlled list of selected values (for Multiple or Single mode). |
| `SelectedValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when the set of selected values changes. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the single selected value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `ToggleGroupMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | At most one option is pressed; selecting another moves the gliding active fill. |
| `Multiple` | `1` | Each option toggles independently; adjacent active options join into a unified highlight band. |

### `ToggleGroupOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Controlled selected value (convenience for Single mode). |
| `Label` | `string?` | `—` | Accessible name of the group (e.g. "Alignment" or "Text formatting"). |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `AriaLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.

## Source

- `src/AwA.Arc.Primitives/Toggles/ToggleGroup.cs`
- NuGet package: `AwAUI.Arc`
