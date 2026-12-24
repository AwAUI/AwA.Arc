---
title: "Split button"
summary: "Pairs a primary action with a secondary chevron menu for alternate commands."
---

<Demo name="Merge strategies" />

## When to use

`SplitButton` — Pairs a primary action with a secondary chevron menu for alternate commands.

- Use when you need pairs a primary action with a secondary chevron menu for alternate commands.
- **Form and dialog commits**: pair a primary action with a secondary cancel action at a consistent height so the footer reads cleanly.
- **Toolbar and row commands**: trigger quick operations inside tables, cards, and headers with compact `Small` sizing and clear labels.
- **Short asynchronous work**: keep user focus anchored while feedback transitions in place without shifting surrounding layout.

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

<SplitButton Label="Squash and merge"
             Icon="ArcIcons.GitBranch"
             OnPrimaryClick="_ => SquashAndMerge()"
             Items="_mergeItems" />

@code {
    readonly SplitButtonItem[] _mergeItems =
    [
        new("Create a merge commit", MergeCommit, ArcIcons.GitBranch),
        new("Rebase and merge", RebaseAndMerge, ArcIcons.GitCompareArrows),
        new("Close without merging", ClosePr, ArcIcons.Trash2, IsDanger: true),
    ];
}
```

## Examples

### Secondary & Disabled

Use Secondary for supporting toolbars or set Disabled = true when the command is unavailable.

<Demo name="Secondary & Disabled" />

## Anatomy and states

### Variants and sizes

- **`ButtonVariant`**: `Primary`, `Secondary`, `Ghost`, `Danger`, `Text`
- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc split button: whole-pill press scale on primary press (120ms in, 580ms CSS spring release), stationary chevron menu anchor with spring rotation, P4 TextMorph + P5 ArcSpringWidth label, and staggered P19 menu items.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `menu`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SplitButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | Optional leading Lucide glyph inside the primary button. |
| `Label` | `string` | `""` | Text displayed on the primary button half. |
| `Size` | `ControlSize` | `Medium` | Control height scale for the split button. |
| `Variant` | `ButtonVariant` | `Primary` | Visual style shared across both button halves. |
| `Items` | `IReadOnlyList<SplitButtonItem>?` | `null` | Secondary menu actions displayed in the chevron popover. |
| `OnPrimaryClick` | `Action<PointerEvent>?` | `null` | Handler invoked when the primary button half is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` |  |
| `Secondary` | `1` |  |
| `Ghost` | `2` |  |
| `Danger` | `3` |  |
| `Text` | `4` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `SplitButtonItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `OnClick` | `Action?` | `—` | Callback invoked when the item is activated. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsDanger` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source

- `src/AwA.Arc.Primitives/Buttons/SplitButton.cs`
- NuGet package: `AwAUI.Arc`
