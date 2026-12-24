---
title: "Code suggestion"
summary: "An AI code edit reviewer with syntax-highlighted Unified and Split diff views, streaming diff hunks, per-hunk Accept/Reject/Undo, Copy confirmation, and bulk Cmd/Ctrl+Enter shortcuts."
---

<Demo name="Interactive inline AI diff review" />

## When to use

`CodeSuggestion` displays an AI's proposed edit to a single source file inside a compact, syntax-highlighted review card. The header names the instruction and model alongside a `Unified` / `Split` diff mode toggle and a `Copy` button; the code area highlights changes with built-in Light/Dark OKLCH syntax highlighting—red minus lines and green plus lines—that stream in smoothly, gain 38 px `Reject` / `Accept` review bars, and fold onto the file on a critically damped 0.26 s spring as decisions are made.

- **Inline editor AI diffs**: Present a model's proposed rewrite inside a file tab with per-hunk `Accept`, `Reject`, and `Undo`.
- **Pre-write agent patch approvals**: Let developers inspect exact line changes before committing an agent's edit to disk via `OnResolved` or `OnDecisionMade`.
- **Config, policy, or SQL patch review**: Verify every modified line in either unified inline or side-by-side split view before applying.
- **Self-playing AI coding demos**: Showcase realistic streaming diffs and automated self-review using `CodeSuggestionSimulation` (`FetchInvoice`, `RetryPolicy`).

## When not to use

- **Large multi-file pull requests**: Use [Code review](/arc/code-review) or [Diff editor](/arc/diff-editor) when comparing entire repositories or large multi-file changesets; `CodeSuggestion` is focused on one file and a handful of hunks.
- **Read-only code snippets without diffs**: Use [Code block](/arc/code-block) when there are no proposed additions or removals.
- **Non-code agent tool steps**: Use [Tool call](/arc/tool-call) when inspecting shell, HTTP, or database tool payloads rather than file patches.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<CodeSuggestion>` with file metadata, diff view mode, and playback options:

```xml
@using AwA.Arc.Special.Ai

<CodeSuggestion
    FileName="RetryPolicy.cs"
    FilePath="src/Net/RetryPolicy.cs"
    Instruction="Use exponential backoff with jitter and skip 4xx errors"
    DiffViewMode="CodeSuggestionDiffViewMode.Unified"
    ShowViewModeToggle="true"
    ShowCopyButton="true"
    AreShortcutsEnabled="true" />
