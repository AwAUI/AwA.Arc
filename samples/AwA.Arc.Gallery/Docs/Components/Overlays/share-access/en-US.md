---
title: "Share access"
summary: "Collaborative sharing panel with email invites, per-member role cycling, link scope control and Copy link."
---

<Demo name="Preview" />

## When to use

`ShareAccess` — Collaborative sharing panel with email invites, per-member role cycling, link scope control and Copy link.

- Use when you need collaborative sharing panel with email invites, per-member role cycling, link scope control and Copy link.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Pro` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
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
             DefaultMembers="@_members"
             Directory="@_directory" />
```

## Examples

### Narrow dialog & localization

Below 460 px the panel automatically switches to 16 px padding and stacks the invite role picker and Invite button beneath the address field. Supply ShareAccessLabels to translate every visible word and screen-reader announcement.

<Demo name="Narrow dialog & localization" />

### Reduced & Off motion

Under Reduced motion, the rolling count, row highlight, scope icon morph, and copy check degrade to brief crossfades with zero shake or spatial slide. Under Off motion every state change snaps immediately with zero animation timers.

<Demo name="Reduced & Off motion" />

## Anatomy and states

Place ShareAccess inside a Dialog, Popover, or settings card to manage per-person permissions alongside link-sharing policy. Provide Directory contacts for instant prefix/substring autocomplete, wire InviteHandler for server-validated invites with automatic error recovery, and rely on built-in Undo restoration to protect against accidental removals.

