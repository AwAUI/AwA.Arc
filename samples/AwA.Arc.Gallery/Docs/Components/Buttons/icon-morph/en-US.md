---
title: "Icon morph"
summary: "Crossfades and rotates cleanly between two Lucide icons when toggled."
---

<Demo name="Eight pairs" />

## When to use

`IconMorph` — Crossfades and rotates cleanly between two Lucide icons when toggled.

- Use when you need crossfades and rotates cleanly between two Lucide icons when toggled.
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

<IconMorph Icon="ArcIcons.Play"
           SecondaryIcon="ArcIcons.Pause"
           IsToggled="@_playing.Value"
           AriaLabel="Toggle playback"
           OnClick="_ => _playing.Value = !_playing.Peek()" />

@code {
    readonly State<bool> _playing = new(false);
}
```

## Examples

### Sizes

Small (16px), Medium (20px), and Large (24px) morphing glyph scales.

<Demo name="Sizes" />

## Anatomy and states

`IconMorph` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Crossfades and rotates cleanly between two Lucide icons when toggled.
- P16 PathMorph icon transition: geometrically interpolates aligned vector contours between two built-in ArcIcons glyphs on Morph, falling back to a smooth blur-scale swap for custom SvgDocument inputs without raw path data.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `IconMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible label announced by screen readers. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | Primary SVG glyph shown when IsToggled is false. |
| `IsToggled` | `bool` | `false` | Controls which icon layer is visible and drives P16 path morphing. |
| `SecondaryIcon` | `SvgDocument?` | `null` | Secondary SVG glyph shown when IsToggled is true. |
| `Size` | `ControlSize` | `Medium` | Icon box and button dimensions (Small, Medium, Large). |
| `OnClick` | `Action<PointerEvent>?` | `null` | When provided, wraps the morphing icon in an accessible button. |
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

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source

- `src/AwA.Arc.Primitives/Buttons/IconMorph.cs`
- NuGet package: `AwAUI.Arc`
