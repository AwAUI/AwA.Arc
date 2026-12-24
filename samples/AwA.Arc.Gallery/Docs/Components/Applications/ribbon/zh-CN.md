---
title: "功能区"
summary: "响应式 Office 风格命令功能区，支持上下文选项卡组、快速访问工具栏、渐进式折叠优先级、Alt KeyTip 快捷键导航与收起浮层模式。"
---

<Demo name="Responsive Office Command Ribbon" />

## 何时使用

`Ribbon` 将桌面应用中密集的命令组织为带标签的选项卡（`RibbonTab`）与分组（`RibbonGroup`）。当窗口变窄时，`RibbonResponsiveLayout` 会依据 `CollapsePriority` 将命令从 `Large` 逐步降级为 `Medium`、`Small` 直至整组折叠为下拉按钮，确保所有命令始终可用而不会被截断。

- **文档、电子表格与建模工作台**：把数十个格式、插入、布局与审阅操作归类到面向任务的选项卡（如“开始”“插入”“视图”）中。
- **随选区动态变化的工具集**：通过 `ContextualGroup` 与 `ContextualAccent` 仅在选中对应对象时显示上下文工具选项卡（如“表格工具”或“节点工具”）。
- **重度键盘效率桌面应用**：内置位于上方或下方的 `QuickAccessToolBar`、Office 风格的 `Alt` KeyTip 键序提示以及 `Ctrl+F1` 一键折叠/展开。
- **响应式桌面外壳**：支持显式传入 `AvailableWidth` 或自动测量挂载宽度，在窄窗口下保持全部命令可触达。

## 何时不用

- **仅针对单一视图的少量操作**：请使用 [按钮组](/arc/button-group) 或一排普通 [按钮](/arc/button)。
- **紧邻选区出现的上下文操作**：请使用 [右键菜单](/arc/context-menu) 或 [选区工具栏](/arc/selection-toolbar)。
- **跨数百命令的键盘模糊搜索**：请使用 [命令面板](/arc/command-palette)（也可以与功能区搭配使用）。
- **纯粹的同级视图切换**：无需分组命令栏时，请使用 [选项卡](/arc/tabs)。

## 用法

安装 `AwAUI.Arc.Ribbon`，并在应用启动时注册 Arc 主题令牌与功能区控件：

```bash
dotnet add package AwAUI.Arc.Ribbon
```

```csharp
ArcTheme.Register();
AwA.Arc.Ribbon.ArcRibbonControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

将 `Tabs` 描述集合以及可选的快速访问与文件菜单配置传入 `<Ribbon />`：

```xml
@using AwA.Arc.Ribbon

<Ribbon Tabs="@_tabs"
        ApplicationButtonLabel="File"
        ApplicationButtonKeyTip="F"
        ShowQuickAccessToolBar="true"
        DefaultPinnedCommandIds="@_pinnedIds"
        OnItemInvoked="@HandleCommand" />
