---
title: "日历 (Calendar)"
summary: "交互式月视图日历网格，支持月份切换、今日高亮与强调色选中胶囊。"
---

<Demo name="Single date" />

## 何时使用

`Calendar` 在页面中直接展示一个完整的月视图网格，使选中日期、月份切换和“今日”标记始终保持可见。它适合将日历作为核心操作界面的场景——例如预订页、排班调度面板或需要对比一周内多天后再决定的日期看板。如果只需要在表单中放置一个紧凑按钮、点击后再弹出日历，请改用[日期选择器](/arc/date-picker)。

- **酒店或租赁预订页的入住日期**：访客在流程中挑选入住日期，无需打开弹层即可直观对比周末与前后日期。
- **门诊或服务台预约排期**：运营人员先在月视图中确定日期，再加载当天的可用时间段列表。
- **休假与排班规划**：团队负责人直接在页面内标记调班或休假日期，同时保持旁边的表单上下文可见。
- **单日报表锚点**：财务或分析人员在 KPI 摘要旁直接点选对账单或快照基准日。

## 何时不用

- **表单中的紧凑日期字段**：请使用[日期选择器](/arc/date-picker)。它提供带格式化 `DateOnly` 显示的触发按钮，并在浮动弹层中承载 `Calendar`，让表单行高整齐对齐。
- **需要选择开始与结束日期范围**：请使用[日期范围选择器](/arc/date-range-picker)，支持双月视图、悬停范围预览、快捷预设以及“应用/取消”草稿确认流。
- **选择一天中的具体时刻**：请搭配[时间选择器](/arc/time-picker)使用。`Calendar` 仅处理 `DateOnly`，不包含时间部分。
- **按日期排序的多条记录列表**：发票、订单或审计流水请使用[数据表格](/arc/data-grid)。
- **跨天日程与团队排期视图**：当需要展示事件条、跨天日程或周时间轴时，请使用[月历](/arc/month-calendar)、[周历](/arc/week-calendar)或[日程表](/arc/scheduler)。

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

<Calendar SelectedDate="@_selected.Value"
          SelectedDateChanged="@(date => _selected.Value = date)" />

@code {
    readonly State<DateOnly> _selected = new(DateOnly.FromDateTime(DateTime.Today));
}
```

### C# 用法

```csharp
using AwA.Arc;

var selected = DateOnly.FromDateTime(DateTime.Today);

var calendar = new Calendar
{
    SelectedDate = selected,
    DisplayMonth = new DateOnly(2026, 11, 1),
    SelectedDateChanged = date => selected = date,
};
```

### 结构

1. **顶部导航栏**：左侧为上一月箭头按钮，中间显示基于 `CultureInfo.CurrentCulture` 的本地化年月标题（`MMMM yyyy`），右侧为下一月箭头按钮。左右按钮均为 `32px` 圆形幽灵图标按钮（`size-8 rounded-pill`）。
2. **星期栏**：根据解析后的每周起始日（`CalendarMath.ResolveFirstDayOfWeek`）排列七列简短星期名称（`ShortestDayNames`）。
3. **六周日期网格**：通过 `CalendarMath.LayoutMonth` 生成 7 列 × 6 行的日期格，每个日期为 `36px × 36px`（`h-9 w-9 rounded-pill`）的等宽数字（`tabular-nums`）按钮。相邻月份的前后补齐日期以 `50%` 不透明度显示（`opacity-50`）。
4. **今日与选中态**：当日带有 `1px` 强调色描边环（`ring-1 ring-accent text-accent`）；已选中日期填充 `--arc-accent` 背景并使用 `--arc-accent-foreground` 文字颜色。
5. **面板容器**：固定 `288px` 宽度（`w-[288px]`）的圆角面板（`rounded-panel border border-border bg-surface p-4 shadow-resting`）。固定 6 行结构保证了翻月时高度恒定，不会引起下方内容跳动。

### 受控与非受控选择

- **受控模式**：传入 `SelectedDate`（`DateOnly?`）并在 `SelectedDateChanged` 回调中更新外部状态，选中高亮会随状态重建同步更新。
- **非受控模式**：将 `SelectedDate` 保留为 `null`，可选传入 `DefaultDate` 作为初始日期，组件会通过 `ControllableState<DateOnly?>` 自行维护选中态。
- **跨月点击**：点击相邻月份的补齐日期（带有 `data-outside-month="true"`）时，会选中该日期并自动将视图切换到该日期所在的月份。

## 示例

### 非受控默认日期

只需设置 `DefaultDate` 即可启用自管理选中状态，无需额外绑定外部状态。

<Demo name="Uncontrolled default date" />

### 通过代码跳转显示月份

传入 `DisplayMonth`（目标月份中的任意 `DateOnly`）即可从应用状态切换可见月份，而不会覆盖当前的 `SelectedDate`：

```xml
@using AwA.Arc

