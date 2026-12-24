---
title: "停靠布局"
summary: "IDE 级停靠工作区，支持嵌套可调分割窗格、文档与工具标签页、四向自动隐藏边栏、浮动窗口/卡片、Ctrl+Tab MRU 切换器与 AOT 安全 JSON 布局持久化。"
---

<Demo name="Interactive IDE Workspace" />

## 何时使用

`DockLayout` 围绕中央 `DockDocumentArea` 与四周的工具面板分组构建完整的 IDE 级工作台。用户可以通过五向罗盘指示器拖拽重排或停靠面板，将面板分离为浮动卡片或原生窗口，将工具折叠到四条边的自动隐藏条中，使用 `Ctrl+Tab` 切换最近使用的面板，并将整个布局保存为 AOT 安全的 JSON 快照。

- **IDE、代码编辑器与工作室工具**：在可调大小的资源管理器、搜索、终端、输出和检查器面板之间维护持久化文档区。
- **交易终端与可观测性工作台**：将多个长期存活的监控图表、订单簿或日志窗格并排摆放，由操作人员自由编排。
- **需保留组件状态的多文档应用**：`DockPane` 在分组或浮动窗口间移动时保持同一实例并重新挂载，滚动位置与输入选区不会丢失。
- **可持久化的用户工作区**：使用 `SaveLayout()` 保存分割权重、激活标签、自动隐藏边栏和浮动窗口几何位置，并在下次启动时通过 `LoadLayout()` 还原。

## 何时不用

- **两三个无需重排或浮动的固定窗格**：请使用 [可调面板](/arc/resizable-panels)，无需引入标签条与停靠外壳。
- **单层级视图切换**：在卡片或页面内切换同级视图时，请使用 [选项卡](/arc/tabs)。
- **临时弹出的浮层面板**：用完即关的检查器、确认框或表单请使用 [弹出层](/arc/popover)、[抽屉](/arc/drawer) 或 [对话框](/arc/dialog)。

## 用法

安装 `AwAUI.Arc.Dock`，并在应用启动时注册 Arc 主题令牌与停靠控件：

```bash
dotnet add package AwAUI.Arc.Dock
```

```csharp
ArcTheme.Register();
AwA.Arc.Dock.ArcDockControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

在代码中构建 `DockWorkspace` 模型并绑定到 `<DockLayout />`：

```xml
@using AwA.Arc.Dock

<div class="h-[520px] w-full">
    <DockLayout Workspace="@_workspace"
                FloatingMode="@DockFloatingMode.Overlay"
                ShowDockIndicators="true"
                OnActivePaneChanged="@HandleActivePaneChanged"
                OnLayoutChanged="@HandleLayoutChanged" />
</div>
```

### 编程式 C# 用法

组合 `DockSplit`、`DockGroup`、`DockDocumentArea` 与 `DockPane` 树，并借助 `SaveLayout()` / `LoadLayout()`（底层调用 `DockLayoutSerializer` 与 `DockLayoutLoader`）实现 AOT 安全持久化：

```csharp
using AwA.Arc.Dock;
using AwAUI.UI;

var explorer = new DockPane("explorer", "Explorer", () => new Text("src/"))
{
    Icon = ArcIcons.Folder,
    PreferredEdge = DockEdge.Left,
};
var mainDoc = new DockPane("doc-main", "Program.cs", () => new Text("Console.WriteLine();"))
{
    Icon = ArcIcons.FileCode,
    IsDirty = true,
};
var terminal = new DockPane("terminal", "Terminal", () => new Text("$ dotnet build"))
{
    Icon = ArcIcons.Terminal,
    PreferredEdge = DockEdge.Bottom,
};

var workspace = new DockWorkspace
{
    Root = new DockSplit(
        DockOrientation.Horizontal,
        new DockGroup(DockGroupKind.Tool, explorer) { Size = 24 },
        new DockSplit(
            DockOrientation.Vertical,
            new DockDocumentArea(new DockGroup(DockGroupKind.Document, mainDoc)) { Size = 72 },
            new DockGroup(DockGroupKind.Tool, terminal) { Size = 28 })
        { Size = 76 }),
};

