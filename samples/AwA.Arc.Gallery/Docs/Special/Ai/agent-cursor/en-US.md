---
title: "Agent cursor"
summary: "Live collaborative AI agent cursor with action badge."
---

<Demo name="Autonomous collaborative AI cursor" />

## When to use

`AgentCursor` — Live collaborative AI agent cursor with action badge.

- Use when you need live collaborative AI agent cursor with action badge.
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

### Interactive Take-over, Pause & Async Run host

Wire your own async Run delegate and inspect live phase transitions, Pause/Resume, direct Take-over editing, and Accept/Undo callbacks in real time.

<Demo name="Interactive Take-over, Pause & Async Run host" />

### Compact responsive card (< 480 px)

Below 480 px width, document padding tightens automatically and the floating review bar drops the agent attribution ('3 changes' instead of '3 changes by Claude Opus 5.5') with zero DOM rebuilds.

<Demo name="Compact responsive card (< 480 px)" />

## Anatomy and states

Use AgentCursor whenever an AI agent edits structured prose alongside a human collaborator so users can follow every rewrite, insertion, and typo fix spatially, take over at any moment, and accept or revert as one atomic review.

`AgentCursor` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Retained document surface (AgentCursorDocumentEngine) with title, meta, headings and paragraphs, bounce-free 0.24 s height springs, rounded per-line drag-selection sweep & change tints, quadratic-bezier wavy typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret, and direct click-to-take-over live keyboard editing.
- Card-spanning multiplayer cursor overlay (AgentCursorOverlayEngine) with quadratic Bezier arc flights, velocity-preserving spring follow, teammate idle drift, presence scale/fade out of the header avatar, luminance-adaptive pill tags, and automatic right-edge left-flip.
- Floating bottom review bar rising 8 px over 200 ms with Undo & Accept changes, compact < 480 px mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Retained document surface (AgentCursorDocumentEngine) with title, meta, headings and paragraphs, bounce-free 0.24 s height springs, rounded per-line drag-selection sweep & change tints, quadratic-bezier wavy typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret, and direct click-to-take-over live keyboard editing.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-busy`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Retained document surface (AgentCursorDocumentEngine) with title, meta, headings and paragraphs, bounce-free 0.24 s height springs, rounded per-line drag-selection sweep & change tints, quadratic-bezier wavy typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret, and direct click-to-take-over live keyboard editing.

## API reference

Public properties and callbacks on `AgentCursor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Agent` | `AgentCursorAgent?` | `null` | Agent identity (name, 24×24 SVG mark, cursor/tint color). Null uses the simulation's agent. |
| `AgentName` | `string` | `"Claude Opus 5.5"` | Display name of the agent (backward-compatible string property; overrides Agent name if explicitly set). |
| `AutoPlay` | `bool` | `true` | Starts the run automatically on mount; when false, the header offers an Ask button. |
| `Collaborator` | `AgentCursorCollaborator?` | `null` | Human collaborator shown as a second cursor with initials and first name. |
| `CollaboratorName` | `string` | `"Maya Ortiz"` | Display name of the collaborator (backward-compatible string property). |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override for responsive testing. |
| `IsCollaboratorVisible` | `bool` | `true` | Whether the collaborator cursor and avatar are shown. |
| `IsSimulated` | `bool?` | `null` | Appends "Simulated, nothing was saved" to announcements. Null follows PlayingSimulation. |
| `Labels` | `AgentCursorLabels` | `AgentCursorLabels` | Label and localization strings consumed by the component. |
| `Loop` | `bool?` | `null` | Replays the run after the teammate accepts in Full motion. Null loops only while a Simulation plays. |
| `Meta` | `string?` | `"Maya Ortiz · Target date Nov 14"` | Muted line under the title (owner / target date). Null uses the simulation's meta line. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `ShowPlaybackControls` | `bool` | `true` | Shows interactive Pause/Resume and Take over controls in the header. |
| `Simulation` | `AgentCursorSimulation?` | `CreateDefault()` | Built-in looping demo session; set to null for an empty document. |
| `Speed` | `double` | `1` | Playback speed multiplier for cursor travel, streaming and pauses (must be > 0). |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `null (simulated)` | Document blocks (Title, Heading, Paragraph) with stable IDs. App data wins over Simulation. |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `null (simulated)` | Ordered edits (Rewrite, Insert, Fix) played by the cursor; ignored when Run is set. |
| `OnAccepted` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | Raised with the edited document blocks when changes are accepted. |
| `OnDocumentEdited` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | Raised when the user edits document text directly in Take-over mode. |
| `OnPhaseChanged` | `Action<AgentCursorPhase>?` | `null` | Raised when Phase changes (backward-compatible callback). |
| `OnPhaseTransition` | `Action<AgentCursorPhaseChange>?` | `null` | Raised with both old and new phases when Phase changes (1:1 AwA.Arc PhaseChanged). |
| `OnReady` | `Action<AgentCursor>?` | `null` | Raised once after mount with the mounted component instance. |
| `OnUndone` | `Action?` | `null` | Raised when changes are undone (backward-compatible callback). |
| `OnUndoneDocument` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | Raised with the restored document blocks when changes are undone (1:1 AwA.Arc Undone). |
| `Run` | `Func<CancellationToken, Task<IReadOnlyList<AgentCursorEdit>>>?` | `null` | Async edit fetcher cancelled automatically on Stop; failures show Retry. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveLoop` | `bool` | `not extracted` | Read-only effective loop state exposed by the component. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `not extracted` | Read-only effective motion level state exposed by the component. |
| `EffectiveSimulated` | `bool` | `not extracted` | Read-only effective simulated state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsPaused` | `bool` | `not extracted` | Read-only is paused state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `IsReviewBarShown` | `bool` | `not extracted` | Read-only is review bar shown state exposed by the component. |
| `IsTakenOver` | `bool` | `not extracted` | Read-only is taken over state exposed by the component. |
| `PendingChanges` | `int` | `not extracted` | Read-only pending changes state exposed by the component. |
| `Phase` | `AgentCursorPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `PlayingSimulation` | `AgentCursorSimulation?` | `not extracted` | Read-only playing simulation state exposed by the component. |
| `StatusShimmers` | `bool` | `not extracted` | Read-only status shimmers state exposed by the component. |
| `StatusText` | `string` | `not extracted` | Read-only status text state exposed by the component. |
| `TeammateShown` | `bool` | `not extracted` | Read-only teammate shown state exposed by the component. |

