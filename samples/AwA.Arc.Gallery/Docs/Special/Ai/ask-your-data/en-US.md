---
title: "Ask your data"
summary: "Natural-language-to-SQL / chart data Q&A prompt card."
---

<Demo name="Interactive Ask-Your-Data analytics card" />

## When to use

`AskYourData` — Natural-language-to-SQL / chart data Q&A prompt card.

- Use when you need natural-language-to-SQL / chart data Q&A prompt card.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Empty state & starter prompt suggestions

Starting in Idle with AutoRun = false displays the source-aware prompt, quiet hint, and clickable starter prompt pills that launch the full Writing → Running → Done pipeline.

<Demo name="Empty state & starter prompt suggestions" />

### Compact width & SQL drawer kept open

Below 520 px the source keeps only its cylinder glyph and the chart switcher moves cleanly into the result body. KeepSqlOpen = true leaves the syntax-highlighted SQL drawer expanded.

<Demo name="Compact width & SQL drawer kept open" />

## Anatomy and states

Use AskYourData to turn natural-language questions into inspectable SQL, live query progress, interactive Bar/Line/Table charts, and a streamed narrative takeaway.

`AskYourData` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Collapsible Generated SQL panel with spinning/success/error/stopped status glyph, crossfading dialect/rows/duration meta, Copy → Check 1.9 s morph button, spring-rotated chevron, and syntax-highlighted streaming SQL reveal (140 ms per-chunk fades, Light/Dark OKLCH palette).
- Streaming AI narrative insight below the chart with 2-line reserved height and 140 ms per-chunk fades.
- Full GenerateSql, StreamSql, RunQuery, QueryHandler, and Simulation support, Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Switchable Bar (stacked or grouped), Line, and Table result views in a fixed 200 px plot area with hover/keyboard column spotlight, dashed crosshair, ringed dots, and auto-flipping floating tooltip card.
- **ARIA attributes**: `aria-disabled`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Switchable Bar (stacked or grouped), Line, and Table result views in a fixed 200 px plot area with hover/keyboard column spotlight, dashed crosshair, ringed dots, and auto-flipping floating tooltip card.

## API reference

Public properties and callbacks on `AskYourData`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoRun` | `bool?` | `Auto for Simulation` | Automatically runs the initial question on mount. |
| `Chart` | `AskYourDataChartKind?` | `null` | Controlled chart view override; null lets each result pick its own chart or DefaultChart. |
| `DefaultChart` | `AskYourDataChartKind` | `AskYourDataChartKind.Bar` | Default visualization when a result does not specify one. |
| `Dialect` | `string` | `"PostgreSQL"` | Legacy/convenience SQL dialect shown in the SQL metadata (default `"PostgreSQL"`). |
| `InitialResult` | `AskYourDataResult?` | `null` | Optional pre-populated analytics result shown immediately on mount. |
| `InitialStage` | `AskYourDataStage?` | `null` | Optional initial stage override (e.g. Idle to start on the empty prompt state). |
| `KeepSqlOpen` | `bool` | `false` | Keeps the Generated SQL panel open after query execution starts instead of auto-folding. |
| `Labels` | `AskYourDataLabels` | `Default` | All localizable strings and count/duration formatters. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Placeholder` | `string` | `"Ask a question about your data"` | Placeholder of the empty question field. |
| `Question` | `string?` | `Simulation question` | Natural-language question shown in the input field. |
| `Simulation` | `AskYourDataSimulation?` | `Default analytics` | Built-in or custom simulation with keyword-matched answers, SQL, rows scanned, and chartable results. |
| `Source` | `AskYourDataSource?` | `analytics · PostgreSQL` | Database metadata (Name, Dialect, optional SVG Mark). |
| `SourceName` | `string` | `"analytics"` | Legacy/convenience database name shown in the field (default `"analytics"`). |
| `Suggestions` | `IReadOnlyList<string>?` | `null` | Starter prompt suggestions. Null uses simulation's suggestions; empty list hides them. |
| `GenerateSql` | `Func<AskYourDataSqlRequest, Task<string>>?` | `null` | Async SQL generator returning the complete SQL string (revealed 4 tokens / 34 ms). |
| `OnChartChanged` | `Action<AskYourDataChartKind>?` | `null` | Called when the user switches between Bar, Line, and Table views. |
| `OnCopySql` | `Action<string>?` | `null` | Called when the user clicks Copy SQL. |
| `OnFailed` | `Action<Exception, string, AskYourDataErrorStage>?` | `null` | Called when SQL generation or query execution fails (not on user Stop). |
| `OnQuestionChanged` | `Action<string>?` | `null` | Called when the question text changes. |
| `OnReady` | `Action<AskYourData>?` | `null` | Called once mounted so callers/tests can invoke imperative APIs directly. |
| `OnResultReady` | `Action<AskYourDataResult>?` | `null` | Called when a query result is ready (legacy signature preserved). |
| `OnResultReadyDetail` | `Action<AskYourDataResult, string, string>?` | `null` | Detailed result-ready callback receiving `(result, question, sql)`. |
| `OnStageChanged` | `Action<AskYourDataStage>?` | `null` | Called when Stage transitions. |
| `QueryHandler` | `Func<string, AskYourDataResult>?` | `null` | Legacy synchronous query handler (100% preserved). |
| `RunQuery` | `Func<AskYourDataQueryRequest, Task<AskYourDataResult>>?` | `null` | Execute read-only SQL, report row-scan progress, and return a chartable AskYourDataResult. |
| `StreamSql` | `Func<AskYourDataSqlRequest, IAsyncEnumerable<string>>?` | `null` | Async streaming SQL generator yielding incremental chunks (takes precedence over GenerateSql). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `DisplayedChart` | `AskYourDataChartKind` | `not extracted` | Read-only displayed chart state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsSqlOpen` | `bool` | `not extracted` | Read-only is sql open state exposed by the component. |
| `Result` | `AskYourDataResult?` | `not extracted` | Read-only result state exposed by the component. |
| `RowsScanned` | `long` | `not extracted` | Read-only rows scanned state exposed by the component. |
| `Sql` | `string` | `not extracted` | Read-only sql state exposed by the component. |
| `Stage` | `AskYourDataStage` | `not extracted` | Read-only stage state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `AskYourDataChartKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bar` | `0` | Bars: stacked when the result's series add up, side by side when they do not. |
| `Line` | `1` | One line per series. |
| `Table` | `2` | A table with a row per category and a column per series. |

### `AskYourDataErrorStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sql` | `0` | The SQL to run (read only). |
| `Query` | `1` | Running the query. |

### `AskYourDataLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `—` | The name of the question field. |
| `Ask` | `string` | `—` | The Ask button. |
| `Stop` | `string` | `—` | The Ask button while a run is in progress (it stops it). |
| `EmptyTitle` | `Func<string, string>` | `—` | The empty state's line, from the source name: "Ask a question about analytics". |
| `EmptyHint` | `string` | `—` | The empty state's quiet line. |
| `Suggestions` | `string` | `—` | The heading over the suggestions. |
| `GeneratedSql` | `string` | `—` | The title of the SQL panel's row. |
| `WritingMeta` | `string` | `—` | The SQL meta while the model writes. |
| `RunningMeta` | `string` | `—` | The SQL meta while the query runs. |
| `CopySql` | `string` | `—` | The name of the Copy SQL button. |
| `SqlCode` | `string` | `—` | The name of the scrollable code well. |
| `WritingSql` | `string` | `—` | The stage header while the model writes. |
| `RunningQuery` | `string` | `—` | The stage header while the query runs. |
| `RowsScanned` | `string` | `—` | The rows scanned after the rolling count: "rows scanned". |
| `NoData` | `string` | `—` | The stage header when the query matched no rows. |
| `NoDataHint` | `string` | `—` | The quiet line under NoData. |
| `SqlFailed` | `string` | `—` | The stage header when writing the SQL failed. |
| `QueryFailed` | `string` | `—` | The stage header when running the query failed. |
| `Stopped` | `string` | `—` | The stage header after the person stopped the run. |
| `StoppedHint` | `string` | `—` | The quiet line under Stopped. |

