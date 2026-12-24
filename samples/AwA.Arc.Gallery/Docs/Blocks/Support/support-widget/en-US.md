---
title: "Support widget"
summary: "The floating help widget a customer opens from the corner of a site: a greeting, article search and recent articles, a chat with the team that shows typing and replies, and the history of earlier conversations."
---

<Demo name="Support widget" />

## When to use

`SupportWidget` provides a self-contained floating help card (`w-88 max-w-full shadow-floating`) that collapses down to a compact `"Help & support"` launcher button and expands into a three-tab customer support panel: **Home** (personalized `Greeting`, live `SearchField` filtering popular help guides with query text highlighting, and clickable guide cards that open an inline step-by-step reader view with a direct jump to live chat), **Messages** (live customer-to-support chat stream with message composer and instant reply loop), and **History** (resolved past tickets with status `Badge`s).

- **SaaS applications and marketing sites**: give customers an immediate entry point to search documentation, start a support chat, or check past tickets without leaving their workflow.
- **In-app onboarding and self-serve deflection**: surface popular TLS, API key rotation, and SAML SSO guides right before users escalate to live chat.
- **Corner-docked help launchers**: position the widget in the bottom-right corner via `Class` utility positioning (`fixed bottom-5 right-5 z-50`) while keeping collapse/expand state built in.

## When not to use

- **Full-page documentation portals**: use [Help center](/arc/help-center) or [Knowledge base](/arc/knowledge-base) when browsing dozens of categorized articles.
- **Support agent workspace view**: use [Support conversation](/arc/support-conversation) or [Ticket router](/arc/ticket-router) for internal agent triage and multi-pane queues.
- **Transient system alerts**: use [Toast](/arc/toast) or [Announcement bar](/arc/announcement-bar).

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

<SupportWidget Greeting="Hi Maya, how can we help?"
               Class="shadow-floating" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var supportWidget = new SupportWidget
{
    Greeting = "Hi Alex, need help with your workspace?",
    Class = "fixed bottom-5 right-5 z-50",
};
```

### Anatomy and states

1. **Collapsed launcher state (`_open = false`)**: Renders a single `ArcButton` (`ButtonVariant.Primary`) with `ArcIcons.MessageCircle` and `"Help & support"` inside an `inline-flex` wrapper.
2. **Widget header (`_open = true`)**: High-contrast dark-on-light / light-on-dark header (`bg-foreground text-background`) containing an `AvatarGroup` (`"Arc Support"`, `"Priya Nair"`), `"Typical reply under 3 min"` status line, and an `ArcIcons.X` collapse button (`type="button"`, `aria-label="Close support widget"`).
3. **Tab panels**:
   - **Home**: Renders `Greeting`, a `SearchField` (`"Search help articles..."`) that filters articles by title or summary, highlights matching terms via `AppBlockHelpers.HighlightText`, and opens the top match on `Enter` (`OnSubmit`), showing `"No matching guides found."` when empty. Clicking a guide card (`Configure custom domains & TLS`, `Rotate API keys without downtime`, `Set up SAML SSO & team roles`) switches to an inline article reader with `"Back to guides"`, step-by-step instructions, and a `"Still need help? Ask support"` button that jumps to **Messages**.
   - **Messages**: Displays a scrollable conversation feed (`min-h-[190px] max-h-[240px]`) with right-aligned accent bubbles for user messages and muted bubbles for `"Arc Support"`, paired with an `Input` (`"Write a message..."`, supporting `Enter` via `OnSubmit`) and `ArcIcons.Send` button (`aria-label="Send message"`).
   - **History**: Displays `"Previous conversations"` rows showing ticket subject, relative `UpdatedAt` timestamp, and `BadgeVariant.Success` status pills.
4. **Bottom navigation bar**: Three-column tab grid (`Home`, `Messages`, `History`) with icon + label buttons (`type="button"`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Interactive buttons, article cards, and tab switches inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).

## Accessibility and keyboard

- **Keyboard navigation**: All article cards, article reader actions (`Back to guides`, `Still need help? Ask support`), bottom navigation tabs (`Home`, `Messages`, `History`), launcher button, collapse button, `SearchField`, and chat composer `Input` + send button are reachable via `Tab` and `Shift+Tab`. Pressing `Enter` submits the chat composer or opens the first matching guide from `SearchField`.
- **Explicit icon-button labels**: The header collapse button (`aria-label="Close support widget"`, `type="button"`) and chat send button (`aria-label="Send message"`) expose explicit accessible names.
- **High-contrast header & status labels**: Ticket statuses (`Resolved`), reply-time expectations, and sender attributions (`You`, `Arc Support`) are rendered explicitly in text alongside semantic surfaces.

## Responsive behavior

- The expanded widget is sized at `w-88 max-w-full` (`352px` wide, shrinking gracefully on viewports narrower than `352px`), while the message list scrolls internally (`max-h-[240px] overflow-y-auto`) so the header and bottom tab bar stay pinned.

## API reference

Public properties on `SupportWidget` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Greeting` | `string` | `"Hi Maya, how can we help?"` | Personalized welcome heading displayed at the top of the `Home` tab. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root (such as fixed corner positioning). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Help center](/arc/help-center): Full-page customer help portal with categorized documentation.
- [Support conversation](/arc/support-conversation): Multi-pane agent view for managing incoming support threads.
- [Chat thread](/arc/chat-thread): Standalone conversational message stream primitive.
- [Activity feed](/arc/activity-feed): Day-grouped workspace activity stream with category and actor filters.
- [Feature voting](/arc/feature-voting): Compact feature poll card with animated vote counts and share bars.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Support/SupportWidget.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
