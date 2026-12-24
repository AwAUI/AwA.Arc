---
title: "Hover card profile"
summary: "Structured user or workspace profile card with avatar, presence status, role badge, bio, metrics, and follow toggle."
---

<Demo name="Team directory profile cards" />

## When to use

`HoverCardProfile` provides a consistent, structured layout for displaying a person or workspace identity inside a [Hover card](/arc/hover-card) or directly in a team directory grid. It combines a large `Avatar` with presence status, name, optional role pill, handle, bio, metadata line, tabular footer metrics, and an optional controlled or uncontrolled follow/action toggle button.

- **Inline mention previews**: drop `HoverCardProfile` inside `HoverCardContent` so every `@handle` across comments, commits, and task logs presents uniform identity details.
- **Team directory and contributor cards**: render standalone `HoverCardProfile` instances inside cards or grids with live `Follow` / `Following` toggles.
- **Reviewer and assignee summaries**: pair concise bio copy with key metrics (such as open reviews, commits, or projects) and local timezone metadata.

## When not to use

- **Account switcher or signed-in user actions**: use [User menu](/arc/user-menu) when the surface must expose profile settings, workspace switching, or sign-out items.
- **Full-page member profiles**: use [Profile page](/arc/profile-page) for multi-tab bios, activity feeds, and editable account details.
- **Dense collaborator stacks with minimal footprint**: use [Avatar group](/arc/avatar-group) or [Presence stack](/arc/presence-stack) when space only allows overlapping avatars.
- **One-line hover labels**: use [Tooltip](/arc/tooltip) when only a name or shortcut hint is needed.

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

<HoverCardProfile Name="Ada Lovelace"
                  Handle="@@ada"
                  RoleBadge="Maintainer"
                  Presence="@PresenceStatus.Online"
                  Bio="Designing deterministic spring motion and OKLCH systems."
                  Meta="Zurich · Joined 2024"
                  ActionLabel="Follow"
                  Stats="@_stats" />

@code {
    IReadOnlyList<HoverCardProfileStat> _stats =>
    [
        new("Repos", "42"),
        new("Followers", "3.8k"),
    ];
}
```

### C# usage

```csharp
using AwA.Arc;

