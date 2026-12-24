---
title: "看板工作区"
summary: "全页多项目看板工作区，提供已保存视图、周期进度卡片、多维度筛选、泳道分组、在制品上限指示、带倾斜与弹簧落位的指针拖拽、快速新建以及滑出式问题详情抽屉。"
---

<Demo name="Kanban board" />

## 何时使用

`KanbanBoard` 是一款面向产品与研发团队的完整任务看板工作区，适用于需要跨固定阶段推进、按人或优先级分泳道协同、并随时查看任务明细的场景。整个看板画布绘制在单一驻留式 `DrawingSurface` 上，具备实时列计数、在制品上限（`WipLimit`）超限警示、多维度组合筛选、行内快速新建以及支持子任务勾选和评论回复的滑出式详情抽屉（Peek Details Panel）。

- **多项目团队协作工作台**：左侧边栏整合已保存视图（`All issues`、`My issues`、`High priority`、`Active cycle`）、带未完成计数的项目列表，以及实时统计完成点数与剩余天数的 `Cycle` 进度卡片。
- **高帧率拖拽重排与跨列流转**：指针按下移动 `5px` 后卡片会浮起并随水平速度轻微倾斜，目标位置自动腾出虚线占位槽，松手后通过弹簧物理动效精准落位，全程零 VDOM 重建。
- **在制品数量（WIP）软限制**：为进行中或评审列设置 `WipLimit`，超限后列背景转为暖琥珀警示色调并实时更新 `当前数 / 上限` 计数。
- **按维度切换水平泳道**：通过工具栏或 `SetGroupBy` 在 `None`、`Priority`、`Assignee` 和 `Project` 之间切换泳道分组，拖拽卡片跨泳道落位时自动更新负责人或优先级属性。

## 何时不用

- **需要严格硬拦截 WIP 与自定义卡片模板的受控看板原语**：若需要 `KanbanWipMode.Hard` 阻断超限移动、自定义 `RenderCard` 模板或布局 JSON 序列化持久化，请使用 [Kanban view](/arc/kanban-view)。
- **以项目概览、里程碑进度条和阶段任务行表为核心的工作台**：请使用 [Project board](/arc/project-board)。
- **需要跨周日历时间轴与前后置依赖连线的排期视图**：请使用 [Gantt timeline](/arc/gantt-timeline)。
- **面向 AI 智能体运行状态（排队、执行中、待确认）的监控面板**：请使用 [Agent tasks](/arc/agent-tasks)。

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

<KanbanBoard Title="Larkspur"
             CurrentUserId="emma"
             DefaultView="p-checkout"
             Columns="@_columns"
             People="@_people"
             Projects="@_projects"
             Labels="@_labels"
             Cycle="@_cycle"
             InitialCards="@_cards"
             OnCardsChange="@HandleCardsChanged" />

@code {
    readonly KanbanColumn[] _columns =
    [
        new("backlog", "Backlog", "backlog"),
        new("progress", "In Progress", "started", WipLimit: 4),
        new("review", "Review", "review", WipLimit: 3),
        new("done", "Done", "done"),
    ];

    readonly KanbanPerson[] _people =
    [
        new("emma", "Emma Collins", "Product designer"),
        new("marcus", "Marcus Johnson", "Frontend engineer"),
    ];

    readonly KanbanProject[] _projects =
    [
        new("checkout", "Checkout v3", "CHK", "teal"),
    ];

    readonly KanbanLabel[] _labels =
    [
        new("frontend", "Frontend", "sky"),
        new("bug", "Bug", "rose"),
    ];

    readonly KanbanCycle _cycle = new("Cycle 24", "Nov 9", "Nov 22", "Nov 12");

    readonly KanbanCardItem[] _cards =
    [
        new("CHK-101", "progress", "Implement one-click Apple Pay sheet", "emma", "high", ["frontend"], "checkout", Points: 5, Due: "Nov 14"),
        new("CHK-102", "review", "Audit receipt contrast in dark mode", "marcus", "medium", ["frontend"], "checkout", Points: 2),
    ];

    void HandleCardsChanged(IReadOnlyList<KanbanCardItem> cards) { }
}
```

### 编程式 C# 用法

```csharp
using AwA.Arc.Blocks;

