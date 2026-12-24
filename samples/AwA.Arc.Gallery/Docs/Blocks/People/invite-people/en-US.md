---
title: "Invite people"
summary: "Workspace invite composer with email input, role selector, one-click suggestion chips, live seat meter, and a pending invitations list with inline role editing and revocation."
---

<Demo name="Invite people" />

## When to use

`InvitePeople` is the self-contained collaboration panel behind an "Invite people" flow: a composer row with an email field, a role picker, and a send button, paired with quick-add suggestion chips, a workspace seat meter, and a live list of pending invitations. Clicking a suggestion chip sends an invite directly if seats remain and marks the chip as invited; every invite immediately updates the `UsageMeter`, prepends to the pending list, and announces the change to screen readers via `BlockAnnouncer`.

- **Workspace onboarding and team growth**: let admins invite collaborators by typing an email address or picking from suggested directory teammates without leaving the current dialog or settings card.
- **Seat-capped plans**: `ActiveSeats` plus the live pending invitation count drive the header badge and `UsageMeter`. Once `totalUsed >= SeatLimit`, the header badge switches to `BadgeVariant.Warning`, the send button disables, and suggestion chips stop adding new invites.
- **Managing unaccepted invites in place**: change a pending invitee's role (`Admin`, `Editor`, `Viewer`) or revoke an outstanding invitation directly from the pending list.

## When not to use

- **Managing active members alongside pending invites**: use [Team members](/arc/team-members) when you need a searchable roster of existing members, role filtering, and inline removal confirmation.
- **Configuring what each role can access**: use [Roles and permissions](/arc/roles-permissions) for a permission matrix instead of assigning a role per invite.
- **Plain keyword or recipient tagging**: use [Tag input](/arc/tag-input) when entries are generic tags without seat limits or pending-invite tracking.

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

<InvitePeople ActiveSeats="9"
              SeatLimit="15"
              Suggestions="@_suggestedTeammates"
              Class="mx-auto" />
```

### C# composition

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

var inviteBlock = new InvitePeople
{
    ActiveSeats = 6,
    SeatLimit = 10,
    Suggestions =
    [
        new("s1", "Nadia Patel", "Staff Designer", "nadia@acme.dev", "Design", "NP", PresenceStatus.Online),
        new("s2", "Liam O'Connor", "Backend Engineer", "liam@acme.dev", "Platform", "LO", PresenceStatus.Away),
        new("s3", "Hana Sato", "QA Lead", "hana@acme.dev", "Quality", "HS", PresenceStatus.Online),
    ],
};
```

### Anatomy

- **Header bar**: displays the users icon, title ("Invite teammates"), subtitle, and a live seat counter badge (`{totalUsed} / {SeatLimit} seats`) that shifts from `BadgeVariant.Secondary` to `BadgeVariant.Warning` at capacity.
- **Invite composer**: a wrapping row combining a labeled email `Input` (`Placeholder="teammate@company.com"`), a `Select` role dropdown (`Admin`, `Editor`, `Viewer`, defaulting to `Editor`), and a primary `Button` ("Send invite").
- **Suggestion chips**: renders a pill button for each `BlockPerson` in `Suggestions`. Already-invited emails show `"Invited"` and become active-styled so they cannot be duplicated.
- **Seat meter**: a `UsageMeter` tracking `"Workspace seats (active + pending)"` against `SeatLimit`.
- **Pending invitations card**: lists each pending invite with an `Avatar`, display name, email and timestamp, an inline role `Select`, and a ghost `"Revoke"` button, or an empty-state message when all invites are revoked.

### Validation and seat accounting

Email submission (via **Send invite** or pressing `Enter` in the email `Input`) trims the input and verifies it has a valid local part, `@`, a domain containing `.`, and no spaces, as well as checking that the email does not already have a pending invite. Invalid input marks the email `Input` with `Invalid = true`, displays an inline error (`"Enter a valid email address to invite."` or `"{email} already has a pending invite."`), keeps the draft intact, and announces the error through `BlockAnnouncer`. Valid invites derive a fallback display name from the email local part when invoked from the email input, prepend to the pending list with `"Just now"`, clear the input, and increment the live seat count.

### Composition and shell properties

`InvitePeople` wraps its content in the shared `arc-block-card` shell (`max-w-xl w-full`). Pass `Class` to merge Tailwind/Arc utility classes onto the outer card, or pass HTML attributes such as `id` and `aria-label` via `Rest`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Card, pills, and seat bar**: transitions follow `ArcThemeManager.MotionLevel` (`arc-blocks.css`). Under `ArcMotionLevel.Full`, `.arc-block-card` animates border and shadow over 160 ms, `.arc-block-pill` transitions background and border colors over 150 ms, and the `UsageMeter` progress bar animates width over 320 ms on `--ease-arc-smooth`.
- **Reduced and off modes**: `ArcMotionLevel.Reduced` collapses bar and card transitions to a 120 ms opacity fade; `ArcMotionLevel.Off` applies all state updates instantaneously.

## Accessibility and keyboard

- **Live status announcements**: every valid invite, invalid email warning, and revocation updates the embedded `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`).
- **Keyboard navigation**: `Tab` moves sequentially through the email `Input`, role `Select`, `"Send invite"` `Button`, each suggestion pill (`aria-pressed`), and each pending row's role `Select` and `"Revoke"` `Button`.
- **Contrast and focus rings**: semantic OKLCH tokens maintain contrast across Light and Dark appearances, and interactive pills and buttons display `focus-visible:ring-2` rings during keyboard focus. Provide a clarifying `aria-label` via `Rest` if embedding multiple invite panels on the same screen.

## API reference

Public properties on `InvitePeople`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveSeats` | `int` | `9` | Number of already occupied seats counted alongside pending invitations against `SeatLimit`. |
| `SeatLimit` | `int` | `15` | Maximum workspace seat capacity; reaching or exceeding it disables sending and switches the header badge to warning styling. |
| `Suggestions` | `IReadOnlyList<BlockPerson>` | `3 items` | Suggested directory teammates rendered as one-click pill buttons below the composer. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root (`max-w-xl w-full`). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the suggested person. |
| `Name` | `string` | `—` | Display name shown on the suggestion chip and avatar. |
| `Role` | `string` | `—` | Job title or workspace role metadata for the person. |
| `Email` | `string` | `—` | Email address checked against pending invites and used when sending an invitation. |
| `Team` | `string?` | `—` | Optional department or team name. |
| `Initials` | `string?` | `—` | Optional explicit initials when no avatar image is provided. |
| `Status` | `PresenceStatus` | `PresenceStatus.Online` | Online availability state for the person. |

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No presence dot is rendered. |
| `Online` | `1` | Active and currently available. |
| `Away` | `2` | Idle or temporarily away. |
| `Busy` | `3` | Do-not-disturb or focused state. |
| `Offline` | `4` | Signed out or unreachable. |

## Related

- [Team members](/arc/team-members): Full workspace roster with search, role filtering, quick invite, and inline removal confirmation.
- [Roles and permissions](/arc/roles-permissions): Interactive role-by-permission matrix with locked Owner access and unsaved-changes review bar.
- [Profile page](/arc/profile-page): Individual member profile with cover banner, stats, Activity/Projects tabs, and inline profile editing.
- [Usage meter](/arc/usage-meter): Standalone quota bar used to track seat allocation.
- [Tag input](/arc/tag-input): Lightweight chip input for free-form labels and keywords.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/People/InvitePeople.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
