---
title: "Docs sidebar"
summary: "A documentation sidebar with a version switcher, search that narrows the pages, sections and pages that fold open, and the current page marked and scrolled into view."
---

<Demo name="Docs sidebar" />

## When to use

`DocsSidebar` — A documentation sidebar with a version switcher, search that narrows the pages, sections and pages that fold open, and the current page marked and scrolled into view.

- Use when you need a documentation sidebar with a version switcher, search that narrows the pages, sections and pages that fold open, and the current page marked and scrolled into view.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.App` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-current`, `aria-expanded`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `DocsSidebar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Sections` | `IReadOnlyList<DocsSection>` | `3 items` | Collection or structured sections data consumed by the component. |
| `Versions` | `IReadOnlyList<string>` | `4 items` | Collection or structured versions data consumed by the component. |
| `ActivePageChanged` | `Action<string>?` | `null` | Invoked after active page changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockNavItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Section` | `string?` | `—` | Text data supplied by the consuming application. |
| `Children` | `IReadOnlyList<BlockNavItem>?` | `—` | Collection data supplied by the consuming application. |

### `DocsSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Pages` | `IReadOnlyList<BlockNavItem>` | `—` | Collection data supplied by the consuming application. |

## Related

- [Sidebar](/arc/sidebar): Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.
- [Page header](/arc/page-header): A project page header that folds into a compact bar as you scroll, with tabs whose counts roll.
- [Command palette](/arc/command-palette): A complete keyboard driven action surface with search, grouped results, and shortcuts.
- [Notification center](/arc/notification-center): A home for updates with read state, grouped information, and animated disclosure.
- [Selection toolbar](/arc/selection-toolbar): A floating bar that rises over a list or table while items are selected, with the count, select all, bulk actions and a way to clear the selection.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/DocsSidebar.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
