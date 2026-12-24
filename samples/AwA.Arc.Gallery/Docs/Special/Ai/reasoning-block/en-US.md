---
title: "Reasoning block"
summary: "Collapsible chain-of-thought reasoning disclosure block."
---

<Demo name="Live streaming chain-of-thought" />

## When to use

`ReasoningBlock` — Collapsible chain-of-thought reasoning disclosure block.

- Use when you need collapsible chain-of-thought reasoning disclosure block.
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

### Settled multi-step rail & footer

Expanded finished block showing the 16 px vertical hairline rail with 7 px hollow dots (first line starts at the dot center, last ends at the dot center), medium headings over wrapped secondary prose, and the 32 px Done footer with an icon-only Copy → Check button.

<Demo name="Settled multi-step rail & footer" />

### Stopped, Error & Empty states

Every lifecycle outcome matches AwA.Arc: Stopped preserves partial reasoning with "Stopped after 4s" and a square status mark; Error swaps the sparkle for a Danger alert glyph with Retry and inline reason text (no footer); an empty block reads "Thought process" with nothing to expand.

<Demo name="Stopped, Error & Empty states" />

### Plain inline variant & localization

ReasoningBlockVariant.Plain drops the card border and side padding to sit flush inside an assistant reply bubble, and ReasoningBlockLabels replaces every visible word and duration formatter.

<Demo name="Plain inline variant & localization" />

## Anatomy and states

1:1 fidelity Arc collapsible chain-of-thought ReasoningBlock built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

