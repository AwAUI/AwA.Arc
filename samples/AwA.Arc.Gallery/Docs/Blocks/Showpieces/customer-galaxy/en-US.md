---
title: "Customer galaxy"
summary: "Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals."
---

<Demo name="Customer galaxy" />

## When to use

`CustomerGalaxy` plots up to thousands of customer accounts as luminous stars on a retained canvas: dot area scales with monthly recurring revenue (`MrrUsd`), and color encodes account health (`Growing`, `Steady`, `Cooling`, `At risk`). In the default `"all"` overview, accounts form a tilted 2-armed spiral galaxy (`0.028 rad/s` rotation when `AutoRotate` is enabled, pausing smoothly under the pointer). Switching the grouping mode morphs every account on staggered wander + clockwise swirl springs into non-overlapping sunflower-packed clusters by `Plan`, `Region`, `Health`, or `Industry`, while a synchronized summary panel totals MRR, cluster share, and top accounts.

- **Customer success weekly reviews**: group by `health` and double-click or click the `"At risk"` cluster row to isolate large red renewals and inspect their `Owner` and `Note` on hover.
- **Executive revenue reviews**: group by `plan` to compare MRR concentration across `Solo`, `Team`, `Business`, and `Corporate` tiers alongside account counts.
- **Regional territory planning**: group by `region` and fly into an individual territory (`FlyToCluster`) so account executives can inspect their largest renewals first.
- **Board and portfolio overviews**: leave `AutoRotate = true` on the overview stage to surface total MRR, health distribution, and top strategic accounts at a glance.

## When not to use

