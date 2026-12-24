---
title: "Ink fluid"
summary: "Multi-layer watercolor & ink diffusion surface reacting to pointer strokes."
---

<Demo name="InkFluid" />

## When to use

`InkFluid` — Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

- Use when you need multi-layer watercolor & ink diffusion surface reacting to pointer strokes.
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
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`InkFluid` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Pointer motion stirs soft ink tinted with the theme accent, which curls through vorticity confinement, shifts toward neutral foreground ink as it spreads, and dissipates gently; after 1.2s of pointer inactivity, a slow Lissajous ambient stir keeps the ink alive.
- Under reduced or off motion, a deterministic 140-step still frame is composed and cached.
- Zero DOM rebuilds occur during animation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.
- **Responsive**: Pointer motion stirs soft ink tinted with the theme accent, which curls through vorticity confinement, shifts toward neutral foreground ink as it spreads, and dissipates gently; after 1.2s of pointer inactivity, a slow Lissajous ambient stir keeps the ink alive.
- **Performance**: Under reduced or off motion, a deterministic 140-step still frame is composed and cached.

## API reference

Public properties and callbacks on `InkFluid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentInkColor` | `Color?` | `null` | Accent ink color; defaults to Accent. |
| `Force` | `double` | `0.5` | How hard the pointer stirs the fluid (0..1, default 0.5). |
| `Height` | `float?` | `null` | Optional fixed height in logical pixels. Leave null to size via MinHeight and content. |
| `InkColor` | `Color?` | `null` | Neutral ink color; defaults to Foreground. |
| `Intensity` | `double` | `0.5` | How dark the ink gets (0..1, default 0.5). |
| `IsAmbient` | `bool` | `true` | Whether a slow ambient stir keeps the ink moving after 1.2s without pointer motion (default true). |
| `IsInteractive` | `bool` | `true` | Whether pointer motion stirs the fluid (default true). |
| `Label` | `string` | `"Ink fluid"` | Accessible label for the ink fluid group (default `"Ink fluid"`). |
| `MaxWidth` | `float?` | `null` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | Minimum height in logical pixels (default 240, matching `InkFluidToken.FieldMinHeight`). |
| `Quality` | `InkFluidQuality` | `InkFluidQuality.Medium` | Simulation velocity & ink grid resolution preset (default Medium). |
| `Tint` | `double` | `0.8` | Share of fresh ink that takes the accent color (0..1, default 0.8); shifts to neutral as it spreads. |
| `Width` | `float?` | `null` | Optional fixed width in logical pixels. Leave null for responsive/container width. |
| `Child` | `Node?` | `null` | Optional single foreground child rendered when Children is empty. |
| `Content` | `Node?` | `null` | Alias for Child matching AwAUI `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | Optional foreground overlay children rendered above the ink fluid. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root container. |

## Supporting types

### `InkFluidQuality` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | 96 velocity cells and 192 ink cells on the short side. |
| `Medium` | `1` | 128 velocity cells and 256 ink cells on the short side. |
| `High` | `2` | 192 velocity cells and 384 ink cells on the short side. |

## Related

- [Cursor trail draw](/arc/cursor-trail-draw): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](/arc/gesture-onboarding): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](/arc/gravity-well): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/InkFluid.cs`
- NuGet package: `AwAUI.Arc.Special`
