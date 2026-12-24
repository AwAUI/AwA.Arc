---
title: "树视图"
summary: "支持手风琴弹簧动效、滑动选中高亮胶囊、文件类型图标着色、异步懒加载、拖拽重排与上下文菜单的层级导航树。"
---

<Demo name="File tree" />

## 何时使用

`TreeView` 以可折叠的导航树结构呈现嵌套条目（如文件夹与文件、文档目录或组织架构）。它内置平滑的手风琴展开/收起行弹簧、跨行平滑滑动的选中高亮胶囊、基于 OKLAB 的文件类型图标着色（`.cs`/`.ts`/`.tsx`、`.css`/`.awaui`、`.md`、`.json`）、`FileNodeStatus` 状态指示徽标、保留祖先路径的搜索栏（`ShowSearch`）、异步懒加载子项（`LoadChildrenAsync`）、目录拖拽重排（`Draggable`）以及节点右键上下文菜单（`ContextMenuItems`）。

- **代码仓库与文件浏览器**：与 [代码块](/arc/code-block) 或 [代码编辑器](/arc/code-editor) 并排布局，依据文件扩展名自动渲染色彩区分并展示同步/修改状态（`FileNodeStatus`）。
- **文档与知识库侧边导航**：省略 `SelectedId` 即可在非受控模式下运行，并通过 `DefaultExpandedIds` 默认展开当前阅读路径。
- **支持拖拽整理的工作区目录**：启用 `Draggable="true"` 搭配 `CanDrop` 校验与 `OnMoveNode` 回调，允许用户直接拖拽文件或文件夹调整层级归属。
- **按需加载的远程目录树**：为远端目录节点设置 `HasChildren: true` 并接入 `LoadChildrenAsync`，展开时自动请求子节点并支持失败重试。

## 何时不用

- **每个节点还需展示多列字段**（如大小、负责人、预算或可排序数字）：使用 [树表格](/arc/tree-table)。
- **需要按键展开、搜索和复制 JSONPath 的 JSON 文档**：使用 [JSON 查看器](/arc/json-viewer)。
- **由用户手动调整顺序的扁平列表**：使用 [可排序列表](/arc/reorderable-list)。
- **少量从上到下阅读的可折叠内容区块**：使用 [手风琴](/arc/accordion)。
- **在页面顶部展示当前所在层级路径**：使用 [面包屑](/arc/breadcrumb)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与表格控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<TreeView Items="@_items"
          DefaultExpandedIds="@(new[] { "root", "pickers", "charts" })"
          SelectedId="@_selected.Value"
          SelectedIdChanged="@(id => _selected.Value = id)" />

