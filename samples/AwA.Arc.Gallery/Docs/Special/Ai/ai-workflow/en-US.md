---
title: "AI workflow"
summary: "A multi-stage AI automation card combining triggers, model steps, branching paths, and app actions on a single vertical rail—with inline output previews, a compact Add step command menu, and live or simulated test runs."
---

<Demo name="Interactive AI workflow card" />

## When to use

`AiWorkflow` presents a focused AI automation pipeline where an app trigger, model steps, a conditional branch, and downstream app actions sit along a single 1 px hairline rail. Running a test glides a 5 px Accent dot down the connector from step to step, shimmers the active step's activity line, reveals typed inline previews (emails, confidence labels, routes, messages, records, or streamed drafts), and supports branching tabs, adding steps from a searchable command menu, and inline `Retry` recovery on errors.

- **Automation & integration builders**: Let users assemble and test-run a trigger, one or two AI steps, a branch, and app actions directly in place.
- **Product onboarding & tours**: Demonstrate where an AI classification or drafting step fits between the apps a team already uses.
- **Workflow run verification**: Preview each step's execution time and structured output without opening a full canvas editor.

## When not to use

- **Large free-form node graphs with loops or merges**: Use [Workflow canvas](/arc/workflow-canvas) when flows exceed one linear rail and a single terminal branch.
- **Live autonomous agent runs or individual tool calls**: Use [Agent status](/arc/agent-status) or [Tool call](/arc/tool-call) for open-ended agent execution.
- **Editable pre-run agent checklists**: Use [Agent plan](/arc/agent-plan) when an agent drafts numbered prose steps for human approval.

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

In `.awaui` markup, mount `<AiWorkflow>` with a workflow title, description, and editable/autoplay flags:

```xml
@using AwA.Arc.Special.Ai

<AiWorkflow
    Title="Escalate urgent support email"
    Description="Runs on every new email to support@example.com"
    IsEditable="true"
    AutoPlay="false" />
```

In C#, define `Steps` (`Trigger`, `Ai`, `Action`, and an optional terminal `Branch` with `Paths`), supply `Catalog` for the Add step command menu, and optionally wire `RunStep` for live execution:

```csharp
var workflow = new AiWorkflow
{
    Title = "Escalate urgent support email",
    Description = "Runs on every new email to support@example.com",
    AutoPlay = false,
    Steps =
    [
        new AiWorkflowStep { Id = "mail", Kind = AiWorkflowStepKind.Trigger, App = AiWorkflowApp.Mail, Title = "New email", Detail = "support@example.com" },
        new AiWorkflowStep { Id = "classify", Kind = AiWorkflowStepKind.Ai, App = AiWorkflowApp.Ai, Title = "Classify with Claude Sonnet 5.5", Activity = "Reading the email" },
        new AiWorkflowStep { Id = "issue", Kind = AiWorkflowStepKind.Action, App = AiWorkflowApp.Tracker, Title = "Create issue", Detail = "Support team" },
    ],
    RunStep = async (step, ctx) =>
    {
        using var response = await http.PostAsync($"/api/workflows/test/{step.Id}", null, ctx.Cancellation);
        response.EnsureSuccessStatusCode();
        return new AiWorkflowTextOutput { Text = await response.Content.ReadAsStringAsync(ctx.Cancellation) };
    },
    OnRunCompletedDetail = ev => LogRun(ev.Status, ev.Duration, ev.FailedStepId),
    OnStepsChangedDetail = ev => SyncSteps(ev.Kind, ev.Steps),
};
```

When `Steps` is `null`, `AiWorkflow` plays its `Simulation` (`AiWorkflowSimulation.CreateDefault()` by default) and shows the `"Simulated"` badge whenever `RunStep` is unset.

### Anatomy

1. **Header**: Workflow `Title`, `Description`, optional `"Simulated"` pill (when `RunStep` is `null`), `Add step` button (when `IsEditable` is `true`), and `Test run` / `Stop` button.
2. **Step rail & rows**: 32 px rows (44 px in narrow `< 480 px` mode) along a 1 px hairline rail with a 20 px app mark, step title, crossfading/shimmering detail or activity line, fixed 72 px (64 px narrow) status slot with 450°/s spinner, and hover/focus-revealed remove button (triggers cannot be removed).
3. **Inline output previews**: Spring-animated previews under completed steps (`AiWorkflowEmailOutput`, `AiWorkflowLabelOutput`, `AiWorkflowRouteOutput`, `AiWorkflowMessageOutput`, `AiWorkflowRecordOutput`, and `AiWorkflowTextOutput`), plus inline error blocks with `Retry`.
4. **Branch path tabs**: Gliding pill `radiogroup` switcher (`100 ms` / `160 ms` crossfade + 0.22 s spring height swap) marking untaken path steps as `Skipped`.
5. **Footer**: Run readiness, total passed duration (`"Passed in 2.4s"`), or active step progress.

