---
title: "Activity feed"
summary: "What happened in a workspace, grouped by day: who did what with an icon per kind, filter chips and a person picker, and new items that slide in live or wait behind a pill while paused."
---

<Demo name="Activity feed" />

## When to use

`ActivityFeed` presents a chronological workspace audit stream grouped by day (`Today`, `Yesterday`), showing who performed each action, a kind-specific `SvgDocument` icon tinted by `BlockStatusTone`, the target resource, relative timestamp, and category `Badge`. Users can filter the stream by category pills (`All`, `Code`, `Security`, `Projects`, `Design`) or by actor via a `Select` dropdown, pause live incoming updates so new events queue behind a `"N new update(s) — Show now"` banner instead of shifting the list mid-read, and flush queued items at will.

- **Workspace and project home pages**: surface recent pull request merges, key rotations, milestone edits, and design token releases beside primary content.
- **Filtered team audit logs**: narrow the stream to a single teammate or domain (`Security`, `Code`, `Design`) using the built-in filter toolbar.
- **Live operations streams**: pause incoming updates while inspecting a specific entry, then click `"Show now"` or `"Resume live"` to merge queued events.

## When not to use

- **Actionable personal notifications with unread state**: use [Notification center](/arc/notification-center) or [Inbox triage](/arc/inbox-triage) when each item requires acknowledgement or triage.
- **Conversational messaging**: use [Chat thread](/arc/chat-thread) for two-way back-and-forth messages.
- **Standalone vertical timelines without live pause or filter bars**: use [Timeline](/arc/timeline).
- **Large historical logs requiring pagination and server search**: use [Data grid](/arc/data-grid) or [Table](/arc/table).

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<ActivityFeed Class="max-w-3xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var feed = new ActivityFeed
{
    Class = "max-w-3xl",
};
```

### Anatomy and states

1. **Header bar**: Displays `"Activity feed"`, dynamic live/paused status subtitle (`"Live workspace stream"` vs `"Stream paused · Incoming events queue safely"`), a `"Simulate event"` secondary button, and a `"Pause live"` / `"Resume live"` toggle button.
2. **Filter bar**: Pairs category filter pills (`All`, `Code`, `Security`, `Projects`, `Design`) on the left with a compact person `Select` picker (`"All people"` plus distinct actors) on the right.
3. **Queued-updates pill**: When paused and new events arrive, renders an accent-tinted banner with `"N new update(s) — Show now"` to flush `_queued` into `_entries`.
4. **Day-grouped stream**: Groups matching `ActivityEntry` rows under uppercase day headers (`Today`, `Yesterday`), each showing a tone-tinted icon tile, `Actor Action Target`, category + relative time metadata, and a status `Badge`. Renders an `EmptyState` (`"No activity matching filters"`) when no rows match.
5. **Announcer**: Uses `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) to announce queued update counts when paused.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-warning`

## Motion

- Interactive pills, header buttons, and `Select` controls inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).
- Pausing the stream prevents new events from shifting existing rows vertically until the user explicitly flushes the queue or resumes live mode.

## Accessibility and keyboard

- **Polite live queue announcements**: Queued updates written while paused populate `BlockAnnouncer` (`"N new updates queued"`), keeping screen-reader users informed without interrupting reading flow.
- **Non-color semantics**: Outcomes and categories pair `BlockStatusTone` icon colors with explicit text (`Category` `Badge`, `Action`, and `Target`).
- **Keyboard flow**: `Tab` moves across `"Simulate event"`, `"Pause live"` / `"Resume live"`, category filter pills, the person `Select` dropdown, and the `"Show now"` flush button when visible; `Enter` or `Space` activates buttons and opens `Select`.

## Responsive behavior

- Header controls, filter pills, and event rows use `flex-wrap` so the block adapts cleanly in narrow sidebars or full-width dashboard columns without horizontal clipping.

## API reference

Public properties on `ActivityFeed` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActivityFeed.ActivityEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the activity entry. |
| `Actor` | `string` | `—` | Display name of the person who triggered the event (also populates the person `Select` filter). |
| `Action` | `string` | `—` | Verb phrase describing the action (for example `"merged pull request"`). |
| `Target` | `string` | `—` | Target resource or title affected by the action. |
| `Category` | `string` | `—` | Domain category (`"Code"`, `"Security"`, `"Projects"`, or `"Design"`) used for filtering and badges. |
| `DayGroup` | `string` | `—` | Section heading label grouping entries by day (for example `"Today"`, `"Yesterday"`). |
| `TimeAgo` | `string` | `—` | Human-readable relative timestamp shown beneath the event line. |
| `Icon` | `SvgDocument` | `—` | Vector icon rendered inside the leading square tile. |
| `Tone` | `BlockStatusTone` | `—` | Semantic tone coloring the leading icon and trailing category `Badge`. |

## Related

- [Timeline](/arc/timeline): Standalone vertical timeline primitive for day-grouped events.
- [Notification center](/arc/notification-center): Personal notification inbox with unread state and mark-read actions.
- [Inbox triage](/arc/inbox-triage): Actionable triage stream for items requiring user decisions.
- [Feature voting](/arc/feature-voting): Compact feature poll card with animated vote counts and share bars.
- [Support widget](/arc/support-widget): Floating customer help launcher with article search, live chat, and ticket history.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Support/ActivityFeed.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
