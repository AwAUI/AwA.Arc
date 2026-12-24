---
title: "Glass menu"
summary: "Translucent floating glass menu with crisp active rows and optical refraction."
---

<Demo name="GlassMenu" />

## When to use

`GlassMenu` — Translucent floating glass menu with crisp active rows and optical refraction.

- Use when you need translucent floating glass menu with crisp active rows and optical refraction.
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

`GlassMenu` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ButtonVariant`**: `Primary`, `Secondary`, `Ghost`, `Danger`, `Text`

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-md`, `--arc-control-md`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A command menu on frosted glass: commands sit on a translucent surface that blurs and tints what lies behind it (DrawBackdrop), framed by a directional 1px specular edge light and pointer-tracked surface sheen.
- One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row.
- Supports inline and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), NoBackdrop, and ReduceTransparency — with zero DOM rebuilds during hover, spring glide, or sheen motion.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row.
- Supports inline and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), NoBackdrop, and ReduceTransparency — with zero DOM rebuilds during hover, spring glide, or sheen motion.
- **Semantic roles**: `menu`, `menuitem`, `presentation`, `separator`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: A command menu on frosted glass: commands sit on a translucent surface that blurs and tints what lies behind it (DrawBackdrop), framed by a directional 1px specular edge light and pointer-tracked surface sheen.
- **Responsive**: One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row.
- **Responsive**: Supports inline and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), NoBackdrop, and ReduceTransparency — with zero DOM rebuilds during hover, spring glide, or sheen motion.

## API reference

Public properties and callbacks on `GlassMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnchorGap` | `double` | `8` | Gap in px between trigger button and floating popup menu (default 8). |
| `BlurRadius` | `double` | `22` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `CornerRadius` | `double?` | `null` | Optional outer corner radius override in px; defaults to 20px (`RadiusStep20`) scaled by theme. |
| `DefaultHighlightedIndex` | `int?` | `null` | Optional initial highlighted row index (null by default, matching Arc inline menus). |
| `DefaultOpen` | `bool` | `false` | Initial uncontrolled open state when IsInline is false (default false). |
| `IsInline` | `bool` | `true` | True to render inline on the page; false to render an anchor trigger button with a floating popup menu. |
| `IsOpen` | `bool?` | `null` | Controlled open state when IsInline is false. |
| `LightDismiss` | `bool` | `true` | Enables clicking outside an open popup menu to dismiss it (default true). |
| `MinWidth` | `float` | `220` | Minimum width of the menu surface in px (default 220). |
| `NoBackdrop` | `bool` | `false` | Disables compositor backdrop blur and paints the higher-opacity translucent fallback tint. |
| `Placement` | `GlassMenuPlacement` | `GlassMenuPlacement.BottomStart` | Where the popup opens relative to its trigger anchor. |
| `ReduceTransparency` | `bool` | `false` | Renders an opaque raised surface with a plain 1px border, solid highlight, no blur, and no glow/sheen. |
| `SheenIntensity` | `double` | `1` | Strength of the pointer sheen and localized edge glow (0..1; 0 turns both off). |
| `ShowShortcutKeycaps` | `bool` | `true` | Renders subtle translucent keycap badges for shortcut hints (default true). |
| `TriggerLabel` | `string` | `"Actions"` | Label shown on the trigger button when IsInline is false. |
| `TriggerVariant` | `ButtonVariant` | `ButtonVariant.Secondary` | Visual variant of the popup trigger button (default Secondary). |
| `Width` | `float?` | `null` | Optional fixed width of the menu surface in px. |
| `Items` | `IReadOnlyList<GlassMenuItem>?` | `null` | Command rows, section headers, and separators rendered by the menu. |
| `ItemsSource` | `IEnumerable<string>?` | `null` | Optional string data items (converted to command rows when Items is not supplied). |
| `OnItemInvoked` | `Action<GlassMenuItem>?` | `null` | Raised when a command row is invoked via click, tap, Enter, or Space. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Raised when the popup menu opens or closes. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `HighlightedIndex` | `int` | `not extracted` | Read-only highlighted index state exposed by the component. |
| `HighlightedItem` | `GlassMenuItem?` | `not extracted` | Read-only highlighted item state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | Read-only is frosted state exposed by the component. |
| `IsMenuOpen` | `bool` | `not extracted` | Read-only is menu open state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | Read-only is solid state exposed by the component. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` |  |
| `Secondary` | `1` |  |
| `Ghost` | `2` |  |
| `Danger` | `3` |  |
| `Text` | `4` |  |

### `GlassMenuItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsDestructive` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsHeader` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Data` | `object?` | `—` | Structured data supplied by the consuming application. |
| `OnClick` | `Action?` | `—` | Callback invoked when the item is activated. |

### `GlassMenuPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `BottomStart` | `0` |  |
| `BottomCenter` | `1` |  |
| `BottomEnd` | `2` |  |
| `TopStart` | `3` |  |
| `TopCenter` | `4` |  |
| `TopEnd` | `5` |  |

## Related

- [Glass card](/arc/glass-card): Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- [Glass segmented](/arc/glass-segmented): Glassmorphic segmented switcher with frosted refractive sliding thumb.
- [Glass tab bar](/arc/glass-tab-bar): Floating frosted-glass navigation tab bar with spring-sliding glass lens.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassMenu.cs`
- NuGet package: `AwAUI.Arc.Special`