### Real async runner & failure Retry recovery

<Demo name="Real async runner & failure Retry recovery" />

Wire `RunStep` (`AiWorkflowStepRunner`) to execute real async logic per node—the `"Simulated"` pill hides automatically. Throwing an exception from any step halts the run at that node, renders the inline error block with the exception message, and shows `Retry`, which resumes execution from the failed step while preserving earlier step outputs. You can also drive runs or edits imperatively via `StartRun()`, `StopRun()`, `Retry()`, `GetStepStatus(id)`, `GetStepOutput(id)`, `AddStep(item)`, `RemoveStep(id)`, `MoveStep(id, delta)`, and `OpenAddMenu()`.

### Narrow responsive card (< 480 px)

<Demo name="Narrow responsive card (< 480 px)" />

`AiWorkflow` measures its own width up to 640 px. Below 480 px, header actions stack cleanly below the title, card paddings tighten, status slots narrow from 72 px to 64 px, and step rows expand from 32 px to 44 px with the detail line stacked neatly below the title—all imperatively with zero DOM rebuilds.

### Empty trigger picker & loading skeleton

<Demo name="Empty trigger picker & loading skeleton" />

Setting `Simulation = null` with an empty `Steps` list displays the catalog's triggers directly so users can pick a starting event (or `"No steps yet"` when `Catalog` is empty). Setting `IsLoading = true` displays three measured skeleton rows while disabling `Test run` and `Add step`.

### Composition and shell properties

`AiWorkflow` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Connector dot & rail fill**: Transitioning between steps pauses 220 ms, then glides a 5 px Accent dot down the connector over 240 ms while filling the rail behind it.
- **Output & error springs**: Inline output previews, error/Retry blocks, added/removed rows, and branch path swaps animate smoothly on a bounce-free 0.22 s critically damped spring.
- **Streamed reasons & text**: `AiWorkflowLabelOutput` reasons and `AiWorkflowTextOutput` drafts stream 5 words every 34 ms with per-chunk fades inside pre-measured bounds.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Structured step names & branch radiogroup**: Branch path tabs form a roving-focus `role="radiogroup"` (`aria-checked`), and every step carries a combined accessible label (`StepName`) with title, app name, and status.
- **Polite live announcements**: Run start, step outcomes, failures, added/removed steps, and completion summaries announce via `aria-live="polite"` (`aria-atomic="true"`), appending `"Simulated, nothing was sent."` when simulated.
- **Add step command menu**: Includes live search filtering across title, app, and detail, keyboard highlight navigation, and `1`–`9` digit shortcuts when the search field is empty.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across `Test run`/`Stop`, `Add step`, per-row remove buttons, branch path tabs, and `Retry` on a failed step. |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` (on branch tabs) | Switches between branch paths within the `radiogroup`. |
| `ArrowUp` / `ArrowDown` (in Add step menu) | Moves the active highlight through filtered catalog items. |
| `Enter` / `Space` | Starts or stops a run, opens the Add step menu, adds the highlighted catalog item, removes a step, or retries a failed step. |
| `1`–`9` (in Add step menu) | Quickly adds the corresponding numbered catalog item when the search input is empty. |
| `Escape` | Closes the Add step menu and returns focus to `Add step`. |

## API reference

Public properties and callbacks on `AiWorkflow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Automatically plays and repeats simulated runs while visible until the user interacts. |
| `Description` | `string?` | `"Runs on every new email to support@example.com"` | Context subtitle under `Title`; `null` uses the active simulation's description. |
| `IsEditable` | `bool` | `true` | Shows `Add step` and per-row remove buttons (triggers remain non-removable). |
| `IsLoading` | `bool` | `false` | Displays three skeleton rows and disables `Test run` and `Add step`. |
| `Labels` | `AiWorkflowLabels` | `Default` | Localization table for buttons, statuses, duration formats, and announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `Simulation` | `AiWorkflowSimulation?` | `CreateDefault()` | Built-in branching workflow played when `Steps` is `null`; set `null` for empty state. |
| `Title` | `string?` | `"Escalate urgent support email"` | Header title; `null` uses the active simulation's title. |
| `Catalog` | `IReadOnlyList<AiWorkflowCatalogItem>?` | `Simulation catalog` | Entries offered in the empty trigger picker and searchable `Add step` menu. |
| `Steps` | `IReadOnlyList<AiWorkflowStep>?` | `null` | Ordered workflow steps (`Branch` sits last at top level); empty list shows the trigger picker. |
| `OnReady` | `Action<AiWorkflow>?` | `null` | Invoked once on mount with the mounted `AiWorkflow` instance. |
| `OnRunCompleted` | `Action?` | `null` | Shorthand callback invoked when a test run finishes. |
| `OnRunCompletedDetail` | `Action<AiWorkflowRunCompletedEvent>?` | `null` | Detailed callback receiving run status, total duration, outputs dictionary, and failed step ID. |
| `OnStepsChanged` | `Action<IReadOnlyList<AiWorkflowStep>>?` | `null` | Shorthand callback invoked when steps are added, removed, or reordered. |
| `OnStepsChangedDetail` | `Action<AiWorkflowStepsChangedEvent>?` | `null` | Detailed callback receiving the change kind, updated steps list, and affected step. |
| `RunStep` | `AiWorkflowStepRunner?` | `null` | Async delegate executing each step; `null` uses step simulation and displays the `"Simulated"` badge. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsRunning` | `bool` | `false` | Read-only flag indicating whether a workflow test run is actively executing. |

## Supporting types

### `AiWorkflowApp` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Short identifier (`"mail"`, `"ai"`, `"tracker"`, etc.) resolving built-in apps. |
| `Name` | `string` | `—` | App display name read alongside the step title and status. |
| `Mark` | `SvgDocument?` | `null` | 24×24 stroked SVG glyph rendered inside the 20 px step square. |
| `IsAccent` | `bool` | `false` | Draws `Mark` in the theme Accent color (used for AI model steps). |

### `AiWorkflowBranchPath` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique branch path identifier matched by `AiWorkflowRouteOutput`. |
| `Label` | `string` | `—` | Tab label displayed in the branch path switcher (e.g., `"Urgent"`). |
| `Steps` | `List<AiWorkflowStep>` | `—` | Ordered steps executed when this branch path is taken. |

### `AiWorkflowCatalogItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `AiWorkflowStepKind` | `—` | Step role (`Trigger`, `Ai`, `Action`, or `Branch`). |
| `App` | `AiWorkflowApp?` | `null` | App identity (`Mark`, `Name`, and `IsAccent` flag). |
| `Title` | `string` | `—` | Step title shown in the menu and added row. |
| `Detail` | `string?` | `null` | Secondary detail line beside or below the title. |
| `Activity` | `string?` | `null` | Shimmering activity phrase displayed while the step runs. |
| `Output` | `AiWorkflowOutput?` | `null` | Structured simulated output rendered once the step completes. |
| `Duration` | `TimeSpan?` | `null` | Simulated execution duration for this catalog entry. |
| `Error` | `string?` | `null` | Optional simulated first-attempt failure message resolved on `Retry`. |
| `Paths` | `List<AiWorkflowBranchPath>` | `[]` | Paths populated when `Kind` is `Branch`. |

