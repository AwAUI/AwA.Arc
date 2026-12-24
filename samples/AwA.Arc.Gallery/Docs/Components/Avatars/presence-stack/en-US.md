---
title: "Presence stack"
summary: "Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover."
---

<Demo name="Preview" />

## When to use

`PresenceStack` — Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

- Use when you need live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.
- **Identity and presence**: represent people, teams, and agents consistently with deterministic initials, photos, and live status dots.
- **Compact metadata tags**: highlight workflow states, plans, or counts inside rows and cards without heavy chrome.
- **Keyboard discoverability**: show platform-aware shortcut hints cleanly inside command bars and toolbars.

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

<PresenceStack MaxVisible="4"
               SelfId="u1"
               Heading="Here now"
               Users="@_collaborators" />
```

## Examples

### Sizes, ring identities & count formats

Small (32 px), Medium (40 px), and Large (48 px) circular avatars in deterministic FNV-1a series rings (or custom cursor colors) that dim to 0.45 opacity when idle. Use CountLabel for AwA.Arc-style rolling "N viewing" counters.

<Demo name="Sizes, ring identities & count formats" />

### Reduced & Off motion

Under Reduced motion, hover lift, join pulse rings, spatial pill glide, and typing dot waves settle quietly into brief opacity crossfades. Under Off motion every state change snaps immediately with zero animation timers.

<Demo name="Reduced & Off motion" />

## Anatomy and states

`PresenceStack` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained SetStyleOverrides.
- Single gliding name + activity pill floating above the stack, spring-interpolating X position and width seamlessly across avatars while preserving the last text during smooth fade-out.
- Newcomer scale-in spring + 720 ms expanding join pulse ring, horizontal reorder slide, and polite `aria-live` join/leave announcements.
- Full keyboard navigation (ArrowLeft/Right/Up/Down, Home, End, Escape), Light/Dark theme tokens, Reduced/Off motion compliance, zero per-frame DOM rebuilds, and zero idle timers at rest.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained SetStyleOverrides.
- Newcomer scale-in spring + 720 ms expanding join pulse ring, horizontal reorder slide, and polite `aria-live` join/leave announcements.
- Full keyboard navigation (ArrowLeft/Right/Up/Down, Home, End, Escape), Light/Dark theme tokens, Reduced/Off motion compliance, zero per-frame DOM rebuilds, and zero idle timers at rest.
- **Semantic roles**: `dialog`, `group`, `menuitem`, `region`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.
- **Responsive**: Arc Pro live presence stack rebuilt with 1:1 fidelity against official `AwA.Arc.PresenceStack` and extreme zero-rebuild performance: Tight overlapping circular avatars (Small 32 px / Medium 40 px / Large 48 px) in deterministic 2 px identity rings that NEVER push neighbours on hover.
- **Responsive**: Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained SetStyleOverrides.
- **Performance**: Arc Pro live presence stack rebuilt with 1:1 fidelity against official `AwA.Arc.PresenceStack` and extreme zero-rebuild performance: Tight overlapping circular avatars (Small 32 px / Medium 40 px / Large 48 px) in deterministic 2 px identity rings that NEVER push neighbours on hover.

## API reference

Public properties and callbacks on `PresenceStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnnouncesChanges` | `bool` | `true` | Polite aria-live announcements for post-mount joins and leaves. |
| `CountLabel` | `string?` | `null` | Optional suffix after the rolling count (e.g. "viewing"); null uses default Arc Pro copy. |
| `GroupRosterByActivity` | `bool` | `true` | Groups and sorts roster rows by live activity (Typing → Editing → Viewing → Idle). |
| `Heading` | `string` | `"Here now"` | Header title inside the expandable roster popover. |
| `IdleText` | `string` | `"Idle"` | Word used for idle collaborators in badges, tooltips, and accessible descriptions (default `"Idle"`). |
| `IsNewestFirst` | `bool` | `false` | When true, displays the most recent collaborator first and on top (AwA.Arc parity). |
| `Label` | `string` | `"Viewing now"` | Accessible landmark label for the stack (default `"Viewing now"`). |
| `MaxVisible` | `int` | `4` | Maximum visible faces before folding the rest into the rolling +N overflow chip (clamped 1..12). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (Full, Reduced, Off); null inherits theme motion. |
| `SelfId` | `string?` | `null` | Collaborator Id marked with " (you)" in the gliding pill, roster, and accessible labels. |
| `ShowCount` | `bool` | `true` | Displays the rolling collaborator count pill beside the avatar stack. |
| `Size` | `ControlSize` | `Medium` | Avatar diameter preset: Small (32 px), Medium (40 px), or Large (48 px). |
| `Users` | `IReadOnlyList<PresenceUser>` | `[]` | Online collaborators with activity state (Editing, Viewing, Typing, Idle), detail, optional AvatarSrc, and RingColor. |
| `OnHoverChange` | `Action<PresenceUser>?` | `null` | Invoked when the hovered/focused avatar changes (null when hover leaves). |
| `OnReady` | `Action<PresenceStack>?` | `null` | Optional callback invoked once mounted with this component instance. |
| `OnRosterOpenChange` | `Action<bool>?` | `null` | Invoked when the expandable roster popover opens or closes. |
| `OnUserClick` | `Action<PresenceUser>?` | `null` | Invoked when a collaborator row in the roster popover is clicked (e.g. follow cursor). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | Read-only announcement history state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentLabelLiftY` | `double` | `not extracted` | Read-only current label lift y state exposed by the component. |
| `CurrentLabelOpacity` | `double` | `not extracted` | Read-only current label opacity state exposed by the component. |
| `CurrentLabelWidth` | `double` | `not extracted` | Read-only current label width state exposed by the component. |
| `CurrentLabelX` | `double` | `not extracted` | Read-only current label x state exposed by the component. |
| `HasActiveTimers` | `bool` | `not extracted` | Read-only has active timers state exposed by the component. |
| `HasTypingAnimation` | `bool` | `not extracted` | Read-only has typing animation state exposed by the component. |
| `HoveredIndex` | `int` | `not extracted` | Read-only hovered index state exposed by the component. |
| `HoveredUser` | `PresenceUser?` | `not extracted` | Read-only hovered user state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsRosterOpen` | `bool` | `not extracted` | Read-only is roster open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `LastHoveredUser` | `PresenceUser?` | `not extracted` | Read-only last hovered user state exposed by the component. |
| `OrderedUsers` | `IReadOnlyList<PresenceUser>` | `not extracted` | Read-only ordered users state exposed by the component. |
| `OverflowCount` | `int` | `not extracted` | Read-only overflow count state exposed by the component. |
| `TargetLabelWidth` | `double` | `not extracted` | Read-only target label width state exposed by the component. |
| `TargetLabelX` | `double` | `not extracted` | Read-only target label x state exposed by the component. |
| `ViewerCount` | `int` | `not extracted` | Read-only viewer count state exposed by the component. |
| `VisibleCount` | `int` | `not extracted` | Read-only visible count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `PresenceActivity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Editing` | `0` |  |
| `Viewing` | `1` |  |
| `Typing` | `2` |  |
| `Idle` | `3` |  |

### `PresenceUser` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `ActivityDetail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Activity` | `PresenceActivity` | `—` | Structured data supplied by the consuming application. |
| `AvatarSrc` | `string?` | `—` | Optional avatar image URI/path; initials stand in when null or empty. |
| `RingColor` | `Color?` | `—` | Optional explicit ring color; null assigns a deterministic FNV-1a series color. |

## Related

- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](/arc/avatar-group): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](/arc/status-dot): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](/arc/kbd): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.

## Source

- `src/AwA.Arc.Pro/Avatars/PresenceStack.cs`
- NuGet package: `AwAUI.Arc.Pro`
