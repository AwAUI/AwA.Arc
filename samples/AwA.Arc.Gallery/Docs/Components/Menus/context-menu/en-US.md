---
title: "Context menu"
summary: "Right-click contextual action surface anchored cleanly to the pointer position."
---

<Demo name="File Tiles" />

## When to use

A context menu keeps secondary actions for a single object tucked behind a secondary-click gesture so the primary surface stays uncluttered. A file tile, a dashboard card, or a table row presents its content at rest, and the menu appears directly at the pointer when someone right-clicks (or uses Control+click on macOS).

- **Files and assets in a shared library**: offer Copy link, Rename, Move to folder, and Delete file on a file tile while keeping upload and creation buttons in the main toolbar.
- **Cards in an analytics dashboard**: attach Duplicate chart, Export CSV, and Remove from dashboard to a metric card without placing an overflow button on every card.
- **Records in a billing or order console**: provide Copy invoice ID, Resend receipt, and Void invoice on list rows where a primary click opens the record details.
- **Developer and log inspection tools**: expose Copy value, Copy path, and Filter by key on JSON nodes or log entries where actions target the inspected item.

## When not to use

- **Actions that people must discover without guessing a gesture**: use [Dropdown menu](/arc/dropdown-menu) with a visible button trigger so keyboard and touch users see the menu entry point immediately.
- **Touch-first rows that reveal actions by swiping**: use [Swipe actions](/arc/swipe-actions), which matches mobile list interaction conventions.
- **One default action paired with secondary alternatives**: use [Split button](/arc/split-button) so the main command remains a single primary click away.
- **Account profile and session controls**: use [User menu](/arc/user-menu), which pairs an avatar trigger with an identity header.
- **Choosing a value for a form field**: use [Select](/arc/select), [Combobox](/arc/combobox), or [Radio group](/arc/radio-group) instead of a command menu.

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

Wrap any interactive target region inside `<ContextMenu>` and supply `Items` as a list of `ArcMenuItem` records.

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<ContextMenu Items="@fileActions">
    <div class="flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4 shadow-resting cursor-context-menu">
        <text class="text-sm font-medium text-foreground">Q3 report.pdf</text>
        <text class="text-xs text-muted">PDF · 2.4 MB — right-click</text>
    </div>
</ContextMenu>

