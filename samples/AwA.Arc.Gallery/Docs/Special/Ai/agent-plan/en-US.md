---
title: "Agent plan"
summary: "An editable, step-by-step agent execution plan checklist: reorder, rename, add, and stream suggestions in Draft mode, then track live progress, activity lines, failure recovery, and summary once approved."
---

<Demo name="Interactive agent execution plan" />

## When to use

`AgentPlan` is the structured plan card an agent presents between proposing what it will do and executing the work. While in `Draft` status, a user can review the steps, rename titles inline, drag or keyboard-reorder steps, remove or add steps, or ask the agent to suggest one more with `Keep planning`. Approving the draft locks the list and transitions the same card into a live execution checklist with per-step vector glyphs, elapsed durations, collapsible activity lines, failure recovery (`Retry` / `Skip`), and a final duration summary.

- **Human-approved coding and operations agents**: Propose a 4–8 step execution plan, let the user edit and approve it up front, and track progress live without running anything prior to approval.
- **Multi-step side panels or chat artifacts**: Highlight the active step with live activity lines while completed steps fold back to quiet text and total duration.
- **Failure recovery in long runs**: Surface step errors inline with `Retry` and `Skip` actions instead of burying failures in raw console logs.
- **Self-contained prototypes and documentation**: Drive the entire Draft → Running → Failed → Done journey via `AgentPlanSimulation` without a live backend.

## When not to use

- **Full transcript of tool calls and outputs**: Use [Chat thread](/arc/chat-thread) or [Tool call](/arc/tool-call) when users need complete argument payloads and tool outputs rather than a high-level plan.
- **Per-action runtime approval gates**: `AgentPlan` approves the plan once up front; use [Agent status](/arc/agent-status) (`WaitingApproval`) or [Agent approvals](/arc/agent-approvals) for individual risky actions mid-run.
- **Independent multi-agent timelines**: Use [Agent timeline](/arc/agent-timeline) to visualize parallel agents and handoffs along a time axis.
- **User-completed onboarding checklists**: Steps in `AgentPlan` belong to the agent and advance programmatically rather than being checked off by the user.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<AgentPlan>` with a goal, model name, and initial status:

```xml
@using AwA.Arc.Special.Ai

<AgentPlan
    Goal="Add full-text search to the help center"
    ModelName="GPT-6.1 Sol"
    Status="AgentPlanStatus.Draft"
    CanKeepPlanning="true" />
