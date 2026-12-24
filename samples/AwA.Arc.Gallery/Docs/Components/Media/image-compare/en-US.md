---
title: "Image compare"
summary: "Interactive draggable before/after split comparison frame with zero-rebuild CSS clip-path sliding and keyboard slider controls."
---

<Demo name="Before and after" />

## When to use

`ImageCompare` layers two full-frame visual panels (`Before` and `After`) in a single container and lets the user drag a vertical divider or press arrow keys to reveal how much of each version is visible. Because the `Before` panel is clipped imperatively via `clip-path`, dragging never re-layouts or rebuilds the child subtrees.

- **UI theme and design-system reviews**: compare a wireframe against a styled Arc surface, or inspect light and dark theme planes side by side in one frame.
- **Photo retouching and background removal**: let reviewers verify edge fidelity, lighting grades, or cut-outs between the original and processed renders.
- **Visual regression inspection**: pair an approved baseline capture with a new build render inside a QA dashboard.
- **Before/after hardware or architectural renders**: let visitors sweep across two aligned perspectives without opening separate tabs.

## When not to use

- **Browsing three or more slides or photos**: use [Carousel](/arc/carousel), which steps across a sequence rather than splitting two aligned layers.
- **Reviewing items one by one with keep/pass actions**: use [Card stack](/arc/card-stack).
- **Splitting live interactive application panes**: use [Resizable panels](/arc/resizable-panels) when the user needs to resize independent layout panes rather than clip two aligned images.
- **Comparing structured numbers or tabular diffs**: use [Table](/arc/table).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Give both `Before` and `After` identical dimensions and framing so dragging the divider reveals pixel-aligned differences:

```xml
@using AwA.Arc

<ImageCompare BeforeLabel="Wireframe"
              AfterLabel="Arc Surface"
              InitialPosition="0.52"
              Height="260"
              Before="@_wireframeNode"
              After="@_styledNode" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var compare = new ImageCompare
{
    BeforeLabel = "Original",
    AfterLabel = "Retouched",
    InitialPosition = 0.5,
    Height = 280f,
    Before = originalPreviewNode,
    After = retouchedPreviewNode,
};
```

## Examples

### Light vs Dark contrast check

Compare fixed light and dark theme planes side-by-side inside one split comparison frame.

<Demo name="Light vs Dark contrast check" />

## Anatomy and states

1. **After layer (`arc-image-compare-after`)**: fills the full frame beneath the divider (`inset-0`).
2. **Before layer (`arc-image-compare-before`)**: overlays the full frame and is clipped dynamically using `clip-path: inset(0 <rightInset>% 0 0)` based on the current ratio (`0.0–1.0`).
3. **Corner labels**: optional frosted pill badges (`BeforeLabel` top-left, `AfterLabel` top-right); set either to `""` to hide it.
4. **Divider & tactile grip (`arc-image-compare-handle`)**: vertical `2 px` raised hairline centered at the split percentage with a `36 px` (`size-9`) circular grip knob that scales slightly (`1.08×`) while captured by a pointer drag.

### Composition and shell properties

`ImageCompare` merges `Class` onto the root `slider` container via `ArcParts.Style` and forwards unmatched attributes (such as a custom `aria-label` overriding the default `"Comparison slider"`) through `Rest`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`ImageCompare` tracks the pointer 1:1 with imperative `clip-path` and `left` style overrides and applies a subtle `scale(1.08)` tactile expansion on the grip knob while dragging (`transition-transform`). Keyboard adjustments update the split ratio cleanly without lingering oscillation across all `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **Slider semantics**: the root container exposes `Role.Slider`, `TabIndex="0"`, `aria-label="Comparison slider"` (customizable via `Rest`), `aria-valuemin="0"`, `aria-valuemax="100"`, and live `aria-valuenow` updated as a rounded percentage during both dragging and keyboard adjustments.
- **Focus indicator**: displays a `focus-visible` ring (`focus-visible:ring-2 focus-visible:ring-focus-ring`) when navigated via keyboard.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves the divider left by `5%` (`-0.05`). |
| `ArrowRight` | Moves the divider right by `5%` (`+0.05`). |
| `Home` | Moves the divider to `0%` (reveals the `After` layer in full). |
| `End` | Moves the divider to `100%` (reveals the `Before` layer in full). |

## Responsive and performance notes

- **Zero-rebuild pointer dragging**: `PointerDragSession<double>` captures pointer input on the container and updates `clip-path`, `left`, `transform`, and `aria-valuenow` imperatively on `_beforeLayerRef`, `_dividerRef`, `_knobRef`, and `_containerRef`, keeping `BuildCount` constant throughout a drag.
- **Fluid width with fixed frame height**: the frame stretches to `w-full` and honors `Height` (minimum `80 px`).

## API reference

Public properties on `ImageCompare`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `After` | `Node?` | `null` | Full-frame underlying right-side content node. |
| `AfterLabel` | `string` | `"After"` | Top-right corner pill badge text for the `After` layer; pass empty string to hide. |
| `Before` | `Node?` | `null` | Left-side clipped content node layered over `After`. |
| `BeforeLabel` | `string` | `"Before"` | Top-left corner pill badge text for the `Before` layer; pass empty string to hide. |
| `Height` | `float` | `240` | Frame height in logical pixels (minimum `80`). |
| `InitialPosition` | `double` | `0.5` | Starting split ratio clamped between `0.0` (all `After`) and `1.0` (all `Before`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Carousel](/arc/carousel): Browse a sequence of peer slides with spring motion and dot indicators.
- [Resizable panels](/arc/resizable-panels): Split live interactive UI panes with draggable resize handles.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, panning, and layout modes.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with OCR sync and watermark layers.
- [Slider](/arc/slider): Single-value or range track slider without layered visual panels.

## Source

- `src/AwA.Arc.Extras/Media/ImageCompare.cs`
- NuGet package: `AwAUI.Arc`
