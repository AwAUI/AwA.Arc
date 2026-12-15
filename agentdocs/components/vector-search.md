# Vector search

> Interactive cosine-similarity embedding projection and Top-K nearest-neighbor search.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.VectorSearch`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/vector-search
- Canonical markdown: https://awaui.com/arc/components/vector-search.md
- Generated from AwA.Arc `0.1.9`
- React Arc design counterpart: https://uiarc.dev/components/vector-search (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive cosine-similarity embedding projection and Top-K nearest-neighbor search.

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
new VectorSearch
{
    TopK = 3,
    OnResultsChanged = (query, results) => Log(query, results),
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
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `VectorSearchLabels` | `VectorSearchLabels` | `set` | `configuration` | Step titles, badges and caption text of the diagram. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `TopK` | `int` | `3` | `set` | `configuration` | Number of nearest neighbors highlighted (1–5). |
| `Documents` | `IReadOnlyList<VectorSearchDocument>?` | `DefaultDocuments (32)` | `set` | `data` | Corpus indexed into 256-dim cosine vectors and 2D clusters. |
| `Queries` | `IReadOnlyList<string>?` | `DefaultQueries (3)` | `set` | `data` | Preset questions cycled through automatically. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnResultsChanged` | `Action<string, IReadOnlyList<VectorSearchResult>>?` | `null` | `set` | `callback` | Invoked whenever the active query or ranked results change. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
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
| `Query` | `string` | `not extracted` | `get` | `read-only` | Read-only query state exposed by the component. |
| `Results` | `IReadOnlyList<VectorSearchResult>` | `not extracted` | `get` | `read-only` | Read-only results state exposed by the component. |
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

### `VectorSearchDocument` (record)

A document in a VectorSearch index.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Topic` | `string` | `` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `` | Text data supplied by the consuming application. |

### `VectorSearchLabels` (class)

Every visible word of a VectorSearch (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Model` | `string` | `` | Text data supplied by the consuming application. |
| `ModelDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Header` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Typing` | `string` | `` | Text data supplied by the consuming application. |
| `Embedding` | `string` | `` | Text data supplied by the consuming application. |
| `Comparing` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Answers` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

### `VectorSearchResult` (record)

One result of a VectorSearch query.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Document` | `VectorSearchDocument` | `` | Structured data supplied by the consuming application. |
| `Score` | `double` | `` | Numeric value supplied by the consuming application. |
| `Rank` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

An animated semantic search matching official `TKCode.Arc.VectorSearch` 1:1: a question is typed character by character, embedded by the 256-dimension model into a 16-bar bipolar vector projection, launched into a stress-minimized 2D document map, and matched to its Top-K nearest neighbors by cosine similarity with animated similarity rays, search ring, and ranked score bars. Click any document point or result row to search it live.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- An animated semantic search matching official `TKCode.Arc.VectorSearch` 1:1: a question is typed character by character, embedded by the 256-dimension model into a 16-bar bipolar vector projection, launched into a stress-minimized 2D document map, and matched to its Top-K nearest neighbors by cosine similarity with animated similarity rays, search ring, and ranked score bars.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### 256-dim semantic embedding & cosine similarity map

Real hashed word + trigram embeddings projected onto a deterministic stress-minimized 2D vector space of 32 help-center documents across Billing, Accounts, Shipping, and Security. Click any dot in the scatter plot, any result row, or Next query to run a live search.

````csharp
new VectorSearch
{
    TopK = 3,
    OnResultsChanged = (query, results) => Log(query, results),
};
````

### Custom corpus & reduced-motion poster

Index any custom Documents and Queries list; under Reduced motion the query embedding, search ring, similarity rays, and Top-K scores render immediately.

````csharp
new VectorSearch
{
    Title = "Arc Docs Vector Index",
    TopK = 3,
    MotionLevelOverride = ArcMotionLevel.Reduced,
    Queries = ["spring animation curve", "oklch dark theme contrast"],
    Documents = customDocs,
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable framed PaintSurface canvas host for animated technical diagrams.
- [Data flow](https://awaui.com/arc/components/data-flow.md): Animated event ingestion pipeline from sources through stream and transform to warehouse.
- [Multi-region failover](https://awaui.com/arc/components/multi-region-failover.md): Interactive global load balancer with primary region failover and replica promotion.
- [Payment flow](https://awaui.com/arc/components/payment-flow.md): Animated card tokenization, issuer authorization and merchant settlement flow.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/VectorSearch.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
