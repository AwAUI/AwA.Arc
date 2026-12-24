---
title: "Breadcrumb"
summary: "Hierarchical navigation trail showing the path from a root area to the current page, with chevron or custom separators."
---

<Demo name="Default" />

## When to use

`Breadcrumb` shows the path from the root of an area down to the page the user is viewing, such as Workspace, Design System, and Navigation. It sits above the page heading to answer "where am I?" and give one-click navigation back up the hierarchy. In desktop or single-page applications it can also represent an in-app path such as folder levels, where clicking an ancestor segment updates the view state via `OnClick`.

- **Admin console billing and account trees**: showing `Workspace > Billing > Invoices > inv_2026_0412` clarifies scope immediately and lets an operator jump back to any parent listing.
- **File browsers and asset libraries**: mapping nested folders (`src > AwA.Arc > Navigation > Breadcrumb.cs`) where each ancestor segment pops back to that directory.
- **Deep settings hierarchies**: giving users arriving from search or deep links a clear path back to `Organization > Security > Single sign-on`.
- **Incident and resource detail views**: surfacing ownership context (`Platform > Incidents > INC-2026-114`) when identifiers appear across multiple teams.

## When not to use

- **Browsing an expandable tree of sibling nodes**: use [Tree view](/arc/tree-view), which keeps sibling branches visible and expandable in place.
- **Switching between peer views of the same object** (such as Overview, Activity, and Settings): use [Tabs](/arc/tabs) or [Fluid tab control](/arc/fluid-tab-control).
- **Stepping through pages of a collection**: use [Pagination](/arc/pagination), which tracks total pages and current page index.
- **Sequential multi-step workflows** (such as Shipping, Payment, and Review): use [Stepper](/arc/stepper) to show ordered completion progress.
- **Picking a single value inside a form**: use [Select](/arc/select) or [Combobox](/arc/combobox).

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

<Breadcrumb Items="@trail" />

@code {
    IReadOnlyList<BreadcrumbItem> trail =>
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ];
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var breadcrumb = new Breadcrumb
{
    Items =
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ],
};
```

### Anatomy

1. **Navigation landmark** (`role="navigation"`): wraps an ordered semantic list (`role="list"`) with `flex-wrap` layout and `6px` (`gap-1.5`) spacing; `aria-label` defaults to `"Breadcrumb"` and can be overridden via `Rest`.
2. **Separator** (`data-slot="arc-breadcrumb-separator"`): renders `ArcIcons.ChevronRight` (`size-3.5`) by default in muted color with `aria-hidden="true"` before every segment except the first.
3. **Interactive ancestor segment** (`data-slot="arc-breadcrumb-link"`): rendered when `IsCurrent` is `false` and either `OnClick` or `Href` is provided. Emits a `Role.Link` (when `Href` is set) or `Role.Button` element with hover color transition and `focus-visible:ring-2`.
4. **Static non-current segment** (`data-slot="arc-breadcrumb-label"`): rendered as plain text when neither `OnClick` nor `Href` is provided (useful for non-clickable grouping segments).
5. **Current segment** (`data-slot="arc-breadcrumb-current"`): rendered when `IsCurrent` is `true` using `font-semibold text-foreground` and `aria-current="page"` so the active page is emphasized without acting as a self-link.

### Linking vs. in-app callbacks

Each `BreadcrumbItem` supports both `Href` and `OnClick`:

- Provide `OnClick` for in-app view navigation without leaving the current window or route.
- Provide `Href` (and optionally `OnClick`) when the segment represents a URL destination; `Breadcrumb` applies `Role.Link` and forwards the `href` attribute.
- Omit both to render a plain text label (`Span`) for structural group segments.

### Wrapping and long paths

The internal list uses `flex-wrap`, so long trails wrap cleanly across lines inside narrow containers without overflowing horizontally. Keep segment labels concise (1–2 words) and align the final `IsCurrent: true` label with the page heading below it.

## Examples

### Custom Separator

Supply any `Node` to `Separator` (such as a `/` text glyph or a custom icon) to replace the default chevron divider.

<Demo name="Custom Separator" />

```xml
@using AwA.Arc

<Breadcrumb Separator="@slash" Items="@pathItems" />

@code {
    Node slash => new Text("/") { Class = "px-0.5 text-muted" };
    IReadOnlyList<BreadcrumbItem> pathItems =>
    [
        new BreadcrumbItem("src", OnClick: OpenSrc),
        new BreadcrumbItem("AwA.Arc", OnClick: OpenArc),
        new BreadcrumbItem("Navigation", OnClick: OpenNav),
        new BreadcrumbItem("Breadcrumb.cs", IsCurrent: true),
    ];
}
```

## Motion

`Breadcrumb` keeps transitions lightweight and distraction-free: interactive segments apply a color transition (`transition-colors`) on hover and focus without layout-shifting transforms, ensuring rapid back-navigation stays immediate across all `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **Semantic landmark & list**: the root element carries `role="navigation"` (`aria-label="Breadcrumb"` by default, customizable via `Rest`) wrapping `role="list"` and `role="listitem"` entries.
- **Current-page state**: segments with `IsCurrent = true` expose `aria-current="page"` as non-interactive text so screen readers announce the active location and keyboard focus skips redundant self-links.
- **Hidden separators**: divider elements carry `role="presentation"` and `aria-hidden="true"` so assistive technology reads only the path segments.
- **Custom landmark labels**: when a page contains more than one navigation landmark, pass `aria-label` through `Rest` (for example `aria-label="Folder path"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between interactive ancestor segments; static and current segments are skipped. |
| `Enter` / `Space` | Activates the focused segment and invokes its `OnClick` callback (when not `DefaultPrevented`). |

## API reference

Public properties and callbacks on `Breadcrumb`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<BreadcrumbItem>?` | `null` | Ordered trail segments specifying `Label`, `Href`, `OnClick`, and `IsCurrent`. |
| `Separator` | `Node?` | `ChevronRight` | Optional custom divider node rendered between consecutive segments. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root navigation container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element (such as a custom `aria-label`). |

## Supporting types

### `BreadcrumbItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `""` | Display text rendered for the trail segment. |
| `Href` | `string?` | `null` | Optional destination URL; when non-empty, renders the segment with `Role.Link` and an `href` attribute. |
| `OnClick` | `Action?` | `null` | Callback invoked when an interactive non-current segment is clicked or activated via keyboard. |
| `IsCurrent` | `bool` | `false` | Marks the segment as the active page with bold foreground styling and `aria-current="page"`. |

## Related

- [Tabs](/arc/tabs): Pill and Line tab strips coordinating active triggers and tab panels.
- [Fluid tab control](/arc/fluid-tab-control): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Pagination](/arc/pagination): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Page header](/arc/page-header): Standard page header block pairing a breadcrumb trail with title and actions.
- [Tree view](/arc/tree-view): Expandable hierarchical tree for browsing multi-level structures.

## Source

- `src/AwA.Arc.Primitives/Navigation/Breadcrumb.cs`
- NuGet package: `AwAUI.Arc`
