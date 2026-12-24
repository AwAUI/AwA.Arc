---
title: "Speculative decoding"
summary: "A small draft model proposes several tokens ahead while a large target model verifies all of them in a single parallel pass, accepting matches and correcting the first miss."
---

<Demo name="SpeculativeDecoding" />

## When to use

`SpeculativeDecoding` explains why pairing a fast draft model with a large target model accelerates autoregressive text generation. Each round, the draft lane proposes `DraftLength` (`2..8`) dashed ghost chips; the target lane sweeps across all cells in one pass (`PassDuration`, `640ms` default), checking off accepted guesses, striking through the first rejection with the target model's replacement token (or adding a bonus token when all drafts match), and flying accepted tokens along critically damped springs into the answer line. Live readouts track `Speedup`, acceptance share, and tokens per target pass. All timings and acceptance counts are illustrative unless replaying recorded server `Rounds`.

- **Model and inference latency pages**: Explain how `"2.6× faster"` happens visually—each expensive pass of the target model commits multiple tokens instead of one.
- **Replaying real server benchmarks**: Pass recorded `Rounds` (`SpeculativeDecodingSamples.CodeCompletion` or your own telemetry) to show real per-round acceptance alongside aggregate dashboard metrics.
- **Teaching the draft-length trade-off**: Let readers drag the `2..8` slider to discover that longer drafts write more when accurate but suffer higher rejection waste after the first miss (peaking at `DraftLength = 4` with `2.6×` speedup on the built-in sample).
- **Racing against standard decoding**: Enable `IsComparing` to run a baseline target-only line (`1` token per pass) on the same clock so the gap is directly visible.

## When not to use

- **Streaming live assistant output**: Use [Chat thread](/arc/chat-thread) or [Markdown](/arc/markdown) to display real generated text as it arrives.
- **Token probability distributions**: `SpeculativeDecoding` models binary draft accept/reject verification rather than top-k candidate logprobs.
- **Routing requests across different models**: Use [Select](/arc/select) or [Model picker](/arc/model-picker) for request-level routing, or [Mixture of experts](/arc/mixture-of-experts) for internal layer routing.
- **Live production throughput monitoring**: Use [Line chart](/arc/line-chart) to plot real server latency and tokens-per-second telemetry.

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

With no `Tokens` or `Rounds` set, `SpeculativeDecoding` plays the built-in 22-token maintenance notice (`DraftLength = 4`, `Seed = 25`), completing in `6` target passes (`16` of `24` drafts accepted, `2.6×` speedup).

```xml
@using AwA.Arc.Special

<SpeculativeDecoding Title="Refund reply"
                     DraftLength="5"
                     IsComparing="true"
                     DraftLabel="Lark 1B"
                     DraftDetail="1B, fast"
                     TargetLabel="Orca 70B"
                     TargetDetail="70B" />
```

Pass custom `Tokens` (`DecodeToken` with leading spaces matching tokenizer output, `Ease`, and `Miss`), or replay recorded `Rounds` and inspect `DecodeStats` via `OnRunCompleted` in C#:

```csharp
using AwA.Arc.Special;

var decoder = new SpeculativeDecoding
{
    Title = "Refund reply",
    DraftLength = 5,
    IsComparing = true,
    DraftLabel = "Lark 1B",
    DraftDetail = "1B, fast",
    TargetLabel = "Orca 70B",
    TargetDetail = "70B",
    Tokens =
    [
        new("Your", 0.97),
        new(" refund", 0.7, " order"),
        new(" of", 0.95),
        new(" $", 0.9),
        new("48", 0.1, "40"),
        new(".", 0.95),
        new("20", 0.2, "00"),
        new(" was", 0.95),
        new(" approved", 0.8, " sent"),
        new(" and", 0.9),
        new(" should", 0.75, " will"),
        new(" reach", 0.8, " show"),
        new(" your", 0.95),
        new(" card", 0.6, " account"),
        new(" within", 0.85, " in"),
        new(" 5", 0.3, " 3"),
        new(" business", 0.9),
        new(" days", 0.97),
        new(".", 0.99),
    ],
    OnRunCompleted = stats => Console.WriteLine($"{stats.Speedup:0.0}× faster in {stats.Passes} passes ({stats.Acceptance:P0} accepted)"),
};
```

### Anatomy and verification math

