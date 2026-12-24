---
title: "Context menu"
summary: "Right-click contextual action surface anchored cleanly to the pointer position."
---

<Demo name="File Tiles" />

## When to use

`ContextMenu` — Right-click contextual action surface anchored cleanly to the pointer position.

- Use when you need right-click contextual action surface anchored cleanly to the pointer position.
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

<ContextMenu Items="@fileActions">
    <div class="flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4">
        <text class="text-sm font-medium text-foreground">Q3 report.pdf</text>
        <text class="text-xs text-muted">PDF · 2.4 MB — right-click</text>
    </div>
</ContextMenu>

@code {
    IReadOnlyList<ArcMenuItem> fileActions =>
    [
        new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
```

## Anatomy and states

Always expose critical context-menu commands through a visible button or keyboard shortcut as well for discoverability.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Always expose critical context-menu commands through a visible button or keyboard shortcut as well for discoverability.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Right-click contextual action surface anchored cleanly to the pointer position.
- **Responsive**: Right-click (secondary pointer button) context menu anchored at the pointer position.

## API reference

Public properties and callbacks on `ContextMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `Open` | `bool?` | `null` | Optional controlled open state. |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | Contextual commands and separators shown on secondary click. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback raised whenever the context menu opens or dismisses. |
| `Children` | `NodeList?` | `null` | Interactive target region that listens for right-click / Ctrl+click. |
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
- [User menu](/arc/user-menu): Compact avatar trigger with presence dot, account header block and profile actions.
- [Radial menu](/arc/radial-menu): Circular pie command menu with self-drawn sector plate and keyboard navigation.

## Source

- `src/AwA.Arc.Primitives/Menus/ContextMenu.cs`
- NuGet package: `AwAUI.Arc`
