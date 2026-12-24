---
title: "Source cards"
summary: "Cited web and document source cards beneath an AI answer: cards stream into reserved skeleton slots while searching, overflow collapses into a favicon stack, hovering or focusing lifts a passage preview, and inline [n] SourceCitation pills highlight their card."
---

<Demo name="Grounded AI answer with inline SourceCitation pills" />

## When to use

`SourceCards` renders the web pages or documents an AI answer is grounded on. While retrieval is in progress (`Status = Searching`), a spinner and shimmering `"Searching 3 of 7"` status line sit above reserved pulsing skeleton slots so arriving results fade cleanly into place without shifting layout. Once complete (`Done`), the status reads `"7 sources · 2.1s"`, the answer sits inside `Content` with inline `SourceCitation` `[n]` pills linked automatically via component context, and sources beyond `Max` collapse into an overlapping favicon stack (`"+4 more"`). Hovering or focusing any card lifts a floating passage preview (`Snippet` + optional `Relevance` badge).

- **Citations beneath an AI search or docs assistant answer**: connect inline `[n]` pills directly to verifiable cards.
- **Live retrieval progress** (`"Searching 3 of 8"`) while an agent queries search tools or knowledge bases.
- **Passage verification**: let readers inspect the exact quoted `Snippet` and relevance score before opening the source URL.

## When not to use

- **Full search results pages** with pagination, facets, and filters: use [Search results](/arc/search-results).
- **Inspecting tool arguments and structured tool outputs**: use [Tool call](/arc/tool-call).
- **A single link preview inside regular prose**: use [Hover card](/arc/hover-card) or [Tooltip](/arc/tooltip).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and writing controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Provide `Sources` in 1-based citation order (`Sources[0]` corresponds to `[1]`). Use an `ObservableCollection<SourceCardsSource>` (or any `INotifyCollectionChanged` collection) while `Status` is `Searching` and set `Total` so skeleton slots stay reserved as results arrive; switch `Status` to `Done` and set `Duration` once the model begins answering. Place inline `<SourceCitation Number="1" />` chips inside `Content` to link prose references directly to their cards.

```xml
@using AwA.Arc.Special.Ai

<SourceCards Status="SourceCardsStatus.Done"
             Query="webhook signature verification"
             Duration="TimeSpan.FromSeconds(1.4)"
             Max="3"
             Sources="@_sources"
             OnSourceInvoked="@((src, num) => OpenInReader(src, num))"
             OnHighlightChanged="@(num => LogHighlight(num))">
    <Content>
        <Div Class="text-[14px] leading-[22px] text-foreground">
            <Text>Read the raw request body before parsing JSON </Text>
            <SourceCitation Number="1" />
            <Text> and verify the HMAC header in constant time </Text>
            <SourceCitation Number="2" />
            <Text>.</Text>
        </Div>
    </Content>
</SourceCards>
```

```csharp
var sources = new ObservableCollection<SourceCardsSource>();
var cards = new SourceCards
{
    Sources = sources,
    Query = "webhook signature verification",
    Total = 6,
    Status = SourceCardsStatus.Searching,
    AllowsRetry = true,
    OnSourceInvoked = (source, citationNumber) => OpenReaderPane(source),
    OnRetry = () => RestartSearch(),
};

// As results stream in:
sources.Add(new SourceCardsSource(
    Title: result.Title,
    Url: result.Url,
    Site: result.Site,
    Snippet: result.Passage,
    Relevance: result.Score));

// When retrieval completes:
cards.Duration = elapsed;
cards.Status = SourceCardsStatus.Done;
```

### Anatomy

