---
title: "时间选择器 (TimePicker)"
summary: "支持 12/24 小时制的时间选择器，提供等步长滚动列表与时/分/秒多列选择布局。"
---

<Demo name="Playground" />

## 何时使用

`TimePicker` 通过浮动弹层提供两种交互模式来选择 `TimeOnly` 时刻值：按固定分钟间隔生成的滚动列表（默认每 `15` 分钟一项），或并排展示小时、分钟、可选秒及 `AM/PM` 的多列选择器。界面可按 12 小时制或 24 小时制（`TimePickerClockFormat`）显示，而代码侧始终读写强类型的 24 小时 `TimeOnly`。

- **会议与门店预约时段**：在日历邀请、诊所或服务预约表单中使用 `15` 或 `30` 分钟步长，确保用户只选出符合排班颗粒度的开始时间。
- **运维发布窗口与定时任务**：在运维控制台切换为 `TimePickerClockFormat.TwentyFourHour` 并设置 `MinuteStep = 5`，以标准 24 小时制精确指定窗口。
- **精确到秒的切换时刻**：设置 `Precision = TimePickerPrecision.Second`（或 `DropDownLayout = TimePickerDropDownLayout.Columns`），通过 `Hr`、`Min`、`Sec`、`AM/PM` 多列滚动配合底部 `Done` 按钮完成精细设定。
- **日期与时间组合表单**：在[字段容器](/arc/field)中将 `TimePicker` 与[日期选择器](/arc/date-picker)并排使用，并在业务逻辑中通过 `date.ToDateTime(time)` 组合。

## 何时不用

- **仅在少数具名时段间选择**：如“上午”、“下午”或“工作日结束”，请使用[下拉选择](/arc/select)。
- **选择日历日期或跨天区间**：单日请使用[日期选择器](/arc/date-picker)或[日历](/arc/calendar)，日期范围请使用[日期范围选择器](/arc/date-range-picker)。
- **需要自由输入任意格式时间文本**：`TimePicker` 从生成列表或列中选择时刻，不解析自由文本输入；若必须手工键入请使用带校验规则的[输入框](/arc/input)。
- **输入时长（如 90 分钟或 2 小时）**：请使用[数字输入框](/arc/number-field)表示持续时间数量，而非一天中的时刻。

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

<Field Label="会议时间" Description="每 15 分钟一个可选时段。">
    <TimePicker SelectedTime="@_time.Value"
                SelectedTimeChanged="@(t => _time.Value = t)"
                MinuteStep="15"
                ClockFormat="TimePickerClockFormat.TwelveHour" />
</Field>

@code {
    readonly State<TimeOnly?> _time = new(new TimeOnly(9, 30));
}
```

### C# 用法

```csharp
using AwA.Arc;

