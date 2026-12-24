---
title: "Tool call"
summary: "Expandable agent tool invocation card with live status, structured List/Table/JSON/Text output views, inline Retry/Allow/Deny actions, and ToolCallGroup replay."
---

<Demo name="Interactive tool invocation card" />

## When to use

`ToolCall` renders one tool invocation inside an agent transcript: a `16 px` tool mark, a plain-language verb-phrase title, quiet tabular metadata (`"4 results · 1.2s"`), a status glyph, and an expandable Input/Output panel. Its companion `ToolCallGroup` collects all tool calls of a single assistant turn under an overlapping mark stack and summary header (`"Using 3 tools"` / `"Used 4 tools"`), with optional `AutoCollapse` once settled.

- **Inspectable agent actions**: Show what tool ran, its arguments, and structured results one click away without cluttering the chat flow.
- **Human-in-the-loop approval**: Surface `Approval` calls with an accent tint/outline, reason line, and inline **Deny** / **Allow** buttons before side effects execute.
- **Recoverable tool failures**: Display `Error` calls with the failure reason and an inline **Retry** action right inside the row.
- **Audit and debugging**: Copy exact Input arguments, formatted Output payloads, or error diagnostics in one click.

## When not to use

- **Step-by-step agent checklist**: Use [Agent plan](/arc/agent-plan) when presenting an ordered multi-step plan rather than individual tool calls.
- **Single run-level status pill**: Use [Agent status](/arc/agent-status) for the overall status of an entire agent run.
- **Conversational turns or static code snippets**: Use [Chat thread](/arc/chat-thread) for messages and [Code block](/arc/code-block) for standalone source listings.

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

### Declarative `.awaui` usage

Pass a `ToolCallItem` to render a standalone framed card (`16 px` radius border), or set `IsFlush="true"` when embedding inside a container:

```xml
@using AwA.Arc.Special.Ai

<ToolCall
    DefaultExpanded="true"
    ShowLiveDuration="true"
    Item="@(new ToolCallItem(
        "tc-tickets",
        "Tracker",
        "Searched tickets in finance/close",
        ToolCallStatus.Success,
        [new("project", "finance/close"), new("limit", "10")],
        Summary: "4 results",
        DurationMs: 1180) { ToolMark = ArcIcons.Inbox })" />
```

### Programmatic C# usage with `ToolCallGroup`

Use `ToolCallGroup` to group all calls of one assistant turn. Set `ManagedActions = true` on standalone `ToolCall` cards (or wire `OnApprove` / `OnDeny` / `OnRetry` on `ToolCallGroup`) when your host drives status transitions asynchronously:

```csharp
using AwA.Arc.Special.Ai;

var call = new ToolCallItem(
    "tc-post",
    "Slack",
    "Post monthly close summary to #finance-ops",
    ToolCallStatus.Approval,
    [new("channel", "#finance-ops"), new("period", "2026-10")],
    Message: "Posts a message visible to 18 workspace members.")
{
    ToolMark = ArcIcons.Send,
    RunningTitle = "Posting monthly close summary to #finance-ops",
};

var group = new ToolCallGroup
{
    Items = [call],
    IsActive = true,
    AutoCollapse = true,
    ShowLiveDuration = true,
    OnApprove = item => RunApprovedToolAsync(item),
    OnDeny = item => MarkDenied(item),
    OnRetry = item => RetryToolAsync(item),
};
```

## Examples

### ToolCallGroup with live ToolCallSimulation replay

`ToolCallGroup` combines an entire turn's calls into one quiet surface with overlapping `ToolCallMarkStack` discs (up to 4, `20 px`, `4 px` overlap), a shimmering `"Using N tools"` header, staggered `20 ms` row entrances, inline Retry and Allow/Deny gates, and `450 ms` `AutoCollapse` after settling.

<Demo name="ToolCallGroup with live ToolCallSimulation replay" />

### Structured outputs: List, Table, Tinted JSON & Error

Outputs render automatically via `StructuredOutput` (or auto-parsed JSON / text from `Output`): `ToolCallListOutput` (`32 px` lead/title/tag rows, folded after 5), `ToolCallTableOutput` (`30 px` tabular rows, folded after 5), `ToolCallJsonOutput` (reflection-free OKLab-tinted JSON, folded after 10 lines), or `ToolCallTextOutput` / wrapped error diagnostics.

