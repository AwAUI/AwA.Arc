---
title: "Logo field"
summary: "A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo."
---

<Demo name="Logo field" />

## When to use

`LogoField` — A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

- Use when you need a customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.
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

- A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## API reference

Public properties and callbacks on `LogoField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Trusted by product-obsessed teams"` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Select any customer wordmark to read their verified impact metrics."` | Secondary heading displayed beneath the primary heading. |
| `Customers` | `IReadOnlyList<CustomerLogoStory>?` | `null` | Collection or structured customers data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CustomerLogoStory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Brand` | `string` | `—` | Text data supplied by the consuming application. |
| `Industry` | `string` | `—` | Text data supplied by the consuming application. |
| `MetricLift` | `string` | `—` | Text data supplied by the consuming application. |
| `Quote` | `string` | `—` | Text data supplied by the consuming application. |
| `Author` | `string` | `—` | Text data supplied by the consuming application. |
| `AccentHex` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Logo marquee](/arc/logo-marquee): A quiet, continuously moving row of marks with a pause control.
- [Studio perspectives](/arc/studio-perspectives): A testimonial stage that shows one large quote at a time with the person and their company, moving on by itself with a blur-and-rise change, progress bars, arrows and a pause button.
- [Stats band](/arc/stats-band): Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoField.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
