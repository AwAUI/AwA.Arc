---
title: "日期范围选择器 (DateRangePicker)"
summary: "双月日历范围选择器，支持快捷预设、零重建悬停范围预览与“应用/取消”草稿确认工作流。"
---

<Demo name="Playground" />

## 何时使用

`DateRangePicker` 将一段包含起止两端的日历天数区间作为单个 `DateRange` 值（`Start` 与 `End` 均为 `DateOnly`）进行选择。收起时触发器以一行紧凑文本展示已应用的区间，点击后弹出包含左侧预设栏、单月或双月日历网格及底部草稿确认栏的浮层，确保用户未点“应用”前不会触发半成品查询。

- **分析与营收报表筛选**：提供 `Today`、`Yesterday`、`Last 7 days`、`Last 30 days`、`This month`、`Last month`、`This quarter`、`Year to date` 等 8 个内置预设，也支持点选精确自定义日期区间并在点击“Apply”后统一加载报表。
- **酒店入住与请假申请**：通过 `MinDate`、`MaxDate`、`MaxRangeDays`、`DisabledDates` 或 `IsDateDisabled` 限制可选窗口，并在底部栏实时展示总天数（`1 day` / `N days`）。
- **财务对账与发票导出**：通过 `ClosedPeriods`（`ClosedDatePeriod`）以删除线和提示标记已结账期，在默认状态下阻止跨越已结账期的范围提交（也可通过 `AllowClosedPeriods = true` 放开）。
- **窄侧边栏与紧凑工具栏**：设置 `MonthCount="DateRangePickerMonths.One"` 与 `ShowPresets="false"`，适配窄面板布局。

## 何时不用

- **仅选择单个日期**：表单中的截止日或生日请使用[日期选择器](/arc/date-picker)，常驻月历请使用[日历](/arc/calendar)。
- **按自然月、财季或财年汇总**：会计周期切换请使用[日期周期选择器](/arc/date-period-picker)。
- **需要包含一天中的具体时刻**：请使用[时间选择器](/arc/time-picker)，`DateRange` 仅存储 `DateOnly` 不含时间部分。
- **仅在少数固定具名时段中选择**：若无需自定义日历区间，请使用[下拉选择](/arc/select)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<DateRangePicker SelectedRange="@_range.Value"
                 SelectedRangeChanged="@(r => _range.Value = r)"
                 MonthCount="DateRangePickerMonths.Auto"
                 ShowPresets="true" />

@code {
    readonly State<DateRange?> _range = new(
        new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)));
}
```

### C# 用法

```csharp
using AwA.Arc;

