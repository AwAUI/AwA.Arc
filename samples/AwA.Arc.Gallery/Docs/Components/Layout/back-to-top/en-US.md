---
title: "Back to top"
summary: "Floating return-to-top trigger that appears once scroll offset passes a threshold."
---

<Demo name="Live scroll feed, progress ring & spring return" />

## When to use

`BackToTop` monitors a `ScrollController` (or a manual `ScrollOffset`) and reveals a floating corner button once vertical scroll passes `Threshold` (200 logical pixels by default). Clicking it triggers an interruptible spring return to the top—or an immediate jump under reduced motion—and optionally paints a live circular scroll-progress ring around icon-only triggers.

- **Long feeds, logs, and activity streams**: let readers jump effortlessly back to the newest or top items after scrolling through dozens of entries.
- **Tall documentation and settings views**: keep a quick escape hatch anchored to a corner without taking up header or toolbar space.
- **Scroll progress feedback**: enable `ShowProgress="true"` with `ScrollController` to give readers an at-a-glance circular indicator of how far down the page they have scrolled.

## When not to use

- **Short views that fit in one screen**: when content cannot scroll past `Threshold`, the trigger stays hidden and adds unnecessary markup.
- **Jumping to specific headings or sections**: use [Toc progress](/arc/toc-progress) for section-by-section navigation on long articles.
- **Bottom-pinned chat threads**: conversations anchored to the latest bottom message scroll in the opposite direction.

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

Place `BackToTop` inside the positioning parent of your [Scroll area](/arc/scroll-area) (or set `Fixed="true"` to anchor it to the viewport) and pass the same `ScrollController` instance. Observing `ScrollController` directly updates visibility and the progress ring with zero parent component rebuilds during scrolling.

```xml
@using AwA.Arc

<Div Class="relative h-80 overflow-hidden rounded-panel border border-border">
    <ScrollArea Controller="_scroller" Class="h-full p-4">
        @* Tall scrollable content *@
    </ScrollArea>

    <BackToTop ScrollController="_scroller"
               Threshold="140"
               ShowProgress="true"
               SmoothScroll="true"
               Placement="BackToTopPlacement.BottomRight" />
</Div>
```

```csharp
var scroller = new ScrollController();

var trigger = new BackToTop
{
    ScrollController = scroller,
    Threshold = 140,
    ShowProgress = true,
    SmoothScroll = true,
    Placement = BackToTopPlacement.BottomRight,
    Size = ControlSize.Medium,
    OnScrollToTop = () => Console.WriteLine("Returned to top"),
};
```

### Corner placements & sizes

`Placement` anchors the button to `BottomRight` (default), `BottomLeft`, `TopRight`, or `TopLeft` (`bottom-4`/`top-4` and `right-4`/`left-4` via `z-30`). `Size` scales the icon-only circle (`32`, `40`, `44` px) or labeled pill (`h-8`, `h-10`, `h-11`). Supplying `Label` turns the circular button into a compact pill with an upward arrow and text label (note that the circular progress ring is only rendered for icon-only buttons).

<Demo name="Corner placements & sizes" />

### Manual offset and explicit visibility

- When `ScrollController` is omitted, bind `ScrollOffset` manually; `BackToTop` appears once `ScrollOffset >= Threshold`.
- Set `Visible="true"` or `Visible="false"` to override scroll-based visibility (useful for previews, onboarding tours, or custom reveal rules).
- Set `Fixed="true"` to use `position: fixed` against the viewport instead of `position: absolute` inside a relative container.

### Composition and shell properties

`BackToTop` supports `Class` (merged onto the button), `Rest` (forwarded unmatched attributes), and `Ref`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Reveal & hide**: transitions smoothly between `opacity-0 translate-y-2 scale-95` (`pointer-events-none`) and `opacity-100 translate-y-0 scale-100` (`pointer-events-auto`) with `arc-press-96` tactile press feedback.
- **Interruptible spring return**: when `SmoothScroll="true"` and `ArcThemeManager.MotionLevel == ArcMotionLevel.Full`, clicking animates `ScrollController` smoothly back to `0` using `ArcSpring.Smooth`. If the user scrolls manually with wheel, touch, or keyboard mid-flight, `_scrollMotion` detects the offset divergence (`> 2.5` px) and immediately yields control to the user.
- **Reduced / Off**: clicking jumps immediately to `0` via `scroller.JumpTo(scroller.OffsetX, 0.0)`.

## Accessibility and keyboard

- Renders a semantic `<button type="button">` with `aria-label` set to `Label` (or `"Back to top"` when omitted) and `Disabled = !shown` so hidden triggers are excluded from pointer input and tab navigation.
- The circular progress `DrawingSurface` is marked `aria-hidden="true"` so screen readers announce only the button action.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the button when visible. |
| `Enter` / `Space` | Activates the button, scrolling the container back to top and invoking `OnScrollToTop`. |

## API reference

Public properties and callbacks on `BackToTop`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ScrollController` | `ScrollController?` | `null` | Scroll controller observed directly with zero parent rebuilds during scrolling. |
| `ScrollOffset` | `double` | `0` | Manual vertical scroll offset in logical pixels when `ScrollController` is `null`. |
| `Threshold` | `double` | `200` | Scroll offset in logical pixels above which the button becomes visible. |
| `Visible` | `bool?` | `null` | Explicit visibility override; `null` computes visibility from offset vs `Threshold`. |
| `Placement` | `BackToTopPlacement` | `BottomRight` | Corner anchor (`BottomRight`, `BottomLeft`, `TopRight`, `TopLeft`). |
| `Fixed` | `bool` | `false` | Uses viewport `fixed` positioning when `true`; container `absolute` when `false`. |
| `Label` | `string?` | `null` | Optional short label rendered beside the arrow (turns the circle into a pill). |
| `ShowProgress` | `bool` | `false` | Renders a circular accent scroll-progress ring around icon-only buttons when bound to `ScrollController`. |
| `SmoothScroll` | `bool` | `true` | Enables interruptible `ArcSpring.Smooth` scroll-to-top under `Full` motion. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Button size scale (`Small`, `Medium`, `Large`). |
| `OnScrollToTop` | `Action?` | `null` | Callback invoked when the button is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered button element. |

## Supporting types

### `BackToTopPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `BottomRight` | `0` | Anchors the button to the bottom-right corner (`bottom-4 right-4`). |
| `BottomLeft` | `1` | Anchors the button to the bottom-left corner (`bottom-4 left-4`). |
| `TopRight` | `2` | Anchors the button to the top-right corner (`top-4 right-4`). |
| `TopLeft` | `3` | Anchors the button to the top-left corner (`top-4 left-4`). |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `32 × 32` px circle (or `h-8` pill when `Label` is set). |
| `Medium` | `1` | Standard `40 × 40` px circle (or `h-10` pill when `Label` is set). |
| `Large` | `2` | Prominent `44 × 44` px circle (or `h-11` pill when `Label` is set). |

## Related

- [Scroll area](/arc/scroll-area): Styled scroll container providing the `ScrollController` observed by `BackToTop`.
- [Toc progress](/arc/toc-progress): Reading progress and section-anchor navigator for long-form documentation.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index, and stuck elevation.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport overlay with Escape exit.

## Source

- `src/AwA.Arc.Primitives/Layout/BackToTop.cs`
- NuGet package: `AwAUI.Arc`
