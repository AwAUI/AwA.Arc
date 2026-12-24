---
title: "Vector search"
summary: "Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches."
---

<Demo name="Tilted 2.5D embedding plane & graph retrieval" />

## When to use

`VectorSearch` illustrates semantic retrieval end to end on a tilted 2.5D isometric embedding plane. Documents drop onto the plane and fold into topic-colored clusters, k-NN index links connect neighbors, a query is typed and projected into a 16-bar signed bipolar vector, a search signal hops along shortest-path graph edges, and an expanding elliptical ring highlights the Top-K nearest matches alongside floating similarity chips and a ranked list. Use it in AI documentation, RAG tutorials, and search onboarding views.

- **Help-center semantic search landing pages**: show visitors why a plain-language question such as `"How do I rotate a leaked API key?"` retrieves `"Rotate an API key"` and `"Revoke a session"` by meaning rather than exact keywords.
- **RAG and AI developer documentation**: explain document embedding, k-NN index graphs, query vectorization, and Top-K cosine similarity ranking visually beside API snippets.
- **Interactive corpus exploration**: pass domain-specific `Documents` and `Queries`—or let readers click any point on the 2.5D plane to trigger `Search(title)` immediately.
- **Knowledge-base authoring guidance**: demonstrate how `Title`, `Topic`, and hidden `Keywords` shape cluster placement and retrieval scores.

## When not to use

- **Answering real user search queries**: the built-in `VectorSearchIndex` uses deterministic word + character-trigram hashing for teaching and demos, not a production neural embedding model. Use [Search field](/arc/search-field) or [Expanding search](/arc/expanding-search) wired to your search backend.
- **Plotting measured analytics or benchmarks**: use [Line chart](/arc/line-chart) or [Bar chart](/arc/bar-chart) for real numeric series with calibrated axes.
- **Large sortable or exportable result tables**: use [Table](/arc/table) or [Data grid](/arc/data-grid) when users inspect dozens of scored rows.
- **Streaming ETL ingestion pipelines**: use [Data flow](/arc/data-flow) to explain how records are ingested and transformed before indexing.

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

Without configuration, `VectorSearch` indexes 18 built-in help articles across `Billing`, `Access`, and `Deploys`, cycling through three default queries over an 18-second loop.

```xml
@using AwA.Arc

<VectorSearch TopK="3"
              Dimensions="1536"
              Controls="true"
              Speed="1" />
```

```csharp
var search = new VectorSearch
{
    TopK = 3,
    Dimensions = 1536,
    Query = "How do I configure spring physics?",
    Documents =
    [
        new("Spring physics guide", "Motion", "spring damping stiffness curve animation", IllustrationBrandMark.GitHub),
        new("Reduced motion policy", "Motion", "motion reduced off poster accessibility", IllustrationBrandMark.Notion),
        new("OKLCH color tokens", "Theming", "oklch contrast dark light theme palette", IllustrationBrandMark.Linear),
        new("NativeAOT deployment", "Runtime", "aot trimming reflection zero sourcegen", IllustrationBrandMark.GitHub),
    ],
    OnResultsChanged = (query, hits) =>
        Console.WriteLine($"Top hit for '{query}': {hits[0].Document.Title} ({hits[0].Score:0.00})"),
};
```

### Anatomy

1. **4-stage interactive step bar** (`Controls`, top): `Embed`, `Index`, `Query`, and `Rank` segments with progress bars and an integrated play/pause button.
2. **Tilted 2.5D isometric embedding plane** (left column): renders topic cluster envelopes, k-NN graph links (`2`–`3` nearest neighbors plus inter-cluster bridges), document points colored by `Topic`, shortest-path graph hops, and the expanding elliptical Top-K neighborhood ring.
3. **16-bar signed bipolar vector strip & query card** (top-right): shows the query typed character-by-character and its 16-bar signed projection beside the `Dimensions` label (`1,536` by default).
4. **Ranked nearest-documents readout** (bottom-right): lists the `TopK` (`1`–`5`) matching documents with rank, title, source mark, and similarity score.
5. **Interactive point selection**: clicking any document point on the plane immediately invokes `Search(doc.Title)` and jumps to the `Query` stage; hovering slows the clock via a spring and inspects the hovered document.

### Custom corpus & reduced-motion answer frame