- **Comparing a handful of categories**: a galaxy pays off with dozens to thousands of accounts; use [Bar chart](/arc/bar-chart) or [Donut chart](/arc/donut-chart) for five summary buckets.
- **Auditing many account columns side by side**: `CustomerGalaxy` displays one hovered or selected account card at a time; use [Data grid](/arc/data-grid) or [Table](/arc/table) for tabular sorting and multi-column comparison.
- **Tracking revenue trends over time**: the galaxy represents a current-state snapshot; use [Line chart](/arc/line-chart) or [Streamgraph](/arc/streamgraph) for time-series trajectories.
- **Exact proportional part-to-whole areas**: circular sunflower packing leaves small interstitial gaps; use [Treemap](/arc/treemap) or [Waffle chart](/arc/waffle-chart) when exact rectangular areas are required.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<CustomerGalaxy Title="Customer galaxy"
                Subtitle="2,400 accounts sized by monthly revenue and colored by health."
                InitialGroupMode="all"
                AutoRotate="true"
                SidePanel="true" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var galaxy = new CustomerGalaxy
{
    Title = "Strategic renewals",
    Subtitle = "Focused executive book of enterprise accounts.",
    Customers =
    [
        new("s1", "Orbital Health", "Corporate", "Growing", 480_000, 620, 0, 0, "Aurora", "Biotech", "Ada Abernathy", "Second team onboarded"),
        new("s2", "Aether Bank", "Corporate", "Steady", 410_000, 540, 0, 0, "Meridian", "Banking", "Bruno Castellan", "Quarterly review done"),
        new("s3", "Boreal Energy", "Corporate", "At risk", 295_000, 360, 0, 0, "Highlands", "Analytics", "Dario Eastbrook", "Renewal in 12 days"),
    ],
    InitialGroupMode = "plan",
    SidePanel = true,
};
```

### Examples

#### Clusters

Start directly in `"plan"` grouping (`InitialGroupMode="plan"`) with sunflower-packed discs and two-line floating cluster headers.

<Demo name="Clusters" />

#### Focused cluster

Combine `InitialGroupMode="region"` with `InitialFocusCluster="Meridian"` to open zoomed into a single cluster while sibling clusters dim and totals reflect only that scope.

<Demo name="Focused cluster" />

#### Side panel

Set `SidePanel="true"` to dock the MRR total, breakdown rows, and top 5 accounts in a `260px` column beside a taller `440px` stage.

<Demo name="Side panel" />

#### Your data · Strategic accounts

Pass any custom `IReadOnlyList<GalaxyCustomer>` dataset into `Customers` while keeping automatic spiral packing, swirl morphing, and `1×`–`9×` pan/zoom.

<Demo name="Your data · Strategic accounts" />

#### Narrow container

Setting `CompactLayout = true` stacks the totals, cluster breakdown, and top accounts into a single column beneath the `360px` stage.

<Demo name="Narrow container" />

### Anatomy and states

1. **Header and grouping switcher**: Displays `Title`, `Subtitle`, and a `SegmentedControl` for `"all"`, `"plan"`, `"region"`, `"health"`, and `"industry"`.
2. **Stage (`DrawingSurface`)**: Batches up to thousands of stars into radius-bucketed `FillCircles` calls and caches stationary frames in a retained `DisplayList`. Displays floating cluster titles/subtitles, a hover tooltip card (`MrrUsd/mo · Tier · Owner` + `HealthBand`), a bottom-left gesture hint pill, a `"← Show all"` pill when a cluster is focused, and a bottom-right floating zoom bar (`−`, live zoom readout, `+`, `Fit`).
3. **Health legend**: Color-coded pills beneath the stage showing `Growing`, `Steady`, `Cooling`, and `At risk` account counts.
4. **Totals and breakdown panel**: Displays scope MRR and account count, clickable cluster rows (with MRR and portfolio share `%`) that trigger `FlyToCluster`, and the top 5 accounts (clickable via `SelectCustomer`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Spiral rotation (`AutoRotate`)**: Rotates the spiral overview gently at `0.028 rad/s` under `ArcMotionLevel.Full`, easing smoothly to a halt while the pointer rests inside the stage.
- **Swirl morphing**: Switching grouping modes (`SetGroupMode`) animates stars along staggered wander and clockwise swirl springs (`ShowpieceCamera2D`) into packed cluster discs.
- **Camera flights & zoom**: Double-clicking a cluster or choosing a breakdown row flies the camera smoothly to frame the cluster and dims sibling clusters; wheel/Ctrl+wheel/pinch and button zooms anchor around the cursor or center between `1×` and `9×` with rubber-band bounds settling.
- **Reduced & Off modes**: Honors `MotionLevel` and `ArcThemeManager.MotionLevel`, disabling ambient rotation and snapping grouping morphs, dimming, and camera flights cleanly.

## Accessibility and keyboard

- The `DrawingSurface` stage is focusable (`tabindex="0"`), while the grouping `SegmentedControl`, floating zoom controls, `"← Show all"` button, breakdown rows, and top-account buttons are standard keyboard-navigable buttons.
- Grouping transitions, focused cluster changes, and account selections are announced via `BlockAnnouncer` (`role="status"`, `aria-live="polite"`).
- Health state is reinforced with labeled legend counts (`Growing`, `Steady`, `Cooling`, `At risk`) and text badges inside hover detail cards so color is never the sole indicator.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `+` / `=` | Zooms the galaxy stage in by `1.6×`. |
| `-` / `_` | Zooms the galaxy stage out by `1.6×`. |
| `0` / `Home` / `Escape` | Resets zoom, pan, cluster focus, and account selection (`ResetView`). |
| `Tab` | Moves focus across the grouping switcher, stage, zoom controls, cluster rows, and account rows. |

## API reference

Public properties and methods on `CustomerGalaxy` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Customer galaxy"` | Primary title displayed above the stage. |
| `Subtitle` | `string` | `"2,400 accounts sized by monthly revenue and colored by health."` | Descriptive subtitle displayed beneath `Title`. |
| `Customers` | `IReadOnlyList<GalaxyCustomer>` | `DefaultCustomers (2,400)` | Account dataset rendered as stars (~$6M combined MRR in the seeded dataset). |
| `InitialGroupMode` | `string` | `"all"` | Starting layout mode: `"all"`, `"plan"`, `"region"`, `"health"`, or `"industry"`. |
| `InitialFocusCluster` | `string?` | `null` | Optional cluster label or key focused immediately on mount. |
| `AutoRotate` | `bool` | `false` | Enables gentle `0.028 rad/s` rotation in overview mode, pausing on pointer hover. |
| `SidePanel` | `bool` | `false` | Docks the totals, breakdown, and top accounts in a `260px` column beside the stage. |
| `CompactLayout` | `bool` | `false` | Forces single-column stacking below the stage for narrow containers. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides `ArcThemeManager.MotionLevel` for this component instance. |
| `OnReady` | `Action<CustomerGalaxy>?` | `null` | Invoked once after mount when the component is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGroupMode` | `string` | `"all"` | Read-only active grouping key (`"all"`, `"plan"`, `"region"`, `"health"`, or `"industry"`). |

### Imperative methods

| Method | Signature | Description |
| --- | --- | --- |
| `SetGroupMode` | `void SetGroupMode(string mode)` | Morphs stars between `"all"` (or `"galaxy"`) and `"plan"`, `"region"`, `"health"`, or `"industry"`. |
| `FlyToCluster` | `void FlyToCluster(string name, int index = -1)` | Flies the camera smoothly into the named cluster and dims sibling clusters. |
| `SelectCustomer` | `void SelectCustomer(string id)` | Selects an account by `Id` and flies the camera to at least `3×` zoom on it. |
| `ResetView` | `void ResetView()` | Clears cluster focus and account selection and springs the camera back to fit-all (`1×`). |

## Supporting types

### `GalaxyCustomer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique account identifier used for selection and lookup. |
| `Name` | `string` | `—` | Account display name shown in tooltips and the top-accounts list. |
| `Tier` | `string` | `—` | Plan tier name (for example `"Solo"`, `"Team"`, `"Business"`, `"Corporate"`). |
| `HealthBand` | `string` | `—` | Health status string (`"Growing"`, `"Steady"`, `"Cooling"`, or `"At risk"`). |
| `ArrUsd` | `double` | `—` | Annual recurring revenue in USD; used to compute `MrrUsd` and star radius. |
| `Seats` | `int` | `—` | Licensed seat count for the customer account. |
| `AngleRad` | `double` | `—` | Optional initial spiral angle in radians (`0` lets the layout engine assign spiral coordinates). |
| `RadiusNorm` | `double` | `—` | Optional normalized radial coordinate (`0` lets the layout engine pack by MRR). |
| `Region` | `string` | `"Aurora"` | Geographic or sales region name used by `"region"` clustering. |
| `Industry` | `string` | `"Analytics"` | Industry vertical name used by `"industry"` clustering. |
| `Owner` | `string` | `"Self-serve"` | Account owner displayed inside the hover detail card. |
| `Note` | `string` | `"Usage steady"` | Short status note shown in account details. |
| `MrrUsd` | `double` | `ArrUsd / 12.0` | Computed monthly recurring revenue (`ArrUsd / 12.0`) used for dot sizing and totals. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full swirl morph springs, spiral rotation, and smooth camera flights. |
| `Reduced` | `1` | Reduced motion: disables ambient rotation and jumps layouts directly. |
| `Off` | `2` | Motion disabled: all grouping, focus, and zoom updates snap immediately. |

## Related

- [Activity terrain](/arc/activity-terrain): Weekly 7×24 hourly activity as an interactive 3D bar terrain and heat map.
- [Revenue globe](/arc/revenue-globe): Live global payments map with great-circle arcs and 24-hour UTC replay.
- [Semantic zoom](/arc/semantic-zoom): Continuous 1×–53× organization zoom map from teams to task checklists.
- [Layout morph](/arc/layout-morph): Multi-layout card showcase morphing across Grid, Masonry, List, Stack, Carousel, and Helix.
- [Exploded view](/arc/exploded-view): Interactive 3D screen layer breakdown with story stops.
- [Data grid](/arc/data-grid): Tabular sorting, filtering, and multi-column account comparison.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/CustomerGalaxy.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
