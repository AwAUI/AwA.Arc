---
title: "Agent status"
summary: "A live expandable agent status pill with a spinning 24 px progress orb, rolling shimmering activity labels, inline Approve/Deny and Retry actions, and an overlay panel with segmented step progress."
---

<Demo name="Live expandable agent status pill" />

## When to use

`AgentStatus` is the most compact, low-chrome way to answer "is the agent still working, and what is it doing right now?". Resting neatly inside a header, title bar, or composer toolbar, the 40 px pill pairs the agent's mark inside a spinning ring with the current activity, optional live count (`"8 of 12"`), and a tabular elapsed timer. Pressing the pill opens a floating panel in place with the latest steps, a 3 px segmented progress bar, and contextual `Pause`, `Resume`, `Stop`, `Approve`, `Deny`, `Retry`, and `Open run` actions—without shifting any layout underneath.

- **Header or toolbar live indicators**: Show active agent work and elapsed duration at a glance without filling the screen with logs.
- **Inline approval gates**: When an agent pauses for a deploy, command, or external send, `NeedsInput` (`WaitingApproval`) surfaces `Deny` and `Approve` buttons directly inside the pill.
- **Failure recovery in place**: `Failed` closes the orb ring around a danger cross, announces the failure reason, and presents an inline `Retry` button.
- **Multiple concurrent agents**: Place independent pills in separate header slots; idle pills consume zero animation frames.

## When not to use

- **Full transcript of tool calls and outputs**: Use [Tool call](/arc/tool-call) rows inside [Chat thread](/arc/chat-thread) when users inspect full arguments and results; `AgentStatus` only lists the latest `MaxSteps` (default 5) steps.
- **User-editable pre-run plans**: Use [Agent plan](/arc/agent-plan) when users rename, reorder, and approve steps before execution starts.
- **Multi-agent Gantt timelines**: Use [Agent timeline](/arc/agent-timeline) to compare parallel subagents and handoffs along a shared time axis.
- **Simple shimmering loading text**: Use [Text shimmer](/arc/text-shimmer) when you only need a single animated phrase without a timer or action buttons.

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

In `.awaui` markup, mount `<AgentStatus>` with its state, actions mask, and panel alignment:

```xml
@using AwA.Arc.Special.Ai

<AgentStatus
    AgentName="Coding agent"
    ModelName="claude-sonnet"
    Status="AgentStatusRunState.Working"
    Actions="AgentStatusActions.All"
    PanelAlignment="AgentStatusPanelAlignment.Center" />
```

In C#, drive `Status`, `CurrentActivity`, `Steps`, and `StartedAt` from your agent orchestrator and handle the action callbacks (`OnApprove`, `OnDeny`, `OnPause`, `OnResume`, `OnStop`, `OnRetry`, `OnOpenRun`):

```csharp
var status = new AgentStatus
{
    Agent = new AgentStatusModel("Coding agent", ArcIcons.Sparkles),
    Status = AgentStatusRunState.Working,
    CurrentActivity = new AgentStatusActivity("Checking specs", ArcIcons.Search, ProgressValue: 8, ProgressTotal: 12),
    StartedAt = run.StartedAt,
    Steps =
    [
        new AgentStatusStep("scan", "Scanned 9 modules", AgentStatusStepState.Done, Icon: ArcIcons.Search)
        {
            Duration = TimeSpan.FromMilliseconds(1917),
        },
        new AgentStatusStep("check", "Checking specs", AgentStatusStepState.Active, Icon: ArcIcons.Search)
        {
            StartedAt = DateTimeOffset.UtcNow,
        },
    ],
    OnPause = () => agent.Pause(run.Id),
    OnApprove = () => agent.Approve(run.Id),
    OnRetry = () => agent.Retry(run.Id),
};
```

When `Status`, `CurrentActivity`, `Steps`, and `StartedAt` are unset, pass an `AgentRunSimulation` (such as `AgentRunSimulation.CreateCoding()` or `CreateResearch()`) to play a scripted run automatically on mount.

### Anatomy

