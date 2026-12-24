---
title: "Reasoning block"
summary: "A collapsible chain-of-thought block for AI replies: the header counts seconds while the model thinks with a live 2-line preview below it, then folds to a quiet summary that expands into stepped reasoning on a vertical hairline rail."
---

<Demo name="Live streaming chain-of-thought" />

## When to use

`ReasoningBlock` renders the "thinking" trace above or inside an AI reply. While the model is thinking, a shimmering `"Thinking"` label counts elapsed seconds and the newest words stream into a fixed-height two-line preview underneath. Once settled, the block folds to `"Thought for 7s"` with a chevron—or expands on a vertical hairline rail with step headings, a `"Done"` / `"Stopped"` footer, and a Copy → Check morph button—keeping the final answer as the primary focus while keeping reasoning one click away.

- **Reasoning-capable chat replies**: show live thinking progress above the assistant's answer without pushing the answer off screen.
- **Agent execution logs**: reveal how each turn worked through constraints, tool findings, or edge cases.
- **Restoring conversation history**: render past turns collapsed with their recorded thinking duration (`Elapsed` / `ElapsedSeconds`).
- **Audit and review screens**: let operators inspect structured `Steps` or Markdown-formatted `Reasoning` on demand.

## When not to use

- **Structured tool calls with arguments and outputs**: use [Tool call](/arc/tool-call); `ReasoningBlock` displays prose steps, not tool payloads.
- **Editable multi-step execution checklists**: use [Agent plan](/arc/agent-plan) when the user can inspect, reorder, or approve planned tasks.
- **Minimal single-line busy indicators** without underlying thoughts to expand: use [Text shimmer](/arc/text-shimmer) or [Agent status](/arc/agent-status).
- **Private scratchpad text not intended for end users**: only pass reasoning you want people to read.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and agent controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Set `Status` (`Thinking`, `Done`, `Stopped`, `Error`, or `Idle`) and stream a single growing `Reasoning` string (blank lines split paragraphs, and `**Heading**` or `## Heading` lines start new steps—unfinished streaming headings are held back until closed so raw asterisks never flash). Alternatively, pass structured `Steps` directly. With `AutoPlay="false"` and no data, the block renders `"Thought process"` with nothing to expand.

```xml
@using AwA.Arc.Special.Ai

<ReasoningBlock Status="ReasoningStatus.Done"
                Elapsed="TimeSpan.FromSeconds(7)"
                AllowsStop="true"
                Steps="@_steps"
                OnCopied="@(text => LogCopied(text))" />
```

```csharp
// Streaming live from your model:
var block = new ReasoningBlock
{
    Status = ReasoningStatus.Thinking,
    AllowsStop = true,
    OnStop = () =>
    {
        _cts.Cancel();
        block.Status = ReasoningStatus.Stopped;
    },
    OnRetry = () => RestartTurn(),
};

// As tokens arrive:
block.Reasoning = accumulatedThinking;

// When the final answer starts:
block.Status = ReasoningStatus.Done;
```

### Anatomy

1. **Head row (`44 px`)**: full-width toggle button containing the 18 px mark (`Sparkles` in Accent or `CircleAlert` in Danger on `Error`), shimmering/crossfading label (`"Thinking"`, `"Thought"`, `"Thought process"`, `"Stopped"`, `"Thinking interrupted"`), tabular duration (`"for 7s"`, `"after 4s"`), inline `Stop` / `Retry` / optional `Replay` pill actions, and a 16 px rotating chevron.
2. **Live preview (`40 px` while thinking and collapsed)**: bottom-aligned two-line window showing the latest streaming words with 140 ms chunk fades and smooth line-wrap glide.
3. **Expanded rail body**: 16 px vertical 1 px hairline rail with 7 px hollow dots, medium headings, multi-paragraph secondary prose, and inline `ErrorText` at the tail when failed.
4. **Footer (`32 px` on `Done` / `Stopped`)**: status icon + label (`"Done"` or `"Stopped"`) and a Copy → Check morph button (1.9 s hold) that copies plain-text reasoning.

### Settled multi-step rail & footer

Expanded finished blocks render the vertical hairline rail with hollow dots aligned to the first and last step centers, wrapped secondary prose under each heading, and the 32 px footer with a one-click Copy → Check action.

<Demo name="Settled multi-step rail & footer" />

### Stopped, Error & Empty states

Setting `Status` to `ReasoningStatus.Stopped` preserves partial reasoning with `"Stopped after 4s"` and a square mark; `ReasoningStatus.Error` switches the mark to Danger `CircleAlert`, shows `Retry`, and appends `ErrorText` inline without a footer; setting `AutoPlay="false"` with no `Steps`, `Reasoning`, or `Elapsed` renders `"Thought process"` with no toggle drawer.

<Demo name="Stopped, Error & Empty states" />

### Plain inline variant & localization

Use `Variant="ReasoningBlockVariant.Plain"` to drop the card border and side padding so the block sits flush inside an assistant chat bubble, and replace `Labels` (`ReasoningBlockLabels`) to localize every head status, duration formatter (`Duration`, `After`), footer word, and screen-reader phrase.

