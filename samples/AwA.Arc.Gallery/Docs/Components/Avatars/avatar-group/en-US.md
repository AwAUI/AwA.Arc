---
title: "Avatar group"
summary: "Overlapping ring-bordered avatar stack that automatically collapses excess members into a tabular +N overflow indicator."
---

<Demo name="Team" />

## When to use

`AvatarGroup` displays a compact overlapping row of `Avatar` faces—for example document editors, pull request reviewers, or project assignees—while capping visible slots at `Max` and folding the remainder into a `+N` overflow badge.

- **Document and experiment headers**: show who owns or collaborates on a workspace card in a constant horizontal footprint whether four or forty people belong to the team.
- **Reviewer and assignee cells in tables**: pair `Size="@ControlSize.Small"` and `Max="3"` to fit multiple assignees cleanly inside narrow columns.
- **Custom avatar slots with presence dots**: pass explicit `<Avatar ... />` nodes in `Children` when members need per-person `Status` indicators or custom initials while still benefiting from automatic ring borders and `+N` overflow.

## When not to use

- **A single person**: use [Avatar](/arc/avatar) directly.
- **Live real-time viewers with activity rings, hover name pills, and a clickable "+N" roster**: use [Presence stack](/arc/presence-stack).
- **Comparing full names, roles, or per-member actions**: use [Table](/arc/table) or [Team members](/arc/team-members).
- **Picking multiple people from a directory**: use [Multi-select](/arc/multi-select).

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

Bind `Items` as a list of `(string Name, string? Src)` tuples, or pass explicit `Avatar` nodes as `Children`:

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

### Programmatic C# usage

```csharp
using AwA.Arc;

var group = new AvatarGroup
{
    Max = 4,
    Size = ControlSize.Medium,
    Items =
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ],
};
```

## Examples

### Sizes & Limits

Overlap spacing (`-space-x-2` / `-space-x-2.5` / `-space-x-3`), avatar diameter, and the `+N` overflow badge scale automatically across `ControlSize.Small`, `ControlSize.Medium`, and `ControlSize.Large`.

<Demo name="Sizes & Limits" />

## Anatomy and states

1. **Group container** (`data-slot="arc-avatar-group"`, `role="group"`): `inline-flex items-center` row with negative horizontal spacing matched to `Size`.
2. **Avatar slot** (`data-slot="arc-avatar-item"`): wraps each visible `Avatar` (or child node) with a `ring-2 ring-surface` border separating adjacent overlapping faces.
3. **Overflow pill** (`data-slot="arc-avatar-overflow"`): rendered when `total > Max` (and `Max > 0`), displaying `+{overflow}` in `tabular-nums` with `aria-label="{overflow} more"`.

### Variants and sizes

| Size | Overlap spacing | Slot / Overflow diameter | Overflow font |
| --- | --- | --- | --- |
| `ControlSize.Small` | `-space-x-2` | 32 px (`size-8`) | `text-xs` |
| `ControlSize.Medium` | `-space-x-2.5` | 40 px (`size-10`) | `text-xs` |
| `ControlSize.Large` | `-space-x-3` | 48 px (`size-12`) | `text-sm` |

### Composition and shell properties

`AvatarGroup` accepts `Items` (taking precedence when non-empty) or `Children` (`NodeList`), and merges custom utility classes via `Class`.

### Design tokens

Tokens referenced by this component and its rendered `Avatar` children:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- The root renders `role="group"`, each visible `Avatar` retains its own `role="img"` and `aria-label`, and the overflow badge sets `aria-label="{N} more"`.
- `AvatarGroup` is a non-focusable display container; pair it with a visible heading or adjacent list when users need keyboard actions per member.

## Responsive and performance notes

- **Bounded DOM nodes**: only `Math.Min(Max, count)` avatars plus at most one `+N` badge are materialized regardless of total team size; setting `Max="0"` renders all items with no overflow badge.

## API reference

Public properties and callbacks on `AvatarGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Max` | `int` | `4` | Maximum avatars shown before collapsing the remainder into `+N` (`0` disables truncation). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Size applied to both `Items`-generated avatars and the overflow badge. |
| `Items` | `IReadOnlyList<ValueTuple<string, string?>>?` | `null` | Convenience tuple list of `(Name, Src)` rendered automatically as ringed `Avatar` nodes. |
| `Children` | `NodeList?` | `null` | Optional custom `Avatar` child nodes rendered when `Items` is `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 32 px avatars and overflow chip with `-space-x-2` overlap. |
| `Medium` | `1` | Standard 40 px avatars and overflow chip with `-space-x-2.5` overlap (default). |
| `Large` | `2` | Prominent 48 px avatars and overflow chip with `-space-x-3` overlap. |

## Related

- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback, and presence dot.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings, hover fan-out readout, and expandable `+N` roster popover.
- [User menu](/arc/user-menu): Interactive account trigger for the signed-in user.
- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](/arc/status-dot): Standalone status mark with distinct shapes and synchronized live pulse.

## Source

- `src/AwA.Arc.Primitives/Avatars/AvatarGroup.cs`
- NuGet package: `AwAUI.Arc`