### `AskYourDataLegendValue` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sum` | `0` | The series total, for flows such as signups. |
| `Last` | `1` | The latest value, for levels such as MRR. |
| `None` | `2` | Nothing. |

### `AskYourDataQueryRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Sql` | `string` | `—` | The SQL to run (read only). |
| `Question` | `string` | `—` | The question as asked. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the person presses Stop or asks again. Honour it. |

### `AskYourDataResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string?` | `—` | Text data supplied by the consuming application. |
| `Categories` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Series` | `IReadOnlyList<AskYourDataSeries>` | `—` | Collection data supplied by the consuming application. |
| `Sql` | `string` | `—` | The SQL to run (read only). |
| `Insight` | `string` | `—` | Text data supplied by the consuming application. |
| `Stacked` | `bool` | `—` | Whether the series add up (default true): bars stack, and the legend, readout and table show totals. Set false for rates and averages; bars then group side by side. |
| `LegendValue` | `AskYourDataLegendValue?` | `—` | What follows each legend label; Sum when stacked, else none, when null. |
| `Chart` | `AskYourDataChartKind?` | `—` | The view this result opens on; the card's DefaultChart when null. |
| `CategoryLabel` | `string?` | `—` | The header of the table's first column, such as "Week"; "Category" when null. |
| `FormatValue` | `Func<double, string>?` | `—` | Formats axis ticks, legend values, the readout and table cells (such as $258k or 3.9%); en-US grouping when null. |
| `RowCount` | `long?` | `—` | The rows the query returned, shown in the SQL meta as "48 rows". |
| `DurationMs` | `double?` | `—` | The query time in milliseconds, shown as 214ms or 1.2s. |
| `HasData` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `AskYourDataSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Values` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `AskYourDataSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string?` | `—` | The question as asked. |
| `Suggestions` | `IReadOnlyList<string>?` | `—` | The questions offered in the empty state and after an empty result (the card's own Suggestions win). |
| `Source` | `AskYourDataSource?` | `—` | The database it runs against. |
| `Answers` | `IList<AskYourDataSimulationAnswer>?` | `—` | The answers, checked in order against the question. |
| `Fallback` | `AskYourDataSimulationAnswer?` | `—` | The answer to a question no other answer matches; null writes no SQL and finds no rows. |

### `AskYourDataSimulationAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keywords` | `IList<string>` | `—` | Words that pick this answer when the question contains one (case does not matter). |
| `Sql` | `string` | `—` | The SQL to run (read only). |
| `RowsScanned` | `long` | `—` | The rows the query scans: the running state's count rolls up to it. |
| `Result` | `AskYourDataResult?` | `—` | The chart ready result; null finds no rows. |

### `AskYourDataSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The name shown in the field and the empty state, such as "analytics". Empty shows no name. |
| `Dialect` | `string?` | `—` | The SQL dialect, which leads the SQL meta ("PostgreSQL · 48 rows · 214ms"). Null leaves it out. |
| `Mark` | `SvgDocument?` | `—` | An optional stroked SVG glyph for the source; a database cylinder when null. |

### `AskYourDataSqlRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `—` | The question as asked. |
| `Source` | `AskYourDataSource` | `—` | The database it runs against. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the person presses Stop or asks again. Honour it. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/AskYourData.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
