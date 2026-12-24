---
title: "Enrich column"
summary: "An AI enrichment column for a data table where one prompt runs down every row, shimmering while cells work and settling into values with citations or retryable failures."
---

<Demo name="AI spreadsheet column enrichment" />

## When to use

`EnrichColumn` renders a focused table card with a single AI enrichment column. One prompt executes row by row: each cell enters `Queued`, shimmers through live activity updates while `Running`, and settles into a concise value paired with a clickable source citation—or an inline `Failed` state with a single-row retry button. Users can stop mid-run (restoring prior cell values), re-run the entire column or individual rows, retry only failures, or edit the column heading and prompt inline via a spring-folding editor.

- **Company, lead, or vendor enrichment**: look up headcount, funding stage, compliance posture, or tech stack across a list of accounts.
- **Per-row classification or summarization**: run one prompt across every record while keeping a verifiable source link next to each answer.
- **Operational CRM and review tables**: expose staggered concurrent execution, mid-run cancellation, and one-click failure recovery without leaving the table.

## When not to use

- **Full multi-column spreadsheets with formulas and cell editing**: use [Spreadsheet grid](/arc/spreadsheet-grid) or [Table](/arc/table) when you need general tabular editing across many columns.
- **One question over an entire dataset**: execute a single query and display one answer rather than duplicating a prompt across rows.
- **Inspecting a single agent's tool calls**: use [Tool call](/arc/tool-call) or [Agent status](/arc/agent-status) for step-by-step run traces.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<EnrichColumn Title="Target accounts"
              ColumnName="Headcount and funding"
              Prompt="Find headcount and latest funding round"
              Concurrency="3"
              Rows="@_rows"
              EnrichAsync="@EnrichRowAsync"
              OnCellStateChanged="@HandleCellStateChanged" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var table = new EnrichColumn
{
    Title = "Target accounts",
    Rows = accounts.Select(a => new EnrichColumnRow(a.Id, a.Name, a.Domain)).ToList(),
    Column = new EnrichColumnDefinition("Headcount and funding", "Find headcount and latest funding round"),
    Concurrency = 2,
    EnrichAsync = async (row, context) =>
    {
        context.SetActivity($"Searching for {row.Primary}");
        var answer = await enrichmentService.EnrichAsync(row.Secondary, context.Prompt, context.CancellationToken);
        if (answer is null)
        {
            throw new InvalidOperationException("No source found");
        }
        return new EnrichColumnResult(answer.Value, answer.Host)
        {
            SourceInfo = new EnrichColumnSource(answer.Host, answer.Url),
        };
    },
    OnCellStateChanged = (row, cell) =>
    {
        if (cell.Status == EnrichColumnCellStatus.Done)
        {
            store.Save(row.Id, cell);
        }
    },
};
```

When `Rows` is `null` and `Simulation` is left at its default, the card plays its built-in simulated enrichment table and marks `"sample data"` in the top bar while never sending network requests. Setting `Simulation = null` with no `Rows` renders an empty frame (`"0 rows"`). Supplying your own `Rows` without `Enrich` or `EnrichAsync` renders the rows in `Idle` state ready for host logic; pass saved results back via `InitialCells` so pre-populated cells stay intact until explicitly re-run.

### Anatomy

1. **Top bar**: table `Title`, row count with optional `Note`, **Reset**, **Retry failed**, and the primary column action (**Run column**, **Stop**, or **Re-run**).
2. **Column header & inline editor**: row header plus the AI column header with a sparkle glyph, `ColumnName`, `Prompt`, and edit button (`IsEditable`), paired with a critically damped fold-down editor (`BeginEdit()` / `SaveEdit()`).
3. **Progress hairline**: a `2 px` accent progress bar directly beneath the header while any worker is active.
4. **Rows**: `16 px` row `Logo` (or tinted letter monogram), primary name and secondary domain, `16 px` multi-glyph status icon, crossfading/shimmering cell value, clickable source citation link, and per-row Run/Retry control.
5. **Footer**: `Model` mark, name, and detail (`ModelName`), paired with a rolling tabular completion/failure counter.

### Cell lifecycle states

| `EnrichColumnCellStatus` | Icon | Cell content |
| --- | --- | --- |
| `Idle` | Faint dashed ring | Em-dash placeholder |
| `Queued` | Clock | `"Queued"` while waiting for a free worker slot |
| `Running` | Spinner (`800 ms` turn) | Shimmering activity string updated via `context.SetActivity(...)` |
| `Done` | Self-drawing check (`240 ms`) | Settled value (truncated with full text tooltip) and source citation link |
| `Failed` | Red alert icon | `"Failed"` and exception message with inline Retry control |

## Examples

### Series B compliance table (7 rows · 3 concurrent workers)

With `Concurrency="3"`, workers launch staggered `140 ms` apart and pull from a live queue so edited or removed rows are never processed with stale definitions. Stopping mid-run cancels each in-flight `CancellationToken` and restores queued/running cells to their previous values; clicking Retry on a single failed row increments `Attempt` and re-runs just that row.

<Demo name="Series B compliance table (7 rows · 3 concurrent workers)" />

### Narrow density & Reduced motion

`EnrichColumn` adapts to its own width (`DensityOverride` can force `Regular`, `Compact`, or `Narrow`): below `560 px` (`Compact`), domain subtitles, source text labels (keeping the arrow icon link), and model details fold away; below `440 px` (`Narrow`), horizontal gutters tighten to `16 px`, values wrap across two lines in `60 px` rows, and failure reasons tuck behind `"Failed"` (readable on hover or focus). Under `Reduced` motion, spinners rotate at half speed and check draw-ins settle immediately.

<Demo name="Narrow density & Reduced motion" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnCellChanged`, `OnCellStateChanged`, `OnColumnChanged`, `OnPromptChanged`, `OnReady`, `OnRunCompleted`, `OnRunSettled`, `OnSourceRequested`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers update via a single `UIClock` loop with zero per-frame DOM rebuilds and zero idle timers once settled:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Cell state crossfade | Old content fades out `100 ms`, new fades in `160 ms` with `2 px` rise | `120 ms` crossfade, no rise | Snaps immediately |
| Status icon & Done check | Icon crossfades (`120 ms`, `0.6 → 1` scale); check draws in `240 ms` | Crossfade only; check whole | Snaps immediately |
| Running shimmer & spinner | Shimmer sweeps every `1.8 s`; spinner rotates every `800 ms` | Still text; spinner `1.6 s` | Static |
| Inline column editor | Critically damped height spring (`0.25 s`, no bounce) | Snaps immediately | Snaps immediately |
| Row action reveal | Fades in over `160 ms` on hover, focus, or touch | Fades in over `120 ms` | Snaps immediately |

