---
title: "Share access"
summary: "Collaborative document sharing panel with validated multi-email chip input, directory autocomplete, per-member role menus, inline Undo, and general link access controls."
---

<Demo name="Preview" />

## When to use

`ShareAccess` provides the complete sharing workflow for a document, workspace board, or project file. At the top, an email chip field validates addresses and suggests workspace contacts from a ranked directory popover while a role picker assigns the default permission for new invites. Below it, the collaborator list renders each member with their avatar, status badges, and per-row role menu (plus an inline Undo bar after removal), followed by General access link visibility controls and a layout-stable Copy link footer.

- **Documents, boards, and design files**: invite teammates and external collaborators by email, adjust roles between Viewer, Commenter, Editor, and Admin, and copy a link in one surface.
- **Organization workspaces**: use `OrganizationName` with `ShareLinkScope.Workspace` so colleagues signed in to the same workspace can open links without making them public on the internet.
- **Server-validated sharing flows**: attach `InviteHandler` to run async API requests with a spinning Invite button, inline error recovery, and preserved chips on failure.
- **Embedded settings or modal dialogs**: drop `ShareAccess` inside a [Dialog](/arc/dialog), [Popover](/arc/popover), or settings card—its responsive layout adapts automatically below `460 px`.

## When not to use

- **OS-level or social share sheets**: use [Share sheet](/arc/share-sheet) or [Referral card](/arc/referral-card) when sharing targets external apps or referral links.
- **Full workspace member & seat billing administration**: use a dedicated members table and seat management flow rather than a per-resource sharing panel.
- **Read-only link copying with no permissions UI**: use [Copy button](/arc/copy-button) beside a read-only input.

## Usage

Install `AwAUI.Arc.Pro` and register Arc theme tokens and Pro controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
AwA.Arc.Pro.ArcProControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pro

<ShareAccess Title="Share “Q3 launch plan”"
             OrganizationName="Fieldwork"
             SelfId="m1"
             ShareUrl="https://uiarc.dev/files/q3-launch-plan"
             DefaultScope="@ShareLinkScope.Restricted"
             DefaultMembers="@_members"
             Directory="@_directory"
             OnDone="@CloseDialog" />
```

### C# usage

```csharp
using AwA.Arc.Pro;

