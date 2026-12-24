---
title: "Badge"
summary: "Compact pill label supporting 7 semantic variants and optional live status dots."
---

<Demo name="Tones" />

## When to use

`Badge` — Compact pill label supporting 7 semantic variants and optional live status dots.

- Use when you need compact pill label supporting 7 semantic variants and optional live status dots.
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

<div class="flex flex-wrap items-center gap-2.5">
    <Badge Variant="@BadgeVariant.Default">Default</Badge>
    <Badge Variant="@BadgeVariant.Accent">Accent</Badge>
    <Badge Variant="@BadgeVariant.Secondary">Secondary</Badge>
    <Badge Variant="@BadgeVariant.Outline">Outline</Badge>
    <Badge Variant="@BadgeVariant.Success">Success</Badge>
    <Badge Variant="@BadgeVariant.Warning">Warning</Badge>
    <Badge Variant="@BadgeVariant.Danger">Danger</Badge>
</div>
```

## Examples

### Status Dots

Set ShowDot = true to prepend a tone-matched circular indicator for live statuses.

<Demo name="Status Dots" />

## Anatomy and states

### Variants and sizes

- **`BadgeVariant`**: `Default`, `Accent`, `Secondary`, `Outline`, `Success`, `Warning`, `Danger`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Compact pill label supporting 7 semantic variants and optional live status dots.
- Compact Arc pill badge with CVA semantic variants and an optional leading status dot.
- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Badge`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ShowDot` | `bool` | `false` | Prepends a small tone-matched indicator dot before Children. |
| `Variant` | `BadgeVariant` | `BadgeVariant.Default` | Semantic style: Default, Accent, Secondary, Outline, Success, Warning, Danger. |
| `Children` | `NodeList?` | `null` | Badge text or inline icon + text content. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the pill. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BadgeVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` |  |
| `Accent` | `1` |  |
| `Secondary` | `2` |  |
| `Outline` | `3` |  |
| `Success` | `4` |  |
| `Warning` | `5` |  |
| `Danger` | `6` |  |

## Related

- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](/arc/avatar-group): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Status dot](/arc/status-dot): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](/arc/kbd): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source

- `src/AwA.Arc.Primitives/Avatars/Badge.cs`
- NuGet package: `AwAUI.Arc`
