---
title: "Tile panel"
summary: "Bento dashboard grid supporting per-tile column and row spans."
---

<Demo name="Dense bento dashboard with 2D FLIP spring reflow" />

## When to use

`TilePanel` — Bento dashboard grid supporting per-tile column and row spans.

- Use when you need bento dashboard grid supporting per-tile column and row spans.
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

### Compact 3-column command tiles

Pair smaller RowHeight and Gap for start-screen shortcut launchers.

<Demo name="Compact 3-column command tiles" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Bento / dashboard tile grid panel arranging children or TileItem cards across a configurable column grid with dense packing (`grid-auto-flow: dense`), per-tile column/row spans, and zero-rebuild 2D FLIP spring reflow on layout changes.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Bento / dashboard tile grid panel arranging children or TileItem cards across a configurable column grid with dense packing (`grid-auto-flow: dense`), per-tile column/row spans, and zero-rebuild 2D FLIP spring reflow on layout changes.

## API reference

Public properties and callbacks on `TilePanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateLayout` | `bool` | `true` | Enables smooth 2D FLIP spring animation when columns, spans, or tiles change (default true). |
| `Columns` | `int` | `4` | Total grid columns. |
| `Dense` | `bool` | `true` | Enables dense CSS grid packing (`grid-auto-flow: dense`) to fill gaps left by multi-span tiles (default true). |
| `Gap` | `float` | `12` | Gap in logical pixels between tiles (default 12). |
| `RowHeight` | `float` | `104` | Base row height in logical pixels (default 104). |
| `Tiles` | `IReadOnlyList<TileItem>?` | `null` | Tiles with ColumnSpan and RowSpan. |
| `Children` | `NodeList?` | `null` | Fallback plain child nodes (each treated as a 1×1 tile when Tiles is null). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the grid container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TileItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Content` | `Node` | `—` | Structured data supplied by the consuming application. |
| `ColumnSpan` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RowSpan` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/TilePanel.cs`
- NuGet package: `AwAUI.Arc`
