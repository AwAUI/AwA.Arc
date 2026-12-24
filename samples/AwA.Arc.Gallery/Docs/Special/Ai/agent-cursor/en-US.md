---
title: "Agent cursor"
summary: "A live collaborative document where an AI agent edits like a teammate—its labeled cursor selects, rewrites, inserts, and flags typos while a collaborator reads along, with click-to-take-over editing and a floating Accept/Undo review bar."
---

<Demo name="Autonomous collaborative AI cursor" />

## When to use

`AgentCursor` shows an AI agent editing a structured document the way a colleague would. Its labeled cursor emerges from its avatar in the header, glides across the card along quadratic Bezier arcs, drag-selects a paragraph and streams in a rewrite, inserts a new heading, and flags and fixes a typo—while a human collaborator's cursor reads along. Every change stays tinted in the agent's color until someone accepts or undoes it from a floating review bar, and users can pause playback or click into the document to take over and edit directly at any time.

- **Collaborative AI writing surfaces**: Stream structured rewrites, section insertions, and typo fixes next to human readers with atomic Accept and Undo review.
- **Interactive human-in-the-loop editing**: Let users pause an active agent pass, click directly into any block to take over with live keyboard editing, and hand control back when ready.
- **Async edit-fetching workflows**: Bind `Run` to a backend endpoint so the agent reads the document while waiting and streams returned `AgentCursorEdit` steps on arrival.
- **Product tours and onboarding sections**: Showcase autonomous document editing out of the box using `AgentCursorSimulation` with looping playback and zero backend wiring.

## When not to use

- **Free-form conversational Q&A**: Use [Chat thread](/arc/chat-thread) or [AI chat](/arc/ai-chat) when interaction is turn-based dialogue rather than in-place document edits.
- **Full-featured rich-text document authoring**: Use [Rich text editor](/arc/rich-text-editor) for full formatting toolbars and arbitrary multi-page editing; `AgentCursor` is designed for focused excerpts of five to ten blocks.
- **Unified or split code diffs**: Use [Code suggestion](/arc/code-suggestion) or [Diff editor](/arc/diff-editor) when reviewing line-numbered source patches.
- **Overall run progress across multiple steps**: Use [Agent status](/arc/agent-status) or [Agent plan](/arc/agent-plan) when tracking tool calls and multi-step execution rather than prose edits.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, render `<AgentCursor>` with optional playback, presence, and motion settings:

```xml
@using AwA.Arc.Special.Ai

<AgentCursor
    AutoPlay="false"
    IsCollaboratorVisible="true"
    ShowPlaybackControls="true"
    MotionLevelOverride="ArcMotionLevel.Full" />
```

In C#, pass `Blocks` (title, heading, and paragraph blocks with stable IDs) and either `Edits` or an async `Run` delegate, and handle `OnAccepted`, `OnUndoneDocument`, and `OnDocumentEdited`:

```csharp
var cursor = new AgentCursor
{
    Meta = "Maya Ortiz · Target date Nov 14",
    Blocks =
    [
        new AgentCursorBlock("title", AgentCursorBlockKind.Title, "Weekly update"),
        new AgentCursorBlock("shipped", AgentCursorBlockKind.Paragraph, "This week the team shipped the new onboarding flow."),
    ],
    Edits =
    [
        AgentCursorEdit.Rewrite("shipped", "We shipped the new onboarding flow.", "Making it shorter"),
        AgentCursorEdit.Insert("shipped", AgentCursorBlockKind.Heading, "Next week"),
    ],
    OnAccepted = updated => SaveDocument(updated),
    OnDocumentEdited = edited => SyncDraft(edited),
    OnUndoneDocument = restored => RestoreDocument(restored),
};
```

When `Blocks`, `Edits`, and `Run` are all unset, `AgentCursor` plays its `Simulation` (`AgentCursorSimulation.CreateDefault()` by default). Setting `Simulation` to `null` with no host data renders a clean empty document.

### Anatomy

