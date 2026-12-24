---
title: "Footer marquee"
summary: "A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover."
---

<Demo name="Footer marquee" />

## When to use

`FooterMarquee` — A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

- Use when you need a footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Custom brand · Solstice (Tokyo)

Customize wordmark, tagline, live Tokyo clock, custom dot separator, cruise speed, and event logging.

<Demo name="Custom brand · Solstice (Tokyo)" />

### Reduced motion

Under Reduced motion the strip settles into a single centered upright wordmark with zero idle timers and hides the Pause button.

<Demo name="Reduced motion" />

### Narrow container

Stacks brand intro above a two-column link grid with a compact marquee strip.

<Demo name="Narrow container" />

## Anatomy and states

`FooterMarquee` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.
- **Responsive**: Faithful editorial marketing footer with kinetic wordmark marquee matching official `FooterMarquee`: brand intro with concave 4-point star, tagline, and live headquarters local clock (`Zurich · HH:mm`), 4 responsive link columns with badges and external arrows, legal & utility bar (Pause/Play + Back to top), and a full-bleed zero-allocation DrawingSurface wordmark strip featuring cached TextLayouts, rotating concave editorial star separators (`0.008 rad/px`), fine-pointer hover slowdown (`0.18×`), 1:1 horizontal pointer drag & momentum fling (`τ=0.55s`, up to `3600 px/s`), wheel scroll boost (`k=180, c=26`), and velocity-coupled dynamic horizontal skew (`k=220, c=26`, ±12°).
- **Performance**: Faithful editorial marketing footer with kinetic wordmark marquee matching official `FooterMarquee`: brand intro with concave 4-point star, tagline, and live headquarters local clock (`Zurich · HH:mm`), 4 responsive link columns with badges and external arrows, legal & utility bar (Pause/Play + Back to top), and a full-bleed zero-allocation DrawingSurface wordmark strip featuring cached TextLayouts, rotating concave editorial star separators (`0.008 rad/px`), fine-pointer hover slowdown (`0.18×`), 1:1 horizontal pointer drag & momentum fling (`τ=0.55s`, up to `3600 px/s`), wheel scroll boost (`k=180, c=26`), and velocity-coupled dynamic horizontal skew (`k=220, c=26`, ±12°).
- **Performance**: Below Full, renders one centered upright wordmark with zero idle timers.

## API reference

Public properties and callbacks on `FooterMarquee`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BaseSpeed` | `double` | `68` | Controls the base speed setting. |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `Company` | `string` | `"Northwind Labs"` | Text value controlling the component's company content. |
| `HoverSpeedFactor` | `double` | `0.18` | Controls the hover speed factor setting. |
| `IsBackToTopVisible` | `bool` | `true` | Controls whether the component is in the back to top visible state. |
| `IsDraggable` | `bool` | `true` | Enables 1:1 horizontal drag scrub and momentum fling. |
| `Location` | `FooterMarqueeLocation?` | `Zurich (Europe/Zurich)` | Headquarters city and live local time zone clock. |
| `MaxSkewDegrees` | `double` | `12` | Controls the max skew degrees setting. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `ScrollBoost` | `double` | `1.8` | Controls the scroll boost setting. |
| `SeparatorText` | `string?` | `"✦"` | Text value controlling the component's separator text content. |
| `ShowTopBorder` | `bool` | `true` | Controls whether the top border is visible. |
| `Tagline` | `string?` | `"Operations software for teams that move physical things."` | Text value controlling the component's tagline content. |
| `Wordmark` | `string` | `"Northwind"` | Oversized kinetic wordmark repeated across the full-bleed strip. |
| `Year` | `int?` | `null` | Controls the year setting. |
| `Columns` | `IReadOnlyList<FooterMarqueeColumn>?` | `DefaultColumns (4)` | Product, Solutions, Resources, and Company columns with badges. |
| `LegalLinks` | `IReadOnlyList<FooterMarqueeLink>?` | `null` | Collection or structured legal links data consumed by the component. |
| `OnBackToTop` | `Action?` | `null` | Invoked when the back to top event occurs; inspect the delegate signature for its event payload. |
| `OnNavigate` | `Action<FooterMarqueeNavigateEventArgs>?` | `null` | Invoked when the navigate event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<FooterMarquee>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsPaused` | `bool` | `not extracted` | Read-only is paused state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `FooterMarqueeColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Links` | `IReadOnlyList<FooterMarqueeLink>` | `—` | Collection data supplied by the consuming application. |

### `FooterMarqueeLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsExternal` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `FooterMarqueeLocation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `City` | `string` | `—` | Text data supplied by the consuming application. |
| `TimeZoneId` | `string` | `—` | Text data supplied by the consuming application. |

### `FooterMarqueeNavigateEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Link` | `FooterMarqueeLink` | `—` | Structured data supplied by the consuming application. |
| `Section` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/FooterMarquee.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