```

### 编程式 C# 用法

通过 `RibbonTab`、`RibbonGroup` 和 `RibbonCommandItem` 描述命令的 `Size`、`MinSize`、`CollapsePriority`、`KeyTip` 与下拉 `MenuItems`：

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

### 渐进式折叠、快速访问与 KeyTip

- **命令类型与尺寸**：`RibbonCommandKind` 支持 `Button`、`Toggle`（配合 `IsChecked` 与 `OnCheckedChange`）、`DropDown`、`Split` 及垂直 `Separator`。`RibbonItemSize` 将 `Large` 命令排版为纵向大按钮，每列最多堆叠三个 `Medium` 或 `Small`（仅图标）命令。
- **自适应优先级**：`CollapsePriority` 越高的分组越优先收缩；相同优先级的分组按从右到左轮流缩减。设置 `CanCollapse = false` 可防止分组折叠为单一弹出按钮。
- **快速访问工具栏**：开启 `ShowQuickAccessToolBar` 可在功能区 `Above` 或 `Below` 渲染固定命令与 `QuickAccessStaticItems`，并通过 `OnPinnedCommandIdsChange` 持久化用户的 `PinnedCommandIds`。
- **最小化浮层与 KeyTip**：双击选项卡、点击折叠箭头或按 `Ctrl+F1` 可切换 `IsMinimized`，收起命令区并在点击选项卡时以浮层弹出。按下 `Alt` 可开启交互式 KeyTip 键序提示（也可通过 `EnterKeyTipMode()` / `ProcessKeyTipKey()` 编程触发）。

## 结构与状态

1. **快速访问工具栏**（`data-slot="arc-ribbon-qat-above"` / `"arc-ribbon-qat-below"`）：承载固定命令、静态常驻命令及上下位置切换。
2. **应用 / 文件按钮**：可选的首部按钮（`ApplicationButtonLabel`、`ApplicationButtonIcon`），用于打开 `ApplicationMenuItems` 或触发 `OnApplicationButtonClick`。
3. **选项卡条与上下文分组横幅**：带滑动激活指示器的水平选项卡栏、带彩色横幅的 `ContextualGroup`、超出宽度时的溢出菜单、`LeftContent`/`RightContent` 插槽及最小化开关。
4. **命令带区**：按列打包的 `RibbonGroup` 集合，底部带分组标题与可选的 `DialogLauncherCallback` 启动器按钮（收起状态下以瞬态浮层弹出）。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器上，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`Ribbon` 在切换选项卡时平滑滑动激活指示器并过渡命令带切换，同时为折叠分组下拉与最小化浮层应用 Arc 弹层动效。遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧与滑动动画，**Reduced** 退化为无位移的短时淡入淡出，**Off** 立即切换。

## 无障碍与键盘

- **语义角色与 ARIA**：根节点带有 `region`（`aria-label="Ribbon"`），选项卡与弹出菜单提供 `menu` 角色及 `aria-expanded`、`aria-haspopup`、`aria-hidden`、`aria-label`、`aria-orientation`、`aria-selected` 状态。
- 即使命令收缩为 `RibbonItemSize.Small` 仅图标形态，`RibbonCommandItem.Label` 仍会作为无障碍名称和工具提示标题保留。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 在选项卡条内切换可选选项卡，或在命令区中横向移动焦点。 |
| `Home` / `End` | 跳转到第一个或最后一个可见的可选选项卡。 |
| `ArrowDown` | 从当前选项卡进入命令区（收起状态下打开命令浮层）。 |
| `ArrowUp` / `ArrowDown` | 在同一列堆叠的 `Small` / `Medium` 命令间纵向移动焦点。 |
| `Enter` / `Space` | 执行当前聚焦命令，或在收起模式下打开当前选项卡浮层。 |
| `Ctrl+F1` | 切换 `IsMinimized`，收起或重新固定展开功能区命令带。 |
| `Alt` | 进入或退出交互式 KeyTip 键序导航模式（`IsKeyTipModeActive`）。 |
| `Escape` | 回退 KeyTip 前缀、关闭最小化浮层或下拉菜单，并将焦点退回当前选项卡。 |

## 响应式与性能说明

- **确定性宽度求解**：`RibbonResponsiveLayout` 仅根据 `AvailableWidth`（或根元素实测宽度）与 `RibbonLayoutMetrics` 计算各分组形态，窗口重新拉宽时会精准恢复原始布局。
- **选项卡溢出收纳**：当选项卡总宽度超出选项卡条可用空间时，`Ribbon` 自动将溢出选项卡归入尾部溢出下拉菜单，同时保持当前选中选项卡可见。

## API 参考

`Ribbon` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ApplicationButtonIcon` | `SvgDocument?` | `null` | 显示在应用 / 文件按钮内的可选图标。 |
| `ApplicationButtonKeyTip` | `string?` | `null` | 显示在应用 / 文件按钮上的 Office 风格 KeyTip 徽标（如 `"F"`）。 |
| `ApplicationButtonLabel` | `string?` | `null` | 可选的前导应用菜单按钮标签（如 `"File"`）。 |
| `AvailableWidth` | `double?` | `null` | 显式传入的可用宽度，驱动 `RibbonResponsiveLayout` 逐级折叠；为 `null` 时自动测量挂载宽度。 |
| `DefaultIsMinimized` | `bool` | `false` | 非受控模式下的初始收起状态。 |
| `DefaultQuickAccessPlacement` | `RibbonQuickAccessPlacement` | `RibbonQuickAccessPlacement.Above` | 非受控模式下 `QuickAccessToolBar` 的初始位置。 |
| `DefaultSelectedIndex` | `int` | `0` | 非受控模式下初始选中的选项卡索引。 |
| `GroupSpacing` | `double` | `8` | 相邻分组之间的水平间距（逻辑像素）。 |
| `IsMinimized` | `bool?` | `null` | 受控收起状态，将命令带折叠至仅保留选项卡行。 |
| `LayoutMetrics` | `RibbonLayoutMetrics?` | `null` | 传递给 `RibbonResponsiveLayout` 的可选自定义布局度量参数。 |
| `QuickAccessPlacement` | `RibbonQuickAccessPlacement?` | `null` | 受控的 `QuickAccessToolBar` 停靠位置。 |
| `SelectedIndex` | `int?` | `null` | 受控选中的选项卡索引。 |
| `SelectedTabId` | `string?` | `null` | 可选的受控选中选项卡标识符（设置后优先级高于 `SelectedIndex`）。 |
| `ShowKeyTips` | `bool` | `false` | 为 `true` 时常驻显示命令上的 Office 风格 KeyTip 提示徽标。 |
| `ShowQuickAccessToolBar` | `bool` | `true` | 是否在功能区上方或下方显示快速访问工具栏。 |
| `ApplicationMenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `null` | 点击应用 / 文件按钮时打开的下拉菜单项列表。 |
| `DefaultPinnedCommandIds` | `IReadOnlyList<string>?` | `null` | 非受控模式下默认固定到快速访问工具栏的命令 ID 列表。 |
| `PinnedCommandIds` | `IReadOnlyList<string>?` | `null` | 受控的快速访问工具栏已固定命令 ID 列表。 |
| `QuickAccessStaticItems` | `IReadOnlyList<RibbonCommandItem>?` | `null` | 始终显示在快速访问工具栏起始位置的静态命令列表。 |
| `Tabs` | `IReadOnlyList<RibbonTab>` | `[]` | 在选项卡条中渲染的标准选项卡与上下文选项卡集合。 |
| `LeftContent` | `Node?` | `null` | 放置在选项卡行起始位置（应用按钮之后）的可选自定义节点。 |
| `RightContent` | `Node?` | `null` | 放置在选项卡行末尾（最小化开关之前）的可选自定义节点。 |
| `OnApplicationButtonClick` | `Action?` | `null` | 点击应用 / 文件按钮时触发的回调。 |
| `OnApplicationMenuSelect` | `Action<RibbonMenuItem>?` | `null` | 选中 `ApplicationMenuItems` 中某一项时触发的回调。 |
| `OnIsMinimizedChange` | `Action<bool>?` | `null` | `IsMinimized` 状态变化时触发的回调。 |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `null` | 功能区、折叠分组弹窗或快速访问工具栏中的任意命令被执行时触发。 |
| `OnPinnedCommandIdsChange` | `Action<IReadOnlyList<string>>?` | `null` | 在快速访问工具栏上固定或取消固定命令时触发的回调。 |
| `OnQuickAccessPlacementChange` | `Action<RibbonQuickAccessPlacement>?` | `null` | 用户在功能区上方与下方之间切换快速访问工具栏位置时触发。 |
| `OnSelectedIndexChange` | `Action<int>?` | `null` | 选中选项卡索引变化时触发的回调。 |
| `OnSelectionChanged` | `Action<RibbonSelectionChangedEventArgs>?` | `null` | 选中选项卡变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到功能区根节点的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |
| `ActiveKeyTipPrefix` | `string` | `""` | 只读属性，KeyTip 模式下当前已键入的大写字母前缀。 |
| `IsKeyTipModeActive` | `bool` | `false` | 只读属性，指示交互式 Alt KeyTip 导航模式当前是否处于激活状态。 |
| `IsKeyTipTabScoped` | `bool` | `false` | 只读属性，指示 KeyTip 导航是否已钻取进入当前选项卡的命令作用域。 |

## 配套类型

### `RibbonCommandItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 命令唯一标识符（用于键值、快速访问固定与调用事件）。 |
| `Label` | `string` | `—` | 命令的可见文本及无障碍名称。 |
| `Icon` | `SvgDocument?` | `—` | 可选的 24×24 描边 `SvgDocument` 图标（如来自 `ArcIcons`）。 |
| `Kind` | `RibbonCommandKind` | `—` | 命令渲染类型（默认 `Button`）。 |
| `Size` | `RibbonItemSize` | `—` | 分组空间充足时的首选尺寸（默认 `Medium`）。 |
| `MinSize` | `RibbonItemSize` | `—` | 分组收缩时允许降级到的最小尺寸（默认 `Small`）。 |
| `Tooltip` | `string?` | `—` | 可选的工具提示标题（为空时回退至 `Label`）。 |
| `Description` | `string?` | `—` | 显示在工具提示中的扩展说明文字。 |
| `KeyTip` | `string?` | `—` | 可选的 Office 风格键盘提示键码（如 `"V"`、`"B"`）。 |
| `Shortcut` | `string?` | `—` | 显示在工具提示中的快捷键标签（如 `"Ctrl+V"`）。 |
| `IsEnabled` | `bool` | `—` | 命令是否允许交互（默认 `true`）。 |
| `IsVisible` | `bool` | `—` | 命令是否参与布局与渲染（默认 `true`）。 |
| `IsChecked` | `bool` | `—` | `Toggle` 类型命令的选中状态。 |
| `CanPinToQuickAccess` | `bool` | `—` | 是否允许固定到 `QuickAccessToolBar`（默认 `true`）。 |
| `QuickAccessKey` | `string?` | `—` | 可选的显式快速访问键名（为空时默认取 `Id`）。 |
| `OnClick` | `Action?` | `—` | 按钮、开关或拆分按钮的主点击回调。 |
| `OnCheckedChange` | `Action<bool>?` | `—` | `Toggle` 命令的选中状态变更回调。 |
| `MenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `—` | `DropDown` 与 `Split` 命令展开的下拉菜单项。 |
| `OnSelectItem` | `Action<RibbonMenuItem>?` | `—` | 选中 `MenuItems` 中某一项时触发的回调。 |
| `CustomContent` | `Node?` | `—` | 可选的任意 AwAUI `Node`，替代内置按钮嵌入分组列中。 |

### `RibbonCommandKind`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Button` | `0` | 标准命令按钮（`RibbonButton`）。 |
| `Toggle` | `1` | 带开关状态的切换按钮（`RibbonToggleButton`）。 |
| `DropDown` | `2` | 点击打开下拉菜单的按钮（`RibbonDropDownButton`）。 |
| `Split` | `3` | 主操作按钮配对次级下拉菜单触发器（`RibbonSplitButton`）。 |
| `Separator` | `4` | 纵向列分隔线（`RibbonSeparator`）。 |

