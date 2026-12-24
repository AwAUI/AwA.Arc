---
title: "Tool call"
summary: "Expandable structured tool invocation arguments & result card."
---

<Demo name="Interactive tool invocation card" />

## When to use

`ToolCall` — Expandable structured tool invocation arguments & result card.

- Use to present an agent tool invocation, arguments, output, approval state, and retry/expand affordances.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Use chat-thread for conversational messages and code-block for static source output without tool invocation semantics.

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

### ToolCallGroup with live ToolCallSimulation replay

Groups every tool call of an assistant turn into one quiet card with overlapping ToolCallMarkStack discs (up to 4, 20 px, 4 px overlap), shimmering 'Using N tools' header, staggered 20 ms row entrance, Retry on failure, Allow/Deny approval gate, and 450 ms AutoCollapse once settled.

<Demo name="ToolCallGroup with live ToolCallSimulation replay" />

### Structured outputs: List, Table, Tinted JSON & Error

Outputs automatically render as 32 px lead/title/tag lists (folded after 5 rows), 30 px tabular tables (folded after 5 rows), OKLab-tinted mono JSON (folded after 10 lines), or wrapped error diagnostics with one-click copy.

<Demo name="Structured outputs: List, Table, Tinted JSON & Error" />

### Compact (< 440 px) & Tight (< 370 px) responsive breakpoints

Below 440 px, action buttons stack cleanly beneath the reason line, body left inset tightens from 38 px to 12 px, and meta keeps only duration. Below 370 px, meta hides automatically with zero per-frame rebuilds.

<Demo name="Compact (< 440 px) & Tight (< 370 px) responsive breakpoints" />

## Anatomy and states

Use ToolCall for a single inspectable agent tool invocation, or wrap a turn's tool calls inside ToolCallGroup so overlapping tool marks, shimmering active status, staggered entrance, decision auto-open, and settled auto-collapse work together.

