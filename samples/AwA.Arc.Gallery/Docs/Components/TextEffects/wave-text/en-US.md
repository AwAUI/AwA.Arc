---
title: "Wave text"
summary: "Spring-physics kinetic typography whose graphemes ride travelling waves, gravity hops, or scatter bursts on hover and viewport entry."
---

<Demo name="Spring physics kinetic wave typography" />

## When to use

`WaveText` gives short display headlines and expressive statements physical momentum. Text is segmented into Unicode grapheme clusters (keeping combining marks, emoji, and CJK characters intact) where each letter acts as an independent spring or gravity body, lifting toward `WaveColor` (defaulting to the Arc `Accent` token) in OKLab before settling back to foreground.

- **Product hero and campaign headlines**: Pair `Trigger="WaveTextTrigger.Both"` with `WaveTextVariant.Wave` so headlines sweep once on entry and ripple smoothly as the pointer glides across them.
- **Milestone and celebration callouts**: Use `WaveTextVariant.Bounce` or `WaveTextVariant.Scatter` on titles such as `"10,000 workspaces shipped"` for playful tactile weight.
- **Quiet interactive wordmarks**: Set `Trigger="WaveTextTrigger.Hover"` on about dialogs or splash headers so the title remains still until touched or hovered.
- **Ambient kinetic badges and programmatic cues**: Enable `Continuous="true"` for a gentle ambient sine ripple, or use `Trigger="WaveTextTrigger.Manual"` with `Play()` / `Play(int from)` on button clicks or step changes.

## When not to use

- **Calm first-frame onboarding headlines**: Use [Text reveal](/arc/text-reveal) when words should enter once from a feathered clip mask and stay completely still on hover.
- **Scroll-triggered long-page section headings**: Use [In-view title](/arc/in-view-title) for `Blur`, `Word`, `Line`, `Tracking`, or `Wipe` section entrances.
- **Live background status indicators**: Use [Text shimmer](/arc/text-shimmer) when communicating ongoing task progress.
- **In-place changing status labels**: Use [Text morph](/arc/text-morph) when wording swaps between discrete states (`"Deploy"` → `"Deployed"`).
- **Dense body copy or form labels**: Use plain `Text` (`AwAUI.UI.Text`), because per-grapheme physics on long prose adds visual distraction.

## Usage

Install `AwAUI.Arc` and ensure Arc theme tokens and controls are registered once at startup:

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

<div class="flex flex-col items-start gap-4">
    <WaveText Text="Motion with weight"
              Variant="WaveTextVariant.Wave"
              Trigger="WaveTextTrigger.Both"
              Level="WaveTextLevel.H2"
              Amplitude="0.4"
              Stagger="@TimeSpan.FromMilliseconds(32)" />
</div>
```

### Programmatic C# usage

```csharp
using System;
using AwA.Arc;

var headline = new WaveText
{
    Text = "Release notes for spring",
    Level = WaveTextLevel.H1,
    Variant = WaveTextVariant.Bounce,
    Trigger = WaveTextTrigger.Manual,
    Amplitude = 0.45,
    Stagger = TimeSpan.FromMilliseconds(28),
    MaxWidthInChars = 28,
};

