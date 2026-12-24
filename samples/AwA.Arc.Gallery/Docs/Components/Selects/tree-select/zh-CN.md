---
title: "树选择"
summary: "支持单选/多选、级联三态复选框、异步懒加载与保留祖先路径搜索的下拉树形选择器。"
---

<Demo name="Cascading multi-select organization tree" />

## 何时使用

`TreeSelect` 用于在紧凑的下拉触发器中从嵌套层级树里选择一个节点或一组级联节点。在顶部搜索框中输入时，控件会过滤并高亮匹配文字、自动保留并展开匹配节点的祖先路径，并提供匹配计数与上下跳转按钮（`1/N`），同时支持异步按需加载子节点。

- **组织架构、部门与小组选取**：在 `TreeSelectMode.Multiple` 模式下勾选父级部门，即可级联选中其下所有可用团队；部分勾选的父节点自动呈现三态（`mixed`）短横线。
- **文件、目录与代码仓库路径**：在 `Single` 模式下开启 `LeafOnly="true"` 与 `ShowFullPath="true"`，限制只能选中终端文件并在触发器展示完整路径。
- **权限范围与类目树汇总**：通过 `CheckStrategy`（`Leaves`、`Parents`、`All`）控制多选输出结果的聚合粒度。
- **超大规模或远程树形目录**：为占位父节点设置 `HasChildren: true` 并传入 `LoadChildrenAsync`，在展开时异步拉取子节点，内置加载动画与失败重试。

## 何时不用

- **固定 2–5 层且需要横向对比同级列表**：请使用 [级联选择器](/arc/cascader)。
- **扁平列表单选或多选**：请使用 [下拉选择](/arc/select) 或 [多选](/arc/multi-select)。
- **需要常驻页面展示的树形导航或目录**：请使用 [树形视图](/arc/tree-view)。
- **需要多列表格与分页检索的主数据**：请使用 [表格查找](/arc/lookup)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<TreeSelect Nodes="_orgTree"
            SelectionMode="TreeSelectMode.Multiple"
            CheckStrategy="TreeSelectCheckStrategy.Parents"
            Values="@_selectedUnits.Value"
            ValuesChanged="next => _selectedUnits.Value = next"
            ExpandDepth="1"
            Placeholder="选择团队..." />

