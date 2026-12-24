---
title: "Roles and permissions"
summary: "Workspace role-by-permission matrix with locked Owner grants, grouped capability rows, role duplication, and a staged review bar to discard or save pending edits."
---

<Demo name="Roles and permissions" />

## When to use

`RolesPermissions` renders an interactive role-based access control (RBAC) matrix for workspace settings: permissions organized into logical groups (`Workspace`, `Members`, `Billing`) down the rows, roles (`Owner`, `Admin`, `Editor`, `Viewer`, plus any duplicated custom roles) across the columns, and a `Checkbox` at every intersection. Editing cells stages changes and surfaces a bottom review bar with `"Discard"` and `"Save matrix"` actions instead of mutating saved state silently.

- **Workspace RBAC administration**: give admins a clear grid comparing what `Owner`, `Admin`, `Editor`, and `Viewer` can do across workspace, membership, and billing capabilities.
- **Guarded owner access**: the `Owner` column displays a lock glyph and disables every checkbox (`Disabled = true`) so critical administrative permissions cannot be accidentally revoked.
- **Cloning roles as starting points**: clicking `"Duplicate Editor"` copies the `Editor` grant set into a new `"Custom N"` column, adds a pending change against the saved baseline, and announces the new role.

## When not to use

- **Assigning people to roles**: use [Team members](/arc/team-members) or [Invite people](/arc/invite-people) to pick which role a member or invitee holds.
- **Independent preference toggles**: use [Settings page](/arc/settings-page) for flat switch rows that do not share a cross-role matrix.
- **Personal account security**: use [Security settings](/arc/security-settings) for passwords, two-factor setup, and active sessions.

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

<RolesPermissions Class="max-w-4xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var matrix = new RolesPermissions
{
    Class = "max-w-4xl mx-auto",
};
matrix.Rest = new()
{
    ["aria-label"] = "Workspace roles and permissions matrix",
};
```

### Anatomy

- **Header bar**: shield icon, `"Roles & permissions"` title, subtitle noting locked Owner permissions, and the `"Duplicate Editor"` secondary `Button`.
- **Column header row**: `"Permission"` label column (`min-w-[200px]`) followed by fixed-width (`w-24`) role headers. Locked roles display `ArcIcons.Lock`.
- **Grouped permission rows**: grouped under `Workspace`, `Members`, and `Billing` section dividers. Each row contains a permission label and one centered `Checkbox` per role (`Key = "m-{roleId}-{permId}"`).
- **Horizontally scrollable table container**: wrapped in `overflow-x-auto` so adding multiple `"Custom N"` role columns stays usable in narrower panes.
- **Review and status bar**: appears at the bottom whenever the current matrix differs from the last saved baseline (`CountChanges > 0`), showing `"{dirty} unsaved permission change(s)"`, `"Discard"` (which reverts to the last saved baseline rather than factory defaults), and `"Save matrix"` (which commits the current matrix as the new baseline). Toggling a permission back to its saved state automatically clears that pending change and hides the bar when zero differences remain. After saving or discarding, a green confirmation line shows until the next edit.

### Composition and shell properties

`RolesPermissions` uses the shared `arc-block-card` shell. Use `Class` to adjust max width or margin, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes to the root container.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Checkboxes and card surface**: each `Checkbox` animates checkmarks and focus rings using Arc's standard curve, while `.arc-block-card` transitions border and shadow over 160 ms.
- **Reduced and off modes**: respects `ArcThemeManager.MotionLevel` (`ArcMotionLevel.Reduced` collapses card transitions to 120 ms opacity fades; `ArcMotionLevel.Off` snaps all visual updates immediately).

## Accessibility and keyboard

- **Keyboard navigation**: `Tab` moves from `"Duplicate Editor"` through each enabled `Checkbox` in row-major order, then to `"Discard"` and `"Save matrix"` when unsaved changes exist. Pressing `Space` toggles the focused `Checkbox`. Every permission cell carries an explicit `aria-label` (`"{role.Name}: {perm.Label}"`) so screen readers announce both the role column and permission row.
- **Locked Owner state**: `Owner` checkboxes are marked `Disabled = true`, preventing accidental toggles while remaining clearly distinguished with a lock icon.
- **Live announcements**: duplicating a role, discarding changes, and saving the matrix update `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`).

## API reference

Public properties on `RolesPermissions`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Team members](/arc/team-members): Assign roles to existing members, filter by role, and revoke pending invites.
- [Invite people](/arc/invite-people): Select a role when sending new workspace invitations.
- [Profile page](/arc/profile-page): View an individual member's bio, activity timeline, and projects.
- [Checkbox](/arc/checkbox): Underlying toggle primitive used for every permission cell.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/People/RolesPermissions.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