`ToolCall` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- One tool call of an agent transcript built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header: tool mark (16 px SVG), shimmering/swapping verb-phrase title (ToolCallTextEngine), quiet tabular meta (`"4 results · 1.2s"` or live running timer), inline pill actions (Retry / Deny + Allow), 16 px vector status glyph (450°/s spinner, 330 ms check stroke draw-in, circle-alert, shield-question, ban), and spring-rotating chevron.
- Collapsible Input / Output panel: smooth spring height animation, monospace Input key/value grid, and rich Output well (List, Table, syntax-tinted JSON via ToolCallJsonEngine, Text, Error, placeholders, or custom OutputTemplate), with smooth spring folding (`"Show N more lines/rows"`) and morphing Copy → Check buttons (1.9 s hold).
- Responsive `< 440 px` compact and `< 370 px` tight breakpoints, standalone 16 px frame vs flush group mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Responsive `< 440 px` compact and `< 370 px` tight breakpoints, standalone 16 px frame vs flush group mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `ToolCall`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `true` | Initial expanded state when uncontrolled. Defaults to `true` standalone, `false` when IsFlush. |
| `IsExpanded` | `bool?` | `null` | Controlled expanded state; null (default) manages expand/collapse internally from DefaultExpanded. |
| `IsFlush` | `bool` | `false` | Drops the 16 px Surface frame for seamless placement inside ToolCallGroup. |
| `Item` | `ToolCallItem?` | `Default showcase` | Tool invocation payload (Id, ToolName, ToolMark, Title, RunningTitle/ApprovalTitle/ErrorTitle, Status, Arguments, StructuredOutput, Message, Duration). Assign null explicitly for the empty state. |
| `Labels` | `ToolCallLabels` | `Default` | Full localization table for headings, copy prompts, fold labels, buttons, durations, group headers, and screen-reader announcements. |
| `ManagedActions` | `bool` | `false` | When true, clicking Allow, Deny, or Retry only invokes callbacks without auto-transitioning internal status. Defaults to false for backward compatibility with standalone self-simulating cards. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `ShowLiveDuration` | `bool` | `false` | Renders a live tabular elapsed duration timer while Running with 0 DOM rebuilds. |
| `OnApprove` | `Action<ToolCallItem>?` | `null` | Invoked when the approve event occurs; inspect the delegate signature for its event payload. |
| `OnCopied` | `Action<ToolCallItem, string>?` | `null` | Invoked when the copied event occurs; inspect the delegate signature for its event payload. |
| `OnDeny` | `Action<ToolCallItem>?` | `null` | Invoked when the deny event occurs; inspect the delegate signature for its event payload. |
| `OnExpandedChanged` | `Action<bool, bool>?` | `null` | Invoked after expanded changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ToolCall>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRetry` | `Action<ToolCallItem>?` | `null` | Invoked when the user requests a retry. |
| `OutputTemplate` | `Func<ToolCallItem, Node>?` | `null` | Custom result renderer for the Output well; returns null to fall back to built-in List/Table/JSON/Text views. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `DisplayedItem` | `ToolCallItem` | `not extracted` | Read-only displayed item state exposed by the component. |
| `EffectiveExpanded` | `bool` | `not extracted` | Whether the Input/Output panel is currently expanded. |
| `EffectiveStatus` | `ToolCallStatus` | `not extracted` | Read-only effective status state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `MetaText` | `string?` | `not extracted` | Read-only meta text state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ToolCallArgument` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Value` | `string` | `—` | The parsed JSON value. |

### `ToolCallItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ToolName` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Status` | `ToolCallStatus` | `—` | Structured data supplied by the consuming application. |
| `Arguments` | `IReadOnlyList<ToolCallArgument>` | `—` | Collection data supplied by the consuming application. |
| `Summary` | `string?` | `—` | Text data supplied by the consuming application. |
| `Message` | `string?` | `—` | Text data supplied by the consuming application. |
| `Output` | `string?` | `—` | Text data supplied by the consuming application. |
| `DurationMs` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Input` | `IReadOnlyList<ToolCallArgument>` | `—` | Collection data supplied by the consuming application. |
| `ToolMark` | `SvgDocument?` | `—` | The tool's 24×24 stroked SVG mark (drawn at 16 px in rows and 12 px in group mark stacks). Null uses Wrench. |
| `ToolMarkColor` | `Color?` | `—` | Optional explicit color for ToolMark; null follows theme Foreground. |
| `RunningTitle` | `string?` | `—` | Present-tense verb phrase shown while Running (e.g. "Searching tickets"). Null uses Title. |
| `ApprovalTitle` | `string?` | `—` | Request verb phrase shown while Approval. Null uses Title. |
| `ErrorTitle` | `string?` | `—` | Failure verb phrase shown while Error. Null uses Title. |
| `StructuredOutput` | `ToolCallOutput?` | `—` | Structured output (ToolCallListOutput, ToolCallTableOutput, ToolCallJsonOutput, or ToolCallTextOutput). |
| `Duration` | `TimeSpan?` | `—` | Explicit duration; takes precedence over DurationMs when set. |
| `EffectiveDuration` | `TimeSpan?` | `—` | Structured data supplied by the consuming application. |
| `EffectiveOutput` | `ToolCallOutput?` | `—` | Effective structured output: StructuredOutput when set, or auto-parsed JSON / text from Output. |

### `ToolCallLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `string` | `—` | The Input section heading. |
| `Output` | `string` | `—` | The Output section heading. |
| `Error` | `string` | `—` | The Output section heading when the call failed. |
| `CopyInput` | `string` | `—` | The Input copy button accessible name. |
| `CopyOutput` | `string` | `—` | The Output copy button accessible name. |
| `CopyError` | `string` | `—` | The Error copy button accessible name. |
| `Copied` | `string` | `—` | Announcement suffix after a successful copy ("Copy input: Copied"). |
| `CopyFailed` | `string` | `—` | Announcement suffix when clipboard copy failed. |
| `ShowMoreLines` | `Func<int, string>` | `—` | Fold button label for a JSON or text block with `n` hidden lines. |
| `ShowMoreRows` | `Func<int, string>` | `—` | Fold button label for a list or table with `n` hidden rows. |
| `ShowLess` | `string` | `—` | Fold button label once everything is expanded. |
| `EmptyTitle` | `string` | `—` | Title of a row with no call (empty state). |
| `Retry` | `string` | `—` | Retry button text on a failed call. |
| `Allow` | `string` | `—` | Allow button text on a call waiting for approval. |
| `Deny` | `string` | `—` | Deny button text on a call waiting for approval. |
| `ActionName` | `Func<string, string, string>` | `—` | Action button accessible name ("Allow: Post a status note to #finance-ops"). |
| `DeniedMeta` | `string` | `—` | Quiet meta of a denied call. |
| `ApprovalPlaceholder` | `string` | `—` | Output placeholder while waiting for approval. |
| `DeniedPlaceholder` | `string` | `—` | Output placeholder for a denied call. |
| `RunningPlaceholder` | `string` | `—` | Output placeholder while running. |

### `ToolCallOutput` (class)

### `ToolCallStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Running` | `0` | The call is running: the title shimmers and a spinner turns. |
| `Success` | `1` | The call finished: a check draws in, with quiet summary and duration. |
| `Error` | `2` | The call failed: the reason shows under the title with a Retry button. |
| `Approval` | `3` | The call waits for approval: an accent tint/outline, reason line, and Deny / Allow actions. |
| `Denied` | `4` | A person denied the call, so it never ran. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/ToolCall.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