1. **24 px live orb**: Renders the agent's 12 px mark centered inside a 1.5 px ring—no ring when `Idle`/`Stopped`, a spinning 86.4° arc when `Working`, a pulsing Accent dot when `NeedsInput`, and a closed success check or danger cross when `Done`/`Failed`.
2. **Rolling activity label**: A 16 px icon and single-line 14 px label with a 2.4 s shimmer sweep while working; new activities roll in from 12 px below, digit counts (`"8 of 12"`) update in place, and overflowing text fades softly across the right 24 px.
3. **Tabular elapsed timer**: Displays active run time (`"2:20"`), automatically excluding paused and failed stretches.
4. **Inline action pills**: `Deny`/`Approve` during `NeedsInput` and `Retry` during `Failed`, staying 30 px tall inside the pill.
5. **Floating overlay panel**: Opens smoothly from the pill (`PanelAlignment`: `Start`, `Center`, `End`, at least 384 px wide), displaying the agent header (`"Step 3 of 6"`), a 3 px segmented step progress bar, the latest `MaxSteps` wrapped steps, and footer controls (`Pause`/`Resume`, `Stop`, `Approve`/`Deny`, `Retry`, `Open run`).

### All seven lifecycle states

<Demo name="All seven lifecycle states" />

Every lifecycle state pairs distinct ring geometry and glyphs with explicit text labels so status never relies on color alone:

| State | Orb & glyph | Pill label | Timer | Available actions |
| --- | --- | --- | --- | --- |
| `Idle` | Mark only, no ring | `"Ready"` in secondary ink | Hidden | `OpenRun` in panel |
| `Working` (`Running`) | Track with 86.4° arc spinning at 400°/s | Shimmering activity label + icon | Active | `Pause`, `Stop`, `OpenRun` in panel |
| `NeedsInput` (`WaitingApproval`) | Accent dot with 900 ms ping | Request text in primary ink | Active | `Deny`, `Approve` inline & in panel |
| `Paused` | Frozen muted arc, dimmed mark | `"Paused"` with pause icon | Frozen | `Resume`, `Stop`, `OpenRun` in panel |
| `Done` (`Completed`) | Closed success ring + drawn check | `"Done in … · {Outcome}"` | Hidden | `OpenRun` in panel |
| `Failed` | Closed danger ring + drawn cross | Failure message | Hidden | `Retry` inline & in panel |
| `Stopped` | No ring, small square glyph | `"Stopped after …"` | Hidden | `OpenRun` in panel |

Finished runs (`Done` or `Stopped`) automatically settle back to `"Ready"` after `SettleAfter` (default 4 s; set `null` to keep the outcome visible) and invoke `OnSettled`.

### Expanded panel & segmented progress

<Demo name="Expanded panel & segmented progress" />

Click the pill, set `DefaultExpanded = true`, bind `IsExpanded`, or call `Expand()`, `Collapse()`, or `Toggle()` to open the floating panel. Each step in `Steps`—including `Pending` steps—maps to a 3 px segment in the progress bar whose fill tweens left-to-right over 480 ms, while the list slides up smoothly to show the latest `MaxSteps` active, waiting, failed, done, or skipped rows.

Use `Actions` (`AgentStatusActions` flags) to advertise only the buttons your host handles (for example `AgentStatusActions.Approve | AgentStatusActions.Deny | AgentStatusActions.OpenRun`).

### Compact mode (< 400 px container)

<Demo name="Compact mode (< 400 px container)" />

Below 400 px container width, inline `Approve`, `Deny`, and `Retry` buttons collapse into crisp 30 px icon-only pills with accessible labels, the elapsed timer yields horizontal room to the request label, and `Open run` in the panel becomes a 36 px icon button—all without DOM rebuilds.

### Composition and shell properties

