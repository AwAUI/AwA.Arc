---
title: "Multi-region failover"
summary: "2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber."
---

<Demo name="2.5D isometric failover stage" />

## When to use

`MultiRegionFailover` renders an interactive 2.5D isometric architecture stage illustrating how a global load balancer monitors regional health, removes a failing region from rotation after three failed `GET /healthz` checks, shifts 100% of traffic to the healthy standby region, and slowly warms the recovered region back to a 50/50 split. It belongs on reliability documentation, runbook rehearsal pages, and architectural overviews.

- **Reliability pages for global APIs**: explain to customers why checkout or core API endpoints stay online during a regional outage in `us-east-1`, showing the live traffic split and `GET /healthz` / `200 OK` probes.
- **On-call runbook rehearsals**: set `IsAutomatic="false"` and wire drill buttons to `FailRegion(0)` and `RecoverRegion(0)` (or let operators click the primary isometric platform directly) so teams can rehearse failover and slow-start recovery.
- **Multi-region architecture comparisons**: customize `Regions`, `PrimaryRegionLabel`, `SecondaryRegionLabel`, `Hostname`, `RequestsPerSecond`, and `LatencyMs` to mirror your production topology.
- **Data residency and failover documentation**: communicate which backup region absorbs traffic when the primary goes out of rotation.

## When not to use

- **Displaying live production incident status**: use [Alert](/arc/alert) or [Badge](/arc/badge) with actual health telemetry. `MultiRegionFailover` plays a deterministic state-machine story and must not replace production monitoring.
- **Plotting historical uptime, p99 latency, or error rates**: use [Line chart](/arc/line-chart) or [Gauge](/arc/gauge) for measured metrics.
- **Listing health across many regions or clusters**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when operators need to sort and inspect dozens of endpoints.
- **Step-by-step operator checklists**: use [Stepper](/arc/stepper) for interactive runbook checklists that wait for human confirmation before advancing.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

By default `IsAutomatic` is `true` and `Controls` is `true`, cycling continuously through all 6 stages (`Balanced → Degrade → Fail over → One region → Recover → Rebalance`) over a 21-second loop (`3.5s` per stage).

```xml
@using AwA.Arc

<MultiRegionFailover Hostname="api.acme.dev"
                     RequestsPerSecond="12000"
                     LatencyMs="38"
                     Controls="true"
                     Speed="1" />
```

```csharp
var failover = new MultiRegionFailover
{
    Hostname = "edge.northwind.cloud",
    RequestsPerSecond = 24_000,
    LatencyMs = 29,
    Regions = ["us-west-2", "ap-northeast-1"],
    PrimaryRegionLabel = "US West",
    SecondaryRegionLabel = "Tokyo",
    PrimaryRegionChanged = code => Console.WriteLine($"Active primary: {code}"),
};
```

### Anatomy

1. **Users platform** (left isometric slab): emits 15 pooled request dots along parabolic 3D arcs with ground-plane floor shadows toward the load balancer (`Hostname` displayed underneath).
2. **Global load balancer pedestal** (center two-tier slab): displays a circular weight dial and traffic split bar, continuously updating the percentage routed to each region.
3. **Two six-instance isometric region slabs** (top-right primary, bottom-right secondary): each slab houses 6 isometric instance cubes that flash on request arrival, turn danger-red as instances fail (`1..6`), and recover progressively during warm-up.
4. **Moving health-check probes**: animated `GET /healthz` and `200 OK` status pills travel along the primary arc during degradation, failover, and recovery stages (`1`–`4`).
5. **6-step interactive scrubber and caption** (`Controls`): a bottom scrubber bar (`Balanced`, `Degrade`, `Fail over`, `One region`, `Recover`, `Rebalance`) with a built-in play/pause button and narration caption below.

### Custom regions & reduced-motion failover frame

Supply `Regions` (e.g., `["us-west-2", "ap-northeast-1"]`) along with optional friendly names (`PrimaryRegionLabel`, `SecondaryRegionLabel`), `RequestsPerSecond` (`500`–`500,000`), and `LatencyMs` (`5`–`500`). Under `Reduced` or `Off` motion, the stage renders the settled failover state and lets readers click steps on the scrubber bar to inspect settled frames without continuous motion.

<Demo name="Custom regions & reduced-motion failover frame" />

### Interactive drills and programmatic control

