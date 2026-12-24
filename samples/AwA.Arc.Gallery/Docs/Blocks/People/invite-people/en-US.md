---
title: "Invite people"
summary: "Invite people by name or email into a workspace, with a role for each, a seat meter against the plan, and avatars that fly from the suggestions into chips and on into a pending list."
---

<Demo name="Invite people" />

## When to use

`InvitePeople` — Invite people by name or email into a workspace, with a role for each, a seat meter against the plan, and avatars that fly from the suggestions into chips and on into a pending list.

- Use when you need invite people by name or email into a workspace, with a role for each, a seat meter against the plan, and avatars that fly from the suggestions into chips and on into a pending list.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.App` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `InvitePeople`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveSeats` | `int` | `9` | Controls the active seats setting. |
| `SeatLimit` | `int` | `15` | Controls the seat limit setting. |
| `Suggestions` | `IReadOnlyList<BlockPerson>` | `3 items` | Collection or structured suggestions data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Team` | `string?` | `—` | Text data supplied by the consuming application. |
| `Initials` | `string?` | `—` | Text data supplied by the consuming application. |
| `Status` | `PresenceStatus` | `—` | Structured data supplied by the consuming application. |

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Online` | `1` |  |
| `Away` | `2` |  |
| `Busy` | `3` |  |
| `Offline` | `4` |  |

## Related

- [Team members](/arc/team-members): The members page of a workspace: invite by typing or pasting addresses that fly into pending invites as the seat count rolls, change roles, search, and remove people with an inline confirm.
- [Roles and permissions](/arc/roles-permissions): A matrix of roles and permissions with group checkboxes that ripple, locked owner access, role copies and a review bar that saves every change at once.
- [Profile page](/arc/profile-page): A person's profile as one page: a cover and avatar, an about column with stats, Activity and Projects tabs, and an edit sheet whose saved fields glow once.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/People/InvitePeople.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
