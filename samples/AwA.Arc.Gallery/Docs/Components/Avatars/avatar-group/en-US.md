---
title: "Avatar group"
summary: "Overlapping bordered avatar stack with automatic +N overflow indicator."
---

<Demo name="Team" />

## When to use

`AvatarGroup` — Overlapping bordered avatar stack with automatic +N overflow indicator.

- Use when you need overlapping bordered avatar stack with automatic +N overflow indicator.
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

<AvatarGroup Max="4" Size="@ControlSize.Medium" Items="@team" />

@code {
    IReadOnlyList<(string Name, string? Src)> team =>
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ];
}
```

## Examples

### Sizes & Limits

Spacing, ring width, and overflow pill sizing adapt automatically to ControlSize.

<Demo name="Sizes & Limits" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `AvatarGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Max` | `int` | `4` | Maximum avatars shown before collapsing the remainder into +N. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Size applied to both visible avatars and the overflow badge. |
| `Items` | `IReadOnlyList<ValueTuple<string, string>>?` | `null` | Convenience tuple list rendered automatically as ringed Avatar nodes. |
| `Children` | `NodeList?` | `null` | Optional custom Avatar children when Items is not provided. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](/arc/status-dot): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](/arc/kbd): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source

- `src/AwA.Arc.Primitives/Avatars/AvatarGroup.cs`
- NuGet package: `AwAUI.Arc`
