---
title: "Card to article"
summary: "Summary card expanding smoothly into a full editorial article."
---

<Demo name="CardToArticle" />

## When to use

`CardToArticle` — Summary card expanding smoothly into a full editorial article.

- Use when you need summary card expanding smoothly into a full editorial article.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`CardToArticle` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Editorial grid of story cards that morph smoothly via shared-element FLIP spring physics into a full centered reading sheet (Arc Card to article, design reference).
- Opening grows the sheet out of the card on a critically damped 0.52s spring while counter-scaling the body and close button, compensating corner radii for non-uniform scale, blurring the page backdrop, staggering the body rise, and popping in the circular frosted close button.
- Closing flies the sheet back onto the card on a 0.44s spring with momentum-preserving mid-flight reversal.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `dialog`, `img`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-label`, `aria-modal`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Performance**: Each card renders its cover-cropped illustration, bottom scrim, frosted tag pill, balanced headline, and reading time at proportional fractions of its width W so the card and article hero are geometrically identical at two scales.

## API reference

Public properties and callbacks on `CardToArticle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AspectRatio` | `double` | `1.333` | Width-to-height aspect ratio of the cards and article hero (default 4:3). |
| `ColumnBreakpoint` | `double` | `520` | Grid width at or below which the grid switches from 2 columns to 1 column (default 520). |
| `DismissOnBackdropClick` | `bool` | `true` | Whether clicking the blurred backdrop outside the sheet closes the article (default true). |
| `Labels` | `CardToArticleLabels` | `CardToArticleLabels` | Label and localization strings consumed by the component. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OpenItemId` | `string?` | `null` | Optional controlled open story id; null when closed. |
| `ReducedMotion` | `bool?` | `null` | Convenience reduced-motion override. |
| `Width` | `double?` | `null` | Optional explicit width in logical pixels (defaults to responsive 100% up to 680px). |
| `Items` | `IReadOnlyList<CardToArticleItem>?` | `null` | The stories, in grid order. Falls back to the four curated sample stories when null or empty. |
| `BodyTemplate` | `Func<object, Node>?` | `null` | Optional template that builds a node for BodyData. |
| `OnOpenItemChanged` | `Action<CardToArticleItem>?` | `null` | Backwards-compatible callback invoked with the newly opened item (or null when closed). |
| `OpenItemChanged` | `Action<CardToArticleOpenChangedEventArgs>?` | `null` | Detailed callback raised whenever the open article changes, including old/new id and cause. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentOpenItemId` | `string?` | `not extracted` | Read-only current open item id state exposed by the component. |
| `OpenItem` | `CardToArticleItem?` | `not extracted` | Read-only open item state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CardToArticleChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Code: OpenItemId changed, or Open / Close was called. |
| `Click` | `1` | A pointer clicked or tapped a story card. |
| `Keyboard` | `2` | Enter or Space activated a focused story card. |
| `CloseButton` | `3` | The article's circular close button. |
| `Escape` | `4` | The Escape key. |
| `Drag` | `5` | The article was pulled down and released past the threshold or flicked downward. |
| `Wheel` | `6` | The mouse wheel or trackpad scrolled up past the top of the article. |
| `Backdrop` | `7` | The frosted backdrop outside the article sheet was clicked. |

### `CardToArticleItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Tag` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Meta` | `string` | `—` | Text data supplied by the consuming application. |
| `Author` | `string` | `—` | Text data supplied by the consuming application. |
| `Published` | `string` | `—` | Text data supplied by the consuming application. |
| `Body` | `string` | `—` | Text data supplied by the consuming application. |
| `SceneIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ImageAlt` | `string?` | `—` | Accessible text alternative for the hero illustration/image. |
| `Image` | `Bitmap?` | `—` | Optional raster image cover-cropped over the card and article hero. |
| `Artwork` | `Action<DrawingContext, Rect>?` | `—` | Optional custom vector painter drawn into the hero bounds. |
| `Avatar` | `Bitmap?` | `—` | Optional author avatar bitmap; when null, renders author initials on a series color circle. |
| `BodyNode` | `Node?` | `—` | Optional custom AwAUI node rendered as the article body instead of prose text. |
| `BodyData` | `object?` | `—` | Optional arbitrary body data rendered via BodyTemplate. |

### `CardToArticleLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Close` | `string` | `—` | The accessible name of the article's close button. |
| `CardName` | `Func<CardToArticleItem, string>` | `—` | The accessible name of a card (default: title + reading time meta when present). |
| `ArticleName` | `Func<CardToArticleItem, string>` | `—` | The accessible name of the open article dialog (default: the story's title). |

### `CardToArticleOpenChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldId` | `string?` | `—` | The id of the article that was open before; null when none was. |
| `NewId` | `string?` | `—` | The id of the article that is open now; null when closed. |
| `Reason` | `CardToArticleChangeReason` | `—` | What caused the change. |

## Related

- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](/arc/card-mirror-form): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Control center](/arc/control-center): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](/arc/link-unfurl): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](/arc/sheet-stack): Layered depth-scaled stacked modal sheets.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardToArticle.cs`
- NuGet package: `AwAUI.Arc.Special`
