---
title: "Fluid tab control"
summary: "Fluid pill and underline tab strip with zero-rebuild gliding indicator, BlurSwap panels, and full keyboard navigation."
---

<Demo name="Playground" />

## When to use

`FluidTabControl` pairs a single-data-driven `Items` collection with a gliding active indicator (either a segmented pill capsule or a crisp underline bar) and a blur-swapped content panel. Once mounted, indicator position and width updates are applied directly to the retained indicator element via `SetStyleOverrides` with zero VDOM rebuilds, while panel transitions use `ArcBlurSwap` to smoothly transition between peer views.

- **Telemetry and cluster dashboards**: switch cleanly between `Overview`, `Metrics` (with a `"Live"` badge), `Webhooks` (with an unread count badge), and `Settings` while keeping status indicators crisp.
- **Settings sheets and modal drawers**: stretch `FluidTabVariant.Underline` across the full drawer width with `FullWidth = true` for `General`, `Members`, and `Security` panes.
- **Data-driven tab strips**: pass a list of `FluidTabItem` records with optional `Icon`, `Badge`, `Disabled`, and `Content` directly instead of manually wiring separate trigger and content trees.
- **Controlled tab synchronization**: bind `ActiveId` and `ActiveIdChanged` to synchronize URL routes, query parameters, or view-model state with the active tab.

## When not to use

- **Composable markup slots for triggers and panels**: use [Tabs](/arc/tabs) (`TabsList`, `TabsTrigger`, `TabsContent`) when you prefer declarative child elements or need `ForceMount` on inactive panels.
- **Compact value selection without a panel** (such as switching day/week/month granularity): use [Segmented control](/arc/segmented-control).
- **Stacked collapsible sections read together**: use [Accordion](/arc/accordion).
- **Paged collections or multi-step forms**: use [Pagination](/arc/pagination) for paged datasets or [Stepper](/arc/stepper) for ordered step completion.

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

<FluidTabControl Variant="FluidTabVariant.Pill"
                 DefaultActiveId="overview"
                 Items="@_tabs" />

