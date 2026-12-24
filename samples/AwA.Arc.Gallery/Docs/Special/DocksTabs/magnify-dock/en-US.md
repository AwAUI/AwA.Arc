---
title: "Magnify dock"
summary: "A macOS-inspired desktop icon dock on a frosted shelf whose icons swell along a raised-cosine bell wave under the pointer or keyboard focus, reflowing neighbors and bouncing three times when launched."
---

<Demo name="MagnifyDock" />

## When to use

`MagnifyDock` arranges application or tool icons along a translucent shelf (`DrawingContext.DrawBackdrop` with a 1 px specular rim). As a pointer or keyboard focus moves across the row, nearby icons swell along a spring-damped raised-cosine bell wave up to `Magnification` (`1.8` default) over `Reach` (`150 px`), widening the shelf smoothly to keep spacing constant while displaying a floating label pill above the active icon. Clicking, tapping, or pressing `Enter` / `Space` launches an icon with a 3-hop spring bounce and optionally lights up a running indicator dot underneath (`MarksLaunched`).

- **Desktop-style app launchers**: web desktops, workspace switchers, kiosks, or interactive OS demos.
- **Portfolio and showcase strips**: presenting a small suite of tools or projects with tactile visual polish.
- **Playful quick-launch bars**: a compact set of favorite apps or destinations where hover magnification adds spatial clarity.

## When not to use

- **Dense editing toolbars**: targets that shift horizontally under the pointer slow down rapid repetitive clicking; use [Tool dock](/arc/tool-dock) or a standard toolbar instead.
- **Resizable application window panes**: use [Dock layout](/arc/dock-layout) when docking panels and splitters.
- **Large app grids**: keep the dock around a dozen icons or fewer so it fits cleanly without overflowing narrow viewports.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<MagnifyDock Label="Apps"
             ItemSize="48"
             Magnification="1.8"
             Reach="150"
             Items="@(new MagnifyDockItem[]
             {
                 new() { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true },
                 new() { Id = "mail", Label = "Mail", Glyph = ArcIcons.Mail },
                 MagnifyDockItem.Separator("sep-1"),
                 new() { Id = "terminal", Label = "Terminal", Glyph = ArcIcons.Terminal, IsRunning = true },
                 new() { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings }
             })" />
```

### C#

```csharp
using AwA.Arc.Special;

