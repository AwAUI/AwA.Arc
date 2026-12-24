---
title: "Enum selector"
summary: "AOT-safe enum radio and [Flags] bitmask three-state checkbox selector."
---

<Demo name="Plain enum & [Flags] bitmask" />

## When to use

`EnumSelector` — AOT-safe enum radio and [Flags] bitmask three-state checkbox selector.

- Use when you need AOT-safe enum radio and [Flags] bitmask three-state checkbox selector.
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

### Display modes & custom labels

Override DisplayMode between Auto, Radio, and Check, or supply a LabelFormatter for friendly copy.

<Demo name="Display modes & custom labels" />

### Multi-column grid & disabled state

Arrange dense options across Columns = 2 or 3, or lock selections with Disabled.

<Demo name="Multi-column grid & disabled state" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-checked`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: AOT-safe generic enum selector: renders radio options for plain enums and bitmask three-state checkboxes for `[Flags]` enums (composite members show an indeterminate dash when partially set, and zero members clear all bits).

## API reference

Public properties and callbacks on `EnumSelector`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `1` | Number of columns in the option grid. |
| `DefaultBits` | `ulong` | `0` | Initial bitmask / ordinal value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables all enum options. |
| `DisplayMode` | `EnumSelectorDisplayMode` | `Auto` | Auto (Radio for plain, Check for Flags), Radio, or Check. |
| `IsFlags` | `bool` | `false` | Whether the represented enum has `[Flags]` bitmask semantics. |
| `SelectedBits` | `ulong?` | `null` | Controlled selected bitmask / ordinal value. |
| `Options` | `IReadOnlyList<EnumSelectorOption>` | `[]` | Options representing enum members. |
| `Header` | `string?` | `null` | Optional heading displayed above the options. |
| `SelectedBitsChanged` | `Action<ulong>?` | `null` | Callback invoked when the selected bitmask / ordinal value changes. |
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
| `BitValue` | `ulong` | `—` | Numeric value supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.

## Source

- `src/AwA.Arc.Primitives/Toggles/EnumSelector.cs`
- NuGet package: `AwAUI.Arc`
