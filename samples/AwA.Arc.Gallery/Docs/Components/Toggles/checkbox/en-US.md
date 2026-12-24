---
title: "Checkbox"
summary: "Rounded checkbox supporting checked, unchecked and indeterminate mixed states."
---

<Demo name="Preview" />

## When to use

`Checkbox` — Rounded checkbox supporting checked, unchecked and indeterminate mixed states.

- Use for an independent boolean choice or multi-select item.
- **Instant settings switches**: toggle preferences, feature flags, and view modes where the change takes effect immediately.
- **Mutually exclusive choices**: pick one billing cycle, plan tier, or layout mode with clear visual selection state.
- **Compact ratings and filters**: capture quick qualitative feedback or enum bitmask flags with minimal vertical space.

## When not to use

- Use switch when the change applies immediately like a setting, and radio controls for mutually exclusive choices.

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

## Examples

### States

Static overview of unchecked, checked, indeterminate, and disabled checkboxes.

<Demo name="States" />

## Anatomy and states

`Checkbox` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Checked / Indeterminate**: tracks toggled or mixed states with crisp visual transitions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-checked`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Checkbox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controlled checked value. |
| `DefaultChecked` | `bool` | `false` | Initial checked value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Indeterminate` | `bool` | `false` | Renders the mixed dash indicator and aria-checked='mixed'. |
| `Label` | `string?` | `null` | Optional clickable label adjacent to the checkbox. |
| `CheckedChanged` | `Action<bool>?` | `null` | Callback invoked when checked state changes. |
| `IndeterminateChanged` | `Action<bool>?` | `null` | Invoked with false when an indeterminate box is clicked. |
| `OnCheckedChange` | `Action<bool>?` | `null` | Invoked after checked changes; inspect the delegate signature for the updated value or event payload. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/Checkbox.cs`
- NuGet package: `AwAUI.Arc`
