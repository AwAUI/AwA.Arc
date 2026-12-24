---
title: "Agent loop"
summary: "An agent gathers context, calls tools, and verifies the result, circling the loop until the task is done."
---

<Demo name="AgentLoop" />

## When to use

`AgentLoop` explains how a tool-using AI agent works: it gathers context, takes an action with one or more tools, checks the result, and loops round again until the verification check passes. A luminous head with a gradient comet trail orbits a ring past three stations around the model. Context blocks stack beside the ring, tool calls drop out of the ring into the action lane and resolve, and checks either pass or send the loop round once more. It is an illustrated story driven by the iterations you supply—not a live telemetry log—and nothing in it calls an external service.

- **Product and documentation pages for agent features**: Show customers how an assistant triages a support ticket or fixes a failing build across multiple passes rather than guessing in one shot.
- **Explaining failure and recovery**: Pair a failed tool call (`AgentLoopCallStatus.Error`) with a narrower retry in the same loop, or an early check failure with a retry note, to show how an agent inspects errors and recovers.
- **Internal platform onboarding**: Place an interactive visual next to tool-authoring docs so engineers see how context blocks, tool results, and verification checks feed back into the next iteration.
- **Landing pages and technical talks**: Embed a self-contained explainer that starts on view, plays smoothly at 60fps via `DrawingSurface`, and settles on a crisp summary frame.
- **Completed run recaps**: Under reduced motion or after calling `JumpToEnd()`, the card presents the full context stack, final tool chip, and ending summary as a static diagram.

## When not to use

- **Streaming a real agent's live steps**: Use [Chat thread](/arc/chat-thread) or [Timeline](/arc/timeline) to render actual messages and tool outputs as they arrive; `AgentLoop` plays a fixed timeline built from `Iterations`.
- **A single tool call in a transcript**: Show a single call inline inside a conversation or log row; the ring shines when at least two loops demonstrate iteration.
- **Searching over many candidate thoughts**: Use [Reasoning tree](/arc/reasoning-tree), which scores and prunes branching candidates rather than cycling through a single sequential loop.
- **Measuring context-window budgets**: The token total sums the story's gathered blocks for illustration; use [Context window](/arc/context-window) or [Usage meter](/arc/usage-meter) to track real token limits.
- **Live job status**: Use [Alert](/arc/alert), [Badge](/arc/badge), or [Table](/arc/table) to report production run state.

## Usage

Install `AwAUI.Arc.Special` and register the theme and Special visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

With no `Iterations` specified, `AgentLoop` plays the built-in three-loop triage run (`AgentLoopDefaults`) featuring `Nimbus Pro 3` and stops in the `Done` phase.

```xml
@using AwA.Arc.Special

<AgentLoop Title="Nightly build triage"
           Task="Find out why the nightly export dropped rows."
           Summary="Narrowed the query window and verified all 4,200 rows exported." />
```