1. **Status line**: retained status icon (`450°/s` spinner, Globe, CircleAlert, or SearchX), shimmering `"Searching"`, rolling tabular count (`"3 of 7"` / `"7 sources"`), muted `Query` or `"· 2.1s"` / `ErrorText`, plus `Retry` / `Search again` and `Show all` / `Show less`.
2. **Grounded answer (`Content`)**: sits between the status line and the card grid; inline `SourceCitation` pills highlight their target card on hover and lock a `2.6 s` highlight (opening the overflow stack if needed) on click.
3. **Responsive card grid**: `Max + 1` equal columns at `>= 540 px` (2 columns below `540 px`), with 78 px cards showing 14 px site `Icon` (or domain letter disc), domain, `[n]` citation chip, 2-line title, and 2 px accent highlight border.
4. **Overflow stack tile**: overlapping ringed favicon stack (`"+4 more"`) toggling `IsExpanded` to reveal all cards in place.
5. **Passage preview overlay**: floating card anchored automatically left or right after a 320 ms hover intent or immediate keyboard focus, displaying site, title, `Snippet`, and optional `Relevance`.

### Live SourceCardsSimulation replay (Live / Error / Empty)

Assign a `SourceCardsSimulation` with `Sources = null` to play a self-contained story across `SourceCardsScenario.Live` (streaming sources, `"Searching 3 of 6"`, word-by-word cited answer, and citation tour), `Error`, or `Empty`. Simulation cards do not open links and pause automatically once the user interacts.

<Demo name="Live SourceCardsSimulation replay (Live / Error / Empty)" />

### Searching, Error with partial results, Empty & Narrow (< 540px)

During `Searching`, reserved skeleton slots pulse at `1.6 s` until results arrive. On `Error`, arrived sources remain visible, reserved slots clear, and `AllowsRetry` exposes `Retry`. When `Sources` is explicitly `null` or empty in `Done`, the card shows `"No sources found"` with `Search again`. Below `540 px` width, the grid automatically collapses to two columns.

<Demo name="Searching, Error with partial results, Empty & Narrow (< 540px)" />

### Highlighting, custom readers, and design tokens

Set `Highlighted` directly to hold a persistent card highlight (or call `HighlightSource(n)` for a 2.6 s timed highlight). Handle `OnSourceInvoked` (or `OnOpenSource`) and set `OpensLinks="false"` when opening sources inside an in-app reader instead of launching a browser. Replace `Labels` with a `SourceCardsLabels` instance to localize all status words, counts, button text, and accessible names.

`SourceCards` honors `Class` and `Rest`, drawing its retained layers against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