### `RibbonGroup`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 分组唯一标识符。 |
| `Header` | `string` | `—` | 显示在分组底部页脚及折叠下拉按钮上的标题。 |
| `Icon` | `SvgDocument?` | `—` | 分组折叠为单一按钮时显示的图标（默认省略号）。 |
| `CollapsePriority` | `int` | `—` | 自适应收缩优先级：数值越高越先收缩；同优先级按从右到左顺序轮流收缩。 |
| `CanCollapse` | `bool` | `—` | 是否允许在最终阶段进入 `Collapsed` 折叠形态（默认 `true`）。 |
| `DialogLauncherCallback` | `Action?` | `—` | 右下角对话框启动器小按钮的点击回调（非空时显示该按钮）。 |
| `DialogLauncherKeyTip` | `string?` | `—` | 显示在分组对话框启动器按钮上的 KeyTip 徽标。 |
| `Items` | `IReadOnlyList<RibbonCommandItem>` | `—` | 分组内按顺序排列的命令描述集合。 |
| `Variant` | `RibbonGroupVariant` | `—` | 由 `RibbonResponsiveLayout` 计算出的当前布局形态。 |
| `IsCollapsed` | `bool` | `—` | 分组当前是否处于折叠下拉按钮状态。 |
| `IsDropDownOpen` | `bool?` | `—` | 折叠分组下拉弹出层的受控开关状态。 |
| `OnDropDownOpenChange` | `Action<bool>?` | `—` | 折叠分组下拉弹出层打开或关闭时的回调。 |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `—` | 将分组内命令执行事件向上冒泡至所属 `Ribbon` 的回调。 |
| `OnToggleQuickAccessPin` | `Action<string>?` | `—` | 固定或取消固定命令到快速访问工具栏的回调。 |
| `IsPinnedToQuickAccess` | `Func<string, bool>?` | `—` | 判断指定命令键是否已固定到快速访问工具栏的谓词。 |
| `ShowKeyTips` | `bool` | `—` | 为 `true` 时渲染 KeyTip 徽标。 |
| `KeyTipPrefix` | `string?` | `—` | 用于过滤与高亮匹配 KeyTip 徽标的当前前缀。 |
| `ShowTrailingDivider` | `bool` | `—` | 是否在分组尾部绘制细竖分割线（默认 `true`）。 |
| `LayoutMetrics` | `RibbonLayoutMetrics?` | `—` | 用于列打包测算的可选布局度量参数。 |
| `Class` | `string?` | `—` | 合并到分组根节点的附加 Tailwind 类名。 |

