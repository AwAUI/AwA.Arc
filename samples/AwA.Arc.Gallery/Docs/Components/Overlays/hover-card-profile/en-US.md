---
title: "Hover card profile"
summary: "Rich user profile card with avatar, role badge, bio, stats and follow toggle."
---

<Demo name="Team directory profile cards" />

## When to use

`HoverCardProfile` — Rich user profile card with avatar, role badge, bio, stats and follow toggle.

- Use when you need rich user profile card with avatar, role badge, bio, stats and follow toggle.
- **Focused tasks and confirmations**: interrupt the flow only when an action needs explicit input, review, or destructive sign-off.
- **Anchored contextual detail**: display rich previews, forms, or tooltips beside a trigger without navigating away.
- **Multi-column drawers and sheets**: slide secondary editors or mobile-style filters smoothly over the workspace.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Triggered inside HoverCard

Hover or click an inline mention to reveal HoverCardProfile inside a floating HoverCard surface.

<Demo name="Triggered inside HoverCard" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Structured rich user or workspace profile card built for HoverCardContent (or standalone use) featuring avatar, verified/role badge, bio, stats, and follow/action toggle.

## API reference

Public properties and callbacks on `HoverCardProfile`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | Optional primary action button label (e.g. "Follow"). |
| `ActiveActionLabel` | `string` | `"Following"` | Label shown when Following is true (default "Following"). |
| `Bio` | `string?` | `null` | Optional biographical summary. |
| `DefaultFollowing` | `bool` | `false` | Initial uncontrolled toggle state. |
| `Following` | `bool?` | `null` | Controlled toggle state for the action button. |
| `Handle` | `string?` | `null` | Optional handle or email (e.g. "@ada"). |
| `Initials` | `string?` | `null` | Optional initials override for the avatar. |
| `Meta` | `string?` | `null` | Optional metadata footer line (e.g. location or join date). |
| `Name` | `string` | `""` | Display name of the person or entity. |
| `Presence` | `PresenceStatus` | `None` | Online, Away, Busy, Offline, or None. |
| `RoleBadge` | `string?` | `null` | Optional role or status pill badge. |
| `Stats` | `IReadOnlyList<HoverCardProfileStat>?` | `null` | Footer metric label/value pairs. |
| `FollowingChanged` | `Action<bool>?` | `null` | Invoked when the action/follow button toggles. |
| `OnAction` | `Action?` | `null` | Invoked whenever the action button is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the profile container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `HoverCardProfileStat` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `string` | `—` | Primary value carried by the model. |

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Online` | `1` |  |
| `Away` | `2` |  |
| `Busy` | `3` |  |
| `Offline` | `4` |  |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](/arc/bottom-sheet): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source

- `src/AwA.Arc.Primitives/Overlays/HoverCardProfile.cs`
- NuGet package: `AwAUI.Arc`
