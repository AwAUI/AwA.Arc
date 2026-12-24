---
title: "Card to article"
summary: "Editorial grid of story cards that expand via continuous shared-element FLIP spring physics into a full centered reading sheet."
---

<Demo name="CardToArticle" />

## When to use

`CardToArticle` presents a curated grid of visual story cards that expand seamlessly into full articles without leaving the page. Each card draws its cover-cropped illustration, bottom gradient scrim, frosted tag pill, balanced headline, and reading time at proportional fractions of its width so the card and the article hero match geometrically at two scales. Activating a card grows the sheet directly out of the card's bounding box on a critically damped spring while the backdrop blurs, prose rises in underneath, and a circular frosted close button appears; pulling down, pressing `Escape`, or clicking the close button flies the sheet smoothly back into its slot.

- **Editorial magazines, blogs, and newsletters**: keep reading uninterrupted like a natural extension of browsing the grid.
- **In-app guides and release highlights**: let readers open a feature story, scan details, and return to their exact grid spot.
- **Touch-friendly reading sheets**: dismiss articles naturally with a downward pull gesture or wheel overscroll from the top.

## When not to use

- **Large feeds or paginated archives**: the grid renders all stories at once without virtualization; use a list or [Blog grid](/arc/blog-grid) backed by dedicated routes.
- **Text-first summary cards without hero artwork**: the morph relies on matching `AspectRatio` artwork across card and hero; use [Card](/arc/card) or [Expandable card](/arc/expandable-card).
- **Forms, editors, or complex workflows**: reading sheets are designed for prose and custom read-only `BodyNode` content; put inputs in [Dialog](/arc/dialog) or [Bottom sheet](/arc/bottom-sheet).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<CardToArticle Items="@_stories"
               OpenItemId="@_openId"
               AspectRatio="1.5"
               OpenItemChanged="@HandleOpenChanged" />
```

### C#

```csharp
using AwA.Arc.Special;

var stories = new CardToArticle
{
    AspectRatio = 4.0 / 3.0,
    ColumnBreakpoint = 520.0,
    Items =
    [
        new CardToArticleItem(
            Id: "dawn-ridge",
            Tag: "Field guide",
            Title: "Walking the ridge before first light",
            Meta: "4 min read",
            Author: "Noor Haddad",
            Published: "Oct 12",
            Body: "The trail begins where the cedar fence meets the fog.\n\n> Patience is the lightest thing you can pack.")
        {
            ImageAlt = "Misty coastal ridge at dawn",
        },
    ],
    OpenItemChanged = args => eventLog.Add($"{args.OldId} -> {args.NewId} ({args.Reason})"),
};
```

### Anatomy, prose formatting, and controlled state

- **Grid & article sheet**: renders two columns (`16px` gap) above `ColumnBreakpoint` (`520px`) and one column (`12px` gap) at or below it, centered up to `680px` (`Width` can override). Open articles mount in a `Portal` above a `55%` blurred backdrop, displaying a `3px` top reading progress bar, hero artwork, author byline (`Avatar` bitmap or initials circle), prose, and a `36px` frosted close button.
- **Prose & custom bodies**: `CardToArticleItem.Body` splits paragraphs on blank lines and renders paragraphs starting with `"> "` as accent-ruled pull quotes. Supply `BodyNode` for arbitrary AwAUI content or `BodyData` + `BodyTemplate` for typed templates.
- **Controlled & imperative navigation**: bind `OpenItemId` (`null` when closed), observe `OpenItemChanged` (`CardToArticleOpenChangedEventArgs` with `CardToArticleChangeReason`), or call `Open(id)` and `Close()`. Localization strings customize via `Labels` (`CardToArticleLabels`).

### Pull-to-dismiss gestures

- **Mouse & pen**: drag downward on the hero artwork; releasing past `120px` or flicking faster than `600 px/s` closes the article, while shorter pulls spring back.
- **Touch & wheel**: once scrolled to the top, pulling down or scrolling up on a wheel/trackpad pulls the sheet (`0.6×` wheel delta) and dismisses past `120px`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Shared-element FLIP springs**: opening expands the sheet out of the card's measured box on a critically damped `0.52s` spring while counter-scaling body text and compensating corner radii for non-uniform scale; closing reverses onto the card's current box on a `0.44s` spring and preserves velocity on mid-flight reversals.
- **Staggered reveal**: backdrop fades in over `350ms`, prose rises `16px` and fades in after `135ms`, and the close button pops in after `175ms`.
- **Motion levels**: honors `MotionLevel`, `ReducedMotion`, or `ArcThemeManager.MotionLevel`. Under **Reduced**, card hover lift is skipped and the sheet fades in place while pull gestures remain responsive; under **Off**, open and close transitions snap immediately.

## Accessibility and keyboard

- Each story card exposes a button named via `Labels.CardName` with `aria-expanded`; open sheets render as modal dialogs (`role="dialog"`, `aria-modal="true"`) named via `Labels.ArticleName`, with hero alt text from `ImageAlt`.
- Opening moves focus inside the modal sheet, and closing restores focus to the card that opened it.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between cards in the grid, or stays within the open article dialog controls. |
| `Enter` / `Space` | Opens the focused story card, or activates the focused close button inside the article. |
| `ArrowUp` / `ArrowDown` | Scrolls the open article body by `40px`. |
| `PageUp` / `PageDown` | Scrolls the open article body by one page. |
| `Home` / `End` | Jumps to the top or bottom of the open article body. |
| `Escape` | Closes the open article and returns focus to its source card. |

## API reference

Public properties and callbacks on `CardToArticle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AspectRatio` | `double` | `1.333` | Width-to-height aspect ratio shared by grid cards and the article hero (default `4:3`). |
| `ColumnBreakpoint` | `double` | `520` | Container width at or below which the grid switches from 2 columns to 1 column. |
| `DismissOnBackdropClick` | `bool` | `true` | Whether clicking the blurred backdrop outside the sheet closes the open article. |
| `Labels` | `CardToArticleLabels` | `Default` | Customizable and localized strings for close button, card name, and dialog name. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `OpenItemId` | `string?` | `null` | Controlled open story `Id` (`null` when closed). |
| `ReducedMotion` | `bool?` | `null` | Convenience per-instance reduced-motion boolean override. |
| `Width` | `double?` | `null` | Optional explicit container width in logical pixels (defaults to responsive `100%` up to `680px`). |
| `Items` | `IReadOnlyList<CardToArticleItem>?` | `null` | Stories rendered in grid order (defaults to the 4 curated sample stories). |
| `BodyTemplate` | `Func<object?, Node?>?` | `null` | Optional template building a body `Node` from `CardToArticleItem.BodyData`. |
| `OnOpenItemChanged` | `Action<CardToArticleItem?>?` | `null` | Callback invoked with the newly opened `CardToArticleItem`, or `null` on close. |
| `OpenItemChanged` | `Action<CardToArticleOpenChangedEventArgs>?` | `null` | Detailed callback raised whenever the open article changes, including `OldId`, `NewId`, and `Reason`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentOpenItemId` | `string?` | `null` | Read-only active open story `Id`. |
| `OpenItem` | `CardToArticleItem?` | `null` | Read-only currently open `CardToArticleItem`. |

