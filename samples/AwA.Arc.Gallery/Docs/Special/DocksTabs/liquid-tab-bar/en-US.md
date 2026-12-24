---
title: "Liquid tab bar"
summary: "A glyph tab bar where a solid pill lens glides smoothly between tabs on a spring, adapting to each tab's width and repainting covered tabs in inverted colors so outline glyphs turn solid."
---

<Demo name="LiquidTabBar" />

## When to use

`LiquidTabBar` switches between top-level app sections represented by a stroked 24 × 24 glyph and a short label. The selected tab sits beneath a solid foreground pill lens that matches the tab's exact bounds; selecting another tab sends the lens gliding across on a spring while smoothly resizing to the target tab's width without stretching. Underneath the lens, tabs are repainted with foreground and background inverted, filling outline glyphs (or swapping to `ActiveGlyph`) and flipping badge contrast. Users can also press and drag the lens across the bar or flick it with momentum.

- **Primary app destinations**: bottom navigation on compact layouts or top section bars in focused desktop windows.
- **Frequent section switching**: three to five familiar destinations where glyphs remain recognizable even when `Labels` is `ActiveOnly` or `Never`.
- **Sections with live counts**: unread messages or pending notifications rendered as rolling numeric badges on the glyphs.

## When not to use

- **Text-only tabs paired with tab panels**: use [Tabs](/arc/tabs) when you need scrolling tab strips or many text-only labels.
- **Compact view filters** (day, week, month): [Segmented control](/arc/segmented-control) is smaller and lighter.
- **Website headers with dropdown panels and search**: use [Morph nav](/arc/morph-nav).
- **More than five or six sections**: the bar neither wraps nor scrolls, and glyph-only tabs lose clarity at high counts.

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

<LiquidTabBar AriaLabel="App sections"
              DefaultSelectedValue="feed"
              Labels="LiquidTabBarLabels.ActiveOnly"
              Items="@(new LiquidTabBarItem[]
              {
                  new() { Id = "feed", Value = "feed", Label = "Feed", Glyph = ArcIcons.House },
                  new() { Id = "chat", Value = "chat", Label = "Chat", Glyph = ArcIcons.MessageCircle, Badge = "2", BadgeLabel = "2 new" },
                  new() { Id = "me", Value = "me", Label = "Me", Glyph = ArcIcons.User }
              })" />
```

### C#

```csharp
using AwA.Arc.Special;