var board = new KanbanBoard
{
    Title = "Larkspur",
    CurrentUserId = "emma",
    DefaultView = "p-checkout",
    OnReady = kb => kb.SetGroupBy(KanbanGroupBy.Assignee),
    OnCardsChange = cards => PersistBoardSnapshot(cards),
};
```

### 结构组成与交互区域

`KanbanBoard` 将外围交互与核心画布拆分为多个状态隔离的子叶子组件，确保局部操作不会触发外层重建：

1. **侧边导航栏（`SidebarLeaf` / `CompactSidebarOverlayLeaf`）**：展示工作区标识、已保存视图、带圆点色标与未完成计数的项目列表，以及底部可点击切换的周期进度卡片（`[data-slot="arc-kanban-cycle-card"]`）。
2. **顶部栏与筛选工具栏（`FilterToolbarLeaf`）**：包含侧边栏折叠按钮、工作区面包屑、带 `/` 快捷键提示的搜索框、`Priority` 与 `Labels` 筛选展开托盘、`Clear` 清除按钮、`Group by` 分段控制器、快捷键弹窗按钮（`?`）及 `New issue` 按钮。
3. **行内快速新建栏（`QuickAddComposerLeaf`）**：点击任意列头的 `+` 按钮、按下 `c` 键或点击 `New issue` 时展开，支持回车快速创建带项目前缀自动递增编号（如 `CHK-103`）的新任务卡片。
4. **驻留式看板画布（`[data-slot="arc-kanban-surface"]`）**：在单个 `DrawingSurface` 内绘制所有列头、WIP 超限提示、泳道标题、优先级图标、标签胶囊、截止日期、子任务进度、评论数与成员头像。
5. **滑出式详情抽屉（`PeekDrawerLeaf`）**：点击卡片或按 `Enter` 打开，提供面包屑、上/下一条切换、状态/优先级/负责人/点数/截止日期编辑、子任务清单、关联 PR/Figma 链接以及评论发布框。

### 编程式控制

可通过 `SetActiveView`、`SetSearchQuery`、`TogglePriorityFilter`、`ToggleLabelFilter`、`ClearFilters`、`SetGroupBy`、`SelectCard`、`OpenComposer`、`CreateCard`、`MoveCardToColumn`、`MoveCardByDelta`、`ToggleSubtask`、`AddSubtask`、`AddComment`、`UpdateCard`、`ToggleSidebar` 和 `ToggleShortcutsModal` 从外部驱动看板状态。

### 组合与外壳属性

`KanbanBoard` 支持标准的 AwAUI 组合钩子：`Class` 用于将样式类合并到根容器（`arc-screen-kanban-board`），`Rest` 将未匹配的自定义属性透传至根元素。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **卡片抬起与速度倾角**：指针按住移动超过 `5px` 后，卡片进入浮层拖拽态并放大至 `1.025` 倍，同时依据水平移动速度通过 `ArcMotionPresets.Snappy` 弹簧实时计算倾斜角度（上限 `±4.5°`）；静态背景列则从缓存的 `DisplayList` 单指令回放，保障 60–120fps 流畅度。
- **弹簧落入目标槽位**：松开指针后，浮起卡片通过 `ArcMotionPresets.Responsive` 弹簧平滑飞向目标虚线占位矩形，并同步将缩放与倾角归零。
- **动效档位适配**：严格遵循 `ArcThemeManager.MotionLevel` 及组件级 `MotionLevel` 覆盖；在 `Reduced` 或 `Off` 模式下取消拖拽倾角与飞行动画，直接完成落位。

## 无障碍与键盘

- **状态实时播报**：内置礼貌型 `role="status"`（`aria-live="polite"`、`aria-atomic="true"`）播报节点（`[data-slot="arc-block-announcer"]`），及时播报视图切换、筛选清除、泳道分组变更、新建问题、卡片移动及评论发布结果。
- **语义与焦点属性**：侧边栏激活项标记 `aria-current="page"`，筛选触发按钮暴露 `aria-expanded` 与 `aria-pressed`，所有纯图标按钮均配置清晰的 `aria-label`（如 `Toggle sidebar`、`Keyboard shortcuts`、`Previous issue`、`Next issue`、`Close details`）。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 在当前列与泳道内向上或向下移动卡片焦点。 |
| `ArrowLeft` / `ArrowRight` | 在同一泳道内向左或向右跨列移动卡片焦点。 |
| `Enter` | 打开当前聚焦卡片的右侧详情抽屉。 |
| `c` | 打开第一列的行内快速新建输入框。 |
| `?` | 打开或关闭键盘快捷键说明弹窗。 |
| `Escape` | 取消当前拖拽、关闭快捷键弹窗、收起快速新建框或关闭详情抽屉。 |

## 响应式表现

- **侧边栏自适应折叠**：容器宽度低于 `900px` 时，固定侧边栏隐藏，`ToggleSidebar()` 会以 `224px` 滑出式遮罩抽屉展示；达到 `900px` 及以上时则切换为桌面端内联折叠或展开。
- **列宽与横向滚动策略**：画布足够宽时所有列均分宽度（不小于 `224px`）；宽度在 `660px` 至较窄区间时最多同屏容纳 3 列（每列 `210px–260px`），`500px–659px` 区间容纳 2 列，低于 `500px` 时单列铺满可视区并预留右侧peek，支持横向滚轮滚动。
- **顶部工具栏自适应**：小于 `520px` 时隐藏标题旁的统计数字，小于 `1120px` 时隐藏 `"Group by"` 文字标签，小于 `560px` 时搜索框自动撑满整行。

## API 参考

`KanbanBoard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Larkspur"` | 显示在侧边栏顶部和面包屑起点的工作区名称。 |
| `Columns` | `IReadOnlyList<KanbanColumn>` | `DefaultColumns`（4 项） | 从左到右渲染的看板阶段列定义列表。 |
| `People` | `IReadOnlyList<KanbanPerson>` | `DefaultPeople`（8 项） | 可用作负责人、泳道及评论作者的团队成员列表。 |
| `Projects` | `IReadOnlyList<KanbanProject>` | `DefaultProjects`（4 项） | 显示在左侧边栏中的项目列表。 |
| `Labels` | `IReadOnlyList<KanbanLabel>` | `DefaultLabels`（6 项） | 卡片标签与筛选菜单可用的标签分类定义。 |
| `InitialCards` | `IReadOnlyList<KanbanCardItem>?` | `null` | 可选的初始卡片列表；为 `null` 时加载内置多项目示例数据集。 |
| `Cycle` | `KanbanCycle` | `DefaultCycle` | 显示在侧边栏底部的当前迭代/周期进度摘要。 |
| `DefaultView` | `string` | `"p-checkout"` | 初始激活的侧边栏视图 ID（`"p-checkout"`、`"all"`、`"my"`、`"high"`、`"cycle"`）。 |
| `CurrentUserId` | `string` | `"emma"` | 当前登录用户 ID，用于 `"My issues"` 筛选与动态记录。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的本地动效级别覆盖，用于局部控制或测试。 |
| `OnReady` | `Action<KanbanBoard>?` | `null` | 组件首次挂载时触发，便于获取实例执行编程式调用。 |
| `OnCardsChange` | `Action<IReadOnlyList<KanbanCardItem>>?` | `null` | 卡片移动、新建、编辑、评论或子任务状态变化后触发。 |
| `Class` | `string?` | `null` | 合并到最外层根容器上的附加工具类类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获并转发到根节点上的未匹配属性字典。 |
| `ActiveView` | `string` | `"p-checkout"`（初始） | 只读当前激活的侧边栏视图 ID。 |
| `GroupBy` | `KanbanGroupBy` | `KanbanGroupBy.None` | 只读当前水平泳道分组模式。 |
| `SearchQuery` | `string` | `""` | 只读当前应用的文本过滤关键词。 |
| `SelectedCardId` | `string?` | `null` | 只读当前在详情抽屉中打开的卡片 ID。 |
| `IsDragging` | `bool` | `false` | 只读标识当前是否处于卡片拖拽状态。 |
| `IsShortcutsOpen` | `bool` | `false` | 只读标识键盘快捷键弹窗是否打开。 |
| `ComposerColumnId` | `string?` | `null` | 只读当前快速新建框所属的列 ID。 |
| `Cards` | `IReadOnlyList<KanbanCardItem>` | 实时计算 | 只读工作区中的全部卡片列表。 |
| `VisibleCards` | `IReadOnlyList<KanbanCardItem>` | 实时计算 | 只读当前视图与筛选条件下可见的卡片列表。 |
| `HasActiveFilters` | `bool` | 实时计算 | 只读标识当前是否启用了搜索、优先级或标签筛选。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用完整的弹簧物理动画、拖拽倾角与落位过渡。 |
| `Reduced` | `1` | 减弱动效：保留快速淡入淡出，取消空间飞行与倾角动画。 |
| `Off` | `2` | 关闭全部动画，所有状态变化立即生效。 |

