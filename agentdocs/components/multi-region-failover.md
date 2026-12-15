# Multi-region failover

> Interactive global load balancer with primary region failover and replica promotion.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.MultiRegionFailover`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/multi-region-failover
- Canonical markdown: https://awaui.com/arc/components/multi-region-failover.md
- Generated from AwA.Arc `0.1.9`
- React Arc design counterpart: https://uiarc.dev/components/multi-region-failover (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive global load balancer with primary region failover and replica promotion.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new MultiRegionFailover
{
    Regions = ["us-east-1", "eu-west-1", "ap-southeast-1"],
    IsAutomatic = true,
    PrimaryRegionChanged = region => Log($"Promoted {region}"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Badge` | `string?` | `null` | `set` | `configuration` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | `set` | `configuration` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | `set` | `configuration` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Caption text rendered with the component. |
| `DefaultPlaying` | `bool` | `true` | `set` | `configuration` | Controls the default playing behavior or state. |
| `IsAutomatic` | `bool` | `true` | `set` | `configuration` | Plays the full outage → failover → recovery → failback loop automatically. |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `MultiRegionFailoverLabels` | `MultiRegionFailoverLabels` | `set` | `configuration` | Node titles, badges and caption text of the diagram. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Regions` | `IReadOnlyList<string>?` | `3 regions` | `set` | `data` | 2 or 3 cloud region frames. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `PrimaryRegionChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked with the promoted region name. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `PrimaryRegion` | `int` | `not extracted` | `get` | `read-only` | Read-only primary region state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | `get` | `read-only` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | `get` | `read-only` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | `get` | `read-only` | Read-only step count state exposed by the component. |
| `TrafficRegion` | `int` | `not extracted` | `get` | `read-only` | Read-only traffic region state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `IllustrationPalette` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Background` | `Color` | `` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `` | Structured data supplied by the consuming application. |
| `Ink` | `Color` | `` | Structured data supplied by the consuming application. |
| `Secondary` | `Color` | `` | Structured data supplied by the consuming application. |
| `Muted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Success` | `Color` | `` | Structured data supplied by the consuming application. |
| `SuccessSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `` | Structured data supplied by the consuming application. |
| `WarningSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `` | Structured data supplied by the consuming application. |
| `DangerSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series1` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series2` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series3` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series4` | `Color` | `` | Structured data supplied by the consuming application. |

### `MultiRegionFailoverLabels` (class)

Every visible word of a MultiRegionFailover (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Users` | `string` | `` | Text data supplied by the consuming application. |
| `UsersDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Balancer` | `string` | `` | Text data supplied by the consuming application. |
| `BalancerDetail` | `string` | `` | Text data supplied by the consuming application. |
| `App` | `string` | `` | Text data supplied by the consuming application. |
| `AppDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Database` | `string` | `` | Text data supplied by the consuming application. |
| `Primary` | `string` | `` | Text data supplied by the consuming application. |
| `Replica` | `string` | `` | Text data supplied by the consuming application. |
| `CatchingUp` | `string` | `` | Text data supplied by the consuming application. |
| `Unavailable` | `string` | `` | Text data supplied by the consuming application. |
| `Healthy` | `string` | `` | Text data supplied by the consuming application. |
| `Degraded` | `string` | `` | Text data supplied by the consuming application. |
| `Down` | `string` | `` | Text data supplied by the consuming application. |
| `Recovering` | `string` | `` | Text data supplied by the consuming application. |
| `FailingOver` | `string` | `` | Text data supplied by the consuming application. |
| `Promoted` | `string` | `` | Text data supplied by the consuming application. |
| `ServedBy` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `FailoverTime` | `Func<double, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Steady` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Failing` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Shifted` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PromotedStep` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Recovered` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Failback` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

An animated multi-region deployment matching official `TKCode.Arc.MultiRegionFailover` 1:1: a global load balancer routes users to the active region while its primary database replicates to standby regions. Failing a region degrades health checks, shifts traffic, promotes a standby database, and supports recovery catch-up and planned failback. Click any region frame or use FailRegion / RecoverRegion to drive drills interactively.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Interactive global load balancer with primary region failover and replica promotion.
- An animated multi-region deployment matching official `TKCode.Arc.MultiRegionFailover` 1:1: a global load balancer routes users to the active region while its primary database replicates to standby regions.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Active-standby multi-region failover

Global load balancer routes worldwide users to the active primary region while streaming green replication packets across standby regions. Click any region box directly on the canvas or use the Fail button to simulate a regional outage and automatic database promotion.

````csharp
new MultiRegionFailover
{
    Regions = ["us-east-1", "eu-west-1", "ap-southeast-1"],
    IsAutomatic = true,
    PrimaryRegionChanged = region => Log($"Promoted {region}"),
};
````

### Two-region manual drill

Set IsAutomatic = false and supply two regions to run on-demand failover drills by clicking either region frame.

````csharp
new MultiRegionFailover
{
    Regions = ["us-west-2", "eu-west-1"],
    IsAutomatic = false,
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable framed PaintSurface canvas host for animated technical diagrams.
- [Data flow](https://awaui.com/arc/components/data-flow.md): Animated event ingestion pipeline from sources through stream and transform to warehouse.
- [Payment flow](https://awaui.com/arc/components/payment-flow.md): Animated card tokenization, issuer authorization and merchant settlement flow.
- [Vector search](https://awaui.com/arc/components/vector-search.md): Interactive cosine-similarity embedding projection and Top-K nearest-neighbor search.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/MultiRegionFailover.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
