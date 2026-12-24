---
title: "组合框"
summary: "带实时输入过滤与键盘选择功能的可搜索下拉选择器，支持按标签、值和描述匹配。"
---

<Demo name="Searchable" />

## 何时使用

`Combobox` 适用于选项较多、难以直接扫读的单值选择场景。用户通常已经知道目标名称、编码或描述关键词，打开触发器后焦点会自动进入顶部搜索框，随着输入实时筛选 `Options`。

- **时区、国家或货币设置**：输入 `"berlin"` 或 `"UTC"` 即可从长列表中快速定位。
- **团队成员或负责人指派**：在 CRM、工单或审批表单中快速搜索成员目录。
- **技术栈、套餐或 SKU 目录**：每个 `SelectOption` 可同时携带主标题和辅助 `Description`，输入任意关键词即可命中。
- **云区域或部署目标选择**：不可选的目标可设为禁用并保留在列表中，方便用户确认其存在但当前不可用。

## 何时不用

- **只有 3–7 个选项的简短固定列表**：请使用 [下拉选择](/arc/select)，无需额外搜索框即可直接扫读选择。
- **需要同时选择多个值**：请使用开启 `IsSearchable="true"` 的 [多选](/arc/multi-select)，将已选项以标签形式展示在触发器中。
- **需要多列展示、分页、最近使用或收藏夹**：请使用 [表格查找](/arc/lookup)。
- **需要全部选项常驻显示且频繁切换**：请使用 [标签组](/arc/chip-group)。
- **允许输入任意非列表内的自由文本**：请使用 [输入框](/arc/input)。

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

<Combobox Options="_frameworks"
          Value="@_selected.Value"
          ValueChanged="v => _selected.Value = v"
          Placeholder="选择技术栈..."
          SearchPlaceholder="输入关键字过滤..."
          EmptyText="没有匹配的选项。" />

@code {
    readonly State<string> _selected = new("arc");
    readonly SelectOption[] _frameworks =
    [
        new("arc", "AwA.Arc", "设计系统原语与动效组件"),
        new("ui", "AwAUI", "保留式 UI 运行时与 Tailwind 样式引擎"),
        new("charts", "AwA.Arc.Charts", "数据可视化图表套件"),
    ];
}
```

### 编程式 C# 用法

```csharp
var timeZonePicker = new Combobox
{
    Options = timeZoneOptions,
    DefaultValue = "asia-shanghai",
    Placeholder = "选择时区...",
    SearchPlaceholder = "搜索城市或时差...",
    EmptyText = "没有匹配的时区。",
    Size = ControlSize.Medium,
    ValueChanged = tz => SaveDefaultTimeZone(tz),
};
```

### 结构说明

1. **触发器按钮**：占满容器宽度的 `role="combobox"` 按钮，展示已选项的可选 `Icon` 与 `Label`（未选中时显示 `Placeholder`）以及右侧双向箭头图标。
2. **搜索头部**：弹出层打开时自动聚焦的顶部输入栏，包含搜索图标、实时过滤框（`SearchPlaceholder`）以及在输入非空时出现的一键清空按钮。
3. **可滚动列表**：最大高度 `max-h-60` 的选项列表（`role="listbox"`），配备 `ArcListHighlight` 滑动高亮指示器，展示各选项的 `Icon`、`Label`、可选 `Description` 与已选勾选标记；无匹配项时显示 `EmptyText`。

### 尺寸与状态

- **`ControlSize`**：提供 `Small`（`--arc-control-sm`）、`Medium`（`--arc-control-md`，默认）与 `Large`（`--arc-control-lg`）三种触发器高度。
- **实时过滤规则**：对去除首尾空格后的查询词进行不区分大小写的子串匹配，覆盖 `SelectOption.Label`、`Value` 与 `Description`；关闭弹出层时自动重置查询词。
- **禁用项与整体禁用**：单个 `SelectOption` 设为 `IsEnabled = false` 后以 40% 不透明度显示且方向键会自动跳过；控件设置 `Disabled = true` 后触发器锁定并降为 50% 不透明度。
- **受控与非受控**：传入 `Value` + `ValueChanged` 由外部管理状态，或使用 `DefaultValue` 启用非受控模式。

## 动效

- 弹出层面板使用 `animate-arc-menu-in` / `animate-arc-menu-out` 动效在触发器下方展开与收起。
- `ArcListHighlight` 滑动高亮会随指针移动或方向键切换平滑跟随当前高亮行。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用菜单过渡与滑动高亮，**Reduced** 退化为短促淡入淡出，**Off** 立即切换。

## 无障碍与键盘

- 触发器带有 `role="combobox"`、`aria-haspopup="listbox"` 与 `aria-expanded`。
- 下拉列表带有 `role="listbox"`，每个选项行带有 `role="option"`、`aria-selected` 与 `data-highlighted`。
- 打开弹出层后焦点自动进入搜索框，用户可直接打字筛选，同时使用方向键上下浏览结果。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp`（触发器聚焦） | 打开下拉弹出层并将焦点移入搜索框。 |
| 输入字符（搜索框聚焦） | 实时按 `Label`、`Value` 与 `Description` 过滤选项列表。 |
| `ArrowDown` / `ArrowUp`（面板展开） | 将高亮移动到下一个或上一个可用选项，到达首尾时自动循环。 |
| `Enter`（面板展开） | 选中当前高亮的可用选项并关闭弹出层。 |
| `Escape`（面板展开） | 放弃更改并关闭弹出层，同时清空搜索关键字。 |

