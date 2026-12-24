---
title: "Ribbon"
summary: "Responsive Office-style command ribbon with contextual tab groups, Quick Access Toolbar, progressive collapse priorities, Alt KeyTip navigation and minimized flyout mode."
---

<Demo name="Responsive Office Command Ribbon" />

## When to use

`Ribbon` organizes dense desktop command sets into labeled tabs (`RibbonTab`) and collapsible command groups (`RibbonGroup`). As the window narrows, `RibbonResponsiveLayout` steps commands down from `Large` to `Medium`, `Small`, and collapsed group dropdowns according to `CollapsePriority`, keeping every command reachable without horizontal clipping.

- **Document, spreadsheet, and modeling workbenches**: group dozens of formatting, insert, layout, and review actions into task-oriented tabs (`Home`, `Insert`, `View`).
- **Selection-aware tools**: reveal contextual tab groups (`ContextualGroup` + `ContextualAccent`) such as `Table Tools` or `Node Tools` only while a matching object is selected.
- **Power-user desktop apps**: pair an integrated `QuickAccessToolBar` (above or below the ribbon), Office-style `Alt` KeyTip sequences, and `Ctrl+F1` minimize/expand toggling.
- **Responsive desktop shells**: drive adaptive layout from an explicit `AvailableWidth` or automatic element measurement so every command remains accessible at narrower window sizes.

## When not to use

- **A small row of actions for a single view**: use [Button group](/arc/button-group) or a compact toolbar of [Button](/arc/button)s.
- **Selection-adjacent floating actions**: use [Context menu](/arc/context-menu) or [Selection toolbar](/arc/selection-toolbar) next to highlighted content.
- **Keyboard-first command search across hundreds of actions**: use [Command palette](/arc/command-palette) (or pair a palette with the ribbon).
- **Simple multi-view page switching**: use [Tabs](/arc/tabs) when switching between panels without grouped command strips.

## Usage

Install `AwAUI.Arc.Ribbon` and register Arc theme tokens and ribbon controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Ribbon
```

```csharp
ArcTheme.Register();
AwA.Arc.Ribbon.ArcRibbonControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Pass your `Tabs` descriptor list and optional Quick Access / Application menu hooks into `<Ribbon />`:

```xml
@using AwA.Arc.Ribbon

<Ribbon Tabs="@_tabs"
        ApplicationButtonLabel="File"
        ApplicationButtonKeyTip="F"
        ShowQuickAccessToolBar="true"
        DefaultPinnedCommandIds="@_pinnedIds"
        OnItemInvoked="@HandleCommand" />
```

### Programmatic C# usage

Define `RibbonTab`, `RibbonGroup`, and `RibbonCommandItem` descriptors with `Size`, `MinSize`, `CollapsePriority`, `KeyTip`, and `MenuItems`:

```csharp
using AwA.Arc.Ribbon;

var tabs = new[]
{
    new RibbonTab
    {
        Id = "home",
        Header = "Home",
        KeyTip = "H",
        Groups =
        [
            new RibbonGroup
            {
                Id = "clipboard",
                Header = "Clipboard",
                Icon = ArcIcons.ClipboardPaste,
                CollapsePriority = 1,
                Items =
                [
                    new RibbonCommandItem
                    {
                        Id = "paste",
                        Label = "Paste",
                        Icon = ArcIcons.ClipboardPaste,
                        Kind = RibbonCommandKind.Split,
                        Size = RibbonItemSize.Large,
                        MinSize = RibbonItemSize.Medium,
                        KeyTip = "V",
                        Shortcut = "Ctrl+V",
                        OnClick = PasteFromClipboard,
                    },
                    new RibbonCommandItem
                    {
                        Id = "copy",
                        Label = "Copy",
                        Icon = ArcIcons.Copy,
                        Size = RibbonItemSize.Medium,
                        MinSize = RibbonItemSize.Small,
                        KeyTip = "C",
                        Shortcut = "Ctrl+C",
                        OnClick = CopySelection,
                    },
                ],
            },
        ],
    },
};

var ribbon = new Ribbon
{
    Tabs = tabs,
    ApplicationButtonLabel = "File",
    ShowQuickAccessToolBar = true,
    DefaultPinnedCommandIds = ["paste", "copy"],
};
```

