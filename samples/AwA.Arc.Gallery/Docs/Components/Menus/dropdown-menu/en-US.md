---
title: "Dropdown menu"
summary: "Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions."
---

<Demo name="Actions" />

## When to use

A dropdown menu tucks a compact group of commands behind a visible, labelled trigger button. Unlike a context menu, the trigger sits directly in the toolbar, header, or table row so users can discover available actions immediately, and choosing an item runs its callback and closes the floating surface.

- **Overflow row actions in a data table**: group Rename, Duplicate, Archive, and Delete behind a compact trigger on each row while keeping the table calm.
- **Page header secondary commands**: collect Export, Share, and Print in a single menu beside the primary call-to-action button.
- **Toolbar view and sort menus**: offer view options or export targets anchored cleanly to toolbar edges with `Side` and `Align`.
- **Share and collaboration menus**: combine Copy link, Email invite, disabled permissions rows, and Embed code with leading icons and shortcut hints.

## When not to use

- **One default action with a few alternatives**: use [Split button](/arc/split-button) so the primary action runs in a single click while secondary options stay in the attached menu.
- **Cursor-anchored actions without a visible button**: use [Context menu](/arc/context-menu) for right-click menus on cards, tiles, or canvas items.
- **Account profile, status, and sign-out controls**: use [User menu](/arc/user-menu), which pairs an avatar pill trigger with a profile summary header.
- **Form field value selection**: use [Select](/arc/select) or [Combobox](/arc/combobox) when the user is picking a value with validation state rather than invoking commands.
- **Always-visible exclusive options**: use [Segmented control](/arc/segmented-control) or [Button group](/arc/button-group) when two or three choices should remain visible side by side.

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

    Node shareTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Share"],
    };

    IReadOnlyList<ArcMenuItem> shareItems =>
    [
        new ArcMenuItem("link", "Copy link", "⇧⌘C", ArcIcons.Link, OnClick: CopyLink),
        new ArcMenuItem("pdf", "Export PDF", Icon: ArcIcons.Download, IsEnabled: false),
    ];
}
```

### C# composition

```csharp
new DropdownMenu
{
    Side = Side.Bottom,
    Align = PopperAlign.Start,
    SideOffset = 6f,
    Trigger = new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = [new Text("Actions")],
    },
    Items =
    [
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
};
```

## Examples

### Placement & Alignment

Configure `Side` (`Top`, `Bottom`, `Left`, `Right`) and `Align` (`Start`, `Center`, `End`) to anchor menus cleanly near toolbar edges or bottom bars. Automatic collision avoidance flips the surface if there is insufficient viewport space.

<Demo name="Placement & Alignment" />

```xml
@using AwA.Arc

<DropdownMenu Side="@Side.Top"
              Align="@PopperAlign.End"
              SideOffset="8f"
              Trigger="@moreTrigger"
              Items="@moreItems" />