All status crossfades, rolling counts, card arrival rises, skeleton pulses, height glides, and passage preview overlays run on a single `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Arriving source card | Fades in rising `4 px` over `180 ms`; reserved slot fades out over `120 ms` | Fades in without rise | Instant snap |
| Reserved skeleton slots | `1.6 s` pulsing bars | Static slots | Static slots |
| Stack expand/collapse & count roll | Leaving cells fade `120 ms`, grid height glides, counts roll `5 px` in tabular digits | Fades, instant height & counts | Instant snap |
| Passage preview popup | `320 ms` hover intent -> fades and rises `4 px` from `0.98` scale (`160 ms`); glides between cards | Fades without scale/rise | Instant snap |

## Accessibility and keyboard

- **Busy list & hidden skeletons**: the card grid exposes `role="list"`/`listitem` semantics, reports `aria-busy="true"` while `Searching`, and hides reserved skeleton slots from assistive technology (`aria-hidden="true"`).
- **Rich card & citation naming**: each card announces number, title, domain, and whether it opens externally (`Labels.CardName`), while each `SourceCitation` button announces `"Source 2: Title, domain"`; highlights pair color with a visible 2 px outline.
- **Once-per-state announcements**: an `aria-live="polite"` status region announces searching query, total found, empty results, or errors without flooding on every single arriving card.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through `Retry` / `Search again` / `Show all`, inline `SourceCitation` pills, each source card (focus opens its passage preview immediately), and the overflow stack tile. |
| `Enter` / `Space` | Activates `Retry`, `Show all`, highlights a citation's linked card, opens the overflow stack, or invokes a source card. |
| `Escape` | Dismisses the currently open floating passage preview. |

## API reference

Public properties and callbacks on `SourceCards`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | Shows `Retry` after a failed search and `Search again` when nothing was found. |
| `Duration` | `TimeSpan?` | `null` | Search duration displayed after count when done (`"7 sources · 2.1s"`). |
| `DurationMs` | `int` | `0` | Backward-compatible millisecond duration used when `Duration` is unset. |
| `ErrorText` | `string?` | `null` | Detail message shown after `"Search failed"`. |
| `Highlighted` | `int?` | `null` | 1-based highlighted source number, or `null` to clear persistent highlight. |
| `IsExpanded` | `bool` | `false` | Controls whether the overflow stack is expanded to reveal every card. |
| `IsStatusVisible` | `bool` | `true` | Shows or hides the left status line while keeping `Show all` and `Retry` when needed. |
| `Labels` | `SourceCardsLabels` | `Default` | Complete localization table for status words, counts, durations, buttons, and announcements. |
| `Max` | `int` | `3` | Cards shown before remaining sources collapse into the overlapping favicon stack (`>= 1`). |
| `MaxCollapsed` | `int` | `3` | Backward-compatible alias for `Max`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `OpensLinks` | `bool` | `true` | Whether activating a card opens its `Url` when unhandled (reflected in accessible names). |
| `Query` | `string?` | `null` | Search query shown muted beside status while searching or empty. |
| `Simulation` | `SourceCardsSimulation?` | `null` | Self-playing `Live` / `Error` / `Empty` simulation used while `Sources` is `null`. |
| `Status` | `SourceCardsStatus` | `Done` | Retrieval state (`Searching`, `Done`/`Ready`, or `Error`). |
| `Total` | `int?` | `null` | Expected source count while searching (`"Searching 3 of 7"` and reserved slots). |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `Default showcase` | Cited sources in 1-based citation order (supports `INotifyCollectionChanged`); explicit `null` or empty shows `"No sources found"`. |
| `Content` | `Node?` | `null` | Optional AI answer rendered between status line and grid; inline `SourceCitation` pills auto-register via context. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Invoked when the overflow stack expands or collapses. |
| `OnHighlightChanged` | `Action<int?>?` | `null` | Invoked when a card highlight begins or ends. |
| `OnOpenSource` | `Action<SourceCardsSource, int>?` | `null` | Backward-compatible callback invoked when a card is activated (`source`, 0-based index). |
| `OnReady` | `Action<SourceCards>?` | `null` | Optional callback invoked after mount with this component instance. |
| `OnRetry` | `Action?` | `null` | Invoked when `Retry` or `Search again` is pressed. |
| `OnSourceInvoked` | `Action<SourceCardsSource, int>?` | `null` | Invoked when a card is activated (`source`, 1-based citation number). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full arrival rises, skeleton shimmer/pulse, rolling counts, height glides, and preview transitions. |
| `Reduced` | `1` | Reduced motion: quick opacity fades without vertical rise, scale, or rolling counts. |
| `Off` | `2` | Motion disabled: cards, stacks, counts, and previews snap immediately. |

### `SourceCitation` (component)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `int` | `1` | 1-based index of the cited `SourceCardsSource`. |
| `HoverHighlight` | `bool` | `true` | Highlights the linked card while the pointer rests on the citation pill. |
| `OnClick` | `Action<int>?` | `null` | Optional click callback invoked before the owning `SourceCards` highlights the card. |
| `Class` | `string?` | `null` | Extra CSS classes merged onto the citation pill button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched HTML/ARIA attributes forwarded to the pill button. |

### `SourceCardsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `List` | `string` | `—` | Accessible name of the source cards list. |
| `Searching` | `string` | `—` | Status label while `Status` is `Searching`. |
| `Progress` | `Func<int, int?, string>` | `—` | Live count formatter during search (`"3 of 7"` or `"3 found"`). |
| `Count` | `Func<int, string>` | `—` | Final count formatter when done (`"1 source"`, `"7 sources"`). |
| `Duration` | `Func<TimeSpan, string>` | `—` | Search duration formatter appended after count (`"2.1s"`, `"1m 5s"`). |
| `Failed` | `string` | `—` | Status word when `Status` is `Error`. |
| `Empty` | `string` | `—` | Status word when `Done` with zero sources. |
| `Retry` | `string` | `—` | Button label after a failed search. |
| `SearchAgain` | `string` | `—` | Button label when zero sources were found. |
| `ShowAll` | `string` | `—` | Toggle label to expand hidden overflow cards. |
| `ShowLess` | `string` | `—` | Toggle label to collapse expanded cards back into the stack. |
| `More` | `Func<int, string>` | `—` | Overflow stack label formatter (`"+4 more"`). |
| `CardName` | `Func<int, string, string, bool, string>` | `—` | Accessible card name formatter combining number, title, domain, and external-link hint. |
| `StackName` | `Func<int, string, string>` | `—` | Accessible stack tile name formatter (`"4 more sources: WebRef, DevAnswers. Show all"`). |
| `CitationName` | `Func<int, string, string, string>` | `—` | Accessible `SourceCitation` name formatter (`"Source 2: Title, domain"`). |
| `Busy` | `string` | `—` | Busy status phrase reported while retrieving sources. |
| `AnnounceSearching` | `Func<string, string>` | `—` | Polite announcement formatter when a search starts. |
| `AnnounceFound` | `Func<int, string>` | `—` | Polite announcement formatter when search finishes. |
| `AnnounceFailed` | `Func<string, string>` | `—` | Polite announcement formatter when search fails. |
| `AnnounceSimulated` | `string` | `—` | Announcement emitted when a self-playing simulation starts. |

