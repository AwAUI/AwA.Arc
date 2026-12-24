---
title: "Source cards"
summary: "Cited web/document source cards with relevance scores."
---

<Demo name="Grounded AI answer with inline SourceCitation pills" />

## When to use

`SourceCards` — Cited web/document source cards with relevance scores.

- Use when you need cited web/document source cards with relevance scores.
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

### Live SourceCardsSimulation replay (Live / Error / Empty)

Watches sources stream into reserved pulsing skeleton slots under 'Searching 3 of 6', finishes with rolling count & duration, streams the cited answer word-by-word with interactive SourceCitation chips, tours two citations (opening the stack), and loops until you interact.

<Demo name="Live SourceCardsSimulation replay (Live / Error / Empty)" />

### Searching, Error with partial results, Empty & Narrow (< 540px)

All official lifecycle states: shimmering 'Searching' with synchronized 1.6s pulsing reserved slots, Error keeping arrived sources with Retry, Empty ('No sources found') with Search again, and automatic 2-column responsive layout below 540px.

<Demo name="Searching, Error with partial results, Empty & Narrow (< 540px)" />

## Anatomy and states

Place SourceCards directly beneath a grounded AI answer (or pass the answer into Content with inline SourceCitation pills) so readers can verify claims via linked highlights, hover/focus passage previews, and overlapping overflow stacks.

`SourceCards` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive hover/focus preview (SourceCardsPreviewEngine): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, `Escape` dismiss, and automatic left/right edge alignment.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive hover/focus preview (SourceCardsPreviewEngine): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, `Escape` dismiss, and automatic left/right edge alignment.
- Place SourceCards directly beneath a grounded AI answer (or pass the answer into Content with inline SourceCitation pills) so readers can verify claims via linked highlights, hover/focus passage previews, and overlapping overflow stacks.
- **Semantic roles**: `listitem`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-busy`, `aria-description`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Responsive card grid (`Max + 1` columns at `>= 540px`, 2 columns below 540px): 78px cards with 14px site mark/monogram, domain, citation chip, 2-line title, 4px entrance rise, 160ms hover wash, and 2px accent highlight outline; pulsing 1.6s reserved skeleton slots while searching; and overlapping ringed favicon stack tile (`"+4 more"`) with rolling count.
- **Responsive**: Interactive hover/focus preview (SourceCardsPreviewEngine): 320ms hover intent, immediate switch + glide between cards, 90ms exit grace, instant keyboard focus open, `Escape` dismiss, and automatic left/right edge alignment.
- **Responsive**: Place SourceCards directly beneath a grounded AI answer (or pass the answer into Content with inline SourceCitation pills) so readers can verify claims via linked highlights, hover/focus passage previews, and overlapping overflow stacks.

## API reference

Public properties and callbacks on `SourceCards`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | Shows `Retry` after a failed search and `Search again` when nothing was found. |
| `Duration` | `TimeSpan?` | `null` | The search duration shown after the count when done (`"7 sources · 2.1s"`). |
| `DurationMs` | `int` | `0` | Backward-compatible millisecond duration (used when Duration is not set). |
| `ErrorText` | `string?` | `null` | The detail shown after `"Search failed"`. |
| `Highlighted` | `int?` | `null` | The 1-based highlighted source number, or `null`. Set directly to hold a highlight. |
| `IsExpanded` | `bool` | `false` | Whether the stack is open and every card is shown. |
| `IsStatusVisible` | `bool` | `true` | Whether the left status line shows; the `Show all` toggle and `Retry` stay visible when needed. |
| `Labels` | `SourceCardsLabels` | `Default` | Full localization table for status words, counts, durations, buttons, accessible names, and polite screen-reader announcements. |
| `Max` | `int` | `3` | Cards shown before the rest collapse into the overlapping favicon stack (coerced to `>= 1`). |
| `MaxCollapsed` | `int` | `3` | Backward-compatible alias for Max. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `OpensLinks` | `bool` | `true` | Whether pressing a card opens its link when unhandled; reflected in card accessible names. |
| `Query` | `string?` | `null` | The search query shown muted after the status while searching or when nothing was found. |
| `Simulation` | `SourceCardsSimulation?` | `null` | Self-playing search, streaming answer with inline citations, citation tours, and loop replay (Live / Error / Empty) while Sources is null. |
| `Status` | `SourceCardsStatus` | `Done (Ready)` | Retrieval state: Searching (spinner + shimmering word + rolling count + pulsing skeletons), Done/Ready, or Error (keeps arrived sources + Retry). |
| `Total` | `int?` | `null` | Expected total sources while searching; drives `"Searching 3 of 7"` and reserves skeleton slots. |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `Default showcase` | Cited sources in 1-based citation order. Supports ObservableCollection/INotifyCollectionChanged for live streaming arrivals. Assign null or empty for 'No sources found'. |
| `Content` | `Node?` | `null` | Optional AI answer placed between status line and grid; inline SourceCitation chips inside automatically register via component context. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Callback invoked when the stack opens or closes. |
| `OnHighlightChanged` | `Action<int?>?` | `null` | Callback invoked when a citation highlights a card or the highlight ends. |
| `OnOpenSource` | `Action<SourceCardsSource, int>?` | `null` | Backward-compatible callback invoked when a card is activated (source, 0-based index). |
| `OnReady` | `Action<SourceCards>?` | `null` | Optional callback invoked after mount with this component instance. |
| `OnRetry` | `Action?` | `null` | Callback invoked when `Retry` or `Search again` is pressed. |
| `OnSourceInvoked` | `Action<SourceCardsSource, int>?` | `null` | Callback invoked when a card is activated (source, 1-based citation number). |
| `Class` | `string?` | `null` | Optional extra CSS classes on the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SourceCardsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `List` | `string` | `—` | The accessible name of the list of cards. |
| `Searching` | `string` | `—` | The status word while the search runs. |
| `Progress` | `Func<int, int?, string>` | `—` | The count while the search runs, from the sources so far and the expected total: "3 of 7"; "3 found" when the total is not known; empty before the first. |
| `Count` | `Func<int, string>` | `—` | The count once the search is done: "1 source", "7 sources". |
| `Duration` | `Func<TimeSpan, string>` | `—` | The time after the count when done: "2.1s", "1m 5s". |
| `Failed` | `string` | `—` | The status word of a failed search. |
| `Empty` | `string` | `—` | The status word of a search that found nothing. |
| `Retry` | `string` | `—` | The button after a failed search. |
| `SearchAgain` | `string` | `—` | The button after a search that found nothing. |
| `ShowAll` | `string` | `—` | The toggle that opens the stack. |
| `ShowLess` | `string` | `—` | The toggle that closes it again. |
| `More` | `Func<int, string>` | `—` | The stack's count: "+4 more". |
| `CardName` | `Func<int, string, string, bool, string>` | `—` | A card's name from its number, title and domain, and whether it opens a link: "2: Request: text() method, webref.example, opens in your browser". |
| `StackName` | `Func<int, string, string>` | `—` | The stack's name from the hidden count and their sites: "4 more sources: WebRef, DevAnswers. Show all". |
| `CitationName` | `Func<int, string, string, string>` | `—` | A citation's name from its number and its source's title and domain (null before the source arrived): "Source 2: Request: text() method, webref.example". |
| `Busy` | `string` | `—` | What the list reports while it fills (its busy state). |
| `AnnounceSearching` | `Func<string, string>` | `—` | Said once when a search starts: "Searching for webhook signature verification". |
| `AnnounceFound` | `Func<int, string>` | `—` | Said once when the search is done: "7 sources found". |
| `AnnounceFailed` | `Func<string, string>` | `—` | Said once when the search failed, with its detail: "Search failed. The provider timed out." |
| `AnnounceSimulated` | `string` | `—` | Said when the self-playing sample starts. |

### `SourceCardsScenario` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Live` | `0` | Searches, streams a cited answer and tours two citations, looping until someone interacts. |
| `Error` | `1` | The search failed: what arrived stays, the reserved slots go, and "Search failed" shows with Retry. |
| `Empty` | `2` | Finds nothing and offers Search again. |

