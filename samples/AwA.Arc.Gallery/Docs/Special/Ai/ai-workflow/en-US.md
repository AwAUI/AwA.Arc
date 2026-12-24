---
title: "AI workflow"
summary: "Multi-stage AI pipeline status and node preview."
---

<Demo name="Interactive AI workflow card" />

## When to use

`AiWorkflow` — Multi-stage AI pipeline status and node preview.

- Use when you need multi-stage AI pipeline status and node preview.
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
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Real async runner & failure Retry recovery

Wire RunStep to execute real async logic per node (the Simulated pill hides automatically). Throw from any step to display the inline error block and Retry button, which resumes the workflow from that step while preserving earlier outputs.

<Demo name="Real async runner & failure Retry recovery" />

### Narrow responsive card (< 480 px)

Below 480 px card width, header actions stack cleanly, paddings tighten, status slots narrow from 72 px to 64 px, and step rows expand to 44 px with the detail line stacked below the title — all imperatively with zero DOM rebuilds.

<Demo name="Narrow responsive card (< 480 px)" />

### Empty trigger picker & loading skeleton

With Simulation = null and an empty step list, the card offers the catalog's triggers directly; setting IsLoading = true displays three measured skeleton rows while disabling Run and hiding the footer.

<Demo name="Empty trigger picker & loading skeleton" />

## Anatomy and states

Use AiWorkflow to visualize, edit, and test-run multi-step AI automation pipelines with branching routes, streaming model outputs, and failure recovery.

`AiWorkflow` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Live step runner with 220 ms pause + 240 ms gliding 5 px Accent dot & filled connector line, spring-animated inline previews for all 6 output types (Email, Label+Confidence+Streamed Reason, Route, Message, Record, Streamed Text), 5-word/34 ms chunked streaming, Branch path tabs with gliding Surface pill & 100 ms/160 ms crossfade + 0.22 s spring height swap, failure error + Retry recovery, and polite screen-reader announcements.
- Compact Add step command menu with live search filtering, gliding highlight pill, Up/Down/Enter/Escape and 1–9 digit shortcuts, empty-state trigger picker, and 3-row loading skeleton.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- 32 px step rows (44 px narrow) on a retained 1 px hairline vertical rail: 20 px app mark squares, crossfading/shimmering detail/activity line, fixed 72 px (64 px narrow) status slot with 450°/s spinner, and hover/focus-revealed remove button.
- **Semantic roles**: `radio`, `radiogroup`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-checked`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Interactive AI workflow automation card built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: 1 px bordered Surface card (max-width 640 px, radius 16 px) with responsive < 480 px narrow layout.
- **Responsive**: 32 px step rows (44 px narrow) on a retained 1 px hairline vertical rail: 20 px app mark squares, crossfading/shimmering detail/activity line, fixed 72 px (64 px narrow) status slot with 450°/s spinner, and hover/focus-revealed remove button.

## API reference

Public properties and callbacks on `AiWorkflow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Automatically plays and repeats simulated runs while on screen until the user interacts with the card. |
| `Description` | `string?` | `"Runs on every new email to support@example.com"` | One line of context under the name. Null shows the simulation's description while its flow is shown. |
| `IsEditable` | `bool` | `true` | Shows the add-step menu and row remove buttons. Triggers cannot be removed. |
| `IsLoading` | `bool` | `false` | Shows three skeleton steps while the workflow loads; Test run and Add step are unavailable. |
| `Labels` | `AiWorkflowLabels` | `Default` | Complete localization table for buttons, statuses, route phrases, footer summary, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Simulation` | `AiWorkflowSimulation?` | `CreateDefault()` | Built-in branching workflow played when Steps is null. Set explicitly to null for the empty state. |
| `Title` | `string?` | `"Escalate urgent support email"` | The workflow's name in the header. Null shows the simulation's name while its flow is shown. |
| `Catalog` | `IReadOnlyList<AiWorkflowCatalogItem>?` | `Simulation catalog` | Entries for the empty trigger picker and Add step command menu (search, Up/Down/Enter/Escape, 1–9 shortcuts). |
| `Steps` | `IReadOnlyList<AiWorkflowStep>?` | `null (simulated)` | Ordered steps; a Branch carries its paths and sits last at top level. Null plays Simulation; empty list shows the trigger picker. |
| `OnReady` | `Action<AiWorkflow>?` | `null` | Optional callback invoked once when the component mounts (useful for host/test handles). |
| `OnRunCompleted` | `Action?` | `null` | Backward-compatible callback invoked when a test run finishes. |
| `OnRunCompletedDetail` | `Action<AiWorkflowRunCompletedEvent>?` | `null` | Rich 1:1 AwA.Arc callback with status, total duration, outputs dictionary, and failed step id. |
| `OnStepsChanged` | `Action<IReadOnlyList<AiWorkflowStep>>?` | `null` | Backward-compatible callback invoked whenever steps are added, removed, or reordered. |
| `OnStepsChangedDetail` | `Action<AiWorkflowStepsChangedEvent>?` | `null` | Rich 1:1 AwA.Arc callback with change kind and affected step. |
| `RunStep` | `AiWorkflowStepRunner?` | `null (simulated)` | Async delegate executing each step for real. Null runs the built-in step simulation and shows the Simulated badge. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsRunning` | `bool` | `not extracted` | Read-only is running state exposed by the component. |