- **Clicking platforms or scrubber steps**: clicking any of the 6 scrubber pills calls `GoToStep(i)` directly; clicking the primary region slab toggles between `FailRegion(0)` and `RecoverRegion(0)`.
- **Manual drill mode**: set `IsAutomatic="false"` to keep traffic balanced indefinitely until `FailRegion(regionIndex)` or `RecoverRegion(regionIndex)` is called.
- **Events**: `PrimaryRegionChanged` (`Action<string>`) receives the promoted region code (e.g. `"eu-west-1"`), and `PrimaryRegionIndexChanged` (`EventHandler<int>`) emits the 0-based index. `GetRegionHealth(int)` returns `RegionHealth` (`Healthy`, `Degraded`, `Down`, `Recovering`).

### Composition and shell properties

`MultiRegionFailover` inherits `Illustration` and supports `Class`, `Rest`, `Ref`, `Labels` (`MultiRegionFailoverLabels`), `IsCaptionVisible`, and `MotionLevelOverride`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **21s 6-stage loop**: `Balanced` (`0`–`3.5s`), `Degrade` (`3.5`–`7.0s`, cubes fail `1..6` and 3 health checks fail), `Fail over` (`7.0`–`10.5s`, cubic ease-in-out weight shift `50% → 0%`), `One region` (`10.5`–`14.0s`, standby serves 100% with zero errors), `Recover` (`14.0`–`17.5s`, 3 consecutive `200 OK` probes pass), and `Rebalance` (`17.5`–`21.0s`, slow-start ramps weight `0% → 50%`).
- **Hover spring**: hovering any isometric platform smoothly slows request traffic via a critically damped spring (`omega = 9.0`, target `0.35×`) and pops up a detail tag.
- **Reduced / Off**: disables the `UIClock` loop and shows the settled failover frame while still allowing interactive step switching via `GoToStep` or scrubber clicks.

## Accessibility and keyboard

- Exposes `role="region"`, `tabindex="0"`, `aria-label` (via `Label`), and `aria-description` synced to `CurrentCaption`.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the illustration stage. |
| `ArrowLeft` / `ArrowRight` | Steps backward or forward across the 6 failover stages (wrapping around). |
| `Home` / `End` | Jumps to stage `0` (`Balanced`) or stage `5` (`Rebalance`). |
| `Space` / `Enter` | Toggles playback (`Play` / `Pause`). |
| `R` | Resets the stage back to `Balanced` (`Step 0`). |

## API reference