@code {
    Node moreTrigger => new Button { Variant = ButtonVariant.Ghost, Children = ["More"] };
    IReadOnlyList<ArcMenuItem> moreItems =>
    [
        new ArcMenuItem("inspect", "Inspect tokens", Icon: ArcIcons.Code),
        new ArcMenuItem("export", "Export JSON", Icon: ArcIcons.Download),
    ];
}
```

## Anatomy and states

1. **Trigger** (`Trigger`): any AwAUI node (typically an Arc `Button` in `Secondary` or `Ghost` variant) wrapped by `Popover.Trigger` (`data-slot="arc-dropdown-trigger"`).
2. **Menu surface** (`data-slot="arc-menu-content"`): elevated `min-w-[13rem]` (`208px`) `rounded-panel` surface with `border-border`, `bg-surface-raised`, and `shadow-floating`.
3. **Gliding highlight**: a shared pill glider (`rounded-[20px]`) smoothly slides between hovered or focused rows instead of painting separate per-row hover boxes.
4. **Menu items**: `36px`-tall rows with an optional `16px` leading icon, truncated label, and right-aligned `Shortcut` hint.
5. **Separators and danger items**: `ArcMenuItem.Separator()` draws a `1px` `bg-border-subtle` rule; `Danger: true` tints both the row text/icon and the active highlight in `text-danger`.

### Interaction states and controlled mode

- **Uncontrolled / Controlled**: use `DefaultOpen` for initial state or bind `Open` + `OpenChanged` to drive disclosure from parent state.
- **Disabled items**: `IsEnabled: false` renders the row at `opacity-45` with pointer events disabled and skips hover highlight.
- **Trigger toggle safety**: clicking the trigger while open toggles the menu closed without immediately reopening via outside-click detection.

### Content guidelines and best practices

- Keep groups to **2–7 items**; larger sets of options belong in a searchable [Combobox](/arc/combobox) or dedicated settings view.
- Write commands in sentence case starting with a verb (`"Export JSON"`, `"Copy link"`), and name the target object in destructive rows (`"Delete project"` rather than `"Delete"`).
- Always give icon-only triggers (such as a `...` overflow button) a descriptive `aria-label` via `Rest` or `Attributes` on the trigger button.
- Group destructive items at the end beneath `ArcMenuItem.Separator()` with `Danger: true`.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the menu surface, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

Tokens referenced by this component: `--arc-accent`, `--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-muted`, `--arc-secondary`, `--arc-surface`, `--arc-surface-raised`.

## Motion

- Honors `ArcThemeManager.MotionLevel`:
  - **Full**: the floating panel enters and exits with `animate-arc-menu-in` / `animate-arc-menu-out`, rows stagger in by `35 ms` up to the fifth item, and the row glider tracks pointer or keyboard focus on a snappy spring.
  - **Reduced**: short opacity fades without scale or stagger offsets.
  - **Off**: immediate show, highlight, and dismiss.

## Accessibility and keyboard

- **ARIA attributes**: the floating surface sets `Role.Menu` and toggles `aria-hidden="true"` when closed; items render with `Role.MenuItem` (`data-danger="true"` for destructive items) and dividers render with `Role.Separator`.
- **Keyboard & dismissal**: `FocusScope` loops keyboard focus within the open menu, `Enter`/`Space` activates the focused item and closes the surface before invoking `OnClick`, and `Escape` or outside clicks dismiss via `DismissableLayer`.
- Provide a descriptive `aria-label` whenever the `Trigger` button uses an icon without visible text.

## API reference

Public properties and callbacks on `DropdownMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `Node?` | `null` | Anchor element that toggles the dropdown menu when activated. |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | Menu commands and separators rendered inside the floating surface. |
| `Side` | `Side` | `Side.Bottom` | Preferred edge relative to the trigger before viewport collision flipping. |
| `Align` | `PopperAlign` | `PopperAlign.Start` | Cross-axis alignment relative to the trigger (`Start`, `Center`, `End`). |
| `SideOffset` | `float` | `6f` | Distance in pixels between the trigger and the floating menu surface. |
| `Open` | `bool?` | `null` | Controlled open state; combine with `OpenChanged` for synchronized state. |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled (`Open == null`). |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked whenever the menu open state changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the menu surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the menu surface element. |

## Supporting types

### `ArcMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | Optional stable key for item reconciliation. |
| `Label` | `string` | `""` | Command label shown in the menu row. |
| `Shortcut` | `string?` | `null` | Optional keyboard shortcut hint displayed at the trailing edge. |
| `Icon` | `SvgDocument?` | `null` | Optional leading `16px` Lucide glyph rendered before the label. |
| `Danger` | `bool` | `false` | Styles the row and its active highlight with danger semantics. |
| `IsSeparator` | `bool` | `false` | Renders a `1px` horizontal divider when `true` (via `ArcMenuItem.Separator()`). |
| `IsEnabled` | `bool` | `true` | Enables or disables highlight and activation for the item. |
| `OnClick` | `Action?` | `null` | Callback invoked after closing the menu when the item is clicked. |

### `Side` & `PopperAlign` (enums)

| Type | Values | Description |
| --- | --- | --- |
| `Side` | `Top`, `Right`, `Bottom`, `Left` | Preferred edge relative to the trigger before collision flipping. |
| `PopperAlign` | `Start`, `Center`, `End` | Alignment along the cross-axis of the chosen `Side`. |

## Related

- [Context menu](/arc/context-menu): Right-click contextual action surface anchored to the pointer position.
- [User menu](/arc/user-menu): Compact avatar trigger with presence dot, account header block, and profile actions.
- [Radial menu](/arc/radial-menu): Circular pie command menu with self-drawn sector plate and keyboard navigation.
- [Split button](/arc/split-button): Primary button paired with a secondary dropdown menu.

## Source

- `src/AwA.Arc.Primitives/Menus/DropdownMenu.cs`
- NuGet package: `AwAUI.Arc`
