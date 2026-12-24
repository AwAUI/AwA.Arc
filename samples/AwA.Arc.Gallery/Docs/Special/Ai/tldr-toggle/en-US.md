---
title: "TL;DR toggle"
summary: "One-click toggle switching between full copy and TL;DR summary."
---

<Demo name="Interactive Playground" />

## When to use

`TldrToggle` — One-click toggle switching between full copy and TL;DR summary.

- Use when you need one-click toggle switching between full copy and TL;DR summary.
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

### AutoPlay Editorial Simulation

Automatically opens the streaming TL;DR summary 1 second after mounting unless the reader interacts first, then caches results per mode and length for instant switching.

<Demo name="AutoPlay Editorial Simulation" />

### Key Points Checklist & Source Jump

Streams ranked takeaways in article order, ticking each item from a dashed circle to a check mark and revealing ¶ jump links that highlight the source paragraph in Full mode.

<Demo name="Key Points Checklist & Source Jump" />

## Anatomy and states

`TldrToggle` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words / 3–7 points) that stacks responsively below 520 px.
- Retained streaming body surface with shimmering "Reading the article" line, 3–8 word chunked reveal with 140 ms per-chunk fades, dashed-circle → check key-point checklist, interactive `¶ N` jump links with smooth 160 ms / 1400 ms / 600 ms paragraph highlight, error alert with Try again, and a bounce-free 0.26s height spring morphing smoothly between Full article and TL;DR.
- Footer with semantic status glyph + shimmering Writing/Thinking label, word & reading-time reduction pill, model credit, Stop (plus Escape key), Regenerate, and Copy → Check spring morph.
- Per-(Mode, Length) result caching, optional AutoPlay, full Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words / 3–7 points) that stacks responsively below 520 px.
- **Semantic roles**: `alert`, `heading`, `status`, `tab`, `tablist`.
- **ARIA attributes**: `aria-busy`, `aria-disabled`, `aria-label`, `aria-level`, `aria-live`, `aria-pressed`, `aria-selected`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Gliding Full / Summary / Key points mode switcher on a 0.26s critically damped settle spring with roving tabindex and arrow/Home/End keyboard navigation, paired with a 1–5 length slider (~35–130 words / 3–7 points) that stacks responsively below 520 px.

## API reference

Public properties and callbacks on `TldrToggle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Article` | `TldrArticle?` | `Default / Simulation` | Article title, paragraphs with stable ids, source, author, date, and optional reading time. |
| `AutoPlay` | `bool?` | `null` | Automatically opens Summary 1 second after mounting unless the reader interacts first. |
| `IsSimulated` | `bool?` | `null` | Marks announcements and errors as simulated; null infers from simulation/summarizer presence. |
| `Labels` | `TldrToggleLabels` | `Default` | Complete localization table for all visible strings, tooltips, and live announcements. |
| `Length` | `int` | `2` | Summary length 1–5 (~35, 60, 85, 100, 130 words; or 3–7 key points). |
| `Mode` | `TldrMode` | `Full` | Active reading view: Full article, streaming Summary prose, or KeyPoints checklist. |
| `Model` | `TldrModel?` | `Simulation model` | Model name, mark, and optional accent tint credited in the footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `ShowCopyButton` | `bool` | `true` | Shows the Copy → Check spring-morph action button in the footer. |
| `ShowReductionPill` | `bool` | `true` | Shows the word and reading-time reduction badge (e.g. -74% · ~1 min saved). |
| `Simulation` | `TldrToggleSimulation?` | `Default` | Self-contained article, model credit, 5 length-tuned summaries, and ranked key points. |
| `OnCompleted` | `Action<TldrCompletedEvent>?` | `null` | Raised when a summary or key-points run finishes and is cached. |
| `OnCopy` | `Action<string>?` | `null` | Raised when the Copy button is activated with the copied text. |
| `OnJumpToParagraph` | `Action<string>?` | `null` | Raised when a key point's `¶` jump link navigates back to a source paragraph. |
| `OnLengthChanged` | `Action<int>?` | `null` | Raised when the summary length (1–5) changes. |
| `OnModeChanged` | `Action<TldrMode>?` | `null` | Raised when the reading mode changes. |
| `OnReady` | `Action<TldrToggle>?` | `null` | Invoked once when mounted, exposing the live component instance. |
| `Summarizer` | `TldrSummarizer?` | `null` | Async streaming summarizer yielding TldrStreamEvent chunks (honors CancellationToken). |
| `Class` | `string?` | `null` | Additional CSS utility classes on the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TldrArticle` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Paragraphs` | `IReadOnlyList<TldrParagraph>` | `—` | Collection data supplied by the consuming application. |
| `SourceName` | `string?` | `—` | Text data supplied by the consuming application. |
| `AuthorName` | `string?` | `—` | Text data supplied by the consuming application. |
| `Date` | `string?` | `—` | Text data supplied by the consuming application. |
| `ReadingTime` | `string?` | `—` | Text data supplied by the consuming application. |
| `SummaryText` | `string?` | `—` | Text data supplied by the consuming application. |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `—` | A checklist of key points, each linking back to the paragraph it came from. |
| `SourceMark` | `SvgDocument?` | `—` | Optional 14×14 stroked source mark; null shows the source's first letter in a tinted monogram square. |
| `AuthorAvatarUrl` | `string?` | `—` | Optional author avatar URL; null shows the author's initials. |