Public properties, events, and methods on `MultiRegionFailover`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Hostname` | `string` | `"api.acme.dev"` | Hostname displayed beneath the load balancer pedestal. |
| `RequestsPerSecond` | `double` | `12000` | Total worldwide request rate (`500`–`500,000`). |
| `LatencyMs` | `double` | `38` | Baseline p50 latency in ms at 50/50 split (`5`–`500`). |
| `Regions` | `IReadOnlyList<string>?` | `us-east-1, eu-west-1` | Region codes (2 or 3 items) displayed on the isometric slabs. |
| `PrimaryRegionLabel` | `string?` | `auto` | Optional display name override for the primary region (e.g. `"US East"`). |
| `SecondaryRegionLabel` | `string?` | `auto` | Optional display name override for the secondary region (e.g. `"EU West"`). |
| `IsAutomatic` | `bool` | `true` | Automatically loops through all 6 stages; set `false` for manual outage drills. |
| `Controls` | `bool` | `true` | Shows the bottom 6-step scrubber bar and play/pause button. |
| `Labels` | `MultiRegionFailoverLabels` | `MultiRegionFailoverLabels` | Localized node labels, health statuses, step names, and captions. |
| `AccentColor` | `Color?` | `Theme Accent` | Optional accent color override. |
| `Title` / `Badge` / `Caption` | `string?` | `null` | Optional title, badge, and static caption override. |
| `Label` | `string?` | `DefaultAccessibleLabel` | Accessible region name (`aria-label`). |
| `CanvasWidth` / `CanvasHeight` | `float` | `560 / 220` | Requested logical dimensions (stage scene scales from `960 × 616`). |
| `DefaultPlaying` / `IsPlaying` / `Paused` | `bool / bool?` | `true / null / null` | Uncontrolled default and controlled playback state. |
| `Speed` | `double` | `1` | Playback speed multiplier (`0.25`–`4.0`). |
| `ShowControls` / `IsCaptionVisible` / `IsPlaybackButtonVisible` | `bool` | `true` | Toggles chrome visibility. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance motion level override (`Full`, `Reduced`, `Off`). |
| `PrimaryRegionChanged` | `Action<string>?` | `null` | Callback invoked with the promoted region code when traffic shifts. |
| `PrimaryRegionIndexChanged` | `event EventHandler<int>?` | `—` | Raised with the 0-based index of the promoted region. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback pauses or resumes. |
| `OnStepChanged` / `StepChanged` | `Action / event` | `null` | Invoked when the active stage (`0`–`5`) changes. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Base `Illustration` custom paint callback. |
| `Class` / `Rest` | `string? / AttributeDictionary?` | `null` | Additional utility classes and forwarded attributes. |
| `PrimaryRegion` / `TrafficRegion` | `int` | `0 / 0` | Read-only indices of the current primary and active traffic regions. |
| `ActivePrimaryName` | `string` | `read-only` | Region code of the currently promoted primary region. |
| `Step` / `StepCount` | `int` | `0 / 6` | Current stage (`0`–`5`) and total stage count (`6`). |
| `CurrentCaption` | `string` | `read-only` | Active narration caption for the current stage. |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `read-only` | Playback, timer, and poster state flags. |
| `HoveredNodeId` | `string?` | `read-only` | Active hovered platform (`"users"`, `"balancer"`, `"primary"`, `"secondary"`), or `null`. |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `read-only` | Active packet count and diagnostic counters. |
| `GoToStep(int)` / `FailRegion(int)` / `RecoverRegion(int)` / `GetRegionHealth(int)` | `methods` | `—` | Jump to stage `0`–`5`, trigger outage/recovery drills, or query `RegionHealth`. |

## Supporting types

### `RegionHealth` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Healthy` | `0` | All instances passing health checks and serving traffic normally. |
| `Degraded` | `1` | Instances failing incrementally while `GET /healthz` probes begin failing. |
| `Down` | `2` | All instances down; region taken out of rotation by the global load balancer. |
| `Recovering` | `3` | Region passing `200 OK` probes and warming back up via slow-start rebalance. |

### `MultiRegionFailoverLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Users` / `UsersDetail` / `UsersHover` | `string` | `"Users"` / `"Worldwide"` / `"Every request goes to one hostname"` | Localized labels and hover tag for the users platform. |
| `Balancer` / `BalancerDetail` / `BalancerHover` | `string` | `"Load balancer"` / `"api.acme.dev"` / `"Checks each region..."` | Localized labels and hover tag for the global load balancer pedestal. |
| `PrimaryHover` / `SecondaryHover` | `string` | `"Six instances in Virginia"` / `"Six instances in Ireland..."` | Hover detail tags for primary and secondary region slabs. |
| `Healthy` / `NoErrors` / `OutOfRotation` / `Recovering` | `string` | `"Healthy"` / `"No errors"` / `"Out of rotation"` / `"Recovering"` | Status pill text shown on region platforms. |
| `StepBalanced` / `StepDegrade` / `StepFailOver` / `StepOneRegion` / `StepRecover` / `StepRebalance` | `string` | `"Balanced"` … `"Rebalance"` | Labels for the 6 interactive scrubber buttons. |
| `BalancedCaption` / `FailOverCaption` / `RebalanceCaption` | `Func<string, string, string>` | Localized templates | Dynamic caption formatters receiving `(primaryName, secondaryName)`. |
| `DegradeCaption` / `OneRegionCaption` / `RecoverCaption` | `Func<string, string>` | Localized templates | Dynamic caption formatters receiving a single region display name. |
| `Summary` | `string` | `"A global load balancer detects..."` | Static summary caption shown under reduced motion. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 2.5D parabolic request arcs, health probes, and spring hover slowdown. |
| `Reduced` | `1` | Static settled failover snapshot; scrubber buttons remain interactive. |
| `Off` | `2` | Static snapshot with continuous timers disabled. |

## Related

- [Illustration](/arc/illustration): Reusable retained `DrawingSurface` host for animated Arc architectural illustrations.
- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with live fee deduction.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane with topic clusters, index graph hops, and Top-K retrieval.

## Source

- `src/AwA.Arc.Extras/Illustrations/MultiRegionFailover.cs`
- NuGet package: `AwAUI.Arc`
