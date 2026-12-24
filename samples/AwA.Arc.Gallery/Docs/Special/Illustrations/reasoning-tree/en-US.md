---
title: "Reasoning tree"
summary: "Tree-of-thought branching candidate exploration diagram."
---

<Demo name="ReasoningTree" />

## When to use

`ReasoningTree` — Tree-of-thought branching candidate exploration diagram.

- Use when you need tree-of-thought branching candidate exploration diagram.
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

`ReasoningTree` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive Tree-of-Thoughts beam search explainer matching official `AwA.Arc.ReasoningTree` 1:1: each depth proposes candidate thoughts as horizontal S-curve cubic-Bézier edges (or indented rounded elbows in narrow columns) draw out of their parents, scores them with bars filling while tabular digits count up, keeps the best BeamWidth survivors and prunes the rest (fading to 40% while edges retract), expands survivors up to depth 3, and illuminates the winning path from question to answer with a leading-head sheen, success settlement, and tactile press micro-animation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `group`, `tree`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Performance**: All 60fps rendering runs via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `ReasoningTree`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional override for the kept-thought / winning-path accent color (default Series1). |
| `AreControlsVisible` | `bool` | `true` | Shows the playback and beam width footer (default true). |
| `AutoPlay` | `bool` | `true` | Starts playing automatically on mount in Full motion (default true). |
| `BeamWidth` | `int` | `2` | How many thoughts survive each depth (1 to 3, default 2). |
| `IsLooping` | `bool` | `false` | Restarts automatically 4 seconds after finishing (default false, matching official Arc). |
| `Labels` | `ReasoningTreeLabels` | `ReasoningTreeLabels` | Label and localization strings consumed by the component. |
| `ModelName` | `string` | `"Lumen 4"` | Model name shown beside the sparkle mark in the header (default "Lumen 4"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g. Reduced). |
| `PlaybackLabels` | `ReasoningTreePlaybackLabels` | `ReasoningTreePlaybackLabels` | Controls the playback labels setting. |
| `Question` | `string` | `"How should we move the photo archive?"` | Short question on the root node (default photo archive sample question). |
| `QuestionDetail` | `string?` | `null` | Full question shown in the root's hover/focus tag; null uses the sample detail or Question. |
| `Seed` | `int` | `7` | Seed for thoughts without an explicit score (default 7). |
| `Speed` | `double` | `1` | Story playback speed multiplier (0 to 4, default 1.0). |
| `Title` | `string` | `"Tree of thoughts"` | Header title (default "Tree of thoughts"; hidden on compact cards under 520px). |
| `Width` | `float?` | `null` | Optional fixed card width in pixels (e.g. 360 for narrow outline layout). Default responsive up to 744px. |
| `Thoughts` | `IReadOnlyList<ReasoningThought>?` | `null` | Depth-1 thoughts with nested children up to depth 3. Null or empty plays the built-in 21-thought archive move story. |
| `OnAnswered` | `Action<ReasoningThought>?` | `null` | Backwards-compatible callback invoked with the winning ReasoningThought when the search reaches its answer. |
| `OnAnsweredDetail` | `Action<ReasoningTreeAnsweredEventArgs>?` | `null` | Official Arc detailed callback invoked with answer, winning path, beam width, and effective score. |
| `OnBeamWidthChanged` | `Action<int>?` | `null` | Invoked whenever the user or code changes the active beam width (1..3). |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Invoked whenever IsPlaying changes. |
| `OnReady` | `Action<ReasoningTree>?` | `null` | Invoked on mount with this live ReasoningTree instance for imperative control. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBeamWidth` | `int` | `not extracted` | Read-only active beam width state exposed by the component. |
| `ActiveSeed` | `int` | `not extracted` | Read-only active seed state exposed by the component. |
| `ActiveTagNodeIndex` | `int` | `not extracted` | Read-only active tag node index state exposed by the component. |
| `Answer` | `ReasoningThought?` | `not extracted` | Read-only answer state exposed by the component. |
| `CanStep` | `bool` | `not extracted` | Read-only can step state exposed by the component. |
| `FocusedNodeIndex` | `int` | `not extracted` | Read-only focused node index state exposed by the component. |
| `HoveredNodeIndex` | `int` | `not extracted` | Read-only hovered node index state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `StoryTime` | `double` | `not extracted` | Read-only story time state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ReasoningThought` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Score` | `double?` | `—` | The answer's score: its own, or the seeded one when it has none. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Children` | `IReadOnlyList<ReasoningThought>?` | `—` | Collection data supplied by the consuming application. |
| `Key` | `string?` | `—` | Text data supplied by the consuming application. |
| `Text` | `string?` | `—` | Text data supplied by the consuming application. |

### `ReasoningTreeAnsweredEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Answer` | `ReasoningThought` | `—` | The thought the search chose as its answer. |
| `Path` | `IReadOnlyList<ReasoningThought>` | `—` | The winning path from depth 1 to the answer (the answer is last). |
| `BeamWidth` | `int` | `—` | The beam width the search ran with (1 to 3). |
| `Score` | `double` | `—` | The answer's score: its own, or the seeded one when it has none. |

### `ReasoningTreeLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `QuestionColumn` | `string` | `—` | The header of the question column (wide layout). |
| `DepthColumn` | `Func<int, string>` | `—` | The header of a depth column; the argument is the depth (1 to 3). |
| `KeptCount` | `Func<int, int, string>` | `—` | The count beside a depth header once that depth is pruned; the arguments are kept and candidates. |
| `BestOf` | `Func<int, string>` | `—` | The count beside the last depth's header once the answer is chosen; the argument is the candidates. |
| `Ready` | `string` | `—` | The header status before the search starts (and while it waits at its first beat). |
| `Reading` | `string` | `—` | The header status while the question is read, before the first thoughts appear. |
| `Proposing` | `Func<int, string>` | `—` | The header status while thoughts are proposed; the argument is how many. |
| `Proposed` | `Func<int, string>` | `—` | The header status when paused or stepping after thoughts were proposed; the argument is how many. |
| `Scoring` | `Func<int, string>` | `—` | The header status while thoughts are scored; the argument is how many. |
| `Scored` | `Func<int, string>` | `—` | The header status when paused or stepping after thoughts were scored; the argument is how many. |
| `Keeping` | `Func<int, string>` | `—` | The header status while the best thoughts are kept; the argument is how many survive. |
| `KeptBest` | `Func<int, string>` | `—` | The header status when paused or stepping after the best thoughts were kept; the argument is how many. |
| `AnswerFound` | `string` | `—` | The header status once the answer is found. |
| `NothingToSearch` | `string` | `—` | The header status of a tree without thoughts. |
| `PlaybackGroup` | `string` | `—` | The accessible name of the group of playback buttons. |
| `BeamWidth` | `string` | `—` | The beam width the search ran with (1 to 3). |
| `BeamWidthShort` | `string` | `—` | The label before the beam width control on compact cards (under 520px). |
| `NotScored` | `string` | `—` | The fate of a thought that is shown but not scored yet. |
| `FateScored` | `string` | `—` | The fate of a scored thought whose depth is not pruned yet. |
| `FateKept` | `string` | `—` | The fate of a thought that survived its depth. |

### `ReasoningTreePlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `—` | Text data supplied by the consuming application. |
| `Pause` | `string` | `—` | Text data supplied by the consuming application. |
| `Replay` | `string` | `—` | Text data supplied by the consuming application. |
| `Step` | `string` | `—` | Text data supplied by the consuming application. |
| `Restart` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/ReasoningTree.cs`
- NuGet package: `AwAUI.Arc.Special`