### `AiWorkflowChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Added` | `0` | A step was inserted from the `Add step` menu or empty trigger picker. |
| `Removed` | `1` | A step was removed via its row remove button. |
| `Reordered` | `2` | A step was moved within its list. |

### `AiWorkflowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TestRun` | `string` | `"Test run"` | Label for the primary run button in the header. |
| `Stop` | `string` | `"Stop"` | Label for the button while a test run is active. |
| `Retry` | `string` | `"Retry"` | Label for the inline retry button on a failed step. |
| `AddStep` | `string` | `"Add step"` | Label for the button that opens the catalog menu. |
| `SearchPlaceholder` | `string` | `"Search steps…"` | Placeholder for the `Add step` menu filter input. |
| `NoMatches` | `string` | `"No matching steps"` | Message shown when the menu search filter yields no items. |
| `MenuName` | `string` | `"Add workflow step"` | Accessible name of the `Add step` command menu. |
| `ChooseTrigger` | `string` | `"Choose a trigger to start"` | Prompt heading shown in the empty state when catalog triggers exist. |
| `NoSteps` | `string` | `"No steps yet"` | Empty-state message when neither steps nor triggers are available. |
| `Remove` | `Func<string, string>` | `—` | Accessible name formatter for row remove buttons (`"Remove Create issue"`). |
| `Running` | `string` | `"Running"` | Status label for an active step. |
| `Failed` | `string` | `"Failed"` | Status label for a failed step. |
| `Skipped` | `string` | `"Skipped"` | Status label for steps on an untaken branch path. |
| `Duration` | `Func<TimeSpan, string>` | `—` | Step duration formatter (`"700ms"`, `"1.2s"`). |
| `DoneSpoken` | `Func<TimeSpan?, string>` | `—` | Spoken step completion formatter for screen readers. |
| `NotRun` | `string` | `"Not run"` | Accessible status text for idle steps that have not executed. |
| `StepName` | `Func<string, string, string, string>` | `—` | Accessible step label formatter combining title, app name, and status. |
| `Simulated` | `string` | `"Simulated"` | Header badge and announcement prefix when `RunStep` is unset. |
| `Ready` | `string` | `"Ready"` | Footer readiness status before any run starts. |
| `Passed` | `Func<TimeSpan, string>` | `—` | Footer completion formatter receiving total run duration. |

