---
title: "Speculative decoding"
summary: "Draft vs. verifier parallel verification laser beam speculative decoding diagram."
---

<Demo name="SpeculativeDecoding" />

## When to use

`SpeculativeDecoding` — Draft vs. verifier parallel verification laser beam speculative decoding diagram.

- Use when you need draft vs. verifier parallel verification laser beam speculative decoding diagram.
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

`SpeculativeDecoding` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated explainer of speculative decoding ported 1:1 from official `AwA.Arc`.
- Accepted guesses earn a check and fly along a critically damped spring into the pre-laid-out answer, the first rejected guess is struck through and replaced by the target's own token, guesses after it fade, and a full-accept round earns a target bonus token.
- All continuous animation paints natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SpeculativeDecoding`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Shows the playback icon buttons in the header (default true). |
| `AutoPlay` | `bool` | `true` | Plays automatically on mount under Full motion (default true). Under Reduced/Off motion waits for Play. |
| `CardWidthHint` | `float?` | `null` | Optional initial width hint (e.g. 380 for narrow previews) to avoid initial breakpoint jump. |
| `DraftCost` | `double` | `0.1` | Cost of one draft token as a share of one target pass, 0..1 (default 0.1). |
| `DraftDetail` | `string?` | `"Small, fast"` | Detail under the draft lane's name (default `"Small, fast"`). |
| `DraftLabel` | `string?` | `"Draft model"` | Name of the draft lane (default `"Draft model"`). |
| `DraftLength` | `int` | `4` | Tokens proposed by the draft model per round, 2 to 8 (default 4). |
| `ErrorText` | `string?` | `null` | Error message when Status is Error. |
| `IsComparing` | `bool` | `false` | Shows the target-only line and races it on the same clock (default false). |
| `Labels` | `SpeculativeDecodingLabels` | `SpeculativeDecodingLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (e.g. for Reduced motion showcases and tests). |
| `PassDuration` | `TimeSpan` | `TimeSpan` | Wall duration of one target pass (default 640 ms, clamped 50 ms..10 s). |
| `Seed` | `int` | `25` | Deterministic seed for simulated guesses (default Seed = 25). |
| `Speed` | `double` | `1` | Playback speed multiplier (default 1.0). |
| `Status` | `SpeculativeDecodingStatus` | `SpeculativeDecodingStatus.Ready` | Card status: Ready (default), Loading (dimmed lanes + shimmer), or Error (error status + optional Retry). |
| `TargetDetail` | `string?` | `"Large"` | Detail under the target lane's name (default `"Large"`). |
| `TargetLabel` | `string?` | `"Target model"` | Name of the target lane (default `"Target model"`). |
| `Title` | `string` | `"Speculative decoding"` | Card heading (default `"Speculative decoding"`). |
| `Rounds` | `IReadOnlyList<DecodeRound>?` | `null` | Recorded rounds to replay instead of simulating; non-empty hides the draft length slider. |
| `Tokens` | `IReadOnlyList<DecodeToken>?` | `null` | Answer tokens for a simulated run; null/empty uses Tokens. |
| `OnComparingChanged` | `Action<bool>?` | `null` | Callback invoked when the compare switch changes via UI or SetComparing. |
| `OnCompleted` | `Action<int, int, double>?` | `null` | Backwards-compatible completion callback: `(tokens, passes, speedup)`. |
| `OnDraftLengthChanged` | `Action<int>?` | `null` | Callback invoked when the draft length changes via slider or SetDraftLength. |
| `OnReady` | `Action<SpeculativeDecoding>?` | `null` | Callback invoked once mounted so host demos/tests can drive playback or inspect stats. |
| `OnRetryRequested` | `Action?` | `null` | Callback invoked when the Retry button is clicked in Error state; setting it makes Retry visible. |
| `OnRunCompleted` | `Action<DecodeStats>?` | `null` | Official completion callback delivering full DecodeStats when the speculative run finishes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveDraftLength` | `int` | `not extracted` | Read-only effective draft length state exposed by the component. |
| `EffectiveIsComparing` | `bool` | `not extracted` | Read-only effective is comparing state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | Read-only is narrow state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `IsReplay` | `bool` | `not extracted` | True when replaying recorded Rounds (hides the draft length slider). |
| `LastAnnouncement` | `string` | `not extracted` | Last accessibility announcement text. |
| `PlannedStats` | `DecodeStats?` | `not extracted` | Totals of the entire planned run ( if empty). |
| `Stats` | `DecodeStats?` | `not extracted` | Read-only stats state exposed by the component. |
| `StatusText` | `string` | `not extracted` | Read-only status text state exposed by the component. |
| `StoryTime` | `double` | `not extracted` | Read-only story time state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DecodeRound` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Drafts` | `List<string>` | `—` | The tokens the draft model proposed, in order, each with its leading space. |
| `Accepted` | `int` | `—` | How many drafts the target accepted from the start (clamped to the number of drafts). |
| `TargetToken` | `string` | `—` | The token the target model wrote itself, with its leading space. |

### `DecodeStats` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Passes` | `int` | `—` | Target passes, one per round. |
| `Drafted` | `int` | `—` | Tokens the draft model proposed. |
| `Accepted` | `int` | `—` | How many drafts the target accepted from the start (clamped to the number of drafts). |
| `Tokens` | `int` | `—` | Tokens written into the answer. |
| `Acceptance` | `double` | `—` | The share of drafted tokens that were accepted, 0 to 1 (0 when nothing was drafted). |
| `TokensPerPass` | `double` | `—` | Answer tokens per target pass. |
| `Speedup` | `double` | `—` | How many times faster than the target alone (one token per pass), counting the draft model's time. |

