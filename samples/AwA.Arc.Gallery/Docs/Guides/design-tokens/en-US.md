---
title: "Design tokens"
summary: "Semantic OKLCH color ramps, 8 accent presets, elevation shadows, radii, and density scales."
---

<Demo name="Preview" />

## How Arc tokens work

Every `AwA.Arc` component reads semantic CSS variables injected onto `UIRoot` by `ArcTheme.Attach(root)`. Instead of hard-coding hex colors or fixed pixel heights, reference tokens via Tailwind utility classes (`bg-surface`, `text-foreground`, `border-border-subtle`, `rounded-control`) or CSS variables (`var(--arc-accent)`, `var(--arc-radius-control)`).

## Surface and foreground hierarchy

| Token | Utility | Role |
| --- | --- | --- |
| `--arc-background` | `bg-background` | Root page canvas beneath panels and sidebars |
| `--arc-surface` | `bg-surface` | Cards, popovers, dialogs, inputs, and secondary buttons |
| `--arc-surface-muted` | `bg-surface-muted` | Hover fills, table headers, subtle badges, and code pills |
| `--arc-foreground` | `text-foreground` | Primary headings, labels, and active navigation items |
| `--arc-text-secondary` | `text-secondary` | Body prose, supporting descriptions, and inactive links |
| `--arc-text-muted` | `text-muted` | Hints, placeholders, timestamps, and tertiary metadata |
| `--arc-border-subtle` | `border-border-subtle` | Hairline dividers and quiet card outlines |
| `--arc-border` | `border-border` | Interactive control borders and raised panels |
| `--arc-border-strong` | `border-border-strong` | Hover/focus emphasized outlines and separators |

## Accent presets

`ArcAccentPreset` ships 8 perceptually uniform OKLCH palettes generated automatically for both Light and Dark appearances:

```csharp
ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue));
// Also supports custom OKLCH seeds:
ArcTheme.Apply(t => t.AccentSeed(0.62, 0.19, 260));
```

## Density and control heights

Switching `ArcDensity` scales control heights globally without changing component markup:

| Size token | Default density | Compact density |
| --- | --- | --- |
| `--arc-control-sm` (`ControlSize.Small`) | `36px` | `28px` |
| `--arc-control-md` (`ControlSize.Medium`) | `44px` | `34px` |
| `--arc-control-lg` (`ControlSize.Large`) | `50px` | `40px` |

## Best practices

- Prefer semantic tokens (`bg-surface`, `text-danger`, `border-border-subtle`) over raw palette colors so dark mode and accent presets remain legible automatically.
- Pair `bg-surface-muted` with `text-secondary` or `text-foreground` for hover states rather than darkening with black overlays.
- Use `ArcPalette.Resolve(preset, isDark)` when custom `DrawingSurface` canvases need exact OKLCH-to-sRGB colors matching the active theme.
