---
title: "Wave text"
summary: "Interactive sine-wave kinetic typography with hover boost."
---

<Demo name="Spring physics kinetic wave typography" />

## When to use

`WaveText` — Interactive sine-wave kinetic typography with hover boost.

- Use when you need interactive sine-wave kinetic typography with hover boost.
- **AI generation and loading status**: signal active synthesis or streaming progress subtly without jarring spinners.
- **Editorial and hero moments**: add crisp typographic reveals or rolling odometer numbers to key announcements and metrics.
- **Live diff communication**: morph changed words cleanly when status summaries or live values update.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<WaveText Text="Motion with weight"
          Variant="WaveTextVariant.Wave"
          Trigger="WaveTextTrigger.Both"
          Amplitude="0.4" />
```

## Examples

### Wave, Bounce & Scatter physics variants

Compare directional spring tilt (Wave), gravity hop with baseline squash-and-stretch (Bounce), and deterministic 2D burst return (Scatter).

<Demo name="Wave, Bounce & Scatter physics variants" />

### Multi-line wrapping & continuous ambient mode

Words wrap intact respecting MaxWidthInChars and explicit newlines, while Continuous = true layers a gentle ambient sine ripple.

<Demo name="Multi-line wrapping & continuous ambient mode" />

## Anatomy and states

Use WaveText for expressive hero headings and tactile interactive titles. Letters cache individual TextLayouts and settle smoothly to rest, stopping the UIClock automatically with zero per-frame DOM rebuilds.

`WaveText` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Kinetic typography whose letters ride a springy travelling wave on hover, viewport entry, or programmatic playback.
- Supports three physics variants: Wave (smooth travelling spring with directional tilt), Bounce (gravity hop with flight stretch and landing squash), and Scatter (deterministic upward scatter and spring return).
- Stops UIClock immediately when all springs settle or on OnUnmount.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Supports three physics variants: Wave (smooth travelling spring with directional tilt), Bounce (gravity hop with flight stretch and landing squash), and Scatter (deterministic upward scatter and spring return).
- **ARIA attributes**: `aria-hidden`, `aria-level`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Interactive sine-wave kinetic typography with hover boost.
- **Responsive**: Kinetic typography whose letters ride a springy travelling wave on hover, viewport entry, or programmatic playback.
- **Responsive**: Rendered on a retained DrawingSurface with cached per-grapheme TextLayout instances, OKLab color lift toward WaveColor / Accent, and zero per-frame DOM rebuilds or heap allocations.
- **Responsive**: Letters cache individual TextLayouts and settle smoothly to rest, stopping the UIClock automatically with zero per-frame DOM rebuilds.
- **Performance**: Rendered on a retained DrawingSurface with cached per-grapheme TextLayout instances, OKLab color lift toward WaveColor / Accent, and zero per-frame DOM rebuilds or heap allocations.
- **Performance**: Letters cache individual TextLayouts and settle smoothly to rest, stopping the UIClock automatically with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `WaveText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Amplitude` | `double` | `0.4` | Peak lift in em (values <= 2.0) or legacy logical pixels (values > 2.0). |
| `Animated` | `bool` | `true` | Enables entrance/wave animation when true (default `true`). Set false to keep text calm until hovered. |
| `Continuous` | `bool` | `false` | Layers a gentle continuous ambient sine ripple alongside interactive hover waves. |
| `Delay` | `TimeSpan` | `0 ms` | Initial wait before the in-view entrance sweep fires. |
| `Frequency` | `double` | `0.55` | Phase step per character in radians when Continuous ambient wave is enabled (default `0.55`). |
| `InView` | `bool` | `true` | Whether the headline is currently in the viewport for InView / Both sweeps (default `true`). |
| `Interactive` | `bool` | `true` | Enables pointer hover ripple and localized pointer-following swell when true (default `true`). |
| `Level` | `WaveTextLevel` | `H2` | Typography scale and heading level (H1, H2, H3, Paragraph). |
| `MaxWidthInChars` | `double` | `0` | Line wrap limit measured in "0" glyph widths (0 disables). |
| `Stagger` | `TimeSpan` | `32 ms` | Delay between neighbouring letters as the travelling wave propagates. |
| `Text` | `string` | `""` | Text to display and animate; words wrap as whole words and \n forces a line break. |
| `Tracking` | `double` | `0` | Letter spacing in `em` (0 uses computed CSS tracking). |
| `Trigger` | `WaveTextTrigger` | `Both` | What starts waves: Both (in-view + hover), Hover, InView, or Manual (Play() only). |
| `Variant` | `WaveTextVariant` | `Wave` | Physics model: Wave (spring + tilt), Bounce (gravity + squash), or Scatter (2D burst). |
| `WaveColor` | `Color?` | `null` | OKLab peak lift tint color (null defaults to Arc Accent token). |
| `Leading` | `double` | `1.1` | Line height as a multiple of font size (default `1.1` for headings, `1.4` for Paragraph). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | Read-only accessible name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays constant across all animation frames). |
| `HoveredLetterIndex` | `int` | `not extracted` | Read-only hovered letter index state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `LetterCount` | `int` | `not extracted` | Read-only letter count state exposed by the component. |
| `LineCount` | `int` | `not extracted` | Read-only line count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |

## Supporting types

### `WaveTextLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `H1` | `0` |  |
| `H2` | `1` |  |
| `H3` | `2` |  |
| `Paragraph` | `3` | Body paragraph typography with relaxed leading (1.4). |

### `WaveTextTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Both` | `0` | Sweeps once when entering the viewport and ripples on pointer hover or drag (default). |
| `Hover` | `1` | Ripples on pointer hover and drag only. |
| `InView` | `2` | Sweeps once when entering the viewport. |
| `Manual` | `3` | Runs only when Play() or Play(int) is called programmatically. |

### `WaveTextVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wave` | `0` | Smooth springy vertical wave with a subtle tilt in the direction of travel (default). |
| `Bounce` | `1` | Gravity-driven hop that stretches in flight and lands with a damped squash on the baseline. |
| `Scatter` | `2` | Playful deterministic upward scatter with rotation that springs each letter back home. |

## Related

- [Text shimmer](/arc/text-shimmer): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](/arc/text-reveal): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](/arc/text-morph): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](/arc/in-view-title): Staggered word-by-word kinetic display title reveal.
- [Slot text](/arc/slot-text): Odometer / slot-machine rolling glyph text readout.

## Source

- `src/AwA.Arc.Primitives/TextEffects/WaveText.cs`
- NuGet package: `AwAUI.Arc`
