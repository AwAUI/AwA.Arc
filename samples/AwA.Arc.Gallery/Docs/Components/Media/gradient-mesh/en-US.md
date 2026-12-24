---
title: "Gradient mesh"
summary: "Interactive linear-light mesh gradient surface with draggable points, Lissajous drift, film grain and CSS/PNG export."
---

<Demo name="Preview" />

## When to use

`GradientMesh` — Interactive linear-light mesh gradient surface with draggable points, Lissajous drift, film grain and CSS/PNG export.

- Use when you need interactive linear-light mesh gradient surface with draggable points, Lissajous drift, film grain and CSS/PNG export.
- **Asset inspection and comparison**: browse slide decks, multi-page documents, before/after renders, or annotated scans.
- **Codes and scanning workflows**: render crisp QR codes, linear barcodes, Data Matrix symbols, or capture HID scanner bursts.
- **Visual surfaces and branding**: layer subtle linear-light mesh gradients behind hero headers and showcase cards.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.GradientMesh` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.GradientMesh
```

```csharp
ArcTheme.Register();
AwA.Arc.GradientMesh.ArcGradientMeshControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Background mode

Mode="Background" fills its container edge-to-edge with no handles, border, or inspector, ignores pointer input, hides from assistive technology, and morphs points smoothly in OKLab when you switch palettes.

<Demo name="Background mode" />

### Curated presets & live export

Explore all eight official curated color schemes (Warm Editorial, Aurora, Sunset, Ocean, Velvet, Botanical Silk, Kyoto Dawn, Cobalt Atelier) with OKLab slot morphing, interactive handle sculpting, and live CSS & 24-bit RGB PNG export inspection.

<Demo name="Curated presets & live export" />

## Anatomy and states

Use GradientMesh for creative theme studios, hero banners, and state-reactive ambient surfaces. Keep Points between 3 and 6 well-separated lobes so linear-light blends stay luminous, and adapt Background palettes to light and dark modes for legible foreground copy.

`GradientMesh` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Renders smoothstep elliptical radial lobes in linear light over BaseColor with deterministic 1:1 film grain, critically-damped springs, OKLab color chases, seamless 20-second Lissajous drift, draggable 44px handles, dashed reach ellipse, canvas onboarding hint, floating frosted-glass inspector with HSV/Hex custom picker, and CSS/PNG export.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `img`, `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-hidden`, `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Performance**: Interactive linear-light mesh gradient editor and live background renderer matching `AwA.Arc.GradientMesh` 1:1.
- **Performance**: Renders smoothstep elliptical radial lobes in linear light over BaseColor with deterministic 1:1 film grain, critically-damped springs, OKLab color chases, seamless 20-second Lissajous drift, draggable 44px handles, dashed reach ellipse, canvas onboarding hint, floating frosted-glass inspector with HSV/Hex custom picker, and CSS/PNG export.

## API reference

Public properties and callbacks on `GradientMesh`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `Theme Accent` | Color used for the selection ring on active point handles and swatches. |
| `BaseColor` | `Color` | `#F8EFE4` | Base background color painted behind all radial lobes. |
| `Grain` | `double` | `0.3` | Deterministic triangular-PDF film grain intensity from 0 (none) to 1 (strongest). |
| `Height` | `float` | `0` | Height of the component or drawing surface, in device-independent units. |
| `Hint` | `string` | `"Drag a point to move it. Double click to add one."` | Text value controlling the component's hint content. |
| `IsAnimated` | `bool` | `true` | Controls whether the component is in the animated state. |
| `IsPaused` | `bool` | `false` | Controls whether the component is in the paused state. |
| `Label` | `string` | `"Gradient mesh"` | Visible label text rendered by the control. |
| `MaxPoints` | `int` | `8` | Maximum number of points allowed in the mesh, clamped between 2 and 8. |
| `Mode` | `GradientMeshMode` | `Editor` | Interactive Editor with draggable handles & floating glass inspector, or edge-to-edge Background mode. |
| `ReduceTransparency` | `bool` | `false` | Controls the reduce transparency behavior or state. |
| `SelectedPointIndex` | `int?` | `0` | Selected point index (0..N-1) or -1 to target BaseColor. |
| `Speed` | `double` | `1` | Controls the speed setting. |
| `Width` | `float` | `0` | Width of the component or drawing surface, in device-independent units. |
| `Palette` | `IReadOnlyList<GradientMeshSwatch>?` | `9 default swatches` | Named color swatches offered in the inspector bar (Vermillion through Cream). |
| `Points` | `IReadOnlyList<GradientMeshPoint>?` | `5 default points` | Ordered bottom-to-top color lobes (Ink, Iris, Vermillion, Apricot, Rose) blended in linear light. |
| `OnChanged` | `Action<GradientMeshValue>?` | `null` | Invoked when the changed event occurs; inspect the delegate signature for its event payload. |
| `OnExported` | `Action<GradientMeshExportFormat, string, byte[]>?` | `null` | Invoked when the exported event occurs; inspect the delegate signature for its event payload. |
| `SelectedPointIndexChanged` | `Action<int>?` | `null` | Invoked after selected point index changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentPhase` | `double` | `not extracted` | Read-only current phase state exposed by the component. |
| `CurrentSelectedIndex` | `int` | `not extracted` | Read-only current selected index state exposed by the component. |
| `HasEdited` | `bool` | `not extracted` | Read-only has edited state exposed by the component. |
| `HoveredPointIndex` | `int` | `not extracted` | Read-only hovered point index state exposed by the component. |
| `IsColorPickerOpen` | `bool` | `not extracted` | Read-only is color picker open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Most recent screen-reader announcement string. |

## Supporting types

### `GradientMeshExportFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Css` | `0` |  |
| `Png` | `1` |  |

### `GradientMeshMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Editor` | `0` | Interactive editor with draggable point handles, floating frosted-glass inspector, canvas hint, and CSS/PNG export. |
| `Background` | `1` | Pure live ambient mesh gradient filling its surface edge-to-edge without handles, inspector, or chrome. |

### `GradientMeshPoint` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string?` | `—` | Display or lookup name for the model instance. |
| `Color` | `Color` | `—` | Structured data supplied by the consuming application. |
| `X` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Y` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Spread` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Hex` | `string` | `—` | Text data supplied by the consuming application. |

### `GradientMeshSwatch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Color` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Hex` | `string` | `—` | Text data supplied by the consuming application. |

### `GradientMeshValue` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `BaseColor` | `Color` | `—` | Structured data supplied by the consuming application. |
| `BaseHex` | `string` | `—` | Text data supplied by the consuming application. |
| `Grain` | `double` | `—` | Numeric value supplied by the consuming application. |
| `IsAnimated` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Points` | `IReadOnlyList<GradientMeshPoint>` | `—` | Collection data supplied by the consuming application. |

## Related

- [Carousel](/arc/carousel): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.

## Source

- `src/AwA.Arc.GradientMesh/GradientMesh.cs`
- NuGet package: `AwAUI.Arc.GradientMesh`