`AgentStatus` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Orb & ring physics**: While working, an 86.4° arc rotates at 400°/s and freezes seamlessly on `Paused`; `NeedsInput` pops an Accent dot with a single 900 ms ping; `Done` and `Failed` draw a closed ring over 440 ms followed by a stroked check or cross.
- **Rolling labels & spring panel**: New activity labels roll in over 180 ms while old labels exit upward in 140 ms; the floating panel expands width and height from the pill footprint on a bounce-free spring with a 20→22 px radius morph and 200 ms delayed body reveal.
- **Segmented progress & step rows**: Progress bar segments fill over 480 ms and newly surfaced step rows fade in and slide up on a spring.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, and accepts an optional `IAgentStatusScheduler` (such as `AgentStatusManualScheduler`) for deterministic unit tests alongside `UIClock`.

## Accessibility and keyboard

- **Expanded button & progressbar semantics**: The pill acts as an expandable trigger (`aria-expanded`), the open panel exposes a named details region and `aria-valuemin`/`aria-valuemax`/`aria-valuenow`/`aria-valuetext` progress bar, and narrow icon-only buttons retain full `aria-label` descriptions.
- **Polite live announcements**: Activity transitions, final outcomes, and `Notice` messages announce politely via `aria-live="polite"` without speaking high-frequency timer or count ticks.
- **Focus preservation**: Footer buttons that change role (e.g., `Pause` → `Resume`, `Approve` → `Pause`) keep focus in place, and closing the panel returns focus to the pill.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the status pill, inline action buttons (`Deny`, `Approve`, `Retry`), and open panel footer actions. |
| `Enter` / `Space` | Expands/collapses the status panel when the pill is focused, or activates the focused action button. |
| `Escape` | Collapses the open status panel from anywhere inside it and returns focus to the pill. |

## API reference