<Calendar DefaultDate="@(new DateOnly(2026, 11, 12))"
          DisplayMonth="@_visibleMonth.Value" />

@code {
    readonly State<DateOnly?> _visibleMonth = new(new DateOnly(2026, 12, 1));
}
```

### 最佳实践

- **将 `Calendar` 留给需要常驻展示月视图的场景**：在空间紧凑的表单行内，请改用[日期选择器](/arc/date-picker)。
- **避免重复月份标题**：组件顶部已包含本地化年月标题，外层卡片标题应聚焦业务用途（例如“入住日期”或“发布日”）。
- **搭配可读摘要**：当选定日期会影响后续计算（如入住天数或结算期）时，可在主要操作按钮旁用清晰文本回显已选日期。

### 组合与外观属性

`Calendar` 支持通过 `Class` 向根级 `grid` 容器合并 Tailwind/Arc 工具类（如调整阴影或外边距）。内置设计令牌（`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-surface`、`--arc-border`、`--arc-foreground`）会自动适配浅色、深色与高对比度主题。

## 动效

- 日期格与翻月按钮在悬停、选中切换及键盘焦点环触发时采用平滑的 `transition-colors` 过渡。
- 静止状态下不运行任何常驻计时器或空转帧循环。

## 无障碍与键盘

- **网格语义**：根容器使用 `role="grid"`，并将 `aria-label` 设为当前显示月份和年份（如 `"2026年11月"` 或 `"November 2026"`）。
- **日期按钮**：每个日期单元格都是原生 `<button type="button">`，`aria-label` 使用当前文化的长日期格式（`dt.ToString("D", culture)`）。已选日期暴露 `aria-pressed="true"` 与 `data-selected="true"`；今日带有 `data-today="true"`；相邻月份日期带有 `data-outside-month="true"`。
- **翻月按钮**：上一月与下一月按钮分别提供 `"Previous month"` 与 `"Next month"` 无障碍名称。
- **焦点环**：所有可交互按钮在 `focus-visible` 时显示 2px `--arc-focus-ring` 焦点环。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在月份导航按钮与网格中的日期按钮之间移动焦点。 |
| `Enter` / `Space` | 激活聚焦的翻月按钮（切换月份）或选中聚焦的日期格。 |

## API 参考

`Calendar` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SelectedDate` | `DateOnly?` | `null` | 受控选中日期；留空 (`null`) 时进入非受控模式。 |
| `DefaultDate` | `DateOnly?` | `null` | 非受控模式下的初始选中日期。 |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | 用户点选某一天时触发的回调。 |
| `DisplayMonth` | `DateOnly?` | `null` | 以编程方式跳转当前显示的月份（仅使用年和月）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind 类名。 |

## 相关组件

- [日期选择器](/arc/date-picker)：带格式化触发按钮的浮动 `Calendar` 弹层字段。
- [日期范围选择器](/arc/date-range-picker)：带预设、悬停预览及“应用/取消”草稿流程的双月范围选择器。
- [日期周期选择器](/arc/date-period-picker)：支持月、季度与财年切换的周期选择器，含预设与已结账期提示。
- [时间选择器](/arc/time-picker)：支持步长列表与多列时/分/秒布局的 12/24 小时制时间选择器。
- [月历](/arc/month-calendar)：适用于团队排期与跨天事件展示的完整月历视图。

## 源码

- `src/AwA.Arc.Primitives/Pickers/Calendar.cs`
- NuGet 包：`AwAUI.Arc`
