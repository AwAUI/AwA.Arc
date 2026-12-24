---
title: "Contact section"
summary: "A validated contact form that morphs into a confirmation, support channels, and office cards with local times."
---

<Demo name="Contact section" />

## When to use

`ContactSection` — A validated contact form that morphs into a confirmation, support channels, and office cards with local times.

- Use when you need a validated contact form that morphs into a confirmation, support channels, and office cards with local times.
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

- A validated contact form that morphs into a confirmation, support channels, and office cards with local times.
- Validated contact form (name, email, topic, message) morphing into a confirmation card on submit, paired with support channels and office cards with live local times.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ContactSection`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Talk with the Arc team"` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Average reply under two business hours for enterprise and support inquiries."` | Secondary heading displayed beneath the primary heading. |
| `Offices` | `IReadOnlyList<ContactOffice>?` | `null` | Collection or structured offices data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ContactOffice` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `City` | `string` | `—` | Text data supplied by the consuming application. |
| `Address` | `string` | `—` | Text data supplied by the consuming application. |
| `UtcOffsetHours` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Hours` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Changelog feed](/arc/changelog-feed): Release notes you can filter, open in place and scroll through month by month.
- [FAQ section](/arc/faq-section): FAQs as an accordion, a topic rail, or a searchable list that highlights matches.
- [Team showcase](/arc/team-showcase): A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.
- [Blog grid](/arc/blog-grid): A blog index with a featured post, a category filter, post cards, pagination and an in-place reader.
- [Manifesto scroll](/arc/manifesto-scroll): A manifesto in large display type whose words slide into place and illuminate as you scroll, lock sentence by sentence, and end with a signature that draws itself.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/ContactSection.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