`ShareAccess` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc Pro share access dialog/panel rebuilt with 1:1 fidelity against official `AwA.Arc.ShareAccess` and zero-rebuild micro-animations: Validated multi-email chip input (comma/Enter/Space/Tab commit, multi-email paste, Backspace removal, inline error with stiff-spring shake, duplicate detection).
- Per-member floating role popover (Viewer / Commenter / Editor / Admin + destructive Remove access) with morphing labels and check marks.
- General access section with retained DrawingSurface Lock ↔ Users ↔ Globe icon morph, scope selector popover, conditional link-role dropdown, and fixed-width Copy link button with zero layout shift.
- Light/Dark theme tokens, responsive narrow layout (< 460 px), and Full / Reduced / Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Ranked prefix/substring directory autocomplete popover with ArrowUp/ArrowDown/Enter/Tab/Escape keyboard navigation.
- **Semantic roles**: `alert`, `listbox`, `menuitem`, `menuitemradio`, `option`, `status`.
- **ARIA attributes**: `aria-autocomplete`, `aria-checked`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-live`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: General access section with retained DrawingSurface Lock ↔ Users ↔ Globe icon morph, scope selector popover, conditional link-role dropdown, and fixed-width Copy link button with zero layout shift.
- **Responsive**: Light/Dark theme tokens, responsive narrow layout (< 460 px), and Full / Reduced / Off motion compliance.

## API reference

Public properties and callbacks on `ShareAccess`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentUserEmail` | `string?` | `null` | Optional email of the current user (case-insensitive fallback for the `(you)` badge). |
| `DefaultInviteRole` | `ShareRole` | `ShareRole.Editor` | Initial role selected for new invitations (defaults to Editor). |
| `DefaultLinkRole` | `ShareRole` | `ShareRole.Viewer` | Initial link permission role when scope is not Restricted (defaults to Viewer). |
| `DefaultScope` | `ShareLinkScope` | `ShareLinkScope.Restricted` | Initial general access link scope. |
| `Description` | `string?` | `null` | Optional subtitle displayed beneath the panel heading. |
| `DocumentName` | `string?` | `null` | Optional document name formatted via Title (AwA.Arc parity). |
| `Labels` | `ShareAccessLabels` | `English defaults` | Localizes every label, validation message, and ARIA live announcement. |
| `MotionLevel` | `ArcMotionLevel?` | `null (theme)` | Optional per-instance Full / Reduced / Off motion policy override. |
| `OrganizationName` | `string` | `""` | Organization/workspace name shown in the Workspace general access scope. |
| `SelfId` | `string?` | `null` | Member Id of the current user; their row displays the `(you)` badge. |
| `ShareUrl` | `string` | `"https://uiarc.dev/files/q3-launch-plan"` | Document URL copied by the Copy link button; null or empty disables Copy link. |
| `Title` | `string` | `"Share “Q3 launch plan”"` | Explicit panel heading. When left at default and DocumentName is set, Labels formats the title. |
| `UndoTimeoutMs` | `int` | `6000` | Auto-dismiss timeout for the inline Undo removal banner in ms (0 disables auto-dismiss). |
| `DefaultMembers` | `IReadOnlyList<ShareMember>?` | `null` | Initial collaborators shown in the People with access list. |
| `Directory` | `IReadOnlyList<ShareContact>?` | `null` | Workspace directory contacts suggested in the ranked autocomplete popover while typing. |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | Optional clipboard copy override (primarily for headless tests and custom platforms). |
| `InviteHandler` | `Func<IReadOnlyList<string>, ShareRole, CancellationToken, Task>?` | `null` | Optional async invitation hook; spins the Invite button and keeps chips intact on error. |
| `OnCopyLink` | `Action<string>?` | `null` | Raised after the share link is copied. |
| `OnDone` | `Action?` | `null` | Raised when the Done button is clicked. |
| `OnInvite` | `Action<ShareMember>?` | `null` | Raised for each newly invited collaborator. |
| `OnPeopleInvited` | `Action<IReadOnlyList<ShareMember>, ShareRole>?` | `null` | Raised once per invite batch with all added members and their assigned role. |
| `OnReady` | `Action<ShareAccess>?` | `null` | Optional callback invoked once mounted with this component instance. |
| `OnRemoveMember` | `Action<ShareMember>?` | `null` | Raised after a collaborator's access is removed. |
| `OnRoleChange` | `Action<ShareMember, ShareRole>?` | `null` | Raised after a collaborator's role is updated. |
| `OnScopeChange` | `Action<ShareLinkScope, ShareRole>?` | `null` | Raised after general access link scope or link role changes. |
| `OnUndoRemove` | `Action<ShareMember, int>?` | `null` | Raised after a removed collaborator is restored via the inline Undo bar. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root panel. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `Chips` | `IReadOnlyList<string>` | `not extracted` | Read-only chips state exposed by the component. |
| `CurrentInviteRole` | `ShareRole` | `not extracted` | Read-only current invite role state exposed by the component. |
| `CurrentLinkRole` | `ShareRole` | `not extracted` | Read-only current link role state exposed by the component. |
| `CurrentScope` | `ShareLinkScope` | `not extracted` | Read-only current scope state exposed by the component. |
| `CurrentScopeMorphProgress` | `double` | `not extracted` | Read-only current scope morph progress state exposed by the component. |
| `CurrentShakeX` | `double` | `not extracted` | Read-only current shake x state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `IsInviting` | `bool` | `not extracted` | Read-only is inviting state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | Read-only is narrow state exposed by the component. |
| `IsScopeMorphActive` | `bool` | `not extracted` | Read-only is scope morph active state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `Members` | `IReadOnlyList<ShareMember>` | `not extracted` | Read-only members state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ShareAccessLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `—` | The dialog's heading when DocumentName is used: e.g. "Share “Trail notes”". |
| `InviteField` | `string` | `—` | Accessible name of the email address input. |
| `InvitePlaceholder` | `string` | `—` | Placeholder of the email address input when empty. |
| `InviteAnotherPlaceholder` | `string` | `—` | Placeholder of the email address input when at least one chip is present. |
| `InviteRole` | `string` | `—` | Accessible name of the role picker beside the address field. |
| `Invite` | `string` | `—` | The invite submit button text. |
| `People` | `string` | `—` | The heading over the list of people. |
| `General` | `string` | `—` | The heading over the link settings. |
| `Role` | `Func<ShareRole, string>` | `—` | Display name of a role in pickers, menus, and announcements. |
| `RoleDescription` | `Func<ShareRole, string>` | `—` | Short description of a role displayed inside role popovers. |
| `Owner` | `string` | `—` | Plain label shown for the document owner. |
| `Scope` | `Func<ShareLinkScope, string, string>` | `—` | The name of a link scope; the organization name is passed in. |
| `ScopeDescription` | `Func<ShareLinkScope, string, string>` | `—` | The description under the link scope; the organization name is passed in. |
| `ScopePicker` | `string` | `—` | Accessible name of the link scope picker. |
| `LinkRolePicker` | `string` | `—` | Accessible name of the link role picker. |
| `Remove` | `string` | `—` | The menu entry that removes a member's access. |
| `RoleButton` | `Func<string, string, string>` | `—` | Accessible name of a person's role button. |
| `You` | `string` | `—` | Badge shown beside the current user's name. |
| `Pending` | `string` | `—` | Pill shown for a pending invitation. |
| `CopyLink` | `string` | `—` | Copy link button idle label. |

### `ShareContact` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |

### `ShareLinkScope` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Restricted` | `0` |  |
| `Workspace` | `1` |  |
| `AnyoneWithLink` | `2` |  |

### `ShareMember` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Role` | `ShareRole` | `—` | Display name of a role in pickers, menus, and announcements. |
| `IsOwner` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Pending` | `bool` | `—` | Pill shown for a pending invitation. |

### `ShareRole` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Viewer` | `0` |  |
| `Commenter` | `1` |  |
| `Editor` | `2` |  |
| `Admin` | `3` |  |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source

- `src/AwA.Arc.Pro/Overlays/ShareAccess.cs`
- NuGet package: `AwAUI.Arc.Pro`
