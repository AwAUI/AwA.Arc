---
title: "Logo marquee"
summary: "A quiet, continuously moving row of marks with a pause control."
---

<Demo name="Logo marquee" />

## When to use

`LogoMarquee` — A quiet, continuously moving row of marks with a pause control.

- Use when you need a quiet, continuously moving row of marks with a pause control.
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

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Continuous horizontal row of customer wordmarks with Play/Pause toggle, hover pause, speed selector, soft edge masks, and zero-rebuild 60Hz+ seamless `translate3d` scrolling.

## API reference

Public properties and callbacks on `LogoMarquee`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"Powering modern engineering teams worldwide"` | Small leading text shown above the primary headline. |
| `Logos` | `IReadOnlyList<string>?` | `null` | Collection or structured logos data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Studio perspectives](/arc/studio-perspectives): A testimonial stage that shows one large quote at a time with the person and their company, moving on by itself with a blur-and-rise change, progress bars, arrows and a pause button.
- [Stats band](/arc/stats-band): Headline numbers that count up in view, each with a tiny visual that proves it and a context line on hover, plain or in a hairline grid.
- [Logo field](/arc/logo-field): A customer logo wall in brand colors that parts around the pointer, springs back into place, and opens a case study card from any logo.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoMarquee.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
