---
title: "Fluid tab control"
summary: "Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation."
---

<Demo name="Playground" />

## When to use

`FluidTabControl` — Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.

- Use when you need fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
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

## Examples

### Full-width underline tabs

Use FluidTabVariant.Underline with FullWidth = true inside settings sheets and modal drawers.

<Demo name="Full-width underline tabs" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- Fluid tab strip and panel host with a true gliding active indicator capsule/underline (zero post-mount VDOM rebuilds on glide updates), blur-swapped tab content, and full keyboard arrow/Home/End navigation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- Fluid tab strip and panel host with a true gliding active indicator capsule/underline (zero post-mount VDOM rebuilds on glide updates), blur-swapped tab content, and full keyboard arrow/Home/End navigation.
- **ARIA attributes**: `aria-hidden`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `FluidTabControl`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | Controlled active tab identifier. |
| `DefaultActiveId` | `string?` | `null` | Initial uncontrolled active tab identifier. |
| `FullWidth` | `bool` | `false` | Stretches tabs equally across the header width. |
| `Variant` | `FluidTabVariant` | `Pill` | Pill or Underline indicator styling. |
| `Items` | `IReadOnlyList<FluidTabItem>` | `[]` | Tab headers, icons, badges, disabled state, and panel content. |
| `ActiveIdChanged` | `Action<string>?` | `null` | Invoked whenever the active tab changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FluidTabItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Content` | `Node?` | `—` | Structured data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `FluidTabVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pill` | `0` |  |
| `Underline` | `1` |  |

## Related

- [Tabs](/arc/tabs): Pill and Line tab strips coordinating active triggers and tab panels.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](/arc/pagination): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Mega menu morph](/arc/mega-menu-morph): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source

- `src/AwA.Arc.Primitives/Navigation/FluidTabControl.cs`
- NuGet package: `AwAUI.Arc`
