---
title: "Waterfall panel"
summary: "Multi-column masonry layout placing variable-height items into the shortest column."
---

<Demo name="Shortest-column masonry with 2D FLIP spring reflow" />

## When to use

`WaterfallPanel` — Multi-column masonry layout placing variable-height items into the shortest column.

- Use when you need multi-column masonry layout placing variable-height items into the shortest column.
- **Dashboard and gallery grids**: organize heterogeneous cards into balanced bento tiles or variable-height masonry columns.
- **Long-scroll navigation helpers**: pin contextual headers or offer quick return-to-top actions on tall pages.
- **Immersive focus views**: expand complex charts, code, or previews into full-viewport overlays with Escape dismissal.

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

## Examples

### Compact 2-column editorial notes

Ideal for release notes, testimonials, or design inspiration boards.

<Demo name="Compact 2-column editorial notes" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Masonry / waterfall layout panel that distributes items greedily into the shortest column to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns (MinColumnWidth) and zero-rebuild 2D FLIP spring reflow on layout changes.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Multi-column masonry layout placing variable-height items into the shortest column.
- Masonry / waterfall layout panel that distributes items greedily into the shortest column to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns (MinColumnWidth) and zero-rebuild 2D FLIP spring reflow on layout changes.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Multi-column masonry layout placing variable-height items into the shortest column.
- **Responsive**: Masonry / waterfall layout panel that distributes items greedily into the shortest column to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns (MinColumnWidth) and zero-rebuild 2D FLIP spring reflow on layout changes.

## API reference

Public properties and callbacks on `WaterfallPanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateLayout` | `bool` | `true` | Smooth 2D FLIP spring reflow with zero per-frame rebuilds. |
| `Columns` | `int` | `3` | Maximum (or fixed, when MinColumnWidth is null) number of masonry columns (default 3). |
| `Gap` | `float` | `12` | Spacing between columns and stacked items. |
| `MinColumnWidth` | `float?` | `null` | Optional minimum column width in logical pixels. When positive, the panel automatically adapts its column count to the available container width up to Columns. |
| `Items` | `IReadOnlyList<WaterfallItem>?` | `null` | Items with EstimatedHeight hints for shortest-column balancing. |
| `Children` | `NodeList?` | `null` | Fallback plain child nodes distributed round-robin when Items is null. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WaterfallItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Content` | `Node` | `—` | Structured data supplied by the consuming application. |
| `EstimatedHeight` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.

## Source

- `src/AwA.Arc.Primitives/Layout/WaterfallPanel.cs`
- NuGet package: `AwAUI.Arc`
