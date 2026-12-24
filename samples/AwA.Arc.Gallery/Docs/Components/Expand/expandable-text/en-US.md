---
title: "Expandable text"
summary: "Long copy preview with inline Show more / Show less expansion."
---

<Demo name="Default" />

## When to use

`ExpandableText` — Long copy preview with inline Show more / Show less expansion.

- Use when you need long copy preview with inline Show more / Show less expansion.
- **Progressive disclosure**: keep long FAQs, inspector panels, or verbose copy concise until the user requests details.
- **Split workspace layouts**: let power users resize sidebars, previews, and code panes to fit their screen.
- **Bounded scrolling regions**: contain tall lists or logs inside fixed-height panels without breaking outer page layout.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<ExpandableText PreviewLength="150"
                MoreLabel="Show more"
                LessLabel="Show less"
                Text="AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, and accessible primitives into a cohesive cross-platform UI kit." />
```

## Examples

### Custom Toggle Labels

Customize MoreLabel and LessLabel to match editorial or changelog copy.

<Demo name="Custom Toggle Labels" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Long-copy disclosure block that clamps smoothly to Lines lines with a soft bottom fade mask, springs cleanly to full height on Smooth (interruptible mid-flight), and morphs its Show more / Show less toggle with ArcBlurSwap and a spring-rotated chevron.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ExpandableText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `false` | Controls the default expanded behavior or state. |
| `Expanded` | `bool?` | `null` | Controls the expanded setting. |
| `IsFadeEnabled` | `bool` | `true` | Controls whether the component is in the fade enabled state. |
| `LessLabel` | `string` | `"Show less"` | Toggle label displayed while expanded. |
| `Lines` | `int` | `3` | Controls the lines setting. |
| `MoreLabel` | `string` | `"Show more"` | Toggle label displayed while collapsed. |
| `PreviewLength` | `int` | `160` | Character threshold beyond which text is truncated with an ellipsis. |
| `Text` | `string` | `""` | Full text content to display or truncate. |
| `ExpandedChanged` | `Action<bool>?` | `null` | Invoked after expanded changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/ExpandableText.cs`
- NuGet package: `AwAUI.Arc`
