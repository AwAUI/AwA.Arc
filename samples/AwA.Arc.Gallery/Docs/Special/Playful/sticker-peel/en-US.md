---
title: "Sticker peel"
summary: "Interactive die-cut vinyl sticker board with corner hover lifts, perpendicular-bisector peel folds, paper backing, and persisted placements."
---

<Demo name="StickerPeel" />

## When to use

`StickerPeel` gives visitors a tactile board they can decorate by peeling and rearranging die-cut vinyl stickers. Each sticker sits inside a crisp white die-cut border; hovering lifts the nearest corner (or nearest rim point on circles), pulling folds the sticker back along a real crease revealing a warm matte paper backing, and pulling past the peel-off threshold detaches the sticker so it rises slightly and follows the pointer before sticking down where released. Normalized placement maps (`0..1` coordinates plus rotation) are emitted on settle so arrangements scale cleanly across resizes and can be persisted.

- **User profiles and team walls**: let members decorate a personal corner or team board with earned badges and emblems.
- **Product launches and campaign pages**: add a memorable, playful physical touchpoint that rewards exploration.
- **Achievement shelves and collections**: grow a sticker book over time and save the user's arrangement back into `Positions`.

## When not to use

- **Meaningful ranking or ordered lists**: sticker coordinates are purely decorative; use [Reorderable list](/arc/reorderable-list) when item order carries semantics.
- **Long readable text**: stickers hold compact marks, icons, or short labels—folded corners reveal plain paper backing rather than content.
- **Dense productivity forms**: playful drag surfaces distract in task-focused data entry flows.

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

<StickerPeel Label="Laptop lid"
             Height="320"
             Stickers="@_stickers"
             Positions="@_positions"
             PositionsChanged="@HandlePositionsChanged" />
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var board = new StickerPeel
{
    Label = "Laptop lid",
    Height = 320f,
    Stickers =
    [
        new StickerPeelItem
        {
            Id = "ship",
            Label = "Ship it sticker",
            Shape = StickerPeelShape.Pill,
            X = 0.30,
            Y = 0.35,
            Rotate = -6.0,
            Content = new Div
            {
                Class = "flex items-center justify-center",
                Style = "width: 112px; height: 40px; background: #ffd84d;",
                Children = [new Text("Ship it") { Class = "font-bold text-sm text-[#1f1f1f]" }],
            },
        },
        new StickerPeelItem
        {
            Id = "hello",
            Label = "Hello sticker",
            Shape = StickerPeelShape.Circle,
            X = 0.68,
            Y = 0.55,
            Rotate = 8.0,
        },
    ],
    PositionsChanged = args => savedPositions.Value = args.Positions,
};
```

### Die-cut shapes and saved arrangements

- **Die-cut shapes (`StickerPeelShape`)**: `Rounded` (14 px corner radius) and `Pill` (fully rounded ends) peel diagonally from their nearest corner; `Circle` (smaller dimension as diameter) peels from the rim point nearest the pointer. Give custom `Content` a fixed size—the die-cut border and shadows are added automatically. Keep to roughly a dozen stickers so the board stays readable.
- **Underlay & sizing**: pass background nodes via `Child`, `Content`, or `Children` to render underneath the sticker layer, and set `Height` or `MinHeight` (default `280px`).
- **Saving & restoring `Positions`**: placements store normalized `(X, Y)` fractions in `0..1` plus `AngleDeg` (`Rotate`). Updating `Positions` glides stickers smoothly to their targets; capture `OnReady` to call `Reset()` or `SetPositions(...)`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Perpendicular-bisector fold & peel-off**: hovering lifts the nearest corner by `10px`; dragging folds the sticker back along the crease (clamped to `±35°` lean) with glossy vinyl sheen, downward cast shadow, and warm paper backing. Pulling past the peel-off threshold lifts the sticker by 3% with a `200ms` shadow fade and rubber-band resistance at board edges.
- **Critically damped springs**: releasing settles the sticker smoothly onto the surface with zero overshoot and zero per-frame DOM rebuilds.
- **Motion levels**: honors `MotionLevel` or `ArcThemeManager.MotionLevel`. Under **Reduced** and **Off**, hover corner lifts and fold geometry are skipped: pressing picks up a sticker 1:1 with the pointer and drops snap immediately.

## Accessibility and keyboard

- The surface exposes `role="group"` named by `Label`, and each sticker exposes `role="button"` with `aria-roledescription="sticker"`, `aria-pressed` while carried, and polite announcements in an `aria-live="polite"` status region when peeled off, picked up, stuck down, or returned.
- Pointer focus draws no focus ring, while keyboard focus renders the shared focus ring around the active sticker.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between stickers; tabbing away while carrying a sticker sticks it down in place. |
| `Enter` / `Space` | Picks up the focused sticker, or sticks it down at its current coordinates. |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Nudges a carried sticker by `10px` (`40px` when held with `Shift`). |
| `Escape` | Returns a carried sticker to where it was picked up. |

## API reference

Public properties and callbacks on `StickerPeel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Height` | `float?` | `null` | Optional explicit surface height in logical pixels. |
| `Label` | `string` | `"Stickers"` | Accessible name of the sticker board. |
| `MinHeight` | `float?` | `null` | Minimum surface height in pixels (defaults to `280`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>?` | `null` | Controlled normalized placements by sticker `Id`; updating glides stickers to new positions. |
| `Stickers` | `IReadOnlyList<StickerPeelItem>?` | `null` | Stickers rendered on the surface; defaults to the 4 built-in preview stickers. |
| `Child` | `Node?` | `null` | Single surface underlay node drawn beneath the sticker layer. |
| `Content` | `Node?` | `null` | Alias for `Child` matching content-container conventions. |
| `OnPositionsChanged` | `Action<IReadOnlyDictionary<string, StickerPlacement>>?` | `null` | Raised when a sticker settles at a new placement with the full placement map. |
| `OnReady` | `Action<StickerPeel>?` | `null` | Invoked on mount with the component instance for calling `Reset()` or `SetPositions(...)`. |
| `PositionsChanged` | `Action<StickerPeelPositionsChangedEventArgs>?` | `null` | Rich callback raised on settle with the moved sticker `Id` and full `Positions` dictionary. |
| `Children` | `NodeList?` | `null` | Multiple surface underlay nodes drawn beneath the sticker layer. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentPositions` | `IReadOnlyDictionary<string, StickerPlacement>` | `—` | Read-only snapshot of normalized placements for all active stickers. |

Public methods: `Reset()`, `SetPositions(IReadOnlyDictionary<string, StickerPlacement>? positions)`, `GetPhase(string id)`, `HasFold(string id)`, `GetFoldLength(string id)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full corner hover lift, bisector peel fold, paper backing, and critically damped settle springs. |
| `Reduced` | `1` | Reduced motion: skips hover lift and fold geometry; pressing picks up and tracks pointer 1:1. |
| `Off` | `2` | Disables all motion and snaps placements immediately. |

