---
title: "Liquid tab bar"
summary: "Fluid spring-interpolated tab bar with gliding indicator."
---

<Demo name="LiquidTabBar" />

## When to use

`LiquidTabBar` — Fluid spring-interpolated tab bar with gliding indicator.

- Use when you need fluid spring-interpolated tab bar with gliding indicator.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`LiquidTabBar` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Fluid spring-interpolated tab bar with gliding indicator.
- Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, adapts to each tab's width, redraws covered tabs in inverted colors (filling outline glyphs and swapping badge/label contrast), leans subtly toward a mouse-hovered tab, squeezes on press, and supports pointer drag-scrubbing and velocity flicks with rubber-band edge resistance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `tab`.
- **ARIA attributes**: `aria-disabled`, `aria-label`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, adapts to each tab's width, redraws covered tabs in inverted colors (filling outline glyphs and swapping badge/label contrast), leans subtly toward a mouse-hovered tab, squeezes on press, and supports pointer drag-scrubbing and velocity flicks with rubber-band edge resistance.

## API reference

Public properties and callbacks on `LiquidTabBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `DefaultSelectedIndex` | `int` | `0` | Controls the default selected index setting. |
| `DefaultSelectedValue` | `string?` | `null` | Text value controlling the component's default selected value content. |
| `Labels` | `LiquidTabBarLabels` | `LiquidTabBarLabels.ActiveOnly` | Label and localization strings consumed by the component. |
| `LensBackground` | `Color?` | `null` | Controls the lens background setting. |
| `LensColor` | `Color?` | `null` | Controls the lens color setting. |
| `LensForeground` | `Color?` | `null` | Controls the lens foreground setting. |
| `SelectedIndex` | `int?` | `null` | Controls the selected index setting. |
| `SelectedValue` | `string?` | `null` | Text value controlling the component's selected value content. |
| `TrackAnchor` | `double` | `0.5` | Controls the track anchor setting. |
| `Items` | `IReadOnlyList<LiquidTabBarItem>?` | `null` | Items rendered or managed by the component. |
| `OnSelect` | `Action<int, LiquidTabBarItem>?` | `null` | Invoked when the select event occurs; inspect the delegate signature for its event payload. |
| `OnSelectedValueChange` | `Action<string>?` | `null` | Invoked after selected value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `LiquidTabBarItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Value` | `string?` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Glyph` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `ActiveGlyph` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `BadgeCount` | `int?` | `—` | Structured data supplied by the consuming application. |
| `BadgeLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `LiquidTabBarLabels` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ActiveOnly` | `0` | Only the selected tab opens to show its label; all others show their glyph alone. |
| `Active` | `0` | Alias for ActiveOnly matching official Arc's `Active` enum member. |
| `Always` | `1` | Every tab shows its label. |
| `Never` | `2` | No tab shows its label (glyphs only); screen readers still hear the labels. |
| `None` | `2` | Alias for Never matching official Arc's `None` enum member. |

## Related

- [Action morph](/arc/action-morph): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](/arc/gooey-menu): Liquid-fused floating action menu fanning sub-items.
- [Magnify dock](/arc/magnify-dock): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](/arc/morph-nav): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](/arc/orbit-menu): Radial orbital command wheel with spring-deployed actions.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/LiquidTabBar.cs`
- NuGet package: `AwAUI.Arc.Special`