@code {
    readonly State<IReadOnlyList<string>> _selectedUnits = new((IReadOnlyList<string>)["eng-ui"]);
    readonly TreeSelectNode[] _orgTree =
    [
        new("eng", "工程部", ArcIcons.Code, Children:
        [
            new("eng-ui", "UI 平台", ArcIcons.Layers),
            new("eng-rt", "运行时核心", ArcIcons.Cpu),
        ]),
        new("design", "设计系统", ArcIcons.Palette, Children:
        [
            new("des-arc", "Arc 令牌", ArcIcons.Sparkles),
        ]),
    ];
}
```

### 编程式 C# 用法

```csharp
var folderPicker = new TreeSelect
{
    Nodes = rootFolders,
    SelectionMode = TreeSelectMode.Single,
    LeafOnly = true,
    ShowFullPath = true,
    PathSeparator = " / ",
    ExpandDepth = -1,
    LoadChildrenAsync = async (node, ct) => await api.GetChildrenAsync(node.Value, ct),
    ValueChanged = path => OpenTargetFolder(path),
};
```

### 结构说明

1. **触发器**：`role="combobox"` 按钮；单选模式下展示节点名称或拼接后的完整路径，多选模式下展示可移除芯片与 `"+N"` 折叠徽章，并带有可选清除按钮（`IsClearable`）与旋转下拉箭头。
2. **搜索与匹配导航栏**（`IsSearchable`）：打开后自动聚焦的搜索框，命中时展示当前索引/总匹配数徽章（如 `"1/3"`）以及上/下跳转按钮，自动将匹配节点滚动至可视区域。
3. **树形列表区**：最大高度 `max-h-64` 的 `role="tree"` 可滚动容器，配备 `ArcListHighlight` 滑动高亮；每行按 `depth * 16 + 8` px 缩进，包含展开箭头、可选三态复选框、节点图标、高亮匹配文本，以及异步懒加载时的加载中/错误重试行。

### 单选、仅选叶子节点与显示完整路径

在 `TreeSelectMode.Single` 模式下，点击节点即提交 `Value` 并关闭下拉面板。开启 `LeafOnly = true` 后，点击父节点仅会切换展开/收起而不提交选择；开启 `ShowFullPath = true` 后，触发器会用 `PathSeparator`（默认 `" / "`）连接从根节点到已选节点的完整路径。

<Demo name="Single selection, LeafOnly & ShowFullPath" />

### 勾选回填策略对比与禁用状态

在 `TreeSelectMode.Multiple` 模式下，`CheckStrategy` 决定写入 `Values` / `ValuesChanged` 及显示在触发器标签中的节点粒度：
- **`Leaves`**（默认）：仅输出被勾选的叶子节点。
- **`Parents`**：当父节点下所有可用后代均被勾选时，折叠为仅输出父节点本身。
- **`All`**：输出所有处于全选状态的父节点与叶子节点。

设置 `Disabled = true` 可禁用整个控件；为单个 `TreeSelectNode` 设置 `IsEnabled: false` 可锁定特定节点，父节点级联全选或反选时会自动保留其原有状态。

<Demo name="Check strategy comparison & disabled" />

## 动效

- 下拉树面板使用 `animate-arc-menu-in` / `animate-arc-menu-out` 进出场过渡，节点展开箭头与触发器箭头通过 `arc-chevron` 平滑旋转。
- `ArcListHighlight` 滑动高亮会随指针悬停与键盘焦点在可见树行之间顺滑移动。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用菜单动画、箭头旋转与高亮滑动，**Reduced** 退化为短促淡入淡出，**Off** 立即完成切换。

## 无障碍与键盘

- 触发器带有 `role="combobox"` 与 `aria-expanded`；树容器带有 `role="tree"`，多选模式下附加 `aria-multiselectable="true"`。
- 每一行带有 `role="treeitem"`、`aria-level`、`aria-posinset`、`aria-setsize`、`aria-selected`、分支节点的 `aria-expanded`，以及多选模式下的三态 `aria-checked`（`"true"` / `"mixed"` / `"false"`）。
- 异步懒加载行带有 `role="status"`；加载失败时展示 `role="alert"` 行与 **Retry** 重试按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp`（触发器） | 打开下拉树面板（启用 `IsSearchable` 时自动聚焦搜索框）。 |
| `ArrowDown` / `ArrowUp`（树内） | 将焦点移动到下一个或上一个可见树节点行。 |
| `ArrowRight`（树行） | 展开已收起的父节点（必要时触发 `LoadChildrenAsync`），或进入第一个子节点。 |
| `ArrowLeft`（树行） | 收起已展开的父节点，或将焦点移回其父节点。 |
| `Home` / `End`（树内） | 跳转到当前可见树的第一个或最后一个节点行。 |
| `Enter` / `Space`（树行） | 单选模式下选中节点（`LeafOnly` 时切换展开），多选模式下切换三态复选框。 |
| `Escape`（展开时） | 有搜索词时先清空搜索词；为空时关闭下拉面板。 |

## API 参考