## Supporting types

### `AgentCursorAgent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `AgentCursorBlock` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Kind` | `AgentCursorBlockKind` | `—` | Structured data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |

### `AgentCursorBlockKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Title` | `0` | The document's title. |
| `Heading` | `1` | A section heading. |
| `Paragraph` | `2` | A paragraph of body text. |

### `AgentCursorCollaborator` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `AgentCursorEdit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `BlockId` | `string` | `—` | Text data supplied by the consuming application. |
| `Kind` | `AgentCursorEditKind` | `—` | Structured data supplied by the consuming application. |
| `NewText` | `string` | `—` | Text data supplied by the consuming application. |
| `Note` | `string?` | `—` | Text data supplied by the consuming application. |
| `InsertKind` | `AgentCursorBlockKind` | `—` | What an inserted block is (a paragraph by default). |
| `NewBlockId` | `string?` | `—` | The id of an inserted block; one is made up when empty. |
| `Word` | `string?` | `—` | The exact word a fix replaces (the first whole-word match in the block). |
| `Replacement` | `string?` | `—` | The word a fix puts in its place. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |

### `AgentCursorEditKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rewrite` | `0` | Selects a block and streams in new text for it. |
| `Insert` | `1` | Adds a new block after another one. |
| `Fix` | `2` | Replaces one word inside a block, flagged with a wavy underline first. |

### `AgentCursorLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Agent` | `string` | `—` | The agent's name when the agent has none (on its cursor and in the statuses). |
| `Idle` | `Func<string, string>` | `—` | The status before a run, from the agent's name: "Agent can edit this doc". |
| `Reading` | `Func<string, string>` | `—` | The status while the agent reads, from its name: "Agent is reading". |
| `Rewriting` | `string` | `—` | The status of a rewrite with no description of its own. |
| `AddingHeading` | `string` | `—` | The status of an inserted heading with no description of its own. |
| `AddingParagraph` | `string` | `—` | The status of an inserted paragraph with no description of its own. |
| `FixingTypo` | `string` | `—` | The status of a fix with no description of its own. |
| `Ready` | `Func<int, string>` | `—` | The status once the edits are done, from their count: "3 edits ready". |
| `Accepted` | `string` | `—` | The status after the changes were accepted. |
| `AcceptedBy` | `Func<string, string>` | `—` | The status after the collaborator accepted the changes, from their first name: "Maya accepted the changes". |
| `Reverted` | `string` | `—` | The status after the changes were undone. |
| `Stopped` | `string` | `—` | The status after Stop. |
| `Paused` | `string` | `—` | The status while paused by the user. |
| `TakenOver` | `string` | `—` | The status while the user has taken over live editing. |
| `Empty` | `string` | `—` | The status when the agent had nothing to change. |
| `Error` | `string` | `—` | The status when the edits could not be fetched. |
| `Changes` | `Func<int, string>` | `—` | The review bar's count: "3 changes". |
| `By` | `Func<string, string>` | `—` | What follows the count in the review bar on a wide card, from the agent's name: "by Agent". |
| `Undo` | `string` | `—` | The review bar's Undo button. |
| `Accept` | `string` | `—` | The review bar's Accept button. |

### `AgentCursorPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Nothing has run yet; with AutoPlay off the header offers Ask. |
| `Thinking` | `1` | The agent's cursor has left its avatar and reads the document (and fetches the edits). |
| `Editing` | `2` | The agent is making its edits one by one. |
| `Review` | `3` | The edits are done and stay tinted until someone accepts or undoes them from the review bar. |
| `Accepted` | `4` | Someone accepted the changes. |
| `Undone` | `5` | Someone undid the changes; the document is back to where it was. |
| `Stopped` | `6` | Someone pressed Stop; finished edits stay for review. |
| `Empty` | `7` | The agent had no edits to make. |
| `Error` | `8` | Fetching the edits failed; the header offers Retry. |
| `Reverted` | `5` | Alias for Undone matching official `AwA.Arc.AgentCursorPhase.Reverted`. |

### `AgentCursorPhaseChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldPhase` | `AgentCursorPhase` | `—` | Structured data supplied by the consuming application. |
| `Phase` | `AgentCursorPhase` | `—` | Structured data supplied by the consuming application. |

### `AgentCursorSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `—` | The document as title, heading and paragraph blocks with stable ids. |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `—` | The edits the agent makes, in order (rewrite, insert, fix). |
| `Agent` | `AgentCursorAgent?` | `—` | The agent: its name on the cursor, its mark and its color. |
| `Collaborator` | `AgentCursorCollaborator?` | `—` | The teammate who reads along and accepts when the session loops. |
| `Meta` | `string?` | `—` | A muted line under the title, such as the owner and a target date. |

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
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentCursor.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
