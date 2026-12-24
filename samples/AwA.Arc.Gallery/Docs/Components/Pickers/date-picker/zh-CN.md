---
title: "日期选择器 (DatePicker)"
summary: "带格式化日期触发按钮的表单控件，点击后弹出浮动 Calendar 日历面板。"
---

<Demo name="Date field" />

## 何时使用

`DatePicker` 将紧凑的表单触发按钮与浮动的[日历](/arc/calendar)弹层组合在一起。触发器内展示格式化后的 `DateOnly` 文本（未选择时显示 `Placeholder`），点击时按需展开月份网格，既能让表单中的标签、输入框与说明行保持整齐，又不占用常驻页面空间。

- **项目与订单表单中的开始/截止日期**：在多列表单中与[输入框](/arc/input)、[下拉选择](/arc/select)等控件等高对齐，用于填写开票日、交付日或里程碑日期。
- **需要统一格式的标准日期显示**：支持 ISO 8601（`yyyy-MM-dd`）或自定义 `DateOnly` 格式串，同时在代码层始终读写强类型 `DateOnly?`。
- **单日数据筛选栏**：在紧凑工具栏中快速切换单日快照，无需为月历常驻留白。

## 何时不用

- **需要在页面上常驻展示月视图**：当用户需要直接对比多天排期或可用性时，请使用[日历](/arc/calendar)。
- **需要选择开始与结束日期区间**：请使用[日期范围选择器](/arc/date-range-picker)，支持双月浏览、悬停范围预览、快捷预设与“应用/取消”确认流。
- **选择自然月、财季或财年周期**：财务或统计周期请使用[日期周期选择器](/arc/date-period-picker)。
- **需要同时选择具体时刻**：请在 `DatePicker` 旁搭配[时间选择器](/arc/time-picker)，因为 `DateOnly` 不包含时分秒信息。
- **仅在少数固定周期名称间选择**：如“本周”“下个账期”等具名选项，请使用[下拉选择](/arc/select)或[分段控制器](/arc/segmented-control)。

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

<Field Label="发布日期" Description="目标生产环境上线日期。">
    <DatePicker Placeholder="Select release date"
                Format="yyyy-MM-dd"
                SelectedDate="@_date.Value"
                SelectedDateChanged="@(d => _date.Value = d)" />
</Field>

@code {
    readonly State<DateOnly?> _date = new(DateOnly.FromDateTime(DateTime.Today));
}
```

### C# 用法

```csharp
using AwA.Arc;

