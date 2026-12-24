---
title: "Meeting summary"
summary: "Structured AI meeting notes with platform metadata, attendee avatars, streaming Summary, Decisions, and Action items linked to timestamped transcript quotes, checkboxes, and tracker export."
---

<Demo name="Interactive Playground" />

## When to use

`MeetingSummary` presents the structured recap an AI notetaker produces after a call. The header displays a `36 px` platform mark tile, meeting title, date/duration metadata, and an attendee avatar stack. Following an optional `1 s` shimmering summarizing pass, three sections—**Summary**, **Decisions**, and **Action items**—stream in `3–8` words at a time (`34 ms` tick, `140 ms` per-chunk fade-in). Every bullet can carry a `MeetingSummaryQuote` timestamp button that opens the exact transcript quote on hover or focus, while action items support stroke-drawn check-off animations, rolling completion counters, and multi-target tracker export (`SendTargets` / `SendHandler`).

- **Post-call recaps**: embed structured call notes in a CRM, recruiting pipeline, meeting recorder, or team workspace.
- **Decision-to-ticket workflows**: turn action items with owners and due dates directly into tracked issues or docs (`Linear`, `Issues`, `Docs`, or custom `MeetingSummarySendTarget` destinations).
- **Verifiable AI summaries**: let readers cross-check any bullet or decision against the exact timestamped speaker quote from the transcript.

## When not to use

- **Live rolling captions during an ongoing call**: render a streaming transcript view while the meeting is still active.
- **A general checklist without meeting context**: use [Checkbox](/arc/checkbox) rows inside a plain list.
- **Long multi-chapter editorial documents**: render a full document layout rather than a summary card.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<MeetingSummary Meeting="@_notes"
                Status="@_status"
                ModelName="Claude Sonnet 4"
                SendTargetName="Linear"
                StreamIn="true"
                SendHandler="@ExportActionItemAsync"
                OnActionItemChanged="@HandleItemChecked"
                OnRegenerate="@HandleRegenerate" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var card = new MeetingSummary
{
    ModelName = "Claude Sonnet 4",
    SendTargetName = "Linear",
    Meeting = new MeetingSummaryData(
        Title: "Onboarding flow review",
        DateLabel: "Tue, Oct 27 · 10:30 AM",
        DurationLabel: "48 min",
        Attendees:
        [
            new MeetingAttendee("ines", "Ines Duarte", "Design"),
            new MeetingAttendee("kofi", "Kofi Mensah", "Engineering"),
        ],
        Summary:
        [
            new MeetingSummaryPoint("s1", "Most new teams stall on the invite step.",
                new MeetingSummaryQuote("ines", TimeSpan.FromSeconds(252), "Seven of the ten teams got stuck on invites.")),
        ],
        Decisions:
        [
            new MeetingSummaryPoint("d1", "Move team invites after first project creation."),
        ],
        ActionItems:
        [
            new MeetingActionItem("a1", "Move the invite step after project creation", "kofi", new DateOnly(2026, 11, 3)),
        ])
    {
        Platform = "Video call",
        StartsAt = new DateTime(2026, 10, 27, 10, 30, 0),
        DurationMinutes = 48,
        TranscriptWords = 4_812,
    },
    SendHandler = async (item, target, cancellationToken) =>
    {
        var issue = await tracker.CreateAsync(item.Text, target.Id, cancellationToken);
        return new MeetingSummarySendResult(issue.Key, issue.Url);
    },
    OnActionItemChanged = (item, done) => Log($"{item.Id} -> {done}"),
    OnActionItemSent = (item, target, result, isSim) => Log($"Sent {item.Id} to {target.Name}: {result?.Reference}"),
};
```

Drive `Status` explicitly (`Summarizing`, `Ready`, `Error`) or wire `Summarizer` (`Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>?`) so the card plays the summarizing pass until your first yielded snapshot arrives, then streams progressive updates smoothly. Leaving `Meeting` and `Summarizer` `null` plays the default `Simulation` unless `Simulation = null` is set explicitly to show the empty no-transcript state (`"No transcript to summarize"`).

### Anatomy

1. **Header**: `36 px` platform mark tile (`PlatformMark` or default video glyph), `Title` (`h2`), platform/date/duration metadata, and attendee `Avatar` stack (`Attendees`).
2. **Body**: switches cleanly between the shimmering **Summarizing** skeleton (`3` breathing bars), **Summary / Decisions / Action items** sections (omitting empty sections), **Error** state with `ErrorText` and **Try again**, and **Empty** no-transcript state.
3. **Action item rows**: `16 px` stroke-drawn checkbox (`32 px` hit area) with `240 ms` left-to-right strikethrough sweep, clickable timestamp quote button (`OnQuoteOpened`), owner/due metadata, and per-target send buttons (`Idle` → `Sending` spinner → `Sent` chip with reference key or `Failed` Retry).
4. **Footer**: model attribution (`ModelName`), `TranscriptWords` count, rolling tabular completion counter, Copy → Check morph button (`OnCopy`), and **Regenerate** (`OnRegenerate`).

## Examples

### Streaming Pass & Replay

With `AutoPlay="true"` and `StreamIn="true"`, `MeetingSummary` opens with a `1 s` shimmering summarizing pass, streams every summary point, decision, and action item in `3–8` word chunks (`34 ms` tick, `140 ms` per-chunk fade-in), and lets users click **Regenerate** in the footer to replay or re-run `Summarizer`.

<Demo name="Streaming Pass & Replay" />

### Summarizing, Error & Empty States

| `MeetingSummaryStatus` | Body rendered |
| --- | --- |
| `Summarizing` | Retained shimmering `"Summarizing transcript"` label above 3 breathing skeleton bars |
| `Ready` | Summary, Decisions, and Action items (empty sections omitted) |
| `Ready` (with `IsEmpty == true`) | `"No transcript to summarize"` empty state |
| `Error` | `"Couldn't summarize this meeting"`, `ErrorText`, and **Try again** |

Below `520 px`, action item owners shorten to first names (keeping full names for screen readers) so metadata stays on one line; below `460 px`, the attendee avatar stack moves cleanly beneath the date line.

<Demo name="Summarizing, Error & Empty States" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnActionItemChanged`, `OnActionItemSent`, `OnCopy`, `OnQuoteOpened`, `OnReady`, `OnRegenerate`, `OnSendActionItem`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers run via a single `UIClock` loop with zero per-frame DOM rebuilds and zero idle timers once settled:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| `Summarizing` skeleton | Shimmering label + 3 breathing skeleton bars (`~1 s`) | Same duration, no shimmer | Static skeleton |
| Word-chunk streaming | `3–8` words every `34 ms`, `140 ms` fade-in per chunk | Whole notes appear at once | Whole notes appear at once |
| Check / uncheck action item | `160 ms` fill, `200 ms` check draw, `240 ms` `1 px` strikethrough sweep (`120 ms` reverse) | End state immediately | End state immediately |
| Send target button | Mark, spinner, and sent reference chip crossfade inside smooth width transition | Short crossfade, instant width | Immediate |
| Transcript quote card | Fades in `160 ms` with `3 px` rise on hover/focus; flips above when space is tight | Fades in without rise | Immediate |

