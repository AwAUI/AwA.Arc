---
title: "甘特图时间线"
summary: "交互式项目甘特图工作区，支持按阶段、团队或负责人分组折叠，日/周/月弹簧缩放、依赖冲突连线、条形拖拽改期与调整时长、撤销/重置以及任务详情与项目健康度面板。"
---

<Demo name="Gantt timeline" />

## 何时使用

`GanttTimeline` 是一款全页项目排期工作区，适用于跨越数周或数月、且任务之间存在前后依赖关系的路线图规划。任务归属在可折叠的分组泳道中（支持按阶段、团队或负责人分组），每个分组行会展示汇总进度条；正交依赖箭头将前置任务与后续任务连接起来（当任务早于前置任务完成就开始时自动标红）；今天（Today）竖线标出当前计划所处的时间点。

- **多阶段产品路线图**：直接水平拖拽任务条整体改期，或拖拽左右边缘调整起止时间与工期，改动自动吸附到整天并支持完整的 `Undo()` 与 `ResetPlan()` 撤销重置。
- **带依赖校验的发布计划**：通过正交折线箭头与右侧项目健康度面板中的实时冲突计数，快速识别前置任务未完成导致的排期冲突。
- **跨职能多视角切换**：无需重建页面状态即可在时间线（Timeline）、可排序列表（List）与动态（Activity）视图之间切换，或按 `phase`、`team`、`owner` 重新分组。
- **任务明细联动检查**：点击任意任务条或树形列表行，可在右侧详情面板中微调起止日期、工期、工作日与完成度，并查看 `Depends on`、`Blocks`、关联链接和变更记录。

## 何时不用

- **需要外部状态机与关键路径计算的可控甘特图原语**：若需要自行接管 WBS 层级与关键路径状态，请使用 [Gantt chart](/arc/gantt-chart)。
- **不依赖日历跨度的阶段看板**：若工作流以状态列流转为主，请使用 [Kanban board](/arc/kanban-board) 或 [Project board](/arc/project-board)。
- **按小时排布的日程与时段**：若需要规划单日内的具体时间块，请使用 [Week calendar](/arc/week-calendar) 或 [Month calendar](/arc/month-calendar)。
- **多智能体执行轨迹与工具调用时间轴**：请使用 [Agent timeline](/arc/agent-timeline) 展示并发 Agent 的思考、等待与交接连线。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与工作区控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<GanttTimeline Title="Atlas 4.0"
               Workspace="Waypoint"
               Today="@_today"
               DefaultZoom="week"
               DefaultGrouping="phase"
               DefaultCollapsed="@_collapsed"
               Phases="@_phases"
               Teams="@_teams"
               Tasks="@_tasks"
               OnTasksChange="@HandleTasksChanged"
               OnZoomChange="@HandleZoomChanged" />

@code {
    readonly DateTime _today = new(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc);
    readonly string[] _collapsed = ["discovery"];

    readonly GanttPhase[] _phases =
    [
        new("design", "Design"),
        new("build", "Build"),
    ];

    readonly GanttTeam[] _teams =
    [
        new("design", "Design", "orchid"),
        new("platform", "Platform", "teal"),
    ];

    readonly GanttTaskItem[] _tasks =
    [
        new("nav", "design", "Navigation model", "Emma Collins", 22, 16, BlockStatusTone.Accent, Progress: 1.0, TeamId: "design"),
        new("api", "build", "API contracts", "Daniel Kim", 28, 19, BlockStatusTone.Success, Progress: 0.75, TeamId: "platform", DependsOn: ["nav"]),
        new("handoff", "design", "Design handoff", "Emma Collins", 46, 0, BlockStatusTone.Accent, IsMilestone: true, TeamId: "design", DependsOn: ["nav", "api"]),
    ];

    void HandleTasksChanged(IReadOnlyList<GanttTaskItem> updated) { }
    void HandleZoomChanged(string zoom) { }
}
```

### 编程式 C# 用法

```csharp
using System;
using AwA.Arc.Blocks;

