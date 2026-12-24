---
title: "Spoiler dust"
summary: "Particle-masked spoiler reveal that conceals text or media under drifting, pointer-parting motes and clears in a radial shockwave on click."
---

<Demo name="SpoilerDust" />

## When to use

`SpoilerDust` wraps any inline phrase, paragraph, image, or card under hundreds of fine drifting, twinkling dust motes. Moving a mouse or pen across the dust parts nearby grains like sand; clicking or tapping sends a radial shockwave from the touch point that scatters the dust outward past the bounds as the hidden content uncovers. Tapping again settles fresh dust back across the surface. Content keeps its exact layout box in both concealed and revealed states, so revealing never causes surrounding text or cards to reflow.

- **Chat messages, forums, and reviews**: conceal plot spoilers, quiz answers, or punchlines until the reader opts in.
- **Shoulder-surfing protection**: shield door codes, one-time tokens, invite links, or account digits until tapped.
- **Media spoilers (`SpoilerDustMode.Media`)**: obscure photos, previews, or cards beneath a static blur, frosted veil, and luminous dust with an optional `Hint` pill.

## When not to use

- **Real access control or authorization**: `SpoilerDust` is a visual curtain only—never ship unauthorized secrets to the client.
- **Collapsible multi-section documentation**: when hidden sections should reclaim vertical layout space, use [Accordion](/arc/accordion).
- **Masked credential entry**: when users are typing passwords or passphrases into a form, use [Password field](/arc/password-field).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special
@using AwAUI.UI

<SpoilerDust Label="door code" Mode="SpoilerDustMode.Text">
    <Text>4829#</Text>
</SpoilerDust>

<SpoilerDust Mode="SpoilerDustMode.Media"
             Label="episode still"
             Hint="Tap to reveal"
             BlurRadius="12">
    <Div Class="flex h-40 w-72 items-center justify-center rounded-panel bg-surface-raised">
        <Text>Finale preview</Text>
    </Div>