### Progressive collapse, Quick Access, and KeyTips

- **Command kinds & sizes**: `RibbonCommandKind` supports `Button`, `Toggle` (using `IsChecked` and `OnCheckedChange`), `DropDown`, `Split`, and vertical `Separator`. `RibbonItemSize` places `Large` commands in full-height vertical columns and stacks up to three `Medium` or `Small` (icon-only) commands per column.
- **Adaptive priorities**: higher `CollapsePriority` groups shrink first; equal-priority groups step down from right to left. Set `CanCollapse = false` on a `RibbonGroup` to keep its commands visible inline.
- **Quick Access Toolbar**: `ShowQuickAccessToolBar` renders pinned commands and `QuickAccessStaticItems` either `Above` or `Below` the ribbon (`QuickAccessPlacement`). Users can pin/unpin eligible commands (`CanPinToQuickAccess = true`) and persist `PinnedCommandIds` via `OnPinnedCommandIdsChange`.
- **Minimized flyout & KeyTips**: double-clicking a tab, clicking the trailing chevron, or pressing `Ctrl+F1` toggles `IsMinimized`, collapsing the command band to its tab strip and opening commands in a transient flyout. Pressing `Alt` activates interactive KeyTip badges (`EnterKeyTipMode()` / `ProcessKeyTipKey()`).

## Anatomy and states

