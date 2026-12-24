---
title: "Agent plan"
summary: "Step-by-step executable agent plan checklist."
---

<Demo name="Interactive agent execution plan" />

## When to use

`AgentPlan` — Step-by-step executable agent plan checklist.

- Use when you need step-by-step executable agent plan checklist.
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

### Controlled host with live telemetry

Set Status explicitly to control every transition from your own agent orchestrator. This demo wires Approve, Pause/Resume, Keep planning, Retry, Skip, and Start over with live event reporting.

<Demo name="Controlled host with live telemetry" />

### Narrow responsive card (< 420 px)

Below 420 px card width, header/list/footer paddings tighten automatically and Draft footer buttons expand into equal-width columns with zero DOM rebuilds.

<Demo name="Narrow responsive card (< 420 px)" />

### Done summary & empty draft states

Completed runs sum only Done step durations (excluding Skipped steps) into the bold Done in prefix and stream the summary; Simulation = null renders the clean empty draft prompt.

<Demo name="Done summary & empty draft states" />

## Anatomy and states

Use AgentPlan whenever an agent proposes a multi-step execution plan for human review before running, then transitions the same card into a live checklist with real-time progress, activity traces, failure recovery, and summary.

`AgentPlan` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive agent plan card built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header with model mark, `"Plan · N steps"` rolling tabular counter, crossfading model name / `"M of N"` rolling position, goal subtitle, and 2 px spring-animated bottom Accent progress hairline.
- Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming.
- Live run checklist: 6 distinct vector step glyphs (Pending ring, Active 450°/s quarter-arc spinner with Reduced-motion breath pulse, Paused ring+bars, Done disc + 45 ms delayed 200 ms check stroke draw-in, Failed disc+exclamation, Skipped dashed ring+bar), 1.8 s bell-band active title shimmer, 240 ms OKLab title settling, spring-animated verb-icon activity lines, mid-run agent-inserted 8% Accent wash, and inline Failure block with Retry & Skip.
- Built-in 6-step AgentPlanSimulation with exact measured beats, Light/Dark OKLCH palette, responsive < 420 px narrow layout, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming.
- **Semantic roles**: `progressbar`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-hidden`, `aria-label`, `aria-live`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming.
- **Responsive**: Built-in 6-step AgentPlanSimulation with exact measured beats, Light/Dark OKLCH palette, responsive < 420 px narrow layout, and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `AgentPlan`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CanKeepPlanning` | `bool` | `true` | False disables Keep planning (the agent has no more suggestions). |
| `Goal` | `string?` | `null` | What the plan is for, shown under the header and in the plan's accessible name. |
| `IsPlanning` | `bool` | `false` | True while Keep planning is waiting for a suggested step (renders spinner in the button). |
| `Labels` | `AgentPlanLabels` | `Default` | Complete localization table for headings, counts, positions, buttons, durations, and screen-reader announcements. |
| `Model` | `AgentPlanModel?` | `null` | Model identity (name, optional 24×24 SVG mark, optional color) leading the header and agent-originated notes. |
| `ModelName` | `string` | `""` | Model name shown in Draft header (backward-compatible string property; prefer Model for custom mark/color). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Simulation` | `AgentPlanSimulation?` | `CreateDefault()` | Scripted event-driven simulation with exact measured beats, mid-run inserts, and failure-once Retry/Skip. Set null for empty draft. |
| `Status` | `AgentPlanStatus?` | `null (simulated)` | Explicit lifecycle status (Draft, Running, Paused, Completed/Done, Failed). Leave null to drive via Simulation. |
| `Summary` | `string?` | `null` | One-line summary streamed after `"Done in …"` when the plan finishes. |
| `Steps` | `IReadOnlyList<AgentPlanStep>?` | `null (simulated)` | Ordered plan steps with state, activities, note/noteKind, error, and elapsed duration. |
| `OnApproved` | `Action<IReadOnlyList<AgentPlanStep>>?` | `null` | Invoked when the approved event occurs; inspect the delegate signature for its event payload. |
| `OnChanged` | `Action<AgentPlanChange>?` | `null` | Invoked when the changed event occurs; inspect the delegate signature for its event payload. |
| `OnKeepPlanningRequested` | `Action?` | `null` | Invoked when the keep planning requested event occurs; inspect the delegate signature for its event payload. |
| `OnPauseChanged` | `Action<bool>?` | `null` | Invoked after pause changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<AgentPlan>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnStartOverRequested` | `Action?` | `null` | Invoked when the start over requested event occurs; inspect the delegate signature for its event payload. |
| `OnStatusChanged` | `Action<AgentPlanStatus>?` | `null` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `OnStepAction` | `Action<AgentPlanStepAction>?` | `null` | Invoked when the step action event occurs; inspect the delegate signature for its event payload. |
| `OnStepRemoved` | `Action<AgentPlanStep>?` | `null` | Invoked when the step removed event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentStatus` | `AgentPlanStatus` | `not extracted` | Read-only current status state exposed by the component. |
| `CurrentSteps` | `IReadOnlyList<AgentPlanStep>` | `not extracted` | Read-only current steps state exposed by the component. |
| `EffectiveGoal` | `string?` | `not extracted` | Read-only effective goal state exposed by the component. |
| `EffectiveModel` | `AgentPlanModel?` | `not extracted` | Effective model shown in header and notes. |
| `EffectiveSummary` | `string?` | `not extracted` | Read-only effective summary state exposed by the component. |
| `Progress` | `double` | `not extracted` | Read-only progress state exposed by the component. |
| `TotalDuration` | `TimeSpan` | `not extracted` | Read-only total duration state exposed by the component. |

## Supporting types

### `AgentPlanChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanStep>` | `—` | Collection data supplied by the consuming application. |
| `Kind` | `AgentPlanChangeKind` | `—` | Structured data supplied by the consuming application. |
| `Step` | `AgentPlanStep?` | `—` | Structured data supplied by the consuming application. |

### `AgentPlanChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rename` | `0` | A step title was saved (Enter or leaving the field). |
| `Move` | `1` | A step was moved (dropped after a drag, or moved with the keyboard). |
| `Remove` | `2` | A step was removed (its remove button, Backspace in an empty title, or an emptied title losing focus). |
| `Add` | `3` | An empty step was added at the end (Add step). |
| `SuggestionStreamed` | `4` | A suggested step finished streaming in and became editable. |

### `AgentPlanLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `—` | The bold word that starts the header ("Plan"). |
| `HeadingSeparator` | `string` | `—` | What separates Heading from the step count. |
| `StepCount` | `Func<int, string>` | `—` | The step count after the heading; the argument is the number of steps ("6 steps", "1 step"). |
| `Position` | `Func<int, int, string>` | `—` | The run position on the right of the header; arguments are current step (1-based) and count. |
| `PlanName` | `Func<string, string, string>` | `—` | The plan's accessible name; arguments are the model's name (null without a model) and the goal. |
| `StepsName` | `string` | `—` | The accessible name of the list of steps. |
| `ActivityName` | `string` | `—` | The accessible name of a step's activity lines. |
| `TitlePlaceholder` | `string` | `—` | The placeholder of an empty step title. |
| `TitleName` | `Func<int, string>` | `—` | The accessible name of a step's title field; argument is the 1-based position. |
| `MoveName` | `Func<int, string, string>` | `—` | The accessible name of a step's drag handle; arguments are its 1-based position and title. |
| `RemoveName` | `Func<int, string, string>` | `—` | The accessible name of a step's remove button; arguments are its 1-based position and title. |
| `EditHint` | `string` | `—` | The hidden hint that describes every title field, drag handle and remove button. |
| `EmptyPlan` | `string` | `—` | The sentence shown while the draft has no steps. |
| `AddStep` | `string` | `—` | The button under the steps that adds an empty one. |
| `KeepPlanning` | `string` | `—` | The button that asks the agent for one more step. |
| `Approve` | `string` | `—` | The button that approves the draft and starts the run. |
| `Pause` | `string` | `—` | The button that pauses the run. |
| `Resume` | `string` | `—` | The button that resumes a paused run. |
| `Retry` | `string` | `—` | The button that runs a failed step again. |
| `Skip` | `string` | `—` | The button that leaves a failed step. |

