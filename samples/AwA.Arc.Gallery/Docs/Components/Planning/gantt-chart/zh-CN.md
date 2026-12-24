---
title: "甘特图"
summary: "行列双虚拟化的 WBS 甘特图控件，支持五级时间缩放、拖拽平移/调期/改进度、里程碑、拖拽连线创建依赖、关键路径计算、基线对比与自定义工作日历。"
---

<Demo name="Virtualized WBS Gantt chart" />

## 何时使用

`GanttChart` 基于保留式 `DrawingSurface` 绘制大规模分层项目进度计划，左侧固定 WBS 任务树，右侧时间轴同时实现行与列视口虚拟化。父级摘要任务会自动向上汇总子任务起止时间与加权进度；任务间支持拖拽创建四种逻辑依赖并自动执行成环校验与关键路径（CPM）浮动时间计算；配合 `GanttWorkingCalendar` 可在时间轴上自动着色非工作日/节假日并在拖拽时跳过非工作日对齐。

- **版本发布与大型项目路线图**：按 `Hour`、`Day`、`Week`、`Month` 或 `Quarter` 五级刻度编排阶段摘要、子任务与菱形里程碑（`IsMilestone = true`），并对比 `BaselineStart` / `BaselineEnd` 原始基线偏差。
- **依赖驱动的进度排期**：从任务条右侧端口拖线到目标任务即可创建依赖（`FinishToStart`、`StartToStart`、`FinishToFinish`、`StartToFinish`），由 `GanttEngine` 自动检测环路并用危险色高亮零浮动关键路径。
- **考虑节假日与班次的工程排期**：通过 `GanttWorkingCalendar` 自定义 `WorkingDays` 与 `Holidays`，开启 `SkipNonWorkingDays` 后拖拽任务会自动跳过周末与法定节假日。
- **超大规模 WBS 计划**：通过 `ComputeVisibleRowRange` 与 `ComputeVisibleColumnRange` 仅绘制视口内可见行与可见列刻度，在数千条任务下依然保持流畅交互。

## 何时不用

- **无需 CPM 与拖拽改期的轻量进度条**：仅需展示精简里程碑与只读计划块时，请使用[甘特时间轴](/arc/gantt-timeline)或[时间线](/arc/timeline)。
- **按小时预约或房间/人员排班日历**：需要 RFC 5545 重复日程与资源冲突徽章时，请使用[日程调度器](/arc/scheduler)。
- **以状态流转和在制品（WIP）限制为核心的看板**：请使用[看板视图](/arc/kanban-view)。
- **只需树形表格对比指标而无需时间轴**：请使用[树形表格](/arc/tree-table)。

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

<GanttChart Tasks="@_tasks"
            Dependencies="@_deps"
            Zoom="GanttZoomLevel.Week"
            ShowBaseline="true"
            ShowCriticalPath="true"
            ShowTodayLine="true"
            Height="420"
            OnTaskChange="@HandleTaskChange"
            OnDependencyCreate="@HandleDependencyCreate" />