## Accessibility and keyboard

- Presents rows with table semantics pairing each row's entity name with the AI column's heading and prompt.
- Every cell status pairs a distinct geometric glyph with explicit text (`Queued`, shimmering activity, settled value, or `Failed` with reason) so status never relies on color alone.
- A polite live region (`aria-live="polite"`) announces run starts, stops, and settled done/failed counts—and identifies simulated data when active.
- Row action buttons carry row-specific accessible labels (`"Run Linear"`, `"Retry Quarry Labs"`), and row controls remain keyboard-focusable and visible on touch devices.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through top-bar actions, the column edit button, each row's Run/Retry button, and source links. |
| `Enter` / `Space` | Runs, stops, or re-runs the column, triggers a single row, retries a failed cell, or opens a citation link. |
| `Ctrl+Enter` / `Cmd+Enter` | Saves the edited column name and prompt and immediately re-runs every row. |
| `Escape` | Closes the inline column editor without saving and returns focus to the edit button. |

## API reference

Public properties and callbacks on `EnrichColumn`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoRun` | `bool` | `true` | Automatically runs on mount when no cells are pre-populated via `InitialCells`. |
| `Column` | `EnrichColumnDefinition?` | `null` | AI column name and prompt (takes precedence over `ColumnName` and `Prompt`). |
| `ColumnName` | `string` | `"Pricing model"` | AI column heading when `Column` is `null`. |
| `Concurrency` | `int` | `2` | Maximum cells running concurrently (minimum `1`, staggered `140 ms` apart). |
| `DensityOverride` | `EnrichColumnDensity?` | `null` | Overrides responsive density (`Regular`, `Compact`, `Narrow`). |
| `IsEditable` | `bool` | `true` | Shows the inline column editor pencil button. |
| `Labels` | `EnrichColumnLabels` | `Default` | Localization and screen-reader wording. |
| `Model` | `EnrichColumnModel?` | `null` | Model name, detail, and SVG mark shown in the footer. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Model name shown in the footer when `Model` is `null`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (`Full`, `Reduced`, `Off`). |
| `Note` | `string?` | `null` | Short note shown after the row count in the top bar (defaults to `"sample data"` while simulated). |
| `Prompt` | `string` | `"Find starting price and whether a free tier exists"` | Prompt executed for each row when `Column` is `null`. |
| `Simulation` | `EnrichColumnSimulation?` | `CreateDefault()` | Built-in simulation played when `Rows` is `null`; set explicitly to `null` for an empty frame. |
| `Title` | `string` | `"Prospects"` | Table name in the top bar (falls back to `Simulation.Title` when unset). |
| `InitialCells` | `IReadOnlyDictionary<string, EnrichColumnCell>?` | `null` | Pre-populated cells keyed by row ID. |
| `Rows` | `IReadOnlyList<EnrichColumnRow>?` | `null` | Rows to enrich; `null` plays `Simulation.Rows`. |
| `Enrich` | `Func<EnrichColumnRow, string, int, EnrichColumnResult>?` | `null` | Synchronous enrichment delegate `(row, prompt, attempt)`. |
| `EnrichAsync` | `Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>>?` | `null` | Async enrichment delegate with `SetActivity` and `CancellationToken`. |
| `OnCellChanged` | `Action<EnrichColumnRow, EnrichColumnCellStatus, string?>?` | `null` | Fired whenever a cell transitions state. |
| `OnCellStateChanged` | `Action<EnrichColumnRow, EnrichColumnCell>?` | `null` | Fired on cell transitions with the full immutable `EnrichColumnCell`. |
| `OnColumnChanged` | `Action<EnrichColumnDefinition>?` | `null` | Invoked when the column name/prompt is edited and saved. |
| `OnPromptChanged` | `Action<string>?` | `null` | Invoked when the prompt is edited and saved. |
| `OnReady` | `Action<EnrichColumn>?` | `null` | Optional callback invoked on mount with the component instance. |
| `OnRunCompleted` | `Action<int, int>?` | `null` | Fired when a full run finishes with `(doneCount, failedCount)`. |
| `OnRunSettled` | `Action<IReadOnlyDictionary<string, EnrichColumnCell>, bool>?` | `null` | Invoked when a run finishes or stops with `(cellsSnapshot, wasStopped)`. |
| `OnSourceRequested` | `Action<EnrichColumnRow, EnrichColumnSource>?` | `null` | Fired when a user clicks a source citation link. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Cells` | `IReadOnlyDictionary<string, EnrichColumnCell>` | `Read-only` | Read-only snapshot of every row's cell keyed by row ID. |
| `IsEditing` | `bool` | `Read-only` | Read-only flag indicating whether the inline column editor is open. |
| `IsRunning` | `bool` | `Read-only` | Read-only flag indicating whether any cell is queued or running. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full crossfades, shimmer sweep, self-drawing check, and height spring. |
| `Reduced` | `1` | Reduced motion: short crossfades, half-speed spinner, no shimmer or rise. |
| `Off` | `2` | Motion disabled: static glyphs and instant state updates. |

