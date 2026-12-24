---
title: "Glass tab bar"
summary: "Floating frosted-glass navigation tab bar with an independently springing selection lens, pointer drag scrubbing, badges, and compact icon-only mode."
---

<Demo name="GlassTabBar" />

## When to use

`GlassTabBar` serves as the floating root navigation bar for mobile-style app shells, hovering above scrolling feeds or ambient canvases as a frosted-glass pill (`DrawBackdrop`) with a 1px directional specular rim and pointer-tracked sheen. Each tab pairs an outline icon with a short label and an optional notification badge. The selected tab sits inside a lifted refractive glass lens capsule whose leading and trailing edges spring independently so the capsule stretches as it glides to the next tab, while pressing and dragging scrubs the lens smoothly across destinations.

- **Mobile-style app shells**: root navigation between 3–5 destinations such as Home, Search, Saved, and Profile.
- **Compact phone previews and narrow windows**: keep scrolling feeds flowing edge-to-edge beneath a translucent floating pill.
- **Media, map, and discovery views**: preserve spatial context underneath navigation instead of cutting the viewport off with an opaque bar.

## When not to use

- **Wide desktop navigation**: use a [Sidebar](/arc/sidebar) or top [Tabs](/arc/tabs) when screen width allows persistent navigation.
- **More than five top-level destinations**: keep the bar to 3–5 tabs or group overflow items into a dedicated menu.
- **In-page view or filter switching**: use [Glass segmented](/arc/glass-segmented) or [Segmented control](/arc/segmented-control) for local mode switches.
- **Immediate commands or actions**: navigation tabs switch destinations; place actions in a [Button](/arc/button) or [Floating button group](/arc/floating-button-group).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special surfaces controls once during application startup:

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

<GlassTabBar Label="App navigation"
             DefaultSelectedIndex="0"
             ShowLabels="true"
             Tabs="@navTabs"
             OnSelect="HandleTabSelected" />
```

### C#

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var tabs = new[]
{
    new GlassTab { Id = "home", Label = "Home", Icon = ArcIcons.House },
    new GlassTab { Id = "search", Label = "Search", Icon = ArcIcons.Search },
    new GlassTab { Id = "saved", Label = "Saved", Icon = ArcIcons.Bookmark, Badge = "" },
    new GlassTab { Id = "profile", Label = "Profile", Icon = ArcIcons.User },
};

var tabBar = new GlassTabBar
{
    Label = "App navigation",
    Tabs = tabs,
    ShowLabels = true,
    DefaultSelectedIndex = 0,
    OnSelect = (index, tab) => Console.WriteLine($"Switched to {tab.Id} (#{index})"),
};
```

### Compact icon-only mode and badges

- **`ShowLabels = false`**: switches from standard `52 px` labeled tabs to a compact `44 px` icon-only bar while keeping each tab's `Label` as its accessible `aria-label`.
- **`Badge`**: set `""` (empty string) to render a status dot, a short text string such as `"3"` or `"9+"` for a count pill, or `null` to omit the badge.
- **Scroll padding**: when floating `GlassTabBar` over a scrollable container, add bottom padding to the scrolling content (around `96–110 px`) so the last item can scroll clear of the pill.

### Optical fallback modes

Set `NoBackdrop = true` to disable compositor backdrop blur and paint a higher-opacity translucent fallback tint so underlying content remains sharp, or set `ReduceTransparency = true` to render opaque raised surfaces with crisp 1px borders and no blur or sheen.

### Best practices

