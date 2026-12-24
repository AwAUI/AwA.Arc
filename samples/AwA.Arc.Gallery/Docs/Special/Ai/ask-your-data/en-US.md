---
title: "Ask your data"
summary: "A natural-language-to-SQL and chart analytics card: stream syntax-highlighted SQL into a collapsible drawer, roll live scanned-row counts, inspect interactive Bar, Line, or Table results, and stream a one-line insight."
---

<Demo name="Interactive Ask-Your-Data analytics card" />

## When to use

`AskYourData` turns a plain-English analytics question into an inspectable SQL query and interactive visualization inside a single card. As the user asks a question, generated SQL streams with built-in OKLCH Light/Dark syntax highlighting into a collapsible `Generated SQL` drawer, the query stage rolls a live count of scanned rows, and the result builds into stacked or grouped bars, multi-series lines, or a data table paired with a streamed two-line narrative insight underneath.

- **Self-serve product analytics**: Embed a natural-language question box directly inside dashboards, metrics views, or admin consoles.
- **Transparent text-to-SQL auditing**: Keep the generated query and metadata (`PostgreSQL · 48 rows · 214ms`) one click away so analysts can inspect or copy the exact SQL that ran.
- **AI assistant chart responses**: Render numeric trends and breakdowns as interactive charts rather than walls of Markdown text.

## When not to use

- **Fixed queries with no user prompt**: Use [Bar chart](/arc/bar-chart) or [Line chart](/arc/line-chart) when the visualization is driven by static filters instead of natural-language SQL generation.
- **Database calls inside a multi-step agent log**: Use [Tool call](/arc/tool-call) when a SQL query is just one step in a broader agent transcript.
- **Full hand-written SQL workbenches**: Use [Code editor](/arc/code-editor) when engineers author, format, and tune multi-tab queries manually.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<AskYourData>` with a placeholder, default chart view, and SQL drawer preference:

```xml
@using AwA.Arc.Special.Ai

<AskYourData
    Placeholder="Ask a question about your data"
    SourceName="analytics"
    Dialect="PostgreSQL"
    DefaultChart="AskYourDataChartKind.Bar"
    KeepSqlOpen="false" />
```

In C#, configure `Source` and wire `StreamSql` (or `GenerateSql`) and `RunQuery` to your model and read-only database endpoint, honouring `CancellationToken` when the user clicks `Stop` or asks a follow-up:

```csharp
var card = new AskYourData
{
    Source = new AskYourDataSource { Name = "analytics", Dialect = "PostgreSQL" },
    StreamSql = req => model.StreamSqlAsync(req.Question, req.CancellationToken),
    RunQuery = async req =>
    {
        var rows = await db.QueryAsync(req.Sql, req.CancellationToken);
        return new AskYourDataResult
        {
            Title = "Weekly signups by plan",
            Subtitle = "Aug 3 to Oct 25 · 1,430 signups",
            Categories = WeeksOf(rows),
            Series = SeriesByPlan(rows),
            Sql = req.Sql,
            Insight = "Pro and Team plans drove 68% of new signups over the last four weeks.",
            RowCount = rows.Count,
            DurationMs = rows.Milliseconds,
        };
    },
    OnResultReadyDetail = (result, question, sql) => SaveQueryHistory(question, sql, result.Title),
    OnFailed = (ex, msg, stage) => LogError(stage, msg),
};
```

When `GenerateSql`, `StreamSql`, `RunQuery`, and `QueryHandler` are all unset, `AskYourData` plays its `Simulation` (default analytics simulation) or enters the idle prompt state when `Simulation = null` or `InitialStage = Idle`.

### Anatomy

1. **Question bar**: Database source badge (`Source`), text input (`Question` / `Placeholder`), and `Ask` / `Stop` action button.
2. **Generated SQL drawer**: Collapsible panel with spinning/success/error/stopped status glyph, crossfading dialect/row-count/duration metadata, `Copy SQL` → `Check` button (1.9 s morph), spring-rotated chevron, and syntax-highlighted SQL well.
3. **Result stage (`200 px` plot area)**: Header (`Title`, `Subtitle`), `Bar` / `Line` / `Table` view switcher, interactive chart with hover/keyboard column spotlight, dashed crosshair, ringed dots, auto-flipping tooltip card, and legend.
4. **Narrative insight**: Streamed takeaway beneath the chart with two lines of reserved height so layout never shifts.

### Empty state & starter prompt suggestions

<Demo name="Empty state & starter prompt suggestions" />

Mounting with `AutoRun = false` or `InitialStage` set to `Idle` renders the source-aware empty prompt (`"Ask a question about analytics"`), quiet hint, and clickable `Suggestions` pills that launch the full Writing → Running → Done pipeline. Pass an empty `Suggestions` list to hide starter chips, or call `Ask()`, `Ask(question)`, `Stop()`, `ResetToIdle()`, `SetChart(kind)`, `SetSqlOpen(open)`, `ToggleSql()`, `CopySql()`, and `SetActiveCategory(index)` imperatively.

### Compact width & SQL drawer kept open

<Demo name="Compact width & SQL drawer kept open" />

Below `520 px` card width (`IsCompact == true`), the source badge condenses to its cylinder glyph alone, the `Bar` / `Line` / `Table` segmented switcher moves cleanly into the result body above the legend, and wide SQL lines and tables scroll inside their own containers. Setting `KeepSqlOpen = true` keeps the syntax-highlighted SQL drawer expanded after query execution starts instead of folding it automatically.

### Composition and shell properties

`AskYourData` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Streaming SQL & narrative insight**: SQL tokens and narrative insights stream in at 4 tokens / 34 ms with 140 ms per-chunk fades in Light/Dark OKLCH syntax colors; the narrative reserves two lines so nothing shifts below.
- **SQL drawer spring & rolling counter**: The SQL drawer opens and folds on a bounce-free 300 ms spring; `RowsScanned` rolls digit-by-digit in tabular numerals within reserved width.
- **Chart transitions**: Bars rise from baseline over 320 ms (up to 180 ms stagger), lines draw left-to-right over 460 ms, and chart mode switches crossfade (`100 ms` out / `160 ms` in).
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Expanded SQL disclosure & non-color status**: The `Generated SQL` toggle exposes `aria-expanded` and pairs spinner, check, alert, and stop glyphs with text labels.
- **Keyboard-explorable chart**: The chart viewport receives focus and updates `aria-live="polite"` readouts as users move across categories (`"Aug 10: Free 61, Pro 26, Team 10, total 99"`).
- **Polite pipeline narration**: Stage changes (writing SQL, running query, chart title, row count, insight, errors, and simulated notices) announce politely via `aria-live="polite"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through the question input, `Ask`/`Stop`, `Generated SQL` toggle, `Copy SQL`, SQL code well, chart mode switcher, chart canvas, and starter suggestions or `Retry`. |
| `Enter` | Submits the question from the input field, toggles the SQL drawer, switches chart views, or activates suggestions/retry. |
| `Escape` | Stops an in-progress run when focused in the input field, or clears the active chart category readout when focused on the chart. |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | Moves the spotlight readout across data categories on the focused chart, or switches views on the chart mode switcher. |

