---
title: "Tile panel"
summary: "Bento dashboard grid supporting per-tile column and row spans."
---

<Demo name="Dense bento dashboard with 2D FLIP spring reflow" />

## When to use

`TilePanel` arranges heterogeneous cards into a configurable multi-column CSS grid where each `TileItem` can span multiple columns (`ColumnSpan`) and rows (`RowSpan`). With `Dense="true"` (`grid-auto-flow: dense`), smaller `1×1` tiles automatically fill gaps left by larger `2×2` or `2×1` hero tiles, and when columns, spans, or tile collections change, a zero-rebuild 2D FLIP spring animator glides tiles smoothly into their new positions.

- **Bento analytics dashboards**: emphasize key KPIs, live charts, or service topologies in `2×2` or `2×1` hero tiles surrounded by compact `1×1` metric cards.
- **Start screens and command launchers**: pair compact `RowHeight` and `Gap` values with mixed-width shortcut tiles.
- **Feature showcases and media galleries**: highlight featured cards with wider spans while packing secondary items tightly without manual coordinate math.

## When not to use

- **Variable-height cards without fixed grid row spans**: use [Waterfall panel](/arc/waterfall-panel) when cards have free-form heights and should stack into the shortest masonry column.
- **Seamless looping carousels**: use [Cyclic panel](/arc/cyclic-panel) for fixed-slot wrap-around strips.
- **Tabular datasets with sorting, filtering, or inline editing**: use [Table](/arc/table) or [Data grid](/arc/data-grid).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Pass `Tiles` (`IReadOnlyList<TileItem>`) with stable `Id` keys (used to track 2D FLIP transitions across layout changes), `ColumnSpan`, and `RowSpan`. If `Tiles` is `null`, `TilePanel` falls back to `Children` and renders each child as a `1×1` tile.

```xml
@using AwA.Arc

<TilePanel Columns="4"
           RowHeight="84"
           Gap="12"
           Dense="true"
           AnimateLayout="true"
           Tiles="_dashboardTiles" />
```

```csharp
var panel = new TilePanel
{
    Columns = 4,
    RowHeight = 76f,
    Gap = 12f,
    Dense = true,
    AnimateLayout = true,
    Tiles =
    [
        new("hero", heroCard, ColumnSpan: 2, RowSpan: 2),
        new("cpu", cpuCard),
        new("mem", memoryCard),
        new("net", networkCard, ColumnSpan: 2),
    ],
};
```

### Compact 3-column command tiles

Reduce `Columns`, `RowHeight`, and `Gap` to build dense command launchers or navigation grids where selected shortcuts span two columns.

<Demo name="Compact 3-column command tiles" />

### Dense packing and span clamping

- **Span clamping**: each tile's `ColumnSpan` is clamped to `[1, Columns]` (`Math.Clamp(tile.ColumnSpan, 1, cols)`), so wide tiles never overflow narrow grids, and `RowSpan` is clamped to `>= 1`.
- **Dense vs row flow**: `Dense="true"` (default) emits `grid-auto-flow: dense`, allowing later `1×1` tiles to backfill earlier gaps; setting `Dense="false"` emits `grid-auto-flow: row` to preserve strict source order.
- **Auto-sizing rows**: rows use `grid-auto-rows: minmax({RowHeight}px, auto)` (`RowHeight >= 32` px), ensuring cards grow taller if inner text wraps while keeping a consistent baseline height.

### Composition and shell properties

`TilePanel` supports `Class` (merged onto the grid container), `Rest` (forwarded unmatched attributes), `Ref`, `Tiles`, and fallback `Children`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **2D FLIP spring reflow**: `LayoutFlipAnimator` records previous tile coordinates before layout updates (`BeginBuild`), measures new positions after layout (`EndBuild`), and animates X/Y deltas smoothly on springs with entering items fading in cleanly—zero per-frame VDOM rebuilds.
- **Reduced / Off (or `AnimateLayout="false"`)**: layout changes snap directly to their new grid tracks without spatial flight.

## Accessibility and keyboard

- `TilePanel` preserves the logical DOM order of `Tiles` (or `Children`) for screen-reader reading order and `Tab` traversal; keep interactive controls inside tiles focusable with clear accessible labels.
- Note that when `Dense="true"` backfills earlier gaps visually, the visual order may differ slightly from DOM order; set `Dense="false"` if strict top-to-bottom, left-to-right visual-to-DOM alignment is required.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus sequentially through interactive controls inside tiles. |
| `Enter` / `Space` | Activates focused buttons or links placed inside a tile. |

## API reference

Public properties on `TilePanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `4` | Number of equal-width grid columns (`>= 1`). |
| `RowHeight` | `float` | `104` | Minimum base row height in logical pixels (`>= 32`). |
| `Gap` | `float` | `12` | Horizontal and vertical gap between tiles in logical pixels (`>= 0`). |
| `Dense` | `bool` | `true` | Uses `grid-auto-flow: dense` when `true` to fill gaps; `grid-auto-flow: row` when `false`. |
| `AnimateLayout` | `bool` | `true` | Enables zero-rebuild 2D FLIP spring reflow when columns, spans, or tiles change. |
| `Tiles` | `IReadOnlyList<TileItem>?` | `null` | Structured tiles with `Id`, `Content`, `ColumnSpan`, and `RowSpan`. |
| `Children` | `NodeList?` | `null` | Fallback plain child nodes (each rendered as a `1×1` tile when `Tiles` is `null`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the grid container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TileItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable tile key used by the 2D FLIP animator to track position changes across reflows. |
| `Content` | `Node` | `—` | UI node rendered inside the tile cell (`flex flex-col min-w-0 min-h-0`). |
| `ColumnSpan` | `int` | `1` | Number of grid columns spanned (clamped to `[1, Columns]`). |
| `RowSpan` | `int` | `1` | Number of grid rows spanned (`>= 1`). |

## Related

- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.
- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index, and stuck elevation.

## Source

- `src/AwA.Arc.Primitives/Layout/TilePanel.cs`
- NuGet package: `AwAUI.Arc`
