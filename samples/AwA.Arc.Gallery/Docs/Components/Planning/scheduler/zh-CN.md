---
title: "日程调度器"
summary: "六视图日历调度器组件（Day、WorkWeek、Week、Month、Agenda、ResourceTimeline），支持 RFC 5545 RRULE 重复规则展开、单次与整序列编辑、重叠排布聚类与实时容量冲突检测。"
---

<Demo name="Six-view resource scheduler" />

## 何时使用

`Scheduler` 在保留式 `DrawingSurface` 上提供可在六种视图（`Day`、`WorkWeek`、`Week`、`Month`、`Agenda`、`ResourceTimeline`）间无缝切换的日程与资源调度画布。事件支持 RFC 5545 `RRULE` 重复规则（`SchedulerRecurrenceRule.ParseRRule` / `ToRRuleString`）、拖拽平移与边缘调时长（兼容时间网格、月历跨天及跨资源泳道拖拽）、并发事件并排聚类布局、基于资源容量的实时冲突检测，以及拖拽重复事件时弹出的"仅本次 / 整条系列"范围确认栏。

- **会议室与共享资源排班**：将 `Resources`（含 `Capacity` 容量上限）与 `SchedulerView.ResourceTimeline` 配合使用，调度员可直接跨泳道拖拽调整占用资源，超额预订时顶部工具栏（`[data-slot="arc-scheduler-conflict-badge"]`）与卡片立即标出冲突。
- **周期性团队例会与轮班排期**：配置 `SchedulerRecurrenceRule`（支持 `Daily`、`Weekly`、`Monthly`、`Yearly`、`Interval`、`Count`、`Until`、`ByDay`、`ByMonthDay` 与 `Exceptions`），编辑时自主选择更新 **Only this occurrence**（仅此日程）或 **Entire series**（整个系列）。
- **多尺度日程浏览**：在按小时划分的 `Day` / `WorkWeek` / `Week`、支持跨天拖拽的 `Month` 六周网格与按时间顺序排列的 `Agenda` 议程列表之间即时切换。

## 何时不用

- **聚焦空闲时段挑选与智能排程的复合区块**：需要自动推荐可预约时段而非完整日历管理时，请使用[智能排程](/arc/smart-scheduler)或[可用时段选择器](/arc/availability-picker)。
- **轻量日期选择或纯月/周视图**：仅需选择日期而非拖拽调度资源时，请使用[日历](/arc/calendar)、[月历](/arc/month-calendar)或[周历](/arc/week-calendar)。
- **面向多月项目 WBS 与关键路径的依赖排期**：请使用[甘特图](/arc/gantt-chart)。

## 用法

安装 `AwAUI.Arc.Planning`，并在应用启动时注册一次 Arc 主题令牌与规划套件样式：

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Planning

<Scheduler Events="@_events"
           Resources="@_resources"
           Date="@_anchorDate"
           View="SchedulerView.Week"
           StartHour="8"
           EndHour="20"
           Height="480"
           OnEventChange="@HandleEventChange"
           OnConflictsChange="@HandleConflictsChange" />

@code {
    readonly DateOnly _anchorDate = new(2026, 11, 2);
    static readonly DateTimeOffset BaseMon = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);

    readonly SchedulerResource[] _resources =
    [
        new("atlas", "Atlas 会议室", Capacity: 1),
        new("orion", "Orion 会议室", Capacity: 2),
    ];

    readonly SchedulerEvent[] _events =
    [
        new("standup", "周例会", BaseMon, BaseMon.AddHours(1), ResourceId: "atlas",
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Count: 4)),
        new("crit", "设计评审", BaseMon.AddMinutes(30), BaseMon.AddMinutes(90), ResourceId: "atlas"),
    ];

    void HandleEventChange(SchedulerEventChangeEvent e) { }
    void HandleConflictsChange(IReadOnlyList<SchedulerConflict> conflicts) { }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;

var rule = SchedulerRecurrenceRule.ParseRRule("FREQ=WEEKLY;INTERVAL=1;BYDAY=MO,WE,FR;COUNT=12");

