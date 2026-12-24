---
title: "Enrich column"
summary: "Spreadsheet column AI batch enrichment progress card."
---

<Demo name="AI spreadsheet column enrichment" />

## When to use

`EnrichColumn` — Spreadsheet column AI batch enrichment progress card.

- Use when you need spreadsheet column AI batch enrichment progress card.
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

### Series B compliance table (7 rows · 3 concurrent workers)

Multi-step simulated web research across 7 enterprise accounts, demonstrating staggered 3-worker execution, mid-run Stop & state restoration, and single-row Retry on timeout.

<Demo name="Series B compliance table (7 rows · 3 concurrent workers)" />

### Narrow density & Reduced motion

Below 440 px gutters tighten to 16 px, domains & source labels fold away, values wrap to 2 lines in 60 px rows, and failure reasons tuck behind Failed. Under Reduced motion, spinners turn at half speed and check draw-in settles immediately.

<Demo name="Narrow density & Reduced motion" />

## Anatomy and states

`EnrichColumn` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Retained DrawingSurface rendering + imperative `SetStyleOverride`/`SetAttributeOverride` so BuildCount stays strictly constant across 150+ enrichment run frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `region`, `status`.
- **ARIA attributes**: `aria-busy`, `aria-disabled`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: 1:1 fidelity rebuild of official `AwA.Arc.EnrichColumn` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Table card with an AI enrichment column: top bar (title, row count + sample note, Reset, Retry failed, Run/Stop/Re-run), header row (row header + AI column sparkle, name, prompt, edit control), critically damped fold-down column editor, 2 px progress hairline, rows with 16 px logo/monogram + 16 px multi-glyph status icon + crossfading/shimmering cell + source citation link + per-row Run/Retry control, and footer with model attribution + rolling tabular completion counter.
- **Performance**: Retained DrawingSurface rendering + imperative `SetStyleOverride`/`SetAttributeOverride` so BuildCount stays strictly constant across 150+ enrichment run frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `EnrichColumn`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoRun` | `bool` | `true` | Automatically runs on mount when no cells are pre-populated. |
| `Column` | `EnrichColumnDefinition?` | `null` | AI column name and prompt (takes precedence over ColumnName/Prompt). |
| `ColumnName` | `string` | `"Pricing model"` | AI column heading. |
| `Concurrency` | `int` | `2` | Maximum cells running concurrently (staggered 140 ms apart). |
| `DensityOverride` | `EnrichColumnDensity?` | `null` | Overrides responsive density (Regular, Compact, Narrow). |
| `IsEditable` | `bool` | `true` | Shows the inline column editor pencil button. |
| `Labels` | `EnrichColumnLabels` | `EnrichColumnLabels.Default` | Localization and screen-reader wording. |
| `Model` | `EnrichColumnModel?` | `null` | Model name, detail, and mark shown in the footer. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Model name shown in the footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (Full, Reduced, Off). |
| `Note` | `string?` | `null` | Short note shown after the row count in the top bar (defaults to "sample data" while simulated). |
| `Prompt` | `string` | `"Find starting price and whether a free tier exists"` | Prompt run for each row. |
| `Simulation` | `EnrichColumnSimulation?` | `CreateDefault()` | Built-in simulation played when Rows is null; set explicitly to null for an empty frame. |
| `Title` | `string` | `"Prospects"` | Table name in the top bar (falls back to Simulation.Title when not explicitly set). |
| `InitialCells` | `IReadOnlyDictionary<string, EnrichColumnCell>?` | `null` | Pre-populated cells keyed by row ID. |
| `Rows` | `IReadOnlyList<EnrichColumnRow>?` | `null` | Rows to enrich; null plays Simulation.Rows. |
| `Enrich` | `Func<EnrichColumnRow, string, int, EnrichColumnResult>?` | `null` | Synchronous enrichment delegate (row, prompt, attempt). |
| `EnrichAsync` | `Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>>?` | `null` | Async enrichment delegate with SetActivity and CancellationToken. |
| `OnCellChanged` | `Action<EnrichColumnRow, EnrichColumnCellStatus, string>?` | `null` | Fired whenever a cell transitions state. |
| `OnCellStateChanged` | `Action<EnrichColumnRow, EnrichColumnCell>?` | `null` | AwA.Arc parity callback with full immutable EnrichColumnCell. |
| `OnColumnChanged` | `Action<EnrichColumnDefinition>?` | `null` | AwA.Arc parity callback invoked when the column name/prompt is edited and saved. |
| `OnPromptChanged` | `Action<string>?` | `null` | Backward-compatible callback invoked when the prompt is edited and saved. |
| `OnReady` | `Action<EnrichColumn>?` | `null` | Optional callback invoked on mount with the component instance (for programmatic control/tests). |
| `OnRunCompleted` | `Action<int, int>?` | `null` | Fired when a full run finishes with (doneCount, failedCount). |
| `OnRunSettled` | `Action<IReadOnlyDictionary<string, EnrichColumnCell>, bool>?` | `null` | AwA.Arc parity callback invoked when a run finishes or stops (cellsSnapshot, wasStopped). |
| `OnSourceRequested` | `Action<EnrichColumnRow, EnrichColumnSource>?` | `null` | Fired when a user clicks a source citation link. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Cells` | `IReadOnlyDictionary<string, EnrichColumnCell>` | `not extracted` | Read-only cells state exposed by the component. |
| `IsEditing` | `bool` | `not extracted` | Read-only is editing state exposed by the component. |
| `IsRunning` | `bool` | `not extracted` | Read-only is running state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `EnrichColumnCell` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `EnrichColumnCellStatus` | `—` | Where the cell is. |
| `Value` | `string?` | `—` | The value, once done. |
| `Source` | `EnrichColumnSource?` | `—` | Where the value came from, once done. |
| `Error` | `string?` | `—` | Why it failed, once failed. |
| `Activity` | `string?` | `—` | What the cell is doing while it runs ("Searching for the company"). |
| `Attempt` | `int` | `—` | How many times the cell has been run (1 on the first run). |
| `HasValue` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `EnrichColumnCellStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Not run yet: a dash. |
| `Running` | `1` | Working: a spinner and a shimmering activity label. |
| `Done` | `2` | Settled into a value, with its source when there is one. |
| `Failed` | `3` | Failed: an alert, "Failed" and the reason, with a retry control. |
| `Queued` | `4` | Waiting for a free worker: a clock and "Queued". |

### `EnrichColumnContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `EnrichColumnRow` | `—` | The row being enriched. |
| `Column` | `EnrichColumnDefinition` | `—` | The column as it was when this cell started. |
| `Prompt` | `string` | `—` | Text data supplied by the consuming application. |
| `Attempt` | `int` | `—` | How many times the cell has been run (1 on the first run). |
| `CancellationToken` | `CancellationToken` | `—` | Fires when the run is stopped or replaced. |

