---
title: "Server rack"
summary: "An interactive brushed-aluminum infrastructure rack of 1U and 2U units whose activity lights blink with live load. Click or drag any unit downward to slide it out on telescopic rails, revealing live CPU, memory, and network sparklines on its lid."
---

<Demo name="Rack B4 — Live Fleet" />

## When to use

`ServerRack` renders a physical rack of 1U/2U servers, a 24-port top-of-rack switch, and a 12-bay storage shelf where operators think in slots and U heights and need to spot a failing host at a glance. Activity lights blink at a Poisson rate scaled by each unit's live load, 2U servers spin twin fans behind honeycomb grilles, faulty units pulse amber, and clicking or dragging any unit downward slides it out on telescopic rails to expose live Catmull-Rom CPU, memory, and network sparklines alongside an inline power-cycle control.

- **Infrastructure and colocation dashboards**: data centers, edge POPs, homelab racks, or on-premise clusters where slot layout matters.
- **Incident triage drills**: slide a host drawer open to inspect live telemetry trends and trigger a simulated power cycle in place.
- **Bare-metal and observability showcases**: product pages or interactive demos that benefit from tactile hardware feedback and zero-allocation rendering.

## When not to use

- **Large host fleets**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when operators manage dozens or hundreds of hosts; a physical rack reads best with four to twelve units.
- **Single scalar KPIs**: use [Metric card](/arc/metric-card) or [Sparkline](/arc/sparkline) when physical slot geometry adds no clarity.
- **Abstract serverless or cloud workloads**: use a plain status list when instances have no physical 1U/2U chassis or bay topology.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<ServerRack Title="Rack A2"
            Location="Amsterdam, hall 1"
            AutoOpenFault="true"
            Units="@(new ServerRackUnit[]
            {
                new() { Id = "edge-sw", Name = "edge-sw", Role = "Top of rack switch", Kind = ServerRackUnitKind.Switch, Load = 0.30, Network = 22 },
                new() { Id = "app-01", Name = "app-01", Role = "Checkout API", Load = 0.52, Memory = 0.61, Network = 1.8, UptimeDays = 12 },
                new() { Id = "app-02", Name = "app-02", Role = "Checkout API", Load = 0.49, Memory = 0.58, Network = 1.7, Status = ServerRackUnitStatus.Error, Issue = "Health check failing, 5xx rate at 22%" },
                new() { Id = "pg-01", Name = "pg-01", Role = "Postgres primary", Size = 2, Load = 0.66, Memory = 0.80, Network = 3.2 },
                new() { Id = "san-01", Name = "san-01", Role = "Backup storage", Kind = ServerRackUnitKind.Storage, Size = 2, Load = 0.14 }
            })" />
```

### C#

```csharp
using AwA.Arc.Special;

