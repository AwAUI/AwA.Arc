---
title: "Sidebar"
summary: "Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key."
---

<Demo name="Sidebar" />

## When to use

`Sidebar` — Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.

- Use when you need workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.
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

- Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.
- It springs to a 64px icon rail from the toggle or the `[` key, where counts become dots and rows get tooltips; nested pages open by height.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `Sidebar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Sections` | `IReadOnlyList<SidebarSection>` | `2 items` | Collection or structured sections data consumed by the component. |
| `Workspaces` | `IReadOnlyList<SelectOption>` | `3 items` | Collection or structured workspaces data consumed by the component. |
| `ItemSelected` | `Action<string>?` | `null` | Invoked when the item selected event occurs; inspect the delegate signature for its event payload. |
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

### `SelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `SidebarSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Items` | `IReadOnlyList<BlockNavItem>` | `—` | Collection data supplied by the consuming application. |

## Related

- [Page header](/arc/page-header): A project page header that folds into a compact bar as you scroll, with tabs whose counts roll.
- [Command palette](/arc/command-palette): A complete keyboard driven action surface with search, grouped results, and shortcuts.
- [Notification center](/arc/notification-center): A home for updates with read state, grouped information, and animated disclosure.
- [Selection toolbar](/arc/selection-toolbar): A floating bar that rises over a list or table while items are selected, with the count, select all, bulk actions and a way to clear the selection.
- [Empty states](/arc/empty-states): Four empty states in one illustration whose shapes morph between scenes as you switch tabs.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/Sidebar.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