1. **Header**: `Title`, live step status line (reserves two lines on narrow cards so lanes never jump), Play/Pause and Restart buttons (`AreControlsVisible`), plus an optional Retry button shown in `Error` state when `OnRetryRequested` is set.
2. **Draft & Target lanes**: Draft proposes dashed ghost chips (`k × 64ms` at default `640ms` `PassDuration`), then the target sweep crosses all `k` cells in `0.4` pass (`256ms`)—marking accepted tokens with a check, striking the first miss with the target's replacement, fading later guesses, or appending a `+` bonus token when all `k` drafts succeed.
3. **Output & Target-only lines**: The full sentence is pre-laid out so lines never reflow; accepted tokens underline in the draft color and target-written tokens underline in the target color. Enabling `IsComparing` races a baseline target-only line (`1` token per pass) on the same clock.
4. **Controls & Stats**: Interactive `DraftLength` slider (`2..8`, hidden automatically when `Rounds` is non-empty), `Compare` switch, and rolling `Speedup`, `Acceptance`, and `TokensPerPass` readouts.

Key metrics computed across settled rounds (`Stats`) or the full run (`PlannedStats`):

- **Speedup**: `Tokens / (Passes + DraftCost * Drafted)` (counts draft overhead; default `DraftCost = 0.1`).
- **Acceptance**: `Accepted / Drafted` expressed as a percentage.
- **Tokens per pass**: `Tokens / Passes` (baseline target-only equals `1.0`).

### Loading, error, and imperative control

Set `Status = SpeculativeDecodingStatus.Loading` to dim the lanes with a shimmering status indicator, or `SpeculativeDecodingStatus.Error` with `ErrorText` and `OnRetryRequested` to expose a Retry button. Capture the live instance via `OnReady` to call `Play()`, `Pause()`, `TogglePlay()`, `Step()`, `Restart()`, `SetDraftLength(int, bool)`, `SetComparing(bool)`, or `SeekStoryTime(double, bool)`.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

`SpeculativeDecoding` adapts to its own card width (pass `CardWidthHint` when mounting inside fixed narrow slots):

- **Wide (`≥ 560px`, `NarrowWidth`)**: Side-by-side lane labels, inline pass counts, and a `320px`-capped draft slider beside the compare switch.
- **Narrow (`< 560px`)**: Tighter padding, lane labels collapsed into a legend above the columns, output labels placed above their text with pass counts right-aligned, wrapping draft columns onto a second row on smooth springs, and a full-width slider stacked above the compare switch.

## Motion

- Driven by `UIClock` onto a `DrawingSurface` with zero per-frame DOM rebuilds: ghost chips slide in `4px` under shimmer, target sweeps cross cells continuously, accepted tokens fly on critically damped springs (`20ms` stagger), and counters roll digit by digit.
- Honors `ArcThemeManager.MotionLevel` and `MotionLevelOverride`. Under **Reduced** or **Off**, the card waits in `Ready` until the user clicks Play; when played, chips appear in place without sliding or shimmer, the target sweep steps one full cell per verdict, and output tokens fade in without flying springs.

## Accessibility and keyboard

- Root uses a named group (`Title`), while hidden live/accessible summaries describe each completed round's proposed, kept, and replacement tokens and read full output lines as natural prose rather than fragmented tokens.
- Statistics expose spoken readouts (`"Speedup: 2.6 times"`, `"Drafts accepted: 67 percent"`), and verdicts pair color with checks, strikethrough crosses, and faded discards.
- A polite live region announces Play, Pause, Restart, comparison toggles, new draft-length projections, and final completion stats without announcing every intermediate round.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between Play/Pause, Restart, Retry (when visible), Draft length slider, and Compare switch |
| `Enter` / `Space` | Activate Play/Pause, Restart, Retry, or toggle the Compare switch |
| `ArrowLeft` / `ArrowDown`, `ArrowRight` / `Up` | Decrement or increment `DraftLength` (`2..8`) on the slider and replay |
| `Home` / `End` | Jump directly to `MinDraftLength` (`2`) or `MaxDraftLength` (`8`) on the slider |

## API reference