var timeline = new GanttTimeline
{
    Title = "Atlas 4.0",
    Workspace = "Waypoint",
    Today = new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc),
    DefaultZoom = "week",
    DefaultGrouping = "phase",
    OnReady = gantt => gantt.ScrollToToday(),
    OnTasksChange = tasks => SaveSchedule(tasks),
};
```

### 结构组成与视图模式

`GanttTimeline` 围绕单一驻留式 `DrawingSurface` 划分了五个互不触发整树重建的独立区域：

1. **顶部栏与工具栏（`GanttHeaderLeaf`）**：包含工作区面包屑、项目标题、`Timeline` / `List` / `Activity` 视图切换、任务搜索框、`Phase` / `Team` / `Owner` 分组切换、`Day` / `Week` / `Month` 缩放切换、`Today` 定位按钮、详情面板开关与 `New task` 新建按钮。
2. **驻留式甘特图画布（`[data-slot="arc-gantt-canvas"]`）**：左侧固定任务树列（宽 `252px`，窄屏下收窄至 `136px`），右侧绘制双层日历表头、周末底纹、Today 指示竖线、分组汇总进度条、带圆角折弯的依赖箭头、任务条以及菱形里程碑。
3. **辅助视图（`[data-slot="arc-gantt-list-view"]` 与 `[data-slot="arc-gantt-activity-view"]`）**：支持按 `Task`、`Start`、`Due`、`Progress` 排序的多列表格视图，以及可点击跳转并定位到对应任务条的活动信息流。
4. **右侧详情与项目健康度面板（`[data-slot="arc-gantt-side-panel"]`）**：未选中任务时展示整体完成率、各团队剩余人天负载以及冲突/滞后预警；选中任务后切换为任务检查器，支持起止日期与完成度步进微调，以及依赖上下游跳转。
5. **底部状态栏（`GanttFooterLeaf`）**：实时显示拖拽或排期状态提示，并提供 `Undo`（带历史步数计数）和 `Reset` 按钮。

### 编程式控制

可通过 `SetView`、`SetZoom`、`SetGrouping`、`SetSearchQuery`、`ToggleLane`、`SelectTask`、`RevealTask`、`ScrollToToday`、`AddNewTask`、`Undo` 和 `ResetPlan` 在代码中直接驱动工作区交互。

### 组合与外壳属性

`GanttTimeline` 支持标准的 AwAUI 组合属性：`Class` 将样式类合并到外层根容器，`Rest` 将未匹配的自定义属性透传至根节点。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **拖拽吸附与实时提示**：拖拽任务条或边缘手柄时，画布以 60fps 绘制虚线吸附幽灵框、垂直对齐参考线以及悬浮日期/工期提示；松手后使用 `ArcMotionPresets.Snappy` 弹簧回弹至吸附后的整天边界。
- **最短工期橡皮筋阻力**：将非里程碑任务条向内缩短至不足 1 天时，会触发柔和的橡皮筋阻尼并在松手后约束为至少 1 天。
- **缩放、定位与分组折叠**：`Day`（`34px/天`）、`Week`（`15px/天`）与 `Month`（`5px/天`）缩放围绕视口中心日期以 `ArcMotionPresets.Smooth` 弹簧平滑插值；`ScrollToToday()`、`RevealTask()`、折叠箭头旋转与行高展开均在画布内部完成，不触发 VDOM 重建。
- **动效档位适配**：响应 `ArcThemeManager.MotionLevel` 与本地 `MotionLevel` 覆盖；`Full` 启用完整弹簧物理动画，`Reduced` 与 `Off` 则直接落位。

## 无障碍与键盘

- **实时区域播报**：内置礼貌型 `role="status"`（`aria-live="polite"`、`aria-atomic="true"`）播报节点（`[data-slot="arc-block-announcer"]`），自动播报视图切换、缩放档位变更、分组方式切换、泳道折叠与撤销/重置操作。
- **画布键盘聚焦**：驻留式 `DrawingSurface` 支持键盘聚焦（`TabIndex="0"`、`Role.Region`），并带有 `"<Title> Gantt chart"` 无障碍标签。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `ArrowDown` | 将键盘焦点移至下一个可见任务或里程碑行。 |
| `ArrowUp` | 将键盘焦点移至上一个可见任务或里程碑行。 |
| `Alt + ArrowLeft` / `Alt + ArrowRight` | 将当前聚焦任务的开始日期向前或向后移动 1 天。 |
| `Alt + Shift + ArrowLeft` / `Alt + Shift + ArrowRight` | 将当前聚焦的非里程碑任务工期缩短或延长 1 天。 |
| `Enter` / `Space` | 选中当前聚焦任务并打开右侧详情面板。 |
| `Escape` | 清除当前选中任务，使右侧面板切回项目健康度概览。 |

## 响应式表现

- **左侧任务列收窄断点**：当画布宽度小于 `560px` 时，左侧固定任务名称列从 `252px` 自动收窄至 `136px`，并隐藏负责人小头像，为右侧日历区域留出充足空间。
- **右侧面板自适应停靠**：组件总宽达到 `980px` 及以上时，`312px` 宽的详情面板并排停靠在右侧；小于 `980px` 时默认折叠，打开后以 `300px` 浮层抽屉覆盖展示。
- **滚轮与拖拽平移**：支持触控板横向滚动、`Shift + 滚轮` 横向滚动、垂直内容未溢出时的滚轮横向平移，以及在空白网格区按住左键拖动画布。

## API 参考

`GanttTimeline` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Atlas 4.0"` | 显示在顶部栏与项目摘要面板中的项目标题。 |
| `Workspace` | `string` | `"Waypoint"` | 显示在顶部面包屑中的工作区名称。 |
| `Today` | `DateTime` | `2026-11-12` (UTC) | UTC 参考“今天”日期，用于定位 Today 竖线与初始滚动视口。 |
| `Phases` | `IReadOnlyList<GanttPhase>` | `DefaultPhases`（4 项） | 按阶段分组时使用的阶段定义列表。 |
| `Teams` | `IReadOnlyList<GanttTeam>` | `DefaultTeams`（4 项） | 带 OKLCH 色调标记的团队定义列表（`orchid`、`sky`、`teal`、`amber`）。 |
| `Tasks` | `IReadOnlyList<GanttTaskItem>` | `DefaultTasks`（18 项） | 初始加载的任务条与里程碑列表。 |
| `Updates` | `IReadOnlyList<GanttActivityUpdate>` | `DefaultUpdates`（8 项） | 初始活动动态记录，显示在 Activity 视图及任务详情中。 |
| `DefaultZoom` | `string` | `"week"` | 初始时间刻度缩放级别（`"day"`、`"week"` 或 `"month"`）。 |
| `DefaultGrouping` | `string` | `"phase"` | 初始分组维度（`"phase"`、`"team"` 或 `"owner"`）。 |
| `DefaultCollapsed` | `IReadOnlyList<string>` | `["discovery"]` | 初始处于折叠状态的分组泳道 ID 列表。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的本地动效级别覆盖，用于局部控制或测试。 |
| `OnReady` | `Action<GanttTimeline>?` | `null` | 组件挂载后触发一次，便于获取实例引用进行编程式控制。 |
| `OnTasksChange` | `Action<IReadOnlyList<GanttTaskItem>>?` | `null` | 当任务排期通过拖拽、键盘微调、步进器或撤销/重置发生变更时触发。 |
| `OnZoomChange` | `Action<string>?` | `null` | 时间轴缩放级别变更时触发。 |
| `Class` | `string?` | `null` | 合并到最外层根容器上的附加 CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获并转发到根节点上的未匹配属性字典。 |
| `ActiveView` | `string` | `"timeline"`（初始） | 只读当前激活视图（`"timeline"`、`"list"` 或 `"activity"`）。 |
| `ActiveZoom` | `string` | `"week"`（初始） | 只读当前缩放级别（`"day"`、`"week"` 或 `"month"`）。 |
| `ActiveGrouping` | `string` | `"phase"`（初始） | 只读当前分组方式（`"phase"`、`"team"` 或 `"owner"`）。 |
| `SelectedTaskId` | `string?` | `null` | 只读当前选中任务或里程碑的 ID。 |
| `SearchQuery` | `string` | `""` | 只读当前任务名称搜索过滤词。 |
| `ConflictCount` | `int` | 实时计算 | 只读当前存在前置依赖时间冲突的任务数量。 |
| `UndoCount` | `int` | `0` | 只读当前可撤销的历史快照步数。 |
| `IsDetailsPanelOpen` | `bool` | `true`（宽屏） | 只读右侧详情与健康度面板的展开状态。 |
| `CurrentTasks` | `IReadOnlyList<GanttTaskItem>` | 实时计算 | 只读当前内存中的任务排期列表快照。 |
| `CollapsedLanes` | `IReadOnlySet<string>` | 实时计算 | 只读当前已折叠的分组泳道 ID 集合。 |
| `OverallCompletion` | `double` | 实时计算 | 只读按工期加权的整体完成率（`0.0` 到 `1.0`）。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用完整的弹簧物理动画与平滑过渡。 |
| `Reduced` | `1` | 减弱动效：保留快速淡入淡出，取消空间位移动画与缩放滑动。 |
| `Off` | `2` | 完全关闭动画，所有状态变更立即到位。 |

