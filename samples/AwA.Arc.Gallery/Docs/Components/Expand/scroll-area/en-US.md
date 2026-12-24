---
title: "Scroll area"
summary: "Bounded overflow scroll viewport for vertical, horizontal or dual-axis content."
---

<Demo name="Vertical" />

## When to use

`ScrollArea` gives a bounded panel its own scrollable viewport backed by a stable `ScrollController` and optional progressive edge fade masks. The outer layout stays fixed in size while overflowing lists, horizontal card strips, or dual-axis payloads scroll smoothly inside.

- **Side panels and activity feeds**: keep an account timeline, changelog list, or order breakdown inside a fixed-height inspector while the rest of the workspace stays anchored.
- **Horizontal card or chip strips**: set `Orientation="ScrollOrientation.Horizontal"` for overflowing galleries, plan cards, or tag ribbons without expanding the page width.
- **Payloads and developer logs**: pair `MaxHeight` with edge fade masks so readers immediately see when more lines continue above or below the fold.
- **Programmatic scrolling**: pass an external `ScrollController` to jump to top/bottom or respond to `Scrolled` events without rebuilding child content.

## When not to use

- **Paging through slides one item at a time** with step indicators: use [Carousel](/arc/carousel).
- **Shortening a single long paragraph** with an inline toggle instead of a scrollbar: use [Expandable text](/arc/expandable-text).
- **Large sortable or column-aligned datasets**: use [Table](/arc/table) or [Data grid](/arc/data-grid) rather than placing thousands of unvirtualized rows inside a `ScrollArea`.
- **Hierarchical nested trees with expand/collapse keyboard navigation**: use [Tree view](/arc/tree-view).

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<ScrollArea MaxHeight="220px"
            Orientation="@ScrollOrientation.Vertical"
            FadeSizePx="24"
            class="w-full max-w-md border border-border bg-surface">
    <div class="flex flex-col divide-y divide-border-subtle">
        <div class="px-4 py-2.5 text-sm">v0.1.0 — Initial Arc component suite</div>
        <div class="px-4 py-2.5 text-sm">v0.1.1 — OKLCH accent generator &amp; 8 presets</div>
        <div class="px-4 py-2.5 text-sm">v0.1.2 — Spring press-scale &amp; ElasticSlider</div>
        <div class="px-4 py-2.5 text-sm">v0.1.3 — ResizablePanels &amp; ScrollArea edge fades</div>
    </div>
</ScrollArea>
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var scrollController = new ScrollController();

new ScrollArea
{
    MaxHeight = "220px",
    Orientation = ScrollOrientation.Vertical,
    ScrollController = scrollController,
    ShowFadeMask = true,
    FadeSizePx = 24,
    Class = "w-full max-w-md border border-border bg-surface",
    Children =
    [
        new Div
        {
            Class = "flex flex-col divide-y divide-border-subtle",
            Children =
            [
                new Div { Class = "px-4 py-2.5 text-sm", Children = [new Text("Oct 20 · Invoice INV-2026-0412 paid")] },
                new Div { Class = "px-4 py-2.5 text-sm", Children = [new Text("Oct 18 · Seat count raised from 40 to 48")] },
                new Div { Class = "px-4 py-2.5 text-sm", Children = [new Text("Oct 16 · Webhook endpoint updated")] },
            ],
        },
    ],
};
```

## Examples

### Horizontal Strip

Set `Orientation="ScrollOrientation.Horizontal"` for overflowing card rows, image strips, or filter bars; progressive left and right edge fades appear only along edges with hidden overflow.

<Demo name="Horizontal Strip" />

## Anatomy and states

### Anatomy

1. **Root frame** (`arc-scroll-area`): a `relative overflow-hidden rounded-panel` wrapper that also receives `MaxHeight` when specified.
2. **Scrollable viewport** (`data-slot="arc-scroll-area-viewport"`): a focusable (`tabindex="0"`) `Div` bound to `ScrollController` with axis overflow classes (`overflow-x-hidden overflow-y-auto`, `overflow-x-auto overflow-y-hidden`, or `overflow-auto`) and a `focus-visible` ring.
3. **Edge fade overlays** (`arc-scroll-area-fade-top`, `-bottom`, `-left`, `-right`): pointer-transparent `aria-hidden="true"` gradient masks (`var(--arc-surface)` to `transparent`) sized to `FadeSizePx` (clamped between `8` and `64 px`), rendered when `ShowFadeMask` is `true` for the active axes.

### Best practices

- Give `ScrollArea` a bounded size via `MaxHeight` or a constrained parent container; an unbounded viewport grows to fit its content and never overflows.
- Place `ScrollArea` on a `--arc-surface` container when `ShowFadeMask="true"` (or disable `ShowFadeMask="false"` on contrasting backgrounds).
- Avoid nesting two `ScrollArea` containers scrolling along the same axis, which causes wheel events to jump unexpectedly at boundaries.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Edge fade masks update opacity imperatively (`SetStyleOverride("opacity", ...)`) in response to `ScrollController.Scrolled` and post-layout measurements with zero VDOM rebuilds, smoothly scaling from `0` to `1` across `FadeSizePx` pixels of remaining scroll offset and transitioning via CSS `duration-150`.

## Accessibility and keyboard

- The scrollable viewport sets `tabindex="0"` with a `focus-visible` ring so keyboard users can focus and scroll overflowing regions directly; decorative edge fades set `aria-hidden="true"` and `pointer-events-none`.
- Provide a descriptive `aria-label` (via `Rest`) when the scroll region serves as an independent landmark or inspector feed.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus into or out of the scroll viewport |
| `ArrowUp` / `ArrowDown` | Scrolls vertical or dual-axis viewports |
| `ArrowLeft` / `ArrowRight` | Scrolls horizontal or dual-axis viewports |
| `PageUp` / `PageDown` / `Home` / `End` | Jumps by viewport page or scrolls to the start/end of the scrollable axis |

## API reference

Public properties and callbacks on `ScrollArea`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `FadeSizePx` | `int` | `24` | Fade mask depth in logical pixels (clamped between `8` and `64`). |
| `MaxHeight` | `string?` | `null` | Optional CSS `max-height` constraint applied to both root and viewport. |
| `Orientation` | `ScrollOrientation` | `ScrollOrientation.Vertical` | Scrollable axis configuration (`Vertical`, `Horizontal`, or `Both`). |
| `ScrollController` | `ScrollController?` | `null` | Optional external `ScrollController` for programmatic scrolling and offset observation. |
| `ShowFadeMask` | `bool` | `true` | Displays subtle progressive edge gradient masks when content overflows. |
| `Children` | `NodeList?` | `null` | Content rendered inside the scrollable viewport. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ScrollOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Vertical` | `0` | Scrolls vertically only (`overflow-y-auto overflow-x-hidden`). |
| `Horizontal` | `1` | Scrolls horizontally only (`overflow-x-auto overflow-y-hidden`). |
| `Both` | `2` | Allows both vertical and horizontal scrolling (`overflow-auto`). |

## Related

- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout; place a `ScrollArea` inside panes that can overflow.
- [Expandable text](/arc/expandable-text): Clamp a single paragraph to a few lines instead of scrolling it.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (`ExpandableClamp`) with fade mask and Read more toggle.
- [Carousel](/arc/carousel): Page through discrete slides one item at a time with indicators.
- [Table](/arc/table): Column-aligned tabular records with sorting and row selection.

## Source

- `src/AwA.Arc.Primitives/Expand/ScrollArea.cs`
- NuGet package: `AwAUI.Arc`
