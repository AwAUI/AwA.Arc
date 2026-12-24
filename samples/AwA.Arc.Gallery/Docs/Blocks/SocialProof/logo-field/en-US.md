---
title: "Logo field"
summary: "A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo."
---

<Demo name="Logo field" />

## When to use

`LogoField` turns a static wall of customer marks into an interactive social-proof section. Each customer tile displays its colored brand dot, tracked uppercase wordmark, and industry label in a responsive 2-to-3 column grid. Selecting any brand tile highlights it with an accent ring and updates the case study card directly below with the customer's verified quote, author attribution, industry `Badge`, and headline `MetricLift`.

- **Customers and landing pages**: pair recognizable customer marks with quantified impact metrics and short executive quotes in one compact section.
- **Interactive proof walls**: let visitors explore outcomes across multiple industries (cloud infrastructure, developer tools, fintech, AI) without navigating away from the page.
- **Product launch social proof**: replace generic logo strips with concrete before-and-after metrics (`-62% build time`, `+34% activation`).

## When not to use

- **A continuously scrolling single-row logo strip without quotes**: use [Logo marquee](/arc/logo-marquee) for a compact horizontal ribbon.
- **Full-width rotating editorial quotes**: use [Studio perspectives](/arc/studio-perspectives) when long-form testimonials and star ratings take center stage.
- **Standalone headline metrics without brand marks**: use [Stats band](/arc/stats-band) to pair `AnimatedCounter` figures with `Sparkline` trajectories.
- **Unverified or unauthorized marks**: the six built-in brands (`KESTREL`, `NORTHWIND`, `SOLSTICE`, `VERIDIAN`, `HALCYON`, `MERIDIAN`) are sample data—supply your own authorized `Customers` list before shipping.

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

<LogoField Heading="Trusted by product-obsessed teams"
           Subheading="Select any customer wordmark to read their verified impact metrics." />
```

### C#

```csharp
using AwA.Arc.Blocks;

var logoWall = new LogoField
{
    Heading = "Customer impact stories",
    Subheading = "Choose a team to inspect their measured deployment gains.",
    Customers =
    [
        new(
            Id: "veloce",
            Brand: "VELOCE",
            Industry: "Developer Platform",
            MetricLift: "3.4× faster releases",
            Quote: "Standardizing on Arc design tokens eliminated weekly visual regressions across our desktop suite.",
            Author: "Maya Lindholm, VP of Engineering",
            AccentHex: "#3B82F6"),
        new(
            Id: "harbor",
            Brand: "HARBOR",
            Industry: "Logistics",
            MetricLift: "-48% onboarding time",
            Quote: "Composable app blocks let our small frontend team ship enterprise settings in days.",
            Author: "Kenji Sato, Head of Product",
            AccentHex: "#10B981"),
    ],
};
```

### Anatomy and states

1. **Header bar**: Uses `BlockParts.HeaderBar` with `ArcIcons.Trophy`, `Heading`, and `Subheading`.
2. **Logo tile grid (`grid-cols-2 sm:grid-cols-3`)**: Renders each `CustomerLogoStory` as an interactive `<button type="button">` tile displaying a colored circular dot (`AccentHex`), bold tracked brand wordmark, and muted `Industry` caption.
   - **Resting**: `border-border bg-surface-raised hover:border-border-strong`.
   - **Selected**: Matches `_selectedId` and highlights with `border-accent bg-accent-subtle/25 shadow-resting`.
3. **Case study card**: Positioned beneath the logo grid (`border-accent/40 bg-surface-raised`), displaying the selected brand dot, brand name, outline `Badge` for `Industry`, quoted `Quote`, `— Author`, and a right-aligned `"Measured impact"` panel highlighting `MetricLift` in `tabular-nums`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Logo cards use `.arc-mkt-card` hover border transitions and resting elevation shadows on the active tile and case study card.
- Transitions respect `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).

## Accessibility and keyboard

- Each brand tile is a native `<button type="button">` with `aria-pressed="true" | "false"` and a `focus-visible:ring-2` outline, so keyboard users can step across tiles with `Tab` / `Shift+Tab` and select any logo with `Enter` or `Space`.
- Selected and resting states pair accent borders and subtle fills with full readable text inside the case study card (`Brand`, `Industry`, `Quote`, `Author`, and `MetricLift`), never relying on brand dot color alone.
- All color tokens maintain semantic contrast across Light and Dark appearances.
- Supply `Rest` attributes (such as `aria-label` or `aria-labelledby`) if integrating the shell into a larger landmark structure.

## Responsive behavior

- The logo grid adapts automatically from 2 columns on narrow viewports (`grid-cols-2`) to 3 columns on `sm` and wider screens (`sm:grid-cols-3`).
- The case study card switches from a vertical stack on mobile (`flex-col`) to a horizontal split (`sm:flex-row sm:items-center`) with the `"Measured impact"` panel anchored on the right.

## API reference

Public properties on `LogoField` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Trusted by product-obsessed teams"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Select any customer wordmark to read their verified impact metrics."` | Supporting subheading displayed beneath `Heading`. |
| `Customers` | `IReadOnlyList<CustomerLogoStory>?` | `null` | Custom customer stories rendered in the grid; defaults to 6 built-in sample brands when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CustomerLogoStory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier tracking which logo tile and case study is currently selected. |
| `Brand` | `string` | `—` | Uppercase customer wordmark rendered inside the tile and case study header. |
| `Industry` | `string` | `—` | Industry label shown beneath the logo and inside the case study `Badge`. |
| `MetricLift` | `string` | `—` | Headline quantified outcome displayed in the `"Measured impact"` summary box. |
| `Quote` | `string` | `—` | Customer testimonial quote displayed inside the case study card. |
| `Author` | `string` | `—` | Attribution line (`Name, Role`) rendered below the quote. |
| `AccentHex` | `string` | `—` | CSS hex color applied to the brand indicator dot on the tile and case study card. |

## Related

- [Logo marquee](/arc/logo-marquee): Continuously scrolling horizontal row of customer wordmarks with pause and speed controls.
- [Studio perspectives](/arc/studio-perspectives): Rotating editorial testimonial stage with star ratings and auto-advance controls.
- [Stats band](/arc/stats-band): Headline `AnimatedCounter` metrics paired with mini `Sparkline` charts and methodology context.
- [Team showcase](/arc/team-showcase): Grid of internal team member cards rather than external customer logos.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoField.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
