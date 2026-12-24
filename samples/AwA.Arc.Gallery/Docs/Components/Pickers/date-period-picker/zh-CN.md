---
title: "日期周期选择器 (DatePeriodPicker)"
summary: "支持月、季度与财年切换的周期选择器，内置预设、财年起始月配置与已结账期标记。"
---

<Demo name="Month, quarter & fiscal year picker" />

## 何时使用

`DatePeriodPicker` 用于选择结构化的会计或报表周期——自然月、财季或 12 个月的财年，并将其解析为包含起止 `DateOnly` 与标准 `Label` 的 `DatePeriod` 值。适合用于财务结算、经营分析与管理看板中按周期筛选数据的场景。

- **财务结账与总账报表**：财务人员在“月”、“季度”与“财年”之间切换，已结账期（`ClosedPeriods`）会自动显示锁图标并在默认情况下禁止点选（除非开启 `AllowClosedPeriods`）。
- **自定义财年起始月**：当企业财年从 4 月（`FiscalYearStartMonth = 4`）、7 月或 10 月开始时，`DatePeriodMath` 会自动对齐各财季（`FY2026 Q1`）与 12 个月财年范围。
- **带快捷预设的高管 KPI 筛选栏**：分析人员可通过左侧预设栏一键选中 `This month`、`Last month`、`This quarter`、`Last quarter`、`This FY` 或 `Last FY`，并在触发器及底部栏实时核对完整起止日期。

## 何时不用

- **选择任意起止天数区间**：若需要选择非自然周期的自定义日期区间（如 14 天活动窗口或酒店入住日），请使用[日期范围选择器](/arc/date-range-picker)。
- **选择单个自然日**：表单中的截止日、开票日请使用[日期选择器](/arc/date-picker)，需要在页面内常驻月视图请使用[日历](/arc/calendar)。
- **与日历无关的固定命名选项**：若选项仅为“全部时间”或“自定义分组”等少数具名项，请使用[下拉选择](/arc/select)或[分段控制器](/arc/segmented-control)。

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

<DatePeriodPicker SelectedPeriod="@_period.Value"
                  SelectedPeriodChanged="@(p => _period.Value = p)"
                  FiscalYearStartMonth="4"
                  ClosedPeriods="@_closedPeriods"
                  AllowClosedPeriods="false" />

@code {
    readonly State<DatePeriod?> _period = new(DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4));
    readonly ClosedDatePeriod[] _closedPeriods =
    [
        new(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
    ];
}
```

### C# 用法

```csharp
using AwA.Arc;

