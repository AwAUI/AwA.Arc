---
title: "Avatar"
summary: "Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot."
---

<Demo name="Status" />

## When to use

`Avatar` — Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.

- Use when you need circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- **Identity and presence**: represent people, teams, and agents consistently with deterministic initials, photos, and live status dots.
- **Compact metadata tags**: highlight workflow states, plans, or counts inside rows and cards without heavy chrome.
- **Keyboard discoverability**: show platform-aware shortcut hints cleanly inside command bars and toolbars.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <Avatar Name="Maya Lin" Status="@PresenceStatus.Online" />
    <Avatar Name="Devon Park" Status="@PresenceStatus.Away" />
    <Avatar Name="Nora Sato" Status="@PresenceStatus.Busy" />
    <Avatar Name="Liam Brooks" Status="@PresenceStatus.Offline" />
</div>
```

## Examples

### Sizes & Explicit Initials

Avatars scale cleanly across Small, Medium, and Large presets with optional manual Initials.

<Demo name="Sizes & Explicit Initials" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Avatar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Initials` | `string?` | `null` | Optional explicit 1-2 character initials overriding Name derivation. |
| `Name` | `string?` | `null` | Full display name used for aria-label, initials fallback, and deterministic OKLCH hue. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Avatar diameter preset (Small 32px, Medium 40px, Large 48px). |
| `Src` | `string?` | `null` | Optional image URI, resource, or file path. |
| `Status` | `PresenceStatus` | `PresenceStatus.None` | Bottom-right presence dot: None, Online, Away, Busy, Offline. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `PresenceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Online` | `1` |  |
| `Away` | `2` |  |
| `Busy` | `3` |  |
| `Offline` | `4` |  |

## Related

- [Avatar group](/arc/avatar-group): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](/arc/status-dot): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](/arc/kbd): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source

- `src/AwA.Arc.Primitives/Avatars/Avatar.cs`
- NuGet package: `AwAUI.Arc`