## API reference

Public properties and callbacks on `AskYourData`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoRun` | `bool?` | `null` | Automatically runs the initial `Question` on mount (defaults to `true` when driven by `Simulation`). |
| `Chart` | `AskYourDataChartKind?` | `null` | Controlled chart view override (`Bar`, `Line`, or `Table`); `null` uses result `Chart` or `DefaultChart`. |
| `DefaultChart` | `AskYourDataChartKind` | `Bar` | Fallback visualization mode when a result does not specify one. |
| `Dialect` | `string` | `"PostgreSQL"` | Shorthand SQL dialect displayed in SQL metadata. |
| `InitialResult` | `AskYourDataResult?` | `null` | Optional pre-populated analytics result rendered immediately on mount. |
| `InitialStage` | `AskYourDataStage?` | `null` | Optional starting stage override (e.g., `Idle` to mount on the empty prompt state). |
| `KeepSqlOpen` | `bool` | `false` | Keeps the `Generated SQL` drawer open after query execution begins instead of auto-folding. |
| `Labels` | `AskYourDataLabels` | `Default` | Localization table for prompts, stage headers, counters, and announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `Placeholder` | `string` | `"Ask a question about your data"` | Placeholder text inside the question input field. |
| `Question` | `string?` | `null` | Natural-language question displayed in the input field (falls back to `Simulation.Question`). |
| `Simulation` | `AskYourDataSimulation?` | `Default` | Built-in or custom simulation providing matched SQL, scanned rows, and chartable results. |
| `Source` | `AskYourDataSource?` | `analytics · PostgreSQL` | Database metadata (`Name`, `Dialect`, optional SVG `Mark`). |
| `SourceName` | `string` | `"analytics"` | Shorthand database name displayed in the input badge and empty prompt. |
| `Suggestions` | `IReadOnlyList<string>?` | `null` | Starter prompt pills; `null` uses simulation suggestions and an empty list hides them. |
| `GenerateSql` | `Func<AskYourDataSqlRequest, Task<string>>?` | `null` | Async SQL generator returning the full SQL string (revealed 4 tokens / 34 ms). |
| `OnChartChanged` | `Action<AskYourDataChartKind>?` | `null` | Raised when the user switches between `Bar`, `Line`, and `Table` views. |
| `OnCopySql` | `Action<string>?` | `null` | Raised with the full SQL string when `Copy SQL` is activated. |
| `OnFailed` | `Action<Exception, string, AskYourDataErrorStage>?` | `null` | Raised when SQL generation or query execution throws (never on user `Stop`). |
| `OnQuestionChanged` | `Action<string>?` | `null` | Raised whenever the question input text changes. |
| `OnReady` | `Action<AskYourData>?` | `null` | Raised once on mount with the mounted `AskYourData` instance. |
| `OnResultReady` | `Action<AskYourDataResult>?` | `null` | Shorthand callback raised when a query result completes. |
| `OnResultReadyDetail` | `Action<AskYourDataResult, string, string>?` | `null` | Detailed result callback receiving `(result, question, sql)`. |
| `OnStageChanged` | `Action<AskYourDataStage>?` | `null` | Raised whenever the pipeline stage transitions. |
| `QueryHandler` | `Func<string, AskYourDataResult>?` | `null` | Shorthand synchronous query handler receiving the question string. |
| `RunQuery` | `Func<AskYourDataQueryRequest, Task<AskYourDataResult>>?` | `null` | Async read-only SQL runner returning a chartable `AskYourDataResult`. |
| `StreamSql` | `Func<AskYourDataSqlRequest, IAsyncEnumerable<string>>?` | `null` | Async streaming SQL generator yielding incremental chunks (takes precedence over `GenerateSql`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `""` | Read-only latest polite live-region announcement text. |
| `DisplayedChart` | `AskYourDataChartKind` | `Bar` | Read-only active visualization view (`Bar`, `Line`, or `Table`). |
| `IsCompact` | `bool` | `false` | Read-only compact state (`true` below 520 px width). |
| `IsSqlOpen` | `bool` | `false` | Read-only expanded state of the `Generated SQL` drawer. |
| `Result` | `AskYourDataResult?` | `null` | Read-only latest `AskYourDataResult` currently displayed. |
| `RowsScanned` | `long` | `0` | Read-only current scanned row count displayed during query execution. |
| `Sql` | `string` | `""` | Read-only accumulated SQL text currently displayed in the drawer. |
| `Stage` | `AskYourDataStage` | `Idle` | Read-only current pipeline lifecycle stage. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring drawers, streaming token fades, rising bars, and line draw-ins. |
| `Reduced` | `1` | Reduced motion: instant chart draws and drawer snaps with brief crossfades. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

### `AskYourDataChartKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bar` | `0` | Bar chart (stacked when `Stacked == true`, grouped side-by-side when `false`). |
| `Line` | `1` | Multi-series line chart with ringed hover/keyboard points. |
| `Table` | `2` | Tabular view with one row per category and one column per series. |

### `AskYourDataErrorStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sql` | `0` | Error occurred during SQL generation (`GenerateSql` or `StreamSql`). |
| `Query` | `1` | Error occurred during read-only query execution (`RunQuery` or `QueryHandler`). |

### `AskYourDataLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `"Question"` | Accessible name of the natural-language question input field. |
| `Ask` | `string` | `"Ask"` | Primary submit button label. |
| `Stop` | `string` | `"Stop"` | Submit button label while a run is active. |
| `EmptyTitle` | `Func<string, string>` | `—` | Empty-state headline formatter receiving source name (`"Ask a question about analytics"`). |
| `EmptyHint` | `string` | `—` | Secondary guidance line displayed in the empty state. |
| `Suggestions` | `string` | `"Try asking"` | Heading above starter prompt suggestion pills. |
| `GeneratedSql` | `string` | `"Generated SQL"` | Header title of the collapsible SQL drawer toggle. |
| `WritingMeta` | `string` | `"Generating"` | SQL drawer metadata label while SQL is streaming. |
| `RunningMeta` | `string` | `"Running"` | SQL drawer metadata label while the query is executing. |
| `CopySql` | `string` | `"Copy SQL"` | Accessible label for the Copy SQL button. |
| `SqlCode` | `string` | `"SQL query"` | Accessible name of the scrollable SQL code well. |
| `WritingSql` | `string` | `"Writing SQL"` | Stage header label while the model generates SQL. |
| `RunningQuery` | `string` | `"Running query"` | Stage header label while the database executes the query. |
| `RowsScanned` | `string` | `"rows scanned"` | Unit label placed after the rolling row-scan counter. |
| `NoData` | `string` | `"No rows matched"` | Stage header label when the query returns empty categories or series. |
| `NoDataHint` | `string` | `—` | Helper line displayed beneath `NoData`. |
| `SqlFailed` | `string` | `"Couldn't write SQL"` | Stage header label when SQL generation throws an exception. |
| `QueryFailed` | `string` | `"Query failed"` | Stage header label when query execution throws an exception. |
| `Stopped` | `string` | `"Stopped"` | Stage header label after user cancellation. |
| `StoppedHint` | `string` | `—` | Quiet helper line beneath `Stopped`. |

