---
title: "Offices map"
summary: "A dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city."
---

<Demo name="Offices map" />

## When to use

`OfficesMap` — A dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city.

- Use when you need a dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city.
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

`OfficesMap` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `OfficesMap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Offices` | `IReadOnlyList<OfficePin>?` | `null` | Collection or structured offices data consumed by the component. |
| `OnReady` | `Action<OfficesMap>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveOfficeId` | `string` | `not extracted` | Read-only active office id state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `OfficePin` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `City` | `string` | `—` | Text data supplied by the consuming application. |
| `Country` | `string` | `—` | Text data supplied by the consuming application. |
| `Address` | `string` | `—` | Text data supplied by the consuming application. |
| `TeamFocus` | `string` | `—` | Text data supplied by the consuming application. |
| `Headcount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `UtcOffsetHours` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MapX` | `float` | `—` | Numeric value supplied by the consuming application. |
| `MapY` | `float` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Changelog feed](/arc/changelog-feed): Release notes you can filter, open in place and scroll through month by month.
- [FAQ section](/arc/faq-section): FAQs as an accordion, a topic rail, or a searchable list that highlights matches.
- [Contact section](/arc/contact-section): A validated contact form that morphs into a confirmation, support channels, and office cards with local times.
- [Team showcase](/arc/team-showcase): A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place.
- [Blog grid](/arc/blog-grid): A blog index with a featured post, a category filter, post cards, pagination and an in-place reader.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/OfficesMap.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