### `TldrCompletedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mode` | `TldrMode` | `—` | Summary for prose or KeyPoints for a checklist. |
| `Length` | `int` | `—` | The requested length from 1 (shortest) to 5 (longest). |
| `Text` | `string` | `—` | The text of a Text event. |
| `Points` | `IReadOnlyList<TldrKeyPoint>?` | `—` | Collection data supplied by the consuming application. |
| `Words` | `int` | `—` | Numeric value supplied by the consuming application. |

### `TldrKeyPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | The text of a Text event. |
| `Source` | `string?` | `—` | The source paragraph id of a Point event. |

### `TldrMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | The article itself, paragraph by paragraph. |
| `Summary` | `1` | A prose summary, streamed in place of the article. |
| `KeyPoints` | `2` | A checklist of key points, each linking back to the paragraph it came from. |

### `TldrModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `TldrParagraph` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Text` | `string` | `—` | The text of a Text event. |

### `TldrToggleLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Full` | `string` | `—` | The mode switch's segment for the article. |
| `Summary` | `string` | `—` | The mode switch's segment for the summary. |
| `KeyPoints` | `string` | `—` | The mode switch's segment for the key points. |
| `ModeGroup` | `string` | `—` | The accessible name of the mode switch. |
| `Length` | `string` | `—` | The length slider's label. |
| `LengthValue` | `Func<TldrMode, int, string>` | `—` | The length slider's value, shown and spoken: "~60 words" for a summary, "4 points" for key points. |
| `ReadingTime` | `Func<int, string>` | `—` | The worked-out reading time from whole minutes: "5 min read". |
| `Reading` | `string` | `—` | The shimmering line in the body while the model thinks. |
| `Thinking` | `string` | `—` | The footer while the model thinks. |
| `Writing` | `string` | `—` | The footer's shimmering label while text arrives. |
| `FullArticle` | `string` | `—` | The footer in Full mode. |
| `Words` | `Func<int, string>` | `—` | The footer of a finished summary, from its words: "58 words". |
| `Points` | `Func<int, string>` | `—` | The footer of a finished list, from its points: "4 key points". |
| `Stopped` | `string` | `—` | The footer of a stopped result. |
| `Failed` | `string` | `—` | The footer of a failed result. |
| `Stop` | `string` | `—` | The Stop button while a result streams. |
| `Regenerate` | `string` | `—` | The name and tooltip of the regenerate button. |
| `Copy` | `string` | `—` | The name of the copy button. |
| `Copied` | `string` | `—` | The label shown while the copy confirmation holds. |
| `TryAgain` | `string` | `—` | The button of a failed result. |

### `TldrToggleSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Article` | `TldrArticle?` | `—` | The article to show and summarize. |
| `Model` | `TldrModel?` | `—` | The model credited in the footer when the card has no Model. |
| `Summaries` | `IReadOnlyList<string>?` | `—` | The summaries written for lengths 1 to 5, shortest first (aim for about 35, 60, 85, 100 and 130 words). A length without one falls back to the article's lead sentences. |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `—` | The key points, most important first, each naming the paragraph it came from. A list of N (3 to 7, from the length) takes the first N and shows them in article order. |
| `ThinkTime` | `TimeSpan` | `—` | The thinking pause before the first chunk (0.7s by default). |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/TldrToggle.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