```

In C#, supply `Steps`, handle draft and run callbacks (`OnApproved`, `OnChanged`, `OnKeepPlanningRequested`, `OnPauseChanged`, `OnStepAction`, `OnStartOverRequested`), and update step states as your orchestrator runs:

```csharp
var plan = new AgentPlan
{
    Goal = "Add full-text search to the help center",
    Model = new AgentPlanModel("GPT-6.1 Sol", ArcIcons.Sparkles),
    Steps =
    [
        new AgentPlanStep("scan", "Index existing help center articles"),
        new AgentPlanStep("query", "Wire prefix search endpoint and ranking"),
        new AgentPlanStep("test", "Run integration suite and verify latency"),
    ],
    OnApproved = approvedSteps =>
    {
        plan.Status = AgentPlanStatus.Running;
        orchestrator.Start(approvedSteps);
    },
    OnStepAction = action => orchestrator.HandleStepAction(action.Step, action.Kind),
    OnPauseChanged = paused =>
        plan.Status = paused ? AgentPlanStatus.Paused : AgentPlanStatus.Running,
};
```

### Anatomy

1. **Header**: Optional model mark (`AgentPlanModel.Mark`), `"Plan · N steps"` with rolling tabular digits, `Goal` subtitle, and right-aligned model name in Draft mode or rolling `"M of N"` counter while running.
2. **Progress hairline**: A 2 px Accent line along the bottom of the header that springs with completed/skipped progress (hidden in Draft mode).
3. **Step list**: Numbered rows with a fixed lead column (drag grip in Draft, vector status glyph during run), inline-editable or read-only title, optional agent note (`Suggested`, `Added by the agent`), collapsible past-tense `Activities`, inline `Failed` error block with `Retry` / `Skip`, and a fixed trail column (remove button in Draft, elapsed duration or `"Skipped"` after completion).
4. **Add step row**: Appends a blank step in Draft mode and focuses its title field.
5. **Footer**: `Keep planning` and `Approve plan` in Draft; live status and `Pause`/`Resume` while running; bold `"Done in …"`, streamed `Summary`, and `Start over` once completed.

### Controlled host with live telemetry

<Demo name="Controlled host with live telemetry" />

Set `Status` explicitly to put `AgentPlan` in controlled mode—the component reports every user intent via callbacks without mutating run state internally:

| Callback | Trigger | Typical host action |
| --- | --- | --- |
| `OnApproved` | User clicks `Approve plan` | Receives trimmed, non-empty steps; start agent and set `Status = Running`. |
| `OnChanged` | Draft edit (`Rename`, `Move`, `Remove`, `Add`, `SuggestionStreamed`) | Sync local draft state using `AgentPlanChange.Kind` and `Steps`. |
| `OnKeepPlanningRequested` | User clicks `Keep planning` | Set `IsPlanning = true`, fetch suggestion, then call `StreamSuggestion(step)`. |
| `OnPauseChanged` | User clicks `Pause` (`true`) or `Resume` (`false`) | Pause or resume agent and update `Status` (`Paused` / `Running`). |
| `OnStepAction` | User clicks `Retry` or `Skip` on a failed step | Retry or skip the failed step and update its `State` / `Error`. |
| `OnStartOverRequested` | User clicks `Start over` when finished | Reset steps to `Pending` and set `Status = Draft`. |

While running, keep `Error` populated before setting `State = AgentPlanStepState.Failed` so announcements read the failure reason, and mark mid-run inserted steps with `NoteKind = AgentPlanNoteKind.AddedByAgent` to trigger the subtle 8% Accent wash. Imperative helpers `Approve()`, `Pause()`, `Resume()`, `Retry(step)`, `Skip(step)`, `KeepPlanning()`, `StartOver()`, `AddStep()`, `StreamSuggestion(step, index)`, `RenameStep(id, title)`, `MoveStep(id, delta)`, and `RemoveStep(id)` are also available directly on the instance.

### Narrow responsive card (< 420 px)

<Demo name="Narrow responsive card (< 420 px)" />

`AgentPlan` measures its own width up to 560 px. Below 420 px, header, list, and footer paddings tighten automatically and the Draft footer's `Keep planning` and `Approve plan` buttons expand into equal-width columns with zero DOM rebuilds, while step titles wrap freely and fixed lead/trail columns keep alignment steady.

### Done summary & empty draft states

<Demo name="Done summary & empty draft states" />

When all steps finish, `TotalDuration` sums only `Done` step durations (excluding `Skipped` and `Failed` steps) into the footer's `"Done in …"` prefix and streams `Summary` word by word. Setting `Simulation = null` with no `Steps` renders the clean empty draft prompt (`"Nothing is planned yet. Add a step, or let the agent keep planning."`) with `Approve plan` disabled until at least one step exists.

### Composition and shell properties

`AgentPlan` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Critically damped layout springs**: Row insertions, removals, drag-reorder drops, activity line expansions, failure blocks, progress hairline growth, and footer height changes settle on a bounce-free spring (~260 ms).
- **Six distinct step glyphs**: Pending ring, active 450°/s quarter-arc spinner (opacity-breathing under `Reduced` motion), paused ring with bars, green disc with 45 ms delayed 200 ms check stroke draw-in, red exclamation disc, and dashed skipped ring.
- **Shimmer, streaming & wash**: Active step titles carry a 1.8 s bell-band shimmer and settle to secondary ink over 240 ms in OKLab; `Keep planning` suggestions stream in chunks and mid-run `AddedByAgent` steps highlight with an 8% Accent wash before fading cleanly.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Semantic progress & status**: Exposes `role="progressbar"` (`aria-valuemin`, `aria-valuemax`, `aria-valuenow`, `aria-valuetext` such as `"2 of 6 steps finished"`) during runs and a polite `role="status"` live region (`aria-live="polite"`, `aria-atomic="true"`) announcing draft edits, approvals, step completions, mid-run insertions, failures, retries, skips, pause/resume, and final summaries.
- **Non-color state cues**: Each of the six step states uses a distinct vector glyph plus explicit text labels (`Pending`, `Active`, `Done`, `Failed`, `Skipped`).
- **Focus continuity**: Focus moves predictably across actions—to the newly added title on `Add step`, to `Pause` on `Approve plan`, to `Retry` when a step fails, back to `Pause` after `Retry`/`Skip`, and to `Start over` upon completion.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through each draft step's drag grip, editable title, and remove button, then footer actions (`Add step`, `Keep planning`, `Approve plan`, `Pause`/`Resume`, `Retry`/`Skip`, `Start over`). |
| `Alt+ArrowUp` / `Alt+ArrowDown` | Reorders the currently focused step title up or down while preserving the text caret. |
| `ArrowUp` / `ArrowDown` | Moves a focused drag grip up or down one step position. |
| `Enter` | Commits an inline step title rename while keeping focus in the field, or activates a focused button. |
| `Escape` | Reverts unsaved inline title edits since focus or last commit. |
| `Backspace` | Removes a step when pressed in an empty step title and moves focus to the neighboring step. |

## API reference

Public properties and callbacks on `AgentPlan`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CanKeepPlanning` | `bool` | `true` | Enables the `Keep planning` button; set `false` when no further suggestions are available. |
| `Goal` | `string?` | `null` | Plan objective displayed below the header and included in the card's accessible name. |
| `IsPlanning` | `bool` | `false` | Displays a spinner in `Keep planning` while awaiting a suggested step. |
| `Labels` | `AgentPlanLabels` | `Default` | Localization table for headings, counts, buttons, duration formatting, and announcements. |
| `Model` | `AgentPlanModel?` | `null` | Model identity (`Name`, optional 24×24 SVG `Mark`, optional `MarkColor`) for the header and agent notes. |
| `ModelName` | `string` | `""` | Shorthand model name shown in the Draft header; prefer `Model` for custom marks and colors. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `Simulation` | `AgentPlanSimulation?` | `CreateDefault()` | Event-driven 6-step simulation with mid-run inserts and failure recovery; set `null` for empty draft. |
| `Status` | `AgentPlanStatus?` | `null` | Controlled lifecycle status (`Draft`, `Running`, `Paused`, `Completed`/`Done`, `Failed`). Leave `null` for simulation. |
| `Summary` | `string?` | `null` | One-line summary streamed after `"Done in …"` once the plan completes. |
| `Steps` | `IReadOnlyList<AgentPlanStep>?` | `null` | Ordered plan steps with state, activities, notes, errors, and elapsed duration. |
| `OnApproved` | `Action<IReadOnlyList<AgentPlanStep>>?` | `null` | Raised when `Approve plan` is activated with trimmed non-empty steps. |
| `OnChanged` | `Action<AgentPlanChange>?` | `null` | Raised on draft edits (`Rename`, `Move`, `Remove`, `Add`, `SuggestionStreamed`). |
| `OnKeepPlanningRequested` | `Action?` | `null` | Raised when `Keep planning` is activated. |
| `OnPauseChanged` | `Action<bool>?` | `null` | Raised when `Pause` (`true`) or `Resume` (`false`) is activated. |
| `OnReady` | `Action<AgentPlan>?` | `null` | Raised once on mount with the mounted `AgentPlan` instance. |
| `OnStartOverRequested` | `Action?` | `null` | Raised when `Start over` is activated after completion. |
| `OnStatusChanged` | `Action<AgentPlanStatus>?` | `null` | Raised whenever `CurrentStatus` transitions. |
| `OnStepAction` | `Action<AgentPlanStepAction>?` | `null` | Raised when `Retry` or `Skip` is activated on a failed step. |
| `OnStepRemoved` | `Action<AgentPlanStep>?` | `null` | Raised when a draft step is removed. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentStatus` | `AgentPlanStatus` | `Draft` | Read-only active status (`Status`, simulation status, or uncontrolled status). |
| `CurrentSteps` | `IReadOnlyList<AgentPlanStep>` | `[]` | Read-only current list of steps displayed in the plan. |
| `EffectiveGoal` | `string?` | `computed` | Read-only resolved goal from `Goal` or active `Simulation`. |
| `EffectiveModel` | `AgentPlanModel?` | `computed` | Effective model identity shown in the header and agent-inserted notes. |
| `EffectiveSummary` | `string?` | `computed` | Read-only resolved completion summary from `Summary` or active `Simulation`. |
| `Progress` | `double` | `0` | Read-only normalized progress `[0, 1]` computed from `Done` and `Skipped` steps. |
| `TotalDuration` | `TimeSpan` | `TimeSpan.Zero` | Read-only sum of elapsed durations across `Done` steps (excluding `Skipped` and `Failed`). |

## Supporting types

### `AgentPlanChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanStep>` | `—` | Updated ordered list of draft steps after the change. |
| `Kind` | `AgentPlanChangeKind` | `—` | Kind of draft mutation (`Rename`, `Move`, `Remove`, `Add`, or `SuggestionStreamed`). |
| `Step` | `AgentPlanStep?` | `null` | The specific step affected by the draft change. |

### `AgentPlanChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rename` | `0` | A step title was saved on `Enter` or blur. |
| `Move` | `1` | A step was reordered via pointer drag or keyboard shortcuts. |
| `Remove` | `2` | A step was removed via the remove button or emptying its title. |
| `Add` | `3` | A new empty step was appended via `Add step`. |
| `SuggestionStreamed` | `4` | A suggested step finished streaming in and became editable. |

### `AgentPlanLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Plan"` | Bold heading word starting the header. |
| `HeadingSeparator` | `string` | `" · "` | Separator placed between `Heading` and the step count. |
| `StepCount` | `Func<int, string>` | `—` | Step count formatter (e.g., `"6 steps"`, `"1 step"`). |
| `Position` | `Func<int, int, string>` | `—` | Active step counter formatter on the header right (`"3 of 6"`). |
| `PlanName` | `Func<string, string, string>` | `—` | Accessible group name formatter combining model name and goal. |
| `StepsName` | `string` | `"Plan steps"` | Accessible name for the ordered list of steps. |
| `ActivityName` | `string` | `"Step activity"` | Accessible name for a step's activity lines container. |
| `TitlePlaceholder` | `string` | `"Describe this step"` | Placeholder text for an empty draft step title. |
| `TitleName` | `Func<int, string>` | `—` | Accessible name formatter for a step title field (`"Step 3"`). |
| `MoveName` | `Func<int, string, string>` | `—` | Accessible name formatter for a drag handle (`"Move step 3: …"`). |
| `RemoveName` | `Func<int, string, string>` | `—` | Accessible name formatter for a remove button (`"Remove step 3: …"`). |
| `EditHint` | `string` | `—` | Hidden hint explaining `Alt+Up/Down` and `Escape` editing shortcuts. |
| `EmptyPlan` | `string` | `—` | Message displayed when the draft has zero steps. |
| `AddStep` | `string` | `"Add step"` | Label for the button that appends a draft step. |
| `KeepPlanning` | `string` | `"Keep planning"` | Label for the button that requests another suggested step. |
| `Approve` | `string` | `"Approve plan"` | Label for the button that locks the draft and starts execution. |
| `Pause` | `string` | `"Pause"` | Label for the footer pause button while running. |
| `Resume` | `string` | `"Resume"` | Label for the footer resume button while paused. |
| `Retry` | `string` | `"Retry"` | Label for the retry button on a failed step. |
| `Skip` | `string` | `"Skip"` | Label for the skip button on a failed step. |

