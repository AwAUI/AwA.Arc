---
title: "Meeting summary"
summary: "Structured AI meeting recap with decisions and action items."
---

<Demo name="Interactive Playground" />

## When to use

`MeetingSummary` — Structured AI meeting recap with decisions and action items.

- Use when you need structured AI meeting recap with decisions and action items.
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

### Streaming Pass & Replay

Plays the 1 s shimmering summarizing pass, streams every note in 3–8 word chunks with 140 ms opacity fade-ins, and lets you replay on demand.

<Demo name="Streaming Pass & Replay" />

### Summarizing, Error & Empty States

Explicit status views for active synthesis, recoverable failure with Try again, and recordings too short to summarize.

<Demo name="Summarizing, Error & Empty States" />

## Anatomy and states

`MeetingSummary` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Summarizing pass with retained shimmering label + 3 breathing skeleton bars, followed by word-chunk streaming (MeetingSummaryStream, 3–8 words / 34 ms tick, 140 ms per-chunk fade-in).
- Footer crediting the model & transcript word count with Copy → Check morph button and Regenerate control, plus Error (+ Try again) and Empty (no-transcript) states, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `checkbox`, `region`, `status`.
- **ARIA attributes**: `aria-busy`, `aria-checked`, `aria-disabled`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Performance**: 1:1 fidelity rebuild of official `AwA.Arc.MeetingSummary` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Structured header with 36 px platform mark tile, title, platform/date/duration metadata, and attendee avatar stack.

## API reference

Public properties and callbacks on `MeetingSummary`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Automatically plays the summarizing pass and word-chunk stream when mounted. |
| `ErrorText` | `string?` | `null` | Error message when status is Error. |
| `Labels` | `MeetingSummaryLabels` | `MeetingSummaryLabels` | Label and localization strings consumed by the component. |
| `Meeting` | `MeetingSummaryData?` | `null` | Structured meeting notes; defaults to sample notes unless Simulation is explicitly set to null. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Model name credited in the footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (defaults to current Current motion level). |
| `SendTargetName` | `string` | `"Linear"` | Issue tracker target label shown on the primary Send button when SendTargets is null. |
| `Simulation` | `MeetingSummarySimulation?` | `null` | Simulation played when Meeting and Summarizer are null. Explicitly set to null to show the Empty (no-transcript) state. |
| `Status` | `MeetingSummaryStatus?` | `null` | Explicit status override (Summarizing / Ready / Error). Leave null for self-driven AutoPlay & Regenerate. |
| `StreamIn` | `bool` | `true` | Streams notes 3–8 words per 34 ms tick with 140 ms per-chunk fade-in when moving from Summarizing to Ready. |
| `TranscriptWords` | `int` | `0` | Optional transcript word count override; falls back to TranscriptWords. |
| `SendTargets` | `IReadOnlyList<MeetingSummarySendTarget>?` | `[Issues, Docs]` | Tracker/docs destinations for action items (Idle → Sending spinner → Sent chip / Failed Retry). |
| `OnActionItemChanged` | `Action<MeetingActionItem, bool>?` | `null` | Invoked when an action item is checked or unchecked. |
| `OnActionItemSent` | `Action<MeetingActionItem, MeetingSummarySendTarget, MeetingSummarySendResult, bool>?` | `null` | Invoked when an action item send completes (full AwA.Arc signature). |
| `OnCopy` | `Action<string>?` | `null` | Invoked with formatted plain-text notes when Copy is clicked. |
| `OnQuoteOpened` | `Action<MeetingSummaryPoint, MeetingSummaryQuote>?` | `null` | Invoked when a transcript quote is opened. |
| `OnReady` | `Action<MeetingSummary>?` | `null` | Invoked once the component is mounted. |
| `OnRegenerate` | `Action?` | `null` | Invoked when Regenerate or Try again is clicked. |
| `OnSendActionItem` | `Action<MeetingActionItem, string>?` | `null` | Invoked when an action item is exported with its resulting reference key. |
| `SendHandler` | `Func<MeetingActionItem, MeetingSummarySendTarget, CancellationToken, Task<MeetingSummarySendResult>>?` | `null` | Custom async send handler; simulated on UIClock when null. |
| `Summarizer` | `Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>?` | `null` | Async streaming delegate yielding progressive summary snapshots. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MeetingActionItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier ("issues", "docs", "linear"). |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `OwnerId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Due` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsDone` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Quote` | `MeetingSummaryQuote?` | `—` | Structured data supplied by the consuming application. |
| `DueDate` | `DateOnly?` | `—` | Optional structured due date for locale-aware formatting via MeetingSummaryLabels. |

### `MeetingAttendee` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier ("issues", "docs", "linear"). |
| `Name` | `string` | `—` | Display name ("Issues", "Docs", "Linear"). |
| `Role` | `string?` | `—` | Text data supplied by the consuming application. |
| `AvatarUrl` | `string?` | `—` | Optional avatar image URL; initials are drawn when null. |