var shareAccess = new ShareAccess
{
    Title = "Share “Q3 launch plan”",
    OrganizationName = "Fieldwork",
    SelfId = "m1",
    ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
    DefaultScope = ShareLinkScope.Restricted,
    DefaultMembers = members,
    Directory = workspaceDirectory,
    InviteHandler = async (emails, role, ct) => await api.SendInvitesAsync(emails, role, ct),
    OnPeopleInvited = (added, role) => SaveInvites(added, role),
    OnRoleChange = (member, role) => SaveRole(member.Id, role),
    OnRemoveMember = member => RevokeAccess(member.Id),
    OnUndoRemove = (member, index) => RestoreAccess(member, index),
    OnScopeChange = (scope, role) => SaveLinkPolicy(scope, role),
    OnDone = () => CloseDialog(),
};
```

## Examples

### Narrow dialog & localization

Below `460 px` (`ShareAccessTokens.NarrowWidth`), the panel automatically switches from `24 px` to `16 px` padding and stacks the invite role picker and Invite button beneath the address chip field. Pass a `ShareAccessLabels` instance to localize every visible label, validation error, and live-region announcement.

<Demo name="Narrow dialog & localization" />

### Reduced & Off motion

Set `MotionLevel` per instance (or inherit `ArcThemeManager.MotionLevel`). Under **Reduced** motion, the rolling collaborator count, newly-invited row accent highlight, scope icon morph, and copy check degrade to brief crossfades without spatial slides or refusal shakes. Under **Off**, every state transition snaps immediately with zero active animation timers.

<Demo name="Reduced & Off motion" />

## Anatomy and states

1. **Header**: renders `Title` (or formats `DocumentName` via `Labels.Title` when `Title` stays at its default) and optional `Description`.
2. **Invite row**: multi-email chip input (comma, `Enter`, `Space`, or `Tab` commits validated chips; multi-email paste splits multiple addresses; `"Name <email>"` mail-client format is normalized via `ShareAccessEmail`), paired with an invite `ShareRole` picker (`136 px`) and `Invite` submit button.
3. **Directory autocomplete popover**: matches `Directory` contacts excluding existing members and queued chips, ranking name prefixes (`0`), word prefixes (`1`), email prefixes (`2`), name substrings (`3`), and email substrings (`4`).
4. **People with access**: scrollable list (`max-height: 260 px`, `52 px` rows) with deterministic OKLCH avatars, `(you)` badge (matched by `SelfId` or case-insensitive `CurrentUserEmail`), `Invite sent` pill for `Pending` members, immutable `Owner` label when `IsOwner` is `true`, and per-member role menu (`Viewer`, `Commenter`, `Editor`, `Admin`, plus destructive `Remove access`).
5. **Inline Undo bar**: removing a member shows an auto-dismissing (`UndoTimeoutMs = 6000 ms`) banner allowing `Undo` to restore the collaborator at their exact original index.
6. **General access & footer**: retained `DrawingSurface` scope tile (`36 px`) morphing between Lock (`Restricted`), Users (`Workspace`), and Globe (`AnyoneWithLink`), scope selector popover, conditional link-role picker (`Viewer`, `Commenter`, `Editor`), fixed-width `Copy link` button (`1900 ms` confirmation hold), and `Done` button.

### Programmatic control

`ShareAccess` exposes imperative helpers alongside its callbacks: `InviteAsync`, `ChangeRole`, `RemoveMember`, `UndoRemove`, `SetLinkScope`, `SetLinkRole`, and `CopyLink`, plus read-only runtime snapshots (`Members`, `Chips`, `CurrentScope`, `CurrentLinkRole`, `CurrentInviteRole`, `IsInviting`, `IsNarrow`, `LastAnnouncement`).

### Best practices

- **Set `SelfId` or `CurrentUserEmail`**: ensures the signed-in collaborator sees the `(you)` badge beside their name.
- **Use `InviteHandler` for server validation**: if the async task throws, `ShareAccess` stops the spinner, shows the localized error beneath the chip field, and keeps entered email chips intact so users do not have to retype addresses.
- **Keep `OrganizationName` short**: e.g., `"Fieldwork"` rather than a full legal entity name, since it interpolates into `"Anyone at {OrganizationName}"`.
- **Disable link copying cleanly**: leave `ShareUrl` empty or `null` when a resource does not support link sharing.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Uses a zero-rebuild `ShareAccessAnimator` that updates element styles and retained `DrawingSurface` canvases directly without re-running `Build()` per animation frame (`BuildCount` stays static during animations, and `HasActiveAnimationTimer` drops to `false` at rest).
- **Full motion**: critically damped rolling count odometer (`RollSpring`), stiff refusal shake on invalid/duplicate email (`ShakeSpring`, `k=961, c=62`), snappy `DrawingSurface` Lock ↔ Users ↔ Globe icon morph (`IconPopSpring`), and `1.10 s` row accent highlight fade.
- **Reduced / Off motion**: honors `MotionLevel ?? ArcThemeManager.MotionLevel`; **Reduced** uses short crossfades (`0.14 s` / `0.45 s` highlight) with no shake or translation, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `alert` for inline email validation errors, `status` with `aria-live="polite"` for live screen-reader announcements (`InvitedAnnouncement`, `RoleAnnouncement`, `RemovedAnnouncement`, `RestoredAnnouncement`, `LinkCopiedAnnouncement`), `listbox` / `option` for directory autocomplete, and `menu` / `menuitemradio` / `menuitem` for role and scope popovers.
- **ARIA attributes**: `aria-autocomplete`, `aria-checked`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-live`, and `aria-selected`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Comma`, `Enter`, `Space`, `Tab` (in email field) | Validates and commits the typed email into a chip (or selects the highlighted autocomplete contact). |
| `Backspace` (on empty email field) | Removes the last queued email chip. |
| `ArrowUp` / `ArrowDown` | Navigates directory autocomplete options or items inside an open role/scope popover. |
| `Enter` (empty field or with chips) | Submits queued invitations when no autocomplete option is active. |
| `Escape` | Dismisses the directory autocomplete list or active role/scope popover. |
| `Tab` / `Shift+Tab` | Moves keyboard focus through the chip input, invite role picker, Invite button, member role buttons, scope/link-role pickers, Copy link, and Done. |

## API reference

Public properties, callbacks, and programmatic methods on `ShareAccess`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentUserEmail` | `string?` | `null` | Optional email of the current user (case-insensitive fallback for the `(you)` badge). |
| `DefaultInviteRole` | `ShareRole` | `ShareRole.Editor` | Initial role selected for new invitations. |
| `DefaultLinkRole` | `ShareRole` | `ShareRole.Viewer` | Initial link permission role when scope is not `Restricted`. |
| `DefaultScope` | `ShareLinkScope` | `ShareLinkScope.Restricted` | Initial general access link visibility scope. |
| `Description` | `string?` | `null` | Optional subtitle displayed beneath the panel heading. |
| `DocumentName` | `string?` | `null` | Optional document name formatted via `Labels.Title` when `Title` is unchanged. |
| `Labels` | `ShareAccessLabels` | `English defaults` | Localizes every visible label, validation message, and ARIA live announcement. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance `Full` / `Reduced` / `Off` motion override (`null` inherits theme). |
| `OrganizationName` | `string` | `""` | Organization or workspace name shown in the `Workspace` general access scope. |
| `SelfId` | `string?` | `null` | Member `Id` of the current user; their row displays the `(you)` badge. |
| `ShareUrl` | `string` | `"https://uiarc.dev/files/q3-launch-plan"` | Document URL copied by `Copy link`; `null` or empty disables copying. |
| `Title` | `string` | `"Share “Q3 launch plan”"` | Explicit panel heading. |
| `UndoTimeoutMs` | `int` | `6000` | Auto-dismiss timeout for the inline Undo removal banner in ms (`0` disables auto-dismiss). |
| `DefaultMembers` | `IReadOnlyList<ShareMember>?` | `null` | Initial collaborators shown in the People with access list. |
| `Directory` | `IReadOnlyList<ShareContact>?` | `null` | Workspace directory contacts suggested in the ranked autocomplete popover while typing. |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | Optional clipboard copy override for headless tests or custom platforms. |
| `InviteHandler` | `Func<IReadOnlyList<string>, ShareRole, CancellationToken, Task>?` | `null` | Optional async invitation hook; spins Invite while running and preserves chips on failure. |
| `OnCopyLink` | `Action<string>?` | `null` | Raised after the share link is copied. |
| `OnDone` | `Action?` | `null` | Raised when the Done button is clicked. |
| `OnInvite` | `Action<ShareMember>?` | `null` | Raised once for each newly invited collaborator. |
| `OnPeopleInvited` | `Action<IReadOnlyList<ShareMember>, ShareRole>?` | `null` | Raised once per invite batch with all added members and their assigned role. |
| `OnReady` | `Action<ShareAccess>?` | `null` | Optional callback invoked once mounted with this `ShareAccess` instance. |
| `OnRemoveMember` | `Action<ShareMember>?` | `null` | Raised after a collaborator's access is removed. |
| `OnRoleChange` | `Action<ShareMember, ShareRole>?` | `null` | Raised after a collaborator's role is updated. |
| `OnScopeChange` | `Action<ShareLinkScope, ShareRole>?` | `null` | Raised after general access link scope or link role changes. |
| `OnUndoRemove` | `Action<ShareMember, int>?` | `null` | Raised after a removed collaborator is restored via the inline Undo bar. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root panel. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `read-only` | Total `Build()` passes executed by this component instance. |
| `Chips` | `IReadOnlyList<string>` | `read-only` | Snapshot of currently queued email chips. |
| `CurrentInviteRole` | `ShareRole` | `read-only` | Currently selected role for new invitations. |
| `CurrentLinkRole` | `ShareRole` | `read-only` | Currently selected permission role for general link access. |
| `CurrentScope` | `ShareLinkScope` | `read-only` | Currently selected general access link scope. |
| `CurrentScopeMorphProgress` | `double` | `read-only` | Current progress (`0..1`) of the scope icon morph animation. |
| `CurrentShakeX` | `double` | `read-only` | Current horizontal refusal-shake displacement in pixels. |
| `HasActiveAnimationTimer` | `bool` | `read-only` | `true` while a micro-animation frame timer is active; `false` at rest. |
| `IsInviting` | `bool` | `read-only` | `true` while `InviteHandler` is executing. |
| `IsNarrow` | `bool` | `read-only` | `true` when panel width is below `460 px`. |
| `IsScopeMorphActive` | `bool` | `read-only` | `true` while the Lock ↔ Users ↔ Globe icon morph is running. |
| `LastAnnouncement` | `string` | `read-only` | Most recent screen-reader live-region announcement text. |
| `Members` | `IReadOnlyList<ShareMember>` | `read-only` | Current snapshot of collaborators in the People with access list. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, refusal shake, rolling counters, and transitions. |
| `Reduced` | `1` | Reduced motion: brief crossfades without scale, shake, or spatial translation. |
| `Off` | `2` | Disables animations completely so every state change snaps immediately. |

