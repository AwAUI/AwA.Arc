---
title: "Skeleton morph"
summary: "Shimmer skeleton smoothly crossfading into loaded content."
---

<Demo name="SkeletonMorph" />

## When to use

`SkeletonMorph` — Shimmer skeleton smoothly crossfading into loaded content.

- Use when you need shimmer skeleton smoothly crossfading into loaded content.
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

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A loading region whose MorphBlock skeletons breathe together in phase and morph into real content, block by block in reading order, instead of abruptly swapping.
- While loading, blocks occupy exact size-matched skeletons and the region reports itself busy; when loading ends, blocks resolve Stagger apart (40 ms default), each stretching on Smooth from its skeleton box to the content's measured box while the content sharpens out of a 4 px blur.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- The enclosing shell eases its height smoothly on Smooth and clips only while moving, so card borders never jump and focus rings stay whole at rest.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-busy`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SkeletonMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Card` | `bool` | `false` | Applies official Arc `card` chrome (Surface background, 1 px Border, RadiusPanel 26 px, 20 px padding). |
| `DefaultLoading` | `bool` | `true` | Initial loading state when IsLoading is `null` (true by default). |
| `IsLoading` | `bool?` | `null` | Controlled loading flag. When `null`, the region manages its own state starting from DefaultLoading (and displays the built-in toggle bar when ShowToggle is true). |
| `LoadingLabel` | `string` | `"Loading"` | Status text announced to assistive technologies while loading ("Loading" by default). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for this region (falls back to ArcThemeManager). |
| `PulseMinOpacity` | `double` | `0.55` | Low point of the synchronized breathing pulse (0.55 by default; top is 1.0). |
| `ShowToggle` | `bool` | `true` | Shows the built-in toggle header when uncontrolled (IsLoading is `null`). |
| `Stagger` | `TimeSpan?` | `null` | Time between blocks as they resolve in reading order. When `null`, falls back to StaggerMs (40 ms by default; zero resolves all blocks together). |
| `StaggerMs` | `int` | `40` | Stagger interval in milliseconds when Stagger is `null` (40 ms default). |
| `Content` | `Node?` | `null` | Single child content node (typically containing MorphBlock descendants). |
| `OnLoadingChanged` | `Action<bool>?` | `null` | Raised when uncontrolled loading toggles via the built-in button or SetLoading. |
| `OnReady` | `Action<SkeletonMorph>?` | `null` | Optional callback fired on mount with this region instance. |
| `OnResolved` | `Action?` | `null` | Raised when every block has finished resolving after loading ended (or immediately if none animated). |
| `Children` | `NodeList?` | `null` | Optional child node list (alternative to Content). |
| `Class` | `string?` | `null` | Additional CSS/Tailwind classes on the root region (passing `card` also enables card chrome). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS styles on the root region. |
| `IsResolving` | `bool` | `not extracted` | Read-only is resolving state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/SkeletonMorph.cs`
- NuGet package: `AwAUI.Arc.Special`