var tabBar = new LiquidTabBar
{
    AriaLabel = "App sections",
    SelectedValue = _activeSection,
    Labels = LiquidTabBarLabels.ActiveOnly,
    OnSelectedValueChange = value =>
    {
        _activeSection = value;
        Console.WriteLine($"Switched to {value}");
    },
};
```

### Label modes, badges, and dragging

- **`Labels` visibility**: `LiquidTabBarLabels.ActiveOnly` (`Active` alias, default) expands only the selected tab to reveal its label; `Always` keeps every tab labeled; `Never` (`None` alias) renders glyphs only while preserving full screen-reader labels. Items without a `Glyph` behave as text tabs that always display their label.
- **Badges & active glyphs**: set `Badge` (string) or `BadgeCount` (int) to show a rolling counter badge with a track-colored cutout ring, and `BadgeLabel` to customize the spoken count (such as `"3 new"`). Set `ActiveGlyph` to swap to an alternate glyph inside the lens.
- **Drag-scrubbing and flicking**: dragging from the selected tab moves the lens 1:1 with the pointer and applies rubber-band resistance beyond the bar ends; releasing snaps to the nearest enabled tab, while a fast flick projects velocity forward so the lens never lands back on the origin tab.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The foreground lens moves its left and right edges on coupled `0.42 s` zero-bounce springs (`LiquidTabBarMetrics.Slide`) and preserves velocity if selection changes mid-flight; tabs open and close on the same spring while non-selected labels fade out within `50 ms` so two labels never collide.
- Hovering an adjacent tab with a mouse leans the facing edge of the lens 14% toward that tab; pressing squeezes the lens inward by `2 px`; badge digits roll on a smooth spring when counts change.
- Everything renders onto a single `DrawingSurface` with dual-pass clipped inverted drawing and zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** enables lens glides, tab widening springs, hover lean, press squeeze, and rolling badges; **Reduced** and **Off** jump the lens and labels immediately without lean or squeeze.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Lens travel | Coupled edge springs (`0.42 s`) | Jumps to tab | Jumps to tab |
| Tab widening | Spring-animated width | Jumps | Jumps |
| Hover lean & press squeeze | 14% edge lean / 2 px inset | None | None |
| Glyph hover tint | `160 ms` transition | `120 ms` | Immediate |

## Accessibility and keyboard

- The root renders as `role="tablist"` named by `AriaLabel` (`"Sections"` by default), and each item renders as a `role="tab"` button with `aria-selected`, `aria-label` (`"{Label}, {BadgeLabel}"`), and `aria-disabled` when disabled.
- Only the currently selected tab sits in the `Tab` order (`tabindex="0"` vs. `"-1"`), and the inverted repaint inside the lens is purely visual so assistive technology never hears duplicate tab nodes.
- Keyboard focus draws a `2 px` focus ring around the focused tab pill; pointer taps do not.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves focus to the currently selected tab. |
| `ArrowLeft` / `ArrowRight` | Moves focus and selection to the previous or next enabled tab, wrapping at ends. |
| `Home` / `End` | Jumps to and selects the first or last enabled tab. |
| `Enter` / `Space` | Activates and selects the focused tab. |

## Responsive behavior

- Glyph-only tabs measure `44 px` wide (`ItemHeight = 44 px` inside a `52 px` track), widening smoothly to fit their label when revealed; use `Labels="LiquidTabBarLabels.Never"` in tight mobile slots.
- Because the bar reserves its settled target width on layout, surrounding content never shifts while the lens travels.
- Touch sets `touch-action: pan-y` so horizontal drags scrub the lens while vertical swipes still scroll the page.

## API reference

Public properties and callbacks on `LiquidTabBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<LiquidTabBarItem>?` | `null` | Tab destinations rendered in the bar; defaults to a 4-tab sample set when null or empty. |
| `SelectedIndex` | `int?` | `null` | Controlled zero-based selected tab index. |
| `SelectedValue` | `string?` | `null` | Controlled selected tab `Value` (or `Id` when `Value` is null). |
| `DefaultSelectedIndex` | `int` | `0` | Initial selected index when uncontrolled and `DefaultSelectedValue` is omitted. |
| `DefaultSelectedValue` | `string?` | `null` | Initial selected value when uncontrolled. |
| `Labels` | `LiquidTabBarLabels` | `LiquidTabBarLabels.ActiveOnly` | Controls whether labels show only on the active tab, always, or never. |
| `LensColor` | `Color?` | `null` | Alias for `LensBackground` overriding the moving pill fill color (defaults to theme `Foreground`). |
| `LensBackground` | `Color?` | `null` | Fill color of the moving foreground lens pill (defaults to theme `Foreground`). |
| `LensForeground` | `Color?` | `null` | Inverted ink color drawn on top of the lens pill (defaults to theme `Background`). |
| `AriaLabel` | `string?` | `null` | Accessible name of the `tablist` (`"Sections"` when null or blank). |
| `TrackAnchor` | `double` | `0.5` | Horizontal alignment anchor (`0` left, `0.5` center, `1` right) within wider containers. |
| `OnSelect` | `Action<int, LiquidTabBarItem>?` | `null` | Invoked when a tab is selected with its index and item. |
| `OnSelectedValueChange` | `Action<string>?` | `null` | Invoked when the effective selected tab value changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `LiquidTabBarItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable identifier used as fallback when `Value` is omitted. |
| `Value` | `string?` | `null` | Selection value matched against `SelectedValue` and `DefaultSelectedValue`. |
| `Label` | `string` | `""` | Display label and accessible name for the tab. |
| `Glyph` | `SvgDocument?` | `null` | 24 × 24 stroked icon; omitting it turns the tab into an always-labeled text tab. |
| `ActiveGlyph` | `SvgDocument?` | `null` | Optional alternate glyph rendered inside the inverted lens. |
| `Badge` | `string?` | `null` | Numeric badge string parsed for the counter pill. |
| `BadgeCount` | `int?` | `null` | Numeric badge count (takes precedence over `Badge` when set). |
| `BadgeLabel` | `string?` | `null` | Optional spoken description appended to the tab's accessible name (for example `"3 new"`). |
| `IsEnabled` | `bool` | `true` | Controls whether the tab can be selected or focused. |

### `LiquidTabBarLabels` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ActiveOnly` | `0` | Only the selected tab expands to display its label; others show glyphs alone. |
| `Active` | `0` | Alias for `ActiveOnly`. |
| `Always` | `1` | Every tab displays its label at all times. |
| `Never` | `2` | No tab displays a visible label (glyphs only; screen readers still hear labels). |
| `None` | `2` | Alias for `Never`. |

## Related

- [Tabs](/arc/tabs): Text-first tab strip with scrollable overflow and associated panels.
- [Segmented control](/arc/segmented-control): Compact inline pill switcher for view modes or filters.
- [Morph nav](/arc/morph-nav): Site header navigation bar with morphing dropdown panels and search.
- [Tool dock](/arc/tool-dock): Floating studio toolbar with active tool tint and expandable trays.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/LiquidTabBar.cs`
- NuGet package: `AwAUI.Arc.Special`