var picker = new DateRangePicker
{
    DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)),
    MinDate = new DateOnly(2026, 11, 1),
    MaxDate = new DateOnly(2027, 1, 31),
    MaxRangeDays = 14,
    SelectedRangeChanged = range => LoadReport(range),
};
```

### 结构

1. **触发按钮**（`data-slot="arc-date-range-picker-trigger"`）：最小宽度 `240px`（`min-w-[240px]`），左侧为 `16px` 范围日历图标（`ArcIcons.CalendarRange`），中间显示格式化后的 `Start – End` 区间或 `Placeholder`，右侧为随展开旋转 `180°` 的箭头图标。
2. **预设侧栏**（`data-slot="arc-date-range-presets"`）：宽 `152px` 的左侧列（`ShowPresets = true`），展示 `DateRangePresets.Default` 或自定义 `Presets`。点击预设会按 `MinDate`/`MaxDate`/`MaxRangeDays` 裁剪后写入草稿并跳转到起始月。
3. **单月或双月网格**：每个 `244px` 宽的月份面板包含月份导航栏（首月显示上一月按钮，末月显示下一月按钮）、星期行以及 6 行 `32px`（`h-8 w-8`）日期格。
4. **校验与确认页脚**（`data-slot="arc-date-range-footer"`）：左侧展示当前草稿区间与包含天数（如 `"Dec 1 – Dec 14, 2026 · 14 days"`）、单端提示（`"Pick an end date"`）或 `role="alert"` 校验警告（超出 `MaxRangeDays` 或跨越被锁定的 `ClosedPeriods`），右侧放置 `Cancel` 与 `Apply` 按钮。

### 草稿确认流与零重建悬停预览

弹层打开期间，所有操作都只更新草稿状态，直到点击 **Apply** 才会真正提交：

- 点击第一天设置 `_draftStart`；移动指针掠过其他有效日期时，组件通过对象池化的 `Ref<Element>` 直接调用 `SetAttributeOverride` 切换 `data-preview-selected` 与 `data-preview-in-range`，无需重建组件树即可完成实时高亮。
- 点击第二天时通过 `DateRange.Ordered` 自动按先后排序并写入 `_draftEnd`，随即激活 **Apply** 按钮。
- 点击 **Cancel**、按 `Escape` 或点击弹层外部会直接丢弃草稿，`SelectedRange` 保持不变。

### 边界限制与已结账期

- **`MinDate` / `MaxDate` / `DisabledDates` / `IsDateDisabled`**：受限日期以 `30%` 不透明度显示并带有 `pointer-events-none` 与 `data-disabled-date="true"`。
- **`MaxRangeDays`**：选定开始日期后，距离超过 `MaxRangeDays - 1` 天的日期格会自动禁用（`data-exceeds-max-range="true"`）；若选定范围超出上限，页脚会展示错误提示并禁用 `Apply`。
- **`ClosedPeriods` 与 `AllowClosedPeriods`**：落在 `ClosedDatePeriod` 内的日期带删除线（`line-through`）、`data-closed-period="true"` 与 `title` 提示；默认 `AllowClosedPeriods = false` 时不可点击，且跨越已结账期的范围会触发页脚 `role="alert"` 警示。

## 示例

### 带 Min/Max 边界的预订窗口

使用 `MinDate` 与 `MaxDate` 限定可选范围并隐藏预设栏，适用于酒店预订或迭代排期。

<Demo name="Booking window with Min/Max bounds" />

### 单月紧凑模式与自定义格式

在窄侧边栏中切换至 `MonthCount = DateRangePickerMonths.One`，并使用任意标准 .NET `DateOnly` 格式字符串渲染日期。

<Demo name="Single-month compact & custom format" />

### 最佳实践

- **把高开销查询绑定到 `SelectedRangeChanged`**：由于只有点击 **Apply** 时才提交 `SelectedRange`，监听该回调可避免用户挑选半程时产生无效请求。
- **让自定义预设落在 `MinDate`/`MaxDate` 区间内**：虽然点选预设时会自动按上下限裁剪，但让预设范围本身与业务窗口一致能带来更直观的体验。
- **区分天数与晚数**：`DateRange.Days` 同时计入起止两天（`End.DayNumber - Start.DayNumber + 1`），因此计算按晚计费的住宿晚数时应取 `range.Days - 1`。

## 动效

- 弹层以 `animate-arc-popup-in` 在触发器下方 `6px` 处展开，触发器箭头通过 `.arc-chevron` 平滑旋转 `180°`。
- 日期单元格、预设项与底部按钮采用 `transition-colors` 提供清晰的状态反馈。

## 无障碍与键盘

- **触发器与弹层**：触发器暴露 `data-state`（`"open"` / `"closed"`），禁用时传播 `disabled` 属性，并展示 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环。
- **日期标签与校验提示**：每个日期按钮使用当前文化的长日期格式作为 `aria-label`（已结账期附带 `" (Closed period)"` 或 `" (Closed: <Label>)"`），页脚校验提示声明 `role="alert"`。

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space`（在触发器上） | 打开日期范围选择弹层。 |
| `Tab` / `Shift+Tab` | 在预设项、翻月按钮、日期格、`Cancel` 与 `Apply` 之间移动焦点。 |
| `Enter` / `Space`（在日期/预设/页脚上） | 选定起止日期、应用预设草稿或执行 `Cancel` / `Apply`。 |
| `Escape` | 关闭弹层并丢弃未提交的草稿。 |

## 响应式与性能说明

- **零重建悬停预览**：选定开始日期后移动鼠标预览结束日期时，仅通过预分配的 `Ref<Element>` 覆写 `data-preview-selected` 与 `data-preview-in-range` 属性，完全不触发控件树重建。
- **单月紧凑视图**：在窄列或移动端面板中设置 `MonthCount = DateRangePickerMonths.One` 即可将面板收窄为单个 `244px` 月份网格。

## API 参考

