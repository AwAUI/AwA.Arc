---
title: "Manifesto scroll"
summary: "A manifesto in large display type whose words slide into place and illuminate as you scroll, lock sentence by sentence, and end with a signature that draws itself."
---

<Demo name="Manifesto scroll" />

## When to use

`ManifestoScroll` turns a product philosophy, founder statement, or design manifesto into an interactive display-typography card. Sentences render in large `text-xl sm:text-2xl` type and progress through three visual states—muted ghost ink (`text-muted/35`), active accent illumination (`text-accent`), and locked foreground ink (`text-foreground`)—controlled by clicking any sentence, scrubbing the bottom `Slider`, or clicking `"Reveal all"` / `"Replay"`, culminating in a self-drawing calligraphic signature on a `DrawingSurface`.

- **About and Philosophy sections** stating three to five concise product principles in bold editorial typography.
- **Launch announcements or founder letters** closing with an animated signature stroke and signatory line.
- **Interactive manifesto cards** where readers scrub reading progress or jump straight to any sentence.

## When not to use

- **Long multi-paragraph articles or documentation**: use [Markdown](/arc/markdown) when rendering rich prose, headings, and code blocks.
- **Feature tours paired with product screenshots**: use [Scroll story](/arc/scroll-story) or [Zoom into UI](/arc/zoom-into-ui).
- **Short customer testimonials and quotes**: use [Studio perspectives](/arc/studio-perspectives).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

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

<ManifestoScroll Eyebrow="PRODUCT PHILOSOPHY · 2026"
                 Signatory="Elena Vance, Founder" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var manifesto = new ManifestoScroll
{
    Eyebrow = "CRAFT PRINCIPLES · 2026",
    Signatory = "Northstar Design Team",
    Sentences =
    [
        "Software should feel considered, never merely assembled.",
        "Every millisecond of hesitation is a quiet tax on attention.",
        "Less noise, clearer defaults, and nothing in the way.",
    ],
};
```

### Anatomy and progression

1. **Header bar**: Displays a pen-line icon, `"Manifesto scroll"` title, and subtitle.
2. **Eyebrow & sentences stack**: Renders uppercase tracked `Eyebrow` copy above `Sentences`. Each sentence computes its local progress across the `0..100` scale, transitioning from muted (`text-muted/35`) to active (`text-accent`) and finally locked (`text-foreground`). Clicking any sentence jumps progress directly to that sentence's completion threshold.
3. **Drawn signature footer**: Once normalized progress exceeds `0.82`, `DrawingSurface` progressively strokes the 13-point signature path in `--arc-accent` above a subtle baseline, paired with `Signatory` and a status badge reporting `"{unlockedCount} / {count} sentences"` or `"Signed & locked"`.
4. **Progress controls**: A bottom strip houses the `"Reading progress"` percentage badge, a `Slider` (`Min = 0`, `Max = 100`, `Step = 2`, starting at `68%`), and a `"Reveal all"` / `"Replay"` toggle button (`20%` vs `100%`).

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Sentence color shifts use `transition-colors`, while the `DrawingSurface` signature repaints cleanly segment-by-segment as the `Slider` moves past `82%`.
- `Slider`, `Button`, and `Badge` transitions respect `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**); dragging or stepping the slider updates both sentences and signature stroke synchronously.

## Accessibility and keyboard

- **Keyboard-accessible progress control**: Instead of gating progress purely on scroll events, the `Slider` (`Min = 0`, `Max = 100`, `Step = 2`) and `"Reveal all"` / `"Replay"` `Button` let keyboard and assistive-technology users step through every sentence and draw the signature without pointer gestures.
- **Full readable text in the DOM**: Every sentence node remains rendered in full in the markup tree at all progress values so screen readers can read the entire manifesto immediately without scrubbing.
- **Keyboard flow**: `Tab` / `Shift+Tab` reaches the `Slider` thumb and `"Reveal all"` / `"Replay"` button; `ArrowLeft` / `ArrowRight` (or `ArrowUp` / `ArrowDown`) steps reading progress by `2%`, and `Home` / `End` jump to `0%` or `100%`.

## API reference

Public properties on `ManifestoScroll` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"DESIGN MANIFESTO · 2026"` | Uppercase kicker label rendered above the manifesto sentences. |
| `Signatory` | `string` | `"The Arc Design Systems Team"` | Attribution line displayed beneath the drawn signature canvas. |
| `Sentences` | `IReadOnlyList<string>?` | `null` | Ordered list of manifesto statements; falls back to five built-in design principles when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Scroll story](/arc/scroll-story): Scroll-stepped narrative chapters paired with a visual showcase.
- [Zoom into UI](/arc/zoom-into-ui): Guided camera zoom walkthrough across interface highlights.
- [Markdown](/arc/markdown): Long-form technical articles and structured documentation rendering.
- [Studio perspectives](/arc/studio-perspectives): Editorial customer quotes and perspective cards.
- [Slider](/arc/slider): Standalone range slider primitive driving the manifesto progress bar.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/ManifestoScroll.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