var layout = new DockLayout
{
    Workspace = workspace,
    Class = "w-full h-[520px]",
    OnLayoutChanged = _ => savedJson = layout.SaveLayout(),
};
```

### 拖拽停靠、浮动与自动隐藏

- **五向罗盘与边缘停靠**：将标签拖出标签条阈值后会激活 `DockDragSession`，展示中心、分割（`Left`、`Right`、`Top`、`Bottom`）与工作区外缘（`RootLeft`、`RootRight`、`RootTop`、`RootBottom`）落点提示，并实时渲染半透明预览框。将 `ShowDockIndicators` 设为 `false` 可隐藏罗盘，仅凭边缘距离完成静默停靠。
- **浮动模式**：`DockFloatingMode.Overlay` 在布局视口内渲染浮起卡片；`DockFloatingMode.Window` 通过 `IDockFloatingWindowHost` 提升为原生操作系统窗口（当 `FloatingWindowHost` 为 `null` 或不受支持时自动回退到视口内卡片）；`DockFloatingMode.Auto` 跟随各个 `DockFloat.Mode`；`DockFloatingMode.Disabled` 则禁止分离浮动。
- **自动隐藏边栏与滑出抽屉**：工具面板可折叠到 `Left`、`Right`、`Top`、`Bottom` 四条边栏之一。点击边栏按钮会滑出记忆了 `Extent` 尺寸的 `DockAutoHideFlyout` 抽屉，固定后可回到原 `PreviousGroupId`。
- **工作区锁定**：设置 `IsLocked="true"` 会锁定拖拽、调整大小、浮动、自动隐藏与关闭操作，同时保持面板激活与查看可用。

## 结构与状态

1. **四向自动隐藏边栏**：位于布局四周边缘的收起条，承载 `DockAutoHideEntry` 触发按钮。
2. **主工作区舞台**：由 `DockSplit` 与 `DockGroup` 递归构成，中央为 `DockDocumentArea`（无文档时展示 `EmptyDocumentContent`），或展示当前最大化的分组/面板。
3. **展开的自动隐藏抽屉**：从对应 `DockEdge` 滑出的浮层面板，附带固定与关闭按钮。
4. **浮动层**：按 `ZOrder` 排序的 `DockFloat` 覆盖卡片（或由 `FloatingWindowHost` 托管的原生窗口）。
5. **拖拽指示层与 MRU 切换器**：半透明落点预览矩形（`PreviewRect`）、可选五向罗盘与 `Ctrl+Tab` 唤起的 `DockPaneSwitcher`。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到布局根节点，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性，`OnActivePaneChanged` 与 `OnLayoutChanged` 使用标准 C# 委托回调。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`DockLayout` 对分割条拖拽、自动隐藏抽屉滑出、浮动卡片进场和预览框位置变化提供流畅过渡，并遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）。**Reduced** 模式下空间位移会收束为短暂透明淡入淡出，**Off** 模式下所有状态切换立即生效。

## 无障碍与键盘

- 每个分组提供清晰的标签页导航与焦点环；同一页面包含多个工作区时，建议通过 `Rest` 为 `DockLayout` 提供描述性 `aria-label`。
- 在工作区内任意位置按 `Ctrl+Tab` / `Ctrl+Shift+Tab` 可按最近使用（MRU）顺序快速切换面板。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Ctrl+Tab` | 打开 MRU `DockPaneSwitcher`，按住 `Ctrl` 期间继续切换上一个/下一个面板。 |
| `Ctrl+Shift+Tab` | 在 MRU `DockPaneSwitcher` 列表中反向移动选中项。 |
| `Enter` | 提交当前高亮的 MRU 面板并激活它。 |
| `Escape` | 取消进行中的拖拽会话、关闭 MRU 切换器、收起展开的自动隐藏抽屉或还原最大化面板。 |

