---
title: "FAQ section"
summary: "FAQs as an accordion, a topic rail, or a searchable list that highlights matches."
---

<Demo name="FAQ section" />

## When to use

`FaqSection` — FAQs as an accordion, a topic rail, or a searchable list that highlights matches.

- Use when you need FAQs as an accordion, a topic rail, or a searchable list that highlights matches.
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

## Anatomy and states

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

- **Responsive**: FAQ showcase with layout switcher (Accordion, Topic Rail, Searchable List), live search highlighting match count, and expandable Q&A items.

## API reference

Public properties and callbacks on `FaqSection`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Frequently asked questions"` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Everything you need to know about licensing, NativeAOT, theming, and support."` | Secondary heading displayed beneath the primary heading. |
| `Items` | `IReadOnlyList<FaqEntry>?` | `null` | Items rendered or managed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FaqEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Topic` | `string` | `—` | Text data supplied by the consuming application. |
| `Question` | `string` | `—` | Text data supplied by the consuming application. |
| `Answer` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Changelog feed](/arc/changelog-feed): Release notes you can filter, open in place and scroll through month by month.
- [Contact section](/arc/contact-section): A validated contact form that morphs into a confirmation, support channels, and office cards with local times.
- [Team showcase](/arc/team-showcase): A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.
- [Blog grid](/arc/blog-grid): A blog index with a featured post, a category filter, post cards, pagination and an in-place reader.
- [Manifesto scroll](/arc/manifesto-scroll): A manifesto in large display type whose words slide into place and illuminate as you scroll, lock sentence by sentence, and end with a signature that draws itself.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/FaqSection.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
