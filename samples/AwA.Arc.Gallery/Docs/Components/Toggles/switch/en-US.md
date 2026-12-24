---
title: "Switch"
summary: "Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch."
---

<Demo name="Playground" />

## When to use

`Switch` — Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.

- Use for immediate on/off settings and feature toggles.
- **Instant settings switches**: toggle preferences, feature flags, and view modes where the change takes effect immediately.
- **Mutually exclusive choices**: pick one billing cycle, plan tier, or layout mode with clear visual selection state.
- **Compact ratings and filters**: capture quick qualitative feedback or enum bitmask flags with minimal vertical space.

## When not to use

- Use checkbox for form values that are submitted later or for selecting multiple rows/items.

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

<Switch Label="Email notifications" DefaultChecked="true" />
```

## Examples

### Preferences group

Multiple controlled switches updating live summary state.

<Demo name="Preferences group" />

### States

Unchecked, checked, and disabled switch states.

<Demo name="States" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Checked / Indeterminate**: tracks toggled or mixed states with crisp visual transitions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- Arc tactile toggle switch with spring thumb glide and press-stretch motion driven by `arc.css`.

## Accessibility and keyboard

- **ARIA attributes**: `aria-checked`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Switch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controlled checked state; omit for uncontrolled behavior. |
| `DefaultChecked` | `bool` | `false` | Initial state when uncontrolled. |
| `Disabled` | `bool` | `false` | Prevents toggling and dims the control. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Label` | `string?` | `null` | Optional interactive label placed next to the switch. |
| `CheckedChanged` | `Action<bool>?` | `null` | Callback fired whenever the switch toggles. |
| `OnCheckedChange` | `Action<bool>?` | `null` | Alias callback composed with CheckedChanged. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/Switch.cs`
- NuGet package: `AwAUI.Arc`
