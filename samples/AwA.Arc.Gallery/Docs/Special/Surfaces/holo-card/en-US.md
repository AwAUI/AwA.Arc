---
title: "Holo card"
summary: "Collectible 5:7 perspective card with pointer-tracked rainbow diffraction foil, parallax glitter, radial glare, and 180° double-sided flip."
---

<Demo name="HoloCard" />

## When to use

`HoloCard` turns a single pass, badge, or reward into a physical 5:7 collectible object. Moving the pointer tilts the card in 3D perspective as a rainbow diffraction foil (`ColorDodge`), parallax glitter constellation (`Overlay`), radial specular glare (`Overlay`), 1 px edge rim, and counter-leaning floating shadow respond smoothly to the light. When a `Back` face is present (or using the built-in patron pass faces), clicking the right half spins the card `+180°`, clicking the left half spins `−180°`, and `Enter` or `Space` flips it over.

- **Membership passes and loyalty tiers**: award a tactile card when a user joins a club or unlocks a new status tier.
- **Event badges and passes**: present attendee name and artwork on the front with schedule, bay, or QR/code details on the back.
- **Achievement and gift-card reveals**: invite the recipient to turn the card over to reveal a voucher code or milestone note.

## When not to use

- **Lists or grids of many cards**: each active `HoloCard` rebakes and blends multi-layer sheen shaders while moving; keep to one or two on screen and use [Card](/arc/card) for collections.
- **Interactive controls inside card faces**: faces are projected surfaces (`pointer-events-none`) and do not receive button clicks; place actions alongside the card.
- **Stacked payment decks**: use [Wallet stack](/arc/wallet-stack) to browse and fan multiple cards.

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
@using AwAUI.UI

<HoloCard Width="290"
          Label="Mira Okafor, Lumen Society patron pass"
          MaxTilt="14"
          Intensity="1">
    <Front>
        <Div Class="flex h-full w-full flex-col justify-between bg-[#0D0D0D] p-5 text-white">
            <Text Class="text-xs uppercase tracking-widest opacity-70">Patron</Text>
            <Text Class="text-xl font-semibold">Mira Okafor</Text>
        </Div>
    </Front>
    <Back>
        <Div Class="flex h-full w-full flex-col justify-between bg-[#0D0D0D] p-5 text-white">
            <Text Class="text-lg font-semibold">Clear skies</Text>
            <Text Class="text-xs opacity-70">Telescope bay 4, Fridays at dusk</Text>
        </Div>
    </Back>
</HoloCard>
```

### C#

```csharp
using AwA.Arc.Special;