## 响应式与性能说明

- **比例分配**：嵌套的 `DockSplit` 按比例分配父容器空间而非依赖固定视口断点，因此无论在全屏窗口还是嵌入式侧栏中都能自适应缩放。
- **NativeAOT 序列化**：`SaveLayout()` 与 `LoadLayout()` 依赖无反射的 `DockLayoutSerializer` 和 `DockLayoutLoader`，在裁剪和 NativeAOT 编译下可稳定工作。

## API 参考

`DockLayout` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FloatingMode` | `DockFloatingMode` | `DockFloatingMode.Overlay` | 浮动容器的呈现模式。 |
| `FloatingWindowHost` | `IDockFloatingWindowHost?` | `null` | 可选平台宿主，用于将 `Window` 模式面板提升为原生 OS 窗口；为空或不支持时回退到视口内浮层卡片。 |
| `IsLocked` | `bool` | `false` | 锁定所有拖拽、调整大小、浮动、自动隐藏与关闭交互。 |
| `ShowDockIndicators` | `bool` | `true` | 拖拽时显示五向罗盘与边缘停靠指示器。 |
| `Workspace` | `DockWorkspace?` | `null` | 拥有分割、分组、浮动容器、自动隐藏条与 MRU 栈的根停靠模型。 |
| `EmptyDocumentContent` | `Node?` | `null` | `DockDocumentArea` 为空时展示的兜底节点。 |
| `OnActivePaneChanged` | `Action<DockPane?>?` | `null` | 激活面板变化时触发的回调。 |
| `OnLayoutChanged` | `Action<DockLayoutChangedEventArgs>?` | `null` | 工作区布局发生变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到停靠布局根节点的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |
| `DragSession` | `DockDragSession` | `活跃会话` | 只读属性，暴露当前拖拽会话状态供宿主检查或测试使用。 |

## 配套类型

### `DockAutoHideEntry`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Pane` | `DockPane` | `—` | 被自动隐藏的面板。 |
| `Edge` | `DockEdge` | `—` | 承载该条目的边缘条位置。 |
| `Extent` | `double` | `—` | 记住的抽屉宽度（`Left`/`Right`）或高度（`Top`/`Bottom`），单位逻辑像素。 |
| `PreviousGroupId` | `string?` | `—` | 自动隐藏前所属分组的标识符（重新固定时使用）。 |
| `PreviousTabIndex` | `int` | `—` | 自动隐藏前在原分组中的标签页索引。 |
| `IsExpanded` | `bool` | `—` | 该条目的滑出抽屉当前是否处于展开状态。 |

### `DockDocumentArea`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `LayoutMode` | `DockDocumentLayoutMode` | `—` | 当前文档区布局模式（`Tabbed` 或 `Mdi`）。 |
| `MdiWindowStates` | `IReadOnlyDictionary<string, DockMdiWindowState>` | `—` | 在 `Mdi` 模式下记录各面板窗口的几何位置状态。 |
| `Root` | `DockNode?` | `—` | 文档区内部的根节点（文档 `DockGroup` 或 `DockSplit`）。 |
| `ChildNodes` | `IEnumerable<DockNode>` | `—` | 枚举文档区内的直接子节点。 |

### `DockDocumentLayoutMode`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Tabbed` | `0` | 文档以标签页分组与分割树形式排布（默认）。 |
| `Mdi` | `1` | 文档以可拖动、可调大小的重叠 MDI 子窗口形式托管。 |