### `AgentPlanModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name of the model shown in the Draft header and accessible name. |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG mark rendered in the header and agent notes. |
| `MarkColor` | `Color?` | `null` | Optional custom tint color applied to `Mark`. |

### `AgentPlanNoteKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Plain `Note` or `Detail` text without a leading model mark. |
| `Suggested` | `1` | Step suggested by the agent during planning (`Keep planning`), prefixed with `"Suggested"`. |
| `AddedByAgent` | `2` | Step inserted mid-run by the agent, prefixed with `"Added by the agent"` and an Accent wash. |

### `AgentPlanScriptedStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable step identifier matching the scripted `AgentPlanStepScript`. |
| `Title` | `string` | `—` | Initial step instruction text in the simulated draft. |
| `Script` | `AgentPlanStepScript` | `—` | Scripted activity lines, duration, optional failure, and mid-run insertion. |

### `AgentPlanSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanScriptedStep>` | `—` | Initial scripted steps shown in the simulated draft. |
| `Suggestions` | `IReadOnlyList<AgentPlanScriptedStep>` | `—` | Queue of suggested steps streamed when `Keep planning` is clicked. |
| `GenericScript` | `AgentPlanStepScript?` | `null` | Fallback script used for user-added steps that lack a dedicated script. |
| `Goal` | `string?` | `null` | Simulated plan goal shown under the header. |
| `Model` | `AgentPlanModel?` | `null` | Simulated model identity displayed in the header. |
| `Summary` | `string?` | `null` | Simulated completion summary streamed after `"Done in …"`. |
| `Status` | `AgentPlanStatus` | `Draft` | Current simulation lifecycle status. |
| `IsAttached` | `bool` | `false` | Whether the simulation is currently bound to an `AgentPlan` instance. |
| `CanKeepPlanning` | `bool` | `true` | Whether unused suggestions remain in the simulation queue. |
| `IsWaiting` | `bool` | `false` | Whether the simulation is paused waiting on user decision (e.g., `Retry`/`Skip`). |

