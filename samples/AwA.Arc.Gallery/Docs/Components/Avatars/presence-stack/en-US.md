---
title: "Presence stack"
summary: "Live collaborative avatar stack with deterministic 2 px identity rings, zero-rebuild gliding name + activity pill, 720 ms newcomer pulse rings, rolling +N overflow chip, and activity-grouped roster popover."
---

<Demo name="Preview" />

## When to use

`PresenceStack` shows who is actively viewing, editing, typing, or idle on a live document, canvas, or incident console right now. Built for 60 fps spring motion with zero per-frame DOM rebuilds (`BuildCount` stays constant during hover glides and spring frames), it gives each collaborator a deterministic 2 px identity ring, animates newcomers in with an expanding pulse ring, glides a single floating name + activity pill across hovered/focused faces without shifting neighbors, and folds overflow into a rolling `+N` roster popover.

- **Collaborative documents, whiteboards, and workflow editors**: render live editors and typers in the document header with `" (you)"` marking (`SelfId`) and click-to-follow support (`OnUserClick`).
- **Live incident consoles and support tickets**: surface who else is inspecting the same ticket right now, distinguishing active editors from `Idle` observers (dimmed to `0.45` opacity).
- **Real-time presentations and review sessions**: summarize active viewers beside a rolling `"N viewing"` counter (`ShowCount` + `CountLabel`) and expandable `"Here now"` roster grouped by `PresenceActivity`.

## When not to use

- **A static team list or owner assignment without live presence**: use [Avatar group](/arc/avatar-group).
- **A single user's profile badge**: use [Avatar](/arc/avatar).
- **Anonymous traffic counts on a geographic or global scale**: use [Live visitors](/arc/live-visitors).
- **Tracking exact cursor coordinates inside an editor canvas**: use [Agent cursor](/arc/agent-cursor) or canvas cursor overlays alongside `PresenceStack`.

## Usage

Install `AwAUI.Arc.Pro` and register Arc theme tokens and Pro controls once during application startup:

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

<PresenceStack MaxVisible="4"
               SelfId="u1"
               Heading="Here now"
               CountLabel="viewing"
               Users="@_collaborators"
               OnUserClick="@FollowCollaborator" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Pro;

var collaborators = new List<PresenceUser>
{
    new("u1", "Mira Holt", "Editing Pricing", PresenceActivity.Editing),
    new("u2", "Tobias Brandt", "Typing in Summary...", PresenceActivity.Typing),
    new("u3", "Chloe Nguyen", "Viewing Roadmap", PresenceActivity.Viewing),
    new("u4", "Daniel Kim", "Idle · 4m ago", PresenceActivity.Idle),
    new("u5", "Samira Patel", "Reviewing Copy", PresenceActivity.Viewing),
};

