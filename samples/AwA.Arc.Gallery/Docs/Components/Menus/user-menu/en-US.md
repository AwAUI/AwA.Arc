---
title: "User menu"
summary: "Compact avatar trigger with presence dot, account header block and profile actions."
---

<Demo name="Top Bar" />

## When to use

`UserMenu` — Compact avatar trigger with presence dot, account header block and profile actions.

- Use when you need compact avatar trigger with presence dot, account header block and profile actions.
- **Overflow row actions**: keep data tables and cards calm by tucking secondary commands (duplicate, export, delete) into a menu.
- **Right-click workspace commands**: provide cursor-anchored contextual actions inside lists, canvases, and editors.
- **Account and workspace controls**: surface profile metadata, theme preferences, and sign-out actions behind a compact avatar trigger.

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

<UserMenu Name="Maya Lin"
          Email="maya@arc.design"
          StatusColor="bg-success"
          Items="@accountItems" />

@code {
    IReadOnlyList<ArcMenuItem> accountItems =>
    [
        new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator(),
        new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ];
}
```

## Examples

### Presence

Pass any semantic Tailwind background token or CSS color via StatusColor to reflect user availability.

<Demo name="Presence" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `UserMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Align` | `PopperAlign` | `PopperAlign.End` | Selects the align mode or option. |
| `Email` | `string?` | `null` | Secondary email line rendered inside the dropdown header. |
| `Initials` | `string?` | `null` | Optional explicit initials overriding automatic derivation from Name. |
| `Name` | `string` | `""` | Display name shown in the trigger pill and menu header. |
| `Side` | `Side` | `Side.Bottom` | Selects the side mode or option. |
| `StatusColor` | `string?` | `null` | Tailwind bg-* class or CSS color for the avatar presence dot. |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | Account actions rendered beneath the profile header. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Danger` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `—` | Callback invoked when the item is activated. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.
- [Context menu](/arc/context-menu): Right-click contextual action surface anchored cleanly to the pointer position.
- [Radial menu](/arc/radial-menu): Circular pie command menu with self-drawn sector plate and keyboard navigation.

## Source

- `src/AwA.Arc.Primitives/Menus/UserMenu.cs`
- NuGet package: `AwAUI.Arc`
