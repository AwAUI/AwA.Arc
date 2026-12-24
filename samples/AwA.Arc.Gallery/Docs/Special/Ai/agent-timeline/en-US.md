---
title: "Agent timeline"
summary: "Chronological trace of agent steps, latency and tokens."
---

<Demo name="Multi-agent incident investigation" />

## When to use

`AgentTimeline` — Chronological trace of agent steps, latency and tokens.

- Use when you need chronological trace of agent steps, latency and tokens.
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

### Live streaming mode with AgentTimelineLiveDriver

Follows an active orchestration in real time: open spans grow smoothly to the live clock, the axis expands in calm stepped increments (5s -> 8s -> 12s -> ...), playback controls hide while live, and the timeline settles into its parallel speedup summary once complete.

<Demo name="Live streaming mode with AgentTimelineLiveDriver" />

### Pinned handoff path & failure inspection

Clicking a span pins it and smoothly dims every span off its handoff path to 28% (connectors to 16%), keeping the floating inspector card visible with failure notes, tool marks, duration, and token totals.

<Demo name="Pinned handoff path & failure inspection" />

### Narrow responsive container (< 520 px)

Below 520 px the label column collapses from 176 px to 132 px (hiding model lines while keeping them in the inspector card) and the plot preserves its 300 px minimum width with horizontal scrolling.

<Demo name="Narrow responsive container (< 520 px)" />

## Anatomy and states

Synchronized multi-agent Gantt execution timeline with elbow handoffs, sweeping playhead, interactive scrubber, floating span inspector card, live streaming mode, and 0 per-frame DOM rebuilds.

`AgentTimeline` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Retained floating 280 px span inspector card (AgentTimelineCardEngine) with spring glide, handoff/failure/retry notes, and click/Enter pin-to-highlight handoff path dimming.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Sweeping playhead with interactive drag-to-scrub axis knob, Play/Pause/Replay, Restart, configurable playback speed (`1x`/`2x`/`4x`), and keyboard navigation across both spans and scrubber.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Live streaming mode (IsLive + AgentTimelineLiveDriver) with calm live axis growth steps, Light/Dark OKLCH palette, responsive narrow layout (<520 px), and Full/Reduced/Off compliance.

## API reference

Public properties and callbacks on `AgentTimeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Replays from zero on mount under Full motion. Reduced/Off motion opens finished. |
| `ContainerWidthOverride` | `double?` | `null` | Optional width override in px to preview wide vs narrow (< 520 px) layout. |
| `IsLive` | `bool` | `false` | Follows an in-progress run with growing open spans, stepped live axis, and hidden controls. |
| `IsPaused` | `bool` | `false` | Freezes the animation loop when true (stops timers completely). |
| `IsPlaying` | `bool` | `false` | True while actively replaying; set to play or pause imperatively. |
| `Labels` | `AgentTimelineLabels` | `Default` | Localization strings and formatters for status words, summary, card notes, and accessibility. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional Full/Reduced/Off motion override. |
| `PinnedSpan` | `AgentTimelineSpan?` | `null` | Pinned span whose handoff path stays highlighted while off-path spans dim to 28%. |
| `Run` | `AgentTimelineRun?` | `CreateIncidentRun()` | Orchestrated run (agents, spans, handoffs, duration, StartedAt). Set null explicitly for empty state. |
| `Speed` | `double` | `1.0` | Playback speed multiplier (clamped to (0, 16]). |
| `Title` | `string?` | `null` | Optional heading; falls back to Run.Title then Labels.DefaultTitle. |
| `Agents` | `IReadOnlyList<AgentTimelineAgent>?` | `null` | Overrides Run.Agents (each agent renders a 44 px row with dot, name, model mark & name). |
| `Handoffs` | `IReadOnlyList<AgentTimelineHandoff>?` | `null` | Overrides Run.Handoffs (supports both AwA.Arc agent-ID and legacy span-ID handoffs). |
| `Spans` | `IReadOnlyList<AgentTimelineSpan>?` | `null` | Overrides Run.Spans (Thinking, Tool, Waiting; open spans have End = double.NaN). |
| `Speeds` | `IReadOnlyList<double>?` | `[1, 2, 4]` | Speed presets shown in the footer segmented control (hides when <= 1 option). |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Optional custom UTC wall clock (used in live mode & deterministic tests). |
| `OnCompleted` | `Action?` | `null` | Callback raised when playback finishes or live mode stops. |
| `OnPlaybackChanged` | `Action<AgentTimelinePlaybackEvent>?` | `null` | Callback raised on Play, Pause, Restart, Seek, or Speed change. |
| `OnReady` | `Action<AgentTimeline>?` | `null` | Invoked once on mount with this component instance (for imperative control & tests). |
| `OnSpanSelected` | `Action<AgentTimelineSpan>?` | `null` | Callback raised when a span is pinned or unpinned. |
| `Class` | `string?` | `null` | Additional CSS classes for the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualTitle` | `string` | `not extracted` | Read-only actual title state exposed by the component. |
| `CurrentTime` | `double` | `not extracted` | Read-only current time state exposed by the component. |
| `Duration` | `double` | `not extracted` | Read-only duration state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `Phase` | `AgentTimelinePhase` | `not extracted` | Read-only phase state exposed by the component. |
| `Summary` | `AgentTimelineSummary` | `not extracted` | Read-only summary state exposed by the component. |

## Supporting types

