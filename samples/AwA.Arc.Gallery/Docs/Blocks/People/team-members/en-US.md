---
title: "Team members"
summary: "Workspace members roster with a rolling seat counter badge, quick email invite bar, live search and role filter, inline role selectors, pending invitations, and two-step removal confirmation."
---

<Demo name="Team members" />

## When to use

`TeamMembers` is the primary people management block for a workspace settings screen: it combines a quick-invite toolbar, live search by name or email, role filtering (`All`, `Owner`, `Admin`, `Editor`, `Viewer`), active member rows with `PresenceStatus` avatars, inline role switching, two-step removal confirmation, and a separate pending invitations section. An `AnimatedCounter` badge in the header tracks total occupied seats (`active + pending`) against `SeatLimit`.

- **Workspace access administration**: view every member's name, email, online presence dot, and current role, while keeping the `Owner` badge read-only so ownership cannot be accidentally downgraded or removed.
- **Fast invitation and seat enforcement**: type an email in the quick-invite input and click `"Invite"` (or press `Enter`) to add a pending invitation (`Editor` by default) and roll the header counter upward; invalid email addresses and duplicate workspace emails render inline `text-danger` validation messages and announce the error without adding a seat. Once `all.Count >= SeatLimit`, the `"Invite"` button disables automatically and `Enter` submission is blocked.
- **Safe member removal**: clicking the trash icon swaps that row's trailing action to `"Confirm remove"` and `"Cancel"` inline, preventing accidental one-click removals without opening a modal dialog.

## When not to use

- **Dedicated multi-suggestion invite dialog**: use [Invite people](/arc/invite-people) when you want teammate suggestion chips and a `UsageMeter` breakdown without the full member roster.
- **Editing permission rules per role**: use [Roles and permissions](/arc/roles-permissions) to configure what each role is allowed to do.
- **Public-facing or department directory**: use [Team directory](/arc/team-directory) when browsing bios, titles, and departments rather than managing seat access.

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

<TeamMembers SeatLimit="12" Class="max-w-4xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var members = new TeamMembers
{
    SeatLimit = 20,
    Class = "max-w-4xl mx-auto",
};
```

### Anatomy

- **Header bar**: users icon, `"Team members"` title, subtitle, and a secondary `Badge` embedding an `AnimatedCounter` next to `"/ {SeatLimit} seats"`.
- **Toolbar**: pairs a quick-invite `Input` (`Placeholder="Quick invite by email..."`, `OnSubmit` when under `SeatLimit`, inline validation error display) and `"Invite"` `Button` on the left with a `SearchField` and role filter `Select` on the right.
- **Active members list**: each row renders an `Avatar` (`Size = ControlSize.Small`, with `PresenceStatus`), name, email, and trailing action—either an outline `"Owner"` `Badge`, an inline role `Select` plus trash `Button`, or the inline `"Confirm remove"` / `"Cancel"` pair when that row is pending confirmation.
- **Pending invitations section**: rendered whenever at least one pending invite exists, displaying each invitee's `Avatar`, email, `"Invited as {Role}"` caption, and a ghost `"Revoke"` `Button`.

### Filtering and live updates

Search matches case-insensitively against both `Name` and `Email` while respecting the active role filter. Quick-invite validates basic email structure (`local@domain.tld` without spaces) and rejects addresses already in `_members` (case-insensitively) with inline error messages (`"Enter a valid email address to invite."` or `"{email} is already in this workspace."`), clearing the error on the next keystroke. Valid invites, role changes, removals, and revocations update the list immediately and push a descriptive message to `BlockAnnouncer`.

### Composition and shell properties

`TeamMembers` wraps its content in the shared `arc-block-card` shell. Use `Class` to merge Tailwind/Arc utility classes onto the outer container, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Rolling seat counter**: the header `AnimatedCounter` rolls digit by digit whenever a quick invite is added or a member/pending invite is removed.
- **Card and row transitions**: respects `ArcThemeManager.MotionLevel`. Under `ArcMotionLevel.Reduced`, `.arc-block-card` and counter motions avoid spatial slides and roll transitions; under `ArcMotionLevel.Off`, all counts and row updates apply immediately.

## Accessibility and keyboard

- **Live status announcements**: inviting a teammate, invite validation/duplicate errors, changing a member's role, removing a member, or revoking a pending invitation updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`).
- **Keyboard navigation**: `Tab` moves through the quick-invite `Input` (`Enter` submits while seats remain), `"Invite"` `Button`, `SearchField`, role filter `Select`, each member row's role `Select` and remove `Button` (or `"Confirm remove"` / `"Cancel"`), and each pending row's `"Revoke"` `Button`.
- **Two-step confirmation and icon labeling**: clicking the icon-only trash button (which carries `aria-label="Remove {Name}"`) replaces the action area in place rather than deleting immediately, giving keyboard and pointer users an explicit cancel option.

## API reference

Public properties on `TeamMembers`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SeatLimit` | `int` | `12` | Maximum workspace seat limit; disables the quick-invite button once total active plus pending seats reach this number. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Invite people](/arc/invite-people): Focused invite composer with suggestion chips and seat meter.
- [Roles and permissions](/arc/roles-permissions): Matrix defining what each role can access across the workspace.
- [Profile page](/arc/profile-page): Single-person profile with bio, stats, Activity, and Projects tabs.
- [Team directory](/arc/team-directory): Browse teammates by department and contact details.
- [Animated counter](/arc/animated-counter): Rolling numeric counter powering the header seat badge.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/People/TeamMembers.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