Public methods: `Open(string id)`, `Close()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full shared-element FLIP springs, backdrop blur fade, and staggered prose reveal. |
| `Reduced` | `1` | Reduced motion: disables hover lift and card-to-sheet flight, crossfading the sheet in place. |
| `Off` | `2` | Disables all motion and opens/closes articles immediately. |

### `CardToArticleChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Opened or closed via `OpenItemId`, `Open(id)`, or `Close()`. |
| `Click` | `1` | Pointer click or tap on a story card. |
| `Keyboard` | `2` | `Enter` or `Space` activated a focused story card. |
| `CloseButton` | `3` | User clicked or activated the article's circular close button. |
| `Escape` | `4` | User pressed the `Escape` key. |
| `Drag` | `5` | Article was pulled down past the dismiss threshold or flicked downward. |
| `Wheel` | `6` | Mouse wheel or trackpad scrolled upward past the top of the article. |
| `Backdrop` | `7` | User clicked the blurred backdrop outside the article sheet. |

### `CardToArticleItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Unique stable identifier used by `OpenItemId` and `Open(id)`. |
| `Tag` | `string` | `""` | Short category pill displayed at the top-left of the artwork. |
| `Title` | `string` | `""` | Balanced headline displayed over the bottom scrim and as the article title. |
| `Meta` | `string` | `""` | Short metadata line (such as reading time) displayed under the headline. |
| `Author` | `string` | `""` | Author name rendered in the article byline. |
| `Published` | `string` | `""` | Publication date or label rendered in the article byline. |
| `Body` | `string` | `""` | Article prose (blank lines start paragraphs; `"> "` lines render as pull quotes). |
| `SceneIndex` | `int` | `0` | Built-in procedural artwork scene index when `Image` and `Artwork` are omitted. |
| `ImageAlt` | `string?` | `null` | Accessible description for the hero illustration/image. |
| `Image` | `Bitmap?` | `null` | Optional cover-cropped raster bitmap for card and article hero. |
| `Artwork` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter invoked into the hero rectangle. |
| `Avatar` | `Bitmap?` | `null` | Optional author avatar bitmap (falls back to initials on a series color circle). |
| `BodyNode` | `Node?` | `null` | Optional custom AwAUI node replacing `Body` prose rendering. |
| `BodyData` | `object?` | `null` | Optional arbitrary data object rendered through `BodyTemplate`. |

### `CardToArticleLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Close` | `string` | `"Close article"` | Accessible name of the circular close button inside the article sheet. |
| `CardName` | `Func<CardToArticleItem, string>` | `"{Title}, {Meta}"` | Delegate formatting the accessible name of each grid card. |
| `ArticleName` | `Func<CardToArticleItem, string>` | `"{Title}"` | Delegate formatting the accessible name of the open article modal dialog. |

### `CardToArticleOpenChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldId` | `string?` | `null` | Identifier of the previously open article, or `null` if closed. |
| `NewId` | `string?` | `null` | Identifier of the newly open article, or `null` if closed. |
| `Reason` | `CardToArticleChangeReason` | `—` | Trigger that caused the open state change. |

## Related

- [Card](/arc/card): General-purpose surface card for text-led layouts without hero morphing.
- [Expandable card](/arc/expandable-card): Inline card that expands smoothly in place within its container.
- [Bottom sheet](/arc/bottom-sheet): Standalone slide-up mobile sheet with drag dismissal.
- [Dialog](/arc/dialog): Centered modal dialog for confirmations and form inputs.
- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardToArticle.cs`
- NuGet package: `AwAUI.Arc.Special`