### `AgentTimelineAgent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Model` | `string` | `—` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Role` | `string?` | `—` | What the agent is for, in a few words; read by screen readers with the row's spans. Optional. |
| `Price` | `double?` | `—` | A blended price in US dollars per million tokens, used for cost calculation; null leaves its tokens out of cost. |
| `ModelMark` | `SvgDocument?` | `—` | Optional 24x24 stroked SVG mark shown next to Model; defaults to Sparkles. |
| `ModelMarkColor` | `Color?` | `—` | Optional tint color for ModelMark; defaults to theme secondary ink. |

### `AgentTimelineHandoff` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FromSpanId` | `string` | `—` | Text data supplied by the consuming application. |
| `ToSpanId` | `string` | `—` | Text data supplied by the consuming application. |
| `At` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `From` | `string` | `—` | Text data supplied by the consuming application. |
| `To` | `string` | `—` | Text data supplied by the consuming application. |

### `AgentTimelineLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultTitle` | `string` | `—` | The heading when neither Title nor the run's title is set. |
| `Running` | `string` | `—` | The status word while the replay plays (it shimmers). |
| `Paused` | `string` | `—` | The status word while the replay is paused part way. |
| `Ready` | `string` | `—` | The status word at the start of the run. |
| `Live` | `string` | `—` | The status word while a live run is followed. |
| `Thinking` | `string` | `—` | The thinking kind (legend, span card, accessible names). |
| `ToolCall` | `string` | `—` | The tool call kind (legend, accessible names). |
| `Waiting` | `string` | `—` | The waiting kind (legend, span card, accessible names). |
| `Handoff` | `string` | `—` | The handoff entry of the legend. |
| `Failed` | `string` | `—` | The failed entry of the legend, and the word in a failed span's accessible name. |
| `TokensUnit` | `string` | `—` | The unit after the token counter in the status line. |
| `FinishedPrefix` | `string` | `—` | Read before the summary by screen readers ("Finished: 5 agents, ..."). |
| `Play` | `string` | `—` | The play button while paused. |
| `Pause` | `string` | `—` | The play button while playing. |
| `Replay` | `string` | `—` | The play button once the run has finished. |
| `Restart` | `string` | `—` | The restart button. |
| `PlaybackSpeed` | `string` | `—` | The speed control's accessible name. |
| `Legend` | `string` | `—` | The legend's accessible name. |
| `RunTime` | `string` | `—` | The time scrubber's accessible name. |
| `Spans` | `string` | `—` | The spans' accessible name as a group. |

### `AgentTimelinePhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Paused at the start of the run. |
| `Running` | `1` | The replay is playing. |
| `Paused` | `2` | Paused part way through the run. |
| `Finished` | `3` | At the end of the run: the status line shows the summary. |
| `Live` | `4` | Following a run in progress (IsLive). |

### `AgentTimelinePlaybackAction` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Play` | `0` | Play (or resume, or replay from the end). |
| `Pause` | `1` | Pause. |
| `Restart` | `2` | Start over from zero and play. |
| `Seek` | `3` | Move to a time on the axis (dragging, clicking or a scrubber key); the replay pauses. |
| `Speed` | `4` | A new playback speed. |

### `AgentTimelinePlaybackEvent` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `AgentTimelinePlaybackAction` | `—` | Structured data supplied by the consuming application. |
| `Time` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Speed` | `double` | `—` | Numeric value supplied by the consuming application. |

### `AgentTimelineRun` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | The heading; Title wins when explicitly set. |
| `Agents` | `List<AgentTimelineAgent>` | `—` | The agents, one row each, in order; the first one is the orchestrator. |
| `Spans` | `List<AgentTimelineSpan>` | `—` | What each agent did and when. Order does not matter. |
| `Handoffs` | `List<AgentTimelineHandoff>` | `—` | Work handed between agents. |
| `Duration` | `double?` | `—` | The length of the run in seconds; null uses the last span end or handoff. |
| `StartedAt` | `DateTimeOffset?` | `—` | When the run started (wall clock); a live timeline counts time from it. Null counts from when live mode starts. |

### `AgentTimelineSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `AgentId` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Kind` | `AgentTimelineSpanKind` | `—` | Structured data supplied by the consuming application. |
| `Start` | `double` | `—` | Numeric value supplied by the consuming application. |
| `End` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Tokens` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Status` | `AgentTimelineSpanStatus` | `—` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Tool` | `string?` | `—` | The tool's name for a tool call (e.g. "Web search"); shown with ToolMark in the inspector card. |
| `ToolMark` | `SvgDocument?` | `—` | The tool's 24x24 stroked SVG mark. Null uses Wrench. |
| `Cost` | `double?` | `—` | Explicit cost in US dollars for this span; null computes cost from Tokens and the agent's Price. |
| `IsRetry` | `bool` | `—` | True for the call that retried a failed one: shows a retry icon once it ends. |
| `IsOpen` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `AgentTimelineSpanKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Thinking` | `0` | The model is reasoning or writing: a tint of the agent's color. |
| `Tool` | `1` | The tool's name for a tool call (e.g. "Web search"); shown with ToolMark in the inspector card. |
| `Waiting` | `2` | Blocked on other agents: hatched, and left out of the parallel speedup. |

### `AgentTimelineSpanStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ok` | `0` | It ended normally. |
| `Failed` | `1` | It failed (a tool call that errored or timed out): a cross and a Failed note once it ends. |

### `AgentTimelineSummary` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AgentCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Duration` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Speedup` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Tokens` | `long` | `—` | Numeric value supplied by the consuming application. |
| `Cost` | `double` | `—` | Numeric value supplied by the consuming application. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentTimeline.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
