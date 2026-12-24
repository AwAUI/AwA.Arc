---
title: "Layout morph"
summary: "One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place."
---

<Demo name="Layout morph" />

## When to use

`LayoutMorph` presents a collection of curated cards across six spatial arrangements—`Grid`, `Masonry`, `List`, `Stack`, `Carousel`, and `Helix`—and animates every card on its own staggered 3D perspective spring (`MorphProgress`) with flight arc lift and lateral banking tilt whenever the user switches views. Hovering lifts cards out of a stack or highlights rows, dragging or scrolling spins the 3D carousel and vertical helix with velocity-projected snapping (`MorphSnap`), and clicking any card morphs it smoothly into an expanded detail sheet (`MorphOpen`) while dimming sibling cards.

- **Product catalogues and lookbooks**: let shoppers scan a `Grid`, inspect specs in `List`, or spin a 3D `Carousel` of featured pieces and click any card for its full description and action pill.
- **Design team and speaker rosters**: use `Stack` to fan portrait cards like a hand of cards, or `Helix` to spiral through contributors.
- **Editorial portfolios and case-study walls**: preserve each card's `AspectRatio` in `Masonry` while offering instant transitions into focused views.

## When not to use

- **Hundreds or thousands of records**: every `MorphCardItem` animates as a live 3D element on view switches, so `LayoutMorph` is tuned for ~10–40 cards; use [Data grid](/arc/data-grid) or [Table](/arc/table) for large datasets.
- **Multi-column sorting and filtering**: the `List` view displays a compact title, category, and single metric; use [Data grid](/arc/data-grid) when users need sortable columns.
- **Single static slide strip**: if only one horizontal pager is needed without layout morphing, use [Carousel](/arc/carousel) or [Card stack](/arc/card-stack).
- **Direct page navigation**: clicking a card opens an in-place detail sheet rather than navigating to a new route.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<LayoutMorph Title="One shelf, six ways to look"
             Subtitle="The Harbor Lane spring edit: 14 desk pieces from 10 designers."
             InitialMode="grid"
             Framed="true" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var gallery = new LayoutMorph
{
    Title = "Spring desk catalogue",
    Subtitle = "14 pieces on a 3D ring. Drag to spin or click a piece to open its detail sheet.",
    Items = LayoutMorph.CreatePieces(),
    InitialMode = "carousel",
    Framed = true,
};
```

### Examples

#### Catalogue · Carousel

Pass `LayoutMorph.CreatePieces()` with `InitialMode="carousel"` to arrange the 14 desk pieces around a 3D cylindrical ring with drag-to-spin inertia and velocity snapping.

<Demo name="Catalogue · Carousel" />

#### Team · Stack fan

Pass `LayoutMorph.CreateDesigners()` with `InitialMode="stack"` to fan the 10 designer cards into a curved deck where hovering pulls any card forward along its rotated axes.

<Demo name="Team · Stack fan" />

#### Helix & flat framing

Set `Framed="false"` and `InitialMode="helix"` to float the unframed stage directly on the page as a vertical 3D spiral (`10` cards per turn).

<Demo name="Helix & flat framing" />

#### Narrow container

Setting `CompactLayout="true"` switches the stage height from `540px` to `460px` and adapts card counts, spacing, and stacked detail sheet layout for narrow screens.

<Demo name="Narrow container" />

### Anatomy and states

1. **Header and view switcher**: Displays `Title`, `Subtitle`, and a `SegmentedControl` covering `"grid"`, `"masonry"`, `"list"`, `"stack"`, `"carousel"`, and `"helix"`.
2. **3D perspective stage (`DrawingSurface`)**: Computes back-to-front depth sorting and projective transforms (`PushPerspectiveLayer` for tilted 3D cards, and a zero-offscreen 2D affine fast path for flat views), with per-card retained `DisplayList` caches when sizes are settled.
3. **In-place detail sheet**: Clicking a card expands it smoothly into an open sheet showing category eyebrow, title, metric, wrapped `Detail` text, `ActionText` pill, and `"✕"` close button while receding the stage and dimming other cards.
4. **Footer status bar**: Displays the item count, currently focused or opened card (`Title (Metric)`), or the triggered action feedback beside mode-specific interaction hints.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Staggered 3D layout flight**: Switching modes (`SetMode`) animates every card on `MorphProgress` (`k=100, c=20`) with distance-based stagger (`330ms`), flight arc lift (`0.1·D`), and lateral banking tilt (`6.2e-5 rad/px`).
- **Carousel & Helix inertia**: Dragging spins the ring 1:1 with rubber-band edge resistance beyond the first/last card and releases onto `MorphSnap` (`k=110, c=19.5`) using release velocity; horizontal/vertical wheel ticks step cleanly card by card.
- **Hover lift & detail morph**: Pointing at a card lifts it on `MorphLift` (`k=500, c=49`); opening or closing a card animates on `MorphOpen` (`k=130, c=26`) while receding the background stage.
- **Reduced & Off modes**: Respects `MotionLevel` and `ArcThemeManager.MotionLevel`, jumping cards directly to their target poses and skipping arc flights and inertia glides.

## Accessibility and keyboard

- The view switcher is a standard focusable `SegmentedControl`, and the `DrawingSurface` stage accepts keyboard focus (`tabindex="0"`).
- Clicking any card or calling `SelectCardById(id, openDetail: true)` exposes full card details in the expanded sheet with a clearly labeled `"✕"` close target and action pill.
- Footer text updates reflect the active card and triggered action in clear text without relying on visual position alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowUp` | Steps one card backward in `Carousel` or `Helix` view. |
| `ArrowRight` / `ArrowDown` | Steps one card forward in `Carousel` or `Helix` view. |
| `Escape` | Closes the currently opened detail sheet and returns cards to the active layout. |
| `Tab` | Moves focus between the mode `SegmentedControl` and the interactive stage. |