```

In C#, pass the original file in `Code`, proposed `Hunks` (using zero-based `Start`, `Remove`, and `Insert` spans), and drive `Status` (`Thinking` → `Streaming` → `Ready` / `Error`):

```csharp
var suggestion = new CodeSuggestion
{
    FileName = "load.ts",
    FilePath = "src/api/load.ts",
    Instruction = "Time out slow requests",
    ModelName = "Claude Sonnet",
    Code = "export async function load(url: string) {\n  const res = await fetch(url);\n  return res.json();\n}",
    Hunks =
    [
        new CodeSuggestionHunk(
            Id: "timeout",
            Summary: "Add a 10s timeout",
            RemovedLines: ["  const res = await fetch(url);"],
            AddedLines: ["  const res = await fetch(url, { signal: AbortSignal.timeout(10_000) });"],
            Start: 1,
            Remove: 1),
    ],
    Status = CodeSuggestionStatus.Ready,
    OnDecisionMade = ev => ApplyPartialPatch(ev.Hunk.Id, ev.Decision, ev.Code),
    OnResolved = ev => File.WriteAllTextAsync(path, ev.Code),
};
```

When `Code` and `Hunks` are unset and `Simulation` is supplied (such as `CodeSuggestionSimulation.FetchInvoice` or `CodeSuggestionSimulation.RetryPolicy`), `CodeSuggestion` streams and optionally self-reviews the simulated patch automatically under `Full` motion.

### Anatomy

1. **Header**: 28×28 model mark badge (`ModelMark`), `Instruction` title, `ModelName` subtitle, `Unified` / `Split` diff toggle (`ShowViewModeToggle`), and morphing `Copy` → `Check` patched-code button (`ShowCopyButton`).
2. **File tab**: Two-letter language monogram badge (`ShowsFileMark`), `FileName`, `FilePath` (shown at `>= 520 px`), and live `+N / -M` line counters.
3. **Code surface (`CodeSuggestionViewEngine`)**: Pinned line-number gutter with built-in OKLCH Light/Dark syntax highlighting—pending removals tinted red (`−`) and additions tinted green (`+`).
4. **Per-hunk review bars**: 38 px bars opening on a 0.24 s spring with hunk summary, `Reject`, `Accept`, and post-decision `Undo`.
5. **Footer**: Crossfading status icon and label (`Reading …`, `Writing changes`, `3 changes to review`, `Applied 2 of 3 changes`, or `ErrorText`), paired with `Stop`, `Reject all` / `Accept all`, and `Regenerate` / `Retry`.

### Split diff view (C# RetryPolicy)

<Demo name="Split diff view (C# RetryPolicy)" />

Set `DiffViewMode="CodeSuggestionDiffViewMode.Split"`—or let users switch via the header toggle—to compare original lines on the left against proposed lines on the right, retaining full per-hunk `Accept`, `Reject`, `Undo`, bulk shortcuts, and `Copy` of the patched result. Call `Accept(id)`, `Reject(id)`, `Undo(id)`, `UndoLast()`, `Stop()`, `Regenerate()`, `CopyCode()`, `SetDiffViewMode(mode)`, or `Advance(seconds)` imperatively from host code.

### Error recovery state

<Demo name="Error recovery state" />

Setting `Status = CodeSuggestionStatus.Error` keeps the original plain file intact while the footer renders a danger alert icon, `ErrorText`, and a `Retry` button (`AllowsRegenerate = true`) that raises `OnRegenerate`.

### Narrow cards & long files

`CodeSuggestion` measures its own width up to `720 px`. Below `520 px`, `FilePath` hides to preserve room for the file name and `+`/`−` delta counts. Below `440 px`, the line-number gutter narrows, code scales to 12 px, hunk summary labels hide (buttons retain full accessible names), and the footer stacks status above full-width action buttons. Long lines scroll horizontally inside the code well while gutters and review bars remain pinned, and `MaxCodeHeight` caps vertical growth for long files.

### Composition and shell properties

`CodeSuggestion` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Line streaming & hunk opening**: Removed lines tint red over `240 ms`, newly streamed lines open to their 20 px row height and fade in over `120 ms`, and review bars open on a bounce-free `0.24 s` critically damped spring.
- **Accept & Reject folding**: Accepting folds away removed lines and the hunk bar on a `0.26 s` settle spring while fading green tints over `240 ms`; rejecting folds away proposed additions symmetrically.
- **Footer & Copy morph**: Footer status icons, labels, and action groups crossfade (`100 ms` out / `160 ms` in + 2 px rise); `Copy` morphs to a check icon for `1.9 s`.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Structured diff descriptions**: Pending removed and added lines carry `"Removed:"` and `"Added:"` prefixes in accessibility descriptions alongside visible `−`/`+` glyphs, ensuring diff polarity never relies on color alone.
- **Hunk-named actions & focus continuity**: `Accept` and `Reject` buttons include the hunk summary (`AcceptHunk`, `RejectHunk`), and deciding a hunk advances focus cleanly to the next pending hunk or back to the code area rather than dropping focus to the page.
- **Polite live announcements**: Status transitions, individual hunk decisions (`"Accepted: Add retry limits. 2 changes to review"`), and completion summaries announce via `aria-live="polite"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across the header controls, scrollable code area, per-hunk `Reject` / `Accept` / `Undo` buttons, and footer actions. |
| `Enter` / `Space` | Activates the focused hunk or footer button (`Accept`, `Reject`, `Undo`, `Accept all`, `Reject all`, `Stop`, `Regenerate`, `Retry`). |
| `Cmd/Ctrl + Enter` | Accepts all remaining pending hunks when `AreShortcutsEnabled` is `true`. |
| `Cmd/Ctrl + Backspace` | Rejects all remaining pending hunks when `AreShortcutsEnabled` is `true`. |
| `Cmd/Ctrl + Z` | Undoes the most recent hunk decision when `AreShortcutsEnabled` is `true`. |
| `ArrowLeft` / `ArrowRight` | Scrolls long horizontal lines when the code area has focus. |

## API reference