### `AskYourDataLegendValue` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sum` | `0` | Displays the sum across categories beside each legend item (ideal for flows like signups). |
| `Last` | `1` | Displays the latest category value beside each legend item (ideal for levels like MRR). |
| `None` | `2` | Displays legend series labels without numeric totals. |

### `AskYourDataQueryRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Sql` | `string` | `—` | Read-only SQL query text produced for execution. |
| `Question` | `string` | `—` | Original natural-language question submitted by the user. |
| `CancellationToken` | `CancellationToken` | `—` | Token cancelled when the user presses `Stop` or submits a new question. |

### `AskYourDataResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Chart headline rendered above the visualization. |
| `Subtitle` | `string?` | `null` | Optional secondary context line (e.g., `"Aug 3 to Oct 25 · 1,430 signups"`). |
| `Categories` | `IReadOnlyList<string>` | `—` | Ordered X-axis category labels / table rows. |
| `Series` | `IReadOnlyList<AskYourDataSeries>` | `—` | Ordered data series plotted across `Categories`. |
| `Sql` | `string` | `—` | Executed SQL query displayed in the SQL drawer. |
| `Insight` | `string` | `—` | One- or two-sentence takeaway streamed beneath the chart. |
| `Stacked` | `bool` | `true` | Stacks bars and totals legend/readout values when `true`; groups bars side-by-side when `false`. |
| `LegendValue` | `AskYourDataLegendValue?` | `null` | Legend aggregate mode (`Sum`, `Last`, or `None`); defaults to `Sum` when `Stacked` else `None`. |
| `Chart` | `AskYourDataChartKind?` | `null` | Initial chart view for this result; falls back to `DefaultChart`. |
| `CategoryLabel` | `string?` | `null` | First column header in `Table` view (defaults to `"Category"`). |
| `FormatValue` | `Func<double, string>?` | `null` | Custom value formatter for ticks, legend values, readouts, and table cells (e.g., `"$258k"`). |
| `RowCount` | `long?` | `null` | Returned row count shown in SQL metadata (`"48 rows"`). |
| `DurationMs` | `double?` | `null` | Query execution duration in milliseconds shown in SQL metadata (`"214ms"` or `"1.2s"`). |
| `HasData` | `bool` | `computed` | True when both `Categories` and `Series` contain data. |

