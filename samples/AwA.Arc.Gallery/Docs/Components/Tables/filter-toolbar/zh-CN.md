---
title: "筛选工具栏"
summary: "由可移除筛选标签、两步式 FilterMenu 菜单、内联搜索框与全部清除按钮组成的数据筛选栏。"
---

<Demo name="Live issue table powered by FilterToolbar" />

## 何时使用

`FilterToolbar` 放置在 [数据表格](/arc/table)、[树表格](/arc/tree-table) 或列表视图上方，将当前生效的筛选条件以可移除胶囊标签呈现，并集成了两步式 `Add filter` 筛选菜单、内联搜索框、右侧自定义操作槽位以及条件显示的 `Clear all` 重置按钮，避免页面上方堆砌零散的下拉框。

- **多维度工单与订单列表**：按状态、优先级、部署环境或负责人筛选记录，让 `Status: Open` 等已选条件清晰可见，并支持逐个移除或一键重置。
- **故障响应与值班队列**：将结构化 `FilterField` 标签与实时关键字搜索结合，团队分享截图或同步排障视图时当前过滤范围一目了然。
- **财务账单与审计列表**：在工具栏右侧通过 `Actions` 放置 `Export CSV` 或刷新按钮，使筛选与导出操作保持在同一操作条中。
- **仅需标签分面的紧凑头部**：设置 `ShowSearch="false"` 隐藏内联搜索框，仅保留结构化筛选菜单与已选条件标签。

## 何时不用

- **数量固定、无需二级菜单的简单切换项**（如「全部 / 进行中 / 已关闭」）：使用 [纸片组](/arc/chip-group) 或 [分段控制器](/arc/segmented-control)，让所有选项直接平铺可见。
- **仅需自由文本搜索、没有结构化分面**：直接使用 [搜索框](/arc/search-field)，无需外层工具栏。
- **需要输入文本或数值比较操作符**（如 `StartsWith`、`NotContains` 或 `Between a..b` 区间）：使用 [文本筛选框](/arc/text-filter-box) 或 [数字筛选框](/arc/number-filter-box)。
- **在表单中为单条记录选择字段值**：使用 [选择器](/arc/select)、[组合框](/arc/combobox) 或 [多选框](/arc/multi-select)。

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

<FilterToolbar Fields="@_fields"
               ActiveFilters="@_activeFilters.Value"
               FiltersChanged="@(next => _activeFilters.Value = next)"
               SearchQuery="@_query.Value"
               SearchQueryChanged="@(q => _query.Value = q)"
               SearchPlaceholder="Search issues..." />
