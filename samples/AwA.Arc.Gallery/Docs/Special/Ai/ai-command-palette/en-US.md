---
title: "AI command"
summary: "Natural-language AI action command bar."
---

<Demo name="Interactive Search & Ask AI command palette" />

## When to use

`AiCommandPalette` — Natural-language AI action command bar.

- Use when you need natural-language AI action command bar.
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

### Ask AI mode with suggested questions

Starting directly in Ask AI mode displays curated workspace questions. Press Enter or click any suggestion to stream a cited answer with interactive [n] citations and one-click follow-up actions.

<Demo name="Ask AI mode with suggested questions" />

### Compact width & Reduced motion

Below 540 px the footer automatically hides the ↑ ↓ Navigate hint to keep keyboard hints legible. Under Reduced motion, streaming reveals in large 24-word steps without per-chunk fades.

<Demo name="Compact width & Reduced motion" />

## Anatomy and states

`AiCommandPalette` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Dual-mode Search & Ask AI command palette engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly 0 per-frame DOM rebuilds and 0 idle timers: Top bar with morphing Search / Ask AI glyph, focus-retaining UIInput, and gliding pill mode switcher (`160 ms` EaseStandard).
- Ranked fuzzy/word-prefix search with query match highlights, group headings, tabular keycaps, `130 ms` gliding active row highlight (instant jump on query change), and `Ask AI about “…”` fallback row.
- Ask AI streaming answer view: `1.4 s` OKLCH thinking shimmer, `160 ms` fading numbered source chips, word-paced streaming (`3–7 words / 34 ms` with `140 ms` per-batch fades; `24 words / 240 ms` under Reduced/Off), interactive inline `[n]` citations with bidirectional partner hover lighting, Copy → Check (`1.9 s`) & Regenerate actions, error/retry state, and animated follow-up action rows (spinner → stroke-drawn check / alert).
- Full keyboard workflow (`ArrowUp`/`ArrowDown`/`Enter`/`Tab`/`Escape`), optional looping walkthrough (AutoPlay), Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Dual-mode Search & Ask AI command palette engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly 0 per-frame DOM rebuilds and 0 idle timers: Top bar with morphing Search / Ask AI glyph, focus-retaining UIInput, and gliding pill mode switcher (`160 ms` EaseStandard).
- Responsive `40 px` footer with model mark + crossfading context-sensitive keyboard shortcut hints (hiding Navigate below `540 px`).
- Full keyboard workflow (`ArrowUp`/`ArrowDown`/`Enter`/`Tab`/`Escape`), optional looping walkthrough (AutoPlay), Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.
- **ARIA attributes**: `aria-hidden`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Fixed-height results stage (ResultsHeight, default `392 px`) that never resizes while typing, switching modes, or streaming, crossfading views in place (`100 ms` out / `160 ms` in + `2 px` rise).
- **Responsive**: Ask AI streaming answer view: `1.4 s` OKLCH thinking shimmer, `160 ms` fading numbered source chips, word-paced streaming (`3–7 words / 34 ms` with `140 ms` per-batch fades; `24 words / 240 ms` under Reduced/Off), interactive inline `[n]` citations with bidirectional partner hover lighting, Copy → Check (`1.9 s`) & Regenerate actions, error/retry state, and animated follow-up action rows (spinner → stroke-drawn check / alert).
- **Responsive**: Responsive `40 px` footer with model mark + crossfading context-sensitive keyboard shortcut hints (hiding Navigate below `540 px`).

## API reference

Public properties and callbacks on `AiCommandPalette`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Plays a looping walkthrough under Full motion until first user input. |
| `DefaultMode` | `AiCommandPaletteMode` | `Search` | Initial palette mode (Search or Ask). |
| `IsElevated` | `bool` | `false` | Applies floating elevation shadow for dialog/popover presentation. |
| `Labels` | `AiCommandPaletteLabels` | `AiCommandPaletteLabels` | Label and localization strings consumed by the component. |
| `Mode` | `AiCommandPaletteMode?` | `null` | Optional initial/controlled mode override. |
| `ModelName` | `string` | `"Claude Sonnet"` | Model name shown in the footer and answer header. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (Full, Reduced, Off). |
| `Query` | `string?` | `null` | Optional initial query text. |
| `ResultsHeight` | `float` | `392` | Fixed results viewport height in px; never resizes while typing or streaming. |
| `Simulation` | `AiCommandPaletteSimulation?` | `null` | Deterministic simulated workspace for demos, prototypes, and tests. |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `null` | Searchable command & navigation items; falls back to Simulation or default items. |
| `SuggestedQuestions` | `IReadOnlyList<string>?` | `null` | Questions shown when Ask AI is open and empty. |
| `AnswerProvider` | `Func<string, string>?` | `null` | Legacy synchronous answer provider; used when Responder is null. |
| `OnActionCompleted` | `Action<AiCommandPaletteAction>?` | `null` | Raised when a suggested follow-up action completes. |
| `OnActionCompletedDetail` | `Action<AiCommandPaletteAction, string>?` | `null` | Raised when a suggested follow-up action finishes, with the final result label. |
| `OnCloseRequested` | `Action?` | `null` | Raised when Escape is pressed on an empty Search query. |
| `OnCopyAnswer` | `Action<string>?` | `null` | Raised when the user copies the plain-text answer (citations stripped). |
| `OnItemInvoked` | `Action<AiCommandPaletteItem>?` | `null` | Raised when a command row is activated. |
| `OnModeChanged` | `Action<AiCommandPaletteMode>?` | `null` | Raised when switching between Search and Ask AI. |
| `OnReady` | `Action<AiCommandPalette>?` | `null` | Called once mounted so callers/tests can invoke imperative APIs directly. |
| `OnSourceSelected` | `Action<AiCommandPaletteSource, bool>?` | `null` | Raised when a source chip or inline `[n]` citation is selected: `(source, fromCitation)`. |
| `Responder` | `Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer>>?` | `null` | Async streaming responder with SetSources/Append and follow-up actions. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AiCommandPaletteAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Optional stable source identifier. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `DoneLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `—` | Quiet detail shown after the label (e.g. "ENG · Billing"). |
| `Mark` | `SvgDocument?` | `—` | Optional 13px stroked glyph for the source chip; null shows a document glyph. |
| `Run` | `Func<CancellationToken, Task<string>>?` | `—` | Optional async execution delegate. Resolve with a done label (or null to use DoneLabel); throw to enter Failed (Enter retries). |
| `RunningLabel` | `string?` | `—` | Optional label shown while running; null uses Running. |
| `ErrorLabel` | `string?` | `—` | Optional label shown on failure; null uses ActionFailed. |
| `DoneMeta` | `string?` | `—` | Optional meta text once done (e.g. "Simulated, nothing was sent"). |

### `AiCommandPaletteAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `—` | Plain text answer with `[n]` citations; used only when nothing was appended. |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `—` | Cited sources; used only when none were set early via SetSources. |
| `Actions` | `IReadOnlyList<AiCommandPaletteAction>?` | `—` | Follow-up actions listed beneath the answer. |

