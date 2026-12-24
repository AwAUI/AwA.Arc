---
title: "Agent status"
summary: "Compact live agent activity status pill."
---

<Demo name="Live expandable agent status pill" />

## When to use

`AgentStatus` — Compact live agent activity status pill.

- Use when you need compact live agent activity status pill.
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

### All seven lifecycle states

Idle (Ready), Working (shimmer + live timer), NeedsInput (accent dot + inline Approve/Deny), Paused (frozen arc + muted tone), Done (green closed ring + check), Failed (red cross + inline Retry), and Stopped (square + total duration).

<Demo name="All seven lifecycle states" />

### Expanded panel & segmented progress

Press the pill (or mount with DefaultExpanded = true) to inspect the agent header, 3 px segmented step bar with 480 ms left-to-right fills, wrapped step list with live timings, and contextual footer actions.

<Demo name="Expanded panel & segmented progress" />

### Compact mode (< 400 px container)

Below 400 px container width, inline Approve/Deny/Retry and Open run buttons collapse to crisp 30/36 px icon-only pills and the timer yields room to the request label.

<Demo name="Compact mode (< 400 px container)" />

## Anatomy and states

Use AgentStatus as a low-chrome header or toolbar pill that stays compact while an agent works, surfaces Approve/Deny or Retry inline when blocked, and expands smoothly into a step trace panel on demand.

