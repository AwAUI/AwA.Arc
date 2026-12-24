---
title: "Site footer"
summary: "A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark."
---

<Demo name="Site footer" />

## When to use

`SiteFooter` — A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.

- Use when you need a website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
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

### Custom brand & status

Replace columns, tagline, links, and status tone (Success / Warning / Danger).

<Demo name="Custom brand & status" />

### Subscribe handler (fail then succeed)

Attach SubscribeAsync to control server validation: the first submission fails with an error message, and retrying succeeds.

<Demo name="Subscribe handler (fail then succeed)" />

### Narrow container

Below 520px the link columns wrap into a clean two-column grid and the legal bar stacks.

<Demo name="Narrow container" />

## Anatomy and states

`SiteFooter` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Faithful marketing website footer matching official `uiarc.dev/components/blocks/site-footer`: Columns, Minimal, and Logo (with 900ms rising oversized fading brand-gradient arch mark), inline validated newsletter signup with loading and confirmation morph, status dot with halo ring, and outward-nudging external arrows.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.

## API reference

Public properties and callbacks on `SiteFooter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandHref` | `string?` | `null` | Text value controlling the component's brand href content. |
| `BrandName` | `string` | `"Arc"` | Brand name in the intro and copyright line. |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `IsNewsletterVisible` | `bool` | `true` | Shows the inline validated newsletter form in Columns variant. |
| `IsStatusVisible` | `bool` | `true` | Controls whether the component is in the status visible state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `NewsletterDescription` | `string` | `"One email a month. Unsubscribe anytime."` | Text value controlling the component's newsletter description content. |
| `NewsletterPlaceholder` | `string` | `"you@example.com"` | Placeholder text displayed while the input value is empty. |
| `NewsletterSubscribeLabel` | `string` | `"Subscribe"` | Text used for the newsletter subscribe label. |
| `NewsletterSubscribedLabel` | `string` | `"Subscribed"` | Text used for the newsletter subscribed label. |
| `NewsletterTitle` | `string` | `"Get the monthly release notes"` | Text value controlling the component's newsletter title content. |
| `ShowTopBorder` | `bool` | `true` | Controls whether the top border is visible. |
| `StatusHref` | `string?` | `null` | Text value controlling the component's status href content. |
| `StatusLabel` | `string` | `"All systems normal"` | Text used for the status label. |
| `StatusTone` | `SiteStatusTone` | `Success` | Success (green), Warning (amber), or Danger (red) dot with 3px halo. |
| `Tagline` | `string?` | `"Interface components that move with intent."` | Text value controlling the component's tagline content. |
| `Variant` | `SiteFooterVariant` | `Columns` | Columns (with newsletter), Minimal (two rows), or Logo (oversized fading arch). |
| `Year` | `int?` | `null` | Controls the year setting. |
| `Columns` | `IReadOnlyList<SiteFooterColumn>?` | `DefaultColumns (3)` | Product, Resources, and Company columns. |
| `LegalLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | Collection or structured legal links data consumed by the component. |
| `Links` | `IReadOnlyList<SiteFooterLink>?` | `null` | Collection or structured links data consumed by the component. |
| `SocialLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | Collection or structured social links data consumed by the component. |
| `OnNavigate` | `Action<SiteFooterNavigateEventArgs>?` | `null` | Invoked when the navigate event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<SiteFooter>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSubscribed` | `Action<string>?` | `null` | Invoked when the subscribed event occurs; inspect the delegate signature for its event payload. |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | Optional async handler (defaults to 900ms simulated subscribe). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SiteFooterColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Links` | `IReadOnlyList<SiteFooterLink>` | `—` | Collection data supplied by the consuming application. |

### `SiteFooterLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsExternal` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `SiteFooterNavigateEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Link` | `SiteFooterLink` | `—` | Structured data supplied by the consuming application. |
| `Kind` | `SiteFooterNavigationKind` | `—` | Structured data supplied by the consuming application. |

### `SiteFooterNavigationKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Brand` | `0` |  |
| `Column` | `1` |  |
| `Legal` | `2` |  |
| `Social` | `3` |  |
| `Status` | `4` |  |

### `SiteFooterVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Columns` | `0` | Link columns beside brand intro and inline newsletter signup, plus legal/status/social row. |
| `Minimal` | `1` | Quiet two-row layout: brand + single link row, then copyright + status + social. |
| `Logo` | `2` | Columns layout closing with an oversized, bottom-cropped, vertically fading Arc arch in brand gradient. |

### `SiteStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Success` | `0` |  |
| `Warning` | `1` |  |
| `Danger` | `2` |  |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteFooter.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
