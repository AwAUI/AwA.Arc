---
title: "Waterfall panel"
summary: "Multi-column masonry layout placing variable-height items into the shortest column."
---

<Demo name="Shortest-column masonry with 2D FLIP spring reflow" />

## When to use

`WaterfallPanel` distributes variable-height cards across equal-width columns using a greedy shortest-column placement algorithm (via `WaterfallItem.EstimatedHeight`), eliminating vertical row gaps without leaving whitespace underneath shorter cards. When `MinColumnWidth` is set, the panel automatically observes container width changes via `ArcLayoutWatch` and adapts its column count up to `Columns`, gliding cards smoothly into place with zero-rebuild 2D FLIP springs.

- **Editorial notes, changelogs, and testimonials**: stack text cards of varying length into tight, readable columns.
- **Image walls and design mood boards**: preserve each item's natural aspect ratio and height across 2–4 responsive columns.
- **Heterogeneous resource browsers**: display mixed-length summaries, previews, and metric cards that re-balance cleanly when filtered or resized.

## When not to use

- **Cards that span multiple grid columns**: use [Tile panel](/arc/tile-panel) for `2×1` or `2×2` bento spans.
- **Strict left-to-right row reading order**: masonry placement flows down columns rather than across rows; use a standard flex/grid layout or [Table](/arc/table) when horizontal reading order matters.
- **Endless looping viewport strips**: use [Cyclic panel](/arc/cyclic-panel) for fixed-slot carousels.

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

Supply `Items` (`IReadOnlyList<WaterfallItem>`) with stable `Id` keys and `EstimatedHeight` hints so `WaterfallPanel` balances columns accurately and animates reflows smoothly. When `Items` is `null`, `WaterfallPanel` falls back to distributing `Children` round-robin (`i % colCount`).

```xml
@using AwA.Arc

<WaterfallPanel Columns="3"
                MinColumnWidth="220"
                Gap="12"
                AnimateLayout="true"
                Items="_masonryCards" />
```

```csharp
var masonry = new WaterfallPanel
{
    Columns = 3,
    MinColumnWidth = 220f,
    Gap = 12f,
    AnimateLayout = true,
    Items =
    [
        new("n1", MakeNoteCard("Spring tokens", "CSS linear() curves pre-baked from RK4 damped oscillators."), 118),
        new("n2", MakeNoteCard("Zero reflection", "All components compile cleanly under .NET NativeAOT."), 84),
        new("n3", MakeNoteCard("Accessibility", "Roving tabindex, ARIA roles, and high-contrast focus rings."), 126),
        new("n4", MakeNoteCard("Theme ramps", "Perceptually uniform OKLCH lightness scales."), 86),
    ],
};
```

### Compact 2-column editorial notes

Set `Columns="2"` and a tighter `Gap` (`10f`) for release notes, testimonials, or concise documentation callouts.

<Demo name="Compact 2-column editorial notes" />

### Shortest-column balancing and responsive auto-columns

- **Greedy shortest-column placement**: for each `WaterfallItem`, `ShortestColumn(heights)` picks the column with the smallest accumulated height (`heights[col] += Math.Max(24.0, item.EstimatedHeight) + Gap`), breaking ties toward the leftmost column.
- **Responsive `MinColumnWidth`**: when `MinColumnWidth` is positive, `WaterfallPanel` computes `Math.Clamp((int)MathF.Floor((width + gap) / (minColWidth + gap)), 1, Columns)` whenever container width changes (`> 1` px delta), shrinking cleanly to 1 or 2 columns in narrow panels and expanding up to `Columns` on wide viewports.
- **Stable tracking keys**: each item wrapper uses `Key = item.Id` and registers with `LayoutFlipAnimator`, keeping 2D FLIP animations smooth even when items are filtered, reordered, or inserted.

### Composition and shell properties

`WaterfallPanel` supports `Class` (merged onto the root flex container), `Rest` (forwarded unmatched attributes), `Ref`, `Items`, and fallback `Children`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **2D FLIP spring reflow**: changing `Columns`, `Gap`, `Items`, or responsive column count triggers `LayoutFlipAnimator` (`BeginBuild` / `EndBuild`) to glide existing cards along 2D springs to their new columns and fade entering cards in without rebuilding inner child state.
- **Reduced / Off (or `AnimateLayout="false"`)**: cards jump straight to their updated columns without spatial motion.

## Accessibility and keyboard

- Items are grouped into vertical column containers (`data-slot="arc-waterfall-column"`), so screen-reader and `Tab` traversal flows top-to-bottom within each column from left to right. Keep cards self-contained and give interactive elements inside cards descriptive accessible labels.
- Exposes `data-columns` on the root element and `data-column` / `data-item-id` attributes on item wrappers.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus down each column sequentially through interactive controls inside cards. |
| `Enter` / `Space` | Activates focused buttons or links inside a masonry card. |

## API reference

Public properties on `WaterfallPanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `3` | Maximum (or fixed, when `MinColumnWidth` is `null`) number of masonry columns (`>= 1`). |
| `MinColumnWidth` | `float?` | `null` | Optional minimum column width in logical pixels; adapts column count automatically up to `Columns` when positive. |
| `Gap` | `float` | `12` | Horizontal column gap and vertical card spacing in logical pixels (`>= 0`). |
| `AnimateLayout` | `bool` | `true` | Enables zero-rebuild 2D FLIP spring reflow when columns, gap, or items change. |
| `Items` | `IReadOnlyList<WaterfallItem>?` | `null` | Items with `Id`, `Content`, and `EstimatedHeight` hints for shortest-column balancing. |
| `Children` | `NodeList?` | `null` | Fallback plain child nodes distributed round-robin across columns when `Items` is `null`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WaterfallItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable item key used for keyed reconciliation and 2D FLIP spring tracking. |
| `Content` | `Node` | `—` | Card node rendered inside the masonry column (`w-full min-w-0`). |
| `EstimatedHeight` | `double` | `140.0` | Height hint in logical pixels used by the greedy shortest-column placer (`>= 24.0` effective). |

## Related

- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index, and stuck elevation.

## Source

- `src/AwA.Arc.Primitives/Layout/WaterfallPanel.cs`
- NuGet package: `AwAUI.Arc`
