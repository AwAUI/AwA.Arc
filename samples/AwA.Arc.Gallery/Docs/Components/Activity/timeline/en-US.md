---
title: "Timeline"
summary: "Vertical chronological feed with tone-colored milestones, rail lines and timestamps."
---

<Demo name="Activity stream with live pulse & collapsible details" />

## When to use

`Timeline` renders a chronological activity feed where event sequence and recency matter more than side-by-side comparison. Events are sorted newest-first, grouped under calendar day dividers (`Today`, `Yesterday`, or formatted dates), and linked along a retained `DrawingSurface` rail with semantic markers, lazy collapsible detail payloads, and optional category filtering.

- **Deployment and CI/CD streams**: Surface live canary rollouts with a pulsing beacon, successful merges, and failed smoke tests with explicit outcome titles and collapsible check summaries.
- **Release and project history**: Show who merged, tagged, or signed off on each milestone with actor portraits or Lucide icons and pull-request metadata.
- **Audit logs in an admin console**: Record plan changes, key rotations, or permission updates with `TimelineDensity.Compact` and expandable before/after details so the feed stays scannable.
- **Incident progress logs**: Track responder actions and automated mitigations in order, keeping full diagnostic notes tucked inside expandable rows.

## When not to use

- **Records users need to sort, filter by column, or compare numerically**: use [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Fixed sequential steps with a single active position**, such as checkout or onboarding: use [Stepper](/arc/stepper).
- **Threaded replies and reactions attached to one item**: use [Comment thread](/arc/comment-thread) or [Chat thread](/arc/chat-thread).
- **A single current status banner**, such as `"Payment failed"` on an invoice: use [Alert](/arc/alert) next to the affected section.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Timeline Label="Deployment & review activity"
          Events="@_events"
          Now="@_now"
          Density="TimelineDensity.Default"
          TimestampFormat="TimelineTimestampFormat.Relative"
          ShowDayHeaders="true"
          ShowCategoryFilter="true"
          OnExpandedChanged="@HandleExpandedChanged"
          OnCategoryChanged="@HandleCategoryChanged" />
```

### Imperative C# usage

```csharp
var timeline = new Timeline
{
    Label = "Deployment & review activity",
    Now = DateTimeOffset.UtcNow,
    ShowDayHeaders = true,
    ShowCategoryFilter = true,
    DefaultExpandedIds = ["ev-live"],
    Events =
    [
        new TimelineEvent("ev-live", now.AddSeconds(-30), "rolling out edge-v2.18.4", "Deploy Bot")
        {
            Meta = "Canary 42% · p95 18ms",
            Category = "Deploy",
            Tone = TimelineTone.Accent,
            IsLive = true,
            RailStyle = TimelineRailStyle.Solid,
            Detail = "Automated canary verification is monitoring 12 edge PoPs.",
        },
        new TimelineEvent("ev-merge", now.AddMinutes(-14), "merged Checkout redesign into main", "Ana Ruiz")
        {
            Meta = "PR #212 · 6 checks passed",
            Category = "Review",
            Tone = TimelineTone.Success,
            Icon = ArcIcons.CircleCheck,
            RailStyle = TimelineRailStyle.Solid,
        },
    ],
};
```

## Examples

### Rail styles & milestone marker variants

Combine `TimelineRailStyle` (`Solid`, `Dashed`, `Pending`) with `TimelineMarkerKind` (`Auto`, `Pulse`, `Icon`, `Ring`, `Dot`) to distinguish active rollouts, completed checks, tentative steps, and scheduled follow-ups.

<Demo name="Rail styles & milestone marker variants" />

### Compact density & legacy TimelineItem compatibility

Switch to `TimelineDensity.Compact` for dense audit logs (22 px markers, tighter vertical rhythm), or pass legacy `TimelineItem` records directly via `Items` with zero migration effort.

<Demo name="Compact density & legacy TimelineItem compatibility" />

## Anatomy and states

### Anatomy

1. **Category filter bar**: Optional pill row (`ShowCategoryFilter = true`) auto-extracted from `TimelineEvent.Category` values, plus an `"All"` pill (`SelectedCategory` / `OnCategoryChanged`).
2. **Calendar day headers**: Rendered when `ShowDayHeaders` is `true` (default for `Events`, `false` for legacy `Items`), displaying `"Today"`, `"Yesterday"`, or localized weekday/date headings at `HeadingLevel` (2–6) with update counts.
3. **Retained `DrawingSurface` markers & rails**: Each row renders a 28 px (`Default`) or 22 px (`Compact`) marker—selecting `Avatar`, `Icon`, pulsing live beacon, hollow `Ring`, or filled `Dot`—connected to the next row in the group by a `Solid`, `Dashed`, or `Pending` vertical rail.
4. **Row trigger & timestamp**: Displays `Actor` (if present), `Title`, `Meta`, and formatted time (`Relative`, `Absolute`, or `Both` computed against `Now`, `TimeZone`, and `Culture`). Rows with non-empty `Detail` expose a chevron and expand in place.
5. **Lazy detail subtree**: Collapsed details are never mounted into the visual tree until expanded (`ExpandedIds`, `DefaultExpandedIds`, or imperative `Expand` / `Toggle`).

### Imperative control & diagnostics

- Use `OnReady` to capture the `Timeline` instance and call `IsExpanded(id)`, `Expand(id)`, `Collapse(id)`, `Toggle(id)`, or `SetCategory(category)`.
- `SubtreeStats`, `BuildCount`, `HasActivePulseTimer`, `HasActiveAnimationTimer`, and `ActiveCategory` expose live diagnostics without triggering extra DOM rebuilds.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Always state the outcome in `Title` (for example `"Deploy failed: health check timed out"`), even when setting `Tone = TimelineTone.Danger` or `Success`, so status never relies on color alone.
- Give every `TimelineEvent` a stable `Id` so expansion state and detail reveal animations stay aligned when new events arrive.
- Set `Now` and `TimeZone` explicitly when rendering server-consistent UTC timestamps or snapshot previews, and advance `Now` periodically on a view timer when displaying live relative times.
- Reserve `IsLive = true` (or `TimelineMarkerKind.Pulse`) for actively running steps; the shared pulse scheduler stops automatically when no live markers remain.

## Motion

- **Live pulse beacon**: All `IsLive` / `Pulse` markers share a single `UIClock` timer that updates retained `DrawingSurface` rings smoothly with zero per-frame `Build()` calls.
- **Detail reveal**: Expanding a row applies an imperative cubic ease-out opacity and vertical reveal (`220 ms` in `Full`, `150 ms` opacity-only in `Reduced`, immediate in `Off`).
- Honors `ArcThemeManager.MotionLevel` and per-instance `MotionLevel`: **Reduced** disables the live pulse timer and vertical slide; **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: Root container uses `role="region"` with `aria-label` set to `Label`; the feed uses `role="list"`; day headings render at semantic `HeadingLevel` (2–6).
- **ARIA attributes**: Expandable rows expose `aria-expanded` and `aria-label`; category filter pills expose `aria-pressed`; decorative rails and markers are hidden from assistive technology.
- **Roving keyboard navigation**: Arrow keys skip non-expandable rows and jump directly between interactive triggers.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus to the next expandable timeline row. |
| `ArrowUp` | Moves focus to the previous expandable timeline row. |
| `Home` | Jumps focus to the first expandable timeline row. |
| `End` | Jumps focus to the last expandable timeline row. |
| `Enter` or `Space` | Expands or collapses the focused row's detail payload, or activates a focused category filter pill. |

## API reference

Public properties and callbacks on `Timeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `en-US` | Culture used for day headings and clock time formatting. |
| `Density` | `TimelineDensity` | `Default` | Spacing density: `Default` (28 px markers) or `Compact` (22 px markers). |
| `EmptyText` | `string` | `"No activity yet."` | Empty state message when no events match the current filter. |
| `HeadingLevel` | `int` | `3` | Heading level of day labels (clamped to `2..6`). |
| `IsNarrow` | `bool` | `false` | Tightens horizontal padding and gaps for narrow (<420 px) containers. |
| `Label` | `string` | `"Activity"` | Accessible region name (`aria-label`). |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | Per-instance motion override: `Full`, `Reduced`, or `Off`. |
| `Now` | `DateTimeOffset` | `UtcNow` | Reference clock for relative time labels (`"Now"`, `"9m"`, `"2h"`) and day headings (`"Today"`, `"Yesterday"`). |
| `SelectedCategory` | `string?` | `null` | Controlled active category filter (`null` shows all). |
| `ShowCategoryFilter` | `bool` | `false` | Displays interactive category filter pills when events define `Category` values. |
| `ShowDayHeaders` | `bool?` | `Auto` | Shows calendar day dividers with update counts (defaults to `true` for `Events`, `false` for legacy `Items`). |
| `TimeZone` | `TimeZoneInfo` | `UTC` | Time zone for calendar day grouping and clock times. |
| `TimestampFormat` | `TimelineTimestampFormat` | `Relative` | Time display mode: `Relative`, `Absolute`, or `Both`. |
| `DefaultExpandedIds` | `IReadOnlyList<string>?` | `null` | Initial expanded event IDs applied on first render. |
| `Events` | `IReadOnlyList<TimelineEvent>?` | `null` | Rich events sorted newest-first with day grouping, actors, icons/avatars, live pulse, rail styles, categories, and collapsible details. |
| `ExpandedIds` | `IReadOnlyList<string>?` | `null` | Controlled list of expanded event IDs. |
| `Items` | `IReadOnlyList<TimelineItem>` | `Empty` | Backward-compatible legacy entries with `Title`, `Description`, `Timestamp`, `Tone`, and optional `Icon`. |
| `OnCategoryChanged` | `Action<string?>?` | `null` | Raised when the selected category filter changes. |
| `OnExpandedChanged` | `Action<TimelineExpandedChangedEventArgs>?` | `null` | Raised when an expandable row opens or closes. |
| `OnReady` | `Action<Timeline>?` | `null` | Callback invoked once when the component mounts, exposing the instance for imperative control or tests. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the timeline root. |
| `Rest` | `AttributeDictionary?` | `null` | Additional HTML/ARIA attributes merged onto the timeline root. |
| `ActiveCategory` | `string?` | `null` | Read-only active category filter currently applied. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `HasActiveAnimationTimer` | `bool` | `false` | Read-only flag indicating whether a detail-reveal animation timer is actively ticking. |
| `HasActivePulseTimer` | `bool` | `false` | Read-only flag indicating whether the shared live-marker pulse timer is actively ticking. |
| `SubtreeStats` | `TimelineSubtreeStats` | `default` | Read-only snapshot of mounted vs. lazy-collapsed subtrees from the most recent build. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, detail reveal slides, and live pulse animations. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial movement or pulsing timers. |
| `Off` | `2` | Immediate state transitions with all animation disabled. |

### `TimelineDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Standard vertical spacing with 28 px milestone markers. |
| `Compact` | `1` | Tighter vertical rhythm (22 px markers, 6 px trigger vertical padding, 8 px day gap). |

### `TimelineEvent` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identity (expansion state and keying follow it). |
| `At` | `DateTimeOffset` | `—` | When the event occurred; events in `Events` are sorted newest-first. |
| `Actor` | `string?` | `null` | Who performed the action, rendered first in foreground medium weight. |
| `Title` | `string` | `—` | What happened, completing the actor (e.g. `"merged Checkout redesign into main"`). |
| `Meta` | `string?` | `null` | Short context under the title, such as a pull request, commit SHA, or build number. |
| `Detail` | `object?` | `null` | Collapsible detail revealed in place when expanded: plain text or any AwAUI `Node`. |
| `Avatar` | `string?` | `null` | Portrait image URL for a person event. |
| `Icon` | `SvgDocument?` | `null` | Lucide `SvgDocument` icon for a system event (used when there is no avatar). |
| `Tone` | `TimelineTone` | `Default` | Semantic tone of the event marker. Always state the outcome in `Title` too. |
| `Category` | `string?` | `null` | Optional category tag used by the category filter bar (e.g. `"Deploy"`, `"Security"`). |
| `MarkerKind` | `TimelineMarkerKind` | `Auto` | Explicit marker style override; `Auto` chooses `Avatar > Icon > Pulse > Dot`. |
| `RailStyle` | `TimelineRailStyle` | `Solid` | Connector rail style drawn below this row (omitted on the last row of a group). |
| `IsLive` | `bool` | `false` | When `true`, renders a pulsing active/live beacon via a retained `DrawingSurface`. |
| `Timestamp` | `string?` | `null` | Optional pre-formatted timestamp string override (used by legacy `TimelineItem` adaptation). |
| `HasDetail` | `bool` | `false` | Computed flag indicating whether `Detail` contains expandable content. |

### `TimelineExpandedChangedEventArgs` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Item` | `TimelineEvent` | `—` | The timeline event row whose expansion state changed. |
| `IsExpanded` | `bool` | `false` | `true` when the row expanded; `false` when collapsed. |

### `TimelineItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Event headline displayed in the row. |
| `Description` | `string?` | `null` | Optional secondary description text. |
| `Timestamp` | `string?` | `null` | Pre-formatted timestamp string (e.g. `"10:02"`). |
| `Tone` | `TimelineTone` | `Default` | Semantic tone of the milestone marker. |
| `Icon` | `SvgDocument?` | `null` | Optional Lucide `SvgDocument` icon displayed inside the marker. |

### `TimelineMarkerKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Automatically selects `Avatar > Icon > Pulse > Dot`. |
| `Dot` | `1` | Crisp filled dot centered on the rail with a surface halo. |
| `Ring` | `2` | Crisp hollow ring centered on the rail. |
| `Icon` | `3` | Lucide `SvgDocument` icon centered inside the tinted milestone circle. |
| `Pulse` | `4` | Active pulsing live beacon rendered on a retained `DrawingSurface` with zero DOM rebuilds. |

### `TimelineRailStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Solid` | `0` | Crisp 1 px solid vertical connector (default). |
| `Dashed` | `1` | Crisp 1 px dashed vertical connector for tentative or branch milestones. |
| `Pending` | `2` | Subtle dotted translucent connector for upcoming or pending steps. |

### `TimelineSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MountedRows` | `int` | `0` | Total event rows rendered in the current build. |
| `MountedDayHeaders` | `int` | `0` | Calendar day divider headers rendered in the current build. |
| `MountedDetails` | `int` | `0` | Expanded detail subtrees currently mounted. |
| `CollapsedDetails` | `int` | `0` | Expandable rows whose detail subtrees are currently unmounted. |
| `LiveMarkers` | `int` | `0` | Active pulsing live markers registered with the pulse scheduler. |
| `MountedRails` | `int` | `0` | Retained `DrawingSurface` connector rails rendered between rows. |
| `TotalFilteredEvents` | `int` | `0` | Event count remaining after applying `ActiveCategory`. |
| `TotalEvents` | `int` | `0` | Total source events before category filtering. |

### `TimelineTimestampFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Relative` | `0` | Relative (`"Now"`, `"9m"`, `"2h"`) within 12 hours today, otherwise clock time (`"9:41 AM"`). |
| `Absolute` | `1` | Always displays absolute clock time (or full weekday/date for older events). |
| `Both` | `2` | Displays the compact relative label alongside the clock time. |

### `TimelineTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Quiet neutral node on the surface (default). |
| `Neutral` | `0` | Official AwA.Arc alias for `Default`. |
| `Accent` | `1` | Accent / brand highlight tone. |
| `Success` | `2` | Positive / completed outcome tone. Always state the outcome in `Title` too. |
| `Warning` | `3` | Caution / degraded outcome tone. |
| `Danger` | `4` | Error / failure outcome tone. Always state the outcome in `Title` too. |

## Related

- [Comment thread](/arc/comment-thread): Nested discussion feed with avatars, timestamps and inline reply composer.
- [Notification center](/arc/activity-notification-center): Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.
- [Stepper](/arc/stepper): Fixed multi-step workflow indicator with a current active position.
- [Table](/arc/table): Structured tabular view for sorting and comparing records side by side.

## Source

- `src/AwA.Arc.Extras/Activity/Timeline.cs`
- NuGet package: `AwAUI.Arc`