// Originate a travelling wave from letter 0 or a specific grapheme index:
headline.Play();
headline.Play(from: 8);
```

### Anatomy

1. **Accessible text bridge** (`data-part="value"`): An `sr-only` text node paired with `aria-label` (with line breaks collapsed to spaces) and optional `role="heading"` + `aria-level` (`1`–`3` for `H1`–`H3`).
2. **Retained wave surface** (`data-part="wave-canvas"`): A `DrawingSurface` with `aria-hidden="true"` and `ClipToBounds="false"` that caches per-grapheme `TextLayout` instances and tracks pointer hover/drag hit rectangles without per-frame DOM rebuilds.
3. **Physics solver (`WaveTextEngine`)**: Drives per-letter `WaveLetterBody` spring/gravity integration in `em` units (`Wave`, `Bounce`, or `Scatter`) with zero per-frame heap allocations.
4. **OKLab color lift** (`WaveColor`): Letters tint smoothly toward `WaveColor` (or `ArcDesignTokens.Accent` when `null`) at peak displacement and return to foreground as they settle.

### Physics variants and continuous ambient mode

- `Wave` (default): Smooth travelling vertical spring (`Amplitude` in `em`, default `0.4`) with subtle directional tilt leaning into the wave direction.
- `Bounce`: Gravity-driven hop with flight stretch and damped landing squash on the baseline.
- `Scatter`: Deterministic per-letter upward burst and rotation that springs each grapheme back into alignment.
- `Continuous`: Set `Continuous="true"` alongside `Animated="true"` to layer a gentle ambient sine wave (`Frequency = 0.55` rad/char) even when no hover ripple is active.

### Triggers and pointer tracking

- `Both` (default): Sweeps once from index `0` after `Delay` when `InView` is `true`, and ripples on pointer hover or touch drag.
- `Hover`: Responds only to pointer hover/move and touch drag (`Interactive` must be `true`).
- `InView`: Sweeps once when `InView` enters `true` and ignores pointer hover afterwards.
- `Manual`: Waits calm until `Play()` or `Play(int from)` is called programmatically.

On first pointer entry, a full-line wave travels outward from the hovered letter; sliding across adjacent letters dispatches a localized swell (`reach = 2`) that follows the pointer smoothly without over-pumping letters.

### Composition, shell properties, and design tokens

`WaveText` accepts `Class` (merged onto the root `Div`) and `Rest` for unmatched attributes. Leave vertical breathing room (`py-2` is applied by default) roughly equal to `Amplitude * FontSize` so airborne letters never clip against neighboring containers.

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep `Amplitude` in the `0.25`–`0.6` `em` range so uppercase and accented characters stay readable while airborne.
- Set `Animated="false"` when you want the headline calm on mount while keeping hover interaction enabled (or use `Trigger="WaveTextTrigger.Hover"`).
- Pair `WaveColor` with the foreground color when a monochrome wave without accent tinting fits the layout better.

## Examples

### Wave, Bounce & Scatter physics variants

Compare directional spring tilt (`Wave`), gravity hop with baseline squash-and-stretch (`Bounce`), and deterministic 2D burst return (`Scatter`).

<Demo name="Wave, Bounce & Scatter physics variants" />

### Multi-line wrapping & continuous ambient mode

Words wrap intact respecting `MaxWidthInChars` and explicit `\n` newlines, while `Continuous="true"` layers a gentle ambient sine ripple.

<Demo name="Multi-line wrapping & continuous ambient mode" />

## Motion

- Uses sub-stepped symplectic integration on `UIClock` across `Wave` (spring `230`, damping `13`), `Bounce` (gravity `70`, restitution `0.34`, squash spring), and `Scatter` (spring `150`, damping `10.5`).
- Changing `Variant` resets in-flight motion cleanly to rest; lifting a touch pointer clears `_hovered` so the next tap dispatches a fresh full-line wave.
- Honors `ArcThemeManager.MotionLevel`: under **Full** motion physics, ambient waves, hover ripples, and `Play()` run normally; under **Reduced** or **Off** motion all wave physics, hover ripples, ambient ripples, and `Play()` calls are disabled, rendering static text with `UIClock` stopped.

## Accessibility and keyboard

- **ARIA attributes**: Sets `aria-label` to `AccessibleName` (full `Text` with line breaks collapsed to spaces) on the root `Div`, applies `role="heading"` and `aria-level` (`1`–`3`) for `H1`–`H3` (`Role.None` for `Paragraph`), keeps raw text in an `sr-only` element, and hides the `DrawingSurface` with `aria-hidden="true"`.
- **State attributes**: Exposes `data-animated`, `data-hovered-index`, `data-variant`, and `data-playing` on the root element.
- **Keyboard interaction**: Non-focusable display component with no tab stop; hover ripples are purely decorative and never gate any content or action.

## Responsive and performance notes

- **Word and CJK wrapping**: Words wrap intact within `AvailableWidth` (or `MaxWidthInChars` when `> 0`), explicit `\n` breaks are preserved, and CJK characters break cleanly while keeping punctuation attached.
- **Zero-allocation rendering**: Grapheme `TextLayout` instances are cached in `WaveTextRenderer` with zero per-frame DOM rebuilds (`BuildCount` stays constant) and zero per-frame heap allocations, stopping `UIClock` immediately when all springs settle or on `OnUnmount`.

## API reference

Public properties, methods, and diagnostics on `WaveText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Amplitude` | `double` | `0.4` | Peak lift in `em` (values `<= 2.0`) or legacy logical pixels (values `> 2.0`). |
| `Animated` | `bool` | `true` | Enables entrance/wave animation when `true`; set `false` to keep text calm until hovered. |
| `Continuous` | `bool` | `false` | Layers a gentle continuous ambient sine ripple alongside interactive hover waves. |
| `Delay` | `TimeSpan` | `0 ms` | Initial wait before the in-view entrance sweep fires. |
| `Frequency` | `double` | `0.55` | Phase step per character in radians when `Continuous` ambient wave is enabled. |
| `InView` | `bool` | `true` | Whether the headline is currently in the viewport for `InView` / `Both` sweeps. |
| `Interactive` | `bool` | `true` | Enables pointer hover ripple and localized pointer-following swell when `true`. |
| `Level` | `WaveTextLevel` | `H2` | Typography scale and heading level (`H1`, `H2`, `H3`, `Paragraph`). |
| `MaxWidthInChars` | `double` | `0` | Line wrap limit measured in `"0"` glyph widths (`0` disables). |
| `Stagger` | `TimeSpan` | `32 ms` | Delay between neighboring letters as the travelling wave propagates. |
| `Text` | `string` | `""` | Text to display and animate; words wrap as whole words and `\n` forces a line break. |
| `Tracking` | `double` | `0` | Letter spacing in `em` (`0` uses computed CSS tracking). |
| `Trigger` | `WaveTextTrigger` | `Both` | What starts waves: `Both`, `Hover`, `InView`, or `Manual`. |
| `Variant` | `WaveTextVariant` | `Wave` | Physics model: `Wave`, `Bounce`, or `Scatter`. |
| `WaveColor` | `Color?` | `null` | OKLab peak lift tint color (`null` defaults to Arc `Accent` token). |
| `Leading` | `double` | `1.1` | Line height as a multiple of font size (`1.1` for headings, `1.4` for `Paragraph`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `""` (read-only) | Accessible name announced for screen readers (line breaks normalized to spaces). |
| `BuildCount` | `int` | `0` (read-only) | Number of times `Build` executed (stays constant across all animation frames). |
| `HoveredLetterIndex` | `int` | `-1` (read-only) | Current grapheme letter index under the pointer (`-1` when none). |
| `IsPlaying` | `bool` | `false` (read-only) | `true` while any letter is in motion, waiting on a scheduled kick, or running ambient motion. |
| `LetterCount` | `int` | `0` (read-only) | Number of animated grapheme letters in the text. |
| `LineCount` | `int` | `0` (read-only) | Number of wrapped lines measured in the latest layout pass. |
| `MeasureCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` measured its intrinsic size. |
| `PaintCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` painted. |

Programmatic methods: `Play()`, `Play(int from)`, `LetterState(int index)`, `LetterBounds(int index)`, and `LetterText(int index)`.

## Supporting types

### `WaveTextLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `H1` | `0` | Display H1 heading (`role="heading"`, `aria-level="1"`, `1.1` leading). |
| `H2` | `1` | Display H2 heading (`role="heading"`, `aria-level="2"`, `1.1` leading, default). |
| `H3` | `2` | Display H3 heading (`role="heading"`, `aria-level="3"`, `1.1` leading). |
| `Paragraph` | `3` | Body paragraph typography with relaxed leading (`1.4`) and no heading role. |

