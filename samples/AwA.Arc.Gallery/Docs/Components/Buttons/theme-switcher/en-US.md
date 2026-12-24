---
title: "Theme switcher"
summary: "Toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon."
---

<Demo name="Variants" />

## When to use

`ThemeSwitcher` — Toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon.

- Use when you need toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon.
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

<div class="flex flex-wrap items-center gap-3">
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" IsIconOnly="true" />
</div>
```

## Examples

### Handling the toggle

Listen to OnToggle to persist the user's light/dark preference or synchronize external chrome.

<Demo name="Handling the toggle" />

## Anatomy and states

`ThemeSwitcher` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ButtonVariant`**: `Primary`, `Secondary`, `Ghost`, `Danger`, `Text`
- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-on`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon.
- Interactive light/dark appearance toggle bound reactively to Current, with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive light/dark appearance toggle bound reactively to Current, with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Interactive light/dark appearance toggle bound reactively to Current, with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.

## API reference

Public properties and callbacks on `ThemeSwitcher`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | Renders a square icon-only sun/moon button when true (and ShowLabel is false). |
| `ShowLabel` | `bool` | `false` | Forces the label to remain visible even when IsIconOnly is set. |
| `Size` | `ControlSize` | `Medium` | Control size scale (Small, Medium, Large). |
| `Text` | `string` | `"Switch theme"` | Button label text; set to empty string to display dynamic 'Light' / 'Dark' text. |
| `Transition` | `ThemeSwitcherVariant` | `Reveal` | Full-viewport snapshot transition: Reveal, Eclipse, Split, or Rise. |
| `Variant` | `ButtonVariant` | `Secondary` | Arc Button style variant for the trigger. |
| `OnToggle` | `Action<bool>?` | `null` | Invoked with true when switching to Dark mode, false for Light. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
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

### `ThemeSwitcherVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Reveal` | `0` |  |
| `Eclipse` | `1` |  |
| `Split` | `2` |  |
| `Rise` | `3` |  |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](/arc/action-button): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](/arc/action-swap): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](/arc/confirm-morph): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](/arc/cart-fly): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source

- `src/AwA.Arc.Primitives/Buttons/ThemeSwitcher.cs`
- NuGet package: `AwAUI.Arc`