Public properties and callbacks on `SpeculativeDecoding`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Shows or hides the header playback icon buttons. |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion (waits in Reduced/Off). |
| `CardWidthHint` | `float?` | `null` | Optional initial card width hint (e.g., `380`) to avoid initial-frame breakpoint jumps. |
| `DraftCost` | `double` | `0.1` | Simulated cost of one draft token as a fraction of a target pass (`0..1`). |
| `DraftDetail` | `string?` | `"Small, fast"` | Subtitle displayed beneath `DraftLabel`. |
| `DraftLabel` | `string?` | `"Draft model"` | Display name of the fast draft model lane. |
| `DraftLength` | `int` | `4` | Number of tokens proposed by the draft model per round (`2..8`). |
| `ErrorText` | `string?` | `null` | Custom error message displayed when `Status` is `Error`. |
| `IsComparing` | `bool` | `false` | Displays and races a baseline target-only line (`1` token per pass) on the same clock. |
| `Labels` | `SpeculativeDecodingLabels` | `SpeculativeDecodingLabels` | Localization strings and sentence formatters for statuses, lanes, and summaries. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., `ArcMotionLevel.Reduced`). |
| `PassDuration` | `TimeSpan` | `640 ms` | Wall-clock duration of one target pass at `Speed = 1` (clamped `50 ms..10 s`). |
| `Seed` | `int` | `25` | Deterministic PRNG seed controlling simulated draft guesses. |
| `Speed` | `double` | `1` | Playback speed multiplier (`0..4`). |
| `Status` | `SpeculativeDecodingStatus` | `Ready` | Card state (`Ready`, `Loading`, or `Error`). |
| `TargetDetail` | `string?` | `"Large"` | Subtitle displayed beneath `TargetLabel`. |
| `TargetLabel` | `string?` | `"Target model"` | Display name of the large verifier model lane. |
| `Title` | `string` | `"Speculative decoding"` | Card heading and accessible group name. |
| `Rounds` | `IReadOnlyList<DecodeRound>?` | `null` | Recorded verification rounds to replay instead of simulating; hides the draft-length slider when non-empty. |
| `Tokens` | `IReadOnlyList<DecodeToken>?` | `null` | Custom target answer tokens for simulated runs; `null` uses the 22-token sample. |
| `OnComparingChanged` | `Action<bool>?` | `null` | Invoked when `IsComparing` changes via UI or `SetComparing()`. |
| `OnCompleted` | `Action<int, int, double>?` | `null` | Legacy completion callback delivering `(tokens, passes, speedup)`. |
| `OnDraftLengthChanged` | `Action<int>?` | `null` | Invoked when `DraftLength` changes via slider or `SetDraftLength()`. |
| `OnReady` | `Action<SpeculativeDecoding>?` | `null` | Invoked on mount with the live component instance for imperative control. |
| `OnRetryRequested` | `Action?` | `null` | Invoked when the user clicks Retry in `Error` state (shows the Retry button when assigned). |
| `OnRunCompleted` | `Action<DecodeStats>?` | `null` | Invoked with complete `DecodeStats` whenever the speculative run finishes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveDraftLength` | `int` | `—` | Read-only active draft length currently applied. |
| `EffectiveIsComparing` | `bool` | `—` | Read-only active state of the target-only comparison race. |
| `IsFinished` | `bool` | `—` | Read-only flag indicating whether the speculative line finished. |
| `IsNarrow` | `bool` | `—` | Read-only flag indicating whether the card is currently below `560px`. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `IsReplay` | `bool` | `—` | Read-only flag returning `true` when replaying recorded `Rounds`. |
| `LastAnnouncement` | `string` | `—` | Read-only most recent accessibility live-region announcement. |
| `PlannedStats` | `DecodeStats?` | `—` | Read-only precomputed `DecodeStats` for the entire planned run. |
| `Stats` | `DecodeStats?` | `—` | Read-only cumulative `DecodeStats` across settled rounds so far. |
| `StatusText` | `string` | `—` | Read-only current header status text. |
| `StoryTime` | `double` | `—` | Read-only current story clock position in seconds. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring flights, shimmering ghost chips, continuous sweeps, and rolling digits. |
| `Reduced` | `1` | Reduced motion: waits in `Ready`; steps sweep cell by cell and fades tokens in place. |
| `Off` | `2` | Motion disabled: all token placements and counters snap instantaneously. |

### `DecodeRound` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Drafts` | `List<string>` | `—` | Ordered draft token texts proposed in this round (including leading spaces). |
| `Accepted` | `int` | `—` | Count of leading draft tokens accepted by the target model. |
| `TargetToken` | `string` | `—` | Replacement or bonus token written by the target model (with leading space). |