1. **Header**: Overlapping agent avatar (its `Mark` on a subtle tint of its color) and collaborator initials avatar, a crossfading status line that shimmers while busy, and interactive header controls (`Pause`/`Resume`, `Take over`, and `Ask`/`Stop`/`Run again`/`Retry`).
2. **Document surface**: Retained `DrawingSurface` (`AgentCursorDocumentEngine`) rendering the title, optional muted `Meta` line, headings, and paragraphs with rounded per-line drag-selection sweeps, change tints, wavy typo flags, and a blinking live caret.
3. **Agent cursor overlay**: Card-spanning arrow in `AgentColor` with a luminance-adaptive name pill that travels on quadratic Bezier arcs and automatically flips its pill left near the right edge.
4. **Collaborator cursor**: Secondary arrow showing the teammate's initials and first name, drifting gently while reading along.
5. **Floating review bar**: Pill toolbar rising 8 px from the bottom with the pending change count (`"3 changes by Claude Opus 5.5"`, or `"3 changes"` in compact mode), `Undo`, and `Accept changes`.

### Interactive Take-over, Pause & Async Run host

<Demo name="Interactive Take-over, Pause & Async Run host" />

Wire `Run` to fetch edits asynchronously from your backend. While the task awaits, the agent cursor glides across the document reading blocks; pressing `Stop` cancels the `CancellationToken`, while a faulted task enters `AgentCursorPhase.Error` with a `Retry` button.

```csharp
var cursor = new AgentCursor
{
    Blocks = blocks,
    Run = async ct => await FetchAgentEditsAsync(ct),
    OnPhaseTransition = change => LogTransition(change.OldPhase, change.Phase),
    OnAccepted = updated => Persist(updated),
    OnDocumentEdited = edited => SyncManualEdit(edited),
};
```

When `ShowPlaybackControls` is `true`, users can press `Pause` / `Resume` while the agent is reading or editing, or click `Take over` (or click directly inside the document surface) to enter live keyboard editing (`IsTakenOver == true`) with a blinking caret. Call `Ask()`, `Replay()`, `Stop()`, `Pause()`, `Resume()`, `TogglePause()`, `TakeOver()`, `HandBack()`, `Accept()`, or `Undo()` imperatively at any time, and read `CurrentDocument()` for the current block snapshot.

### Review, accept, undo, and simulation

Completed edits remain tinted and increment `PendingChanges`. Calling `Accept()` (or clicking `Accept changes`) clears tints and invokes `OnAccepted` with the updated `IReadOnlyList<AgentCursorBlock>`. Calling `Undo()` restores original block text, collapses inserted blocks on a 0.24 s spring, and invokes `OnUndone` and `OnUndoneDocument`. Pressing `Stop` preserves completed edits for review and reverts any in-progress edit.

With `Simulation` active and `AutoPlay="true"`, the collaborator accepts after a brief pause in `Review` and the session loops cleanly under `ArcMotionLevel.Full`. Hovering or focusing inside the card holds the simulation in review so the bar never disappears while a user reaches for it.

### Compact responsive card (< 480 px)

<Demo name="Compact responsive card (< 480 px)" />

The card measures its own stage width up to 680 px (or `ContainerWidthOverride` for deterministic previews). Below 480 px (`IsCompact == true`), document side padding tightens, header `Pause` and `Take over` controls yield space, and the floating review bar drops the `"by …"` agent attribution (`"3 changes"` instead of `"3 changes by Claude Opus 5.5"`) with zero DOM rebuilds.

### Composition and shell properties

