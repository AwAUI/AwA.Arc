---
title: "Text shimmer"
summary: "Subtle animated shimmer treatment for AI status and loading headlines."
---

<Demo name="Interactive shimmer & agent status" />

## When to use

`TextShimmer` — Subtle animated shimmer treatment for AI status and loading headlines.

- Use when you need subtle animated shimmer treatment for AI status and loading headlines.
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

<TextShimmer Text="Reading 14 files..."
             SweepDurationMs="1800"
             BandAngleDeg="15"
             Class="text-lg font-semibold tracking-tight" />
```

## Examples

### Band angle, spread & cadence

Compare official AwA.Arc vertical sweep (0°), refined angled sheen (15°), wide diffused highlight (3.4em), and brisk cadence (1100ms).

<Demo name="Band angle, spread & cadence" />

### Typography & contrast scale

OKLab 12% foreground-to-muted base mixing maintains calm legibility and crisp highlight contrast across Light and Dark themes at every size.

<Demo name="Typography & contrast scale" />

## Anatomy and states

Keep shimmer copy to one short active status line ('Reading 14 files...', 'Drafting a plan...'). Set IsActive = false as soon as work finishes so any band in flight glides smoothly off and the clock stops.

`TextShimmer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Subtle animated shimmer treatment for AI status and loading headlines.
- A 7-stop bell-shaped linear-gradient highlight band (BandSpreadEm = 2.2em, BandAngleDeg = 15°) glides across an OKLab-mixed muted base (BaseMix = 12%), pauses briefly between passes (32% of sweep duration), glides off smoothly when IsActive turns false, pauses/resumes in place via IsPaused / Pause / Play, and transitions text updates with a blur-rise swap and Morph width spring.
- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames trigger zero DOM rebuilds (BuildCount strictly constant across frames) and stop the UIClock immediately when paused, settled, under Reduced/Off motion, or unmounted.
- Set IsActive = false as soon as work finishes so any band in flight glides smoothly off and the clock stops.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Rendered on a retained DrawingSurface with cached TextLayouts so animation frames trigger zero DOM rebuilds (BuildCount strictly constant across frames) and stop the UIClock immediately when paused, settled, under Reduced/Off motion, or unmounted.
- **Performance**: Rendered on a retained DrawingSurface with cached TextLayouts so animation frames trigger zero DOM rebuilds (BuildCount strictly constant across frames) and stop the UIClock immediately when paused, settled, under Reduced/Off motion, or unmounted.

## API reference

Public properties and callbacks on `TextShimmer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BandAngleDeg` | `double` | `15` | Tilt angle of the linear-gradient light band in degrees (0° = strictly vertical). |
| `BandSpreadEm` | `double` | `2.2` | Half-width of the 7-stop bell highlight band in em. |
| `BaseColor` | `Color?` | `null` | Optional explicit resting base color overriding the OKLab BaseMix calculation. |
| `BaseMix` | `double` | `0.12` | OKLab mix ratio of foreground color into TextMuted for the resting base. |
| `HighlightColor` | `Color?` | `null` | Optional explicit peak highlight color overriding inherited foreground. |
| `HighlightIntensity` | `double` | `1.0` | Peak highlight intensity multiplier in [0, 1]. |
| `IsActive` | `bool` | `true` | Sweeps continuously while active; turning false glides any in-flight band off and settles to solid text. |
| `IsPaused` | `bool` | `false` | Pauses the sweep in place without resetting Sweep and stops UIClock immediately. |
| `SweepDuration` | `TimeSpan?` | `null` | Optional TimeSpan sweep duration overriding SweepDurationMs (1:1 AwA.Arc). |
| `SweepDurationMs` | `int` | `1800` | Duration of one left-to-right light pass in milliseconds (followed by a 32% rest pause). |
| `Text` | `string` | `""` | Status text to display; changing while mounted plays a blur-rise swap with Morph width spring. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays strictly constant across animation frames). |
| `EffectiveSweepDurationSeconds` | `double` | `not extracted` | Read-only effective sweep duration seconds state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsSweeping` | `bool` | `not extracted` | Read-only is sweeping state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |
| `Settle` | `double` | `not extracted` | Read-only settle state exposed by the component. |
| `Sweep` | `double` | `not extracted` | Read-only sweep state exposed by the component. |

## Related

- [Text reveal](/arc/text-reveal): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](/arc/text-morph): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](/arc/in-view-title): Staggered word-by-word kinetic display title reveal.
- [Slot text](/arc/slot-text): Odometer / slot-machine rolling glyph text readout.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover boost.

## Source

- `src/AwA.Arc.Primitives/TextEffects/TextShimmer.cs`
- NuGet package: `AwAUI.Arc`
