---
title: "Turntable viewer"
summary: "A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes."
---

<Demo name="Turntable viewer" />

## When to use

`TurntableViewer` presents a tactile 360° product card centered on a 4:5 portrait `DrawingSurface`. Out of the box it renders the Halden One hand-blown glass speaker on a machined aluminium base across 48 continuous angles, with pointer/touch drag coasting, keyboard rotation, a crossfading live angle readout, a three-column specs row, a finish radio group (`Frosted`, `Clear`, `Smoked`) with self-drawn glass swatches, and per-finish `"Add to bag"` feedback. It also supports caller-supplied decoded `Bitmap` frame sequences for custom studio photography.

- **Hero hardware or industrial product cards** where shoppers inspect materials, rear ports, and internal silhouette from every angle.
- **Finish and colorway comparisons** where switching materials keeps the exact current rotation angle and crossfades smoothly.
- **Interactive merchandising showcases** needing 60 Hz canvas rotation without rebuilding DOM nodes during drags.

## When not to use

- **Static multi-angle product thumbnails**: use [Product gallery](/arc/product-gallery) or [Carousel](/arc/carousel) when shoppers click discrete studio shots rather than spinning an object continuously.
- **Layer-by-layer internal hardware breakdowns**: use [Exploded view](/arc/exploded-view) when demonstrating stacked mechanical components.
- **Full-page e-commerce layout with sizing and shipping tabs**: use [Product detail](/arc/product-detail) for complete storefront PDPs.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<TurntableViewer DefaultMaterial="clear"
                 Intro="true"
                 Class="py-4" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var viewer = new TurntableViewer
{
    Product = new TurntableProduct(
        Name: "Halden One",
        Price: "$690",
        Description: "Two way speaker sealed in hand blown glass.",
        Specs:
        [
            new("Output", "120 W"),
            new("Height", "32 cm"),
            new("Weight", "4.2 kg"),
        ]),
    DefaultMaterial = "smoked",
    Intro = true,
    OnMaterialChange = id => Console.WriteLine($"Switched finish: {id}"),
    OnAddToBag = id => Console.WriteLine($"Added finish {id} to bag"),
};
```

### Anatomy and states

1. **Portrait 4:5 stage (`arc-turntable-stage`)**: Houses an `sr-only` `role="img"` product description, a `DrawingSurface` canvas, a shared-grid footer where `"Drag to rotate"` crossfades into the live readout (such as `"90° · Right side"`), and an interactive slider overlay (`arc-turntable-handle`).
2. **Product intro (`arc-turntable-intro`)**: Displays `Product.Name`, tabular `Product.Price`, and `Product.Description`.
3. **Specs row (`arc-turntable-specs`)**: Three-column grid rendering up to three `TurntableSpec` label/value pairs between horizontal hairlines.
4. **Finish switcher (`arc-turntable-finishes`)**: Roving-focus `radiogroup` with a gliding highlight pill (`arc-turntable-finish-pill`), self-drawn 20×20 circular glass swatches (`PaintSwatch`), and finish names.
5. **Add to bag CTA**: Full-width primary `Button` tracking added finishes independently and flipping to `"Added to bag"` with a check glyph once clicked for the active finish.

### Dragging, coasting, and custom frames

- Dragging across one stage width rotates 180° (`frameCount / 2` views). On touch pointers, the stage waits for a 6 px horizontal slop (`touch-action: pan-y`) before capturing the pointer so vertical page scrolling stays natural.
- Releasing a flick launches ~340 ms exponential coasting (`CoastTauSeconds = 0.115`) that settles cleanly onto the nearest integer view with continuous fractional blending (`DecomposeBlendedView`).
- You can pass custom `TurntableFrameSet` instances via `TurntableViewer.TurntableFrames(id, basePath, count)` or supply pre-decoded `LightBitmaps` / `DarkBitmaps` lists for zero-stall canvas blending.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-focus-ring`, `--arc-foreground`, `--arc-radius-control`, `--arc-radius-surface`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- **Intro revolution**: When `Intro` is `true` and `ArcThemeManager.MotionLevel` is `ArcMotionLevel.Full`, mounting plays one 2.4 s cubic ease-in-out revolution landing back at `0°`, cancelling immediately upon any pointer or keyboard interaction.
- **Coasting & finish transitions**: Flick releases coast exponentially over ~340 ms; switching finishes freezes the outgoing finish onto a ghost layer at the exact same angle and crossfades over ~220 ms while the finish pill glides using `ArcMotionPresets.Morph`.
- **Reduced & Off motion**: Honors `ArcThemeManager.MotionLevel` via `UIClock`: **Reduced** and **Off** cancel intro spin and coasting, snap turns immediately to integer frames, clear ghost crossfades, and snap the finish highlight pill with zero CSS transition delay.

## Accessibility and keyboard