`AgentCursor` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes (including `data-*` and ARIA overrides), and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Cursor flight**: Travels along quadratic Bezier arcs over 280–600 ms scaled by distance with velocity-preserving spring follow under `Full` motion; jumps directly under `Reduced` and `Off`.
- **Avatar emergence**: Cursors scale and fade out of their header avatars over 200 ms.
- **Text streaming & height springs**: Old text fades out in 110 ms, new rewrites stream in 3–6 word chunks with 140 ms per-chunk glyph fades (zero text re-layout), and block heights follow on a bounce-free 0.24 s spring.
- **Status & review bar**: Status labels crossfade (100 ms out / 160 ms in) with an OKLCH shimmer while busy; the floating review bar rises 8 px and fades in over 200 ms.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, and drives all frame stepping through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Polite live announcements**: A `role="status"` region (`aria-live="polite"`, `aria-atomic="true"`) announces reading, each active edit description, ready edits, accepted/undone outcomes, pause/take-over transitions, and errors, appending `AgentCursorLabels.Simulated` (`"Simulated, nothing was saved"`) when simulated.
- **Decorative overlay separation**: The cursor overlay layer carries `aria-hidden="true"`, keeping cursors and selection tints out of the accessibility tree while the document remains structured and interactive.
- **Focus-safe looping**: Pointer hover or keyboard focus inside the card pauses simulation auto-accept timers.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between header controls (`Pause`, `Take over`, `Ask`/`Stop`/`Run again`/`Retry`), the document surface, and the review bar (`Undo`, `Accept changes`). |
| `Enter` / `Space` | Activates the focused header or review bar button. |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | Moves the editing caret within the active block when in Take-over mode. |
| `ArrowUp` / `ArrowDown` | Moves the editing caret across document blocks in Take-over mode. |
| `Backspace` / `Delete` | Deletes characters around the caret while editing in Take-over mode. |

## API reference

Public properties and callbacks on `AgentCursor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Agent` | `AgentCursorAgent?` | `null` | Agent identity (name, 24×24 SVG mark, cursor/tint color). Null uses the simulation's agent. |
| `AgentName` | `string` | `"Claude Opus 5.5"` | Display name of the agent (overrides `Agent` name when explicitly set). |
| `AutoPlay` | `bool` | `true` | Starts the run automatically on mount; when `false`, the header offers an `Ask` button. |
| `Collaborator` | `AgentCursorCollaborator?` | `null` | Human collaborator shown as a second cursor with initials and first name. |
| `CollaboratorName` | `string` | `"Maya Ortiz"` | Display name of the collaborator. |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override in logical pixels for responsive testing. |
| `IsCollaboratorVisible` | `bool` | `true` | Whether the collaborator cursor and header avatar are shown. |
| `IsSimulated` | `bool?` | `null` | Appends `"Simulated, nothing was saved"` to announcements. Null follows `PlayingSimulation`. |
| `Labels` | `AgentCursorLabels` | `Default` | Localization strings and formatters consumed by the component. |
| `Loop` | `bool?` | `null` | Replays the run after acceptance in `Full` motion. Null loops only while a `Simulation` plays. |
| `Meta` | `string?` | `"Maya Ortiz · Target date Nov 14"` | Muted line under the title (owner / target date). Null uses the simulation's meta line. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `ShowPlaybackControls` | `bool` | `true` | Shows interactive `Pause`/`Resume` and `Take over` controls in the header. |
| `Simulation` | `AgentCursorSimulation?` | `CreateDefault()` | Built-in looping demo session; set to `null` for an empty document. |
| `Speed` | `double` | `1` | Playback speed multiplier for cursor travel, streaming, and pauses (must be > 0). |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `null` | Document blocks (`Title`, `Heading`, `Paragraph`) with stable IDs. App data wins over `Simulation`. |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `null` | Ordered edits (`Rewrite`, `Insert`, `Fix`) played by the cursor; ignored when `Run` is set. |
| `OnAccepted` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | Raised with the edited document blocks when changes are accepted. |
| `OnDocumentEdited` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | Raised when the user edits document text directly in Take-over mode. |
| `OnPhaseChanged` | `Action<AgentCursorPhase>?` | `null` | Raised when `Phase` changes. |
| `OnPhaseTransition` | `Action<AgentCursorPhaseChange>?` | `null` | Raised with both `OldPhase` and `Phase` when `Phase` changes. |
| `OnReady` | `Action<AgentCursor>?` | `null` | Raised once after mount with the mounted component instance. |
| `OnUndone` | `Action?` | `null` | Raised when changes are undone. |
| `OnUndoneDocument` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | Raised with the restored document blocks when changes are undone. |
| `Run` | `Func<CancellationToken, Task<IReadOnlyList<AgentCursorEdit>>>?` | `null` | Async edit fetcher cancelled automatically on `Stop`; failures show `Retry`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveLoop` | `bool` | `computed` | Read-only effective loop state considering `Loop`, `PlayingSimulation`, and `EffectiveMotionLevel`. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `computed` | Read-only resolved motion level (`MotionLevelOverride` or active theme level). |
| `EffectiveSimulated` | `bool` | `computed` | Read-only effective simulated flag appended to live-region announcements. |
| `IsCompact` | `bool` | `false` | Read-only compact state (`true` when stage width is below 480 px). |
| `IsPaused` | `bool` | `false` | Read-only paused state while a run is held by the user. |
| `IsPlaying` | `bool` | `false` | Read-only flag indicating whether an edit script is actively loaded. |
| `IsReviewBarShown` | `bool` | `false` | Read-only visibility state of the floating review bar. |
| `IsTakenOver` | `bool` | `false` | Read-only flag indicating live user editing in Take-over mode. |
| `PendingChanges` | `int` | `0` | Read-only count of pending edits awaiting acceptance or undo. |
| `Phase` | `AgentCursorPhase` | `Idle` | Read-only current lifecycle phase. |
| `PlayingSimulation` | `AgentCursorSimulation?` | `CreateDefault()` | Active simulation when no host `Blocks`, `Edits`, or `Run` are supplied. |
| `StatusShimmers` | `bool` | `false` | Read-only flag indicating whether the header status label is shimmering. |
| `StatusText` | `string` | `""` | Read-only current header status label text. |
| `TeammateShown` | `bool` | `true` | Read-only flag indicating whether the collaborator cursor and avatar are displayed. |

## Supporting types

### `AgentCursorAgent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name shown on the agent's cursor pill and status messages. |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG mark rendered inside the agent's header avatar. |
| `MarkColor` | `Color?` | `null` | Optional tint color for the cursor arrow, drag-selection sweep, and change highlights. |