`ReasoningBlock` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Collapsible AI reasoning / chain-of-thought block engineered on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Head row (44 px): 18 px mark (`Sparkles` in Accent / `CircleAlert` in Danger on Error), `ToolCallTextEngine` shimmering label with Lift swap (`"Thinking"` → `"Thought"` / `"Thought process"` / `"Stopped"` / `"Thinking interrupted"`), live tabular duration (`"for 7s"`, `"for 1m 5s"`, `"after 4s"`), inline pill Stop / Retry / optional Replay actions, and 16 px spring-rotating chevron.
- Live 2-line streaming preview while thinking and collapsed: fixed 40 px bottom-aligned box with 0.24 s bounce-free line-wrap upward glide and smooth 140 ms per-chunk fade-in.
- Expanded reasoning body on a 0.26 s critically damped settle spring: vertical 1 px hairline rail with 7 px hollow dots, step headings + multi-paragraph text with per-step and per-chunk fade-in, inline Error reason, and 32 px Done/Stopped footer with morphing Copy → Check button (1.9 s hold).
- 100% backward compatible with legacy `AwA.Arc.Special.Ai.ReasoningBlock` APIs, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ReasoningBlock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsStop` | `bool` | `true` | Displays the Stop pill button while thinking and invokes OnStop. |
| `AutoCollapse` | `bool` | `false` | When true, automatically collapses an expanded drawer after AutoCollapseDelay once thinking finishes. |
| `AutoCollapseDelay` | `TimeSpan` | `TimeSpan` | Delay before AutoCollapse folds a settled drawer (defaults to 450 ms). |
| `AutoPlay` | `bool` | `true` | Automatically streams the built-in 4-step simulation on mount when Status, Simulation, Steps, Reasoning, and Elapsed are all unset. Set to `false` to display the exact `AwA.Arc` empty state (`"Thought process"`). |
| `Elapsed` | `TimeSpan?` | `null` | Explicit elapsed thinking duration (`TimeSpan`); null counts live while thinking and keeps the count after. |
| `ElapsedSeconds` | `double?` | `null` | Explicit elapsed thinking duration in seconds (backward-compatible alias for Elapsed). |
| `ErrorText` | `string?` | `null` | Reason text rendered at the end of the body when Status is Error. |
| `IsExpanded` | `bool` | `false` | Controls whether the full reasoning rail body is expanded. |
| `Labels` | `ReasoningBlockLabels` | `Default` | All visible copy, duration formatters, and screen-reader labels. |
| `Mark` | `SvgDocument?` | `null` | The 18 px mark icon at the left of the head (defaults to Sparkles). |
| `MarkColor` | `Color?` | `null` | Optional custom color for Mark (defaults to theme `Accent`, switching to `Danger` on Error). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance Full / Reduced / Off motion compliance override. |
| `Reasoning` | `string?` | `null` | Single growing reasoning string; blank lines split paragraphs and **Heading** / ## Heading start steps. |
| `ShowReplay` | `bool` | `false` | Optionally shows a Replay pill button in the head once settled. |
| `Simulation` | `ReasoningBlockSimulation?` | `null` | Deterministic 3 words / 45 ms playback simulation when the block has no own data. |
| `Status` | `ReasoningStatus?` | `null (auto/Done)` | Explicit lifecycle state: Idle, Thinking, Done, Stopped, or Error. |
| `Variant` | `ReasoningBlockVariant` | `Card` | Visual chrome density: Card (16 px surface), Plain (flush inline), or Minimal. |
| `Steps` | `IReadOnlyList<ReasoningStep>?` | `null` | Structured chain-of-thought steps rendered on the 16 px vertical hairline rail. |
| `OnCopied` | `Action<string>?` | `null` | Invoked when the user copies the plain-text reasoning from the footer. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Invoked when the drawer expands or collapses. |
| `OnReady` | `Action<ReasoningBlock>?` | `null` | Invoked once on mount with this component instance. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks Retry or Replay. |
| `OnStop` | `Action?` | `null` | Invoked when the user clicks Stop while thinking. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSimulation` | `ReasoningBlockSimulation?` | `not extracted` | The simulation currently driving the block, or null when showing own data / empty state. |
| `DisplayedLabel` | `string` | `not extracted` | The primary head word ("Thinking", "Thought", "Thought process", "Stopped", "Thinking interrupted", or "Reasoning ready"). |
| `DisplayedSeconds` | `long?` | `not extracted` | Whole seconds shown in the head, or null when no duration is known. |
| `DisplayedStatus` | `ReasoningStatus` | `not extracted` | Read-only displayed status state exposed by the component. |
| `DisplayedTime` | `string` | `not extracted` | The duration phrase after the head word, or empty when hidden. |
| `HasOwnData` | `bool` | `not extracted` | Read-only has own data state exposed by the component. |
| `IsSimulating` | `bool` | `not extracted` | Read-only is simulating state exposed by the component. |
| `ToggleAccessibleName` | `string` | `not extracted` | Accessible name of the head toggle button. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ReasoningBlockLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Thinking` | `string` | `—` | The head label while the model thinks. |
| `Thought` | `string` | `—` | The head label once thinking finishes with a known duration ("Thought for 7s"). |
| `ThoughtProcess` | `string` | `—` | The head label of a finished block whose duration is not known. |
| `Stopped` | `string` | `—` | The head label when the user stopped thinking ("Stopped after 4s"). |
| `Interrupted` | `string` | `—` | The head label when thinking failed. |
| `Ready` | `string` | `—` | The head label when status is explicitly Idle. |
| `Duration` | `Func<long, string>` | `—` | The time phrase after "Thinking" and "Thought", from whole seconds: "for 7s", "for 1m 5s". |
| `After` | `Func<long, string>` | `—` | The time phrase after "Stopped", from whole seconds: "after 4s". |
| `Done` | `string` | `—` | The footer status text of a finished block. |
| `StoppedStatus` | `string` | `—` | The footer status text of a stopped block. |
| `Stop` | `string` | `—` | The Stop button label while thinking. |
| `Retry` | `string` | `—` | The Retry button label when failed. |
| `Replay` | `string` | `—` | The optional Replay button label when settled. |
| `CopyReasoning` | `string` | `—` | The accessible name of the footer Copy button. |
| `Copied` | `string` | `—` | Screen-reader announcement after copying succeeds. |
| `CopyFailed` | `string` | `—` | Screen-reader announcement when copying fails. |
| `Show` | `string` | `—` | The accessible action phrase on the head button when collapsed. |
| `Hide` | `string` | `—` | The accessible action phrase on the head button when expanded. |
| `ErrorFallback` | `string` | `—` | Fallback error message when ErrorText is empty. |

### `ReasoningBlockSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reasoning` | `string?` | `—` | The whole reasoning to stream, formatted as Reasoning reads it (blank lines split paragraphs, `**Heading**` or `## Heading` starts a step). Changes take effect the next time Restart is called. |
| `Status` | `ReasoningStatus` | `—` | Structured data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Elapsed` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |
| `HasStarted` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsPlaying` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ReasoningBlockVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | A quiet bordered surface card (16 px radius, 1 px border). |
| `Minimal` | `1` | Quiet tinted inline panel styling (backward-compatible variant). |
| `Plain` | `2` | No border and no side padding, sitting flush inside a message bubble (1:1 AwA.Arc Plain). |

### `ReasoningStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Idle / ready before thinking starts (backward-compatible state). |
| `Thinking` | `1` | The model is thinking: the label shimmers, the seconds count, and the latest reasoning streams. |
| `Done` | `2` | The model has finished: "Thought for 7s", with the full reasoning behind the toggle. |
| `Error` | `3` | The thinking failed: "Thinking interrupted", with Retry and the reason at the end of the reasoning. |
| `Stopped` | `4` | The user stopped thinking: "Stopped after 4s", preserving what streamed so far. |

### `ReasoningStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string?` | `—` | Text data supplied by the consuming application. |
| `Text` | `string?` | `—` | Text data supplied by the consuming application. |
| `HasHeading` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/ReasoningBlock.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