Pass custom `Iterations`, `Model`, and callbacks in C# to drive your own scenario or wire external playback controls:

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var loop = new AgentLoop
{
    Title = "Build fix",
    Task = "Fix the failing nightly build and tell #builds.",
    Summary = "The build cache key had changed. Clearing it fixed the build.",
    Model = new AgentLoopModel("Quill 2 Mini", ArcIcons.Sparkles),
    Iterations =
    [
        new AgentLoopIteration(
            new AgentLoopContext("Build log", "Stage 3 of 7 failed", 2900, ArcIcons.Terminal),
            [new AgentLoopCall("CI", "Read pipeline run", "Cache key changed", AgentLoopCallStatus.Ok, ArcIcons.GitBranch)],
            new AgentLoopCheck(false, "Fix not applied yet")),
        new AgentLoopIteration(
            new AgentLoopContext("Pipeline file", "build.yml, 62 lines", 1700, ArcIcons.FileCode),
            [
                new AgentLoopCall("CI", "Clear cache and rerun", "Build passed in 4m 05s", AgentLoopCallStatus.Ok, ArcIcons.GitBranch),
                new AgentLoopCall("Chat", "Post update", "Posted in #builds", AgentLoopCallStatus.Ok, ArcIcons.MessageCircle),
            ],
            new AgentLoopCheck(true, "Build green, team told")),
    ],
    OnStationChanged = (index, station) => Console.WriteLine($"Loop {index + 1}: {station}"),
    OnFinished = phase => Console.WriteLine($"Ended in {phase}"),
};
```

### Anatomy

1. **Header**: `Title` (default `"Agent loop"`) on the left and the phase status (`Ready`, `Running`, `Paused`, `Done`, or `Stopped`) with its icon on the right. Below them, a two-line caption displays `Task` while ready or running and `Summary` once finished.
2. **Ring and chevrons**: A `1.5px` track with three clockwise chevrons around the center (`94px` max radius, shrinking on narrow columns so lower station labels fit cleanly).
3. **Three stations**: `Gather` (12 o'clock), `Act` (lower right), and `Verify` (lower left). Idle stations stay muted, the active station fills with `--arc-accent` and a subtle ring, and visited stations keep an accent outline.
4. **Comet head and trail**: A bright head eases clockwise between stations with a gradient comet trail that stretches mid-trip and vanishes cleanly on arrival.
5. **Center**: The `Model` mark and name (hidden when `HideModel` is `true`) above the status line (`Ready`, loop counter, or ending summary such as `"Done in 3 loops"`).
6. **Pins and lanes**: Drop lines connect `Act` and `Verify` to chips showing tool calls and verification checks, with dashed placeholders before the first chip lands.
7. **Context stack**: Displays the running token total (exact under 1,000, compact `K` notation above) and one pre-allocated slot per loop so card height stays stable throughout playback.
8. **Footer**: Play/pause, step forward, and restart buttons on the left, paired with a `0.5×` / `1×` / `2×` speed segmented control on the right (hidden when `AreControlsVisible` is `false`).

### Story timing and stopped runs

At `Speed = 1`, the run starts `0.22s` after `Ready`. Each loop spends `0.85s` at `Gather`, `0.7s` traveling to `Act`, `1.35s` for the first tool call (`+1.15s` per additional call, up to 3 calls per loop), `0.5s` traveling to `Verify`, `0.95s` at `Verify`, and `0.7s` returning to `Gather`. Each tool call drops `0.1s` after arrival, shows `"Calling"` for `0.75s`, and resolves to its result (or an error cross when `Status = AgentLoopCallStatus.Error`).

If the final iteration's `Verify` check has `Passed = false`, the run ends in `AgentLoopPhase.Stopped`: the ring remains neutral instead of drawing closed in the accent color, and the center and caption summarize how many loops ran before stopping.

### Playback, stepping, and imperative control

Use `OnReady` to capture the live `AgentLoop` instance and drive playback externally via `Play()`, `Pause()`, `StepForward()`, `Restart()`, `SetSpeed(double)`, and `JumpToEnd()`. `StepForward()` advances at `2.5×` (or `Speed` if higher) to the next named beat—a newly gathered context block, each tool result, each verification check, or completion—and pauses there. Set `IsLooping = true` to automatically restart 4 seconds after finishing.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

`AgentLoop` measures its own container width (max `744px`, or fixed via `Width`) rather than the viewport:

- **Wide (`≥ 640px`, `WideBreakpoint`)**: The context stack sits in a `264px` column beside the ring, with two separate lanes beneath `Act` and `Verify`.
- **Two-column stacked (`460px–639px`, `TwoColumnBreakpoint`)**: The context stack moves beneath the ring in a two-column grid.
- **Single-column stacked (`< 460px`)**: Context blocks stack one per row.
- **Compact ring (`< 400px` / `< 360px` / `< 270px`)**: The `"Speed"` label hides below `400px` (`SpeedLabelBreakpoint`); below `360px` (`CompactBreakpoint`) station labels drop their icons and the two lanes merge into one showing the latest chip; below `270px` (`LowStationsBreakpoint`) lower stations shift to `140°` and `220°` so labels stay legible, while card padding tightens from `24px` to `16px`.

## Motion

- Driven by AwAUI's `UIClock` and painted on a single `DrawingSurface` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel` (overridable per instance with `MotionLevelOverride`): **Full** animates the comet head, spring-dropped chips, counting token total, and `760ms` clockwise ring completion; **Reduced** and **Off** open directly on the finished run and jump between stations in place without comet trails or drop springs when replayed or stepped.

## Accessibility and keyboard

- Paired icons and text labels ensure status (`Ready`, `Running`, `Paused`, `Done`, `Stopped`), tool outcomes (`Error` cross vs. `Ok` check), and check verdicts never rely on color alone.
- A polite live region announces beats while stepping or pausing and announces the final summary without interrupting autonomous playback.
- Provide a descriptive `aria-label` via `Rest` when placing the card inside a custom region without surrounding headings.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between Play/Pause, Next step, Restart, and the Speed segmented control |
| `Enter` / `Space` | Activate the focused playback button (Play/Pause, Step, or Restart) |
| `ArrowLeft` / `ArrowRight` | Cycle between `0.5×`, `1×`, and `2×` on the speed control |
| `Home` / `End` | Jump to `0.5×` or `2×` on the speed control |

## API reference