### `KanbanGroupBy`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不启用泳道，单行展示全部列。 |
| `Priority` | `1` | 按优先级（`Urgent`、`High`、`Medium`、`Low`、`No priority`）划分水平泳道。 |
| `Assignee` | `2` | 按任务负责人划分水平泳道。 |
| `Project` | `3` | 按所属项目划分水平泳道。 |

### `KanbanColumn`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 列唯一标识，对应 `KanbanCardItem.ColumnId`。 |
| `Name` | `string` | `—` | 显示在列顶部的阶段名称。 |
| `Kind` | `string` | `"started"` | 状态图标类型（`"backlog"`、`"started"`、`"review"` 或 `"done"`）。 |
| `WipLimit` | `int?` | `null` | 可选的在制品数量上限；超出时列容器变为警示色调。 |

### `KanbanPerson`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 成员唯一标识，用于负责人关联与 `CurrentUserId`。 |
| `Name` | `string` | `—` | 成员显示名称，用于生成头像缩写、泳道标题与筛选菜单。 |
| `Role` | `string` | `""` | 成员职能或岗位头衔。 |

### `KanbanProject`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 项目唯一标识，对应 `KanbanCardItem.ProjectId`。 |
| `Name` | `string` | `—` | 显示在侧边栏和卡片详情面包屑中的项目名称。 |
| `Key` | `string` | `—` | 新建任务时自动生成编号所用的大写前缀（如 `"CHK"`）。 |
| `Tone` | `string` | `—` | 项目圆点色标语义名（如 `"teal"`、`"violet"`、`"sky"`、`"amber"`）。 |