```

### 命令式 C# 用法

```csharp
var toolbar = new FilterToolbar
{
    Fields =
    [
        new FilterField("status", "Status",
        [
            new FilterOption("open", "Open", Hint: "14"),
            new FilterOption("closed", "Closed", Hint: "38"),
        ], ArcIcons.CircleDot),
        new FilterField("env", "Environment",
        [
            new FilterOption("prod", "Production"),
            new FilterOption("staging", "Staging"),
        ], ArcIcons.Server),
    ],
    DefaultActiveFilters = [new FilterChip("status", "Status", "Open")],
    FiltersChanged = chips => ApplyFilterChips(chips),
    SearchQueryChanged = q => ApplySearch(q),
};
```

### 结构剖析

1. **内联搜索框**（`ShowSearch`、`SearchQuery`、`SearchPlaceholder`、`data-slot="arc-filter-toolbar-search"`）：宽 `w-52` 的胶囊形输入框，内含搜索图标以及输入非空时显示的清空按钮（`data-slot="arc-filter-toolbar-clear-search"`）。
2. **两步式 `FilterMenu`**（`Fields`、`AddFilterLabel`）：当 `Fields` 非空时渲染。点击触发按钮展开 `w-56` 浮动菜单面板（`data-slot="arc-filter-menu-panel"`），内置即时过滤输入框（`Filter fields...` / `Filter <field>...`）、带图标与右箭头的字段行、返回头栏（`data-slot="arc-filter-menu-back"`），以及带可选 `Hint` 计数和已选对勾标记的选项行。
3. **已选筛选标签**（`ActiveFilters` / `DefaultActiveFilters`、`data-slot="arc-filter-chip"`）：胶囊标签展示 `Label` 与 `: Value`（`Value` 为空时仅显示 `Label`）及独立的移除按钮（`data-slot="arc-filter-chip-remove"`）。为同一 `FilterField.Id` 选择新值时，会自动替换该字段原有的标签。
4. **全部清除按钮**（`ClearAllLabel`、`data-slot="arc-filter-toolbar-clear"`）：当至少存在一个筛选标签或 `SearchQuery` 非空时自动显示，点击后同时清空标签和搜索词。
5. **右侧操作区**（`Actions`）：通过 `ml-auto` 靠右对齐，可放入导出 CSV 或视图切换按钮。

### 自定义操作与独立 FilterMenu

通过 `Actions` 向工具栏尾部追加自定义按钮，或设置 `ShowSearch="false"` 构建纯标签筛选栏。也可以在工具栏之外直接实例化独立的 `FilterMenu`，通过 `OnSelectFilter` 获取用户选中的 `FilterChip`。

<Demo name="Custom actions & standalone FilterMenu" />

```csharp
new FilterToolbar
{
    ShowSearch = false,
    DefaultActiveFilters = [new("env", "Environment", "Production")],
    Fields =
    [
        new("env", "Environment", [new("prod", "Production", "12"), new("staging", "Staging", "4")], ArcIcons.Server),
        new("region", "Region", [new("us", "us-east-1", "9"), new("eu", "eu-west-1", "7")], ArcIcons.Globe),
    ],
    Actions =
    [
        new Button
        {
            Size = ControlSize.Small,
            Variant = ButtonVariant.Secondary,
            OnClick = _ => ExportCsv(),
            Children = [new Text("Export CSV")],
        },
    ],
};
```

### 受控与非受控模式

- **受控模式**：传入 `ActiveFilters` + `FiltersChanged` 与 `SearchQuery` + `SearchQueryChanged`，由上层页面或状态容器统一驱动下方的 `Table`。
- **非受控模式**：传入 `DefaultActiveFilters` 并省略 `ActiveFilters` 与 `SearchQuery`，由 `FilterToolbar` 在内部管理筛选标签和搜索文本，并通过回调通知外部。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **水平 FLIP 标签滑移**：增删筛选标签时，留存的标签与 `Clear all` 按钮会记录位移差并通过 `ArcMotionPresets.Smooth`（`SpringSolver`）平滑滑向新位置，避免整行重建闪烁。
- **标签与菜单入场过渡**：新增标签以 `animate-arc-pop-in` 弹出，菜单面板以 `animate-arc-menu-in` 展开，字段列表与选项列表切换时播放 `animate-arc-tab-next` / `animate-arc-tab-prev`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧滑移与过渡动画，**Reduced** 退化为短淡入淡出且不做空间位移，**Off** 立即直达目标状态。

## 无障碍与键盘

- **语义角色**：根容器使用 `role="toolbar"` 与 `aria-label="Filters"`；两步式菜单面板和条目分别标注 `role="menu"` 与 `role="menuitem"`。
- **ARIA 属性**：`Add filter` 触发器暴露 `aria-haspopup="menu"` 与 `aria-expanded`；每个标签移除按钮设置 `aria-label="Remove <Chip.Text>"`；清空搜索按钮使用 `aria-label="Clear search"`。
- **键盘关闭**：在 `FilterMenu` 内联搜索框聚焦时按 `Escape` 可立即收起菜单面板。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在搜索框、`Add filter` 触发器、各标签移除按钮、`Clear all` 及右侧操作之间移动焦点。 |
| `Enter` / `Space` | 展开或收起 `FilterMenu`、选中字段或选项，或触发标签移除与 `Clear all`。 |
| `Escape` | 在菜单搜索框中按下时立即关闭当前展开的 `FilterMenu`。 |

## API 参考

`FilterToolbar` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AddFilterLabel` | `string` | `"Add filter"` | 「添加筛选」触发按钮文本。 |
| `ClearAllLabel` | `string` | `"Clear all"` | 「全部清除」按钮文本。 |
| `Disabled` | `bool` | `false` | 禁用搜索输入、筛选菜单触发器、标签移除及全部清除按钮。 |
| `SearchPlaceholder` | `string` | `"Search..."` | 内联搜索输入框的占位提示文本。 |
| `SearchQuery` | `string?` | `null` | 受控搜索关键字。 |
| `ShowSearch` | `bool` | `true` | 是否显示内联搜索框。 |
| `ActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | 受控当前已应用的筛选标签集合。 |
| `DefaultActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | 非受控模式下的初始筛选标签集合。 |
| `Fields` | `IReadOnlyList<FilterField>` | `[]` | 两步式筛选菜单中可供选择的可筛选字段定义。 |
| `Actions` | `NodeList?` | `null` | 渲染在工具栏最右侧的附加操作节点列表。 |
| `FiltersChanged` | `Action<IReadOnlyList<FilterChip>>?` | `null` | 添加、替换、移除或清除筛选标签时触发。 |
| `SearchQueryChanged` | `Action<string>?` | `null` | 内联搜索关键字变化时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |

