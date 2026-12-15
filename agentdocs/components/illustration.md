# Illustration

> Reusable framed PaintSurface canvas host for animated technical diagrams.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.Illustration`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/illustration
- Canonical markdown: https://awaui.com/arc/components/illustration.md
- Generated from AwA.Arc `0.1.9`
- React Arc design counterpart: https://uiarc.dev/components/illustration (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need reusable framed PaintSurface canvas host for animated technical diagrams.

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
new Illustration
{
    Title = "Edge Request Lifecycle",
    Badge = "60fps retained",
    Caption = "Packets travel from Edge PoP → API Gateway → Redis Cache → Primary Store.",
    OnPaint = (dc, bounds, phase, pal) => PaintEdgeLifecycle(dc, bounds, phase, pal),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Badge` | `string?` | `null` | `set` | `configuration` | Optional badge pill rendered next to the title. |
| `CanvasHeight` | `float` | `220` | `set` | `configuration` | Canvas height in logical pixels (default 220 for base host; auto-scaled for built-in scenes unless explicitly set). |
| `CanvasWidth` | `float` | `560` | `set` | `configuration` | Canvas width in logical pixels (default 560). |
| `Caption` | `string?` | `null` | `set` | `configuration` | The caption of the step. |
| `DefaultPlaying` | `bool` | `true` | `set` | `configuration` | Initial uncontrolled playback state (default true). |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Shows the caption line under the diagram (default true, matching TKCode.Arc). |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Shows the play / pause button (default true, matching TKCode.Arc). |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controlled playback state. |
| `Label` | `string?` | `Per-scene` | `set` | `configuration` | Accessible region name exposed to screen readers. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (Full, Reduced, or Off). |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Shows playback controls (play/pause, replay, speed) when true (default true). |
| `Speed` | `double` | `1` | `set` | `configuration` | Playback speed multiplier (clamped to 0.25–4, default 1). |
| `Title` | `string?` | `null` | `set` | `configuration` | Header title displayed above the illustration canvas (optional). |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when playback pauses or resumes. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Custom retained DrawingSurface paint delegate. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Callback invoked when the story moves to another step. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Total number of times Build executed (must stay constant across animation frames). |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Packets currently alive in the fixed 64-slot pool. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Total number of times the stage DrawingSurface painted. |
| `SceneNodeCount` | `int` | `not extracted` | `get` | `read-only` | Nodes in the scene graph (including hidden anchors). |
| `StaticLayerRebuildCount` | `int` | `not extracted` | `get` | `read-only` | Total number of times the cached static layer DisplayList was re-recorded. |
| `Step` | `int` | `not extracted` | `get` | `read-only` | The step now shown (0-based). |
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

Shared framed host and retained scene-graph engine for animated Arc technical illustrations (DataFlow, MultiRegionFailover, PaymentFlow, VectorSearch). Can also be used directly with OnPaint for custom animated architecture diagrams. Renders onto a retained two-layer DrawingSurface (cached static DisplayList + zero-allocation motion layer) with zero per-frame DOM rebuilds.

Use Illustration directly for bespoke technical architecture diagrams or one of the four built-in scenes (DataFlow, MultiRegionFailover, PaymentFlow, VectorSearch).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Reusable framed PaintSurface canvas host for animated technical diagrams.
- Shared framed host and retained scene-graph engine for animated Arc technical illustrations (DataFlow, MultiRegionFailover, PaymentFlow, VectorSearch).
- Can also be used directly with OnPaint for custom animated architecture diagrams.
- Renders onto a retained two-layer DrawingSurface (cached static DisplayList + zero-allocation motion layer) with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Renders onto a retained two-layer DrawingSurface (cached static DisplayList + zero-allocation motion layer) with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Retained DrawingSurface diagram host

Framed architecture diagram host with cached dotted backdrop, Play/Pause/Replay/Speed controls, keyboard shortcuts (Space/Enter/R), and custom OnPaint vector callback.

````csharp
new Illustration
{
    Title = "Edge Request Lifecycle",
    Badge = "60fps retained",
    Caption = "Packets travel from Edge PoP → API Gateway → Redis Cache → Primary Store.",
    OnPaint = (dc, bounds, phase, pal) => PaintEdgeLifecycle(dc, bounds, phase, pal),
};
````

### Reduced motion poster frame

Under Reduced or Off motion, Illustration automatically renders a calm static poster frame and stops its animation clock immediately.

````csharp
new Illustration
{
    Title = "Static Topology Snapshot",
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Data flow](https://awaui.com/arc/components/data-flow.md): Animated event ingestion pipeline from sources through stream and transform to warehouse.
- [Multi-region failover](https://awaui.com/arc/components/multi-region-failover.md): Interactive global load balancer with primary region failover and replica promotion.
- [Payment flow](https://awaui.com/arc/components/payment-flow.md): Animated card tokenization, issuer authorization and merchant settlement flow.
- [Vector search](https://awaui.com/arc/components/vector-search.md): Interactive cosine-similarity embedding projection and Top-K nearest-neighbor search.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/Illustration.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