`AgentStatus` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Compact live expandable agent status pill and panel built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: 40 px pill with 24 px live orb (track, 86.4° arc spinning at 400°/s with OKLab pause crossfade, 440 ms closed ring draw-in for Done/Failed, spring-scaled Mark / stroked Check / stroked Cross / Stop glyphs, NeedsInput dot + single 900 ms ping), rolling activity labels with 2.4 s shimmer sweep and 24 px right-edge fade, and tabular live elapsed clock.
- Smooth spring-expanding panel (≥ 384 px wide, 20→22 px radius morph, 200 ms delayed body reveal) with agent meta header, 3 px segmented step progress bar (480 ms fill tweens), wrapped step list with active shimmer, tense-change fade, eviction fade, Smooth spring row sliding, live per-step durations, and contextual Pause / Resume / Stop / Approve / Deny / Retry / Open run buttons.
- Event-driven AgentRunSimulation with Coding & Research scenarios, Light/Dark OKLCH palette, responsive < 400 px compact mode, Escape-to-collapse, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-label`, `aria-live`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Event-driven AgentRunSimulation with Coding & Research scenarios, Light/Dark OKLCH palette, responsive < 400 px compact mode, Escape-to-collapse, and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `AgentStatus`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Actions` | `AgentStatusActions` | `All` | Flags selecting which buttons may appear (Pause, Resume, Stop, Approve, Deny, Retry, OpenRun). |
| `Activity` | `string?` | `null` | Backward-compatible activity headline string. For icon + live count support, use CurrentActivity. |
| `Agent` | `AgentStatusModel?` | `null` | Agent identity (name, optional 24×24 SVG mark, optional tint color). |
| `AgentName` | `string` | `"Agent"` | Backward-compatible agent display name. Prefer Agent for custom icon mark and tint. |
| `CurrentActivity` | `AgentStatusActivity?` | `null` | Structured current activity (label, optional 24×24 SVG icon, optional live count "8 of 12"). |
| `DefaultExpanded` | `bool` | `false` | Whether the panel starts expanded on initial mount (default false). |
| `EndedAt` | `DateTimeOffset?` | `null` | When the run ended; defaults to the instant Completed/Stopped was observed. |
| `IsExpanded` | `bool?` | `null` | Controlled expanded state; leave null to manage expansion via Expand/Collapse/Toggle. |
| `Labels` | `AgentStatusLabels` | `Default` | Complete localization table for status labels, buttons, counters, duration formats, and announcements. |
| `MaxSteps` | `int` | `5` | How many latest non-pending steps the panel lists (default 5; minimum 1). |
| `ModelName` | `string` | `"claude-sonnet"` | Backward-compatible model name property. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | One-off polite announcement notice appended to the status announcement. |
| `PanelAlignment` | `AgentStatusPanelAlignment` | `Center` | Edge from which the open panel expands (Start, Center, End). |
| `Scheduler` | `IAgentStatusScheduler?` | `null` | Optional deterministic scheduler (tests pass AgentStatusManualScheduler; live UI uses UIClock). |
| `SettleAfter` | `TimeSpan?` | `4s` | Delay after Completed/Stopped before settling back to Ready; null keeps the result on screen. |
| `Simulation` | `AgentRunSimulation?` | `null` | Optional scripted simulation (CreateCoding / CreateResearch) driving the pill when no host data is set. |
| `StartedAt` | `DateTimeOffset?` | `null` | When the run started; active timer counts from here excluding paused and failed stretches. |
| `Status` | `AgentStatusRunState?` | `null (simulated)` | Controlled run state (Idle, Running/Working, Paused, WaitingApproval/NeedsInput, Completed/Done, Failed, Stopped). |
| `Steps` | `IReadOnlyList<AgentStatusStep>?` | `null` | All steps of the run (including Pending so the segmented progress bar knows the total). |
| `OnAction` | `Action<AgentStatusActionEvent>?` | `null` | Invoked when the control's primary action is triggered. |
| `OnApprove` | `Action?` | `null` | Invoked when the approve event occurs; inspect the delegate signature for its event payload. |
| `OnDeny` | `Action?` | `null` | Invoked when the deny event occurs; inspect the delegate signature for its event payload. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Invoked after expanded changes; inspect the delegate signature for the updated value or event payload. |
| `OnOpenRun` | `Action?` | `null` | Invoked when the open run event occurs; inspect the delegate signature for its event payload. |
| `OnPause` | `Action?` | `null` | Invoked when the pause event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<AgentStatus>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnResume` | `Action?` | `null` | Invoked when the resume event occurs; inspect the delegate signature for its event payload. |
| `OnRetry` | `Action?` | `null` | Invoked when the user requests a retry. |
| `OnSettled` | `Action?` | `null` | Invoked when the settled event occurs; inspect the delegate signature for its event payload. |
| `OnStatusChanged` | `Action<AgentStatusRunState>?` | `null` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `OnStop` | `Action?` | `null` | Invoked when the stop event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AgentRunScenario` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A short id such as "coding". |
| `Agent` | `AgentStatusModel` | `—` | The agent that runs. |
| `Steps` | `IReadOnlyList<AgentRunScenarioStep>` | `—` | The steps, in order. |
| `Outcome` | `string` | `—` | The outcome shown after "Done in …" ("5 files touched"). |
| `DeniedOutcome` | `string?` | `—` | The outcome when an approval was denied; null uses Outcome. |
| `StoppedStepLabel` | `string` | `—` | The label the running step takes when the run is stopped. |
| `ApprovedNotice` | `string` | `—` | Announced after an approval. |
| `DeniedNotice` | `string` | `—` | Announced after a denial. |
| `PausedNotice` | `string` | `—` | Announced after a pause. |
| `ResumedNotice` | `string` | `—` | Announced after a resume. |
| `RetryNotice` | `string` | `—` | Announced after a retry. |
| `StoppedNotice` | `string` | `—` | Announced after a stop. |
| `OpenRunNotice` | `string` | `—` | Announced after Open run. |