### `AgentCursorBlock` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier used to target edits across runs. |
| `Kind` | `AgentCursorBlockKind` | `—` | Structural role of the block (`Title`, `Heading`, or `Paragraph`). |
| `Text` | `string` | `—` | Plain text content of the block. |

### `AgentCursorBlockKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Title` | `0` | The document's main title block. |
| `Heading` | `1` | A section heading block. |
| `Paragraph` | `2` | A paragraph of body text. |

### `AgentCursorCollaborator` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Collaborator's full name; initials and first name are derived for the avatar and cursor pill. |
| `Color` | `Color?` | `null` | Optional cursor and avatar tint color; defaults to the theme's `Series2` color. |

### `AgentCursorEdit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `BlockId` | `string` | `—` | Target block identifier for `Rewrite`, `Insert` (after), or `Fix`. |
| `Kind` | `AgentCursorEditKind` | `—` | Edit operation kind (`Rewrite`, `Insert`, or `Fix`). |
| `NewText` | `string` | `—` | Replacement or inserted text content. |
| `Note` | `string?` | `null` | Optional human-readable edit summary shown in the status line. |
| `InsertKind` | `AgentCursorBlockKind` | `Paragraph` | Block kind created by an `Insert` edit. |
| `NewBlockId` | `string?` | `null` | Identifier assigned to an inserted block; auto-generated when omitted. |
| `Word` | `string?` | `null` | Exact whole word targeted by a `Fix` edit and flagged with a wavy underline. |
| `Replacement` | `string?` | `null` | Replacement word applied by a `Fix` edit. |
| `Text` | `string` | `""` | Text alias corresponding to `NewText` for convenience constructors. |
| `Description` | `string?` | `null` | Short description announced in the header status and polite live region. |

### `AgentCursorEditKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rewrite` | `0` | Drag-selects a block and streams in replacement text. |
| `Insert` | `1` | Inserts a new block immediately after the target block on a height spring. |
| `Fix` | `2` | Flags a single whole word with a wavy underline before replacing it. |

