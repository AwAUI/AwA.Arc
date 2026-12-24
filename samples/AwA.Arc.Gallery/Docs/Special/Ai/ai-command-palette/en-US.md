---
title: "AI command"
summary: "A dual-mode Cmd+K search and Ask AI command palette: filter pages and actions with fuzzy prefix matching, or press Tab to ask the model and stream cited answers with inline [n] citations and executable follow-up actions."
---

<Demo name="Interactive Search & Ask AI command palette" />

## When to use

`AiCommandPalette` combines fast workspace command search with natural-language Q&A in one fixed-height surface. Typing filters your pages and actions with word-prefix matching and tabular keycaps; pressing `Tab` (or clicking the gliding `Ask AI` pill) turns the query into a question for your model, streaming a cited answer in place with interactive `[n]` source chips and executable follow-up actions (`Create issue in Linear`, `Open doc`) right inside the list.

- **Global command bar (`Cmd+K` / `Ctrl+K`)**: Let users jump directly to workspace pages, run commands, or ask workspace questions from one unified entry point.
- **Zero-result AI fallback**: When no navigation item matches the query, the fallback row (`"Ask AI about “…”"`) seamlessly hands the query to `Ask AI` mode.
- **Actionable AI answers**: Pair streamed answers and clickable `[n]` source citations with async follow-up actions (`AiCommandPaletteAction.Run`) that show inline spinners, stroke-drawn checks, or retry prompts on failure.

## When not to use

- **Multi-turn conversational threads**: Use [AI chat](/arc/ai-chat) or [Chat thread](/arc/chat-thread) when users ask follow-ups in an ongoing conversation; `AiCommandPalette` answers one question at a time.
- **Pure navigation without AI**: Use [Command palette](/arc/command-palette) when you only need local command search and shortcuts without `Ask AI` mode.
- **Inline form-field autocomplete**: Use [Combobox](/arc/combobox) or [Search field](/arc/search-field) for single-field value selection.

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

In `.awaui` markup, mount `<AiCommandPalette>` with an elevated shadow when placed inside a popover or modal host:

```xml
@using AwA.Arc.Special.Ai

<AiCommandPalette
    ModelName="Claude Sonnet"
    DefaultMode="AiCommandPaletteMode.Search"
    IsElevated="true"
    ResultsHeight="392" />
```

In C#, supply `Items`, `SuggestedQuestions`, and an async `Responder` (calling `SetSources` and `Append` on `AiCommandPaletteAskContext`—note there is no separate dialog wrapper; set `IsElevated = true` inside [Dialog](/arc/dialog) or [Popover](/arc/popover)):

```csharp
var palette = new AiCommandPalette
{
    ModelName = "Claude Sonnet",
    Items = commands,
    SuggestedQuestions = ["Why did billing webhook retries spike?", "Where is invoice export configured?"],
    OnItemInvoked = item => Navigate(item.Id),
    OnSourceSelected = (source, fromCitation) => OpenSource(source),
    Responder = async ctx =>
    {
        var reply = await aiService.AskAsync(ctx.Question, ctx.CancellationToken);
        ctx.SetSources(reply.Sources);
        await foreach (var delta in reply.Stream)
        {
            ctx.Append(delta);
        }
        return new AiCommandPaletteAnswer
        {
            Actions =
            [
                new AiCommandPaletteAction(
                    "issue",
                    "Create issue in Linear",
                    "Created issue",
                    Meta: "ENG",
                    Mark: ArcIcons.CircleDot,
                    Run: ct => CreateIssueAsync(ctx.Question, ct)),
            ],
        };
    },
};
```

### Anatomy

1. **Top input bar**: Morphing Search / Ask AI glyph, focus-retaining text input (`UIInput`), and a gliding pill mode switcher (`Search` / `Ask AI`, 160 ms ease).
2. **Fixed-height results stage (`ResultsHeight`, default `392 px`)**: Crossfades in place (`100 ms` out / `160 ms` in + 2 px rise) across three views—ranked Search rows with a 130 ms gliding active highlight, Ask AI suggested questions, or the streaming answer view—without ever resizing the palette.
3. **Answer view**: 1.4 s OKLCH thinking shimmer, fading numbered source chips, word-paced streamed answer with bidirectional hover/focus `[n]` citations, `Copy` → `Check` and `Regenerate` buttons, and executable follow-up action rows.
4. **40 px footer**: Model mark and name on the left paired with crossfading context-sensitive keyboard shortcut hints on the right.