@code {
    IReadOnlyList<ArcMenuItem> fileActions =>
    [
        new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        ArcMenuItem.Separator("report-sep"),
        new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
```

### C# composition

```csharp
new ContextMenu
{
    Items =
    [
        new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("share", "Share", Icon: ArcIcons.Share2, IsEnabled: false),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
    Children = [fileTile],
};
```

### Anatomy

1. **Target region** (`Children`): rendered inside a `select-none` wrapper (`data-slot="arc-context-menu-trigger"`). Give the target a visible border, surface fill, or corner radius so users see the clickable bounds.
2. **Virtual pointer anchor**: secondary clicks record a zero-size `Rect` at the pointer coordinates (`e.Position.X`, `e.Position.Y`) and pass it to `PopperAnchor`, opening the surface at the exact click point.
3. **Raised menu surface**: shared floating panel (`min-w-[13rem]`, `rounded-panel`, `bg-surface-raised`, `shadow-floating`) with `Role.Menu` and automatic collision flipping (`CollisionPadding = 8`).
4. **Menu items and glider highlight**: each `ArcMenuItem` renders a `36px`-tall row with an optional `16px` icon, truncated label, and right-aligned shortcut hint. A shared gliding highlight tracks the hovered or focused row.
5. **Separators and danger rows**: `ArcMenuItem.Separator()` renders a `1px` `bg-border-subtle` divider; setting `Danger: true` styles the row and its highlight in `text-danger`.

### Interaction states and controlled mode

- **Uncontrolled**: leave `Open` as `null` and optionally set `DefaultOpen = true` for initial open state.
- **Controlled**: bind `Open` and `OpenChanged` to synchronize visibility with view state, or dismiss programmatically by setting `Open = false`.
- **Disabled items**: pass `IsEnabled: false` on an `ArcMenuItem` to dim the row (`opacity-45`) and prevent pointer highlight and activation.
- **Right-click while already open**: secondary-clicking a new location inside the target updates the pointer anchor coordinates immediately so the menu repositions cleanly.

### Content guidelines and best practices

- Keep context menus to **3–7 rows**; move larger command sets into a visible [Dropdown menu](/arc/dropdown-menu) or toolbar.
- Write each label as a concise **verb + object** in sentence case (for example, `"Copy link"`, `"Move to trash"`), and place shortcut hints in `Shortcut` rather than inside `Label`.
- Place destructive commands at the bottom beneath `ArcMenuItem.Separator()` with `Danger: true`, naming the object being removed (`"Delete file"`, not `"Delete"`).
- Because right-click menus are not immediately visible, always expose critical commands through a visible button or documented keyboard shortcut as well.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the menu surface, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-muted`, `--arc-secondary`, `--arc-surface`, `--arc-surface-raised`.

## Motion

- Honors `ArcThemeManager.MotionLevel`:
  - **Full**: the menu surface enters with `animate-arc-menu-in` and exits with `animate-arc-menu-out`, item rows stagger in by `35 ms` up to the fifth item, and the row highlight glides smoothly across items.
  - **Reduced**: falls back to short crossfades without spatial scale or stagger travel.
  - **Off**: opens, highlights, and dismisses immediately.

## Accessibility and keyboard

- **ARIA attributes**: the target carries `aria-haspopup="menu"`, `aria-expanded="true"|"false"`, and `data-state="open"|"closed"`. The floating panel uses `Role.Menu`, rows use `Role.MenuItem`, and separators use `Role.Separator`.
- **Modal focus scope**: while open, `FocusScope` loops keyboard navigation inside the menu (`Tab` / `Arrow` navigation across enabled items), and `DismissableLayer` closes the menu on `Escape` or outside pointer interaction.
- Because `Danger` rows rely on danger tinting visually, ensure `Label` explicitly states the destructive consequence.

## API reference

Public properties and callbacks on `ContextMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | Contextual commands and separators shown inside the floating menu surface. |
| `Children` | `NodeList?` | `null` | Interactive target region that listens for secondary click (right-click or `Ctrl+click`). |
| `Open` | `bool?` | `null` | Controlled open state; combine with `OpenChanged` for synchronized state. |
| `DefaultOpen` | `bool` | `false` | Initial open state when `Open` is uncontrolled (`null`). |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked whenever the menu opens or closes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the floating menu surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered menu surface element. |

## Supporting types

### `ArcMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | Optional stable key used for item reconciliation. |
| `Label` | `string` | `""` | Command label displayed in the menu row and truncated if wider than the surface. |
| `Shortcut` | `string?` | `null` | Optional keyboard shortcut hint rendered at the trailing edge (for example, `"⌘C"`). |
| `Icon` | `SvgDocument?` | `null` | Optional leading `16px` Lucide glyph rendered before the label. |
| `Danger` | `bool` | `false` | Applies danger text and highlight styling for destructive commands. |
| `IsSeparator` | `bool` | `false` | When `true`, renders a horizontal `1px` divider instead of an interactive row (use `ArcMenuItem.Separator()`). |
| `IsEnabled` | `bool` | `true` | Controls whether the item can be highlighted and activated (`false` dims and disables the row). |
| `OnClick` | `Action?` | `null` | Callback invoked after the menu closes when the enabled item is activated. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Elevated Arc menu surface anchored to a visible button trigger.
- [User menu](/arc/user-menu): Compact avatar trigger with presence dot, account header block, and profile actions.
- [Radial menu](/arc/radial-menu): Circular pie command menu with self-drawn sector plate and marking gestures.
- [Split button](/arc/split-button): Primary action button paired with a secondary dropdown menu.

## Source

- `src/AwA.Arc.Primitives/Menus/ContextMenu.cs`
- NuGet package: `AwAUI.Arc`