### `DecodeToken` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | The token's text, with its leading space. |
| `Ease` | `double?` | `—` | How likely the draft model guesses this token, 0 to 1; uses DefaultEase (0.9). |
| `Miss` | `string?` | `—` | What the draft model proposes when it misses this token; shows an ellipsis. |
| `WrongGuess` | `string?` | `—` | Backwards-compatible alias for Miss. |

### `SpeculativeDecodingLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Ready` | `Func<int, string>` | `—` | The status line before the run starts; the argument is the draft length. |
| `Drafting` | `Func<int, string>` | `—` | The status line while the draft model proposes; the argument is the number of drafts this round. |
| `Verifying` | `Func<int, string>` | `—` | The status line while the target checks the drafts; the argument is the number of drafts. |
| `LastToken` | `string` | `—` | The status line of a round without drafts (one token left, which the target writes). |
| `Kept` | `Func<int, int, string>` | `—` | The status line after a round kept some guesses; the arguments are the kept and the drafted count. |
| `FirstMissed` | `string` | `—` | The status line after a round whose first guess was rejected. |
| `AllKept` | `Func<int, string>` | `—` | The status line after a round kept every guess; the argument is the number of drafts. |
| `Done` | `Func<int, string>` | `—` | The status line at the end; the argument is the number of target passes. |
| `SpeculationDone` | `Func<int, string>` | `—` | The status line when the speculative line is done and the target-only line still writes. |
| `CompareDone` | `Func<int, int, string>` | `—` | The status line when both lines are done; the arguments are speculative passes and target-only passes. |
| `Loading` | `string` | `—` | The status line while Status is Loading. |
| `Error` | `string` | `—` | The status line in the error state when ErrorText is empty. |
| `Retry` | `string` | `—` | The retry button in the error state. |
| `Output` | `string` | `—` | The name of the answer line. |
| `Speculative` | `string` | `—` | The name of the answer line while the target-only line is shown. |
| `TargetOnly` | `string` | `—` | The name of the target-only line. |
| `PassCount` | `Func<int, string>` | `—` | The pass count under a line's name; the argument is the number of passes. |
| `DraftSummary` | `Func<int, int, string>` | `—` | The first summary line in the lanes at the end; the arguments are the drafted and the accepted count. |
| `PassSummary` | `Func<int, int, string>` | `—` | The second summary line in the lanes at the end; the arguments are the passes and the answer's tokens. |
| `Speedup` | `string` | `—` | How many times faster than the target alone (one token per pass), counting the draft model's time. |

### `SpeculativeDecodingStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | The status line before the run starts; the argument is the draft length. |
| `Loading` | `1` | The status line while Status is Loading. |
| `Error` | `2` | The status line in the error state when ErrorText is empty. |
| `Running` | `3` | Backwards-compatible alias treated identically to Ready. |
| `Completed` | `4` | Backwards-compatible alias treated identically to Ready. |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/SpeculativeDecoding.cs`
- NuGet package: `AwAUI.Arc.Special`