### `BlockStatusTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 中性灰阶色调，用于常规或未分类任务。 |
| `Accent` | `1` | 主题强调色调，用于活跃的设计或移动端任务。 |
| `Success` | `2` | 青绿色调，表示平台研发或进展健康的任务。 |
| `Warning` | `3` | 琥珀色调，用于增长类或临近截止的任务提示。 |
| `Danger` | `4` | 危险警示色调，用于排期冲突或严重阻塞状态。 |

### `GanttTaskStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Done` | `0` | 任务进度达到 `100%`，或里程碑日期已过且无冲突。 |
| `OnTrack` | `1` | 进行中任务进度正常且不存在前置依赖冲突。 |
| `Behind` | `2` | 未完成任务已过 Today 或进度落后于当前时间占比。 |
| `Conflict` | `3` | 任务开始时间早于至少一个前置依赖任务的结束时间。 |
| `Upcoming` | `4` | 开始时间晚于 Today 的未来排期任务或里程碑。 |

### `GanttPhase`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 阶段唯一标识，对应 `GanttTaskItem.PhaseId`。 |
| `Name` | `string` | `—` | 显示在阶段泳道左侧标题栏的名称。 |

### `GanttTeam`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 团队唯一标识，对应 `GanttTaskItem.TeamId`。 |
| `Name` | `string` | `—` | 显示在分组标题和工作量统计中的团队名称。 |
| `Tone` | `string` | `—` | OKLCH 语义色名（`"orchid"`、`"sky"`、`"teal"` 或 `"amber"`）。 |

