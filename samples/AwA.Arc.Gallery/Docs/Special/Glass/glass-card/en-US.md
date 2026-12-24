---
title: "Glass card"
summary: "Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen."
---

<Demo name="GlassCard" />

## When to use

`GlassCard` — Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.

- Use when you need refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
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

`GlassCard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A card of frosted glass: arbitrary child content sits on a real blurred, neutrally tinted copy of what lies behind the card (DrawBackdrop), framed by a 1px directional edge light that is bright along the top left and fades to a faint shade at the bottom right.
- A spring-smoothed radial sheen follows the pointer and brightens the edge near it; with MaxTilt the card also leans toward the pointer in 3D perspective while preserving real backdrop blur.
- Zero DOM rebuilds occur during pointer tracking, sheen springing, or 3D perspective tilt animation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.
- **Responsive**: A spring-smoothed radial sheen follows the pointer and brightens the edge near it; with MaxTilt the card also leans toward the pointer in 3D perspective while preserving real backdrop blur.
- **Responsive**: Tilt drives the same light and lean from an external signal (such as device orientation or sliders) while the pointer is elsewhere.
- **Responsive**: Zero DOM rebuilds occur during pointer tracking, sheen springing, or 3D perspective tilt animation.

## API reference

Public properties and callbacks on `GlassCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BlurRadius` | `double` | `22` | Backdrop blur radius in px (default 22, matching `GlassPaneToken.BlurRadius`). |
| `CornerRadius` | `double?` | `null` | Optional corner radius override in px; defaults to RadiusPanel. |
| `Eyebrow` | `string` | `"Optical Glass"` | Fallback eyebrow text rendered when no Children, Child, or Content is provided. |
| `Height` | `float?` | `null` | Optional fixed height in px. When omitted, sizes automatically to fit its content. |
| `MaxTilt` | `double` | `0` | Largest lean toward the pointer in degrees (0..20); 0 (the default) keeps the card flat and only moves the light. |
| `NoBackdrop` | `bool` | `false` | When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so whatever lies behind the card shows through sharp (matching `NoBackdrop` mode). |
| `ReduceTransparency` | `bool` | `false` | When true, renders an opaque raised surface with a plain 1px border, no blur, and no sheen (matching the ArcDesign `ReduceTransparency` accessibility token). |
| `SheenIntensity` | `double` | `1` | Strength of the pointer sheen and localized edge glow (0..1); 0 leaves the glass still. |
| `Subtitle` | `string` | `"Specular edge light and pointer-driven surface sheen."` | Fallback subtitle text rendered when no custom content is provided. |
| `Tilt` | `Point` | `Point` | External light & lean direction while the pointer is not over the card (-1..1 on each axis; (0, 0) is at rest). |
| `TiltDepth` | `double` | `1200` | Distance of the viewer from the card for perspective tilt, in px (default 1200; larger is flatter). |
| `Title` | `string` | `"Frosted Glass Card"` | Fallback title text rendered when no custom content is provided. |
| `Width` | `float?` | `null` | Optional fixed width in px. When omitted with default content, defaults to 340px. |
| `Child` | `Node?` | `null` | Single child node rendered inside the card when Children is empty. |
| `Content` | `Node?` | `null` | Alias for Child matching AwAUI `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | Arbitrary child nodes rendered inside the frosted glass card. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentLean` | `Point` | `not extracted` | Read-only current lean state exposed by the component. |
| `IsFrosted` | `bool` | `not extracted` | Read-only is frosted state exposed by the component. |
| `IsSolid` | `bool` | `not extracted` | Read-only is solid state exposed by the component. |

## Related

- [Glass menu](/arc/glass-menu): Translucent floating glass menu with crisp active rows and optical refraction.
- [Glass segmented](/arc/glass-segmented): Glassmorphic segmented switcher with frosted refractive sliding thumb.
- [Glass tab bar](/arc/glass-tab-bar): Floating frosted-glass navigation tab bar with spring-sliding glass lens.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassCard.cs`
- NuGet package: `AwAUI.Arc.Special`
