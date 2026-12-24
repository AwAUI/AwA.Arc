---
title: "Notification center"
summary: "A home for updates with read state, grouped information, and animated disclosure."
---

<Demo name="Notification center" />

## When to use

`NotificationCenter` gives users a dedicated feed for workspace updates that need follow-up after the initial moment has passed. Unlike transient toasts that vanish automatically, it organizes `NotificationEntry` items into chronological groups (`Today`, `Earlier`), provides `All` / `Unread` / `Mentions` pill filters with live counts, lets users mark individual items or the entire inbox read, and toggles full detail callouts in place.

- **Mentions and review requests in collaborative tools**: keep `@` mentions highlighted with `IsUnread` contrast, an accent tone dot, and a quick `Mentions` filter pill so reviewers catch direct pings immediately.
- **Background jobs and deployment updates**: surface `Success` or `Warning` status entries (`"Production deploy succeeded"`) with concise summaries and expandable metric details.
- **Operations and account alerts**: group same-day alerts under `"Today"` and older activity under `"Earlier"`, letting operators expand one item at a time without leaving the dashboard.

## When not to use

- **Transient confirmation after a save or copy action**: use [Toast](/arc/toast), which dismisses automatically without occupying feed space.
- **Blocking or page-level errors requiring immediate correction**: use [Alert](/arc/alert) directly beside the affected form or panel.
- **Bell popover inside a compact application top bar**: use [Notification center (Activity)](/arc/activity-notification-center), which adds a `NotificationCenterMode.Popover` bell trigger with an unread badge.
- **Multi-turn conversations with replies**: use [Chat thread](/arc/chat-thread) when users need a composer and reply flow.
- **Chronological audit history of a single record**: use [Timeline](/arc/timeline) or [Table](/arc/table).

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<NotificationCenter Items="@_notifications" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<NotificationCenter.NotificationEntry> items =
[
    new("n1", "Maya Lin mentioned you in PR #418",
        "Can you verify the token refresh edge case before we tag v2.4?",
        "Diff touches AuthTokenStore.cs lines 84-112. CI checks passed.",
        "Maya Lin", "6m ago", "Today",
        IsMention: true, IsUnread: true, BlockStatusTone.Accent, ArcIcons.AtSign),
    new("n2", "Production deploy succeeded",
        "awaui-api v2.4.1 rolled out across 4 regions with zero errors.",
        "Canary completed in 3m 12s. p95 latency steady at 38ms.",
        "Deploy Bot", "42m ago", "Today",
        IsMention: false, IsUnread: true, BlockStatusTone.Success, ArcIcons.CircleCheck),
];