## Accessibility and keyboard

- Presents as a named region with the meeting title as a level-2 heading and each active section (`Summary`, `Decisions`, `Action items`) as a level-3 heading.
- Timestamp buttons expose `aria-expanded` while their transcript quote card is open; checkboxes use the `checkbox` role (`aria-checked`) with a `32 px` touch target and label including the action item text.
- A polite live region (`aria-live="polite"`) announces summarizing, completion, checked items, and tracker exports (noting simulated sends when `SendHandler` is `null`), while send errors pair an alert glyph with **Retry** rather than color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across attendee stack, timestamp quote buttons, action-item checkboxes, send buttons, Copy, and Regenerate. |
| Focus timestamp button | Opens the transcript quote card for that bullet or action item. |
| `Enter` / `Space` | Pins/closes a timestamp quote, toggles an action-item checkbox, or sends an item to the focused target. |
| `Escape` | Closes an open transcript quote card. |

## API reference

Public properties and callbacks on `MeetingSummary`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Automatically plays the summarizing pass and word-chunk stream when mounted. |
| `ErrorText` | `string?` | `null` | Error message displayed when `Status` is `Error`. |
| `Labels` | `MeetingSummaryLabels` | `Default` | Label and localization strings consumed by the component. |
| `Meeting` | `MeetingSummaryData?` | `null` | Structured meeting notes; defaults to sample notes unless `Simulation` is explicitly set to `null`. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Model name credited in the footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional `Full` / `Reduced` / `Off` motion level override. |
| `SendTargetName` | `string` | `"Linear"` | Tracker destination label shown on the primary send button when `SendTargets` is `null`. |
| `Simulation` | `MeetingSummarySimulation?` | `null` | Simulation played when `Meeting` and `Summarizer` are `null`; set `null` explicitly for the empty state. |
| `Status` | `MeetingSummaryStatus?` | `null` | Explicit status override (`Summarizing`, `Ready`, `Error`); `null` allows `AutoPlay` and `Summarizer` to drive state. |
| `StreamIn` | `bool` | `true` | Streams notes `3–8` words per `34 ms` tick when transitioning from `Summarizing` to `Ready`. |
| `TranscriptWords` | `int` | `0` | Optional transcript word count override; falls back to `Meeting.TranscriptWords`. |
| `SendTargets` | `IReadOnlyList<MeetingSummarySendTarget>?` | `[Issues, Docs]` | Tracker and docs destinations for action items. |
| `OnActionItemChanged` | `Action<MeetingActionItem, bool>?` | `null` | Invoked when an action item checkbox is toggled. |
| `OnActionItemSent` | `Action<MeetingActionItem, MeetingSummarySendTarget, MeetingSummarySendResult?, bool>?` | `null` | Invoked when an action item send completes with item, target, result, and `isSimulated`. |
| `OnCopy` | `Action<string>?` | `null` | Invoked with formatted plain-text notes when **Copy** is clicked. |
| `OnQuoteOpened` | `Action<MeetingSummaryPoint, MeetingSummaryQuote>?` | `null` | Invoked when a transcript quote card opens. |
| `OnReady` | `Action<MeetingSummary>?` | `null` | Invoked once the component has mounted. |
| `OnRegenerate` | `Action?` | `null` | Invoked when **Regenerate** or **Try again** is clicked. |
| `OnSendActionItem` | `Action<MeetingActionItem, string>?` | `null` | Invoked when an action item is exported with its resulting reference string. |
| `SendHandler` | `Func<MeetingActionItem, MeetingSummarySendTarget, CancellationToken, Task<MeetingSummarySendResult?>>?` | `null` | Custom async export handler; simulated on `UIClock` when `null`. |
| `Summarizer` | `Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>?` | `null` | Async streaming delegate yielding progressive `MeetingSummaryData` snapshots. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full word streaming, shimmering skeleton, stroke-drawn checks, strikethrough sweeps, and springs. |
| `Reduced` | `1` | Reduced motion: whole notes appear immediately, short crossfades, no shimmer or strikethrough sweep. |
| `Off` | `2` | Motion disabled: all notes, checkboxes, quotes, and send states snap immediately. |

