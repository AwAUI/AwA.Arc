---
title: "项目工作台"
summary: "多项目概览工作区，集成动态进度统计卡片、交互式里程碑轨道、支持拖拽重排的可折叠阶段任务列表、动态信息流、项目组合目录以及任务详情与团队链接面板。"
---

<Demo name="Project board" />

## 何时使用

`ProjectBoard` 是一款面向多项目统筹与阶段任务推进的全页工作台。它将多项目侧边栏（含 `Projects`、`My tasks`、`Inbox` 未读计数及项目进度环）、顶部视图页签（`Overview`、`Tasks`、`Activity`、`Projects`）、单一驻留式 60fps `DrawingSurface` 主画布与右侧任务编辑/团队链接面板融为一体。

- **项目总览与里程碑追踪**：通过 4 张动态弹簧统计卡（含环形完成度进度环、待办数、本周到期数与剩余天数）以及可点击筛选的里程碑进度轨道，直观掌握项目当前健康度。
- **阶段分组任务执行**：一键勾选完成状态，自由折叠或展开 `In progress`、`Review`、`Planned` 与 `Done` 分组，或拖拽任务左侧手柄跨阶段重排并触发 `OnTaskMove` 回调。
- **全局组合与个人收件箱切换**：无需跳转页面即可在单项目概览、`My tasks` 个人待办、`Inbox` 通知列表和 `Projects` 项目组合目录之间无缝切换。
- **行内任务明细编辑**：点击任意任务行即可在右侧抽屉中直接修改标题、描述、阶段、优先级、负责人、所属里程碑、子任务清单及评论讨论。

## 何时不用

- **以列卡拖放、泳道与在制品上限为核心的看板**：请使用 [Kanban board](/arc/kanban-board) 或 [Kanban view](/arc/kanban-view)。
- **需要跨周日历时间轴与前置依赖连线的排期视图**：请使用 [Gantt timeline](/arc/gantt-timeline) 或 [Gantt chart](/arc/gantt-chart)。
- **仅需轻量发布前检查清单与签核状态区块**：请使用 [Release readiness](/arc/release-readiness)，无需引入完整的多项目工作台。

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

<ProjectBoard DefaultProject="checkout"
              MotionLevel="ArcMotionLevel.Full"
              OnTaskMove="@HandleTaskMoved"
              OnReady="@HandleBoardReady" />

@code {
    void HandleTaskMoved(string taskId, string newStage)
    {
        // 持久化保存 taskId -> newStage 的阶段变更
    }

    void HandleBoardReady(ProjectBoard board)
    {
        board.SetView("overview");
    }
}
```

### 编程式 C# 用法

```csharp
using AwA.Arc.Blocks;