var picker = new DatePeriodPicker
{
    DefaultPeriod = DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4),
    FiscalYearStartMonth = 4,
    ClosedPeriods =
    [
        new ClosedDatePeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
    ],
    AllowClosedPeriods = false,
    SelectedPeriodChanged = period => LoadLedger(period),
};
```

### 结构

1. **触发按钮**（`data-slot="arc-date-period-picker-trigger"`）：包含日历图标、当前 `DatePeriod.Label`（未选中时显示 `Placeholder`）、可选的区间摘要提示（`ShowDateRangePreview` 为 `true` 且在 `sm:` 及以上宽度时显示 `MMM d – MMM d, yyyy`）以及随展开旋转的箭头图标。
2. **预设侧栏**（`data-slot="arc-date-period-presets"`）：宽 `144px` 的可选左侧栏（`ShowPresets = true`），列出按 `AllowedGranularities` 过滤后的 `DatePeriodPresets.Default`。与已结账期重叠的预设会显示锁图标，并在 `AllowClosedPeriods = false` 时自动禁用。
3. **粒度切换标签栏**（`data-slot="arc-date-period-granularities"`）：使用 `role="tablist"` 在 `Month`、`Quarter`、`Fiscal Year` 之间切换（当 `AllowedGranularities` 仅有一项时自动隐藏）。
4. **年份导航栏**：在月和季度视图下按 1 年步进，在财年视图下按 9 年窗口（`YYYY – YYYY`）步进，并严格遵循 `MinYear` 与 `MaxYear`。
5. **周期网格**（`data-slot="arc-date-period-grid"`）：月份（`Jan`–`Dec`）与财年（9 年窗口）采用 3 列网格，季度（`Q1`–`Q4` 并附带 `Apr–Jun` 月份副标题）采用 2 列网格。
6. **底部范围预览栏**（`data-slot="arc-date-period-footer"`）：当存在已选周期且 `ShowDateRangePreview` 为 `true` 时，展示当前周期标签与完整起止日期（`yyyy-MM-dd – yyyy-MM-dd`）。

### 财年起始月与 `DatePeriodMath`

通过 `FiscalYearStartMonth`（`1..12`，内部经 `DatePeriodMath.NormalizeStartMonth` 规范化）可使财季和财年与企业会计日历保持一致：

- 当 `FiscalYearStartMonth = 1`（1 月）时，季度标签为 `2026 Q1`–`2026 Q4`，财年标签为 `2026`。
- 当起始月非 1 月（例如 `4` 表示 4 月）时，季度标签为 `FY2026 Q1`（`Apr–Jun`）至 `FY2026 Q4`（`Jan–Mar`），财年标签为 `FY2026`（`Apr 26–Mar 27`）。
- 可直接使用 `DatePeriodMath.ResolveMonth`、`ResolveQuarter`、`ResolveFiscalYear` 与 `ResolvePeriodContaining` 在代码中构建默认值或受控值。

### 已结账期与禁用周期

- **`ClosedPeriods`**：任何与 `ClosedDatePeriod` 相交的周期格或预设项都会显示锁图标（`ArcIcons.Lock`）、虚线弱化边框与删除线样式，并带有 `data-closed-period="true"`。当 `AllowClosedPeriods` 为 `false`（默认）时无法点选；若只读报表需要查看已结账期，可设为 `true`。
- **`DisabledPeriods` 与 `IsPeriodDisabled`**：支持显式禁用 `DatePeriod` 集合或通过委托动态判定，并与 `MinYear` / `MaxYear` 共同生效。

### 尺寸与状态

- **触发器高度（`ControlSize`）**：`Small`（`--arc-control-sm`，标准密度 `36px`）、`Medium`（`--arc-control-md`，`44px`，默认）与 `Large`（`--arc-control-lg`，`50px`）。
- **禁用状态（`Disabled`）**：将触发器不透明度降至 `50%`（`disabled:opacity-50`），阻止指针/键盘交互并禁止打开弹层。

## 动效

- 弹层展开使用 `animate-arc-popup-in` 动画，触发器右侧箭头通过 `.arc-chevron` 平滑旋转 `180°`。
- 粒度标签、预设项与周期按钮均带有清晰的 `transition-colors` 悬停与选中过渡。

## 无障碍与键盘

- **触发器语义**：暴露 `aria-haspopup="dialog"`、`aria-expanded`（`"true"` / `"false"`）与 `data-state`（`"open"` / `"closed"`）。
- **切换栏与网格语义**：粒度标签使用 `role="tablist"` 与 `aria-selected`；周期网格采用 `role="listbox"` 与 `role="option"` 单元格，提供 `aria-selected` 与完整 `aria-label`（已结账期会附加 `" (Closed period)"` 或自定义 `ClosedDatePeriod.Label`）。

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 在网格中左右移动焦点到相邻周期。 |
| `ArrowUp` / `ArrowDown` | 按网格列数（`2` 或 `3` 列）上下移动焦点到前一行或后一行周期。 |
| `Enter` / `Space` | 选中当前聚焦的可用周期并关闭弹层。 |
| `Escape` | 关闭弹层且不修改当前已选周期。 |

## API 参考

`DatePeriodPicker` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SelectedPeriod` | `DatePeriod?` | `null` | 受控已选周期；留空 (`null`) 时进入非受控模式。 |
| `DefaultPeriod` | `DatePeriod?` | `null` | 非受控模式下的初始周期。 |
| `SelectedPeriodChanged` | `Action<DatePeriod?>?` | `null` | 用户选择周期后触发的回调。 |
| `Granularity` | `DatePeriodGranularity?` | `null` | 受控激活粒度（`Month`、`Quarter`、`FiscalYear`）。 |
| `DefaultGranularity` | `DatePeriodGranularity` | `DatePeriodGranularity.Month` | 非受控模式下的初始粒度。 |
| `GranularityChanged` | `Action<DatePeriodGranularity>?` | `null` | 粒度切换时触发的回调。 |
| `AllowedGranularities` | `IReadOnlyList<DatePeriodGranularity>?` | `null` | 弹层切换器中公开的粒度标签页（默认全部三项）。 |
| `FiscalYearStartMonth` | `int` | `1` | 财年的起始月份（`1..12`，如 `1` = 1 月、`4` = 4 月、`7` = 7 月、`10` = 10 月）。 |
| `Presets` | `IReadOnlyList<DatePeriodPreset>?` | `DatePeriodPresets.Default` | 左侧预设栏展示的快捷周期列表。 |
| `ShowPresets` | `bool` | `true` | 是否在周期网格旁显示预设侧栏。 |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | 在网格单元格与预设上标注锁定状态的已结账期列表。 |
| `AllowClosedPeriods` | `bool` | `false` | 为 `true` 时保留已结账期标识但允许继续点选。 |
| `DisabledPeriods` | `IReadOnlySet<DatePeriod>?` | `null` | 显式禁用的 `DatePeriod` 集合。 |
| `IsPeriodDisabled` | `Func<DatePeriod, bool>?` | `null` | 返回 `true` 以禁用特定周期的判定委托。 |
| `MinYear` | `int?` | `null` | 可选的最小年份下限。 |
| `MaxYear` | `int?` | `null` | 可选的最大年份上限。 |
| `ShowDateRangePreview` | `bool` | `true` | 是否在触发器及弹层底部栏显示解析后的起止日期范围。 |
| `Placeholder` | `string` | `"Select period"` | 未选中任何周期时触发器显示的占位文字。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用交互并阻止打开弹层。 |
| `Class` | `string?` | `null` | 合并到触发按钮上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到触发器根元素的附加 HTML/ARIA 属性。 |

