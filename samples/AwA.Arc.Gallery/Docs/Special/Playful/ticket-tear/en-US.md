---
title: "Ticket tear"
summary: "Perforated event ticket that tears cleanly along its seam."
---

<Demo name="TicketTear" />

## When to use

`TicketTear` — Perforated event ticket that tears cleanly along its seam.

- Use when you need perforated event ticket that tears cleanly along its seam.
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
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`TicketTear` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Event ticket with a perforated tear-off stub (1:1 port of official Arc `TicketTear`): pulling the stub down or away rips the perforation hole by hole with deterministic jagged edges and loose paper fibers; the torn part lifts and bends as a 10-band curved flap carrying the stub's captured print; releasing early springs the flap most of the way back without undoing the tear; flicking past 700 px/s, dragging through the seam, pressing Enter/Space, or setting IsTorn rips the rest off and drops, spins, and fades the stub away.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `button`, `group`, `status`.
- **ARIA attributes**: `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## API reference

Public properties and callbacks on `TicketTear`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Background` | `Color?` | `null` | Paper fill of the body (defaults to theme `SurfaceRaised`). |
| `BodyPadding` | `string?` | `null` | CSS padding string for the body content (default `"24px 25px"`). |
| `BorderColor` | `Color?` | `null` | Optional paper edge stroke color (clipped inside the paper outline). |
| `BorderThickness` | `double` | `0` | Optional paper edge stroke thickness in px (default 0). |
| `CornerRadius` | `double` | `0` | Outer corner radius of the ticket paper in px (default 0). |
| `EventDate` | `string` | `"OCT 24 · 19:30"` | Text value controlling the component's event date content. |
| `EventTitle` | `string` | `"Arc Design Systems Summit"` | Text value controlling the component's event title content. |
| `Foreground` | `Color?` | `null` | Foreground color for body text (defaults to theme `Foreground`). |
| `HolePitch` | `double` | `10` | Target center-to-center spacing between perforation holes (default 10). |
| `HoleRadius` | `double` | `2` | Radius of each circular perforation hole (default 2). |
| `IsTorn` | `bool?` | `null` | Controlled torn state. Starting with `true` shows the body with no stub and raises no event; changing `false` to `true` rips the stub off; changing `true` to `false` restores a fresh stub. |
| `Label` | `string` | `"Tear off stub"` | Accessible name of the stub button (default `"Tear off stub"`). |
| `MinHeight` | `double` | `148` | Minimum height of the ticket in px (default 148) so the perforation fits a row of holes. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `NotchRadius` | `double` | `8` | Radius of the top and bottom semicircular notches at the perforation ends (default 8). |
| `PerforationInset` | `double` | `4.5` | Distance inside the stub's left edge where the perforation seam runs (default 4.5). |
| `Seat` | `string` | `"ROW 04 · SEAT 12"` | Text value controlling the component's seat content. |
| `ShowActionFooter` | `bool?` | `null` | Whether to display the legacy convenience footer row below the ticket. Defaults to `null` (auto: hidden when custom Children/Body/Stub are provided; shown only in legacy default mode). |
| `StubBackground` | `Color?` | `null` | Paper fill of the stub (defaults to Oklab 76% Foreground / 24% Background so it contrasts with the body). |
| `StubCode` | `string` | `"ADMIT ONE · #4092"` | Text value controlling the component's stub code content. |
| `StubForeground` | `Color?` | `null` | Foreground color for stub text (defaults to theme `Background`). |
| `StubPadding` | `string?` | `null` | CSS padding string for the stub content (default `"12px 10px 12px 14px"`). |
| `StubWidth` | `double` | `104` | Width of the stub in px (default 104). The body fills the rest of the ticket. |
| `Venue` | `string` | `"Nordic Hall, Stage A"` | Text value controlling the component's venue content. |
| `Body` | `Node?` | `null` | Single-node alias for the ticket's body content when Children is not used. |
| `Stub` | `Node?` | `null` | What is printed on the tear-off stub (keep it short: a seat, gate, deck, or voucher code). |
| `OnIsTornChanged` | `Action<bool>?` | `null` | Raised when the torn state changes (true on tear, false on reset). |
| `OnTorn` | `Action?` | `null` | Raised once when the stub detaches from the ticket. |
| `Children` | `NodeList?` | `null` | Arbitrary AwAUI content for the ticket's body (preferred over legacy string fields). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style on the ticket root. |
| `EffectiveIsTorn` | `bool` | `not extracted` | Read-only effective is torn state exposed by the component. |
| `FlapAngle` | `double` | `not extracted` | Read-only flap angle state exposed by the component. |
| `HolesTorn` | `int` | `not extracted` | Read-only holes torn state exposed by the component. |
| `Phase` | `TicketTearPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `ShowsFlap` | `bool` | `not extracted` | Read-only shows flap state exposed by the component. |
| `TearProgress` | `double` | `not extracted` | Read-only tear progress state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TicketTearPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Attached` | `0` | On the ticket, nobody holding it. It may already be partially torn. |
| `Held` | `1` | A pointer is actively pulling it. |
| `Ripping` | `2` | The rest of the perforation is ripping automatically. |
| `Falling` | `3` | Detached from the ticket, popping, falling, spinning, and fading. |
| `Gone` | `4` | Gone from the ticket. |

## Related

- [Orbit logos](/arc/orbit-logos): Concentric rotating brand emblem rings with interactive detail card.
- [Page curl](/arc/page-curl): Interactive corner-peeling page curl preview card.
- [Prize wheel](/arc/prize-wheel): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](/arc/spoiler-dust): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with curl shadow.

## Source

- `src/AwA.Arc.Special.Motion/Playful/TicketTear.cs`
- NuGet package: `AwAUI.Arc.Special`