<Demo name="Plain inline variant & localization" />

### Simulation, AutoCollapse, and design tokens

For prototypes or previews, attach a `ReasoningBlockSimulation` (or leave `AutoPlay="true"` with no own data) to stream three words every 45 ms and call `simulation.Restart()` to replay. Enable `AutoCollapse="true"` to fold an expanded drawer automatically after `AutoCollapseDelay` (`450 ms`) once thinking finishes.

`ReasoningBlock` uses `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`, plus `Class` and `Rest`.

## Motion

All head swaps, shimmers, preview line glides, body height springs, and Copy → Check morphs run on one `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| `"Thinking"` label | Smooth shimmer pass every 1.8 s | Static label | Static label |
| Head label swap (`"Thinking"` → `"Thought"`) | Lift crossfade (100 ms out / 160 ms in + 2 px rise) | 130 ms crossfade | Instant snap |
| 2-line preview appear / wrap | 0.26 s height spring + 0.24 s line-wrap upward glide + 140 ms chunk fades | Instant snap | Instant snap |
| Expanded steps rail | 0.26 s critically damped settle spring + per-step fades | Instant snap | Instant snap |
| Chevron & Copy morph | Spring rotation & 1.9 s Copy → Check morph | Instant swap | Instant swap |

## Accessibility and keyboard

- **Expanded toggle button**: the 44 px head button reports `aria-expanded` and reads label + duration + action (`"Thought for 7s, Show reasoning"`).
- **Non-color state indicators**: `Stopped` and `Error` pair distinct icons (`Square` / `CircleAlert`) with clear labels (`"Stopped after 4s"`, `"Thinking interrupted"`).
- **Live announcements**: polite `aria-live` updates announce status transitions, `"Copied"`, and failure states without interrupting ongoing reading.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves to the 44 px head toggle button, inline `Stop` / `Retry` / `Replay` pills when present, and the footer Copy button when expanded. |
| `Enter` / `Space` | Expands or collapses the reasoning rail from the head button, or activates `Stop`, `Retry`, `Replay`, or `Copy`. |

## API reference

Public properties and callbacks on `ReasoningBlock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsStop` | `bool` | `true` | Displays the `Stop` pill button while thinking and invokes `OnStop`. |
| `AutoCollapse` | `bool` | `false` | When true, automatically collapses an expanded drawer after `AutoCollapseDelay` once thinking finishes. |
| `AutoCollapseDelay` | `TimeSpan` | `450 ms` | Delay before `AutoCollapse` folds a settled drawer. |
| `AutoPlay` | `bool` | `true` | Automatically streams the built-in 4-step simulation on mount when `Status`, `Simulation`, `Steps`, `Reasoning`, and `Elapsed` are unset; set `false` for empty state. |
| `Elapsed` | `TimeSpan?` | `null` | Explicit elapsed thinking duration; `null` counts live while thinking and preserves the final count. |
| `ElapsedSeconds` | `double?` | `null` | Explicit elapsed thinking duration in seconds (alias for `Elapsed`). |
| `ErrorText` | `string?` | `null` | Reason text rendered at the end of the body when `Status` is `Error`. |
| `IsExpanded` | `bool` | `false` | Controls whether the full reasoning rail body is expanded. |
| `Labels` | `ReasoningBlockLabels` | `Default` | All visible copy, duration formatters, and screen-reader labels. |
| `Mark` | `SvgDocument?` | `null` | Optional 18 px mark icon at the left of the head (defaults to `Sparkles`). |
| `MarkColor` | `Color?` | `null` | Optional custom color for `Mark` (defaults to theme `Accent`, switching to `Danger` on `Error`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Reasoning` | `string?` | `null` | Single growing reasoning string; blank lines split paragraphs and `**Heading**` / `## Heading` start steps. |
| `ShowReplay` | `bool` | `false` | Optionally shows a `Replay` pill button in the head once settled. |
| `Simulation` | `ReasoningBlockSimulation?` | `null` | Deterministic 3 words / 45 ms playback simulation when the block has no own data. |
| `Status` | `ReasoningStatus?` | `null` | Explicit lifecycle state (`Idle`, `Thinking`, `Done`, `Stopped`, or `Error`). |
| `Variant` | `ReasoningBlockVariant` | `Card` | Visual chrome density: `Card` (16 px surface), `Plain` (flush inline), or `Minimal`. |
| `Steps` | `IReadOnlyList<ReasoningStep>?` | `null` | Structured chain-of-thought steps rendered on the 16 px vertical hairline rail. |
| `OnCopied` | `Action<string>?` | `null` | Invoked when the user copies the plain-text reasoning from the footer. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Invoked when the drawer expands or collapses. |
| `OnReady` | `Action<ReasoningBlock>?` | `null` | Invoked once on mount with this component instance. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks `Retry` or `Replay`. |
| `OnStop` | `Action?` | `null` | Invoked when the user clicks `Stop` while thinking. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSimulation` | `ReasoningBlockSimulation?` | `null` | Read-only active simulation driving the block, or `null` when showing own data / empty state. |
| `DisplayedLabel` | `string` | `"Thought process"` | Read-only primary head word (`"Thinking"`, `"Thought"`, `"Thought process"`, `"Stopped"`, `"Thinking interrupted"`, or `"Reasoning ready"`). |
| `DisplayedSeconds` | `long?` | `null` | Read-only whole seconds shown in the head, or `null` when no duration is known. |
| `DisplayedStatus` | `ReasoningStatus` | `Done` | Read-only resolved status currently rendered by the block. |
| `DisplayedTime` | `string` | `""` | Read-only duration phrase after the head word, or empty when hidden. |
| `HasOwnData` | `bool` | `false` | Read-only flag indicating whether `Steps`, `Reasoning`, `Status`, or `Elapsed` is explicitly set. |
| `IsSimulating` | `bool` | `false` | Read-only flag indicating whether a simulation is actively driving the block. |
| `ToggleAccessibleName` | `string` | `Derived` | Read-only accessible name of the head toggle button. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring heights, shimmering thinking label, chunk fades, and lift crossfades. |
| `Reduced` | `1` | Reduced motion: quick crossfades without shimmer, height springs, or line glides. |
| `Off` | `2` | Motion disabled: panels, labels, and chevrons snap immediately. |

### `ReasoningBlockLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Thinking` | `string` | `—` | Head label while the model is thinking. |
| `Thought` | `string` | `—` | Head label once finished with a known duration (`"Thought for 7s"`). |
| `ThoughtProcess` | `string` | `—` | Head label for a finished or empty block without duration. |
| `Stopped` | `string` | `—` | Head label when stopped by the user (`"Stopped after 4s"`). |
| `Interrupted` | `string` | `—` | Head label when thinking failed. |
| `Ready` | `string` | `—` | Head label when `Status` is explicitly `Idle`. |
| `Duration` | `Func<long, string>` | `—` | Formatter for elapsed phrase after `Thinking`/`Thought` (`"for 7s"`, `"for 1m 5s"`). |
| `After` | `Func<long, string>` | `—` | Formatter for elapsed phrase after `Stopped` (`"after 4s"`). |
| `Done` | `string` | `—` | Footer status text on a finished block. |
| `StoppedStatus` | `string` | `—` | Footer status text on a stopped block. |
| `Stop` | `string` | `—` | Label of the `Stop` pill button while thinking. |
| `Retry` | `string` | `—` | Label of the `Retry` pill button when failed. |
| `Replay` | `string` | `—` | Label of the optional `Replay` pill button when settled. |
| `CopyReasoning` | `string` | `—` | Accessible name of the footer Copy button. |
| `Copied` | `string` | `—` | Screen-reader announcement after copying succeeds. |
| `CopyFailed` | `string` | `—` | Screen-reader announcement when copying fails. |
| `Show` | `string` | `—` | Accessible action suffix on the head toggle when collapsed. |
| `Hide` | `string` | `—` | Accessible action suffix on the head toggle when expanded. |
| `ErrorFallback` | `string` | `—` | Fallback error message rendered when `ErrorText` is empty. |

### `ReasoningBlockSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reasoning` | `string?` | `—` | Source reasoning script streamed 3 words every 45 ms (supports blank-line paragraphs and `**Heading**` / `## Heading`). |
| `Status` | `ReasoningStatus` | `—` | Current playback status of the simulation. |
| `Text` | `string` | `—` | Partial reasoning text revealed up to the current playback step. |
| `Elapsed` | `TimeSpan` | `—` | Simulated thinking duration accumulated during playback. |
| `HasStarted` | `bool` | `—` | True once simulation playback has started. |
| `IsPlaying` | `bool` | `—` | True while words are actively streaming. |

### `ReasoningBlockVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | Bordered surface card (16 px corner radius, 1 px border). |
| `Minimal` | `1` | Quiet tinted inline panel styling. |
| `Plain` | `2` | Borderless with zero side padding, sitting flush inside a message bubble. |

### `ReasoningStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Idle state before thinking begins. |
| `Thinking` | `1` | Active thinking: label shimmers, seconds increment, and preview streams. |
| `Done` | `2` | Finished: `"Thought for 7s"` with full rail behind the toggle and Copy footer. |
| `Error` | `3` | Failed: `"Thinking interrupted"` with `Retry` and inline `ErrorText`. |
| `Stopped` | `4` | User aborted: `"Stopped after 4s"` preserving streamed reasoning so far. |

### `ReasoningStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string?` | `—` | Short step heading rendered in medium weight beside the rail dot. |
| `Text` | `string?` | `—` | Step prose body (supports multi-paragraph text). |
| `HasHeading` | `bool` | `—` | True when `Heading` is non-empty. |

## Related

- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and output card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency, and tokens.
- [Text shimmer](/arc/text-shimmer): Lightweight shimmering status label for simple busy states.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/ReasoningBlock.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