var card = new HoloCard
{
    Width = 290.0,
    Label = "Mira Okafor, Lumen Society patron pass",
    IsFlipped = isBackShown.Value,
    FlippedChanged = args =>
    {
        isBackShown.Value = args.IsFlipped;
        log.Add($"Showing {(args.IsFlipped ? "Back" : "Front")} via {args.Side}");
    },
};
```

### Anatomy, tilt-only mode, and controlled flips

- **Anatomy**: renders a counter-leaning floating shadow (`arc-holo-card-shadow`), front face (`arc-holo-card-front`), optional back face (`arc-holo-card-back`), each overlaid with a `DrawingSurface` sheen baker (rainbow foil, front glitter, radial glare, and 1 px luminous rim), and a leaning keyboard-only focus ring (`arc-holo-card-focus-ring`).
- **Tilt-only badges**: omit `Back` while supplying `Front` (or set `TiltOnly = true` on the built-in default faces) to render a non-flippable tilting badge (`role="group"`, removed from tab order). Tune tilt with `MaxTilt` (`0..60`, default `14`) and sheen strength with `Intensity` (`0..1`; ~`0.5` works well on light card stock).
- **Controlled & imperative flips**: bind `IsFlipped` (smoothly turns `+180°` without firing flip callbacks) or call `Flip()` / `Flip(HoloCardFlipSide)` imperatively. Turns accumulate (`0° -> 180° -> 360° -> 180°`), and tapping mid-spin retargets the same spring preserving momentum.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Fitted physical springs**: tilt tracks the pointer on `SpringSpec.FromPhysical(230, 31)`, light and hover lift (`1.035×`) trail slightly on `SpringSpec.FromPhysical(122, 20)`, and 180° flips animate on `SpringSpec.FromPhysical(77, 15.8)` while sweeping foil hue by up to 90° mid-turn.
- **Touch & zero-rebuild updates**: dragging on touch tilts under the finger without hover lift, while taps under `10px` flip by half; all animation updates write imperative transforms and `DrawingSurface` repaints with zero DOM rebuilds.
- **Motion levels**: honors `MotionLevel`, `ReducedMotion`, or `ArcThemeManager.MotionLevel`. Under **Reduced**, tilt, lift, and glitter are disabled and turning over cross-fades the two faces over `240ms`; under **Off**, faces swap immediately.

## Accessibility and keyboard

- When flippable (`CanFlip == true`), the card exposes `role="button"`, `aria-roledescription="flip card"` (`RoleDescription`), `aria-label` (`Label`), and `aria-pressed` reflecting the target flipped state immediately on activation.
- In tilt-only mode (`CanFlip == false`), it exposes `role="group"` and leaves the keyboard tab order. The keyboard focus ring leans with the card and appears only for keyboard focus.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Focuses the card when `CanFlip` is `true`. |
| `Enter` / `Space` | Spins the card `+180°` to the right and fires `OnFlippedChanged` / `FlippedChanged`. |

## API reference

Public properties and callbacks on `HoloCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BackDetail` | `string` | `"Telescope bay 4, Fridays at dusk"` | Detail text shown on the built-in back face when `Back` is omitted. |
| `BackTitle` | `string` | `"Clear skies"` | Title text shown on the built-in back face when `Back` is omitted. |
| `BadgeText` | `string` | `"Patron"` | Badge label shown on the built-in front face when `Front` is omitted. |
| `CornerRadius` | `double` | `22` | Card corner radius in logical pixels. |
| `FrontSubtitle` | `string` | `"Night observer"` | Subtitle shown on the built-in front face when `Front` is omitted. |
| `FrontTitle` | `string` | `"Mira Okafor"` | Primary name shown on the built-in front face when `Front` is omitted. |
| `Intensity` | `double` | `1` | Strength of the rainbow foil, glitter, and glare layers (`0..1`; `0` renders plain faces). |
| `IsFlipped` | `bool?` | `null` | Controlled flip state; updates turn the card `+180°` without raising flip callbacks. |
| `Label` | `string` | `"Holographic member card"` | Accessible name of the card. |
| `MaxTilt` | `double` | `14` | Maximum perspective tilt angle in degrees at card edges (`0..60`; `0` disables tilt). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (`Full`, `Reduced`, or `Off`). |
| `ReducedMotion` | `bool?` | `null` | Convenience per-instance reduced-motion override. |
| `RoleDescription` | `string` | `"flip card"` | `aria-roledescription` exposed when the card can flip. |
| `SerialNumber` | `string` | `"Pass LX-0417-MO"` | Serial text shown on the built-in front face when `Front` is omitted. |
| `TiltOnly` | `bool` | `false` | Disables flipping even when using the built-in default front and back faces. |
| `TiltX` | `double?` | `null` | Optional controlled X tilt angle override in degrees. |
| `TiltY` | `double?` | `null` | Optional controlled Y tilt angle override in degrees. |
| `Width` | `double?` | `null` | Optional explicit card width in logical pixels (maintains `5:7` aspect ratio; defaults to `300px`). |
| `Back` | `Node?` | `null` | Custom back face node; setting `Front` without `Back` makes the card tilt-only. |
| `Front` | `Node?` | `null` | Custom front face node stretched across the `5:7` card and clipped to `CornerRadius`. |
| `FlippedChanged` | `Action<HoloCardFlippedEventArgs>?` | `null` | Raised on user or imperative flip with `IsFlipped` and `HoloCardFlipSide`. |
| `OnFlippedChanged` | `Action<bool>?` | `null` | Raised when a user interaction or `Flip()` turns the card over. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanFlip` | `bool` | `true` | Read-only indicator of whether the card has a back face and flipping is enabled. |
| `CurrentFade` | `double` | `0` | Read-only reduced-motion cross-fade progress (`0` front, `1` back). |
| `CurrentFlipAngle` | `double` | `0` | Read-only accumulated flip rotation angle in degrees. |
| `CurrentFlipTarget` | `double` | `0` | Read-only target flip angle in degrees. |
| `CurrentHover` | `double` | `0` | Read-only spring-evaluated hover lift progress (`0..1`). |
| `CurrentLightX` | `double` | `0.5` | Read-only spring-evaluated horizontal light coordinate (`0..1`). |
| `CurrentLightY` | `double` | `0.5` | Read-only spring-evaluated vertical light coordinate (`0..1`). |
| `CurrentTiltX` | `double` | `0` | Read-only active X tilt angle in degrees. |
| `CurrentTiltY` | `double` | `0` | Read-only active Y tilt angle in degrees. |
| `EffectiveIsFlipped` | `bool` | `false` | Read-only effective flipped state (`IsFlipped` or internal state). |
| `IsFlipping` | `bool` | `false` | Read-only indicator that a 3D flip spring is actively running. |

Public methods: `Flip()`, `Flip(HoloCardFlipSide side)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 3D perspective tilt, rainbow foil/glitter/glare light tracking, and 180° flip springs. |
| `Reduced` | `1` | Reduced motion: disables tilt, lift, and glitter, crossfading faces over `240ms` on flip. |
| `Off` | `2` | Disables all motion and swaps front and back faces immediately. |

### `HoloCardFlipSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Right` | `0` | Click or tap on the right half spinning `+180°` to the right. |
| `Left` | `1` | Click or tap on the left half spinning `−180°` back to the left. |
| `Keyboard` | `2` | `Enter` or `Space` activation spinning `+180°` to the right. |
| `Programmatic` | `3` | Imperative `Flip(HoloCardFlipSide)` call or controlled update. |

### `HoloCardFlippedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsFlipped` | `bool` | `—` | Whether the back face is now facing the viewer. |
| `Side` | `HoloCardFlipSide` | `—` | Input source or direction that triggered the flip. |

## Related

- [Card](/arc/card): Lightweight content card with clean elevation and no perspective shaders.
- [Wallet stack](/arc/wallet-stack): Interactive vertical stack of layered payment and pass cards.
- [Card mirror form](/arc/card-mirror-form): Live-mirrored payment form that flips to show the security code.
- [Card stack](/arc/card-stack): Swipeable stack of cards for browsing decks of items.
- [Card to article](/arc/card-to-article): Summary card expanding smoothly into a full editorial article.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/HoloCard.cs`
- NuGet package: `AwAUI.Arc.Special`