Supply `Documents` (`6`–`24` items recommended; optional explicit `PlaneX`/`PlaneY` coordinates in `[-0.92, 0.92]`, or automatic golden-angle spiral clustering by `Topic`) and `Queries` or a single `Query`. Under `Reduced` or `Off` motion, every point, cluster, shortest path, match line, score chip, and ranked row renders immediately while the top step bar remains clickable to inspect individual stages.

<Demo name="Custom corpus & reduced-motion answer frame" />

### Programmatic search and stage navigation

- Call `Search(string query)` to embed and evaluate an ad-hoc query immediately without rebuilding the index.
- Call `GoToStep(int stepIndex)` (`0 = Embed`, `1 = Index`, `2 = Query`, `3 = Rank`) to jump directly to any stage.
- Read `Results` (`IReadOnlyList<VectorSearchResult>`) or subscribe to `OnResultsChanged` / `ResultsChanged` for ranked matches (`Document`, `Score`, `Rank`).

### Composition and shell properties

`VectorSearch` inherits `Illustration` and supports `Class`, `Rest`, `Ref`, `Labels` (`VectorSearchLabels`), `IsCaptionVisible`, and `MotionLevelOverride`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **18s 4-stage cycle**: `Embed` (`0`–`4.5s`, documents drop onto the plane and fold into points), `Index` (`4.5`–`8.5s`, topic clusters and k-NN links draw in), `Query` (`8.5`–`12.5s`, query types in, embeds into 16 bars, and lowers onto the plane on a vertical stem), and `Rank` (`12.5`–`18.0s`, shortest-path signal hops across the graph and the elliptical ring highlights `TopK` matches).
- **Hover spring**: hovering a document dot slows the clock via a critically damped spring (`omega = 9.0`, target `0.35×`).
- **Reduced / Off**: disables continuous playback (`IsPoster = true`) and displays the complete `Rank` answer frame immediately.

## Accessibility and keyboard

- Exposes `role="region"`, `tabindex="0"`, `aria-label` (via `Label`), and `aria-description` synced to `CurrentCaption`.
- Because the canvas-drawn ranked list is visual, expose `Results` as semantic UI text when readers rely on screen-reader navigation.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the illustration container. |
| `ArrowLeft` / `ArrowRight` | Steps backward or forward across `Embed`, `Index`, `Query`, and `Rank`. |
| `Home` / `End` | Jumps to stage `0` (`Embed`) or stage `3` (`Rank`). |
| `Space` or `Enter` | Toggles playback (`Play` / `Pause`). |
| `R` | Restarts the retrieval loop from stage `0`. |

## API reference

