---
title: "Radio cards"
summary: "Rich selectable option cards with titles, descriptions, badges and active accent rings."
---

<Demo name="Preview" />

## When to use

`RadioCards` — Rich selectable option cards with titles, descriptions, badges and active accent rings.

- Use when you need rich selectable option cards with titles, descriptions, badges and active accent rings.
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

<RadioCards Columns="3"
            Options="_plans"
            Value="@_plan.Value"
            ValueChanged="v => _plan.Value = v" />

@code {
    readonly State<string> _plan = new("pro");
    readonly RadioCardOption[] _plans =
    [
        new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
    ];
}
```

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
- **ARIA attributes**: `aria-checked`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `RadioCards`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `2` | Number of grid columns used to lay out the cards. |
| `DefaultValue` | `string` | `""` | Initial active card value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables all cards in the group. |
| `Value` | `string?` | `null` | Controlled active card value. |
| `Options` | `IReadOnlyList<RadioCardOption>?` | `null` | Card option records (Value, Title, Description, Badge, Icon, IsEnabled). |
| `OnValueChange` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked when a different card is selected. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `RadioCardOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/RadioCards.cs`
- NuGet package: `AwAUI.Arc`
