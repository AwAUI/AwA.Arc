---
title: "穿梭框"
summary: "双栏对称列表穿梭选择器，内置全选复选框、分栏搜索过滤、数量统计以及批量移动控制按钮。"
---

<Demo name="Playground" />

## 何时使用

`TransferBox` 将“可选列表”与“已选列表”并排置于左右两栏，并通过中间的操作按钮在两侧之间穿梭移动条目。用户能同时看清剩余未选项与已分配项，非常适合需要双栏对照与批量勾选的配置场景。

- **角色与权限分配**：左侧展示待授予权限，右侧展示当前角色已拥有权限，并可通过 `Description` 说明权限影响。
- **项目与团队成员管理**：开启 `IsSearchable="true"`，让管理者在左右两栏中分别按关键字筛选成员并快速移动。
- **表格自定义显隐列**：将列配置在 `隐藏列` 与 `可见列` 之间切换，并在栏头实时显示已选/总数统计。
- **环境或节点批量分组**：开启 `IsMoveAllVisible="true"`，支持一键将当前过滤可见项全部移入或移出目标栏。

## 何时不用

- **表单行内紧凑槽位**：如果空间有限、不需要常驻双栏对比，请使用 [多选](/arc/multi-select)。
- **只有 3–8 个简单选项**：请使用 [标签组](/arc/chip-group) 或一组 [复选框](/arc/checkbox)。
- **需要手动拖拽调整已选项顺序**：请使用 [可重排列表](/arc/reorderable-list)；`TransferBox` 会将移入的键追加到 `TargetKeys` 末尾。
- **具有父子层级的树形目录**：请使用 [树选择](/arc/tree-select) 或 [树形视图](/arc/tree-view)。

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

<TransferBox Items="_permissions"
             TargetKeys="@_granted.Value"
             TargetKeysChanged="next => _granted.Value = next"
             SourceHeader="可授予权限"
             TargetHeader="已授予权限"
             IsSearchable="true"
             IsMoveAllVisible="true" />

@code {
    readonly State<IReadOnlyList<string>> _granted = new((IReadOnlyList<string>)["read", "export"]);
    readonly TransferBoxItem[] _permissions =
    [
        new("read", "查看记录", "浏览工作区数据条目"),
        new("write", "编辑记录", "新建与修改数据条目"),
        new("export", "导出 CSV", "下载当前筛选结果报表"),
        new("admin", "账单管理", "受组织策略锁定", IsEnabled: false),
    ];
}
```

### 编程式 C# 用法

```csharp
var shuttle = new TransferBox
{
    Items = allColumns,
    DefaultTargetKeys = ["name", "status"],
    SourceHeader = "隐藏列",
    TargetHeader = "可见列",
    IsSelectAllVisible = true,
    IsSearchable = true,
    SearchPlaceholder = "搜索列名...",
    EmptyText = "暂无条目",
    OnTransfer = (dir, keys) => AuditMove(dir, keys),
    TargetKeysChanged = keys => ApplyVisibleColumns(keys),
};
```

### 结构说明

1. **左右双栏面板**：等宽（`min-w-0 flex-1`）圆角面板（`rounded-panel`），栏头包含可选全选 `Checkbox`（`IsSelectAllVisible`）、栏标题（`SourceHeader` / `TargetHeader`）与 `"已勾选/总数"` 或 `"总数"` 计数。
2. **可选分栏搜索框**（`IsSearchable`）：位于每栏标题下方，独立对当前栏的 `Label`、`Key` 与 `Description` 进行不区分大小写匹配。
3. **可滚动列表区**：固定高度（`h-[220px]`）的 `role="listbox"` 容器，展示每条 `TransferBoxItem` 的复选框、标题与可选描述；无数据时显示 `EmptyText` 或 `"No matches"`。
4. **中间操作列**：居中排列的 `36px` 方形按钮列，包含向右/向左移动所选项按钮，开启 `IsMoveAllVisible` 时还会显示全部右移/左移按钮。

### 禁用项与精简模式

将单个 `TransferBoxItem` 的 `IsEnabled` 设为 `false`，可以使必选项或受策略锁定的项以 45% 不透明度保留在列表中，同时自动跳过全选与全部移动操作。对于选项较少的列表，保持 `IsSearchable="false"` 与 `IsMoveAllVisible="false"`（或关闭 `IsSelectAllVisible`）即可呈现极简穿梭框；设置 `Disabled = true` 则禁用整个控件。

<Demo name="Disabled items & minimal shuttle" />

## 动效

- 中间穿梭按钮按下时提供 `active:scale-95` 缩放反馈，并与边框、背景颜色同步平滑过渡。
- 列表行悬停高亮、选中态淡强调底色（`bg-accent-subtle/50`）与复选框状态在交互时柔和渐变。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用按钮按压缩放与状态过渡，**Reduced** 柔化过渡节奏，**Off** 立即完成更新。

## 无障碍与键盘

- 左右两栏列表容器均带有 `role="listbox"`，每一行按钮带有 `role="option"` 与 `aria-selected`（`"true"` / `"false"`）。
- 栏头全选使用 Arc `Checkbox`，当栏内仅部分可用项被勾选时自动呈现半选（`mixed`）状态。
- 每个穿梭按钮都根据 `SourceHeader` 与 `TargetHeader` 自动生成清晰的 `aria-label`（例如 `"Move selected to Selected"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在全选复选框、分栏搜索框、列表条目与中间穿梭按钮之间依次移动焦点。 |
| `Enter` / `Space`（列表条目） | 切换当前聚焦 `TransferBoxItem` 的勾选状态。 |
| `Enter` / `Space`（穿梭按钮） | 将已勾选（或当前可见可用）条目移动到对侧栏位并触发 `OnTransfer`。 |

