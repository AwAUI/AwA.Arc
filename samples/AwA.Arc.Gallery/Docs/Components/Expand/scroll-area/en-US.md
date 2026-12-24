---
title: "Scroll area"
summary: "Bounded overflow scroll viewport for vertical, horizontal or dual-axis content."
---

<Demo name="Vertical" />

## When to use

`ScrollArea` — Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.

- Use when you need bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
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

<ScrollArea MaxHeight="220px" Orientation="@ScrollOrientation.Vertical" class="w-full max-w-md border border-border bg-surface">
    <div class="flex flex-col divide-y divide-border-subtle">
        <div class="px-4 py-2.5 text-sm">v0.1.0 — Initial Arc component suite</div>
        <div class="px-4 py-2.5 text-sm">v0.1.1 — OKLCH accent generator &amp; 8 presets</div>
        <div class="px-4 py-2.5 text-sm">v0.1.2 — Spring press-scale &amp; ElasticSlider</div>
    </div>
</ScrollArea>
```

## Examples

### Horizontal Strip

Set Orientation = ScrollOrientation.Horizontal for overflowing galleries and card strips.

<Demo name="Horizontal Strip" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Styled overflow scroll container backed by a stable ScrollController with optional zero-rebuild progressive scroll edge fade masks.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.

## API reference

Public properties and callbacks on `ScrollArea`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `FadeSizePx` | `int` | `24` | Fade mask depth in logical pixels (default 24). |
| `MaxHeight` | `string?` | `null` | Optional CSS max-height constraint applied to the root and viewport. |
| `Orientation` | `ScrollOrientation` | `Vertical` | Scrollable axis configuration: Vertical, Horizontal, or Both. |
| `ScrollController` | `ScrollController?` | `null` | Optional external ScrollController for programmatic scrolling. |
| `ShowFadeMask` | `bool` | `true` | Shows subtle progressive gradient masks on scrollable edges when overflow exists (default true, zero rebuilds on scroll). |
| `Children` | `NodeList?` | `null` | Content rendered inside the scrollable viewport. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ScrollOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Vertical` | `0` |  |
| `Horizontal` | `1` |  |
| `Both` | `2` |  |

## Related

- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](/arc/expandable-text): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/ScrollArea.cs`
- NuGet package: `AwAUI.Arc`
