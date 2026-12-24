---
title: "Settings page"
summary: "A full settings page: section navigation with an account card, the chosen section beside it, and a save bar for unsaved changes."
---

<Demo name="Settings page" />

## When to use

`SettingsPage` provides a complete multi-section settings workspace inside a `BlockParts.Shell` container (`arc-block-settings-page`). A left navigation rail anchors an active user `Avatar` summary card above five sections (**Profile**, **Notifications**, **Appearance**, **Billing**, **Danger zone**), renders the active section's controls in the main content column, and reveals a sticky bottom bar whenever editable preferences are modified so users can save or reset pending edits in one step.

- **SaaS or team workspace settings console**: organize profile details, notification toggles, theme/accent preferences, billing/API meter usage, and destructive workspace deletion into one coherent two-column layout (`flex-col md:flex-row`).
- **Explicit dirty-state review before saving**: editing display name, email, notification switches, color mode, or accent palette marks the page dirty and surfaces `"You have unsaved changes"` with `"Reset"` and `"Save changes"` buttons.
- **High-risk lifecycle guardrails**: isolate irreversible actions inside `"Danger zone"` with a `AlertTone.Danger` warning and a `HoldToConfirm` trigger (`"Hold to delete workspace"`) instead of mixing destructive buttons into normal save flows.

## When not to use

- **Quick keyboard search across flat instant-apply settings**: use [Settings command](/arc/settings-command) when users want to filter and flip preferences from one search field without sections or a save bar.
- **Dedicated account security checkup, password rotation, and active sessions**: use [Security settings](/arc/security-settings) on its own or inside a security route.
- **Full subscription invoice tables and editable payment cards**: use [Billing overview](/arc/billing-overview) or [Usage billing](/arc/usage-billing) instead of the compact billing summary card shown here.
- **Single-purpose card or generic tab switcher**: use [Tabs](/arc/tabs) for read-only view switching without dirty-state save bars, or [Sidebar](/arc/sidebar) for top-level application navigation.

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

### Declarative `.awaui` example

```xml
@using AwA.Arc.Blocks

<SettingsPage Class="max-w-5xl mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var settingsPage = new SettingsPage
{
    Class = "max-w-5xl",
};
```

### Anatomy and sections

1. **Left navigation rail (`md:w-60`)**: stacks an account summary card (`Avatar` with `PresenceStatus.Online`, display name, and email reflecting live edits from the Profile form) above the five section buttons (`Profile`, `Notifications`, `Appearance`, `Billing`, `Danger zone`). The active button highlights with `bg-accent-subtle text-accent` (or `bg-danger-subtle text-danger` for Danger zone).
2. **Active section panel**:
   - **Profile**: `"Display name"` (`Maya Lin`) and `"Email address"` (`maya@acme.dev`, `InputType = "email"`) `Input` fields.
   - **Notifications**: two `Switch` toggle rows (`"Weekly activity digest"` and `"Instant @mention alerts"`).
   - **Appearance**: `"Color mode"` `SegmentedControl` (`System`, `Light`, `Dark`) and `"Accent palette"` `Select` (`Cobalt`, `Emerald`, `Violet`, `Amber`).
   - **Billing**: two `BlockParts.KpiTile` cards (`"Current plan"` `"Pro · $240/mo"`, `"Active seats"` `"14 / 15"`) above an `"Included API calls"` `UsageMeter` (`720,000 / 1,000,000 calls`).
   - **Danger zone**: `AlertTone.Danger` banner (`"Delete workspace"`) paired with a `ButtonVariant.Danger` `HoldToConfirm` control (`"Hold to delete workspace"`).
3. **Sticky Save/Reset bar & status strip**: when any editable field changes (`_dirty.Value == true`), a bottom bar renders `"You have unsaved changes"`, `"Reset"` (reverts all fields to defaults), and `"Save changes"` (`ArcIcons.Check`). Saving or queuing deletion shows a confirmation strip and updates `BlockAnnouncer`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- `SettingsPage` follows `ArcThemeManager.MotionLevel` across `.arc-app-row` navigation items (`140ms var(--ease-arc-standard)` in `arc-blocks-app.css`), `SegmentedControl`, `Switch`, `Select`, `UsageMeter`, and `HoldToConfirm`: **Full** plays hover, pill, switch, and hold-progress transitions; **Reduced** collapses row transitions to `120ms` opacity fades; **Off** disables transition animations immediately.

## Accessibility and keyboard

- **Polite status announcements**: `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces `"Reset unsaved changes"`, `"Saved settings changes"`, and `"Workspace deletion request queued (demo mode)"`.
- **Responsive layout & deliberate danger confirm**: the layout stacks cleanly on narrow viewports (`flex-col md:flex-row`) while keeping destructive workspace deletion behind `HoldToConfirm`, which requires sustained pointer or keyboard hold.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through the section navigation buttons (`Profile` through `Danger zone`), the active section's inputs/toggles/`SegmentedControl`/`Select`/`HoldToConfirm`, and the `"Reset"` / `"Save changes"` buttons when visible; `Enter` or `Space` activates focused controls.

## API reference

Public properties on `SettingsPage` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Settings command](/arc/settings-command): Searchable settings command palette for instant-apply preferences.
- [Security settings](/arc/security-settings): Security score checkup, inline password form, 2FA toggle, and signed-in sessions.
- [Notification preferences](/arc/notification-preferences): Event-by-channel notification routing matrix with project overrides and live previews.
- [Billing overview](/arc/billing-overview): Subscription plan card, editable payment method, and invoice history table.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold confirmation primitive protecting the Danger zone action.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SettingsPage.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