var picker = new TimePicker
{
    DefaultTime = new TimeOnly(14, 45, 30),
    Precision = TimePickerPrecision.Second,
    ClockFormat = TimePickerClockFormat.TwentyFourHour,
    SecondStep = 5,
    SelectedTimeChanged = time => ScheduleCutover(time),
};
```

### 结构

1. **触发按钮**（`data-slot="arc-time-picker-trigger"`）：最小宽度 `168px`（`min-w-[168px]`）的圆角按钮，左侧为 `16px` 时钟图标（`ArcIcons.Clock`），中间以等宽数字（`tabular-nums`）显示格式化时刻（或 `Placeholder`），右侧为随展开旋转 `180°` 的箭头。
2. **步长列表弹层**（`data-slot="arc-time-picker-list"`、`role="listbox"`）：当 `DropDownLayout` 为 `List`，或为 `Auto` 且 `Precision` 为 `Minute` 时启用。在 `max-h-[250px]` 可滚动容器内按 `MinuteStep`（`1..720`）渲染 `34px` 高的 `role="option"` 行，悬停/聚焦由 `ArcListHighlight` 滑动高亮，已选项右侧带对勾图标。
3. **多列选择弹层**（`data-slot="arc-time-picker-column-*"`）：当 `DropDownLayout` 为 `Columns`，或为 `Auto` 且 `Precision = TimePickerPrecision.Second` 时启用。并排渲染 `52px` 宽（`max-h-[216px]`）的 `Hr`、`Min`（`MinuteStep` 限制在 `1..30`）、可选 `Sec`（`SecondStep` 限制在 `1..30`）及可选 `AM/PM` 列，底部配有 `Done` 确认按钮（`data-slot="arc-time-picker-done"`）。

### 时制、精度与默认值

- **`ClockFormat`**：`TwelveHour`（默认，如 `"9:15 AM"` / `"9:15:30 AM"`）、`TwentyFourHour`（如 `"09:15"` / `"09:15:30"`）或 `Auto`（检查 `CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern` 是否包含 `'H'` 来自动决定 24 小时制或 12 小时制）。
- **`DropDownLayout` 与 `Precision`**：`Auto` 在 `Minute` 精度下展示单列步长列表，在 `Second` 精度下自动切换为多列布局。若在分钟精度下（例如 `MinuteStep = 1`）也希望使用多列，可显式指定 `DropDownLayout = TimePickerDropDownLayout.Columns`。
- **`DefaultTime` 与空值**：`DefaultTime` 默认为 `09:00`（`new TimeOnly(9, 0)`）。若表单要求用户显式选择而非默认带入 `09:00`，请将 `DefaultTime`（或受控的 `SelectedTime`）设为 `null`，触发器将显示 `Placeholder`（`"Select a time"`）。
- **即时更新与关闭行为**：在列表模式下，点击某一项会立即写入 `SelectedTime` 并收起弹层；在多列模式下，点击任意列单元格会即时更新对应时间单位（时、分、秒或 `AM/PM`）并保持弹层打开，方便用户连续调整多个列，直到点击 `Done` 或关闭弹层。

## 示例

### 步长、时钟格式与秒列

对比 12 小时制 15 分钟步长、24 小时制 5 分钟步长以及精确到秒的多列选择效果。

<Demo name="Steps, clock formats & seconds columns" />

### 尺寸与禁用态

提供 `Small`、`Medium` 和 `Large` 三种触发器高度，与同表单中的日期和文本输入框保持对齐。

<Demo name="Sizes & disabled state" />

### 最佳实践

- **必填字段显式传入 `DefaultTime = null`**：避免用户未操作表单时误将默认的 `09:00` 提交给后台，设为 `null` 可清晰展示 `Placeholder`。
- **细粒度步长优先用 `Columns`**：当 `MinuteStep = 1` 或开启 `Precision = Second` 时，多列布局能避免用户在数百个选项中长距离滚动。
- **与同行输入控件统一 `Size`**：确保 `Small`（`36px`）、`Medium`（`44px`）或 `Large`（`50px`）与相邻的 `DatePicker`、`Input` 高度一致。

## 动效

- 弹层打开与关闭分别应用 `data-[state=open]:animate-arc-menu-in` 与 `animate-arc-menu-out`，触发器箭头通过 `.arc-chevron` 平滑旋转 `180°`。
- 列表行与多列单元格均由 `ArcListHighlight` 驱动平滑移动的悬停/聚焦高亮背景（列表模式 `rounded-[12px]`，多列单元格 `rounded-[10px]`）。

## 无障碍与键盘

- **触发器与列表语义**：触发器暴露 `data-state`（`"open"` / `"closed"`），并在 `Disabled` 为 `true` 时传播 `disabled`。列表项采用 `role="listbox"` 与 `role="option"`，并通过 `aria-selected` 标明当前选中时刻。
- **焦点环**：触发器、列表项、列单元格与 `Done` 按钮均提供清晰的 `--arc-focus-ring` 焦点指示。

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space`（在触发器上） | 打开或切换时间选择弹层。 |
| `Tab` / `Shift+Tab` | 在列表选项、各时间列单元格及 `Done` 按钮之间移动焦点。 |
| `Enter` / `Space`（在选项或单元格上） | 选中聚焦时刻（列表模式下自动收起）或更新对应时间列单位。 |
| `Escape` | 关闭当前打开的弹层并将焦点返回至触发器。 |

