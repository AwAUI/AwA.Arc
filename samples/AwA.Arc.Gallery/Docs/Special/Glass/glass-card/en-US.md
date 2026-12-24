---
title: "Glass card"
summary: "Refractive frosted-glass surface card blurring what lies behind it with a 1px directional specular rim, pointer sheen, and optional 3D perspective tilt."
---

<Demo name="GlassCard" />

## When to use

`GlassCard` renders a frosted-glass content container designed for compositions where the backdrop is part of the visual experience—such as photography, gradients, illustrations, or interactive maps. Using AwAUI's compositor backdrop blur (`DrawBackdrop`), the card blurs and neutrally tints whatever sits behind it so background shapes and colors remain legible without sacrificing text clarity. A 1px directional specular rim catches light brightest at the top-left and fades toward the bottom-right, while a spring-smoothed radial sheen tracks the pointer and optional `MaxTilt` leans the card in 3D perspective.

- **Hero photo overlays**: present weather, location summaries, or editorial callouts floating over rich photography or maps.
- **Floating panels on illustrated pages**: frame sign-in cards, plan pickers, or status notices over colorful gradients or ambient artwork.
- **Focal showcase objects**: give a featured pass, release card, or product highlight tactile depth with pointer-driven sheen and 3D tilt.

## When not to use

- **Plain solid backgrounds**: when there is no colorful or textured layer behind the card to blur, use [Card](/arc/card) for crisp contrast and lighter rendering.
- **Long-form reading or dense forms**: translucent backdrops reduce contrast on small text; keep copy concise and prominent or use an opaque [Card](/arc/card).
- **Large grids of cards**: real-time backdrop blur adds compositor work per surface; limit frosted glass to one or two focal panes per viewport.
- **Collectible foil cards**: if you want holographic glitter, foil gradients, and a two-sided flip, use [Holo card](/arc/holo-card).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<GlassCard Width="320" MaxTilt="6" BlurRadius="22">
  <Div Class="flex flex-col gap-2">
    <Text Class="text-lg font-semibold text-foreground">Evening swim</Text>
    <Text Class="text-sm text-foreground opacity-80">
      Low tide at 18:40. The north cove stays calm until dark.
    </Text>
  </Div>
</GlassCard>
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;

var card = new GlassCard
{
    Width = 320f,
    MaxTilt = 6.0,
    SheenIntensity = 1.0,
    BlurRadius = 22.0,
    Children =
    [
        new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                new Text("Evening swim") { Class = "text-lg font-semibold text-foreground" },
                new Text("Low tide at 18:40. Water at 19°C.") { Class = "text-sm text-foreground opacity-80" },
            ],
        },
    ],
};
```

### Anatomy and optical modes

- **Frosted mode (default)**: blurs whatever renders behind the card via `DrawingContext.DrawBackdrop` using `BlurRadius` (`22` px by default), layered with a translucent tint, top-down optical glaze, pointer sheen, and 1px directional rim (`IsFrosted == true`).
- **NoBackdrop mode (`NoBackdrop = true`)**: skips compositor blur and paints a higher-opacity translucent fallback tint so stripes, artwork, or text behind the card show through sharp.
- **ReduceTransparency mode (`ReduceTransparency = true`)**: renders an opaque raised surface with a plain 1px border, no blur, and no pointer sheen (`IsSolid == true`).
- **Fallback content**: when `Children`, `Child`, and `Content` are omitted, `GlassCard` displays `Eyebrow`, `Title`, and `Subtitle` at a default `340 px` width.

### Pointer sheen and external tilt

`MaxTilt` (default `0`, clamped `0..20°`) tilts the card toward the pointer in 3D perspective using `TiltDepth` (`1200` px) while preserving compositor backdrop blur on the projected silhouette. Setting `Tilt` (`Point(-1..1, -1..1)`) drives the sheen and perspective lean from external signals such as sliders, scroll offsets, or device orientation while the pointer is away.

### Best practices

- Keep card copy concise—a headline, one or two short lines, and one or two actions.
- Place glass cards over broad, soft background shapes; fine patterns or tiny text underneath blur into visual noise.
- Check readability in both Light (milky glass) and Dark (smoky glass) appearances, keeping body text at least `14 px` with regular-to-semibold weight.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Pointer sheen**: Tracks pointer entry/movement on a smooth spring (`220 ms` fade-in, `300 ms` fade-out) and brightens the specular edge nearest the cursor.
- **Perspective lean**: When `MaxTilt > 0` or `Tilt` is updated, 3D lean animates on a critically damped `0.45 s` spring (`TiltSpring`) with zero DOM rebuilds.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel` — **Full** runs continuous pointer sheen and 3D lean springs; **Reduced** and **Off** suppress spatial tilt and animated pointer sheen.

