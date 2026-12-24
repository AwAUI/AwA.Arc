---
title: "Logo marquee"
summary: "A quiet, continuously moving row of marks with a pause control."
---

<Demo name="Logo marquee" />

## When to use

`LogoMarquee` renders a clean horizontal ribbon of customer or partner wordmarks that scrolls continuously via zero-rebuild `translate3d` style updates. It includes a `Play` / `Pause` toggle button, a `Slow` / `Normal` / `Fast` speed selector (`32`, `60`, and `108 px/s`), automatic hover pause when the pointer enters the viewport, and soft left/right gradient edge masks so wordmarks fade smoothly rather than clipping abruptly.

- **Landing page trust strips**: place a lightweight row of customer or integration names directly beneath a hero section.
- **Footer or mid-page social proof**: keep visual weight low with pill-shaped badges and subtle sparkle glyphs without taking up vertical grid space.
- **Partner ecosystems**: showcase a rotating list of supported runtimes, cloud providers, or design partners.

## When not to use

- **Interactive case studies and quotes**: when clicking a logo should reveal a customer quote and metric lift, use [Logo field](/arc/logo-field).
- **Integration cards with descriptions and connect buttons**: use [Integrations](/arc/integrations).
- **Manual slide browsing**: use [Carousel](/arc/carousel) when visitors should step deliberately through cards with pagination.
- **Marks you lack permission to display**: the eight default wordmarks (`KESTREL`, `NORTHWIND`, `SOLSTICE`, `VERIDIAN`, `HALCYON`, `MERIDIAN`, `HYPERION`, `VANGUARD`) are sample names; pass your own `Logos` list before shipping.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<LogoMarquee Eyebrow="Powering modern engineering teams worldwide" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var marquee = new LogoMarquee
{
    Eyebrow = "Adopted across cloud and desktop engineering teams",
    Logos = ["ACME CLOUD", "ORBITAL", "MERIDIAN", "STRATA", "FIELDNOTE", "HARBOR"],
};
```

### Anatomy and states

1. **Header bar**: Displays `"Customer marquee"`, `Eyebrow`, an `ArcIcons.Globe` icon, and the right-aligned playback controls (`Pause` / `Play` button plus `Slow`, `Normal`, `Fast` pill toggles).
2. **Marquee viewport**: Wraps a duplicated track (`half-a` and `half-b`) inside an `overflow-hidden` container with `w-10` left and right fade gradients (`from-surface to-transparent`).
3. **Wordmark pills**: Each entry renders as a pill (`rounded-pill border border-border-subtle bg-surface-raised px-4 py-2`) with `ArcIcons.Sparkles` and uppercase tracked text.
4. **Hover and pause states**: Moving the pointer into the viewport sets `_hovered = true` to freeze motion while reading; clicking `Pause` stops the frame timer completely until `Play` is pressed.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- **Seamless 60Hz `translate3d` loop**: When playing under `ArcMotionLevel.Full`, `Root.Clock.Schedule` advances `_offsetPx` using actual frame delta time at `32 px/s` (`Slow`), `60 px/s` (`Normal`), or `108 px/s` (`Fast`), wrapping seamlessly modulo the first half's measured width (`SetStyleOverride` without calling `Build()`).
- **Pointer hover freeze**: Entering the marquee viewport pauses advancement immediately and resumes cleanly on pointer leave without jumping.
- **Reduced & Off modes**: Respects `ArcThemeManager.MotionLevel`. Whenever `MotionLevel` is **Reduced** or **Off**, the frame timer stops and the logo row remains completely stationary.

## Accessibility and keyboard

- **Duplicate track hidden from screen readers**: The second mirrored group (`half-b`) sets `aria-hidden="true"` so assistive technologies announce each customer name once rather than twice.
- **Keyboard-accessible controls**: `Pause` / `Play` and the `Slow`, `Normal`, and `Fast` speed buttons are standard focusable buttons reachable via `Tab` and activated with `Enter` or `Space`.
- Provide a descriptive `aria-label` via `Rest` if the marquee sits inside a standalone landmark region.

## Responsive behavior

- The header bar wraps the playback and speed controls cleanly (`flex-wrap`) when the container narrows.
- Left and right gradient masks (`w-10`) soften pill boundaries at any viewport width without horizontal page overflow.

## API reference

Public properties on `LogoMarquee` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"Powering modern engineering teams worldwide"` | Supporting text displayed beneath `"Customer marquee"` in the header bar. |
| `Logos` | `IReadOnlyList<string>?` | `null` | Wordmark strings rendered in the marquee track; defaults to 8 sample brands when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Logo field](/arc/logo-field): Interactive customer logo grid that opens a case study card per selected brand.
- [Studio perspectives](/arc/studio-perspectives): Rotating editorial testimonial stage with star ratings and playback controls.
- [Stats band](/arc/stats-band): Headline `AnimatedCounter` metrics paired with mini `Sparkline` charts.
- [Integrations](/arc/integrations): Integration directory cards with descriptions and connection actions.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoMarquee.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