Public properties and callbacks on `AgentStatus`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Actions` | `AgentStatusActions` | `All` | Bitmask selecting which action buttons may render (`Pause`, `Resume`, `Stop`, `Approve`, `Deny`, `Retry`, `OpenRun`). |
| `Activity` | `string?` | `null` | Shorthand activity headline string; use `CurrentActivity` for icon and live count support. |
| `Agent` | `AgentStatusModel?` | `null` | Agent identity (`Name`, optional 24×24 SVG `Mark`, optional `MarkColor`). |
| `AgentName` | `string` | `"Agent"` | Shorthand agent display name; prefer `Agent` for custom marks and tints. |
| `CurrentActivity` | `AgentStatusActivity?` | `null` | Structured current activity (`Label`, optional 24×24 icon, optional `ProgressValue`/`ProgressTotal`). |
| `DefaultExpanded` | `bool` | `false` | Whether the details panel mounts expanded initially. |
| `EndedAt` | `DateTimeOffset?` | `null` | Run completion timestamp; defaults to when `Completed` or `Stopped` was observed. |
| `IsExpanded` | `bool?` | `null` | Controlled expanded state; leave `null` to manage via `Expand()`, `Collapse()`, and `Toggle()`. |
| `Labels` | `AgentStatusLabels` | `Default` | Localization table for status strings, button labels, counters, and announcements. |
| `MaxSteps` | `int` | `5` | Maximum number of latest non-pending steps displayed in the panel (minimum 1). |
| `ModelName` | `string` | `"claude-sonnet"` | Model name displayed in the panel header metadata. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `Notice` | `string?` | `null` | One-off polite announcement appended to the status live region. |
| `PanelAlignment` | `AgentStatusPanelAlignment` | `Center` | Horizontal anchor edge for the expanded panel (`Start`, `Center`, `End`). |
| `Scheduler` | `IAgentStatusScheduler?` | `null` | Optional scheduler for deterministic tests (`AgentStatusManualScheduler`); live UI uses `UIClock`. |
| `SettleAfter` | `TimeSpan?` | `4 s` | Delay after `Done`/`Stopped` before settling back to `Ready`; `null` keeps the outcome visible. |
| `Simulation` | `AgentRunSimulation?` | `null` | Scripted simulation (`CreateCoding`, `CreateResearch`) driving the pill when host data is unset. |
| `StartedAt` | `DateTimeOffset?` | `null` | Run start timestamp used by the live timer (automatically excludes paused and failed intervals). |
| `Status` | `AgentStatusRunState?` | `null` | Controlled lifecycle state (`Idle`, `Working`, `Paused`, `NeedsInput`, `Done`, `Failed`, `Stopped`). |
| `Steps` | `IReadOnlyList<AgentStatusStep>?` | `null` | Full ordered list of steps (including `Pending` so the segmented progress bar knows total count). |
| `OnAction` | `Action<AgentStatusActionEvent>?` | `null` | Unified callback raised whenever any action button is activated. |
| `OnApprove` | `Action?` | `null` | Invoked when `Approve` is pressed. |
| `OnDeny` | `Action?` | `null` | Invoked when `Deny` is pressed. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Invoked when the panel expands or collapses. |
| `OnOpenRun` | `Action?` | `null` | Invoked when `Open run` is pressed. |
| `OnPause` | `Action?` | `null` | Invoked when `Pause` is pressed. |
| `OnReady` | `Action<AgentStatus>?` | `null` | Invoked once on mount with the mounted `AgentStatus` instance. |
| `OnResume` | `Action?` | `null` | Invoked when `Resume` is pressed. |
| `OnRetry` | `Action?` | `null` | Invoked when `Retry` is pressed. |
| `OnSettled` | `Action?` | `null` | Invoked when a finished run settles back to `Idle` after `SettleAfter`. |
| `OnStatusChanged` | `Action<AgentStatusRunState>?` | `null` | Invoked when the effective run state transitions. |
| `OnStop` | `Action?` | `null` | Invoked when `Stop` is pressed. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AgentRunScenario` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Short scenario identifier (e.g., `"coding"`). |
| `Agent` | `AgentStatusModel` | `—` | Simulated agent identity shown on the pill and panel. |
| `Steps` | `IReadOnlyList<AgentRunScenarioStep>` | `—` | Ordered scenario steps with active/done labels, durations, gates, and failures. |
| `Outcome` | `string` | `—` | Outcome summary appended after `"Done in …"` (e.g., `"5 files touched"`). |
| `DeniedOutcome` | `string?` | `null` | Outcome summary used when an approval gate is denied; `null` uses `Outcome`. |
| `StoppedStepLabel` | `string` | `—` | Label assigned to the interrupted step when stopped. |
| `ApprovedNotice` | `string` | `—` | Polite announcement spoken after approval. |
| `DeniedNotice` | `string` | `—` | Polite announcement spoken after denial. |
| `PausedNotice` | `string` | `—` | Polite announcement spoken after pausing. |
| `ResumedNotice` | `string` | `—` | Polite announcement spoken after resuming. |
| `RetryNotice` | `string` | `—` | Polite announcement spoken after retrying. |
| `StoppedNotice` | `string` | `—` | Polite announcement spoken after stopping. |
| `OpenRunNotice` | `string` | `—` | Polite announcement spoken after clicking `Open run`. |

### `AgentRunScenarioStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable scenario step identifier. |
| `ActiveLabel` | `string` | `—` | Present-tense label shown while running (e.g., `"Scanning 9 modules"`). |
| `DoneLabel` | `string` | `—` | Past-tense label shown once completed (e.g., `"Scanned 9 modules"`). |
| `Icon` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG icon rendered at 16 px before the label. |
| `Duration` | `TimeSpan` | `—` | Simulated step duration formatted with one decimal (`"1.9s"`). |
| `ProgressTotal` | `int?` | `null` | Optional total count for live `"k of total"` updates while running. |
| `ProgressInterval` | `TimeSpan` | `—` | Interval between simulated progress count ticks. |
| `Request` | `string?` | `null` | Pill request text when this step pauses for approval; `null` skips gating. |
| `WaitingLabel` | `string?` | `null` | Step label displayed while waiting for approval. |
| `SkippedLabel` | `string?` | `null` | Step label displayed if the approval gate is denied. |
| `FailAtProgress` | `int?` | `null` | Optional count at which the first attempt fails to demonstrate `Retry`. |
| `Failure` | `string?` | `null` | Pill failure headline shown when the attempt fails. |
| `FailedLabel` | `string?` | `null` | Step label shown after the failure. |
| `RetryDuration` | `TimeSpan` | `—` | Simulated duration of the retried attempt. |