## Accessibility and keyboard

- `GlassCard` is a visual container rather than a focusable control; interactive children placed inside (`Button`, links, inputs) participate normally in keyboard `Tab` order.
- Forward an `aria-label` via `Rest` when the card serves as a named summary region, and toggle `ReduceTransparency = true` when high-contrast solid surfaces are preferred.

## API reference

Public properties on `GlassCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | Child nodes rendered inside the frosted glass card. |
| `Child` / `Content` | `Node?` | `null` | Single child node rendered when `Children` is empty (`Content` aliases `Child`). |
| `Eyebrow` | `string` | `"Optical Glass"` | Fallback eyebrow label rendered when no custom child content is supplied. |
| `Title` | `string` | `"Frosted Glass Card"` | Fallback title rendered when no custom child content is supplied. |
| `Subtitle` | `string` | `"Specular edge light and pointer-driven surface sheen."` | Fallback subtitle rendered when no custom child content is supplied. |
| `MaxTilt` | `double` | `0` | Maximum 3D lean toward the pointer in degrees (`0..20`; `0` keeps the card flat). |
| `SheenIntensity` | `double` | `1` | Strength of the pointer sheen and localized edge glow (`0..1`; `0` disables sheen). |
| `Tilt` | `Point` | `(0, 0)` | External light and lean vector (`-1..1` per axis) active when the pointer is outside the card. |
| `TiltDepth` | `double` | `1200` | Perspective eye distance in px (`TiltDepth`; larger values produce flatter perspective). |
| `BlurRadius` | `double` | `22` | Compositor backdrop blur radius in px. |
| `NoBackdrop` | `bool` | `false` | Disables backdrop blur and renders a higher-opacity translucent fallback tint. |
| `ReduceTransparency` | `bool` | `false` | Renders an opaque raised surface with plain 1px border, no blur, and no sheen. |
| `CornerRadius` | `double?` | `null` | Optional corner radius override in px; defaults to `RadiusPanel`. |
| `Width` | `float?` | `null` | Optional fixed width in px (defaults to `340 px` when using fallback text). |
| `Height` | `float?` | `null` | Optional fixed height in px; sizes to content when omitted. |
| `IsFrosted` | `bool` | `true` | Read-only state: `true` when both `NoBackdrop` and `ReduceTransparency` are `false`. |
| `IsSolid` | `bool` | `false` | Read-only state: `true` when `ReduceTransparency` is `true`. |
| `CurrentLean` | `Point` | `(0, 0)` | Read-only current 3D lean angles in degrees (`X` = rotateY, `Y` = rotateX). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Card](/arc/card): Lightweight opaque content card for standard surfaces.
- [Holo card](/arc/holo-card): Collectible 3D tilt card with holographic foil and back face flip.
- [Glass menu](/arc/glass-menu): Frosted-glass command menu with spring-gliding row highlight.
- [Glass segmented](/arc/glass-segmented): Frosted-glass segmented switcher with stretching liquid lens.
- [Glass tab bar](/arc/glass-tab-bar): Floating frosted-glass bottom navigation bar with draggable lens.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassCard.cs`
- NuGet package: `AwAUI.Arc.Special`