## 响应式与性能说明

- **触发器最小宽度**：触发器强制 `min-w-[168px]`，弹层设置 `min-w-[max(11rem,var(--aw-popper-anchor-width,0px))]`，防止 12 小时制或带秒格式在窄容器中被过早截断。
- **独立列高亮实例**：每一列维护独立的 `ArcListHighlight` 实例，并在弹层关闭时自动重置高亮状态，避免残留坐标。

## API 参考

`TimePicker` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SelectedTime` | `TimeOnly?` | `null` | 受控已选时刻；留空 (`null`) 时进入非受控模式。 |
| `DefaultTime` | `TimeOnly?` | `09:00` | 非受控模式下的初始时刻（`new TimeOnly(9, 0)`）。 |
| `SelectedTimeChanged` | `Action<TimeOnly>?` | `null` | 用户选择或修改时刻时触发的回调。 |
| `ClockFormat` | `TimePickerClockFormat` | `TimePickerClockFormat.TwelveHour` | 时钟显示格式（`Auto`、`TwelveHour` 或 `TwentyFourHour`）。 |
| `Precision` | `TimePickerPrecision` | `TimePickerPrecision.Minute` | 最小可编辑精度（`Minute` 或 `Second`）。 |
| `DropDownLayout` | `TimePickerDropDownLayout` | `TimePickerDropDownLayout.Auto` | 弹层呈现方式（`Auto`、`List` 或 `Columns`）。 |
| `MinuteStep` | `int` | `15` | 分钟步长（列表模式下 `1..720`；列模式下限制在 `1..30`）。 |
| `SecondStep` | `int` | `1` | `Precision` 为 `Second` 时秒列中的步长（`1..30`）。 |
| `Placeholder` | `string` | `"Select a time"` | 未选择任何时刻时触发器显示的占位文字。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用触发器并阻止打开弹层。 |
| `Class` | `string?` | `null` | 合并到触发按钮上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到触发器根元素的附加 HTML/ARIA 属性。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸（标准密度下高 `36px`）。 |
| `Medium` | `1` | 默认表单控件尺寸（标准密度下高 `44px`）。 |
| `Large` | `2` | 大号尺寸，适合主工具栏或触控场景（标准密度下高 `50px`）。 |

### `TimePickerClockFormat` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 检查 `CultureInfo.CurrentCulture` 的短时间模式自动选择 12 小时或 24 小时制。 |
| `TwelveHour` | `1` | 带 `AM`/`PM` 标识的 12 小时制（如 `"9:15 AM"`）。 |
| `TwentyFourHour` | `2` | 24 小时制格式（如 `"09:15"` 或 `"22:15:30"`）。 |

### `TimePickerDropDownLayout` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | `Minute` 精度使用单列滚动列表，`Second` 精度自动切换为多列布局。 |
| `List` | `1` | 按 `MinuteStep` 生成的单列时间滚动列表。 |
| `Columns` | `2` | 并排展示小时、分钟、可选秒及可选 `AM`/`PM` 的多列选择器。 |

### `TimePickerPrecision` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Minute` | `0` | 精确到分钟（`h:mm tt` / `HH:mm`）。 |
| `Second` | `1` | 精确到秒（`h:mm:ss tt` / `HH:mm:ss`）。 |

## 相关组件

- [日历](/arc/calendar)：带月份导航与强调色选中胶囊的交互式月视图网格。
- [日期选择器](/arc/date-picker)：带格式化触发按钮的浮动 `Calendar` 弹层字段。
- [日期范围选择器](/arc/date-range-picker)：带预设、悬停预览及“应用/取消”草稿流程的双月范围选择器。
- [日期周期选择器](/arc/date-period-picker)：支持月、季度与财年切换的周期选择器，含预设与已结账期提示。
- [颜色选择器](/arc/color-picker)：Arc 强调色预设、自定义输入、实时对比度与 OKLCH 数值读数。

## 源码

- `src/AwA.Arc.Primitives/Pickers/TimePicker.cs`
- NuGet 包：`AwAUI.Arc`
