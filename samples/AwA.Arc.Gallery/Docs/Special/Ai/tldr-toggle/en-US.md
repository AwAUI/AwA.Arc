---
title: "TL;DR toggle"
summary: "Article reader card that streams an AI summary or key points checklist in place of the full text, with a length slider and source paragraph jump links."
---

<Demo name="Interactive Playground" />

## When to use

`TldrToggle` is an article card featuring a **Full / Summary / Key points** mode switcher and a 1–5 length slider. Switching modes streams an AI summary or ranked key points in place of the article body while the card height springs smoothly to fit; each key point links back to its source paragraph (`¶ N`), scrolling to and highlighting it when switched back to `Full` mode.

- **On-demand summary or takeaways**: Place above or inline with a long-form article, engineering post, doc, or support report.
- **Verifiable AI claims**: Link each key-point bullet back to the exact paragraph it came from so readers can audit the source.
- **Reader-controlled density**: Let readers tune summary length (`~35–130` words or `3–7` key points) with a single slider without re-prompting.

## When not to use

- **Open-ended Q&A over a document**: Use [Ai answer](/arc/ai-answer) or [Chat thread](/arc/chat-thread) instead.
- **Very short blurbs**: Content of only one or two sentences gains nothing from a summary toggle.
- **Digesting many documents at once**: Use a compact list or feed layout rather than one full article card per item.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and writing controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

With no custom `Article` set, `TldrToggle` plays `Simulation` (`TldrToggleSimulation.CreateDefault()`). Configure initial mode, summary length, reduction badge, copy button, and `AutoPlay` directly in `.awaui` markup:

```xml
@using AwA.Arc.Special.Ai

<TldrToggle
    Mode="TldrMode.Full"
    Length="2"
    ShowReductionPill="true"
    ShowCopyButton="true"
    AutoPlay="false" />
```

### Programmatic C# usage

Pass a `TldrArticle` whose paragraphs carry stable `Id`s, and wire `Summarizer` to stream `TldrStreamEvent` chunks (`OfText` for summary prose, or `OfPoint(paragraphId)` followed by `OfText` for key points):

```csharp
using AwA.Arc.Special.Ai;

var card = new TldrToggle
{
    Article = new TldrArticle(
        Title: post.Title,
        Paragraphs: post.Paragraphs.Select(p => new TldrParagraph(p.Id, p.Text)).ToList(),
        SourceName: "Engineering blog",
        AuthorName: post.Author,
        Date: "Oct 21, 2026"),
    Model = new TldrModel("GPT-6 Luna", ArcIcons.Sparkles),
    Summarizer = request => summaryService.StreamTldrAsync(request),
    OnJumpToParagraph = paragraphId => telemetry.Track("tldr_jump", paragraphId),
    OnCompleted = completed => cache.Store(completed.Mode, completed.Length, completed.Text),
};
```

If your provider returns a complete string or point list instead of streaming tokens, wrap it with `TldrStreams.FromResult(text, request.CancellationToken)` or `TldrStreams.FromResult(points, request.CancellationToken)` so the card still streams in smooth 3–8 word chunks.

## Examples

### AutoPlay Editorial Simulation

With `AutoPlay="true"` (or a `Simulation` set), the card automatically switches from `Full` to `Summary` one second after mounting unless the reader interacts first. Results are cached per `(Mode, Length)` pair so toggling back is instantaneous.

<Demo name="AutoPlay Editorial Simulation" />

### Key Points Checklist & Source Jump

Streams ranked takeaways in article order, ticking each row from a dashed circle to a check mark as it finishes, and reveals interactive `¶ N` jump links that switch back to `Full` mode and highlight the source paragraph.

<Demo name="Key Points Checklist & Source Jump" />

## Anatomy and states