</SpoilerDust>
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var spoiler = new SpoilerDust
{
    Label = "door code",
    Mode = SpoilerDustMode.Inline,
    IsToggleable = false,
    Child = new Text("4829#") { Class = "font-mono font-semibold" },
    OnRevealedStateChanged = args =>
    {
        log.Add($"Revealed={args.IsRevealed}, Origin={args.Origin}");
    },
};
```

### Modes, tuning, and interactive children

- **`SpoilerDustMode` variants**: `Text` (default) conceals words behind tinted dust and unblurs radially on reveal; `Media` pairs static blur with a translucent frosted veil and circular aperture; `Inline` fits inline text spans; `Card` adds padded card framing.
- **Tuning dust**: `Density` (`0.25..2.0`, default `1.0`) scales the area-capped grain count (`24..1,400` grains, or override explicitly with `ParticleCount`). `Speed` (`>= 0`) and `IsPaused` / `AutoPlay` control idle drift while keeping reveals and pointer stirring active. Override colors via `ParticleColor`, `ParticleSparkleColor`, `ParticleDepthColor`, and `MaskTint`.
- **Interactive revealed content**: set `IsToggleable = false` when revealed content contains links, copy buttons, or selectable text so subsequent clicks do not re-conceal it (`Hide()` still works programmatically). Use `ControllerRef` to hold a handle for `Reveal(origin)`, `Hide(origin)`, and `Toggle(origin)`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Zero-allocation particle field**: dust motes live in a preallocated array painted on `DrawingSurface` with zero per-frame DOM rebuilds; the animation loop stops automatically once revealed, paused without active stir, or offscreen.
- **Pointer stirring & shockwave**: mouse and pen pointers part nearby dust with velocity coupling and spring return; touch drags pass through cleanly to scroll enclosing containers, while taps within `8px` launch the radial shockwave.
- **Motion levels**: honors `ArcThemeManager.MotionLevel`. **Full** plays idle drift, pointer parting, and radial wave reveals; **Reduced** and **Off** keep dust grains static and snap reveal/hide transitions immediately.

## Accessibility and keyboard

- Exposes `role="button"` with `aria-pressed` and `aria-label` set to `"Reveal <Label>"` while concealed (never place the secret itself in `Label`).
- While concealed, inner content is hidden from pointer hit-testing and screen readers (`aria-hidden` on the dust overlay and concealed subtree handling); toggling updates a polite `aria-live="polite"` status region and exposes `Hint` via `aria-description`.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to the spoiler container (and into revealed interactive children once uncovered). |
| `Enter` / `Space` | Reveals the spoiler from its center, or hides it again when `IsToggleable` is `true`. |

## API reference

Public properties and callbacks on `SpoilerDust`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Idle drift toggle (`false` behaves like `IsPaused`). |
| `BlurRadius` | `double` | `10` | Blur radius in pixels for concealed `Media` content and peak unblur radius during `Text` reveals. |
| `CornerRadius` | `double?` | `null` | Optional corner radius override in pixels (defaults to `6px` in `Text`/`Inline` mode, `RadiusControl` in `Media`/`Card` mode). |
| `Density` | `double` | `1` | Multiplies grain density across the surface (effective range `0.25..2.0`). |
| `Hint` | `string?` | `null` | Optional frosted pill caption drawn over concealed dust (e.g. `"Tap to reveal"`). |
| `IsPaused` | `bool` | `false` | Freezes idle drift and twinkle while concealed while still animating reveals, hides, and pointer stirring. |
| `IsRevealed` | `bool?` | `null` | Controlled revealed state (`null` uses uncontrolled toggle state). |
| `IsToggleable` | `bool` | `true` | Whether clicking or pressing `Enter`/`Space` on a revealed spoiler conceals it again. |
| `Label` | `string` | `"spoiler"` | Short description of hidden content used in `"Reveal <Label>"` and live announcements. |
| `MaskTint` | `Color?` | `null` | Optional background tint (`Text`) or frosted veil fill (`Media`) override. |
| `Mode` | `SpoilerDustMode` | `SpoilerDustMode.Text` | Concealment mode (`Text`, `Media`, `Inline`, or `Card`). |
| `ParticleColor` | `Color?` | `null` | Optional base color for dust grains. |
| `ParticleCount` | `int` | `0` | Optional explicit grain count (`0` uses automatic area-scaled counts from `24` to `1,400`). |
| `ParticleDepthColor` | `Color?` | `null` | Optional depth tone override for background dust grains. |
| `ParticleSparkleColor` | `Color?` | `null` | Optional highlight sparkle tone override for dust grains. |
| `Speed` | `double` | `1` | Multiplies idle drift and twinkle speed (`0` freezes idle motion). |
| `Text` | `string` | `"The secret vault combination..."` | Fallback spoiler text rendered when no `Children`, `Child`, or `Content` is supplied. |
| `Child` | `Node?` | `null` | Single child node concealed when `Children` is empty. |
| `Content` | `Node?` | `null` | Alias for `Child`. |
| `ControllerRef` | `Action<SpoilerDust>?` | `null` | Callback receiving the live `SpoilerDust` instance for imperative `Reveal`/`Hide`/`Toggle` calls. |
| `OnRevealedChanged` | `Action<bool>?` | `null` | Invoked whenever the revealed state changes. |
| `OnRevealedStateChanged` | `Action<SpoilerDustRevealedChangedArgs>?` | `null` | Invoked when the revealed state changes, including the local `Origin` point. |
| `Children` | `NodeList?` | `null` | Arbitrary child nodes concealed beneath the shimmering dust. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root element. |
| `EffectiveIsRevealed` | `bool` | `false` | Read-only active revealed state (controlled `IsRevealed` or internal state). |
| `GrainCount` | `int` | `0` | Read-only active number of dust grains simulated for the current bounds. |
| `Phase` | `SpoilerDustPhase` | `Concealed` | Read-only particle simulation lifecycle phase. |

Public methods: `Reveal(Point? origin = null)`, `Hide(Point? origin = null)`, `Toggle(Point? origin = null)`.

## Supporting types

### `SpoilerDustMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | Conceals inline or block words behind tinted drifting dust and unblurs radially on reveal. |
| `Media` | `1` | Conceals images or cards beneath a static blur, frosted veil, and luminous dust opening as a circular aperture. |
| `Inline` | `2` | Inline text spoiler mode without block padding. |
| `Card` | `3` | Padded block card spoiler mode. |

### `SpoilerDustPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Concealed` | `0` | Content is concealed under drifting, twinkling dust. |
| `Revealing` | `1` | A radial shockwave is blowing dust outward and uncovering content. |
| `Revealed` | `2` | Content is fully uncovered and the simulation loop is idle. |
| `Hiding` | `3` | Fresh dust is settling back in from the tap origin to re-conceal content. |

### `SpoilerDustRevealedChangedArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsRevealed` | `bool` | `—` | Whether the spoiler is now revealed (`true`) or concealed (`false`). |
| `Origin` | `Point?` | `—` | Control-local point from which the wave expanded, or `null` when triggered from the center via keyboard or code. |

## Related

- [Sand text](/arc/sand-text): Interactive display headline composed of falling, pointer-scattering sand grains.
- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with fold-back paper backing.
- [Accordion](/arc/accordion): Collapsible content sections when hidden blocks should reclaim vertical space.
- [Password field](/arc/password-field): Masked input primitive for user-entered secrets and passphrases.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.

## Source

- `src/AwA.Arc.Special.Motion/Playful/SpoilerDust.cs`
- NuGet package: `AwAUI.Arc.Special`
