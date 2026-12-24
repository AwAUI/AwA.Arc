---
title: "多选"
summary: "单行内嵌可移除标签芯片、+N 溢出折叠、一键清空及可选实时搜索的多选下拉控件。"
---

<Demo name="Playground" />

## 何时使用

`MultiSelect` 允许用户在紧凑的单行触发器中从固定列表勾选多个值。已选项按选中顺序以可移除胶囊标签展示在触发器内，超出 `MaxVisibleChips` 的部分自动折叠为 `"+N"` 徽章；勾选选项时下拉菜单保持打开，一次交互即可连续完成多项配置。

- **工单标签与问题分类**：在任务或客服系统中从固定分类（`缺陷`、`计费`、`紧急`）里组合多个标签。
- **告警通知渠道配置**：在监控规则中多选 `邮件`、`Slack`、`PagerDuty` 等渠道并直接展示在触发器中。
- **表格与队列筛选栏**：在不撑高工具栏的前提下同时筛选多名负责人、环境或地区。
- **带搜索的长列表多选**：开启 `IsSearchable="true"`，方便在城市、仓库或成员长列表中快速过滤并勾选多项。

## 何时不用

- **希望全部选项直接平铺可见**：请使用 [标签组](/arc/chip-group)。
- **需要用户自由输入创建自定义标签**：请使用 [标签输入](/arc/tag-input)。
- **只能选择一个值**：短固定列表请使用 [下拉选择](/arc/select)，长列表搜索请使用 [组合框](/arc/combobox)。
- **双栏对照与全选穿梭**：请使用 [穿梭框](/arc/transfer-box)。
- **层级树形多选**：请使用 [树选择](/arc/tree-select)。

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

<MultiSelect Options="_channels"
             Values="@_selected.Value"
             ValuesChanged="next => _selected.Value = next"
             IsSearchable="true"
             MaxVisibleChips="2"
             Placeholder="选择通知渠道..." />

@code {
    readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["email", "slack"]);
    readonly SelectOption[] _channels =
    [
        new("email", "邮件", "发送事件摘要"),
        new("slack", "Slack", "推送至 #ops-alerts"),
        new("pagerduty", "PagerDuty", "呼叫值班工程师"),
        new("sms", "短信", "沙盒环境已禁用", IsEnabled: false),
    ];
}
```

### 编程式 C# 用法

```csharp
var labelPicker = new MultiSelect
{
    Options = labels,
    DefaultValues = ["bug", "docs"],
    MaxVisibleChips = 1,
    IsSearchable = true,
    SearchPlaceholder = "筛选标签...",
    EmptyText = "没有匹配的标签。",
    Size = ControlSize.Medium,
    Variant = FieldVariant.Outline,
    ValuesChanged = next => UpdateFilters(next),
};
```

### 结构说明

1. **触发器**：按 `FieldVariant` 与 `ControlSize` 渲染的 `role="combobox"` 容器，内部展示弱化 `Placeholder` 或可移除胶囊芯片（`max-w-[140px]`）、可选 `"+N"` 溢出徽章、一键清空按钮（`IsClearable`）及旋转下拉箭头。
2. **顶部搜索栏**（当 `IsSearchable` 为 `true`）：打开后自动聚焦，对 `Label`、`Value` 与 `Description` 执行不区分大小写的实时子串匹配。
3. **多选列表**：`role="listbox"`（`aria-multiselectable="true"`，最大高度 `max-h-60`）的可滚动列表，内置 `ArcListHighlight` 滑动高亮、复选框指示器与可选辅助描述，无匹配时显示 `EmptyText`。

### 芯片溢出折叠（+N）

`MaxVisibleChips`（默认为 `2`）控制触发器内最多直接显示的标签数量，超出部分折叠为强调色 `"+N"` 徽章。在紧凑工具栏中可设为 `1`，或设为 `0` 仅展示选中数量徽章，同时仍可在下拉菜单中查看并编辑完整集合。

<Demo name="Chip overflow folding (+N)" />

### 幽灵变体与禁用状态

将 `Variant` 设为 `FieldVariant.Ghost` 可移除静止状态下的边框与底色填充，适合嵌在表头或内联筛选条中使用（悬停、聚焦与展开时仍会呈现柔和底色）。设置 `Disabled = true` 会将整体降至 50% 不透明度并隐藏芯片移除及清空按钮，同时保留已分配标签的只读展示。

<Demo name="Ghost variant & disabled state" />

### 尺寸与状态管理

- **`ControlSize`**：提供 `Small`（`--arc-control-sm`）、`Medium`（`--arc-control-md`，默认）和 `Large`（`--arc-control-lg`）。
- **受控与非受控**：传入 `Values` + `ValuesChanged` 由外部接管状态，或使用 `DefaultValues` 启用非受控模式；结果列表保持用户的勾选顺序。

## 动效

- 下拉弹出层使用 `animate-arc-menu-in` / `animate-arc-menu-out` 进出场动效，触发器箭头通过 `arc-chevron` 随开关状态旋转。
- `ArcListHighlight` 滑动指示器随指针悬停与焦点在选项行间平滑移动，复选框在切换时呈现顺滑过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用面板与滑动过渡，**Reduced** 退化为短促淡入淡出，**Off** 立即完成切换。

## 无障碍与键盘

- 触发器带有 `role="combobox"`、`aria-haspopup="listbox"`、`aria-expanded` 与 `data-state`。
- 每个内联芯片的移除按钮均带有描述性 `aria-label`（`"Remove {Label}"`），清空按钮标注为 `"Clear selection"`。
- 弹出列表带有 `role="listbox"` 与 `aria-multiselectable="true"`，每个选项行带有 `role="option"` 与 `aria-selected`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space` / `ArrowDown`（触发器） | 打开多选下拉面板（启用 `IsSearchable` 时自动聚焦搜索框）。 |
| `Escape`（展开时） | 关闭下拉面板并重置搜索关键字。 |
| `Tab` / `Shift+Tab` | 在芯片移除按钮、清空按钮与展开选项之间移动焦点。 |