`TreeSelect` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<TreeSelectNode>` | `[]` | 根级树形节点集合。 |
| `LoadChildrenAsync` | `Func<TreeSelectNode, CancellationToken, Task<IReadOnlyList<TreeSelectNode>>>?` | `null` | 展开 `HasChildren: true` 的节点时触发的可选异步懒加载委托。 |
| `SelectionMode` | `TreeSelectMode` | `TreeSelectMode.Single` | 选择模式：`Single`（单选）或 `Multiple`（级联多选）。 |
| `CheckStrategy` | `TreeSelectCheckStrategy` | `TreeSelectCheckStrategy.Leaves` | 控制 `Multiple` 模式下输出 `Leaves`、`Parents` 或 `All`。 |
| `Value` | `string?` | `null` | `Single` 模式下的受控选中节点值。 |
| `DefaultValue` | `string` | `""` | `Single` 非受控模式下的默认选中值。 |
| `ValueChanged` | `Action<string>?` | `null` | 单选值发生变化时触发的回调。 |
| `Values` | `IReadOnlyList<string>?` | `null` | `Multiple` 模式下的受控选中节点值列表。 |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | `Multiple` 非受控模式下的默认选中值列表。 |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 多选结果集合发生变化时触发的回调。 |
| `LeafOnly` | `bool` | `false` | `Single` 模式下设为 true 时仅允许选中叶子节点，点击父节点改为展开/收起。 |
| `ShowFullPath` | `bool` | `false` | `Single` 模式下是否在触发器中显示完整祖先路径。 |
| `PathSeparator` | `string` | `" / "` | `ShowFullPath` 为 true 时路径各段之间的分隔符。 |
| `ExpandDepth` | `int` | `1` | 初始自动展开深度（`0` 全部收起，`1` 展开根节点，`-1` 全部展开）。 |
| `MaxVisibleChips` | `int` | `2` | `Multiple` 模式下触发器内最多展示的标签数量，超出折叠为 `+N`。 |
| `IsSearchable` | `bool` | `true` | 是否启用保留祖先路径的树内实时搜索与匹配跳转。 |
| `IsClearable` | `bool` | `true` | 有选中项时是否在触发器右侧显示一键清除按钮。 |
| `Placeholder` | `string` | `"Select an option"` | 未选中任何节点时显示的占位文本。 |
| `SearchPlaceholder` | `string` | `"Search tree..."` | 树搜索输入框的占位文本。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用所有交互并降低触发器对比度。 |
| `Class` | `string?` | `null` | 合并到触发器根元素的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸触发器高度（`--arc-control-sm`），适合工具栏。 |
| `Medium` | `1` | 标准表单触发器高度（`--arc-control-md`）。 |
| `Large` | `2` | 较大尺寸触发器高度（`--arc-control-lg`）。 |

### `TreeSelectMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Single` | `0` | 点击节点即选中（`LeafOnly` 为 true 时切换分支展开）并关闭面板。 |
| `Multiple` | `1` | 每行显示三态复选框；勾选父节点会自动级联勾选所有可用后代节点。 |

### `TreeSelectCheckStrategy`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Leaves` | `0` | 仅向 `Values` 与触发器标签输出已勾选的叶子节点。 |
| `Parents` | `1` | 当父节点整棵子树全选时，折叠为仅输出父节点值。 |
| `All` | `2` | 输出所有处于全选状态的父节点与叶子节点。 |

### `TreeSelectNode`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 节点唯一标识值，选中后写入 `Value` 或 `Values`。 |
| `Label` | `string` | `—` | 显示在树行与触发器中的文本标签。 |
| `Icon` | `SvgDocument?` | `null` | 可选的节点前置图标。 |
| `IsEnabled` | `bool` | `true` | 控制该节点是否可选；父节点级联时会保留禁用节点的原状态。 |
| `Children` | `IReadOnlyList<TreeSelectNode>?` | `null` | 嵌套在该分支下的子节点列表。 |
| `HasChildren` | `bool` | `false` | 标记初始无子节点但可通过 `LoadChildrenAsync` 懒加载展开的节点。 |

## 相关组件

- [级联选择器](/arc/cascader)：适合 2–5 级固定深度、多列并排展示的层级选择器。
- [多选](/arc/multi-select)：单行内嵌可移除标签与 `+N` 折叠的扁平多选控件。
- [树形视图](/arc/tree-view)：用于在页面内常驻展示层级结构的树组件。
- [下拉选择](/arc/select)：单级轻量级下拉选项选择器。
- [表格查找](/arc/lookup)：支持多列表格、分页与异步搜索的查找选择器。

## 源码

- `src/AwA.Arc.Primitives/Selects/TreeSelect.cs`
- NuGet 包：`AwAUI.Arc`
