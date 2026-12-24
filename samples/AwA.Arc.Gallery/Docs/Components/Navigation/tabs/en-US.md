---
title: "Tabs"
summary: "Pill and Line tab strips coordinating active triggers and tab panels."
---

<Demo name="Default" />

## When to use

`Tabs` — Pill and Line tab strips coordinating active triggers and tab panels.

- Use to switch between a small number of peer panels within the same page or card.
- **Section switching inside a page**: split settings, detail views, or analytics reports into scannable tabs without losing context.
- **Hierarchy and orientation**: show the user's current path inside nested folders, catalogs, or documentation trees.
- **Paged collections**: navigate large query results cleanly with predictable page controls and compact ellipsis.

## When not to use

- Use navigation components for moving between different pages, and accordion for independently expandable stacked sections.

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

<Tabs DefaultValue="overview" Variant="@TabsVariant.Pill" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="overview" Icon="@ArcIcons.LayoutGrid">Overview</TabsTrigger>
        <TabsTrigger Value="activity" Icon="@ArcIcons.Activity">Activity</TabsTrigger>
        <TabsTrigger Value="settings" Icon="@ArcIcons.Settings">Settings</TabsTrigger>
    </TabsList>
    <TabsContent Value="overview">
        <text>Revenue is up 12% this quarter.</text>
    </TabsContent>
    <TabsContent Value="activity">
        <text>Maya merged "Billing v2" · 2h ago</text>
    </TabsContent>
    <TabsContent Value="settings">
        <text>Workspace name, members and billing live here.</text>
    </TabsContent>
</Tabs>
```

## Examples

### Line Variant

Minimal bottom-bordered tab strip with a gliding accent underline indicator for page-level sections.

<Demo name="Line Variant" />

## Anatomy and states

### Interaction states

- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-sm`, `--arc-foreground`, `--arc-radius-control`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-controls`, `aria-hidden`, `aria-labelledby`, `aria-orientation`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Tabs`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | Initial value used before the host application or user changes it. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Variant` | `TabsVariant` | `TabsVariant.Pill` | Visual style of the tab strip (Pill or Line). |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired whenever the active tab changes. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TabsVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pill` | `0` | Segmented pill container with elevated active trigger. |
| `Line` | `1` | Minimal bottom-bordered tab strip with accent underline. |

## Related

- [Fluid tab control](/arc/fluid-tab-control): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](/arc/pagination): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Mega menu morph](/arc/mega-menu-morph): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source

- `src/AwA.Arc.Primitives/Navigation/Tabs.cs`
- NuGet package: `AwAUI.Arc`