### `AskYourDataSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable series identifier. |
| `Label` | `string` | `—` | Series name displayed in the legend, tooltip readout, and table header. |
| `Values` | `IReadOnlyList<double>` | `—` | Numeric values aligned 1:1 with `AskYourDataResult.Categories`. |
| `Color` | `Color?` | `null` | Optional custom series color; defaults to Arc chart series palette. |

### `AskYourDataSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string?` | `null` | Default question prefilled and auto-run on mount. |
| `Suggestions` | `IReadOnlyList<string>?` | `null` | Simulated starter prompt pills shown in the empty state. |
| `Source` | `AskYourDataSource?` | `null` | Simulated database source metadata. |
| `Answers` | `IList<AskYourDataSimulationAnswer>?` | `null` | Keyword-matched simulated answers evaluated in order. |
| `Fallback` | `AskYourDataSimulationAnswer?` | `null` | Fallback simulated answer when no keywords match; `null` yields empty result. |

### `AskYourDataSimulationAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keywords` | `IList<string>` | `—` | Case-insensitive keywords matching the submitted question. |
| `Sql` | `string` | `—` | Simulated SQL revealed in the drawer (supports `{keyword}` substitution in fallback). |
| `RowsScanned` | `long` | `—` | Target row count for the rolling scanned-rows counter. |
| `Result` | `AskYourDataResult?` | `null` | Chart-ready simulated result; `null` triggers the `NoData` stage. |

### `AskYourDataSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Database or schema name displayed in the question bar and empty state. |
| `Dialect` | `string?` | `null` | Optional SQL dialect label leading the SQL metadata line (`"PostgreSQL · 48 rows"`). |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG mark; defaults to a database cylinder icon. |

### `AskYourDataSqlRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `—` | Natural-language question to translate into SQL. |
| `Source` | `AskYourDataSource` | `—` | Active database source metadata (`Name` and `Dialect`). |
| `CancellationToken` | `CancellationToken` | `—` | Token cancelled when the user presses `Stop` or asks a new question. |

## Related

- [Bar chart](/arc/bar-chart): Standalone stacked or grouped bar chart for fixed queries.
- [Line chart](/arc/line-chart): Multi-series line chart without natural-language SQL generation.
- [Tool call](/arc/tool-call): Structured tool invocation arguments and output row inside an agent transcript.
- [Reasoning block](/arc/reasoning-block): Collapsible model reasoning disclosure block.
- [Code editor](/arc/code-editor): Full syntax-highlighted editor for manual SQL authoring.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/AskYourData.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
