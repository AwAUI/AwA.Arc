---
title: "Announcement bar"
summary: "Top-level release banner with accent pill badge, CTA link and dismiss control."
---

<Demo name="Remembered Dismissal" />

## When to use

An announcement bar is a slim, full-width banner anchored at the top of an application shell or marketing page to communicate product-wide news—release highlights, scheduled maintenance windows, or environment indicators—at a glance without obstructing the primary workspace below.

- **Release and changelog highlights**: pair a short `Badge` such as `"New"` with a one-line summary and a `"Read changelog"` action link.
- **Staging or environment notices**: set `Dismissible="false"` with a `"Staging"` badge so operators always know which environment they are inspecting.
- **Scheduled maintenance windows**: surface an upcoming reset or deployment window across every view until dismissed or resolved.
- **Campaigns with remembered dismissal**: wire `OnDismiss` to your preferences or local storage so returning users do not see the same notice twice.

## When not to use

- **Section-specific errors, billing failures, or form warnings**: use [Alert](/arc/alert), which sits inline next to the relevant section.
- **Transient confirmations for a user action**: use [Toast & stack](/arc/toast) or [Toast](/arc/toast-card).
- **Privacy or tracking preference choices**: use [Cookie consent](/arc/cookie-consent), which provides category toggles and consent callbacks.
- **Blocking confirmations that must be answered before continuing**: use [Dialog](/arc/dialog).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<AnnouncementBar Badge="New"
                 Message="AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion."
                 ActionLabel="Read changelog"
                 OnAction="OpenChangelog"
                 Dismissible="true"
                 OnDismiss="RememberDismissal" />
```

### C# composition

```csharp
new AnnouncementBar
{
    Badge = "New",
    Message = "AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion.",
    ActionLabel = "Read changelog",
    OnAction = () => OpenChangelog(),
    Dismissible = true,
    OnDismiss = () => SaveDismissalFlag("arc-0.1-release"),
};
```

## Examples

### Persistent Notice

Set `Dismissible="false"` for critical maintenance or staging environment notices that should remain visible across the session.

<Demo name="Persistent Notice" />

```xml
@using AwA.Arc

<AnnouncementBar Badge="Staging"
                 Message="Scheduled maintenance tonight — staging resets at 00:00 UTC."
                 ActionLabel="Switch to prod"
                 OnAction="SwitchToProd"
                 Dismissible="false" />
```

## Anatomy and states

1. **Banner container** (`data-slot="arc-announcement-bar"`): full-width `bg-surface-muted` strip with a bottom `1px` `border-border` divider (`px-4 py-2`) and `Role.Status`.
2. **Accent badge** (`Badge`): optional `rounded-pill bg-accent text-accent-foreground` pill rendered at the start of the centered content row.
3. **Message** (`Message`): single-sentence announcement copy (`text-sm font-medium text-foreground`) that wraps gracefully on narrow viewports.
4. **Inline action button** (`ActionLabel` / `OnAction`): optional pill link button styled in `text-accent` with a trailing `14px` `ArrowRight` icon.
5. **Dismiss button** (`Dismissible` / `OnDismiss`): when `true` (default), renders a `28px` (`size-7`) close icon button (`aria-label="Dismiss announcement"`) that hides the bar and invokes `OnDismiss`.

### Content guidelines and best practices

- Keep `Message` to **one concise sentence** (around 70 characters or fewer) so the strip stays compact on desktop and mobile widths.
- Use a short 1–2 word `Badge` (`"New"`, `"Beta"`, `"Staging"`) and a verb-first `ActionLabel` (`"Read changelog"`, `"Switch to prod"`).
- Avoid placing more than one `AnnouncementBar` at the top of the same page; multiple top strips compete for attention and push content downward.
- Persist dismissals in `OnDismiss` when showing promotional or release notices so users are not forced to close the same banner on every launch.

### Composition and design tokens

`Class` merges additional Tailwind/Arc utility classes onto the root strip container.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-border`, `--arc-focus-ring`, `--arc-foreground`, `--arc-surface-muted`.

## Motion

- Honors `ArcThemeManager.MotionLevel`: the inline action pill transitions background tint smoothly on hover (`transition-colors`), and clicking the dismiss button hides the strip cleanly without leaving residual gap height.

## Accessibility and keyboard

- **ARIA role**: renders with `Role.Status` (`role="status"`) so assistive technology announces the banner politely without interrupting current speech.
- **Keyboard**: `Tab` moves focus cleanly to the inline `ActionLabel` button (when present) and then to the dismiss button (`aria-label="Dismiss announcement"`), both activated with `Enter` or `Space`.

## API reference

Public properties and callbacks on `AnnouncementBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Badge` | `string?` | `null` | Optional accent pill badge rendered before `Message`. |
| `Message` | `string?` | `null` | Primary announcement copy displayed in the center flex row. |
| `ActionLabel` | `string?` | `null` | Optional trailing action button label paired with a right-arrow icon. |
| `OnAction` | `Action?` | `null` | Callback invoked when the inline action button is clicked. |
| `Dismissible` | `bool` | `true` | When `true`, renders a trailing close button that hides the bar when clicked. |
| `OnDismiss` | `Action?` | `null` | Callback invoked after the user dismisses the announcement bar. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root bar element. |

## Related

- [Alert](/arc/alert): Inline semantic status banner for section-level warnings and confirmations.
- [Toast & stack](/arc/toast): FIFO reactive notification queue with auto-dismiss clock and inline actions.
- [Toast](/arc/toast-card): Standalone presentational and dismissible Arc toast notification card.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional, and category toggles.

## Source

- `src/AwA.Arc.Primitives/Messages/AnnouncementBar.cs`
- NuGet package: `AwAUI.Arc`