var projectBoard = new ProjectBoard
{
    DefaultProject = "checkout",
    OnReady = board =>
    {
        board.SelectMilestone("m-chk-2");
        board.SetTaskScope("all");
    },
    OnTaskMove = (taskId, stage) => SaveTaskStage(taskId, stage),
};
```

### 结构组成与视图模式

`ProjectBoard` 围绕单一驻留式 `DrawingSurface`（`[data-slot="arc-project-canvas"]`）划分为四个状态隔离的独立区域：

1. **左侧边栏（`SidebarLeaf`）**：包含全局入口（`Projects`、`My tasks`、`Inbox` 及实时未读计数）与各项目的彩色图标、进度环和完成百分比。
2. **顶部导航栏（`HeaderLeaf`）**：提供窄屏抽屉开关、项目切换面包屑、`Overview` / `Tasks` / `Activity` / `Projects` 视图页签、`Share` 分享复制与 `New task` 新建任务按钮。
3. **驻留式工作区画布（`[data-slot="arc-project-canvas"]`）**：
   - **Overview 视图**：展示项目标题、可循环切换的状态胶囊（`On track`、`At risk`、`Off track`、`Paused`、`Completed`）、4 张弹簧统计卡、可点击筛选的里程碑轨道、支持拖拽重排的阶段任务组以及近期动态。
   - **Tasks 与 My tasks 视图**：提供范围筛选芯片（`All`、`Mine`、`This week`）、成员/里程碑过滤标签以及按阶段分组的任务列表。
   - **Activity 与 Inbox 视图**：按 `All`、`Comments`、`Updates`、`Code & design` 分类过滤并按日期分组展示动态，`Inbox` 模式提供一键 `Mark all read`。
   - **Projects 视图**：呈现所有项目的进度环、排期区间、状态徽章及本周到期任务。
4. **右侧面板（`RightPanelLeaf`）**：未选中任务时展示团队成员负载条与外部工具链接（Figma、GitHub、Stripe，`[data-slot="arc-project-details-panel"]`）；选中任务后滑出完整任务详情抽屉（`[data-slot="arc-project-task-drawer"]`）。

### 编程式控制

可通过 `SelectProject`、`SetView`、`SelectMilestone`、`SetProjectStatus`、`CycleProjectStatus`、`ToggleTaskDone`、`SetTaskStage`、`ReorderOrMoveTask`、`ToggleStageCollapsed`、`SetPersonFilter`、`SetTaskScope`、`SetActivityFilter`、`OpenTask`、`CloseTask`、`UpdateTask`、`ToggleSubtask`、`AddSubtask`、`AddComment`、`CreateNewTask`、`CreateNewProject` 和 `MarkAllInboxRead` 等方法从外部直接操作工作台。

### 组合与外壳属性

`ProjectBoard` 支持标准的 AwAUI 组合属性：`Class` 将样式类合并到最外层容器（`arc-screen-project-board`），`Rest` 将未匹配的自定义属性透传至根节点。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **60Hz 弹簧指标与里程碑填充**：完成比例、环形进度条、统计数字（待办数、本周到期、剩余天数）、里程碑按比例填充条以及侧边栏项目进度环通过 `ArcMotionPresets.Smooth` 平滑插值；里程碑选中高亮和阶段分组折叠则使用 `ArcMotionPresets.Snappy`。
- **零重建拖拽重排**：按住任务行左侧手柄拖拽时，画布通过缓存的 `DisplayList` 单次重放静态底图，仅以 60fps 重绘浮起的拖拽行与蓝色插入指示线。
- **动效档位适配**：遵守 `ArcThemeManager.MotionLevel` 与组件级 `MotionLevel` 覆盖；在 `Reduced` 和 `Off` 模式下，统计数字、进度环与阶段折叠均立即切换。

## 无障碍与键盘

- **状态实时播报**：内置礼貌型 `role="status"`（`aria-live="polite"`、`aria-atomic="true"`）播报节点（`[data-slot="arc-block-announcer"]`），自动播报项目切换、视图切换、里程碑过滤、任务状态变更、子任务更新、评论提交以及链接复制提示。
- **画布焦点与状态属性**：`DrawingSurface` 支持键盘聚焦（`TabIndex="0"`、`Role.Region`），并设置 `AriaLabel="Project workspace"`；团队成员筛选按钮暴露 `aria-pressed` 状态。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `ArrowDown` | 将键盘焦点移至画布中下一个可见任务行。 |
| `ArrowUp` | 将键盘焦点移至画布中上一个可见任务行。 |
| `Alt + ArrowUp` / `Alt + ArrowDown` | 在所属阶段内将当前聚焦任务向上或向下移动一位。 |
| `x` | 快速切换当前聚焦任务的完成状态（`Done` 与前一阶段之间切换）。 |
| `Enter` | 在右侧任务详情抽屉中打开当前聚焦的任务。 |
| `Escape` | 关闭已打开的任务详情抽屉，恢复显示团队与链接面板。 |

## 响应式表现

- **画布网格断点**：在 `WideBreakpoint`（`680px`）及以上宽度下，概览区展示最多 4 列统计卡和最多 5 列里程碑卡；低于 `680px` 时统计卡折行显示为 2 列或 1 列，里程碑折行显示为 3、2 或 1 列。低于 `CompactBreakpoint`（`520px`）时，画布内边距由 `28px` / `24px` 收紧至 `16px`。
- **侧边栏抽屉化**：容器宽度低于 `840px` 时，左侧导航栏自动隐藏并可通过顶栏按钮以 `244px` 滑出式遮罩抽屉（`CompactOverlayLeaf`）打开。
- **右侧面板抽屉化**：宽度低于 `1080px` 时，`288px` 宽的团队与链接面板收敛为顶部按钮触发的滑出式抽屉；选中任务时，`312px` 宽的任务详情抽屉可在任意宽度下叠层展开。

## API 参考

`ProjectBoard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultProject` | `string` | `"checkout"` | 挂载时默认激活的项目 ID。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的本地动效级别覆盖，用于局部控制或测试。 |
| `OnTaskMove` | `Action<string, string>?` | `null` | 任务切换到不同工作流阶段时触发（参数为 `(taskId, newStage)`）。 |
| `OnReady` | `Action<ProjectBoard>?` | `null` | 组件首次挂载时触发，便于获取实例引用进行编程式控制。 |
| `Class` | `string?` | `null` | 合并到最外层根容器上的附加 CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获并转发到根节点上的未匹配属性字典。 |
| `ActiveProjectId` | `string` | `"checkout"`（初始） | 只读当前激活的项目 ID。 |
| `ActiveView` | `string` | `"overview"`（初始） | 只读当前激活视图（`"overview"`、`"tasks"`、`"activity"`、`"projects"`、`"my-tasks"`、`"inbox"`）。 |
| `SelectedMilestoneId` | `string?` | 实时计算 | 只读当前选中的里程碑过滤 ID；未筛选时为 `null`。 |
| `PersonFilterId` | `string?` | `null` | 只读当前按团队成员过滤的成员 ID。 |
| `SelectedTaskId` | `string?` | `null` | 只读右侧详情抽屉中当前打开的任务 ID。 |
| `TaskScope` | `string` | `"all"` | 只读任务范围筛选值（`"all"`、`"mine"` 或 `"week"`）。 |
| `ActivityFilter` | `string` | `"all"` | 只读动态信息流分类过滤值（`"all"`、`"comments"`、`"updates"` 或 `"work"`）。 |
| `Projects` | `IReadOnlyList<ProjectBoardProject>` | `DefaultProjects`（4 项） | 只读工作区中的项目列表。 |
| `Milestones` | `IReadOnlyList<ProjectBoardMilestone>` | `DefaultMilestones`（16 项） | 只读所有项目的里程碑列表。 |
| `Tasks` | `IReadOnlyList<ProjectBoardTask>` | `DefaultTasks`（43 项） | 只读工作区中的任务列表。 |
| `Activity` | `IReadOnlyList<ProjectBoardActivity>` | `DefaultActivity`（18 项） | 只读工作区中的动态与评论事件列表。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用进度环、里程碑条与阶段展开的完整弹簧物理动效。 |
| `Reduced` | `1` | 减弱动效：使用快速过渡，取消空间与弹簧动画。 |
| `Off` | `2` | 完全关闭动画，所有状态变更立即到位。 |

### `ProjectBoardPerson`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 团队成员唯一标识。 |
| `Name` | `string` | `—` | 显示在头像、负责人和动态流中的成员姓名。 |
| `Role` | `string` | `—` | 显示在右侧 Team 面板中的成员职能头衔。 |

### `ProjectBoardLink`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Tool` | `string` | `—` | 外部工具类型标识（`"figma"`、`"github"` 或 `"stripe"`）。 |
| `Label` | `string` | `—` | 显示在项目 Links 列表中的链接主标题。 |
| `Detail` | `string` | `—` | 仓库路径或设计说明等副标题文本。 |
| `Url` | `string` | `—` | 点击链接行时复制的 URL 地址。 |

