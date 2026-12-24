---
title: "Rating"
summary: "Interactive star rating control with hover preview and keyboard arrow stepping."
---

<Demo name="Preview" />

## When to use

`Rating` — Interactive star rating control with hover preview and keyboard arrow stepping.

- Use when you need interactive star rating control with hover preview and keyboard arrow stepping.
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

<div class="flex items-center gap-3">
    <Rating Value="@_score.Value"
            ValueChanged="v => _score.Value = v"
            Max="5"
            Size="ControlSize.Large" />
    <Badge>@_score.Value / 5</Badge>
</div>

@code {
    readonly State<int> _score = new(4);
}
```

## Examples

### Sizes & Read-only

Small, Medium, and Large star scales alongside a non-interactive read-only display.

<Demo name="Sizes & Read-only" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Accessibility and keyboard

- Interactive star rating control with hover preview and keyboard arrow stepping.
- Interactive star rating control with zero-rebuild hover preview, keyboard stepping, and optional read-only mode.
- **Semantic roles**: `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |

## Responsive and performance notes

- **Responsive**: Interactive star rating control with hover preview and keyboard arrow stepping.
- **Responsive**: Interactive star rating control with zero-rebuild hover preview, keyboard stepping, and optional read-only mode.

## API reference

Public properties and callbacks on `Rating`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `int` | `0` | Initial rating when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Max` | `int` | `5` | Total number of stars rendered. |
| `ReadOnly` | `bool` | `false` | Displays filled stars without hover or click interaction. |
| `Size` | `ControlSize` | `Medium` | Star glyph size: Small, Medium, or Large. |
| `Value` | `int?` | `null` | Controlled star rating between 0 and Max. |
| `ValueChanged` | `Action<int>?` | `null` | Callback fired when a star is clicked or stepped via keyboard. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](/arc/radio-cards): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.

## Source

- `src/AwA.Arc.Primitives/Toggles/Rating.cs`
- NuGet package: `AwAUI.Arc`