<Demo name="Structured outputs: List, Table, Tinted JSON & Error" />

### Compact (< 440 px) & Tight (< 370 px) responsive breakpoints

Below `440 px`, inline action pills stack cleanly below the reason line, body left padding tightens from `38 px` to `12 px`, and metadata keeps only duration. Below `370 px`, metadata hides cleanly with zero DOM rebuilds.

<Demo name="Compact (< 440 px) & Tight (< 370 px) responsive breakpoints" />

## Anatomy and states

1. **Row header (`40 px` min-height)**: `16 px` `ToolMark`, shimmering or crossfading title (`RunningTitle`, `ApprovalTitle`, `ErrorTitle`, or `Title`), quiet tabular metadata (`Summary · Duration` or live running timer), inline pills (**Retry** on `Error`, **Deny / Allow** on `Approval`), `16 px` semantic status glyph, and spring-rotating chevron.
2. **Reason line**: Optional `12 px` explanatory line beneath the title for `Error` or `Approval` states (`item.Message`).
3. **Input / Output panel**: Smooth height-spring collapsible container holding a monospace Input key-value grid and the formatted Output well (or custom `OutputTemplate`), each with a Copy → Check button (`1.9 s` hold) and `"Show N more"` / `"Show less"` spring folding.
4. **Empty row**: Setting `Item` explicitly to `null` renders a muted wrench icon and `"No tool call"` with no disclosure panel.

### Output types