## Supporting types

### `AiWorkflowApp` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A short id (`"mail"`, `"ai"`, ...); built-in apps are found by it. |
| `Name` | `string` | `—` | The name read with the step (`"Create issue, Tracker, Done in 700ms"`). |
| `Mark` | `SvgDocument?` | `—` | The mark: a 24 × 24 stroked glyph, drawn in foreground or accent color. |
| `IsAccent` | `bool` | `—` | Draws the mark in the accent color (the AI steps). |

### `AiWorkflowBranchPath` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A short id (`"mail"`, `"ai"`, ...); built-in apps are found by it. |
| `Label` | `string` | `—` | The tab's label (`"Urgent"`). |
| `Steps` | `List<AiWorkflowStep>` | `—` | The steps on this path, in order. |

### `AiWorkflowCatalogItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `AiWorkflowStepKind` | `—` | Structured data supplied by the consuming application. |
| `App` | `AiWorkflowApp?` | `—` | The app this step belongs to (mark, display name, and accent flag). |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Detail` | `string?` | `—` | One line of detail beside/under the title (`"Support team"`). |
| `Activity` | `string?` | `—` | What the step says while it runs; the detail line crossfades to it and shimmers. |
| `Output` | `AiWorkflowOutput?` | `—` | Structured output shown by a simulated run. |
| `Duration` | `TimeSpan?` | `—` | Structured data supplied by the consuming application. |
| `Error` | `string?` | `—` | A simulated run fails with this message on its first attempt; Retry then passes. |
| `Paths` | `List<AiWorkflowBranchPath>` | `—` | A branch's paths (each with its own ordered steps). |

### `AiWorkflowChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Added` | `0` | A step was added from the add step menu or the empty state. |
| `Removed` | `1` | A step was removed with its remove button. |
| `Reordered` | `2` | A step was reordered within its step list. |

### `AiWorkflowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TestRun` | `string` | `—` | Text data supplied by the consuming application. |
| `Stop` | `string` | `—` | Text data supplied by the consuming application. |
| `Retry` | `string` | `—` | Text data supplied by the consuming application. |
| `AddStep` | `string` | `—` | Text data supplied by the consuming application. |
| `SearchPlaceholder` | `string` | `—` | Text data supplied by the consuming application. |
| `NoMatches` | `string` | `—` | Text data supplied by the consuming application. |
| `MenuName` | `string` | `—` | Text data supplied by the consuming application. |
| `ChooseTrigger` | `string` | `—` | Text data supplied by the consuming application. |
| `NoSteps` | `string` | `—` | Text data supplied by the consuming application. |
| `Remove` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Running` | `string` | `—` | Text data supplied by the consuming application. |
| `Failed` | `string` | `—` | Text data supplied by the consuming application. |
| `Skipped` | `string` | `—` | Text data supplied by the consuming application. |
| `Duration` | `Func<TimeSpan, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneSpoken` | `Func<TimeSpan?, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NotRun` | `string` | `—` | Text data supplied by the consuming application. |
| `StepName` | `Func<string, string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Simulated` | `string` | `—` | Text data supplied by the consuming application. |
| `Ready` | `string` | `—` | Text data supplied by the consuming application. |
| `Passed` | `Func<TimeSpan, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `AiWorkflowOutput` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Summary` | `string` | `—` | The output in one line of plain text (read in the run's announcements). |

### `AiWorkflowRunCompletedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `AiWorkflowRunStatus` | `—` | Structured data supplied by the consuming application. |
| `Duration` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |
| `Outputs` | `IReadOnlyDictionary<string, AiWorkflowOutput>` | `—` | Collection data supplied by the consuming application. |
| `FailedStepId` | `string?` | `—` | Text data supplied by the consuming application. |

### `AiWorkflowRunStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Passed` | `0` | Every step on the taken path finished. |
| `Failed` | `1` | Failed: its error and Retry show. |

### `AiWorkflowSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | The flow's name in the header (the card's own Title wins). |
| `Description` | `string?` | `—` | One line of context under the name (the card's own Description wins). |
| `Steps` | `IList<AiWorkflowStep>?` | `—` | The steps, in order; a branch carries its paths and must be the last top-level step. Adding or removing a step produces a new list and leaves this simulation intact. |
| `Catalog` | `IList<AiWorkflowCatalogItem>?` | `—` | The add-step menu's entries while this flow is shown (the card's own Catalog wins). |

### `AiWorkflowStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A short id (`"mail"`, `"ai"`, ...); built-in apps are found by it. |
| `Kind` | `AiWorkflowStepKind` | `—` | Structured data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `AppName` | `string` | `—` | Text data supplied by the consuming application. |
| `OutputPreview` | `string?` | `—` | Text data supplied by the consuming application. |
| `Duration` | `string?` | `—` | Text data supplied by the consuming application. |
| `Status` | `AiWorkflowStepStatus` | `—` | Structured data supplied by the consuming application. |
| `App` | `AiWorkflowApp?` | `—` | The app this step belongs to (mark, display name, and accent flag). |
| `Detail` | `string?` | `—` | One line of detail beside/under the title (`"Support team"`). |
| `Activity` | `string?` | `—` | What the step says while it runs; the detail line crossfades to it and shimmers. |
| `Output` | `AiWorkflowOutput?` | `—` | Structured output shown by a simulated run. |
| `EstimatedDuration` | `TimeSpan?` | `—` | How long a simulated run takes (600 ms when null and Duration is empty). |
| `Error` | `string?` | `—` | A simulated run fails with this message on its first attempt; Retry then passes. |
| `Paths` | `List<AiWorkflowBranchPath>` | `—` | A branch's paths (each with its own ordered steps). |

### `AiWorkflowStepKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Trigger` | `0` | Starts the flow (a new email, a schedule, a webhook). Always the first step; it cannot be removed. |
| `Ai` | `1` | A model step: classify, summarize, draft or extract. |
| `Action` | `2` | Does something in an app: posts a message, creates an issue, adds a row. |
| `Branch` | `3` | Picks one of its paths. One per flow, as the last top-level step. |

### `AiWorkflowStepStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Not reached yet (or no run). |
| `Running` | `1` | Running now: the activity line shimmers. |
| `Done` | `2` | Finished: its duration and output preview show. |
| `Failed` | `3` | Failed: its error and Retry show. |
| `Skipped` | `4` | On a branch path the run did not take. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AiWorkflow.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
