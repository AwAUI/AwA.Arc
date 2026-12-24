---
title: "Timeline"
summary: "Vertical chronological feed with tone-colored milestones, rail lines and timestamps."
---

<Demo name="Activity stream with live pulse & collapsible details" />

## When to use

`Timeline` — Vertical chronological feed with tone-colored milestones, rail lines and timestamps.

- Use when you need vertical chronological feed with tone-colored milestones, rail lines and timestamps.
- **Audit logs and incident feeds**: trace chronological events, status changes, and timestamps along a clean visual rail.
- **Threaded collaboration**: host review comments, inline replies, and mentions beside documents or issues.
- **Persistent notification inboxes**: organize alerts by category and unread state with batch read actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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
<Timeline Events="@_events"
          ShowDayHeaders="true"
          ShowCategoryFilter="true" />
```

## Examples

### Rail styles & milestone marker variants

Mix Solid, Dashed, and Pending retained DrawingSurface rails with Pulsing Live, Lucide Icon, Hollow Ring, and Dot markers.

<Demo name="Rail styles & milestone marker variants" />

### Compact density & legacy TimelineItem compatibility

Switch to TimelineDensity.Compact for dense audit logs, or pass legacy TimelineItem records directly via Items with zero migration effort.

<Demo name="Compact density & legacy TimelineItem compatibility" />

## Anatomy and states

`Timeline` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Chronological vertical activity feed supporting semantic tone-colored milestone markers (dots, rings, Lucide icons, portraits, pulsing live beacons), crisp retained DrawingSurface connector rails (solid, dashed, pending), relative & absolute timestamps, calendar day dividers with update counts, lazy collapsible detail payloads, category filtering, Default/Compact density, Light/Dark OKLCH theming, and ArcMotionLevel compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-label`, `aria-level`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `Timeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `en-US` | Culture used for day headings and clock time formatting. |
| `Density` | `TimelineDensity` | `Default` | Spacing density: Default (28px markers) or Compact (22px markers). |
| `EmptyText` | `string` | `"No activity yet."` | Empty state message when no events match the current filter. |
| `HeadingLevel` | `int` | `3` | Heading level of day labels (2..6; default 3). |
| `IsNarrow` | `bool` | `false` | Tightens horizontal padding and gaps for narrow (<420px) containers. |
| `Label` | `string` | `"Activity"` | Accessible region name (aria-label). |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | Per-instance motion override: Full, Reduced, or Off. |
| `Now` | `DateTimeOffset` | `UtcNow` | Reference clock for relative time labels ('Now', '9m', '2h') and day headings ('Today', 'Yesterday'). |
| `SelectedCategory` | `string?` | `null` | Controlled active category filter (null shows all). |
| `ShowCategoryFilter` | `bool` | `false` | Displays interactive category filter pills when events define Category values. |
| `ShowDayHeaders` | `bool?` | `Auto` | Shows calendar day dividers with update counts (defaults to true for Events, false for legacy Items). |
| `TimeZone` | `TimeZoneInfo` | `UTC` | Time zone for calendar day grouping and clock times. |
| `TimestampFormat` | `TimelineTimestampFormat` | `Relative` | Time display mode: Relative (Arc default), Absolute, or Both. |
| `DefaultExpandedIds` | `IReadOnlyList<string>?` | `null` | Initial expanded event IDs applied on first render. |
| `Events` | `IReadOnlyList<TimelineEvent>?` | `null` | Rich AwA.Arc events sorted newest-first with day grouping, actors, icons/avatars, live pulse, rail styles, categories, and collapsible details. |
| `ExpandedIds` | `IReadOnlyList<string>?` | `null` | Controlled list of expanded event IDs. |
| `Items` | `IReadOnlyList<TimelineItem>` | `Empty` | 100% backward-compatible legacy entries with Title, Description, Timestamp, Tone, and optional Icon. |
| `OnCategoryChanged` | `Action<string>?` | `null` | Raised when the selected category filter changes. |
| `OnExpandedChanged` | `Action<TimelineExpandedChangedEventArgs>?` | `null` | Raised when an expandable row opens or closes. |
| `OnReady` | `Action<Timeline>?` | `null` | Callback invoked once when the component mounts, exposing the instance for imperative control/tests. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the timeline root. |
| `Rest` | `AttributeDictionary?` | `null` | Additional HTML/ARIA attributes merged onto the timeline root. |
| `ActiveCategory` | `string?` | `not extracted` | Read-only active category state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `HasActivePulseTimer` | `bool` | `not extracted` | Read-only has active pulse timer state exposed by the component. |
| `SubtreeStats` | `TimelineSubtreeStats` | `not extracted` | Read-only subtree stats state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TimelineDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Quiet neutral node on the surface (default). |
| `Compact` | `1` | Tighter vertical rhythm (22px marker, 6px trigger vertical padding, 8px day gap). |

### `TimelineEvent` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identity (expansion state and keying follow it). |
| `At` | `DateTimeOffset` | `—` | When the event occurred. Events in Events are sorted newest-first. |
| `Actor` | `string?` | `—` | Who performed the action, rendered first in foreground medium weight. |
| `Title` | `string` | `—` | What happened, completing the actor: "merged Checkout redesign into main". |
| `Meta` | `string?` | `—` | Short context under the title, such as a pull request, commit SHA, or build number. |
| `Detail` | `object?` | `—` | Collapsible detail revealed in place when the row is expanded: plain text or any AwAUI Node. Rows without a detail are non-interactive and mount zero detail subtrees. |
| `Avatar` | `string?` | `—` | Portrait image URL for a person event. |
| `Icon` | `SvgDocument?` | `—` | Lucide SvgDocument icon for a system event (used when there is no avatar). |
| `Tone` | `TimelineTone` | `—` | Semantic tone of the event marker. Always state the outcome in Title too. |
| `Category` | `string?` | `—` | Optional category tag used by the category filter bar (e.g. "Deploy", "Security", "Review"). |
| `MarkerKind` | `TimelineMarkerKind` | `—` | Explicit marker style override; Auto chooses Avatar > Icon > Pulse > Dot. |
| `RailStyle` | `TimelineRailStyle` | `—` | Connector rail style drawn below this row (ignored on the last row of a day/feed). |
| `IsLive` | `bool` | `—` | When true, renders a pulsing active/live beacon via a retained DrawingSurface. |
| `Timestamp` | `string?` | `—` | Optional pre-formatted timestamp string override (used by legacy TimelineItem adaptation). |
| `HasDetail` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TimelineExpandedChangedEventArgs` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Item` | `TimelineEvent` | `—` | Structured data supplied by the consuming application. |
| `IsExpanded` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TimelineItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | What happened, completing the actor: "merged Checkout redesign into main". |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Timestamp` | `string?` | `—` | Optional pre-formatted timestamp string override (used by legacy TimelineItem adaptation). |
| `Tone` | `TimelineTone` | `—` | Semantic tone of the event marker. Always state the outcome in Title too. |
| `Icon` | `SvgDocument?` | `—` | Lucide SvgDocument icon for a system event (used when there is no avatar). |