## API 参考

`TransferBox` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<TransferBoxItem>` | `[]` | 全部可穿梭条目的完整集合，根据 `TargetKeys` 分配至左右两栏。 |
| `TargetKeys` | `IReadOnlyList<string>?` | `null` | 受控模式下当前位于右侧目标栏的键列表。 |
| `DefaultTargetKeys` | `IReadOnlyList<string>?` | `null` | 非受控模式下初始位于右侧目标栏的键列表。 |
| `TargetKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | 条目在两栏之间移动时触发的回调。 |
| `OnTransfer` | `Action<TransferBoxDirection, IReadOnlyList<string>>?` | `null` | 每次穿梭移动后触发，传出移动方向与本次移动的键列表。 |
| `SourceHeader` | `string` | `"Available"` | 左侧源栏标题文本。 |
| `TargetHeader` | `string` | `"Selected"` | 右侧目标栏标题文本。 |
| `IsSelectAllVisible` | `bool` | `true` | 是否在每栏头部显示支持三态的全选 `Checkbox`。 |
| `IsMoveAllVisible` | `bool` | `false` | 是否在单次移动按钮上下额外显示“全部移动”按钮。 |
| `IsSearchable` | `bool` | `false` | 是否在每栏头部下方显示独立的实时搜索框。 |
| `SearchPlaceholder` | `string` | `"Search..."` | 分栏搜索框的占位文本。 |
| `EmptyText` | `string` | `"No items"` | 栏内无任何条目时显示的空状态提示文本。 |
| `Disabled` | `bool` | `false` | 禁用所有勾选、搜索与穿梭移动操作。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 配套类型

### `TransferBoxDirection`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `ToTarget` | `0` | 将条目从左侧源栏移动到右侧目标栏（加入 `TargetKeys`）。 |
| `ToSource` | `1` | 将条目从右侧目标栏移回左侧源栏（从 `TargetKeys` 移除）。 |

### `TransferBoxItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 条目唯一键，用于在 `TargetKeys` 与 `OnTransfer` 中追踪。 |
| `Label` | `string` | `—` | 显示在条目行中的主名称文本。 |
| `Description` | `string?` | `null` | 显示在主名称下方的可选辅助描述文本。 |
| `IsEnabled` | `bool` | `true` | 控制该条目是否允许被勾选与穿梭移动。 |

## 相关组件

- [多选](/arc/multi-select)：适合紧凑表单槽位、单行内嵌标签的多选下拉框。
- [标签组](/arc/chip-group)：适合少量选项直接平铺展示的胶囊筛选组。
- [可重排列表](/arc/reorderable-list)：当已选项的排列顺序至关重要时使用的拖拽排序列表。
- [树选择](/arc/tree-select)：支持层级结构与级联复选框的下拉树选择器。
- [复选框](/arc/checkbox)：用于独立布尔或三态选择的表单复选框。

## 源码

- `src/AwA.Arc.Primitives/Selects/TransferBox.cs`
- NuGet 包：`AwAUI.Arc`