var scheduler = new Scheduler
{
    Events =
    [
        new SchedulerEvent(
            Id: "shift-1",
            Title: "值班交接",
            Start: new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero),
            End: new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.Zero),
            ResourceId: "ops",
            Recurrence: rule),
    ],
    Resources = [new("ops", "运维值班台", Capacity: 1)],
    View = SchedulerView.ResourceTimeline,
    Date = new DateOnly(2026, 11, 2),
    WeekStart = DayOfWeek.Monday,
    Height = 560.0,
    OnEventSelect = occ => Console.WriteLine(occ?.SourceEvent.Title),
};
```

## 结构与状态

`Scheduler` 由顶部导航/视图工具栏（`SchedulerToolbarLeaf`）、按需出现的重复编辑范围确认条（`ScopePromptLeaf`）以及保留式 `DrawingSurface`（`[data-slot="arc-scheduler-surface"]`）组成：

1. **工具栏**：包含 **Today** 按钮、上一页/下一页箭头、当前年月文本、当 `Conflicts.Count > 0` 时显示的危险色冲突计数徽章（`[data-slot="arc-scheduler-conflict-badge"]`），以及用于在 `Day`、`Work Week`、`Week`、`Month`、`Agenda`、`Resources` 间切换的分段控制器。
2. **重复系列范围提示条（`[data-slot="arc-scheduler-scope-prompt"]`）**：未显式指定 `SchedulerEditScope` 而拖拽修改重复事件实例时弹出，提供 **Only this occurrence**（`[data-slot="arc-scheduler-scope-single"]`）、**Entire series**（`[data-slot="arc-scheduler-scope-series"]`）和 **Cancel**。
3. **六视图画布**：
   - `Day`、`WorkWeek`、`Week`：按 `StartHour..EndHour` 划分的垂直时间网格，重叠事件通过 `SchedulerEngine.LayoutOverlapClusters` 自动分列并排。
   - `Month`：7×6 月历网格，支持跨天格拖拽与水平左右边缘调跨度（`EdgePx = 7px`）。
   - `Agenda`：按时间顺序列出未来 14 天窗口内的全部展开日程实例。
   - `ResourceTimeline`：按 `Resources` 划分水平资源行，时间拖拽按 30 分钟步长吸附，并支持跨资源行改派 `ResourceId`。

### 交互状态

- **容量冲突（`HasConflict`）**：并发占用超出资源 `Capacity` 的实例会显示 `--arc-danger` 左侧竖条、危险边框及圆形 `"!"` 警告徽章，并通过 `OnConflictsChange` 输出完整 `SchedulerConflict` 列表。
- **重复日程实例（`IsRecurring`）**：标题自动带 `"↻ "` 前缀，交互修改时提示选择单次或整系列作用域。
- **选中**：当前选中日程以 `--arc-focus-ring` 描边高亮。
- **只读（`ReadOnly` 或 `SchedulerEvent.ReadOnly`）**：禁用拖拽平移、边缘调期和重复编辑提示，保留视图切换、日期导航和选中。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`Scheduler` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning-subtle`

## 动效

- `Scheduler` 在 `View`、`Date`、`Events`、`Resources` 或主题令牌变更时直接在 `DrawingSurface` 上重绘六种视图，无 DOM 重建开销。
- 工具栏视图切换胶囊与作用域提示栏按钮遵循 `ArcThemeManager.MotionLevel`，在 **Reduced** 与 **Off** 模式下由 `arc-planning.css` 关闭过渡动画。

## 无障碍与键盘

