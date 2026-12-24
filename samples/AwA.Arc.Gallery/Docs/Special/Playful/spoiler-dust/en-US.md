---
title: "Spoiler dust"
summary: "Particle-masked spoiler reveal clearing on click."
---

<Demo name="SpoilerDust" />

## When to use

`SpoilerDust` — Particle-masked spoiler reveal clearing on click.

- Use when you need particle-masked spoiler reveal clearing on click.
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

`SpoilerDust` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Zero DOM rebuilds occur during idle drift, pointer stirring, or reveal/hide transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-description`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Responsive**: While concealed, hundreds of fine motes drift and twinkle inside the rounded bounds and part around a mouse or pen pointer like sand.
- **Responsive**: Tapping launches a radial shockwave from the touch point that blows the dust outward past the unclipped bounds as the content uncovers; tapping again settles fresh dust back.
- **Responsive**: Zero DOM rebuilds occur during idle drift, pointer stirring, or reveal/hide transitions.

## API reference

Public properties and callbacks on `SpoilerDust`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Backwards-compatible idle drift toggle (`true` by default; `false` behaves like IsPaused). |
| `BlurRadius` | `double` | `10` | Blur radius in pixels applied to concealed Media content and peak unblur radius during Text reveals (default 10.0). |
| `CornerRadius` | `double?` | `null` | Optional corner radius override in pixels. Defaults to 6px in Text/Inline mode, RadiusControl in Media mode, and RadiusPanel in Card mode. |
| `Density` | `double` | `1` | Multiplies how many dust grains cover the spoiler (effective range 0.25 to 2.0, default 1.0). |
| `Hint` | `string?` | `null` | Optional quiet hint caption (for example `"Tap to reveal"`) drawn as a frosted pill over concealed dust. `null` by default for pure dust. |
| `IsPaused` | `bool` | `false` | Freezes idle drift and twinkle while concealed (`false` by default). Reveals, hides, and mouse/pen stirring still animate the dust. |
| `IsRevealed` | `bool?` | `null` | Whether the spoiler is now revealed (`true`) or concealed (`false`). |
| `IsToggleable` | `bool` | `true` | Whether clicking, tapping or pressing Enter/Space on a revealed spoiler hides it again (`true` by default). When `false`, user activation only reveals the spoiler and leaves revealed content interactive; calling Hide still conceals it programmatically. |
| `Label` | `string` | `"spoiler"` | Short description of what is hidden (for example `"gate PIN"` or `"finale ending"`), used as `"Reveal <Label>"` for the concealed accessible name and in polite live-region announcements. |
| `MaskTint` | `Color?` | `null` | Optional background tint (Text) or frosted veil fill (Media) override. |
| `Mode` | `SpoilerDustMode` | `SpoilerDustMode.Text` | How the spoiler conceals its content: Text (default) for inline or block words, or Media for photos and cards under a frosted veil. |
| `ParticleColor` | `Color?` | `null` | Optional base color for dust grains. Defaults to foreground (Text) or luminous white (Media). |
| `ParticleCount` | `int` | `0` | Optional backwards-compatible explicit grain count override. Leave at `0` (default) for automatic area-scaled grain counts (24..1,400 grains via Density). |
| `ParticleDepthColor` | `Color?` | `null` | Optional depth tone override for dust grains. |
| `ParticleSparkleColor` | `Color?` | `null` | Optional highlight sparkle tone override for dust grains. |
| `Speed` | `double` | `1` | Multiplies how fast the dust drifts and twinkles while concealed (0 freezes idle motion; default 1.0). |
| `Text` | `string` | `"The secret vault combination is 42-19-88, hidden behind the north portrait."` | Fallback spoiler text rendered when no Children, Child, or Content is supplied. |
| `Child` | `Node?` | `null` | Single child node concealed when Children is empty. |
| `Content` | `Node?` | `null` | Alias for Child matching AwAUI `ContentControl.Content`. |
| `ControllerRef` | `Action<SpoilerDust>?` | `null` | Optional callback receiving this live SpoilerDust controller instance on mount/update. |
| `OnRevealedChanged` | `Action<bool>?` | `null` | Invoked whenever the revealed state changes. |
| `OnRevealedStateChanged` | `Action<SpoilerDustRevealedChangedArgs>?` | `null` | Invoked whenever the revealed state changes, including the local wave origin. |
| `Children` | `NodeList?` | `null` | Arbitrary child nodes concealed beneath the shimmering dust. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root element. |
| `EffectiveIsRevealed` | `bool` | `not extracted` | Read-only effective is revealed state exposed by the component. |
| `GrainCount` | `int` | `not extracted` | Read-only grain count state exposed by the component. |
| `Phase` | `SpoilerDustPhase` | `not extracted` | Read-only phase state exposed by the component. |

## Supporting types

### `SpoilerDustMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | Fallback spoiler text rendered when no Children, Child, or Content is supplied. |
| `Media` | `1` | Conceals an image, card or rich block beneath a static blur, a frosted translucent veil and luminous drifting dust; tapping opens the veil as a soft-edged circle from the touch point and tapping again closes it back. |
| `Inline` | `2` | Backwards-compatible inline text spoiler mode (equivalent to Text). |
| `Card` | `3` | Backwards-compatible padded block card spoiler mode. |

### `SpoilerDustPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Concealed` | `0` | Content is concealed under drifting, twinkling dust. |
| `Revealing` | `1` | A radial shockwave is blowing the dust outward and uncovering the content. |
| `Revealed` | `2` | Content is fully uncovered and the simulation is idle. |
| `Hiding` | `3` | Fresh dust is settling back in from the tap point to re-conceal the content. |

### `SpoilerDustRevealedChangedArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsRevealed` | `bool` | `—` | Whether the spoiler is now revealed (`true`) or concealed (`false`). |
| `Origin` | `Point?` | `—` | The point in control-local logical pixels from which the reveal or hide wave expanded, or `null` when triggered from the center (keyboard activation or programmatic call without an origin). |

## Related

- [Orbit logos](/arc/orbit-logos): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](/arc/page-curl): Interactive corner-peeling page curl preview card.
- [Prize wheel](/arc/prize-wheel): Spinnable segmented reward wheel with pointer deceleration.
- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.

## Source

- `src/AwA.Arc.Special.Motion/Playful/SpoilerDust.cs`
- NuGet package: `AwAUI.Arc.Special`