Public properties and callbacks on `AgentLoop`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Whether the playback and speed footer is shown. |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion. |
| `HideModel` | `bool` | `false` | When `true`, hides the model mark and name inside the ring. |
| `IsLooping` | `bool` | `false` | Restarts automatically 4 seconds after finishing. |
| `Labels` | `AgentLoopLabels` | `AgentLoopLabels` | Localization strings for stations, phases, placeholders, and summaries. |
| `Model` | `AgentLoopModel?` | `null` | Structured model descriptor (name, custom glyph, and optional tint). Overrides `ModelName`. |
| `ModelName` | `string` | `"Nimbus Pro 3"` | Model name shown at the center of the ring when `Model` is not set. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., `ArcMotionLevel.Reduced`). |
| `PlaybackLabels` | `AgentLoopPlaybackLabels` | `AgentLoopPlaybackLabels` | Button and accessible labels for Play, Pause, Replay, Step, and Restart. |
| `Speed` | `double` | `1` | Story playback speed multiplier (`0` to `4`). |
| `Summary` | `string?` | `null` | Caption shown once the run ends. `null` shows the sample or generated summary. |
| `Task` | `string?` | `null` | Caption shown while ready, running, or paused. `null` shows the built-in sample task. |
| `Title` | `string` | `"Agent loop"` | Card title shown in the header. |
| `Width` | `float?` | `null` | Optional fixed card width in pixels (e.g., `340` for narrow layout). Default responsive up to `744px`. |
| `Iterations` | `IReadOnlyList<AgentLoopIteration>?` | `null` | Custom loop iterations. `null` plays the built-in 3-loop sample run; empty shows a resting card. |
| `OnFinished` | `Action<AgentLoopPhase>?` | `null` | Invoked whenever the run reaches its end (`Done` or `Stopped`). |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Invoked whenever `IsPlaying` changes. |
| `OnReady` | `Action<AgentLoop>?` | `null` | Invoked on mount with this live `AgentLoop` instance for imperative playback control. |
| `OnStationChanged` | `Action<int, AgentLoopStation>?` | `null` | Invoked when the head arrives at a station with `(zeroBasedLoopIndex, station)`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStation` | `AgentLoopStation?` | `—` | Read-only active station currently visited by the head. |
| `CanStep` | `bool` | `—` | Read-only flag indicating whether `StepForward()` can advance. |
| `CurrentLoop` | `int` | `—` | Read-only current loop index. |
| `HoveredStation` | `AgentLoopStation?` | `—` | Read-only station currently under the pointer. |
| `IsFinished` | `bool` | `—` | Read-only flag indicating whether the run reached `Done` or `Stopped`. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `IsStepping` | `bool` | `—` | Read-only flag indicating whether a single-beat step is in progress. |
| `Phase` | `AgentLoopPhase` | `—` | Read-only lifecycle phase (`Ready`, `Running`, `Paused`, `Done`, or `Stopped`). |
| `StoryTime` | `double` | `—` | Read-only current story clock position in seconds. |
| `TotalTokens` | `long` | `—` | Read-only cumulative token count gathered so far. |

## Supporting types

### `AgentLoopCall` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Tool` | `string` | `—` | Short name of the tool invoked (e.g., `"CI"`, `"Warehouse"`). |
| `Action` | `string` | `—` | Concise action description shown while calling. |
| `Result` | `string` | `—` | Outcome or error reason displayed after the call resolves. |
| `Status` | `AgentLoopCallStatus` | `Ok` | Outcome status (`Pending`, `Ok`, or `Error`). |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 SVG icon displayed on the tool chip. |

### `AgentLoopCallStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | The call is currently in progress and shows a spinner. |
| `Ok` | `1` | The call succeeded and shows a check mark. |
| `Success` | `1` | Alias for `Ok`. |
| `Error` | `2` | The call failed and shows a cross with `Result` as the reason. |

### `AgentLoopCheck` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Passed` | `bool` | `—` | Whether verification succeeded; `false` triggers another loop or `Stopped` if final. |
| `Note` | `string` | `—` | Short verification note displayed in the Verify lane chip. |

### `AgentLoopContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Short heading for the context block (1–3 words). |
| `Detail` | `string?` | `—` | Optional single-line detail shown under the label. |
| `Tokens` | `int` | `—` | Token count added to the running stack total when gathered. |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 SVG icon displayed on the context block. |