## 配套类型

### `FilterChip` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 字段唯一标识；添加同 `Id` 的新标签会自动替换该字段已有标签。 |
| `Label` | `string` | `—` | 标签冒号前展示的字段名称。 |
| `Value` | `string?` | `null` | 选中的选项显示文本；为 null 或空字符串时仅展示 `Label`。 |
| `Text` | `string` | `—` | 计算属性，返回 `"Label: Value"` 或 `"Label"` 格式字符串。 |

### `FilterField` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 字段稳定标识，与生成的 `FilterChip.Id` 对应。 |
| `Label` | `string` | `—` | 菜单第一步以及第二步返回头栏显示的字段名。 |
| `Options` | `IReadOnlyList<FilterOption>` | `—` | 菜单第二步展示的可选项列表。 |
| `Icon` | `SvgDocument?` | `null` | 可选前置图标，显示在菜单字段名称左侧。 |

### `FilterOption` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 选项原始值（输出到 `data-value`，并在未设 `Label` 时作为展示文本）。 |
| `Label` | `string?` | `null` | 可选可读展示文本，设置后优先用于菜单与标签显示。 |
| `Hint` | `string?` | `null` | 可选右侧辅助提示（如匹配计数），以等宽数字靠右展示。 |
| `Icon` | `SvgDocument?` | `null` | 可选前置图标，显示在选项名称左侧。 |
| `Text` | `string` | `—` | 计算属性，`Label` 非空时返回 `Label`，否则返回 `Value`。 |

### `FilterMenu` (component)

供 `FilterToolbar` 内部使用、也可在自定义工具栏中独立挂载的两步式筛选菜单组件：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Fields` | `IReadOnlyList<FilterField>` | `[]` | 第一步展示的可筛选字段定义列表。 |
| `ActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | 当前已选标签，用于在第二步中标出对勾选中状态。 |
| `TriggerLabel` | `string` | `"Add filter"` | 触发按钮文本。 |
| `OnSelectFilter` | `Action<FilterChip>?` | `null` | 选中字段与选项后传入新 `FilterChip` 的回调。 |
| `Disabled` | `bool` | `false` | 禁用菜单触发按钮。 |
| `Class` | `string?` | `null` | 合并到菜单根包装节点的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |

## 相关组件

- [数据表格](/arc/table)：常置于 `FilterToolbar` 下方的可排序数据表格。
- [树表格](/arc/tree-table)：内置保留祖先路径搜索功能的层级树表格。
- [文本筛选框](/arc/text-filter-box)：带字符串比较操作符切换的紧凑型文本筛选输入。
- [数字筛选框](/arc/number-filter-box)：支持单值比较与 `Between`（`a..b`）区间的数字筛选框。
- [纸片组](/arc/chip-group)：适合少量固定视图一键切换的内联开关纸片。

## 源码

- `src/AwA.Arc.Tables/Tables/FilterToolbar.cs`
- NuGet 包：`AwAUI.Arc`
