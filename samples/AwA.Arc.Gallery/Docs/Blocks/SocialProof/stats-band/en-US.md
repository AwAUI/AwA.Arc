---
title: "Stats band"
summary: "Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid."
---

<Demo name="Stats band" />

## When to use

`StatsBand` — Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid.

- Use when you need headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid.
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

- Headline metrics strip with AnimatedCounter values, mini sparkline visuals per stat, a context line revealed on click/focus, and Plain vs Hairline Grid layout toggle.

## Accessibility and keyboard

- Headline metrics strip with AnimatedCounter values, mini sparkline visuals per stat, a context line revealed on click/focus, and Plain vs Hairline Grid layout toggle.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid.
- **Responsive**: Headline metrics strip with AnimatedCounter values, mini sparkline visuals per stat, a context line revealed on click/focus, and Plain vs Hairline Grid layout toggle.

## API reference

Public properties and callbacks on `StatsBand`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Proven at production scale"` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Click any stat to inspect its methodology and sparkline trajectory."` | Secondary heading displayed beneath the primary heading. |
| `Stats` | `IReadOnlyList<StatBandItem>?` | `null` | Collection or structured stats data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `StatBandItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Format` | `string` | `—` | Text data supplied by the consuming application. |
| `Prefix` | `string?` | `—` | Text data supplied by the consuming application. |
| `Suffix` | `string?` | `—` | Text data supplied by the consuming application. |
| `Delta` | `string` | `—` | Text data supplied by the consuming application. |
| `ContextLine` | `string` | `—` | Text data supplied by the consuming application. |
| `Trend` | `double[]` | `—` | Collection data supplied by the consuming application. |

## Related

- [Logo marquee](/arc/logo-marquee): A quiet, continuously moving row of marks with a pause control.
- [Studio perspectives](/arc/studio-perspectives): A testimonial stage that shows one large quote at a time with the person and their company, moving on by itself with a blur-and-rise change, progress bars, arrows and a pause button.
- [Logo field](/arc/logo-field): A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/StatsBand.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
