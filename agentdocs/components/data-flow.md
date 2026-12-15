# Data flow

> Animated event ingestion pipeline from sources through stream and transform to warehouse.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.DataFlow`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/data-flow
- Canonical markdown: https://awaui.com/arc/components/data-flow.md
- Generated from AwA.Arc `0.1.9`
- React Arc design counterpart: https://uiarc.dev/components/data-flow (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need animated event ingestion pipeline from sources through stream and transform to warehouse.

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
new DataFlow
{
    EventsPerSecond = 18,
    FilterRatio = 0.14,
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
| `EventsPerSecond` | `double` | `18` | `set` | `configuration` | Upstream event ingestion rate (1–60 events/s). |
| `FilterRatio` | `double` | `0.14` | `set` | `configuration` | Fraction of events filtered out red at the transform stage (0–0.5). |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `DataFlowLabels` | `Default` | `set` | `configuration` | All node titles, readouts, and step captions for localization. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Sources` | `IReadOnlyList<DataFlowSource>?` | `DefaultSources (3)` | `set` | `data` | Up to 4 event producer nodes with Lucide glyphs. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `DashboardUpdates` | `long` | `not extracted` | `get` | `read-only` | Read-only dashboard updates state exposed by the component. |
| `EventsFiltered` | `long` | `not extracted` | `get` | `read-only` | Read-only events filtered state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `RowsStored` | `long` | `not extracted` | `get` | `read-only` | Read-only rows stored state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | `get` | `read-only` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | `get` | `read-only` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | `get` | `read-only` | Read-only step count state exposed by the component. |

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

### `DataFlowLabels` (class)

Every visible word of a DataFlow (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Stream` | `string` | `` | Text data supplied by the consuming application. |
| `StreamDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Transform` | `string` | `` | Text data supplied by the consuming application. |
| `TransformDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Warehouse` | `string` | `` | Text data supplied by the consuming application. |
| `WarehouseDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Realtime` | `string` | `` | Text data supplied by the consuming application. |
| `RealtimeDetail` | `string` | `` | Text data supplied by the consuming application. |
| `EventsPerSecond` | `Func<int, string>` | `` | How many events per second the sources emit (clamped to 1–60; default 18). |
| `Rows` | `Func<long, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Updates` | `Func<long, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Ingest` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TransformStep` | `string` | `` | Text data supplied by the consuming application. |
| `StoreStep` | `string` | `` | Text data supplied by the consuming application. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

### `DataFlowSource` (record)

A source of events in a DataFlow (name/title and an optional short detail line).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |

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

## Implementation notes

An animated data pipeline matching official `TKCode.Arc.DataFlow` 1:1: events leave their sources, queue up in an event stream (with live buffer meter), are validated and enriched in batches (with a spinning busy indicator and red filtered drops), and land in a columnar warehouse with live dashboard fan-out. Clicking any stage highlights that step or emits a burst from a source node.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated event ingestion pipeline from sources through stream and transform to warehouse.
- An animated data pipeline matching official `TKCode.Arc.DataFlow` 1:1: events leave their sources, queue up in an event stream (with live buffer meter), are validated and enriched in batches (with a spinning busy indicator and red filtered drops), and land in a columnar warehouse with live dashboard fan-out.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Event ingestion & batch transform pipeline

Events stream from Web app, Mobile, and Webhooks into a buffered event stream (live depth meter), pull into batch Transform (spinning busy ring + red filtered drops), and commit to Warehouse and live Dashboards. Hover any node to trace its edges or click a source to emit a burst.

````csharp
new DataFlow
{
    EventsPerSecond = 18,
    FilterRatio = 0.14,
};
````

### Custom sources & reduced-motion poster

Supply up to 4 custom domain sources and inspect the calm steady-state poster frame under Reduced motion.

````csharp
new DataFlow
{
    Title = "Billing Telemetry Pipeline",
    MotionLevelOverride = ArcMotionLevel.Reduced,
    Sources =
    [
        new("Checkout API", "Stripe webhooks"),
        new("Metering", "usage counters"),
        new("Invoicing", "ledger events"),
        new("Alerts", "threshold triggers"),
    ],
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable framed PaintSurface canvas host for animated technical diagrams.
- [Multi-region failover](https://awaui.com/arc/components/multi-region-failover.md): Interactive global load balancer with primary region failover and replica promotion.
- [Payment flow](https://awaui.com/arc/components/payment-flow.md): Animated card tokenization, issuer authorization and merchant settlement flow.
- [Vector search](https://awaui.com/arc/components/vector-search.md): Interactive cosine-similarity embedding projection and Top-K nearest-neighbor search.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/DataFlow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
