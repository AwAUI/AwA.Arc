---
title: "Dot grid"
summary: "Spring-animated dot matrix with radial lens glow and click shockwave ripples."
---

<Demo name="DotGrid" />

## When to use

`DotGrid` — Spring-animated dot matrix with radial lens glow and click shockwave ripples.

- Use when you need spring-animated dot matrix with radial lens glow and click shockwave ripples.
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

`DotGrid` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- A field of dots that bulge away from the pointer like a lens on underdamped springs and radiate Gaussian circular ripple shockwaves on every click or tap.
- Under reduced motion dots never move (the lens only lights dots near the pointer and clicks never ripple); with motion off the field stays still.
- Zero DOM rebuilds occur during animation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A field of dots that bulge away from the pointer like a lens on underdamped springs and radiate Gaussian circular ripple shockwaves on every click or tap.
- **Responsive**: Content placed inside sits on top and stays interactive while the field listens to pointer events across the entire control.
- **Responsive**: Under reduced motion dots never move (the lens only lights dots near the pointer and clicks never ripple); with motion off the field stays still.

## API reference

Public properties and callbacks on `DotGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveDotColor` | `Color?` | `null` | Lit dot color under the pointer lens and ripple crests; defaults to Accent. |
| `DotColor` | `Color?` | `null` | Resting dot color; defaults to BorderStrong. |
| `DotSize` | `double` | `1.4` | Resting dot radius in logical pixels (default 1.4). |
| `Gap` | `double` | `22` | Spacing between dot centres in logical pixels; lower is denser. Clamped to at least 6 (default 22). |
| `Height` | `float?` | `null` | Optional fixed height in logical pixels. Leave null to size via MinHeight and content. |
| `IsFadeEnabled` | `bool` | `true` | Whether the dot field fades smoothly toward its edges via an elliptical falloff (default true). |
| `IsRippleEnabled` | `bool` | `true` | Whether clicks and taps send a 620 px/s ripple wave through the field (default true). |
| `Label` | `string?` | `null` | Optional accessible name for the dot field container. When null or whitespace, the field acts as pure decoration while foreground content keeps its own semantics. |
| `MaxWidth` | `float?` | `null` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | Minimum height in logical pixels (default 240, matching `DotGridToken.FieldMinHeight`). |
| `Radius` | `double` | `150` | Radius of the pointer lens in logical pixels (default 150). |
| `Strength` | `double` | `16` | Maximum radial push of the pointer lens at one-third of Radius, in logical pixels (default 16). |
| `Width` | `float?` | `null` | Optional fixed width in logical pixels. Leave null for responsive/container width. |
| `Child` | `Node?` | `null` | Optional single foreground child rendered when Children is empty. |
| `Content` | `Node?` | `null` | Alias for Child matching AwAUI `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | Optional foreground overlay children seated above the dot field. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root container. |

## Related

- [Cursor trail draw](/arc/cursor-trail-draw): Freehand fading ink & laser trail canvas following pointer gestures.
- [Gesture onboarding](/arc/gesture-onboarding): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](/arc/gravity-well): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](/arc/ink-fluid): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/DotGrid.cs`
- NuGet package: `AwAUI.Arc.Special`