### `AgentLoopIteration` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ContextTitle` | `string` | `—` | Title of the context block gathered at the start of the loop. |
| `ContextDetail` | `string` | `—` | Detail line for the context block. |
| `Tokens` | `int` | `—` | Token count contributed by this loop's context block. |
| `Calls` | `IReadOnlyList<AgentLoopCall>` | `—` | One to three tool calls executed at the Act station. |
| `CheckPassed` | `bool` | `—` | Whether the Verify check succeeded. |
| `CheckNote` | `string` | `—` | Short note displayed on the Verify chip. |
| `ContextMark` | `SvgDocument?` | `null` | Optional 24×24 SVG icon for the context block. |
| `Gather` | `AgentLoopContext` | `—` | Structured `AgentLoopContext` view of the gathered block. |
| `Verify` | `AgentLoopCheck` | `—` | Structured `AgentLoopCheck` view of the verification step. |

### `AgentLoopLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Gather` | `string` | `"Gather context"` | Label for the 12 o'clock station. |
| `Act` | `string` | `"Take action"` | Label for the lower-right station. |
| `Verify` | `string` | `"Verify"` | Label for the lower-left station. |
| `Ready` | `string` | `"Ready"` | Header status text before the first beat. |
| `Running` | `string` | `"Running"` | Header status text while playing or stepping. |
| `Paused` | `string` | `"Paused"` | Header status text when paused between beats. |
| `Done` | `string` | `"Done"` | Header status text when the last check passes. |
| `Stopped` | `string` | `"Stopped"` | Header status text when the last check fails. |
| `LoopCounter` | `Func<int, string>` | `—` | Formatter for the live loop counter inside the ring. |
| `DoneIn` | `Func<int, string>` | `—` | Formatter for the full completion line inside the ring. |
| `DoneInShort` | `Func<int, string>` | `—` | Compact completion formatter used on narrow ring layouts. |
| `StoppedAfter` | `Func<int, string>` | `—` | Formatter for the stopped line inside the ring. |
| `StoppedAfterShort` | `Func<int, string>` | `—` | Compact stopped formatter used on narrow ring layouts. |
| `ChecksPlaceholder` | `string` | `—` | Placeholder text inside the Verify lane before the first check lands. |
| `CallsPlaceholder` | `string` | `—` | Placeholder text inside the Act lane before the first call lands. |
| `LanePlaceholder` | `string` | `—` | Placeholder text for the merged lane on compact cards. |
| `Context` | `string` | `"Context"` | Heading above the context stack. |
| `Tokens` | `Func<string, string>` | `—` | Accessible formatter combining the token count with its unit. |
| `TokensUnit` | `string` | `"tokens"` | Unit appended to token counts in accessible labels. |
| `ContextPlaceholder` | `string` | `—` | Placeholder text inside empty context stack slots. |

### `AgentLoopModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Model display name shown at the center of the ring. |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 SVG icon shown above the model name. |
| `MarkColor` | `Color?` | `null` | Optional tint override for `Mark`. |

### `AgentLoopPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Before the first beat (or when `Iterations` is empty). |
| `Running` | `1` | Playing autonomously or advancing a step. |
| `Paused` | `2` | Paused between beats. |
| `Done` | `3` | The last check passed: the ring draws closed and `Summary` appears. |
| `Stopped` | `4` | The last check failed: the ring stays neutral and the stopped summary appears. |

### `AgentLoopPlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | Label and tooltip for the Play button. |
| `Pause` | `string` | `"Pause"` | Label and tooltip for the Pause button. |
| `Replay` | `string` | `"Play again"` | Label and tooltip once the run finishes. |
| `Step` | `string` | `"Next step"` | Label and tooltip for the single-beat step button. |
| `Restart` | `string` | `"Restart"` | Label and tooltip for the Restart button. |

### `AgentLoopStation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Gather` | `0` | Gather context: a block joins the context stack (12 o'clock). |
| `GatherContext` | `0` | Backwards-compatible alias for `Gather`. |
| `Act` | `1` | Take action: one to three tool calls drop out of the ring and resolve (lower right). |
| `TakeAction` | `1` | Backwards-compatible alias for `Act`. |
| `Verify` | `2` | Verify: a check passes or sends the loop round again (lower left). |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, comet trails, and transitions. |
| `Reduced` | `1` | Reduced motion: opens finished and jumps between stations without trails. |
| `Off` | `2` | Motion disabled: all state changes snap immediately without transitions. |

## Related

- [Reasoning tree](/arc/reasoning-tree): Tree-of-thought beam search that scores and prunes branching candidates.
- [Prompt cache](/arc/prompt-cache): Prefix KV-cache hit/miss cost and time-to-first-token visualizer.
- [Speculative decoding](/arc/speculative-decoding): Draft vs. target parallel verification diagram.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with probability bars and load balance.
- [Chat thread](/arc/chat-thread): Stream real agent messages and tool invocations in a live conversation.
- [Timeline](/arc/timeline): Chronological log of real completed steps and timestamps.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/AgentLoop.cs`
- NuGet package: `AwAUI.Arc.Special`