### `MeetingActionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for tracking completion and send states. |
| `Text` | `string` | `—` | Action item task description text. |
| `OwnerId` | `string?` | `—` | Optional `MeetingAttendee.Id` of the assigned owner. |
| `Due` | `string?` | `—` | Formatted due-date string shown under the action item. |
| `IsDone` | `bool` | `—` | Initial completion checkbox state. |
| `Quote` | `MeetingSummaryQuote?` | `—` | Optional backing transcript quote linked to the timestamp button. |
| `DueDate` | `DateOnly?` | `—` | Optional structured due date formatted via `MeetingSummaryLabels.Due`. |

### `MeetingAttendee` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable attendee identifier referenced by `OwnerId` and `SpeakerId`. |
| `Name` | `string` | `—` | Full participant name (abbreviated to first name in compact `< 520 px` metadata). |
| `Role` | `string?` | `—` | Optional team or role subtitle shown in tooltips and quotes. |
| `AvatarUrl` | `string?` | `—` | Optional avatar image URL; initials are drawn when `null`. |

### `MeetingSummaryData` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Meeting title rendered in the card header. |
| `DateLabel` | `string` | `—` | Formatted date string used when `StartsAt` is `null`. |
| `DurationLabel` | `string` | `—` | Formatted duration string used when `DurationMinutes` is `0`. |
| `Attendees` | `IReadOnlyList<MeetingAttendee>` | `—` | Participants displayed in the header avatar stack. |
| `Summary` | `IReadOnlyList<MeetingSummaryPoint>` | `—` | Bullet points rendered in the **Summary** section. |
| `Decisions` | `IReadOnlyList<MeetingSummaryPoint>` | `—` | Bullet points rendered in the **Decisions** section. |
| `ActionItems` | `IReadOnlyList<MeetingActionItem>` | `—` | Interactive tasks rendered in the **Action items** section. |
| `Platform` | `string` | `—` | Meeting platform name (`"Video call"`, `"Google Meet"`, `"Zoom"`); empty hides it. |
| `PlatformMark` | `SvgDocument?` | `—` | Custom `24 × 24` stroked platform mark; `null` draws the default video glyph. |
| `StartsAt` | `DateTime?` | `—` | Optional structured start timestamp formatted via `Labels.StartsAt`. |
| `DurationMinutes` | `int` | `—` | Optional structured call duration in minutes formatted via `Labels.Duration`. |
| `TranscriptWords` | `int` | `—` | Transcript word count shown in the footer (`0` hides it). |
| `IsEmpty` | `bool` | `—` | True when `Summary`, `Decisions`, and `ActionItems` are all empty. |