## API reference

Public properties and methods on `LayoutMorph` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"One shelf, six ways to look"` | Primary heading rendered in the block header. |
| `Subtitle` | `string` | `"The Harbor Lane spring edit: 14 desk pieces from 10 designers. Choose a view and every card glides to its new spot."` | Descriptive subtitle rendered beneath `Title`. |
| `Items` | `IReadOnlyList<MorphCardItem>` | `DefaultItems (24)` | Card collection rendered across all six spatial layouts (14 desk pieces + 10 designers by default). |
| `InitialMode` | `string` | `"grid"` | Starting layout mode: `"grid"`, `"masonry"`, `"list"`, `"stack"`, `"carousel"`, or `"helix"`. |
| `Framed` | `bool` | `true` | Renders the outer rounded border and surface container when `true`; omits outer card chrome when `false`. |
| `CompactLayout` | `bool` | `false` | Reduces stage height from `540px` to `460px` and adapts layout density for narrow containers. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides `ArcThemeManager.MotionLevel` for this component instance. |
| `OnReady` | `Action<LayoutMorph>?` | `null` | Invoked once after mount when the component is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMode` | `string` | `"grid"` | Read-only current layout key (`"grid"`, `"masonry"`, `"list"`, `"stack"`, `"carousel"`, or `"helix"`). |

### Imperative methods and helpers

| Member | Signature | Description |
| --- | --- | --- |
| `SetMode` | `void SetMode(string mode)` | Morphs all cards on staggered 3D springs to `"grid"`, `"masonry"`, `"list"`, `"stack"`, `"carousel"`, or `"helix"`. |
| `SelectCardById` | `void SelectCardById(string id, bool openDetail = false)` | Focuses the matching card (spinning Carousel/Helix to it) and optionally opens its detail sheet. |
| `CreatePieces` | `static IReadOnlyList<MorphCardItem> CreatePieces()` | Returns the 14 curated Harbor Lane desk pieces. |
| `CreateDesigners` | `static IReadOnlyList<MorphCardItem> CreateDesigners()` | Returns the 10 Harbor Lane designer profile cards. |

## Supporting types

### `MorphCardItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used by `SelectCardById`. |
| `Title` | `string` | `—` | Card title rendered on covers, captions, list rows, and the open detail sheet. |
| `Category` | `string` | `—` | Secondary category or designer subtitle shown in list rows, detail captions, and sheet eyebrow. |
| `Metric` | `string` | `—` | Formatted price, count, or metric displayed on the card and in the footer readout. |
| `Detail` | `string` | `—` | Long-form description wrapped inside the expanded detail sheet. |
| `PaletteIndex` | `int` | `—` | Palette index (`0`–`5`) selecting the warm/cool tonal artwork surface. |
| `AspectRatio` | `double` | `1.15` | Height-to-width ratio shaping card proportions in `Masonry` view. |
| `VisualKind` | `string` | `"cover"` | Artwork style (`"cover"`, `"portrait"`, `"lamp"`, `"chair"`, `"pourover"`, `"desk"`, or `"print"`). |
| `ActionText` | `string` | `"Inspect"` | Label rendered inside the primary action pill on the opened detail sheet. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 3D staggered spring flight, arc lift, banking tilt, inertia snap, and detail morphing. |
| `Reduced` | `1` | Reduced motion: jumps layouts and detail states directly without 3D flight arcs. |
| `Off` | `2` | Motion disabled: all mode switches, ring rotations, and card opens apply instantaneously. |

## Related

- [Carousel](/arc/carousel): Focused horizontal slide strip with pagination.
- [Card stack](/arc/card-stack): Swipeable deck of stacked cards.
- [Activity terrain](/arc/activity-terrain): Weekly 7×24 hourly activity as an interactive 3D bar terrain and heat map.
- [Customer galaxy](/arc/customer-galaxy): 2,400-account interactive spiral and cluster explorer.
- [Exploded view](/arc/exploded-view): Interactive 3D screen layer breakdown with story stops.
- [Semantic zoom](/arc/semantic-zoom): Continuous 1×–53× organization map from teams to task checklists.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/LayoutMorph.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