### `RibbonItemInvokedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ItemId` | `string` | `—` | 被触发命令或菜单项的标识符。 |
| `Label` | `string?` | `—` | 被触发命令或菜单项的显示标签。 |
| `Command` | `RibbonCommandItem?` | `—` | 原始 `RibbonCommandItem` 描述对象（如有）。 |
| `MenuItem` | `RibbonMenuItem?` | `—` | 当从下拉或拆分菜单触发时对应的 `RibbonMenuItem`。 |
| `Source` | `string` | `—` | 触发来源标识（如 `"ribbon"`、`"quick-access"`、`"group-dropdown"`、`"keytip"`）。 |

### `RibbonItemSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 仅图标紧凑按钮，一列最多纵向堆叠三行。 |
| `Medium` | `1` | 图标+文字水平紧凑按钮，一列最多纵向堆叠三行。 |
| `Large` | `2` | 图标在上文字在下的全高纵向大按钮，单独占有一列。 |

### `RibbonLayoutMetrics`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ContentHeight` | `double` | `—` | 分组内命令区域总高度（默认可容纳三行 24 px 堆叠按钮）。 |
| `RowHeight` | `double` | `—` | 单个 `Medium` 或 `Small` 命令行的高度。 |
| `MaxStackedRows` | `int` | `—` | 单列最多堆叠的 `Medium`/`Small` 命令数（2 或 3，默认 3）。 |
| `ColumnSpacing` | `double` | `—` | 分组内各命令列之间的水平间距。 |
| `GroupSpacing` | `double` | `—` | 选项卡内相邻分组之间的水平间距。 |
| `GroupChromeWidth` | `double` | `—` | 分组内容宽度之外的水平边框与内边距开销。 |
| `LargeMinWidth` | `double` | `—` | `Large` 纵向大按钮的最小宽度。 |
| `SmallButtonWidth` | `double` | `—` | `Small` 仅图标按钮的基础宽度。 |
| `MediumBaseWidth` | `double` | `—` | `Medium` 水平按钮不含标签文字的基础宽度（图标与左右内边距）。 |
| `CharWidth` | `double` | `—` | `Medium` 标签与分组标题的平均每字符逻辑宽度。 |
| `LargeCharWidth` | `double` | `—` | `Large` 按钮标签的平均每字符逻辑宽度。 |
| `DropDownChevronWidth` | `double` | `—` | 为下拉箭头预留的额外宽度。 |
| `SplitChevronWidth` | `double` | `—` | `Medium`/`Small` 拆分按钮次级下拉段预留的额外宽度。 |
| `SeparatorWidth` | `double` | `—` | 纵向 `RibbonSeparator` 列占用的宽度。 |
| `CollapsedMinWidth` | `double` | `—` | 折叠分组下拉按钮的最小宽度。 |
| `LauncherWidth` | `double` | `—` | 分组带对话框启动器按钮时在页脚行预留的宽度。 |
| `DefaultCustomWidth` | `double` | `—` | 自定义嵌入节点未设置实测宽度时的兜底宽度。 |