## 配套类型

### `ClosedDatePeriod` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | 已结账期的包含性开始日期。 |
| `End` | `DateOnly` | `—` | 已结账期的包含性结束日期。 |
| `Label` | `string?` | `null` | 可选显示/无障碍提示标签（未指定时默认为 `"Closed period"`）。 |

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸（标准密度下高 `36px`）。 |
| `Medium` | `1` | 默认表单控件尺寸（标准密度下高 `44px`）。 |
| `Large` | `2` | 大号尺寸，适合主操作或触控场景（标准密度下高 `50px`）。 |

### `DatePeriod` (readonly record struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Granularity` | `DatePeriodGranularity` | `—` | 周期粒度（`Month`、`Quarter` 或 `FiscalYear`）。 |
| `Year` | `int` | `—` | 自然年（`Month` 粒度）或财年编号（`Quarter` / `FiscalYear` 粒度）。 |
| `Index` | `int` | `—` | 月份序号（`1..12`）、季度序号（`1..4`），财年固定为 `1`。 |
| `Start` | `DateOnly` | `—` | 解析后周期的包含性第一天。 |
| `End` | `DateOnly` | `—` | 解析后周期的包含性最后一天。 |
| `Label` | `string` | `—` | 标准展示标签（如 `"2026-04"`、`"FY2026 Q1"` 或 `"FY2026"`）。 |

### `DatePeriodGranularity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Month` | `0` | 自然月粒度（`Jan`–`Dec`）。 |
| `Quarter` | `1` | 三个月一组的财季粒度（`Q1`–`Q4`）。 |
| `FiscalYear` | `2` | 十二个月的财年粒度（每页显示 `9` 个财年）。 |

### `DatePeriodPreset` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 左侧预设栏中显示的按钮文案（如 `"This quarter"`）。 |
| `Granularity` | `DatePeriodGranularity` | `—` | 点击该预设后自动切换到的目标粒度。 |
| `Resolve` | `Func<DateOnly, int, DatePeriod>` | `—` | 接收 `(today, fiscalYearStartMonth)` 并返回目标 `DatePeriod` 的解析函数。 |

## 相关组件

- [日历](/arc/calendar)：带月份导航、今日高亮与强调色选中胶囊的交互式月视图网格。
- [日期选择器](/arc/date-picker)：带格式化触发按钮的浮动 `Calendar` 弹层字段。
- [日期范围选择器](/arc/date-range-picker)：带预设、悬停预览及“应用/取消”草稿流程的双月范围选择器。
- [时间选择器](/arc/time-picker)：支持步长列表与多列时/分/秒布局的 12/24 小时制时间选择器。
- [颜色选择器](/arc/color-picker)：Arc 强调色预设、自定义输入、实时对比度与 OKLCH 数值读数。

## 源码

- `src/AwA.Arc.Primitives/Pickers/DatePeriodPicker.cs`
- NuGet 包：`AwAUI.Arc`
