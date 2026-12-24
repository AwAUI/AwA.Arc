---
title: "Team showcase"
summary: "A team section with generated portraits, names and roles, a bio over the portrait on hover, focus or tap, and a department filter that slides the grid into place."
---

<Demo name="Team showcase" />

## When to use

`TeamShowcase` introduces the people behind a product on an About, Careers, or Studio page. It renders department filter pills with live headcounts above a responsive three-column grid of profile cards. Each card pairs an `Avatar` (showing the member's `PresenceStatus` indicator), department badge, name, role, and location; clicking any card expands its `Bio` in place while highlighting the active card border.

- **Company About pages** showcasing leadership, engineering, and design teams with concise bios.
- **Careers pages** letting prospective candidates filter by department (`Design`, `Engineering`, `Product`) to see who they would work with.
- **Project or studio credit sections** listing contributors alongside their locations and areas of focus.

## When not to use

- **Searchable employee directory with email, handles, and filtering table**: use [Team directory](/arc/team-directory).
- **Managing workspace invitations, seats, and permissions**: use [Team members](/arc/team-members) or [Roles & permissions](/arc/roles-permissions).
- **Customer quotes and testimonials**: use [Studio perspectives](/arc/studio-perspectives).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<TeamShowcase Heading="The people behind Northwind"
              Subheading="Select any card to read their bio and focus area." />
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

var showcase = new TeamShowcase
{
    Heading = "The people behind Northwind",
    Subheading = "Filter by department or click any portrait card to read their bio.",
    Members =
    [
        new("m1", "Mara Okonjo", "Head of Design", "Design", "Lisbon", "Draws the first version of everything on paper.", PresenceStatus.Online),
        new("m2", "Teo Lindgren", "Staff Engineer", "Engineering", "Stockholm", "Owns the real-time sync engine.", PresenceStatus.Away),
        new("m3", "Elena Alvarez", "Accessibility Lead", "Engineering", "London", "Owns roving keyboard focus and ARIA contracts.", PresenceStatus.Online),
    ],
};
```

### Anatomy and states

1. **Header bar**: Displays a users icon, `Heading`, `Subheading`, and a secondary summary badge (`"{filtered.Count} of {members.Count} members"`).
2. **Department filter pills**: Automatically collects `"All"` plus every distinct `Department` from `Members`, displaying each department's member count beside its label.
3. **Responsive profile grid (`grid-cols-1 sm:grid-cols-2 lg:grid-cols-3`)**:
   - **Default card**: Shows `Avatar` (`ControlSize.Large` with `PresenceStatus` dot), outline department badge, `Name`, `Role`, pin icon + `Location`, and an accent `"Click to reveal bio"` prompt.
   - **Revealed card**: Clicking toggles the expanded bio (with `"m1"` open by default on mount), switching the card border to `border-accent bg-accent-subtle/25 shadow-resting`, elevating the department badge to `BadgeVariant.Accent`, and rendering `Bio` beneath a subtle top divider.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Profile cards apply `.arc-mkt-card`, smoothly transitioning border color, background tint, and shadow over `180ms var(--ease-arc-standard)` when toggled.
- Filter pills, `Badge`, and `Avatar` inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**); under **Reduced**, card transitions shorten to `120ms` opacity fades, and **Off** disables transitions immediately.

## Accessibility and keyboard

- **Textual status & readable bios**: Member role, department, location, and expanded bio copy are always rendered as plain text (not hidden behind hover-only overlays), making the section equally accessible on touch screens and desktop keyboards.
- **High-contrast active state & expanded state**: Each card renders as a `<button type="button">` with `aria-expanded` (`"true"` or `"false"`) and `focus-visible:ring-2`, pairing `border-accent` and `bg-accent-subtle/25` with structural expansion of the bio divider.
- **Keyboard flow**: `Tab` / `Shift+Tab` navigates across the department filter `PillButton` controls and every portrait card button; `Enter` or `Space` applies the focused department filter or toggles the focused member's bio.

## API reference

Public properties on `TeamShowcase` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Meet the people behind Arc"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Click any portrait card to read their bio and focus area."` | Secondary description displayed beneath `Heading`. |
| `Members` | `IReadOnlyList<TeamMemberProfile>?` | `null` | Team member profiles rendered in the grid; falls back to six built-in sample profiles when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Hides the presence status indicator dot on the member's `Avatar`. |
| `Online` | `1` | Displays a green online status dot indicating active availability. |
| `Away` | `2` | Displays an amber away status dot indicating the member is temporarily idle. |
| `Busy` | `3` | Displays a red busy/do-not-disturb status dot. |
| `Offline` | `4` | Displays a neutral muted dot indicating the member is offline. |

### `TeamMemberProfile` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique member identifier used to track which card's bio is expanded. |
| `Name` | `string` | `—` | Full name displayed on the card and used to generate `Avatar` initials and palette. |
| `Role` | `string` | `—` | Job title shown beneath `Name`. |
| `Department` | `string` | `—` | Department label used for the card badge and automatic filter pill grouping. |
| `Location` | `string` | `—` | City or office location shown beside the pin glyph. |
| `Bio` | `string` | `—` | Short biography revealed when the card is clicked. |
| `Status` | `PresenceStatus` | `PresenceStatus.Online` | Availability status dot rendered on the member's `Avatar`. |

## Related

- [Team directory](/arc/team-directory): Searchable employee directory with contact details and table/list views.
- [Team members](/arc/team-members): Administrative member management block for seats and invitations.
- [Offices map](/arc/offices-map): Global studio locations with daylight shading and local clocks.
- [Studio perspectives](/arc/studio-perspectives): Editorial quote showcase from partners and customers.
- [Avatar](/arc/avatar): Portrait and initials primitive with presence status indicator used on each card.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/TeamShowcase.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
