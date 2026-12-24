---
title: "Dropdown menu"
summary: "Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions."
---

<Demo name="Actions" />

## When to use

`DropdownMenu` — Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.

- Use when you need elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.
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

<div class="flex flex-wrap items-center gap-3">
    <DropdownMenu Trigger="@actionsTrigger" Items="@actionsItems" />
    <DropdownMenu Trigger="@shareTrigger" Items="@shareItems" />
</div>

@code {
    Node actionsTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Actions"],
    };

    IReadOnlyList<ArcMenuItem> actionsItems =>
    [
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
```

## Examples

### Placement & Alignment

Configure Side and Align to anchor menus cleanly near toolbar edges.

<Demo name="Placement & Alignment" />

## Anatomy and states

Group destructive commands beneath an ArcMenuItem.Separator() and set Danger = true so they stand apart visually.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.
- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `DropdownMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Align` | `PopperAlign` | `PopperAlign.Start` | Alignment along the trigger cross-axis. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Side` | `Side` | `Side.Bottom` | Preferred edge relative to the trigger before collision flipping. |
| `SideOffset` | `float` | `6f` | Distance in pixels between trigger and menu surface. |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | Menu items and separators rendered inside the floating surface. |
| `Trigger` | `Node?` | `null` | Anchor element that toggles the menu when clicked. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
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

- [Context menu](/arc/context-menu): Right-click contextual action surface anchored cleanly to the pointer position.
- [User menu](/arc/user-menu): Compact avatar trigger with presence dot, account header block and profile actions.
- [Radial menu](/arc/radial-menu): Circular pie command menu with self-drawn sector plate and keyboard navigation.

## Source

- `src/AwA.Arc.Primitives/Menus/DropdownMenu.cs`
- NuGet package: `AwAUI.Arc`