## API 参考

`Combobox` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | 可搜索的选项列表，支持匹配 `Label`、`Value` 和 `Description`。 |
| `Value` | `string?` | `null` | 受控模式下的当前选中选项值。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始选中值。 |
| `ValueChanged` | `Action<string>?` | `null` | 选中选项后触发的回调。 |
| `Placeholder` | `string?` | `"Select..."` | 未选中任何值时触发器显示的占位文本。 |
| `SearchPlaceholder` | `string?` | `"Search..."` | 弹出层搜索框内的占位提示文本。 |
| `EmptyText` | `string?` | `"No results found."` | 无匹配选项时显示的空状态提示文本。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器尺寸与字号预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并降低触发器不透明度。 |
| `Class` | `string?` | `null` | 合并到触发器根元素的附加 Tailwind 工具类。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸触发器高度（`--arc-control-sm`），适合工具栏。 |
| `Medium` | `1` | 标准表单触发器高度（`--arc-control-md`）。 |
| `Large` | `2` | 较大尺寸触发器高度（`--arc-control-lg`）。 |

### `SelectOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 选中后提交给 `Value` 的唯一标识值。 |
| `Label` | `string` | `—` | 显示在触发器与下拉列表中的主标题文本。 |
| `Description` | `string?` | `null` | 可选的辅助说明文本，显示在主标题下方并参与搜索匹配。 |
| `Icon` | `SvgDocument?` | `null` | 可选的前置图标，同时展示在触发器与下拉行中。 |
| `IsEnabled` | `bool` | `true` | 控制该选项是否可选；禁用项在方向键导航时会被跳过。 |

## 相关组件

- [下拉选择](/arc/select)：适用于短固定列表、无搜索框的轻量下拉选择器。
- [多选](/arc/multi-select)：单行内嵌可移除标签与 `+N` 折叠、并支持可选实时搜索的多选控件。
- [表格查找](/arc/lookup)：支持多列表格、分页、最近使用、收藏夹与异步加载的查找选择器。
- [变形选择](/arc/morph-select)：支持分组标题、尾部元信息及超过 8 项自动开启搜索的选择器。
- [标签组](/arc/chip-group)：平铺展示的单选或多选药丸筛选标签组。

## 源码

- `src/AwA.Arc.Primitives/Selects/Combobox.cs`
- NuGet 包：`AwAUI.Arc`