1. **Quick Access Toolbar** (`data-slot="arc-ribbon-qat-above"` / `"arc-ribbon-qat-below"`): compact strip for pinned and static commands plus placement toggle.
2. **Application / File button**: optional leading button (`ApplicationButtonLabel`, `ApplicationButtonIcon`) opening `ApplicationMenuItems` or triggering `OnApplicationButtonClick`.
3. **Tab strip & contextual banners**: horizontal tab row with a gliding active indicator, contextual group accent banners (`ContextualGroup`), overflow menu when tabs exceed `AvailableWidth`, `LeftContent` / `RightContent` slots, and the minimize toggle.
4. **Command band**: column-packed `RibbonGroup`s with bottom titles and optional `DialogLauncherCallback` corner buttons (or transient flyout popup when `IsMinimized` is `true`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root `div`, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`Ribbon` glides the active tab indicator smoothly between selected tabs, animates tab band swaps, and opens collapsed group popups and minimized flyouts using Arc's popup motion. Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/glide transitions, **Reduced** falls back to short fades without spatial travel, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles & ARIA**: root `region` (`aria-label="Ribbon"`), tab strip `menu` / tab semantics, and `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-orientation`, and `aria-selected` on interactive triggers.
- Every `RibbonCommandItem.Label` provides the accessible name even when collapsed to `RibbonItemSize.Small` icon-only presentation.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves between selectable tabs in the tab strip, or across commands in the band. |
| `Home` / `End` | Jumps to the first or last visible selectable tab. |
| `ArrowDown` | Moves focus from the active tab into its command band (or opens the minimized flyout). |
| `ArrowUp` / `ArrowDown` | Moves between stacked `Small` / `Medium` commands within a column. |
| `Enter` / `Space` | Activates the focused command or opens the minimized tab flyout. |
| `Ctrl+F1` | Toggles `IsMinimized` to collapse or restore the ribbon command band. |
| `Alt` | Enters or exits interactive KeyTip navigation mode (`IsKeyTipModeActive`). |
| `Escape` | Steps back in KeyTip mode, closes the minimized flyout or dropdown, and returns focus to the active tab. |

## Responsive and performance notes

- **Width-driven solver**: `RibbonResponsiveLayout` computes group variants purely from `AvailableWidth` (or measured element width) and `RibbonLayoutMetrics`, so widening the window restores the exact original layout deterministically.
- **Tab overflow**: when tab headers exceed the available strip budget, `Ribbon` automatically partitions overflow tabs into a trailing overflow dropdown while keeping the selected tab visible.

## API reference

Public properties and callbacks on `Ribbon`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ApplicationButtonIcon` | `SvgDocument?` | `null` | Optional icon displayed inside the Application / File button. |
| `ApplicationButtonKeyTip` | `string?` | `null` | Optional Office-style KeyTip badge displayed on the Application / File button (e.g. `"F"`). |
| `ApplicationButtonLabel` | `string?` | `null` | Optional leading application menu button label (e.g. `"File"`). |
| `AvailableWidth` | `double?` | `null` | Explicit viewport width driving `RibbonResponsiveLayout`; `null` measures the mounted root. |
| `DefaultIsMinimized` | `bool` | `false` | Initial uncontrolled minimized state. |
| `DefaultQuickAccessPlacement` | `RibbonQuickAccessPlacement` | `RibbonQuickAccessPlacement.Above` | Initial uncontrolled placement of the `QuickAccessToolBar`. |
| `DefaultSelectedIndex` | `int` | `0` | Initial uncontrolled selected tab index. |
| `GroupSpacing` | `double` | `8` | Spacing between adjacent groups in logical pixels. |
| `IsMinimized` | `bool?` | `null` | Controlled minimized state collapsing the command band down to the tab strip header. |
| `LayoutMetrics` | `RibbonLayoutMetrics?` | `null` | Optional custom layout metrics passed to `RibbonResponsiveLayout`. |
| `QuickAccessPlacement` | `RibbonQuickAccessPlacement?` | `null` | Controlled placement of the `QuickAccessToolBar`. |
| `SelectedIndex` | `int?` | `null` | Controlled selected tab index. |
| `SelectedTabId` | `string?` | `null` | Optional controlled selected tab identifier (takes precedence over `SelectedIndex` when set). |
| `ShowKeyTips` | `bool` | `false` | Shows Office-style KeyTip badges on commands when `true`. |
| `ShowQuickAccessToolBar` | `bool` | `true` | Displays the Quick Access Toolbar above or below the ribbon. |
| `ApplicationMenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `null` | Optional menu items opened in a dropdown when clicking the Application / File button. |
| `DefaultPinnedCommandIds` | `IReadOnlyList<string>?` | `null` | Initial uncontrolled command IDs pinned into the Quick Access Toolbar. |
| `PinnedCommandIds` | `IReadOnlyList<string>?` | `null` | Controlled list of command IDs pinned to the Quick Access Toolbar. |
| `QuickAccessStaticItems` | `IReadOnlyList<RibbonCommandItem>?` | `null` | Optional always-visible commands rendered at the start of the Quick Access Toolbar. |
| `Tabs` | `IReadOnlyList<RibbonTab>` | `[]` | Standard and contextual tabs rendered in the tab strip. |
| `LeftContent` | `Node?` | `null` | Optional custom content placed at the start of the tab row (after the Application button). |
| `RightContent` | `Node?` | `null` | Optional custom content placed at the trailing end of the tab row (before the minimize toggle). |
| `OnApplicationButtonClick` | `Action?` | `null` | Click handler invoked when the Application / File button is pressed. |
| `OnApplicationMenuSelect` | `Action<RibbonMenuItem>?` | `null` | Callback invoked when an entry in `ApplicationMenuItems` is selected. |
| `OnIsMinimizedChange` | `Action<bool>?` | `null` | Invoked whenever `IsMinimized` changes. |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `null` | Invoked whenever any command across the ribbon, a collapsed group popup, or Quick Access runs. |
| `OnPinnedCommandIdsChange` | `Action<IReadOnlyList<string>>?` | `null` | Invoked whenever commands are pinned or unpinned on the Quick Access Toolbar. |
| `OnQuickAccessPlacementChange` | `Action<RibbonQuickAccessPlacement>?` | `null` | Invoked when the user switches the Quick Access Toolbar between `Above` and `Below`. |
| `OnSelectedIndexChange` | `Action<int>?` | `null` | Invoked whenever the selected tab index changes. |
| `OnSelectionChanged` | `Action<RibbonSelectionChangedEventArgs>?` | `null` | Invoked whenever the selected tab changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the ribbon root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveKeyTipPrefix` | `string` | `""` | Read-only accumulated KeyTip character prefix while KeyTip mode is active. |
| `IsKeyTipModeActive` | `bool` | `false` | Read-only flag indicating whether interactive Alt KeyTip mode is active. |
| `IsKeyTipTabScoped` | `bool` | `false` | Read-only flag indicating whether KeyTip navigation has drilled into the active tab's commands. |

## Supporting types

### `RibbonCommandItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for this command (used for keys, Quick Access pinning, and invocation events). |
| `Label` | `string` | `—` | Visible label and accessible name of the command. |
| `Icon` | `SvgDocument?` | `—` | Optional 24×24 stroked `SvgDocument` glyph (e.g. from `ArcIcons`). |
| `Kind` | `RibbonCommandKind` | `—` | Kind of ribbon command to render (default `Button`). |
| `Size` | `RibbonItemSize` | `—` | Preferred size when the group has room (default `Medium`). |
| `MinSize` | `RibbonItemSize` | `—` | Smallest size allowed when the group shrinks (default `Small`). |
| `Tooltip` | `string?` | `—` | Optional tooltip title (falls back to `Label`). |
| `Description` | `string?` | `—` | Optional extended description shown in tooltips. |
| `KeyTip` | `string?` | `—` | Optional Office-style keyboard access hint (e.g. `"V"`, `"B"`). |
| `Shortcut` | `string?` | `—` | Optional keyboard shortcut label shown in tooltips (e.g. `"Ctrl+V"`). |
| `IsEnabled` | `bool` | `—` | Whether the command is interactive (default `true`). |
| `IsVisible` | `bool` | `—` | Whether the command is shown in layout and rendering (default `true`). |
| `IsChecked` | `bool` | `—` | Checked state for `Toggle` commands. |
| `CanPinToQuickAccess` | `bool` | `—` | Whether this command may be pinned to the `QuickAccessToolBar` (default `true`). |
| `QuickAccessKey` | `string?` | `—` | Optional explicit Quick Access key (defaults to `Id` when null or empty). |
| `OnClick` | `Action?` | `—` | Primary click callback for button, toggle, and split commands. |
| `OnCheckedChange` | `Action<bool>?` | `—` | Checked-state callback for `Toggle` commands. |
| `MenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `—` | Dropdown menu items for `DropDown` and `Split` commands. |
| `OnSelectItem` | `Action<RibbonMenuItem>?` | `—` | Callback invoked when an entry from `MenuItems` is selected. |
| `CustomContent` | `Node?` | `—` | Optional arbitrary AwAUI `Node` to embed in a group column instead of a built-in button. |

### `RibbonCommandKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Button` | `0` | Standard push button (`RibbonButton`). |
| `Toggle` | `1` | Stateful toggle button (`RibbonToggleButton`). |
| `DropDown` | `2` | Button that opens a menu popup (`RibbonDropDownButton`). |
| `Split` | `3` | Primary action button paired with a secondary dropdown menu trigger (`RibbonSplitButton`). |
| `Separator` | `4` | Vertical column separator (`RibbonSeparator`). |

### `RibbonGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier of this group. |
| `Header` | `string` | `—` | Group title shown in the bottom footer row and on the collapsed dropdown button. |
| `Icon` | `SvgDocument?` | `—` | Optional icon displayed when the group collapses into a single dropdown button (defaults to ellipsis). |
| `CollapsePriority` | `int` | `—` | Adaptive shrink priority: higher values shrink before lower values; equal-priority groups shrink right-to-left. |
| `CanCollapse` | `bool` | `—` | Whether the group may enter `Collapsed` as the final shrink step (default `true`). |
| `DialogLauncherCallback` | `Action?` | `—` | Optional callback for the small bottom-right dialog launcher button (shown when non-null). |
| `DialogLauncherKeyTip` | `string?` | `—` | Optional Office-style KeyTip badge displayed on the group's dialog launcher button. |
| `Items` | `IReadOnlyList<RibbonCommandItem>` | `—` | Ordered command descriptors rendered inside this group. |
| `Variant` | `RibbonGroupVariant` | `—` | Active adaptive layout variant computed by `RibbonResponsiveLayout`. |
| `IsCollapsed` | `bool` | `—` | True when the group is currently collapsed into a single dropdown trigger. |
| `IsDropDownOpen` | `bool?` | `—` | Optional controlled open state for the collapsed group's dropdown popup. |
| `OnDropDownOpenChange` | `Action<bool>?` | `—` | Callback invoked whenever the collapsed dropdown popup opens or closes. |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `—` | Optional callback bubbling command invocations up to the owning `Ribbon`. |
| `OnToggleQuickAccessPin` | `Action<string>?` | `—` | Optional callback invoked to pin or unpin a command on the Quick Access Toolbar. |
| `IsPinnedToQuickAccess` | `Func<string, bool>?` | `—` | Optional predicate indicating whether a command key is currently pinned to Quick Access. |
| `ShowKeyTips` | `bool` | `—` | Shows KeyTip badges when `true`. |
| `KeyTipPrefix` | `string?` | `—` | Active KeyTip prefix used to filter and highlight matching KeyTip badges. |
| `ShowTrailingDivider` | `bool` | `—` | Draws a subtle trailing vertical divider between groups (default `true`). |
| `LayoutMetrics` | `RibbonLayoutMetrics?` | `—` | Optional layout metrics used for column packing. |
| `Class` | `string?` | `—` | Additional Tailwind classes merged onto the group root. |

### `RibbonItemInvokedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ItemId` | `string` | `—` | Identifier of the invoked command or menu entry. |
| `Label` | `string?` | `—` | Display label of the invoked command or menu entry. |
| `Command` | `RibbonCommandItem?` | `—` | Originating `RibbonCommandItem` descriptor, if available. |
| `MenuItem` | `RibbonMenuItem?` | `—` | Originating `RibbonMenuItem` when invoked from a dropdown or split menu. |
| `Source` | `string` | `—` | Surface that originated the invocation (`"ribbon"`, `"quick-access"`, `"group-dropdown"`, `"keytip"`). |

### `RibbonItemSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Icon-only compact command, stacked up to three rows high in a column. |
| `Medium` | `1` | Compact horizontal icon + label command, stacked up to three rows high in a column. |
| `Large` | `2` | Full-height vertical icon over label command occupying a column of its own. |

### `RibbonLayoutMetrics` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ContentHeight` | `double` | `—` | Total height of the command area inside a group (fits three 24 px stacked rows by default). |
| `RowHeight` | `double` | `—` | Height of a single `Medium` or `Small` command row. |
| `MaxStackedRows` | `int` | `—` | Maximum number of `Medium`/`Small` commands stacked vertically in one column (2 or 3; default 3). |
| `ColumnSpacing` | `double` | `—` | Horizontal spacing between command columns within a group. |
| `GroupSpacing` | `double` | `—` | Horizontal spacing between adjacent groups in a tab. |
| `GroupChromeWidth` | `double` | `—` | Horizontal chrome width (left/right padding + divider) added to a group's content width. |
| `LargeMinWidth` | `double` | `—` | Minimum width of a `Large` vertical button. |
| `SmallButtonWidth` | `double` | `—` | Base width of a `Small` icon-only button. |
| `MediumBaseWidth` | `double` | `—` | Base width (icon + horizontal padding) of a `Medium` horizontal button before label text. |
| `CharWidth` | `double` | `—` | Average logical width per character for `Medium` labels and group headers. |
| `LargeCharWidth` | `double` | `—` | Average logical width per character for `Large` button labels. |
| `DropDownChevronWidth` | `double` | `—` | Extra width reserved for a dropdown chevron indicator. |
| `SplitChevronWidth` | `double` | `—` | Extra width reserved for a split button's secondary chevron segment in `Medium`/`Small` form. |
| `SeparatorWidth` | `double` | `—` | Width of a vertical `RibbonSeparator` column. |
| `CollapsedMinWidth` | `double` | `—` | Minimum width of a collapsed group dropdown button. |
| `LauncherWidth` | `double` | `—` | Width reserved in the header row when a dialog launcher button is present. |
| `DefaultCustomWidth` | `double` | `—` | Fallback width for custom embedded nodes when measured width is unset. |

### `RibbonMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for this menu entry. |
| `Label` | `string` | `—` | Visible label and accessible name of the menu entry. |
| `Icon` | `SvgDocument?` | `—` | Optional 24×24 stroked `SvgDocument` glyph. |
| `Description` | `string?` | `—` | Optional secondary description displayed under the menu item label. |
| `Shortcut` | `string?` | `—` | Optional keyboard shortcut hint displayed on the trailing edge. |
| `IsSeparator` | `bool` | `—` | Renders this entry as a horizontal menu divider when `true`. |
| `IsEnabled` | `bool` | `—` | Whether the menu item is interactive (default `true`). |
| `IsChecked` | `bool` | `—` | Checked checkmark state for toggleable menu entries. |
| `IsDanger` | `bool` | `—` | Applies semantic danger styling for destructive menu actions. |
| `OnClick` | `Action?` | `—` | Callback invoked when the menu entry is clicked. |

### `RibbonQuickAccessPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Above` | `0` | Rendered in a compact chrome bar above the ribbon tab strip. |
| `Below` | `1` | Rendered in a compact bar directly below the ribbon command surface. |

### `RibbonSelectionChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | Previously selected tab index, or `-1`. |
| `NewIndex` | `int` | `—` | Newly selected tab index, or `-1`. |
| `OldTab` | `RibbonTab?` | `—` | Previously selected tab, or `null`. |
| `NewTab` | `RibbonTab?` | `—` | Newly selected tab, or `null`. |

### `RibbonTab` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier of the tab. |
| `Header` | `string` | `—` | Visible header text shown in the tab strip. |
| `KeyTip` | `string?` | `—` | Optional Office-style keyboard access hint (e.g. `"H"`, `"PT"`) shown in KeyTip mode. |
| `ContextualGroup` | `string?` | `—` | Optional contextual group title (e.g. `"Picture Tools"`, `"Table Design"`). Non-empty marks the tab as contextual. |
| `ContextualAccent` | `string?` | `—` | Optional CSS color or Arc CSS variable accenting this tab's contextual group banner and indicator. |
| `IsVisible` | `bool` | `—` | Whether the tab is visible in the tab strip (default `true`). |
| `IsEnabled` | `bool` | `—` | Whether the tab can be selected (default `true`). |
| `Groups` | `IReadOnlyList<RibbonGroup>` | `—` | Ordered command groups shown when this tab is selected. |
| `IsContextual` | `bool` | `—` | True when `ContextualGroup` is non-empty. |
| `CanSelect` | `bool` | `—` | True when both `IsVisible` and `IsEnabled` are `true`. |

## Related

- [Dock layout](/arc/dock-layout): IDE-grade docking workspace often placed directly beneath a `Ribbon`.
- [Command palette](/arc/command-palette): Keyboard-first command search paired with desktop ribbon menus.
- [Button group](/arc/button-group): Compact row of related actions when a full ribbon is unnecessary.
- [Tabs](/arc/tabs): Single-level view switching without command groups.
- [Dropdown menu](/arc/dropdown-menu): Menu overlay model underlying ribbon dropdown and split triggers.

## Source

- `src/AwA.Arc.Ribbon/Ribbon/Ribbon.cs`
- NuGet package: `AwAUI.Arc.Ribbon`