## API 参考

`MultiSelect` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | 可选项列表，支持 `Description`、`Icon` 与 `IsEnabled`。 |
| `Values` | `IReadOnlyList<string>?` | `null` | 受控模式下的已选选项值列表。 |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | 非受控模式下的初始已选值列表。 |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 勾选、移除芯片或清空时触发的回调。 |
| `Placeholder` | `string` | `"Select options"` | 未选择任何项时触发器显示的占位文本。 |
| `MaxVisibleChips` | `int` | `2` | 触发器内最多直接展示的标签数量，超出部分折叠为 `+N`。 |
| `IsSearchable` | `bool` | `false` | 为 true 时在下拉列表顶部显示实时过滤输入框。 |
| `SearchPlaceholder` | `string` | `"Search..."` | 下拉搜索框中的占位提示文本。 |
| `EmptyText` | `string` | `"No matches found."` | 搜索无匹配结果时显示的空状态提示。 |
| `IsClearable` | `bool` | `true` | 存在已选项时是否显示一键清空按钮。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度预设（`Small`、`Medium`、`Large`）。 |
| `Variant` | `FieldVariant` | `FieldVariant.Outline` | 触发器外观变体（`Outline` 或 `Ghost`）。 |
| `Disabled` | `bool` | `false` | 禁用交互、隐藏移除与清空按钮并降低触发器不透明度。 |
| `Class` | `string?` | `null` | 合并到触发器根元素的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸触发器高度（`--arc-control-sm`），适合工具栏。 |
| `Medium` | `1` | 标准表单触发器高度（`--arc-control-md`）。 |
| `Large` | `2` | 较大尺寸触发器高度（`--arc-control-lg`）。 |

### `FieldVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Outline` | `0` | 带边框与表面底色的标准表单触发器外观。 |
| `Ghost` | `1` | 静止时无边框且透明背景，适合表头与工具栏，悬停或展开时高亮底色。 |

### `SelectOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 选项唯一值，选中后存入 `Values`。 |
| `Label` | `string` | `—` | 显示在芯片与下拉选项行中的文本标签。 |
| `Description` | `string?` | `null` | 可选辅助说明文本，显示在下拉选项主标题下方。 |
| `Icon` | `SvgDocument?` | `null` | 选项记录上附带的可选图标文档。 |
| `IsEnabled` | `bool` | `true` | 控制该选项是否允许被切换选中。 |

## 相关组件

- [标签组](/arc/chip-group)：将全部选项直接平铺展示的胶囊筛选组。
- [标签输入](/arc/tag-input)：支持用户输入并创建自定义标签的输入框。
- [下拉选择](/arc/select)：支持描边/幽灵触发器的单选下拉框。
- [组合框](/arc/combobox)：带实时搜索的单选下拉选择器。
- [树选择](/arc/tree-select)：支持级联复选框与 `+N` 折叠标签的树形下拉选择器。

## 源码

- `src/AwA.Arc.Primitives/Selects/MultiSelect.cs`
- NuGet 包：`AwAUI.Arc`
