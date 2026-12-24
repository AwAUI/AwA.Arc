---
title: "Avatar"
summary: "Circular identity marker with deterministic OKLCH tint, photo support, automatic or explicit initials fallback, and bottom-right presence status dot."
---

<Demo name="Status" />

## When to use

`Avatar` represents a person, team member, or AI agent with a circular photo (`Src`) or 1–2 character initials tinted deterministically in OKLCH space from `Name`. It is a non-interactive display primitive that sits beside names in headers, tables, audit logs, and comment rows so people remain recognizable before reading text.

- **Owner and assignee columns**: place a `Small` avatar next to an assignee name in a ticket queue or deal table so operators scan ownership visually.
- **Presence in team rosters and support consoles**: attach `Status` (`PresenceStatus.Online`, `Away`, `Busy`, `Offline`) to surface live availability on support agents or on-call engineers.
- **Signed-in profile headers without photos**: pair `Name` with `ControlSize.Medium` or `ControlSize.Large` to render high-contrast, deterministic OKLCH initials when no profile photo exists yet.
- **Custom bots or explicit monogram badges**: supply `Initials` (for example `"AI"`) to override automatic derivation from `Name` while retaining `Name` as the accessible `aria-label`.

## When not to use

- **Several people in one compact slot with a "+N" overflow pill**: use [Avatar group](/arc/avatar-group) or [Presence stack](/arc/presence-stack) for live collaborative viewers.
- **An avatar trigger that opens account menus**: use [User menu](/arc/user-menu), which manages trigger focus, keyboard navigation, and menu dismissal.
- **Non-person workflow states or categories**: use [Badge](/arc/badge) for status labels such as `Live`, `Draft`, or `Failed`, or [Status dot](/arc/status-dot) for standalone service health indicators.
- **Uploading or cropping a profile photo**: use [Avatar upload](/arc/avatar-upload).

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

<div class="flex flex-wrap items-center gap-4">
    <Avatar Name="Maya Lin" Status="@PresenceStatus.Online" />
    <Avatar Name="Devon Park" Status="@PresenceStatus.Away" />
    <Avatar Name="Nora Sato" Status="@PresenceStatus.Busy" />
    <Avatar Name="Liam Brooks" Status="@PresenceStatus.Offline" />
    <Avatar Name="Arc Bot" Initials="AI" Size="@ControlSize.Large" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var avatar = new Avatar
{
    Name = "Maya Lin",
    Src = "/images/maya.webp",
    Size = ControlSize.Large,
    Status = PresenceStatus.Online,
};

var initialsOnly = new Avatar
{
    Name = "Arc Assistant",
    Initials = "AI",
    Size = ControlSize.Medium,
};
```

## Examples

### Sizes & Explicit Initials

`Avatar` scales across `ControlSize.Small` (32 px), `ControlSize.Medium` (40 px, default), and `ControlSize.Large` (48 px), adjusting the initials font scale and bottom-right presence dot proportionally. Set `Initials` to override the automatic derivation from `Name`.

<Demo name="Sizes & Explicit Initials" />

## Anatomy and states

1. **Root frame** (`role="img"`): circular container (`rounded-pill`) clipped cleanly around either the photo or the deterministic OKLCH-tinted initials fill (adapting lightness and chroma automatically for Light and Dark appearances via FNV-1a hashing of `Name` or `Initials`).
2. **Photo** (`Src`): full-bleed `object-cover` image rendered when `Src` is non-empty, using `Name ?? Initials ?? "Avatar"` as `Alt`.
3. **Initials fallback**: up to two uppercase characters. Multi-word names use the first character of the first and last words (for example `"Maya Lin"` → `"ML"`), single-word names use up to the first two characters (`"Ada"` → `"AD"`), and missing names fall back to `"?"`.
4. **Presence dot** (`data-slot="arc-avatar-status"`): rendered at `bottom-0 right-0` with a `ring-2 ring-surface` cutout when `Status != PresenceStatus.None`.

### Variants and sizes

| Size | Diameter | Initials text | Presence dot |
| --- | --- | --- | --- |
| `ControlSize.Small` | 32 px (`size-8`) | `text-xs` | 10 px (`size-2.5`) |
| `ControlSize.Medium` | 40 px (`size-10`) | `text-sm` | 12 px (`size-3`) |
| `ControlSize.Large` | 48 px (`size-12`) | `text-base` | 14 px (`size-3.5`) |

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root element, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this component and its theme styling:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic image role**: the root renders `role="img"` with `aria-label` set to `Name ?? Initials ?? "Avatar"`.
- **Decorative presence dot**: the `data-slot="arc-avatar-status"` dot sets `aria-hidden="true"` so screen readers do not announce duplicate graphics; include presence text in surrounding labels when availability determines an action.
- **Non-focusable display primitive**: `Avatar` takes no keyboard focus; wrap actions in [User menu](/arc/user-menu) or a [Button](/arc/button) when interactive.

## Responsive and performance notes

- **Consistent sizing**: `Avatar` never wraps or expands horizontally; its dimensions stay fixed to `ControlSize` so dense table rows remain aligned.
- **Zero-network initials**: omitting `Src` renders crisp OKLCH-tinted initials immediately without image decode overhead in large virtualized lists.

## API reference

Public properties and callbacks on `Avatar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Initials` | `string?` | `null` | Optional explicit 1–2 character initials overriding `Name` derivation. |
| `Name` | `string?` | `null` | Full display name used for `aria-label`, initials fallback, and deterministic OKLCH hue. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Avatar diameter preset (`Small` 32 px, `Medium` 40 px, `Large` 48 px). |
| `Src` | `string?` | `null` | Optional image URI, resource, or file path. |
| `Status` | `PresenceStatus` | `PresenceStatus.None` | Bottom-right presence dot (`None`, `Online`, `Away`, `Busy`, `Offline`). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 32 px diameter avatar (`size-8`). |
| `Medium` | `1` | Standard 40 px diameter avatar (`size-10`, default). |
| `Large` | `2` | Prominent 48 px diameter avatar (`size-12`). |

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No presence indicator dot is rendered. |
| `Online` | `1` | Active/available status rendered with `bg-success`. |
| `Away` | `2` | Temporarily away status rendered with `bg-warning`. |
| `Busy` | `3` | Do-not-disturb / occupied status rendered with `bg-danger`. |
| `Offline` | `4` | Disconnected / signed-off status rendered with `bg-muted`. |

## Related

- [Avatar group](/arc/avatar-group): Overlapping bordered avatar stack with automatic `+N` overflow indicator.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings, hover fan-out readout, and expandable `+N` roster popover.
- [User menu](/arc/user-menu): Interactive account avatar trigger with profile and workspace actions.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](/arc/status-dot): Standalone status mark with distinct geometric shapes, halo pulse, and label morphing.

## Source

- `src/AwA.Arc.Primitives/Avatars/Avatar.cs`
- NuGet package: `AwAUI.Arc`