Public properties and callbacks on `CodeSuggestion`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRegenerate` | `bool` | `true` | Shows `Regenerate` once reviewed and `Retry` when `Status` is `Error`. |
| `AllowsStop` | `bool` | `false` | Shows `Stop` in the footer during `Thinking` and `Streaming`. |
| `AreShortcutsEnabled` | `bool` | `true` | Enables `Cmd/Ctrl+Enter` (Accept all), `Cmd/Ctrl+Backspace` (Reject all), and `Cmd/Ctrl+Z` (Undo). |
| `AutoPlay` | `bool` | `true` | Enables simulated streaming and self-review replay loop under `Full` motion. |
| `Code` | `string?` | `null` | Original file text (`\n`-delimited); leave `null` with `Simulation` to play a demo session. |
| `DiffViewMode` | `CodeSuggestionDiffViewMode` | `Unified` | Active diff layout (`Unified` inline or `Split` side-by-side). |
| `ErrorText` | `string` | `"The model stopped responding. Nothing was changed."` | Failure message shown in the footer when `EffectiveStatus` is `Error`. |
| `FileName` | `string` | `"RetryPolicy.cs"` | File name displayed in the tab; extension selects syntax highlighting and language monogram. |
| `FilePath` | `string?` | `"src/Net/RetryPolicy.cs"` | Folder path displayed beside `FileName` at widths `>= 520 px`. |
| `Instruction` | `string` | `"Use exponential backoff with jitter and skip 4xx errors"` | User prompt displayed as the card header title. |
| `Labels` | `CodeSuggestionLabels` | `Default` | Localization strings and formatters for statuses, buttons, and accessibility labels. |
| `MaxCodeHeight` | `float` | `Infinity` | Maximum height in logical px for the code area (`Infinity` expands without vertical scroll). |
| `ModelMark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG mark for the header badge (defaults to `ArcIcons.Sparkles`). |
| `ModelMarkColor` | `Color?` | `null` | Optional tint color applied to `ModelMark`. |
| `ModelName` | `string?` | `"Claude Sonnet"` | Model name rendered beneath `Instruction` in the header. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (`Full`, `Reduced`, or `Off`). |
| `ShowCopyButton` | `bool` | `true` | Shows the morphing `Copy` → `Check` patched-code button in the header. |
| `ShowViewModeToggle` | `bool` | `true` | Shows the `Unified` / `Split` diff mode switcher in the header. |
| `ShowsFileMark` | `bool` | `true` | Displays the two-letter language monogram badge in the file tab. |
| `Simulation` | `CodeSuggestionSimulation?` | `null` | Built-in streaming and self-review simulation (`FetchInvoice`, `RetryPolicy`). |
| `Status` | `CodeSuggestionStatus?` | `null` | Controlled lifecycle status (`Thinking`, `Streaming`, `Ready`, `Error`). |
| `UsesManualTime` | `bool` | `false` | When `true`, animations and simulation beats advance strictly via `Advance(seconds)`. |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `null` | Proposed diff hunks (supporting standalone line lists or file-anchored `Start`/`Remove`/`Insert` spans). |
| `OnCopy` | `Action<string>?` | `null` | Raised with the current patched code text when copied. |
| `OnDecision` | `Action<CodeSuggestionHunk, CodeSuggestionDecision>?` | `null` | Shorthand callback raised when a hunk decision changes. |
| `OnDecisionMade` | `Action<CodeSuggestionDecisionEvent>?` | `null` | Detailed callback raised with the hunk, decision, and updated patched code. |
| `OnReady` | `Action<CodeSuggestion>?` | `null` | Raised once on mount with the mounted `CodeSuggestion` instance. |
| `OnRegenerate` | `Action?` | `null` | Raised when `Regenerate` or `Retry` is activated. |
| `OnResolved` | `Action<CodeSuggestionResolvedEvent>?` | `null` | Raised once all hunks are decided with final patched `Code`, `Accepted`, and `Rejected` IDs. |
| `OnStop` | `Action?` | `null` | Raised when `Stop` is activated during `Thinking` or `Streaming`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveStatus` | `CodeSuggestionStatus` | `Ready` | Read-only active status (`Status` or simulation status). |
| `PendingCount` | `int` | `0` | Read-only count of undecided hunks remaining in review. |
| `UsesSample` | `bool` | `false` | Read-only flag indicating whether `Simulation` sample data is currently active. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring folds, 240 ms tint transitions, line stream fades, and auto-play. |
| `Reduced` | `1` | Reduced motion: opens settled with instant folds and brief footer crossfades. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

### `CodeSuggestionDecision` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | Hunk is awaiting user Accept or Reject. |
| `Accepted` | `1` | Hunk accepted: removed lines fold out and added lines settle into the file. |
| `Rejected` | `2` | Hunk rejected: proposed additions fold out and original lines stay intact. |

### `CodeSuggestionDecisionEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Hunk` | `CodeSuggestionHunk` | `—` | The specific hunk whose decision changed. |
| `Decision` | `CodeSuggestionDecision` | `—` | Applied decision (`Accepted`, `Rejected`, or `Pending` after undo). |
| `Code` | `string` | `—` | Current patched file contents after applying all accepted decisions so far. |

### `CodeSuggestionDiffViewMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unified` | `0` | Inline unified diff stacking removed lines above added lines. |
| `Split` | `1` | Side-by-side diff placing original file on the left and proposed file on the right. |

### `CodeSuggestionHunk` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique hunk identifier used by `Accept(id)`, `Reject(id)`, and `Undo(id)`. |
| `Summary` | `string` | `—` | Short 2–6 word description shown in the review bar and button accessible names. |
| `RemovedLines` | `IReadOnlyList<string>` | `—` | Original lines replaced or deleted by this hunk. |
| `AddedLines` | `IReadOnlyList<string>` | `—` | Proposed replacement or inserted lines. |
| `Start` | `int` | `-1` | Zero-based line index in `Code` (`-1` synthesizes context for standalone hunks). |
| `Remove` | `int` | `0` | Count of original lines removed (`0` for pure insertion; defaults to `RemovedLines.Count`). |
| `EffectiveRemove` | `int` | `computed` | Resolved removal line count applied during diff composition. |
| `Insert` | `IReadOnlyList<string>` | `[]` | Alias for `AddedLines` used when appending streamed lines. |
| `InsertText` | `string` | `""` | Convenience newline-delimited insertion text. |

### `CodeSuggestionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `—` | Accessible group name formatter from `Instruction` (`"Code suggestion: …"`). |
| `CodeName` | `Func<string, string>` | `—` | Accessible region name formatter from `FileName`. |
| `Reading` | `Func<string, string>` | `—` | Thinking status formatter (`"Reading fetch-invoice.ts"`). |
| `Writing` | `string` | `"Writing changes"` | Status label while hunks are actively streaming. |
| `ToReview` | `Func<int, string>` | `—` | Pending review count formatter (`"3 changes to review"`). |
| `Applied` | `Func<int, int, string>` | `—` | Resolved status formatter when at least one hunk was accepted (`"Applied 2 of 3 changes"`). |
| `RejectedAll` | `Func<int, string>` | `—` | Resolved status formatter when all hunks were rejected. |
| `NoChanges` | `string` | `"No changes"` | Status label when review completes with zero hunks. |
| `Accept` | `string` | `"Accept"` | Per-hunk Accept button label. |
| `Reject` | `string` | `"Reject"` | Per-hunk Reject button label. |
| `Undo` | `string` | `"Undo"` | Per-hunk Undo button label after a decision. |
| `AcceptHunk` | `Func<string, string>` | `—` | Accessible name formatter for hunk Accept buttons (`"Accept Retry 429…"`). |
| `RejectHunk` | `Func<string, string>` | `—` | Accessible name formatter for hunk Reject buttons. |
| `Change` | `Func<int, string>` | `—` | Fallback hunk label when `Summary` is empty (`"change 2"`). |
| `AcceptAll` | `string` | `"Accept all"` | Footer bulk-accept button label. |
| `RejectAll` | `string` | `"Reject all"` | Footer bulk-reject button label. |
| `AcceptAllHintMac` | `string` | `"⌘↵"` | Shortcut hint displayed on `Accept all` on macOS. |
| `AcceptAllHint` | `string` | `"Ctrl+↵"` | Shortcut hint displayed on `Accept all` on non-macOS platforms. |
| `Stop` | `string` | `"Stop"` | Footer Stop button label during `Thinking` or `Streaming`. |
| `Regenerate` | `string` | `"Regenerate"` | Footer Regenerate button label after review completion. |