### Ask AI mode with suggested questions

<Demo name="Ask AI mode with suggested questions" />

Set `DefaultMode="AiCommandPaletteMode.Ask"` (or `Mode` for controlled mode) to open directly in Ask AI mode with curated `SuggestedQuestions`. Pressing `Enter` or clicking any suggestion starts `Responder` (or `AnswerProvider` / `Simulation`), and `Ask(question)`, `SetMode(mode)`, `SetQuery(query)`, `Reset()`, `Move(delta)`, `PressEnter()`, `PressTab()`, `PressEscape()`, `CopyAnswer()`, `RegenerateAnswer()`, and `StopWalkthroughForGood()` are available imperatively.

When `Items` and `Responder` are unset, pass `Simulation` (`AiCommandPaletteSimulation`) and optional `AutoPlay="true"` to run a deterministic workspace walkthrough that halts permanently on the first pointer or key interaction.

### Compact width & Reduced motion

<Demo name="Compact width & Reduced motion" />

`AiCommandPalette` fills its container up to 680 px. Below 540 px width, the footer automatically drops the `↑ ↓ Navigate` hint so remaining shortcuts stay legible and source chips wrap cleanly. Under `ArcMotionLevel.Reduced`, streaming reveals in 24-word steps without per-chunk fades, highlight glides snap cleanly, and the simulated walkthrough stays off.

### Composition and shell properties

`AiCommandPalette` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Mode & highlight glides**: The `Search` / `Ask AI` pill glides over 160 ms and the active Search row highlight glides over 130 ms (jumping directly when the query text changes).
- **View crossfades**: Switching between results, suggested questions, and the streamed answer crossfades in place (`100 ms` out / `160 ms` in + 2 px rise) inside the fixed `ResultsHeight`.
- **Streamed answer & actions**: Answers stream in 3–7 word batches every 34 ms with 140 ms per-batch fades (24 words / 240 ms under `Reduced` or `Off`); follow-up actions animate from a spinner to a stroke-drawn check or alert icon, and Copy morphs to Check for 1.9 s.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Input-retained focus**: Focus stays inside the search/ask input while `ArrowUp`/`ArrowDown` update the active row selection, keeping typing uninterrupted.
- **Bidirectional citation pairing**: Inline `[n]` citation buttons and source chips carry descriptive `aria-label` values (`SourceName`) and highlight their partner on hover or focus.
- **Polite live announcements**: Questions, finished answers, action completions, and simulated runs (`"Simulated, nothing was sent"`) announce via `aria-live="polite"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` | Moves active selection through search results, suggested questions, or follow-up actions (wrapping at ends). |
| `Enter` | Invokes the selected command, asks the typed or suggested question, runs a follow-up action, or retries a failed answer/action. |
| `Tab` | Toggles between `Search` and `Ask AI` mode (turning a Search query directly into an Ask AI question). |
| `Escape` | Returns from `Ask AI` to `Search` (cancelling active streaming), clears a non-empty Search query, or raises `OnCloseRequested` when empty. |

## API reference