var dock = new MagnifyDock
{
    Label = "Apps",
    ItemSize = 48f,
    Gap = 8f,
    Magnification = 1.8,
    MarksLaunched = true,
    OnItemLaunched = (item, index) => Console.WriteLine($"Launched {item.Label} (#{index})"),
};
```

### Sizing, separators, and frosted glass options

- **Icon geometry & lens**: `ItemSize` (`48 px` default, clamped `[24, 96]`) sets the resting square tile size, `Gap` (`8 px`) sets spacing, `Magnification` (`1.8`, clamped `[1, 2.5]`) controls peak scale directly under the lens, and `Reach` (`150 px`) controls how far neighbors swell.
- **Group separators**: call `MagnifyDockItem.Separator()` (or set `IsSeparator = true`) to paint a vertical divider between icon groups on the shelf.
- **Backdrop controls**: set `NoBackdrop="true"` to disable compositor backdrop blur while keeping a translucent shelf, or `ReduceTransparency="true"` for an opaque raised shelf without glass sheen.
- **Custom tiles**: provide `AccentColor` / `ForegroundColor` for tinted gradient tiles, or pass custom AwAUI `Node` trees via `MagnifyDockItem.Content`, and launch imperatively with `Launch(index)`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Each icon tracks a raised-cosine bell curve on its own stiff, slightly underdamped spring while the shelf widens symmetrically around the magnified row; all tile poses (`transform`) and floating tooltips (`transform`, `opacity`) update imperatively via `SetStyleOverride` and `DrawingSurface` with zero per-frame DOM rebuilds.
- Launching an icon triggers a 3-hop damped bounce while the floating tooltip pill tracks the rising icon above it (`120 ms` fade-in).
- Honors `ArcThemeManager.MotionLevel`: **Full** enables cosine-bell magnification, shelf specular sheen, and 3-hop launch bounces; **Reduced** keeps icons at rest scale (`1.0`) while fading labels over `120 ms` and updating running dots; **Off** snaps immediately without magnification, bounce, or label fades.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Pointer sweep | Icons swell in a raised-cosine wave | Icons stay at rest size | Icons stay at rest size |
| Tooltip pill | Fades in over `120 ms` and follows bounce | Fades in over `120 ms` | Appears immediately |
| Launch | 3-hop spring bounce + running dot | Running dot updates only | Running dot updates only |

## Accessibility and keyboard

- The root exposes `role="toolbar"` named by `Label` (`"Dock"` by default), and each non-separator icon is a `<button type="button">` named by `item.Label` with `data-running` state.
- Uses a roving `tabindex` (`"0"` on the active stop, `"-1"` on siblings); keyboard-focusing an icon centers the magnification lens and reveals its label pill just as pointer hover does, while drawing a `2 px` focus ring that scales with the tile.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus into or out of the dock at the last active icon stop. |
| `ArrowLeft` / `ArrowRight` | Moves focus to the previous or next icon (skipping separators and wrapping at ends). |
| `Home` / `End` | Jumps to the first or last icon in the dock. |
| `Enter` / `Space` | Launches the focused icon. |

## Responsive behavior

- The dock pre-allocates layout space for its maximum magnified width and `44 px` overhead label clearance (`LabelSpace`), so surrounding content never jumps when icons swell or bounce.
- Touch input does not trigger hover magnification; tapping an icon launches it directly. Keep icon counts compact or lower `ItemSize` (around `40 px`) on narrow mobile viewports since the dock does not wrap.

## API reference

Public properties, callbacks, and methods on `MagnifyDock`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MagnifyDockItem>?` | `null` | Dock entries (icons and optional separators); defaults to an 8-app dock when null or empty. |
| `ItemSize` | `float` | `48` | Side length of an icon tile at rest in logical pixels (clamped `[24, 96]`). |
| `Gap` | `float` | `8` | Horizontal gap between resting tiles in logical pixels (clamped `[0, 32]`). |
| `ShelfPadding` | `float` | `8` | Padding between the shelf perimeter and icon tiles in logical pixels (clamped `[2, 24]`). |
| `Magnification` | `double` | `1.8` | Peak scale directly under the lens (`1.0` disables magnification; clamped `[1, 2.5]`). |
| `Reach` | `double` | `150` | Horizontal distance over which neighboring icons swell around the lens center in logical pixels. |
| `MarksLaunched` | `bool` | `true` | Marks launched items as running with an indicator dot beneath the tile. |
| `NoBackdrop` | `bool` | `false` | Disables compositor backdrop blur and paints a translucent fallback shelf. |
| `ReduceTransparency` | `bool` | `false` | Renders an opaque raised shelf with a solid border and no glass sheen. |
| `Label` | `string` | `"Dock"` | Accessible `toolbar` name for the dock. |
| `OnItemLaunched` | `Action<MagnifyDockItem, int>?` | `null` | Invoked when an icon is launched by click, tap, keyboard, or `Launch(int)`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MagnifyDockItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable identifier used to track launched/running state across updates. |
| `Label` | `string` | `""` | Tooltip text above the icon and accessible button label. |
| `Glyph` | `SvgDocument?` | `null` | Vector icon rendered inside the tile when `Content` is null. |
| `AccentColor` | `Color?` | `null` | Optional gradient tile background color; defaults to muted surface when omitted on custom items. |
| `ForegroundColor` | `Color?` | `null` | Optional icon stroke/ink color inside the tile; auto-contrasted against `AccentColor` when omitted. |
| `IsRunning` | `bool` | `false` | Displays a running indicator dot beneath the tile when true. |
| `IsSeparator` | `bool` | `false` | Renders a vertical group divider on the shelf instead of an interactive icon button. |
| `Content` | `Node?` | `null` | Optional custom AwAUI child node rendered inside the tile instead of `Glyph`. |

## Related

- [Tool dock](/arc/tool-dock): Fixed-position studio toolbar for active editing modes without hover magnification.
- [Dock layout](/arc/dock-layout): Resizable multi-pane workspace docking container.
- [Liquid tab bar](/arc/liquid-tab-bar): Gliding-lens section navigation bar.
- [Segmented control](/arc/segmented-control): Compact inline view switcher.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MagnifyDock.cs`
- NuGet package: `AwAUI.Arc.Special`