### `CodeSuggestionResolvedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | Final patched file contents after all hunk decisions. |
| `Accepted` | `IReadOnlyList<string>` | `—` | Identifiers of hunks accepted by the user. |
| `Rejected` | `IReadOnlyList<string>` | `—` | Identifiers of hunks rejected by the user. |

### `CodeSuggestionSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string?` | `null` | Simulated original file text (`\n`-delimited). |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `null` | Complete ordered hunks streamed by the simulation. |
| `FileName` | `string?` | `null` | Simulated file name selecting syntax highlighting and monogram. |
| `FilePath` | `string?` | `null` | Simulated file path shown in wide headers. |
| `Instruction` | `string?` | `null` | Simulated prompt instruction title. |
| `ModelName` | `string?` | `null` | Simulated model name displayed under the title. |
| `ModelMark` | `SvgDocument?` | `null` | Optional custom 24×24 model icon for the simulation. |
| `ModelMarkColor` | `Color?` | `null` | Optional custom tint color for `ModelMark`. |

### `CodeSuggestionStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Thinking` | `0` | Model is reading the file with a shimmering header/footer label and no hunks yet. |
| `Streaming` | `1` | Model is streaming hunks and adding new diff lines sequentially. |
| `Ready` | `2` | Streaming is complete; every pending hunk shows `Reject` and `Accept`. |
| `Error` | `3` | Suggestion failed; original file remains untouched with `ErrorText` and `Retry`. |

## Related

- [Code block](/arc/code-block): Syntax-highlighted code viewer without diff review controls.
- [Diff editor](/arc/diff-editor): Dedicated large-file diff editor.
- [Agent cursor](/arc/agent-cursor): Collaborative AI prose rewriting card with live cursor overlay.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent plan](/arc/agent-plan): Step-by-step editable and executable agent plan checklist.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/CodeSuggestion.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