### `SourceCardsScenario` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Live` | `0` | Streams sources, streams a cited answer, and tours two citations in a loop until interaction. |
| `Error` | `1` | Simulates a failed search preserving arrived cards and offering `Retry`. |
| `Empty` | `2` | Simulates an empty search result offering `Search again`. |

### `SourceCardsSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenario` | `SourceCardsScenario` | `—` | Scenario played by the simulation (`Live`, `Error`, or `Empty`). |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `—` | Sources revealed in 1-based citation order during the simulation. |
| `Query` | `string?` | `—` | Query displayed during `Searching`. |
| `EmptyQuery` | `string?` | `—` | Query displayed in `Empty` scenario (`Query` when unset). |
| `Answer` | `string?` | `—` | Word-streamed answer where tokens formatted as `[n]` become interactive `SourceCitation` pills. |
| `Duration` | `TimeSpan?` | `—` | Reported retrieval duration once `Live` finishes (`"6 sources · 2.1s"`). |
| `ErrorText` | `string?` | `—` | Detail message displayed after `"Search failed"` in `Error` scenario. |
| `HasStarted` | `bool` | `—` | True once the simulation has begun playing. |
| `Time` | `double` | `—` | Current simulation timeline position in seconds. |
| `Interacted` | `bool` | `—` | True once the user interacts, halting automatic tours and loops. |

### `SourceCardsSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Page or document title rendered across up to two lines. |
| `Url` | `string` | `—` | Canonical source URL opened when `OpensLinks` is true and unhandled. |
| `Site` | `string?` | `—` | Short site/publisher name (`"WebRef"`); falls back to host from `Url`. |
| `Snippet` | `string?` | `—` | Quoted passage shown in the floating hover/focus preview. |
| `Published` | `string?` | `—` | Optional publication date string displayed in preview metadata. |
| `Id` | `string?` | `—` | Optional stable key (`Url` when omitted). |
| `Icon` | `SvgDocument?` | `—` | Optional 24 × 24 stroked site glyph rendered at 14 px on cards and 16 px in preview; `null` draws a letter disc. |
| `Relevance` | `double?` | `—` | Optional relevance score (`0..1`) displayed as a quiet badge in the preview. |

### `SourceCardsStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Searching` | `0` | Active search: spinner, shimmering `"Searching"`, rolling count, and pulsing reserved slots. |
| `Done` | `1` | Search completed: `"7 sources · 2.1s"`, or `"No sources found"` when empty. |
| `Ready` | `1` | Backward-compatible alias for `Done`. |
| `Error` | `2` | Search failed: retains arrived cards, clears reserved slots, and shows `"Search failed"` with optional `Retry`. |

## Related

- [Search results](/arc/search-results): Full paginated search result list with filters and sorting.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and output card.
- [Hover card](/arc/hover-card): Standalone floating preview overlay triggered on hover or focus.
- [Agent plan](/arc/agent-plan): Step-by-step execution plan followed during multi-source research.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/SourceCards.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