var stack = new PresenceStack
{
    MaxVisible = 4,
    SelfId = "u1",
    Heading = "Here now",
    Users = collaborators,
    OnUserClick = user => FollowCollaborator(user.Id),
    OnRosterOpenChange = open => LogRosterToggle(open),
};
```

## Examples

### Sizes, ring identities & count formats

`Size` scales avatars cleanly across `ControlSize.Small` (32 px), `ControlSize.Medium` (40 px, default), and `ControlSize.Large` (48 px) in deterministic FNV-1a series rings (or explicit `PresenceUser.RingColor`) that dim when `Activity` is `PresenceActivity.Idle`. Set `CountLabel` (such as `"viewing"`) to customize the rolling collaborator counter pill.

<Demo name="Sizes, ring identities & count formats" />

### Reduced & Off motion

`MotionLevel` (or `ArcThemeManager.MotionLevel`) adapts every animation layer cleanly: **Reduced** settles hover lift, join pulse rings, pill glides, and 3-dot typing waves into brief opacity crossfades, while **Off** snaps every state change immediately with zero active animation timers.

<Demo name="Reduced & Off motion" />

## Anatomy and states

1. **Overlapping avatar stack**: renders up to `MaxVisible` (clamped `1..12`, default `4`) circular avatars in deterministic 2 px identity rings (`IsNewestFirst` reverses display order so newcomers lead at the front).
2. **Join pulse & typing indicator surfaces**: per-avatar `DrawingSurface` layers paint a 720 ms expanding pulse ring on post-mount joins and an animated 3-dot wave when `Activity == PresenceActivity.Typing`.
3. **Gliding name + activity pill**: single floating pill above the stack whose X coordinate, width, lift, and opacity spring smoothly across hovered or keyboard-focused faces (`CurrentLabelX`, `CurrentLabelWidth`) without pushing adjacent avatars.
4. **Rolling `+N` overflow chip & count pill**: collapses remaining users into `+N` and displays the live collaborator count beside the stack when `ShowCount` is `true`.
5. **Expandable roster popover**: triggered by clicking `+N` (or `OpenRoster()` / `ToggleRoster()`), displaying collaborators grouped and sorted by `GroupRosterByActivity` (`Typing → Editing → Viewing → Idle`) under `Heading`, with `OnUserClick` follow actions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc classes onto the root container, and `Rest` forwards unmatched HTML/ARIA attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this component and its theme styling:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`PresenceStack` drives inner-visual hover lift (`-2 px`, `1.03×` scale), z-index elevation, newcomer scale-in + 720 ms join pulse rings, horizontal reorder slides, and the gliding name pill through retained `Element.SetStyleOverrides` and `PresenceStackAnimator` springs at 60 fps (`HasActiveTimers` drops to `false` at rest when no typing animations are active). Honors `ArcThemeManager.MotionLevel` and per-instance `MotionLevel`: **Full** plays spring physics and typing dot waves, **Reduced** uses brief opacity fades without spatial glide, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles & ARIA**: stack container and roster use `region`, `group`, `dialog`, `menuitem`, and `status` roles paired with `aria-label` (`Label`), `aria-expanded`, `aria-haspopup`, `aria-hidden`, and `aria-atomic`.
- **Polite join/leave announcements**: when `AnnouncesChanges` is `true`, post-mount collaborator joins and leaves announce via a polite `aria-live` region (`LastAnnouncement` / `AnnouncementHistory`).
- **Explicit idle labeling**: `IdleText` (default `"Idle"`) ensures away state is communicated in accessible labels and roster badges, not by opacity dimming alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowRight` / `ArrowDown` | Moves focus forward across visible avatars and the `+N` chip (or to the next collaborator row inside the open roster popover). |
| `ArrowLeft` / `ArrowUp` | Moves focus backward across visible avatars and the `+N` chip (or to the previous collaborator row inside the roster). |
| `Home` / `End` | Jumps focus to the first or last item in the stack or open roster popover. |
| `Enter` / `Space` | Opens or closes the roster popover from the `+N` chip, or activates `OnUserClick` on a focused roster row. |
| `Escape` | Closes the open roster popover and returns keyboard focus to the trigger. |

## Responsive and performance notes

- **Zero-rebuild hover & springs**: hovering across faces updates retained element style overrides and the isolated `PresencePillChannel`, keeping `BuildCount` unchanged during pointer movement and 60 fps spring frames.
- **Zero idle timers**: when springs settle and no collaborator is in `PresenceActivity.Typing`, `PresenceStack` cancels its frame timer completely (`HasActiveTimers == false`).

## API reference