### `WaveTextTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Both` | `0` | Sweeps once when entering the viewport and ripples on pointer hover or drag (default). |
| `Hover` | `1` | Ripples on pointer hover and drag only. |
| `InView` | `2` | Sweeps once when entering the viewport. |
| `Manual` | `3` | Runs only when `Play()` or `Play(int)` is called programmatically. |

### `WaveTextVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wave` | `0` | Smooth springy vertical wave with a subtle tilt in the direction of travel (default). |
| `Bounce` | `1` | Gravity-driven hop that stretches in flight and lands with a damped squash on the baseline. |
| `Scatter` | `2` | Playful deterministic upward scatter with rotation that springs each letter back home. |

## Related

- [Text reveal](/arc/text-reveal): Calm one-shot feathered blur-rise entrance for top-of-screen headlines.
- [In-view title](/arc/in-view-title): Five-variant reveal choreography for scroll-triggered section headings.
- [Text morph](/arc/text-morph): Smoothly transitions changed letters or words across state updates.
- [Text shimmer](/arc/text-shimmer): Angled light sweep indicating ongoing background work.
- [Slot text](/arc/slot-text): Mechanical odometer / slot-machine rolling glyph readout.

## Source

- `src/AwA.Arc.Primitives/TextEffects/WaveText.cs`
- NuGet package: `AwAUI.Arc`