### `MeetingSummaryData` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `DateLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `DurationLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Attendees` | `IReadOnlyList<MeetingAttendee>` | `—` | Collection data supplied by the consuming application. |
| `Summary` | `IReadOnlyList<MeetingSummaryPoint>` | `—` | Collection data supplied by the consuming application. |
| `Decisions` | `IReadOnlyList<MeetingSummaryPoint>` | `—` | Collection data supplied by the consuming application. |
| `ActionItems` | `IReadOnlyList<MeetingActionItem>` | `—` | Collection data supplied by the consuming application. |
| `Platform` | `string` | `—` | The meeting platform name ("Video call", "Google Meet", "Zoom"). Empty hides it. |
| `PlatformMark` | `SvgDocument?` | `—` | Custom 24×24 stroked platform mark; null draws the default Lucide video glyph. |
| `StartsAt` | `DateTime?` | `—` | Optional structured local start time; falls back to DateLabel when null. |
| `DurationMinutes` | `int` | `—` | Optional structured call length in minutes; falls back to DurationLabel when 0. |
| `TranscriptWords` | `int` | `—` | Transcript word count shown in the footer ("4,812 words"); 0 hides it. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `MeetingSummaryLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Summary` | `string` | `—` | The Summary section heading. |
| `Decisions` | `string` | `—` | The Decisions section heading. |
| `ActionItems` | `string` | `—` | The Action items section heading. |
| `Summarizing` | `string` | `—` | The shimmering label of the summarizing pass. |
| `ErrorTitle` | `string` | `—` | The error state title. |
| `ErrorFallback` | `string` | `—` | The error state fallback message when ErrorText is null. |
| `TryAgain` | `string` | `—` | The error state retry button label. |
| `EmptyTitle` | `string` | `—` | The empty / no-transcript state title. |
| `EmptyText` | `string` | `—` | The empty / no-transcript state description. |
| `Regenerate` | `string` | `—` | The regenerate button label / tooltip. |
| `Copy` | `string` | `—` | The copy button label / tooltip. |
| `Copied` | `string` | `—` | The copied confirmation label. |
| `SummarizedBy` | `Func<string, string>` | `—` | The footer credit with the model name ("Summarized by Claude Sonnet 4"). |
| `Words` | `Func<int, string>` | `—` | The transcript word count in the footer ("4,812 words"). |
| `Duration` | `Func<int, string>` | `—` | The call duration in the header ("34 min", "1 h 05 min"). |
| `StartsAt` | `Func<DateTime, string>` | `—` | The start time in the header ("Tue, Oct 28 · 2:00 PM"). |
| `Due` | `Func<DateOnly, string>` | `—` | A structured due date under an action item ("Due Oct 31"). |
| `Attendees` | `string` | `—` | Accessible name of the attendee stack. |
| `ShowQuote` | `Func<string, string>` | `—` | A timestamp button's accessible name ("Show quote at 12:04"). |
| `UnknownSpeaker` | `string` | `—` | The quote card's speaker line when the speaker is unknown. |

### `MeetingSummaryPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier ("issues", "docs", "linear"). |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Quote` | `MeetingSummaryQuote?` | `—` | Structured data supplied by the consuming application. |

### `MeetingSummaryQuote` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SpeakerId` | `string` | `—` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `At` | `TimeSpan?` | `—` | Optional structured recording offset; formatted via Timestamp when set. |
| `EffectiveTimestamp` | `string` | `—` | Text data supplied by the consuming application. |

### `MeetingSummarySendResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reference` | `string?` | `—` | Text data supplied by the consuming application. |
| `Url` | `Uri?` | `—` | Structured data supplied by the consuming application. |

### `MeetingSummarySendTarget` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier ("issues", "docs", "linear"). |
| `Name` | `string` | `—` | Display name ("Issues", "Docs", "Linear"). |
| `Mark` | `SvgDocument?` | `—` | Optional 24×24 stroked mark; null draws Send. |

### `MeetingSummarySimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Meeting` | `MeetingSummaryData?` | `—` | The notes of the simulated call. |
| `ModelName` | `string?` | `—` | The model name credited in the footer when ModelName is not overridden. |
| `ReferenceFormats` | `IReadOnlyDictionary<string, string>?` | `—` | Reference format string per Id (e.g. `"ARC-{0}"` or `"ISS-{0}"`). A target without one shows "Sent". |
| `FirstReferenceNumber` | `int` | `—` | Number of the first simulated send (default 411). |

### `MeetingSummaryStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Summarizing` | `0` | The transcript is being summarized: a shimmering label and skeleton bars in place of the notes. |
| `Ready` | `1` | The notes are ready (with empty lists the card shows its no-transcript state). |
| `Error` | `2` | Summarizing failed: an error title, the message in ErrorText and Try again. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/MeetingSummary.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
