---
title: "Reasoning tree"
summary: "Tree-of-thoughts beam search explainer: candidate thoughts branch across three depths, score bars fill, weak branches prune away, and the winning path draws in."
---

<Demo name="ReasoningTree" />

## When to use

`ReasoningTree` explains Tree-of-Thoughts prompting and test-time beam search. Starting from a root `Question`, the model proposes candidate thoughts at Depth 1, scores every thought with animated bars and tabular digits, keeps the best `BeamWidth` (`1..3`) survivors while pruning weaker branches (fading to `40%` and retracting their edges), and expands survivors down to Depth 3 before illuminating the winning path from question to answer with a leading-head sheen. Changing `BeamWidth` in the footer replays the search so readers immediately see why a wider beam discovers solutions a greedy (`BeamWidth = 1`) search misses. Scores are illustrative and never call a live LLM.

- **Reasoning strategy docs and courses**: Explain visually why exploring multiple thought paths beats committing to the highest-scoring first step, letting readers step beat by beat (`"2 of 4 kept"`).
- **Planning and agent product pages**: Summarize how an assistant evaluated competing migration plans, build optimizations, or launch dates in plain product copy.
- **Interactive empty states and talks**: Autoplays on view (~`7.5s` at `Speed = 1`) and settles on a clear answer card with a success check.

## When not to use

- **Streaming a real agent's live actions**: Use [Chat thread](/arc/chat-thread) or [Timeline](/arc/timeline) for live event logs; `ReasoningTree` replays a fixed thought tree.
- **Cyclic tool-calling loops**: When the story is a single path repeating gather → act → verify, use [Agent loop](/arc/agent-loop).
- **Token-level decoding mechanics**: Use [Speculative decoding](/arc/speculative-decoding) or [Mixture of experts](/arc/mixture-of-experts) for inside-the-step token mechanics.
- **Wide, deep trees**: Designed for up to 3 depths (~3 root thoughts with ~2 children each); broader trees crowd the columns.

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

With no `Thoughts` set, `ReasoningTree` plays the built-in 21-thought photo archive migration story (`Lumen 4`): `BeamWidth = 1` settles for `Done by Sunday` (`0.88`), while `BeamWidth = 2` or `3` keeps `Mirror, then switch` alive to find `Small region first` (`0.93`).

```xml
@using AwA.Arc.Special

<ReasoningTree Question="How do we halve the nightly build?"
               QuestionDetail="The nightly build takes 84 minutes. How do we get it under 40 without dropping a test suite?"
               BeamWidth="2" />
```

Build nested `ReasoningThought` hierarchies (up to 3 depths) and handle `OnAnsweredDetail` or `OnBeamWidthChanged` in C#:

```csharp
using AwA.Arc.Special;

var tree = new ReasoningTree
{
    Question = "How do we halve the nightly build?",
    QuestionDetail = "The nightly build takes 84 minutes. How do we get it under 40 without dropping a single test suite?",
    BeamWidth = 1,
    Thoughts =
    [
        ReasoningThought.Create(
            "Cache dependencies", 0.78,
            "Restore packages and toolchains from a shared cache instead of downloading them every night.",
            [
                ReasoningThought.Create("Pin lockfiles", 0.81, "Pin every lockfile so the cache key only changes when a dependency really does.",
                [
                    ReasoningThought.Create("Weekly refresh", 0.84, "Rebuild the cache once a week and whenever a lockfile changes."),
                ]),
            ]),
        ReasoningThought.Create(
            "Split the tests", 0.71,
            "Run slow integration suites on four agents in parallel instead of one.",
            [
                ReasoningThought.Create("Shard by duration", 0.77, "Balance shards by last week's timings.",
                [
                    ReasoningThought.Create("Rebalance nightly", 0.89, "Recompute the shard plan every night from the previous run's timings."),
                ]),
            ]),
    ],
    OnAnsweredDetail = e => Console.WriteLine($"Beam {e.BeamWidth}: {e.Answer.Label} ({e.Score:0.00}) via {string.Join(" → ", e.Path.Select(t => t.Label))}"),
};
```