### `AgentRunScenarioStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A short id such as "coding". |
| `ActiveLabel` | `string` | `—` | The label while it runs, in the present tense ("Scanning 9 modules"); the count follows it. |
| `DoneLabel` | `string` | `—` | The label once done, in the past tense ("Scanned 9 modules"). |
| `Icon` | `SvgDocument?` | `—` | Optional 24×24 stroked SVG icon drawn at 16px before the label. |
| `Duration` | `TimeSpan` | `—` | How long a finished step took; shown with one decimal ("1.9s"). |
| `ProgressTotal` | `int?` | `—` | A count shown as "k of total" that starts at 1 and ticks up every ProgressInterval; null for none. |
| `ProgressInterval` | `TimeSpan` | `—` | The time between two ticks of the count. |
| `Request` | `string?` | `—` | The pill's request when the step waits for an approval before it runs; null for no gate. |
| `WaitingLabel` | `string?` | `—` | The step's label while it waits for the approval. |
| `SkippedLabel` | `string?` | `—` | The step's label when the approval was denied. |
| `FailAtProgress` | `int?` | `—` | The count at which the first attempt fails; null for a step that never fails. |
| `Failure` | `string?` | `—` | The pill's label after the failure ("Fetch failed · 2 pages did not load"). |
| `FailedLabel` | `string?` | `—` | The step's label after the failure ("2 pages did not load"). |
| `RetryDuration` | `TimeSpan` | `—` | How long the retried attempt runs. |

### `AgentRunSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenario` | `AgentRunScenario` | `—` | The run to play. Setting another scenario restarts with StartDelay of Ready (once started); setting the same instance does nothing; null resets to an empty scenario that stays Ready. |
| `StartDelay` | `TimeSpan` | `—` | Ready time before a run starts (0.9 seconds), on Start and after a scenario change. |
| `ReplayDelay` | `TimeSpan` | `—` | Ready time before the run starts again after Replay (0.5 seconds). |
| `Scheduler` | `IAgentStatusScheduler` | `—` | Structured data supplied by the consuming application. |
| `Agent` | `AgentStatusModel` | `—` | Structured data supplied by the consuming application. |
| `Status` | `AgentStatusRunState` | `—` | The run's state now. |
| `Activity` | `AgentStatusActivity?` | `—` | What the agent does now (request, outcome, or failure in those states); null while Ready or stopped. |
| `Steps` | `IReadOnlyList<AgentStatusStep>` | `—` | Collection data supplied by the consuming application. |
| `StartedAt` | `DateTimeOffset?` | `—` | When the current run started working; null while Ready. |
| `EndedAt` | `DateTimeOffset?` | `—` | When the current run ended (done or stopped); null while it goes on. |
| `Notice` | `string?` | `—` | The latest action's message for screen readers, or null. |
| `IsStarted` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `AgentStatusActionEvent` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `AgentStatusActions` | `—` | Structured data supplied by the consuming application. |
| `State` | `AgentStatusRunState` | `—` | Structured data supplied by the consuming application. |

### `AgentStatusActions` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No action buttons. |
| `Pause` | `1` | Pause in the panel while working. |
| `Resume` | `2` | Resume in the panel while paused. |
| `Stop` | `4` | Stop in the panel while working or paused. |
| `Approve` | `8` | Approve, inline and in the panel, while input is needed. |
| `Deny` | `16` | Deny, inline and in the panel, while input is needed. |
| `Retry` | `32` | Retry, inline and in the panel, after a failure. |
| `OpenRun` | `64` | Open run in the panel, for a full log or trace view. |
| `All` | `127` | Every action. |