### `MeetingSummaryLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Summary` | `string` | `—` | Heading for the **Summary** section. |
| `Decisions` | `string` | `—` | Heading for the **Decisions** section. |
| `ActionItems` | `string` | `—` | Heading for the **Action items** section. |
| `Summarizing` | `string` | `—` | Shimmering label shown during the `Summarizing` pass. |
| `ErrorTitle` | `string` | `—` | Error state headline (`"Couldn't summarize this meeting"`). |
| `ErrorFallback` | `string` | `—` | Fallback error message when `ErrorText` is `null`. |
| `TryAgain` | `string` | `—` | Retry button label in the error state. |
| `EmptyTitle` | `string` | `—` | Empty no-transcript state headline. |
| `EmptyText` | `string` | `—` | Empty no-transcript state body text. |
| `Regenerate` | `string` | `—` | Footer Regenerate button label and tooltip. |
| `Copy` | `string` | `—` | Footer Copy button label and tooltip. |
| `Copied` | `string` | `—` | Temporary confirmation label after copying notes. |
| `SummarizedBy` | `Func<string, string>` | `—` | Formats the footer model credit (`"Summarized by Claude Sonnet 4"`). |
| `Words` | `Func<int, string>` | `—` | Formats the footer transcript word count (`"4,812 words"`). |
| `Duration` | `Func<int, string>` | `—` | Formats call duration in minutes (`"34 min"`, `"1 h 05 min"`). |
| `StartsAt` | `Func<DateTime, string>` | `—` | Formats the local start timestamp in the header. |
| `Due` | `Func<DateOnly, string>` | `—` | Formats structured `DateOnly` due dates (`"Due Oct 31"`). |
| `Attendees` | `string` | `—` | Accessible name of the attendee avatar stack. |
| `ShowQuote` | `Func<string, string>` | `—` | Accessible name formatter for timestamp buttons (`"Show quote at 12:04"`). |
| `UnknownSpeaker` | `string` | `—` | Fallback speaker label in a quote card when `SpeakerId` does not match an attendee. |

### `MeetingSummaryPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable point identifier used for streaming diffing and quote toggles. |
| `Text` | `string` | `—` | Bullet text displayed in Summary or Decisions. |
| `Quote` | `MeetingSummaryQuote?` | `—` | Optional timestamped transcript quote backing this bullet. |

### `MeetingSummaryQuote` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SpeakerId` | `string` | `—` | `MeetingAttendee.Id` of the speaker quoted. |
| `Timestamp` | `string` | `—` | Formatted timestamp string shown in the quote button (`"4:12"`). |
| `Text` | `string` | `—` | Verbatim transcript excerpt displayed in the quote card. |
| `At` | `TimeSpan?` | `—` | Optional recording offset; formatted via `Timestamp` when provided. |
| `EffectiveTimestamp` | `string` | `—` | Resolved display timestamp (`Timestamp` or formatted `At`). |

### `MeetingSummarySendResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reference` | `string?` | `—` | Returned tracker key or reference badge (`"ENG-31"`). |
| `Url` | `Uri?` | `—` | Optional destination link opened when clicking the sent chip. |

### `MeetingSummarySendTarget` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable target identifier (`"issues"`, `"docs"`, `"linear"`). |
| `Name` | `string` | `—` | Target button label (`"Issues"`, `"Docs"`, `"Linear"`). |
| `Mark` | `SvgDocument?` | `—` | Optional `24 × 24` stroked SVG icon; `null` draws a Send glyph. |

### `MeetingSummarySimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Meeting` | `MeetingSummaryData?` | `—` | Simulated meeting notes replayed when `Meeting` and `Summarizer` are `null`. |
| `ModelName` | `string?` | `—` | Model name credited in the footer when `ModelName` is not overridden. |
| `ReferenceFormats` | `IReadOnlyDictionary<string, string>?` | `—` | Format string per target `Id` (`"ARC-{0}"`, `"ISS-{0}"`); targets without one show `"Sent"`. |
| `FirstReferenceNumber` | `int` | `—` | Starting sequence number for simulated sends (default `411`). |

### `MeetingSummaryStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Summarizing` | `0` | Transcript is being synthesized: shows shimmering label and skeleton bars. |
| `Ready` | `1` | Notes are ready (renders empty no-transcript view when `Meeting.IsEmpty` is `true`). |
| `Error` | `2` | Summarization failed: shows error headline, `ErrorText`, and **Try again**. |

## Related

- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Checkbox](/arc/checkbox): Standard checkbox primitive for standalone task lists.
- [Avatar](/arc/avatar): Participant avatar badge and [Avatar group](/arc/avatar-group) stack.
- [Copy button](/arc/copy-button): Compact copy-to-clipboard button with confirmation.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/MeetingSummary.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
