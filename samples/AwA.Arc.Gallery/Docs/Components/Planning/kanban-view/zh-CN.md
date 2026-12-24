---
title: "看板视图"
summary: "受控的多列与泳道看板组件，支持软/硬在制品（WIP）限制、自定义卡片模板、指针与键盘拖拽排序以及 AOT 安全的 JSON 布局持久化。"
---

<Demo name="Kanban board with WIP limits" />

## 何时使用

`KanbanView` 提供结构化的多列与水平泳道工作流看板，内置严格的在制品（WIP）数量控制、自定义卡片渲染模板（`RenderCard`）、跨列与同列指针拖拽、无障碍键盘抓取移动（`Space` + 方向键或 `Alt+方向键`），以及基于源生成器的 AOT 安全 JSON 布局持久化（`KanbanLayoutSerializer`）。

- **研发迭代与交付看板**：对开发中等活跃列设置 `KanbanWipMode.Hard` 硬限制以阻止过载流转，对评审列设置 `KanbanWipMode.Soft` 软限制以亮起警告边框并弹出提示。
- **跨团队或优先级泳道划分**：通过 `Swimlanes`（`KanbanSwimlaneDef`）按平台、前端或紧急程度横向分区，支持按泳道独立折叠。
- **定制业务卡片样式**：通过 `KanbanCard.Create<T>(..., payload)` 挂载强类型业务数据，并在 `RenderCard` 中零装箱地渲染优先级、负责人头像或 SLA 倒计时。
- **保存列序与卡片排序**：通过 `SerializeLayoutJson()` 导出列顺序、各泳道内卡片顺序与折叠状态，并在下次打开时调用 `ApplyLayoutJson()` 原样恢复。

## 何时不用

- **开箱即用的内置筛选项目看板区块**：不需要精细受控的底层 `AwAUI.Arc.Planning` 原语时，请使用[看板区块](/arc/kanban-board)或[项目看板](/arc/project-board)。
- **AI 智能体执行状态监控（Queued / Running / Needs you / Done）**：请使用[智能体任务看板](/arc/agent-tasks)。
- **强调时间跨度、WBS 汇总与任务依赖的排期**：请使用[甘特图](/arc/gantt-chart)。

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

<KanbanView Columns="@_columns"
            Swimlanes="@_swimlanes"
            Cards="@_cards"
            OnCardMove="@HandleCardMove"
            OnWipLimitExceeded="@HandleWipExceeded" />