1. **Header**: Optional source mark (`14 × 14` stroked icon or tinted initial monogram), source name, publication date, automatic or explicit reading time (`230 WPM`), `20/28 px` headline (`aria-level="2"`), and author initials + name row.
2. **Controls row**: Gliding **Full / Summary / Key points** `tablist` (`0.26 s` critically damped settle spring) paired with a `1–5` length `slider` (disabled in `Full` mode; stacks full-width below `520 px`).
3. **Body surface**: Retained `DrawingSurface` wrapped in a `0.26 s` bounce-free height-spring container. Displays the full article, shimmering `"Reading the article"` thinking state, 3–8 word streaming chunks (`140 ms` fades), key-point checklist with pre-allocated `¶ N` jump buttons, or a `role="alert"` error banner with **Try again**.
4. **Footer**: Semantic status glyph + shimmering `Writing` / `Thinking` label, optional word and reading-time reduction badge (`ShowReductionPill`), optional `Model` credit, **Stop** (`Escape`), **Regenerate**, and **Copy → Check** (`ShowCopyButton`).

### Caching, Stop, and Regenerate

Completed runs are cached per `(Mode, Length)` key, so revisiting a previously generated length or mode displays immediately without re-invoking `Summarizer`. Calling `Regenerate()` (or clicking the refresh button) clears that cache entry and streams a fresh pass. `Stop()` (or pressing `Escape`) cancels the active `CancellationToken` while preserving streamed text; `Mode`, `Length`, or `Article` changes and unmount also cancel in-flight requests.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All animations run on a single shared `UIClock` loop with zero per-frame DOM rebuilds and obey `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Body height morph | `0.26 s` bounce-free spring when swapping views or streaming | Immediate | Immediate |
| Mode switcher pill | Glides on `0.26 s` critically damped spring | Jumps to active tab | Immediate |
| Streamed chunks | 3–8 word chunks fade in over `140 ms` | Immediate text append | Immediate |
| Thinking / Writing shimmer | Soft luminance sweep across body line / footer label | Static text | Static text |
| Key point completion | Dashed circle fades/scales into check on spring | Immediate swap | Immediate |
| Paragraph jump highlight | Highlight fades in (`160 ms`), holds (`1400 ms`), fades out (`600 ms`) | Fades without motion | Instant highlight |

## Accessibility and keyboard

- The mode switcher uses `role="tablist"` / `role="tab"` with `aria-selected`, `aria-pressed`, and roving `tabindex`; the length control uses `role="slider"` with `aria-valuemin="1"`, `aria-valuemax="5"`, `aria-valuenow`, and spoken value text (`"~60 words"` or `"4 points"`).
- A polite live region (`role="status"`, `aria-live="polite"`) announces run start, completion counts, stop, and simulated status without spamming individual streamed chunks.
- Failures render inside a `role="alert"` container paired with an explicit **Try again** button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the mode switcher, length slider, `¶ N` jump buttons, and footer actions (Stop, Regenerate, Copy). |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Switches between Full, Summary, and Key points on the mode switcher, or steps the length slider between `1` and `5`. |
| `Home` / `End` | Jumps to the first/last mode tab or shortest/longest length (`1` or `5`). |
| `Enter` / `Space` | Activates focused mode tabs, `¶ N` paragraph jump links, or footer buttons. |
| `Escape` | Stops an active streaming run (`Stop()`) while keeping already streamed content. |

## Responsive and performance notes

- **Responsive breakpoints**: The card fills its container up to `680 px`. Below `520 px` (`Narrow`), the length slider stacks full-width below the mode switcher; below `440 px` (`Compact`), card padding tightens cleanly and footer model credits yield space to status and actions.
- **Zero per-frame DOM rebuilds**: All body prose, key-point checklists, reduction pills, status labels, and copy morphs render on retained `DrawingSurface` layers while pre-allocated jump buttons reposition imperatively (`BuildCount` stays constant).

## API reference

Public properties and callbacks on `TldrToggle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Article` | `TldrArticle?` | `null` | Article title, paragraphs with stable ids, and optional metadata; `null` plays `Simulation`. |
| `AutoPlay` | `bool?` | `null` | Automatically opens `Summary` 1 s after mount unless touched; `null` enables autoplay only when `Simulation` is supplied. |
| `IsSimulated` | `bool?` | `null` | Marks announcements and errors as simulated; `null` infers from `Simulation` or missing `Summarizer`. |
| `Labels` | `TldrToggleLabels` | `Default` | Localization table for visible labels, tooltips, length formatters, and announcements. |
| `Length` | `int` | `2` | Summary length `1..5` (`~35`, `60`, `85`, `100`, `130` words; or `3..7` key points). |
| `Mode` | `TldrMode` | `Full` | Initial active view (`Full`, `Summary`, or `KeyPoints`). |
| `Model` | `TldrModel?` | `null` | Model name, mark, and optional accent tint credited in the footer; `null` uses simulation model. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `ShowCopyButton` | `bool` | `true` | Shows the Copy → Check spring-morph button in the footer. |
| `ShowReductionPill` | `bool` | `true` | Shows the word and reading-time reduction badge when summarized. |
| `Simulation` | `TldrToggleSimulation?` | `CreateDefault()` | Pre-authored editorial article, model credit, 5 length-tuned summaries, and ranked key points. |
| `OnCompleted` | `Action<TldrCompletedEvent>?` | `null` | Invoked when a summary or key-points run finishes and is cached. |
| `OnCopy` | `Action<string>?` | `null` | Invoked when the Copy button copies the active summary or checklist. |
| `OnJumpToParagraph` | `Action<string>?` | `null` | Invoked when a key point's `¶` link jumps back to a source paragraph id. |
| `OnLengthChanged` | `Action<int>?` | `null` | Invoked when the summary length (`1..5`) changes. |
| `OnModeChanged` | `Action<TldrMode>?` | `null` | Invoked when the reading mode changes. |
| `OnReady` | `Action<TldrToggle>?` | `null` | Invoked once on mount with the live `TldrToggle` instance. |
| `Summarizer` | `TldrSummarizer?` | `null` | Async streaming summarizer delegate yielding `TldrStreamEvent` chunks. |
| `Class` | `string?` | `null` | Additional CSS utility classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full height spring, chunked text fades, shimmer, and tick morphs. |
| `Reduced` | `1` | Reduced motion: opacity fades without height springs or shimmer. |
| `Off` | `2` | Motion disabled: views, height, and text swap immediately. |

### `TldrArticle` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Article headline rendered in the card header. |
| `Paragraphs` | `IReadOnlyList<TldrParagraph>` | `—` | Ordered article paragraphs with stable `Id`s for source jumping. |
| `SourceName` | `string?` | `null` | Publication or source name shown beside `SourceMark`. |
| `AuthorName` | `string?` | `null` | Author display name rendered with initials or avatar in the header. |
| `Date` | `string?` | `null` | Formatted publication date string. |
| `ReadingTime` | `string?` | `null` | Explicit reading-time string; `null` computes automatically at 230 WPM. |
| `SummaryText` | `string?` | `null` | Optional pre-computed summary fallback text. |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `null` | Optional pre-computed key-points fallback list. |
| `SourceMark` | `SvgDocument?` | `null` | Optional `14 × 14` stroked source mark; `null` renders a tinted initial square. |
| `AuthorAvatarUrl` | `string?` | `null` | Optional author avatar URL; `null` renders author initials. |

### `TldrCompletedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mode` | `TldrMode` | `—` | Completed mode (`Summary` or `KeyPoints`). |
| `Length` | `int` | `—` | Requested length `1..5` for the completed run. |
| `Text` | `string` | `—` | Final prose summary or formatted key-points text. |
| `Points` | `IReadOnlyList<TldrKeyPoint>?` | `null` | Completed key-point items when `Mode` is `KeyPoints`. |
| `Words` | `int` | `—` | Word count of the completed result. |

### `TldrKeyPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceId` | `string?` | `—` | Paragraph `Id` in `TldrArticle.Paragraphs` linked by the `¶` jump button. |
| `Text` | `string` | `—` | Key-point summary text. |
| `Source` | `string?` | `—` | Alias for `SourceId`. |

### `TldrMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Displays the complete article paragraph by paragraph. |
| `Summary` | `1` | Streams a length-tuned prose summary in place of the article. |
| `KeyPoints` | `2` | Streams a checklist of key points linked back to source paragraphs. |

