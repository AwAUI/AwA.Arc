---
title: "Call insights"
summary: "A recorded sales call analyzer with a sentiment Sparkline, interactive Slider playhead scrubber, clickable moment pills, synchronized transcript rows, talk-time split bar, and an interactive action checklist."
---

<Demo name="Call insights" />

## When to use

`CallInsights` turns a recorded customer or sales call into an interactive post-call workspace. It pairs a header **Play** / **Pause** control and `MM:00 / 26:00` time readout with a sentiment `Sparkline`, a `Slider` playhead scrubber, timestamped moment pills (`01:12 · Intro`, `06:40 · Security`, `12:18 · Security`, `19:05 · Pricing`, `24:30 · Next steps`), a synchronized transcript list that highlights the closest utterance, a talk-time split bar (`44% / 56%`), and a checkable action-items list.

- **Discovery and renewal call review**: scrub directly to security objections or pricing negotiations and inspect the exact transcript utterance and sentiment badge.
- **Rep coaching and call balance**: review the speaker talk-time ratio (`Elena (AE) · 44%` vs `Marcus (Customer) · 56%`) alongside conversation moments.
- **Deal handoff & follow-through**: check off committed next steps (`Send 105-seat annual order form`, `Share EU-Central residency addendum`, `Introduce security architect`) with owner attribution.

## When not to use

- **Standalone audio/video media playback**: use [Media player](/arc/media-player) or [Audio player](/arc/audio-player) when you need native media stream controls without CRM transcript/action analysis.
- **Plain time-series metrics without transcripts**: use [Line chart](/arc/line-chart) or [Sparkline](/arc/sparkline).
- **Customer health or lead pipeline ranking**: use [Account health](/arc/account-health) or [Lead scoring](/arc/lead-scoring).

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl">
    <CallInsights Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var callInsights = new CallInsights
{
    Class = "max-w-5xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("CallInsights");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: shows the phone glyph, `"Call insights · Northwind Enterprise Renewal"` title, summary subtitle, and playback controls (**Play** / **Pause** button + tabular timestamp `"12:00 / 26:00"`). Under **Full** motion, clicking **Play** advances the playhead by 1 minute every `500ms` until reaching `26:00` (resetting from `00:00` if already at the end); under **Reduced** or **Off** motion, clicking **Play** jumps directly to the next key call moment without running a timer loop.
- **Sentiment timeline & playhead card**: displays the active topic label, a `Sparkline` (`Values = s_sentiment`, area + end dot), a `Slider` (`Min = 0`, `Max = 26`, `Step = 1`) scrubbing `_playheadMin`, and five clickable moment pills that snap the playhead directly to each key timestamp.
- **Synchronized transcript (`lg:col-span-3`)**: renders each `TranscriptLine` as a clickable card with speaker `Badge`, tabular timestamp, topic/sentiment `Badge` (`Success` at `>= 0.7`, otherwise `Warning`), and utterance text; the line nearest `_playheadMin` receives an accent highlight.
- **Talk-time split & action items (`lg:col-span-2`)**: pairs a two-segment talk-time progress bar (`44%` AE / `56%` Customer) with a checkable action-item list showing completion count (`1/3 done`), strike-through styling on completed tasks, and owner badges.

### Composition and shell properties

`CallInsights` wraps `BlockParts.Shell("arc-block-call-insights", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- Transcript cards use `.arc-ai-card` (`160ms` border, background, and shadow transitions); moment pills use `.arc-block-pill` (`150ms`), and **Full** motion advances playback automatically in `500ms` one-minute ticks.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions and timed playback, **Reduced** falls back to `120ms` opacity fades without transforms, and **Off** snaps immediately; under **Reduced** and **Off**, clicking **Play** steps directly to the next transcript moment instead of starting a timer loop.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce playback state (`"Playback started."`, `"Playback paused."`, `"Playback completed."`, `"Jumped to next call moment."`) and action-item toggles (`"<Task> completed."` / `"<Task> unchecked."`).
- **Semantic controls**: moment pills set `type="button"` and `aria-pressed="true|false"`; transcript lines and action-item rows are native `<button type="button">` elements; `Slider` supports keyboard arrow stepping across the 26-minute timeline.
- **Non-color cues**: completed action items display both a green `CircleCheck` icon and `line-through` text; decorative glyphs carry `aria-hidden="true"`.

## Responsive behavior

- Uses a `grid-cols-1 lg:grid-cols-5` grid below the timeline card: below `1024px` (`lg`), the talk-time split and action checklist stack cleanly beneath the synchronized transcript.
- Moment pills and the timeline card header wrap cleanly via `flex-wrap`.

## API reference

Public properties and callbacks on `CallInsights`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Lead scoring](/arc/lead-scoring): Sales pipeline workbench ranking accounts by Fit, Engagement, and Intent scores.
- [Account health](/arc/account-health): Customer account health score, renewal countdown, risks, and recovery actions.
- [Sparkline](/arc/sparkline): Compact inline trend chart used inside the sentiment header.
- [Timeline](/arc/timeline): Chronological activity feed when no playhead or audio timeline is required.
- [Media player](/arc/media-player): Standalone audio/video player controls.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/CallInsights.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