### `RibbonMenuItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 菜单项唯一标识符。 |
| `Label` | `string` | `—` | 菜单项显示文本与无障碍名称。 |
| `Icon` | `SvgDocument?` | `—` | 可选的 24×24 描边 `SvgDocument` 图标。 |
| `Description` | `string?` | `—` | 可选的菜单项副标题说明。 |
| `Shortcut` | `string?` | `—` | 显示在右侧的可选快捷键文本。 |
| `IsSeparator` | `bool` | `—` | 为 `true` 时渲染为菜单水平分隔线。 |
| `IsEnabled` | `bool` | `—` | 菜单项是否可点击（默认 `true`）。 |
| `IsChecked` | `bool` | `—` | 可勾选菜单项的选中对勾状态。 |
| `IsDanger` | `bool` | `—` | 为破坏性操作应用危险语义样式。 |
| `OnClick` | `Action?` | `—` | 点击菜单项时执行的回调。 |

### `RibbonQuickAccessPlacement`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Above` | `0` | 渲染在选项卡条上方的紧凑工具栏条中。 |
| `Below` | `1` | 紧贴功能区命令区下方渲染紧凑工具栏条。 |

### `RibbonSelectionChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | 切换前选中的选项卡索引，无则为 `-1`。 |
| `NewIndex` | `int` | `—` | 切换后选中的选项卡索引，无则为 `-1`。 |
| `OldTab` | `RibbonTab?` | `—` | 切换前选中的选项卡对象，或 `null`。 |
| `NewTab` | `RibbonTab?` | `—` | 切换后选中的选项卡对象，或 `null`。 |

