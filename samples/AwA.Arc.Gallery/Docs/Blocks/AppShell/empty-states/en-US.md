---
title: "Empty states"
summary: "Four empty states in one illustration whose shapes morph between scenes as you switch tabs."
---

<Demo name="Empty states" />

## When to use

`EmptyStates` — Four empty states in one illustration whose shapes morph between scenes as you switch tabs.

- Use when you need four empty states in one illustration whose shapes morph between scenes as you switch tabs.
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

- Four empty states in one illustration whose shapes morph between scenes as you switch tabs.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `EmptyStates`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenes` | `IReadOnlyList<EmptyScene>` | `4 items` | Collection or structured scenes data consumed by the component. |
| `OnSceneAction` | `Action<string, string>?` | `null` | Invoked when the scene action event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` |  |
| `Accent` | `1` |  |
| `Success` | `2` |  |
| `Warning` | `3` |  |
| `Danger` | `4` |  |

### `EmptyScene` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `TabLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `PrimaryAction` | `string` | `—` | Text data supplied by the consuming application. |
| `SecondaryAction` | `string` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument` | `—` | Structured data supplied by the consuming application. |
| `Tone` | `BlockStatusTone` | `—` | Structured data supplied by the consuming application. |
| `BadgeText` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Sidebar](/arc/sidebar): Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key.
- [Page header](/arc/page-header): A project page header that folds into a compact bar as you scroll, with tabs whose counts roll.
- [Command palette](/arc/command-palette): A complete keyboard driven action surface with search, grouped results, and shortcuts.
- [Notification center](/arc/notification-center): A home for updates with read state, grouped information, and animated disclosure.
- [Selection toolbar](/arc/selection-toolbar): A floating bar that rises over a list or table while items are selected, with the count, select all, bulk actions and a way to clear the selection.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/EmptyStates.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