### `AgentPlanModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `AgentPlanNoteKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | A plain note (Note) with no mark, or no note at all. |
| `Suggested` | `1` | A step the agent suggested while planning (Keep planning): the mark and "Suggested". |
| `AddedByAgent` | `2` | A step the agent inserted while running: the mark and "Added by the agent". |

### `AgentPlanScriptedStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Script` | `AgentPlanStepScript` | `—` | Structured data supplied by the consuming application. |

### `AgentPlanSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanScriptedStep>` | `—` | Collection data supplied by the consuming application. |
| `Suggestions` | `IReadOnlyList<AgentPlanScriptedStep>` | `—` | Collection data supplied by the consuming application. |
| `GenericScript` | `AgentPlanStepScript?` | `—` | Structured data supplied by the consuming application. |
| `Goal` | `string?` | `—` | Text data supplied by the consuming application. |
| `Model` | `AgentPlanModel?` | `—` | Structured data supplied by the consuming application. |
| `Summary` | `string?` | `—` | Text data supplied by the consuming application. |
| `Status` | `AgentPlanStatus` | `—` | Structured data supplied by the consuming application. |
| `IsAttached` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CanKeepPlanning` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsWaiting` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `AgentPlanStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Draft` | `0` | The plan is a draft: steps can be renamed, moved, removed and added, then approved. |
| `Running` | `1` | The plan was approved and the agent is working through it. |
| `Paused` | `2` | The run is paused; Resume continues it. |
| `Completed` | `3` | Every step is finished; the footer shows the total time and the summary. |
| `Failed` | `4` | The run halted in a failed state. |
| `Done` | `3` | Alias for Completed matching official `AwA.Arc.AgentPlanStatus.Done`. |