var profile = new HoverCardProfile
{
    Name = "Ada Lovelace",
    Handle = "@ada",
    RoleBadge = "Maintainer",
    Presence = PresenceStatus.Online,
    Bio = "Designing deterministic spring motion and OKLCH systems.",
    Meta = "Zurich · Joined 2024",
    ActionLabel = "Follow",
    ActiveActionLabel = "Following",
    Stats = [new("Repos", "42"), new("Followers", "3.8k")],
    FollowingChanged = following => SaveFollowState(following),
};
```

## Examples

### Triggered inside HoverCard

Hover or focus an inline mention to reveal `HoverCardProfile` inside a floating `HoverCard` surface.

<Demo name="Triggered inside HoverCard" />

## Anatomy and states

1. **Top row**: large `Avatar` (`ControlSize.Large`) displaying `Name`, optional `Initials` override, and `Presence` indicator on the left, paired with the optional action toggle button on the right when `ActionLabel` is non-empty.
2. **Identity block**: truncated `Name` (`text-sm font-semibold`), optional `RoleBadge` pill (`bg-accent-subtle text-accent`), and optional `Handle` line (`text-xs text-muted`).
3. **Bio** (`Bio`): optional relaxed-leading summary paragraph (`text-xs text-secondary`).
4. **Metadata** (`Meta`): optional footer row featuring a calendar glyph and muted metadata text (e.g., location or join date).
5. **Stats footer** (`Stats`): optional top-bordered flex-wrap row (`border-border-subtle`) rendering `HoverCardProfileStat` pairs with `tabular-nums` values.

### Controlled vs. uncontrolled action toggle

- Provide `Following` (`bool?`) with `FollowingChanged` for externally synchronized toggle state, or omit `Following` and set `DefaultFollowing` for local state management.
- `OnAction` fires whenever the button is clicked, regardless of controlled or uncontrolled mode.
- The root element reflects toggle state via `data-following="true|false"` and the action button sets `aria-pressed`.

### Best practices

- **Keep `Stats` to two or three metrics**: prevents vertical bloat when embedded inside a `HoverCardContent` (`w-72`).
- **Keep `Name` concise and place `@handle` in `Handle`**: long names truncate with an ellipsis (`truncate`) so the `RoleBadge` stays visible beside them.
- **Remember hover cards are non-interactive on pointer leave**: when using an interactive `ActionLabel` button inside a `HoverCard`, note that moving the pointer into the card keeps it open, while keyboard users primarily use `HoverCardProfile` standalone or inside a [Popover](/arc/popover).

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The optional follow/action button applies `arc-press-96` tactile press scaling and color transitions (`transition-colors`) between the accent unfilled state (`bg-accent`) and active bordered surface state (`bg-surface border-border`).

## Accessibility and keyboard

- The action button exposes `type="button"`, `aria-pressed="true|false"`, and `focus-visible:ring-2 focus-visible:ring-focus-ring` focus indicators.
- Decorative glyphs (such as the calendar icon beside `Meta`) use `pointer-events-none`.
- When used standalone in a directory grid, keyboard users reach the action button directly via `Tab` and toggle it with `Enter` or `Space`.

## API reference

Public properties and callbacks on `HoverCardProfile`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | Optional primary action button label (e.g. `"Follow"`). |
| `ActiveActionLabel` | `string` | `"Following"` | Label shown when `Following` is `true`. |
| `Bio` | `string?` | `null` | Optional biographical summary. |
| `DefaultFollowing` | `bool` | `false` | Initial uncontrolled toggle state. |
| `Following` | `bool?` | `null` | Controlled toggle state for the action button. |
| `Handle` | `string?` | `null` | Optional handle or email (e.g. `"@ada"`). |
| `Initials` | `string?` | `null` | Optional initials override for the avatar. |
| `Meta` | `string?` | `null` | Optional metadata footer line (e.g. location or join date). |
| `Name` | `string` | `""` | Display name of the person or entity. |
| `Presence` | `PresenceStatus` | `PresenceStatus.None` | Presence status badge rendered on the avatar (`None`, `Online`, `Away`, `Busy`, `Offline`). |
| `RoleBadge` | `string?` | `null` | Optional role or verification pill badge. |
| `Stats` | `IReadOnlyList<HoverCardProfileStat>?` | `null` | Footer metric label/value pairs. |
| `FollowingChanged` | `Action<bool>?` | `null` | Invoked when the action/follow button toggles. |
| `OnAction` | `Action?` | `null` | Invoked whenever the action button is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the profile container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `HoverCardProfileStat` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Metric label displayed beside the formatted value (e.g. `"Repos"`). |
| `Value` | `string` | `—` | Formatted numeric or short text value displayed in `tabular-nums` (e.g. `"42"`). |

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Hides the presence status indicator dot on the avatar. |
| `Online` | `1` | Displays an active online presence indicator. |
| `Away` | `2` | Displays an idle/away presence indicator. |
| `Busy` | `3` | Displays a busy/do-not-disturb presence indicator. |
| `Offline` | `4` | Displays an offline/inactive presence indicator. |

## Related

- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Avatar](/arc/avatar): Circular user portrait with initials fallback and presence status badge.
- [Avatar group](/arc/avatar-group): Compact overlapping stack of team member avatars.
- [Popover](/arc/popover): Anchored floating panel for click-triggered interactive profile actions.
- [Profile page](/arc/profile-page): Full-screen user profile layout with tabs and detailed activity.

## Source

- `src/AwA.Arc.Primitives/Overlays/HoverCardProfile.cs`
- NuGet package: `AwAUI.Arc`