@code {
    readonly KanbanColumnDef[] _columns =
    [
        new("todo", "待处理", WipMode: KanbanWipMode.None),
        new("doing", "进行中", WipLimit: 2, WipMode: KanbanWipMode.Hard),
        new("review", "待评审", WipLimit: 1, WipMode: KanbanWipMode.Soft),
        new("done", "已完成"),
    ];

    readonly KanbanSwimlaneDef[] _swimlanes =
    [
        new("platform", "基础平台"),
        new("ui", "设计系统"),
    ];

    readonly KanbanCard[] _cards =
    [
        new("c1", "todo", "排查 AOT 裁剪警告", SwimlaneId: "platform", Order: 0),
        new("c2", "doing", "交付 Gallery 文档页", SwimlaneId: "ui", Order: 0),
        new("c3", "review", "核对本地化译文", SwimlaneId: "ui", Order: 0),
    ];

    void HandleCardMove(KanbanCardMoveEvent e) { }
    void HandleWipExceeded(KanbanWipViolationEvent e) { }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;
using AwAUI.UI;

public sealed record SprintIssue(string Key, string Assignee, int Points);

var board = new KanbanView
{
    Columns =
    [
        new("backlog", "需求池"),
        new("active", "处理中", WipLimit: 3, WipMode: KanbanWipMode.Hard),
        new("done", "已完成"),
    ],
    Cards =
    [
        KanbanCard.Create("i1", "active", "实现 WIP 数量拦截", new SprintIssue("ARC-104", "Alice", 3)),
    ],
    RenderCard = ctx =>
    {
        var issue = ctx.Card.GetPayload<SprintIssue>();
        return new Div
        {
            Class = "flex flex-col gap-1",
            Children =
            [
                new Text($"{issue?.Key} · {ctx.Card.Title}") { Class = "text-xs font-semibold text-foreground" },
                new Text($"{issue?.Assignee} ({issue?.Points} pts)") { Class = "text-[11px] text-secondary" },
            ],
        };
    },
    OnLayoutChange = snap => SaveLayout(KanbanLayoutSerializer.Serialize(snap)),
};
```

## 结构与状态

`KanbanView` 在 `arc-kanban-view` 根容器中组织水平泳道与任务列：

1. **泳道标题栏（`[data-slot="arc-kanban-swimlane-toggle"]`）**：配置了 `Swimlanes` 时，每条泳道上方都会渲染可折叠的切换栏。
2. **列容器（`[data-slot="arc-kanban-column"]`）**：包含列标题、当前卡片数/上限徽章（`count/limit` 或 `count`）以及折叠按钮（折叠后列宽缩为 `w-14`）。
3. **任务卡片（`[data-slot="arc-kanban-card"]`）**：渲染自定义 `RenderCard(KanbanCardContext)` 模板或默认的标题、`Subtitle` 副标题与 `Tags` 徽章组。

### 交互状态

- **触发软 WIP 上限（Soft）**：跨列移入卡片导致处于 `KanbanWipMode.Soft` 的列超出 `WipLimit` 时，移动仍然生效，列边框转为 `--arc-warning`，计数徽章变为 `BadgeVariant.Warning`，并触发 `OnWipLimitExceeded`（`WasBlocked = false`）。
- **触发硬 WIP 拦截（Hard）**：目标列配置为 `KanbanWipMode.Hard` 且数量已达到或超过 `WipLimit` 时，跨列移动会被拦截，`BlockedColumnId` 将列标为 `--arc-danger` 警示色，`OnWipLimitExceeded` 传入 `WasBlocked = true`，且 `OnCardMove` 携带 `BlockedByWipLimit = true`。
- **抓取 / 拖拽中**：键盘抓取态卡片显示 `FocusRing` 与 `shadow-floating` 并设置 `aria-grabbed="true"`；指针拖拽中卡片降低透明度至 `opacity-60`，悬停目标列高亮为 `border-accent`。
- **只读（ReadOnly）**：禁用指针拖拽、`TryMoveCard` 与键盘移卡，同时保留卡片选中与列/泳道折叠。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`KanbanView` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`、`--arc-warning`

## 动效

- 任务卡片通过 `arc-planning.css` 中的 `.arc-plan-card` 在 `140ms var(--ease-arc-standard)` 内过渡边框、背景、阴影与透明度。
- 遵循 `ArcThemeManager.MotionLevel`：在 **Reduced** 与 **Off** 模式下通过 `[data-arc-motion=reduced]` / `[data-arc-motion=off]` 关闭 `.arc-plan-card` 过渡，抓取、悬停与 WIP 警告样式立即切换。

## 无障碍与键盘

- **语义角色**：整个看板暴露 `role="region"`（`aria-label` 取自 `AriaLabel`），每一列暴露 `role="list"`（`aria-label="{col.Title}"`），每张卡片暴露 `role="listitem"`、`aria-grabbed="true|false"` 与 `aria-label="{card.Title}"`。
- **实时播报**：抓取、放置、取消、移动卡片以及触发 Soft/Hard WIP 限制时，均会通过 `[data-slot="arc-planning-announcer"]`（`role="status"`、`aria-live="polite"`）向辅助技术播报详细操作结果。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` | 未处于抓取状态时，在当前列/泳道内的卡片之间上下移动焦点。 |
| `Space` | 抓取当前聚焦卡片进入键盘移动模式，或在抓取状态下将卡片放置到当前位置。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown`（抓取状态） | 将被抓取卡片跨列移动或在当前单元格内上下调序。 |
| `Enter`（抓取状态） | 确认并将被抓取卡片放置到当前位置。 |
| `Escape`（抓取状态） | 取消本次移动并将卡片恢复到原来的列、泳道与索引位置。 |
| `Alt+ArrowLeft` / `Alt+ArrowRight` / `Alt+ArrowUp` / `Alt+ArrowDown` | 无需进入抓取模式，直接将当前聚焦卡片跨列移动或同列调序。 |

## 响应式与性能说明

- **响应式**：看板外层采用 `overflow-x-auto` 横向滚动容器，展开列保持 `min-w-[220px]`（`w-64`，折叠为 `w-14`），避免窄屏下挤压卡片文字。
- **性能**：`KanbanLayoutSerializer` 基于源生成的 `PlanningJsonContext` 实现列序、泳道卡片顺序与折叠状态的零反射 NativeAOT 序列化。

## API 参考

`KanbanView` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Columns` | `IReadOnlyList<KanbanColumnDef>?` | `null` | 列定义集合，包含可选 WIP 限制与执行模式。 |
| `Swimlanes` | `IReadOnlyList<KanbanSwimlaneDef>?` | `null` | 可选的水平泳道分区定义集合。 |
| `Cards` | `IReadOnlyList<KanbanCard>?` | `null` | 按 `ColumnId`、`SwimlaneId` 与 `Order` 排列的卡片集合。 |
| `RenderCard` | `Func<KanbanCardContext, Node>?` | `null` | 可选自定义卡片渲染模板，接收卡片、列及交互状态上下文。 |
| `SelectedCardId` | `string?` | `null` | 受控传入的当前选中卡片 ID。 |
| `ReadOnly` | `bool` | `false` | 禁用指针与键盘移卡，保留选中与折叠切换。 |
| `AriaLabel` | `string` | `"Kanban board"` | 暴露在看板 `region` 容器上的无障碍名称。 |
| `OnCardMove` | `Action<KanbanCardMoveEvent>?` | `null` | 卡片移动或排序后触发（包括被硬 WIP 限制拦截的尝试）。 |
| `OnWipLimitExceeded` | `Action<KanbanWipViolationEvent>?` | `null` | 移入目标列达到或超出 Soft/Hard `WipLimit` 时触发。 |
| `OnCardSelect` | `Action<KanbanCard?>?` | `null` | 点击或聚焦选中卡片时触发。 |
| `OnLayoutChange` | `Action<KanbanBoardLayoutSnapshot>?` | `null` | 卡片移动或列/泳道折叠状态变更后触发，返回布局快照。 |
| `CurrentCards` | `IReadOnlyList<KanbanCard>` | `—` | 只读：看板当前维护的有序卡片列表。 |
| `FocusedCardId` | `string?` | `—` | 只读：当前聚焦卡片 ID。 |
| `GrabbedCardId` | `string?` | `—` | 只读：当前处于键盘抓取模式中的卡片 ID。 |
| `BlockedColumnId` | `string?` | `—` | 只读：最近一次因硬 WIP 限制拦截移动的列 ID。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `KanbanWipMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 关闭该列的 WIP 限制检查与警告。 |
| `Soft` | `1` | 允许超出 `WipLimit` 移入，但高亮警告列并触发 `OnWipLimitExceeded`。 |
| `Hard` | `2` | 达到 `WipLimit` 后禁止跨列移入，并标记 `BlockedColumnId`。 |

### `KanbanColumnDef` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 列唯一标识。 |
| `Title` | `string` | `—` | 列标题文本。 |
| `WipLimit` | `int?` | `null` | 触发软/硬 WIP 控制的最大在制品数量上限。 |
| `WipMode` | `KanbanWipMode` | `KanbanWipMode.Soft` | 达到或超出 `WipLimit` 时的执行策略。 |
| `Color` | `Color?` | `null` | 可选的列主题装饰色。 |
| `Collapsed` | `bool` | `false` | 列的初始折叠状态。 |

### `KanbanSwimlaneDef` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 泳道唯一标识。 |
| `Title` | `string` | `—` | 泳道标题栏文本。 |
| `Collapsed` | `bool` | `false` | 泳道行的初始折叠状态。 |

### `KanbanCard` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 卡片唯一标识。 |
| `ColumnId` | `string` | `—` | 卡片当前所属列 ID。 |
| `Title` | `string` | `—` | 默认模板显示与 `aria-label` 使用的主标题。 |
| `SwimlaneId` | `string?` | `null` | 可选泳道 ID（无泳道看板为 `null`）。 |
| `Subtitle` | `string?` | `null` | 默认模板中显示在主标题下方的副标题。 |
| `Tags` | `IReadOnlyList<string>?` | `null` | 默认模板底部渲染的标签徽章列表。 |
| `AccentColor` | `Color?` | `null` | 供自定义卡片模板读取的可选强调色。 |
| `Order` | `int` | `0` | 卡片在当前列/泳道内的排序索引。 |
| `Payload` | `object?` | `null` | 可选强类型业务对象，可通过 `GetPayload<T>()` 获取。 |

### `KanbanCardContext` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Card` | `KanbanCard` | `—` | 当前渲染的卡片数据对象。 |
| `Column` | `KanbanColumnDef` | `—` | 所属列定义。 |
| `SwimlaneId` | `string?` | `—` | 所在单元格的泳道 ID，无泳道时为 `null`。 |
| `IndexInCell` | `int` | `—` | 卡片在当前列/泳道单元格中的从零开始索引。 |
| `IsSelected` | `bool` | `—` | 卡片是否处于选中或聚焦状态。 |
| `IsGrabbed` | `bool` | `—` | 卡片是否处于键盘抓取状态。 |
| `IsDragging` | `bool` | `—` | 卡片是否正在被指针拖拽。 |

### `KanbanCardMoveEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CardId` | `string` | `—` | 发生或尝试移动的卡片 ID。 |
| `FromColumnId` | `string` | `—` | 源列 ID。 |
| `ToColumnId` | `string` | `—` | 目标列 ID。 |
| `FromSwimlaneId` | `string?` | `—` | 源泳道 ID（若有）。 |
| `ToSwimlaneId` | `string?` | `—` | 目标泳道 ID（若有）。 |
| `FromIndex` | `int` | `—` | 移动前在单元格内的索引。 |
| `ToIndex` | `int` | `—` | 移动后在单元格内的索引（被拦截时保持不变）。 |
| `BlockedByWipLimit` | `bool` | `—` | 因硬 WIP 限制而被阻止时为 `true`。 |

### `KanbanWipViolationEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `—` | 达到或超出上限的目标列 ID。 |
| `CurrentCount` | `int` | `—` | 移动前目标列中已有的卡片数。 |
| `Limit` | `int` | `—` | 该列配置的 `WipLimit`。 |
| `Mode` | `KanbanWipMode` | `—` | 执行模式（`Soft` 或 `Hard`）。 |
| `CardId` | `string` | `—` | 尝试移入的卡片 ID。 |
| `WasBlocked` | `bool` | `—` | 当 `Mode == KanbanWipMode.Hard` 实际阻止了移动时为 `true`。 |

### `KanbanBoardLayoutSnapshot` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Version` | `int` | `1` | 由 `KanbanLayoutSerializer` 写入的模式版本号（`CurrentVersion = 1`）。 |
| `Columns` | `List<KanbanColumnLayoutSnapshot>` | `—` | 按显示顺序排列的列及卡片顺序快照。 |
| `CollapsedSwimlanes` | `List<string>?` | `null` | 已折叠泳道的 ID 列表（若有）。 |

### `KanbanColumnLayoutSnapshot` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `—` | 列标识。 |
| `Collapsed` | `bool` | `—` | 该列是否处于折叠状态。 |
| `CardOrderBySwimlane` | `Dictionary<string, List<string>>` | `—` | 按泳道 ID（无泳道时为 `"__default__"`）分组保存的有序卡片 ID 列表。 |

## 相关组件

- [Kanban board](/arc/kanban-board)：内置筛选栏与示例数据的开箱即用看板区块。
- [Project board](/arc/project-board)：面向团队协作的完整项目看板区块。
- [Gantt chart](/arc/gantt-chart)：支持 WBS 汇总与关键路径分析的虚拟化甘特图。
- [Scheduler](/arc/scheduler)：支持六种视图、RRULE 重复规则与冲突检测的日程调度器。
- [Dashboard host](/arc/dashboard-host)：支持共享筛选总线的可拖拽仪表盘容器。

## 源码

- `src/AwA.Arc.Planning/Kanban/KanbanView.cs`
- `src/AwA.Arc.Planning/Kanban/KanbanModels.cs`
- NuGet 包：`AwAUI.Arc.Planning`