@code {
    readonly State<string> _selected = new("color-picker");
}
```

### 命令式 C# 用法

```csharp
var tree = new TreeView
{
    DefaultExpandedIds = ["src", "pickers"],
    SelectedId = "color-picker",
    ShowGuides = true,
    ShowIcons = true,
    SelectedIdChanged = id => LoadFilePreview(id),
    Items =
    [
        new TreeNodeItem("src", "src/AwA.Arc", ArcIcons.Folder,
        [
            new TreeNodeItem("pickers", "Pickers", ArcIcons.Folder,
            [
                new TreeNodeItem("calendar", "Calendar.cs", ArcIcons.FileCode, Status: FileNodeStatus.Synced),
                new TreeNodeItem("color-picker", "ColorPicker.cs", ArcIcons.FileCode, Status: FileNodeStatus.Modified),
            ]),
        ]),
    ],
};
```

### 结构剖析

1. **可选搜索栏**（`ShowSearch`、`SearchPlaceholder`、`FilterQuery`）：渲染在树上方的即时过滤框，过滤时自动保留命中节点的祖先路径，并对外暴露 `DirectFilterMatchCount` 与无匹配时的 `EmptyMessage`。
2. **行槽位与滑动选中胶囊**（行槽高 `38 px`、行本体高 `36 px`）：当 `SelectedId` 变化时，背景高亮胶囊通过 `ArcMotionPresets.Morph` 在行间垂直滑动，全程无需重建 DOM。
3. **层级缩进与分支引导线**（`ShowGuides`）：垂直引导线将嵌套子节点与父文件夹对齐连接，并在展开时平滑显露。
4. **旋转箭头与文件类型图标**（`ShowIcons`）：展开/收起时折叠箭头在 `0° ↔ 90°` 之间弹簧旋转，文件夹图标触发微缩放弹出（`0.6 → 1`），代码、样式、Markdown 与 JSON 文件自动应用 OKLAB 图标着色。
5. **状态徽标、胶囊徽标与元数据**（`TreeNodeItem.Status`、`Badge`、`Metadata`）：行尾可选显示同步/修改/错误状态徽标（`FileNodeStatus`）、文本徽标或弱化元信息。

### 文档仓库浏览器

省略 `SelectedId` 即可在轻量级非受控模式下使用 `TreeView`，适合文档侧边栏与静态目录树，通过 `DefaultExpandedIds` 将初始展开范围聚焦在常用目录上。

<Demo name="Docs repository browser" />

```csharp
new TreeView
{
    Items = docsItems,
    DefaultExpandedIds = ["docs", "components"],
};
```

### 搜索、懒加载、拖拽与上下文菜单

- **内置搜索**：开启 `ShowSearch="true"`（或外部绑定 `FilterQuery` / `FilterQueryChanged`）执行保留祖先目录的过滤，也可通过 `SetFilterQuery(query)` 以代码驱动搜索。
- **异步懒加载**：为节点设置 `HasChildren = true` 与 `LoadChildrenAsync`，并可通过 `RetryLoadChildrenAsync(id)` 或 `ReloadChildrenAsync(id)` 重试或刷新子节点。
- **拖拽移动与右键菜单**：开启 `Draggable="true"` 并配置 `CanDrop` 与 `OnMoveNode` 实现目录重挂；提供 `ContextMenuItems` 后可通过右键、`Ctrl+点击`、`Shift+F10` 或 `ContextMenu` 键弹出节点上下文菜单。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **手风琴行弹簧与错峰滑入**：展开或收起文件夹时，行高通过 `ArcMotionPresets.Smooth` 在 `0 ↔ 38 px` 间弹簧过渡，子行以 `35 ms` 错峰横向滑入（`x: -6 px → 0`），文件夹图标弹出（`scale 0.6 → 1`），箭头以快速弹簧旋转（`0° ↔ 90°`），动画期间零逐帧 DOM 重建。
- **平滑滑动选中胶囊**：`SelectedId` 切换时，选中高亮胶囊通过 `ArcMotionPresets.Morph` 滑向新选中行。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevel`）：**Full** 播放全部弹簧与错峰过渡，**Reduced** 退化为无位移和缩放的快速淡入淡出，**Off** 立即直达目标状态且零计时器开销。

## 无障碍与键盘

- **ARIA 属性**：节点暴露 `aria-expanded`、`aria-selected`、`aria-level`、`aria-busy`（异步加载期间）与 `aria-label`，装饰性图标及引导线设置 `aria-hidden="true"`。
- **键盘导航与上下文菜单**：完整支持 WAI-ARIA 树形键盘导航，并在配置 `ContextMenuItems` 时支持 `Shift+F10` / `ContextMenu` 唤起菜单。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 将焦点移至上一行或下一行可见节点（到达首尾时循环）。 |
| `ArrowRight` | 展开已收起的文件夹；若文件夹已展开，则进入其第一个子节点。 |
| `ArrowLeft` | 收起已展开的文件夹；否则返回其父文件夹节点。 |
| `Home` / `End` | 跳至第一行或最后一行可见节点。 |
| `Shift+F10` / `ContextMenu` | 当配置了 `ContextMenuItems` 时打开当前聚焦节点的上下文菜单。 |
| `Escape` | 当正在执行拖拽移动时取消拖拽操作。 |

## API 参考

