---
title: "Page curl"
summary: "Interactive booklet that opens on its cover and folds pages along a live perpendicular bisector with lit curl and cast shadows."
---

<Demo name="PageCurl" />

## When to use

`PageCurl` turns a short sequence of pages into a tactile small book or magazine. It opens on its front cover alone on the right; tapping the right page turns forward and tapping the left page turns back, or dragging any corner folds the sheet along the perpendicular bisector between corner and pointer. Using live `CaptureSubtreeSnapshot` bitmaps, the lifted flap displays the unmirrored back face with a cylindrical lit curl at the crease, an uncovered-page fold shadow, and a soft downward cast shadow, paired with a page count readout and navigation buttons underneath.

- **Digital brochures, zines, and lookbooks**: printed pieces brought online where visitors expect to leaf through spreads sequentially.
- **Short visual narratives**: seasonal menus, short catalogs, or 8–20 page portfolios presented in a fixed reading order.
- **Interactive cover teases**: draw attention to a compact publication with the gentle corner-lift tease on mount.

## When not to use

- **Long manuals or searchable documents**: flipping dozens of pages one by one is slow; use a scrollable layout or [Carousel](/arc/carousel).
- **Dense fine print that users must zoom or select**: pages render into fixed slots and act as drag targets, so text cannot be zoomed or selected.
- **Cards stacked as an unordered deck**: when items are flicked away rather than read as numbered spreads, use [Card stack](/arc/card-stack).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special
@using AwAUI.UI

<PageCurl Label="Field notes" MaxWidth="520" PageAspect="0.72">
    <Div Class="flex h-full w-full items-end bg-[#2B2622] p-5 text-white">
        <Text>No. 07 · Slow mornings</Text>
    </Div>
    <Div Class="flex h-full w-full flex-col justify-center p-5">
        <Text>Page two</Text>
    </Div>
    <Div Class="flex h-full w-full flex-col justify-center p-5">
        <Text>Page three</Text>
    </Div>