### `AgentPlanStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `State` | `AgentPlanStepState` | `—` | Structured data supplied by the consuming application. |
| `Duration` | `string?` | `—` | The time shown once the step is done. |
| `Activities` | `IReadOnlyList<string>?` | `—` | Short past-tense activity lines the agent reports while working on the step ("Read 5 files", "Ran 9 tests"). Shown under the active and failed step and folded away when the step is done or skipped. |
| `Note` | `string?` | `—` | Optional note under the title. Null falls back to the default text of NoteKind ("Suggested", "Added by the agent") or Detail when provided. |
| `NoteKind` | `AgentPlanNoteKind` | `—` | Where the step came from: agent-originated notes are led by the model's mark. |
| `Error` | `string?` | `—` | Why the step failed, shown after the word "Failed" while State is Failed. |
| `Elapsed` | `TimeSpan?` | `—` | Structured duration of a finished step (added to TotalDuration and formatted on the right). |

### `AgentPlanStepAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `AgentPlanStepActionKind` | `—` | Structured data supplied by the consuming application. |
| `Step` | `AgentPlanStep` | `—` | Structured data supplied by the consuming application. |

### `AgentPlanStepActionKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Retry` | `0` | Run the failed step again. |
| `Skip` | `1` | Leave the failed step and continue with the next one. |

### `AgentPlanStepScript` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Activities` | `IReadOnlyList<string>` | `—` | Short past-tense activity lines the agent reports while working on the step ("Read 5 files", "Ran 9 tests"). Shown under the active and failed step and folded away when the step is done or skipped. |
| `Duration` | `TimeSpan` | `—` | The time shown once the step is done. |
| `FailureReason` | `string?` | `—` | When set, the step fails once after its last activity line with this reason and waits for Retry or Skip. |
| `RetryActivities` | `IReadOnlyList<string>` | `—` | The activity lines appended when the failed step is retried. |
| `RetryDuration` | `TimeSpan?` | `—` | The time shown when the step finishes after a retry (null falls back to Duration). |
| `Inserts` | `AgentPlanScriptedStep?` | `—` | A step the agent inserts after this one while running (null for none). |
| `InsertAfterActivity` | `int` | `—` | The 0-based activity line index after which Inserts is inserted. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentPlan.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