### `AiWorkflowOutput` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Summary` | `string` | `—` | Single-line plain-text output summary read in polite run announcements. |

### `AiWorkflowRunCompletedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `AiWorkflowRunStatus` | `—` | Final outcome of the run (`Passed` or `Failed`). |
| `Duration` | `TimeSpan` | `—` | Total elapsed duration of the test run. |
| `Outputs` | `IReadOnlyDictionary<string, AiWorkflowOutput>` | `—` | Outputs produced during the run keyed by step ID. |
| `FailedStepId` | `string?` | `null` | Identifier of the failed step when `Status` is `Failed`. |

### `AiWorkflowRunStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Passed` | `0` | Every step on the executed path completed without error. |
| `Failed` | `1` | Execution stopped on a failed step showing its error and `Retry`. |

### `AiWorkflowSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Simulated workflow header title when `AiWorkflow.Title` is unset. |
| `Description` | `string?` | `null` | Simulated workflow subtitle when `AiWorkflow.Description` is unset. |
| `Steps` | `IList<AiWorkflowStep>?` | `null` | Ordered simulated steps with `Output`, `EstimatedDuration`, and optional `Error`. |
| `Catalog` | `IList<AiWorkflowCatalogItem>?` | `null` | Simulated catalog entries offered in `Add step` when `Catalog` is unset. |

### `AiWorkflowStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable step identifier used for outputs, status lookups, and runner context. |
| `Kind` | `AiWorkflowStepKind` | `—` | Step role (`Trigger`, `Ai`, `Action`, or `Branch`). |
| `Title` | `string` | `—` | Step headline displayed beside the app mark. |
| `AppName` | `string` | `""` | Shorthand app name when `App` is omitted. |
| `OutputPreview` | `string?` | `null` | Shorthand plain-text output preview when `Output` is omitted. |
| `Duration` | `string?` | `null` | Explicit formatted duration override string. |
| `Status` | `AiWorkflowStepStatus` | `Idle` | Current step status (`Idle`, `Running`, `Done`, `Failed`, `Skipped`). |
| `App` | `AiWorkflowApp?` | `null` | App identity (`Mark`, `Name`, and `IsAccent`). |
| `Detail` | `string?` | `null` | Secondary detail line beside or below the title. |
| `Activity` | `string?` | `null` | Shimmering activity text shown while the step runs. |
| `Output` | `AiWorkflowOutput?` | `null` | Structured inline output rendered after completion (`Email`, `Label`, `Route`, `Message`, `Record`, or `Text`). |
| `EstimatedDuration` | `TimeSpan?` | `null` | Simulated step duration (`600 ms` when null and `Duration` is empty). |
| `Error` | `string?` | `null` | Simulated first-attempt error message cleared on `Retry`. |
| `Paths` | `List<AiWorkflowBranchPath>` | `[]` | Conditional execution paths when `Kind` is `Branch`. |

### `AiWorkflowStepKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Trigger` | `0` | Entry trigger starting the workflow (always first and non-removable). |
| `Ai` | `1` | AI model step such as classify, summarize, extract, or draft. |
| `Action` | `2` | Downstream app action such as posting a message or creating a ticket. |
| `Branch` | `3` | Conditional router selecting one `AiWorkflowBranchPath` at the end of the top-level list. |

### `AiWorkflowStepStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Step has not run yet. |
| `Running` | `1` | Step is currently executing with a spinner and shimmering activity line. |
| `Done` | `2` | Step finished successfully and renders its duration and inline output preview. |
| `Failed` | `3` | Step errored and renders its failure reason alongside `Retry`. |
| `Skipped` | `4` | Step belongs to a branch path not taken during the run. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full connector dot glide, 0.22 s spring previews, chunked text fades, and tab slides. |
| `Reduced` | `1` | Reduced motion: instant rail fills and height snaps with brief crossfades and no shimmer. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Workflow canvas](/arc/workflow-canvas): Full free-form node graph editor for complex multi-branch flows.
- [Agent plan](/arc/agent-plan): Editable step-by-step agent checklist with human approval.
- [Agent status](/arc/agent-status): Compact live status pill for a running agent.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AiWorkflow.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