### `ShareAccessLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `"Share “{0}”"` | Dialog heading formatter when `DocumentName` is set. |
| `InviteField` | `string` | `"Add people by email"` | Accessible name of the email chip input. |
| `InvitePlaceholder` | `string` | `"Add people by name or email..."` | Placeholder shown when no chips are queued. |
| `InviteAnotherPlaceholder` | `string` | `"Add another..."` | Placeholder shown when at least one chip is queued. |
| `InviteRole` | `string` | `"Role for new people"` | Accessible name of the invite role picker. |
| `Invite` | `string` | `"Invite"` | Invite submit button text. |
| `People` | `string` | `"People with access"` | Section heading above the collaborator list. |
| `General` | `string` | `"General access"` | Section heading above link visibility controls. |
| `Role` | `Func<ShareRole, string>` | English role names | Display name of each `ShareRole` in pickers, menus, and announcements. |
| `RoleDescription` | `Func<ShareRole, string>` | English descriptions | Short role description rendered inside role popovers. |
| `Owner` | `string` | `"Owner"` | Static label shown on immutable owner rows. |
| `Scope` | `Func<ShareLinkScope, string, string>` | English scope names | Display name of a link scope (receives `OrganizationName`). |
| `ScopeDescription` | `Func<ShareLinkScope, string, string>` | English descriptions | Subtitle explaining who can open the link (receives `OrganizationName`). |
| `ScopePicker` | `string` | `"Who can open the link"` | Accessible name of the link scope picker. |
| `LinkRolePicker` | `string` | `"What people with the link can do"` | Accessible name of the link role picker. |
| `Remove` | `string` | `"Remove access"` | Destructive menu item removing a collaborator. |
| `RoleButton` | `Func<string, string, string>` | `"Role of {0}: {1}"` | Accessible name formatter for a collaborator's role trigger. |
| `You` | `string` | `"(you)"` | Badge rendered beside the current user's name. |
| `Pending` | `string` | `"Invite sent"` | Status pill shown on pending collaborators. |
| `CopyLink` | `string` | `"Copy link"` | Copy link button idle label. |
| `Copied` | `string` | `"Link copied"` | Copy link button confirmation label. |
| `Done` | `string` | `"Done"` | Footer Done button label. |
| `Undo` | `string` | `"Undo"` | Inline removal banner restore button label. |
| `RemovedBanner` | `Func<string, string>` | `"Removed {0}"` | Removal banner text formatter. |
| `ChangesSaved` | `string` | `"Changes save automatically"` | Default footer status message when `OnDone` is `null`. |
| `NotAnEmail` | `Func<string, string>` | `"“{0}” is not an email address"` | Validation message for malformed email addresses. |
| `AlreadyShared` | `Func<string, string>` | `"{0} already has access"` | Validation message when an email already belongs to `Members`. |
| `DuplicateChip` | `Func<string, string>` | `"{0} is already added"` | Validation message when an email is already queued as a chip. |
| `InvitedAnnouncement` | `Func<int, string, string>` | English summary | Live announcement after inviting one or more people. |
| `RoleAnnouncement` | `Func<string, string, string>` | `"{0} is now {1}"` | Live announcement after updating a member's role. |
| `RemovedAnnouncement` | `Func<string, string>` | `"Removed access for {0}"` | Live announcement after removing a member. |
| `RestoredAnnouncement` | `Func<string, string>` | `"Restored access for {0}"` | Live announcement after restoring a member via Undo. |
| `LinkCopiedAnnouncement` | `string` | `"Link copied to clipboard"` | Live announcement after copying `ShareUrl`. |
| `InviteFailed` | `Func<string, string>` | `"Could not send the invite. {0}"` | Inline error and live announcement when `InviteHandler` throws. |

