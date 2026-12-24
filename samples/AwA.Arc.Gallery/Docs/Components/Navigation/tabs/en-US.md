---
title: "Tabs"
summary: "Composable tab container with Pill and Line variants, gliding active indicator, directional panel transitions, and ForceMount support."
---

<Demo name="Default" />

## When to use

`Tabs` splits a screen or card into peer views of the same object—such as Overview, Activity, and Settings on a customer record or project workspace. The tab strip stays anchored above the panel while users switch between views one at a time, preserving their broader page context.

- **CRM and customer detail pages**: separate Overview, Orders, Invoices, and Notes beneath a persistent account header so users switch views without losing the record header.
- **Workspace and project settings**: organize peer panels (General, Members, Billing) where none of the views represent sequential steps.
- **State-filtered views of one dataset**: group All, Open, Overdue, and Paid views over a shared resource list.
- **Composable custom triggers and panels**: when you want explicit `<TabsList>`, `<TabsTrigger>`, and `<TabsContent>` markup or need `ForceMount` to preserve form state inside hidden panels.

## When not to use

- **Compact value selection without separate content panels** (such as Day / Week / Month): use [Segmented control](/arc/segmented-control).
- **Single-data-driven `Items` collection with BlurSwap panels**: use [Fluid tab control](/arc/fluid-tab-control) when you want icons, badges, and content driven from one `FluidTabItem` list with arrow-key navigation built in.
- **Stacked sections read together or expanded in place**: use [Accordion](/arc/accordion).
- **Stepping through pages of a collection**: use [Pagination](/arc/pagination).
- **Sequential checkout or onboarding steps**: use [Stepper](/arc/stepper).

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

<Tabs DefaultValue="overview" Variant="@TabsVariant.Pill" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="overview" Icon="@ArcIcons.LayoutGrid">Overview</TabsTrigger>
        <TabsTrigger Value="activity" Icon="@ArcIcons.Activity">Activity</TabsTrigger>
        <TabsTrigger Value="settings" Icon="@ArcIcons.Settings">Settings</TabsTrigger>
        <TabsTrigger Value="archived" Disabled="true">Archived</TabsTrigger>
    </TabsList>
    <TabsContent Value="overview">
        <text>Revenue is up 12% this quarter. Three new regions went live and churn held steady.</text>
    </TabsContent>
    <TabsContent Value="activity">
        <text>Maya merged "Billing v2" · 2h ago</text>
    </TabsContent>
    <TabsContent Value="settings">
        <Switch Label="Email digests" DefaultChecked="true" />
    </TabsContent>
</Tabs>
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var tabs = new Tabs
{
    DefaultValue = "overview",
    Variant = TabsVariant.Pill,
    Children =
    [
        new TabsList
        {
            Children =
            [
                new TabsTrigger { Value = "overview", Icon = ArcIcons.LayoutGrid, Children = ["Overview"] },
                new TabsTrigger { Value = "activity", Icon = ArcIcons.Activity, Children = ["Activity"] },
                new TabsTrigger { Value = "settings", Icon = ArcIcons.Settings, Children = ["Settings"] },
                new TabsTrigger { Value = "archived", Disabled = true, Children = ["Archived"] },
            ],
        },
        new TabsContent { Value = "overview", Children = [new Text("Revenue is up 12% this quarter.")] },
        new TabsContent { Value = "activity", Children = [new Text("Maya merged Billing v2 · 2h ago")] },
        new TabsContent { Value = "settings", Children = [new Switch { Label = "Email digests", DefaultChecked = true }] },
    ],
};
```

### Anatomy

1. **`Tabs`** (`data-slot="arc-tabs"`): root container managing active state (`Value` / `DefaultValue` / `ValueChanged`), trigger registration order, and travel direction (`prev` / `next`), exposing `Tabs.Scope` to descendants.
2. **`TabsList`** (`data-slot="arc-tabs-list"`, `role="tablist"`, `aria-orientation="horizontal"`): horizontal bar containing triggers and a sliding active indicator (`data-slot="arc-tabs-indicator"`, `aria-hidden="true"`) positioned via `ArcLayoutWatch` and `SetStyleOverrides`.
3. **`TabsTrigger`** (`data-slot="arc-tabs-trigger"`, `role="tab"`): button rendering an optional `16px` leading `Icon` and label `Children`. Exposes `aria-selected`, `aria-controls`, and `data-state="active"|"inactive"`.
4. **`TabsContent`** (`data-slot="arc-tabs-content"`, `role="tabpanel"`): panel matched by `Value` with `aria-labelledby` pointing to its trigger and `TabIndex = 0` when active.

### Controlled state & `ForceMount`

- **Controlled / Uncontrolled**: bind `Value` and `ValueChanged` when a view model or route owns the active tab; set `DefaultValue` for self-managed state.
- **Preserving inactive panels**: set `ForceMount="true"` on a `TabsContent` when switching tabs should hide the panel (`display: none` and `aria-hidden="true"`) rather than unmounting child inputs or scroll state.

## Examples

### Line Variant

Use `TabsVariant.Line` for a minimal bottom-bordered tab strip with a gliding foreground underline indicator suited to page-level sections.

<Demo name="Line Variant" />

```xml
@using AwA.Arc

