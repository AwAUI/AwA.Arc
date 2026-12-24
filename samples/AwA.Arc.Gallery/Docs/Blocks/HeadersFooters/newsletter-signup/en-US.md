---
title: "Newsletter signup"
summary: "An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front."
---

<Demo name="Newsletter signup" />

## When to use

`NewsletterSignup` — An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.

- Use when you need an email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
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

### Card variant

Self-contained 460px card with a cropped Margins issue-stack tray at the top and reader count below.

<Demo name="Card variant" />

### Form only

Hide both the publication stack and reader row for a focused single-column signup band.

<Demo name="Form only" />

### Narrow container

Stacks the email input and submit pill vertically at full width below 520px.

<Demo name="Narrow container" />

## Anatomy and states

`NewsletterSignup` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Faithful newsletter signup block matching official `uiarc.dev/components/blocks/newsletter-signup`: Inline and Card layouts, the `"Margins"` 3-card stacked issue deck (`Y = -12d`, `scale = 1 - 0.045d` on `Smooth 0.40s` springs) where subscribing drops Issue 149 addressed to the subscriber from `Y +56px` onto the front of the stack, capsule form with 360ms error shake (`0, -6, 5, -3, 1, 0`), 4-state pill button, async failure/retry flow, reader counter increment (`12,480 → 12,481, including you`), and reset ("Use a different email").
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Faithful newsletter signup block matching official `uiarc.dev/components/blocks/newsletter-signup`: Inline and Card layouts, the `"Margins"` 3-card stacked issue deck (`Y = -12d`, `scale = 1 - 0.045d` on `Smooth 0.40s` springs) where subscribing drops Issue 149 addressed to the subscriber from `Y +56px` onto the front of the stack, capsule form with 360ms error shake (`0, -6, 5, -3, 1, 0`), 4-state pill button, async failure/retry flow, reader counter increment (`12,480 → 12,481, including you`), and reset ("Use a different email").

## API reference

Public properties and callbacks on `NewsletterSignup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ButtonLabel` | `string` | `"Subscribe"` | Text used for the button label. |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `Description` | `string?` | `null` | Descriptive text explaining the content, state, or purpose of the component. |
| `Heading` | `string?` | `null` | Primary heading displayed by the component. |
| `IsPrivacyLinkVisible` | `bool` | `true` | Controls whether the component is in the privacy link visible state. |
| `IsPublicationVisible` | `bool` | `true` | Controls whether the component is in the publication visible state. |
| `IsReadersVisible` | `bool` | `true` | Controls whether the component is in the readers visible state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Placeholder` | `string` | `"you@company.com"` | Placeholder text displayed while the input value is empty. |
| `PrivacyLinkLabel` | `string` | `"Privacy policy"` | Text used for the privacy link label. |
| `PrivacyNote` | `string` | `"No tracking pixels. Unsubscribe with one click."` | Text value controlling the component's privacy note content. |
| `Publication` | `NewsletterPublication?` | `DefaultPublication (Margins)` | Margins issues 146–149 with procedural story thumbnails. |
| `ReaderCount` | `int` | `12480` | Displayed reader count; increments to +1 with ', including you' on signup. |
| `Subheading` | `string?` | `null` | Secondary heading displayed beneath the primary heading. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Variant` | `NewsletterVariant` | `Inline` | Inline (two-column with issue stack) or Card (460px card with top tray). |
| `OnReady` | `Action<NewsletterSignup>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSubscribed` | `Action<string>?` | `null` | Invoked when the subscribed event occurs; inspect the delegate signature for its event payload. |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | Optional async handler; throwing triggers 360ms shake and 'Try again'. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Phase` | `NewsletterPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `SubscribedEmail` | `string?` | `not extracted` | Read-only subscribed email state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `NewsletterIssueData` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Date` | `string` | `—` | Text data supplied by the consuming application. |
| `Subject` | `string` | `—` | Text data supplied by the consuming application. |
| `Stories` | `IReadOnlyList<NewsletterStory>` | `—` | Collection data supplied by the consuming application. |

### `NewsletterPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `Sending` | `1` |  |
| `Done` | `2` |  |

### `NewsletterPublication` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Upcoming` | `NewsletterIssueData` | `—` | Structured data supplied by the consuming application. |
| `Recent` | `IReadOnlyList<NewsletterIssueData>` | `—` | Collection data supplied by the consuming application. |

### `NewsletterStory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Minutes` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TileKey` | `string` | `—` | Text data supplied by the consuming application. |

### `NewsletterVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Inline` | `0` | Two-column editorial band with form on the left and stacked Margins issues + readers on the right. |
| `Card` | `1` | Self-contained 460px card with a cropped issue-stack preview tray on top and form below. |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/NewsletterSignup.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