var picker = new DatePicker
{
    Placeholder = "Select release date",
    Format = "yyyy-MM-dd",
    Size = ControlSize.Medium,
    DefaultDate = DateOnly.FromDateTime(DateTime.Today),
    SelectedDateChanged = date => SaveReleaseDate(date),
};
```

### 结构

1. **触发按钮**（`data-slot="arc-date-picker-trigger"`）：最小宽度 `200px`（`min-w-[200px]`）的圆角按钮，采用 `rounded-control border border-border bg-surface shadow-resting` 表面样式。
2. **日历图标与格式化值**：左侧为 `16px` 日历图标（`ArcIcons.Calendar`），随后显示等宽数字（`tabular-nums`）格式化日期（使用 `CultureInfo.InvariantCulture`）或弱化的 `Placeholder`（默认 `"Pick a date"`）。
3. **展开指示箭头**：触发器最右侧的 `16px` 向下箭头图标。
4. **浮动日历弹层**（`data-slot="arc-popover-content"`）：锚定在触发器下方 `6px` 处（`Side.Bottom`、`PopperAlign.Start`），内部渲染同步了当前 `SelectedDate` 与 `DisplayMonth` 的 `Calendar`。点选任意日期后自动更新值并收起弹层。

### 尺寸与状态

- **控件尺寸（`Size`）**：通过 `ArcParts.SizeInputHeightClass` 与同表单中的输入框对齐——`Small`（`--arc-control-sm` / 标准密度 `36px`）、`Medium`（`--arc-control-md` / `44px`，默认）与 `Large`（`--arc-control-lg` / `50px`）。
- **禁用态（`Disabled`）**：向触发按钮写入 `disabled` 属性，将不透明度降至 `50%`，屏蔽指针事件并阻止打开弹层。
- **受控与非受控模式**：传入 `SelectedDate` 与 `SelectedDateChanged` 进入受控模式；仅传入 `DefaultDate`（保留 `SelectedDate` 为 `null`）则由组件内部维护选中日期。

## 示例

### 尺寸与禁用态

提供 `Small`、`Medium` 与 `Large` 三种高度预设及 `Disabled` 禁用态，以便匹配不同密度的表单。

<Demo name="Sizes & disabled state" />

### 显示格式

在保持强类型 `DateOnly` 存储的同时，自由切换 ISO 8601（`yyyy-MM-dd`）、英文月份简写（`MMM dd, yyyy`）与斜杠分隔（`dd/MM/yyyy`）等显示格式。

<Demo name="Display formats" />

### 最佳实践

- **搭配 `Field` 使用**：当表单需要展示标签、辅助说明或校验错误信息时，用[字段容器](/arc/field)包裹 `DatePicker`。
- **同行保持尺寸一致**：同一表单行中的 `DatePicker`、`Input`、`Select` 与 `TimePicker` 应使用相同的 `ControlSize`。
- **选用无歧义的日期格式**：跨地区协作场景建议采用 `yyyy-MM-dd` 或 `MMM dd, yyyy`，避免 `04/05/2026` 在不同区域习惯下产生月/日歧义。

## 动效

- 日历弹层打开时播放 `animate-arc-popup-in` 动画，锚定于触发器下方 `6px`。
- 触发器边框在悬停（`hover:border-border-strong`）和键盘聚焦（`focus-visible:ring-2 focus-visible:ring-focus-ring`）时平滑过渡。

## 无障碍与键盘

- **触发器语义**：渲染为原生 `<button type="button">`，支持清晰的键盘焦点环（`--arc-focus-ring`）并在 `Disabled` 为 `true` 时传播 `disabled` 属性。
- **内嵌日历网格**：弹层打开后，其中的 `Calendar` 暴露 `role="grid"`、完整长日期格式（`D`）的 `aria-label` 以及选中态 `aria-pressed="true"`。
- 当页面中有多个日期字段时，建议配合[字段容器](/arc/field)或邻近标题提供明确语义。

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space`（在触发器上） | 打开或切换浮动 `Calendar` 弹层。 |
| `Tab` / `Shift+Tab` | 在触发器、弹层翻月按钮和日期格之间移动焦点。 |
| `Enter` / `Space`（在日期格上） | 选中聚焦日期、触发 `SelectedDateChanged` 并自动关闭弹层。 |
| `Escape` | 关闭当前打开的弹层并将焦点返回至触发器。 |

## API 参考

`DatePicker` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SelectedDate` | `DateOnly?` | `null` | 受控选中日期；留空 (`null`) 时进入非受控模式。 |
| `DefaultDate` | `DateOnly?` | `null` | 非受控模式下的初始日期。 |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | 从弹层中选中日期后触发的回调。 |
| `Placeholder` | `string` | `"Pick a date"` | 未选中任何日期时触发器显示的占位文字。 |
| `Format` | `string` | `"yyyy-MM-dd"` | 触发器内渲染 `DateOnly` 所使用的格式字符串。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用触发器并阻止打开日历弹层。 |
| `Class` | `string?` | `null` | 合并到触发按钮上的附加 Tailwind 类名。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸（标准密度下高 `36px`）。 |
| `Medium` | `1` | 默认表单字段尺寸（标准密度下高 `44px`）。 |
| `Large` | `2` | 大号尺寸，适合强调表单或触控场景（标准密度下高 `50px`）。 |

## 相关组件

- [日历](/arc/calendar)：带月份导航、今日高亮与强调色选中胶囊的交互式月视图网格。
- [日期范围选择器](/arc/date-range-picker)：带预设、悬停预览及“应用/取消”草稿流程的双月范围选择器。
- [日期周期选择器](/arc/date-period-picker)：支持月、季度与财年切换的周期选择器，含预设与已结账期提示。
- [时间选择器](/arc/time-picker)：支持步长列表与多列时/分/秒布局的 12/24 小时制时间选择器。
- [字段容器](/arc/field)：提供统一标签、说明与错误行布局的表单字段包装器。

## 源码

- `src/AwA.Arc.Primitives/Pickers/DatePicker.cs`
- NuGet 包：`AwAUI.Arc`
