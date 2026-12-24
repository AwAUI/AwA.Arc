---
title: "Team showcase"
summary: "A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place."
---

<Demo name="Team showcase" />

## When to use

`TeamShowcase` — A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.

- Use when you need a team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.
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

## Accessibility and keyboard

- A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.
- Team gallery with department filter pills, portrait avatar cards with click/focus bio reveal, and live team headcount summary.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.

## API reference

Public properties and callbacks on `TeamShowcase`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Meet the people behind Arc"` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Click any portrait card to read their bio and focus area."` | Secondary heading displayed beneath the primary heading. |
| `Members` | `IReadOnlyList<TeamMemberProfile>?` | `null` | Collection or structured members data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Online` | `1` |  |
| `Away` | `2` |  |
| `Busy` | `3` |  |
| `Offline` | `4` |  |

### `TeamMemberProfile` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |
| `Department` | `string` | `—` | Text data supplied by the consuming application. |
| `Location` | `string` | `—` | Text data supplied by the consuming application. |
| `Bio` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `PresenceStatus` | `—` | Structured data supplied by the consuming application. |

## Related

- [Changelog feed](/arc/changelog-feed): Release notes you can filter, open in place and scroll through month by month.
- [FAQ section](/arc/faq-section): FAQs as an accordion, a topic rail, or a searchable list that highlights matches.
- [Contact section](/arc/contact-section): A validated contact form that morphs into a confirmation, support channels, and office cards with local times.
- [Blog grid](/arc/blog-grid): A blog index with a featured post, a category filter, post cards, pagination and an in-place reader.
- [Manifesto scroll](/arc/manifesto-scroll): A manifesto in large display type whose words slide into place and illuminate as you scroll, lock sentence by sentence, and end with a signature that draws itself.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/TeamShowcase.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
