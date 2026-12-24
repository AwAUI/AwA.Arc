---
title: "Server rack"
summary: "Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation."
---

<Demo name="Rack B4 — Live Fleet" />

## When to use

`ServerRack` — Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.

- Use for infrastructure or homelab-style operational status where a physical rack metaphor makes state scanning immediate.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not use as a generic dashboard decoration; use metric-card, data-grid, or monitoring blocks when the physical metaphor adds no meaning.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Custom Cluster & Fault Injection

Provide your own ServerRackUnit fleet and mutate unit Status at runtime to trigger LED jolts, fault chip shakes, live status announcements, and recovery light-sweep glints.

<Demo name="Custom Cluster & Fault Injection" />

### Compact Narrow & Reduced Motion

Under 480 px the rack smoothly tightens padding, U-height, ears, and readout width; under Reduced motion drawers snap cleanly and idle telemetry holds steady.

<Demo name="Compact Narrow & Reduced Motion" />

## Anatomy and states

Use ServerRack for infrastructure health dashboards, colocation status pages, and interactive incident drills where operators need both fleet-wide glanceability (status chip, kW draw, per-unit LEDs and readouts) and deep per-host telemetry without leaving the overview.

`ServerRack` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `status`.
- **ARIA attributes**: `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Ported 1:1 from official `AwA.Arc.ServerRack` onto retained DrawingSurface surfaces with pre-baked procedural hardware textures, cached static DisplayList layers, and zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `ServerRack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Optional override for activity LEDs, LCD readouts, and sparklines (defaults to theme Series1). |
| `AutoOpenFault` | `bool` | `true` | Automatically slides out the first faulty unit shortly after entrance when no open unit is set. |
| `DefaultOpenUnitId` | `string?` | `null` | Unit that automatically slides open after entrance when OpenUnitId is unset. |
| `HintText` | `string?` | `"Click a unit or drag..."` | Instructional caption below the stage; set empty or null to hide. |
| `IsPaused` | `bool` | `false` | Freezes live telemetry on its current frame while drawers, drags, and power cycles remain interactive. |
| `Label` | `string?` | `null` | Accessible name of the rack group. Defaults to Title. |
| `Location` | `string?` | `"Frankfurt, hall 2, row C"` | Site subtitle; total rack height in U is appended automatically. Set empty or null to hide. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (used by Reduced/Off motion showcases and tests). |
| `OpenUnitId` | `string?` | `null` | Controlled identifier of the currently open drawer, or null when all drawers are closed. |
| `RestartDuration` | `TimeSpan` | `2800 ms` | Duration of the power-cycle sequence: shutdown, off, lamp test, and boot (minimum 800 ms). |
| `Speed` | `double` | `1.0` | Telemetry speed multiplier for LED blinks, fan rotation, and sparkline scrolling. |
| `Title` | `string` | `"Rack B4"` | Rack name displayed as the card heading. |
| `WidthHint` | `float?` | `null` | Optional width hint in logical pixels for responsive narrow/compact containers. |
| `ItemsSource` | `IEnumerable<ServerRackUnit>?` | `null` | Optional enumerable source of rack units (alias matching `AwA.Arc.ServerRack.ItemsSource`). |
| `Units` | `IReadOnlyList<ServerRackUnit>?` | `null` | Devices from top of the rack to bottom. When null/empty and ItemsSource is null, eight default units are shown. |
| `OnOpenUnitChanged` | `Action<ServerRackOpenUnitChangedEventArgs>?` | `null` | Callback raised when a unit drawer opens, switches, or closes. |
| `OnPowerCycleRequested` | `Action<ServerRackPowerCycleEventArgs>?` | `null` | Callback raised when a power cycle starts from a faceplate button, lid button, or PowerCycle(string). |
| `OnReady` | `Action<ServerRack>?` | `null` | Callback raised once mounted so demos and tests can inspect or drive the rack imperatively. |
| `OnUnitStatusChanged` | `Action<ServerRackUnitStatusChangedEventArgs>?` | `null` | Callback raised when a unit starts restarting or comes back online. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root card container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS style declarations merged onto the root card container. |
| `ActiveUnits` | `IReadOnlyList<ServerRackUnit>` | `not extracted` | Read-only active units state exposed by the component. |
| `Announcement` | `string?` | `not extracted` | Read-only announcement state exposed by the component. |
| `CurrentOpenUnitId` | `string?` | `not extracted` | Read-only current open unit id state exposed by the component. |
| `CurrentPowerDraw` | `double` | `not extracted` | Read-only current power draw state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ServerRackOpenUnitChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldUnitId` | `string?` | `—` | Identifier of the previously open unit, or null if all drawers were closed. |
| `NewUnitId` | `string?` | `—` | Identifier of the newly open unit, or null if all drawers are now closed. |

### `ServerRackPowerCycleEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Unit` | `ServerRackUnit` | `—` | The unit that was asked to power cycle. |

### `ServerRackUnit` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier of the unit within the rack. Falls back to Name when empty. |
| `Name` | `string` | `—` | Short hostname displayed on the faceplate, such as `api-03`. |
| `Role` | `string?` | `—` | Short description of the unit's job, shown under Name. |
| `Kind` | `ServerRackUnitKind` | `—` | Hardware faceplate layout: server, switch or storage shelf. Default Server. |
| `Size` | `int` | `—` | Rack height in U: `1` (1U) or `2` (2U). Default `1`. |
| `Load` | `double` | `—` | Typical CPU load from 0 to 1. Default 0.4. |
| `Memory` | `double` | `—` | Typical memory utilization from 0 to 1. Default 0.5. |
| `Network` | `double` | `—` | Typical network throughput in Gb/s. Default 2.0. |
| `Status` | `ServerRackUnitStatus` | `—` | Current reported status of the unit. Set to Error to raise a fault. |
| `Issue` | `string?` | `—` | Fault summary displayed on the lid when Status is Error. |
| `UptimeDays` | `double` | `—` | Initial uptime in days when the rack first mounts. Default 30. |

### `ServerRackUnitKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Server` | `0` | A 1U server with horizontal vent slots or a 2U server with spinning fans behind a hex grille. |
| `Switch` | `1` | A top-of-rack network switch with 24 RJ45 ports and per-port activity lights. |
| `Storage` | `2` | A storage shelf with 12 hot-swap drive bays and per-drive activity lights. |

### `ServerRackUnitStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Healthy` | `0` | The unit is operating normally. |
| `Error` | `1` | The unit reports a fault: its health light pulses amber and its lid displays the issue. |
| `Restarting` | `2` | The unit is mid-power-cycle (shutdown, off, lamp test and boot). |

### `ServerRackUnitStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `UnitId` | `string` | `—` | Identifier of the unit whose status changed. |
| `Unit` | `ServerRackUnit` | `—` | The unit that was asked to power cycle. |
| `OldStatus` | `ServerRackUnitStatus` | `—` | Previous operational status. |
| `NewStatus` | `ServerRackUnitStatus` | `—` | New operational status. |

## Related

- [Activity rings](/arc/activity-rings): Concentric fitness-style multi-ring completion gauges.
- [Booking pill](/arc/booking-pill): Compact interactive reservation pill with slot confirmation.
- [Date reel](/arc/date-reel): Tactile horizontal scrolling date picker reel.
- [Time dial](/arc/time-dial): Rotary circular time dial with radial hand selection.

## Source

- `src/AwA.Arc.Special.Visuals/Data/ServerRack.cs`
- NuGet package: `AwAUI.Arc.Special`
