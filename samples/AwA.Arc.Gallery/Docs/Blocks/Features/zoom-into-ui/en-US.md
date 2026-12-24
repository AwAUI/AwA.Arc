---
title: "Zoom into UI"
summary: "A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level."
---

<Demo name="Zoom into UI" />

## When to use

`ZoomIntoUi` — A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level.

- Use when you need a scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level.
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

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ZoomIntoUi`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Zoom into every layer of the product"` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Move from the whole workspace down to a single revenue event."` | Secondary heading displayed beneath the primary heading. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Scroll story](/arc/scroll-story): A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.
- [Spotlight grid](/arc/spotlight-grid): Feature cards lit by one soft light that follows the pointer or the keyboard focus across the grid, warming the faces and lighting the borders it passes.
- [Feature bento](/arc/feature-bento): A bento grid of features in cards of different sizes, each with a small live drawing that moves only while on screen.
- [Comparison table](/arc/comparison-table): An us versus them table with a pinned header, a highlighted column and a stacked phone view.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ZoomIntoUi.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