### `AiCommandPaletteAskContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `—` | The trimmed question. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the user asks again, switches back to Search, or unmounts the palette. |

### `AiCommandPaletteItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Optional stable source identifier. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Group` | `string` | `—` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `—` | Quiet detail shown after the label (e.g. "ENG · Billing"). |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Optional 16px stroked icon glyph; null renders a subtle command or circle glyph. |
| `IsSuggested` | `bool` | `—` | When any item in the list sets IsSuggested, only suggested items show on an empty query. |
| `Execute` | `Action?` | `—` | Optional direct callback executed when the item is invoked. |

### `AiCommandPaletteLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PaletteName` | `string` | `—` | The accessible name of the palette. |
| `SearchPlaceholder` | `string` | `—` | The input placeholder in Search mode. |
| `AskPlaceholder` | `string` | `—` | The input placeholder in Ask AI mode. |
| `SearchMode` | `string` | `—` | The Search half of the mode toggle. |
| `AskMode` | `string` | `—` | The Ask AI half of the mode toggle. |
| `AskAbout` | `Func<string, string>` | `—` | The fallback row that asks the model about the query: "Ask AI about “billing”". |
| `AskGroup` | `string` | `—` | The section heading over the row that asks the model. |
| `DefaultGroup` | `string` | `—` | The heading of rows that have no group. |
| `NoResults` | `Func<string, string>` | `—` | The line shown when nothing matches the query. |
| `SuggestedQuestions` | `string` | `—` | The heading over the suggested questions. |
| `Thinking` | `string` | `—` | The status while the model works, before any text arrives. |
| `SuggestedActions` | `string` | `—` | The heading over the suggested actions under an answer. |
| `AnswerFailed` | `string` | `—` | The title line of an answer that failed. |
| `Retry` | `string` | `—` | The row that asks the failed question again. |
| `Running` | `Func<string, string>` | `—` | An action's label while it runs, from its label: "Create issue in Linear…". |
| `Done` | `string` | `—` | An action's label once done when it returned nothing. |
| `ActionFailed` | `string` | `—` | An action's label after a failure. |
| `Simulated` | `string` | `—` | What a simulated action reports as meta once done: nothing was sent. |
| `SourceName` | `Func<int, string, string>` | `—` | Accessible name of a citation or chip: "Source 2: billing-api #1893". |
| `AnsweredBy` | `Func<string, string>` | `—` | Accessible name of the model: "Answered by Claude Sonnet". |

### `AiCommandPaletteMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Search` | `0` | The query filters the pages and actions. |
| `Ask` | `1` | The query is a question for the model; the answer streams in the palette. |

### `AiCommandPaletteSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `—` | Pages and actions to search. |
| `Questions` | `IReadOnlyList<string>?` | `—` | Suggested questions offered in Ask AI when empty; the walkthrough asks the first. |
| `Answers` | `IReadOnlyList<AiCommandPaletteSimulationAnswer>?` | `—` | Canned answers matched by keyword prefixes. |
| `SearchQuery` | `string?` | `—` | Query typed during the looping walkthrough before switching to Ask AI. |

### `AiCommandPaletteSimulationAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keywords` | `string?` | `—` | Space-separated keyword prefixes that select this answer; null/empty acts as fallback. |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `—` | Sources displayed as numbered chips above the answer. |
| `Text` | `string?` | `—` | Plain text with `[n]` citations, blank lines for paragraphs, and optional `{question}`. |
| `Actions` | `IReadOnlyList<AiCommandPaletteSimulationAction>?` | `—` | Simulated follow-up actions offered beneath the answer. |

### `AiCommandPaletteSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Section` | `string` | `—` | Text data supplied by the consuming application. |
| `Id` | `string` | `—` | Optional stable source identifier. |
| `Description` | `string?` | `—` | Longer description for tooltips and accessibility; falls back to Section or Title. |
| `Mark` | `SvgDocument?` | `—` | Optional 13px stroked glyph for the source chip; null shows a document glyph. |
| `Href` | `string?` | `—` | Optional URI/href associated with the source. |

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

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiCommandPalette.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
