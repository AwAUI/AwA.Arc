---
title: "Status dot"
summary: "Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph."
---

<Demo name="Live status morphing" />

## When to use

`StatusDot` — Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.

- Use when you need small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- **Identity and presence**: represent people, teams, and agents consistently with deterministic initials, photos, and live status dots.
- **Compact metadata tags**: highlight workflow states, plans, or counts inside rows and cards without heavy chrome.
- **Keyboard discoverability**: show platform-aware shortcut hints cleanly inside command bars and toolbars.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Service health list

Keep pulse on the overall summary and turn it off on individual rows so the list stays calm.

<Demo name="Service health list" />

### Presence on avatars, sizes & custom status

Use ShowLabel = false on avatars so the label stays in the accessible tree while only the dot is shown.

<Demo name="Presence on avatars, sizes & custom status" />

## Anatomy and states

`StatusDot` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- Every preset pairs a distinct geometric shape with its semantic color and accessible label; changing status continuously morphs the mark in place on a single DrawingSurface (zero per-frame DOM rebuilds), breathes a synchronized 2.8 s halo while live, and crossfades the label inside a width-springing slot so neighboring text never jumps.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-hidden`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `StatusDot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Announce` | `bool` | `false` | Adds role="status" and aria-live="polite" for live updates. |
| `Color` | `string?` | `null` | Optional custom hex/CSS color override replacing the semantic Tone color. |
| `CutoutColor` | `string?` | `null` | Optional cutout background color (hex) when the dot sits over a non-surface background. |
| `Label` | `string?` | `Preset / Capitalized` | Custom visible and spoken label (e.g. Operational or Busy until 3 pm). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override for demos and deterministic testing. |
| `Pulse` | `bool?` | `true for online` | Synchronized 2.8 s live halo pulse. |
| `Shape` | `StatusDotShape?` | `From preset` | Mark shape: Dot, Ring, Bar, Moon, or Diamond. |
| `ShowLabel` | `bool` | `true` | Show the label beside the mark; when false, kept in an sr-only span. |
| `Size` | `StatusDotSize` | `Md` | Dot 8 / 10 / 12 px; label 12 px at Sm and 14 px otherwise. |
| `Status` | `string` | `"online"` | Preset (online, busy, away, degraded, offline) or custom status key. |
| `Tone` | `StatusDotTone?` | `From preset` | Semantic color role: Success, Info, Warning, Danger, or Neutral. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `StatusDotShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dot` | `0` | Solid filled dot (default for `online`). |
| `Ring` | `1` | Hollow circular ring (default for `offline`). |
| `Bar` | `2` | Filled dot with centered horizontal minus cutout (default for `busy`). |
| `Moon` | `3` | Crescent moon with top-left cutout (default for `away`). |
| `Diamond` | `4` | 45°-rotated rounded square diamond (default for `degraded`). |

### `StatusDotSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sm` | `0` |  |
| `Md` | `1` |  |
| `Lg` | `2` |  |

### `StatusDotTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Success` | `0` |  |
| `Info` | `1` |  |
| `Warning` | `2` |  |
| `Danger` | `3` |  |
| `Neutral` | `4` |  |

## Related

- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](/arc/avatar-group): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Kbd](/arc/kbd): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source

- `src/AwA.Arc.Primitives/Avatars/StatusDot.cs`
- NuGet package: `AwAUI.Arc`