### `TldrModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Model display name credited in the card footer. |
| `Mark` | `SvgDocument?` | `null` | Optional `24 × 24` stroked model glyph; `null` defaults to sparkles. |
| `MarkColor` | `Color?` | `null` | Optional explicit tint for `Mark`. |

### `TldrParagraph` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable paragraph identifier targeted by `TldrKeyPoint.SourceId` and `JumpTo`. |
| `Text` | `string` | `—` | Paragraph body copy. |

### `TldrToggleLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Full` | `string` | `"Full"` | Segment label for full article mode. |
| `Summary` | `string` | `"Summary"` | Segment label for prose summary mode. |
| `KeyPoints` | `string` | `"Key points"` | Segment label for key-points checklist mode. |
| `ModeGroup` | `string` | `"Reading mode"` | Accessible `aria-label` of the mode `tablist`. |
| `Length` | `string` | `"Length"` | Accessible `aria-label` of the length slider. |
| `LengthValue` | `Func<TldrMode, int, string>` | `—` | Formats the displayed/spoken slider value (`"~60 words"`, `"4 points"`). |
| `ReadingTime` | `Func<int, string>` | `—` | Formats computed reading time from whole minutes (`"5 min read"`). |
| `Reading` | `string` | `"Reading the article"` | Shimmering body placeholder text during the `Thinking` phase. |
| `Thinking` | `string` | `"Thinking"` | Footer status text while waiting for the first stream chunk. |
| `Writing` | `string` | `"Writing"` | Shimmering footer status text while chunks stream in. |
| `FullArticle` | `string` | `"Full article"` | Footer status text when viewing `Full` mode. |
| `Words` | `Func<int, string>` | `—` | Footer status text for a completed summary (`"58 words"`). |
| `Points` | `Func<int, string>` | `—` | Footer status text for a completed checklist (`"4 key points"`). |
| `Stopped` | `string` | `"Stopped"` | Footer status text after stopping an active stream. |
| `Failed` | `string` | `"Couldn't summarize"` | Footer status text when the summarizer throws. |
| `Stop` | `string` | `"Stop"` | Label of the Stop button while streaming. |
| `Regenerate` | `string` | `"Regenerate"` | Accessible name and tooltip of the regenerate button. |
| `Copy` | `string` | `"Copy"` | Idle label of the Copy button. |
| `Copied` | `string` | `"Copied"` | Temporary confirmation label after copying. |
| `TryAgain` | `string` | `"Try again"` | Retry button label inside the failure alert. |

### `TldrToggleSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Article` | `TldrArticle?` | `null` | Editorial article shown and summarized during the simulation. |
| `Model` | `TldrModel?` | `null` | Model credited in the footer when `TldrToggle.Model` is `null`. |
| `Summaries` | `IReadOnlyList<string>?` | `null` | Pre-authored prose summaries for lengths `1..5` (~35–130 words). |
| `KeyPoints` | `IReadOnlyList<TldrKeyPoint>?` | `null` | Ranked key points (top 3–7 taken by `Length`, displayed in article order). |
| `ThinkTime` | `TimeSpan` | `0.7 s` | Simulated thinking delay before the first streamed chunk arrives. |

## Related

- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought disclosure block for model thinking.
- [Segmented control](/arc/segmented-control): Gliding pill switcher used for view and mode selection.
- [Slider](/arc/slider): Continuous or stepped numeric slider control.
- [Copy button](/arc/copy-button): One-click copy button with inline check confirmation.
- [Ai answer](/arc/ai-answer): Structured AI response card with citations and follow-ups.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/TldrToggle.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