`TreeView` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Draggable` | `bool` | `false` | 是否启用节点在目录之间的拖拽移动与重新挂载。 |
| `EmptyMessage` | `string` | `"No matching items."` | 树为空或搜索无匹配节点时显示的提示文本。 |
| `FilterQuery` | `string?` | `null` | 受控搜索过滤关键字；为 null 时由组件内部管理过滤状态。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选实例级动效级别覆盖。 |
| `SearchPlaceholder` | `string` | `"Search files..."` | 内置搜索输入框的占位文本。 |
| `SelectedId` | `string?` | `null` | 受控选中节点 ID；省略或设为 null 时进入非受控模式。 |
| `ShowGuides` | `bool` | `true` | 是否绘制父节点分支的垂直缩进引导线。 |
| `ShowIcons` | `bool` | `true` | 是否显示文件夹与带 OKLAB 类型着色的文件图标。 |
| `ShowSearch` | `bool` | `false` | 是否在树上方显示内置的保留祖先路径搜索框。 |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | 首次渲染时默认展开的节点 ID 集合。 |
| `Items` | `IReadOnlyList<TreeNodeItem>` | `[]` | 根节点集合，支持递归 `Children`、图标与状态徽标。 |
| `CanDrop` | `Func<TreeNodeItem, TreeNodeItem?, bool>?` | `null` | 拖拽放置校验回调 `(draggedNode, targetParentOrNull) => allowDrop`。 |
| `ContextMenuItems` | `Func<TreeNodeItem, IReadOnlyList<ArcMenuItem>>?` | `null` | 右键或 `Shift+F10`/`ContextMenu` 触发的节点上下文菜单项工厂。 |
| `FilterQueryChanged` | `Action<string>?` | `null` | 搜索关键字变化时触发的回调。 |
| `LoadChildrenAsync` | `Func<TreeNodeItem, CancellationToken, Task<IReadOnlyList<TreeNodeItem>>>?` | `null` | 展开 `HasChildren` 为 true 且尚未加载子节点的目录时触发的异步加载委托。 |
| `OnMoveNode` | `Action<TreeNodeItem, TreeNodeItem?>?` | `null` | 节点被拖拽移动到新父目录（根目录为 `null`）后触发。 |
| `OnReady` | `Action<TreeView>?` | `null` | 挂载后触发一次的可选生命周期回调。 |
| `SelectedIdChanged` | `Action<string>?` | `null` | 选中任意树节点时触发的回调。 |
| `Class` | `string?` | `null` | 合并到树面板根节点的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |
| `ContextMenuNodeId` | `string?` | `null` | 只读属性，当前已打开上下文菜单的节点 ID。 |
| `DirectFilterMatchCount` | `int` | `0` | 只读属性，最近一次构建中直接命中搜索条件的节点数。 |

## 配套类型

### `ArcMenuItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | 可选的菜单项唯一标识。 |
| `Label` | `string` | `—` | 菜单项显示的文本标签。 |
| `Shortcut` | `string?` | `null` | 可选的右侧快捷键提示文本。 |
| `Icon` | `SvgDocument?` | `null` | 可选的前置图标，显示在 `Label` 左侧。 |
| `Danger` | `bool` | `false` | 是否使用危险态（删除/警告）前景色样式。 |
| `IsSeparator` | `bool` | `false` | 为 true 时渲染为水平分隔线而非可点击菜单项。 |
| `IsEnabled` | `bool` | `true` | 控制该菜单项是否允许点击激活。 |
| `OnClick` | `Action?` | `null` | 点击或激活该菜单项时触发的回调。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整的手风琴展开弹簧、箭头旋转与滑动选中胶囊动效。 |
| `Reduced` | `1` | 减弱动效：保留快速淡入淡出，禁用缩放、错峰与高度弹簧。 |
| `Off` | `2` | 禁用所有动画计时器，展开与选中切换立即生效。 |

### `FileNodeStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不显示文件状态徽标。 |
| `Synced` | `1` | 已同步，状态正常无改动。 |
| `Syncing` | `2` | 正在同步或索引中。 |
| `Modified` | `3` | 本地存在未保存或未提交的修改。 |
| `Conflict` | `4` | 存在需要处理的合并或同步冲突。 |
| `ReadOnly` | `5` | 节点处于只读锁定状态。 |
| `Error` | `6` | 校验、构建或同步过程中发生错误。 |

### `TreeNodeItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定唯一节点标识，用于展开状态、选中追踪与动画键值。 |
| `Label` | `string` | `—` | 节点主显示名称（扩展名将自动触发 OKLAB 图标着色）。 |
| `Icon` | `SvgDocument?` | `null` | 可选自定义图标，覆盖默认的文件夹/文件图标。 |
| `Children` | `IReadOnlyList<TreeNodeItem>?` | `null` | 可选嵌套子节点列表（设置后该节点视为文件夹）。 |
| `HasChildren` | `bool` | `false` | 标记该节点支持在 `Children` 为空时通过 `LoadChildrenAsync` 异步懒加载。 |
| `Status` | `FileNodeStatus` | `FileNodeStatus.None` | 可选行尾文件同步状态徽标。 |
| `Badge` | `string?` | `null` | 可选节点尾部自定义胶囊徽标文本。 |
| `Metadata` | `string?` | `null` | 可选次要弱化元数据文本（如文件大小或修改时间）。 |

## 相关组件

- [树表格](/arc/tree-table)：支持列排序、数值汇总与三态选择的层级数据表格。
- [代码块](/arc/code-block)：常置于 `TreeView` 旁用于只读源码预览的代码查看器。
- [JSON 查看器](/arc/json-viewer)：支持语法着色与 JSONPath 复制的可折叠 JSON 检查器。
- [手风琴](/arc/accordion)：无需深层树形模型的折叠内容分区组件。
- [面包屑](/arc/breadcrumb)：在页面顶部显示当前层级路径的导航条。

## 源码

- `src/AwA.Arc.Tables/Tables/TreeView.cs`
- NuGet 包：`AwAUI.Arc`