### `AgentStatusActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Optional 24×24 stroked SVG icon drawn at 16px before the label. |
| `ProgressValue` | `int?` | `—` | Structured data supplied by the consuming application. |
| `ProgressTotal` | `int?` | `—` | A count shown as "k of total" that starts at 1 and ticks up every ProgressInterval; null for none. |
| `HasProgress` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `AgentStatusLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultAgentName` | `string` | `—` | The agent's name when neither Agent nor AgentName is set. |
| `Ready` | `string` | `—` | The idle label, and the label once a finished run has settled. |
| `Paused` | `string` | `—` | The label while paused. |
| `Working` | `string` | `—` | The label while working when no activity is given. |
| `NeedsInput` | `string` | `—` | The label while input is needed when no request is given. |
| `Failed` | `string` | `—` | The label after a failure when no failure is given. |
| `DoneIn` | `Func<string, string, string>` | `—` | The done label: the formatted total and the outcome (null when none), "Done in 2m 23s · 5 files touched". |
| `DoneInSpoken` | `Func<string, string, string>` | `—` | The done announcement after the agent's name: "done in 14 seconds, 5 files touched". |
| `StoppedAfter` | `Func<string, string>` | `—` | The stopped label: "Stopped after 7s". |
| `StoppedAfterSpoken` | `Func<string, string>` | `—` | The stopped announcement after the agent's name: "stopped after 7 seconds". |
| `Count` | `Func<int, int, string>` | `—` | An activity's count: "8 of 12". |
| `StepOf` | `Func<int, int, string>` | `—` | The panel's step counter while the run is live: "Step 3 of 6". |
| `StepsFinished` | `Func<int, int, string>` | `—` | The panel's step counter once the run ended: "6 of 6 steps". |
| `ProgressValueText` | `Func<int, int, string>` | `—` | The progress bar's value text: "4 of 6 steps finished". |
| `RunProgress` | `string` | `—` | The progress bar's accessible name. |
| `RunDetails` | `Func<string, string>` | `—` | The panel's accessible name: "Research agent run details". |
| `EmptyPanel` | `Func<string, string>` | `—` | The panel's text before a run has any step. |
| `PillName` | `Func<string, string, string, string>` | `—` | The pill's accessible name: "Coding agent: Checking specs 8 of 12, 0:09 elapsed". |
| `Announcement` | `Func<string, string, string, string>` | `—` | A polite announcement: "Coding agent: Paused. The run holds where it is.". |
| `Pause` | `string` | `—` | The Pause button. |

### `AgentStatusModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `AgentStatusPanelAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | The panel's left edge stays on the pill's left edge. |
| `Center` | `1` | The panel grows evenly to both sides of the pill's center. |
| `End` | `2` | The panel's right edge stays on the pill's right edge. |

### `AgentStatusRunState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Nothing runs: the pill reads "Ready" and shows only the agent's mark. |
| `Running` | `1` | The agent works: the ring spins, the activity shimmers and the timer counts. |
| `Working` | `1` | Alias for Running matching official `AwA.Arc.AgentStatusRunState.Working`. |
| `Paused` | `2` | The run is paused: the ring and the timer freeze and the label reads "Paused". |
| `WaitingApproval` | `3` | The agent waits for a person: an accent dot, the request as the label, and Approve and Deny. |
| `NeedsInput` | `3` | Alias for WaitingApproval matching official `AwA.Arc.AgentStatusRunState.NeedsInput`. |
| `Completed` | `4` | The run finished: the ring closes around a check and the label reads "Done in …". |
| `Done` | `4` | Alias for Completed matching official `AwA.Arc.AgentStatusRunState.Done`. |
| `Failed` | `5` | The run failed: the ring closes around a cross, the label is the failure, and Retry shows. |
| `Stopped` | `6` | The run was stopped: a small square and "Stopped after …". |

### `AgentStatusStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A short id such as "coding". |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `State` | `AgentStatusStepState` | `—` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Optional 24×24 stroked SVG icon drawn at 16px before the label. |
| `StartedAt` | `DateTimeOffset?` | `—` | When an active or waiting step started; its time counts in whole seconds from here, leaving out paused/failed time. |
| `Duration` | `TimeSpan?` | `—` | How long a finished step took; shown with one decimal ("1.9s"). |

### `AgentStatusStepState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | Not started; counts in the progress bar but is not listed. |
| `Active` | `1` | Running now; its label shimmers and its time counts in whole seconds. |
| `Done` | `2` | Alias for Completed matching official `AwA.Arc.AgentStatusRunState.Done`. |
| `Waiting` | `3` | Waiting for a person (an approval); its icon takes the accent color and its time counts. |
| `Failed` | `4` | The run failed: the ring closes around a cross, the label is the failure, and Retry shows. |
| `Skipped` | `5` | Skipped or cancelled; listed in the muted color without a duration. |

## Related

- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentStatus.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