| Type | Appearance | Folding | Clipboard format |
| --- | --- | --- | --- |
| `ToolCallListOutput` | Monospace lead, title, and tag (`32 px` rows) | Folds after 5 rows | One line per entry |
| `ToolCallTableOutput` | Column header and tabular monospace cells (`30 px` rows) | Folds after 5 rows | Tab-separated rows with header |
| `ToolCallJsonOutput` | Two-space indented, syntax-tinted JSON (`20 px` lines) | Folds after 10 lines | Formatted JSON string |
| `ToolCallTextOutput` | Wrapped multi-line text paragraph | Never folds | Raw text |

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All animations run on a single `UIClock` loop with zero idle timers and zero per-frame DOM rebuilds, respecting `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Expand / collapse panel or fold | Spring height transition; content fades over `160 ms` | Immediate resize | Immediate |
| Status glyph | `450°/s` spinner while `Running`; `330 ms` check stroke draw-in on `Success` | Static breathing spinner | Immediate swap |
| Title & header swap | New title rises `0.3 em` over `240 ms` while old lifts `-0.24 em` | `130 ms` opacity fade | Immediate |
| Running shimmer | `1.8 s` shimmer sweep across active title and `"Using N tools"` | Static text | Static text |
| Group row entrance | `20 ms` stagger with `6 px` spring settle when opening group | Immediate | Immediate |

## Accessibility and keyboard

- Each row header and group header is a button reporting `aria-expanded` and an informative `aria-label` combining tool name, title, status words, and metadata.
- Status is never communicated by color alone: every `ToolCallStatus` has a distinct vector glyph (`Loader`, `Check`, `CircleAlert`, `ShieldQuestion`, `Ban`) and spoken label.
- Action buttons (**Retry**, **Allow**, **Deny**) generate contextual accessible names via `Labels.ActionName(action, title)` (e.g., `"Allow: Post monthly close summary to #finance-ops"`).
- A polite live region (`role="status"`, `aria-live="polite"`) announces status transitions, copy confirmations, and simulated runs.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the group header, tool call rows, inline **Retry** / **Deny** / **Allow** buttons, Copy buttons, and Show more/less fold buttons. |
| `Enter` / `Space` | Expands or collapses the focused group or row, or activates the focused action, copy, or fold button. |

## Responsive and performance notes

- **Responsive breakpoints**: Standalone `ToolCall` stretches up to `560 px` (`IsFlush` drops the outer border inside `ToolCallGroup`). Below `440 px` (`IsCompact`), metadata keeps only duration, reason text wraps, buttons stack underneath, and body left padding drops from `38 px` to `12 px`. Below `370 px` (`IsTight`), metadata hides completely. Wide tables and JSON blocks scroll horizontally inside their own well.
- **Zero-reflection NativeAOT JSON**: `ToolCallJsonOutput` builds on `System.Text.Json.Nodes` and a custom tokenizer (`ToolCallJson`) painted onto a retained `DrawingSurface`.

## API reference

Public properties and callbacks on `ToolCall`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `true` (`false` if `IsFlush`) | Initial expanded state when uncontrolled (`IsExpanded` is `null`). |
| `IsExpanded` | `bool?` | `null` | Controlled expanded state; `null` manages expansion internally. |
| `IsFlush` | `bool` | `false` | Drops the `16 px` standalone frame for seamless placement inside `ToolCallGroup`. |
| `Item` | `ToolCallItem?` | `Default showcase` | Tool invocation payload; assign `null` explicitly for the `"No tool call"` empty state. |
| `Labels` | `ToolCallLabels` | `Default` | Localization table for headings, copy prompts, fold labels, buttons, and announcements. |
| `ManagedActions` | `bool` | `false` | When `true`, clicking Allow/Deny/Retry invokes callbacks without auto-mutating internal status. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `ShowLiveDuration` | `bool` | `false` | Renders a live tabular elapsed timer while `Running` with zero DOM rebuilds. |
| `OnApprove` | `Action<ToolCallItem>?` | `null` | Invoked when the user clicks **Allow** on an `Approval` call. |
| `OnCopied` | `Action<ToolCallItem, string>?` | `null` | Invoked when the user copies Input, Output, or Error text. |
| `OnDeny` | `Action<ToolCallItem>?` | `null` | Invoked when the user clicks **Deny** on an `Approval` call. |
| `OnExpandedChanged` | `Action<bool, bool>?` | `null` | Invoked when expansion changes `(expanded, isAutomatic)`. |
| `OnReady` | `Action<ToolCall>?` | `null` | Invoked once on mount with the live `ToolCall` instance. |
| `OnRetry` | `Action<ToolCallItem>?` | `null` | Invoked when the user clicks **Retry** on an `Error` call. |
| `OutputTemplate` | `Func<ToolCallItem, Node?>?` | `null` | Custom output renderer; returning `null` falls back to built-in output views. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `DisplayedItem` | `ToolCallItem` | `—` | Read-only resolved item currently rendered on screen. |
| `EffectiveExpanded` | `bool` | `true` | Read-only current expanded state of the Input/Output panel. |
| `EffectiveStatus` | `ToolCallStatus` | `Approval` | Read-only effective status currently displayed. |
| `IsEmpty` | `bool` | `false` | Read-only flag indicating whether `Item` was explicitly set to `null`. |
| `MetaText` | `string?` | `—` | Read-only formatted metadata string displayed in the row header. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring heights, spinner rotation, check stroke draw-in, and rise text swaps. |
| `Reduced` | `1` | Reduced motion: opacity fades and static breathing spinner without movement. |
| `Off` | `2` | Motion disabled: expansions, status changes, and swaps snap immediately. |

### `ToolCallArgument` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `""` | Argument parameter name rendered in the monospace Input grid. |
| `Value` | `string` | `""` | Argument value string paired with `Key`. |

### `ToolCallItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier preserving row state across status updates. |
| `ToolName` | `string` | `—` | Tool name read by screen readers before the title (e.g. `"Tracker"`). |
| `Title` | `string` | `—` | Settled past-tense verb phrase describing the tool call. |
| `Status` | `ToolCallStatus` | `—` | Execution status (`Running`, `Success`, `Error`, `Approval`, `Denied`). |
| `Arguments` | `IReadOnlyList<ToolCallArgument>` | `—` | Input key-value parameters shown in the Input section. |
| `Summary` | `string?` | `null` | Short result count/summary shown in the header metadata (derived if `null`). |
| `Message` | `string?` | `null` | Reason line shown under the title for `Error` and `Approval` states. |
| `Output` | `string?` | `null` | Raw output string auto-parsed as JSON or plain text when `StructuredOutput` is `null`. |
| `DurationMs` | `int?` | `null` | Execution duration in milliseconds when `Duration` is `null`. |
| `Input` | `IReadOnlyList<ToolCallArgument>` | `—` | Alias exposing `Arguments`. |
| `ToolMark` | `SvgDocument?` | `null` | `24 × 24` stroked tool glyph (`16 px` in rows, `12 px` in group stacks); `null` uses Wrench. |
| `ToolMarkColor` | `Color?` | `null` | Optional explicit color override for `ToolMark`; `null` follows theme Foreground. |
| `RunningTitle` | `string?` | `null` | Present-tense verb phrase shown while `Running`; falls back to `Title`. |
| `ApprovalTitle` | `string?` | `null` | Request verb phrase shown while `Approval`; falls back to `Title`. |
| `ErrorTitle` | `string?` | `null` | Failure verb phrase shown while `Error`; falls back to `Title`. |
| `StructuredOutput` | `ToolCallOutput?` | `null` | Explicit structured output (`List`, `Table`, `Json`, or `Text`). |
| `Duration` | `TimeSpan?` | `null` | Explicit execution duration; takes precedence over `DurationMs`. |
| `EffectiveDuration` | `TimeSpan?` | `null` | Resolved `TimeSpan` combining `Duration` and `DurationMs`. |
| `EffectiveOutput` | `ToolCallOutput?` | `null` | Resolved structured output from `StructuredOutput` or auto-parsed `Output`. |