### `AgentPlanStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Draft` | `0` | Editable draft where steps can be renamed, reordered, removed, or added before approval. |
| `Running` | `1` | Approved plan currently executing step by step. |
| `Paused` | `2` | Execution is paused and can be continued via `Resume`. |
| `Completed` | `3` | All steps have completed or been skipped; footer shows `TotalDuration` and `Summary`. |
| `Failed` | `4` | Execution halted due to a failed step awaiting `Retry` or `Skip`. |
| `Done` | `3` | Alias for `Completed`. |

### `AgentPlanStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable step identifier preserved across renames and reorders. |
| `Title` | `string` | `—` | Step title / instruction text. |
| `Detail` | `string?` | `null` | Optional secondary detail fallback when `Note` is omitted. |
| `State` | `AgentPlanStepState` | `Pending` | Current step execution state (`Pending`, `Active`, `Done`, `Failed`, `Skipped`). |
| `Duration` | `string?` | `null` | Formatted duration string shown on the right when `Done` (when `Elapsed` is unset). |
| `Activities` | `IReadOnlyList<string>?` | `null` | Short past-tense activity lines shown under an `Active` or `Failed` step and folded when `Done`. |
| `Note` | `string?` | `null` | Optional note below the title; falls back to `NoteKind` default or `Detail`. |
| `NoteKind` | `AgentPlanNoteKind` | `None` | Provenance of the step (`None`, `Suggested`, or `AddedByAgent`). |
| `Error` | `string?` | `null` | Failure explanation rendered after `"Failed"` while `State` is `Failed`. |
| `Elapsed` | `TimeSpan?` | `null` | Structured step duration summed into `TotalDuration` and formatted on the right. |

