---
title: "Ticket tear"
summary: "Perforated event ticket whose stub rips hole by hole along a jagged paper seam, bends as a 10-band curved flap, and falls away once freed."
---

<Demo name="TicketTear" />

## When to use

`TicketTear` turns a one-time redemption or check-in into an unmistakable physical gesture. Dragging the stub down or outward rips along a row of real `EvenOdd` perforation holes with deterministic jagged paper edges and loose fibers, bending the torn section as a 10-band curved flap carrying the stub's live snapshot print. Because a tear only moves forward and cannot be pulled back together, the interaction communicates finality before the stub detaches, pops, spins, and fades away.

- **Event passes and admissions**: concert tickets, boarding passes, and venue check-in passes redeemed once at entry.
- **Single-use coupons and vouchers**: gift or discount redemptions that benefit from a tactile ceremony.
- **Irreversible check-in confirmations**: workflows where tearing off the stub directly triggers validation (`OnTorn` / `IsTorn`).

## When not to use

- **Destructive or financial confirmations**: deleting data or charging a card requires explicit confirmation copy; use [Dialog](/arc/dialog) or [Hold to confirm](/arc/hold-to-confirm).
- **Read-only ticket summaries**: when nothing is redeemed or torn off, a plain [Card](/arc/card) communicates details with less friction.
- **Frequently undone actions**: the one-way perforation gesture implies a permanent action.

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

<TicketTear Label="Tear off stub to check in"
            StubWidth="104"
            OnTorn="@HandleCheckIn">
    <Body>
        <Div Class="flex flex-col gap-1">
            <Text Class="text-base font-semibold">Night of Paper Boats</Text>
            <Text Class="text-xs text-muted">OCT 24 · NORDIC HALL</Text>
        </Div>
    </Body>
    <Stub>
        <Text Class="font-mono text-xs font-semibold">BENCH 7C</Text>
    </Stub>
