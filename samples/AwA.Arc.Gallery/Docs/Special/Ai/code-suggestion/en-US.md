---
title: "Code suggestion"
summary: "Inline AI code diff suggestion with Accept / Reject."
---

<Demo name="Interactive inline AI diff review" />

## When to use

`CodeSuggestion` — Inline AI code diff suggestion with Accept / Reject.

- Use when you need inline AI code diff suggestion with Accept / Reject.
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
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Split diff view (C# RetryPolicy)

Switch to side-by-side Split diff mode to compare original lines on the left against proposed lines on the right, with full per-hunk Accept / Reject / Undo and Copy patched code.

<Demo name="Split diff view (C# RetryPolicy)" />

### Error recovery state

When Status = CodeSuggestionStatus.Error, the plain file remains untouched while the footer shows the error alert and Retry button.

<Demo name="Error recovery state" />

## Anatomy and states

`CodeSuggestion` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Inline AI code diff reviewer built on retained DrawingSurface layers driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers when settled or unmounted: Header: model mark box (28 × 28, 8 px radius), instruction title (14/20), model subtitle (12/16), Unified/Split diff toggle, and morphing Copy → Check patched code button (1.9 s hold).
- Code area: retained CodeSuggestionViewEngine with OKLCH Light/Dark syntax highlighting, cached per-line `TextLayout`s, pinned line-number gutter, `−`/`+` signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds.
- Per-hunk review bars: 38 px bars opening on a 0.24 s critically damped spring with Reject / Accept actions, plus per-hunk and last-decision Undo (`Ctrl/Cmd+Z` or Undo button), bulk Accept all (`Ctrl/Cmd+Enter`) / Reject all (`Ctrl/Cmd+Backspace`), Stop, and Regenerate / Retry.
- Responsive 520 / 440 px breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with all existing `AwA.Arc.Special.Ai.CodeSuggestion` properties, callbacks, and `data-slot` attributes.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Responsive**: Code area: retained CodeSuggestionViewEngine with OKLCH Light/Dark syntax highlighting, cached per-line `TextLayout`s, pinned line-number gutter, `−`/`+` signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds.
- **Responsive**: Responsive 520 / 440 px breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with all existing `AwA.Arc.Special.Ai.CodeSuggestion` properties, callbacks, and `data-slot` attributes.
- **Performance**: Code area: retained CodeSuggestionViewEngine with OKLCH Light/Dark syntax highlighting, cached per-line `TextLayout`s, pinned line-number gutter, `−`/`+` signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds.

## API reference

Public properties and callbacks on `CodeSuggestion`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRegenerate` | `bool` | `true` | Shows Regenerate after review and Retry on Error. |
| `AllowsStop` | `bool` | `false` | Shows Stop during Thinking / Streaming. |
| `AreShortcutsEnabled` | `bool` | `true` | Ctrl/Cmd+Enter Accept all, Ctrl/Cmd+Backspace Reject all, Ctrl/Cmd+Z Undo. |
| `AutoPlay` | `bool` | `true` | Simulation self-review and replay loop under Full motion. |
| `Code` | `string?` | `null` | Original file contents (lines split on \n). Leave null with Simulation to play a simulation. |
| `DiffViewMode` | `CodeSuggestionDiffViewMode` | `Unified` | Unified inline diff or side-by-side Split diff. |
| `ErrorText` | `string` | `"The model stopped responding. Nothing was changed."` | Message shown when EffectiveStatus is Error. |
| `FileName` | `string` | `"RetryPolicy.cs"` | The file name shown in the tab; its extension selects syntax highlighting and the language monogram. |
| `FilePath` | `string?` | `"src/Net/RetryPolicy.cs"` | The folder/path shown after the file name above 520 px. |
| `Instruction` | `string` | `"Use exponential backoff with jitter and skip 4xx errors"` | What the user asked for, shown as the header title. |
| `Labels` | `CodeSuggestionLabels` | `CodeSuggestionLabels` | Label and localization strings consumed by the component. |
| `MaxCodeHeight` | `float` | `Infinity` | Optional maximum height for the code area (infinity shows all lines without vertical scroll). |
| `ModelMark` | `SvgDocument?` | `null` | Optional custom 24 × 24 stroked model mark glyph (defaults to Sparkles). |
| `ModelMarkColor` | `Color?` | `null` | Optional tint color for ModelMark. |
| `ModelName` | `string?` | `"Claude Sonnet"` | The model name shown under the instruction title. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (defaults to MotionLevel). |
| `ShowCopyButton` | `bool` | `true` | Shows the morphing Copy → Check patched code button. |
| `ShowViewModeToggle` | `bool` | `true` | Shows the Unified / Split diff mode toggle button in the header. |
| `ShowsFileMark` | `bool` | `true` | Whether the file tab shows the 2-letter language monogram badge. |
| `Simulation` | `CodeSuggestionSimulation?` | `null` | Built-in streaming & self-review simulation (e.g. FetchInvoice, RetryPolicy). |
| `Status` | `CodeSuggestionStatus?` | `null` | Lifecycle status (Thinking, Streaming, Ready, Error). |
| `UsesManualTime` | `bool` | `false` | When true, internal animations and simulation beats advance exclusively via Advance. |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `null` | Proposed diff hunks (supports both legacy line lists and file-anchored Start/Remove/Insert spans). |
| `OnCopy` | `Action<string>?` | `null` | Invoked when the patched code is copied. |
| `OnDecision` | `Action<CodeSuggestionHunk, CodeSuggestionDecision>?` | `null` | Invoked when a hunk decision changes. |
| `OnDecisionMade` | `Action<CodeSuggestionDecisionEvent>?` | `null` | Official callback invoked with the hunk, decision, and patched file text. |
| `OnReady` | `Action<CodeSuggestion>?` | `null` | Invoked once mounted with this component instance (useful for imperative control and tests). |
| `OnRegenerate` | `Action?` | `null` | Invoked when Regenerate or Retry is pressed. |
| `OnResolved` | `Action<CodeSuggestionResolvedEvent>?` | `null` | Invoked once all hunks are decided with the final patched code. |
| `OnStop` | `Action?` | `null` | Invoked when Stop is pressed during Thinking or Streaming. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveStatus` | `CodeSuggestionStatus` | `not extracted` | Read-only effective status state exposed by the component. |
| `PendingCount` | `int` | `not extracted` | Read-only pending count state exposed by the component. |
| `UsesSample` | `bool` | `not extracted` | Read-only uses sample state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CodeSuggestionDecision` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | Not decided yet. |
| `Accepted` | `1` | Kept: its removed lines fold away and its new lines settle into the file. |
| `Rejected` | `2` | Dropped: its new lines fold away and the original lines stay. |

### `CodeSuggestionDecisionEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Hunk` | `CodeSuggestionHunk` | `—` | Structured data supplied by the consuming application. |
| `Decision` | `CodeSuggestionDecision` | `—` | Structured data supplied by the consuming application. |
| `Code` | `string` | `—` | The original file contents, lines split on `\n`. |

### `CodeSuggestionDiffViewMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unified` | `0` | Inline unified diff (official AwA.Arc default): removed lines above added lines. |
| `Split` | `1` | Side-by-side split diff: original file on the left, proposed file on the right. |

### `CodeSuggestionHunk` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Summary` | `string` | `—` | Text data supplied by the consuming application. |
| `RemovedLines` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `AddedLines` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Start` | `int` | `—` | Zero-based line index of the first removed line (or insertion point when Remove is 0) in Code. Negative (`-1`) indicates a legacy standalone hunk whose context is synthesized automatically when no full Code is supplied. |
| `Remove` | `int` | `—` | Number of original lines removed by this hunk (0 for a pure insertion). Defaults to RemovedLines count when not explicitly specified. |
| `EffectiveRemove` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Insert` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `InsertText` | `string` | `—` | Text data supplied by the consuming application. |

### `CodeSuggestionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `—` | The card's accessible name, from the instruction: "Code suggestion: Add retry with backoff". |
| `CodeName` | `Func<string, string>` | `—` | The code area's accessible name, from the file name. |
| `Reading` | `Func<string, string>` | `—` | The status while the model reads the file: "Reading fetch-invoice.ts". |
| `Writing` | `string` | `—` | The status while the hunks stream in. |
| `ToReview` | `Func<int, string>` | `—` | The status while hunks wait for a decision: "3 changes to review". |
| `Applied` | `Func<int, int, string>` | `—` | The status once every hunk is decided and some were kept, from the accepted and total counts. |
| `RejectedAll` | `Func<int, string>` | `—` | The status once every hunk was rejected, from the total. |
| `NoChanges` | `string` | `—` | The status of a finished suggestion with no hunks. |
| `Accept` | `string` | `—` | The Accept button under a hunk. |
| `Reject` | `string` | `—` | The Reject button under a hunk. |
| `Undo` | `string` | `—` | The Undo button for a decided hunk. |
| `AcceptHunk` | `Func<string, string>` | `—` | The Accept button's accessible name, from the hunk's summary: "Accept Retry 429 and 5xx with backoff". |
| `RejectHunk` | `Func<string, string>` | `—` | The Reject button's accessible name, from the hunk's summary. |
| `Change` | `Func<int, string>` | `—` | What a hunk without a summary is called, from its position: "change 2". |
| `AcceptAll` | `string` | `—` | The footer's Accept all. |
| `RejectAll` | `string` | `—` | The footer's Reject all. |
| `AcceptAllHintMac` | `string` | `—` | The shortcut hint on Accept all on macOS. |
| `AcceptAllHint` | `string` | `—` | The shortcut hint on Accept all elsewhere. |
| `Stop` | `string` | `—` | The Stop button while the model reads or writes. |
| `Regenerate` | `string` | `—` | The Regenerate button once the review is done. |

### `CodeSuggestionResolvedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | The original file contents, lines split on `\n`. |
| `Accepted` | `IReadOnlyList<string>` | `—` | Kept: its removed lines fold away and its new lines settle into the file. |
| `Rejected` | `IReadOnlyList<string>` | `—` | Dropped: its new lines fold away and the original lines stay. |

### `CodeSuggestionSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string?` | `—` | The original file contents, lines split on `\n`. |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `—` | The complete hunks the simulated model streams, in file order. |
| `FileName` | `string?` | `—` | Optional file name metadata for the simulation. |
| `FilePath` | `string?` | `—` | Optional folder/file path metadata for the simulation. |
| `Instruction` | `string?` | `—` | Optional instruction header for the simulation. |
| `ModelName` | `string?` | `—` | Optional model display name for the simulation. |
| `ModelMark` | `SvgDocument?` | `—` | Optional custom model mark icon. |
| `ModelMarkColor` | `Color?` | `—` | Optional custom model mark accent color. |

### `CodeSuggestionStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Thinking` | `0` | The model is reading the file: a shimmering label over the plain file, no hunks yet. |
| `Streaming` | `1` | The model is writing: hunks show as they grow, new lines fade in one by one. |
| `Ready` | `2` | The suggestion is complete: every hunk has Reject and Accept under it. |
| `Error` | `3` | The suggestion failed: the plain file, the error message and Retry. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/CodeSuggestion.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
