---
title: "Aurora hero"
summary: "A full-screen hero where rising aurora light illuminates the headline and catches the glass rim of a product window whose live triage list routes incoming issues to teams as you watch."
---

<Demo name="Aurora hero" />

## When to use

`AuroraHero` — A full-screen hero where rising aurora light illuminates the headline and catches the glass rim of a product window whose live triage list routes incoming issues to teams as you watch.

- Use when you need a full-screen hero where rising aurora light illuminates the headline and catches the glass rim of a product window whose live triage list routes incoming issues to teams as you watch.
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

- Full-bleed hero over an animated ArcGradientMesh aurora backdrop with headline, CTAs, and a glass product triage window routing live incoming issues to teams.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `AuroraHero`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"INTRODUCING ARC TRIAGE"` | Small leading text shown above the primary headline. |
| `Headline` | `string` | `"Route every issue before your team wakes up"` | Primary headline copy displayed by the component. |
| `Subheadline` | `string` | `"Aurora-lit clarity for product engineering: classify, assign, and verify incoming reports in milliseconds."` | Secondary headline copy displayed beneath the primary headline. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Hero section](/arc/hero-section): Three full screen SaaS heroes: a live dashboard rising from the bottom edge over a drifting mesh, a workflow graph that routes sample events node by node, and editorial type over a mesh gradient.
- [Hero signup](/arc/hero-signup): A landing hero with a large headline and an email field that validates, sends and confirms in place, over a quiet dot field with a row of faces as proof.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/AuroraHero.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
