---
title: "Sand text"
summary: "Particle-dispersing kinetic sand typography canvas."
---

<Demo name="SandText" />

## When to use

`SandText` — Particle-dispersing kinetic sand typography canvas.

- Use when you need particle-dispersing kinetic sand typography canvas.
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

`SandText` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Grains pour in from above and fill each letter from the bottom up; sweeping the pointer digs through the letters and flings grains that fly with pointer velocity and tumble into 45° dunes; once nobody digs for ~0.68 s the letters automatically heal by pouring back in while spilled sand fades away.
- Under reduced motion the letters are always formed immediately, word and dissolve changes apply at once, and pointer digging is disabled.
- All animation frames render into a single reused premultiplied Bitmap blitted via InvalidatePaint with zero DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `heading`, `text`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-level`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Grains pour in from above and fill each letter from the bottom up; sweeping the pointer digs through the letters and flings grains that fly with pointer velocity and tumble into 45° dunes; once nobody digs for ~0.68 s the letters automatically heal by pouring back in while spilled sand fades away.
- **Responsive**: Under reduced motion the letters are always formed immediately, word and dissolve changes apply at once, and pointer digging is disabled.
- **Performance**: All animation frames render into a single reused premultiplied Bitmap blitted via InvalidatePaint with zero DOM rebuilds.

## API reference

Public properties and callbacks on `SandText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DigRadius` | `double` | `14` | How far around the pointer the sand is dug away, in logical px (14 by default). |
| `Distance` | `double` | `110` | Retained for backwards compatibility; thrown grains fly with pointer velocity. |
| `Drift` | `SandTextDrift` | `SandTextDrift.Right` | Retained for backwards compatibility; sand now falls under gravity. |
| `Duration` | `TimeSpan` | `TimeSpan` | Retained for backwards compatibility; pour and fall follow fixed 60 Hz physics. |
| `FontFamily` | `string?` | `null` | Optional font family list (comma-separated) for glyph shaping; null uses the active text engine default. |
| `FontSize` | `double` | `52` | Base letter size in logical px when FontSizeRatio is 0 (52 by default). |
| `FontSizeRatio` | `double` | `0` | The letters' size as a share of the control's width (for example `0.18`); `0` (default) uses FontSize. |
| `FontStyle` | `FontStyle` | `FontStyle.Normal` | Font style for glyph shaping (Normal by default). |
| `FontWeight` | `FontWeight` | `FontWeight` | Font weight for glyph shaping (Medium by default, matching official Arc). |
| `Foreground` | `Color?` | `null` | Optional single grain color used when Palette is null or empty (defaults to Arc `Accent`). |
| `GrainSize` | `double` | `2` | The side of one sand grain in logical px (2 by default). |
| `HeadingLevel` | `int` | `2` | Heading level reported to assistive technology (2 by default, like an `h2`); 0 reports plain text. |
| `IsDigEnabled` | `bool` | `true` | Whether the pointer (mouse, pen, or dragging finger) digs through the letters (`true` by default). |
| `IsDissolved` | `bool?` | `null` | Whether the letters are let go (`true`): every grain turns loose, falls, and disappears. Setting it back to `false` pours the letters in again. Leave `null` for uncontrolled mode driven by Dissolve, Gather, and Toggle. |
| `MaxGrains` | `int` | `4000` | Retained for backwards compatibility; there is one grain per grid cell of GrainSize. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to active ArcThemeManager motion level). |
| `Text` | `string` | `"Mirage"` | The text the letters form. Keep it to one short line; changing it drops the old letters and pours the new. |
| `Trigger` | `SandTextTrigger?` | `null` | Retained for backwards compatibility with earlier versions; setting None disables digging. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | Grain colors: each grain picks one and lightens or darkens it in five steps (`±18, ±36`). Null or empty uses Foreground (or the active Arc theme `Accent` color by default). At most 51 colors are used. |
| `OnDissolved` | `Action?` | `null` | Callback invoked when the letters have been let go (IsDissolved) and the last grain has gone. |
| `OnDissolvedChanged` | `Action<bool>?` | `null` | Raised when the dissolved state changes via Dissolve, Gather, or Toggle. |
| `OnGathered` | `Action?` | `null` | Callback invoked when the last grain of a pour lands back in its letter. |
| `OnReady` | `Action<SandText>?` | `null` | Invoked when the component mounts so callers can retain a handle for Dissolve, Gather, and Toggle. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveIsDissolved` | `bool` | `not extracted` | Read-only effective is dissolved state exposed by the component. |
| `Progress` | `double` | `not extracted` | Read-only progress state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SandTextDrift` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Right` | `0` | Grains blew to the right. |
| `Left` | `1` | Grains blew to the left. |
| `Up` | `2` | Grains rose. |
| `Radial` | `3` | Grains dispersed radially. |

### `SandTextTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | The pointer does nothing; only code moves the sand. |
| `Click` | `1` | The pointer digs (formerly: a click toggled the text). |
| `Hover` | `2` | The pointer digs (formerly: hovering blew the text away). |

## Related

- [Code magic move](/arc/code-magic-move): Keynote-style Magic Move token diff animator for code slides.
- [Keycap keyboard](/arc/keycap-keyboard): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Typewriter terminal](/arc/typewriter-terminal): Scripted streaming typewriter CLI playback block.

## Source

- `src/AwA.Arc.Special.Motion/Type/SandText.cs`
- NuGet package: `AwAUI.Arc.Special`