Public properties and callbacks on `AiCommandPalette`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Plays a looping walkthrough under `Full` motion until first user pointer/key interaction. |
| `DefaultMode` | `AiCommandPaletteMode` | `Search` | Initial palette mode (`Search` or `Ask`). |
| `IsElevated` | `bool` | `false` | Applies floating elevation shadow for dialog or popover presentation. |
| `Labels` | `AiCommandPaletteLabels` | `Default` | Localization strings and formatters consumed by the component. |
| `Mode` | `AiCommandPaletteMode?` | `null` | Optional controlled mode override (`Search` or `Ask`). |
| `ModelName` | `string` | `"Claude Sonnet"` | Model name displayed in the footer and answer header. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (`Full`, `Reduced`, `Off`). |
| `Query` | `string?` | `null` | Optional initial or controlled query text. |
| `ResultsHeight` | `float` | `392` | Fixed results viewport height in logical px; never resizes while typing or streaming. |
| `Simulation` | `AiCommandPaletteSimulation?` | `null` | Deterministic simulated workspace for demos, prototypes, and tests. |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `null` | Searchable command and navigation items; falls back to `Simulation` or default items. |
| `SuggestedQuestions` | `IReadOnlyList<string>?` | `null` | Questions shown when `Ask AI` is open with an empty query. |
| `AnswerProvider` | `Func<string, string>?` | `null` | Synchronous answer provider used when `Responder` is `null`. |
| `OnActionCompleted` | `Action<AiCommandPaletteAction>?` | `null` | Raised when a suggested follow-up action completes. |
| `OnActionCompletedDetail` | `Action<AiCommandPaletteAction, string>?` | `null` | Raised when a follow-up action finishes, including the final result label. |
| `OnCloseRequested` | `Action?` | `null` | Raised when `Escape` is pressed on an empty `Search` query. |
| `OnCopyAnswer` | `Action<string>?` | `null` | Raised with plain-text answer (citations stripped) when copied. |
| `OnItemInvoked` | `Action<AiCommandPaletteItem>?` | `null` | Raised when a command row is activated. |
| `OnModeChanged` | `Action<AiCommandPaletteMode>?` | `null` | Raised when switching between `Search` and `Ask`. |
| `OnReady` | `Action<AiCommandPalette>?` | `null` | Invoked once on mount with the mounted `AiCommandPalette` instance. |
| `OnSourceSelected` | `Action<AiCommandPaletteSource, bool>?` | `null` | Raised when a source chip or inline `[n]` citation is selected: `(source, fromCitation)`. |
| `Responder` | `Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer>>?` | `null` | Async streaming responder supporting `SetSources`, `Append`, and follow-up actions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AiCommandPaletteAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable action identifier. |
| `Label` | `string` | `—` | Action row label displayed beneath the answer. |
| `DoneLabel` | `string` | `—` | Fallback label displayed once `Run` completes without returning custom text. |
| `Meta` | `string?` | `null` | Quiet detail shown after the label (e.g., `"ENG · Billing"`). |
| `Mark` | `SvgDocument?` | `null` | Optional 16 px stroked icon shown before the action label. |
| `Run` | `Func<CancellationToken, Task<string>>?` | `null` | Optional async execution delegate returning a done label; throwing enters Failed (retryable on `Enter`). |
| `RunningLabel` | `string?` | `null` | Optional custom label while running; `null` uses `Labels.Running`. |
| `ErrorLabel` | `string?` | `null` | Optional custom label on failure; `null` uses `Labels.ActionFailed`. |
| `DoneMeta` | `string?` | `null` | Optional meta text displayed once done (e.g., `"Simulated, nothing was sent"`). |

### `AiCommandPaletteAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | Full plain-text answer with `[n]` citations; used when nothing was streamed via `Append`. |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `null` | Cited sources; used when none were set early via `SetSources`. |
| `Actions` | `IReadOnlyList<AiCommandPaletteAction>?` | `null` | Follow-up actions listed beneath the answer. |

### `AiCommandPaletteAskContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `—` | Trimmed question submitted by the user. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled if the user asks again, switches back to `Search`, or unmounts. |

### `AiCommandPaletteItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable command or navigation item identifier. |
| `Label` | `string` | `—` | Primary item title shown in the results list. |
| `Group` | `string` | `—` | Section heading grouping related items. |
| `Meta` | `string?` | `null` | Quiet secondary context shown beside the label. |
| `Shortcut` | `string?` | `null` | Keyboard shortcut rendered as tabular keycaps on the right. |
| `Keywords` | `string?` | `null` | Additional search terms matched during word-prefix filtering. |
| `Icon` | `SvgDocument?` | `null` | Optional 16 px stroked icon glyph; `null` renders a subtle default mark. |
| `IsSuggested` | `bool` | `false` | When any item sets `IsSuggested`, only suggested items display on an empty query. |
| `Execute` | `Action?` | `null` | Optional direct callback executed when the item is invoked. |