var rack = new ServerRack
{
    Title = "Rack B4",
    Location = "Frankfurt, hall 2, row C",
    AutoOpenFault = true,
    OnPowerCycleRequested = e => Console.WriteLine($"Power cycling {e.Unit.Name}"),
    OnUnitStatusChanged = e => Console.WriteLine($"{e.UnitId}: {e.OldStatus} -> {e.NewStatus}"),
};
```

When both `Units` and `ItemsSource` are omitted, `ServerRack` populates an eight-unit 11U sample fleet (`CreateDefaultUnits()`) with `api-03` in `ServerRackUnitStatus.Error`.

### Custom Cluster & Fault Injection

Combine `1U` and `2U` units via `Size`, choose hardware layouts with `Kind` (`Server`, `Switch`, or `Storage`), and update `Status` at runtime (or call `SetUnitStatus`) to trigger LED jolts, status-chip shakes, polite live announcements, and recovery sweeps. Wire `OnPowerCycleRequested` and `OnUnitStatusChanged` to your restart and incident endpoints.

<Demo name="Custom Cluster & Fault Injection" />

### Compact Narrow & Reduced Motion

Use `WidthHint` (or narrow containers) to test compact layout responsiveness below `480 px`, and `MotionLevelOverride` to pin **Reduced** or **Off** behavior for low-motion environments or deterministic snapshots.

<Demo name="Compact Narrow & Reduced Motion" />

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- One `UIClock` loop drives every hard-stop drawer spring, telescopic rail flash, specular sheen, Poisson LED blink, 2U fan rotation, and scrolling Catmull-Rom sparkline on `DrawingSurface` with pre-baked hardware textures and zero per-frame DOM rebuilds.
- Dragging a unit tracks the pointer 1:1 with rubber-band resistance past the drawer stops and hands off release velocity to the spring.
- Power cycling (`RestartDuration` 2800 ms default, minimum 800 ms) fades lights, coasts fans down, runs a staggered lamp test, blinks through boot, and celebrates recovery with a health-LED bloom, faceplate sweep glint, green rack wave, and status chip pop.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** enables all physics, live blinks, fan spin, and recovery waves; **Reduced** uses short fades and holds idle lights/fans steady while still updating values; **Off** snaps immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Drawer open / close | Hard-stop spring, telescopic rails, thumbscrews & rack sway | Short opacity fade | Snaps immediately |
| LEDs & fans | Live Poisson blinks & load-driven fan spin | Steady lights, fans stopped | Steady lights, fans stopped |
| Sparklines | Continuous scrolling & staggered draw-in | Drawn immediately; values still update | Drawn immediately |
| Power cycle | Full sequence with bloom, glint & rack wave | Sequence runs without decorative travel | Completes cleanly |

## Accessibility and keyboard

- The stage exposes a labeled group (`Label`, defaulting to `Title`), while the header status chip announces faults, restarts, and recoveries through a polite live region (`role="status"`, `aria-live="polite"`) including updated healthy unit counts.
- Each rack unit, its faceplate power button, and the lid Power cycle button (when open) are keyboard-reachable in `Tab` order; keyboard focus draws the shared focus ring and lifts the focused unit slightly forward, whereas pointer focus omits the ring.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across rack units, faceplate power buttons, and the open lid Power cycle button. |
| `ArrowUp` / `ArrowDown` | Moves focus between rack units from top to bottom. |
| `Home` / `End` | Jumps to the top or bottom unit in the rack. |
| `Enter` / `Space` | Slides the focused unit out/in, or triggers the focused power button. |
| `Escape` | Slides the open unit back into the rack and returns focus to it. |

## Responsive behavior

- Unit height, rack ear width, lid depth, frame thickness, and thumbscrew size scale smoothly with container width up to `640 px`.
- Below `480 px`, 1U role subtitles drop, card padding tightens, readouts narrow, and 24-port switch LEDs clip cleanly to two rows; below `380 px`, 1U vent slots yield to labels.
- The stage clips and fades top and bottom edges so camera framing around lower drawers never shifts surrounding page layout.

## API reference

Public properties, events, and methods on `ServerRack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Units` | `IReadOnlyList<ServerRackUnit>?` | `null` | Devices ordered top-to-bottom; when null/empty and `ItemsSource` is null, eight default units are rendered. |
| `ItemsSource` | `IEnumerable<ServerRackUnit>?` | `null` | Optional enumerable source of rack units (supports `INotifyCollectionChanged`). |
| `Title` | `string` | `"Rack B4"` | Rack name displayed as the card heading. |
| `Location` | `string?` | `"Frankfurt, hall 2, row C"` | Site subtitle; total rack height in U is appended automatically. Set empty or null to hide. |
| `OpenUnitId` | `string?` | `null` | Controlled identifier of the currently open drawer, or `null` when all drawers are closed. |
| `DefaultOpenUnitId` | `string?` | `null` | Unit that slides open automatically after entrance when `OpenUnitId` is unset. |
| `AutoOpenFault` | `bool` | `true` | Automatically slides out the first faulty unit shortly after entrance when no open unit is set. |
| `RestartDuration` | `TimeSpan` | `2800 ms` | Duration of the power-cycle sequence: shutdown, off, lamp test, and boot (minimum `800 ms`). |
| `Speed` | `double` | `1.0` | Telemetry speed multiplier for LED blinks, fan rotation, and sparkline scrolling. |
| `IsPaused` | `bool` | `false` | Freezes live telemetry on its current frame while drawers, drags, and power cycles stay interactive. |
| `Accent` | `Color?` | `null` | Optional override color for activity LEDs, LCD readouts, and sparklines (defaults to theme `Series1`). |
| `Label` | `string?` | `null` | Accessible name of the rack group; defaults to `Title`. |
| `HintText` | `string?` | `"Click a unit or drag it down to slide it out. Its power button restarts it."` | Instructional caption below the stage; set empty or null to hide. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `WidthHint` | `float?` | `null` | Optional width hint in logical pixels for narrow or compact containers. |
| `OnOpenUnitChanged` | `Action<ServerRackOpenUnitChangedEventArgs>?` | `null` | Callback raised when a unit drawer opens, switches, or closes. |
| `OnPowerCycleRequested` | `Action<ServerRackPowerCycleEventArgs>?` | `null` | Callback raised when a power cycle starts from a button or `PowerCycle(string)`. |
| `OnUnitStatusChanged` | `Action<ServerRackUnitStatusChangedEventArgs>?` | `null` | Callback raised when a unit enters `Restarting` or returns to `Healthy`. |
| `OnReady` | `Action<ServerRack>?` | `null` | Callback raised once mounted with the component instance. |
| `CurrentOpenUnitId` | `string?` | `—` | Read-only identifier of the currently open drawer (`null` if all closed). |
| `CurrentPowerDraw` | `double` | `—` | Read-only smoothed total rack power draw in kW. |
| `ActiveUnits` | `IReadOnlyList<ServerRackUnit>` | `—` | Read-only list of currently active rack units. |
| `Announcement` | `string?` | `—` | Read-only latest polite live announcement (fault, restart, or recovery summary). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root card container. |
| `Style` | `string?` | `null` | Additional inline CSS declarations merged onto the root card container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, live Poisson blinks, fan spin, and power-cycle waves. |
| `Reduced` | `1` | Reduced motion: short drawer fades and steady lights/fans while telemetry still updates. |
| `Off` | `2` | Snaps drawers and sequences immediately without spatial motion. |

### `ServerRackUnit` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Unique identifier of the unit within the rack; falls back to `Name` when empty. |
| `Name` | `string` | `""` | Short hostname displayed on the faceplate, such as `"api-03"`. |
| `Role` | `string?` | `null` | Short workload subtitle displayed beneath `Name`. |
| `Kind` | `ServerRackUnitKind` | `ServerRackUnitKind.Server` | Hardware faceplate layout: `Server`, `Switch`, or `Storage`. |
| `Size` | `int` | `1` | Rack height in U: `1` (1U) or `2` (2U). |
| `Load` | `double` | `0.4` | Typical CPU load in `[0, 1]`. |
| `Memory` | `double` | `0.5` | Typical memory utilization in `[0, 1]`. |
| `Network` | `double` | `2.0` | Typical network throughput in Gb/s. |
| `Status` | `ServerRackUnitStatus` | `ServerRackUnitStatus.Healthy` | Current operational status (`Error` triggers amber pulse and fault banner). |
| `Issue` | `string?` | `null` | Fault summary displayed on the lid readout while `Status` is `Error`. |
| `UptimeDays` | `double` | `30` | Initial uptime in days when the rack mounts. |

### `ServerRackUnitKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Server` | `0` | A 1U server with horizontal vent slots or a 2U server with spinning fans behind a honeycomb grille. |
| `Switch` | `1` | A top-of-rack network switch with 24 RJ45 ports and per-port activity lights. |
| `Storage` | `2` | A storage shelf with 12 hot-swap drive bays and per-drive activity lights. |

### `ServerRackUnitStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Healthy` | `0` | The unit is operating normally. |
| `Error` | `1` | The unit reports a fault: its health light pulses amber and its lid displays `Issue`. |
| `Restarting` | `2` | The unit is mid-power-cycle (shutdown, off, lamp test, and boot). |

### `ServerRackOpenUnitChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldUnitId` | `string?` | `—` | Identifier of the previously open unit, or `null` if all drawers were closed. |
| `NewUnitId` | `string?` | `—` | Identifier of the newly open unit, or `null` if all drawers are now closed. |

### `ServerRackPowerCycleEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Unit` | `ServerRackUnit` | `—` | The rack unit that started power cycling. |

### `ServerRackUnitStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `UnitId` | `string` | `—` | Identifier of the unit whose status changed. |
| `Unit` | `ServerRackUnit` | `—` | The rack unit instance whose status changed. |
| `OldStatus` | `ServerRackUnitStatus` | `—` | Previous operational status. |
| `NewStatus` | `ServerRackUnitStatus` | `—` | New operational status. |

## Related

- [Metric card](/arc/metric-card): Single KPI summary card without physical rack layout.
- [Sparkline](/arc/sparkline): Inline trend line for telemetry metrics.
- [Data grid](/arc/data-grid): Tabular host inventory for dozens or hundreds of nodes.
- [Activity rings](/arc/activity-rings): Concentric completion gauges for multi-goal telemetry.

## Source

- `src/AwA.Arc.Special.Visuals/Data/ServerRack.cs`
- NuGet package: `AwAUI.Arc.Special`