### `KanbanLabel`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 标签唯一标识，对应 `KanbanCardItem.Labels`。 |
| `Name` | `string` | `—` | 显示在卡片与筛选栏中的标签名称。 |
| `Tone` | `string` | `—` | 标签指示点与胶囊底色所使用的语义色名。 |

### `KanbanCycle`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 侧边栏周期进度卡片展示的周期名称。 |
| `Start` | `string` | `—` | 周期开始日期文本（如 `"Nov 9"`）。 |
| `End` | `string` | `—` | 周期结束日期文本，用于计算剩余天数。 |
| `Today` | `string` | `—` | 周期窗口内的当前参考日期文本。 |

### `KanbanCardItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 问题卡片唯一编号（如 `"CHK-101"`）。 |
| `ColumnId` | `string` | `—` | 卡片当前所在列的 ID。 |
| `Title` | `string` | `—` | 显示在卡片主体与详情抽屉中的问题标题。 |
| `AssigneeId` | `string` | `—` | 负责人 ID，对应 `People` 中的成员。 |
| `Priority` | `string` | `—` | 优先级标识（`"urgent"`、`"high"`、`"medium"`、`"low"` 或 `"none"`）。 |
| `Labels` | `IReadOnlyList<string>` | `—` | 关联的标签 ID 列表。 |
| `ProjectId` | `string` | `—` | 所属项目 ID，对应 `Projects` 中的项目。 |
| `Points` | `int` | `3` | 故事点估算值，用于累计周期完成点数。 |
| `Due` | `string?` | `null` | 可选的简短截止日期文本（如 `"Nov 14"`）。 |
| `CommentCount` | `int` | `0` | 显示在卡片底部的评论数量。 |
| `Description` | `string?` | `null` | 可在详情抽屉中实时编辑的详细说明。 |
| `Subtasks` | `IReadOnlyList<KanbanSubtask>?` | `null` | 可选的子任务检查清单列表。 |
| `Links` | `IReadOnlyList<KanbanLink>?` | `null` | 可选的关联 PR 或设计稿链接列表。 |

### `KanbanSubtask`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 子任务在卡片内的唯一标识。 |
| `Text` | `string` | `—` | 子任务清单描述文本。 |
| `Done` | `bool` | `—` | 子任务完成状态，可在详情抽屉中勾选切换。 |

### `KanbanLink`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | 关联产物类型标识（如 `"pr"` 或 `"figma"`）。 |
| `Title` | `string` | `—` | 详情抽屉中展示的关联链接主标题。 |
| `Detail` | `string?` | `null` | 可选的分支、文件名或摘要信息。 |
| `State` | `string?` | `null` | 可选的状态徽章文本（如 `"Open"` 或 `"Merged"`）。 |

### `KanbanActivity`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 动态或评论记录的唯一标识。 |
| `PersonId` | `string` | `—` | 触发变更或发表评论的成员 ID。 |
| `Kind` | `string` | `—` | 记录类型（`"event"` 表示操作日志，`"comment"` 表示用户评论）。 |
| `Text` | `string` | `—` | 评论正文或审计事件描述。 |
| `At` | `string` | `—` | 显示在记录旁边的简短时间标签。 |

## 相关组件

- [Kanban view](/arc/kanban-view)：支持软/硬在制品限制、自定义 `RenderCard` 模板与 JSON 布局快照的 `AwAUI.Arc.Planning` 受控看板原语。
- [Project board](/arc/project-board)：集成进度统计环、里程碑轨道与阶段任务列表的多项目工作台。
- [Gantt timeline](/arc/gantt-timeline)：支持条形拖拽改期与依赖冲突提示的甘特图时间线。
- [Reorderable list](/arc/reorderable-list)：轻量级单列拖拽排序列表原语。

## 源码

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/KanbanBoard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