### `EnrichColumnCell` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `EnrichColumnCellStatus` | `—` | Current enrichment status of this cell. |
| `Value` | `string?` | `—` | Settled answer text once `Done`. |
| `Source` | `EnrichColumnSource?` | `—` | Source citation associated with the settled value. |
| `Error` | `string?` | `—` | Failure explanation displayed when `Failed`. |
| `Activity` | `string?` | `—` | Shimmering progress label shown while `Running`. |
| `Attempt` | `int` | `—` | Number of times this cell has executed (`1` on first run). |
| `HasValue` | `bool` | `—` | Whether the cell holds a settled `Value`. |

### `EnrichColumnCellStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Not run yet; renders an em-dash placeholder. |
| `Running` | `1` | Actively enriching; renders a spinner and shimmering activity text. |
| `Done` | `2` | Settled into a value with an optional clickable source citation. |
| `Failed` | `3` | Failed with an alert icon, reason text, and per-row Retry button. |
| `Queued` | `4` | Waiting for an available worker slot; renders a clock icon and `"Queued"`. |

### `EnrichColumnContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `EnrichColumnRow` | `—` | The row currently being enriched. |
| `Column` | `EnrichColumnDefinition` | `—` | Snapshot of the column definition when this cell started. |
| `Prompt` | `string` | `—` | Prompt text active for this cell's execution. |
| `Attempt` | `int` | `—` | Execution attempt counter (`1` on first try, incremented on retry). |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the user stops the run, resets, or replaces the column. |

### `EnrichColumnDefinition` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Column heading text. |
| `Prompt` | `string` | `—` | Prompt template executed down the column. |

### `EnrichColumnDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` | `560 px` and wider: all columns, domain labels, source text, and model detail shown. |
| `Compact` | `1` | Below `560 px`: domain, source text, and model detail fold away. |
| `Narrow` | `2` | Below `440 px`: `16 px` gutters, two-line wrapping values in `60 px` rows, and tucked failure reasons. |

