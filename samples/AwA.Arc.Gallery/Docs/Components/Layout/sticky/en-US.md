---
title: "Sticky"
summary: "Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation."
---

<Demo name="Live scrollable pinned section headers" />

## When to use

`Sticky` is a lightweight layout wrapper that pins its `Children` to the top or bottom edge of its scrolling ancestor (`position: sticky`) at a configurable `Offset` and `ZIndex`. It automatically observes the nearest ancestor `ScrollController` (or an explicit `ScrollController`) with zero component rebuilds while scrolling between threshold crossings, applying frosted backdrop blur and surface elevation (`ElevateWhenStuck`) the moment the element locks into place.

- **Pinned section headers in scrollable feeds**: keep release-note groups, contact letters, or category dividers pinned at the top until the next section pushes them away.
- **Sticky filter toolbars and summary headers**: keep search/filter controls accessible at `Offset="0"` (or offset beneath a top bar) across long dashboards.
- **Bottom sticky save and action bars**: pin unsaved-changes prompts or form action bars to the bottom edge using `Edge="StickyEdge.Bottom"`.

## When not to use

- **Elements that must never scroll with content at all**: place static headers or toolbars outside the [Scroll area](/arc/scroll-area) in a flex/grid shell instead.
- **Frozen table columns during horizontal scrolling**: `Sticky` detects vertical scroll thresholds along `Top` or `Bottom`; use [Table](/arc/table) or [Data grid](/arc/data-grid) for sticky headers and frozen columns in tabular data.
- **Page-wide reading progress and section links**: use [Toc progress](/arc/toc-progress) when you need an active-heading table of contents alongside tall articles.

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

Wrap the header or toolbar inside `Sticky` within a scrollable container. By default (`AutoObserveScroll="true"`), `Sticky` walks up the element tree to find the enclosing `ScrollController`; you can also pass `ScrollController` explicitly for deterministic wiring.

```xml
@using AwA.Arc

<ScrollArea Controller="_scroller" Class="h-80 rounded-panel border border-border">
    <Sticky Edge="StickyEdge.Top"
            Offset="0"
            ScrollController="_scroller"
            ElevateWhenStuck="true">
        <Div Class="px-4 py-2 text-xs font-semibold text-foreground">
            Release v2.5.0
        </Div>
    </Sticky>
    @* Scrollable section items *@
</ScrollArea>
```

```csharp
var header = new Sticky
{
    Edge = StickyEdge.Top,
    Offset = 0f,
    ZIndex = 20,
    ScrollController = scroller,
    ElevateWhenStuck = true,
    StuckChanged = stuck => Console.WriteLine($"Header stuck: {stuck}"),
    Children = [headerBar],
};
```

### Bottom sticky save bar

Set `Edge="StickyEdge.Bottom"` to anchor action bars to the bottom viewport edge while scrolling through long settings forms. You can also force elevated styling explicitly via `IsStuck="true"` (which is OR'd with automatic scroll detection).

<Demo name="Bottom sticky save bar" />

### Scroll detection, offset, and elevation

- **Automatic observation**: when `Enabled="true"`, `Sticky` listens to `ScrollController.Scrolled`, comparing `BoundingRect.Top <= containerRect.Top + Offset + 1.5f` (for `Top`) or `BoundingRect.Bottom >= containerRect.Bottom - Offset - 1.5f` (for `Bottom`). State updates occur only when the stuck boolean flips, firing `StuckChanged` with zero per-pixel rebuilds.
- **Frosted surface when stuck**: when `EffectiveIsStuck` and `ElevateWhenStuck` are both `true`, `Sticky` applies `backdrop-filter: blur(10px)`, `bg-surface/92`, `shadow-raised`, and a subtle `border-b` (or `border-t` for `Bottom`) border.
- **Temporarily disabling**: set `Enabled="false"` to remove `position: sticky` and drop stuck styling without unmounting children.

### Composition and shell properties

`Sticky` supports `Class` (merged onto the wrapper `Div`), `Rest` (forwarded unmatched attributes), `Ref`, and `Children`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Direct scroll pinning**: sticky positioning follows the native scroll offset directly at 60 fps with zero lag.
- **Elevation crossfade**: `box-shadow`, `background-color`, and `border-color` transition smoothly over `240ms` (`transition-[box-shadow,background-color,border-color] duration-[240ms]`) as the element crosses the pin threshold.

## Accessibility and keyboard

- `Sticky` preserves the natural DOM order of `Children`, keeping reading order and `Tab` focus order intact before, during, and after pinning.
- Exposes `data-sticky`, `data-stuck`, `data-edge`, and `data-offset` attributes on the wrapper for inspection and styling.
- When interactive controls sit inside a stuck top or bottom bar, ensure scrollable items beneath it have sufficient padding or `Offset` so focused elements are not obscured when scrolled into view.

## API reference

Public properties and callbacks on `Sticky`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Edge` | `StickyEdge` | `Top` | Scroll container edge to pin against (`Top` or `Bottom`). |
| `Offset` | `float` | `0` | Pin offset in logical pixels from the container/viewport edge. |
| `ZIndex` | `int` | `20` | CSS stacking `z-index` applied while `Enabled` is `true`. |
| `Enabled` | `bool` | `true` | Enables or temporarily disables sticky positioning. |
| `IsStuck` | `bool` | `false` | External stuck override OR'd with automatic scroll detection to control elevated styling. |
| `ElevateWhenStuck` | `bool` | `true` | Applies frosted blur (`10px`), `bg-surface/92`, `shadow-raised`, and edge border while stuck. |
| `ScrollController` | `ScrollController?` | `null` | Optional scroll controller to observe directly for stuck state detection. |
| `AutoObserveScroll` | `bool` | `true` | Automatically locates and observes the nearest ancestor `ScrollController` when `ScrollController` is `null`. |
| `StuckChanged` | `Action<bool>?` | `null` | Invoked when automatic scroll-driven stuck state changes. |
| `Children` | `NodeList?` | `null` | Content rendered inside the sticky wrapper. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `StickyEdge` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Top` | `0` | Pins content to the top edge of the scroll container (`position: sticky; top: ...`). |
| `Bottom` | `1` | Pins content to the bottom edge of the scroll container (`position: sticky; bottom: ...`). |

## Related

- [Scroll area](/arc/scroll-area): Styled scroll container providing the `ScrollController` observed by `Sticky`.
- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/Sticky.cs`
- NuGet package: `AwAUI.Arc`