### `AiCommandPaletteLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PaletteName` | `string` | `"Command palette"` | Accessible name of the command palette container. |
| `SearchPlaceholder` | `string` | `—` | Input placeholder in `Search` mode. |
| `AskPlaceholder` | `string` | `—` | Input placeholder in `Ask` mode. |
| `SearchMode` | `string` | `"Search"` | Label for the Search segment of the mode switcher. |
| `AskMode` | `string` | `"Ask AI"` | Label for the Ask AI segment of the mode switcher. |
| `AskAbout` | `Func<string, string>` | `—` | Fallback row formatter (`"Ask AI about “billing”"`). |
| `AskGroup` | `string` | `"Ask AI"` | Section heading above the fallback Ask AI row. |
| `DefaultGroup` | `string` | `"Results"` | Section heading for items without an explicit `Group`. |
| `NoResults` | `Func<string, string>` | `—` | Message displayed when no items match the query. |
| `SuggestedQuestions` | `string` | `"Suggested questions"` | Section heading above suggested questions in Ask AI mode. |
| `Thinking` | `string` | `"Searching your workspace"` | Shimmering status text before the first streamed answer token arrives. |
| `SuggestedActions` | `string` | `"Suggested actions"` | Section heading above follow-up actions beneath an answer. |
| `AnswerFailed` | `string` | `"Couldn't answer"` | Title line when `Responder` throws an exception. |
| `Retry` | `string` | `"Try again"` | Action row label to retry a failed question. |
| `Running` | `Func<string, string>` | `—` | Running action label formatter (`"Create issue in Linear…"`). |
| `Done` | `string` | `"Done"` | Fallback action done label when `Run` returns null or empty. |
| `ActionFailed` | `string` | `"Failed"` | Fallback label when an action's `Run` delegate throws. |
| `Simulated` | `string` | `"Simulated, nothing was sent"` | Meta/announcement text indicating a simulated action or answer. |
| `SourceName` | `Func<int, string, string>` | `—` | Accessible name formatter for source chips and citations (`"Source 2: billing-api #1893"`). |
| `AnsweredBy` | `Func<string, string>` | `—` | Accessible label formatter for the credited model (`"Answered by Claude Sonnet"`). |

### `AiCommandPaletteMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Search` | `0` | Query filters local `Items` with ranked word-prefix matching. |
| `Ask` | `1` | Query is sent as a question to `Responder` and streamed in place. |

### `AiCommandPaletteSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `null` | Simulated workspace pages and commands. |
| `Questions` | `IReadOnlyList<string>?` | `null` | Simulated suggested questions offered when `Ask AI` is empty. |
| `Answers` | `IReadOnlyList<AiCommandPaletteSimulationAnswer>?` | `null` | Canned answers matched by keyword prefixes. |
| `SearchQuery` | `string?` | `null` | Query typed during the auto-playing walkthrough before switching to `Ask AI`. |

### `AiCommandPaletteSimulationAnswer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keywords` | `string?` | `null` | Space-separated keyword prefixes selecting this answer; empty acts as fallback. |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `null` | Sources rendered as numbered chips above the answer. |
| `Text` | `string?` | `null` | Plain text answer with `[n]` citations and optional `{question}` placeholder. |
| `Actions` | `IReadOnlyList<AiCommandPaletteSimulationAction>?` | `null` | Simulated follow-up actions offered beneath the answer. |

### `AiCommandPaletteSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Source display title shown on the chip. |
| `Section` | `string` | `—` | Secondary section or document label. |
| `Id` | `string` | `""` | Optional stable source identifier. |
| `Description` | `string?` | `null` | Longer accessible description for tooltips and citations; falls back to `Section` or `Title`. |
| `Mark` | `SvgDocument?` | `null` | Optional 13 px stroked glyph for the source chip; defaults to a document glyph. |
| `Href` | `string?` | `null` | Optional URI associated with the source. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full pill glides, highlight glides, view crossfades, and per-batch word fades. |
| `Reduced` | `1` | Reduced motion: 24-word chunk steps without per-chunk fades and instant glides. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Command palette](/arc/command-palette): Pure workspace navigation and action menu without Ask AI mode.
- [AI search bar](/arc/ai-search-bar): Inline natural-language search and answer input bar.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent status](/arc/agent-status): Compact live status pill for an active agent run.
- [Dialog](/arc/dialog): Modal overlay container suitable for hosting an elevated command palette.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiCommandPalette.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