### `DockDragSession`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsActive` | `bool` | `—` | 当前是否处于活跃拖拽会话中。 |
| `HasPassedThreshold` | `bool` | `—` | 指针移动距离是否已超过 `DragThreshold`。 |
| `DragThreshold` | `float` | `—` | 显示停靠指示器并提交拖拽前的最小逻辑像素移动阈值。 |
| `DraggedPane` | `DockPane?` | `—` | 正在拖拽的面板（或拖拽分组时的当前激活面板）。 |
| `DraggedGroup` | `DockGroup?` | `—` | 当 `IsGroupDrag` 为 true 时正在拖拽的整组对象。 |
| `SourceGroup` | `DockGroup?` | `—` | 拖拽发起时的原始分组。 |
| `SourceFloat` | `DockFloat?` | `—` | 若拖拽源于浮动卡片，则为其原始浮动容器。 |
| `IsGroupDrag` | `bool` | `—` | 为 true 时表示拖动整个分组而非单个标签页。 |
| `StartPosition` | `Point` | `—` | 拖拽起始时的指针坐标（布局局部坐标系）。 |
| `CurrentPosition` | `Point` | `—` | 当前指针坐标（布局局部坐标系）。 |
| `HoveredGroup` | `DockGroup?` | `—` | 当前指针悬停的目标 `DockGroup`（如有）。 |
| `HoveredGroupRect` | `Rect?` | `—` | `HoveredGroup` 在布局局部坐标系下的边界矩形。 |
| `WorkspaceRect` | `Rect` | `—` | 整个停靠工作区宿主在局部坐标系下的边界矩形。 |
| `ComputedDropZone` | `DockDropZone` | `—` | 根据指针位置或罗盘悬停计算出的目标落区。 |
| `PreviewRect` | `Rect?` | `—` | 计算出的半透明预览幽灵矩形（布局局部坐标系）。 |
| `TargetTabIndex` | `int?` | `—` | 拖入目标分组标签栏时的可选插入索引。 |
| `PointerId` | `long` | `—` | 当前拖拽会话捕获的指针 ID。 |

### `DockDropZone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Center` | `0` | 作为新标签页加入悬停的目标分组。 |
| `Left` | `1` | 拆分悬停分组并停靠到其左侧。 |
| `Right` | `2` | 拆分悬停分组并停靠到其右侧。 |
| `Top` | `3` | 拆分悬停分组并停靠到其上方。 |
| `Bottom` | `4` | 拆分悬停分组并停靠到其下方。 |
| `RootLeft` | `5` | 沿整个工作区最外侧左边缘停靠。 |
| `RootRight` | `6` | 沿整个工作区最外侧右边缘停靠。 |
| `RootTop` | `7` | 沿整个工作区最外侧上边缘停靠。 |
| `RootBottom` | `8` | 沿整个工作区最外侧下边缘停靠。 |
| `Float` | `9` | 分离为独立浮动窗口或卡片。 |

### `DockEdge`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 左侧自动隐藏边栏。 |
| `Right` | `1` | 右侧自动隐藏边栏。 |
| `Top` | `2` | 顶部自动隐藏边栏。 |
| `Bottom` | `3` | 底部自动隐藏边栏。 |

### `DockFloat`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 该浮动窗口或卡片的稳定标识符。 |
| `Title` | `string` | `—` | 显式标题；为空时回退为激活面板的标题。 |
| `Root` | `DockNode?` | `—` | 浮动窗口内的根停靠节点（不能是 `DockDocumentArea`）。 |
| `X` | `double` | `—` | 水平位置（逻辑像素）。 |
| `Y` | `double` | `—` | 垂直位置（逻辑像素）。 |
| `Width` | `double` | `—` | 宽度（逻辑像素）。 |
| `Height` | `double` | `—` | 高度（逻辑像素）。 |
| `Bounds` | `Rect` | `—` | 与 `X`、`Y`、`Width`、`Height` 同步的边界矩形。 |
| `ZOrder` | `int` | `—` | 相对于同级浮动卡片的堆叠层级顺序。 |
| `IsMaximized` | `bool` | `—` | 该浮动容器当前是否在工作区内最大化。 |
| `Mode` | `DockFloatingMode` | `—` | 该浮动容器的呈现模式。 |
| `Workspace` | `DockWorkspace?` | `—` | 所属的 `DockWorkspace`，未挂载时为 `null`。 |