### `SourceCardsSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenario` | `SourceCardsScenario` | `—` | Which story to tell: a live search with a cited answer, a failed search, or an empty one. |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `—` | The sources the search finds, in citation order (source 1 is cited as [1]). |
| `Query` | `string?` | `—` | The query shown while searching. |
| `EmptyQuery` | `string?` | `—` | The query of the empty scenario, one that finds nothing; Query when not set. |
| `Answer` | `string?` | `—` | The answer the live scenario streams, words separated by spaces; a word written as `[n]` (optionally followed by punctuation, as in `[3].`) becomes a SourceCitation of source n. |
| `Duration` | `TimeSpan?` | `—` | The search time the live scenario reports when it finishes ("6 sources · 2.1s"). |
| `ErrorText` | `string?` | `—` | The detail the error scenario shows after "Search failed". |
| `HasStarted` | `bool` | `—` | Whether the story has started since the simulation was made. |
| `Time` | `double` | `—` | The story time in seconds. |
| `Interacted` | `bool` | `—` | Whether someone has pressed or typed inside the cards: the live story then stops touring and looping. |

### `SourceCardsSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Url` | `string` | `—` | Text data supplied by the consuming application. |
| `Site` | `string?` | `—` | Text data supplied by the consuming application. |
| `Snippet` | `string?` | `—` | Text data supplied by the consuming application. |
| `Published` | `string?` | `—` | Text data supplied by the consuming application. |
| `Id` | `string?` | `—` | A stable key; Url when not set. |
| `Icon` | `SvgDocument?` | `—` | The site's mark as a 24 × 24 stroked glyph (Lucide style), drawn at 14px on the card and 16px in the preview. Without it the card draws a lettered disc. |
| `Relevance` | `double?` | `—` | Optional relevance score (0..1) shown as a quiet badge in the preview when provided. |

### `SourceCardsStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Searching` | `0` | The model is searching: a spinner, a shimmering "Searching", a rolling count and reserved slots. |
| `Done` | `1` | The search has finished: "7 sources" and the time, or "No sources found" when nothing came back. |
| `Ready` | `1` | Backward-compatible alias for Done. |
| `Error` | `2` | The search failed: what arrived stays, the reserved slots go, and "Search failed" shows with Retry. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/SourceCards.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