### Anatomy, seeded scores, and beats

1. **Header**: Sparkle mark and `ModelName` (default `"Lumen 4"`), muted `Title` (`"Tree of thoughts"`, hidden under `520px`), and right-aligned status (`Reading`, `Proposing`, `Scoring`, `Keeping`, or green `"Answer found"`).
2. **Stage**: Column headers (`Question`, `Depth 1`..`Depth 3` with `"2 of 4 kept"` / `"Best of 4"` counts), the root question card, scored candidate cards, cubic-Bézier S-curve edges (or indented elbow connectors below `620px`), and the `2px` winning path overlay.
3. **Hover/focus tag**: Floating dark bubble showing the full `Detail`/`Text`, score, and fate (`Not scored`, `Scored`, `Kept`, `Pruned`, or `Answer`).
4. **Footer**: Play/pause, Next step, and Restart on the left; `Beam width` (`1`, `2`, `3`) segmented control on the right (`AreControlsVisible`).

Thoughts with `Score = null` receive a deterministic score (`0.18 + 0.78 × r`) derived from `Seed` XOR FNV-1a hash of the thought's ancestor `Key` (or `Label`) path—so renaming labels keeps scores stable when `Key` is set.

At `Speed = 1`, reading takes `0.56s`, then each depth spends `0.62s` proposing, `0.88s` scoring, and `0.76s` pruning; the final depth moves straight from scoring to the answer at `6.58s`, followed by a `0.16s` pause and `0.76s` path draw-in. Call `Play()`, `Pause()`, `StepForward()`, `Restart()`, `SetBeamWidth(int)`, `SetSeed(int)`, or `JumpToEnd()` imperatively via `OnReady`.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

`ReasoningTree` measures its own card width (max `744px`, or fixed via `Width`):

- **Wide stage (`≥ 620px`, `WideBreakpoint`)**: Four-column left-to-right tree (`Question` 19%, `Depth 1–3` each 22.5% with 4.5% gaps) reserving the tallest beam column height so changing `BeamWidth` never shifts card height.
- **Outline layout (`< 620px`)**: Collapses into a vertical DFS pre-order outline indented `16px` per depth with rounded elbow connectors; rows beneath inserted thoughts glide smoothly downward on a critically damped spring.
- **Compact & Tiny (`< 520px` / `< 306px`)**: Below `520px` (`CompactCardWidth`), `Title` hides, card padding tightens, and the footer label shortens to `"Beam"`; below `306px` (`TinyCardWidth`), the beam control wraps beneath the playback buttons.

## Motion

- Driven by `UIClock` onto a single `DrawingSurface` with zero per-frame DOM rebuilds (`240ms` edge draw/retract, `640ms` bar fill + digit count-up, `760ms` winning-path sheen).
- Honors `ArcThemeManager.MotionLevel` and `MotionLevelOverride`. Under **Reduced** or **Off**, the card opens on the finished search immediately; Play, Step, Restart, and beam switching apply in place without glides, shimmers, or path travel.

## Accessibility and keyboard

- Stage uses `role="tree"` named `"Search tree for …"`; every visible node is a navigable tree item announcing its full text, score, fate, and depth position (`"Depth 1, 1 of 3"`).
- Pruned nodes fade and retract edges while the winner adds a green check, ensuring state never depends on color alone.
- A polite live region announces each beat when stepping or pausing, beam width changes, and the final answer while staying silent during autonomous playback.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between the tree (single tab stop), Play/Pause, Next step, Restart, and Beam width |
| `ArrowUp` / `ArrowDown` | Previous or next visible thought in the column (wide) or outline row (narrow) |
| `ArrowRight` / `ArrowLeft` | Descend to best/first visible child or return to parent (or switch Beam width when focused on footer) |
| `Home` / `End` | Jump to the root `Question` or the final `Answer` (or deepest visible thought) |
| `Enter` / `Space` | Activate focused playback or beam width button |
| `Escape` | Clear transient hover/tag focus |

