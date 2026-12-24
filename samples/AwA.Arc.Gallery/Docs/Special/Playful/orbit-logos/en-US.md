---
title: "Orbit logos"
summary: "Concentric rotating brand emblem rings with interactive detail card."
---

<Demo name="OrbitLogos" />

## When to use

`OrbitLogos` — Concentric rotating brand emblem rings with interactive detail card.

- Use when you need concentric rotating brand emblem rings with interactive detail card.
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

`OrbitLogos` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Dual-ring integrations orbit matching official `AwA.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Dual-ring integrations orbit matching official `AwA.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Dual-ring integrations orbit matching official `AwA.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.
- **Performance**: Dual-ring integrations orbit matching official `AwA.Arc`: your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW) with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector, floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance — rendered via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `OrbitLogos`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllLabel` | `string` | `"All"` | Label of the first category chip that shows every logo. |
| `AutoPlay` | `bool` | `true` | Whether the orbit rotates automatically when mounted and not paused/held. |
| `CenterLabel` | `string` | `"Arc"` | Optional center hub text label. When left untouched (default), renders the official 4-point accent sparkle mark; setting this explicitly renders the label inside the center disc unless Center is supplied. |
| `ConnectorColor` | `Color?` | `null` | Optional color override for the connector line (defaults to `Accent`). |
| `DefaultSelected` | `string?` | `null` | Id (or name) of the logo open on first display when SelectedId is not set. |
| `IsPaused` | `bool` | `false` | Holds the orbit still without selecting a target, for page-level motion controls. |
| `Label` | `string` | `"Integrations"` | Accessible name of the logo list and title of the idle detail panel. |
| `MaxStageSize` | `double` | `460` | Maximum square size of the orbit stage in logical pixels (official default 460 px). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to MotionLevel). |
| `RingColor` | `Color?` | `null` | Optional color override for the concentric ring lines (defaults to `BorderSubtle`). |
| `SelectedId` | `string?` | `null` | Controlled id (or name) of the open logo. Changing this prop selects or closes the card. |
| `SideBySideOverride` | `bool?` | `null` | Optional layout override: true forces side-by-side, false forces stacked column, null auto-detects at 760 px. |
| `Speed` | `double` | `1` | Multiplies the free rotation speed (1 = 64 s inner CW, 88 s outer CCW; 0 holds still). |
| `Logos` | `IReadOnlyList<OrbitLogo>?` | `null` | The integrations to display across the two rings. Defaults to the 14 official preview integrations. |
| `Center` | `Node?` | `null` | Custom content placed inside the center hub disc (overrides the default sparkle mark). |
| `ConnectHandler` | `Func<OrbitLogo, Task>?` | `null` | Optional async connection handler. While the returned task runs, the card shows "Connecting…"; if it faults, the card shows "Could not connect" and "Try again". When null, simulates a 900 ms connection. |
| `OnConnect` | `Action<OrbitLogo, bool>?` | `null` | Raised when an integration's connected state changes. |
| `OnOpenDocs` | `Action<OrbitLogo, string>?` | `null` | Raised when the user clicks the Docs button on an integration with Href. |
| `OnSelect` | `Action<OrbitLogo>?` | `null` | Raised when a logo is selected. |
| `OnSelectionChanged` | `Action<OrbitLogo, int>?` | `null` | Raised when selection changes: passes the open logo and its index, or `(null, -1)` on close. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `SelectedIndex` | `int` | `not extracted` | Read-only selected index state exposed by the component. |
| `SelectedLogo` | `OrbitLogo?` | `not extracted` | Read-only selected logo state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `OrbitLogo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Monogram` | `string` | `—` | Text data supplied by the consuming application. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Connected` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Ring` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `IconPath` | `string?` | `—` | Text data supplied by the consuming application. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `IconSvg` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `IsConnected` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Page curl](/arc/page-curl): Interactive corner-peeling page curl preview card.
- [Prize wheel](/arc/prize-wheel): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](/arc/spoiler-dust): Particle-masked spoiler reveal clearing on click.
- [Sticker peel](/arc/sticker-peel): Peelable glossy vinyl sticker with curl shadow.
- [Ticket tear](/arc/ticket-tear): Perforated event ticket that tears cleanly along its seam.

## Source

- `src/AwA.Arc.Special.Motion/Playful/OrbitLogos.cs`
- NuGet package: `AwAUI.Arc.Special`