### `StickerPeelItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable key used to match entries in `Positions`. |
| `Label` | `string` | `""` | Accessible name (and fallback headline when `Content` is omitted). |
| `Tagline` | `string` | `""` | Optional subtitle rendered on fallback badges when `Content` is omitted. |
| `Content` | `Node?` | `null` | Arbitrary AwAUI node framed inside the white die-cut border. |
| `Shape` | `StickerPeelShape` | `Rounded` | Die-cut outline (`Rounded`, `Pill`, or `Circle`). |
| `InitialX` | `double` | `0.5` | Normalized initial center X across the board (`0..1`). |
| `InitialY` | `double` | `0.5` | Normalized initial center Y down the board (`0..1`). |
| `InitialAngle` | `double` | `0` | Initial resting rotation in degrees. |
| `Accent` | `Color?` | `null` | Optional background accent color when `Content` is omitted. |
| `X` | `double` | `0.5` | Alias for `InitialX`. |
| `Y` | `double` | `0.5` | Alias for `InitialY`. |
| `Rotate` | `double` | `0` | Alias for `InitialAngle`. |

### `StickerPeelPositionsChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | `Id` of the sticker that was moved and settled. |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>` | `—` | Updated placement map of every sticker on the surface. |

### `StickerPeelShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rounded` | `0` | Rounded rectangle (`14px` die-cut radius) that peels diagonally from its nearest corner. |
| `Badge` | `0` | Backwards-compatible alias for `Rounded`. |
| `Pill` | `1` | Fully rounded capsule shape that peels diagonally from its nearest corner. |
| `Circle` | `2` | Circular die-cut shape (diameter equals smaller side) peeling from the nearest rim point. |

### `StickerPlacement` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `X` | `double` | `0` | Normalized horizontal center across the board (`0..1`). |
| `Y` | `double` | `0` | Normalized vertical center down the board (`0..1`). |
| `AngleDeg` | `double` | `0` | Resting rotation angle in degrees. |
| `Rotate` | `double` | `0` | Alias for `AngleDeg`. |

## Related

- [Dot grid](/arc/dot-grid): Interactive dot field reacting smoothly to pointer proximity.
- [Gravity well](/arc/gravity-well): Pointer-reactive gravity surface pulling visual cards and nodes.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop list when item ordering carries real data meaning.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.
- [Page curl](/arc/page-curl): Interactive corner-peeling booklet with live back-face reflection.

## Source

- `src/AwA.Arc.Special.Motion/Playful/StickerPeel.cs`
- NuGet package: `AwAUI.Arc.Special`