### `RibbonTab`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 选项卡唯一标识符。 |
| `Header` | `string` | `—` | 显示在选项卡条中的标题文字。 |
| `KeyTip` | `string?` | `—` | 在 KeyTip 模式下显示的可选键盘提示码（如 `"H"`、`"PT"`）。 |
| `ContextualGroup` | `string?` | `—` | 可选的上下文分组标题（如 `"Picture Tools"`、`"Table Design"`），非空即标记为上下文选项卡。 |
| `ContextualAccent` | `string?` | `—` | 为该上下文选项卡横幅及指示器着色的可选 CSS 颜色或 Arc 变量。 |
| `IsVisible` | `bool` | `—` | 选项卡是否在选项卡条中可见（默认 `true`）。 |
| `IsEnabled` | `bool` | `—` | 选项卡是否允许被选中（默认 `true`）。 |
| `Groups` | `IReadOnlyList<RibbonGroup>` | `—` | 选中此选项卡时展示的有序命令分组列表。 |
| `IsContextual` | `bool` | `—` | 当 `ContextualGroup` 非空时为 true。 |
| `CanSelect` | `bool` | `—` | 当 `IsVisible` 与 `IsEnabled` 均为 `true` 时为 true。 |

## 相关组件

- [停靠布局](/arc/dock-layout)：常置于 `Ribbon` 下方的 IDE 级停靠工作区。
- [命令面板](/arc/command-palette)：与桌面功能区相辅相成的键盘优先命令检索框。
- [按钮组](/arc/button-group)：无需完整功能区时的轻量级关联操作组。
- [选项卡](/arc/tabs)：不含分组命令带的纯视图切换控件。
- [下拉菜单](/arc/dropdown-menu)：功能区下拉与拆分触发器底层使用的菜单弹层。

## 源码

- `src/AwA.Arc.Ribbon/Ribbon/Ribbon.cs`
- NuGet 包：`AwAUI.Arc.Ribbon`
