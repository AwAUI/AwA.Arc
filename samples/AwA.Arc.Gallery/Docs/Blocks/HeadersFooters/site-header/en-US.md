---
title: "Site header"
summary: "A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet."
---

<Demo name="Site header" />

## When to use

`SiteHeader` — A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.

- Use when you need a sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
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

### Simple · Custom brand & links

Minimal top bar with custom brand name, three flat links, and primary CTA.

<Demo name="Simple · Custom brand & links" />

### Events

Subscribe to OnNavigate to handle brand clicks, panel destinations, featured cards, and actions.

<Demo name="Events" />

### Narrow container

Below 760px the navigation collapses into a 40×40 menu toggle that reveals the accordion sheet.

<Demo name="Narrow container" />

## Anatomy and states

`SiteHeader` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- Faithful marketing site header matching official `uiarc.dev/components/blocks/site-header`: Mega, Simple, and Centered layouts, scroll-hysteresis solid background transition, spring-gliding hover pill (`GLIDE 0.30s`), morphing active indicator (`MORPH 0.42s`), spring-height mega panel (`GROW 0.44s` / `SHRINK 0.34s`) with 70ms hover intent & 180ms leave grace and directional horizontal face slide (`SLIDE 0.40s`), featured 16:10 facade card, and responsive collapsible mobile sheet with staggered rows.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-current`, `aria-expanded`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- **Responsive**: Faithful marketing site header matching official `uiarc.dev/components/blocks/site-header`: Mega, Simple, and Centered layouts, scroll-hysteresis solid background transition, spring-gliding hover pill (`GLIDE 0.30s`), morphing active indicator (`MORPH 0.42s`), spring-height mega panel (`GROW 0.44s` / `SHRINK 0.34s`) with 70ms hover intent & 180ms leave grace and directional horizontal face slide (`SLIDE 0.40s`), featured 16:10 facade card, and responsive collapsible mobile sheet with staggered rows.

## API reference

Public properties and callbacks on `SiteHeader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandHref` | `string?` | `null` | Text value controlling the component's brand href content. |
| `BrandName` | `string` | `"Arc"` | Brand name beside the Arc arch mark. |
| `CompactLayout` | `bool` | `false` | Collapses links into the mobile Menu/X accordion sheet. |
| `InitialCurrent` | `string?` | `null` | Text value controlling the component's initial current content. |
| `IsPrimaryActionVisible` | `bool` | `true` | Controls whether the component is in the primary action visible state. |
| `IsSecondaryActionVisible` | `bool` | `true` | Controls whether the component is in the secondary action visible state. |
| `IsSticky` | `bool` | `true` | Controls whether the component is in the sticky state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `PrimaryActionHref` | `string?` | `null` | Text value controlling the component's primary action href content. |
| `PrimaryActionLabel` | `string` | `"Get Arc"` | Primary action label on the right. |
| `PrimaryCta` | `string?` | `null` | Legacy alias for PrimaryActionLabel. |
| `ScrollThreshold` | `double` | `8` | Controls the scroll threshold setting. |
| `SecondaryActionHref` | `string?` | `null` | Text value controlling the component's secondary action href content. |
| `SecondaryActionLabel` | `string` | `"Sign in"` | Secondary action label (wide layout). |
| `ShowShadowWhenSolid` | `bool` | `true` | Controls whether the shadow when solid is visible. |
| `Variant` | `SiteHeaderVariant` | `Mega` | Mega (spring panels), Simple (flat links), or Centered (pill nav). |
| `Items` | `IReadOnlyList<SiteHeaderItem>?` | `DefaultItems (4)` | Top-level items with optional mega-panel links and 16:10 feature card. |
| `OnCurrentChange` | `Action<string>?` | `null` | Invoked after current changes; inspect the delegate signature for the updated value or event payload. |
| `OnNavigate` | `Action<SiteHeaderNavigateEventArgs>?` | `null` | Raised on brand, nav item, panel link, feature card, or action click. |
| `OnReady` | `Action<SiteHeader>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Current` | `string?` | `not extracted` | Read-only current state exposed by the component. |
| `IsMenuOpen` | `bool` | `not extracted` | Read-only is menu open state exposed by the component. |
| `IsScrolled` | `bool` | `not extracted` | Read-only is scrolled state exposed by the component. |
| `OpenItemValue` | `string?` | `not extracted` | Read-only open item value state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SiteHeaderFeature` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `ShowFacadeArtwork` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `SiteHeaderItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `Links` | `IReadOnlyList<SiteHeaderLink>?` | `—` | Collection data supplied by the consuming application. |
| `Feature` | `SiteHeaderFeature?` | `—` | Structured data supplied by the consuming application. |

### `SiteHeaderLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |

### `SiteHeaderNavigateEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `Section` | `string?` | `—` | Text data supplied by the consuming application. |
| `Kind` | `SiteHeaderNavigationKind` | `—` | Structured data supplied by the consuming application. |

### `SiteHeaderNavigationKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Item` | `0` |  |
| `PanelLink` | `1` |  |
| `Feature` | `2` |  |
| `Brand` | `3` |  |
| `PrimaryAction` | `4` |  |
| `SecondaryAction` | `5` |  |

### `SiteHeaderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Mega` | `0` | Left brand, nav items with spring-height mega panels and gliding hover/active indicators, right actions. |
| `Simple` | `1` | Left brand, flat navigation links with gliding hover pill and active underline, right actions. |
| `Centered` | `2` | Three-column grid with centered pill navigation container and morphing active pill. |

## Related

- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteHeader.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