var center = new NotificationCenter
{
    Items = items,
};
```

## Anatomy and states

### Anatomy

1. **Header bar**: uses `BlockParts.HeaderBar` with a `Bell` icon, `"Notifications"` title, dynamic unread count subtitle (`"<N> unread updates"` or `"All caught up"`), and a `"Mark all read"` `Ghost` button that disables automatically once every item is read.
2. **View filter strip**: renders three `BlockParts.PillButton` tabs (`All`, `Unread`, `Mentions`) with live badge counts for each view.
3. **Grouped notification feed**: groups filtered entries by `NotificationEntry.Group` (such as `"Today"` and `"Earlier"`). Each row renders `NotificationEntry.Icon` as a `16px` tone-colored corner badge on the actor's `Avatar`, while unread rows receive a subtle accent tint (`bg-accent-subtle/20`), bold title, and an `8px` `ToneDotClass` indicator beside `Title`.
4. **Row actions & expandable detail**: each row provides a `"Mark read"` / `"Unread"` ghost toggle and a chevron button that expands or collapses the `Detail` callout beneath the row (single-item expansion at a time).
5. **Empty view state**: when `Unread` or `Items` has zero entries, renders a centered `EmptyState` (`BellOff` icon, `"No notifications here"`).

### Best practices

- **Keep `Id` values unique and stable**: initial read state is driven by each `NotificationEntry.IsUnread` flag, while user toggles (`"Mark read"`, `"Unread"`, `"Mark all read"`) and row expansion are tracked per `NotificationEntry.Id`.
- **Write scannable `Title` and `Summary` lines**: reserve `Detail` for secondary diagnostics (commit hashes, latency metrics, or diff locations) revealed on demand.
- **Assign semantic `Tone` values consistently**: use `Accent` for mentions, `Success` for completed deploys/jobs, `Warning` for approaching limits, and `Danger` for failures.

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-notification-center` card shell (`max-w-2xl w-full` by default), `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Notification rows animate background and border changes over `140ms` (`--ease-arc-standard`) via `.arc-app-row` when toggling read state or hovering.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** simplifies row transitions to `120ms` opacity fades, and **Off** snaps immediately.

## Accessibility and keyboard

- Filter pills (`All`, `Unread`, `Mentions`) expose `aria-pressed="true" | "false"`, `"Mark all read"` disables cleanly when no unread notifications remain, and each row's chevron detail button sets `type="button"`, `aria-label="Details for {Title}"`, and `aria-expanded="true" | "false"`.
- A `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`) announces `"Marked all notifications as read"`, `"Marked read"`, and `"Marked unread"`.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between `"Mark all read"`, filter pills, `"Mark read"` / `"Unread"` buttons, and detail expand triggers. |
| `Enter` / `Space` | Activates the focused filter pill, read-state toggle, or detail disclosure button. |

## API reference

Public properties and callbacks on `NotificationCenter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<NotificationEntry>` | `5 items` | Notification records grouped by `Group`, filtered by `All` / `Unread` / `Mentions`, and rendered with expandable details. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root (`max-w-2xl w-full` by default). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Muted neutral indicator dot for routine background updates. |
| `Accent` | `1` | Primary brand dot highlighting direct mentions and shared resources. |
| `Success` | `2` | Positive green dot indicating completed deployments or passing jobs. |
| `Warning` | `3` | Amber dot calling attention to threshold warnings or pending check-ins. |
| `Danger` | `4` | Red dot reserved for failed operations or urgent incidents. |

### `NotificationEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track read/unread state and row expansion. |
| `Title` | `string` | `—` | Primary headline rendered in bold when unread and medium weight when read. |
| `Summary` | `string` | `—` | Concise preview sentence displayed below `Title`. |
| `Detail` | `string` | `—` | Extended message revealed inside an indented callout when the row is expanded. |
| `Actor` | `string` | `—` | Person or system name used to generate the leading `Avatar` and metadata line. |
| `Timestamp` | `string` | `—` | Display timestamp string paired with `Actor` (e.g., `"6m ago"`, `"Yesterday"`). |
| `Group` | `string` | `—` | Chronological section heading under which the entry is grouped (`"Today"`, `"Earlier"`). |
| `IsMention` | `bool` | `—` | Includes the entry in the `Mentions` filter tab and its badge count when `true`. |
| `IsUnread` | `bool` | `—` | Metadata flag indicating initial unread status on the notification model. |
| `Tone` | `BlockStatusTone` | `—` | Semantic tone applied to the unread indicator dot beside `Title`. |
| `Icon` | `SvgDocument` | `—` | Icon associated with the notification entry type. |

## Related

- [Notification center (Activity)](/arc/activity-notification-center): Core component variant supporting both inline panel and bell popover modes.
- [Toast](/arc/toast): Ephemeral confirmation banner that auto-dismisses after an action.
- [Alert](/arc/alert): Persistent inline callout for page-level errors and warnings.
- [Inbox sidebar](/arc/inbox-sidebar): Mail navigation sidebar with folders, unread counts, and labels.
- [Timeline](/arc/timeline): Ordered event history for a single record or incident.
- [Chat thread](/arc/chat-thread): Full conversational thread with message composer and replies.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/NotificationCenter.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