### `AgentRunSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenario` | `AgentRunScenario` | `—` | Scenario to play; assigning a different scenario restarts from `Ready` after `StartDelay`. |
| `StartDelay` | `TimeSpan` | `0.9 s` | Initial `Ready` delay before starting playback or after switching scenarios. |
| `ReplayDelay` | `TimeSpan` | `0.5 s` | `Ready` delay before restarting after `Replay()`. |
| `Scheduler` | `IAgentStatusScheduler` | `—` | Timer scheduler driving simulated step progression. |
| `Agent` | `AgentStatusModel` | `—` | Effective simulated agent identity. |
| `Status` | `AgentStatusRunState` | `Idle` | Current simulated run state. |
| `Activity` | `AgentStatusActivity?` | `null` | Current simulated activity, request, outcome, or failure. |
| `Steps` | `IReadOnlyList<AgentStatusStep>` | `[]` | Current snapshot of simulated steps. |
| `StartedAt` | `DateTimeOffset?` | `null` | Timestamp when the current simulated run started working. |
| `EndedAt` | `DateTimeOffset?` | `null` | Timestamp when the simulated run ended (`Done` or `Stopped`). |
| `Notice` | `string?` | `null` | Latest action notice emitted for polite announcements. |
| `IsStarted` | `bool` | `false` | Whether the simulation has been started. |

### `AgentStatusActionEvent` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `AgentStatusActions` | `—` | Specific button action triggered by the user. |
| `State` | `AgentStatusRunState` | `—` | Run state active when the action was triggered. |

### `AgentStatusActions` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Hides all action buttons. |
| `Pause` | `1` | Shows `Pause` in the panel while working. |
| `Resume` | `2` | Shows `Resume` in the panel while paused. |
| `Stop` | `4` | Shows `Stop` in the panel while working or paused. |
| `Approve` | `8` | Shows `Approve` inline and in the panel while input is needed. |
| `Deny` | `16` | Shows `Deny` inline and in the panel while input is needed. |
| `Retry` | `32` | Shows `Retry` inline and in the panel after a failure. |
| `OpenRun` | `64` | Shows `Open run` in the panel footer across all states. |
| `All` | `127` | Enables every action button. |

### `AgentStatusActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Present-tense activity text displayed in the pill. |
| `Icon` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG icon rendered at 16 px before the label. |
| `ProgressValue` | `int?` | `null` | Current progress numerator rendered in place without rolling the label. |
| `ProgressTotal` | `int?` | `null` | Optional total denominator for `"k of total"` progress text. |
| `HasProgress` | `bool` | `computed` | True when both `ProgressValue` and `ProgressTotal` are present. |

### `AgentStatusLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultAgentName` | `string` | `"Agent"` | Fallback agent name when neither `Agent` nor `AgentName` is set. |
| `Ready` | `string` | `"Ready"` | Idle label and settled label after completion. |
| `Paused` | `string` | `"Paused"` | Pill label while paused. |
| `Working` | `string` | `"Working"` | Fallback working label when no `CurrentActivity` is provided. |
| `NeedsInput` | `string` | `"Needs approval"` | Fallback label when `NeedsInput` has no activity text. |
| `Failed` | `string` | `"Failed"` | Fallback label when `Failed` has no failure message. |
| `DoneIn` | `Func<string, string, string>` | `—` | Done headline formatter (`"Done in 2m 23s · 5 files touched"`). |
| `DoneInSpoken` | `Func<string, string, string>` | `—` | Spoken completion announcement formatter. |
| `StoppedAfter` | `Func<string, string>` | `—` | Stopped headline formatter (`"Stopped after 7s"`). |
| `StoppedAfterSpoken` | `Func<string, string>` | `—` | Spoken stop announcement formatter. |
| `Count` | `Func<int, int, string>` | `—` | Activity counter formatter (`"8 of 12"`). |
| `StepOf` | `Func<int, int, string>` | `—` | Panel live step counter formatter (`"Step 3 of 6"`). |
| `StepsFinished` | `Func<int, int, string>` | `—` | Panel finished step counter formatter (`"6 of 6 steps"`). |
| `ProgressValueText` | `Func<int, int, string>` | `—` | Progress bar `aria-valuetext` formatter (`"4 of 6 steps finished"`). |
| `RunProgress` | `string` | `"Run progress"` | Accessible name of the segmented progress bar. |
| `RunDetails` | `Func<string, string>` | `—` | Panel accessible name formatter (`"Research agent run details"`). |
| `EmptyPanel` | `Func<string, string>` | `—` | Panel placeholder formatter before any steps exist. |
| `PillName` | `Func<string, string, string, string>` | `—` | Pill accessible name formatter combining agent, activity, and elapsed time. |
| `Announcement` | `Func<string, string, string, string>` | `—` | Polite live-region announcement formatter. |
| `Pause` | `string` | `"Pause"` | Label for the Pause button. |

