---
title: "Glass tab bar"
summary: "Floating frosted-glass navigation tab bar with spring-sliding glass lens."
---

<Demo name="GlassTabBar" />

## When to use

`GlassTabBar` — Floating frosted-glass navigation tab bar with spring-sliding glass lens.

- Use when you need floating frosted-glass navigation tab bar with spring-sliding glass lens.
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

`GlassTabBar` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Floating frosted-glass navigation tab bar with spring-sliding glass lens.
- A floating bottom tab bar of frosted glass for an app shell: a pill that hovers over scrolling or ambient content, blurring what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer-tracked sheen.
- The selected tab sits inside a lifted refractive glass lens capsule whose leading and trailing edges spring independently so it stretches toward its destination and draws itself together as it lands; pressing and dragging the selected tab lifts and scrubs the lens across tabs with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `tab`.
- **ARIA attributes**: `aria-disabled`, `aria-label`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: A floating bottom tab bar of frosted glass for an app shell: a pill that hovers over scrolling or ambient content, blurring what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer-tracked sheen.

## API reference

Public properties and callbacks on `GlassTabBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BlurRadius` | `double` | `22` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `DefaultSelectedIndex` | `int` | `0` | Initial selected tab index for uncontrolled usage (default 0). |
| `IsDisabled` | `bool` | `false` | When true, this tab cannot be selected by pointer, drag scrubbing, or keyboard navigation. |
| `IsRightToLeft` | `bool` | `false` | When true, right-to-left keyboard navigation flips `ArrowLeft` and `ArrowRight`. |
| `Label` | `string` | `"Floating tab bar"` | Accessible name of the tab bar (`aria-label`). |
| `LensSwell` | `double` | `3` | How far the selection lens swells on every side while pressed or dragged, in px (default 3). |
| `NoBackdrop` | `bool` | `false` | When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so whatever lies behind the bar shows through sharp. |
| `ReduceTransparency` | `bool` | `false` | When true, renders opaque surfaces with plain 1px borders, no blur, and no sheen (matching the ArcDesign `ReduceTransparency` accessibility token). |
| `SelectedIndex` | `int?` | `null` | Controlled selected tab index. When null, selection is managed internally starting at DefaultSelectedIndex. |
| `SheenIntensity` | `double` | `1` | Strength of the pointer sheen and localized rim glow (0..1); 0 leaves the glass still. |
| `ShowLabels` | `bool` | `true` | Whether each tab shows its label under the icon (true, the default). False shows icons only in a lower compact bar (44px tab height vs 52px); labels remain the tabs' accessible names. |
| `Tabs` | `IReadOnlyList<GlassTab>?` | `null` | Tabs rendered inside the floating bar. Defaults to 4 canonical navigation destinations. |
| `OnSelect` | `Action<int, GlassTab>?` | `null` | Invoked when a tab is selected by tap, drag-scrub release, or keyboard navigation. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentLensLift` | `double` | `not extracted` | Read-only current lens lift state exposed by the component. |
| `CurrentLensOpacity` | `double` | `not extracted` | Read-only current lens opacity state exposed by the component. |
| `CurrentLensRect` | `Rect` | `not extracted` | Read-only current lens rect state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | Read-only is dragging state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | Read-only is frosted state exposed by the component. |
| `IsLensMoving` | `bool` | `not extracted` | Read-only is lens moving state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | Read-only is solid state exposed by the component. |
| `TargetLensRect` | `Rect` | `not extracted` | Read-only target lens rect state exposed by the component. |
| `UnderLensIndex` | `int` | `not extracted` | Read-only under lens index state exposed by the component. |

## Supporting types

### `GlassTab` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible name of the tab bar (`aria-label`). |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsDisabled` | `bool` | `—` | When true, this tab cannot be selected by pointer, drag scrubbing, or keyboard navigation. |

## Related

- [Glass card](/arc/glass-card): Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- [Glass menu](/arc/glass-menu): Translucent floating glass menu with crisp active rows and optical refraction.
- [Glass segmented](/arc/glass-segmented): Glassmorphic segmented switcher with frosted refractive sliding thumb.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassTabBar.cs`
- NuGet package: `AwAUI.Arc.Special`
