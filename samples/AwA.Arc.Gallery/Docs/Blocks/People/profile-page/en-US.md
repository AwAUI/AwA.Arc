---
title: "Profile page"
summary: "Member profile screen with an immersive cover banner, online avatar, an editable About sidebar with KPI tiles, Activity timeline and Projects grid tabs, and live save announcements."
---

<Demo name="Profile page" />

## When to use

`ProfilePage` renders a complete member profile layout inside a single card: an immersive gradient cover header with an `Avatar` (`PresenceStatus.Online`), name, role and location line, and an `"Edit profile"` action button (swapping to `"Cancel"` and `"Save profile"` buttons while editing); a two-column responsive body pairing an About & KPI column on the left with a `SegmentedControl`-switched content area on the right (`Activity` timeline vs. `Projects` milestone grid).

- **In-app user profile and inline editing**: toggle directly between read mode and draft-backed edit mode (`Display name`, `Title`, `Location`, and `Bio` fields) without routing to a separate settings screen. Edits stay in draft states until `"Save profile"` is clicked (or `Enter` is pressed in a single-line field), validating a non-empty display name before updating the profile and showing a success `Alert` banner; clicking `"Cancel"` or pressing `Escape` discards draft changes.
- **Colleague overview**: showcase a teammate's bio, merged PRs/reviews/projects KPI tiles, recent `Timeline` activity, and project milestone progress bars in one scannable page.
- **Portfolio or engineering showcase**: display project cards with status badges (`BadgeVariant.Success`, `BadgeVariant.Secondary`, `BadgeVariant.Warning`) and completion progress bars.

## When not to use

- **Account security, password, or notification settings**: use [Settings page](/arc/settings-page) or [Security settings](/arc/security-settings) for sensitive preferences and credentials.
- **Browsing an entire organization**: use [Team directory](/arc/team-directory) or [Team members](/arc/team-members) when users need to search or filter across many people.
- **Standalone tab switching**: use [Tabs](/arc/tabs) or [Segmented control](/arc/segmented-control) when you only need a switcher outside a profile layout.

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

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<ProfilePage Class="max-w-5xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var profile = new ProfilePage
{
    Class = "max-w-5xl mx-auto",
};
profile.Rest = new()
{
    ["aria-label"] = "Member profile",
};
```

### Anatomy

- **Cover banner (`arc-app-immersive-bg`)**: a `h-28` header layered with radial `--arc-accent-subtle` and `--arc-success-subtle` gradients over `--arc-surface-muted`. Houses a `ControlSize.Large` `Avatar`, display name, `{role} · {location}` subtitle, and either the `"Edit profile"` secondary `Button` in read mode or `"Cancel"` (ghost) and `"Save profile"` (primary) buttons in edit mode.
- **Confirmation banner**: when saving edits, a success `Alert` (`AlertTone.Success`) mounts above the body columns and triggers `BlockAnnouncer`.
- **Left column (`lg:col-span-2`)**: in read mode, shows the `"About"` bio paragraph, three `BlockParts.KpiTile` metrics (`PRs merged`, `Reviews`, `Projects`), and contact email. In edit mode, swaps to draft-bound `Input` controls (`Display name`, `Title`, `Location`) with `Enter` submit and a 3-row `Textarea` (`Bio`); leaving `Display name` blank marks the field `Invalid` and displays `"Display name cannot be empty."` without closing edit mode.
- **Right column (`lg:col-span-3`)**: controlled by a `SegmentedControl` switching between `"activity"` (an Arc `Timeline` of milestones with `TimelineTone`) and `"projects"` (a responsive 1- or 2-column grid of project cards with `Badge` and `BlockParts.ProgressBar`).

### Responsive grid

Below the `lg` breakpoint, the 5-column profile grid collapses cleanly into a single vertical stack with the About/Edit panel above the `SegmentedControl` tabs. Inside the `Projects` tab, cards lay out in two columns from `sm` upward and single-column on narrow screens.

### Composition and shell properties

`ProfilePage` wraps its content in the shared `arc-block-card` shell. Use `Class` to constrain width or spacing and `Rest` to forward `id`, `data-*`, or `aria-*` attributes to the root container.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Segmented switch and progress bars**: switching between `Activity` and `Projects` animates the `SegmentedControl` thumb via Arc's smooth spring, while project milestone bars in `Projects` transition width via `.arc-block-bar` (320 ms on `--ease-arc-smooth`).
- **Reduced and off modes**: under `ArcThemeManager.MotionLevel` set to `ArcMotionLevel.Reduced`, spatial motion drops to quick opacity fades (120 ms); under `ArcMotionLevel.Off`, tab and edit-mode transitions snap immediately.

## Accessibility and keyboard

- **Live save announcement**: saving edits sets `_savedBanner` and passes it to `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`), informing screen readers of the updated display name.
- **Keyboard navigation**: `Tab` moves from the `"Edit profile"` button (or `"Cancel"` / `"Save profile"` while editing) through the form fields and into the `SegmentedControl` options (`Left`/`Right` arrows switch between `Activity` and `Projects`). While editing, pressing `Enter` in `Display name`, `Title`, or `Location` saves the profile, and pressing `Escape` anywhere inside the block cancels edit mode and discards unsaved drafts.
- **Semantic contrast and focus**: cover text and bio details use `--arc-foreground` and `--arc-text-secondary` OKLCH tokens for legibility over the tinted cover in both Light and Dark themes.

## API reference

Public properties on `ProfilePage`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Team members](/arc/team-members): Workspace roster with search, role selector, quick invite, and removal confirmation.
- [Invite people](/arc/invite-people): Invite composer with suggestion chips, seat meter, and pending list.
- [Roles and permissions](/arc/roles-permissions): Role-by-permission matrix with locked Owner column and review bar.
- [Timeline](/arc/timeline): Activity stream primitive rendered inside the `Activity` tab.
- [Segmented control](/arc/segmented-control): Pill switcher driving the `Activity` and `Projects` view toggle.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/People/ProfilePage.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
