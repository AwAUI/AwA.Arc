---
title: "Agent loop"
summary: "Animated observe-think-act-reflect autonomous agent loop with comet glow trail."
---

<Demo name="AgentLoop" />

## When to use

`AgentLoop` — Animated observe-think-act-reflect autonomous agent loop with comet glow trail.

- Use when you need animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`AgentLoop` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- Animated explainer of the agent loop matching official `AwA.Arc.AgentLoop` 1:1: a luminous head with a gradient comet trail circles a ring past three stations (Gather context, Take action, Verify) around the model.
- Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `AgentLoop`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Whether the playback and speed footer is shown (default true). |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion (default true). |
| `HideModel` | `bool` | `false` | When true, hides the model mark and name inside the ring (only the loop counter / status shows). |
| `IsLooping` | `bool` | `false` | Restarts automatically 4 seconds after finishing (default false, matching official Arc). |
| `Labels` | `AgentLoopLabels` | `AgentLoopLabels` | Label and localization strings consumed by the component. |
| `Model` | `AgentLoopModel?` | `null` | Structured model descriptor (name, custom glyph, and optional tint). Overrides ModelName. |
| `ModelName` | `string` | `"Nimbus Pro 3"` | Model name shown at the center of the ring when Model is not set. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., Reduced). |
| `PlaybackLabels` | `AgentLoopPlaybackLabels` | `AgentLoopPlaybackLabels` | Controls the playback labels setting. |
| `Speed` | `double` | `1` | Story playback speed multiplier (0 to 4, default 1.0). |
| `Summary` | `string?` | `null` | Caption shown once the run ends. Null shows the sample summary or a generated Done/Stopped summary. |
| `Task` | `string?` | `null` | Caption shown while ready, running, or paused. Null shows the sample task for the built-in sample run. |
| `Title` | `string` | `"Agent loop"` | Card title (default "Agent loop"). |
| `Width` | `float?` | `null` | Optional fixed card width in pixels (e.g., 340 for narrow layout). Default responsive up to 744px. |
| `Iterations` | `IReadOnlyList<AgentLoopIteration>?` | `null` | Custom loop iterations. Null plays the built-in 3-loop sample run; an empty list shows an empty resting card. |
| `OnFinished` | `Action<AgentLoopPhase>?` | `null` | Invoked whenever the run reaches its end (Done or Stopped). |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Invoked whenever IsPlaying changes. |
| `OnReady` | `Action<AgentLoop>?` | `null` | Invoked on mount with this live AgentLoop instance for imperative playback control. |
| `OnStationChanged` | `Action<int, AgentLoopStation>?` | `null` | Invoked whenever the head arrives at a station with (zero-based loop index, station). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStation` | `AgentLoopStation?` | `not extracted` | Read-only active station state exposed by the component. |
| `CanStep` | `bool` | `not extracted` | Read-only can step state exposed by the component. |
| `CurrentLoop` | `int` | `not extracted` | Read-only current loop state exposed by the component. |
| `HoveredStation` | `AgentLoopStation?` | `not extracted` | Read-only hovered station state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `IsStepping` | `bool` | `not extracted` | Read-only is stepping state exposed by the component. |
| `Phase` | `AgentLoopPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `StoryTime` | `double` | `not extracted` | Read-only story time state exposed by the component. |
| `TotalTokens` | `long` | `not extracted` | Read-only total tokens state exposed by the component. |

## Supporting types

### `AgentLoopCall` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Tool` | `string` | `—` | Text data supplied by the consuming application. |
| `Action` | `string` | `—` | Text data supplied by the consuming application. |
| `Result` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `AgentLoopCallStatus` | `—` | Structured data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |

### `AgentLoopCheck` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Passed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Note` | `string` | `—` | Text data supplied by the consuming application. |

### `AgentLoopContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Tokens` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |

### `AgentLoopIteration` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ContextTitle` | `string` | `—` | Text data supplied by the consuming application. |
| `ContextDetail` | `string` | `—` | Text data supplied by the consuming application. |
| `Tokens` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Calls` | `IReadOnlyList<AgentLoopCall>` | `—` | Collection data supplied by the consuming application. |
| `CheckPassed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CheckNote` | `string` | `—` | Text data supplied by the consuming application. |
| `ContextMark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Gather` | `AgentLoopContext` | `—` | Gather context: a block joins the context stack (12 o'clock). |
| `Verify` | `AgentLoopCheck` | `—` | Verify: a check passes or sends the loop round again (lower left). |

### `AgentLoopLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Gather` | `string` | `—` | Gather context: a block joins the context stack (12 o'clock). |
| `Act` | `string` | `—` | Take action: one to three tool calls drop out of the ring and resolve (lower right). |
| `Verify` | `string` | `—` | Verify: a check passes or sends the loop round again (lower left). |
| `Ready` | `string` | `—` | Before the first beat (or with no iterations). |
| `Running` | `string` | `—` | Playing on its own or playing a step. |
| `Paused` | `string` | `—` | Paused between beats. |
| `Done` | `string` | `—` | The last check passed: the ring is drawn in and the summary shows. |
| `Stopped` | `string` | `—` | The last check failed: the ring stays neutral and the stopped summary shows. |
| `LoopCounter` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneIn` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneInShort` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StoppedAfter` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StoppedAfterShort` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ChecksPlaceholder` | `string` | `—` | Text data supplied by the consuming application. |
| `CallsPlaceholder` | `string` | `—` | Text data supplied by the consuming application. |
| `LanePlaceholder` | `string` | `—` | Text data supplied by the consuming application. |
| `Context` | `string` | `—` | Text data supplied by the consuming application. |
| `Tokens` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TokensUnit` | `string` | `—` | Text data supplied by the consuming application. |
| `ContextPlaceholder` | `string` | `—` | Text data supplied by the consuming application. |

### `AgentLoopModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `AgentLoopPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Before the first beat (or with no iterations). |
| `Running` | `1` | Playing on its own or playing a step. |
| `Paused` | `2` | Paused between beats. |
| `Done` | `3` | The last check passed: the ring is drawn in and the summary shows. |
| `Stopped` | `4` | The last check failed: the ring stays neutral and the stopped summary shows. |

### `AgentLoopPlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `—` | Text data supplied by the consuming application. |
| `Pause` | `string` | `—` | Text data supplied by the consuming application. |
| `Replay` | `string` | `—` | Text data supplied by the consuming application. |
| `Step` | `string` | `—` | Text data supplied by the consuming application. |
| `Restart` | `string` | `—` | Text data supplied by the consuming application. |

### `AgentLoopStation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Gather` | `0` | Gather context: a block joins the context stack (12 o'clock). |
| `GatherContext` | `0` | Backwards-compatible alias for Gather. |
| `Act` | `1` | Take action: one to three tool calls drop out of the ring and resolve (lower right). |
| `TakeAction` | `1` | Backwards-compatible alias for Act. |
| `Verify` | `2` | Verify: a check passes or sends the loop round again (lower left). |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](/arc/model-training): Live loss curve & gradient descent step training diagram.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/AgentLoop.cs`
- NuGet package: `AwAUI.Arc.Special`
