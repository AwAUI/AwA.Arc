---
title: "Breadcrumb"
summary: "Hierarchical path trail with chevron separators and current-page emphasis."
---

<Demo name="Default" />

## When to use

`Breadcrumb` — Hierarchical path trail with chevron separators and current-page emphasis.

- Use when you need hierarchical path trail with chevron separators and current-page emphasis.
- **Section switching inside a page**: split settings, detail views, or analytics reports into scannable tabs without losing context.
- **Hierarchy and orientation**: show the user's current path inside nested folders, catalogs, or documentation trees.
- **Paged collections**: navigate large query results cleanly with predictable page controls and compact ellipsis.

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

## Examples

### Custom Separator

Supply any Node to Separator to replace the default chevron glyph.

<Demo name="Custom Separator" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-current`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Breadcrumb`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<BreadcrumbItem>?` | `null` | Ordered trail segments with Label, Href, OnClick, and IsCurrent. |
| `Separator` | `Node?` | `ChevronRight` | Optional custom divider node rendered between segments. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the nav root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BreadcrumbItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `OnClick` | `Action?` | `—` | Callback invoked when the item is activated. |
| `IsCurrent` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Tabs](/arc/tabs): Pill and Line tab strips coordinating active triggers and tab panels.
- [Fluid tab control](/arc/fluid-tab-control): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Pagination](/arc/pagination): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Mega menu morph](/arc/mega-menu-morph): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source

- `src/AwA.Arc.Primitives/Navigation/Breadcrumb.cs`
- NuGet package: `AwAUI.Arc`