</PageCurl>
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var book = new PageCurl
{
    Label = "Field guide",
    Width = 480f,
    PageAspect = 0.72,
    Items = ["Cover", "Ferns", "Lavender", "Mint", "Thyme"],
    PageTemplate = item => new Div
    {
        Class = "flex h-full w-full items-center p-5",
        Children = [new Text(item.ToString() ?? "") { Class = "text-lg font-semibold" }],
    },
    OnSpreadChanged = spread => currentSpread.Value = spread,
};
```

### Page sources and spread layout

Pages are supplied in reading order via `Children`, `PageNodes`, `Front`/`Back`, `Items` + `PageTemplate`, or structured `Pages` (`IReadOnlyList<PageCurlPage>`). Page 1 is the front cover and sits alone on the right (`Spread = 0`); spread `n` shows pages `2n` and `2n + 1`. Even page counts end with a single back cover on the left, and the book slides to the center when closed on the cover or back cover.

- **Sizing**: `Width` (or `MaxWidth`, defaulting to `520px`) holds two pages side by side, and each page height derives from `PageAspect` (`0.72` by default). Keep page layouts self-contained and non-interactive since taps and drags turn spreads.
- **Tease & hint**: `Tease` curls the lower-right cover corner by 25% on mount (and at half amplitude on hover before the first turn, throttled to every 2.5 s) beside `"Drag the corner"` (`Hint`). Setting `Hint = null` hides and collapses the hint area; any drag, tap, key, or button press dismisses it permanently.
- **Controlled navigation**: bind `Spread` and `OnSpreadChanged`, or use `OnReady` to invoke `NextSpread()`, `PreviousSpread()`, and `PlayTease()`. Set `ShowControls = false` to hide the footer readout and buttons.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Perpendicular-bisector fold**: dragging a corner or edge computes the crease midway between the corner and pointer (clamped within one page width of the spine). Releasing past the midpoint or flicking faster than `450 px/s` completes the turn on a critically damped spring preserving release velocity; shorter drags settle back flat.
- **Lifted arcs & shadows**: taps, arrow keys, and footer buttons turn spreads along a sine-lifted arc while casting a 7-pass downward shadow and fold gradient.
- **Motion levels**: driven by `UIClock` with zero per-frame DOM layout. Under **Reduced** or **Off**, tease and hover corner lifts are skipped and turns swap spreads immediately.

## Accessibility and keyboard

- The book surface exposes `role="group"` with `aria-label` set to `Label`, while an `aria-live="polite"` status node announces the visible page numbers (e.g. `"Page 2 and 3 of 8"`).
- Turning/staged offscreen pages are marked `aria-hidden="true"`, and the footer Previous/Next buttons expose clear labels and disable cleanly at the covers.

| Key | Action |
| --- | --- |
| `ArrowRight` / `PageDown` | Turns forward to the next spread. |
| `ArrowLeft` / `PageUp` | Turns backward to the previous spread. |
| `Enter` / `Space` | Activates the focused Previous/Next button in the footer controls. |
| `Tab` / `Shift+Tab` | Moves focus between the book surface and the footer navigation buttons. |

## API reference

Public properties and callbacks on `PageCurl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Hint` | `string?` | `"Drag the corner"` | Hint text shown under the lower outer corner until first interaction; set to `null` to hide and collapse its area. |
| `Label` | `string` | `"Book"` | Accessible name of the book. |
| `MaxWidth` | `float?` | `null` | Maximum book width in logical pixels when `Width` is not set (defaults to `520`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `PageAspect` | `double` | `0.72` | Single-page width divided by height. |
| `ShowControls` | `bool` | `true` | Whether the page count readout with Previous/Next buttons appears beneath the book. |
| `Spread` | `int?` | `null` | Controlled spread index (`0` is the closed cover; spread `n` shows pages `2n` and `2n + 1`). |
| `Tease` | `bool` | `true` | Whether the cover corner curls once on mount and subtly on hover until the first interaction. |
| `Width` | `float?` | `null` | Optional explicit book width in logical pixels (holds two pages side by side). |
| `Items` | `IReadOnlyList<object>?` | `null` | Plain data items rendered into pages via `PageTemplate`. |
| `Pages` | `IReadOnlyList<PageCurlPage>?` | `null` | Structured editorial pages used when custom nodes or `Items` are not supplied. |
| `Back` | `Node?` | `null` | Optional back face for single-sheet `Front`/`Back` usage. |
| `Front` | `Node?` | `null` | Optional front face for single-sheet `Front`/`Back` usage. |
| `HintNode` | `Node?` | `null` | Optional custom hint node replacing the default text + arrow hint. |
| `PageNodes` | `IReadOnlyList<Node>?` | `null` | Alternative list of arbitrary AwAUI page nodes in reading order. |
| `OnReady` | `Action<PageCurl>?` | `null` | Invoked after mount with the component instance for imperative calls (`NextSpread`, `PreviousSpread`, `PlayTease`). |
| `OnSpreadChanged` | `Action<int>?` | `null` | Invoked when a page finishes turning to a new spread. |
| `PageTemplate` | `Func<object, Node>?` | `null` | Template function building a page `Node` for each entry in `Items`. |
| `Children` | `NodeList?` | `null` | Arbitrary AwAUI child nodes in reading order (page 1 is the front cover). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Chevron` | `(double Opacity, int Direction)` | `(0, 0)` | Read-only hover navigation chevron opacity and direction (`+1` right, `-1` left, `0` none). |
| `CurrentSpread` | `int` | `0` | Read-only logical spread index (updates immediately when a turn starts). |
| `IsDragging` | `bool` | `false` | Read-only indicator of an active pointer drag fold. |
| `IsHintDismissed` | `bool` | `false` | Read-only indicator that the user has interacted and dismissed the hint. |
| `IsTurning` | `bool` | `false` | Read-only indicator that the page is dragging, settling, or turning along an arc. |
| `PageCount` | `int` | `6` | Read-only total number of pages resolved for the book. |
| `PageSize` | `Size` | `—` | Read-only single-page dimensions in logical pixels. |
| `PeekAmount` | `double` | `0` | Read-only fraction of page width the corner is currently peeking by. |
| `PeekDirection` | `int` | `0` | Read-only direction of the peeking corner (`+1` forward, `-1` back, `0` none). |
| `ShownSpread` | `int` | `0` | Read-only spread currently visible on the book surface. |
| `SpreadCount` | `int` | `4` | Read-only total number of spreads (cover plus paired spreads). |
| `TeaseCount` | `int` | `0` | Read-only count of tease animations started since mount. |
| `TurnProgress` | `double` | `0` | Read-only curl progress from `0` (flat) to `1` (across the spine). |

Public methods: `NextSpread()`, `PreviousSpread()`, `PlayTease(double amount = 0.25)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full curl fold physics, springs, hover peeks, and mount tease. |
| `Reduced` | `1` | Reduced motion: disables tease/hover peeks and swaps spreads directly. |
| `Off` | `2` | Disables all motion and settles spread transitions immediately. |

### `PageCurlPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Small header or chapter label printed at the top of the built-in editorial page. |
| `Subtitle` | `string` | `—` | Headline text rendered prominently on the cover or inside spread. |
| `Body` | `string` | `—` | Paragraph copy rendered inside the page body. |
| `Folio` | `string` | `—` | Page folio or issue number printed in the corner margin. |

## Related

- [Orbit logos](/arc/orbit-logos): Concentric rotating brand emblem rings with interactive detail card.
- [Card stack](/arc/card-stack): Flickable deck of cards when items have no fixed book order.
- [Carousel](/arc/carousel): Horizontal slide viewer for longer or multi-item media strips.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.
- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with fold-back paper backing.

## Source

- `src/AwA.Arc.Special.Motion/Playful/PageCurl.cs`
- NuGet package: `AwAUI.Arc.Special`