### `AgentCursorLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Agent` | `string` | `"Agent"` | Fallback agent name when none is provided. |
| `Idle` | `Func<string, string>` | `—` | Idle status formatter receiving the agent name (e.g., `"Agent can edit this doc"`). |
| `Reading` | `Func<string, string>` | `—` | Reading status formatter receiving the agent name (e.g., `"Agent is reading"`). |
| `Rewriting` | `string` | `"Rewriting"` | Default status label for a rewrite edit without a custom description. |
| `AddingHeading` | `string` | `"Adding heading"` | Default status label for an inserted heading without a custom description. |
| `AddingParagraph` | `string` | `"Adding paragraph"` | Default status label for an inserted paragraph without a custom description. |
| `FixingTypo` | `string` | `"Fixing typo"` | Default status label for a word fix without a custom description. |
| `Ready` | `Func<int, string>` | `—` | Review status formatter receiving pending change count (e.g., `"3 edits ready"`). |
| `Accepted` | `string` | `"Changes accepted"` | Status label after edits are accepted by the user. |
| `AcceptedBy` | `Func<string, string>` | `—` | Status formatter when accepted by the collaborator (e.g., `"Maya accepted the changes"`). |
| `Reverted` | `string` | `"Changes undone"` | Status label after edits are undone. |
| `Stopped` | `string` | `"Stopped"` | Status label after the user presses Stop. |
| `Paused` | `string` | `"Paused"` | Status label while playback is paused. |
| `TakenOver` | `string` | `"Editing directly"` | Status label while the user has taken over direct keyboard editing. |
| `Empty` | `string` | `"No changes needed"` | Status label when the agent returns zero edits. |
| `Error` | `string` | `"Couldn't load edits"` | Status label when `Run` fails. |
| `Changes` | `Func<int, string>` | `—` | Review bar count formatter (e.g., `"3 changes"`). |
| `By` | `Func<string, string>` | `—` | Agent attribution suffix in wide review bars (e.g., `"by Claude Opus 5.5"`). |
| `Undo` | `string` | `"Undo"` | Label for the review bar's Undo button. |
| `Accept` | `string` | `"Accept changes"` | Label for the review bar's Accept button. |

### `AgentCursorPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting to start; with `AutoPlay="false"`, the header shows the `Ask` button. |
| `Thinking` | `1` | Agent cursor reads the document while edits are prepared or fetched via `Run`. |
| `Editing` | `2` | Agent cursor executes edits sequentially across target blocks. |
| `Review` | `3` | Edits are complete and remain tinted until accepted or undone in the review bar. |
| `Accepted` | `4` | Pending edits were accepted and committed to the document. |
| `Undone` | `5` | Pending edits were reverted and inserted blocks collapsed. |
| `Stopped` | `6` | Run stopped early; already completed edits remain tinted for review. |
| `Empty` | `7` | Agent returned no edits to apply. |
| `Error` | `8` | Fetching edits failed; header offers `Retry`. |
| `Reverted` | `5` | Alias for `Undone` for cross-API compatibility. |

### `AgentCursorPhaseChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldPhase` | `AgentCursorPhase` | `—` | Lifecycle phase before the transition. |
| `Phase` | `AgentCursorPhase` | `—` | Lifecycle phase after the transition. |

### `AgentCursorSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `—` | Simulated document blocks (`Title`, `Heading`, `Paragraph`) with stable IDs. |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `—` | Ordered simulated edits (`Rewrite`, `Insert`, `Fix`). |
| `Agent` | `AgentCursorAgent?` | `—` | Simulated agent identity, mark, and cursor color. |
| `Collaborator` | `AgentCursorCollaborator?` | `—` | Simulated teammate who reads along and auto-accepts when looping. |
| `Meta` | `string?` | `—` | Muted metadata line rendered under the document title. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, arc cursor flights, chunk fades, and height transitions. |
| `Reduced` | `1` | Reduced motion: short crossfades and instant cursor jumps without spatial travel. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency, and tokens.
- [Code suggestion](/arc/code-suggestion): Inline AI code diff review card with per-hunk Accept and Reject.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentCursor.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
