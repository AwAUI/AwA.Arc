---
title: "Ribbon"
summary: "Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode."
---

<Demo name="Responsive Office Command Ribbon" />

## When to use

`Ribbon` — Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.

- Use when you need responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- **IDE and desktop workbenches**: compose dockable panes, command ribbons, node-graph editors, or spreadsheet-grade grids.
- **Agent-driven UI surfaces**: render declarative protocol payloads with two-way data bindings and typed action dispatch.
- **Long-form block authoring**: edit rich documents with code blocks, tables, and live Markdown/HTML round-tripping.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Ribbon` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Ribbon
```

```csharp
ArcTheme.Register();
AwA.Arc.Ribbon.ArcRibbonControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Office-style adaptive Ribbon component: optional QuickAccessToolBar (above or below), optional Application/File button, tab strip with contextual tab groups and gliding active indicator, progressive collapse layout engine (RibbonResponsiveLayout), minimize/expand toggle (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.

## Accessibility and keyboard

- Office-style adaptive Ribbon component: optional QuickAccessToolBar (above or below), optional Application/File button, tab strip with contextual tab groups and gliding active indicator, progressive collapse layout engine (RibbonResponsiveLayout), minimize/expand toggle (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.
- **Semantic roles**: `menu`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-orientation`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- **Responsive**: Office-style adaptive Ribbon component: optional QuickAccessToolBar (above or below), optional Application/File button, tab strip with contextual tab groups and gliding active indicator, progressive collapse layout engine (RibbonResponsiveLayout), minimize/expand toggle (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.

## API reference

Public properties and callbacks on `Ribbon`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ApplicationButtonIcon` | `SvgDocument?` | `null` | Optional icon displayed inside the Application / File button. |
| `ApplicationButtonKeyTip` | `string?` | `null` | Optional Office-style KeyTip badge displayed on the Application / File button (e.g. `"F"`). |
| `ApplicationButtonLabel` | `string?` | `null` | Optional leading application menu button label (e.g. File). |
| `AvailableWidth` | `double?` | `null` | Viewport width driving RibbonResponsiveLayout progressive collapse priorities. |
| `DefaultIsMinimized` | `bool` | `false` | Initial uncontrolled minimized state (default `false`). |
| `DefaultQuickAccessPlacement` | `RibbonQuickAccessPlacement` | `RibbonQuickAccessPlacement.Above` | Initial uncontrolled placement of the QuickAccessToolBar (default Above). |
| `DefaultSelectedIndex` | `int` | `0` | Initial uncontrolled selected tab index (default `0`). |
| `GroupSpacing` | `double` | `8` | Spacing between adjacent groups in logical pixels (default `8`). |
| `IsMinimized` | `bool?` | `null` | Collapses the command band down to the tab strip header. |
| `LayoutMetrics` | `RibbonLayoutMetrics?` | `null` | Optional custom layout metrics passed to RibbonResponsiveLayout. |
| `QuickAccessPlacement` | `RibbonQuickAccessPlacement?` | `null` | Controlled placement of the QuickAccessToolBar. |
| `SelectedIndex` | `int?` | `null` | Controlled selected tab index. |
| `SelectedTabId` | `string?` | `null` | Optional controlled selected tab identifier (takes precedence over SelectedIndex when set). |
| `ShowKeyTips` | `bool` | `false` | Shows Office-style KeyTip badges on commands when `true`. |
| `ShowQuickAccessToolBar` | `bool` | `true` | Displays the Quick Access Toolbar above or below the ribbon. |
| `ApplicationMenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `null` | Optional menu items opened in a dropdown when clicking the Application / File button. |
| `DefaultPinnedCommandIds` | `IReadOnlyList<string>?` | `null` | Command IDs pinned into the Quick Access Toolbar. |
| `PinnedCommandIds` | `IReadOnlyList<string>?` | `null` | Controlled list of command IDs pinned to the Quick Access Toolbar. |
| `QuickAccessStaticItems` | `IReadOnlyList<RibbonCommandItem>?` | `null` | Optional always-visible commands rendered at the start of the Quick Access Toolbar. |
| `Tabs` | `IReadOnlyList<RibbonTab>` | `[]` | Standard and contextual tabs rendered in the tab strip. |
| `LeftContent` | `Node?` | `null` | Optional custom content placed at the start of the tab row (after the Application button). |
| `RightContent` | `Node?` | `null` | Optional custom content placed at the trailing end of the tab row (before the minimize toggle). |
| `OnApplicationButtonClick` | `Action?` | `null` | Click handler invoked when the Application / File button is pressed. |
| `OnApplicationMenuSelect` | `Action<RibbonMenuItem>?` | `null` | Callback invoked when an entry in ApplicationMenuItems is selected. |
| `OnIsMinimizedChange` | `Action<bool>?` | `null` | Invoked whenever IsMinimized changes. |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `null` | Invoked whenever any command across the ribbon, a collapsed group popup, or the Quick Access Toolbar runs. |
| `OnPinnedCommandIdsChange` | `Action<IReadOnlyList<string>>?` | `null` | Invoked whenever commands are pinned or unpinned on the Quick Access Toolbar. |
| `OnQuickAccessPlacementChange` | `Action<RibbonQuickAccessPlacement>?` | `null` | Invoked when the user switches the Quick Access Toolbar between Above and Below the ribbon. |
| `OnSelectedIndexChange` | `Action<int>?` | `null` | Invoked whenever the selected tab index changes. |
| `OnSelectionChanged` | `Action<RibbonSelectionChangedEventArgs>?` | `null` | Invoked whenever the selected tab changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the ribbon root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveKeyTipPrefix` | `string` | `not extracted` | Read-only active key tip prefix state exposed by the component. |
| `IsKeyTipModeActive` | `bool` | `not extracted` | Read-only is key tip mode active state exposed by the component. |
| `IsKeyTipTabScoped` | `bool` | `not extracted` | Read-only is key tip tab scoped state exposed by the component. |

## Supporting types

### `RibbonCommandItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for this command (used for keys, Quick Access pinning, and invocation events). |
| `Label` | `string` | `—` | Visible label and accessible name of the command. |
| `Icon` | `SvgDocument?` | `—` | Optional 24x24 stroked SvgDocument glyph (e.g. from ArcIcons). |
| `Kind` | `RibbonCommandKind` | `—` | Kind of ribbon command to render (default Button). |
| `Size` | `RibbonItemSize` | `—` | Preferred size when the group has room (default Medium). |
| `MinSize` | `RibbonItemSize` | `—` | Smallest size allowed when the group shrinks (default Small). |
| `Tooltip` | `string?` | `—` | Optional tooltip title (falls back to Label). |
| `Description` | `string?` | `—` | Optional extended description shown in tooltips. |
| `KeyTip` | `string?` | `—` | Optional Office-style keyboard access hint (e.g. `"V"`, `"B"`). |
| `Shortcut` | `string?` | `—` | Optional keyboard shortcut label shown in tooltips (e.g. `"Ctrl+V"`). |
| `IsEnabled` | `bool` | `—` | Whether the command is interactive (default `true`). |
| `IsVisible` | `bool` | `—` | Whether the command is shown in layout and rendering (default `true`). |
| `IsChecked` | `bool` | `—` | Checked state for Toggle commands. |
| `CanPinToQuickAccess` | `bool` | `—` | Whether this command may be pinned to the QuickAccessToolBar (default `true`). |
| `QuickAccessKey` | `string?` | `—` | Optional explicit Quick Access key (defaults to Id when null or empty). |
| `OnClick` | `Action?` | `—` | Primary click callback for button, toggle, and split commands. |
| `OnCheckedChange` | `Action<bool>?` | `—` | Checked-state callback for Toggle commands. |
| `MenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `—` | Dropdown menu items for DropDown and Split commands. |
| `OnSelectItem` | `Action<RibbonMenuItem>?` | `—` | Callback invoked when an entry from MenuItems is selected. |
| `CustomContent` | `Node?` | `—` | Optional arbitrary AwAUI Node to embed in a group column instead of a built-in button. |

### `RibbonCommandKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Button` | `0` | Standard push button (RibbonButton). |
| `Toggle` | `1` | Stateful toggle button (RibbonToggleButton). |
| `DropDown` | `2` | Button that opens a menu popup (RibbonDropDownButton). |
| `Split` | `3` | Primary action button paired with a secondary dropdown menu trigger (RibbonSplitButton). |
| `Separator` | `4` | Vertical column separator (RibbonSeparator). |

### `RibbonGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier of this group. |
| `Header` | `string` | `—` | Group title shown in the bottom footer row and on the collapsed dropdown button. |
| `Icon` | `SvgDocument?` | `—` | Optional icon displayed when the group collapses into a single dropdown button (defaults to ellipsis). |
| `CollapsePriority` | `int` | `—` | Adaptive shrink priority: higher values shrink before lower values. Groups with equal priority (default `0`) step down in turns from right to left. |
| `CanCollapse` | `bool` | `—` | Whether the group may enter Collapsed as the final shrink step (default `true`). |
| `DialogLauncherCallback` | `Action?` | `—` | Optional callback for the small bottom-right dialog launcher button (button is shown when non-null). |
| `DialogLauncherKeyTip` | `string?` | `—` | Optional Office-style KeyTip badge displayed on the group's dialog launcher button. |
| `Items` | `IReadOnlyList<RibbonCommandItem>` | `—` | Ordered command descriptors rendered inside this group. |
| `Variant` | `RibbonGroupVariant` | `—` | Active adaptive layout variant computed by RibbonResponsiveLayout. |
| `IsCollapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsDropDownOpen` | `bool?` | `—` | Optional controlled open state for the collapsed group's dropdown popup. |
| `OnDropDownOpenChange` | `Action<bool>?` | `—` | Callback invoked whenever the collapsed dropdown popup opens or closes. |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `—` | Optional callback bubbling command invocations up to the owning Ribbon. |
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
| `Command` | `RibbonCommandItem?` | `—` | Originating RibbonCommandItem descriptor, if available. |
| `MenuItem` | `RibbonMenuItem?` | `—` | Originating RibbonMenuItem when invoked from a dropdown or split menu. |
| `Source` | `string` | `—` | Surface that originated the invocation (e.g. `"ribbon"`, `"quick-access"`, `"group-dropdown"`). |

### `RibbonItemSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Icon-only compact command, stacked up to three rows high in a column. |
| `Medium` | `1` | Compact horizontal icon + label command, stacked up to three rows high in a column. |
| `Large` | `2` | Full-height vertical icon over label command occupying a column of its own. |

### `RibbonLayoutMetrics` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ContentHeight` | `double` | `—` | Total height of the command area inside a group (fits three 24px stacked rows by default). |
| `RowHeight` | `double` | `—` | Height of a single Medium or Small command row. |
| `MaxStackedRows` | `int` | `—` | Maximum number of Medium/Small commands stacked vertically in one column (2 or 3; default 3). |
| `ColumnSpacing` | `double` | `—` | Horizontal spacing between command columns within a group. |
| `GroupSpacing` | `double` | `—` | Horizontal spacing between adjacent groups in a tab. |
| `GroupChromeWidth` | `double` | `—` | Horizontal chrome width (left/right padding + divider) added to a group's content width. |
| `LargeMinWidth` | `double` | `—` | Minimum width of a Large vertical button. |
| `SmallButtonWidth` | `double` | `—` | Base width of a Small icon-only button. |
| `MediumBaseWidth` | `double` | `—` | Base width (icon + horizontal padding) of a Medium horizontal button before label text. |
| `CharWidth` | `double` | `—` | Average logical width per character for Medium labels and group headers. |
| `LargeCharWidth` | `double` | `—` | Average logical width per character for Large button labels. |
| `DropDownChevronWidth` | `double` | `—` | Extra width reserved for a dropdown chevron indicator. |
| `SplitChevronWidth` | `double` | `—` | Extra width reserved for a split button's secondary chevron segment in Medium/Small form. |
| `SeparatorWidth` | `double` | `—` | Width of a vertical RibbonSeparator column. |
| `CollapsedMinWidth` | `double` | `—` | Minimum width of a collapsed group dropdown button. |
| `LauncherWidth` | `double` | `—` | Width reserved in the header row when a dialog launcher button is present. |
| `DefaultCustomWidth` | `double` | `—` | Fallback width for custom embedded nodes when MeasuredWidth is not set. |

### `RibbonMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for this command (used for keys, Quick Access pinning, and invocation events). |
| `Label` | `string` | `—` | Visible label and accessible name of the command. |
| `Icon` | `SvgDocument?` | `—` | Optional 24x24 stroked SvgDocument glyph (e.g. from ArcIcons). |
| `Description` | `string?` | `—` | Optional extended description shown in tooltips. |
| `Shortcut` | `string?` | `—` | Optional keyboard shortcut label shown in tooltips (e.g. `"Ctrl+V"`). |
| `IsSeparator` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Whether the command is interactive (default `true`). |
| `IsChecked` | `bool` | `—` | Checked state for Toggle commands. |
| `IsDanger` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `—` | Primary click callback for button, toggle, and split commands. |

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
| `IsContextual` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CanSelect` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Dock layout](/arc/dock-layout): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Workflow canvas](/arc/workflow-canvas): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](/arc/rich-text-editor): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](/arc/spreadsheet-grid): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](/arc/a2ui-surface): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source

- `src/AwA.Arc.Ribbon/Ribbon/Ribbon.cs`
- NuGet package: `AwAUI.Arc.Ribbon`