</TicketTear>
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var ticket = new TicketTear
{
    Label = "Tear off stub to board",
    StubWidth = 104.0,
    IsTorn = isCheckedIn.Value,
    Body = new Div
    {
        Class = "flex flex-col gap-1",
        Children =
        [
            new Text("Night of Paper Boats") { Class = "text-base font-semibold" },
            new Text("OCT 24 · NORDIC HALL") { Class = "text-xs text-muted" },
        ],
    },
    Stub = new Text("BENCH 7C") { Class = "font-mono text-xs font-semibold" },
    OnIsTornChanged = torn => isCheckedIn.Value = torn,
    OnTorn = () => auditLog.Add("Stub torn and validated"),
};
```

### Perforation geometry, colors, and controlled state

- **Body & stub layout**: supply ticket body content via `Children` or `Body`, and stub print via `Stub` (or rely on legacy strings `EventTitle`, `EventDate`, `Venue`, `Seat`, `StubCode`). Keep `Stub` concise since its width defaults to `104px` (`StubWidth`) while the body fills remaining width and the ticket enforces `MinHeight` (`148px`).
- **Paper styling**: customize `Background`, `Foreground`, `StubBackground` (defaults to high-contrast Oklab mix), `StubForeground`, `BorderColor`, `BorderThickness`, `CornerRadius`, `NotchRadius`, `HoleRadius`, `HolePitch`, and `PerforationInset`. Holes and end notches are true cutouts showing whatever sits behind the ticket.
- **Controlled `IsTorn` & imperative methods**: `OnTorn` fires once when the stub detaches; `OnIsTornChanged` reports `true` on tear and `false` on reset. Mounting with `IsTorn = true` renders the already-torn ticket with no animation and no event; transitioning `false -> true` rips the stub off, and `true -> false` restores a fresh stub. Imperative `Tear()` and `Reset()` trigger the same transitions.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Monotonic hole-by-hole tear**: dragging down or outward advances the tear strictly forward through each perforation hole, splitting along a deterministic coarse/fine jagged seam with short loose paper fibers on both edges. Releasing early springs the 10-band curved flap most of the way back while preserving partial progress.
- **Flick & detach physics**: releasing at `>= 700 px/s`, dragging past the bottom, pressing `Enter`/`Space`, or setting `IsTorn = true` rips the remaining holes at accelerating speed; once free, the stub pops slightly, falls under gravity, spins on a spring, and fades out over `500ms` outside the ticket bounds.
- **Motion levels**: honors `MotionLevel` or `ArcThemeManager.MotionLevel`. **Full** plays the curved flap and falling physics; **Reduced** replaces the curved flap with a clean seam split and fades out in `160ms`; **Off** snaps directly to `Gone` or `Attached`.

## Accessibility and keyboard

- The ticket root exposes `role="group"` while the interactive stub exposes `role="button"` with `aria-label` set to `Label`. The curved flap snapshot is `aria-hidden="true"` so screen readers announce the stub once.
- When the stub detaches while holding focus, focus moves cleanly to the ticket container rather than disappearing, and an `aria-live="polite"` status region announces `"Stub torn off"`.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Focuses the tear-off stub button (skipped once torn). |
| `Enter` / `Space` | Rips the rest of the stub off automatically and fires `OnTorn`. |

## API reference

Public properties and callbacks on `TicketTear`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Background` | `Color?` | `null` | Paper fill of the ticket body (defaults to `--arc-surface-raised`). |
| `BodyPadding` | `string?` | `null` | CSS padding string for the body container (defaults to `"24px 25px"`). |
| `BorderColor` | `Color?` | `null` | Optional paper edge stroke color clipped inside the ticket outline. |
| `BorderThickness` | `double` | `0` | Optional paper edge stroke thickness in logical pixels. |
| `CornerRadius` | `double` | `0` | Outer corner radius of the ticket paper in logical pixels. |
| `EventDate` | `string` | `"OCT 24 · 19:30"` | Legacy default date string shown when no custom `Body` or `Children` are supplied. |
| `EventTitle` | `string` | `"Arc Design Systems Summit"` | Legacy default event title shown when no custom `Body` or `Children` are supplied. |
| `Foreground` | `Color?` | `null` | Foreground text color for the body (defaults to `--arc-foreground`). |
| `HolePitch` | `double` | `10` | Target center-to-center spacing between perforation holes in pixels. |
| `HoleRadius` | `double` | `2` | Radius of each circular perforation hole in pixels. |
| `IsTorn` | `bool?` | `null` | Controlled torn state (`true` on mount starts gone; `false -> true` tears; `true -> false` resets). |
| `Label` | `string` | `"Tear off stub"` | Accessible name of the interactive stub button. |
| `MinHeight` | `double` | `148` | Minimum ticket height in pixels so the perforation fits a row of holes. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `NotchRadius` | `double` | `8` | Radius of the top and bottom semicircular notches at the perforation ends. |
| `PerforationInset` | `double` | `4.5` | Distance inside the stub's left edge where the perforation seam runs. |
| `Seat` | `string` | `"ROW 04 · SEAT 12"` | Legacy default seat string shown when no custom `Body` or `Children` are supplied. |
| `ShowActionFooter` | `bool?` | `null` | Displays the legacy helper footer below the ticket (`null` shows it only when no custom content is provided). |
| `StubBackground` | `Color?` | `null` | Paper fill of the stub (defaults to an Oklab contrast blend of foreground and background). |
| `StubCode` | `string` | `"ADMIT ONE · #4092"` | Legacy default stub code printed when `Stub` is omitted. |
| `StubForeground` | `Color?` | `null` | Foreground text color for stub print (defaults to `--arc-background`). |
| `StubPadding` | `string?` | `null` | CSS padding string for stub content (defaults to `"12px 10px 12px 14px"`). |
| `StubWidth` | `double` | `104` | Width of the tear-off stub in logical pixels. |
| `Venue` | `string` | `"Nordic Hall, Stage A"` | Legacy default venue string shown when no custom `Body` or `Children` are supplied. |
| `Body` | `Node?` | `null` | Single-node content for the ticket body when `Children` is not used. |
| `Stub` | `Node?` | `null` | Content printed on the tear-off stub (keep concise for ~104 px width). |
| `OnIsTornChanged` | `Action<bool>?` | `null` | Raised when the torn state changes (`true` on tear, `false` on reset). |
| `OnTorn` | `Action?` | `null` | Raised once when the stub detaches from the ticket. |
| `Children` | `NodeList?` | `null` | Arbitrary AwAUI child nodes for the ticket body (preferred over legacy strings). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style applied to the ticket root. |
| `EffectiveIsTorn` | `bool` | `false` | Read-only active torn state (`IsTorn` or internal state). |
| `FlapAngle` | `double` | `0` | Read-only curved flap bend angle in radians. |
| `HolesTorn` | `int` | `0` | Read-only count of perforation holes ripped so far. |
| `Phase` | `TicketTearPhase` | `Attached` | Read-only lifecycle phase of the stub. |
| `ShowsFlap` | `bool` | `false` | Read-only indicator that the torn portion is rendering as a curved or falling flap. |
| `TearProgress` | `double` | `0` | Read-only monotonic tear progress in `0..1`. |

Public methods: `Tear()`, `Reset()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full curved 10-band flap physics, jagged seam tear, and gravity fall/spin exit. |
| `Reduced` | `1` | Reduced motion: plain seam crack follows drag and fades out in place over `160ms`. |
| `Off` | `2` | Disables all motion and snaps stub transitions immediately. |

### `TicketTearPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Attached` | `0` | Stub is attached to the ticket and idle (may be partially torn from an earlier pull). |
| `Held` | `1` | A pointer is actively pulling the stub along the perforation. |
| `Ripping` | `2` | Remaining perforation holes are ripping automatically at accelerating speed. |
| `Falling` | `3` | Stub has detached and is popping, falling under gravity, spinning, and fading out. |
| `Gone` | `4` | Stub has finished leaving the ticket. |

## Related

- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with fold-back paper backing.
- [Page curl](/arc/page-curl): Interactive corner-peeling booklet with live back-face reflection.
- [Hold to confirm](/arc/hold-to-confirm): Explicit timed hold button for destructive or irreversible actions requiring clear copy.
- [Prize wheel](/arc/prize-wheel): Spinnable segmented reward wheel with pointer deceleration.
- [Card](/arc/card): Clean surface container for read-only passes and summaries.

## Source

- `src/AwA.Arc.Special.Motion/Playful/TicketTear.cs`
- NuGet package: `AwAUI.Arc.Special`