<Tabs DefaultValue="tokens" Variant="@TabsVariant.Line" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="tokens">Tokens</TabsTrigger>
        <TabsTrigger Value="motion">Motion</TabsTrigger>
        <TabsTrigger Value="legacy" Disabled="true">Deprecated</TabsTrigger>
    </TabsList>
    <TabsContent Value="tokens">
        <text>Semantic OKLCH ramps adapt automatically between light and dark appearances.</text>
    </TabsContent>
    <TabsContent Value="motion">
        <text>Physical spring presets respect ArcMotionLevel (Full, Reduced, Off).</text>
    </TabsContent>
</Tabs>
```

## Motion

- **Gliding indicator**: `TabsList` measures the active `TabsTrigger` bounding box with `ArcLayoutWatch` and updates the indicator pill or underline via `SetStyleOverrides` (`translateX` and `width`) without rebuilding triggers.
- **Directional panel swap**: `Tabs` tracks trigger registration order to tag incoming panels with `data-direction="next"` or `"prev"`, playing `animate-arc-tab-next` / `animate-arc-tab-prev`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays directional panel motion and indicator glide, **Reduced** minimizes spatial movement, and **Off** switches immediately.

## Accessibility and keyboard

- **ARIA linkage**: `Tabs` generates stable per-instance IDs connecting each `TabsTrigger` (`aria-controls`) with its `TabsContent` (`aria-labelledby`), while `TabsList` exposes `role="tablist"` and `aria-orientation="horizontal"`.
- **Active & hidden panels**: active `TabsContent` receives `TabIndex = 0` so keyboard users can tab into the panel; inactive panels mounted with `ForceMount="true"` set `aria-hidden="true"` and `display: none`.
- **Icon-only triggers**: provide a descriptive `aria-label` via `Rest` whenever a `TabsTrigger` contains only an `Icon` without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across enabled `TabsTrigger` buttons and into the active `TabsContent` panel (`TabIndex = 0`). |
| `Enter` / `Space` | Activates the focused `TabsTrigger` (when not `Disabled`) and reveals its matching `TabsContent`. |

## API reference

Public properties and callbacks on `Tabs`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string?` | `null` | Controlled active tab identifier matching a `TabsTrigger.Value`. |
| `DefaultValue` | `string?` | `null` | Initial active tab identifier when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired with the newly selected tab `Value` when the active tab changes. |
| `Variant` | `TabsVariant` | `TabsVariant.Pill` | Visual style of the tab strip (`Pill` or `Line`). |
| `Children` | `NodeList?` | `null` | Child `TabsList` and `TabsContent` nodes inside the container. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TabsVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pill` | `0` | Segmented pill container with an elevated gliding surface pill behind the active trigger. |
| `Line` | `1` | Minimal bottom-bordered tab strip with a `2px` gliding underline beneath the active trigger. |

### `TabsList` (component)

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | Horizontal sequence of `TabsTrigger` buttons. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the `tablist` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the `tablist` element (such as `aria-label`). |

### `TabsTrigger` (component)

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Identifier linking this trigger to its matching `TabsContent`. |
| `Disabled` | `bool` | `false` | Disables click activation and applies `opacity-40` disabled styling. |
| `Icon` | `SvgDocument?` | `null` | Optional `16px` leading icon rendered before the trigger label. |
| `Children` | `NodeList?` | `null` | Trigger label or custom inline content. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the trigger button. |

### `TabsContent` (component)

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Identifier matching the `TabsTrigger.Value` that activates this panel. |
| `ForceMount` | `bool` | `false` | Keeps inactive panels mounted in the DOM hidden via `display: none` and `aria-hidden="true"`. |
| `Children` | `NodeList?` | `null` | Content rendered inside the tab panel. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the panel container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the panel element. |

## Related

- [Fluid tab control](/arc/fluid-tab-control): Data-driven pill/underline tabs with `BlurSwap` panels and arrow-key navigation.
- [Segmented control](/arc/segmented-control): Compact inline value switcher without content panels.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](/arc/pagination): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Accordion](/arc/accordion): Vertically stacked collapsible sections.

## Source

- `src/AwA.Arc.Primitives/Navigation/Tabs.cs`
- NuGet package: `AwAUI.Arc`