### `DecodeStats` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Passes` | `int` | `—` | Total target verification passes (one per round). |
| `Drafted` | `int` | `—` | Total tokens proposed by the draft model. |
| `Accepted` | `int` | `—` | Total drafted tokens accepted by the target model. |
| `Tokens` | `int` | `—` | Total tokens committed to the output answer. |
| `Acceptance` | `double` | `—` | Accepted share `Accepted / Drafted` (`0..1`). |
| `TokensPerPass` | `double` | `—` | Average output tokens committed per target pass. |
| `Speedup` | `double` | `—` | Speed multiplier relative to target-only decoding including `DraftCost`. |

### `DecodeToken` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Target token text including its leading space (punctuation omits space). |
| `Ease` | `double?` | `null` | Probability (`0..1`) that the draft guesses accurately; defaults to `0.9`. |
| `Miss` | `string?` | `null` | Plausible wrong token shown if the draft misses (`null` renders `"…"`). |
| `WrongGuess` | `string?` | `null` | Backwards-compatible alias for `Miss`. |

### `SpeculativeDecodingLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Ready` | `Func<int, string>` | `—` | Status formatter before starting (`draftLength`). |
| `Drafting` | `Func<int, string>` | `—` | Status formatter while the draft lane proposes (`draftCount`). |
| `Verifying` | `Func<int, string>` | `—` | Status formatter while the target lane sweeps (`draftCount`). |
| `LastToken` | `string` | `—` | Status text on the final round when no drafts are proposed. |
| `Kept` | `Func<int, int, string>` | `—` | Status formatter after partial acceptance (`kept`, `drafted`). |
| `FirstMissed` | `string` | `—` | Status text when the first draft token in a round was rejected. |
| `AllKept` | `Func<int, string>` | `—` | Status formatter when all `draftCount` guesses were accepted. |
| `Done` | `Func<int, string>` | `—` | Final status formatter accepting total target passes. |
| `SpeculationDone` | `Func<int, string>` | `—` | Status formatter when speculative finishes while target-only continues racing. |
| `CompareDone` | `Func<int, int, string>` | `—` | Status formatter once both lines finish `(specPasses, targetPasses)`. |
| `Loading` | `string` | `"Loading"` | Status text shown when `Status` is `Loading`. |
| `Error` | `string` | `—` | Fallback error status text when `ErrorText` is empty. |
| `Retry` | `string` | `"Retry"` | Label for the Retry button in `Error` state. |
| `Output` | `string` | `"Output"` | Label for the answer line when `IsComparing` is `false`. |
| `Speculative` | `string` | `"Speculative"` | Label for the speculative answer line when `IsComparing` is `true`. |
| `TargetOnly` | `string` | `"Target only"` | Label for the baseline target-only comparison line. |
| `PassCount` | `Func<int, string>` | `—` | Formatter for the pass counter beneath each output line. |
| `DraftSummary` | `Func<int, int, string>` | `—` | First end-of-run lane summary formatter `(drafted, accepted)`. |
| `PassSummary` | `Func<int, int, string>` | `—` | Second end-of-run lane summary formatter `(passes, tokens)`. |
| `Speedup` | `string` | `"Speedup"` | Label for the speedup statistic readout. |

### `SpeculativeDecodingStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Normal interactive state ready for playback or replay. |
| `Loading` | `1` | Dimmed lanes with shimmering status spinner waiting for recorded data. |
| `Error` | `2` | Error state displaying `ErrorText` and an optional Retry button. |
| `Running` | `3` | Backwards-compatible alias treated identically to `Ready`. |
| `Completed` | `4` | Backwards-compatible alias treated identically to `Ready`. |

## Related

- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token routing inside a single forward pass.
- [Prompt cache](/arc/prompt-cache): Prefix KV-cache hit/miss cost and first-token latency savings.
- [Agent loop](/arc/agent-loop): Iterative observe-think-act-verify execution cycle.
- [Reasoning tree](/arc/reasoning-tree): Tree-of-thought beam search with scoring and pruning.
- [Line chart](/arc/line-chart): Plot real measured server latency or throughput over time.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/SpeculativeDecoding.cs`
- NuGet package: `AwAUI.Arc.Special`