Public properties and callbacks on `PresenceStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnnouncesChanges` | `bool` | `true` | Enables polite `aria-live` announcements for post-mount joins and leaves. |
| `CountLabel` | `string?` | `null` | Optional suffix after the rolling count (e.g. `"viewing"`); `null` uses default phrasing. |
| `GroupRosterByActivity` | `bool` | `true` | Groups and sorts roster rows by live activity (`Typing` → `Editing` → `Viewing` → `Idle`). |
| `Heading` | `string` | `"Here now"` | Header title inside the expandable roster popover. |
| `IdleText` | `string` | `"Idle"` | Label used for idle collaborators in badges, tooltips, and accessible descriptions. |
| `IsNewestFirst` | `bool` | `false` | When `true`, displays the most recent collaborator first and on top. |
| `Label` | `string` | `"Viewing now"` | Accessible landmark label for the stack. |
| `MaxVisible` | `int` | `4` | Maximum visible faces before folding the rest into the rolling `+N` chip (clamped `1..12`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (`Full`, `Reduced`, `Off`); `null` inherits theme motion. |
| `SelfId` | `string?` | `null` | Collaborator `Id` marked with `" (you)"` in the gliding pill, roster, and accessible labels. |
| `ShowCount` | `bool` | `true` | Displays the rolling collaborator count pill beside the avatar stack. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Avatar diameter preset: `Small` (32 px), `Medium` (40 px), or `Large` (48 px). |
| `Users` | `IReadOnlyList<PresenceUser>` | `[]` | Online collaborators with `Activity`, `ActivityDetail`, optional `AvatarSrc`, and `RingColor`. |
| `OnHoverChange` | `Action<PresenceUser?>?` | `null` | Invoked when the hovered/focused avatar changes (`null` when hover leaves). |
| `OnReady` | `Action<PresenceStack>?` | `null` | Optional callback invoked once mounted with this component instance. |
| `OnRosterOpenChange` | `Action<bool>?` | `null` | Invoked when the expandable roster popover opens or closes. |
| `OnUserClick` | `Action<PresenceUser>?` | `null` | Invoked when a collaborator row in the roster popover is clicked (e.g. follow cursor). |
| `Class` | `string?` | `null` | Additional Tailwind/CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `[]` | Read-only history of polite `aria-live` join/leave announcements. |
| `BuildCount` | `int` | `0` | Read-only number of `Build()` invocations (remains stable during hover glides and spring frames). |
| `CurrentLabelLiftY` | `double` | `0` | Read-only current vertical rise offset of the gliding name pill in pixels. |
| `CurrentLabelOpacity` | `double` | `0` | Read-only current opacity (`0..1`) of the gliding name pill. |
| `CurrentLabelWidth` | `double` | `0` | Read-only current animated width of the gliding name pill in pixels. |
| `CurrentLabelX` | `double` | `0` | Read-only current horizontal center X of the gliding name pill in stack coordinates. |
| `HasActiveTimers` | `bool` | `false` | Read-only flag indicating whether an animation frame timer is currently active. |
| `HasTypingAnimation` | `bool` | `false` | Read-only flag indicating whether the 3-dot typing indicator wave is running. |
| `HoveredIndex` | `int` | `-1` | Read-only index of the currently hovered or focused visible avatar (`-1` when none). |
| `HoveredUser` | `PresenceUser?` | `null` | Read-only currently hovered or focused `PresenceUser`, or `null`. |
| `IsAnimating` | `bool` | `false` | Read-only flag indicating whether any spring, fade, pulse, or typing motion is active. |
| `IsRosterOpen` | `bool` | `false` | Read-only flag indicating whether the expandable roster popover is currently open. |
| `LastAnnouncement` | `string` | `""` | Read-only most recent `aria-live` announcement text. |
| `LastHoveredUser` | `PresenceUser?` | `null` | Read-only last user shown in the gliding pill (preserved during fade-out). |
| `OrderedUsers` | `IReadOnlyList<PresenceUser>` | `[]` | Read-only deduplicated collaborators in display order. |
| `OverflowCount` | `int` | `0` | Read-only count of collaborators folded into the `+N` chip. |
| `TargetLabelWidth` | `double` | `0` | Read-only settled target width of the gliding name pill. |
| `TargetLabelX` | `double` | `0` | Read-only settled target horizontal center X of the gliding name pill. |
| `ViewerCount` | `int` | `0` | Read-only total deduplicated collaborator count. |
| `VisibleCount` | `int` | `0` | Read-only count of visible avatar slots currently rendered. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, pulse rings, gliding pill, and 3-dot typing waves. |
| `Reduced` | `1` | Replaces spatial glides and pulses with brief opacity crossfades. |
| `Off` | `2` | Disables all animations and snaps state updates immediately with zero timers. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 32 px avatar slots for dense headers and toolbars. |
| `Medium` | `1` | Standard 40 px avatar slots (default). |
| `Large` | `2` | Prominent 48 px avatar slots for feature headers. |

### `PresenceActivity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Editing` | `0` | Collaborator is actively modifying content. |
| `Viewing` | `1` | Collaborator is actively viewing the page or document. |
| `Typing` | `2` | Collaborator is actively typing; displays the animated 3-dot wave indicator. |
| `Idle` | `3` | Collaborator is connected but inactive; dims avatar and applies `IdleText`. |

### `PresenceUser` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique collaborator identifier used for deduplication, diffs, and `SelfId` matching. |
| `Name` | `string` | `—` | Display name used for initials fallback, gliding pill, roster, and `aria-label`. |
| `ActivityDetail` | `string?` | `null` | Optional context string (for example `"Editing Pricing"` or `"Idle · 4m ago"`). |
| `Activity` | `PresenceActivity` | `PresenceActivity.Viewing` | Current live activity state (`Editing`, `Viewing`, `Typing`, `Idle`). |
| `AvatarSrc` | `string?` | `null` | Optional avatar image URI/path; initials stand in when `null` or empty. |
| `RingColor` | `Color?` | `null` | Optional explicit ring color; `null` assigns a deterministic FNV-1a series color. |

## Related

- [Avatar group](/arc/avatar-group): Static overlapping avatar stack for fixed teams and assignees without live presence popovers.
- [Avatar](/arc/avatar): Circular identity marker for a single person or agent.
- [Live visitors](/arc/live-visitors): Aggregate anonymous visitor counter and geographic presence visualization.
- [Status dot](/arc/status-dot): Compact morphing status indicator with synchronized halo pulse.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.

## Source

- `src/AwA.Arc.Pro/Avatars/PresenceStack.cs`
- NuGet package: `AwAUI.Arc.Pro`