@code {
    static readonly DateTimeOffset BaseDate = new(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);

    GanttTask[] _tasks =
    [
        new("phase-1", "Release 0.4", BaseDate, BaseDate.AddDays(1), IsSummary: true),
        new("t1", "需求与设计", BaseDate, BaseDate.AddDays(3), Progress: 1.0, ParentId: "phase-1",
            BaselineStart: BaseDate, BaselineEnd: BaseDate.AddDays(2)),
        new("t2", "核心实现", BaseDate.AddDays(3), BaseDate.AddDays(10), Progress: 0.6, ParentId: "phase-1"),
        new("m1", "正式发布", BaseDate.AddDays(10), BaseDate.AddDays(10), IsMilestone: true, ParentId: "phase-1"),
    ];

    GanttDependency[] _deps =
    [
        new("d1", "t1", "t2"),
        new("d2", "t2", "m1"),
    ];

    void HandleTaskChange(GanttTaskChangeEvent e) { }
    void HandleDependencyCreate(GanttDependencyCreateEvent e) { }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;

var calendar = new GanttWorkingCalendar
{
    Holidays = new HashSet<DateOnly> { new(2026, 11, 11) },
    SkipNonWorkingDays = true,
};

var gantt = new GanttChart
{
    Tasks = tasks,
    Dependencies = dependencies,
    Calendar = calendar,
    Zoom = GanttZoomLevel.Day,
    TreeColumnWidth = 260,
    RowHeight = 36,
    Height = 460,
    OnTaskSelect = task => Console.WriteLine(task?.Title),
};
```

## 结构与状态

`GanttChart` 由顶部工具栏（`GanttToolbarLeaf`）与保留式 `DrawingSurface`（`[data-slot="arc-gantt-surface"]`）组成，数据、缩放、滚动或主题令牌变更时直接重绘：

1. **工具栏**：包含 `Hour` / `Day` / `Week` / `Month` / `Quarter` 分段缩放开关、**Today** 定位按钮、**Critical path** 与 **Baseline** 显示开关，以及 WBS 全部展开/折叠按钮。
2. **左侧固定 WBS 树列**：展示自动或自定义层级编码（如 `1`、`1.1`）、按嵌套深度缩进的任务名称，以及可点击的父级折叠箭头。
3. **时间轴表头与非工作日底纹**：按当前缩放级别绘制时间刻度；在 `Hour` 与 `Day` 视图中自动为 `Calendar` 中的周末与节假日绘制底纹。
4. **任务条、里程碑与基线**：摘要行绘制汇总横条，普通任务绘制带完成进度填充的圆角条、左右边缘调期热区（`8px`）、可选进度拖动手柄（`ShowProgressHandles`）、右侧依赖连线端口、底部基线对比条以及菱形里程碑标记（`IsMilestone`）。
5. **依赖箭头与今日线**：正交折线与箭头按关键路径状态着色，开启 `ShowTodayLine` 时绘制垂直 `"Today"` 标记线。

### 交互状态

- **只读（`ReadOnly` 或 `GanttTask.ReadOnly`）**：禁止拖拽平移、边缘调期、拖动进度和创建依赖，保留展开/折叠、滚动、缩放与行选中。
- **选中与悬停**：高亮当前 WBS 行与任务条外框（`FocusRing`），并在悬停或选中时显示进度手柄与连线端口。
- **关键路径（`ShowCriticalPath`）**：使用 `--arc-danger` 高亮零总浮动时间的任务及关键依赖箭头。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`GanttChart` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`

## 动效

- `GanttChart` 在指针拖拽、滚轮滑动、缩放切换与主题变更时直接在 `DrawingSurface` 上重绘，不产生 DOM 重建或逐帧 CSS 过渡延迟。
- 顶部工具栏按钮遵循 `ArcThemeManager.MotionLevel`，在 **Reduced** 或 **Off** 模式下由 `arc-planning.css` 关闭悬停/激活过渡。

## 无障碍与键盘

- **语义角色**：外层容器与 `DrawingSurface` 均暴露 `role="region"` 与 `aria-label`（取自 `AriaLabel`，默认 `"Gantt chart"`）。
- **实时播报**：缩放切换、跳转今日、展开/折叠组、任务日期/进度更新以及被拦截的循环依赖都会通过 `[data-slot="arc-planning-announcer"]`（`role="status"`、`aria-live="polite"`）向读屏器播报。
- **键盘焦点**：绘图区支持通过 `TabIndex="0"` 获取键盘焦点。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 选中下一行或上一行可见 WBS 任务并触发 `OnTaskSelect`。 |
| `ArrowLeft` / `ArrowRight` | 将时间轴横向滚动 `60` 像素。 |
| `Enter` / `Space` | 切换当前选中摘要任务的折叠/展开状态。 |
| `+` / `=` | 放大时间刻度一级（向 `GanttZoomLevel.Hour` 靠近）。 |
| `-` | 缩小时间刻度一级（向 `GanttZoomLevel.Quarter` 靠近）。 |

## 响应式与性能说明

- **响应式**：`Measure` 自适应容器可用宽度（左侧树列宽度上限限制在视口宽度的 `48%` 内），画布高度由 `Height` 控制（默认 `460`，最小 `180`）。
- **性能**：`Paint` 阶段通过 `ComputeVisibleRowRange`（上下各 2 行预渲染）与 `ComputeVisibleColumnRange`（左右各 1 列预渲染）仅处理视口可见元素与相邻依赖边，配合有界 `TextLayout` 缓存保持恒定帧率。

## API 参考

`GanttChart` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Tasks` | `IReadOnlyList<GanttTask>?` | `[]` | WBS 任务、摘要组、里程碑、进度（`0..1`）及基线日期集合。 |
| `Dependencies` | `IReadOnlyList<GanttDependency>?` | `[]` | 用于绘制连线和执行 CPM 关键路径计算的任务依赖集合。 |
| `Zoom` | `GanttZoomLevel` | `GanttZoomLevel.Week` | 时间轴缩放粒度（`Hour`、`Day`、`Week`、`Month`、`Quarter`）。 |
| `Calendar` | `GanttWorkingCalendar?` | `Default` | 工作日、节假日及非工作日吸附规则配置。 |
| `Today` | `DateTimeOffset?` | `null` | 今日标记线参考时间；默认取 `DateTimeOffset.UtcNow`。 |
| `ShowBaseline` | `bool` | `true` | 是否在任务条下方显示原始基线对比条。 |
| `ShowCriticalPath` | `bool` | `true` | 是否以危险色高亮关键路径任务与依赖线。 |
| `ShowTodayLine` | `bool` | `true` | 是否显示垂直今日参考线。 |
| `ShowProgressHandles` | `bool` | `true` | 是否在悬停/选中非只读任务条时显示进度拖动手柄。 |
| `ReadOnly` | `bool` | `false` | 全局只读开关，禁止交互改期、改进度和创建依赖。 |
| `RowHeight` | `double` | `34` | 每行 WBS 任务的高度（逻辑像素，最小 `22`）。 |
| `TreeColumnWidth` | `double` | `248` | 左侧固定 WBS 树列宽度（逻辑像素，最小 `120`，最大占视口 `48%`）。 |
| `Height` | `double` | `460` | 甘特图视口高度（逻辑像素，最小 `180`）。 |
| `SelectedTaskId` | `string?` | `null` | 受控传入的当前选中任务 ID。 |
| `AriaLabel` | `string` | `"Gantt chart"` | 暴露在根区域与绘图表面的无障碍名称。 |
| `OnTaskChange` | `Action<GanttTaskChangeEvent>?` | `null` | 任务被移动、调期或调整进度后触发。 |
| `OnDependencyCreate` | `Action<GanttDependencyCreateEvent>?` | `null` | 从端口拖拽创建合法无环依赖时触发。 |
| `OnTaskSelect` | `Action<GanttTask?>?` | `null` | 选中某行或任务条时触发。 |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | 折叠或展开摘要任务时触发，传入 `(taskId, isCollapsed)`。 |
| `OnZoomChange` | `Action<GanttZoomLevel>?` | `null` | 缩放粒度变化时触发。 |
| `ActiveZoom` | `GanttZoomLevel` | `—` | 只读：当前实际生效的缩放级别。 |
| `ScrollX` | `double` | `—` | 只读：时间轴横向滚动偏移（像素）。 |
| `ScrollY` | `double` | `—` | 只读：任务行纵向滚动偏移（像素）。 |
| `VisibleRows` | `IReadOnlyList<GanttRow>` | `—` | 只读：折叠过滤与汇总计算后的扁平化可见行集合。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `GanttZoomLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Hour` | `0` | 按小时刻度展示（`44 px/小时`），适合日内精细排班。 |
| `Day` | `1` | 按天刻度展示（`40 px/天`），自动着色非工作日。 |
| `Week` | `2` | 按周刻度展示（`16 px/天`），适合迭代与多周计划。 |
| `Month` | `3` | 按月刻度展示（`5 px/天`），适合季度与年度排期。 |
| `Quarter` | `4` | 按季度刻度展示（`2 px/天`），适合跨年路线图。 |

### `GanttDependencyType` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `FinishToStart` | `0` | 完成-开始（`FS`）：前置任务完成后后续任务才能开始。 |
| `StartToStart` | `1` | 开始-开始（`SS`）：前置任务开始后后续任务才能开始。 |
| `FinishToFinish` | `2` | 完成-完成（`FF`）：前置任务完成后后续任务才能完成。 |
| `StartToFinish` | `3` | 开始-完成（`SF`）：前置任务开始后后续任务才能完成。 |

### `GanttTask` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 任务唯一标识。 |
| `Title` | `string` | `—` | 显示在 WBS 树列中的任务标题。 |
| `Start` | `DateTimeOffset` | `—` | 计划开始时间。 |
| `End` | `DateTimeOffset` | `—` | 计划结束时间。 |
| `Progress` | `double` | `0.0` | 完成进度比例，范围 `0.0` 到 `1.0`。 |
| `ParentId` | `string?` | `null` | 父任务 ID，用于构建多级 WBS 树形层级。 |
| `IsMilestone` | `bool` | `false` | 为 `true` 时渲染为零工期的菱形里程碑标记。 |
| `IsSummary` | `bool` | `false` | 将任务标记为汇总摘要节点。 |
| `Color` | `Color?` | `null` | 可选的自定义任务条或里程碑填充色。 |
| `BaselineStart` | `DateTimeOffset?` | `null` | 可选基线开始时间，用于偏差对比。 |
| `BaselineEnd` | `DateTimeOffset?` | `null` | 可选基线结束时间，用于偏差对比。 |
| `Assignee` | `string?` | `null` | 可选的任务负责人名称。 |
| `WbsCode` | `string?` | `null` | 可选显式 WBS 编码；省略时自动按树结构生成。 |
| `Collapsed` | `bool` | `false` | 父任务节点的初始折叠状态。 |
| `ReadOnly` | `bool` | `false` | 单独锁定该任务，禁止拖拽、调期与修改进度。 |
| `Metadata` | `object?` | `null` | 附加在任务上的自定义业务对象。 |
| `Duration` | `TimeSpan` | `—` | 计算工期（里程碑恒为 `TimeSpan.Zero`）。 |

### `GanttDependency` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 依赖关系唯一标识。 |
| `FromTaskId` | `string` | `—` | 前置任务 ID。 |
| `ToTaskId` | `string` | `—` | 后续任务 ID。 |
| `Type` | `GanttDependencyType` | `FinishToStart` | 依赖类型（`FS`、`SS`、`FF`、`SF`）。 |
| `Lag` | `TimeSpan` | `default` | 关键路径计算时应用的滞后或提前偏移量。 |

### `GanttWorkingCalendar` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `WorkingDays` | `IReadOnlySet<DayOfWeek>` | `周一至周五` | 被视为工作日的星期集合。 |
| `Holidays` | `IReadOnlySet<DateOnly>` | `空集合` | 从工作日中排除的特定节假日日期。 |
| `WorkStartHour` | `int` | `9` | 每日工作开始小时（`0–23`）。 |
| `WorkEndHour` | `int` | `17` | 每日工作结束小时（`0–23`）。 |
| `SkipNonWorkingDays` | `bool` | `true` | 度量工期与拖拽对齐时是否自动跳过非工作日。 |

### `GanttRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `—` | 原始任务记录。 |
| `Depth` | `int` | `—` | 从零开始的 WBS 层级深度。 |
| `WbsCode` | `string` | `—` | 解析后的层级编码（如 `"1.2"`）。 |
| `HasChildren` | `bool` | `—` | 该行是否包含子任务。 |
| `IsCollapsed` | `bool` | `—` | 当前折叠状态。 |
| `EffectiveStart` | `DateTimeOffset` | `—` | 摘要行自动汇总后的开始时间，或任务自身 `Start`。 |
| `EffectiveEnd` | `DateTimeOffset` | `—` | 摘要行自动汇总后的结束时间，或任务自身 `End`。 |
| `EffectiveProgress` | `double` | `—` | 摘要行按工期加权汇总后的进度，或任务自身 `Progress`。 |
| `IsCritical` | `bool` | `—` | CPM `TotalFloat` 小于等于零时为 `true`。 |
| `TotalFloat` | `TimeSpan` | `—` | 在不延误总工期的前提下可浮动的余量时间。 |

### `GanttTaskChangeEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `—` | 更新后的任务记录。 |
| `PreviousStart` | `DateTimeOffset` | `—` | 修改前的开始时间。 |
| `PreviousEnd` | `DateTimeOffset` | `—` | 修改前的结束时间。 |
| `PreviousProgress` | `double` | `—` | 修改前的完成进度。 |
| `ChangeKind` | `string` | `—` | 变更类型（`"move"`、`"resize"` 或 `"progress"`）。 |

### `GanttDependencyCreateEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FromTaskId` | `string` | `—` | 前置任务 ID。 |
| `ToTaskId` | `string` | `—` | 后续任务 ID。 |
| `Type` | `GanttDependencyType` | `—` | 创建的依赖类型（默认 `FinishToStart`）。 |

## 相关组件

- [Gantt timeline](/arc/gantt-timeline)：适合紧凑里程碑展示的轻量声明式时间轴区块。
- [Scheduler](/arc/scheduler)：支持六种日历视图、RRULE 重复规则与冲突检测的资源日程表。
- [Kanban view](/arc/kanban-view)：支持泳道、软/硬 WIP 限制与 AOT 快照的看板视图。
- [Dashboard host](/arc/dashboard-host)：支持筛选总线与错误边界隔离的可拖拽仪表盘容器。
- [Tree table](/arc/tree-table)：无时间轴的树形数据对比表格。

## 源码

- `src/AwA.Arc.Planning/Gantt/GanttChart.cs`
- `src/AwA.Arc.Planning/Gantt/GanttModels.cs`
- `src/AwA.Arc.Planning/Gantt/GanttEngine.cs`
- NuGet 包：`AwAUI.Arc.Planning`