@code {
    IReadOnlyList<FluidTabItem> _tabs =>
    [
        new("overview", "Overview", new Text("All 12 edge nodes healthy."), ArcIcons.Activity),
        new("metrics", "Metrics", new Text("P99: 28.1ms · 14.2k req/s."), ArcIcons.ChartLine, Badge: "Live"),
        new("settings", "Settings", new Text("Configure retention and alerts."), ArcIcons.Settings),
    ];
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var tabs = new FluidTabControl
{
    Variant = FluidTabVariant.Pill,
    DefaultActiveId = "overview",
    Items =
    [
        new FluidTabItem("overview", "Overview", new Text("All 12 edge nodes healthy."), ArcIcons.Activity),
        new FluidTabItem("metrics", "Metrics", new Text("P99: 28.1ms · 14.2k req/s."), ArcIcons.ChartLine, Badge: "Live"),
        new FluidTabItem("webhooks", "Webhooks", new Text("3 active webhook endpoints."), ArcIcons.Zap, Badge: "3"),
        new FluidTabItem("billing", "Billing", new Text("Managed by org owner."), ArcIcons.Lock, Disabled: true),
    ],
    ActiveIdChanged = id => OnTabSelected(id),
};
```

### Anatomy

1. **Tab list** (`data-slot="arc-fluid-tab-list"`, `role="tablist"`): renders either a rounded pill track (`bg-surface-muted p-1 border border-border`) in `Pill` mode or a full-width bottom-bordered strip in `Underline` mode.
2. **Gliding indicator** (`data-slot="arc-fluid-tab-indicator"`): a single non-interactive `Span` (`aria-hidden="true"`) measured via `ArcLayoutWatch` and repositioned with `translateX(...)` and `width`.
3. **Tab button** (`data-slot="arc-fluid-tab"`, `role="tab"`): renders an optional `14px` icon (`Icon`), truncated `Label`, and optional pill `Badge` (`bg-accent-subtle text-accent` when active). Disabled tabs drop to `opacity-40` and are skipped by keyboard arrows.
4. **BlurSwap panel** (`data-slot="arc-fluid-tab-panel"`, `role="tabpanel"`): renders the active item's `Content` inside `ArcBlurSwap` (`Mode = ArcSwapMode.BlurSwap`) whenever `Content` is non-null.

### Variants and layout

- **`FluidTabVariant.Pill`** (default): segmented pill capsule with an elevated surface indicator (`rounded-pill border border-border bg-surface shadow-resting`). Best for cards, compact toolbars, and floating panels.
- **`FluidTabVariant.Underline`**: bottom-bordered strip with a `2px` accent bar (`bg-accent`) aligned to the bottom edge. Best for full-width page headers, drawers, and settings sheets.
- **`FullWidth`**: stretches every tab button equally (`flex-1`) across the available header width.

## Examples

### Full-width underline tabs

Use `FluidTabVariant.Underline` with `FullWidth = true` inside settings sheets and modal drawers so tabs divide the available horizontal width evenly.

<Demo name="Full-width underline tabs" />

```xml
@using AwA.Arc

<FluidTabControl Variant="FluidTabVariant.Underline"
                 FullWidth="true"
                 Items="@_settingsTabs" />
```

```csharp
new FluidTabControl
{
    Variant = FluidTabVariant.Underline,
    FullWidth = true,
    Items = settingsTabs,
};
```

## Motion

- **Zero-rebuild indicator glide**: after initial mount measurement, changing `ActiveId`, `Variant`, `FullWidth`, or resizing the container updates the indicator's `transform: translateX(...)` and `width` directly via `Element.SetStyleOverrides` without rebuilding the component tree.
- **BlurSwap content transitions**: active panels cross-fade and unblur cleanly via `ArcBlurSwap` using `ContentKey = activeId`, while `data-direction` (`"next"` or `"prev"`) tracks travel order.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/blur transitions, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA roles and attributes**: the strip uses `role="tablist"`, each tab button exposes `role="tab"`, `aria-selected`, and `data-state="active"` when selected, and the active panel exposes `role="tabpanel"`. Decorative indicator glyphs use `aria-hidden="true"`.
- **Disabled tabs**: disabled `FluidTabItem` entries are marked `Disabled = true` and automatically skipped by `ArrowLeft`, `ArrowRight`, `Home`, and `End` navigation.
- **Accessible tab list naming**: pass a descriptive `aria-label` via `Rest` when multiple tab lists appear on the same screen.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus into the tab list and then into controls inside the active tab panel. |
| `ArrowRight` | Moves focus and selection to the next enabled tab (wraps from last to first). |
| `ArrowLeft` | Moves focus and selection to the previous enabled tab (wraps from first to last). |
| `Home` | Moves focus and selection to the first enabled tab. |
| `End` | Moves focus and selection to the last enabled tab. |

## API reference

Public properties and callbacks on `FluidTabControl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<FluidTabItem>` | `[]` | Ordered tab definitions containing `Id`, `Label`, optional `Content`, `Icon`, `Badge`, and `Disabled`. |
| `ActiveId` | `string?` | `null` | Controlled active tab identifier; pair with `ActiveIdChanged` to manage selection externally. |
| `DefaultActiveId` | `string?` | `null` | Initial active tab identifier when uncontrolled (falls back to the first item's `Id`). |
| `ActiveIdChanged` | `Action<string>?` | `null` | Invoked whenever the active tab identifier changes. |
| `Variant` | `FluidTabVariant` | `FluidTabVariant.Pill` | Selects the visual indicator style (`Pill` or `Underline`). |
| `FullWidth` | `bool` | `false` | Stretches tab triggers evenly across the full container width when `true`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FluidTabItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique stable identifier for the tab and its `Key`. |
| `Label` | `string` | `—` | Visible text label displayed inside the tab button. |
| `Content` | `Node?` | `null` | Optional panel content rendered inside `ArcBlurSwap` when this tab is active. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered at `14px` before the label. |
| `Badge` | `string?` | `null` | Optional trailing pill badge text (for example `"Live"` or `"3"`). |
| `Disabled` | `bool` | `false` | Prevents selection and skips the tab during keyboard arrow navigation. |

### `FluidTabVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pill` | `0` | Rounded muted track with an elevated gliding pill capsule behind the active tab. |
| `Underline` | `1` | Bottom-bordered tab strip with a `2px` gliding accent underline beneath the active tab. |

## Related

- [Tabs](/arc/tabs): Composable `TabsList` / `TabsTrigger` / `TabsContent` tab container with `ForceMount` support.
- [Segmented control](/arc/segmented-control): Compact inline value switcher without content panels.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](/arc/pagination): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Mega menu morph](/arc/mega-menu-morph): Top navigation bar with gliding highlight pill and a shared morphing viewport.

## Source

- `src/AwA.Arc.Primitives/Navigation/FluidTabControl.cs`
- NuGet package: `AwAUI.Arc`