- **Semantic stage slider**: The stage handle exposes `role="slider"`, `aria-label="Turn {Product.Name}"`, `aria-describedby`, `aria-orientation="horizontal"`, `aria-valuemin="0"`, `aria-valuemax` (`352.5` for 48 frames), `aria-valuenow`, and descriptive `aria-valuetext` (for example `"90 degrees, right side"`).
- **Screen-reader alt text & announcements**: The `DrawingSurface` is `aria-hidden="true"`, paired with an `sr-only` `role="img"` element carrying `activeMat.Alt` and a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announcing finish changes and bag additions.
- **Finish radio group**: Uses `role="radiogroup"` (`aria-label="Glass finish"`) with `role="radio"`, `aria-checked`, and roving `TabIndex` (`0` on the active radio, `-1` on others).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowRight` / `ArrowUp` | On the stage slider, steps forward one view; on the finish radio group, selects and focuses the next finish (wraps around). |
| `ArrowLeft` / `ArrowDown` | On the stage slider, steps backward one view; on the finish radio group, selects and focuses the previous finish (wraps around). |
| `PageUp` / `PageDown` | Rotates the turntable forward or backward by a quarter turn (90°). |
| `Home` | Resets the turntable to `0°` (`Front`) or jumps to the first finish in the radio group. |
| `End` | Jumps the turntable to `180°` (`Back`) or jumps to the last finish in the radio group. |

## API reference

Public properties and methods on `TurntableViewer` (inherits `AwAUI.UI.Component`):

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Product` | `TurntableProduct` | `Halden One` | Product title, price, description, and up to three specifications. |
| `Materials` | `IReadOnlyList<TurntableMaterial>` | `3 items` | Selectable material finishes (`Frosted`, `Clear`, `Smoked` by default) and their frame sequences. |
| `Material` | `string?` | `null` | Controlled active finish ID. |
| `DefaultMaterial` | `string?` | `null` | Initial finish ID when uncontrolled (defaults to the first material). |
| `Intro` | `bool` | `true` | Plays one 2.4 s intro revolution on first mount unless reduced motion is active or the user interacts. |
| `OnMaterialChange` | `Action<string>?` | `null` | Raised with the selected finish ID when the user changes finishes. |
| `OnAddToBag` | `Action<string>?` | `null` | Raised with the active finish ID when `"Add to bag"` is clicked. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer centering wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `TurntableFrames(id, basePath, count)` | `static TurntableFrameSet` | `count = 48` | Helper that generates `{basePath}/light-{id}-00.webp`..`-47.webp` and `dark-{id}-...` frame lists. |

## Supporting types

### `TurntableProduct` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Product name displayed beside the price. |
| `Price` | `string` | `—` | Formatted price string displayed with `tabular-nums`. |
| `Description` | `string` | `—` | Short product summary rendered beneath the title row. |
| `Specs` | `IReadOnlyList<TurntableSpec>?` | `null` | Optional list of up to three specifications rendered in a 3-column grid. |

### `TurntableSpec` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Muted specification label (for example `"Output"`). |
| `Value` | `string` | `—` | Specification measurement rendered with `tabular-nums` (for example `"120 W"`). |

### `TurntableMaterial` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable finish identifier passed to `Material`, `OnMaterialChange`, and `OnAddToBag`. |
| `Name` | `string` | `—` | Finish label shown inside the radio button. |
| `Alt` | `string` | `—` | Descriptive accessible alt text exposed on the `role="img"` poster span. |
| `Frames` | `TurntableFrameSet?` | `null` | Light and dark frame URLs or pre-decoded `Bitmap` sequences for this finish. |
| `Swatch` | `TurntableSwatch?` | `null` | Light and dark swatch URLs or pre-decoded `Bitmap` thumbnails for the selector button. |

### `TurntableFrameSet` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Light` | `IReadOnlyList<string>` | `—` | Ordered light-theme frame paths or URLs. |
| `Dark` | `IReadOnlyList<string>` | `—` | Ordered dark-theme frame paths or URLs. |
| `LightBitmaps` | `IReadOnlyList<Bitmap>?` | `null` | Optional pre-decoded light-theme frame bitmaps blended directly on the stage. |
| `DarkBitmaps` | `IReadOnlyList<Bitmap>?` | `null` | Optional pre-decoded dark-theme frame bitmaps blended directly on the stage. |

### `TurntableSwatch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Light` | `string` | `—` | Light-theme swatch asset path or URL. |
| `Dark` | `string` | `—` | Dark-theme swatch asset path or URL. |
| `LightBitmap` | `Bitmap?` | `null` | Optional pre-decoded light-theme swatch bitmap. |
| `DarkBitmap` | `Bitmap?` | `null` | Optional pre-decoded dark-theme swatch bitmap. |

## Related

- [Product gallery](/arc/product-gallery): Multi-shot gallery with thumbnail selector and zoomable frame.
- [Exploded view](/arc/exploded-view): Interactive layered hardware breakdown for inspecting internal assemblies.
- [Carousel](/arc/carousel): Slide-based media showcase with previous/next controls and indicators.
- [Wallet card](/arc/wallet-card): Payment card surface with freeze frost state, number reveal, and spend meter.
- [Seat map](/arc/seat-map): Interactive venue seat picker with price-tier legend and fee summary.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/TurntableViewer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
