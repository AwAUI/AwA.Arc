---
title: "Catch up"
summary: "A while-you-were-away workspace digest with an executive recap banner, group filter pills with counts, author avatars, channel attribution, and per-item or bulk Mark all read controls."
---

<Demo name="Catch up" />

## When to use

`CatchUp` summarizes workspace activity missed while a user was away. It displays an executive recap banner synthesized across channels, filter pills with live item counts (`All`, `Highlights`, `Mentions`, `Decisions`), digest cards with `Avatar` initials, channel tags, relative timestamps, and category badges, plus individual **Mark read** / **Read** toggles and a header **Mark all read** button.

- **Returning-to-workspace landing digest**: greet users after time off or overnight hours with a concise summary and unread decisions/mentions.
- **Daily team standup or async digest**: organize highlights, direct `@you` mentions, and approved decisions in one scannable feed.
- **Focused triage**: let users filter straight to `Mentions` or `Decisions` and mark items read individually or clear the entire queue at once.

## When not to use

- **Real-time notification inbox with popovers and snooze**: use [Notification center](/arc/notification-center) or [Activity notification center](/arc/activity-notification-center) for continuous live alerts.
- **Unfiltered chronological audit logs**: use [Timeline](/arc/timeline) or [Activity feed](/arc/activity-feed) when every raw event must appear in sequence.
- **Single transient status message**: use [Toast](/arc/toast) or [Alert](/arc/alert).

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

<div class="mx-auto max-w-3xl">
    <CatchUp Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var catchUp = new CatchUp
{
    Class = "max-w-3xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("CatchUp");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: shows the inbox glyph, `"Catch up"` title, synthesis subtitle (`"While you were away (last 4 hours) · Synthesized from 38 messages across 5 channels."`), and a trailing **Mark all read (`N`)** button that disables and updates its label to **"All caught up"** once zero unread items remain.
- **Executive recap banner**: highlights the top takeaways beside a sparkles glyph in an accent-subtle callout panel.
- **Group filter pills**: renders `BlockParts.PillButton` filters for `All`, `Highlights`, `Mentions`, and `Decisions` with item counts.
- **Digest item cards**: displays each item's `Avatar` (with computed `BlockParts.InitialsOf` initials), author name, monospace channel (`#design-systems`, `#release-4-18`), relative timestamp, group `Badge` (`Success` for Decisions, `Warning` for Mentions, `Secondary` for Highlights), summary text, and a per-row **Mark read** / **Read** toggle button. Read cards dim cleanly (`opacity-75`, muted surface) to separate reviewed items from unread ones.

### Composition and shell properties

`CatchUp` wraps `BlockParts.Shell("arc-block-catch-up", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Digest cards apply `.arc-ai-card` (`160ms` border, background, and shadow transitions); filter pills apply `.arc-block-pill` (`150ms`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity fades without transforms, and **Off** snaps immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce individual read toggles (`"Marked item read."`, `"Marked item unread."`) and bulk completion (`"Marked all digest items read."`).
- **Pressed state & disabled state**: filter pills expose `type="button"` and `aria-pressed="true|false"`; **Mark all read** disables automatically when `unreadCount == 0`; decorative icons carry `aria-hidden="true"`.
- **Keyboard flow**: `Tab` navigates **Mark all read**, the group filter pills, and each row's **Mark read** / **Read** button in order.

## Responsive behavior

- Header controls, filter pill strips, and item metadata rows (`Author`, `#channel`, timestamp, group badge) use `flex-wrap` and `min-w-0` so cards adapt cleanly to narrow sidebars and mobile widths.

## API reference

Public properties and callbacks on `CatchUp`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Notification center](/arc/notification-center): Live workspace notification drawer and inbox panel.
- [AI insight card](/arc/ai-insight-card): Explains why a single KPI metric moved with chart and driver cards.
- [Timeline](/arc/timeline): Full chronological event history across a project or record.
- [Activity feed](/arc/activity-feed): Real-time workspace activity stream without AI executive recap synthesis.
- [Comment thread](/arc/comment-thread): Nested discussion threads for reviewing individual decisions or PRs.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/CatchUp.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
