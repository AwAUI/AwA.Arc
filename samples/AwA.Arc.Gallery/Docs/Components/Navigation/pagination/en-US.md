---
title: "Pagination"
summary: "Smart page selector with ellipsis collapsing and prev/next navigation."
---

<Demo name="Default" />

## When to use

`Pagination` — Smart page selector with ellipsis collapsing and prev/next navigation.

- Use when you need smart page selector with ellipsis collapsing and prev/next navigation.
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

<Pagination Page="@_page.Value"
            TotalPages="12"
            SiblingCount="1"
            PageChanged="next => _page.Value = next" />

@code {
    readonly State<int> _page = new(3);
}
```

## Examples

### Boundary Pages

Increase SiblingCount to reveal more neighboring page numbers around the active page.

<Demo name="Boundary Pages" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Accessibility and keyboard

- **ARIA attributes**: `aria-current`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Pagination`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultPage` | `int` | `1` | Controls the default page setting. |
| `Page` | `int?` | `null` | Controls the page setting. |
| `SiblingCount` | `int` | `1` | Number of page buttons shown on each side of the active page. |
| `TotalPages` | `int` | `1` | Total number of available pages (clamped to >= 1). |
| `PageChanged` | `Action<int>?` | `null` | Callback raised when a different page is selected. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the nav container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Tabs](/arc/tabs): Pill and Line tab strips coordinating active triggers and tab panels.
- [Fluid tab control](/arc/fluid-tab-control): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path trail with chevron separators and current-page emphasis.
- [Mega menu morph](/arc/mega-menu-morph): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source

- `src/AwA.Arc.Primitives/Navigation/Pagination.cs`
- NuGet package: `AwAUI.Arc`