### `ShareContact` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Full contact name matched during directory autocomplete. |
| `Email` | `string` | `—` | Contact email address inserted as a chip when selected. |

### `ShareLinkScope` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Restricted` | `0` | Only collaborators explicitly listed in `Members` can open the link. |
| `Workspace` | `1` | Signed-in members of `OrganizationName` (or workspace) can open the link. |
| `AnyoneWithLink` | `2` | Anyone on the internet with the link can open the resource. |

### `ShareMember` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the collaborator row. |
| `Name` | `string` | `—` | Collaborator display name. |
| `Email` | `string` | `—` | Collaborator email address. |
| `Role` | `ShareRole` | `—` | Assigned permission role. |
| `IsOwner` | `bool` | `false` | Marks the resource owner; owner rows cannot be modified or removed. |
| `Pending` | `bool` | `false` | Displays the `"Invite sent"` pending pill beside the member. |

### `ShareRole` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Viewer` | `0` | Read-only access (`"Can open and read"`). |
| `Commenter` | `1` | Read and comment permissions (`"Can read and leave comments"`). |
| `Editor` | `2` | Edit and share permissions (`"Can edit and share"`). |
| `Admin` | `3` | Full access and settings control (`"Full access and settings"`, member-only). |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop that commonly hosts `ShareAccess`.
- [Popover](/arc/popover): Anchored floating panel for lightweight inline share controls.
- [Tag input](/arc/tag-input): Standalone multi-value chip input control.
- [Select](/arc/select): Option picker used for role and scope selection patterns.
- [Avatar group](/arc/avatar-group): Compact overlapping row showing who has access.
- [Copy button](/arc/copy-button): Standalone copy trigger with clipboard feedback.

## Source

- `src/AwA.Arc.Pro/Overlays/ShareAccess.cs`
- NuGet package: `AwAUI.Arc.Pro`