### `DockFloatingMode`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 依据宿主能力自动选择浮层卡片或原生窗口。 |
| `Window` | `1` | 优先采用独立浮动窗口呈现。 |
| `Overlay` | `2` | 将浮动面板渲染为布局边界内的浮起覆盖卡片。 |
| `Disabled` | `3` | 禁用面板浮动分离功能。 |

### `DockGroup`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Panes` | `IReadOnlyList<DockPane>` | `—` | 在此分组中以标签页展示的有序面板集合。 |
| `Kind` | `DockGroupKind` | `—` | 分组角色（`Tool` 或 `Document`）。 |
| `IsDocumentGroup` | `bool` | `—` | `Kind` 为 `DockGroupKind.Document` 时为 true。 |
| `IsEmpty` | `bool` | `—` | 分组内无任何面板时为 true。 |
| `ActivePaneId` | `string?` | `—` | 当前分组内激活面板的 Id；为空时为 `null`。 |
| `ActivePane` | `DockPane?` | `—` | 当前分组内激活的 `DockPane` 实例；为空时为 `null`。 |
| `ChildNodes` | `IEnumerable<DockNode>` | `—` | 枚举分组包含的子节点集合。 |

### `DockGroupKind`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Tool` | `0` | 工具窗口分组（如资源管理器、终端、属性检查器）。 |
| `Document` | `1` | 位于 `DockDocumentArea` 内的文档编辑器分组。 |

### `DockLayoutChangeKind`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Move` | `0` | 面板或分组移动到新的分组或分割位置。 |
| `Close` | `1` | 面板关闭并从工作区移除。 |
| `Open` | `2` | 工作区中打开了新的面板。 |
| `Float` | `3` | 面板或分组分离为浮动窗口或卡片。 |
| `Dock` | `4` | 浮动容器重新停靠回主工作区树。 |
| `AutoHide` | `5` | 工具面板折叠到外缘自动隐藏边栏。 |
| `Pin` | `6` | 自动隐藏面板重新固定回停靠分组。 |
| `Resize` | `7` | 分割条或浮动容器尺寸发生变化。 |
| `Activate` | `8` | 激活面板选择发生变化。 |
| `Maximize` | `9` | 分组或面板最大化填满工作区舞台。 |
| `Restore` | `10` | 最大化的分组或面板恢复为常规尺寸。 |
| `Reorder` | `11` | 分组内的标签页顺序被重排。 |
| `Load` | `12` | 从 JSON 快照加载并还原了工作区布局。 |
| `Structure` | `13` | 工作区树发生常规结构性变更。 |

### `DockLayoutChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `DockLayoutChangeKind` | `—` | 本次布局变更的类型分类。 |
| `Pane` | `DockPane?` | `—` | 涉及本次布局变更的主要 `DockPane`（如适用）。 |

## 相关组件

- [可调面板](/arc/resizable-panels)：无需标签条与停靠外壳的固定行列分割窗格。
- [选项卡](/arc/tabs)：卡片和设置页内的轻量级单层视图切换器。
- [功能区](/arc/ribbon)：常与 `DockLayout` 搭配置于工作台顶部的响应式 Office 命令功能区。
- [工作流画布](/arc/workflow-canvas)：支持类型化端口、贝塞尔/正交连线、小地图、缩放控制、自动排布、剪贴板与撤销重做的节点流程图编辑器。
- [数据网格（电子表格）](/arc/spreadsheet-grid)：支持万行虚拟滚动、冻结列/行、分组聚合、行内编辑、智能填充、查找与 CSV/TSV/JSON/XLSX 导出的电子表格级数据网格。

## 源码

- `src/AwA.Arc.Dock/Components/DockLayout.cs`
- NuGet 包：`AwAUI.Arc.Dock`
