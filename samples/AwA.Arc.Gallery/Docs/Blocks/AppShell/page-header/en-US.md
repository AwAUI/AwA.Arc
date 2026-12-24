---
title: "Page header"
summary: "A project page header that folds into a compact bar as you scroll, with tabs whose counts roll."
---

<Demo name="Page header" />

## When to use

`PageHeader` — A project page header that folds into a compact bar as you scroll, with tabs whose counts roll.

- Use when you need a project page header that folds into a compact bar as you scroll, with tabs whose counts roll.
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

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `PageHeader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Cross-platform UI primitives, tokens, and application blocks for AwAUI."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Arc Design System"` | Primary title displayed by the component. |
| `Breadcrumbs` | `IReadOnlyList<string>` | `3 items` | Collection or structured breadcrumbs data consumed by the component. |
| `SectionTabs` | `IReadOnlyList<HeaderTab>` | `5 items` | Collection or structured section tabs data consumed by the component. |
| `TabChanged` | `Action<string>?` | `null` | Invoked after tab changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `HeaderTab` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Sidebar](/arc/sidebar): Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.
- [Command palette](/arc/command-palette): A complete keyboard driven action surface with search, grouped results, and shortcuts.
- [Notification center](/arc/notification-center): A home for updates with read state, grouped information, and animated disclosure.
- [Selection toolbar](/arc/selection-toolbar): A floating bar that rises over a list or table while items are selected, with the count, select all, bulk actions and a way to clear the selection.
- [Empty states](/arc/empty-states): Four empty states in one illustration whose shapes morph between scenes as you switch tabs.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/PageHeader.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