### `TimelineMarkerKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Automatically selects Avatar > Icon > Pulsing Live > Dot. |
| `Dot` | `1` | Crisp filled dot centered on the rail with a surface halo. |
| `Ring` | `2` | Crisp hollow ring centered on the rail. |
| `Icon` | `3` | Lucide SvgDocument icon for a system event (used when there is no avatar). |
| `Pulse` | `4` | Active pulsing live beacon rendered on a retained DrawingSurface with zero DOM rebuilds. |

### `TimelineRailStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Solid` | `0` | Crisp 1px solid vertical connector (AwA.Arc default). |
| `Dashed` | `1` | Crisp 1px dashed vertical connector for tentative or branch milestones. |
| `Pending` | `2` | Subtle dotted translucent connector for upcoming / pending steps. |

### `TimelineSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MountedRows` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedDayHeaders` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedDetails` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CollapsedDetails` | `int` | `—` | Numeric value supplied by the consuming application. |
| `LiveMarkers` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MountedRails` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TotalFilteredEvents` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TotalEvents` | `int` | `—` | Numeric value supplied by the consuming application. |

### `TimelineTimestampFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Relative` | `0` | Arc default: relative ("Now", "9m", "2h") within 12 hours today, otherwise clock time ("9:41 AM"). |
| `Absolute` | `1` | Always show absolute clock time (or full weekday/date for older events). |
| `Both` | `2` | Show compact relative label alongside the clock time. |

### `TimelineTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Quiet neutral node on the surface (default). |
| `Neutral` | `0` | Official AwA.Arc alias for Default. |
| `Accent` | `1` | Accent / brand highlight tone. |
| `Success` | `2` | Positive / completed outcome tone. Always state the outcome in the title too. |
| `Warning` | `3` | Caution / degraded outcome tone. |
| `Danger` | `4` | Error / failure outcome tone. Always state the outcome in the title too. |

## Related

- [Comment thread](/arc/comment-thread): Nested discussion feed with avatars, timestamps and inline reply composer.
- [Notification center](/arc/activity-notification-center): Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.

## Source

- `src/AwA.Arc.Extras/Activity/Timeline.cs`
- NuGet package: `AwAUI.Arc`