Public properties, events, and methods on `VectorSearch`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Documents` | `IReadOnlyList<VectorSearchDocument>?` | `DefaultDocuments` (18 items) | Document corpus embedded and clustered onto the 2.5D plane. |
| `Queries` | `IReadOnlyList<string>?` | `DefaultQueries` (3 items) | Preset semantic queries cycled across loops. |
| `Query` | `string?` | `"How do I rotate a leaked API key?"` | Optional single-query override pinning the active query. |
| `TopK` | `int` | `3` | Number of nearest matches highlighted and ranked (`1`–`5`). |
| `Dimensions` | `int` | `1536` | Embedding dimension count displayed in the readout heading (`64`–`16384`). |
| `Controls` | `bool` | `true` | Shows the top 4-stage interactive step bar and play/pause button. |
| `Labels` | `VectorSearchLabels` | `VectorSearchLabels` | Localized step labels, metrics, headings, and captions. |
| `AccentColor` | `Color?` | `Theme Accent` | Optional accent color override. |
| `Title` / `Badge` / `Caption` | `string?` | `null` | Optional title, badge, and static caption override. |
| `Label` | `string?` | `DefaultAccessibleLabel` | Accessible region name (`aria-label`). |
| `CanvasWidth` / `CanvasHeight` | `float` | `560 / 220` | Requested logical dimensions (stage scales from `940 × 516`). |
| `DefaultPlaying` / `IsPlaying` / `Paused` | `bool / bool?` | `true / null / null` | Uncontrolled default and controlled playback state. |
| `Speed` | `double` | `1` | Playback speed multiplier (`0.25`–`4.0`). |
| `ShowControls` / `IsCaptionVisible` / `IsPlaybackButtonVisible` | `bool` | `true` | Toggles chrome visibility. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance override (`Full`, `Reduced`, or `Off`). |
| `OnResultsChanged` | `Action<string, IReadOnlyList<VectorSearchResult>>?` | `null` | Callback invoked with `(query, results)` when ranked hits update. |
| `ResultsChanged` | `event EventHandler<VectorSearchResultsChangedEventArgs>?` | `—` | Event raised when ranked hits update. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback pauses or resumes. |
| `OnStepChanged` / `StepChanged` | `Action / event` | `null` | Invoked when the active stage (`0`–`3`) changes. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Base `Illustration` custom paint callback. |
| `Class` / `Rest` | `string? / AttributeDictionary?` | `null` | Additional utility classes and forwarded attributes. |
| `Results` | `IReadOnlyList<VectorSearchResult>` | `read-only` | Current Top-K nearest-neighbor results ordered best-first. |
| `Step` / `StepCount` | `int` | `0 / 4` | Current stage (`0`–`3`) and total stage count (`4`). |
| `CurrentCaption` | `string` | `read-only` | Active caption string. |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `read-only` | Playback, timer, and poster state flags. |
| `HoveredNodeId` | `string?` | `read-only` | Active hovered document id (`"doc-0"`, etc.), or `null`. |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `read-only` | Indexed point count and diagnostic counters. |
| `Search(string)` / `GoToStep(int)` | `methods` | `—` | Immediately runs a custom query or jumps to stage `0`–`3`. |

## Supporting types

### `VectorSearchDocument` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Document title shown in the ranked results list and hover tag. |
| `Topic` | `string` | `—` | Topic cluster name and color group (e.g. `"Billing"`, `"Access"`). |
| `Keywords` | `string?` | `null` | Optional hidden keywords included in semantic embedding. |
| `SourceMark` | `IllustrationBrandMark` | `None` | Optional source glyph shown beside the ranked result row. |
| `PlaneX` | `double?` | `null` | Optional explicit normalized U coordinate (`-0.92`–`0.92`) on the plane. |
| `PlaneY` | `double?` | `null` | Optional explicit normalized V coordinate (`-0.92`–`0.92`) on the plane. |

### `VectorSearchResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `VectorSearchDocument` | `—` | Matched document record. |
| `Score` | `double` | `—` | Calibrated similarity score displayed beside the match (`0.50`–`0.96`). |
| `Rank` | `int` | `—` | 1-based rank (`1` is the closest match). |

### `VectorSearchLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `EmbedStep` / `IndexStep` / `QueryStep` / `RankStep` | `string` | `"Embed"` / `"Index"` / `"Query"` / `"Rank"` | Labels for the 4 top scrubber buttons. |
| `EmbeddedMetric` / `LinksMetric` / `HopsMetric` | `string` | `"Embedded"` / `"Links"` / `"Hops"` | Readout metric labels below the plane. |
| `EmbeddingHeading` / `QueryHeading` / `QueryChip` / `ResultsHeading` | `string` | `"Embedding"` / `"Query"` / `"Query"` / `"Nearest documents"` | Section headings in the right-hand readout panel. |
| `EmbedCaption` / `IndexCaption` / `QueryCaption` | `string` | Localized strings | Step narration captions for stages `0`–`2`. |
| `RankCaption` | `Func<int, string>` | `k => $"The {k} closest points..."` | Dynamic caption formatter for stage `3` given `TopK`. |
| `Summary` | `string` | `"Documents fold onto a tilted..."` | Static summary caption shown under reduced motion. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 4-stage embedding, graph hop, and Top-K ring animations. |
| `Reduced` | `1` | Reduced motion: renders the full answer snapshot with clickable stage bar. |
| `Off` | `2` | Motion disabled: renders the static answer frame immediately without timers. |

### `IllustrationBrandMark` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Omits source brand mark or falls back to default icon. |
| `AppWindow` / `Supabase` / `Stripe` / `Warehouse` / `Dashboard` / `Slack` | `1`–`6` | Application, database, billing, analytics, and messaging marks. |
| `Mastercard` / `Bank` / `Store` / `NfcTap` | `7`–`10` | Card network, bank, merchant, and contactless marks. |
| `Cloudflare` / `GitHub` / `Notion` / `Linear` / `Database` / `Webhook` / `Server` | `11`–`17` | Developer infrastructure and knowledge-base marks used in `VectorSearchDocument.SourceMark`. |

## Related

- [Illustration](/arc/illustration): Reusable retained `DrawingSurface` host for animated Arc architectural illustrations.
- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with live fee deduction.

## Source

- `src/AwA.Arc.Extras/Illustrations/VectorSearch.cs`
- NuGet package: `AwAUI.Arc`