### `AgentStatusModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name of the agent shown in the panel and announcements. |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG mark rendered inside the 24 px orb. |
| `MarkColor` | `Color?` | `null` | Optional custom tint color applied to the orb and mark. |

### `AgentStatusPanelAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Aligns the expanded panel's left edge with the pill's left edge. |
| `Center` | `1` | Expands the panel symmetrically around the pill's horizontal center. |
| `End` | `2` | Aligns the expanded panel's right edge with the pill's right edge. |

### `AgentStatusRunState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | No run active; pill shows the agent's mark and `"Ready"`. |
| `Running` | `1` | Agent is actively working; orb ring spins, label shimmers, and timer counts. |
| `Working` | `1` | Alias for `Running`. |
| `Paused` | `2` | Run is paused; ring and timer freeze with `"Paused"`. |
| `WaitingApproval` | `3` | Agent awaits user decision with an Accent dot and inline `Approve`/`Deny`. |
| `NeedsInput` | `3` | Alias for `WaitingApproval`. |
| `Completed` | `4` | Run finished successfully; closed success ring with drawn check and `"Done in …"`. |
| `Done` | `4` | Alias for `Completed`. |
| `Failed` | `5` | Run failed; closed danger ring with cross, error message, and `Retry`. |
| `Stopped` | `6` | Run stopped early; square glyph and `"Stopped after …"`. |

### `AgentStatusStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable step identifier preserved across state updates. |
| `Label` | `string` | `—` | Step description (present tense while active, past tense once done). |
| `State` | `AgentStatusStepState` | `—` | Current execution state of the step. |
| `Detail` | `string?` | `null` | Optional secondary detail string associated with the step. |
| `Icon` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG icon drawn at 16 px before the label. |
| `StartedAt` | `DateTimeOffset?` | `null` | Start timestamp used to tick whole-second active step elapsed times. |
| `Duration` | `TimeSpan?` | `null` | Final step duration formatted with one decimal (`"1.9s"`). |

### `AgentStatusStepState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | Not yet started; counted in the segmented progress bar but hidden from the list. |
| `Active` | `1` | Currently running; label shimmers and elapsed seconds tick live. |
| `Done` | `2` | Finished successfully; shows `Duration` when available. |
| `Waiting` | `3` | Waiting on human approval; icon adopts the Accent color. |
| `Failed` | `4` | Step failed; displays danger icon without a duration. |
| `Skipped` | `5` | Skipped or denied; rendered in muted ink without a duration. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spinning orb, rolling activity transitions, spring panel expansion, and shimmers. |
| `Reduced` | `1` | Reduced motion: stationary ring/check poses with brief in-place fades. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent plan](/arc/agent-plan): Step-by-step editable and executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological multi-agent trace with latency, tokens, and handoffs.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt, and history usage.
- [Text shimmer](/arc/text-shimmer): Lightweight shimmering status label without timer or action controls.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentStatus.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