### `AgentPlanStepAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `AgentPlanStepActionKind` | `—` | User recovery action (`Retry` or `Skip`). |
| `Step` | `AgentPlanStep` | `—` | The failed step targeted by the action. |

### `AgentPlanStepActionKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Retry` | `0` | Re-run the failed step. |
| `Skip` | `1` | Skip the failed step and advance to the next step. |

### `AgentPlanStepScript` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Activities` | `IReadOnlyList<string>` | `—` | Past-tense activity lines emitted sequentially while the step runs. |
| `Duration` | `TimeSpan` | `—` | Simulated step duration displayed once finished. |
| `FailureReason` | `string?` | `null` | When set, causes the first run attempt to fail with this message and await `Retry` or `Skip`. |
| `RetryActivities` | `IReadOnlyList<string>` | `[]` | Activity lines emitted when a failed step is retried. |
| `RetryDuration` | `TimeSpan?` | `null` | Duration reported after a successful retry (falls back to `Duration`). |
| `Inserts` | `AgentPlanScriptedStep?` | `null` | Optional step dynamically inserted by the agent mid-run after this step. |
| `InsertAfterActivity` | `int` | `0` | Zero-based activity index after which `Inserts` is spliced into the plan. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, stroke check draw-in, shimmers, and wash highlights. |
| `Reduced` | `1` | Reduced motion: opacity-breathing spinner and quick fades without spatial movement. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent timeline](/arc/agent-timeline): Chronological trace of multi-agent steps, latency, and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt, and history usage.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentPlan.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
