---
title: "Vector search"
summary: "Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches."
---

<Demo name="Tilted 2.5D embedding plane & graph retrieval" />

## When to use

`VectorSearch` — Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

- Use when you need tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.
- **Technical landing pages and empty states**: explain architecture, routing, or data pipelines visually using theme-reactive motion.
- **Interactive docs walkthroughs**: let readers inspect state transitions and packet flows directly inside documentation.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Custom corpus & reduced-motion answer frame

Index any custom document corpus and query; under Reduced motion every point, cluster, shortest path, match line, score chip, and ranked row renders immediately while the step bar still jumps between stages.

<Demo name="Custom corpus & reduced-motion answer frame" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official Arc animated Vector Search illustration: documents drop onto a tilted 2.5D isometric embedding plane as tiny pages and fold into topic-colored points, dashed topic clusters and k-NN index links draw in, a semantic query is typed, embedded into a 16-bar signed bipolar vector, and lowered onto the plane on a vertical stem; a search signal hops along real shortest-path links toward the query before a widening elliptical ring lights the Top-K nearest documents with halos, connecting lines, floating similarity score chips, and a ranked readout list.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `VectorSearch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Controls the accent color setting. |
| `Badge` | `string?` | `null` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | Caption text rendered with the component. |
| `Controls` | `bool` | `true` | Shows the top 4-stage interactive step bar and Pause button. |
| `DefaultPlaying` | `bool` | `true` | Controls the default playing behavior or state. |
| `Dimensions` | `int` | `1536` | Embedding dimension label displayed in the readout heading (default 1,536). |
| `IsCaptionVisible` | `bool` | `true` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | Controls the is playing setting. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Labels` | `VectorSearchLabels` | `VectorSearchLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | Controls the paused setting. |
| `Query` | `string?` | `"How do I rotate a leaked API key?"` | Optional single query override (matches official Arc's `query` prop). |
| `ShowControls` | `bool` | `true` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | Controls the speed setting. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `TopK` | `int` | `3` | Number of nearest documents highlighted and ranked (1–5; default 3). |
| `Documents` | `IReadOnlyList<VectorSearchDocument>?` | `18 articles (Billing, Access, Deploys)` | Corpus embedded and clustered onto the tilted 2.5D plane. |
| `Queries` | `IReadOnlyList<string>?` | `null` | Preset queries cycled through across loops (defaults to 3 semantic queries). |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnResultsChanged` | `Action<string, IReadOnlyList<VectorSearchResult>>?` | `null` | Callback invoked with query and ranked hits when results update. |
| `OnStepChanged` | `Action<int, string>?` | `null` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Read-only paint count state exposed by the component. |
| `Results` | `IReadOnlyList<VectorSearchResult>` | `not extracted` | Read-only results state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | Read-only step count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `IllustrationBrandMark` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `AppWindow` | `1` |  |
| `Supabase` | `2` |  |
| `Stripe` | `3` |  |
| `Warehouse` | `4` |  |
| `Dashboard` | `5` |  |
| `Slack` | `6` |  |
| `Mastercard` | `7` |  |
| `Bank` | `8` |  |
| `Store` | `9` |  |
| `NfcTap` | `10` |  |
| `Cloudflare` | `11` |  |
| `GitHub` | `12` |  |
| `Notion` | `13` |  |
| `Linear` | `14` |  |
| `Database` | `15` |  |
| `Webhook` | `16` |  |
| `Server` | `17` |  |

### `IllustrationPalette` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Background` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `—` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Ink` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Secondary` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Muted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `—` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Success` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SuccessSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `—` | Structured data supplied by the consuming application. |
| `WarningSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `—` | Structured data supplied by the consuming application. |
| `DangerSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series1` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series2` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series3` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series4` | `Color` | `—` | Structured data supplied by the consuming application. |

### `VectorSearchDocument` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Topic` | `string` | `—` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `—` | Text data supplied by the consuming application. |
| `SourceMark` | `IllustrationBrandMark` | `—` | Structured data supplied by the consuming application. |
| `PlaneX` | `double?` | `—` | Structured data supplied by the consuming application. |
| `PlaneY` | `double?` | `—` | Structured data supplied by the consuming application. |

### `VectorSearchLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `EmbedStep` | `string` | `—` | Text data supplied by the consuming application. |
| `IndexStep` | `string` | `—` | Text data supplied by the consuming application. |
| `QueryStep` | `string` | `—` | Text data supplied by the consuming application. |
| `RankStep` | `string` | `—` | Text data supplied by the consuming application. |
| `EmbeddedMetric` | `string` | `—` | Text data supplied by the consuming application. |
| `LinksMetric` | `string` | `—` | Text data supplied by the consuming application. |
| `HopsMetric` | `string` | `—` | Text data supplied by the consuming application. |
| `EmbeddingHeading` | `string` | `—` | Text data supplied by the consuming application. |
| `QueryHeading` | `string` | `—` | Text data supplied by the consuming application. |
| `QueryChip` | `string` | `—` | Text data supplied by the consuming application. |
| `ResultsHeading` | `string` | `—` | Text data supplied by the consuming application. |
| `EmbedCaption` | `string` | `—` | Text data supplied by the consuming application. |
| `IndexCaption` | `string` | `—` | Text data supplied by the consuming application. |
| `QueryCaption` | `string` | `—` | Text data supplied by the consuming application. |
| `RankCaption` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `string` | `—` | Text data supplied by the consuming application. |

### `VectorSearchResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `VectorSearchDocument` | `—` | Structured data supplied by the consuming application. |
| `Score` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Rank` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Illustration](/arc/illustration): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.

## Source

- `src/AwA.Arc.Extras/Illustrations/VectorSearch.cs`
- NuGet package: `AwAUI.Arc`
