---
title: "Settings command"
summary: "Find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard."
---

<Demo name="Settings command" />

## When to use

`SettingsCommand` — Find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard.

- Use when you need find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard.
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

- Find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SettingsCommand`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Settings page](/arc/settings-page): A full settings page: section navigation with an account card, the chosen section beside it, and a save bar for unsaved changes.
- [Security settings](/arc/security-settings): A security checkup, password change, two-step verification and signed-in sessions, each handled in place.
- [Billing overview](/arc/billing-overview): The current plan, next charge, payment method and invoice history on one page, with the actions next to each.
- [Usage billing](/arc/usage-billing): A metered billing period: spend so far, a projected total, daily spend, overage per meter and a spending limit.
- [Cancel flow](/arc/cancel-flow): A considerate cancellation: ask why, offer a fitting alternative, show what ends, hold to confirm, and allow a quick return.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SettingsCommand.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