### `EnrichColumnLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowHeader` | `string` | `—` | Header text for the entity row column. |
| `Rows` | `Func<int, string>` | `—` | Formats the top-bar row count (e.g. `"5 rows"`). |
| `SampleNote` | `string` | `—` | Note shown beside the row count while playing the simulation. |
| `RunColumn` | `string` | `—` | Column button label before any cells run. |
| `Stop` | `string` | `—` | Column button label while workers are active. |
| `Rerun` | `string` | `—` | Column button label after cells have settled. |
| `Reset` | `string` | `—` | Top-bar Reset button label. |
| `RetryFailed` | `string` | `—` | Top-bar Retry failed button label. |
| `EditColumn` | `string` | `—` | Accessible name of the inline edit pencil button. |
| `ColumnName` | `string` | `—` | Label of the column name input in the inline editor. |
| `Prompt` | `string` | `—` | Label of the prompt input in the inline editor. |
| `SaveHint` | `string` | `—` | Shortcut hint under editor fields (e.g. `"⌘ + Enter"`). |
| `SaveAndRun` | `string` | `—` | Save-and-rerun button label inside the editor. |
| `Cancel` | `string` | `—` | Cancel button label inside the editor. |
| `NotRun` | `string` | `—` | Screen-reader text for an `Idle` cell showing a dash. |
| `Queued` | `string` | `—` | Label for a `Queued` cell. |
| `Working` | `Func<EnrichColumnRow, string>` | `—` | Default shimmering activity label before `SetActivity` is called. |
| `Failed` | `string` | `—` | Label for a `Failed` cell. |
| `UnknownError` | `string` | `—` | Fallback failure message when an exception has no message. |
| `RunRow` | `Func<string, string>` | `—` | Accessible name for a row's Run control (e.g. `"Run Linear"`). |

### `EnrichColumnModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Model display name shown in the footer. |
| `Detail` | `string?` | `—` | Optional secondary detail (such as `"web search"`); folds away below `560 px`. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG mark; `null` draws Sparkles. |
| `MarkColor` | `Color?` | `—` | Optional tint color for `Mark`; `null` uses the Accent token. |

### `EnrichColumnResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Settled cell value string. |
| `Source` | `string?` | `—` | Optional source citation label when `SourceInfo` is not set. |
| `Error` | `string?` | `—` | Optional failure message returned instead of throwing. |
| `Activity` | `string?` | `—` | Optional final activity label. |
| `SourceInfo` | `EnrichColumnSource?` | `—` | Structured source citation (`Label` + `Href`); takes precedence over `Source`. |

### `EnrichColumnRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable row identifier used to key `Cells` and `InitialCells`. |
| `Primary` | `string` | `—` | Primary entity label shown in the row header (`Name`). |
| `Secondary` | `string` | `—` | Secondary subtitle such as domain (`Domain`), hidden below `560 px`. |
| `Name` | `string` | `—` | Alias for `Primary`. |
| `Domain` | `string?` | `—` | Alias for `Secondary`. |
| `Logo` | `SvgDocument?` | `—` | Optional 24 × 24 SVG mark drawn at `16 px`; `null` renders a letter monogram. |
| `LogoColor` | `Color?` | `—` | Optional tint color for `Logo`. |

### `EnrichColumnSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | Simulated table title used when `Title` is not explicitly set. |
| `Column` | `EnrichColumnDefinition?` | `—` | Simulated column definition used when `Column` is not explicitly set. |
| `Model` | `EnrichColumnModel?` | `—` | Simulated footer model used when `Model` is not explicitly set. |
| `Rows` | `IList<EnrichColumnRow>?` | `—` | Ordered simulated rows. |
| `Answers` | `IList<EnrichColumnSimulationAnswer>?` | `—` | Scripted step timings, values, sources, and optional first-attempt errors matched by `RowId`. |

### `EnrichColumnSimulationAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | Matching `EnrichColumnRow.Id`. |
| `Value` | `string` | `—` | Settled answer text for this simulated row. |
| `Source` | `EnrichColumnSource?` | `—` | Source citation attached once settled. |
| `Steps` | `IList<EnrichColumnSimulationStep>` | `—` | Ordered activity messages and durations played before settling. |
| `Error` | `string?` | `—` | Optional failure message triggered on attempt `1` so Retry recovery can be demonstrated. |

## Related

- [Table](/arc/table): Sortable, virtualized data table without AI enrichment.
- [Spreadsheet grid](/arc/spreadsheet-grid): Full multi-column spreadsheet grid with formulas and editing.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/EnrichColumn.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