### `EnrichColumnDefinition` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The model's display name. |
| `Prompt` | `string` | `—` | Text data supplied by the consuming application. |

### `EnrichColumnDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` | 560 px and wider: everything shows. |
| `Compact` | `1` | Below 560 px: domain, source text, and model detail fold away. |
| `Narrow` | `2` | Below 440 px: 16 px gutters, values wrap to two lines in 60 px rows, failure reasons hide behind "Failed". |

### `EnrichColumnLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowHeader` | `string` | `—` | The header of the row column. |
| `Rows` | `Func<int, string>` | `—` | The row count in the top bar: "5 rows". |
| `SampleNote` | `string` | `—` | The note after the row count when the column runs its built-in simulation. |
| `RunColumn` | `string` | `—` | The column button before anything has run. |
| `Stop` | `string` | `—` | The column button while it runs. |
| `Rerun` | `string` | `—` | The column button once cells have values. |
| `Reset` | `string` | `—` | The reset button label. |
| `RetryFailed` | `string` | `—` | The retry-failed action label. |
| `EditColumn` | `string` | `—` | The name of the edit control on the column header. |
| `ColumnName` | `string` | `—` | The editor's name field. |
| `Prompt` | `string` | `—` | The editor's prompt field. |
| `SaveHint` | `string` | `—` | The editor's hint under the fields ("⌘ + Enter" on macOS). |
| `SaveAndRun` | `string` | `—` | The editor's save button. |
| `Cancel` | `string` | `—` | The editor's cancel button. |
| `NotRun` | `string` | `—` | A cell that has not run, for screen readers (the cell shows a dash). |
| `Queued` | `string` | `—` | A cell waiting for a worker. |
| `Working` | `Func<EnrichColumnRow, string>` | `—` | The running label before the enrich delegate sets one: "Researching Linear". |
| `Failed` | `string` | `—` | A failed cell's label. |
| `UnknownError` | `string` | `—` | The reason of a failure that came without a message. |
| `RunRow` | `Func<string, string>` | `—` | The name of a row's run control: "Run Linear". |

### `EnrichColumnModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The model's display name. |
| `Detail` | `string?` | `—` | A quiet detail after the name, such as the tools it uses ("web search"); folds away below 560 px. |
| `Mark` | `SvgDocument?` | `—` | A 24×24 stroked SVG glyph before the name; null draws Sparkles. |
| `MarkColor` | `Color?` | `—` | The mark's color; null uses the Accent token. |

### `EnrichColumnResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | The value, once done. |
| `Source` | `string?` | `—` | Where the value came from, once done. |
| `Error` | `string?` | `—` | Why it failed, once failed. |
| `Activity` | `string?` | `—` | What the cell is doing while it runs ("Searching for the company"). |
| `SourceInfo` | `EnrichColumnSource?` | `—` | Optional structured source (label + href); takes precedence over Source when set. |

### `EnrichColumnRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Primary` | `string` | `—` | Text data supplied by the consuming application. |
| `Secondary` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | The model's display name. |
| `Domain` | `string?` | `—` | Text data supplied by the consuming application. |
| `Logo` | `SvgDocument?` | `—` | Optional 24×24 stroked SVG glyph drawn at 16 px before the name; null draws a letter monogram in a tinted square. |
| `LogoColor` | `Color?` | `—` | Optional logo tint color; null uses the foreground color. |

### `EnrichColumnSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | The table's name in the top bar (the column's own Title wins when set). |
| `Column` | `EnrichColumnDefinition?` | `—` | The AI column's name and prompt (the column's own Column wins when set). |
| `Model` | `EnrichColumnModel?` | `—` | The model named in the footer (the column's own Model wins when set). |
| `Rows` | `IList<EnrichColumnRow>?` | `—` | The rows, in order. |
| `Answers` | `IList<EnrichColumnSimulationAnswer>?` | `—` | What each row settles into, matched by RowId. |

### `EnrichColumnSimulationAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | Text data supplied by the consuming application. |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Source` | `EnrichColumnSource?` | `—` | Structured data supplied by the consuming application. |
| `Steps` | `IList<EnrichColumnSimulationStep>` | `—` | Collection data supplied by the consuming application. |
| `Error` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/EnrichColumn.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