- **语义角色**：外层容器与 `DrawingSurface` 均暴露 `role="region"` 与 `aria-label`（取自 `AriaLabel`，默认 `"Scheduler"`）。
- **实时播报**：视图切换、重复编辑作用域提示以及单次/系列更新提交都会通过 `[data-slot="arc-planning-announcer"]`（`role="status"`、`aria-live="polite"`）向辅助技术播报。
- **按钮标签**：上一页/下一页导航按钮提供 `"Previous"` 与 `"Next"` 的 `aria-label`，绘图表面支持键盘聚焦（`TabIndex="0"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 按当前视图跨度向前或向后翻页（`Day`/`ResourceTimeline` 为 `1` 天，`WorkWeek`/`Week` 为 `7` 天，`Month` 为 `1` 个月，`Agenda` 为 `14` 天）。 |
| `T` | 将 `ActiveDate` 快速跳转到今天（`GoToday()`）。 |
| `Escape` | 关闭打开的重复事件"仅本次/整系列"确认横幅（`CancelPendingScope()`）。 |
| `Tab` / `Shift+Tab` | 在工具栏导航按钮、视图分段切换器、作用域提示按钮和绘图表面之间切换焦点。 |

## 响应式与性能说明

- **响应式**：`Measure` 自动填满父容器宽度并遵循 `Height`（默认 `560`，最小 `220`）；时间网格小时高度与资源列宽按可用绘制边界自适应缩放。
- **性能**：`SchedulerEngine.ExpandOccurrences` 将 RRULE 展开限制在当前可见日期窗口内（每条系列上限 `MaxGeneratedPerSeries = 2000`），并在连续绘制间复用 `TextLayout` 缓存。

## API 参考

`Scheduler` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Events` | `IReadOnlyList<SchedulerEvent>?` | `[]` | 日程事件集合，支持可选 RFC 5545 `SchedulerRecurrenceRule` 重复规则。 |
| `Resources` | `IReadOnlyList<SchedulerResource>?` | `[]` | 带有 `Capacity` 容量上限的房间、人员或设备资源集合。 |
| `View` | `SchedulerView` | `SchedulerView.Week` | 当前显示视图（`Day`、`WorkWeek`、`Week`、`Month`、`Agenda`、`ResourceTimeline`）。 |
| `Date` | `DateOnly?` | `Today` | 决定当前可见范围的锚点日期；默认取当前 UTC 日期。 |
| `StartHour` | `int` | `8` | 时间网格与 `ResourceTimeline` 视图的起始小时（`0..22`）。 |
| `EndHour` | `int` | `20` | 时间网格与 `ResourceTimeline` 视图的结束小时（`StartHour + 2..24`）。 |
| `WeekStart` | `DayOfWeek` | `DayOfWeek.Monday` | `Week` 与 `Month` 视图中每周的第一天。 |
| `ReadOnly` | `bool` | `false` | 禁用拖拽移动、调期与重复编辑，保留翻页与选中。 |
| `Height` | `double` | `560` | 调度器画布视口高度（逻辑像素，最小 `220`）。 |
| `AriaLabel` | `string` | `"Scheduler"` | 暴露在根区域与绘图表面的无障碍名称。 |
| `OnViewChange` | `Action<SchedulerView>?` | `null` | 切换 `SchedulerView` 视图后触发。 |
| `OnDateChange` | `Action<DateOnly>?` | `null` | 翻页或点击今天更新锚点日期后触发。 |
| `OnEventSelect` | `Action<SchedulerEventOccurrence?>?` | `null` | 点击选中日程实例卡片时触发。 |
| `OnEventChange` | `Action<SchedulerEventChangeEvent>?` | `null` | 日程移动、调期或跨资源改派后触发（含最终确认的 `SchedulerEditScope`）。 |
| `OnConflictsChange` | `Action<IReadOnlyList<SchedulerConflict>>?` | `null` | 每次重新计算可见实例及冲突列表后触发。 |
| `ActiveView` | `SchedulerView` | `—` | 只读：当前实际显示中的调度视图。 |
| `ActiveDate` | `DateOnly` | `—` | 只读：当前实际显示的锚点日期。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `SchedulerView` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Day` | `0` | 单日按小时时间网格视图。 |
| `WorkWeek` | `1` | 周一至周五五天时间网格视图。 |
| `Week` | `2` | 从 `WeekStart` 起的七天时间网格视图。 |
| `Month` | `3` | 六行七列月历视图，支持跨天格拖拽与调跨度。 |
| `Agenda` | `4` | 按时间顺序展示 14 天内全部日程实例的议程列表。 |
| `ResourceTimeline` | `5` | 按 `SchedulerResource` 划分水平时间轴，支持跨资源拖拽改派。 |

### `SchedulerRecurrenceFrequency` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Daily` | `0` | 每隔 `Interval` 天重复一次。 |
| `Weekly` | `1` | 每隔 `Interval` 周重复一次（可配合 `ByDay` 指定星期）。 |
| `Monthly` | `2` | 每隔 `Interval` 月重复一次（可配合 `ByMonthDay` 指定日期）。 |
| `Yearly` | `3` | 每隔 `Interval` 年重复一次。 |

### `SchedulerEditScope` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Single` | `0` | 仅拆分并修改当前选中的单次日程实例（并将原日期加入 `Exceptions`）。 |
| `Series` | `1` | 修改整个重复系列 `SchedulerEvent` 的规则与属性。 |

### `SchedulerRecurrenceRule` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Frequency` | `SchedulerRecurrenceFrequency` | `—` | 基础 RFC 5545 重复频率（`Daily`、`Weekly`、`Monthly`、`Yearly`）。 |
| `Interval` | `int` | `1` | 重复步长间隔（`>= 1`）。 |
| `Count` | `int?` | `null` | 可选最大生成实例次数上限。 |
| `Until` | `DateTimeOffset?` | `null` | 可选重复展开截止时间戳（含）。 |
| `ByDay` | `IReadOnlyList<DayOfWeek>?` | `null` | 可选星期过滤集合（对应 RRULE `BYDAY`）。 |
| `ByMonthDay` | `int?` | `null` | 可选每月几号（`1..31`，对应 RRULE `BYMONTHDAY`）。 |
| `Exceptions` | `IReadOnlyList<DateOnly>?` | `null` | 从重复展开中排除的特定日期列表（如已被单独修改的实例）。 |