- Keep tab labels to a single short word paired with consistent outline icons.
- Reserve badges for destinations that genuinely require attention—a dot for new activity, a count for pending items.
- Keep the exact same tab order across all root views so muscle memory stays predictable.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Independent lens springs**: Leading and trailing capsule edges animate on separate springs so the lens stretches toward its new tab and settles cleanly to its width with zero per-frame DOM rebuilds.
- **Press lift & drag scrub**: Pressing the active tab swells the lens by `LensSwell` (`3 px` per side); dragging scrubs the lens across tabs and snaps to the nearest enabled tab on release.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel` — **Full** enables lens stretching, press swell, and pointer sheen; **Reduced** crossfades the lens between tabs without swelling or sheen; **Off** snaps immediately.

## Accessibility and keyboard

- The root bar exposes `aria-label` (from `Label`) and `aria-disabled`; each tab exposes `role="tab"`, `aria-selected`, `aria-disabled`, and a formatted `aria-label` that announces badge state (dot or count) alongside the tab label.
- Roving `TabIndex` places `0` on the selected tab and `-1` on siblings, while `IsRightToLeft = true` flips `ArrowLeft` and `ArrowRight` navigation.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus into the selected tab or out of the tab bar. |
| `ArrowRight` / `ArrowDown` | Selects the next enabled tab (wrapping around; `ArrowRight` steps backward when `IsRightToLeft` is `true`). |
| `ArrowLeft` / `ArrowUp` | Selects the previous enabled tab (wrapping around; `ArrowLeft` steps forward when `IsRightToLeft` is `true`). |
| `Home` / `End` | Selects the first or last enabled tab. |

## API reference

Public properties and callbacks on `GlassTabBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Tabs` | `IReadOnlyList<GlassTab>?` | `null` | Navigation tabs rendered in the bar; defaults to 4 canonical destinations (`Home`, `Search`, `Saved`, `Profile`) when null. |
| `SelectedIndex` | `int?` | `null` | Controlled selected tab index; null manages selection internally starting from `DefaultSelectedIndex`. |
| `DefaultSelectedIndex` | `int` | `0` | Initial selected tab index when uncontrolled. |
| `ShowLabels` | `bool` | `true` | Shows labels under icons (`52 px` tab height); `false` renders a compact `44 px` icon-only bar. |
| `Label` | `string` | `"Floating tab bar"` | Accessible name (`aria-label`) for the tab bar. |
| `LensSwell` | `double` | `3` | Outward swell in px on every side while the lens is pressed or dragged. |
| `BlurRadius` | `double` | `22` | Compositor backdrop blur radius in px. |
| `SheenIntensity` | `double` | `1` | Strength of pointer sheen and localized rim glow (`0..1`). |
| `NoBackdrop` | `bool` | `false` | Disables backdrop blur and renders a higher-opacity translucent fallback tint. |
| `ReduceTransparency` | `bool` | `false` | Renders opaque surfaces with plain 1px borders and no blur or sheen. |
| `IsDisabled` | `bool` | `false` | Disables the entire bar (`0.5` opacity, blocks pointer and keyboard selection). |
| `IsRightToLeft` | `bool` | `false` | Flips `ArrowLeft` and `ArrowRight` keyboard navigation for RTL layouts. |
| `OnSelect` | `Action<int, GlassTab>?` | `null` | Invoked when an enabled tab is selected by tap, drag release, or keyboard. |
| `IsFrosted` / `IsSolid` / `IsDragging` / `IsLensMoving` | `bool` | `—` | Read-only states for optical rendering mode, active drag scrubbing, and lens animation. |
| `UnderLensIndex` | `int` | `0` | Read-only index of the tab currently under the selection lens. |
| `CurrentLensRect` / `TargetLensRect` | `Rect` | `—` | Read-only bar-local current and target rectangles for the selection lens. |
| `CurrentLensLift` / `CurrentLensOpacity` | `double` | `—` | Read-only press swell factor (`0..1`) and lens opacity (`0..1`). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GlassTab` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable identifier for the navigation destination. |
| `Label` | `string` | `""` | Visible tab label (when `ShowLabels` is `true`) and accessible tab name. |
| `Icon` | `SvgDocument?` | `null` | Vector icon displayed inside the tab (such as `ArcIcons.House`). |
| `Badge` | `string?` | `null` | Optional badge: `""` renders a dot, non-empty text renders a count badge, `null` hides it. |
| `IsDisabled` | `bool` | `false` | Prevents selection of this tab via tap, drag scrubbing, or keyboard. |

## Related

- [Glass segmented](/arc/glass-segmented): Frosted-glass segmented switcher for views or modes inside a screen.
- [Tabs](/arc/tabs): Standard desktop tab bar for switching sections inside a page.
- [Mobile shell](/arc/mobile-shell): Complete mobile app frame integrating navigation chrome and content viewport.
- [Glass card](/arc/glass-card): Frosted-glass content card with 1px specular rim and pointer tilt.
- [Glass menu](/arc/glass-menu): Frosted-glass command menu with spring-gliding highlight pill.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassTabBar.cs`
- NuGet package: `AwAUI.Arc.Special`