## API reference

Public properties and callbacks on `ReasoningTree`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional override color for kept thoughts and the winning path (defaults to `Series1`). |
| `AreControlsVisible` | `bool` | `true` | Shows or hides the footer playback and beam-width controls. |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion. |
| `BeamWidth` | `int` | `2` | Number of thoughts retained at each depth (`1..3`). |
| `IsLooping` | `bool` | `false` | Restarts automatically 4 seconds after reaching the answer. |
| `Labels` | `ReasoningTreeLabels` | `ReasoningTreeLabels` | Localization strings and formatters for columns, statuses, and fates. |
| `ModelName` | `string` | `"Lumen 4"` | Model name shown beside the sparkle mark in the header. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., `ArcMotionLevel.Reduced`). |
| `PlaybackLabels` | `ReasoningTreePlaybackLabels` | `ReasoningTreePlaybackLabels` | Button labels for Play, Pause, Replay, Step, and Restart. |
| `Question` | `string` | `"How should we move the photo archive?"` | Short question text shown on the root node. |
| `QuestionDetail` | `string?` | `null` | Full question sentence displayed in the hover/focus tag and accessible label. |
| `Seed` | `int` | `7` | Deterministic PRNG seed for thoughts without explicit `Score` values. |
| `Speed` | `double` | `1` | Story playback speed multiplier (`0..4`). |
| `Title` | `string` | `"Tree of thoughts"` | Header title text (hidden on compact cards under `520px`). |
| `Width` | `float?` | `null` | Optional fixed card width in pixels (e.g., `360` for outline layout). |
| `Thoughts` | `IReadOnlyList<ReasoningThought>?` | `null` | Depth-1 thoughts with nested children up to depth 3; `null` plays the built-in 21-thought story. |
| `OnAnswered` | `Action<ReasoningThought>?` | `null` | Invoked with the winning `ReasoningThought` when the search concludes. |
| `OnAnsweredDetail` | `Action<ReasoningTreeAnsweredEventArgs>?` | `null` | Detailed callback delivering answer, winning path, beam width, and effective score. |
| `OnBeamWidthChanged` | `Action<int>?` | `null` | Invoked whenever the active beam width (`1..3`) changes. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Invoked whenever `IsPlaying` changes. |
| `OnReady` | `Action<ReasoningTree>?` | `null` | Invoked on mount with the live `ReasoningTree` instance for imperative control. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBeamWidth` | `int` | `—` | Read-only active beam width (`1..3`). |
| `ActiveSeed` | `int` | `—` | Read-only active PRNG seed currently in use. |
| `ActiveTagNodeIndex` | `int` | `—` | Read-only node index whose inspection tag is currently displayed (`-1` when none). |
| `Answer` | `ReasoningThought?` | `—` | Read-only winning thought once found (`null` before completion). |
| `CanStep` | `bool` | `—` | Read-only flag indicating whether `StepForward()` can advance. |
| `FocusedNodeIndex` | `int` | `—` | Read-only keyboard-focused tree node index (`-1` when none). |
| `HoveredNodeIndex` | `int` | `—` | Read-only pointer-hovered tree node index (`-1` when none). |
| `IsFinished` | `bool` | `—` | Read-only flag indicating whether the search reached its answer. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `StoryTime` | `double` | `—` | Read-only current story clock position in seconds. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full edge draw-in, counting score bars, path sheen, and outline spring glides. |
| `Reduced` | `1` | Reduced motion: opens finished and swaps beams/steps instantaneously in place. |
| `Off` | `2` | Motion disabled: all search states snap immediately without transitions. |

### `ReasoningThought` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | Optional unique identifier for the thought node. |
| `Label` | `string` | `—` | Concise single-line thought label (keep under ~20 characters). |
| `Score` | `double?` | `null` | Explicit score (`0..0.99`), or `null` to compute deterministically from `Seed`. |
| `Detail` | `string?` | `null` | Full thought explanation shown in the inspection tag and accessible label. |
| `Children` | `IReadOnlyList<ReasoningThought>?` | `null` | Nested child thoughts for the next search depth (max depth 3). |
| `Key` | `string?` | `null` | Stable key preserving seeded scores if `Label` text is edited. |
| `Text` | `string?` | `null` | Alias for `Detail` supplying full thought text. |

### `ReasoningTreeAnsweredEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Answer` | `ReasoningThought` | `—` | The winning thought selected by the search. |
| `Path` | `IReadOnlyList<ReasoningThought>` | `—` | Ordered winning chain from Depth 1 to `Answer`. |
| `BeamWidth` | `int` | `—` | Beam width (`1..3`) used during this search run. |
| `Score` | `double` | `—` | Effective score of `Answer` (explicit or seeded). |

### `ReasoningTreeLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `QuestionColumn` | `string` | `"Question"` | Column header above the root question in wide layout. |
| `DepthColumn` | `Func<int, string>` | `—` | Column header formatter accepting 1-based depth (`1..3`). |
| `KeptCount` | `Func<int, int, string>` | `—` | Pruned depth subtitle formatter `(kept, candidates)`. |
| `BestOf` | `Func<int, string>` | `—` | Final depth subtitle formatter `(candidates)`. |
| `Ready` | `string` | `"Ready"` | Header status before the search starts. |
| `Reading` | `string` | `"Reading"` | Header status while reading the root question. |
| `Proposing` | `Func<int, string>` | `—` | Active header status formatter while proposing candidates. |
| `Proposed` | `Func<int, string>` | `—` | Paused header status formatter after proposing candidates. |
| `Scoring` | `Func<int, string>` | `—` | Active header status formatter while scoring candidates. |
| `Scored` | `Func<int, string>` | `—` | Paused header status formatter after scoring candidates. |
| `Keeping` | `Func<int, string>` | `—` | Active header status formatter while pruning a depth. |
| `KeptBest` | `Func<int, string>` | `—` | Paused header status formatter after pruning a depth. |
| `AnswerFound` | `string` | `"Answer found"` | Header status once the winning path is selected. |
| `NothingToSearch` | `string` | `—` | Header status shown when an empty `Thoughts` list is supplied. |
| `PlaybackGroup` | `string` | `—` | Accessible group name for the footer playback buttons. |
| `BeamWidth` | `string` | `"Beam width"` | Label before the beam-width segmented control on wide cards. |
| `BeamWidthShort` | `string` | `"Beam"` | Compact label before the beam-width control under `520px`. |
| `NotScored` | `string` | `—` | Accessible fate label for an unscored thought. |
| `FateScored` | `string` | `—` | Accessible fate label for a scored thought prior to pruning. |
| `FateKept` | `string` | `—` | Accessible fate label for a surviving thought. |

### `ReasoningTreePlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | Label and tooltip for the Play button. |
| `Pause` | `string` | `"Pause"` | Label and tooltip for the Pause button. |
| `Replay` | `string` | `"Play again"` | Label and tooltip once the search completes. |
| `Step` | `string` | `"Next step"` | Label and tooltip for the beat-step button. |
| `Restart` | `string` | `"Restart"` | Label and tooltip for the Restart button. |

## Related

- [Agent loop](/arc/agent-loop): Iterative observe-think-act-verify execution cycle for tool-using agents.
- [Mixture of experts](/arc/mixture-of-experts): Token-level expert routing with probability bars and capacity limits.
- [Speculative decoding](/arc/speculative-decoding): Draft-and-verify parallel token decoding diagram.
- [Prompt cache](/arc/prompt-cache): Prefix KV-cache reuse cost and TTFT savings visualizer.
- [Timeline](/arc/timeline): Chronological log of real completed steps.
- [Vector search](/arc/vector-search): Nearest-neighbor embedding retrieval explainer.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/ReasoningTree.cs`
- NuGet package: `AwAUI.Arc.Special`