### `ProjectBoardProject`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 项目唯一标识。 |
| `Name` | `string` | `—` | 显示在侧边栏与概览顶部的项目名称。 |
| `Tone` | `string` | `—` | 语义强调色调（`"teal"`、`"violet"`、`"sky"`、`"amber"` 等）。 |
| `LeadId` | `string` | `—` | 项目负责人的成员 ID。 |
| `Status` | `string` | `—` | 项目健康状态（`"On track"`、`"At risk"`、`"Off track"`、`"Paused"` 或 `"Completed"`）。 |
| `StartDate` | `string` | `—` | ISO 格式开始日期（`YYYY-MM-DD`）。 |
| `EndDate` | `string` | `—` | ISO 格式目标截止日期（`YYYY-MM-DD`）。 |
| `Summary` | `string` | `—` | 显示在项目标题下方的简短概述文本。 |
| `TeamIds` | `IReadOnlyList<string>` | `—` | 参与该项目的团队成员 ID 集合。 |
| `Links` | `IReadOnlyList<ProjectBoardLink>` | `—` | 关联到该项目的外部工具链接集合。 |

### `ProjectBoardMilestone`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 里程碑唯一标识。 |
| `ProjectId` | `string` | `—` | 所属项目 ID。 |
| `Name` | `string` | `—` | 显示在交互式里程碑轨道上的里程碑名称。 |
| `Date` | `string` | `—` | ISO 格式目标日期（`YYYY-MM-DD`）。 |

