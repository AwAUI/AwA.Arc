---
title: "Glass segmented"
summary: "Glassmorphic segmented switcher with frosted refractive sliding thumb."
---

<Demo name="GlassSegmented" />

## When to use

`GlassSegmented` — Glassmorphic segmented switcher with frosted refractive sliding thumb.

- Use when you need glassmorphic segmented switcher with frosted refractive sliding thumb.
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

`GlassSegmented` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-radius-pill`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Glassmorphic segmented switcher with frosted refractive sliding thumb.
- A segmented control on frosted glass: a row of options on a translucent pill track that blurs what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer sheen.
- The selection is a brighter glass lens whose leading and trailing edges spring independently (LeadSpring and TrailSpring) so it stretches toward its new segment and draws together as it lands.
- Supports Arrows/Home/End (wrapping, skipping disabled segments, roving TabIndex), NoBackdrop, ReduceTransparency, and Reduced/Off motion with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Pressing the selected segment swells the lens; dragging scrubs smoothly across variable-width segments and selects the nearest option on release.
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

- **Responsive**: A segmented control on frosted glass: a row of options on a translucent pill track that blurs what lies behind it (DrawBackdrop) with a 1px directional specular rim and pointer sheen.

## API reference

Public properties and callbacks on `GlassSegmented`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BlurRadius` | `double` | `22` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `DefaultSelectedIndex` | `int` | `0` | Initial selected segment index when uncontrolled and SelectedIndex is null (default 0). |
| `Disabled` | `bool` | `false` | Disables the entire segmented control (renders at 0.5 opacity and blocks interaction). |
| `Label` | `string` | `"Glass segmented control"` | Accessible label for the segmented tab list. |
| `LensSwell` | `double` | `2` | How far the selection lens swells on every side while pressed or dragged, in px (default 2). |
| `NoBackdrop` | `bool` | `false` | When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so whatever lies behind the track shows through sharp. |
| `ReduceTransparency` | `bool` | `false` | When true, renders an opaque track (`SurfaceRaised` + `Border`) and opaque lens (`Surface` + `BorderStrong`) with no blur and no sheen. |
| `SelectedIndex` | `int?` | `null` | Controlled or initial selected segment index. Animates smoothly when updated externally. |
| `SheenIntensity` | `double` | `1` | Pointer sheen and localized rim glow intensity (0..1; default 1). |
| `Items` | `IReadOnlyList<string>?` | `null` | Convenience string items list (mirrors `ItemsSource`); used when Segments is not provided. |
| `Segments` | `IReadOnlyList<GlassSegment>?` | `null` | Explicit segment definitions (label, optional icon, enabled state). |
| `OnSelect` | `Action<int, GlassSegment>?` | `null` | Invoked when a usable segment is selected by click, drag release, or keyboard navigation. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root track element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSelectedIndex` | `int` | `not extracted` | Read-only active selected index state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | Read-only is dragging state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | Read-only is frosted state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | Read-only is solid state exposed by the component. |
| `UnderLensIndex` | `int` | `not extracted` | Read-only under lens index state exposed by the component. |

## Supporting types

### `GlassSegment` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Accessible label for the segmented tab list. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Glass card](/arc/glass-card): Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- [Glass menu](/arc/glass-menu): Translucent floating glass menu with crisp active rows and optical refraction.
- [Glass tab bar](/arc/glass-tab-bar): Floating frosted-glass navigation tab bar with spring-sliding glass lens.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassSegmented.cs`
- NuGet package: `AwAUI.Arc.Special`