### `GanttTaskItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 任务或里程碑的唯一标识。 |
| `PhaseId` | `string` | `—` | 所属阶段 ID，用于阶段分组视图。 |
| `Title` | `string` | `—` | 渲染在左侧树列表与甘特条上的任务标题。 |
| `Owner` | `string` | `—` | 任务负责人的完整姓名。 |
| `StartDay` | `int` | `—` | 相对于时间轴起点的零基开始天数偏移量。 |
| `DurationDays` | `int` | `—` | 持续的日历天数（单日里程碑设为 `0`）。 |
| `Tone` | `BlockStatusTone` | `—` | 应用于任务条的语义色调。 |
| `DependsOnId` | `string?` | `null` | 兼容单前置任务的依赖 ID。 |
| `Progress` | `double` | `0.0` | 任务完成进度，取值范围为 `0.0` 到 `1.0`。 |
| `IsMilestone` | `bool` | `false` | 设为 `true` 时渲染为菱形里程碑标记而非矩形条。 |
| `TeamId` | `string?` | `null` | 可选团队 ID，用于按团队分组及计算团队剩余人天。 |
| `DependsOn` | `IReadOnlyList<string>?` | `null` | 前置依赖任务 ID 集合，用于绘制依赖箭头与冲突检测。 |
| `Links` | `IReadOnlyList<GanttTaskLink>?` | `null` | 关联的外部设计稿、Issue 或 PR 链接列表。 |

### `GanttTaskLink`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | 外部来源类型标识（如 `"github"` 或 `"figma"`）。 |
| `Label` | `string` | `—` | 详情面板中显示的主链接标题。 |
| `Detail` | `string?` | `null` | 分支名、PR 状态或文件说明等辅助信息。 |
| `Url` | `string?` | `null` | 可选的外部跳转链接地址。 |

### `GanttActivityUpdate`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 动态记录的唯一标识。 |
| `Person` | `string` | `—` | 执行该操作或发表更新的成员姓名。 |
| `Text` | `string` | `—` | 排期调整或状态变更的文字描述。 |
| `TaskId` | `string?` | `null` | 可选关联任务 ID，用于点击后跳转定位任务。 |
| `At` | `string` | `—` | 人类可读的相对或简短时间文本。 |

## 相关组件

- [Gantt chart](/arc/gantt-chart)：带关键路径与外部数据绑定的可控 WBS 排期表格原语。
- [Kanban board](/arc/kanban-board)：支持卡片悬浮倾斜拖拽、泳道分组与在制品上限的团队看板。
- [Project board](/arc/project-board)：集成统计环、里程碑轨道与阶段任务列表的多项目工作台。
- [Week calendar](/arc/week-calendar)：面向单日内小时级时段的周日程排班视图。

## 源码

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/GanttTimeline.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