### `ProjectBoardSubtask`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 子任务唯一标识。 |
| `Label` | `string` | `—` | 显示在任务详情抽屉清单中的子任务文本。 |
| `Done` | `bool` | `—` | 子任务的完成勾选状态。 |

### `ProjectBoardTask`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 任务编号标识（如 `"CHK-101"`）。 |
| `ProjectId` | `string` | `—` | 所属项目 ID。 |
| `MilestoneId` | `string?` | `—` | 可选关联的里程碑 ID。 |
| `Title` | `string` | `—` | 显示在阶段列表及详情抽屉顶部可编辑的任务标题。 |
| `Stage` | `string` | `—` | 工作流阶段（`"Planned"`、`"In progress"`、`"Review"` 或 `"Done"`）。 |
| `AssigneeId` | `string` | `—` | 负责人成员 ID。 |
| `DueDate` | `string` | `—` | ISO 格式截止日期（`YYYY-MM-DD`）。 |
| `Priority` | `string` | `—` | 优先级等级（`"Urgent"`、`"High"`、`"Medium"` 或 `"Low"`）。 |
| `Description` | `string?` | `null` | 可选任务描述，可在详情抽屉内编辑。 |
| `Subtasks` | `IReadOnlyList<ProjectBoardSubtask>?` | `null` | 可选的所属子任务检查清单集合。 |

### `ProjectBoardActivity`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 动态事件唯一标识。 |
| `ProjectId` | `string` | `—` | 关联的项目 ID。 |
| `ActorId` | `string` | `—` | 触发该事件或发表评论的成员 ID。 |
| `Kind` | `string` | `—` | 动态类型（`"comment"`、`"status"`、`"task"`、`"work"` 等）。 |
| `Verb` | `string` | `—` | 信息流中显示的动作谓语短语。 |
| `TaskId` | `string?` | `null` | 可选关联任务 ID，点击该动态行时打开对应任务。 |
| `Target` | `string?` | `null` | 非任务类变更的目标对象名称。 |
| `Detail` | `string?` | `null` | 补充细节文本（如 `"to Review"`）。 |
| `Tool` | `string?` | `null` | 关联外部工具名称（如 `"github"`、`"figma"`）。 |
| `Body` | `string?` | `null` | 可选评论正文内容。 |
| `Day` | `string` | `"2026-11-12"` | 用于按天分组展示动态的 ISO 日期字符串。 |
| `Time` | `string` | `"Just now"` | 人类可读的时间标签。 |
| `ForMe` | `bool` | `false` | 标识该动态是否需要投递至当前用户的 `Inbox`。 |
| `Read` | `bool` | `true` | 已读状态，用于计算 `Inbox` 未读数量徽章。 |

## 相关组件

- [Kanban board](/arc/kanban-board)：支持卡片倾斜拖拽、泳道分组与在制品上限的团队看板工作区。
- [Gantt timeline](/arc/gantt-timeline)：支持阶段/团队分组与依赖冲突箭头的甘特图时间线。
- [Release readiness](/arc/release-readiness)：专注于发布前检查项与签核状态的轻量区块。
- [Task breakdown](/arc/task-breakdown)：可展开子任务的父子任务拆解区块。

## 源码

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/ProjectBoard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