### `ToolCallLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `string` | `"Input"` | Heading above the monospace Input arguments grid. |
| `Output` | `string` | `"Output"` | Heading above the Output result well. |
| `Error` | `string` | `"Error"` | Heading replacing `Output` when the call status is `Error`. |
| `CopyInput` | `string` | `"Copy input"` | Accessible name of the Input copy button. |
| `CopyOutput` | `string` | `"Copy output"` | Accessible name of the Output copy button. |
| `CopyError` | `string` | `"Copy error"` | Accessible name of the Error copy button. |
| `Copied` | `string` | `"Copied"` | Confirmation suffix announced after copying. |
| `CopyFailed` | `string` | `"Copy failed"` | Announcement suffix when clipboard access fails. |
| `ShowMoreLines` | `Func<int, string>` | `—` | Fold button label for JSON/text blocks with `n` hidden lines. |
| `ShowMoreRows` | `Func<int, string>` | `—` | Fold button label for lists/tables with `n` hidden rows. |
| `ShowLess` | `string` | `"Show less"` | Fold button label when all lines or rows are expanded. |
| `EmptyTitle` | `string` | `"No tool call"` | Title shown when `Item` is explicitly `null`. |
| `Retry` | `string` | `"Retry"` | Inline button label on failed calls. |
| `Allow` | `string` | `"Allow"` | Inline approval button label on `Approval` calls. |
| `Deny` | `string` | `"Deny"` | Inline rejection button label on `Approval` calls. |
| `ActionName` | `Func<string, string, string>` | `—` | Formats accessible names for action buttons (`"Allow: Post note"`). |
| `DeniedMeta` | `string` | `"Denied"` | Muted metadata label displayed on denied calls. |
| `ApprovalPlaceholder` | `string` | `—` | Output placeholder shown while waiting for approval. |
| `DeniedPlaceholder` | `string` | `—` | Output placeholder shown after a call is denied. |
| `RunningPlaceholder` | `string` | `—` | Output placeholder shown while a call is running. |

### `ToolCallOutput` (abstract class)

| Subclass | Purpose | Default Fold Threshold | Description |
| --- | --- | --- | --- |
| `ToolCallListOutput` | `IReadOnlyList<ToolCallListEntry>` | `5 rows` | Compact `32 px` list rows with monospace lead, title, and tag. |
| `ToolCallTableOutput` | `Columns` + `Rows` | `5 rows` | Tabular `30 px` rows with horizontal scroll well and tab-separated copy. |
| `ToolCallJsonOutput` | `JsonNode?` | `10 lines` | NativeAOT-safe syntax-tinted two-space indented JSON block. |
| `ToolCallTextOutput` | `string` | `Never` | Preserves line breaks for plain logs or sent message previews. |

### `ToolCallStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Running` | `0` | Call is executing: title shimmers and a spinner turns. |
| `Success` | `1` | Call completed: check mark draws in with quiet summary and duration. |
| `Error` | `2` | Call failed: reason line and inline Retry button appear. |
| `Approval` | `3` | Waiting for human decision: accent outline, reason line, and Deny / Allow actions. |
| `Denied` | `4` | Call was denied by the user and never executed. |

## Related

- [Agent status](/arc/agent-status): Compact live activity pill for an entire agent run.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency, and tokens.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.
- [Code block](/arc/code-block): Syntax-highlighted static code display with copy action.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/ToolCall.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
