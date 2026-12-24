---
title: "Page header"
summary: "A project page header that folds into a compact bar as you scroll, with tabs whose counts roll."
---

<Demo name="Page header" />

## When to use

`PageHeader` is the top header card for a project, repository, or workspace record page. It combines a breadcrumb trail, title and status badge, optional subtitle, quick action buttons (compact/expand toggle, star toggle, and primary create action), and a row of section tabs whose badge counts animate with rolling digits via `AnimatedCounter`.

- **Project or repository overview pages**: display `"Workspace / Core Platform / Arc Design System"` breadcrumbs, a `"v2.4 Live"` status badge, star state, `"New issue"` creation action, and tabs (`Overview`, `Issues`, `Releases`, `Contributors`, `Settings`).
- **Account or workspace detail consoles**: keep title, status, and section navigation pinned cleanly at the top while switching between compact and expanded density.
- **Live-updating record tabs**: pair `SectionTabs` with `AnimatedCounter` (`UseRollingDigits = true`) so adding an issue or item rolls the tab badge digit smoothly in place.

## When not to use

- **Global app navigation across unrelated sections**: use [Sidebar](/arc/sidebar) or [Docs sidebar](/arc/docs-sidebar), which organize full application trees.
- **Standalone tab switching inside a card or modal without header metadata**: use [Tabs](/arc/tabs), which avoids reserving breadcrumb and action-row space.
- **A simple path indicator with no title or actions**: use [Breadcrumb](/arc/breadcrumb) on its own.
- **Filter controls directly above a data table**: use [Filter toolbar](/arc/filter-toolbar) paired with [Table](/arc/table).

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<PageHeader Title="Billing Service"
            Subtitle="Invoices, payment methods, and webhook delivery telemetry."
            Breadcrumbs="@_crumbs"
            SectionTabs="@_tabs"
            TabChanged="@OnTabChanged" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

IReadOnlyList<PageHeader.HeaderTab> tabs =
[
    new("overview", "Overview", 0),
    new("issues", "Issues", 18),
    new("releases", "Releases", 6),
    new("settings", "Settings", 0),
];

var header = new PageHeader
{
    Breadcrumbs = ["Workspace", "Core Platform", "Arc Design System"],
    Title = "Arc Design System",
    Subtitle = "Cross-platform UI primitives, tokens, and application blocks for AwAUI.",
    SectionTabs = tabs,
    TabChanged = tabId => SwitchTab(tabId),
};
```

## Anatomy and states

### Anatomy

1. **Breadcrumb strip**: renders `Breadcrumbs` separated by `ChevronRight` glyphs with the final crumb emphasized in `text-foreground`; hidden automatically when toggled into compact mode.
2. **Title & status row**: displays `Title` (`text-xl` expanded, `text-base` compact), a `"v2.4 Live"` `BadgeVariant.Success` dot badge, and `Subtitle` (`max-w-xl`, hidden in compact mode).
3. **Header actions**: groups a `"Compact"` / `"Expand"` `Ghost` density button, a `"Starred"` / `"Star"` `Secondary` toggle button, and a `"New issue"` `Primary` action button.
4. **Section tabs & trailing slot**: renders each `HeaderTab` as a `<button type="button">` with a `border-b-2` active indicator and an `AnimatedCounter` pill whenever `Count > 0`. On the trailing right edge, shows an `AvatarGroup` (`Max = 3`) by default, temporarily replacing it with the latest action notice (`"Created issue #19"`, `"Starred project"`, `"Removed star"`) for `2.4s` before restoring the avatars.

### Compact mode & live count behavior

- Clicking `"Compact"` / `"Expand"` hides the breadcrumb strip and `Subtitle`, shrinks `Title` from `text-xl` to `text-base`, and tightens vertical padding (`py-3.5` to `py-3`).
- Clicking `"New issue"` increments the `"issues"` tab counter locally, switches focus to the `"issues"` tab, and shows a transient `2400ms` trailing notice (also announced via `BlockAnnouncer`, with the timer disposed on unmount).

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-page-header` card shell, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `TabChanged` uses a standard `Action<string>?` callback.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Tab counters roll digit by digit via `AnimatedCounter` (`UseRollingDigits = true`), while section tab borders animate smoothly via `transition-colors`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays rolling digit and border transitions, **Reduced** falls back to minimal fades without vertical digit travel, and **Off** snaps immediately.

## Accessibility and keyboard

- Section tabs and action triggers render as native `<button type="button">` elements reachable in standard `Tab` / `Shift+Tab` order and activated with `Enter` / `Space`.
- Decorative icons (`ChevronRight`, `Star`, `Plus`, `Maximize2`, `Minimize2`) are marked `aria-hidden="true"` via `BlockParts.Glyph`, and a `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`) announces star and issue actions.
- Provide a descriptive `aria-label` via `Rest` when placing multiple page headers on a single dashboard view.

## API reference

Public properties and callbacks on `PageHeader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Breadcrumbs` | `IReadOnlyList<string>` | `3 items` | Ordered path labels rendered above the title when not in compact mode. |
| `Title` | `string` | `"Arc Design System"` | Primary heading displayed in the header row. |
| `Subtitle` | `string` | `"Cross-platform UI primitives, tokens, and application blocks for AwAUI."` | Secondary summary text displayed below `Title` when expanded. |
| `SectionTabs` | `IReadOnlyList<HeaderTab>` | `5 items` | Navigation tabs rendered along the bottom edge with optional rolling count pills. |
| `TabChanged` | `Action<string>?` | `null` | Callback invoked with the selected `HeaderTab.Id` when a section tab is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `HeaderTab` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique tab identifier passed to `TabChanged` and matched against active tab selection. |
| `Label` | `string` | `—` | Display text shown on the section tab button. |
| `Count` | `int` | `—` | Numeric counter rendered inside an `AnimatedCounter` pill when greater than `0`. |

## Related

- [Sidebar](/arc/sidebar): Global workspace navigation across application areas.
- [Tabs](/arc/tabs): Standalone tabbed panels without page header breadcrumbs or actions.
- [Breadcrumb](/arc/breadcrumb): Minimal path navigation without tabs or action buttons.
- [Avatar group](/arc/avatar-group): Overlapping contributor stack rendered in the trailing tab bar slot.
- [Animated counter](/arc/animated-counter): Rolling-digit numeric counter used inside tab badges.
- [Command palette](/arc/command-palette): Keyboard-driven command surface for cross-page navigation.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/PageHeader.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