### `SchedulerResource` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 资源唯一标识，与 `SchedulerEvent.ResourceId` 关联。 |
| `Name` | `string` | `—` | 显示在 `ResourceTimeline` 左侧的资源名称。 |
| `Group` | `string?` | `null` | 可选的资源分组名称。 |
| `Color` | `Color?` | `null` | 可选的资源列指示圆点颜色。 |
| `Capacity` | `int` | `1` | 允许同时占用的最大并发日程数，超出将产生 `SchedulerConflict`。 |

### `SchedulerEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 日程唯一标识。 |
| `Title` | `string` | `—` | 显示在日程卡片上的标题。 |
| `Start` | `DateTimeOffset` | `—` | 日程开始时间。 |
| `End` | `DateTimeOffset` | `—` | 日程结束时间。 |
| `IsAllDay` | `bool` | `false` | 是否标记为全天日程。 |
| `ResourceId` | `string?` | `null` | 可选关联的 `SchedulerResource.Id`。 |
| `Color` | `Color?` | `null` | 可选日程卡片强调色。 |
| `Description` | `string?` | `null` | 可选详细描述文本。 |
| `Location` | `string?` | `null` | 可选地点文本。 |
| `Recurrence` | `SchedulerRecurrenceRule?` | `null` | 可选 RFC 5545 重复规则配置。 |
| `SeriesId` | `string?` | `null` | 拆分单次覆盖实例时记录的原系列 ID。 |
| `OriginalStart` | `DateTimeOffset?` | `null` | 单次覆盖实例调整前的原定开始时间。 |
| `ReadOnly` | `bool` | `false` | 单独锁定该日程，禁止拖拽移动与调期。 |
| `Metadata` | `object?` | `null` | 附加在日程上的自定义业务对象。 |

### `SchedulerEventOccurrence` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `—` | 对应的源 `SchedulerEvent` 定义。 |
| `OccurrenceId` | `string` | `—` | 展开后的实例唯一 ID（`Id` 或 `Id@timestamp`）。 |
| `Start` | `DateTimeOffset` | `—` | 该实例的实际开始时间。 |
| `End` | `DateTimeOffset` | `—` | 该实例的实际结束时间。 |
| `IsRecurring` | `bool` | `—` | 是否由 `Recurrence` 规则展开生成。 |
| `OriginalOccurrenceStart` | `DateTimeOffset` | `—` | 本次编辑前该实例的原始开始时间。 |
| `HasConflict` | `bool` | `false` | 当并发占用超出资源 `Capacity` 时为 `true`。 |
| `ConflictCount` | `int` | `0` | 该实例涉及的重叠冲突数量。 |

### `SchedulerConflict` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OccurrenceAId` | `string` | `—` | 冲突双方中的第一个实例 ID。 |
| `OccurrenceBId` | `string` | `—` | 冲突双方中的第二个实例 ID。 |
| `ResourceId` | `string?` | `—` | 超出容量的共享资源 ID；全局冲突时为 `null`。 |
| `OverlapStart` | `DateTimeOffset` | `—` | 时间重叠区间的开始时刻。 |
| `OverlapEnd` | `DateTimeOffset` | `—` | 时间重叠区间的结束时刻。 |

### `SchedulerEventChangeEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `—` | 应用变更前的原始事件对象。 |
| `Occurrence` | `SchedulerEventOccurrence` | `—` | 被拖拽或调整时长的日程实例。 |
| `NewStart` | `DateTimeOffset` | `—` | 更新后的开始时间。 |
| `NewEnd` | `DateTimeOffset` | `—` | 更新后的结束时间。 |
| `NewResourceId` | `string?` | `—` | 更新后的 `ResourceId`（在 `ResourceTimeline` 跨行拖拽后会变更）。 |
| `Scope` | `SchedulerEditScope` | `—` | 确认执行的编辑作用域（`Single` 或 `Series`）。 |
| `ChangeKind` | `string` | `—` | 变更类型（`"move"` 或 `"resize"`）。 |

## 相关组件

- [Smart scheduler](/arc/smart-scheduler)：带智能时段推荐与预约表单的排程区块。
- [Availability picker](/arc/availability-picker)：适合自助预约选时段的紧凑空闲时间选择器。
- [Gantt chart](/arc/gantt-chart)：支持任务依赖与关键路径分析的虚拟化甘特图。
- [Kanban view](/arc/kanban-view)：支持泳道与软/硬 WIP 限制的看板视图。
- [Dashboard host](/arc/dashboard-host)：支持全局筛选总线的可拖拽仪表盘宿主容器。

## 源码

- `src/AwA.Arc.Planning/Scheduler/Scheduler.cs`
- `src/AwA.Arc.Planning/Scheduler/SchedulerModels.cs`
- `src/AwA.Arc.Planning/Scheduler/SchedulerEngine.cs`
- NuGet 包：`AwAUI.Arc.Planning`