`DateRangePicker` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SelectedRange` | `DateRange?` | `null` | 受控已应用日期范围；留空 (`null`) 时进入非受控模式。 |
| `DefaultRange` | `DateRange?` | `null` | 非受控模式下的初始日期范围。 |
| `SelectedRangeChanged` | `Action<DateRange?>?` | `null` | 用户点击“应用”或清除范围后触发的回调。 |
| `Presets` | `IReadOnlyList<DateRangePreset>?` | `DateRangePresets.Default` | 显示在日历旁的快捷预设列表（`null` 时使用内置 8 项预设）。 |
| `ShowPresets` | `bool` | `true` | 为 `false` 时隐藏左侧预设栏。 |
| `MonthCount` | `DateRangePickerMonths` | `DateRangePickerMonths.Auto` | 显示的月份数量（`Auto` 默认展示双月，`One` 为单月）。 |
| `MinDate` | `DateOnly?` | `null` | 允许选择的最小日期。 |
| `MaxDate` | `DateOnly?` | `null` | 允许选择的最大日期。 |
| `MaxRangeDays` | `int?` | `null` | 可选的最大包含天数跨度（例如 `7` 表示最多选 7 天）。 |
| `DisabledDates` | `IReadOnlySet<DateOnly>?` | `null` | 显式禁用的单个日期集合。 |
| `IsDateDisabled` | `Func<DateOnly, bool>?` | `null` | 返回 `true` 以禁用特定日期的判定委托。 |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | 渲染关闭标识并在 `AllowClosedPeriods` 为 `false` 时禁止选取的会计期间。 |
| `AllowClosedPeriods` | `bool` | `false` | 为 `true` 时保留已结账期视觉标记，但仍允许选择。 |
| `Placeholder` | `string` | `"Select dates"` | 未选中任何范围时触发器显示的占位文字。 |
| `Format` | `string` | `"MMM d, yyyy"` | 触发器与页脚使用的 `DateOnly` 显示格式串。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用触发器并阻止打开弹层。 |
| `Class` | `string?` | `null` | 合并到触发按钮上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到触发器根元素的附加 HTML/ARIA 属性。 |

## 配套类型

### `ClosedDatePeriod` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | 已结账期的包含性开始日期。 |
| `End` | `DateOnly` | `—` | 已结账期的包含性结束日期。 |
| `Label` | `string?` | `null` | 可选提示文案与无障碍说明标签。 |

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸（标准密度下高 `36px`）。 |
| `Medium` | `1` | 默认表单控件尺寸（标准密度下高 `44px`）。 |
| `Large` | `2` | 大号尺寸，适合主工具栏或触控场景（标准密度下高 `50px`）。 |

### `DateRange` (readonly record struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | 所选范围的包含性开始日期。 |
| `End` | `DateOnly` | `—` | 所选范围的包含性结束日期。 |
| `Days` | `int` | `—` | 所选范围包含的总日历天数（`End.DayNumber - Start.DayNumber + 1`）。 |

### `DateRangePickerMonths` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 默认布局，在弹层中并排展示两个月份。 |
| `One` | `1` | 单月紧凑布局，适合窄侧边栏或小视口。 |
| `Two` | `2` | 显式并排展示两个月份。 |

### `DateRangePreset` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在左侧预设栏中的按钮文本（如 `"Last 7 days"`）。 |
| `ResolveRange` | `Func<DateOnly, DateRange>` | `—` | 接收本地 `today` 日期并返回对应 `DateRange` 的解析函数。 |

## 相关组件

- [日历](/arc/calendar)：带月份导航、今日高亮与强调色选中胶囊的交互式月视图网格。
- [日期选择器](/arc/date-picker)：带格式化触发按钮的浮动 `Calendar` 弹层字段。
- [日期周期选择器](/arc/date-period-picker)：支持月、季度与财年切换的周期选择器，含预设与已结账期提示。
- [时间选择器](/arc/time-picker)：支持步长列表与多列时/分/秒布局的 12/24 小时制时间选择器。
- [颜色选择器](/arc/color-picker)：Arc 强调色预设、自定义输入、实时对比度与 OKLCH 数值读数。

## 源码

- `src/AwA.Arc.Primitives/Pickers/DateRangePicker.cs`
- NuGet 包：`AwAUI.Arc`
